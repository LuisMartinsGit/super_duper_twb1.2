"""The Garrison, 8 x 8 m, on the plan of the Age 0 Barracks it grows out of: the long hall at the back, the three old stones as its door, the walled yard with its gate,
straw men, sparring ring, weapon rack, drum, bench, fire and standard, each in the place it had.
Level 1: one great roof with a clockwork lantern. Level 2: a second storey with a coil engine. Level 3: a gun on a turntable over it all."""
from kit import *
E0 = 3.02; X, YF, YB, YM = 3.62, .74, 3.62, 2.18                             # the Barracks' hall: half its length, front, back, ridge
CRACK = ((-1, 1.55), (1, 1.05))
def door_stones():
    with group("Old stones: doorway"):
        for g, z in CRACK:                                                       # each upright broke where its iron cramp holds it: in one piece it looks like a post
            stone(.70, .64, z+.10, (g*.985, .02, -.10), 41+g, 3*g, "old", chips=4, taper=.95, worn=.055, name="door stone"); stone(.665, .61, 2.76-z, (g*.965, .015, z), 57+2*g, 3*g-4.5, "old", chips=5, taper=.90, worn=.06, name="door stone")
        stone(3.05, .74, .62, (.02, 0, 2.72), 45, .8, "old", chips=6, taper=.93, worn=.07, name="door lintel", ry=-.7); stone(1.62, .70, .14, (0, -.28, -.03), 46, 1, "old", chips=2, name="door step")
    with group("Old stones: footing"):
        for i, (x, y, w, d, rz) in enumerate([(-3.60, .78, .62, .56, 6), (3.60, .78, .62, .56, -8), (3.60, 3.60, .62, .58, 12), (-3.60, 3.60, .64, .58, -5)]): stone(w, d, .40, (x, y, -.10), 11+i, rz, "old", chips=2, worn=.10, name="foot stone")
def hall(L):
    H, E = 1.95, 2.98
    door_stones()
    with group("Hall walls"):
        room(2*X-.50, YB-YF-.50, 2.9, (0, YM, .02), "dstone", "wall core", .22, "stone2", .02); sk = []
        for g in (-1, 1): a, b = ((-X, YF), (-1.22, YF)) if g < 0 else ((1.22, YF), (X, YF)); courses(a, b, 0, H, 3, 1.0, .34, "ashlar", seed=5+g)
        courses((-X, YB), (-X, YF), 0, H, 3, 1.0, .34, "ashlar", seed=9); courses((X, YF), (X, YB), 0, H, 3, 1.0, .34, "ashlar", seed=10); courses((X, YB), (-X, YB), 0, H, 3, 1.05, .34, "ashlar", seed=11)
        frame4(2*X-.12, YB-YF-.12, .10, (0, YM, H), "stone2"); room(2*X-.26, YB-YF-.26, E-H-.10, (0, YM, H+.10))
    with group("Hall posts"):
        for x, y in [(-X-.02, YF-.06), (-1.62, YF-.10), (1.62, YF-.10), (X+.02, YF-.06), (-X-.02, YB+.02), (X+.02, YB+.02), (0, YB+.05), (-X-.05, YM), (X+.05, YM)]: post((x, y, 0), E-.04, .125 if abs(x) > 3 or y > 3 else .135)
    with group("Bands"):
        for g in (-1, 1): a, b = ((-X+.12, YF), (-1.74, YF)) if g < 0 else ((1.74, YF), (X-.12, YF)); band(a, b, 2.03, .20, .075, 1)
        for x, s in ((-X, 1), (X, -1)): [band(*(((x, y1), (x, y0)) if s > 0 else ((x, y0), (x, y1))), 2.03, .20, .075, 0) for y0, y1 in ((YF+.10, YM-.14), (YM+.14, YB-.12))]
        [band((x1, YB), (x0, YB), 2.03, .20, .075, 1) for x0, x1 in ((-X+.12, -.14), (.14, X-.12))]
    lit = "warm" if L < 3 else "aetherm"
    with group("Windows"):
        for x in (-3.02, -2.22, 2.22, 3.02): lattice((x, YF+.13, 2.42), 0, .46, .38, lit)
        for y in (YF+.74, YB-.68): lattice((-X+.13, y, 2.42), -90, .52, .38, lit); lattice((X-.13, y, 2.42), 90, .52, .38, lit)
        for x in (-2.5, -1.2, 1.2, 2.5): lattice((x, YB-.13, 2.42), 180, .52, .38, "dark" if abs(x) < 2 else lit)
    with group("Eaves"):
        [brackets(a, b, 2.80, n, .26, .13, -.08) for a, b, n in (((-X, YF), (-1.6, YF), 4), ((1.6, YF), (X, YF), 4), ((-X, YB), (-X, YF), 5), ((X, YF), (X, YB), 5), ((X, YB), (-X, YB), 10))]
    with group("Hall roof"): hip_roof((0, YM), 3.96, 1.79, 2.30, .001, E+.04, 4.74, .58)
