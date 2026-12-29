# wild_leaves.py - the leaves' sheet of a wild land: 2048, sixteen cells of 512.
#
# The four cells at the bottom left are Fiendstone Pass's own sheet in this
# map's colours (its shrubs and ferns wear it, at half their uv); the others are
# drawn here. CELL names them by column and row, counted from the bottom.
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from maps import CELL

def blank(): return Image.new("RGBA", (1024, 1024))
def done(im, under):
    """Down to 512, with colour bled under the cut-out's edge."""
    a = np.asarray(im.resize((512, 512), Image.LANCZOS), np.float32) / 255
    al = a[..., 3:]; c = a[..., :3]
    bl = lambda x: np.asarray(Image.fromarray((np.clip(x, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float32) / 255
    soft, w = bl(c * al), bl(np.repeat(al, 3, 2))
    fill = np.where(w > .02, soft / np.maximum(w, .02), np.array(under))
    return np.concatenate([np.where(al > .6, c, fill), al], -1)
def tint(c, k): return tuple(int(255 * min(1, v * k)) for v in c) + (255,)

def spray(colour, seed):
    """Bald cypress: feathery twigs, flat, drooping at the ends."""
    im = blank(); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    for i in range(64):
        a = r.uniform(-2.9, 2.9) + math.pi / 2; l = r.uniform(180, 440); x0, y0 = 512 + r.normal(0, 60), 520 + r.normal(0, 60); k = .55 + .60 * i / 64
        n = 26; px, py = x0, y0; b = a
        for s in range(n):
            t = s / n; b += .012 * math.cos(a) * (1 if math.sin(a) < 1 else 1); qx, qy = px + math.cos(b) * l / n, py + math.sin(b) * l / n + t * 3.0
            d.line([px, py, qx, qy], fill=tint((.36, .27, .17), k), width=4)
            for side in (-1, 1):
                w = 76 * math.sin(math.pi * min(1, .16 + t)) * r.uniform(.8, 1.1); g = b + side * 1.05; m = k * r.uniform(.86, 1.14)
                d.polygon([(px - math.sin(b) * 11, py + math.cos(b) * 11), (px + math.cos(g) * w, py + math.sin(g) * w), (px + math.sin(b) * 11, py - math.cos(b) * 11)], fill=tint(colour, m))
            px, py = qx, qy
    return done(im, colour)

def strand(colour, seed, count=58):
    """Moss that hangs: threads from the top edge, frayed, longest in the middle."""
    im = blank(); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    for i in range(count):
        x = 40 + 944 * ((i * .618) % 1); n = r.uniform(420, 1000) * (1 - .40 * abs(x / 512 - 1)); k = .50 + .65 * i / count; ph = r.uniform(0, 6)
        for y in range(0, int(n), 13):
            t = y / n; q = x + 16 * math.sin(y / 120 + ph) + 5 * math.sin(y / 31 + ph); w = (19 - 15 * t) * r.uniform(.8, 1.2)
            d.line([q - w, y - 5, q + w * .4, y + 30], fill=tint(colour, k * r.uniform(.85, 1.12)), width=6); d.line([q + w, y - 5, q - w * .4, y + 30], fill=tint(colour, k * r.uniform(.80, 1.05)), width=6)
    return done(im, colour)

def bloom(petal, heart, leaf, seed):
    """A bough in blossom: heaped five-petalled flowers, a little young leaf."""
    im = blank(); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    n = 330
    for i in range(n):
        a, q = r.uniform(0, 6.283), 452 * math.sqrt(r.uniform(0, 1)) * (1 - .10 * math.sin(3 * i)); x, y = 512 + q * math.cos(a), 512 + q * math.sin(a); k = .62 + .46 * i / n
        if r.uniform() < .13:
            g, l = r.uniform(0, 6.283), r.uniform(26, 44); u = np.array([math.cos(g), math.sin(g)]) * l; v = np.array([-u[1], u[0]]) * .36; p = np.array([x, y])
            d.polygon([tuple(p - u), tuple(p + v), tuple(p + u), tuple(p - v)], fill=tint(leaf, k)); continue
        s, t0 = r.uniform(17, 29), r.uniform(0, 6.283); m = k * r.uniform(.94, 1.06); squash = r.uniform(.72, 1)
        d.ellipse([x - s * 1.5, y - s * 1.3, x + s * 1.5, y + s * 1.7], fill=tint([v * .74 for v in petal], m))
        for b in range(5):
            g = t0 + b * 1.2566; u, w = x + s * math.cos(g), y + s * math.sin(g) * squash; d.ellipse([u - s * .68, w - s * .64, u + s * .68, w + s * .64], fill=tint(petal, m * (1.06 if math.sin(g) < 0 else .94)))
        d.ellipse([x - s * .3, y - s * .3, x + s * .3, y + s * .3], fill=tint(heart, m))
    return done(im, petal)

def cloud(seed, n=512, beta=1.8):
    f = np.fft.fft2(np.random.default_rng(seed).normal(size=(n, n))); k = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.fftfreq(n)[None]) * n; k[0, 0] = 1
    a = np.real(np.fft.ifft2(f / k ** beta)); return (a - a.min()) / (a.max() - a.min())

def cap(mid, rim, warts, seed, count=60):
    """A mushroom's cap from above, its crown in the middle of the cell: darker and smooth there, paler and streaked to the rim."""
    yy, xx = (np.mgrid[:512, :512] - 255.5) / 250; q, a = np.hypot(xx, yy), np.arctan2(yy, xx); n = cloud(seed)
    r = np.random.default_rng(seed); ray = np.interp((a + np.pi) / 6.2832 * 220, np.arange(221), np.r_[(v := r.uniform(0, 1, 220)), v[:1]])
    t = np.clip((q + .24 * (n - .5)) * 1.12, 0, 1)[..., None] ** 1.5
    c = np.array(mid) * (1 - t) + np.array(rim) * t; c = c * (1 + .30 * (n[..., None] - .5) + .20 * (ray[..., None] - .5) * t)
    c *= (1 - .30 * np.exp(-((q - .97) / .035) ** 2))[..., None]
    im = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(count):
        g, k = r.uniform(0, 6.283), .90 * math.sqrt(r.uniform(.01, 1)); s = r.uniform(4, 15) * (1.15 - .6 * k); x, y = 256 + 250 * k * math.cos(g), 256 + 250 * k * math.sin(g)
        p = [(x + s * r.uniform(.7, 1.2) * math.cos(h), y + s * r.uniform(.7, 1.2) * math.sin(h)) for h in np.arange(0, 6.2, .9)]
        d.polygon([(u + 2, w + 3) for u, w in p], fill=tuple(int(255 * v * .62) for v in mid)); d.polygon(p, fill=tint(warts, r.uniform(.88, 1.06))[:3])
    return np.dstack([np.asarray(im, np.float32) / 255, np.ones((512, 512))])

def gill(light, dark, seed):
    """The underside: fine gills running in to the stem."""
    yy, xx = (np.mgrid[:512, :512] - 255.5) / 250; a = np.arctan2(yy, xx); q = np.hypot(xx, yy)
    w = .5 + .5 * np.cos(a * 74 + 1.2 * np.sin(5 * a)); c = np.array(dark) + (np.array(light) - np.array(dark)) * (w ** .8 * np.clip(q * 1.2, .3, 1))[..., None]
    return np.dstack([np.clip(c, 0, 1), np.ones((512, 512))])

def stem(colour, seed):
    n, f = cloud(seed), cloud(seed + 1, beta=1.2); yy = np.linspace(0, 1, 512)[:, None]; x = np.arange(512)
    fib = np.repeat(cloud(seed + 2, beta=1.0)[:1], 512, 0); c = np.array(colour) * (.86 + .30 * (fib - .5) + .34 * (n - .5) + .12 * (f - .5) + .10 * (1 - yy))[..., None]
    return np.dstack([np.clip(c, 0, 1), np.ones((512, 512))])

DYE = {     # Fiendstone's four cards: broad leaves, conifer, fern, shrub (colours as painted, sRGB 0..1)
    "sallowmere": dict(broad=(.33, .36, .18), conifer=(.24, .30, .18), fern=(.33, .42, .18), shrub=(.33, .36, .18)),
    "palecap": dict(broad=(.42, .36, .22), conifer=(.24, .30, .20), fern=(.40, .45, .22), shrub=(.44, .36, .22)),
    "redmarch": dict(broad=(.50, .52, .38), conifer=(.30, .36, .22), fern=(.52, .50, .32), shrub=(.52, .53, .40)),
    "trine_hollow": dict(broad=(.62, .62, .52), conifer=(.36, .40, .34), fern=(.56, .54, .42), shrub=(.62, .50, .42)),
    "petalford": dict(broad=(.44, .56, .24), conifer=(.26, .40, .26), fern=(.42, .56, .26), shrub=(.46, .56, .26)),
}
def drawn(key):
    if key == "sallowmere": return {"spray": spray((.38, .43, .19), 5), "strand": strand((.50, .52, .40), 6)}
    if key == "palecap": return {"cap": cap((.80, .72, .57), (.93, .88, .77), (.98, .95, .88), 11), "cap2": cap((.52, .27, .17), (.78, .54, .37), (.95, .88, .75), 12, 90), "cap3": cap((.44, .40, .35), (.74, .69, .60), (.87, .83, .75), 13, 26),
                                 "gill": gill((.90, .82, .68), (.50, .41, .31), 14), "stem": stem((.92, .86, .74), 15)}
    if key == "redmarch": return {"spray": spray((.44, .47, .30), 7)}
    if key == "trine_hollow": return {}
    if key == "petalford": return {"bloom": bloom((.99, .93, .93), (.90, .72, .52), (.52, .62, .28), 8), "bloom2": bloom((.96, .74, .79), (.80, .42, .46), (.60, .50, .30), 9)}

def sheet(key, m, src):
    a = np.asarray(Image.open(src + "Textures/Leaves.png").convert("RGBA").resize((1024, 1024), Image.LANCZOS), np.float32) / 255
    out = np.zeros((2048, 2048, 4), np.float32); out[..., :3] = a[..., :3].mean((0, 1))
    where = {"broad": (0, 0), "fern": (1, 0), "conifer": (0, 1), "shrub": (1, 1)}      # picture cells of the old sheet, from its top
    q = a.copy()
    for n, (x, y) in where.items():
        s = (slice(y * 512, y * 512 + 512), slice(x * 512, x * 512 + 512)); c = a[s].copy(); l = c[..., :3].mean(-1, keepdims=True); w = (l * c[..., 3:]).sum() / max(c[..., 3:].sum(), 1)
        keep = c[..., :3] / np.maximum(l, .02); c[..., :3] = np.clip(np.array(DYE[key][n]) * (l / w) * (.75 + .25 * keep), 0, 1); q[s] = c
    out[1024:, :1024] = q
    for n, c in drawn(key).items():
        x, y = CELL[n]; out[(3 - y) * 512:(4 - y) * 512, x * 512:x * 512 + 512] = c
    os.makedirs(m.kit + "/Textures", exist_ok=True)
    Image.fromarray((out * 255 + .5).astype(np.uint8)).save(m.kit + "/Textures/Leaves.png")
