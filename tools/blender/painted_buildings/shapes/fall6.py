"""The fall, picture by picture: from badly damaged to the rubble pile, 24 pictures a second. Old stones, all of the ruin's, stand still in every one of them."""
from dress6 import *
FPS = 24; SHADE = dict(al=1.55, fe=2.0, ru=1.45, ag=1.75)                                            # the dust has the colour of what falls, a good deal lighter than the stones themselves
def dust_list(f, n=96):
    """Clouds thrown up by the fall: place, drift, size from and to, birth, life, thickness, picture, turn, side."""
    R = random.Random(sum(map(ord, f))*3 + 1); o = []
    for i in range(n):
        a = i*2.39996 + R.uniform(-.3, .3); inner = i % 5 < 2; r = R.uniform(.3, 3.0) if inner else R.uniform(3.4, 5.4); d = (r*math.cos(a), r*math.sin(a)); late = min(1, max(0, (d[0]*.7 + d[1]*.7 + 5.4)/10.8)); v = R.uniform(.7, 1.9)*(.45 if inner else 1.0); tb = .12 + .85*late + R.uniform(0, .70) + (.30 if inner else 0)
        o.append((round(d[0], 3), round(d[1], 3), round(R.uniform(.3, 1.1) + (R.uniform(.6, 3.0) if inner else 0), 3), round(v*math.cos(a), 3), round(v*math.sin(a), 3), round(R.uniform(.45, 1.25)*(1.5 if inner else 1), 3), round(R.uniform(1.0, 1.7), 3), round(R.uniform(3.8, 6.2), 3), round(tb, 3), round(R.uniform(2.8, 4.8), 3), round(R.uniform(.80, 1.0), 3), R.randrange(16), round(R.uniform(0, 6.283), 3), R.choice((-1, 1))))
    return o
def dust_at(L, t, shade):
    o = []
    for x, y, z, vx, vy, vz, w0, w1, tb, life, al, fr, ro, mi in L:
        a = t - tb
        if a <= 0 or a >= life: continue
        k = a/life; e = (1 - math.exp(-a/.9))*.9; w = w0 + (w1-w0)*(1 - math.exp(-a/.70)); o.append((x + vx*e, y + vy*e, z + vz*e + w*.10, w, w, 16+fr, mi, 0, 2, al*min(1, a/.14)*(1-k)**1.15, shade, ro + a*.10*mi))
    return o
LAST = 86                                                                                  # 3.6 seconds: by then every chunk lies where the rubble pile has it
ease = lambda a, b, x: (lambda t: t*t*(3-2*t))(min(1, max(0, (x-a)/(b-a))))
def pose(f, i, w=None, z=None):
    """Place, turn and size of every chunk at picture i of the last stretch. The slow sliding at the end is drawn together, so that the fall comes to rest in the pile."""
    z = np.load(W6D + f + "_sim.npz") if z is None else z; i = min(i, LAST); loc, quat = z["loc3"][i].astype(float), z["quat3"][i].astype(float); n = len(loc); sc = np.ones(n); rel, dust, burst = z["rel"], z["dust"], z["burst"]; a = ease(50, LAST, i)
    if a > 0: q1 = z["quat3"][-1].astype(float); q1 = q1*np.where((q1*quat).sum(1) < 0, -1, 1)[:, None]; loc = loc*(1-a) + z["loc3"][-1]*a; quat = quat*(1-a) + q1*a; quat /= np.linalg.norm(quat, axis=1, keepdims=True); sc[z["soft"]] = 1 - ease(LAST-14, LAST, i)
    for k in range(n):
        if 0 < dust[k] < 3: sc[k] = 0
        elif dust[k] == 3 or z["gone"][k]: r = rel[2][k] if rel[2][k] >= 0 else 6; sc[k] = np.clip(1 - (i - r)/(5.0 if burst[k] else 9.0), 0, 1)
    return loc, quat, sc
def picture(f, i, cut=False):
    w = Wreck(f); z = np.load(W6D + f + "_sim.npz"); k3 = f[:2]; loc, quat, sc = pose(f, i, w, z); hide = [k for k in range(len(sc)) if sc[k] <= .02]; T, N, keep = w.place(loc, quat, sc[:, None], hide); T, N, U, P, K = T[keep], N[keep], w.U[keep], w.P[keep], w.K[keep]; pcs = list(w.pieces)
    e = old6.hidden(f, w.pieces); T, N, U, P, K = np.concatenate([T, e[0]]), np.concatenate([N, e[1]]), np.concatenate([U, e[2]]), np.concatenate([P, e[3] + len(pcs)]), np.concatenate([K, np.full(len(e[0]), -1)]); pcs += e[4]
    mT, mN, mm = old6.mound(f); T, N, U, P, K = np.concatenate([T, mT]), np.concatenate([N, mN]), np.concatenate([U, np.stack([mT[..., 0]/3, -mT[..., 1]/3], 2)]), np.concatenate([P, np.full(len(mT), len(pcs))]), np.concatenate([K, np.full(len(mT), -2)]); pcs.append((mm, "rubble mound", "Rubble", [-2.6, -2.6, .3, 2.6, 2.6, 1.7], 1))
    d2 = make(f, 2, cut=False); q = d2["K"] == -2; base = len(pcs); use = np.unique(d2["P"][q]); mp = {p: j for j, p in enumerate(use)}; T, N, U = np.concatenate([T, d2["T"][q]]), np.concatenate([N, d2["N"][q]]), np.concatenate([U, d2["U"][q]]); P = np.concatenate([P, np.array([mp[p] for p in d2["P"][q]], int) + base]); K = np.concatenate([K, np.full(int(q.sum()), -2)]); pcs += [d2["pieces"][p] for p in use]
    t = i/FPS; k = max(0, 1 - t/.9); fx = [dict(e, w=e["w"]*(.4+.6*k), h=e["h"]*k) for e in d2["fx"] if k > .05]; extra = dust_at(dust_list(f), t, SHADE[k3]); sm = [dict(q, alpha=q["alpha"]*max(0, 1 - t/2.2)) for q in d2["smoke"]] if t < 2.2 else []; u = np.unique(P); so = np.where(np.repeat(K, 3) == -1, .06, .17).reshape(-1, 3)
    return dict(L=w.L, T=T, N=N, U=U, P=np.searchsorted(u, P), K=K, pieces=[pcs[j] for j in u], moves=[-1]*len(u), movers=[], lamps=[[*l[:4], l[4]*k] for l in d2["lamps"]] if k > .02 else [], fx=fx, smoke=sm, soot=so.astype(np.float32), glow=.6*(.35 + .65*k), coat=(.26 + .30*min(1, t/2.5), COAT[k3]), dust=extra)
if __name__ == "__main__":
    f, o, W = sys.argv[1], sys.argv[2], int(sys.argv[4]); r = []
    import look6
    for i in [int(x) for x in sys.argv[3].split(",")]: d = picture(f, i); q = Real6(f, data=d); r.append(shot6(q, W, W, 4.8, 29, -45, 37.5, 2, decal=look6.deck(f, "clear", 2), extra=[e for e in d["dust"]])["img"]); print(i, len(d["dust"]), flush=True)
    n = 4; r += [np.zeros_like(r[0])]*((-len(r)) % n); save(o, np.concatenate([np.concatenate(r[j:j+n], 1) for j in range(0, len(r), n)], 0))
