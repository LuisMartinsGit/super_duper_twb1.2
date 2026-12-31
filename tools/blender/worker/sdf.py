"""sdf.py - solids as distance fields: what the Worker is sculpted from.

A solid is a function of places (n, 3) that says how far each is from its surface, negative inside. Solids are added
with a soft seam (smin), cut out of each other (cut) and wrapped in what bounds them, so that a head of two hundred
pieces is still read in seconds. Metres, Y up, +Z ahead, his left hand at +X."""
import numpy as np
F = np.float32


def A(*a): return np.asarray(a[0] if len(a) == 1 else a, F)
def L(v): return np.sqrt(np.einsum("ij,ij->i", v, v))
def unit(v): v = np.asarray(v, float); return (v / np.linalg.norm(v)).astype(F)


def rot(axis, deg):
    """A turn about an axis, as a matrix whose columns are the turned axes."""
    a = np.asarray(axis, float); a = a / np.linalg.norm(a); t = np.radians(deg); c, s = np.cos(t), np.sin(t); x, y, z = a
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s], [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s], [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]], F)


def frame(z, x=None):
    """Axes of a solid that looks along z; x as near as can be to the one given."""
    z = unit(z); x = np.cross([0, 1, 0], z) if x is None else np.asarray(x, float); x = x - z * (x @ z)
    if np.linalg.norm(x) < 1e-6: x = np.cross([1, 0, 0], z)
    x = unit(x); return np.stack([x, np.cross(z, x), z], 1).astype(F)


# ── solids ───────────────────────────────────────────────────────────────────────────────────────────────────────────

def sphere(p, c, r): return L(p - A(c)) - F(r)


def ellipsoid(p, c, r, R=None):
    q = p - A(c)
    if R is not None: q = q @ A(R)
    r = A(r); k0 = L(q / r); k1 = L(q / (r * r)); return np.where(k1 > 1e-9, k0 * (k0 - 1) / np.maximum(k1, 1e-9), -r.min()).astype(F)


def capsule(p, a, b, r):
    a = A(a); ba = A(b) - a; pa = p - a; h = np.clip(pa @ ba / (ba @ ba), 0, 1); return L(pa - h[:, None] * ba) - F(r)


def rcone(p, a, b, r1, r2):
    """A cone with a ball at each end: r1 at a, r2 at b."""
    a = A(a); ba = A(b) - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1 / l2; pa = p - a; y = pa @ ba; z = y - l2
    x2 = np.einsum("ij,ij->i", pa * l2 - y[:, None] * ba, pa * l2 - y[:, None] * ba); y2 = y * y * l2; z2 = z * z * l2; k = np.sign(rr) * rr * rr * x2
    d = (np.sqrt(x2 * a2 * il2) + y * rr) * il2 - r1; c2 = np.sign(y) * a2 * y2 < k; d = np.where(c2, np.sqrt(x2 + y2) * il2 - r1, d); c1 = np.sign(z) * a2 * z2 > k
    return np.where(c1, np.sqrt(x2 + z2) * il2 - r2, d).astype(F)


def box(p, c, h, r=0., R=None):
    q = p - A(c)
    if R is not None: q = q @ A(R)
    q = np.abs(q) - (A(h) - F(r)); return (L(np.maximum(q, 0)) + np.minimum(q.max(1), 0) - F(r)).astype(F)


def cyl(p, a, b, r, rnd=0.):
    """A cylinder from a to b with flat ends, its edges rounded by rnd."""
    a = A(a); b = A(b); n = unit(b - a); a = a + n * rnd; b = b - n * rnd; ba = b - a; pa = p - a; baba = float(ba @ ba); paba = pa @ ba
    x = L(pa * baba - paba[:, None] * ba) - (r - rnd) * baba; y = np.abs(paba - baba * .5) - baba * .5; x2 = x * x; y2 = y * y * baba
    d = np.where(np.maximum(x, y) < 0, -np.minimum(x2, y2), np.where(x > 0, x2, 0) + np.where(y > 0, y2, 0)); return (np.sign(d) * np.sqrt(np.abs(d)) / baba - rnd).astype(F)


def torus(p, c, n, R, r):
    q = p - A(c); n = unit(n); h = q @ n; d = L(q - h[:, None] * n); return (np.sqrt((d - R) ** 2 + h * h) - r).astype(F)


def plane(p, c, n): return ((p - A(c)) @ unit(n)).astype(F)


def tube(p, pts, radii, k=0.):
    """Cones end to end through the points."""
    d = None
    for i in range(len(pts) - 1):
        e = rcone(p, pts[i], pts[i + 1], radii[i], radii[i + 1]); d = e if d is None else (smin(d, e, k) if k else np.minimum(d, e))
    return d


