"""Dresses the three broken states for show: old stones that have come to light, fine rubble, soot, fire, smoke, dust on everything.
make("al1", 2) gives what Real6 draws; the same numbers go to the page and to Blender."""
from real6 import *
from state6 import Wreck, W6D, qrot
import old6, trim, dump5tex as DT
CUL = {"al": "al", "fe": "fe", "ru": "ru", "ag": "ag"}
COAT = dict(al=(.30, .275, .245), fe=(.105, .098, .096), ru=(.41, .285, .165), ag=(.20, .165, .125))
DARK = dict(al=.105, fe=.055, ru=.095, ag=.085)
# loose pieces: material, length, width, height, how often
BITS = dict(
    al=[("brka", (.16, .38), (.12, .26), (.10, .20), .40), ("wstone", (.20, .46), (.16, .32), (.12, .26), .16), ("tile", (.18, .36), (.14, .28), (.025, .045), .16), ("splint", (.3, .8), (.04, .08), (.03, .06), .08), ("char", (.3, 1.0), (.05, .11), (.04, .09), .10), ("red", (.2, .5), (.06, .13), (.05, .11), .05), ("gold", (.08, .20), (.04, .08), (.02, .04), .05)],
    fe=[("brkf", (.16, .40), (.13, .28), (.11, .22), .34), ("dquoin", (.20, .46), (.16, .34), (.13, .28), .16), ("fplank", (.4, 1.1), (.10, .20), (.03, .05), .14), ("char", (.3, 1.1), (.06, .12), (.05, .10), .18), ("fpale", (.4, 1.0), (.06, .10), (.06, .09), .10), ("firon", (.2, .6), (.03, .05), (.02, .04), .05), ("bone", (.12, .30), (.03, .05), (.03, .05), .03)],
    ru=[("brkr", (.16, .38), (.12, .26), (.10, .20), .40), ("rblock", (.20, .44), (.16, .32), (.12, .26), .18), ("rpale", (.14, .34), (.10, .22), (.08, .16), .14), ("stile", (.12, .28), (.10, .22), (.02, .035), .09), ("char", (.3, .9), (.05, .10), (.04, .08), .09), ("cedar", (.3, .8), (.05, .09), (.04, .08), .05), ("rsilver", (.08, .20), (.05, .10), (.015, .03), .05)],
    ag=[("alog", (.4, 1.1), (.08, .14), (.08, .13), .20), ("apale", (.3, .8), (.05, .10), (.05, .09), .13), ("aplank", (.3, 1.0), (.12, .20), (.025, .04), .16), ("char", (.3, 1.1), (.07, .14), (.06, .12), .27), ("thatchm", (.25, .55), (.20, .42), (.04, .09), .14), ("brko", (.10, .26), (.09, .20), (.07, .16), .10)])
