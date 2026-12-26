"""engines.py - the three engines of the Siege Yard, piece by piece (kit.py). The front is -Y.

One family with the wall's cannon (painted_buildings/walls/al_walls.py): red lacquer cheeks with gold feet, a dark iron
breech, glass full of aether between copper coils, brass and gold, enamel in the player's colour. What makes them more
than machines hangs in the air: the heart above the breech, the rings before the muzzle, the stone over its claws, the
beam of the ram in its two hoops."""
import math, random
from kit import *


def eye(p, r, T=None):
    """A lens in a gold mount, looking along the local Z."""
    m = (T or Matrix()) @ at(p); lathe([(r * 1.35, 0), (r * 1.35, r * .28), (r * 1.02, r * .46)], "gold", m, 14); lathe([(r * 1.0, r * .30), (r * .78, r * .62), (0, r * .78)], "eye", m, 14)


def post_rings(a, b, r, mat="gold", many=2, w=.05):
    a, b = V(a), V(b); d = (b - a); L = d.length; d.normalize()
    for i in range(many): c = a + d * (L * (i + .5) / many); cyl(c - d * w / 2, c + d * w / 2, r, mat, 14)


def wheel(R, w, spokes=8, light=True):
    """A wheel that turns about X, its middle in the part's pivot: iron tyre, brass rim, gold spokes, aether in the hub."""
    T = _side()
    annulus(R, R * .86, w, "iron", T, teeth=0, n=28); annulus(R * .875, R * .72, w * .72, "brass", T, n=28)
    for i in range(spokes):
        m = T @ at(rz=360 / spokes * i)
        slab([(R * .20, -R * .065), (R * .74, -R * .040), (R * .74, R * .040), (R * .20, R * .065)], w * .42, "red", m, w * .06)
    lathe([(R * .27, -w * .62), (R * .27, w * .62)], "gold", T, 14); lathe([(R * .17, -w * .92), (R * .20, -w * .60), (R * .20, w * .60), (R * .17, w * .92)], "iron", T, 14)
    if light:
        for s in (-1, 1): torus(R * .235, R * .030, "aether", T @ at((0, 0, s * w * .64)), 20, 5)
        for i in range(spokes): m = T @ at(rz=360 / spokes * (i + .5)); lathe([(R * .034, -w * .52), (R * .034, w * .52)], "gold", m @ at((R * .93, 0, 0)), 6)


def _side():
    p = kit_open().world; return frame(p, (0, 1, 0), (1, 0, 0))


def kit_open():
    import kit; return kit._open


def tank(p, h, r, up=(0, 0, 1), side=(1, 0, 0)):
    """Glass full of aether between two gold caps, in a copper cage."""
    T = frame(p, side, up)
    lathe([(r * 1.12, 0), (r * 1.18, .03), (r * 1.12, .10), (r * .98, .12)], "gold", T, 14); lathe([(r * .92, .10), (r * .96, h * .5), (r * .92, h - .10)], "aether", T, 14)
    lathe([(r * .98, h - .12), (r * 1.12, h - .10), (r * 1.18, h - .03), (r * .70, h + .02), (r * .42, h + .07)], "gold", T, 14)
    for i in range(4): m = T @ at(rz=45 + 90 * i); box((.028, .036, h - .16), (r * 1.06, 0, h / 2), "copper", m, .006)
    torus(r * 1.05, .020, "copper", T @ at((0, 0, h * .5)), 18, 5)


def shield(T, w, h, mat="player"):
    """An engine's shield: enamel in a gold rim, with a boss that looks at you."""
    o = [(-w, -h), (w, -h), (w * 1.05, h * .45), (w * .55, h * .92), (0, h * 1.12), (-w * .55, h * .92), (-w * 1.05, h * .45)]
    slab([(x * 1.13, y * 1.10) for x, y in o], .055, "gold", T, .014); slab(o, .085, mat, T @ at((0, 0, .012)), .016)
    lathe([(w * .34, .04), (w * .34, .075), (w * .24, .095)], "gold", T, 12); lathe([(w * .20, .08), (w * .15, .125), (0, .14)], "eye", T, 12)