def spline(pts, n=4):
    """Points on the smooth line through the given ones (Catmull-Rom), n to a span."""
    P = np.asarray(pts, float); P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); out = []
    for i in range(1, len(P) - 2):
        for t in np.arange(n) / n: out.append(.5 * ((2 * P[i]) + (-P[i - 1] + P[i + 1]) * t + (2 * P[i - 1] - 5 * P[i] + 4 * P[i + 1] - P[i + 2]) * t * t + (-P[i - 1] + 3 * P[i] - 3 * P[i + 1] + P[i + 2]) * t ** 3))
    out.append(P[-2]); return np.array(out, F)


class Loft:
    """A solid of rounded cross-sections stacked along Y. rows: (y, cx, cz, rx, rz); n: 2 is an ellipse, more is squarer."""
    def __init__(s, rows, n=2., cap=.0, step=.002):
        r = np.asarray(rows, float); s.y0, s.y1 = r[0, 0], r[-1, 0]; s.n = n; s.cap = cap; s.t = np.arange(s.y0, s.y1 + step, step)
        from scipy.interpolate import PchipInterpolator
        s.tab = [PchipInterpolator(r[:, 0], r[:, i])(s.t).astype(F) for i in range(1, 5)]
    def at(s, y): return [np.interp(y, s.t, t).astype(F) for t in s.tab]
    def __call__(s, p, grow=0.):
        cx, cz, rx, rz = s.at(p[:, 1]); rx = rx + grow; rz = rz + grow; qx = np.abs((p[:, 0] - cx) / rx); qz = np.abs((p[:, 2] - cz) / rz)
        f = (qx ** s.n + qz ** s.n) ** (1 / s.n); d = (f - 1) * np.minimum(rx, rz); e = np.maximum(s.y0 - p[:, 1], p[:, 1] - s.y1) - grow
        return (smax(d, e, s.cap) if s.cap else np.maximum(d, e)).astype(F)


# ── putting them together ────────────────────────────────────────────────────────────────────────────────────────────

def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k; return (np.minimum(a, b) - h * h * k * F(.25)).astype(F)
def smax(a, b, k): return -smin(-a, -b, k)
def cut(a, b, k=0.): return smax(a, -b, k) if k else np.maximum(a, -b)
def both(p):
    """The same on both sides: what is made for his left is made for his right."""
    q = p.copy(); q[:, 0] = np.abs(q[:, 0]); return q
def mirror(p):
    q = p.copy(); q[:, 0] = -q[:, 0]; return q


def near(f, c, r):
    """f, asked only where it can matter: within r of c. Elsewhere the way to that ball stands in for it."""
    c = A(c)
    def g(p):
        d = L(p - c) - F(r); q = d < 0; out = d + F(r * .25)
        if q.any(): out[q] = f(p[q])
        return out.astype(F)
    return g


# ── from a field to a mesh ───────────────────────────────────────────────────────────────────────────────────────────

