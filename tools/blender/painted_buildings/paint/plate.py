"""Puts our buildings into real pictures of the game's maps: same camera, same sun, their shadow on the painted ground.
A plate is a capture made by the game itself. Our part is drawn twice, over a black and over a white ground: the difference says how much of the ground still shows and how much light still reaches it."""
import sys, os, math, ctypes, json, time
sys.path.insert(0, "<work>/shapes"); sys.path.insert(1, "<work>/age0"); os.environ.setdefault("GEO5", "<work>/data/geo5t/")
import numpy as np, cv2, bpy, tx0, mat0
import ingame as G
G.SUN_I = 2.7                                                            # DayNightCycle.asset since 2026-12-24: the second sun is gone, its light is in the first
import real5 as R5, real6 as R6, values
for m in (R5, R6): m.SUN_K, m.AMB = 1.0, np.array([1., 1., 1.])
f32, pf, pi_ = R5.f32, R5.pf, R5.pi_
UP = "<work>/data/plates/"
FLAT = f32(np.ones((3, 8, 8)))
ENV = np.array([.008, .0095, .0125])                                     # what a matte URP Lit surface sends back of the sky, measured on the supply node's soil disc
# ── from the finished picture back to light, and forward again ──
fwd = lambda c: G.l2s(G.grade_ldr(np.clip(G.neutral(np.asarray(c, np.float32)), 0, 1)))
N3 = 40; _inv = None
def inverse():
    global _inv
    if _inv is None:
        fn = "<work>/data_heavy/inverse.npy"
        if os.path.exists(fn): _inv = np.load(fn)
        else:
            from scipy.spatial import cKDTree
            g = np.concatenate([[0], np.geomspace(.0015, 7.0, 89)]); C = np.stack(np.meshgrid(g, g, g, indexing="ij"), -1).reshape(-1, 3).astype(np.float32); S = np.concatenate([fwd(C[i:i+200000]) for i in range(0, len(C), 200000)]); t = cKDTree(S); q = np.linspace(0, 1, N3); Q = np.stack(np.meshgrid(q, q, q, indexing="ij"), -1).reshape(-1, 3); d, ix = t.query(Q, k=6, workers=2); w = 1/(d + 2e-3)**2; L = np.log(C + 2e-3)[ix]; _inv = np.exp((L*w[..., None]).sum(1)/w.sum(1)[:, None]) - 2e-3; _inv = _inv.reshape(N3, N3, N3, 3).astype(np.float32); np.save(fn, _inv)
    return _inv
def back(s):
    """sRGB 0..1 -> light, by trilinear lookup, then two steps that close the rest of the gap."""
    T = inverse(); x = np.clip(s, 0, 1)*(N3-1); i = np.minimum(x.astype(int), N3-2); f = x - i; o = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): o = o + T[i[..., 0]+a, i[..., 1]+b, i[..., 2]+c]*(np.where(a, f[..., 0], 1-f[..., 0])*np.where(b, f[..., 1], 1-f[..., 1])*np.where(c, f[..., 2], 1-f[..., 2]))[..., None]
    c = np.maximum(o, 0).astype(np.float32)
    for _ in range(3): e = np.clip(s, .004, .996)/np.clip(fwd(c), .004, .996); c = c*np.clip(e, .5, 2)**1.6
    return c
NL = float(G.SUN_FROM[2]); WHITE = .96*(G.SUN_COL*G.SUN_I*NL + G.SKY)     # a white level ground in full light
class Plate:
    """name: capture; look: metres of the camera from the point it looks at; at: that point. The picture's middle is the origin of ground metres (x right on the map, y north)."""
    def __init__(s, fn, cam, fov=40.02, tilt=(0, 0, 0)):
        im = cv2.imread(fn if fn.startswith("/") else UP + fn)[..., ::-1].astype(np.float32)/255; s.im = im; s.H, s.W = im.shape[:2]; d = np.array(cam, float); s.dist = np.linalg.norm(d); s.az = math.degrees(math.atan2(d[0], -d[1])); s.pitch = math.degrees(math.asin(d[2]/s.dist)); s.fov = fov; s.cam, s.tv = values.look((0, 0, 0), s.az, s.pitch, s.dist, fov); s.lin = back(im); err = np.abs(fwd(s.lin) - im); s.err = float(err.mean()*255)
    def px(s, p):
        """Ground metres -> picture."""
        v = np.asarray(p, float) - s.cam[:3]; d = v @ s.cam[9:12]; return np.stack([(v @ s.cam[3:6]/d/(s.tv*s.W/s.H)*.5+.5)*s.W, (.5 - v @ s.cam[6:9]/d/s.tv*.5)*s.H], -1)
    def ground(s, x, y, z=0.):
        """Picture -> metres on the ground at height z."""
        r = s.cam[9:12] + s.cam[3:6]*((x/s.W*2-1)*s.tv*s.W/s.H) + s.cam[6:9]*((1-y/s.H*2)*s.tv); t = (z - s.cam[2])/r[..., 2:3]; return s.cam[:3] + r*t
    def crop(s, x0, y0, x1, y1): return s.im[y0:y1, x0:x1]