_ST = ("brka", "brkf", "brkr", "brko", "wstone", "dquoin", "rblock", "rpale")          # heavier pieces, fewer of them: the size of what lies about on the maps
BITS = {k: [(m, tuple(v*(1.75 if m in _ST else 1.15) for v in a), tuple(v*(1.75 if m in _ST else 1.6) for v in b), tuple(v*(1.75 if m in _ST else 1.8) for v in c), w) for m, a, b, c, w in q] for k, q in BITS.items()}
FIRES = {1: ((3.2, -3.3, 1.70, 1), (-4.0, .6, 1.10, 0), (-1.6, -1.4, 1.45, 1)), 2: ((3.3, -3.2, 1.95, 1), (-3.3, -3.2, 1.75, 1), (-4.0, -.4, 1.20, 0), (-1.4, -1.5, 2.20, 1), (1.4, -3.7, 1.45, 0), (-3.4, 3.4, 1.30, 1), (.9, -.6, 1.50, 0)), 3: ((-1.3, -1.0, 1.15, 1), (1.3, .7, 1.30, 1), (-.2, 2.0, .85, 0), (-3.4, -3.2, .62, 0), (2.8, -2.5, .85, 1))}
FIRES0 = {1: ((3.4, -3.2, 1.45, 1), (-1.35, .55, 1.55, 1), (1.0, -3.6, 1.0, 0)), 2: ((3.4, -3.3, 1.45, 0), (-.8, .7, 2.25, 1), (.5, 2.0, 1.4, 0), (.4, -3.7, 1.5, 1), (-3.4, -3.4, 1.25, 1)), 3: ((-.6, .8, 1.15, 1), (.9, 1.9, .95, 0), (.2, -.8, .65, 0), (3.2, -3.0, .72, 1), (-3.3, -3.4, .55, 0))}
BURN = ("tile", "shingle", "pshing", "timber", "plank", "redd", "red", "ftimber", "fplank", "fpale", "fwheel", "cedar", "palmw", "splint", "char", "thatchm", "thatchd", "alog", "apole", "apale", "aplank", "aplankd", "pplank", "gdry") + CLOTH
def drop(T, xy, z=24.0, floor=True):
    """What a stone let go at (x, y) lands on: height, upward normal, triangle."""
    LB = trim.LIB; LB.build(len(T), pf(f32(T))); xy = np.asarray(xy, float); A = f32(np.concatenate([xy, np.full((len(xy), 1), z)], 1)); B = A.copy(); B[:, 2] = -1; o = np.full(len(A), -1, np.int32); LB.cross_(len(A), pf(A), pf(B), pi_(o)); h = np.zeros(len(A)); n = np.tile([0., 0, 1], (len(A), 1)); m = o >= 0; t = T[o[m]].astype(float); nn = np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]); nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-12; nn *= np.sign(nn[:, 2:]) + (nn[:, 2:] == 0); h[m] = t[:, 0, 2] - ((A[m, :2]-t[:, 0, :2])*nn[:, :2]).sum(1)/np.maximum(nn[:, 2], 1e-3); n[m] = nn; under = h < 0; h[under] = 0; n[under] = (0, 0, 1); o[under] = -1; return h, n, o
def clear_view(T, P, az=-45, tilt_=47):
    """Can the match camera see these points?"""
    a, p = math.radians(az), math.radians(tilt_); d = np.array([math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), math.sin(p)]); LB = trim.LIB; LB.build(len(T), pf(f32(T))); A = f32(P); o = np.full(len(A), -1, np.int32); LB.cross_(len(A), pf(A), pf(f32(P + d*40)), pi_(o)); return o < 0
def boxes(items):
    """items: middle, 3x3 frame (columns = length, width, up), size, material number -> triangles with normals and texture places. The side it lies on is left out."""
    F = np.array([[[1, -1, -1], [1, 1, -1], [1, 1, 1], [1, -1, 1]], [[-1, 1, -1], [-1, -1, -1], [-1, -1, 1], [-1, 1, 1]], [[1, 1, -1], [-1, 1, -1], [-1, 1, 1], [1, 1, 1]], [[-1, -1, -1], [1, -1, -1], [1, -1, 1], [-1, -1, 1]], [[-1, -1, 1], [1, -1, 1], [1, 1, 1], [-1, 1, 1]]], float); FN = np.array([[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1]], float); AX = ((1, 2), (1, 2), (0, 2), (0, 2), (0, 1)); T, N, U, P = [], [], [], []
    for c, M, sz, m, mt, jit in items:
        q = F*np.array(sz)/2*(1 + jit*np.where(F[..., 2:] > 0, 1, 0)); w = q @ M.T + c; me = DT.SC.get(DT.TEX.get(mt)) if DT.TEX.get(mt) else (1, 1); o = (c[0]*3.1 % 1, c[1]*2.3 % 1)
        for k in range(5):
            u = np.stack([q[k][:, AX[k][0]]/me[0] + o[0], -q[k][:, AX[k][1]]/me[1] + o[1]], 1)
            for t in ((0, 1, 2), (0, 2, 3)): T.append(w[k][list(t)]); N.append(np.tile(M @ FN[k], (3, 1))); U.append(u[list(t)]); P.append(m)
    return np.array(T), np.array(N), np.array(U), np.array(P)
