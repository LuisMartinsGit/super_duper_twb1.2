"""Pictures the weather and the damage need: one tiling noise everybody shares, sixteen puffs of smoke."""
import numpy as np, cv2, os
TD = "<work>/data/tex3/"
def fbm(S, f0=4, oc=6, seed=0, gain=.55, wrap=True):
    R = np.random.default_rng(seed); o = np.zeros((S, S), np.float32); a = 1.0
    for k in range(oc):
        n = min(S, f0*2**k); g = R.normal(0, 1, (n, n)).astype(np.float32); g = np.pad(g, 3, mode="wrap") if wrap else np.pad(g, 3, mode="edge"); q = S/n; M = np.float32([[1/q, 0, 3 + .5/q - .5], [0, 1/q, 3 + .5/q - .5]]); o += a*cv2.warpAffine(g, M, (S, S), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP); a *= gain
    return o
def even(a):
    """Every value equally common, 0 to 1: a threshold of .3 then always means thirty per cent."""
    r = np.empty(a.size, np.float32); r[np.argsort(a.ravel())] = np.linspace(0, 1, a.size); return r.reshape(a.shape)
def noise():
    fn = TD + "noise6.png"
    if not os.path.exists(fn): cv2.imwrite(fn, (even(fbm(512, 5, 6, 11, .58))*255).astype(np.uint8))
    return cv2.imread(fn, 0).astype(np.float32)/255
def puffs():
    """Density and light of sixteen puffs, 4 x 4 pictures of 160 pixels. Light comes from above and a little from the left, as the game's sun does."""
    fn = TD + "smoke6.png"
    if not os.path.exists(fn):
        F = 160; im = np.zeros((4*F, 4*F, 3), np.uint8)
        for k in range(16):
            R = np.random.default_rng(100+k); y, x = np.mgrid[0:F, 0:F]/F*2-1; h = np.zeros((F, F)); n1 = fbm(F, 3, 4, 300+k, .5, False); n1 = n1/n1.std(); n2 = fbm(F, 3, 4, 500+k, .5, False); n2 = n2/n2.std(); X, Y = x + .035*n1, y + .035*n2; B = [(0, .05, .56)]
            for i in range(17): a = i*2.39996 + R.uniform(-.4, .4); d = .16 + .46*((i+.5)/17)**.6; r = R.uniform(.20, .34)*(1.15-.45*d); B.append((d*np.cos(a), d*np.sin(a)*.95, r))
            for cx, cy, r in B: q = 1 - ((X-cx)**2 + (Y-cy)**2)/r**2; h = np.maximum(h, np.sqrt(np.maximum(q, 0))*r*.95 + (.30*(1-np.hypot(cx, cy)) if r else 0)*(q > 0))
            h = cv2.GaussianBlur(h.astype(np.float32), (0, 0), 3.2); gx, gy = cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3)/8*F/2, cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3)/8*F/2; nz = 1/np.sqrt(1+gx**2+gy**2); lit = np.clip(.40 + .46*gy*nz + .20*gx*nz + .10*(nz-.5) - .16*y, 0, 1)      # brighter above and on the left
            rim = np.clip(1 - np.hypot(x, y)/.97, 0, 1); den = np.clip(h*1.9, 0, 1)**1.25*np.clip(rim*3.0, 0, 1); den = np.clip(den*(1 + .14*n2), 0, 1); den = cv2.GaussianBlur(den.astype(np.float32), (0, 0), 3.0); lit = cv2.GaussianBlur(lit.astype(np.float32), (0, 0), 1.2); r0, c0 = (k >> 2)*F, (k & 3)*F; im[r0:r0+F, c0:c0+F, 2] = (den*255).astype(np.uint8); im[r0:r0+F, c0:c0+F, 1] = (np.clip(lit, 0, 1)*255).astype(np.uint8)
        cv2.imwrite(fn, im)
    a = cv2.imread(fn).astype(np.float32)/255; return np.ascontiguousarray(a[..., [2, 1]])
if __name__ == "__main__":
    n = noise(); p = puffs(); print(n.shape, n.min(), n.max(), p.shape); a = p[..., 0:1]; bg = np.full((*a.shape[:2], 3), .55, np.float32); im = bg*(1-a) + a*(p[..., 1:2]*np.array([.9, .9, .9])*.8 + .05); cv2.imwrite("/tmp/p.png", np.concatenate([(im*255).astype(np.uint8), cv2.cvtColor((cv2.resize(n, (640, 640))*255).astype(np.uint8), cv2.COLOR_GRAY2BGR)], 1))
