#!/usr/bin/env python3
"""Download pinned Unity registry packages (plus transitive deps) into OUT/<name>."""
import json
import os
import re
import shutil
import sys
import tarfile
import time
import urllib.request
from collections import deque

REG = 'https://packages.unity.com'
UA = 'curl/8'
OUT = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else 'pkgcache')

# Packages needed by the exported Daldi project. Transitive deps are resolved
# from package.json, with known versions pinned here.
PINNED = {
    'com.unity.render-pipelines.universal': '14.0.11',
    'com.unity.render-pipelines.core': '14.0.11',
    'com.unity.shadergraph': '14.0.11',
    'com.unity.searcher': '4.9.2',
    'com.unity.burst': '1.8.4',
    'com.unity.mathematics': '1.2.1',
    'com.unity.collections': '2.1.4',
    'com.unity.cinemachine': '2.10.4',
    'com.unity.inputsystem': '1.7.0',
    'com.unity.textmeshpro': '3.0.6',
    'com.unity.timeline': '1.7.6',
}


def log(*a):
    print('[pkgs]', *a, flush=True)


def parse_ver(v):
    m = re.match(r'^(\d+)\.(\d+)\.(\d+)(?:-(.+))?$', v.strip())
    if not m:
        return None
    return (int(m.group(1)), int(m.group(2)), int(m.group(3)), 1 if m.group(4) is None else 0, m.group(4) or '')


def satisfies(ver, rng):
    rng = rng.strip()
    v = parse_ver(ver)
    if not v:
        return False
    if rng in ('*', 'x', 'X'):
        return True
    if rng.startswith('^'):
        b = parse_ver(rng[1:])
        if not b:
            return False
        return v[:3] >= b[:3] and v[0] == b[0] and (b[0] > 0 or v[1] == b[1])
    if rng.startswith('~'):
        b = parse_ver(rng[1:])
        return bool(b) and v[:3] >= b[:3] and v[:2] == b[:2]
    if rng.startswith('>='):
        b = parse_ver(rng[2:])
        return bool(b) and v[:3] >= b[:3]
    if rng.startswith('>'):
        b = parse_ver(rng[1:])
        return bool(b) and v[:3] > b[:3]
    if rng.startswith('<='):
        b = parse_ver(rng[2:])
        return bool(b) and v[:3] <= b[:3]
    if rng.startswith('<'):
        b = parse_ver(rng[1:])
        return bool(b) and v[:3] < b[:3]
    if ' ' in rng:
        return all(satisfies(ver, p) for p in rng.split() if p)
    return ver.strip() == rng


def fetch_tarball(name, ver):
    dst = os.path.join(OUT, name)
    if os.path.isfile(os.path.join(dst, 'package.json')):
        log('cached', name, ver)
        return True
    url = f'{REG}/{name}/-/{name}-{ver}.tgz'
    tmp = os.path.join('/tmp', f'{name}-{ver}.tgz')
    log('GET', url)
    ok = False
    for attempt in range(3):
        try:
            req = urllib.request.Request(url, headers={'User-Agent': UA})
            with urllib.request.urlopen(req, timeout=180) as r, open(tmp, 'wb') as f:
                got = 0
                while True:
                    chunk = r.read(1 << 20)
                    if not chunk:
                        break
                    f.write(chunk)
                    got += len(chunk)
            log('OK', name, ver, 'bytes=', got)
            if got > 500:
                ok = True
                break
        except Exception as e:
            log('FAIL', name, ver, 'attempt', attempt + 1, repr(e))
            time.sleep(4)
    if not ok:
        return False
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    os.makedirs(dst, exist_ok=True)
    try:
        with tarfile.open(tmp, 'r:gz') as tf:
            for m in tf.getmembers():
                parts = m.name.split('/', 1)
                if len(parts) < 2 or not parts[1]:
                    continue
                m.name = parts[1]
                if m.issym() or m.islnk():
                    continue
                tf.extract(m, dst)
    except Exception as e:
        log('EXTRACT FAIL', name, ver, repr(e))
        return False
    if not os.path.isfile(os.path.join(dst, 'package.json')):
        log('BAD PACKAGE (no package.json)', name, ver)
        return False
    return True


_meta_cache = {}


def resolve_via_registry(name, rng):
    if name in _meta_cache:
        meta = _meta_cache[name]
    else:
        meta = None
        url = f'{REG}/{name}'
        for attempt in range(3):
            try:
                req = urllib.request.Request(url, headers={'User-Agent': UA, 'Accept': 'application/json'})
                with urllib.request.urlopen(req, timeout=60) as r:
                    meta = json.load(r)
                break
            except Exception as e:
                log('meta fail', name, attempt + 1, repr(e))
                time.sleep(3)
        _meta_cache[name] = meta
    if not meta:
        return None
    versions = list((meta.get('versions') or {}).keys())
    allow_pre = '-' in rng
    cands = []
    for v in versions:
        if '-' in v and not allow_pre:
            continue
        if satisfies(v, rng):
            pv = parse_ver(v)
            if pv:
                cands.append((pv, v))
    if not cands:
        return None
    cands.sort()
    return cands[-1][1]


def main():
    os.makedirs(OUT, exist_ok=True)
    done = {}
    # preload packages already present in OUT (builtins copied from Unity image)
    for n in sorted(os.listdir(OUT)):
        pj_path = os.path.join(OUT, n, 'package.json')
        if os.path.isfile(pj_path):
            try:
                pj = json.loads(open(pj_path, errors='replace').read())
                pname = pj.get('name', n)
                done[pname] = pj.get('version', '?')
                log('preloaded', pname, done[pname])
            except Exception as e:
                log('preload fail', n, repr(e))
    skipped = set()
    queue = deque(PINNED.items())
    seen_jobs = set()

    def enqueue(n, v):
        if (n, v) in seen_jobs:
            return
        seen_jobs.add((n, v))
        queue.append((n, v))

    while queue:
        name, ver = queue.popleft()
        if name in done or name in skipped:
            continue
        if name.startswith('com.unity.modules.'):
            continue
        if not fetch_tarball(name, ver):
            skipped.add(name)
            continue
        done[name] = ver
        try:
            pj = json.load(open(os.path.join(OUT, name, 'package.json'), errors='replace'))
        except Exception as e:
            log('package.json parse fail', name, repr(e))
            continue
        deps = pj.get('dependencies') or {}
        for dn, dr in deps.items():
            if dn.startswith('com.unity.modules.') or dn in done or dn in skipped:
                continue
            if dn in PINNED:
                dv = PINNED[dn]
            elif dn in done:
                dv = done[dn]
            else:
                dv = resolve_via_registry(dn, dr)
                if not dv:
                    log('UNRESOLVED dep', name, '->', dn, dr, '(UPM will try registry)')
                    skipped.add(dn)
                    continue
                enqueue(dn, dv)
            enqueue(dn, dv)

    # include whatever already exists in OUT (e.g. com.unity.ugui copied from image)
    for n in sorted(os.listdir(OUT)):
        p = os.path.join(OUT, n, 'package.json')
        if os.path.isfile(p) and n not in done:
            try:
                pj = json.load(open(p, errors='replace'))
                done[n] = pj.get('version', '?')
            except Exception:
                pass
    log('=== DONE ===')
    for n in sorted(done):
        log(f'{n}@{done[n]}')
    if skipped:
        log('SKIPPED:', ', '.join(sorted(skipped)))
    if not done:
        sys.exit(1)


if __name__ == '__main__':
    main()
