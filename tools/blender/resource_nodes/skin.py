# skin.py (was the first half of paint.py) : colours every texel of a node with the maps' own paintings and colour rules.
# Colours are linear light. The rock, masonry, blade and leaf rules are the ones of the maps' shaders
# (TWBSavannahLook.hlsl, TWBCitadelRock.shader, TWBCitadelStone.shader, TWBVolcanoRock.shader), run here on the CPU.
import ctypes, math, os
import where
import numpy as np, cv2
from numba import njit, prange
from scipy.spatial import cKDTree
from geo import *
from light import albedo_for, SUN

LIB, MORE, MAPS = where.lib('bake'), where.lib('more'), where.MAPS
f32 = np.float32


def ptr(a):
    return a.ctypes.data_as(ctypes.c_void_p)


def s2l(c):
    c = np.asarray(c, f32)
    return np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4).astype(f32)


def l2s(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c*12.92, 1.055*np.maximum(c, 1e-9)**(1/2.4)-.055).astype(f32)


def hexl(h):
    return s2l([int(h[i:i+2], 16)/255 for i in (1, 3, 5)])


def sst(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def mix(a, b, t):
    t = np.asarray(t)
    if t.ndim == 1 and (np.ndim(a) == 2 or np.shape(a) == (3,) or np.shape(b) == (3,)): t = t[:, None]
    return a + (b-a)*t


# ── noise ──
@njit(cache=True, fastmath=True)
def _h2(x, y):
    a = x*.1031; b = y*.1030
    a -= math.floor(a); b -= math.floor(b)
    d = a*(b+33.33) + b*(a+33.33)
    a += d; b += d
    r = (a+b)*a
    return r - math.floor(r)


@njit(cache=True, fastmath=True)
def _n2(x, y):
    ix = math.floor(x); iy = math.floor(y); fx = x-ix; fy = y-iy
    fx = fx*fx*(3-2*fx); fy = fy*fy*(3-2*fy)
    a = _h2(ix, iy); b = _h2(ix+1, iy); c = _h2(ix, iy+1); d = _h2(ix+1, iy+1)
    return (a+(b-a)*fx)*(1-fy) + (c+(d-c)*fx)*fy


@njit(parallel=True, cache=True, fastmath=True)
def noise2(x, y):
    o = np.empty(len(x), np.float32)
    for i in prange(len(x)):
        o[i] = _n2(x[i], y[i])
    return o


@njit(parallel=True, cache=True, fastmath=True)
def fbm2(x, y):
    """The maps' own two octaves round 0.5 (TWBS_Fbm)."""
    o = np.empty(len(x), np.float32)
    for i in prange(len(x)):
        n = _n2(x[i], y[i])*.6 + _n2(x[i]*2.03+17.7, y[i]*2.03+17.7)*.4
        o[i] = .5 + (n-.5)*.85
    return o


@njit(cache=True)
def _h3(i, j, k):
    h = (i*374761393 + j*668265263 + k*2147483647) & 0xffffffff
    h = ((h ^ (h >> 13))*1274126177) & 0xffffffff
    h = h ^ (h >> 16)
    return (h & 0xffff)/65535.


@njit(cache=True)
def _n3(x, y, z):
    i = math.floor(x); j = math.floor(y); k = math.floor(z)
    fx = x-i; fy = y-j; fz = z-k
    fx = fx*fx*(3-2*fx); fy = fy*fy*(3-2*fy); fz = fz*fz*(3-2*fz)
    i = int(i); j = int(j); k = int(k)
    v = 0.
    for a in range(2):
        for b in range(2):
            for c in range(2):
                v += _h3(i+a, j+b, k+c)*(fx if a else 1-fx)*(fy if b else 1-fy)*(fz if c else 1-fz)
    return v


@njit(parallel=True, cache=True)
def _fbm3(P, s, o1, octs):
    o = np.empty(len(P), np.float32)
    for i in prange(len(P)):
        a = .5; t = 0.; w = 0.; f = 1.
        for q in range(octs):
            t += a*_n3(P[i, 0]*s*f+o1+q*7.3, P[i, 1]*s*f+o1*1.7+q*3.1, P[i, 2]*s*f-o1+q*5.7); w += a; a *= .5; f *= 2.07
        o[i] = t/w
    return o


def fbm3(P, s, off=0., octs=3):
    """0..1 round .5"""
    return _fbm3(np.ascontiguousarray(P, np.float64), float(s), float(off), octs)


@njit(parallel=True, cache=True)
def _worley(P, o1, o2, ident):
    for i in prange(len(P)):
        x, y, z = P[i]
        a = math.floor(x); b = math.floor(y); c = math.floor(z)
        d1 = 9.; d2 = 9.; w = 0.
        for l in range(-1, 2):
            for m in range(-1, 2):
                for n in range(-1, 2):
                    u = int(a+l); v = int(b+m); q = int(c+n)
                    dx = u+_h3(u, v, q)-x; dy = v+_h3(u+57, v, q)-y; dz = q+_h3(u, v+113, q)-z
                    d = dx*dx+dy*dy+dz*dz
                    if d < d1: d2 = d1; d1 = d; w = _h3(u, v, q+31)
                    elif d < d2: d2 = d
        o1[i] = math.sqrt(d1); o2[i] = math.sqrt(d2)-math.sqrt(d1); ident[i] = w


def worley(P):
    n = len(P); a = np.empty(n, f32); b = np.empty(n, f32); c = np.empty(n, f32)
    _worley(np.ascontiguousarray(P, np.float64), a, b, c)
    return a, b, c


# ── the maps' paintings ──
_tex = {}


def _load(path, box=None):
    im = cv2.imread(path, cv2.IMREAD_UNCHANGED)
    if im is None: raise FileNotFoundError(path)
    if im.ndim == 2: im = im[..., None].repeat(3, 2)
    im = im[..., :3][..., ::-1]
    if box is not None:
        x, y, w, h = box; im = im[y:y+h, x:x+w]
    return s2l(im.astype(f32)/255)


def tex(name):
    if name in _tex: return _tex[name]
    a, b = name.split(':')
    if a == 'sav': t = _load(MAPS + 'Yiel Lymwerra/Savannah/Textures/%s.png' % b)
    elif a == 'bark': t = _load(MAPS + 'Yiel Lymwerra/Savannah/Textures/Shrub Leaves.png', (520, 520, 488, 488)); t = np.concatenate([t, t[::-1]]); t = np.concatenate([t, t[:, ::-1]], 1)
    else:
        i = int(b); p = {'cit': 'Fiendstone Pass/Citadel', 'vol': 'Trine Hollow_v2/Volcano'}[a]
        t = _load(MAPS + p + '/Textures/Grounds.jpg', ((i % 4)*1024, (i//4)*1024, 1024, 1024))
    t = np.concatenate([t, t[:2]]); t = np.concatenate([t, t[:, :2]], 1)
    _tex[name] = np.ascontiguousarray(t)
    return _tex[name]


def sample(name, u, v):
    """Bilinear, repeating. u, v in tiles; v up."""
    t = tex(name); H, W = t.shape[0]-2, t.shape[1]-2
    x = ((u % 1.0)*W).astype(f32); y = (((1-v) % 1.0)*H).astype(f32)
    n = len(x); w = 4096; h = (n+w-1)//w
    X = np.zeros(w*h, f32); Y = np.zeros(w*h, f32); X[:n] = x; Y[:n] = y
    return cv2.remap(t, X.reshape(h, w), Y.reshape(h, w), cv2.INTER_LINEAR).reshape(-1, 3)[:n]


def tri(name, P, N, tile, off):
    """The painting projected from three sides (Face() in the maps' shaders); z is up here."""
    w = np.abs(N)**6; w /= np.maximum(w.sum(1, keepdims=True), 1e-4)
    q = P/tile + off
    o = np.zeros((len(P), 3), f32)
    for k, (a, b) in enumerate(((1, 2), (0, 2), (0, 1))):
        s = w[:, k] > .004
        if s.any(): o[s] += sample(name, q[s, a], q[s, b])*w[s, k:k+1].astype(f32)
    return o


# ── a node ready for painting ──
class Skin:
    """Texels of one atlas: where they lie on the models and what light they see."""
    def __init__(self, models, uvs, size, rays=18, far=1.1, reach=1.3):
        self.size = size
        self.models = models
        Vs, Fs, uv, mat, comp, smooth, st, part = [], [], [], [], [], [], [], []
        self.comps = []; vb = 0
        for mi, (m, muv) in enumerate(zip(models, uvs)):
            V, F, fm, fc, fs, fst = m.arrays()
            cb = len(self.comps); self.comps += m.comps
            T, Tu, Tm, Tc, Ts, Tst = [], [], [], [], [], []
            for i, f in enumerate(F):
                for k in range(1, len(f)-1):
                    T.append((f[0], f[k], f[k+1])); Tu.append((muv[i][0], muv[i][k], muv[i][k+1])); Tst.append((fst[i][0], fst[i][k], fst[i][k+1]))
                    Tm.append(fm[i]); Tc.append(cb+fc[i]); Ts.append(fs[i])
            Vs.append(V); Fs.append(np.array(T)+vb); uv.append(np.array(Tu, f32)); mat += Tm; comp += Tc; smooth += Ts; st.append(np.array(Tst, f32)); part += [mi]*len(T); vb += len(V)
        self.V = np.concatenate(Vs).astype(f32); self.F = np.concatenate(Fs).astype(np.int32); self.uv = np.concatenate(uv); self.fmat = np.array(mat, np.int32); self.fcomp = np.array(comp, np.int32); self.fsm = np.array(smooth); self.fst = np.concatenate(st); self.fpart = np.array(part, np.int32)
        a, b, c = (self.V[self.F[:, k]] for k in range(3))
        fn = np.cross(b-a, c-a); self.farea = np.linalg.norm(fn, axis=1)/2; self.fn = (fn/np.maximum(2*self.farea[:, None], 1e-12)).astype(f32)
        self.corner_normals()
        W = H = size
        tr = np.empty(W*H, np.int32); bc = np.empty((W*H, 2), f32)
        # v up in the unwrap, first row of the picture at the top
        q = self.uv.copy(); q[..., 1] = 1-q[..., 1]
        LIB.raster(W, H, len(self.F), ptr(np.ascontiguousarray(q.reshape(-1, 6))), ctypes.c_float(reach), ptr(tr), ptr(bc))
        self.at = np.nonzero(tr >= 0)[0]; t = tr[self.at]; w = np.c_[bc[self.at], 1-bc[self.at].sum(1)].astype(f32)
        self.t = t
        g = lambda A: np.einsum('nk,nkj->nj', w, A[t]).astype(f32)
        self.P = g(self.V[self.F]); n = g(self.cn); self.N = np.ascontiguousarray(n/np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)); self.FN = self.fn[t]
        self.ST = g(self.fst); self.mat = self.fmat[t]; self.comp = self.fcomp[t]; self.part = self.fpart[t]
        self.P = np.ascontiguousarray(self.P)
        n = len(t); self.n = n
        self.ao = np.ones(n, f32); self.sky = np.ones(n, f32)
        # every model is lit on its own, one texel in four; the others take it from their neighbours
        thin = np.array([c['thin'] for c in self.comps]); th = thin[self.comp] & (self.N[:, 2] < 0); self.N[th] *= -1; self.N = np.ascontiguousarray(self.N)      # a thin leaf is lit on the side that looks up
        y, x = np.divmod(self.at, W); have = ((x % 2 == 0) & (y % 2 == 0)).astype(np.uint8); trees = [np.nonzero(self.fpart == mi)[0] for mi in range(len(models))]
        def trace(sel):
            for mi, f in enumerate(trees):
                q = sel[self.part[sel] == mi]
                if not len(q) or not len(f): continue
                a = np.empty(len(q), f32); k = np.empty(len(q), f32); LIB.light(ptr(self.V), len(f), ptr(np.ascontiguousarray(self.F[f])), ptr(np.ascontiguousarray(self.P[q])), ptr(np.ascontiguousarray(self.N[q])), len(q), rays, ctypes.c_float(far), ctypes.c_float(0.), ptr(a), ptr(k)); self.ao[q] = a; self.sky[q] = k
        trace(np.nonzero(have)[0]); grid = np.full(W*H, -1, np.int32); grid[self.at] = np.arange(n, dtype=np.int32); comp = np.ascontiguousarray(self.comp, np.int32); oa = np.ones(n, f32); ob = np.ones(n, f32); need = np.zeros(n, np.uint8)
        MORE.spread(W, H, ptr(grid), ptr(comp), ptr(self.N), ptr(have), ptr(self.ao), ptr(self.sky), ptr(oa), ptr(ob), ptr(need), 3, ctypes.c_float(1.7)); r = np.nonzero(need)[0]
        if len(r): self.ao, self.sky = oa, ob; trace(r)
        else: self.ao, self.sky = oa, ob
        self.find_edges()
        C = self.comps
        self.tone = np.array([c['tone'] for c in C], f32)[self.comp]; self.rnd = np.array([c['rnd'] for c in C], f32)[self.comp]; self.kind = np.array([c['kind'] for c in C], np.int32)[self.comp]
        self.pal = np.array([c.get('pal', 0) for c in C], np.int32)[self.comp]
        z = self.V[self.F][..., 2]; lo = np.full(len(C), 9., f32); hi = np.full(len(C), -9., f32)
        np.minimum.at(lo, self.fcomp, z.min(1)); np.maximum.at(hi, self.fcomp, z.max(1)); lo = np.maximum(lo, 0)
        self.g = np.clip((self.P[:, 2]-lo[self.comp])/np.maximum(hi-lo, .05)[self.comp], 0, 1)
        top = np.zeros(len(models), f32); np.maximum.at(top, self.fpart, z.max(1)); self.rise = np.clip(self.P[:, 2]/top[self.part], 0, 1)
        self.ore_distance()
        self.frnd = np.random.default_rng(5).random(len(self.F)).astype(f32)
        self.facet_numbers()

    def corner_normals(self):
        cn = np.repeat(self.fn[:, None], 3, 1).copy()
        for c in np.unique(self.fcomp[self.fsm]):
            f = np.nonzero((self.fcomp == c) & self.fsm)[0]; vi = self.F[f]; u, inv = np.unique(vi, return_inverse=True); inv = inv.reshape(vi.shape)
            acc = np.zeros((len(u), 3)); w = self.fn[f]*self.farea[f, None]
            for k in range(3): np.add.at(acc, inv[:, k], w)
            acc /= np.maximum(np.linalg.norm(acc, axis=1, keepdims=True), 1e-12); cn[f] = acc[inv]
        self.cn = cn.astype(f32)

    def facet_numbers(self):
        """One number per flat face, shared by its triangles."""
        k = np.round(self.fn*9).astype(np.int64); h = (k[:, 0]*73856093 ^ k[:, 1]*19349663 ^ k[:, 2]*83492791 ^ self.fcomp*2654435) & 0x7fffffff
        self.facet = ((h*48271 % 2147483647)/2147483647.).astype(f32)[self.t]

    def grid(self, a, fill=0.):
        im = np.full(self.size*self.size, fill, f32); im[self.at] = a
        return im.reshape(self.size, self.size)

    def soften(self):
        """Takes the grain out of the light, within what is painted."""
        w = self.grid(np.ones(self.n, f32)); k = (5, 5)
        lum = lambda a: (cv2.GaussianBlur(self.grid(a), k, 1.1)/np.maximum(cv2.GaussianBlur(w, k, 1.1), 1e-3)).reshape(-1)[self.at]
        self.ao = lum(self.ao); self.sky = lum(self.sky)

    def find_edges(self):
        nc = len(self.comps); E = [[] for _ in range(nc)]
        key = np.round(self.V*2000).astype(np.int64); _, vid = np.unique(key, axis=0, return_inverse=True); vid = vid.reshape(-1)
        seen = {}
        thin = [c['thin'] for c in self.comps]
        for i, f in enumerate(self.F):
            c = self.fcomp[i]
            if thin[c] or self.fsm[i]: continue
            for k in range(3):
                a, b = f[k], f[(k+1) % 3]; q = (c, min(vid[a], vid[b]), max(vid[a], vid[b]))
                if q in seen:
                    j = seen[q]; n1, n2 = self.fn[i], self.fn[j]; d = float(n1 @ n2)
                    if d < .955:
                        o = self.V[f[(k+2) % 3]]                                   # a ridge, not a groove
                        if n2 @ (o-self.V[a]) < 1e-4: E[c].append(np.r_[self.V[a], self.V[b], unit(n1+n2), min(1., (1-d)*2.6+.25)])
                else: seen[q] = i
        off = np.zeros(nc+1, np.int32); off[1:] = np.cumsum([len(e) for e in E])
        A = np.array([e for l in E for e in l], f32) if off[-1] else np.zeros((1, 10), f32)
        R = np.array([c['edge'] if 'edge' in c else float(np.clip(.050*np.cbrt(np.prod(np.maximum(c['dim'], .02)))+.026, .026, .085)) for c in self.comps], f32)
        self.lit = np.zeros(self.n, f32); self.dark = np.zeros(self.n, f32); self.near = np.full(self.n, 9., f32)
        q = self.P + (.012*(fbm3(self.P, 9., 3.)-.5)*2)[:, None]
        q = np.ascontiguousarray(q, f32); c = np.ascontiguousarray(self.comp, np.int32)
        LIB.edges(ptr(q), ptr(c), self.n, ptr(off), ptr(np.ascontiguousarray(A)), ptr(R), ptr(self.lit), ptr(self.dark), ptr(self.near))

    def ore_distance(self, n=2600):
        self.dore = np.full(self.n, 9., f32); self.uore = np.zeros(self.n, f32); self.dcry = np.full(self.n, 9., f32)
        rng = np.random.default_rng(3)
        for mt, out in ((ORE, self.dore), (CRYSTAL, self.dcry)):
            for mi in range(len(self.models)):
                f = np.nonzero((self.fpart == mi) & (self.fmat == mt))[0]
                if not len(f): continue
                A = self.farea[f]; pick = f[rng.choice(len(f), n, p=A/A.sum())]; r = rng.random((n, 2)); r[r.sum(1) > 1] = 1-r[r.sum(1) > 1]
                a, b, c = (self.V[self.F[pick, k]] for k in range(3)); S = a+(b-a)*r[:, :1]+(c-a)*r[:, 1:]
                S = S[S[:, 2] > -.1]
                s = np.nonzero(self.part == mi)[0]; d, j = cKDTree(S).query(self.P[s], distance_upper_bound=.9, workers=2); ok = np.isfinite(d)
                out[s[ok]] = d[ok]
                if mt == ORE: self.uore[s[ok]] = (S[j[ok], 2]-self.P[s[ok], 2])

    def picture(self, c, back=(0.2, 0.2, 0.2), pad=10):
        """Linear colours to an sRGB picture, bled into the gaps."""
        W = self.size; im = np.zeros((W*W, 3), np.uint8); im[self.at] = np.clip(l2s(c)*255+.5, 0, 255).astype(np.uint8)
        full = np.zeros(W*W, np.uint8); full[self.at] = 1
        im = np.ascontiguousarray(im); full = np.ascontiguousarray(full); LIB.bleed(W, W, 3, ptr(im), ptr(full), pad)
        mean = im[full > 0].mean(0) if full.any() else np.array(back)*255
        im[full == 0] = mean
        return im.reshape(W, W, 3)

    def picture_grey(self, a, pad=10):
        W = self.size; im = np.zeros(W*W, np.uint8); im[self.at] = np.clip(a*255+.5, 0, 255).astype(np.uint8); full = np.zeros(W*W, np.uint8); full[self.at] = 1; im = np.ascontiguousarray(im); LIB.bleed(W, W, 1, ptr(im), ptr(full), pad); return im.reshape(W, W)
