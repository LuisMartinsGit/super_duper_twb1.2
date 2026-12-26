"""The Mine, 4 x 4 m, over an iron node: a drill in a rig that straddles the rock. No version of the node, at any turn, reaches into the four corners or higher than two
metres: there stand the four red columns, and above that begins the machine. The screw goes down through the rock into the ground, so it bites whatever shape it meets,
and when the node is spent it stands in its open shaft.
Level 1: rig, screw and winch. Level 2: a second coil, the smelter and its stamp. Level 3: aether on the screw's edge, four burning lenses on the ore, and a crystal under a red crown."""
from goods import *
Q, ZB, ZD = 1.762, 2.44, 2.84                              # corner columns; underside of the beams; the deck
def footing(L):
    hollow(1.99)
    with group("Corner stones"):
        for i, (x, y) in enumerate(((-Q, -Q), (Q, -Q), (Q, Q), (-Q, Q))): block(.43, .43, .30, (x, y, -.03), 0, "ashlar", .045, "corner stone", back=True, seed=i); block(.39, .39, .24, (x, y, .27), 0, "wstone", .04, "corner stone", back=True, seed=i+4); box(.41, .41, .05, (x, y, .49), "gold", "stone line")
    with group("Machine bed"):
        for i, (a, b) in enumerate((((-1.52, -1.86), (1.52, -1.86)), ((1.86, -1.52), (1.86, 1.52)), ((1.52, 1.86), (-1.52, 1.86)), ((-1.86, 1.52), (-1.86, -1.52)))):
            bar((*a, .07), (*b, .07), .20, .16, "dkiron", "bed rail"); o, d, n, q, rz = along(a, b); [lathe([(.055, 0), (.045, .035), (0, .05)], 6, tuple(o + d*q*u + V(0, 0, .15)), "gold", "bed bolt", 0) for u in (.06, .30, .70, .94)]
    with group("Shaft mouth"):
        lathe([(.66, -.12), (.66, .05), (.60, .09), (.52, .09), (.50, -.30)], 12, m="steel", name="shaft collar", smooth=0, caps=False); lathe([(.50, -.30), (0, -.29)], 12, m="dark", name="shaft", smooth=0, caps=False)
def rig(L):
    with group("Rig columns"):
        for x in (-Q, Q):
            for y in (-Q, Q): post((x, y, .54), ZB-.54+.02, .150, 10)
    with group("Rig beams"):
        e = Q+.018
        for a, b in (((-e, -e), (e, -e)), ((e, -e), (e, e)), ((e, e), (-e, e)), ((-e, e), (-e, -e))): girder((*a, ZB+.06), (*b, ZB+.06), .30, .17, n=6, chord=.08)
        for x in (-e, e):
            for y in (-e, e): box(.39, .39, .46, (x, y, ZB-.02), "dkiron", "beam shoe"); box(.43, .43, .06, (x, y, ZB+.40), "gold", "shoe line")
        for (x, y, rz) in ((0, -e-.10, 0), (-e-.10, 0, -90)): box(1.24, .05, .30, (x, y, ZB+.03), "player", "beam plate", rz); [box(.10, .07, .37, tuple(V(x, y, ZB-.005) + V(C(rz), S(rz), 0)*g*.66), "gold", "plate end", rz) for g in (-1, 1)]
        for (x, y, rz) in ((e+.10, 0, 90), (0, e+.10, 180)): box(1.24, .05, .30, (x, y, ZB+.03), "player", "beam plate", rz); [box(.10, .07, .37, tuple(V(x, y, ZB-.005) + V(C(rz), S(rz), 0)*g*.66), "gold", "plate end", rz) for g in (-1, 1)]
    with group("Spider beams"):
        for a in (0, 90, 180, 270): bar(pc((0, 0), a, 1.80, ZD-.02), pc((0, 0), a, .50, ZD+.10), .20, .22, "red", "spider beam"); bar(pc((0, 0), a, 1.02, ZD+.05), pc((0, 0), a, 1.14, ZD+.04), .25, .27, "dkiron", "beam hoop"); q = pc((0, 0), a, 1.79, ZD-.06); box(.32, .30, .20, tuple(q), "dkiron", "beam seat", a+90)
