import os
import re
import shutil
import sys

DST = sys.argv[1]
HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, 'assets')


def copy_asset(src_name, dst_rel):
    src = os.path.join(ASSETS, src_name)
    dst = os.path.join(DST, dst_rel)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copyfile(src, dst)
    print('[fix_assets] copied', dst_rel, os.path.getsize(dst))


# Upgraded TMP 3.x font assets (rebuilt from the HUSS project, GUIDs remapped
# to the Rook project) so text no longer renders as white blocks.
copy_asset('LiberationSans SDF.asset',
           'Assets/Resources/fonts & materials/LiberationSans SDF.asset')
copy_asset('LiberationSans SDF Material.mat',
           'Assets/Material/LiberationSans SDF Material.mat')
copy_asset('COMIC_Pro.asset', 'Assets/MonoBehaviour/COMIC_Pro.asset')
copy_asset('COMIC_Pro Material.mat', 'Assets/Material/COMIC_Pro Material.mat')
copy_asset('COMIC_Pro Atlas.png', 'Assets/Texture2D/COMIC_Pro Atlas.png')

# Point the old 1.x COMIC references at the upgraded COMIC_Pro asset/material.
old_font_guid = '1fc2a313911a22d42a51cc87a144d742'
new_font_guid = 'bac1dccfe458fe948910e46eef3eb771'
old_mat_guid = '1221cd2ac31911a41b628187f35d9a73'
new_mat_guid = 'c12c3e663e2c9e94483cb4ece16bb8b7'
replaced_files = 0
replaced_refs = 0
text_exts = ('.unity', '.prefab', '.asset', '.mat', '.controller', '.overrideController')
for root, dirs, files in os.walk(os.path.join(DST, 'Assets')):
    for name in files:
        if not name.endswith(text_exts):
            continue
        p = os.path.join(root, name)
        try:
            s = open(p, encoding='utf-8', errors='ignore').read()
        except Exception:
            continue
        if old_font_guid not in s and old_mat_guid not in s:
            continue
        n = s.count(old_font_guid) + s.count(old_mat_guid)
        s = s.replace(old_font_guid, new_font_guid).replace(old_mat_guid, new_mat_guid)
        open(p, 'w', encoding='utf-8').write(s)
        replaced_files += 1
        replaced_refs += n
print('[fix_assets] remapped old COMIC refs files=%d refs=%d' % (replaced_files, replaced_refs))

# Replace AssetRipper's dummy opaque TMP shader stubs with the real
# TextMeshPro 3.0.7 shaders + .cginc includes. Existing shader .meta files are
# kept untouched so material/font GUID references keep pointing at the new code.
shader_src = os.path.join(HERE, 'shaders')
shader_dst = os.path.join(DST, 'Assets/Resources/shaders')
if not os.path.isdir(shader_dst):
    for root, dirs, files in os.walk(os.path.join(DST, 'Assets')):
        if 'tmp_bitmap.shader' in files:
            shader_dst = root
            break
os.makedirs(shader_dst, exist_ok=True)
shader_ok = 0
shader_total = 0
for name in sorted(os.listdir(shader_src)):
    if name.endswith('.meta'):
        continue
    shader_total += 1
    src = os.path.join(shader_src, name)
    dst = os.path.join(shader_dst, name)
    if name.endswith('.shader') and not os.path.exists(dst + '.meta'):
        print('[fix_assets] WARN missing meta for', name)
        continue
    shutil.copyfile(src, dst)
    shader_ok += 1
print('[fix_assets] TMP shaders replaced: %d/%d in %s' % (shader_ok, shader_total, shader_dst))
if shader_ok < shader_total:
    raise SystemExit('[fix_assets] shader replacement incomplete')

# Quality settings: kill MSAA / vsync / shadow distance, lowest Android tier.
qpath = os.path.join(DST, 'ProjectSettings/QualitySettings.asset')
q = open(qpath, encoding='utf-8').read()
q2 = re.sub(r'(?m)^(\s*antiAliasing:) \d+', r'\1 0', q)
q2 = re.sub(r'(?m)^(\s*vSyncCount:) \d+', r'\1 0', q2)
q2 = re.sub(r'(?m)^(\s*shadowDistance:) [\d.]+', r'\1 0', q2)
q2 = re.sub(r'(?m)^(\s*Android:) \d+', r'\1 0', q2)
if q2 != q:
    open(qpath, 'w', encoding='utf-8').write(q2)
