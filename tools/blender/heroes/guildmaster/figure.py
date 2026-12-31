"""figure.py: the Guildmaster himself, the one man all four concepts share. A real body of 1.80 m, his clothes, his stance.

    BN, D = stand(right=..., left=...)  the pose: weight on his right leg, left foot forward, his right hand where the gesture wants it
    dressed(D)                          his Parts as they stand, frozen, still 1.80 m tall. hero.py draws them 1.18 times larger

Metres of a man of 1.80 m, front on -Y, his left hand on +X.
"""
import functools, math
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from kit import body, mesh, shapes as K

R = lambda axis, deg: Matrix.Rotation(math.radians(deg), 3, axis)
V = lambda *a: Vector(a)
lerp = lambda a, b, t: a + (b - a) * t


def ease(a, b, x): t = min(max((x - a) / (b - a), 0), 1); return t * t * (3 - 2 * t)


def spline(P, n):
    """n + 1 points on a smooth curve through P."""
    P = [Vector(p) for p in P]; Q = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]; o = []
    for i in range(n + 1):
        u = i / n * (len(P) - 1); k = min(int(u), len(P) - 2); t = u - k; a, b, c, d = Q[k:k + 4]
        o.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return o


RIGHT = [.22]                                                 # how far his right hand is closed: .22 is open, .55 closes round his staff, .32 round the pole of C


@functools.lru_cache
def _figure(right): b = body.Body(1.80, male=1, age=.42, muscle=.60, weight=.62); b.fist("L", .42); b.fist("R", right); return b
def figure(): return _figure(RIGHT[0])


@functools.lru_cache
def grip(close):
    """Where a shaft really lies in his right hand when it is closed this far: its middle, its line, the radius that fits. The kit's grip is the middle of the
    finger joints, which on this man lies 27 mm nearer to the fingertips: there a shaft would run through his fingers."""
    import numpy as np
    b = _figure(close); g, ax = b.grip["R"]; ax = ax.normalized(); J = lambda n: Vector(b.joint[f"{n}.R____head"]); lo, hi = sorted((J(f"finger{f}-1") - g).dot(ax) for f in (2, 5)); al = J("finger3-1") - J("wrist"); al = (al - ax * al.dot(ax)).normalized(); up = ax.cross(al); q = [Vector(v) - g for v in b.skin("hand", ("hand_R",)).v]; Q = np.array([(v.dot(al), v.dot(up)) for v in q if lo - .002 < v.dot(ax) < hi + .002]); best = (0, 0, 0)
    for x in np.arange(-.05, .051, .002):
        for y in np.arange(-.04, .041, .002):
            d = np.hypot(*(Q - (x, y)).T); a = np.degrees(np.arctan2(Q[:, 1] - y, Q[:, 0] - x)); near = [d[(a >= k) & (a < k + 45)].min(initial=9) for k in range(-180, 180, 45)]
            if sorted(near)[6 if close > .45 else 5] < .045 and min(near) > best[0]: best = (min(near), x, y)     # skin on seven of eight sides (six in an open hand): inside it, not beside it
    r, x, y = map(float, best); return g + al * x + up * y, ax, r


class Surface:
    """What a Part's outside is like: where it is, which way it looks, on which bones it hangs. For things that lie on clothes."""
    def __init__(s, *parts):
        from mathutils.kdtree import KDTree
        s.v, f, s.w = [], [], []
        for p in parts: k = len(s.v); s.v += [Vector(q) for q in p.v]; f += [[k + i for i in q] for q in p.f[:p.hem]]; s.w += p.weights or []
        s.T = BVHTree.FromPolygons(s.v, f); s.K = KDTree(len(s.v)); [s.K.insert(q, i) for i, q in enumerate(s.v)]; s.K.balance()
    def cast(s, p, out):
        """The first place a ray meets that comes from outside, against `out`, and which way is out there."""
        p, d = Vector(p), Vector(out).normalized(); at, n, _, _ = s.T.ray_cast(p + d * .35, -d, .75)
        if at is None: at, n, _, _ = s.T.find_nearest(p)
        return at, (n if n.dot(d) > 0 else -n)
    def round(s, z, a, c=(0, -.034)):
        """How far the surface is from the axis at c, at height z, in direction a (radians, 0 is the front)."""
        d = Vector((math.sin(a), -math.cos(a), 0)); o = Vector((*c, z)); at, _, _, l = s.T.ray_cast(o + d * .6, -d, .6); return None if at is None else .6 - l
    def weights(s, p): return dict(s.w[s.K.find(Vector(p))[1]])


def even(g, times, ends=True):
    """A grid of points, evened out along both directions. Its long edges stay where they are, only their wobble goes."""
    for _ in range(times):
        h = [[q.copy() for q in r] for r in g]; m, n = len(g), len(g[0])
        for j in range(m):
            for i in range(1, n - 1): g[j][i] = h[j][i] * .5 + (h[j][i - 1] + h[j][i + 1]) * .25 if j in (0, m - 1) else h[j][i] * .4 + (h[j][i - 1] + h[j][i + 1] + h[j - 1][i] + h[j + 1][i]) * .15
    return g