def volume(f, lo, hi, h, coarse=4, slack=1.6, chunk=1 << 21):
    """f on a grid of step h over the box: first roughly, then exactly where the surface can be. Slab by slab, so that a
    large box does not need its three coordinates in memory at once."""
    from scipy.ndimage import map_coordinates
    lo = np.asarray(lo, float); hi = np.asarray(hi, float); n = np.ceil((hi - lo) / h).astype(int) + 1; nc = (n - 1) // coarse + 2
    ax = [lo[i] + np.arange(nc[i]) * h * coarse for i in range(3)]; g = np.stack(np.meshgrid(*ax, indexing="ij"), -1).reshape(-1, 3).astype(F)
    dc = np.concatenate([f(g[i:i + chunk]) for i in range(0, len(g), chunk)]).reshape(nc); del g
    if coarse == 1: return dc[:n[0], :n[1], :n[2]].astype(F), lo, h
    fine = np.empty(tuple(n), F); jj, kk = np.meshgrid(np.arange(n[1]) / coarse, np.arange(n[2]) / coarse, indexing="ij"); slab = max(1, int(4e6 // (n[1] * n[2])))
    for i0 in range(0, n[0], slab):
        i1 = min(i0 + slab, n[0]); shape = (i1 - i0, n[1], n[2]); ii = np.broadcast_to((np.arange(i0, i1) / coarse)[:, None, None], shape); fine[i0:i1] = map_coordinates(dc, [ii, np.broadcast_to(jj, shape), np.broadcast_to(kk, shape)], order=1, mode="nearest")
    band = np.abs(fine) < h * coarse * slack; ii = np.argwhere(band).astype(np.int32); del band
    for i in range(0, len(ii), chunk): k = ii[i:i + chunk]; fine[k[:, 0], k[:, 1], k[:, 2]] = f((lo + k * h).astype(F))
    return fine, lo, h


def surface(vol, lo, h):
    """The surface where the field is nought: corners and faces, turned so that they look outward."""
    from skimage.measure import marching_cubes
    from scipy.ndimage import map_coordinates
    v, f, n, _ = marching_cubes(vol, 3.1e-6, spacing=(h, h, h))          # never exactly nought: a flat cut that falls on the grid would leave faces without area
    if np.median(map_coordinates(vol, ((v + n * h) / h).T, order=1, mode="nearest")) < 0: n = -n
    v = v + lo; a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]; fn = np.cross(b - a, c - a)
    if (fn * n[f[:, 0]]).sum() < 0: f = f[:, ::-1]
    return v.astype(F), f.astype(np.int32), n.astype(F)


def grad(f, p, e=4e-4):
    """Which way the field rises: the surface's normal."""
    k = np.array([[1, -1, -1], [-1, -1, 1], [-1, 1, -1], [1, 1, 1]], F); g = np.zeros_like(p)
    for d in k: g += d * f(p + d * F(e))[:, None]
    return g / np.maximum(L(g), 1e-12)[:, None]


# ── what is drawn on a solid ─────────────────────────────────────────────────────────────────────────────────────────

class Strokes:
    """Lines drawn on a solid, as a sculptor draws folds and seams: a ridge where depth is more than nought, a furrow
    where it is less. Taken off the solid's field, they move its surface."""
    bold = (1., 1.)                                                           # how much broader and deeper every line is drawn than it is given
    def __init__(s, sym=True): s.items = []; s.sym = sym
    def add(s, pts, width, depth, taper=.5, f=None):
        """f: a solid the line is first laid onto."""
        pts = np.asarray(pts, F)
        if f is not None: pts = laid(f, pts, 24)
        s.items.append((pts, F(width * Strokes.bold[0]), F(depth * Strokes.bold[1]), taper)); return s
    def __call__(s, p):
        p = both(p) if s.sym else p; out = np.zeros(len(p), F)
        for pts, w, dep, taper in s.items:
            c = (pts.min(0) + pts.max(0)) / 2; r = np.linalg.norm(pts - c, axis=1).max() + 3 * w; q = np.einsum("ij,ij->i", p - c, p - c) < r * r
            if not q.any(): continue
            pp = p[q]; best = np.full(len(pp), 1e9, F); bt = np.zeros(len(pp), F); n = len(pts) - 1
            for i in range(n):
                a = pts[i]; ba = pts[i + 1] - a; h = np.clip((pp - a) @ ba / max(float(ba @ ba), 1e-12), 0, 1); d = L(pp - a - h[:, None] * ba); b = d < best; best = np.where(b, d, best); bt = np.where(b, (i + h) / n, bt)
            k = np.exp(-(best / w) ** 2)
            if taper: k = k * np.maximum(np.sin(np.pi * np.clip(bt, 0, 1)), 0) ** taper
            out[q] += dep * k
        return out
    def dist(s, p):
        """How far each place is from the nearest of the lines."""
        p = both(p) if s.sym else p; best = np.full(len(p), 1e9, F)
        for pts, w, dep, taper in s.items:
            for i in range(len(pts) - 1):
                a = pts[i]; ba = pts[i + 1] - a; h = np.clip((p - a) @ ba / max(float(ba @ ba), 1e-12), 0, 1); best = np.minimum(best, L(p - a - h[:, None] * ba))
        return best


def laid(f, pts, n=12):
    """Places brought onto a solid's surface, the nearest way."""
    p = np.asarray(pts, F).copy()
    for _ in range(n): p = p - grad(f, p) * (f(p) * F(.9))[:, None]
    return p


def ring(a, b, t, r, a0=0, a1=360, n=14, up=(0, 0, 1)):
    """Places round the line from a to b, at t of the way: from angle a0 to a1, counted from `up` to the side."""
    a = A(a); b = A(b); R = frame(b - a, up); c = a + (b - a) * F(t); th = np.radians(np.linspace(a0, a1, n)); return (c + r * (np.cos(th)[:, None] * R[:, 1] + np.sin(th)[:, None] * R[:, 0])).astype(F)


def line(a, b, n=6): a = A(a); b = A(b); return (a + (b - a) * np.linspace(0, 1, n, dtype=F)[:, None]).astype(F)
