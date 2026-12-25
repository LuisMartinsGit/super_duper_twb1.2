"""Step 2: the value plan for every material and culture, and the pictures that show it in the game's own light."""
import json, math, ctypes, sys, os, time
import numpy as np, cv2
import ingame as G
GEO = "<work>/data/geo/"; S2 = "<work>/out/s2/"; os.makedirs(S2, exist_ok=True); UP = "<project>/Assets/"
LIB = ctypes.CDLL("<work>/shapes/paint.so"); f32 = lambda a: np.ascontiguousarray(a, np.float32); i32 = lambda a: np.ascontiguousarray(a, np.int32); PF, PI = ctypes.POINTER(ctypes.c_float), ctypes.POINTER(ctypes.c_int); pf = lambda a: a.ctypes.data_as(PF); pi_ = lambda a: a.ctypes.data_as(PI)
class Sc(ctypes.Structure): _fields_ = [(n, PF) for n in ("T", "N", "V", "H", "K", "TI", "EM", "BA", "WE")] + [("DF", PI), ("OF", PF), ("br", PF), ("bs", ctypes.c_int), ("btile", ctypes.c_float), ("gt", PF), ("gs", ctypes.c_int), ("gtile", ctypes.c_float), ("gm", PF), ("lamps", PF), ("nl", ctypes.c_int), ("eh", ctypes.c_float), ("el", ctypes.c_float), ("sun", ctypes.c_float*3), ("sc", ctypes.c_float*3), ("shadow", ctypes.c_float), ("sky", ctypes.c_float*3), ("equ", ctypes.c_float*3), ("gnd", ctypes.c_float*3), ("mode", ctypes.c_int), ("gV", ctypes.c_float), ("RI", PI), ("RP", PF)]
sst = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1))
# ── the plan: lightness at a piece's foot and at its top (0 black .. 100 white), brush strength, how strongly worn edges catch the light
P0 = dict(mega=(35, 57, .11, .85), megadark=(20, 25, .04, 0), man=(46, 60, .05, .5), dark=(13, 17, .03, 0), wood=(27, 40, .10, .8), iron=(11, 19, .05, 1.2), metal=(36, 47, .06, .9), glow=(60, 60, .02, 0))
PLAN = dict(
    site={}, men={}, age0=dict(thatch=(47, 64, .12, .25), canvas=(60, 74, .07, .5), cloth=(34, 46, .07, .5), board=(26, 37, .10, .8), hide=(46, 58, .08, .5), stone=(32, 42, .08, .7), trim=(44, 56, .07, .8), prop=(30, 42, .08, .7)),
    al=dict(wall=(78, 91, .05, .7), lime=(58, 74, .06, .8), merlon=(66, 78, .05, .7), trim=(68, 80, .05, .8), stone=(42, 54, .07, .4), brass=(50, 70, .05, 1.2), plate=(25, 37, .08, 1.2), silver=(64, 78, .05, .9), roof=(20, 28, .07, 1.0), wood=(17, 24, .06, .7)),
    ru=dict(adobe=(54, 71, .06, .9), sand=(62, 80, .06, .9), trim=(44, 57, .07, .9), silk=(19, 29, .08, .55), silk2=(72, 86, .06, .5), silver=(56, 76, .06, 1.0), leaf=(27, 42, .12, .5), rug=(25, 33, .08, .6), floor=(54, 61, .06, .3), board=(25, 36, .10, .8), wood=(24, 34, .08, .8)),
    fe=dict(drock=(27, 40, .085, .85), dtim=(30, 44, .10, .80), iron=(15, 25, .05, 1.3), metal=(34, 46, .06, .9), hide=(44, 57, .09, .5), slate=(19, 28, .08, 1.0)))
