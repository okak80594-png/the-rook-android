import os, re, shutil, sys, hashlib, struct

SRC = '/tmp/rook_repo/overlay'
DST = sys.argv[1]

# 1. Copy overlay assets
for root, dirs, files in os.walk(SRC):
    rel = os.path.relpath(root, SRC)
    out = os.path.join(DST, rel)
    os.makedirs(out, exist_ok=True)
    for f in files:
        shutil.copy2(os.path.join(root, f), os.path.join(out, f))

# 2. Replace UnityEngine.Input calls in game scripts with CF2Input
script_dir = os.path.join(DST, 'Assets/Scripts/Assembly-CSharp')
pat = re.compile(r'(?<![A-Za-z0-9_.])Input\.')
changed = []
for root, dirs, files in os.walk(script_dir):
    for name in sorted(files):
        if not name.endswith('.cs'):
            continue
        if 'TMPro/Examples' in root.replace(os.sep, '/'):
            continue
        p = os.path.join(root, name)
        s = open(p, encoding='utf-8-sig').read()
        new, n = pat.subn('ControlFreak2.CF2Input.', s)
        if n:
            open(p, 'w', encoding='utf-8').write(new)
            changed.append((name, n))
print('input files patched:', len(changed), 'calls:', sum(n for _, n in changed))

# 3. Patch PlayerScript for analog CF2 joystick movement
p = os.path.join(script_dir, 'PlayerScript.cs')
s = open(p, encoding='utf-8').read()
old_move = '''\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveForward))
\t\t{
\t\t\tvector = vector3;
\t\t}
\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveBackward))
\t\t{
\t\t\tvector = -vector3;
\t\t}
\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveLeft))
\t\t{
\t\t\tvector2 = -vector4;
\t\t}
\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveRight))
\t\t{
\t\t\tvector2 = vector4;
\t\t}'''
new_move = '''\t\tfloat cfForward = ControlFreak2.CF2Input.GetAxis("Forward");
\t\tfloat cfStrafe = ControlFreak2.CF2Input.GetAxis("Strafe");
\t\tif (Mathf.Abs(cfForward) > 0.01f || Mathf.Abs(cfStrafe) > 0.01f)
\t\t{
\t\t\tvector = vector3 * cfForward;
\t\t\tvector2 = vector4 * cfStrafe;
\t\t}
\t\telse
\t\t{
\t\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveForward))
\t\t\t{
\t\t\t\tvector = vector3;
\t\t\t}
\t\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveBackward))
\t\t\t{
\t\t\t\tvector = -vector3;
\t\t\t}
\t\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveLeft))
\t\t\t{
\t\t\t\tvector2 = -vector4;
\t\t\t}
\t\t\tif (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveRight))
\t\t\t{
\t\t\t\tvector2 = vector4;
\t\t\t}
\t\t}'''
assert old_move in s, 'move block missing'
s = s.replace(old_move, new_move, 1)
old_tail = '''\t\tplayerSpeed *= Time.deltaTime;
\t\tmoveDirection = (vector + vector2).normalized * playerSpeed * sensitivity;'''
new_tail = '''\t\tfloat cfMag = Mathf.Clamp((vector + vector2).magnitude, 0f, 1f);
\t\tif (cfMag > 0.01f)
\t\t{
\t\t\tsensitivity = cfMag;
\t\t}
\t\telse
\t\t{
\t\t\tsensitivity = 0f;
\t\t}
\t\tplayerSpeed *= Time.deltaTime;
\t\tmoveDirection = (vector + vector2).normalized * playerSpeed * sensitivity;'''
assert old_tail in s, 'move tail missing'
s = s.replace(old_tail, new_tail, 1)
open(p, 'w', encoding='utf-8').write(s)
print('PlayerScript patched')

# 4. Enable vertical swipe on TrackPad in CF2-Rig prefab
pref = os.path.join(DST, 'Assets/Mobile/Resources/CF2-Rig.prefab')
t = open(pref, encoding='utf-8').read()
old_v = '  vertSwipeBinding:\n    enabled: 0'
if old_v in t:
    t = t.replace(old_v, '  vertSwipeBinding:\n    enabled: 1', 1)
    open(pref, 'w', encoding='utf-8').write(t)
    print('TrackPad vertical swipe enabled')

# 5. Fix duplicate scene GUIDs / EditorBuildSettings
scene_dir = os.path.join(DST, 'Assets/Scene')
ebs_path = os.path.join(DST, 'ProjectSettings/EditorBuildSettings.asset')
ebs = open(ebs_path).read()
seen = {}
for f in sorted(os.listdir(scene_dir)):
    if not f.endswith('.unity.meta'):
        continue
    meta_path = os.path.join(scene_dir, f)
    txt = open(meta_path).read()
    g = re.search(r'^guid: ([0-9a-f]{32})', txt, re.M).group(1)
    scene_path = 'Assets/Scene/' + f[:-5]
    if g in seen:
        newg = hashlib.md5(scene_path.encode()).hexdigest()
        txt = re.sub(r'^guid: [0-9a-f]{32}', 'guid: ' + newg, txt, count=1, flags=re.M)
        open(meta_path, 'w').write(txt)
        ebs = ebs.replace(g, newg)
        print('new scene guid', scene_path, newg)
    seen[g] = scene_path
open(ebs_path, 'w').write(ebs)

# 6. Fix DLL IMAGE_FILE_DLL flag
for root, dirs, files in os.walk(os.path.join(DST, 'Assets')):
    for f in files:
        if not f.endswith('.dll'):
            continue
        p2 = os.path.join(root, f)
        b = bytearray(open(p2, 'rb').read())
        if b[:2] != b'MZ':
            continue
        pe = struct.unpack_from('<I', b, 0x3c)[0]
        if b[pe:pe+4] != b'PE\0\0':
            continue
        off = pe + 22
        ch = struct.unpack_from('<H', b, off)[0]
        if not (ch & 0x2000):
            struct.pack_into('<H', b, off, ch | 0x2000)
            open(p2, 'wb').write(b)
            print('fixed dll flag', p2)