def screw(L):
    """Turning: bit, chuck and the great gear."""
    turn = (9., 7.5, 6.)[L-1]
    with group("Drill"):
        with moving("spin", (0, 0, ZD), (0, 0, 1), turn):
            auger((0, 0), .115, .40, -.28, ZD-.32, .56, 12, .05, "steel", "aetherm" if L >= 3 else "gold", "dkiron", 1, .06); lathe([(.20, -.34), (.30, -.24), (.30, -.06), (.36, .02)], 10, (0, 0, ZD), "gold", "chuck", 0); [box(.12, .10, .20, tuple(pc((0, 0), a, .33, ZD-.27)), "dkiron", "chuck jaw", a+90) for a in (0, 120, 240)]
    with group("Bull gear"):
        lathe([(.62, .02), (.62, .20), (.54, .26)], 12, (0, 0, ZD), "dkiron", "bearing", 0)
        with moving("spin", (0, 0, ZD+.36), (0, 0, 1), turn): disc(at((0, 0, ZD+.36)), .92, .74, .14, "gold", 26, .10, name="bull gear"); ring((0, 0, ZD+.44), .83, .034, "dkiron", 26, 5, name="gear line"); [bar(pc((0, 0), 30+60*i, .28, ZD+.36), pc((0, 0), 30+60*i, .77, ZD+.36), .13, .10, "dkiron", "gear spoke") for i in range(6)]; lathe([(.36, -.08), (.36, .08)], 12, (0, 0, ZD+.36), "dkiron", "gear hub", 0)
        a = 45; q = pc((0, 0), a, .92+.10+.17, ZD+.36)
        with moving("spin", tuple(q), (0, 0, 1), -turn*8/26): gear(at(tuple(q)), .20, 8, .16, "steel", 0, .4, name="pinion")
        cyl(.055, .42, (q[0], q[1], ZD+.06), "dkiron", 7, "pinion post"); lathe([(.10, 0), (.10, .06), (.04, .10)], 8, (q[0], q[1], ZD+.45), "gold", "pinion cap", 0)
def stripes(E, R, share=(.34, .66), up=.70):
    """The owner's colour on the four sides of a square roof, a field in the middle of each."""
    for i in range(4):
        j = (i+1) % 4; a, b, t = E[i], E[j], (R[i]+R[j])/2; n = unit(np.cross(b-a, t-a)); q = lambda u, v: (a + (b-a)*u)*(1-v) + (R[i] + (R[j]-R[i])*u)*v + n*.045; P = [q(share[0], .05), q(share[1], .05), q(share[1], up), q(share[0], up)]; slab(P, "player", "roof field", .06); [bar(P[k] + n*.01, P[m] + n*.01, .065, .055, "gold", "field edge", n) for k, m in ((1, 2), (2, 3), (3, 0))]
def motor(L):
    """The engine over the bull gear, under a square roof: the Mine is the square one of the four."""
    z = ZD+.47; h = (.66, 1.06, 1.06)[L-1]
    with group("Drill engine"):
        lathe([(.56, 0), (.56, .08), (.46, .12)], 12, (0, 0, z), "dkiron", "engine foot", 0); cyl(.32, h, (0, 0, z+.10), "aetherl", 12, "engine core"); coil((0, 0), .39, z+.14, z+.06+h, 4 if L == 1 else 7, .072, "copper", 14); [piston((g*.46, k*.46, z+.02), h+.12, .075, 8) for g in (-1, 1) for k in (-1, 1)]; box(1.22, 1.22, .10, (0, 0, z+h+.10), "dkiron", "engine plate")
    lamp((0, 0, z+.5), "aether", 1.2); z += h+.20
    if L < 3:
        with group("Engine roof"):
            q = 1.00; E, R = hip_roof((0, 0), q, q, .20 if L == 2 else .001, .20 if L == 2 else .001, z+.02, z+(.60 if L == 2 else .84), .46, own=(), pitch=.27, ridge=False); stripes(E, R)
            if L == 1: finial((0, 0, z+.80), .9)
        if L == 2:
            with group("Roof lantern"):
                z += .56; box(.46, .46, .30, (0, 0, z), "aetherl", "lantern glass"); [bar((g*.24, k*.24, z-.02), (g*.24, k*.24, z+.31), .085, None, "red", "lantern post") for g in (-1, 1) for k in (-1, 1)]; hip_roof((0, 0), .46, .46, .001, .001, z+.31, z+.62, .40, own=(), pitch=.20, ridge=False, hip=.05); lathe([(0, 0), (.085, .07), (.10, .15), (.055, .24), (0, .29)], 8, (0, 0, z+.60), "aether", "aerial lamp", 0)
    return z
