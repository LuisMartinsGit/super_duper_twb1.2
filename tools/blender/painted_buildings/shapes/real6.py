"""The plain look with weather, a ground decal, soot and smoke. Everything the building is made of comes from real5; this only adds what lies on it and what hangs in the air."""
from real5 import *
import real5 as R5, tex6
L6 = ctypes.CDLL("<work>/shapes/wx6.so"); F3 = ctypes.c_float*3
NZ = np.ascontiguousarray(tex6.noise(), np.float32); SMK = tex6.puffs(); ZW, ZS = 10.5, 2048
class Wx(ctypes.Structure): _fields_ = [("kind", ctypes.c_int), ("cov", ctypes.c_float), ("cc", F3)] + [(n, ctypes.c_float) for n in ("csm", "lo", "hi", "lip", "wet", "pud", "film", "gr", "gh")] + [("gc", F3), ("plm", ctypes.c_float), ("pl", F3), ("fade", ctypes.c_float), ("fog", ctypes.c_float), ("fc", F3), ("fogn", ctypes.c_float), ("soft", ctypes.c_float), ("heat", ctypes.c_float), ("nz", PF), ("ns", ctypes.c_int), ("zm", PF), ("zs", ctypes.c_int), ("zw", ctypes.c_float), ("wm", PF), ("so", PF), ("dc", PF), ("ds", ctypes.c_int), ("dw", ctypes.c_float), ("da", ctypes.c_float), ("sm", PF), ("ss", ctypes.c_int), ("gcov", ctypes.c_float), ("pudg", ctypes.c_float), ("coat", ctypes.c_float), ("ctc", F3)]
KINDS = ("clear", "rain", "snow", "dust", "ash")
# cov how much lies on open faces, cc its colour, lo/hi the slopes it holds on, lip how far it hangs over an edge, thick how high it lies (m), film a thin layer everywhere, gr/gh/gc what creeps up from the ground, pl leaves, light: sun, sky, side and ground light against clear weather
W6 = dict(
    clear=dict(sun=(1, 1, 1), amb=((1, 1, 1),)*3, soft=.03),
    rain=dict(wet=.92, pud=.40, pudg=.22, soft=.30, sun=(.50, .53, .57), amb=((1.25, 1.18, .96), (1.42, 1.24, 1.16), (1.6, 1.45, 1.2)), fog=.0040, fc=(.150, .176, .205), fogn=.4),
    snow=dict(cov=.97, gcov=.62, cc=(.76, .82, .90), csm=.16, lo=.26, hi=.52, lip=.105, thick=.065, film=.05, gr=.55, gh=.42, gc=(.70, .76, .85), plm=.45, pl=(1.05, .92, .74), heat=1.0, soft=.08, sun=(.80, .85, .94), amb=((1.08, 1.08, 1.02), (1.20, 1.18, 1.14), (3.2, 3.2, 2.9)), fog=.0040, fc=(.34, .40, .50), fogn=.4),
    dust=dict(cov=.62, gcov=.26, cc=(.500, .318, .172), csm=.04, lo=.55, hi=.90, lip=.045, thick=.030, film=.12, gr=.70, gh=.85, gc=(.470, .296, .158), plm=.86, pl=(1.70, 1.28, .70), fade=.14, soft=.10, sun=(.98, .91, .80), amb=((1.12, 1.02, .82), (1.30, 1.08, .90), (1.9, 1.5, 1.1)), fog=.0120, fc=(.44, .310, .195), fogn=1.0),
    ash=dict(cov=.82, gcov=.36, cc=(.210, .200, .195), csm=.03, lo=.40, hi=.78, lip=.055, thick=.028, film=.20, gr=.50, gh=.60, gc=(.060, .053, .050), plm=.92, pl=(.70, .58, .52), fade=.18, soft=.22, sun=(.92, .75, .63), amb=((1.25, 1.02, .82), (1.35, 1.10, .95), (1.7, 1.25, 1.05)), fog=.0080, fc=(.120, .090, .080), fogn=.7))
