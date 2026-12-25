"""One unbroken story for every fortress: whole, damaged, critical, rubble, and every moment in between. Nothing is ever swapped for another model.
Every loose thing has a track: place, turn and size at every picture of three stretches. Chunks follow the fall that was worked out in sim6; bricks fly out of what is ground to dust; cloth settles on whatever it lands on;
old stones that were built over come to light where they always stood. Fires, smoke, soot, dust and lamps have times instead of states."""
from dress6 import *
import bpy, fall6, old6
from mathutils import Matrix, Quaternion
FPS = 24; N = {1: 78, 2: 99, 3: fall6.LAST}; MV = "<work>/data/move/"; os.makedirs(MV, exist_ok=True)
es = lambda a, b, x: (lambda t: t*t*(3-2*t))(np.clip((np.asarray(x, float)-a)/(b-a), 0, 1))
PART = {s: v for s, v in __import__("sim6").ORDER.items()}; from sim6 import place_of
COATK, GLOWK, BURNT = (0, .10, .26, .62), (1.0, 1.0, .60, .20), (0, .35, .65, .85); NBIT = {"ag": (24, 58, 150)}; NB = (34, 80, 190)
def nlerp(a, b, k): b = b*np.where((a*b).sum(-1, keepdims=True) < 0, -1, 1); q = a*(1-k) + b*k; return q/np.maximum(np.linalg.norm(q, axis=-1, keepdims=True), 1e-9)
def qmul(a, b): w, x, y, z = np.moveaxis(a, -1, 0); W, X, Y, Z = np.moveaxis(b, -1, 0); return np.stack([w*W-x*X-y*Y-z*Z, w*X+x*W+y*Z-z*Y, w*Y-x*Z+y*W+z*X, w*Z+x*Y-y*X+z*W], -1)
def axang(ax, a): ax = np.asarray(ax, float)/np.linalg.norm(ax); return np.concatenate([[math.cos(a/2)], ax*math.sin(a/2)])
def brick(sz, jit):
    """A small block round its own middle, all six sides."""
    F = np.array([[[1, -1, -1], [1, 1, -1], [1, 1, 1], [1, -1, 1]], [[-1, 1, -1], [-1, -1, -1], [-1, -1, 1], [-1, 1, 1]], [[1, 1, -1], [-1, 1, -1], [-1, 1, 1], [1, 1, 1]], [[-1, -1, -1], [1, -1, -1], [1, -1, 1], [-1, -1, 1]], [[-1, -1, 1], [1, -1, 1], [1, 1, 1], [-1, 1, 1]], [[-1, 1, -1], [1, 1, -1], [1, -1, -1], [-1, -1, -1]]], float); q = F*np.array(sz)/2*(1 + jit*np.where(F[..., 2:] > 0, 1, 0)); return q
