"""Ruin A, second build: the approved pillars and great gate, now standing inside what is left of four towers and the walls between them."""
from fort import *
import ruins
G1 = 1.79                                            # the two gate posts
def gate_stones():
    group("Old stones: great gate")
    for s in (-1, 1): mono(1.22, 1.50, 4.45, (s*G1, -3.72, F), seed=11 + s, taper=.90, chips=2, name="gate post", worn=.12)
    mono(5.45, 1.66, 1.20, (.02, -3.72, F+4.40), seed=5, taper=.95, chips=4, worn=.13, name="gate beam", ry=.6); seal((.05, -4.50, F+5.02), .40, 87)
def pillars(st):
    group("Old stones: posts"); H = 3.05
    for i, (x, y) in enumerate(((-X, -1.15), (-X, 1.45), (X, -1.15), (X, 1.45), (-1.35, 4.05), (1.35, 4.05))): mono(1.06, 1.06, H, (x, y, F), seed=21+i, taper=.90, chips=2, name="post", rz=(i*37 % 7) - 3)
    beam = lambda x, y, L, ax, s: mono(*((L, 1.12, .82) if ax == "x" else (1.12, L, .82)), (x, y, HB), seed=s, taper=.95, chips=3, name="beam"); group("Old stones: beams"); beam(-X, .15, 3.75, "y", 41); beam(0, 4.05, 3.85, "x", 43)
    if not wild(st): beam(X, .15, 3.65, "y", 42)
def ruin_F(st):
    MOVE.clear()
    group("Old stones: floor"); paving(st, 3); gate_stones(); pillars(st)
    if wild(st):
        # what is left of the four towers: the nearest one has gone, the farthest still stands three men high
        group("Old stones: towers"); old_tower(-1, -1, (1.05, .95), 1, miss=((1, 1), (1, 2))); old_tower(1, -1, (1.10, 1.00, .92, .86), 2, miss=((3, 0), (3, 1), (2, 1))); old_tower(-1, 1, (1.08, .98, .92, .86), 3, miss=((3, 0), (3, 1), (2, 0))); old_tower(1, 1, (1.12, 1.05, 1.0, .95, .90, .84), 4, miss=((5, 0), (5, 2), (4, 0)))
        group("Old stones: walls"); w = lambda s, y0, y1, c, sd, miss=(): old_wall(*side(s, y0, y1, 4.08), F-.08, c, .92, sd, miss)
        w("left", -2.36, -1.70, (.98, .84), 5); w("left", -.60, .90, (.98, .84), 6, ((1, 0),)); w("left", 2.0, 2.38, (1.0, .9), 7); w("right", -2.36, -1.70, (.98, .9, .8), 8); w("right", -.60, .90, (.98, .9), 9, ((1, 1),)); w("right", 2.0, 2.38, (1.0, .9, .9), 10)
        w("back", -2.36, -1.90, (1.0, .9, .8), 11); w("back", -.80, .80, (1.0, .92, .85), 12, ((2, 0),)); w("back", 1.90, 2.36, (1.0, .9, .85), 13)
        group("Fallen stones")
        mono(1.02, 1.02, 2.6, (-2.62, -1.72, .72), rz=58, rx=90, seed=34, taper=.9, chips=3, name="fallen post"); fit(1.30, 1.15, .92, (-2.35, -3.00, .26), 75, name="fallen tower stone", rz=33, rx=9, ry=-7, chips=3, worn=.07); fit(1.10, 1.05, .86, (-1.05, -1.55, .30), 76, name="fallen tower stone", rz=-24, rx=-8, ry=8, chips=3, worn=.07)
        mono(1.10, 3.35, .80, (X-.10, .55, .62), seed=44, rx=40, chips=3, name="slipped beam"); mono(2.9, 2.1, .55, (1.05, 1.45, .30), rz=24, ry=-13, rx=6, seed=45, chips=4, name="fallen roof slab"); mono(1.6, 1.3, .5, (-1.35, 1.9, .34), rz=-31, rx=8, seed=46, chips=4, name="roof slab piece"); fit(1.15, 1.05, .85, (-2.45, 2.75, .30), 77, name="fallen tower stone", rz=40, rx=11, chips=3, worn=.07)
        rubble((-3.0, -2.6, .38), 9, .55, 4); rubble((1.5, 0, .38), 9, 1.3, 5, (.10, .30)); rubble((2.4, -2.6, .38), 5, .4, 6); rubble((-2.7, 2.9, .38), 6, .5, 7); rubble((-3.5, -4.0, 1.25), 4, .4, 3, (.10, .22))
ruins.RUIN["A"] = ruin_F