def litter(k3, T, spots, n, seed, zmax=5.0, steep=.45):
    """Bricks, tiles, splinters where they would end up."""
    R = random.Random(seed); B = BITS[k3]; W = np.cumsum([b[4] for b in B]); xy = np.array([spots(R) for _ in range(n*3)]); h, nn, o = drop(T, xy); it, pcs = [], []
    for (x, y), z, u, t in zip(xy, h, nn, o):
        if len(it) >= n: break
        if u[2] < steep or z > zmax or max(abs(x), abs(y)) > 6.35: continue
        mt, a, b, c, _ = B[int(np.searchsorted(W, R.random()*W[-1]))]; s = (R.uniform(*a), R.uniform(*b), R.uniform(*c)); e = np.array([math.cos(q := R.uniform(0, 6.283)), math.sin(q), 0]); u = u + np.array([R.gauss(0, .16), R.gauss(0, .16), 0]); u /= np.linalg.norm(u); e = e - u*(e @ u); e /= np.linalg.norm(e); M = np.stack([e, np.cross(u, e), u], 1); p = np.array([x, y, z]) + u*s[2]*R.uniform(.12, .42); it.append((p, M, s, len(pcs), mt, R.uniform(-.34, -.05))); pcs.append((mt, "loose piece", "Rubble", [round(float(v), 3) for v in (*(p-.1), *(p+.1))], 0))
    return (*boxes(it), pcs) if it else None
def blaze(p, s, n, seed):
    """One tall flame and lower ones round it."""
    R = random.Random(seed*7 + 3); o = [dict(p=list(p), w=.80*s, h=1.25*s, f=R.randrange(16), m=R.choice((-1, 1)), g=1.75)]
    for i in range(n-1): a = 6.283*i/(n-1) + R.uniform(-.4, .4); q = R.uniform(.50, .86); o.append(dict(p=[p[0] + math.cos(a)*.42*s, p[1] + math.sin(a)*.42*s, p[2] - .05*s], w=.68*s*q, h=1.05*s*q, f=R.randrange(16), m=R.choice((-1, 1)), g=1.55))
    return o
def drape(T, N, U, P, K, ids, noise=.03):
    """Silk and canvas that has come down lies over whatever is below it."""
    soft = np.isin(K, ids); hard = T[~soft]; L6.build(len(hard), pf(f32(hard))); out = [(T[~soft], N[~soft], U[~soft], P[~soft], K[~soft])]; big_ = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3)); fc = lambda *q: [ctypes.c_float(float(x)) for x in q]
    for k in ids:
        m = K == k
        if not m.any(): continue
        t, nn, u, p = cutdown(T[m].astype(float), N[m], U[m], P[m], .26); v = t.reshape(-1, 3); lo, hi = v.min(0), v.max(0); c = (lo+hi)/2; big = hi[2]-lo[2] > .9; th = (v[:, 2]-lo[2])/max(hi[2]-lo[2], .8); half = float(max(hi[0]-lo[0], hi[1]-lo[1]))/2*(1.10 if big else 1) + .8; n = int(2*half/.024); H = np.empty((n, n), np.float32); L6.heights2(n, *fc(c[0], c[1], half, hi[2] + .25), pf(H)); H = np.maximum(H, 0); H = np.maximum(cv2.dilate(cv2.erode(H, big_), big_), 0); px = 2*half/n
        for _ in range(60): H = np.maximum(H, cv2.dilate(H, ker) - px*1.9)
        H = cv2.GaussianBlur(H, (0, 0), 3); q = v.copy()
        if big: q[:, :2] = c[:2] + (v[:, :2]-c[:2])*1.10
        ix = lambda a, o: np.clip(((a - o + half)/(2*half)*n).astype(int), 0, n-1); wz = .5*np.sin(q[:, 0]*5.1 + 1.3*np.sin(q[:, 1]*3.7)) + .5*np.sin(q[:, 1]*6.3 + 1.1*np.sin(q[:, 0]*4.3)); q[:, 2] = H[ix(q[:, 1], c[1]), ix(q[:, 0], c[0])] + .05 + (.26*th if big else .05*th) + noise*wz; t = q.reshape(-1, 3, 3); f = np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]); key = np.round(q*500).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); fl = np.repeat(f, 3, 0); acc = np.zeros((inv.max()+1, 3)); np.add.at(acc, inv, np.where(fl[:, 2:] < 0, -fl, fl)); a = acc[inv]; a /= np.linalg.norm(a, axis=1, keepdims=True) + 1e-12; out.append((t, a.reshape(-1, 3, 3), u, p, np.full(len(t), k)))
    return tuple(np.concatenate([o[i] for o in out]) for i in range(5))
