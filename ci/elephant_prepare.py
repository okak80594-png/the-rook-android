#!/usr/bin/env python3
"""Prepare AssetRipper Elephant export for Unity 2022.3 Android IL2CPP port."""
import json
import os
import re
import shutil
import sys
import subprocess
import tarfile

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(sys.argv[1])
PKG = os.path.abspath(sys.argv[2])
ASSETS = os.path.join(PROJ, 'Assets')
SCRIPTS = os.path.join(ASSETS, 'Scripts')
OG = os.path.join(PROJ, 'Packages')

KEEP_DIRS = {
    'Assembly-CSharp',
    'Unity.AI.Navigation',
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
    print('[elephant-prep]', *a, flush=True)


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


def replace_method_body(src, name, body):
    m = re.search(r'(?m)^([ \t]*(?:public\s+|private\s+|protected\s+|internal\s+)?(?:static\s+|virtual\s+|override\s+|new\s+|sealed\s+)*void\s+' + re.escape(name) + r'\s*\(\s*\)\s*)\{', src)
    if not m:
        return src, False
    open_idx = src.find('{', m.end() - 1)
    depth = 0
    i = open_idx
    n = len(src)
    in_str = False
    in_char = False
    while i < n:
        c = src[i]
        if in_str:
            if c == '\\':
                i += 2
                continue
            if c == '"':
                in_str = False
        elif in_char:
            if c == '\\':
                i += 2
                continue
            if c == "'":
                in_char = False
        else:
            if c == '"':
                in_str = True
            elif c == "'":
                in_char = True
            elif c == '/' and i + 1 < n and src[i + 1] == '/':
                j = src.find('\n', i)
                if j < 0:
                    j = n
                i = j
                continue
            elif c == '/' and i + 1 < n and src[i + 1] == '*':
                j = src.find('*/', i + 2)
                i = (n if j < 0 else j + 2)
                continue
            elif c == '{':
                depth += 1
            elif c == '}':
                depth -= 1
                if depth == 0:
                    line_start = src.rfind('\n', 0, i) + 1
                    indent = src[line_start:i]
                    if indent.strip():
                        indent = '\t'
                    return src[:open_idx + 1] + '\n' + body.rstrip('\n') + '\n' + indent + src[i:], True
        i += 1
    return src, False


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
    ns, cnt = INPUT_RE.subn(r'ElephantMobileInput.\1', s)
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

# ------------------------------------------ intro video -> MP4 (H.264/AAC)
video_dir = os.path.join(ASSETS, 'VideoClip')
if os.path.isdir(video_dir):
    for p in list(iter_files(video_dir, {'.mov', '.MOV', '.avi', '.mkv', '.wmv', '.mpg', '.mpeg'})):
        base, ext = os.path.splitext(p)
        dst = base + '.mp4'
        if os.path.isfile(dst) and os.path.getsize(dst) > 0:
            continue
        ok = False
        if shutil.which('ffmpeg'):
            cmd = ['ffmpeg', '-y', '-hide_banner', '-loglevel', 'error', '-i', p,
                   '-c:v', 'libx264', '-profile:v', 'main', '-level', '3.1',
                   '-pix_fmt', 'yuv420p', '-preset', 'veryfast', '-crf', '22',
                   '-c:a', 'aac', '-b:a', '128k', '-movflags', '+faststart', dst]
            try:
                r = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=240)
                ok = (r.returncode == 0 and os.path.isfile(dst) and os.path.getsize(dst) > 0)
                if not ok:
                    log('WARNING video transcode failed', os.path.basename(p), r.stdout[-300:])
            except Exception as e:
                log('WARNING video transcode exception', repr(e))
        if ok:
            old_meta = p + '.meta'
            meta = read_text(old_meta)
            rm_path(p)
            rm_path(old_meta)
            if meta:
                write_text(dst + '.meta', meta)
            log('transcoded intro video ->', os.path.relpath(dst, PROJ), os.path.getsize(dst))
        else:
            log('WARNING keeping original video (ffmpeg missing or transcode failed):', os.path.basename(p))