def shot(kind, c, r):
    """What it throws, by what the Siege Yard knows: rough stone, dressed stone, iron with aether in its seams, veilstone."""
    T = at(c)
    if kind == 0:
        rock((0, 0, 0), r, "rock", 5, T)
        for i, (a, b) in enumerate(((20, 30), (140, 200), (250, 310))): annulus(r * 1.005, r * .97, .018, "rune", T @ at(rx=38 + 50 * i, ry=24 * i), n=10, arc=(a, b), glow=.8)
    elif kind == 1:
        ball((0, 0, 0), r * .97, "stone", 14, T=T); [torus(r * .965, r * .045, "gold", T @ at((0, 0, 0), rx=a), 18, 4) for a in (90, 0)]
        runes(r * .86, r * .20, 9, "rune", T @ at((0, 0, r * .46)), 3, width=.16, lines=False)
    elif kind == 2:
        ball((0, 0, 0), r * .95, "shot", 14, T=T)
        for m in (at(rx=90), at(), at(ry=90)): annulus(r * 1.0, r * .92, r * .11, "aether", T @ m, n=16, glow=1.1); [annulus(r * 1.02, r * .90, r * .07, "gold", T @ m @ at((0, 0, s * r * .10)), n=16) for s in (-1, 1)]
    else:
        ball((0, 0, 0), r * .42, "gem", 8, T=T, glow=1.4)
        for i in range(14):
            z = 1 - 2 * (i + .5) / 14; a = i * 2.39996; d = V((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)); crystal(r * (.98 if i % 3 else 1.12), r * .27, "gem", T @ frame(d * r * .12, d.orthogonal(), d), 6, .3, .4, i)


# --- the cannon -----------------------------------------------------------------------------------------------------

