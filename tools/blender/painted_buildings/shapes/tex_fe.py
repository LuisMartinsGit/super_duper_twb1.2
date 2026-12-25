"""New textures for Feraldis, drawn in the flat manner of the game's packs: wood grain, hide, painted shield, war banner, blood, coals, and a looping flame. All repeat except shield, banner and flame."""
import numpy as np, cv2, math
S = 1024
def noise(n, cx, cy, seed, oct_=4, gain=.5):
    """Smooth noise that repeats in both directions, 0..1; cx, cy = cells across the picture."""
    R = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); a, tot = 1.0, 0.0
    for o in range(oct_):
        gx, gy = cx*2**o, cy*2**o; g = R.random((gy, gx)).astype(np.float32); X = np.arange(n)/n*gx; Y = np.arange(n)/n*gy; x0, y0 = X.astype(int), Y.astype(int); fx, fy = X-x0, Y-y0; fx, fy = fx*fx*(3-2*fx), fy*fy*(3-2*fy); x1, y1 = (x0+1) % gx, (y0+1) % gy
        A = g[y0][:, x0]*(1-fx) + g[y0][:, x1]*fx; B = g[y1][:, x0]*(1-fx) + g[y1][:, x1]*fx; out += a*(A*(1-fy)[:, None] + B*fy[:, None]).astype(np.float32); tot += a; a *= gain
    return out/tot
def samp(a, u, v):
    """Bilinear lookup with wrap, u and v in repeats."""
    n = a.shape[0]; x, y = (u % 1)*n, (v % 1)*n; x0, y0 = np.floor(x).astype(int) % n, np.floor(y).astype(int) % n; fx, fy = x-np.floor(x), y-np.floor(y); x1, y1 = (x0+1) % n, (y0+1) % n
    if a.ndim == 3: fx, fy = fx[..., None], fy[..., None]
    return (a[y0, x0]*(1-fx) + a[y0, x1]*fx)*(1-fy) + (a[y1, x0]*(1-fx) + a[y1, x1]*fx)*fy
UV = np.meshgrid((np.arange(S)+.5)/S, (np.arange(S)+.5)/S)
def rep(fn):
    for ox in (-S, 0, S):
        for oy in (-S, 0, S): fn(ox, oy)
def poly(a, P, col, al=1.0):
    P = np.asarray(P, float)
    def f(ox, oy):
        m = np.zeros((S, S), np.uint8); cv2.fillPoly(m, [np.round((P + [ox, oy])*8).astype(np.int32)], 255, cv2.LINE_AA, 3)
        if m.any(): w = (m/255.*al)[..., None].astype(np.float32); a[:] = a*(1-w) + w*np.array(col, np.float32)
    rep(f)
def wood(seed=3):
    """Hewn beam: the grain runs along u."""
    R = np.random.default_rng(seed); u, v = UV; wv = v + .010*np.sin(2*np.pi*(u + .2)) + .006*np.sin(2*np.pi*(2*u + v)); g = noise(S, 1, 64, seed+1, 3, .6); band = samp(g, u*1.0, wv); fine = samp(noise(S, 4, 128, seed+2, 2, .6), u, wv); k = .80 + .34*band + .12*(fine-.5); a = np.array([62, 84, 112], np.float32)*k[..., None]
    for _ in range(20):                                                        # long flat chips where the adze has gone
        x, y = R.uniform(0, S, 2); L, w = R.uniform(120, 420), R.uniform(14, 46); f = R.choice([.80, .87, 1.13, 1.20]); c = np.array([62, 84, 112])*f; poly(a, [(x, y), (x+L*.16, y-w*.5), (x+L*.8, y-w*.35), (x+L, y+w*.08), (x+L*.7, y+w*.5), (x+L*.12, y+w*.42)], c, .55)
    for _ in range(17):                                                        # drying cracks
        x, y = R.uniform(0, S, 2); L = R.uniform(150, 520); n = 7; xs = np.linspace(0, L, n); ys = np.cumsum(R.normal(0, 3.2, n)); th = np.sin(np.linspace(0, np.pi, n))*R.uniform(2.0, 5.0); P = [(x+xs[i], y+ys[i]-th[i]) for i in range(n)] + [(x+xs[i], y+ys[i]+th[i]) for i in range(n-1, -1, -1)]; poly(a, P, (18, 25, 34), .92); poly(a, [(p[0], p[1]+4.5) for p in P], (96, 124, 158), .30)
    for _ in range(4):
        x, y = R.uniform(0, S, 2); q = np.linspace(0, 2*np.pi, 13)[:-1]; [poly(a, np.stack([x + r*1.9*np.cos(q), y + r*np.sin(q)], 1), c, .85) for r, c in ((24, (40, 55, 75)), (16, (68, 92, 122)), (9, (26, 36, 50)))]
    return np.clip(a, 0, 255).astype(np.uint8)