def corner_decks(L):
    """On the heads of the columns, out of the way of the rock: what the Mine gives."""
    z = ZD+.06
    with group("Corner decks"):
        for sx, sy in ((1, -1), (-1, 1), (1, 1)): k = .86; P = [V(sx*1.99, sy*1.99, z), V(sx*k, sy*1.99, z), V(sx*1.99, sy*k, z)]; n = np.cross(P[1]-P[0], P[2]-P[0]); slab(P if n[2] > 0 else P[::-1], "steel", "deck plate", .08); bar(V(sx*k, sy*1.93, z-.01), V(sx*1.93, sy*k, z-.01), .09, .11, "dkiron", "deck edge")
    with group("Iron"): ingots((1.50, -1.50, z), 45, 3, .58 if L < 3 else .64, .215 if L < 3 else .24, .15 if L < 3 else .175)
    with group("Raw ore"): lumps((-1.50, 1.50, z-.02), .34, 7 if L < 3 else 9, 3, big=.21)
    with group("Beam lamps"): [lantern((x, y, ZB+.04), .40, .11, .9 if k == 0 else 0) for k, (x, y) in enumerate(((-1.16, -1.80), (-1.80, 1.16)))] if L < 3 else None
def winch(L):
    """The hoist: a great wheel on the left beam, its chain down to a bucket that hangs over the highest rock there is."""
    x, y, z, r = -1.70, .30, ZD+.76, .58
    with group("Hoist"):
        for g in (-1, 1): bar((x, y+g*.40, ZD-.02), (x, y+g*.05, z), .13, .15, "red", "hoist leg", (1, 0, 0)); box(.24, .22, .10, (x, y+g*.40, ZD-.02), "dkiron", "leg shoe")
        with moving("rock", (x, y, z), (1, 0, 0), 11., .95): gear(at((x-.13, y, z), 0, 0, 90), r, 18, .10, "gold", 6, .22, .13, name="hoist wheel", sm="dkiron")
        lathe([(.11, -.24), (.11, .10)], 8, m="gold", T=at((x, y, z), 0, 0, 90), name="hoist axle", smooth=0)
    with group("Hoist bucket"):
        bx, by = x+.32, y; lathe([(.10, -.09), (.10, .09)], 9, m="gold", T=at((bx, by, ZD+.16), 90, 0, 90), name="pulley", smooth=0); bar((x+.05, by, z+.02), (bx, by, ZD+.17), .045, None, "dkiron", "hoist chain")
        with moving("bob", (bx, by, 2.3), (0, 0, 1), 1., 0., .05, 11.): bar((bx, by, ZD+.16), (bx, by, 2.50), .045, None, "dkiron", "hoist chain"); lathe([(.13, 0), (.19, .24), (.21, .30)], 9, (bx, by, 2.12), "steel", "ore bucket", 0); lathe([(.225, .26), (.225, .33)], 9, (bx, by, 2.12), "gold", "bucket rim", 0); lumps((bx, by, 2.36), .13, 4, 5, big=.09)
def flag(L):
    with group("Flag"): flagpole((-1.88, 1.88, ZD+.06), 1.80, -45, .46, 1.05)
def smelter(L):
    """Level 2: a smelter on the back beams, fed by the winch, and the stamp that breaks the ore for it."""
    z = ZD+.06
    with group("Smelter deck"): box(2.0, .92, .08, (0, 1.50, z-.05), "steel", "deck plate"); bar((-1.0, 1.05, z-.01), (1.0, 1.05, z-.01), .09, .11, "dkiron", "deck edge")
    with group("Smelter"):
        x, y = .50, 1.50; lathe([(.40, 0), (.42, .44), (.30, .74), (.19, .90)], 10, (x, y, z), "dkiron", "smelter", 0, rz=18); [lathe([(r, q), (r, q+.06)], 10, (x, y, z), "gold", "smelter hoop", 0, rz=18) for r, q in ((.425, .05), (.44, .42))]
        for a in (-90, 180): p = pc((x, y), a, .385, z+.12); box(.26, .06, .22, tuple(p), "forge", "smelter mouth", a+90); [box(.05, .09, .30, tuple(p + V(-S(a), C(a), 0)*g*.155 - V(0, 0, .04)), "steel", "mouth frame", a+90) for g in (-1, 1)]; box(.36, .09, .05, tuple(p + V(0, 0, .22)), "steel", "mouth frame", a+90)
        lathe([(.18, 0), (.165, .66)], 9, (x, y, z+.86), "steel", "smelter flue", 0); lathe([(.21, 0), (.21, .13)], 9, (x, y, z+1.12), "player", "flue band", 0); lathe([(.17, 0), (.24, .07), (.24, .16), (.17, .18), (.15, .08)], 9, (x, y, z+1.48), "gold", "flue crown", 0); lathe([(.155, .0), (0, .01)], 9, (x, y, z+1.60), "forge", "flue glow", 0, caps=False)
    lamp((.36, 1.02, z+.24), "fire", 1.5)
    with group("Stamp"):
        x, y = -.52, 1.52; block(.50, .46, .24, (x, y, z), 0, "wstone", .04, "anvil stone", back=True); box(.26, .22, .06, (x, y, z+.24), "forge", "hot iron"); [bar((x+g*.29, y, z), (x+g*.29, y, z+1.16), .11, .13, "red", "stamp post") for g in (-1, 1)]; bar((x-.40, y, z+1.20), (x+.40, y, z+1.20), .17, .17, "dkiron", "stamp head"); [box(.13, .20, .20, (x+g*.36, y, z+1.10), "gold", "head shoe") for g in (-1, 1)]
        with moving("bob", (x, y, z+.6), (0, 0, 1), 1., 0., .15, 1.6): frus(.28, .26, .34, .30, .26, (x, y, z+.46), "steel", "stamp"); box(.37, .33, .06, (x, y, z+.66), "gold", "stamp line"); cyl(.055, .62, (x, y, z+.70), "bright", 7, "stamp rod")
