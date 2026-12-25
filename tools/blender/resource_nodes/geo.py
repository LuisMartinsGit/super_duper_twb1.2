# geo.py : builds the solid shapes the nodes are made of. Metres, z up, ground at z = 0.
# A Model is a polygon soup: every face knows its paint (mat), the stone or leaf it belongs to (comp),
# whether it is shaded smooth, and st = where on its leaf / crystal / log a corner lies (0..1).
import math
import numpy as np
import bpy, bmesh
from mathutils import Vector
from scipy.spatial import ConvexHull, HalfspaceIntersection, Voronoi

# ── paints ──
HOST, ORE, CRYSTAL, SOIL, LEAF, WOOD, FRUIT, STRAW, CLAY, SLATE, CAP, GILL, MOSS, OLD, SCORIA, BRONZE = range(16)


def unit(v):
    v = np.asarray(v, float)
    return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)


def rot_z(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1.0]])


def rot_axis(axis, a):
    x, y, z = unit(axis)
    c, s = math.cos(a), math.sin(a)
    t = 1 - c
    return np.array([[t*x*x+c, t*x*y-s*z, t*x*z+s*y], [t*x*y+s*z, t*y*y+c, t*y*z-s*x], [t*x*z-s*y, t*y*z+s*x, t*z*z+c]])


def tilt(lean, toward):
    """Rotation that leans the upright by `lean` radians toward compass angle `toward`."""
    return rot_axis((-math.sin(toward), math.cos(toward), 0), lean)


def frame_to(d):
    """Rotation whose z axis is d."""
    d = unit(d)
    up = np.array([0, 0, 1.0]) if abs(d[2]) < .95 else np.array([1.0, 0, 0])
    x = unit(np.cross(up, d))
    y = np.cross(d, x)
    return np.stack([x, y, d], 1)


class Model:
    def __init__(self, seed=0):
        self.V, self.n = [], 0
        self.F, self.mat, self.comp, self.smooth, self.st = [], [], [], [], []
        self.comps = []
        self.rng = np.random.default_rng(seed)

    def new_comp(self, **k):
        d = dict(tone=float(self.rng.random()), rnd=float(self.rng.random()), kind=0, o=np.zeros(3), ax=np.eye(3), dim=np.ones(3), dens=1.0, thin=False)
        d.update(k)
        self.comps.append(d)
        return len(self.comps) - 1

    def add(self, verts, faces, mat, comp=None, smooth=False, st=None, **k):
        verts = np.asarray(verts, float)
        if comp is None:
            comp = self.new_comp(**k)
        b = self.n
        self.V.append(verts)
        self.n += len(verts)
        for i, f in enumerate(faces):
            self.F.append([b + int(j) for j in f])
            self.mat.append(mat if np.isscalar(mat) else mat[i])
            self.comp.append(comp)
            self.smooth.append(smooth)
            self.st.append([tuple(q) for q in st[i]] if st is not None else [(0., 0.)] * len(f))
        return comp

    def arrays(self):
        V = np.concatenate(self.V) if self.V else np.zeros((0, 3))
        return V, self.F, np.array(self.mat, np.int32), np.array(self.comp, np.int32), np.array(self.smooth, bool), self.st

    def merge(self, other, R=None, t=None):
        V, F, m, c, s, st = other.arrays()
        R = np.eye(3) if R is None else R
        t = np.zeros(3) if t is None else np.asarray(t, float)
        base = len(self.comps)
        for d in other.comps:
            d = dict(d)
            d['o'] = R @ d['o'] + t
            d['ax'] = R @ d['ax']
            self.comps.append(d)
        b = self.n
        self.V.append(V @ R.T + t)
        self.n += len(V)
        for i, f in enumerate(F):
            self.F.append([b + j for j in f])
            self.mat.append(int(m[i])); self.comp.append(base + int(c[i])); self.smooth.append(bool(s[i])); self.st.append(st[i])

    def clip_square(self, half):
        """Greatest reach along x or y; for checks."""
        V = np.concatenate(self.V)
        return float(np.abs(V[:, :2]).max())


