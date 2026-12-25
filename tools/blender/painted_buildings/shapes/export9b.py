"""The breakdown and the building work of every fortress for the review page, in the painted look."""
from export9 import *
import export9 as X, importlib
from show7 import *
import show7, move7, fall6, show8
from export7 import seen_ever as seen_story
import export8 as E8
show8.S8 = "<work>/data/build/x_"; show7.MV = "<work>/data/move/x_"
OUT = X.OUT; G16 = lambda a: np.round(a*255).clip(0, 255)
def rested(st):
    """Where every track sits when it is first there."""
    nt = st.L[1].shape[1]; B = np.zeros((nt, 3)); have = np.zeros(nt, bool)
    for q in (1, 2, 3): on = st.S[q] > .02; i = on.argmax(0); k = on.any(0) & ~have; B[k] = st.L[q][i[k], np.flatnonzero(k)]; have |= k
    return B
def rows_for(m, f):
    """Rows of a cut-up model: its own for what is new, the standing building's for all the rest."""
    R = rows_of(m, int(f[-1])); k = np.flatnonzero(m.to >= 0); R.take(k, origin_rows(f), m.to[k]); q = np.flatnonzero((m.to < 0) & (m.tob >= 0))
    if len(q): R.take(q, origin_rows("site1"), m.tob[q])
    b = np.flatnonzero((m.to >= 0) & (m.tob >= 0))
    if len(b): A, C = origin_rows("site1").col[m.tob[b]] @ LUMA, R.col[b] @ LUMA; R.was[b] = np.where(C > 1e-5, A/np.maximum(C, 1e-5), 1.)
    return R
