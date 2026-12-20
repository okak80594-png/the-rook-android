#!/usr/bin/env python3
"""Show the Android port credit on the Daldi splash screen.

The original project's second splash logo is Assets/Sprite/HouseHolders.asset,
a 412x269 sprite whose mesh is a polygon cut-out of the old "a mod made by:
The House Holders" artwork. The Android port replaces that artwork with
ci/assets/splash_larik22880.png (412x208, "Port by Larik22880").

Because the old sprite is not a plain quad, the sprite is rebuilt as a clean
rectangle: reusing the old mesh would clip the new picture into the silhouette
of the old logo. PixelsToUnits is set to the picture height (208) so the logo
keeps a world height of 1.0 and sits in the same splash slot as before, the
splash background stays black, and the Unity logo entry stays first.

Called from ci/daldi_prepare.py (build time, after the export is unpacked) or
standalone: python3 ci/daldi_splash.py ExportedProject
"""
import os
import re
import shutil
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPLASH_PNG = os.path.join(HERE, 'assets', 'splash_larik22880.png')

# Splash logo #2 in ProjectSettings.asset and the assets it points at.
SPRITE_GUID = 'ce6d04e7badb1ca469e0a18b344b58ac'
SPRITE_REL = 'Assets/Sprite/HouseHolders.asset'
TEXTURE_REL = 'Assets/Texture2D/HouseHolders.png'
TEXTURE_GUID = '7b8ad210899a6c44681f15f4e68c0b60'
# Splash logo #1: the Unity logo, which must stay in front of the port credit.
UNITY_LOGO_GUID = '9f7d3a5226148d5438a4f04828db48f5'

LOGO_W = 412
LOGO_H = 208
PPU = 208
LOGO_DURATION = 3
UNITY_LOGO_DURATION = 2

QUAD_INDICES = '000001000200020001000300'
SPRITE_HEAD = '--- !u!213 &21300000\n'

TEXTURE_META = '''fileFormatVersion: 2
guid: %(guid)s
TextureImporter:
  serializedVersion: 12
  internalIDToNameTable: []
  externalObjects: {}
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'''


def log(*a):
    print('[splash]', *a, flush=True)


def read_text(p):
    with open(p, 'r', encoding='utf-8', errors='replace') as f:
        return f.read()


def write_text(p, s):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, 'w', encoding='utf-8') as f:
        f.write(s)


def png_size(path):
    """Width/height straight from the PNG IHDR, so no Pillow is needed."""
    with open(path, 'rb') as f:
        head = f.read(24)
    if head[:8] != b'\x89PNG\r\n\x1a\n' or head[12:16] != b'IHDR':
        raise ValueError('not a PNG: ' + path)
    return struct.unpack('>II', head[16:24])


def meta_guid(meta_path):
    m = re.search(r'(?m)^guid: ([0-9a-f]{32})\s*$', read_text(meta_path))
    return m.group(1) if m else None


def find_by_guid(proj, guid):
    """Resolve a guid to its asset path by walking the .meta files."""
    assets = os.path.join(proj, 'Assets')
    for root, dirs, files in os.walk(assets):
        for f in files:
            if not f.endswith('.meta'):
                continue
            p = os.path.join(root, f)
            if meta_guid(p) == guid:
                return p[:-len('.meta')]
    return None


def quad_data(hw, hh):
    """Packed sprite quad: 4 positions (float3) then 4 zero UVs (float2).

    UVs are all zero in AssetRipper's sprite quads (Unity rebuilds them from
    uvTransform), so only the positions carry the picture size.
    """
    verts = ((-hw, hh, 0.0), (hw, hh, 0.0), (-hw, -hh, 0.0), (hw, -hh, 0.0))
    raw = b''.join(struct.pack('<3f', *v) for v in verts) + b'\x00' * 32
    return raw.hex()