def cannon():
    parts = []; P = lambda *a, **k: parts.append(Part(*a, **k)) or parts[-1]
    AX, R = .74, .74                                    # its axle is so high, its wheels so large
    TR = V((0, .02, 1.34))                              # what the barrel turns on
    with P("Chassis") as base:
        cyl((-.93, 0, AX), (.93, 0, AX), .075, "iron", 12); [cyl((s * .60, 0, AX), (s * .84, 0, AX), .125, "gold", 14) for s in (-1, 1)]
        cheek = [(-.62, .56), (-.70, .86), (-.40, 1.10), (-.22, 1.40), (.20, 1.42), (.42, 1.16), (1.05, .92), (2.12, .40), (2.12, .20), (1.90, .20), (.55, .60)]
        for s in (-1, 1):
            T = frame((s * .44, 0, 0), (0, 1, 0), (1, 0, 0)); slab(cheek, .13, "red", T, .022)
            slab([(y, z) for y, z in ((-.74, .50), (-.74, .60), (.56, .66), (1.92, .26), (2.18, .26), (2.18, .14), (1.88, .14), (.52, .50))], .19, "gold", T, .018)
            tube([(s * .44, y, z + .015) for y, z in cheek[2:8]], .030, "gold", 6)                                       # a gold line along the back of the cheek
            cyl((s * .33, TR.y, TR.z), (s * .56, TR.y, TR.z), .175, "gold", 18); eye((0, 0, 0), .095, frame((s * .555, TR.y, TR.z), (0, 1, 0), (s, 0, 0)))
            rivets([(s * .507, y, z) for y, z in ((-.52, .74), (-.30, .98), (.30, .78), (.86, .70), (1.34, .52), (1.76, .34))], .030, "gold", (s, 0, 0))
        for y, z, r in ((-.52, .78, .055), (.62, .74, .055), (1.42, .50, .050)): cyl((-.44, y, z), (.44, y, z), r, "iron", 10); cyl((-.09, y, z), (.09, y, z), r * 1.6, "copper", 10)
        box((.72, .30, .14), (0, 2.02, .30), "iron", chamfer=.03); slab([(-.30, 0), (.30, 0), (.38, -.34), (0, -.44), (-.38, -.34)], .05, "steel", frame((0, 2.17, .28), (1, 0, 0), (0, 1, .25)), .015)
        torus(.17, .034, "gold", frame((0, 2.20, .46), (1, 0, 0), (0, 1, .5)), 20, 7)                                    # what it is drawn by
        # The aether is carried beside the breech and goes to it through copper.
        for s in (-1, 1):
            tank((s * .665, .62, .80), .66, .135); box((.26, .30, .06), (s * .60, .62, .78), "iron"); cyl((s * .665, .62, 1.50), (s * .665, .62, 1.56), .05, "copper", 8)
            tube(bend([(s * .665, .62, 1.54), (s * .665, .62, 1.76), (s * .46, .80, 1.80), (s * .27, .84, 1.66)], .13), .042, "copper", 9); [torus(.052, .016, "gold", frame(p, (0, 0, 1), d), 10, 5) for p, d in (((s * .665, .62, 1.62), (0, 0, 1)),)]
    for s, n in ((-1, "R"), (1, "L")):
        if s < 0:
            with P("Wheel_R", (-.94, 0, AX)) as w: wheel(R, .16, 10)
        else: w.copies.append(("Wheel_L", (.94, 0, AX), 0))
    with P("Barrel", TR) as barrel:
        z = TR.z; o = V((0, TR.y, z)); c = lambda a, b, r, m, n=18, **k: cyl(o + V((0, -a, 0)), o + V((0, -b, 0)), r, m, n, **k); F = lambda l: frame(o + V((0, -l, 0)), (1, 0, 0), (0, -1, 0))
        lathe([(0, -1.16), (.07, -1.13), (.09, -1.06), (.05, -1.00), (.05, -.96), (.24, -.90), (.27, -.82)], "gold", F(0), 18)       # the knob behind it
        c(-.86, -.10, .345, "iron", 20); c(-.88, -.79, .385, "gold", 20); c(-.18, -.08, .385, "gold", 20); c(-.66, -.36, .368, "player", 20); [c(q - .02, q + .02, .378, "gold", 20) for q in (-.68, -.34)]
        c(-.10, .66, .235, "aether", 18, phase=.3); [torus(.262, .042, "copper", F(q), 24, 7) for q in (.02, .17, .32, .47, .60)]
        for a in (45, 135, 225, 315): t = math.radians(a); d = V((math.cos(t), 0, math.sin(t))) * .315; beam(o + d + V((0, .12, 0)), o + d + V((0, -.72, 0)), .060, .060, "iron", .012, (0, 1, 0))
        c(.62, .76, .330, "gold", 20); lathe([(.255, .74), (.235, 1.0), (.205, 1.60)], "brass", F(0), 20)
        for q, r in ((.94, .275), (1.24, .255)): c(q, q + .075, r, "gold", 20); c(q + .075, q + .125, r - .022, "rune", 20)
        lathe([(.205, 1.52), (.245, 1.56), (.265, 1.66), (.325, 1.80), (.325, 1.86), (.270, 1.88), (.200, 1.86), (.175, 1.70)], "gold", F(0), 20); lathe([(.178, 1.72), (.12, 1.78), (0, 1.80)], "eye", F(0), 18)
        for i in range(4): m = F(1.70) @ at(rz=45 + 90 * i); slab([(.24, -.14), (.36, -.02), (.44, .22), (.33, .12), (.27, .10)], .045, "gold", m @ at(rx=90), .010)   # four horns about the muzzle
        # Gold claws that hold nothing: the heart hangs between them.
        for i in range(4): a = math.radians(45 + 90 * i); q = V((math.cos(a), math.sin(a), 0)); b = o + V((0, .52, .33)); tube([b + q * .13, b + q * .19 + V((0, 0, .12)), b + q * .17 + V((0, 0, .25)), b + q * .10 + V((0, 0, .33))], [.034, .030, .022, .008], "gold", 7)
        lathe([(.17, 0), (.17, .05), (.12, .075)], "gold", at(o + V((0, .52, .33))), 16); lathe([(.105, .05), (.06, .085), (0, .09)], "eye", at(o + V((0, .52, .33))), 14)
        # On either side a shield, as on the wall.
        for s in (-1, 1): shield(frame(o + V((s * .56, -.62, -.16)), (1, s * .14, 0), (s * .14, -1, 0)), .20, .33); beam(o + V((s * .30, -.42, -.10)), o + V((s * .54, -.58, -.12)), .06, .06, "iron")
    with P("Heart", (0, .50, .66), barrel): crystal(.44, .115, "gem", at(TR + V((0, .50, .46))), 6, .34, .40, 4, 1.3)
    with P("Orbit", (0, .50, .66), barrel):
        T = at(TR + V((0, .50, .66))); annulus(.250, .226, .022, "gold", T, n=28); [box((.05, .05, .045), (.238 * math.cos(math.radians(a)), .238 * math.sin(math.radians(a)), 0), "gem", T, .01, rz=a) for a in (0, 90, 180, 270)]
    with P("Ring_A", (0, -2.20, 0), barrel): T = frame(TR + V((0, -2.20, 0)), (1, 0, 0), (0, -1, 0)); runes(.40, .125, 14, "rune", T, 11, .13); [annulus(.52, .485, .030, "gold", T, n=8, arc=(a, a + 34)) for a in (-17, 73, 163, 253)]
    # Focusing Rings (the tech that lets it shoot farther): a second one, larger and farther out.
    with P("Ring_B", (0, -2.62, 0), barrel, "tech"): T = frame(TR + V((0, -2.62, 0)), (1, 0, 0), (0, -1, 0)); runes(.30, .085, 12, "rune", T, 23, .15); annulus(.390, .362, .028, "gold", T, teeth=0, n=30); [crystal(.17, .036, "gem", T @ at(rz=a) @ at((.375, 0, 0), ry=90), 5, .3, .5, a) for a in (30, 150, 270)]
    for k in range(4):
        with P(f"Shot_{k}", (0, 1.42, .74), None, f"shot{k}"): [shot(k, p, .150) for p in ((0, 1.12, .96), (0, 1.44, .80), (0, 1.74, .64))]
    with base:
        for y, z in ((1.12, .82), (1.44, .66), (1.74, .50)): torus(.125, .024, "gold", at((0, y, z + .04), rx=-24), 16, 6); beam((-.40, y, z), (.40, y, z), .05, .045, "iron")
    # Plating: fenders over the wheels and a breastplate below the barrel.
    for k in (1, 2, 3):
        with P(f"Plate_{k}", (0, 0, AX), None, f"plate{k}"):
            for s in (-1, 1):
                T = frame((s * .94, 0, AX), (0, -1, 0), (s, 0, 0)); a = (22, 118) if s > 0 else (22, 118); a = a if s < 0 else (62, 158); a = (28, 152)
                T = frame((s * .95, 0, AX), (0, -1, 0), (-1, 0, 0)); annulus(R + .10, R + .055, .30, "iron", T, n=14, arc=a); [annulus(R + .118, R + .04, .035, "gold" if k == 3 else "steel", T @ at((0, 0, q)), n=14, arc=a) for q in (-.15, .15)]
                if k >= 2: [box((.11, .09, .05), ((R + .115) * math.cos(math.radians(q)), (R + .115) * math.sin(math.radians(q)), 0), "gem", T, .02, rz=q - 90) for q in (50, 76, 104, 130)]
                if k == 3: [crystal(.24, .050, "steel", T @ at(rz=q) @ at((R + .09, 0, 0), ry=90), 4, .1, .8, q) for q in (63, 90, 117)]
                beam((s * .56, 0, AX + .12), (s * .80, 0, AX + R + .02), .05, .05, "iron")
            T = frame((0, -.72, .74), (1, 0, 0), (0, -1, .12)); o = [(-.36, -.24), (.36, -.24), (.42, .10), (.22, .30), (-.22, .30), (-.42, .10)]; slab(o, .055, "iron", T, .015); slab([(x * .86, y * .84) for x, y in o], .075, "gold" if k == 3 else "steel", T, .015); slab([(x * .74, y * .70) for x, y in o], .095, "iron", T, .015)
            if k >= 2: crystal(.30, .075, "gem", T @ at((0, -.14, .05), rx=-90, rz=0) @ at(rx=0), 6, .4, .4, 3)
    return parts


