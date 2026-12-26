"""From the kit's pieces to a building's file: long faces divided, shade baked, what nobody can see left out, worn edges found, all of it packed (PaintedBuildingFile.cs)."""
import ctypes, struct, zlib, math, time, os
import numpy as np, cv2
import look, where
GEO, SK, WR = (ctypes.CDLL(where.at("lib", n + ".so")) for n in ("geo", "skin", "wear")); fp = lambda a: a.ctypes.data_as(ctypes.c_void_p); f32 = lambda a: np.ascontiguousarray(a, np.float32); i32 = lambda a: np.ascontiguousarray(a, np.int32); cf = ctypes.c_float; SCALE = 32767/16
class File:
    def __init__(s): s.h, s.b, s.o = [], [], 0
    def put(s, name, a, kind, diff=False):
        """kind: b (0..255), c (-127..127), h, H, i, f"""
        a = np.asarray(a); a = a.reshape(1, 1) if not a.ndim else a.reshape(len(a), -1) if a.size else a.reshape(0, max(1, a.shape[-1] if a.ndim > 1 else 1)); n, w = a.shape; dt = {"b": "<u1", "c": "<i1", "h": "<i2", "H": "<u2", "i": "<i4", "f": "<f4"}[kind]
        if kind == "f": by = a.astype(dt).tobytes()
        else: z = np.dtype(dt).itemsize; d = np.diff(a.astype(np.int64), axis=0, prepend=0) if diff else a.astype(np.int64); by = (d.T % (1 << (8*z))).astype({1: "<u1", 2: "<u2", 4: "<u4"}[z]).reshape(-1).view("u1").reshape(-1, z).T.tobytes()
        nm = name.encode(); s.h.append(struct.pack("<B", len(nm)) + nm + struct.pack("<cBiii", kind.encode(), int(diff), n, w, s.o)); s.b.append(by); s.o += len(by)
    def save(s, fn): c = zlib.compressobj(9, zlib.DEFLATED, -15); body = c.compress(b"".join(s.b)) + c.flush(); head = b"".join(s.h); os.makedirs(os.path.dirname(fn), exist_ok=True); open(fn, "wb").write(b"TWBP" + struct.pack("<iiii", 1, len(s.h), len(head), s.o) + head + body); return os.path.getsize(fn)
def divide(T, N, U, P, lim=1.35):
    """No side of a triangle is longer than lim: the shade needs corners to lie on."""
    for _ in range(8):
        e = np.stack([np.linalg.norm(T[:, 2]-T[:, 1], axis=1), np.linalg.norm(T[:, 0]-T[:, 2], axis=1), np.linalg.norm(T[:, 1]-T[:, 0], axis=1)], 1); w = e.max(1) > lim
        if not w.any(): break
        r = np.arange(w.sum()); j = e[w].argmax(1); a, b, c = (j+1) % 3, (j+2) % 3, j; sp = lambda X: (np.stack([X[r, c], X[r, a], (X[r, a]+X[r, b])/2], 1), np.stack([X[r, c], (X[r, a]+X[r, b])/2, X[r, b]], 1)); (t1, t2), (n1, n2), (u1, u2) = sp(T[w]), sp(N[w]), sp(U[w]); T, N, U, P = np.concatenate([T[~w], t1, t2]), np.concatenate([N[~w], n1, n2]), np.concatenate([U[~w], u1, u2]), np.concatenate([P[~w], P[w], P[w]])
    return T, N/np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9), U, P
def shade(T, N, over=None):
    """How open every corner is to the sky and to its surroundings, as the Fortress has it."""
    A = f32(T if over is None else over); GEO.build(len(A), fp(A)); c = T.mean(1, keepdims=True); q = f32((T + (c-T)*.08).reshape(-1, 3)); nn = f32(N.reshape(-1, 3)); a, b = np.empty(len(q), np.float32), np.empty(len(q), np.float32); GEO.ao(len(q), fp(q), fp(nn), 48, cf(2.2), fp(a)); GEO.ao(len(q), fp(q), fp(nn), 24, cf(.45), fp(b)); a = np.clip(a, 0, 1)**1.15*(.55 + .45*np.clip(b, 0, 1)); key = np.round(np.concatenate([T.reshape(-1, 3)*200, nn*4], 1)).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); return (np.bincount(inv, a)/np.bincount(inv))[inv].reshape(-1, 3)
