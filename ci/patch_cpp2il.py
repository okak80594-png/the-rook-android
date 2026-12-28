import os, shutil, sys

target = sys.argv[1]
here = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(here, 'AsmResolverDllOutputFormatIlRecovery.x64.cs')
if not os.path.exists(src):
    raise SystemExit('missing ' + src)
shutil.copyfile(src, target)
print('replaced', target, os.path.getsize(target))