# --- the ram --------------------------------------------------------------------------------------------------------

def ram():
    parts = []; P = lambda *a, **k: parts.append(Part(*a, **k)) or parts[-1]
    R, X, Z = .46, .80, 1.22                            # wheels; half the frame; the beam hangs so high
    with P("Chassis") as base:
        for s in (-1, 1):
            beam((s * X, 1.86, .58), (s * X, -1.70, .58), .17, .22, "red", .025); beam((s * X, 1.90, .46), (s * X, -1.74, .46), .21, .055, "gold", .012)
            [box((.21, .13, .27), (s * X, y, .58), "gold", chamfer=.02) for y in (1.88, .62, -.52, -1.74)]
        for y in (1.55, .05, -1.35): beam((-X, y, .56), (X, y, .56), .15, .13, "iron", .02)
        for y in (1.18, -1.02): cyl((-1.04, y, R), (1.04, y, R), .06, "iron", 12)
        # Six posts carry the roof: lacquer in gold rings.
        for s in (-1, 1):
            for y in (1.62, .12, -1.38): cyl((s * X, y, .68), (s * X, y, 1.92), .075, "red", 14); [cyl((s * X, y, q), (s * X, y, q + .055), .102, "gold", 14) for q in (.70, 1.26, 1.84)]
            beam((s * X, 1.80, 1.95), (s * X, -1.58, 1.95), .13, .12, "red", .02)
        # Two hoops: the beam hangs in them and touches nothing.
        for y in (.86, -.76):
            T = frame((0, y, Z), (1, 0, 0), (0, -1, 0)); annulus(.515, .415, .17, "gold", T, n=30); annulus(.550, .500, .075, "copper", T, teeth=26, depth=.03); [torus(.430, .022, "aether", T @ at((0, 0, q)), 30, 6) for q in (-.075, .075)]
            for s in (-1, 1): runes(.468, .052, 20, "rune", T @ at((0, 0, s * .088), rx=0 if s > 0 else 180), 31 + s, .18, lines=False)
            for s in (-1, 1): beam((s * .50, y, Z - .10), (s * X, y, Z - .30), .09, .09, "iron", .015); beam((s * .50, y, Z + .10), (s * X, y, Z + .30), .09, .09, "iron", .015)
        # What drives it, behind.
        box((.62, .42, .34), (0, 1.62, .80), "iron", chamfer=.04); [tank((s * .50, 1.86, .66), .72, .135) for s in (-1, 1)]; [tube(bend([(s * .50, 1.86, 1.42), (s * .50, 1.86, 1.62), (s * .40, 1.30, 1.72), (s * .30, .92, 1.64)], .16), .040, "copper", 9) for s in (-1, 1)]
        gear(.27, .07, 14, "brass", frame((0, 1.86, .84), (1, 0, 0), (0, 1, 0)), 5, light="eye")
        # The roof: dark tiles in gold.
        for s in (-1, 1):
            for j in range(4):
                a, b = j / 4, (j + 1) / 4 + .06; p = lambda t: V((s * (1.12 * t + .02), 0, 2.62 - .62 * t - .10 * math.sin(math.pi * t))); c0, c1 = p(a), p(min(b, 1.03)); m = (c0 + c1) / 2; d = (c1 - c0)
                nrm = V((-d.z * s, 0, d.x * s)); T = frame(m + V((0, .06, 0)) + nrm.normalized() * (.035 - .012 * j), (0, -1, 0), nrm)
                for i in range(7): w = 3.70 / 7; box((w - .022, d.length, .050), (-1.85 + w * (i + .5), 0, 0), "slate", T, .014)
                box((3.68, d.length, .024), (0, 0, -.028), "slate", T)          # and a board below them: no daylight between two tiles
            beam((s * 1.14, 1.88, 1.965), (s * 1.14, -1.76, 1.965), .07, .07, "gold", .015)
            for y in (1.91, -1.79): tube([(0, y, 2.70), (s * .32, y, 2.47), (s * .72, y, 2.20), (s * 1.14, y, 1.99), (s * 1.32, y, 2.03)], [.060, .052, .048, .046, .022], "gold", 8)
        beam((0, 1.96, 2.70), (0, -1.84, 2.70), .13, .12, "gold", .03); [box((.17, .08, .16), (0, y, 2.71), "copper", chamfer=.02) for y in (1.2, .4, -.4, -1.2)]
        # The front has a gable, with an eye in it.
        slab([(-.86, 0), (.86, 0), (.10, .52), (-.10, .52)], .06, "red", frame((0, -1.72, 1.98), (1, 0, 0), (0, -1, 0)), .012); eye((0, 0, 0), .115, frame((0, -1.75, 2.19), (1, 0, 0), (0, -1, 0)))
        for s in (-1, 1): shield(frame((s * .60, -1.74, 1.10), (1, 0, 0), (0, -1, 0)), .155, .27); beam((s * X, -1.62, 1.0), (s * .60, -1.72, 1.0), .06, .06, "iron")
    first = None
    for n, x, y in (("Wheel_FR", -.98, -1.02), ("Wheel_FL", .98, -1.02), ("Wheel_BR", -.98, 1.18), ("Wheel_BL", .98, 1.18)):
        if first is None:
            with P(n, (x, y, R)) as first: wheel(R, .15, 7)
        else: first.copies.append((n, (x, y, R), 0))
    with P("Beam", (0, 0, Z)) as beam_:
        F = frame((0, 0, Z), (1, 0, 0), (0, -1, 0)); q = lambda a, b, r, m, n=18, **k: lathe([(r, a), (r, b)], m, F, n, **k)
        lathe([(0, -1.62), (.15, -1.60), (.22, -1.52), (.22, -1.40)], "gold", F, 18); q(-1.46, -.48, .185, "iron"); q(-.50, .42, .165, "aether", phase=.1); q(.40, 1.72, .185, "iron")
        for a in (-1.36, -.98, -.52, .40, .98, 1.36): q(a, a + .09, .228, "gold")
        [torus(.186, .030, "copper", F @ at((0, 0, a)), 22, 6) for a in (-.36, -.20, -.04, .12, .28)]
        q(1.10, 1.30, .205, "player"); q(-.86, -.62, .205, "player")
        [beam(F @ V((.215 * math.cos(math.radians(a)), .215 * math.sin(math.radians(a)), -.46)), F @ V((.215 * math.cos(math.radians(a)), .215 * math.sin(math.radians(a)), .42)), .045, .045, "iron", .01, (0, 1, 0)) for a in (45, 135, 225, 315)]
        lathe([(.23, 1.64), (.33, 1.74), (.33, 1.86), (.25, 1.90)], "gold", F, 18)
    # Its head: bronze, blunt; with Iron-Shod Ram a crown of iron about a crystal.
    with P("Head_0", (0, -1.88, 0), beam_, "head0"): lathe([(.27, 1.86), (.36, 1.96), (.38, 2.12), (.30, 2.30), (.16, 2.38), (0, 2.40)], "brass", F, 10); torus(.375, .032, "gold", F @ at((0, 0, 2.04)), 20, 6); runes(.20, .060, 8, "rune", F @ at((0, 0, 2.352)), 41, .17, lines=False); lathe([(.10, 2.36), (.075, 2.42), (0, 2.435)], "eye", F, 12)
    with P("Head_1", (0, -1.88, 0), beam_, "head1"):
        lathe([(.27, 1.86), (.37, 1.94), (.37, 2.10), (.30, 2.16)], "iron", F, 6); torus(.36, .036, "gold", F @ at((0, 0, 2.02)), 6, 6); crystal(.66, .19, "gem", F @ at((0, 0, 1.94)), 6, .1, .55, 2, 1.25)
        for i in range(6): m = F @ at(rz=60 * i + 30); slab([(.22, 2.02), (.40, 1.98), (.43, 2.16), (.30, 2.44), (.215, 2.60), (.215, 2.30)], .085, "steel", m @ frame((0, 0, 0), (1, 0, 0), (0, -1, 0)), .022)
    # By its level: bare; with pennants; with pennants, crystals on the ridge and lamps at the eaves.
    with P("Level_2", (0, 1.7, 2.0), None, "level2"): _pennants(1)
    with P("Level_3", (0, 1.7, 2.0), None, "level3"):
        _pennants(2)
        for i, y in enumerate((-1.52, -.78, 0, .78, 1.52)): lathe([(.075, 0), (.095, .05), (.05, .10)], "gold", at((0, y, 2.75)), 10); crystal(.36 if i % 2 == 0 else .26, .062, "gem", at((0, y, 2.82)), 6, .25, .5, i, 1.15)
        for s in (-1, 1): p = (s * 1.27, -1.79, 1.99); cyl(V(p), V(p) - V((0, 0, .10)), .012, "iron", 6); lathe([(.02, 0), (.075, -.02), (.060, -.05)], "gold", at(V(p) - V((0, 0, .09))), 10); lathe([(.052, -.20), (.064, -.13), (.052, -.05)], "aether", at(V(p) - V((0, 0, .09))), 10); lathe([(.0, -.27), (.030, -.22), (.066, -.20)], "gold", at(V(p) - V((0, 0, .09))), 10)
    for k in (1, 2, 3):
        with P(f"Plate_{k}", (0, 0, 1.2), None, f"plate{k}"):
            for s in (-1, 1):
                for y in (.87, -.63):
                    T = frame((s * (X + .10), y, 1.22), (0, -s, 0), (s, 0, 0)); o = [(-.60, -.40), (.60, -.40), (.66, .30), (.46, .46), (-.46, .46), (-.66, .30)]
                    slab(o, .05, "iron", T, .015); [slab([(x * .5 + d, z * .82) for x, z in o], .075, "steel" if k < 3 else "gold", T, .014) for d in (-.30, .30)]; [slab([(x * .42 + d, z * .68) for x, z in o], .095, "iron", T, .014) for d in (-.30, .30)]
                    if k >= 2: [crystal(.34, .062, "gem", T @ at((d, -.17, .045), rx=-90) @ at((0, 0, 0)), 6, .4, .4, int(d * 10) + 5) for d in (-.30, .30)]
                    if k == 3: [crystal(.30, .060, "steel", T @ at((d, e, .02)), 4, .1, .8, 3) for d in (-.60, 0, .60) for e in (-.32, .34)]
    # Siege Screens: two rods at the front that throw them (UnitSkillVfx draws the screens).
    with P("Screens", (0, -1.8, 1.0), None, "tech"):
        for s in (-1, 1): b = V((s * 1.02, -1.86, .56)); beam(b + V((-s * .22, .12, 0)), b, .08, .08, "iron"); cyl(b, b + V((0, 0, .78)), .040, "brass", 10); [cyl(b + V((0, 0, q)), b + V((0, 0, q + .05)), .062, "gold", 12) for q in (.02, .40, .74)]; [torus(.066, .014, "copper", at(b + V((0, 0, q))), 14, 5) for q in (.50, .57, .64)]; crystal(.32, .066, "gem", at(b + V((0, 0, .80))), 6, .3, .45, 7, 1.3)
    return parts


