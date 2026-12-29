# wild_models.py - what grows and stands in the wild lands (models.py calls build).
# Bald cypresses, giant mushrooms, crystals, hoodoos and saguaros, blossom
# trees. Leaves wear the cells of wild_leaves.py; rock and crystal the map's
# grounds through TWB/Citadel/Rock (paint: r edge light, g height, b tone).
import math
import numpy as np
from shapes import Mesh, export, limb, card, unit, broad, renamed, tower, pier, curtain, cairn, keep, steading, rubble, block, wall, straight, M
from maps import uv

def half(m):
    """An old mesh on the new sheet: its four cards are the quarter at the bottom left."""
    o = Mesh(); o.v, o.f, o.n, o.c, o.uv2 = m.v, m.f, m.n, m.c, m.uv2; o.uv = np.asarray(m.uv) * .5; return o

def lathe(m, rings, uvs, paint, sides, flat=False, wave=None):
    """rings: (centre xyz, radius). wave(angle, k): times the radius. uvs(i, k), paint(k, y): for a corner."""
    ang = [2 * math.pi * i / sides for i in range(sides + 1)]
    P = np.array([[[c[0] + R * (wave(a, k) if wave else 1) * math.cos(a), c[1], c[2] + R * (wave(a, k) if wave else 1) * math.sin(a)] for a in ang] for k, (c, R) in enumerate(rings)], float)
    du = np.roll(P[:, :-1], -1, 1) - np.roll(P[:, :-1], 1, 1); dv = np.gradient(P[:, :-1], axis=0); N = np.cross(dv, du); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6)
    if (N * (P[:, :-1] - P[:, :-1].mean((0, 1)))).sum() < 0: N = -N          # rings may run up a stem or from a cap's top outwards: the light falls on the outside either way
    N = np.concatenate([N, N[:, :1]], 1)
    for k in range(len(rings) - 1):
        for i in range(sides):
            q = [(k, i), (k, i + 1), (k + 1, i + 1), (k + 1, i)]; pts = [P[a] for a in q]
            fn = np.cross(pts[2] - pts[0], pts[3] - pts[1]); mean = sum(N[a] for a in q)
            if fn @ mean < 0: q.reverse(); pts.reverse()
            if np.linalg.norm(fn) < 1e-7: continue
            m.face(pts, unit(fn if fn @ mean > 0 else -fn) if flat else [N[a] for a in q], [paint(a[0], P[a][1]) for a in q], [uvs(a[1], a[0]) for a in q])

