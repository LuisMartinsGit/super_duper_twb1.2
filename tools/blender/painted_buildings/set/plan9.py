"""How each Age 0 building goes up, by hand: stones are dragged in and tipped upright, posts and stakes rammed, logs handed up course by course, clay pressed on, straw thrown up and tied down, and the painted cloth comes last.
Table per building: group -> (begin, end) of its share of the work; what a piece is made of decides how it arrives."""
from env9 import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
TIMES = dict(
    house={"Old stones": (.01, .10), "Clay wall": (.08, .34), "Doorway": (.20, .40), "Roof poles": (.34, .48), "Thatch": (.46, .76), "Roof ropes": (.74, .82), "Roof patches": (.78, .88), "Firewood": (.80, .88), "Cooking fire": (.70, .86), "Yard things": (.82, .92)},
    gatherer={"Old stones: stump": (.01, .16), "Floor beams": (.14, .30), "Slatted walls": (.28, .46), "Climbing trunk": (.40, .47), "Harvest inside": (.42, .52), "Hatch": (.45, .55), "Thatch": (.50, .78), "Roof ropes": (.76, .83), "Roof patches": (.79, .88), "Hoist": (.78, .90), "Hung harvest": (.86, .95), "Porch things": (.84, .92), "Baskets": (.84, .94), "Banners": (.86, .96)},
    ironpit={"Old stones": (.01, .08), "Corner trunks": (.06, .22), "Deck beams": (.20, .36), "Deck": (.34, .46), "Ladder": (.43, .50), "Derrick": (.46, .60), "Rope wheel": (.58, .70), "Thatch": (.58, .79), "Roof patches": (.79, .88), "Great stone": (.76, .86), "Ore": (.83, .93), "Pit fire": (.86, .93), "Flag": (.84, .96), "Banners": (.86, .96)},
    veilpit={"Old stones": (.01, .08), "Loft posts": (.06, .20), "Loft floor": (.18, .34), "Ladder": (.32, .40), "Thatch": (.36, .64), "Roof patches": (.64, .74), "Bench": (.50, .60), "Sweep post": (.40, .54), "Sweep": (.60, .74), "Net": (.78, .90), "Cut crystals": (.84, .93), "Flag": (.82, .96), "Banners": (.86, .96)},
    lookout={"Old stones": (.01, .06), "Legs": (.05, .34), "Deck": (.32, .44), "Ladder": (.38, .48), "Breastwork": (.42, .64), "Thatch": (.60, .84), "Signal": (.80, .88), "Banners": (.86, .96), "Foot": (.70, .88)},
    barracks={"Old stones: footing": (.01, .08), "Old stones: doorway": (.04, .16), "Log walls": (.10, .32), "Doorway": (.30, .36), "Gable walls": (.32, .44), "Roof frame": (.36, .48), "Thatch": (.46, .70), "Smoke hole": (.64, .74), "Porch": (.62, .72), "Roof ropes": (.70, .78), "Roof patches": (.72, .80), "Yard fence": (.20, .44), "Yard gate": (.40, .60), "Shields": (.80, .88), "Straw men": (.60, .78), "Sparring ring": (.50, .64), "Weapon rack": (.70, .82), "War drum": (.74, .84), "Flint bench": (.66, .78), "Yard fire": (.76, .88), "War standard": (.80, .96)},
    temple={"Old stones: great stone": (.02, .14), "Old stones: circle": (.08, .40), "Great mark": (.90, .96), "Ring stone": (.12, .26), "Altar": (.24, .40), "Path": (.30, .42), "Roof posts": (.36, .58), "Thatch": (.56, .78), "Sick beds": (.76, .86), "Stone chimes": (.66, .80), "Spring": (.50, .62), "Offerings": (.78, .90), "Banners": (.84, .95), "Prayer ropes": (.80, .95)},
    vault={"Old stones: chamber": (.02, .30), "Old stones: portal": (.10, .34), "Old stones: roof": (.30, .44), "Vault door": (.42, .54), "Crank": (.50, .62), "Earth on the roof": (.42, .54), "Ladder": (.52, .58), "Breastwork": (.54, .68), "Guard shelter": (.58, .82), "Yard fence": (.44, .60), "Scale": (.70, .82), "Treasure": (.74, .92), "Standard": (.80, .95), "Banners": (.84, .95)},
    palsection={"Bank": (.01, .14), "Trunks": (.10, .62), "Rails": (.58, .80), "Props": (.72, .86), "Shields": (.84, .96)},
    palhub={"Bank": (.01, .12), "Trunks": (.08, .52), "Rails": (.48, .68), "Deck": (.62, .78), "Fire and flag": (.76, .94), "Shields": (.84, .95)},
    palgate={"Bank": (.01, .10), "Trunks": (.08, .24), "Rails": (.24, .34), "Left tower": (.08, .44), "Right tower": (.14, .50), "Left deck": (.44, .56), "Right deck": (.50, .62), "Gate frame": (.26, .60), "Door left": (.60, .72), "Door right": (.66, .78), "Banners": (.80, .95)},
    houseal={}, templeal={}, vaultal={}).get(Q.B, {})                                                   # these of Alanthor have files of their own
