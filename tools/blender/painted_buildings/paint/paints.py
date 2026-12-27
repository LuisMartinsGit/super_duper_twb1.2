"""The paint our buildings wear: brushwork like the maps' own. Every picture is 1024 wide, repeats, and is stored as light in shares of its mean, so that a material's colour stays one number.
usage: paints.py [names]"""
import numpy as np, cv2, ctypes, os, sys, math
S = 1024; D = "<work>/data_heavy/paint/"; LIB = ctypes.CDLL("<work>/heavy/libbrush.so"); FP = ctypes.POINTER(ctypes.c_float); f32 = lambda a: np.ascontiguousarray(a, np.float32); pf = lambda a: a.ctypes.data_as(FP); cf = ctypes.c_float
def noise(cells, seed, aspect=1.0):
    """Soft noise that repeats. cells across; aspect: how many times more cells down."""
    R = np.random.default_rng(seed); a = R.random((max(1, round(cells*aspect)), cells)).astype(np.float32); a = np.pad(a, 3, mode="wrap"); h, w = a.shape; Y, X = np.meshgrid((np.arange(S)+.5)/S*(h-6) + 2.5, (np.arange(S)+.5)/S*(w-6) + 2.5, indexing="ij"); return cv2.remap(a, X.astype(np.float32), Y.astype(np.float32), cv2.INTER_CUBIC)
def fbm(cells, seed, oct_=4, aspect=1.0, gain=.55): o, k, s = 0, 1, 0; [(o := o + noise(cells*2**i, seed+i*7, aspect)*gain**i, s := s + gain**i) for i in range(oct_)]; return o/s
norm = lambda a: (a - a.mean())/a.std()
def paint(guide, dir_, layers, seed, keep=None):
    im = f32(guide.copy()); g = f32(guide); d = f32(dir_); k = pf(f32(keep)) if keep is not None else None
    for i, (n, l0, l1, w0, w1, al, jv, jh, wob, tp) in enumerate(layers): LIB.strokes(S, pf(im), pf(g), pf(d), k, int(n), ctypes.c_uint32(seed*100+i+1), cf(l0), cf(l1), cf(w0), cf(w1), cf(al), cf(jv), cf(jh), cf(wob), cf(tp))
    return im
def lines(im, dir_, n, seed, l0, l1, w=1.2, dark=.6, pale=.35, wander=1., off=.3): LIB.lines(S, pf(im), pf(f32(dir_)), int(n), ctypes.c_uint32(seed), cf(l0), cf(l1), cf(w), cf(dark), cf(pale), cf(wander), cf(off)); return im
def tinted(v, warm, k=.10):
    """Value map and a map that says how warm: rgb."""
    return np.stack([v*(1+k*warm), v*(1+.15*k*warm), v*(1-k*warm)], -1)
def wood():
    """Grain along the picture's width. A tile is 3 m by 3 m."""
    wob = norm(fbm(3, 5, 3, 3)); dir_ = .10*norm(noise(5, 31, 2)); band = norm(cv2.remap(noise(2, 9, 26), *[a.astype(np.float32) for a in np.meshgrid(np.arange(S), np.arange(S))], cv2.INTER_LINEAR)); Y = np.arange(S)[:, None] + wob*16; X = np.tile(np.arange(S)[None], (S, 1)); band = norm(cv2.remap(np.pad(noise(2, 9, 26), ((64, 64), (0, 0)), mode="wrap"), X.astype(np.float32), (Y+64).astype(np.float32), cv2.INTER_LINEAR)); v = 1 + .085*band + .06*norm(fbm(3, 3, 3)); g = tinted(v, norm(fbm(2, 12, 3, 4)), .06)
    im = paint(g, dir_, [(900, 260, 620, 30, 74, .30, .11, .05, .10, .2), (3600, 160, 460, 9, 26, .34, .13, .05, .08, .25), (6000, 90, 360, 3, 7, .30, .16, .06, .06, .3)], 21); lines(im, dir_, 60, 5, 160, 620, 1.1, .42, .25, .25, .03); return im
def bark():
    """Rough logs: longer, deeper strokes along the width."""
    dir_ = .16*norm(noise(6, 41, 2)); Y, X = np.mgrid[0:S, 0:S].astype(np.float32); Y = Y + 26*norm(fbm(4, 8, 3, 2)); b = norm(cv2.remap(np.pad(noise(3, 19, 12), ((96, 96), (0, 0)), mode="wrap"), X, Y+96, cv2.INTER_LINEAR)); v = 1 + .13*b + .07*norm(fbm(3, 13, 3)); g = tinted(v, norm(fbm(3, 15, 3)), .07); im = paint(g, dir_, [(900, 200, 520, 34, 80, .34, .14, .06, .16, .2), (3400, 120, 380, 10, 30, .38, .18, .06, .14, .25), (4200, 70, 240, 3, 8, .30, .2, .06, .1, .3)], 22); lines(im, dir_, 90, 6, 90, 420, 1.6, .55, .35, .7, .08); return im