WEATHER = "clear"                                                        # what lies on our old look: its own weather version, under the capture's own light
for w_ in ("snow", "ash", "dust"): R6.W6[w_].update(sun=(1, 1, 1), amb=((1, 1, 1),)*3, fog=0., gcov=0.)
def flat(v): return lambda name: (FLAT, 8, 1.0, np.array([v]*3))
def layer(m, pl, at, box=None, ns=3, zoom=1.0, t=0.):
    """Our building at ground point `at` (x, y, z) of the plate. box: x0, y0, x1, y1 in the plate, zoom: how much finer than the plate it is drawn. Returns light of its own and the share of the ground's light that is left."""
    x0, y0, x1, y1 = box or (0, 0, pl.W, pl.H); w, h = round((x1-x0)*zoom), round((y1-y0)*zoom); at = np.array([*at, 0.][:3], float); cam = pl.cam.copy(); cam[:3] = cam[:3] - at
    # the box is a window of the whole picture: a camera with its own middle and opening
    cx, cy = (x0+x1)/2, (y0+y1)/2; f, r, u = cam[9:12], cam[3:6], cam[6:9]; sx, sy = (cx/pl.W*2-1)*pl.tv*pl.W/pl.H, (1-cy/pl.H*2)*pl.tv; f2 = f + r*sx + u*sy
    # keep the same picture plane: drawn on a larger sheet and cut out
    out = []; keep = values.terrain; k6 = R6.terrain
    Wf, Hf = pl.W*zoom, pl.H*zoom
    for v in (0., 1.):
        R6.terrain = flat(v); m.gv = v; q = window(m, cam, pl.tv, pl.W, pl.H, (x0, y0, x1, y1), zoom, ns, t); out.append(q)
    R6.terrain = k6; A, B = out[0]["rgb"], out[1]["rgb"]; share = np.clip((B-A)/WHITE, 0, 1.0); soil = 0 if hasattr(m, "painted") else np.median(A[out[0]["cov"] == 0].reshape(-1, 3)[share[out[0]["cov"] == 0].min(-1) > .97], 0) if (out[0]["cov"] == 0).any() else 0; A = np.maximum(A - soil*(1-out[0]["cov"][..., None])*share, 0); return dict(own=A, env=np.zeros(3) if hasattr(m, "painted") else ENV, share=share, cov=out[0]["cov"], z=out[0]["z"], pid=out[0]["pid"], box=(x0, y0, x1, y1), zoom=zoom)
def window(m, cam, tv, W, H, box, zoom, ns, t):
    """Draws only a window of the picture. The core draws whole pictures round the view axis, so the view axes are sheared for it."""
    x0, y0, x1, y1 = box; w, h = round((x1-x0)*zoom), round((y1-y0)*zoom)
    if not hasattr(m, "painted"):                                          # the old core places flames by the straight view axes: draw the whole picture, then the window
        q = m.shoot(cam, tv, round(W*zoom), round(H*zoom), ns, "flat", weather=WEATHER, fall=False, t=t); a, b = round(x0*zoom), round(y0*zoom); return {k: v[b:b+h, a:a+w] for k, v in q.items()}
    c = cam.copy(); sx = ((x0+x1)/2/W*2-1)*tv*W/H; sy = (1-(y0+y1)/2/H*2)*tv; c[9:12] = cam[9:12] + cam[3:6]*sx + cam[6:9]*sy; tw = tv*(y1-y0)/H; return m.shoot(c, tw, w, h, ns, "flat", weather=WEATHER, fall=False, t=t)
