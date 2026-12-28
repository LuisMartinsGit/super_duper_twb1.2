"""facets.py - what the curse's creatures are put together from: crystals with flat faces, made in code.

A Body is a tree of Parts (what moves by itself: one bone each), a Part holds Pieces (one closed crystal each). A piece
knows what it is made of, where it grew from and how far each corner is from there: the painter (opal.py) needs all of it.
Space is Unity's: x right, y up, z forward, metres; everything stands where it stands at rest."""
import math
import numpy as np

TAU = math.tau
A = lambda *v: np.array(v, float)


def unit(v): v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-12)
def mix(a, b, t): return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t


def frame(d, up=(0, 1, 0)):
    """Right, up and along of something that points along d."""
    d = unit(d); a = np.asarray(up, float)
    if abs(unit(a) @ d) > .985: a = A(0, 0, 1) if abs(d[2]) < .9 else A(1, 0, 0)
    x = unit(np.cross(a, d)); return x, np.cross(d, x), d


def turn(axis, deg):
    x, y, z = unit(axis); t = math.radians(deg); c, s = math.cos(t), math.sin(t); k = 1 - c
    return np.array([[x * x * k + c, x * y * k - z * s, x * z * k + y * s], [x * y * k + z * s, y * y * k + c, y * z * k - x * s], [x * z * k - y * s, y * z * k + x * s, z * z * k + c]])


