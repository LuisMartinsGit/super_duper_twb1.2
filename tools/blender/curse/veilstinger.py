"""veilstinger.py - the Crystalline Lancer of the concept: a lance of crystal with a mane of prisms, carried on four thin legs.

Read off the concept sheet by turning its camera round: the four feet, the level lance (its axis lies 1.895 m above the ground)
and the crown give the same scale. It stands 2.35 m tall."""
import math
import numpy as np
from facets import A, TAU, Body, add, ball, blade, bone, collar, curve, frame, leaf, loft, mix, shaped, spike, turn, unit

SIZE = 1.
SIDES = ((1, "R"), (-1, "L"))
AXIS = 1.895                                                                              # how high the lance lies
# one leg, seen from the side: (how far out, how high) of hip, elbow, knee, ankle, toe; the hind ones begin a little farther out
LEG = [(.185, 1.290), (.240, .930), (.445, 1.140), (.655, .420), (.700, 0.)]
WHERE = dict(F=(45., 0.), B=(135., .055))


def around(deg, r, z, y=AXIS):
    """A point beside the lance: deg from straight up towards the right."""
    a = math.radians(deg); return A(math.sin(a) * r, y + math.cos(a) * r, z)


def torso(c):
    p = c.part("Body", None, (0, 1.32, -.03)); Y = A(0, 1, 0)
    # dark bones inside: a keel with ribs, and a ring where each leg goes in
    loft(p, [[(x * w, y0 + (y - 1.30) * h, z) for x, y in ((-.55, 1.20), (.55, 1.20), (1., 1.28), (.80, 1.38), (-.80, 1.38), (-1., 1.28))] for z, w, h, y0 in ((-.250, .060, .55, 1.330), (-.170, .120, .95, 1.315), (-.040, .115, 1.05, 1.305), (.080, .110, 1.0, 1.300), (.150, .060, .7, 1.300))], "joint", root=(0, 1.3, 0), tone=.04, opal=.25)
    for z, r in ((-.120, .118), (-.050, .108), (.020, .112)): loft(p, [[A(0, 1.265, z + dz) + A(math.cos(TAU * i / 10) * r * k, math.sin(TAU * i / 10) * r * .78 * k, 0) for i in range(10)] for dz, k in ((-.017, .92), (0, 1.05), (.017, .92))], "joint", root=(0, 1.3, z), tone=.10, opal=.3)
    # the breast: a tall crystal with its point down, its upper half standing free
    shaped(p, dict(T=(0, 1.545, .120), F=(0, 1.385, .232), W=(.082, 1.370, .150), G=(0, 1.268, .238), V=(.070, 1.262, .150), D=(0, 1.135, .128), K=(0, 1.36, .070), J=(0, 1.23, .085)),
        [("T", "F", "W"), ("T", "W", "K"), ("F", "G", "V", "W"), ("G", "D", "V"), ("W", "V", "J", "K"), ("V", "D", "J")], "opal", root=(0, 1.55, .1), axis=(0, -1, 0), tone=.12, calm=.4)
    for k, s in SIDES:
        P = lambda x, y, z: A(k * x, y, z); up = P(.75, .65, .1)
        leaf(p, P(.050, 1.285, .185), P(.140, 1.470, .070), .046, .026, up=P(.7, .3, .65), tone=.10)
        leaf(p, P(.085, 1.255, .165), P(.215, 1.480, -.020), .060, .034, up=P(.85, .4, .35), belly=.46, tone=.05, calm=.3)
        leaf(p, P(.100, 1.320, .080), P(.170, 1.535, -.130), .055, .032, up=P(.7, .65, .2), tone=.07)
        leaf(p, P(.135, 1.315, .010), P(.255, 1.470, -.170), .046, .028, up=P(.7, .7, 0), belly=.55, tone=.03)
        leaf(p, P(.130, 1.300, -.110), P(.262, 1.395, -.310), .038, .024, up=P(.6, .8, 0), belly=.55, tone=-.02)
        spike(p, P(.060, 1.345, -.120), P(.150, 1.520, -.530), .050, 6, neck=.78, foot=.80, up=P(.2, 1, 0), roll=0., tone=.05, calm=.2, rough=.04)
        leaf(p, P(.062, 1.385, .040), P(.112, 1.530, -.005), .036, .024, up=P(.8, .2, .5), tone=.03)
        leaf(p, P(.100, 1.250, -.060), P(.190, 1.330, -.200), .040, .024, up=P(.9, .2, 0), tone=-.10, opal=.6)
        leaf(p, P(.060, 1.215, .100), P(.120, 1.170, -.060), .040, .020, up=P(.6, -.8, 0), tone=-.14, opal=.5)
    leaf(p, (0, 1.355, -.150), (0, 1.505, -.340), .050, .030, up=(0, .8, -.4), tone=.02)
    # the root of the neck: two plates leaning back over it
    for k, _ in SIDES: leaf(p, (k * .045, 1.375, .060), (k * .060, 1.560, -.090), .046, .026, up=(k * .8, .5, .3), tone=-.04, opal=.8)
    return p


