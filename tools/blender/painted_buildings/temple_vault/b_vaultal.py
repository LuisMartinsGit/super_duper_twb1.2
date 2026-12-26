"""The Vault of Almiérra as Alanthor rebuilds it, 8 x 8 m: the old chamber with its portal and its great wheel door where they always were. Red columns carry a roof over it, and in front stand the four coffers: columns of liquid aether as tall as the house, each cut into five by brass hoops.
Over the chamber sits the strongroom, a round tower of steel, and on it a lid built like the old door, only larger. Level 1: the lid is shut. Level 2: six pistons have raised it off the veilstones below. Level 3: it stands high over one great crystal that floats between two turning locks."""
from kit_tv import *
KEEP = lambda g, nm: g in ("Underground base", "Old stones: chamber", "Old stones: roof", "Old stones: portal", "Vault door")
c = (0, 1.10)                                                       # the middle of the strongroom
XC, YF, ZE = 3.72, -1.46, 5.20                                      # the red columns on the sides, the front of the old chamber, the eave of the main roof
YP, ZP = -3.42, 5.24                                                # the row of coffers, and the underside of the beam they carry
ZD, RL = 7.62, 2.24                                                 # the rim of the strongroom, and its lid's radius
LIFT = (0, 1.76, 4.26)                                              # how far the lid stands over it
COGS, TEETH = 20, 6                                                 # the cogs of the lid, and the teeth of the two wheels that turn it
A, Z0, Z1, Y0, Y1 = 3.98, ZP+.70, ZP+2.32, -3.96, -.48              # the roof of the portico: half its width, eave and ridge, front and back
zr = lambda x: Z1 - (Z1-Z0)*abs(x)/A

def floor_():
    group("Court")
    for i, (x0, x1) in enumerate(((-3.95, -1.62), (-1.60, 1.60), (1.62, 3.95))): box(x1-x0, 1.18, .22, ((x0+x1)/2, -3.38, -.11), "ashlar" if i % 2 else "stone2", 0, "paving")
    [box(.72, 1.32, .20, (s*3.60, -2.12, -.105), "ashlar", 0, "paving") for s in (-1, 1)]
def coffer(x, L):
    """One of the four bars: a glass column of liquid aether in five parts."""
    group("Coffers"); y = YP; frus(.92, .92, .84, .84, .42, (x, y, .02), "stone2", 0, "coffer plinth"); raw.lathe([(.40, .44), (.40, .60), (.34, .68)], 12, (x, y, 0), "gold", name="coffer foot", smooth=0); z0, z1 = .66, ZP-.40; h = (z1-z0)/5
    for i in range(5): raw.cyl(.285, h-.10, (x, y, z0 + h*i + .05), "aether", 12, name="tank glass"); raw.cyl(.292, .075, (x, y, z0 + h*(i+1) - .165), "aether", 12, name="liquid light")
    for i in range(6): raw.lathe([(.35, z0 + h*i - .065), (.35, z0 + h*i + .065)], 12, (x, y, 0), "dkiron" if 0 < i < 5 else "gold", name="coffer hoop", smooth=0)
    [raw.bar((x+.325*C(a), y+.325*Sn(a), z0), (x+.325*C(a), y+.325*Sn(a), z1), .055, .055, "gold", "coffer stay") for a in (0, 90, 180, 270)]
    raw.lathe([(.34, z1), (.50, z1+.20), (.50, ZP)], 12, (x, y, 0), "gold", name="coffer cap", smooth=0); raw.cyl(.41, .03, (x, y, ZP-.002), "stone2", 12, name="coffer cap")          # what lies bare when the beam is gone
def horn(p, L=.95, r=.17, seed=0, d=(0, 0, 1)):
    """A veilstone in a gold claw, on the corners of the gable."""
    x, y, z = p; raw.lathe([(r*1.5, 0), (r*1.7, .10), (r*1.25, .22), (r*1.35, .30)], 8, p, "gold", name="claw foot", smooth=0); crystal((x, y, z+.14), d, L, r, seed, 5, tip=.32, foot=.70, belly=.45, name="veilstone", set_=VEIL)