def curve(points, n):
    """n points on a smooth line through the given ones."""
    P = np.asarray(points, float); m = len(P); out = []
    for k in range(n):
        t = k / (n - 1) * (m - 1); i = min(int(t), m - 2); f = t - i; a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, m - 1)]
        out.append(.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(out)


class Piece:
    """One crystal. mat: what the painter makes of it; tone: lighter or darker than its kind; opal: how much colour plays in
    it; calm: 1 is a place for the eye to rest."""

    def __init__(s, V, F, mat, t, root, axis, tone=0., opal=1., calm=0., hue=None, glow=0., edge=0., fair=0., vein=0.):
        s.V, s.F, s.mat, s.t, s.root, s.axis = np.asarray(V, float), F, mat, np.asarray(t, float), np.asarray(root, float), unit(axis)
        s.tone, s.opal, s.calm, s.hue, s.glow, s.edge, s.fair, s.vein = tone, opal, calm, hue, glow, edge, fair, vein      # edge: how bright a line runs along its open border; fair: bright underneath as well; vein: light runs through it when the creature gathers itself


class Part:
    def __init__(s, body, name, parent, at): s.body, s.name, s.parent, s.at, s.pieces, s.hinge = body, name, parent, np.asarray(at, float), [], None

    def stow(s, hinge):
        """It is only seen in some of the motions: it is made and painted out of the way, where at is, and hangs from hinge. In the
        game's file it is a tenth as large and sits on its hinge, so that it adds nothing to the size of the creature."""
        s.hinge = np.asarray(hinge, float); return s


class Body:
    def __init__(s, name, seed=1): s.name, s.parts, s.by, s.legs, s.marks, s.q = name, [], {}, [], {}, np.random.default_rng(seed)

    def part(s, name, parent=None, at=(0, 0, 0)):
        p = Part(s, name, parent, at); s.parts.append(p); s.by[name] = p; return p

    def rnd(s, a, b): return float(s.q.uniform(a, b))


# ── putting a piece in ───────────────────────────────────────────────────────────────────────────────────────────────

def volume(V, F):
    return sum(np.dot(V[f[0]], np.cross(V[f[k]], V[f[k + 1]])) for f in F for k in range(1, len(f) - 1)) / 6


def oriented(F):
    """All faces wound the same way as the one they hang together with."""
    by, done, out = {}, set(), [list(f) for f in F]
    for i, f in enumerate(out):
        for a, b in zip(f, f[1:] + f[:1]): by.setdefault(frozenset((a, b)), []).append(i)
    for s in range(len(out)):
        if s in done: continue
        done.add(s); todo = [s]
        while todo:
            i = todo.pop(); f = out[i]
            for a, b in zip(f, f[1:] + f[:1]):
                for j in by[frozenset((a, b))]:
                    if j in done: continue
                    g = out[j]
                    if any(u == a and v == b for u, v in zip(g, g[1:] + g[:1])): out[j] = g[::-1]
                    done.add(j); todo.append(j)
    return out


def add(part, V, F, mat, t=None, root=None, axis=(0, 1, 0), closed=True, **kw):
    """Corners and faces as they are; faces may have more than three corners (they are flattened by the painter's cut)."""
    V = np.asarray(V, float); look = getattr(F, "look", None); F = Faces(oriented([list(f) for f in F]))
    if closed and volume(V - V.mean(0), F) < 0: F = Faces(f[::-1] for f in F)
    F.look = look
    root = V.mean(0) if root is None else np.asarray(root, float)
    if t is None: d = (V - root) @ unit(axis); t = (d - d.min()) / max(np.ptp(d), 1e-9)
    p = Piece(V, cut(V, F), mat, t, root, axis, **kw); part.pieces.append(p); return p


class Faces(list):
    """Faces, and for each what it was made from (src) or how it is to look (look: lighter or darker, colour 0..1 or None)."""
    src = look = None


def cut(V, F, flat=.004):
    """Faces that are not flat are cut in two along the better diagonal: the one that leaves an outward ridge."""
    out = Faces(); out.look = []; given = getattr(F, "look", None)
    for no, f in enumerate(F):
        while len(out.look) < len(out): out.look.append(given[no - 1] if given else None)
        g = [f[0]]
        for i in f[1:]:
            if np.linalg.norm(V[i] - V[g[-1]]) > 1e-6: g.append(i)
        while len(g) > 1 and np.linalg.norm(V[g[0]] - V[g[-1]]) <= 1e-6: g.pop()
        f = g
        if len(f) < 3: continue
        P = V[f]; n = sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1)); l = np.linalg.norm(n)
        if l < 1e-12: continue
        size = max(np.linalg.norm(P - P.mean(0), axis=1).max(), 1e-9)
        if len(f) == 3 or np.abs((P - P.mean(0)) @ (n / l)).max() < flat * size: out.append(f); continue
        if len(f) == 4:
            a, b, c, d = P; n1 = np.cross(b - a, c - a); up = (d - a) @ unit(n1)              # the fourth corner above or below the first three
            out += [[f[0], f[1], f[2]], [f[0], f[2], f[3]]] if up < 0 else [[f[1], f[2], f[3]], [f[1], f[3], f[0]]]
        else:
            out += [[f[0], f[k], f[k + 1]] for k in range(1, len(f) - 1)]
    while len(out.look) < len(out): out.look.append(given[-1] if given else None)
    return out


def loft(part, rings, mat, ts=None, root=None, axis=None, ends=(True, True), **kw):
    """Rings of corners (all of the same number, or a single point) joined one after the other."""
    R = [np.atleast_2d(np.asarray(r, float)) for r in rings]; n = max(len(r) for r in R); V, at = [], []
    for r in R: at.append(len(V)); V += list(r)
    V = np.array(V); F = []
    for k in range(len(R) - 1):
        a, b, na, nb = at[k], at[k + 1], len(R[k]), len(R[k + 1])
        for i in range(n):
            j = (i + 1) % n
            if na == 1 and nb == 1: continue
            if na == 1: F.append([a, b + j, b + i])
            elif nb == 1: F.append([a + i, a + j, b])
            else: F.append([a + i, a + j, b + j, b + i])
    if ends[0] and len(R[0]) > 1: F.append(list(range(at[0], at[0] + n))[::-1])
    if ends[1] and len(R[-1]) > 1: F.append(list(range(at[-1], at[-1] + n)))
    mid = [r.mean(0) for r in R]
    if ts is None: d = np.r_[0, np.cumsum([np.linalg.norm(b - a) for a, b in zip(mid, mid[1:])])]; ts = d / max(d[-1], 1e-9)
    t = np.concatenate([[x] * len(r) for x, r in zip(ts, R)])
    return add(part, V, F, mat, t, mid[0] if root is None else root, mid[-1] - mid[0] if axis is None else axis, closed=all(e or len(r) == 1 for e, r in zip(ends, (R[0], R[-1]))), **kw)