else:
    log('no Assets/VideoClip directory; intro will rely on skip/timeout')

# ------------------------------------------ GameControllerScript: controls gate helpers
gcs_path = os.path.join(asm_cs, 'GameControllerScript.cs')
gcs = read_text(gcs_path)
if gcs:
    cls = re.search(r'public class GameControllerScript\b[^{]*\{', gcs)
    if cls and 'SDControlsAllowed(' not in gcs:
        inject = '''
	public bool SDControlsAllowed()
	{
		return !gamePaused && !learningActive && player != null && !player.gameOver;
	}

	public bool SDLearningActive()
	{
		return learningActive;
	}

	public void AddNotebooks(int amount)
	{
		if (amount <= 0)
		{
			return;
		}
		notebooks += amount;
		if (!spoopMode)
		{
			ActivateSpoopMode();
		}
		if (mode == "story" && notebooks >= 7 && !finaleMode)
		{
			ActivateFinaleMode();
		}
		UpdateNotebookCount();
	}
'''
        pos = cls.end()
        gcs = gcs[:pos] + inject + gcs[pos:]
        write_text(gcs_path, gcs)
        log('patched GameControllerScript (SDControlsAllowed + SDLearningActive + AddNotebooks)')
    else:
        log('WARNING GameControllerScript inject failed (class found=%s existing=%s)' % (bool(cls), 'SDControlsAllowed(' in gcs))
else:
    log('WARNING GameControllerScript.cs missing')

# ------------------------------------------ GameControllerScript: cheats
gcs = read_text(gcs_path)
if gcs:
    gcs, g_inf = re.subn(
        r'(private\s+void\s+ResetItem\s*\(\s*\)\s*\{)',
        r'''\1
		if (ElephantCheats.InfiniteItems)
		{
			UpdateItemName();
			return;
		}''', gcs, count=1)
    if g_inf:
        log('patched GameControllerScript ResetItem (Infinite Items)')
    else:
        log('WARNING GameControllerScript ResetItem marker missing')

    gcs, g_lose = re.subn(
        r'(public\s+void\s+LoseItem\s*\(\s*int\s+id\s*\)\s*\{)',
        r'''\1
		if (ElephantCheats.InfiniteItems)
		{
			return;
		}''', gcs, count=1)
    if g_lose:
        log('patched GameControllerScript LoseItem (Infinite Items)')
    else:
        log('WARNING GameControllerScript LoseItem marker missing')

    gcs, g_imm = re.subn(
        r'(?m)^([ \t]*)if \(!player\.gameOver\)\s*$',
        r'''\1if (player.gameOver && ElephantCheats.Immortal)
\1{
\1\tplayer.gameOver = false;
\1\tif (player.hud != null)
\1\t{
\1\t\tplayer.hud.enabled = true;
\1\t}
\1\tTime.timeScale = 1f;
\1}
\1if (!player.gameOver)''', gcs, count=1)
    if g_imm:
        log('patched GameControllerScript gameOver (Immortal safety net)')
    else:
        log('WARNING GameControllerScript gameOver marker missing')
    write_text(gcs_path, gcs)
else:
    log('WARNING GameControllerScript.cs missing (cheats)')

# ------------------------------------------ PlayerScript: sensitivity fallback
ps_path2 = os.path.join(asm_cs, 'PlayerScript.cs')
ps2 = read_text(ps_path2)
if ps2:
    pat = re.compile(r'(?m)^([ \t]*)(?:this\.)?mouseSensitivity\s*=\s*PlayerPrefs\.GetFloat\("MouseSensitivity"\);\s*$')
    rep = r'''\1mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
\1if (mouseSensitivity <= 0.01f)
\1{
\1\tmouseSensitivity = 2f;
\1}
\1if (mouseSensitivity > 10f)
\1{
\1\tmouseSensitivity /= 100f;
\1}
\1mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.1f, 10f);'''
    nps2, n = pat.subn(rep, ps2, count=1)
    if n:
        write_text(ps_path2, nps2)
        log('patched PlayerScript mouseSensitivity fallback (0.1..10, default 2)')
    else:
        log('WARNING PlayerScript MouseSensitivity marker missing')