def hide(seed=9):
    """Tanned hide: blotches, folds, a few scars."""
    R = np.random.default_rng(seed); u, v = UV; n1 = noise(S, 3, 3, seed, 4); w = noise(S, 3, 2, seed+4, 3); f = samp(noise(S, 2, 9, seed+1, 3), u + .10*w, v + .12*n1); q = np.floor((.62*n1 + .38*f)*8)/8; k = .74 + .62*q + .10*(f-.5); a = np.array([70, 98, 132], np.float32)*k[..., None]
    for _ in range(9):
        x, y = R.uniform(0, S, 2); d = R.uniform(-.5, .5); L = R.uniform(90, 260); th = R.uniform(1.5, 3.5); dx, dy = math.cos(d), math.sin(d); poly(a, [(x, y), (x+dx*L*.5-dy*th, y+dy*L*.5+dx*th), (x+dx*L, y+dy*L), (x+dx*L*.5+dy*th, y+dy*L*.5-dx*th)], (34, 48, 66), .8)
    return np.clip(a, 0, 255).astype(np.uint8)
def shield():
    """Round war shield seen square on: boards, a dark ring and four short dark bars, scars. White takes the player's colour."""
    R = np.random.default_rng(4); a = np.full((S, S, 3), 228, np.float32); c = S/2; dark = (46, 50, 56); u, v = UV; r = np.hypot(u-.5, v-.5)*2
    for i in range(7): k = R.uniform(.84, 1.04); a[:, int(S*i/7):int(S*(i+1)/7)] *= k
    for s in range(0, 360, 90):
        t = math.radians(s+45); d, n = np.array([math.cos(t), math.sin(t)]), np.array([-math.sin(t), math.cos(t)]); o = np.array([c, c]); poly(a, [o + d*S*.13 + n*30, o + d*S*.40 + n*52, o + d*S*.40 - n*52, o + d*S*.13 - n*30], dark, .95)
    for i in range(1, 7): x = S*i/7 + R.uniform(-8, 8); poly(a, [(x-3.5, 0), (x+3.5, 0), (x+3.5, S), (x-3.5, S)], (40, 42, 46), .70)
    for _ in range(22):
        x, y = R.uniform(120, S-120, 2); d = R.uniform(0, 3.14); L = R.uniform(40, 150); th = R.uniform(2, 6); dx, dy = math.cos(d), math.sin(d); poly(a, [(x, y), (x+dx*L*.5-dy*th, y+dy*L*.5+dx*th), (x+dx*L, y+dy*L), (x+dx*L*.5+dy*th, y+dy*L*.5-dx*th)], (78, 92, 108), .70)
    return np.clip(a, 0, 255).astype(np.uint8)