# ── the shapes ───────────────────────────────────────────────────────────────────────────────────────────────────────

def leaf(part, root, tip, w, h, up=(0, 1, 0), belly=.42, under=.45, shoulder=(.80, .52), foot=.45, lean=0., mat="opal", rough=.05, **kw):
    """A scale: pointed, with a ridge down its back. w: half as wide as it is; h: how high the ridge stands over its rim. Its
    sections are all of one shape, so its faces are flat."""
    q = part.body; root, tip = np.asarray(root, float), np.asarray(tip, float); x, y, d = frame(tip - root, up); L = np.linalg.norm(tip - root); a, b, m = w * (1 + q.rnd(-rough, rough) * 2), w * (1 + q.rnd(-rough, rough) * 2), w * (lean + q.rnd(-2.5, 2.5) * rough)
    ring = lambda s, k: [root + d * L * s - x * a * k, root + d * L * s + y * h * k + x * m * k, root + d * L * s + x * b * k, root + d * L * s - y * h * under * k]
    return loft(part, [ring(0, foot), ring(belly, 1), ring(*shoulder), [tip]], mat, ts=(0, belly, shoulder[0], 1), root=root, **kw)


def spike(part, root, tip, w, sides=6, neck=.70, foot=.78, up=(0, 1, 0), flat=.86, mat="opal", rough=.07, roll=None, lean=.35, both=False, **kw):
    """A crystal of the common kind: straight sides and a slanted point. w: half its thickness; both: pointed at its root as well."""
    q = part.body; root, tip = np.asarray(root, float), np.asarray(tip, float); x, y, d = frame(tip - root, up); L = np.linalg.norm(tip - root); r0 = q.rnd(0, TAU / sides) if roll is None else roll; a = q.rnd(0, TAU)
    g = [r0 + TAU * (i + q.rnd(-1.4, 1.4) * rough) / sides for i in range(sides)]; e = [(x * math.cos(v) + y * math.sin(v) * flat) * w * q.rnd(1 - rough, 1 + rough) for v in g]; s0 = .20 if both else 0.; f = foot * (1.1 if both else 1.)
    low = [root + d * L * s0 + u * f for u in e]; high = []
    for u, v, o in zip(e, g, low): edge = root + d * L * neck + u - o; k = 1 + lean * w * math.cos(v - a) / max(L * (neck - s0), 1e-6); high.append(o + edge * k)      # up or down along its own edge: the sides stay flat
    return loft(part, ([[root]] if both else []) + [low, high, [tip]], mat, root=root, **kw)


def blade(part, spine, left, right, top, low, up, mat="blade", ts=None, crown=None, **kw):
    """Along a line: how far it reaches to the left and to the right of it, how high its ridge and how deep its underside is.
    A station where all are 0 is a point. crown: how far the ridge runs beside the line."""
    S = np.asarray(spine, float); n = len(S); R = []; crown = crown or [0.] * n
    for i in range(n):
        d = S[min(i + 1, n - 1)] - S[max(i - 1, 0)]; x, y, _ = frame(d, up if not callable(up) else up(i / (n - 1)))
        R.append([S[i]] if max(left[i], right[i], top[i], low[i]) < 1e-6 else [S[i] - x * left[i], S[i] + y * top[i] + x * crown[i], S[i] + x * right[i], S[i] - y * low[i] + x * crown[i]])
    return loft(part, R, mat, ts=ts, ends=(len(R[0]) > 1, len(R[-1]) > 1), **kw)