print('[fix_assets] QualitySettings patched AA/vSync/shadowDistance/Android tier')

# Graphics tier settings: no HDR, low standard shader, no extra shadow/probe features.
gpath = os.path.join(DST, 'ProjectSettings/GraphicsSettings.asset')
g = open(gpath, encoding='utf-8').read()
g2 = g
for key, old, new in [
    ('standardShaderQuality', '2', '0'),
    ('hdrMode', '1', '0'),
    ('useHDR', '1', '0'),
    ('useCascadedShadowMaps', '1', '0'),
    ('useReflectionProbeBoxProjection', '1', '0'),
    ('useReflectionProbeBlending', '1', '0'),
    ('useDetailNormalMap', '1', '0'),
    ('enableLPPV', '1', '0'),
]:
    g2 = re.sub(r'(?m)^(\s*' + key + r': )' + old + r'\b', r'\g<1>' + new, g2)
open(gpath, 'w', encoding='utf-8').write(g2)
print('[fix_assets] GraphicsSettings tiers patched')

# Keep gameplay raycasts working when the camera renders into a scaled
# RenderTexture (center-screen rays and mouse-position rays use viewport space).
scripts_dir = os.path.join(DST, 'Assets/Scripts/Assembly-CSharp')
center_old = 'Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f))'
center_new = 'Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))'
mouse_old = 'Camera.main.ScreenPointToRay(ControlFreak2.CF2Input.mousePosition)'
mouse_new = 'RookDisplay.ScreenPointRay(ControlFreak2.CF2Input.mousePosition)'
ray_files = 0
ray_hits = 0
if os.path.isdir(scripts_dir):
    for name in sorted(os.listdir(scripts_dir)):
        if not name.endswith('.cs'):
            continue
        p = os.path.join(scripts_dir, name)
        try:
            src = open(p, encoding='utf-8', errors='ignore').read()
        except Exception:
            continue
        n = src.count(center_old) + src.count(mouse_old)
        if n == 0:
            continue
        out = src.replace(center_old, center_new).replace(mouse_old, mouse_new)
        open(p, 'w', encoding='utf-8').write(out)
        ray_files += 1
        ray_hits += n
        print('[fix_assets] patched raycasts in', name, n)
print('[fix_assets] raycast patch files=%d hits=%d' % (ray_files, ray_hits))

# ---------------------------------------------------------------------------
# Runtime CPU hot spots. These are invisible in play but cost real time on a
# phone: the options screen wrote three PlayerPrefs every frame, the HUD
# rebuilt two number strings per frame and simulated key input allocated a
# List every frame. Patch the decompiled scripts at build time.
perf_ok = 0
perf_miss = []


def patch_script(name, old, new, label):
    global perf_ok
    p = os.path.join(scripts_dir, name)
    if not os.path.isfile(p):
        perf_miss.append(label + ' (missing file)')
        return
    try:
        src = open(p, encoding='utf-8', errors='ignore').read()
    except Exception as e:
        perf_miss.append(label + ' (' + str(e) + ')')
        return
    if old not in src:
        perf_miss.append(label + ' (pattern not found)')
        return
    src = src.replace(old, new, 1)
    open(p, 'w', encoding='utf-8').write(src)
    perf_ok += 1
    print('[fix_assets] perf patch:', label)


