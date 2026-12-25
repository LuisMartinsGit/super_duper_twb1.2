"""Ruin A, second pass. Each fortress is one engine that grows upwards; a level adds height and machinery, never corner towers."""
from kits2 import *
from ruins import *
import states
from states import mend
X, F, ZB = 4.12, .38, 4.20
HB = ZB-.82                       # underside of the beams

# ═══ Alanthor: a celestial engine in a Roman rotunda ═══
def A_al(L):
    XW, YB, c = X-.12, 3.93, (0, .42); ys = (-3.85, -1.15, 1.45, 4.05)
    group("Infill walls"); mend(-X, 4.05, F+1.55, F+3.02, .84); mend(X, -3.85, F+2.1, F+3.02, .84)
    for s in (-1, 1):
        for i in range(3): a, b = (s*XW, ys[i]+.45), (s*XW, ys[i+1]-.45); al_arcade(*((a, b) if s > 0 else (b, a)), F, F+3.0, 1, .36)
    for a, b in ((-X, -1.35), (-1.35, 1.35), (1.35, X)): al_arcade((b-.45, YB), (a+.45, YB), F, F+3.0, 1, .36)
    for s in (-1, 1): al_arcade((s*3.07-.52, -3.70), (s*3.07+.52, -3.70), F, F+3.0, 1, .36)
    group("Battlements")
    for s in (-1, 1): a, b = (s*X, -3.35), (s*X, 3.55); al_merlons(*((a, b) if s > 0 else (b, a)), ZB, .32, step=1.35, w=.66)
    al_merlons((3.35, 4.05), (-3.35, 4.05), ZB, .32, step=1.35, w=.66); [al_merlons((s*3.45-.75, -3.85), (s*3.45+.75, -3.85), ZB, .30, step=.8) for s in (-1, 1)]
    group("Gate"); al_arcade((-1.25, -3.30), (1.25, -3.30), F, F+4.4, 1, .5, .60, .60, False); al_door((0, -3.42, F), 1.3, 2.2); [column((s*.98, -3.98, F), 4.36, .16, "wall", 12) for s in (-1, 1)]
    xs = [-3.05 + 6.1*i/20 for i in range(21)]; lo = lambda x: 6.18 + .46*(abs(x)/3.05)**3.4; slab([(x, lo(x)) for x in xs] + [(x, lo(x)+.24+.05*abs(x)/3) for x in reversed(xs)], .78, at((0, -3.72, 0)), "brass", .03, "swept cap beam"); slab([(x, lo(x)+.25+.05*abs(x)/3) for x in xs] + [(x, lo(x)+.34+.05*abs(x)/3) for x in reversed(xs)], .84, at((0, -3.72, 0)), "roof", .01, "cap ridge"); [box(.36, .50, .34, (s*1.86, -3.72, 5.90), "wall", .02, "cap post") for s in (-1, 1)]
    torus((.05, -4.55, 5.40), .47, .055, at((.05, -4.55, 5.40), rx=87), "aether", 28); annulus((.05, -4.53, 5.40), .66, .53, .07, at((.05, -4.52, 5.40), rx=87), "brass", teeth=14, depth=.07)
    group("Rotunda"); al_tholos(c, 2.60, F, 1.50, 4.35, 12, .17); lathe([(2.10, 0), (2.10, 1.35), (1.92, 1.42)], 32, (*c, 4.42), "wall", name="upper drum")
    for i in range(8): q = pc(c, i*45+22.5, 2.10, 4.95); box(.30, .10, .55, tuple(q), "aether", 0, "slit window", rz=i*45+112.5)
    group("Iris roof"); petals(c, 8, 1.90, 5.92, 3.15, 4.98, .40, .90)
    group("Temple of the core"); lathe([(1.86, 0), (1.86, .10), (1.70, .10), (1.70, .20), (1.56, .20), (1.56, .28)], 32, (*c, 5.78), "wall", name="temple steps"); core(c, 5.92, 1.50, .52); [column(tuple(pc(c, i*45+22.5, 1.36, 6.04)), 1.28, .125, "wall", 12) for i in range(8)]
    lathe([(1.12, 0), (1.58, 0), (1.62, .10), (1.62, .20), (1.72, .26), (1.72, .34), (1.20, .40), (1.05, .62), (.70, .82), (.42, .90), (.42, .98), (.30, .98)], 32, (*c, 7.28), "wall", name="temple roof"); [tube([pc(c, i*45+22.5, r, 7.28+z+.03) for r, z in ((1.66, .34), (1.20, .40), (1.05, .62), (.70, .82), (.42, .92))], .045, "brass", 5, "dome rib", cap=False) for i in range(8)]; torus((*c, 8.26), .38, .06, m="brass", n=20); crystal(.62, .19, (*c, 8.06), "aether", 6)
    torus((*c, 6.66), 1.98, .06, at((*c, 6.66), rz=20, rx=9), "brass", 40); [shard(at((*c, 6.66), rz=20, rx=9) @ V((1.98*C(a), 1.98*Sn(a), -.20)), .42, .12) for a in (0, 120, 240)]
    group("Aether mains"); [conduit([(s*1.30, c[1]-1.62, 5.25), (s*1.72, -2.0, 6.30), (s*1.86, -2.95, 6.60), (s*1.86, -3.30, 6.02)], .13, 3) for s in (-1, 1)]
    if L >= 2:
        z = 7.42; group("L2 Drive ring"); annulus((*c, z), 2.50, 1.78, .34, None, "brass", teeth=26, depth=.20); torus((*c, z), 2.12, .06, m="aether", n=48); torus((*c, z+.20), 1.80, .06, m="trim", n=44)
        for i in range(4): a = 22.5+90*i; rib(c, a, [(2.72, 4.55), (3.02, 5.60), (2.86, 6.55), (2.20, 7.30)], (.19, .13), "wall"); piston(pc(c, a+13, 2.62, 5.35), pc(c, a+13, 2.18, 7.26), .12)
        q = pc(c, 205, 3.02, z); annulus(tuple(q), .74, .16, .30, None, "brass", teeth=10, depth=.18); tube([(q.x, q.y, 4.75), (q.x, q.y, z+.32)], .13, "silver", 10, "pinion shaft"); lathe([(.36, 0), (.36, .55), (.22, .66)], 12, (q.x, q.y, 4.75), "brass", name="gearbox")
        group("L2 Coil tower"); lathe([(1.34, 0), (1.34, .16), (1.05, .30), (1.05, .36)], 24, (*c, 8.02), "wall", name="coil base"); cyl(.30, 1.65, (*c, 8.20), "aether", 12, name="charged rod"); coil((*c, 8.56), 1.10, .115, 4, .34); [tube([pc(c, i*60+30, 1.18, 8.2), pc(c, i*60+30, 1.05, 9.82)], .05, "silver", 6, "tie rod") for i in range(6)]
        lathe([(1.16, 0), (1.20, .12), (.80, .24), (.46, .30)], 24, (*c, 9.76), "brass", name="cradle seat"); [rib(c, i*60, [(.52, 9.92), (1.02, 10.05), (1.20, 10.45), (1.02, 10.95)], (.12, .035), "brass") for i in range(6)]; crystal(1.05, .24, (*c, 9.95), "aether", 6)
        group("L2 Aether mains"); [conduit([tuple(pc(c, a, 2.10, z+.02)), tuple(pc(c, a, 3.05, z+.55)), (s*3.95, y*.93, 6.6), (s*X, y, ZB+.02)], .13, 4) for a, s, y in ((52, 1, 4.05), (128, -1, 4.05), (180, -1, .15), (0, 1, .15))]
        for s in (-1, 1): box(.20, 7.0, .12, (s*3.86, .1, ZB-.02), "brass", .01, "aether rail"); box(.09, 7.0, .05, (s*3.86, .1, ZB+.10), "aether", 0, "aether rail light")
    if L >= 3:
        z = 11.62; group("L3 Celestial crown"); crystal(2.95, .60, (*c, 10.18), "aether", 6, .60); T = at((*c, z), rz=-52, rx=58); dial((*c, z), 1.98, T, .34); torus((*c, z), 1.52, .065, at((*c, z), rz=35, rx=70), "brass", 44); torus((*c, z), 1.18, .05, at((*c, z), rz=10, rx=14), "silver", 40)
        for i in range(4): a = 67.5+90*i; rib(c, a, [(2.14, 7.55), (2.72, 8.75), (2.66, 10.1), (2.02, 11.35)], (.17, .07), "brass"); piston(pc(c, a-12, 2.16, 7.62), pc(c, a-12, 2.58, 9.2), .11)
        [shard(pc(c, i*60+12, 2.55, 11.9 + .55*math.sin(i*2.2)), .62, .15, tilt=12*math.sin(i), rz=i*40) for i in range(6)]
        annulus((*c, 9.72), 1.72, 1.34, .16, None, "brass", teeth=20, depth=.11)
        group("L3 Wall wards")
        for x, y in ((-X, -1.15), (-X, 1.45), (-X, 4.05), (X, -3.85), (X, -1.15), (X, 1.45), (X, 4.05), (-1.35, 4.05), (1.35, 4.05), (-X, -3.85)): x2, y2 = x*.955, y*.955; torus((x2, y2, ZB+.98), .30, .035, m="brass", n=18); crystal(.74, .15, (x2, y2, ZB+.62), "aether", 6)

