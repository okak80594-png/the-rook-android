#!/usr/bin/env python3
"""Prepare AssetRipper CrackHouse Modded export for Unity 2022.3 (built-in RP)."""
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
    'Antlr3.Runtime',
    'Bolt.Core.Runtime',
    'Bolt.Flow.Runtime',
    'Bolt.State.Runtime',
    'Ludiq.Core.Runtime',
    'Ludiq.Graphs.Runtime',
    'GameJoltRuntime',
    'GameJoltDemos',
    'Melanchall.DryWetMidi',
    'MiscUtil',
    'Newtonsoft.Json',
    'SimpleFileBrowser.Runtime',
    'System.Runtime.CompilerServices.Unsafe',
    'ThunkMonkey.FluidMidi.Runtime',
    'Unity.Addressables',
    'Unity.Localization',
    'Unity.ResourceManager',
    'Unity.ScriptableBuildPipeline',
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

CUSTOM_SHADERS = {
    'Custom_Sprite-Lighting.shader',
    'Custom_VertexSnappedGeneric.shader',
    'Custom_DepthReserve.shader',
    'Universal Render Pipeline_2D_Sprite-Lit-Default.shader',
}

REWIRED_STUBS = {
    'InputManager.cs': 'using UnityEngine;\nnamespace Rewired { public sealed class InputManager : MonoBehaviour {} }\n',
    'UI/ControlMapper/ControlMapper.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ControlMapper : MonoBehaviour {} }\n',
    'UI/ControlMapper/ButtonInfo.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ButtonInfo : UIElementInfo {} }\n',
    'UI/ControlMapper/CustomButton.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CustomButton : UnityEngine.UI.Button {} }\n',
    'UI/ControlMapper/ThemedElement.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ThemedElement : MonoBehaviour {} }\n',
    'UI/ControlMapper/UIGroup.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class UIGroup : MonoBehaviour {} }\n',
    'UI/ControlMapper/CanvasScalerExt.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CanvasScalerExt : UnityEngine.UI.CanvasScaler {} }\n',
    'UI/ControlMapper/CanvasScalerFitter.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CanvasScalerFitter : MonoBehaviour {} }\n',
    'UI/ControlMapper/ScrollbarVisibilityHelper.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ScrollbarVisibilityHelper : MonoBehaviour {} }\n',
    'UI/ControlMapper/UIImageHelper.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class UIImageHelper : MonoBehaviour {} }\n',
    'UI/ControlMapper/ScrollRectSelectableChild.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ScrollRectSelectableChild : MonoBehaviour {} }\n',
    'UI/ControlMapper/Window.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class Window : MonoBehaviour {} }\n',
    'UI/ControlMapper/UIControlSet.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class UIControlSet : MonoBehaviour {} }\n',
    'UI/ControlMapper/InputBehaviorWindow.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class InputBehaviorWindow : Window {} }\n',
    'UI/ControlMapper/UISliderControl.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class UISliderControl : MonoBehaviour {} }\n',
    'UI/ControlMapper/CustomSlider.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CustomSlider : UnityEngine.UI.Slider {} }\n',
    'UI/ControlMapper/InputFieldInfo.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class InputFieldInfo : UIElementInfo {} }\n',
    'UI/ControlMapper/CalibrationWindow.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CalibrationWindow : Window {} }\n',
    'UI/ControlMapper/CustomToggle.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class CustomToggle : UnityEngine.UI.Toggle {} }\n',
    'UI/ControlMapper/ToggleInfo.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class ToggleInfo : InputFieldInfo {} }\n',
    'UI/ControlMapper/UIElementInfo.cs': 'using UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class UIElementInfo : MonoBehaviour {} }\n',
}

GAMEPAD_UTIL_STUB = '''using UnityEngine;

public class GamepadUtil
{
\tpublic static bool IsControllerConnected()
\t{
\t\treturn false;
\t}
}
'''

INPUT_RE = re.compile(
    r'(?<![A-Za-z0-9_.])(?:UnityEngine\.)?Input\.'
    r'(GetMouseButtonDown|GetMouseButtonUp|GetMouseButton|GetButtonDown|GetButtonUp|GetButton|'
    r'GetAxisRaw|GetAxis|GetKeyDown|GetKeyUp|GetKey|anyKeyDown)\b')


def log(*a):
    print('[prep]', *a, flush=True)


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
log('embedded packages:', ', '.join(f'{n}@{pkg_meta[n]["version"]}' for n in sorted(pkg_meta)))

# ------------------------------------------------------- real script types
real_strong = {}
real_weak = {}
real_type_unique = {}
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
log('real script types: strong=%d weak=%d' % (len(real_strong), len(real_weak)))

# ------------------------------------------------ stub guid -> real guid
guid_map = {}
stub_dirs = []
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

# ---------------------------------------- official TMP Essential Resources
TMP_PKG = os.path.join(PKG, 'com.unity.textmeshpro')
TMP_ESSENTIAL_DIR = os.path.join(ASSETS, 'TextMesh Pro')
TMP_UP = os.path.join(TMP_PKG, 'Package Resources', 'TMP Essential Resources.unitypackage')
official_shaders = {}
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
log('official TMP shaders:', len(official_shaders))

# drop broken/duplicate exported TMP Settings so official package copy is the only one
for fname in ('TMP Settings.asset', 'TMP Settings_0.asset'):
    fp = os.path.join(ASSETS, 'Resources', fname)
    rm_path(fp)
    rm_path(fp + '.meta')

# map every exported TMP font asset GUID (broken atlases / 0 chars) to official LiberationSans SDF
OFFICIAL_TMP_FONT = '8f586378b4e144a9851e7b34d9b748ee'
font_dir = os.path.join(ASSETS, 'Resources', 'fonts & materials')
font_map_count = 0
removed_fonts = 0
for p in list(iter_files(font_dir, {'.asset'})):
    old = read_guid(p + '.meta')
    if old and old != OFFICIAL_TMP_FONT:
        guid_map[old] = OFFICIAL_TMP_FONT
        font_map_count += 1
    rm_path(p)
    rm_path(p + '.meta')
    removed_fonts += 1
log('font asset GUIDs remapped to official LiberationSans SDF: %d (removed broken exported font assets: %d)' % (font_map_count, removed_fonts))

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
TMP_ESSENTIAL_PREFIX = os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep
for p in iter_files(ASSETS, {'.shader'}):
    ap = os.path.abspath(p)
    if ap.startswith(os.path.abspath(TMP_DIR) + os.sep) or ap.startswith(TMP_ESSENTIAL_PREFIX):
        continue
    f = os.path.basename(p)
    if f in CUSTOM_SHADERS:
        continue
    mp = p + '.meta'
    old = read_guid(mp)
    if not old:
        continue
    name = shader_name_of(p)
    if name and name in official_shaders:
        guid_map[old] = official_shaders[name]
        shader_mapped_delete.append((p, name))
    elif name and name in real_shaders:
        guid_map[old] = real_shaders[name]
        shader_mapped_delete.append((p, name))
    else:
        shader_fallback.append((p, name or f))
log('exported shaders remapped=%d fallback=%d' % (len(shader_mapped_delete), len(shader_fallback)))

# --------------------------------- Rewired integration -> preserved stubs
rw_dir = os.path.join(SCRIPTS, 'Assembly-CSharp', 'Rewired')
saved_metas = {}
saved_dir_metas = {}
if os.path.isdir(rw_dir):
    for root, dirs, files in os.walk(rw_dir):
        for f in files:
            if not f.endswith('.cs.meta'):
                continue
            p = os.path.join(root, f)
            rel = os.path.relpath(p, rw_dir).replace(os.sep, '/')
            saved_metas[rel] = read_text(p)
    for rel in ('UI', 'UI/ControlMapper'):
        meta = os.path.join(rw_dir, rel) + '.meta'
        if os.path.isfile(meta):
            saved_dir_metas[rel] = read_text(meta)
    parent_meta = rw_dir + '.meta'
    if os.path.isfile(parent_meta):
        saved_dir_metas['<root>'] = read_text(parent_meta)
    rm_path(rw_dir)
    log('removed decompiled Rewired integration folder')
else:
    log('WARNING Rewired folder missing')
for rel, src in REWIRED_STUBS.items():
    dst = os.path.join(rw_dir, rel)
    write_text(dst, src)
    meta_rel = rel + '.meta'
    if meta_rel in saved_metas:
        write_text(dst + '.meta', saved_metas[meta_rel])
    else:
        log('WARNING missing original Rewired meta', meta_rel)
for rel, txt in saved_dir_metas.items():
    if rel == '':
        continue
    if rel == '<root>':
        write_text(rw_dir + '.meta', txt)
    else:
        write_text(os.path.join(rw_dir, rel) + '.meta', txt)
log('rewired stubs written:', len(REWIRED_STUBS))

# ------------------------------------------- GamepadUtil (no InputSystem)
gp = os.path.join(SCRIPTS, 'Assembly-CSharp', 'GamepadUtil.cs')
write_text(gp, GAMEPAD_UTIL_STUB)
log('GamepadUtil replaced with false stub')

# ------------------------------------------ startup speed + locale/Bolt/filebrowser crash guards
asm_cs = os.path.join(SCRIPTS, 'Assembly-CSharp')

def patch_script_exact(path, pairs, tag):
    src = read_text(path)
    if not src:
        log('WARNING %s missing for patch' % tag)
        return
    orig = src
    for old, new in pairs:
        if old not in src:
            log('WARNING %s pattern missing (%r)' % (tag, old[:70]))
            continue
        src = src.replace(old, new, 1)
    if src != orig:
        write_text(path, src)
        log('patched ' + tag)

# Faster splash -> warning -> save file flow on mobile.
patch_script_exact(
    os.path.join(asm_cs, 'StartScreen.cs'),
    [('yield return new WaitForSeconds(4.5f);', 'yield return new WaitForSeconds(0.15f);')],
    'StartScreen (short splash wait)')
# SaveFileSelection keeps its original 1.5s native "LOADING" animation;
# the staged loader carries that screen across the MainMenu load.
log('SaveFileScreen left as original (normal save load)')

warn_path = os.path.join(asm_cs, 'WarningScreenScript.cs')
if os.path.isfile(warn_path):
    write_text(warn_path, '''using UnityEngine;

public class WarningScreenScript : MonoBehaviour
{
    private bool advance;

    private void Update()
    {
        if (Input.anyKeyDown)
        {
            advance = true;
        }
        if (advance && !CrackHouseSceneLoader.IsBusy)
        {
            CrackHouseMobilePatch.RequestScene("SaveFileSelection");
        }
    }
}
''')
    log('patched WarningScreenScript (tap retries until loader free)')
else:
    log('WARNING WarningScreenScript.cs missing')

# Bolt: missing variables (e.g. 'Bald' on fresh saves) used to throw and abort
# the whole flow graph. Return safe defaults instead.
bolt_path = os.path.join(SCRIPTS, 'Bolt.Core.Runtime', 'Bolt', 'VariableDeclarations.cs')
bolt = read_text(bolt_path)
if bolt:
    b_start = bolt.find('public void Set(')
    b_end = bolt.find('\t\tpublic IEnumerator<VariableDeclaration> GetEnumerator()')
    if b_start >= 0 and b_end > b_start:
        bolt_new = '''private static object DefaultValue(Type type)
{
    if (type == null || type == typeof(void))
    {
        return null;
    }
    return type.IsValueType ? Activator.CreateInstance(type) : null;
}

public void Set([InspectorVariableName(ActionDirection.Set)] string variable, object value)
{
    if (string.IsNullOrEmpty(variable))
    {
        return;
    }
    if (collection == null)
    {
        collection = new VariableDeclarationCollection();
    }
    if (collection.TryGetValue(variable, out var value2) && value2 != null)
    {
        value2.value = value;
    }
    else
    {
        collection.Add(new VariableDeclaration(variable, value));
    }
}

public object Get([InspectorVariableName(ActionDirection.Get)] string variable)
{
    if (string.IsNullOrEmpty(variable) || collection == null)
    {
        return null;
    }
    if (collection.TryGetValue(variable, out var value) && value != null)
    {
        return value.value;
    }
    return null;
}

public T Get<T>([InspectorVariableName(ActionDirection.Get)] string variable)
{
    object value = Get(variable, typeof(T));
    if (value == null)
    {
        return default(T);
    }
    try
    {
        return (T)value;
    }
    catch (Exception)
    {
        return default(T);
    }
}

public object Get([InspectorVariableName(ActionDirection.Get)] string variable, Type expectedType)
{
    object raw = Get(variable);
    if (expectedType == null)
    {
        return raw;
    }
    if (raw == null)
    {
        return DefaultValue(expectedType);
    }
    if (expectedType.IsInstanceOfType(raw))
    {
        return raw;
    }
    try
    {
        return ConversionUtility.Convert(raw, expectedType);
    }
    catch (Exception)
    {
        return DefaultValue(expectedType);
    }
}

public void Clear()
{
    if (collection != null)
    {
        collection.Clear();
    }
}

public bool IsDefined([InspectorVariableName(ActionDirection.Any)] string variable)
{
    return !string.IsNullOrEmpty(variable) && collection != null && collection.Contains(variable);
}

public VariableDeclaration GetDeclaration(string variable)
{
    if (!string.IsNullOrEmpty(variable) && collection != null && collection.TryGetValue(variable, out var value))
    {
        return value;
    }
    return null;
}

'''
        bolt = bolt[:b_start] + bolt_new + bolt[b_end:]
        write_text(bolt_path, bolt)
        log('patched Bolt VariableDeclarations (safe missing variables)')
    else:
        log('WARNING Bolt VariableDeclarations pattern missing')
