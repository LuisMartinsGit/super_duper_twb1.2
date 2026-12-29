# grounds.py - the sixteen painted grounds of a map, as one sheet of 4 x 4.
#
# Run:  python tools/maps/painted/grounds.py <map>
# Writes Grounds.jpg, Grounds Relief.png and Dirt.png into the map's kit, and
# grounds.csv (slice, tile, mean linear colour: PaintedMapKit's import check)
# into its plan. Most grounds are the approved tiles of Fiendstone Pass and
# Stillspan in this map's colours; stubble, fallen leaves and mud are drawn here.
import sys, os, csv
import numpy as np
from PIL import Image, ImageDraw
from maps import MAPS, ROOT
Image.MAX_IMAGE_PIXELS = None
T, R = 1024, 512
SRC = {"citadel": "Fiendstone Pass/Citadel", "span": "Stillspan/Span"}
_sheets = {}

def lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)

def tile(src, i):
    if src not in _sheets:
        d = f"{ROOT}/Assets/GameData/Scenes/Maps/{SRC[src]}/Textures/"
        _sheets[src] = [np.asarray(Image.open(d + f).convert("RGB"), np.float32) / 255 for f in ("Grounds.jpg", "Grounds Relief.png")]
    c, r = _sheets[src]
    y, x = i // 4, i % 4
    return lin(c[y*T:y*T+T, x*T:x*T+T]), r[y*R:y*R+R, x*R:x*R+R].copy()

def recolour(c, mean, own=0.45, contrast=1.0):
    """To a mean linear colour; own: how much of the tile's own play of hues stays."""
    mean = np.array(mean, np.float32)
    lum = c @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    rel = (lum / lum.mean())[..., None] ** contrast
    hue = c / c.mean((0, 1)) / np.maximum((lum / lum.mean())[..., None], 1e-3)
    out = mean * rel * (1 - own + own * np.clip(hue, 0.3, 2.5))
    return out * (mean / out.mean((0, 1)))

def noise(beta, seed, n=T):
    """Noise that repeats at the tile's edge, 0..1."""
    f = np.fft.fft2(np.random.default_rng(seed).normal(size=(n, n)))
    k = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.fftfreq(n)[None]) * n
    k[0, 0] = 1
    a = np.real(np.fft.ifft2(f / k ** beta))
    return (a - a.min()) / (a.max() - a.min())

def relief(h, strength):
    """Height 0..1 -> rg tilt, b height, as the shader reads it."""
    h = np.asarray(Image.fromarray(h.astype(np.float32)).resize((R, R), Image.BOX))
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * strength      # north is up the picture
    return np.stack([np.clip(0.5 - dx, 0, 1), np.clip(0.5 - dy, 0, 1), h], -1)

def strokes(n, seed, draw):
    """draw(ImageDraw, rng, x, y, i) for n marks, wrapped round the edges."""
    im = Image.new("RGBA", (T, T))
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(seed)
    for i in range(n):
        x, y, s = rng.uniform(0, T), rng.uniform(0, T), rng.integers(1 << 31)
        for ox in (-T, 0, T):
            for oy in (-T, 0, T):
                if -60 < x + ox < T + 60 and -60 < y + oy < T + 60:
                    draw(d, np.random.default_rng(s), x + ox, y + oy, i / n)
    a = np.asarray(im, np.float32) / 255
    return lin(a[..., :3]), a[..., 3:]

def stubble(base):
    """Cut barley in rows (east-west), straw between them."""
    c, _ = base
    n = noise(1.6, 5)
    y = np.arange(T)[:, None] / T + (noise(2.2, 6) - 0.5) * 0.020
    row = 0.5 + 0.5 * np.cos(2 * np.pi * 14 * y)
    earth = np.array([0.155, 0.103, 0.052])
    straw = np.array([0.420, 0.285, 0.105])
    w = np.clip(row * 1.5 - 0.35 + (n - 0.5) * 0.9, 0, 1)[..., None]
    out = earth * (0.75 + 0.5 * n[..., None]) * (1 - w) + straw * (0.65 + 0.6 * noise(1.0, 7)[..., None]) * w
    def straws(d, r, x, y_, i):
        ry = round(y_ / T * 14) / 14 * T + r.normal(0, 9)
        l, a = r.uniform(12, 30), r.normal(-1.45, 0.45)
        k = r.uniform(0.62, 1.12)
        for off, m in ((3, 0.35), (0, 1.0)):
            col = tuple(int(255 * min(1, v * k * m)) for v in (0.83, 0.71, 0.43))
            d.line([x + off, ry + off, x + off + l * np.cos(a), ry + off + l * np.sin(a)], fill=col + (235,), width=3)
    sc, sa = strokes(5200, 8, straws)
    out = out * (1 - sa) + sc * sa
    # Broken and overgrown: whole rows are a player's Farm.
    grown = np.clip((noise(1.9, 9) - 0.42) * 5, 0, 0.85)[..., None]
    out = out * (1 - grown) + base[0] * grown
    return recolour(out, (0.225, 0.168, 0.074), 0.8, 0.8), relief(np.clip(0.25 + 0.4 * w[..., 0] + 0.35 * sa[..., 0], 0, 1), 1.1)