def bone(part, a, b, w, up=(0, 1, 0), stations=((0, .72), (.13, 1.), (.38, .64), (.68, .62), (.90, 1.06), (1, .78)), sides=6, flat=.86, roll=0., mat="limb", rough=.05, bow=0., **kw):
    """A limb between two joints: thick at its ends, slim in the middle, cut in long faces. w: half its thickness."""
    q = part.body; a, b = np.asarray(a, float), np.asarray(b, float); x, y, d = frame(b - a, up); L = np.linalg.norm(b - a); k = [q.rnd(1 - rough, 1 + rough) for _ in range(sides)]
    R = [[a + d * L * s + y * bow * L * math.sin(math.pi * s) + (x * math.cos(TAU * (i + .5) / sides + roll) * flat + y * math.sin(TAU * (i + .5) / sides + roll)) * w * r * k[i] for i in range(sides)] for s, r in stations]
    return loft(part, R, mat, ts=[s for s, _ in stations], root=a, **kw)


def collar(part, c, axis, r, h, sides=8, lip=.16, mat="joint", **kw):
    """A dark ring where a limb goes in."""
    c = np.asarray(c, float); x, y, d = frame(axis); ring = lambda s, k: [c + d * h * s + (x * math.cos(TAU * i / sides) + y * math.sin(TAU * i / sides)) * r * k for i in range(sides)]
    return loft(part, [ring(-.5, 1 - lip), ring(-.28, 1), ring(.28, 1), ring(.5, 1 - lip)], mat, root=c, **kw)


def ball(part, c, r, sides=8, rows=5, squash=(1, 1, 1), mat="joint", axis=(0, 1, 0), **kw):
    c = np.asarray(c, float); x, y, d = frame(axis); q = np.asarray(squash, float); R = []
    for k in range(rows + 1):
        a = math.pi * k / rows; e, h = math.sin(a), -math.cos(a)
        R.append([c + d * h * r * q[1]] if e < 1e-6 else [c + (x * math.cos(TAU * (i + (k % 2) * .5) / sides) * q[0] + y * math.sin(TAU * (i + (k % 2) * .5) / sides) * q[2]) * r * e + d * h * r * q[1] for i in range(sides)])
    return loft(part, R, mat, root=c, **kw)


# ── solids cut by planes ─────────────────────────────────────────────────────────────────────────────────────────────

