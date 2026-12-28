"""peek.py - a look at a model's bare shape in a second: flat faces, ridges light, borders of pieces dark. Also from the very
place the concept sheet shows it from, beside the sheet and laid over it.

    python peek.py crystalling out.png [concept | views | top]"""
import ctypes, importlib, math, os, subprocess, sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from facets import A, unit
SHEET = HERE + "/concept/creatures_2026-12-27.png"

# how the sheet looks at each: (turn of the creature, from how high, pixels a metre, where the middle of the ground under it is), box of the sheet
CONCEPT = dict(crystalling=((45, 23, 242.4, (0, 0)), (20, 300, 500, 720)), veilstinger=((42, 22, 219.6, (0, 0)), (500, 150, 960, 740)), godsplinter=((130, 22, 119, (0, 0)), (880, 170, 1414, 720)))


def library():
    so = os.path.join(os.environ.get("TWB_WORK", "/tmp"), "libpeek.so"); src = HERE + "/peek.c"
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(src): subprocess.run(["gcc", "-O3", "-march=native", "-shared", "-fPIC", src, "-o", so, "-lm"], check=True)
    return ctypes.CDLL(so)


ptr = lambda a: a.ctypes.data_as(ctypes.c_void_p)


def triangles(body, scale=1.):
    """Corners, piece, face of every triangle, and what its piece is made of."""
    T, who, face, mat = [], [], [], []; n = fc = 0
    for p in body.parts:
        for q in p.pieces:
            for f in q.F:
                for k in range(1, len(f) - 1): T.append((q.V[f[0]], q.V[f[k]], q.V[f[k + 1]])); who.append(n); face.append(fc); mat.append(q.mat)
                fc += 1
            n += 1
    return np.array(T) * scale, np.array(who), np.array(face), np.array(mat)


def view(turn_, high):
    """Two directions on the picture (right, down) and the one to the eye. turn_: where the creature looks, 0 to the right, 90 at us."""
    f, e = math.radians(turn_), math.radians(high); fwd = A(math.cos(f), math.sin(f)); rgt = A(-math.sin(f), math.cos(f))                  # (to the right, towards us) of z and of x
    X = A(rgt[0], 0, fwd[0]); G = A(rgt[1], 0, fwd[1]); return X, G * math.sin(e) - A(0, math.cos(e), 0), G * math.cos(e) + A(0, math.sin(e), 0)


TINT = dict(opal=(.74, .84, .90), limb=(.62, .70, .84), needle=(.66, .70, .86), blade=(.72, .90, .94), claw=(.86, .78, .90), lance=(.70, .90, .96), shard=(.80, .88, .98), crystal=(.50, .78, .76), talon=(.45, .55, .56), hook=(.80, .66, .58), joint=(.25, .26, .38), eye=(.8, 1., 1.), glow=(.9, .95, 1.), shell=(.40, .52, .50), rim=(.24, .30, .32), horn=(.62, .88, .90), prism=(.68, .86, .95))


