"""opal.py - paints a creature: from its Body to two pictures (colour, mask) and where every face lies on them. Runs in Linux
(painted_buildings/README.md says how that is set up); needs numpy, scipy, OpenCV and gcc.

    python opal.py crystalling <folder> [size]

What it paints follows Valve's Dota 2 character art guide: dark feet to a light top, contrast where the head and the weapons
are and rest elsewhere, few colours mixed from each other, the strongest colour in the smallest places, no pure black or white."""
import ctypes, importlib, json, math, os, subprocess, sys, time
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE]
from facets import A, unit
f32, i32 = np.float32, np.int32
ptr = lambda a: a.ctypes.data_as(ctypes.c_void_p)
F = lambda a: np.ascontiguousarray(a, f32)
I = lambda a: np.ascontiguousarray(a, i32)


def lib(src):
    os.makedirs(os.environ.get("TWB_WORK", "/tmp") + "/curse", exist_ok=True); so = "%s/curse/lib%s.so" % (os.environ.get("TWB_WORK", "/tmp"), os.path.basename(src)[:-2])
    if not os.path.exists(so) or os.path.getmtime(so) < os.path.getmtime(src): subprocess.run(["gcc", "-O3", "-march=native", "-shared", "-fPIC", "-fopenmp", src, "-o", so, "-lm"], check=True)
    return ctypes.CDLL(so)


# ── the model as arrays ──────────────────────────────────────────────────────────────────────────────────────────────

class Model:
    """Corners (each face its own), faces, the flat facets they form, the ridges between those."""

    def __init__(s, body, crease=8.):
        s.look = {}; s.body, s.pieces = body, [q for p in body.parts for q in p.pieces]; s.part = [i for i, p in enumerate(body.parts) for _ in p.pieces]
        s.V, s.t, s.faces, s.piece, s.N, s.facet, s.corner = [], [], [], [], [], [], []; E, s.off = [], [0]; nf = 0; lim = math.cos(math.radians(crease))
        for pi, q in enumerate(s.pieces):
            key, wid = {}, []
            for v in np.round(q.V * 1e5).astype(np.int64): wid.append(key.setdefault(tuple(v), len(key)))
            own, N, by = [], [], {}
            for f in q.F:
                P = q.V[f]; n = sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1)); own.append(f); N.append(unit(n))
                for a, b in zip(f, f[1:] + f[:1]): by.setdefault(tuple(sorted((wid[a], wid[b]))), []).append((len(own) - 1, a, b))
            up = list(range(len(own)))
            def root(i):
                while up[i] != i: i = up[i]
                return i
            for l in by.values():
                if len(l) == 2 and N[l[0][0]] @ N[l[1][0]] > lim: up[root(l[0][0])] = root(l[1][0])
            num = {r: i for i, r in enumerate(sorted({root(i) for i in range(len(own))}))}
            for l in by.values():
                if len(l) == 1 and q.edge: i, a, b = l[0]; E.append((*q.V[a], *q.V[b], q.edge * (.45 + .55 * max(0, .3 + .7 * N[i][1])), len(E) % 997))
                if len(l) != 2 or root(l[0][0]) == root(l[1][0]): continue
                (i, a, b), (j, *_) = l; ca, cb = q.V[own[i]].mean(0), q.V[own[j]].mean(0); out = (cb - ca) @ N[i] < 0; mid = unit(N[i] + N[j]); bend = 1 - N[i] @ N[j]
                crystal = q.mat in ("opal", "limb", "needle", "blade", "claw"); along = abs(unit(q.V[b] - q.V[a]) @ unit(A(*q.axis))); E.append((*q.V[a], *q.V[b], (min(1, (.22 + bend * 2.0) * (.40 + .75 * along) if crystal else .62 + bend * 1.6) * (.40 + .60 * max(0, .25 + .75 * mid[1] + .2 * mid[2]))) if out else 0., len(E) % 997))
            s.off.append(len(E))
            for i, w in enumerate(getattr(q.F, "look", None) or ()):
                if w: s.look[nf + num[root(i)]] = w
            for i, f in enumerate(own): a = len(s.V); s.V += list(q.V[f]); s.t += list(q.t[f]); s.faces.append(list(range(a, a + len(f)))); s.corner.append([wid[k] for k in f]); s.piece.append(pi); s.N.append(N[i]); s.facet.append(nf + num[root(i)])
            nf += len(num)
        s.V, s.t, s.N, s.E, s.piece, s.facet, s.nf = np.array(s.V), np.array(s.t), np.array(s.N), F(np.array(E).reshape(-1, 8)), np.array(s.piece), np.array(s.facet), nf
        s.T, s.tf = [], []
        for i, f in enumerate(s.faces):
            for k in range(1, len(f) - 1): s.T.append((f[0], f[k], f[k + 1])); s.tf.append(i)
        s.T, s.tf = np.array(s.T), np.array(s.tf)


def rectangle(p):
    """The turn that puts points into their smallest box."""
    from scipy.spatial import ConvexHull
    try: h = p[ConvexHull(p).vertices]
    except Exception: h = p
    e = np.roll(h, -1, 0) - h; best = None
    for a in np.unique(np.round(np.arctan2(e[:, 1], e[:, 0]) % (math.pi / 2), 3)):
        c, s = math.cos(a), math.sin(a); w = np.ptp(h @ np.array([[c, -s], [s, c]]), 0); k = w[0] * w[1]
        if best is None or k < best[0]: best = (k, c, s)
    c, s = best[1:]; return np.array([[c, -s], [s, c]])


