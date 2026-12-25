#!/usr/bin/env python3
"""Prepare AssetRipper Raldi's Crackhouse Extra export for Unity 2022.3 (built-in RP)."""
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
    'Elringus.SpriteGlow.Runtime',
    'GameJoltRuntime',
    'GameJoltDemos',
    'Melanchall.DryWetMidi',
    'Newtonsoft.Json',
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
    'UI/ControlMapper/LanguageData.cs': 'using System;\nusing UnityEngine;\nnamespace Rewired.UI.ControlMapper { public class LanguageDataBase : ScriptableObject {} [Serializable] public class LanguageData : LanguageDataBase {} }\n',
    'UI/ControlMapper/ThemeSettings.cs': 'using System;\nusing UnityEngine;\nnamespace Rewired.UI.ControlMapper { [Serializable] public class ThemeSettings : ScriptableObject {} }\n',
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
    r'GetAxisRaw|GetAxis|GetKeyDown|GetKeyUp|GetKey|anyKeyDown|mousePosition)\b')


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

# Remap exported TMP SDF materials (old shader/atlas GUIDs) to the official
# LiberationSans SDF material shipped inside TMP Essential Resources. Without
# this, TMP text uses a material whose atlas does not match the font asset
# and renders nothing/garbled.
official_tmp_material = None
if os.path.isdir(TMP_ESSENTIAL_DIR):
    for root, dirs, files in os.walk(TMP_ESSENTIAL_DIR):
        for f in files:
            if not f.endswith('.mat'):
                continue
            mp = os.path.join(root, f)
            if 'LiberationSans SDF Material' in f and '_GradientScale' in read_text(mp):
                g = read_guid(mp + '.meta')
                if g:
                    official_tmp_material = g
                    break
        if official_tmp_material:
            break
tmp_mats_remapped = 0
tmp_mats_removed = 0
if official_tmp_material:
    for p in list(iter_files(ASSETS, {'.mat'})):
        try:
            if os.path.commonpath([os.path.abspath(p), os.path.abspath(TMP_ESSENTIAL_DIR)]) == os.path.abspath(TMP_ESSENTIAL_DIR):
                continue
        except ValueError:
            pass
        mt = read_text(p)
        if not mt or ('_GradientScale' not in mt and '_FaceDilate' not in mt):
            continue
        old = read_guid(p + '.meta')
        if old and old != official_tmp_material:
            guid_map[old] = official_tmp_material
            tmp_mats_remapped += 1
        rm_path(p)
        rm_path(p + '.meta')
        tmp_mats_removed += 1
    log('TMP SDF material GUIDs remapped to official LiberationSans SDF Material: %d (removed exported: %d)' % (tmp_mats_remapped, tmp_mats_removed))
else:
    log('WARNING official LiberationSans SDF Material not found')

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


def make_fallback_shader(name, transparent=True):
    if transparent:
        state = '''        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha'''
    else:
        state = '''        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Back
        Lighting Off
        ZWrite On'''
    return '''Shader "%s" {
    Properties {
        _MainTex ("Base Map", 2D) = "white" {}
        _BaseMap ("Base Map", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _BaseColor ("Color", Color) = (1,1,1,1)
    }
    SubShader {
%s
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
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
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                return c;
            }
            ENDCG
        }
    }
%s
}
''' % (name, state, '    Fallback "Sprites/Default"\n' if transparent else '    Fallback "Diffuse"\n')


