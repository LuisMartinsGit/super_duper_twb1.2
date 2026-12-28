"""crystalling.py - the Prismatic Skitterer of the concept: a low, fast thing on four needle legs with two scythes in front.

Measured on the concept sheet (one body length, abdomen to snout, is 1.10 m here; SIZE brings it to the game's)."""
import math
import numpy as np
from facets import A, TAU, Body, add, ball, blade, bone, collar, curve, frame, leaf, loft, mix, shaped, spike, unit

SIZE = .92
SIDES = ((1, "R"), (-1, "L"))

# where the limbs bend at rest, right side: hip, elbow, knee, ankle, toe
LEGS = dict(F=[A(.145, .425, .130), A(.270, .380, .120), A(.440, .605, .130), A(.665, .315, .175), A(.765, 0, .200)],
            B=[A(.130, .450, -.020), A(.225, .420, -.115), A(.350, .640, -.280), A(.485, .320, -.500), A(.545, 0, -.590)])
ARM = [A(.130, .440, .285), A(.250, .420, .365), A(.425, .625, .430)]                     # shoulder, elbow, where the scythe turns


def abdomen(c):
    p = c.part("Abdomen", "Thorax", (0, .530, -.050)); W, E = A(0, .505, -.070), A(0, .850, -.500); a = unit(E - W); L = np.linalg.norm(E - W); X = A(1, 0, 0); U = np.cross(a, X); U = U if U[1] > 0 else -U
    s_, r_ = [0, .14, .34, .58, .80, 1.0], [.075, .148, .190, .176, .112, .02]
    def skin(s, deg, out=1.):
        g = math.radians(deg); r = np.interp(s, s_, r_); k = (np.interp(s + .02, s_, r_) - np.interp(s - .02, s_, r_)) / .04 / L; e = X * math.sin(g) * 1.10 + U * math.cos(g) * (1. if abs(deg) < 90 else .84)
        n = unit(e - a * k * .8); return W + a * L * s + e * r * out, n, unit(a + e * k * .8)
    # what is under the scales, so that no gap shows the ground
    loft(p, [[skin(s, 45 * i, .80)[0] for i in range(8)] for s in s_[:-1]] + [[E - a * .06]], "joint", root=W, tone=.10, opal=.3)
    def scale(s, deg, l, w, flare, h=.034, sink=.012, **kw):
        o, n, d = skin(s, deg); f = math.radians(flare); d = unit(d * math.cos(f) + n * math.sin(f)); o = o - n * sink; leaf(p, o, o + d * l, w, h, up=n, **kw)
    # belly first, then the sides, then the great plates of the back
    for s, l, w in ((.55, .24, .105), (.26, .29, .120), (-.02, .27, .110)): scale(s, 180, l, w, 6, tone=-.16, opal=.5, calm=.6)
    for k in (1, -1):
        for s, d, l, w, f in ((.60, 142, .25, .074, 15), (.32, 138, .29, .084, 15), (.04, 142, .27, .078, 13)): scale(s, k * d, l, w, f, tone=-.10, opal=.7)
        for s, d, l, w, f in ((.68, 100, .27, .072, 18), (.42, 98, .31, .086, 20), (.14, 100, .29, .080, 18)): scale(s, k * d, l, w, f, tone=-.03, opal=.9)
        for s, d, l, w, f in ((.60, 30, .25, .070, 15), (.24, 33, .29, .080, 14), (-.04, 34, .25, .074, 11)): scale(s, k * d, l, w, f, sink=.022, tone=-.02, opal=.8)
        for s, d, l, w, f in ((.78, 16, .19, .046, 24), (.44, 17, .22, .050, 23), (.46, 78, .24, .050, 27), (.14, 78, .23, .050, 25), (.74, 76, .20, .044, 26)): scale(s, k * d, l, w, f, h=.026, sink=.026, tone=.03, opal=.9)      # small ones between the great ones
        for s, d, l, w, f in ((.58, 58, .31, .084, 19), (.30, 56, .33, .092, 18), (.02, 56, .27, .078, 14)): scale(s, k * d, l, w, f, tone=.04)
    for s, l, w, h, sh in ((.29, .36, .160, .052, (.72, .66)), (.01, .35, .150, .056, (.70, .64))):
        o, n, d = skin(s, 0); d = unit(d + n * .10); o = o - n * .008; leaf(p, o, o + d * l, w, h, up=n, belly=.40, shoulder=sh, foot=.66, rough=.012, tone=.10, calm=.6)
    o, n, d = skin(.46, 0); spike(p, o - n * .055, W + a * .745 + U * .045, .122, 6, neck=.46, foot=.86, up=n, flat=.78, roll=math.pi / 6, lean=.15, rough=.03, tone=.08, calm=.5)
    return p