def thatch():
    """Straw hanging down the picture. A tile is 2.6 m."""
    dir_ = math.pi/2 + .13*norm(noise(7, 51)); X = np.arange(S)[None].astype(np.float32) + 14*norm(fbm(4, 18, 3)); Y = np.tile(np.arange(S, dtype=np.float32)[:, None], (1, S)); c = norm(cv2.remap(np.pad(noise(22, 29, .14), ((0, 0), (64, 64)), mode="wrap"), X+64, Y, cv2.INTER_LINEAR)); v = 1 + .17*c + .10*norm(fbm(3, 23, 3)); g = tinted(v, norm(fbm(3, 25, 3)), .08)
    return paint(g, dir_, [(900, 160, 380, 26, 60, .34, .15, .06, .2, .2), (6500, 120, 330, 6, 16, .42, .24, .07, .2, .3), (11000, 60, 230, 2, 5, .45, .30, .08, .2, .3)], 23)
def cloth():
    """Woven stuff, brushed downwards. A tile is 2.4 m."""
    dir_ = math.pi/2 + .22*norm(noise(4, 61)); v = 1 + .075*norm(fbm(4, 33, 3, .6)) ; g = tinted(v, norm(fbm(3, 35, 3)), .03); return paint(g, dir_, [(700, 200, 520, 40, 100, .28, .08, .03, .3, .25), (2600, 90, 300, 12, 34, .28, .10, .03, .3, .3), (3500, 50, 160, 3, 6, .16, .12, .03, .2, .3)], 24)
def metal():
    """Beaten metal: blotches and slanting strokes. A tile is 2 m."""
    dir_ = .9 + .7*norm(noise(4, 71)); v = 1 + .13*norm(fbm(5, 43, 4)); g = tinted(v, norm(fbm(4, 45, 3)), .10); im = paint(g, dir_, [(1200, 60, 220, 24, 70, .34, .14, .08, .6, .25), (4200, 40, 170, 6, 18, .34, .18, .08, .5, .3)], 25); lines(im, dir_, 40, 9, 40, 200, .9, .3, .5, .4, .8); return im
def plaster():
    """Lime wash laid on with a broad brush. A tile is 4 m."""
    dir_ = .5 + .55*norm(noise(4, 81)); v = 1 + .055*norm(fbm(3, 53, 4)); g = tinted(v, norm(fbm(3, 55, 3)), .035); im = paint(g, dir_, [(900, 180, 460, 40, 110, .26, .06, .03, .6, .25), (3000, 90, 300, 12, 36, .22, .08, .03, .5, .3)], 26); lines(im, dir_, 12, 11, 90, 320, 1.1, .5, .3, 1.6, 1.2); return im
def slate():
    """Roof slate and tile: strokes down the slope. A tile is 2.4 m."""
    dir_ = math.pi/2 + .25*norm(noise(5, 91)); v = 1 + .10*norm(fbm(6, 63, 4)); g = tinted(v, norm(fbm(4, 65, 3)), .07); im = paint(g, dir_, [(1200, 80, 260, 20, 56, .32, .12, .06, .4, .25), (4200, 50, 190, 6, 18, .32, .16, .06, .3, .3)], 27); lines(im, dir_, 30, 13, 40, 160, 1., .4, .4, 1., .5); return im
def hide():
    dir_ = .8 + 1.0*norm(noise(3, 95)); v = 1 + .12*norm(fbm(4, 73, 4)); g = tinted(v, norm(fbm(3, 75, 3)), .08); return paint(g, dir_, [(900, 80, 260, 26, 70, .32, .12, .06, .7, .25), (4200, 40, 150, 5, 14, .32, .18, .07, .5, .3)], 28)
def rust():
    """Iron eaten by rust: dark skin left in patches with ragged edges, orange where it flakes, pits. Nothing in it runs one way, or a beam would look like wood. A tile is 2 m."""
    a = norm(fbm(6, 101, 5)); k = np.clip(.31 + .62*a, 0, 1)[..., None]; o = np.clip(norm(fbm(9, 113, 4)) - .7, 0, 1.2)[..., None]*k; rim = np.exp(-((a - .05)/.16)**2)[..., None]; pit = np.clip(norm(fbm(34, 127, 2)) - 1.15, 0, 1)[..., None]
    g = f32((np.array([.43, .74, 1.02])*(1-k) + np.array([.80, .77, .74])*k)*(1 + o*np.array([.34, .10, -.05]))*(1 - .20*rim)*(1 - .55*pit)*(1 + .10*norm(fbm(6, 121, 3))[..., None])); dir_ = .8 + 1.3*norm(noise(6, 131))
    return paint(g, dir_, [(1500, 26, 80, 18, 46, .30, .12, .05, .7, .25), (7000, 12, 46, 5, 15, .42, .20, .07, .7, .3), (5000, 5, 15, 3, 8, .45, .32, .10, .8, .4)], 31)