def sprite_template(tex_guid, hw, hh):
    return '''%%YAML 1.1
%%TAG !u! tag:unity3d.com,2011:
%(head)sSprite:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: HouseHolders
  m_Rect:
    serializedVersion: 2
    x: 0
    y: 0
    width: %(w)d
    height: %(h)d
  m_Offset: {x: 0, y: 0}
  m_Border: {x: 0, y: 0, z: 0, w: 0}
  m_PixelsToUnits: %(ppu)d
  m_Pivot: {x: 0.5, y: 0.5}
  m_Extrude: 1
  m_IsPolygon: 0
  m_AtlasName:
  m_PackingTag:
  m_RenderDataKey:
    %(tex)s: 21300000
  m_AtlasTags: []
  m_SpriteAtlas: {fileID: 0}
  m_RD:
    serializedVersion: 3
    texture: {fileID: 2800000, guid: %(tex)s, type: 3}
    alphaTexture: {fileID: 0}
    secondaryTextures: []
    m_SubMeshes:
    - serializedVersion: 2
      firstByte: 0
      indexCount: 6
      topology: 0
      baseVertex: 0
      firstVertex: 0
      vertexCount: 4
      localAABB:
        m_Center: {x: 0, y: 0, z: 0}
        m_Extent: {x: 0, y: 0, z: 0}
    m_IndexBuffer: %(idx)s
    m_VertexData:
      serializedVersion: 3
      m_VertexCount: 4
      m_Channels:
      - stream: 0
        offset: 0
        format: 0
        dimension: 3
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 1
        offset: 0
        format: 0
        dimension: 2
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      - stream: 0
        offset: 0
        format: 0
        dimension: 0
      m_DataSize: 80
      _typelessdata: %(data)s
    m_Bindpose: []
    textureRect:
      serializedVersion: 2
      x: 0
      y: 0
      width: %(w)d
      height: %(h)d
    textureRectOffset: {x: 0, y: 0}
    atlasRectOffset: {x: -1, y: -1}
    settingsRaw: 64
    uvTransform: {x: %(ppu)d, y: %(halfw)d, z: %(ppu)d, w: %(halfh)d}
    downscaleMultiplier: 1
  m_AtlasRD:
    serializedVersion: 3
    texture: {fileID: 0}
    alphaTexture: {fileID: 0}
    secondaryTextures: []
    m_SubMeshes: []
    m_IndexBuffer:
    m_VertexData:
      serializedVersion: 3
      m_VertexCount: 0
      m_Channels: []
      m_DataSize: 0
      _typelessdata:
    m_Bindpose: []
    textureRect:
      serializedVersion: 2
      x: 0
      y: 0
      width: 0
      height: 0
    textureRectOffset: {x: 0, y: 0}
    atlasRectOffset: {x: 0, y: 0}
    settingsRaw: 0
    uvTransform: {x: 0, y: 0, z: 0, w: 0}
    downscaleMultiplier: 0
  m_PhysicsShape:
  - - {x: %(nx)s, y: %(hh)s}
    - {x: %(nx)s, y: %(nhh)s}
    - {x: %(hw)s, y: %(nhh)s}
    - {x: %(hw)s, y: %(hh)s}
  m_Bones: []
  m_SpriteID:
''' % {
        'head': SPRITE_HEAD, 'tex': tex_guid, 'w': LOGO_W, 'h': LOGO_H,
        'ppu': PPU, 'halfw': LOGO_W // 2, 'halfh': LOGO_H // 2,
        'idx': QUAD_INDICES, 'data': quad_data(hw, hh),
        'nx': '%.7f' % -hw, 'hw': '%.7f' % hw,
        'hh': '%.7f' % hh, 'nhh': '%.7f' % -hh,
    }