def portico(L):
    """The beam on the four coffers, and a gable with the great dial of the lock in it."""
    [coffer(s*x, L) for s in (-1, 1) for x in (2.62, 3.50)]; [lamp((s*3.0, YP+.75, 2.3), "aether", 16) for s in (-1, 1)]
    group("Portico"); yb = YP; box(7.86, .84, .26, (0, yb, ZP), "redd", 0, "portico beam"); [box(7.90, .10, .09, (0, yb-.43, ZP+dz), "gold", 0, "beam line") for dz in (-.02, .22)]; box(7.70, .74, .36, (0, yb, ZP+.26), "ashlar", 0, "portico frieze"); box(7.50, .10, .24, (0, yb-.40, ZP+.32), "player", 0, "player band"); box(7.92, .92, .10, (0, yb, ZP+.62), "stone2", 0, "portico cornice")
    [box(.62, 2.0, .24, (s*3.55, -2.36, ZP), "redd", 0, "portico beam") for s in (-1, 1)]; [box(.52, 2.0, .36, (s*3.55, -2.36, ZP+.24), "ashlar", 0, "portico frieze") for s in (-1, 1)]
    poly([(-3.72, yb-.28, Z0-.02), (3.72, yb-.28, Z0-.02), (0, yb-.28, Z1-.12)], "cream", "pediment", .12); poly([(3.80, Y1-.06, Z0-.02), (-3.80, Y1-.06, Z0-.02), (0, Y1-.06, Z1-.12)], "cream", "back gable", .10); [box(.10, 1.60, .74, (s*3.74, -1.34, Z0-.72), "cream", 0, "back gable") for s in (-1, 1)]
    for s in (-1, 1):
        E0, E1, T0, T1 = V((s*A, Y0, Z0)), V((s*A, Y1, Z0)), V((0, Y0, Z1)), V((0, Y1, Z1)); n = 6; q = lambda u, v, h=0.0: E0.lerp(E1, u).lerp(T0.lerp(T1, u), v) + V((0, 0, h)); [upward([q(i/n, 0), q((i+1)/n, 0), q((i+1)/n, 1), q(i/n, 1)], "tile", "portico roof", .07) for i in range(n)]
        [raw.bar(q(i/n, 0, .035), q(i/n, 1, .035), .080, .080, "tilep", "tile rib") for i in range(1, n)]; rack(E0 + V((s*.03, 0, .03)), E1 + V((s*.03, 0, .03))); raw.bar(q(.006, 0, .05), q(.006, 1, .05), .17, .20, "dkiron", "gable edge"); raw.bar(q(.006, 0, .16), q(.006, 1, .16), .09, .06, "gold", "gable edge"); raw.bar(q(.994, 0, .04), q(.994, .52, .04), .14, .15, "tilep", "verge"); [upward([q((i+.06)/n, .05, .055), q((i+.94)/n, .05, .055), q((i+.94)/n, .19, .055), q((i+.06)/n, .19, .055)], "player", "roof rim", .045) for i in range(n)]
        group("Horns"); box(.40, .40, .34, (s*(A-.20), Y0+.20, Z0-.04), "gold", 0, "gable shoe"); horn((s*(A-.20), Y0+.20, Z0+.30), .92 + .14*(L-1), .17, 3+s); group("Portico")
    raw.bar((0, Y0-.02, Z1+.05), (0, c[1]-2.26, Z1+.05), .20, .24, "tilep", "roof ridge"); group("Horns"); raw.bar((0, Y0-.10, Z1+.08), (0, Y0+.30, Z1+.08), .40, .42, "gold", "ridge cap"); horn((0, Y0+.10, Z1+.28), 1.15 + .15*(L-1), .20, 7)
    group("Portico"); zd = Z0+.62; T = at((0, yb-.42, zd), rx=90); raw.annulus(None, .76, .57, .12, T, "dkiron", teeth=16, depth=.10, name="dial ring", bevel=0); raw.annulus(None, .53, .42, .10, T, "aether", n=24, name="gate seal", bevel=0); raw.lathe([(.42, -.02), (.42, .02), (0, .03)], 20, m="dkiron", T=T, name="dial plate", smooth=0)
    group("Lock dial"); mover("lock dial", ["Lock dial"], "rock", (0, yb-.46, zd), (0, -1, 0), tilt=1.05, beat=18.0); T2 = at((0, yb-.48, zd), rx=90); [raw.bar(T2 @ V((-.36*C(a), -.36*Sn(a), 0)), T2 @ V((.36*C(a), .36*Sn(a), 0)), .10, .06, "gold", "dial hand", (0, -1, 0)) for a in (90, 0)]; raw.lathe([(.15, -.04), (.15, .05), (.09, .09), (0, .09)], 10, m="gold", T=T2, name="dial hub", smooth=0)