def gatehouse(L):
    """A steep gable over the old stones, and the Garrison's sign on it."""
    y0 = -.50
    with group("Gatehouse roof"): gable_roof(at((0, y0, 0)), 1.62, 2.45, 3.40, 4.62, .52, own=(0, 1))
    with group("Gatehouse"):
        [post((g*1.50, y0+.24, 0), 3.36, .12, band=.86) for g in (-1, 1)]; [bar((g*1.50, y0+.24, 3.33), (g*1.50, YF, 3.33), .14, .16, "red", "roof beam") for g in (-1, 1)]
    with group("Garrison sign"):
        T = at((0, y0+.12, 3.86), 0, 90)
        for g in (-1, 1): spear((g*.62, y0+.03, 3.20), (-g*.50, y0-.03, 4.42), .036, .42, "gold")
        disc(T, .47, .36, .10, "brass", 14, .085, name="sign gear"); shield(T @ Tm((0, 0, .06)), .37)
    with group("Doorway"):
        box(1.46, .10, 2.74, (0, .22, .02), "dark", "dark hall")
        for g in (-1, 1):
            box(.62, .10, 2.62, (g*.325, .06, .08), "red", "door leaf"); [box(.60, .05, .13, (g*.325, -.005, z), "gold", "door strap") for z in (.26, 2.38)]
            for i in (0, 1):
                for z in (.62, .95, 1.98): lathe([(.055, 0), (.042, .035), (0, .05)], 6, m="gold", T=at((g*(.18+.28*i), .01, z), rx=90), name="door stud", smooth=0)
        with moving("spin", (0, 0, 1.46), (0, -1, 0), 14.): gear(at((0, -.03, 1.46), rx=90), .36, 13, .08, "brass", 5, .30)
        lathe([(.115, 0), (.10, .05), (0, .06)], 10, m="aether", T=at((0, -.12, 1.46), rx=90), name="lock light", smooth=0)
    with group("Door seal"): seal((.02, -.385, 3.03), .235)
    with group("Stone cramps"): [staple((g*.98, -.29, z), 0, .62) for g, z in CRACK]; [staple((g*1.22, -.34, 2.74), 0, .55) for g in (-1, 1)]
    with group("Door lanterns"): [lantern((g*1.50, y0+.02, 3.06), .42, .115, .9) for g in (-1, 1)]
def lantern_roof(L):
    """Where the Barracks' smoke went out: level 1 a clockwork lantern."""
    z = 4.62
    with group("Roof lantern"):
        frus(1.25, 1.10, 1.05, .92, .34, (0, YM, z), "dkiron", "lantern seat"); disc(at((0, YM, z+.38)), .60, .44, .10, "brass", 18, .085, name="ring gear"); cyl(.44, .52, (0, YM, z+.36), "aetherl", 12, "lantern glass"); [bar(pc((0, YM), 30+60*i, .47, z+.36), pc((0, YM), 30+60*i, .47, z+.90), .075, None, "dkiron", "lantern bar") for i in range(6)]
        cone_roof((0, YM), .74, z+.90, .10, z+1.42, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); finial((0, YM, z+1.38), .95)
    lamp((0, YM, z+.62), "aether", .8)
