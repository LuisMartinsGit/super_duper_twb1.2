"""The Mine, 4 x 4 m, round an iron node that stays in sight, open to the front left, where a match is looked at from. Three piers of black stone in the corners carry a deck of iron plates; from pier to pier stands a gallows, and from it hangs an iron fang that is let fall on the ore.
Level 1: one fang, hauled up by a treadwheel. Level 2: horned posts, two fangs in turn, a blood wheel lifts them. Level 3: a furnace in the far corner, and glowing bars stacked beside it."""
from kit_eco import *
def fang(p, top, s=1.0, nm="Fang", beat=5.2):
    """An iron tooth on its chain. p = its point, top = where the chain is fixed."""
    group(nm); mover(nm.lower(), [nm], "rock", tuple(top), (1, .5, 0), tilt=.035, beat=beat); x, y, z = p; f = lambda pr, m, n_, k=7: RAW["lathe"]([(r*s, h*s) for r, h in pr], k, (x, y, z), m, name=n_, smooth=0)
    f([(0, 0), (.13, .34), (.27, .80), (.36, 1.16)], "fsteel", "fang point"); f([(.35, 1.14), (.40, 1.22), (.40, 1.42), (.33, 1.52), (.12, 1.58), (0, 1.58)], "rust", "fang head"); f([(.425, 1.24), (.455, 1.30), (.425, 1.37)], "firon", "fang band"); [spike5((x+.40*s*C(a), y+.40*s*Sn(a), z+1.30*s), (C(a), Sn(a), -.5), .20*s, .055*s) for a in range(20, 380, 90)]
    RAW["annulus"](None, .11*s, .06*s, .06*s, at((x, y, z+1.66*s), rx=90, rz=45), "firon", n=9, name="fang ring", bevel=0); rchain((x, y, z+1.72*s), tuple(top), 0, .10)