else:
    log('WARNING Bolt VariableDeclarations.cs missing')

# Bolt Flow.GetValue(input, type): a missing Saved/Flow variable yields null
# and ConversionUtility.Convert throws InvalidConversionException, aborting the
# whole graph (MainMenu customization graph with fresh saves missing 'Bald').
# Return the type default for null values instead.
flow_path = os.path.join(SCRIPTS, 'Bolt.Flow.Runtime', 'Bolt', 'Flow.cs')
flow = read_text(flow_path)
if flow:
    flow_old = '''\t\tpublic object GetValue(ValueInput input, Type type)
\t\t{
\t\t\treturn ConversionUtility.Convert(GetValue(input), type);
\t\t}'''
    flow_new = '''\t\tpublic object GetValue(ValueInput input, Type type)
\t\t{
\t\t\tobject raw = GetValue(input);
\t\t\tif (raw == null)
\t\t\t{
\t\t\t\tif (type == null || type == typeof(void))
\t\t\t\t{
\t\t\t\t\treturn null;
\t\t\t\t}
\t\t\t\treturn type.IsValueType ? Activator.CreateInstance(type) : null;
\t\t\t}
\t\t\treturn ConversionUtility.Convert(raw, type);
\t\t}'''
    if flow_old in flow:
        write_text(flow_path, flow.replace(flow_old, flow_new, 1))
        log('patched Bolt Flow.GetValue (null-safe defaults)')
    else:
        log('WARNING Bolt Flow.GetValue pattern missing')
else:
    log('WARNING Bolt Flow.cs missing')

# Audio: 430/446 clips were DecompressOnLoad (full PCM decoded into RAM at
# scene load). CompressedInMemory keeps Vorbis compressed in RAM and decodes
# on play: same audio quality, much less RAM and faster School/MainMenu load.
audio_re = re.compile(r'(?m)^(  defaultSettings:\r?\n    loadType: )0(\r?)$')
audio_files = 0
audio_zero = 0
audio_patched = 0
for ap in iter_files(ASSETS, {'.meta'}):
    at = read_text(ap)
    if 'AudioImporter:' not in at:
        continue
    audio_files += 1
    m = audio_re.search(at)
    if not m:
        continue
    audio_zero += 1
    nat, n = re.subn(r'(?m)^(  defaultSettings:\r?\n    loadType: )0(\r?)$', r'\g<1>1\g<2>', at, count=1)
    if n:
        write_text(ap, nat)
        audio_patched += 1
log('AudioImporter loadType -> CompressedInMemory: patched=%d of %d (was 0) audio metas=%d' % (audio_patched, audio_zero, audio_files))
if audio_patched == 0:
    log('WARNING AudioImporter loadType patch matched nothing')

# Unity Localization: missing settings/database/entries used to NRE in
# HandleLocaleChange/RefreshString and spam the main menu every frame.
loc_path = os.path.join(SCRIPTS, 'Unity.Localization', 'UnityEngine', 'Localization', 'LocalizedString.cs')
loc = read_text(loc_path)
if loc:
    l_tags = ('public event ChangeHandler StringChanged', '\t\tpublic AsyncOperationHandle<string> GetLocalizedString()')
    if all(t in loc for t in l_tags):
        a = loc.index(l_tags[0])
        b = loc.index(l_tags[1])
        loc_new_events = '''public event ChangeHandler StringChanged
{
    add
    {
        if (value == null)
        {
            throw new ArgumentNullException();
        }
        bool num = m_ChangeHandler == null;
        m_ChangeHandler = (ChangeHandler)Delegate.Combine(m_ChangeHandler, value);
        if (num)
        {
            try
            {
                if (LocalizationSettings.HasSettings)
                {
                    LocalizationSettings.SelectedLocaleChanged += HandleLocaleChange;
                    ForceUpdate();
                }
            }
            catch (Exception)
            {
            }
        }
        else if (CurrentLoadingOperation.HasValue && CurrentLoadingOperation.Value.IsDone)
        {
            try
            {
                value(m_CurrentStringChangedValue);
            }
            catch (Exception)
            {
            }
        }
    }
    remove
    {
        if (value == null)
        {
            throw new ArgumentNullException();
        }
        m_ChangeHandler = (ChangeHandler)Delegate.Remove(m_ChangeHandler, value);
        if (m_ChangeHandler == null)
        {
            try
            {
                if (LocalizationSettings.HasSettings)
                {
                    LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChange;
                }
            }
            catch (Exception)
            {
            }
            ClearLoadingOperation();
        }
    }
}

public bool RefreshString()
{
    if (m_ChangeHandler == null)
    {
        return false;
    }
    if (!m_CurrentLoadingOperation.HasValue || !m_CurrentLoadingOperation.Value.IsDone)
    {
        return false;
    }
    try
    {
        if (!LocalizationSettings.HasSettings || LocalizationSettings.StringDatabase == null)
        {
            return false;
        }
        string currentStringChangedValue;
        if (m_CurrentLoadingOperation.Value.Result.Entry != null)
        {
            currentStringChangedValue = LocalizationSettings.StringDatabase.GetLocalizedStringProcessTableEntry(m_CurrentLoadingOperation.Value, base.TableEntryReference, LocalizationSettings.SelectedLocale, Arguments).Result;
        }
        else
        {
            StringTable table = m_CurrentLoadingOperation.Value.Result.Table;
            currentStringChangedValue = LocalizationSettings.StringDatabase.ProcessUntranslatedText(base.TableEntryReference.ResolveKeyName(table != null ? table.SharedData : null));
        }
        m_CurrentStringChangedValue = currentStringChangedValue;
        m_ChangeHandler(m_CurrentStringChangedValue);
        return true;
    }
    catch (Exception)
    {
        return false;
    }
}

'''
        loc = loc[:a] + loc_new_events + loc[b:]
    else:
        log('WARNING LocalizedString events/RefreshString markers missing')
    l2_start = loc.find('private void HandleLocaleChange(Locale _)')
    l2_end = loc.find('\t\tprivate void ClearLoadingOperation()')
    if l2_start >= 0 and l2_end > l2_start:
        loc_new_handlers = '''private void HandleLocaleChange(Locale _)
{
    m_CurrentStringChangedValue = null;
    ClearLoadingOperation();
    if (base.IsEmpty)
    {
        return;
    }
    try
    {
        if (!LocalizationSettings.HasSettings || LocalizationSettings.StringDatabase == null)
        {
            return;
        }
        AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult> handle = LocalizationSettings.StringDatabase.GetTableEntryAsync(base.TableReference, base.TableEntryReference);
        CurrentLoadingOperation = handle;
        if (handle.IsDone)
        {
            AutomaticLoadingCompleted(handle);
            return;
        }
        handle.Completed += AutomaticLoadingCompleted;
    }
    catch (Exception)
    {
        CurrentLoadingOperation = null;
    }
}

private void AutomaticLoadingCompleted(AsyncOperationHandle<LocalizedDatabase<StringTable, StringTableEntry>.TableEntryResult> loadOperation)
{
    try
    {
        if (loadOperation.Status != AsyncOperationStatus.Succeeded)
        {
            CurrentLoadingOperation = null;
        }
        else
        {
            RefreshString();
        }
    }
    catch (Exception)
    {
        CurrentLoadingOperation = null;
    }
}

'''
        loc = loc[:l2_start] + loc_new_handlers + loc[l2_end:]
    else:
        log('WARNING LocalizedString HandleLocaleChange markers missing')
    write_text(loc_path, loc)
    log('patched LocalizedString (safe null/settings/database guards)')
else:
    log('WARNING LocalizedString.cs missing')

# SimpleFileBrowser: fallback UISkin created at runtime has null m_filetypeIcons.
skin_path = os.path.join(SCRIPTS, 'SimpleFileBrowser.Runtime', 'SimpleFileBrowser', 'UISkin.cs')
skin = read_text(skin_path)
if skin:
    s_start = skin.index('\t\tprivate void InitializeFiletypeIcons()') if '\t\tprivate void InitializeFiletypeIcons()' in skin else -1
    s_end = skin.find('\t}\n}', s_start) if s_start >= 0 else -1
    if s_start >= 0 and s_end > s_start:
        skin_new = '''private void InitializeFiletypeIcons()
{
    initializedFiletypeIcons = true;
    if (filetypeToIcon == null)
    {
        filetypeToIcon = new Dictionary<string, Sprite>(128);
    }
    else
    {
        filetypeToIcon.Clear();
    }
    m_allIconExtensionsHaveSingleSuffix = true;
    if (m_filetypeIcons == null)
    {
        m_filetypeIcons = new FiletypeIcon[0];
    }
    for (int i = 0; i < m_filetypeIcons.Length; i++)
    {
        string ext = m_filetypeIcons[i].extension;
        if (string.IsNullOrEmpty(ext))
        {
            continue;
        }
        ext = ext.ToLowerInvariant();
        if (ext[0] != '.')
        {
            ext = "." + ext;
        }
        m_filetypeIcons[i].extension = ext;
        filetypeToIcon[ext] = m_filetypeIcons[i].icon;
        m_allIconExtensionsHaveSingleSuffix &= ext.LastIndexOf('.') == 0;
    }
}
'''
        skin = skin[:s_start] + skin_new + skin[s_end:]
    else:
        log('WARNING UISkin InitializeFiletypeIcons markers missing')
    old_loop = 'if (fileInfo.Extension.EndsWith(m_filetypeIcons[i].extension, StringComparison.Ordinal))'
    new_loop = 'if (!string.IsNullOrEmpty(m_filetypeIcons[i].extension) && !string.IsNullOrEmpty(fileInfo.Extension) && fileInfo.Extension.EndsWith(m_filetypeIcons[i].extension, StringComparison.Ordinal))'
    if old_loop in skin:
        skin = skin.replace(old_loop, new_loop, 1)
    else:
        log('WARNING UISkin GetIconForFileEntry loop not found')
    write_text(skin_path, skin)
    log('patched UISkin (null filetype icons + empty extensions)')
else:
    log('WARNING UISkin.cs missing')

# ------------------------------------------ legacy Input -> bridge rewrite
input_rewrites = 0
input_files = 0
asm_cs = os.path.join(SCRIPTS, 'Assembly-CSharp')
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    ns, cnt = INPUT_RE.subn(r'CrackHouseMobileInput.\1', s)
    if cnt:
        write_text(p, ns)
        input_rewrites += cnt
        input_files += 1
log('legacy Input rewrites: %d in %d files' % (input_rewrites, input_files))

# ------------------------------------------ center raycast cache
# All gameplay center-screen raycasts go through one cached ray + raycast
# per frame (CrackHouseFastFind.CenterRaycast) instead of Camera.main +
# ScreenPointToRay + Physics.Raycast repeated across ~30 scripts.
center_direct = 'Physics.Raycast(Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f)), out '
center_direct_new = 'CrackHouseFastFind.CenterRaycast(out '
center_decl = '\t\tRay ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));\n'
center_ray_old = 'Physics.Raycast(ray, out '
center_ray_new = 'CrackHouseFastFind.CenterRaycast(out '
center_direct_hits = 0
center_decl_hits = 0
center_ray_hits = 0
center_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s:
        continue
    orig = s
    c1 = s.count(center_direct)
    if c1:
        s = s.replace(center_direct, center_direct_new)
    if center_decl in s:
        center_decl_hits += s.count(center_decl)
        s = s.replace(center_decl, '')
        c3 = s.count(center_ray_old)
        if c3:
            s = s.replace(center_ray_old, center_ray_new)
            center_ray_hits += c3
    center_direct_hits += c1
    if s != orig:
        write_text(p, s)
        center_files += 1
log('center raycast cache: direct=%d rayVar=%d decl=%d in %d files' % (center_direct_hits, center_ray_hits, center_decl_hits, center_files))
if center_direct_hits + center_ray_hits < 50 or center_decl_hits != 8:
    log('WARNING center raycast pattern counts off (direct=%d rayVar=%d decl=%d)' % (center_direct_hits, center_ray_hits, center_decl_hits))