# ── the swamp ────────────────────────────────────────────────────────────────
def cypress(seed, height, spread, moss=1.0):
    """Fluted foot, straight bole, a flat crown in few broad tiers with moss hanging off it, and its knees about it."""
    r = np.random.default_rng(seed); m = Mesh(); nf = int(r.integers(6, 9)); ph = r.uniform(0, 6)
    ys = [-3.6, 0, .5, 1.1, 1.9, 3.0, height * .62, height * .86]; rs = [1.0, .92, .70, .50, .37, .29, .19, .08]; fl = [.42, .40, .36, .28, .16, .08, 0, 0]
    lean = r.normal(0, .035, 2); rings = [((lean[0] * y, y, lean[1] * y), q * height / 9) for y, q in zip(ys, rs)]
    lathe(m, rings, lambda i, k: (0, 0), lambda k, y: (float(np.clip(.22 + .05 * y, .1, .6)), 0, .5, 0), nf * 4, wave=lambda a, k: 1 + fl[k] * math.cos(nf * a + ph))
    for i in range(int(r.integers(4, 7))):
        a, k = r.uniform(0, 6.28), r.uniform(1.3, 2.3); h = r.uniform(.5, 1.15); c = np.array([k * math.cos(a), 0, k * math.sin(a)])
        lathe(m, [((c[0], -3.0, c[2]), .30), ((c[0], .1, c[2]), .22), ((c[0], h * .7, c[2]), .13), ((c[0] + .03, h, c[2]), .02)], lambda i, k: (0, 0), lambda k, y: (.30 + .15 * k / 3, 0, .5, 0), 7)
    s0 = uv("spray"); m0 = uv("strand")
    for tier, (at, reach, count) in enumerate(((.60, .92, 7), (.76, 1.0, 7), (.90, .70, 5), (1.0, .30, 2))):
        for i in range(count):
            a = 2 * math.pi * (i + r.uniform(-.25, .25)) / count + tier * .9; k = spread * reach * r.uniform(.55, .80) * (1 if count > 2 else .5); y = height * (at + r.uniform(-.03, .03)); d = np.array([math.cos(a), 0, math.sin(a)])
            base = np.array([lean[0] * y, y, lean[1] * y]); c = base + d * k
            limb(m, base - (0, .35, 0), c, .10, .03, .28, 4)
            for q in range(3):                                # a tuft: three sprays, nearly level
                g = spread * r.uniform(.40, .54) * (1 if count > 2 else .8); f = a + (q - 1) * 1.1; o = np.array([math.cos(f), 0, math.sin(f)])
                n = unit(np.array([d[0] * .38 + r.normal(0, .16), 1, d[2] * .38 + r.normal(0, .16)])); u = unit(np.cross(n, o)); w = np.cross(u, n); p = c + o * g * .42 * (q != 1) + (0, .18 * q + r.uniform(-.1, .1), 0)
                light = float(np.clip(.36 + .54 * at + .10 * (q - 1), .1, 1)); card(m, p, u * g, w * g, [unit(d * .45 + (0, 1, 0))] * 4, [(light * .84, .4, r.uniform(), 1)] * 2 + [(light, .6, r.uniform(), 1)] * 2, s0, .25)
            if moss and tier < 3 and r.uniform() < .95 * moss:
                f = a + r.uniform(-.8, .8); u = np.array([math.cos(f + 1.57), 0, math.sin(f + 1.57)]) * spread * r.uniform(.22, .34); l = height * r.uniform(.14, .24)
                p = c - d * k * r.uniform(0, .35) + (0, -l * .5 - .05, 0)
                card(m, p, u, np.array([0, l * .55, 0]), [unit(d + (0, .35, 0))] * 4, [(.30, .2, r.uniform(), 1)] * 2 + [(.62, .3, r.uniform(), 1)] * 2, m0, .25)
    return m

# ── the mushrooms ────────────────────────────────────────────────────────────
def one(m, r, at, height, wide, kind, dome=.42, sides=22, small=False):
    """A stem with a skirt under a cap with a turned-down, uneven rim; the cap's skin is painted from above."""
    cu, cv = uv(kind); gu, gv = uv("gill"); su, sv = uv("stem"); R = wide; tone = r.uniform(.3, .8); lean = r.normal(0, .06, 2); at = np.asarray(at, float)
    top = at + (lean[0] * height, height, lean[1] * height); s = R * .17 + .05
    mid = lambda t: at * (1 - t) + top * t + np.array([lean[1], 0, -lean[0]]) * math.sin(math.pi * t) * height * .5
    st = [(at - (0, .6, 0), s * 1.9), (mid(.02), s * 1.65), (mid(.14), s * 1.22), (mid(.40), s), (mid(.72), s * .92), (mid(.98), s * 1.18)]
    if small: st = [st[0], st[3], st[5]]
    ss, n_, li = (5, 2, (.36, .55, .36)) if small else (12, 5, (.30, .34, .44, .52, .50, .26))
    lathe(m, st, lambda i, k: (su + .25 * (.02 + .96 * (i / ss)), sv + .25 * (.02 + .96 * k / n_)), lambda k, y: (float(li[k]), 0, tone, 1), ss)
    e, f, g = r.uniform(0, 6.28, 3); wob = lambda a, k: 1 + (.050 * math.sin(3 * a + e) + .035 * math.sin(5 * a + f)) * (k / 7)
    H = R * dome; prof = [(0, 1), (.20, .97), (.42, .86), (.62, .68), (.80, .45), (.93, .20), (1.0, 0.0), (.965, -.085)]; pu = (0, .18, .38, .57, .74, .88, .98, 1.0); pl = (.90, .88, .83, .76, .68, .58, .50, .32)
    if small: prof, pu, pl = [prof[i] for i in (0, 3, 6)], [pu[i] for i in (0, 3, 6)], [pl[i] for i in (0, 3, 6)]
    U = lambda q, a: (cu + .125 + .121 * q * math.cos(a), cv + .125 + .121 * q * math.sin(a)); an = lambda i, n=sides: 2 * math.pi * i / n
    rim = lambda a: .10 * math.sin(2 * a + g)
    lathe(m, [((top[0], top[1] + H * y, top[2]), max(R * q, .004)) for q, y in prof], lambda i, k: U(pu[k], an(i)), lambda k, y: (float(pl[k]), .5, tone, 1), sides, wave=wob)
    G = lambda q, a: (gu + .125 + .12 * q * math.cos(a), gv + .125 + .12 * q * math.sin(a))
    if small: return
    under = Mesh(); lathe(under, [((top[0], top[1] - H * .085, top[2]), R * .965), ((top[0], top[1] + H * .05, top[2]), R * .62), ((top[0], top[1] + H * .02, top[2]), s)], lambda i, k: G((1, .64, .18)[k], an(i)), lambda k, y: (float((.34, .20, .10)[k]), 0, tone, 1), sides, wave=lambda a, k: wob(a, 7) if k == 0 else 1)
    i0 = len(m.v); m.v += under.v; m.f += [tuple(q + i0 for q in reversed(f_)) for f_ in under.f]; m.uv2 += under.uv2
    j = 0
    for f_ in under.f:                                        # faces look down
        k = len(f_)
        for lst, src in ((m.c, under.c), (m.uv, under.uv)): lst += list(reversed(src[j:j + k]))
        m.n += [(0, -1, 0)] * k; j += k

