"""Alanthor's parts for painted buildings: black tile with toothed gold eaves, red lacquered posts, warm stone in heavy blocks, clockwork of iron and gold, aether light.
Few and heavy parts: nothing is thinner than a hand. Metres; x to the right as one looks at the front, y away to the back, z up."""
import math, random
import numpy as np
from contextlib import contextmanager
RAD = math.radians; C = lambda a: math.cos(RAD(a)); S = lambda a: math.sin(RAD(a)); V = lambda *a: np.array(a[0] if len(a) == 1 else a, float)
unit = lambda v: v/max(1e-12, np.linalg.norm(v))
def Tm(p): M = np.eye(4); M[:3, 3] = p; return M
def Rz(a): M = np.eye(4); M[0, :2] = C(a), -S(a); M[1, :2] = S(a), C(a); return M
def Rx(a): M = np.eye(4); M[1, 1:3] = C(a), -S(a); M[2, 1:3] = S(a), C(a); return M
def Ry(a): M = np.eye(4); M[0, 0], M[0, 2], M[2, 0], M[2, 2] = C(a), S(a), -S(a), C(a); return M
def Sc(s): M = np.eye(4); s = (s, s, s) if isinstance(s, (int, float)) else s; M[0, 0], M[1, 1], M[2, 2] = s; return M
def at(p=(0, 0, 0), rz=0, rx=0, ry=0, s=1): return Tm(p) @ Rz(rz) @ Ry(ry) @ Rx(rx) @ Sc(s)
def frame(o, x, z):
    """Local x along x, local z along z (made square), at o."""
    z = unit(V(z)); x = unit(V(x) - z*np.dot(V(x), z)); y = np.cross(z, x); M = np.eye(4); M[:3, 0], M[:3, 1], M[:3, 2], M[:3, 3] = x, y, z, o; return M
def ap(T, p): return T[:3, :3] @ V(p) + T[:3, 3]
def pc(c, a, r, z=0.): return V(c[0] + r*C(a), c[1] + r*S(a), z)
class Kit:
    def __init__(s): s.clear()
    def clear(s): s.pieces, s.lamps, s.flames, s.movers, s.stack, s.grp, s.mv, s.kinds = [], [], [], [], [np.eye(4)], "", -1, {}
K = Kit()
@contextmanager
def place(T):
    """Everything inside is built in the space of T."""
    K.stack.append(K.stack[-1] @ T)
    try: yield
    finally: K.stack.pop()
@contextmanager
def group(name):
    was, K.grp = K.grp, name
    try: yield
    finally: K.grp = was
@contextmanager
def moving(kind, pivot, axis=(0, 0, 1), turn=10., tilt=0., bob=0., beat=5.):
    """What is inside turns (spin: seconds a round, less than 0 the other way), rocks (tilt: radians, turn: seconds there and back), floats, or turns by tilt when the game says so (door: PaintedBuilding.Doors)."""
    M = K.stack[-1]; e = dict(kind=kind, pivot=ap(M, pivot), axis=unit(M[:3, :3] @ V(axis)), turn=turn, tilt=tilt, bob=bob, beat=beat); K.movers.append(e); was, K.mv = K.mv, len(K.movers)-1
    try: yield
    finally: K.mv = was
def lamp(p, kind="aether", k=1.):
    """Light of its own: colour as strong as a surface one metre away gets it."""
    c, r = dict(aether=((.033, .151, .329), 5.4), warm=((.253, .127, .041), 5.3), fire=((.329, .115, .026), 5.4))[kind]; q = ap(K.stack[-1], p); K.lamps.append([*q, *[x*k for x in c], r*min(1.15, max(.8, k**.25))])
def tri_poly(P):
    """Triangles of a flat face, which may be hollowed."""
    n = len(P)
    if n == 3: return [(0, 1, 2)]
    N = np.zeros(3)
    for i in range(n): a, b = P[i], P[(i+1) % n]; N += np.cross(a, b)
    N = unit(N); cr = [np.dot(np.cross(P[i]-P[i-1], P[(i+1) % n]-P[i]), N) for i in range(n)]
    if min(cr) >= -1e-9:
        if n == 4: return [(0, 1, 2), (0, 2, 3)] if np.linalg.norm(P[2]-P[0]) <= np.linalg.norm(P[3]-P[1]) + 1e-9 else [(0, 1, 3), (1, 2, 3)]
        return [(0, i, i+1) for i in range(1, n-1)]
    ix, out = list(range(n)), []
    while len(ix) > 3:
        ok = False
        for k in range(len(ix)):
            a, b, c = ix[k-1], ix[k], ix[(k+1) % len(ix)]
            if np.dot(np.cross(P[b]-P[a], P[c]-P[b]), N) <= 1e-12: continue
            if any(all(np.dot(np.cross(P[q]-P[p], P[j]-P[p]), N) >= -1e-12 for p, q in ((a, b), (b, c), (c, a))) for j in ix if j not in (a, b, c)): continue
            out.append((a, b, c)); ix.pop(k); ok = True; break
        if not ok: out += [(ix[0], ix[i], ix[i+1]) for i in range(1, len(ix)-1)]; return out
    return out + [tuple(ix)]