MET = ("gold", "brass", "copper", "dkiron", "bplate", "black", "red", "redd", "player", "tilep", "lens", "firon", "fsteel", "rust", "bronze", "rsilver", "rmirror", "rmirrord", "rgilt", "rsteel", "rteal", "rpurp", "stile", "clayjar")
GLOW = ("aether", "warm", "sandm", "screen", "sung", "sunline", "sunseam", "bloodm", "coalm", "rune", "slit", "hotiron", "dark", "fdark", "crack", "clayd", "emberm")
DIM = ("aether", "warm", "lens", "sandm", "screen", "sung", "sunline", "sunseam", "rune", "slit", "hotiron", "bloodm", "whitehot", "bonelit", "suncr", "suncrd", "suncrh", "suncre", "sunray", "veilc", "veilcd", "veilch", "veilce")
LEAF = ("ivy1", "ivy2", "mossm", "ggrn", "leafm", "leafd"); CLOTH = ("pcloth", "pwar", "tealsilk", "purpsilk", "creamsilk", "psail", "pgore", "pgored", "pbanr", "rug1", "rug2", "acanvas", "pcl0", "pcl0d", "pcl0p", "pban0", "sack", "hidem", "hided", "ahide", "furm", "arag", "pdrape", "pdraped")
OWN = ("player", "pcloth", "pshield", "pwar", "pshing", "pplank", "psail", "pgore", "pgored", "pbanr", "pcl0", "pcl0d", "pcl0p", "pban0", "pdrape", "pdraped")
THIN = ("rope", "arope", "creamcord", "gdry", "man", "apole")
def wmat(mt):
    """How the weather treats a material: cover it holds, water it drinks, leaf or not, cloth or not, share of the full snow depth."""
    if mt in GLOW: return 0, 0, 0, 0, 0
    if mt in OWN: return .42, .5, 0, int(mt in CLOTH), .5                                 # the owner's colour stays readable in every weather
    if mt == "water": return .55, 0, 0, 0, 0
    if mt in LEAF: return .80, .45, 1, 0, .4
    if mt in CLOTH: return .74, .80, 0, 1, .5
    if mt in MET: return .85, .26, 0, 0, .55
    if mt in THIN: return .55, .6, .0, 0, .25
    return 1, 1, 0, 0, 1
def puffs(x, y, z, h, n=11, w0=.8, w1=2.6, seed=0, shade=.10, alpha=.62, lean=(.55, .30), gl=.10, t=0.0, bend=1.0):
    """A plume: puffs that start small and thick over the fire and grow and thin out on the way up."""
    R = random.Random(seed*31 + 7); o = []
    for i in range(n):
        k = ((i + R.random()*.35)/n + t) % 1.0; w = w0 + (w1-w0)*k**.75; j = .20 + .55*k; a = R.uniform(0, 6.283); o.append((x + lean[0]*h*k**1.35*bend*.55 + math.cos(a)*w*.16*j, y + lean[1]*h*k**1.35*bend*.55 + math.sin(a)*w*.16*j, z + h*k**.92 + w*.10, w, w, 16 + R.randrange(16), R.choice((-1, 1)), gl*max(0, 1-k*4.5), 1, alpha*min(1, k*9)*(1-k)**.72, shade*(1 + .7*k), R.uniform(0, 6.283) + k*R.choice((-1, 1))*.9))
    return o