WORTH = dict(joint=.42, rim=.62, glow=.35, shell=1.05, horn=1.15, prism=1.05, lance=1.15, eye=1.4, blade=1.15)


def unwrap(m, size, pad=3, cone=42., weight=lambda m, got: WORTH.get(m.pieces[m.piece[got[0]]].mat, 1.) * (.45 if np.mean([m.N[i][1] for i in got]) < -.75 else 1.)):
    """Faces that look about the same way stay together; all charts on one square, as large as they will go."""
    lim = math.cos(math.radians(cone)); charts = []; Ar = np.array([np.linalg.norm(sum(np.cross(m.V[f[k]] - m.V[f[0]], m.V[f[k + 1]] - m.V[f[0]]) for k in range(1, len(f) - 1))) / 2 for f in m.faces])
    for pi in range(len(m.pieces)):
        fs = np.flatnonzero(m.piece == pi); by, nb = {}, {i: set() for i in fs}
        for i in fs:
            f = m.corner[i]
            for a, b in zip(f, f[1:] + f[:1]): by.setdefault(tuple(sorted((a, b))), []).append(i)
        for l in by.values():
            for a in l: nb[a] |= set(l) - {a}
        left = set(fs)
        while left:
            s = max(left, key=lambda i: Ar[i]); d = m.N[s]
            for _ in range(2):
                got, todo = {s}, [s]
                while todo:
                    for j in nb[todo.pop()]:
                        if j in left and j not in got and m.N[j] @ d > lim: got.add(j); todo.append(j)
                e = unit(sum(m.N[i] * Ar[i] for i in got))
                if m.N[s] @ e > lim: d = e
            got = sorted(i for i in got if m.N[i] @ d > .5) or [s]; x = unit(np.cross([0, 1., 0] if abs(d[1]) < .9 else [1., 0, 0], d)); y = np.cross(d, x); q = [np.stack([m.V[m.faces[i]] @ x, m.V[m.faces[i]] @ y], 1) for i in got]; R = rectangle(np.concatenate(q)); q = [u @ R for u in q]; lo = np.min([u.min(0) for u in q], 0)
            charts.append((got, [u - lo for u in q], weight(m, got) if weight else 1.)); left -= set(got)
    box = np.array([np.max([u.max(0) for u in c[1]], 0) * c[2] for c in charts]); turn = box[:, 0] > box[:, 1]; w = np.where(turn, box[:, 1], box[:, 0]); h = np.where(turn, box[:, 0], box[:, 1]); order = np.argsort(-h, kind="stable"); L = lib(HERE + "/peek.c"); lo, hi, ok = 10., 6000., None
    for _ in range(15):
        s = math.sqrt(lo * hi); a, b = I(np.ceil(w * s) + 2 * pad + 1)[order], I(np.ceil(h * s) + 2 * pad + 1)[order]; X, Y = np.zeros(len(a), i32), np.zeros(len(a), i32)
        if L.pack(len(a), ptr(I(a)), ptr(I(b)), size, size, ptr(X), ptr(Y)): lo = s; ok = (s, X.copy(), Y.copy())
        else: hi = s
    s, x, y = ok; X, Y = np.zeros(len(x)), np.zeros(len(x)); X[order], Y[order] = x, y; uv = np.zeros((len(m.V), 2))
    for k, c in enumerate(charts):
        for i, u in zip(c[0], c[1]):
            q = u * c[2] * s
            if turn[k]: q = np.stack([box[k, 1] * s - q[:, 1], q[:, 0]], 1)
            uv[m.faces[i]] = (q + [X[k] + pad + .5, Y[k] + pad + .5]) / size
    print("  %d charts, %.0f texels a metre" % (len(charts), s)); return uv, s


# ── every texel ──────────────────────────────────────────────────────────────────────────────────────────────────────