def classes(T, P, sm):
    """Which sides of every triangle are worn edges (1) or inner corners (2), and which triangles make one flat face."""
    n = len(T); G, c = np.empty(n, np.int32), np.empty(3*n, np.int8); SK.classes(n, fp(f32(T)), fp(i32(P)), fp(f32(np.where(np.array(sm) > 0, 62., 30.))), fp(G), fp(c)); return G, c.reshape(-1, 3)
def foot(T, res=16):
    """Distance from the foot of the building, 16 m wide, 128 x 128."""
    n = 16*res; m = np.zeros((n, n), np.uint8); lo, hi = T[..., 2].min(1), T[..., 2].max(1); S = T[(lo < .30) & (hi > -.12)][..., :2]; [cv2.fillConvexPoly(m, np.round((t+8)*res*16).astype(np.int32), 1, shift=4) for t in S]; d = cv2.distanceTransform(1-m, cv2.DIST_L2, 5)/res; return (cv2.resize(np.clip(d/3, 0, 1), (128, 128), interpolation=cv2.INTER_AREA)*255).clip(0, 255).astype(np.uint8)
def ground_shade(T): A = f32(T); GEO.build(len(A), fp(A)); g = np.empty(65536, np.float32); GEO.groundao(256, 64, cf(3.), fp(g)); g = cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.); return (cv2.resize(g, (128, 128), interpolation=cv2.INTER_AREA)*255).clip(0, 255).astype(np.uint8)
def weld(cols): q = np.ascontiguousarray(np.concatenate([c.astype(np.int32) for c in cols], 1)); v = q.view(np.dtype((np.void, q.dtype.itemsize*q.shape[1]))).ravel(); _, first, inv = np.unique(v, return_index=True, return_inverse=True); o = np.argsort(first); rank = np.empty(len(o), np.int64); rank[o] = np.arange(len(o)); return first[o], rank[inv.ravel()]
def mesh(f, pre, T, N, U, P, G, E, extra, sided=None, at_=None, rest=None):
    """One set of triangles with their worn edges, corners shared again. extra: (name, per corner, kind, differences). sided: bits of seen()."""
    n = len(T); Q = np.round(T*SCALE).clip(-32767, 32767).astype(np.int16); _, f1, gi = np.unique(G, return_index=True, return_inverse=True); W = np.ascontiguousarray(Q if at_ is None and rest is None else np.round((T+at_ if rest is None else rest)*SCALE).clip(-32767, 32767).astype(np.int16)); D, X = np.zeros((n*3, 4), np.int16), np.zeros((n*3, 16), np.int8); e = (E[:, 0].astype(np.uint8) + 4*E[:, 1].astype(np.uint8) + 16*E[:, 2].astype(np.uint8)); e = np.ascontiguousarray(e); WR.wear(n, fp(W), fp(i32(gi.ravel())), fp(e), fp(D), fp(X)); r = X.reshape(-1, 4); key = (r.astype(np.int64)+128) @ np.array([1 << 24, 1 << 16, 1 << 8, 1]); u, ei = np.unique(key, return_inverse=True); assert len(u) < 65536; f.put(pre + "edges", np.stack([(u >> 24)-128, (u >> 16 & 255)-128, (u >> 8 & 255)-128, (u & 255)-128], 1), "c", True)
    cols = [("p", Q.reshape(-1, 3), "h", True), ("n", np.round(N.reshape(-1, 3)*127).astype(int), "c", False), ("u", np.round(U.reshape(-1, 2)*800).clip(-32767, 32767).astype(int), "h", True), ("id", np.repeat(P, 3)[:, None], "H", True), ("d", D, "h", True), ("e", ei.reshape(-1, 4), "H", True)] + [(a, np.asarray(d).reshape(n*3, -1), k, g) for a, d, k, g in extra]; first, inv = weld([c for _, c, _, _ in cols]); ix = inv.reshape(-1, 3)
    if sided is not None: a = ix[(sided & 1) > 0]; b = ix[(sided & 2) > 0][:, [0, 2, 1]]; o = np.argsort(np.concatenate([np.flatnonzero(sided & 1), np.flatnonzero(sided & 2)]), kind="stable"); ix = np.concatenate([a, b])[o]
    [f.put(pre + a, c[first], k, g) for a, c, k, g in cols]; f.put(pre + "i", ix.reshape(-1, 1), "i", True); A = (T if at_ is None else T+at_).reshape(-1, 3); f.put(pre + "box", np.r_[A.min(0), A.max(0)], "f"); return len(ix), len(first)
