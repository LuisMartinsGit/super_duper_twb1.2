"""Packs the drawn pieces into Unity assets: sheets with their cuts, metas with fixed ids, one UISkin asset a look and the catalog.
pack.py [folder to write into instead of this project]"""
import sys, os, json, hashlib, struct, glob, cv2, numpy as np
import paths; R = paths.OUT; ROOT = sys.argv[1] if len(sys.argv) > 1 and __name__ == "__main__" else paths.ROOT; D = "Assets/GameData/UISkins/"
NAME = dict(ag="Age0", al="Alanthor", fe="Feraldis", ru="Runai"); CULT = dict(ag=0, ru=1, al=2, fe=3)
guid = lambda p: hashlib.md5(("twb-ui-skin/"+p).encode()).hexdigest()
def iid(n): v = struct.unpack("<q", hashlib.md5(("cut/"+n).encode()).digest()[:8])[0]; return v or 1
B = {"win": (196,)*4, "win_pl": (196,)*4, "tip": (64,)*4, "tray": (40,)*4, "rule": (28, 0, 28, 0), "vrule": (0, 28, 0, 28), "field_0": (24,)*4, "field_1": (24,)*4, "tab_0": (34, 36, 34, 14), "tab_1": (34, 36, 34, 14), "bar": (16, 13, 16, 13), "fill": (10, 7, 10, 7), "shade": (8, 8, 8, 8)}   # left, bottom, right, top
for k in ("btn", "red", "main"): B.update({f"{k}_{j}": (52, 52, 52, 52) for j in range(4)})
B.update({f"pill_{j}": (36, 35, 36, 35) for j in range(3)})
def bleed(im):
    """Colour under the clear edge, so that smaller copies of the picture keep their rims."""
    a = im[..., 3]; o = im.copy(); k = (a > 0).astype(np.uint8)
    if k.all() or not k.any(): return im
    c = im[..., :3].astype(np.float32)*k[..., None]; w = k.astype(np.float32); C, Wt = c, w
    for s in (2, 6): C2, W2 = cv2.GaussianBlur(c, (0, 0), s), cv2.GaussianBlur(w, (0, 0), s); m = (Wt <= 1e-3)&(W2 > 1e-4); C = np.where(m[..., None], C2/np.maximum(W2, 1e-6)[..., None], C); Wt = np.where(m, 1, Wt)
    o[..., :3] = np.where((a == 0)[..., None], np.clip(C, 0, 255), im[..., :3]).astype(np.uint8); return o
def share(c, g, a):
    """The share of colour c over ground g that looks in linear light like share a does in the screen's own values."""
    L = lambda v: np.where(v <= .04045, v/12.92, ((v+.055)/1.055)**2.4); d = L(c)-L(g); k = np.abs(d) < .002; return np.where(k, a, np.clip((L(g+(c-g)*a)-L(g))/np.where(k, 1, d), 0, 1))
def _seen(): c, a = np.meshgrid(np.arange(256)/255, np.arange(256)/255, indexing="ij"); t = np.clip((c-.16)/.20, 0, 1); t = t*t*(3-2*t); return np.rint(255*((1-t)*share(c, .5, a)+t*share(c, .07, a))).astype(np.uint8)
SEEN = _seen()
def seen(im, n=""):
    """The game blends in linear light, the pieces are drawn and judged in the screen's own values: the same half-clear shadow is
    weaker in the game and the same half-clear gold far stronger. Here every half-clear point gets the share that looks as it was
    drawn: dark ones as if they lay on the world, light ones as if they lay on a panel. Kit.Seen does the same for the code's own."""
    if n in ("soft", "disc"): return im                                                                    # their fall-off stays: Kit.Seen looks after the colour they are given
    if n == "dusk": o = im.copy(); o[..., 3] = np.rint(SEEN[0, np.rint(im[..., 3]*.74).astype(np.uint8)]*(255/SEEN[0, 189])); return o      # soft, for shades: they lie at about .74
    l = np.full(im.shape[:2], 0 if n == "shade" else 128, np.uint8) if n == "shade" or n.endswith("_pl") else np.rint(im[..., 2]*.2126+im[..., 1]*.7152+im[..., 0]*.0722).astype(np.uint8)
    o = im.copy(); o[..., 3] = np.where(im[..., 3] >= 244, 255, SEEN[l, im[..., 3]]); return o             # nearly solid is solid: the game's own compression would make a pattern of the rest