def _pennants(many):
    for i in range(many):
        s = -1 if i == 0 else 1; b = V((s * .80, 1.80, 1.96)); cyl(b, b + V((0, 0, 1.42)), .028, "brass", 8); lathe([(.05, 0), (.065, .04), (.03, .09), (0, .20)], "gold", at(b + V((0, 0, 1.40))), 10)
        T = frame(b + V((0, .05, 1.34)), (1, 0, 0), (0, 1, 0)); cyl(b + V((-.30, .05, 1.34)), b + V((.30, .05, 1.34)), .018, "gold", 8); pennant(T, .54, 1.10, "cloth", .30)


# --- the catapult ---------------------------------------------------------------------------------------------------

def catapult():
    parts = []; P = lambda *a, **k: parts.append(Part(*a, **k)) or parts[-1]
    R, X = .44, .74; AX = V((0, -.22, 1.30))            # the arm turns here
    BAR = (-.70, 2.23)                                  # and strikes this bar (y, z)
    with P("Chassis") as base:
        for s in (-1, 1):
            beam((s * X, 1.72, .56), (s * X, -1.62, .56), .16, .20, "red", .025); beam((s * X, 1.76, .45), (s * X, -1.66, .45), .20, .05, "gold", .012); [box((.20, .12, .25), (s * X, y, .56), "gold", chamfer=.02) for y in (1.74, -1.64)]
            # Two cheeks carry the axle of the arm.
            T = frame((s * X, 0, 0), (0, 1, 0), (1, 0, 0)); o = [(-1.02, .66), (-.62, 1.02), (-.50, 1.44), (-.36, 1.58), (-.08, 1.58), (.06, 1.44), (.22, 1.00), (.78, .66)]
            slab(o, .12, "red", T, .022); tube([(s * X, y, z + .01) for y, z in o], .032, "gold", 7); rivets([(s * (X + .062), y, z) for y, z in ((-.66, .80), (.38, .80), (-.42, 1.06), (.02, 1.06))], .028, "gold", (s, 0, 0))
            cyl((s * .60, AX.y, AX.z), (s * .84, AX.y, AX.z), .19, "gold", 18); eye((0, 0, 0), .10, frame((s * .835, AX.y, AX.z), (0, 1, 0), (s, 0, 0)))
        for y in (1.40, .45, -1.40): beam((-X, y, .55), (X, y, .55), .14, .12, "iron", .02)
        for y in (1.10, -1.06): cyl((-.98, y, R), (.98, y, R), .055, "iron", 12)
        # Two drums of aether wind the arm, where ropes would have been.
        for s in (-1, 1):
            F = frame((s * .14, AX.y, AX.z), (0, 1, 0), (s, 0, 0)); lathe([(.255, 0), (.255, .05)], "gold", F, 20); lathe([(.205, .05), (.215, .22), (.205, .40)], "aether", F, 18, phase=.5 + s * .2); lathe([(.255, .40), (.255, .46)], "gold", F, 20); [torus(.222, .026, "copper", F @ at((0, 0, q)), 22, 6) for q in (.12, .225, .33)]
        # What stops the arm: a bar in enamel on two posts, a little past the upright (AetherEngine turns it so far).
        for s in (-1, 1): beam((s * .56, -.92, .64), (s * .56, -.72, 2.20), .11, .11, "red", .02); [box((.15, .15, .055), (s * .56, y, z), "gold", chamfer=.012, rx=-7) for y, z in ((-.90, .80), (-.82, 1.42), (-.735, 2.12))]; beam((s * .56, -1.40, .66), (s * .56, -.80, 1.72), .07, .07, "iron", .012)
        bar = lambda x: (x, *BAR); cyl(bar(-.68), bar(.68), .085, "gold", 14); cyl(bar(-.42), bar(.42), .115, "player", 16); [cyl(bar(s * .44), bar(s * .49), .135, "gold", 16) for s in (-1, 1)]; [eye((0, 0, 0), .062, frame(bar(s * .68), (0, 1, 0), (s, 0, 0))) for s in (-1, 1)]
        # Behind: the tanks, the winch, its wheels.
        [tank((s * .46, 1.52, .64), .62, .125) for s in (-1, 1)]; [tube(bend([(s * .46, 1.52, 1.30), (s * .46, 1.52, 1.46), (s * .56, .90, 1.42), (s * .56, .10, 1.32)], .15), .036, "copper", 9) for s in (-1, 1)]
        gear(.30, .065, 15, "brass", frame((-.60, .62, .92), (0, 1, 0), (-1, 0, 0)), 5, light="eye"); gear(.19, .065, 10, "copper", frame((-.60, .20, .80), (0, 1, 0), (-1, 0, 0)), 0, .45); cyl((-.60, .62, .92), (.60, .62, .92), .085, "iron", 12); [torus(.092, .020, "gold", frame((x, .62, .92), (0, 1, 0), (1, 0, 0)), 16, 5) for x in (-.36, -.12, .12, .36)]
        for s in (-1, 1): shield(frame((s * .62, -1.70, .98), (1, 0, 0), (0, -1, 0)), .15, .25); beam((s * X, -1.60, .62), (s * .62, -1.68, .84), .06, .06, "iron")
    first = None
    for n, x, y in (("Wheel_FR", -.93, -1.06), ("Wheel_FL", .93, -1.06), ("Wheel_BR", -.93, 1.10), ("Wheel_BL", .93, 1.10)):
        if first is None:
            with P(n, (x, y, R)) as first: wheel(R, .14, 7)
        else: first.copies.append((n, (x, y, R), 0))
    # The arm lies back, drawn; loosed, it goes over by 116 degrees and strikes the bar (AetherEngine).
    D = V((0, math.cos(math.radians(9)), -math.sin(math.radians(9)))); U = V((0, math.sin(math.radians(9)), math.cos(math.radians(9)))); L = 2.02; A = lambda l, x=0., u=0.: AX + D * l + V((x, 0, 0)) + U * u; F = lambda l: frame(A(l), (1, 0, 0), D)
    with P("Arm", AX) as arm:
        lathe([(.17, -.12), (.17, .12)], "gold", frame(AX, (0, 1, 0), (1, 0, 0)), 18)
        for s in (-1, 1): beam(A(-.42, s * .105), A(L - .20, s * .070), .058, .15, "red", .014); [box((.075, .06, .18), A(q, s * (.105 - .018 * q)), "gold", None, .010, rx=-9) for q in (.42, .98, 1.52)]
        tube([A(.10), A(L - .30)], .040, "aether", 9, phase=.8); [cyl(A(q, -.14), A(q, .14), .028, "copper", 8) for q in (.28, .70, 1.12, 1.54)]
        lathe([(0, -.72), (.12, -.70), (.16, -.62), (.16, -.46), (.10, -.40)], "iron", F(0), 14); torus(.165, .026, "gold", F(-.54), 18, 6); lathe([(.07, -.745), (.05, -.78), (0, -.79)], "eye", F(0), 10)      # what balances it
        # The hand: a plate and four claws; what lies in it lies on nothing.
        H = frame(A(L, 0, .02), (1, 0, 0), U); lathe([(.10, -.09), (.25, -.05), (.27, .0), (.20, .035)], "gold", H, 18); lathe([(.17, .02), (.10, .055), (0, .065)], "eye", H, 16)
        for i in range(4): m = H @ at(rz=45 + 90 * i); tube([m @ V(q) for q in ((.22, 0, .0), (.335, 0, .06), (.365, 0, .22), (.31, 0, .37), (.24, 0, .44))], [.046, .044, .036, .024, .008], "gold", 8)
    top = D * L + U * .30
    with P("Halo", top, arm): runes(.40, .070, 18, "rune", frame(AX + top, (1, 0, 0), U), 51, .16)
    for k in range(4):
        with P(f"Shot_{k}", top, arm, f"shot{k}"): shot(k, AX + top, .235)
    # Torsion Arms: toothed rings about the drums, turning.
    with P("Torsion", AX, None, "tech"):
        for s in (-1, 1): F2 = frame(AX + V((s * .365, 0, 0)), (0, 1, 0), (1, 0, 0)); annulus(.345, .285, .070, "gold", F2, teeth=18, depth=.040); [box((.05, .05, .085), (.315 * math.cos(math.radians(a)), .315 * math.sin(math.radians(a)), 0), "gem", F2, .01, rz=a) for a in range(0, 360, 60)]
    with P("Level_2", (0, 1.7, 2.0), None, "level2"): _flags(1)
    with P("Level_3", (0, 1.7, 2.0), None, "level3"):
        _flags(2)
        for s in (-1, 1): b = V((s * X, AX.y, 1.60)); lathe([(.10, -.03), (.12, .02), (.06, .08)], "gold", at(b), 12); crystal(.46, .082, "gem", at(b + V((0, 0, .06))), 6, .3, .45, 3 + s, 1.2); [tube([b + V((0, q * .06, .02)), b + V((0, q * .17, .12)), b + V((0, q * .15, .30))], [.028, .024, .007], "gold", 7) for q in (-1, 1)]
        for s in (-1, 1): crystal(.30, .052, "gem", at((s * .56, BAR[0], BAR[1] + .08)), 6, .25, .5, 9, 1.1)
    for k in (1, 2, 3):
        with P(f"Plate_{k}", (0, 0, 1.0), None, f"plate{k}"):
            for s in (-1, 1):
                T = frame((s * (X + .12), .92, .86), (0, -s, 0), (s, 0, 0)); o = [(-.62, -.22), (.62, -.22), (.68, .16), (.44, .34), (-.44, .34), (-.68, .16)]; slab(o, .05, "iron", T, .015); [slab([(x * .48 + d, z * .80 + .02) for x, z in o], .075, "steel" if k < 3 else "gold", T, .014) for d in (-.31, .31)]; [slab([(x * .40 + d, z * .62 + .02) for x, z in o], .095, "iron", T, .014) for d in (-.31, .31)]
                if k >= 2: [crystal(.24, .052, "gem", T @ at((d, -.08, .045), rx=-90), 6, .4, .4, 4) for d in (-.31, .31)]
                if k == 3: [crystal(.26, .052, "steel", T @ at((d, e, .02)), 4, .1, .8, 3) for d in (-.62, 0, .62) for e in (-.12, .22)]
            T = frame((0, -1.76, .74), (1, 0, 0), (0, -1, .10)); o = [(-.38, -.24), (.38, -.24), (.40, .16), (.18, .34), (-.18, .34), (-.40, .16)]; slab(o, .055, "iron", T, .015); slab([(x * .84, y * .82) for x, y in o], .08, "steel" if k < 3 else "gold", T, .015); slab([(x * .70, y * .66) for x, y in o], .10, "iron", T, .015)
            if k >= 2: crystal(.32, .07, "gem", T @ at((0, -.13, .05), rx=-90), 6, .4, .4, 8)
    return parts


def _flags(many):
    for i in range(many):
        s = -1 if i == 0 else 1; b = V((s * .74, 1.66, .66)); cyl(b, b + V((0, 0, 1.98)), .030, "brass", 8); lathe([(.05, 0), (.065, .04), (.03, .09), (0, .20)], "gold", at(b + V((0, 0, 1.96))), 10); cyl(b + V((-.27, .05, 1.88)), b + V((.27, .05, 1.88)), .018, "gold", 8); pennant(frame(b + V((0, .05, 1.88)), (1, 0, 0), (0, 1, 0)), .50, 1.00, "cloth", .30)


ENGINES = {"Cannon": cannon, "Ram": ram, "Catapult": catapult}