class Story:
    def __init__(s, f):
        s.f, s.k3 = f, f[:2]; s.w = w = Wreck(f); z = s.z = {k: v for k, v in np.load(W6D + f + "_sim.npz").items()}; s.nc = n = len(w.ch); s.st, s.dust, s.burst = z["stage"], z["dust"], z["burst"].astype(bool); s.gone = z["gone"].astype(bool); s.ball = np.array([c["name"].startswith("balloon") for c in w.ch]); s.dust, s.burst = np.where(s.ball, 0, s.dust), s.burst & ~s.ball; s.soft = (z["soft"] | s.ball) & (s.dust == 0) & ~s.gone; s.R = random.Random(sum(map(ord, f)))
        s.chunk_tracks(); s.blocks = []; s.pieces = list(w.pieces)
        hard = (w.K >= 0) & ~np.isin(w.K, np.where(s.soft)[0]); s.put(w.T[w.K == -1], w.N[w.K == -1], w.U[w.K == -1], w.P[w.K == -1], np.full(int((w.K == -1).sum()), -1)); s.put(w.T[hard] - w.c[w.K[hard]][:, None], w.N[hard], w.U[hard], w.P[hard], w.K[hard]); s.stones(); s.mound(); s.cloth(); s.loose(); s.fires(); s.dusts(); s.tidy(); s.works()
    # ── geometry ──
    def put(s, T, N_, U, P, G): len(T) and s.blocks.append([np.asarray(T, np.float64), np.asarray(N_, np.float64), np.asarray(U, np.float64), np.asarray(P, np.int64), np.asarray(G, np.int64)])
    def track(s, m):
        """Room for m more tracks: at rest in the middle, size 0."""
        a = s.L[1].shape[1]
        for q in (1, 2, 3): k = N[q]+1; s.L[q] = np.concatenate([s.L[q], np.zeros((k, m, 3))], 1); s.Q[q] = np.concatenate([s.Q[q], np.tile([1., 0, 0, 0], (k, m, 1))], 1); s.S[q] = np.concatenate([s.S[q], np.zeros((k, m))], 1)
        return a
    def chunk_tracks(s):
        """Each chunk's own fall, drawn together in time where it takes too long, so that everything lies still when a stretch ends."""
        z, n = s.z, s.nc; s.L, s.Q, s.S, s.t0, s.t1, s.hit = {}, {}, {}, {}, {}, {}
        for q in (1, 2, 3):
            L, Q = z[f"loc{q}"].astype(float), z[f"quat{q}"].astype(float); F = len(L); rel = z["rel"][q-1]; e = N[q]; i = np.arange(e+1, dtype=float); v = np.linalg.norm(np.diff(L, axis=0), axis=2)*FPS; tw = 2*np.arccos(np.clip(np.abs((Q[1:]*Q[:-1]).sum(2)), 0, 1))*FPS; mov = (v > .25) | (tw > .6); A, B, C = np.repeat(L[:1], e+1, 0), np.repeat(Q[:1], e+1, 0), np.ones((e+1, n)); t0, t1, hit = np.full(n, -1.), np.full(n, -1.), []
            for k in range(n):
                if 0 < s.dust[k] < q: C[:, k] = 0; continue
                r = float(rel[k]); bz = bool(s.burst[k]) and s.dust[k] == q                         # it bursts only in the stretch in which it is ground to dust
                if s.gone[k]:
                    if q == 3 or s.st[k] == q: r = r if r >= 0 else 6.; C[:, k] = np.clip(1 - (i-r)/8, 0, 1); t0[k] = r
                    if s.st[k] < q: C[:, k] = 0
                    continue
                if s.ball[k]:                                                                      # a balloon loses its gas and sinks, turning a little, until its silk lies over what is there
                    c0 = L[0, k] if q > 1 else s.w.c[k]
                    if s.st[k] != q: A[:, k] = s.L[q-1][-1, k] if q > s.st[k] else c0; B[:, k] = s.Q[q-1][-1, k] if q > s.st[k] else Q[0, k]; continue
                    a, b = min(max(r, 0.), .28*e if q < 3 else 8.) + (4 if q == 3 else 0), e-10.; c0 = s.w.c[k]; u = np.clip((i-a)/(b-a), 0, 1); u = u*u*(1.6-.6*u); to = c0*np.array([.42, .42, 0]) + (0, 0, 3.2) if q == 3 else c0*np.array([.93, .93, 0]) + (0, 0, 7.4); A[:, k] = c0*(1-u[:, None]) + to*u[:, None] + np.stack([.22*np.sin(i*.16 + k), .18*np.sin(i*.13 + 2*k), 0*i], 1)*(np.sin(math.pi*u)[:, None]); an = .42*u; ax = np.array([-c0[1], c0[0], .3]); ax /= np.linalg.norm(ax); B[:, k] = np.stack([np.cos(an/2), *(ax[c]*np.sin(an/2) for c in range(3))], 1); t0[k], t1[k] = a, b; continue
                if r < 0: continue
                if s.dust[k] == q and not bz: d = np.maximum(i-r, 0)/FPS; A[:, k, 2] -= 4.9*d**2; C[:, k] = np.clip(1 - (i-r-1)/9, 0, 1); t0[k] = r; t1[k] = r+9; continue                    # ground to dust where it stood
                m = np.where(mov[:, k])[0]
                if bz: a, b = (float(m.min()) if len(m) else r), max(r, float(m.min())+2 if len(m) else r)
                else: a, b = r, (float(m.max())+3 if len(m) else r)
                g = max(1., (b-a)/max(e-6-a, 8.)); tau = np.clip(np.where(i <= a, i, a + (i-a)*g), 0, F-1); j = np.minimum(tau.astype(int), F-2); u = (tau-j)[:, None]; A[:, k] = L[j, k]*(1-u) + L[j+1, k]*u; B[:, k] = nlerp(Q[j, k], Q[j+1, k], u); t0[k], t1[k] = a, a + (b-a)/g
                if bz: C[:, k] = np.clip(1 - (i-t1[k])/5, 0, 1)
                else: h = es(e-10, e, i)[:, None]; A[:, k] = A[:, k]*(1-h) + L[-1, k]*h; B[:, k] = nlerp(B[:, k], np.repeat(Q[-1:, k], e+1, 0), h)
                p0, p1 = A[0, k].copy(), L[-1, k].copy()
                if A[:, k, 2].max() - max(p0[2], p1[2]) > .95:                                     # the reckoning kicked it into the air: a plain throw to the same resting place instead
                    p1[:2] = np.clip(p1[:2], -6.1, 6.1); hi = max(p0[2], p1[2]) + .28; v0 = math.sqrt(19.6*(hi-p0[2])); T_ = v0/9.8 + math.sqrt(2*(hi-p1[2])/9.8); a = max(a, r); a = min(a, e-22.); kk = min(1., (e-5-a)/FPS/T_); t = np.clip((i-a)/FPS/kk, 0, T_); f = t/T_; A[:, k, :2] = p0[:2]*(1-f[:, None]) + p1[:2]*f[:, None]; A[:, k, 2] = np.where(f >= 1, p1[2], p0[2] + v0*t - 4.9*t*t); q0, q1 = Q[0, k], Q[-1, k]; q1 = q1*(1 if q0 @ q1 >= 0 else -1); an = math.acos(min(1., float(q0 @ q1))); sn = math.sin(an); B[:, k] = (q0*np.sin((1-f[:, None])*an) + q1*np.sin(f[:, None]*an))/sn if sn > .02 else B[:, k]*0 + q1; t0[k], t1[k] = a, a + T_*FPS*kk
                    if bz: C[:, k] = np.clip(1 - (i-t1[k])/5, 0, 1)
                    hit.append((t1[k], k, 9.8*T_ - v0)); continue
                vz = np.diff(L[:, k, 2])*FPS; w = np.where((vz[:-1] < -2.6) & (vz[1:] > vz[:-1]*.45))[0]; hit += [(a + (float(x)-a)/g, k, float(-vz[x])) for x in w[:2]]
            o = np.abs(A[..., :2]) - 5.0; far = (.30 + .95*(1 - es(.9, 3.4, A[..., 2])))[..., None]; A[..., :2] = np.where(o > 0, np.sign(A[..., :2])*(5.0 + far*(1 - np.exp(-np.maximum(o, 0)/far))), A[..., :2])            # nothing flies far from the walls: high up it stays close, and only what has come down lies further out
            A, B, t0, t1, hit = s.calm(q, A, B, C, t0, t1, hit)
            s.L[q], s.Q[q], s.S[q], s.t0[q], s.t1[q], s.hit[q] = A, B, C, t0, t1, hit
    def calm(s, q, A, B, C, t0, t1, hit, lim=.46):
        """No chunk ever covers more than lim metres in one picture (its furthest corner counted): where the reckoning threw it, the same way is gone in a few pictures instead of one, and it gathers speed first."""
        e = len(A)-1; i = np.arange(e+1, dtype=float); ker = np.array([1, 2, 3, 2, 1])/9.; new = {}
        for k in range(s.nc):
            if s.ball[k] or s.gone[k] or t0[k] < 0 or s.dust[k] == q and not s.burst[k]: continue
            r = float(np.clip(s.w.ch[k]["vol"]**(1/3)*.62, .25, .9)); an = 2*np.arccos(np.clip(np.abs((B[1:, k]*B[:-1, k]).sum(1)), 0, 1)); d = np.linalg.norm(np.diff(A[:, k], axis=0), axis=1) + r*an
            if d.max() <= lim: continue
            z = np.concatenate([[0], np.cumsum(d)]); lo = z.copy(); hi = z.copy()
            for j in range(1, e+1): lo[j] = min(z[j], lo[j-1] + lim)
            for j in range(e-1, -1, -1): hi[j] = max(z[j], hi[j+1] - lim)
            w = .62 if lo[e] > z[e]-1e-6 else 0.; w = 1. if hi[0] > 1e-6 and w else w; y = lo*w + hi*(1-w); y = np.convolve(np.pad(y, 2, mode="edge"), ker, "valid"); y[0], y[e] = 0, z[e]; y = np.maximum.accumulate(np.clip(y, 0, z[e]))
            zz = z + 1e-5*i; tau = np.interp(y + 1e-5*i, zz, i); tau = np.maximum.accumulate(tau); j = np.minimum(tau.astype(int), e-1); u = (tau-j)[:, None]; A[:, k] = A[j, k]*(1-u) + A[j+1, k]*u; B[:, k] = nlerp(B[j, k], B[j+1, k], u); new[k] = back = (lambda t, tau=tau: float(np.interp(t, tau + 1e-6*i, i))); t0[k] = min(back(t0[k]), t0[k]); t1[k] = max(back(t1[k]), t0[k]+1) if t1[k] >= 0 else t1[k]
            if s.burst[k] and s.dust[k] == q: t1[k] = min(t1[k], e-7.); C[:, k] = np.clip(1 - (i-t1[k])/5, 0, 1)
        return A, B, t0, t1, [(new[k](t), k, v) if k in new else (t, k, v) for t, k, v in hit]
    def stones(s):
        """The ruin's stones that were built over: each comes to light when the last thing round it lets go."""
        T, N_, U, P, pcs = old6.hidden(s.f, s.w.pieces); w = s.w; key = {}; g = np.zeros(len(pcs), int); box = []
        for i in sorted(range(len(pcs)), key=lambda i: -(pcs[i][3][5]-pcs[i][3][2])):
            b = pcs[i][3]; c = (round((b[0]+b[3])/2, 1), round((b[1]+b[4])/2, 1)); j = next((j for j, (nm, q) in enumerate(box) if nm == pcs[i][1] and q[0]-.06 <= c[0] <= q[3]+.06 and q[1]-.06 <= c[1] <= q[4]+.06 and b[2] >= q[2]-.05 and b[5] <= q[5]+.05), None)
            if j is None: j = len(box); box.append((pcs[i][1], list(b)))
            g[i] = j
        a = s.track(len(box)); s.stone0, s.nstone = a, len(box); C = w.T[w.K >= 0].mean(1); K = w.K[w.K >= 0]; mid = np.array([[(b[q]+b[q+3])/2 for q in range(3)] for _, b in box]).reshape(-1, 3); s.born = []
        for j, (_, b) in enumerate(box):
            lo, hi = np.array(b[:3]) + .02, np.array(b[3:]) - .02; k = np.unique(K[((C > lo) & (C < hi)).all(1)]); k = k[~s.gone[k]]; ev = max(((int(s.st[x]), float(s.t0[int(s.st[x])][x]) + 1) for x in k), default=(1, 0.)); s.born.append(ev)
            for q in (1, 2, 3): s.L[q][:, a+j] = mid[j]; s.S[q][:, a+j] = 1 if q > ev[0] else 0 if q < ev[0] else (np.arange(N[q]+1) >= ev[1])*1.
        base = len(s.pieces); s.pieces += pcs; s.put(T - mid[g[P]][:, None], N_, U, P + base, g[P] + a)
    def mound(s):
        """The heap in the middle grows from below the floor while the keep comes down on it."""
        T, N_, m = old6.mound(s.f); a = s.track(1); s.moundg = a; s.L[3][:, a, 2] = -1.75*(1 - es(14, 62, np.arange(N[3]+1))); s.S[3][:, a] = 1; s.S[3][0, a] = 0; s.pieces.append((m, "rubble mound", "Rubble", [-2.6, -2.6, .3, 2.6, 2.6, 1.7], 1)); s.put(T, N_, np.stack([T[..., 0]/3, -T[..., 1]/3], 2), np.full(len(T), len(s.pieces)-1), np.full(len(T), a))
    def cloth(s):
        """Silk, flags and balloons: they fall like everything else and then settle, corner by corner, on what is under them."""
        w = s.w; ids = np.where(s.soft)[0]; m = np.isin(w.K, ids); s.cl = dict(T=np.zeros((0, 3, 3)))
        if not m.any(): return
        t, n, u, pk = cutdown(w.T[m].astype(float), w.N[m], w.U[m], w.P[m].astype(np.int64)*1000 + w.K[m], .30); g = pk % 1000; s.put(t - w.c[g][:, None], n, u, pk//1000, g); ci = len(s.blocks)-1; s.cb = ci; tl, nl = s.blocks[ci][0], s.blocks[ci][1]; s.cl = dict(g=g, q={}, n={})
        for q in (1, 2, 3):
            T, _, vis, G_ = s.at(q, N[q], cloth=False); H = T[vis]; H = H[~np.isin(G_[vis], ids)]; down = ids[s.st[ids] <= q]; Tq, Nq = np.zeros_like(tl), np.zeros_like(tl); L6.build(len(H), pf(f32(H)))
            for k in down: x = g == k; v = qrot(np.repeat(s.Q[q][-1, k][None], 3*x.sum(), 0), tl[x].reshape(-1, 3)) + s.L[q][-1, k]; Tq[x], Nq[x] = settle(v)
            s.cl["q"][q], s.cl["n"][q] = Tq, Nq
    def mix(s, q, i):
        """How far each cloth is what it was before this stretch, and how far what it will be after it."""
        m1, m2 = np.zeros(s.nc), np.zeros(s.nc)
        for k in np.where(s.soft)[0]:
            if s.st[k] > q: continue
            if s.st[k] < q: m2[k] = es(3, 60 if q == 3 else N[q], i); m1[k] = 1-m2[k]; continue           # what lies there already only slides along with what is under it
            a, b = max(s.t0[q][k], 0), s.t1[q][k]; b = min(max(b, a+16), N[q]-3); m2[k] = es(b-13, b+2, i)
        return m1, m2
    def at(s, q, i, cloth=True, clock=None):
        """Corners, normals, what is there at all, and tracks, at picture i of stretch q."""
        i0 = min(int(i), N[q]); i1 = min(i0+1, N[q]); u = i-i0 if i1 > i0 else 0.; L, S_ = s.L[q][i0]*(1-u) + s.L[q][i1]*u, s.S[q][i0]*(1-u) + s.S[q][i1]*u; Q = nlerp(s.Q[q][i0], s.Q[q][i1], u) if u else s.Q[q][i0]; TT, NN, VV, GG = [], [], [], []
        for b, (T, N_, U, P, G) in enumerate(s.blocks):
            if clock is not None and s.mv is not None: T, N_ = s.turned(b, T, N_, P, G, clock)
            if G[0] == -1: TT.append(T); NN.append(N_); VV.append(np.ones(len(T), bool)); GG.append(G); continue
            k = np.repeat(G, 3); t = (qrot(Q[k], T.reshape(-1, 3)*S_[k][:, None]) + L[k]).reshape(-1, 3, 3); n = qrot(Q[k], N_.reshape(-1, 3)).reshape(-1, 3, 3)
            if cloth and getattr(s, "cb", -1) == b:
                m1, m2 = s.mix(q, i); a1, a2 = m1[G][:, None, None], m2[G][:, None, None]; c = s.cl; t = t*(1-a1-a2) + (c["q"][q-1]*a1 if q > 1 else 0) + c["q"][q]*a2; n = n*(1-a1-a2) + (c["n"][q-1]*a1 if q > 1 else 0) + c["n"][q]*a2; n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
            TT.append(t); NN.append(n); VV.append(S_[G] > .02); GG.append(G)
        return np.concatenate(TT), np.concatenate(NN), np.concatenate(VV), np.concatenate(GG)
    mv = None
    def tidy(s):
        """Long triangles in two, as the pictures need them; one place that says what every triangle is."""
        for b, (T, N_, U, P, G) in enumerate(s.blocks):
            if b == getattr(s, "cb", -1): continue
            T, N_, U, k = sub3(T, N_, U, P*8192 + G + 1); s.blocks[b] = [T, N_, U, k//8192, k % 8192 - 1]
        s.P = np.concatenate([b[3] for b in s.blocks]); s.U = np.concatenate([b[2] for b in s.blocks]); s.G = np.concatenate([b[4] for b in s.blocks]); s.n = len(s.P)
    def works(s):
        """The machines: which triangles each one turns, and when it stops: with the first of its parts to let go, or for good when everything comes down."""
        s.mv = s.w.m["movers"]; of = np.full(len(s.pieces), -1)
        for i, p in enumerate(s.pieces[:len(s.w.pieces)]): of[i] = next((k for k, m in enumerate(s.mv) if p[2] in m["groups"] and (not m.get("only") or p[1] in m["only"])), -1)
        s.pm = of; s.bm = []; s.stop = []
        for T, N_, U, P, G in s.blocks: m = of[P]; s.bm.append([(k, np.where(m == k)[0]) for k in np.unique(m[m >= 0])])
        for k in range(len(s.mv)):
            g = np.unique(np.concatenate([b[4][x] for b, r in zip(s.blocks, s.bm) for j, x in r if j == k] or [np.zeros(0, int)])); g = g[(g >= 0) & (g < s.nc)]; s.stop.append(min(((int(s.st[x]), float(max(s.t0[int(s.st[x])][x], 0))) for x in g), default=(3, 0.)))
        s.stop = [e if e[0] < 3 else (3, 0.) for e in s.stop]
    def turned(s, b, T, N_, P, G, clock):
        if not s.bm[b]: return T, N_
        T, N_ = T.copy(), N_.copy()
        for k, x in s.bm[b]:
            m = s.mv[k]; a, dz = mover(m, clock[k])
            if abs(a) < 1e-6 and abs(dz) < 1e-6: continue
            c = np.array(m["pivot"]) - np.where((G[x] >= 0)[:, None], s.w.c[np.maximum(G[x], 0)], 0); q = axang(m["axis"], a)[None]; v = T[x] - c[:, None]; T[x] = qrot(np.repeat(q, 3*len(x), 0), v.reshape(-1, 3)).reshape(-1, 3, 3) + c[:, None] + np.array([0, 0, dz]); N_[x] = qrot(np.repeat(q, 3*len(x), 0), N_[x].reshape(-1, 3)).reshape(-1, 3, 3)
        return T, N_
    # ── bricks ──
    def loose(s):
        """What is ground to dust sheds bricks, tiles and splinters. Each flies from there to where it will lie, hops once and stays. The next stretch keeps those that still have something under them."""
        w = s.w; B = BITS[s.k3]; W = np.cumsum([b[4] for b in B]); want = NBIT.get(s.k3, NB); s.bits = []; old = []
        for q in (1, 2, 3):
            R = random.Random(5 + q + sum(map(ord, s.f))); T, _, vis, G_ = s.at(q, N[q]); fly = [k for k in range(s.nc) if w.ch[k]["name"].startswith("balloon") and s.st[k] > q]; m = vis & ~np.isin(G_, fly); TL, GL = T[m], G_[m]; src = np.where((s.dust == q) & ~s.gone)[0]; src = src if len(src) else np.where(s.st == q)[0]; at_ = np.array([s.L[q][int(s.t1[q][k] if s.burst[k] else max(s.t0[q][k], 0)), k] for k in src]); at_[:, 2] = np.maximum(at_[:, 2], .25); keep = []
            for o in old:
                g = o["on"]; lost = g >= 0 and (g < s.nc and (q == 3 or s.st[g] == q))
                if lost: o["die"] = (q, max(float(s.t0[q][g]), 0.))
                else: keep.append(o)
            n = want[q-1] - len(keep); XY, SR = [], []
            for _ in range(n*3):
                u = R.random()
                if q < 3: j = R.randrange(len(src)); o = 1.0 if u < .6 else 1.32; p = (at_[j][0]*o + R.gauss(0, .42), at_[j][1]*o + R.gauss(0, .42))
                else:
                    p = (R.uniform(-3.1, 3.1), R.uniform(-3.1, 3.1)) if u < .56 else (R.uniform(-4.9, 4.9), R.uniform(-4.9, 4.9)) if u < .70 else (lambda t, d: ((t, -d), (d, t), (t, d), (-d, t))[R.randrange(4)])(R.uniform(-5.2, 5.2), 4.98 + abs(R.gauss(0, .48))); j = min((R.randrange(len(src)) for _ in range(5)), key=lambda x: (at_[x][0]-p[0])**2 + (at_[x][1]-p[1])**2)
                XY.append(p); SR.append(j)
            h, nn, o = drop(TL, np.array(XY)); new = []
            for (x, y), zc, u, t, j in zip(XY, h, nn, o, SR):
                if len(new) >= n: break
                if u[2] < .45 or zc > 5.0 or max(abs(x), abs(y)) > 6.35: continue
                mt, a, b, c, _ = B[int(np.searchsorted(W, R.random()*W[-1]))]; sz = (R.uniform(*a), R.uniform(*b), R.uniform(*c)); e = np.array([math.cos(v := R.uniform(0, 6.283)), math.sin(v), 0]); u = u + np.array([R.gauss(0, .16), R.gauss(0, .16), 0]); u /= np.linalg.norm(u); e = e - u*(e @ u); e /= np.linalg.norm(e); M = np.stack([e, np.cross(u, e), u], 1); p1 = np.array([x, y, zc]) + u*sz[2]*R.uniform(.12, .42)
                new.append(dict(mt=mt, sz=sz, jit=R.uniform(-.34, -.05), p=p1, q=np.array(Matrix(M).to_quaternion()), on=int(GL[t]) if t >= 0 else -1, born=q, src=int(src[j]), p0=at_[j] + np.array([R.gauss(0, .16), R.gauss(0, .16), R.gauss(0, .16)]), t0=(s.t1 if s.burst[src[j]] else s.t0)[q][src[j]] + R.uniform(0, 6 if q < 3 else 9), seed=R.random()))
            old = keep + new; s.bits += new
        a = s.track(len(s.bits)); s.bit0 = a; T_, N_, U_, P_, G_ = [], [], [], [], []
        for j, o in enumerate(s.bits):
            R = random.Random(int(o["seed"]*1e9)); q = o["born"]; g = a+j; dz = o["p0"][2]-o["p"][2]; vz = R.uniform(.3, 2.4) if dz > -.1 else math.sqrt(19.6*(-dz + .35)); Tm = (vz + math.sqrt(max(vz*vz + 19.6*dz, .01)))/9.8; Tm = max(Tm, .22); Th = R.uniform(.14, .28); o["t0"] = min(o["t0"], N[q]-3-FPS*.62*(Tm+Th)); room = (N[q]-2-o["t0"])/FPS; k = min(1., max(.62, room/(Tm+Th)));          # it has landed when the stretch ends
            i = np.arange(N[q]+1); t = (i-o["t0"])/FPS/k; d = o["p"]-o["p0"]; b = o["p0"] + d*np.array([1, 1, 1]) - np.array([d[0], d[1], 0])/max(np.hypot(d[0], d[1]), 1e-6)*min(.32, .14*np.hypot(d[0], d[1])); b[2] = o["p"][2]
            f = np.clip(t/Tm, 0, 1)[:, None]; P1 = o["p0"]*(1-f) + b*f; P1[:, 2] = np.where(t < Tm, o["p0"][2] + vz*t - 4.9*t*t, b[2]); P1[:, 2] = np.where((t > 0) & (t < Tm), np.maximum(P1[:, 2], min(o["p"][2], o["p0"][2])-.05), P1[:, 2]); h = np.clip((t-Tm)/Th, 0, 1)[:, None]; hop = R.uniform(.04, .13)*4*h*(1-h); P1 = P1*(1-h) + o["p"]*h + np.array([0, 0, 1])*hop; ax = np.array([R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, .5)]); ang = R.uniform(3.5, 9)*R.choice((-1, 1))*np.clip(1 - np.clip(t, 0, None)/(Tm+Th), 0, 1)**1.1; ax /= np.linalg.norm(ax); E = np.stack([np.cos(ang/2), *(ax[c]*np.sin(ang/2) for c in range(3))], 1); s.L[q][:, g] = P1; s.Q[q][:, g] = qmul(E, np.repeat(o["q"][None], len(E), 0)); s.S[q][:, g] = np.clip(t*FPS*k + .001, 0, 1)*(t > 0); o["land"] = o["t0"] + Tm*FPS*k
            for q2 in range(q+1, 4): s.L[q2][:, g] = o["p"]; s.Q[q2][:, g] = o["q"]; d_ = o.get("die"); s.S[q2][:, g] = 1 if not d_ or q2 < d_[0] else 0 if q2 > d_[0] else np.clip(1 - (np.arange(N[q2]+1)-d_[1])/4, 0, 1)
            F = brick(o["sz"], o["jit"]); me = DT.SC.get(DT.TEX.get(o["mt"])) if DT.TEX.get(o["mt"]) else (1, 1); AX = ((1, 2), (1, 2), (0, 2), (0, 2), (0, 1), (0, 1)); uo = (o["p"][0]*3.1 % 1, o["p"][1]*2.3 % 1); s.pieces.append((o["mt"], "loose piece", "Rubble", [round(float(v), 3) for v in (*(o["p"]-.1), *(o["p"]+.1))], 0))
            for c in range(6):
                n_ = np.cross(F[c][1]-F[c][0], F[c][2]-F[c][0]); n_ /= np.linalg.norm(n_); uv = np.stack([F[c][:, AX[c][0]]/me[0] + uo[0], -F[c][:, AX[c][1]]/me[1] + uo[1]], 1)
                for tr in ((0, 1, 2), (0, 2, 3)): T_.append(F[c][list(tr)]); N_.append(np.tile(n_, (3, 1))); U_.append(uv[list(tr)]); P_.append(len(s.pieces)-1); G_.append(g)
        s.put(np.array(T_), np.array(N_), np.array(U_), np.array(P_), np.array(G_))
    # ── fire ──
    def fires(s):
        """Every fire has a birth, a size that grows with the damage, and a death when what it burns on lets go."""
        w = s.w; D = FIRES0 if s.k3 == "ag" else FIRES; F = s.F = []; pair = {0: 0, 1: 1, 2: 3} if s.k3 == "ag" else {0: 0, 1: 2, 2: 3}; mats = np.array([p[0] for p in s.pieces]); P_ = np.concatenate([b[3] for b in s.blocks]); s.plumes = []
        for q in (1, 2, 3):
            T, _, vis, G_ = s.at(q, N[q]); fly = [k for k in range(s.nc) if w.ch[k]["name"].startswith("balloon") and s.st[k] > q]; m = vis & ~np.isin(G_, fly); TL, GL, PL_ = T[m], G_[m], P_[m]; TV = T[vis]; R = random.Random(q*17 + sum(map(ord, s.f))); done = set()
            for j, e in enumerate(F):
                if "die" in e: continue
                g = e["on"]
                if q == 3: e["die"] = (3, 2. + 2*(j % 4))
                elif 0 <= g < s.nc and s.st[g] == q: e["die"] = (q, max(float(s.t0[q][g]), 0.))
                else: i = pair[j]; e["sz"][q] = max(D[q][i][2]*.96, e["sz"][q-1]); e["big"] = e["big"] or D[q][i][3]; done.add(i)
            for i, (x, y, sz, big) in enumerate(D[q]):
                if i in done: continue
                xy = np.array([[x + R.gauss(0, .5), y + R.gauss(0, .5)] for _ in range(90)]); h, nn, o = drop(TL, xy); see = clear_view(TV, np.stack([xy[:, 0], xy[:, 1], h + .35], 1)); burn = np.array([mats[PL_[k]] in BURN if k >= 0 else False for k in o]); onold = np.array([(GL[k] == -1 or s.stone0 <= GL[k] < s.stone0 + s.nstone) if k >= 0 else True for k in o]); sc = see*2.0 + burn*1.6 + (nn[:, 2] > .55)*.8 - onold*1.5 - np.hypot(xy[:, 0]-x, xy[:, 1]-y)*.9 + (h > .5)*1.0; j = int(sc.argmax()); p = [float(xy[j, 0]), float(xy[j, 1]), float(h[j]) - .06]; t = PART[q][place_of((x, y))] + 13 + i if q < 3 else 70 + 5*i
                F.append(dict(p=p, sz={q: sz}, big=big, born=(q, float(t)), on=int(GL[o[j]]) if o[j] >= 0 else -1, cards=[[c["p"][0]-p[0], c["p"][1]-p[1], c["p"][2]-p[2], c["w"], c["h"], c["f"], c["m"], c["g"]] for c in blaze(p, 1.0, 5 if sz > .8 else 4, i*7 + q)], seed=i + q*5))
            if q == 2 and fly:
                k = max(fly, key=lambda k: w.c[k][0] - w.c[k][1]); c = w.c[k]; x_ = (G_ == k) & vis; ax = np.linalg.eigh(np.cov(T[x_].reshape(-1, 3)[:, :2].T))[1][:, 1]; xy = np.array([c[:2] + ax*u + np.array([-ax[1], ax[0]])*v for u, v in ((-.9, -.25), (-.25, -.35), (.45, -.2), (1.05, -.1))]); h, _, _ = drop(T[x_], xy)
                for i, ((x, y), zc) in enumerate(zip(xy, h)):
                    if zc > 1: sz = (1.0, 1.35, 1.2, .9)[i]; p = [float(x), float(y), float(zc) - .10]; F.append(dict(p=p, sz={2: sz}, big=0, born=(2, 46. + 5*abs(i-1)), on=int(k), soot=.62, lamp=40 if i == 1 else 0, cards=[[a["p"][0]-p[0], a["p"][1]-p[1], a["p"][2]-p[2], a["w"], a["h"], a["f"], a["m"], a["g"]] for a in blaze(p, 1.0, 3, 60+i)], seed=77 if i == 1 else 0, plume=i == 1))
        for j, e in enumerate(F):
            if e["big"] or e.get("plume"):
                P = {}
                for q, sz in e["sz"].items(): P[q] = dict(h={1: 6.2, 2: 7.6, 3: 5.6}[q]*(.8 + .18*sz), w0=.50*sz, w1={1: 2.4, 2: 3.0, 3: 2.3}[q]*(.70 + .22*sz), alpha={1: .70, 2: .78, 3: .46}[q], shade=DARK[s.k3]*(1.0 if q < 3 else 1.9)) if not e.get("plume") else dict(h=5.0, w0=.8, w1=2.6, alpha=.70, shade=DARK[s.k3])
                s.plumes.append(dict(fire=j, x=e["p"][0], y=e["p"][1], z=e["p"][2] + .55*max(e["sz"].values()), n=20, seed=e["seed"], gl=.16, by=P, born=e["born"], die=e.get("die")))
        # torches, furnaces and lamps go on until what carries them lets go
        K0 = w.K >= 0; C0 = w.T[K0].mean(1); kk = w.K[K0]
        def until(p):
            d = ((C0 - np.array(p))**2).sum(1); near = np.unique(kk[np.argsort(d)[:8]]); near = near[~s.gone[near]]; ev = [(int(s.st[k]), float(max(s.t0[int(s.st[k])][k], 0))) for k in near]; ev = min(ev) if ev else (3, 8.); return ev if ev[0] < 3 else (3, min(ev[1], 20.))
        s.torch = [dict(p=list(e["p"]), card=[e["w"], e["h"], e["f"], e["m"], e["g"]], die=until(e["p"])) for e in w.m["fx"]]; s.lamp = [dict(p=list(l[:3]), kind=l[3], e=l[4], die=until(l[:3])) for l in w.m["lamps"]]; s.lamp.sort(key=lambda l: -l["e"])
    # ── dust ──
    def dusts(s):
        """Clouds: where something is ground to dust, where something heavy lands, and with the blow that lights each fire. The last stretch has its own great cloud."""
        s.D = {}
        for q in (1, 2):
            R = random.Random(sum(map(ord, s.f))*5 + q); L = []
            def cloud(p, t, r, a, n, up=.5):
                for _ in range(n): v = R.uniform(.3, 1.0); g = R.uniform(0, 6.283); L.append((round(p[0] + R.gauss(0, r*.35), 3), round(p[1] + R.gauss(0, r*.35), 3), round(max(.15, p[2] + R.gauss(0, r*.3)), 3), round(v*math.cos(g), 3), round(v*math.sin(g), 3), round(R.uniform(.1, .7)*up*2, 3), round(r*.55, 3), round(r*R.uniform(1.7, 2.6), 3), round(max(0, t)/FPS + R.uniform(0, .12), 3), round(R.uniform(1.5, 2.7), 3), round(a*R.uniform(.8, 1), 3), R.randrange(16), round(R.uniform(0, 6.283), 3), R.choice((-1, 1))))
            for k in np.where((s.dust == q) & ~s.gone)[0]: r = min(1.5, max(.65, s.w.ch[k]["vol"]**(1/3)*1.5)); t = s.t1[q][k] if s.burst[k] else s.t0[q][k]; cloud(s.L[q][int(np.clip(t, 0, N[q])), k], t, r, .88, 3)
            for t, k, v in s.hit[q]:
                if s.dust[k] and not s.burst[k] or s.soft[k]: continue
                p = s.L[q][int(np.clip(t, 0, N[q])), k].copy(); p[2] = max(.2, p[2]-.2); cloud(p, t, min(1.35, .50 + .13*v), .75, 2, .3)
            for e in s.F:
                if e["born"][0] == q and e["on"] >= -1 and not e.get("soot"): cloud(np.array(e["p"]) + (0, 0, .2), e["born"][1]-9, .55*min(1.4, e["sz"][q]), .80, 2)
            s.D[q] = L
        s.D[3] = fall6.dust_list(s.f)
def mover(m, t):
    """How far a machine has turned, and how high it floats, t seconds into its run. The same formulas as the page and the Blender files."""
    rock = lambda b: math.cos(2*math.pi*t/b); press = lambda p: (lambda y, z: math.atan2(y, z) + math.acos(m["r"]/math.hypot(y, z)))(m["y"] - m["g"]*m["e"]*math.sin(p), m["z"] + m["g"]*m["e"]*math.cos(p)); a = 2*math.pi*t/m["turn"] if m["kind"] == "spin" else m["k"]*(press(2*math.pi*t/m["beat"]) - press(0)) if m["kind"] == "press" else 0. if m["kind"] == "bob" else m["tilt"]*(rock(m["beat"]) - 1); return a, m["bob"]*math.sin(2*math.pi*t/m["beat"]) if m.get("bob") else 0.
def settle(v):
    """Lays the corners of one cloth on the heights that were just built. Returns places and normals."""
    big_ = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (11, 11)); ker = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3)); fc = lambda *q: [ctypes.c_float(float(x)) for x in q]; lo, hi = v.min(0), v.max(0); c = (lo+hi)/2; big = hi[2]-lo[2] > .9; th = (v[:, 2]-lo[2])/max(hi[2]-lo[2], .8); half = float(max(hi[0]-lo[0], hi[1]-lo[1]))/2*(1.10 if big else 1) + .8; n = int(2*half/.024); H = np.empty((n, n), np.float32); L6.heights2(n, *fc(c[0], c[1], half, hi[2] + .25), pf(H)); H = np.maximum(H, 0); H = np.maximum(cv2.dilate(cv2.erode(H, big_), big_), 0); px = 2*half/n
    for _ in range(60): H = np.maximum(H, cv2.dilate(H, ker) - px*1.9)
    H = cv2.GaussianBlur(H, (0, 0), 3); q = v.copy()
    if big: q[:, :2] = c[:2] + (v[:, :2]-c[:2])*1.10
    ix = lambda a, o: np.clip(((a - o + half)/(2*half)*n).astype(int), 0, n-1); wz = .5*np.sin(q[:, 0]*5.1 + 1.3*np.sin(q[:, 1]*3.7)) + .5*np.sin(q[:, 1]*6.3 + 1.1*np.sin(q[:, 0]*4.3)); q[:, 2] = H[ix(q[:, 1], c[1]), ix(q[:, 0], c[0])] + .05 + (.26*th if big else .05*th) + .03*wz; t = q.reshape(-1, 3, 3); f = np.cross(t[:, 1]-t[:, 0], t[:, 2]-t[:, 0]); key = np.round(q*500).astype(np.int64); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); fl = np.repeat(f, 3, 0); acc = np.zeros((inv.max()+1, 3)); np.add.at(acc, inv, np.where(fl[:, 2:] < 0, -fl, fl)); a = acc[inv]; a /= np.linalg.norm(a, axis=1, keepdims=True) + 1e-12; return t, a.reshape(-1, 3, 3)
if __name__ == "__main__":
    t = time.time(); s = Story(sys.argv[1]); print(sys.argv[1], [len(b[0]) for b in s.blocks], "tracks", s.L[1].shape[1], "stones", s.nstone, "bits", len(s.bits), "fires", [(e["born"], e.get("die"), e["sz"]) for e in s.F][:12], "torches", len(s.torch), "dust", {k: len(v) for k, v in s.D.items()}, round(time.time()-t, 1), "s"); from collections import Counter; print(Counter(b[0] for b in s.born), [b for b in s.born if b[1] == 0][:3])
