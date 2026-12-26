"""The Stonehold of the Sect of Fortitude (8 x 8 m): a blow that is held is not lost. A blockhouse without a window; on it four slabs of steel-blue crystal, as tall as a house,
lean together round the charge they keep, and a ring of iron and gold holds them, tightened by four pistons."""
from halls import *
ROWS, RH, IN = 4, .72, .10                                # the wall: rows, how high each is, how far each stands back
H = ROWS*RH
def blockhouse():
    with group("Blockhouse"):
        frus(6.2, 6.2, 5.4, 5.4, H-.05, (0, 0, .04), "dstone", "wall core")
        for r in range(ROWS):
            h = 3.36 - IN*r; q = sides(h)
            for i, (a, b) in enumerate(q): courses(a, b, .06 if r == 0 else RH*r, RH*(r+1), 1, 1.42, .52, "ashlar", 31+7*r+i, ch=.075, skip=((h-.86, h+.86, 0, 2.05),) if i == 0 else ())
            for x, y in square(h-.27): block(.62, .62, RH*(r+1) - (.06 if r == 0 else RH*r), (x, y, .06 if r == 0 else RH*r), 0, "stone2", .075, "corner block", back=True, seed=r)
        block(2*3.02, 2*3.02, .20, (0, 0, H), 0, "wstone", .06, "wall head", back=True)
    with group("Corner stones"):                          # crystal that has grown into the corners and braces them
        for x, y in square(3.42): a = math.degrees(math.atan2(y, x)); prism((x, y, .02), 2.05, .40, "fort", 5, .30, 0, .80, a, lean=(-.10*np.sign(x), -.10*np.sign(y)), seed=int(x > 0)+2*int(y > 0), edge=.010); prism((x+.05*np.sign(x), y-.42*np.sign(y), .02), 1.05, .20, "fort", 5, .34, 0, .82, a+20, lean=(-.05*np.sign(x), .10*np.sign(y)), seed=9)
    with group("Bands"):
        for i, (a, b) in enumerate(sides(3.36-IN*2)):
            a, b = V(a), V(b); u = unit(b-a); L = np.linalg.norm(b-a)
            if i: band(a+u*.95, a+u*(L/2-.62), 1.62, .24, .09, 0, .02); band(a+u*(L/2+.62), a+u*(L-.95), 1.62, .24, .09, 0, .02)
    with group("Shields"):
        for i in range(4):
            with place(Rz(90*i)): [shield(frame((x, -3.36+IN*1.5-.06, 1.52), (1, 0, 0), (0, -1, 0)), .50) for x in ((-1.95, 1.95) if i == 0 else (0,))]
def gate():
    y = -3.36
    with group("Portal"):
        for g in (-1, 1): prism((g*1.22, y-.10, .02), 2.92, .36, "fort", 4, .22, 0, .84, 45, lean=(0, .05), seed=4, wild=.03, edge=.012)
        block(2.10, .74, .42, (0, y+.24, 2.02), 0, "wstone", .06, "gate lintel", back=True); box(2.0, .12, .09, (0, y-.14, 2.34), "gold", "lintel line"); box(1.72, .10, 1.98, (0, y+.44, .06), "dkiron", "gate frame"); [block(2.0-.3*i, .36, .11, (0, y-.34+.26*i, .05+.10*i), 0, "stone2", .03, "gate step", back=True) for i in range(1)]
    with group("Gate"):
        for g in (-1, 1): box(.78, .10, 1.86, (g*.40, y+.36, .10), "steel", "gate leaf"); [box(.80, .06, .15, (g*.40, y+.29, z), "dkiron", "gate strap") for z in (.34, .98, 1.60)]; [box(.12, .06, .12, (g*x, y+.26, z+.015), "gold", "gate stud") for x in (.18, .62) for z in (.34, .98, 1.60)]
        T = at((0, y+.28, 1.05), 0, 90); lathe([(.34, 0), (.34, .06), (.27, .10)], 8, m="gold", T=T, name="seal ring", smooth=0, rz=22.5); gem([V(.25*C(90*k+45), .25*S(90*k+45), .06) for k in range(4)] + [V(.13*C(90*k+45), .13*S(90*k+45), .17) for k in range(4)], "fort", "seal", T, tones="l")