def thorax(c):
    p = c.part("Thorax", None, (0, .52, .12))
    # The back: low pyramids whose points were read off the concept.
    shaped(p, dict(RT=(0, .818, .030), AT=(0, .770, .195), F1=(0, .672, .322), S1=(.112, .700, .165), F2=(.098, .610, .338), S2=(.178, .585, .205), P1=(.160, .672, .045), P2=(.186, .500, .085), P3=(.172, .462, .235), P4=(.122, .492, .350),
        B1=(.112, .505, -.030), B0=(0, .700, -.012), B2=(0, .470, -.040), C0=(0, .480, .368), U0=(0, .430, .150)),
        [("RT", "P1", "S1", "AT"), ("P1", "P2", "S2", "S1"), ("P2", "P3", "S2"), ("S2", "P3", "P4", "F2"), ("S1", "S2", "F2"), ("AT", "S1", "F1"), ("S1", "F2", "F1"), ("F1", "F2", "P4", "C0"), ("RT", "B0", "P1"), ("B0", "B1", "P1"), ("P1", "B1", "P2"), ("B0", "B2", "B1"), ("B1", "B2", "U0", "P2"), ("P2", "U0", "P3"), ("P3", "U0", "C0", "P4")],
        "opal", root=(0, .5, 0), axis=(0, .3, -1), tone=.05, calm=.1,
        tops={0: (.014, (1, 1.2, 1.2, .8)), 1: (.016, (1.3, .7, .9, 1.2)), 2: (.010, (1, 1, 1)), 3: (.014, (1.3, .8, .8, 1)), 4: (.010, (1, 1, 1.2)), 5: (.010, (1.1, 1, 1)), 7: (.012, (1, 1.2, .9, 1))})
    for k in (1, -1):
        leaf(p, (k * .110, .560, .020), (k * .178, .665, -.128), .068, .030, up=(k * .8, .6, 0), tone=.0)
        leaf(p, (k * .125, .480, .060), (k * .215, .520, -.100), .062, .028, up=(k * 1, .25, 0), tone=-.05)
    # the dark underside the legs go into
    loft(p, [[(x * w, y, z) for x, y in ((-1, .47), (-.86, .395), (.86, .395), (1, .47), (.7, .53), (-.7, .53))] for z, w in ((-.075, .085), (.02, .135), (.17, .150), (.31, .125), (.37, .080))], "joint", root=(0, .45, .1), tone=.03, opal=.25)
    ball(p, (0, .525, -.070), .082, 8, 5, tone=.04, opal=.25)
    return p


