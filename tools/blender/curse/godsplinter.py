"""godsplinter.py - the Scarab Juggernaut of the concept: a dome of labradorite plates on six pillars, a horn to break walls
with, a great prism on its back and five smaller ones round it.

Read off the concept sheet by turning its camera round (the beast looks 130 degrees, seen from 22 above): the six feet, the two
points where the ridges of the front plate meet, the corners of the seams, the horn and the prisms all agree. The drawing shows
its left side. It is 4.9 m long and stands 2.55 m at the dome, 3.3 m at the prism."""
import math
import numpy as np
from facets import A, TAU, Body, Faces, add, ball, blade, bone, collar, curve, frame, halves, leaf, loft, mix, oneside, planar, raw, shell, spike, tile, turn, unit

SIZE = 1.2
SIDES = ((1, "R"), (-1, "L"))
Y = A(0, 1, 0)

# the front plate, right half: J and K lie on the seam to the wings, A0 to C1 round the head, S1 and S2 are where its ridges meet
FRONT = dict(J=(0, 2.480, .960), K=(.62, 2.270, .965), C3=(1.055, 1.665, 1.005), C2=(.975, 1.300, 1.28), C1=(.64, 1.235, 1.66), A1=(.445, 1.665, 1.75), A0=(0, 1.780, 1.81), S1=(0, 2.215, 1.495), S2=(.695, 1.975, 1.400), G1=(.815, 1.560, 1.490), H=(.350, 2.350, 1.135), V=(.420, 2.000, 1.560))
FRONT_F = [("J", "H", "S1", "H-"), ("J", "K", "H"), ("H", "K", "S2"), ("H", "S2", "V", "S1"), ("S1", "V", "A1", "A0"), ("V", "S2", "A1"), ("S2", "G1", "C1", "A1"), ("S2", "C3", "C2", "G1"), ("G1", "C2", "C1"), ("S2", "K", "C3")]
# how light each of them is and where in the ring of colours it burns (0 emerald, .22 gold, .33 amber, .56 magenta, .67 violet, .78 blue, .89 teal)
FRONT_L = [(.17, .24, -.04), (.11, .90, -.10), (.09, .92, -.08), (.14, .80, -.11), (-.10, .03, .04), (.00, .26, .06), (-.08, .30, .08), (-.17, .80, .03), (-.05, .93, .0), (-.16, .02, .02)]
WING_L = [(.17, .33, -.04), (.11, .33, .0), (.00, .04, .0), (-.14, .82, .04), (-.10, .74, 0), (-.13, .66, .0), (-.10, .88, 0), (-.06, .92, -.05), (.00, .30, -.04), (.05, .90, -.08), (-.04, .80, -.04), (-.10, .08, 0), (-.08, .86, -.03), (-.12, .92, 0), (-.12, .80, 0)]      # the third number: how much of it burns
# a wing case, right side
WING = dict(W1=(.050, 2.505, .800), W3=(.600, 2.295, .800), W8=(.985, 1.885, .820), W9=(1.090, 1.660, .820), W10=(1.225, 1.500, .380), W20=(1.235, 1.470, -.150), D2=(1.120, 1.450, -.660), E1=(.860, 1.380, -1.120), E2=(.450, 1.280, -1.480), E3=(.050, 1.240, -1.600),
            M4=(.050, 1.720, -1.530), M3=(.050, 2.160, -1.180), M2=(.050, 2.460, -.550), M1=(.050, 2.565, .150), W2=(.420, 2.475, .270), W5=(.660, 2.360, -.100), W6=(1.040, 1.960, -.220), W7=(1.135, 1.830, .250), W11=(1.205, 1.640, .050), W12=(1.000, 1.860, -.580), W13=(.900, 1.660, -.970), W14=(.500, 2.060, -1.120), W15=(.500, 2.340, -.550))