def toadstool(seed, height, wide, kind, dome, young=2):
    r = np.random.default_rng(seed); m = Mesh(); one(m, r, (0, 0, 0), height, wide, kind, dome)
    for i in range(young):
        a = r.uniform(0, 6.28); k = wide * r.uniform(.55, .85); h = height * r.uniform(.22, .42); one(m, r, (k * math.cos(a), 0, k * math.sin(a)), h, wide * r.uniform(.24, .38), kind, dome * 1.25, 12)
    return m

def tuft(seed, kind, count):
    """A ring of small ones, knee-high."""
    r = np.random.default_rng(seed); m = Mesh()
    for i in range(count):
        a, k = r.uniform(0, 6.28), r.uniform(.05, .42); one(m, r, (k * math.cos(a), 0, k * math.sin(a)), r.uniform(.14, .42), r.uniform(.08, .17), kind, .6, 8, True)
    return leafy(m)
def leafy(m):
    """Undergrowth takes its light from red only between .3 and 1; nothing is bark there."""
    m.c = [(max(c[0], .35), c[1], c[2], 1) for c in m.c]; return m

# ── the crystals ─────────────────────────────────────────────────────────────
def prism(m, r, foot, axis, length, R, tone, y0, y1, sides=6):
    """One crystal: flat faces with a thin cut edge between them that catches the light, a point off its middle."""
    ax = unit(np.asarray(axis, float)); s = unit(np.cross(ax, (.3, .1, 1))); t = np.cross(ax, s); foot = np.asarray(foot, float)
    ang = np.sort((np.arange(sides) + r.uniform(-.24, .24, sides)) * 2 * math.pi / sides + r.uniform(0, 1)); rad = R * r.uniform(.84, 1.12, sides); cut = .09
    ring = lambda at, k: [[foot + ax * at + k * q * (math.cos(a + o * cut) * s + math.sin(a + o * cut) * t) for o in (-1, 1)] for a, q in zip(ang, rad)]
    sh = [length * r.uniform(.66, .80) for _ in range(sides)]
    low, mid = ring(0, .86), ring(0, 1.0); mid = [[p + ax * sh[i] for p in mid[i]] for i in range(sides)]
    tip = foot + ax * length + (s * r.normal(0, .18) + t * r.normal(0, .18)) * R
    g = lambda p: float(np.clip((p[1] - y0) / (y1 - y0), 0, 1)); c = foot + ax * length * .4
    def put(pts, e):
        n = np.cross(pts[1] - pts[0], pts[2] - pts[0]); n = unit(n)
        if n @ (sum(pts) / len(pts) - (foot + ax * ((sum(pts) / len(pts) - foot) @ ax))) < 0: pts = pts[::-1]; n = -n
        m.face(pts, n, [(e, .16 + .84 * g(p), tone_, 1) for p in pts], [(0, 0)] * len(pts))
    for i in range(sides):
        j = (i + 1) % sides; tone_ = float(np.clip(tone + r.uniform(-.38, .38), 0, 1))
        put([low[i][1], low[j][0], mid[j][0], mid[i][1]], .50); put([mid[i][1], mid[j][0], tip], .58)
        tone_ = 1.0; put([low[i][0], low[i][1], mid[i][1], mid[i][0]], .86); put([mid[i][0], mid[i][1], tip], .92)

