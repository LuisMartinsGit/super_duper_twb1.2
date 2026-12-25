"""The whole story of each fortress for the review page, one file per state: triangles with their tracks, where every track is at every picture of the three stretches, and the times of fires, smoke, dust, lamps and machines.
usage: export7.py <states>"""
import gzip, base64
from show7 import *
import export6 as X6, export_w6 as XW
OUT = "<work>/out/view10/"; os.makedirs(OUT, exist_ok=True); SC, US = 16.0, 1/800
rnd = lambda x, k=3: [rnd(v, k) for v in x] if isinstance(x, (list, tuple, np.ndarray)) else {q: rnd(v, k) for q, v in x.items()} if isinstance(x, dict) else round(float(x), k) if isinstance(x, (float, np.floating)) else int(x) if isinstance(x, (np.integer, np.bool_, bool)) else x
def seen_ever(st):
    """Which triangles anyone can see at any time: a thorough look at rest, a quicker one at moments in between."""
    vis = np.zeros(st.n, bool)
    for q, i in ((1, 0), (1, N[1]), (2, N[2]), (3, N[3])): T, _, v, _ = st.at(q, i); r = np.where(v)[0]; vis[r[trim.visible2(T[r])]] = True
    for q in (1, 2, 3):
        for k in (.10, .20, .30, .42, .56, .72): T, _, v, _ = st.at(q, k*N[q]); r = np.where(v)[0]; vis[r[XW.seen_some(T[r])]] = True
    return vis
def mesh(P, T, U, pcs, pid, L, more):
    """Welded corners plus an index. more: (name, corner data (n, 3, k), type, stored as differences)."""
    M = np.zeros((len(pcs), 2), int); wrap_ = np.zeros(len(pcs), bool)
    for i in np.unique(pid): p = pcs[i]; m, k = XW.mat(p[0], p[1], L, p[3]); M[i] = (m, min(255, round(k*150)))
    keep_ = np.array([p[0] in ("pcloth", "pban0", "pwar", "pbanr") for p in pcs])[pid]; c = np.floor(U.mean(1, keepdims=True)); U = np.where(keep_[:, None, None], U, U - c); o = np.argsort(M[pid, 0]*8192 + pid, kind="stable"); T, U, pid = T[o], U[o], pid[o]; more = [(a, d[o], k, f) for a, d, k, f in more]; p16 = np.round(T/SC*32767).clip(-32767, 32767).astype(int); ok = np.linalg.norm(np.cross((p16[:, 1]-p16[:, 0]).astype(float), (p16[:, 2]-p16[:, 0]).astype(float)), axis=1) > 0
    cols = [("p", p16[ok], "<i2", True), ("u", np.round(U/US).clip(-32767, 32767).astype(int)[ok], "<i2", True), ("m", np.repeat(M[pid][:, None], 3, 1)[ok], "u1", False)] + [(a, d.astype(int)[ok], k, f) for a, d, k, f in more]; cols = [(a, d.reshape(len(d)*3, -1), k, f) for a, d, k, f in cols]; first, inv = XW.weld([d for _, d, _, _ in cols]); [P.add(a, d[first], k, f) for a, d, k, f in cols]; P.add("i", inv.reshape(-1, 1), "<i4", True); return int(ok.sum())
