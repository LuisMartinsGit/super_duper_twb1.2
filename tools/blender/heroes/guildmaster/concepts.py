"""concepts.py: phase 1 of the Guildmaster, four ideas in clay on one man. The developer chose the vault, and a walking staff over a sword. The model the
game gets is in model.py; this file only makes phase 1 drawable again (phase1.py).

figure.py is the man, his clothes and his stance. gear.py is what tells the four apart. Everything is built in the metres of a man of 1.80 m
(docs/Design/Art_Direction.md, section 14) and drawn 1.18 times larger, as the game draws its heroes (UnitWorldScale.asset, eliteScale).
"""
import math
from mathutils import Matrix, Vector
import figure, gear
from kit import shapes as K

DRAWN = 1.18


def drawn(parts):
    for p in parts: p.v = [Vector(v) * DRAWN for v in p.v]
    return parts


def man(close=.22, **stance):
    """He as he stands. close: how far his right hand is shut."""
    figure.RIGHT[0] = close; BN, D = figure.stand(**stance); return figure.dressed(D), D


def palm(D):
    """The middle of his open right hand."""
    J = figure.figure().joint; k = sum((Vector(J[f"finger{f}-1.R____head"]) for f in (2, 3, 4, 5)), Vector()) / 4; return D["hand_R"] @ k.lerp(Vector(J["wrist.R____head"]), .45)


def shoulder():
    """Where the pole of the balance lies: over the ridge of his right shoulder."""
    P, _ = man(); r = [v for p in P if p.name == "ridge_R" for v in p.v]; x0, x1 = min(v.x for v in r), max(v.x for v in r); top = max((v for v in r if abs(v.x - (x0 * .55 + x1 * .45)) < .03), key=lambda v: v.z); return tuple(top + Vector((0, 0, .172)))


def carrying():
    """His right fist round the pole, a forearm before the shoulder."""
    _, w, bow = gear.pole(shoulder()); return man(close=.32, right=(tuple(bow(.655)), tuple(w), (-.35, -.55, -1)))


def wired(D):
    """Where the hose leaves his bracer: at its lower rim, below the forearm."""
    J = figure.figure().joint; e, w = (D["forearm_R"] @ Vector(J[f"{n}.R____head"]) for n in ("lowerarm01", "wrist")); return tuple(e.lerp(w, .42) + Vector((0, 0, -.062)))


# what his own right hand does in each gesture of the great one: place of the wrist, where the fingers point, where the palm looks, where the elbow goes
OWN = {"pay": {}, "give": dict(right=((-.44, -.39, 1.235), (-.18, -.96, -.20), (0, -.15, -1), (-.6, .5, -.4))), "seize": dict(close=1.0, right=((-.455, -.270, 1.545), (-.05, -.22, .97), (.25, -.95, -.10), (-.75, .25, -.60))),
       "strike": dict(right=((-.33, -.50, 1.130), (.10, -.72, -.68), (.10, -.55, -.83), (-.8, .3, -.2))), "run": dict(right=((-.47, -.12, 1.055), (-.20, -.80, -.56), (.95, -.15, -.10), (-.4, .9, -.1)))}


def hand(what="pay"):
    P, D = man(**OWN[what]); o = P + gear.great_hand(coins=what == "pay", bracer=wired(D), **gear.GESTURES[what])
    if what == "pay": o.append(figure.cube("ownhand", "root", .046, palm(D) + Vector((0, 0, .046)), 25))
    return drawn(o)
def fan(): P, D = man(); q = palm(D); return drawn(P + gear.fan(offer=K.tr(q.x, q.y, q.z + .043) @ K.rot("Z", -14) @ K.rot("Y", -88) @ K.tr(0, 0, -.20)))
def balance():
    P, D = carrying(); return drawn(P + gear.balance(shoulder()))


# the chosen one at work. right: where his fist is, along which line the staff points, where the elbow goes. grip: how far the fist is from the staff's foot.
# vault: drawers, door, arms (0 shut, 1 open). shrug: how far the shoulder lifts, in degrees
WORK = {"rest": dict(right=((-.53, -.36, 1.19), (.02, -.04, 1), (-.55, .55, -.60)), grip=1.185, vault=(0, 0, 0), shrug=0),
        "restock": dict(right=((-.67, -.22, 1.19), (-.02, -.05, 1), (-.80, .30, -.50)), grip=1.185, vault=(1, 0, 1), shrug=4),
        "seize": dict(right=((-.48, -.52, 1.38), (-.10, -.52, .85), (-.80, .30, -.50)), grip=.62, vault=(0, 1, 0), shrug=14),
        "raise": dict(right=((-.50, -.22, 1.55), (-.42, .55, .72), (-.62, .45, -.60)), grip=.40, vault=(0, 0, 0), shrug=16),
        "strike": dict(right=((-.35, -.42, 1.07), (.10, -.93, .36), (-.80, .25, -.40)), grip=.40, vault=(0, 0, 0), shrug=0),
        "run": dict(right=((-.52, .00, 1.00), (-.10, -.97, .20), (-.60, .75, .10)), grip=.70, vault=(0, 0, 0), shrug=0)}
ROUND = {("strike", "rest"): (-.10, -.04, .10), ("rest", "raise"): (-.06, -.04, .06), ("run", "raise"): (-.06, 0, 0), ("raise", "strike"): (-.14, -.04, 0), ("rest", "run"): (-.12, 0, .06)}               # how far the fist goes out of its way between two of them


def way(a, b, t):
    """A gesture between two of WORK: the fist goes in a line or round what is in its way, the staff turns the shorter way and slides through his hand."""
    A, B = WORK[a], WORK[b]; mix = lambda p, q: Vector(p).lerp(Vector(q), t); u, v = (Vector(w["right"][1]).normalized() for w in (A, B)); line = Matrix.Rotation(u.angle(v) * t, 3, u.cross(v)) @ u if u.angle(v) > 1e-4 else u; num = lambda k: A[k] + (B[k] - A[k]) * t
    p = mix(A["right"][0], B["right"][0]) + Vector(ROUND.get((a, b), ROUND.get((b, a), (0, 0, 0)))) * math.sin(math.pi * t); return dict(right=(tuple(p), tuple(line), tuple(mix(A["right"][2], B["right"][2]))), grip=num("grip"), vault=tuple(x + (y - x) * t for x, y in zip(A["vault"], B["vault"])), shrug=num("shrug"))


def vault(what="rest", grown=3):
    w = WORK[what] if isinstance(what, str) else what; P, D = man(close=.55, right=w["right"], shrug=w["shrug"]); return drawn(P + gear.strongroom(grown, *w["vault"]) + gear.staff(gear.upright(figure.held(D), w["right"][1]), w["grip"]))


def armed(grown=3):
    """The other answer to his weapon: a sword, held ready."""
    line = (-.42, -.34, .84); P, D = man(close=.55, right=((-.50, -.38, 1.13), line, (-.55, .55, -.60))); return drawn(P + gear.strongroom(grown) + gear.weapon("long", "sword", gear.upright(figure.held(D), line, (.6, -.8, 0))))
