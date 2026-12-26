"""The Market, 6 x 6 m: a trading hall under a great working balance. In one pan supplies, in the other iron, and between them, on the beam's pivot, veilstone: the money both are paid in.
The two clocks on the hall's front show what a lot costs at the moment. Two stalls stand in the open court before it, where the player looks in."""
from goods import *
H, E0 = 2.42, 2.72                                        # wall top, eaves
X, Y0, Y1 = 2.48, .52, 2.58; YM = (Y0+Y1)/2                # the hall
def court():
    foundation(2.99, 2.99, 2.5, 4, -.02)
    with group("Court"):
        pave(-2.96, -2.96, 2.96, .40, 6, 3, -.02, .09, 9, "stone2"); box(5.9, 2.5, .10, (0, 1.70, -.02), "ashlar", "hall floor")
        box(.92, 2.72, .035, (0, -1.12, .075), "pawn", "market carpet"); [box(.08, 2.72, .045, (g*.42, -1.12, .075), "gold", "carpet edge") for g in (-1, 1)]
def hall():
    with group("Hall walls"):
        courses((X, Y1), (-X, Y1), 0, H, 3, 1.1, .32, "ashlar", 41); courses((-X, Y1), (-X, Y0+.55), 0, H, 3, 1.0, .32, "ashlar", 42); courses((X, Y0+.55), (X, Y1), 0, H, 3, 1.0, .32, "ashlar", 43); box(2*X-.5, Y1-Y0-.8, H-.1, (0, YM+.35, .05), "dstone", "wall core"); box(2*X+.06, Y1-Y0+.0, .10, (0, YM+.02, H), "wstone", "string course"); box(2*X-.10, Y1-Y0-.10, E0-H-.04, (0, YM, H+.10), "cream", "upper wall")
        for g in (-1, 1): box(1.62, .06, 1.75, (g*1.56, Y0+.86, .10), "dark", "hall dark")
    with group("Hall columns"): [post((x, y, .06), E0-.10, .165, 11) for x in (-X-.02, -.80, .80, X+.02) for y in (Y0-.02,)]; [post((x, Y1+.04, 0), E0-.04, .135, 10) for x in (-X-.02, 0, X+.02)]
    with group("Front beam"):
        for a, b in ((-X-.1, -.80), (-.80, .80), (.80, X+.1)): bar((a, Y0-.02, H+.02), (b, Y0-.02, H+.02), .24, .24, "red", "front beam")
        for x in (-X-.02, -.80, .80, X+.02): box(.34, .34, .32, (x, Y0-.02, H-.14), "dkiron", "beam shoe")
    with group("Bands"): band((-X, Y1-.12), (-X, Y0+.66), 1.72, .20, .075, 1); band((X, Y0+.66), (X, Y1-.12), 1.72, .20, .075, 1); band((X-.14, Y1), (.16, Y1), 1.72, .20, .075, 1); band((-.16, Y1), (-X+.14, Y1), 1.72, .20, .075, 1)
    with group("Eaves"): brackets((-X, Y0), (X, Y0), E0-.18, 12, .24, .13, .02); brackets((X, Y1), (-X, Y1), E0-.18, 11, .22, .13, -.02); brackets((-X, Y1), (-X, Y0), E0-.18, 5, .22, .13, -.02); brackets((X, Y0), (X, Y1), E0-.18, 5, .22, .13, -.02)
    with group("Hall roof"): hip_roof((0, YM), 2.84, 1.32, 1.56, .001, E0+.06, 4.02, .55)
def vault():
    """Behind the middle columns: the round door of the money chamber."""
    with group("Money chamber"):
        box(1.44, .10, 2.10, (0, Y0+.60, .06), "dkiron", "chamber front"); T = at((0, Y0+.50, 1.12), 0, 90)
        with moving("rock", (0, Y0+.42, 1.12), (0, -1, 0), 19., .8): disc(T, .56, .40, .12, "gold", 18, .085, name="chamber gear"); lathe([(.41, -.02), (.41, .08), (.30, .12), (.30, .07), (.16, .07), (.16, .15), (0, .15)], 16, m="steel", T=T, name="chamber door", smooth=0); [bar(ap(T, (.17*C(a), .17*S(a), .12)), ap(T, (.36*C(a), .36*S(a), .12)), .07, .06, "gold", "door bolt", T[:3, 2]) for a in (30, 150, 270)]; lathe([(.10, .14), (.08, .20), (0, .22)], 10, m="aether", T=T, name="lock light", smooth=0)
        [box(.12, .14, 1.96, (g*.70, Y0+.52, .06), "steel", "chamber post") for g in (-1, 1)]
    lamp((0, Y0-.10, 1.25), "aether", 1.1)