# ── glows: linear HDR colour as in the game's emissive ladder. "big" is the one brightest thing of a level
E = dict(a_big=(.34, .78, 2.00), a_mid=(.14, .47, 1.75), a_low=(.05, .27, 1.15), a_dim=(.022, .105, .46), a_faint=(.009, .043, .20), s_big=(2.5, 1.42, .22), s_mid=(1.45, .74, .09), s_low=(.80, .36, .035), s_dim=(.40, .175, .018), b_vat=(.70, .022, .014), b_hot=(2.0, .20, .075), b_low=(.40, .010, .007), f_big=(3.0, .80, .13), f_mid=(2.2, .50, .075), f_ember=(1.25, .17, .022), f_low=(1.7, .27, .035), white=(.9, .9, .9))
LAMPC = dict(aether=(.10, .32, 1.0), sun=(1.0, .50, .10), blood=(1.0, .035, .02), hot=(1.0, .06, .03), fire=(1.0, .26, .05), glow=(1, .8, .5))
NAMED = {"merlon", "player"}
def glow_rank(st, L, mat, name, grp, b):
    z = (b[2]+b[5])/2; tall = b[5]-b[2]
    if mat == "aether":
        if name in ("crystal", "core crystal"): return "a_big" if grp in ("Core", "L2 Core", "L3 Core") else "a_low"
        if name in ("arrow slit light", "gallery light"): return ("a_faint", "a_dim", "a_dim")[L-1]                  # rooms: warm lamp light
        return "a_mid" if name in ("aether sleeve", "gun coil", "gun eye", "ward stone") and L > 1 else "a_low"
    if mat == "sun" and name in ("lit window", "sun screen"): return "s_dim"
    if mat == "sun": return "s_big" if (name == "sun-stone" and grp == ("Terrace", "Terrace", "L3 Sun beacon")[L-1]) else "s_mid" if "Ring" in grp or "Rising" in grp or name in ("sun-stone", "sun well") else "s_low"
    if mat == "hot": return "b_hot"
    if mat == "blood": return "b_vat" if name in ("boiling blood", "bubble", "surface") else "b_low"
    if mat == "fire":
        return "f_big" if grp in ("Hearth", "L2 Hearth", "L3 Hearth") else "f_ember" if name == "coals" else "f_low"
    return "white"
def subdivide(T, N, H, K, P, lim=1.15):
    """Cut long triangles so that shading painted at the corners stays believable."""
    for _ in range(7):
        e = np.stack([np.linalg.norm(T[:, 2]-T[:, 1], axis=1), np.linalg.norm(T[:, 0]-T[:, 2], axis=1), np.linalg.norm(T[:, 1]-T[:, 0], axis=1)], 1); w = e.max(1) > lim
        if not w.any(): break
        t, n, k, p, j = T[w], N[w], K[w], P[w], e[w].argmax(1); r = np.arange(len(t)); a, b, c = (j+1) % 3, (j+2) % 3, j; m = (t[r, a]+t[r, b])/2; nm = n[r, a]+n[r, b]; nm /= np.maximum(np.linalg.norm(nm, axis=1, keepdims=True), 1e-9)
        t1 = np.stack([t[r, c], t[r, a], m], 1); n1 = np.stack([n[r, c], n[r, a], nm], 1); k1 = np.stack([k[r, c], np.zeros(len(t)), k[r, b]], 1); t2 = np.stack([t[r, c], m, t[r, b]], 1); n2 = np.stack([n[r, c], nm, n[r, b]], 1); k2 = np.stack([k[r, c], k[r, a], np.zeros(len(t))], 1)
        T, N, K, P = np.concatenate([T[~w], t1, t2]), np.concatenate([N[~w], n1, n2]), np.concatenate([K[~w], k1, k2]).astype(np.float32), np.concatenate([P[~w], p, p])
    A = np.linalg.norm(np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]), axis=1); L_ = np.stack([np.linalg.norm(T[:, 2]-T[:, 1], axis=1), np.linalg.norm(T[:, 0]-T[:, 2], axis=1), np.linalg.norm(T[:, 1]-T[:, 0], axis=1)], 1); return T, N, A[:, None]/np.maximum(L_, 1e-6), K, P
def brush(S=1024, seed=3):
    fn = "<work>/data/brush.npy"
    if os.path.exists(fn): return np.load(fn)
    R = np.random.default_rng(seed); out = []
    for ln, wd, n, sd in ((92, 25, 5200, .17), (54, 8, 17000, .17)):
        d = np.full((S, S), .5, np.float32); q = f32(np.stack([R.uniform(0, S, n), R.uniform(0, S, n), R.normal(0, .17, n), ln*R.uniform(.6, 1.4, n), wd*R.uniform(.6, 1.4, n), np.clip(R.normal(.5, sd, n), .05, .95), np.full(n, .88)], 1)); LIB.strokes(n, pf(q), S, pf(d), seed); d = (d - d.mean())/d.std()*.16 + .5; out.append(d)
    b = f32(np.stack(out)); np.save(fn, b); return b
