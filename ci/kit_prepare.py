#!/usr/bin/env python3
"""Prepare AssetRipper KIT (KIT.zip) export for Unity 2022.3 Android IL2CPP port."""
import json
import os
import re
import shutil
import sys
import tarfile

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(sys.argv[1])
PKG = os.path.abspath(sys.argv[2])
ASSETS = os.path.join(PROJ, 'Assets')
SCRIPTS = os.path.join(ASSETS, 'Scripts')
OG = os.path.join(PROJ, 'Packages')

KEEP_DIRS = {
    'Assembly-CSharp',
}

NEEDED_PKGS = (
    'com.unity.ugui',
    'com.unity.textmeshpro',
)

DEFAULT_MODULES = [
    'com.unity.modules.ai',
    'com.unity.modules.androidjni',
    'com.unity.modules.animation',
    'com.unity.modules.assetbundle',
    'com.unity.modules.audio',
    'com.unity.modules.cloth',
    'com.unity.modules.director',
    'com.unity.modules.imageconversion',
    'com.unity.modules.imgui',
    'com.unity.modules.jsonserialize',
    'com.unity.modules.particlesystem',
    'com.unity.modules.physics',
    'com.unity.modules.physics2d',
    'com.unity.modules.screencapture',
    'com.unity.modules.terrain',
    'com.unity.modules.terrainphysics',
    'com.unity.modules.tilemap',
    'com.unity.modules.ui',
    'com.unity.modules.uielements',
    'com.unity.modules.umbra',
    'com.unity.modules.unityanalytics',
    'com.unity.modules.unitywebrequest',
    'com.unity.modules.unitywebrequestassetbundle',
    'com.unity.modules.unitywebrequestaudio',
    'com.unity.modules.unitywebrequesttexture',
    'com.unity.modules.unitywebrequestwww',
    'com.unity.modules.vehicles',
    'com.unity.modules.video',
    'com.unity.modules.vr',
    'com.unity.modules.wind',
    'com.unity.modules.xr',
]

TEXT_EXTS = {
    '.unity', '.prefab', '.asset', '.mat', '.controller', '.playable', '.anim',
    '.overrideController', '.mixer', '.mask', '.spriteatlas', '.guiskin',
    '.fontsettings', '.renderTexture', '.cubemap', '.flare', '.physicMaterial',
    '.physicsMaterial2D', '.brush', '.terrainlayer', '.preset', '.lighting',
    '.inputactions', '.shadervariants',
}

GUID_FULL = re.compile(r'[0-9a-f]{32}')
SCRIPT_REF = re.compile(r'm_Script:\s*\{fileID: -?\d+, guid: ([0-9a-f]{32}), type: \d+\}')

INPUT_RE = re.compile(
    r'(?<![A-Za-z0-9_.])(?:UnityEngine\.)?Input\.'
    r'(GetMouseButtonDown|GetMouseButtonUp|GetMouseButton|GetButtonDown|GetButtonUp|GetButton|'
    r'GetAxisRaw|GetAxis|GetKeyDown|GetKeyUp|GetKey|anyKeyDown|anyKey|mousePosition)\b')


def log(*a):
    print('[kit-prep]', *a, flush=True)


def read_text(p):
    try:
        with open(p, 'r', encoding='utf-8', errors='replace') as f:
            return f.read()
    except Exception:
        return ''


def write_text(p, s):
    d = os.path.dirname(p)
    if d:
        os.makedirs(d, exist_ok=True)
    with open(p, 'w', encoding='utf-8') as f:
        f.write(s)


def read_guid(meta_path):
    if not os.path.isfile(meta_path):
        return None
    m = re.search(r'^guid: ([0-9a-f]{32})\s*$', read_text(meta_path), re.M)
    return m.group(1) if m else None


def iter_files(base, exts=None):
    if not os.path.isdir(base):
        return
    for root, dirs, files in os.walk(base):
        for f in files:
            p = os.path.join(root, f)
            if exts is None or os.path.splitext(f)[1].lower() in exts:
                yield p


def rm_path(p):
    if os.path.isdir(p):
        shutil.rmtree(p)
    elif os.path.isfile(p):
        os.remove(p)


# ---------------------------------------------------------------- packages
os.makedirs(OG, exist_ok=True)
pkg_meta = {}
for n in NEEDED_PKGS:
    src = os.path.join(PKG, n)
    pj_path = os.path.join(src, 'package.json')
    if not os.path.isfile(pj_path):
        log('WARNING package missing in cache:', n)
        continue
    try:
        pj = json.loads(read_text(pj_path))
    except Exception as e:
        log('bad package.json', n, repr(e))
        continue
    name = pj.get('name', n)
    ver = pj.get('version', '0.0.0')
    dst = os.path.join(OG, name)
    rm_path(dst)
    shutil.copytree(src, dst)
    # Package test folders need NUnit/TestRunner (not embedded); remove them so
    # Unity does not try to compile editor test assemblies.
    for junk in ('Tests', 'Tests.meta'):
        rm_path(os.path.join(dst, junk))
    pkg_meta[name] = {'dir': dst, 'version': ver}