def patch_sprite(path, tex_guid):
    """Rewrite an exported sprite asset as a full-size quad for the new PNG."""
    hw = LOGO_W / float(PPU) / 2.0
    hh = LOGO_H / float(PPU) / 2.0
    text = read_text(path) if os.path.isfile(path) else ''
    head, sep, tail = text.partition('\n  m_AtlasRD:')
    if not sep:
        head, tail = '', ''

    subs = (
        (r'(  m_Rect:\n    serializedVersion: 2\n    x: 0\n    y: 0\n    width: )\d+'
         r'(\n    height: )\d+', r'\g<1>%d\g<2>%d' % (LOGO_W, LOGO_H)),
        (r'(  m_PixelsToUnits: )[\d.]+', r'\g<1>%d' % PPU),
        (r'(  m_Extrude: )\d+', r'\g<1>1'),
        (r'(    texture: \{fileID: 2800000, guid: )[0-9a-f]{32}(, type: 3\})',
         r'\g<1>' + tex_guid + r'\g<2>'),
        (r'(      indexCount: )\d+', r'\g<1>6'),
        (r'(      vertexCount: )\d+', r'\g<1>4'),
        (r'(    m_IndexBuffer: )[0-9a-f]+', r'\g<1>' + QUAD_INDICES),
        (r'(      m_VertexCount: )\d+', r'\g<1>4'),
        (r'(      m_DataSize: )\d+', r'\g<1>80'),
        (r'(      _typelessdata: )[0-9a-f]*', r'\g<1>' + quad_data(hw, hh)),
        (r'(    textureRect:\n      serializedVersion: 2\n      x: 0\n      y: 0\n      width: )\d+'
         r'(\n      height: )\d+', r'\g<1>%d\g<2>%d' % (LOGO_W, LOGO_H)),
        (r'(    uvTransform: \{x: )[-\d.]+, y: [-\d.]+, z: [-\d.]+, w: [-\d.]+\}',
         r'\g<1>%d, y: %d, z: %d, w: %d}' % (PPU, LOGO_W // 2, PPU, LOGO_H // 2)),
    )
    missed = []
    for pat, rep in subs:
        head, n = re.subn(pat, rep, head, count=1)
        if not n:
            missed.append(pat)
    if not missed:
        # Physics outline: the old one is the old artwork's silhouette, so swap
        # it for a plain rectangle matching the quad.
        text = head + sep + tail
        i = text.find('\n  m_PhysicsShape:')
        j = text.find('\n  m_Bones:', i)
        if i >= 0 and j > i:
            return text[:i] + (
                '\n  m_PhysicsShape:\n'
                '  - - {x: %.7f, y: %.7f}\n'
                '    - {x: %.7f, y: %.7f}\n'
                '    - {x: %.7f, y: %.7f}\n'
                '    - {x: %.7f, y: %.7f}\n'
                % (-hw, hh, -hw, -hh, hw, -hh, hw, hh)) + text[j + 1:]
        missed.append('m_PhysicsShape')
    if text:
        log('sprite layout not matched (%d fields), writing a fresh quad asset'
            % len(missed))
    return sprite_template(tex_guid, hw, hh)


LOGO_LINE = re.compile(r'^  - logo: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: (\d+)\}$')
DURATION_LINE = re.compile(r'^    duration: ([-\d.]+)$')


def patch_project_settings(path, sprite_guid):
    """Make sure the splash list is [Unity logo, port credit] and stays black."""
    text = read_text(path)
    lines = text.split('\n')
    start = None
    empty_list = False
    for i, line in enumerate(lines):
        if line.startswith('  m_SplashScreenLogos:'):
            start = i
            empty_list = line.strip().endswith('[]')
            break
    if start is None:
        log('WARNING m_SplashScreenLogos not found in ProjectSettings')
        return False

    entries = []
    if empty_list:
        end = start + 1
    else:
        cur = None
        end = start + 1
        while end < len(lines):
            m = LOGO_LINE.match(lines[end])
            if m:
                if cur:
                    entries.append(cur)
                cur = {'fileID': m.group(1), 'guid': m.group(2),
                       'type': m.group(3), 'duration': None}
                end += 1
                continue
            m = DURATION_LINE.match(lines[end])
            if m and cur:
                cur['duration'] = m.group(1)
                end += 1
                continue
            break
        if cur:
            entries.append(cur)

    by_guid = dict((e['guid'], e) for e in entries)
    unity = by_guid.get(UNITY_LOGO_GUID) or {
        'fileID': '21300000', 'guid': UNITY_LOGO_GUID, 'type': '2',
        'duration': str(UNITY_LOGO_DURATION)}
    ours = by_guid.get(sprite_guid) or {
        'fileID': '21300000', 'guid': sprite_guid, 'type': '2',
        'duration': str(LOGO_DURATION)}
    if not ours['duration']:
        ours['duration'] = str(LOGO_DURATION)
    rest = [e for e in entries if e['guid'] not in (UNITY_LOGO_GUID, sprite_guid)]

    block = ['  m_SplashScreenLogos:']
    for e in [unity, ours] + rest:
        block.append('  - logo: {fileID: %s, guid: %s, type: %s}'
                     % (e['fileID'], e['guid'], e['type']))
        block.append('    duration: %s' % (e['duration'] or '1'))
    lines[start:end] = block
    text = '\n'.join(lines)

    text = re.sub(r'm_SplashScreenBackgroundColor: \{[^}]*\}',
                  'm_SplashScreenBackgroundColor: {r: 0, g: 0, b: 0, a: 1}',
                  text, count=1)
    write_text(path, text)
    return True


def patch(proj):
    """Patch an exported Daldi project in place. Returns a small summary dict."""
    proj = os.path.abspath(proj)
    if not os.path.isdir(proj):
        raise RuntimeError('project not found: ' + proj)
    if not os.path.isfile(SPLASH_PNG):
        raise RuntimeError('splash artwork missing: ' + SPLASH_PNG)
    w, h = png_size(SPLASH_PNG)
    if (w, h) != (LOGO_W, LOGO_H):
        raise RuntimeError('splash artwork is %dx%d, expected %dx%d'
                           % (w, h, LOGO_W, LOGO_H))

    sprite = os.path.join(proj, SPRITE_REL)
    if not os.path.isfile(sprite):
        found = find_by_guid(proj, SPRITE_GUID)
        if found:
            sprite = found
    sprite_exists = os.path.isfile(sprite)
    if not sprite_exists:
        log('sprite asset not in export, creating', SPRITE_REL)
        sprite = os.path.join(proj, SPRITE_REL)
        write_text(sprite + '.meta',
                   'fileFormatVersion: 2\nguid: %s\ntimeCreated: 0\n'
                   'licenseType: Free\nNativeFormatImporter:\n'
                   '  externalObjects: {}\n  mainObjectFileID: 21300000\n'
                   '  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
                   % SPRITE_GUID)
    sprite_guid = meta_guid(sprite + '.meta') or SPRITE_GUID

    # Keep the picture on the guid the sprite already points at, so no other
    # reference has to change.
    tex_guid = TEXTURE_GUID
    if sprite_exists:
        m = re.search(r'texture: \{fileID: 2800000, guid: ([0-9a-f]{32}), type: 3\}',
                      read_text(sprite))
        if m:
            tex_guid = m.group(1)
    texture = os.path.join(proj, TEXTURE_REL)
    if not os.path.isfile(texture):
        texture = find_by_guid(proj, tex_guid) or texture
    os.makedirs(os.path.dirname(texture), exist_ok=True)
    shutil.copyfile(SPLASH_PNG, texture)
    if not os.path.isfile(texture + '.meta'):
        write_text(texture + '.meta', TEXTURE_META % {'guid': tex_guid})

    write_text(sprite, patch_sprite(sprite, tex_guid))
    if not os.path.isfile(sprite + '.meta'):
        write_text(sprite + '.meta',
                   'fileFormatVersion: 2\nguid: %s\ntimeCreated: 0\n'
                   'licenseType: Free\nNativeFormatImporter:\n'
                   '  externalObjects: {}\n  mainObjectFileID: 21300000\n'
                   '  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
                   % sprite_guid)

    ps = os.path.join(proj, 'ProjectSettings', 'ProjectSettings.asset')
    settings_ok = patch_project_settings(ps, sprite_guid) if os.path.isfile(ps) else False

    log('splash credit -> %dx%d @%dppu (Port by Larik22880)' % (LOGO_W, LOGO_H, PPU))
    log('texture:', os.path.relpath(texture, proj))
    log('sprite: ', os.path.relpath(sprite, proj), 'guid', sprite_guid)
    log('ProjectSettings splash list patched:', settings_ok)
    return {'texture': texture, 'sprite': sprite, 'settings': settings_ok}


def main(argv):
    if len(argv) < 2:
        print('usage: %s <ExportedProject>' % os.path.basename(argv[0]))
        return 2
    try:
        patch(argv[1])
    except Exception as exc:
        log('ERROR', repr(exc))
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv))
