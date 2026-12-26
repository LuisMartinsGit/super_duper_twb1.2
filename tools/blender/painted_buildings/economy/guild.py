"""The Guild, 4 x 4 m, round a supplies node: a walled garden. The plants are its ground floor and lie open to the match camera, which looks from the front left: a low kerb in front, garden walls only on the two far sides,
their roofs leaning inward so that the rain runs into the beds (a Roman compluvium), and over the far corner the surveyors' house on red columns and on a glass main that draws the water up through the gap that every version of the node leaves free in its middle.
Level 1: garden, walls and house. Level 2: a glass house on it, mains along the walls and growing lenses. Level 3: an aether sun between mirrors that shines on the beds."""
from goods import *
Q, F, ZD = 1.80, 1.78, 2.30                              # end columns; the walls' faces; the floor of the house
CX = CY = .88; H1 = 1.00; H0 = .74                       # middle of the house, half its eaves, half its room
def garden(L):
    hollow(1.99)
    with group("Garden kerb"):
        e = 1.955
        for i, (a, b) in enumerate((((-1.50, -e), (1.58, -e)), ((-e, 1.58), (-e, -1.50)))):
            courses(a, b, -.03, .25, 1, 1.0, .20, "ashlar", 20+i, wild=.008); o, d, n, q, rz = along(a, b); c = o + d*q/2 - n*.10; box(q, .25, .065, (c[0], c[1], .25), "wstone", "kerb slab", rz)
            for u in (.27, .73): c = o + d*q*u + n*.012; box(.80, .05, .20, (c[0], c[1], .02), "player", "kerb plate", rz); [box(.09, .07, .26, tuple((o + d*(q*u+g*.44) + n*.014)[:2]) + (.0,), "gold", "plate end", rz) for g in (-1, 1)]
    with group("Garden lantern"): block(.50, .50, .32, (-1.735, -1.735, -.03), 0, "wstone", .045, "corner stone", back=True); box(.44, .44, .05, (-1.735, -1.735, .29), "gold", "stone line"); garden_lantern((-1.735, -1.735, .34), .96, "warm" if L < 3 else "aether", .8)
def walls(L):
    """The two garden walls. s: 0 the back, 1 the right one; u runs from the house's corner to the open end."""
    glow = "warm" if L == 1 else "aetherm"
    for s in (0, 1):
        P = (lambda u, o, z: V(-u, F+o, z)) if s == 0 else (lambda u, o, z: V(F+o, -u, z)); rz = 0 if s == 0 else -90; look = V(0, -1, 0) if s == 0 else V(-1, 0, 0); w = lambda u0, u1: (P(u0, 0, 0), P(u1, 0, 0)) if s else (P(u1, 0, 0), P(u0, 0, 0))
        with group(("Back", "Right")[s] + " garden wall"):
            for u0, u1 in ((.14, 1.62), (-1.62, -.14)): courses(*w(u0, u1), -.03, .62, 2, .80, .17, "ashlar", 41+s, wild=.012)
            c = P(.88, .085, .62); box(1.48, .15, 1.24, tuple(c), "cream", "garden wall", rz); c = P(-.88, .085, .62); box(1.48, .15, ZD-.62, tuple(c), "cream", "garden wall", rz)
            for u in (.88, -.88): a, b = w(u-.74, u+.74); bar(a + look*.02 + V(0, 0, .655), b + look*.02 + V(0, 0, .655), .10, .09, "redd", "wall rail")
            moon_window(frame(P(.88, 0, 1.12), (1, 0, 0) if s == 0 else (0, -1, 0), look), .33, glow); lattice(tuple(P(-.80, -.0, .80)), rz, 1.02, .92, glow, 3, .08, .09)
        with group(("Back", "Right")[s] + " garden roof"):                            # leans in over the bed
            e0, e1, t0, t1 = P(.24, -.30, 1.90), P(1.94, -.30, 1.90), P(.24, .13, 2.24), P(1.94, .13, 2.24); E = (e0, e1, t0, t1) if s else (e1, e0, t1, t0); slab([E[0], E[1], E[3], E[2]], "tile", "tile roof", .06); ribs(*E, .44); rack(E[0] + look*.02 + V(0, 0, .03), E[1] + look*.02 + V(0, 0, .03), pitch=.29)
            bar(t0 + V(0, 0, .02) - (t1-t0)*.0, t1 + V(0, 0, .02), .14, .15, "tilep", "roof ridge"); d = unit(t1-t0); bar(t1 - d*.13 + V(0, 0, .02), t1 + V(0, 0, .02), .20, .22, "gold", "ridge cap"); bar(e1 - d*.10 + V(0, 0, .02), e1 + V(0, 0, .02), .17, .17, "gold", "eave shoe")
            for u in (.55, 1.02, 1.49): q = P(u, -.15, 1.76); box(.12, .30, .13, tuple(q), "red", "roof bracket", rz)