def lenses(L):
    """Level 3: four burning lenses. They throw aether light on the ore from the beams, and it glows."""
    with group("Burning lenses"):
        for a, sx, sy in ((225, -1, -1), (315, 1, -1), (45, 1, 1), (135, -1, 1)):
            o = V(sx*1.46, sy*1.46, ZB+.02); e = V(sx*1.14, sy*1.14, ZB-.12); d = unit(V(-sx*.55, -sy*.55, -.85)); bar((sx*1.66, sy*1.66, ZB+.10), o, .11, None, "dkiron", "lens arm"); bar(o, e, .10, None, "dkiron", "lens arm"); T = frame(e, (-sy, sx, 0), d); lathe([(.08, -.24), (.15, -.16), (.17, -.02)], 9, m="dkiron", T=T, name="lens hood", smooth=0); ring(None, .19, .040, "gold", 12, 5, T, "lens rim"); lathe([(.17, .0), (.16, .10), (.10, .17), (0, .20)], 9, m="aether", T=T, name="burning lens", smooth=40)
    for sx, sy in ((-1, -1), (1, -1), (-1, 1)): lamp((sx*1.05, sy*1.05, ZB-.34), "aether", 1.7)
def crown(L, z):
    """Level 3: a red obelisk of a frame, and in it the crystal that drives it all."""
    with group("Crown"):
        box(1.66, 1.66, .10, (0, 0, z), "dkiron", "crown seat"); e = .85
        for a, b in (((-e, -e), (e, -e)), ((e, -e), (e, e)), ((e, e), (-e, e)), ((-e, e), (-e, -e))): rack((*a, z+.09), (*b, z+.09), pitch=.24)
        frus(1.10, 1.10, .62, .62, .26, (0, 0, z+.10), "steel", "crown stone"); [ring((0, 0, z+q), r, .05, "gold", 12, 6, name="engine coil") for q, r in ((.38, .27), (.47, .25))]; crystal((0, 0, z+.36), .82, .235)
        for g in (-1, 1):
            for k in (-1, 1): p, q = V(g*.70, k*.70, z+.08), V(g*.13, k*.13, z+1.24); bar(p, q, .125, .125, "red", "crown leg", (g, k, .5)); bar(p, p + (q-p)*.10, .18, .18, "gold", "leg shoe", (g, k, .5)); bar(p + (q-p)*.56, p + (q-p)*.63, .17, .17, "gold", "leg hoop", (g, k, .5))
        for i in range(4):
            T = at((0, 0, 0), 90*i); w0, w1 = .50, .33; P = [ap(T, (-w0, -.685, z+.16)), ap(T, (w0, -.685, z+.16)), ap(T, (w1, -.52, z+.50)), ap(T, (-w1, -.52, z+.50))]; slab(P, "player", "crown plate", .06); bar(P[3], P[2], .08, .07, "gold", "plate line")
        frus(.42, .42, .30, .30, .10, (0, 0, z+1.20), "gold", "crown cap"); lathe([(0, 0), (.085, .07), (.10, .15), (.055, .24), (0, .29)], 8, (0, 0, z+1.28), "aether", "aerial lamp", 0)
    lamp((0, 0, z+.8), "aether", 1.8)
def mine(L):
    footing(L); rig(L); screw(L); z = motor(L); corner_decks(L); winch(L); flag(L)
    if L >= 2: smelter(L)
    if L >= 3: lenses(L); crown(L, z)