BR = brush()
LIQ = [(.16, .004, .003), (.55, .014, .009), (1.35, .08, .035), (2.6, .34, .11), (3.2, .75, .22)]          # glowing blood, from clot to heart
class State:
    def __init__(s, st, L, k="A", plan=None, variant=None, lim=1.15):
        z = np.load(GEO + f"{k}_{st}{L}.npz"); s.meta = json.load(open(GEO + f"{k}_{st}{L}.json")); s.st, s.L = st, L; s.pc = s.meta["pieces"]; s.T, s.N, s.H, s.K, s.P = subdivide(z["T"], z["N"], None, z["K"], z["P"], lim); s.T, s.N, s.H, s.K, s.P = f32(s.T), f32(s.N), f32(s.H), f32(s.K), i32(s.P); s.n = len(s.T); LIB.build(s.n, pf(s.T)); s.top = max(b[3][5] for b in s.pc)
        fn = GEO + f"ao_{k}_{st}{L}{'' if lim == 1.15 else '_w'}.npy"
        if os.path.exists(fn) and len(np.load(fn, mmap_mode="r")) == s.n: s.AO = np.load(fn)
        else:
            c = s.T.mean(1, keepdims=True); q = f32((s.T + (c - s.T)*.10).reshape(-1, 3)); nn = f32(s.N.reshape(-1, 3)); a = np.empty(len(q), np.float32); LIB.ao(len(q), pf(q), pf(nn), 64, ctypes.c_float(1.7), pf(a))
            key = np.round(np.concatenate([s.T.reshape(-1, 3)*200, nn*4], 1)).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); a = (np.bincount(inv, a)/np.bincount(inv))[inv]; s.AO = f32(a.reshape(-1, 3)); np.save(fn, s.AO)
        s.paint(plan or PLAN, variant)
    def paint(s, plan, variant=None):
        tb = {**P0, **plan[s.st]}; m = len(s.pc); lo, hi, ba, ek, we, z0, z1, em = np.zeros(m), np.zeros(m), np.zeros(m), np.zeros(m), np.zeros(m), np.zeros(m), np.zeros(m), np.zeros((m, 3)); s.cls = []; hsh = lambda b, k=0: (math.sin(b[0]*12.9898 + b[1]*78.233 + b[2]*37.719 + (b[3]-b[0])*9.17 + (b[4]-b[1])*4.33 + k*3.71)*43758.5453) % 1; s.tone = np.zeros(m); H = s.top
        for i, (mt, nm, gp, b, sm) in enumerate(s.pc):
            z0[i], z1[i] = b[2], b[5]
            win = mt == "dark" and s.st == "al" and nm.startswith("window")                          # the rotunda lights up once the engine is wound
            if win or mt in ("aether", "sun", "blood", "hot", "fire", "glow"):
                g = ("a_dim" if s.L > 1 else "a_faint") if win else glow_rank(s.st, s.L, mt, nm, gp, b) if mt != "glow" else "f_low"; em[i] = E[g]; lo[i], hi[i], ba[i], ek[i] = (.44, .58, .05, .5) if nm in ("crystal", "core crystal", "ward stone", "sun-stone", "flame", "tower sun") else (.50, .50, .05, 0); s.cls.append(g)
            else:
                q = (tb.get(nm) if nm in NAMED else None) or tb.get(mt) or (40, 50, .06, .7); lo[i], hi[i], ba[i], ek[i] = q[0]/100, q[1]/100, q[2], q[3]
                f = 1.0
                if mt == "mega": f = .95 + .10*hsh(b); f *= .90 if "floor" in gp or nm in ("floor slab", "stump", "sunken slab") else 1.04 if "beam" in nm else 1
                if nm in ("dome", "temple roof"): lo[i], hi[i] = (.82, .91) if s.L == 1 else (.68, .78)          # the top of the level stays the lightest thing
                if nm == "recess": lo[i], hi[i] = .48, .58
                if nm in ("ring", "turbine hoop", "turbine hub", "coil", "rope", "riveted band", "hem rope", "bar", "inner hoop", "load ring"): ek[i] *= .3
                lo[i] *= f; hi[i] *= f; s.cls.append(mt)
            d = sorted([b[3]-b[0], b[4]-b[1], b[5]-b[2]]); we[i] = .016 + .050*min(1, d[1]/1.1)
        s.lo, s.hi = lo, hi; p = s.P; nt = s.N; z = s.T[:, :, 2]; gl = em[p].sum(1) > 0
        h = np.clip((z - z0[p][:, None])/np.maximum(z1[p]-z0[p], .35)[:, None], 0, 1); V = lo[p][:, None] + (hi[p]-lo[p])[:, None]*(h*h*(3-2*h)); nz = nt[:, :, 2]
        w = np.where(gl[:, None], 0, 1); V = V*(1 + w*(-.16 + .20*sst(0, 7.0, z) + .09*sst(max(6.2, .62*H), max(H, 9), z))) + w*np.where(nz > 0, .055*nz, .045*nz)*(.5+V)                        # dark foot, light head; tops catch the light
        cn = np.cross(s.T[:, 1]-s.T[:, 0], s.T[:, 2]-s.T[:, 0]); cn /= np.maximum(np.linalg.norm(cn, axis=1, keepdims=True), 1e-9); dd = np.round((cn*s.T[:, 0]).sum(1)*12); cn = np.round(cn*16); fj = (np.sin(cn[:, 0]*12.9898 + cn[:, 1]*78.233 + cn[:, 2]*37.719 + dd*4.581)*43758.5453) % 1; fj = (fj-.5)*3.2; fj = np.where(np.isin(p, [i for i, c in enumerate(s.pc) if c[0] in ("mega", "drock", "leaf")]), fj*.022, fj*.004); V = V + (fj[:, None]*w)
        cr = np.isin(p, [i for i, c in enumerate(s.pc) if c[1] in ("crystal", "core crystal", "ward stone", "sun-stone", "tower sun")]); fz = np.cross(s.T[:, 1]-s.T[:, 0], s.T[:, 2]-s.T[:, 0]); fz = fz[:, 2]/np.maximum(np.linalg.norm(fz, axis=1), 1e-9); V = V + (cr*(.13*fz - .05 + .034*fj/.5*.5))[:, None]                    # cut facets: each one a little different, the upper ones brighter
        slab = np.isin(p, [i for i, c in enumerate(s.pc) if c[0] == "mega" and c[1] in ("floor slab", "base", "sunken slab")])[:, None]; V = V + slab*np.where(nz > .6, .115, np.where(np.abs(nz) < .4, -.05, 0))      # sun-bleached rim over a dark side: a light and a dark line round the foot
        ao = np.clip(s.AO, 0, 1)**.85; aok = np.interp(hi, [.15, .45, .80, .90], [.64, .58, .42, .32])[p][:, None]; V = V*(1 - w*aok*(1-ao))
        fc = np.cross(s.T[:, 1]-s.T[:, 0], s.T[:, 2]-s.T[:, 0]); a = np.abs(fc); bx = np.array([[c[3][3]-c[3][0], c[3][4]-c[3][1], c[3][5]-c[3][2]] for c in s.pc])[p]; ax = a.argmax(1)
        sw = np.where(ax == 2, bx[:, 1] > bx[:, 0]*1.15, bx[:, 2] > np.where(ax == 0, bx[:, 1], bx[:, 0])*1.05).astype(np.int32); s.DF = i32(sw); s.OF = f32(np.array([[hsh(c[3], 1)*3, hsh(c[3], 2)*3] for c in s.pc])[p]); s.V = f32(V); s.BA = f32(ba[p]); s.WE = f32(we[p]); s.K2 = f32(s.K*ek[p][:, None]); s.EM = f32(em[p]); s.liquid(); s.TI = np.ones((s.n, 3), np.float32); s.gl = gl
        s.lamps = f32([[x, y, z_, *(np.array(LAMPC[g])*w_/39.5*(.55 if g in ("blood", "hot", "fire") else .5)), 6.5 + w_/60] for x, y, z_, g, w_ in s.meta["lamps"]] or [[0, 0, -99, 0, 0, 0, 1]])
        area = np.linalg.norm(fc, axis=1)/2; s.pm = np.bincount(p, V.mean(1)*area, m)/np.maximum(np.bincount(p, area, m), 1e-9)                                   # painted mean per piece
    def liquid(s):
        """The vats: dark clots turning in glowing blood, hottest at the heart and where it runs to the spout."""
        for i, (mt, nm, gp, b, sm) in enumerate(s.pc):
            if nm not in ("boiling blood", "surface"): continue
            q = s.P == i; c = np.array([(b[0]+b[3])/2, (b[1]+b[4])/2]); R = (b[3]-b[0])/2; d = s.T[q][:, :, :2] - c; r = np.linalg.norm(d, axis=2)/R; a = np.arctan2(d[..., 1], d[..., 0]); sp = math.radians(225 if nm == "boiling blood" else 205)
            r = np.clip(r, 0, 1); w = a + 2.6*(1-r)**1.3; k = .5 + .5*np.sin(2*w + 1.1*np.sin(3*w + 4*r) + .8); k = k*(.55 + .45*np.sin(5*w - 7*r + 1.3*np.sin(9*r))**2); near = np.clip(np.cos(a - sp), 0, 1)**6*sst(.25, 1, r); heart = np.exp(-(r/.26)**2); h = np.clip(.16 + .62*k*(1-.35*r) + .55*heart + .55*near - .30*sst(.86, 1, r)*(1-near), 0, 1.15)
            hm = h.mean(1); ramp = lambda x, X, Y: np.stack([np.interp(x, X, [y[j] for y in Y]) for j in range(3)], 1); s.EM[q] = ramp(hm, [0, .35, .70, 1.0, 1.15], LIQ); s.V[q] = f32(.5 + (h - hm[:, None])*.35)
    def bare(s):
        """Painted lightness with no light on it: glows at the brightness they will have on screen."""
        k = np.array([dict(a_big=.95, a_mid=.80, a_low=.60, a_dim=.40, a_faint=.24, s_big=.93, s_mid=.82, s_low=.70, s_dim=.52, b_vat=.52, b_hot=.66, b_low=.38, f_big=.84, f_mid=.78, f_ember=.60, f_low=.70, white=.9).get(c, 0) for c in s.cls])[s.P][:, None]; s.V = f32(np.where(k > 0, k*(.86 + .28*(s.V-.44)/.14*.5), s.V)); lq = np.isin(s.P, [i for i, c in enumerate(s.pc) if c[1] in ("boiling blood", "surface")]); 
        if lq.any(): s.V[lq] = np.clip(G.lstar(G.l2s(G.grade_ldr(np.clip(G.neutral(s.EM[lq]), 0, 1))))[:, None]/100, .12, .8)
        return s
    def flat(s, tones):
        """The same model in a handful of flat tones, sorted by the planned value of each material."""
        t = np.array(tones)/100; v = (s.lo + s.hi)/2; g = np.array([c in E for c in s.cls]); v[g] = [{"a_big": .9, "s_big": .9, "f_big": .9, "a_dim": .47, "a_faint": .30, "s_dim": .47, "b_low": .47}.get(c, .68) for c, q in zip(s.cls, g) if q]
        for i, c in enumerate(s.pc):
            if c[0] == "mega": v[i] = .47
        q = t[np.abs(v[:, None]-t).argmin(1)]; s.V = f32(np.repeat(q[s.P][:, None], 3, 1)); s.BA = np.zeros(s.n, np.float32); s.K2 = np.zeros((s.n, 3), np.float32); return q
    def shoot(s, cam, tanv, W, H, ns=3, ground=None, mode=0, gV=.5, eh=.30, el=.38):
        gt, gs, tile, gm = (ground or (None, 0, 1.0, [G.v2a(gV)]*3)); gm = f32(gm); c = Sc(pf(s.T), pf(s.N), pf(s.V), pf(s.H), pf(s.K2), pf(s.TI), pf(s.EM), pf(s.BA), pf(s.WE), pi_(s.DF), pf(s.OF), pf(BR), BR.shape[1], 3.0, pf(gt) if gt is not None else None, gs, tile, pf(gm), pf(s.lamps), len(s.lamps), eh, el, (ctypes.c_float*3)(*G.SUN_FROM), (ctypes.c_float*3)(*(G.SUN_COL*G.SUN_I)), G.SHADOW, (ctypes.c_float*3)(*G.SKY), (ctypes.c_float*3)(*G.EQU), (ctypes.c_float*3)(*G.GND), mode, gV, pi_(s.RI) if getattr(s, 'RP', None) is not None else None, pf(s.RP) if getattr(s, 'RP', None) is not None else None)
        LIB.build(s.n, pf(s.T)); rgb, z, nr, pid, val, cov = np.empty((H, W, 3), np.float32), np.empty((H, W), np.float32), np.empty((H, W, 3), np.float32), np.empty((H, W), np.int32), np.empty((H, W), np.float32), np.empty((H, W), np.float32)
        LIB.render(ctypes.byref(c), pf(f32(cam)), ctypes.c_float(tanv), W, H, ns, pf(rgb), pf(z), pf(nr), pi_(pid), pi_(s.P), pf(val), pf(cov)); return dict(rgb=rgb, z=z, n=nr, pid=pid, val=val, cov=cov)