def planes(P, far=40.):
    """What the planes (normal, distance) leave of space: a polygon for each, as (plane, corners)."""
    P = np.asarray(P, float); out = []
    for i in range(len(P)):
        n, d = P[i, :3], P[i, 3]; x, y, _ = frame(n); c = n * d; poly = [c + (x * a + y * b) * far for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for j in range(len(P)):
            if j == i: continue
            s = [P[j, 3] - P[j, :3] @ p for p in poly]; new = []
            for k in range(len(poly)):
                a, b = s[k], s[(k + 1) % len(poly)]
                if a >= -1e-9: new.append(poly[k])
                if (a > 1e-9 and b < -1e-9) or (a < -1e-9 and b > 1e-9): new.append(poly[k] + (poly[(k + 1) % len(poly)] - poly[k]) * (a / (a - b)))
            poly = new
            if len(poly) < 3: break
        clean = []
        for p in poly:
            if not clean or np.linalg.norm(p - clean[-1]) > 1e-5: clean.append(p)
        while len(clean) > 1 and np.linalg.norm(clean[0] - clean[-1]) <= 1e-5: clean.pop()
        if len(clean) >= 3: out.append((i, np.array(clean)))
    return out


def weld(polys, eps=1e-4):
    V, key, F = [], {}, []
    for p in polys:
        f = []
        for v in p:
            k = tuple(np.round(np.asarray(v) / eps).astype(np.int64)); i = next((key[c] for c in ((k[0] + a, k[1] + b, k[2] + e) for a in (0, -1, 1) for b in (0, -1, 1) for e in (0, -1, 1)) if c in key), None)
            if i is None: i = key[k] = len(V); V.append(np.asarray(v, float))
            f.append(i)
        F.append(f)
    return np.array(V), F


def solid(part, P, mat, raise_=None, **kw):
    """The solid the planes leave. raise_: {plane: height}: that face becomes a low pyramid."""
    got = planes(P); V, F = weld([p for _, p in got]); V = list(V); out = []
    for (i, _), f in zip(got, F):
        h = (raise_ or {}).get(i, 0.)
        if not h: out.append(f); continue
        c = len(V); V.append(np.mean([V[k] for k in f], 0) + np.asarray(P[i][:3]) * h); out += [[f[k], f[(k + 1) % len(f)], c] for k in range(len(f))]
    return add(part, V, out, mat, **kw)


def mirrored(points):
    """{name: point} with every point off the middle also on the other side, as name + "-"."""
    out = {}
    for k, p in points.items():
        out[k] = A(*p)
        if abs(p[0]) > 1e-9: out[k + "-"] = A(-p[0], p[1], p[2])
    return out


def shaped(part, points, faces, mat, tops=None, **kw):
    """From named corners of the right half and the faces of the right half: the other half is its mirror. A face with only
    corners of the middle is there once; "name-" is a corner of the other side. tops: {number of a face: (height, where)}:
    that face is a low pyramid; where: how much each of its corners pulls the point towards itself."""
    P = mirrored(points); names = list(P); at = {n: i for i, n in enumerate(names)}; other = lambda n: n[:-1] if n.endswith("-") else (n + "-" if n + "-" in at else n); F, seen, V = [], set(), [P[n] for n in names]; mid = np.mean(V, 0)
    for i, f in enumerate(faces):
        for g, back in ((list(f), False), ([other(n) for n in f][::-1], True)):
            k = frozenset(g)
            if k in seen: continue
            seen.add(k); q = [at[n] for n in g]
            if not tops or i not in tops: F.append(q); continue
            h, w = tops[i]; w = np.array(w[::-1] if back else w, float); C = np.array([V[j] for j in q]); n = unit(sum(np.cross(C[a] - C[0], C[a + 1] - C[0]) for a in range(1, len(q) - 1))); n = n if n @ (C.mean(0) - mid) > 0 else -n
            V.append((C * w[:, None]).sum(0) / w.sum() + n * h); F += [[q[a], q[(a + 1) % len(q)], len(V) - 1] for a in range(len(q))]
    return add(part, V, F, mat, **kw)


# ── plates: a skin of flat polygons with a thick, bevelled rim ───────────────────────────────────────────────────────

def halves(points, faces):
    """Corners and faces of the right half and their mirror as one list."""
    P = mirrored(points); names = list(P); at = {n: i for i, n in enumerate(names)}; other = lambda n: n[:-1] if n.endswith("-") else (n + "-" if n + "-" in at else n); F, seen = Faces(), set(); F.src = []
    for i, f in enumerate(faces):
        for g in (list(f), [other(n) for n in f][::-1]):
            k = frozenset(g)
            if k not in seen: seen.add(k); F.append([at[n] for n in g]); F.src.append(i)
    return np.array([P[n] for n in names]), F, at


def oneside(points, faces, k=1): names = list(points); at = {n: i for i, n in enumerate(names)}; return np.array([A(*points[n]) * A(k, 1, 1) for n in names]), [[at[n] for n in f] for f in faces], at


def planar(V, F, keep=.012, steps=900):
    """Moves the corners a little until every polygon is flat."""
    V0 = np.asarray(V, float); V = V0.copy(); big = [f for f in F if len(f) > 3]
    for _ in range(steps):
        to, n = np.zeros_like(V), np.zeros(len(V))
        for f in big:
            P = V[f]; c = P.mean(0); m = np.linalg.svd(P - c)[2][2]; to[f] += P - np.outer((P - c) @ m, m); n[f] += 1
        k = n > 0; V[k] = to[k] / n[k][:, None] * (1 - keep) + V0[k] * keep
    return V


def border(F):
    """The corners round the outside, one after the other."""
    n = {}
    for f in F:
        for a, b in zip(f, f[1:] + f[:1]): n[(a, b)] = 1
    go = {a: b for a, b in n if (b, a) not in n}; s = next(iter(go)); out = [s]
    while go[out[-1]] != s: out.append(go[out[-1]])
    return out


def raw(part, V, F, mat, core, t=None, root=None, axis=(0, 1, 0), **kw):
    """An open skin; core: a point on the inner side, one for all or one for each face."""
    V = np.asarray(V, float); core = np.asarray(core, float); out = Faces(); out.look = getattr(F, "look", None)
    for i, f in enumerate(F):
        P = V[f]; n = sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1)); c = core if core.ndim == 1 else core[i]; out.append(list(f) if n @ (P.mean(0) - c) > 0 else list(f)[::-1])
    p = Piece(V, cut(V, out), mat, np.zeros(len(V)) if t is None else t, V.mean(0) if root is None else root, axis, **kw); part.pieces.append(p); return p


