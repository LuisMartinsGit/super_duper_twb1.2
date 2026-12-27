"""How the halls of Feraldis go up: hammered together, as the Fortress is. The old stones are raised first, black blocks are slammed onto each other, long timbers swing into place, stakes are rammed in one after the other.
The vat and the wheel come whole; the champion's armour is laid out, or put on its feet, piece by piece. Blood runs last."""
from env9 import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
L = int(Q.LV)
TIMES = {"Old stones: footing": (.01, .07), "Old stones: doorway": (.03, .13), "Yard wall": (.10, .34), "Hall walls": (.08, .30), "Doorway": (.27, .35), "Fighting storey": (.28, .42), "Hall roof": (.40, .60), "Hall tower": (.40, .58), "Tower top": (.57, .69), "Tower fire": (.70, .73), "Hoarding spikes": (.44, .50), "Door roof": (.54, .64), "Door skull": (.66, .69),
    "Yard gate": (.30, .44), "Slab": (.24, .36), "Slab frame": (.38, .54), "Vat tower": (.20, .44), "Vat crown": (.48, .54), "Fire bed": (.44, .49), "Vat": (.50, .56), "Wheel frame": (.52, .60), "Blood wheel": (.56, .62), "Blood channel": (.40, .46), "Hand winch": (.52, .60), "Blood chutes": (.60, .68), "Champion's armour": (.62, .84), "Chains": (.80, .88),
    "Arms rack": (.62, .76), "Yard things": (.70, .78), "Yard fires": (.74, .80), "Shields": (.78, .86), "Path sign": (.80, .88), "War standard": (.78, .90), "Banners": (.88, .95), "Blood marks": (.92, .95), "Wheel blood": (.94, .97), "Blood falls": (.94, .97)}
