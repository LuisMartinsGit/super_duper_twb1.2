"""The Siege Yard, 8 x 8 m: the works at the back right, the great-wheel hoist at the back left, the engines on a paved causeway before them.
Level 1: the armoured ram under the hoist. Level 2: trip hammer, flywheel, a taller hoist with its own motor. Level 3: the great trebuchet, the tallest hoist, the furnace at full blast."""
from parts import *
X0, X1, Y0, Y1, H, E = -.30, 3.56, 1.05, 3.52, 2.42, 2.78; cy = (Y0+Y1)/2; cx = (X0+X1)/2            # the works
def works(L):
    with group("Works walls"):
        room(X1-X0-.7, Y1-Y0-.7, 2.6, ((X0+X1)/2, (Y0+Y1)/2+.1, .02), "dstone", "wall core", .20, "stone2", .02); M = arcade((X0, Y0), (X1, Y0), 0, H, 2, 1.36, 1.24, .34, rows=2, back=None, r2=.24)
        courses((X1, Y0), (X1, Y1), 0, H, 3, 1.1, .32, "ashlar", 101); courses((X1, Y1), (X0, Y1), 0, H, 3, 1.05, .32, "ashlar", 102); courses((X0, Y1), (X0, Y0), 0, H, 3, 1.1, .32, "ashlar", 103)
        frame4(X1-X0+.10, Y1-Y0+.10, .10, (cx, cy, H)); room(X1-X0-.04, Y1-Y0-.04, E-H-.06, (cx, cy, H+.10))
    with group("Works posts"): [post((x, y, 0), E-.04, .125) for x, y in ((X0-.02, Y0-.06), ((X0+X1)/2, Y0-.10), (X1+.02, Y0-.06), (X0-.02, Y1+.02), (X1+.02, Y1+.02), (X1+.05, cy), (X0-.05, cy))]
    with group("Bands"):
        band((X0+.14, Y0), (cx-.14, Y0), H+.13, .20, .075, 1, .05); band((cx+.14, Y0), (X1-.14, Y0), H+.13, .20, .075, 1, .05)
        for a, b in (((X0, Y1-.12), (X0, cy+.16)), ((X0, cy-.16), (X0, Y0+.12)), ((X1, Y0+.12), (X1, cy-.16)), ((X1, cy+.16), (X1, Y1-.12)), ((X1-.12, Y1), (X0+.12, Y1))): band(a, b, H+.13, .20, .075, 0, .05)
    with group("Furnace"):
        x = M[0][0]; box(1.50, .08, 2.2, (x, Y0+.62, 0), "dark", "furnace room"); lathe([(.62, 0), (.62, .85), (.40, 1.30), (.30, 2.0)], 10, (x, Y0+.62, 0), "dkiron", "furnace", 0); [lathe([(r, z), (r, z+.08)], 10, (x, Y0+.62, 0), "gold", "furnace hoop", 0) for r, z in ((.655, .10), (.655, .76))]; box(.52, .06, .42, (x, Y0+.05, .22), "forge", "furnace mouth"); [box(.07, .10, .56, (x+g*.29, Y0+.02, .16), "steel", "mouth frame") for g in (-1, 1)]; box(.65, .10, .08, (x, Y0+.02, .66), "steel", "mouth frame"); box(.65, .10, .08, (x, Y0+.02, .14), "steel", "mouth frame"); lamp((x, Y0-.35, .55), "fire", 1.3 + .3*L)
    with group("Works doors"):
        x = M[1][0]; box(1.50, .08, 2.2, (x, Y0+.34, 0), "dark", "dark works")
        for g in (-1, 1): box(.66, .10, 1.98, (x+g*.34, Y0+.20, .05), "red", "door leaf"); [box(.64, .05, .13, (x+g*.34, Y0+.13, z), "gold", "door strap") for z in (.28, 1.50)]; [lathe([(.05, 0), (.04, .035), (0, .05)], 6, m="gold", T=at((x+g*(.19+.30*i), Y0+.14, z), rx=90), name="door stud", smooth=0) for i in (0, 1) for z in (.62, 1.24)]
        with moving("spin", (x, Y0+.08, .92), (0, -1, 0), 14.): gear(at((x, Y0+.08, .92), rx=90), .32, 13, .09, "brass", 5, .30)
        lathe([(.11, 0), (.09, .05), (0, .06)], 10, m="aether", T=at((x, Y0, .92), rx=90), name="lock light", smooth=0); [lantern((x+g*.80, Y0-.14, 2.28), .40, .11, .9) for g in (-1, 1)]
    with group("Works side"):
        for y, z, R, n, t in ((1.86, 1.02, .48, 15, 16.), (1.86+.66*C(38), 1.02-.66*S(38), .26, 8, -16*8/15.)):
            with moving("spin", (X0-.10, y, z), (-1, 0, 0), t): gear(at((X0-.10, y, z), -90, 90), R, n, .11, "brass" if R > .3 else "copper", 5 if R > .3 else 0, .26)
        run([(X1+.10, 1.62, .02), (X1+.10, 1.62, 1.72), (X1-.1, 1.62, 1.72)], .08); run([(X1+.10, 1.94, .02), (X1+.10, 1.94, 1.36), (X1-.1, 1.94, 1.36)], .06, "copper"); valve((X1+.26, 1.62, .92), (1, 0, 0), .15); gauge((X1+.02, 3.02, 1.30), 90, .24, 60)
