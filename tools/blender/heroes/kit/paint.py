"""paint.py: paints light and dark. Lightness is what the eye sees, 0 black to 1 white; colour is added later without changing it.

The order matters, big to small: a slope of light from the piece's foot to its top, light from above, shade between the pieces, bands of
reflection on metal, three passes of brush strokes, drawn lines, lit and worn edges, and the glowing lines last.
"""
import math, pickle, time
import cv2
import numpy as np
from .brush import F, I, LIB
try: import cairo                                             # pycairo: Windows brings its own drawing library this way
except ImportError: import cairocffi as cairo

TAU = math.tau

# how strong and how wide (metres) a lit edge is, by material; a hero can change it
EDGE = dict(gold=(.21, .017), brass=(.17, .016), bronze=(.16, .016), steel=(.15, .013), iron=(.09, .012), board=(.13, .018), page=(.08, .010), ivory=(.08, .010), tab=(.10, .010), cloth=(.08, .014), linen=(.07, .012), leather=(.12, .012),
            wood=(.11, .012), skin=(.03, .008), hair=(.05, .008), bone=(.10, .010), crystal=(.05, .012), neon=(0, .01))
METAL = dict(brass=1.0, gold=1.15, bronze=1.0, steel=1.1, iron=.55)                             # how much a metal mirrors the sky
CALM_BRUSH = dict(crystal=.45, neon=.45, tab=.45, ivory=.45, skin=.35, brass=.55, gold=.55, bronze=.55, steel=.55, iron=.55, page=.55, board=.6)
WORN = ("gold", "brass", "bronze", "board", "leather", "wood")                                # their edges chip
STROKES = ((.20, .070, .040, .85, 2.0), (.115, .036, .034, .80, 2.0), (.060, .018, .026, .65, 1.3))   # length, width, change of light, cover, how many


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


class Art:
    """Drawn lines, in the metres of the chart they are on. Layers: dark, light, neon (glows), phase (when the glow's pulse passes)."""
    def __init__(s, size): s.size = size; s.L = {k: cairo.ImageSurface(cairo.FORMAT_A8, size, size) for k in ("dark", "light", "neon", "phase")}; s.C = {k: cairo.Context(v) for k, v in s.L.items()}; s.ph = (.5, .5)

    def on(s, layer, c):
        x = s.C[layer]; x.identity_matrix(); x.reset_clip(); w, h = (c["h"], c["w"]) if c["rot"] else (c["w"], c["h"])
        x.rectangle(c["x"] - 3, c["y"] - 3, w * c["s"] + 6, h * c["s"] + 6); x.clip()
        x.set_matrix(cairo.Matrix(0, c["s"], c["s"], 0, c["x"], c["y"]) if c["rot"] else cairo.Matrix(c["s"], 0, 0, c["s"], c["x"], c["y"])); x.set_line_cap(cairo.LINE_CAP_ROUND); x.set_line_join(cairo.LINE_JOIN_ROUND); return x

    def line(s, layer, c, pts, w, a=1.0, close=False):
        x = s.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.set_line_width(w); x.move_to(*pts[0]); [x.line_to(*p) for p in pts[1:]]
        if close: x.close_path()
        x.stroke()
        if layer == "neon": s._mark(c, pts + ([pts[0]] if close else []), w)

    def _mark(s, c, pts, w):
        """Write the phase (0 at the source of the glow, 1 at its far end) along a glowing line."""
        x = s.on("phase", c); x.set_operator(cairo.OPERATOR_SOURCE); x.set_line_width(w * 3.4 + .012); n = max(len(pts) - 1, 1)
        for i, (p, q) in enumerate(zip(pts, pts[1:])): x.set_source_rgba(0, 0, 0, s.ph[0] + (s.ph[1] - s.ph[0]) * (i + .5) / n); x.move_to(*p); x.line_to(*q); x.stroke()

    def fade(s, layer, c, pts, w, a0, a1):
        """A line whose strength runs from a0 to a1."""
        keep = s.ph; n = max(len(pts) - 1, 1)
        for i, (p, q) in enumerate(zip(pts, pts[1:])): s.ph = (keep[0] + (keep[1] - keep[0]) * i / n, keep[0] + (keep[1] - keep[0]) * (i + 1) / n); s.line(layer, c, [p, q], w, a0 + (a1 - a0) * i / max(len(pts) - 2, 1))
        s.ph = keep

    def dot(s, layer, c, p, r, a=1.0, ring=0):
        x = s.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.new_path(); x.arc(p[0], p[1], r, 0, TAU)
        if ring: x.set_line_width(ring); x.stroke()
        else: x.fill()
        if layer == "neon": x = s.on("phase", c); x.set_operator(cairo.OPERATOR_SOURCE); x.set_source_rgba(0, 0, 0, s.ph[1]); x.new_path(); x.arc(p[0], p[1], r + .02, 0, TAU); x.fill()

    def groove(s, c, pts, w, neon=.42, a=1.0, a1=None):
        """A cut channel: a dark bed with a glowing core."""
        a1 = a if a1 is None else a1; s.fade("dark", c, pts, w * 1.9, .85, .85 * a1 / max(a, .01)); s.fade("neon", c, pts, w * neon * 1.5, a, a1)

    def sign(s, layer, c, strokes, p, size, a=1.0, ang=0.0, flip=(1, -1), width=.10):
        """A sign drawn in a square of 1 by 1. strokes(context) draws it."""
        x = s.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.translate(*p); x.rotate(ang); x.scale(size * flip[0], size * flip[1]); x.translate(-.5, -.5); x.set_line_width(width); strokes(x)

    def rivet(s, c, p, r=.018, a=.75): s.dot("dark", c, p, r * 1.25, a); s.dot("light", c, (p[0] - r * .15, p[1] + r * .2), r * .8, a)

    def text(s, layer, c, t, p, size, font="Gelasio", bold=True, a=1.0, ang=0.0, flip=(1, 1)):
        x = s.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.select_font_face(font, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_BOLD if bold else cairo.FONT_WEIGHT_NORMAL)
        x.translate(*p); x.rotate(ang); x.scale(*flip); x.set_font_size(size); e = x.text_extents(t); x.move_to(-e[0] - e[2] / 2, -e[1] - e[3] / 2); x.show_text(t)

    def get(s, k): su = s.L[k]; su.flush(); return np.frombuffer(su.get_data(), np.uint8).reshape(s.size, su.get_stride())[:, :s.size].astype(np.float32) / 255