def obj(verts, faces, m, name="part", smooth=0, T=None, uv=None):
    """One piece. faces wind counter-clockwise from outside. smooth: angle up to which faces run into each other. uv: per face, per corner."""
    M = K.stack[-1] if T is None else K.stack[-1] @ T; P = np.asarray([V(v) for v in verts]) if not isinstance(verts, np.ndarray) else verts.astype(float); P = P @ M[:3, :3].T + M[:3, 3]; flip = np.linalg.det(M[:3, :3]) < 0; tris, tf, tu = [], [], []
    for fi, f in enumerate(faces):
        f = list(f); u = list(uv[fi]) if uv is not None else None
        if flip: f = f[::-1]; u = u[::-1] if u is not None else None
        for t in tri_poly(P[f]): tris.append([f[i] for i in t]); tf.append(fi); tu.append([u[i] for i in t] if u is not None else [(0, 0)]*3)
    if not tris: return None
    ix = np.array(tris); T3 = P[ix]; n = np.cross(T3[:, 1]-T3[:, 0], T3[:, 2]-T3[:, 0]); ar = np.linalg.norm(n, axis=1); keep = ar > 1e-9
    if not keep.any(): return None
    ix, T3, n, ar = ix[keep], T3[keep], n[keep], ar[keep]; tu = np.array(tu, float)[keep]; fn = n/ar[:, None]; N = np.repeat(fn[:, None], 3, 1)
    if smooth:
        _, vi = np.unique(np.round(P, 4), axis=0, return_inverse=True); vi = vi.ravel()[ix]; co = math.cos(RAD(smooth)); by = {}
        for t in range(len(ix)):
            for k in range(3): by.setdefault(vi[t, k], []).append(t)
        for t in range(len(ix)):
            for k in range(3): q = by[vi[t, k]]; q = [j for j in q if np.dot(fn[j], fn[t]) >= co]; N[t, k] = unit((fn[q]*ar[q, None]).sum(0))
    K.pieces.append(dict(m=m, name=name, grp=K.grp, mv=K.mv, sm=int(bool(smooth)), T=T3, N=N, U=tu)); return K.pieces[-1]
# ── plain bodies ──
BOX = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
def box(w, d, h, p=(0, 0, 0), m="wstone", name="box", rz=0, T=None):
    """p: middle of its foot."""
    x, y = w/2, d/2; return obj([(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0), (-x, -y, h), (x, -y, h), (x, y, h), (-x, y, h)], BOX, m, name, T=(Tm(p) @ Rz(rz)) if T is None else T @ Tm(p) @ Rz(rz))
def frus(w0, d0, w1, d1, h, p=(0, 0, 0), m="wstone", name="block", rz=0, T=None):
    x, y, a, b = w0/2, d0/2, w1/2, d1/2; return obj([(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0), (-a, -b, h), (a, -b, h), (a, b, h), (-a, b, h)], BOX, m, name, T=(Tm(p) @ Rz(rz)) if T is None else T @ Tm(p) @ Rz(rz))
def bar(a, b, w, h=None, m="gold", name="bar", up=(0, 0, 1)):
    """Square bar from a to b, w wide, h tall."""
    a, b = V(a), V(b); d = b-a; L = np.linalg.norm(d); h = h or w
    if L < 1e-6: return None
    u = V(up); u = u if abs(np.dot(d/L, unit(u))) < .985 else V(1, 0, 0); T = frame((a+b)/2, d, unit(u - d/L*np.dot(u, d/L))); x, y, z = L/2, w/2, h/2; return obj([(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)], BOX, m, name, T=T)
def slab(P, m, name="slab", thick=.05, uv=None):
    """A flat many-sided plate; its upper side is the one the points run round counter-clockwise."""
    P = [V(p) for p in P]; n = np.zeros(3)
    for i in range(len(P)): n += np.cross(P[i], P[(i+1) % len(P)])
    n = unit(n); k = len(P); v = P + [p - n*thick for p in P]; return obj(v, [tuple(range(k)), tuple(range(2*k-1, k-1, -1))] + [((i+1) % k, i, k+i, k+(i+1) % k) for i in range(k)], m, name)
def lathe(prof, n=12, p=(0, 0, 0), m="gold", name="turned", smooth=40, rz=0, T=None, caps=True, a0=0., a1=360.):
    """Turned about z. prof: (r, z) from the foot up (or closed the other way round)."""
    full = abs(a1-a0-360) < 1e-6; k = n if full else n+1; v, f, ring = [], [], []; M = (Tm(p) @ Rz(rz)) if T is None else T @ Tm(p) @ Rz(rz)
    for r, z in prof:
        if r < 1e-6: ring.append([len(v)]*k); v.append((0, 0, z))
        else: ring.append(list(range(len(v), len(v)+k))); v += [(r*C(a0 + (a1-a0)*i/n), r*S(a0 + (a1-a0)*i/n), z) for i in range(k)]
    up = sum((prof[i+1][1]-prof[i][1])*(prof[i+1][0]+prof[i][0]) for i in range(len(prof)-1)) >= 0
    for a, b in zip(ring, ring[1:]):
        for i in range(n):
            j = (i+1) % k; q = [a[i], a[j], b[j], b[i]]; q = [x for i_, x in enumerate(q) if x != q[i_-1]]
            if len(q) > 2: f.append(q if up else q[::-1])
    if caps and full:
        if prof[0][0] > 1e-6: f.append(ring[0][::-1] if up else ring[0])
        if prof[-1][0] > 1e-6: f.append(ring[-1] if up else ring[-1][::-1])
    return obj(v, f, m, name, smooth, M)
def cyl(r, h, p=(0, 0, 0), m="gold", n=12, name="round", r1=None, smooth=40, rz=0, T=None): return lathe([(r, 0), (r if r1 is None else r1, h)], n, p, m, name, smooth, rz, T)
def spline(P, k):
    """Smooth way through a few points."""
    P = [V(p) for p in P]
    if len(P) == 2: return [P[0] + (P[1]-P[0])*i/k for i in range(k+1)]
    Q = [2*P[0]-P[1]] + P + [2*P[-1]-P[-2]]; o = []; n = len(P)-1
    for i in range(k+1):
        t = i/k*n; j = min(int(t), n-1); u = t-j; a, b, c, d = Q[j:j+4]; o.append(.5*((2*b) + (c-a)*u + (2*a-5*b+4*c-d)*u*u + (3*b-a-3*c+d)*u**3))
    return o
