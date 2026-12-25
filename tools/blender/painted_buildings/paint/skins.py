"""One paint for a building in every condition: a cut-up copy (being built, breaking) takes numbers, colours and worn edges from the standing building it was cut from."""
import ctypes, json, numpy as np
SK = ctypes.CDLL("<work>/paint/libskin.so"); PF, PI, PB = (ctypes.POINTER(t) for t in (ctypes.c_float, ctypes.c_int, ctypes.c_byte)); f32 = lambda a: np.ascontiguousarray(a, np.float32); i32 = lambda a: np.ascontiguousarray(a, np.int32); pf = lambda a: a.ctypes.data_as(PF); pi = lambda a: a.ctypes.data_as(PI); pb = lambda a: a.ctypes.data_as(PB)
def classes(T, P, thr): T, P = f32(T), i32(P); n = len(T); G, c = np.empty(n, np.int32), np.empty(3*n, np.int8); SK.classes(n, pf(T), pi(P), pf(f32(thr)), pi(G), pb(c)); return G, c
def near4(T, G, c): T = f32(T); n = len(T); ED, EU, EO = (np.empty((n, k), np.float32) for k in (12, 4, 12)); SK.near4(n, pf(T), pi(i32(G)), int(G.max())+1, pb(np.ascontiguousarray(c, np.int8)), pf(ED), pf(EU), pf(EO)); return ED, EU, EO
key = lambda p: (p[0], p[1], p[2])
def match(pcs, src):
    """Index of the standing building's piece for every piece, or -1: same stuff, same name, same place."""
    exact = {}; near = {}
    for i, p in enumerate(src): exact.setdefault((*key(p), *p[3]), i); near.setdefault(key(p), []).append(i)
    o = np.full(len(pcs), -1)
    for i, p in enumerate(pcs):
        j = exact.get((*key(p), *p[3]))
        if j is None:
            c = near.get(key(p))
            if c:
                B = np.array([src[q][3] for q in c]); b = np.array(p[3]); D = np.abs(B-b); d = D.max(1); k = int(d.argmin()); j = c[k] if d[k] < .02 else None
                if j is None: ins = (B[:, :3] > b[:3]-.006).all(1) & (B[:, 3:] < b[3:]+.006).all(1); same = (D < .006).sum(1)*ins; k = int(same.argmax()); j = c[k] if same[k] >= 2 else None      # its box may count corners that no face uses
        if j is not None: o[i] = j
    return o
def carried(T, P, pcs, sm, src):
    """Faces and edge classes of a cut-up model. src: the standing building (T, P, pc)."""
    to = match(pcs, src.pc); Ts, Ps = f32(src.T), i32(src.P); o = np.argsort(Ps, kind="stable"); Ts, Ps = f32(Ts[o]), i32(Ps[o]); np_ = len(src.pc); first = i32(np.searchsorted(Ps, np.arange(np_+1))); thr = np.array([62. if p[4] else 30. for p in src.pc], np.float32); Gs, cs = classes(Ts, Ps, thr); T = f32(T); n = len(T); Gt, ct = np.empty(n, np.int32), np.empty(3*n, np.int8); lost = SK.carry(n, pf(T), pi(i32(to[P])), len(Ts), pf(Ts), pi(first), pi(Gs), pb(cs), pi(Gt), pb(ct)); own = Gt < 0
    if own.any(): G2, c2 = classes(T[own], np.asarray(P)[own], np.array([62. if s else 30. for s in sm], np.float32)); Gt[own] = G2 + len(Ts); ct.reshape(-1, 3)[own] = c2.reshape(-1, 3)
    return to, Gt, ct, lost