import random, values
FST = "Game Buffs/Free Stylized Textures/Textures/"
MORE = dict(fen=("Grass_37", 5.3, (.50, .62, .30)), cinder=("Rocky_Dirt_2", 5.8, (.56, .52, .52)), canyon=("Rippled_Sand_2", 5.6, (1.0, .82, .62)), autumn=("Forest_Ground_38", 5.5, (1.0, .80, .52)), pass_=("Forest_Ground_38", 5.9, (.58, .70, .60)))     # layer looks from TerrainBiomeDress.cs
def terrain(name):
    if name not in MORE: return values.terrain(name)
    t, tile, tint_ = MORE[name]
    if name not in values._gt: a = cv2.imread(values.UP + f"{FST}{t}/{t}_Albedo.png", cv2.IMREAD_COLOR)[..., ::-1]; a = G.g2l(cv2.resize(a, (1024, 1024), interpolation=cv2.INTER_AREA)/255.).astype(np.float32); values._gt[name] = (f32(a.transpose(2, 0, 1)), np.array(tint_))
    return values._gt[name][0], 1024, tile, values._gt[name][1]
class Real6(Real):
    """geo as in Real, or arrays given directly: data = dict(T N U P pieces moves movers lamps fx soot)."""
    def __init__(s, f, player="Blue", geo=None, men=False, data=None):
        if data is None: super().__init__(f, player, geo, men); s.SO = None
        else:
            s.f, s.L, s.meta, s.pc = f, data["L"], data, data["pieces"]; so = data.get("soot"); T, N, U, P = data["T"], data["N"], data["U"], data["P"]
            if so is not None: U = np.concatenate([U, so[..., None]], 2)
            T, N, U, P = sub3(T, N, U, P); s.SO = f32(U[..., 2]) if so is not None else None; s.T, s.N, s.UV, s.P = f32(T), f32(N), f32(U[..., :2]), i32(P); s.n = len(T); s.top = float(T[..., 2].max()); LIB.build(s.n, pf(s.T)); fn = data.get("cache")
            if fn and os.path.exists(fn) and len(np.load(fn, allow_pickle=True)[0]) == s.n: s.AO, s.GAO = np.load(fn, allow_pickle=True)
            else:
                c = s.T.mean(1, keepdims=True); q = f32((s.T + (c - s.T)*.08).reshape(-1, 3)); nn = f32(s.N.reshape(-1, 3)); a = np.empty(len(q), np.float32); b = a.copy(); LIB.ao(len(q), pf(q), pf(nn), 48, ctypes.c_float(2.2), pf(a)); LIB.ao(len(q), pf(q), pf(nn), 24, ctypes.c_float(.45), pf(b)); a = np.clip(a, 0, 1)**1.15*(.55 + .45*np.clip(b, 0, 1)); key = np.round(np.concatenate([s.T.reshape(-1, 3)*200, nn*4], 1)).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); a = (np.bincount(inv, a)/np.bincount(inv))[inv]
                s.AO = f32(a.reshape(-1, 3)); g = np.empty(65536, np.float32); LIB.groundao(64, ctypes.c_float(3.0), pf(g), F0, F0, F0); s.GAO = cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)
                if fn: o = np.empty(2, object); o[0], o[1] = s.AO, s.GAO; np.save(fn, o, allow_pickle=True)
            s.wear(player)
        s.Z = None; s.WM = f32(np.array([wmat(p[0]) for p in s.pc])[s.P]); s.T0 = s.T.copy(); s.kind = "clear"
    def wear(s, player):
        """Magic and lamps die down as the fortress does; real fire does not."""
        super().wear(player); g = s.meta.get("glow")
        if g is not None: ke, ka = s.dying(g); s.EM, s.TI = f32(s.EM*ke[s.P][:, None]), f32(s.TI*ka[s.P][:, None])
        return s
    def dying(s, g):
        """How much of its own light, and of its colour, each piece keeps. Spilt blood goes dark; other things only stop shining."""
        b = np.array([p[0] == "bloodm" for p in s.pc]); d = np.array([p[0] in DIM for p in s.pc]); q = min(1, g/.6); return np.where(b, min(1, g*q), np.where(d, min(1, g), 1.0)), np.where(b, .05 + .95*q, 1.0)
    def sky(s):
        """Heights as the falling snow sees them."""
        if s.Z is None: L6.build(s.n, pf(f32(s.T0))); s.Z = np.empty((ZS, ZS), np.float32); L6.heights(ZS, ctypes.c_float(ZW), pf(s.Z))
        return s.Z
    def lie(s, kind):
        """Snow and sand lie on top: every corner that is open to the sky goes up by the depth of the layer."""
        if kind == s.kind: return s
        s.kind = kind; th = W6[kind].get("thick", 0); s.T = s.T0.copy()
        if th:
            Z = s.sky(); q = s.T0.reshape(-1, 3); n = s.N.reshape(-1, 3); hl = np.hypot(n[:, 0], n[:, 1]) + 1e-6; k = np.minimum(1, hl*1.6)*.035/hl; ix = lambda v: np.clip(((v + ZW)/(2*ZW)*ZS).astype(int), 0, ZS-1); z = Z[ix(q[:, 1] - n[:, 1]*k), ix(q[:, 0] - n[:, 0]*k)]; w = (q[:, 2] > z - .03)*np.repeat(s.WM[:, 4], 3)
            key = np.round(q*1000).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); m = np.zeros(inv.max()+1); np.maximum.at(m, inv, w); lo, hi = W6[kind]["lo"], W6[kind]["hi"]; s.T.reshape(-1, 3)[:, 2] += th*m[inv]
        return s
    def shoot(s, cam, tv, W, H, ns=3, ground="earth", spec=1.0, slope=None, t=0.0, weather="clear", decal=None, fall=True, extra=()):
        w = W6[weather]; s.lie(weather); Z = s.sky() if weather != "clear" else np.zeros((4, 4), np.float32); gx, gy = slope or (0, 0); g0 = -5*(abs(gx) + abs(gy)); GAO = s.GAO; L6.build(s.n, pf(f32(s.T)))
        if slope: g = np.empty(65536, np.float32); L6.groundao(64, ctypes.c_float(3.0), pf(g), *[ctypes.c_float(q) for q in (gx, gy, g0)]); GAO = cv2.GaussianBlur(g.reshape(256, 256), (0, 0), 1.0)
        fx = [(*e["p"], e["w"], e["h"], (e["f"] + int(t*14)) % 16, e["m"], e["g"], 0, 1, 0, 0) for e in s.meta.get("fx", [])] + [e for q in s.meta.get("smoke", []) for e in puffs(**dict(q, t=t*.11))] + list(extra); fx.sort(key=lambda e: -((np.array(e[:3]) - cam[:3]) @ cam[9:12])); FXA = f32(fx or [[0, 0, -99] + [1]*9])
        gt, gs, tile, gm = terrain(ground); gm = f32(gm); sc = G.SUN_COL*G.SUN_I*SUN_K*np.array(w["sun"]); a3 = [q*AMB*np.array(k) for q, k in zip((G.SKY, G.EQU, G.GND), w["amb"])]; sc = f32(sc)
        c = Rc(pf(f32(s.T)), pf(s.N), pf(s.UV), pf(s.AO), pf(s.TI), pf(s.EM), pf(s.MR), pi_(s.TX), pf(TX), MO.ctypes.data_as(PL), S, LV, pf(f32(texs3.METRES)), pf(gt), gs, tile, pf(gm), pf(s.lamps), len(s.lamps), F3(*G.SUN_FROM), F3(*sc), G.SHADOW, F3(*a3[0]), F3(*a3[1]), F3(*a3[2]), spec, 0, pf(f32(GAO)), pf(FXA), 0, pf(FL), FO.ctypes.data_as(PL), FS, FV, gx, gy, g0)
        x = Wx(kind=KINDS.index(weather), nz=pf(NZ), ns=NZ.shape[0], zm=pf(Z), zs=Z.shape[0], zw=ZW, sm=pf(SMK), ss=SMK.shape[0], soft=w["soft"], da=1.0); [setattr(x, k, F3(*v) if isinstance(v, tuple) else v) for k, v in w.items() if k not in ("sun", "amb", "thick", "soft")]; wm4 = f32(s.WM[:, :4]); x.wm = pf(wm4)
        if s.SO is not None: x.so = pf(s.SO)
        if s.meta.get("coat"): x.coat, x.ctc = s.meta["coat"][0], F3(*s.meta["coat"][1])
        if decal is not None: dc = f32(decal[0]); x.dc, x.ds, x.dw = pf(dc), dc.shape[0], decal[1]
        rgb, z, pid, cov = np.empty((H, W, 3), np.float32), np.empty((H, W), np.float32), np.empty((H, W), np.int32), np.empty((H, W), np.float32); L6.real6(ctypes.byref(c), ctypes.byref(x), pf(f32(cam)), ctypes.c_float(tv), W, H, ns, pf(rgb), pf(z), pi_(pid), pi_(s.P), pf(cov), pf(FXA), len(fx))
        if fall and weather in FALLS: rgb = FALLS[weather](rgb, z, cam, tv, t)
        return dict(rgb=rgb, z=z, pid=pid, cov=cov)