def tube(P, r, m="brass", n=8, name="tube", smooth=50, caps=True, flat=1., up=None):
    """Round body along points; r may change; flat: height of its cut in shares of its width."""
    P = [V(p) for p in P]; k = len(P); r = list(r) if hasattr(r, "__len__") else [r]*k; t = [unit(P[min(i+1, k-1)] - P[max(i-1, 0)]) for i in range(k)]; u = V(up) if up is not None else (V(0, 0, 1) if abs(t[0][2]) < .9 else V(1, 0, 0)); v, f = [], []
    for i in range(k):
        u = unit(u - t[i]*np.dot(u, t[i])); w = np.cross(t[i], u)
        v += [P[i] + (w*C(360*(j+.5)/n) + u*S(360*(j+.5)/n)*flat)*r[i] for j in range(n)]
    for i in range(k-1): f += [(i*n+j, (i+1)*n+j, (i+1)*n+(j+1) % n, i*n+(j+1) % n) for j in range(n)]
    if caps: f += [tuple(range(n)), tuple(range(k*n-1, (k-1)*n-1, -1))]
    p = obj(v, f, m, name, smooth); return p
def ring(c, R, r, m="gold", n=24, k=6, T=None, name="ring", a0=0., a1=360., smooth=60):
    """Round bar bent to a ring, lying in the local xy plane."""
    M = Tm(c) if T is None else T; full = abs(a1-a0-360) < 1e-6; q = n if full else n+1; v = [((R + r*C(360*(j+.5)/k))*C(a0+(a1-a0)*i/n), (R + r*C(360*(j+.5)/k))*S(a0+(a1-a0)*i/n), r*S(360*(j+.5)/k)) for i in range(q) for j in range(k)]; f = [(i*k+j, ((i+1) % q)*k+j, ((i+1) % q)*k+(j+1) % k, i*k+(j+1) % k) for i in range(n) for j in range(k)]
    if not full: f += [tuple(range(k)), tuple(range(n*k+k-1, n*k-1, -1))]
    return obj(v, f, m, name, smooth, M)
def disc(T, R, r1, t, m="brass", teeth=0, depth=.09, n=24, name="wheel", smooth=40):
    """Flat ring (r1 = 0: a plate) in the local xy plane, t thick about it, with teeth on its rim."""
    k = teeth or n; v, f = [], []; z = t/2; step = 360/k
    ang = lambda i, u: (i+u)*step
    for i in range(k):
        for s in (z, -z):
            for r in ((r1, R) if r1 > 0 else (R,)): v.append((r*C(ang(i, 0)), r*S(ang(i, 0)), s))
    c = 2 if r1 > 0 else 1; I = lambda i, top, out: (i % k)*2*c + (0 if top else c) + ((1 if out else 0) if r1 > 0 else 0)
    if not teeth:
        if r1 > 0:
            for i in range(k): f += [(I(i, 1, 0), I(i, 1, 1), I(i+1, 1, 1), I(i+1, 1, 0)), (I(i, 0, 0), I(i+1, 0, 0), I(i+1, 0, 1), I(i, 0, 1)), (I(i, 0, 1), I(i+1, 0, 1), I(i+1, 1, 1), I(i, 1, 1)), (I(i+1, 0, 0), I(i, 0, 0), I(i, 1, 0), I(i+1, 1, 0))]
        else: f = [tuple(I(i, 1, 1) for i in range(k)), tuple(I(i, 0, 1) for i in range(k-1, -1, -1))] + [(I(i, 0, 1), I(i+1, 0, 1), I(i+1, 1, 1), I(i, 1, 1)) for i in range(k)]
        return obj(v, f, m, name, smooth, T)
    for i in range(k):
        o = len(v); A, B = V(R*C(ang(i, 0)), R*S(ang(i, 0))), V(R*C(ang(i, 1)), R*S(ang(i, 1))); q = [A + (B-A)*.22, A + (B-A)*.78]; e = unit((A+B)/2); tp = [A + (B-A)*.31 + e*depth, A + (B-A)*.69 + e*depth]
        for s in (z, -z): v += [(*q[0], s), (*q[1], s), (*tp[0], s), (*tp[1], s)]
        if r1 > 0: f += [(I(i, 1, 0), I(i, 1, 1), o, o+1, I(i+1, 1, 1), I(i+1, 1, 0)), (I(i, 0, 0), I(i+1, 0, 0), I(i+1, 0, 1), o+5, o+4, I(i, 0, 1)), (I(i+1, 0, 0), I(i, 0, 0), I(i, 1, 0), I(i+1, 1, 0))]
        f += [(o, o+2, o+3, o+1), (o+4, o+5, o+7, o+6), (I(i, 0, 1), o+4, o, I(i, 1, 1)), (o+5, I(i+1, 0, 1), I(i+1, 1, 1), o+1), (o+4, o+6, o+2, o), (o+6, o+7, o+3, o+2), (o+7, o+5, o+1, o+3)]
    if r1 <= 0:
        top, bot = [], []
        for i in range(k): o = 2*k + 8*i; top += [I(i, 1, 1), o, o+1]; bot += [I(i, 0, 1), o+4, o+5]
        f += [tuple(top), tuple(bot[::-1])]
    return obj(v, f, m, name, 0, T)
def gear(T, R, teeth=12, t=.09, m="brass", spokes=5, hub=.24, rim=.20, depth=None, hm="gold", name="gear", sm=None):
    """Spoked wheel with teeth, in the local xy plane. sm: what its spokes are of, if not of the same."""
    d = depth or min(.12, 2.6*R/teeth); ro = R-d; ri = ro - max(.05, R*rim); disc(T, ro, max(.02, ri) if spokes else 0, t, m, teeth, d, name=name)
    for i in range(spokes): q = T @ Rz(360*i/spokes + 9); w = max(.028, R*.085); box(ri - R*hub*.6 + .02, 2*w, t*.66, ((ri + R*hub*.6)/2, 0, -t*.33), sm or m, "gear spoke", T=q)
    if hub: lathe([(R*hub, -t*.62), (R*hub, t*.72), (R*hub*.6, t*1.05)], 8, m=hm or m, name="gear hub", smooth=0, T=T)