# SettingsManager: no PC resolution switching on Android + cap render distance,
# and force 70 FPS (VSync off) regardless of the saved options.
sm_path = os.path.join(asm_cs, 'SettingsManager.cs')
sm = read_text(sm_path)
if sm:
    sm2 = sm.replace('RenderDistance = PlayerPrefs.GetFloat("RenderDistance");',
                     'RenderDistance = Mathf.Clamp(PlayerPrefs.GetFloat("RenderDistance"), 30f, 500f);')
    sm2 = sm2.replace('Application.targetFrameRate = 10000;', 'Application.targetFrameRate = 70;')
    old_vsync = "\t\tif (vsync)\n\t\t{\n\t\t\tApplication.targetFrameRate = -1;\n\t\t\tQualitySettings.vSyncCount = 1;\n\t\t}\n\t\telse if (!vsync)\n\t\t{\n\t\t\tApplication.targetFrameRate = 70;\n\t\t\tQualitySettings.vSyncCount = 0;\n\t\t}"
    new_vsync = "\t\t// Android port: forced 70 FPS, ignore the PC VSync toggle.\n\t\tApplication.targetFrameRate = 70;\n\t\tQualitySettings.vSyncCount = 0;"
    if old_vsync in sm2:
        sm2 = sm2.replace(old_vsync, new_vsync)
    else:
        log('WARNING SettingsManager vsync block matched nothing')
    old_res = """\tpublic void UpdateResolution()
\t{
\t\tif (fullscreen)
\t\t{
\t\t\tScreen.SetResolution(resolution.width, resolution.height, FullScreenMode.FullScreenWindow);
\t\t}
\t\telse if (!fullscreen)
\t\t{
\t\t\tScreen.SetResolution(resolution.width, resolution.height, FullScreenMode.Windowed);
\t\t}
\t}"""
    if old_res in sm2:
        sm2 = sm2.replace(old_res, "\tpublic void UpdateResolution()\n\t{\n\t\t// Android port: stay at native resolution.\n\t}")
    if sm2 != sm:
        write_text(sm_path, sm2)
        log('patched SettingsManager (no resolution switch, render distance <= 500, forced 70 fps)')
    else:
        log('WARNING SettingsManager mobile patch matched nothing')

# Keep Android fullscreen: the MCEEMenu easter-egg scripts switch the PC
# window to 854x480 (Windowed / FullScreenWindow). On phones that leaves the
# game in a small non-fullscreen window, so strip those SetResolution calls.
for fn, old in (
    ('MCEE.cs', 'Screen.SetResolution(854, 480, FullScreenMode.Windowed);'),
    ('MCEESingleplayerScreen.cs', 'Screen.SetResolution(854, 480, FullScreenMode.FullScreenWindow);'),
):
    fp = os.path.join(asm_cs, fn)
    fs = read_text(fp)
    if fs and old in fs:
        write_text(fp, fs.replace(old, '// Android port: keep native fullscreen.'))
        log('patched %s (no 854x480 window shrink)' % fn)
    else:
        log('WARNING %s SetResolution pattern missing' % fn)
left_setres = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if s and 'Screen.SetResolution(' in s:
        left_setres += s.count('Screen.SetResolution(')
        log('WARNING remaining Screen.SetResolution in %s' % os.path.basename(p))
log('Screen.SetResolution calls left in Assembly-CSharp: %d' % left_setres)

# FPSupdate sets targetFrameRate from PlayerPrefs every frame -> force 70.
fps_path = os.path.join(asm_cs, 'FPSupdate.cs')
fps = read_text(fps_path)
if fps and 'Application.targetFrameRate = PlayerPrefs.GetInt("MaxFps");' in fps:
    # Per-frame native frame-rate writes are pointless now: Poll/ApplyFrameRate
    # already enforce 70 fps + vsync 0.
    fps2 = fps.replace('Application.targetFrameRate = PlayerPrefs.GetInt("MaxFps");\n', '')
    write_text(fps_path, fps2)
    log('patched FPSupdate (per-frame frame-rate writes removed)')
else:
    log('WARNING FPSupdate patch matched nothing')

# DebugScript optional frame limiter -> never below 70.
dbg_path = os.path.join(asm_cs, 'DebugScript.cs')
dbg = read_text(dbg_path)
if dbg and 'Application.targetFrameRate = framerate;' in dbg:
    write_text(dbg_path, dbg.replace('Application.targetFrameRate = framerate;', 'Application.targetFrameRate = 70;'))
    log('patched DebugScript (forced 70 fps)')

# LoadingScreen: null-safe Update, route loads through the staged loader.
ls_path = os.path.join(asm_cs, 'LoadingScreen.cs')
ls = read_text(ls_path)
if ls:
    old_load = 'operation = SceneManager.LoadSceneAsync(sceneIndex);'
    ls2 = ls.replace(old_load, 'operation = null;\n\t\tCrackHouseMobilePatch.RequestScene(sceneIndex);')
    old_upd = '''\tpublic void Update()
\t{
\t\tif (!operation.isDone)
\t\t{
\t\t\tfloat value = Mathf.Clamp01(operation.progress / 0.9f);
\t\t\tvalueSlide.value = value;
\t\t}
\t}'''
    new_upd = '''\tpublic void Update()
\t{
\t\tif (operation != null && !operation.isDone)
\t\t{
\t\t\tfloat value = Mathf.Clamp01(operation.progress / 0.9f);
\t\t\tvalueSlide.value = value;
\t\t}
\t\telse if (CrackHouseSceneLoader.IsBusy && valueSlide != null)
\t\t{
\t\t\tvalueSlide.value = CrackHouseSceneLoader.Progress;
\t\t}
\t}'''
    upd_cnt = ls2.count(old_upd)
    ls2 = ls2.replace(old_upd, new_upd)
    if ls2 != ls and upd_cnt == 1:
        write_text(ls_path, ls2)
        log('patched LoadingScreen (staged request + native slider progress)')
    else:
        log('WARNING LoadingScreen patch mismatch (upd=%d)' % upd_cnt)

# Every scene switch goes through the staged loader: destroy old scene roots
# + UnloadUnusedAssets BEFORE the next heavy (uncompressed) scene loads.
scene_load_rewrites = 0
scene_load_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s or 'SceneManager.LoadScene' not in s:
        continue
    cnt = s.count('SceneManager.LoadScene')
    ns = s.replace('UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(', 'CrackHouseMobilePatch.RequestScene(')
    ns = ns.replace('UnityEngine.SceneManagement.SceneManager.LoadScene(', 'CrackHouseMobilePatch.RequestScene(')
    ns = ns.replace('SceneManager.LoadSceneAsync(', 'CrackHouseMobilePatch.RequestScene(')
    ns = ns.replace('SceneManager.LoadScene(', 'CrackHouseMobilePatch.RequestScene(')
    if ns != s:
        write_text(p, ns)
        scene_load_rewrites += cnt
        scene_load_files += 1
log('scene load rewrites: %d in %d files' % (scene_load_rewrites, scene_load_files))
if scene_load_rewrites < 30:
    log('WARNING scene load rewrite count lower than expected (35)')

# MainMenuScript: never lock Hard Mode / Double Trouble behind storyModeWon and
# always show Ishaan mode (mobile menu bug: Start() relocked both every load).
mms_path = os.path.join(asm_cs, 'MainMenuScript.cs')
mms = read_text(mms_path)
if mms:
    lock_re = re.compile(
        r'\t\tif \(!Object\.FindObjectOfType<PlayerStats>\(\)\.data\.storyModeWon\)\n'
        r'\t\t\{\n.*?\n\t\t\}\n', re.S)
    mms2, lock_cnt = lock_re.subn('', mms, count=1)
    ish_old = ('\t\tif (Object.FindObjectOfType<PlayerStats>().data.ishaanModeUnlocked)\n'
               '\t\t{\n\t\t\tishaanMode.SetActive(value: true);\n\t\t}\n')
    ish_new = '\t\tishaanMode.SetActive(value: true);\n'
    ish_cnt = mms2.count(ish_old)
    mms2 = mms2.replace(ish_old, ish_new)
    # Update() wrote PlayerPrefs.SetFloat("FOV", FOVSlider.value) every frame.
    # Only write when the slider value actually changes.
    fov_old = '\t\tPlayerPrefs.SetFloat("FOV", FOVSlider.value);'
    fov_new = ('\t\tif (FOVSlider != null && !Mathf.Approximately(lastSavedFov, FOVSlider.value))\n'
               '\t\t{\n'
               '\t\t\tlastSavedFov = FOVSlider.value;\n'
               '\t\t\tPlayerPrefs.SetFloat("FOV", lastSavedFov);\n'
               '\t\t}')
    fov_cnt = mms2.count(fov_old)
    if fov_cnt == 1:
        mms2 = mms2.replace(fov_old, fov_new, 1)
        fov_field = '\tpublic Slider FOVSlider;\n'
        if fov_field in mms2 and 'lastSavedFov' not in mms2.split('private void Update()')[0]:
            mms2 = mms2.replace(fov_field, fov_field + '\n\tprivate float lastSavedFov = -1f;\n', 1)
    if mms2 != mms:
        write_text(mms_path, mms2)
    log('patched MainMenuScript menu locks: removed=%d ishaanAlways=%d fovGuard=%d' % (lock_cnt, ish_cnt, fov_cnt))
    if lock_cnt != 1 or ish_cnt != 1 or fov_cnt != 1:
        log('WARNING MainMenuScript pattern mismatch: lock=%d ishaan=%d fov=%d' % (lock_cnt, ish_cnt, fov_cnt))
else:
    log('WARNING MainMenuScript.cs missing')

# ------------------------------------------ hot per-frame FindObjectOfType patches
gcs_path = os.path.join(asm_cs, 'GameControllerScript.cs')
gcs = read_text(gcs_path)
if gcs:
    neil_old = 'UnityEngine.Object.FindObjectOfType<NeilScript>()'
    neil_cnt = gcs.count(neil_old)
    g2 = gcs.replace(neil_old, 'CrackHouseFastFind.Neil()')
    dlg_old = '!UnityEngine.Object.FindObjectOfType<DialogueManager>().InDialogue'
    dlg_new = '!CrackHouseFastFind.InDialogue()'
    dlg_cnt = g2.count(dlg_old)
    g2 = g2.replace(dlg_old, dlg_new)
    if g2 != gcs:
        write_text(gcs_path, g2)
        log('patched GameControllerScript cached finds: neil=%d dialogue=%d' % (neil_cnt, dlg_cnt))
    if neil_cnt == 0 or dlg_cnt == 0:
        log('WARNING GameControllerScript hot find pattern missing: neil=%d dialogue=%d' % (neil_cnt, dlg_cnt))

ps_path = os.path.join(asm_cs, 'PlayerScript.cs')
ps = read_text(ps_path)
if ps:
    oa_old = '!Object.FindObjectOfType<ObjectasksScreen>().inmenu'
    oa_new = '!CrackHouseFastFind.InObjectasksMenu()'
    oa_cnt = ps.count(oa_old)
    if oa_cnt:
        write_text(ps_path, ps.replace(oa_old, oa_new))
    log('patched PlayerScript ObjectasksScreen cached finds:', oa_cnt)
    if oa_cnt == 0:
        log('WARNING PlayerScript ObjectasksScreen pattern missing')

# ------------------------------------------ mobile native library stubs
# The Android APK has no native FluidSynth / Discord RPC libraries. Calling any
# of their P/Invoke methods threw DllNotFoundException from Update() every
# frame in School, and the old crash guard rewrote PlayerPrefs + the log file
# on every exception (20 FPS + crash). Replace the native imports with managed
# no-ops so the public API and scene serialization stay intact.
native_decl_re = re.compile(
    r'\[DllImport\([^\]]*\)\]\s*\r?\n\s*public static extern\s+'
    r'([A-Za-z0-9_.<>]+)\s+([A-Za-z0-9_]+)\s*\(([^;]*?)\);')


def native_stub(m):
    ret, name, params = m.group(1), m.group(2), m.group(3)
    params = re.sub(r'\s+', ' ', params.strip())
    body = '{}' if ret == 'void' else '{ return default(%s); }' % ret
    return 'public static %s %s(%s) %s' % (ret, name, params, body)


fluid_api_path = os.path.join(SCRIPTS, 'ThunkMonkey.FluidMidi.Runtime', 'FluidSynth', 'Api.cs')
fluid_src = read_text(fluid_api_path)
if fluid_src:
    fluid_dst, fluid_n = native_decl_re.subn(native_stub, fluid_src)
    if fluid_n:
        write_text(fluid_api_path, fluid_dst)
    left = fluid_dst.count('DllImport')
    log('patched FluidSynth Api native stubs: %d (DllImport left=%d)' % (fluid_n, left))
    if fluid_n == 0 or left != 0:
        log('WARNING FluidSynth Api stub patch incomplete')
else:
    log('WARNING FluidSynth Api.cs missing')

drpc_path = os.path.join(asm_cs, 'DiscordPresence', 'DiscordRpc.cs')
drpc_src = read_text(drpc_path)
if drpc_src:
    def drpc_any(m):
        line = m.group(0)
        priv = 'private static extern' in line
        ret, name, params = m.group(1), m.group(2), m.group(3)
        params = re.sub(r'\s+', ' ', params.strip())
        body = '{}' if ret == 'void' else '{ return default(%s); }' % ret
        return '%s static %s %s(%s) %s' % ('private' if priv else 'public', ret, name, params, body)

    drpc_re = re.compile(
        r'\[DllImport\([^\]]*\)\]\s*\r?\n\s*(?:public|private) static extern\s+'
        r'([A-Za-z0-9_.<>]+)\s+([A-Za-z0-9_]+)\s*\(([^;]*?)\);')
    drpc_dst, drpc_n = drpc_re.subn(drpc_any, drpc_src)
    if drpc_n:
        write_text(drpc_path, drpc_dst)
    left = drpc_dst.count('DllImport')
    log('patched DiscordRpc native stubs: %d (DllImport left=%d)' % (drpc_n, left))
    if drpc_n == 0 or left != 0:
        log('WARNING DiscordRpc stub patch incomplete')