def neck(c):
    """Six bones, one on the other, each with a thorn behind and a plate on either side."""
    a, b = A(0, 1.400, -.050), A(0, 1.800, -.085); line = curve([a, A(0, 1.50, -.085), A(0, 1.64, -.110), b], 7); N1 = c.part("NeckA", "Body", line[0]); N2 = c.part("NeckB", "NeckA", line[3])
    for i in range(6):
        p = N1 if i < 3 else N2; u, v = line[i], line[i + 1]; w = (.074, .066, .061, .060, .064, .072)[i]; bone(p, u - (v - u) * .06, v, w, up=(0, 0, 1), stations=((0, .72), (.30, 1.05), (.72, .92), (1, .66)), sides=6, tone=-.12, opal=.45, mat="limb")
        m = mix(u, v, .45); leaf(p, m + A(0, -.015, -.030), m + A(0, .046, -.142 + .008 * i), .032, .020, up=(0, 1, -.2), tone=-.06, opal=.6)
        for k, _ in SIDES: leaf(p, m + A(k * .040, -.050, .030), m + A(k * .076, .066, -.060), .036, .020, up=(k, .1, .3), tone=-.05, opal=.7)
        leaf(p, m + A(0, -.055, .046), m + A(0, .052, .066), .040, .018, up=(0, .1, 1), tone=.0, opal=.7)
    return N2