def sub3(T, N, U, P):
    """real5.sub for corner data of any width."""
    lim = LIM
    for _ in range(8):
        e = np.stack([np.linalg.norm(T[:, 2]-T[:, 1], axis=1), np.linalg.norm(T[:, 0]-T[:, 2], axis=1), np.linalg.norm(T[:, 1]-T[:, 0], axis=1)], 1); w = e.max(1) > lim
        if not w.any(): break
        r = np.arange(w.sum()); j = e[w].argmax(1); a, b, c = (j+1) % 3, (j+2) % 3, j; sp = lambda X: (np.stack([X[r, c], X[r, a], (X[r, a]+X[r, b])/2], 1), np.stack([X[r, c], (X[r, a]+X[r, b])/2, X[r, b]], 1)); t1, t2 = sp(T[w]); n1, n2 = sp(N[w]); u1, u2 = sp(U[w]); T = np.concatenate([T[~w], t1, t2]); N = np.concatenate([N[~w], n1, n2]); U = np.concatenate([U[~w], u1, u2]); P = np.concatenate([P[~w], P[w], P[w]])
    return T, N/np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9), U, P
# ── what falls: streaks and flakes in the air between the camera and the building ──
def _drops(cam, z, n, box, seed):
    """Points in the air in front of the camera, with where they land on the picture and how far away they are."""
    R = np.random.default_rng(seed); H, W = z.shape; return R.uniform([-box, -box, -.5], [box, box, 17], (n, 3)), R