def cutdown(T, N, U, P, lim):
    global LIM_
    for _ in range(9):
        e = np.stack([np.linalg.norm(T[:, 2]-T[:, 1], axis=1), np.linalg.norm(T[:, 0]-T[:, 2], axis=1), np.linalg.norm(T[:, 1]-T[:, 0], axis=1)], 1); w = e.max(1) > lim
        if not w.any(): break
        r = np.arange(w.sum()); j = e[w].argmax(1); a, b, c = (j+1) % 3, (j+2) % 3, j; sp = lambda X: (np.stack([X[r, c], X[r, a], (X[r, a]+X[r, b])/2], 1), np.stack([X[r, c], (X[r, a]+X[r, b])/2, X[r, b]], 1)); t1, t2 = sp(T[w]); n1, n2 = sp(N[w]); u1, u2 = sp(U[w]); T = np.concatenate([T[~w], t1, t2]); N = np.concatenate([N[~w], n1, n2]); U = np.concatenate([U[~w], u1, u2]); P = np.concatenate([P[~w], P[w], P[w]])
    return T, N, U, P
def make(f, s, cut=True):
    w = Wreck(f); z = np.load(W6D + f + "_sim.npz"); k3 = f[:2]; n = len(w.ch); dust, gone, st = z["dust"], z["gone"], z["stage"]; hide = [k for k in range(n) if 0 < dust[k] <= s or (s == 3 and gone[k])]; loc, quat = z[f"loc{s}"][-1].astype(float), z[f"quat{s}"][-1].astype(float); T, N, keep = w.place(loc, quat, hide=hide); T, N, U, P, K = T[keep], N[keep], w.U[keep], w.P[keep], w.K[keep]; pcs = list(w.pieces)
    def add(e, k=-2):
        nonlocal T, N, U, P, K, pcs
        T, N, U, P, K = np.concatenate([T, e[0]]), np.concatenate([N, e[1]]), np.concatenate([U, e[2]]), np.concatenate([P, e[3] + len(pcs)]), np.concatenate([K, np.full(len(e[0]), k)]); pcs += e[4]
    if k3 != "ag" or s == 3:
        ids = None if s == 3 else set(z[f"ext{s}"].tolist()); e = old6.hidden(f, w.pieces); m = np.ones(len(e[0]), bool) if ids is None else np.isin(e[3], list(ids)); add((e[0][m], e[1][m], e[2][m], e[3][m], e[4]), -1)
    if s == 3: mT, mN, mm = old6.mound(f); add((mT, mN, np.stack([mT[..., 0]/3, -mT[..., 1]/3], 2), np.zeros(len(mT), int), [(mm, "rubble mound", "Rubble", [-2.6, -2.6, .3, 2.6, 2.6, 1.7], 1)]))
    soft = [k for k in range(n) if z["soft"][k] and st[k] <= s and k not in hide]
    if soft: T, N, U, P, K = drape(T, N, U, P, K, soft)
    # where stones burst and crumbled: rubble lies under those places
    src = np.array([w.c[k][:2] if not z["burst"][k] else z[f"loc{dust[k]}"][-1][k][:2]*.93 for k in range(n) if 0 < dust[k] <= s and not gone[k]] or [[3.6, -3.6]])
    def spots(R):
        q = R.random()
        if s < 3:
            c = src[R.randrange(len(src))]; o = 1.0 if q < .6 else 1.32; return (c[0]*o + R.gauss(0, .42), c[1]*o + R.gauss(0, .42))
        if q < .56: return (R.uniform(-3.1, 3.1), R.uniform(-3.1, 3.1))
        if q < .70: return (R.uniform(-4.9, 4.9), R.uniform(-4.9, 4.9))
        t, d = R.uniform(-5.2, 5.2), 4.98 + abs(R.gauss(0, .48)); return ((t, -d), (d, t), (t, d), (-d, t))[R.randrange(4)]
    fly = [k for k in range(n) if w.ch[k]["name"].startswith("balloon") and st[k] > s] if s < 3 else []; low = ~np.isin(K, fly)
    li = litter(k3, T[low], spots, {1: 70, 2: 160, 3: 380}[s] if k3 != "ag" else {1: 45, 2: 110, 3: 300}[s], 5 + s + sum(map(ord, f)))
    if li: add(li)
    # fire
    low = ~np.isin(K, fly); TL, PL_, KL = T[low], P[low], K[low]; fx, smoke, lamps, F = [], [], [], []; mats = np.array([p[0] for p in pcs]); R = random.Random(s*17 + sum(map(ord, f)))
    for i, (x, y, sz, big) in enumerate((FIRES0 if k3 == "ag" else FIRES)[s]):
        xy = np.array([[x + R.gauss(0, .5), y + R.gauss(0, .5)] for _ in range(90)]); h, nn, o = drop(TL, xy); see = clear_view(T, np.stack([xy[:, 0], xy[:, 1], h + .35], 1)); burn = np.array([mats[PL_[q]] in BURN if q >= 0 else False for q in o]); onold = np.array([KL[q] == -1 if q >= 0 else True for q in o]); sc = see*2.0 + burn*1.6 + (nn[:, 2] > .55)*.8 - onold*1.5 - np.hypot(xy[:, 0]-x, xy[:, 1]-y)*.9 + (h > .5)*1.0; j = int(sc.argmax()); p = (float(xy[j, 0]), float(xy[j, 1]), float(h[j]) - .06); F.append((*p, sz)); fx += blaze(p, sz, 5 if sz > .8 else 4, i*7 + s); lamps.append([p[0], p[1], p[2] + .55*sz, "fire", 20*sz**1.4])
        if big: smoke.append(dict(x=p[0], y=p[1], z=p[2] + .55*sz, h={1: 6.2, 2: 7.6, 3: 5.6}[s]*(.8 + .18*sz), n={1: 17, 2: 20, 3: 13}[s], w0=.50*sz, w1={1: 2.4, 2: 3.0, 3: 2.3}[s]*(.70 + .22*sz), seed=i + s*5, shade=DARK[k3]*(1.0 if s < 3 else 1.9), alpha={1: .70, 2: .78, 3: .46}[s], gl=.16))
    if s == 2 and fly:                                                                    # one of the balloons still in the air has caught fire
        k = max(fly, key=lambda k: w.c[k][0] - w.c[k][1]); c = w.c[k]; q = K == k; ax = np.linalg.eigh(np.cov(T[q].reshape(-1, 3)[:, :2].T))[1][:, 1]; xy = np.array([c[:2] + ax*u + np.array([-ax[1], ax[0]])*v for u, v in ((-.9, -.25), (-.25, -.35), (.45, -.2), (1.05, -.1))]); h, _, _ = drop(T[q], xy)
        for i, ((x, y), z_) in enumerate(zip(xy, h)):
            if z_ > 1: sz = (1.0, 1.35, 1.2, .9)[i]; F.append((float(x), float(y), float(z_) - .10, sz*.62)); fx += blaze((float(x), float(y), float(z_) - .10), sz, 3, 60+i)
        smoke.append(dict(x=float(xy[1][0]), y=float(xy[1][1]), z=float(h[1]) + .6, h=5.0, n=14, w0=.8, w1=2.6, seed=77, shade=DARK[k3], alpha=.70, gl=.16)); lamps.append([float(xy[1][0]), float(xy[1][1]), float(h[1]) + .8, "fire", 40])
    keepfx = []                                                                          # torches and furnaces go on burning where what carries them still stands
    if s < 3:
        lost = np.array([k for k in range(n) if st[k] <= s]); cl = w.c[lost] if len(lost) else np.zeros((1, 3))+99; K0 = w.K >= 0; C0 = w.T[K0].mean(1); kk = w.K[K0]
        def holds(p): d = ((C0 - np.array(p))**2).sum(1); q = kk[np.argsort(d)[:8]]; return not np.isin(q, lost).any()
        fx += [dict(p=e["p"], w=e["w"], h=e["h"], f=e["f"], m=e["m"], g=e["g"]) for e in w.m["fx"] if holds(e["p"])]; old = [l for l in w.m["lamps"] if holds(l[:3])]; old.sort(key=lambda l: -l[4]); g = {1: 1.0, 2: .55}[s]; lamps += [[*l[:4], l[4]*(1 if l[3] == "fire" else g)] for l in old[:24-len(lamps)]]
    if cut: v = trim.visible2(T); T, N, U, P, K = T[v], N[v], U[v], P[v], K[v]
    use = np.unique(P); pcs = [pcs[i] for i in use]; P = np.searchsorted(use, P); so = soot(T, N, K, F, src, w, z, s, k3)
    return dict(L=w.L, T=T, N=N, U=U, P=P, K=K, pieces=pcs, moves=[-1]*len(pcs), movers=[], lamps=lamps, fx=fx, smoke=smoke, soot=so.astype(np.float32), glow={1: 1.0, 2: .6, 3: .20}[s], coat=({1: .10, 2: .26, 3: .62}[s], COAT[k3]), fires=F, hidden=hide)
