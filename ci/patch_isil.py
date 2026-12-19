import sys
p=sys.argv[1]
s=open(p).read()
needle='        var i = 1;\n        foreach (var assembly in context.Assemblies)\n        {\n'
repl=needle+'            if (assembly.Name != "Assembly-CSharp" && assembly.Name != "Assembly-CSharp-firstpass") continue;\n'
assert needle in s, 'needle not found'
s=s.replace(needle,repl,1)
open(p,'w').write(s)
print('patched isil filter')