def columns(L):
    with group("House columns"): [post((x, y, .0), ZD-.02, .130, 10) for x, y in ((0, Q-.02), (Q-.02, 0), (Q-.02, Q-.02))]
    with group("End columns"):
        for x, y in ((-Q, Q), (Q, -Q)):
            block(.38, .38, .34, (x, y, -.03), 0, "wstone", .04, "corner stone", back=True); box(.33, .33, .05, (x, y, .31), "gold", "stone line"); post((x, y, .36), 2.10, .135, 10, .86, False); lathe([(.19, 0), (.19, .07), (.11, .12)], 8, (x, y, 2.44), "dkiron", "column head", 0)
        x, y = -Q, Q; lathe([(0, 0), (.075, .05), (.10, .14), (.055, .26), (0, .32)] if L > 1 else [(.12, 0), (.10, .06), (.05, .12), (0, .30)], 8, (x, y, 2.53), "aether" if L > 1 else "gold", "column lamp" if L > 1 else "column tip", 0)
def main(L):
    """The glass main in the middle of the plants. Not wider than half a metre: that much is free in every version of the node."""
    with group("Main foot"): lathe([(.52, -.10), (.52, .16), (.46, .22), (.46, .34)], 10, m="ashlar", name="foot stone", smooth=0); lathe([(.49, 0), (.49, .07)], 10, (0, 0, .30), "gold", "foot line", 0)
    with group("Water main"):
        cyl(.245, 1.50, (0, 0, .36), "aetherl", 10, "main glass"); coil((0, 0), .30, .44, 1.78, 5, .058, "gold", 14); [piston(tuple(pc((0, 0), 45+90*i, .395, .36)), 1.54, .062, 8, .6) for i in range(4)]; lathe([(.50, 0), (.50, .10), (.42, .16), (.42, ZD-1.84)], 10, (0, 0, 1.84), "dkiron", "main head", 0); lathe([(.445, 0), (.445, .07)], 10, (0, 0, 2.06), "gold", "head line", 0)
    lamp((0, 0, 1.30), "aether", 1.2 + .25*L)
def sprinkler(p, turn, a0=0., n=2, r=.24):
    """A water wheel's worth of roses under the eave: it turns, and light-blue water falls on the bed."""
    x, y, z = p; cyl(.035, .20, (x, y, z), "dkiron", 6, "rose stem")
    with moving("spin", p, (0, 0, 1), turn):
        gear(at((x, y, z), a0), .125, 7, .075, "gold", 0, .4, name="rose drive")
        for i in range(n): a = a0 + 360*i/n; tube([pc((x, y), a, .06, z-.03), pc((x, y), a, r, z-.055)], .034, "steel", 6, "rose arm", 0); q = pc((x, y), a, r, 0); lathe([(.085, 0), (.085, .035), (.03, .10)], 8, (q[0], q[1], z-.13), "gold", "watering rose", 0); [lathe([(0, -1.*s), (.75*s, -.45*s), (s, .15*s), (.55*s, .95*s), (0, 2.1*s)], 6, (q[0], q[1], z-h), "aether", "water drop", 40) for h, s in ((.34, .062), (.74, .046))]
def water(L):
    """A copper main under each roof's edge, fed from the house."""
    for s in (0, 1):
        P = (lambda u, o, z: V(-u, F+o, z)) if s == 0 else (lambda u, o, z: V(F+o, -u, z))
        with group("Water pipes"): run([P(-.10, -.40, 2.06), P(.34, -.40, 2.06), P(.52, -.40, 1.80), P(1.66, -.40, 1.80)], .058, "steel", .14, 4, "gold", 7); lathe([(0, -.08), (.075, -.03), (.075, .03), (0, .08)], 7, tuple(P(1.68, -.40, 1.80)), "gold", "pipe end", 0)
        with group("Sprinklers"):
            for k, u in enumerate((.86, 1.44) if L == 1 else (.72, 1.44)): sprinkler(tuple(P(u, -.40, 1.58)), (9., -7.)[(k+s) % 2], 20+50*k)
            if L >= 2:                                                                                       # a growing lens between them, looking into the garden
                o = P(1.08, -.44, 1.62); z = unit(V(.10, -.78, -.52) if s == 0 else V(-.78, .10, -.52)); T = frame(o, (1, 0, 0) if s == 0 else (0, 1, 0), z); ring(None, .205, .045, "gold", 14, 5, T, "lens rim"); lathe([(.19, -.03), (.12, .035), (0, .055)], 10, m="aether" if L > 2 else "aetherl", T=T, name="growing lens", smooth=40); lathe([(.19, -.03), (.10, -.11), (0, -.13)], 10, m="dkiron", T=T, name="lens back", smooth=0)
