#!/usr/bin/env python3
"""Prepare the AssetRipper BloxyB Lapping School export for Unity 2022.3.
Swaps stub package scripts/shaders for real Unity packages, patches custom
shaders for built-in RP, fixes duplicate scene GUIDs, strips Discord SDK."""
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
    'DOTween',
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
pkg_meta = {}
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

# Prune package Tests/Samples folders and any remaining NUnit test sources;
# they are compiled when packages are embedded and fail without test-framework.
pruned = 0
for n, info in pkg_meta.items():
    base = info['dir']
    for root, dirs, files in os.walk(base, topdown=True):
        for dn in list(dirs):
            dl = dn.lower()
            if (dn in ('Samples~', 'Documentation~')
                    or dl in ('test', 'tests')
                    or dl.endswith('.test') or dl.endswith('.tests')
                    or dl.endswith('tests')):
                rm_path(os.path.join(root, dn))
                rm_path(os.path.join(root, dn) + '.meta')
                dirs.remove(dn)
                pruned += 1
    for root, dirs, files in os.walk(base):
        for fn in files:
            if not fn.endswith('.cs'):
                continue
            p = os.path.join(root, fn)
            s = read_text(p)
            if (re.search(r'^\s*using\s+(?:NUnit|UnityEngine\.TestTools|UnityEditor\.TestTools|NUnit\.Framework)', s, re.M)
                    or 'UnityTestAttribute' in s):
                rm_path(p)
                rm_path(p + '.meta')
                pruned += 1
log('pruned package test dirs/files:', pruned)

# ------------------------------------------------------- real script types
real_strong = {}
real_weak = {}
real_type_unique = {}
real_type_files = {}

