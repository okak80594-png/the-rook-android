#!/usr/bin/env python3
"""Prepare AssetRipper COLON FIVE (Unity 2020.3.48f1 Mono) export for Android (Mono, built-in RP)."""
import hashlib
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
    'ThunkMonkey.FluidMidi.Runtime',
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
    r'GetAxisRaw|GetAxis|GetKeyDown|GetKeyUp|GetKey|anyKeyDown|mousePosition)\b')


def log(*a):
    print('[colon5-prep]', *a, flush=True)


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
    # Embedded package test folders reference NUnit/TestRunner and break player compilation.
    for root, dirs, files in os.walk(dst, topdown=True):
        for d in list(dirs):
            if d == 'Tests' or d == 'Test' or d.lower().endswith('tests'):
                tp = os.path.join(root, d)
                rm_path(tp)
                rm_path(tp + '.meta')
                dirs.remove(d)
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
stub_script_info = []
if os.path.isdir(SCRIPTS):
    for d in sorted(os.listdir(SCRIPTS)):
        full = os.path.join(SCRIPTS, d)
        if not os.path.isdir(full) or d in KEEP_DIRS:
            continue
        stub_dirs.append((d, full))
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
                stub_script_info.append((old, d, ns, stem))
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
            if pn.endswith('/LiberationSans SDF.asset'):
                official_font_guid = mguid
            if pn.endswith('/LiberationSans SDF Material.mat'):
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
    for old, d, ns, stem in stub_script_info:
        if stem == 'TMP_FontAsset':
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
    is_tmp = any(g in s for g in tmp_font_script_guids) or (
        ('m_AtlasTextures' in s or 'm_AtlasPopulationMode' in s) and 'TMP_FontAsset' in s)
    if is_tmp:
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
        in_font_dir = 'resources/fonts & materials' in rel
        if g in broken_font_mat_guids or in_font_dir:
            if 'textmesh pro' in rel:
                continue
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
custom_replaced = 0
CUSTOM_SHADERS = {
    '1c8f89a18231aaf4b9eabdb1a9091f5a': ('multiple_texture_diffuse.shader', 'Custom/Multiple Texture Diffuse'),
    '8cc2beb8514e8374b8f4fd1493b60360': ('masked_layered_diffuse.shader', 'Custom/Masked and Layered Diffuse'),
    'f12949e13cd847f46851da206bba890d': ('depth_mask.shader', 'Depth Mask'),
    'a405d1747c4c47c40966d83e4fafb12b': ('lightmapped_transparent.shader', 'Legacy Shaders/Lightmapped/Transparent'),
}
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
    if old in CUSTOM_SHADERS:
        sfile, sname = CUSTOM_SHADERS[old]
        ssrc = os.path.join(HERE, 'custom_shaders', sfile)
        if os.path.isfile(ssrc):
            shutil.copyfile(ssrc, p)
            shader_kept.append((p, sname + ' (custom)'))
            custom_replaced += 1
        else:
            log('WARNING custom shader source missing:', ssrc)
        continue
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
log('exported shaders remapped=%d custom=%d kept=%d fallback=%d' % (len(shader_mapped_delete), custom_replaced, len(shader_kept), len(shader_fallback)))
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
tmp_dests = [TMP_DIR, os.path.join(TMP_ESSENTIAL_DIR, 'Shaders')]
tmp_copied = 0
if os.path.isdir(tmp_src):
    for f in sorted(os.listdir(tmp_src)):
        if f.startswith('tmp_') or f.startswith('TMPro'):
            if f.endswith('.cginc'):
                for td in tmp_dests:
                    if not os.path.isdir(td):
                        continue
                    dst = os.path.join(td, f)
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
# drop exported TMP example scripts (official package provides TMP)
tmp_examples = os.path.join(SCRIPTS, 'Assembly-CSharp', 'TMPro')
rm_path(tmp_examples)
rm_path(tmp_examples + '.meta')
# remove AssetRipper editor patch; we copy our own build script below
ed_dir = os.path.join(ASSETS, 'Editor')
rm_path(ed_dir)
rm_path(ed_dir + '.meta')
# MIDI files were rendered offline to OGG; StreamingAssets (soundfont + mid) is unused
sa_dir = os.path.join(ASSETS, 'StreamingAssets')
rm_path(sa_dir)
rm_path(sa_dir + '.meta')
log('deleted stub dirs:', len(stub_dirs), '+ firstpass + TMPro examples + old Editor + StreamingAssets')