def yard_wall(L):
    """Where the Barracks had stakes: a low battlement of dressed stone."""
    with group("Yard walls"):
        s = [((-3.84, .34), (-3.84, -3.50)), ((-3.50, -3.84), (-1.46, -3.84)), ((1.46, -3.84), (3.50, -3.84)), ((3.84, -3.50), (3.84, .34))]
        for i, (a, b) in enumerate(s): courses(a, b, 0, .62, 1, 1.0, .32, "ashlar", seed=30+i, wild=.012); o, d, n, q, rz = along(a, b); c = o + d*q/2 - n*.16; box(q, .38, .07, (c[0], c[1], .62), "wstone", "wall coping", rz)
        for i, (a, b) in enumerate(s): battlement(a, b, .69, 3 if i in (0, 3) else 2, .84 if i in (0, 3) else .70, .32, .28, -.02)
        for x in (-3.70, 3.70): pier((x, -3.70, 0), 1.06, .46); lathe([(.16, 0), (.16, .06), (.10, .10)], 8, (x, -3.70, 1.25), "dkiron", "lamp foot", 0); lathe([(0, 0), (.10, .06), (.13, .16), (.07, .30), (0, .36)], 8, (x, -3.70, 1.33), "aether" if L > 1 else "warmh", "pier lamp", 0)
def yard_gate(L):
    """Two piers and a riveted girder where the Barracks' gate posts stood, the two banners under it."""
    with group("Yard gate"), place(at((0, .055, 0))):
        for g in (-1, 1): pier((g*1.18, -3.72, 0), 2.32, .48, rows=3); box(.56, .07, .42, (g*1.18, -3.99, 1.16), "player", "gate plate"); box(.60, .05, .07, (g*1.18, -3.98, 1.09), "gold", "plate line"); box(.60, .05, .07, (g*1.18, -3.98, 1.58), "gold", "plate line")
        toothed_beam((-1.30, -3.72, 2.54), (1.30, -3.72, 2.54), .30, .24)
        for g in (-1, 1): box(.30, .34, .52, (g*1.18, -3.72, 2.50), "dkiron", "girder shoe"); lathe([(.17, 0), (.17, .06), (.10, .10)], 8, (g*1.18, -3.72, 3.02), "gold", "lamp foot", 0); lathe([(0, 0), (.10, .06), (.13, .16), (.07, .30), (0, .36)], 8, (g*1.18, -3.72, 3.10), "aether" if L > 1 else "warmh", "gate lamp", 0)
        with moving("spin", (0, -3.88, 2.70), (0, -1, 0), 18.): gear(at((0, -3.88, 2.70), rx=90), .44, 14, .10, "brass", 5, .28)
        lathe([(.12, 0), (.10, .05), (0, .07)], 10, m="aether", T=at((0, -3.98, 2.70), rx=90), name="gate light", smooth=0)
        for g in (-1, 1): banner((g*.56, -3.76, 2.44), (1, 0, 0), .66, 1.10)
def drill(L):
    """The Barracks' straw men, now machines, and the sparring ring, now a turntable."""
    with group("Sparring machines"):
        for i, (p, rz) in enumerate((((-2.84, -1.10, .03), -24), ((-1.66, -1.56, .03), 10), ((-2.76, -2.52, .03), -40))): automaton(p, rz, i, L, .50 + .06*i, 4.4 + .9*i)
    c = (2.02, -2.02)
    with group("Drill floor"):
        lathe([(1.40, -.02), (1.40, .09), (1.33, .13)], 18, (*c, 0), "stone2", "drill floor", 0); disc(at((*c, .135)), 1.18, .94, .05, "brass", 22, .10, name="floor gear"); lathe([(.92, .12), (.92, .155)], 18, (*c, 0), "steel", "floor plate", 0); disc(at((*c, .17)), .86, .60, .045, "player", 0, n=22, name="floor ring", smooth=0); lathe([(.34, .15), (.34, .22), (.22, .28)], 10, (*c, 0), "dkiron", "post seat", 0)
    with group("Turning post"):
        with moving("spin", (*c, 0), (0, 0, 1), 11. if L < 3 else 8.):
            cyl(.10, 1.52, (*c, .24), "red", 8, "sparring post"); [cyl(.135, .07, (*c, z), "gold", 8, "post ring", smooth=0) for z in (.52, 1.10, 1.66)]; lathe([(.13, 0), (.10, .10), (0, .24)], 8, (*c, 1.74), "gold", "post tip", 0)
            for z, a in ((.92, 20), (1.40, 110)): q = pc(c, a, .70, z); w = pc(c, a+180, .70, z); bar(q, w, .10, None, "red", "sparring arm"); [lathe([(0, -.15), (.12, -.09), (.12, .09), (0, .15)], 8, tuple(e), "hide", "arm pad", 40) for e in (q, w)]
            if L >= 2: shield(frame(pc(c, 20, .78, .92), (0, 0, 1), (C(20), S(20), 0)), .27); shield(frame(pc(c, 200, .78, .92), (0, 0, 1), (-C(20), -S(20), 0)), .27)
