# atlas.py : lays the faces of the four versions of a node out on one square picture.
# Stones and turned things are cut into charts that face one way (within a cone); a leaf is unrolled on its own strip.
import math, numpy as np
from numba import njit
from geo import *


def trim(m):
    """Drops what nobody can ever see: undersides in the ground, and what lies deeper than a slope can uncover."""
    V, F, *_ = m.arrays(); keep = []
    for i, f in enumerate(F):
        p = V[f]; z = p[:, 2]; n = np.zeros(3)
        for k in range(1, len(f)-1): n += np.cross(p[k]-p[0], p[k+1]-p[0])
        l = np.linalg.norm(n); keep.append(l > 1e-9 and not (z.max() < -.56 or (z.max() < -.03 and n[2] < -.55*l)))
    for a in ('F', 'mat', 'comp', 'smooth', 'st'): setattr(m, a, [x for x, k in zip(getattr(m, a), keep) if k])
    return m


def _rect(p):
    """The turn that puts a cloud of points in its smallest box."""
    try:
        from scipy.spatial import ConvexHull; h = p[ConvexHull(p).vertices]
    except Exception: h = p
    e = np.roll(h, -1, 0)-h; a = np.unique(np.round(np.arctan2(e[:, 1], e[:, 0]) % (math.pi/2), 3)); best = None
    for t in a:
        c, s = math.cos(t), math.sin(t); q = h @ np.array([[c, -s], [s, c]]); w = np.ptp(q, 0); k = w[0]*w[1]
        if best is None or k < best[0]: best = (k, c, s)
    c, s = best[1:]; return np.array([[c, -s], [s, c]])


def charts(m, cone=58.):
    """[(faces, corner coordinates of each in metres, density)]"""
    V, F, mat, comp, smooth, st = m.arrays(); by = {}
    for i, c in enumerate(comp): by.setdefault(int(c), []).append(i)
    out = []; lim = math.cos(math.radians(cone)); key = {}; wid = np.empty(len(V), int)
    for i, v in enumerate(np.round(V*5000).astype(np.int64)): wid[i] = key.setdefault(tuple(v), i)
    for c, fs in by.items():
        C = m.comps[c]; k0 = C.get('dens', 1.)
        if C['thin']:
            l, w = C['strip']; w = max(w, .012); uv = [np.array(st[i])*[w, l] for i in fs]; lo = np.min([u.min(0) for u in uv], 0); deep = max(V[j][2] for i in fs for j in F[i]) < 0
            out.append((fs, [u-lo for u in uv], k0*(.3 if deep else 1), True)); continue
        N, A = {}, {}
        for i in fs:
            p = V[F[i]]; n = np.zeros(3)
            for k in range(1, len(p)-1): n += np.cross(p[k]-p[0], p[k+1]-p[0])
            l = np.linalg.norm(n); N[i] = n/max(l, 1e-12); A[i] = l/2
        edge = {}
        for i in fs:
            f = F[i]
            for k in range(len(f)): a, b = wid[f[k]], wid[f[(k+1) % len(f)]]; edge.setdefault((min(a, b), max(a, b)), []).append(i)
        nb = {i: set() for i in fs}
        for l in edge.values():
            for a in l:
                for b in l:
                    if a != b: nb[a].add(b)
        left = set(fs)
        while left:
            # the way most of what is left looks
            s = max(left, key=lambda i: A[i]); d = N[s]
            for _ in range(2):
                got = {s}; todo = [s]
                while todo:
                    i = todo.pop()
                    for j in nb[i]:
                        if j in left and j not in got and N[j] @ d > lim: got.add(j); todo.append(j)
                e = sum(N[i]*A[i] for i in got); e = e/max(np.linalg.norm(e), 1e-9)
                if N[s] @ e > lim: d = e
            got = [i for i in got if N[i] @ d > .30]
            if not got: got = [s]; d = N[s]
            x = unit(np.cross([0, 0, 1.] if abs(d[2]) < .9 else [1., 0, 0], d)); y = np.cross(d, x); q = [np.stack([V[F[i]] @ x, V[F[i]] @ y], 1) for i in got]; R = _rect(np.concatenate(q)); q = [u @ R for u in q]; lo = np.min([u.min(0) for u in q], 0); top = max(V[F[i]][:, 2].max() for i in got)
            out.append((got, [u-lo for u in q], k0*(.35 if top < -.02 else 1), False)); left -= set(got)
    return out


@njit(cache=True)
def _pack(w, h, W, H, X, Y):
    """Tallest first, each as low and as far left as it will go."""
    top = np.zeros(W, np.int32); dq = np.empty(W, np.int32); n = len(w)
    for r in range(n):
        a = w[r]
        if a > W: return False
        best = 1 << 30; bx = -1; i0 = 0; i1 = 0
        for x in range(W):                                # the highest thing under a window a wide
            while i1 > i0 and top[dq[i1-1]] <= top[x]: i1 -= 1
            dq[i1] = x; i1 += 1
            while dq[i0] <= x-a: i0 += 1
            if x >= a-1 and top[dq[i0]] < best: best = top[dq[i0]]; bx = x-a+1
        if best+h[r] > H: return False
        X[r] = bx; Y[r] = best
        for x in range(bx, bx+a): top[x] = best+h[r]
    return True


def layout(models, size=2048, pad=2, report=False):
    """For every model the uv of every face corner (v up), on one square shared by all."""
    C = [(mi, c) for mi, m in enumerate(models) for c in charts(m)]; box = np.array([np.max([u.max(0) for u in c[1]], 0)*c[2] for _, c in C]); turn = box[:, 0] > box[:, 1]; w = np.where(turn, box[:, 1], box[:, 0]); h = np.where(turn, box[:, 0], box[:, 1]); order = np.argsort(-h, kind='stable'); X = np.zeros(len(C), np.int32); Y = np.zeros(len(C), np.int32)
    size_at = lambda s: (np.ceil(w*s).astype(np.int32)+2*pad+1, np.ceil(h*s).astype(np.int32)+2*pad+1)
    lo, hi = 10., 2000.
    for _ in range(15):
        s = math.sqrt(lo*hi); a, b = size_at(s); x, y = X.copy(), Y.copy()
        if _pack(a[order], b[order], size, size, x, y): lo = s; ok = (s, x.copy(), y.copy())
        else: hi = s
    s, x, y = ok; X[order] = x; Y[order] = y; out = [[None]*len(m.F) for m in models]; used = 0.
    for k, (mi, c) in enumerate(C):
        for i, u in zip(c[0], c[1]):
            q = u*c[2]*s
            if turn[k]: q = np.stack([box[k, 1]*s-q[:, 1], q[:, 0]], 1)
            q = q+[X[k]+pad+.5, Y[k]+pad+.5]; out[mi][i] = q/size; used += abs(np.dot(q[:, 0], np.roll(q[:, 1], -1))-np.dot(q[:, 1], np.roll(q[:, 0], -1)))/2
    if report: print('%5d charts  %5.0f texels a metre  %2.0f%% covered' % (len(C), s, 100*used/size**2))
    return out, s