def house(L):
    """Columns, walls and roof round the old chamber."""
    group("Columns"); ys = (YF, .27, 2.00, 3.72); [order((s*XC, y), .02, ZE-.16, .185) for s in (-1, 1) for y in ys]; [order((x, 3.72), .02, ZE-.16, .185) for x in (-1.24, 1.24)]
    group("Upper walls"); x0, y0, y1 = 3.42, -1.10, 3.42; [slab_wall(a, b, 2.96, ZE-.02, .24, "cream", "upper wall", bevel=0) for a, b in (((-x0, y1), (-x0, y0)), ((x0, y0), (x0, y1)), ((x0, y1), (-x0, y1)))]; slab_wall((-x0, y0), (x0, y0), 3.0, ZP+.5, .24, "ashlar", "upper wall", bevel=0)
    for a, b in (((-3.62, y1+.2), (-3.62, y0-.2)), ((3.62, y0-.2), (3.62, y1+.2)), ((3.62, 3.62), (-3.62, 3.62))): slab_wall(a, b, 2.90, 3.10, .42, "stone2", "string course", bevel=0)
    for (p, rz) in [((-x0-.005, y), -90) for y in (-.60, 1.13, 2.86)] + [((x0+.005, y), 90) for y in (-.60, 1.13, 2.86)] + [((x, y1+.005), 180) for x in (-2.48, 0, 2.48)]: lattice((*p, 3.46), rz, .74, .86, "warm", 2)
    for a, b in (((-x0, y1), (-x0, y0)), ((x0, y0), (x0, y1)), ((x0, y1), (-x0, y1))): pband(a, b, 4.62, .19, .06)
    group("Upper walls"); [box(.42, ys[-1]-ys[0]+.5, .22, (s*XC, (ys[0]+ys[-1])/2, ZE-.18), "redd", 0, "eave beam") for s in (-1, 1)]; box(2*XC+.42, .42, .22, (0, 3.72, ZE-.18), "redd", 0, "eave beam")
    group("Banners"); [cloth((s*(XC+.20), 1.13, 4.70), (0, 1, 0), (0, 0, -1), .66, 1.85) for s in (-1, 1)]; cloth((0, 3.72+.20, 4.70), (1, 0, 0), (0, 0, -1), .66, 1.85)
    group("Main roof"); tiled_hip((0, 1.10), 3.98, 2.88, 2.54, 1.68, ZE+.06, 6.46, .60, sides=(1, 2, 3)); box(5.3, 3.5, .10, (0, 1.10, 6.36), "tile", 0, "roof crown")
def mend():
    group("Stone cramps"); [staple((s*3.60, y, z), s*90, .46, up) for s in (-1, 1) for y, z, up in ((-.55, 1.50, True), (1.16, 2.45, False), (2.70, 1.25, True))]; [staple((x, 3.60, z), 180, .46, up) for x, z, up in ((-2.3, 1.5, True), (.1, 2.4, False), (2.4, 1.3, True))]