def sheet(items, W, pad=8):
    """Shelves, tallest first. items: name -> picture (BGRA). Gives the sheet and where each lies (x, y from the bottom, w, h)."""
    o = sorted(items.items(), key=lambda q: (-q[1].shape[0], -q[1].shape[1], q[0])); x = y = pad; h = 0; at = {}
    for n, im in o:
        if x+im.shape[1]+pad > W: x = pad; y += h+pad; h = 0
        at[n] = (x, y, im.shape[1], im.shape[0]); x += im.shape[1]+pad; h = max(h, im.shape[0])
    H = (y+h+pad+3)//4*4; S = np.zeros((H, W, 4), np.uint8)
    for n, (a, b, w, hh) in at.items(): S[b:b+hh, a:a+w] = seen(items[n], n)
    return S, {n: (a, H-b-hh, w, hh) for n, (a, b, w, hh) in at.items()}
def meta(path, cuts=None, border=(0, 0, 0, 0), size=2048, bias=-0.6):
    g = guid(path); V = lambda b: "{x: %g, y: %g, z: %g, w: %g}" % b
    ids = "".join(f"  - first:\n      213: {iid(path+'/'+n)}\n    second: {n}\n" for n in cuts) if cuts else ""
    plat = "".join(f"  - serializedVersion: 4\n    buildTarget: {t}\n    maxTextureSize: {size}\n    resizeAlgorithm: 0\n    textureFormat: -1\n    textureCompression: 2\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 0\n    ignorePlatformSupport: 0\n    androidETC2FallbackOverride: 0\n    forceMaximumCompressionQuality_BC6H_BC7: 0\n" for t in ("DefaultTexturePlatform", "Standalone"))
    sp = "".join(f"    - serializedVersion: 2\n      name: {n}\n      rect:\n        serializedVersion: 2\n        x: {x}\n        y: {y}\n        width: {w}\n        height: {h}\n      alignment: 0\n      pivot: {{x: 0.5, y: 0.5}}\n      border: {V(B.get(n, (0, 0, 0, 0)))}\n      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: 0\n      bones: []\n      spriteID: {hashlib.md5((path+'#'+n).encode()).hexdigest()}\n      internalID: {iid(path+'/'+n)}\n      vertices: []\n      indices: \n      edges: []\n      weights: []\n" for n, (x, y, w, h) in (cuts or {}).items())
    tab = "".join(f"      {n}: {iid(path+'/'+n)}\n" for n in cuts) if cuts else ""
    return f"""fileFormatVersion: 2
guid: {g}
TextureImporter:
  internalIDToNameTable:{' []' if not cuts else chr(10)+ids.rstrip(chr(10))}
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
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
  ignoreMipmapLimit: 1
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: {bias}
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {2 if cuts else 1}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {V(border)}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 0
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
{plat.rstrip(chr(10))}
  spriteSheet:
    serializedVersion: 2
    sprites:{' []' if not cuts else chr(10)+sp.rstrip(chr(10))}
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {hashlib.md5((path+'#').encode()).hexdigest()}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:{' {}' if not cuts else chr(10)+tab.rstrip(chr(10))}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
def folder(p):
    f = os.path.join(ROOT, p); os.makedirs(f, exist_ok=True); open(f.rstrip("/")+".meta", "w", newline="\n").write(f"fileFormatVersion: 2\nguid: {guid(p.rstrip('/'))}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
def four(im): h, w = im.shape[:2]; return cv2.copyMakeBorder(im, (4-h%4)%4, 0, 0, (4-w%4)%4, cv2.BORDER_CONSTANT)          # a compressed picture is a multiple of four; its lower left corner stays where it was
def put(p, im, **k): im = bleed(four(im)); cv2.imwrite(os.path.join(ROOT, p), im, [cv2.IMWRITE_PNG_COMPRESSION, 7]); open(os.path.join(ROOT, p+".meta"), "w", newline="\n").write(meta(p, **k)); return im.shape
def col(h, a=1): h = h.lstrip("#"); return "{r: %.4g, g: %.4g, b: %.4g, a: %g}" % (*[int(h[i:i+2], 16)/255 for i in (0, 2, 4)], a)
PAL = dict(
    al=dict(text="#e4e6e4", dim="#8b9aa5", accent="#e3bd78", good="#86c98a", bad="#e8705f", ready="#62c8f5", health="#b03a30", healthLight="#e07a66", field="#0f171f", ink="#221604", focus="#bcd3e6"),
    ag=dict(text="#e6dccb", dim="#a0927c", accent="#dcb478", good="#a5c07a", bad="#dd6d53", ready="#e0b878", health="#a53a2a", healthLight="#d97a5e", field="#1b130e", ink="#1f1408", focus="#e0cfae"),
    fe=dict(text="#e6dbd0", dim="#9b8a80", accent="#d9a27a", good="#a9bd74", bad="#e85a45", ready="#ff8d45", health="#a02a20", healthLight="#d85a48", field="#180c0c", ink="#1c0a05", focus="#ff9a66"),
    ru=dict(text="#eae6ef", dim="#9b93b4", accent="#e8c987", good="#86cbab", bad="#e8736a", ready="#f0cf86", health="#a83248", healthLight="#dc7384", field="#120f26", ink="#221604", focus="#cfc6f0"))
FONT = dict(al=("Cinzel-SemiBold", 1.0, .015), ag=("IMFellEnglishSC-Regular", 1.18, .01), fe=("Texturina-Medium", 1.12, .0), ru=("ElMessiri-Medium", 1.17, .0))
SKIN, CATALOG = guid("UISkin.cs"), guid("UISkinCatalog.cs")
ref = lambda p, n=None: f"{{fileID: {iid(p+'/'+n) if n else 21300000}, guid: {guid(p)}, type: 3}}"
def skin(k):
    d = D+NAME[k]+"/"; folder(d.rstrip("/")); rd = lambda n: cv2.imread(R+k+"/"+n+".png", -1); refs, big = [], ["dock0", "dock1", "dock2", "dock3", "map", "pat", "banner", "title"]
    for n in big:
        for q in (n, n+"_pl"):
            im = rd(q)
            if im is None: continue
            put(d+q+".png", seen(im, q), border=(0, 336, 0, 184) if n == "banner" else (0, 0, 0, 0)); refs.append((q, ref(d+q+".png")))   # the banner grows only in its middle
    kit = {os.path.basename(f)[:-4]: cv2.imread(f, -1) for f in glob.glob(R+k+"/kit/*.png")}; kit.update({n: rd(n) for n in ("win", "win_pl", "tip", "tray", "gem", "rule", "vrule", "crest", "crest_pl", "clock")}); kit.update({os.path.basename(f)[:-4]: cv2.imread(f, -1) for f in glob.glob(R+"all/*.png")}); kit["dusk"] = kit["soft"]; S, at = sheet(kit, 2048); p = d+"kit.png"; sh = put(p, S, cuts=at); refs += [(n, ref(p, n)) for n in at]
    ic = {}
    for f in sorted(glob.glob(R+"ic/"+k+"/*/*.png")): im = cv2.imread(f, -1); n = 96; s = n/max(im.shape[:2]); im = cv2.resize(im, None, fx=s, fy=s, interpolation=cv2.INTER_AREA); ic[os.path.basename(f)[:-4]] = im
    icons = []
    if ic: S, at = sheet(ic, 1088); p = d+"icons.png"; put(p, S, cuts=at); icons = [(n, ref(p, n)) for n in at]
    f, z, tr = FONT[k]; P = PAL[k]; fr = lambda n: f"{{fileID: 12800000, guid: {guid(D+'Fonts/'+n+'.ttf')}, type: 3}}"
    y = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {SKIN}, type: 3}}
  m_Name: {NAME[k]}
  m_EditorClassIdentifier: 
  culture: {CULT[k]}
""" + "".join(f"  {a}: {col(c)}\n" for a, c in P.items()) + f"""  titleFont: {fr(f)}
  textFont: {fr('TWBSans-Medium')}
  boldFont: {fr('TWBSans-Bold')}
  titleScale: {z}
  titleSpacing: {tr}
  pieces:
""" + "".join(f"  - {r}\n" for _, r in refs) + ("  icons:\n" + "".join(f"  - {r}\n" for _, r in icons) if icons else "  icons: []\n")
    p = d+NAME[k]+".asset"; open(os.path.join(ROOT, p), "w", newline="\n").write(y); open(os.path.join(ROOT, p+".meta"), "w", newline="\n").write(f"fileFormatVersion: 2\nguid: {guid(p)}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"); print(k, len(refs), "pieces", len(icons), "icons", "kit", sh); return p
if __name__ == "__main__":
    folder("Assets/GameData/UISkins"); folder("Assets/GameData/UISkins/Fonts"); ks = [k for k in ("ag", "al", "fe", "ru") if os.path.exists(R+k+"/dock3.png")]; ps = [skin(k) for k in ks]; os.makedirs(os.path.join(ROOT, "Assets/Resources"), exist_ok=True); p = "Assets/Resources/UISkinCatalog.asset"
    open(os.path.join(ROOT, p), "w", newline="\n").write(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {CATALOG}, type: 3}}
  m_Name: UISkinCatalog
  m_EditorClassIdentifier: 
  skins:
""" + "".join(f"  - {{fileID: 11400000, guid: {guid(q)}, type: 2}}\n" for q in ps) + "  menuCulture: 2\n"); open(os.path.join(ROOT, p+".meta"), "w", newline="\n").write(f"fileFormatVersion: 2\nguid: {guid(p)}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
