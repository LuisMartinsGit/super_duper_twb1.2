"""The five sects' signs, lines of light let into the ground round their things: on a ward's slab, and larger round a hall's court. No sign says a word or stands for a real faith."""
from crystal import *
import look

def light(a, b, m, w, z):
    """A line of light let into the floor."""
    a, b = V(*a[:2], z), V(*b[:2], z); u = unit(b-a)*w/2; bar(a-u, b+u, w, .036, m + "l", "ward sign", (0, 0, 1))
def spot(p, r, m, z, turn=45.): lathe([(r, 0), (r, .036)], 4, (*p[:2], z-.018), m + "l", "ward sign", 0, rz=turn)
def sign(m, h, d, w=.05, z=.135, big=False):
    """Along the four sides of a square, h half its side, d deep, its lines w wide; it goes round and round, each side like the one before."""
    p = lambda u, v: (u*h, -h + v*d); way = lambda q, k=1.: [light(p(*a), p(*b), m, w*k, z) for a, b in zip(q, q[1:])]
    for i in range(4):
        with place(Rz(90*i)):
            if m == "pure": way([(-.95, .2), (-.24, .2)]); way([(.24, .2), (.95, .2)]); spot(p(0, .2), 2.1*w, m, z, 0); way([(.95, .2), (.95-.9*d/h, 1.)][::-1])
            if m == "ren": way([(-1, 0), (.79, 0), (.79, 1), (-.21, 1)])
            if m == "ant": way([(-.95, 0), (.95, 0)], .8); n = 26 if big else 8; [way([(u, .42), (u, .92 if k % 3 == 1 else .70)], .9) for k in range(n) for u in [-.88 + 1.76*(k+.5)/n]]
            if m == "pros": n = 9 if big else 5; [spot(p(-.76 + 1.28*(k/(n-1))**1.35, .5), w*(.9 + 2.2*k/(n-1)), m, z) for k in range(n)]
            if m == "fort": way([(-.71, .1), (1, .1)], 1.5); n = 11 if big else 4; [way([(u, .1), (u, .85)], 1.1) for k in range(n) for u in [-.43 + 1.0*k/(n-1)*(1.24 if big else 1)]]
def shine(p, m, k=1., reach=3.4):
    """Light of the sect's colour that falls on what is round it."""
    e = V(look.GLOW[m + "l"][1][:3]); q = ap(K.stack[-1], p); K.lamps.append([*q, *(e/max(e)*.42*k), reach])