def clocks():
    """What a lot of supplies and a lot of iron cost at the moment: two clocks on the front of the roof, where the player looks."""
    a, b = V(0, YM-1.32, E0+.06), V(0, YM, 4.02); up = unit(b-a)
    with group("Price clocks"):
        for g in (-1, 1):
            p = V(g*1.42, 0, 0) + a + (b-a)*.47; T = slope(p, (1, 0, 0), up); n = T[:3, 2]; r = .43
            lathe([(r*1.42, -.10), (r*1.42, .07), (r*1.26, .11)], 8, m="dkiron", T=T @ Rz(22.5), name="clock seat", smooth=0); disc(T @ Tm((0, 0, .15)), r*1.20, r*.98, .10, "gold", 20, .075, name="dial gear"); lathe([(r*1.03, .08), (r*1.03, .20), (r*.90, .22), (r*.90, .17), (0, .17)], 18, m="gold", T=T, name="dial rim", smooth=30); lathe([(r*.90, .172), (0, .180)], 18, m="cream", T=T, name="dial face", smooth=0, caps=False)
            for i in range(12): c = 30*i; q, e = (ap(T, (r*k*C(c), r*k*S(c), .19)) for k in (.70, .85)); bar(q, e, .05 if i % 3 else .085, .02, "dkiron" if i % 3 else "red", "dial mark", n)
            with moving("rock", tuple(ap(T, (0, 0, .2))), tuple(n), 23. if g < 0 else 31., .55): h = 128 if g < 0 else 62; bar(ap(T, (-.24*r*C(h), -.24*r*S(h), .215)), ap(T, (.70*r*C(h), .70*r*S(h), .215)), .085, .03, "dkiron", "dial hand", n); lathe([(.085, .18), (.07, .25), (0, .26)], 8, m="gold", T=T, name="dial boss", smooth=0)
            q = ap(T, (0, -r*1.62, .06)); W = T.copy(); W[:3, 3] = q; box(.62, .24, .07, (0, -.12, 0), "player", "clock plate", T=W); [box(.08, .29, .10, (k*.33, -.145, -.01), "gold", "plate end", T=W) for k in (-1, 1)]
def balance():
    """The sign of the house, and it works: the pans rise and sink with the beam."""
    zb, L, tilt, T = 5.42, 1.72, .075, 9.; ty = YM
    with group("Balance tower"):
        frus(1.30, 1.05, 1.02, .82, .42, (0, ty, 3.72), "dkiron", "tower seat"); block(.86, .70, .30, (0, ty, 4.10), 0, "wstone", .04, "tower stone", back=True); box(.98, .82, .07, (0, ty, 4.40), "gold", "tower line"); [piston((g*.30, ty+k*.22, 4.44), zb-4.44-.22, .070, 8) for g in (-1, 1) for k in (-1, 1)]; cyl(.17, .66, (0, ty, 4.46), "aetherl", 10, "tower glass"); lathe([(.50, 0), (.50, .09), (.36, .14)], 10, (0, ty, zb-.28), "dkiron", "tower plate", 0); [bar((0, ty+k*.17, zb-.18), (0, ty+k*.17, zb+.22), .16, .11, "steel", "pivot cheek", (0, 1, 0)) for k in (-1, 1)]
    with group("Veilstone"):
        lathe([(.20, .22), (.26, .30), (.20, .36)], 9, (0, ty, zb), "gold", "crystal seat", 0); crystal((0, ty, zb+.30), .92, .22); [tube(spline([pc((0, ty), a, .22, zb+.30), pc((0, ty), a, .37, zb+.62), pc((0, ty), a, .25, zb+.98)], 6), .036, "gold", 5, "crystal claw", 0) for a in (45, 135, 225, 315)]
    lamp((0, ty, zb+.75), "aether", 1.9)
    # rock: the beam turns by tilt*(cos-1) and back; what hangs from it turns by as little about a point a hundred metres off, which is up and down
    far = 100.
    with group("Balance beam"):
        with moving("rock", (0, ty, zb), (0, 1, 0), T, tilt):
            loft([(-L-.10, ty, zb+.0), (-L*.55, ty, zb+.09), (0, ty, zb+.12), (L*.55, ty, zb+.09), (L+.10, ty, zb+.0)], [(.065, .07), (.075, .115), (.085, .17), (.075, .115), (.065, .07)], "red", 8, "balance beam", 30); [lathe([(0, -.13), (.13, -.05), (.13, .05), (0, .13)], 8, m="gold", T=at((g*L, ty, zb), 0, 90), name="beam end", smooth=0) for g in (-1, 1)]; [loft([(g*x-.05, ty, zb+z), (g*x+.05, ty, zb+z)], [(.10, a), (.10, a)], "gold", 8, "beam hoop", 0) for g in (-1, 1) for x, z, a in ((.62, .08, .155), (1.22, .05, .12))]; lathe([(.24, -.20), (.24, .20)], 12, m="gold", T=at((0, ty, zb), 0, 90), name="beam pivot", smooth=0)
    for g in (-1, 1):
        with group("Pan of supplies" if g < 0 else "Pan of iron"):
            with moving("rock", (g*L - far, ty, zb), (0, 1, 0), T, tilt*L*g/far):
                z = zb-1.02; c = (g*L, ty); [bar((c[0], c[1], zb-.05), pc(c, a, .46, z+.10), .034, None, "dkiron", "pan chain") for a in (30, 150, 270)]; lathe([(.10, -.07), (.40, -.01), (.52, .08), (.54, .13), (.48, .13), (.36, .06), (0, .03)], 14, (*c, z), "steel", "pan", 30); ring((*c, z+.11), .525, .036, "gold", 18, 5, name="pan rim")
                if g < 0: sack((c[0]-.16, c[1]-.10, z+.05), .82, 20); jar((c[0]+.18, c[1]-.14, z+.05), .72); sheaf((c[0]+.03, c[1]+.18, z+.05), .62, .15, 0, 6)
                else: ingots((c[0], c[1], z+.07), 28, 3, .50, .19, .125)
