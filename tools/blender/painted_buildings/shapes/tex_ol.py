"""New textures for the ruin and the Age 0 shelter, drawn in the flat manner of the game's packs: mossy rock, moss, straw thatch, patched cloth, a hand-painted banner, bark. The mud is the game's own picture; the bark comes from its savannah map."""
import numpy as np, cv2, math
from tex_fe import noise, samp, UV, rep, poly, ramp, S
from PIL import Image
SAV = "<project>/Assets/GameData/Scenes/Maps/Yiel Lymwerra/Savannah/Textures/"
rgb = lambda r, g, b: np.array([b, g, r], np.float32)
def moss_on(a, cover, seed, big=5):
    """Flat olive patches with ragged rims laid over a picture, the way the pack paints moss on its walls. cover = share of the picture that ends up green."""
    u, v = UV; W = lambda k, s_: noise(S, k, k, s_, 3); w1, w2 = W(7, seed+1), W(7, seed+2); x1, x2 = W(31, seed+11), W(31, seed+12); uu, vv = u + .10*(w1-.5) + .030*(x1-.5), v + .10*(w2-.5) + .030*(x2-.5); f = .72*samp(noise(S, big, big, seed, 2), uu, vv) + .28*samp(noise(S, 17, 17, seed+3, 2), uu, vv); t = np.quantile(f, 1-cover); m = np.clip((f-t)*90 + .5, 0, 1); q = np.clip((f-t)*9, 0, 1)
    cols = [rgb(63, 62, 43), rgb(76, 74, 50), rgb(90, 86, 57), rgb(107, 100, 68)]; k = np.clip((.70*samp(noise(S, 9, 9, seed+5, 3), uu, vv) + .30*q)*5.0 - .55, 0, 3.0); i = np.floor(k).astype(int).clip(0, 3); g = cv2.GaussianBlur(np.stack(cols)[i], (0, 0), 1.0); rim = np.clip(1 - np.abs(f-t-.006)*60, 0, 1)*.45; g = g*(1-rim[..., None]*.55); return a*(1-m[..., None]) + g*m[..., None]
def rockm(seed=8):
    """The same old stone with moss on about half of it: for faces that look up."""
    import texs3; a = texs3.rock().astype(np.float32); return np.clip(moss_on(a, .36, seed), 0, 255).astype(np.uint8)
def rockw(seed=21):
    """The same old stone, weathered: long dark run-off stains, pale lichen, a little moss in the pits. For faces that stand upright in the ruin."""
    import texs3; a = texs3.rock().astype(np.float32); u, v = UV; st = noise(S, 26, 3, seed, 3, .55)*.6 + noise(S, 60, 5, seed+1, 2)*.4; a *= (1 - .26*np.clip((st-.54)*5, 0, 1))[..., None]; x1, x2 = noise(S, 37, 37, seed+4, 2), noise(S, 37, 37, seed+5, 2); l = samp(noise(S, 13, 13, seed+2, 2), u + .035*(x1-.5), v + .035*(x2-.5)); m = np.clip((l - np.quantile(l, .94))*60, 0, 1)[..., None]*.50; a = a*(1-m) + rgb(150, 146, 122)*m; return np.clip(moss_on(a, .055, seed+7, 7), 0, 255).astype(np.uint8)
