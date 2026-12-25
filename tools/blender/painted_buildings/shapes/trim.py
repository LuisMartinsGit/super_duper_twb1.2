"""Finds the triangles nobody can ever see: buried in a neighbour, inside a wall, under a floor. Working parts are judged on their own, so nothing goes missing when they move."""
import ctypes, math, numpy as np
LIB = ctypes.CDLL("<work>/shapes/paint.so"); F, U8 = ctypes.POINTER(ctypes.c_float), ctypes.POINTER(ctypes.c_ubyte); f32 = lambda a: np.ascontiguousarray(a, np.float32); pf = lambda a: a.ctypes.data_as(F)
def sky(n=72, low=8):
    """Directions spread over the sky, from 8 degrees above the horizon up to straight down on the roof."""
    i = np.arange(n) + .5; z = math.sin(math.radians(low)) + (1-math.sin(math.radians(low)))*i/n; a = i*2.399963; r = np.sqrt(1-z*z); return f32(np.stack([r*np.cos(a), r*np.sin(a), z], 1))
PTS = f32([[1/3, 1/3, 1/3]] + [list(np.roll([.92, .04, .04], k)) for k in range(3)] + [list(np.roll([.48, .48, .04], k)) for k in range(3)] + [list(np.roll([.66, .17, .17], k)) for k in range(3)] + [list(np.roll([.70, .26, .04], k)) for k in range(3)] + [list(np.roll([.26, .70, .04], k)) for k in range(3)] + [list(np.roll([.44, .44, .12], k)) for k in range(3)])
g = 9; GRID = f32([[ (i+1/3)/(g+0.), (j+1/3)/(g+0.), 1-(i+j+2/3)/(g+0.)] for i in range(g) for j in range(g-i) if i+j < g]); GRID = GRID[(GRID > 0).all(1)]
PI = ctypes.POINTER(ctypes.c_int)
SEEZ = ctypes.CDLL("<work>/shapes/seez.so"); _Z = {}
def front(t, c, d, rad, W, H, hit):
    """Marks what a parallel view along -d meets first in each of its pixels."""
    r = np.cross(-d, [0, 0, 1]); r /= np.linalg.norm(r); u = np.cross(r, -d); z, i = _Z.setdefault((W, H), (np.empty(W*H, np.float32), np.empty(W*H, np.int32))); h = np.zeros(len(t), np.uint8); SEEZ.zsee(len(t), pf(t), pf(f32(c)), pf(f32(r)), pf(f32(u)), pf(f32(d)), ctypes.c_float(rad), W, H, h.ctypes.data_as(U8), pf(z), i.ctypes.data_as(PI)); hit |= h > 0
def seen_by_cameras(t, W=960, H=1080):
    """Third look, pixel by pixel from all around: whatever a camera hits first stays, so no crack between two stones ever opens onto nothing."""
    LIB.build(len(t), pf(t)); hit = np.zeros(len(t), bool); lo, hi = t.reshape(-1, 3).min(0), t.reshape(-1, 3).max(0); c = (lo+hi)/2; rad = np.linalg.norm(hi-lo)/2*1.02; X, Y = np.meshgrid((np.arange(W)+.5)/W*2-1, 1-(np.arange(H)+.5)/H*2); out = np.zeros(W*H, np.int32)
    for k, p in enumerate((9, 24, 38, 47, 60, 78)):
        for a in range(24):
            az, pi_ = math.radians(a*15 + k*2.5 + 1.3), math.radians(p); d = np.array([math.sin(az)*math.cos(pi_), -math.cos(az)*math.cos(pi_), math.sin(pi_)]); front(t, c, d, rad, W, H, hit)
    return hit
def visible(T, mover):
    T = f32(T); n = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); n = f32(n/np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)); D = sky(); out = np.zeros(len(T), bool)
    for m in np.unique(mover):
        q = np.where(mover == m)[0]; t, nn = f32(T[q]), f32(n[q]); LIB.build(len(q), pf(t)); o = np.zeros(len(q), np.uint8); LIB.seen(len(q), pf(t), pf(nn), len(D), pf(D), len(PTS), pf(PTS), o.ctypes.data_as(U8))
        ar = np.linalg.norm(np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]), axis=1)/2; big = np.where((o == 0) & (ar > .012))[0]                       # a second, denser look at every larger face that seems hidden
        if len(big): D2 = sky(120, 6); o2 = np.zeros(len(big), np.uint8); t2, n2 = f32(t[big]), f32(nn[big]); LIB.seen(len(big), pf(t2), pf(n2), len(D2), pf(D2), len(GRID), pf(GRID), o2.ctypes.data_as(U8)); o[big] = o2
        out[q] = o > 0
        out[q[seen_by_cameras(t)]] = True
    return out
def visible2(T):
    """Quicker, for wreckage: what 144 cameras see stays, larger faces they missed get a second look with rays, crumbs nobody saw go."""
    T = f32(T); out = seen_by_cameras(T); n = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); a = np.linalg.norm(n, axis=1); n = f32(n/np.maximum(a, 1e-12)[:, None]); q = np.where(~out & (a/2 > .0016))[0]
    if len(q): D = sky(54, 8); o = np.zeros(len(q), np.uint8); t, nn = f32(T[q]), f32(n[q]); LIB.seen(len(q), pf(t), pf(nn), len(D), pf(D), 10, pf(f32(PTS[:10])), o.ctypes.data_as(U8)); out[q[o > 0]] = True
    return out