def bannerf():
    """War banner: a horned wheel with a drop of blood at its hub, two bars, a dark seam. White takes the player's colour. 1 wide, 2 tall."""
    h, w = 2048, 1024; a = np.full((h, w), 230, np.float32); u, v = np.meshgrid(np.arange(w)/w, np.arange(h)/h); a *= .93 + .10*samp(noise(S, 9, 4, 21, 3), u, v) + .025*np.sin(u*40*np.pi)
    def F(P, val, al=1.0): m = np.zeros((h, w), np.uint8); cv2.fillPoly(m, [np.round(np.asarray(P, float)*8).astype(np.int32)], 255, cv2.LINE_AA, 3); q = m/255.*al; a[:] = a*(1-q) + q*val
    ring = lambda cx, cy, r, n=64, a0=0, a1=360: [(cx + r*math.cos(math.radians(a0 + (a1-a0)*i/n)), cy + r*math.sin(math.radians(a0 + (a1-a0)*i/n))) for i in range(n+1)]
    D_ = 34; cx, cy, r = w/2, 720, 235; base = a.copy(); F(ring(cx, cy, r), D_); q = np.zeros((h, w), np.uint8); cv2.fillPoly(q, [np.round(np.array(ring(cx, cy, r-52))*8).astype(np.int32)], 255, cv2.LINE_AA, 3); a[:] = a*(1-q/255.) + base*(q/255.)
    for i in range(6): t = math.radians(30 + 60*i); d, n = np.array([math.cos(t), math.sin(t)]), np.array([-math.sin(t), math.cos(t)]); o = np.array([cx, cy]); F([o + d*20 + n*20, o + d*(r-30) + n*13, o + d*(r-30) - n*13, o + d*20 - n*20], D_)
    F(ring(cx, cy, 92), D_); F([(cx, cy-70), (cx+22, cy-22), (cx+38, cy+16), (cx+30, cy+44), (cx, cy+58), (cx-30, cy+44), (cx-38, cy+16), (cx-22, cy-22)], 230)
    for s in (-1, 1):                                                          # the two horns
        L = [(150, -170), (265, -235), (335, -330), (345, -440), (300, -545)]; W_ = [58, 52, 42, 27, 3]; P0, P1 = [], []
        for i, (x, y) in enumerate(L): j, k = max(0, i-1), min(len(L)-1, i+1); dx, dy = L[k][0]-L[j][0], L[k][1]-L[j][1]; l = math.hypot(dx, dy); nx, ny = -dy/l, dx/l; P0.append((cx + s*(x+nx*W_[i]), cy + y + ny*W_[i])); P1.append((cx + s*(x-nx*W_[i]), cy + y - ny*W_[i]))
        F(P0 + P1[::-1], D_)
    for y in (1180, 1270): F([(0, y), (w, y), (w, y+46), (0, y+46)], D_)
    for x in (0, w-46): F([(x, 0), (x+46, 0), (x+46, h), (x, h)], 60)
    return np.repeat(np.clip(cv2.resize(a, (S, S), interpolation=cv2.INTER_AREA), 0, 255)[..., None], 3, 2).astype(np.uint8)
g2s = lambda x: np.where(x <= .0031308, 12.92*x, 1.055*np.maximum(x, 1e-9)**(1/2.4) - .055)
def ramp(m, stops):
    xs = [s[0] for s in stops]; return np.stack([np.interp(m, xs, [s[1][k] for s in stops]) for k in range(3)], -1)
def blood(seed=31):
    """Boiling blood: dark clots drift on it, brighter currents run between them. Brightness is the glow."""
    u, v = UV; a1, a2 = noise(S, 3, 3, seed, 4), noise(S, 3, 3, seed+7, 4); u1, v1 = u + .22*(a1-.5), v + .22*(a2-.5); b1, b2 = samp(noise(S, 4, 4, seed+3, 4), u1, v1), samp(noise(S, 4, 4, seed+5, 4), u1 + .3, v1 - .2); u2, v2 = u + .30*(b1-.5), v + .30*(b2-.5); f = samp(noise(S, 3, 3, seed+9, 5, .55), u2, v2); rid = 1 - np.abs(2*f-1)*2.6; m = np.clip(rid, 0, 1)**2.2*.75 + .25*np.clip((b1-.35)*2.2, 0, 1); m = cv2.GaussianBlur(m.astype(np.float32), (0, 0), 1.2)
    c = ramp(m, [(0, (.045, .0008, .0012)), (.32, (.12, .0016, .0020)), (.66, (.34, .0040, .0036)), (1, (.86, .020, .010))]); return np.clip(g2s(c)*255, 0, 255).astype(np.uint8)[..., ::-1]