def inset(poly, d):
    """An outline drawn d metres inside its edge."""
    n = len(poly); ar = sum(poly[i][0] * poly[(i + 1) % n][1] - poly[(i + 1) % n][0] * poly[i][1] for i in range(n)); sg = 1 if ar > 0 else -1; out = []
    for i in range(n):
        p, a, b = np.array(poly[i]), np.array(poly[i - 1]), np.array(poly[(i + 1) % n]); u, v = (p - a) / np.linalg.norm(p - a), (b - p) / np.linalg.norm(b - p); n1, n2 = np.array((-u[1], u[0])) * sg, np.array((-v[1], v[0])) * sg
        m = n1 + n2; m /= max(np.linalg.norm(m), 1e-6); out.append(tuple(p + m * d / max(.35, m @ n1)))
    return out


class Sheet:
    """What the bake knows, and the painting as it grows. A hero's surface() gets one of these."""
    def __init__(s, hero):
        d = np.load(hero.atlas / "geo.npz"); k = pickle.load(open(hero.atlas / "charts.pkl", "rb")); s.P, s.N, s.ID, s.AO, s.LAMP = [d[q] for q in ("P", "N", "ID", "AO", "LAMP")]; s.seg, s.sid, s.sgn = d["seg"], d["sid"], d["sgn"]; s.CH, s.zr, s.size, s.info = k["charts"], k["zr"], k["size"], k; s.V = None
    def chart(s, name): return next(c for c in s.CH if c["name"] == name)
    def z(s, c): return next(s.zr[x] for x in (c["part"], c["part"] + "_0", c["part"] + "0") if x in s.zr)
    def at(s, c):
        """Texels of a chart: rows, columns, and u, v in metres."""
        yy, xx = np.nonzero(s.ID == c["id"]); return (yy, xx, *(((yy - c["y"]) / c["s"], (xx - c["x"]) / c["s"]) if c["rot"] else ((xx - c["x"]) / c["s"], (yy - c["y"]) / c["s"])))