def cluster(seed, height, count, spread, slim=.13):
    """One great crystal and what grew round its foot, leaning out."""
    r = np.random.default_rng(seed); m = Mesh(); y1 = height * 1.02
    prism(m, r, (0, -.8, 0), (r.normal(0, .07), 1, r.normal(0, .07)), height + .8, height * slim, r.uniform(.4, .7), -.8, y1)
    for i in range(count):
        a = 2.39996 * i + r.uniform(-.4, .4); q = (i + 1) / count; k = spread * (.35 + .65 * q) * r.uniform(.8, 1.1); out = .18 + .62 * q; h = height * (.78 - .56 * q) * r.uniform(.8, 1.2)
        prism(m, r, (k * .55 * math.cos(a), -.5, k * .55 * math.sin(a)), (math.cos(a) * out, 1, math.sin(a) * out), h + .5, max(.12, h * slim * r.uniform(.95, 1.35)), r.uniform(.2, .9), -.8, y1, int(r.integers(5, 7)))
    return m

def splinters(seed):
    r = np.random.default_rng(seed); m = Mesh()
    for i in range(6):
        a = r.uniform(0, 6.28); k = r.uniform(.03, .28); h = r.uniform(.16, .52); prism(m, r, (k * math.cos(a), -.06, k * math.sin(a)), (math.cos(a) * .5, 1, math.sin(a) * .5), h, h * .16, r.uniform(), -.06, .5, 5)
    return m

def pebbles(seed, count=7, spread=.85, big=.24):
    """Loose stones, ankle-high at most: open ground must not look as if there were something to walk round."""
    r = np.random.default_rng(seed); m = Mesh()
    for i in range(count):
        a, k = r.uniform(0, 6.283), spread * math.sqrt(r.uniform()); c = np.array([k * math.cos(a), 0, k * math.sin(a)])
        s = big * (1.3 if i == 0 else r.uniform(.30, .95)); n = int(r.integers(5, 8)); tall = s * r.uniform(.38, .62); lean = r.normal(0, .22, 2)
        ang = np.sort((np.arange(n) + r.uniform(-.3, .3, n)) * 2 * math.pi / n + r.uniform(0, 6.283)); rad = s * r.uniform(.74, 1.12, n); tone = float(r.uniform(.15, .95))
        ring = lambda k_, y: [c + (q * k_ * math.cos(b), y + (lean[0] * math.cos(b) + lean[1] * math.sin(b)) * q * k_, q * k_ * math.sin(b)) for b, q in zip(ang, rad)]
        low, top = ring(1.0, -.05), ring(.64, tall); peak = np.mean(top, 0) + (0, s * .10, 0)
        def put(pts, e):
            nn = unit(np.cross(pts[1] - pts[0], pts[2] - pts[0]))
            if nn @ (sum(pts) / len(pts) - (c + (0, tall * .3, 0))) < 0: pts = pts[::-1]; nn = -nn
            m.face(pts, nn, [(e, .35 + .55 * float(np.clip(q[1] / max(tall, 1e-3), 0, 1)), tone, 1) for q in pts], [(0, 0)] * len(pts))
        for j in range(n):
            put([low[j], low[(j + 1) % n], top[(j + 1) % n], top[j]], .50); put([top[j], top[(j + 1) % n], peak], .70)
    return m

