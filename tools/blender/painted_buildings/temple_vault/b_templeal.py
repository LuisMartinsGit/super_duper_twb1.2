"""The Temple of Ridan as Alanthor rebuilds it, 8 x 8 m: the old circle, its great stone, ring stone and altar where they always were. Over the altar hangs a crystal of golden light as tall as a house. It wants to rise; five great chains hold it down and toothed rings turn round it.
Round the back half stands a hall on red columns, in two wings with the great stone between them, and on the stone a sun wheel. The light that is drawn from the crystal runs through the paving and lifts the lintel over the gate."""
from kit_tv import *
c = (0, .10); Rr = 3.18                                              # the middle of the old circle, and how far its stones stand from it
KEEP = lambda g, nm: g in ("Underground base", "Old stones: circle", "Old stones: great stone", "Great mark", "Ring stone") or nm in ("altar stone", "altar slab", "path stone", "basin stone")
WINGS = ((104, 161), (19, 76)); FL = .44                            # the wings of the hall, from angle to angle, and its floor
ZC, ZK, RO = 6.95, 5.45, 2.02                                       # the middle of the turning rings, the collar, and the outer ring's radius
H = .70                                                             # the hall on Alanthor's columns is this much taller than the people's straw roof was
STONES = {249: 3.28, 291: 3.32, 178: 2.78, 2: 2.69}                 # the four free stones of the circle: angle, height

def court():
    """Dressed stone round the old ring, with channels of light let into it."""
    group("Court"); z = .085
    for r0, r1, n, a0, a1 in ((1.50, 2.34, 4, 166, 270-23), (1.50, 2.34, 4, 270+23, 374), (2.46, 3.86, 4, 166, 270-13.5), (2.46, 3.86, 4, 270+13.5, 374)):
        for i in range(n): b0, b1 = a0 + (a1-a0)*i/n + .5, a0 + (a1-a0)*(i+1)/n - .5; sector(r1, r0, .22, at((*c, z-.11 - .012*((i*3) % 2)), rz=0), b0, b1, "stone2" if (i + (r0 > 2)) % 2 else "ashlar", n=3, name="paving", bevel=0)
    for a0, a1 in ((166, 247), (293, 374)): inlay_ring(c, 2.40, .11, a0, a1, z-.005)
    for a in (249, 291, 178, 2): p, q = pc(c, a, 1.46, 0), pc(c, a, 2.80, 0); inlay(p, q, .12, z+.004)
def altar():
    group("Altar light"); zt = .866; raw.lathe([(.60, zt-.05), (.60, zt+.07), (.46, zt+.12), (.40, zt+.34), (.56, zt+.46), (.56, zt+.55), (.44, zt+.55)], 14, (*c, 0), "dkiron", name="lens stand", smooth=0); [raw.lathe([(r, z), (r, z+.07)], 14, (*c, 0), "gold", name="stand ring", smooth=0) for r, z in ((.63, zt+.01), (.59, zt+.47))]
    raw.lathe([(.45, zt+.50), (.33, zt+.62), (0, zt+.68)], 14, (*c, 0), "sunray", name="altar light", smooth=40)
    raw.lathe([(.22, zt+.60), (.13, 2.2), (.085, 3.1), (.05, 3.95)], 8, (*c, 0), "sunray", name="beam of light", smooth=60)
    lamp((c[0], c[1]-.5, 1.9), "holy", 60); lamp((c[0], c[1]+.6, 2.6), "holy", 46)
