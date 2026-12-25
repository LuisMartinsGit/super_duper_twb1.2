"""The broken fortresses for the review page. One file per state: the chunks in their unbroken place, where each of them is when damaged, badly damaged and all through the fall, the still things round them, and the rubble pile.
Everything is packed as plain columns, squeezed with gzip and written as text inside JSON."""
import gzip, base64, json, sys, os, time
os.environ.setdefault("GEO5", "<work>/data/geo5t/"); os.environ.setdefault("LIM5", "1.35")
from dress6 import *
import fall6, export6 as X6
OUT = "<work>/out/view9/"; os.makedirs(OUT, exist_ok=True); SC, US = 16.0, 1/800; NF = fall6.LAST + 1
def ao_at(T, N):
    """Contact shade at every corner, as the picture maker works it out."""
    LIB.build(len(T), pf(f32(T))); c = T.mean(1, keepdims=True); q = f32((T + (c-T)*.08).reshape(-1, 3)); nn = f32(N.reshape(-1, 3)); a = np.empty(len(q), np.float32); b = a.copy(); LIB.ao(len(q), pf(q), pf(nn), 40, ctypes.c_float(2.2), pf(a)); LIB.ao(len(q), pf(q), pf(nn), 20, ctypes.c_float(.45), pf(b)); a = np.clip(a, 0, 1)**1.15*(.55 + .45*np.clip(b, 0, 1)); key = np.round(np.concatenate([T.reshape(-1, 3)*200, nn*4], 1)).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); return (np.bincount(inv, a)/np.bincount(inv))[inv].reshape(-1, 3)
def contact(T): LIB.build(len(T), pf(f32(T))); g = np.empty(65536, np.float32); LIB.groundao(64, ctypes.c_float(3.0), pf(g), F0, F0, F0); return X6.png(cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0))
def seen_some(T, step=3):
    """What a few dozen cameras see of a moment of the fall."""
    T = f32(T); hit = np.zeros(len(T), bool); lo, hi = np.array([-6.5, -6.5, 0]), np.array([6.5, 6.5, max(6, T[..., 2].max())]); c = (lo+hi)/2; rad = np.linalg.norm(hi-lo)/2; W, H = 780, 840; X, Y = np.meshgrid((np.arange(W)+.5)/W*2-1, 1-(np.arange(H)+.5)/H*2); o = np.zeros(W*H, np.int32)
    for k, p in enumerate((20, 40, 62)):
        for a in range(0, 24, step): az, pi_2 = math.radians(a*15 + k*4), math.radians(p); d = np.array([math.sin(az)*math.cos(pi_2), -math.cos(az)*math.cos(pi_2), math.sin(pi_2)]); trim.front(T, c, d, rad, W, H, hit)
    return hit
def weld(cols):
    """Corners that are the same in every column become one vertex. cols: list of (n, k) integer arrays."""
    q = np.concatenate([c.astype(np.int32) for c in cols], 1); q = np.ascontiguousarray(q); v = q.view(np.dtype((np.void, q.dtype.itemsize*q.shape[1]))).ravel(); _, first, inv = np.unique(v, return_index=True, return_inverse=True); o = np.argsort(first); rank = np.empty(len(o), np.int64); rank[o] = np.arange(len(o)); return first[o], rank[inv.ravel()]
def delta(a): a = a.astype(np.int32); return np.diff(a, axis=0, prepend=np.zeros((1,) + a.shape[1:], np.int32))
class Pack:
    """Columns one after another; every column says how it was stored."""
    def __init__(s): s.b, s.h, s.o = [], {}, 0
    def add(s, name, a, kind, diff=False):
        """kind: the type the page reads. Two-byte columns are split into low and high bytes, which squeezes better."""
        a = np.asarray(a); n = a.shape[0]; k = 1 if a.ndim == 1 else a.shape[1]; a = a.reshape(n, k); d = delta(a) if diff else a; w = np.dtype(kind).itemsize; raw = d.astype(np.int64).astype({1: "<u1", 2: "<u2", 4: "<u4"}[w]).T.copy(); by = raw.reshape(-1).view("u1").reshape(-1, w).T.tobytes(); s.h[name] = [s.o, n, k, kind, int(diff)]; s.b.append(by); s.o += len(by)
    def done(s): return dict(cols=s.h, data=base64.b64encode(gzip.compress(b"".join(s.b), 9)).decode())