def _proj(p, cam, tv, H, W): v = p - cam[:3]; d = v @ cam[9:12]; return (v @ cam[3:6]/d/(tv*W/H)*.5+.5)*W, (.5 - v @ cam[6:9]/d/tv*.5)*H, d
def _stroke(rgb, z, cam, tv, A, B, wd, col, al):
    """Thin soft lines from A to B; the ones behind something are left out."""
    H, W = z.shape; x0, y0, d0 = _proj(A, cam, tv, H, W); x1, y1, d1 = _proj(B, cam, tv, H, W); ok = (d0 > 1) & (d1 > 1) & (x0 > -40) & (x0 < W+40) & (y0 > -40) & (y0 < H+40); lay = np.zeros((H, W), np.uint8); acc = np.zeros((H, W), np.float32); xm, ym = np.clip(((x0+x1)/2).astype(int), 0, W-1), np.clip(((y0+y1)/2).astype(int), 0, H-1); ok &= z[ym, xm] > (d0+d1)/2
    for lev in range(3):
        lay[:] = 0
        for i in np.where(ok & (np.arange(len(A)) % 3 == lev))[0]: cv2.line(lay, (int(x0[i]*16), int(y0[i]*16)), (int(x1[i]*16), int(y1[i]*16)), int(255*al[i]), wd, cv2.LINE_AA, 4)
        acc = np.maximum(acc, lay.astype(np.float32)/255)
    a = acc[..., None]; return rgb*(1-a) + np.array(col, np.float32)*a
