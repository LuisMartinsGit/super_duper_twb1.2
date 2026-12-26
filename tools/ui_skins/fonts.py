"""TTFs for Unity out of the open fonts: lining figures of one width built in, no kerning tables Unity cannot read left out, own family names."""
import os, hashlib, sys, shutil
from fontTools.ttLib import TTFont
F = sys.argv[1].rstrip("/") + "/@fontsource/"                         # npm install @fontsource/{alegreya-sans,cinzel,im-fell-english-sc,texturina,el-messiri}, then: fonts.py <that node_modules>
from paths import FONTS as OUT; os.makedirs(OUT, exist_ok=True)
from pack import guid, D
def subs(f, tags):
    """What the features put in place of a glyph."""
    m = {}
    if "GSUB" not in f: return m
    t = f["GSUB"].table
    for tag in tags:
        for r in t.FeatureList.FeatureRecord:
            if r.FeatureTag != tag: continue
            for i in r.Feature.LookupListIndex:
                for st in t.LookupList.Lookup[i].SubTable:
                    st = getattr(st, "ExtSubTable", st); m.update({k: v for k, v in getattr(st, "mapping", {}).items() if isinstance(v, str) and k not in m})
    return m
def arrow(f):
    """An arrow to the right, which these faces lack: as thick and as high as their minus, as wide as one and a half."""
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.pens.boundsPen import BoundsPen
    cm = f.getBestCmap(); gs = f.getGlyphSet(); b = BoundsPen(gs); gs[cm[0x2212] if 0x2212 in cm else cm[0x2b]].draw(b); x0, y0, x1, y1 = b.bounds
    if 0x2212 not in cm: y0, y1 = (y0 + y1) / 2 - 38, (y0 + y1) / 2 + 38
    adv = f["hmtx"][cm[0x2b]][0]; t, m, w = y1 - y0, (y0 + y1) / 2, (x1 - x0) * 1.45; h = t * 2.5; k = t * 1.42; q = TTGlyphPen(None); e = x0 + w
    for a in ([(x0, m - t / 2), (x0, m + t / 2), (e - k * .9, m + t / 2), (e - k * .9, m - t / 2)], [(e - h - k * .5, m + h - k * .1), (e - h, m + h + k * .4), (e + k * .2, m), (e - h, m - h - k * .4), (e - h - k * .5, m - h + k * .1), (e - k * 1.2, m)]):
        q.moveTo(tuple(map(round, a[0]))); [q.lineTo(tuple(map(round, z))) for z in a[1:]]; q.closePath()
    n = "arrowright"; f.setGlyphOrder(f.getGlyphOrder() + [n]) if n not in f.getGlyphOrder() else None; f["glyf"][n] = q.glyph(); f["hmtx"][n] = (round(adv + w - (x1 - x0)), round(x0))
    for t_ in f["cmap"].tables:
        if t_.isUnicode(): t_.cmap[0x2192] = n
def make(pkg, w, out, fam, figs=True):
    f = TTFont(f"{F}{pkg}/files/{pkg}-latin-{w}-normal.woff2"); f.flavor = None; cm = f.getBestCmap(); L, T = subs(f, ("lnum",)), subs(f, ("tnum",)); n = 0
    if figs:
        for c in range(0x30, 0x3a):
            g = cm[c]; h = L.get(g, g); h = T.get(h, h); n += h != g
            for t in f["cmap"].tables:
                if c in t.cmap: t.cmap[c] = h
    for r in f["name"].names:
        if r.nameID in (1, 3, 4, 6, 16): r.string = (fam if r.nameID != 6 else fam.replace(" ", ""))
    for t in ("GSUB", "GDEF", "fvar", "STAT", "gvar", "avar", "HVAR"): 
        if t in f and t in ("GSUB",): del f[t]
    if out.startswith("TWBSans"): arrow(f)
    f.save(OUT+out+".ttf"); p = D+"Fonts/"+out+".ttf"
    open(OUT+out+".ttf.meta", "w", newline="\n").write(f"fileFormatVersion: 2\nguid: {guid(p)}\nTrueTypeFontImporter:\n  externalObjects: {{}}\n  serializedVersion: 4\n  fontSize: 16\n  forceTextureCase: -2\n  characterSpacing: 0\n  characterPadding: 1\n  includeFontData: 1\n  fontNames:\n  - {fam}\n  fallbackFontReferences: []\n  customCharacters: \n  fontRenderingMode: 0\n  ascentCalculationMode: 1\n  useLegacyBoundsCalculation: 0\n  shouldRoundAdvanceValue: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    want = [ord(c) for c in "áàâãçéêíóôõúüÁÀÂÃÇÉÊÍÓÔÕÚ«»–—…·•×°%/+−→←↑↓✓✕★‹›€"]; print(out, os.path.getsize(OUT+out+".ttf")//1024, "KB", "figures", n, "missing", "".join(chr(c) for c in want if c not in cm))
make("alegreya-sans", 500, "TWBSans-Medium", "TWB Sans Medium"); make("alegreya-sans", 700, "TWBSans-Bold", "TWB Sans Bold"); make("cinzel", 600, "Cinzel-SemiBold", "TWB Cinzel"); make("im-fell-english-sc", 400, "IMFellEnglishSC-Regular", "TWB Fell", False); make("texturina", 500, "Texturina-Medium", "TWB Texturina"); make("el-messiri", 500, "ElMessiri-Medium", "TWB El Messiri")
for pkg, n in (("alegreya-sans", "AlegreyaSans"), ("cinzel", "Cinzel"), ("im-fell-english-sc", "IMFellEnglishSC"), ("texturina", "Texturina"), ("el-messiri", "ElMessiri")):
    o = f"{n}-OFL.txt"; shutil.copy(F+pkg+"/LICENSE", OUT+o); open(OUT+o+".meta", "w", newline="\n").write(f"fileFormatVersion: 2\nguid: {guid(D+'Fonts/'+o)}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