def deck(L):
    """The house stands on this: iron plate with a toothed edge, red beams under it, a red rail along the two sides that look into the garden."""
    a = -.18; b = 1.985; m = (a+b)/2; w = b-a
    with group("House beams"):
        for g in (0, 1): p = (lambda u, z: V(u, 0, z)) if g else (lambda u, z: V(0, u, z)); bar(p(.40, ZD-.13), p(Q, ZD-.13), .19, .23, "red", "floor beam"); [bar(p(u, ZD-.13), p(u+.09, ZD-.13), .25, .28, "gold", "beam hoop") for u in (.50, 1.52)]
    with group("House floor"):
        box(w, w, .11, (m, m, ZD), "dkiron", "floor plate"); rack((a, a-.02, ZD+.08), (b, a-.02, ZD+.08), h=.10, pitch=.27); rack((a-.02, b, ZD+.08), (a-.02, a, ZD+.08), h=.10, pitch=.27)
        z = ZD+.11; f = a+.07
        for x, y in ((f, f), (.88, f), (1.90, f), (f, .88), (f, 1.90)): box(.10, .10, .36, (x, y, z), "red", "rail post"); lathe([(.075, 0), (.075, .04), (0, .11)], 6, (x, y, z+.35), "gold", "rail knob", 0)
        for h in (.16, .31): bar((f, f, z+h), (1.90, f, z+h), .065, None, "red", "hand rail"); bar((f, f, z+h), (f, 1.90, z+h), .065, None, "red", "hand rail")
    with group("Guild shield"): T = frame((-.29, -.29, 2.15), (1, -1, 0), (-1, -1, .28)); shield(T, .34); ring(None, .37, .05, "gold", 16, 5, T, "shield ring")
def room(L):
    z, h = ZD+.11, .98; x0, x1 = CX-H0, CX+H0
    with group("Surveyors' room"):
        box(2*H0, 2*H0, h, (CX, CY, z), "cream", "room wall"); [post((x, y, z), h, .075, 7, .80, False, cap=False) for x in (x0, x1) for y in (x0, x1)]
        for g in (0, 1):
            A, B = ((x0+.06, x0), (x1-.06, x0)) if g == 0 else ((x0, x1-.06), (x0, x0+.06)); band(A, B, z+.03, .17, .05, 0); a, b = V(*A, z+h-.09), V(*B, z+h-.09); bar(a, b, .11, .13, "red", "room beam")
            for u in (.29, .71): p = V(*A, 0)*(1-u) + V(*B, 0)*u; lattice((p[0], p[1], z+.33), 0 if g == 0 else -90, .40, .42, "warm" if L == 1 else "aetherm", 1, .065, .085)
    with group("Survey glass"):                                                                       # the surveyors' telescope at the rail
        o = V(.0, .0, z); lathe([(.12, 0), (.12, .05), (.05, .10), (.05, .50), (.085, .56)], 8, tuple(o), "dkiron", "glass stand", 0)
        with moving("rock", tuple(o), (0, 0, 1), 23., .45): d = unit(V(-1, .10, .50)); c = o + V(0, 0, .68); lathe([(0, -.10), (.09, -.04), (.09, .04), (0, .10)], 8, tuple(c), "gold", "glass joint", 0); tube([c - d*.34, c + d*.26], .078, "gold", 8, "survey glass", 0); tube([c + d*.24, c + d*.56], .108, "dkiron", 8, "survey glass", 0); tube([c + d*.54, c + d*.60], .132, "gold", 8, "glass rim", 0); tube([c + d*.595, c + d*.615], .095, "aether", 8, "glass eye", 0)
    return z+h
def skirt(L, z):
    """The room's own roof, cut off where the next storey stands on it."""
    with group("Room roof"):
        E, R = hip_roof((CX, CY), H1, H1, .56, .56, z+.02, z+.48, .44, ridge=False, pitch=.28, hip=.052)
        for i in (0, 3): j = (i+1) % 4; tile_field(E[i], E[j], R[i], R[j], .33, .67, .05, .86)
        box(1.24, 1.24, .09, (CX, CY, z+.47), "dkiron", "storey sill")
    return z+.56
def gable(L, z):
    """Gabled top with the guild's clockwork in it, the ridge running away from the front."""
    hw, l = .76, 1.36
    with group("Gable roof"): box(1.12, 1.12, .16, (CX, CY, z-.02), "cream", "gable foot"); small_gable((CX, CY), hw, l, z+.13, z+.74, field=(1,) if L == 1 else ())
    with group("Guild clockwork"):
        c = (CX, CY-l/2+.06, z+.36)
        with moving("spin", c, (0, -1, 0), 14.): gear(at(c, rx=90), .215, 10, .08, "gold", 5, .30, name="gable gear", sm="dkiron")
    return z+.79
