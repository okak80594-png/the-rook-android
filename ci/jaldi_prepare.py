#!/usr/bin/env python3
"""Prepare the AssetRipper JALDI export for Unity 2022.3 Android Mono."""
import hashlib
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import tarfile
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(sys.argv[1])
PKG = os.path.abspath(sys.argv[2])
ASSETS = os.path.join(PROJ, 'Assets')
SCRIPTS = os.path.join(ASSETS, 'Scripts')
OG = os.path.join(PROJ, 'Packages')

KEEP_DIRS = {
    'Assembly-CSharp',
    'GameJoltRuntime',
    'GameJoltDemos',
}

FORCED_FALLBACK_SHADERS = {
    'Universal Render Pipeline/Simple Lit',
    'Universal Render Pipeline/Lit',
    'Universal Render Pipeline/Unlit',
}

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
    print('[jaldi-prep]', *a, flush=True)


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


def replace_method_body(src, name, body):
    m = re.search(
        r'(?m)^([ \t]*(?:public\s+|private\s+|protected\s+|internal\s+)?'
        r'(?:static\s+|virtual\s+|override\s+|new\s+|sealed\s+)*void\s+' +
        re.escape(name) + r'\s*\(\s*\)\s*)\{', src)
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


# ---------------------------------------------------------------- packages
os.makedirs(OG, exist_ok=True)
pkg_meta = {}
for n in sorted(os.listdir(PKG)):
    src = os.path.join(PKG, n)
    pj_path = os.path.join(src, 'package.json')
    if not os.path.isfile(pj_path):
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
    # Remove every test folder inside embedded packages: NUnit/TestRunner are not available.
    for root, dirs, files in os.walk(dst, topdown=True):
        for dname in list(dirs):
            low = dname.lower()
            is_test_dir = (
                low in ('tests', 'test', 'tests~', 'test~')
                or low.endswith('.tests') or low.endswith('.test')
                or low.endswith('tests') and 'latest' not in low
                or 'burstcompatibilitygen' in low
            )
            if is_test_dir:
                full = os.path.join(root, dname)
                rm_path(full)
                rm_path(full + '.meta')
                dirs.remove(dname)
    # Remove standalone test scripts left outside test folders (use UnityTest/NUnit).
    for root, dirs, files in os.walk(dst):
        for fname in list(files):
            if not fname.endswith('.cs'):
                continue
            fp = os.path.join(root, fname)
            src = read_text(fp)
            if re.search(
                    r'\[UnityTest\b|using\s+NUnit\.Framework\b|using\s+UnityEngine\.TestTools\b|'
                    r'using\s+UnityEngine\.TestRunner\b|using\s+UnityEditor\.TestTools\b', src):
                rm_path(fp)
                rm_path(fp + '.meta')
    pkg_meta[name] = {'dir': dst, 'version': ver}
log('embedded packages:', ', '.join('%s@%s' % (n, pkg_meta[n]['version']) for n in sorted(pkg_meta)))
for required in ('com.unity.ugui', 'com.unity.textmeshpro',
                 'com.unity.timeline', 'com.unity.postprocessing'):
    if required not in pkg_meta:
        log('ERROR: required package missing:', required)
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
log('package stub scripts mapped=%d unmapped=%d stub_dirs=%d' % (
    len(guid_map), len(unmapped_pkg_stubs), len(stub_dirs)))
for d, _ in stub_dirs:
    log('  stub dir:', d)