def props(L):
    with group("Weapon rack"):
        with place(at((2.98, -.34, 0))):
            [post((g*.70, 0, 0), 1.36, .065, 7, foot=False, band=.9) for g in (-1, 1)]; [bar((-.80, y, z), (.80, y, z), .09, None, "red", "rack bar") for y, z in ((-.02, 1.16), (-.06, .46))]
            [spear((-.52 + .26*i, -.26, .03), (-.52 + .26*i + (.05 if i % 2 else -.04), .10, 1.92 + (.14 if i % 2 else 0))) for i in range(5)]; shield(at((-.30, -.24, .40), 0, 78), .30); shield(at((.42, -.26, .38), 14, 76), .30)
    with group("War drum"): drum((-2.06, -.16, 0), .42, .60, 1.7, 0)
    with group("Armourer's bench"):
        with place(at((-3.10, -.14, 0), 4)):
            box(.95, .55, .10, (0, 0, .62), "steel", "bench top"); [box(.12, .46, .62, (g*.36, 0, 0), "redd", "bench leg") for g in (-1, 1)]; frus(.34, .20, .44, .16, .20, (-.22, 0, .72), "dkiron", "anvil"); bar((.10, -.10, .75), (.38, .06, .75), .07, .05, "bright", "blade")
            with moving("spin", (.14, -.42, .50), (1, 0, 0), 3.4): lathe([(.30, -.06), (.30, .06)], 14, m="stone2", T=at((.14, -.42, .50), 0, 0, 90), name="grindstone", smooth=0); lathe([(.06, -.16), (.06, .16)], 6, m="gold", T=at((.14, -.42, .50), 0, 0, 90), name="grindstone axle", smooth=0)
            [bar((.14+g*.13, -.42, 0), (.14+g*.13, -.42, .52), .07, None, "dkiron", "bench leg") for g in (-1, 1)]
    with group("Yard fire"): brazier((.02, -1.46, .03), 1.0, 1.2 + .2*(L-1)); box(.86, .30, .11, (-.28, -2.26, .26), "stone2", "stone bench", -9); [box(.20, .26, .24, (-.28+g*.28*C(-9), -2.26+g*.28*S(-9), .03), "wstone", "bench foot", -9) for g in (-1, 1)]
    with group("War standard"): block(.42, .42, .36, (3.46, .10, 0), back=True, name="standard foot"); flagpole((3.46, .10, .30), (6.30, 7.0, 7.7)[L-1], -45, .80, 2.05)
def works(L):
    """Machinery on the outside: what drives the turntable, the door and the lantern."""
    with group("Wall works"):
        q = at((-X-.08, 1.46, 1.02), -90, 90)
        with moving("spin", (-X-.08, 1.46, 1.02), (-1, 0, 0), 22.): gear(q, .50, 15, .11, "brass", 5, .24)
        with moving("spin", (-X-.08, 1.46+.665*C(40), 1.02-.665*S(40)), (-1, 0, 0), -22.*8/15): gear(at((-X-.08, 1.46+.70*C(40), 1.02-.70*S(40)), -90, 90), .27, 8, .11, "copper", 0, .34)
        pipe([(-X-.10, 2.86, .02), (-X-.10, 2.86, 1.55), (-X+.10, 2.86, 1.80)], .075, "steel", 8, .9); pipe([(-X-.09, 3.14, .02), (-X-.09, 3.14, 1.30), (-X+.10, 3.14, 1.52)], .055, "copper", 8, .9); valve((-X-.24, 2.86, .86), (-1, 0, 0), .15)
        pipe([(X+.10, 1.30, .02), (X+.10, 1.30, 1.55), (X-.10, 1.30, 1.80)], .075, "steel", 8, .9); gauge((X+.02, 2.86, 1.30), 90, .24, 60); valve((X+.24, 1.30, .86), (1, 0, 0), .15); pipe([(-1.9, YB+.10, .02), (-1.9, YB+.10, 1.5), (-1.9, YB-.1, 1.78)], .075, "steel", 8, .9); pipe([(1.9, YB+.10, .02), (1.9, YB+.10, 1.5), (1.9, YB-.1, 1.78)], .075, "copper", 8, .9)
    with group("Hall banners"): [banner((x, YF-.12, 2.00), (1, 0, 0), .58, 1.45) for x in (-2.62, 2.62)]
    up = unit(V(0, 1.79, 4.74-E0)); m = V(-2.31, YM-1.79*.60, E0 + (4.74-E0)*.40)
    with group("Roof works"): roof_works(slope(m, (1, 0, 0), up), .92, .66, turn=8.)
    with group("Vents"):
        for i, x in enumerate((2.72, 3.08)): stack((x, YM+.62, 3.9), (1.45, 2.30, 2.75)[L-1] - .34*i, .115 if i == 0 else .10, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2)
        if L == 1: run([(2.72, YM+.62, 4.86), (1.6, YM+.20, 4.86), (.62, YM+.05, 4.86)], .075, "steel", .22); valve((1.72, YM-.02, 5.02), (0, 0, 1), .14)