TMP_DIR = os.path.join(ASSETS, 'Resources', 'shaders')
shader_mapped_delete = []
shader_fallback = []
shader_real_kept = []
TMP_ESSENTIAL_PREFIX = os.path.abspath(TMP_ESSENTIAL_DIR) + os.sep
for p in iter_files(ASSETS, {'.shader'}):
    ap = os.path.abspath(p)
    if ap.startswith(os.path.abspath(TMP_DIR) + os.sep) or ap.startswith(TMP_ESSENTIAL_PREFIX):
        continue
    f = os.path.basename(p)
    if f in CUSTOM_SHADERS:
        continue
    # AssetRipper marks dummy shaders with a generated stub body; shaders
    # without that marker were exported as real source and must be kept.
    if 'DummyShaderTextExporter' not in read_text(p):
        shader_real_kept.append(p)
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
log('exported shaders remapped=%d fallback=%d real-kept=%d' % (
    len(shader_mapped_delete), len(shader_fallback), len(shader_real_kept)))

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
# Extra's launch flow is WarningAlpha -> SaveFileSelection -> MainMenu;
# AlphaWarningscript / StartScreen / WarningScreenScript are replaced by the
# overlay, so only the remaining waits need shortening here.
patch_script_exact(
    os.path.join(asm_cs, 'StartupDisclaimer.cs'),
    [('yield return new WaitForSeconds(10f);', 'yield return new WaitForSeconds(0.1f);')],
    'StartupDisclaimer (short warning wait)')
patch_script_exact(
    os.path.join(asm_cs, 'SaveFileScreen.cs'),
    [('yield return new WaitForSeconds(1.8f);', 'yield return new WaitForSeconds(0.25f);')],
    'SaveFileScreen (short load wait)')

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

