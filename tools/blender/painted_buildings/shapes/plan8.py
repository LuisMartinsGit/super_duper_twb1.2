"""How a fortress goes up. One number, the progress of the building work from 0 to 1, places every piece; nothing runs on its own clock, so the site stands still when nobody works on it.
A table with one row per piece says when it comes, how long it is on its way, from where, turned how far, and how it arrives. Things that hang on a crane or are lifted as a whole also follow a moving frame (a bone)."""
import os, json, math, random, sys, time
os.environ.setdefault("GEO5", "<work>/data/geo5t/")
import numpy as np
B8 = "<work>/data/build/"
def es(a, b, x): t = np.clip((np.asarray(x, float)-a)/(b-a), 0, 1); return t*t*(3-2*t)
def qmul(a, b): w, x, y, z = np.moveaxis(a, -1, 0); W, X, Y, Z = np.moveaxis(b, -1, 0); return np.stack([w*W-x*X-y*Y-z*Z, w*X+x*W+y*Z-z*Y, w*Y-x*Z+y*W+z*X, w*Z+x*Y-y*X+z*W], -1)
def qvec(W):
    """Quaternions for turns given as axis times angle."""
    a = np.linalg.norm(W, axis=-1); k = np.where(a > 1e-9, np.sin(a/2)/np.maximum(a, 1e-9), .5); return np.concatenate([np.cos(a/2)[..., None], W*k[..., None]], -1)
def qrot(q, v): w, u = q[:, :1], q[:, 1:]; t = 2*np.cross(u, v); return v + w*t + np.cross(u, t)
qz = lambda a: np.array([math.cos(a/2), 0, 0, math.sin(a/2)])
FALL, SLAM, GLIDE, GROW, EVEN = 0, 1, 2, 3, 4
def ease(k, u):
    """How far along its way a piece is. Falls and blows speed up and stop dead; gliding starts and ends softly; growing slows down; even is even."""
    return np.choose(k, [u**1.9, np.clip(u/.92, 0, 1)**3.2, u*u*(3-2*u), 1-(1-u)**2, u])
class Table:
    COLS = dict(c=3, t0=1, d=1, D=3, W=3, arc=1, swirl=1, g=3, ease=1, fade=1, t1=1, d1=1, bone=1, glow=1, E=3, kind=1)
    def __init__(s, n): s.n = n; s.c, s.D, s.W, s.g = np.zeros((n, 3)), np.zeros((n, 3)), np.zeros((n, 3)), np.ones((n, 3)); s.t0, s.d, s.arc, s.swirl, s.fade, s.glow = np.full(n, -1.), np.full(n, .01), np.zeros(n), np.zeros(n), np.zeros(n), np.zeros(n); s.ease, s.bone = np.zeros(n, int), np.zeros(n, int); s.t1, s.d1 = np.full(n, 9.), np.full(n, .02); s.E = np.tile([0., 0, -.35], (n, 1)); s.kind = np.zeros(n, int)          # kind: 0 new, 1 only there in the ruin, 2 old stone that comes out clean
    def put(s, m, **k):
        """Same or per-piece values for the pieces m (mask or numbers)."""
        for a, v in k.items(): getattr(s, a)[m] = v
    def join(s, o):
        for a in s.COLS: setattr(s, a, np.concatenate([getattr(s, a), getattr(o, a)]))
        s.n += o.n
    def frames(s, V, bones):
        """Size, turn, place of every piece at progress V, whether it is there, and how much it glows on the way."""
        u = np.clip((V-s.t0)/s.d, 0, 1); e = ease(s.ease, u); r = 1-e; S = s.g + (1-s.g)*e[:, None]; f = np.where(s.fade > 0, np.clip(u/np.maximum(s.fade, 1e-6), 0, 1), 1.); v = np.clip((V-s.t1)/s.d1, 0, 1); S = S*(f*(1-v))[:, None]; Q = qvec(s.W*r[:, None]); O = s.c + s.D*r[:, None]; O[:, 2] += s.arc*4*e*r; O += s.E*(v*v)[:, None]; on = (V >= s.t0) & (v < 1)
        m = s.swirl != 0
        if m.any(): a = s.swirl[m]*r[m]; ca, sa = np.cos(a), np.sin(a); x, y = O[m, 0].copy(), O[m, 1].copy(); O[m, 0], O[m, 1] = x*ca - y*sa, x*sa + y*ca; Q[m] = qmul(np.stack([np.cos(a/2), 0*a, 0*a, np.sin(a/2)], 1), Q[m])
        ZS = np.ones(s.n)
        if bones:
            q, o, z = (np.array(x) for x in zip(*[b(V) for b in bones])); m = s.bone > 0; k = s.bone[m]-1; O[m] = qrot(q[k], O[m]*np.stack([0*z[k]+1, 0*z[k]+1, z[k]], 1)) + o[k]; Q[m] = qmul(q[k], Q[m]); ZS[m] = z[k]
        return S, Q, O, ZS, on, s.glow*4*u*(1-u)
class Site:
    """The pieces of one fortress with their table, bones, lamps, fires and dust."""
    def __init__(s, f):
        s.f, s.k3 = f, f[:2]; z = np.load(B8 + f + ".npz"); j = json.load(open(B8 + f + ".json")); s.T, s.N, s.U, s.P = (z[k].astype(float) if k != "P" else z[k].astype(int) for k in "TNUP"); s.pieces = [tuple(p) for p in j["pieces"]]; s.meta = j; s.part = np.array([p[5] for p in s.pieces]); s.course = np.array([p[6] for p in s.pieces]); s.index(); s.tab = Table(len(s.pieces)); s.tab.c = s.c.copy(); s.bones, s.bone_names, s.dust, s.sparks, s.lights, s.fires = [], [], [], [], [], []
    def index(s): b = np.array([p[3] for p in s.pieces]); s.lo, s.hi = b[:, :3], b[:, 3:]; s.c = (s.lo+s.hi)/2; s.mt, s.nm, s.gp = (np.array([p[i] for p in s.pieces]) for i in (0, 1, 2))
    def add(s, T, N, U, P, pieces, tab): s.T, s.N, s.U = (np.concatenate([a, b]) for a, b in ((s.T, T), (s.N, N), (s.U, U))); s.P = np.concatenate([s.P, P + len(s.pieces)]); s.pieces += pieces; s.tab.join(tab); s.index()
    def bone(s, name, fn): s.bones.append(fn); s.bone_names.append(name); return len(s.bones)
    def group(s, *g): return np.isin(s.gp, g)
    def like(s, g): return np.char.startswith(s.gp, g)
    def at(s, V, T=None, N=None):
        S, Q, O, Z, on, gl = s.tab.frames(V, s.bones); k = np.repeat(s.P, 3); v = (s.T if T is None else T).reshape(-1, 3) - s.tab.c[k]; x = qrot(Q[k], v*S[k]*np.stack([0*Z[k]+1, 0*Z[k]+1, Z[k]], 1)) + O[k]; n = qrot(Q[k], (s.N if N is None else N).reshape(-1, 3)); return x.reshape(-1, 3, 3), n.reshape(-1, 3, 3), on[s.P], gl[s.P]
