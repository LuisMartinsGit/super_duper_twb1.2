"""Common hands: laying, pressing, growing, unrolling, cleaning the old stones, dust, light."""
from plan8 import *
import plan8, old6
RU = "<work>/data/geo5t/"
class Site(plan8.Site):
    T_ = 20.; magic = (0, 0, 0)
    def __init__(s, f): super().__init__(f); s.dust = []; s.R = random.Random(sum(map(ord, f))); s.delay = s.shine = None; s.sparks, s.work_fire, s.work_light = [], [], []; s.stones = np.zeros(len(s.pieces), bool)
    def add(s, *a): super().add(*a); s.stones = np.concatenate([s.stones, np.zeros(len(s.pieces)-len(s.stones), bool)])
    def lay(s, m, t0, d, up=.52, side=.14):
        """Set down from just above, a hand's width out from the wall."""
        c = s.c[m]; r = np.linalg.norm(c[:, :2], axis=1, keepdims=True); o = c[:, :2]/np.maximum(r, .3); s.tab.put(m, t0=t0, d=d, D=np.concatenate([o*side, np.full((len(c), 1), up)], 1), W=0, ease=FALL, fade=.35, bone=0, g=1, arc=0, swirl=0)
    def press(s, m, t0, d, far=.55): c = s.c[m]; o = c[:, :2]*(np.abs(c[:, :2]) >= np.abs(c[:, :2]).max(1, keepdims=True)-1e-6); o = np.sign(o); s.tab.put(m, t0=t0, d=d, D=np.concatenate([o*far, np.zeros((len(c), 1))], 1), W=0, ease=SLAM, fade=.3)
    def grow(s, m, t0, d, foot, how=GROW, g=(1, 1, .02)): s.tab.put(m, t0=t0, d=d, c=np.array(foot), D=0, W=0, g=np.array(g), ease=how, fade=0)
    def unit(s, m, t0, d, D=(0, 0, 0), W=(0, 0, 0), pivot=None, **k):
        """Pieces that move as one."""
        if not np.any(m): return
        c = (s.lo[m].min(0) + s.hi[m].max(0))/2 if pivot is None else np.array(pivot, float); s.tab.put(m, t0=t0, d=d, c=c, D=np.array(D, float), W=np.array(W, float), **k)
    def unroll(s, m, t0, d):
        """Cloth drops from its upper edge."""
        ix = np.where(m)[0]; t0 = np.broadcast_to(t0, len(ix)); c = np.stack([s.c[ix, 0], s.c[ix, 1], s.hi[ix, 2]], 1); s.tab.put(ix, t0=t0, d=d, c=c, D=0, W=0, g=np.array([1, 1, .03]), ease=GROW, fade=0, bone=0)
    def props(s, made, bones):
        T, N, U, P, pcs, tags = made; t = Table(len(pcs)); b = np.array([p[3] for p in pcs]); lo, hi = b[:, :3], b[:, 3:]; c = (lo+hi)/2; t.c = c.copy()
        for i, g in enumerate(tags):
            how = g.get("how", "lay"); k = dict(t0=g["t0"], d=g["d"], t1=g.get("t1", 9.), d1=g.get("d1", .01), bone=bones[g["bone"]] if g.get("bone") else 0)
            if how == "lay": o = c[i, :2]/max(np.linalg.norm(c[i, :2]), .3); k.update(D=np.array([*(o*.10), .40]), ease=FALL, fade=.35)
            elif how == "grow": z = g["foot"][2] if "foot" in g else lo[i, 2] if lo[i, 2] > -.5 else hi[i, 2]; k.update(c=np.array([c[i, 0], c[i, 1], z]), g=np.array([1, 1, .02]), ease=GROW, fade=0)
            elif how == "there": k.update(fade=.9, ease=EVEN)
            k.update(g.get("more", {})); t.put(i, **k)
        s.add(T, N, U, P, pcs, t)
    # ── the old stones ──
    def ruin(s, a, b):
        """The ruin as it is found: moss, plants and fallen stones. A wave of cleaning goes over it, and stone by stone the bare old masonry comes out. Everything that was there stays where it is."""
        wave = lambda c: a + (b-a)*(.55*np.clip(c[:, 2]/6.5, 0, 1) + .45*((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi)); n0 = len(s.pieces); old = np.array([g.startswith("Old stones:") for g in s.gp]); s.stones[:] = old | (s.gp == "Underground base"); m = np.where(old)[0]; s.tab.put(m, t0=wave(s.c[m]), d=.001, D=0, W=0, g=1, fade=0, ease=EVEN, kind=2, swirl=0, glow=0, arc=0, bone=0); s.wave = (a, b); s.tab.put(s.gp == "Underground base", t0=-1., d=.01, D=0, fade=0)
        T, N, U, P, pcs = old6.extra(s.pieces); t = Table(len(pcs)); c = np.array([[(p[3][k]+p[3][k+3])/2 for k in range(3)] for p in pcs]); t.c = c.copy(); t.put(slice(None), t0=wave(c), d=.001, kind=2); s.hid = (n0, n0 + len(pcs)); s.add(T.astype(float), N.astype(float), U.astype(float), P.astype(int), [tuple(p) for p in pcs], t); s.stones[n0:] = True
        z = np.load(RU + "A_site1.npz"); q = json.load(open(RU + "A_site1.json"))["pieces"]; use = [i for i, p in enumerate(q) if p[2] != "Underground base"]; mp = np.full(len(q), -1); mp[use] = np.arange(len(use)); k = mp[z["P"]] >= 0; pcs = [tuple(q[i]) for i in use]; t = Table(len(pcs)); b_ = np.array([p[3] for p in pcs]); c = (b_[:, :3] + b_[:, 3:])/2; t.c = c.copy(); soft = np.array([p[2] in ("Old tree", "Grass", "Ivy", "Fallen stones", "Earth") for p in pcs]); w = wave(c); t.put(slice(None), t1=np.where(soft, np.maximum(a, w-.012), w), d1=np.where(soft, .014, .0008), kind=1); s.c_ruin = (len(s.pieces), len(s.pieces) + len(pcs)); s.add(z["T"][k].astype(float), z["N"][k].astype(float), z["U"][k].astype(float), mp[z["P"][k]], pcs, t); s.puffs_wave(wave, 26)
    def covered(s):
        """Old stones that end up inside new walls are taken off the drawing once the walls have closed over them."""
        a, b = s.hid; new = np.where(~s.stones & (s.tab.t0 > 0) & (s.tab.t1 > 5) & (s.tab.bone == 0))[0]; C = s.c[new]; e = s.tab.t0[new] + s.tab.d[new]
        for i in range(a, b): m = ((C > s.lo[i]-.30) & (C < s.hi[i]+.30)).all(1); s.tab.t1[i] = min(.94, (float(e[m].max()) if m.any() else .60) + .004); s.tab.d1[i] = .001
    def rubble(s):
        """The other way to start: on the fortress's own rubble. Loose pieces are cleared, those on top first, and the wave of cleaning takes the soot off the old stones."""
        import move7 as M7, show7 as S7
        st = M7.Story(s.f); ao, so, _, _ = S7.bake(st); q = 3; T, N, vis, G = st.at(q, M7.N[q]); stone = (G >= st.stone0) & (G < st.stone0 + st.nstone); old = (G == -1) | stone; base = np.array([p[2] == "Underground base" for p in st.pieces])[st.P]; m = vis & ~base; key = np.where(old, st.P, 100000 + G); u, inv = np.unique(key[m], return_inverse=True); n0 = len(s.pieces); pcs = []; T = T[m]; ctr = np.array([np.bincount(inv, T[..., k].mean(1), len(u)) for k in range(3)]).T/np.bincount(inv, minlength=len(u))[:, None]; P = st.P[m]
        # one row per loose thing and material, so that every triangle keeps its own look
        k2 = inv.astype(np.int64)*100000 + P; u2, inv2 = np.unique(k2, return_inverse=True); t = Table(len(u2)); g = u2//100000; t.c = ctr[g]; pcs = [tuple(st.pieces[int(x % 100000)]) for x in u2]; isold = u[g] < 100000; top = np.clip(t.c[:, 2]/4.5, 0, 1); a, b = s.wave; w = a + (b-a)*(.55*np.clip(t.c[:, 2]/6.5, 0, 1) + .45*((np.arctan2(t.c[:, 1], t.c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi)); c = t.c; r = np.maximum(np.hypot(c[:, 0], c[:, 1]), .3); k3 = s.k3; E = np.stack([.6-c[:, 0], 1-c[:, 1], .9-c[:, 2]], 1) if k3 == "fe" else np.tile([0, 0, 1.7], (len(c), 1)) if k3 == "ru" else np.stack([c[:, 0]/r*1.3, c[:, 1]/r*1.3, 0*r], 1) if k3 == "ag" else np.tile([0, 0, -.5], (len(c), 1)); t.put(slice(None), t1=np.where(isold, w + .003, .002 + .022*(1-top) + .018*np.random.default_rng(2).random(len(g))), d1=np.where(isold, .0008, .018), kind=3, E=E); s.tab.t1[s.tab.kind == 1] = -1.
        s.late = dict(T=T, N=N[m], U=st.U[m], P=inv2 + n0, ao=ao[m][..., 3], so=so[m][..., 3]); s.pieces += pcs; s.tab.join(t); s.index(); s.stones = np.concatenate([s.stones, np.zeros(len(pcs), bool)]); pad = lambda x: x if x is None or np.isscalar(x) else np.concatenate([x, np.zeros(len(pcs), x.dtype)]); s.shine = pad(s.shine); s.delay = pad(s.delay); s.old_glow = (n0, len(s.pieces)); return s
    # ── dust ──
    def cloud(s, p, V, r, a, n, up=.5, out=1.0):
        R = s.R
        for _ in range(n): v = R.uniform(.25, .9)*out; g = R.uniform(0, 6.283); s.dust.append((p[0] + R.gauss(0, r*.3), p[1] + R.gauss(0, r*.3), max(.15, p[2] + R.gauss(0, r*.2)), v*math.cos(g), v*math.sin(g), R.uniform(.1, .6)*up*2, r*.5, r*R.uniform(1.5, 2.3), V, R.uniform(.9, 1.8), a*R.uniform(.7, 1), R.randrange(16), R.uniform(0, 6.283), R.choice((-1, 1))))
    def landing(s, ix, n, r, a):
        """Small puffs where heavy pieces are set down."""
        for i in s.R.sample(list(ix), min(n, len(ix))): s.cloud(s.c[i], float(s.tab.t0[i] + s.tab.d[i]), r*s.R.uniform(.7, 1.3), a, 2, .3)
    def puffs_at(s, P, V, n, r, a, up=.5):
        for p in P: s.cloud(p, V, r, a, n, up)
    def puffs_wave(s, wave, n):
        c = s.c[np.where(np.array([g.startswith("Old stones: tow") or g.startswith("Old stones: wal") for g in s.gp]))[0]]
        for i in s.R.sample(range(len(c)), min(n, len(c))): o = c[i, :2]/max(np.linalg.norm(c[i, :2]), .3); s.cloud((c[i, 0] + o[0]*.7, c[i, 1] + o[1]*.7, c[i, 2]), float(wave(c[i:i+1])[0]), .85, .62, 2, .3)
    def clouds(s, V, t):
        import fall6
        k = s.T_; return fall6.dust_at([(*d[:8], 0, *d[9:]) for d in ()], 0, 1) + [e for d in s.dust if 0 < (V-d[8])*k + max(0, t-V*k) < d[9] for e in fall6.dust_at([(*d[:8], 0., *d[9:])], (V-d[8])*k + max(0, t-V*k), fall6.SHADE[s.k3])]
    def strike(s, ix, n):
        """A spray of sparks where iron or timber is driven home."""
        for i in s.R.sample(list(ix), min(n, len(ix))): s.sparks.append((*(float(x) for x in s.c[i] + np.array([0, 0, .1])), float(s.tab.t0[i] + s.tab.d[i]), s.R.uniform(.35, .75), s.R.randrange(16), s.R.choice((-1, 1))))
    # ── light ──
    def glow(s, V, after):
        if s.shine is None: return None
        return np.where(s.shine, .05 + .95*np.clip((after - s.delay)/.35, 0, 1)*(1 + .5*np.exp(-np.clip(after - s.delay, 0, 9)*3)), 1.)
    def lamps(s, V, after):
        o = []
        for x, y, z, k, w in s.meta["lamps"]: e = float(es(.2, 1.2, after - .10*math.hypot(x, y-.45))); e > .02 and o.append([x, y, z, k, w*e])
        for p, k, w, a, b in s.work_light: e = float(es(a, a+.03, V))*(1 - float(es(b-.03, b, V))); e > .03 and o.append([*p, k, w*e])
        for w in s.work_fire: k = w["size"](V); k > .05 and o.append([*w["xy"], w["z"](V) + .9, "fire", w["W"]*k])
        return sorted(o, key=lambda x: -x[4])[:24]
    def flames(s, V, t, after):
        e = float(es(0, .9, after)); o = [dict(q, w=q["w"]*e, h=q["h"]*e) for q in s.meta["fx"]] if e > .03 else []
        for w in s.work_fire:
            k = w["size"](V)
            if k > .05: o += [dict(p=[w["xy"][0] + dx*k, w["xy"][1] + dy*k, w["z"](V)], w=a*k, h=b*k, f=j*5, m=(-1)**j, g=1.6) for j, (dx, dy, a, b) in enumerate(((0, 0, 1.0, 1.5), (.42, .1, .7, .95), (-.38, .2, .72, 1.0), (.05, -.42, .66, .9), (-.1, .45, .6, .85)))]
        for x, y, z, b, z_, fr, mi in s.sparks:
            a = (V-b)*s.T_ + max(0, t - V*s.T_)
            if 0 <= a < .20: q = z_*(.6 + 2.2*a); o.append(dict(p=[x, y, z-.1], w=q*1.5, h=q*.8*(1 - a/.24), f=fr, m=mi, g=2.4))
        return o