def lay(name, mat, I, O, out, nu, nv, S, off, bulge, stand=None, thick=.010, round_=.6, times=6):
    """A band that lies on clothes: I and O are its two edges, out says from where one looks at it, bulge how full it is. stand(u, v) from 0 to 1 lets it
    leave the body, as a collar does behind the neck."""
    I, O, out = spline(I, nu), spline(O, nu), spline(out, nu); m = [[I[i].lerp(O[i], j / nv) for i in range(nu + 1)] for j in range(nv + 1)]; hit = [[S.cast(m[j][i], out[i]) for i in range(nu + 1)] for j in range(nv + 1)]
    B, N = even([[h[0] for h in r] for r in hit], times), even([[h[1] for h in r] for r in hit], times + 4); k = lambda v: off + bulge * max(math.sin(math.pi * v), 0) ** round_
    g = [[B[j][i] + N[j][i].normalized() * k(j / nv) for i in range(nu + 1)] for j in range(nv + 1)]
    if stand: g = [[g[j][i].lerp(m[j][i] + out[i].normalized() * bulge * .5 * math.sin(math.pi * j / nv), stand(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    g = even(g, 2); P = K.drape(name, mat, lambda u, v: g[round(v * nv)][round(u * nu)], nu, nv, thick); P.weights = [S.weights(p) for p in P.v] if S.w else None; return P


def grown(name, areas, mat, inside, high, low=-.007, over=.016, **more):
    """Hair on skin: the skin's own surface, further out where inside(place) is large, under the skin where it is below 0. So its edge is a clean line."""
    return figure().shell(name, areas, mat, lambda p: lerp(low, high(p) if callable(high) else high, ease(0, over, inside(p))), keep=lambda p: inside(p) > -.012, hem=False, **more)


def ring(name, bone, mat, p0, p1, prof, segs=20, squash=(1, 1)):
    """A turned piece round the line from p0 to p1: cuffs, boot tops. prof: (radius, share of the way)."""
    l = (Vector(p1) - Vector(p0)).length; return K.lathe(name, bone, mat, [(r, z * l) for r, z in prof], segs, m=K.along(p0, p1), squash=squash)


# ------------------------------------------------------------------ the clothes, in the rest pose. Everything but the cloak, which is hung on him as he stands
def clothes():
    b = figure(); o = []; add = lambda *p: o.extend(p); less = lambda P, k: K.lighter(P, k); J = lambda n, e="head": Vector(b.joint[f"{n}____{e}"]); both = lambda P: P + [(-x, y, z) for x, y, z in P[-2::-1]]
    add(less(b.skin("face", ("head", "neck")), .6), b.eyes()); far = lambda p, S: (p - J(f"lowerarm01.{S}")).dot(J(f"wrist.{S}") - J(f"lowerarm01.{S}")) / (J(f"wrist.{S}") - J(f"lowerarm01.{S}")).length_squared; [add(b.skin(f"hand_{S}", (f"hand_{S}", f"forearm_{S}"), keep=lambda p, S=S: far(p, S) > .80)) for S in "LR"]     # with the wrist, so that nothing gapes at the bracer when it bends
    # ---- head: a trimmed beard, hair combed back into a knot, a wreath of gold round it
    up = lambda y: K.keys([(-.165, 1.629), (-.140, 1.617), (-.105, 1.612), (-.075, 1.640), (-.050, 1.700)], y); lo = lambda y: K.keys([(-.150, 1.540), (-.100, 1.548), (-.060, 1.580), (-.035, 1.640)], y)
    add(grown("beard", ("head", "neck"), "hair", lambda p: min(up(p.y) - p.z, p.z - lo(p.y), -.040 - p.y), lambda p: .016 + .010 * ease(1.60, 1.56, p.z), shape=lambda p: p + V(0, -.010, -.022) * ease(1.590, 1.552, p.z) * ease(-.095, -.140, p.y), soft=2))
    line = lambda y: K.keys([(-.150, 1.757), (-.120, 1.750), (-.085, 1.722), (-.056, 1.690), (-.030, 1.700), (.010, 1.695), (.026, 1.600), (.050, 1.590)], y)
    add(grown("hair", ("head", "neck"), "hair", lambda p: p.z - line(p.y), lambda p: .014 + .006 * ease(-.10, .02, p.y), soft=3))
    add(K.lathe("knot", "head", "hair", [(.001, -.036), (.026, -.030), (.037, -.008), (.036, .012), (.022, .030), (.001, .036)], 14, m=K.tr(0, .034, 1.812) @ K.rot("X", -38) @ Matrix.Diagonal((1, 1.12, 1, 1)))); add(K.lathe("knotring", "head", "gold", [(.022, -.010), (.029, -.007), (.029, .007), (.022, .010)], 14, m=K.tr(0, .016, 1.794) @ K.rot("X", -38)))
    W = K.tr(0, -.047, 1.748) @ K.rot("X", -10); rim = lambda d, r=0: Vector((math.sin(d) * (.084 + r), -math.cos(d) * (.113 + r), 0))
    add(K.tube("wreath", "head", "gold", [W @ rim(math.radians(34 + 292 * i / 24)) for i in range(25)], .0065, 5))
    for g in (-1, 1):
        for i in range(9):
            d = math.radians(36 + 16.5 * i) * g; e = rim(d + .02 * g) - rim(d); f = -e.normalized(); n = V(math.sin(d) / .084, -math.cos(d) / .113, 0).normalized(); q = (f * .86 + V(0, 0, 1) * .50 + n * .14).normalized(); s = n.cross(q).normalized(); M = Matrix((q, s.cross(q).normalized(), s)).transposed().to_4x4(); M.translation = rim(d, .004)
            add(K.plate(f"leaf_{'L' if g > 0 else 'R'}{i}", "head", "gold", [(-.004, -.005), (.022, -.0135), (.054, .002), (.022, .0135), (-.004, .005)], .006, W @ M))
    # ---- legs: close trousers, tall boots, a greave before each shin
    for S in "LR":
        k, to, kn = J(f"foot.{S}"), J(f"toe2-3.{S}", "tail"), J(f"lowerleg01.{S}"); f = V(to.x - k.x, to.y - k.y, 0).normalized(); side = V(-f.y, f.x, 0); g = 1 if S == "L" else -1; at = lambda t, kn=kn, k=k: kn.lerp(k, t); calf = V(0, .012, 0)
        add(less(b.shell(f"trousers_{S}", (f"thigh_{S}", f"shin_{S}", "hips"), "linen", lambda p: .018 + .014 * ease(.50, .62, p.z), keep=lambda p, g=g: .40 < p.z < 1.0 and p.x * g > -.004, soft=4), .5))
        boot = b.shell(f"boot_{S}", (f"shin_{S}", f"foot_{S}"), "leather", lambda p: .022 + .012 * ease(.10, .30, p.z), keep=lambda p: .080 < p.z < .49, soft=8); add(less(boot, .5)); B = Surface(boot)
        def greave(u, v, B=B, at=at, f=f, side=side): c = at(lerp(.02, .90, v)); a = math.radians(lerp(-74, 74, u)); d = f * math.cos(a) + side * math.sin(a); h, _ = B.cast(c + d * .06, d); up_ = .040 * ease(.30, 0, v) * math.cos(a * 1.1); return h + d * (.012 + .012 * math.cos(a) ** 3) + V(0, 0, up_ - .014 * math.sin(a) ** 2 * v)
        q = K.drape(f"greave_{S}", "brass", greave, 10, 7, .010); q.weights = [{f"shin_{S}": 1.0}] * len(q.v); add(q)
        flat = [(.92, 0), (1, .30), (.84, .70), (.42, 1), (-.42, 1), (-.84, .70), (-1, .30), (-.92, 0)]; heel = V(k.x, k.y, 0) - f * .098
        add(K.loft(f"bootfoot_{S}", f"foot_{S}", "leather", .345, [(0, .030), (.06, .043), (.20, .050), (.40, .047), (.66, .060), (.86, .052), (.96, .034), (1, .016)], [(0, .080), (.10, .125), (.30, .135), (.42, .100), (.58, .072), (.84, .052), (.96, .036), (1, .020)], sect=flat, n=16, m=K.frame(tuple(heel + V(0, 0, .024)), tuple(heel + f * .345 + V(0, 0, .024)), tuple(side))))
        add(K.loft(f"instep_{S}", f"foot_{S}", "brass", .130, [(0, .030), (.5, .040), (1, .024)], .012, sect=K.ARCH, n=5, bow=.010, m=K.frame(tuple(heel + f * .140 + V(0, 0, .128)), tuple(heel + f * .262 + V(0, 0, .076)), tuple(side))))
        add(K.loft(f"sole_{S}", f"foot_{S}", "wood", .357, [(0, .034), (.06, .047), (.20, .053), (.40, .050), (.66, .064), (.86, .056), (.96, .038), (1, .019)], .013, n=12, m=K.frame(tuple(heel - f * .006 + V(0, 0, .013)), tuple(heel + f * .351 + V(0, 0, .013)), tuple(side))))
    # ---- the robe: crossed over his chest, tied with a broad sash, pleated below it down to the knee
    add(grown("neckband", ("neck", "chest", "clavicle"), "ivory", lambda p: min(K.keys([(-.12, 1.508), (-.06, 1.530), (.0, 1.560), (.03, 1.578)], p.y) - p.z, p.z - 1.43, .125 - abs(p.x)), .013, soft=2))
    robe = b.shell("robe", ("chest", "spine", "hips", "clavicle", "upperarm"), "cloth", lambda p: .026 + .012 * ease(1.20, 1.36, p.z), keep=lambda p: .95 < p.z < 1.525, soft=6); add(less(robe, .6)); sl = []
    for S in "LR":
        e, w, sh = J(f"lowerarm01.{S}"), J(f"wrist.{S}"), J(f"upperarm01.{S}"); t = lambda p, e=e, w=w: (p - e).dot(w - e) / (w - e).length_squared; q = lambda p, e=e, sh=sh: (p - sh).dot(e - sh) / (e - sh).length_squared; at = lambda k, e=e, w=w: e.lerp(w, k); end = .30 if S == "R" else .62
        sl.append(b.shell(f"sleeve_{S}", (f"upperarm_{S}", f"forearm_{S}"), "cloth", lambda p, t=t, q=q, end=end: .028 + .026 * ease(.10, .55, q(p)) + .036 * ease(-.25, end, t(p)), keep=lambda p, t=t, q=q, end=end: q(p) > -.05 and t(p) < end, soft=7)); add(less(sl[-1], .7))
        add(less(b.shell(f"under_{S}", (f"forearm_{S}", f"hand_{S}"), "linen", lambda p, t=t: .014 + .006 * ease(.75, .95, t(p)), keep=lambda p, t=t: .05 < t(p) < .985, soft=4), .6))
    # his right forearm wears the brass that works his machine
    e, w = J("lowerarm01.R"), J("wrist.R"); at = lambda k: e.lerp(w, k); add(ring("bracer", "forearm_R", "brass", at(.34), at(.96), [(.050, 0), (.066, .02), (.069, .10), (.064, .14), (.063, .46), (.067, .50), (.067, .60), (.060, .64), (.056, .90), (.060, .93), (.060, .99), (.046, 1.0)], 18)); add(K.cyl("dial", "forearm_R", "gold", .030, .026, 14, m=K.along(at(.62) + V(-.030, -.012, .050), at(.62) + V(-.045, -.018, .100)), bev=.006))
    T = Surface(robe); S_ = Surface(robe, *sl)
    for n, g, off in (("under", -1, .004), ("over", 1, .015)):
        i = [(0, .062, 1.568), (.052, .030, 1.556), (.066, -.040, 1.530), (.046, -.125, 1.462), (-.010, -.165, 1.350), (-.070, -.160, 1.200), (-.115, -.150, 1.020)]; u_ = [(0, .110, 1.520), (.098, .060, 1.510), (.128, -.050, 1.480), (.108, -.140, 1.410), (.040, -.170, 1.280), (-.012, -.165, 1.140), (-.055, -.160, 1.000)]; d = [(0, 1, .9), (.5, .6, 1), (.4, -.4, 1), (.2, -1, .5), (0, -1, .1), (-.1, -1, 0), (-.2, -1, 0)]
        m = lambda P: [(x * g, y, z_) for x, y, z_ in P]; add(lay(f"lapel_{n}", "ivory" if n == "over" else "linen", m(i), m(u_), m(d), 30, 3, T, off, .005, stand=lambda u, v: ease(.34, .10, u) * (1 - v), thick=.012))
    def leg(u, v): a = math.sin(math.tau * u) * .5 + .5; k = .72 * v; return {"hips": 1 - k, "thigh_L": k * a, "thigh_R": k * (1 - a)}
    waist = [T.round(1.03, math.tau * i / 48) or .16 for i in range(48)]; waist = [sum(waist[(i + d) % 48] for d in (-2, -1, 0, 1, 2)) / 5 for i in range(48)]; hip = lambda a: waist[round(a / math.tau * 48) % 48]
    def skirt(u, v): a = math.tau * u; fold = abs((u * 22) % 1 - .5) * 2 - .5; r = lerp(hip(a) + .004, 1 / math.sqrt((math.sin(a) / .318) ** 2 + (math.cos(a) / .292) ** 2), v ** .85) + fold * lerp(.006, .042, v); return (math.sin(a) * r, -math.cos(a) * r - .034 + .022 * v, 1.020 - .475 * v)
    q = K.drape("skirt", "linen", skirt, 88, 6, .010, ring=True, weigh=leg); q.smooth = 25; add(q)
    # strips over it, a Roman's and a samurai's at once: leather, tipped with brass
    for i in range(11):
        a = math.radians(-60 + 24 * i) if i < 11 else 0; r = hip(a % math.tau) + .024; c = V(math.sin(a) * r, -math.cos(a) * r - .034, 1.010); n = V(math.sin(a), -math.cos(a), 0); s = V(math.cos(a), math.sin(a), 0); dn = (V(0, 0, -1) + n * .34).normalized(); M = Matrix((s, -(s.cross(-dn)), -dn)).transposed().to_4x4(); M.translation = c; ws = leg((a % math.tau) / math.tau, .40)
        for nm, mt, poly, th in (("strip", "leather", [(-.050, 0), (.050, 0), (.056, -.225), (0, -.250), (-.056, -.225)], .012), ("striptip", "brass", [(-.056, -.178), (.056, -.178), (.058, -.232), (0, -.262), (-.058, -.232)], .020)): q = K.plate(f"{nm}_{i}", "hips", mt, poly, th, M, bevel=.004); q.weights = [ws] * len(q.v); add(q)
    def sash(u, v): a = math.tau * u; z_ = lerp(1.150, .985, v); r = (T.round(min(max(z_, 1.0), 1.14), a) or .16) + .012 + .014 * math.sin(math.pi * v) ** .7; return (math.sin(a) * r, -math.cos(a) * r - .034, z_)
    add(K.drape("sash", "cloth2", sash, 40, 5, .012, ring=True, weigh=lambda u, v: {"spine": 1 - v, "hips": v})); add(K.drape("cord", "gold", lambda u, v: (lambda a, r: (math.sin(a) * r, -math.cos(a) * r - .034, 1.068 - .022 * (v - .5)))(math.tau * u, (T.round(1.068, math.tau * u) or .16) + .033), 40, 1, .010, ring=True, weigh=lambda u, v: {"spine": .5, "hips": .5}))
    M = K.tr(0, -.200, 1.068) @ K.rot("X", 90); add(K.gear("regulator", "hips", "brass", .078, 12, .024, hole=.55, m=M), K.cyl("regulatorcase", "hips", "gold", .056, .040, 20, M, bev=.008), cube("regulatorcube", "hips", .044, M @ V(0, 0, .028)))
    st = lay("strap", "leather", [(-.088, -.02, 1.55), (-.095, -.12, 1.47), (-.112, -.17, 1.33), (-.120, -.17, 1.18), (-.118, -.16, 1.08)], [(-.138, -.02, 1.53), (-.145, -.12, 1.45), (-.160, -.16, 1.33), (-.162, -.15, 1.18), (-.158, -.14, 1.08)], [(-.2, -.3, 1), (-.3, -1, .6), (-.35, -1, .1), (-.4, -1, 0), (-.4, -1, 0)], 16, 2, Surface(*[q for q in o if q.name in ("robe", "lapel_over", "lapel_under")]), .012, .004, thick=.012); add(st)
    # ---- shoulders like the roofs of his people: a ridge, a hollow slope, corners that turn up
    for S, g in (("L", 1), ("R", -1)):
        crest = lambda u: 1.590 - .012 * math.sin(math.pi * min(u * .95, 1)) + .050 * u ** 3
        def eave(u, v, g=g): s = 2 * v - 1; x = lerp(.090, .400, u); k = lerp(.110, .185, u ** .8); return (g * x, -.010 + s * k, crest(u) - .118 * (1 - (1 - abs(s)) ** 2.0) + .030 * u ** 4 * abs(s) ** 3)
        wg = {f"clavicle_{S}": .75, "chest": .25}; q = K.drape(f"eave_{S}", "board", eave, 9, 12, .012); q.weights = [wg] * len(q.v); add(q); N = 9
        for n, pts, r in (("ridge", [eave(i / N, .5) for i in range(2, N + 1)], .0135), ("eavefront", [eave(i / N, 0) for i in range(N + 1)] + [eave(1, i / 12) for i in range(1, 13)] + [eave(1 - i / N, 1) for i in range(1, N + 1)], .0075)): q = K.tube(f"{n}_{S}", "chest", "gold", [Vector(x) + V(0, 0, .006) for x in pts], r, 6); q.weights = [wg] * len(q.v); add(q)
        e0, e1 = Vector(eave(.96, .5)), Vector(eave(1, .5)); d = (e1 - e0).normalized(); q = K.rod(f"ridgeend_{S}", "chest", "gold", tuple(e1 - d * .012 + V(0, 0, .006)), tuple(e1 + d * .022 + V(0, 0, .008)), .025, 10); q.weights = [wg] * len(q.v); add(q)
    return o


def cube(name, bone, side, at, turn=0, mat="gold", stand=True, bev=.10):
    """A cube with broken edges, standing on one corner: the sign of his sect."""
    s = side / 2; e = s * (1 - bev * 2); P = K.Part(name, bone, mat); c = K.chart(P, "side", side, side); v = {}
    def at_(p):
        k = tuple(round(q, 6) for q in p)
        if k not in v: v[k] = len(P.v); P.v.append(Vector(p))
        return v[k]
    uv = lambda n: [(0, 0), (side, 0), (side, side), (0, side)][:n]
    for ax in range(3):
        for g in (-1, 1):
            q = []
            for x, y in ((-e, -e), (e, -e), (e, e), (-e, e)): p = [0, 0, 0]; p[ax] = g * s; p[(ax + 1) % 3] = x; p[(ax + 2) % 3] = y; q.append(at_(p))
            P.face(q if g > 0 else q[::-1], uv(4), c)
    for ax in range(3):
        for g in (-1, 1):
            for h in (-1, 1):
                q = []
                for z, first in ((-e, 1), (e, 1), (e, 0), (-e, 0)): p = [0, 0, 0]; p[ax] = z; p[(ax + 1) % 3] = g * (s if first else e); p[(ax + 2) % 3] = h * (e if first else s); q.append(at_(p))
                P.face(q, uv(4), c)
    for x in (-1, 1):
        for y in (-1, 1):
            for z in (-1, 1): P.face([at_((x * s, y * e, z * e)), at_((x * e, y * s, z * e)), at_((x * e, y * e, z * s))], uv(3), c)
    P.smooth = 0; M = (K.rot("Z", turn) @ K.rot("X", 35.264) @ K.rot("Y", 45)) if stand else K.rot("Z", turn); return P.xf(K.tr(*at) @ M)


# ------------------------------------------------------------------ how he stands
def palm(S):
    """Where the fingers of a hand point in the rest pose, and which way its palm looks."""
    b = figure(); J = lambda n: Vector(b.joint[f"{n}.{S}____head"]); f = (J("finger3-1") - J("wrist")).normalized(); a = J("finger2-1") - J("finger5-1"); p = (a.cross(f) if S == "R" else f.cross(a)).normalized(); return f, p


def basis(f, p): f = Vector(f).normalized(); p = Vector(p); p = (p - f * p.dot(f)).normalized(); return Matrix((f, p, f.cross(p))).transposed()


def hand(BN, D, S, place, fingers, looks, elbow):
    """Brings a wrist to a place, its fingers along `fingers`, its palm toward `looks`; the elbow points toward `elbow`. The forearm takes half of the turn."""
    mesh.reach(BN, D, f"upperarm_{S}", f"forearm_{S}", place, elbow); T = basis(fingers, looks) @ basis(*palm(S)).transposed(); A = D[f"forearm_{S}"].to_3x3(); ax = (Vector(BN[f"forearm_{S}"][2]) - Vector(BN[f"forearm_{S}"][1])).normalized(); q = (A.transposed() @ T).to_quaternion(); w = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(ax), q.w); w = (w + math.pi) % math.tau - math.pi
    mesh.turned(BN, D, f"forearm_{S}", A @ Matrix.Rotation(w * .5, 3, ax)); mesh.turned(BN, D, f"hand_{S}", T); return D


BEND = [0]                                                    # how far his right wrist was bent the last time he took hold of something, in degrees


def held(D): return D["hand_R"] @ grip(RIGHT[0])[0]           # where the shaft in his right fist is


FEET = dict(R=(-.125, .050, .073, -22, 0), L=(.190, -.165, .073, 30, 0))                                                                             # each ankle: its place, how far the foot turns out, how far it tips on its toes


def stand(right=((-.43, -.36, 1.17), (-.25, -.95, .10), (.15, .10, 1), (-.5, .6, -.6)), left=((.245, -.055, 1.055), (-.72, -.62, -.30), (-.35, .35, -.80), (.9, .55, .1)), look=10, lean=2, shrug=0, feet=None, move=(0, 0, 0), twist=0, reach_=0, nod=0):
    """Weight on his right leg, the left foot forward. right, left: place of the wrist, where the fingers point, where the palm looks, where the elbow points.
    shrug: how far the right collarbone lifts, in degrees, and with it the roof over his shoulder, as it does when an arm goes up. feet: other places than
    FEET. move: where his hips go. twist: how far the chest turns to his right, reach_: how far the left collarbone comes forward, nod: how far he looks down."""
    b = figure(); BN = b.bones(); D = mesh.fk(BN, {"hips": R("Z", -4) @ R("Y", -3.5), "spine": R("Y", 4) @ R("X", lean) @ R("Z", -2 - twist * .4), "chest": R("Y", 2.5) @ R("X", lean) @ R("Z", -3 - twist * .6), "neck": R("X", -2 + nod * .4) @ R("Z", 3 + twist * .5), "head": R("X", -3 + nod * .6) @ R("Z", look + twist * .5), "clavicle_R": R("Y", shrug - 2), "clavicle_L": R("Y", 2) @ R("Z", -reach_)}, V(-.030, .010, -.022) + Vector(move))
    for S, (x, y, z, out, tip) in (feet or FEET).items(): mesh.turned(BN, D, f"foot_{S}", R("Z", out) @ R("X", tip)); mesh.reach(BN, D, f"thigh_{S}", f"shin_{S}", (x, y, z), (.35 if S == "L" else -.25, -1, 0))
    if len(right) == 3:                                       # his fist round a shaft: where, along which line, elbow. What is out of reach comes nearer, see held()
        g, ax, _ = grip(RIGHT[0]); p, line, bow = Vector(right[0]), Vector(right[1]), right[2]; sh = D["upperarm_R"] @ Vector(b.joint["upperarm01.R____head"])
        for _ in range(20):
            try: BEND[0] = mesh.hold(BN, D, "R", (g, ax if ax.dot(line) > 0 else -ax), tuple(p), tuple(line), bow); break
            except ValueError: p += (sh - p).normalized() * .01
        hand(BN, D, "L", *left); return BN, D
    for S, w in (("R", right), ("L", left)): hand(BN, D, S, *w)
    return BN, D


# ------------------------------------------------------------------ the cloak: a cloth pulled over whatever stands out most, and falling straight from there
def hull(P):
    """The upper right side of points (r, z), from the first to the last: how a cloth lies that is pulled over them."""
    o = []
    for q in sorted(P):
        while len(o) > 1 and (o[-1][0] - o[-2][0]) * (q[1] - o[-2][1]) - (o[-1][1] - o[-2][1]) * (q[0] - o[-2][0]) >= 0: o.pop()
        o.append(q)
    return o


def cloak(parts, D, A=(-64, 244), hem=((-64, 1.445), (-34, 1.365), (0, 1.300), (32, 1.245), (62, 1.185), (80, 1.090), (92, .760), (103, .430), (125, .370), (180, .350), (225, .380), (244, .430)), nu=77, nv=30, folds=1.0):
    """A Roman's cloak: held by a clasp on his right collarbone, over the left shoulder and arm, long behind. His right arm stays free, the hand on his hip is seen.
    hem: how low it hangs in each direction (0 is the front, 90 his left). Few and large folds, and they begin where the cloth leaves him."""
    vs, fs = [], []
    for p in parts:
        if p.name.startswith(("eyes", "leaf", "knot", "wreath", "face", "hair", "beard", "hand_R", "sleeve_R", "under_R", "bracer", "dial", "greave", "boot", "sole", "toecap", "trousers", "regulator", "ridge", "eavefront", "eave_R", "chain", "link")): continue
        k = len(vs); vs += list(p.v); fs += [[k + i for i in f] for f in p.f]
    T = BVHTree.FromPolygons(vs, fs); c = D["chest"] @ V(0, .015, 1.45); c = V(c.x, c.y, 0); G = []; low = [K.keys(list(hem), lerp(*A, i / nu)) for i in range(nu + 1)]; rs = []
    for i in range(nu + 1):
        a = math.radians(lerp(*A, i / nu)); d = V(math.sin(a), -math.cos(a), 0); P = []
        for z in [1.80 - .02 * q for q in range(72)]:
            at, _, _, l = T.ray_cast(c + d * 1.3 + V(0, 0, z), -d, 1.3)
            if at is not None: P.append((1.3 - l + .012, z))
        r0 = K.keys([(-64, .175), (-30, .190), (0, .195), (40, .160), (70, .125), (115, .110), (180, .100), (244, .125)], math.degrees(a)); tops = [q[0].z for q in (T.ray_cast(c + d * (r0 + e) + V(0, 0, 1.95), V(0, 0, -1), 1.2) for e in (-.03, -.015, 0, .015)) if q[0]]; s = (r0, max(tops, default=1.45) + .014)
        s = (r0, min(s[1], K.keys([(-64, 1.475), (-30, 1.44), (0, 1.43), (40, 1.49), (70, 1.60), (244, 1.60)], math.degrees(a)))); far = [q for q in P if q[0] > r0 and q[1] > low[i] - .02]; m = max([q[0] for q in far] + [r0 + .02]); H = [q for q in hull([s] + far + [(m + 1e-4, .30)])]; rs.append((s, H, d))
    for s, H, d in rs:                                        # the same number of steps on every line, by length down to the hem
        i = len(G); end = low[i]; L = [0.0]
        H = [q for q in H if q[1] > end] + [(H[-1][0], end)]
        for p, q in zip(H, H[1:]): L.append(L[-1] + math.dist(p, q))
        row = []
        for j in range(nv + 1):
            l = L[-1] * j / nv; k = next((k for k in range(len(L) - 1) if l <= L[k + 1] + 1e-9), len(L) - 2); f = (l - L[k]) / max(L[k + 1] - L[k], 1e-9); row.append(Vector((lerp(H[k][0], H[k + 1][0], f), lerp(H[k][1], H[k + 1][1], f), 0)))
        G.append(row)
    keep = [[q.copy() for q in r] for r in G]
    for _ in range(9): G = [[(G[max(i - 1, 0)][j] + G[i][j] * 2 + G[min(i + 1, nu)][j]) / 4 if j < nv or True else G[i][j] for j in range(nv + 1)] for i in range(nu + 1)]
    out = [[None] * (nu + 1) for _ in range(nv + 1)]
    for i in range(nu + 1):
        a = lerp(*A, i / nu); s, H, d = rs[i]; hang = max((q[1] for q in H if q[0] >= H[-1][0] - .012), default=s[1]); side = ease(62, 96, a); wave = .5 + .5 * math.sin(math.radians(a * 10.5 + 40)) * (.8 + .2 * math.sin(math.radians(a * 4 + 10))); fine = .5 + .5 * math.sin(math.radians(a * 21 + 100))
        for j in range(nv + 1):
            r, z = G[i][j].x, G[i][j].y; r = max(r, keep[i][j].x - .02); f = max(hang - z, 0); v = j / nv
            r += side * folds * (ease(0, .75, f) * (.120 * wave + .024 * fine) + .070 * f ** 1.4) + (1 - side) * folds * .030 * ease(0, .25, v) * (.5 + .5 * math.sin(math.tau * (v * 2.35 + .10))) * ease(-62, -30, a)
            out[j][i] = c + d * r + V(0, 0, z)
    for turn in range(7):                                     # a place is inside him when it is below his top and within his outline; the shorter way leads out, and what is round it goes along
        W = [[V(0, 0, 0) for _ in range(nu + 1)] for _ in range(nv + 1)]
        for i in range(nu + 1):
            d = rs[i][2]
            for j in range(nv + 1):
                q = out[j][i]; h, _, _, _ = T.ray_cast(V(q.x, q.y, 1.95), V(0, 0, -1), 1.9); at, _, _, l = T.ray_cast(c + d * 1.3 + V(0, 0, q.z), -d, 1.3)
                if h is None or at is None: continue
                du, dr = h.z + .016 - q.z, 1.3 - l + .018 - (q - c).dot(d)
                if du > 0 and dr > 0: W[j][i] = V(0, 0, du) if du < dr else d * dr
        far = [[max((W[y][x] for y in range(max(j - 1, 0), min(j + 2, nv + 1)) for x in range(max(i - 1, 0), min(i + 2, nu + 1))), key=lambda w: w.length_squared) for i in range(nu + 1)] for j in range(nv + 1)]
        for _ in range(3): far = [[(far[j][i] * 2 + far[max(j - 1, 0)][i] + far[min(j + 1, nv)][i] + far[j][max(i - 1, 0)] + far[j][min(i + 1, nu)]) / 6 for i in range(nu + 1)] for j in range(nv + 1)]
        out = [[out[j][i] + far[j][i] for i in range(nu + 1)] for j in range(nv + 1)]
        if turn < 5: out = even(out, 1)
    return out


def dressed(D, without=(), cloaked=True, **how):
    """He as he stands: clothes in the pose, the cloak over them, the clasp and his chain of office on top."""
    o = mesh.freeze([p for p in clothes() if not p.name.startswith(tuple(without) or "-")], D); ch = D["chest"]; on = Surface.__new__(Surface); on.w = None
    if cloaked:
        o = [p for p in o if p.name not in ("eave_L", "ridge_L", "eavefront_L", "ridgeend_L")]
        def under(u, v): s = 2 * v - 1; return ch @ V(lerp(.090, .385, u), -.010 + s * lerp(.110, .135, u), 1.585 + .020 * u ** 2 - .085 * s * s)
        g = cloak(o + [K.drape("support", "cloth", under, 8, 10, .010)], D, **how); nu, nv = len(g[0]) - 1, len(g) - 1; C = K.drape("cloak", "mantle", lambda u, v: g[round(v * nv)][round(u * nu)], nu, nv, .014); o.append(C)
        p = ch @ V(-.112, -.172, 1.462); n = (ch.to_3x3() @ V(-.45, -1, .55)).normalized(); M = K.along(p, p + n); o += [K.cyl("clasp", "root", "gold", .052, .026, 20, M, bev=.006), K.gear("claspgear", "root", "brass", .066, 10, .014, hole=.4, m=M), cube("claspcube", "root", .036, M @ V(0, 0, .020))]
        # a broad collar of fur over robe, cloak and shoulder, open in front
        S = Surface(*[q for q in o if q.name in ("cloak", "robe", "neckband", "eave_R")]); S.w = None; ax = V(0, -.004, 0); ang = [16, 34, 58, 95, 138, 180, 222, 262, 292, 312, 328]
        def rim(rs, zs): return [ch @ (ax + V(math.sin(math.radians(a)) * r, -math.cos(math.radians(a)) * r, z)) for a, r, z in zip(ang, rs, zs)]
        zi = [1.395, 1.440, 1.505, 1.560, 1.590, 1.597, 1.590, 1.560, 1.505, 1.445, 1.400]; I = rim([.178, .150, .112, .090, .084, .082, .084, .090, .112, .148, .176], zi); O = rim([.205, .232, .235, .222, .208, .204, .208, .222, .232, .228, .204], [z - .030 for z in zi]); out = [ch.to_3x3() @ V(math.sin(math.radians(a)) * .5, -math.cos(math.radians(a)) * (.5 + .9 * ease(70, 20, min(a, 344 - a))), 1.0) for a in ang]
        F = lay("fur", "fur", I, O, out, 60, 8, S, .010, .046, stand=lambda u, v: ease(.16, .42, u) * ease(.84, .58, u) * (1 - v) ** 1.1 * .85, times=8); o.append(F)
        # his chain of office round the neck, over the fur, low on the chest, with the cube of his sect
        T = Surface(*[q for q in o if q.name in ("cloak", "robe", "fur")]).T; n = 48; path, f = [], []
        for i in range(n + 1):
            a = math.radians(360 * i / n + 4); s_, c_ = math.sin(a), math.cos(a); low = max(c_, 0) ** 1.6; r = lerp(.158, .245, low); path.append(ch @ (ax + V(s_ * lerp(.158, .150, low), -c_ * r, lerp(1.600, 1.285, low ** 1.15)))); f.append((ch.to_3x3() @ V(s_ * .35, -c_ * .35 - low * 1.6, lerp(1, .12, low))).normalized())
        far = lambda q, d: (lambda h: (h[0] - q).dot(d) if h[0] else -.25)(T.ray_cast(q + d * .3, -d, .6)); s = [far(q, d) + .013 for q, d in zip(path, f)]
        for _ in range(14): s = [max(far(q, d) + .012, (s[(i - 1) % n] + s[i % n] * 2 + s[(i + 1) % n]) / 4) for i, (q, d) in enumerate(zip(path, f))]
        c = [q + d * k for q, d, k in zip(path, f, s)]; c = [(c[(i - 1) % n] + c[i % n] * 2 + c[(i + 1) % n]) / 4 for i in range(n + 1)]; o.append(K.tube("chain", "root", "gold", c, .0085, 6))
        L = [0.0]; [L.append(L[-1] + (c[i + 1] - c[i]).length) for i in range(n)]; many = round(L[-1] / .078)
        for m_ in range(many):
            l = L[-1] * (m_ + .5) / many; i = next(k for k in range(n) if L[k + 1] >= l); e = (l - L[i]) / (L[i + 1] - L[i]); d = (c[i + 1] - c[i]).normalized(); q = f[i].lerp(f[i + 1], e); q = (q - d * q.dot(d)).normalized(); M = Matrix((d, -q, d.cross(-q))).transposed().to_4x4(); M.translation = c[i].lerp(c[i + 1], e); o.append(K.plate(f"link_{m_}", "root", "gold", [(-.026, 0), (0, -.022), (.026, 0), (0, .022)], .018, M, bevel=.007))
        k = min(range(n), key=lambda i: c[i].z); o.append(cube("pendant", "root", .058, c[k] + f[k] * .018 + V(0, 0, -.054)))
    return o
