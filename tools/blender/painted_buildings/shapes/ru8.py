"""Runai needs no scaffold: desert magic does the lifting. Gold runs through the cracks of the old stones, blocks rise out of the sand and wheel round the site into their places. The upper house is put together low, on a ring of old stones; then the well wakes and carries it up, and the tent, the room and the minaret that float beside it follow, each in its own time. Awnings, drapes and palms come last, then the sun-well is lit."""
from site8 import *
def plan(f):
    s = Site(f); s.magic = (.17, .088, .018); t, lo, hi, c = s.tab, s.lo, s.hi, s.c; L = int(f[-1]); n = len(c); R = np.random.default_rng(23); rnd = R.random(n); ax = R.normal(size=(n, 3)); ax /= np.linalg.norm(ax, axis=1, keepdims=True); r = np.hypot(c[:, 0], c[:, 1]); a01 = ((np.arctan2(c[:, 1]-.45, c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi)
    def drift(m, t0, d=.075, far=None, turn=1.7, z0=.35, tumble=.9, low=0., bone=0):
        """Out of the sand, round the site in a widening climb, softly into place. low: how much lower the place is while the frame it hangs on is still down."""
        q = c[m]; o = q[:, :2]/np.maximum(r[m], .3)[:, None]; w = np.where(r[m] > 3, 1.5, .75) if far is None else np.full(len(q), far); t.put(m, t0=t0, d=d, D=np.concatenate([o*w[:, None], -(q[:, 2:]-z0) + low], 1), W=ax[m]*(tumble*(.5 + rnd[m]))[:, None], swirl=-turn*(.65 + .7*rnd[m]), ease=GLIDE, fade=.10, glow=1., bone=bone)
    wall = lambda z: .060 + .265*np.clip((np.asarray(z, float)-.3)/5.8, 0, 1.3); base = np.ones(n, bool); drift(base, wall(lo[:, 2]) + .030*rnd)
    K = s.group("Lower keep", "Sun well"); drift(K, .070 + .28*np.clip((lo[K, 2]-.3)/5., 0, 1) + .02*rnd[K]); g = s.group("Gate"); drift(g, .16 + .16*np.clip((lo[g, 2]-.3)/4.6, 0, 1) + .02*rnd[g], tumble=.4); g = s.group("Portal"); drift(g, .30 + .16*np.clip((lo[g, 2]-5.8)/4.2, 0, 1) + .02*rnd[g])
    # small inlays appear where they belong once the stone is there
    fit_ = np.isin(s.nm, ("lit slit", "loop frame", "hour line", "tile band", "well hoop", "lit screen", "balcony tile", "tower band", "coping", "hour ring", "tower deck", "drape tie", "tassel", "drape hem")) & np.isin(s.gp, ("Towers", "Curtain walls", "Battlements", "Portal", "Gate", "Sun well")); s.lay(fit_, t.t0[fit_] + .085, .014, up=.30, side=.05)
    # the light in the cracks of the old stones wakes up first, from the ground upwards
    g = s.group("Healed stones"); t.put(g, t0=.030 + .11*np.clip(c[g, 2]/5.8, 0, 1) + .012*rnd[g], d=.012, D=0, W=0, swirl=0, fade=.95, ease=EVEN, glow=2.2)
    # the upper house: first on its low stand, then lifted
    up = [g for g in dict.fromkeys(s.gp) if g in ("Upper house", "L2 Loggia", "L2 Upper house", "L3 Upper house", "Upper silk", "Upper garden", "L3 Sun-stone", "L3 Flying dome", "L2 Cargo deck", "L3 Pavilion")]; bm = s.group("Upper house"); H = float(lo[bm, 2].min()) - 5.75; st_ = s.group("Hanging stones") & (s.nm == "hanging stone"); Hs = float(lo[st_, 2].min()) - 5.00; one = np.array([1., 0, 0, 0]); ris = lambda V: float(es(.690, .825, V)); sway = lambda V: np.array([.05*math.sin(V*60), .05*math.cos(V*47), 0])*4*ris(V)*(1-ris(V)); B1 = s.bone("upper", lambda V: (one, np.array([0, 0, -H*(1-ris(V))]) + sway(V), 1.)); B2 = s.bone("stones", lambda V: (qz(.5*(1-float(es(.70, .86, V)))), np.array([0, 0, -Hs*(1-float(es(.705, .85, V)))]), 1.))
    drift(st_, .34 + .05*rnd[st_], .070, low=Hs, bone=B2); t.put(st_, glow=.6); z0 = lo[bm, 2].min(); ztop = 11.2 if L == 3 else hi[s.group("Upper house", "L2 Upper house", "L2 Loggia"), 2].max(); hs = lambda z: .40 + .185*np.clip((np.asarray(z, float)-z0)/(ztop-z0), 0, 1)
    for g in up:
        m = s.group(g)
        if g in ("Upper house", "L2 Loggia", "L2 Upper house", "L3 Upper house"): drift(m, hs(lo[m, 2]) + .018*rnd[m], .070, low=H, bone=B1); q = m & np.isin(s.nm, ("lit slit", "loop frame", "lit screen", "coping", "tile band", "dome rib", "dome ring", "house edge", "cord lashing", "beam shoe")); s.lay(q, t.t0[q] + .078, .014, up=.30, side=.05); t.put(q, bone=B1)
    if L == 3:
        d = s.group("L3 Flying dome"); low = 1.02; B3 = s.bone("dome", lambda V: (one, np.array([0, 0, -H*(1-ris(V)) - low*(1-float(es(.855, .935, V)))]) + sway(V), 1.)); s.unit(d, .565, .070, D=(0, 0, -(12.3-.35) + H + low), ease=GLIDE, fade=.10, swirl=-1.2); t.put(d, bone=B3, glow=.6, D=np.array([3.4, -3.4, -(12.3-.35) + H + low])); d = s.group("L3 Sun-stone"); s.unit(d, .545, .05, D=(0, 0, -.8), ease=GLIDE, fade=.4); t.put(d, bone=B1)
    # what floats beside the house: put together as low as the house, then each rises by itself
    pend = np.isin(s.nm, ("tent roof", "tent hem", "tent swag", "hanging drape", "hanging hem", "awning", "awning edge", "awning rail", "caravan banner", "banner bar"))
    for g, a, u0 in (("Isle A", .48, .715), ("Isle B", .47, .730), ("L2 Isle C", .50, .745)):
        m = s.group(g)
        if not m.any(): continue
        b_ = s.bone(g.lower(), lambda V, u0=u0: (one, np.array([0, 0, -H*(1-float(es(u0, u0+.115, V)))]), 1.)); z0 = lo[m, 2].min(); h_ = hi[m, 2].max()-z0; q = m & ~pend; drift(q, a + .11*np.clip((lo[q, 2]-z0)/h_, 0, 1) + .012*rnd[q], .065, low=H, bone=b_, turn=1.2, tumble=.5)
        q = m & np.isin(s.nm, ("lit slit", "loop frame", "lit screen", "coping", "tile band", "dome rib", "dome ring", "burning heart", "sun-stone")); s.lay(q, t.t0[q] + .072, .014, up=.30, side=.05); t.put(q, bone=b_, swirl=0, glow=0)
        q = m & np.isin(s.nm, ("tent roof", "tent hem", "tent swag")); s.unit(q, a + .165, .034, D=(0, 0, .5), ease=GLIDE, fade=.4) if q.any() else None; t.put(q, bone=b_, swirl=0, glow=0)
        q = m & pend & ~np.isin(s.nm, ("tent roof", "tent hem", "tent swag")); s.lay(q, .880 + .025*rnd[q], .012, up=.2, side=0); t.put(q, bone=b_, swirl=0, glow=0)
    m = s.group("Isle ropes"); s.lay(m, .862 + .012*rnd[m], .012, up=.1, side=0); t.put(m, swirl=0, glow=0)
    m = s.group("House drapes"); s.unroll(m, .885 + .035*a01[m], .024); t.put(m, swirl=0, glow=0)
    for i, g in enumerate(("Portal head L", "Portal head R")):
        m = s.group(g)
        if m.any(): b_ = s.bone(g.lower(), lambda V, i=i: (one, np.array([0, 0, -.45*(1-float(es(.76 + .015*i, .85 + .015*i, V)))]), 1.)); s.unit(m, .60 + .02*i, .060, D=(0, 0, -4.5), ease=GLIDE, fade=.12); t.put(m, bone=b_, swirl=-1.0, glow=.6)
    # after the lift: what hangs below the house, the ring of light, the sand
    for g, a in (("L2 Cargo deck", .845), ("L3 Pavilion", .855)): m = s.group(g); s.unit(m, a, .050, D=(0, 0, -(lo[m, 2].min() - .6) if m.any() else 0), ease=GLIDE, fade=.12); t.put(m, bone=B1, swirl=0, glow=.4)
    m = s.group("L2 Ring of light"); s.unit(m, .835, .045, D=(0, 0, -1.6), W=(0, 0, 2.2), ease=GLIDE, fade=.35); t.put(m, swirl=0, glow=.8); m = s.like("Rising sand") | s.like("L2 Rising") | s.like("L3 Rising") | (s.gp == "Well sand") | (s.nm == "burning heart"); m &= ~s.group("L3 Flying dome", "L3 Upper house"); ix = np.where(m)[0]; t.put(ix, t0=np.where(s.gp[ix] == "Well sand", .43, .80 + .02*rnd[ix]), d=.045, c=np.stack([c[ix, 0], c[ix, 1], lo[ix, 2]], 1), D=0, W=0, swirl=0, g=np.array([.6, .6, .03]), ease=GROW, fade=0, glow=0, bone=0); q = s.group("L3 Upper house") & (s.nm == "burning heart"); t.put(q, t0=.60, d=.02, D=0, W=0, swirl=0, fade=.9, bone=B1)
    # merlons last of all stones, so that the beams have room while the house is low
    q = (s.nm == "stepped merlon") & s.group("Towers", "Curtain walls", "Battlements"); drift(q, .795 + .045*a01[q] + .01*rnd[q], .055, turn=1.1); q = s.group("Battlements") & np.isin(s.nm, ("lit slit", "loop frame")); s.lay(q, .895 + .02*a01[q], .012, up=.25, side=.05)
    for k_ in "ABCD": m = s.group(f"Sun mirror {k_}"); s.unit(m, .855 + .008*"ABCD".index(k_), .040, D=(0, 0, 1.5), W=(0, 0, 2.4), ease=GLIDE, fade=.25); t.put(m, swirl=0, glow=.5)
    m = s.group("Masts"); s.grow(np.where(m)[0], .835, .020, np.stack([c[m, 0], c[m, 1], lo[m, 2]], 1)); t.put(m, swirl=0, glow=0)
    def unfold(m, t0, d):
        """Silk opens from its highest corner."""
        for g_ in np.where(m)[0]: v = s.T[s.P == g_].reshape(-1, 3); t.put([g_], t0=t0 if np.isscalar(t0) else t0[g_], d=d, c=v[v[:, 2].argmax()], D=0, W=0, g=np.array([.04, .04, .04]), ease=GROW, fade=0, bone=0, swirl=0, glow=0)
    posts = s.like("Great awning") & np.isin(s.nm, ("awning post", "mast tip")); s.lay(posts, .842 + .012*rnd[posts], .012, up=.4)
    for i in range(3): m = s.group(f"Great awning {i}") & ~posts; unfold(m, .868 + .014*i, .040)
    m = s.group("Court silk") & (s.nm == "shade sail"); unfold(m, .862, .034); m = s.group("Court silk") & ~(s.nm == "shade sail"); s.lay(m, .893 + .012*rnd[m], .010, up=.15, side=0); m = s.group("Upper silk", "Upper garden") ; s.lay(m, .870 + .035*rnd[m], .012, up=.35, side=0); t.put(m, bone=B1); q = m & np.isin(s.nm, ("palm frond", "frond rib", "palm trunk", "palm heart", "dates", "bush leaf")); s.palms = None
    for g_ in ("Court palms", "Upper garden"):
        q = s.group(g_) & np.isin(s.nm, ("palm frond", "frond rib", "palm trunk", "palm heart", "dates"))
        if not q.any(): continue
        P2 = c[q][:, :2]; tr = c[q & (s.nm == "palm trunk")][:, :2]; own = np.argmin([np.linalg.norm(P2-p, axis=1) for p in tr], 0); iq = np.where(q)[0]
        for i in range(len(tr)): ii = iq[own == i]; t.put(ii, t0=.850 + .012*i, d=.050, c=np.array([*tr[i], lo[ii, 2].min()]), D=0, W=np.array([0, 0, .8]), g=np.array([.03, .03, .03]), ease=GROW, fade=0, bone=B1 if g_ == "Upper garden" else 0, swirl=0, glow=.3)
    m = s.group("Market"); s.lay(m, .875 + .05*rnd[m]*.3 + .035*np.clip((lo[m, 2]-.4)/3, 0, 1), .012, up=.5); q = m & np.isin(s.nm, ("awning", "awning edge")); unfold(q, .925, .022)
    m = s.group("Carpets"); ix = np.where(m)[0]
    for i in ix: hang = hi[i, 2] - lo[i, 2] > .4; t.put([i], t0=.925 + (0 if s.nm[i] == "carpet" else .020), d=.024 if s.nm[i] == "carpet" else .008, c=np.array([c[i, 0], c[i, 1] if hang else hi[i, 1], hi[i, 2]]), D=0, W=0, swirl=0, glow=0, g=np.array([1, 1, .03]) if hang else np.array([1, .03, 1]), ease=GROW, fade=0 if s.nm[i] == "carpet" else .9, bone=0)
    m = s.group("Gate") & np.isin(s.nm, ("gate drape",)); s.unroll(m, .93, .022); t.put(m, swirl=0, glow=0); m = s.group("Banners"); s.lay(m, .905 + .02*a01[m], .010, up=.3); q = m & np.isin(s.mt, ("pbanr", "purpsilk")); s.unroll(q, .925 + .025*a01[q], .022); t.put(q, swirl=0, glow=0)
    s.ruin(.004, .050); s.covered(); s.shine = np.isin(s.mt, ("warm", "screen", "sung", "sandm")) & ~np.array([g.startswith("Healed") or g in ("Well sand",) for g in s.gp]); s.delay = .10*np.hypot(s.c[:, 0], s.c[:, 1]-.45) + .05*np.abs(s.c[:, 2]-6)
    s.work_light = [((0, .45, 1.6), "sun", 60, .05, .42), ((0, .45, 6.1), "sun", 85, .43, 1.02)]; Rr = s.R
    for i in range(150): V = Rr.uniform(.03, .80); a = Rr.uniform(0, 6.283); q = Rr.uniform(3.4, 6.0) if i % 3 else Rr.uniform(.4, 2.6); s.dust.append((q*math.cos(a), q*math.sin(a), Rr.uniform(.2, .8) + (3.0*V if i % 3 == 0 else 0), -math.sin(a)*1.0, math.cos(a)*1.0, Rr.uniform(1.2, 2.4), .35, Rr.uniform(1.0, 1.9), V, Rr.uniform(2.2, 3.6), Rr.uniform(.22, .42), Rr.randrange(16), Rr.uniform(0, 6.283), Rr.choice((-1, 1))))
    s.puffs_at([(0, .45, 5.8)], .70, 20, 2.0, .75, up=-.3); return s
