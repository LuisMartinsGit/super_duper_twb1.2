"""How the production buildings go up. Stone is set course by course, the red posts push up like pistons with their rings riding on them, tiles go on from the eave up,
machines are set down whole, light comes on last. Table: group -> (begin, end) of its share of the work."""
from env import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
TIMES = {"Old stones: footing": (.01, .05), "Old stones: doorway": (.02, .12), "Causeway": (.02, .12), "Paving": (.05, .12), "Lanes": (.02, .14), "Firing step": (.08, .17), "Drill floor": (.30, .40),
    "Hall walls": (.06, .34), "Stall walls": (.06, .34), "Works walls": (.06, .34), "Target wall": (.12, .34), "Forge walls": (.16, .38), "Arcade": (.62, .74), "Furnace": (.38, .48), "Middle way": (.36, .46),
    "Hall posts": (.10, .37), "Stall posts": (.10, .37), "Works posts": (.10, .37), "Forge posts": (.22, .41), "Gatehouse": (.26, .43), "Stone cramps": (.13, .18), "Doorway": (.38, .50), "Works doors": (.38, .50), "Door seal": (.44, .48), "Stall doors": (.40, .50),
    "Bands": (.36, .44), "Windows": (.34, .44), "Eaves": (.37, .45), "Wall works": (.44, .60), "Hall machinery": (.44, .60), "Works side": (.44, .60), "Stall works": (.44, .60), "Door lanterns": (.60, .66),
    "Hall roof": (.42, .58), "Stall roof": (.42, .58), "Works roof": (.42, .58), "Target roof": (.36, .48), "Skirt roof": (.48, .58), "Gatehouse roof": (.50, .61), "Royal gable": (.50, .61), "Sign gable": (.50, .61), "Forge roof": (.44, .57), "Forge chimney": (.40, .62), "Forge stack": (.40, .62), "Forge hearth": (.34, .46), "Horseshoe": (.60, .64),
    "Garrison sign": (.64, .69), "Range sign": (.64, .69), "Roof works": (.62, .68), "Vents": (.66, .74),
    "Upper storey": (.55, .68), "Upper gallery": (.55, .68), "Pattern loft": (.55, .67), "Pavilion": (.54, .67), "Clock tower": (.54, .71), "Upper roof": (.65, .76), "Loft roof": (.65, .75), "Pavilion roof": (.64, .75), "Clock": (.70, .77), "Clock roof": (.73, .82), "Golden horse": (.84, .88), "Upper sign": (.76, .80), "Gallery mains": (.80, .88), "Engine mains": (.84, .90), "Forge main": (.82, .89),
    "Roof lantern": (.68, .78), "Wind tower": (.70, .82), "Coil engine": (.76, .86), "Side engines": (.76, .88), "Turntable": (.77, .81), "Gun turret": (.84, .90), "Finder tower": (.75, .85), "Range finder": (.86, .91), "Great target frame": (.62, .72), "Great target": (.76, .84), "Wheel drive": (.72, .78),
    "Yard walls": (.18, .42), "Yard gate": (.24, .50), "Yard piers": (.24, .44), "Railing": (.22, .46), "Hoist": (.30, .52), "Great wheel": (.54, .60), "Hoist motor": (.60, .66), "Hoist load": (.68, .74), "Lane rail": (.40, .48), "Target rail": (.40, .48), "Rail drive": (.48, .54),
    "Sparring machines": (.62, .76), "Turning post": (.60, .68), "Weapon rack": (.66, .80), "War drum": (.70, .76), "Armourer's bench": (.64, .74), "Yard fire": (.72, .80), "War standard": (.80, .90), "Range standard": (.80, .90), "Stable standard": (.80, .90), "Hall banners": (.88, .95),
    "Targets": (.66, .78), "Steel man": (.72, .80), "Bow stands": (.70, .84), "Trough": (.46, .58), "Hay rack": (.60, .70), "Hurdle": (.66, .74), "Saddle rack": (.72, .82), "Lance rack": (.70, .86), "Shoeing place": (.60, .70), "Paddock horse": (.955, .975), "Stalled horses": (.945, .975),
    "Trip hammer": (.56, .68), "Flywheel": (.66, .72), "Shot store": (.72, .88), "Aether tanks": (.74, .82), "Tool rack": (.62, .72), "Engine parts": (.60, .80), "Battering ram": (.66, .82), "Trebuchet": (.56, .84)}
