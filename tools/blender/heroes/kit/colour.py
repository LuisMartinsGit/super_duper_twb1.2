"""colour.py: gives the approved lightness its colour. Lightness (CIE L*) is kept to the digit, only hue and strength are added.

Every material has a ramp: (lightness, a, b) in CIE Lab. Its shadows lean to one cold colour, its lights to one warm colour, so that
all materials stay a family. Three source colours make a hero: main, second, accent; every other ramp is a blend of them and grey.
"""
import math
import cv2
import numpy as np
from .paint import Sheet, smooth, to_srgb

# The project's 12 player colours, FactionColors.ColorPool, read on 2026-12-29. Read them again before you trust them.
PLAYERS = [("Blue", "338CFF"), ("Red", "FF3340"), ("Green", "33E659"), ("Yellow", "FFD933"), ("Purple", "CC66FF"), ("Orange", "FF8C26"),
           ("Teal", "33FFF2"), ("Silver", "BFBFBF"), ("Pink", "FF66B3"), ("Brown", "995926"), ("Black", "1A1A1A"), ("Maroon", "8C0000")]
# (lightness 0 to 1, a: green to red, b: blue to yellow)
RAMP = {
    "brass": [(.08, 3, -4), (.18, 7, 10), (.32, 9, 28), (.48, 7, 42), (.66, 3, 51), (.86, -2, 42)],
    "gold": [(.08, 4, -3), (.18, 10, 14), (.32, 13, 36), (.48, 11, 52), (.66, 6, 61), (.86, -1, 48)],
    "bronze": [(.08, 2, -8), (.18, 3, 4), (.32, 5, 23), (.48, 4, 38), (.66, 2, 46), (.86, -2, 38)],
    "iron": [(.08, 2, -8), (.20, 1, -11), (.36, 0, -10), (.55, -1, -5), (.80, 0, 4)],
    "steel": [(.08, 2, -8), (.20, 1, -9), (.36, 0, -6), (.55, 1, 3), (.80, 0, 12)],
    "page": [(.08, 3, -11), (.18, 1, -14), (.32, -3, -14), (.55, -3, -8), (.80, 0, 8)],
    "ivory": [(.10, 5, 2), (.30, 7, 14), (.55, 5, 20), (.80, 1, 17), (.92, 0, 12)],
    "midnight": [(.08, 4, -13), (.20, 5, -21), (.34, 3, -24), (.50, -1, -20), (.70, -2, -10), (.90, 0, 0)],
    "oxblood": [(.08, 13, 1), (.20, 25, 9), (.34, 33, 16), (.50, 32, 19), (.70, 20, 17), (.90, 4, 10)],
    "verdigris": [(.08, -7, -5), (.20, -15, -6), (.34, -23, -6), (.50, -25, -3), (.70, -18, 4), (.90, -4, 8)],
    "leather": [(.08, 4, -4), (.18, 9, 7), (.32, 14, 20), (.48, 15, 29), (.66, 10, 30), (.86, 2, 22)],
    "wood": [(.08, 3, -4), (.18, 6, 7), (.32, 9, 19), (.48, 9, 27), (.66, 6, 28), (.86, 1, 20)],
    "linen": [(.10, 3, -6), (.30, 3, 4), (.55, 2, 12), (.80, 0, 14), (.92, 0, 10)],
    "skin": [(.10, 10, 2), (.25, 18, 13), (.45, 22, 22), (.62, 18, 24), (.80, 9, 19), (.92, 3, 12)],
    "hair": [(.08, 3, -3), (.20, 6, 7), (.40, 9, 18), (.65, 7, 24), (.90, 2, 18)],
}
CRYSTAL, CLOTH, TRIM = 1, 2, 3                                # the kinds of area that carry the player's colour


def srgb_dec(x): return np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
def srgb_enc(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, 12.92 * x, 1.055 * x ** (1 / 2.4) - .055)
def hexlin(h): return srgb_dec(np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255.0)
M = np.array(((3.2404542, -1.5371385, -.4985314), (-.9692660, 1.8760108, .0415560), (.0556434, -.2040259, 1.0572252)))
WHITE = np.array((.95047, 1, 1.08883))


def lab2lin(L, a, b):
    fy = (L + 16) / 116; f = np.stack([fy + a / 500, fy, fy - b / 200], -1); d = 6 / 29
    return (np.where(f > d, f ** 3, 3 * d * d * (f - 4 / 29)) * WHITE) @ M.T