def moss(seed=8): return np.clip(moss_on(np.full((S, S, 3), 60, np.float32), .9999, seed), 0, 255).astype(np.uint8)
def thatch(seed=14):
    """One course of straw, seen from outside: dark where it comes out from under the course above, pale and ragged at its lower edge. Repeats sideways only; v runs from the top of the course to its edge."""
    R = np.random.default_rng(seed); u, v = UV; a = np.ones((S, S, 3), np.float32)*rgb(150, 112, 62); a *= (.80 + .36*samp(noise(S, 90, 2, seed, 2), u, v))[..., None]; pal = [rgb(226, 188, 118), rgb(206, 164, 96), rgb(184, 140, 78), rgb(158, 116, 62), rgb(238, 208, 146), rgb(132, 96, 52), rgb(196, 160, 104)]; pr = [.18, .24, .20, .14, .10, .08, .06]
    for i in range(2300):                                                      # stalks, a few crossing the others
        x, y0 = R.uniform(0, S), R.uniform(-.25, .82)*S; L = R.uniform(.22, .75)*S; d = R.normal(0, .035) if R.random() < .9 else R.normal(0, .16); c = pal[R.choice(7, p=pr)]*R.uniform(.88, 1.10); w = int(R.choice([2, 3, 4, 5], p=[.25, .35, .28, .12])); y1 = min(S*1.02, y0+L)
        for ox in (-S, 0, S): cv2.line(a, (int((x+ox)*8), int(y0*8)), (int((x+ox+d*(y1-y0))*8), int(y1*8)), [float(q) for q in c], w, cv2.LINE_AA, 3)
    for i in range(46):                                                        # small dark gaps
        x, y, L = R.uniform(0, S), R.uniform(.15, .9)*S, R.uniform(40, 150); poly(a, [(x-3, y), (x+4, y+L*.3), (x+1, y+L), (x-4, y+L*.5)], rgb(84, 58, 32), .75)
    k = .52 + .56*np.clip(v/.34, 0, 1)**.8; k *= 1 + .10*np.clip((v-.72)/.2, 0, 1); a *= k[..., None]; e = np.clip((v-.945)*60, 0, 1)[..., None]; dots = noise(S, 110, 60, seed+3, 1); a = a*(1-e) + e*(rgb(204, 166, 104)*(.55 + .75*(dots > .52))[..., None]); return np.clip(a, 0, 255).astype(np.uint8)
def cloth0(seed=17):
    """Coarse cloth sewn together from pieces, near white so that a colour can be laid on it."""
    R = np.random.default_rng(seed); u, v = UV; a = np.full((S, S, 3), 206, np.float32); a *= (.90 + .16*noise(S, 4, 4, seed, 4) + .05*(noise(S, 14, 3, seed+1, 3)-.5))[..., None]; a *= (1 + .030*np.sign(np.sin(2*np.pi*120*u)) + .030*np.sign(np.sin(2*np.pi*120*v)))[..., None]
    def seam_(x0, y0, x1, y1, n):
        d = np.array([x1-x0, y1-y0]); L = np.hypot(*d); d = d/L; q = np.array([-d[1], d[0]]); poly(a, [(x0+q[0]*3, y0+q[1]*3), (x1+q[0]*3, y1+q[1]*3), (x1-q[0]*3, y1-q[1]*3), (x0-q[0]*3, y0-q[1]*3)], (92,)*3, .55)
        for i in range(n): c = np.array([x0, y0]) + d*L*(i+.5)/n; poly(a, [c + q*13 + d*3, c - q*13 + d*7, c - q*13 + d*1, c + q*13 - d*3], (112,)*3, .75)
    for y, b in ((.29, .0), (.72, .015)): seam_(0, y*S, S, (y+b)*S, 30)
    seam_(.61*S, 0, .61*S, .29*S, 9); seam_(.24*S, .29*S, .25*S, .72*S, 13); seam_(.80*S, .735*S, .80*S, S, 8)
    for x, y, w, h, r, k in ((.40, .47, .22, .17, 7, 1.12), (.83, .52, .15, .19, -9, .84), (.13, .12, .17, .13, 12, .88), (.50, .86, .20, .12, -5, 1.10)):
        c, s_ = math.cos(math.radians(r)), math.sin(math.radians(r)); P = [(x*S + (dx*c - dy*s_)*S, y*S + (dx*s_ + dy*c)*S) for dx, dy in ((-w/2, -h/2), (w/2, -h/2), (w/2, h/2), (-w/2, h/2))]; poly(a, P, (min(255, 198*k),)*3, .85); [seam_(*P[i], *P[(i+1) % 4], 7 if i % 2 == 0 else 5) for i in range(4)]
    a *= (1 - .16*np.clip((noise(S, 5, 5, seed+7, 4)-.58)*7, 0, 1))[..., None]
    return np.clip(a, 0, 255).astype(np.uint8)