WING_F = [("W1", "M1", "W2", "W3"), ("M1", "M2", "W15", "W5", "W2"), ("W3", "W2", "W5", "W6", "W7", "W8"), ("W8", "W7", "W10", "W9"), ("W7", "W11", "W10"), ("W7", "W6", "W12", "W11"), ("W10", "W11", "W20"), ("W11", "W12", "D2", "W20"), ("W5", "W15", "W12", "W6"), ("W15", "M2", "M3", "W14"), ("W15", "W14", "W13", "W12"), ("W12", "W13", "E1", "D2"), ("W14", "M3", "M4", "E2", "W13"), ("W13", "E2", "E1"), ("M4", "E3", "E2")]
# the horn: a blade in the middle plane, thick near its front edge
HORN = dict(TIP=(0, 2.715, 3.280), F4=(0, 2.060, 3.275), F2=(0, 1.310, 2.815), F1=(0, 1.030, 2.400), F0=(0, .800, 2.020), R4=(0, 2.330, 3.070), R3=(0, 2.085, 2.900), R2=(0, 1.775, 2.620), PR=(0, 1.880, 2.500), R1=(0, 1.550, 2.200), R0=(0, 1.490, 1.900), M4=(.062, 2.130, 3.195), M3=(.125, 1.520, 2.800), N=(.170, 1.610, 2.640), Q1=(.260, 1.400, 2.270), Q0=(.300, 1.330, 2.000), Q2=(.300, 1.105, 2.130))
HORN_F = [("TIP", "F4", "M4"), ("TIP", "M4", "R4"), ("F4", "F2", "M3", "M4"), ("M4", "M3", "N", "R3", "R4"), ("N", "R2", "R3"), ("N", "PR", "R2"), ("N", "R1", "PR"), ("N", "Q1", "R1"), ("M3", "Q1", "N"), ("F2", "F1", "Q2", "M3"), ("M3", "Q2", "Q1"), ("F1", "F0", "Q2"), ("Q1", "Q0", "R0", "R1"), ("Q1", "Q2", "Q0"), ("R0", "Q0", "Q2", "F0")]
# six legs, right side: hip, knee, ankle, middle of the foot; which way its claws point (0 ahead, 90 outward)
LEGS = dict(F=([(.50, .92, 1.23), (1.13, 1.10, 1.10), (1.27, .30, 1.60), (1.30, 0, 1.76)], (-10, 48), 20.), M=([(.70, 1.04, .62), (1.30, 1.21, .42), (1.39, .29, .12), (1.45, 0, .02)], (72, 126), 100.), B=([(.56, 1.03, -.50), (1.06, 1.20, -.82), (1.05, .31, -1.25), (1.06, 0, -1.40)], (128, 178), 150.))
# the pillar: (sideways, outward, down from the knee)
PILLAR = dict(T=(.10, .10, -.30), UL=(-.13, .19, -.05), UR=(.20, .16, .17), C=(.015, .285, .17), TR=(.23, .06, 0), SL=(-.235, .07, .14), ML=(-.17, .20, .33), P=(-.06, .25, .42), MR=(.20, .15, .42), SR=(.25, .03, .40), BL=(-.24, .15, .60), BC=(-.04, .245, .66), BR=(.14, .205, .745), BSL=(-.265, .02, .64), BSR=(.255, .04, .75), KL=(-.15, -.17, -.02), KR=(.15, -.17, -.02), QL=(-.17, -.18, .60), QR=(.17, -.18, .66))
PILLAR_F = [("T", "UL", "C"), ("T", "C", "UR", "TR"), ("UL", "SL", "ML", "C"), ("ML", "P", "C"), ("ML", "BL", "BC", "P"), ("C", "P", "MR", "UR"), ("P", "BC", "BR", "MR"), ("TR", "UR", "MR", "SR"), ("SR", "MR", "BR", "BSR"), ("SL", "BSL", "BL", "ML"), ("T", "UL", "SL", "KL"), ("T", "TR", "KR"), ("T", "KR", "KL"), ("KL", "SL", "BSL", "QL"), ("KR", "QR", "BSR", "SR", "TR"), ("KL", "QL", "QR", "KR"), ("BL", "BSL", "QL", "QR", "BSR", "BR", "BC")]