# ── stones ──────────────────────────────────────────────────────────────
def weld(P, d):
    """Points closer than d become one."""
    P = np.asarray(P, float)
    keep = []
    used = np.zeros(len(P), bool)
    for i in range(len(P)):
        if used[i]:
            continue
        near = (np.linalg.norm(P - P[i], axis=1) < d) & ~used
        used |= near
        keep.append(P[near].mean(0))
    return np.array(keep)


def from_planes(N, D, inside=None):
    """Corners of the solid { x : N x <= D }."""
    N = unit(N)
    D = np.asarray(D, float)
    if inside is None:
        from scipy.optimize import linprog
        r = linprog([0, 0, 0, -1], A_ub=np.c_[N, np.ones(len(N))], b_ub=D, bounds=[(None, None)]*3 + [(0, None)])
        if not r.success or r.x[3] < 1e-4:
            return None
        inside = r.x[:3]
    return HalfspaceIntersection(np.c_[N, -D], inside).intersections


def bevelled(P, width, flat_angle=5.0, min_edge=2.0):
    """Convex stone from its corners, its edges cut off. Returns verts, faces."""
    P = weld(P, max(1e-4, width * min_edge))
    if len(P) < 4:
        return None
    try:
        hull = ConvexHull(P)
    except Exception:
        return None
    bm = bmesh.new()
    idx = {}
    for i in hull.vertices:
        idx[i] = bm.verts.new(P[i])
    for tri, eq in zip(hull.simplices, hull.equations):
        a, b, c = (P[j] for j in tri)
        t = tri if np.dot(np.cross(b - a, c - a), eq[:3]) > 0 else tri[::-1]
        try:
            bm.faces.new([idx[j] for j in t])
        except ValueError:
            pass
    bm.normal_update()
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(flat_angle), use_dissolve_boundaries=False, verts=bm.verts[:], edges=bm.edges[:])
    if width > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:] + bm.verts[:], offset=width, offset_type='OFFSET', segments=1, profile=.5, affect='EDGES', clamp_overlap=True, material=-1)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bm.normal_update()
    bm.verts.index_update()
    V = np.array([v.co[:] for v in bm.verts])
    F = [[v.index for v in f.verts] for f in bm.faces if f.calc_area() > 1e-7]
    bm.free()
    return V, F


def add_stone(m, P, mat=HOST, width=.035, **k):
    """A convex stone from any cloud of corners."""
    r = bevelled(P, width)
    if r is None:
        return None
    V, F = r
    k.setdefault('o', np.array([V[:, 0].mean(), V[:, 1].mean(), V[:, 2].min()]))
    k.setdefault('dim', np.maximum(V.max(0) - V.min(0), 1e-3))
    return m.add(V, F, mat, **k)


def boulder(rng, size, planes=14, squareness=.35, flat_top=0., jitter=.16):
    """Corners of a rough stone: size = full lengths. squareness pulls it toward a box."""
    i = np.arange(planes) + .5
    ph = np.arccos(1 - 2*i/planes)
    th = np.pi*(1 + 5**.5)*i + rng.random()*6.28
    N = np.c_[np.cos(th)*np.sin(ph), np.sin(th)*np.sin(ph), np.cos(ph)] + rng.normal(0, .22, (planes, 3))
    N = unit(N)
    D = .5*(1 + rng.normal(0, jitter, planes))
    box = np.concatenate([np.eye(3), -np.eye(3)])
    box = unit(box + rng.normal(0, .07, (6, 3)))
    N = np.concatenate([N, box])
    D = np.concatenate([D + squareness*.22, np.full(6, .5 - squareness*.06) * (1 + rng.normal(0, .05, 6))])
    if flat_top:
        N = np.concatenate([N, unit([[rng.normal(0, .06), rng.normal(0, .06), 1]])])
        D = np.append(D, .5 - flat_top)
    P = from_planes(N, D)
    return P*np.asarray(size, float)


def outline(rng, rx, ry, n=7, jitter=.13, square=0.):
    a = np.sort((np.arange(n) + rng.uniform(-.32, .32, n))/n*2*np.pi) + rng.random()*6.28
    r = 1 + rng.normal(0, jitter, n)
    if square:
        k = 1/np.maximum(np.abs(np.cos(a)), np.abs(np.sin(a)))
        r = r*(1 - square) + r*k*square
    return np.c_[np.cos(a)*r*rx, np.sin(a)*r*ry]


