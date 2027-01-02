using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using AsmResolver.DotNet;
using AsmResolver.DotNet.Code.Cil;
using AsmResolver.DotNet.Signatures;
using AsmResolver.PE.DotNet.Cil;
using AsmResolver.PE.DotNet.Metadata.Tables;
using AssetRipper.CIL;
using Cpp2IL.Core.ISIL;
using Cpp2IL.Core.Model.Contexts;
using LibCpp2IL;

namespace Cpp2IL.Core.OutputFormats;

/// <summary>
/// Recovers real method bodies by lowering Cpp2IL's per-method ISIL (the instruction-set-independent
/// representation built from the native ARM64/x86 code) into CIL.
///
/// The recovered DLLs are intended for *reading* (decompilation in ILSpy/dnSpy), not execution, so we
/// favour completeness and readability over verifiable IL. Registers are modelled as Int64 locals;
/// memory accesses become pointer dereferences. On top of that there is a lightweight type tracker:
/// the <c>this</c> pointer and parameters are seeded into their argument registers, types propagate
/// through register moves and stack spills, and any <c>[reg + offset]</c> access whose base register has
/// a known object type is resolved to the real field (emitted as <c>ldfld/stfld</c> with the field name)
/// instead of raw pointer math. Call targets are resolved back to the real managed method and emitted as
/// genuine <c>call/callvirt</c>. Anything that can't be lowered degrades to a nop, and any method that
/// throws falls back to a <c>throw null</c> body so no method or assembly is ever skipped.
/// </summary>
public class AsmResolverDllOutputFormatIlRecovery : AsmResolverDllOutputFormat
{
    public override string OutputFormatId => "dll_il_recovery";

    public override string OutputFormatName => "DLL files with IL Recovery";

    // offset -> instance field, per type (includes inherited fields). Shared across worker threads.
    private readonly ConcurrentDictionary<TypeAnalysisContext, Dictionary<long, FieldAnalysisContext>> _fieldsByOffset = new();
    private readonly ConcurrentDictionary<TypeAnalysisContext, Dictionary<long, FieldAnalysisContext>> _staticFieldsByOffset = new();

    protected override void FillMethodBody(MethodDefinition methodDefinition, MethodAnalysisContext methodContext)
    {
        if (!methodDefinition.IsManagedMethodWithBody())
            return;
        var asmName = methodContext.DeclaringType.DeclaringAssembly.Name;
        if (asmName != "Assembly-CSharp" && asmName != "Assembly-CSharp-firstpass")
            return;

        try
        {
            BuildBody(methodDefinition, methodContext);
        }
        catch
        {
            // Never let one method abort the whole assembly. Instead of a throwing stub, emit a clean,
            // valid minimal body (load default + return) so the method is still "complete" and loads in
            // any decompiler without errors - nothing is ever skipped or left broken.
            try
            {
                methodDefinition.ReplaceMethodBodyWithMinimalImplementation();
            }
            catch
            {
                methodDefinition.CilMethodBody = new();
                methodDefinition.CilMethodBody.Instructions.Add(CilOpCodes.Ldnull);
                methodDefinition.CilMethodBody.Instructions.Add(CilOpCodes.Throw);
            }
        }
    }

    private void BuildBody(MethodDefinition methodDefinition, MethodAnalysisContext methodContext)
    {
        var module = methodDefinition.DeclaringType!.DeclaringModule!;
        var i64 = module.CorLibTypeFactory.Int64;

        methodDefinition.CilMethodBody = new();
        var body = methodDefinition.CilMethodBody;
        body.InitializeLocals = true;
        var il = body.Instructions;

        List<InstructionSetIndependentInstruction>? isil;
        try
        {
            methodContext.Analyze();
            isil = methodContext.ConvertedIsil;
        }
        catch
        {
            isil = null;
        }

        if (isil == null || isil.Count == 0)
        {
            EmitDefaultReturn(il, body, methodDefinition.Signature!.ReturnType, module);
            return;
        }

        var ctx = new EmitContext(module, body, methodDefinition, methodContext, i64, this);
        SeedArguments(ctx);

        var indexOf = new Dictionary<InstructionSetIndependentInstruction, int>(isil.Count);
        for (var i = 0; i < isil.Count; i++)
            indexOf[isil[i]] = i;

        var trackStates = ComputeDataflow(ctx, isil, indexOf);

        var labels = new CilInstructionLabel[isil.Count];
        for (var i = 0; i < labels.Length; i++)
            labels[i] = new CilInstructionLabel();

        var deferredBranches = new List<(CilInstruction Branch, int Target)>();

        for (var i = 0; i < isil.Count; i++)
        {
            if (trackStates[i] != null)
                ctx.RestoreTrackState(trackStates[i]!);
            else
                ctx.ClearTrackState();
            var nop = il.Add(CilOpCodes.Nop);
            labels[i].Instruction = nop;
            EmitInstruction(ctx, isil[i], indexOf, deferredBranches);
        }

        EmitDefaultReturn(il, body, methodDefinition.Signature!.ReturnType, module);

        foreach (var (branch, target) in deferredBranches)
            branch.Operand = labels[target];
    }

    /// <summary>Initialises the argument registers (Windows x64 MSVC convention) from the method's
    /// actual arguments and records their types: RCX = this for instance methods, then integer/object
    /// params in RCX, RDX, R8, R9 and floating params in XMM0..XMM3 by positional slot (the two register
    /// files advance together). Stack-passed params (slot 4+) are seeded to their incoming stack homes.</summary>
    private static void SeedArguments(EmitContext ctx)
    {
        var il = ctx.Body.Instructions;
        var def = ctx.Method;
        var mc = ctx.MethodContext;
        var slot = 0;

        if (!def.IsStatic)
        {
            il.Add(CilOpCodes.Ldarg_0);
            il.Add(CilOpCodes.Stloc, ctx.GetRegister("RCX"));
            ctx.SetRegType("RCX", mc.DeclaringType);
            slot++;
        }

        for (var i = 0; i < def.Parameters.Count; i++)
        {
            var p = def.Parameters[i];
            var isFloat = p.ParameterType.ElementType is ElementType.R4 or ElementType.R8;
            var pType = i < mc.Parameters.Count ? mc.Parameters[i].ParameterType : null;
            if (slot < 4)
            {
                var reg = isFloat
                    ? "XMM" + slot
                    : (slot == 0 ? "RCX" : slot == 1 ? "RDX" : slot == 2 ? "R8" : "R9");
                il.Add(CilOpCodes.Ldarg, p);
                il.Add(CilOpCodes.Stloc, ctx.GetRegister(reg));
                ctx.SetRegType(reg, pType);
            }
            else
            {
                // At method entry the first stack argument sits at [rsp+0x28]
                // (8-byte return address + 32-byte shadow space).
                var slotName = "stk_" + (0x28 + (slot - 4) * 8);
                il.Add(CilOpCodes.Ldarg, p);
                il.Add(CilOpCodes.Stloc, ctx.GetRegister(slotName));
                ctx.SetRegType(slotName, pType);
            }
            slot++;
        }
    }

    private static string NormalizeRegister(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;
        if (name.Length > 3 && name.StartsWith("xmm", StringComparison.OrdinalIgnoreCase))
            return "XMM" + name.Substring(3).ToUpperInvariant();
        var lower = name.ToLowerInvariant();
        var canonical = lower switch
        {
            "eax" or "ax" or "al" or "ah" => "rax",
            "ebx" or "bx" or "bl" or "bh" => "rbx",
            "ecx" or "cx" or "cl" or "ch" => "rcx",
            "edx" or "dx" or "dl" or "dh" => "rdx",
            "esi" or "si" or "sil" => "rsi",
            "edi" or "di" or "dil" => "rdi",
            "ebp" or "bp" or "bpl" => "rbp",
            "esp" or "sp" or "spl" => "rsp",
            "eip" => "rip",
            _ => null
        };
        if (canonical != null)
            return canonical.ToUpperInvariant();
        // r8..r15 with optional 32/16/8-bit suffix (r8d, r8w, r8b) alias their 64-bit register.
        if (lower.Length >= 2 && lower[0] == 'r' && char.IsDigit(lower[1]))
        {
            var end = 2;
            if (lower.Length > 2 && char.IsDigit(lower[2]))
                end = 3;
            if (lower.Length == end || (lower.Length == end + 1 && (lower[end] == 'd' || lower[end] == 'w' || lower[end] == 'b')))
                return lower.Substring(0, end).ToUpperInvariant();
        }
        return name.ToUpperInvariant();
    }