def coal(seed=12):
    """Bed of coals: black lumps under ash, fire breathing in some of the gaps and dying in others."""
    R = np.random.default_rng(seed); n = 260; P = R.random((n, 2)); u, v = UV; best = np.full((3, S, S), 9., np.float32); ids = np.zeros((2, S, S), int); w1, w2 = noise(S, 7, 7, 41, 3), noise(S, 7, 7, 42, 3); uu, vv = (u + .030*(w1-.5)) % 1, (v + .030*(w2-.5)) % 1
    for i in range(n):
        dx, dy = np.abs(uu-P[i, 0]), np.abs(vv-P[i, 1]); d = np.hypot(np.minimum(dx, 1-dx), np.minimum(dy, 1-dy)).astype(np.float32); q1 = d < best[0]; q2 = (d < best[1]) & ~q1; ids[1] = np.where(q1, ids[0], np.where(q2, i, ids[1])); best[1] = np.where(q1, best[0], np.where(q2, d, best[1])); ids[0] = np.where(q1, i, ids[0]); best[0] = np.where(q1, d, best[0])
    q = np.abs(P[ids[0]]-P[ids[1]]); q = np.minimum(q, 1-q); gap = (best[1]**2 - best[0]**2)/(2*np.hypot(q[..., 0], q[..., 1]) + 1e-6)*S; heat = np.clip(noise(S, 3, 3, 3, 4)*2.3-.62, 0, 1); lump = np.clip(gap/24, 0, 1); hot = R.random(n)[ids[0]]
    m = np.exp(-(gap/(3.2 + 8*heat))**1.2)*(.10 + .92*heat) + np.where(hot > .50, .42*heat, .05*heat)*(1-lump**.8)*noise(S, 12, 12, 5, 2)*1.7; ash = .55 + .9*np.clip(lump, 0, 1)*R.uniform(.5, 1.4, n)[ids[0]]
    c = ramp(np.clip(m, 0, 1), [(0, (.016, .011, .010)), (.18, (.085, .008, .003)), (.45, (.45, .050, .006)), (.75, (.92, .19, .020)), (1, (1.0, .40, .06))])*np.where(m > .15, 1, ash)[..., None]; return np.clip(g2s(c)*255, 0, 255).astype(np.uint8)[..., ::-1]