def hull(c):
    p = c.part("Body", None, (0, 1.35, .05))
    # the dark thing under the plates
    def ring(z, w, lo, hi, n=14, k=1.): m, h = (lo + hi) / 2, (hi - lo) / 2; return [A(math.copysign(abs(math.cos(a)) ** .85, math.cos(a)) * w * k, m + math.copysign(abs(math.sin(a)) ** .9, math.sin(a)) * h * k, z) for a in (TAU * i / n for i in range(n))]
    S = ((1.66, .34, .86, 1.46), (1.45, .56, .74, 1.76), (1.10, .80, .64, 2.10), (.70, .92, .60, 2.28), (.10, .96, .60, 2.36), (-.45, .90, .64, 2.26), (-.95, .72, .72, 1.98), (-1.32, .44, .88, 1.62), (-1.50, .16, 1.08, 1.36))
    loft(p, [ring(*s) for s in S], "joint", root=(0, 1.3, .4), axis=(0, 0, 1), tone=-.04, opal=.2, vein=1.)
    for z, w, lo in ((1.22, .74, .655), (.86, .90, .600), (.46, .95, .590), (.06, .96, .585), (-.34, .92, .610), (-.74, .80, .665), (-1.10, .62, .775)):       # belly bands
        loft(p, [ring(z + dz, w, lo, 1.60, 14, k) for dz, k in ((-.150, .97), (-.100, 1.035), (.100, 1.035), (.150, .97))], "joint", root=(0, .6, z), axis=(0, 0, 1), tone=.05, opal=.3, vein=.7)
    return p


def front(c):
    p = c.part("Front", "Body", (0, 2.20, 1.0)); V, F, at = halves(FRONT, FRONT_F); F.look = [FRONT_L[i] for i in F.src]; _, V, L = shell(p, V, F, (0, 1.30, .70), keep=.05, out=.045, drop=.030, deep=.115, back=.10, root=(0, 1.3, .8), axis=(0, .5, 1), tone=.02, rimkw=dict(tone=.05))
    c.marks["stars"] = [tuple(V[at[k]]) for k in ("S1", "S2", "S2-", "A0")]


def wings(c):
    for k, side in SIDES:
        p = c.part("Wing" + side, "Body", (k * .10, 2.42, .74)); V, F, at = oneside(WING, WING_F, k); F = Faces(F); F.look = WING_L; shell(p, V, F, (k * .30, 1.20, -.30), out=.045, drop=.030, deep=.115, back=.10, root=(k * .3, 1.3, -.3), axis=(k * .4, 1, -.2), tone=.0, rimkw=dict(tone=.03))


def prism(p, base, d, l, w, mat="prism", tip=.22, roll=.0, flat=False, **kw):
    """A six-sided crystal: pointed, or cut off flat with a hollow in its end."""
    base, d = np.asarray(base, float), unit(d); x, y, _ = frame(d, (0, 0, 1) if abs(d[1]) > .8 else Y); r = lambda s, k: [base + d * s + (x * math.cos(TAU * i / 6 + roll) + y * math.sin(TAU * i / 6 + roll)) * w * k for i in range(6)]
    if flat: return loft(p, [r(0, .92), r(l - .02, 1.), r(l, .90), r(l, .74), r(l - .10, .66)], mat, ts=(0, .9, 1, 1, .95), root=base, axis=d, **kw)
    top = [base + d * (l - tip * (1 + .16 * math.cos(TAU * i / 6 + 1.))) + (x * math.cos(TAU * i / 6 + roll) + y * math.sin(TAU * i / 6 + roll)) * w for i in range(6)]; return loft(p, [r(0, .92), top, [base + d * l]], mat, ts=(0, 1 - tip / l, 1), root=base, axis=d, **kw)