def _noise(x, y, s, seed=0):
    """Soft noise on the ground, 0..1, s metres a cell."""
    R = np.random.RandomState(seed).rand(64, 64).astype(np.float32); u, v = x/s, y/s; i, j = np.floor(u).astype(int), np.floor(v).astype(int); f, g = u-i, v-j; f, g = f*f*(3-2*f), g*g*(3-2*g); q = lambda a, b: R[(j+b) % 64, (i+a) % 64]; return (q(0, 0)*(1-f) + q(1, 0)*f)*(1-g) + (q(0, 1)*(1-f) + q(1, 1)*f)*g
def foot(m, res=.06, z=.30, pad=3.0):
    """How far each spot of ground is from the building's foot: grid, its corner, its step."""
    if getattr(m, "_foot", None) is None:
        T = m.T.reshape(-1, 3, 3); T = T[(T[..., 2].min(1) < z) & (T[..., 2].max(1) > -.05)]; lo = T[..., :2].min((0, 1)) - pad; hi = T[..., :2].max((0, 1)) + pad; w, h = np.ceil((hi-lo)/res).astype(int); g = np.zeros((h, w), np.uint8)
        for t in T: cv2.fillConvexPoly(g, np.round((t[:, :2]-lo)/res).astype(np.int32), 1)
        g = cv2.morphologyEx(g, cv2.MORPH_CLOSE, np.ones((25, 25), np.uint8)); m._foot = (cv2.distanceTransform(1-g, cv2.DIST_L2, 5)*res, lo, res)
    return m._foot