def _strokes(rs, CH, S, ID, src, dst, seed, ln, wd, jit, al, cov):
    st, si = [], []
    for c in CH:
        w, h = (c["h"], c["w"]) if c["rot"] else (c["w"], c["h"]); w, h = w * c["s"], h * c["s"]; a, b = ln * c["s"], wd * c["s"]; m = int(cov * w * h / (a * b)) + 2
        plane = c.get("kind") in ("gear", "cap", "plate", "isle"); ang = rs.uniform(0, math.pi, m) if plane else rs.normal(math.pi / 2 if c["rot"] else 0, .22, m)
        if c["mat"] in METAL and not plane: ang = ang + math.pi / 2                                # across the form reads as hammered metal
        if c.get("kind") in ("crystal", "gem"): ang = rs.normal(0 if c["rot"] else math.pi / 2, .15, m)
        j = jit * CALM_BRUSH.get(c["mat"], 1)
        st.append(np.stack([c["x"] + rs.uniform(0, w, m), c["y"] + rs.uniform(0, h, m), ang, a * rs.uniform(.6, 1.35, m), b * rs.uniform(.6, 1.35, m), rs.normal(0, j, m), np.full(m, al)], 1)); si.append(np.full(m, c["id"]))
    st = np.concatenate(st).astype(np.float32); si = np.concatenate(si).astype(np.int32); o = rs.permutation(len(st)); st, si = st[o].copy(), si[o].copy(); LIB.strokes(len(st), F(st), I(si), S, I(ID), F(src), F(dst), seed)