class Many:
    """Several states in one scene, each moved to its own place."""
    zones = None
    def __init__(m, L):
        cat = lambda f: np.concatenate([f(s, o, i) for i, (s, o) in enumerate(L)]); n0 = np.cumsum([0] + [len(s.pc) for s, _ in L]); off = lambda o: np.array([o[0], o[1], 0], np.float32); m.T = f32(cat(lambda s, o, i: s.T + off(o))); m.P = i32(cat(lambda s, o, i: s.P + n0[i])); m.n = len(m.T); m.pc = sum([s.pc for s, _ in L], []); m.cls = sum([s.cls for s, _ in L], []); m.top = max(s.top for s, _ in L)
        for k in ("N", "V", "H", "K2", "TI", "EM", "BA", "WE", "OF"): setattr(m, k, f32(cat(lambda s, o, i: getattr(s, k))))
        m.DF = i32(cat(lambda s, o, i: s.DF)); m.lamps = f32(cat(lambda s, o, i: s.lamps + np.array([o[0], o[1], 0, 0, 0, 0, 0], np.float32)))
    shoot = State.shoot
def zones(s, q):
    """Mean screen lightness of what the player sees: overall, foot / middle / top third, old stone, added, and the brightest 3 percent (where and how bright)."""
    L_ = G.lstar(q["img"]); on = q["pid"] >= 0; z = q["hz"]; H = s.top; pid = q["pid"]; old = np.array([c[0] in ("mega", "megadark") for c in s.pc]); gl = np.array([c in E for c in s.cls]); o = np.zeros_like(on); o[on] = old[pid[on]]; g = np.zeros_like(on); g[on] = gl[pid[on]]; hi = np.percentile(L_[on], 97); b = on & (L_ >= hi)
    f = lambda m: round(float(L_[m].mean()), 1) if m.any() else 0; return dict(all=f(on), low=f(on & (z < 4.3)), mid=f(on & (z >= 4.3) & (z < H*.70)), top=f(on & (z >= H*.70)), old=f(o), added=f(on & ~o & ~g), glow=f(g), peak=f(b), peak_at=round(float(np.median(z[b])), 1), dark=round(float(np.percentile(L_[on], 5)), 1), ground=f(~on & (q["pid"] == -2)))
