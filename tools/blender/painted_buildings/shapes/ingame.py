"""The Waning Border's own picture, step by step: URP Lit under DayNightCycle.asset, then its post stack (Unity 6 URP 17, LDR grading, Neutral tonemap).
All values are read from the project: sun, trilight ambient, shadow strength, bloom, contrast, saturation, shadow/highlight tint, pencil outline."""
import numpy as np, cv2, math
g2l = lambda x: np.where(np.asarray(x, float) <= .04045, np.asarray(x, float)/12.92, ((np.asarray(x, float)+.055)/1.055)**2.4)          # Unity GammaToLinearSpace (exact sRGB below 1)
SUN_COL = g2l([1, .95, .87]).astype(np.float32); SUN_I, SHADOW = 1.5, .75; PITCH, HEAD = 42.0, -35.0
SKY, EQU, GND = [g2l(c).astype(np.float32) for c in ((.36, .45, .62), (.34, .42, .46), (.24, .25, .29))]
SUN_FROM = np.array([math.sin(math.radians(-HEAD))*math.cos(math.radians(PITCH)), -math.cos(math.radians(HEAD))*math.cos(math.radians(PITCH)), math.sin(math.radians(PITCH))])     # scene axes: x right, y north, z up
BLOOM_I, BLOOM_T, BLOOM_S, CONTRAST, SAT = .9, .9, .65, 1.16, 1.18
g22 = lambda v: v**2.2 if v >= 1 else float(g2l(v)); SHA, HIL = [np.array([g22(v) for v in c], np.float32) for c in ((.9, .94, 1.12), (1.08, 1.04, .96))]
LUM = np.array([.2126729, .7151522, .0721750], np.float32)
def ambient(nz):
    """Trilight probe seen by a surface whose normal points up by nz (Unity folds the three colours into spherical harmonics, so the step is soft)."""
    nz = np.asarray(nz, np.float32)[..., None]; up = np.clip(nz, 0, 1); dn = np.clip(-nz, 0, 1); return EQU + (SKY-EQU)*up + (GND-EQU)*dn
def _curve(x, a=.2, b=.29, c=.24, d=.272, e=.02, f=.3): return (x*(a*x + c*b) + d*e)/(x*(a*x + b) + d*f) - e/f
def neutral(x): s = 1/_curve(5.3); return _curve(x*s)*s
_LC = (5.555556, .047996, .244161, .386036)
def _smooth(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def grade_ldr(c):
    """URP LutBuilderLdr: contrast in LogC, shadows/highlights tint, saturation."""
    A, B, C, D_ = _LC; lg = C*np.log10(np.maximum(A*c + B, 1e-9)) + D_; lg = (lg - .4135884)*CONTRAST + .4135884; c = np.maximum((10**((lg - D_)/C) - B)/A, 0)
    l = (c @ LUM)[..., None]; s = 1 - _smooth(0, .3, l); h = _smooth(.55, 1, l); c = c*(SHA*s + (1-s-h) + HIL*h); l = (c @ LUM)[..., None]; return np.clip(l + SAT*(c-l), 0, 1)
def bloom(c, px_scale=1.0):
    """px_scale: how many picture pixels stand for one game pixel."""
    t = g22(BLOOM_T); k = t*.5; h, w = c.shape[:2]; s = max(1.0, 2*px_scale); im = cv2.resize(c, (max(4, round(w/s)), max(4, round(h/s))), interpolation=cv2.INTER_AREA)
    b = im.max(2, keepdims=True); so = np.clip(b - t + k, 0, 2*k)**2/(4*k + 1e-4); im = (im*np.maximum(b - t, so)/np.maximum(b, 1e-4)).astype(np.float32); M = [im]
    for _ in range(6):
        p = M[-1]
        if min(p.shape[:2]) < 6: break
        M.append(cv2.resize(cv2.GaussianBlur(p, (0, 0), 1.6), (max(2, p.shape[1]//2), max(2, p.shape[0]//2)), interpolation=cv2.INTER_AREA))
    u = M[-1]; sc = .05 + .9*BLOOM_S
    for p in M[-2::-1]: u = p*(1-sc) + cv2.resize(u, (p.shape[1], p.shape[0]), interpolation=cv2.INTER_LINEAR)*sc
    return c + cv2.resize(u, (w, h), interpolation=cv2.INTER_LINEAR)*BLOOM_I
def l2s(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, 12.92*c, 1.055*np.power(np.maximum(c, 1e-9), 1/2.4) - .055)
def final(c, px_scale=1.0): return l2s(grade_ldr(np.clip(neutral(bloom(c.astype(np.float32), px_scale)), 0, 1))).astype(np.float32)          # -> sRGB 0..1
def lstar(srgb): y = (g2l(srgb) @ LUM); return np.where(y > .008856, 116*np.cbrt(y) - 16, 903.3*y)
def lit(albedo, n, sun=1.0):
    """Surface colour (linear, HDR) before post. sun = share of the sun that gets through (1 lit, 0 in shadow)."""
    a = np.asarray(albedo, np.float32)*.96; n = np.asarray(n, float); nl = max(0, float(n @ SUN_FROM)); return a*(SUN_COL*SUN_I*nl*(1 - SHADOW*(1-sun)) + ambient(n[2]))
def v2a(v): L = np.asarray(v, float)*100; return np.where(L > 8, ((L+16)/116)**3, L/903.3)            # painted lightness 0..1 -> linear albedo
if __name__ == "__main__":
    f = lambda alb, n, s=1.0: (final(np.broadcast_to(lit(alb, n, s), (64, 64, 3)).copy())[32, 32]*255).round().astype(int)
    from PIL import Image
    im = np.asarray(Image.open("<project>/reports/wall_flags_ingame_2026-12-08.png").convert("RGB")).astype(float)
    for n, a, box in (("sand (Clay)", (.741, .426, .138), (60, 60, 240, 160)), ("clover grass, Meadow", (.034, .089, 0), (640, 700, 760, 860)), ("clover grass, Moatwatch", (.027, .14, 0), (420, 200, 560, 320))):
        c = im[box[1]:box[3], box[0]:box[2]]; m = l2s(g2l(c/255).reshape(-1, 3).mean(0))*255; p = f(a, (0, 0, 1)); q = f(a, (0, 0, 1), .0); print(f"{n:26s} predicted lit {p} shade {q}  L* {lstar(p/255.):.0f}/{lstar(q/255.):.0f}   screenshot {m.round().astype(int)} L* {lstar(m/255):.0f}")
    print("sun comes from", SUN_FROM.round(3)); print(" V   top  gate  left  top-in-shadow   (screen lightness for a grey surface)")
    for v in (.15, .25, .35, .45, .55, .65, .75, .85): a = np.repeat(v2a(v), 3); print(f"{v*100:3.0f}", *[f"{lstar(f(a, n, s)/255.):5.0f}" for n, s in (((0, 0, 1), 1), ((0, -1, 0), 1), ((-1, 0, 0), 1), ((0, 0, 1), 0))])