opt_old = '''\tprivate void Update()
\t{
\t\tPlayerPrefs.SetFloat("MouseSensitivity", slider.value);
\t\tif (rumble.isOn)
\t\t{
\t\t\tPlayerPrefs.SetInt("Rumble", 1);
\t\t}
\t\telse
\t\t{
\t\t\tPlayerPrefs.SetInt("Rumble", 0);
\t\t}
\t\tif (analog.isOn)
\t\t{
\t\t\tPlayerPrefs.SetInt("AnalogMove", 1);
\t\t}
\t\telse
\t\t{
\t\t\tPlayerPrefs.SetInt("AnalogMove", 0);
\t\t}
\t}'''
opt_new = '''\tprivate float lastSensitivity = float.NaN;

\tprivate int lastRumble = -1;

\tprivate int lastAnalog = -1;

\tprivate void Update()
\t{
\t\tfloat sensitivity = ((slider != null) ? slider.value : 0f);
\t\tif (sensitivity != lastSensitivity)
\t\t{
\t\t\tlastSensitivity = sensitivity;
\t\t\tPlayerPrefs.SetFloat("MouseSensitivity", sensitivity);
\t\t}
\t\tint rumbleValue = ((rumble != null && rumble.isOn) ? 1 : 0);
\t\tif (rumbleValue != lastRumble)
\t\t{
\t\t\tlastRumble = rumbleValue;
\t\t\tPlayerPrefs.SetInt("Rumble", rumbleValue);
\t\t}
\t\tint analogValue = ((analog != null && analog.isOn) ? 1 : 0);
\t\tif (analogValue != lastAnalog)
\t\t{
\t\t\tlastAnalog = analogValue;
\t\t\tPlayerPrefs.SetInt("AnalogMove", analogValue);
\t\t}
\t}'''
patch_script('OptionsManager.cs', opt_old, opt_new, 'OptionsManager PlayerPrefs throttle')

elo_anchor = '''\tprivate void Update()
\t{
\t\trookaldiHpBar.value = rookaldiHp;'''
elo_anchor_new = '''\tprivate int lastEloShown = int.MinValue;

\tprivate void Update()
\t{
\t\trookaldiHpBar.value = rookaldiHp;'''
patch_script('GameControllerScript.cs', elo_anchor, elo_anchor_new, 'GameController elo cache field')

elo_old = '''\t\teloCounter.text = Mathf.Round(elo).ToString();
\t\teloCounter2.text = Mathf.Round(elo).ToString();'''
elo_new = '''\t\tint eloRounded = Mathf.RoundToInt(elo);
\t\tif (eloRounded != lastEloShown)
\t\t{
\t\t\tlastEloShown = eloRounded;
\t\t\tstring eloText = eloRounded.ToString();
\t\t\tif (eloCounter != null)
\t\t\t{
\t\t\t\teloCounter.text = eloText;
\t\t\t}
\t\t\tif (eloCounter2 != null)
\t\t\t{
\t\t\t\teloCounter2.text = eloText;
\t\t\t}
\t\t}'''
patch_script('GameControllerScript.cs', elo_old, elo_new, 'GameController elo text cache')

input_field_old = '\tprivate Dictionary<KeyCode, SimulatedKeyState> simulatedKeys = new Dictionary<KeyCode, SimulatedKeyState>();'
input_field_new = input_field_old + '\n\n\tprivate readonly List<KeyCode> simulatedKeyBuffer = new List<KeyCode>();'
patch_script('InputManager.cs', input_field_old, input_field_new, 'InputManager key buffer field')

input_old = '''\t\tforeach (KeyCode item in new List<KeyCode>(simulatedKeys.Keys))
\t\t{
\t\t\tSimulatedKeyState value = simulatedKeys[item];'''
input_new = '''\t\tsimulatedKeyBuffer.Clear();
\t\tsimulatedKeyBuffer.AddRange(simulatedKeys.Keys);
\t\tfor (int i = 0; i < simulatedKeyBuffer.Count; i++)
\t\t{
\t\t\tKeyCode item = simulatedKeyBuffer[i];
\t\t\tSimulatedKeyState value = simulatedKeys[item];'''
patch_script('InputManager.cs', input_old, input_new, 'InputManager key buffer loop')

print('[fix_assets] perf patches applied=%d missed=%d %s' % (perf_ok, len(perf_miss), perf_miss))

patch_script('GameControllerScript.cs', '\tprivate void UseItem()\n\t{\n\t\tif (item[itemSelected] == 0)\n\t\t{\n\t\t\treturn;\n\t\t}\n', '\tprivate float lastUseItemTime = -10f;\n\n\tprivate void UseItem()\n\t{\n\t\tif (item[itemSelected] == 0)\n\t\t{\n\t\t\treturn;\n\t\t}\n\t\tfloat nowUseTime = Time.unscaledTime;\n\t\tif (nowUseTime - lastUseItemTime < 0.2f)\n\t\t{\n\t\t\treturn;\n\t\t}\n\t\tlastUseItemTime = nowUseTime;\n', 'GameController UseItem debounce 0.2s')

