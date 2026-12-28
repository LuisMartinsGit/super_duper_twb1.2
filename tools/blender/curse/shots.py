"""shots.py - what the creatures throw and what it leaves: made and painted like they are (opal.py shots:dart ...).

dart: the Veilstinger's crystal, and what the Godsplinter's five prisms throw; great: the light out of its great prism; burst:
crystals that shoot out of the ground where something struck (seven parts, each grows by itself); chip: a splinter."""
import math
import numpy as np
from facets import A, TAU, Body, ball, blade, frame, leaf, loft, spike, unit

SIZE = 1.
Z = A(0, 0, 1)


def dart(c):
    p = c.part("Dart", None, (0, 0, 0)); six = lambda z, r: [A(math.sin(TAU * i / 6) * r, math.cos(TAU * i / 6) * r, z) for i in range(6)]
    loft(p, [[A(0, 0, -.62)], six(-.22, .070), six(.26, .078), [A(0, 0, .56)]], "lance", ts=(0, .42, .82, 1), root=(0, 0, -.62), axis=Z, tone=.12, calm=.4); c.marks["muzzle"] = (0, 0, .56)
    for i in range(4): a = TAU * (i + .2) / 4; e = A(math.sin(a), math.cos(a), 0); leaf(p, e * .058 + Z * -.05, e * .165 + Z * -.50, .034, .022, up=e, tone=.06)


def great(c):
    p = c.part("Orb", None, (0, 0, 0)); ball(p, (0, 0, 0), .40, 12, 7, mat="glow", glow=1.); q = c.part("Ring", "Orb", (0, 0, 0))
    for i in range(7):
        a = TAU * i / 7; e = A(math.sin(a), .35 * math.sin(2 * a), math.cos(a)); t = unit(np.cross(e, A(0, 1, 0))); o = e * (.62 + .07 * (i % 3)); d = unit(t + e * .3); l, w = .20 + .06 * (i % 2), .052; x, y, _ = frame(d, e)
        loft(q, [[o - d * l], [o - x * w, o + y * w * .7, o + x * w, o - y * w * .7], [o + d * l]], "shard", ts=(0, .5, 1), root=o - d * l, axis=d, tone=.1)


def burst(c):
    for i in range(7):
        a = TAU * i / 6 + c.rnd(-.25, .25); lean = 0. if i == 6 else c.rnd(.30, .55); r = 0. if i == 6 else c.rnd(.16, .30); o = A(math.sin(a) * r, 0, math.cos(a) * r); d = unit(A(math.sin(a) * lean, 1, math.cos(a) * lean)); l = 1.15 if i == 6 else c.rnd(.55, .90); w = .135 if i == 6 else c.rnd(.075, .115)
        p = c.part("Spike%d" % i, None, tuple(o)); spike(p, o - d * .10, o + d * l, w, 6, neck=c.rnd(.55, .72), foot=.72, up=(0, 0, 1), roll=c.rnd(0, 1), mat="shard", tone=.16 + .03 * (i % 3), rough=.06, lean=.5)
        b = a + 1.4; e = A(math.sin(b), 0, math.cos(b)); spike(p, o + e * w * .9 - d * .05, o + e * (w * 2.0) + unit(d + e * .5) * l * .42, w * .55, 5, neck=.6, foot=.7, up=(0, 0, 1), mat="shard", tone=.08, rough=.07)


def chip(c):
    p = c.part("Chip", None, (0, 0, 0)); loft(p, [[A(0, 0, -.115)], [A(-.040, 0, -.02), A(.005, .026, .01), A(.036, .004, -.01), A(0, -.022, 0)], [A(.008, 0, .125)]], "shard", ts=(0, .5, 1), root=(0, 0, -.1), axis=Z, tone=.12)


MAKE = dict(dart=dart, great=great, burst=burst, chip=chip)


def build(what):
    c = Body(what.capitalize(), 41); MAKE[what](c); return c