def slab(rng, rx, ry, h, n=7, taper=.06, lean=0., jitter=.13, square=0., top_tilt=.03):
    """Corners of a flat stone standing on z = 0."""
    o = outline(rng, rx, ry, n, jitter, square)
    sh = rng.normal(0, 1, 2)*lean*h
    lo = np.c_[o*(1 + rng.uniform(-.02, .05, (n, 1))), np.zeros(n)]
    t = rng.normal(0, top_tilt, 2)
    hi2 = o*(1 - taper*rng.uniform(.3, 1.7, (n, 1))) + sh
    hi = np.c_[hi2, h*(1 + 0*hi2[:, 0]) + hi2 @ t]
    return np.concatenate([lo, hi])


def shard(rng, r, h, sides=5, slant=.5, taper=.25, flat=.7):
    """Corners of an upright splinter of rock with a slanted head, foot at z = 0."""
    a = np.sort((np.arange(sides) + rng.uniform(-.3, .3, sides))/sides*2*np.pi) + rng.random()*6.28
    rr = r*(1 + rng.normal(0, .12, sides))
    lo = np.c_[np.cos(a)*rr, np.sin(a)*rr*flat, np.zeros(sides)]
    q = rng.random()*6.28
    k = 1 - taper*rng.uniform(.6, 1.4, sides)
    hi = np.c_[np.cos(a)*rr*k, np.sin(a)*rr*flat*k, np.zeros(sides)]
    hi[:, 2] = h - slant*(np.cos(a - q)*.5 + .5)*r*1.6 - rng.random(sides)*.06*h
    return np.concatenate([lo, hi])


def place(P, R=None, at=(0, 0, 0)):
    P = np.asarray(P, float)
    if R is not None:
        P = P @ R.T
    return P + np.asarray(at, float)


# ── crystals ────────────────────────────────────────────────────────────
def crystal(m, rng, base, direction, r, h, mat=CRYSTAL, sides=6, tip=.42, width=None, deep=.5, tone=None, flat_tip=False, squash=1.0):
    """A six-sided prism with an uneven point. Grows from `base` along `direction`; `deep` metres of it are under the base."""
    R = frame_to(direction) @ rot_z(rng.random()*6.28)
    a = (np.arange(sides) + rng.uniform(-.16, .16, sides))/sides*2*np.pi
    N = [np.array([math.cos(x), math.sin(x), rng.normal(0, .015) + .03]) for x in a]
    D = [r*rng.uniform(.80, 1.08) for _ in a]
    if flat_tip:
        N.append(np.array([rng.normal(0, .10), rng.normal(0, .10), 1.0])); D.append(h)
    else:
        k = rng.integers(3, 5)
        q = rng.random()*6.28
        ax = rng.normal(0, .16, 2)*r                         # the point stands off the middle
        for i in range(k):
            b = q + (i + rng.uniform(-.2, .2))/k*2*np.pi
            slope = math.atan2(r*rng.uniform(.80, 1.15), h*tip*rng.uniform(.75, 1.2))
            n = np.array([math.cos(b)*math.cos(slope), math.sin(b)*math.cos(slope), math.sin(slope)])
            N.append(n); D.append(float(n @ np.array([ax[0], ax[1], h])))
    N.append(np.array([0, 0, -1.0])); D.append(deep)
    N = np.array(N); D = np.array(D)*1.0
    l = np.linalg.norm(N, axis=1); N = N/l[:, None]; D = D/l
    P = from_planes(N, D, inside=np.array([0, 0, .05*h]))
    P[:, 1] *= squash
    r2 = bevelled(P, width if width is not None else max(.010, min(.022, r*.085)), flat_angle=2.5, min_edge=1.7)
    if r2 is None:
        return None
    V, F = r2
    st = [[(0., (V[j, 2] + deep)/(h + deep)) for j in f] for f in F]
    base = np.asarray(base, float)
    return m.add(V @ R.T + base, F, mat, st=st, o=base - R[:, 2]*0, ax=R, dim=np.array([r, r*squash, h]), tone=float(rng.random()) if tone is None else tone, kind=1)


