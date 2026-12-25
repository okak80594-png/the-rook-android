#!/usr/bin/env python3
"""Fast AssetRipper texture extractor (textures only, no scripts/scenes).

Usage:
  python3 ci/extract_textures.py "/storage/emulated/0/Download/ExtraReleaseAlpha.zip" /storage/emulated/0/Download/ExtraTextures
  python3 ci/extract_textures.py --game-dir /tmp/extra/ExtraReleaseAlpha --output /storage/emulated/0/Download/ExtraTextures --ripper /root/ar/AssetRipper.GUI.Free

It unpacks the game archive (only when needed), starts AssetRipper headless with
script export disabled (so it skips slow ILSpy decompilation), loads the game and
exports all primary content (textures / sprites / audio) directly as files.
"""
import argparse, os, shutil, subprocess, sys, tarfile, time, urllib.parse, urllib.request, zipfile

AR_URL = 'https://github.com/AssetRipper/AssetRipper/releases/download/2.0.0/AssetRipper_linux_x64.tar.xz'

TEXTURE_SETTINGS = {
    'DefaultVersion': '0.0.0a0',
    'TargetVersion': '0.0.0a0',
    'PreferOriginalTextureExtension': 'true',
    'BundledAssetsExportMode': 'DirectExport',
    'ScriptContentLevel': 'Level0',
    'ScriptExportMode': 'DllExportWithoutRenaming',
    'AudioExportFormat': 'Default',
    'ImageExportFormat': 'Png',
    'LightmapTextureExportFormat': 'Image',
    'SpriteExportMode': 'Yaml',
    'ShaderExportMode': 'Dummy',
    'TextExportMode': 'Parse',
    'StreamingAssetsMode': 'Ignore',
    'IgnoreStreamingAssets': 'true',
    'ExportUnreadableAssets': 'true',
}

IMG_EXTS = {'.png', '.jpg', '.jpeg', '.tga', '.bmp', '.exr', '.hdr', '.psd'}


def log(*a):
    print('[textures]', *a, flush=True)


def find_game_dir(root):
    for d, dirs, files in os.walk(root):
        if 'globalgamemanagers' in files and 'resources.assets' in files:
            return d
    return None


def unpack_input(inp, work):
    if os.path.isdir(inp):
        g = find_game_dir(inp)
        if not g:
            raise SystemExit('no globalgamemanagers/resources.assets in ' + inp)
        return g
    ext = os.path.splitext(inp)[1].lower()
    log('unpacking', inp, '->', work)
    os.makedirs(work, exist_ok=True)
    if ext == '.zip':
        if shutil.which('unzip'):
            subprocess.run(['unzip', '-q', '-o', inp, '-d', work], check=True)
        else:
            with zipfile.ZipFile(inp) as z:
                z.extractall(work)
    elif ext == '.7z':
        subprocess.run(['7z', 'x', '-y', inp, '-o' + work], check=True, stdout=subprocess.DEVNULL)
    elif ext in ('.tar', '.xz', '.txz', '.tgz', '.gz'):
        with tarfile.open(inp) as t:
            t.extractall(work)
    else:
        raise SystemExit('unsupported archive: ' + inp)
    g = find_game_dir(work)
    if not g:
        raise SystemExit('game data folder not found after unpack')
    return g


def ensure_ripper(ripper, work):
    for cand in (ripper, os.environ.get('ASSETRIPPER_BIN'), '/root/ar/AssetRipper.GUI.Free'):
        if cand and os.path.isfile(cand):
            os.chmod(cand, os.stat(cand).st_mode | 0o111)
            return os.path.abspath(cand)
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


def scan_images(root):
    count = 0
    total = 0
    exts = {}
    for d, dirs, files in os.walk(root):
        for f in files:
            ext = os.path.splitext(f)[1].lower()
            if ext in IMG_EXTS:
                try:
                    sz = os.path.getsize(os.path.join(d, f))
                except OSError:
                    continue
                count += 1
                total += sz
                exts[ext] = exts.get(ext, 0) + 1
    return count, total, exts


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('input', nargs='?')
    ap.add_argument('output', nargs='?', default='/storage/emulated/0/Download/Textures')
    ap.add_argument('--game-dir')
    ap.add_argument('--output', dest='output_opt')
    ap.add_argument('--ripper')
    ap.add_argument('--work', default='/tmp/ar_textures')
    ap.add_argument('--port', type=int, default=8126)
    ap.add_argument('--force', action='store_true')
    ap.add_argument('--keep-game', action='store_true')
    args = ap.parse_args()
    t0 = time.time()
    output = os.path.abspath(args.output_opt or args.output)
    work = os.path.abspath(args.work)
    if args.game_dir:
        game_dir = args.game_dir
    elif args.input:
        game_dir = unpack_input(args.input, os.path.join(work, 'game'))
    else:
        ap.error('need input archive/folder or --game-dir')
    log('game dir:', game_dir)
    if os.path.isdir(output) and os.listdir(output):
        if not args.force:
            raise SystemExit('output folder is not empty (use --force to replace): ' + output)
        shutil.rmtree(output)
    os.makedirs(output, exist_ok=True)
    ripper = ensure_ripper(args.ripper, work)
    log('ripper:', ripper)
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
        post(base + '/Settings/Update', TEXTURE_SETTINGS, 60)
        log('loading game (scripts disabled)...')
        post(base + '/LoadFolder', {'path': game_dir}, 3600)
        log('loaded in %.1fs; exporting primary content...' % (time.time() - t0))
        post(base + '/Export/PrimaryContent', {'path': output}, 3600)
    finally:
        try:
            srv.terminate()
            srv.wait(timeout=10)
        except Exception:
            try:
                srv.kill()
            except Exception:
                pass
    if not args.keep_game and not args.game_dir and os.path.isdir(os.path.join(work, 'game')):
        shutil.rmtree(os.path.join(work, 'game'), ignore_errors=True)
    count, total, exts = scan_images(output)
    log('images:', count, 'total %.1f MB' % (total / 1048576.0), exts)
    log('output:', output, 'done in %.1fs' % (time.time() - t0))
    if count == 0:
        tail = open(log_path, errors='replace').read()[-1500:] if os.path.isfile(log_path) else ''
        raise SystemExit('no images exported; log tail:\n' + tail)


if __name__ == '__main__':
    main()