def storey(L):
    """Level 2: a second storey, and the engine that turns everything below."""
    a, b, z0, z1 = 2.06, 1.06, 4.02, 5.20
    with group("Upper storey"):
        room(2*a, 2*b, z1-z0, (0, YM, z0), floor="dkiron", fz=z1-z0-.42); frame4(2*a+.16, 2*b+.16, .12, (0, YM, 4.24), "stone2")
        for x in (-a, -a/3, a/3, a):
            for y in (YM-b, YM+b): post((x, y-.02 if y < YM else y+.02, 4.30), .92, .085, 8, foot=False, band=.82)
        [post((x, YM, 4.30), .92, .085, 8, foot=False, band=.82) for x in (-a-.02, a+.02)]
        for i in range(3): x = -a + 2*a*(i+.5)/3; lattice((x, YM-b, 4.52), 0, .72, .46, "aetherl", 3); lattice((x, YM+b, 4.52), 180, .72, .46, "aetherl" if i != 1 else "dark", 3)
        for x, rz in ((-a, -90), (a, 90)): [lattice((x, YM+g*b/2, 4.52), rz, .56, .46, "aetherl", 2) for g in (-1, 1)]
        [band(p, q, 4.36, .13, .06, 0) for p, q in (((-a+.1, YM-b-.05), (a-.1, YM-b-.05)), ((-a-.05, YM+b-.1), (-a-.05, YM-b+.1)), ((a+.05, YM-b+.1), (a+.05, YM+b-.1)))]
    with group("Upper roof"): hip_roof((0, YM), a+.46, b+.46, 1.30, .001, z1+.04, 6.16, .55)
    if L == 2:
        with group("Coil engine"):
            zc = 6.02; h = .74; frus(1.35, 1.15, 1.15, 1.0, .26, (0, YM, zc), "dkiron", "engine seat"); disc(at((0, YM, zc+.32)), .66, .48, .10, "brass", 20, .085, name="ring gear"); cyl(.36, h, (0, YM, zc+.30), "aetherl", 12, "engine core"); coil((0, YM), .43, zc+.36, zc+.30+h-.04, 4, .078, seg=16); [piston(tuple(pc((0, YM), 45+90*i, .60, zc+.28)), h+.06, .062, 8) for i in range(4)]; lathe([(.74, 0), (.74, .08), (.60, .12)], 16, (0, YM, zc+.30+h), "dkiron", "engine plate", 0); zt = zc+.42+h; cone_roof((0, YM), .86, zt, .10, zt+.42, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); finial((0, YM, zt+.38), .6)
            lamp((0, YM, zc+.8), "aether", 1.6)
        with group("Engine mains"):
            for g in (-1, 1): run([(g*.62, YM-.34, zc+.62), (g*2.30, YM-.34, zc+.62), (g*2.78, YM-.34, zc+.30), (g*2.78, YM-.34, 3.86)], .085, "steel", .26); valve((g*1.60, YM-.34, zc+.82), (0, 0, 1), .15)
    with group("Aether tanks"): [tank((g*x, YF-.32, .02), .74, .17) for g in (-1, 1) for x in (3.18,)]; [tank((x, YM+.2*0 + y, 3.62 + .0), .52, .15) for x, y in ()]