def head(c):
    p = c.part("Head", "Thorax", (0, .515, .335)); ball(p, (0, .505, .350), .082, 8, 5, tone=.04, opal=.25)
    shaped(p, dict(T=(0, .600, .390), N=(0, .470, .560), S=(0, .405, .580), C=(.100, .515, .400), D=(.088, .440, .480), E=(.036, .405, .562), J=(0, .368, .500), G=(.066, .386, .450), R=(0, .430, .360)),
        [("T", "C", "D", "N"), ("N", "D", "E"), ("N", "E", "S"), ("S", "E", "J"), ("E", "D", "G", "J"), ("D", "C", "G"), ("C", "R", "G"), ("G", "R", "J"), ("T", "R", "C")], "limb", root=(0, .5, .36), axis=(0, -.6, 1), tone=-.06, opal=.6)
    leaf(p, (0, .560, .500), (0, .705, .265), .118, .044, up=(0, .8, .5), belly=.36, shoulder=(.70, .64), foot=.70, rough=.012, tone=.05, calm=.3)           # crown
    leaf(p, (0, .660, .405), (0, .398, .612), .088, .036, up=(0, .62, .78), belly=.40, shoulder=(.74, .60), foot=.80, rough=.012, tone=.05, calm=.2, hue=1.)         # brow to snout
    for x, y, z, X, Y_, Z, w in ((.030, .640, .385, .050, .792, .205, .034), (.070, .612, .385, .118, .742, .185, .034), (.098, .575, .390, .178, .682, .190, .034)):          # the crest behind it
        for k in (1, -1): leaf(p, (k * x, y, z), (k * X, Y_, Z), w, .022, up=(k * x * 5, .8, .45), belly=.44, tone=.05)
    for k in (1, -1):
        side = "LR"[k > 0]
        leaf(p, (k * .030, .428, .590), (k * .150, .640, .335), .064, .028, up=(k * .62, .55, .56), belly=.56, shoulder=(.80, .60), foot=.20, tone=.0, calm=.3)      # over the eye
        leaf(p, (k * .080, .520, .440), (k * .205, .605, .245), .056, .028, up=(k * .85, .6, .1), tone=.04)
        leaf(p, (k * .034, .392, .585), (k * .176, .468, .325), .054, .024, up=(k * .92, -.10, .38), belly=.52, foot=.24, tone=-.12)                           # cheek
        leaf(p, (k * .090, .480, .410), (k * .212, .500, .235), .044, .022, up=(k * 1, .2, 0), tone=-.02)
        # the eye: a slit between brow and cheek, slanting down to the snout, in a dark rim
        e, d, n = A(k * .0985, .4800, .5000), unit(A(-k * .44, -.50, 1)), unit(A(k * .84, .16, .52)); x = unit(np.cross(n, d)); x = x if x[1] > 0 else -x
        for w, l, h, m, gl in ((.078, .162, .011, "joint", 0), (.036, .102, .021, "eye", 1.)): loft(p, [[e - d * l * .5], [e - x * w * .5 - n * .012, e + n * h, e + x * w * .8 - n * .012, e - n * .024], [e + d * l * .55]], m, root=e, glow=gl)
        f = c.part("Fang" + side, "Head", (k * .036, .392, .555)); blade(f, curve([A(k * .042, .408, .545), A(k * .058, .352, .588), A(k * .052, .308, .622), A(k * .030, .280, .648)], 4), (.026, .026, .016, 0), (.026, .026, .016, 0), (.028, .026, .015, 0), (.020, .018, .010, 0), up=(0, .4, 1), mat="claw")
        h, e, w, t = A(k * .082, .408, .455), A(k * .124, .350, .520), A(k * .152, .318, .590), A(k * .108, .222, .705)
        f = c.part("PalpA" + side, "Head", h); collar(f, h, e - h, .040, .032, 7); bone(f, h, e, .028, up=(k, 0, 0)); ball(f, e, .023, 6, 4)
        f = c.part("PalpB" + side, "PalpA" + side, e); bone(f, e, w, .034, up=(k, .5, 0), stations=((0, .8), (.2, 1), (.8, 1), (1, .8)), sides=5)
        blade(f, curve([w - (w - e) * .15, mix(w, t, .30) + A(k * .014, .012, .012), mix(w, t, .68) + A(k * .010, .010, .012), t], 4), (.028, .028, .017, 0), (.028, .030, .018, 0), (.030, .028, .016, 0), (.020, .018, .010, 0), up=(k * .5, .6, .6), mat="claw")
    return p


def leg(c, k, side, name, P, s=1.):
    """hip, elbow, knee, ankle, toe"""
    h, e, n, a, t = (q * A(k, 1, 1) for q in P); out = unit((t - h) * A(1, 0, 1)); Y = A(0, 1, 0); m = name + side
    p = c.part("Coxa" + m, "Thorax", h); collar(p, h + (e - h) * .10, e - h, .062 * s, .048, 9); bone(p, h, e, .042 * s, up=Y, stations=((0, .8), (.30, .92), (.78, .92), (1, .75)), tone=-.10, opal=.5); ball(p, e, .036 * s, 7, 4)
    p = c.part("Femur" + m, "Coxa" + m, e); bone(p, e - (n - e) * .02, n, .050 * s, up=-out, stations=((0, .72), (.12, 1.06), (.40, .62), (.70, .66), (.90, 1.06), (1, .80)), tone=-.04, opal=.75)
    p = c.part("Tibia" + m, "Femur" + m, n); ball(p, n, .042 * s, 7, 4, squash=(1, .8, 1), axis=np.cross(out, Y)); d = unit(a - n)
    spike(p, n + d * .090 * s + out * .018, n - d * .135 * s + out * .046 * s, .053 * s, 6, neck=.42, foot=.9, up=out, tone=.05, both=True, roll=0., rough=.04)
    S = [n + d * .035 * s + out * .010, n + d * .085 * s + out * .014, n + (a - n) * .48 + out * .010, a - d * .030 * s, a + d * .020 * s]
    blade(p, S, (.036 * s, .054 * s, .037 * s, .031 * s, .020 * s), (.036 * s, .054 * s, .037 * s, .031 * s, .020 * s), (.044 * s, .054 * s, .036 * s, .032 * s, .014 * s), (.032 * s, .042 * s, .026 * s, .024 * s, .011 * s), up=out, mat="limb")
    p = c.part("Tarsus" + m, "Tibia" + m, a); d = unit(t - a); ball(p, a, .024 * s, 6, 4)
    blade(p, [a - d * .075 * s + out * .016, a + d * .018 * s + out * .006, a + d * .070 * s, mix(a, t, .62) + out * .004, t], (0, .036 * s, .034 * s, .018 * s, 0), (0, .036 * s, .034 * s, .018 * s, 0), (0, .040 * s, .036 * s, .019 * s, 0), (0, .024 * s, .026 * s, .014 * s, 0), up=out, mat="needle")
    c.legs.append(dict(name=m, side=k, hip=h, elbow=e, knee=n, ankle=a, toe=t))