def loft(P, R, m, n=8, name="limb", smooth=62, up=(0, 0, 1), caps=True):
    """Body through sections: P middles, R (half width, half height)."""
    P = [V(p) for p in P]; k = len(P); t = [unit(P[min(i+1, k-1)] - P[max(i-1, 0)]) for i in range(k)]; v, f = [], []; u0 = V(up)
    for i in range(k): u = u0 - t[i]*np.dot(u0, t[i]); u = unit(u) if np.linalg.norm(u) > .05 else u_; u_ = u; w = np.cross(t[i], u); v += [P[i] + w*C(360*(j+.5)/n)*R[i][0] + u*S(360*(j+.5)/n)*R[i][1] for j in range(n)]
    for i in range(k-1): f += [(i*n+j, (i+1)*n+j, (i+1)*n+(j+1) % n, i*n+(j+1) % n) for j in range(n)]
    if caps: f += [tuple(range(n)), tuple(range(k*n-1, (k-1)*n-1, -1))]
    return obj(v, f, m, name, smooth)
# ── stone ──
class Convex:
    """A stone as the faces of a convex body; planes cut pieces off it."""
    def __init__(s, w, d, h, taper=1.): x, y, a, b = w/2, d/2, w/2*taper, d/2*taper; q = [V(-x, -y, 0), V(x, -y, 0), V(x, y, 0), V(-x, y, 0), V(-a, -b, h), V(a, -b, h), V(a, b, h), V(-a, b, h)]; s.f = [[q[i] for i in f] for f in BOX]
    def cut(s, p, n):
        """Takes away what lies on the side n looks to."""
        n = unit(V(n)); p = V(p); out, cap = [], []
        for f in s.f:
            d = [np.dot(v-p, n) for v in f]; g = []
            for i in range(len(f)):
                a, b, da, db = f[i], f[(i+1) % len(f)], d[i], d[(i+1) % len(f)]
                if da <= 1e-7: g.append(a)
                if (da > 1e-7) != (db > 1e-7): q = a + (b-a)*(da/(da-db)); g.append(q); cap.append(q)
            if len(g) > 2: out.append(g)
        if len(cap) > 2:
            c = np.mean(cap, 0); u = unit(np.cross(n, V(0, 0, 1) if abs(n[2]) < .9 else V(1, 0, 0))); w = np.cross(n, u); cap.sort(key=lambda q: math.atan2(np.dot(q-c, w), np.dot(q-c, u))); g = [q for i, q in enumerate(cap) if np.linalg.norm(q-cap[i-1]) > 1e-5]
            if len(g) > 2: out.append(g)
        s.f = out; return s
    def make(s, m, name, T):
        vs, fs = [], []; ix = {}
        for f in s.f:
            g = []
            for v in f:
                k = tuple(np.round(v, 5)); 
                if k not in ix: ix[k] = len(vs); vs.append(v)
                if not g or g[-1] != ix[k]: g.append(ix[k])
            if g[0] == g[-1]: g = g[:-1]
            if len(g) > 2: fs.append(g)
        return obj(vs, fs, m, name, T=T)
def stone(w, d, h, p, seed=0, rz=0, m="mega", chips=3, taper=.96, worn=.06, name="old stone", rx=0, ry=0, sides=True):
    """A weathered block: worn along its upper edges, a few corners broken off."""
    R = random.Random(seed*7+3); c = Convex(w, d, h, taper); hw, hd = w/2, d/2
    for sx, sy in ((1, 0), (-1, 0), (0, 1), (0, -1)): k = worn*R.uniform(.6, 1.35); c.cut((sx*(hw*taper-k), sy*(hd*taper-k), h), (sx + R.uniform(-.12, .12), sy + R.uniform(-.12, .12), R.uniform(.8, 1.2)))
    if sides:
        for sx in (-1, 1):
            for sy in (-1, 1): k = worn*R.uniform(.5, 1.2); c.cut((sx*(hw-k), sy*(hd-k), h/2), (sx, sy*R.uniform(.8, 1.2), R.uniform(-.05, .05)))
    for i in range(chips): sx, sy = R.choice((-1, 1)), R.choice((-1, 1)); up = R.random() < .72; k = min(w, d, h)*R.uniform(.16, .34); c.cut((sx*(hw-k*.6), sy*(hd-k*.6), h-k*.6 if up else k*.6), (sx*R.uniform(.5, 1.3), sy*R.uniform(.5, 1.3), (1 if up else -1)*R.uniform(.5, 1.3)))
    return c.make(m, name, at(p, rz, rx, ry))
def block(w, d, h, p, rz=0, m="wstone", ch=.045, name="block", T=None, back=False, seed=0):
    """A dressed block whose outer face (local -y) and ends are bevelled: the joints of a wall show by themselves."""
    c = Convex(w, d, h); x, y = w/2, d/2; R = random.Random(seed*13 + round(p[0]*37) + round(p[2]*91)); j = lambda: ch*R.uniform(.75, 1.3)
    for n, q in (((-1, -1, 0), (-x+j(), -y, h/2)), ((1, -1, 0), (x-j(), -y, h/2)), ((0, -1, 1), (0, -y, h-j())), ((0, -1, -1), (0, -y, j()))): c.cut(q, n)
    if back:
        for n, q in (((-1, 1, 0), (-x+j(), y, h/2)), ((1, 1, 0), (x-j(), y, h/2)), ((0, 1, 1), (0, y, h-j()))): c.cut(q, n)
    return c.make(m, name, (Tm(p) @ Rz(rz)) if T is None else T @ Tm(p) @ Rz(rz))
