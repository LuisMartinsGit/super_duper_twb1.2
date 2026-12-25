"""Pictures of the building work at any progress."""
from plan8 import *
from dress6 import *
import old6, look6, decal6
from look6 import save
S8 = "<work>/data/build/"
def corners_ao(T, N_, r=(40, 20), pick=None):
    """Contact shade once per corner that is shared. pick: only these triangles are asked for, all of them give shade."""
    LIB.build(len(T), pf(f32(T))); Tp, Np = (T, N_) if pick is None else (T[pick], N_[pick]); v, n = Tp.reshape(-1, 3), Np.reshape(-1, 3); key = np.round(np.concatenate([v*200, n*4], 1)).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); c = np.repeat(Tp.mean(1), 3, 0) - v; m = len(first); cnt = np.bincount(inv, minlength=m); off = np.stack([np.bincount(inv, c[:, k], m) for k in range(3)], 1)/cnt[:, None]; q, nn = f32(v[first] + off*.08 + n[first]*.004), f32(n[first]); a = np.empty(m, np.float32); b = a.copy(); LIB.ao(m, pf(q), pf(nn), r[0], ctypes.c_float(2.2), pf(a)); LIB.ao(m, pf(q), pf(nn), r[1], ctypes.c_float(.45), pf(b)); return (np.clip(a, 0, 1)**1.15*(.55 + .45*np.clip(b, 0, 1)))[inv].reshape(-1, 3)