def turret(c, i, parent, base, d, l, w, inside, teeth=6):
    """A prism in a ring of blunt teeth; it turns in its socket."""
    base, d = A(*base), unit(A(*d)); p = c.by[parent]; x, y, _ = frame(d); collar(p, base - d * .035, d, w * 1.75, .10, 9, tone=.02)
    for j in range(teeth):
        a = TAU * (j + c.rnd(-.18, .18)) / teeth; e = x * math.cos(a) + y * math.sin(a); q = c.rnd(.85, 1.2); leaf(p, base - d * .08 + e * w * 1.38, base + d * .165 * q + e * w * (1.98 + c.rnd(-.1, .15)), w * .80 * q, w * .46, up=e, belly=.46, shoulder=(.78, .78), foot=.84, mat="shell", tone=.12, opal=.7)
    t = c.part("Turret%d" % i, parent, base); prism(t, base - d * .10, d, l + .10, w, roll=c.rnd(0, 1), tip=l * .22, tone=.05); c.marks["turret%d" % i] = (tuple(base), tuple(base + d * l))


def cannon(c):
    p = c.by["Body"]; d = unit(A(0, .735, .678)); b = A(0, 2.44, .115); x, y, _ = frame(d, A(0, 0, 1)); L = 1.02
    collar(p, b + d * .06, d, .370, .16, 10, mat="rim", tone=.06, lip=.22); collar(p, b + d * .10, d, .300, .13, 12, tone=.0)
    t = c.part("Cannon", "Body", b); prism(t, b - d * .10, d, L + .10, .208, roll=math.pi / 6, flat=True, tone=.06)
    o = c.part("Orb", "Cannon", b + d * (L - .015)); ball(o, b + d * (L - .015), .142, 12, 7, mat="glow", glow=1.); c.marks["muzzle"] = tuple(b + d * (L + .06)); c.marks["bore"] = (tuple(b), tuple(b + d * L))
    for j, (deg, l, w) in enumerate(((0, .34, .088), (52, .30, .082), (104, .33, .090), (152, .29, .078), (208, .29, .078), (256, .33, .090), (308, .30, .082))):          # a cup of leaves round its foot
        a = math.radians(deg); e = x * math.sin(a) + y * math.cos(a); leaf(p, b + d * .04 + e * .240, b + d * (l + .17) + e * .335, w * 1.25, .050, up=e, belly=.44, shoulder=(.74, .66), foot=.72, mat="crystal", tone=.04)
    # raised plates behind it, like a collar turned up
    for k, side in SIDES: tile(p, [A(k * .350, 2.480, .50), A(k * .300, 2.760, .06), A(k * .255, 2.730, -.300), A(k * .340, 2.430, -.440), A(k * .470, 2.400, .02)], (k * .05, 2.40, .0), h=.030, bevel=.050, deep=.075, tone=.02)
    tile(p, [A(-.270, 2.460, -.430), A(-.200, 2.880, -.290), A(.060, 2.960, -.250), A(.215, 2.820, -.300), A(.270, 2.440, -.430)], (0, 2.45, .1), h=.030, bevel=.050, deep=.075, tone=.0)


