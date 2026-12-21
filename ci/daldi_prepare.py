#!/usr/bin/env python3
"""Prepare the AssetRipper Daldi export for Unity 2022.3 by swapping stub
package scripts/shaders for real Unity packages and pruning dead stubs."""
import json
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(sys.argv[1])
PKG = os.path.abspath(sys.argv[2])
ASSETS = os.path.join(PROJ, 'Assets')
SCRIPTS = os.path.join(ASSETS, 'Scripts')
OG = os.path.join(PROJ, 'Packages')

KEEP_DIRS = {
    'Assembly-CSharp',
    'DOTween',
    'GameJoltRuntime',
    'ThunkMonkey.FluidMidi.Runtime',
    'Unity.InputSystem.RebindingUI',
}

TEXT_EXTS = {
    '.unity', '.prefab', '.asset', '.mat', '.controller', '.playable', '.anim',
    '.overrideController', '.mixer', '.mask', '.spriteatlas', '.guiskin',
    '.fontsettings', '.renderTexture', '.cubemap', '.flare', '.physicMaterial',
    '.physicsMaterial2D', '.brush', '.terrainlayer', '.preset', '.lighting',
    '.inputactions', '.shadervariants',
}

GUID_FULL = re.compile(r'[0-9a-f]{32}')
SCRIPT_REF = re.compile(r'm_Script:\s*\{fileID: -?\d+, guid: ([0-9a-f]{32}), type: \d+\}')


def log(*a):
    print('[prep]', *a, flush=True)


def read_text(p):
    try:
        with open(p, 'r', encoding='utf-8', errors='replace') as f:
            return f.read()
    except Exception:
        return ''


def write_text(p, s):
    with open(p, 'w', encoding='utf-8') as f:
        f.write(s)


def read_guid(meta_path):
    if not os.path.isfile(meta_path):
        return None
    m = re.search(r'^guid: ([0-9a-f]{32})\s*$', read_text(meta_path), re.M)
    return m.group(1) if m else None


def iter_files(base, exts=None):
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
pkg_meta = {}  # name -> {dir, version}
pkg_cache_names = []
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
    pkg_meta[name] = {'dir': dst, 'version': ver}
    pkg_cache_names.append(name)
log('embedded packages:', ', '.join(f'{n}@{pkg_meta[n]["version"]}' for n in pkg_cache_names))

# ------------------------------------------------------- real script types
# strong: file stem == type name; weak: type declared in file with another name
real_strong = {}
real_weak = {}
real_type_unique = {}

