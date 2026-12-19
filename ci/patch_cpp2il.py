import sys

p = sys.argv[1]
s = open(p, encoding='utf-8').read()
old = '''    protected override void FillMethodBody(MethodDefinition methodDefinition, MethodAnalysisContext methodContext)
    {
        if (!methodDefinition.IsManagedMethodWithBody())
            return;
'''
new = '''    protected override void FillMethodBody(MethodDefinition methodDefinition, MethodAnalysisContext methodContext)
    {
        if (!methodDefinition.IsManagedMethodWithBody())
            return;
        var asmName = methodContext.DeclaringType.DeclaringAssembly.Name;
        if (asmName != "Assembly-CSharp" && asmName != "Assembly-CSharp-firstpass")
            return;
'''
if old not in s:
    raise SystemExit('pattern not found in ' + p)
if 'Assembly-CSharp-firstpass' in s:
    print('already patched')
else:
    open(p, 'w', encoding='utf-8').write(s.replace(old, new, 1))
    print('patched', p)