MATS = []
def mat(mt, nm, L, b):
    r, k = rule(mt, nm, L, b); m = X6.mid_row(r, mt); (m in MATS) or MATS.append(m); return MATS.index(m), k
def mesh(P, T, N, U, pcs, pid, extra, L):
    """One set of triangles: welded corners plus an index."""
    M = np.zeros((len(pcs), 2), int); wrap = np.zeros(len(pcs), bool)
    for i, p in enumerate(pcs): m, k = mat(p[0], p[1], L, p[3]); M[i] = (m, min(255, round(k*150))); wrap[i] = bool(DT.TEX.get(p[0]))
    U = U.copy(); c = np.floor(U.mean(1, keepdims=True)); keep_ = np.array([p[0] in ("pcloth", "pban0", "pwar", "pbanr") for p in pcs])[pid]; U = np.where(keep_[:, None, None], U, U - c); o = np.argsort(M[pid, 0]*4096 + pid, kind="stable"); T, N, U, pid = T[o], N[o], U[o], pid[o]; extra = [e[o] for e in extra]; p16 = np.round(T/SC*32767).clip(-32767, 32767).astype(int).reshape(-1, 3); ok = np.linalg.norm(np.cross((p16.reshape(-1, 3, 3)[:, 1]-p16.reshape(-1, 3, 3)[:, 0]).astype(float), (p16.reshape(-1, 3, 3)[:, 2]-p16.reshape(-1, 3, 3)[:, 0]).astype(float)), axis=1) > 0; q = np.repeat(ok, 3)
    cols = [p16[q], np.round(N.reshape(-1, 3)*127).astype(int)[q], np.round(U.reshape(-1, 2)/US).clip(-32767, 32767).astype(int)[q], np.repeat(M[pid], 3, 0)[q]] + [e.reshape(len(e)*3, -1).astype(int)[q] for e in extra]; first, inv = weld(cols); P.add("p", cols[0][first], "<i2", True); P.add("n", cols[1][first], "i1"); P.add("u", cols[2][first], "<i2", True); P.add("m", cols[3][first], "u1")
    for i, e in enumerate(cols[4:]): P.add("xyz"[i], e[first], "u1")
    P.add("i", inv.reshape(-1, 1), "<i4", True); return int(ok.sum()), len(first)
def path(f, w, z):
    """Where the chunks are: row 0 damaged, row 1 badly damaged, then the fall, 24 rows a second."""
    n = len(w.ch); st = z["stage"]
    X = [(z["loc1"][-1], z["quat1"][-1], np.array([0. if 0 < z["dust"][k] <= 1 or (z["soft"][k] and st[k] <= 1) else 1. for k in range(n)])), (z["loc2"][-1], z["quat2"][-1], np.array([0. if 0 < z["dust"][k] <= 2 or (z["soft"][k] and st[k] <= 2) else 1. for k in range(n)]))]
    for i in range(NF): loc, quat, sc = fall6.pose(f, i, w, z); sc[z["soft"] & (st <= 2)] = 0; X.append((loc, quat, sc))
    sg = np.ones(n)
    for i in range(1, len(X)): sg_ = np.sign((X[i][1]*X[i-1][1]).sum(1)); X[i] = (X[i][0], X[i][1]*np.where(sg_ == 0, 1, sg_)[:, None], X[i][2])
    lim = lambda a: np.clip(np.round(a/SC*32767), -32767, 32767); P = Pack(); P.add("loc", np.stack([lim(x[0]) for x in X]).transpose(1, 0, 2).reshape(-1, 3), "<i2", True); P.add("quat", np.stack([np.round(x[1]*32767) for x in X]).transpose(1, 0, 2).reshape(-1, 4), "<i2", True); P.add("size", np.stack([np.round(x[2]*255) for x in X]).T.reshape(-1, 1), "u1"); P.add("mid", lim(w.c), "<i2"); return dict(P.done(), n=n, rows=len(X), fps=24)