def flowers(seed, stems=9, spread=.42, tall=.40, wide=.075, leaves=7, petals=5, broad=.62):
    """Flowers on thin stalks out of a tuft of grass. The heads are turned to the sky: that is where they are seen from.
    petals: how many, each a kite with air beside it; broad: how wide one is for its length."""
    r = np.random.default_rng(seed); m = Mesh()
    for i in range(leaves):
        a, k, h = r.uniform(0, 6.283), spread * .5 * math.sqrt(r.uniform()), tall * r.uniform(.45, .80); d = np.array([math.cos(a), 0, math.sin(a)]); s = np.array([-d[2], 0, d[0]]) * r.uniform(.016, .026); b = float(r.uniform())
        foot, knee, tip = d * k + (0, -.03, 0), d * (k + h * .22) + (0, h * .62, 0), d * (k + h * .62) + (0, h, 0)
        m.face([foot - s, foot + s, knee + s * .8, knee - s * .8], d, [(0, 0, b, 1)] * 2 + [(.55, 0, b, 1)] * 2, [(0, 0)] * 4); m.face([knee - s * .8, knee + s * .8, tip], d, [(.55, 0, b, 1)] * 2 + [(1, 0, b, 1)], [(0, 0)] * 3)
    for i in range(stems):
        a, k, h = r.uniform(0, 6.283), spread * math.sqrt((i + r.uniform(.2, .9)) / stems), tall * r.uniform(.68, 1.08); d = np.array([math.cos(a), 0, math.sin(a)]); head = d * k + (0, h, 0); s = np.array([-d[2], 0, d[0]]) * .011
        m.face([d * k * .45 + (0, -.03, 0) - s, d * k * .45 + (0, -.03, 0) + s, head], d, [(.10, 0, .5, 1)] * 2 + [(.80, 0, .5, 1)], [(0, 0)] * 3)
        up = unit(d * r.uniform(.05, .45) + (0, 1, 0)); u = unit(np.cross(up, (.3, .1, .9))); v = np.cross(up, u); w = wide * r.uniform(.78, 1.2); t0, b = r.uniform(0, 6.283), float(r.uniform(.45, 1))
        for j in range(petals):
            t = t0 + 2 * math.pi * (j + r.uniform(-.12, .12)) / petals; o, q = math.cos(t) * u + math.sin(t) * v, math.cos(t) * v - math.sin(t) * u; long = w * r.uniform(.88, 1.12); half = long * broad * .5
            m.face([head - up * w * .34, head + o * long * .60 + q * half, head + o * long + up * w * .06, head + o * long * .60 - q * half], unit(up + o * .45), [(1, 1, b * .22, 1), (1, 1, b * .86, 1), (1, 1, b, 1), (1, 1, b * .86, 1)], [(0, 0)] * 4)
    return m

# ── the red rocks ────────────────────────────────────────────────────────────
def hoodoo(seed, height, wide):
    """A stack of soft and hard beds under a cap that kept the rain off."""
    r = np.random.default_rng(seed); m = Mesh(); y = -1.0; rings, soft = [], []; lean = r.normal(0, .05, 2); e, f = r.uniform(0, 6.28, 2)
    q = wide * 1.35
    while y < height * .82:
        h = r.uniform(.28, .75); hard = len(rings) % 4 < 2; k = q * (1.10 if hard else .86) * r.uniform(.94, 1.06)
        rings += [((lean[0] * y, y, lean[1] * y), k), ((lean[0] * y, y + h * .88, lean[1] * y), k * r.uniform(.93, 1.02))]; soft += [hard, hard]; y += h; q = max(wide * .52, q * .925)
    cap = wide * r.uniform(1.0, 1.3)
    for dy, k in ((0, .60), (.10, .96), (.42, 1.06), (.80, .95), (1.02, .55), (1.06, .01)): rings.append(((lean[0] * y, y + dy * height * .13, lean[1] * y), cap * k)); soft.append(True)
    sd = 11; jit = 1 + r.normal(0, .055, (len(rings), sd + 1)); jit[:, -1] = jit[:, 0]; block_ = 1 + .10 * np.sin(3 * np.arange(sd + 1) * 2 * math.pi / sd + e) + .06 * np.sin(2 * np.arange(sd + 1) * 2 * math.pi / sd + f)
    top = y + height * .14
    lathe(m, rings, lambda i, k: (0, 0), lambda k, yy: (.50 + (.16 if soft[k] else -.14), float(np.clip(.12 + .88 * (yy + 1) / (top + 1), 0, 1)), float((k * .618) % 1), 1), sd, True, wave=lambda a, k: float(jit[k, int(round(a / 2 / math.pi * sd))] * block_[int(round(a / 2 / math.pi * sd))]))
    return m