class Skin:
    def __init__(s, m, uv, size, dens, far=.30, near=.045, rays=40, fine=2):
        s.fine, size, dens = fine, size * fine, dens * fine; O, B = lib(HERE + "/opal.c"), lib(HERE + "/../resource_nodes/bake.c"); s.O, s.B, s.size, s.m, s.dens = O, B, size, m, dens; tri, bc = np.empty(size * size, i32), np.empty(2 * size * size, f32); t0 = time.time()
        B.raster.argtypes = [ctypes.c_int] * 3 + [ctypes.c_void_p, ctypes.c_float, ctypes.c_void_p, ctypes.c_void_p]; B.raster(size, size, len(m.T), ptr(F(uv[m.T].reshape(len(m.T), 6))), 2.6, ptr(tri), ptr(bc))
        s.where = np.flatnonzero(tri >= 0); k = tri[s.where]; u, v = bc[2 * s.where], bc[2 * s.where + 1]; w = np.stack([u, v, 1 - u - v], 1)[..., None]; s.face = m.tf[k]; s.piece = I(m.piece[s.face]); s.facet = m.facet[s.face]; s.P = F((m.V[m.T[k]] * w).sum(1)); s.N = F(m.N[s.face]); s.t = F((m.t[m.T[k]] * w[..., 0]).sum(1)); s.n = len(k)
        # light: one texel in four is traced, the others take it from their neighbours on the same face
        grid = np.full(size * size, -1, i32); grid[s.where] = np.arange(s.n); x, y = s.where % size, s.where // size; st = 2 * fine; have = ((x % st == 0) & (y % st == 0)); Vz, Tz = F(m.V[:, [0, 2, 1]]), I(m.T)
        def trace(which, reach, r):
            P, N = F(s.P[which][:, [0, 2, 1]]), F(s.N[which][:, [0, 2, 1]]); a, k_ = np.empty(len(P), f32), np.empty(len(P), f32); B.light.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_int, ctypes.c_int, ctypes.c_float, ctypes.c_float, ctypes.c_void_p, ctypes.c_void_p]
            B.light(ptr(Vz), len(Tz), ptr(Tz), ptr(P), ptr(N), len(P), r, reach, -.004, ptr(a), ptr(k_)); return a, k_
        M = lib(HERE + "/../resource_nodes/more.c"); M.spread.argtypes = [ctypes.c_int] * 2 + [ctypes.c_void_p] * 9 + [ctypes.c_int, ctypes.c_float]
        def lit(reach, r, soft):
            a, b, oa, ob = (np.zeros(s.n, f32) for _ in range(4)); q = np.flatnonzero(have); a[q], b[q] = trace(q, reach, r); need = np.zeros(s.n, np.uint8); M.spread(size, size, ptr(grid), ptr(s.piece), ptr(s.N), ptr(np.ascontiguousarray(have, np.uint8)), ptr(a), ptr(b), ptr(oa), ptr(ob), ptr(need), soft, soft * .5)
            q = np.flatnonzero(need); oa[q], ob[q] = trace(q, reach, r); return oa, ob
        s.ao, s.sky = lit(far, rays, 4 * fine); s.near, _ = lit(near, 24, 2 * fine); print("  %d texels, light %.1f s" % (s.n, time.time() - t0))

    def noise(s, P, oct_=3, seed=1): o = np.empty(len(P), f32); s.O.noise(len(P), ptr(F(P)), oct_, ctypes.c_uint(seed), ptr(o)); return o
    def cells(s, P, seed=1): a, b, w = (np.empty(len(P), f32) for _ in range(3)); s.O.cells(len(P), ptr(F(P)), ctypes.c_uint(seed), ptr(a), ptr(b), ptr(w)); return a, b, w
    def ridge(s, thin, wide): a, b, d = (np.empty(s.n, f32) for _ in range(3)); s.O.ridge(s.n, ptr(s.P), ptr(s.piece), ptr(I(s.m.off)), ptr(s.m.E), ptr(F(thin)), ptr(F(wide)), ptr(a), ptr(b), ptr(d)); return a, b, d
    def along(s, line): L = F(line); d, t = np.empty(s.n, f32), np.empty(s.n, f32); s.O.along(s.n, ptr(s.P), len(L), ptr(L), ptr(d), ptr(t)); return d, t

    def picture(s, c, reach=16):
        """Values of the texels as a picture, bled out over the empty ones and brought down to its size; rows from the top."""
        ch = c.shape[1]; im = np.zeros((s.size * s.size, ch), np.uint8); im[s.where] = np.clip(c * 255 + .5, 0, 255).astype(np.uint8); full = np.zeros(s.size * s.size, np.uint8); full[s.where] = 1; s.B.bleed(s.size, s.size, ch, ptr(im), ptr(full), reach); k = s.size // s.fine; im = im.reshape(k, s.fine, k, s.fine, ch).astype(np.uint16).sum((1, 3)); return ((im + s.fine ** 2 // 2) // s.fine ** 2).astype(np.uint8)[::-1].copy()


# ── paint ────────────────────────────────────────────────────────────────────────────────────────────────────────────

sst = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], f32)
LUM = np.array([.2126, .7152, .0722], f32)


def ramp(stops, v):
    x = np.array([a for a, _ in stops]); c = np.array([rgb(b) for _, b in stops]); return np.stack([np.interp(v, x, c[:, i]) for i in range(3)], 1).astype(f32)


def mixed(a, b, k): k = np.asarray(k, f32)[:, None]; return a * (1 - k) + b * k


def pick(palette, x):
    """Colours that run into each other round a wheel."""
    c = np.array([rgb(h) for h in palette], f32); n = len(c); x = (x % 1.) * n; i = x.astype(int) % n; f = sst(.30, .70, x - np.floor(x))[:, None]; return c[i] * (1 - f) + c[(i + 1) % n] * f