def along(a, b):
    """From a to b, the outside on the right: start, direction, outward, length, turn."""
    a, b = V(*a[:2], 0), V(*b[:2], 0); d = b-a; L = np.linalg.norm(d); d /= L; return a, d, V(d[1], -d[0], 0), L, math.degrees(math.atan2(d[1], d[0]))
def courses(a, b, z0, z1, rows=3, L0=1.05, t=.34, m="wstone", seed=0, out=.0, ch=.045, wild=.028, skip=(), name="wall block"):
    """A wall of heavy blocks in level rows, joints broken from row to row. skip: (from, to, z0, z1) openings along it. Its face lies `out` before the line."""
    o, d, n, L, rz = along(a, b); R = random.Random(seed*31+7); H = (z1-z0)/rows if isinstance(rows, int) else None; zs = [z0 + H*i for i in range(rows+1)] if H else rows
    for r in range(len(zs)-1):
        k = max(1, round(L/L0)); cuts = [0.] + [L*(i + (.5 if r % 2 and k > 1 else 0) + R.uniform(-.10, .10))/k for i in range(0 if r % 2 and k > 1 else 1, k)] + [L]; cuts = sorted(set(round(c, 4) for c in cuts)); cuts = [c for i, c in enumerate(cuts) if i == 0 or c - cuts[i-1] > .16]; cuts[-1] = L
        for x0, x1 in zip(cuts, cuts[1:]):
            seg = [(x0, x1)]
            for s0, s1, q0, q1 in skip:
                if q0 < zs[r+1]-.02 and q1 > zs[r]+.02: seg = [p for a_, b_ in seg for p in ((a_, min(b_, s0)), (max(a_, s1), b_)) if p[1]-p[0] > .10]
            for s0, s1 in seg:
                f = R.uniform(0, wild); c = o + d*(s0+s1)/2 + n*(out + f - t/2); block(s1-s0, t, zs[r+1]-zs[r], (c[0], c[1], zs[r]), rz, m, ch, name, seed=seed*100+r)
def foundation(hx, hy, deep=3.3, rows=5, top=.0, m="fstone", seed=3):
    """Masonry into the ground, for slopes: what shows on the low side."""
    with group("Underground base"):
        z = [-deep + (deep+top)*i/rows for i in range(rows+1)]; q = [(-hx, -hy), (hx, -hy), (hx, hy), (-hx, hy)]
        for i in range(4): courses(q[i], q[(i+1) % 4], -deep, top, z, 1.05, .30, m, seed+i, wild=.0, ch=.05, name="foundation block")
        box(2*hx-.5, 2*hy-.5, .20, (0, 0, top-.24), m, "foundation core")
def pave(x0, y0, x1, y1, nx, ny, z=.03, h=.07, seed=2, m="stone2", gap=.0, wild=.02):
    """Heavy slabs side by side."""
    R = random.Random(seed); w, d = (x1-x0)/nx, (y1-y0)/ny
    for i in range(nx):
        for j in range(ny): c = Convex(w-gap, d-gap, h + R.uniform(-wild, wild)); hh = c.f[1][0][2]; [c.cut((sx*(w/2-.03), sy*(d/2-.03), hh), (sx, sy, 1.1)) for sx, sy in ((1, 0), (-1, 0), (0, 1), (0, -1))]; c.make(m, "paving slab", Tm((x0+w*(i+.5), y0+d*(j+.5), z)))
# ── posts, bands, eaves ──
def post(p, h, r=.125, n=10, band=.80, foot=True, m="red", cap=True):
    """Red lacquered post on a stone foot, a black band between two gold rings, a gold cap."""
    x, y, z = p; zb = z + h*band; b = min(.20, h*.09)
    if foot: lathe([(r*1.55, 0), (r*1.55, .10), (r*1.2, .17)], n, p, "stone2", "post foot", 0)
    cyl(r, h, p, m, n, "lacquer post"); cyl(r*1.09, b, (x, y, zb-b/2), "dkiron", n, "post band"); [cyl(r*1.22, .055, (x, y, q), "gold", n, "post ring") for q in (zb-b/2-.05, zb+b/2)]
    if cap: lathe([(r*1.05, 0), (r*1.38, .05), (r*1.38, .10)], n, (x, y, z+h-.10), "gold", "post cap", 0)
def piston(p, h, r=.11, n=10, split=.58):
    """The same post as a working piston: red cylinder below, bright rod above."""
    x, y, z = p; q = z + h*split; cyl(r*1.45, .09, p, "dkiron", n, "piston foot", smooth=0); cyl(r, h*split, p, "red", n, "piston cylinder"); [cyl(r*1.2, .055, (x, y, a), "gold", n, "post ring") for a in (q-.22, q-.03)]; cyl(r*.56, h*(1-split), (x, y, q), "bright", 8, "piston rod"); cyl(r*1.35, .09, (x, y, z+h-.09), "dkiron", n, "piston head", smooth=0)
def band(a, b, z, h=.21, t=.075, clasps=1, out=0.):
    """The owner's band: gold ends, black clasps. The outside is on the right of a-b."""
    o, d, n, L, rz = along(a, b); q = lambda x: o + d*x + n*(out + t/2) + V(0, 0, z+h/2); bar(q(0), q(L), t, h, "player", "player band"); [bar(q(x), q(x+s*.10), t*1.45, h*1.2, "gold", "band end") for x, s in ((0, 1), (L, -1))]
    for i in range(clasps): x = L*(i+1)/(clasps+1); bar(q(x-.09), q(x+.09), t*1.5, h*1.2, "dkiron", "band clasp")
