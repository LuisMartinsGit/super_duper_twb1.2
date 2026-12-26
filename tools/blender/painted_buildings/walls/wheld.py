"""Nothing hangs in the air: a chunk goes no later than the last thing that carries it."""
import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
STEP, TOUCH = .10, .075
def points(T):
    """Points all over the triangles, at most STEP apart."""
    o = []; e = np.linalg.norm(np.stack([T[:, 1]-T[:, 0], T[:, 2]-T[:, 1], T[:, 0]-T[:, 2]], 1), axis=2).max(1); n = np.maximum(1, np.ceil(e/STEP).astype(int))
    for m in np.unique(n): i, j = np.meshgrid(np.arange(m+1), np.arange(m+1), indexing="ij"); k = i + j <= m; a, b = i[k]/m, j[k]/m; t = T[n == m]; o.append((t[:, None, 0]*(1-a-b)[None, :, None] + t[:, None, 1]*a[None, :, None] + t[:, None, 2]*b[None, :, None]).reshape(-1, 3))
    return np.concatenate(o)
def touching(w):
    """Which chunks touch which, and which stand on the ground (or on what never falls)."""
    n = len(w.ch); gone = np.array([x["kind"] == "gone" for x in w.ch]); P, K = [], []
    for k in range(n):
        t = w.T[w.K == k]
        if gone[k] or not len(t): continue
        p = np.unique(np.round(points(t.astype(float)), 3), axis=0); P.append(p); K.append(np.full(len(p), k))
    P, K = np.concatenate(P), np.concatenate(K); pr = cKDTree(P).query_pairs(TOUCH, output_type="ndarray"); a, b = K[pr[:, 0]], K[pr[:, 1]]; m = a != b; A = np.zeros((n, n), bool); A[a[m], b[m]] = A[b[m], a[m]] = True; g = np.zeros(n, bool); g[np.unique(K[P[:, 2] < .10])] = True; s = w.T[w.K < 0]
    if len(s): d, _ = cKDTree(points(s.astype(float))).query(P, distance_upper_bound=TOUCH); g[np.unique(K[np.isfinite(d)])] = True
    return A, g
def hanging(T, K, ground=None, touch=.12, least=.35):
    """Which chunks are in the air, all by themselves or together: their hulls lie on something that is not to be seen. T, K: the triangles that are there, and whose they are. ground: what else counts as such."""
    P = np.round(points(T), 2); e = np.linalg.norm(np.stack([T[:, 1]-T[:, 0], T[:, 2]-T[:, 1], T[:, 0]-T[:, 2]], 1), axis=2).max(1); n = np.maximum(1, np.ceil(e/STEP).astype(int)); own = np.concatenate([np.repeat(K[n == m], (m+1)*(m+2)//2) for m in np.unique(n)])
    P, i = np.unique(P, axis=0, return_index=True); own = own[i]; q = cKDTree(P).query_pairs(touch, output_type="ndarray"); N, lab = connected_components(coo_matrix((np.ones(len(q)), (q[:, 0], q[:, 1])), (len(P), len(P))), directed=False); low = P[:, 2] < .16
    if ground is not None and len(ground): low |= np.isfinite(cKDTree(points(ground)).query(P, distance_upper_bound=.2)[0])
    stands = np.zeros(N, bool); stands[lab[low]] = True; o = set()
    for c in np.where(~stands)[0]:
        p = P[lab == c]
        if (p.max(0)-p.min(0)).max() >= least: o |= set(own[lab == c].tolist())
    return sorted(o)
def carried(w, st, must):
    """These chunks stand to the end, and so does what carries them: the fewest others that lead from each down to the ground."""
    A, g = touching(w); st = st.copy(); gone = np.array([x["kind"] == "gone" for x in w.ch]); st[must & ~gone] = 3; more = []
    for k in np.where(must & ~gone)[0]:
        far = np.full(len(st), np.inf); far[k] = 0; last = np.full(len(st), -1); open_ = {k}
        while open_:
            i = min(open_, key=lambda j: far[j]); open_.discard(i)
            if g[i]: break
            for j in np.where(A[i] & ~gone)[0]:
                d = far[i] + (.001 if st[j] == 3 else 1 + max(0, w.c[j][2] - w.c[i][2]))
                if d < far[j] - 1e-9: far[j] = d; last[j] = i; open_.add(j)
        else: print("   nothing carries", w.ch[k]["name"]); continue
        while i >= 0:
            if st[i] < 3: st[i] = 3; more.append(w.ch[i]["name"])
            i = last[i]
    return st, more
def held(w, st):
    """st: 1 = goes with the first damage, 2 = with the second, 3 = stands to the end."""
    A, g = touching(w); st = st.copy(); told = []
    for q in (1, 2):
        up = st > q; ok = up & g
        while True:
            m = up & ~ok & A[:, ok].any(1)
            if not m.any(): break
            ok |= m
        lost = up & ~ok; told += [(q, w.ch[k]["name"]) for k in np.where(lost)[0] if w.ch[k]["kind"] != "gone"]; st[lost] = q
    return st, told
if __name__ == "__main__":
    import sys; sys.path.insert(0, "<work>/walls")
    from wenv import *
    from state6 import Wreck
    w = Wreck(Q.FID); st, top = sim6.plan0(w); s2, told = held(w, st); print(Q.B, "of", len(st), "chunks:", len(told), "would have hung in the air", told[:12])
