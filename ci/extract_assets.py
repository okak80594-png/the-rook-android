#!/usr/bin/env python3
"""Fast AssetRipper extractor for Raldi CrackHouse v1.6 (Unity 2019.4.21f1 Mono).

Usage:
  python3 ci/extract_assets.py "/path/Raldi CrackHouse v1.6.zip" /tmp/ch_export
  python3 ci/extract_assets.py --game-dir /tmp/ch_game --output /tmp/ch_export

It extracts the game archive, runs AssetRipper headless with settings tuned for
this Mono build (all scripts, scenes, prefabs, textures, audio, streaming
assets / Soundfonts), and leaves the ready Unity project in <output>/ExportedProject.
"""
import argparse, json, os, shutil, subprocess, sys, tarfile, time, urllib.parse, urllib.request, zipfile

AR_URL = 'https://github.com/AssetRipper/AssetRipper/releases/download/2.0.0/AssetRipper_linux_x64.tar.xz'

SETTINGS = {
    'DefaultVersion': '0.0.0a0',
    'TargetVersion': '0.0.0a0',
    'PreferOriginalTextureExtension': 'true',
    'BundledAssetsExportMode': 'DirectExport',
    'ScriptContentLevel': 'Level3',
    'AudioExportFormat': 'Default',
    'ImageExportFormat': 'Png',
    'LightmapTextureExportFormat': 'Yaml',
    'SpriteExportMode': 'Yaml',
    'ShaderExportMode': 'Dummy',
    'TextExportMode': 'Parse',
    'ScriptLanguageVersion': 'AutoSafe',
    'ScriptExportMode': 'Decompiled',
    'IgnoreStreamingAssets': 'false',
    'StreamingAssetsMode': 'Extract',
    'ExportUnreadableAssets': 'true',
}


def log(*a):
    print('[extract]', *a, flush=True)


def find_game_dir(root):
    for d, dirs, files in os.walk(root):
        if 'globalgamemanagers' in files and 'resources.assets' in files:
            return d
    return None


def unpack_input(inp, game_root):
    if os.path.isdir(inp):
        g = find_game_dir(inp)
        if not g:
            raise SystemExit('no globalgamemanagers/resources.assets in ' + inp)
        return g
    ext = os.path.splitext(inp)[1].lower()
    log('unpacking', inp, '->', game_root)
    os.makedirs(game_root, exist_ok=True)
    if ext == '.zip':
        with zipfile.ZipFile(inp) as z:
            z.extractall(game_root)
    elif ext in ('.7z',):
        subprocess.run(['7z', 'x', '-y', inp, '-o' + game_root], check=True, stdout=subprocess.DEVNULL)
    elif ext in ('.tar', '.xz', '.txz', '.tgz', '.gz'):
        with tarfile.open(inp) as t:
            t.extractall(game_root)
    else:
        raise SystemExit('unsupported archive: ' + inp)
    g = find_game_dir(game_root)
    if not g:
        raise SystemExit('game data folder not found after unpack')
    return g


def ensure_ripper(ripper, work):
    if ripper and os.path.isfile(ripper):
        return os.path.abspath(ripper)
    os.makedirs(work, exist_ok=True)
    exe = os.path.join(work, 'AssetRipper.GUI.Free')
    if os.path.isfile(exe):
        return exe
    archive = os.path.join(work, 'AssetRipper_linux_x64.tar.xz')
    if not os.path.isfile(archive):
        log('downloading AssetRipper...')
        urllib.request.urlretrieve(AR_URL, archive)
    subprocess.run(['tar', '-xJf', archive, '-C', work], check=True)
    os.chmod(exe, 0o755)
    return exe


def post(url, data, timeout):
    req = urllib.request.Request(url, data=urllib.parse.urlencode(data).encode(), method='POST')
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return r.status, r.read().decode(errors='replace')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('input', nargs='?')
    ap.add_argument('output', nargs='?', default='/tmp/ch_export')
    ap.add_argument('--game-dir')
    ap.add_argument('--output', dest='output_opt')
    ap.add_argument('--ripper')
    ap.add_argument('--work', default='/tmp/ch_ripper')
    ap.add_argument('--port', type=int, default=8125)
    args = ap.parse_args()
    output = os.path.abspath(args.output_opt or args.output)
    t0 = time.time()
    if args.game_dir:
        game_dir = args.game_dir
    elif args.input:
        game_dir = unpack_input(args.input, os.path.join(output, '_game'))
    else:
        ap.error('need input archive/folder or --game-dir')
    log('game dir:', game_dir)
    ripper = ensure_ripper(args.ripper, args.work)
    log('ripper:', ripper)
    os.makedirs(output, exist_ok=True)
    log_path = os.path.join(output, 'assetripper.log')
    srv_log = os.path.join(output, 'assetripper-server.log')
    srv = subprocess.Popen([ripper, '--headless', '--port', str(args.port), '--log-path', log_path],
                           cwd=os.path.dirname(ripper), stdout=open(srv_log, 'w'), stderr=subprocess.STDOUT)
    base = 'http://127.0.0.1:%d' % args.port
    try:
        up = False
        for _ in range(120):
            if srv.poll() is not None:
                break
            try:
                urllib.request.urlopen(base + '/', timeout=2).read(1)
                up = True
                break
            except Exception:
                time.sleep(0.5)
        if not up:
            raise SystemExit('AssetRipper did not start; see ' + srv_log)
        st, _ = post(base + '/Settings/Update', SETTINGS, 60)
        log('settings update:', st)
        log('loading game...')
        st, out = post(base + '/LoadFolder', {'path': game_dir}, 3000)
        log('load:', st)
        exp = os.path.join(output, 'ExportedProject')
        if os.path.isdir(exp):
            shutil.rmtree(exp)
        log('exporting unity project...')
        st, out = post(base + '/Export/UnityProject', {'path': exp}, 3600)
        log('export:', st)
    finally:
        try:
            srv.terminate()
            srv.wait(timeout=10)
        except Exception:
            try: srv.kill()
            except Exception: pass
    found = find_exported_project(exp, output)
    if not found:
        tail = open(log_path, errors='replace').read()[-2000:] if os.path.isfile(log_path) else ''
        raise SystemExit('export failed; log tail:\n' + tail)
    log('project:', found)
    log('done in %.1fs' % (time.time() - t0))


def find_exported_project(exp, output):
    cands = [exp, os.path.join(output, 'ExportedProject')]
    for root, dirs, files in os.walk(output):
        if os.path.basename(root) == 'ExportedProject' and 'Assets' in dirs and 'ProjectSettings' in dirs:
            return root
    for c in cands:
        if os.path.isdir(os.path.join(c, 'Assets')):
            return c
    return None


if __name__ == '__main__':
    main()
