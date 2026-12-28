#!/usr/bin/env python3
"""Merge ILSpy-decompiled Assembly-CSharp sources over the AssetRipper stub
export, preserving stub file paths so .meta GUIDs and scene references stay."""
import os
import re
import shutil
import sys
import zipfile

EXP = os.path.abspath(sys.argv[1])
DEC = os.path.abspath(sys.argv[2])
OUT_SCRIPTS = os.path.abspath(sys.argv[3])
OUT_DECOMP = os.path.abspath(sys.argv[4])

STUB_DIR = os.path.join(EXP, 'Assets', 'Scripts', 'Assembly-CSharp')


def read(p):
    try:
        with open(p, 'r', encoding='utf-8', errors='replace') as f:
            return f.read()
    except Exception:
        return ''


def namespace_of(s):
    m = re.search(r'(?m)^\s*namespace\s+([A-Za-z_][\w.]*)', s)
    return m.group(1) if m else ''


TYPE_RE = re.compile(r'\b(?:class|struct|interface|enum)\s+([A-Za-z_]\w*)')


def types_of(s):
    out = []
    for m in TYPE_RE.finditer(s):
        t = m.group(1)
        if t not in out:
            out.append(t)
    return out


decomp = []
for root, dirs, files in os.walk(DEC):
    dirs[:] = [d for d in dirs if d not in ('obj', 'bin', '.git')]
    for f in files:
        if not f.endswith('.cs'):
            continue
        if f == 'AssemblyInfo.cs' or f.endswith('.AssemblyInfo.cs'):
            continue
        p = os.path.join(root, f)
        s = read(p)
        ns = namespace_of(s)
        ts = types_of(s)
        stem = f[:-3]
        if re.match(r'^.+\.\d+$', stem) or stem.startswith('<'):
            continue
        decomp.append({'p': p, 'rel': os.path.relpath(p, DEC), 'ns': ns,
                       'types': ts, 'stem': stem, 'primary': ts[0] if ts else stem})

by_ns_type = {}
by_type = {}
for d in decomp:
    for t in [d['primary'], d['stem']] + d['types']:
        by_ns_type.setdefault((d['ns'], t), d)
        by_type.setdefault(t, []).append(d)

matched = 0
missing = []
used = set()
script_entries = {}
for root, dirs, files in os.walk(STUB_DIR):
    for f in sorted(files):
        if not f.endswith('.cs'):
            continue
        p = os.path.join(root, f)
        rel = os.path.relpath(p, STUB_DIR)
        if f == 'AssemblyInfo.cs':
            continue
        s = read(p)
        ns = namespace_of(s)
        ts = types_of(s)
        stem = f[:-3]
        cand = None
        for key in [(ns, stem)] + [(ns, t) for t in ts] + [('', stem)] + [('', t) for t in ts]:
            if key in by_ns_type:
                d = by_ns_type[key]
                if key[0] in ('', ns) or d['ns'] == ns:
                    cand = d
                    break
        if cand is None and len(by_type.get(stem, [])) == 1:
            cand = by_type[stem][0]
        if cand is None:
            for t in [stem] + ts:
                lst = by_type.get(t, [])
                if len(lst) == 1:
                    cand = lst[0]
                    break
        if cand is None:
            missing.append(rel)
            continue
        content = read(cand['p'])
        script_entries['Assets/Scripts/Assembly-CSharp/' + rel.replace(os.sep, '/')] = content
        used.add(cand['p'])
        matched += 1
        print('[merge]', rel, '<-', cand['rel'], '(%d bytes)' % len(content))

print('[merge] matched=%d missing=%d decomp_files=%d' % (matched, len(missing), len(decomp)))
for m in missing:
    print('[merge] MISSING', m)
unused = [d['rel'] for d in decomp if d['p'] not in used]
print('[merge] unused decomp files:', len(unused))
for u in unused[:60]:
    print('[merge] UNUSED', u)

with zipfile.ZipFile(OUT_SCRIPTS, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for rel, content in sorted(script_entries.items()):
        z.writestr(rel, content)
print('wrote', OUT_SCRIPTS, os.path.getsize(OUT_SCRIPTS))

with zipfile.ZipFile(OUT_DECOMP, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for d in decomp:
        z.write(d['p'], d['rel'].replace(os.sep, '/'))
print('wrote', OUT_DECOMP, os.path.getsize(OUT_DECOMP))