def glass_house(L, z):
    """Level 2: seedlings under glass, and the mains that carry the water out to the ends of the walls."""
    h = .80; e = .50
    with group("Glass house"):
        box(2*e-.06, 2*e-.06, h, (CX, CY, z), "aetherl", "house glass"); [post((CX+g*e, CY+k*e, z), h, .065, 7, .74, False, cap=False) for g in (-1, 1) for k in (-1, 1)]
        for g in (-1, 1): bar((CX-e, CY+g*e, z+.05), (CX+e, CY+g*e, z+.05), .13, .14, "gold", "house sill"); bar((CX+g*e, CY-e, z+.05), (CX+g*e, CY+e, z+.05), .13, .14, "gold", "house sill"); bar((CX-e, CY+g*e, z+h-.05), (CX+e, CY+g*e, z+h-.05), .12, .13, "red", "house beam"); bar((CX+g*e, CY-e, z+h-.05), (CX+g*e, CY+e, z+h-.05), .12, .13, "red", "house beam"); box(.075, .075, h, (CX, CY+g*e, z), "red", "house bar"); box(.075, .075, h, (CX+g*e, CY, z), "red", "house bar")
    lamp((CX-.2, CY-.2, z+.4), "aether", 1.3)
    with group("Water mains"):
        for g in (0, 1): p = (lambda u, q, o=1.70: V(u, o, q)) if g == 0 else (lambda u, q, o=1.70: V(o, u, q)); pipe([p(CX-e+.02, z+.42, 1.16), p(-.22, z+.38, 1.44), p(-.92, z-.06, 1.66), p(-1.16, 3.05), p(-1.18, 2.20)], .080, "steel", 14, .85, "gold"); valve(tuple(p(-.26, z+.365, 1.455) + V(0, 0, .15)), (0, 0, 1), .14); q = p(-1.18, 2.16); lathe([(.17, 0), (.17, .10), (.12, .16)], 8, tuple(q), "gold", "main collar", 0)
    return z+h
def sun(L, z):
    """Level 3: an aether sun; the mirrors round it throw its light on the beds."""
    c0 = (CX, CY)
    with group("Sun seat"):
        box(1.16, 1.16, .10, (CX, CY, z), "dkiron", "sun plate"); lathe([(.60, 0), (.60, .08), (.42, .14), (.32, .26)], 12, (CX, CY, z+.09), "dkiron", "sun seat", 0); disc(at((CX, CY, z+.19)), .70, .54, .10, "gold", 20, .085, name="sun gear"); coil(c0, .29, z+.22, z+.44, 2, .062, seg=14)
    z += .08; q0 = [(.40, 0), (.68, .12), (.87, .34), (.90, .64)]
    with group("Mirrors"):
        for i in range(6): petal((CX, CY, z+.12), 15+60*i, q0, (.10, .20, .235, .12), "player" if i % 2 else "mirror", t=.05); a = 15+60*i; tube([pc(c0, a, r+.055, z+.12+h) for r, h in q0[:3] + [(.90, .66)]], .034, "gold", 5, "mirror rib", 0)
    c = (CX, CY, z+.78)
    with group("Aether sun"): ball(c, .245, "aetherc", 10, "aether sun"); cyl(.032, .38, (CX, CY, z+.36), "dkiron", 6, "sun stem")
    with group("Sun rings"):
        with moving("spin", c, (.35, .1, .93), 9.): ring(None, .42, .036, "gold", 22, 5, frame(c, (1, 0, 0), (.0, .62, .78)), "sun ring")
        with moving("spin", c, (.3, -.2, .93), -13.): ring(None, .335, .032, "gold", 20, 5, frame(c, (1, 0, 0), (.72, .0, .69)), "sun ring")
    with group("Sun mast"): [tube(spline([pc(c0, a, .84, z+.74), pc(c0, a, .58, z+1.12), V(CX, CY, z+1.22)], 8), .034, "gold", 5, "mast arm", 0) for a in (45, 165, 285)]; lathe([(.09, -.05), (.09, .05), (.04, .09)], 8, (CX, CY, z+1.21), "gold", "mast cap", 0); lathe([(0, 0), (.08, .06), (.095, .13), (.05, .21), (0, .25)], 8, (CX, CY, z+1.26), "aether", "aerial lamp", 0)
    lamp((CX-.3, CY-.3, z+.78), "aether", 2.0)
def flag(L):
    with group("Flag"): flagpole((Q, -Q, 2.50), 1.62, 135, .42, .95)
def guild(L):
    garden(L); walls(L); columns(L); main(L); water(L); deck(L); z = skirt(L, room(L))
    if L >= 2: z = glass_house(L, z)
    if L < 3:
        z = gable(L, z)
        with group("Roof tip"): aerial((CX, CY, z-.02), .30, 1) if L == 2 else finial((CX, CY, z-.02), .62)
    else: sun(L, z)
    flag(L)