def fire(F=256, seed=12, W=208, H=250, skip=170, gap=2, buoy=1.0, cool=.028, w0=36, curl=.12, drag=.955):
    """Sixteen pictures of one flame that follow each other in a loop, 4 x 4: a small simulation of hot gas. Light on black: it is added to what is behind it."""
    R = np.random.default_rng(seed); X, Y = np.meshgrid(np.arange(W, dtype=np.float32), np.arange(H, dtype=np.float32)); u, v, T = [np.zeros((H, W), np.float32) for _ in range(3)]; cx = W/2; frames = []; ph = R.uniform(0, 6.28, 6)                  # row 0 is the bottom
    adv = lambda a, u, v: cv2.remap(a, (X-u).astype(np.float32), (Y-v).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    for k in range(skip + gap*32):
        w = w0 + 2*math.sin(k*.11 + ph[0]) + 2*math.sin(k*.27 + ph[1]); q = np.exp(-((X-cx-2.0*math.sin(k*.07+ph[2]))/w)**4)*np.clip(1-Y/6, 0, 1); j = .72 + .28*np.sin(X*.50 + k*.35 + ph[3])*np.sin(X*.23 - k*.23 + ph[4]); T = np.maximum(T, q*j); v += buoy*T; u += cv2.resize(R.normal(0, .16, (H//10, W//10)).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC)*T
        cu = (np.roll(v, -1, 1)-np.roll(v, 1, 1) - np.roll(u, -1, 0)+np.roll(u, 1, 0))*.5; ac = np.abs(cu); gx, gy = (np.roll(ac, -1, 1)-np.roll(ac, 1, 1))*.5, (np.roll(ac, -1, 0)-np.roll(ac, 1, 0))*.5; l = np.sqrt(gx*gx + gy*gy)+1e-4; u += curl*gy/l*cu; v -= curl*gx/l*cu                                              # keeps the small curls alive
        div = (np.roll(u, -1, 1)-np.roll(u, 1, 1) + np.roll(v, -1, 0)-np.roll(v, 1, 0))*.5; div[0] = div[-1] = 0; p = np.zeros_like(div)
        for _ in range(40): p = (np.roll(p, -1, 1)+np.roll(p, 1, 1)+np.roll(p, -1, 0)+np.roll(p, 1, 0) - div)*.25; p[0] = p[1]; p[-1] = 0
        u -= (np.roll(p, -1, 1)-np.roll(p, 1, 1))*.5; v -= (np.roll(p, -1, 0)-np.roll(p, 1, 0))*.5; u *= drag; v *= drag; v[0] = 0; u, v, T = adv(u, u, v), adv(v, u, v), adv(T, u, v); T = np.clip(T - cool*(.55 + .45*T), 0, 1).astype(np.float32); u, v = np.clip(u, -9, 9).astype(np.float32), np.clip(v, -9, 9).astype(np.float32)
        if k >= skip and (k-skip) % gap == 0: frames.append(T.copy())
    A = np.stack(frames); t = (np.arange(16)/16)[:, None, None]; M_ = A[16:32]*(1-t) + A[0:16]*t; out = np.zeros((4*F, 4*F, 3), np.float32)                                             # the end of the run melts into its beginning
    on = M_.max(0) > .16; hi = min(H, int(np.where(on.any(1))[0].max()) + 6); xs = np.where(on.any(0))[0]; print("flame", hi, "high", xs.min(), xs.max(), "fastest", round(float(v.max()), 2)); hw = max(cx-xs.min(), xs.max()-cx) + 3; x0, x1 = int(max(0, cx-hw)), int(min(W, cx+hw))
    for k in range(16):
        m = cv2.resize(M_[k, :hi, x0:x1], (F-8, F-8), interpolation=cv2.INTER_CUBIC)[::-1]; m = np.pad(m, 4); yy, xx = np.meshgrid(np.linspace(1, 0, F), np.linspace(-1, 1, F), indexing="ij"); m = m*np.clip((1-np.abs(xx))*8, 0, 1)*np.clip((1-yy)*10, 0, 1)*np.clip(yy*16, 0, 1)
        c = ramp(np.clip(m, 0, 1), [(0, (0, 0, 0)), (.10, (.030, .002, .0003)), (.26, (.30, .026, .002)), (.46, (.80, .125, .008)), (.70, (1.0, .32, .035)), (1.0, (1.0, .62, .17))]); i, j = k // 4, k % 4; out[i*F:(i+1)*F, j*F:(j+1)*F] = c
    return np.clip(g2s(out)*255, 0, 255).astype(np.uint8)[..., ::-1], (x1-x0)/hi
PROC = dict(wood=wood, hide=hide, shield=shield, bannerf=bannerf, blood=blood, coal=coal)
if __name__ == "__main__":
    o = {n: f() for n, f in PROC.items()}; q = lambda a, t=1: cv2.resize(np.tile(a, (t, t, 1)), (500, 500), interpolation=cv2.INTER_AREA); f, asp = fire(); print("width over height", round(asp, 2)); cv2.imwrite("<work>/data/tex3/fire.png", f)
    cv2.imwrite("/tmp/tfe.png", np.concatenate([np.concatenate([q(o["wood"], 2), q(o["hide"], 2), q(o["shield"]), cv2.resize(o["bannerf"], (250, 500), interpolation=cv2.INTER_AREA)], 1), np.concatenate([q(o["blood"], 2), q(o["coal"], 2), cv2.resize(f, (750, 500), interpolation=cv2.INTER_AREA)], 1)], 0)); cv2.imwrite("/tmp/fire.png", f)