def draw(body, turn_, high, ppm, at, size, ss=3, back=(.27, .31, .34)):
    lib = library(); T, who, face, mat = triangles(body); W, H = size[0] * ss, size[1] * ss; X, Yv, Z = view(turn_, high); P = np.stack([T @ X * ppm * ss + at[0] * ss, T @ Yv * ppm * ss + at[1] * ss, T @ Z], -1).astype(np.float32)
    tri = np.empty(W * H, np.int32); bc = np.empty(2 * W * H, np.float32); dep = np.empty(W * H, np.float32); P = np.ascontiguousarray(P); lib.front(W, H, len(T), ptr(P), ptr(tri), ptr(bc), ptr(dep)); tri = tri.reshape(H, W); dep = dep.reshape(H, W)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); n = np.where((n @ Z)[:, None] < 0, -n, n); L = unit(A(-.35, .85, .45) @ np.stack([X, A(0, 1, 0), Z])) if False else unit(-.5 * X - .9 * Yv + .35 * Z)
    v = np.clip(.5 + .5 * (n @ L), 0, 1); c = np.array([TINT.get(m, (.7, .7, .7)) for m in mat]) * (.30 + .85 * v[:, None] ** 1.4); im = np.where(tri[..., None] >= 0, c[tri], np.array(back)); w = np.where(tri >= 0, who[tri], -1); f = np.where(tri >= 0, face[tri], -1)
    for ax in (0, 1):
        a = np.roll(f, 1, ax) != f; im = np.where((a & (np.roll(w, 1, ax) == w))[..., None], np.minimum(im * 1.25 + .10, 1), im)
    ink = np.zeros_like(tri, bool)
    for ax in (0, 1):
        for d in (1, -1): ink |= np.roll(w, d, ax) != w
        for d in (2, -2): ink |= (np.roll(tri, d, ax) >= 0) != (tri >= 0)
    im[ink & (tri >= 0)] = (.09, .10, .18); im = im.reshape(size[1], ss, size[0], ss, 3).mean((1, 3)); return im, tri.reshape(H, W)[ss // 2::ss, ss // 2::ss] >= 0


class Painted:
    """A creature with its paint, in the light the review page and the game give it, as near as a quick look needs."""
    def __init__(s, kind, folder):
        import cv2
        d = np.load(f"{folder}/{kind}_model.npz"); s.T, s.uv, s.N, s.who, s.facet = d["V"][d["T"]], d["uv"][d["T"]], d["N"][d["tf"]], d["piece"][d["tf"]], d["facet"][d["tf"]]; s.vein = (d["vein"][s.who] > 0).astype(np.float32); s.charge = .1
        s.c = cv2.cvtColor(cv2.imread(f"{folder}/{kind}_colour.png"), cv2.COLOR_BGR2RGB).astype(np.float32) / 255; s.k = cv2.cvtColor(cv2.imread(f"{folder}/{kind}_mask.png", cv2.IMREAD_UNCHANGED), cv2.COLOR_BGRA2RGBA).astype(np.float32) / 255

    def draw(s, turn_, high, ppm, at, size, ss=3, back=(.27, .31, .34), sun=None, grey=False, pose=None):
        import cv2
        lib = library(); T = s.T if pose is None else pose(s.T); W, H = size[0] * ss, size[1] * ss; X, Yv, Z = view(turn_, high); P = np.ascontiguousarray(np.stack([T @ X * ppm * ss + at[0] * ss, T @ Yv * ppm * ss + at[1] * ss, T @ Z], -1).astype(np.float32))
        tri = np.empty(W * H, np.int32); bc = np.empty(2 * W * H, np.float32); dep = np.empty(W * H, np.float32); lib.front(W, H, len(T), ptr(P), ptr(tri), ptr(bc), ptr(dep)); on = np.flatnonzero(tri >= 0)
        if not len(on): im = np.empty((size[1], size[0], 3)); im[:] = back; return im
        k = tri[on]; u, v = bc[2 * on], bc[2 * on + 1]
        n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12); n = np.where((n @ Z)[:, None] < 0, -n, n)[k].astype(np.float32); q = (s.uv[k] * np.stack([u, v, 1 - u - v], 1)[..., None]).sum(1); h, w = s.c.shape[:2]
        def tex(im): x, y = q[:, 0] * w - .5, (1 - q[:, 1]) * h - .5; return cv2.remap(im, x.astype(np.float32).reshape(-1, 1)[:, :], y.astype(np.float32).reshape(-1, 1), cv2.INTER_LINEAR)[:, 0] if len(x) < 32000 else np.concatenate([cv2.remap(im, x[i:i + 32000].astype(np.float32).reshape(-1, 1), y[i:i + 32000].astype(np.float32).reshape(-1, 1), cv2.INTER_LINEAR)[:, 0] for i in range(0, len(x), 32000)])
        c, m = tex(s.c), tex(s.k); c = c ** 2.2; S = unit(-.45 * X - .80 * Yv + .55 * Z) if sun is None else unit(sun); nl = n @ S; nv = np.clip(n @ Z, 0, 1); up = n[:, 1]
        d = np.clip(.5 + .5 * nl, 0, 1) ** 1.8; light = np.outer(d, (.84, .80, .74)) + np.outer(.5 + .5 * up, (.30, .345, .43)) + np.outer(.5 - .5 * up, (.20, .19, .27)); o = c * light
        hv = unit(S + Z); sp = np.clip(n @ hv, 0, 1) ** 28 * m[:, 1] * .55; o += sp[:, None] * (np.array([.80, .95, 1.]) * .6 + c * .8); rim = (1 - nv) ** 3 * (.35 + .65 * np.clip(up, 0, 1)) * m[:, 3]; o += rim[:, None] * np.array([.30, .62, .78]) * .55
        m = m.copy(); on_ = s.vein[k]; lit_ = np.clip((s.charge - .15) / .85, 0, 1.3); m[:, 0] = m[:, 0] * (1 - on_) + m[:, 0] * on_ * lit_ * 1.5; c = c * (1 - on_[:, None] * m[:, :1]) + on_[:, None] * m[:, :1] * np.array([.52, .20, 1.])
        w = np.cos((nv * 2.6 + s.facet[k] * .37) * 6.2832); o *= 1 + np.stack([.26 * w, -.10 * w, .08 * w * w - .04], 1) * m[:, 2:3]; o += m[:, :1] ** 1.5 * (c * .75 + np.array([.10, .28, .32]) * (1 - on_[:, None]) + np.array([.26, .06, .42]) * on_[:, None])
        im = np.empty((H * W, 3), np.float32); im[:] = np.array(back) ** 2.2; im[on] = o; im = im.reshape(H, W, 3); tri = tri.reshape(H, W); who = np.where(tri >= 0, s.who[tri], -1); dep = dep.reshape(H, W); ink = np.zeros((H, W), bool); edge = np.zeros((H, W), bool)
        for ax in (0, 1):
            for dd in (1, -1): ink |= (np.roll(who, dd, ax) != who) & (np.abs(np.roll(dep, dd, ax) - dep) > .008)
            for dd in range(1, max(2, round(ppm * ss * .0062)) + 1): edge |= ((np.roll(tri, dd, ax) >= 0) | (np.roll(tri, -dd, ax) >= 0)) & (tri < 0)
        im[(ink & (tri >= 0)) | edge] = (.010, .011, .030); g = np.zeros((H, W, 3), np.float32); g.reshape(-1, 3)[on] = np.maximum(o - .85, 0) + m[:, :1] * (c * .30 + np.array([.02, .10, .12])); im = im + cv2.GaussianBlur(g, (0, 0), ppm * ss * .020) * .55 + cv2.GaussianBlur(g, (0, 0), ppm * ss * .06) * .45
        im = im.reshape(size[1], ss, size[0], ss, 3).mean((1, 3)); im = np.clip(im, 0, None); im = np.where(im > .8, .8 + .2 * (1 - np.exp(-(im - .8) / .2)), im) ** (1 / 2.2)
        if grey: im = np.repeat((im @ np.array([.2126, .7152, .0722]))[..., None], 3, 2)
        return im