log('embedded packages:', ', '.join('%s@%s' % (n, pkg_meta[n]['version']) for n in sorted(pkg_meta)))
if 'com.unity.textmeshpro' not in pkg_meta or 'com.unity.ugui' not in pkg_meta:
    log('ERROR: required packages missing, aborting')
    sys.exit(1)

# ------------------------------------------------------- real script types
real_strong = {}
real_weak = {}
real_type_unique = {}
pkg_script_guid = {}
for name, info in pkg_meta.items():
    for p in iter_files(info['dir']):
        if not p.endswith('.cs'):
            continue
        if '/Samples~' in p or '/Documentation~' in p:
            continue
        guid = read_guid(p + '.meta')
        if not guid:
            continue
        s = read_text(p)
        nss = re.findall(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', s)
        if not nss:
            nss = ['']
        stem = os.path.basename(p)[:-3]
        types = set(re.findall(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)', s))
        types.add(stem)
        for ns in nss:
            real_strong.setdefault((ns, stem), guid)
            for t in types:
                real_weak.setdefault((ns, t), guid)
        for t in types:
            real_type_unique.setdefault(t, set()).add(guid)
        pkg_script_guid[(name, stem)] = guid
log('real script types: strong=%d weak=%d' % (len(real_strong), len(real_weak)))

# ------------------------------------------------ stub guid -> real guid
guid_map = {}
stub_dirs = []
unmapped_pkg_stubs = []
fluidmidi_src = os.path.join(SCRIPTS, 'ThunkMonkey.FluidMidi.Runtime', 'FluidMidi')
fluidmidi_guids = {}
for stem in ('SongPlayer', 'Synthesizer', 'Playlist'):
    fg = read_guid(os.path.join(fluidmidi_src, stem + '.cs.meta'))
    if fg:
        fluidmidi_guids[stem] = fg
log('preserved FluidMidi GUIDs:', len(fluidmidi_guids))
if os.path.isdir(SCRIPTS):
    for d in sorted(os.listdir(SCRIPTS)):
        full = os.path.join(SCRIPTS, d)
        if not os.path.isdir(full) or d in KEEP_DIRS:
            continue
        stub_dirs.append((d, full))
        if d == 'ThunkMonkey.FluidMidi.Runtime':
            continue
        for root, dirs, files in os.walk(full):
            for f in files:
                if not f.endswith('.cs'):
                    continue
                p = os.path.join(root, f)
                old = read_guid(p + '.meta')
                if not old:
                    continue
                s = read_text(p)
                m = re.search(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', s)
                ns = m.group(1) if m else ''
                stem = f[:-3]
                new = real_strong.get((ns, stem)) or real_weak.get((ns, stem))
                if not new and ns:
                    m2 = re.match(r'(.+)\.([^.]+)$', ns)
                    if m2:
                        new = real_strong.get((m2.group(1), stem)) or real_weak.get((m2.group(1), stem))
                if not new:
                    cand = real_type_unique.get(stem)
                    if cand and len(cand) == 1:
                        new = next(iter(cand))
                if new:
                    if new != old:
                        guid_map[old] = new
                else:
                    unmapped_pkg_stubs.append((old, d, ns, stem))
log('package stub scripts mapped=%d unmapped=%d stub_dirs=%d' % (len(guid_map), len(unmapped_pkg_stubs), len(stub_dirs)))
for d, _ in stub_dirs:
    log('  stub dir:', d)

# Remove duplicate copies of official package scripts that AssetRipper put
# into Assembly-CSharp (for example TMP_TextEventHandler); remap their GUIDs
# to the real package script so scene/prefab references keep working.
dup_deleted = 0
asm_dir = os.path.join(SCRIPTS, 'Assembly-CSharp')
if os.path.isdir(asm_dir):
    for p in list(iter_files(asm_dir, {'.cs'})):
        src = read_text(p)
        if not src:
            continue
        mns = re.search(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', src)
        ns = mns.group(1) if mns else ''
        mcls = re.search(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)', src)
        if not mcls:
            continue
        cls = mcls.group(1)
        new = real_strong.get((ns, cls)) or real_weak.get((ns, cls))
        if not new:
            continue
        old = read_guid(p + '.meta')
        if old and old != new:
            guid_map[old] = new
        log('duplicate package type removed from Assembly-CSharp:', os.path.relpath(p, asm_dir), '->', ns, cls)
        rm_path(p)
        rm_path(p + '.meta')
        dup_deleted += 1
log('deleted duplicate package type scripts:', dup_deleted)

# ---------------------------------------- official TMP Essential Resources
TMP_PKG = os.path.join(PKG, 'com.unity.textmeshpro')
TMP_ESSENTIAL_DIR = os.path.join(ASSETS, 'TextMesh Pro')
TMP_UP = os.path.join(TMP_PKG, 'Package Resources', 'TMP Essential Resources.unitypackage')
official_shaders = {}
official_font_guid = None
official_font_material_guid = None
official_tmp_settings_guid = None
if os.path.isfile(TMP_UP):
    tmp_files = 0
    with tarfile.open(TMP_UP, 'r:gz') as tf:
        entries = {}
        for m in tf.getmembers():
            if not m.isfile() or '/' not in m.name:
                continue
            g, n = m.name.split('/', 1)
            if n in ('pathname', 'asset', 'asset.meta'):
                entries.setdefault(g, {})[n] = m
        for g, files in entries.items():
            if 'pathname' not in files or 'asset.meta' not in files:
                continue
            pn = tf.extractfile(files['pathname']).read().decode('utf-8').strip()
            if not pn.startswith('Assets/TextMesh Pro/') or '..' in pn:
                continue
            if pn.startswith('Assets/TextMesh Pro/Documentation'):
                continue
            meta = tf.extractfile(files['asset.meta']).read()
            mg = re.search(rb'^guid: ([0-9a-f]{32})\s*$', meta, re.M)
            mguid = mg.group(1).decode() if mg else None
            if pn.endswith('LiberationSans SDF.asset'):
                official_font_guid = mguid
            if pn.endswith('.mat') and 'LiberationSans SDF' in pn and 'Material' in pn:
                official_font_material_guid = mguid
            if pn.endswith('TMP Settings.asset'):
                official_tmp_settings_guid = mguid
            dst = os.path.join(PROJ, pn)
            if 'asset' in files:
                data = tf.extractfile(files['asset']).read()
                os.makedirs(os.path.dirname(dst), exist_ok=True)
                with open(dst, 'wb') as f:
                    f.write(data)
                with open(dst + '.meta', 'wb') as f:
                    f.write(meta)
                tmp_files += 1
            else:
                os.makedirs(dst, exist_ok=True)
                with open(dst + '.meta', 'wb') as f:
                    f.write(meta)
    log('extracted official TMP Essential Resources files:', tmp_files)
else:
    log('WARNING TMP Essential Resources unitypackage missing:', TMP_UP)

if official_font_material_guid is None and official_font_guid is not None:
    for p in iter_files(os.path.join(TMP_ESSENTIAL_DIR, 'Resources'), {'.meta'}):
        base = os.path.basename(p)
        if base.startswith('LiberationSans SDF') and base.endswith('.mat.meta'):
            official_font_material_guid = read_guid(p)
            break

shaders_dir = os.path.join(TMP_ESSENTIAL_DIR, 'Shaders')
if os.path.isdir(shaders_dir):
    for f in sorted(os.listdir(shaders_dir)):
        if not f.endswith('.shader'):
            continue
        p = os.path.join(shaders_dir, f)
        g = read_guid(p + '.meta')
        m = re.search(r'Shader\s+"([^"]+)"', read_text(p))
        if g and m:
            official_shaders[m.group(1)] = g
log('official TMP shaders:', len(official_shaders), 'font_guid=', official_font_guid,
    'font_mat_guid=', official_font_material_guid, 'settings_guid=', official_tmp_settings_guid)

# drop broken/duplicate exported TMP Settings so official package copy is the only one
removed_settings = 0
for p in list(iter_files(ASSETS, {'.asset'})):
    if os.path.abspath(p).startswith(os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep):
        continue
    base = os.path.basename(p)
    if base.startswith('TMP Settings'):
        rm_path(p)
        rm_path(p + '.meta')
        removed_settings += 1
log('removed exported TMP Settings assets:', removed_settings)

# --------------------------------- exported TMP font assets: keep if valid, else remap
tmp_font_script_guids = set()
if official_font_guid:
    for (pkgname, stem), g in pkg_script_guid.items():
        if pkgname == 'com.unity.textmeshpro' and stem == 'TMP_FontAsset':
            tmp_font_script_guids.add(g)
    for old, new in list(guid_map.items()):
        if new in tmp_font_script_guids:
            tmp_font_script_guids.add(old)

font_assets = []
for p in list(iter_files(ASSETS, {'.asset'})):
    if os.path.abspath(p).startswith(os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep):
        continue
    if not os.path.isfile(p):
        continue
    s = read_text(p)
    if not s or 'm_GlyphTable' not in s or 'm_CharacterTable' not in s:
        continue
    if ('m_AtlasTextures' in s or 'm_AtlasPopulationMode' in s) and 'TMP_FontAsset' in s:
        font_assets.append(p)

valid_fonts = 0
broken_fonts = 0
broken_font_mat_guids = set()
for p in font_assets:
    s = read_text(p)
    glyphs = len(re.findall(r'(?m)^\s*-?\s*m_Index:\s*-?\d+', s))
    chars = len(re.findall(r'(?m)^\s*-?\s*m_Unicode:\s*\d+', s))
    g = read_guid(p + '.meta')
    mrefs = re.findall(r'm_Material:\s*\{fileID: \d+, guid: ([0-9a-f]{32})', s)
    if glyphs >= 8 and chars >= 8:
        valid_fonts += 1
        log('TMP font valid (kept): %s glyphs=%d chars=%d' % (os.path.relpath(p, PROJ), glyphs, chars))
    else:
        broken_fonts += 1
        if g and official_font_guid:
            guid_map[g] = official_font_guid
        broken_font_mat_guids.update(mrefs)
        log('TMP font broken -> LiberationSans: %s glyphs=%d chars=%d' % (os.path.relpath(p, PROJ), glyphs, chars))
        rm_path(p)
        rm_path(p + '.meta')
log('TMP fonts: valid=%d broken=%d' % (valid_fonts, broken_fonts))

if broken_fonts > 0 and official_font_material_guid:
    mat_remap = 0
    for p in list(iter_files(ASSETS, {'.mat'})):
        s = read_text(p)
        if not s:
            continue
        g = read_guid(p + '.meta')
        if not g:
            continue
        rel = os.path.relpath(p, ASSETS).lower()
        in_font_dir = 'font' in rel
        if g in broken_font_mat_guids or in_font_dir:
            if 'TextMesh Pro' in rel:
                continue
            # only remap materials that look like TMP materials (shader must be remapped TMP shader or material in font folder)
            if in_font_dir or ('_FaceTex' in s or 'm_ShaderKeywords' in s or '_MainTex' in s):
                guid_map[g] = official_font_material_guid
                mat_remap += 1
    log('remapped guessed TMP font materials to LiberationSans material:', mat_remap)

# --------------------------------------------------------------- shaders
real_shaders = {}
for name, info in pkg_meta.items():
    for p in iter_files(info['dir'], {'.shader'}):
        guid = read_guid(p + '.meta')
        if not guid:
            continue
        m = re.search(r'Shader\s+"([^"]+)"', read_text(p))
        if m:
            real_shaders.setdefault(m.group(1), guid)
log('real package shaders:', len(real_shaders))


def shader_name_of(p):
    m = re.search(r'Shader\s+"([^"]+)"', read_text(p))
    return m.group(1) if m else None


def make_fallback_shader(name):
    return '''Shader "%s" {
    Properties {
        _MainTex ("Base Map", 2D) = "white" {}
        _BaseMap ("Base Map", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _BaseColor ("Color", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _BaseMap;
            fixed4 _Color;
            fixed4 _BaseColor;
            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color * _BaseColor;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                fixed4 c = tex2D(_MainTex, i.uv) * tex2D(_BaseMap, i.uv) * i.color;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
''' % name


TMP_DIR = os.path.join(ASSETS, 'Resources', 'shaders')
shader_mapped_delete = []
shader_fallback = []
shader_kept = []
TMP_ESSENTIAL_PREFIX = os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep
for p in iter_files(ASSETS, {'.shader'}):
    ap = os.path.abspath(p)
    if ap.startswith(TMP_ESSENTIAL_PREFIX):
        continue
    f = os.path.basename(p)
    mp = p + '.meta'
    old = read_guid(mp)
    if not old:
        continue
    src = read_text(p)
    name = shader_name_of(p)
    if name and name in official_shaders:
        guid_map[old] = official_shaders[name]
        shader_mapped_delete.append((p, name))
    elif name and name in real_shaders:
        guid_map[old] = real_shaders[name]
        shader_mapped_delete.append((p, name))
    elif 'GrabPass' not in src and len(src) > 400 and 'Dummy' not in src and 'dummy' not in src:
        shader_kept.append((p, name or f))
    else:
        shader_fallback.append((p, name or f))
log('exported shaders remapped=%d kept=%d fallback=%d' % (len(shader_mapped_delete), len(shader_kept), len(shader_fallback)))
for p, name in shader_fallback:
    log('  shader fallback:', name)

# --------------------------------- rewrite GUIDs in all YAML-ish assets
script_ref_used = set()
changed_files = 0
changed_refs = 0
for p in iter_files(ASSETS, TEXT_EXTS):
    s = read_text(p)
    if not s:
        continue
    for m in SCRIPT_REF.finditer(s):
        script_ref_used.add(m.group(1))
    if guid_map:
        cnt = [0]

        def repl(m):
            g = m.group(0)
            ng = guid_map.get(g)
            if ng and ng != g:
                cnt[0] += 1
                return ng
            return g

        ns = GUID_FULL.sub(repl, s)
        if cnt[0]:
            write_text(p, ns)
            changed_files += 1
            changed_refs += cnt[0]
log('rewrote guids in %d files, %d refs' % (changed_files, changed_refs))

unmapped_used = [(d, ns, stem) for old, d, ns, stem in unmapped_pkg_stubs if old in script_ref_used]
if unmapped_used:
    log('WARNING: referenced package stubs without real match:', len(unmapped_used))
    for d, ns, stem in unmapped_used[:60]:
        log('   UNMAPPED', d, ns, stem)
else:
    log('all referenced deleted-package stub scripts were mapped')

for p, name in shader_mapped_delete:
    rm_path(p)
    rm_path(p + '.meta')
for p, name in shader_fallback:
    write_text(p, make_fallback_shader(name))
log('shaders updated: deleted=%d fallback=%d kept=%d' % (
    len(shader_mapped_delete), len(shader_fallback), len(shader_kept)))

tmp_src = os.path.join(HERE, 'shaders')
os.makedirs(TMP_DIR, exist_ok=True)
tmp_copied = 0
if os.path.isdir(tmp_src):
    for f in sorted(os.listdir(tmp_src)):
        if f.startswith('tmp_') or f.startswith('TMPro'):
            if f.endswith('.cginc'):
                dst = os.path.join(TMP_DIR, f)
                if not os.path.isfile(dst):
                    shutil.copyfile(os.path.join(tmp_src, f), dst)
                    tmp_copied += 1
log('copied TMP shader includes:', tmp_copied)

# ------------------------------------------------ delete dead stub dirs
for d, full in stub_dirs:
    rm_path(full)
    rm_path(full + '.meta')
fp = os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass')
rm_path(fp)
rm_path(fp + '.meta')
log('deleted stub dirs:', len(stub_dirs), '+ firstpass')

# ------------------------------------------------ kept asmdef fixes
for d in sorted(KEEP_DIRS):
    if d == 'Assembly-CSharp':
        continue
    base = os.path.join(SCRIPTS, d)
    if not os.path.isdir(base):
        continue
    for root, dirs, files in os.walk(base):
        for f in files:
            if not f.endswith('.asmdef'):
                continue
            p = os.path.join(root, f)
            try:
                data = json.loads(read_text(p))
            except Exception as e:
                log('asmdef parse fail', p, repr(e))
                continue
            data['allowUnsafeCode'] = True
            write_text(p, json.dumps(data, indent=2) + '\n')

# ------------------------------------------------ manifest.json
try:
    orig = json.loads(read_text(os.path.join(OG, 'manifest.json')))
except Exception:
    orig = {'dependencies': {}}
deps = {}
for k in DEFAULT_MODULES:
    deps[k] = '1.0.0'
for k, v in (orig.get('dependencies') or {}).items():
    if k.startswith('com.unity.modules.'):
        deps[k] = v
for n, info in pkg_meta.items():
    deps[n] = info['version']
manifest = {'dependencies': {k: deps[k] for k in sorted(deps)}}
write_text(os.path.join(OG, 'manifest.json'), json.dumps(manifest, indent=2) + '\n')
lock = os.path.join(OG, 'packages-lock.json')
if os.path.isfile(lock):
    os.remove(lock)
log('manifest deps:', len(manifest['dependencies']), 'packages:', sorted(pkg_meta))

# ------------------------------------------------ ProjectSettings patch
ps_path = os.path.join(PROJ, 'ProjectSettings', 'ProjectSettings.asset')
ps = read_text(ps_path)
nps = re.sub(r'(?m)^  defaultCursor: .*$', '  defaultCursor: {fileID: 0}', ps)
nps = re.sub(r'(?m)^  m_SplashScreenDrawMode: .*$', '  m_SplashScreenDrawMode: 1', nps)
nps = re.sub(r'(?m)^  runInBackground: \d+', '  runInBackground: 1', nps)
for key, val in (
    ('defaultIsNativeResolution', '1'),
    ('fullscreenMode', '1'),
    ('androidStartInFullscreen', '1'),
    ('androidRenderOutsideSafeArea', '1'),
    ('androidSupportedAspectRatio', '1'),
    ('androidMaxAspectRatio', '2.4'),
    ('resizableWindow', '0'),
    ('allowFullscreenSwitch', '1'),
):
    pat = r'(?m)^(  ' + re.escape(key) + r': )\S+$'
    if re.search(pat, nps):
        nps = re.sub(pat, r'\g<1>' + val, nps, count=1)
    else:
        log('WARNING ProjectSettings key missing: ' + key)
nps = re.sub(
    r'(?ms)^(  m_SplashScreenLogos:\n)(.*?)(?=^  \S)',
    lambda m: m.group(1) + re.sub(r'(?m)^(    duration: )[\d.]+$', r'\g<1>1', m.group(2)),
    nps, count=1)
batch_old = '  m_BuildTargetBatching: []'
batch_new = ('  m_BuildTargetBatching:\n'
             '  - m_BuildTarget: Android\n'
             '    m_StaticBatching: 1\n'
             '    m_DynamicBatching: 1')
if batch_old in nps:
    nps = nps.replace(batch_old, batch_new, 1)
if nps != ps:
    write_text(ps_path, nps)
    log('patched ProjectSettings (cursor/splash/fullscreen/batching)')
else:
    log('WARNING ProjectSettings post-patch matched nothing')

# ------------------------------------------------ splash: Port By Larik22880 (replace old MM2 logo)
sys.path.insert(0, HERE)
import raldi_splash
splash_res = raldi_splash.patch(PROJ, replace=True)
log('patched splash -> Port By Larik22880:', splash_res)
if not splash_res.get('settings'):
    raise RuntimeError('splash ProjectSettings patch failed')

# ------------------------------------------------ QualitySettings
qs_path = os.path.join(PROJ, 'ProjectSettings', 'QualitySettings.asset')
qs = read_text(qs_path)
nqs = re.sub(r'(?m)^    Android: \d+', '    Android: 0', qs)
if nqs != qs:
    write_text(qs_path, nqs)
    log('patched QualitySettings Android default -> 0')
else:
    log('QualitySettings Android key unchanged/missing')

# ------------------------------------------------ Audio loadType: CompressedInMemory
audio_re = re.compile(r'(?m)^(  defaultSettings:\r?\n    loadType: )0(\r?)$')
audio_files = 0
audio_patched = 0
for ap in iter_files(ASSETS, {'.meta'}):
    at = read_text(ap)
    if 'AudioImporter:' not in at:
        continue
    audio_files += 1
    nat, n = audio_re.subn(r'\g<1>1\g<2>', at, count=1)
    if n:
        write_text(ap, nat)
        audio_patched += 1
log('AudioImporter loadType -> CompressedInMemory: patched=%d audio metas=%d' % (audio_patched, audio_files))

# ------------------------------------------ legacy Input -> bridge rewrite
asm_cs = os.path.join(SCRIPTS, 'Assembly-CSharp')
input_rewrites = 0
input_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    ns, cnt = INPUT_RE.subn(r'NewmodMobileInput.\1', s)
    if cnt:
        write_text(p, ns)
        input_rewrites += cnt
        input_files += 1
log('legacy Input rewrites: %d in %d files' % (input_rewrites, input_files))

for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    for m in re.finditer(r'(?<![A-Za-z0-9_.])(?:UnityEngine\.)?Input\.(GetKey|GetKeyDown|GetKeyUp|GetAxis|GetAxisRaw|GetButton|GetButtonDown|GetButtonUp|GetMouseButton|GetMouseButtonDown|GetMouseButtonUp|anyKeyDown|anyKey|mousePosition)\b', s):
        log('WARNING remaining Input.%s in %s' % (m.group(1), os.path.basename(p)))

# ------------------------------------------ force 90 FPS everywhere
fps_files = 0
fps_edits = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s or ('targetFrameRate' not in s and 'vSyncCount' not in s):
        continue
    ns, n1 = re.subn(r'(?m)^([ \t]*)Application\.targetFrameRate\s*=\s*[^;]+;',
                     r'\1Application.targetFrameRate = 90;', s)
    ns, n2 = re.subn(r'(?m)^([ \t]*)QualitySettings\.vSyncCount\s*=\s*[^;]+;',
                     r'\1QualitySettings.vSyncCount = 0;', ns)
    if n1 or n2:
        write_text(p, ns)
        fps_files += 1
        fps_edits += n1 + n2
        log('force 90 FPS in %s (%d edits)' % (os.path.basename(p), n1 + n2))
log('force 90 FPS: %d edits in %d files' % (fps_edits, fps_files))

# ------------------------------------------ GameControllerScript: slot tap API + controls gate
gcs_path = os.path.join(asm_cs, 'GameControllerScript.cs')
gcs = read_text(gcs_path)
if gcs:
    cls = re.search(r'public class GameControllerScript\b[^{]*\{', gcs)
    if cls and 'SelectItemSlot(' not in gcs:
        inject = '''
	public void SelectItemSlot(int index)
	{
		if (index < 0 || index > 2 || itemSelect == null)
		{
			return;
		}
		itemSelected = index;
		UpdateItemSelection();
		AnimateItemSelector(false);
	}

	public bool NewmodControlsAllowed()
	{
		return !gamePaused && !learningActive && player != null && !player.gameOver;
	}
'''
        pos = cls.end()
        gcs = gcs[:pos] + inject + gcs[pos:]
        write_text(gcs_path, gcs)
        log('patched GameControllerScript (SelectItemSlot + NewmodControlsAllowed)')
    else:
        log('WARNING GameControllerScript inject failed (class found=%s existing=%s)' % (bool(cls), 'SelectItemSlot(' in gcs))
else:
    log('WARNING GameControllerScript.cs missing')

# ------------------------------------------ GameControllerScript: Unity Explorer cheats
gcs = read_text(gcs_path)
if gcs:
    if 'public void AddNotebooks(' not in gcs:
        cls = re.search(r'public class GameControllerScript\b[^{]*\{', gcs)
        if cls:
            add_notebooks = '''
	public void AddNotebooks(int amount)
	{
		if (amount <= 0)
		{
			return;
		}
		for (int i = 0; i < amount; i++)
		{
			if (mode == "story" && notebooks >= RequiredNotebooks)
			{
				break;
			}
			CollectNotebook();
		}
	}
'''
            pos = cls.end()
            gcs = gcs[:pos] + add_notebooks + gcs[pos:]
            log('patched GameControllerScript AddNotebooks')
        else:
            log('WARNING GameControllerScript AddNotebooks class marker missing')
    gcs, n_inf = re.subn(
        r'(private\s+void\s+ResetItem\s*\(\s*\)\s*\{)',
        r'''\1
		if (KitCheats.InfiniteItems)
		{
			UpdateItemName();
			return;
		}''', gcs, count=1)
    log('patched GameControllerScript ResetItem InfiniteItems:', bool(n_inf))
    gcs, n_lose = re.subn(
        r'(public\s+void\s+LoseItem\s*\(\s*int\s+id\s*\)\s*\{)',
        r'''\1
		if (KitCheats.InfiniteItems)
		{
			return;
		}''', gcs, count=1)
    log('patched GameControllerScript LoseItem InfiniteItems:', bool(n_lose))
    gcs, n_other = re.subn(
        r'if \(enableDualBaldi && spoopMode && !\(player == null\) && !player\.gameOver\)',
        'if (enableDualBaldi && spoopMode && !(player == null) && !player.gameOver && !KitCheats.Immortal)',
        gcs, count=1)
    log('patched GameControllerScript TriggerOtherBaldiGameOver Immortal:', bool(n_other))
    gcs, n_imm = re.subn(
        r'(?m)^([ \t]*)if \(player\.gameOver\)\r?\n',
        r'''\1if (player.gameOver && KitCheats.Immortal)
\1{
\1\tplayer.gameOver = false;
\1\tif (player.hud != null)
\1\t{
\1\t\tplayer.hud.enabled = true;
\1\t}
\1\tif (player.stamina < 0f)
\1\t{
\1\t\tplayer.stamina = player.maxStamina;
\1\t}
\1\tTime.timeScale = 1f;
\1}
\1if (player.gameOver)
''', gcs, count=1)
    log('patched GameControllerScript Immortal safety net:', bool(n_imm))
    write_text(gcs_path, gcs)
else:
    log('WARNING GameControllerScript.cs missing (cheat patch)')

# ------------------------------------------ PlayerScript: look uses overlay-scaled mouse X
ps_path_look = os.path.join(asm_cs, 'PlayerScript.cs')
ps_look = read_text(ps_path_look)
if ps_look:
    if '* mouseSensitivity * Time.timeScale' in ps_look:
        ps_look = ps_look.replace('* mouseSensitivity * Time.timeScale', '* Time.timeScale', 1)
        write_text(ps_path_look, ps_look)
        log('patched PlayerScript look multiplier (overlay handles slider scaling)')
    elif '* mouseSensitivity' not in ps_look:
        log('PlayerScript look multiplier already patched')
    else:
        log('WARNING PlayerScript look multiplier marker missing')

# ------------------------------------------ PlayerScript: 360-degree analog movement
ps_path3 = os.path.join(asm_cs, 'PlayerScript.cs')
ps3 = read_text(ps_path3)
if ps3:
    midx = ps3.find('void PlayerMove(')
    if midx < 0:
        log('WARNING PlayerScript PlayerMove method missing')
    else:
        seg = ps3[midx:midx + 6000]
        move_re = re.compile(r'(Vector2\s+(\w+)\s*=\s*Vector2\.zero;)(.{0,3000}?)(\b\2\s*=\s*Vector2\.ClampMagnitude\(\2,\s*[\d.]+f?\);?)', re.S)
        def _move_rep(m):
            decl, var, body, stmt = m.group(1), m.group(2), m.group(3), m.group(4)
            inject = (f'if (NewmodMobileInput.Move.sqrMagnitude > 0.0001f)\n'
                      f'\t\t\t{{\n'
                      f'\t\t\t\t{var} = NewmodMobileInput.Move;\n'
                      f'\t\t\t}}\n\t\t\t')
            return decl + body + inject + stmt
        seg2, n_move = move_re.subn(_move_rep, seg, count=1)
        if n_move:
            ps3 = ps3[:midx] + seg2 + ps3[midx + 6000:]
            write_text(ps_path3, ps3)
            log('patched PlayerScript movement -> 360-degree analog joystick')
        else:
            log('WARNING PlayerScript movement ClampMagnitude marker missing')
else:
    log('WARNING PlayerScript.cs missing (analog patch)')

# ------------------------------------------ PlayerScript: Unity Explorer cheats
ps_path_cheat = os.path.join(asm_cs, 'PlayerScript.cs')
psc = read_text(ps_path_cheat)
if psc:
    psc, n_on1 = re.subn(
        r'if \(!\(gc == null\) && !gc\.debugMode && componentInParent\.CanCatchPlayer\)',
        'if (!(gc == null) && !gc.debugMode && componentInParent.CanCatchPlayer && !KitCheats.Immortal)',
        psc, count=1)
    log('patched PlayerScript OtherBaldi Immortal:', bool(n_on1))
    psc, n_on2 = re.subn(
        r'else if \(other\.transform\.name == "Baldi" && gc != null && !gc\.debugMode\)',
        'else if (other.transform.name == "Baldi" && gc != null && !gc.debugMode && !KitCheats.Immortal)',
        psc, count=1)
    log('patched PlayerScript Baldi Immortal:', bool(n_on2))
    psc, n_stam = re.subn(
        r'(private\s+void\s+StaminaCheck\s*\(\s*\)\s*\{)',
        r'''\1
		if (KitCheats.InfiniteStamina)
		{
			stamina = maxStamina;
			if (staminaBar != null)
			{
				staminaBar.value = 100f;
			}
			return;
		}''', psc, count=1)
    log('patched PlayerScript StaminaCheck InfiniteStamina:', bool(n_stam))
    psc, n_run = re.subn(
        r'if \(instance != null && instance\.GetActionKey\(InputAction\.Run\) && stamina > 0f\)',
        'if (instance != null && instance.GetActionKey(InputAction.Run) && (stamina > 0f || KitCheats.InfiniteStamina))',
        psc, count=1)
    log('patched PlayerScript Run InfiniteStamina:', bool(n_run))
    psc, n_speed = re.subn(
        r'(?m)^([ \t]*)playerSpeed \*= bullySpeedMultiplier;',
        r'\1playerSpeed *= bullySpeedMultiplier * Mathf.Max(0.05f, KitCheats.SpeedMultiplier);',
        psc, count=1)
    log('patched PlayerScript speed multiplier:', bool(n_speed))
    psc, n_noclip = re.subn(
        r'if \(cc != null && cc\.enabled\)\s*\r?\n\s*\{\s*\r?\n\s*cc\.Move\(moveDirection\);\s*\r?\n\s*\}',
        '''if (KitCheats.Noclip)
		{
			base.transform.position += moveDirection;
		}
		else if (cc != null && cc.enabled)
		{
			cc.Move(moveDirection);
		}''', psc, count=1)
    log('patched PlayerScript noclip:', bool(n_noclip))
    psc, n_ga = re.subn(
        r'(private\s+void\s+ApplyGameOverEffects\s*\(\s*\)\s*\{)',
        r'''\1
		if (KitCheats.Immortal)
		{
			gameOver = false;
			if (hud != null)
			{
				hud.enabled = true;
			}
			if (stamina < 0f)
			{
				stamina = maxStamina;
			}
			return;
		}''', psc, count=1)
    log('patched PlayerScript ApplyGameOverEffects Immortal:', bool(n_ga))
    write_text(ps_path_cheat, psc)
else:
    log('WARNING PlayerScript.cs missing (cheat patch)')

# ------------------------------------------ MathGameScript: no forced soft keyboard
mgs_path = os.path.join(asm_cs, 'MathGameScript.cs')
mgs = read_text(mgs_path)
if mgs:
    if 'playerAnswer.ActivateInputField();' in mgs:
        mgs2 = mgs.replace('playerAnswer.ActivateInputField();', '// Android port: do not pop up the soft keyboard; use the on-screen keypad.', 1)
        write_text(mgs_path, mgs2)
        log('patched MathGameScript (ActivateInputField disabled)')
    else:
        log('WARNING MathGameScript ActivateInputField marker missing')
else:
    log('WARNING MathGameScript.cs missing')

# ------------------------------------------ GameOverScript: accept touch Continue button
ig_path = os.path.join(asm_cs, 'GameOverScript.cs')
ig = read_text(ig_path)
if ig:
    # KIT uses Y to retry and N for the main menu. Map the mobile Continue
    # button (which pulses Submit / "return") to the retry action.
    ig2, n_go = re.subn(r'if \(NewmodMobileInput\.GetKeyDown\(KeyCode\.Y\)\)',
                        'if (NewmodMobileInput.GetKeyDown(KeyCode.Y) || NewmodMobileInput.GetKeyDown("return"))',
                        ig, count=1)
    if n_go:
        write_text(ig_path, ig2)
        log('patched GameOverScript (touch Continue retries)')
    else:
        log('WARNING GameOverScript retry key marker missing')
else:
    log('WARNING GameOverScript.cs missing')

# ------------------------------------------ YouWonScript: return to menu instead of quitting
w_path = os.path.join(asm_cs, 'YouWonScript.cs')
w = read_text(w_path)
if w and 'Application.Quit();' in w:
    write_text(w_path, w.replace('Application.Quit();', 'UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");', 1))
    log('patched YouWonScript (return to MainMenu instead of quitting)')
else:
    log('YouWonScript Application.Quit marker missing/skipped')

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'KitBuild.cs'), os.path.join(editor_dir, 'KitBuild.cs'))
log('copied KitBuild.cs -> Assets/Editor/KitBuild.cs')

# ------------------------------------------------ overlay
ov = os.path.join(HERE, 'overlay_kit')
ov_count = 0
if os.path.isdir(ov):
    for root, dirs, files in os.walk(ov):
        rel = os.path.relpath(root, ov)
        for f in files:
            src = os.path.join(root, f)
            dst = os.path.join(PROJ, rel, f) if rel != '.' else os.path.join(PROJ, f)
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copyfile(src, dst)
            ov_count += 1
log('overlay files copied:', ov_count)

log('=== PREPARE DONE ===')