# measured on the concept sheet, by lightness: the coolest third of its pixels and its most violet ones
ICE = ((0, "142238"), (.15, "203449"), (.25, "33485e"), (.35, "48637a"), (.45, "597d95"), (.55, "6898ae"), (.65, "80b4c5"), (.75, "9ad0da"), (.85, "b8eaea"), (.95, "dafbfb"), (1., "eefdfb"))      # where a face looks up
DUSK = ((0, "191b3a"), (.15, "2b3057"), (.25, "41446f"), (.35, "5d5a8f"), (.45, "796fac"), (.55, "9689c3"), (.65, "b2a2d6"), (.75, "c9bde6"), (.85, "dccff0"), (.95, "f2ecfc"), (1., "fbf8ff"))     # and where it turns away
PLAY = ("74d4ea", "a2e4ee", "a8d6f4", "f4cfb4", "f7a9c4", "ea90d6", "b98cee", "86a4f2", "66c6ec")                                          # what lights up inside, in the order of the rainbow
STONE = ((0, "10131d"), (.25, "1f2434"), (.50, "363d55"), (.75, "566080"), (1., "8490ac"))                                     # joints
KIND = dict(opal=0, limb=1, needle=2, blade=3, claw=4, joint=5, eye=6, lance=7, shard=8, shell=9, rim=10, horn=11, prism=12, crystal=13, glow=14, talon=15, hook=16)
# labradorite: the stone itself, cool and violet; then what burns in it, neighbours beside each other
SLATE = ((0, "0e161e"), (.18, "1c2c36"), (.36, "35505a"), (.54, "5b7a82"), (.70, "8aa5a8"), (.85, "bccdcb"), (1., "e9f1ea"))
PLUM = ((0, "121226"), (.18, "26284a"), (.36, "454a72"), (.54, "6f779c"), (.70, "9ca4c0"), (.85, "c8cedc"), (1., "eef0f4"))
FIRE = ("1f9f78", "58ad5c", "d2ae48", "c9812f", "a85a4a", "b2529a", "6f4fb4", "3d58c4", "2a88a8")


def labradorite(s, q, seed):
    """Dark stone in which colours burn: clouds of them, more in the shaded faces; pale, straight-edged reflections lie over it,
    more on the faces that look up."""
    K, key, h, tone, r, g, o, of, z, wide, streak, t, P, N, mine = (q[k] for k in ("K", "key", "h", "tone", "r", "g", "o", "of", "z", "wide", "streak", "t", "P", "N", "mine")); told = mine >= 0; rim, small = K == 10, K >= 15
    size = np.maximum(z, .10)[:, None]; at = P / np.minimum(size, .75) + of * .07 + o; bend = np.stack([s.noise(at * 2.2 + 9, 2, seed + 21), s.noise(at * 2.2 + 31, 2, seed + 22), s.noise(at * 2.2 + 57, 2, seed + 23)], 1) - .5; n1 = s.noise(at * 2.6 + bend * 1.5, 4, seed + 24); n2 = s.noise(at * 1.5 + bend * .8 + 77, 3, seed + 25); fine = s.noise(at * 13 + bend * 4, 3, seed + 26); c1, c2, wall = s.cells((P - N * z[:, None] * .3) / np.minimum(size, .75) * 1.25 + of * .11 + o, seed + 27)
    v = .04 + .46 * key ** 1.7 + .08 * h + tone + np.where(told, .08, .30) * (r[:, 3] - .5) + .20 * g + .18 * (n2 - .5) + .05 * (streak - .5); v = np.where(rim, .10 + .34 * key ** 1.5 + tone + .10 * (r[:, 3] - .5) + .10 * (fine - .5), v); v = np.clip(v * (.40 + .60 * sst(.10, .85, s.ao)), 0, 1)
    c = mixed(ramp(SLATE, v), ramp(PLUM, v), sst(.38, .66, .42 + .7 * (n2 - .5) + .45 * (r[:, 4] - .5) - .10 * N[:, 1]))
    # clouds of colour: each face has its own part of the ring of colours, up to three neighbours of it
    turn_ = np.where(told, mine, np.interp(r[:, 0], (0, .30, .55, .75, .88, 1.), (-.06, .06, .26, .36, .80, .90))) + (n2 - .5) * np.where(told, .48, .60) + (c2 - .5) * .14; fire = pick(FIRE, turn_); burn = sst(.44, .60, n1 + .12 * (fine - .5) + q["more"]) * (.55 + .45 * sst(.35, .60, fine)); up = sst(.35, 1., N[:, 1]); full = np.where(rim, .12, np.where(small, .65, 1.)) * (1. - .30 * up) * (.60 + .40 * wide)
    fire = mixed(fire, np.repeat((fire @ LUM)[:, None], 3, 1) * np.array([.94, 1.02, 1.02], f32), np.full(len(v), .16, f32)); deep = fire * (.34 + 1.50 * v + .30 * (fine - .5))[:, None]; c = mixed(c, np.clip(deep, 0, .95), np.clip(burn * full, 0, 1) * .88); spark = sst(.70, .80, s.noise(at * 34, 2, seed + 28)) * burn * full; c = mixed(c, np.clip(fire * 1.5 + .16, 0, .97), spark * .65)
    # reflections: flat pale shapes with one hard edge, and dark ones
    pale = sst(.60, .64, c1) * (.10 + np.where(told, .16, .40) * up) * np.where(rim, .3, 1) * wide; c = mixed(c, np.stack([.62 + .22 * v, .70 + .20 * v, .76 + .18 * v], 1).astype(f32), pale * (.55 + .45 * sst(.0, .22, wall))); c = c * (1 - .34 * sst(.26, .22, c1) * wide * (1 - rim))[:, None]
    warm = np.where(K == 16, sst(.45, 1., t) * .85, 0); c = mixed(c, pick(("e9a86e", "e88f8a", "d98ac4"), n2 * 1.4) * (.55 + .6 * v)[:, None], warm); return np.clip(c, 0, .97)