else:
    log('WARNING DiscordRpc.cs missing')

# Stop menu labels (Hard Mode, Double Trouble, Backrooms, Cow, version...) from
# jittering +-2 px every frame; the class stays so scene components still load.
shake_path = os.path.join(asm_cs, 'ShakingMenuText.cs')
if os.path.isfile(shake_path):
    write_text(shake_path,
               'using UnityEngine;\n\n'
               '// Android port: the PC +-2px random menu text jitter made buttons look\n'
               '// like they were sliding around; keep the component as a no-op.\n'
               'public class ShakingMenuText : MonoBehaviour\n{\n}\n')
    log('patched ShakingMenuText (jitter disabled)')
else:
    log('WARNING ShakingMenuText.cs missing')

# Main menu ScrollRect: clamped, no inertia/elastic bounce so tapping mode
# buttons never drags the list around; scrolling still works.
menu_scene_path = os.path.join(ASSETS, 'Scenes', 'MainMenu.unity')
menu_scene_src = read_text(menu_scene_path)
if menu_scene_src:
    parts = re.split(r'(?m)(?=^--- !u!)', menu_scene_src)
    scroll_patched = 0
    event_patched = 0
    for i, part in enumerate(parts):
        if 'm_MovementType:' in part and 'm_Inertia:' in part and '\nMonoBehaviour:' in part:
            np = re.sub(r'(?m)^  m_MovementType: \d+(\r?)$', r'  m_MovementType: 2\1', part)
            np = re.sub(r'(?m)^  m_Elasticity: [0-9.]+(\r?)$', r'  m_Elasticity: 0\1', np)
            np = re.sub(r'(?m)^  m_Inertia: \d+(\r?)$', r'  m_Inertia: 0\1', np)
            if np != part:
                parts[i] = np
                scroll_patched += 1
        elif 'm_DragThreshold:' in part:
            np = re.sub(r'(?m)^(  m_DragThreshold: )\d+(\r?)$', r'\g<1>40\g<2>', part)
            if np != part:
                parts[i] = np
                event_patched += 1
    if scroll_patched or event_patched:
        write_text(menu_scene_path, ''.join(parts))
    log('patched MainMenu ScrollRects clamped/no-inertia=%d EventSystem dragThreshold=%d' % (scroll_patched, event_patched))
    if scroll_patched == 0:
        log('WARNING MainMenu ScrollRect patch matched nothing')
else:
    log('WARNING MainMenu.unity missing')

# Cache per-frame FindObjectOfType calls across the whole game assembly using
# CrackHouseFastFind (throttled lookups + Unity fake-null re-resolution).
fast_find_re = re.compile(
    r'(?:UnityEngine\.)?Object\.FindObjectOfType<(PlayerStats|PlayerScript|GameControllerScript|PlayerMovementScript|InventoryScript|BattleControllerScript|CameraScript|UnlockedPlayerScript|ObjectasksScreen|NeilScript)>\(\)')
FAST_FIND_MAP = {
    'PlayerStats': 'CrackHouseFastFind.PlayerStats()',
    'PlayerScript': 'CrackHouseFastFind.Player()',
    'GameControllerScript': 'CrackHouseFastFind.CachedGameController()',
    'PlayerMovementScript': 'CrackHouseFastFind.PlayerMovement()',
    'InventoryScript': 'CrackHouseFastFind.Inventory()',
    'BattleControllerScript': 'CrackHouseFastFind.BattleController()',
    'CameraScript': 'CrackHouseFastFind.CameraScript()',
    'UnlockedPlayerScript': 'CrackHouseFastFind.UnlockedPlayer()',
    'ObjectasksScreen': 'CrackHouseFastFind.Objectasks()',
    'NeilScript': 'CrackHouseFastFind.Neil()',
}
ff_counts = {k: 0 for k in FAST_FIND_MAP}
ff_total = 0
ff_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s or 'FindObjectOfType<' not in s:
        continue
    cnt = [0]

    def _ff(m):
        t = m.group(1)
        ff_counts[t] += 1
        cnt[0] += 1
        return FAST_FIND_MAP[t]

    ns = fast_find_re.sub(_ff, s)
    if cnt[0]:
        write_text(p, ns)
        ff_total += cnt[0]
        ff_files += 1
log('global fast-find rewrites: %d in %d files %s' % (ff_total, ff_files, ff_counts))
if ff_total < 50:
    log('WARNING global fast-find rewrite count lower than expected')

# ------------------------------------------ GameControllerScript.Update perf
gcs = read_text(gcs_path)
if gcs:
    g2 = gcs

    def grepl(old, new, label):
        global g2
        c = g2.count(old)
        if c == 0:
            log('WARNING GameController perf %s: pattern missing' % label)
            return
        g2 = g2.replace(old, new, 1)
        log('GameController perf %s: %d' % (label, c))

    grepl('\tpublic static GameControllerScript current;\n',
          '\tpublic static GameControllerScript current;\n\n'
          '\tprivate int lastAmmoTextValue = int.MinValue;\n'
          '\tprivate SpriteRenderer[] afterDarkRenderers;\n'
          '\tprivate int afterDarkSceneHandle = -999999;\n'
          '\tprivate float nextAfterDarkScan;\n'
          '\tprivate Transform[] deathAnimTransforms;\n'
          '\tprivate int deathAnimSceneHandle = -999999;\n'
          '\tprivate float nextDeathAnimScan;\n',
          'fields')

    grepl('\tprivate void Update()\n\t{\n\t\tposition = playerTransform.position;\n',
          '\tprivate static bool IsDeathAnimExcluded(string n)\n'
          '\t{\n'
          '\t\treturn n.IndexOf("baldi", StringComparison.OrdinalIgnoreCase) >= 0\n'
          '\t\t\t|| n.IndexOf("neil", StringComparison.OrdinalIgnoreCase) >= 0\n'
          '\t\t\t|| n.IndexOf("area light", StringComparison.OrdinalIgnoreCase) >= 0\n'
          '\t\t\t|| n.IndexOf("main camera", StringComparison.OrdinalIgnoreCase) >= 0\n'
          '\t\t\t|| n.IndexOf("player", StringComparison.OrdinalIgnoreCase) >= 0;\n'
          '\t}\n\n'
          '\tprivate void Update()\n\t{\n\t\tposition = playerTransform.position;\n',
          'death filter helper')

    grepl('''\t\tif (PlayerPrefs.GetFloat("after_dark") == 1f)
\t\t{
\t\t\tSpriteRenderer[] array = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
\t\t\tforeach (SpriteRenderer obj in array)
\t\t\t{
\t\t\t\tobj.color = nightdark;
\t\t\t\tobj.material = light;
\t\t\t}
\t\t\tif (RenderSettings.skybox != nightSky)
\t\t\t{
\t\t\t\tRenderSettings.skybox = nightSky;
\t\t\t}
\t\t}''',
'''\t\tif (PlayerPrefs.GetFloat("after_dark") == 1f)
\t\t{
\t\t\tint adScene = SceneManager.GetActiveScene().handle;
\t\t\tfloat adNow = Time.unscaledTime;
\t\t\tif (afterDarkRenderers == null || afterDarkSceneHandle != adScene || adNow >= nextAfterDarkScan)
\t\t\t{
\t\t\t\tnextAfterDarkScan = adNow + 2f;
\t\t\t\tafterDarkSceneHandle = adScene;
\t\t\t\tafterDarkRenderers = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
\t\t\t}
\t\t\tSpriteRenderer[] cachedSprites = afterDarkRenderers;
\t\t\tif (cachedSprites != null)
\t\t\t{
\t\t\t\tfor (int i = 0; i < cachedSprites.Length; i++)
\t\t\t\t{
\t\t\t\t\tSpriteRenderer obj = cachedSprites[i];
\t\t\t\t\tif (obj == null) continue;
\t\t\t\t\tif (obj.color != nightdark) obj.color = nightdark;
\t\t\t\t\tif (obj.sharedMaterial != light) obj.sharedMaterial = light;
\t\t\t\t}
\t\t\t}
\t\t\tif (RenderSettings.skybox != nightSky)
\t\t\t{
\t\t\t\tRenderSettings.skybox = nightSky;
\t\t\t}
\t\t}''',
          'after_dark sprites cache')

    grepl('''\t\tif (player.gameOver && neilMode && !ishaanMode)
\t\t{
\t\t\tdeathanimtime += Time.deltaTime;
\t\t\tif (deathanimtime > 0f)
\t\t\t{
\t\t\t\tGameObject[] array2 = UnityEngine.Object.FindObjectsOfType<GameObject>();
\t\t\t\tforeach (GameObject gameObject in array2)
\t\t\t\t{
\t\t\t\t\tif (!gameObject.name.ToLower().Contains("baldi") && !gameObject.name.ToLower().Contains("neil") && !gameObject.name.ToLower().Contains("neilsprite") && !gameObject.name.ToLower().Contains("area light") && !gameObject.name.ToLower().Contains("main camera") && !gameObject.gameObject.name.ToLower().Contains("player"))
\t\t\t\t\t{
\t\t\t\t\t\tgameObject.transform.position = gameObject.transform.position + new Vector3(UnityEngine.Random.Range(0f - deathanimtime, deathanimtime), UnityEngine.Random.Range(0f - deathanimtime, deathanimtime), UnityEngine.Random.Range(0f - deathanimtime, deathanimtime));
\t\t\t\t\t}
\t\t\t\t}
\t\t\t}
\t\t}''',
'''\t\tif (player.gameOver && neilMode && !ishaanMode)
\t\t{
\t\t\tdeathanimtime += Time.deltaTime;
\t\t\tif (deathanimtime > 0f)
\t\t\t{
\t\t\t\tint daScene = SceneManager.GetActiveScene().handle;
\t\t\t\tfloat daNow = Time.unscaledTime;
\t\t\t\tif (deathAnimTransforms == null || deathAnimSceneHandle != daScene || daNow >= nextDeathAnimScan)
\t\t\t\t{
\t\t\t\t\tnextDeathAnimScan = daNow + 2f;
\t\t\t\t\tdeathAnimSceneHandle = daScene;
\t\t\t\t\tGameObject[] all = UnityEngine.Object.FindObjectsOfType<GameObject>();
\t\t\t\t\tList<Transform> keep = new List<Transform>(all.Length);
\t\t\t\t\tfor (int i = 0; i < all.Length; i++)
\t\t\t\t\t{
\t\t\t\t\t\tGameObject go = all[i];
\t\t\t\t\t\tif (go != null && !IsDeathAnimExcluded(go.name))
\t\t\t\t\t\t{
\t\t\t\t\t\t\tkeep.Add(go.transform);
\t\t\t\t\t\t}
\t\t\t\t\t}
\t\t\t\t\tdeathAnimTransforms = keep.ToArray();
\t\t\t\t}
\t\t\t\tTransform[] daTargets = deathAnimTransforms;
\t\t\t\tif (daTargets != null)
\t\t\t\t{
\t\t\t\t\tfloat daT = deathanimtime;
\t\t\t\t\tfor (int i = 0; i < daTargets.Length; i++)
\t\t\t\t\t{
\t\t\t\t\t\tTransform tr = daTargets[i];
\t\t\t\t\t\tif (tr == null) continue;
\t\t\t\t\t\ttr.position = tr.position + new Vector3(UnityEngine.Random.Range(0f - daT, daT), UnityEngine.Random.Range(0f - daT, daT), UnityEngine.Random.Range(0f - daT, daT));
\t\t\t\t\t}
\t\t\t\t}
\t\t\t}
\t\t}''',
          'death anim cache')

    grepl('\t\tammotext.text = string.Concat(GasAmmo);',
          '\t\tif (lastAmmoTextValue != GasAmmo)\n'
          '\t\t{\n'
          '\t\t\tlastAmmoTextValue = GasAmmo;\n'
          '\t\t\tammotext.text = GasAmmo.ToString();\n'
          '\t\t}',
          'HUD ammo guard')

    grepl('\t\tif (!neilMode)\n\t\t{\n\t\t\tneilambience.Stop();\n\t\t}',
          '\t\tif (!neilMode && neilambience.isPlaying)\n\t\t{\n\t\t\tneilambience.Stop();\n\t\t}',
          'neilambience stop guard')

    grepl('\t\tif (CrackHouseFastFind.Neil() != null)\n'
          '\t\t{\n'
          '\t\t\tthreewayblocks.SetActive(neilhp < 15f && CrackHouseFastFind.Neil().startedBoss && healthup);\n'
          '\t\t}',
          '\t\tNeilScript neilNow = CrackHouseFastFind.Neil();\n'
          '\t\tif (neilNow != null)\n'
          '\t\t{\n'
          '\t\t\tbool twb = neilhp < 15f && neilNow.startedBoss && healthup;\n'
          '\t\t\tif (threewayblocks.activeSelf != twb)\n'
          '\t\t\t{\n'
          '\t\t\t\tthreewayblocks.SetActive(twb);\n'
          '\t\t\t}\n'
          '\t\t}',
          'threewayblocks guard')

    if g2 != gcs:
        write_text(gcs_path, g2)
        log('patched GameControllerScript.Update perf')