def concept(kind, thing, s=2., lay=True, **kw):
    (tn, hi, ppm, _), box = CONCEPT[kind]; sheet = Image.open(SHEET).convert("RGB").crop(box); w, h = int(sheet.width * s), int(sheet.height * s); sheet = np.asarray(sheet.resize((w, h), Image.LANCZOS), float) / 255
    X, Yv, _ = view(tn, hi); o, px = PIN[kind]; o = np.asarray(o, float); at = ((px[0] - box[0]) * s - o @ X * ppm * s, (px[1] - box[1]) * s - o @ Yv * ppm * s)      # one point of the creature is held to one of the sheet
    if isinstance(thing, Painted): return np.concatenate([sheet, thing.draw(tn, hi, ppm * s, at, (w, h), 2, **kw)], 1)
    im, on = draw(thing, tn, hi, ppm * s, at, (w, h), 2); e = np.zeros((h, w), bool)
    for ax in (0, 1): e |= np.roll(on, 1, ax) != on
    lines = im * .5 + sheet * .5; lines[e] = (1, .2, .1); return np.concatenate([sheet, im, lines], 1)


# a point of the creature and where the sheet has it
PIN = dict(crystalling=((0, .406, .545), (342.3, 540.3)), veilstinger=((0, 0, 0), (677.5, 658.8)), godsplinter=((0, 0, 0), (1164, 583.7)))