def runs(s, seed=5):
    """Each facet has its own run from light to dark, upwards and a little aslant: where in it a texel lies, and how large it is."""
    m = s.m; r = np.random.default_rng(seed).random((m.nf, 6)).astype(f32)[s.facet]; n = np.bincount(s.facet, minlength=m.nf).astype(f32); C = (np.stack([np.bincount(s.facet, s.P[:, i], m.nf) for i in range(3)], 1) / np.maximum(n, 1)[:, None]).astype(f32); d = np.array([0, 1, .25], f32) + (r[:, :3] - .5) * 1.7; d -= s.N * (d * s.N).sum(1, keepdims=True); d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6)
    g = ((s.P - C[s.facet]) * d).sum(1); big = np.sqrt(np.maximum(np.bincount(s.facet, g * g, m.nf) / np.maximum(n, 1), 1e-9)).astype(f32)[s.facet]; return np.clip(g / (big * 2), -1, 1), big


def painted(s, paint, seed=5, cut=24, threads=8):
    """The paint, slice by slice at the same time."""
    from concurrent.futures import ThreadPoolExecutor
    s.run, s.big = runs(s, seed); edge = [int(x) for x in np.linspace(0, s.n, cut + 1)]; gomp = ctypes.CDLL("libgomp.so.1")
    def one(i):
        gomp.omp_set_num_threads(2); u = Skin.__new__(Skin); u.__dict__.update(s.__dict__)
        for k in ("P", "N", "t", "face", "piece", "facet", "ao", "sky", "near", "run", "big"): setattr(u, k, getattr(s, k)[edge[i]:edge[i + 1]])
        u.n = edge[i + 1] - edge[i]; return paint(u, seed)
    with ThreadPoolExecutor(threads) as pool: got = list(pool.map(one, range(cut)))
    return np.concatenate([a for a, _ in got]), np.concatenate([b for _, b in got])


def graded(c, how, which):
    """The last touch on the paint, measured against the sheet (how strong green to red and blue to yellow are, and how far
    each is moved), for the texels it is meant for."""
    if how is None: return c
    import cv2
    x = cv2.cvtColor(c.astype(f32)[:, None], cv2.COLOR_RGB2LAB); x[..., 1:] = x[..., 1:] * np.array(how[:2], f32) + np.array(how[2:], f32); return np.where(which[:, None], np.clip(cv2.cvtColor(x, cv2.COLOR_LAB2RGB)[:, 0], .02, .97), c)