# ═══ Runai: a market whose upper rooms hang from balloons ═══
def float_beam(x, y, L, ax, sd, dz, tilt=0): mono(*((L, 1.12, .82) if ax == "x" else (1.12, L, .82)), (x, y, HB+dz), seed=sd, taper=.95, chips=3, name="floating beam", rx=tilt if ax == "x" else 0, ry=tilt if ax == "y" else 0)
def lift_glow(x, y, z, r=.34): cyl(r, .05, (x, y, z), "sun", 12, name="lift light")
def lifted(c, R, z, h, off, Rb, tall, gap=.30, **k):
    """A section of the building and the balloon that carries it; off = how far the balloon trails behind it."""
    hang_room(c, R, z, h, **k); top = z + (h or 1.5) + .44; B = (c[0]+off[0], c[1]+off[1], top + gap + 1.36*Rb*tall + .5); onion(B, Rb, tall=tall); rigging(B, Rb, c, R*1.05/math.cos(math.pi/8), z+.34, a0=22.5); return B
def bridge(a, b, sag=.35, w=.62):
    a, b = V(a), V(b); s = (b-a).cross(V((0, 0, 1))).normalized(); P = [a, a.lerp(b, .5) - V((0, 0, sag)), b]; silk([tuple(p) for p in P], [w, w, w], tuple(s), 0, 0, 0, "wood", 1, 14, False)
    for k in (-1, 1): tube([spline(P, i/8) + s*k*w*.5 + V((0, 0, .55)) for i in range(9)], .028, "wood", 5, "bridge rope"); [tube([spline(P, i/8) + s*k*w*.5, spline(P, i/8) + s*k*w*.5 + V((0, 0, .55))], .02, "wood", 4, "bridge post") for i in range(9)]