def leaves(base, hues, count, seed):
    """Fallen leaves on a ground."""
    c, r = base
    def leaf(d, g, x, y, i):
        l, a = g.uniform(9, 19), g.uniform(0, 6.283)
        w = l * g.uniform(0.30, 0.46)
        u, v = np.array([np.cos(a), np.sin(a)]), np.array([-np.sin(a), np.cos(a)])
        p = np.array([x, y])
        out = [p - u * l, p - u * l * .3 + v * w, p + u * l * .35 + v * w * .8, p + u * l, p + u * l * .35 - v * w * .8, p - u * l * .3 - v * w]
        k = (0.55 + 0.55 * i) * g.uniform(0.8, 1.15)
        h = hues[g.integers(len(hues))]
        sh = [tuple(q + 3.5) for q in out]
        d.polygon(sh, fill=(26, 20, 16, 150))
        d.polygon([tuple(q) for q in out], fill=tuple(int(255 * min(1, t * k)) for t in h) + (255,))
        lit = [tuple(q) for q in (out[0], out[1], out[2], out[3])]
        d.polygon(lit, fill=tuple(int(255 * min(1, t * k * 1.16)) for t in h) + (255,))
    lc, la = strokes(count, seed, leaf)
    keep = (noise(1.7, seed + 1) > 0.36)[..., None] * la
    small = np.asarray(Image.fromarray((keep[..., 0] * 255).astype(np.uint8)).resize((R, R))) / 255.0
    r = r.copy(); r[..., 2] = np.clip(r[..., 2] * 0.8 + small * 0.2, 0, 1)
    return c * (1 - keep) + lc * keep, r

def mud(base, n=None):
    """Wet bank: dark, smooth, with paler dried rims. n: where it lies deep, 0..1."""
    c, r = base
    if n is None: n = noise(1.9, 21)
    pool = np.clip((0.47 - n) * 9, 0, 1)[..., None]
    rim = np.exp(-((n - 0.50) / 0.012) ** 2)[..., None]
    out = c * (1 - 0.55 * pool) + rim * np.array([0.05, 0.043, 0.03])
    h = np.asarray(Image.fromarray(n.astype(np.float32)).resize((R, R)))
    r = r.copy(); r[..., 2] = np.clip(0.35 * r[..., 2] + 0.65 * h, 0, 1)
    r[..., :2] = 0.5 + (r[..., :2] - 0.5) * 0.6
    return out, r

def rec(src, i, mean, own=0.45, contrast=1.0):
    c, r = tile(src, i)
    return recolour(c, mean, own, contrast), r

# Straw and rust, never orange: that is burning ground (Art_Direction.md 6.3).
AMBER = [(0.68, 0.53, 0.26), (0.58, 0.41, 0.21), (0.50, 0.33, 0.19), (0.58, 0.51, 0.28), (0.40, 0.30, 0.18)]

def highfold():
    turf = rec("span", 1, (0.200, 0.165, 0.066), 0.55)
    alp = rec("span", 3, (0.118, 0.115, 0.062), 0.60)
    return [
        ("Autumn turf", 10.0, turf),
        ("Stubble", 9.0, stubble(turf)),
        ("Late meadow", 10.5, rec("span", 2, (0.148, 0.160, 0.066), 0.6)),
        ("Fallen leaves", 7.5, leaves(rec("span", 3, (0.150, 0.112, 0.052)), AMBER, 2600, 31)),
        ("Loam", 9.0, rec("span", 4, (0.205, 0.150, 0.092), 0.5)),
        ("Old flags", 9.5, rec("citadel", 6, (0.170, 0.155, 0.130), 0.6)),
        ("Pond bed", 8.2, rec("citadel", 13, (0.085, 0.092, 0.066), 0.6)),
        ("Alp turf", 9.0, alp),
        ("Larch litter", 8.0, leaves(rec("citadel", 1, (0.135, 0.082, 0.036)), AMBER[:3], 1500, 41)),
        ("Bilberry", 8.4, rec("citadel", 2, (0.088, 0.074, 0.038), 0.45, 0.9)),
        ("Trodden earth", 8.0, rec("citadel", 7, (0.120, 0.090, 0.060), 0.7)),
        ("Crag", 20.0, rec("citadel", 8, (0.165, 0.170, 0.172), 0.6)),
        ("Crag face", 8.5, rec("citadel", 9, (0.142, 0.146, 0.150), 0.6)),
        ("Snow", 12.0, rec("citadel", 12, (0.345, 0.430, 0.640), 0.9)),
        ("Scree", 8.0, rec("span", 5, (0.150, 0.146, 0.138), 0.5)),
        ("Masonry", 6.4, rec("citadel", 15, (0.150, 0.146, 0.138), 0.7)),
    ]