# ── columns: a floor of cells that fit together ─────────────────────────
def cells(rng, pts, clip, reach=None):
    """Voronoi cells of pts (n,2). The outer ones are open-ended, so no corner may lie further than `reach` from its point."""
    far = np.array([[-9, -9], [9, -9], [9, 9], [-9, 9], [0, -9], [0, 9], [9, 0], [-9, 0]], float)*3
    vor = Voronoi(np.concatenate([pts, far]))
    out = []
    for i in range(len(pts)):
        reg = vor.regions[vor.point_region[i]]
        if -1 in reg or not reg:
            out.append(None); continue
        P = vor.vertices[reg]
        P = P[np.argsort(np.arctan2(*(P - pts[i]).T[::-1]))]
        if reach:
            q = P - pts[i]; L = np.linalg.norm(q, axis=1, keepdims=True); P = pts[i] + q*np.minimum(1, reach/np.maximum(L, 1e-6))
        P = np.clip(P, -clip, clip)
        out.append(P)
    return out


def hex_points(rng, step, reach, jitter=.10):
    P = []
    n = int(reach/step) + 2
    for j in range(-n, n+1):
        for i in range(-n, n+1):
            P.append(((i + .5*(j % 2))*step, j*step*.866))
    P = np.array(P) + rng.normal(0, jitter*step, (len(P), 2))
    return P[np.linalg.norm(P, axis=1) < reach]


def column(m, rng, poly, top, deep=.85, gap=.012, mat=HOST, width=.022, head=.05, lean=None, at=None, **k):
    """A prism over a cell, its head slightly askew."""
    c = poly.mean(0)
    q = poly - c
    L = np.linalg.norm(q, axis=1, keepdims=True)
    q = q*np.maximum(.25, 1 - gap/np.maximum(L, 1e-3))
    t = rng.normal(0, head, 2)
    lo = np.c_[q, np.full(len(q), -deep)]
    hi = np.c_[q, top + q @ t]
    P = np.concatenate([lo, hi])
    R = np.eye(3) if lean is None else lean
    P = P @ R.T + np.array([c[0], c[1], 0]) + (0 if at is None else np.asarray(at, float))
    return add_stone(m, P, mat, width, **k)


# ── round things ────────────────────────────────────────────────────────
def lathe(m, profile, mat, at=(0, 0, 0), R=None, seg=12, wobble=0., ribs=0, rib=.0, rng=None, cap=True, scale=(1, 1, 1), **k):
    """Turned body from (radius, height) pairs, foot first."""
    rng = rng or m.rng
    pr = np.asarray(profile, float)
    n = len(pr)
    ph = rng.random()*6.28
    a = np.arange(seg)/seg*2*np.pi
    V = []
    for i, (r, z) in enumerate(pr):
        rr = r*(1 + wobble*np.sin(a*2 + ph + i*.4) + (rib*(np.abs(np.cos(a*ribs/2)) - .6) if ribs else 0))
        V.append(np.c_[np.cos(a)*rr, np.sin(a)*rr, np.full(seg, z)])
    V = np.concatenate(V)*np.asarray(scale, float)
    F, st = [], []
    for i in range(n-1):
        for j in range(seg):
            q = (j+1) % seg
            f = [i*seg+j, i*seg+q, (i+1)*seg+q, (i+1)*seg+j]
            s = [(j/seg, i/(n-1)), ((j+1)/seg, i/(n-1)), ((j+1)/seg, (i+1)/(n-1)), (j/seg, (i+1)/(n-1))]
            if pr[i, 0] < 1e-6: f, s = f[1:], s[1:]
            elif pr[i+1, 0] < 1e-6: f, s = f[:3], s[:3]
            F.append(f); st.append(s)
    if cap and pr[0, 0] > 1e-6:
        F.append(list(range(seg))[::-1]); st.append([(0, 0)]*seg)
    if cap and pr[-1, 0] > 1e-6:
        F.append([(n-1)*seg+j for j in range(seg)]); st.append([(0, 1)]*seg)
    R = np.eye(3) if R is None else R
    V = V @ R.T + np.asarray(at, float)
    h = pr[:, 1].max() - pr[:, 1].min()
    return m.add(V, F, mat, smooth=True, st=st, o=np.asarray(at, float), ax=R, dim=np.array([pr[:, 0].max(), pr[:, 0].max(), max(h, 1e-3)]), **k)