def _dots(rgb, z, cam, tv, p, r, col, al, soft=.8):
    H, W = z.shape; x, y, d = _proj(p, cam, tv, H, W); px = H/2/tv; acc = np.zeros((H, W), np.uint8); ok = (d > 1) & (x > 0) & (x < W) & (y > 0) & (y < H)
    for i in np.where(ok)[0]:
        if z[int(y[i]), int(x[i])] < d[i]: continue
        cv2.circle(acc, (int(x[i]*16), int(y[i]*16)), max(8, int(r[i]/d[i]*px*16)), int(255*al[i]), -1, cv2.LINE_AA, 4)
    a = cv2.GaussianBlur(acc, (0, 0), soft).astype(np.float32)[..., None]/255; return rgb*(1-a) + np.array(col, np.float32)*a
def rain_(rgb, z, cam, tv, t): p, R = _drops(cam, z, 3600, 14, 5); L = R.uniform(.40, .80, len(p))[:, None]; p[:, 2] = (p[:, 2] - t*13) % 17.5 - .5; return _stroke(rgb, z, cam, tv, p, p + np.array([.10, .05, 1.0])*L, max(1, round(z.shape[0]/1000)), (.42, .47, .54), R.uniform(.04, .17, len(p)))
def snow_(rgb, z, cam, tv, t): p, R = _drops(cam, z, 3400, 10, 6); p[:, 2] = (p[:, 2] - t*1.6) % 17.5 - .5; return _dots(rgb, z, cam, tv, p, R.uniform(.012, .030, len(p)), (.95, 1.0, 1.08), R.uniform(.45, .95, len(p)), max(.5, .7*z.shape[0]/1000))
def dust_(rgb, z, cam, tv, t): p, R = _drops(cam, z, 2600, 14, 7); p[:, 2] = np.abs(R.normal(0, 2.6, len(p))); L = R.uniform(.35, 1.3, len(p))[:, None]; return _stroke(rgb, z, cam, tv, p, p + np.array([.80, .58, .05])*L, max(1, round(z.shape[0]/900)), (.62, .42, .24), R.uniform(.05, .22, len(p)))
def ash_(rgb, z, cam, tv, t): p, R = _drops(cam, z, 3600, 11, 8); p[:, 2] = (p[:, 2] - t*.9) % 17.5 - .5; k = max(.5, .7*z.shape[0]/1000); o = _dots(rgb, z, cam, tv, p[:3300], R.uniform(.016, .040, 3300), (.145, .130, .122), R.uniform(.35, .85, 3300), k); return _dots(o, z, cam, tv, p[3450:], R.uniform(.010, .020, 150), (3.0, .80, .15), R.uniform(.5, 1, 150), k*.8)
FALLS = dict(rain=rain_, snow=snow_, dust=dust_, ash=ash_)
HOME = dict(clear="earth", rain="fen", snow="snow", dust="earth", ash="cinder")          # the map each weather belongs to: Yiel Lymwerra, Moatwatch v2, Highfold, Yiel Lymwerra, Trine Hollow
def shot6(s, w, h, tz=6.4, fov=28.41, az=-45, dist=37.5, ns=3, ground=None, pitch=None, tx=0, ty=0, weather="clear", **k): cam, tv = look((tx, ty, tz), az, TILT(dist) if pitch is None else pitch, dist, fov); q = s.shoot(cam, tv, w, h, ns, ground or HOME[weather], weather=weather, **k); q["img"] = G.final(q["rgb"], pxs(h, tv)); return q