else:
    log('WARNING GameControllerScript.cs missing for perf patch')

# ------------------------------------------ hot Update script micro-opts
def patch_exact(rel, old, new, label):
    p = os.path.join(asm_cs, rel)
    s = read_text(p)
    if not s:
        log('WARNING hot opt %s: missing %s' % (label, rel))
        return
    if old not in s:
        log('WARNING hot opt %s: pattern missing in %s' % (label, rel))
        return
    write_text(p, s.replace(old, new, 1))
    log('hot opt %s' % label)

patch_exact('IshaanScript.cs',
            '\t\t\tCaption.SetActive(value: true);\n',
            '\t\t\tif (!Caption.activeSelf)\n\t\t\t{\n\t\t\t\tCaption.SetActive(value: true);\n\t\t\t}\n',
            'Ishaan Caption show guard')
patch_exact('IshaanScript.cs',
            '\t\t\tCaption.SetActive(value: false);\n',
            '\t\t\tif (Caption.activeSelf)\n\t\t\t{\n\t\t\t\tCaption.SetActive(value: false);\n\t\t\t}\n',
            'Ishaan Caption hide guard')
patch_exact('PetTheDog.cs',
            '\t\t\tlabel.SetActive(value: true);\n',
            '\t\t\tif (!label.activeSelf)\n\t\t\t{\n\t\t\t\tlabel.SetActive(value: true);\n\t\t\t}\n',
            'PetTheDog label show guard')
patch_exact('PetTheDog.cs',
            '\t\t\tlabel.SetActive(value: false);\n',
            '\t\t\tif (label.activeSelf)\n\t\t\t{\n\t\t\t\tlabel.SetActive(value: false);\n\t\t\t}\n',
            'PetTheDog label hide guard')

_tl_chain = r'((?:[A-Za-z_]\w*(?:\([^()]*\))?(?:\[\d+\])?\.)*[A-Za-z_]\w*(?:\([^()]*\))?(?:\[\d+\])?)'
tl_contains = re.compile(_tl_chain + r'\.ToLower\(\)\.Contains\("([^"]+)"\)')
tl_eq = re.compile(_tl_chain + r'\.ToLower\(\)\s*(==|!=)\s*"([^"]+)"')
tl_counts = [0, 0, 0]
tl_files = 0
for p in iter_files(asm_cs, {'.cs'}):
    s = read_text(p)
    if not s or '.ToLower()' not in s:
        continue
    orig = s

    def _contains(m):
        tl_counts[0] += 1
        return '(%s.IndexOf("%s", System.StringComparison.OrdinalIgnoreCase) >= 0)' % (m.group(1), m.group(2))

    def _eq(m):
        if m.group(2) == '==':
            tl_counts[1] += 1
            return 'string.Equals(%s, "%s", System.StringComparison.OrdinalIgnoreCase)' % (m.group(1), m.group(3))
        tl_counts[2] += 1
        return '!string.Equals(%s, "%s", System.StringComparison.OrdinalIgnoreCase)' % (m.group(1), m.group(3))

    s = tl_contains.sub(_contains, s)
    s = tl_eq.sub(_eq, s)
    if s != orig:
        write_text(p, s)
        tl_files += 1
log('ToLower string ops optimized: contains=%d eq=%d neq=%d in %d files' % (tl_counts[0], tl_counts[1], tl_counts[2], tl_files))
if tl_counts[0] < 15 or tl_counts[1] < 4 or tl_counts[2] < 2:
    log('WARNING ToLower optimization counts lower than expected')

# ----------------------------- decompiler artifact cleanup (C# compile fixes)
attr_re = re.compile(
    r'\[(?:(?:return|field|param|method):\s*)?(?:global::)?(?:System\.Runtime\.CompilerServices\.)?Nullable(?:Context)?(?:Attribute)?\([^)]*\)\]\s*'
    r'|\[(?:(?:return|field|param|method):\s*)?(?:global::)?(?:System\.Diagnostics\.CodeAnalysis\.)?(?:MaybeNull|NotNull|AllowNull|DisallowNull|'
    r'MaybeNullWhen|NotNullWhen|MemberNotNull|MemberNotNullWhen|NotNullIfNotNull)(?:Attribute)?(?:\([^)]*\))?\]\s*')
ref_re = re.compile(r'ref readonly ([A-Za-z_][\w.<>,\[\]\s]*?) (\w+) = ref ([^;]+);')
artifact_files = 0
artifact_changes = 0
for p in iter_files(SCRIPTS, {'.cs'}):
    # skip real embedded packages? (packages live in Packages/, not Assets/Scripts)
    s = read_text(p)
    if not s:
        continue
    orig = s
    s, n1 = attr_re.subn('', s)
    s, n2 = ref_re.subn(r'\1 \2 = \3;', s)
    if os.path.basename(p) == 'EventParserProvider.cs':
        s, n3 = re.subn(r'where TEvent : (BaseTextEvent|ChannelEvent)\b', r'where TEvent : \1, new()', s)
    else:
        n3 = 0
    if s != orig:
        write_text(p, s)
        artifact_files += 1
        artifact_changes += n1 + n2 + n3
log('decompiler artifact cleanup: %d changes in %d files' % (artifact_changes, artifact_files))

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

# ------------------------------- CanvasScaler: fit vertically (match height)
scaler_re = re.compile(
    r'(  m_UiScaleMode: 1\r?\n  m_ReferencePixelsPerUnit: [^\r\n]*\r?\n  m_ScaleFactor: [^\r\n]*\r?\n'
    r'  m_ReferenceResolution: \{[^\r\n]*\}\r?\n  m_ScreenMatchMode: 0\r?\n  m_MatchWidthOrHeight: )([^\r\n]+)')
scaler_files = 0
scaler_changes = 0
for p in iter_files(ASSETS, {'.unity', '.prefab'}):
    s = read_text(p)
    if not s or 'm_MatchWidthOrHeight' not in s:
        continue
    ns, cnt = scaler_re.subn(lambda m: m.group(1) + '1', s)
    if cnt:
        write_text(p, ns)
        scaler_files += 1
        scaler_changes += cnt
log('CanvasScaler match-height patched: %d scalers in %d files' % (scaler_changes, scaler_files))

# Remove dangling UnityEvent persistent calls with no target (OnColorChanged on
# the NewFile Play button) so the following SaveAndMenu call always runs.
null_call_re = re.compile(
    r'(?m)^      - m_Target: \{fileID: 0\}\r?\n        m_MethodName: OnColorChanged\r?\n'
    r'(?:        [^\r\n]*\r?\n|          [^\r\n]*\r?\n)*?        m_CallState: [^\r\n]+\r?\n')
null_calls_removed = 0
for p in iter_files(ASSETS, {'.unity', '.prefab'}):
    s = read_text(p)
    if not s or 'OnColorChanged' not in s:
        continue
    ns, cnt = null_call_re.subn('', s)
    if cnt:
        write_text(p, ns)
        null_calls_removed += cnt
log('dangling OnColorChanged persistent calls removed:', null_calls_removed)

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
log('shaders updated: deleted=%d fallback=%d' % (len(shader_mapped_delete), len(shader_fallback)))

# copy real TMP shaders (keep export metas) from ci/shaders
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
nps = re.sub(r'(?m)^  m_SplashScreenDrawMode: .*$', '  m_SplashScreenDrawMode: 1', nps)
nps = re.sub(r'(?m)^  runInBackground: \d+', '  runInBackground: 1', nps)
# Native fullscreen on wide phones: the export caps the window at aspect 2.1,
# which letterboxes 20:9/21:9 devices into a smaller screen area. Raise only
# the allowed aspect (2.4 covers all phone screens); no CanvasScaler/camera/FOV
# changes and no stretching/scaling of the game or UI.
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
# Our own splash logo(s) max 1s instead of 3s (Unity Personal splash stays).
nps = re.sub(
    r'(?ms)^(  m_SplashScreenLogos:\n)(.*?)(?=^  \S)',
    lambda m: m.group(1) + re.sub(r'(?m)^(    duration: )[\d.]+$', r'\g<1>1', m.group(2)),
    nps, count=1)
batch_old = '  m_BuildTargetBatching: []'
batch_new = ('  m_BuildTargetBatching:\n'
             '  - m_BuildTarget: Android\n'
             '    m_StaticBatching: 1\n'
             '    m_DynamicBatching: 1')
batch_patched = False
if batch_old in nps:
    nps = nps.replace(batch_old, batch_new, 1)
    batch_patched = True
elif '  - m_BuildTarget: Android\n    m_StaticBatching: 1' in nps:
    batch_patched = True
if nps != ps:
    write_text(ps_path, nps)
    aspect_vals = []
    for key in ('defaultIsNativeResolution', 'fullscreenMode', 'androidStartInFullscreen',
                'androidRenderOutsideSafeArea', 'androidMaxAspectRatio', 'm_SplashScreenLogos'):
        m = re.search(r'(?m)^  ' + key + r':.*$', nps)
        aspect_vals.append(m.group(0).strip() if m else key + '=?')
    log('patched ProjectSettings (cursor + splash + runInBackground + Android batching=%s + native fullscreen: %s)' % (batch_patched, '; '.join(aspect_vals)))
else:
    log('WARNING ProjectSettings post-patch matched nothing (batching=%s)' % batch_patched)

# ------------------------------------------------ QualitySettings: force Very Low
qs_path = os.path.join(PROJ, 'ProjectSettings', 'QualitySettings.asset')
qs = read_text(qs_path)
nqs = re.sub(r'(?m)^  m_CurrentQuality: \d+', '  m_CurrentQuality: 0', qs)
nqs = re.sub(r'(?m)^    Android: \d+', '    Android: 0', nqs)
nqs = re.sub(r'(?m)^    iPhone: \d+', '    iPhone: 0', nqs)
nqs = re.sub(r'(?m)^    tvOS: \d+', '    tvOS: 0', nqs)
if nqs != qs:
    write_text(qs_path, nqs)
    log('patched QualitySettings (current quality = Very Low, Android default = 0)')
else:
    log('WARNING QualitySettings post-patch matched nothing')

# Very Low quality: keep full-resolution textures + anisotropic filtering.
nqs2 = re.sub(r'(?m)^    textureQuality: 1$', '    textureQuality: 0', nqs, count=1)
nqs2 = re.sub(r'(?m)^    anisotropicTextures: 0$', '    anisotropicTextures: 1', nqs2, count=1)
if nqs2 != nqs:
    write_text(qs_path, nqs2)
    log('patched QualitySettings Very Low: full textures + anisotropic filtering')

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'CrackHouseBuild.cs'), os.path.join(editor_dir, 'CrackHouseBuild.cs'))
log('copied CrackHouseBuild.cs -> Assets/Editor/CrackHouseBuild.cs')

# ------------------------------------------------ SimpleFileBrowser fixes
fb_path = os.path.join(SCRIPTS, 'SimpleFileBrowser.Runtime', 'SimpleFileBrowser', 'FileBrowser.cs')
fb = read_text(fb_path)
if fb:
    f2 = fb.replace(
        "\t\t\tdefaultInitialPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);\n",
        "\t\t\tdefaultInitialPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);\n"
        "\t\t\tif (string.IsNullOrEmpty(defaultInitialPath) || !Directory.Exists(defaultInitialPath)) defaultInitialPath = \"/storage/emulated/0\";\n"
        "\t\t\tif (string.IsNullOrEmpty(defaultInitialPath) || !Directory.Exists(defaultInitialPath)) defaultInitialPath = Application.persistentDataPath;\n",
        1)
    old_awake = ("\t\t\twindow.Initialize(this);\n"
                 "\t\t\tlistView.SetAdapter(this);\n"
                 "\t\t\tm_skinVersion = m_skin.Version;\n"
                 "\t\t\tRefreshSkin();\n")
    new_awake = ("\t\t\tif (m_skin == null)\n"
                 "\t\t\t{\n"
                 "\t\t\t\tm_skin = ScriptableObject.CreateInstance<UISkin>();\n"
                 "\t\t\t\tFont skinFont = null;\n"
                 "\t\t\t\ttry { skinFont = Resources.GetBuiltinResource<Font>(\"LegacyRuntime.ttf\"); } catch (Exception) { }\n"
                 "\t\t\t\tif (skinFont == null)\n"
                 "\t\t\t\t{\n"
                 "\t\t\t\t\ttry { skinFont = Font.CreateDynamicFontFromOSFont(\"Roboto\", 16); } catch (Exception) { }\n"
                 "\t\t\t\t}\n"
                 "\t\t\t\tif (skinFont != null) m_skin.Font = skinFont;\n"
                 "\t\t\t\tm_skin.FontSize = 18;\n"
                 "\t\t\t}\n"
                 "\t\t\twindow.Initialize(this);\n"
                 "\t\t\tlistView.SetAdapter(this);\n"
                 "\t\t\tm_skinVersion = m_skin.Version;\n"
                 "\t\t\tRefreshSkin();\n")
    if old_awake in f2:
        f2 = f2.replace(old_awake, new_awake, 1)
        log('patched SimpleFileBrowser.FileBrowser Awake (skin fallback)')
    else:
        log('WARNING FileBrowser Awake pattern not found')
    if f2 != fb:
        write_text(fb_path, f2)
        log('patched SimpleFileBrowser.FileBrowser default path')
    else:
        log('WARNING FileBrowser default path pattern not found')