# ---------------------------------------------------------------------------
# Android port splash credit: always show Larik22880's actual photo instead of
# the old "made by plutonium3313" splash sprite. Keep the original splash
# background (black). The photo is 412x208; use PixelsToUnits=208 so its world
# height is 1.0, exactly the old 300x100@100 sprite height, fitting inside the
# same splash logo slot without stretching or going fullscreen.
splash_src = os.path.join(ASSETS, 'splash_larik22880.png')
splash_png = os.path.join(DST, 'Assets/Texture2D/Untitled 2.png')
splash_spr = os.path.join(DST, 'Assets/Sprite/Untitled 2.asset')
if os.path.isfile(splash_src) and os.path.isfile(splash_spr):
    shutil.copyfile(splash_src, splash_png)
    im_w, im_h = 412, 208
    ppu = 208
    hw = im_w / float(ppu) / 2.0
    hh = im_h / float(ppu) / 2.0
    sp = open(splash_spr, encoding='utf-8').read()
    sp = re.sub(r'(\n  m_Rect:\n    serializedVersion: 2\n    x: 0\n    y: 0\n    width: )\d+(\n    height: )\d+',
                r'\g<1>%d\g<2>%d' % (im_w, im_h), sp, count=1)
    sp = re.sub(r'(  m_PixelsToUnits: )[\d.]+', r'\g<1>%d' % ppu, sp, count=1)
    sp = re.sub(r'(    textureRect:\n      serializedVersion: 2\n      x: 0\n      y: 0\n      width: )\d+(\n      height: )\d+',
                r'\g<1>%d\g<2>%d' % (im_w, im_h), sp, count=1)
    sp = re.sub(r'uvTransform: \{x: \d+, y: \d+, z: \d+, w: \d+\}',
                'uvTransform: {x: %d, y: %d, z: %d, w: %d}' % (ppu, im_w // 2, ppu, im_h // 2), sp, count=1)
    # Packed quad vertex data: 12 position floats (x,y,z per vertex) then 8 UV
    # floats. Only the X half-extent changes (was +/-1.5 for the 3x1 old logo).
    import struct
    vh = re.search(r'_typelessdata: ([0-9a-f]+)', sp)
    if vh:
        raw = bytearray(bytes.fromhex(vh.group(1)))
        for vi in range(4):
            off = vi * 12
            x = struct.unpack_from('<f', raw, off)[0]
            struct.pack_into('<f', raw, off, hw if x > 0 else -hw)
        sp = sp.replace(vh.group(1), raw.hex(), 1)
    sp = re.sub(r'  m_PhysicsShape:\n  - - \{[^\n]*\}\n(?:    - \{[^\n]*\}\n)+',
                '  m_PhysicsShape:\n  - - {x: %s, y: %s}\n    - {x: %s, y: %s}\n    - {x: %s, y: %s}\n    - {x: %s, y: %s}\n' % (
                    ('%.7f' % -hw), ('%.7f' % hh), ('%.7f' % -hw), ('%.7f' % -hh),
                    ('%.7f' % hw), ('%.7f' % -hh), ('%.7f' % hw), ('%.7f' % hh)), sp, count=1)
    open(splash_spr, 'w', encoding='utf-8').write(sp)
    ps_path = os.path.join(DST, 'ProjectSettings/ProjectSettings.asset')
    ps = open(ps_path, encoding='utf-8').read()
    logo_entry = '  - logo: {fileID: 21300000, guid: cf73d4c95e8f55b4e806a124e2b6c2a0, type: 2}\n    duration: 3'
    if 'cf73d4c95e8f55b4e806a124e2b6c2a0' not in ps:
        ps = ps.replace('  m_VirtualRealitySplashScreen:', logo_entry + '\n  m_VirtualRealitySplashScreen:', 1)
    ps = re.sub(r'm_SplashScreenBackgroundColor: \{[^}]*\}',
                'm_SplashScreenBackgroundColor: {r: 0, g: 0, b: 0, a: 1}', ps, count=1)
    open(ps_path, 'w', encoding='utf-8').write(ps)
    print('[fix_assets] splash credit -> Port by Larik22880 actual photo (412x208 @208ppu, black background)')
else:
    print('[fix_assets] WARN splash credit assets not found, keeping original splash')
