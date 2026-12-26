# soil.py : what a field lies in. The tilled ground of a land as one picture that repeats every 8 m: eight ridges that run along it, a metre apart, drawn into
# the land's own earth (the earth of its supplies' beds, ../resource_nodes/bed.py), and the same under snow. And the stone channel that leads the mill's water
# through it, 4 m of it by 1 m. The first row of a picture is the far side; the ridges stand at the half metres.
import sys, os; sys.path.insert(0, os.environ.get('TWB_NODES') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'resource_nodes'))
import numpy as np, cv2, math
from skin import sst, mix, f32, l2s
import ground as gr, light as Lt
METRES = 8.
EARTH = {'yiel': ('sav:Dirt', .92), 'forest': ('cit:7', 1.08), 'citadel': ('cit:7', 1.45), 'hollow': ('vol:2', .66)}
A3 = lambda *v: np.array(v, f32); LUM = A3(.2127, .7152, .0722)


def noise(x, y, cells, seed=0, squeeze=1, metres=METRES, across=None):
    """Soft noise that repeats with the picture: so many cells along it, `squeeze` times as many across. Round .5."""
    r = np.random.default_rng(seed); a, b = cells, max(1, round(cells*squeeze)); g = r.random((b, a)).astype(f32); u = x/metres*a; v = y/(across or metres)*b; i = np.floor(u).astype(int); j = np.floor(v).astype(int); f = u-i; h = v-j; f = f*f*(3-2*f); h = h*h*(3-2*h); G = lambda p, q: g[q % b, p % a]
    return (G(i, j)*(1-f)+G(i+1, j)*f)*(1-h)+(G(i, j+1)*(1-f)+G(i+1, j+1)*f)*h


def clods(x, y, along, across, seed):
    """Lumps of earth, longer along the row: how far inside its lump a place lies (0 at the rim), a number for each lump."""
    r = np.random.default_rng(seed); P = r.random((across, along, 2)).astype(f32); T = r.random((across, along)).astype(f32); u = x/METRES*along; v = y/METRES*across; i = np.floor(u).astype(int); j = np.floor(v).astype(int); d1 = np.full(x.shape, 9., f32); d2 = d1.copy(); t = np.zeros(x.shape, f32)
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            a, b = (i+di) % along, (j+dj) % across; q = P[b, a]; dx = i+di+q[..., 0]-u; dy = j+dj+q[..., 1]-v; d = np.sqrt(dx*dx+dy*dy); n = d < d1; d2 = np.where(n, d1, np.minimum(d2, d)); t = np.where(n, T[b, a], t); d1 = np.where(n, d, d1)
    return d2-d1, t


def slope(z, step):
    """How a height that repeats falls along and across the picture (across: towards its first row)."""
    q = cv2.GaussianBlur(np.pad(z.astype(f32), 16, 'wrap'), (0, 0), 1.2); k = 1/(8*step); return cv2.Sobel(q, cv2.CV_32F, 1, 0, ksize=3)[16:-16, 16:-16]*k, -cv2.Sobel(q, cv2.CV_32F, 0, 1, ksize=3)[16:-16, 16:-16]*k


def earth(name, x, y, turn=(1, 2)):
    """A map's ground, its brush drawn out along the row. Colour, tilt."""
    s = gr.slice_(name); u = x/METRES*turn[0]; v = y/METRES*turn[1]; X = ((u % 1)*1024-.5).astype(f32); Y = (((1-v) % 1)*1024-.5).astype(f32); return cv2.remap(s[..., :3], X, Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP), cv2.remap(s[..., 3:5], X, Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)


def tile(land, n=1024):
    """Linear colour (without the map's paint), tilt (along, across), height 0..1; the snow over it: colour, how much of the ground it hides."""
    x, y = np.meshgrid((np.arange(n)+.5)/n*METRES, METRES-(np.arange(n)+.5)/n*METRES); x, y = x.astype(f32), y.astype(f32); nm, k = EARTH[land]
    wob = (noise(x, y, 5, 1)-.5)*.16+(noise(x, y, 16, 2)-.5)*.12; ridge = .5+.5*np.cos((y+wob-.5)*2*math.pi); body = sst(.02, .92, ridge)**.85                  # a rounded back, a narrow furrow
    rough = sst(.30, .62, noise(x, y, 14, 7, 2)*.6+noise(x, y, 31, 8, 2)*.4); e, t = clods(x, y, 26, 40, 3); e2, t2 = clods(x+.31, y+.17, 60, 88, 4); flank = sst(0, .45, ridge)*sst(1.05, .60, ridge)
    lump = sst(.0, .42, e)*(.35+.65*t)*rough; crumb = sst(.0, .50, e2)*(.4+.6*t2)*(1-.5*rough); h = .72*body+.26*lump*(.30+.70*flank)+.09*crumb; h = np.clip(h*(.90+.20*noise(x, y, 11, 5)), 0, 1); gx, gy = slope(h*.150, METRES/n)
    a, own = earth(nm, x, y); a = a*k; lum = (a @ LUM)[..., None]; m = float(lum.mean()); a = a*(m/np.maximum(lum, 1e-4))**.40                                      # the pebbles in it a little quieter
    top = sst(.48, .95, h); deep = sst(.44, .04, h); c = a*mix(A3(.98, .97, .97), A3(1.36, 1.28, 1.15), top[..., None])*mix(A3(1., 1., 1.), A3(.40, .37, .45), deep[..., None])
    rim = sst(.16, .0, e)*rough*(.25+.75*flank); c = c*(1-.34*rim)[..., None]*(1+.34*(lump-.35)*(.3+.7*flank)+.10*(crumb-.45))[..., None]
    tilt = np.stack([-gx*.80+own[..., 0]*.35, -gy*.80+own[..., 1]*.35], -1)
    # snow: deep in the furrows, thin on the backs, where the dark earth looks through
    s, _ = earth('cit:12', x, y, (1, 1)); s = s*A3(.90, .92, .82); l = s.reshape(-1, 3).mean(0); s = mix(s, l*np.ones_like(s), sst(.06, .20, np.abs((s @ LUM)/float(l @ LUM)-1))[..., None]); q = s*mix(A3(1.03, 1.01, .98), A3(.84, .90, 1.02), sst(.52, .06, h)[..., None])*(1+.16*(lump-.4)*flank)[..., None]; lie = np.clip(1.02-sst(.58, .92, h+(noise(x, y, 23, 9, 2)-.5)*.42)*.94, 0, 1)
    return np.clip(c, .002, .9), np.clip(tilt, -.95, .95), h, np.clip(q, .01, .92), lie


