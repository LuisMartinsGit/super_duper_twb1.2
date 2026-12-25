# ground.py : a piece of each map's own ground, laid the way TWBPaintedGround.hlsl lays it, with the node's bed worked into it.
import numpy as np, cv2, math, os
from skin import MAPS, s2l, fbm2, noise2, sst, f32, worley
_c = {}
PAINT = {'yiel': (.853, .870, .849), 'forest': (.870, .905, .790), 'citadel': (.867, .891, .787), 'hollow': (.981, .960, .916)}


def slice_(name):
    """Colour (linear), tilt, height of one of the maps' grounds."""
    if name in _c: return _c[name]
    a, b = name.split(':')
    if a == 'sav':
        c = cv2.imread(MAPS+'Yiel Lymwerra/Savannah/Textures/%s.png' % b)[..., 2::-1]; p = MAPS+'Yiel Lymwerra/Savannah/Textures/%s Normal.png' % b
        if os.path.exists(p): t = (cv2.imread(p)[..., 2::-1].astype(f32)/255*2-1)[..., :2]*.8
        else: q = np.pad(cv2.cvtColor(c, cv2.COLOR_RGB2GRAY).astype(f32)/255, 16, 'wrap'); q = cv2.GaussianBlur(q, (0, 0), 3.); t = np.clip(np.stack([-cv2.Sobel(q, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(q, cv2.CV_32F, 0, 1, ksize=3)], -1)[16:-16, 16:-16]*3.2, -.5, .5)      # no relief at hand: read it from the picture
        g = cv2.cvtColor(c, cv2.COLOR_RGB2GRAY).astype(f32)/255; h = np.clip(.5+(g-cv2.blur(g, (161, 161), borderType=cv2.BORDER_WRAP if False else cv2.BORDER_REFLECT))*2.2, 0, 1)
    else:
        i = int(b); p = MAPS+{'cit': 'Fiendstone Pass/Citadel', 'vol': 'Trine Hollow_v2/Volcano'}[a]+'/Textures/'; c = cv2.imread(p+'Grounds.jpg')[(i//4)*1024:(i//4+1)*1024, (i % 4)*1024:(i % 4+1)*1024, ::-1]; r = cv2.imread(p+'Grounds Relief.png')[(i//4)*512:(i//4+1)*512, (i % 4)*512:(i % 4+1)*512, ::-1].astype(f32)/255; r = cv2.resize(r, (1024, 1024), interpolation=cv2.INTER_LINEAR); t = (r[..., :2]*2-1)*.85; h = r[..., 2]
    _c[name] = np.concatenate([s2l(c.astype(f32)/255), t, h[..., None]], 2).astype(f32); return _c[name]


def lay(name, x, y, tile, turn=0., off=(0., 0.)):
    """The slice over the metres x, y (y up), as six layers."""
    t = slice_(name); c, s = math.cos(turn), math.sin(turn); u = (c*x-s*y)/tile+off[0]; v = (s*x+c*y)/tile+off[1]; X = ((u % 1)*1024-.5).astype(f32); Y = (((1-v) % 1)*1024-.5).astype(f32)
    a = cv2.remap(t[..., :3], X, Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP); b = cv2.remap(t[..., 3:], X, Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP); return np.concatenate([a, b], 2)


def cover(g, t, w, edge, k=1.):
    """A cover fills the low places first, so it breaks along tufts and stones."""
    e = (t[..., 5]-g[..., 5])*.55+w*2-1; f = (sst(-edge, edge, e)*sst(0, .06, w))[..., None]; t = t.copy(); t[..., :3] *= k; return g+(t-g)*f


N = lambda x, y, s, o=0.: fbm2((x*s+o).ravel(), (y*s-o).ravel()).reshape(x.shape)
R = lambda x, y, at, r, wob=.5, o=0.: (np.abs(x-at[0])**2.5+np.abs(y-at[1])**2.5)**.4/r+(N(x, y, .62, 3.7+o)-.5)*wob*2.2+(N(x, y, 1.9, 9.1+o)-.5)*wob*.9


def ground(land, x, y, nodes=(), seed=0., raw=False):
    """Linear colour, tilt (x, y), glow. nodes = [((x, y), resource)]"""
    o = seed; n1 = N(x, y, .16, 1.3+o); n2 = N(x, y, .23, 6.1+o)
    if land == 'yiel':
        g = lay('sav:Earth', x, y, 9.); g = cover(g, lay('sav:Straw', x, y, 8.), sst(.40, .60, n1), .22); g = cover(g, lay('sav:Dirt', x, y, 7.4), sst(.60, .74, n2)*.9, .25)
    elif land == 'forest':
        g = lay('cit:0', x, y, 9.); g = cover(g, lay('cit:2', x, y, 8.4), sst(.46, .66, n1), .30); g = cover(g, lay('cit:1', x, y, 8.), sst(.58, .72, n2), .34)
    elif land == 'citadel':
        g = lay('cit:14', x, y, 11.); g = cover(g, lay('cit:3', x, y, 8.8), sst(.50, .68, n1)*.92, .30); g = cover(g, lay('cit:4', x, y, 11.5), sst(.56, .74, n2), .50)
    else:
        g = lay('vol:0', x, y, 10.5); g = cover(g, lay('vol:2', x, y, 11.), sst(.46, .64, n1), .34); g = cover(g, lay('vol:3', x, y, 8.6), sst(.60, .72, n2), .34)
    glow = np.zeros(x.shape, f32)
    for at, res in nodes:
        near = (abs(x-at[0]) < 3.6) & (abs(y-at[1]) < 3.6)
        if not near.any(): continue
        ys, xs = np.nonzero(near); q = (slice(ys.min(), ys.max()+1), slice(xs.min(), xs.max()+1)); X, Y = x[q], y[q]; h = g[q]; r = R(X, Y, at, 1., .42, at[0]*3.1+at[1])
        k = {'supply': 2.15, 'iron': 1.95, 'veilstone': 1.75}[res]; w = sst(k+.55, k-.75, r); far = sst(k+1.0, k-.3, r)
        h[..., :3] *= (1-.10*far)[..., None]
        if land == 'yiel': h = cover(h, lay('sav:Dirt' if res != 'veilstone' else 'sav:Earth', X, Y, 7.4), w, .28, 1. if res != 'supply' else .92)
        elif land == 'forest': h = cover(h, lay('cit:7' if res == 'supply' else 'cit:1', X, Y, 8.), w*(.95 if res == 'supply' else .86), .38, 1.08)
        elif land == 'citadel': h = cover(h, lay('cit:7' if res == 'supply' else 'cit:5' if res == 'iron' else 'cit:6', X, Y, 8. if res == 'supply' else 9. if res == 'iron' else 13.5), w*(.80 if res != 'supply' else .92), .40, 1.45 if res == 'supply' else .95)
        else: h = cover(h, lay('vol:2' if res == 'supply' else 'vol:3' if res == 'iron' else 'vol:0', X, Y, 9. if res == 'supply' else 8.6), w*.92, .36, .66 if res == 'supply' else 1.)
        # trodden and shaded close in
        d = sst(1.9, .5, r); h[..., :3] *= (1-(.16 if res != 'veilstone' else .10)*d)[..., None]
        if res == 'iron': m = sst(.50, .66, N(X, Y, 1.7, 5.+at[0]))*sst(2.0, .9, r)*.60; h[..., :3] = h[..., :3]*(1-m[..., None])+(h[..., :3]*np.array([1.12, .62, .36], f32)+np.array([.040, .012, .002], f32))*m[..., None]
        if res == 'veilstone':                                                # the seam: its light in the ground's own cracks, dying out from the foot
            if land == 'forest': z = lay('cit:14', X, Y, 7.)[..., 5]
            elif land == 'yiel': z = lay('sav:Earth', X, Y, 7.4)[..., 5]
            elif land == 'citadel': z = lay('cit:14', X, Y, 8.)[..., 5]
            else: _, e, _ = worley(np.stack([(X-at[0]+(N(X, Y, 1.6, 2.)-.5)*.40)*1.75, (Y-at[1]+(N(X, Y, 1.6, 8.)-.5)*.40)*1.75, np.full(X.shape, at[0]*3.7+7)], -1).reshape(-1, 3)); z = e.reshape(X.shape)
            lo, hi = (np.percentile(z, 3), np.percentile(z, 24)) if land != 'hollow' else (.015, .085); c = sst(hi, lo, z)*(1. if land != 'hollow' else sst(.36, .52, N(X, Y, 1.05, 21.+at[0]))); reach = sst(2.05, .55, r+(N(X, Y, 1.3, 2.)-.5)*.7); glow[q] = np.maximum(glow[q], c*reach*.42); h[..., :3] = h[..., :3]*(1-(.55*c*reach)[..., None]); h[..., :3] = h[..., :3]+(h[..., :3]*np.array([.62, 1.10, 1.20], f32)-h[..., :3])*(.55*reach)[..., None]
        g[q] = h
    if raw: return g, glow
    g[..., :3] *= np.array(PAINT[land], f32); return g[..., :3], g[..., 3:5], glow