def rack(a, b, drop=(0, 0, -1), h=.095, tooth=.085, pitch=.30, t=.08, m="gold", name="toothed eave"):
    """Gold edge with square teeth hanging from it: an eave that reads as a machine's rack. The outside is on the right of a-b."""
    a, b, dn = V(a), V(b), unit(V(drop)); d = b-a; L = np.linalg.norm(d); d /= L; n = max(1, round(L/pitch)); q = L/n; out = unit(np.cross(d, -dn)); v, f = [], []
    for s in (1, -1):
        for i in range(n+1): v += [a + d*q*i + out*s*t/2, a + d*q*i + dn*h + out*s*t/2]
    I = lambda s, i, low: (0 if s > 0 else 2*(n+1)) + 2*i + low
    for i in range(n):
        k = len(v)
        for s in (1, -1): v += [a + d*q*(i+x) + dn*z + out*s*t/2 for x, z in ((.24, h), (.76, h), (.68, h+tooth), (.32, h+tooth))]
        f += [(I(1, i, 0), I(1, i, 1), k, k+1, I(1, i+1, 1), I(1, i+1, 0)), (k, k+3, k+2, k+1), (I(-1, i+1, 0), I(-1, i+1, 1), k+5, k+4, I(-1, i, 1), I(-1, i, 0)), (k+4, k+5, k+6, k+7), (I(-1, i, 0), I(1, i, 0), I(1, i+1, 0), I(-1, i+1, 0)), (I(1, i, 1), I(-1, i, 1), k+4, k), (k+1, k+5, I(-1, i+1, 1), I(1, i+1, 1)), (k, k+4, k+7, k+3), (k+3, k+7, k+6, k+2), (k+2, k+6, k+5, k+1)]
    f += [(I(1, 0, 0), I(-1, 0, 0), I(-1, 0, 1), I(1, 0, 1)), (I(-1, n, 0), I(1, n, 0), I(1, n, 1), I(-1, n, 1))]; return obj(v, f, m, name)
def ribs(E0, E1, T0, T1, step=.55, r=.042, m="tilep"):
    """Cover tiles running up a flat roof side: E0-E1 is the eave, T0-T1 its top edge."""
    E0, E1, T0, T1 = V(E0), V(E1), V(T0), V(T1); d = E1-E0; L = np.linalg.norm(d); d /= L; n = max(1, round(L/step)); t0, t1 = np.dot(T0-E0, d), np.dot(T1-E0, d); up = (T0+T1)/2 - (E0+E1)/2; up -= d*np.dot(up, d); nr = unit(np.cross(d, up)); nr = nr if nr[2] > 0 else -nr
    for i in range(1, n):
        x = L*i/n; k = 1 if t0 <= x <= t1 else (x/t0 if x < t0 else (L-x)/(L-t1)); a = E0 + d*x; b = a + up*k*.985
        if k > .16: bar(a + nr*r*.5, b + nr*r*.5, r*2, r*2, m, "tile rib", nr)
def hip_roof(c, a, b, ra, rb, z0, z1, step=.55, trim=True, sides=(0, 1, 2, 3), hip=.072, shoes=True, soffit=True, ridge=True, own=(), m="tile", name="tile roof", pitch=.30):
    """Straight hipped roof: black tile, toothed gold eave, gold shoes on the hips. a, b: half its eaves; ra, rb: half its ridge. own: sides in the owner's colour."""
    q = lambda x, y, z: V(c[0]+x, c[1]+y, z); E = [q(-a, -b, z0), q(a, -b, z0), q(a, b, z0), q(-a, b, z0)]; R = [q(-ra, -rb, z1), q(ra, -rb, z1), q(ra, rb, z1), q(-ra, rb, z1)]
    if soffit: box(2*a-.10, 2*b-.10, .06, (c[0], c[1], z0-.075), "black", "roof plate")
    for i in sides:
        j = (i+1) % 4; P = [E[i], E[j], R[j], R[i]]; P = P[:3] if np.linalg.norm(R[j]-R[i]) < 1e-3 else P; slab(P, "player" if i in own else m, name, .06); ribs(E[i], E[j], R[i], R[j], step)
        if trim: o = unit(E[j]-E[i]); n = V(o[1], -o[0], 0); rack(E[i] + n*.03 + V(0, 0, .03), E[j] + n*.03 + V(0, 0, .03), pitch=pitch)
    for i in range(4):
        if i not in sides and (i-1) % 4 not in sides: continue
        u = unit(R[i]-E[i]); up = V(0, 0, .035); bar(E[i] + up, R[i] + up, hip*2, hip*2, "tilep", "hip")
        if shoes: bar(E[i] - u*.05 + up, E[i] + u*.17 + up, hip*2.7, hip*2.7, "gold", "hip shoe")
    if ridge and max(ra, rb) > .05: x = V(ra, 0, 0) if ra >= rb else V(0, rb, 0); m0 = q(0, 0, z1+.05); u = unit(x); bar(m0-x-u*.04, m0+x+u*.04, .19, .20, "tilep", "roof ridge"); [bar(m0 + s*(x - u*.05), m0 + s*(x + u*.20), .27, .29, "gold", "ridge cap") for s in (-1, 1)]
    return E, R
def cone_roof(c, r0, z0, r1, z1, n=12, a0=0., rim=True, own=(), rib=.038, m="tile", name="tile roof", pitch=.30, under=True):
    """Ring roof of n flat tiled sides with a toothed gold rim."""
    P = lambda i, r, z: pc(c, a0 + i*360/n, r, z)
    for i in range(n): slab([P(i, r0, z0), P(i+1, r0, z0), P(i+1, r1, z1), P(i, r1, z1)] if r1 > .03 else [P(i, r0, z0), P(i+1, r0, z0), V(c[0], c[1], z1)], "player" if i in own else m, name, .055)
    for i in range(n): bar(P(i, r0, z0) + V(0, 0, .02), P(i, r1, z1) + V(0, 0, .02), rib*2.5, rib*2.8, "tilep", "hip rib")
    if under: disc(at((c[0], c[1], z0-.05), rz=a0), r0-.03, max(0, r0-.42) if r0 > .6 else 0, .05, "black", n=n, name="roof plate", smooth=0)
    if rim: k = max(n, round(2*math.pi*r0/pitch)); disc(at((c[0], c[1], z0-.005), rz=a0), r0+.02, r0-.10, .10, "gold", k, .085, name="toothed rim")