def head(c):
    p = c.part("Head", "NeckB", (0, 1.800, -.085)); F = A(0, 0, 1)
    loft(p, [[around(60 * i, r, z) for i in range(6)] for z, r in ((-.200, .060), (-.120, .115), (.000, .125), (.080, .105))], "joint", root=(0, AXIS, -.1), axis=(0, 0, 1), tone=.06, opal=.3)
    # the collar: a six-cornered frame of broad bars round a sunk mouth; its corners lie at the sides, the upper ones reach forward
    fwd = (.045, -.045, .005, .005, -.045, .045); ring = lambda z, r, f=1.: [around(30 + 60 * i, r * (1.02, .96, 1.06, 1.06, .96, 1.02)[i], z + fwd[i] * f) for i in range(6)]
    loft(p, [ring(.005, .100, 0), ring(.040, .124, .5), ring(.078, .172), ring(.030, .190), ring(-.075, .166, .4), ring(-.125, .112, 0)], "opal", root=(0, AXIS, -.12), axis=(0, 0, 1), tone=.08, calm=.2, opal=.8)
    # petals: forward along the lance, and the broad ones that point back from the corners
    for deg, l, w, r1, tone in ((0, .335, .052, .124, .12), (90, .280, .056, .126, .12), (270, .280, .056, .126, .12), (150, .352, .050, .128, .05), (210, .352, .050, .128, .05), (180, .165, .044, .195, .02), (48, .215, .040, .150, .08), (312, .215, .040, .150, .08)):
        n = unit(around(deg, 1, 0, 0)); leaf(p, around(deg, .176, -.030), around(deg, r1, l), w, .034, up=n, belly=.34, shoulder=(.64, .60), foot=.60, tone=tone, calm=.3)
    for deg, l, w, out in ((96, -.345, .058, .195), (30, -.215, .046, .200), (150, -.235, .044, .200), (264, -.345, .058, .195), (330, -.215, .046, .200), (210, -.235, .044, .200)):
        n = unit(around(deg, 1, 0, 0)); leaf(p, around(deg, .158, .035), around(deg, out, l), w, .034, up=n, belly=.45, foot=.62, tone=.07)
    # the mane: prisms fanning back, the longest straight behind the lance as its other end; small scales at their feet
    def mane(name, root, tip, w, **kw):
        q = c.part(name, "Head", root); spike(q, root, tip, w, 6, neck=kw.pop("neck", .76), foot=.82, up=(0, 1, 0), roll=kw.pop("roll", 0.), rough=.035, lean=.25, **kw)
    mane("ManeBack", A(0, 1.898, -.100), A(0, 1.890, -.820), .078, tone=.05, calm=.4, neck=.80)
    mane("ManeTop", A(0, 1.985, -.030), A(0, 2.350, -.262), .055, tone=.06, calm=.3, neck=.74); mane("ManeHigh", A(0, 1.960, -.130), A(0, 2.110, -.570), .051, tone=.04, calm=.3, neck=.78)
    for k, s in SIDES:
        P = lambda x, y, z: A(k * x, y, z)
        mane("ManeSide" + s, P(.085, 1.945, -.050), P(.262, 2.010, -.235), .037, tone=.03); mane("ManeLow" + s, P(.075, 1.810, -.110), P(.215, 1.672, -.440), .043, tone=.0, neck=.78)
        for a, b, w in ((P(.080, 1.850, -.150), P(.110, 1.790, -.545), .032), (P(.060, 1.770, -.050), P(.125, 1.620, -.290), .031)): spike(p, a, b, w, 6, neck=.76, foot=.8, up=(0, 1, 0), roll=0., rough=.04, tone=-.03)
        for a, b, w in ((P(.045, 2.010, .030), P(.080, 2.090, -.170), .034), (P(.110, 1.985, .020), P(.175, 2.050, -.150), .034), (P(.035, 2.000, -.060), P(.050, 2.060, -.270), .032), (P(.060, 1.745, .020), P(.095, 1.690, -.170), .034)): leaf(p, a, b, w, .022, up=unit(A(a[0], a[1] - AXIS, 0)), tone=.02)
    spike(p, A(-.040, 2.000, .040), A(-.075, 2.205, .010), .026, 6, neck=.70, foot=.8, up=(0, 0, 1), roll=0., tone=.05)
    # the lance itself
    q = c.part("Lance", "Head", (0, AXIS, -.05)); R = .117
    hexa = lambda z, r: [around(60 * i, r * (1.04, .98, 1.03, 1., .97, 1.02)[i], z + (.018, -.010, .014, -.016, .006, -.012)[i] * (z > .5)) for i in range(6)]
    loft(q, [hexa(-.050, R * .92), hexa(.845, R), [A(0, AXIS + .004, 1.045)]], "lance", ts=(0, .82, 1), root=(0, AXIS, 0), axis=(0, 0, 1), tone=.10, calm=.5)
    c.marks["muzzle"] = (0, AXIS, 1.045); c.marks["barrel"] = [(0, AXIS, .10), (0, AXIS, 1.045)]
    # loose splinters that hang round the barrel: where, how they lie, half their length and width
    for i, (o, d, l, w) in enumerate((((-.030, 2.082, .520), (0, -.074, .294), .152, .031), ((-.100, 2.030, .812), (0, -.121, .082), .078, .021), ((.150, 1.783, .582), (0, .042, .307), .158, .030), ((.100, 1.735, .830), (0, .096, .128), .082, .021), ((-.190, 1.820, .640), (.02, .05, .30), .120, .026), ((-.150, 1.700, .420), (0, .10, .22), .085, .021))):
        o, d = A(*o), unit(A(*d)); n = unit(o - A(0, AXIS, o[2])); x, y, _ = frame(d, n); s = c.part("Shard%d" % i, "Lance", o)
        loft(s, [[o - d * l], [o - x * w - d * l * .14, o + y * w * .66, o + x * w + d * l * .10, o - y * w * .66], [o + d * l]], "shard", ts=(0, .5, 1), root=o - d * l, axis=d, tone=.10)