else:
    log('WARNING PlayerScript.cs missing')

# ------------------------------------------ PlayerMovement: sensitivity fallback + MouseMove + cheats
pm_path = os.path.join(asm_cs, 'PlayerMovement.cs')
pm = read_text(pm_path)
if pm:
    pat = re.compile(r'(?m)^([ \t]*)(?:this\.)?mouseSensitivity\s*=\s*PlayerPrefs\.GetFloat\("MouseSensitivity"\);\s*$')
    rep = r'''\1mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
\1if (mouseSensitivity <= 0.01f)
\1{
\1\tmouseSensitivity = 2f;
\1}
\1if (mouseSensitivity > 10f)
\1{
\1\tmouseSensitivity /= 100f;
\1}
\1mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.1f, 10f);'''
    pm, n_sens = pat.subn(rep, pm, count=1)
    if n_sens:
        log('patched PlayerMovement mouseSensitivity fallback (0.1..10, default 2)')
    else:
        log('WARNING PlayerMovement MouseSensitivity marker missing')
    pm, n_look = re.subn(r'\*\s*mouseSensitivity\s*\*\s*Time\.deltaTime\s*\*\s*Time\.timeScale',
                         '* mouseSensitivity * Time.timeScale', pm, count=1)
    if n_look:
        log('patched PlayerMovement MouseMove (removed deltaTime only)')
    else:
        log('WARNING PlayerMovement look multiplier marker missing')
    pm, n_stam = re.subn(
        r'(public\s+void\s+StaminaUpdate\s*\(\s*\)\s*\{)',
        r'''\1
		if (ElephantCheats.InfiniteStamina)
		{
			stamina = staminaMax;
			return;
		}''', pm, count=1)
    if n_stam:
        log('patched PlayerMovement StaminaUpdate (Infinite Stamina)')
    else:
        log('WARNING PlayerMovement StaminaUpdate marker missing')
    pm, n_move = re.subn(
        r'(?m)^([ \t]*)cc\.Move\(\(vector \+ vector2\)\.normalized \* num \* sensitivity \* Time\.deltaTime\);',
        r'''\1Vector3 vector3 = (vector + vector2).normalized * num * sensitivity * Mathf.Max(0.05f, ElephantCheats.SpeedMultiplier) * Time.deltaTime;
\1if (ElephantCheats.Noclip)
\1{
\1\tbase.transform.position += vector3;
\1}
\1else
\1{
\1\tcc.Move(vector3);
\1}''', pm, count=1)
    if n_move:
        log('patched PlayerMovement movement (Noclip + Speed)')
    else:
        log('WARNING PlayerMovement movement marker missing')
    write_text(pm_path, pm)
else:
    log('WARNING PlayerMovement.cs missing')