# ------------------------------------------------ FluidMidi -> AudioSource stub
fm_root = os.path.join(SCRIPTS, 'ThunkMonkey.FluidMidi.Runtime')
fm_fs = os.path.join(fm_root, 'FluidSynth')
rm_path(fm_fs)
rm_path(fm_fs + '.meta')
for fn in ('Settings.cs',):
    p = os.path.join(fm_root, 'FluidMidi', fn)
    rm_path(p)
    rm_path(p + '.meta')
fm_stub_dir = os.path.join(HERE, 'midi_stubs')
fm_copied = 0
if os.path.isdir(fm_stub_dir):
    for f in sorted(os.listdir(fm_stub_dir)):
        if f.endswith('.cs'):
            dst = os.path.join(fm_root, 'FluidMidi', f)
            if os.path.isdir(os.path.dirname(dst)):
                shutil.copyfile(os.path.join(fm_stub_dir, f), dst)
                fm_copied += 1
log('FluidMidi OGG playback stubs copied:', fm_copied)

# ------------------------------------------------ rendered MIDI loops -> Resources
midi_src = os.path.join(HERE, 'midi')
midi_dst = os.path.join(ASSETS, 'Resources', 'Colon5Midi')
os.makedirs(midi_dst, exist_ok=True)
audio_meta_tmpl = read_text(os.path.join(ASSETS, 'AudioClip', '1PR_AmComing.ogg.meta'))
midi_copied = 0
for fn in ('escape.ogg', 'boss_melody.ogg', 'boss_drums.ogg'):
    sp = os.path.join(midi_src, fn)
    if not os.path.isfile(sp):
        log('WARNING rendered MIDI clip missing:', sp)
        continue
    dp = os.path.join(midi_dst, fn)
    shutil.copyfile(sp, dp)
    mguid = hashlib.md5(('colon5midi:' + fn).encode('utf-8')).hexdigest()
    m = audio_meta_tmpl
    if m:
        m = re.sub(r'(?m)^guid: [0-9a-f]{32}\s*$', 'guid: ' + mguid, m, count=1)
        m = re.sub(r'(?m)^(    loadType: )\d+', r'\g<1>1', m, count=1)
        m = re.sub(r'(?m)^(    compressionFormat: )\d+', r'\g<1>1', m, count=1)
        m = re.sub(r'(?m)^(    quality: )[^\r\n]+', r'\g<1>0.8', m, count=1)
    else:
        m = ('fileFormatVersion: 2\nguid: %s\nAudioImporter:\n  serializedVersion: 6\n  defaultSettings:\n'
             '    loadType: 1\n    sampleRateSetting: 0\n    sampleRateOverride: 0\n    compressionFormat: 1\n'
             '    quality: 0.8\n    conversionMode: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n'
             '  normalize: 0\n  preloadAudioData: 1\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n') % mguid
    write_text(dp + '.meta', m)
    midi_copied += 1
log('rendered MIDI OGG clips copied:', midi_copied)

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
    ('defaultScreenWidth', '1280'),
    ('defaultScreenHeight', '720'),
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

# ------------------------------------------------ QualitySettings
qs_path = os.path.join(PROJ, 'ProjectSettings', 'QualitySettings.asset')
qs = read_text(qs_path)
nqs = re.sub(r'(?m)^    Android: \d+', '    Android: 0', qs)
if nqs != qs:
    write_text(qs_path, nqs)
    log('patched QualitySettings Android default -> 0')
else:
    log('QualitySettings Android key unchanged/missing')

# ------------------------------------------------ Audio import settings
audio_files = 0
audio_patched = 0
for ap in iter_files(ASSETS, {'.meta'}):
    at = read_text(ap)
    if 'AudioImporter:' not in at:
        continue
    audio_files += 1
    nat = at
    m = re.search(r'(?ms)^(  defaultSettings:\r?\n)(.*?)(?=^  \S)', nat)
    if m:
        blk = m.group(2)
        nblk = re.sub(r'(?m)^(    loadType: )\d+', r'\g<1>1', blk, count=1)
        nblk = re.sub(r'(?m)^(    compressionFormat: )\d+', r'\g<1>1', nblk, count=1)
        nblk = re.sub(r'(?m)^(    quality: )[^\r\n]+', r'\g<1>0.7', nblk, count=1)
        nat = nat[:m.start(2)] + nblk + nat[m.end(2):]
    if nat != at:
        write_text(ap, nat)
        audio_patched += 1