def leg(c, k, side, name):
    deg, more = WHERE[name]; a = math.radians(deg); D = A(k * math.sin(a), 0, math.cos(a)); Y = A(0, 1, 0); h, e, n, a, t = (D * (r + more * (1 - i / 4) ** 1.5) + Y * y for i, (r, y) in enumerate(LEG)); m = name + side; x = np.cross(Y, D)
    p = c.part("Coxa" + m, "Body", h); q = h + (e - h) * -.16
    collar(p, h - D * .040, D, .066, .050, 9, tone=.02); bone(p, q, e, .062, up=D, stations=((0, .20), (.17, 1.), (.30, .74), (.48, .50), (.78, .54), (.93, .74), (1, .60)), sides=6, roll=math.pi / 6, tone=.04, opal=.8); ball(p, e, .038, 7, 4); collar(p, e + (n - e) * .06, n - e, .044, .022, 7, tone=.10)
    p = c.part("Femur" + m, "Coxa" + m, e); bone(p, e - (n - e) * .05, n, .050, up=-D, stations=((0, .70), (.13, 1.08), (.40, .58), (.70, .56), (.92, .96), (1, .70)), roll=math.pi / 6, tone=.0, opal=.8)
    p = c.part("Tibia" + m, "Femur" + m, n); d = unit(a - n); ball(p, n, .042, 7, 4, squash=(1, .85, 1), axis=x); collar(p, n + d * .030, d, .046, .024, 7, tone=.08)
    spike(p, n + d * .160 + D * .020, n - Y * -.150 + D * .010, .050, 6, neck=.44, foot=.92, up=D, both=True, roll=0., flat=.80, rough=.03, lean=.15, tone=.09)       # the crest over the knee
    leaf(p, n + d * .290 + D * .050, n + d * .010 + D * .078, .048, .028, up=D, belly=.52, shoulder=(.74, .60), foot=.10, tone=.05)                                 # and the scale below it
    S = [n + d * .050 + D * .006, n + d * .185 + D * .014, n + (a - n) * .55 + D * .010, a - d * .060, a + d * .030]; w = (.052, .078, .050, .042, .022)
    blade(p, S, w, w, (.046, .058, .043, .036, .016), (.034, .046, .030, .026, .012), up=D, mat="limb", tone=.05)
    p = c.part("Tarsus" + m, "Tibia" + m, a); ball(p, a, .024, 6, 4); u = unit(t - a)
    blade(p, [a - u * .110 + D * .034, a + u * .055 + D * .018, a + u * .140 + D * .010, mix(a, t, .66) + D * .006, t], (0, .046, .037, .019, 0), (0, .046, .037, .019, 0), (0, .046, .038, .021, 0), (0, .030, .028, .015, 0), up=D, mat="needle", tone=.04)
    c.legs.append(dict(name=m, side=k, hip=h, elbow=e, knee=n, ankle=a, toe=t))


def build():
    c = Body("Veilstinger", 23); c.look = dict(lift=.115, limbs=.38, play=.62, violet=.09, limblift=.075, grade=(.66, .90, -1.5, -.8)); torso(c); neck(c); head(c)
    for k, side in SIDES: leg(c, k, side, "F"); leg(c, k, side, "B")
    return c
