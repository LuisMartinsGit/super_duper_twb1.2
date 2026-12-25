# light.py : the game's own noon light and colour grade (DayNightCycle.asset, TWBSavannahLit.hlsl, TWBCitadelLook.hlsl), as plain functions.
# z is up. Linear light in, sRGB 0..1 out.
import numpy as np
f32 = np.float32
SUN = np.array([.42625, -.60875, .66913], f32); SUNC = 2.7*np.array([1., .8900, .7293], f32)      # checked against eight places in the game's captures: 3 % off on average
AMB = np.array([[.09802, .16723, .37663], [.08706, .14437, .19676], [.04320, .04986, .07522]], f32)      # sky, side, ground
SHADOW = .75                                                                                              # how much of the sun a shadow takes
LUM = np.array([.2126729, .7151522, .0721750], f32)
BOUNCE = {'yiel': (.36, .265, .19), 'forest': (.55, .50, .39), 'citadel': (.62, .49, .34), 'hollow': (.46, .37, .26)}


def sst(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)


def ambient(n, amb=AMB):
    z = n[..., 2:3]; return amb[1] + (amb[0]-amb[1])*np.maximum(z, 0) + (amb[2]-amb[1])*np.maximum(-z, 0)


def lit(alb, n, vis=1., bounce=(0, 0, 0), sunc=SUNC, amb=AMB):
    nl = np.maximum((n*SUN).sum(-1, keepdims=True), 0); vis = np.asarray(vis, f32)
    if vis.ndim: vis = vis[..., None]
    return alb*(.96*(sunc*nl*(1-SHADOW*(1-vis)) + ambient(n, amb)) + np.asarray(bounce, f32)*(1-np.clip(n[..., 2:3], 0, 1)))


_lut = None


def stylised(c, k=.85):
    """The volume's colour table (TWB_Stylised, 32 x 32 x 32 laid out in a row). sRGB in and out."""
    global _lut
    if _lut is None:
        import cv2, where; im = cv2.imread(where.LUT)[..., ::-1].astype(f32)/255
        N = im.shape[0]; _lut = im.reshape(N, N, N, 3).transpose(1, 0, 2, 3)      # [blue][green][red]
    N = _lut.shape[0]; x = np.clip(c, 0, 1)*(N-1); i = np.minimum(x.astype(int), N-2); f = x-i; o = 0
    for a in (0, 1):
        for b in (0, 1):
            for d in (0, 1): w = (f[..., 0] if a else 1-f[..., 0])*(f[..., 1] if b else 1-f[..., 1])*(f[..., 2] if d else 1-f[..., 2]); o = o+_lut[i[..., 2]+d, i[..., 1]+b, i[..., 0]+a]*w[..., None]
    return c+(o-c)*k


def _curve(x):
    a, b, c, d, e, f = .2, .29, .24, .272, .02, .3; return (x*(a*x+c*b)+d*e)/(x*(a*x+b)+d*f)-e/f


def grade(c):
    """Neutral tone curve, contrast, cool shadows and warm lights, saturation: the game's volume."""
    s = 1/_curve(5.3); c = np.clip(_curve(np.maximum(c, 0)*s)*s, 0, 1); A, B, C, D = 5.555556, .047996, .244161, .386036
    g = C*np.log10(np.maximum(A*c+B, 1e-9))+D; g = (g-.4135884)*1.16+.4135884; c = np.maximum((10**((g-D)/C)-B)/A, 0); l = (c*LUM).sum(-1, keepdims=True); s = 1-sst(0, .3, l); h = sst(.55, 1., l)
    c = c*(np.array([.7874, .8689, 1.2832])*s + (1-s-h) + np.array([1.1845, 1.0901, .9114])*h); l = (c*LUM).sum(-1, keepdims=True); return np.clip(l+1.18*(c-l), 0, 1)


def l2s(c):
    c = np.clip(c, 0, 1); return np.where(c <= .0031308, c*12.92, 1.055*np.maximum(c, 1e-9)**(1/2.4)-.055)


def s2l(c):
    c = np.asarray(c, float); return np.where(c <= .04045, c/12.92, ((c+.055)/1.055)**2.4)


def show(c):
    """Light to what the screen shows."""
    return np.clip(stylised(l2s(grade(c))), 0, 1)


def screen(alb, n=(0, 0, 1), vis=1., bounce=(0, 0, 0), sunc=SUNC, amb=AMB):
    n = np.broadcast_to(np.asarray(n, float), np.shape(alb)); return show(lit(np.asarray(alb, float), n, vis, bounce, sunc, amb))


def albedo_for(hexa, n=(.36, -.52, .775), bounce=(0, 0, 0)):
    """The paint that shows this colour on a face in the sun (by default one that faces it squarely)."""
    want = np.array([int(hexa[i:i+2], 16)/255 for i in (1, 3, 5)]); a = s2l(want)*.5; n = np.asarray(n, float); n = n/np.linalg.norm(n)
    for _ in range(80):
        got = screen(a, n, 1., bounce); a = np.clip(a*((s2l(want)+.002)/(s2l(got)+.002))**.7, .0004, .95)
    return a


def L_of(srgb):
    """Lightness 0..100 as the eye sees it."""
    y = (s2l(srgb)*LUM).sum(-1); return np.where(y > .008856, 116*np.cbrt(y)-16, 903.3*y)
