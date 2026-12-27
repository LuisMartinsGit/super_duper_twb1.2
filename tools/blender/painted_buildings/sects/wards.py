"""The five wards a Litharch raises: small sculptures, each on one tile of the build grid (2 x 2 m), square to it. The slab is the tile, and the sign that shines on it is the
sect's; the plinth wears the owner's colour; what stands on it is the sculpture of that sect's hall in small."""
from crystal import *
from signs import shine, sign
Z = .86                                                   # the top of the plinth
def base(m, slab="ashlar", line="gold", foot="stone2", body_="wstone"):
    foundation(.985, .985, .85, 2, -.02, seed=5)
    with group("Ward slab"):
        frus(1.99, 1.99, 1.91, 1.91, .145, (0, 0, -.02), slab, "ward slab"); [bar(V(-.915, -.915, .118) @ Rz(-90*i)[:3, :3], V(.915, -.915, .118) @ Rz(-90*i)[:3, :3], .05, .045, line, "slab line") for i in range(4)]
        sign(m, .84, .19)
    with group("Plinth"):
        block(1.10, 1.10, .16, (0, 0, .12), 0, foot, .035, "plinth foot", back=True); frus(.92, .92, .86, .86, .40, (0, 0, .27), body_, "plinth"); box(.99, .99, .05, (0, 0, .66), line, "plinth line"); block(1.08, 1.08, .15, (0, 0, .71), 0, body_, .035, "plinth head", back=True)
        for i in range(4):
            with place(Rz(90*i)): box(.50, .05, .22, (0, -.455, .36), "player", "plinth plate"); [box(.06, .075, .28, (g*.265, -.458, .33), line, "plate end") for g in (-1, 1)]
def wardcleanse(L=1):
    """A clear spindle that hangs over its bowl between four leaning points."""
    m = "pure"; base(m)
    with group("Bowl"): lathe([(.30, 0), (.42, .05), (.46, .13), (.40, .13), (.34, .07), (0, .07)], 12, (0, 0, Z), "gold", "bowl", 0); lathe([(.37, .0), (0, .012)], 12, (0, 0, Z+.095), m + "g", "bowl light", 0, caps=False)
    with group("Points"):
        for i in range(4):
            a = 45 + 90*i; u, s = V(C(a), S(a), 0), V(-S(a), C(a), 0)
            with swing(tuple(u*.50 + V(0, 0, Z)), tuple(s), 15.): blade([V(0, 0, Z-.02) + u*r + V(0, 0, z) for r, z in ((.50, 0), (.63, .34), (.60, .72), (.42, 1.10))], [.24, .25, .18, 0], [.15, .15, .11, 0], s, m, "dmh", "clear point", ridge=.0)
    with group("Spindle"):
        with moving("spin", (0, 0, 2.28), turn=16., bob=.05, beat=5.): prism((0, 0, 1.24), 2.02, .30, m, 6, .44, 1., .96, 10, seed=4, wild=.05, edge=.010, cut=((V(0, 0, 1.92), (.3, .1, 1)), (V(0, 0, 2.55), (-.25, .2, 1))))
    shine((0, 0, 1.12), m, 1.5)
def wardheal(L=1):
    """Green blades grow back round a crystal that was broken and mended with gold, each a step further than the one before."""
    m = "ren"; base(m)
    with group("Blades"):
        for i in range(5):
            a = 228 + 72*i; h = (.70, .98, 1.34, 1.80, 2.30)[i]; tw = -(14 + 9*i); P, W, D, side = [], [], [], []
            for t in (0, .28, .56, .80, 1.): q = a + tw*t; r = .47 + .17*math.sin(math.pi*min(1, t*1.05)) - (.08 + .065*i)*t*t; P.append(pc((0, 0), q, r, Z - .02 + h*t)); W.append((.42, .47, .40, .24, 0)[len(W)]); D.append((.15, .14, .11, .08, 0)[len(D)]); side.append(V(-S(q-14), C(q-14), 0))
            with swing(tuple(P[0]), (-S(a), C(a), 0), (17, 15, 12, 10, 8)[i]): blade(P, W, D, side, m, "ddmh", edge=.008)
    with group("Mended crystal"):
        with moving("spin", (0, 0, 1.6), turn=-26., bob=.03, beat=6.): prism((0, 0, .98), 1.42, .27, m, 6, .34, 1., .95, 20, seed=2, wild=.05, tones="hmhm", gap=.02, mend=.022, cut=((V(0, 0, 1.38), (.6, .2, 1)), (V(0, 0, 1.68), (-.5, .5, 1)), (V(0, 0, 2.00), (.2, -.6, 1))))
    shine((0, 0, 1.0), m, 1.6)
def lens(c, r, m, turn=20., n=16):
    """An upright eye of crystal in a gold ring, that looks round."""
    with moving("spin", c, turn=turn):
        lathe([(r*.42, 0), (r*.24, r*.22), (r*.24, r*.40)], 8, V(c) - V(0, 0, r*1.42), "gold", "lens foot", 0); T = at(c, 0, 90); ring(None, r, r*.135, "gold", n, 6, T, "lens ring", smooth=0); gem([V(r*.87*C(360*k/n), r*.87*S(360*k/n), 0) for k in range(n)] + [V(r*.44*C(45*k), r*.44*S(45*k), g*r*.27) for k in range(8) for g in (-1, 1)], m, "lens", T, tones="h"); [gem([V(r*.21*C(60*k), r*.21*S(60*k), g*r*.27) for k in range(6)] + [V(0, 0, g*r*.44)], m, "lens heart", T, tones="l") for g in (-1, 1)]
        for a, k in ((0, .62), (90, .34), (180, .34)): d = V(C(a+90), 0, S(a+90)) if a == 0 else V(C(a-90)*0 + (1 if a == 90 else -1), 0, 0); prism((0, 0, 0), r*k, r*.13, m, 4, .7, 0, 1., 0, T=frame(V(c) + d*r*1.10, (0, 1, 0), d), cut=(), tones="h")