def paint(s, seed=5):
    """The colour and the mask of every texel."""
    m = s.m; Q = m.pieces; q = s.piece; q_ = lambda name: np.array([(p.hue or 0.) if name == "hue_" else getattr(p, name) for p in Q], f32)[q]; kind = np.array([KIND[p.mat] for p in Q]); K = kind[q]; rnd = np.random.default_rng(seed)
    size = np.array([np.linalg.norm(p.V - p.V.mean(0), axis=1).max() for p in Q], f32); height = m.V[:, 1].max(); axis = F([p.axis for p in Q])[q]; tone, opal, calm = q_("tone"), q_("opal"), q_("calm")
    fair = q_("fair"); vein = q_("vein"); P, N, t = s.P, s.N, s.t; N = np.where((fair[:, None] > 0) & (N[:, 1:2] < .15), np.stack([N[:, 0] * .8, .30 + .55 * np.abs(N[:, 1]), N[:, 2] * .8], 1), N).astype(f32); N = N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6); r = np.random.default_rng([seed, 1]).random((m.nf, 6)).astype(f32)[s.facet]; o = np.random.default_rng([seed, 2]).uniform(-50, 50, (len(Q), 3)).astype(f32)[q]; of = np.random.default_rng([seed, 3]).uniform(-50, 50, (m.nf, 3)).astype(f32)[s.facet]; z = size[q]; j, eye = K == 5, K == 6; own = np.zeros((m.nf, 2), f32); own[:, 1] = -1
    more = np.zeros(m.nf, f32)
    for i, (a, b, *d) in m.look.items(): own[i] = (a, -1 if b is None else b); more[i] = d[0] if d else 0
    look = getattr(m.body, "look", {}); tone = tone + own[s.facet, 0] + look.get("lift", 0) * np.where(j, .35, 1); mine = own[s.facet, 1]; opal = opal * np.where(np.isin(K, (1, 2)), look.get("limbs", .75), look.get("play", 1.)); tone = tone + np.where(np.isin(K, (1, 2)), look.get("limblift", 0), 0)
    g, big = s.run, s.big
    wide = np.clip(big / .022, 0, 1)                                                                                              # 1: a large face, with room for something in it
    # what is seen inside: broken, straight-edged shapes, larger in larger crystals, another view of them through every face
    spin = np.linalg.qr(rnd.normal(size=(len(Q), 3, 3)))[0].astype(f32)[q]; inner = P - N * z[:, None] * .35 + of * .02; inner = inner - axis * (inner * axis).sum(1, keepdims=True) * .45; inner = np.einsum('nij,nj->ni', spin, inner) / np.maximum(z * .80, .045)[:, None] + o; c1, c2, wall = s.cells(inner, seed); f1 = s.noise(P / np.maximum(z * .9, .05)[:, None] + o, 3, seed + 1); f2 = s.noise(P / np.maximum(z * .55, .04)[:, None] + o * 1.7 + of * .05, 3, seed + 2)
    al = (P * axis).sum(1, keepdims=True) * axis; streak = s.noise((P - al) * 62 + al * 7 + o, 2, seed + 3)
    key = .5 + .5 * (N * np.array([0, .92, .39], f32)).sum(1); h = np.clip(P[:, 1] / (.62 * height), 0, 1); quiet = 1 - .45 * calm; still = 1 - .70 * calm
    v = .075 + .43 * key ** 1.35 + .13 * h + tone + (.34 + .20 * (K == 0) * wide) * (r[:, 3] - .5) * (.55 + .45 * wide) * still + (.19 + .06 * (K == 0)) * g + opal * quiet * (.17 * (c1 - .5) * wide + .22 * (f1 - .5)) + .07 * (streak - .5)
    slant = np.zeros(s.n, f32)                                                                                                    # a scythe: its outer side is light, its inner side dark and violet
    for side in "RL":
        if "out" + side in m.body.marks: slant = np.where((K == 3) & ((P[:, 0] > 0) == (side == "R")), np.clip(s.N @ F(m.body.marks["out" + side]) * 1.8, -1, 1), slant)
    v = np.where(K == 1, v * .94 - .03, v) + .11 * slant - .02 * (slant != 0); v = np.clip(v * (.46 + .54 * sst(.10, .85, s.ao)), 0, 1); v = np.where(v > .64, .64 + (v - .64) * .52, v)                   # white is kept for the ridges
    # up-faces are aqua; what turns away, looks back or ends in a point goes to violet
    away = .58 - .50 * N[:, 1] - .20 * N[:, 2] + .55 * (r[:, 4] - .5) * still + .55 * (f2 - .5) + .20 * g * -1 - .42 * slant + (K == 0) * q_("hue_") * .60 * sst(.15, .75, t); away += np.where(K == 2, .75 * sst(.20, .95, t), np.where(K == 4, .85 * sst(.25, 1., t), np.where(K == 0, .45 * sst(.60, 1., t), np.where(K == 1, .10 + .34 * (2 * t - 1) ** 2, 0)))); w = sst(.30, .74, away + look.get("violet", 0))
    c = mixed(ramp(ICE, v), ramp(DUSK, v), w)
    # opal: a patch of other colours in some of the larger faces, as light as what it lies on, sharp on one side and soft on the other
    mild = pick(PLAY, f2 * 1.5 + (f1 - .5) * .7 + np.random.default_rng([seed, 4]).random(len(Q)).astype(f32)[q]); mild = mild * np.clip((c @ LUM + .02) / np.maximum(mild @ LUM, .02), .4, 1.3)[:, None]; c = mixed(c, np.clip(mild, 0, .97), .62 * opal * wide * sst(.42, .60, .5 * f1 + .5 * s.noise(P / np.maximum(z * .7, .05)[:, None] + o * 2.3, 3, seed + 12)) * sst(.10, .34, v))
    x = c2 * .75 + (f2 - .5) * .9 + r[:, 5] * .5; hue = pick(PLAY, x); hue = hue * np.clip((c @ LUM + .05) / np.maximum(hue @ LUM, .02), .45, 1.45)[:, None]; hot = sst(.50, .74, c1 * .52 + f1 * .48) * np.where(r[:, 4] > .30, 1, .25) * np.where(K == 3, .55, 1); c = mixed(c, np.clip(hue, 0, .97), .90 * opal * still * hot * wide * sst(.12, .36, v))
    c = mixed(c, np.clip(c * 1.18 + .04, 0, .97), .45 * opal * sst(.040, .0, wall) * sst(.35, .6, v) * wide)                       # the walls inside show as fine lines
    # points and feet go to rose at the very end
    rose = np.where(K == 2, sst(.55, 1., t) * .60, np.where(K == 4, sst(.45, 1., t) * .75, np.where(K == 0, np.maximum(sst(.62, 1., t) * .55, q_("hue_") * .80 * sst(.35, .95, t)), 0))); c = mixed(c, np.clip(pick(("b878e2", "e58fd6", "cf86ea"), f2 * 1.4 + r[:, 0]) * (.50 + .70 * v)[:, None] * 1.1, 0, .95), rose * (.40 + .60 * f1))
    c = np.where(j[:, None], ramp(STONE, np.clip(.05 + .62 * key ** 1.4 * (.35 + .65 * s.ao) + tone + .10 * (streak - .5) + .12 * (r[:, 3] - .5), 0, 1)), c)
    # the lance and its splinters: ice at one end, then blue, violet and rose, the point pale; long streaks run through it
    for kind_, stops in ((7, ((0, "7fc3da"), (.16, "bfeef2"), (.34, "a6e4ee"), (.48, "9cc6f0"), (.60, "b9a4ee"), (.72, "e2a2e6"), (.81, "f0b9e8"), (.86, "f8e4f6"), (1., "f4fbfc"))), (8, ((0, "9fe6ea"), (.35, "bfeef4"), (.60, "c3b2f0"), (.85, "f0a8e0"), (1., "f8d4f0")))):
        k = K == kind_
        if not k.any(): continue
        long = s.noise((P - al) * 26 + al * 2.2 + o, 3, seed + 7); lo = ramp(stops, np.clip(t + .16 * (long - .5) + .05 * (r[:, 0] - .5), 0, 1)); deep_ = .52 + .30 * key + .16 * g + .24 * (r[:, 3] - .5) + .46 * (long - .25); lo = lo * deep_[:, None] * (1 + sst(1., .5, deep_)[:, None] * np.array([-.26, -.10, .16], f32)); lo = mixed(lo, np.array([.94, .99, .99], f32), .55 * sst(.60, .74, long) * (t < .84)); c = np.where(k[:, None], np.clip(lo, 0, .97), c)
    stone = np.isin(K, (9, 10, 15, 16))
    if stone.any(): c = np.where(stone[:, None], labradorite(s, dict(K=K, key=key, h=h, tone=tone, r=r, g=g, o=o, of=of, z=z, wide=wide, streak=streak, t=t, P=P, N=N, mine=mine, more=more[s.facet]), seed), c)
    # horn, prisms and the crystals of the great one: ice and violet by the way a face looks, brightest at the point
    k = K == 11
    if k.any():
        front_ = sst(.10, .55, N[:, 2] * .80 - N[:, 1] * .62 + .30 * (f2 - .5)); long = s.noise((P - al) * 9 + al * 1.5 + o, 4, seed + 8); u = np.clip(.42 + .24 * key + .26 * g + .26 * (r[:, 3] - .5) + .20 * (f1 - .5) + .62 * (long - .5) + .60 * (t - .42) + .30 * (c1 - .5) + .30 * sst(.045, .0, wall), 0, 1); a_ = ramp(((0, "1b4a66"), (.25, "37849f"), (.45, "67bccb"), (.65, "9fe3e2"), (.85, "d2faf2"), (1., "f6fffb")), u); b_ = np.clip(pick(("8a86ea", "ac84ec", "d58ae0", "efa0cc", "d9a4e6", "9f9af0"), f2 * 1.1 + f1 * .6 + t * .7 + r[:, 0] * .08), 0, 1) * (.44 + .78 * u)[:, None]; e_ = mixed(a_, b_, front_ * .92 * sst(.92, .70, t)); e_ = mixed(e_, np.clip(pick(PLAY, x), 0, .97) * (.60 + .5 * u)[:, None], np.clip(.25 + .75 * hot, 0, 1) * sst(.42, .58, f1) * sst(.98, .7, t)); e_ = mixed(e_, np.array([.92, .99, .985], f32), .60 * sst(.60, .74, long) * (.4 + .6 * key)); e_ = mixed(e_, ramp(SLATE, np.clip(u - .25, 0, 1)), sst(.14, .0, t) * .6); c = np.where(k[:, None], e_, c)
    k = (K == 12) | (K == 13)
    if k.any():
        long = s.noise((P - al) * 14 + al * 1.6 + o, 3, seed + 9); q_v = np.clip(sst(.35, .65, r[:, 4]) * .8 + .5 * (long - .5) + .45 * sst(.45, 1., t) + (K == 13) * -.25 + q_("hue_") * .9, 0, 1); u = np.clip(np.where(K == 12, .27, .28) + .24 * key + .16 * g + .34 * (r[:, 3] - .5) + .75 * (long - .5) + np.where(K == 12, .16 * t, .10 * t) + tone, 0, 1)
        a_ = ramp(((0, "15303f"), (.25, "2c6a7c"), (.5, "5cb3b8"), (.75, "a4e9e2"), (1., "ecfcf7")), u); b_ = ramp(((0, "201c48"), (.25, "4b3f96"), (.5, "8b6fd6"), (.75, "c6a6f2"), (1., "f4e8fd")), u); c = np.where(k[:, None], mixed(a_, b_, q_v), c)
    c = np.where((K == 14)[:, None], np.array([.80, .66, .985], f32) * (.72 + .28 * key + .30 * (r[:, 3] - .5))[:, None], c)
    # ridges: a fine light line and a soft one beside it
    thin = np.where(kind == 5, .0024, np.clip(size * .042, .0034, .0090)); thin = np.where(kind == 9, np.clip(size * .024, .0055, .0150), np.where(kind == 10, .0075, np.where(kind == 11, .019, np.where(kind == 12, np.clip(size * .040, .006, .0125), thin)))); a, b, near = s.ridge(thin, np.clip(size * .20, .012, .046)); line = np.where(j, .30, np.where(K == 10, .62, np.where(K == 14, 0, .95))); c = mixed(c, np.array([.70, .90, .93], f32), .40 * b * line * (.4 + .6 * v)); c = mixed(c, np.array([.900, .975, .965], f32), np.clip(a * line * (.70 + .5 * v), 0, .96))
    # the scythe's edge burns
    glow = np.zeros(s.n, f32)
    for side in "RL":
        e = m.body.marks.get("edge" + side)
        if e is None: continue
        d, u = s.along(e); on = (K == 3) & ((P[:, 0] > 0) == (side == "R")); star = np.linalg.norm(P - F(m.body.marks["star" + side]), axis=1); k = np.exp(-(d / .016) ** 2) * sst(.12, .62, u) * .75 + np.exp(-(star / .060) ** 2) * .95 + sst(.80, 1., u) * .35; k = np.where(on, np.clip(k, 0, 1), 0); glow = np.maximum(glow, k); c = mixed(c, np.array([.80, .985, .975], f32), k * .85)
    if "muzzle" in m.body.marks: d = np.linalg.norm(P - F(m.body.marks["muzzle"]), axis=1); k = np.where(K == 7, sst(.19, .0, d) * .70 + .22 * a * sst(.0, .5, t), 0); glow = np.maximum(glow, k); c = mixed(c, np.array([.93, .985, .985], f32), np.clip(k, 0, 1) * .8)
    # points where ridges of the front plate meet, and the light in the prisms and the horn's point
    for q3 in m.body.marks.get("stars", ()): d = np.linalg.norm(P - F(q3), axis=1); k = np.where(K == 9, np.exp(-(d / .030) ** 2) + .55 * a * np.exp(-(d / .16) ** 2) + .16 * np.exp(-(d / .10) ** 2), 0); glow = np.maximum(glow, np.clip(k, 0, 1) * .9); c = mixed(c, np.array([.985, .985, .93], f32), np.clip(k, 0, 1) * .9)
    k = np.where(K == 12, .10 * t + .55 * sst(.82, 1., t) + .20 * a * t, np.where(K == 11, sst(.66, 1., t) * .60 + .16 * a, 0)); glow = np.maximum(glow, k); c = mixed(c, np.array([.95, .97, .995], f32), np.clip(k, 0, 1) * .55); glow = np.where(K == 14, .62, glow); n5 = s.noise(P * 3.4 + 11, 4, seed + 31); n6 = s.noise(P * 9. + 43, 3, seed + 32); crack = vein * np.clip(np.exp(-((n5 - .5) / .020) ** 2) * (.35 + .9 * n6) + .55 * np.exp(-((n6 - .5) / .030) ** 2) * sst(.45, .62, n5) + .16 * sst(.40, .70, n5), 0, 1); glow = np.maximum(glow, crack)
    # ink where crystals meet
    ink = sst(.66, .24, s.near) * np.where(eye | (K == 14), .0, .94); c = mixed(c, np.array([.070, .076, .170], f32), ink); c = np.where(eye[:, None], np.array([.84, .985, .98], f32) * (1 - .30 * sst(.008, .0, near))[:, None], c); glow = np.where(eye, 1., glow)
    gloss = np.where(j, .22, np.where(K == 10, .40, np.where(K == 1, .55, np.where(K == 3, .90, .78)))) * (1 - ink) * (.80 + .20 * f1); shift = np.where(j | eye, 0, opal * (1 - .4 * calm) * np.where(K == 1, .6, 1)) * (1 - ink); c = graded(np.clip(c, .02, .97), look.get("grade"), ~np.isin(K, (7, 8, 11, 12))); return c, np.stack([glow, gloss, np.clip(shift, 0, 1), np.clip(s.ao, 0, 1)], 1).astype(f32)


