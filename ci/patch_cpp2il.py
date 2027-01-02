#!/usr/bin/env python3
import sys

p = sys.argv[1]
s = open(p, encoding='utf-8-sig').read()

old1 = """        var totalTypes = 0;
        var totalAssemblies = context.Assemblies.Count;
        foreach (var assembly in context.Assemblies)
            totalTypes += assembly.TopLevelTypes.Count(t => t is not InjectedTypeAnalysisContext);"""
new1 = """        var totalTypes = 0;
        var totalAssemblies = context.Assemblies.Count;
        foreach (var assembly in context.Assemblies)
        {
            if (assembly.CleanAssemblyName != "Assembly-CSharp" && assembly.CleanAssemblyName != "Assembly-CSharp-firstpass")
                continue;
            totalTypes += assembly.TopLevelTypes.Count(t => t is not InjectedTypeAnalysisContext);
        }"""
assert old1 in s, 'count block not found'
s = s.replace(old1, new1, 1)

old2 = """        foreach (var assembly in context.Assemblies)
        {
            var asmPath = Path.Combine(outputRoot, assembly.CleanAssemblyName);
            Directory.CreateDirectory(asmPath);"""
new2 = """        foreach (var assembly in context.Assemblies)
        {
            if (assembly.CleanAssemblyName != "Assembly-CSharp" && assembly.CleanAssemblyName != "Assembly-CSharp-firstpass")
                continue;
            var asmPath = Path.Combine(outputRoot, assembly.CleanAssemblyName);
            Directory.CreateDirectory(asmPath);"""
assert old2 in s, 'main loop not found'
s = s.replace(old2, new2, 1)

old3 = """        foreach (var assembly in context.Assemblies)
        {
            foreach (var type in assembly.TopLevelTypes)
            {
                if (type is InjectedTypeAnalysisContext)
                    continue;

                totalTypes++;"""
new3 = """        foreach (var assembly in context.Assemblies)
        {
            if (assembly.CleanAssemblyName != "Assembly-CSharp" && assembly.CleanAssemblyName != "Assembly-CSharp-firstpass")
                continue;
            foreach (var type in assembly.TopLevelTypes)
            {
                if (type is InjectedTypeAnalysisContext)
                    continue;

                totalTypes++;"""
assert old3 in s, 'stats loop not found'
s = s.replace(old3, new3, 1)

open(p, 'w').write(s)
print('patched filter ok')