def lid(z, L):
    """The lid of the strongroom, built like the old wheel door."""
    group("Lid"); R = RL; mover("lid", ["Lid"], "spin", (*c, z), turn=70.0); raw.lathe([(R*.93, z), (R, z+.07), (R, z+.33), (R*.95, z+.42), (R*.90, z+.42)], 28, (*c, 0), "bplate", name="lid", smooth=0)
    for i in range(COGS): a = 360*i/COGS; e = V((C(a), Sn(a), 0)); s = V((-Sn(a), C(a), 0)); m = V((*c, z+.20)); obj("lid cog", [m + e*q + s*g*k + V((0, 0, h)) for h in (-.15, .15) for q, k in ((R-.05, .150), (R+.20, .085)) for g in (-1, 1)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], "gold", 0)
    raw.annulus(None, R*.93, R*.72, .10, at((*c, z+.44)), "player", n=28, name="lid enamel", bevel=0); [raw.annulus(None, r, r-w, .15, at((*c, z+.45)), "gold", n=28, name="lid ring", bevel=0) for r, w in ((R*.96, .09), (R*.74, .12), (R*.42, .10))]; raw.lathe([(R*.74, z+.40), (0, z+.40)], 24, (*c, 0), "dkiron", name="lid plate", smooth=0)
    for i in range(6): a = 60*i; sector(R*.665, R*.44, .07, at((*c, z+.425)), a+9, a+51, "aether", n=4, name="blade glass", bevel=0)                                                          # what lies in the strongroom shines through between the spokes
    [raw.bar(pc(c, a, R*.24, z+.52), pc(c, a, R*.92, z+.52), .24, .15, "dkiron", "lid spoke") for a in range(0, 360, 60)]; [raw.lathe([(.11, 0), (.09, .07), (0, .09)], 8, tuple(pc(c, a, R*q, z+.595)), "gold", name="lid bolt", smooth=0) for a in range(0, 360, 60) for q in (.55, .84)]
    raw.lathe([(.68, z+.44), (.68, z+.70), (.57, z+.80), (.42, z+.80)], 14, (*c, 0), "dkiron", name="lid boss", smooth=0); raw.lathe([(.44, z+.76), (.33, z+.92), (0, z+1.00)], 14, (*c, 0), "aether", name="dome lamp", smooth=40)
    group("Mast"); zt = z+.80; raw.cyl(.045, .74, (*c, zt), "dkiron", 7, name="mast"); [torus((*c, zt+.36+.15*i), .19-.03*i, .022, m="copper", n=14, k=5, name="mast coil") for i in range(3)]; raw.lathe([(0, 0), (.09, .08), (.11, .18), (.06, .32), (0, .38)], 8, (*c, zt+.72), "aether", name="mast lamp", smooth=0)