# SettingsManager: no PC resolution switching on Android + cap render distance,
# and force 90 FPS (VSync off) regardless of the saved options.
sm_path = os.path.join(asm_cs, 'SettingsManager.cs')
sm = read_text(sm_path)
if sm:
    sm2 = sm.replace('RenderDistance = PlayerPrefs.GetFloat("RenderDistance");',
                     'RenderDistance = Mathf.Clamp(PlayerPrefs.GetFloat("RenderDistance"), 30f, 500f);')
    sm2 = sm2.replace('Application.targetFrameRate = 10000;', 'Application.targetFrameRate = 90;')
    old_vsync = "\t\tif (vsync)\n\t\t{\n\t\t\tApplication.targetFrameRate = -1;\n\t\t\tQualitySettings.vSyncCount = 1;\n\t\t}\n\t\telse if (!vsync)\n\t\t{\n\t\t\tApplication.targetFrameRate = 90;\n\t\t\tQualitySettings.vSyncCount = 0;\n\t\t}"
    new_vsync = "\t\t// Android port: forced 90 FPS, ignore the PC VSync toggle.\n\t\tApplication.targetFrameRate = 90;\n\t\tQualitySettings.vSyncCount = 0;"
    if old_vsync in sm2:
        sm2 = sm2.replace(old_vsync, new_vsync)
    else:
        log('WARNING SettingsManager vsync block matched nothing')
    old_res = """\tpublic static void UpdateResolution()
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
        sm2 = sm2.replace(old_res, "\tpublic static void UpdateResolution()\n\t{\n\t\t// Android port: stay at native resolution.\n\t}")
    if sm2 != sm:
        write_text(sm_path, sm2)
        log('patched SettingsManager (no resolution switch, render distance <= 500, forced 90 fps)')
    else:
        log('WARNING SettingsManager mobile patch matched nothing')

# DebugScript optional frame limiter -> never below 70.
dbg_path = os.path.join(asm_cs, 'DebugScript.cs')
dbg = read_text(dbg_path)
if dbg and 'Application.targetFrameRate = framerate;' in dbg:
    write_text(dbg_path, dbg.replace('Application.targetFrameRate = framerate;', 'Application.targetFrameRate = 90;'))
    log('patched DebugScript (forced 90 fps)')

# LoadingScreen: null-safe Update, route loads through direct async helper.
ls_path = os.path.join(asm_cs, 'LoadingScreen.cs')
ls = read_text(ls_path)
if ls:
    ls2 = ls.replace('operation = SceneManager.LoadSceneAsync(sceneIndex);\n\t\tyield return null;',
                     'operation = CrackHouseMobilePatch.BeginSceneLoad(sceneIndex);\n\t\tyield return null;', 1)
    if 'LoadingLoadSceneInt' in ls2:
        old_int_tail = 'operation = SceneManager.LoadSceneAsync(sceneIndex);'
        # replace the remaining direct load call (the int overload)
        ls2 = ls2.replace(old_int_tail, 'operation = CrackHouseMobilePatch.BeginSceneLoadByIndex(sceneIndex);', 1)
    ls2 = ls2.replace('if (!operation.isDone)', 'if (operation != null && !operation.isDone)')
    if ls2 != ls:
        write_text(ls_path, ls2)
        log('patched LoadingScreen (direct async load + null-safe progress)')
    else:
        log('WARNING LoadingScreen patch matched nothing')

# MainMenuScript: never lock Hard Mode / Double Trouble behind storyModeWon and
# always show Ishaan mode (mobile menu bug: Start() relocked both every load).
mms_path = os.path.join(asm_cs, 'MainMenuScript.cs')
mms = read_text(mms_path)
if mms:
    lock_re = re.compile(
        r'\t\tif \(!Object\.FindObjectOfType<PlayerStats>\(\)\.data\.storyModeWon\)\r?\n'
        r'\t\t\{\r?\n.*?\r?\n\t\t\}\r?\n', re.S)
    mms2, lock_cnt = lock_re.subn('', mms, count=1)
    ish_old = ('\t\tif (Object.FindObjectOfType<PlayerStats>().data.ishaanModeUnlocked)\n'
               '\t\t{\n'
               '\t\t\tishaanMode.SetActive(value: true);\n'
               '\t\t\tcollIshaan.SetActive(value: true);\n'
               '\t\t}\n')
    ish_new = '\t\tishaanMode.SetActive(value: true);\n\t\tcollIshaan.SetActive(value: true);\n'
    ish_cnt = mms2.count(ish_old)
    mms2 = mms2.replace(ish_old, ish_new)
    if mms2 != mms:
        write_text(mms_path, mms2)
    log('patched MainMenuScript menu locks: removed=%d ishaanAlways=%d' % (lock_cnt, ish_cnt))
    if lock_cnt != 1 or ish_cnt != 1:
        log('WARNING MainMenuScript menu lock pattern mismatch: lock=%d ishaan=%d' % (lock_cnt, ish_cnt))
else:
    log('WARNING MainMenuScript.cs missing')

# ItemManager.UpdateItemSelection is private in Extra; the mobile HUD slot
# buttons call it after setting itemSelected.
im_path = os.path.join(asm_cs, 'ItemManager.cs')
im_src = read_text(im_path)
if im_src and 'private void UpdateItemSelection()' in im_src:
    write_text(im_path, im_src.replace('private void UpdateItemSelection()', 'public void UpdateItemSelection()', 1))
    log('patched ItemManager.UpdateItemSelection -> public')
else:
    log('WARNING ItemManager.UpdateItemSelection pattern missing')

# GameControllerScript.UpdateNotebookCount: PosterRoom has no
# NoteBookChangeScript, which threw a NullReferenceException in StartGame().
gc_path = os.path.join(asm_cs, 'GameControllerScript.cs')
gc_src = read_text(gc_path)
old_nb = """\tpublic void UpdateNotebookCount()
\t{
\t\tif (PlayerPrefs.GetFloat("blind") == 1f)
\t\t{
\t\t\tnotebookCount.gameObject.SetActive(value: false);
\t\t}
\t\tif (!finaleMode)
\t\t{
\t\t\tif (mode != "endless")
\t\t\t{
\t\t\t\tnotebookCount.text = notebooks + "/" + notebooksToCollect;
\t\t\t\tNoteBookChangeScript.current.UpdateSlider(notebooks, notebooksToCollect);
\t\t\t}
\t\t\telse
\t\t\t{
\t\t\t\tnotebookCount.text = notebooks.ToString();
\t\t\t\tNoteBookChangeScript.current.UpdateSliderEndless(notebooks);
\t\t\t}
\t\t\tnbLabel.text = "Notebooks";
\t\t}
\t\telse
\t\t{
\t\t\tnbLabel.text = "Exits";
\t\t\tnotebookCount.text = exitsReached + "/4";
\t\t}
\t}"""
new_nb = """\tpublic void UpdateNotebookCount()
\t{
\t\tif (PlayerPrefs.GetFloat("blind") == 1f && notebookCount != null)
\t\t{
\t\t\tnotebookCount.gameObject.SetActive(value: false);
\t\t}
\t\tif (!finaleMode)
\t\t{
\t\t\tif (notebookCount != null)
\t\t\t{
\t\t\t\tif (mode != "endless") notebookCount.text = notebooks + "/" + notebooksToCollect;
\t\t\t\telse notebookCount.text = notebooks.ToString();
\t\t\t}
\t\t\tif (NoteBookChangeScript.current != null)
\t\t\t{
\t\t\t\tif (mode != "endless") NoteBookChangeScript.current.UpdateSlider(notebooks, notebooksToCollect);
\t\t\t\telse NoteBookChangeScript.current.UpdateSliderEndless(notebooks);
\t\t\t}
\t\t\tif (nbLabel != null) nbLabel.text = "Notebooks";
\t\t}
\t\telse
\t\t{
\t\t\tif (nbLabel != null) nbLabel.text = "Exits";
\t\t\tif (notebookCount != null) notebookCount.text = exitsReached + "/4";
\t\t}
\t}"""
if gc_src and old_nb in gc_src:
    write_text(gc_path, gc_src.replace(old_nb, new_nb, 1))
    log('patched GameControllerScript.UpdateNotebookCount null guards')
else:
    log('WARNING GameControllerScript.UpdateNotebookCount pattern missing')

# CameraScript: the look-behind branch reuses the "Jump" action in Extra;
# route it through the dedicated "Look Behind" action so it no longer triggers
# whenever the touch Jump button is tapped.
cam_path = os.path.join(asm_cs, 'CameraScript.cs')
cam_src = read_text(cam_path)
cam_old = 'if (RaldiInputManager.current.GetAction("Jump") && !preventBackLooking && !canJump)'
cam_new = 'if (RaldiInputManager.current.GetAction("Look Behind") && !preventBackLooking && !canJump)'
if cam_src and cam_old in cam_src:
    write_text(cam_path, cam_src.replace(cam_old, cam_new, 1))
    log('patched CameraScript look-behind action')
else:
    log('WARNING CameraScript look-behind pattern missing')

# ------------------------------------------ hot per-frame FindObjectOfType patches
# Cache the 300+ per-frame FindObjectOfType<PlayerStats/PlayerScript/
# GameControllerScript>() calls across the whole game assembly. Runs after
# MainMenuScript is patched and before the GUID rewrite.
fast_find_re = re.compile(
    r'(?:UnityEngine\.)?Object\.FindObjectOfType<(PlayerStats|PlayerScript|GameControllerScript)>\(\)')
FAST_FIND_MAP = {
    'PlayerStats': 'CrackHouseFastFind.CachedPlayerStats()',
    'PlayerScript': 'CrackHouseFastFind.Player()',
    'GameControllerScript': 'CrackHouseFastFind.CachedGameController()',
}
ff_counts = {'PlayerStats': 0, 'PlayerScript': 0, 'GameControllerScript': 0}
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
log('cached hot FindObjectOfType calls: %d in %d files %s' % (ff_total, ff_files, ff_counts))
if ff_total == 0:
    log('WARNING hot FindObjectOfType patch matched nothing')

# ------------------------------------------ mobile native library stubs
# The Android APK has no native Windows / FluidSynth libraries. Calling any
# of their P/Invoke methods threw DllNotFoundException from Update()/MIDI
# code. Replace every DllImport in the kept scripts with a managed no-op so
# public APIs and scene serialization stay intact.
DLL_METHOD_RE = re.compile(
    r'\[DllImport\([^\]]*\)\]\s*'
    r'(?P<attrs>(?:\[[^\]]*\]\s*)*)'
    r'(?P<mods>(?:(?:public|private|internal|protected|static|extern|new|unsafe)\s+)+)'
    r'(?P<ret>[A-Za-z_][\w.<>,\[\]?]*)\s+'
    r'(?P<name>[A-Za-z_]\w*)\s*\((?P<params>[^;{}]*?)\)\s*;',
    re.S)

PARAM_ATTR_RE = re.compile(r'^(?:\[[^\]]*\]\s*)+')


def split_params(params):
    tokens = []
    cur = []
    depth = 0
    for ch in params:
        if ch in '<[(':
            depth += 1
        elif ch in '>])':
            depth = max(0, depth - 1)
        if ch == ',' and depth == 0:
            tokens.append(''.join(cur))
            cur = []
        else:
            cur.append(ch)
    if ''.join(cur).strip():
        tokens.append(''.join(cur))
    return tokens


def parse_out_params(params):
    outs = []
    for raw in split_params(params):
        p = PARAM_ATTR_RE.sub('', raw.strip()).strip()
        if not p:
            continue
        mod = ''
        m = re.match(r'^(out|ref|in|params)\s+(.*)$', p, re.S)
        if m:
            mod = m.group(1)
            p = PARAM_ATTR_RE.sub('', m.group(2).strip()).strip()
        p = p.split('=', 1)[0].strip()
        if mod != 'out':
            continue
        parts = p.split()
        if len(parts) < 2:
            continue
        name = parts[-1]
        typ = ' '.join(parts[:-1])
        if re.match(r'^[A-Za-z_]\w*$', name) and typ:
            outs.append((typ, name))
    return outs


def native_stub(m):
    mods = [x for x in m.group('mods').split() if x != 'extern']
    if not any(x in ('public', 'private', 'internal', 'protected') for x in mods):
        mods.insert(0, 'private')
    ret = m.group('ret')
    name = m.group('name')
    params = re.sub(r'\s+', ' ', m.group('params').strip())
    body = []
    for typ, pname in parse_out_params(params):
        body.append('%s = default(%s);' % (pname, typ))
    if ret != 'void':
        body.append('return default(%s);' % ret)
    body_txt = (' ' + ' '.join(body) + ' ') if body else ''
    return '%s %s %s(%s) {%s}' % (' '.join(mods), ret, name, params, body_txt)


native_counts = {}
native_left = 0
for d in sorted(KEEP_DIRS):
    base = os.path.join(SCRIPTS, d)
    if not os.path.isdir(base):
        continue
    for p in iter_files(base, {'.cs'}):
        if d == 'Assembly-CSharp' and (os.sep + 'Rewired' + os.sep) in p:
            continue
        s = read_text(p)
        if not s or 'DllImport' not in s:
            continue
        ns, n = DLL_METHOD_RE.subn(native_stub, s)
        if n:
            write_text(p, ns)
            native_counts[os.path.relpath(p, SCRIPTS)] = n
        left = ns.count('DllImport')
        if left:
            native_left += left
            log('WARNING DllImport left in', os.path.relpath(p, SCRIPTS), left)
fp_base = os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass')
if os.path.isdir(fp_base):
    for p in iter_files(fp_base, {'.cs'}):
        if (os.sep + 'Discord' + os.sep) in p:
            continue
        s = read_text(p)
        if not s or 'DllImport' not in s:
            continue
        ns, n = DLL_METHOD_RE.subn(native_stub, s)
        if n:
            write_text(p, ns)
            native_counts[os.path.relpath(p, ASSETS)] = n
        native_left += ns.count('DllImport')
log('patched native DllImport stubs: %d methods in %d files (DllImport left=%d)' % (
    sum(native_counts.values()), len(native_counts), native_left))
for k in sorted(native_counts):
    log('   native stub', k, native_counts[k])
if native_left:
    log('WARNING native DllImport stubs incomplete')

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
menu_scene_path = os.path.join(ASSETS, 'Scenes', 'Menus', 'MainMenu.unity')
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
    log('WARNING Scenes/Menus/MainMenu.unity missing')

# ----------------------------- decompiler artifact cleanup (C# compile fixes)
attr_re = re.compile(
    r'\[(?:(?:return|field|param|method):\s*)?(?:global::)?(?:System\.Runtime\.CompilerServices\.)?Nullable(?:Context)?(?:Attribute)?\([^)]*\)\]\s*'
    r'|\[(?:(?:return|field|param|method):\s*)?(?:global::)?(?:System\.Diagnostics\.CodeAnalysis\.)?(?:MaybeNull|NotNull|AllowNull|DisallowNull|'
    r'MaybeNullWhen|NotNullWhen|MemberNotNull|MemberNotNullWhen|NotNullIfNotNull)(?:Attribute)?(?:\([^)]*\))?\]\s*')
ref_re = re.compile(r'ref readonly ([A-Za-z_][\w.<>,\[\]\s]*?) (\w+) = ref ([^;]+);')
artifact_files = 0
artifact_changes = 0
artifact_bases = [os.path.join(SCRIPTS, d) for d in sorted(KEEP_DIRS)]
artifact_bases.append(os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass'))
artifact_paths = []
for _base in artifact_bases:
    if os.path.isdir(_base):
        artifact_paths.extend(iter_files(_base, {'.cs'}))
for p in artifact_paths:
    if (os.sep + 'Rewired' + os.sep) in p or (os.sep + 'Discord' + os.sep) in p:
        continue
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

# -------------------- fix duplicate scene GUIDs + disable post-processing
# Extra's export gave 7 map scenes the same GUID; Unity keeps only one in the
# build settings and scene loads resolve to the wrong scene. Keep School's
# GUID (OcclusionCullingData references it) and give the other six unique IDs.
SCHOOL_SCENE = 'Assets/Scenes/Maps/School.unity'
scene_dir = os.path.join(ASSETS, 'Scenes')
scene_metas = {}
for p in iter_files(scene_dir, {'.unity'}):
    rel = os.path.relpath(p, PROJ).replace(os.sep, '/')
    g = read_guid(p + '.meta')
    if g:
        scene_metas[rel] = g
by_guid = {}
for rel, g in scene_metas.items():
    by_guid.setdefault(g, []).append(rel)
all_guids = set()
for p in iter_files(ASSETS, {'.meta'}):
    g = read_guid(p)
    if g:
        all_guids.add(g)
scene_remap = {}
for g, paths in by_guid.items():
    if len(paths) < 2:
        continue
    paths.sort()
    keeper = SCHOOL_SCENE if SCHOOL_SCENE in paths else paths[0]
    for rel in paths:
        if rel == keeper:
            continue
        seed = 'crackhouse-extra-scene:' + rel
        n = 0
        while True:
            ng = hashlib.md5((seed + ('' if n == 0 else ':%d' % n)).encode('utf-8')).hexdigest()
            if ng not in all_guids:
                break
            n += 1
        all_guids.add(ng)
        meta_path = os.path.join(PROJ, rel) + '.meta'
        ms = read_text(meta_path)
        ms2, cnt = re.subn(r'(?m)^(guid: )[0-9a-f]{32}(\s*)$', r'\g<1>' + ng + r'\g<2>', ms, count=1)
        if cnt:
            write_text(meta_path, ms2)
        scene_remap[rel] = (g, ng)
        log('scene GUID fixed:', rel, g, '->', ng)
ebs_path = os.path.join(PROJ, 'ProjectSettings', 'EditorBuildSettings.asset')
ebs = read_text(ebs_path)
ebs_fixed = 0
for rel, (old_g, ng) in sorted(scene_remap.items()):
    pat = re.compile(r'(- enabled: \d+\r?\n\s+path: ' + re.escape(rel) + r'\r?\n\s+guid: )[0-9a-f]{32}')
    ebs, c = pat.subn(lambda m: m.group(1) + ng, ebs, count=1)
    ebs_fixed += c
if ebs_fixed:
    write_text(ebs_path, ebs)
log('EditorBuildSettings scene GUIDs fixed: %d (remapped %d scenes)' % (ebs_fixed, len(scene_remap)))
if len(scene_remap) != 6 or ebs_fixed != len(scene_remap):
    log('WARNING scene GUID fix expected 6 scenes, got remap=%d build=%d' % (len(scene_remap), ebs_fixed))
seen_ebs = {}
for m in re.finditer(r'- enabled: (\d+)\r?\n\s+path: ([^\r\n]+)\r?\n\s+guid: ([0-9a-f]{32})', ebs):
    en, sp, sg = m.group(1), m.group(2), m.group(3)
    if en == '1':
        seen_ebs[sp] = sg
        expected = scene_remap[sp][1] if sp in scene_remap else scene_metas.get(sp)
        if expected and sg != expected:
            log('WARNING build scene guid mismatch:', sp)
ebs_guids = list(seen_ebs.values())
if len(set(ebs_guids)) != len(ebs_guids):
    log('WARNING duplicate GUIDs remain in EditorBuildSettings')
log('build scenes enabled=%d unique_guids=%d' % (len(seen_ebs), len(set(ebs_guids))))

# Disable PostProcessLayer / PostProcessVolume components before the stub
# GUIDs are rewritten to the real postprocessing package scripts; they cost
# frame time on mobile and the runtime guard also disables them by type.
PP_STUB_GUIDS = (
    '41ae6368cbe58642d8713a3fb52a4b98',  # PostProcessLayer stub
    '50625ba11f2fcffd56101e6d8e374fdb',  # PostProcessVolume stub
)
pp_blocks = 0
pp_files = 0
for p in iter_files(ASSETS, {'.unity', '.prefab'}):
    s = read_text(p)
    if not s or not any(g in s for g in PP_STUB_GUIDS):
        continue
    parts = re.split(r'(?m)(?=^--- !u!)', s)
    changed = 0
    for i, part in enumerate(parts):
        if 'm_Script:' not in part:
            continue
        if not any(('guid: ' + g) in part for g in PP_STUB_GUIDS):
            continue
        np, c = re.subn(r'(?m)^  m_Enabled: 1(\r?)$', r'  m_Enabled: 0\1', part, count=1)
        if c:
            parts[i] = np
            changed += c
    if changed:
        write_text(p, ''.join(parts))
        pp_blocks += changed
        pp_files += 1
log('post-processing components disabled in YAML: %d blocks in %d files' % (pp_blocks, pp_files))
if pp_blocks == 0:
    log('WARNING PostProcess disable matched nothing')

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

# CanvasScaler: keep the original scene settings (match-width / expand) so the
# 4:3 menus stay laid out exactly as authored and the offscreen Transition
# panel never covers the main menu buttons. The runtime UI camera fills the
# whole screen (no 4:3 letterbox).
log('CanvasScaler: original scene settings kept (no match-height rewrite)')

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
    transparent = True
    if name == 'BaldiEnviroShader':
        transparent = False
    elif name == 'BaldiEnviroShaderTransparent':
        transparent = True
    elif 'transparent' not in name.lower() and 'spriteoutline' not in os.path.basename(p).lower():
        transparent = True
    write_text(p, make_fallback_shader(name, transparent))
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
fp_discord = os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass', 'Discord')
if os.path.isdir(fp_discord):
    rm_path(fp_discord)
    rm_path(fp_discord + '.meta')
    log('deleted firstpass Discord folder only')
debugui_deleted = 0
for dd in (os.path.join(ASSETS, 'Resources'), os.path.join(ASSETS, 'GameObject')):
    if not os.path.isdir(dd):
        continue
    for f in sorted(os.listdir(dd)):
        if f.startswith('DebugUI') and f.endswith('.prefab'):
            rm_path(os.path.join(dd, f))
            rm_path(os.path.join(dd, f) + '.meta')
            debugui_deleted += 1
log('deleted stub dirs:', len(stub_dirs), '+ firstpass Discord; DebugUI prefabs deleted:', debugui_deleted)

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
    log('patched ProjectSettings (cursor + splash draw mode + runInBackground + Android static batching=%s)' % batch_patched)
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

# ------------------------------------------------ Android texture compression (ASTC 6x6)
# Full-resolution textures are kept (max 2048), but Android uses ASTC_RGBA_6x6
# (3.56 bpp instead of 32 bpp RGBA). This cuts texture memory and asset size by
# ~8x: School/PosterRoom no longer OOM on load, loading is much faster and
# texture bandwidth (School FPS) drops dramatically.
def patch_texture_meta_astc():
    import glob
    metas = []
    for root, dirs, files in os.walk(ASSETS):
        for f in files:
            if f.lower().endswith('.meta'):
                mp = os.path.join(root, f)
                t = read_text(mp)
                if 'TextureImporter:' in t and 'platformSettings:' in t:
                    metas.append((mp, t))
    changed = 0
    already = 0
    android_block = (
        '  - serializedVersion: 3\n'
        '    buildTarget: Android\n'
        '    maxTextureSize: 2048\n'
        '    resizeAlgorithm: 0\n'
        '    textureFormat: 56\n'
        '    textureCompression: 2\n'
        '    compressionQuality: 50\n'
        '    crunchedCompression: 0\n'
        '    allowsAlphaSplitting: 0\n'
        '    overridden: 1\n'
        '    androidETC2FallbackOverride: 0\n'
        '    forceMaximumCompressionQuality_BC6H_BC7: 0\n')
    for mp, t in metas:
        if 'buildTarget: Android' in t:
            t2 = re.sub(r'(    buildTarget: Android\r?\n(?:    [^\r\n]*\r?\n)*?    textureFormat: )-?\d+', r'\g<1>56', t, count=1)
            if t2 != t:
                write_text(mp, t2)
                changed += 1
            else:
                already += 1
            continue
        # Insert Android entry right before spriteSheet: (end of platformSettings list)
        idx = t.find('  platformSettings:')
        sp = t.find('  spriteSheet:', idx)
        if idx < 0 or sp < 0:
            continue
        # detect line ending
        nl = '\r\n' if '\r\n' in t else '\n'
        blk = android_block if nl == '\n' else android_block.replace('\n', '\r\n')
        t2 = t[:sp] + blk + t[sp:]
        write_text(mp, t2)
        changed += 1
    log('Android ASTC texture metas: patched=%d already=%d total=%d' % (changed, already, len(metas)))

patch_texture_meta_astc()

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'CrackHouseExtraBuild.cs'), os.path.join(editor_dir, 'CrackHouseExtraBuild.cs'))
log('copied CrackHouseExtraBuild.cs -> Assets/Editor/CrackHouseExtraBuild.cs')

# ------------------------------------------------ School static batching
def patch_school_static_batching():
    scene_path = os.path.join(ASSETS, 'Scenes', 'Maps', 'School.unity')
    s = read_text(scene_path)
    if not s:
        log('WARNING School.unity missing for static batching')
        return
    hdr_re = re.compile(r'^--- !u!(\d+) &(-?\d+)\r?\n', re.M)
    hdrs = [(m.start(), m.group(1), m.group(2)) for m in hdr_re.finditer(s)]
    if not hdrs:
        log('WARNING School.unity unparsable for static batching')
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
        if root_name(go) not in ('Enviorment', 'Environment'):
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
    log('School static batching: marked %d of %d active Environment mesh renderers' % (count, len(renderer_gos)))

patch_school_static_batching()

# LoadingTips.txt lives in StreamingAssets (inside the APK jar on Android);
# File.ReadAllText throws there. Copy it to Resources so the overlay
# LoadingScreenTips can read it with Resources.Load<TextAsset>.
tips_src = os.path.join(PROJ, 'Assets', 'StreamingAssets', 'LoadingTips.txt')
if os.path.isfile(tips_src):
    tips_dir = os.path.join(ASSETS, 'Resources')
    os.makedirs(tips_dir, exist_ok=True)
    shutil.copyfile(tips_src, os.path.join(tips_dir, 'LoadingTips.txt'))
    log('copied LoadingTips.txt -> Assets/Resources/LoadingTips.txt')
else:
    log('WARNING StreamingAssets/LoadingTips.txt missing')

# ------------------------------------------------ overlay
ov = os.path.join(HERE, 'overlay_extra')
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