def rplate():
    """Rusted plates riveted over each other, rust running down from every rivet. A tile is 2.4 m: three plates across, four rows."""
    im = rust().transpose(1, 0, 2).copy(); Y, X = np.mgrid[0:S, 0:S].astype(np.float32); R = np.random.default_rng(141); rows = 4; h = S/rows; m = np.ones((S, S), np.float32); warm = np.zeros((S, S), np.float32)
    for j in range(rows):
        n = 3 if j % 2 else 2; w = S/n; y = (Y - j*h); inn = (y >= 0) & (y < h); sh = R.uniform(0, w); x = (X - sh) % w; i = ((X - sh)//w).astype(int) % n; tone = R.uniform(.74, 1.24, n)[i]; wob = 2.5*np.sin(Y/23 + j) + 2*np.sin(X/31 + 2*j); ex = np.minimum(x, w-x) + wob*.4; q = tone*(1 - .72*np.exp(-(ex/5.)**2)); q *= 1 + .55*np.exp(-((x + wob*.4 - 13)/5.)**2); q *= 1 - .75*np.exp(-((h - y + wob*.5)/7.)**2); q *= 1 + .45*np.exp(-((y - 9 + wob*.4)/5.)**2); q *= .86 + .28*(1 - y/h)
        for cx in [a for k in range(n) for a in (sh + k*w + 34, sh + k*w + w*.5, sh + k*w + w - 34)]:
            for cy in (34, h - 36): dx = (X - cx + S/2) % S - S/2; dy = y - cy; r = np.hypot(dx, dy); q *= 1 - .60*np.exp(-((np.hypot(dx + 2, dy - 5) - 9)/5.)**2); q = np.where(r < 9.5, q*(1.45 - .05*(dy + dx)), q); warm = np.where(inn, np.maximum(warm, np.exp(-(dx/7.)**2)*np.exp(-np.clip(dy, 0, None)/60.)*(dy > 6)), warm)
        m = np.where(inn, q, m)
    return f32(im*m[..., None]*(1 + warm[..., None]*np.array([.62, .18, -.08])))
M_ = "<project>/Assets/GameData/Scenes/Maps/"; ATL = dict(fsp=M_ + "Fiendstone Pass/Citadel/Textures/Grounds.jpg", thv=M_ + "Trine Hollow_v2/Volcano/Textures/Grounds.jpg", boh=M_ + "Broken Oath/Winter/Textures/Grounds.jpg"); _at = {}
g2l = lambda x: np.where(x <= .04045, x/12.92, ((x+.055)/1.055)**2.4)
def ground(m, i):
    """One of a map's painted grounds, as light (linear)."""
    if m == "yiel": return f32(g2l(cv2.resize(cv2.imread(M_ + f"Yiel Lymwerra/Savannah/Textures/{i}.png"), (S, S), interpolation=cv2.INTER_AREA)[..., ::-1]/255.))
    if m not in _at: _at[m] = cv2.imread(ATL[m])[..., ::-1]
    a = _at[m]; return f32(g2l(a[(i//4)*S:(i//4+1)*S, (i%4)*S:(i%4+1)*S]/255.))
OWN = dict(wood=wood, bark=bark, thatch=thatch, cloth=cloth, metal=metal, plaster=plaster, slate=slate, hide=hide, rust=rust, rplate=rplate); FROM = dict(stone=("fsp", 15), sand=("fsp", 11), block=("thv", 11))
def get(n):
    fn = D + n + ".npy"
    if os.path.exists(fn): return np.load(fn)
    a = OWN[n]() if n in OWN else ground(*FROM[n]); a = f32(a/a.reshape(-1, 3).mean(0)); np.save(fn, a); return a
if __name__ == "__main__":
    import time
    for n in (sys.argv[1:] or list(OWN) + list(FROM)):
        t = time.time(); fn = D + n + ".npy"; os.path.exists(fn) and os.remove(fn); a = get(n); print(n, a.shape, "spread", a.std((0, 1)).round(3), round(time.time()-t, 1), "s", flush=True); cv2.imwrite(D + n + ".png", (np.clip(a*.18, 0, 1)**(1/2.2)*255).astype(np.uint8)[..., ::-1])