def stall(x, side):
    """A counter under striped cloth. side -1: supplies, 1: iron and veilstone."""
    y, w = -1.18, 1.55
    with group("Stall left" if side < 0 else "Stall right"):
        [post((x+g*w/2, y+.50, .06), 1.76, .090, 9, .80, cap=False) for g in (-1, 1)]; [post((x+g*w/2, y-.36, .06), 1.36, .085, 9, .80, cap=False) for g in (-1, 1)]; awning((x, y+.62, 1.98), (1, 0, 0), (0, -1, 0), w+.34, 1.22, .50, 6)
        block(w-.12, .52, .62, (x, y-.42, .06), 0, "ashlar", .04, "counter", back=True); box(w+.04, .66, .08, (x, y-.42, .68), "wstone", "counter top"); box(w*.62, .05, .30, (x, y-.70, .24), "player", "counter plate"); [box(.07, .07, .36, (x+g*w*.33, y-.70, .21), "gold", "plate end") for g in (-1, 1)]
        if side < 0: produce((x-.42, y-.50, .76), .50, .40, .13, 0, 1, "steel", ("fruit1", "fruit2", "fruit1"), .085); produce((x+.16, y-.50, .76), .46, .40, .13, 0, 2, "steel", ("fruit3", "fruit2", "fruit3"), .085); jar((x+.60, y-.44, .76), .74)
        else: ingots((x-.40, y-.46, .76), 0, 2, .46, .19, .125); shards((x+.34, y-.46, .76), .95, 1)
def yard_goods():
    with group("Goods left"):
        sack((-2.44, -2.42, .07), 1.25, 15); sack((-2.02, -2.62, .07), 1.12, 60); jar((-2.56, -1.92+.0, .07), 1.18); jar((-1.62, -2.62, .07), 1.0, 0, "clay"); sheaf((-2.66, -.42, .07), 1.0, .20, 0, 5)
    with group("Goods right"):
        ingots((1.86, -2.48, .07), 8, 3, .66, .25, .17); lumps((2.62, -.48, .07), .30, 6, 9, big=.16)
def gate():
    """Two lamps where the court opens."""
    with group("Court piers"):
        for g in (-1, 1): pier((g*1.02, -2.72, .02), .98, .40); lathe([(.15, 0), (.15, .06), (.09, .11)], 8, (g*1.02, -2.72, 1.19), "dkiron", "lamp foot", 0); lathe([(0, 0), (.10, .06), (.13, .16), (.07, .30), (0, .36)], 8, (g*1.02, -2.72, 1.27), "aether", "pier lamp", 0); box(.30, .05, .30, (g*1.02, -2.94, .48), "player", "pier plate")
def flags():
    with group("Flags"): flagpole((2.54, -2.54, .02), 4.4, -45, .54, 1.30); flagpole((-2.86, 2.86, .02), 5.0, -45, .54, 1.30)
def market(L=1):
    court(); hall(); vault(); clocks(); balance(); stall(-1.90, -1); stall(1.90, 1); yard_goods(); gate(); flags()
    with group("Hall lanterns"): [lantern((g*1.64, Y0-.06, H-.10), .44, .12, .9) for g in (-1, 1)]
