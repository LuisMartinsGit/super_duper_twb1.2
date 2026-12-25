"""Feraldis hammers its fortress together. The vat comes first: it hangs on three chains between three black trunks, over the fire in the middle, and is hauled higher as the keep is slammed up under it, until it sits on top. Walls grow bay by bay with a ragged edge, stakes are rammed in one after another, wheels are put together round their hubs. Then the blood runs."""
from site8 import *
CORN = ((-1, -1), (1, -1), (1, 1), (-1, 1))
def plan(f):
    s = Site(f); t, lo, hi, c = s.tab, s.lo, s.hi, s.c; L = int(f[-1]); n = len(c); rnd = np.random.default_rng(11).random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); h2 = lambda a, b: (np.sin(np.round(a/.9)*127.1 + np.round(b/.9)*311.7)*43758.5453) % 1; rag = h2(c[:, 0], c[:, 1]); mid = np.array([.55, .95]); s.sparks = []
    Kt = {1: .53, 2: .45, 3: .42}[L]; U0, U1 = {1: (.0, .0), 2: (.47, .64), 3: (.44, .62)}[L]; wall = lambda z: .10 + .27*np.clip((np.asarray(z, float)-.3)/4.6, 0, 2); keep = lambda z: .10 + (Kt-.10)*np.clip((np.asarray(z, float)-.4)/7.5, 0, 1)
    def slam(m, t0, d=.013, up=1.25, side=.10, **k): q = c[m]; r = np.maximum(np.linalg.norm(q[:, :2], axis=1, keepdims=True), .3); t.put(m, t0=t0, d=d, D=np.concatenate([q[:, :2]/r*side, np.full((len(q), 1), up)], 1), W=0, ease=SLAM, fade=.30, **k)
    slam(np.ones(n, bool), wall(lo[:, 2]) + .045*rag + .008*rnd)
    def swing(m, t0, d=.018, turn=1.15):
        """Long timbers come up from the foot of the wall and swing into place."""
        q = c[m]; r = np.maximum(np.linalg.norm(q[:, :2], axis=1, keepdims=True), .3); o = q[:, :2]/r; t.put(m, t0=t0, d=d, D=np.concatenate([o*.55, np.full((len(q), 1), -1.1)], 1), W=np.concatenate([np.stack([-o[:, 1], o[:, 0]], 1)*turn, np.zeros((len(q), 1))], 1), ease=SLAM, fade=.25)
    g = s.group("Old stones bound"); s.press(g, .045 + .06*a01[g] + .006*rnd[g], .010, .7)
    K = s.group("Keep"); slam(K, keep(lo[K, 2]) + .035*rag[K] + .006*rnd[K]); q = K & np.isin(s.nm, ("quoin",)); slam(q, np.maximum(.09, keep(lo[q, 2]) - .012) + .006*rnd[q]); q = K & np.isin(s.nm, ("keep deck", "bolt", "slit frame", "lit slit", "keep band")); slam(q, keep(lo[q, 2]) + .038 + .006*rnd[q], up=.7); k0 = K & np.isin(s.nm, ("keep deck",)); slam(k0, Kt + .010 + .012*rnd[k0], up=.8)
    T = s.group("Towers"); slam(T, .11 + .115*np.clip((lo[T, 2]-2.2)/2.4, 0, 1) + .03*a01[T] + .010*rnd[T]); long = T & np.isin(s.nm, ("floor beam", "rail", "crown rail", "corner post")); swing(long, .235 + .10*np.clip((lo[long, 2]-4.3)/1.6, 0, 1) + .03*a01[long]); q = T & np.isin(s.nm, ("hoarding", "tower deck")); slam(q, .27 + .07*np.clip((lo[q, 2]-4.4)/1.5, 0, 1) + .03*a01[q] + .012*rnd[q], up=.8); q = T & np.isin(s.nm, ("slit frame", "lit slit", "corner iron", "bolt")); s.press(q, .345 + .03*a01[q], .009, .5)
    def ram(m, a, b):
        """Stakes are driven in one after the other, round the wall."""
        t.put(m, t0=a + (b-a)*a01[m], d=.012, D=np.array([0, 0, 1.5]), W=0, ease=SLAM, fade=.25)
    ram(T & np.isin(s.nm, ("stake", "stake point")), .38, .50); B = s.group("Battlements"); swing(B, .33 + .05*a01[B]); ram(B & np.isin(s.nm, ("stake", "stake point")), .40, .55)
    C = s.group("Curtain walls"); q = C & np.isin(s.nm, ("beam end", "wall walk", "wall head")); slam(q, .335 + .03*np.clip((lo[q, 2]-4.2)/.7, 0, 1) + .03*a01[q] + .010*rnd[q], up=.8)
    G = s.group("Gate"); slam(G, .12 + .22*np.clip((lo[G, 2]-.4)/5.6, 0, 1) + .03*rag[G]); q = G & np.isin(s.nm, ("portcullis", "portcullis bar", "iron spike")); s.unit(q, .47, .022, D=(0, 0, 2.6), ease=SLAM, fade=.3); q = G & np.isin(s.nm, ("chain link",)); s.lay(q, .50 + .02*rnd[q], .010)
    q = s.group("Gatehouse"); slam(q, .36 + .08*np.clip((lo[q, 2]-5.9)/1.3, 0, 1) + .02*rag[q]); q &= np.isin(s.nm, ("stake", "stake point")); t.put(q, t0=.49 + .04*np.clip((c[q, 0]+2.4)/4.8, 0, 1), d=.012, D=np.array([0, 0, 1.5]), ease=SLAM, fade=.25)
    q = s.group("Keep galleries"); swing(q, Kt - .035 + .05*np.clip((lo[q, 2]-6)/1.8, 0, 1) + .01*rnd[q]); q &= np.isin(s.nm, ("slit frame", "lit slit", "bolt")); s.press(q, Kt + .03 + .01*rnd[q], .009, .5)
    q = s.group("Keep roofs"); slam(q, Kt + .015 + .06*np.clip((lo[q, 2]-7.5)/1.4, 0, 1) + .008*rnd[q], up=.8); q = s.group("Keep crown"); slam(q, Kt + .03 + .03*rnd[q])
    def wheel(g, a, R, side=1.0):
        """Put together round its hub: hub, drum, spokes, the two rims from the sides, then plates and boards round and round."""
        m = s.group(g); x0 = (lo[m, 0].min() + hi[m, 0].max())/2; hub = m & np.isin(s.nm, ("wheel hub", "axle")); p = c[hub].mean(0); ang = ((np.arctan2(c[:, 2]-p[2], c[:, 1]-p[1]) + math.pi/2) % (2*math.pi))/(2*math.pi); rad = np.stack([np.zeros(n), c[:, 1]-p[1], c[:, 2]-p[2]], 1); rad /= np.maximum(np.linalg.norm(rad, axis=1, keepdims=True), .05)
        for names, a0, sp, how in ((("axle", "wheel hub", "hub band"), 0, .004, "x"), (("wheel drum",), .012, 0, "x"), (("wheel spoke",), .016, .022, "r"), (("inner hoop", "wheel rim"), .040, .006, "x"), (("rim plate", "bucket board"), .050, .030, "r"), (("bolt",), .058, .030, "r"), (("wheel tyre",), .088, .003, "x"), (("great pulley", "pulley flange", "pulley spoke", "pulley hub"), .070, .008, "x")):
            q = m & np.isin(s.nm, names)
            if not q.any(): continue
            D = rad[q]*.75 if how == "r" else np.stack([np.where(c[q, 0] >= x0, 1, -1)*side*.9, np.zeros(q.sum()), np.zeros(q.sum())], 1); t.put(q, t0=a + a0 + sp*ang[q], d=.012, D=D, W=0, ease=SLAM, fade=.30)
        return p
    w0 = {1: .56, 2: .53, 3: .50}[L]; slam(s.group("Wheel frame"), w0-.02 + .01*rnd[s.group("Wheel frame")]); wheel("Blood wheel", w0, 2.18); s.unit(s.group("Belt"), w0 + .125, .014, D=(0, 0, .5), ease=FALL, fade=.3)
    q = s.group("Bellows bed", "Furnace", "Shaft trestles"); slam(q, w0 + .02 + .045*rnd[q], up=.9); s.unit(s.group("Camshaft"), w0 + .085, .018, D=(0, 0, 1.7), ease=SLAM, fade=.25)
    for i, b in enumerate("AB"):
        for j in range(4): s.unit(s.group(f"Bellows {b} fold {j+1}"), w0 + .070 + .012*i + .003*j, .012, D=(0, 0, .8), ease=SLAM, fade=.3)
        s.unit(s.group(f"Bellows {b}"), w0 + .090 + .012*i, .014, D=(0, 0, 1.0), ease=SLAM, fade=.3)
    if L >= 2:
        up = lambda z: U0 + (U1-U0)*np.clip((np.asarray(z, float)-7.9)/3.6, 0, 1); q = s.group("L2 Upper keep"); slam(q, up(lo[q, 2]) + .015*rag[q] + .006*rnd[q]); q2 = q & np.isin(s.nm, ("floor beam", "gallery strut", "gallery post")); swing(q2, up(lo[q2, 2]) + .01); q = s.group("L2 Upper roof"); slam(q, U1 - .02 + .05*np.clip((lo[q, 2]-lo[q, 2].min())/.8, 0, 1) + .008*rnd[q], up=.8)
        for b in "BD": s.unit(s.group(f"L2 Treadwheel {b}"), .575 + (.015 if b == "D" else 0), .018, D=(0, 0, 2.0), ease=SLAM, fade=.25)
        q = s.group("L2 Treadwheel frames"); slam(q, .55 + .02*rnd[q])
        q = s.group("L2 Screw frame"); slam(q, .60 + .09*np.clip(lo[q, 2]/10.5, 0, 1)); m = s.group("L2 Screw trough", "L2 Blood screw"); sh = s.nm == "screw shaft"; ax = np.array([hi[sh, 0].max()-lo[sh, 0].min(), 0, 0]); b0 = s.T[np.isin(s.P, np.where(sh)[0])].reshape(-1, 3); ev = np.linalg.eigh(np.cov((b0-b0.mean(0)).T))[1][:, 2]; ev = ev*np.sign(ev[2]); q = m & (s.nm == "screw trough"); s.unit(q, .705, .030, D=tuple(ev*4.5), ease=GLIDE, fade=.3); q = m & np.isin(s.nm, ("trough hoop",)); s.lay(q, .735 + .03*np.clip((c[q, 2]-5)/8, 0, 1), .010); q = s.group("L2 Blood screw"); s.unit(q, .760, .034, D=tuple(ev*5.0), ease=GLIDE, fade=.3)
        q = s.group("L2 Gibbets"); slam(q, .70 + .03*rnd[q], up=.8)
    if L == 3:
        slam(s.group("L3 Wheel frame"), .655); wheel("L3 Upper wheel", .665, .9)
        H = s.group("L3 Horns"); horn = H & np.isin(s.nm, ("great horn", "great horn tip", "horn band", "horn socket", "bolt"))
        for g in (-1, 1): m = horn & (np.sign(c[:, 0]-.64) == g); foot = np.array([.64 + g*1.15, 1.1 + g*1.15, 10.7]); o = np.array([g, g, 0])/2**.5; ax = np.cross([0, 0, 1], o); s.unit(m, .700 + (.018 if g > 0 else 0), .034, D=(0, 0, .2), W=tuple(ax*1.45), pivot=foot, ease=SLAM, fade=.18)
        q = H & ~horn; s.lay(q, .912 + .02*np.abs(c[q, 0]-.64)/2.2, .012)
    # what makes the place Feraldis: hung up last
    for g, a, w in (("Watch fires", .60, .06), ("Trophies", .66, .04), ("Gibbets", .68, .05), ("Torture yard", .70, .07), ("Cells", .30, .05), ("Blood drain", .16, .05), ("War shields", .84, .06)):
        q = s.group(g); (s.press(q, a + w*a01[q], .010, .6) if g in ("War shields", "Cells") else slam(q, a + w*np.clip(a01[q]*.8 + .2*(lo[q, 2]-lo[q, 2].min())/max(hi[q, 2].max()-lo[q, 2].min(), .1), 0, 1), up=.8))
    q = s.group("War standards"); swing(q, .86 + .02*a01[q]); q &= s.mt == "pwar"; s.unroll(q, .925 + .02*a01[q], .022)
    q = np.isin(s.mt, ("pwar",)) & ~s.group("War standards"); s.unroll(q, .93 + .03*a01[q], .022); q = s.group("Blood marks", "L2 Blood marks"); t.put(q, t0=.80 + .08*a01[q], d=.012, D=0, W=0, fade=.9, ease=EVEN)
    q = s.group("Vat hoist"); slam(q, .905 + .02*np.clip((lo[q, 2]-7.9)/2.6, 0, 1)); q = s.group("Blood chutes"); slam(q, .900 + .03*np.clip((13.1-hi[q, 2])/5.4, 0, 1), up=.7); q = s.group("Fire bed"); fb = {1: Kt + .035, 2: U1 + .025, 3: U1 + .025}[L]; slam(q, fb + .012*rnd[q], up=.7)
    # the vat and its three chains
    V_ = s.group("Vat"); vb, vt = lo[V_, 2].min(), hi[V_, 2].max(); mid2 = np.array([(lo[V_, 0].min()+hi[V_, 0].max())/2, (lo[V_, 1].min()+hi[V_, 1].max())/2]); zk = lambda V: float(np.interp(V, [.10, Kt] + ([U0+.005, U1] if L > 1 else []) + [fb, 1], [.4, 7.9] + ([8.0, 11.4] if L > 1 else []) + [vb+.24, vb+.24])); sm = lambda V: float(np.mean([zk(V + d) for d in np.linspace(-.02, .04, 9)]))
    def vz(V):
        """How far the vat still has to go up."""
        z = max(3.3, sm(V) + 1.25); hang = min(z, vb + .75); e = float(ease(np.array([SLAM]), np.array([np.clip((V-.868)/.022, 0, 1)]))[0]); return hang*(1-e) + vb*e - vb
    one = np.array([1., 0, 0, 0]); sway = lambda V: np.array([.05*math.sin(V*90), .05*math.cos(V*70), 0])*(1 - float(es(.80, .86, V))); s.bone("vat", lambda V: (one, np.array([0, 0, vz(V)]) + sway(V), 1.)); t.put(V_, t0=.062, d=.012, D=np.array([0, 0, 1.4]), W=0, ease=FALL, fade=.3, bone=1); t.put(V_ & (s.nm == "blood pool"), t0=1.004, d=.02, D=np.array([0, 0, -.35]), ease=GROW, bone=0)
    zt = vt + 1.45; TRI = ((1, -1), (1, 1), (-1, 1)); tops = [(sx*3.62, sy*3.62, zt) for sx, sy in TRI]; b = {"vat": 1}; A = [np.array([mid2[0] + 1.12*math.cos(q), mid2[1] + 1.12*math.sin(q), vt-.12]) for q in (math.atan2(y-mid2[1], x-mid2[0]) for x, y, _ in tops)]; P_ = [np.array([x*.945, y*.945, z-.02]) for x, y, z in tops]; span = lambda k, V: P_[k] - (A[k] + np.array([0, 0, vz(V)]) + sway(V))
    def link_q(d): d = d/np.linalg.norm(d); w = np.array([1 + d[2], -d[1], d[0], 0.]); return w/np.linalg.norm(w)
    for k in range(3): b[f"chain{k}"] = s.bone(f"chain{k}", lambda V, k=k: (link_q(span(k, V)), A[k] + np.array([0, 0, vz(V)]) + sway(V), 1.))
    import props8 as PR
    grid = np.linspace(.06, .90, 421); LEN = [np.array([np.linalg.norm(span(k, v)) for v in grid]) for k in range(3)]
    def build():
        PR.fe_posts(tops, lambda i, k: .030 + .012*i + .004*k, .895, L)
        for k in range(3): zs = np.arange(.16, LEN[k].max() + .2, .345); gone = [grid[min(len(grid)-1, int(np.where(LEN[k] >= z)[0].max()) + 1)] if (LEN[k] >= z).any() else .05 for z in zs]; PR.fe_chain(k, zs, gone, .060, .894)
    s.props(PR.props(build), b)
    # blood and fire after the last blow
    q = s.group("Blood falls", "Wheel blood", "L3 Wheel blood") | np.isin(s.nm, ("chute blood", "screw blood", "basin blood", "falling blood", "blood run")); ix = np.where(q)[0]; ix = ix[ix < n]; ztop = vt; t.put(ix, t0=1.012 + .055*np.clip((ztop-hi[ix, 2])/max(ztop, 1), 0, 1), d=.022, c=np.stack([c[ix, 0], c[ix, 1], hi[ix, 2]], 1), D=0, W=0, g=np.array([1, 1, .02]), ease=GROW, fade=0)
    s.ruin(.005, .045); s.covered(); s.shine = np.isin(s.mt, ("rune", "slit", "hotiron", "bloodm", "coalm", "emberm")); s.delay = .15 + .09*np.clip(vt - s.c[:, 2], 0, 14)
    top_fire = lambda V: max(.45, min(zk(V) - 1.5, vb-.1)); s.work_fire = [dict(xy=(mid2[0], mid2[1]), z=top_fire, size=lambda V: 1.5*float(es(.045, .07, V))*(1 - .35*float(es(.40, .50, V)))*(1 - float(es(.90, .94, V))), W=150)]
    heavy = np.where(np.isin(s.mt, ("dstone", "dbrick", "dtrim", "dquoin")) & (s.tab.t0 > .08) & (s.tab.t0 < .8))[0]; s.landing(heavy, 130, .46, .62); s.strike(np.where(np.isin(s.mt, ("firon", "fsteel", "dquoin", "ftimber")) & (s.tab.t0 > .08) & (s.tab.t0 < .93) & (s.tab.t1 > 5))[0], 120); s.puffs_at([(mid2[0], mid2[1], vb+.3)], .888, 18, 1.6, .8, up=.4); s.puffs_at([(x, y, 3.6) for x, y, _ in tops], .046, 5, .8, .7); return s