def views(thing, T, S=620, seen=((0, 8), (90, 10), (125, 35), (-60, 30), (90, 89)), **kw):
    lo, hi = T.reshape(-1, 3).min(0), T.reshape(-1, 3).max(0); ppm = S * .80 / max(np.ptp(T.reshape(-1, 3), 0).max(), 1e-6); mid = (lo + hi) / 2; row = []
    for tn, hg in seen:
        X, Yv, _ = view(tn, hg); at = (S / 2 - mid @ X * ppm, S / 2 - mid @ Yv * ppm); row.append(thing.draw(tn, hg, ppm, at, (S, S), 2, **kw) if isinstance(thing, Painted) else draw(thing, tn, hg, ppm, at, (S, S), 2)[0])
    return np.concatenate(row, 1)


def small(thing, ppm=62, S=(1240, 300), ground=(.33, .36, .27), ways=8):
    """As the player sees it: from the game's height, at the game's size, in colour and in greys, looking eight ways."""
    row = []
    for grey in (False, True):
        W = S[0] // ways; row.append(np.concatenate([thing.draw(360 / ways * i + 20, 52, ppm, (W / 2, S[1] / 2 + 10), (W, S[1]), 3, back=ground, grey=grey) for i in range(ways)], 1))
    return np.concatenate(row, 1)


if __name__ == "__main__":
    kind, out = sys.argv[1:3]; what = sys.argv[3:] or ["concept", "views"]; rows = []; paint = next((w[6:] for w in what if w.startswith("paint=")), None); body = importlib.import_module(kind).build(); T = triangles(body)[0]
    print(kind, len(body.parts), "parts", sum(len(p.pieces) for p in body.parts), "pieces", len(T), "triangles, from", np.round(T.reshape(-1, 3).min(0), 2), "to", np.round(T.reshape(-1, 3).max(0), 2)); thing = Painted(kind, paint) if paint else body
    if "concept" in what: rows.append(concept(kind, thing))
    if "views" in what: rows.append(views(thing, T))
    if "three" in what: rows.append(views(thing, T, 700, ((130, 30), (-50, 34), (20, 14))))
    if "small" in what: rows.append(small(thing) if kind != "godsplinter" else np.concatenate([x for x in np.split(small(thing, S=(2480, 440), ways=6), 2, 1)], 0))
    for w in what:                                                               # close=x,y,z,turn,height,metres across: a part from near by
        if w.startswith("close="):
            x, y, z, tn, hg, m = map(float, w[6:].split(",")); S = 1300; X, Yv, _ = view(tn, hg); k = S / m; q = A(x, y, z); rows.append(thing.draw(tn, hg, k, (S / 2 - q @ X * k, S / 2 - q @ Yv * k), (S, S), 2))
    w = max(r.shape[1] for r in rows); im = np.concatenate([np.pad(r, ((0, 0), (0, w - r.shape[1]), (0, 0))) for r in rows], 0); Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).save(out)