def look(target, az, pitch, dist, fov):
    a, p = math.radians(az), math.radians(pitch); d = np.array([math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), math.sin(p)]); f = -d; r = np.cross(f, [0, 0, 1]); r /= np.linalg.norm(r); u = np.cross(r, f); return np.concatenate([np.array(target) + d*dist, r, u, f]), math.tan(math.radians(fov/2))
pxs = lambda h, tv: h/(2*tv)/(1080/(2*math.tan(math.radians(20))))          # picture pixels per game pixel at 1080p
TILT = lambda z: 35 + 35*(z-15)/65
def game_cam(zoom=37.5, tz=0.0, fov=40, az=-45): return look((0, 0, tz), az, TILT(zoom), zoom, fov)
def ink(q, px=1.0, dist=37.5):
    """The game's pencil outline: Roberts cross on depth and normals, line in the surface's own darkened colour."""
    z, n, c = q["z"], q["n"], q["rgb"]; H, W = z.shape; w = max(1.0, 1.8*min(1, 40/dist))*px; o = w*.5; X, Y = np.meshgrid(np.arange(W, dtype=np.float32), np.arange(H, dtype=np.float32)); smp = lambda im, dx, dy: cv2.remap(im, X+dx, Y+dy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    d = [smp(z, *v) for v in ((-o, o), (o, o), (-o, -o), (o, -o))]; dd = (np.abs(d[0]-d[3]) + np.abs(d[1]-d[2]))/z; g = np.linalg.norm(np.stack([np.gradient(z)[0], np.gradient(z)[1]]), axis=0)*0; nv = np.clip(np.abs(n @ q["view"]), .1, 1); t = .02/nv; ed = np.clip((dd-t)/t, 0, 1); ed = ed*ed*(3-2*ed)
    m = [smp(n, *v) for v in ((-o, o), (o, o), (-o, -o), (o, -o))]; m = [v/np.maximum(np.linalg.norm(v, axis=2, keepdims=True), 1e-4) for v in m]; nd = np.linalg.norm(m[0]-m[3], axis=2) + np.linalg.norm(m[1]-m[2], axis=2); en = np.clip((nd-.4)/.2, 0, 1); en = en*en*(3-2*en)*.6
    e = np.clip(np.maximum(ed, en), 0, 1)*.85*.88; col = 1 - ed*.6; return c*(1 - e + e*col*.22)[..., None] + (np.array([.02, .015, .018])*(e*(1-col))[..., None]).astype(np.float32)
def grey(srgb):
    """Final picture as lightness only."""
    y = (G.g2l(srgb) @ G.LUM).astype(np.float32); return G.l2s(np.repeat(y[..., None], 3, 2))
def picture(s, cam, tanv, W, H, ground=None, ns=3, px=1.0, dist=37.5, inked=True, colour=False, **k):
    q = s.shoot(cam, tanv, W, H, ns, ground, **k); q["view"] = np.asarray(cam[9:12], np.float32); c = ink(q, px, dist) if inked else q["rgb"]; f = G.final(c, px); H_, W_ = q["z"].shape; Y_, X_ = np.mgrid[0:H_, 0:W_]; px_ = ((X_+.5)/W_*2-1)*tanv*W_/H_; py_ = (1-(Y_+.5)/H_*2)*tanv; q["hz"] = cam[2] + q["z"]*(cam[11] + cam[5]*px_ + cam[8]*py_); q["img"] = f if colour else grey(f); return q
save = lambda fn, im: cv2.imwrite(fn, (np.clip(im, 0, 1)[..., ::-1]*255+.5).astype(np.uint8))
_gt = {}
def terrain(name):
    """Real ground: (file, tile size in metres, colour multiplier from the terrain layer)."""
    F = dict(forest=("Game Buffs/Free Stylized Textures/Textures/Forest_Ground_38/Forest_Ground_38_Albedo.png", 5.4), grass=("Game Buffs/Free Stylized Textures/Textures/Grass_37/Grass_37_Albedo.png", 5.1), sand=("Game Buffs/Free Stylized Textures/Textures/Rippled_Sand_2/Rippled_Sand_2_Albedo.png", 5.6), snow=("Game Buffs/Free Stylized Textures/Textures/Dirty_Snow_2/Dirty_Snow_2_Albedo.png", 4.6), earth=("GameData/Scenes/Maps/Yiel Lymwerra/Savannah/Textures/Earth.png", 9.0))
    MEAN = dict(forest=(.014, .019, .002), grass=(.027, .14, .0), sand=(.803, .337, .059), snow=(.521, .601, .616), earth=(.39, .221, .138)); fn, tile = F[name]
    if name not in _gt: a = cv2.imread(UP + fn, cv2.IMREAD_COLOR)[..., ::-1]; a = cv2.resize(a, (1024, 1024), interpolation=cv2.INTER_AREA); a = G.g2l(a/255.).astype(np.float32); _gt[name] = (f32(a.transpose(2, 0, 1)), np.array(MEAN[name])/np.maximum(a.reshape(-1, 3).mean(0), 1e-5))
    return _gt[name][0], 1024, tile, _gt[name][1]
if __name__ == "__main__":
    t = time.time(); sts = [(q[:-1], int(q[-1])) for q in sys.argv[1].split(",")]; row = []
    for st, L in sts:
        s = State(st, L); print(st, L, "tris", s.n, "setup", round(time.time()-t, 1), flush=True); cam, tv = look((0, 0, 6.3), -45, TILT(37.5), 37.5, 28.41); q = picture(s, cam, tv, 700, 868, ns=3, px=700/ (2*37.5*tv*868/868*700/868)/39.6 if False else 1.0, gV=.47); row.append(q["img"]); u = s.bare().shoot(cam, tv, 700, 868, 3, mode=1, gV=.62); row.append(np.repeat(G.l2s(G.v2a(u["val"]))[..., None], 3, 2)); print("rendered", round(time.time()-t, 1), flush=True)
    save(S2 + "try.png", np.concatenate(row, 1))