def slabs():
    z = drum(2.08, H+.42, "wstone", .40)
    with group("Roof"): hip_roof((0, 0), 3.18, 3.18, 2.20, 2.20, H+.24, H+.80, .52, ridge=False)
    k = 3.55; f = lambda r, h: [V(x*r, y*r, z+h) for x in (-1, 1) for y in (-1, 1)]
    with group("Charge"): gem(f(1.50, 0) + f(1.34, 2.3) + f(.86, 3.9) + f(.20, 5.6), "fort", "charge", tones="l")
    for i in range(4):
        h = (6.30, 4.75, 5.60, 5.15)[i]
        with group("Slab %d" % (i+1)):
            with place(Rz(90*i)):
                x0, x1, y0, y1, q = -.98, 1.78, -1.86, -1.18, .72; b = lambda *c: [V(x, y, z+u) for x, y, u in c]
                gem(b((x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0), (x0+.10, y0+q*.42, h*.52), (x1+.06, y0+q*.42, h*.52), (x1+.06, y1+q*.36, h*.52), (x0+.10, y1+q*.36, h*.52), (x0+.28, y0+q*.95+.20, h*.80), (x1-1.45, y0+q*1.1+.20, h), (x1-1.40, y1+q*.72, h*.97), (x0+.28, y1+q*.60, h*.77)), "fort", "locked slab", None, ((V(.3, -1.4, z+h*.30), (.55, .1, 1)), (V(.3, -1.1, z+h*.62), (-.6, .1, 1))), "dmh", .016)
                gem(b((x1-1.15, y0-.02, 0), (x1-.10, y0-.02, 0), (x1-1.05, y0-.30, 0), (x1-.22, y0-.30, 0), (x1-1.05, y0+q*.30, h*.42), (x1-.14, y0+q*.30, h*.42), (x1-.98, y0-.08, h*.30), (x1-.30, y0-.08, h*.36), (x1-.45, y0+q*.42, h*.56)), "fort", "slab spur", None, ((V(.8, -1.8, z+h*.24), (-.5, .1, 1)),), "mh", .011)
    clamp(z + 1.30)
def clamp(z):
    r = 2.16
    with moving("spin", (0, 0, z), turn=1e6, bob=.05, beat=9.):
        with group("Clamp"):
            for i in range(4):
                with place(Rz(90*i)):
                    bar((-r, -r, z), (r, -r, z), .34, .15, "dkiron", "clamp bar"); bar((-r, -r, z+.40), (r, -r, z+.40), .34, .15, "dkiron", "clamp bar"); [bar((x, -r, z), (x, -r, z+.40), .16, .24, "dkiron", "clamp post", (0, 1, 0)) for x in (-1.25, 0, 1.25)]; [bar((x, -r, z+.05), (x+1.0, -r, z+.35), .08, None, "red", "clamp brace") for x in (-1.12, .12)]
                    rack((-r, -r-.18, z-.05), (r, -r-.18, z-.05), h=.12, tooth=.13, pitch=.44, t=.10, name="clamp teeth"); frus(.66, .66, .56, .56, .74, (-r, -r, z-.17), "gold", "clamp corner"); lathe([(.20, 0), (.20, .12), (.11, .18)], 8, (-r, -r, z+.57), "dkiron", "clamp bolt", 0); box(1.05, .10, .44, (0, -r-.20, z-.02), "player", "clamp plate"); [box(.12, .15, .56, (g*.56, -r-.20, z-.08), "gold", "plate end") for g in (-1, 1)]
    with group("Pistons"):
        for x, y in square(r): p = V(x, y, H+.36); h = z - p[2] - .02; cyl(.21, .12, p, "dkiron", 10, "piston foot", smooth=0); cyl(.155, h*.62, p, "red", 10, "piston cylinder"); [cyl(.19, .07, p + V(0, 0, h*q), "gold", 10, "post ring") for q in (.40, .58)]; cyl(.085, h*.42, p + V(0, 0, h*.60), "bright", 8, "piston rod")
def stonehold(L=1):
    court("fort", 17); blockhouse(); gate(); slabs(); shine((0, 0, 8.6), "fort", 2.2, 5.4)
    with group("Lanterns"): [lantern((g*.86, -3.62, 2.34), .40, .115, .85) for g in (-1, 1)]