if L == 1: TIMES.update({"Hall roof": (.32, .56), "Door roof": (.50, .60)})
PUFFS = [(2.86, -1.42, (.95, 2.45, 2.95)[L-1])]
if Q.B != "bloodhall": from cfg9 import cfg0; TIMES, PUFFS = cfg0.FHC.TIMES, cfg0.FHC.PUFFS             # the other halls keep theirs beside what breaks
EXTRA = tuple(getattr(__import__("cfg9").cfg0.FHC, "UNITS", ())) if Q.B != "bloodhall" else ()
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c, nm, mt, gp = s.tab, s.lo, s.hi, s.c, s.nm, s.mt, s.gp; n = len(c); rnd = np.random.default_rng(11).random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; T0 = np.full(n, .5); isn = lambda *k: np.isin(nm, k)
    for g, (a, b) in TIMES.items():
        m = gp == g
        if m.any(): z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.018)*np.clip(.78*z + .22*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    left = [g for g in dict.fromkeys(gp) if g not in TIMES and g not in ("Underground base", "Yard ground")]
    if left: print("groups without a time:", left)
    def slam(m, d=.014, up=1.1, side=.10): q = c[m]; r = np.maximum(np.linalg.norm(q[:, :2], axis=1, keepdims=True), .3); t.put(m, t0=T0[m] + .005*rnd[m], d=d, D=np.concatenate([q[:, :2]/r*side, np.full((len(q), 1), up)], 1), W=0, ease=SLAM, fade=.30)
    slam(np.ones(n, bool))
    # long timbers come up from the ground and swing into place
    m = isn("round timber", "timber", "rail", "corner post", "gallery post", "gallery strut", "ridge", "bargeboard", "porch beam", "gable post", "frame post", "frame strut", "frame brace", "frame beam", "frame horn", "gate post", "gate beam", "rack post", "rack bar", "chute prop", "winch leg", "crown rail", "fan strut", "tread frame", "sign beam", "trough rest", "rafter", "tie beam", "door timber", "trestle leg", "chassis beam", "sign pole", "girder", "door girder", "hoist leg", "hoist beam", "hoist strut", "cage beam", "floor girder", "floor strut", "rail post", "store band", "perch post", "deck girder", "deck strut", "gallows post", "gallows beam", "gallows brace", "shed post", "shed beam", "wheel strut", "tank strut", "tank beam", "ladder rail", "bell post", "bell beam", "hammer post", "hammer beam", "hood post", "hood beam", "cradle leg", "grate bar", "great shore", "gallows arm", "wall prop", "wall rail", "hub rail", "pyre log", "claw") & (d3.max(1) > .7); q = c[m]; r = np.maximum(np.linalg.norm(q[:, :2], axis=1, keepdims=True), .3); o = q[:, :2]/r
    t.put(m, t0=T0[m], d=.020, D=np.concatenate([o*.5, np.full((len(q), 1), -.9)], 1), W=np.concatenate([np.stack([-o[:, 1], o[:, 0]], 1)*1.0, np.zeros((len(q), 1))], 1), ease=SLAM, fade=.25)
    m = isn("shingle roof", "loose shingle"); s.lay(m, T0[m] + .004*rnd[m] + np.where(nm[m] == "loose shingle", .010, 0), .013, up=.45)
    # stakes are rammed in one after the other, each with its point
    m = isn("storey deck"); T0[m] = np.array([TIMES[g][0] + .72*(TIMES[g][1]-TIMES[g][0]) for g in gp[m]]) + .012*rnd[m]; slam(m, up=.8)
    st, pt = np.where(isn("stake"))[0], np.where(isn("stake point"))[0]
    for g in dict.fromkeys(gp[st]):
        a, b = TIMES[g]; a = a + .35*(b-a) if g in ("Yard wall", "Tower top", "Yard gate") else a; i = st[gp[st] == g]; T0[i] = a + (b-a-.014)*np.argsort(np.argsort(a01[i]))/max(1, len(i)-1)
    for i in pt: j = st[gp[st] == gp[i]]; j = j[np.linalg.norm(np.clip(c[i], lo[j], hi[j])-c[i], axis=1).argmin()]; T0[i] = T0[j]
    for i in np.where(isn("iron point"))[0]: j = np.where((gp == gp[i]) & isn("iron stake"))[0]; j = j[np.linalg.norm(c[j, :2]-c[i, :2], axis=1).argmin()]; T0[i] = T0[j]                # the iron stakes of the wall, each with its point
    m = isn("stake", "stake point", "iron stake", "iron point"); t.put(m, t0=T0[m], d=.013, D=np.array([0, 0, 1.3]), W=0, ease=SLAM, fade=.25)
    # the old stones, as people raise them
    m = gp == "Old stones: footing"; s.press(m, T0[m], .020, .5)
    for i in np.where(isn("door stone"))[0]: v = s.T[s.P == i].reshape(-1, 3); a = v[v[:, 2] < v[:, 2].min() + .3].mean(0); t.put([i], t0=.03 + .02*(c[i, 0] > 0), d=.055, c=a, D=0, W=np.array([1.45, 0, 0]), ease=SLAM, fade=.22, arc=0)
    lint = isn("door lintel"); t.put(lint, t0=.105, d=.050, D=np.array([0, -.8, -1.7]), W=np.array([.35, 0, 0]), ease=GLIDE, fade=.12, arc=.30); m = (gp == "Old stones: doorway") & ~isn("door stone", "door lintel", "door step"); t.put(m, t0=.158, d=.012, D=0, W=0, fade=.9, ease=EVEN)
    m = gp == "Yard ground"; s.grow(m, 0., .10, (0, 0, -.02), GROW, (.05, .05, 1))
    for i in np.where(isn("dark hall"))[0]: s.grow([i], .29, .03, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .02))
    # what comes whole
    def unit(m, a, d=.026, D=(0, 0, 1.1), W=(0, 0, 0), **k): np.any(m) and s.unit(m, a, d, D, W, **{**dict(ease=SLAM, fade=.25, arc=0), **k})
    unit((gp == "Vat"), .50, .040, (0, 0, 2.2), (.10, .06, 0), ease=FALL); m = isn("portcullis", "portcullis bar") | (gp == "Doorway") & isn("iron spike"); unit(m, .32, .022, (0, 0, 1.6)); unit(gp == "Blood wheel", .565, .045, (-.2, 0, 1.6), (.9, 0, 0), ease=FALL)
    who = np.array([Q.whole(g, k, type("P", (), dict(x=x, y=y, z=z))) or "" for g, k, (x, y, z) in zip(gp, nm, c)])
    for k in dict.fromkeys(who[who != ""]):
        if k.startswith(("shield", "axe", "tower shield", "barrel", "dragon", "basket", "fiend", "winch", "path", "bow", "high", "tread", "target", "dipped", "wheel", "axle", "grind", "hull", "blade", "hearth", "arm", "cage", "claw", "skein", "capstan", "sledge", "kiln", "maul", "fang", "second fang", "threshing", "bin", "bell", "blood tank", "treadwheel") + EXTRA): m = who == k; a, b = TIMES[gp[m][0]]; unit(m, a + (b-a-.026)*(int(k[-1])/9 if " arm " in k else float(rnd[m][0])) if not k.startswith("dragon") else b + .004, .022, (0, 0, .8), (.2*(rnd[m][0]-.5), .15, 0), ease=FALL)
    # the armour: from the boots to the helm when it stands, one plate after the other when it lies
    m = gp == "Champion's armour"
    if m.any(): ax = c[m, 2] if L == 3 else -c[m, 0]; u = (ax-ax.min())/max(float(np.ptp(ax)), .1); a, b = TIMES["Champion's armour"]; s.lay(m, a + (b-a-.022)*np.round(u*8)/8 + .002*rnd[m], .020, up=.75)
    m = isn("helm eyes", "lit slit", "dragon eye", "fiend eye", "blood mark"); m2 = isn("lit slit"); s.press(m2, T0[m2] + .008, .010, .4)
    m = isn("chain link"); s.lay(m, T0[m], .010, up=.2)
    # cloth, then blood
    m = isn("war cloth"); a = np.where(np.isin(gp[m], ("Banners", "Side banners")), .905, .925); s.unroll(m, a + .025*rnd[m], .030); m = isn("cloth bar") | np.isin(gp, ("Banners", "Side banners")) & isn("iron spike"); s.lay(m, .885 + .01*rnd[m], .010, up=.2)
    m = np.where((mt == "bloodm") & (gp != "Vat"))[0]; top = hi[m, 2].max(initial=0); len(m) and t.put(m, t0=.938 + .022*np.clip((top-hi[m, 2])/max(top, 1), 0, 1), d=.014, c=np.stack([c[m, 0], c[m, 1], hi[m, 2]], 1), D=0, W=0, g=np.array([1, 1, .02]), ease=GROW, fade=0)
    m = np.where(isn("blood pool"))[0]; t.put(m, t0=.900, d=.055, c=c[m], D=np.array([0, 0, -.60]), W=0, g=np.array([.80, .80, 1]), ease=EVEN, fade=0)          # the vat fills
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .978-t.d))
    s.shine = np.isin(mt, ("rune", "slit", "bloodm", "coalm")); s.delay = .10 + .07*np.clip(hi[:, 2].max()-c[:, 2], 0, 9)
    heavy = np.where(np.isin(mt, ("dstone", "dquoin", "dtrim", "mega")) & (t.t0 > .02) & (d3.max(1) > .4))[0]; s.landing(heavy, 70, .36, .5); s.strike(np.where(np.isin(mt, ("firon", "fsteel", "ftimber")) & (t.t0 > .1) & (t.t0 < .9))[0], 60); s.puffs_at(PUFFS, .54, 8, .9, .5); return s