else:
    log('WARNING FileBrowser.cs missing')
fb_prefab = os.path.join(ASSETS, 'Resources', 'SimpleFileBrowserCanvas.prefab')
if os.path.isfile(fb_prefab):
    fp = read_text(fb_prefab)
    fp2 = fp.replace('m_skin: {fileID: 11400000, guid: 36171671a8cdc614889a2df9479726e3, type: 2}', 'm_skin: {fileID: 0}')
    if fp2 != fp:
        write_text(fb_prefab, fp2)
        log('patched SimpleFileBrowserCanvas prefab (cleared missing UISkin ref)')

# ------------------------------------------------ School/MainMenu static batching
def patch_scene_static_batching(scene_name):
    scene_path = os.path.join(ASSETS, 'Scenes', scene_name + '.unity')
    s = read_text(scene_path)
    if not s:
        log('WARNING %s.unity missing for static batching' % scene_name)
        return
    hdr_re = re.compile(r'^--- !u!(\d+) &(-?\d+)\r?\n', re.M)
    hdrs = [(m.start(), m.group(1), m.group(2)) for m in hdr_re.finditer(s)]
    if not hdrs:
        log('WARNING %s.unity unparsable for static batching' % scene_name)
        return
    bounds = [h[0] for h in hdrs] + [len(s)]
    block_off = {}
    comp_class = {}
    for i, (off, cid, fid) in enumerate(hdrs):
        block_off[fid] = (off, bounds[i + 1])
        comp_class[fid] = cid
    go_active = {}
    go_name = {}
    go_comps = {}
    go_static0 = set()
    mr_enabled = {}
    tf_to_go = {}
    tf_father = {}
    for fid, (off, end) in block_off.items():
        cid = comp_class[fid]
        if cid == '1':
            b = s[off:end]
            ma = re.search(r'(?m)^  m_IsActive: (\d+)', b)
            mn = re.search(r'(?m)^  m_Name: (.*)$', b)
            ms = re.search(r'(?m)^  m_StaticEditorFlags: (\d+)', b)
            go_active[fid] = bool(ma and ma.group(1) == '1')
            go_name[fid] = mn.group(1) if mn else ''
            go_comps[fid] = re.findall(r'component: \{fileID: (-?\d+)\}', b)
            if ms and ms.group(1) == '0':
                go_static0.add(fid)
        elif cid == '4':
            b = s[off:end]
            mg = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', b)
            mf = re.search(r'm_Father: \{fileID: (-?\d+)\}', b)
            if mg:
                tf_to_go[fid] = mg.group(1)
                tf_father[fid] = mf.group(1) if mf else '0'
        elif cid == '23':
            b = s[off:end]
            me = re.search(r'(?m)^  m_Enabled: (\d+)', b)
            mr_enabled[fid] = bool(me and me.group(1) == '1')
    parent_go = {}
    renderer_gos = set()
    for go, comps in go_comps.items():
        for c in comps:
            cid = comp_class.get(c, '')
            if cid == '4':
                parent_go[go] = tf_to_go.get(tf_father.get(c, '0'), '0')
            elif cid == '23' and mr_enabled.get(c, False) and go in go_static0:
                renderer_gos.add(go)
    safe_self = {'4', '23', '33', '64', '65', '135', '136', '208'}
    bad_name = re.compile(r'(door|spin|move|rotat|swing|slide|gate|window|elevator|platform|anim|cutscene|player|npc|pickup|item|ball|rope|jump|lever|button|switch|trigger|teleport|fuse|keypad|poster)', re.I)
    from functools import lru_cache

    @lru_cache(None)
    def eff(go):
        if go in ('0', '') or go not in go_active or not go_active[go]:
            return False
        p = parent_go.get(go, '0')
        return True if p in ('0', '') else eff(p)

    @lru_cache(None)
    def own_safe(go):
        comps = go_comps.get(go, [])
        if not comps:
            return False
        for c in comps:
            if comp_class.get(c, '?') not in safe_self:
                return False
        return True

    @lru_cache(None)
    def chain_safe(go):
        if not own_safe(go):
            return False
        p = parent_go.get(go, '0')
        return True if p in ('0', '') else chain_safe(p)

    def root_name(go):
        cur = go
        for _ in range(100):
            p = parent_go.get(cur, '0')
            if p in ('0', ''):
                break
            cur = p
        return go_name.get(cur, '')

    targets = []
    for go in renderer_gos:
        if not eff(go) or not chain_safe(go):
            continue
        if root_name(go) != 'Enviorment':
            continue
        if bad_name.search(go_name.get(go, '')):
            continue
        targets.append(go)
    targets.sort(key=lambda g: block_off[g][0])
    parts = []
    pos = 0
    count = 0
    for go in targets:
        off, end = block_off[go]
        parts.append(s[pos:off])
        b = s[off:end]
        nb, n = re.subn(r'(?m)^(  m_StaticEditorFlags: )0(\r?)$', r'\g<1>4\g<2>', b, count=1)
        parts.append(nb if n else b)
        count += n
        pos = end
    parts.append(s[pos:])
    if count:
        write_text(scene_path, ''.join(parts))
    log('%s static batching: marked %d of %d active Enviorment mesh renderers' % (scene_name, count, len(renderer_gos)))

patch_scene_static_batching('School')
patch_scene_static_batching('MainMenu')

# ------------------------------------------------ build 24 fixes: Hard exits/laps, HUD/rank, Van Man touch
asm_cs = os.path.join(SCRIPTS, 'Assembly-CSharp')

def patch_asm(rel, reps, tag):
    p = os.path.join(asm_cs, rel)
    src = read_text(p)
    if not src:
        log('WARNING build24 %s: missing %s' % (tag, rel))
        return
    orig = src
    for old, new, label in reps:
        if old not in src:
            log('WARNING build24 %s: pattern missing (%s)' % (tag, label))
            continue
        src = src.replace(old, new, 1)
        log('build24 patched %s: %s' % (rel, label))
    if src != orig:
        write_text(p, src)