for name, info in pkg_meta.items():
    base = info['dir']
    for root, dirs, files in os.walk(base):
        for f in files:
            if not f.endswith('.cs'):
                continue
            p = os.path.join(root, f)
            guid = read_guid(p + '.meta')
            if not guid:
                continue
            s = read_text(p)
            nss = re.findall(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', s)
            if not nss:
                nss = ['']
            stem = f[:-3]
            types = set(re.findall(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)', s))
            types.add(stem)
            for ns in nss:
                real_strong.setdefault((ns, stem), guid)
                for t in types:
                    real_weak.setdefault((ns, t), guid)
            for t in types:
                real_type_unique.setdefault(t, set()).add(guid)

log('real script types: strong=%d weak=%d' % (len(real_strong), len(real_weak)))

# ------------------------------------------------ stub guid -> real guid
guid_map = {}
stub_dirs = []
stub_guids_to_delete = set()
unmapped_pkg_stubs = []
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
            stub_guids_to_delete.add(old)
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

log('package stub scripts mapped=%d unmapped=%d' % (len(guid_map), len(unmapped_pkg_stubs)))

# --------------------------------------------------------------- shaders
# URP's built-in lit shaders compile fine in CI but come out magenta at
# runtime on the Android player (seen on Grey.mat floors). Force those
# exported shaders through the generated unlit fallback instead: the exported
# shader file keeps its GUID, so every material picks the fallback up without
# touching any material asset.
FORCED_FALLBACK_SHADERS = {
    'Universal Render Pipeline/Simple Lit',
    'Universal Render Pipeline/Lit',
    'Universal Render Pipeline/Unlit',
}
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


def make_fallback_shader(name, dummy):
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
        Tags {{ "RenderType"="TransparentCutout" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }}
        Pass {{
            Name "Unlit"
            Tags {{ "LightMode"="UniversalForward" }}
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 {tex}_ST;
            half4 {col};
            CBUFFER_END
            TEXTURE2D({tex}); SAMPLER(sampler{tex});
            struct Attributes {{ float4 positionOS : POSITION; float2 uv : TEXCOORD0; }};
            struct Varyings {{ float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; }};
            Varyings vert (Attributes IN) {{
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, {tex});
                return OUT;
            }}
            half4 frag (Varyings IN) : SV_Target {{
                half4 c = SAMPLE_TEXTURE2D({tex}, sampler{tex}, IN.uv) * {col};
                clip(c.a - 0.01);
                return c;
            }}
            ENDHLSL
        }}
    }}
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}}
'''


shader_mapped_delete = []
shader_fallback = []
for root, dirs, files in os.walk(ASSETS):
    if os.path.abspath(root).startswith(os.path.abspath(TMP_DIR)):
        continue
    for f in files:
        if not f.endswith('.shader'):
            continue
        p = os.path.join(root, f)
        mp = p + '.meta'
        old = read_guid(mp)
        if not old:
            continue
        name = shader_name_of(p)
        if name and name in real_shaders:
            guid_map[old] = real_shaders[name]
            shader_mapped_delete.append((p, name))
        else:
            shader_fallback.append((p, name or f))

log('exported shaders remapped=%d fallback=%d' % (len(shader_mapped_delete), len(shader_fallback)))

# --------------------------------- rewrite GUIDs in all YAML-ish assets
script_ref_used = set()
changed_files = 0
changed_refs = 0
yaml_files = list(iter_files(ASSETS, TEXT_EXTS))
for p in yaml_files:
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

# report unmapped deleted package scripts that are actually referenced
unmapped_used = []
for old, d, ns, stem in unmapped_pkg_stubs:
    if old in script_ref_used:
        unmapped_used.append((d, ns, stem))
if unmapped_used:
    log('WARNING: referenced package stubs without real match:', len(unmapped_used))
    for d, ns, stem in unmapped_used[:80]:
        log('   UNMAPPED', d, ns, stem)
else:
    log('all referenced deleted-package stub scripts were mapped')

# apply shader changes
for p, name in shader_mapped_delete:
    rm_path(p)
    rm_path(p + '.meta')
for p, name in shader_fallback:
    write_text(p, make_fallback_shader(name, read_text(p)))
log('shader files updated: deleted=%d fallback=%d' % (len(shader_mapped_delete), len(shader_fallback)))

# copy real TMP shaders from Rook ci/shaders (keep export metas)
tmp_src = os.path.join(HERE, 'shaders')
os.makedirs(TMP_DIR, exist_ok=True)
tmp_copied = 0
if os.path.isdir(tmp_src):
    for f in sorted(os.listdir(tmp_src)):
        if f.startswith('tmp_') or f.startswith('TMPro'):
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
# __Generated is one of stub_dirs (not in KEEP_DIRS), already removed
log('deleted stub dirs:', len(stub_dirs), '+ firstpass')

# ------------------------------------------------ kept asmdef fixes
def fix_asmdef(rel, must_have, drop=()):
    p = os.path.join(SCRIPTS, rel)
    if not os.path.isfile(p):
        log('asmdef missing', rel)
        return
    try:
        d = json.loads(read_text(p))
    except Exception as e:
        log('asmdef parse fail', rel, repr(e))
        return
    refs = [r for r in (d.get('references') or []) if r not in drop]
    for r in must_have:
        if r not in refs:
            refs.append(r)
    d['references'] = refs
    d['allowUnsafeCode'] = True
    write_text(p, json.dumps(d, indent=2) + '\n')
    log('asmdef', rel, '->', refs)


fix_asmdef('ThunkMonkey.FluidMidi.Runtime/ThunkMonkey.FluidMidi.Runtime.asmdef', ['Unity.Collections'])
fix_asmdef('Unity.InputSystem.RebindingUI/Unity.InputSystem.RebindingUI.asmdef',
           ['Unity.InputSystem', 'Unity.TextMeshPro', 'UnityEngine.UI'])
fix_asmdef('GameJoltRuntime/GameJoltRuntime.asmdef', ['UnityEngine.UI'])
fix_asmdef('DOTween/DOTween.asmdef', [])

# --------------------------------------- RebindingUI real sample sources
is_dir = os.path.join(PKG, 'com.unity.inputsystem')
sample_src = {}
for root, dirs, files in os.walk(is_dir):
    for f in files:
        if f in ('RebindActionUI.cs', 'RebindSaveLoad.cs', 'GamepadIconsExample.cs'):
            sample_src[f] = os.path.join(root, f)
reb_files = {
    'RebindActionUI.cs': os.path.join(SCRIPTS, 'Unity.InputSystem.RebindingUI', 'UnityEngine', 'InputSystem', 'Samples', 'RebindUI', 'RebindActionUI.cs'),
    'GamepadIconsExample.cs': os.path.join(SCRIPTS, 'Unity.InputSystem.RebindingUI', 'UnityEngine', 'InputSystem', 'Samples', 'RebindUI', 'GamepadIconsExample.cs'),
    'RebindSaveLoad.cs': os.path.join(SCRIPTS, 'Unity.InputSystem.RebindingUI', 'RebindSaveLoad.cs'),
}
for f, dst in reb_files.items():
    if f in sample_src and os.path.isfile(dst):
        shutil.copyfile(sample_src[f], dst)
        log('overwrote RebindingUI sample', f, '<-', os.path.relpath(sample_src[f], PKG))
    else:
        log('WARNING RebindingUI sample missing', f, 'src=', sample_src.get(f), 'dst_exists=', os.path.isfile(dst))

# ------------------------------------------------ strip Discord SDK
DISCORD_USING = re.compile(r'(?m)^\s*using\s+Discord(?:\.[\w.]+)?\s*;\s*\n?')
DISCORD_FIELD = re.compile(r'(?m)^\s*(?:public|private|protected|internal)?\s*(?:static\s+)?(?:readonly\s+)?(?:global::)?Discord\.[\w.<>]+\s+\w+\s*;\s*\n?')
stripped = 0
kept_dirs = ['Assembly-CSharp', 'DOTween', 'GameJoltRuntime', 'ThunkMonkey.FluidMidi.Runtime', 'Unity.InputSystem.RebindingUI']
for d in kept_dirs:
    base = os.path.join(SCRIPTS, d)
    for p in iter_files(base, {'.cs'}):
        s = read_text(p)
        if 'Discord' not in s:
            continue
        ns = DISCORD_USING.sub('', s)
        ns = DISCORD_FIELD.sub('', ns)
        if ns != s:
            write_text(p, ns)
            stripped += 1
            log('stripped Discord SDK refs from', os.path.relpath(p, PROJ))
# check for leftover direct SDK refs
left = []
for d in kept_dirs:
    for p in iter_files(os.path.join(SCRIPTS, d), {'.cs'}):
        s = read_text(p)
        if re.search(r'\bglobal::Discord\b|^\s*using\s+Discord\b|\bDiscord\.Discord\b', s, re.M):
            left.append(os.path.relpath(p, PROJ))
if left:
    log('WARNING leftover direct Discord refs:', left[:20])
else:
    log('Discord SDK stripped from', stripped, 'files, no direct refs left')

# ------------------------------------------------ manifest.json
try:
    orig = json.loads(read_text(os.path.join(OG, 'manifest.json')))
except Exception:
    orig = {'dependencies': {}}
deps = {k: v for k, v in (orig.get('dependencies') or {}).items() if k.startswith('com.unity.modules.')}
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
if nps != ps:
    write_text(ps_path, nps)
    log('patched defaultCursor')
else:
    log('WARNING defaultCursor not patched')

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'DaldiBuild.cs'), os.path.join(editor_dir, 'DaldiBuild.cs'))
log('copied DaldiBuild.cs -> Assets/Editor/DaldiBuild.cs')

# ------------------------------------------------ overlay
ov = os.path.join(HERE, 'overlay')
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

# ------------------------------------------------ Android port splash credit
# Second splash logo: replace the original modder credit with the port credit
# (ci/assets/splash_larik22880.png), see ci/daldi_splash.py for the details.
try:
    if HERE not in sys.path:
        sys.path.insert(0, HERE)
    import daldi_splash
    daldi_splash.patch(PROJ)
except Exception as exc:  # a broken splash must not kill the whole build
    log('WARNING splash credit not patched:', repr(exc))

log('=== PREPARE DONE ===')