def shell(part, V, F, inside, mat="shell", rim="rim", out=.040, drop=.030, deep=.105, back=.10, keep=.012, raise_=None, rimkw=None, **kw):
    """A plate. V, F: its skin (corners, polygons); inside: a point under it. Its rim goes out and down, then under."""
    V = planar(V, F, keep); inside = np.asarray(inside, float); look = getattr(F, "look", None); F = [list(f) for f in F]
    for i, f in enumerate(F):
        P = V[f]; n = sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1))
        if n @ (P.mean(0) - inside) < 0: F[i] = f[::-1]
    N = np.zeros_like(V)
    for f in F:
        P = V[f]; n = sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1))
        for i in f: N[i] += n
    N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9); L = border(F); m = len(L); B = V[L]; n = N[L]; side = []
    for i in range(m): d = B[(i + 1) % m] - B[i]; side.append(unit(np.cross(d, n[i] + n[(i + 1) % m])))
    o = []
    for i in range(m): a, b = side[i - 1], side[i]; o.append((a + b) / max(1 + a @ b, .55))
    o = np.array(o); o -= n * (o * n).sum(1, keepdims=True); W, G = list(V), Faces(); G.look = [] if look else None
    for i, f in enumerate(F):
        h = (raise_ or {}).get(i, 0.)
        if look: G.look += [look[i]] * (len(f) if h else 1)
        if not h: G.append(f); continue
        P = V[f]; W.append(P.mean(0) + unit(sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(f) - 1))) * h); G += [[f[k], f[(k + 1) % len(f)], len(W) - 1] for k in range(len(f))]
    p = raw(part, W, G, mat, inside, edge=.9, **kw); R = [B, B + o * out - n * drop, B + o * out * .75 - n * deep, B - o * back - n * (deep + .03)]; Q, C = [], []
    for k in range(3):
        for i in range(m): j = (i + 1) % m; Q.append([k * m + i, k * m + j, (k + 1) * m + j, (k + 1) * m + i]); C.append((B[i] + B[j]) / 2 - (n[i] + n[j]) / 2 * deep * .5 - (o[i] + o[j]) / 2 * back * .35)
    raw(part, np.concatenate(R), Q, rim, np.array(C), t=np.repeat((0, .33, .66, 1.), m), root=B.mean(0), **{**dict(opal=.4, tone=0.), **(rimkw or {})}); return p, V, L


def tile(part, P, inside, h=.03, bevel=.035, deep=.07, shrink=.06, mat="shell", keep=.02, **kw):
    """A thick polygon with a bevel round its top. P: its outline; inside: a point under it."""
    P = planar(np.array([A(*p) for p in P]), [list(range(len(P)))], keep); c = P.mean(0); n = unit(sum(np.cross(P[k] - P[0], P[k + 1] - P[0]) for k in range(1, len(P) - 1))); n = n if n @ (c - np.asarray(inside, float)) > 0 else -n; m = len(P); E = [unit(np.cross(n, P[(i + 1) % m] - P[i])) for i in range(m)]; E = [e if e @ (c - P[i]) > 0 else -e for i, e in enumerate(E)]
    top = [P[i] + (E[i - 1] + E[i]) / max(1 + E[i - 1] @ E[i], .5) * bevel + n * h for i in range(m)]; low = [p + (c - p) * shrink - n * deep for p in P]; return loft(part, [low, list(P), top], mat, ts=(0, .4, 1), root=c - n * deep, axis=n, **kw)