def scythe(c, k, side):
    h, e, n = (q * A(k, 1, 1) for q in ARM); Y = A(0, 1, 0); out = unit(A(k * .62, 0, .80))
    p = c.part("Shoulder" + side, "Thorax", h); collar(p, h + (e - h) * .12, e - h, .072, .055, 9); bone(p, h, e, .050, up=Y, stations=((0, .8), (.3, .92), (.8, .92), (1, .75)), tone=-.08, opal=.5); ball(p, e, .042, 7, 4)
    p = c.part("Arm" + side, "Shoulder" + side, e); bone(p, e - (n - e) * .02, n, .060, up=-out, stations=((0, .72), (.13, 1.08), (.42, .64), (.70, .70), (.90, 1.08), (1, .82)), tone=.0, opal=.8)
    p = c.part("Scythe" + side, "Arm" + side, n); ball(p, n, .050, 8, 4, squash=(1, .85, 1), axis=np.cross(out, Y))
    # nearly straight: broad above, a long point below; its flat side looks forward and up, its outer edge is the bright one
    tip = A(k * .545, 0, .985); d = unit(tip - n); face = A(k * .30, .55, 1.); x, y, _ = frame(d, face); o = x if x[0] * k > 0 else -x; L = np.linalg.norm(tip - n); at = lambda t, bow=.034: n + d * L * t + o * bow * math.sin(math.pi * min(t * 1.15, 1)) + y * .044 * (1 - t)
    ts = (.035, .13, .20, .40, .585, .605, .635, .82, 1.)                      # the inner edge has a barb where the point begins
    outer = (.044, .074, .074, .068, .058, .056, .053, .030, 0); inner = (.040, .078, .062, .064, .048, .046, .062, .035, 0); th = (.026, .038, .038, .036, .032, .031, .030, .017, 0); run = (0, 0, 0, .008, .022, .024, .020, .004, 0)
    l, r = (outer, inner) if (o @ x) < 0 else (inner, outer); s = 1 if (o @ x) > 0 else -1
    blade(p, [at(t) for t in ts[:-1]] + [tip], l, r, th, tuple(v * .8 for v in th), up=face, ts=ts, crown=[s * v for v in run])
    spike(p, n + d * .165 + y * .058, n - d * .190 + o * .012 + y * .040, .068, 6, neck=.42, foot=.85, up=face, flat=.62, both=True, tone=.06, rough=.03, roll=0.)
    leaf(p, n + d * L * .40 + o * .040 + y * .026, n + d * L * .030 + o * .124 + y * .034, .044, .026, up=face, under=1., belly=.46, tone=.06)
    for q in p.pieces: q.fair = 1.                       # it is raised over the head: both its sides are seen
    c.arms.append(dict(name=side, side=k, shoulder=h, elbow=e, wrist=n, tip=tip))
    c.marks["edge" + side] = [tuple(at(t) + o * w) for t, w in zip(ts[:-1], outer)] + [tuple(tip)]; c.marks["tip" + side] = tuple(tip); c.marks["star" + side] = tuple(at(.62) + o * .030); c.marks["out" + side] = tuple(o)


def build():
    c = Body("Crystalling", 11); c.arms = []; c.look = dict(lift=.03, limbs=.6, limblift=.07, violet=-.03, grade=(.86, 1.20, 1.6, 1.9)); thorax(c); abdomen(c); head(c)
    for k, side in SIDES: leg(c, k, side, "F", LEGS["F"]); leg(c, k, side, "B", LEGS["B"], 1.02); scythe(c, k, side)
    return c