def ready(kind, size, work):
    """Model, unwrap and light, kept on disk until the shape changes: paint can then be tried again in seconds."""
    import hashlib, pickle
    name, _, what = kind.partition(":"); mod = importlib.import_module(name); m = Model(mod.build(what) if what else mod.build()); kind = what or name; mark = hashlib.md5(m.V.tobytes() + m.T.tobytes() + str([(p.mat, len(p.F)) for p in m.pieces]).encode()).hexdigest()[:12]; keep = f"{work}/{kind}_{size}.pkl"
    if os.path.exists(keep):
        old, uv, dens, d = pickle.load(open(keep, "rb"))
        if old == mark:
            s = Skin.__new__(Skin); s.__dict__.update(d); s.O, s.B, s.m = lib(HERE + "/opal.c"), lib(HERE + "/../resource_nodes/bake.c"), m; return mod, m, uv, s
    uv, dens = unwrap(m, size); s = Skin(m, uv, size, dens); pickle.dump((mark, uv, dens, {k: v for k, v in s.__dict__.items() if k not in ("O", "B", "m")}), open(keep, "wb"), 4); return mod, m, uv, s


if __name__ == "__main__":
    import cv2
    kind, folder = sys.argv[1:3]; size = int(sys.argv[3]) if len(sys.argv) > 3 else 2048; t0 = time.time(); os.makedirs(folder, exist_ok=True); work = os.environ.get("TWB_WORK", "/tmp") + "/curse"; os.makedirs(work, exist_ok=True)
    mod, m, uv, s = ready(kind, size, work); kind = kind.partition(":")[2] or kind; t1 = time.time(); c, k = painted(s, getattr(mod, "paint", paint)); colour, mask = s.picture(c), s.picture(k); np.savez_compressed(f"{folder}/{kind}_model.npz", V=m.V, N=m.N, uv=uv, T=m.T, tf=m.tf, piece=m.piece, facet=m.facet, part=np.array(m.part), t=m.t, vein=np.array([p.vein for p in m.pieces], f32), roots=np.array([p.root for p in m.pieces]))
    cv2.imwrite(f"{folder}/{kind}_colour.png", colour[..., ::-1], [cv2.IMWRITE_PNG_COMPRESSION, 1]); cv2.imwrite(f"{folder}/{kind}_mask.png", mask[..., [2, 1, 0, 3]], [cv2.IMWRITE_PNG_COMPRESSION, 1])
    print("%s: %d triangles, %d facets; ready in %.1f s, painted in %.1f s" % (kind, len(m.T), m.nf, t1 - t0, time.time() - t1))
