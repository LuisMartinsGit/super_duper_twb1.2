"""Puts the chunks of a broken fortress where the fall has left them, and turns that into something the picture maker, the page and Blender can use."""
import os, json, math, random
os.environ.setdefault("GEO5", "<work>/data/geo5t/")
import numpy as np, trim
W6D = "<work>/data/wreck/"
def qrot(q, v):
    """Turn v (n, 3) by quaternions q (n, 4), w first."""
    w, u = q[:, :1], q[:, 1:]; t = 2*np.cross(u, v); return v + w*t + np.cross(u, t)
class Wreck:
    def __init__(s, f):
        z = np.load(W6D + f + ".npz"); s.f = f; s.T, s.N, s.U, s.P, s.K = (z[k] for k in "TNUPK"); s.m = json.load(open(W6D + f + ".json")); s.ch = s.m["chunks"]; s.pieces = [tuple(p) for p in s.m["pieces"]]; s.c = np.array([[(a+b)/2 for a, b in zip(x["lo"], x["hi"])] for x in s.ch]); s.L = int(f[-1])
    def place(s, loc=None, quat=None, scale=None, hide=()):
        """Triangles and normals with every chunk at loc (its middle), turned by quat. Chunks in hide are left out."""
        n = len(s.ch); loc = s.c if loc is None else loc; quat = np.tile([1., 0, 0, 0], (n, 1)) if quat is None else quat; T, N = s.T.astype(float).copy(), s.N.astype(float).copy(); m = s.K >= 0; k = np.repeat(s.K[m], 3); v = T[m].reshape(-1, 3) - s.c[k]
        if scale is not None: v = v*np.asarray(scale)[k].reshape(len(v), -1)
        T[m] = (qrot(quat[k], v) + loc[k]).reshape(-1, 3, 3); N[m] = qrot(quat[k], N[m].reshape(-1, 3)).reshape(-1, 3, 3); keep = np.ones(len(T), bool)
        if len(hide): keep &= ~np.isin(s.K, list(hide))
        return T, N, keep
    def data(s, loc=None, quat=None, scale=None, hide=(), cut=True, fx=(), smoke=(), lamps=None, soot=None, extra=None):
        T, N, keep = s.place(loc, quat, scale, hide); P, U, K = s.P[keep], s.U[keep], s.K[keep]; T, N = T[keep], N[keep]; pcs = list(s.pieces)
        if extra is not None: eT, eN, eU, eP, ep = extra; T, N, U, P, K = np.concatenate([T, eT]), np.concatenate([N, eN]), np.concatenate([U, eU]), np.concatenate([P, eP + len(pcs)]), np.concatenate([K, np.full(len(eT), -1)]); pcs += ep
        if cut: v = trim.visible(T, np.zeros(len(T), int)); T, N, U, P, K = T[v], N[v], U[v], P[v], K[v]
        so = soot(T, N) if soot is not None else None; use = np.unique(P); pcs = [pcs[i] for i in use]; P = np.searchsorted(use, P)
        return dict(L=s.L, T=T, N=N, U=U, P=P, K=K, pieces=pcs, moves=[-1]*len(pcs), movers=[], lamps=s.m["lamps"] if lamps is None else lamps, fx=list(fx), smoke=list(smoke), soot=so)
