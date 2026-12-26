"""How each piece of the wall goes up. The stones come up course after course, pushed in from both sides; the red columns grow out of their stone piers as the wall grows, their rings ride past; tiles are laid from the eave up; machines come down last and start when all is done."""
from wenv import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
UNITS = ("Turret", "Clockwork", "Coil engine", "Flank engine", "Cap", "Lantern", "Core", "Core mains", "Outer ring", "Inner ring", "Great wheel", "Beacons", "Stores", "Aether tanks", "Turn ring", "Door ", "Turntable")
is_unit = lambda g: any(g == u or (u in ("Clockwork", "Door ") and g.startswith(u)) for u in UNITS)
def engine(f):
    """A machine is put together on its platform: turntable, cheeks and axle, then what it shoots with from the back to the front, its shields last."""
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); nm, mt, gp = s.nm, s.mt, s.gp; isn = lambda *k: np.isin(nm, k); right = c[:, 0] > 0; done = np.zeros(n, bool)
    def come(m, a, d=.045, D=(0, 0, .8), W=(0, 0, 0), ease=GLIDE):
        m = m & ~done
        if m.any(): s.unit(m, a, d, D, W, ease=ease, fade=.30, arc=0); done[m] = True
    m = isn("engine foot"); t.put(m, t0=-1., d=.01, D=0, W=0, fade=0, arc=0); done |= m; come(isn("foot ring"), .02, .03, (0, 0, .4), (0, 0, 1.2)); come(isn("foot plate"), .06, .03, (0, 0, .5), (0, 0, -1.2))      # its turntable lies there when the work begins
    for k in (0, 1): come(isn("carriage cheek", "cheek foot") & (right == bool(k)), .10 + .06*k, .045, ((-.7, .7)[k], 0, .35))
    come(isn("axle"), .24, .035, (.9, 0, .1)); come(isn("axle cap"), .28, .02, (0, 0, .2))
    if B_ == "wallballista":
        come(isn("stock"), .32, .05, (0, .8, .7)); come(isn("stock band"), .39, .025, (0, 0, .3)); come(isn("bolt rail"), .42, .03, (0, 0, .4)); come(isn("bow frame", "frame lip"), .47, .04, (0, -.7, .5)); come(isn("spring glass"), .53, .03, (0, 0, .6)); m = isn("coil") & (gp == "Bow"); t.put(m, t0=.56 + .05*np.clip((c[m, 2]-1.0)/.6, 0, 1), d=.018, D=np.array([0, 0, .5]), W=0, ease=FALL, fade=.3, arc=0); done |= m
        for k in (0, 1): come(isn("bow arm", "arm band", "arm tip") & (right == bool(k)), .62 + .05*k, .045, ((-.8, .8)[k], 0, .2), (0, 0, (.7, -.7)[k]))
        for k in (0, 1): come(isn("bow string") & (right == bool(k)), .73 + .02*k, .03, (0, 0, .1))
        come(gp == "Winch", .77, .04, (0, .7, .4)); [come(isn("engine shield", "shield rim") & (right == bool(k)), .83 + .04*k, .035, ((-.5, .5)[k], -.6, .2)) for k in (0, 1)]; come(gp == "Bolt", .93, .035, (0, .5, .35))
    else:
        y = np.unique(np.round(c[gp == "Barrel", 1], 2))[::-1]; b = gp == "Barrel"; u = (y.max() - c[:, 1])/(y.max() - y.min()); t.put(b, t0=.32 + .30*np.round(u[b], 2), d=.030, D=np.array([0, 0, .6]), W=0, ease=GLIDE, fade=.3, arc=0); done |= b
        for k in (0, 1): come((gp == "Tanks") & (right == bool(k)) & ~isn("pipe", "flange", "pipe clip", "valve wheel", "valve spoke", "valve stem"), .66 + .035*k, .035, ((-.6, .6)[k], .2, .4))
        come((gp == "Tanks") & isn("pipe", "flange", "pipe clip"), .74, .03, (0, .2, .4)); come((gp == "Tanks"), .78, .03, (0, .5, 0), (0, 1.4, 0)); [come((gp == "Elevation") & (right == bool(k)), .80 + .02*k, .03, ((-.5, .5)[k], 0, 0), (1.6, 0, 0)) for k in (0, 1)]; [come((gp == "Shields") & (right == bool(k)), .86 + .045*k, .035, ((-.5, .5)[k], -.6, .2)) for k in (0, 1)]
    rest = ~done; t.put(rest, t0=.60 + .25*rnd[rest], d=.03, D=np.array([0, 0, .5]), W=0, ease=GLIDE, fade=.3, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .97 - t.d)); s.shine = np.isin(mt, ("aether", "warm")); s.delay = .05*np.hypot(c[:, 0], c[:, 1]); q = np.where(isn("engine foot", "carriage cheek", "cannon breech", "cannon barrel", "bow frame"))[0]; len(q) and s.landing(q, 8, .16, .30); print(f, "comes loose at the end:", int(rest.sum()), sorted(set(nm[rest]))[:12]); return s