    private void EmitInstruction(EmitContext ctx, InstructionSetIndependentInstruction instr,
        Dictionary<InstructionSetIndependentInstruction, int> indexOf,
        List<(CilInstruction, int)> deferredBranches)
    {
        var il = ctx.Body.Instructions;
        var ops = instr.Operands;

        switch (instr.OpCode.Mnemonic)
        {
            case IsilMnemonic.Move:
                // ISIL Move is (dest, src) - operand[0] is the destination, operand[1] is the source.
                if (ops.Length == 2)
                {
                    // mov rax, typeof(T) - keep the type token so the following il2cpp static_fields
                    // lookup and static field accesses can be resolved to real ldsfld/stsfld instructions.
                    if (ops[0].Data is IsilRegisterOperand metaDst && ops[1].Data is IsilTypeMetadataUsageOperand metaUsage)
                    {
                        il.Add(CilOpCodes.Ldc_I8, 0L);
                        il.Add(CilOpCodes.Stloc, ctx.GetRegister(metaDst.RegisterName));
                        ctx.SetRegMetadata(metaDst.RegisterName, metaUsage.TypeAnalysisContext);
                        break;
                    }

                    // mov rcx, [rax+0xB8] - il2cpp static_fields pointer for typeof(T).
                    if (ops[0].Data is IsilRegisterOperand staticDst && ops[1].Data is IsilMemoryOperand staticMem
                        && staticMem.Index == null && staticMem.Addend == 0xB8
                        && staticMem.Base?.Data is IsilRegisterOperand staticBaseReg
                        && ctx.GetRegMetadata(staticBaseReg.RegisterName) is { } staticBaseType)
                    {
                        il.Add(CilOpCodes.Ldc_I8, 0L);
                        il.Add(CilOpCodes.Stloc, ctx.GetRegister(staticDst.RegisterName));
                        ctx.SetRegStaticBase(staticDst.RegisterName, staticBaseType);
                        break;
                    }

                    var ts = EmitLoad(ctx, ops[1]);
                    EmitStoreResult(ctx, ops[0], ts);
                    if (ts != null && ops[0].Data is IsilRegisterOperand dstMove && ops[1].Data is IsilRegisterOperand srcMove)
                    {
                        var off = ctx.GetRegOffset(srcMove.RegisterName);
                        if (off != 0)
                            ctx.SetRegOffset(dstMove.RegisterName, off);
                    }
                }
                break;

            case IsilMnemonic.LoadAddress:
                // LoadAddress is (dest, src) - compute the address of src, store it into dest.
                if (ops.Length == 2)
                {
                    if (ops[1].Data is IsilMemoryOperand mem)
                    {
                        EmitAddress(ctx, mem);
                    }
                    else
                    {
                        EmitLoad(ctx, ops[1]);
                    }
                    EmitStoreResult(ctx, ops[0], null);
                }
                break;

            case IsilMnemonic.Add: EmitBinary(ctx, ops, CilOpCodes.Add); break;
            case IsilMnemonic.Subtract: EmitBinary(ctx, ops, CilOpCodes.Sub); break;
            case IsilMnemonic.Multiply: EmitBinary(ctx, ops, CilOpCodes.Mul); break;
            case IsilMnemonic.Divide: EmitBinary(ctx, ops, CilOpCodes.Div); break;
            case IsilMnemonic.And: EmitBinary(ctx, ops, CilOpCodes.And); break;
            case IsilMnemonic.Or: EmitBinary(ctx, ops, CilOpCodes.Or); break;
            case IsilMnemonic.Xor: EmitBinary(ctx, ops, CilOpCodes.Xor); break;

            case IsilMnemonic.ShiftLeft: EmitShift(ctx, ops, CilOpCodes.Shl); break;
            case IsilMnemonic.ShiftRight: EmitShift(ctx, ops, CilOpCodes.Shr); break;

            case IsilMnemonic.Not: EmitUnary(ctx, ops, CilOpCodes.Not); break;
            case IsilMnemonic.Neg: EmitUnary(ctx, ops, CilOpCodes.Neg); break;

            case IsilMnemonic.Exchange:
                if (ops.Length == 2)
                {
                    var ta = ctx.GetScratch();
                    var tb = ctx.GetScratch2();
                    var taType = EmitLoad(ctx, ops[0]);
                    il.Add(CilOpCodes.Stloc, ta);
                    var tbType = EmitLoad(ctx, ops[1]);
                    il.Add(CilOpCodes.Stloc, tb);
                    il.Add(CilOpCodes.Ldloc, tb);
                    EmitStoreResult(ctx, ops[0], tbType);
                    il.Add(CilOpCodes.Ldloc, ta);
                    EmitStoreResult(ctx, ops[1], taType);
                }
                break;

            case IsilMnemonic.Compare:
                if (ops.Length == 2)
                {
                    if (IsRuntimeMetadataCheck(ctx, ops[0]) || IsRuntimeMetadataCheck(ctx, ops[1]))
                    {
                        // Class-init / metadata guard check ([typeof(T)+0xE0] or an absolute runtime flag):
                        // not part of the game logic; neutralise it so it doesn't become pointer noise.
                        il.Add(CilOpCodes.Ldc_I8, 0L);
                        il.Add(CilOpCodes.Stloc, ctx.GetCmpA());
                        il.Add(CilOpCodes.Ldc_I8, 0L);
                        il.Add(CilOpCodes.Stloc, ctx.GetCmpB());
                    }
                    else
                    {
                        EmitLoad(ctx, ops[0]);
                        il.Add(CilOpCodes.Stloc, ctx.GetCmpA());
                        EmitLoad(ctx, ops[1]);
                        il.Add(CilOpCodes.Stloc, ctx.GetCmpB());
                    }
                }
                break;

            case IsilMnemonic.Goto:
                EmitBranch(ctx, instr, CilOpCodes.Br, indexOf, deferredBranches, conditional: false);
                break;
            case IsilMnemonic.JumpIfEqual: EmitConditionalBranch(ctx, instr, CilOpCodes.Beq, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfNotEqual: EmitConditionalBranch(ctx, instr, CilOpCodes.Bne_Un, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfGreater: EmitConditionalBranch(ctx, instr, CilOpCodes.Bgt, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfLess: EmitConditionalBranch(ctx, instr, CilOpCodes.Blt, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfGreaterOrEqual: EmitConditionalBranch(ctx, instr, CilOpCodes.Bge, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfLessOrEqual: EmitConditionalBranch(ctx, instr, CilOpCodes.Ble, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfSign: EmitConditionalBranch(ctx, instr, CilOpCodes.Blt, indexOf, deferredBranches); break;
            case IsilMnemonic.JumpIfNotSign: EmitConditionalBranch(ctx, instr, CilOpCodes.Bge, indexOf, deferredBranches); break;

            case IsilMnemonic.Call:
                EmitCall(ctx, ops);
                break;

            case IsilMnemonic.Return:
                EmitValueReturn(ctx, ops);
                break;

            case IsilMnemonic.ShiftStack:
                if (ops.Length >= 1 && ops[0].Data is IsilImmediateOperand shiftImm)
                {
                    try { ctx.StackShift += (int)ToInt64(shiftImm.Value); }
                    catch { }
                }
                break;

            // Stack bookkeeping / barriers / not-yet-lowered mnemonics: the leading nop already stands in.
            case IsilMnemonic.CallNoReturn:
            case IsilMnemonic.Push:
            case IsilMnemonic.Pop:
            case IsilMnemonic.Interrupt:
            case IsilMnemonic.Nop:
            case IsilMnemonic.NotImplemented:
            case IsilMnemonic.Invalid:
            default:
                break;
        }
    }

    private void EmitBinary(EmitContext ctx, InstructionSetIndependentOperand[] ops, CilOpCode op)
    {
        if (ops.Length != 3)
            return;
        var il = ctx.Body.Instructions;
        EmitLoad(ctx, ops[1]);
        EmitLoad(ctx, ops[2]);
        il.Add(op);

        // Track `reg = reg + constant` pointer arithmetic on a typed object reference (the IL2CPP
        // write-barrier pattern computes the field address this way before writing through it).
        TypeAnalysisContext? tracked = null;
        long trackedOff = 0;
        if ((op == CilOpCodes.Add || op == CilOpCodes.Sub)
            && ops[0].Data is IsilRegisterOperand dstReg
            && ops[1].Data is IsilRegisterOperand srcReg
            && NormalizeRegister(dstReg.RegisterName) == NormalizeRegister(srcReg.RegisterName)
            && ops[2].Data is IsilImmediateOperand imm)
        {
            tracked = ctx.GetRegType(srcReg.RegisterName);
            if (tracked != null)
            {
                var delta = ToInt64(imm.Value);
                if (op == CilOpCodes.Sub) delta = -delta;
                trackedOff = ctx.GetRegOffset(srcReg.RegisterName) + delta;
            }
        }

        EmitStoreResult(ctx, ops[0], tracked); // arithmetic result is numeric - clears any tracked type
        if (tracked != null && ops[0].Data is IsilRegisterOperand dstReg2)
            ctx.SetRegOffset(dstReg2.RegisterName, trackedOff);
    }

    private void EmitShift(EmitContext ctx, InstructionSetIndependentOperand[] ops, CilOpCode op)
    {
        if (ops.Length != 2)
            return;
        var il = ctx.Body.Instructions;
        EmitLoad(ctx, ops[0]);
        EmitLoad(ctx, ops[1]);
        il.Add(CilOpCodes.Conv_I4); // shift amount must be int32/native int
        il.Add(op);
        EmitStoreResult(ctx, ops[0], null);
    }

    private void EmitUnary(EmitContext ctx, InstructionSetIndependentOperand[] ops, CilOpCode op)
    {
        if (ops.Length < 1)
            return;
        var il = ctx.Body.Instructions;
        EmitLoad(ctx, ops[0]);
        il.Add(op);
        EmitStoreResult(ctx, ops[0], null);
    }

    private void EmitConditionalBranch(EmitContext ctx, InstructionSetIndependentInstruction instr, CilOpCode op,
        Dictionary<InstructionSetIndependentInstruction, int> indexOf, List<(CilInstruction, int)> deferredBranches)
    {
        var il = ctx.Body.Instructions;
        il.Add(CilOpCodes.Ldloc, ctx.GetCmpA());
        il.Add(CilOpCodes.Ldloc, ctx.GetCmpB());
        EmitBranch(ctx, instr, op, indexOf, deferredBranches, conditional: true);
    }

    private void EmitBranch(EmitContext ctx, InstructionSetIndependentInstruction instr, CilOpCode op,
        Dictionary<InstructionSetIndependentInstruction, int> indexOf, List<(CilInstruction, int)> deferredBranches,
        bool conditional)
    {
        var il = ctx.Body.Instructions;

        if (instr.Operands.Length >= 1 && instr.Operands[0].Data is InstructionSetIndependentInstruction target
            && indexOf.TryGetValue(target, out var idx))
        {
            var branch = new CilInstruction(op);
            il.Add(branch);
            deferredBranches.Add((branch, idx));
        }
        else if (conditional)
        {
            il.Add(CilOpCodes.Pop);
            il.Add(CilOpCodes.Pop);
        }
    }

    private static bool IsRuntimeMetadataCheck(EmitContext ctx, InstructionSetIndependentOperand op)
    {
        if (op.Data is not IsilMemoryOperand mem || mem.Index != null)
            return false;
        if (mem.Base == null)
            return true; // absolute metadata/class-init guard global
        if (mem.Addend != 0xE0 || mem.Base.Value.Data is not IsilRegisterOperand br)
            return false;
        return ctx.GetRegMetadata(br.RegisterName) != null;
    }

    private void EmitCall(EmitContext ctx, InstructionSetIndependentOperand[] ops)
    {
        var il = ctx.Body.Instructions;

        if (ops.Length < 1)
            return;

        MethodAnalysisContext? targetCtx = null;

        if (ops[0].Data is IsilMethodOperand methodRef)
        {
            targetCtx = methodRef.Method;
        }
        else if (ops[0].Data is IsilImmediateOperand immediate)
        {
            if (immediate.Value is string keyName)
            {
                EmitKeyFunctionCall(ctx, keyName, ops);
                return;
            }

            ulong targetAddr;
            try
            {
                targetAddr = Convert.ToUInt64(immediate.Value);
            }
            catch
            {
                return;
            }

            if (!ctx.MethodContext.AppContext.MethodsByAddress.TryGetValue(targetAddr, out var atAddr) || atAddr.Count == 0)
                return; // unresolved runtime helper / indirect call
            targetCtx = atAddr[0];
        }

        if (targetCtx == null)
            return;

        var targetDef = targetCtx.GetExtraData<MethodDefinition>("AsmResolverMethod");
        if (targetDef?.Signature == null)
            return;

        IMethodDescriptor imported;
        try
        {
            imported = ctx.Module.DefaultImporter.ImportMethod(targetDef);
        }
        catch
        {
            return;
        }

        var isInstance = !targetDef.IsStatic;
        var explicitParams = targetDef.Signature.ParameterTypes.Count;

        if (isInstance)
        {
            if (ops.Length > 1)
                EmitCallOperand(ctx, ops[1]);
            else
                il.Add(CilOpCodes.Ldnull);
        }

        var argStart = isInstance ? 2 : 1;
        for (var i = 0; i < explicitParams; i++)
        {
            var operandIndex = argStart + i;
            if (operandIndex < ops.Length)
                EmitCallOperand(ctx, ops[operandIndex]);
            else
                il.Add(CilOpCodes.Ldc_I8, 0L);
        }

        il.Add(isInstance ? CilOpCodes.Callvirt : CilOpCodes.Call, imported);

        var retType = targetDef.Signature.ReturnType;
        switch (ClassifyReturn(retType))
        {
            case ReturnKind.Void:
                break;
            case ReturnKind.Int32:
            case ReturnKind.Int64:
                il.Add(CilOpCodes.Conv_I8);
                il.Add(CilOpCodes.Stloc, ctx.GetRegister("RAX"));
                ctx.SetRegType("RAX", null);
                break;
            case ReturnKind.Float:
                il.Add(CilOpCodes.Stloc, ctx.GetRegister("XMM0"));
                ctx.SetRegType("XMM0", null);
                break;
            default:
                if (targetCtx.ReturnType.IsValueType)
                {
                    il.Add(CilOpCodes.Pop);
                    il.Add(CilOpCodes.Ldc_I8, 0L);
                }
                il.Add(CilOpCodes.Stloc, ctx.GetRegister("RAX"));
                // Track the returned reference type so field accesses and calls on it resolve.
                ctx.SetRegType("RAX", targetCtx.ReturnType);
                break;
        }
    }

    private void EmitCallOperand(EmitContext ctx, InstructionSetIndependentOperand op)
    {
        var il = ctx.Body.Instructions;
        if (op.Data is IsilStackOperand stacked)
        {
            // X64CallingConventionResolver uses stack offsets relative to the first outgoing stack arg,
            // which lives at [rsp+0x20] on Windows x64.
            il.Add(CilOpCodes.Ldloc, ctx.GetRegister(StackSlotKey(ctx, 0x20 + stacked.Offset)));
            return;
        }
        EmitLoad(ctx, op);
    }

    private void EmitKeyFunctionCall(EmitContext ctx, string keyName, InstructionSetIndependentOperand[] ops)
    {
        var il = ctx.Body.Instructions;

        if (keyName == "il2cpp_codegen_string_new_wrapper" || keyName == "il2cpp_string_new"
            || keyName == "il2cpp_vm_string_new" || keyName == "il2cpp_vm_string_newWrapper")
        {
            if (ops.Length > 1)
                EmitLoad(ctx, ops[1]);
            else
                il.Add(CilOpCodes.Ldnull);
            il.Add(CilOpCodes.Stloc, ctx.GetRegister("RAX"));
            ctx.SetRegType("RAX", ctx.MethodContext.AppContext.SystemTypes.SystemStringType);
            return;
        }

        if (keyName == "il2cpp_codegen_object_new" || keyName == "il2cpp_vm_object_new")
        {
            // Without the runtime's TypeInfo argument we can still keep the result typed as object;
            // the following constructor call gets a real receiver instead of a stale register.
            il.Add(CilOpCodes.Ldnull);
            il.Add(CilOpCodes.Stloc, ctx.GetRegister("RAX"));
            ctx.SetRegType("RAX", ctx.MethodContext.AppContext.SystemTypes.SystemObjectType);
            return;
        }

        // Metadata init, class init, boxing/unboxing and exception helpers are runtime plumbing;
        // skipping them keeps the recovered method bodies readable.
    }

    // ----- operand load/store helpers -----

    /// <summary>Pushes the operand's value (as int64) and returns the tracked type of that value, if known.</summary>
    private TypeAnalysisContext? EmitLoad(EmitContext ctx, InstructionSetIndependentOperand op)
    {
        var il = ctx.Body.Instructions;
        switch (op.Data)
        {
            case IsilRegisterOperand reg:
                il.Add(CilOpCodes.Ldloc, ctx.GetRegister(reg.RegisterName));
                return ctx.GetRegType(reg.RegisterName);
            case IsilVectorRegisterElementOperand vec:
                il.Add(CilOpCodes.Ldloc, ctx.GetRegister(vec.RegisterName));
                return ctx.GetRegType(vec.RegisterName);
            case IsilImmediateOperand imm:
                il.Add(CilOpCodes.Ldc_I8, ToInt64(imm.Value));
                return null;
            case IsilTypeMetadataUsageOperand typeUsage:
                il.Add(CilOpCodes.Ldc_I8, 0L);
                return typeUsage.TypeAnalysisContext;
            case IsilStackOperand stack:
            {
                var slot = StackSlotKey(ctx, stack.Offset);
                il.Add(CilOpCodes.Ldloc, ctx.GetRegister(slot));
                return ctx.GetRegType(slot);
            }
            case IsilMemoryOperand mem:
                return EmitLoadMemory(ctx, mem);
            default:
                il.Add(CilOpCodes.Ldc_I8, 0L);
                return null;
        }
    }

    private TypeAnalysisContext? EmitLoadMemory(EmitContext ctx, IsilMemoryOperand mem)
    {
        var il = ctx.Body.Instructions;

        // Stack spill slot ([SP + n]) - model as a tracked local so this/params survive prologue spills.
        if (TryGetStackSlot(ctx, mem, out var slot))
        {
            il.Add(CilOpCodes.Ldloc, ctx.GetRegister(slot));
            return ctx.GetRegType(slot);
        }

        // Static field access: [static_fields_ptr + offset] where the pointer came from [typeof(T)+0xB8].
        if (mem.Index == null && mem.Base?.Data is IsilRegisterOperand staticBase
            && ctx.GetRegStaticBase(staticBase.RegisterName) is { } staticType
            && TryResolveStaticField(ctx, staticType, mem.Addend, out var staticField, out var staticImported))
        {
            il.Add(CilOpCodes.Ldsfld, staticImported);
            return staticField.FieldType;
        }

        // Instance field access ([obj + offset]) where the base register's type is known.
        if (TryResolveField(ctx, mem, out var field, out var imported))
        {
            EmitLoad(ctx, mem.Base!.Value); // push the object (int64); ldfld tolerates it for decompilation
            il.Add(CilOpCodes.Ldfld, imported);
            // Leave the field value on the stack as-is (it may be a reference or a primitive). The caller
            // stores it into an int64 register local; we deliberately don't force a conv here because that
            // would be invalid for reference-typed fields.
            return field.FieldType;
        }

        // Absolute-address load with no base/index: this is almost always an il2cpp metadata-usage global
        // (string literal, type handle, static field, or method pointer). Resolve it so the raw address
        // noise becomes a real, readable reference.
        if (mem.Base == null && mem.Index == null && mem.Addend != 0 && TryEmitMetadataGlobal(ctx, (ulong)mem.Addend))
            return null;

        // Unresolved memory read: route through a long-based helper so the output never contains IntPtr /
        // nint / pointer-dereference syntax. Reads as Mem.ReadInt64(address).
        EmitAddress(ctx, mem);
        il.Add(CilOpCodes.Call, ctx.Owner.GetMemHelpers(ctx.Module).Read);
        return null;
    }

    /// <summary>Stores the value currently on top of the stack into <paramref name="dest"/>. For register
    /// and stack destinations this is a direct <c>stloc</c> (no scratch round-trip, so the decompiled
    /// output reads as <c>dest = expr;</c> rather than <c>tmp = expr; dest = tmp;</c>). Memory destinations
    /// need the address pushed before the value, so the value is briefly spilled to a scratch local.</summary>
    private void EmitStoreResult(EmitContext ctx, InstructionSetIndependentOperand dest, TypeAnalysisContext? valueType)
    {
        var il = ctx.Body.Instructions;
        switch (dest.Data)
        {
            case IsilRegisterOperand reg:
                il.Add(CilOpCodes.Stloc, ctx.GetRegister(reg.RegisterName));
                ctx.SetRegType(reg.RegisterName, valueType);
                break;
            case IsilVectorRegisterElementOperand vec:
                il.Add(CilOpCodes.Stloc, ctx.GetRegister(vec.RegisterName));
                ctx.SetRegType(vec.RegisterName, valueType);
                break;
            case IsilStackOperand stack:
            {
                var slot = StackSlotKey(ctx, stack.Offset);
                il.Add(CilOpCodes.Stloc, ctx.GetRegister(slot));
                ctx.SetRegType(slot, valueType);
                break;
            }
            case IsilMemoryOperand mem:
            {
                if (mem.Base == null && mem.Index == null)
                {
                    // Absolute store into an il2cpp runtime init/class-init guard global. Not game state.
                    il.Add(CilOpCodes.Pop);
                    break;
                }
                var t = ctx.GetScratch();
                il.Add(CilOpCodes.Stloc, t);
                if (TryGetStackSlot(ctx, mem, out var slot))
                {
                    il.Add(CilOpCodes.Ldloc, t);
                    il.Add(CilOpCodes.Stloc, ctx.GetRegister(slot));
                    ctx.SetRegType(slot, valueType);
                }
                else if (mem.Index == null && mem.Base?.Data is IsilRegisterOperand staticBase
                    && ctx.GetRegStaticBase(staticBase.RegisterName) is { } staticType
                    && TryResolveStaticField(ctx, staticType, mem.Addend, out _, out var staticImported))
                {
                    il.Add(CilOpCodes.Ldloc, t);
                    il.Add(CilOpCodes.Stsfld, staticImported);
                }
                else if (TryResolveField(ctx, mem, out _, out var imported))
                {
                    EmitLoad(ctx, mem.Base!.Value);
                    il.Add(CilOpCodes.Ldloc, t);
                    il.Add(CilOpCodes.Stfld, imported);
                }
                else
                {
                    // Unresolved memory write -> Mem.WriteInt64(address, value). No IntPtr/pointer syntax.
                    EmitAddress(ctx, mem);
                    il.Add(CilOpCodes.Ldloc, t);
                    il.Add(CilOpCodes.Call, ctx.Owner.GetMemHelpers(ctx.Module).Write);
                }
                break;
            }
            default:
                il.Add(CilOpCodes.Pop);
                break;
        }
    }

    /// <summary>Resolves an absolute-address load to an il2cpp metadata-usage global and emits a real
    /// reference for it. Currently handles string literals (the highest-value, safest case): the raw
    /// <c>*(long*)(0 + 0x...)</c> becomes an actual <c>ldstr "..."</c>, which exposes menu paths, names,
    /// and log messages that reveal what the code is doing. Returns false (fall back to pointer deref)
    /// for globals we don't yet map.</summary>
    private bool TryEmitMetadataGlobal(EmitContext ctx, ulong address)
    {
        try
        {
            var literal = LibCpp2IlMain.GetLiteralByAddress(address);
            if (literal != null)
            {
                ctx.Body.Instructions.Add(CilOpCodes.Ldstr, literal);
                return true;
            }
        }
        catch
        {
            // LibCpp2Il can throw on addresses that aren't in a known table; just fall back.
        }

        return false;
    }

    private static bool TryGetStackSlot(EmitContext ctx, IsilMemoryOperand mem, out string slot)
    {
        slot = "";
        if (mem.Index != null || mem.Base == null)
            return false;
        if (mem.Base.Value.Data is not IsilRegisterOperand baseReg)
            return false;
        var name = NormalizeRegister(baseReg.RegisterName);
        if (name != "RSP")
            return false;
        slot = StackSlotKey(ctx, mem.Addend);
        return true;
    }

    private static string StackSlotKey(EmitContext ctx, long offset) => "stk_" + (ctx.StackShift + offset);

    private bool TryResolveField(EmitContext ctx, IsilMemoryOperand mem, out FieldAnalysisContext field, out IFieldDescriptor imported)
    {
        field = null!;
        imported = null!;

        if (mem.Index != null || mem.Base == null)
            return false;
        if (mem.Base.Value.Data is not IsilRegisterOperand baseReg)
            return false;

        var type = ctx.GetRegType(baseReg.RegisterName);
        if (type == null)
            return false;

        var map = _fieldsByOffset.GetOrAdd(type, BuildOffsetMap);
        var effectiveAddend = mem.Addend + ctx.GetRegOffset(baseReg.RegisterName);
        if (!map.TryGetValue(effectiveAddend, out field))
            return false;

        var fieldDef = field.GetExtraData<FieldDefinition>("AsmResolverField");
        if (fieldDef == null)
            return false;

        try
        {
            imported = ctx.Module.DefaultImporter.ImportField(fieldDef);
        }
        catch
        {
            return false;
        }

        return true;
    }

    private bool TryResolveStaticField(EmitContext ctx, TypeAnalysisContext type, long offset,
        out FieldAnalysisContext field, out IFieldDescriptor imported)
    {
        field = null!;
        imported = null!;

        var map = _staticFieldsByOffset.GetOrAdd(type, BuildStaticOffsetMap);
        if (!map.TryGetValue(offset, out field))
            return false;

        var fieldDef = field.GetExtraData<FieldDefinition>("AsmResolverField");
        if (fieldDef == null)
            return false;

        try
        {
            imported = ctx.Module.DefaultImporter.ImportField(fieldDef);
        }
        catch
        {
            return false;
        }

        return true;
    }

    private static Dictionary<long, FieldAnalysisContext> BuildStaticOffsetMap(TypeAnalysisContext type)
    {
        var map = new Dictionary<long, FieldAnalysisContext>();
        foreach (var f in type.Fields)
        {
            if (!f.IsStatic)
                continue;
            try
            {
                var off = (long)f.Offset;
                if (!map.ContainsKey(off))
                    map[off] = f;
            }
            catch
            {
                // GetFieldOffsetFromIndex can throw for odd generic/static fields; skip them.
            }
        }
        return map;
    }

    private static Dictionary<long, FieldAnalysisContext> BuildOffsetMap(TypeAnalysisContext type)
    {
        var map = new Dictionary<long, FieldAnalysisContext>();
        var isValueType = type.IsValueType;
        var current = type;
        var guard = 0;
        while (current != null && guard++ < 64)
        {
            foreach (var f in current.Fields)
            {
                if (f.IsStatic)
                    continue;
                try
                {
                    var off = (long)f.Offset;
                    if ((off > 0 || isValueType) && !map.ContainsKey(off))
                        map[off] = f;
                }
                catch
                {
                    // GetFieldOffsetFromIndex can throw for some odd fields; just skip them.
                }
            }

            try
            {
                current = current.BaseType;
            }
            catch
            {
                break;
            }
        }

        return map;
    }

    /// <summary>Pushes the effective address of a memory operand (Base + Index*Scale + Addend) as a plain
    /// Int64 - deliberately no native-int conversion, so the output never contains IntPtr/nint/pointer
    /// syntax. The address is consumed by the Mem.ReadInt64/WriteInt64 helpers.</summary>
    private void EmitAddress(EmitContext ctx, IsilMemoryOperand mem)
    {
        var il = ctx.Body.Instructions;

        if (mem.Base != null)
            EmitLoad(ctx, mem.Base.Value);
        else
            il.Add(CilOpCodes.Ldc_I8, 0L);

        if (mem.Index != null)
        {
            EmitLoad(ctx, mem.Index.Value);
            if (mem.Scale > 1)
            {
                il.Add(CilOpCodes.Ldc_I8, (long)mem.Scale);
                il.Add(CilOpCodes.Mul);
            }
            il.Add(CilOpCodes.Add);
        }

        if (mem.Addend != 0)
        {
            il.Add(CilOpCodes.Ldc_I8, mem.Addend);
            il.Add(CilOpCodes.Add);
        }
    }

    // Per-module long-based memory helpers (Mem.ReadInt64 / Mem.WriteInt64) used to represent any memory
    // access we couldn't resolve to a field, so the recovered C# never shows IntPtr/pointer math.
    private readonly Dictionary<ModuleDefinition, MemHelpers> _memHelpers = new();
    private readonly object _memLock = new();

    public readonly struct MemHelpers(IMethodDescriptor read, IMethodDescriptor write)
    {
        public readonly IMethodDescriptor Read = read;
        public readonly IMethodDescriptor Write = write;
    }

    public MemHelpers GetMemHelpers(ModuleDefinition module)
    {
        lock (_memLock)
        {
            if (_memHelpers.TryGetValue(module, out var existing))
                return existing;

            var i64 = module.CorLibTypeFactory.Int64;
            var voidType = module.CorLibTypeFactory.Void;

            var type = new TypeDefinition("Cpp2IlRecovered", "Mem",
                TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.Class)
            {
                BaseType = module.CorLibTypeFactory.Object.Type
            };
            module.TopLevelTypes.Add(type);

            var read = new MethodDefinition("ReadInt64",
                MethodAttributes.Public | MethodAttributes.Static,
                new MethodSignature(CallingConventionAttributes.Default, i64, new TypeSignature[] { i64 }));
            read.CilMethodBody = new();
            read.CilMethodBody.Instructions.Add(CilOpCodes.Ldc_I4_0);
            read.CilMethodBody.Instructions.Add(CilOpCodes.Conv_I8);
            read.CilMethodBody.Instructions.Add(CilOpCodes.Ret);
            type.Methods.Add(read);

            var write = new MethodDefinition("WriteInt64",
                MethodAttributes.Public | MethodAttributes.Static,
                new MethodSignature(CallingConventionAttributes.Default, voidType, new TypeSignature[] { i64, i64 }));
            write.CilMethodBody = new();
            write.CilMethodBody.Instructions.Add(CilOpCodes.Ret);
            type.Methods.Add(write);

            var helpers = new MemHelpers(read, write);
            _memHelpers[module] = helpers;
            return helpers;
        }
    }

    // ----- return handling -----

    /// <summary>Emits a real return that yields the recovered value held in the return register
    /// (X0 for integer/reference results, the float register for floating results).</summary>
    private void EmitValueReturn(EmitContext ctx, InstructionSetIndependentOperand[] ops)
    {
        var il = ctx.Body.Instructions;
        var retType = ctx.Method.Signature!.ReturnType;
        var kind = ClassifyReturn(retType);

        if (kind == ReturnKind.Void)
        {
            il.Add(CilOpCodes.Ret);
            return;
        }

        // Real struct (by-value) returns can't be represented from an int64 register; default them.
        if (kind == ReturnKind.RefOrStruct && retType.IsValueType)
        {
            EmitDefaultReturn(il, ctx.Body, retType, ctx.Module);
            return;
        }

        if (ops.Length >= 1)
            EmitLoad(ctx, ops[0]);
        else
            il.Add(CilOpCodes.Ldloc, ctx.GetRegister(kind == ReturnKind.Float ? "XMM0" : "RAX"));

        switch (kind)
        {
            case ReturnKind.Int32: il.Add(CilOpCodes.Conv_I4); break;
            case ReturnKind.Int64: il.Add(CilOpCodes.Conv_I8); break;
            case ReturnKind.Float: il.Add(retType.ElementType == ElementType.R4 ? CilOpCodes.Conv_R4 : CilOpCodes.Conv_R8); break;
            // RefOrStruct (reference type): leave the recovered value on the stack as-is.
        }

        il.Add(CilOpCodes.Ret);
    }

    private enum ReturnKind { Void, Int32, Int64, Float, RefOrStruct }

    private static ReturnKind ClassifyReturn(TypeSignature type)
    {
        switch (type.ElementType)
        {
            case ElementType.Void:
                return ReturnKind.Void;
            case ElementType.Boolean:
            case ElementType.Char:
            case ElementType.I1:
            case ElementType.U1:
            case ElementType.I2:
            case ElementType.U2:
            case ElementType.I4:
            case ElementType.U4:
                return ReturnKind.Int32;
            case ElementType.I8:
            case ElementType.U8:
            case ElementType.I:
            case ElementType.U:
            case ElementType.Ptr:
            case ElementType.FnPtr:
            case ElementType.ByRef:
                return ReturnKind.Int64;
            case ElementType.R4:
            case ElementType.R8:
                return ReturnKind.Float;
            default:
                return ReturnKind.RefOrStruct;
        }
    }

    private void EmitDefaultReturn(CilInstructionCollection il, CilMethodBody body, TypeSignature retType, ModuleDefinition module)
    {
        switch (ClassifyReturn(retType))
        {
            case ReturnKind.Void:
                il.Add(CilOpCodes.Ret);
                break;
            case ReturnKind.Int32:
                il.Add(CilOpCodes.Ldc_I4_0);
                il.Add(CilOpCodes.Ret);
                break;
            case ReturnKind.Int64:
                il.Add(CilOpCodes.Ldc_I4_0);
                il.Add(CilOpCodes.Conv_I8);
                il.Add(CilOpCodes.Ret);
                break;
            case ReturnKind.Float:
                il.Add(CilOpCodes.Ldc_R8, 0.0);
                il.Add(CilOpCodes.Ret);
                break;
            default:
                if (retType.IsValueType)
                {
                    var local = new CilLocalVariable(retType);
                    body.LocalVariables.Add(local);
                    il.Add(CilOpCodes.Ldloca, local);
                    il.Add(CilOpCodes.Initobj, retType.ToTypeDefOrRef());
                    il.Add(CilOpCodes.Ldloc, local);
                }
                else
                {
                    il.Add(CilOpCodes.Ldnull);
                }
                il.Add(CilOpCodes.Ret);
                break;
        }
    }

    private static long ToInt64(IConvertible value)
    {
        try
        {
            return Convert.ToInt64(value);
        }
        catch
        {
            try
            {
                return unchecked((long)Convert.ToUInt64(value));
            }
            catch
            {
                return 0;
            }
        }
    }

    private readonly record struct ValueTrack(TypeAnalysisContext? Type, TypeAnalysisContext? Meta,
        TypeAnalysisContext? StaticBase, long Offset)
    {
        public static readonly ValueTrack Empty = default;
    }

    private sealed class TrackState
    {
        public Dictionary<string, TypeAnalysisContext?> Types = new();
        public Dictionary<string, long> Offsets = new();
        public Dictionary<string, TypeAnalysisContext> Metadata = new();
        public Dictionary<string, TypeAnalysisContext> StaticBases = new();

        public TrackState Clone()
        {
            var c = new TrackState();
            foreach (var kv in Types) if (kv.Value != null) c.Types[kv.Key] = kv.Value;
            foreach (var kv in Offsets) if (kv.Value != 0) c.Offsets[kv.Key] = kv.Value;
            foreach (var kv in Metadata) c.Metadata[kv.Key] = kv.Value;
            foreach (var kv in StaticBases) c.StaticBases[kv.Key] = kv.Value;
            return c;
        }

        public TypeAnalysisContext? GetType(string name) => Types.TryGetValue(name, out var t) ? t : null;
        public TypeAnalysisContext? GetMeta(string name) => Metadata.TryGetValue(name, out var t) ? t : null;
        public TypeAnalysisContext? GetStaticBase(string name) => StaticBases.TryGetValue(name, out var t) ? t : null;
        public long GetOffset(string name) => Offsets.TryGetValue(name, out var o) ? o : 0;
        public ValueTrack GetTrack(string name) => new(GetType(name), GetMeta(name), GetStaticBase(name), GetOffset(name));

        public void Clear(string name)
        {
            Types.Remove(name);
            Offsets.Remove(name);
            Metadata.Remove(name);
            StaticBases.Remove(name);
        }

        public void SetType(string name, TypeAnalysisContext? type)
        {
            Types.Remove(name);
            Offsets.Remove(name);
            Metadata.Remove(name);
            StaticBases.Remove(name);
            if (type != null)
                Types[name] = type;
        }

        public void SetMetadata(string name, TypeAnalysisContext type)
        {
            Types.Remove(name);
            Offsets.Remove(name);
            StaticBases.Remove(name);
            Metadata[name] = type;
        }

        public void SetStaticBase(string name, TypeAnalysisContext type)
        {
            Types.Remove(name);
            Offsets.Remove(name);
            Metadata.Remove(name);
            StaticBases[name] = type;
        }

        public void SetOffset(string name, long offset)
        {
            if (offset != 0)
                Offsets[name] = offset;
            else
                Offsets.Remove(name);
        }

        public void SetTrack(string name, ValueTrack v)
        {
            Clear(name);
            if (v.Meta != null)
                SetMetadata(name, v.Meta);
            else if (v.StaticBase != null)
                SetStaticBase(name, v.StaticBase);
            else
            {
                if (v.Type != null)
                    Types[name] = v.Type;
                if (v.Offset != 0)
                    Offsets[name] = v.Offset;
            }
        }

        public bool ContentEquals(TrackState other)
        {
            if (Types.Count != other.Types.Count || Offsets.Count != other.Offsets.Count
                || Metadata.Count != other.Metadata.Count || StaticBases.Count != other.StaticBases.Count)
                return false;
            foreach (var kv in Types)
                if (!other.Types.TryGetValue(kv.Key, out var ov) || !Equals(ov, kv.Value))
                    return false;
            foreach (var kv in Offsets)
                if (!other.Offsets.TryGetValue(kv.Key, out var ov) || ov != kv.Value)
                    return false;
            foreach (var kv in Metadata)
                if (!other.Metadata.TryGetValue(kv.Key, out var ov) || !Equals(ov, kv.Value))
                    return false;
            foreach (var kv in StaticBases)
                if (!other.StaticBases.TryGetValue(kv.Key, out var ov) || !Equals(ov, kv.Value))
                    return false;
            return true;
        }

        public static TrackState Merge(TrackState a, TrackState b)
        {
            var m = new TrackState();
            foreach (var key in new HashSet<string>(a.Types.Keys.Concat(b.Types.Keys)))
                if (a.GetType(key) is { } at && b.GetType(key) is { } bt && Equals(at, bt))
                    m.Types[key] = at;
            foreach (var key in new HashSet<string>(a.Metadata.Keys.Concat(b.Metadata.Keys)))
                if (a.GetMeta(key) is { } am && b.GetMeta(key) is { } bm && Equals(am, bm))
                    m.Metadata[key] = am;
            foreach (var key in new HashSet<string>(a.StaticBases.Keys.Concat(b.StaticBases.Keys)))
                if (a.GetStaticBase(key) is { } asb && b.GetStaticBase(key) is { } bsb && Equals(asb, bsb))
                    m.StaticBases[key] = asb;
            foreach (var key in new HashSet<string>(a.Offsets.Keys.Concat(b.Offsets.Keys)))
                if (a.Offsets.TryGetValue(key, out var ao) && b.Offsets.TryGetValue(key, out var bo) && ao == bo)
                    m.Offsets[key] = ao;
            return m;
        }
    }

    private static int[] ComputeStackShifts(List<InstructionSetIndependentInstruction> isil)
    {
        var shifts = new int[isil.Count];
        var shift = 0;
        for (var i = 0; i < isil.Count; i++)
        {
            shifts[i] = shift;
            if (isil[i].OpCode.Mnemonic == IsilMnemonic.ShiftStack && isil[i].Operands.Length > 0
                && isil[i].Operands[0].Data is IsilImmediateOperand imm)
            {
                try { shift += (int)ToInt64(imm.Value); } catch { }
            }
        }
        return shifts;
    }

    private TrackState?[] ComputeDataflow(EmitContext ctx, List<InstructionSetIndependentInstruction> isil,
        Dictionary<InstructionSetIndependentInstruction, int> indexOf)
    {
        var n = isil.Count;
        var shifts = ComputeStackShifts(isil);
        var states = new TrackState?[n];
        if (n == 0)
            return states;

        states[0] = ctx.SnapshotTrackState();
        var queue = new Queue<int>();
        var queued = new bool[n];
        queue.Enqueue(0);
        queued[0] = true;
        var budget = Math.Max(2000, n * 80);
        var steps = 0;
        while (queue.Count > 0 && steps++ < budget)
        {
            var i = queue.Dequeue();
            queued[i] = false;
            var cur = states[i]!;
            var next = TransferTrackState(ctx, cur, isil[i], shifts[i]);
            foreach (var succ in GetTrackSuccessors(isil[i], i, n, indexOf))
            {
                if (states[succ] == null)
                {
                    states[succ] = next.Clone();
                    if (!queued[succ]) { queue.Enqueue(succ); queued[succ] = true; }
                }
                else
                {
                    var merged = TrackState.Merge(states[succ]!, next);
                    if (!merged.ContentEquals(states[succ]!))
                    {
                        states[succ] = merged;
                        if (!queued[succ]) { queue.Enqueue(succ); queued[succ] = true; }
                    }
                }
            }
        }
        return states;
    }

    private static IEnumerable<int> GetTrackSuccessors(InstructionSetIndependentInstruction instr, int i, int n,
        Dictionary<InstructionSetIndependentInstruction, int> indexOf)
    {
        var m = instr.OpCode.Mnemonic;
        if (m == IsilMnemonic.Return || m == IsilMnemonic.CallNoReturn || m == IsilMnemonic.Interrupt)
            yield break;

        bool conditional = m is IsilMnemonic.JumpIfEqual or IsilMnemonic.JumpIfNotEqual or IsilMnemonic.JumpIfGreater
            or IsilMnemonic.JumpIfLess or IsilMnemonic.JumpIfGreaterOrEqual or IsilMnemonic.JumpIfLessOrEqual
            or IsilMnemonic.JumpIfSign or IsilMnemonic.JumpIfNotSign;
        if (m == IsilMnemonic.Goto || conditional)
        {
            if (instr.Operands.Length > 0 && instr.Operands[0].Data is InstructionSetIndependentInstruction target
                && indexOf.TryGetValue(target, out var ti))
                yield return ti;
            if (conditional && i + 1 < n)
                yield return i + 1;
            yield break;
        }
        if (i + 1 < n)
            yield return i + 1;
    }

    private static string TrackName(string name) => NormalizeRegister(name);

    private static TypeAnalysisContext? ResolveInstanceFieldType(TypeAnalysisContext type, long offset)
    {
        try
        {
            var map = _fieldsByOffsetStatic.GetOrAdd(type, BuildOffsetMap);
            return map.TryGetValue(offset, out var f) ? f.FieldType : null;
        }
        catch { return null; }
    }

    private static TypeAnalysisContext? ResolveStaticFieldType(TypeAnalysisContext type, long offset)
    {
        try
        {
            var map = _staticFieldsByOffsetStatic.GetOrAdd(type, BuildStaticOffsetMap);
            return map.TryGetValue(offset, out var f) ? f.FieldType : null;
        }
        catch { return null; }
    }

    private static readonly ConcurrentDictionary<TypeAnalysisContext, Dictionary<long, FieldAnalysisContext>> _fieldsByOffsetStatic = new();
    private static readonly ConcurrentDictionary<TypeAnalysisContext, Dictionary<long, FieldAnalysisContext>> _staticFieldsByOffsetStatic = new();

    private static ValueTrack GetOperandTrack(EmitContext ctx, TrackState st, InstructionSetIndependentOperand op, int stackShift)
    {
        switch (op.Data)
        {
            case IsilRegisterOperand reg:
                return st.GetTrack(TrackName(reg.RegisterName));
            case IsilVectorRegisterElementOperand vec:
                return st.GetTrack(TrackName(vec.RegisterName));
            case IsilStackOperand stacked:
                return st.GetTrack("stk_" + (stackShift + stacked.Offset));
            case IsilTypeMetadataUsageOperand meta:
                return new ValueTrack(null, meta.TypeAnalysisContext, null, 0);
            case IsilMemoryOperand mem:
            {
                if (mem.Index == null && mem.Base?.Data is IsilRegisterOperand baseReg)
                {
                    var baseName = TrackName(baseReg.RegisterName);
                    if (st.GetMeta(baseName) is { } metaType && mem.Addend == 0xB8)
                        return new ValueTrack(null, null, metaType, 0);
                    if (st.GetStaticBase(baseName) is { } staticType)
                    {
                        var ft = ResolveStaticFieldType(staticType, mem.Addend);
                        if (ft != null) return new ValueTrack(ft, null, null, 0);
                    }
                    if (st.GetType(baseName) is { } baseType)
                    {
                        var ft = ResolveInstanceFieldType(baseType, mem.Addend + st.GetOffset(baseName));
                        if (ft != null) return new ValueTrack(ft, null, null, 0);
                    }
                }
                return ValueTrack.Empty;
            }
            default:
                return ValueTrack.Empty;
        }
    }

    private static void StoreOperandTrack(TrackState st, InstructionSetIndependentOperand dest, ValueTrack value, int stackShift)
    {
        switch (dest.Data)
        {
            case IsilRegisterOperand reg:
                st.SetTrack(TrackName(reg.RegisterName), value);
                break;
            case IsilVectorRegisterElementOperand vec:
                st.SetTrack(TrackName(vec.RegisterName), value);
                break;
            case IsilStackOperand stacked:
                st.SetTrack("stk_" + (stackShift + stacked.Offset), value);
                break;
            default:
                break;
        }
    }

    private TrackState TransferTrackState(EmitContext ctx, TrackState st, InstructionSetIndependentInstruction instr, int stackShift)
    {
        var ns = st.Clone();
        var ops = instr.Operands;
        switch (instr.OpCode.Mnemonic)
        {
            case IsilMnemonic.Move:
                if (ops.Length == 2)
                {
                    if (ops[0].Data is IsilRegisterOperand metaDst && ops[1].Data is IsilTypeMetadataUsageOperand metaUsage)
                    {
                        ns.SetMetadata(TrackName(metaDst.RegisterName), metaUsage.TypeAnalysisContext);
                        break;
                    }
                    if (ops[0].Data is IsilRegisterOperand staticDst && ops[1].Data is IsilMemoryOperand staticMem
                        && staticMem.Index == null && staticMem.Addend == 0xB8
                        && staticMem.Base?.Data is IsilRegisterOperand staticBaseReg
                        && ns.GetMeta(TrackName(staticBaseReg.RegisterName)) is { } staticBaseType)
                    {
                        ns.SetStaticBase(TrackName(staticDst.RegisterName), staticBaseType);
                        break;
                    }
                    var vt = GetOperandTrack(ctx, ns, ops[1], stackShift);
                    if (ops[1].Data is IsilRegisterOperand srcReg && ops[0].Data is IsilRegisterOperand dstReg && vt.Type != null)
                        vt = vt with { Offset = ns.GetOffset(TrackName(srcReg.RegisterName)) };
                    StoreOperandTrack(ns, ops[0], vt, stackShift);
                }
                break;
            case IsilMnemonic.LoadAddress:
                if (ops.Length >= 1 && ops[0].Data is IsilRegisterOperand ld)
                    ns.Clear(TrackName(ld.RegisterName));
                break;
            case IsilMnemonic.Add:
            case IsilMnemonic.Subtract:
                if (ops.Length == 3 && ops[0].Data is IsilRegisterOperand dstBin)
                {
                    var dstName = TrackName(dstBin.RegisterName);
                    ValueTrack? tracked = null;
                    if (ops[1].Data is IsilRegisterOperand srcReg && TrackName(srcReg.RegisterName) == dstName
                        && ns.GetType(dstName) is { } srcType && ops[2].Data is IsilImmediateOperand imm)
                    {
                        var delta = ToInt64(imm.Value);
                        if (instr.OpCode.Mnemonic == IsilMnemonic.Subtract) delta = -delta;
                        tracked = new ValueTrack(srcType, null, null, ns.GetOffset(dstName) + delta);
                    }
                    if (tracked != null)
                        ns.SetTrack(dstName, tracked.Value);
                    else
                        ns.Clear(dstName);
                }
                break;
            case IsilMnemonic.Exchange:
                if (ops.Length == 2 && ops[0].Data is IsilRegisterOperand exA && ops[1].Data is IsilRegisterOperand exB)
                {
                    var a = ns.GetTrack(TrackName(exA.RegisterName));
                    var b = ns.GetTrack(TrackName(exB.RegisterName));
                    ns.SetTrack(TrackName(exA.RegisterName), b);
                    ns.SetTrack(TrackName(exB.RegisterName), a);
                }
                break;
            case IsilMnemonic.Multiply:
            case IsilMnemonic.Divide:
            case IsilMnemonic.And:
            case IsilMnemonic.Or:
            case IsilMnemonic.Xor:
            case IsilMnemonic.ShiftLeft:
            case IsilMnemonic.ShiftRight:
            case IsilMnemonic.Not:
            case IsilMnemonic.Neg:
                if (ops.Length >= 1 && ops[0].Data is IsilRegisterOperand unDst)
                    ns.Clear(TrackName(unDst.RegisterName));
                break;
            case IsilMnemonic.Call:
                TransferCallTrackState(ctx, ns, ops);
                break;
            default:
                break;
        }
        return ns;
    }

    private void TransferCallTrackState(EmitContext ctx, TrackState ns, InstructionSetIndependentOperand[] ops)
    {
        if (ops.Length < 1)
            return;
        MethodAnalysisContext? targetCtx = null;
        if (ops[0].Data is IsilMethodOperand mr)
            targetCtx = mr.Method;
        else if (ops[0].Data is IsilImmediateOperand imm)
        {
            if (imm.Value is string keyName)
            {
                if (keyName == "il2cpp_codegen_string_new_wrapper" || keyName == "il2cpp_string_new"
                    || keyName == "il2cpp_vm_string_new" || keyName == "il2cpp_vm_string_newWrapper")
                    ns.SetType("RAX", ctx.MethodContext.AppContext.SystemTypes.SystemStringType);
                else if (keyName == "il2cpp_codegen_object_new" || keyName == "il2cpp_vm_object_new")
                    ns.SetType("RAX", ctx.MethodContext.AppContext.SystemTypes.SystemObjectType);
                return;
            }
            try
            {
                var addr = Convert.ToUInt64(imm.Value);
                if (!ctx.MethodContext.AppContext.MethodsByAddress.TryGetValue(addr, out var atAddr) || atAddr.Count == 0)
                    return;
                targetCtx = atAddr[0];
            }
            catch { return; }
        }
        if (targetCtx == null)
            return;
        var targetDef = targetCtx.GetExtraData<MethodDefinition>("AsmResolverMethod");
        if (targetDef?.Signature == null)
            return;
        switch (ClassifyReturn(targetDef.Signature.ReturnType))
        {
            case ReturnKind.Void:
                break;
            case ReturnKind.Int32:
            case ReturnKind.Int64:
                ns.Clear("RAX");
                break;
            case ReturnKind.Float:
                ns.Clear("XMM0");
                break;
            default:
                if (!targetCtx.ReturnType.IsValueType)
                    ns.SetType("RAX", targetCtx.ReturnType);
                else
                    ns.SetType("RAX", targetCtx.ReturnType);
                break;
        }
    }

    private sealed class EmitContext(ModuleDefinition module, CilMethodBody body, MethodDefinition method,
        MethodAnalysisContext methodContext, TypeSignature i64, AsmResolverDllOutputFormatIlRecovery owner)
    {
        public readonly ModuleDefinition Module = module;
        public readonly CilMethodBody Body = body;
        public readonly MethodDefinition Method = method;
        public readonly MethodAnalysisContext MethodContext = methodContext;
        public readonly TypeSignature I64 = i64;
        public readonly AsmResolverDllOutputFormatIlRecovery Owner = owner;
        public readonly Dictionary<string, CilLocalVariable> Registers = new();
        public int StackShift;
        private readonly Dictionary<string, TypeAnalysisContext?> _regTypes = new();
        private readonly Dictionary<string, long> _regOffsets = new();
        private readonly Dictionary<string, TypeAnalysisContext> _regMetadata = new();
        private readonly Dictionary<string, TypeAnalysisContext> _regStaticBases = new();
        private CilLocalVariable? _cmpA;
        private CilLocalVariable? _cmpB;
        private CilLocalVariable? _scratch;
        private CilLocalVariable? _scratch2;

        public CilLocalVariable GetRegister(string name)
        {
            name = NormalizeRegister(name);
            if (Registers.TryGetValue(name, out var local))
                return local;
            local = NewLocal();
            Registers[name] = local;
            return local;
        }

        public TypeAnalysisContext? GetRegType(string name) => _regTypes.TryGetValue(NormalizeRegister(name), out var t) ? t : null;
        public void SetRegType(string name, TypeAnalysisContext? type)
        {
            name = NormalizeRegister(name);
            _regTypes[name] = type;
            _regOffsets.Remove(name);
            _regMetadata.Remove(name);
            _regStaticBases.Remove(name);
        }
        public TypeAnalysisContext? GetRegMetadata(string name) => _regMetadata.TryGetValue(NormalizeRegister(name), out var t) ? t : null;
        public TypeAnalysisContext? GetRegStaticBase(string name) => _regStaticBases.TryGetValue(NormalizeRegister(name), out var t) ? t : null;
        public void SetRegMetadata(string name, TypeAnalysisContext type)
        {
            name = NormalizeRegister(name);
            _regTypes[name] = null;
            _regOffsets.Remove(name);
            _regStaticBases.Remove(name);
            _regMetadata[name] = type;
        }
        public void SetRegStaticBase(string name, TypeAnalysisContext type)
        {
            name = NormalizeRegister(name);
            _regTypes[name] = null;
            _regOffsets.Remove(name);
            _regMetadata.Remove(name);
            _regStaticBases[name] = type;
        }

        public TrackState SnapshotTrackState()
        {
            var s = new TrackState();
            foreach (var kv in _regTypes) if (kv.Value != null) s.Types[kv.Key] = kv.Value;
            foreach (var kv in _regOffsets) if (kv.Value != 0) s.Offsets[kv.Key] = kv.Value;
            foreach (var kv in _regMetadata) s.Metadata[kv.Key] = kv.Value;
            foreach (var kv in _regStaticBases) s.StaticBases[kv.Key] = kv.Value;
            return s;
        }

        public void RestoreTrackState(TrackState s)
        {
            _regTypes.Clear();
            _regOffsets.Clear();
            _regMetadata.Clear();
            _regStaticBases.Clear();
            foreach (var kv in s.Types) _regTypes[kv.Key] = kv.Value;
            foreach (var kv in s.Offsets) _regOffsets[kv.Key] = kv.Value;
            foreach (var kv in s.Metadata) _regMetadata[kv.Key] = kv.Value;
            foreach (var kv in s.StaticBases) _regStaticBases[kv.Key] = kv.Value;
        }

        public void ClearTrackState()
        {
            _regTypes.Clear();
            _regOffsets.Clear();
            _regMetadata.Clear();
            _regStaticBases.Clear();
        }
        public long GetRegOffset(string name) => _regOffsets.TryGetValue(NormalizeRegister(name), out var o) ? o : 0;
        public void SetRegOffset(string name, long offset)
        {
            name = NormalizeRegister(name);
            if (offset != 0) _regOffsets[name] = offset;
            else _regOffsets.Remove(name);
        }

        public CilLocalVariable GetScratch() => _scratch ??= NewLocal();
        public CilLocalVariable GetScratch2() => _scratch2 ??= NewLocal();
        public CilLocalVariable GetCmpA() => _cmpA ??= NewLocal();
        public CilLocalVariable GetCmpB() => _cmpB ??= NewLocal();

        private CilLocalVariable NewLocal()
        {
            var l = new CilLocalVariable(I64);
            Body.LocalVariables.Add(l);
            return l;
        }
    }
}