def saguaro(seed, height):
    """A ribbed column with raised arms; wears the leaves' shader as bark, so its colour is the material's."""
    r = np.random.default_rng(seed); m = Mesh(); s0 = uv("spray")
    def arm(path, R):
        n = len(path); d = [unit(np.array(path[min(i + 1, n - 1)]) - np.array(path[max(i - 1, 0)])) for i in range(n)]; sd = 16; P, N = [], []
        side = unit(np.cross(d[0], (.21, .1, 1)))
        for i, p in enumerate(path):
            side = unit(side - d[i] * (side @ d[i])); t = np.cross(d[i], side); k = R * (1, 1, 1)[0] * ((1.0 if i < n - 2 else (.78 if i == n - 2 else .05)))
            P.append([np.array(p) + k * (1 + .13 * (1 if j % 2 else -1)) * (math.cos(6.28319 * j / sd) * side + math.sin(6.28319 * j / sd) * t) for j in range(sd)]); N.append([math.cos(6.28319 * j / sd) * side + math.sin(6.28319 * j / sd) * t for j in range(sd)])
        for i in range(n - 1):
            for j in range(sd):
                l = (j + 1) % sd; pts = [P[i][j], P[i][l], P[i + 1][l], P[i + 1][j]]; nn = [N[i][j], N[i][l], N[i + 1][l], N[i + 1][j]]; li = [.72 if q % 2 else .26 for q in (j, l, l, j)]
                if np.cross(pts[2] - pts[0], pts[3] - pts[1]) @ nn[0] < 0: pts.reverse(); nn.reverse(); li.reverse()
                m.face(pts, nn, [(q, 0, .5, 0) for q in li], [(0, 0)] * 4)
    arm([(0, -.4, 0), (0, height * .35, 0), (0, height * .8, 0), (0, height * .95, 0), (0, height, 0)], height * .062)
    for i in range(int(r.integers(1, 4))):
        a = i * 2.3 + r.uniform(0, 1); y = height * r.uniform(.30, .52); k = height * r.uniform(.15, .20); d = np.array([math.cos(a), 0, math.sin(a)]); h = height * r.uniform(.22, .36)
        arm([(0, y, 0), tuple(d * k * .7 + (0, y + .02, 0)), tuple(d * k + (0, y + k * .30, 0)), tuple(d * k * 1.02 + (0, y + k * .3 + h * .9, 0)), tuple(d * k * 1.02 + (0, y + k * .3 + h, 0))], height * .043)
    return m

