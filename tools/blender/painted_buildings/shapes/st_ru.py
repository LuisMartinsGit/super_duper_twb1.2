"""Runai on ruin A: a caravanserai hung from balloons. A level hoists every floor and hangs a new, wider one underneath."""
from kits2 import *
from ruins import *
X, F, ZB = 4.12, .38, 4.20
HB = ZB-.82
RD = lambda r, d: ((r+d)/2**.5, (d-r)/2**.5)          # right and depth as the match camera sees them
PITCH_, BASE = 2.40, 1.74                              # floor to floor, height of the lowest floor
def float_beam(x, y, L, ax, sd, dz, tilt=0): mono(*((L, 1.12, .82) if ax == "x" else (1.12, L, .82)), (x, y, HB+dz), seed=sd, taper=.95, chips=3, name="floating beam", rx=tilt if ax == "x" else 0, ry=tilt if ax == "y" else 0)
def lift_glow(x, y, z, r=.36): cyl(r, .06, (x, y, z), "sun", 12, name="lift light")
def satellite(c, R, z, Rb, root=.70, gap=1.72, off=(0, 0)):
    k = 1/math.cos(math.pi/8); tier(c, R, z, 0, root=root); zb = z + gap + 1.36*Rb*.82; b = (c[0]+off[0], c[1]+off[1], zb); balloon(b, Rb, .82, 10); rope_net([(b, Rb*1.09, zb+.03), (c, R*1.04*k, z+.38)]); return zb
def bridge(a, b, sag=.35, w=.62):
    a, b = V(a), V(b); s = (b-a).cross(V((0, 0, 1))).normalized(); P = [a, a.lerp(b, .5) - V((0, 0, sag)), b]; silk([tuple(p) for p in P], [w, w, w], tuple(s), 0, 0, 0, "wood", 1, 14, False)
    for k in (-1, 1): tube([spline(P, i/8) + s*k*w*.5 + V((0, 0, .55)) for i in range(9)], .03, "wood", 5, "bridge rope"); [tube([spline(P, i/8) + s*k*w*.5, spline(P, i/8) + s*k*w*.5 + V((0, 0, .55))], .02, "wood", 4, "bridge post") for i in range(0, 9, 2)]