def sun():
    """The crystal, its collar and the rings that turn round it."""
    group("Sun crystal"); mover("sun crystal", ["Sun crystal"], "spin", (*c, 6.5), turn=48.0); crystal((c[0], c[1], 3.75), (0, 0, 1), 5.50, 1.00, 3, 6, tip=.30, foot=.07, belly=.50, name="sun crystal", set_=SUN, turn=8, shards=True)
    lamp((c[0]-1.0, c[1]-1.0, 7.1), "holy", 90); lamp((c[0]+.6, c[1]+1.2, 6.1), "holy", 60)
    group("Collar"); z = ZK; [(kit_ol.sector([(1.00, z-.12), (1.00, z+.12), (.86, z+.20), (.66, z+.12)], 90*k, 90*k+90, "dkiron", "collar", at((*c, 0)), 5, z-.18), sector(1.055, .98, .11, at((*c, z)), 90*k, 90*k+90, "gold", n=5, name="collar band", bevel=0)) for k in range(4)]
    for a in range(20, 380, 60): raw.tube([pc(c, a, .84, z+.10), pc(c, a, 1.04, z+.44), pc(c, a, 1.09, z+.92), pc(c, a, 1.00, z+1.22)], [.080, .075, .062, .022], "gold", 6, "claw", smooth=30)
    for nm, R, w, t, tk, rx, rz, turn, m in (("outer ring", RO, .28, .18, 24, 17, 40, 36, "dkiron"), ("inner ring", 1.56, .19, .15, 0, -28, 65, -26, "gold")):
        group("Sun " + nm); T = at((*c, ZC), rz=rz, rx=rx); ax = T.to_3x3() @ V((0, 0, 1)); mover("sun " + nm, ["Sun " + nm], "spin", (*c, ZC), tuple(ax), turn=turn); quarters(R, R-w, t, T, m, "great ring", tk//4, .11)
        if tk: quarters(R-.135, R-w+.035, t*1.22, T, "player", "ring enamel")
        for k in range(4 if tk else 2): a = k*(90 if tk else 180); raw.lathe([(.16*C(b), .16*Sn(b)) for b in range(-90, 91, 30)], 8, m="gold", T=T @ Matrix.Translation(((R-w/2)*C(a), (R-w/2)*Sn(a), 0)), name="ring stud", smooth=40)
def anchors():
    """Brass on the four free stones of the circle, and the chains from there to the collar."""
    for a, zt in STONES.items():
        group("Stone caps"); p = pc(c, a, Rr, zt-.06); w, d = (.84, .60); rz = a+90; gate_ = a in (249, 291)
        box(w+.12, d+.10, .15, (p.x, p.y, zt-.62), "dkiron", 0, "stone strap", rz=rz); box(w+.04, d+.04, .18, (p.x, p.y, zt-.05), "dkiron", 0, "stone cap", rz=rz); box(w-.18, d-.12, .11, (p.x, p.y, zt+.13), "gold", 0, "stone cap", rz=rz)
        if gate_: raw.lathe([(.27, 0), (.27, .08), (.20, .13), (0, .16)], 10, (p.x, p.y, zt+.23), "sunray", name="lens", smooth=30); lamp((p.x, p.y-.25, zt+.45), "holy", 9)
        else: emitter((p.x, p.y, zt+.23), .24, .34, W=10)
        group("Chains"); d_ = (V((*c, 0)) - V((p.x, p.y, 0))).normalized(); s = V((*c, ZK)) - d_*1.02; e = V((p.x, p.y, zt+.02)) + d_*.42; raw.lathe([(.12, -.11), (.12, .11)], 8, m="dkiron", T=frame(e, (-d_.y, d_.x, 0), d_), name="chain lug", smooth=0); chain(e, s, sag=.10, s=.38, w=.21, r=.043); raw.lathe([(.11, -.10), (.11, .10)], 8, m="gold", T=frame(s, (-d_.y, d_.x, 0), d_), name="chain lug", smooth=0)
    group("Chains"); e, s = V((0, 3.04, 5.0)), V((c[0], c[1]+1.02, ZK)); chain(e, s, sag=.12, s=.38, w=.21, r=.043); raw.lathe([(.12, -.11), (.12, .11)], 8, m="dkiron", T=frame(e, (1, 0, 0), (0, -1, 0)), name="chain lug", smooth=0)
def gate():
    """The lintel over the entrance does not touch the stones below it."""
    group("Floating lintel"); y, z = pc(c, 249, Rr, 0).y, 4.02; mover("floating lintel", ["Floating lintel"], "bob", (0, y, z), beat=7.0, bob=.05); box(3.10, .66, .58, (0, y, z), "ashlar", 0, "lintel"); box(3.24, .78, .12, (0, y, z+.58), "stone2", 0, "lintel cap"); box(2.56, .52, .06, (0, y, z+.70), "player", 0, "lintel top"); [box(2.70, .09, .10, (0, y+s*.30, z+.70), "dkiron", 0, "lintel rail") for s in (-1, 1)]; box(2.86, .46, .07, (0, y, z-.07), "sunray", 0, "lifting light"); lamp((0, y-.5, z-.2), "holy", 14)
    for s in (-1, 1): box(.22, .74, .66, (s*1.50, y, z-.04), "dkiron", 0, "lintel shoe"); box(.66, .72, .34, (s*.92, y, z+.12), "player", 0, "lintel panel"); box(.16, .72, .34, (s*1.56, y, z+.70), "dkiron", 0, "lintel horn"); box(.19, .76, .07, (s*1.56, y, z+1.04), "gold", 0, "lintel horn")
    T = at((0, y-.36, z+.34), rx=90); sungear(T, .56, 12, .19, .12, .14); raw.lathe([(.25, -.02), (.25, .05), (.17, .11), (0, .14)], 12, m="sunray", T=T, name="lens", smooth=40); T = at((0, y+.36, z+.34), rx=-90); sungear(T, .56, 12, .19, .12, .14); raw.lathe([(.25, -.02), (.25, .05), (.17, .11), (0, .14)], 12, m="sunray", T=T, name="lens", smooth=40)
    group("Banners"); [cloth((pc(c, a, Rr, 0).x, pc(c, a, Rr, 0).y - .44, 2.62), (1, 0, 0), (0, 0, -1), .68, 1.80) for a in (249, 291)]
def wing(a0, a1, k):
    """One wing of the hall."""
    c0, c1 = a0 + 3.4, a1 - 3.4; A = [c0 + (c1-c0)*i/2 for i in range(3)]; am = (a0+a1)/2; z1 = 3.72 + H; group("Hall")
    [arc_wall(c, 3.94, 3.94-r, a0-3, a1+3, -.10, z, m, "hall floor", 5) for r, z, m in ((1.72, .16, "stone2"), (1.90, .30, "ashlar"), (2.06, FL, "stone2"))]                    # three steps
    arc_wall(c, 3.80, .22, a0, a1, FL, 1.70, "wstone", "hall wall", 5); arc_wall(c, 3.74, .16, a0, a1, 1.70, z1+.28, "cream", "hall wall", 5); arc_wall(c, 3.86, .32, a0, a1, 1.64, 1.80, "stone2", "string course", 5); arc_band(c, 3.76, a0, a1, z1-.34, .20, .05, 5)
    group("Columns"); [order(tuple(pc(c, a, 2.30, 0).to_2d()), FL, z1, .215) for a in A]; [order(tuple(pc(c, a, 3.80, 0).to_2d()), .10, z1+.23, .165) for a in (a0+.8, am, a1-.8)]
    group("Hall"); arc_wall(c, 2.52, .44, a0-1, a1+1, z1-.02, z1+.20, "redd", "hall beam", 5); arc_wall(c, 3.92, .30, a0-1, a1+1, z1+.20, z1+.36, "redd", "hall beam", 5)
    for q in (.25, .75): a = a0 + (a1-a0)*q; lattice(tuple(pc(c, a, 3.735, 2.25)), a+90, .64, 1.30, "warm", 2)
    group("Hall lamps")
    for q in (.27, .73): a = a0 + (a1-a0)*q; T = frame(pc(c, a, 3.54, 1.22), (0, 0, 1), (-C(a), -Sn(a), 0)); raw.lathe([(.36, 0), (.36, .10), (.28, .14)], 12, m="gold", T=T, name="lamp rim", smooth=0); raw.lathe([(.28, .13), (.18, .20), (0, .23)], 12, m="sunray", T=T, name="lens", smooth=40); lamp(tuple(pc(c, a, 2.95, 1.5)), "holy", 12)
    group("Hall banners"); [cloth(tuple(pc(c, a0 + (a1-a0)*q, 2.30, z1-.10)), (-Sn(a0 + (a1-a0)*q), C(a0 + (a1-a0)*q), 0), (0, 0, -1), .54, 1.45) for q in (.27, .73)]; cloth(tuple(pc(c, a0 + (a1-a0)*.5, 3.80+.24, 3.85)), (-Sn(am), C(am), 0), (0, 0, -1), .56, 1.70)
    z = z1 + .08; group("Lower roof"); arc_roof(c, a0-3.5, a1+3.5, 4, 1.88, z, 2.98, z+.92, 0); arc_rim(c, a0-3.5, a1+3.5, 4, 1.88, z, 2.98, z+.92); arc_roof(c, a0-3.5, a1+3.5, 4, 3.52, z+.62, 3.92, z+.22, 1)
    group("Gallery"); g = z1 + .58; arc_wall(c, 3.58, .66, a0+1.5, a1-1.5, g, g+1.22, "cream", "gallery wall", 5); [box(.13, .13, 1.0, tuple(pc(c, a, r, g+.32)), "red", 0, "wall post", rz=a+90) for a in (a0+2.5, am, a1-2.5) for r in (2.90, 3.60)]
    for q in (.26, .74): a = a0 + (a1-a0)*q; lattice(tuple(pc(c, a, 2.915, g+.52)), a-90, .50, .44, "warm", 2); lattice(tuple(pc(c, a, 3.585, g+.52)), a+90, .50, .44, "warm", 2)
    u = z1 + 1.84; group("Upper roof"); arc_roof(c, a0-2.5, a1+2.5, 4, 2.46, u, 3.26, u+.80, 0); arc_rim(c, a0-2.5, a1+2.5, 4, 2.46, u, 3.26, u+.80, .12, .42); arc_roof(c, a0-2.5, a1+2.5, 4, 3.26, u+.80, 3.935, u+.04, 1); arc_rim(c, a0-2.5, a1+2.5, 4, 3.935, u+.04, 3.26, u+.80, .12, .42); arc_ridge(c, a0-2.5, a1+2.5, 4, 3.26, u+.86)
    group("Hall ends")                                                                                              # the two gables: a door, the owner's cloth over it, a lit window above
    for a, s in ((a0, -1), (a1, 1)):
        q = lambda r, z, o=0.0: pc(c, a, r, z) + V((-Sn(a), C(a), 0))*s*o; o = V((-Sn(a), C(a), 0))*s; rz = math.degrees(math.atan2(o.y, o.x)) + 90; t = V((C(a), Sn(a), 0))
        poly([q(2.10, FL), q(3.78, FL), q(3.78, z1+.03), q(2.10, z1+.03)], "cream", "end wall", .10); poly([q(2.04, z1+.03), q(3.90, z1+.23), q(3.56, z1+.64), q(2.94, z1+.90)], "cream", "end gable", .10); poly([q(2.90, g), q(3.58, g), q(3.58, g+1.25), q(2.90, g+1.25)], "cream", "end wall", .10); poly([q(2.60, u), q(3.86, u), q(3.26, u+.68)], "cream", "end gable", .10)
        [raw.bar(q(r, FL, .04), q(r, z1+.06, .04), .20, .20, "red", "wall post") for r in (2.16, 3.72)]; raw.bar(q(2.04, z1+.02, .06), q(3.90, z1+.16, .06), .16, .20, "redd", "end beam"); raw.bar(q(2.55, u, .06), q(3.92, u, .06), .12, .14, "redd", "end beam")
        box(1.12, .10, 2.02, tuple(q(2.95, FL, .02)), "black", 0, "door frame", rz=rz); [box(.46, .10, 1.86, tuple(q(2.95 + g_*.24, FL+.02, .07)), "red", 0, "door leaf", rz=rz) for g_ in (-1, 1)]; [box(1.0, .06, .11, tuple(q(2.95, FL+h, .13)), "gold", 0, "door strap", rz=rz) for h in (.24, 1.54)]; box(1.24, .24, .14, tuple(q(2.95, FL+2.02, .07)), "gold", 0, "door hood", rz=rz)
        cloth(tuple(q(2.95, z1-.06, .20)), tuple(t), (0, 0, -1), .78, 1.35); lattice(tuple(q(3.24, g+.48, .005)), rz, .34, .42, "warm", 1)
def great():
    """The sun wheel on the great stone."""
    group("Stone yoke"); y = 3.42; [box(1.24, .98, .17, (0, y, z), "dkiron", 0, "stone strap") for z in (3.28, 4.86)]; box(1.06, .84, .22, (0, y, 5.42), "dkiron", 0, "stone cap"); box(.80, .62, .16, (0, y, 5.64), "gold", 0, "stone cap"); zw = 7.90
    for s in (-1, 1): raw.bar((s*.36, y, 5.72), (s*.17, y, zw), .23, .26, "red", "wheel fork"); [raw.bar((s*(.36-.19*k), y, 5.72+2.18*k), (s*(.36-.19*(k+.07)), y, 5.72+2.18*(k+.07)), .31, .34, m, "fork shoe") for k, m in ((.015, "gold"), (.34, "black"))]
    T = at((0, y-.10, zw), rx=90); group("Sun wheel"); mover("sun wheel", ["Sun wheel"], "spin", (0, y-.10, zw), (0, -1, 0), turn=60.0); sungear(T, 1.46, 12, .50, .17, .22); raw.annulus(None, .74, .60, .24, T, "dkiron", n=24, name="wheel hoop", bevel=0); [raw.bar(T @ V((.24*C(a), .24*Sn(a), 0)), T @ V((.66*C(a), .66*Sn(a), 0)), .10, .12, "gold", "wheel spoke", (0, -1, 0)) for a in range(15, 375, 60)]
    raw.lathe([(.36, -.10), (.36, .12), (.29, .17)], 14, m="gold", T=T, name="lens rim", smooth=0); raw.lathe([(.29, .13), (.19, .20), (0, .24)], 14, m="sunray", T=T, name="lens", smooth=40); raw.lathe([(.29, -.13), (.19, -.20), (0, -.24)], 14, m="sunray", T=T, name="lens", smooth=40); lamp((0, y-.8, zw), "holy", 24)
    # the shaft from the wheel to the outer ring: its pinion turns the ring that holds the light in
    n = (at((0, 0, 0), rz=40, rx=17).to_3x3() @ V((0, 0, 1))); e = V((0, 1, -n.y/n.z)).normalized(); p = V((*c, ZC)) + e*(RO+.36); group("Stone yoke"); raw.tube([(0, 3.10, 5.62), (0, 2.78, 6.35), (0, 2.60, 6.80), tuple(p - n*.10)], .115, "dkiron", 8, "drive arm", smooth=30); raw.tube([(0, 2.90, 6.05), (0, 2.86, 6.16)], .19, "gold", 8, "arm ring", smooth=0); raw.lathe([(.17, -.24), (.17, -.12), (.12, -.08)], 8, m="dkiron", T=frame(p, (1, 0, 0), n), name="pinion seat", smooth=0)
    group("Ring pinion"); mover("ring pinion", ["Ring pinion"], "spin", tuple(p), tuple(n), turn=-36*6/24); T = frame(p, (1, 0, 0), n); raw.annulus(None, .50, .24, .17, T, "copper", teeth=6, depth=.13, name="pinion", bevel=0); raw.lathe([(.25, -.10), (.25, .11), (.13, .17), (0, .17)], 10, m="gold", T=T, name="gear hub", smooth=0)
    group("Mast"); raw.lathe([(.17, 0), (.20, .08), (.11, .20), (.07, .34)], 10, (0, y+.10, zw+.02), "gold", name="finial", smooth=0); raw.cyl(.045, 1.75, (0, y+.10, zw), "dkiron", 7, name="mast"); [torus((0, y+.10, zw+1.36+.15*i), .17-.03*i, .022, m="copper", n=14, k=5, name="mast coil") for i in range(3)]; raw.lathe([(0, 0), (.09, .08), (.11, .18), (.06, .32), (0, .38)], 8, (0, y+.10, zw+1.78), "aether", name="mast lamp", smooth=0)
def temple(L=1):
    old("temple", KEEP, dict(goldd="sunray", goldh="sunray")); court(); altar(); sun(); anchors(); gate(); [wing(a0, a1, k) for (a0, a1), k in zip(WINGS, (-1, 1))]; great()