# ------------------------------------------ PlayerScript: 360-degree analog movement + sensitivity + cheats
ps_path3 = os.path.join(asm_cs, 'PlayerScript.cs')
ps3 = read_text(ps_path3)
if ps3:
    ps3n, n_analog = re.subn(r'PlayerPrefs\.GetInt\("AnalogMove"\)\s*==\s*1', 'true', ps3, count=1)
    if n_analog:
        ps3 = ps3n
        log('patched PlayerScript sensitivityActive -> always analog')
    else:
        log('WARNING PlayerScript AnalogMove marker missing')
    move_re = re.compile(
        r'Vector3\s+(\w+)\s*=\s*Vector3\.zero;\s*'
        r'Vector3\s+(\w+)\s*=\s*Vector3\.zero;\s*'
        r'if\s*\(\s*Singleton<InputManager>\.Instance\.GetActionKey\(InputAction\.MoveForward\)\s*\)\s*\{\s*\1\s*=\s*(?:base\.)?transform\.forward;\s*\}\s*'
        r'if\s*\(\s*Singleton<InputManager>\.Instance\.GetActionKey\(InputAction\.MoveBackward\)\s*\)\s*\{\s*\1\s*=\s*-(?:base\.)?transform\.forward;\s*\}\s*'
        r'if\s*\(\s*Singleton<InputManager>\.Instance\.GetActionKey\(InputAction\.MoveLeft\)\s*\)\s*\{\s*\2\s*=\s*-(?:base\.)?transform\.right;\s*\}\s*'
        r'if\s*\(\s*Singleton<InputManager>\.Instance\.GetActionKey\(InputAction\.MoveRight\)\s*\)\s*\{\s*\2\s*=\s*(?:base\.)?transform\.right;\s*\}',
        re.S)

    def _move_rep(m):
        v, v2 = m.group(1), m.group(2)
        return f'''Vector3 {v} = base.transform.forward * ElephantMobileInput.Move.y;
		Vector3 {v2} = base.transform.right * ElephantMobileInput.Move.x;
		if (Mathf.Abs(ElephantMobileInput.Move.y) < 0.01f)
		{{
			if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveForward))
			{{
				{v} = base.transform.forward;
			}}
			else if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveBackward))
			{{
				{v} = -base.transform.forward;
			}}
		}}
		if (Mathf.Abs(ElephantMobileInput.Move.x) < 0.01f)
		{{
			if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveRight))
			{{
				{v2} = base.transform.right;
			}}
			else if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveLeft))
			{{
				{v2} = -base.transform.right;
			}}
		}}'''
    ps3n, n_move = move_re.subn(_move_rep, ps3, count=1)
    if n_move:
        ps3 = ps3n
        log('patched PlayerScript movement -> 360-degree analog joystick')
    else:
        log('WARNING PlayerScript movement block marker missing')
    ps3, n_imm = re.subn(
        r'if \(\(other\.transform\.name == "Baldi"\) & !gc\.debugMode\)',
        'if (((other.transform.name == "Baldi") & !gc.debugMode) & !ElephantCheats.Immortal)',
        ps3, count=1)
    if n_imm:
        log('patched PlayerScript OnTriggerEnter (Immortal)')
    else:
        log('WARNING PlayerScript Immortal marker missing')
    ps3, n_stam = re.subn(
        r'(private\s+void\s+StaminaCheck\s*\(\s*\)\s*\{)',
        r'''\1
		if (ElephantCheats.InfiniteStamina)
		{
			stamina = maxStamina;
			if (staminaBar != null)
			{
				staminaBar.value = 100f;
			}
			return;
		}''', ps3, count=1)
    if n_stam:
        log('patched PlayerScript StaminaCheck (Infinite Stamina)')
    else:
        log('WARNING PlayerScript StaminaCheck marker missing')
    ps3, n_speed = re.subn(
        r'(?m)^([ \t]*)playerSpeed \*= Time\.deltaTime;',
        r'\1playerSpeed *= Mathf.Max(0.05f, ElephantCheats.SpeedMultiplier) * Time.deltaTime;',
        ps3, count=1)
    if n_speed:
        log('patched PlayerScript speed multiplier (Speed)')
    else:
        log('WARNING PlayerScript speed marker missing')
    ps3, n_noclip = re.subn(
        r'(?m)^([ \t]*)cc\.Move\(moveDirection\);',
        r'''\1if (ElephantCheats.Noclip)
\1{
\1\tbase.transform.position += moveDirection;
\1}
\1else
\1{
\1\tcc.Move(moveDirection);
\1}''', ps3, count=1)
    if n_noclip:
        log('patched PlayerScript PlayerMove (Noclip)')
    else:
        log('WARNING PlayerScript noclip marker missing')
    write_text(ps_path3, ps3)