def bloodmine(L):
    hollow0(seed=41); zd = 2.50; k = 1.71; hz = (4.45, 4.95, 5.25)[L-1]
    group("Piers"); [mass(x*k-.25, x*k+.25, y*k-.25, y*k+.25, -.10, zd-.26, .012, 331+i, size=.34, stones=(), name="pier") for i, (x, y) in enumerate(((-1, 1), (1, 1), (1, -1)))]
    group("Deck girders"); [girder((-1.92, y, zd-.18), (1.92, y, zd-.18), .16, .18, name="deck girder") for y in (1.74, 1.02)]; [girder((x, -1.92, zd-.18), (x, 1.0, zd-.18), .16, .18, name="deck girder") for x in (1.74, 1.02)]; [girder(p, q, .11, up=(0, 0, 1), name="deck strut") for p, q in (((-1.50, 1.66, 1.62), (-.86, 1.70, zd-.26)), ((1.66, -1.50, 1.62), (1.70, -.86, zd-.26)), ((1.50, 1.66, 1.62), (.86, 1.70, zd-.26)), ((1.66, 1.50, 1.62), (1.70, .86, zd-.26)))]
    group("Iron deck"); plates(-1.94, 1.94, .92, 1.94, zd, .10, "iron deck", 1.0); plates(.92, 1.94, -1.94, .92, zd, .10, "iron deck", .98)
    # ── the gallows, across the view ──
    group("Gallows"); a, b = V((-1.60, 1.60, zd)), V((1.60, -1.60, zd)); u = (b-a).normalized(); n_ = V((u.y, -u.x, 0))
    for p, g in ((a, -1), (b, 1)):
        RAW["box"](.40, .40, .22, tuple(p), "firon", .02, "gallows shoe", rz=45)
        if L == 1: girder(p, p + V((0, 0, hz-zd+.16)), .19, up=tuple(n_), name="gallows post"); spike5(p + V((0, 0, hz-zd+.14)), (0, 0, 1), .34, .085)
        else: horn_post(tuple(p), tuple(p + V((0, 0, hz-zd-.10))), tuple(u*g*-.02 + V((0, 0, .92)) - u*g*.30), .15)
        girder(p + V((0, 0, hz-zd-.72)), p - u*g*.66 + V((0, 0, hz-zd-.06)), .11, up=tuple(n_), name="gallows brace")
    girder(a + V((0, 0, hz-zd)) - u*.16, b + V((0, 0, hz-zd)) + u*.16, .20, .24, name="gallows beam"); m = (a+b)/2; at_ = lambda t, z: tuple(m + u*t + V((0, 0, z-zd)))
    if L == 1: fang(at_(0, 2.14), at_(0, hz-.10), .92); lines = (0,)
    else: s = (.82, .90)[L-2]; fang(at_(-.62, 2.12), at_(-.62, hz-.10), s, "Fang", 5.2); fang(at_(.62, (2.62, 2.78)[L-2]), at_(.62, hz-.10), s, "Second fang", 6.1); lines = (-.62, .62)
    group("Pulleys"); [RAW["lathe"]([(.16, -.07), (.12, 0), (.16, .07)], 9, m="firon", T=frame(V(at_(t, hz+.20)), u, n_), name="pulley", smooth=0) for t in lines]
    # ── what hauls them up ──
    if L == 1: group("Treadwheel"); tread((-.62, 1.42, zd), .60, 3); group("Chains"); rchain((-1.02, 1.36, zd+.62), at_(-.05, hz+.18), .10, .085)
    else:
        wr = (.76, .86)[L-2]; wc = (-.72, 1.42, zd+wr+.12); millwheel(wc, wr, .34, 12, 11., "Blood wheel", 6, .22, .16, .07); bloodband(wc, wr, .22, 95, 205, .22, 10); lamp((-.7, .5, zd+1.), "blood", 14, .3); group("Wheel frame"); tube([(-1.16, 1.42, wc[2]), (-.18, 1.42, wc[2])], .055, "firon", 7, "axle", smooth=30); [girder((x, 1.42+s*.42, zd), (x, 1.42+s*.05, wc[2]+.02), .10, up=(1, 0, 0), name="wheel strut") for x in (-1.10, -.30) for s in (-1, 1)]; RAW["lathe"]([(.17, -.08), (.13, 0), (.17, .08)], 9, m="rust", T=at((-.18, 1.42, wc[2]), ry=90), name="chain drum", smooth=0); group("Chains"); [rchain((-.18, 1.36, wc[2]+.14), at_(t, hz+.20), .06, .085) for t in lines]
    # ── a roof over the corner, or the furnace ──
    if L < 3: group("Shed"); [girder((x, y, zd), (x, y, zd+1.0), .11, up=(0, 1, 0), name="shed post") for x in (.36, 1.80) for y in (1.02, 1.80)]; [girder((.30, y, zd+1.0), (1.86, y, zd+1.0), .11, name="shed beam") for y in (1.02, 1.80)]; group("Shed roof"); smallroof(.16, 1.98, .84, 1.98, zd+1.02, zd+1.66, 334, "x", dragons=(0, 1), s=.40)
    else:
        fx, fy, q = 1.40, 1.40, .52; group("Furnace"); mass(fx-q, fx+q, fy-q, fy+q, zd, 4.30, .06, 335, size=.34, stones=((0, -1, 1), (-1, 0, 1)), name="furnace"); fit(.98, .98, .16, (fx, fy, 4.27), 336, "dtrim", "furnace cap", 0, chips=1, worn=.06, wear=0); mass(fx-.28, fx+.28, fy-.28, fy+.28, 4.40, 5.30, .03, 337, size=.26, name="furnace neck"); [RAW["lathe"]([(.36, z), (.395, z+.05), (.36, z+.10)], 8, (fx, fy, 0), "rust", name="furnace hoop", smooth=0) for z in (4.72, 5.14)]
        for rz, x, y in ((0, fx, fy-q), (-90, fx-q, fy)): T = at((x, y, zd), rz=rz); w = lambda px, py, pz: tuple(T @ V((px, py, pz))); box(.50, .05, .62, w(0, .02, .22), "hotiron", 0, "furnace mouth", rz=rz); [box(.12, .16, .74, w(g*.31, .0, .16), "firon", 0, "mouth frame", rz=rz) for g in (-1, 1)]; box(.78, .20, .13, w(0, 0, .84), "firon", 0, "mouth frame", rz=rz); box(.78, .26, .12, w(0, -.02, .10), "firon", 0, "mouth frame", rz=rz); lamp(w(0, -.5, .5), "fire", 20, .3)
        group("Furnace fire"); RAW["lathe"]([(.24, 0), (.14, .10), (0, .13)], 8, (fx, fy, 5.28), "coalm", name="furnace coals", smooth=0); [spike5((fx+.27*C(a), fy+.27*Sn(a), 5.26), (C(a)*.35, Sn(a)*.35, 1), .32, .055) for a in range(45, 405, 90)]; fire((fx, fy, 5.40), .70, 3, 4, .22, 22)
        group("Hot bars"); [RAW["box"](.17, .52, .11, (1.24+.20*i+.10*j, .22, zd+.12*j), "hotiron" if (i+j) % 3 != 2 else "rust", .01, "iron ingot") for j in range(3) for i in range(3-j)]; lamp((1.3, -.1, zd+.6), "fire", 8, .2)
    # ── the ore and the way up ──
    group("Ore bins"); ironbin((1.42, -.62, zd), .25, .30, "orem", 6, .12, 1); ironbin((1.34, -1.22, zd), .21, .26, "rustl", 6, .10, 2) if L < 3 else ironbin((1.40, -1.14, zd), .22, .28, "orem", 6, .11, 2); group("Ladder"); ladder((.74, -1.80, .02), (.84, -1.80, zd+.52), .36, (0, 1, 0)); group("Deck fire"); cresset((1.72, -.10, zd+.01) if L < 3 else (1.74, -.62, zd+.01), .56, 9, 2, 3)
    group("Deck spikes"); stake_row((1.88, .7 if L < 3 else .5), (1.88, -1.30), zd-.02, 7, (.34, .50), (.050, .060), 10, 338)
    group("War standard"); standard((-1.84, 1.86, zd-.1), (2.75, 3.1, 3.3)[L-1], 1 if False else -1, .40, .95) if False else None; group("Banners"); wcloth((1.20, -1.925, zd-.12), (1, 0, 0), (0, 0, -1), .48, .98, 339); wcloth((-1.925, 1.78, zd-.12), (0, -1, 0), (0, 0, -1), .44, .90, 340); wcloth(at_(0, hz-.14), tuple(u), (0, 0, -1), .42, .80, 341) if L > 1 else None