def head(c):
    p = c.part("Head", "Body", (0, 1.30, 1.62)); Z = A(0, 1.18, 1.72)
    V, F, _ = halves(dict(T=(0, 1.590, 1.60), U=(0, 1.480, 1.98), A_=(.33, 1.470, 1.62), B=(.29, 1.360, 2.02), C=(.44, 1.130, 1.58), D=(.35, 1.030, 2.05), E=(.36, .850, 1.66), G=(.20, .800, 2.04), H=(0, .760, 1.60), I=(0, .740, 2.03), K=(0, 1.2, 1.46)),
        [("T", "A_", "B", "U"), ("A_", "C", "D", "B"), ("C", "E", "G", "D"), ("E", "H", "I", "G"), ("U", "B", "D", "G", "I"), ("T", "K", "A_"), ("A_", "K", "C"), ("C", "K", "E"), ("E", "K", "H")]); add(p, V, F, "joint", root=(0, 1.2, 1.6), axis=(0, 0, 1), tone=.05, opal=.3)
    # plates: the top one lies over the middle
    tile(p, [(-.27, 1.600, 1.60), (-.285, 1.530, 1.90), (-.150, 1.565, 2.085), (0, 1.590, 2.150), (.150, 1.565, 2.085), (.285, 1.530, 1.90), (.27, 1.600, 1.60)], Z, h=.040, bevel=.045, tone=.06)
    for k, side in SIDES:
        q = lambda *v: [A(k * a, b, d) for a, b, d in v]
        tile(p, q((.325, 1.545, 1.58), (.345, 1.455, 1.88), (.440, 1.360, 1.88), (.475, 1.400, 1.60)), Z, h=.028, bevel=.032, tone=.04)
        tile(p, q((.180, 1.545, 2.090), (.315, 1.480, 1.915), (.445, 1.345, 1.915), (.425, 1.270, 2.085), (.330, 1.345, 2.205), (.215, 1.480, 2.190)), Z, h=.034, bevel=.034, tone=.08)
        tile(p, q((.490, 1.345, 1.560), (.455, 1.300, 1.900), (.425, 1.225, 2.110), (.375, 1.090, 2.205), (.410, 1.080, 2.060), (.470, 1.180, 1.880), (.505, 1.240, 1.560)), Z, h=.024, bevel=.028, tone=.0)
        tile(p, q((.515, 1.175, 1.560), (.485, 1.105, 1.850), (.425, 1.020, 2.030), (.370, .960, 2.085), (.350, .880, 1.990), (.420, .880, 1.720), (.480, .970, 1.560)), Z, h=.034, bevel=.040, tone=.02)
        tile(p, q((.360, 1.055, 2.190), (.345, .930, 2.110), (.215, .800, 2.080), (.095, .735, 2.075), (.110, .860, 2.200), (.215, .965, 2.255)), Z, h=.030, bevel=.030, tone=.02)
        # the eye: a slit between the long plate and the cheek
        e, d, n = A(k * .472, 1.136, 1.965), unit(A(-k * .30, -.42, 1)), unit(A(k * .88, .12, .46)); x = unit(np.cross(n, d)); x = x if x[1] > 0 else -x
        for w, l, h, m, g in ((.104, .280, .014, "joint", 0), (.072, .205, .040, "eye", 1.)): loft(p, [[e - d * l * .5], [e - x * w * .5 - n * .03, e + n * h, e + x * w * .7 - n * .03, e - n * .05], [e + d * l * .5]], m, root=e, glow=g)
        # jaws: an outer hook of two pieces and an inner fang
        a, b, g, t = A(k * .350, .900, 1.790), A(k * .490, .730, 1.820), A(k * .490, .570, 1.930), A(k * .215, .400, 2.210); h = c.part("JawA" + side, "Head", a); collar(h, a, b - a, .085, .07, 8, tone=.05); bone(h, a, b, .066, up=(0, 0, 1), stations=((0, .85), (.25, 1), (.80, 1), (1, .8)), mat="talon", tone=.03); ball(h, b, .055, 7, 4)
        h = c.part("JawB" + side, "JawA" + side, b); blade(h, [b - A(0, -.04, .02), mix(b, g, .55) + A(k * .025, 0, -.01), g + A(k * .01, -.01, .02), mix(g, t, .55) + A(k * .045, -.028, .03), t], (.055, .075, .070, .045, 0), (.055, .075, .070, .045, 0), (.055, .066, .062, .040, 0), (.045, .050, .045, .028, 0), up=(k, .1, .6), mat="hook", tone=.02)
        h = c.part("Fang" + side, "Head", (k * .150, .800, 1.970)); blade(h, [A(k * .165, .830, 1.955), A(k * .190, .725, 2.000), A(k * .160, .635, 2.050), A(k * .070, .545, 2.090)], (.055, .055, .034, 0), (.055, .055, .034, 0), (.055, .050, .030, 0), (.040, .034, .020, 0), up=(k * .5, .1, 1), mat="hook", tone=.02)
    tile(p, [(0, .900, 2.290), (.082, .815, 2.180), (.060, .690, 2.070), (0, .640, 2.050), (-.060, .690, 2.070), (-.082, .815, 2.180)], Z, h=.034, bevel=.030, tone=.06)                                   # the nose
    V, F, at = halves(HORN, HORN_F); V = planar(V, F, .05); p = c.part("Horn", "Head", (0, 1.25, 2.02)); add(p, V, F, "horn", t=np.array([dict(TIP=1., F4=.72, M4=.74, R4=.80, R3=.66, F2=.42, M3=.45, N=.40, R2=.48, PR=.42, R1=.22, F1=.22, Q1=.16, Q2=.12, Q0=.04, R0=0., F0=.02)[k.rstrip("-")] for k in at]), root=(0, 1.2, 2.0), axis=(0, .5, 1), tone=.08, calm=.4)
    c.marks["horn"] = [tuple(V[at[k]]) for k in ("F0", "F1", "F2", "F4", "TIP")]; c.marks["horntip"] = tuple(V[at["TIP"]])