def banner0(seed=6):
    """Banner of people who have only just found the place: the old builders' mark, three rings round a cup, painted by hand on coarse cloth. White takes the player's colour. 1 wide, 2 tall."""
    R = np.random.default_rng(seed); h, w = 2048, 1024; yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); n1 = cv2.resize(noise(S, 4, 8, seed, 4), (w, h)); a = np.full((h, w), 214, np.float32)*(.90 + .16*n1); a *= 1 + .03*np.sign(np.sin(xx*.75)) + .03*np.sign(np.sin(yy*.75)); cx, cy = w/2, 690; dx, dy = xx-cx, yy-cy; an = np.arctan2(dy, dx); r = np.hypot(dx, dy); wob = (8*np.sin(2*an+1) + 4*np.sin(5*an+2) + 14*(n1-.5))*np.clip(r/260, .15, 1); r = r + wob; dry = cv2.resize(noise(S, 40, 90, seed+3, 2), (w, h)); ink = np.zeros((h, w), np.float32)
    for r0, t in ((330, 25), (222, 23), (120, 21)): ink = np.maximum(ink, np.clip((t - np.abs(r-r0))/4 + .5, 0, 1))
    ink = np.maximum(ink, np.clip((46-r)/4 + .5, 0, 1))
    for y0, t in ((1170, 22), (1262, 20), (1354, 18)): ink = np.maximum(ink, np.clip((t - np.abs(yy - y0 - 10*np.sin(xx*.011+y0) - 12*(n1-.5)))/4 + .5, 0, 1)*np.clip((w*.40 - np.abs(dx) + 14*(n1-.5))/6, 0, 1))
    ink *= np.where(dry > .60, .45, 1.0); a = a*(1-ink*.92) + 34*ink*.92
    for x0 in (26, w-26): a = np.where(np.abs(xx-x0) < 3, 110, a); a = np.where((np.abs(xx-x0) < 12) & ((yy % 64) < 10), 120, a)
    return np.repeat(np.clip(cv2.resize(a, (S, S), interpolation=cv2.INTER_AREA), 0, 255)[..., None], 3, 2).astype(np.uint8)
def fur(seed=2):
    """Pelt: the fibre picture from the savannah map, made to repeat."""
    a = np.asarray(Image.open(SAV + "Shrub Leaves.png").convert("RGB"))[520:1016, 520:1016, ::-1].astype(np.float32); a = a.transpose(1, 0, 2); n = a.shape[0]; b = n//6
    def wrap(x): m = x[:n-b].copy(); t = np.linspace(0, 1, b)[:, None, None]; m[:b] = x[:b]*t + x[n-b:]*(1-t); return m
    a = wrap(a); a = wrap(a.transpose(1, 0, 2)).transpose(1, 0, 2); return np.clip(cv2.resize(a, (S, S), interpolation=cv2.INTER_CUBIC), 0, 255).astype(np.uint8)
def bark(seed=9):
    """Bark: long plates with dark cracks between them, running along the trunk (u)."""
    R = np.random.default_rng(seed); u, v = UV; n = 150; P = R.random((n, 2)); w1, w2 = noise(S, 6, 18, 51, 3), noise(S, 6, 18, 52, 3); uu, vv = (u + .05*(w1-.5)) % 1, (v + .030*(w2-.5)) % 1; best = np.full((2, S, S), 9., np.float32); idn = np.zeros((S, S), int)
    for i in range(n):
        dx, dy = np.abs(uu-P[i, 0]), np.abs(vv-P[i, 1]); d = np.hypot(np.minimum(dx, 1-dx)*.24, np.minimum(dy, 1-dy)).astype(np.float32); q = d < best[0]; best[1] = np.where(q, best[0], np.minimum(best[1], d)); idn = np.where(q, i, idn); best[0] = np.where(q, d, best[0])
    gap = (best[1]-best[0])*S; k = R.uniform(.80, 1.16, n)[idn]*(.86 + .26*noise(S, 5, 90, seed+3, 2)); k *= .30 + .70*np.clip(gap/15, 0, 1)**.7; k *= 1 + .10*np.clip(1-np.abs(gap-20)/9, 0, 1); return np.clip(rgb(122, 100, 78)*k[..., None], 0, 255).astype(np.uint8)
PROC = dict(rockm=rockm, rockw=rockw, moss=moss, thatch=thatch, cloth0=cloth0, banner0=banner0, bark=bark, fur=fur)
if __name__ == "__main__":
    o = {n: f() for n, f in PROC.items()}; q = lambda a, t=1: cv2.resize(np.tile(a, (t, t, 1)), (470, 470), interpolation=cv2.INTER_AREA); L = [q(o["rockm"], 2), q(o["rockw"], 2), q(o["moss"], 2), q(np.tile(o["thatch"], (2, 2, 1))), q(o["cloth0"]), cv2.resize(o["banner0"], (235, 470), interpolation=cv2.INTER_AREA), q(o["bark"], 2), q(o["fur"], 2)]
    L[5] = np.concatenate([L[5], np.full((470, 235, 3), 90, np.uint8)], 1); cv2.imwrite("/tmp/tol.png", np.concatenate([np.concatenate(L[:4], 1), np.concatenate(L[4:], 1)], 0))
