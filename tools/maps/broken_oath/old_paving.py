# old_paving.py - the paving on the Oathstone's hill (Broken Oath), 2026-12-28.
#
# Run:  python tools/maps/broken_oath/old_paving.py [picture.jpg]
#
# The flags had their patches of snow painted into the tile, 9.5 m wide, and over
# a whole hill those stood in rows. Now the tile is paving with snow only in its
# joints (Fiendstone Pass's paving, its dirt turned into snow and its missing
# slabs laid again), and what lies in drifts is said by the map's mask, which
# does not repeat. Writes slice 9 of the kit's Grounds.jpg and Grounds Relief.png,
# its row in winter/grounds.csv, and Ground Mask B's alpha on the hill. Can be run
# again: nothing it reads is what it writes. Then in Unity:
# Waning Border > Maps > Broken Oath: Dress Terrain (pine and snow) + Bake Lobby.
import json, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
MAPS = ROOT + "/Assets/GameData/Scenes/Maps/"
KIT, FROM = MAPS + "Broken Oath/Winter/Textures/", MAPS + "Fiendstone Pass/Citadel/Textures/"
SLICE, PAVING, SHEET = 9, 6, 4
Image.MAX_IMAGE_PIXELS = None
linear = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
step = lambda v, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
def spot(i, side): return (i % SHEET) * side, (i // SHEET) * side
def slice_of(im, i): s = im.size[0] // SHEET; x, y = spot(i, s); return np.asarray(im.crop((x, y, x + s, y + s)).convert("RGB"), np.float32) / 255

def laid_again(a):
    """Two rows have slabs missing: others of the same rows, which are as high, are laid there."""
    s = a.shape[0]; u = s / 560; at = lambda v: int(round(v * u))
    for y0, y1, x0, x1, to, wide in ((78, 158, 158, 272, 519, 114), (157, 237, 376, 508, 38, 126)):
        part = a[at(y0):at(y1), at(x0):at(x1)]; w = at(wide)
        part = np.stack([ndi.zoom(part[..., c], (1, w / part.shape[1]), order=1) for c in range(3)], -1)
        cols = (at(to) + np.arange(part.shape[1])) % s
        a[at(y0):at(y0) + part.shape[0], cols] = part
    return a

def noise(shape, metres, per, seed, long=1.0):
    r = np.random.default_rng(seed).normal(size=shape); n = ndi.gaussian_filter(r, (metres / per[1] / 2.6, metres * long / per[0] / 2.6), mode="wrap")
    return np.argsort(np.argsort(n.ravel())).reshape(shape).astype(np.float32) / n.size                   # every value equally often

# ── the tile ─────────────────────────────────────────────────────────────────
sheet, relief = Image.open(KIT + "Grounds.jpg").convert("RGB"), Image.open(KIT + "Grounds Relief.png").convert("RGB")
src, bump = laid_again(slice_of(Image.open(FROM + "Grounds.jpg"), PAVING)), laid_again(slice_of(Image.open(FROM + "Grounds Relief.png"), PAVING))
side = sheet.size[0] // SHEET; own = noise((side, side), 1.6, (9.5 / side,) * 2, 5)
light = src @ np.array([.30, .59, .11], np.float32); brown = (src[..., 0] - src[..., 2]) / np.maximum(light, .05)
snowy = step(ndi.gaussian_filter(brown, 1.0, mode="wrap") + (own - .5) * .16, .12, .28) * .85
slate = linear(light[..., None] * np.array([.93, 1.0, 1.07])) * .92
snow = np.array([.335, .400, .560]) * (.72 + 1.0 * np.clip(light - .28, -.15, .3))[..., None]
tile = slate + (snow - slate) * snowy[..., None]; mean = tile.reshape(-1, 3).mean(0)
x, y = spot(SLICE, side); sheet.paste(Image.fromarray((np.clip(srgb(tile), 0, 1) * 255 + .5).astype(np.uint8)), (x, y))
rs = relief.size[0] // SHEET; b = Image.fromarray((bump * 255 + .5).astype(np.uint8)).resize((rs, rs), Image.LANCZOS); relief.paste(b, spot(SLICE, rs))
sheet.save(KIT + "Grounds.jpg", quality=96, subsampling=0); relief.save(KIT + "Grounds Relief.png")
p = ROOT + "/tools/maps/broken_oath/winter/grounds.csv"; rows = open(p, newline="").read().splitlines()
rows = [f"Swept flags,{SLICE},9.5," + ",".join(f"{c:.4f}" for c in mean) if q.startswith("Swept flags,") else q for q in rows]
open(p, "w", newline="").write("\n".join(rows) + "\n")

# ── where it lies ────────────────────────────────────────────────────────────
d = json.load(open(ROOT + "/tools/maps/broken_oath/layout.json")); sx, sz = d["size"], d["sizeZ"]
hill = next(r for r in d["regions"] if r["code"] == "Oathstone")["shape"]
mask = Image.open(KIT + "Ground Mask B.png"); a = np.array(mask); h, w = a.shape[:2]; per = (sx / w, sz / h)
im = Image.new("L", (w, h)); ImageDraw.Draw(im).polygon([((q + sx / 2) / per[0], h - (z + sz / 2) / per[1]) for q, z in zip(hill[::2], hill[1::2])], fill=255)
on = np.asarray(im) > 0; inside = ndi.distance_transform_edt(on, sampling=(per[1], per[0])); near = ndi.binary_dilation(on, iterations=8)
# the wind blows along the moor: long drifts, frayed, most of them out toward the rim
torn = .50 * noise((h, w), 4.6, per, 47, 2.2) + .33 * noise((h, w), 1.9, per, 42, 1.8) + .17 * noise((h, w), .8, per, 43)
bare = step(torn + .20 * np.clip(inside / 15, 0, 1), .47, .56) * step(inside + (torn - .5) * 4, 1.2, 2.6)
a[..., 3] = np.where(near, (bare * on * 242).astype(np.uint8), a[..., 3]); Image.fromarray(a).save(KIT + "Ground Mask B.png")
print(f"swept flags: {bare[on].mean() * 100:.0f} % of the hill, mean colour {np.round(mean, 4)}, snow on {snowy.mean() * 100:.0f} % of the tile")
if len(sys.argv) > 1:
    W = 900; t = np.clip(srgb(np.tile(tile[::2, ::2], (3, 3, 1))), 0, 1); o = Image.new("RGB", (W * 2, W)); o.paste(Image.fromarray((t * 255).astype(np.uint8)).resize((W, W), Image.LANCZOS))
    ys, xs = np.nonzero(near); c = Image.fromarray((np.where(on, bare, 0) * 255).astype(np.uint8)).crop((xs.min(), ys.min(), xs.max(), ys.max())); o.paste(c.resize((W, int(W * (np.ptp(ys) * per[1]) / (np.ptp(xs) * per[0])))).convert("RGB"), (W, 0)); o.save(sys.argv[1], quality=90)