def paint(hero, seed=5):
    t0 = time.time(); q = Sheet(hero); P, N, ID, AO, CH, S = q.P, q.N, q.ID, q.AO, q.CH, q.size
    for c in CH:                                              # turned pieces: the same light all the way round, so a repeat shows no seam
        if c.get("kind") in ("lathe", "rim") and c["part"] not in hero.NOT_ROUND:
            w, h = (c["h"], c["w"]) if c["rot"] else (c["w"], c["h"]); y0, x0 = int(c["y"]), int(c["x"]); y1, x1 = min(S, y0 + int(h * c["s"]) + 2), min(S, x0 + int(w * c["s"]) + 2); ax = 0 if c["rot"] else 1
            m = (ID[y0:y1, x0:x1] == c["id"]); n = np.maximum(m.sum(ax, keepdims=True), 1)
            for A_ in (P, N): b = A_[y0:y1, x0:x1]; b[:] = np.where(m[..., None], (b * m[..., None]).sum(ax, keepdims=True) / n[..., None], b)
            b = AO[y0:y1, x0:x1]; b[:] = np.where(m, (b * m).sum(ax, keepdims=True) / n, b)
    lo, hi, z0, z1, deep = [np.zeros(len(CH) + 1, np.float32) for _ in range(5)]
    for c in CH: i = c["id"]; lo[i], hi[i] = hero.value(c); z0[i], z1[i] = q.z(c); deep[i] = hero.shade(c)
    on = ID >= 0; g = np.clip((P[..., 2] - z0[ID]) / np.maximum(z1[ID] - z0[ID], .02), 0, 1); V = lo[ID] + (hi[ID] - lo[ID]) * (g * g * (3 - 2 * g))
    nz = N[..., 2]; V = V + np.where(nz > 0, .060 * nz, .050 * nz) * (.5 + V); ao = np.clip(AO, 0, 1) ** .8; V *= 1 - deep[ID] * (1 - ao)
    q.V = V; extra = hero.surface(q) or {}; V = q.V           # crystals, dials, folds: what a slope of light cannot do
    key = np.array((-.45, -.55, .70)); key = key / np.linalg.norm(key); nl = N @ key
    for c in CH:                                              # metal mirrors a bright sky, a dark horizon and a little ground
        k = METAL.get(c["mat"], 0)
        if not k: continue
        m = ID == c["id"]; a, w = nl[m], N[m][:, 2]; e = .15 * smooth(.62, .93, a) - .075 * np.exp(-((w - .05) / .16) ** 2) + .045 * smooth(-.35, -.85, w); V[m] += k * e * (.35 + V[m]) * (.4 + .6 * ao[m])
    V = np.where(on, V, .3).astype(np.float32); rs = np.random.default_rng(seed); src = V.copy()
    for ln, wd, jit, al, cov in STROKES: _strokes(rs, CH, S, ID, src, V, seed, ln, wd, jit, al, cov)
    if "late" in extra: V = V + extra["late"]                 # broken planes stay crisp over the brushwork
    A = Art(S); hero.art(A, {c["name"]: c for c in CH}); D, Lt, Ne = A.get("dark"), A.get("light"), A.get("neon"); V = V * (1 - .70 * D); V = V + Lt * (.30 * (1 - V))
    seg, sid, sg = q.seg, q.sid, q.sgn; edge = {**EDGE, **hero.EDGE}; mat = [c["mat"] for c in CH]
    ks = np.array([edge[mat[i]][0] * hero.EDGE_PARTS.get(CH[i]["part"], 1) for i in sid], np.float32); ws = np.array([edge[mat[i]][1] * CH[i]["s"] for i in sid], np.float32); hero.edges(q, ks)
    calm = [c["id"] for c in CH if c["part"] in hero.CALM]     # big shells: their soft corners stay quiet
    for pos in (True, False):
        k = (sg > 0) == pos; a, b, w, kk = seg[k].copy(), sid[k].copy(), ws[k].copy() * (1 if pos else .9), (ks[k] * np.abs(sg[k]) ** np.where(np.isin(sid[k], calm), 1.7, .6)).astype(np.float32); E = np.zeros((S, S), np.float32)
        LIB.edges(len(a), F(a), I(b), F(w), F(kk), S, I(ID), F(E), seed + 3); V = V + E * (1.05 - V) * (.55 + .45 * ao) if pos else V * (1 - E * 1.6); Ep = E.copy() if pos else Ep
        if pos:                                               # chipped, brighter bits along worn edges
            Ew = np.zeros((S, S), np.float32); w2 = (w * 1.5).astype(np.float32); k2 = np.where(np.isin(b, [c["id"] for c in CH if c["mat"] in WORN and c["id"] not in calm]), .22, 0).astype(np.float32); LIB.edges(len(a), F(a), I(b), F(w2), F(k2), S, I(ID), F(Ew), seed + 41)
            ns = cv2.GaussianBlur(np.random.default_rng(8).normal(0, 1, (S, S)).astype(np.float32), (0, 0), 7); ns /= ns.std(); V = V + Ew * smooth(.7, 1.5, ns) * (1.0 - V)
    V = V + (hero.GLOW_VALUE - V) * Ne * .96; V = np.clip(V, .085, .915).astype(np.float32)       # no pure black, no pure white
    out = np.stack([V, Ne, D, Lt], -1).astype(np.float32).copy(); idx = ID.copy(); LIB.grow(S, 4, F(out), I(idx), 10); out[idx < 0] = (.2, 0, 0, 0)
    ex = np.stack([A.get("phase"), ao.astype(np.float32), P[..., 2], N[..., 2]], -1).astype(np.float32).copy(); idx = ID.copy(); LIB.grow(S, 4, F(ex), I(idx), 10)
    drift = []                                                # two fields of strokes that let the hue wander
    for k in range(2):
        f, st, si = np.zeros((S, S), np.float32), [], []
        for c in CH:
            w, h = (c["h"], c["w"]) if c["rot"] else (c["w"], c["h"]); w, h = w * c["s"], h * c["s"]; a, b = .15 * c["s"], .052 * c["s"]; m = int(2.4 * w * h / (a * b)) + 2
            st.append(np.stack([c["x"] + rs.uniform(0, w, m), c["y"] + rs.uniform(0, h, m), rs.normal(math.pi / 2 if c["rot"] else 0, .5, m), a * rs.uniform(.5, 1.5, m), b * rs.uniform(.5, 1.5, m), rs.normal(0, 1, m), np.full(m, .75)], 1)); si.append(np.full(m, c["id"]))
        st = np.concatenate(st).astype(np.float32); si = np.concatenate(si).astype(np.int32); o = rs.permutation(len(st)); st, si = st[o].copy(), si[o].copy(); z = np.zeros((S, S), np.float32); LIB.strokes(len(st), F(st), I(si), S, I(ID), F(z), F(f), seed + 9 + k); drift.append(f)
    if "edge" in extra: Ep = np.maximum(extra["edge"], Ep).astype(np.float32)
    np.savez(hero.atlas / "layers.npz", out=out, ex=ex, edge=Ep, na=drift[0], nb=drift[1], idx=idx); cv2.imwrite(str(hero.atlas / "value.png"), (to_srgb(out[..., 0]) * 255 + .5).astype(np.uint8))
    v = out[..., 0][ID >= 0]; print(f"painted in {time.time() - t0:.0f} s, lightness {100 * v.min():.1f} to {100 * v.max():.1f}"); return out


def to_srgb(V):
    """Lightness to a grey as pictures store it, 0 to 1."""
    L = np.asarray(V) * 100; Y = np.where(L > 8, ((L + 16) / 116) ** 3, L / 903.3); return np.where(Y <= .0031308, 12.92 * Y, 1.055 * Y ** (1 / 2.4) - .055)
