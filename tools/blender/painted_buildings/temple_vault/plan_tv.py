"""How Alanthor's Temple and Vault go up. The old stones are raised first. The red columns push up out of the ground as they do at the Fortress, walls and roofs follow course by course. What magic does is saved for the end, and it does the heavy lifting:
the Temple's crystal climbs out of the altar on its own light, the rings close round it, the chains run up and catch it, and the lintel floats to its place. The Vault's lid is set down shut; on the higher levels it is then driven up, and what lay under it rises with it."""
from env9 import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
import cfg_tv as M
TEMPLE = {"Old stones: great stone": (.01, .08), "Old stones: circle": (.03, .20), "Ring stone": (.05, .13), "Altar": (.11, .18), "Path": (.12, .18), "Spring": (.14, .18), "Court": (.14, .27), "Hall": (.18, .46), "Columns": (.20, .42), "Hall ends": (.32, .52), "Lower roof": (.45, .56), "Gallery": (.50, .60), "Upper roof": (.57, .68),
    "Stone caps": (.26, .38), "Altar light": (.36, .44), "Hall lamps": (.46, .52), "Stone yoke": (.52, .62), "Sun wheel": (.62, .67), "Mast": (.66, .71), "Sun crystal": (.68, .80), "Collar": (.79, .83), "Sun inner ring": (.80, .87), "Sun outer ring": (.82, .90), "Ring pinion": (.89, .92), "Chains": (.84, .93), "Floating lintel": (.86, .95), "Great mark": (.93, .96), "Banners": (.93, .97), "Hall banners": (.92, .97)}
VAULT = {"Old stones: chamber": (.01, .18), "Old stones: portal": (.05, .19), "Old stones: roof": (.18, .26), "Vault door": (.25, .33), "Court": (.18, .26), "Stone cramps": (.24, .30), "Columns": (.18, .40), "Upper walls": (.27, .43), "Main roof": (.42, .53), "Coffers": (.30, .52), "Portico": (.50, .64), "Aether mains": (.66, .73), "Horns": (.72, .78), "Lock dial": (.65, .69), "Strongroom": (.50, .61), "Drive shafts": (.58, .66), "Door works": (.33, .38),
    "L2 Pistons": (.62, .68), "L2 Well": (.62, .66), "Lid": (.68, .78), "Mast": (.68, .78), "Lid wheel 1": (.77, .81), "Lid wheel 2": (.78, .82), "Banners": (.93, .97)}