def brackets(a, b, z, n, d=.30, h=.14, out=0.):
    """Red beam heads with gold ends under an eave."""
    o, u, k, L, rz = along(a, b)
    for i in range(n): p = o + u*L*(i+.5)/n + k*(out + d/2); box(.15, d, h, (p[0], p[1], z), "redd", "bracket", rz); p = o + u*L*(i+.5)/n + k*(out + d + .025); box(.18, .055, h*1.22, (p[0], p[1], z-h*.11), "gold", "bracket end", rz)
def lattice(p, rz, w, h, glow="warm", bars=2, fr=.075, deep=.10, m="redd"):
    """Barred window in a red frame before a lit or dark room. p: middle of its sill on the wall's face; local -y looks out."""
    T = at(p, rz); obj([(-w/2, -.008, 0), (w/2, -.008, 0), (w/2, -.008, h), (-w/2, -.008, h)], [(0, 1, 2, 3)], glow if glow != "dark" else "dark", "lit window" if glow != "dark" else "dark window", T=T)
    for s in (-1, 1): box(fr, deep, h+2*fr, (s*(w/2+fr/2), -deep/2, -fr), m, "window frame", T=T); box(w, deep, fr, (0, -deep/2, -fr if s < 0 else h), m, "window frame", T=T)
    for i in range(bars): box(.062, deep*.6, h, (-w/2 + w*(i+1)/(bars+1), -deep*.42, 0), m, "window bar", T=T)
def banner(o, side, w=.62, h=1.7, m="pcloth", wave=.055, tail=.16, bar_=True, lean=(0, 0, -1), name="banner", nu=4, nv=6):
    """Hanging cloth with the clan's mark: o = middle of its upper edge, side = the way its width runs, swallow tail."""
    s, dn = unit(V(side)), unit(V(lean)); n = np.cross(dn, s); o = V(o); v, f, uv = [], [], []; g = lambda i, j: (i/nu, j/nv)
    def P(a, b, k): return o + s*(a-.5)*w + dn*(b*h + (tail*(abs(2*a-1)) - tail if b > .999 else 0)) + n*(wave*math.sin(5.2*a + 3.1*b)*b + k*.013)
    m1 = (nu+1)*(nv+1)
    for k in (1, -1): v += [P(*g(i, j), k) for j in range(nv+1) for i in range(nu+1)]
    I = lambda i, j: j*(nu+1)+i
    for j in range(nv):
        for i in range(nu): q = [(i, j), (i, j+1), (i+1, j+1), (i+1, j)]; f.append([I(*x) for x in q]); uv.append([g(*x) for x in q]); f.append([m1+I(*x) for x in q[::-1]]); uv.append([g(*x) for x in q[::-1]])
    rim = [(i, 0) for i in range(nu)] + [(nu, j) for j in range(nv)] + [(i, nv) for i in range(nu, 0, -1)] + [(0, j) for j in range(nv, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]): f.append([I(*a), I(*b), m1+I(*b), m1+I(*a)]); uv.append([g(*a), g(*b), g(*b), g(*a)])
    p = obj(v, f, m, name, 50, uv=uv)
    if bar_: bar(o - s*(w/2+.09) + V(0, 0, .03), o + s*(w/2+.09) + V(0, 0, .03), .065, None, "dkiron", "banner bar")
    return p
def flagpole(p, h, rz=-45, w=.64, l=1.5, m="pflag"):
    """Tall pole with a long banner fixed along it."""
    x, y, z = p; cyl(.050, h, p, "dkiron", 7, "flag pole", .036); s = V(C(rz), S(rz), 0); top = V(x, y, z+h-.17); bar(top - s*.07, top + s*(w+.08), .06, None, "dkiron", "banner bar"); lathe([(.05, 0), (.075, .05), (.03, .12), (0, .28)], 7, (x, y, z+h-.03), "gold", "pole tip", 0); banner(top + s*(w/2+.04) - V(0, 0, .02), s, w, l, m, bar_=False)
def lantern(p, h=.40, r=.12, k=1.):
    """Hanging lamp: p = where it hangs."""
    x, y, z = p; cyl(.03, .12, (x, y, z-.10), "dkiron", 5, "lantern hook"); lathe([(r*1.45, 0), (r*1.25, .05), (r*.4, .12)], 8, (x, y, z-.22), "dkiron", "lantern cap", 0); cyl(r, h*.55, (x, y, z-.22-h*.55), "warm", 8, "lantern"); cyl(r*1.2, .045, (x, y, z-.24-h*.55), "gold", 8, "lantern foot", smooth=0)
    if k: lamp((x, y, z-.22-h*.3), "warm", k)
# ── clockwork ──
def pipe(P, r=.07, m="brass", seg=12, every=1.2, fl="dkiron", n=8, name="pipe"):
    """Pipe through a few points with bolted flanges."""
    q = spline(P, seg if len(P) > 2 else 1); tube(q, r, m, n, name); L = [0.]
    for a, b in zip(q, q[1:]): L.append(L[-1] + np.linalg.norm(b-a))
    k = max(1, round(L[-1]/every))
    for i in range(k+1):
        t = L[-1]*min(max(i/k, .035/L[-1]), 1-.035/L[-1]); j = min(sum(x < t for x in L[1:]), len(q)-2); u = (t-L[j])/max(1e-9, L[j+1]-L[j]); c = q[j] + (q[j+1]-q[j])*u; d = unit(q[j+1]-q[j]); tube([c-d*.035, c+d*.035], r*1.5, fl, n, "flange", 0)