# ── the blossom ──────────────────────────────────────────────────────────────
def blossom(seed, height, spread, kind, lean=.12):
    """Low fork, long bent boughs one can see, clouds of blossom on their ends."""
    r = np.random.default_rng(seed); m = Mesh(); fork = height * .26; l = r.normal(0, lean, 2); f = np.array([l[0], fork, l[1]]); c0 = uv(kind)
    limb(m, (0, -.5, 0), f, .27, .19, .30, 7); mid = np.array([0, height * .50, 0]); n = int(r.integers(5, 7))
    for b in range(n + 1):
        a = 2 * math.pi * b / n + r.uniform(-.3, .3); k = spread * r.uniform(.56, .74) if b < n else .15; y = height * (r.uniform(.56, .74) if b < n else .90); e = np.array([k * math.cos(a), y, k * math.sin(a)]); knee = f + (e - f) * .5 + (0, height * .07, 0)
        limb(m, f - (0, .1, 0), knee, .13, .08, .30, 5); limb(m, knee, e, .08, .03, .34, 4); R = spread * r.uniform(.40, .50)
        for i in range(12):
            yy = 1 - 2 * (i + .5) / 12; q = math.sqrt(1 - yy * yy); d = np.array([q * math.cos(i * 2.4 + b), yy * .62, q * math.sin(i * 2.4 + b)]); p = e + d * R * r.uniform(.62, .95); out = unit(p - mid + (0, .5, 0)); face = unit(d + r.normal(0, .3, 3) + (0, .35, 0)); s = unit(np.cross((0, 1, 0), face) + r.normal(0, .1, 3)); t = np.cross(face, s); g = R * r.uniform(.60, .80)
            light = float(np.clip(.30 + .34 * (p[1] - height * .35) / (height * .65) + .32 * d[1] / .62, .10, 1)); card(m, p, s * g, t * g, [unit(out + .25 * face)] * 4, [(light * .84, .4, r.uniform(), 1)] * 2 + [(light, .7, r.uniform(), 1)] * 2, c0, .25)
    return m

def arch(seed):
    """A garden gate of two pillars and a flat arch, one shoulder down."""
    r = np.random.default_rng(seed); m = Mesh()
    for s in (-1, 1): h = 3.4 if s < 0 else 2.7; wall(m, r, straight((s * 1.9 - .55, 0), (s * 1.9 + .55, 0)), 8, .45, .9, lambda q, h=h: h)
    for i in range(5):
        a = math.pi * (.94 - .13 * i); c = np.array([1.75 * math.cos(a), 3.0 + 1.35 * math.sin(a), 0]); o = np.array([math.cos(a), math.sin(a), 0]); block(m, c, (-o[1], o[0], 0), o, (0, 0, 1), .80, .62, .86, r.uniform())
    rubble(m, r, 9, .8, 2.6, (.3, .7)); return m

def many(name, fn, args): return {f"{name} {i + 1}": fn(*a) for i, a in enumerate(args)}