# Remove duplicate copies of official package scripts from Assembly-CSharp.
dup_deleted = 0
asm_dir = os.path.join(SCRIPTS, 'Assembly-CSharp')
if os.path.isdir(asm_dir):
    for p in list(iter_files(asm_dir, {'.cs'})):
        src = read_text(p)
        if not src:
            continue
        mns = re.search(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', src)
        ns = mns.group(1) if mns else ''
        classes = re.findall(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)', src)
        if not classes:
            continue
        cls = classes[0]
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
if not os.path.isfile(TMP_UP):
    log('ERROR: TMP Essential Resources unitypackage missing:', TMP_UP)
    sys.exit(1)
rm_path(TMP_ESSENTIAL_DIR)
rm_path(TMP_ESSENTIAL_DIR + '.meta')
official_shaders = {}
official_font_guid = None
official_font_material_guid = None
official_tmp_settings_guid = None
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
if official_font_guid is None:
    log('ERROR: official LiberationSans SDF font missing from TMP Essential Resources')
    sys.exit(1)

if official_font_material_guid is None:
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

# Drop broken/duplicate exported TMP Settings so the official package copy is the only one.
removed_settings = 0
for p in list(iter_files(ASSETS, {'.asset'})):
    if os.path.abspath(p).startswith(os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep):
        continue
    base = os.path.basename(p)
    if base.startswith('TMP Settings'):
        old_settings_guid = read_guid(p + '.meta')
        if old_settings_guid and official_tmp_settings_guid:
            guid_map[old_settings_guid] = official_tmp_settings_guid
        rm_path(p)
        rm_path(p + '.meta')
        removed_settings += 1
log('removed exported TMP Settings assets:', removed_settings)

# --------------------------------- exported TMP font assets: keep if valid, else remap
tmp_font_script_guids = set()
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
        log('TMP font broken -> LiberationSans: %s glyphs=%d chars=%d' % (
            os.path.relpath(p, PROJ), glyphs, chars))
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
        if m and m.group(1) not in FORCED_FALLBACK_SHADERS:
            real_shaders.setdefault(m.group(1), guid)
log('real package shaders:', len(real_shaders))

TMP_DIR = os.path.join(ASSETS, 'Resources', 'shaders')


def shader_name_of(p):
    m = re.search(r'Shader\s+"([^"]+)"', read_text(p))
    return m.group(1) if m else None


CUSTOM_SHADER_SOURCES = {
    'Custom/Multiple Texture Diffuse': r'''Shader "Custom/Multiple Texture Diffuse" {
    Properties {
        _Color ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _SecondTex ("Secondary (RGB) Trans (A)", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.5
    }
    SubShader {
        Tags { "IgnoreProjector"="True" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff
        sampler2D _MainTex;
        sampler2D _SecondTex;
        fixed4 _Color;
        struct Input {
            float2 uv_MainTex;
            float2 uv_SecondTex;
        };
        void surf (Input IN, inout SurfaceOutput o) {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            fixed4 s = tex2D(_SecondTex, IN.uv_SecondTex);
            o.Albedo = lerp(c.rgb, s.rgb * _Color.rgb, s.a);
            o.Alpha = c.a;
        }
        ENDCG
    }
    Fallback "Legacy Shaders/Transparent/Cutout/VertexLit"
}
''',
    'Custom/Masked and Layered Diffuse': r'''Shader "Custom/Masked and Layered Diffuse" {
    Properties {
        _Color ("Main Color", Color) = (1,1,1,1)
        _SecondTex ("Secondary (RGB) Trans (A)", 2D) = "white" {}
        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _Mask ("Mask (RGB) Trans (A)", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.5
    }
    SubShader {
        Tags { "IgnoreProjector"="True" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff
        sampler2D _MainTex;
        sampler2D _SecondTex;
        sampler2D _Mask;
        fixed4 _Color;
        struct Input {
            float2 uv_MainTex;
            float2 uv_SecondTex;
            float2 uv_Mask;
        };
        void surf (Input IN, inout SurfaceOutput o) {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            fixed4 s = tex2D(_SecondTex, IN.uv_SecondTex) * _Color;
            fixed4 m = tex2D(_Mask, IN.uv_Mask);
            o.Albedo = lerp(s.rgb, c.rgb, m.a);
            o.Alpha = lerp(s.a, c.a, m.a);
        }
        ENDCG
    }
    Fallback "Legacy Shaders/Transparent/Cutout/VertexLit"
}
''',
    'Depth Mask': r'''Shader "Depth Mask" {
    SubShader {
        Tags { "Queue"="Geometry-10" }
        Pass {
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };
            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(0,0,0,0); }
            ENDCG
        }
    }
}
''',
    'Legacy Shaders/Lightmapped/Transparent': r'''Shader "Legacy Shaders/Lightmapped/Transparent" {
    Properties {
        _Color ("Main Color", Color) = (1,1,1,1)
        _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _LightMap ("Lightmap (RGB)", 2D) = "black" {}
    }
    SubShader {
        Tags { "IgnoreProjector"="True" "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade nodynlightmap
        sampler2D _MainTex;
        sampler2D _LightMap;
        fixed4 _Color;
        struct Input {
            float2 uv_MainTex;
            float2 uv_LightMap;
        };
        void surf (Input IN, inout SurfaceOutput o) {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            fixed4 lm = tex2D(_LightMap, IN.uv_LightMap);
            o.Albedo = c.rgb;
            o.Emission = lm.rgb * c.rgb;
            o.Alpha = c.a;
        }
        ENDCG
    }
    Fallback "Legacy Shaders/Transparent/VertexLit"
}
''',
    'Universal Render Pipeline/2D/Sprite-Unlit-Default': r'''Shader "Custom/Sprite-Unlit-Default" {
    Properties {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _AlphaTex;
            fixed4 _Color;
            fixed4 _RendererColor;
            float4 _Flip;
            float _EnableExternalAlpha;
            struct appdata_t {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert (appdata_t IN) {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex * float4(_Flip.x, _Flip.y, 1, 1));
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color * _RendererColor;
                return OUT;
            }
            fixed4 frag (v2f IN) : SV_Target {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                fixed4 alpha = tex2D(_AlphaTex, IN.texcoord);
                c.a = lerp(c.a, alpha.a, _EnableExternalAlpha);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
''',
}


def make_fallback_shader(name, dummy):
    src = CUSTOM_SHADER_SOURCES.get(name)
    if src:
        return src
    twod = re.findall(r'(?m)^\s*(\w+)\s*\([^\n]*?,\s*2D\s*\)', dummy)
    cols = re.findall(r'(?m)^\s*(\w+)\s*\([^\n]*?,\s*Color\s*\)', dummy)
    tex = next((x for x in ('_BaseMap', '_MainTex', '_Base', '_Texture', '_MainTexture') if x in twod),
               twod[0] if twod else '_BaseMap')
    col = next((x for x in ('_BaseColor', '_Color', '_TintColor', '_Tint') if x in cols),
               cols[0] if cols else '_BaseColor')
    return f'''Shader "{name}" {{
    Properties {{
        {tex} ("Base Map", 2D) = "white" {{}}
        {col} ("Color", Color) = (1,1,1,1)
    }}
    SubShader {{
        Tags {{ "RenderType"="TransparentCutout" "Queue"="Geometry" }}
        Pass {{
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D {tex};
            float4 {tex}_ST;
            fixed4 {col};
            struct appdata {{ float4 vertex : POSITION; float2 uv : TEXCOORD0; }};
            struct v2f {{ float4 pos : SV_POSITION; float2 uv : TEXCOORD0; }};
            v2f vert (appdata v) {{
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, {tex});
                return o;
            }}
            fixed4 frag (v2f i) : SV_Target {{
                fixed4 c = tex2D({tex}, i.uv) * {col};
                clip(c.a - 0.01);
                return c;
            }}
            ENDCG
        }}
    }}
}}
'''


shader_mapped_delete = []
shader_fallback = []
shader_kept = []
TMP_ESSENTIAL_PREFIX = os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep
for p in iter_files(ASSETS, {'.shader'}):
    ap = os.path.abspath(p)
    if ap.startswith(TMP_ESSENTIAL_PREFIX):
        continue
    old = read_guid(p + '.meta')
    if not old:
        continue
    src = read_text(p)
    name = shader_name_of(p) or os.path.basename(p)
    if name in FORCED_FALLBACK_SHADERS or name == 'Universal Render Pipeline/2D/Sprite-Unlit-Default':
        shader_fallback.append((p, name))
    elif name in official_shaders:
        guid_map[old] = official_shaders[name]
        shader_mapped_delete.append((p, name))
    elif name in real_shaders:
        guid_map[old] = real_shaders[name]
        shader_mapped_delete.append((p, name))
    elif 'GrabPass' not in src and len(src) > 400 and 'Dummy' not in src and 'dummy' not in src:
        shader_kept.append((p, name))
    else:
        shader_fallback.append((p, name))
log('exported shaders remapped=%d kept=%d fallback=%d' % (
    len(shader_mapped_delete), len(shader_kept), len(shader_fallback)))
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
    for d, ns, stem in unmapped_used[:80]:
        log('   UNMAPPED', d, ns, stem)
else:
    log('all referenced deleted-package stub scripts were mapped')

for p, name in shader_mapped_delete:
    rm_path(p)
    rm_path(p + '.meta')
for p, name in shader_fallback:
    write_text(p, make_fallback_shader(name, read_text(p)))
log('shader files updated: deleted=%d fallback=%d kept=%d' % (
    len(shader_mapped_delete), len(shader_fallback), len(shader_kept)))

tmp_src = os.path.join(HERE, 'shaders')
os.makedirs(TMP_DIR, exist_ok=True)
tmp_copied = 0
if os.path.isdir(tmp_src):
    for f in sorted(os.listdir(tmp_src)):
        if (f.startswith('tmp_') or f.startswith('TMPro')) and f.endswith(('.shader', '.cginc')):
            shutil.copyfile(os.path.join(tmp_src, f), os.path.join(TMP_DIR, f))
            tmp_copied += 1
log('copied TMP shaders/includes:', tmp_copied)

# ------------------------------------------------ delete dead stub dirs
for d, full in stub_dirs:
    rm_path(full)
    rm_path(full + '.meta')
fp = os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass')
rm_path(fp)
rm_path(fp + '.meta')
log('deleted stub dirs:', len(stub_dirs), '+ firstpass')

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

# splash: Port By Larik22880
sys.path.insert(0, HERE)
try:
    import raldi_splash
    splash_res = raldi_splash.patch(PROJ, replace=True)
    log('patched splash -> Port By Larik22880:', splash_res)
except Exception as e:
    log('WARNING splash patch skipped:', repr(e))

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
    ns, cnt = INPUT_RE.subn(r'JaldiMobileInput.\1', s)
    if cnt:
        write_text(p, ns)
        input_rewrites += cnt
        input_files += 1
log('legacy Input rewrites: %d in %d files' % (input_rewrites, input_files))

for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    for m in re.finditer(
            r'(?<![A-Za-z0-9_.])(?:UnityEngine\.)?Input\.'
            r'(GetKey|GetKeyDown|GetKeyUp|GetAxis|GetAxisRaw|GetButton|GetButtonDown|GetButtonUp|'
            r'GetMouseButton|GetMouseButtonDown|GetMouseButtonUp|anyKeyDown|anyKey|mousePosition)\b', s):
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

# ------------------------------------------ GameControllerScript helpers
gcs_path = os.path.join(asm_cs, 'GameControllerScript.cs')
gcs = read_text(gcs_path)
if gcs:
    cls = re.search(r'public class GameControllerScript\b[^{]*\{', gcs)
    if cls and 'JaldiControlsAllowed(' not in gcs:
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

	public bool JaldiControlsAllowed()
	{
		return !gamePaused && !learningActive && player != null && !player.gameOver;
	}

	public bool JaldiLearningActive()
	{
		return learningActive;
	}
'''
        pos = cls.end()
        gcs = gcs[:pos] + inject + gcs[pos:]
        log('patched GameControllerScript helper methods')
    else:
        log('WARNING GameControllerScript helper inject failed (class=%s existing=%s)' % (
            bool(cls), 'JaldiControlsAllowed(' in gcs))
    write_text(gcs_path, gcs)
else:
    log('ERROR: GameControllerScript.cs missing')
    sys.exit(1)

# ------------------------------------------ PlayerScript: remove extra look multiplier
ps_path2 = os.path.join(asm_cs, 'PlayerScript.cs')
ps2 = read_text(ps_path2)
if ps2:
    ps2, n_look = re.subn(
        r'\s*\*\s*mouseSensitivity\s*\*\s*Time\.timeScale\s*\*\s*flipaturn',
        '', ps2, count=1)
    log('patched PlayerScript look multiplier:', bool(n_look))
    write_text(ps_path2, ps2)
else:
    log('ERROR: PlayerScript.cs missing')
    sys.exit(1)

# ------------------------------------------ PlayerMovement (TestRoom): remove extra look multiplier
pm_path = os.path.join(asm_cs, 'PlayerMovement.cs')
pm = read_text(pm_path)
if pm:
    pm, n_pm = re.subn(
        r'\s*\*\s*mouseSensitivity\s*\*\s*Time\.deltaTime\s*\*\s*Time\.timeScale',
        '', pm, count=1)
    log('patched PlayerMovement look multiplier:', bool(n_pm))
    write_text(pm_path, pm)
else:
    log('WARNING PlayerMovement.cs missing')

# ------------------------------------------ sliders must keep sane 0.1..10 defaults
ms_path = os.path.join(asm_cs, 'MouseSliderScript.cs')
ms = read_text(ms_path)
if ms:
    ms_body = '''		if (slider == null)
		{
			return;
		}
		float value = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
		if (value > 10.5f)
		{
			value /= 100f;
		}
		value = Mathf.Clamp(value, 0.1f, 10f);
		slider.value = value;
		PlayerPrefs.SetFloat("MouseSensitivity", value);'''
    ms, n_ms = replace_method_body(ms, 'Start', ms_body)
    log('patched MouseSliderScript Start:', bool(n_ms))
    write_text(ms_path, ms)
else:
    log('WARNING MouseSliderScript.cs missing')

om_path = os.path.join(asm_cs, 'OptionsManager.cs')
om = read_text(om_path)
if om:
    om_body = '''		if (slider != null)
		{
			float value = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
			if (value > 10.5f)
			{
				value /= 100f;
			}
			value = Mathf.Clamp(value, 0.1f, 10f);
			slider.value = value;
			PlayerPrefs.SetFloat("MouseSensitivity", value);
		}
		if (PlayerPrefs.HasKey("OptionsSet"))
		{
			if (rumble != null)
			{
				rumble.isOn = PlayerPrefs.GetInt("Rumble") == 1;
			}
			if (analog != null)
			{
				analog.isOn = PlayerPrefs.GetInt("AnalogMove") == 1;
			}
		}
		else
		{
			PlayerPrefs.SetInt("OptionsSet", 1);
			if (analog != null)
			{
				analog.isOn = true;
			}
			if (rumble != null)
			{
				rumble.isOn = false;
			}
		}'''
    om, n_om = replace_method_body(om, 'Start', om_body)
    log('patched OptionsManager Start:', bool(n_om))
    write_text(om_path, om)
else:
    log('WARNING OptionsManager.cs missing')

# ------------------------------------------------ bundled BepInEx archive
res_dir = os.path.join(ASSETS, 'Resources')
os.makedirs(res_dir, exist_ok=True)
bep_src = os.path.join(HERE, 'jaldi_bepinex.bytes')
if not os.path.isfile(bep_src):
    log('ERROR: bundled BepInEx archive missing:', bep_src)
    sys.exit(1)
bep_dst = os.path.join(res_dir, 'JaldiBepInEx.bytes')
shutil.copyfile(bep_src, bep_dst)
log('copied JaldiBepInEx.bytes:', os.path.getsize(bep_dst), 'bytes')

# ------------------------------------------------ restore Grass ground texture/material
# AssetRipper exported duplicate Grass.png / grass.png metas with the same GUID,
# which made Unity drop the texture and left Grass.mat with an empty _MainTex
# (the whole outside ground rendered pure white).
grass_png_src = os.path.join(HERE, 'assets', 'grass.png')
if not os.path.isfile(grass_png_src):
    log('ERROR: assets/grass.png missing')
    sys.exit(1)
tex_dir = os.path.join(ASSETS, 'Texture2D')
os.makedirs(tex_dir, exist_ok=True)
grass_guid = None
grass_meta_path = os.path.join(tex_dir, 'Grass.png.meta')
if os.path.isfile(grass_meta_path):
    m = re.search(r'^guid: ([0-9a-f]{32})\s*$', read_text(grass_meta_path), re.M)
    if m:
        grass_guid = m.group(1)
if not grass_guid:
    grass_guid = '91c4ef0aa8cee664989800fd6cfff2e2'
for f in list(os.listdir(tex_dir)):
    if f.lower() in ('grass.png', 'grass.png.meta'):
        os.remove(os.path.join(tex_dir, f))
shutil.copyfile(grass_png_src, os.path.join(tex_dir, 'Grass.png'))
grass_meta = read_text(os.path.join(HERE, 'assets', 'grass.png.meta')) or ('fileFormatVersion: 2\nguid: ' + grass_guid + '\nTextureImporter:\n  serializedVersion: 12\n')
grass_meta = re.sub(r'^guid: [0-9a-f]{32}', 'guid: ' + grass_guid, grass_meta, count=1, flags=re.M)
grass_meta = re.sub(r'(?m)^(  textureType:) \d+', r'\1 0', grass_meta)
grass_meta = re.sub(r'(?m)^(  spriteMode:) \d+', r'\1 0', grass_meta)
grass_meta = re.sub(r'(?m)^(  alphaIsTransparency:) \d+', r'\1 0', grass_meta)
write_text(os.path.join(tex_dir, 'Grass.png.meta'), grass_meta)
grass_mats = 0
grass_mat_fixed = 0
for p in iter_files(ASSETS, {'.mat'}):
    if os.path.basename(p) != 'Grass.mat':
        continue
    grass_mats += 1
    ms = read_text(p)
    ms2, nfix = re.subn(r'(_MainTex:\s*\n\s*m_Texture:\s*)\{[^}]*\}',
                        r'\1{fileID: 2800000, guid: ' + grass_guid + ', type: 3}', ms, count=1)
    if nfix:
        write_text(p, ms2)
        grass_mat_fixed += 1
    else:
        log('WARNING Grass.mat _MainTex not matched:', p)
log('grass restored: mats=%d fixed=%d guid=%s' % (grass_mats, grass_mat_fixed, grass_guid))

# ------------------------------------------------ Android UnityExplorer UI assets
ui_src_dir = os.path.join(HERE, 'assets')
ui_dst_dir = os.path.join(ASSETS, 'JaldiUnityExplorerUI')
os.makedirs(ui_dst_dir, exist_ok=True)
for ui_name in ('CONSOLA.ttf', 'arial.ttf', 'DefaultUI.shader'):
    ui_src = os.path.join(ui_src_dir, ui_name)
    if not os.path.isfile(ui_src):
        log('ERROR: missing UI asset:', ui_src)
        sys.exit(1)
    shutil.copyfile(ui_src, os.path.join(ui_dst_dir, ui_name))
log('copied UnityExplorer UI assets:', ui_dst_dir)

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'JaldiBuild.cs'), os.path.join(editor_dir, 'JaldiBuild.cs'))
shutil.copyfile(os.path.join(HERE, 'assets', 'Mono.Cecil.dll'), os.path.join(editor_dir, 'Mono.Cecil.dll'))
log('copied JaldiBuild.cs and Mono.Cecil.dll -> Assets/Editor/')

# ------------------------------------------------ overlay (after Input rewrite)
ov = os.path.join(HERE, 'overlay_jaldi')
ov_count = 0
if not os.path.isdir(ov):
    log('ERROR: overlay_jaldi missing:', ov)
    sys.exit(1)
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