def export(f, fallframes=(14, 26, 34, 42, 52, 64, 80)):
    t0 = time.time(); MATS.clear(); w = Wreck(f); z = np.load(W6D + f + "_sim.npz"); n = len(w.ch); nT = len(w.T); vis = np.zeros(nT, bool); shade = np.zeros((nT, 3, 4)); shade[..., 0] = shade[..., 2] = 1; stat = {}; out = {}; st = z["stage"]
    for s in (1, 2):
        d = make(f, s, cut=False); hide = d["hidden"]; soft = [k for k in range(n) if z["soft"][k] and st[k] <= s and k not in hide]; rows = np.where(~np.isin(w.K, hide) & (w.K >= 0) & ~np.isin(w.K, soft))[0]; T, N, K = d["T"], d["N"], d["K"]; src = np.full(len(T), -1); r0 = np.where(~np.isin(w.K, hide) & ~np.isin(w.K, soft))[0]; assert np.allclose(w.place(z[f"loc{s}"][-1].astype(float), z[f"quat{s}"][-1].astype(float))[0][r0[:50]], T[:50], atol=1e-4); src[:len(r0)] = r0; src[np.where(K[:len(r0)] < 0)[0]] = -1
        v = trim.visible2(T); a = ao_at(T, N); so = d["soot"]; m = src >= 0; vis[src[m & v]] = True; q = shade[src[m]]; q[..., 2*s-2], q[..., 2*s-1] = a[m], so[m]; shade[src[m]] = q
        g = np.where(~m & v)[0]; stat[s] = dict(T=T[g], N=N[g], U=d["U"][g], P=d["P"][g], K=K[g], a=a[g], so=so[g], pieces=d["pieces"], soft=np.isin(K[g], soft)); out[f"s{s}"] = dict(fires=[[*e["p"], e["w"], e["h"], e["f"], e["m"], e["g"], -1] for e in d["fx"]], smoke=d["smoke"], lamps=lampsrow(d["lamps"]), glow=d["glow"], coat=d["coat"], gao=contact(T[v])); print(f, "stage", s, round(time.time()-t0, 1), "s", flush=True)
    for i in fallframes:                                                                 # breaks that only show while things tumble
        loc, quat, sc = fall6.pose(f, i, w, z); T, _, keep = w.place(loc, quat, sc[:, None], [k for k in range(n) if sc[k] < .05]); r = np.where(keep & (w.K >= 0))[0]; vis[r[seen_some(T[r])]] = True
    # the chunks
    P = Pack(); r = np.where(vis)[0]; pcs = w.pieces; sh = np.round(shade[r]*255).clip(0, 255); nt, nv = mesh(P, w.T[r], w.N[r], w.U[r], pcs, w.P[r], [np.repeat(w.K[r][:, None], 3, 1)[..., None], sh], w.L); out["chunks"] = dict(P.done(), tris=nt)
    # still things: on = 1 damaged, 2 badly damaged, 4 all through the fall, 8 gone once the dust is up
    rows = []; ex = old6.hidden(f, w.pieces); mT, mN, mm = old6.mound(f); allp = []; TT, NN, UU, PP, ON, SH = [], [], [], [], [], []
    def put(T, N, U, P_, pieces, on, sh): TT.append(T); NN.append(N); UU.append(U); PP.append(P_ + len(allp)); allp.extend(pieces); ON.append(np.full(len(T), on)); SH.append(sh)
    a, b = stat[1], stat[2]; ka, kb = [np.ascontiguousarray(np.round(x["T"]*2000).astype(np.int32).reshape(-1, 9)).view(np.dtype((np.void, 36))).ravel() for x in (a, b)]; both = np.isin(ka, kb) & (a["K"] == -1); ib = {k.tobytes(): i for i, k in enumerate(kb)}; j = np.array([ib[k.tobytes()] for k in ka[both]], int); used = np.zeros(len(kb), bool); used[j] = True; one = lambda x, m: np.stack([x["a"][m], x["so"][m]], 2)
    put(a["T"][both], a["N"][both], a["U"][both], a["P"][both], a["pieces"], 7, np.concatenate([one(a, both), one(b, j)], 2)); m = ~both; put(a["T"][m], a["N"][m], a["U"][m], a["P"][m], a["pieces"], 1, np.concatenate([one(a, m)]*2, 2)); m = ~used & ~b["soft"]; put(b["T"][m], b["N"][m], b["U"][m], b["P"][m], b["pieces"], 6, np.concatenate([one(b, m)]*2, 2)); m = ~used & b["soft"]; put(b["T"][m], b["N"][m], b["U"][m], b["P"][m], b["pieces"], 10, np.concatenate([one(b, m)]*2, 2))
    R3 = load_state(f, 3)
    if ex is not None:                                                                   # the ruin's hidden stones come to light in the fall
        kk = np.ascontiguousarray(np.round(ex[0]*2000).astype(np.int32).reshape(-1, 9)).view(np.dtype((np.void, 36))).ravel(); m = ~np.isin(kk, kb); sh = np.full((int(m.sum()), 3, 4), .75); sh[..., 1] = sh[..., 3] = .08; put(ex[0][m], ex[1][m], ex[2][m], ex[3][m], ex[4], 4, sh)
    sh = np.full((len(mT), 3, 4), .7); sh[..., 1] = sh[..., 3] = .2; put(mT, mN, np.stack([mT[..., 0]/3, -mT[..., 1]/3], 2), np.zeros(len(mT), int), [(mm, "rubble mound", "Rubble", [-2.6, -2.6, .3, 2.6, 2.6, 1.7], 1)], 4, sh)
    P = Pack(); T, N, U, Pi, on, sh = (np.concatenate(x) for x in (TT, NN, UU, PP, ON, SH)); nt, nv = mesh(P, T, N, U, allp, Pi, [np.repeat(on[:, None], 3, 1)[..., None], np.round(sh*255).clip(0, 255)], w.L); out["still"] = dict(P.done(), tris=nt)
    # the rubble pile
    d = R3; T, N = d["T"], d["N"]; a = ao_at(T, N); P = Pack(); nt, nv = mesh(P, T, N, d["U"], d["pieces"], d["P"], [np.zeros((len(T), 3, 1)), np.round(np.stack([a, d["soot"], a, d["soot"]], 2)*255).clip(0, 255)], w.L); out["pile"] = dict(P.done(), tris=nt); out["s3"] = dict(fires=[[*e["p"], e["w"], e["h"], e["f"], e["m"], e["g"], -1] for e in d["fx"]], smoke=d["smoke"], lamps=lampsrow(d["lamps"]), glow=d["glow"], coat=d["coat"], gao=contact(T), top=round(float(T[..., 2].max()), 1))
    out["path"] = path(f, w, z)
    out.update(f=f, scale=SC, uv=US, mats=MATS[:], dust=fall6.dust_list(f), shade=fall6.SHADE[f[:2]], swap=round(fall6.LAST/24, 3)); assert len(MATS) <= 128, len(MATS); fn = OUT + f"wreck_{f}.json"; json.dump(out, open(fn, "w"), separators=(",", ":"), default=float); print(f, "chunks", out["chunks"]["tris"], "still", out["still"]["tris"], "pile", out["pile"]["tris"], "triangles,", len(MATS), "materials,", round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(out[k]["data"])/1e6, 2) for k in ("chunks", "still", "pile", "path")}, round(time.time()-t0, 1), "s", flush=True)
def lampsrow(L): return [[round(float(v), 4) for v in (x, y, z_, *(np.array(LAMPC[g])*w_/39.5*.5), 5.0 + w_/60)] for x, y, z_, g, w_ in L][:24]
if __name__ == "__main__":
    for f in sys.argv[1].split(","):
        if "path" in sys.argv[2:]: fn = OUT + f"wreck_{f}.json"; d = json.load(open(fn)); d["path"] = path(f, Wreck(f), np.load(W6D + f + "_sim.npz")); d["swap"] = round(fall6.LAST/24, 3); d["dust"] = fall6.dust_list(f); d["shade"] = fall6.SHADE[f[:2]]; json.dump(d, open(fn, "w"), separators=(",", ":")); print(f, "path renewed", round(os.path.getsize(fn)/1e6, 2), "MB")
        else: export(f)