def roofs(L):
    """The same roof as its neighbours: black tile, toothed gold eaves; a small gable over the doors carries the sign."""
    a, b = (X1-X0)/2+.35, (Y1-Y0)/2+.35; x = X0 + (X1-X0)*.75
    with group("Eaves"): brackets((X0, Y0), (X1, Y0), 2.60, 6, .24, .13, -.02); brackets((X1, Y1), (X0, Y1), 2.60, 6, .22, .13, -.02); brackets((X0, Y1), (X0, Y0), 2.60, 4, .22, .13, -.02); brackets((X1, Y0), (X1, Y1), 2.60, 4, .22, .13, -.02)
    with group("Works roof"): hip_roof((cx, cy), a, b, a-1.42, .001, E+.04, E+1.52, .56, own=(3,))
    with group("Sign gable"): gable_roof(at((x, Y0-.58, 0)), 1.02, 1.75, E+.10, E+1.14, .5, inset=.14, own=(0, 1), wall="cream"); hammers(at((x, Y0-.50, E+.47), 0, 90), .34); [bar((x+g*.90, Y0-.44, E+.06), (x+g*.90, Y0+.3, E+.06), .12, .14, "red", "roof beam") for g in (-1, 1)]
    with group("Forge chimney"): chimney(X1-.55, Y1-.52, 3.0, (4.55, 5.25, 5.75)[L-1], .64, L)
    if L >= 2:
        p, q, z0, z1 = 1.24, .72, 3.55, (4.72, 4.90)[L-2]; X = cx-.42; glow = "aetherl"
        with group("Pattern loft"):
            room(2*p, 2*q, z1-z0, (X, cy, z0), floor="dkiron", fz=z1-z0-.42); frame4(2*p+.14, 2*q+.14, .12, (X, cy, 3.80)); [post((X+g*x_, cy+s_*q, 3.88), z1-3.92, .085, 8, foot=False, band=.82) for g, x_ in ((-1, p), (0, 0), (1, p)) for s_ in (-1, 1)]
            for g in (-1, 1): [lattice((X+g*p/2, cy+s_*q, 4.06), 0 if s_ < 0 else 180, .72, .44, glow, 3) for s_ in (-1, 1)]; lattice((X+g*p, cy, 4.06), 90*g, .72, .44, glow, 3)
            c = [(X-p, cy-q), (X+p, cy-q), (X+p, cy+q), (X-p, cy+q)]; [band(c[i], c[(i+1) % 4], 3.90, .13, .06, 0, .05) for i in range(4)]
        with group("Loft roof"): hip_roof((X, cy), p+.42, q+.42, p-.45, .001, z1+.02, z1+.92, .55, own=(3,))
        engine(L, X, z1+.62)
def engine(L, x, z):
    """Level 2: the engine that lifts the hammer; level 3: a bigger one, and its mains to the furnace."""
    h = .62 if L == 2 else .98; R = 1. if L == 2 else 1.18
    with group("Coil engine"):
        frus(1.20*R, 1.05*R, 1.0*R, .92*R, .30, (x, cy, z), "dkiron", "engine seat"); zc = z+.30; cyl(.32*R, h, (x, cy, zc), "aetherl", 12, "engine core"); coil((x, cy), .39*R, zc+.03, zc+h-.03, 4 if L == 2 else 6, .072, seg=16); [piston(tuple(pc((x, cy), 45+90*i, .54*R, zc-.04)), h+.06, .056, 8) for i in range(4)]; lathe([(.66*R, 0), (.66*R, .08), (.52*R, .12)], 16, (x, cy, zc+h), "dkiron", "engine plate", 0); disc(at((x, cy, zc+h+.18)), .54*R, .38*R, .10, "brass", 18, .085, name="ring gear"); cone_roof((x, cy), .52*R, zc+h+.24, .08, zc+h+.58, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); (aerial((x, cy, zc+h+.52), .36, 1) if L > 2 else finial((x, cy, zc+h+.54), .55)); lamp((x, cy-.6, zc+.5), "aether", 1.3)
        if L > 2: run([(x+.30, cy-.10, zc+h*.5), (X1-.98, cy-.10, zc+h*.5), (X1-.98, cy-.10, 4.0)], .08, "steel", .24); valve((x+1.05, cy-.10, zc+h*.5+.19), (0, 0, 1), .14); [stack((X0+.42+.30*i, Y1-.42, 3.1), 1.55-.30*i, .105 - .012*i, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2) for i in (0, 1)]