# a wing, spread: along it, back from its front edge, up out of its plane. Six panes between dark veins
PANE = dict(R0=(.02, -.05, 0), L1=(.64, -.19, 0), L2=(1.46, -.17, 0), T=(2.46, .20, -.05), M1=(.68, .10, .055), M2=(1.50, .16, .060), B0=(.10, .16, -.01), B1=(.48, .56, -.05), B2=(1.02, .90, -.09), B3=(1.68, .90, -.09), B4=(2.20, .62, -.07))
PANE_F = [("R0", "L1", "M1"), ("L1", "L2", "M2", "M1"), ("L2", "T", "B4", "M2"), ("M1", "M2", "B3", "B2"), ("R0", "M1", "B2", "B1", "B0"), ("M2", "B4", "B3")]


def flight(c):
    """What it keeps folded under the wing cases until the one time it flies: two wings, each of six thin panes of light crystal."""
    for k, side in SIDES:
        h = A(k * 3.70, 2.18, .50); p = c.part("Hind" + side, "Body", h).stow((k * .42, 2.18, .50)); q = {n: h + A(k * u, w, -v) for n, (u, v, w) in PANE.items()}; up = A(0, 1, 0)
        for i, f in enumerate(PANE_F):
            P = np.array([q[n] for n in f]); m = P.mean(0); r = lambda s, y: [m + (v - m) * (1 - s / max(np.linalg.norm(v - m), .2)) + up * y for v in P]
            loft(p, [r(.085, -.012), r(.030, 0), r(.085, .012)], "crystal", ts=(0, .5, 1), root=h, axis=(k, 0, -.3), tone=.20 - .03 * (i % 3), opal=1., hue=(.1, .5, .8, .35, .0, .65)[i] * .5)
        for line, w in ((("R0", "L1", "L2", "T"), (.052, .046, .034, .006)), (("R0", "M1", "M2", "B4"), (.034, .030, .024, .005)), (("M1", "B2"), (.022, .005)), (("M2", "B3"), (.022, .005)), (("R0", "B1"), (.028, .005))):
            blade(p, [q[n] for n in line], w, w, [x * .75 for x in w], [x * .75 for x in w], up=up, mat="prism", tone=.06, vein=1.)
        c.marks["tip" + side] = [tuple(q[n]) for n in ("T", "B3")]