def movers(l):
    M = np.zeros((len(l), 4, 4), np.float32); kinds = dict(spin=0, press=1, rock=2, bob=3, door=4)
    for i, e in enumerate(l): M[i, 0] = [*e["pivot"], kinds[e["kind"]]]; M[i, 1] = [*e["axis"], e["turn"]]; M[i, 2, 0] = e["tilt"]; M[i, 3] = [0, e["bob"], e["beat"], 0]
    return M.reshape(-1, 16)
class Model:
    """A finished building: triangles with everything the files need."""
    def __init__(s, K, id):
        t0 = time.time(); s.id = id; pcs = [p for p in K.pieces if p is not None]; s.pc = [(p["m"], p["name"], p["grp"], p["mv"], p["sm"]) for p in pcs]; P = np.concatenate([np.full(len(p["T"]), i) for i, p in enumerate(pcs)]); T, N, U = (np.concatenate([p[k] for p in pcs]) for k in "TNU"); s.lamps, s.flames, s.mv = np.array(K.lamps, float).reshape(-1, 7), np.array(K.flames, float).reshape(-1, 9), K.movers; s.rows = np.stack([look.row(i, p["m"], p["T"].reshape(-1, 3)) for i, p in enumerate(pcs)]); s.raw = (T, N, U, P); s.t0 = t0
        T, N, U, P = divide(T, N, U, P); s.T, s.N, s.U, s.P = T, N, U, P; s.sm = [p[4] for p in s.pc]; s.M = np.array([p[3] for p in s.pc])[P]; s.G, s.E = classes(T, P, s.sm); s.height = float(T[..., 2].max()); s.top = max(3.5, s.height*.9)
    def bake(s, quick=False):
        T = s.T; A = f32(T); GEO.build(len(A), fp(A)); b = np.empty(len(T), np.uint8); GEO.seen(len(T), fp(A), 6, 10 if quick else 40, cf(-.12), fp(b)); b[s.M >= 0] |= 1; sheet = np.isin(np.array([p[1] for p in s.pc])[s.P], ("trodden ground",)); b[sheet] = 1; s.b = b; s.AO = shade(s.T, s.N); return s
    def save(s, fn):
        k = s.b > 0; f = File(); y = np.stack([np.round(s.AO[k]*255).clip(0, 255), np.repeat(s.M[k][:, None]+1, 3, 1)], 2).astype(int); used = np.unique(s.P[k]); n, v = mesh(f, "", s.T[k], s.N[k], s.U[k], s.P[k], s.G[k], s.E[k], [("y", y, "b", False)], s.b[k]); f.put("rows", s.rows.reshape(-1, 36), "f"); f.put("movers", movers(s.mv), "f"); f.put("lamps", s.lamps, "f"); f.put("flames", s.flames, "f"); f.put("top", [s.top], "f"); f.put("ring", foot(s.T), "b"); f.put("shade", ground_shade(s.T), "b"); size = f.save(fn); lo, hi = s.T.reshape(-1, 3).min(0), s.T.reshape(-1, 3).max(0); print(f"{s.id}: {len(s.T)} -> {n} triangles, {v} corners, {len(s.rows)} pieces, {len(s.mv)} moving, {len(s.lamps)} lamps, height {s.height:.2f}, x {lo[0]:.2f}..{hi[0]:.2f} y {lo[1]:.2f}..{hi[1]:.2f}, {size/1e6:.2f} MB, {time.time()-s.t0:.1f} s", flush=True); return s