def hammer(L):
    """Level 2: a trip hammer that its flywheel lifts, before the furnace."""
    with group("Trip hammer"):
        with place(at((.62, -.14, 0), 0)):
            block(.72, .60, .42, (-.52, 0, 0), 0, "wstone", .05, "anvil stone", back=True); frus(.42, .34, .34, .26, .22, (-.52, 0, .42), "steel", "anvil"); box(.20, .14, .05, (-.52, 0, .64), "forge", "hot iron")
            for g in (-1, 1): bar((.36, g*.26, 0), (.36, g*.26, 1.30), .16, .17, "red", "hammer post"); box(.26, .24, .14, (.36, g*.26, 0), "dkiron", "post shoe"); lathe([(.12, -.06), (.12, .06)], 8, m="gold", T=at((.36, g*.36, 1.12), rx=90), name="axle box", smooth=0)
            with moving("rock", (.36, 0, 1.12), (0, 1, 0), 1.9, .17): bar((-.70, 0, 1.12), (1.02, 0, 1.12), .17, .20, "red", "hammer beam"); [bar((x-.05, 0, 1.12), (x+.05, 0, 1.12), .22, .25, "gold", "beam hoop") for x in (-.30, .80)]; frus(.30, .30, .36, .36, .46, (-.56, 0, .72), "dkiron", "hammer head"); box(.40, .40, .10, (-.56, 0, 1.0), "gold", "head line")
    with group("Flywheel"):
        q = (1.72, .20, 1.10); [bar((q[0]+g*.26, q[1], 0), (q[0]+g*.10, q[1], q[2]), .13, .15, "dkiron", "wheel stand", (0, 1, 0)) for g in (-1, 1)] if False else [bar((q[0]+g*.42, q[1]+.16, 0), (q[0], q[1]+.16, q[2]), .12, .13, "dkiron", "wheel stand", (0, 1, 0)) for g in (-1, 1)]
        with moving("spin", q, (0, -1, 0), 5.2): T = at(q, rx=90); disc(T, .92, .74, .15, "brass", 26, .09, name="flywheel"); [box(1.52, .10, .09, (0, 0, -.045), "red", "wheel spoke", T=T @ Rz(a)) for a in (0, 60, 120)]; lathe([(.19, -.14), (.19, .14), (.11, .20)], 10, m="gold", T=T, name="wheel hub", smooth=0)
        bar((1.02, .02, 1.10), (1.72, .02, 1.10), .10, None, "dkiron", "crank")
def tracks(L):
    with group("Yard ground"): yard(-3.82, -3.82, 3.82, Y0, .04, 9, 17); yard(-3.82, Y0, X0, 3.80, .04, 4, 18)
    with group("Causeway"): pave(-2.62, -3.96, -.68, .92, 2, 5, -.03, .10, 23, "ashlar")
    with group("Paving"): pave(2.02-.86, .30, 2.02+1.20, Y0-.02, 3, 1, .0, .11, 21)