patch_asm('GameControllerScript.cs', [
    ('\t\t\tscoredisplay.SetActive(CrackHouseFastFind.PlayerStats().data.beatHardMode);', '\t\t\tscoredisplay.SetActive(value: true);', 'hard score HUD active'),
    ('\t\t\tStartCoroutine(ActivateExits());\n\t\t\tendSong.loop = true;\n\t\t\tendSong.clip = limboReference;\n\t\t\tendSong.Play();\n\t\t\tShowPortals();\n\t\t\tschoolMusic.Stop();\n\t\t\tentrance_0.Lower();\n\t\t\tentrance_1.Lower();\n\t\t\tentrance_2.Lower();\n\t\t\tentrance_3.Lower();\n\t\t\tentrance_0.Lower();\n\t\t\tentrance_1.Lower();\n\t\t\tentrance_2.Lower();\n\t\t\tentrance_3.Lower();\n\t\t\tShowChar();\n', '\t\t\tendSong.loop = true;\n\t\t\tendSong.clip = limboReference;\n\t\t\tendSong.Play();\n\t\t\tschoolMusic.Stop();\n\t\t\tShowChar();\n\t\t\tResetHardLapState();\n', 'hard StartGame exit reset'),
    ('\tpublic void UpdateLapMax()\n\t{\n\t\tlapsmax = LapMusicsInOrder.Length;\n\t}\n', '\tpublic bool lapTransitionActive;\n\n\tpublic void UpdateLapMax()\n\t{\n\t\tint count = (LapMusicsInOrder != null) ? LapMusicsInOrder.Length : 0;\n\t\tif (LapImages != null && LapImages.Length < count) count = LapImages.Length;\n\t\tlapsmax = count;\n\t}\n\n\tpublic bool HasMoreLaps()\n\t{\n\t\tPlayerStats ps = CrackHouseFastFind.PlayerStats();\n\t\tif (mode != "hard" || ps == null || ps.data == null || !ps.data.beatHardMode) return false;\n\t\tif (lapTransitionActive) return false;\n\t\tint count = (LapMusicsInOrder != null) ? LapMusicsInOrder.Length : 0;\n\t\tif (LapImages != null && LapImages.Length < count) count = LapImages.Length;\n\t\treturn laps < lapsmax && laps < count;\n\t}\n\n\tpublic bool CanStartNextLap()\n\t{\n\t\treturn HasMoreLaps() && exitsReached >= 3 && finaleMode;\n\t}\n\n\tpublic void ResetHardLapState()\n\t{\n\t\texitsReached = 0;\n\t\tfinaleMode = false;\n\t\thardSecondPhase = false;\n\t\tsecondPhase10thCollected = false;\n\t\tlapTransitionActive = false;\n\t\tRenderSettings.fogEndDistance = 217.44f;\n\t\tif (entrance_0 != null) entrance_0.ResetForLap();\n\t\tif (entrance_1 != null) entrance_1.ResetForLap();\n\t\tif (entrance_2 != null) entrance_2.ResetForLap();\n\t\tif (entrance_3 != null) entrance_3.ResetForLap();\n\t}\n', 'lap helpers'),
    ('\tpublic void ShowPortals()\n\t{\n\t\tentrance_0.RaisePortal();\n\t\tentrance_1.RaisePortal();\n\t\tentrance_2.RaisePortal();\n\t\tentrance_3.RaisePortal();\n\t}\n\n\tpublic void HidePortals()\n\t{\n\t\tif (laps > LapMusicsInOrder.Length)\n\t\t{\n\t\t\tentrance_0.LowerPortal();\n\t\t\tentrance_1.LowerPortal();\n\t\t\tentrance_2.LowerPortal();\n\t\t\tentrance_3.LowerPortal();\n\t\t}\n\t}\n\n', '\tpublic void ShowPortals()\n\t{\n\t\tif (entrance_0 != null) entrance_0.RaisePortal();\n\t\tif (entrance_1 != null) entrance_1.RaisePortal();\n\t\tif (entrance_2 != null) entrance_2.RaisePortal();\n\t\tif (entrance_3 != null) entrance_3.RaisePortal();\n\t}\n\n\tpublic void HidePortals()\n\t{\n\t\tif (entrance_0 != null) entrance_0.LowerPortal();\n\t\tif (entrance_1 != null) entrance_1.LowerPortal();\n\t\tif (entrance_2 != null) entrance_2.LowerPortal();\n\t\tif (entrance_3 != null) entrance_3.LowerPortal();\n\t}\n\n', 'portals'),
    ('\tpublic void lapcheck()\n\t{\n\t\tif (laps < LapMusicsInOrder.Length)\n\t\t{\n\t\t\tendSong.clip = LapMusicsInOrder[laps];\n\t\t\tLapFlagImage.sprite = LapImages[laps];\n\t\t\tlaps++;\n\t\t}\n\t}\n\n\tpublic void ActivateLap2()\n\t{\n\t\tStartCoroutine(Lap2Setup());\n\t\tIEnumerator Lap2Setup()\n\t\t{\n\t\t\tHidePortals();\n\t\t\tchipfloke.angry = false;\n\t\t\tplayer.washedHands = true;\n\t\t\tendgametimelock = true;\n\t\t\tmonkeMorbin.Stop();\n\t\t\tendSong.Stop();\n\t\t\tplayer.cc.enabled = false;\n\t\t\tlap2cutscene.SetActive(value: true);\n\t\t\tportalaudiosource.PlayOneShot(portalenter);\n\t\t\tHideChar();\n\t\t\tyield return new WaitForSeconds(portalenter.length + 1.45f);\n\t\t\tlapcheck();\n\t\t\tnotebooksToCollect += maxnotebooks;\n\t\t\tfinaleMode = false;\n\t\t\tUpdateNotebookCount();\n\t\t\tendgametimelock = false;\n\t\t\texitsReached = 0;\n\t\t\tportalaudiosource.PlayOneShot(portalexit);\n\t\t\tShowChar();\n\t\t\tplayer.gameObject.transform.position = new Vector3(5f, player.gameObject.transform.position.y, 10f);\n\t\t\tplayer.cc.enabled = true;\n\t\t\tNotebookScript[] array = UnityEngine.Object.FindObjectsOfType<NotebookScript>();\n\t\t\tfor (int i = 0; i < array.Length; i++)\n\t\t\t{\n\t\t\t\tarray[i].GoUp();\n\t\t\t}\n\t\t\tendSong.Play();\n\t\t\tmonkeMorbin.clip = monkeLap2;\n\t\t\tmonkeMorbin.Play();\n\t\t\tmusicBeat.BPM = 180f;\n\t\t\tmusicBeat.syncBPM();\n\t\t\tplayer.walkSpeed += 7f;\n\t\t\tplayer.runSpeed += 14f;\n\t\t\tplayer.DefaultVariables[0] += 7f;\n\t\t\tplayer.DefaultVariables[1] += 14f;\n\t\t\tyield return new WaitForSeconds(5f);\n\t\t\tlap2cutscene.SetActive(value: false);\n\t\t}\n\t}\n\n', '\tpublic void lapcheck()\n\t{\n\t\tint count = (LapMusicsInOrder != null) ? LapMusicsInOrder.Length : 0;\n\t\tif (LapImages != null && LapImages.Length < count) count = LapImages.Length;\n\t\tif (laps < count)\n\t\t{\n\t\t\tif (LapMusicsInOrder[laps] != null) endSong.clip = LapMusicsInOrder[laps];\n\t\t\tif (LapImages[laps] != null && LapFlagImage != null) LapFlagImage.sprite = LapImages[laps];\n\t\t\tlaps++;\n\t\t}\n\t\tUpdateLapMax();\n\t}\n\n\tpublic void ActivateLap2()\n\t{\n\t\tif (lapTransitionActive) return;\n\t\tlapTransitionActive = true;\n\t\tStartCoroutine(Lap2Setup());\n\t\tIEnumerator Lap2Setup()\n\t\t{\n\t\t\tHidePortals();\n\t\t\tif (chipfloke != null) chipfloke.angry = false;\n\t\t\tplayer.washedHands = true;\n\t\t\tendgametimelock = true;\n\t\t\tmonkeMorbin.Stop();\n\t\t\tendSong.Stop();\n\t\t\tplayer.cc.enabled = false;\n\t\t\tif (LapImages != null && laps >= 0 && laps < LapImages.Length && LapImages[laps] != null && LapFlagImage != null)\n\t\t\t{\n\t\t\t\tLapFlagImage.sprite = LapImages[laps];\n\t\t\t}\n\t\t\tif (lap2cutscene != null)\n\t\t\t{\n\t\t\t\tlap2cutscene.transform.localScale = Vector3.one;\n\t\t\t\tlap2cutscene.SetActive(value: true);\n\t\t\t\tAnimator lapAnim = lap2cutscene.GetComponent<Animator>();\n\t\t\t\tif (lapAnim != null)\n\t\t\t\t{\n\t\t\t\t\tlapAnim.Rebind();\n\t\t\t\t\tlapAnim.Play("transitiontolap2", 0, 0f);\n\t\t\t\t}\n\t\t\t}\n\t\t\tportalaudiosource.PlayOneShot(portalenter);\n\t\t\tHideChar();\n\t\t\tyield return new WaitForSeconds(portalenter.length + 1.45f);\n\t\t\tlapcheck();\n\t\t\tnotebooksToCollect += maxnotebooks;\n\t\t\tfinaleMode = false;\n\t\t\texitsReached = 0;\n\t\t\thardSecondPhase = false;\n\t\t\tsecondPhase10thCollected = false;\n\t\t\tif (entrance_0 != null) entrance_0.ResetForLap();\n\t\t\tif (entrance_1 != null) entrance_1.ResetForLap();\n\t\t\tif (entrance_2 != null) entrance_2.ResetForLap();\n\t\t\tif (entrance_3 != null) entrance_3.ResetForLap();\n\t\t\tUpdateNotebookCount();\n\t\t\tendgametimelock = false;\n\t\t\tportalaudiosource.PlayOneShot(portalexit);\n\t\t\tShowChar();\n\t\t\tplayer.gameObject.transform.position = new Vector3(5f, player.gameObject.transform.position.y, 10f);\n\t\t\tplayer.cc.enabled = true;\n\t\t\tNotebookScript[] array = UnityEngine.Object.FindObjectsOfType<NotebookScript>();\n\t\t\tfor (int i = 0; i < array.Length; i++)\n\t\t\t{\n\t\t\t\tarray[i].GoUp();\n\t\t\t}\n\t\t\tendSong.Play();\n\t\t\tmonkeMorbin.clip = monkeLap2;\n\t\t\tmonkeMorbin.Play();\n\t\t\tmusicBeat.BPM = 180f;\n\t\t\tmusicBeat.syncBPM();\n\t\t\tplayer.walkSpeed += 7f;\n\t\t\tplayer.runSpeed += 14f;\n\t\t\tplayer.DefaultVariables[0] += 7f;\n\t\t\tplayer.DefaultVariables[1] += 14f;\n\t\t\tyield return new WaitForSeconds(5f);\n\t\t\tif (lap2cutscene != null) lap2cutscene.SetActive(value: false);\n\t\t\tlapTransitionActive = false;\n\t\t}\n\t}\n\n', 'lap lifecycle'),
    ('notebookCount.text = exitsReached + "/4";', 'notebookCount.text = exitsReached + "/3";', 'exits HUD /3'),
    ('\t\tif (!finaleMode)\n\t\t{\n\t\t\tif (mode.Contains("story") || mode == "hard")\n', '\t\tif (!finaleMode)\n\t\t{\n\t\t\tif (mode == "hard" && nbLabel != null)\n\t\t\t{\n\t\t\t\tnbLabel.text = "DANKBOOKS";\n\t\t\t}\n\t\t\tif (mode.Contains("story") || mode == "hard")\n', 'hard nbLabel reset'),
    ('\tpublic void BeatHit()\n\t{\n\t\tif (exitsReached < 2 && PlayerPrefs.GetFloat("after_dark") != 1f)\n\t\t{\n\t\t\tRenderSettings.ambientLight = Color.white;\n\t\t}\n\t\thudAnimator.SetBool("Direction", !hudAnimator.GetBool("Direction"));\n\t\thudAnimator.SetTrigger("Hit");\n\t}\n\n', '\tpublic void BeatHit()\n\t{\n\t\tif (exitsReached < 2 && PlayerPrefs.GetFloat("after_dark") != 1f)\n\t\t{\n\t\t\tRenderSettings.ambientLight = Color.white;\n\t\t}\n\t\tif (hudAnimator != null)\n\t\t{\n\t\t\thudAnimator.SetBool("Direction", !hudAnimator.GetBool("Direction"));\n\t\t\thudAnimator.SetTrigger("Hit");\n\t\t}\n\t\tCrackHouseMobilePatch.NotifyBeat();\n\t}\n\n', 'BeatHit null guard + pulse'),
], 'GameControllerScript.cs')

patch_asm('NotebookScript.cs', [
    ('GameControllerScript.current.secondPhase10thCollected = true;\n\t\t\tGameControllerScript.current.hard10THBook.GoUp();', 'GameControllerScript.current.secondPhase10thCollected = true;\n\t\t\tif (GameControllerScript.current.hard10THBook != null)\n\t\t\t{\n\t\t\t\tGameControllerScript.current.hard10THBook.GoUp();\n\t\t\t}', 'hard10THBook null guard'),
    ('\t\t\tGameControllerScript.current.finaleMode = true;\n\t\t}', '\t\t\tGameControllerScript.current.finaleMode = true;\n\t\t\tGameControllerScript.current.UpdateNotebookCount();\n\t\t}', 'finale HUD refresh'),
], 'NotebookScript.cs')

patch_asm('PTowerResultScript.cs', [
    ('\t\trank = PlayerPrefs.GetInt("CurSessionRank");\n\t\ttime = PlayerPrefs.GetFloat("CurSessionPlaytime");\n\t\trankimage.enabled = false;\n\t\tif (!modifiersOn)\n\t\t{\n\t\t\tad.PlayOneShot(ranksounds[rank]);\n\t\t\tplayeranim.SetTrigger(ranks[rank]);\n\t\t}\n\t\telse\n\t\t{\n\t\t\tad.PlayOneShot(modifrank);\n\t\t\tplayeranim.SetTrigger("m");\n\t\t}\n', '\t\trank = PlayerPrefs.GetInt("CurSessionRank");\n\t\ttime = PlayerPrefs.GetFloat("CurSessionPlaytime");\n\t\tint maxRank = (ranks != null && ranks.Length > 0) ? (ranks.Length - 1) : 0;\n\t\trank = Mathf.Clamp(rank, 0, maxRank);\n\t\trankimage.enabled = false;\n\t\tif (!modifiersOn)\n\t\t{\n\t\t\tif (ad != null && ranksounds != null && rank >= 0 && rank < ranksounds.Length && ranksounds[rank] != null) ad.PlayOneShot(ranksounds[rank]);\n\t\t\tif (playeranim != null && ranks != null && rank >= 0 && rank < ranks.Length) playeranim.SetTrigger(ranks[rank]);\n\t\t}\n\t\telse\n\t\t{\n\t\t\tif (ad != null && modifrank != null) ad.PlayOneShot(modifrank);\n\t\t\tif (playeranim != null) playeranim.SetTrigger("m");\n\t\t}\n', 'rank clamp/save guards'),
    ('\t\t\tif (rank < 5 || (rank == 6 && !modifiersOn))\n\t\t\t{\n\t\t\t\trankimage.sprite = rankimages[rank];\n\t\t\t\trankimage.enabled = true;\n\t\t\t}', '\t\t\tif ((rank < 5 || (rank == 6 && !modifiersOn)) && rankimages != null && rank >= 0 && rank < rankimages.Length && rankimage != null)\n\t\t\t{\n\t\t\t\trankimage.sprite = rankimages[rank];\n\t\t\t\trankimage.enabled = true;\n\t\t\t}', 'rank image bounds 1'),
    ('\t\t\telse\n\t\t\t{\n\t\t\t\trankimage.sprite = rankimages[rank];\n\t\t\t\trankimage.enabled = true;\n\t\t\t\tmodifierText.SetActive(value: true);\n\t\t\t}', '\t\t\telse\n\t\t\t{\n\t\t\t\tif (rankimages != null && rank >= 0 && rank < rankimages.Length && rankimage != null)\n\t\t\t\t{\n\t\t\t\t\trankimage.sprite = rankimages[rank];\n\t\t\t\t\trankimage.enabled = true;\n\t\t\t\t}\n\t\t\t\tif (modifierText != null) modifierText.SetActive(value: true);\n\t\t\t}', 'rank image bounds 2'),
    ('stattexts[1].text = ranks[Mathf.RoundToInt(carry)].ToUpper() ?? "";', 'stattexts[1].text = ranks[Mathf.Clamp(Mathf.RoundToInt(carry), 0, ranks.Length - 1)].ToUpper() ?? "";', 'rank text clamp'),
], 'PTowerResultScript.cs')