# ── the channel ──
LONG, WIDE = 4., 1.
IN, OUT = .205, .365                                                      # half the water; half of it all


def channel(n=1024):
    """The kerbs, stone by stone: linear colour, tilt, 1 where there is water, 1 where there is anything. The water itself moves: the game draws it."""
    h = n//4; x, y = np.meshgrid((np.arange(n)+.5)/n*LONG, WIDE/2-(np.arange(h)+.5)/h*WIDE); x, y = x.astype(f32), y.astype(f32); r = np.random.default_rng(12); far = np.full(x.shape, -1., f32); tone = np.zeros(x.shape, f32); turn = np.zeros(x.shape, f32)
    for side in (1, -1):
        cut = np.cumsum(r.uniform(.40, .62, 9)); cut = np.r_[0, cut/cut[-1]*LONG]+r.random()*.4
        for i in range(9):
            a, b = cut[i], cut[i+1]; t = r.random(); o = r.normal(0, .010); w = r.normal(0, .012); m = (a+b)/2; dx = np.abs((x-m+LONG/2) % LONG-LONG/2)-(b-a)/2; mid = side*((IN+OUT)/2+o+w*((x-m+LONG/2) % LONG-LONG/2)); dy = np.abs(y-mid)-(OUT-IN)/2*1.02; q = -np.maximum(dx+.004, dy)
            n_ = q > far; far = np.where(n_, q, far); tone = np.where(n_, t, tone); turn = np.where(n_, side, turn)
    wob = (noise(x, y+2, 40, 3, .25, LONG, WIDE)-.5)*.016; d = far+wob; stone = sst(-.002, .006, d); round_ = sst(.0, .045, d); gx, gy = slope(round_*.035, LONG/n)
    s = gr.slice_('cit:14'); u = x/2.; v = (y+.5)/2.; X = ((u % 1)*1024-.5).astype(f32); Y = (((1-v) % 1)*1024-.5).astype(f32); b = cv2.remap(s[..., :3], X, Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP); L = (b @ LUM); L = np.clip(L/float(L.mean()), .6, 1.5)
    c = Lt.albedo_for('#B9B2A2').astype(f32)*(.86+.30*tone)[..., None]*(1+(L-1)*.38)[..., None]; c = c*mix(A3(.70, .68, .74), A3(1.10, 1.08, 1.03), round_[..., None]); c = mix(c, np.minimum(c*A3(1.40, 1.36, 1.26), .9), (sst(.010, .024, d)*sst(.050, .030, d)*sst(.40, .62, noise(x, y+4, 22, 4, .3, LONG, WIDE)))[..., None]*.75)
    ay = np.abs(y); wet = sst(IN+.012, IN-.012, ay+wob); under = A3(.030, .028, .034)*np.ones((h, n, 3), f32); c = mix(under, c, stone[..., None]); any_ = np.maximum(sst(OUT+.040, OUT+.010, ay+wob*2), stone); tilt = np.stack([-gx, -gy], -1)
    return np.clip(c, .002, .9), np.clip(tilt, -.95, .95), wet*(1-stone), any_


b8 = lambda a: (np.clip(a, 0, 1)*255+.5).astype(np.uint8)
def pictures(land, n=1024):
    """Soil, its shape (tilt, height), the snow on it with how much lies there."""
    c, t, h, q, lie = tile(land, n); return b8(l2s(c)), np.dstack([b8(t[..., 0]*.5+.5), b8(t[..., 1]*.5+.5), b8(h)]), np.dstack([b8(l2s(q)), b8(lie)])


def channel_pictures(n=1024): c, t, w, a = channel(n); return b8(l2s(c)), np.dstack([b8(t[..., 0]*.5+.5), b8(t[..., 1]*.5+.5), b8(w), b8(a)])


if __name__ == '__main__':
    out = sys.argv[1]; bgr = lambda a: a[..., ::-1] if a.shape[2] == 3 else a[..., [2, 1, 0, 3]]
    for l in EARTH: a, b, c = pictures(l); [cv2.imwrite('%s/%s_%s.png' % (out, l, k), bgr(v)) for k, v in (('soil', a), ('shape', b), ('soilsnow', c))]; print(l, a.reshape(-1, 3).mean(0).round())
    a, b = channel_pictures(); cv2.imwrite(out+'/channel.png', bgr(a)); cv2.imwrite(out+'/channelshape.png', bgr(b))