else:
    log('WARNING PlayerScript.cs missing (analog patch)')

# ------------------------------------------ Immortal on boss/ending triggers
nbs_path = os.path.join(asm_cs, 'NewBossScript.cs')
nbs = read_text(nbs_path)
if nbs:
    nbs, n1 = re.subn(r'if \(other\.CompareTag\("Player"\) && canMove\)',
                      'if (other.CompareTag("Player") && canMove && !ElephantCheats.Immortal)', nbs, count=1)
    if n1:
        write_text(nbs_path, nbs)
        log('patched NewBossScript OnTriggerEnter (Immortal)')
    else:
        log('WARNING NewBossScript Immortal marker missing')
else:
    log('WARNING NewBossScript.cs missing')

be_path = os.path.join(asm_cs, 'BaldiEnding.cs')
be = read_text(be_path)
if be:
    be, n1 = re.subn(r'if \(other\.CompareTag\("Player"\) && afterplayer\)',
                     'if (other.CompareTag("Player") && afterplayer && !ElephantCheats.Immortal)', be, count=1)
    if n1:
        write_text(be_path, be)
        log('patched BaldiEnding OnTriggerEnter (Immortal)')
    else:
        log('WARNING BaldiEnding Immortal marker missing')
else:
    log('WARNING BaldiEnding.cs missing')

# ------------------------------------------ MouseSliderScript: valid 0.1..10 sensitivity
ms_path = os.path.join(asm_cs, 'MouseSliderScript.cs')
ms = read_text(ms_path)
if ms:
    start_body = '''		float v = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
		if (v <= 0.01f)
		{
			v = 2f;
		}
		if (v > 10f)
		{
			v /= 100f;
		}
		v = UnityEngine.Mathf.Clamp(v, 0.1f, 10f);
		PlayerPrefs.SetFloat("MouseSensitivity", v);
		if (slider != null)
		{
			slider.minValue = 0.1f;
			slider.maxValue = 10f;
			slider.value = v;
		}'''
    update_body = '''		if (slider == null)
		{
			return;
		}
		float v = UnityEngine.Mathf.Clamp(slider.value, 0.1f, 10f);
		if (slider.minValue > 0.1f)
		{
			slider.minValue = 0.1f;
		}
		if (slider.maxValue < 10f)
		{
			slider.maxValue = 10f;
		}
		if (!UnityEngine.Mathf.Approximately(slider.value, v))
		{
			slider.value = v;
		}
		PlayerPrefs.SetFloat("MouseSensitivity", v);'''
    ms1, ok1 = replace_method_body(ms, 'Start', start_body)
    ms2, ok2 = replace_method_body(ms1, 'Update', update_body)
    if ok1 and ok2:
        write_text(ms_path, ms2)
        log('patched MouseSliderScript Start/Update (sens 0.1..10, legacy /100)')
    else:
        log('WARNING MouseSliderScript patch failed (Start=%s Update=%s)' % (ok1, ok2))
else:
    log('WARNING MouseSliderScript.cs missing')

# ------------------------------------------ OpeningVid: tap/E/anyKey skip + timeout
ov_path = os.path.join(asm_cs, 'OpeningVid.cs')
ov = read_text(ov_path)
if ov:
    ov, n1 = re.subn(r'(private\s+bool\s+isFastForwarding\s*;)',
                     r'\1\n\tprivate float introStartTime;', ov, count=1)
    ov, n2 = re.subn(r'(private\s+void\s+Start\s*\(\s*\)\s*\{)',
                     r'\1\n\t\tintroStartTime = Time.unscaledTime;', ov, count=1)
    new_update = '''		if (ElephantMobileInput.GetKeyDown(KeyCode.E) || ElephantMobileInput.GetKeyDown(KeyCode.Return) || ElephantMobileInput.anyKeyDown)
		{
			HandleSkipInput();
			return;
		}
		if (Time.unscaledTime - introStartTime > 15f)
		{
			LoadNextScene();
		}'''
    ov, n3 = replace_method_body(ov, 'Update', new_update)
    if n1 and n2 and n3:
        write_text(ov_path, ov)
        log('patched OpeningVid (tap/E/Return skip + 15s timeout)')
    else:
        log('WARNING OpeningVid patch failed (field=%s start=%s update=%s)' % (n1, n2, n3))