RD = lambda r, d: ((r+d)/2**.5, (d-r)/2**.5)          # right and depth as the match camera sees them
def A_ru(L):
    group("Floating stones")            # old magic: what fell is lifted back into place and left hanging in the air
    mono(1.06, 1.06, 1.0, (-X, -3.85, .05), seed=33, snap=(.72, 30, 40), chips=3, name="stump", rx=5, ry=-6); mono(1.02, 1.02, 2.05, (-X, -3.85, 1.22), seed=34, taper=.92, chips=3, rz=8, ry=3, name="floating post"); lift_glow(-X, -3.85, 1.02)
    mono(1.0, 1.0, 1.05, (-X, 4.05, F+2.10), seed=61, taper=.94, chips=3, rz=-9, rx=4, name="floating post"); lift_glow(-X, 4.05, F+1.86); mono(1.0, 1.0, .62, (X, -3.85, F+2.62), seed=62, taper=.95, chips=3, rz=11, name="floating post"); lift_glow(X, -3.85, F+2.44)
    float_beam(X, 2.80, 2.55, "y", 44, .42, 2); float_beam(-X, -2.72, 2.45, "y", 52, .52, -3); float_beam(3.40, -3.85, 1.75, "x", 57, .62, 3)
    c1, c2, c2b, c3 = RD(-.05, -.55), RD(2.75, .75), RD(-2.95, .55), RD(-.10, 2.95); w = RD(-.2, -3.45)
    group("Oasis"); lathe([(1.18, 0), (1.18, .34), (.98, .34), (.98, .12)], 24, (*w, F), "sand", name="well rim"); cyl(.98, .06, (*w, F+.14), "sun", 24, name="sun well"); palm((-3.15, -1.0, F), 2.6, (.15, -.35), 3); palm((-1.05, -2.55, F), 2.5, (-.25, .20), 7, .9)
    group("Market"); stall((2.95, -2.35, F), 72, 1.6, 1); stall((-3.0, .55, F), -90, 1.8, 2); stall((2.95, .55, F), 90, 1.8, 5); stall((-1.0, 2.95, F), 180, 1.8, 3); stall((1.3, 2.95, F), 180, 1.7, 4); wagon((.25, -3.05, F), 10); [jar((-3.25+.30*i, -3.25+.22*(i % 2), F), .42+.1*(i % 2)) for i in range(3)]; [box(p, q, .03, (x, y, F+.02), "rug", 0, "rug", rz=r) for x, y, p, q, r in ((-2.3, .5, 1.1, 1.7, 8), (.6, .9, 1.7, 1.1, -14), (2.0, 1.6, 1.2, 1.2, 20))]
    group("Hanging market hall"); lifted(c1, 1.95, 3.95, 1.35, RD(0, .35), 1.42, .80)
    group("Silk"); g = lambda a, r=2.05, z=4.22: tuple(pc(c1, a, r, z))
    shade(g(160), g(212), (-X-.45, -1.85, 4.30), (-X-.45, 2.05, 4.28), .30, 6, ph=.4, tail=.8); shade(g(236), g(262), (-1.55, -4.20, 5.95), (-X+.3, -4.25, 4.95), .42, 4, stripes=5, scallop=1, tail=.7); shade(g(72), g(122), (-1.75, 4.45, 4.30), (1.80, 4.45, 4.30), .45, 6, ph=1.1); shade(g(312), g(18), (X+.42, 1.95, 4.32), (X+.42, -1.75, 4.32), .55, 6, ph=2.0)
    [silk([(s*1.15, -4.42, 5.78), (s*1.40, -4.62, 4.5), (s*1.72, -4.60, 3.1), (s*1.58, -4.72, 1.25)], [.62, .80, .66, .30], (1, 0, 0), .06, 1.7, ph=s) for s in (-1, 1)]
    if L >= 2:
        group("L2 Floating stones"); float_beam(-X, 2.92, 2.45, "y", 51, .60, 3); float_beam(-3.40, -3.85, 1.75, "x", 56, .95, -4); float_beam(X, -2.72, 2.40, "y", 53, .50, -2)
        group("L2 Hanging trade house"); lifted(c2, 1.48, 6.05, 1.30, RD(.15, .35), 1.45, .86)
        group("L2 Hanging garden"); lifted(c2b, 1.28, 5.35, 0, RD(-.15, .30), 1.10, .84); cyl(1.05, .16, (*c2b, 5.42), "leaf", 12, name="planting"); palm((c2b[0]-.2, c2b[1]-.25, 5.5), 1.15, (-.25, -.25), 11, .62); [boulder(.20, (*tuple(pc(c2b, a, .85, 0))[:2], 5.55), 700+a, "leaf") for a in (10, 95, 170, 300)]
        group("L2 Bridges"); bridge(pc(c1, 330, 1.95, 4.20), pc(c2, 200, 1.42, 6.25), .15); bridge(pc(c1, 110, 1.95, 4.20), pc(c2b, 300, 1.25, 5.50), .12)
        group("L2 Silk"); h = lambda a, r=1.55, z=6.32: tuple(pc(c2, a, r, z)); shade(h(222), h(268), (3.30, -4.30, 5.45), (.60, -4.32, 6.05), .30, 5, ph=.7, tail=.6); shade(h(300), h(10), (X+.45, .60, 4.95), (X+.45, -3.60, 4.95), .25, 6, ph=1.9, tail=.6)
        k = lambda a, r=1.36, z=5.62: tuple(pc(c2b, a, r, z)); shade(k(140), k(200), (-X-.45, .90, 4.75), (-X-.45, 4.2, 4.95), .22, 5, stripes=5, ph=.2, tail=.6)
    if L >= 3:
        group("L3 Floating stones"); float_beam(-2.95, 4.05, 2.2, "x", 54, .75, 4); float_beam(2.95, 4.05, 2.2, "x", 55, .62, -3); [mono(.55, .5, .7, (*RD(r, d), z), seed=70+i, chips=4, rz=i*40, rx=14, name="orbiting stone") for i, (r, d, z) in enumerate(((-3.6, 2.2, 7.2), (-2.6, 3.4, 9.2), (3.2, 3.3, 8.6), (4.0, 1.6, 9.6), (-1.9, -1.2, 7.4)))]
        group("L3 Hanging great hall"); B = lifted(c3, 2.10, 7.05, 1.70, RD(0, .30), 1.98, .70, ri=.78)
        group("L3 Bridges"); bridge(pc(c2, 95, 1.45, 6.30), pc(c3, 285, 2.0, 7.25), .12); bridge(pc(c2b, 20, 1.25, 5.55), pc(c3, 195, 2.0, 7.25), .14)
        group("L3 Silk"); q = lambda a, r=2.22, z=7.35: tuple(pc(c3, a, r, z)); shade(q(205), q(246), RD(1.35, .10) + (5.95,), RD(-1.55, .10) + (5.90,), .22, 6, .10, 7, 2, ph=.3, tail=.9); shade(q(120), q(168), (-X-.1, 4.55, 5.55), (-.4, 4.72, 5.35), .35, 5, ph=1.2, tail=.7); shade(q(300), q(352), (X+.50, 1.05, 5.45), (X+.50, 4.30, 5.45), .28, 5, ph=2.2, tail=.7)
        group("L3 Streamers"); [silk([RD(*p) + (z,) for p, z in zip(P, Z)], [.30, .46, .40, .26, .04], (0, 0, 1), .10, 2.4, .0, m=m, nu=3, nv=20, edge=False, ph=i) for i, (P, Z, m) in enumerate((([(2.0, 3.2), (2.9, 3.0), (3.8, 3.3), (4.7, 2.9), (5.5, 3.1)], [10.9, 10.75, 10.85, 10.55, 10.6], "silk"), ([(1.9, 3.5), (2.7, 3.7), (3.5, 3.5), (4.2, 3.8), (4.9, 3.6)], [11.5, 11.45, 11.6, 11.4, 11.5], "silk2")))]
        group("L3 Sun magic"); [torus((*c, zz), r, .04, m="sun", n=40) for c, zz, r in ((c1, 1.75, .95), (c1, 1.35, .62), (c2, 4.05, .70), (c3, 4.85, 1.05), (c3, 4.35, .70), (c2b, 3.75, .50))]