B_ = Q.B
def plan(f):
    if Q.KIND == "engine": return engine(f)
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); nm, mt, gp = s.nm, s.mt, s.gp; isn = lambda *k: np.isin(nm, k); kk = .55 + .45*min(1., Q.TOP/10); top = Q.TOP
    along = np.clip((c[:, 0]/Q.HX + 1)/2, 0, 1); a01 = along if Q.KIND in ("seg", "gate") else ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi)
    unit_ = np.array([is_unit(g) for g in gp]); A, Z = .03, .80; when = lambda z: A + (Z-A)*np.clip(np.asarray(z, float)/top, 0, 1)**.88                                                    # the work climbs, a little faster at the foot
    T0 = np.minimum(.90, when(np.maximum(lo[:, 2], 0)) + .030*a01 + .008*rnd); s.lay(np.ones(n, bool), T0, .018, up=.50*kk, side=.10)
    # stones are pushed in from the outside, course after course
    stone = np.isin(mt, ("wstone", "ashlar", "stone2", "mega", "megadark", "cream")) & ~unit_ & (lo[:, 2] < top*.62); o = c[:, :2].copy(); o[:, 0] *= 0 if Q.KIND == "seg" else (np.abs(c[:, 0]) > Q.HX*.70); far = np.linalg.norm(o, axis=1, keepdims=True); o = o/np.maximum(far, .3); m = stone & (nm == "wall stone"); t.put(m, t0=T0[m], d=.022, D=np.concatenate([o[m]*.70*kk, np.full((m.sum(), 1), .12)], 1), W=0, ease=SLAM, fade=.30, arc=0)
    m = isn("wall heart"); [s.grow([i], max(.0, float(when(lo[i, 2]))-.02), float(when(hi[i, 2])-when(lo[i, 2]))+.03, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .02)) for i in np.where(m)[0]]
    m = gp == "Threshold"; t.put(m, t0=.02 + .05*rnd[m], d=.03, D=np.array([0, 0, .5*kk]), W=0, ease=SLAM, fade=.3)
    # piers and columns: a column rises with the wall, what it wears rides on its head
    for i in np.where(isn("post pier"))[0]: s.grow([i], float(when(lo[i, 2])), float(when(hi[i, 2])-when(lo[i, 2]))+.02, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .05))
    for i in np.where(isn("lacquer post") & (gp == "Posts"))[0]:
        z0, z1 = lo[i, 2], hi[i, 2]; a, b = float(when(z0))+.02, float(when(z1)); s.grow([i], a, b-a, (c[i, 0], c[i, 1], z0), EVEN); m = (gp == "Posts") & isn("post ring", "post band", "post cap", "post head", "coil", "finial", "lamp seat", "post lamp", "lamp claw") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .30); u = np.clip((c[m, 2]-z0)/(z1-z0), 0, 1); t.put(m, t0=a + (b-a)*u + .004, d=.012, D=np.array([0, 0, .20*kk]), W=0, ease=FALL, fade=.5, arc=0)
    # roofs: tiles from the eave up, ribs and gold after them, the owner's enamel last
    roof = np.isin(nm, ("tile roof", "tower roof", "flank roof", "gatehouse roof")) & (mt == "tile"); rib = isn("tile rib", "hip rib", "hip", "hip shoe", "roof ridge", "ridge cap"); rim = isn("toothed eave", "toothed rim"); blue = isn("roof ring", "roof band")
    for g in dict.fromkeys(gp[roof | rib | rim | blue]):
        q = (gp == g) & (roof | rib | rim | blue) & ~unit_
        if not q.any(): continue
        z0, z1 = lo[q & roof, 2].min() if (q & roof).any() else lo[q, 2].min(), hi[q, 2].max(); a = float(when(z0)) + .012; w = .075 if Q.KIND != "seg" else .11; u = np.clip((c[:, 2]-z0)/max(z1-z0, .2), 0, 1)
        for m, late in ((q & rim, -.006), (q & roof, 0.), (q & rib, .024), (q & blue, .040)): t.put(m, t0=np.minimum(.93, a + late + w*u[m] + .006*rnd[m]), d=.013, D=np.array([0, 0, .42*kk]), W=0, ease=FALL, fade=.35, arc=0)
    m = isn("gable plate", "roof plate", "passage ceiling"); t.put(m, d=.016, D=np.array([0, 0, .35*kk]))
    # what belongs together comes down in one piece
    whole = np.array([Q.whole(g, nm_, type("P", (), dict(x=x, y=y, z=z_))) or "" for g, nm_, (x, y, z_) in zip(gp, nm, c)]); door = np.char.startswith(gp, "Door ")
    for j, k in enumerate(dict.fromkeys(whole[(whole != "") & ~door])):
        m = whole == k; b = lo[m, 2].min()
        if k.startswith(("merlon", "tank", "rack", "lift door")): a = float(when(b)) + .035 + .02*float(rnd[m][0]); s.unit(m, min(.90, a), .020, (0, 0, .45*kk), (0, 0, 0), ease=FALL, fade=.35, arc=0)
        elif Q.ALONE and k == "coil engine": s.unit(m, float(when(b)) + .05, .034, (0, 0, 1.7*kk), (0, 0, 0), ease=GLIDE, fade=.30, arc=0)      # it stands in the Battle Tower's head before the roof closes over it
        else: a = min(.93, max(.70, float(when(b)) + .06) + .010*(j % 7)); s.unit(m, a, .034, (0, 0, 1.7*kk), (0, 0, .9 if "ring" in k or "wheel" in k or k == "turret" else 0), ease=GLIDE, fade=.30, arc=0)
    for j, g in enumerate(dict.fromkeys(gp[door])):
        m = gp == g; x = 1 if c[m, 0].mean() < 0 else -1; face = 1 if c[m, 1].mean() < 0 else -1; s.unit(m, .60 + .035*j, .07, (0, 0, 0), (0, 0, x*face*1.45), pivot=(lo[m, 0].min() if x > 0 else hi[m, 0].max(), float(c[m, 1].mean()), 1.5), ease=GLIDE, fade=.12)
    m = isn("door frame") & (mt == "black"); t.put(m, t0=.56 + .02*rnd[m], d=.02)
    left = unit_ & (whole == "") & ~door; s.lay(left, np.minimum(.92, np.maximum(.66, T0[left])), .016, up=.5*kk)
    # mains and bands after the wall they hang on, cloth last of all
    m = isn("pipe", "flange", "pipe clip", "player band", "valve wheel", "valve spoke", "valve stem", "ridge glass", "ridge coil", "ridge saddle"); t.put(m, t0=np.minimum(.92, T0[m] + .05 + .02*a01[m]), d=.014)
    m = isn("walk light", "walk flag", "walk kerb"); t.put(m, t0=np.minimum(.90, T0[m] + .012), d=.014)
    cl = np.isin(mt, ("pcloth",)); s.unroll(cl, .925 + .035*a01[cl], .030); m = isn("banner bar", "flag pole", "pole tip"); t.put(m, t0=.900 + .02*a01[m], d=.02, D=np.array([0, 0, -.6*kk]), W=0, ease=GLIDE, fade=.3, arc=0)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .975-t.d)); s.shine = np.isin(mt, ("aether", "warm")); s.delay = .05*np.hypot(c[:, 0], c[:, 1]) + .20*(c[:, 2] < top*.5)
    heavy = np.where(isn("wall stone", "wall head", "merlon", "door head", "string course", "platform floor", "threshold stone") & (t.t0 > .01))[0]; len(heavy) and s.landing(heavy, max(12, round(70*Q.AREA**.6)), .30*kk + .08, .45); return s