def contact(T): LIB.build(len(T), pf(f32(T))); g = np.empty(65536, np.float32); LIB.groundao(64, ctypes.c_float(3.0), pf(g), F0, F0, F0); return cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)
SNAPS = (.0, .06, .12, .20, .28, .36, .44, .52, .60, .68, .76, .84, .92, 1.0)
class Show8(Real6):
    """The site drawn by the plain renderer. quick: no contact shade that follows the work, only an even one."""
    def __init__(s, site, player="Blue", quick=True):
        s.site = site; T, N_, U, P = sub3(site.T, site.N, site.U, site.P); s.RT, s.RN = T, N_; s.f, s.L, s.pc = site.f, int(site.f[-1]), [tuple(p[:5]) for p in site.pieces]; s.meta = dict(lamps=[], fx=[], smoke=[], coat=(0, COAT[site.k3]), glow=None); late = getattr(site, "late", None); s.nl = len(late["T"]) if late else 0
        if late: s.RT, s.RN, U, P = np.concatenate([T, late["T"]]), np.concatenate([N_, late["N"]]), np.concatenate([U, late["U"]]), np.concatenate([P, late["P"]])
        s.UV, s.P, s.n = f32(U), i32(P), len(P); s.quick = quick; s.bake(); s.SO0 = np.zeros((s.n, 3), np.float32)
        if late: s.AO0, s.AO1 = s.AO0.copy(), s.AO1.copy(); s.AO0[-s.nl:] = s.AO1[-s.nl:] = late["ao"]; s.SO0[-s.nl:] = late["so"]
        s.top = 0.; s.wear(player); s.EM1, s.TI1 = s.EM.copy(), s.TI.copy();
        if late: a, b = site.old_glow; ke, ka = s.dying(.2); ke[:a] = 1; ka[:a] = 1; s.EM1 *= ke[s.P][:, None]; s.TI1 *= ka[s.P][:, None]
        s.Z = None; s.WM = f32(np.array([wmat(p[0]) for p in s.pc])[s.P]); s.kind = "clear"; s.extra = []; s.mt = np.zeros(len(site.meta["movers"]))
        of = np.full(len(site.pieces), -1)
        for i, p in enumerate(site.pieces): of[i] = next((k for k, m in enumerate(site.meta["movers"]) if p[2] in m["groups"] and (not m.get("only") or p[1] in m["only"])), -1)
        s.pm = of; s.bm = [(k, np.where(of[s.P] == k)[0]) for k in np.unique(of[of >= 0])]
    def pose(s, V, clock=None):
        T, N_ = s.RT, s.RN
        if clock is not None and np.any(clock):
            T, N_ = T.copy(), N_.copy()
            from move7 import mover, axang
            for k, x in s.bm: m = s.site.meta["movers"][k]; a, dz = mover(m, clock[k]); c = np.array(m["pivot"]); q = np.repeat(axang(m["axis"], a)[None], 3*len(x), 0); T[x] = qrot(q, (T[x]-c).reshape(-1, 3)).reshape(-1, 3, 3) + c + (0, 0, dz); N_[x] = qrot(q, N_[x].reshape(-1, 3)).reshape(-1, 3, 3)
        S, Q, O, Z, on, gl = s.site.tab.frames(V, s.site.bones); k = np.repeat(s.P, 3); v = T.reshape(-1, 3) - s.site.tab.c[k]; x = qrot(Q[k], v*S[k]*np.stack([0*Z[k]+1, 0*Z[k]+1, Z[k]], 1)) + O[k]; n = qrot(Q[k], N_.reshape(-1, 3)); return x.reshape(-1, 3, 3), n.reshape(-1, 3, 3), on[s.P], gl[s.P]
    def bake(s):
        fn = S8 + s.site.f + "_shade.npz"; s.AO0 = s.AO1 = None
        if s.quick: s.AO1 = np.full((s.n, 3), .82, np.float32); s.AO0 = s.AO1; s.settle = np.zeros(s.n); s.G = {0.: np.ones((256, 256), np.float32), 1.: np.ones((256, 256), np.float32)}; return
        fn = fn.replace("_shade", "_shade_r") if s.nl else fn; key = np.array([s.n, float(np.abs(s.RT).sum()), float(s.site.tab.t0.sum()), float(s.site.tab.d.sum())])
        if os.path.exists(fn):
            z = np.load(fn)
            if np.allclose(z["key"], key): s.AO0, s.AO1, s.settle = z["a0"], z["a1"], z["settle"]; s.G = {float(v): g for v, g in zip(SNAPS, z["g"])}; return
        a0 = np.full((s.n, 3), -1., np.float32); end = (s.site.tab.t0 + s.site.tab.d)[s.P]; s.settle = end; g = []; last = -9.
        for v in SNAPS:
            T, N_, on, _ = s.pose(min(v, .9999)); ix = np.where(on)[0]; new = (end[ix] <= v) & (a0[ix, 0] < 0); g.append(contact(T[ix]))
            if new.any(): a0[ix[new]] = corners_ao(T[ix], N_[ix], (24, 12), new)
        T, N_, on, _ = s.pose(1.); ix = np.where(on)[0]; a1 = a0.copy(); a1[ix] = corners_ao(T[ix], N_[ix]); a0 = np.where(a0 < 0, np.where(a1 < 0, .8, a1), a0); a1 = np.where(a1 < 0, a0, a1); s.AO0, s.AO1 = a0, a1; s.G = {float(v): x for v, x in zip(SNAPS, g)}; np.savez(fn, key=key, a0=a0, a1=a1, settle=end, g=np.array(g))
    def put(s, V, t=0., after=0.):
        """progress V, running time t, and how long ago the work was finished (its fires and lamps come up then)."""
        s.clockwork(t, after); V0 = V; V = V + after/s.site.T_; T, N_, on, gl = s.pose(V, s.mt); T[~on] = (0, 0, -60); k = es(0, .16, V - s.settle)[:, None]; s.T, s.N, s.T0 = f32(T), f32(N_), f32(T); s.AO = f32(s.AO0*(1-k) + s.AO1*k); s.SO = f32(s.SO0); vs = sorted(s.G); i = min(max(int(np.searchsorted(vs, V)) - 1, 0), len(vs)-2); w = float(np.clip((V-vs[i])/(vs[i+1]-vs[i]), 0, 1)); s.GAO = f32(s.G[vs[i]]*(1-w) + s.G[vs[i+1]]*w)
        V = V0; lit = s.site.glow(V, after); em = s.EM1*lit[s.P][:, None] if lit is not None else s.EM1; gold = np.array(s.site.magic if hasattr(s.site, "magic") else (0, 0, 0)); s.EM, s.TI = f32(em + gl[:, None]*gold), s.TI1; s.Z = None; s.kind = "clear"; s.meta.update(coat=(.62*(1 - float(es(0, .06, V0))) if s.nl else 0., COAT[s.site.k3]), fx=s.site.flames(V, t, after)); s.lamps = f32([[x, y, z_, *(np.array(LAMPC[g])*w_/39.5*.5), 5.0 + w_/60] for x, y, z_, g, w_ in s.site.lamps(V, after)] or [[0, 0, -99, 0, 0, 0, 1]]); s.extra = s.site.clouds(V, t); return s
    def clockwork(s, t, after): dt = max(0., t - getattr(s, "last", 0.)); s.last = t; s.mt += dt*float(es(.2, 1.6, after))
def snap8(sh, V, W, ns=2, weather="clear", az=-45, view=None, t=0., after=0., pitch=47):
    from show7 import VIEW
    z, fov = view or VIEW[sh.f]; sh.put(V, t, after); a, h = decal6.load(f"Fortress_ground_{look6.LOOK[sh.f[:2]]}_{weather}"); b, _ = decal6.load(f"Fortress_ground_ruin_{weather}"); k = float(es(.02, .5, V)); d = b*(1-k) + a*k
    if sh.nl: b, _ = decal6.load("Fortress_ground_burnt"); q = .85*(1 - float(es(0, .30, V))); ba = b[..., 3:]*q; ca = a[..., 3:]*(1-ba); A = ba+ca; d = np.concatenate([(b[..., :3]*ba + a[..., :3]*ca)/np.maximum(A, 1e-4), A], 2)
    return shot6(sh, W, W, z, fov, az, 37.5, ns, None, pitch, 0, 0, weather=weather, decal=(d.astype(np.float32), h), extra=sh.extra)
def strip(sh, Vs, W, out, cols=4, **k):
    r = [snap8(sh, min(v, 1.), W, t=v*20, after=max(0, v-1)*20, **k)["img"] for v in Vs]; r += [np.zeros_like(r[0])]*((-len(r)) % cols); save(out, np.concatenate([np.concatenate(r[j:j+cols], 1) for j in range(0, len(r), cols)], 0))