def soot(T, N, K, F, src, w, z, s, k3):
    """Black above every fire and round every break."""
    v = T.reshape(-1, 3).astype(float); o = np.ones(len(v))
    for x, y, zf, sz in F: dz = v[:, 2]-zf; d = np.hypot(v[:, 0]-x, v[:, 1]-y); r = .62*sz + .22*np.maximum(dz, 0); a = np.exp(-(d/r)**2)*np.where(dz > -.45, np.exp(-np.maximum(dz, 0)/(2.0*sz)), np.exp(-(dz+.45)**2/.05)); o *= 1 - .97*a
    B = np.array([w.c[k] for k in range(len(w.ch)) if 0 < z["dust"][k] <= min(s, 2) and not z["gone"][k]])
    if len(B) and s < 3:
        for b in B: o *= 1 - .42*np.exp(-((v-b)**2).sum(1)/1.05**2)
    base = np.where(np.repeat(K, 3) == -1, {1: .0, 2: .05, 3: .10}[s], {1: .03, 2: .13, 3: .24}[s]); return (1 - o*(1-base)).reshape(-1, 3)
def save_state(f, s):
    d = make(f, s); A = {k: d.pop(k) for k in ("T", "N", "U", "P", "K", "soot")}; np.savez(W6D + f"{f}_d{s}.npz", **{k: v.astype(np.float32 if k in "TNU" or k == "soot" else np.int32) for k, v in A.items()}); json.dump(d, open(W6D + f"{f}_d{s}.json", "w"), default=float); return len(A["T"])
def load_state(f, s):
    z = np.load(W6D + f"{f}_d{s}.npz"); d = json.load(open(W6D + f"{f}_d{s}.json")); d.update({k: z[k] for k in ("T", "N", "U", "P", "K", "soot")}); d["pieces"] = [tuple(p) for p in d["pieces"]]; d["cache"] = W6D + f"ao_{f}_d{s}.npy"; return d
if __name__ == "__main__":
    for f in sys.argv[1].split(","):
        t = time.time(); print(f, {s: save_state(f, s) for s in (1, 2, 3)}, "triangles", round(time.time()-t, 1), "s", flush=True); [os.remove(W6D + f"ao_{f}_d{s}.npy") for s in (1, 2, 3) if os.path.exists(W6D + f"ao_{f}_d{s}.npy")]