log('AudioImporter Vorbis/CompressedInMemory/q0.7: patched=%d audio metas=%d' % (audio_patched, audio_files))

# ------------------------------------------ legacy Input -> bridge rewrite
asm_cs = os.path.join(SCRIPTS, 'Assembly-CSharp')
input_rewrites = 0
input_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    ns, cnt = INPUT_RE.subn(r'Colon5MobileInput.\1', s)
    if cnt:
        write_text(p, ns)
        input_rewrites += cnt
        input_files += 1
log('legacy Input rewrites: %d in %d files' % (input_rewrites, input_files))

for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    for m in re.finditer(r'(?<![A-Za-z0-9_.])(?:UnityEngine\.)?Input\.(GetKey|GetKeyDown|GetKeyUp|GetAxis|GetAxisRaw|GetButton|GetButtonDown|GetButtonUp|GetMouseButton|GetMouseButtonDown|GetMouseButtonUp|anyKeyDown|mousePosition)\b', s):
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
		if (item == null || index < 0 || index >= item.Length)
		{
			return;
		}
		itemSelected = index;
		UpdateItemSelection();
	}
'''
        pos = cls.end()
        gcs = gcs[:pos] + inject + gcs[pos:]
        write_text(gcs_path, gcs)
        log('patched GameControllerScript (SelectItemSlot)')
    else:
        log('WARNING GameControllerScript inject failed (class found=%s existing=%s)' % (bool(cls), 'SelectItemSlot(' in gcs))

    # Mobile Use is a single action: do not let the held mouse-button edge and
    # InputManager's Q edge both fire UseItem (coin -> instantly using BSODA).
    use_pat = re.compile(
        r'if \(\((?:Colon5MobileInput|(?:UnityEngine\.)?Input)\.GetMouseButtonDown\(1\) \|\| '
        r'Singleton<InputManager>\.Instance\.GetActionKey\(InputAction\.UseItem\)\) && Time\.timeScale != 0f\)')
    gcs, n_use = use_pat.subn('if (Colon5MobileInput.GetMouseButtonDown(1) && Time.timeScale != 0f)', gcs)
    if n_use:
        write_text(gcs_path, gcs)
        log('patched GameControllerScript UseItem single-trigger (%d)' % n_use)
    else:
        log('WARNING GameControllerScript UseItem trigger marker missing')
else:
    log('WARNING GameControllerScript.cs missing')

# ------------------------------------------ PlayerScript: sensitivity + analog movement
ps_path2 = os.path.join(asm_cs, 'PlayerScript.cs')
ps2 = read_text(ps_path2)
if ps2:
    ps2n, n_sens = re.subn(
        r'mouseSensitivity = PlayerPrefs\.GetInt\("SliderCustom_MouseSensitivity"\);',
        'mouseSensitivity = Mathf.Max(1f, (float)PlayerPrefs.GetInt("SliderCustom_MouseSensitivity", 2));',
        ps2)
    if n_sens:
        ps2 = ps2n
        log('patched PlayerScript mouseSensitivity (%d)' % n_sens)
    else:
        log('WARNING PlayerScript SliderCustom_MouseSensitivity marker missing')
    ps2n, n_analog = re.subn(r'PlayerPrefs\.GetInt\("AnalogMove"\)\s*==\s*1', 'true', ps2)
    if n_analog:
        ps2 = ps2n
        log('patched PlayerScript analog move always on')
    else:
        log('WARNING PlayerScript AnalogMove marker missing')
    start = ps2.find('Vector3 vector = new Vector3(0f, 0f, 0f);')
    end = ps2.find('if (stamina > 0f)', max(0, start))
    if start >= 0 and end > start:
        new_move = '''Vector3 vector = base.transform.forward * Colon5MobileInput.Move.y;
		Vector3 vector2 = base.transform.right * Colon5MobileInput.Move.x;
		if (Mathf.Abs(Colon5MobileInput.Move.y) < 0.01f)
		{
			if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveForward))
			{
				vector = base.transform.forward;
			}
			else if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveBackward))
			{
				vector = -base.transform.forward;
			}
		}
		if (Mathf.Abs(Colon5MobileInput.Move.x) < 0.01f)
		{
			if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveRight))
			{
				vector2 = base.transform.right;
			}
			else if (Singleton<InputManager>.Instance.GetActionKey(InputAction.MoveLeft))
			{
				vector2 = -base.transform.right;
			}
		}
		moving = (vector.sqrMagnitude > 0.0001f) || (vector2.sqrMagnitude > 0.0001f);
		'''
        ps2 = ps2[:start] + new_move + ps2[end:]
        log('patched PlayerScript movement -> 360-degree analog joystick')
    else:
        log('WARNING PlayerScript movement block marker missing start=%s end=%s' % (start, end))
    write_text(ps_path2, ps2)
else:
    log('WARNING PlayerScript.cs missing (analog patch)')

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

# ------------------------------------------ Android: touch-driven in-game cursor
igc_path = os.path.join(asm_cs, 'InGameCursorController.cs')
igc = read_text(igc_path)
if igc:
    pointer_old = '''		pointerEventData = new PointerEventData(eventSystem);
		pointerEventData.position = RectTransformUtility.WorldToScreenPoint(c, savingInGameCursor.transform.position);'''
    pointer_new = '''		if (Application.platform == RuntimePlatform.Android && Colon5MobileInput.MenuPointerActive)
		{
			Vector2 localTouch;
			RectTransform cursorParent = savingInGameCursor.transform.parent as RectTransform;
			Canvas cursorCanvas = cursorParent != null ? cursorParent.GetComponent<Canvas>() : null;
			Camera cursorCamera = (cursorCanvas != null && cursorCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? cursorCanvas.worldCamera : null;
			if (cursorParent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(cursorParent, Colon5MobileInput.MenuPointerScreen, cursorCamera, out localTouch))
			{
				position.x = Mathf.Clamp(localTouch.x, minRange.x, maxRange.x);
				position.y = Mathf.Clamp(localTouch.y, minRange.y, maxRange.y);
				localPosition.x = Mathf.RoundToInt(position.x);
				localPosition.y = Mathf.RoundToInt(position.y);
				savingInGameCursor.transform.localPosition = localPosition;
			}
		}
		pointerEventData = new PointerEventData(eventSystem);
		if (Application.platform == RuntimePlatform.Android && Colon5MobileInput.MenuPointerActive)
		{
			pointerEventData.position = Colon5MobileInput.MenuPointerScreen;
		}
		else
		{
			pointerEventData.position = RectTransformUtility.WorldToScreenPoint(c, savingInGameCursor.transform.position);
		}'''
    if pointer_old in igc:
        igc = igc.replace(pointer_old, pointer_new, 1)
        log('patched InGameCursorController (touch pointer, Android enabled)')
    else:
        log('WARNING InGameCursorController pointer marker missing')
    write_text(igc_path, igc)
else:
    log('WARNING InGameCursorController.cs missing')

cfs_path = os.path.join(asm_cs, 'CursorFollowScript.cs')
cfs = read_text(cfs_path)
if cfs:
    pat = re.compile(r'(private void Update\(\)\s*\{)')
    cfsn, n = pat.subn(lambda m: m.group(1) + '\n\t\tif (Application.platform == RuntimePlatform.Android)\n\t\t{\n\t\t\treturn;\n\t\t}', cfs, count=1)
    if n:
        cfs = cfsn
        write_text(cfs_path, cfs)
        log('patched CursorFollowScript Android guard')
    else:
        log('WARNING CursorFollowScript Update marker missing')

# ------------------------------------------ Cursor tag -> null-safe helper
cursor_files = 0
cursor_refs = 0
cursor_re = re.compile(r'GameObject\.FindGameObjectWithTag\("Cursor"\)\.GetComponent<Image>\(\)\.enabled\s*=\s*([^;]+);')
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s or 'FindGameObjectWithTag("Cursor")' not in s:
        continue
    ns, n = cursor_re.subn(r'Colon5MobileUtil.SetCursorImage(\1);', s)
    ns = ns.replace('Object.FindObjectOfType<CursorFollowScript>().GetComponent<Image>().enabled = false;',
                    'Colon5MobileUtil.DisableFollowCursor();')
    if ns != s:
        write_text(p, ns)
        cursor_files += 1
        cursor_refs += n
log('patched Cursor tag references: %d refs in %d files' % (cursor_refs, cursor_files))

# ------------------------------------------ MathGame prefab: disable TMP input field
mg_prefab = os.path.join(ASSETS, 'GameObject', 'MathGame.prefab')
mgs_prefab = read_text(mg_prefab)
if mgs_prefab:
    docs = re.split(r'(?m)^(?=--- !u!)', mgs_prefab)
    changed_docs = 0
    tmp_input_guid = 'dfb118be96e34ebd31373e9193059731'
    for i, d in enumerate(docs):
        if tmp_input_guid in d and 'm_Interactable: 1' in d:
            docs[i] = d.replace('m_Interactable: 1', 'm_Interactable: 0', 1)
            changed_docs += 1
    if changed_docs:
        write_text(mg_prefab, ''.join(docs))
    log('patched MathGame.prefab TMP_InputField non-interactable:', changed_docs)
else:
    log('WARNING MathGame.prefab missing')

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'Colon5Build.cs'), os.path.join(editor_dir, 'Colon5Build.cs'))
log('copied Colon5Build.cs -> Assets/Editor/Colon5Build.cs')

# ------------------------------------------------ overlay scripts (after Input rewrite)
ov = os.path.join(HERE, 'overlay')
ov_count = 0
if os.path.isdir(ov):
    dst_dir = os.path.join(SCRIPTS, 'Assembly-CSharp')
    os.makedirs(dst_dir, exist_ok=True)
    for f in sorted(os.listdir(ov)):
        if f.endswith('.cs'):
            shutil.copyfile(os.path.join(ov, f), os.path.join(dst_dir, f))
            ov_count += 1
log('overlay scripts copied into Assembly-CSharp:', ov_count)

# ------------------------------------------------ Control Freak 2 rig assets
ov_assets = os.path.abspath(os.path.join(HERE, '..', 'overlay', 'Assets'))
cf2_src = os.path.join(ov_assets, 'Plugins', 'Control-Freak-2')
cf2_dst = os.path.join(ASSETS, 'Plugins', 'Control-Freak-2')
if os.path.isdir(cf2_src):
    if os.path.exists(cf2_dst):
        rm_path(cf2_dst)
    shutil.copytree(cf2_src, cf2_dst)
    cf2_cs = sum(1 for r, d, fs in os.walk(cf2_dst) for f in fs if f.endswith('.cs'))
    log('copied Control Freak 2 plugin -> Assets/Plugins/Control-Freak-2 (%d .cs)' % cf2_cs)
else:
    log('WARNING CF2 plugin source missing:', cf2_src)

rig_src_dir = os.path.join(ov_assets, 'Mobile', 'Resources')
rig_dst_dir = os.path.join(ASSETS, 'Mobile', 'Resources')
if os.path.isdir(rig_src_dir):
    os.makedirs(rig_dst_dir, exist_ok=True)
    rig_copied = 0
    for f in ('CF2-Rig.prefab', 'CF2-Rig.prefab.meta'):
        src = os.path.join(rig_src_dir, f)
        if os.path.isfile(src):
            shutil.copyfile(src, os.path.join(rig_dst_dir, f))
            rig_copied += 1
    log('copied CF2-Rig prefab -> Assets/Mobile/Resources:', rig_copied)
else:
    log('WARNING CF2-Rig source missing:', rig_src_dir)

tex_src = os.path.join(ov_assets, 'Mobile', 'Texture2D')
tex_dst = os.path.join(ASSETS, 'Mobile', 'Texture2D')
if os.path.isdir(tex_src):
    if os.path.exists(tex_dst):
        rm_path(tex_dst)
    shutil.copytree(tex_src, tex_dst)
    tex_n = sum(1 for r, d, fs in os.walk(tex_dst) for f in fs if not f.endswith('.meta'))
    log('copied CF2 textures -> Assets/Mobile/Texture2D (%d files)' % tex_n)
else:
    log('WARNING CF2 textures source missing:', tex_src)

log('=== PREPARE DONE ===')