def ball(m, at, r, mat=FRUIT, seg=8, rings=5, scale=(1, 1, 1), R=None, **k):
    p = [(math.sin(math.pi*i/rings)*r, -math.cos(math.pi*i/rings)*r) for i in range(rings+1)]
    p[0] = (0, -r); p[-1] = (0, r)
    return lathe(m, p, mat, at=at, R=R, seg=seg, scale=scale, **k)


def tube(m, path, radii, mat, seg=8, smooth=True, cap=True, wobble=0., rng=None, squash=1., **k):
    """A bent body along a path of points."""
    rng = rng or m.rng
    path = np.asarray(path, float)
    radii = np.broadcast_to(np.asarray(radii, float), len(path))
    n = len(path)
    d = np.gradient(path, axis=0)
    d = unit(d)
    ref = np.array([0, 0, 1.0]) if abs(d[0][2]) < .9 else np.array([1.0, 0, 0])
    x = unit(np.cross(ref, d[0]))
    V = []
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
    a = np.arange(seg)/seg*2*np.pi
    ph = rng.random()*6.28
    for i in range(n):
        x = unit(x - d[i]*(x @ d[i]))
        y = np.cross(d[i], x)
        r = radii[i]*(1 + wobble*np.sin(a*3 + ph + i*1.3) + wobble*.6*np.sin(a*2 - ph + i*.7))
        V.append(path[i] + np.outer(np.cos(a)*r, x) + np.outer(np.sin(a)*r*squash, y))
    V = np.concatenate(V)
    F, st = [], []
    for i in range(n-1):
        for j in range(seg):
            q = (j+1) % seg
            F.append([i*seg+j, i*seg+q, (i+1)*seg+q, (i+1)*seg+j])
            t0, t1 = L[i]/L[-1], L[i+1]/L[-1]
            st.append([(j/seg, t0), ((j+1)/seg, t0), ((j+1)/seg, t1), (j/seg, t1)])
    c = m.add(V, F, mat, smooth=smooth, st=st, o=path[0], ax=frame_to(path[-1]-path[0]), dim=np.array([radii.max(), radii.max(), L[-1]]), **k)
    if cap:
        cm = k.get('capmat', mat)
        for i, rev in ((0, True), (n-1, False)):
            ring = [i*seg+j for j in range(seg)]
            ctr = len(V)
            vv = np.concatenate([V[ring], V[ring].mean(0, keepdims=True)])
            fs = [[(j+1) % seg, j, seg] if rev else [j, (j+1) % seg, seg] for j in range(seg)]
            m.add(vv, fs, CAP if mat == WOOD else mat, st=[[(1, 0), (1, 0), (0, 0)]]*seg, o=vv[-1], ax=frame_to(d[i]), dim=np.array([radii[i], radii[i], radii[i]]), tone=m.comps[c]['tone'])
    return c