def leg(c, k, side, name):
    (h, n, a, t), claws, out = LEGS[name]; h, n, a, t = (A(k * v[0], v[1], v[2]) for v in (h, n, a, t)); m = name + side; g = math.radians(out); D = A(k * math.sin(g), 0, math.cos(g)); s = {"F": 1.06, "M": 1.0, "B": .92}[name]; u = unit(n - h)
    p = c.by["Body"]
    for q, r, w in ((-.02, .270, .10), (.055, .225, .08)): collar(p, h + u * q, u, r * s, w, 11, tone=.03 + q)
    p = c.part("Femur" + m, "Body", h); x, y, _ = frame(u, Y); bone(p, h - u * .04, n - u * .10, .182 * s, up=Y, stations=((0, .80), (.16, .98), (.55, .92), (.90, 1.08), (1, .92)), sides=6, roll=0., flat=.92, mat="shell", tone=-.02, opal=.8, rough=.04)
    for q, r, w in ((-.105, .172, .055), (-.045, .150, .06)): collar(p, n + u * q, u, r * s, w, 10, tone=.10)
    ball(p, n, .140 * s, 9, 5, tone=.0)
    # the pillar, cut from one stone
    p = c.part("Tibia" + m, "Femur" + m, n); S = unit(a - n); O = unit(D - S * (D @ S)); X = np.cross(S, O); X = X if X @ A(0, 0, -1 if name == "F" else 1) > 0 else -X; l = np.linalg.norm(a - n) / .955; q = lambda v, w, z: n + X * v * s + O * w * s + S * (z + .185) * l * s ** .5
    V, F, _ = oneside(PILLAR, PILLAR_F); V = planar(V, F, .03); add(p, np.array([q(*v) for v in V]), F, "shell", root=n, axis=S, tone=.05)
    loft(p, [[q(math.cos(TAU * i / 8) * r, math.sin(TAU * i / 8) * r * .92 + .015, z) for i in range(8)] for z, r in ((.52, .16), (.64, .205), (.715, .190), (.78, .13))], "joint", root=a, tone=.08)
    spike(p, q(.215, -.02, .52), q(.350, .02, -.02), .072 * s, 5, neck=.52, foot=.8, up=O, both=True, mat="crystal", hue=1., tone=.02, flat=.7); spike(p, q(.225, .02, .72), q(.300, .05, .36), .055 * s, 5, neck=.5, foot=.8, up=O, both=True, mat="crystal", hue=1., tone=-.02, flat=.7)
    # the foot: a joint with a plate in front, thick claws spread to the way it stands
    p = c.part("Foot" + m, "Tibia" + m, a); b = a * A(1, 0, 1) + Y * .185; ball(p, b, .158 * s, 9, 5, squash=(1, .95, 1), tone=.06)
    ring = [b + D * .125 * s + Y * .035 + (np.cross(Y, D) * math.cos(TAU * i / 6 + .5) * .120 + Y * math.sin(TAU * i / 6 + .5) * .090 - D * abs(math.cos(TAU * i / 6 + .5)) * .035) * s for i in range(6)]; tile(p, ring, b, h=.034, bevel=.034, deep=.06, tone=.10)
    for deg, r, w in [(claws[0], .530, .112), (claws[1], .530, .112), ((claws[0] + claws[1]) / 2 + 180, .330, .085)]:
        g = math.radians(deg); d = A(k * math.sin(g), 0, math.cos(g)); r *= s; w *= s; f = b * A(1, 0, 1)
        blade(p, [b + d * .05 * s - Y * .02, f + d * r * .44 + Y * .172 * s, f + d * r * .60 + Y * .125 * s, f + d * r], (w * .70, w * 1.02, w * .86, 0), (w * .70, w * 1.02, w * .86, 0), (w * .70, w * .98, w * .85, 0), (w * .75, w * 1.0, w * .72, 0), up=Y, mat="talon", tone=.0, ts=(0, .45, .62, 1))
    c.legs.append(dict(name=m, side=k, hip=h, knee=n, ankle=a, toe=b * A(1, 0, 1), out=D))


def build():
    c = Body("Godsplinter", 5); c.look = dict(grade=(.76, .88, -2.4, .5)); hull(c); front(c); wings(c); head(c); cannon(c)
    turret(c, 0, "WingL", (-.880, 2.130, .640), (-.800, .580, .10), .80, .108, None); turret(c, 1, "WingR", (.880, 2.130, .700), (.700, .620, .35), .78, .106, None)
    turret(c, 2, "WingL", (-.800, 2.130, -.600), (-.750, .580, -.30), .66, .102, None); turret(c, 3, "WingR", (.760, 2.300, .080), (.600, .780, -.10), .58, .092, None); turret(c, 4, "Body", (0, 2.330, -.860), (-.03, 1, -.12), .46, .094, None)
    x = c.part("Spur", "Body", (-.16, 2.28, -.93)); spike(x, (-.150, 2.260, -.930), (-.260, 2.560, -1.060), .058, 6, neck=.66, foot=.85, up=(0, 0, 1), mat="prism", tone=.0)
    for k, side in SIDES:
        for n in "FMB": leg(c, k, side, n)
    flight(c); return c