def lin2lab(rgb):
    x = (np.asarray(rgb) @ np.linalg.inv(M).T) / WHITE; d = 6 / 29; f = np.where(x > d ** 3, np.cbrt(np.maximum(x, 0)), x / (3 * d * d) + 4 / 29)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def fit(L, a, b, lo=.0025, hi=.90):
    """Lab to light, taking strength of colour away until no channel touches its limit. Lightness stays."""
    k = np.ones_like(L); rgb = lab2lin(L, a, b)
    for _ in range(14):
        bad = (rgb.min(-1) < lo) | (rgb.max(-1) > hi)
        if not bad.any(): break
        k[bad] *= .86; rgb[bad] = lab2lin(L[bad], a[bad] * k[bad], b[bad] * k[bad])
    return np.clip(rgb, lo, hi)


def swatch(L, a, b): return "#%02x%02x%02x" % tuple(int(q * 255 + .5) for q in srgb_enc(np.clip(lab2lin(np.float32(L), np.float32(a), np.float32(b)), 0, 1)))


class Colours:
    """The painted sheet in colour. tint(hex) gives what a player sees: surface colour and emission, both as light."""
    def __init__(s, hero):
        s.hero = hero; q = Sheet(hero); d = np.load(hero.atlas / "layers.npz"); s.CH, s.size = q.CH, q.size; S = q.size; s.ramps = {**RAMP, **hero.RAMPS}
        s.V, s.neon, s.dark, s.light = [d["out"][..., i] for i in range(4)]; s.phase, s.ao, s.z, s.nz = [d["ex"][..., i] for i in range(4)]; s.idx, na, nb = d["idx"], d["na"], d["nb"]
        on = s.on = s.idx >= 0; V = s.V; a, b = np.zeros_like(V), np.zeros_like(V); s.team, s.kind, glass, s.lower = np.zeros_like(V), np.zeros(V.shape, np.uint8), np.zeros_like(V), np.zeros_like(on)
        yy, xx = np.mgrid[0:S, 0:S]; s.sheet = q
        def ramp(name, v): r = np.array(s.ramps[name], np.float32); return np.interp(v, r[:, 0], r[:, 1]).astype(np.float32), np.interp(v, r[:, 0], r[:, 2]).astype(np.float32)
        s.across = lambda c: ((xx if c["rot"] else yy) - (c["x"] if c["rot"] else c["y"])) / c["s"]           # metres from the chart's lower edge
        for c in s.CH:
            m = s.idx == c["id"]; mat = c["mat"]; s.lower |= m if hero.lower(c) else False; kind = hero.player(c)
            if kind: s.team[m] = 1; s.kind[m] = kind
            if kind == CRYSTAL: continue
            if mat in ("neon", "crystal"): glass[m] = .50 + .50 * smooth(.15, .95, q.N[m] @ np.array((-.45, -.55, .70)) / 1.0) if q.N[m].any() else 1; continue
            a[m], b[m] = ramp(hero.ramp(c), V[m])
            if hero.INLAY and hero.inlaid(c): t = np.clip(s.light[m] * 1.5, 0, 1); ga, gb = ramp(hero.INLAY, V[m]); a[m] += (ga - a[m]) * t; b[m] += (gb - b[m]) * t           # light lines are inlays of another metal
            if mat in hero.PATINA: p = smooth(.30, .85, (1 - s.ao[m]) * 1.05 + na[m] * .16) * (1 - smooth(.42, .62, V[m])) * .60; a[m] += (hero.PATINA_COLOUR[0] - a[m]) * p; b[m] += (hero.PATINA_COLOUR[1] - b[m]) * p
            hero.recolour(s, c, m, a, b, ramp)
        hero.recolour(s, None, None, a, b, ramp)
        sat = .62 + .46 * smooth(*hero.CLIMBS, s.z); a *= sat; b *= sat; a += 2.3 * na * on; b += 3.2 * nb * on            # quieter at the feet, richer up top; the hue wanders with the brush
        s.team *= 1 - np.where(s.kind == CLOTH, np.clip(s.light * 1.5, 0, 1), 0) - np.where(s.kind == TRIM, np.clip(s.dark * 1.1, 0, 1), 0)
        core = np.maximum(s.neon, glass); hero.quieter(s, core); s.core = core; hal = np.zeros_like(V)
        for c in s.CH:                                        # a soft halo round every glowing line, inside its own chart
            w, h = (c["h"], c["w"]) if c["rot"] else (c["w"], c["h"]); x0, y0 = max(int(c["x"]) - 4, 0), max(int(c["y"]) - 4, 0); x1, y1 = min(int(c["x"] + w * c["s"]) + 5, S), min(int(c["y"] + h * c["s"]) + 5, S); t = core[y0:y1, x0:x1]
            if t.max() < .05: continue
            k = c["s"] * .010; f = .60 * cv2.GaussianBlur(t, (0, 0), k) + .55 * cv2.GaussianBlur(t, (0, 0), k * 2.6) + .45 * cv2.GaussianBlur(t, (0, 0), k * 6); m = s.idx[y0:y1, x0:x1] == c["id"]; hal[y0:y1, x0:x1][m] = f[m]
        s.halo = np.clip(hal, 0, 1) * on; cg = np.clip(d["edge"] * 5.5 + s.light * .55, 0, 1); s.glint = np.where(s.kind == CRYSTAL, np.clip(cv2.GaussianBlur(cg, (0, 0), 1.2) * 1.15, 0, 1), 0).astype(np.float32)
        gl = hero.GLOW; t = np.clip(s.halo * .75, 0, 1); a += (round(gl[1] * .714) - a) * t; b += (round(gl[2] * .792) - b) * t
        L = V * 100; t = np.clip(core * 1.15, 0, 1); L = L + (np.maximum(L, 66 + 20 * np.where(glass > 0, core, .7)) - L) * t; a += (round(gl[1] * .929) - a) * t; b += (round(gl[2] * .792) - b) * t
        s.L = L; s.lin = fit(L.astype(np.float32), a, b); s.lab = np.stack([L, a, b], -1)
        fac = np.zeros(len(s.CH) + 1, np.float32); fac[:-1] = [hero.TAKES_GLOW.get(c["mat"], 0) for c in s.CH]; x = np.maximum(q.LAMP, 0); s.spill = np.clip(x / (x + 1.05) * fac[s.idx] * (s.kind != CRYSTAL) * ~s.lower, 0, 1).astype(np.float32)

    def tint(s, hx):
        T = hexlin(hx); V = s.V; rgb = s.lin.copy(); Y = lambda v: ((v * 100 + 16) / 116) ** 3; lum = float(T @ (.2126, .7152, .0722)); mx = max(T.max(), .02)
        t = np.clip((V - .635) / .30, 0, 1)[..., None]; Bv = T / mx * min(1, 1.12 * mx ** .45); w = .13 + .42 * lum ** .5; lo, hi, md = T * (.55 - .32 * lum), Bv + (1 - Bv) * w, (T + (Bv - T) * .38) * (1 - .33 * lum)     # crystal: a deep, a true and a pale tone
        cr = lo + (md - lo) * np.clip(t * 2, 0, 1); cr = cr + (hi - cr) * smooth(.5, 1, t); cr = cr + (1 - cr) * (s.glint * .80)[..., None]
        cl = T * (Y(V) / Y(.51))[..., None]; tb = T * (Y(V) / Y(.72))[..., None] + .02
        if lum < .05: cl = cl + (.05 - lum) * .45; tb = tb + .012                                 # black and brown keep their folds
        col = np.where((s.kind == CRYSTAL)[..., None], cr, np.where((s.kind == TRIM)[..., None], tb, cl)); rgb = rgb + (np.clip(col, .0025, .90) - rgb) * s.team[..., None]
        cy = lab2lin(*[np.float32(q) for q in s.hero.GLOW]); e = (cy * 1.15 + .10) * (s.core * 1.10)[..., None] + cy * (s.halo * .42)[..., None]
        g = T / mx; g = g * max(.35, T.max() ** .5) * (1 - .45 * lum); e = e + (cr * .56 * (1 - .50 * lum)) * (s.kind == CRYSTAL)[..., None] + g * (s.spill * .38)[..., None]
        return rgb, np.clip(e, 0, 1.6)

    def unity(s, folder, name):
        """The three sheets the shader TWB/Ledger/Body reads: colour; glow (R lines, G halo and glints, B light the glow throws); mask (R player, G kind, B phase)."""
        u8 = lambda x: (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8); t = s.team[..., None]; Y = ((s.V * 100 + 16) / 116) ** 3; alb = u8(srgb_enc(s.lin * (1 - t) + Y[..., None] * t)); folder.mkdir(parents=True, exist_ok=True)
        kind = np.where(s.kind == CRYSTAL, 1.0, np.where(s.kind == TRIM, .62, np.where(s.kind == CLOTH, .30, 0))) * (s.team > .02)
        cv2.imwrite(str(folder / f"{name}_Albedo.png"), alb[..., ::-1]); cv2.imwrite(str(folder / f"{name}_Glow.png"), np.stack([u8(s.spill), u8(np.where(s.kind == CRYSTAL, s.glint, s.halo)), u8(s.core)], -1)); cv2.imwrite(str(folder / f"{name}_Mask.png"), np.stack([u8(s.phase), u8(kind), u8(s.team)], -1))
        q = alb[s.on]; print("sheets for Unity in", folder, "darkest channel", q.min(), "lightest", q.max())