def tread(pl, L, lay, box, zoom, width=1.5, much=.85):
    """The ground round a building's foot goes over into the map's own trodden ground, its rim broken like the map's paint."""
    import paints as PT; mp = lay["map"]; x0, y0, x1, y1 = box; a0, b0, a1, b1 = lay["box"]; a0, b0, a1, b1 = max(a0, x0), max(b0, y0), min(a1, x1), min(b1, y1)
    if a1 <= a0 or b1 <= b0: return
    ys, xs = slice(round((b0-y0)*zoom), round((b1-y0)*zoom)), slice(round((a0-x0)*zoom), round((a1-x0)*zoom)); hh, ww = L[ys, xs].shape[:2]; X, Y = np.meshgrid(a0 + (np.arange(ww)+.5)/zoom, b0 + (np.arange(hh)+.5)/zoom); g = pl.ground(X[..., None], Y[..., None]); gx, gy = g[..., 0].astype(np.float32), g[..., 1].astype(np.float32); D, lo, res = foot(lay["m"]); d = cv2.remap(D.astype(np.float32), ((gx-lay["at"][0]-lo[0])/res).astype(np.float32), ((gy-lay["at"][1]-lo[1])/res).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    n = .55*_noise(gx, gy, .9, 1) + .30*_noise(gx, gy, .38, 2) + .15*_noise(gx, gy, .16, 3); q = np.clip((width*(.35 + 1.15*n) - d)/(.55*width), 0, 1); q = q*q*(3-2*q)*much; (key, tile, col) = mp; tx = PT.ground(*key); S = tx.shape[0]; mppx = 1/33/zoom; k = max(0, int(math.log2(max(1, mppx/(tile/S))))); tx = cv2.resize(tx, (S >> k, S >> k), interpolation=cv2.INTER_AREA); S >>= k; u, v = (gx/tile*S) % S, (-gy/tile*S) % S; t = cv2.remap(np.pad(tx, ((0, 1), (0, 1), (0, 0)), mode="wrap").astype(np.float32), u.astype(np.float32), v.astype(np.float32), cv2.INTER_LINEAR); lit = np.clip(cv2.GaussianBlur(L[ys, xs], (0, 0), 9*zoom).mean(-1, keepdims=True)/max(1e-4, float(np.median(L[ys, xs]))), .25, 1.1); L[ys, xs] = L[ys, xs]*(1-q[..., None]) + t*np.array(col)*WHITE*lit*q[..., None]
def join(pl, layers, zoom=1.0, box=None):
    """The plate with all layers in it, as a finished picture (sRGB 0..1)."""
    x0, y0, x1, y1 = box or (0, 0, pl.W, pl.H); w, h = round((x1-x0)*zoom), round((y1-y0)*zoom); L = pl.lin[y0:y1, x0:x1]; L = cv2.resize(L, (w, h), interpolation=cv2.INTER_CUBIC if zoom > 1 else cv2.INTER_AREA) if zoom != 1 else L.copy(); L = np.maximum(L, 0); glow = np.zeros_like(L)
    for q in layers:
        if q.get("map"): tread(pl, L, q, (x0, y0, x1, y1), zoom)
    for q in layers:
        a0, b0, a1, b1 = q["box"]; X, Y = round((a0-x0)*zoom), round((b0-y0)*zoom); hh, ww = q["own"].shape[:2]; ys, xs = slice(max(0, Y), min(h, Y+hh)), slice(max(0, X), min(w, X+ww)); yq, xq = slice(ys.start-Y, ys.stop-Y), slice(xs.start-X, xs.stop-X); own = q["own"][yq, xq] + q["env"]*q["cov"][yq, xq][..., None]; L[ys, xs] = L[ys, xs]*q["share"][yq, xq] + own; glow[ys, xs] = own
    px = values.pxs(pl.H*zoom, pl.tv); L = L + (G.bloom(glow.astype(np.float32), px) - glow); return fwd(L)
def save(fn, im): cv2.imwrite(fn, (np.clip(im, 0, 1)[..., ::-1]*255 + .5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 93]); print(fn, im.shape)
HV = "<work>/data_heavy/geo/"; A0, FO = "<work>/data_age0/geo/", "<work>/data/geo5t/"
_M = {}
def model(f, player="Blue"):
    """A fortress state (al3, fe1, age01 ...) or an Age 0 building (house, barracks ...)."""
    k = (f, player)
    if k not in _M:
        h = f.startswith("+"); q = f.lstrip("+"); q = q if q[-1].isdigit() else q + "1"; g = HV if h else FO if os.path.exists(FO + f"A_{q}.npz") else A0; _M[k] = R6.Real6(q, player, geo=g)
    return _M[k]
TILT = lambda d: 35 + 35*(d-15)/65
RIG = lambda d, p: (-math.cos(math.radians(p))*d*math.sqrt(.5), -math.cos(math.radians(p))*d*math.sqrt(.5), math.sin(math.radians(p))*d)
PL = dict(south=("citadel/game_view_south.jpg", 37.5, 50.6), dry=("curse-look/t_s7.jpg", 45, None), forest=("curse-look/t_n4.jpg", 45, None), cliff=("curse-look/t_n1.jpg", 45, None), winter=("citadel/game_view_moor.jpg", 37.5, 50.6), volcano=("curse-look/z2.jpg", 45, None), savannah=("curse-look/fsp5_yiel_a.jpg", 50, None), plain=("curse-look/fsp5_yiel_c.jpg", 70, None), start=("curse-look/fsp_build.jpg", 60, None))
def plate(n): f, d, p = PL[n]; return Plate(f, RIG(d, TILT(d) if p is None else p))
def put(pl, f, x, y, player="Blue", ns=3, zoom=1.0, pad=1.35, m=None, t=0.):
    """A building whose middle stands on the ground under picture point x, y."""
    m = m or model(f, player); g = pl.ground(x, y); r = max(abs(m.T[..., 0]).max(), abs(m.T[..., 1]).max()); top = m.top; P = np.array([(g[0]+a*r*pad, g[1]+b*r*pad, z) for a in (-1, 1) for b in (-1, 1) for z in (0, top*1.12)] + [(g[0]-top*1.15*.47, g[1]+top*1.15*.67+0, 0), (g[0]-r-top*.65, g[1]+r+top*.92, 0)]); q = pl.px(P); x0, y0 = np.floor(q.min(0) - 12).astype(int); x1, y1 = np.ceil(q.max(0) + 12).astype(int); o = layer(m, pl, g[:2], (max(0, x0), max(0, y0), min(pl.W, x1), min(pl.H, y1)), ns, zoom, t); o.update(m=m, at=g[:2], map=m.yardmap if hasattr(m, 'yardmap') else None); return o