LIFT = (0, 1.76, 4.26); ZD = 7.62; UP = (.835, .945)               # how far, from where and when the lid is driven up (b_vaultal.py)
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; L = int(f[-1]); T = TEMPLE if M.TEMPLE else VAULT; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); m0 = np.array([0, .10 if M.TEMPLE else 1.10]); a01 = ((np.arctan2(c[:, 1]-m0[1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; T0 = np.full(n, .5); nm, mt, gp = s.nm, s.mt, s.gp; isn = lambda *k: np.isin(nm, k); G = lambda *g: np.isin(gp, g)
    for g, (a, b) in T.items():
        m = gp == g
        if not m.any(): continue
        z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.018)*np.clip(.80*z + .20*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    left = [g for g in dict.fromkeys(gp) if g not in T and g != "Underground base" and not g.startswith("L")]
    if left: print("groups without a time:", left)
    s.lay(np.ones(n, bool), T0 + .004*rnd, .018, up=.42, side=.10)
    # ── the old stones, as people raise them ──
    old = np.char.startswith(gp, "Old stones") | G("Altar", "Path", "Ring stone", "Spring") ; stone = old & np.isin(mt, ("mega", "megadark", "crack")); up_ = d3[:, 2] > .62*d3.max(1); big = stone & (d3.min(1) > .25) & up_ & (d3.max(1) > 1.3)
    for i in np.where(big)[0]: v = s.T[s.P == i].reshape(-1, 3); a = v[v[:, 2] < v[:, 2].min() + .12*max(float(np.ptp(v[:, 2])), .2)].mean(0); q = a[:2]-m0; r = np.hypot(*q); o = np.array([*(q/r if r > .25 else (1., 0.)), 0.]); t.put([i], t0=T0[i], d=.055, c=a, D=0, W=np.cross([0, 0, 1], o)*1.45, ease=SLAM, fade=.22, arc=0)
    m = stone & isn("portal lintel", "lintel stone", "roof slab"); q = c[m]; m.any() and t.put(m, t0=T0[m], d=.050, D=np.concatenate([0*q[:, :2] + np.array([0., -.7]), -.55*q[:, 2:]], 1), W=np.array([.35, 0, 0]), ease=GLIDE, fade=.12, arc=.30); m = stone & isn("wall stone", "corner stone"); s.press(m, T0[m], .024, .50); m = isn("carved ring", "carved cup", "lit ring", "lit cup", "lit groove", "groove stone", "dark passage"); t.put(m, d=.012, D=0, W=0, fade=.9, ease=EVEN)
    for g in ("Old stones: portal",):
        for i in np.where((gp == g) & isn("carved ring", "carved cup"))[0]: q = np.where((gp == g) & isn("portal lintel"))[0]; len(q) and t.t0.__setitem__(i, t.t0[q[0]] + t.d[q[0]] + .002)
    for i in np.where(isn("chamber heart"))[0]: s.grow([i], .17, .03, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .02))
    m = gp == "Vault door"; m.any() and s.unit(m, T["Vault door"][0], .075, D=(-3.0, -.1, 0), W=(0, -2.3, 0), ease=GLIDE, fade=.05)                                               # rolled into its groove
    # ── red columns push up, their rings ride past ──
    shaft = np.where(isn("lacquer post", "drive shaft"))[0]; rings = isn("post ring", "post band", "post cap", "post foot", "shaft ring", "shaft foot")
    for i in shaft:
        if gp[i] in ("L2 Pistons", "Drive shafts") and L > 1: continue
        a, b = T.get(gp[i], (.5, .6)); a += .35*(b-a)*float(a01[i]); d = (b-a)*.80; z0, z1 = lo[i, 2], hi[i, 2]; s.grow([i], a, d, (c[i, 0], c[i, 1], z0), EVEN); m = (gp == gp[i]) & rings & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .12); t.put(m, t0=a + d*np.clip((c[m, 2]-z0)/(z1-z0), 0, 1))
    # ── roofs from the eave up, ribs and gold after the tiles ──
    for g in ("Lower roof", "Upper roof", "Main roof"):
        m = gp == g
        if not m.any(): continue
        a, b = T[g]; z0, z1 = lo[m, 2].min(), hi[m, 2].max(); f_ = lambda x: a + (b-a-.030)*np.clip((c[x, 2]-z0)/(z1-z0), 0, 1); tl = m & (mt == "tile"); rb = m & ~(mt == "tile"); s.lay(tl, f_(tl) + .004*rnd[tl], .014, up=.40); s.lay(rb, f_(rb) + .018 + .004*rnd[rb], .012, up=.35)
    for g in ("Portico",):
        m = (gp == g) & (isn("portico roof", "tile rib", "toothed eave", "gable edge", "roof rim", "verge", "roof ridge", "gable shoe"))
        if m.any(): a, b = .575, .655; f_ = a + (b-a-.030)*np.clip((c[m, 2]-5.9)/1.8, 0, 1) + np.where(mt[m] == "tile", 0, .016); s.lay(m, f_ + .004*rnd[m], .014, up=.40)
    # ── things that arrive whole ──
    def unit(m, a, d, D, W=(0, 0, 0), **k): np.any(m) and s.unit(m, a, d, D, W, **{**dict(ease=GLIDE, fade=.25, arc=0, glow=0), **k})
    if M.TEMPLE:
        unit(G("Sun wheel"), .62, .030, (0, -.5, 1.3), (0, 0, .5), ease=FALL); unit(G("Mast"), .67, .025, (0, 0, .8), ease=FALL); unit(G("Ring pinion"), .895, .020, (0, -.3, .9), ease=FALL)
        unit(G("Sun crystal"), .68, .130, (0, 0, -2.75), (0, 0, 2.6), fade=.75, glow=1.); unit(G("Collar"), .790, .030, (0, 0, -1.7), (0, 0, 1.2), fade=.30)
        unit(G("Sun inner ring"), .805, .070, (0, 0, -4.6), (1.4, .5, 1.5), fade=.35, glow=1.); unit(G("Sun outer ring"), .825, .080, (0, 0, -5.2), (-1.1, .8, -1.8), fade=.35, glow=1.); unit(G("Floating lintel"), .860, .090, (0, -.35, -3.55), (.10, 0, .22), fade=.12, glow=1.)
        for i in np.where(isn("altar light", "beam of light"))[0]: s.grow([i], .675, .020 if nm[i] == "altar light" else .110, (c[i, 0], c[i, 1], lo[i, 2]), GLIDE, (.4, .4, .02))
        # link after link runs up from the stones and closes on the collar
        k = G("Chains"); an = np.array([M._free(type("P", (), dict(x=x, y=y))) if y < 1 else 90 for x, y, _ in c]); r = np.hypot(c[:, 0], c[:, 1]-.10)
        for j, a in enumerate((178, 249, 291, 2, 90)): m = k & (an == a); m.any() and s.lay(m, .845 + .012*j + .030*np.clip((r[m].max()-r[m])/max(float(np.ptp(r[m])), .1), 0, 1), .010, up=.16, side=.05)
    else:
        for i, x in enumerate(("l", "m", "r")): m = G("Horns") & np.array([M.whole("Horns", "", type("P", (), dict(x=v[0], y=v[1], z=v[2]))) == "horn " + x for v in c]); unit(m, T["Horns"][0] + .018*i, .026, (0, 0, .9), (0, 0, 1.), ease=FALL)
        s.lay(isn("drum rim"), .588, .014, up=.30); s.lay(isn("drum line"), .604, .010, up=0)          # the gold line sits under the rim and is closed on top: it comes after the rim and does not drop in, or the drum shows a gold plate
        unit(G("Lock dial"), .665, .022, (0, -.8, 0)); unit(G("Door works"), .335, .030, (0, -1.0, 0), (0, 1.2, 0)); up = LIFT[L-1]; one = np.array([1., 0, 0, 0]); e = lambda V: float(es(*UP, V))
        ride = s.bone("lid", lambda V: (one, np.array([0, 0, -up*(1 - e(V))]), 1.)) if up else 0; m = G("Lid", "Mast"); unit(m, .685, .085, (0, 0, 3.0), (0, 0, 1.6), fade=.22, glow=1., bone=ride)
        for k in (1, 2): unit(G(f"Lid wheel {k}"), .768 + .012*k, .022, (0, 0, .8), ease=FALL, bone=ride)
        a, d = UP[0], UP[1]-UP[0]
        if L > 1:
            p = G("L2 Pistons"); ang = np.round(((np.degrees(np.arctan2(c[:, 1]-m0[1], c[:, 0])) - 15) % 360)/60) % 6
            for k in range(6): m = p & (ang == k); q = (lo[m].min(0) + hi[m].max(0))/2; s.grow(m, a, d, (q[0], q[1], ZD), GLIDE, (1, 1, .012))
            z = G("Drive shafts") & (lo[:, 2] > 6.55); base_ = 6.62
            for g_ in (-1, 1): m = z & (np.sign(c[:, 0]) == g_); h = hi[m, 2].max()-base_; s.grow(m, .60, .02, (c[m, 0].mean(), c[m, 1].mean(), base_), GLIDE, (1, 1, 1)); h0 = (h-up)/h; b_ = s.bone(f"shaft {g_}", lambda V, h=h, h0=h0: (one, np.array([0, 0, base_*(1 - (h0 + (1-h0)*e(V)))]), h0 + (1-h0)*e(V))); t.put(m, t0=.60, d=.02, D=0, W=0, fade=.9, bone=b_)
            m = G("L2 Well"); s.lay(m, .60 + .01*rnd[m], .012, up=.2); m = G("L2 Veilstones"); s.grow(m, a+.004, d, (*m0, ZD-.10), GLIDE, (.75, .75, .02)); m.any() and t.put(m, glow=1.)
            unit(G("L3 Great veilstone"), a, d, (0, 0, -4.25), (0, 0, 1.8), fade=0, glow=1.); [unit(G(f"L3 Lock {k}"), a, d, (0, 0, -(z_+.35)), (0, 0, w), fade=0) for k, z_, w in ((1, 1.02, 1.2), (2, 2.72, -1.6))]
    # ── cloth last ──
    m = (mt == "pcloth"); s.unroll(m, .930 + .03*rnd[m], .030); m = G("Great mark"); t.put(m, t0=.935, d=.02, D=0, W=0, fade=.9, ease=EVEN)
    bars = isn("banner bar", "bar knob") & G("Banners", "Hall banners"); s.lay(bars, .918 + .01*rnd[bars], .010, up=.2)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .978-t.d))
    # ── light: dark while they build; then it runs outwards from the middle ──
    s.magic = (.46, .27, .07) if M.TEMPLE else (.05, .26, .46); s.shine = np.isin(mt, ("aether", "warm", "lens", "sunray")) & ~isn("beam of light", "altar light"); s.delay = .11*np.hypot(c[:, 0], c[:, 1]-m0[1]) + .12*(c[:, 2] < 5)
    heavy = np.where((big | isn("wall stone", "roof slab", "portal lintel", "lintel stone", "hall wall", "hall floor", "paving", "upper wall", "pediment", "portico frieze", "drum foot", "coffer plinth")) & (t.t0 > .01))[0]; len(heavy) and s.landing(heavy, 64, .34, .45); s.puffs_at([(*m0, 1.2)] if M.TEMPLE else [(*m0, ZD)], T["Lid"][1] if not M.TEMPLE else .68, 10, 1.5, .55, up=1.0); return s