def head(f): X.MATS.clear(); X._R.clear(); return time.time()
def story(f):
    t0 = head(f); st = Story(f); ao, so, gao, vi = bake(st); vis = seen_story(st); off = np.cumsum([0] + [len(b[0]) for b in st.blocks]); out = {}; cb = getattr(st, "cb", -1); B = rested(st); sh = Show(st, "Blue"); sh.player = "Blue"; T = np.concatenate([b[0] for b in st.blocks]); Nn = np.concatenate([b[1] for b in st.blocks]); G_ = np.asarray(st.G); T0 = T + np.where((G_ >= 0)[:, None, None], B[np.maximum(G_, 0)][:, None], 0); m = Mover(sh, T0, Nn, X.BASE, sh.WM, origin=X.ALIAS.get(f, f)); R = rows_for(m, f); mv = st.pm[st.P] + 1; blk = np.concatenate([np.full(len(b[0]), i) for i, b in enumerate(st.blocks)]); print(f, st.n, "triangles", len(st.pieces), "pieces, not matched", m.lost, round(time.time()-t0, 1), "s", flush=True)
    def one(k, tri=(), more=()):
        ix = np.where(k & vis & ~m.hide)[0]; P = XW.Pack(); n = shapes(P, T[ix], Nn[ix], st.U[ix], st.P[ix], R, m.G[ix], m.cls.reshape(-1, 3)[ix], corner=[("y", G16(ao[ix]), "u1", False), ("z", np.concatenate([G16(so[ix][..., 1:]), np.repeat(np.repeat(mv[ix][:, None, None], 3, 1), 1, 2)], 2), "u1", False)] + [(a, d[ix - off[cb]], q, g) for a, d, q, g in more], tri=[(a, d[ix], q, g) for a, d, q, g in tri]); return dict(P.done(), tris=n)
    out["still"] = one(blk == 0); out["move"] = one((blk != 0) & (blk != cb), tri=[("x", G_, "<i4", True)])
    if cb >= 0: q16 = lambda a: np.round(a/SC*32767).clip(-32767, 32767); out["cloth"] = one(blk == cb, tri=[("x", G_, "<i4", True)], more=[("abc"[q-1], q16(st.cl["q"][q]), "<i2", True) for q in (1, 2, 3)] + [("def"[q-1], np.round(st.cl["n"][q]*127), "i1", False) for q in (1, 2, 3)])
    # tracks: one row per picture, the three stretches after each other
    n = st.L[1].shape[1]; A = np.concatenate([st.L[q] for q in (1, 2, 3)]); Bq = np.concatenate([st.Q[q] for q in (1, 2, 3)]).copy(); C = np.concatenate([st.S[q] for q in (1, 2, 3)]); H = len(A); M1 = np.zeros((H, n, 2)); r = 0
    for q in (1, 2, 3):
        for i in range(N[q]+1): a, b = st.mix(q, i); M1[r, :st.nc, 0], M1[r, :st.nc, 1] = a, b; r += 1
    for i in range(1, H): sg = np.sign((Bq[i]*Bq[i-1]).sum(1)); Bq[i] *= np.where(sg == 0, 1, sg)[:, None]
    P = XW.Pack(); P.add("loc", np.round(A/SC*32767).clip(-32767, 32767).transpose(1, 0, 2).reshape(-1, 3), "<i2", True); P.add("quat", np.round(Bq*32767).transpose(1, 0, 2).reshape(-1, 4), "<i2", True); P.add("size", np.round(C*255).clip(0, 255).T.reshape(-1, 1), "u1", True); P.add("mix", np.round(M1*255).transpose(1, 0, 2).reshape(-1, 2), "u1", True); P.add("mid", np.round(B/SC*32767), "<i2"); out["path"] = dict(P.done(), n=n, rows=[N[1]+1, N[2]+1, N[3]+1], fps=FPS)
    col = lambda l: [float(x) for x in np.array(LAMPC[l["kind"]])/39.5*.5]
    out["fires"] = [dict(p=e["p"], sz=[e["sz"].get(q, 0) for q in (0, 1, 2, 3)], born=e["born"], die=e.get("die"), cards=e["cards"], lamp=e.get("lamp", 0) if e.get("soot") else -1) for e in st.F]; out["torch"] = [dict(p=e["p"], card=e["card"], die=e["die"]) for e in st.torch]; out["lamps"] = [dict(p=l["p"], c=col(l), e=l["e"], fire=int(l["kind"] == "fire"), die=l["die"]) for l in st.lamp]; out["firelamp"] = [float(x) for x in np.array(LAMPC["fire"])/39.5*.5]
    out["plumes"] = [dict(x=e["x"], y=e["y"], z=e["z"], n=e["n"], seed=e["seed"], gl=e["gl"], born=e["born"], die=e["die"], by=[e["by"].get(q) for q in (0, 1, 2, 3)]) for e in st.plumes]; out["dust"] = [[], st.D[1], st.D[2], st.D[3]]; out["shade"] = fall6.SHADE[st.k3]; out["coat"] = list(COAT[st.k3]); out["coatk"], out["glowk"], out["burnt"] = COATK, move7.GLOWK, BURNT
    out["movers"] = [{k: v for k, v in e.items() if k not in ("groups", "only")} for e in st.mv]; out["stop"] = st.stop; out["stones"] = [int(st.stone0), int(st.nstone)]; out["gone"] = [int(k) for k in np.where(st.gone)[0]]; out["gao"] = [png(g) for g in gao]; tris, top, share = [], [], []; ownp = [i for i, p in enumerate(st.pieces) if p[0] in OWNM]; T1, _, v, _ = st.at(1, 0); out["ring"] = ring(T1[v])
    for q in range(4):
        T_, N_, v, _ = st.at(max(q, 1), N[q] if q else 0); tris.append(int(trim.visible2(T_[v]).sum())); top.append(round(float(T_[v][..., 2].max()), 1)); T_ = T_.copy(); T_[~v] = (0, 0, -60); m.pose(T_, N_); P_ = plate("dry"); p = m.frame(P_.cam.copy(), P_.tv, 960, 540, (0, 0, 960, 540), 1)["pid"]; share.append(round(float(np.isin(p[p >= 0], ownp).mean()*100)))
    out.update(f=f, scale=SC, uv=US, mats=X.MATS[:], rows=R.pack(), share=share, tris=tris, top=top, topz=max(3.5, m.top*.9)); assert len(X.MATS) <= 255; fn = OUT + f"story_{f}.json"; json.dump(rnd(out, 5), open(fn, "w"), separators=(",", ":")); print(f, "still", out["still"]["tris"], "moving", out["move"]["tris"], "cloth", out.get("cloth", {}).get("tris"), "tracks", n, "stuffs", len(X.MATS), "at rest", tris, "top", top, "share", share, round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(out[k]["data"])/1e6, 2) for k in ("still", "move", "cloth", "path", "rows") if k in out}, round(time.time()-t0, 1), "s", flush=True)