else:
    log('WARNING OpeningVid.cs missing')

# ------------------------------------------ GameOver / Results / IbaldiAd: tap to continue
gos_path = os.path.join(asm_cs, 'GameOverScript.cs')
gos = read_text(gos_path)
if gos:
    old = 'delay -= 1f * Time.deltaTime;'
    new = '''delay -= 1f * Time.deltaTime;
		if (ElephantMobileInput.anyKeyDown || ElephantMobileInput.GetKeyDown(KeyCode.Return) || ElephantMobileInput.GetKeyDown(KeyCode.Space))
		{
			chance = 0f;
			delay = 0f;
		}'''
    n1 = old in gos
    if n1:
        gos = gos.replace(old, new, 1)
    n2 = 'Application.Quit();' in gos
    gos = gos.replace('Application.Quit();', 'SceneManager.LoadScene(LoadScene);')
    write_text(gos_path, gos)
    log('patched GameOverScript (tap skip=%s, no quit=%s)' % (n1, n2))
else:
    log('WARNING GameOverScript.cs missing')

yws_path = os.path.join(asm_cs, 'YouWonScript.cs')
yws = read_text(yws_path)
if yws:
    old = 'delay -= Time.deltaTime;'
    new = '''delay -= Time.deltaTime;
		if (ElephantMobileInput.anyKeyDown || ElephantMobileInput.GetKeyDown(KeyCode.Return) || ElephantMobileInput.GetKeyDown(KeyCode.Space))
		{
			delay = 0f;
		}'''
    if old in yws:
        yws = yws.replace(old, new, 1)
        write_text(yws_path, yws)
        log('patched YouWonScript (tap to continue)')
    else:
        log('WARNING YouWonScript marker missing')
else:
    log('WARNING YouWonScript.cs missing')

ads_path = os.path.join(asm_cs, 'IbaldiAdScript.cs')
ads = read_text(ads_path)
if ads:
    old = 'delay -= Time.deltaTime;'
    new = '''delay -= Time.deltaTime;
		if (ElephantMobileInput.anyKeyDown || ElephantMobileInput.GetKeyDown(KeyCode.Return) || ElephantMobileInput.GetKeyDown(KeyCode.Space))
		{
			delay = 0f;
		}'''
    if old in ads:
        ads = ads.replace(old, new, 1)
        write_text(ads_path, ads)
        log('patched IbaldiAdScript (tap to continue)')
    else:
        log('WARNING IbaldiAdScript marker missing')
else:
    log('WARNING IbaldiAdScript.cs missing')

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'ElephantBuild.cs'), os.path.join(editor_dir, 'ElephantBuild.cs'))
log('copied ElephantBuild.cs -> Assets/Editor/ElephantBuild.cs')

# ------------------------------------------------ overlay
ov_dir = os.path.join(HERE, 'overlay_elephant')
ov_count = 0
if os.path.isdir(ov_dir):
    for root, dirs, files in os.walk(ov_dir):
        rel = os.path.relpath(root, ov_dir)
        for f in files:
            src = os.path.join(root, f)
            dst = os.path.join(PROJ, rel, f) if rel != '.' else os.path.join(PROJ, f)
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copyfile(src, dst)
            ov_count += 1
log('overlay files copied:', ov_count)

log('=== PREPARE DONE ===')