patch_asm('PlayerScript.cs', [
    ('\tprivate void Update()\n\t{\n\t\tif (!diarTimeStarted && !inNotebook)', '\tprivate void Update()\n\t{\n\t\tCheckVanManProximity();\n\t\tCheckDTPlaytimeProximity();\n\t\tif (!diarTimeStarted && !inNotebook)', 'proximity fallback hooks'),
    ('\t\tif (other.gameObject == GameControllerScript.current.vanman.gameObject && !jumpRope && GameControllerScript.current.vanman.playCool <= 0f && !invis)\n\t\t{\n\t\t\tjumpRopeScreen.SetActive(value: true);\n\t\t\tjumpRope = true;\n\t\t\tfrozenPosition = base.transform.position;\n\t\t}\n\t\tif (other.gameObject == GameControllerScript.current.bcm.playtime.gameObject && !dt_jumpRope && GameControllerScript.current.bcm.playtime.playCool <= 0f && !invis)\n\t\t{\n\t\t\tdtJumpRope.SetActive(value: true);\n\t\t\tdt_jumpRope = true;\n\t\t\tfrozenPosition = base.transform.position;\n\t\t}\n', '\t\tTryStartVanManContact(other);\n\t\tTryStartDTPlaytimeContact(other);\n', 'vanman trigger match'),
    ('\tpublic void ActivateJumpRope()\n', '\tprivate void StartVanManRope()\n\t{\n\t\tif (jumpRopeScreen != null) jumpRopeScreen.SetActive(value: true);\n\t\tjumpRope = true;\n\t\tfrozenPosition = base.transform.position;\n\t}\n\n\tprivate void TryStartVanManContact(Collider other)\n\t{\n\t\tGameControllerScript gc = GameControllerScript.current;\n\t\tif (gc == null || gc.vanman == null || other == null || jumpRope || invis || gameOver) return;\n\t\tif (Time.timeScale <= 0f) return;\n\t\tif (!gc.vanman.gameObject.activeInHierarchy || gc.vanman.playCool > 0f || gc.vanman.isKidnapped) return;\n\t\tbool match = other.gameObject == gc.vanman.gameObject || other.transform.IsChildOf(gc.vanman.transform) || other.CompareTag("vanman");\n\t\tif (match) StartVanManRope();\n\t}\n\n\tprivate void CheckVanManProximity()\n\t{\n\t\tGameControllerScript gc = GameControllerScript.current;\n\t\tif (gc == null || gc.vanman == null || jumpRope || invis || gameOver) return;\n\t\tif (Time.timeScale <= 0f || !cc.enabled) return;\n\t\tif (!gc.vanman.gameObject.activeInHierarchy || gc.vanman.playCool > 0f || gc.vanman.isKidnapped) return;\n\t\tVector3 p = base.transform.position;\n\t\tCollider[] cols = gc.vanman.GetComponentsInChildren<Collider>(true);\n\t\tfor (int i = 0; i < cols.Length; i++)\n\t\t{\n\t\t\tCollider col = cols[i];\n\t\t\tif (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;\n\t\t\tVector3 closest = col.bounds.ClosestPoint(p);\n\t\t\tif ((closest - p).sqrMagnitude <= 2.25f)\n\t\t\t{\n\t\t\t\tStartVanManRope();\n\t\t\t\treturn;\n\t\t\t}\n\t\t}\n\t}\n\n\tprivate void StartDTPlaytimeRope()\n\t{\n\t\tif (dtJumpRope != null) dtJumpRope.SetActive(value: true);\n\t\tdt_jumpRope = true;\n\t\tfrozenPosition = base.transform.position;\n\t}\n\n\tprivate void TryStartDTPlaytimeContact(Collider other)\n\t{\n\t\tGameControllerScript gc = GameControllerScript.current;\n\t\tif (gc == null || gc.bcm == null || gc.bcm.playtime == null || other == null || dt_jumpRope || invis || gameOver) return;\n\t\tif (Time.timeScale <= 0f) return;\n\t\tif (!gc.bcm.playtime.gameObject.activeInHierarchy || gc.bcm.playtime.playCool > 0f) return;\n\t\tbool match = other.gameObject == gc.bcm.playtime.gameObject || other.transform.IsChildOf(gc.bcm.playtime.transform) || other.CompareTag("vanman");\n\t\tif (match) StartDTPlaytimeRope();\n\t}\n\n\tprivate void CheckDTPlaytimeProximity()\n\t{\n\t\tGameControllerScript gc = GameControllerScript.current;\n\t\tif (gc == null || gc.bcm == null || gc.bcm.playtime == null || dt_jumpRope || invis || gameOver) return;\n\t\tif (Time.timeScale <= 0f || !cc.enabled) return;\n\t\tif (!gc.bcm.playtime.gameObject.activeInHierarchy || gc.bcm.playtime.playCool > 0f) return;\n\t\tVector3 p = base.transform.position;\n\t\tCollider[] cols = gc.bcm.playtime.GetComponentsInChildren<Collider>(true);\n\t\tfor (int i = 0; i < cols.Length; i++)\n\t\t{\n\t\t\tCollider col = cols[i];\n\t\t\tif (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;\n\t\t\tVector3 closest = col.bounds.ClosestPoint(p);\n\t\t\tif ((closest - p).sqrMagnitude <= 2.25f)\n\t\t\t{\n\t\t\t\tStartDTPlaytimeRope();\n\t\t\t\treturn;\n\t\t\t}\n\t\t}\n\t}\n\n\tpublic void ActivateJumpRope()\n', 'vanman/DT helper methods'),
], 'PlayerScript.cs')

patch_asm('PlaytimeScript.cs', [
    ('\t\t\tVector3 direction = player.position - base.transform.position;\n\t\t\tif (Physics.Raycast(base.transform.position, direction, out var hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && ((hitInfo.transform.tag == "Player") & ((base.transform.position - player.position).magnitude <= 80f) & (playCool <= 0f)) && !gc.player.inGas)', '\t\t\tif (playCool <= 0f && !gc.player.inGas && ((base.transform.position - player.position).magnitude <= 80f) && CanSeePlayer())', 'vanman vision robust'),
    ('\tpublic void GetCaught()\n', '\tprivate bool CanSeePlayer()\n\t{\n\t\tif (player == null || gc == null || gc.player == null || gc.player.inGas) return false;\n\t\tVector3 origin = base.transform.position;\n\t\tVector3 target = player.position;\n\t\tif ((origin - target).sqrMagnitude <= 64f) return true;\n\t\tfloat[] heights = new float[4] { 0f, 1.5f, 3f, -1f };\n\t\tfor (int i = 0; i < heights.Length; i++)\n\t\t{\n\t\t\tVector3 start = origin + Vector3.up * heights[i];\n\t\t\tVector3 dir = target - start;\n\t\t\tfloat dist = dir.magnitude;\n\t\t\tif (dist < 0.01f) return true;\n\t\t\tif (Physics.Raycast(start, dir / dist, out var hit, dist + 1f, 769, QueryTriggerInteraction.Ignore))\n\t\t\t{\n\t\t\t\tif (hit.transform != null && (hit.transform == player || hit.transform.tag == "Player" || hit.transform.IsChildOf(player))) return true;\n\t\t\t}\n\t\t}\n\t\treturn false;\n\t}\n\n\tpublic void GetCaught()\n', 'vanman vision helper'),
], 'PlaytimeScript.cs')

patch_asm('DTPlaytimeScript.cs', [
    ('\t\t\tVector3 direction = GameControllerScript.current.player.transform.position - base.transform.position;\n\t\t\tif (Physics.Raycast(base.transform.position, direction, out var hitInfo, float.PositiveInfinity, 769, QueryTriggerInteraction.Ignore) && hitInfo.transform.tag == "Player" && (base.transform.position - GameControllerScript.current.player.transform.position).magnitude <= 80f && playCool <= 0f)', '\t\t\tif (playCool <= 0f && (base.transform.position - GameControllerScript.current.player.transform.position).magnitude <= 80f && CanSeePlayer())', 'dt playtime vision robust'),
    ('\tpublic void Disappoint()\n', '\tprivate bool CanSeePlayer()\n\t{\n\t\tGameControllerScript gc = GameControllerScript.current;\n\t\tif (gc == null || gc.player == null) return false;\n\t\tVector3 origin = base.transform.position;\n\t\tVector3 target = gc.player.transform.position;\n\t\tif ((origin - target).sqrMagnitude <= 64f) return true;\n\t\tfloat[] heights = new float[4] { 0f, 1.5f, 3f, -1f };\n\t\tfor (int i = 0; i < heights.Length; i++)\n\t\t{\n\t\t\tVector3 start = origin + Vector3.up * heights[i];\n\t\t\tVector3 dir = target - start;\n\t\t\tfloat dist = dir.magnitude;\n\t\t\tif (dist < 0.01f) return true;\n\t\t\tif (Physics.Raycast(start, dir / dist, out var hit, dist + 1f, 769, QueryTriggerInteraction.Ignore))\n\t\t\t{\n\t\t\t\tif (hit.transform != null && (hit.transform == gc.player.transform || hit.transform.tag == "Player" || hit.transform.IsChildOf(gc.player.transform))) return true;\n\t\t\t}\n\t\t}\n\t\treturn false;\n\t}\n\n\tpublic void Disappoint()\n', 'dt playtime vision helper'),
], 'DTPlaytimeScript.cs')


def patch_scene_scale(scene_rel, go_ids, label, tag='build24'):
    sp = os.path.join(ASSETS, scene_rel)
    s = read_text(sp)
    if not s:
        log('WARNING %s scene %s: missing %s' % (tag, label, scene_rel))
        return
    changes = 0
    for go in go_ids:
        m = re.search(r'(?ms)^--- !u!1 &' + str(go) + r'\r?\n(.*?)(?=^--- !u!|\Z)', s)
        if not m:
            log('WARNING %s scene %s: GO %s missing' % (tag, label, go))
            continue
        for comp in re.findall(r'component: \{fileID: (-?\d+)\}', m.group(1)):
            dm = re.search(r'(?ms)^--- !u!(?:4|224) &' + str(comp) + r'\r?\n(.*?)(?=^--- !u!|\Z)', s)
            if not dm:
                continue
            block = dm.group(0)
            nb = re.sub(r'm_LocalScale: \{x: 0, y: 0, z: 0\}', 'm_LocalScale: {x: 1, y: 1, z: 1}', block)
            if nb != block:
                s = s.replace(block, nb, 1)
                changes += 1
    if changes:
        write_text(sp, s)
    log('%s scene %s: fixed zero scales=%d' % (tag, label, changes))

patch_scene_scale('Scenes/School.unity', ['7202'], 'HardModeScore')
patch_scene_scale('Scenes/School.unity', ['5062'], 'Lap2 cutscene')

# ------------------------------------------------ build 25 fixes: Hard exits /4 + lap portals, JumpRope UI, Van Man catch
def patch_asm25(rel, reps, tag):
    p = os.path.join(asm_cs, rel)
    src = read_text(p)
    if not src:
        log('WARNING build25 %s: missing %s' % (tag, rel))
        return
    orig = src
    for old, new, label in reps:
        if old not in src:
            log('WARNING build25 %s: pattern missing (%s)' % (tag, label))
            continue
        src = src.replace(old, new, 1)
        log('build25 patched %s: %s' % (rel, label))
    if src != orig:
        write_text(p, src)

patch_asm25('GameControllerScript.cs', [
    ('\t\tPlayerStats ps = CrackHouseFastFind.PlayerStats();\n\t\tif (mode != "hard" || ps == null || ps.data == null || !ps.data.beatHardMode) return false;\n', '\t\tif (mode != "hard") return false;\n', 'lap portals without beatHardMode'),
    ('notebookCount.text = exitsReached + "/3";', 'notebookCount.text = exitsReached + "/4";', 'exits HUD /4 restored'),
], 'GameControllerScript.cs')

patch_asm25('PlaytimeScript.cs', [
    ('\t\t\tGameControllerScript.current.chipfloke.VanManCatch();\n', '\t\t\tif (kidnapTime <= 12f && GameControllerScript.current.chipfloke != null)\n\t\t\t{\n\t\t\t\tGameControllerScript.current.chipfloke.VanManCatch();\n\t\t\t}\n', 'delay Principal rescue'),
], 'PlaytimeScript.cs')

patch_asm25('PrincipalScript.cs', [
    ('\tpublic void VanManCatch()\n\t{\n\t\taim = GameControllerScript.current.vanman.transform.position - base.transform.position;\n\t\tif ((Physics.Raycast(base.transform.position, aim, out hit, float.PositiveInfinity, 769) & (hit.transform.name == "Playtime")) && !inOffice && !angry && !chaseVanman)\n\t\t{\n\t\t\tGameControllerScript.current.vanman.GetCaught();\n\t\t\tchaseVanman = true;\n\t\t\taudioQueue.ClearAudioQueue();\n\t\t\taudioDevice.Stop();\n\t\t}\n\t}\n', '\tpublic void VanManCatch()\n\t{\n\t\tif (inOffice || angry || chaseVanman) return;\n\t\tif (PlayerPrefs.GetFloat("fuck_you_inparticular") == 1f) return;\n\t\tPlaytimeScript target = GameControllerScript.current.vanman;\n\t\tif (target == null || !target.isKidnapped) return;\n\t\tVector3 toVan = target.transform.position - base.transform.position;\n\t\tfloat dist = toVan.magnitude;\n\t\tif (dist > 35f) return;\n\t\tif (dist < 0.01f) dist = 0.01f;\n\t\taim = toVan;\n\t\tif (Physics.Raycast(base.transform.position, toVan / dist, out hit, dist + 2f, 769, QueryTriggerInteraction.Collide) && hit.transform != null && hit.transform.name == "Playtime")\n\t\t{\n\t\t\ttarget.GetCaught();\n\t\t\tchaseVanman = true;\n\t\t\taudioQueue.ClearAudioQueue();\n\t\t\taudioDevice.Stop();\n\t\t}\n\t}\n', 'rescue distance/time/modifier guard'),
], 'PrincipalScript.cs')

patch_scene_scale('Scenes/School.unity', ['517'], 'JumpRopeUI', 'build25')
patch_scene_scale('Scenes/School.unity', ['7639'], 'DTJumpRopeUI', 'build25')


# ------------------------------------------------ build 26 fixes
try:
    if HERE not in sys.path:
        sys.path.insert(0, HERE)
    import crackhouse_build26
    crackhouse_build26.patch(PROJ, log)
except Exception as exc:
    log('WARNING build26 crashed:', repr(exc))

# ------------------------------------------------ build 27 fixes
try:
    if HERE not in sys.path:
        sys.path.insert(0, HERE)
    import crackhouse_build27
    crackhouse_build27.patch(PROJ, log)
except Exception as exc:
    log('WARNING build27 crashed:', repr(exc))

# ------------------------------------------------ overlay
ov = os.path.join(HERE, 'overlay_crackhouse')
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

# ------------------------------------------------ splash credit
try:
    if HERE not in sys.path:
        sys.path.insert(0, HERE)
    import raldi_splash
    raldi_splash.patch(PROJ)
except Exception as exc:
    log('WARNING splash credit not patched:', repr(exc))

log('=== PREPARE DONE ===')