def strongroom(L):
    """The round tower of steel over the chamber, what lies in it, and its lid."""
    group("Strongroom"); raw.lathe([(2.22, 6.22), (2.22, 6.54), (2.08, 6.62)], 28, (*c, 0), "stone2", name="drum foot", smooth=0); raw.lathe([(2.00, 6.52), (2.00, ZD-.20)], 28, (*c, 0), "bplate", name="drum wall", smooth=40); raw.lathe([(2.06, ZD-.30), (2.20, ZD-.16), (2.20, ZD), (1.50, ZD)], 28, (*c, 0), "dkiron", name="drum rim", smooth=0); raw.lathe([(2.24, ZD-.13), (2.24, ZD-.04)], 28, (*c, 0), "gold", name="drum line", smooth=0)
    for i in range(12):
        a = 15 + 30*i; raw.bar(pc(c, a, 2.04, 6.58), pc(c, a, 2.04, ZD-.24), .17, .14, "gold", "drum rib", (C(a), Sn(a), 0)); b = a+15; T = frame(pc(c, b, 1.99, 6.98), (0, 0, 1), (C(b), Sn(b), 0)); raw.lathe([(.27, 0), (.27, .09), (.20, .12)], 10, m="gold", T=T, name="porthole rim", smooth=0); raw.lathe([(.20, .125), (0, .15)], 10, m="aether", T=T, name="vision light", smooth=0)
    zl = ZD + LIFT[L-1] + .02
    if L == 1: raw.annulus(None, 2.11, 1.95, .06, at((*c, ZD+.02)), "aether", n=28, name="light seam", bevel=0)
    if L > 1:
        group("L2 Pistons")
        for i in range(6): a = 15 + 60*i; p = pc(c, a, 1.80, 0); order(tuple(p.to_2d()), ZD, zl, .165, 12, bands=(.42, .46), parts=3) if L == 3 else (raw.cyl(.20, .10, (p.x, p.y, ZD), "gold", 12, name="piston foot", smooth=0), raw.cyl(.165, .98, (p.x, p.y, ZD), "red", 12, name="piston cylinder"), raw.cyl(.20, .10, (p.x, p.y, ZD+.92), "gold", 12, name="piston collar", smooth=0), raw.cyl(.10, zl-ZD-.9, (p.x, p.y, ZD+.95), "gold", 10, name="piston rod"), raw.cyl(.19, .10, (p.x, p.y, zl-.10), "gold", 12, name="piston head", smooth=0))
        group("L2 Well"); raw.lathe([(1.52, ZD+.03), (1.24, ZD-.10), (0, ZD-.12)], 24, (*c, 0), "aether", name="tank glass", smooth=0); raw.annulus(None, 1.62, 1.46, .12, at((*c, ZD+.04)), "gold", n=24, name="well rim", bevel=0); lamp((*c, ZD+.9), "veil", 90)
    if L == 2:
        group("L2 Veilstones"); crystal((c[0], c[1], ZD-.10), (.03, -.02, 1), 1.76, .50, 1, 6, tip=.30, foot=.80, belly=.55, name="veilstone", set_=VEIL)
        for i in range(5): a = 72*i + 20; crystal(tuple(pc(c, a, .78, ZD-.10)), (C(a)*.22, Sn(a)*.22, 1), 1.20 + .28*(i % 2), .31, 2+i, 5, tip=.30, foot=.80, belly=.55, name="veilstone", set_=VEIL)
    if L == 3:
        group("L3 Great veilstone"); mover("great veilstone", ["L3 Great veilstone"], "spin", (*c, ZD+2.1), turn=52.0, bob=.07, beat=6.5); crystal((c[0], c[1], ZD+.22), (0, 0, 1), 3.80, 1.02, 5, 6, tip=.30, foot=.07, belly=.46, name="veilstone", set_=VEIL, turn=15, shards=True); lamp((c[0]-1.1, c[1]-1.1, ZD+2.2), "veil", 110)
        for k, (zz, turn, tk) in enumerate(((ZD+1.02, 22, 20), (ZD+2.72, -28, 20))): nm = f"L3 Lock {k+1}"; group(nm); mover(nm.lower(), [nm], "spin", (*c, zz), turn=turn); quarters(1.50, 1.24, .20, at((*c, zz)), "gold" if k else "dkiron", "lock ring", tk//4, .11); [raw.bar(pc(c, a, 1.00, zz), pc(c, a, 1.40, zz), .22, .17, "copper", "lock bolt") for a in (45, 135, 225, 315)]
    lid(zl, L)
def mains(L):
    """Iron mains carry the light from the strongroom to the coffers."""
    group("Aether mains"); r = (.095, .125, .15)[L-1]
    for s in (-1, 1):
        P = [tuple(pc(c, 270+s*33, 1.96, 7.06)), (s*1.62, -1.25, zr(1.62)+.34), (s*2.30, -2.45, zr(2.30)+.36), (s*2.62, YP, zr(2.62)+.36)]; raw.pipe(P, r, "dkiron", 14, .9, "gold", 8); raw.pipe([(s*2.62, YP, zr(2.62)+.36), (s*3.50, YP, zr(3.50)+.36)], r, "dkiron", 2, 2., "gold", 8, ends=False)
        for x in (2.62, 3.50): raw.cyl(r*1.02, .55, (s*x, YP, zr(x)-.10), "dkiron", 8, name="pipe"); raw.cyl(r*1.9, .12, (s*x, YP, zr(x)+.02), "gold", 10, name="flange", smooth=0); raw.lathe([(r*1.35, 0), (r*1.35, .10), (0, .16)], 8, (s*x, YP, zr(x)+.40), "gold", name="pipe cap", smooth=0)
        if L > 1: [raw.tube([spline(P, t-.045), spline(P, t+.045)], r*1.30, "aether", 8, "tank glass", smooth=0) for t in (.34, .62)]
def drive(L):
    """Two shafts on the roof, left and right of the strongroom, that turn the lid. They are as tall as it stands high."""
    zl = ZD + LIFT[L-1] + .22; r = (RL+.10)*TEETH/COGS
    for k, s in enumerate((-1, 1)):
        x, y = s*(RL+.10+r), c[1]; group("Drive shafts"); box(1.06, 1.06, .74, (x, y, 5.72), "bplate", 0, "gear box"); box(1.16, 1.16, .10, (x, y, 6.42), "dkiron", 0, "box lid"); raw.lathe([(.30, 0), (.30, .14), (.22, .22)], 10, (x, y, 6.50), "gold", name="shaft foot", smooth=0); zs = [6.62 + (zl-6.62)*i/L for i in range(L+1)]; [raw.cyl(.135, b-a, (x, y, a), "red", 10, name="drive shaft") for a, b in zip(zs, zs[1:])]
        for zz in [6.86] + zs[1:-1] + ([zl-.46] if L > 1 else []): raw.cyl(.19, .11, (x, y, zz-.055), "gold", 10, name="shaft ring", smooth=0)
        nm = f"Lid wheel {k+1}"; group(nm); mover(nm.lower(), [nm], "spin", (x, y, zl), turn=-70.0*TEETH/COGS); T = at((x, y, zl), rz=(180/TEETH if s > 0 else 0)); raw.annulus(None, r+.10, r-.30, .24, T, "copper", teeth=TEETH, depth=.21, name="lid wheel", bevel=0); [raw.bar(T @ V((-(r-.2)*C(a), -(r-.2)*Sn(a), 0)), T @ V(((r-.2)*C(a), (r-.2)*Sn(a), 0)), .15, .16, "copper", "wheel spoke") for a in (0, 90)]; raw.lathe([(.21, -.16), (.21, .16), (.13, .24), (0, .24)], 10, m="gold", T=T, name="gear hub", smooth=0)
def works():
    """The copper that turns the old door."""
    group("Door works"); y = -2.64; T = at((2.06, y, .98), rx=90); mover("door works", ["Door works"], "rock", (2.06, y, .98), (0, -1, 0), tilt=.5, beat=14.0); raw.annulus(None, .66, .40, .18, T, "copper", teeth=10, depth=.15, name="works gear", bevel=0); [raw.bar(T @ V((-.44*C(a), -.44*Sn(a), 0)), T @ V((.44*C(a), .44*Sn(a), 0)), .13, .12, "copper", "gear spoke", (0, -1, 0)) for a in (0, 60, 120)]; raw.lathe([(.18, -.10), (.18, .14), (.11, .20), (0, .20)], 10, m="gold", T=T, name="gear hub", smooth=0)
def vault(L):
    old("vault", KEEP, dict(oldbr="dkiron")); floor_(); house(L); mend(); strongroom(L); portico(L); mains(L); drive(L); works()