def yard_wall(L):
    with group("Yard walls"):
        s = [((-3.84, 3.60), (-3.84, -3.50)), ((.30, -3.84), (3.50, -3.84)), ((3.84, -3.50), (3.84, .55))]
        for i, (a, b) in enumerate(s): courses(a, b, 0, .56, 1, 1.05, .30, "ashlar", 110+i, wild=.012); o, d, n, q, rz = along(a, b); c = o + d*q/2 - n*.15; box(q, .38, .09, (c[0], c[1], .56), "wstone", "wall coping", rz)
        for x, y in ((3.70, -3.70), (-3.70, 3.66)): pier((x, y, 0), .96, .46); lathe([(.16, 0), (.16, .06), (.10, .10)], 8, (x, y, 1.15), "dkiron", "lamp foot", 0); lathe([(0, 0), (.10, .06), (.13, .16), (.07, .30), (0, .36)], 8, (x, y, 1.23), "aether" if L > 1 else "warmh", "pier lamp", 0)
    with group("Yard gate"), place(at((0, .06, 0))):
        for x in (-3.42, .12): pier((x, -3.70, 0), (1.9, 2.1, 2.3)[L-1], .54, rows=3); z = (1.9, 2.1, 2.3)[L-1]; box(.62, .07, .52, (x, -3.99, .95), "player", "gate plate"); [box(.66, .05, .07, (x, -3.98, q), "gold", "plate line") for q in (.88, 1.47)]; box(.40, .40, .16, (x, -3.70, z+.19), "dkiron", "lamp seat"); lathe([(0, 0), (.13, .08), (.17, .20), (.09, .38), (0, .46)], 8, (x, -3.70, z+.35), "aether" if L > 1 else "warmh", "gate lamp", 0)
        T = at((.12, -3.99, 1.21), 0, 90); gear(T, .19, 9, .06, "gold", 0, .34); gear(at((-3.42, -3.99, 1.21), 0, 90), .19, 9, .06, "gold", 0, .34)
def stores(L):
    with group("Shot store"): shots((3.10, .06, .02), .185, 3 if L < 3 else 3, "steel", 6)
    with group("Aether tanks"): [tank((3.46, y, .02), .78, .20) for y in ((-.86, -1.46) if L < 3 else (-.86,))]
    if L < 3:
        with group("Engine parts"):
            with place(at((2.05, -2.05, .02), 12)):
                block(2.1, 1.42, .16, (0, 0, 0), 0, "wstone", .04, "assembly floor", back=True)
                for y in (-.44, .44): bar((-.98, y, .28), (.98, y, .28), .17, .20, "red", "frame beam"); [box(.24, .26, .24, (x, y, .16), "dkiron", "frame shoe") for x in (-.90, .90)]
                [bar((x, -.52, .30), (x, .52, .30), .14, .16, "red", "frame beam") for x in (-.62, .62)]; frus(.60, .60, .70, .70, .52, (-.10, 0, .30), "steel", "engine block"); box(.66, .66, .08, (-.10, 0, .82), "dkiron", "block lid"); [bar((-.10+a*.36, -.41, .84), (-.10+a*.36, .41, .84), .09, None, "gold", "block line") for a in (-1, 1)]; [bar((-.51, b*.36, .84), (.31, b*.36, .84), .09, None, "gold", "block line") for b in (-1, 1)]; lathe([(.16, 0), (.16, .10), (.08, .16)], 8, (-.10, 0, .90), "brass", "block valve", 0); gear(at((-.10, -.40, .56), rx=90), .30, 12, .10, "brass", 5, .3)
                if L == 2: [bar((-.10+g*.52, 0, .30), (-.10+g*.10, 0, 1.95), .13, .15, "red", "engine leg", (0, 1, 0)) for g in (-1, 1)]; cyl(.10, .56, (-.10, -.28, 1.95), "gold", 8, "axle", T=None) if False else lathe([(.13, -.30), (.13, .30)], 8, m="gold", T=at((-.10, 0, 1.92), rx=90), name="axle", smooth=0)
            cart_wheel((3.40, -2.55, .46), .46, .13, 1); cart_wheel((3.30, -3.10, .40), .40, .13, 1)
    with group("Tool rack"):
        with place(at((-3.52, .10, 0), 90)): [bar((g*.60, 0, 0), (g*.60, 0, 1.10), .09, None, "dkiron", "rack post") for g in (-1, 1)]; bar((-.70, 0, 1.06), (.70, 0, 1.06), .10, None, "red", "rack bar"); [(bar((x, -.08, .20), (x, -.02, 1.18), .055, None, "dkiron", "tool"), box(.24, .12, .13, (x, -.03, 1.14), "gold" if i % 2 else "steel", "tool head")) for i, x in enumerate((-.38, -.10, .20, .46))]
def siege(L):
    foundation(3.98, 3.98, 3.3, 5, .0); tracks(L); works(L); roofs(L); yard_wall(L); stores(L)
    with group("Battering ram"): ram(at((-1.65, -1.70, .07), 0), L)
    hoist((-1.94, 2.16), (5.2, 6.3, 7.5)[L-1], (1.22, 1.42, 1.62)[L-1], 1.5, (1.62, 1.72, 1.82)[L-1], "plate" if L < 3 else "shot", L > 1, (1.0, 1.35, 1.9)[L-1])
    if L >= 2: hammer(L)
    if L >= 3:
        with group("Trebuchet"): trebuchet(at((2.05, -1.95, .02), -10), 2.9, 5.0)