if Q.L == 1: _x, _y = (0, .10, .46, .61, .76, 1), (0, .11, .54, .72, .82, 1); TIMES = {g: tuple(float(np.interp(v, _x, _y)) for v in ab) for g, ab in TIMES.items()}      # no upper floor: the walls take longer
COVER = ("tile rib", "hip", "hip rib", "hip shoe", "toothed eave", "toothed rim", "roof ridge", "ridge cap", "tile field", "gable tie", "cap line", "cap tip", "finial"); GROWN = ("wall core", "upper wall", "tower wall", "gable wall", "room behind", "dark hall", "dark way", "dark works", "furnace room", "crown wall")
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; kk = .62 + .38*Q.K; long_ = d3.max(1); nm, mt = s.nm, s.mt; gp = np.array([Q.g0(g) for g in s.gp]); isn = lambda *k: np.isin(nm, k); T0, D0 = np.full(n, .5), np.full(n, .024); span = {}
    part_lo = np.array([p[7][2] if len(p) > 7 else p[3][2] for p in s.pieces]); part_hi = np.array([p[7][5] if len(p) > 7 else p[3][5] for p in s.pieces])
    for g in dict.fromkeys(gp):
        if g in ("Underground base", "Yard ground"): continue
        if g not in TIMES: print("no time for", g); span[g] = (.6, .8)
        else: span[g] = TIMES[g]
        a, b = span[g]; m = gp == g; z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.026)*np.clip(.74*z + .26*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    s.lay(np.ones(n, bool), T0, .024, up=.45*kk, side=.10)
    # stones of a wall slide home from outside, slabs and lids come from above
    m = isn("wall block", "arcade wall", "pier block", "chimney stone", "foundation block"); s.press(m, T0[m], .024, .46*kk); m = isn("arch stone"); t.put(m, t0=T0[m] + .02)
    # plain walls grow from the ground up as one, however many strips they are cut into
    low = np.array([lo[gp == g, 2].min() for g in gp]); high = np.array([lo[gp == g, 2].max() for g in gp]); tall = np.maximum(part_hi - part_lo, .02); f0, f1 = np.clip((lo[:, 2]-part_lo)/tall, 0, 1), np.clip((hi[:, 2]-part_lo)/tall, 0, 1)
    def rise(m, a, d):
        for i in np.where(m)[0]: s.grow([i], a[i] + d[i]*f0[i], max(.004, d[i]*(f1[i]-f0[i])), (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .02))
    A, B = np.array([span.get(g, (0, .1))[0] for g in gp]), np.array([span.get(g, (0, .1))[1] for g in gp]); ground = part_lo < .5; rise(isn(*GROWN), np.where(ground, A + .10*(B-A), A + (B-A-.026)*.74*np.clip((part_lo-low)/np.maximum(high-low, .15), 0, 1)), np.where(ground, (B-A)*.72, np.maximum(.03, (B-A)*.45)))
    # the red posts push up like pistons and carry their rings with them
    for i in np.where(isn("lacquer post") & (part_lo < .6) & (part_hi - part_lo > .95))[0]:
        a, b = span[gp[i]]; a = a + (b-a)*.30*float(a01[i]); d = (b-a)*.86; z0, z1 = part_lo[i], part_hi[i]; s.grow([i], a, d, (c[i, 0], c[i, 1], z0), EVEN); m = (gp == gp[i]) & isn("post ring", "post band", "post cap") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10); t.put(m, t0=a + d*np.clip((c[m, 2]-z0)/max(z1-z0, .1), 0, 1), d=.012); t.put((gp == gp[i]) & isn("post foot") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10), t0=max(.002, a-.012), d=.012)
    # roofs: the plate, tiles row by row from the eave, then ribs, gold and the coloured fields
    roofs = np.array(["roof" in g.lower() or g in ("Royal gable", "Sign gable", "Forge stack", "Forge chimney") for g in gp])
    for g in dict.fromkeys(gp[roofs]):
        a, b = span[g]; k = gp == g; tl = k & isn("tile roof"); z0, z1 = (lo[tl, 2].min(), max(hi[tl, 2].max(), lo[tl, 2].min()+.2)) if tl.any() else (0, 1); q = lambda m, x, y: a + (b-a)*(x + (y-x)*np.clip((c[m, 2]-z0)/(z1-z0), 0, 1)); m = k & isn("roof plate"); t.put(m, t0=a + .88*(b-a), d=.012); s.lay(tl, q(tl, .06, .66) + .006*rnd[tl], .020, up=.42*kk); m = k & np.isin(nm, COVER); s.lay(m, q(m, .30, .86) + .006*rnd[m], .018, up=.36*kk); m = k & isn("gable wall", "gable plate"); m.any() and rise(m, A + .02*(B-A), .34*(B-A))
    # a sign is hung when its gable stands
    nms = np.array([str(x) for x in nm]); m = roofs & (np.char.startswith(nms, "sign") | np.char.startswith(nms, "hammer") | np.char.startswith(nms, "horse") | np.char.startswith(nms, "mask") | (nms == "bridle")); m.any() and s.lay(m, B[m] + .004 + .010*rnd[m], .020, up=.30*kk)
    # long poles are tipped up, their cloth drops last
    for i in np.where(isn("flag pole"))[0]: v = s.T[s.P == i].reshape(-1, 3); q = v[:, 2]; foot = v[q < q.min() + .1].mean(0); a, b = span[gp[i]]; t.put([i], t0=a, d=.05, c=foot, D=0, W=np.array([1.35, -.3, 0]), ease=SLAM, fade=.15, arc=0); m = (gp == gp[i]) & isn("pole tip", "banner bar"); t.put(m, t0=a+.056, d=.014)
    # what belongs together arrives together
    class C_: pass
    def pt(p): o = C_(); o.x, o.y, o.z = p; return o
    key = np.array([Q.whole(g, m_, pt(p)) or "" for g, m_, p in zip(s.gp, nm, c)]); key = np.where(roofs & np.char.startswith(key, "machine"), "", key)
    for k in dict.fromkeys(key[key != ""]):
        m = key == k; g = gp[m][0]; a, b = span[g]; h = float(R.random()); far = .55; d = .030
        if k in ("great wheel", "flywheel", "great target"): D, W, d = (0, -.9, .25), (0, 0, 0), .034
        elif k in ("gun turret", "turntable", "coil engine", "range finder", "roof lantern", "wind tower", "golden horse") or k.startswith("side engine"): D, W, d = (0, 0, 1.05), (0, 0, .5*(h-.5)), .036
        elif k in ("battering ram",): D, W, d = (0, 1.9, 0), (0, 0, 0), .070
        else: D, W = (0, 0, far), (.22*(h-.5), .18*(h-.5), .3*(h-.5))
        s.unit(m, a + max(0., b-a-d-.004)*(.15 + .85*h if m.sum() < 60 else .5), d, tuple(np.array(D)*kk), W, ease=GLIDE if k in ("battering ram", "great wheel", "flywheel", "great target") else FALL, fade=.3, arc=0)
    # horses come home when the work is done
    m = np.isin(gp, Q.HORSES); r = {}
    for i in np.where(m)[0]: r.setdefault((gp[i], round(c[i, 0]/1.4) if gp[i] == "Stalled horses" else 0), []).append(i)
    for j, ix in enumerate(r.values()): s.unit(np.isin(np.arange(n), ix), .948 + .005*(j % 5), .016, (0, 0, 0), (0, 0, 0), ease=GROW, fade=.9, arc=0)
    m = isn("banner") & (key == ""); a = np.array([max(.86, min(.95, span.get(g, (0, .86))[1] + .004)) for g in gp]); s.unroll(m, a[m] + .022*rnd[m], .034)
    m = gp == "Yard ground"; m.any() and s.grow(m, 0., .09, (0, 0, -.02), GROW, (.05, .05, 1)); m = isn("lane", "firing line", "line edge"); s.grow(m, .10, .05, (-1.6, .2, .0), GROW, (.05, .05, 1))
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .978-t.d))
    r = np.hypot(c[:, 0], c[:, 1]); s.shine = np.isin(mt, ("aether", "warm")); s.delay = np.where(s.shine, .06*r + .15*rnd, 0.)
    big = np.where(np.isin(mt, ("wstone", "ashlar", "stone2", "mega", "dstone")) & (np.prod(np.maximum(d3, .04), 1) > .035) & (t.t0 > .01) & (gp != "Underground base"))[0]; len(big) and s.landing(big, 64, .30*kk + .06, .42); metal = np.where(np.isin(mt, ("dkiron", "bplate", "gold")) & (t.t0 > .4) & (long_ > .3))[0]; len(metal) and s.strike(metal, 26); return s