def valve(p, d, r=.15, m="red"):
    """Hand wheel on a stem; d: the way it looks."""
    T = frame(p, (d[1], -d[0], .001) if abs(d[2]) < .9 else (1, 0, 0), d); ring(None, r, .036, m, 10, 5, T, "valve wheel"); [bar(ap(T, (r*C(a), r*S(a), 0)), ap(T, (-r*C(a), -r*S(a), 0)), .05, None, m, "valve spoke", d) for a in (0, 90)]; tube([ap(T, (0, 0, -.14)), ap(T, (0, 0, .03))], .035, "dkiron", 6, "valve stem", 0)
def crystal(p, h, r, m="aetherc", n=6, name="core crystal", T=None): return lathe([(0, 0), (r*.62, h*.16), (r, h*.40), (r*.94, h*.62), (r*.52, h*.86), (0, h)], n, p, m, name, 0, T=T)
def finial(p, s=1., tip=True):
    x, y, z = p; lathe([(.17*s, 0), (.17*s, .06*s), (.09*s, .12*s), (.13*s, .20*s), (.06*s, .30*s)] + ([(0, .62*s)] if tip else [(.03*s, .34*s)]), 8, p, "gold", "finial", 0)
def aerial(p, h=.62, n=2, k=1.):
    """Copper-coiled mast with a drop of aether light on it."""
    x, y, z = p; cyl(.036, h, p, "dkiron", 6, "aerial"); [ring((x, y, z+h*.28+.15*i), .15-.025*i, .036, "copper", 12, 5, name="aerial coil") for i in range(n)]; lathe([(0, 0), (.085, .07), (.10, .16), (.055, .27), (0, .32)], 8, (x, y, z+h-.03), "aether", "aerial lamp", 0)
def coil(c, r, z0, z1, n=6, k=.075, m="copper", seg=20):
    """Heavy copper windings, one over the other."""
    [ring((c[0], c[1], z0 + (z1-z0)*(i+.5)/n), r, k, m, seg, 6, name="engine coil") for i in range(n)]
def shield(T, r=.42, name="shield", own=True, boss=True, n=14):
    """Round shield: the owner's colour in a gold rim, a gold boss. Faces local +z."""
    lathe([(r*.90, 0), (r*.90, .05), (r*.45, .085), (0, .095)], n, m="player" if own else "steel", T=T, name=name, smooth=35); ring(None, r*.93, .045, "gold", n, 5, T @ Tm((0, 0, .035)), "shield rim")
    if boss: lathe([(r*.27, .075), (r*.22, .15), (0, .18)], 8, m="gold", T=T, name="shield boss", smooth=0)

# ── finished stone and ironwork ──
def pier(p, h, w=.50, m="ashlar", cap="gold", rows=2, rz=0):
    """Square pillar of dressed blocks with a moulded head."""
    x, y, z = p
    for i in range(rows): block(w + (.08 if i == 0 else 0), w + (.08 if i == 0 else 0), h/rows, (x, y, z + h*i/rows), rz, m, .04, "pier block", back=True, seed=i)
    box(w+.05, w+.05, .07, (x, y, z+h), cap, "pier line", rz); block(w+.16, w+.16, .12, (x, y, z+h+.07), rz, "wstone", .035, "pier slab", back=True)
def girder(a, b, h=.34, t=.20, m="dkiron", n=6, web="red", chord=.085):
    """Riveted lattice beam from a to b (level): two chords, crossed bars between them."""
    a, b = V(a), V(b); u = b-a; up = V(0, 0, h)
    for q in (V(0, 0, 0), up): bar(a+q, b+q, t, chord, m, "girder chord")
    for i in range(n+1): bar(a + u*i/n, a + u*i/n + up, chord, t*.8, m, "girder post", (0, 1, 0) if abs(u[0]) > abs(u[1]) else (1, 0, 0))
    for i in range(n): p, q = a + u*i/n, a + u*(i+1)/n; bar(p, q+up, .055, None, web, "girder web"); bar(q, p+up, .055, None, web, "girder web")
def run(P, r=.08, m="brass", R=.24, k=4, fl="dkiron", n=8, name="pipe", ends=True):
    """Straight pipes joined by elbows, a bolted flange at every joint."""
    P = [V(p) for p in P]; q, J = [P[0]], [(P[0], unit(P[1]-P[0]))] if ends else []
    for a, c, b in zip(P, P[1:], P[2:]):
        e = min(R, .45*np.linalg.norm(a-c), .45*np.linalg.norm(b-c)); p0, p1 = c + unit(a-c)*e, c + unit(b-c)*e; q += [p0*(1-t)**2 + c*2*t*(1-t) + p1*t*t for t in np.linspace(0, 1, k+1)]; J += [(p0, unit(c-a)), (p1, unit(b-c))]
    q.append(P[-1]); J += [(P[-1], unit(P[-1]-P[-2]))] if ends else []; tube(q, r, m, n, name)
    for c, d in J: tube([c - d*.035, c + d*.035], r*1.45, fl, n, "flange", 0)
def stack(p, h, r=.12, m="brass", cap="copper", hoops=2):
    """Vent pipe with a flared hood."""
    x, y, z = p; cyl(r, h, p, m, 10, "vent pipe"); [cyl(r*1.28, .07, (x, y, z + h*(i+.6)/(hoops+.6)), "gold", 10, "vent hoop", smooth=0) for i in range(hoops)]; lathe([(r*1.05, 0), (r*1.7, .10), (r*1.7, .17), (r*.5, .32)], 10, (x, y, z+h), cap, "vent hood", 0)
def slope(p, ax, up):
    """Frame on a roof: p a place on it, ax along its eave, up the slope's way up."""
    x, y = unit(V(ax)), unit(V(up)); z = unit(np.cross(x, y)); M = np.eye(4); M[:3, 0], M[:3, 1], M[:3, 2], M[:3, 3] = x, unit(np.cross(z, x)), z, p; return M
