"""hangs.py ids [folder]: which fallen pieces touch nothing once a stretch has played out: (stretch, piece, place, metres to the nearest thing, its size).
The folder holds the _fall.bytes files; without one it is the project's own. The approved Barracks and Fortress leave 0.2 to 0.3 m here and there: nobody sees that."""
import os, struct, sys, zlib, numpy as np
from scipy.spatial import cKDTree
B = os.path.join(os.environ.get("TWB_PROJECT") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", ".."), "Assets", "Resources", "PaintedBuildings"); SC = 16/32767
KIND = {"b": ("u1", 1), "c": ("i1", 1), "h": ("<i2", 2), "H": ("<u2", 2), "i": ("<i4", 4), "f": ("<f4", 4)}
def read(path):
    raw = open(path, "rb").read(); assert raw[:4] == b"TWBP", path
    ver, count, lst, length = struct.unpack_from("<4i", raw, 4); assert ver == 1
    p, cols, order = 20, {}, []
    for _ in range(count):
        n = raw[p]; name = raw[p+1:p+1+n].decode(); p += 1+n
        kind, diff = chr(raw[p]), raw[p+1]; rows, width, at = struct.unpack_from("<3i", raw, p+2); p += 14
        cols[name] = (kind, bool(diff), rows, width, at); order.append(name)
    assert p == 20+lst; data = zlib.decompress(raw[p:], -15); assert len(data) == length; out = {}
    for name in order:
        kind, diff, rows, width, at = cols[name]; dt, size = KIND[kind]; n = rows*width
        if kind == "f": a = np.frombuffer(data, "<f4", n, at).reshape(rows, width).copy()
        else:
            b = np.frombuffer(data, "u1", n*size, at).reshape(size, width, rows); v = np.zeros((width, rows), np.int64)
            for k in range(size): v |= b[k].astype(np.int64) << (8*k)
            if diff: v = np.cumsum(v, axis=1)
            bits = 8*size; v &= (1 << bits)-1
            if kind in "chi": v = np.where(v >= 1 << (bits-1), v-(1 << bits), v)
            a = v.T.astype(dt)
        out[name] = a
    return out, {k: cols[k] for k in order}
def quat(q): w, x, y, z = q.T; return np.stack([1-2*(y*y+z*z), 2*(x*y-w*z), 2*(x*z+w*y), 2*(x*y+w*z), 1-2*(x*x+z*z), 2*(y*z-w*x), 2*(x*z-w*y), 2*(y*z+w*x), 1-2*(x*x+y*y)], 1).reshape(-1, 3, 3)
def look(k, folder=B, say=True, least=.18):
    f = read(os.path.join(folder, k + "_fall.bytes"))[0]; num = np.asarray(f["numbers"]).ravel(); pics = [int(x) for x in num[:3]]; rows = sum(pics); loc = np.asarray(f["loc"], float).reshape(-1, rows, 3)*SC; T = len(loc); qt = np.asarray(f["quat"], float).reshape(T, rows, 4); size = np.asarray(f["size"], float).reshape(T, rows)/255; p = np.asarray(f["p"], float)*SC; ix = np.asarray(f["i"]).reshape(-1, 3); tr = np.asarray(f["x"]).ravel().astype(int); bad = []; rng = np.random.default_rng(1)
    for q, e in ((1, pics[0]-1), (2, pics[0]+pics[1]-1), (3, rows-1)):
        Q = qt[:, e]/np.maximum(np.linalg.norm(qt[:, e], axis=1, keepdims=True), 1e-9); R = quat(Q); on = (tr >= 0) & (tr < T); t = np.where(on, tr, 0); w = np.einsum("nij,nj->ni", R[t], p)*size[t, e][:, None] + loc[t, e]; w[~on] = p[~on]; tri = w[ix]; tt = tr[ix[:, 0]]; live = np.where(tt < T, size[np.clip(tt, 0, T-1), e] > .05, True); tri, tt = tri[live], tt[live]
        n = np.clip((np.linalg.norm(np.cross(tri[:, 1]-tri[:, 0], tri[:, 2]-tri[:, 0]), axis=1)*.5/.006).astype(int) + 3, 3, 400); i = np.repeat(np.arange(len(tri)), n); u = rng.random((len(i), 2)); m = u.sum(1) > 1; u[m] = 1-u[m]; S = tri[i, 0] + (tri[i, 1]-tri[i, 0])*u[:, :1] + (tri[i, 2]-tri[i, 0])*u[:, 1:]; lab = tt[i]
        moved = np.linalg.norm(loc[:, e]-loc[:, 0], axis=1) > .25; still = cKDTree(S[~np.isin(lab, np.where(moved)[0])]); trees = {}; cand = np.where(moved & (size[:, e] > .3))[0]; near = {}
        for c in cand:
            s = S[lab == c]
            if not len(s): continue
            s = s[rng.permutation(len(s))[:300]]; near[c] = min(float(still.query(s)[0].min()), max(0., float(s[:, 2].min())))
        loose = [c for c in near if near[c] > least]; L = {c: S[lab == c] for c in near}
        for c in loose:                                                       # it may lie on something else that fell, and that has to lie on something
            d = [float(cKDTree(L[o]).query(L[c][:300])[0].min()) for o in near if o != c and np.linalg.norm(loc[o, e]-loc[c, e]) < 3.5]
            if not d or min(d) > least: v = w[tr == c]; bad.append((q, int(c), [round(float(x), 1) for x in loc[c, e]], round(min([near[c]] + d), 2), round(float(np.ptp(v, axis=0).max()), 2)))
    if say: print(k, bad if bad else "nothing hangs", flush=True)
    return bad
if __name__ == "__main__": [look(k, *sys.argv[2:3]) for k in sys.argv[1].split(",")]