def build(key, prefix, stone, shrubs, con, rk, ug):
    shrubs = {k: half(v) for k, v in shrubs.items()}; plants = lambda **n: {k: half(v) for k, v in renamed(ug, **n).items()}
    old = lambda new, src, n: {f"{new} {i}": half(ug[f"{src} {i}"]) for i in range(1, n + 1)}
    put = lambda what, meshes, planted=False, masonry=False: export(f"{prefix} {what}", meshes, planted, masonry)
    if key == "sallowmere":
        put("Rocks", stone, True)
        put("Trees", many("Cypress", cypress, ((1, 9.5, 3.0), (2, 8.2, 2.7), (3, 10.8, 3.2), (4, 7.2, 2.5))) | many("Gum", lambda *q: broad(*q, cell=(0, .25), size=.25), ((31, 5.6, 2.2, 5, 12), (32, 4.8, 2.0, 5, 11), (33, 6.4, 2.3, 6, 12))) | shrubs, True)
        put("Undergrowth", old("Bog sedge", "Forest grass", 3) | old("Reed", "Reed", 2) | old("Fern", "Fern", 3))
        put("Works", {"Stump 1": tower(44, 1.9, 3.4, 1.0, .6), "Pier 1": pier(71), "Pier 2": pier(72)}, False, True)
    elif key == "palecap":
        put("Rocks", stone, True)
        put("Trees", many("Palecap", toadstool, ((1, 6.2, 2.7, "cap", .42), (2, 4.8, 2.3, "cap", .50), (3, 7.6, 3.1, "cap", .36), (4, 3.6, 1.7, "cap", .62))) | many("Russet", toadstool, ((5, 4.4, 2.2, "cap2", .60), (6, 3.4, 1.8, "cap2", .72), (7, 5.4, 2.4, "cap2", .52))) | many("Greycap", toadstool, ((8, 5.2, 1.9, "cap3", .95, 3), (9, 4.0, 1.5, "cap3", 1.1, 3))) | shrubs, True)
        put("Undergrowth", many("Button", tuft, ((21, "cap", 6), (22, "cap2", 5), (23, "cap3", 7))) | old("Fern", "Fern", 3) | old("Heath grass", "Forest grass", 3) | old("Reed", "Reed", 2) | many("Pebbles", pebbles, ((91,), (92,), (93,))))
        put("Works", {"Cairn 1": cairn(3), "Cairn 2": cairn(9), "Stump 1": tower(47, 2.0, 4.4, 1.2, .6)}, False, True)
    elif key == "redmarch":
        put("Rocks", stone | many("Hoodoo", hoodoo, ((1, 6.5, 1.05), (2, 5.0, .95), (3, 8.0, 1.15), (4, 4.0, .9), (5, 6.0, .85))), True)
        put("Trees", many("Saguaro", saguaro, ((1, 4.4), (2, 3.6), (3, 5.0))) | shrubs, True)
        put("Undergrowth", old("Dry grass", "Dry grass", 3) | old("Sage", "Bilberry", 3) | many("Pebbles", pebbles, ((91,), (92,), (93,))))
        put("Works", {"Cairn 1": cairn(3), "Cairn 2": cairn(9), "Watchtower 1": tower(41, 2.9, 8.4, 2.8), "Stump 1": tower(48, 1.9, 4.0, 1.0, .6)}, False, True)
    elif key == "trine_hollow":
        args = ((1, 5.5, 6, 1.9), (2, 7.5, 7, 2.4), (3, 4.0, 6, 1.6), (4, 9.5, 8, 2.9), (5, 6.2, 5, 1.8))
        put("Rocks", stone | many("Rose", cluster, args) | many("Smoke", cluster, tuple((s + 20, h * .9, c, w) for s, h, c, w in args[:4])) | many("Milk", cluster, tuple((s + 40, h * .8, c, w) for s, h, c, w in args[:4])) | many("Giant", cluster, ((61, 16.0, 6, 4.0, .115), (62, 13.0, 7, 3.6, .12), (63, 19.0, 5, 4.2, .105))), True)
        put("Trees", many("Silverleaf", lambda *q: broad(*q, cell=(0, .25), size=.25), ((31, 6.4, 2.2, 5, 12), (32, 5.4, 2.0, 5, 11), (33, 7.4, 2.2, 6, 12))) | shrubs, True)
        put("Undergrowth", old("Feather grass", "Dry grass", 3) | many("Splinter", splinters, ((71,), (72,), (73,))) | many("Pebbles", pebbles, ((91,), (92,), (93,))))
        put("Works", {"Cairn 1": cairn(3), "Cairn 2": cairn(9), "Beacon 1": tower(21, 3.2, 9.0, 2.6)}, False, True)
    elif key == "petalford":
        put("Rocks", stone, True)
        put("Trees", many("White blossom", blossom, ((1, 5.6, 2.9, "bloom"), (2, 4.8, 2.6, "bloom"), (3, 6.4, 3.1, "bloom"))) | many("Rose blossom", blossom, ((4, 5.2, 2.7, "bloom2"), (5, 4.5, 2.4, "bloom2"), (6, 6.0, 3.0, "bloom2"))) | many("Beech", lambda *q: broad(*q, cell=(0, .25), size=.25), ((31, 7.2, 2.5, 6, 12), (32, 6.2, 2.3, 5, 12))) | {f"Fir {i + 1}": half(c) for i, c in enumerate(con)} | shrubs, True)
        put("Undergrowth", old("Meadow grass", "Forest grass", 3) | old("Reed", "Reed", 2) | old("Fern", "Fern", 3) | many("Pebbles", pebbles, ((91,), (92,), (93,))))
        put("Works", {"Arch 1": arch(81), "Cairn 1": cairn(3), "Watchtower 1": tower(41, 3.0, 9.0, 3.2), "Steading 1": steading(5), "Pier 1": pier(71), "Pier 2": pier(72)}, False, True)