# ── leaves and blades: thin, seen from both sides ───────────────────────
def leaf(m, root, d, side, length, width, mat=LEAF, segs=3, bend=.5, fold=.25, shape='leaf', dens=1.0, comp=None, roll=0., **k):
    """A strip two faces wide, folded along its middle, that bends down as it goes."""
    root = np.asarray(root, float)
    d = unit(d)
    side = unit(np.asarray(side, float) - d*(np.asarray(side, float) @ d))
    up = np.cross(side, d)
    if roll:
        Rr = rot_axis(d, roll); side = Rr @ side; up = Rr @ up
    p = root.copy()
    V, st = [], []
    t = np.linspace(0, 1, segs+1)
    if shape == 'leaf': w = np.sin(np.pi*np.clip(t*.86 + .07, 0, 1))**.8
    elif shape == 'blade': w = (1 - t)**.7*.92 + .08*(t < 1)
    elif shape == 'spear': w = np.sin(np.pi*np.clip(t*.80 + .20, 0, 1))**.7
    elif shape == 'round': w = np.sqrt(np.clip(1 - (2*np.clip(t*.96+.04, 0, 1) - 1)**2, 0, 1))
    else: w = np.asarray(shape, float)
    step = length/segs
    ang = bend/segs
    for i in range(segs+1):
        ww = w[i]*width*.5
        lift = up*fold*ww
        V += [p - side*ww + lift, p.copy(), p + side*ww + lift]
        st += [(0., t[i]), (.5, t[i]), (1., t[i])]
        R = rot_axis(side, -ang)                     # toward the ground
        d = R @ d; up = R @ up
        p = p + d*step
    F, S = [], []
    for i in range(segs):
        a = i*3
        for q in (0, 1):
            f = [a+q, a+q+1, a+q+4, a+q+3]
            P = np.array([V[j] for j in f])
            if np.linalg.norm(P[2]-P[3]) < 1e-5: f = f[:3]
            elif np.linalg.norm(P[0]-P[1]) < 1e-5: f = f[1:]
            F.append(f); S.append([st[j] for j in f])
    return m.add(np.array(V), F, mat, comp=comp, smooth=True, st=S, **({} if comp is not None else dict(o=root, ax=frame_to(d), dim=np.array([width, width, length]), thin=True, dens=dens, strip=(length, width), **k)))


def tuft(m, rng, at, n=9, height=.5, spread=.16, width=.022, lean=.35, mat=STRAW, bend=.6, tone=None, segs=2, seeds=0., wind=None):
    """A clump of grass blades."""
    base = np.asarray(at, float)
    for i in range(n):
        a = rng.random()*6.28
        r = spread*math.sqrt(rng.random())
        l = lean*rng.uniform(.3, 1.2)
        q = a + rng.normal(0, .5)
        d = np.array([math.cos(q)*math.sin(l), math.sin(q)*math.sin(l), math.cos(l)])
        if wind is not None: d = d + np.asarray(wind)*.25
        side = np.array([-math.sin(q), math.cos(q), 0]) + rng.normal(0, .3, 3)
        h = height*rng.uniform(.55, 1.1)
        leaf(m, base + [math.cos(a)*r, math.sin(a)*r, -.10], d, side, h + .10, width*rng.uniform(.8, 1.3), mat, segs, bend*rng.uniform(.3, 1.3), .2, 'blade', dens=.8, tone=float(rng.random()) if tone is None else float(np.clip(tone + rng.normal(0, .12), 0, 1)), kind=2 if rng.random() < seeds else 0)


def leaf4(m, root, d, n, L, W, mat=LEAF, droop=.25, fold=.22, **k):
    """A leaf of four faces, folded along its rib, tip hanging."""
    root = np.asarray(root, float); d = unit(d); s = unit(np.cross(n, d)); n = np.cross(s, d)
    V = np.array([root, root + d*L*.40 - s*W*.5, root + d*L*.48 - n*fold*W*.5, root + d*L*.40 + s*W*.5, root + d*L*.98 - n*droop*L])
    q = [(.5, 0.), (0., .42), (.5, .48), (1., .42), (.5, 1.)]; F = [[0, 2, 1], [1, 2, 4], [0, 3, 2], [2, 3, 4]]
    return m.add(V, F, mat, smooth=True, st=[[q[j] for j in f] for f in F], o=root, ax=np.stack([s, d, n], 1), dim=np.array([W, L, L]), thin=True, strip=(L, W), **k)