def wardlookout(L=1):
    """Square blue plates turned against each other, one for every watch that was kept, and over them the lens that looks round."""
    m = "ant"; base(m)
    with group("Plates"):
        z = Z
        for i in range(6):
            r, h = .56 - .058*i, .155; cyl(r*.80, .06, (0, 0, z), m + "l", 8, "plate light", smooth=0)
            with swing((0, 0, z), (0, 0, 1), -11*i): plate((0, 0, z+.055), h, r, m, 11*i, .30, .016, ("dm", "mh")[i % 2], slant=(.9, .4, 1), edge=.007)
            z += h + .06
    with group("Lens"): lens((0, 0, z + .60), .43, m)
    shine((0, 0, z+.6), m, 1.2)
def cluster(c, s, m, R, grown, edge=0., give=0.):
    """Cubes grown into one another as pyrite does it, all turned alike. grown: (which way out of the first: -1..1 of its half side, size in shares of it, tones). give: how far they come out of it when it pulses."""
    cube(c, s, m, R, "dmh", .08, ((.35, .25, 1), (-.2, .45, 1)), edge=edge)
    for q, k, t in grown:
        o = R[:3, :3] @ (V(q)*s/2)
        if not give: cube(V(c) + o, s*k, m, R, t, .10, ((.3, .2, 1),) if len(t) == 2 else ()); continue
        with push(o, give, V(c) + o): cube(V(c) + o, s*k, m, R, t, .10, ((.3, .2, 1),) if len(t) == 2 else ())
def wardbounty(L=1):
    """Golden cubes grown into one another stand on a corner; the last has come free and turns above them."""
    m = "pros"; base(m); up = lambda t: (Rz(t) @ Rx(35.264) @ Ry(45)); J = up(20)
    with group("Seat"): lathe([(.40, 0), (.40, .07), (.27, .17), (.21, .17)], 8, (0, 0, Z-.01), "gold", "cube seat", 0)
    with group("Cubes"):
        s = .92; c = V(0, 0, Z + .03 + s*math.sqrt(3)/2); A = sorted([V(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], key=lambda q: -(J[:3, :3] @ q)[2]); T, a, low = A[0], sorted(A[1:4], key=lambda q: (J[:3, :3] @ q) @ V(-.7, -.7, 0)), sorted(A[4:7], key=lambda q: (J[:3, :3] @ q) @ V(-.7, -.7, 0))
        cluster(c, s, m, J, [(T*.78, .56, "mh"), (a[2]*.88, .50, "mh"), (a[0]*V(.95, .95, .95), .30, "h"), (a[1]*.92, .38, "mh"), ((a[2]+T)*.62, .30, "h"), (low[2]*.90, .34, "dm"), (low[0]*.92, .24, "dm"), ((low[1]+a[1])*.50, .22, "mh")], .008, .13)
    with group("Free cube"):
        with moving("spin", (0, 0, 3.12), turn=9., bob=.05, beat=4.): cube((0, 0, 3.12), .28, m, up(0), "mh", .10, ((.2, .3, 1),), edge=.009)
    shine((0, 0, 2.72), m, 1.2)
def wardrepair(L=1):
    """Four slabs of steel-blue crystal lean together round a charge, and a clamp holds them."""
    m = "fort"; base(m)
    with group("Charge"): gem([V(x*r, y*r, Z+z) for r, z in ((.45, 0), (.385, .84), (.245, 1.32), (.07, 1.98)) for x in (-1, 1) for y in (-1, 1)], m, "charge", tones="l")
    with group("Slabs"):
        for i in range(4):
            h = (2.14, 1.62, 1.90, 1.76)[i]; x0, x1, y0, y1, k = -.265, .50, -.53, -.335, .20
            with place(Rz(90*i)), swing((0, y0, Z), (1, 0, 0), 4.5):
                P = [(x0, y0, Z), (x1, y0, Z), (x1, y1, Z), (x0, y1, Z), (x0+.03, y0+k*.42, Z+h*.52), (x1+.02, y0+k*.42, Z+h*.52), (x1+.02, y1+k*.36, Z+h*.52), (x0+.03, y1+k*.36, Z+h*.52), (x0+.08, y0+k*.95+.06, Z+h*.80), (x1-.42, y0+k*1.1+.06, Z+h), (x1-.40, y1+k*.72, Z+h*.97), (x0+.08, y1+k*.60, Z+h*.77)]
                gem(P, m, "locked slab", None, ((V(.1, -.4, Z+h*.34), (.55, .1, 1)), (V(.1, -.3, Z+h*.66), (-.6, .1, 1))), "dmh", .009)
    with group("Clamp"), push((0, 0, 1), .13):
        for i in range(4):
            with place(Rz(90*i)): z = Z + .40; bar((-.62, -.62, z), (.62, -.62, z), .12, .17, "dkiron", "clamp"); rack((-.62, -.685, z-.04), (.62, -.685, z-.04), h=.045, tooth=.055, pitch=.19, t=.045, name="clamp teeth"); frus(.23, .23, .19, .19, .28, (-.62, -.62, z-.14), "gold", "clamp corner"); box(.30, .06, .20, (0, -.70, z-.08), "player", "clamp plate")
    shine((0, 0, Z+2.0), m, 1.2)