def build(f, made=None):
    t0 = head(f); s = (made or E8.site)(f); sh = show8.Show8(s, quick=False); sh.player = "Blue"; vis = E8.seen_ever(sh); sh.put(1., 0., 0.); sh.last = 0.; sh.mt[:] = 0; m = Mover(sh, sh.RT, sh.RN, X.BASE, sh.WM, origin=X.ALIAS.get(f, f), cut_from=[(*p[:3], p[7] if len(p) > 7 else p[3], p[4]) for p in s.pieces], before=None if f in X.ALIAS else "site1"); R = rows_for(m, f); ix = np.where(vis & ~m.hide)[0]; mv = sh.pm[sh.P] + 1; print(f, sh.n, "triangles", len(s.pieces), "pieces, not matched", m.lost, round(time.time()-t0, 1), "s", flush=True)
    P = XW.Pack(); y = np.stack([G16(sh.AO0[ix]), G16(sh.AO1[ix]), np.repeat(mv[ix][:, None], 3, 1)], 2); nt = shapes(P, sh.RT[ix], sh.RN[ix], sh.UV[ix], sh.P[ix], R, m.G[ix], m.cls.reshape(-1, 3)[ix], corner=[("y", y, "u1", False)])
    col = lambda k: [float(x) for x in np.array(LAMPC[k])/39.5*.5]; out = dict(f=f, scale=SC, uv=US, T=s.T_, mesh=dict(P.done(), tris=nt), tab=E8.table(s), bones=E8.frames(s), magic=list(s.magic), wave=list(s.wave), shade=fall6.SHADE[s.k3], coat=list(COAT[s.k3]), rows=R.pack(), topz=[max(3.5, m.top0*.9), max(3.5, m.top1*.9)])
    out["movers"] = [{k: v for k, v in e.items() if k not in ("groups", "only")} for e in s.meta["movers"]]; out["dust"] = [[*d[:8], round(d[8], 4), *d[9:]] for d in s.dust]; out["sparks"] = [list(x) for x in s.sparks]; out["fx"] = [[*q["p"], q["w"], q["h"], q["f"], q["m"], q["g"]] for q in s.meta["fx"]]; out["lamps"] = [[x, y_, z, *[c*w for c in col(k)], 5 + w/60, .10*math.hypot(x, y_-.45), w] for x, y_, z, k, w in s.meta["lamps"]]
    VS = np.linspace(0, 1.1, 111); out["fires"] = [dict(xy=list(w["xy"]), W=w["W"], c=col("fire"), z=[round(w["z"](v), 3) for v in VS], k=[round(w["size"](v), 3) for v in VS]) for w in s.work_fire]; out["lights"] = [[*p, *[c*w for c in col(k)], 5 + w/60, a, b, w] for p, k, w, a, b in s.work_light]; out["gao"] = [png(sh.G[show8.SNAPS[0]]), png(sh.G[show8.SNAPS[-1]])]; out["mats"] = X.MATS[:]; assert len(X.MATS) <= 255; T1, _, on, _ = sh.pose(1.); out["ring"] = ring(T1[on])
    fn = OUT + f"build_{f}.json"; json.dump(rnd(out, 5), open(fn, "w"), separators=(",", ":")); print(f, nt, "triangles of", sh.n, "pieces", s.tab.n, "bones", len(s.bones), "stuffs", len(X.MATS), "dust", len(s.dust), round(os.path.getsize(fn)/1e6, 2), "MB", {k: round(len(out[k]["data"])/1e6, 2) for k in ("mesh", "tab", "bones", "rows") if out[k]}, round(time.time()-t0, 1), "s", flush=True)