def turret(L):
    """Level 3: the Garrison shoots. A gun turret as wide as the roof carries, and an engine at each end of the hall to work it."""
    z = 5.90; c = (0, YM)
    with group("Turntable"):
        frus(2.30, 1.86, 1.96, 1.70, .34, (0, YM, z), "dkiron", "turret seat"); lathe([(1.02, 0), (1.02, .30), (.96, .36)], 20, (0, YM, z+.30), "wstone", "turntable", 0); disc(at((0, YM, z+.74)), 1.06, .80, .15, "brass", 28, .10, name="toothed ring"); [box(.34, .30, .34, tuple(pc(c, a, .98, z+.36)), "dkiron", "ring clamp", a) for a in (45, 135, 225, 315)]
    with group("Gun turret"):
        with moving("rock", (0, YM, z), (0, 0, 1), 12., .60):
            q = z+.82; lathe([(.90, 0), (.90, .74), (.98, .82)], 10, (0, YM, q), "steel", "turret wall", 0); [lathe([(r, e), (r, e+.07)], 10, (0, YM, q), "gold", "turret hoop", 0) for r, e in ((.945, .04), (.955, .66))]; a0 = 266.
            for i in range(10):
                a = i*36+18.
                if abs((a - a0 + 180) % 360 - 180) > 30: p = pc(c, a, .865, q+.30); box(.30, .06, .20, tuple(p), "aetherm", "vision slit", a+90)
            armour_dome(c, 1.0, q+.86, .66, 10, 8., own=(1, 3, 5, 7, 9)); lathe([(.27, 0), (.27, .10), (.18, .17)], 10, (0, YM, q+1.48), "gold", "crown plate", 0); aerial((0, YM, q+1.58), .40, 1)
            d = unit(V(C(a0), S(a0), .05)); s = unit(np.cross(V(0, 0, 1), d)); o = V(0, YM, q+.42); G = lambda x, y=0, e=0: o + d*x + s*y + V(0, 0, e)
            bar(G(.70), G(1.12), .74, .50, "dkiron", "gun housing"); bar(G(1.10), G(1.19), .84, .60, "gold", "housing lip")
            for y in (-.21, .21): tube([G(1.14, y), G(1.42, y)], .165, "copper", 8, "gun breech", 0); tube([G(1.40, y), G(2.24, y)], .115, "steel", 8, "gun barrel"); [tube([G(x, y), G(x+.09, y)], .165, "copper", 8, "gun coil", 0) for x in (1.54, 1.76)]; tube([G(2.12, y), G(2.28, y)], .16, "gold", 8, "muzzle", 0); tube([G(2.275, y), G(2.295, y)], .10, "aether", 8, "gun mouth", 0)
    lamp((0, YM-1.0, z+1.2), "aether", 1.3)
    with group("Side engines"):
        for g in (-1, 1):
            x = g*3.06; zc = 4.00; cyl(.50, .50, (x, YM, 3.60), "dkiron", 12, "engine seat", smooth=0); cyl(.29, .86, (x, YM, zc+.06), "aetherl", 12, "engine core"); coil((x, YM), .355, zc+.12, zc+.88, 5, .068, seg=14); [piston(tuple(pc((x, YM), 45+90*i, .47, zc+.06)), .90, .050, 7) for i in range(4)]; lathe([(.56, 0), (.56, .08), (.44, .12)], 14, (x, YM, zc+.92), "dkiron", "engine plate", 0); cone_roof((x, YM), .54, zc+1.04, .07, zc+1.38, 10, 0, own=(0, 2, 4, 6, 8), pitch=.26); aerial((x, YM, zc+1.33), .30, 1); lamp((x, YM-.5, zc+.5), "aether", 1.0)
        for g in (-1, 1): run([(g*2.72, YM-.62, 3.70), (g*2.72, YM-.62, 5.86), (g*1.02, YM-.62, 6.22)], .080, "steel", .24)
def garrison(L):
    foundation(3.98, 3.98, 3.3, 5, .0)
    with group("Yard ground"): yard(-3.80, -3.80, 3.80, YF, .04, 9, 5); pave(-.72, -3.92, .72, -.62, 2, 5, -.02, .085, 4)
    hall(L); gatehouse(L); yard_wall(L); yard_gate(L); drill(L); props(L); works(L)
    if L == 1: lantern_roof(L)
    if L >= 2: storey(L)
    if L >= 3: turret(L)