for name, info in pkg_meta.items():
    base = info['dir']
    for root, dirs, files in os.walk(base):
        dirs[:] = [d for d in dirs if d not in ('Samples~', 'Tests', 'Documentation~')]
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
                real_type_files.setdefault(t, []).append(p)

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
            decl = set(re.findall(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)', s))
            new = real_strong.get((ns, stem)) or real_weak.get((ns, stem))
            if not new:
                for t in [stem] + sorted(decl):
                    new = new or real_weak.get((ns, t))
            if not new and ns:
                m2 = re.match(r'(.+)\.([^.]+)$', ns)
                if m2:
                    new = real_strong.get((m2.group(1), stem)) or real_weak.get((m2.group(1), stem))
            if not new:
                for t in [stem] + sorted(decl):
                    cand = real_type_unique.get(t)
                    if cand and len(cand) == 1:
                        new = next(iter(cand))
                        break
            if new:
                if new != old:
                    guid_map[old] = new
            else:
                unmapped_pkg_stubs.append((old, d, ns, stem, sorted(decl)))

log('package stub scripts mapped=%d unmapped=%d' % (len(guid_map), len(unmapped_pkg_stubs)))
for u in unmapped_pkg_stubs[:60]:
    log('   UNMAPPED stub', u[1], u[2], u[3], u[4])

# --------------------------------------------------------------- shaders
# Replace the three custom built-in-RP gameplay shaders with working versions,
# keeping the export file + meta so material GUID references stay valid.
CUSTOM_HEADS = {
    'Custom/VertexShader_Plane': 'Custom_VertexShader_Plane.shader',
    'Custom/TransparentVertexShader': 'Custom_TransparentVertexShader.shader',
    'UI/WaveThingy': 'UI_WaveThingy.shader',
}
custom_dir = os.path.join(HERE, 'custom_shaders')
custom_done = 0
for root, dirs, files in os.walk(ASSETS):
    if os.path.abspath(root).startswith(os.path.abspath(os.path.join(ASSETS, 'Resources', 'shaders'))):
        continue
    for f in files:
        if not f.endswith('.shader'):
            continue
        p = os.path.join(root, f)
        s = read_text(p)
        m = re.search(r'Shader\s+"([^"]+)"', s)
        if not m:
            continue
        rel = CUSTOM_HEADS.get(m.group(1))
        if rel and os.path.isfile(os.path.join(custom_dir, rel)):
            shutil.copyfile(os.path.join(custom_dir, rel), p)
            custom_done += 1
            log('custom shader replaced:', m.group(1), '->', os.path.relpath(p, PROJ))
log('custom shaders replaced:', custom_done)

# Copy real TMP 3.0.6 shaders/includes over the exported dummy TMP shaders
TMP_DIR = os.path.join(ASSETS, 'Resources', 'shaders')
tmp_src = os.path.join(HERE, 'shaders')
os.makedirs(TMP_DIR, exist_ok=True)
tmp_copied = 0
if os.path.isdir(tmp_src):
    for f in sorted(os.listdir(tmp_src)):
        if f.startswith('tmp_') or f.startswith('TMPro'):
            shutil.copyfile(os.path.join(tmp_src, f), os.path.join(TMP_DIR, f))
            tmp_copied += 1
log('copied TMP shaders/includes:', tmp_copied)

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

unmapped_used = []
for old, d, ns, stem, decl in unmapped_pkg_stubs:
    if old in script_ref_used:
        unmapped_used.append((d, ns, stem))
if unmapped_used:
    log('WARNING: referenced package stubs without real match:', len(unmapped_used))
    for x in unmapped_used[:80]:
        log('   UNMAPPED-USED', x)
else:
    log('all referenced deleted-package stub scripts were mapped')

# ------------------------------------------------ delete dead stub dirs
for d, full in stub_dirs:
    rm_path(full)
    rm_path(full + '.meta')
log('deleted stub dirs:', len(stub_dirs), [d for d, _ in stub_dirs])

# firstpass: drop Discord SDK + DG Tween module stubs (DOTween core is stub),
# keep Discord_Control.cs as inert no-op so scene references stay valid.
FP_DIR = os.path.join(ASSETS, 'Plugins', 'Assembly-CSharp-firstpass')
if os.path.isdir(FP_DIR):
    for sub in ('Discord', 'DG'):
        p = os.path.join(FP_DIR, sub)
        if os.path.isdir(p):
            rm_path(p)
            rm_path(p + '.meta')
            log('removed firstpass dir', sub)
    dc = os.path.join(FP_DIR, 'Discord_Control.cs')
    if os.path.isfile(dc):
        write_text(dc, '''using UnityEngine;

public class Discord_Control : MonoBehaviour
{
    public string StateStatus;

    private void Start()
    {
    }

    private void OnDisable()
    {
    }

    public void changeActivity()
    {
    }

    private void Update()
    {
    }
}
''')
        log('stubbed Discord_Control.cs')

# delete duplicate AssemblyInfo.cs everywhhere in Assets
removed_ai = 0
for root, dirs, files in os.walk(ASSETS):
    for f in list(files):
        if f == 'AssemblyInfo.cs':
            rm_path(os.path.join(root, f))
            rm_path(os.path.join(root, f) + '.meta')
            removed_ai += 1
log('removed AssemblyInfo.cs:', removed_ai)

# ------------------------------------------------ case-only filename collisions
# Unity warns about assets that differ only by letter case and can drop one of
# them (Fence/fence, Concrete/concrete, Idle/idle). Rename the lower-case twin
# while keeping its .meta, so the GUID references stay valid.
for sub, upper_name, lower_name in (
        ('AnimationClip', 'Idle.anim', 'idle.anim'),
        ('Material', 'Concrete.mat', 'concrete.mat'),
        ('Material', 'Fence.mat', 'fence.mat')):
    pa = os.path.join(ASSETS, sub, upper_name)
    pb = os.path.join(ASSETS, sub, lower_name)
    if os.path.isfile(pa) and os.path.isfile(pb):
        stem, ext = os.path.splitext(lower_name)
        nb = os.path.join(ASSETS, sub, stem + '_alt' + ext)
        k = 1
        while os.path.exists(nb):
            k += 1
            nb = os.path.join(ASSETS, sub, stem + '_alt%d%s' % (k, ext))
        os.replace(pb, nb)
        if os.path.isfile(pb + '.meta'):
            os.replace(pb + '.meta', nb + '.meta')
        log('renamed case-collision asset', lower_name, '->', os.path.basename(nb))

# ------------------------------------------------ unique scene GUIDs
# Six map scenes share one GUID; give each its own and keep
# LightingData.asset + EditorBuildSettings pointing at the right meta.
scene_dir = os.path.join(ASSETS, 'Scene', 'Scenes')
fix_order = ['LappingSchool', 'SchoolHouse', 'Blox', 'PublicDemo', 'War', 'AntiCheat']
KEEP_SCENE = 'LappingSchool'
orig_guid = None
lp_meta = os.path.join(scene_dir, 'maps', KEEP_SCENE + '.unity.meta')
if os.path.isfile(lp_meta):
    orig_guid = read_guid(lp_meta)
log('LappingSchool original scene guid:', orig_guid)
scene_guid_updates = {}
if orig_guid:
    for name in fix_order:
        if name == KEEP_SCENE:
            continue
        sp = os.path.join(scene_dir, 'maps', name + '.unity')
        if not os.path.isfile(sp):
            log('missing scene', sp)
            continue
        newg = hashlib.md5(('bloxy-scene-' + name).encode()).hexdigest()
        mp = sp + '.meta'
        ms = read_text(mp)
        ms2, n = re.subn(r'(?m)^guid: [0-9a-f]{32}\s*$', 'guid: ' + newg, ms)
        write_text(mp, ms2)
        # scene folder LightingData / occlusion
        ldata = os.path.join(scene_dir, 'maps', name, 'LightingData.asset')
        if os.path.isfile(ldata):
            ls = read_text(ldata)
            write_text(ldata, ls.replace(orig_guid, newg))
        scene_guid_updates[('Assets/Scene/Scenes/maps/' + name + '.unity')] = newg
        log('scene guid', name, '->', newg, 'meta_replaced', n)
# EditorBuildSettings
ebs = os.path.join(PROJ, 'ProjectSettings', 'EditorBuildSettings.asset')
es = read_text(ebs)
changed = 0
lines = es.splitlines(keepends=True)
cur_path = None
out = []
for ln in lines:
    m = re.match(r'^(\s*path:\s*)(\S+)\s*$', ln)
    if m:
        cur_path = m.group(2)
    m = re.match(r'^(\s*guid:\s*)([0-9a-f]{32})(\s*)$', ln)
    if m and cur_path in scene_guid_updates:
        ln = m.group(1) + scene_guid_updates[cur_path] + m.group(3)
        changed += 1
    out.append(ln)
write_text(ebs, ''.join(out))
log('EditorBuildSettings scene guid lines updated:', changed)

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
    log('defaultCursor line not found (ok if absent)')
# make sure Input System "Both" is set
nps = re.sub(r'(?m)^  activeInputHandler: \d+$', '  activeInputHandler: 2', read_text(ps_path))
write_text(ps_path, nps)

# ------------------------------------------------ builder script
editor_dir = os.path.join(ASSETS, 'Editor')
os.makedirs(editor_dir, exist_ok=True)
shutil.copyfile(os.path.join(HERE, 'BloxyBuild.cs'), os.path.join(editor_dir, 'BloxyBuild.cs'))
log('copied BloxyBuild.cs -> Assets/Editor/BloxyBuild.cs')

# ------------------------------------------------ CF2 bundle
# Control Freak 2 plugin + CF2-Rig prefab/textures are shipped as a small
# tarball so the Bloxy branch stays compact; extract before overlay copy.
cf2_bundle = os.path.join(HERE, 'bloxy_cf2.tar.gz')
if os.path.isfile(cf2_bundle):
    with tarfile.open(cf2_bundle, 'r:gz') as tf:
        tf.extractall(PROJ)
    log('extracted CF2 bundle:', cf2_bundle)
else:
    log('WARNING: CF2 bundle missing:', cf2_bundle)

# ------------------------------------------------ disable legacy mobile UI
# The exported scenes still contain the old SimpleTouch/ProTouch canvas
# hierarchy; CF2 replaces it completely, so keep it inactive from the start
# instead of letting it flash/draw under the new controls.
legacy_mobile_disabled = 0
go_block_re = re.compile(r'(--- !u!1 &-?\d+\nGameObject:\n.*?)(?=\n--- !u!|\Z)', re.S)
for scene_path in iter_files(os.path.join(ASSETS, 'Scene'), {'.unity'}):
    scene_text = read_text(scene_path)
    if 'm_Name: MobileControls' not in scene_text:
        continue

    def _disable_mobile_block(m):
        block = m.group(1)
        if re.search(r'(?m)^  m_Name: MobileControls\s*$', block):
            return re.sub(r'(?m)^  m_IsActive: 1\s*$', '  m_IsActive: 0', block)
        return block

    new_scene = go_block_re.sub(_disable_mobile_block, scene_text)
    if new_scene != scene_text:
        write_text(scene_path, new_scene)
        legacy_mobile_disabled += 1
log('scenes with legacy MobileControls disabled:', legacy_mobile_disabled)

# ------------------------------------------------ overlay
ov = os.path.join(HERE, 'overlay_bloxy')
ov_count = 0
if os.path.isdir(ov):
    for root, dirs, files in os.walk(ov):
        rel = os.path.relpath(root, ov)
        os.makedirs(os.path.join(PROJ, rel), exist_ok=True)
        for f in files:
            src = os.path.join(root, f)
            dst = os.path.join(PROJ, rel, f)
            shutil.copyfile(src, dst)
            ov_count += 1
log('overlay files copied:', ov_count)

log('=== PREPARE DONE ===')
