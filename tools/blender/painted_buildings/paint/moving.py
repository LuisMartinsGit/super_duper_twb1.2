"""The painted look for the breakdown and the building work, drawn straight into real captures of the maps.
Mover: a model whose corners change from picture to picture. Every triangle keeps the paint it had when the building was whole."""
from mapreal import *
import tex6
i32 = lambda a: np.ascontiguousarray(a, np.int32)
L2 = ctypes.CDLL("<work>/paint/libpaint2.so"); PF = R5.PF; SMK = np.ascontiguousarray(tex6.puffs(), np.float32)
class Ex(ctypes.Structure): _fields_ = [("T0", PF), ("N0", PF), ("so", PF), ("wm", PF), ("coat", ctypes.c_float), ("cc", F3), ("fx", PF), ("nfx", ctypes.c_int), ("sm", PF), ("ss", ctypes.c_int), ("wet", ctypes.c_float), ("white", F3), ("nt", ctypes.c_int), ("puff", ctypes.c_float)]
DUSTS = dict(dry=(.36, .26, .17), forest=(.16, .13, .10), winter=(.44, .48, .56), volcano=(.155, .15, .14), savannah=(.36, .24, .14))          # what is stirred up takes some of the map's own ground with it
stir = lambda c, m, k=.42: tuple(a*(1-k) + b*k for a, b in zip(c, DUSTS[m]))
class Proxy: pass
class Mover(Painted):
    """rest: corners and normals of the whole building; pieces and all other arrays as Real6 has them."""
    def __init__(s, src, T0, N0, map_, wm, origin=None, cut_from=None, before=None):
        m = Proxy(); m.pc, m.P, m.T, m.N, m.UV, m.AO, m.TI, m.EM, m.MR, m.TX, m.n = src.pc, src.P, f32(T0), f32(N0), src.UV, src.AO, src.TI, src.EM, src.MR, src.TX, src.n; m.L, m.meta, m.lamps, m.GAO, m.player = src.L, src.meta, src.lamps, src.GAO, src.player; m.top = float(T0[..., 2].max()); super().__init__(m, map_, drop=(), edges=origin is None)
        if origin:                                                                             # numbers, colours and worn edges of the standing building
            o = painted("+" + origin, map_, m.player); pcs = cut_from or s.pc; to, G_, c_, lost = skins.carried(s.T, s.P, pcs, [p[4] for p in s.pc], o.m); k = np.flatnonzero(to >= 0); s.PR[k] = o.PR[to[k]]; s.SLp[k] = o.SLp[to[k]]; C = s.C.copy(); C[k] = o.C[to[k]]; Ca = C.copy(); s.top = o.top; s.lost = lost, len(k), len(to); s.top0 = s.top; s.to, s.tob = to, np.full(len(to), -1)
            if before:                                                                         # what stood there first keeps its own look until the new building has grown round it
                b = painted("+" + before, map_, m.player); t2 = skins.match(pcs, b.m.pc); q = np.flatnonzero((t2 >= 0) & (to < 0)); s.PR[q] = b.PR[t2[q]]; s.SLp[q] = b.SLp[t2[q]]; C[q] = b.C[t2[q]]; q = np.flatnonzero(t2 >= 0); Ca[q] = b.C[t2[q]]; s.top0 = b.top; s.tob = t2
            s.PR = f32(s.PR); s.SL = i32(s.SLp[s.P]); s.C, s.Ca = C, Ca; g2 = s.PR[s.P, 13] == 2; s.TI = f32(np.where(g2[:, None], s.TI0, C[s.P])); s.TIa = f32(np.where(g2[:, None], s.TI0, Ca[s.P])); s.TIz = s.TI; s.top1 = s.top; s.G, s.cls = G_, c_; s.ED, s.EU, s.EO = skins.near4(s.T, G_, c_)
        s.T0r, s.N0r = s.T, s.N; s.wm = f32(wm); s.EMb, s.TIb = s.EM.copy(), s.TI.copy(); s.so = None; s.coat = (0., (0, 0, 0)); s.fx = []; s.wet = 0.; s.hide = np.isin(np.array([p[0] for p in s.pc])[s.P], ('crack',))
    def pose(s, T, N, AO=None, so=None, GAO=None, lamps=None, fx=(), coat=None, glow=None):
        s.T, s.N = f32(T), f32(N); s.T[s.hide] = (0, 0, -60); s.AO = s.AO if AO is None else f32(AO); s.so = None if so is None else f32(so); s.GAO = s.GAO if GAO is None else f32(GAO); s.lamps = s.lamps if lamps is None else f32(lamps); s.fx = list(fx); s.coat = (coat[0], stir(coat[1], s.map)) if coat else (0., (0, 0, 0))
        if glow is not None: s.EM, s.TI = f32(s.EMb*glow[0][s.P][:, None]), f32(s.TIb*glow[1][s.P][:, None])
        return s
    def grown(s, k):
        """How far the new building has taken over from what stood there: 0 to 1. Changes the tones of the old stones and where the light and dark of the whole lie."""
        s.TI = s.TIz if k >= 1 else s.TIa if k <= 0 else f32(s.TIa + (s.TIz-s.TIa)*k); s.top = s.top0 + (s.top1-s.top0)*k; return s
    def frame(s, cam, tv, FW, FH, box, ns=2):
        """Own light and what is left of the ground's, for the window box (x0, y0, x1, y1) of a picture FW x FH."""
        x0, y0, x1, y1 = box; W, H = x1-x0, y1-y0; M = MAPS[s.map]; at = atlas(s.map); nb = len(OWNP); P = Pt(tex=pf(at), off=OFF.ctypes.data_as(R5.PL), slab=int(OFF[-1]), S=PS, levels=PLV); lg, ft, y_1, y_2 = M["ledge"], M["foot"], M["yard"], M["yard2"]
        mp = Mp(ledge=M["much"], llo=M["slope"][0], lhi=M["slope"][1], lt=lg[1], lm=F3(*lg[2]), cover=M["cover"], ls=nb, foot=M["fk"], fh=M["fh"], ft=ft[1], fm=F3(*ft[2]), fs=nb+1, yt=y_1[1], ym=F3(*y_1[2]), ys=nb+2, bounce=F3(*M["bounce"]), edge=F3(1.95, 1.86, 1.68), soft=.13, yt2=y_2[1], ys2=nb+3, ycut=0.); sc = G.SUN_COL*G.SUN_I
        fx = sorted(s.fx, key=lambda e: -((np.array(e[:3]) - cam[:3]) @ cam[9:12])); FXA = f32(fx or [[0, 0, -99] + [1]*9]); GAO = f32(s.GAO); LP = f32(s.lamps if len(s.lamps) else [[0, 0, -99, 0, 0, 0, 1]])
        c = R5.Rc(pf(s.T), pf(s.N), pf(s.UV), pf(s.AO), pf(s.TI), pf(s.EM), pf(s.MR), pi_(s.TX), pf(R5.TX), R5.MO.ctypes.data_as(R5.PL), R5.S, R5.LV, pf(f32(R5.texs3.METRES)), pf(FLAT), 8, 1.0, pf(FLAT[:, 0, 0].copy()), pf(LP), len(LP), F3(*G.SUN_FROM), F3(*sc), G.SHADOW, F3(*G.SKY), F3(*G.EQU), F3(*G.GND), 0., 0, pf(GAO), pf(FXA), 0, pf(R5.FL), R5.FO.ctypes.data_as(R5.PL), R5.FS, R5.FV, 0, 0, 0)
        e = Ex(T0=pf(s.T0r), N0=pf(s.N0r), wm=pf(s.wm), coat=s.coat[0], cc=F3(*s.coat[1]), fx=pf(FXA), nfx=len(fx), sm=pf(SMK), ss=SMK.shape[0], wet=s.wet, white=F3(*WHITE), nt=s.n, puff=.96 if s.map == 'winter' else .74)
        if s.so is not None: e.so = pf(s.so)
        L2.build(s.n, pf(s.T)); rgb, shr, z, pid, cov = np.empty((H, W, 3), np.float32), np.empty((H, W, 3), np.float32), np.empty((H, W), np.float32), np.empty((H, W), np.int32), np.empty((H, W), np.float32)
        L2.paint2(ctypes.byref(c), ctypes.byref(P), ctypes.byref(mp), ctypes.byref(e), pi_(s.SL), pf(s.PR), pi_(s.P), pf(s.ED), pf(s.EU), pf(s.EO), ctypes.c_float(max(3.5, s.top*.9)), pf(f32(cam)), ctypes.c_float(tv), W, H, ns, pf(rgb), pf(shr), pf(z), pi_(pid), pf(cov), ctypes.c_float(x0), ctypes.c_float(y0), FW, FH); return dict(own=rgb, share=shr, z=z, pid=pid, cov=cov)