def A_ru(L):
    k8 = 1/math.cos(math.pi/8); c = RD(0, 1.10); w = RD(-.15, -3.30); zA = BASE + PITCH_*(L-1)
    group("Floating stones")            # what fell is lifted back into place and left hanging in the air
    mono(1.06, 1.06, 1.0, (-X, -3.85, .05), seed=33, snap=(.72, 30, 40), chips=3, name="stump", rx=5, ry=-6); mono(1.02, 1.02, 2.05, (-X, -3.85, 1.30), seed=34, taper=.92, chips=3, rz=8, ry=3, name="floating post"); lift_glow(-X, -3.85, 1.04)
    mono(1.0, 1.0, 1.05, (-X, 4.05, F+2.10), seed=61, taper=.94, chips=3, rz=-9, rx=4, name="floating post"); lift_glow(-X, 4.05, F+1.86); mono(1.0, 1.0, .62, (X, -3.85, F+2.66), seed=62, taper=.95, chips=3, rz=11, name="floating post"); lift_glow(X, -3.85, F+2.44)
    float_beam(X, 2.80, 2.55, "y", 44, .42, 2); float_beam(3.40, -3.85, 1.75, "x", 57, .66, 3)
    group("Oasis"); lathe([(1.22, 0), (1.22, .36), (1.0, .36), (1.0, .12)], 24, (*w, F), "sand", name="well rim"); cyl(1.0, .06, (*w, F+.20), "sun", 24, name="sun well"); lamp((*w, 1.3), "sun", 70); palm((-1.10, -1.25, F), 2.9, (-.30, -.30), 3); palm((-3.25, -.95, F), 2.4, (.20, -.35), 7, .85)
    [box(p, q, .04, (x, y, F+.02), "rug", 0, "rug", rz=r) for x, y, p, q, r in ((-1.75, -.75, 1.2, .8, 45), (-1.15, -2.0, .8, 1.1, 5))]; [lathe([(.05, 0), (.24, .05), (.24, .16), (.05, .22)], 8, (x, y, F+.05), "silk2", name="cushion", smooth=50) for x, y in ((-1.95, -.60), (-1.55, -.95), (-1.2, -2.3), (-1.15, -1.75))]
    group("Court lamps"); [(tube([(-3.62, y, HB+.02), (-3.40, y, 2.72)], .02, "wood", 4, "lamp cord"), crystal(.44, .15, (-3.40, y, 2.28), "sun", 6, name="lantern"), lamp((-3.35, y, 2.2), "sun", 58)) for y in (-2.45, .15, 2.75)[:2]]
    group("Market"); stall((-.55, -2.45, F), -90, 1.7, 1); stall((-2.85, -.35, F), 0, 1.5, 2); stall((-2.1, 3.0, F), 180, 1.6, 3); wagon((.55, -3.05, F), 10); [jar((-3.3+.30*i, .5-.22*(i % 2), F), .42+.1*(i % 2)) for i in range(3)]
    # the floors, lowest one last hung
    floors = [(zA, 2.02), (zA-PITCH_, 2.24), (zA-2*PITCH_, 2.46)][:L]; names = ("Hanging hall", "L2 Hanging hall", "L3 Hanging hall")
    for i, (z, R) in enumerate(floors):
        group(names[i]); tier(c, R, z, 1.98, root=.95 if i == L-1 else .36, roof=i > 0, op=.74); [rug_on(c, a, R*1.055, z+.42, .66, .62 if i < L-1 else .80, m) for a, m in (((180, "rug"), (270, "silk")) if i % 2 == 0 else ((225, "rug"), (315, "silk")))]; goods(c, R*.88, z+.12, 5+i, 6, 150+i*20, 330)
    group("Terrace awnings"); [awning(c, a, 2.02*.74+.10, 2.02, zA, 38, ph=a) for a in (180, 270)]
    Rb = 1.92; zb = zA + 3.00 + 1.36*Rb*.62; bc = (c[0] + RD(0, .50)[0], c[1] + RD(0, .50)[1]); group("Great balloon"); balloon((*bc, zb), Rb, .62, 12); rope_net([(bc, Rb*1.09, zb+.03)] + [(c, R*1.04*k8, z+.38) for z, R in floors])
    group("Silk"); Rh, zh = 2.18, 6.02; torus((*c, zh), Rh, .05, m="wood", n=40, name="silk hoop"); g = lambda a, z=zh: tuple(pc(c, a, Rh, z)); e = ZB+.10
    sail(g(184), g(226), (-X, -1.66, e), (-X, 1.45, e), .42, 6, .13, (-1, 0, 0), 1.05, ph=.3, seed=1); sail(g(268, 6.62), g(300, 6.62), (.86, -4.57, 6.07), (2.66, -4.57, 6.09), .06, 5, .10, (0, -1, 0), 1.75, ph=1.1, seed=7, border=.13); sail(g(322), g(2), (X, 1.90, e), (X, -1.15, e), .40, 5, .13, (1, 0, 0), .90, ph=.9, seed=4)
    ru_curtain((-1.22, -3.50), (1.22, -3.50), F+.10, F+4.36, .52, "silk2")
    group("Lit seal"); torus((.05, -4.55, 5.40), .40, .05, at((.05, -4.55, 5.40), rx=87), "sun", 28); torus((.05, -4.55, 5.40), .20, .045, at((.05, -4.55, 5.40), rx=87), "sun", 20)
    group("Rising sand"); [swirl((*w, F+.3), c, [2.62, 2.30, .35], 1.2+.2*j, zA+2.1, 1.15 + .35*(L-1) - .2*j, .085, 200+115*j) for j in range(1 + (L > 1))]
    c1, c2 = (-2.42, 2.28), (2.44, -1.72); z1, z2 = ((3.95, 4.05), (5.75, 6.25), (7.45, 8.35))[L-1]
    group("Hanging garden"); satellite(c1, 1.0, z1, .90, off=RD(-.12, .12)); cyl(.90, .16, (*c1, z1+.10), "leaf", 12, name="planting"); palm((c1[0]+.1, c1[1]+.05, z1+.2), 1.15, (-.12, -.20), 11, .52); [boulder(.18, (*tuple(pc(c1, a, .70, 0))[:2], z1+.22), 700+a, "leaf") for a in (10, 95, 170, 235, 300)]
    group("Hanging trade post"); satellite(c2, 1.0, z2, .90, off=RD(.12, .12)); goods(c2, .62, z2+.12, 21, 6); rug_on(c2, 225, 1.055, z2+.42, .56, .70, "silk")
    if L >= 2:
        q = V((*RD(4.35, .10), z2+.75)); group("L2 Cargo hoist"); tube([V((*c2, z2+.2)), V((*RD(3.6, .3), z2+.9)), q], .06, "wood", 6, "hoist arm"); tube([q, q-V((0, 0, 1.55))], .025, "wood", 4, "hoist rope"); box(.52, .52, .46, tuple(q-V((0, 0, 2.02))), "board", .03, "cargo", rz=20)
        group("L2 Bridges"); bridge(pc(c, 150, 2.05, zA+.15), pc(c1, 330, 1.0, z1+.15), .20); bridge(pc(c, 300, 2.05, zA+.15), pc(c2, 120, 1.0, z2+.15), .15)
        group("L2 Floating stones"); float_beam(-X, 2.92, 2.45, "y", 51, .55, 3); float_beam(-2.95, 4.05, 2.2, "x", 54, .75, 4); float_beam(X, -2.72, 2.40, "y", 53, .48, -2)
        group("L2 Silk"); sail(g(132), g(172), (-X+.15, 1.65, e+.06), (-1.35, 3.95, e+.10), .30, 5, .12, (-1, 1, 0), .95, ph=1.4, seed=2); sail(g(272), g(312), (3.95, -1.35, e+.10), (2.15, -3.0, 5.97), .30, 5, .12, (1, -1, 0), .90, ph=2.2, seed=3)
    if L >= 3:
        group("L3 Floating stones"); float_beam(2.95, 4.05, 2.2, "x", 55, .62, -3)
        group("L3 Ring of light"); sun_halo(c, 6.42, 3.28, stones=(196, 254, 318, 14, 76, 136)); lamp((*c, 6.4), "sun", 60, 1.2)
        group("L3 Silk"); u = lambda s: V((*bc, zb)) + V((*RD(s, -.05), 0)).normalized()*Rb*1.05; b1, b2 = V((*c1, z1+1.72+1.36*.9*.82)), V((*c2, z2+1.72+1.36*.9*.82))
        for s, t in ((-1, b1), (1, b2)): a, b = u(s), t + V((*RD(-s*.6, -.2), .35)); m_ = a.lerp(b, .5) - V((0, 0, .95)); silk([tuple(a), tuple(a.lerp(m_, .55) - V((0, 0, .15))), tuple(m_), tuple(b.lerp(m_, .45) - V((0, 0, .10))), tuple(b)], [.75, 1.0, 1.05, .9, .5], (.707, .707, 0), .05, 2, .25, "silk2", ph=s)
        [silk([RD(*p) + (z,) for p, z in zip(P, Z)], [.34, .52, .46, .30, .04], (0, 0, 1), .10, 2.4, .0, m=m, nu=3, nv=22, edge=False, ph=i) for i, (P, Z, m) in enumerate((([(1.9, 1.8), (2.9, 1.6), (3.9, 2.0), (4.7, 1.5), (5.2, 1.5)], [11.2, 11.0, 11.15, 10.8, 10.9], "silk"), ([(1.7, 2.4), (2.7, 2.7), (3.5, 2.4), (3.9, 2.8), (4.1, 2.7)], [11.9, 11.8, 12.0, 11.8, 11.9], "silk2")))]
