# leaves.py - the leaves' sheet of a painted map's trees (four cards of 512).
#
# Run:  python tools/maps/painted/leaves.py <map>
# The approved cards of Fiendstone Pass in this map's colours; the willow's
# strands are drawn here, and in wild_leaves.py what grows in the wild lands.
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from maps import MAPS, SCENES
KEY = sys.argv[1]; M = MAPS[KEY]
SRC = SCENES + "Fiendstone Pass/Citadel/"

def leaves_sheet():
    im = Image.open(SRC + "Textures/Leaves.png").convert("RGBA"); a = np.asarray(im, np.float32) / 255; out = a.copy()
    cell = lambda x, y: (slice(y * 512, y * 512 + 512), slice(x * 512, x * 512 + 512))      # picture rows from the top
    def dye(src, dst, colour, own=.35):
        c = a[cell(*src)].copy(); l = c[..., :3].mean(-1, keepdims=True); m = (l * c[..., 3:]).sum() / c[..., 3:].sum()
        t = np.array(colour) * (l / m); keep = c[..., :3] / np.maximum(l, .02)
        c[..., :3] = np.clip(t * (1 - own + own * keep), 0, 1); out[cell(*dst)] = c
    if KEY == "highfold":
        dye((0, 0), (0, 0), (.60, .39, .17)); dye((0, 1), (1, 0), (.60, .45, .18), .15); dye((1, 1), (1, 1), (.46, .33, .19))
    else:
        dye((0, 0), (0, 0), (.30, .42, .19)); dye((1, 1), (1, 1), (.34, .43, .20))
        s = Image.new("RGBA", (512, 512), (84, 110, 48, 0)); d = ImageDraw.Draw(s); r = np.random.default_rng(3)
        for i in range(46):                                      # strands from the top, longest in the middle
            x = 20 + 472 * ((i * .618) % 1); n = int(r.uniform(300, 500) * (1 - .35 * abs(x / 256 - 1))); k = .55 + .6 * i / 46; ph = r.uniform(0, 6)
            for y in range(0, n, 9):
                q = x + 9 * math.sin(y / 85 + ph); side = 1 if (y // 9) % 2 else -1; l = r.uniform(20, 32) * (1 - .4 * y / n); b = k * r.uniform(.85, 1.15) * (1.12 - .35 * y / 512)
                tip = (q + side * l * .5, y + l * .9); g = tuple(int(min(255, v * b)) for v in (150, 184, 84)) + (255,)
                d.polygon([(q, y), (q + side * l * .38, y + l * .30), tip, (q + side * l * .10, y + l * .55)], fill=g)
        c = np.asarray(s, np.float32) / 255; bleed = np.asarray(s.convert("RGB").filter(ImageFilter.GaussianBlur(1)), np.float32) / 255
        c = c.copy(); c[..., :3] = np.where(c[..., 3:] > .5, c[..., :3], (.30, .38, .17)); out[cell(1, 0)] = c
    os.makedirs(M.kit + "/Textures", exist_ok=True)
    Image.fromarray((out * 255 + .5).astype(np.uint8)).save(M.kit + "/Textures/Leaves.png")

if KEY in ("highfold", "moatwatch"): leaves_sheet()
else:
    import wild_leaves
    wild_leaves.sheet(KEY, M, SRC)