def moatwatch():
    loam = rec("span", 4, (0.150, 0.122, 0.084), 0.6)
    return [
        ("Water meadow", 10.0, rec("span", 1, (0.092, 0.148, 0.060), 0.65)),
        ("Buttercups", 10.5, rec("span", 2, (0.150, 0.200, 0.070), 0.75)),
        ("Sedge", 9.5, rec("span", 3, (0.130, 0.142, 0.068), 0.7)),
        ("Loam", 9.0, loam),
        ("Mud", 8.5, mud(rec("span", 4, (0.088, 0.072, 0.050), 0.5))),
        ("Old flags", 9.5, rec("span", 8, (0.215, 0.215, 0.178), 0.9)),
        ("Moat bed", 8.2, rec("citadel", 13, (0.062, 0.080, 0.055), 0.6)),
        ("Garth turf", 9.5, rec("span", 0, (0.066, 0.122, 0.060), 0.7)),
        ("Moss", 9.0, rec("citadel", 0, (0.050, 0.092, 0.040), 0.6)),
        ("Willow litter", 8.0, leaves(rec("citadel", 1, (0.075, 0.072, 0.040)), [(0.55, 0.58, 0.28), (0.44, 0.50, 0.24), (0.62, 0.58, 0.32)], 1100, 51)),
        ("Rock face", 8.5, rec("citadel", 9, (0.165, 0.172, 0.158), 0.6)),
        ("Rubble", 8.0, rec("span", 5, (0.135, 0.132, 0.112), 0.8)),
        ("Masonry", 6.4, rec("citadel", 15, (0.165, 0.168, 0.150), 0.6)),
        ("Crag", 20.0, rec("citadel", 8, (0.180, 0.186, 0.172), 0.5)),
        ("Spare 1", 9.0, loam),
        ("Spare 2", 9.0, loam),
    ]

def main(key):
    m = MAPS[key]
    os.makedirs(m.kit + "/Textures", exist_ok=True); os.makedirs(m.plan, exist_ok=True)
    if key in ("highfold", "moatwatch"): all_ = {"highfold": highfold, "moatwatch": moatwatch}[key]()
    else: import wild_grounds; all_ = getattr(wild_grounds, key)()
    assert len(all_) == 16
    sheet, rel = np.zeros((4*T, 4*T, 3), np.float32), np.zeros((4*R, 4*R, 3), np.float32)
    rows = []
    for i, (name, metres, (c, r)) in enumerate(all_):
        y, x = i // 4, i % 4
        c = np.clip(c, 0, 1)
        sheet[y*T:y*T+T, x*T:x*T+T] = srgb(c)
        rel[y*R:y*R+R, x*R:x*R+R] = r
        rows.append([name, i, metres] + [round(float(v), 4) for v in c.mean((0, 1))])
    Image.fromarray((sheet * 255 + 0.5).astype(np.uint8)).save(m.kit + "/Textures/Grounds.jpg", quality=93, subsampling=0)
    Image.fromarray((np.clip(rel, 0, 1) * 255 + 0.5).astype(np.uint8)).save(m.kit + "/Textures/Grounds Relief.png")
    dirt = next(g for g in all_ if g[0] == "Loam")[2][0]
    Image.fromarray((srgb(np.clip(dirt, 0, 1)) * 255 + 0.5).astype(np.uint8)).save(m.kit + "/Textures/Dirt.png")
    with open(m.plan + "/grounds.csv", "w", newline="") as f:
        w = csv.writer(f, lineterminator="\n"); w.writerow("ground,slice,tile,r,g,b".split(",")); w.writerows(rows)
    print(key, "grounds:", len(rows))

if __name__ == "__main__": main(sys.argv[1])