def lobed(m, rng, root, d, n, size, mat=LEAF, droop=.30, deep=.64, **k):
    """A broad leaf cut into five lobes, as vines and gourds have them."""
    root = np.asarray(root, float); d = unit(d); s = unit(np.cross(n, d)); n = np.cross(s, d); c = root + d*size*.40 + n*size*.05
    V, st = [c], [(.5, .40)]
    for a, r in ((180, .40), (-122, .44), (-90, .34), (-60, .52), (-30, .36), (0, .60), (30, .36), (60, .52), (90, .34), (122, .44)):
        a = math.radians(a + rng.normal(0, 3)); r = r*(1 + rng.normal(0, .06))*(1 if r > .37 or abs(a) > 3 else deep/.64); x, y = -math.sin(a)*r, math.cos(a)*r
        V.append(c + (d*y + s*x)*size - n*size*(droop*(r/.5)**2*(.55 if abs(a) > 3 else 1)*rng.uniform(.7, 1.25)*.5 + .05)); st.append((.5 + x*.9, .40 + y*.95))
    F = [[0, i, i % 10 + 1] for i in range(1, 11)]
    return m.add(np.array(V), F, mat, smooth=True, st=[[st[j] for j in f] for f in F], o=root, ax=np.stack([s, d, n], 1), dim=np.array([size, size, size]), thin=True, strip=(size, size), lobed=True, **k)


def clump(m, rng, at, blobs, n, L=.17, W=.11, pal=0, low=-.30, heart=.82, big=False, spread=.8):
    """Foliage: rounded masses, leaves laid over them like shingles round a dark heart. blobs = (centre, half sizes)."""
    at = np.asarray(at, float); B = [(np.asarray(c, float), np.asarray(r, float)*np.ones(3)) for c, r in blobs]
    for c, r in B: ball(m, at + c, 1.0, LEAF, seg=8, rings=5, scale=r*heart, pal=pal, wobble=.07, tone=0.0, heart=True)
    ar = np.array([(r[0]*r[1] + r[0]*r[2] + r[1]*r[2]) for c, r in B]); ks = np.maximum(3, np.round(n*ar/ar.sum())).astype(int)
    for (c, r), k in zip(B, ks):
        q0 = rng.random()*6.28
        for i in range(k):
            u = 1 - (i + rng.uniform(.2, .8))/k*(1 - low); a = q0 + i*2.39996 + rng.normal(0, .18); s = math.sqrt(max(0, 1 - u*u)); N = np.array([math.cos(a)*s, math.sin(a)*s, u]); p = c + r*N*rng.uniform(.90, 1.02)
            if at[2] + p[2] < .015 or any(np.linalg.norm((p - c2)/r2) < .88 for c2, r2 in B if c2 is not c): continue
            nn = unit(N/r); t = np.array([0, 0, -1.0]) + nn*nn[2]
            if np.linalg.norm(t) < .35: b = rng.random()*6.28; t = np.array([math.cos(b), math.sin(b), 0.])
            d = unit(unit(t)*rng.uniform(.45, 1.0) + nn*rng.uniform(.35, .35 + spread) + rng.normal(0, .22, 3)); l = L*rng.uniform(.78, 1.22)
            if big: lobed(m, rng, at + p - d*l*.35, d, nn + rng.normal(0, .18, 3), l, pal=pal, droop=rng.uniform(.2, .45))
            else: leaf4(m, at + p - d*l*.40, d, nn + rng.normal(0, .15, 3), l, W*rng.uniform(.85, 1.15), pal=pal, droop=rng.uniform(.10, .38))


def heap(m, rng, at, rx, ry, h, turn=0., mat=None, n=11, deep=.35):
    """Turned earth: a low heap whose rim runs under the ground."""
    a = np.arange(n)/n*2*math.pi; q = 1 + rng.normal(0, .06, n) + .06*np.sin(2*a + rng.random()*6); V = []
    for s, z in ((1.04, -deep), (1.0, -.02), (.74, h*.62), (.40, h*.95)): V.append(np.c_[np.cos(a)*q*rx*s, np.sin(a)*q*ry*s, np.full(n, z) + (rng.normal(0, h*.10, n) if z > 0 else 0)])
    V.append(np.array([[0, 0, h]])); V = np.concatenate(V) @ rot_z(turn).T + np.asarray(at, float); F = [[i*n + j, i*n + (j+1) % n, (i+1)*n + (j+1) % n, (i+1)*n + j] for i in range(3) for j in range(n)] + [[3*n + j, 3*n + (j+1) % n, 4*n] for j in range(n)]
    return m.add(V, F, SOIL if mat is None else mat, smooth=True, o=np.asarray(at, float), dim=np.array([rx, ry, max(h, .01)]))