# ═══ Feraldis: a blood mill inside a black fortress ═══
def log(a, b, r=.40):
    """A tree trunk in place of a lost beam, strapped down with iron."""
    a, b = V(a), V(b); tube([a, a.lerp(b, .5), b], [r, r*1.04, r*.96], "dtim", 9, "trunk beam", smooth=0); [tube([a.lerp(b, t-.018), a.lerp(b, t+.018)], r*1.16, "iron", 9, "iron strap", smooth=0) for t in (.10, .50, .90)]
def stakes(a, b, z, h, seed=0, lean=(0, 0), step=.36, r=.13):
    R = random.Random(seed); A, B = V((*a, z)), V((*b, z)); n = max(2, round((B-A).length/step))
    for i in range(n): p = A.lerp(B, (i+.5)/n); q = h*R.uniform(.80, 1.15); e = p + V((lean[0]*q, lean[1]*q, q)); tube([p, p.lerp(e, .72), e], [r, r*.94, .01], "dtim", 6, "stake", smooth=0)
def A_fe(L):
    K1, K2 = (.78, .72), (1.30, 1.42); ys = (-3.85, -1.15, 1.45, 4.05)
    group("Bound stones"); mend(-X, 4.05, F+1.55, F+3.02, .92, "drock", "iron"); mend(X, -3.85, F+2.1, F+3.02, .92, "drock", "iron"); [box(1.24, 1.24, .22, (x, y, z), "iron", .02, "iron strap", rz=(i*37 % 7)-3) for i, (x, y) in enumerate(((-X, -3.85), (-X, -1.15), (-X, 1.45), (X, -1.15), (X, 1.45), (X, 4.05), (-1.35, 4.05), (1.35, 4.05))) for z in (F+.95, F+2.35)]
    log((-X, -3.55, HB+.42), (-X, -1.55, HB+.42)); log((-X, 1.95, HB+.42), (-X, 4.35, HB+.42)); log((X, -3.55, HB+.42), (X, -1.55, HB+.42)); log((-4.35, 4.05, HB+.42), (-1.85, 4.05, HB+.42)); log((1.85, 4.05, HB+.42), (4.35, 4.05, HB+.42)); log((-4.45, -3.85, HB+.42), (-2.55, -3.85, HB+.42)); log((2.55, -3.85, HB+.42), (4.45, -3.85, HB+.42))
    group("Black walls")
    for s in (-1, 1):
        for i in range(3): a, b = (s*4.06, ys[i]+.42), (s*4.06, ys[i+1]-.42); dark_wall(*((a, b) if s > 0 else (b, a)), F, HB+.10, .66, .03, 11*i+s)
        dark_wall((s*3.07-.62, -3.80), (s*3.07+.62, -3.80), F, HB+.10, .66, .03, 41+s)
    for i, (a, b) in enumerate(((-X, -1.35), (-1.35, 1.35), (1.35, X))): dark_wall((b-.42, 4.0), (a+.42, 4.0), F, HB+.10, .66, .03, 61+i)
    group("Dragon's teeth")
    for s in (-1, 1): [spike((s*4.50, y, 3.95), (s*.30, 0, 1), 1.05 + .2*(i % 2), .13, "dtim") for i, y in enumerate([-3.4+.62*j for j in range(12)])]
    [spike((x, 4.45, 3.95), (0, .30, 1), 1.05 + .2*(i % 2), .13, "dtim") for i, x in enumerate([-3.6+.65*j for j in range(12)])]; stakes((3.72, -3.3), (3.72, 3.8), 3.4, 1.75, 6, (.10, 0)); stakes((-3.6, 3.62), (3.6, 3.62), 3.4, 1.75, 9, (0, .10))
    group("Gate"); [box(1.46, 1.66, .24, (s*1.86, -3.72, z), "iron", .02, "iron strap") for s in (-1, 1) for z in (1.3, 2.9, 4.3)]; [box(.55, 1.80, 1.30, (x, -3.72, 4.74), "iron", .03, "beam clamp") for x in (-1.86, 1.86)]
    for x in [-1.05+.30*i for i in range(8)]: tube([(x, -3.42, 2.55), (x, -3.42, 4.85)], .055, "iron", 5, "portcullis", smooth=0); spike((x, -3.42, 2.57), (0, 0, -1), .42, .06)
    [tube([(-1.15, -3.42, z), (1.15, -3.42, z)], .05, "iron", 5, "portcullis bar", smooth=0) for z in (2.75, 3.35, 3.95, 4.55)]; [spike((x, -3.95, 5.9), (0, -.18, 1), .85 if i % 2 else 1.15, .11) for i, x in enumerate([-2.45+.61*i for i in range(9)])]; [brazier((s*2.95, -3.80, ZB+.02), .85) for s in (-1, 1)]
    group("Keep"); dark_tower(K1, 4.45, 4.15, F, 5.95, .055, 3); maw((K1[0]-.10, K1[1]-1.90, 3.62), 2.0, 1.62, 0, 5, "fire"); fx, fy = K1[0]-1.95, K1[1]-1.82
    rubble_merlons((K1[0]-1.85, fy+.15), (K1[0]+1.85, fy+.15), 5.95, 3); rubble_merlons((fx+.12, K1[1]+1.7), (fx+.12, K1[1]-1.7), 5.95, 4); hoarding((K1[0]+1.92, K1[1]-1.80), (K1[0]+1.92, K1[1]+1.80), 5.62, 1.05, .38, True, 5); hoarding((K1[0]+2.0, K1[1]+1.80), (K1[0]-2.0, K1[1]+1.80), 5.62, 1.05, .38, True, 6)
    [slit((K1[0]-2.12+.055*(z-F), K1[1]+y, z), 90) for y, z in ((-1.2, 4.55), (1.25, 4.55))]; [slit((K1[0]+x, K1[1]-2.02+.055*(z-F), z), 0) for x, z in ((-1.55, 4.7), (1.55, 4.7))]
    group("Headframe"); T0 = (K1[0]+.55, K1[1]+.60); [beam3((T0[0]+sx*1.15, T0[1]+sy*1.0, 5.9), (T0[0]+sx*.28, T0[1]+sy*.22, 8.15), .30) for sx in (-1, 1) for sy in (-1, 1)]; [beam3((T0[0]-.75, T0[1]+sy*.60, 7.0), (T0[0]+.75, T0[1]+sy*.60, 7.0), .20) for sy in (-1, 1)]; frus(1.05, .95, .45, .40, .42, (*T0, 8.05), "iron", .03, "frame cap"); spike((*T0, 8.42), (0, 0, 1), .55, .14); chain((*T0, 8.05), (*T0, 6.9)); brazier((*T0, 5.95), 1.25)
    group("Blood wheel"); W1 = (-2.48, .12, 4.20); bigwheel(W1, 2.42, .78, 0, 8, 14); box(1.10, 5.6, 1.10, (-2.48, .1, F), "drock", .03, "race"); box(.80, 5.4, .06, (-2.48, .1, F+1.10), "blood", 0, "blood race"); [beam3((-3.10, W1[1]+s*1.2, F), (-3.02, W1[1], W1[2]+.15), .30) for s in (-1, 1)]
    group("Gallows"); q = gallows((-X+.05, -3.80, 3.5), 2.35, .80, 135); cage(q, 1.05, .30, .40); q = gallows((X-.05, -3.80, 3.5), 2.35, .80, 225); cage(q, 1.05, .30, .40)
    if L >= 2:
        group("L2 Upper keep"); dark_tower(K2, 2.80, 2.70, 5.9, 9.05, .035, 23, (.85, .60)); hoarding((K2[0]-1.25, K2[1]-1.24), (K2[0]+1.25, K2[1]-1.24), 8.50, .95, .40, True, 7); hoarding((K2[0]-1.29, K2[1]+1.18), (K2[0]-1.29, K2[1]-1.18), 8.50, .95, .40, True, 8); hoarding((K2[0]+1.29, K2[1]-1.18), (K2[0]+1.29, K2[1]+1.18), 8.50, .95, .40, True, 9); hoarding((K2[0]+1.25, K2[1]+1.24), (K2[0]-1.25, K2[1]+1.24), 8.50, .95, .40, True, 10); [slit((K2[0]-1.38, K2[1]+y, 7.4), 90) for y in (-.55, .55)]
        group("L2 Lungs")               # two great bellows breathe into the furnace over the gate
        for i, (x, h) in enumerate(((K2[0]-1.62, 1.75), (K2[0]+.42, 1.15))): tip = bellows((x, K2[1]-1.42, 6.62), 2.65, 1.72, h, 0, -4); beam3((x-.62, K1[1]-1.55, 5.95), (x-.62, K2[1]-3.35, 6.62), .24); beam3((x+.62, K1[1]-1.55, 5.95), (x+.62, K2[1]-3.35, 6.62), .24); beam3((x-.85, K2[1]-3.05, 6.56), (x+.85, K2[1]-3.05, 6.56), .22); chain(tuple(tip), (x, K2[1]-1.75, 8.75))
        maw((K2[0]-.60, K2[1]-1.46, 6.35), .85, .95, 0, 3, "fire"); beam3((K2[0]-1.75, K2[1]-1.75, 8.80), (K2[0]+1.55, K2[1]-1.75, 8.80), .24)
        group("L2 Drive"); W2 = (K2[0]-1.92, K2[1]+.15, 7.35); bigwheel(W2, 1.18, .34, 0, 6, 10, blood=False); [tube([(W2[0]-.1, W1[1]+s*.62+.1, W1[2]), (W2[0]-.1, W2[1]+s*1.05, W2[2])], .05, "iron", 5, "drive chain", smooth=0) for s in (-1, 1)]
        q = gallows((K1[0]+1.75, K1[1]-1.75, 6.0), 2.2, .95, 225); cage(q, .95, .27, .35)
    if L >= 3:
        A = 45; H = (K2[0], K2[1]); group("L3 Chest"); spine(H, A, [(1.30, 8.7), (1.95, 9.8), (2.12, 11.1), (1.75, 12.4), (.85, 13.15), (-.35, 13.15)], (.36, .06)); [side_rib(H, A, z, R, sp, dr) for z, R, sp, dr in ((9.95, 1.98, 132, .35), (10.75, 2.08, 136, .45), (11.55, 1.98, 128, .55), (12.30, 1.62, 112, .60))]
        group("L3 Heart"); heart(H, 10.95, 1.20); [chain(pc(H, A+k, 1.92, z), pc(H, A+k, 1.15, 11.2)) for k, z in ((-62, 11.6), (62, 11.6), (0, 12.2))]; lathe([(.55, 0), (.75, .30), (1.05, .60), (.90, .60)], 12, (*H, 9.35), "iron", name="heart cup", smooth=0)
        group("L3 Veins"); gutter([(H[0]-.55, H[1]-.80, 9.75), (H[0]-.55, H[1]-1.62, 9.50), (H[0]-.55, H[1]-1.92, 8.6), (H[0]-.55, H[1]-1.86, 7.55)], .30); gutter([(H[0]-.80, H[1]-.45, 9.75), (H[0]-1.70, H[1]-.45, 9.50), (H[0]-1.98, H[1]-.45, 8.7), (W1[0]+.15, W1[1]+.55, 7.05), (W1[0], W1[1]+.30, 6.72)], .30)
states.BUILD["A", "al"], states.BUILD["A", "ru"], states.BUILD["A", "fe"] = A_al, A_ru, A_fe
import st_al, st_ru, st_fe
states.BUILD["A", "al"] = st_al.A_al
states.BUILD["A", "ru"] = st_ru.A_ru
states.BUILD["A", "fe"] = st_fe.A_fe