class Stage:
    """A spot on a real capture where a building stands and things happen to it. box: the window of the capture; zoom: how much finer it is drawn."""
    def __init__(s, plate_, x, y, box, zoom, foot_model=None, tread_=True, burnt=(1., 1.)):
        s.p = p = plate(plate_); s.at = p.ground(x, y)[:3].copy(); s.zoom = zoom; s.box = box; s.map = OF[plate_]; x0, y0, x1, y1 = box; s.W, s.H = round((x1-x0)*zoom)//2*2, round((y1-y0)*zoom)//2*2; s.FW, s.FH = round(p.W*zoom), round(p.H*zoom); s.w0 = (round(x0*zoom), round(y0*zoom)); s.cam = p.cam.copy(); s.cam[:3] -= s.at; s.tv = p.tv; L = np.maximum(p.lin[y0:y1, x0:x1], 0); s.raw = cv2.resize(L, (s.W, s.H), interpolation=cv2.INTER_CUBIC).clip(0); s.base = s.raw.copy()
        X, Y = np.meshgrid(x0 + (np.arange(s.W)+.5)/zoom, y0 + (np.arange(s.H)+.5)/zoom); s.g = (p.ground(X[..., None], Y[..., None])[..., :2] - s.at[:2]).astype(np.float32); s.X, s.Y = X, Y
        if tread_ and foot_model is not None: import plate as PLT; PLT.tread(p, s.base, dict(map=MAPS[s.map]["yard"], m=foot_model, at=s.at[:2], box=box), box, zoom)
        s.trod = s.base.copy(); s.bu = None
        if burnt: import decal6; a, half = decal6.load("Fortress_ground_burnt"); D = a.shape[0]; b = cv2.remap(a, ((s.g[..., 0]/burnt[0]/half*.5+.5)*D-.5).astype(np.float32), ((.5-s.g[..., 1]/burnt[1]/half*.5)*D-.5).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT); s.bu = (b[..., :3]*WHITE.astype(np.float32), b[..., 3:])
    def ground(s, tread_k=1., burnt_k=0.):
        L = s.trod if tread_k >= 1 else s.raw*(1-tread_k) + s.trod*tread_k
        if burnt_k > 0 and s.bu is not None: lit = np.clip(cv2.GaussianBlur(L, (0, 0), 6).mean(-1, keepdims=True)/max(1e-4, float(np.median(L))), .3, 1.1); a = s.bu[1]*burnt_k; L = L*(1-a) + s.bu[0]*lit*a
        return L
    def shoot(s, m, ns=2, tread_k=1., burnt_k=0., others=()):
        """Finished picture (sRGB 0..1). others: more movers standing elsewhere are not needed here."""
        q = m.frame(s.cam, s.tv, s.FW, s.FH, (s.w0[0], s.w0[1], s.w0[0]+s.W, s.w0[1]+s.H), ns); L = s.ground(tread_k, burnt_k)*q["share"] + q["own"]; px = values.pxs(s.FH, s.tv); L = L + (G.bloom(q["own"].astype(np.float32), px) - q["own"]); return fwd(L)
def bgr(im): return (np.clip(im, 0, 1)[..., ::-1]*255 + .5).astype(np.uint8)