def export(f):
    t0 = time.time(); XW.MATS.clear(); st = Story(f); ao, so, gao, vi = bake(st); vis = seen_ever(st); off = np.cumsum([0] + [len(b[0]) for b in st.blocks]); L = st.w.L; out = {}; cb = getattr(st, "cb", -1); G16 = lambda a: np.round(a*255).clip(0, 255)
    T = np.concatenate([b[0] for b in st.blocks]); Nn = np.concatenate([b[1] for b in st.blocks]); mv = st.pm[st.P] + 1; blk = np.concatenate([np.full(len(b[0]), i) for i, b in enumerate(st.blocks)])
    def one(m):
        ix = np.where(m & vis)[0]; more = [("n", np.round(Nn[ix]*127), "i1", False), ("y", G16(ao[ix]), "u1", False), ("z", np.concatenate([G16(so[ix][..., 1:]), np.repeat(np.repeat(mv[ix][:, None, None], 3, 1), 1, 2)], 2), "u1", False)]; return ix, more
    ix, more = one(blk == 0); P = XW.Pack(); nt = mesh(P, T[ix], st.U[ix], st.pieces, st.P[ix], L, more); out["still"] = dict(P.done(), tris=nt)
    ix, more = one((blk != 0) & (blk != cb)); P = XW.Pack(); nm = mesh(P, T[ix], st.U[ix], st.pieces, st.P[ix], L, more + [("x", np.repeat(st.G[ix][:, None], 3, 1)[..., None], "<u2", True)]); out["move"] = dict(P.done(), tris=nm); nc = 0
    if cb >= 0:
        ix, more = one(blk == cb); j = ix - off[cb]; q16 = lambda a: np.round(a/SC*32767).clip(-32767, 32767); P = XW.Pack(); nc = mesh(P, T[ix], st.U[ix], st.pieces, st.P[ix], L, more + [("x", np.repeat(st.G[ix][:, None], 3, 1)[..., None], "<u2", True)] + [("abc"[q-1], q16(st.cl["q"][q][j]), "<i2", True) for q in (1, 2, 3)] + [("def"[q-1], np.round(st.cl["n"][q][j]*127), "i1", False) for q in (1, 2, 3)]); out["cloth"] = dict(P.done(), tris=nc)
    # tracks: one row per picture, the three stretches after each other
    n = st.L[1].shape[1]; A = np.concatenate([st.L[q] for q in (1, 2, 3)]); B = np.concatenate([st.Q[q] for q in (1, 2, 3)]).copy(); C = np.concatenate([st.S[q] for q in (1, 2, 3)]); H = len(A); M1 = np.zeros((H, n, 2)); r = 0
    for q in (1, 2, 3):
        for i in range(N[q]+1): a, b = st.mix(q, i); M1[r, :st.nc, 0], M1[r, :st.nc, 1] = a, b; r += 1
    for i in range(1, H): sg = np.sign((B[i]*B[i-1]).sum(1)); B[i] *= np.where(sg == 0, 1, sg)[:, None]
    P = XW.Pack(); P.add("loc", np.round(A/SC*32767).clip(-32767, 32767).transpose(1, 0, 2).reshape(-1, 3), "<i2", True); P.add("quat", np.round(B*32767).transpose(1, 0, 2).reshape(-1, 4), "<i2", True); P.add("size", np.round(C*255).clip(0, 255).T.reshape(-1, 1), "u1", True); P.add("mix", np.round(M1*255).transpose(1, 0, 2).reshape(-1, 2), "u1", True); mid = np.zeros((n, 3)); mid[:st.nc] = st.w.c; P.add("mid", np.round(mid/SC*32767), "<i2"); out["path"] = dict(P.done(), n=n, rows=[N[1]+1, N[2]+1, N[3]+1], fps=FPS)
    col = lambda l: [float(x) for x in np.array(LAMPC[l["kind"]])/39.5*.5]
    out["fires"] = [dict(p=e["p"], sz=[e["sz"].get(q, 0) for q in (0, 1, 2, 3)], born=e["born"], die=e.get("die"), cards=e["cards"], lamp=e.get("lamp", 0) if e.get("soot") else -1) for e in st.F]; out["torch"] = [dict(p=e["p"], card=e["card"], die=e["die"]) for e in st.torch]; out["lamps"] = [dict(p=l["p"], c=col(l), e=l["e"], fire=int(l["kind"] == "fire"), die=l["die"]) for l in st.lamp]; out["firelamp"] = [float(x) for x in np.array(LAMPC["fire"])/39.5*.5]
    out["plumes"] = [dict(x=e["x"], y=e["y"], z=e["z"], n=e["n"], seed=e["seed"], gl=e["gl"], born=e["born"], die=e["die"], by=[e["by"].get(q) for q in (0, 1, 2, 3)]) for e in st.plumes]; out["dust"] = [[], st.D[1], st.D[2], st.D[3]]; out["shade"] = fall6.SHADE[st.k3]; out["coat"] = list(COAT[st.k3]); out["coatk"], out["glowk"], out["burnt"] = COATK, GLOWK, BURNT
    out["movers"] = [{k: v for k, v in m.items() if k not in ("groups", "only")} for m in st.mv]; out["stop"] = st.stop; out["stones"] = [int(st.stone0), int(st.nstone)]; out["gone"] = [int(k) for k in np.where(st.gone)[0]]; out["gao"] = [X6.png(g) for g in gao]; tris, top, share = [], [], []
    sh = Show(st)
    for q in range(4):
        ts = {k: 60. for k in range(1, q+1)}; o = snap(sh.put(ts, 0.), 480, 1); pid = o["pid"]; on = pid >= 0; share.append(round(float((np.isin(pid, [i for i, c in enumerate(st.pieces) if c[0] in OWN]) & on).sum()/on.sum()*100))); T_, _, v, _ = st.at(max(q, 1), N[q] if q else 0); w_ = v; tris.append(int(trim.visible2(T_[w_]).sum())); top.append(round(float(T_[w_][..., 2].max()), 1))
    out.update(f=f, scale=SC, uv=US, mats=XW.MATS[:], share=share, tris=tris, top=top); assert len(XW.MATS) <= 128, len(XW.MATS); fn = OUT + f"story_{f}.json"; json.dump(rnd(out, 5), open(fn, "w"), separators=(",", ":")); print(f, "still", nt, "moving", nm, "cloth", nc, "of", st.n, "tracks", n, "rows", H, "materials", len(XW.MATS), "at rest", tris, "share", share, round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(out[k]["data"])/1e6, 2) for k in ("still", "move", "cloth", "path") if k in out}, round(time.time()-t0, 1), "s", flush=True)
if __name__ == "__main__":
    for f in sys.argv[1].split(","): export(f)