TIES = ("lashing", "rope", "roof rope", "straw tie", "bale rope", "rope loop", "knot tie", "sack tie", "sheaf tie", "neck rope", "drum cord", "chain link", "prayer rope", "straw knot")
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; kk = .62 + .38*Q.K; long_ = d3.max(1); T0 = np.full(n, .5); D0 = np.full(n, .02)
    for g, (a, b) in TIMES.items():
        m = s.gp == g
        if not m.any(): print("no such group:", g); continue
        z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.03)*np.clip(.72*z + .28*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    left = [g for g in dict.fromkeys(s.gp) if g not in TIMES and g not in ("Underground base", "Yard ground")]
    if left: print("groups without a time:", left)
    s.lay(np.ones(n, bool), T0, .024, up=.45*kk, side=.10)
    def ends(i): v = s.T[s.P == i].reshape(-1, 3); q = v[:, 2]; e = max(float(np.ptp(q)), .2); return v[q < q.min() + .12*e].mean(0), v[q > q.max() - .12*e].mean(0)
    def tip(ix, d=.045, turn=1.3, way=None, ease=SLAM):
        """Set on its foot and pushed upright."""
        for i in ix: a, b = ends(i); r = np.hypot(*a[:2]); o = np.array([*(way if way is not None else (a[:2]/r if r > .25 else np.array([1., 0]))), 0.]); ax = np.cross([0, 0, 1], o); t.put([i], t0=T0[i], d=d, c=a, D=0, W=ax*turn, ease=ease, fade=.22, arc=0)
    def hoist(m, d=.030, share=.75):
        """Handed up from the ground."""
        q = c[m]; o = q[:, :2]/np.maximum(np.hypot(q[:, 0], q[:, 1]), .3)[:, None]; t.put(m, t0=T0[m], d=d, D=np.concatenate([o*.35*kk, -(q[:, 2:]-.4)*share], 1), W=np.stack([o[:, 1]*.35, -o[:, 0]*.35, .25*(rnd[m]-.5)], 1), ease=GLIDE, fade=.15, arc=.25*kk)
    def toss(m, d=.028):
        """Bundles of straw fly up from below, turning, and are pressed down."""
        q = c[m]; o = q[:, :2]/np.maximum(np.hypot(q[:, 0], q[:, 1]), .3)[:, None]; t.put(m, t0=T0[m], d=d, D=np.concatenate([o*1.2*kk, -(q[:, 2:]-.6)*.85], 1), W=np.stack([1.6*(rnd[m]-.5), 1.2*(R.random(m.sum())-.5), 2.0*(rnd[m]-.5)], 1), ease=GROW, fade=.18, arc=.7*kk)
    ram = lambda m, d=.020: t.put(m, t0=T0[m], d=d, D=np.array([0, 0, .75*kk]), W=0, ease=SLAM, fade=.25)
    nm, mt, gp = s.nm, s.mt, s.gp; isn = lambda *k: np.isin(nm, k); thatch = np.char.find(mt, "thatch") >= 0; roof = np.char.startswith(gp, "Thatch") | isn("thatch", "verge roll", "ridge roll", "eave roll", "verge roll end", "ridge roll end", "eave roll end")
    # wood: up from the ground; upright poles and stakes are set and rammed
    wood = np.isin(mt, ("blog", "blogd", "atrunk", "atrunkd", "apole", "aplank", "aplankd", "apale")); up_ = d3[:, 2] > .62*long_; hoist(wood & (hi[:, 2] > 1.2))
    m = wood & up_ & (lo[:, 2] < .35) & (long_ > 1.1); tip(np.where(m & ~isn("palisade trunk", "stake"))[0]); ram(isn("stake", "stake point", "palisade trunk", "trunk point", "fence stake"))
    # the point goes in with its trunk
    for a, b in (("trunk point", "palisade trunk"), ("stake point", "stake"), ("fork", "post"), ("log end", None)):
        P1 = np.where(nm == a)[0]
        for i in P1:
            q = np.where((gp == gp[i]) & ((nm == b) if b else (wood & ~isn("log end", "trunk point", "stake point"))) & (lo[:, 0] < c[i, 0]+.30) & (hi[:, 0] > c[i, 0]-.30) & (lo[:, 1] < c[i, 1]+.30) & (hi[:, 1] > c[i, 1]-.30) & (lo[:, 2] < c[i, 2]+.30) & (hi[:, 2] > c[i, 2]-.30))[0]
            if len(q): j = q[np.linalg.norm(c[q, :2]-c[i, :2], axis=1).argmin()] if b else q[np.abs(np.clip(c[i], lo[q], hi[q])-c[i]).sum(1).argmin()]; [getattr(t, k).__setitem__(i, getattr(t, k)[j]) for k in ("t0", "d", "D", "W", "arc", "ease", "fade", "g", "c")]; T0[i] = T0[j]
    toss(roof & thatch); m = isn("ridge roll", "ridge roll end", "eave roll", "eave roll end") & thatch; hoist(m, .03)
    # stones: the big ones are tipped upright, lids and lintels are heaved up, the rest is set down
    stone = np.isin(mt, ("mega", "megadark", "crack")) & ~np.isin(gp, ("Underground base",)); big = stone & (d3.min(1) > .25) & up_ & (long_ > 1.3); tip(np.where(big)[0], .075, 1.45); m = stone & isn("door lintel", "portal lintel", "lintel stone", "roof slab"); q = c[m]; m.any() and t.put(m, t0=T0[m], d=.070, D=np.concatenate([0*q[:, :2] + np.array([0., -.8*kk]), -.55*q[:, 2:]], 1), W=np.array([.35, 0, 0]), ease=GLIDE, fade=.12, arc=.30); m = stone & isn("wall stone", "corner stone"); s.press(m, T0[m], .030, .55*kk)
    m = isn("carved ring", "carved cup", "lit ring", "lit cup", "lit groove", "groove stone"); t.put(m, d=.012, D=0, W=0, fade=.9, ease=EVEN)
    for g, hosts in (("Old stones: doorway", ("door lintel",)), ("Old stones: portal", ("portal lintel", "portal stone"))):                       # carvings come with the stone they are cut into
        for i in np.where((gp == g) & m)[0]: q = np.where((gp == g) & np.isin(nm, hosts))[0]; j = q[np.linalg.norm(np.clip(c[i], lo[q], hi[q])-c[i], axis=1).argmin()]; t.t0[i] = t.t0[j] + t.d[j] + .002
    # clay is pressed on from the ground up, dark insides and earth just grow
    m = isn("stored harvest", "spilled harvest", "clay wall", "inside of the wall", "earth mound", "earth fill", "dark hall", "dark room", "dark passage", "chamber heart"); a = {g: v for g, v in TIMES.items()}
    for i in np.where(m)[0]: p, q = a[gp[i]]; v = dict(t0=p + .25*(q-p), d=.75*(q-p)) if nm[i] == "clay wall" else dict(t0=p + .4*(q-p), d=.6*(q-p)); s.grow([i], v["t0"], v["d"], (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .02))
    for k in np.where(isn("chamber heart"))[0]: b = TIMES["Old stones: roof"][1]; s.grow([k], b-.05, .03, (c[k, 0], c[k, 1], lo[k, 2]), EVEN, (1, 1, .02))
    m = gp == "Yard ground"; m.any() and s.grow(m, 0., .10, (0, 0, -.02), GROW, (.05, .05, 1)); m = isn("earth bank", "ring sand"); [s.grow([i], a[gp[i]][0], .09, (c[i, 0], c[i, 1], lo[i, 2]), GROW, (.3, .3, .05)) for i in np.where(m)[0]]
    # things that belong together arrive together
    def unit(m, t0, d=.030, D=(0, 0, .6), W=(0, 0, 0), **k): m.any() and s.unit(m, t0, d, tuple(np.array(D)*kk), W, **{**dict(ease=FALL, fade=.35, arc=0), **k})
    whole = np.array([Q.whole(g, nm_, type("P", (), dict(x=x, y=y, z=z_))) or "" for g, nm_, (x, y, z_) in zip(gp, nm, c)]); door = np.isin(gp, ("Vault door", "Door left", "Door right"))
    for k in dict.fromkeys(whole[(whole != "") & ~door]): m = whole == k; g = gp[m][0]; a_, b_ = TIMES[g]; h = float(R.random()); unit(m, a_ + (b_-a_-.035)*(.25 + .75*h), W=(.25*(h-.5), .2, 0))
    m = gp == "Vault door"; m.any() and unit(m, TIMES["Vault door"][0], .11, (-3.2, -.1, 0), (0, -2.4, 0), ease=GLIDE, fade=.05)                      # rolled into its groove
    for g, x in (("Door left", 1), ("Door right", -1)): m = gp == g; m.any() and unit(m, TIMES[g][0], .09, (0, 0, 0), (0, 0, x*1.5), pivot=(lo[m, 0].min() if x > 0 else hi[m, 0].max(), float(c[m, 1].mean()), 1.2), ease=GLIDE, fade=.12)
    m = isn("candle flame", "gold crystal", "gold crystal point"); m.any() and unit(isn("gold crystal", "gold crystal point"), .42, .04, (0, 0, .5)); m = isn("candle", "candle flame"); s.lay(m, .86 + .06*rnd[m], .014, up=.12)
    # hides and patches are spread, straw men stood up
    for j, i in enumerate(np.where(isn("roof patch", "door hide", "blanket") & (whole == ""))[0]): s.unit(np.arange(n) == i, T0[i] + .008*(j % 5), .026, D=(0, 0, .45*kk), W=(.5, 0, 0), ease=GROW, fade=.4, arc=0)
    # knots and ropes after what they hold
    peg = isn(*TIES) & (whole == "")
    for g in dict.fromkeys(gp):
        q = (gp == g) & peg
        if q.any(): oth = (gp == g) & ~peg; oth = oth if oth.any() else ~peg; e = t.t0[oth] + t.d[oth]; C = c[oth]; ix = np.where(q)[0]; t.put(ix, t0=np.array([min(.965, float(np.median(np.sort(e[np.argsort(((C-c[i])**2).sum(1))[:3]]))) + .010) for i in ix]), d=.010, D=0, W=0, fade=.95, ease=EVEN, arc=0)
    # cloth last: poles tipped up, banners drop from their upper edge
    m = isn("banner pole", "mast", "yard pole"); hoist(m, .030, .5); tip(np.where(isn("mast"))[0], .05, 1.4); q = isn("mast point", "yard pole"); q.any() and isn("mast").any() and t.put(q & np.isin(gp, gp[isn("mast")]), t0=float((t.t0+t.d)[isn("mast")].max()) + .004, d=.02, D=np.array([0, 0, -.8*kk]), W=0, ease=GLIDE, fade=.3, arc=0)
    q = np.isin(mt, ("pban0", "pcl0")) & isn("hand-painted banner", "door curtain", "prayer strip"); e = {g: float((t.t0+t.d)[(gp == g) & m].max()) if ((gp == g) & m).any() else TIMES[g][1]-.05 for g in dict.fromkeys(gp[q])}
    for g in e: k = q & (gp == g); s.unroll(k, np.minimum(.95, e[g] + .006 + .03*rnd[k]), .036)
    k = isn("prayer strip"); k.any() and s.unroll(k, .885 + .06*rnd[k], .03)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .975-t.d)); s.shine = np.isin(mt, ("coalm", "goldc", "goldd", "goldh", "holy", "aether")); s.delay = np.where(np.isin(mt, ("goldc", "goldd", "goldh")), .5, 0.)
    heavy = np.where((big | isn("wall log", "palisade trunk", "tower leg", "wall stone", "roof slab", "thatch", "corner trunk", "loft post", "sweep post", "derrick leg", "ridge log", "portal lintel", "door lintel", "lintel stone", "great stone", "rafter")) & (t.t0 > .01))[0]; len(heavy) and s.landing(heavy, max(12, round(70*Q.AREA**.6)), .30*kk + .06, .42); return s
if Q.B == "houseal": from planal import plan
if Q.TV: from plan_tv import plan
if Q.LIKE == "fe": from plan_fh import plan
if Q.LIKE == "ru" and Q.B == "templeru": from plan_ru import plan
elif Q.LIKE == "ru": from plan_rb import plan
