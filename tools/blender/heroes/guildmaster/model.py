"""model.py: the Guildmaster as the game gets him: every part with its bone and its material, his skeleton, and the poses he has to hold.

    build()                 his Parts in the rest pose; the charts stand in shapes.CH
    bones()                 {name: (parent, head, tail)}: the body's own 30, then staff, vault, door, drawers, arms, gold, cloak, coins
    pose("restock", grown=1) {bone: matrix from rest}. grown: 0 to 3, how far the gold on the vault has grown: level 1, 3, 6, 10

He is built in the metres of a man of 1.80 m, on the body of figure.py. What lies or hangs on him as he stands (cloak, fur, chain, vault, coins) is made on
the standing man and then taken back into the rest pose through its own bones, see settle(). At the very end enlarge() makes corners, charts and bones
1.18 times larger, the size the game draws its heroes at (UnitWorldScale.asset, eliteScale): every number the kit reports is in metres as drawn.
"""
import copy, functools, hashlib, json, math, os, re, tempfile
from pathlib import Path
import bpy, bmesh
from mathutils import Matrix, Vector
from kit import mesh, shapes as K
import figure as F, gear
from figure import R, Surface, V, cube, ease, figure, lay, lerp, ring, spline

DRAWN, TAU = 1.18, math.tau
FIST = .55                                                    # how far his right hand is closed: it holds the staff, always
UP = V(0, 0, 1)


# ------------------------------------------------------------------ tools
def thin(P, many, keep=None, how=.003):
    """The Part with about this many triangles, on the same charts, like shapes.lighter. keep(place): 0 to .95, where they should rather stay: eyes, nose, hems."""
    many *= .42 if K.LOD else 1; n = mesh.tris([P]); hem = len(P.f) if P.hem is None else P.hem; key = [(i >= hem, c) for i, c in enumerate(P.ch)]; ids = sorted(set(key))
    me = bpy.data.meshes.new("thin"); me.from_pydata([tuple(v) for v in P.v], [], P.f); [me.materials.append(None) for _ in ids]; me.polygons.foreach_set("material_index", [ids.index(c) for c in key]); me.uv_layers.new(name="u").data.foreach_set("uv", [x for f in P.uv for q in f for x in q])
    ob = bpy.data.objects.new("thin", me); bpy.context.scene.collection.objects.link(ob); names = sorted({b for w in P.weights or [] for b in w}); G = {k: ob.vertex_groups.new(name=k) for k in names}; [G[b].add((i,), x, "REPLACE") for i, w in enumerate(P.weights or []) for b, x in w.items()]
    m = ob.modifiers.new("d", "DECIMATE"); m.ratio = min(1, many / n); m.use_collapse_triangulate = True
    if keep: g = ob.vertex_groups.new(name="free"); [g.add((i,), 1 - min(max(keep(v), 0), .95), "REPLACE") for i, v in enumerate(P.v)]; m.vertex_group = "free"; m.vertex_group_factor = how          # a weight of exactly 0 locks a corner for good
    bpy.context.view_layer.update(); e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh(); uv = q.uv_layers.active.data; Q = K.Part(P.name, P.bone, P.mat, P.dens); Q.smooth, Q.round, Q.rep = P.smooth, P.round, P.rep; Q.v = [v.co.copy() for v in q.vertices]
    if P.weights is not None: Q.weights = [{names[g.group]: g.weight / t for g in v.groups if g.group < len(names)} for v in q.vertices for t in [sum(g.weight for g in v.groups if g.group < len(names)) or 1]]
    fs = sorted((p for p in q.polygons if p.area > 1e-10), key=lambda p: p.material_index); [Q.face(p.vertices, [tuple(uv[l].uv) for l in p.loop_indices], ids[p.material_index][1]) for p in fs]; Q.hem = None if P.hem is None else sum(not ids[p.material_index][0] for p in fs); e.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me); return Q


def without(P, gone):
    """The Part without some of its faces. gone: a set of face numbers, or a test on (middle, outward side) of a face."""
    if callable(gone):
        def look(f): q = [Vector(P.v[k]) for k in f]; n = sum(((q[a] - q[0]).cross(q[a + 1] - q[0]) for a in range(1, len(q) - 1)), Vector()); return sum(q, Vector()) / len(q), n.normalized() if n.length > 1e-12 else UP
        gone = {i for i, f in enumerate(P.f) if gone(*look(f))}
    stay = [i for i in range(len(P.f)) if i not in gone]; used = sorted({k for i in stay for k in P.f[i]}); new = {k: i for i, k in enumerate(used)}; P.hem = None if P.hem is None else sum(i < P.hem for i in stay)
    P.f, P.uv, P.ch = [tuple(new[k] for k in P.f[i]) for i in stay], [P.uv[i] for i in stay], [P.ch[i] for i in stay]; P.v = [P.v[k] for k in used]; P.weights = None if P.weights is None else [P.weights[k] for k in used]; return P


def outer(P, inside=lambda i: False):
    """Cloth made by drape without its inner side, which nobody sees. inside(number of the face) keeps some of it."""
    return without(P, {P.hem + i for i in range(P.hem) if not inside(i)})


def front(P):
    """A plate without its back, for what lies on something else."""
    n = len(P.f[0]); return without(P, {1} | {3 + 3 * i for i in range(n)} if len(P.f) == 2 + 3 * n else {1})


def bare(P, *which):
    """A turned piece without the lids shapes.lathe puts on its open ends: "cap0" at its start, "cap-1" at its end, or both."""
    return without(P, {i for i, c in enumerate(P.ch) if K.CH[c]["tag"] in (which or ("cap0", "cap-1"))})


def buried(P, covers, deep=.012, far=.07):
    """The Part without the faces that lie under `covers` with every corner, in every pose: nobody sees them, and they cannot come through."""
    v, f = [], []
    for q in covers: k = len(v); v += [Vector(x) for x in q.v]; f += [[k + i for i in y] for y in q.f[:q.hem]]
    T = F.BVHTree.FromPolygons(v, f); N = [Vector() for _ in P.v]
    for q in P.f: a = [Vector(P.v[i]) for i in q]; n = sum(((a[i] - a[0]).cross(a[i + 1] - a[0]) for i in range(1, len(a) - 1)), Vector()); [N.__setitem__(i, N[i] + n) for i in q]
    under = [T.ray_cast(Vector(p) - n.normalized() * deep, n.normalized(), far)[0] is not None if n.length > 1e-12 else False for p, n in zip(P.v, N)]; return without(P, {i for i, q in enumerate(P.f) if all(under[k] for k in q)})


def shut(P, on=lambda p: V(0, 0, 0), k=.06):
    """A sleeve whose hem runs down to the arm. body.shell stops it a quarter of the way out, and one would look into the empty sleeve. on(place): how much further
    along the arm the hem ends: so the farthest corner of the robe looks away from him, and the export cannot mistake its inside for its outside."""
    done = set()
    for f in P.f[P.hem:]:
        for o, i in ((f[1], f[2]), (f[0], f[3])):
            if i not in done: done.add(i); a, b = Vector(P.v[o]), Vector(P.v[i]); q = (b - a * .25) / .75; P.v[i] = q + (a - q) * k + on(a)
    return P


def past(P, others, rays=220):
    """The Part without what nobody ever sees behind `others`, which move as it does: the hollow behind his eyes, the root of his beard. No ray from outside
    gets there. What touches a face that is seen stays, so that no gap opens at its edge."""
    v, f = [], []
    for q in others: k = len(v); v += [Vector(x) for x in q.v]; f += [[k + i for i in y] for y in q.f]
    T = F.BVHTree.FromPolygons(v, f); D = [V(math.cos(i * 2.399963) * math.sqrt(1 - z * z), math.sin(i * 2.399963) * math.sqrt(1 - z * z), z) for i in range(rays) for z in [1 - 2 * (i + .5) / rays]]; gone = set()
    for i, q in enumerate(P.f):
        a = [Vector(P.v[k]) for k in q]; m = sum(a, Vector()) / len(a); n = sum(((a[j] - a[0]).cross(a[j + 1] - a[0]) for j in range(1, len(a) - 1)), Vector())
        if n.length > 1e-12 and not any(n.dot(d) > .03 * n.length and T.ray_cast(x + n.normalized() * 2e-4, d)[0] is None for x in (m, *(m.lerp(b, .86) for b in a)) for d in D): gone.add(i)
    near = {tuple(round(x, 5) for x in P.v[k]) for i, q in enumerate(P.f) if i not in gone for k in q}; return without(P, {i for i in gone if not any(tuple(round(x, 5) for x in P.v[k]) in near for k in P.f[i])})


def one_piece(P):
    """The Part without the scraps that hang on it by a corner only: the kit's export guesses for every piece alone which side is out, and at his eyelids it guessed wrong."""
    E, up = {}, list(range(len(P.f))); [E.setdefault(frozenset(e), []).append(i) for i, f in enumerate(P.f) for e in zip(f, f[1:] + f[:1])]
    def root(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    for l in E.values():
        if len(l) == 2: up[root(l[0])] = root(l[1])
    of = [root(i) for i in range(len(P.f))]; main = max(set(of), key=of.count); return without(P, {i for i, r in enumerate(of) if r != main})


def even_rim(P, where, times=14):
    """An open edge that was cut along the body's own faces runs in steps. Here it becomes one line: each of its corners moves toward the middle of its two neighbours."""
    count, nb = {}, {}
    for f in P.f[:P.hem]: [count.__setitem__(frozenset(e), count.get(frozenset(e), 0) + 1) for e in zip(f, f[1:] + f[:1])]
    for e, n in count.items():
        if n == 1: a, b = e; nb.setdefault(a, []).append(b); nb.setdefault(b, []).append(a)
    rim = [i for i, q in nb.items() if len(q) == 2 and where(P.v[i])]
    for _ in range(times): new = {i: Vector(P.v[i]).lerp((Vector(P.v[nb[i][0]]) + Vector(P.v[nb[i][1]])) / 2, .5) for i in rim}; [P.v.__setitem__(i, q) for i, q in new.items()]
    return P


def tuck(P, T, deep=.007):
    """Puts the open edge of hair or beard a little under the skin T, where it grows from. Smoothing had lifted it, and one could look in under it."""
    count = {}; [count.__setitem__(frozenset(e), count.get(frozenset(e), 0) + 1) for f in P.f for e in zip(f, f[1:] + f[:1])]
    for i in {i for e, n in count.items() if n == 1 for i in e}: at, n, *_ = T.find_nearest(P.v[i]); P.v[i] = at - n * deep
    return P


def grows(P, T, many, keep=None, depths=(.004, .003, .002, .005, .006, .001)):
    """Hair or beard, tucked in and thinned: at the first depth at which the export sees which side of the open shell is out."""
    for d in depths:
        q = copy.copy(P); q.v = [Vector(x) for x in P.v]; q = thin(tuck(q, T, d), many, keep)
        if not any(outward(q)): break
    return q


def blade(name, bone, outline, edge, thick, ground, m):
    """A forged blade in XZ. Along the corners `edge` it is ground: there its two sides meet in a line, and `ground` metres further in it has its full thickness."""
    P = K.Part(name, bone, "steel"); x0, z0 = min(x for x, _ in outline), min(z for _, z in outline); w, h = max(x for x, _ in outline) - x0, max(z for _, z in outline) - z0; n = len(outline); inn = K.shrink(outline, ground); sharp = set(edge); t = thick / 2; body = [inn[i] if i in sharp else outline[i] for i in range(n)]; U = lambda q: (q[0] - x0, q[1] - z0); long = [math.dist(outline[i], outline[(i + 1) % n]) for i in range(n)]
    c = K.chart(P, "face", w, h, kind="plate", poly=[U(q) for q in outline], inner=[U(q) for q in body], edge=sorted(sharp)); r = K.chart(P, "rim", sum(long), thick, .8, kind="rim"); P.v = [V(x, y, z) for y in (-t, t) for x, z in body] + [V(x, 0, z) for x, z in outline]
    P.face(range(n), [U(q) for q in body], c); P.face(range(2 * n - 1, n - 1, -1), [U(q) for q in body[::-1]], c); u = 0
    for i in range(n):
        j = (i + 1) % n; a, b = i in sharp, j in sharp
        if a and b: P.face((i, j, 2 * n + j, 2 * n + i), [U(body[i]), U(body[j]), U(outline[j]), U(outline[i])], c); P.face((n + j, n + i, 2 * n + i, 2 * n + j), [U(body[j]), U(body[i]), U(outline[i]), U(outline[j])], c)
        elif a or b: e, d = (i, j) if a else (j, i); P.face((i, j, 2 * n + e), [U(body[i]), U(body[j]), U(outline[e])], c); P.face((n + j, n + i, 2 * n + e), [U(body[j]), U(body[i]), U(outline[e])], c); P.face((d, n + d, 2 * n + e), [(u, 0), (u, thick), (u + long[i], t)], r)
        else: P.face((i, j, n + j, n + i), [(u, 0), (u + long[i], 0), (u + long[i], thick), (u, thick)], r)
        u += long[i]
    P.smooth = 0; P.xf(m); return P


def loop(P): return without(P, {len(P.f) - 2, len(P.f) - 1})  # a bent pipe that closes on itself needs no ends
def disc(P): return without(P, {3 * i + 2 for i in range(len(P.f) // 3)}) if not K.LOD else P                                                                   # a gear that lies on something


def mirror(P, name):
    """The same Part on his other side, in the same paint."""
    q = P.copy(name, P.bone.replace("_L", "_R"), mirror=True); q.hem = P.hem
    if q.weights: q.weights = [{b.replace("_L", "_R"): w for b, w in x.items()} for x in q.weights]
    return q


def same(P, first):
    """P wears the paint of `first`, which has the same shape. Right after it is made."""
    n = max(P.ch) - min(P.ch) + 1; a, b = min(P.ch), min(first.ch); del K.CH[-n:]; P.ch = [c - a + b for c in P.ch]; P.rep = False; return P


SIDES = dict(right=(0, -1), left=(0, 1), front=(1, -1), back=(1, 1), under=(2, -1), top=(2, 1))                                                                  # his right is -X, his front is -Y
CORNER = dict(right="up", back="up", top="up", left="down", front="down", under="down")                                                                          # a cube on one corner: three sides look up, three look down


def crate(name, bone, mat, w, d, h, m=None, e=.012, sides=None, dens=1.0, mid=False, low=()):
    """A box with broken edges, x from -w/2 to w/2, y from -d/2 to d/2, z from 0 to h (mid: from -h/2). sides {"front": "a", "back": "b"} names the chart each
    side wears; what is not named is not built. A broken edge lies on the margin of its first side's chart. low: charts of which little is seen."""
    P = K.Part(name, bone, mat, dens); P.smooth = 0; half = (w / 2, d / 2, h / 2); sides = sides or {s: "face" for s in SIDES}; lift = 0 if mid else h / 2; charts, v = {}, {}
    size = lambda a: ((d, h), (w, h), (w, d))[a]; margin = 0 if K.LOD else e; flip = lambda a, g: {(0, -1): -1, (1, 1): -1}.get((a, g), 1)
    def uv(a, g, p): i, j = ((1, 2), (0, 2), (0, 1))[a]; s = size(a); return (p[i] * flip(a, g) + s[0] / 2, p[j] + s[1] / 2)
    def at(p):
        k = tuple(round(x, 6) for x in p)
        if k not in v: v[k] = len(P.v); P.v.append(Vector((p[0], p[1], p[2] + lift)))
        return v[k]
    def corner(a, sg): return tuple(sg[i] * (half[i] if i == a else half[i] - margin) for i in range(3))
    for n, t in sides.items():
        a, _ = SIDES[n]
        if t not in charts: charts[t] = K.chart(P, t, *size(a), .4 if t in low else 1, kind="crate", e=e)
    def add(q, a, g, out):
        c = [Vector(x) for x in q]; q = q if (c[1] - c[0]).cross(c[2] - c[0]).dot(Vector(out)) > 0 else q[::-1]; name_ = next(n for n, s in SIDES.items() if s == (a, g)); P.face([at(x) for x in q], [uv(a, g, x) for x in q], charts[sides[name_]])
    for n in sides: a, g = SIDES[n]; i, j = [k for k in range(3) if k != a]; add([corner(a, tuple(g if k == a else x if k == i else y for k in range(3))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], a, g, [g if k == a else 0 for k in range(3)])
    built = {SIDES[n] for n in sides} if margin else set()
    for a in range(3):
        for b in range(a + 1, 3):
            c = 3 - a - b
            for g in (-1, 1):
                for k in (-1, 1):
                    own = next((s for s in ((b, k), (a, g)) if s in built), None)
                    if own is None or not ((a, g) in built and (b, k) in built): continue
                    p = lambda x, first: corner(a if first else b, tuple(g if i == a else k if i == b else x for i in range(3))); add([p(-1, 1), p(1, 1), p(1, 0), p(-1, 0)], *own, [g if i == a else k if i == b else 0 for i in range(3)])
    for x in (-1, 1):
        for y in (-1, 1):
            for z in (-1, 1):
                if (0, x) in built and (1, y) in built and (2, z) in built: add([corner(a, (x, y, z)) for a in range(3)], 2, z, (x, y, z))
    if m is not None: P.xf(m)
    return P


def standing_on_a_corner(turn): return K.rot("Z", turn) @ K.rot("X", 35.264) @ K.rot("Y", 45)
def die(name, bone, side, at, turn=0, mat="gold", bev=.10, dens=1.0, real=None):
    """The sign of his sect: a cube on one corner. real: its true side, if it is to wear the paint of a cube of another size."""
    return crate(name, bone, mat, side, side, side, K.tr(*at) @ standing_on_a_corner(turn) @ Matrix.Scale((real or side) / side, 4), side * bev, CORNER, dens, True)


def blend(D, w): return sum((D[b] * x for b, x in w.items()), Matrix(((0,) * 4,) * 4))


def settle(P, D):
    """A Part made on him as he stands, taken back into the rest pose through the bones it hangs on."""
    if P.weights is None: M = D[P.bone].inverted(); P.v = [M @ Vector(v) for v in P.v]
    else: P.v = [blend(D, w).inverted() @ Vector(v) for v, w in zip(P.v, P.weights)]
    return P


def few(w, n=4): t = sorted(((b, x) for b, x in w.items() if x > .01), key=lambda q: -q[1])[:n]; s = sum(x for _, x in t); return {b: x / s for b, x in t}


# ------------------------------------------------------------------ the poses
G = gear; OVER = 1.185                                        # how far his fist is from the staff's foot when he leans on it
HIP = ((.286, -.113, 1.040), (-.732, -.615, -.281), (-.186, .179, -.905), (.965, .434, .058))                                                                             # his left hand rests on his belt
RUN = dict(R=(-.105, .400, .165, -8, 42), L=(.105, -.330, .110, 10, -14))
WORK = {
    "hero": dict(right=((-.53, -.36, 1.19), (.02, -.04, 1), (-.55, .55, -.60))),
    "coin throw": dict(right=((-.52, -.26, 1.19), (-.02, -.06, 1), (-.60, .55, -.55)), left=((.596, -.238, 1.437), (.828, -.529, .162), (.082, -.199, .970), (.214, .530, -.799)), look=28, twist=6, reach_=4, nod=5, lean=3, open=.85, coins=1,
                       cloak={"cloak_A": (.011, .062, .072, 2, -23, 13), "cloak_F": (.018, -.035, .038, 17, 0, 19), "cloak_L1": (.012, .006, -.058, 18, 4, 11), "cloak_L2": (-.154, .001, -.045, -2, -3, 7), "cloak_B1": (-.019, -.024, -.033, -1, -12, 6), "cloak_B2": (-.001, -.027, .030, -5, 5, 2)}),
    "restock": dict(right=((-.67, -.22, 1.19), (-.02, -.05, 1), (-.80, .30, -.50)), vault=(1, 0, 1), shrug=4),
    "seize": dict(right=((-.48, -.52, 1.38), (-.10, -.52, .85), (-.80, .30, -.50)), grip=.62, vault=(0, 1, 0), shrug=14),
    "raise": dict(right=((-.50, -.22, 1.55), (-.42, .55, .72), (-.62, .45, -.60)), grip=.40, shrug=16),
    "strike": dict(right=((-.35, -.42, 1.07), (.10, -.93, .36), (-.80, .25, -.40)), grip=.40),
    "run": dict(right=((-.53, -.05, 1.00), (-.10, -.97, .20), (-.85, .45, .05)), left=((.322, -.121, 1.026), (-.698, -.647, -.296), (-.404, .247, -.813), (.943, .473, .101)), grip=.70, lean=6, feet=RUN, move=(.03, -.02, -.030), wind=.45)}


@functools.lru_cache
def _hand(): F.RIGHT[0] = FIST; return F.grip(FIST)            # the first time it measures on a hand of its own, whose charts must not stay: build() asks before it starts


def body(name):
    """His body in a pose, in the metres of the 1.80 m man, and where the staff's axis runs."""
    F.RIGHT[0] = FIST; w = WORK[name]; how = {k: w[k] for k in ("look", "lean", "shrug", "feet", "move", "twist", "reach_", "nod") if k in w}; BN, D = F.stand(right=w["right"], left=w.get("left", HIP), **how)
    if w.get("open"):                                         # the fingers of his left hand open: they were closed by .42 when the body was made
        ax = Vector(figure().grip["L"][1])
        for b, a in (("fing1_L", 62), ("fing2_L", 100)): mesh.turned(BN, D, b, D[b].to_3x3() @ Matrix.Rotation(math.radians(-a * .42 * w["open"]), 3, ax))
    return BN, D


@functools.lru_cache
def stance(): return body("hero")


# The eight smaller cubes: place and size in sizes of the first one, and how far each is turned. Phase 1 had them at every angle: corners came out of the next
# cube by a crumb, and the edge of the first one cut others in half, sign and all. Now three of them stand parallel to it, like crystals that grow on one another,
# with every side either well outside or well inside of it, and no corner comes out by less than 5 cm at any level
BUDS = ((-.346, .050, .411, .597), (-.261, .034, .899, .467), (.559, .043, -.089, .500), (.204, -.565, -.003, .440), (.300, .500, -.130, .440), (-.835, .173, .509, .421), (-.618, .117, 1.102, .347), (.600, .025, .394, .324))
TURNS = (20, 23.4, 0, 20, 20, 20, 64.9, 39.9, 80.6)


def place(): return K.tr(*G.FOOT) @ K.rot("X", G.LEAN)        # where the vault stands as he stands: x to his left, y away from him, z up


def swell(t):
    """The gold at stage t: [(place, side)] of the first cube and of the eight that grow out of it, as he stands."""
    i = min(int(t), 2); f = t - i; s = lerp(G.STAGES[i][0], G.STAGES[i + 1][0], f); n = lerp(G.STAGES[i][1], G.STAGES[i + 1][1], f); c = place() @ V(0, G.DEEP / 2, G.HIGH + .020 + s * .82); return [(c, s)] + [(c + V(x, y, z) * s, s * q * min(max(n - k, 0), 1)) for k, (x, y, z, q) in enumerate(BUDS)]


HANG = {"cloak_F": ("cloak_A", 66, 1.200), "cloak_L1": ("cloak_A", 96, 1.160), "cloak_L2": ("cloak_L1", 104, .800), "cloak_B1": ("chest", 150, 1.000), "cloak_B2": ("cloak_B1", 150, .690), "cloak_C1": ("chest", 214, 1.000), "cloak_C2": ("cloak_C1", 214, .690)}                     # what the cloak hangs on: its parent, the side it is on (0 his front, 90 his left), its height. cloak_A goes along with his left upper arm but does not roll with it, cloak_F is the front edge


def rest_of_him(D, name, grown=3, apart=False, whole=False):
    """The bones that are not his body: the staff in his fist, the vault and what opens in it, the gold, the cloak, the coins. apart: for the painter, who
    has to see the first cube without the others and the door without the gold behind it. whole: nothing is shrunk, to build from."""
    w = WORK[name]; _, D0 = stance(); C0 = D0["chest"].inverted(); C = D["chest"] @ C0; m, ax, _ = _hand(); on = lambda Q: C @ Q @ D0["chest"]; F0 = place(); drawers, door, arms = w.get("vault", (0, 0, 0)); ax = ax if ax.z > 0 else -ax
    D["staff"] = G.upright(D["hand_R"] @ m, w["right"][1]) @ K.tr(0, 0, OVER - w.get("grip", OVER)) @ G.upright(m, ax).inverted(); D["vault"] = D["chest"].copy()
    H = F0 @ K.tr(0, G.DEEP, G.HIGH * .455) @ K.rot("X", -90) @ K.tr(-.292, 0, .052); D["door"] = on(H @ K.rot("Y", -165 * door) @ H.inverted()); X, Z = F0.to_3x3() @ V(1, 0, 0), F0.to_3x3() @ UP
    for j in range(3): D[f"drawer{j}"] = on(Matrix.Translation(X * -.250 * min(max(drawers * 1.5 - .25 * j, 0), 1))); D[f"arm{j}"] = on(Matrix.Translation(Z * arms * (.30, .16, .23)[j]))
    for k, ((p, s), (q, s3)) in enumerate(zip(swell(grown), swell(3))): D[f"gold{k}"] = on(Matrix.Translation(p + (V(0, 0, 6) if apart and k else V(0, 0, 0))) @ Matrix.Scale(max(s / s3, 1e-4), 4) @ Matrix.Translation(-q))
    # cloth hangs: it goes where its bone goes, but it does not lean with him
    yaw = lambda M: math.atan2(M[1][0], M[0][0]); turn = yaw(D["chest"].to_3x3()) - yaw(D0["chest"].to_3x3()); R0 = D0["chest"].to_3x3(); wind = w.get("wind", 0); B = bones_()
    def aside(b, p): x, y, z, *q = w.get("cloak", {}).get(b, (0,) * 6); return Matrix.Translation(p + V(x, y, z)) @ Matrix.Rotation(math.radians(q[0]), 4, "Z") @ Matrix.Rotation(math.radians(q[1]), 4, "Y") @ Matrix.Rotation(math.radians(q[2]), 4, "X") @ Matrix.Translation(-p)          # drawn aside in this pose: metres, then degrees
    arm = lambda E: (E["upperarm_L"].to_3x3() @ (Vector(B["upperarm_L"][2]) - Vector(B["upperarm_L"][1]))).normalized(); Q = Matrix.Rotation(turn, 3, "Z"); h = Vector(B["cloak_A"][1]); p = D["upperarm_L"] @ h; D["cloak_A"] = aside("cloak_A", p) @ Matrix.Translation(p) @ ((Q @ arm(D0)).rotation_difference(arm(D)).to_matrix() @ Q @ D0["upperarm_L"].to_3x3()).to_4x4() @ Matrix.Translation(-h)
    for b, (up, a, _) in HANG.items(): h = Vector(B[b][1]); p = D[up] @ h; aw = Matrix.Rotation(math.radians(wind * (16 if b.endswith("1") else 34)), 3, "X"); T = Matrix.Rotation(turn, 3, "Z") @ aw @ R0; D[b] = aside(b, p) @ Matrix.Translation(p) @ T.to_4x4() @ Matrix.Translation(-h)
    for b in ("coins1", "coins2"): h = Vector(B[b][1]); T = Matrix.Rotation(turn * .4, 3, "Z") @ D0["hips"].to_3x3(); D[b] = Matrix.Translation(D[B[b][0]] @ h) @ T.to_4x4() @ Matrix.Translation(-h)
    h = Vector(B["palm"][1]); D["palm"] = D["hand_L"] @ Matrix.Translation(h) @ Matrix.Scale(1 if whole else max(w.get("coins", 0), 1e-4), 4) @ Matrix.Translation(-h)
    p = H @ V(.292, 0, -.052); D["hoard"] = on(Matrix.Translation(p + (V(0, 0, 9) if apart else V(0, 0, 0))) @ Matrix.Scale(1 if apart or whole else max(ease(.04, .40, door), 1e-4), 4) @ Matrix.Translation(-p)); return D


@functools.lru_cache
def _pose(name, grown):
    if name == "rest": D = {b: Matrix() for b in bones_()}
    else: what = "hero" if name == "bake" else name; _, D = body(what); D = rest_of_him(D, what, grown, name == "bake")
    S, T = Matrix.Scale(DRAWN, 4), Matrix.Scale(1 / DRAWN, 4); return {b: S @ M @ T for b, M in D.items()}


def pose(name="hero", grown=3): return {b: M.copy() for b, M in _pose(name, grown).items()}


# ------------------------------------------------------------------ the skeleton
@functools.lru_cache
def bones_():
    """In the metres of the 1.80 m man, in the rest pose."""
    F.RIGHT[0] = FIST; B = dict(figure().bones()); _, D = stance(); F0 = place(); back = lambda b, p: D[b].inverted() @ Vector(p); m, ax, _ = _hand(); ax = ax if ax.z > 0 else -ax; B["staff"] = ("hand_R", m, m + ax * .3)
    ch = lambda a, z: back("chest", F0 @ V(*a)) if z is None else back("chest", F0 @ V(*a) + V(0, 0, z)); y, h = G.DEEP, G.HIGH
    B["vault"] = ("chest", ch((0, 0, 0), None), ch((0, 0, .4), None)); B["door"] = ("vault", ch((-.292, y + .052, h * .455), None), ch((-.292, y + .052, h * .455 + .2), None))
    for j in range(3): B[f"drawer{j}"] = ("vault", ch((-G.WIDE / 2, y / 2, .20 + .215 * j), None), ch((-G.WIDE / 2 - .15, y / 2, .20 + .215 * j), None)); B[f"arm{j}"] = ("vault", ch((G.WIDE / 2 + .108 + (.022, -.022, 0)[j], y * .40 + (.018, .022, -.035)[j], .50), None), ch((G.WIDE / 2 + .108 + (.022, -.022, 0)[j], y * .40 + (.018, .022, -.035)[j], .80), None))
    B["hoard"] = ("vault", ch((0, y, h * .455), None), ch((0, y + .1, h * .455), None))
    for k, (p, s) in enumerate(swell(3)): B[f"gold{k}"] = ("vault", back("chest", p), back("chest", p + UP * s * .5))
    side = lambda a, z, r: V(math.sin(math.radians(a)) * r - .01, -math.cos(math.radians(a)) * r * .9, z); low = {"cloak_F": 1.060, "cloak_L1": .800, "cloak_L2": .440, "cloak_B1": .690, "cloak_B2": .380, "cloak_C1": .690, "cloak_C2": .380}
    B["cloak_A"] = ("clavicle_L", Vector(B["upperarm_L"][1]), Vector(B["upperarm_L"][2]))
    for b, (up, a, z) in HANG.items(): own = "upperarm_L" if b in ("cloak_L1", "cloak_F") else "chest"; r = .36 if "_L" in b else .30 if "_F" in b else .24; B[b] = (up, back(own, side(a, z, r)), back(own, side(a, low[b], r)))
    # what hangs below cloak_L1 has to be found from where that bone stands: its own turn as he stands is the chest's
    T = Matrix.Translation(D["upperarm_L"] @ B["cloak_L1"][1]) @ D["chest"].to_3x3().to_4x4() @ Matrix.Translation(-B["cloak_L1"][1]); B["cloak_L1"] = (B["cloak_L1"][0], B["cloak_L1"][1], T.inverted() @ side(96, .800, .36)); B["cloak_L2"] = ("cloak_L1", T.inverted() @ side(104, .800, .36), T.inverted() @ side(104, .440, .38))
    B["cloak_F"] = ("cloak_A", Vector(B["forearm_L"][1]), Vector(B["forearm_L"][2])); p = STRINGS; B["coins1"] = ("hips", back("hips", p(0)), back("hips", p(.5))); B["coins2"] = ("coins1", back("hips", p(.5)), back("hips", p(1))); J = lambda n: Vector(figure().joint[f"{n}.L____head"]); f_, q_ = F.palm("L"); k = (J("finger3-1") * .55 + J("wrist") * .45); B["palm"] = ("hand_L", k + q_ * .030, k + q_ * .060); return B


def STRINGS(t): a = math.radians(27); r = lerp(.232, .262, t); return V(math.sin(a) * r, -math.cos(a) * r - .034, lerp(1.050, .800, t))                       # where his coins hang as he stands: from the cord, before the left hand


def bones(): return {b: (p, Vector(h) * DRAWN, Vector(t) * DRAWN) for b, (p, h, t) in bones_().items()}


# ------------------------------------------------------------------ the man
BEARD_UP = [(-.165, 1.612), (-.140, 1.617), (-.105, 1.612), (-.080, 1.634), (-.062, 1.672), (-.052, 1.700)]
BEARD_LOW = [(-.150, 1.540), (-.100, 1.548), (-.060, 1.580), (-.035, 1.640)]
HAIR = [(-.150, 1.757), (-.120, 1.750), (-.085, 1.722), (-.056, 1.690), (-.030, 1.700), (.010, 1.695), (.026, 1.600), (.050, 1.590)]


def in_beard(p):
    """How far inside the beard a place on his face is, in metres. The lower lip stays free."""
    top = K.keys(BEARD_UP, p.y); top = lerp(1.5985, top, ease(.017, .032, abs(p.x))) if p.y < -.125 else top; return min(top - p.z, p.z - K.keys(BEARD_LOW, p.y), -.050 - p.y, .0765 - abs(p.x))


def in_hair(p): return p.z - K.keys(HAIR, p.y)


def head():
    b = figure(); o = []; collar = lambda y: K.keys([(-.12, 1.508), (-.06, 1.530), (.0, 1.560), (.03, 1.578)], y) - .022
    covered = lambda p: in_beard(p) > .024 or min(in_hair(p + V(0, d, 0)) for d in (-.016, 0, .016)) > lerp(.034, .055, ease(-.01, .02, p.y))
    face = b.skin("face", ("head", "neck"), keep=lambda p: p.z > collar(p.y) and not covered(p), dens=2.1); T = Surface(b.skin("t", ("head", "neck"))).T; del K.CH[-sum(c["part"] == "t" for c in K.CH):]
    rays = [V(math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)) for e in (-.9, -.3, .3, .9) for a in [TAU * i / 10 for i in range(10)]]; without(face, lambda c, n: all(T.ray_cast(c + n * .002 + d * .0005, d, 1)[0] is not None for d in rays if d.dot(n) > .05))                    # the inside of his mouth and of his eyes
    one_piece(face); eye = lambda p: ease(.040, .022, math.hypot(abs(p.x) - .032, (p.z - 1.686) * 1.3)) if p.y < -.10 else 0; nose = lambda p: ease(.034, .018, math.hypot(p.x, (p.z - 1.650) * .8)) if p.y < -.12 else 0
    o.append(thin(face, 1240, lambda p: .9 * max(eye(p), nose(p), .35 * (abs(p.x) > .074 and p.z > 1.62))))
    beard = b.shell("beard", ("head", "neck"), "hair", lambda p: lerp(-.006, .009 + .008 * ease(1.600, 1.560, p.z), ease(0, .014, in_beard(p))), keep=lambda p: in_beard(p) > -.010, hem=False, soft=2, dens=1.6,
                    shape=lambda p: V(p.x * lerp(1, .74, ease(1.590, 1.535, p.z) * ease(-.080, -.140, p.y)), p.y, p.z) + V(0, -.008, -.024) * ease(1.592, 1.550, p.z) * ease(-.105, -.145, p.y)); o.append(grows(beard, T, 300))
    hair = b.shell("hair", ("head", "neck"), "hair", lambda p: lerp(-.008, .014 + .006 * ease(-.10, .02, p.y), ease(0, lerp(.016, .009, ease(-.02, .02, p.y)), in_hair(p))), keep=lambda p: in_hair(p) > -.012, hem=False, soft=3, dens=1.4); o.append(grows(hair, T, 260, lambda p: .6 * (abs(in_hair(p)) < .014), (.007, .005, .004, .003, .002)))
    M = K.tr(0, .034, 1.812) @ K.rot("X", -38); o.append(K.lathe("knot", "head", "hair", [(0, -.036), (.026, -.030), (.037, -.008), (.036, .012), (.022, .030), (0, .036)], 10, m=M @ Matrix.Diagonal((1, 1.12, 1, 1)))); o.append(bare(K.lathe("knotring", "head", "gold", [(.026, -.010), (.031, -.003), (.031, .005), (.025, .010)], 8, m=K.tr(0, .016, 1.794) @ K.rot("X", -38))))
    for g, S in ((1, "L"), (-1, "R")):
        if g > 0:
            o.append(K.tube("moustache_L", "head", "hair", spline([(.001, -.1625, 1.6265), (.012, -.1610, 1.6235), (.024, -.1545, 1.6150), (.034, -.1460, 1.6030), (.043, -.1390, 1.5960)], 6), .0085, 6, taper=[(0, .80), (.35, 1.05), (.75, .62), (1, .14)]))
            o.append(K.lathe("eye_L", "head", "ivory", [(0, .0165), (.0030, .0162), (.0068, .0150), (.0148, .0080)], 10, m=K.tr(.031, -.129, 1.685) @ K.rot("X", 90), dens=2.5))
        else: o += [mirror(p, p.name.replace("_L", "_R")) for p in o if p.name in ("moustache_L", "eye_L")]
    # ---- his wreath: a band, and on it two rows of laurel that run to his brow. Every leaf has a fold down its middle
    W = K.tr(0, -.047, 1.748) @ K.rot("X", -10); rim = lambda d, r=0, z=0: W @ V(math.sin(d) * (.084 + r), -math.cos(d) * (.113 + r), z); T3 = W.to_3x3(); band = K.tube("wreath", "head", "gold", [rim(math.radians(30 + 300 * i / 16)) for i in range(17)], .0065, 4); c = W @ V(0, 0, 0); o.append(without(band, lambda p, n: n.dot((p - c).normalized()) < -.30)); first = None
    for g in (-1, 1):
        for i in range(17):
            up = i % 2 == 0; d = math.radians(31 + 8.6 * i) * g; t = T3 @ V(-math.cos(d) * .084 * g, -math.sin(d) * .113 * g, 0).normalized(); n = T3 @ V(math.sin(d) / .084, -math.cos(d) / .113, 0).normalized(); q = (t * .84 + T3 @ UP * (.46 if up else -.16) + n * (.24 if up else .30)).normalized(); y = (n - q * q.dot(n)).normalized()
            M = Matrix((q, y, q.cross(y))).transposed().to_4x4(); M.translation = rim(d, .003, .004 if up else -.003); p = laurel(f"leaf_{'L' if g > 0 else 'R'}{i}", M, .064 if up else .056); first = same(p, first) and first if first else p; o.append(p)
    own = [p for p in o if not p.name.startswith(("wreath", "leaf"))]; [past(p, own) for p in o if p.name in ("face", "beard", "hair")]; return o


def laurel(name, M, l, w=.031, h=.007):
    """A leaf along x of M that looks along y. Closed, six triangles. All leaves wear the paint of the first one."""
    P = K.Part(name, "head", "gold", 1.6); c = K.chart(P, "face", .064, w, kind="plate", poly=[(0, w / 2), (.026, 0), (.064, w / 2), (.026, w)]); x = l * .40; P.v = [V(0, 0, 0), V(x, -h * .4, -w / 2), V(l, h * .2, 0), V(x, -h * .4, w / 2), V(x * 1.05, h, 0)]; uv = [(0, w / 2), (.026, 0), (.064, w / 2), (.026, w), (.0275, w / 2)]
    for f in ((0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0), (0, 1, 2), (0, 2, 3)): P.face(f, [uv[i] for i in f], c)
    P.smooth = 0; P.xf(M); return P


def robe_(sleeves=False):
    """His robe as one piece, dense. sleeves: with the wide sleeves, the right one to the bracer, the left one over half the forearm."""
    b = figure(); J = {S: [Vector(b.joint[f"{n}.{S}____head"]) for n in ("upperarm01", "lowerarm01", "wrist")] for S in "LR"}; body_ = lambda p: .026 + .012 * ease(1.20, 1.36, p.z)
    def on_arm(p): h, e, w = J["L" if p.x > 0 else "R"]; q = (p - h).dot(e - h) / (e - h).length_squared; t = (p - e).dot(w - e) / (w - e).length_squared; return q, t, min((p - h.lerp(e, min(max(q, 0), 1))).length, (p - e.lerp(w, min(max(t, 0), 1))).length), .62 if p.x > 0 else .30
    def off(p): q, t, d, end = on_arm(p); return lerp(body_(p), .028 + .026 * ease(.10, .55, q) + .036 * ease(-.25, end, t), ease(.02, .30, q) * ease(.125, .085, d))
    def keep(p): q, t, d, end = on_arm(p); return t < end if t > 0 and d < .10 and q > .5 else .95 < p.z < 1.525
    return shut(b.shell("robe", ("chest", "spine", "hips", "clavicle", "upperarm", "forearm"), "cloth", off, keep=keep, soft=6, dens=.75), lambda p: (J["L" if p.x > 0 else "R"][2] - J["L" if p.x > 0 else "R"][1]).normalized() * .016) if sleeves else b.shell("robe", ("chest", "spine", "hips", "clavicle", "upperarm"), "cloth", body_, keep=lambda p: .95 < p.z < 1.525, soft=6)


@functools.lru_cache
def waist(): n = len(K.CH); T = Surface(robe_()); del K.CH[n:]; return T
def girdle(a, out=.038): return (waist().round(1.068, a) or .16) + out                       # how far the outside of his golden cord is from his axis, all round, plus more


def clothes():
    """Everything he wears but what is hung on him as he stands."""
    b = figure(); o = []; add = lambda *p: o.extend(p); J = lambda n, e="head": Vector(b.joint[f"{n}____{e}"])
    for S in "LR": e, w = J(f"lowerarm01.{S}"), J(f"wrist.{S}"); far = lambda p, e=e, w=w: (p - e).dot(w - e) / (w - e).length_squared; add(thin(b.skin(f"hand_{S}", (f"hand_{S}", f"forearm_{S}"), keep=lambda p: far(p) > .86, dens=1.5), 520))
    # ---- his left leg, and the right one as its mirror: trousers where they show, a tall boot, a greave before the shin
    k, to, kn = J("foot.L"), J("toe2-3.L", "tail"), J("lowerleg01.L"); f = V(to.x - k.x, to.y - k.y, 0).normalized(); side = V(-f.y, f.x, 0); at = lambda t: kn.lerp(k, t); leg = []; ahead = lambda p: math.degrees(math.atan2(abs((p - at((kn.z - p.z) / (kn.z - k.z))).dot(side)), (p - at((kn.z - p.z) / (kn.z - k.z))).dot(f)))
    leg.append(thin(b.shell("trousers_L", ("thigh_L", "shin_L", "hips"), "linen", lambda p: .018 + .014 * ease(.50, .62, p.z), keep=lambda p: .42 < p.z < .86 and p.x > -.004, soft=4), 140)); boot = b.shell("boot_L", ("shin_L", "foot_L"), "leather", lambda p: .022 + .012 * ease(.10, .30, p.z), keep=lambda p: .080 < p.z < .49, soft=8); B = Surface(boot)
    leg.append(thin(without(boot, lambda c, n: ahead(c) < 46 and .16 < c.z < .36), 190, lambda p: .7 * (p.z > .470)))
    def greave(u, v):                                         # as wide as the boot under it; over the boot's rim it goes on as wide as the rim, and flares a little
        t = lerp(.02, .90, v); a = math.radians(lerp(-74, 74, u)); d = f * math.cos(a) + side * math.sin(a); c = at(max(t, .155)); wide = max((B.cast(c + UP * z + d * .06, d)[0] - c).dot(d) for z in (-.009, 0, .009)); return at(t) + d * (wide + .012 + .012 * math.cos(a) ** 3 + .010 * ease(.14, 0, v)) + V(0, 0, .040 * ease(.30, 0, v) * math.cos(a * 1.1) - .014 * math.sin(a) ** 2 * v)
    q = K.drape("greave_L", "brass", greave, 8, 5, .010); q.weights = [{"shin_L": 1.0}] * len(q.v); leg.append(outer(q, lambda i: not K.LOD and (i < 8 or i % 8 in (0, 7)))); heel = V(k.x, k.y, 0) - f * .098; flat = [(.92, 0), (1, .30), (.84, .70), (.42, 1), (-.42, 1), (-.84, .70), (-1, .30), (-.92, 0)]
    leg.append(K.loft("bootfoot_L", "foot_L", "leather", .345, [(0, .030), (.06, .043), (.20, .050), (.40, .047), (.66, .060), (.86, .052), (.96, .034), (1, .016)], [(0, .080), (.10, .125), (.30, .135), (.42, .100), (.58, .072), (.84, .052), (.96, .036), (1, .020)], sect=flat, ts=[0, .08, .26, .40, .54, .70, .86, .96, 1], m=K.frame(tuple(heel + V(0, 0, .024)), tuple(heel + f * .345 + V(0, 0, .024)), tuple(side))))
    leg.append(K.loft("instep_L", "foot_L", "brass", .130, [(0, .030), (.5, .040), (1, .024)], .012, sect=K.ARCH, n=3, bow=.010, caps=False, m=K.frame(tuple(heel + f * .140 + V(0, 0, .128)), tuple(heel + f * .262 + V(0, 0, .076)), tuple(side))))
    leg.append(K.loft("sole_L", "foot_L", "wood", .357, [(0, .034), (.06, .047), (.20, .053), (.40, .050), (.66, .064), (.86, .056), (.96, .038), (1, .019)], .013, sect=[(1, -1), (1, 1), (-1, 1), (-1, -1)], ts=[0, .06, .20, .40, .66, .86, .96, 1], m=K.frame(tuple(heel - f * .006 + V(0, 0, .013)), tuple(heel + f * .351 + V(0, 0, .013)), tuple(side)))); add(*leg, *(mirror(p, p.name[:-1] + "R") for p in leg))
    # ---- the robe: crossed over his chest, tied with a broad sash, pleated below it down to the knee
    add(thin(F.grown("neckband", ("neck", "chest", "clavicle"), "ivory", lambda p: min(K.keys([(-.12, 1.508), (-.06, 1.530), (.0, 1.560), (.03, 1.578)], p.y) - p.z, p.z - 1.43, .125 - abs(p.x)), .013, soft=2), 130))
    robe = even_rim(robe_(True), lambda p: p.z > 1.40); T = waist(); lies = [o[-1]]; e, w = J("lowerarm01.L"), J("wrist.L"); t = lambda p: (p - e).dot(w - e) / (w - e).length_squared
    add(thin(b.shell("under_L", ("forearm_L", "hand_L"), "linen", lambda p: .014 + .006 * ease(.75, .95, t(p)), keep=lambda p: .12 < t(p) < .985, soft=4), 130))
    e, w = J("lowerarm01.R"), J("wrist.R"); at = lambda k: e.lerp(w, k); add(bare(ring("under_R", "forearm_R", "linen", at(.06), at(.36), [(.044, 0), (.050, 1.0)], 7)))          # the arm between sleeve and bracer
    add(bare(ring("bracer", "forearm_R", "brass", at(.27), at(.96), [(.066, 0), (.069, .13), (.069, .19), (.062, .23), (.061, .52), (.067, .56), (.067, .64), (.057, .69), (.056, .92), (.061, .96), (.050, 1.0), (.032, .965)], 12), "cap-1")); add(bare(K.cyl("dial", "forearm_R", "gold", .030, .026, 10, m=K.along(at(.62) + V(-.030, -.012, .050), at(.62) + V(-.045, -.018, .100)), bev=.006), "cap0"))
    for n, g, off in (("under", -1, .004), ("over", 1, .015)):
        i = [(0, .062, 1.568), (.052, .030, 1.556), (.066, -.040, 1.530), (.046, -.125, 1.462), (-.010, -.165, 1.350), (-.070, -.160, 1.200), (-.115, -.150, 1.020)]; u_ = [(0, .110, 1.520), (.098, .060, 1.510), (.128, -.050, 1.480), (.108, -.140, 1.410), (.040, -.170, 1.280), (-.012, -.165, 1.140), (-.055, -.160, 1.000)]; d = [(0, 1, .9), (.5, .6, 1), (.4, -.4, 1), (.2, -1, .5), (0, -1, .1), (-.1, -1, 0), (-.2, -1, 0)]
        m = lambda P: [(x * g, y, z_) for x, y, z_ in P]; q = outer(lay(f"lapel_{n}", "ivory" if n == "over" else "linen", m(i), m(u_), m(d), 14, 2, T, off, .005, stand=lambda u, v: ease(.34, .10, u) * (1 - v), thick=.012)); add(q); lies.append(q)
    def leg_(u, v): a = math.sin(TAU * u) * .5 + .5; k_ = .84 * v; return {"hips": 1 - k_, "thigh_L": k_ * a, "thigh_R": k_ * (1 - a)}
    round_ = [T.round(1.03, TAU * i / 48) or .16 for i in range(48)]; round_ = [sum(round_[(i + d) % 48] for d in (-2, -1, 0, 1, 2)) / 5 for i in range(48)]
    def hip(a): x = a / TAU * 48; i = int(x); return lerp(round_[i % 48], round_[(i + 1) % 48], x - i)
    def skirt(u, v): a = TAU * u; fold = abs((u * 22) % 1 - .5) * 2 - .5; r = lerp(hip(a) + .004, 1 / math.sqrt((math.sin(a) / .318) ** 2 + (math.cos(a) / .292) ** 2), v ** .85) + fold * lerp(.006, .042, v); return (math.sin(a) * r, -math.cos(a) * r - .034 + .022 * v, 1.020 - .475 * v)
    q = K.drape("skirt", "linen", skirt, 44, 4, .010, ring=True, weigh=leg_); q.smooth = 25; add(outer(q)); A = B_ = None
    for i in range(11):                                       # strips over it, a Roman's and a samurai's at once: leather, tipped with brass
        a = math.radians(-60 + 24 * i); r = hip(a % TAU) + .024; c = V(math.sin(a) * r, -math.cos(a) * r - .034, 1.010); n = V(math.sin(a), -math.cos(a), 0); s = V(math.cos(a), math.sin(a), 0); dn = (V(0, 0, -1) + n * .34).normalized(); M = Matrix((s, -(s.cross(-dn)), -dn)).transposed().to_4x4(); M.translation = c; ws = leg_((a % TAU) / TAU, .40)
        q = front(K.plate(f"strip_{i}", "hips", "leather", [(-.050, 0), (.050, 0), (.056, -.225), (0, -.250), (-.056, -.225)], .012, M)); A = same(q, A) and A if A else q; p = front(K.plate(f"striptip_{i}", "hips", "brass", [(-.056, -.178), (.056, -.178), (.058, -.232), (0, -.262), (-.058, -.232)], .020, M, bevel=.005)); B_ = same(p, B_) and B_ if B_ else p
        for x in (q, p): x.weights = [ws] * len(x.v)
        add(q, p)
    def sash(u, v): a = TAU * u; z_ = lerp(1.150, .985, v); r = (T.round(min(max(z_, 1.0), 1.14), a) or .16) + .012 + .014 * math.sin(math.pi * v) ** .7; return (math.sin(a) * r, -math.cos(a) * r - .034, z_)
    add(outer(K.drape("sash", "cloth2", sash, 26, 4, .012, ring=True, weigh=lambda u, v: {"spine": 1 - v, "hips": v}))); add(outer(K.drape("cord", "gold", lambda u, v: (lambda a, r: (math.sin(a) * r, -math.cos(a) * r - .034, 1.068 - .024 * (v - .5)))(TAU * u, (T.round(1.068, TAU * u) or .16) + .033), 26, 1, .010, ring=True, weigh=lambda u, v: {"spine": .5, "hips": .5})))
    M = K.tr(0, -.200, 1.068) @ K.rot("X", 90); add(disc(K.gear("regulator", "hips", "brass", .078, 10, .024, hole=.55, m=M)), bare(K.lathe("regulatorcase", "hips", "gold", [(.056, .004), (.056, .032), (.048, .040)], 14, m=M), "cap0"), die("regulatorcube", "hips", .044, M @ V(0, 0, .028)))
    add(outer(lay("strap", "leather", [(-.084, .085, 1.50), (-.085, .045, 1.55), (-.088, -.02, 1.55), (-.095, -.12, 1.47), (-.112, -.17, 1.33), (-.120, -.17, 1.18), (-.118, -.16, 1.08)], [(-.134, .085, 1.48), (-.135, .045, 1.53), (-.138, -.02, 1.53), (-.145, -.12, 1.45), (-.160, -.16, 1.33), (-.162, -.15, 1.18), (-.158, -.14, 1.08)], [(-.1, .9, .7), (-.1, .4, 1), (-.2, -.3, 1), (-.3, -1, .6), (-.35, -1, .1), (-.4, -1, 0), (-.4, -1, 0)], 16, 2, Surface(robe, *[q for q in o if q.name.startswith("lapel")]), .017, .004, thick=.012))); lies.append(o[-1]); low = lambda p: abs(p.x) < .235 and p.z < 1.095; add(thin(without(buried(robe, lies), lambda c, n: low(c)), 960))
    # ---- his right shoulder like a roof of his people: a ridge, a hollow slope, corners that turn up. The left one is under the cloak, so it is not built
    crest = lambda u: 1.590 - .012 * math.sin(math.pi * min(u * .95, 1)) + .050 * u ** 3
    def eave(u, v): s = 2 * v - 1; return V(-lerp(.128, .400, u), -.010 + s * lerp(.118, .185, u ** .8), crest(u) - .118 * (1 - (1 - abs(s)) ** 2.0) + .030 * u ** 4 * abs(s) ** 3)
    wg = {"clavicle_R": .75, "chest": .25}; q = K.drape("eave_R", "board", eave, 7, 8, .012); add(q); pts = [eave(i / 5, 0) for i in range(6)] + [eave(1, i / 6) for i in range(1, 6)] + [eave(1 - i / 5, 1) for i in range(6)]; add(K.tube("ridge_R", "chest", "gold", [eave(i / 6, .5) + V(0, 0, .006) for i in range(1, 7)], .0135, 5), K.tube("eavefront_R", "chest", "gold", [x + V(0, 0, .006) for x in pts], .0085, 4)); e1 = eave(1, .5); d = (e1 - eave(.96, .5)).normalized(); add(K.rod("ridgeend_R", "chest", "gold", tuple(e1 - d * .012 + V(0, 0, .006)), tuple(e1 + d * .022 + V(0, 0, .008)), .025, 8))
    for p in o:
        if p.name.endswith("_R") and p.name.startswith(("eave", "ridge")): p.weights = [wg] * len(p.v)
    return o


# ------------------------------------------------------------------ what hangs on him: made as he stands
# how low the cloak hangs on every side of him (0 his front, 90 his left). Since the coin throw its front edge runs over his left upper arm and falls behind
# the elbow: in phase 1 it crossed the forearm, and no arm could have come out from under it without cutting through the cloth
EDGE = ((-64, 1.445), (-34, 1.365), (0, 1.300), (32, 1.262), (52, 1.275), (66, 1.305), (78, 1.320), (88, 1.270), (95, 1.060), (101, .700), (107, .470), (125, .370), (180, .350), (225, .380), (244, .430))


def hung():
    """Cloak, clasp, fur, chain of office, coins. Built on the dense man of phase 1, so that they are where the developer saw them."""
    _, D = stance(); keep = list(K.CH); lod, K.LOD = K.LOD, 0; P = F.dressed(D, hem=EDGE); K.LOD = lod; K.CH[:] = keep; by = {p.name: p for p in P}; ch = D["chest"]; o = []; c = ch @ V(0, .015, 1.45); H = rest_of_him(dict(D), "hero", whole=True)
    # ---- the cloak: its outer side as one sheet, brought down to game size, then given an inner side and a hem. Where it lies on him it moves as he does
    K.LOD = 0; dense = [p for p in F.clothes() if p.name in ("robe", "sleeve_L")]; K.LOD = lod; K.CH[:] = keep; skin = Surface(*dense); skin.K = F_KD([q for p in dense for q in mesh.posed(p, D)])
    def lies_on(p, w):
        at, i, d_ = skin.K.find(p); k = ease(.030, .095, d_); q = {}
        for b, x in skin.w[i].items(): b = "chest" if b.startswith(("upperarm_R", "forearm_R", "hand_R", "clavicle_R")) else "cloak_A" if b.startswith(("upperarm", "forearm", "hand")) else b; q[b] = q.get(b, 0) + x * (1 - k)
        for b, x in w.items(): q[b] = q.get(b, 0) + x * k
        return few(q)
    nu, nv = 77, 30; g = [[Vector(by["cloak"].v[j * (nu + 1) + i]) for i in range(nu + 1)] for j in range(nv + 1)]; v_, f_ = [], []
    for q in dense: k = len(v_); v_ += mesh.posed(q, D); f_ += [[k + i for i in y] for y in q.f[:q.hem]]
    under = F.BVHTree.FromPolygons(v_, f_)
    def move(m):
        for (j, i), x in m.items():
            for k in (0, (nv + 1) * (nu + 1)): a = k + j * (nu + 1) + i; by["cloak"].v[a] = Vector(by["cloak"].v[a]) + x - g[j][i]
            g[j][i] = x
    for _ in range(30):                                       # over his left forearm the cloth of phase 1 had a step of 3 cm. Here it falls in one sweep: only where it is rough does it move, and never closer than 20 mm to what lies under it
        m = {}
        for j in range(1, nv):
            for i in range(1, nu):
                q = (g[j - 1][i] + g[j + 1][i] + g[j][i - 1] + g[j][i + 1]) / 4 - g[j][i]; k = ease(.0025, .009, q.length)
                if k > 0:
                    x = g[j][i] + q * k * .7; at_, n_, _, d_ = under.find_nearest(x)
                    if d_ < .06 and (x - at_).dot(n_) < .020: x = x + n_ * (.020 - (x - at_).dot(n_))
                    m[j, i] = x
        move(m)
    lifted = set()
    for t in range(10):                                       # and the folds that the clasp gathers no longer cut into his robe: they are lifted out of it, and what was lifted is smoothed
        m = {}
        for j in range(nv + 1):
            for i in range(nu + 1):
                x = g[j][i]; at_, n_, _, d_ = under.find_nearest(x); s_ = (x - at_).dot(n_)
                if d_ < .07 and s_ < .009: m[j, i] = x + n_ * (.012 - s_); lifted.add((j, i))
        move(m)
        if t < 8: near = {(j + a, i + b) for j, i in lifted for a in (-1, 0, 1) for b in (-1, 0, 1) if 0 <= j + a <= nv and 0 <= i + b <= nu}; move({(j, i): g[j][i].lerp(sum((g[a][b] for a, b in q), Vector()) / len(q), .5) for j, i in near for q in [[(a, b) for a, b in (((j - 1, i), (j + 1, i)) if 0 < j < nv else ()) + (((j, i - 1), (j, i + 1)) if 0 < i < nu else ())]] if q})
    W = sum((g[nv][i + 1] - g[nv][i]).length for i in range(nu)); up = [[0.0] * (nu + 1) for _ in range(nv + 1)]; along = [0.0]
    for i in range(nu): along.append(along[-1] + (g[nv][i + 1] - g[nv][i]).length)
    for j in range(nv - 1, -1, -1):
        for i in range(nu + 1): up[j][i] = up[j + 1][i] + (g[j][i] - g[j + 1][i]).length
    C = K.Part("cloak", "root", "mantle", .80); C.smooth = 60; C.round = True; Hh = max(max(r) for r in up); j_ = min(range(nv), key=lambda j: abs(up[j][60] - .30)); k = K.chart(C, "side", W, Hh, kind="drape", t=along[60], squeeze=(g[j_][63] - g[j_][57]).length / (along[63] - along[57])); C.v = [q.copy() for r in g for q in r]
    for j in range(nv):
        for i in range(nu): q = [(j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1)]; C.face([a * (nu + 1) + b_ for a, b_ in q], [(along[b_], up[a][b_]) for a, b_ in q], k)
    a, b, q = (C.v[i] for i in C.f[nu * 20 + 40][:3])         # on his left side: its outward side has to look away from him
    if (b - a).cross(q - a).dot(a - V(c.x, c.y, a.z)) < 0: C.f, C.uv = [f[::-1] for f in C.f], [u[::-1] for u in C.uv]
    edge = {tuple(round(x, 5) for x in q) for q in g[nv]}; C = buried(C, [by["fur"]], .02, .08); C = thin(C, 758, lambda p: .5 if tuple(round(x, 5) for x in p) in edge else 0); n = len(C.v); N = [Vector() for _ in range(n)]
    for f in C.f: q = [C.v[i] for i in f]; m = (q[1] - q[0]).cross(q[2] - q[0]); [N.__setitem__(i, N[i] + m) for i in f]
    ang = [math.degrees(math.atan2(v.x - c.x, -(v.y - c.y))) % 360 for v in C.v]; ang = [a - 360 if a > 270 else a for a in ang]; hides = lambda f: all((C.v[i].z > 1.36 and ang[i] < 40) or (ang[i] > 150 and C.v[i].z > .98) for i in f); C.v += [v - m.normalized() * .013 for v, m in zip(C.v, N)]; count = {}
    for f in C.f: [count.__setitem__(frozenset(e), count.get(frozenset(e), 0) + 1) for e in zip(f, f[1:] + f[:1])]
    C.hem = len(C.f); F1, U1 = list(C.f), list(C.uv); [C.face([i + n for i in f[::-1]], u[::-1], k) for f, u in zip(F1, U1) if not hides(f)]
    for f, u in zip(F1, U1):
        for (a, b), (ua, ub) in zip(zip(f, f[1:] + f[:1]), zip(u, u[1:] + u[:1])):
            if count[frozenset((a, b))] == 1 and (max(ua[1], ub[1]) < .06 or max(ua[0], ub[0]) < .02 or min(ua[0], ub[0]) > W - .02): C.face((b, a, a + n, b + n), (ub, ua, ua, ub), k)
    C.weights = [lies_on(v, hang(a, v.z)) for a, v in zip(ang, C.v[:n])] * 2; cloth = F.BVHTree.FromPolygons([Vector(v) for v in C.v[:n]], F1); o.append(settle(C, H))
    # ---- the clasp on his right collarbone
    p = ch @ V(-.112, -.172, 1.462); q = (ch.to_3x3() @ V(-.45, -1, .55)).normalized(); M = K.along(p, p + q); o += [settle(x, D) for x in (bare(K.cyl("clasp", "chest", "gold", .052, .026, 14, M, bev=.006), "cap0"), disc(K.gear("claspgear", "chest", "brass", .066, 9, .014, hole=.4, m=M, dens=1.5)), die("claspcube", "chest", .036, M @ V(0, 0, .020)))]
    # ---- a broad collar of fur over robe, cloak and shoulder, open in front. Its outer rim runs out in tufts
    S = Surface(*[by[n_] for n_ in ("cloak", "robe", "neckband", "eave_R")]); S.w = None; ax = V(0, -.004, 0); A = [16, 34, 58, 95, 138, 180, 222, 262, 292, 312, 328]; rim = lambda rs, zs: [ch @ (ax + V(math.sin(math.radians(a)) * r, -math.cos(math.radians(a)) * r, z)) for a, r, z in zip(A, rs, zs)]
    zi = [1.395, 1.440, 1.505, 1.560, 1.590, 1.597, 1.590, 1.560, 1.505, 1.445, 1.400]; I = rim([.178, .150, .112, .090, .084, .082, .084, .090, .112, .148, .176], zi); O = rim([.205, .232, .235, .222, .208, .204, .208, .222, .232, .228, .204], [z - .030 for z in zi]); look = [ch.to_3x3() @ V(math.sin(math.radians(a)) * .5, -math.cos(math.radians(a)) * (.5 + .9 * ease(70, 20, min(a, 344 - a))), 1.0) for a in A]
    NU, NV = 60, 3; fur = lay("fur", "fur", I, O, look, NU, NV, S, .010, .046, stand=lambda u, v: ease(.16, .42, u) * ease(.84, .58, u) * (1 - v) ** 1.1 * .85, times=8)
    if not K.LOD:                                             # locks: the outer rim runs out in points of uneven length, the surface between them is not smooth
        row = NU + 1; mid = [sum((Vector(fur.v[j * row + i]) for j in range(NV + 1)), Vector()) / (NV + 1) for i in range(row)]; far = lambda i: (.021 + .009 * math.sin(i * 2.4) + .005 * math.sin(i * 5.1)) if i % 2 else -.006
        for q in (0, 1):
            for i in range(row):
                e = q * row * (NV + 1) + NV * row + i; d = (Vector(fur.v[e]) - mid[i]).normalized(); fur.v[e] = Vector(fur.v[e]) + d * far(i) + V(0, 0, -.008 if i % 2 else 0)
                for j in (1, 2): e = q * row * (NV + 1) + j * row + i; fur.v[e] = Vector(fur.v[e]) + d * (.007 if (i + j) % 2 else -.004) + look[5] * 0 + (ch.to_3x3() @ UP) * (.005 if (i + j) % 2 else -.003)
        for x, v in enumerate(fur.v):                         # every tuft lies on the cloak. Some had dipped into it
            at, m, _, d_ = cloth.find_nearest(v); s_ = (v - at).dot(m)
            if d_ < .05 and s_ < .006 and cloth.ray_cast(v + m * .05, -m, .11)[0] is not None: fur.v[x] = v + m * (.006 - s_)
        for q in (0, 1):                                      # its two ends run out in a point, under the clasp and on his chest
            for i, k in ((0, .06), (1, .42), (2, .70), (3, .90), (NU - 3, .90), (NU - 2, .70), (NU - 1, .42), (NU, .06)):
                e = [q * row * (NV + 1) + j * row + i for j in range(NV + 1)]; c_ = (Vector(fur.v[e[0]]) + Vector(fur.v[e[-1]])) / 2 - look[0 if i < 4 else -1].normalized() * .015 * (1 - k)
                for x in e: fur.v[x] = c_ + (Vector(fur.v[x]) - c_) * k
    fur.bone = "chest"; fur.weights = None; fur = outer(fur, lambda i: i < NU); o.append(settle(fur, D))
    # ---- his chain of office over the fur, and low on his chest the cube of his sect
    T = Surface(*[by[n_] for n_ in ("cloak", "robe", "fur")]).T; n = 48; path, f = [], []
    for i in range(n + 1):
        a = math.radians(360 * i / n + 4); s_, c_ = math.sin(a), math.cos(a); low = max(c_, 0) ** 1.6; r = lerp(.158, .245, low); path.append(ch @ (ax + V(s_ * lerp(.158, .150, low), -c_ * r, lerp(1.600, 1.285, low ** 1.15)))); f.append((ch.to_3x3() @ V(s_ * .35, -c_ * .35 - low * 1.6, lerp(1, .12, low))).normalized())
    far = lambda q, d: (lambda h: (h[0] - q).dot(d) if h[0] else -.25)(T.ray_cast(q + d * .3, -d, .6)); s = [far(q, d) + .013 for q, d in zip(path, f)]
    for _ in range(14): s = [max(far(q, d) + .012, (s[(i - 1) % n] + s[i % n] * 2 + s[(i + 1) % n]) / 4) for i, (q, d) in enumerate(zip(path, f))]
    l = [q + d * k_ for q, d, k_ in zip(path, f, s)]; l = [(l[(i - 1) % n] + l[i % n] * 2 + l[(i + 1) % n]) / 4 for i in range(n + 1)]; o.append(settle(loop(K.tube("chain", "chest", "gold", l[::3], .0085, 4)), D)); L = [0.0]; [L.append(L[-1] + (l[i + 1] - l[i]).length) for i in range(n)]; many = round(L[-1] / .085); first = None
    for m_ in range(many):
        x = L[-1] * (m_ + .5) / many; i = next(j for j in range(n) if L[j + 1] >= x); e = (x - L[i]) / (L[i + 1] - L[i]); d = (l[i + 1] - l[i]).normalized(); q = f[i].lerp(f[i + 1], e); q = (q - d * q.dot(d)).normalized(); M = Matrix((d, -q, d.cross(-q))).transposed().to_4x4(); M.translation = l[i].lerp(l[i + 1], e); y = front(K.plate(f"link_{m_}", "chest", "gold", [(-.028, 0), (0, -.024), (.028, 0), (0, .024)], .020, M, bevel=.008)); first = same(y, first) and first if first else y; o.append(settle(y, D))
    i = min(range(n), key=lambda j: l[j].z); o.append(settle(die("pendant", "chest", .058, l[i] + f[i] * .018 + V(0, 0, -.054)), D)); return o + coins(H)


def F_KD(points):
    from mathutils.kdtree import KDTree
    t = KDTree(len(points)); [t.insert(q, i) for i, q in enumerate(points)]; t.balance(); return t


def hang(a, z):
    """On which bones the cloak hangs at a place: a is the side of him it is on (0 his front, 90 his left, 180 behind), z its height as he stands."""
    w = {}; add = lambda b, x: w.__setitem__(b, w.get(b, 0) + x); L = ease(34, 62, a) * ease(150, 116, a); B = ease(116, 150, a) * ease(206, 172, a); C = ease(172, 206, a); add("chest", max(1 - L - B - C, 0)); arm, l1, l2 = ease(1.47, 1.22, z), ease(1.20, 1.02, z), ease(.88, .62, z)
    add("chest", L * (1 - arm)); add("cloak_A", L * arm * (1 - l1)); add("cloak_L1", L * arm * l1 * (1 - l2)); add("cloak_L2", L * arm * l1 * l2); b1 = ease(1.10, .90, z)
    for q, n in ((B, "B"), (C, "C")): add("chest", q * (1 - b1)); add(f"cloak_{n}1", q * b1 * (1 - l2)); add(f"cloak_{n}2", q * b1 * l2)
    e = ease(36, 58, a) * ease(106, 88, a) * ease(1.33, 1.17, z); w = {b: x * (1 - e) for b, x in w.items()}; add("cloak_F", e); return few(w)


def coin(name, bone, M, first=None, r=.031):
    """A round coin, looking along z of M. Its square hole is painted."""
    q = K.plate(name, bone, "gold", [(r * math.cos(TAU * (i + .5) / 8), r * math.sin(TAU * (i + .5) / 8)) for i in range(8)], .009, M @ K.rot("X", -90), dens=2.0); return front(same(q, first) if first else q)


def coins(D):
    """What he throws. Two strings of coins, as Japan and China carried them, hang from the cord before his left hand; three more lie in his palm when he throws."""
    o = []; first = None
    for s, (da, n) in enumerate(((-5.5, 7), (5.5, 6))):
        for i in range(n):
            t = (.35 + i) / 7; p = STRINGS(t); a = math.radians(27 + da * 1.55); r = math.hypot(p.x, p.y + .034) + .012; p = V(math.sin(a) * r, -math.cos(a) * r - .034, p.z); out_ = V(math.sin(a), -math.cos(a), .10).normalized(); M = K.along(p, p + out_ + V(0, 0, -.22)) @ K.rot("Z", 90); q = coin(f"coin_{s}{i}", "coins1", M, first); first = first or q; t_ = ease(.2, .8, t); q.weights = [few({"coins1": 1 - t_, "coins2": t_})] * len(q.v); o.append(settle(q, D))
        a = math.radians(27 + da * 1.55); line = [V(math.sin(a) * r, -math.cos(a) * r - .034, z) for r, z in ((.236, 1.074), (.222, 1.040))]; o.append(settle(K.tube(f"string_{s}", "coins1", "cloth2", line, .007, 4), D))          # the loop they hang by
    b = figure(); J = lambda n: Vector(b.joint[f"{n}.L____head"]); f, q_ = F.palm("L"); k = bones_()["palm"][1]; s = f.cross(q_).normalized()
    for i, (x, y, z, t) in enumerate(((0, 0, 0, 8), (.030, .012, .010, -12), (-.014, -.020, .018, 16))): c = k + f * x + s * y + q_ * z; o.append(coin(f"palmcoin_{i}", "palm", K.along(c, c + q_ + f * math.sin(math.radians(t))) @ Matrix.Scale(.87, 4), first))
    return o


# ------------------------------------------------------------------ the vault: made as he stands
def vault():
    _, D = stance(); D = rest_of_him(dict(D), "hero", whole=True); F0 = place(); w, d, h = G.WIDE, G.DEEP, G.HIGH; o = []; add = lambda *p: o.extend(p); at = lambda x, y, z: F0 @ K.tr(x, y, z)
    # ---- the strongroom of iron, its corner posts, two bands, the lid
    add(crate("room", "vault", "iron", w, d - .02, h - .10, at(0, d / 2, .02), .020, dict(front="front", back="back", right="flank", left="flank"))); first = None
    for i, (x, y) in enumerate(((-1, 1), (1, 1), (-1, 0), (1, 0))): q = crate(f"post_{i}", "vault", "steel", .078, .086, h - .06, at(x * (w / 2 - .028), y * (d - .068) + .043, 0), .010, dict(front="wide", back="wide", right="narrow", left="narrow", under="foot")); first = same(q, first) and first if first else q; add(q)
    [add(crate(f"band_{i}", "vault", "brass", w + .034, d + .022, .060, at(0, d / 2 + .005, z), .008, dict(front="long", back="rear", right="short", left="short", top="top"), low=("top",))) for i, z in enumerate((.045, h - .135))]
    add(crate("lid", "vault", "steel", w + .110, d + .070, .052, at(0, d / 2 + .005, h - .078), .011, dict(front="long", back="rear", right="short", left="short", top="top", under="under"), low=("under",))); add(crate("lidplate", "vault", "brass", w - .060, d - .020, .040, at(0, d / 2 + .005, h - .030), .010, dict(front="long", back="rear", right="short", left="short", top="top")))
    add(bare(K.lathe("seat", "vault", "steel", [(.215, .004), (.215, .034), (.200, .044), (.172, .046), (.166, .088), (.152, .098), (.128, .100), (.120, .142)], 24, 4, at(0, d / 2, h)), "cap0"))
    # ---- the round door on its hinge, and the gold that shows when it stands open
    Q = at(0, d, h * .455) @ K.rot("X", -90); on = lambda r, a, z: Q @ V(r * math.cos(a), r * math.sin(a), z); hx = -.292
    add(bare(K.lathe("frame", "vault", "steel", [(.206, .004), (.212, .050), (.256, .050), (.272, .030), (.268, -.02)], 28, 4, Q)), bare(K.lathe("well", "vault", "iron", [(0, .003), (.210, .003)], 24, 4, Q)), K.lathe("door", "door", "brass", [(0, .080), (.150, .080), (.165, .068), (.225, .066), (.232, .058), (.232, .052), (.205, .048), (.205, .014), (0, .014)], 28, 1, Q, 1.15))
    add(bare(K.lathe("doorhub", "door", "gold", [(0, .140), (.030, .138), (.040, .12), (.040, .078)], 10, m=Q)), loop(K.tube("doorwheel", "door", "gold", [on(.118, TAU * i / 20, .125) for i in range(21)], .015, 5))); first = None
    for i in range(5): a = TAU * i / 5; q = K.tube(f"doorspoke_{i}", "door", "gold", [on(.036, a, .125), on(.110, a, .125)], .011, 4); first = same(q, first) and first if first else q; add(without(q, {4, 5}))
    first = None
    for i in range(8): a = TAU * (i + .5) / 8; X = (on(1, a, 0) - on(0, a, 0)); M = Matrix((X, Q.to_3x3() @ UP.cross(V(math.cos(a), math.sin(a), 0)), Q.to_3x3() @ UP)).transposed().to_4x4(); M.translation = on(.196, a, .066); q = crate(f"doorbolt_{i}", "door", "steel", .056, .032, .026, M, .006, dict(top="top", right="end", front="long", back="long")); first = same(q, first) and first if first else q; add(q)
    first = None
    for i, y in enumerate((-.085, .085)): q = K.cyl(f"hinge_{i}", "vault", "brass", .026, .075, 8, Q @ K.tr(hx, y, .052) @ K.rot("X", 90), bev=.005); first = same(q, first) and first if first else q; add(q)
    add(K.loft("doorarm", "door", "brass", .140, [(0, .105), (1, .070)], .016, n=1, sect=[(1, -1), (1, .4), (.86, 1), (-.86, 1), (-1, .4), (-1, -1)], m=Q @ K.tr(hx + .012, 0, .078))); first = None
    for i, (x, y, s, a) in enumerate(((0, .02, .150, 10), (.105, .075, .110, 40), (-.100, .085, .110, 65), (.070, -.080, .100, 20), (-.075, -.065, .105, 50))): q = die(f"hoard_{i}", "hoard", .150, Q @ V(x, y, -.004), a, bev=0, real=s); first = same(q, first) and first if first else q; add(q)
    # the inside of the door, which he shows when he seizes: six bars that lock it, and the gear that draws them
    add(disc(K.gear("doorgear", "door", "brass", .074, 9, .009, hole=.34, m=Q @ K.tr(0, 0, .0098) @ K.rot("X", 180)))); first = None
    for i in range(6): a = TAU * (i + .25) / 6; X = on(1, a, 0) - on(0, a, 0); Zq = Q.to_3x3() @ V(0, 0, -1); M = Matrix((X, Zq.cross(X), Zq)).transposed().to_4x4(); M.translation = on(.133, a, .014); q = crate(f"doorbar_{i}", "door", "steel", .122, .030, .009, M, .003, dict(top="top", right="end", front="long", back="long")); first = same(q, first) and first if first else q; add(q)
    # ---- three drawers on his right with what heals
    knob = box = jar = None
    for j in range(3):
        T = at(-w / 2 + .002, d / 2, .112 + .215 * j); q = crate(f"drawer_{j}", f"drawer{j}", "leather", .028, .240, .185, T, .008, dict(right="face", front="end", back="end", top="top", under="top"), 1.5); add(q); k = K.lathe(f"drawerknob_{j}", f"drawer{j}", "gold", [(.012, 0), (.012, .015), (.025, .022), (.022, .033), (0, .037)], 7, m=T @ K.tr(-.014, 0, .092) @ K.rot("Y", -90)); knob = same(k, knob) and knob if knob else k; add(k)
        b = crate(f"drawerbox_{j}", f"drawer{j}", "wood", .235, .210, .090, T @ K.tr(.130, 0, .012), .004, dict(front="end", back="end", top="top", under="top")); box = same(b, box) and box if box else b; add(b)
        for m, (x, y) in enumerate(((.075, -.052), (.150, .044))): f = K.lathe(f"flask_{j}{m}", f"drawer{j}", "brass", [(.036, .090), (.036, .125), (.014, .150), (.018, .172), (0, .176)], 7, m=T @ K.tr(x, y, -.012)); jar = same(f, jar) and jar if jar else f; add(bare(f))
    # ---- a case of arms for the soldiers on his left
    E = at(w / 2 + .108, d * .40, .04); add(K.lathe("case", "vault", "leather", [(0, 0), (.075, .004), (.082, .40), (.070, .405), (.064, .30)], 12, m=E)); first = None
    for i, z in enumerate((.05, .366)): q = K.lathe(f"casering_{i}", "vault", "brass", [(.074, z), (.092, z + .005), (.093, z + .035), (.076, z + .040)], 12, m=E); first = same(q, first) and first if first else q; add(bare(q))
    for i, (kd, x, y, r) in enumerate((("spear", .022, .018, 3), ("axe", -.022, .022, -4), ("glaive", .0, -.035, 2))): add(*arms(kd, i, E @ K.tr(x, y, .46) @ K.rot("X", r) @ K.rot("Z", 70 * i) @ Matrix.Scale(.92, 4)))
    # ---- what carries it: a bolster of leather on either side of his spine, two straps over his shoulders, a brass frame round his hips, and between frame
    # and vault a ram that takes the weight. The bolsters lie against his cloak with 6 mm of air in every pose, the straps go in under his fur
    f = lambda *p: F0 @ V(*p); first = None; up_to_him = Matrix(((0, -1, 0, 0), (0, 0, -1, 0), (1, 0, 0, 0), (0, 0, 0, 1)))                              # length up, width to his right, thickness toward his back
    for S, x, h0, h1 in (("R", -.165, .098, .098), ("L", .078, .092, .120)):
        q = K.loft(f"backpad_{S}", "vault", "leather", .410, [(0, .036), (.07, .050), (.93, .050), (1, .036)], [(0, h0 * .72), (.07, h0), (.93, h1), (1, h1 * .72)], sect=[(1, 0), (1, .58), (.58, 1), (-.58, 1), (-1, .58), (-1, 0)], ts=[0, .07, .93, 1], m=at(x, .010, .052) @ up_to_him); n0 = F0.to_3x3() @ V(0, 1, 0); q = without(q, lambda p, n: n.dot(n0) > .9); first = same(q, first) and first if first else q; add(q)
    first = None
    for S, g in (("R", -1), ("L", 1)):
        way_ = spline([f(.118 * g, .006, .705), f(.118 * g, -.004, .645), f(.114 * g, -.050, .592), f(.106 * g, -.140, .560)], 4); side = F0.to_3x3() @ V(.023, 0, 0); q = K.drape(f"yoke_{S}", "leather", lambda u, v: way_[round(v * 4)] + side * (2 * u - 1), 1, 4, .022, bone="vault"); first = same(q, first) and first if first else q; add(q)
    belt = lambda a, z, more=0: D["hips"] @ (lambda r: V(math.sin(math.radians(a)) * r, -math.cos(math.radians(a)) * r - .034, z))(girdle(math.radians(a) % TAU, .038 + .024 + more)); on_hips = lambda t: few({"hips": ease(.02, .30, t), "vault": 1 - ease(.02, .30, t)})
    hip = spline([f(-.315, .10, .070), belt(-122, 1.058, .064), belt(-98, 1.062, .022), belt(-68, 1.066), belt(-46, 1.068), belt(-20, 1.068, .012)], 10); q = K.tube("hipframe", "hips", "brass", hip, .020, 6, taper=[(0, 1), (.90, 1), (.91, 1.35), (1, 1.35)]); q.weights = [on_hips(i // 6 / 10) if i < 66 else {"hips": 1.0} for i in range(len(q.v))]; add(q)
    a, b = hip[3], f(-.330, .043, .430); m = a.lerp(b, .55); d_ = (hip[4] - hip[2]).normalized() * .024                                                          # it stands on the frame in a collar and turns on a bolt in the corner post
    for n, p, q_, r, t0, t1 in (("ram", m, b, .013, .55, 1), ("ramsleeve", a, m, .022, 0, .55)): q = K.tube(n, "hips", "steel" if n == "ram" else "brass", [p, q_], r, 6); low_ = on_hips(.3); q.weights = [few({k: low_.get(k, 0) * (1 - t) + (k == "vault") * t for k in ("hips", "vault")}) for t in (t0, t1) for _ in range(len(q.v) // 2)]; add(q)
    q = K.rod("ramfoot", "hips", "brass", tuple(a - d_), tuple(a + d_), .029, 8); q.weights = [on_hips(.3)] * len(q.v); add(q, bare(K.cyl("ramhead", "vault", "brass", .030, .036, 8, at(-.308, .043, .430) @ K.rot("Y", -90)), "cap0"))
    return [settle(p, D) for p in o + gold()]


def arms(kind, i, M):
    """One weapon of the case: it stands along z, its head on top."""
    o = []; bone = f"arm{i}"; Z = M @ K.rot("Y", -90); n = lambda t: f"{kind}{t}"; o.append(K.lathe(n("shaft"), bone, "wood", [(.017, -.45), (.017, {"spear": .56, "axe": .97, "glaive": .52}[kind])], 6, m=M)); sleeve = lambda z, h_: o.append(K.lathe(n("sleeve"), bone, "brass", [(.017, z), (.027, z + .012), (.023, z + h_ - .012), (.017, z + h_), *(((0, z + h_ + .003),) if kind == "axe" else ())], 8, m=M))
    if kind == "spear": sleeve(.52, .10); o.append(K.loft("spearhead", bone, "steel", .42, [(0, .018), (.22, .070), (.55, .046), (1, .003)], [(0, .018), (.3, .020), (1, .004)], sect=[(1, 0), (0, 1), (-1, 0), (0, -1)], ts=[0, .22, .55, 1], caps=False, m=Z @ K.tr(.60, 0, 0)))
    if kind == "axe": sleeve(.93, .07); o.append(blade(n("head"), bone, [(.016, .725), (.062, .735), (.112, .690), (.160, .606), (.194, .672), (.211, .750), (.211, .828), (.194, .906), (.160, .972), (.110, .900), (.062, .866), (.016, .876), (-.016, .876), (-.052, .858), (-.098, .800), (-.052, .742), (-.016, .725)], (3, 4, 5, 6, 7, 8), .030, .034, M))
    if kind == "glaive": sleeve(.46, .12); o.append(blade(n("head"), bone, [(-.026, .56), (.026, .56), (.046, .66), (.050, .78), (.036, .90), (.000, 1.02), (-.062, 1.115), (-.044, .98), (-.036, .84), (-.036, .70)], (2, 3, 4, 5, 6), .024, .022, M))
    return o


def gold():
    """The cubes of his sect on the lid, at their full size. They grow with him: every one has its own bone. In the light model only the big one keeps its broken
    edges, they are a pixel wide in a match; the others are as much smaller as those edges would take off them."""
    o = []; first = None; lod = K.LOD
    for k, ((c, s), a) in enumerate(zip(swell(3), TURNS)): K.LOD = lod if k else 0; q = die(f"gold_{k}", f"gold{k}", G.STAGES[3][0], c, a, dens=1.15, real=s * (.95 if K.LOD else 1)); K.LOD = lod; first = same(q, first) and first if first else q; o.append(q)
    return o


def staff():
    """His walking staff and his weapon, in the closed hand of the rest pose. The shaft is as thick as his fist is wide."""
    m, ax, _ = _hand(); ax = ax if ax.z > 0 else -ax; Z = G.upright(m, ax) @ K.tr(0, 0, -OVER); T = G.TALL; o = [K.lathe("staff_wood", "staff", "wood", [(.017, .09), *[(r, z + d) for z in (.30, .53, .76, .99) for d, r in ((-.030, .0175), (0, .0245), (.030, .0175))], (.0175, T)], 8, 2, Z)]
    o += [K.lathe("staff_foot", "staff", "brass", [(0, 0), (.024, .002), (.030, .020), (.030, .085), (.018, .110)], 8, 2, Z), K.lathe("staff_neck", "staff", "gold", [(.018, T - .070), (.031, T - .062), (.031, T - .030), (.024, T - .020), (.040, T + .004), (.040, T + .016), (0, T + .020)], 10, 2, Z), K.gear("staff_cog", "staff", "brass", .080, 8, .030, hole=.42, m=Z @ K.tr(0, 0, T + .012)), die("staff_cube", "staff", .125, Z @ V(0, 0, T + .122), 15, dens=1.6)]; first = None
    for i in range(4): a = TAU * (i + .5) / 4; q = K.tube(f"staff_claw{i}", "staff", "brass", [Z @ V(math.cos(a) * r, math.sin(a) * r, T + z) for r, z in ((.050, .015), (.082, .050), (.086, .095), (.066, .130))], .0085, 4, taper=[(0, 1), (1, .5)]); first = same(q, first) and first if first else q; o.append(q)
    return o


# ------------------------------------------------------------------ all of him
SIZED = ("w", "h", "v", "rs", "poly", "inner", "r", "ri", "rh", "t", "notch", "top", "lo", "hi", "cols", "levels", "bot", "e")
_BUILT = {}


def enlarge(P):
    """From the metres of a man of 1.80 m to the metres the game draws him in: corners, places on the charts, and what the charts know about their own size."""
    big = lambda x: x * DRAWN if isinstance(x, (int, float)) else type(x)(big(y) for y in x)
    for p in P: p.v = [Vector(v) * DRAWN for v in p.v]; p.uv = [[(a * DRAWN, b * DRAWN) for a, b in u] for u in p.uv]
    for c in K.CH: c.update({k: big(c[k]) for k in SIZED if k in c})
    return P


SEEN = [(p, 3) for p in WORK] + [("hero", 0), ("hero", 1), ("hero", 2), ("seize", 0)]                                                                              # in what poses, and at what level of the gold, a face may be seen


MOVES = {"Run": range(0, 16, 2), "Attack": (0, 3, 6, 9, 14, 20), "Throw": (4, 7, 11, 16, 26), "Bounty": (6, 12, 18), "Restock": (7, 11, 20), "Seize": (8, 20, 28, 40, 54, 66), "Trade": (12, 45, 72), "Death": (5, 12, 18, 24, 28, 32, 37, 44, 72)}          # and in which pictures of his clips, phase 6
SMALL = ("clasp", "strip")                                    # what is too small there to be missed


def outward(P, F=None):
    """Which faces the kit turns round when it exports the Part (it guesses at open shells). F: with these faces only."""
    me = bpy.data.meshes.new("t"); me.from_pydata([tuple(v) for v in P.v], [], F or P.f); me.update(); a = [f.normal.copy() for f in me.polygons]; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.update(); o = [x.dot(f.normal) < 0 for x, f in zip(a, me.polygons)]; bpy.data.meshes.remove(me); return o


def beneath(P, pairs=(("cloak", "fur"), ("robe", "fur"), ("robe", "cloak"), ("trousers_L", "skirt"), ("trousers_R", "skirt")), deep=.006):
    """Clothes lie on each other. Where a corner of the lower one stands out through the upper one in any pose, it goes back under it."""
    by = {p.name: p for p in P}; poses = [{k: Matrix.Scale(1 / DRAWN, 4) @ M @ Matrix.Scale(DRAWN, 4) for k, M in _pose(q, 3).items()} for q in WORK]; T = {}
    def over(up, n):                                          # the outside of the upper layer in a pose
        if (up, n) not in T: b = by[up]; m = len(b.f) if b.hem is None else b.hem; T[up, n] = F.BVHTree.FromPolygons([Vector(x) for x in mesh.posed(b, poses[n])], [q[::-1] if t else q for q, t in zip(b.f[:m], outward(b)[:m])])
        return T[up, n]
    for low in dict.fromkeys(a for a, _ in pairs):
        a = by[low]
        def out(i, D, n, up):                                 # where a corner has to go in this pose, or None if it lies well
            W = D[a.bone] if a.weights is None else blend(D, a.weights[i]); v = W @ Vector(a.v[i]); at, m, _, d = over(up, n).find_nearest(v, .046); return W.inverted() @ (at - m * deep) if at is not None and (v - at).dot(m) > (-.001 if d < .004 else .5 * d) and over(up, n).ray_cast(v + m * .002, -m, .05)[0] is not None else None          # beside the edge of the upper layer is not through it: there he would tear his cloak
        a.loose = set()
        for i in range(len(a.v)):
            was = Vector(a.v[i])
            for turn in range(20):                            # under all layers, in all poses: what one of them pushes in, the next must not find outside again
                bad = [q for n, D in enumerate(poses) for l, up in pairs if l == low for q in [out(i, D, n, up)] if q]
                if not bad: break
                a.v[i] = bad[turn % len(bad)] if turn < 12 else a.v[i] + V(-a.v[i].x, -.01 - a.v[i].y, 0).normalized() * .004
            else: a.v[i] = was; a.loose.add(i)                # between the folds that the clasp gathers there is no such place. His fur covers them, and unseen() cuts the cloth away there
            if (a.v[i] - was).length > (.014 if low == "robe" else .022) and not (low == "robe" and abs(was.x) < .205 and was.z > 1.34): a.v[i] = was                                                                               # where one sees it, a dent would be worse than a corner that stands out by a centimetre in one pose
        [T.pop(k) for k in list(T) if k[0] == low]
    return P


def unseen(P, many=160):
    """The Parts without the faces nobody ever sees: not from above, not from the side, not from a little below the ground he stands on, in none of SEEN. Every
    face is tested at four places or more against `many` directions, with all of him in the way. That takes a minute, so the answer lies on disk until a corner or a
    pose moves. And a check for Unity, which draws only the outside of a face: every Part has to come out of the export with its outside out."""
    key = hashlib.md5(repr([(p.name, [tuple(round(x, 4) for x in v) for v in p.v], p.f, p.smooth, sorted(getattr(p, "loose", ()))) for p in P]).encode() + repr([(b, [round(x, 3) for r in M for x in r]) for q, g in SEEN for b, M in _pose(q, g).items()]).encode() + str(many).encode()).hexdigest(); at = Path(os.environ.get("TWB_WORK", Path(tempfile.gettempdir()) / "twb_heroes")) / "Guildmaster" / f"unseen_{K.LOD}.json"
    key += hashlib.md5(Path(__file__).with_name("motion.py").read_bytes().replace(b"\r\n", b"\n")).hexdigest()[:8]                                                     # the clips show more of him than he does as he stands
    try: old = json.loads(at.read_text())
    except (OSError, ValueError): old = {}
    if old.get("key") != key:
        D = [V(math.cos(i * 2.399963) * math.sqrt(1 - z * z), math.sin(i * 2.399963) * math.sqrt(1 - z * z), z) for i in range(many) for z in [1 - 1.2 * (i + .5) / many]]; turn = [outward(p) for p in P]; seen, behind = [set() for _ in P], [set() for _ in P]; tri = [(i, k, j) for i, p in enumerate(P) for k, f in enumerate(p.f) for j in range(1, len(f) - 1)]
        for q, g in SEEN:
            M = _pose(q, g); W = [mesh.posed(p, M) for p in P]; v = [Vector(W[i][P[i].f[k][x]]) for i, k, j in tri for x in (0, j, j + 1)]; T = F.BVHTree.FromPolygons(v, [(n, n + 1, n + 2) for n in range(0, len(v), 3)])
            for t, (i, k, j) in enumerate(tri):
                if k in seen[i]: continue
                a, b, c = v[3 * t:3 * t + 3]; n = (b - a).cross(c - a)
                if n.length < 1e-9: continue
                big = n.length / 2; n = n.normalized() * (-1 if turn[i][k] else 1); m = (a + b + c) / 3; spots = [m, m.lerp(a, .86), m.lerp(b, .86), m.lerp(c, .86)] + ([a.lerp(b, .5).lerp(m, .1), b.lerp(c, .5).lerp(m, .1), c.lerp(a, .5).lerp(m, .1)] if big > .003 else [])
                if any(n.dot(d) > .03 and T.ray_cast(x + n * 2e-4, d)[0] is None for x in spots for d in D): seen[i].add(k)
                elif q == "hero" and g == 3 and any(n.dot(d) < -.03 and T.ray_cast(x - n * 2e-4, d)[0] is None for x in spots[:1] for d in D): behind[i].add(k)
        import motion
        keep = [dict(c) for c in K.CH]; frames = [motion.made(n)["frames"][f] for n, fs in MOVES.items() for f in fs]; K.CH[:] = keep; high = [d for d in D if d.z > .28]; U = [copy.copy(p) for p in P]
        for u, p in zip(U, P): u.v, u.weights = [Vector(v) for v in p.v], None if p.weights is None else [dict(w) for w in p.weights]
        loosen(U)
        for M in frames:                                      # from as high as the game looks at him
            W = [mesh.posed(u, M) for u in U]; v = [Vector(W[i][P[i].f[k][x]]) for i, k, j in tri for x in (0, j, j + 1)]; T = F.BVHTree.FromPolygons(v, [(n, n + 1, n + 2) for n in range(0, len(v), 3)])
            for t, (i, k, j) in enumerate(tri):
                if k in seen[i] or P[i].name.startswith(SMALL): continue
                a, b, c = v[3 * t:3 * t + 3]; n = (b - a).cross(c - a)
                if n.length < 1e-9: continue
                n = n.normalized() * (-1 if turn[i][k] else 1); m = (a + b + c) / 3
                if any(n.dot(d) > .05 and T.ray_cast(x + n * 4e-4, d)[0] is None for x in (m, m.lerp(a, .8), m.lerp(b, .8), m.lerp(c, .8)) for d in high): seen[i].add(k)
        [seen[i].update(range(len(p.f))) for i, p in enumerate(P) if p.name.startswith("trousers")]          # a bent knee opens the top of his boot: there must be something in it
        worn = {}; [worn.setdefault(tuple(p.ch), []).append(i) for i, p in enumerate(P)]; gone, odd = {}, []                                                             # Parts that share their paint: what the painted one loses, none of the others may show
        for i, p in enumerate(P):
            lost = {k for k in range(len(p.f)) if k not in seen[i] and all(k not in seen[j] for j in worn[tuple(p.ch)] if p.rep)}; sides = lambda f: [frozenset(e) for e in zip(f, f[1:] + f[:1])]; near = {e for k in range(len(p.f)) if k not in lost for e in sides(p.f[k])}; soft = {k for k in lost if not any(e in near for e in sides(p.f[k])) or any(c in getattr(p, "loose", ()) for c in p.f[k])}
            if len(behind[i] - seen[i]) > max(4, len(seen[i])): odd.append(p.name)
            for try_ in ((soft, set()) if p.smooth >= 55 else (lost, soft, set())):                                                                                                 # cloth, skin and hair keep a rim of what is hidden, so that no gap opens where they bend
                stay = [k for k in range(len(p.f)) if k not in try_]
                if stay and [turn[i][k] for k in stay] == outward(p, [p.f[k] for k in stay]): gone[i] = sorted(try_); break
        old = dict(key=key, gone=gone, odd=odd, cut=sum(len(P[i].f[k]) - 2 for i, g in gone.items() for k in g)); at.parent.mkdir(parents=True, exist_ok=True); at.write_text(json.dumps(old)); print(f"unseen: {old['cut']} triangles of {mesh.tris(P)} are never seen and go" + (f". INSIDE OUT: {', '.join(odd)}" if odd else ""))
    assert not old["odd"], f"the export would turn these inside out: {old['odd']}"
    [without(P[int(i)], set(g)) for i, g in old["gone"].items() if g]; return P


def loosen(P):
    """Phase 6: on which bones something hangs, once he moves. As he stands every corner stays where it was, to the last digit: only the weights change, and the
    place in the rest pose with them. A lifted thigh takes the front of the skirt along from a hand below the belt, or his knee comes through the pleats. The fur
    follows a raised right shoulder."""
    D0 = _pose("hero", 3)
    def leg(v):                                               # rest pose, drawn metres: how far below the belt, on which side. The hem behind him rides on his calf when he lifts a heel
        x, y, z = (c / DRAWN for c in v); d = (1.020 - z) / .475; k = ease(.02, .44, d); a = math.atan2(x, -(y + .030)); l = ease(-.42, .42, math.sin(a)); c = .55 * ease(.58, 1, d) * ease(1.6, 2.4, abs(a)); return {"hips": 1 - k, "thigh_L": k * l * (1 - c), "thigh_R": k * (1 - l) * (1 - c), "shin_L": k * l * c, "shin_R": k * (1 - l) * c}
    def fur(v): x, y, z = (c / DRAWN for c in v); k = .62 * ease(-.055, -.150, x) * ease(1.40, 1.50, z); return {"chest": 1 - k, "clavicle_R": k}
    def belt(v, w):                                           # behind him the pads of the vault press the cloak to his back, so it goes with his chest there. At its right edge it runs past the frame that is bolted to his hips, and goes with them
        v = (blend(D0, w) @ Vector(v)) / DRAWN; a = math.degrees(math.atan2(v.x + .03, -(v.y - .02))) % 360; p = ease(.925, 1.0, v.z) * ease(126, 140, a) * ease(226, 214, a); w = {**{b: x * (1 - p) for b, x in w.items()}}; w["chest"] = w.get("chest", 0) + p
        k = ease(1.44, 1.24, v.z) * ease(216, 230, a) * w["chest"]; return {**w, "chest": w["chest"] - k, "hips": w.get("hips", 0) + k}
    for p in P:
        f = leg if p.name.startswith(("skirt", "strip")) else fur if p.name == "fur" else belt if p.name == "cloak" else None
        if not f: continue
        was = p.weights or [{p.bone: 1.0}] * len(p.v); new = [{b: w for b, w in (f(v) if f is not belt else belt(v, w)).items() if w > .004} for v, w in zip(p.v, was)]; new = [{b: w / sum(q.values()) for b, w in q.items()} for q in new]; p.v = [blend(D0, n).inverted() @ (blend(D0, w) @ Vector(v)) for v, w, n in zip(p.v, was, new)]; p.weights = new
    return P


SLIM = (dict(robe=800, fur=660), dict(cloak=560, face=280, hand=140, robe=262, fur=270, boot=56, bootfoot=50, bracer=90, yoke=40, sash=72, cord=72, hair=70, beard=60, regulator=52, claspgear=46, moustache=15, eye=12, trousers=42, greave=40, neckband=34, seat=100))          # for the full model and for the light one: triangles a piece may keep


def slim(P):
    """Fewer triangles where nobody misses them: what a movement shows has come in anew, and both models have to stay within what a hero may cost. The export guesses
    which side of an open piece is its outside. If it would guess wrong after the thinning, the piece keeps a few more."""
    def right(p, q):
        T = F.BVHTree.FromPolygons([Vector(v) for v in p.v], p.f); side = lambda o, f: sum(((Vector(o.v[f[j]]) - Vector(o.v[f[0]])).cross(Vector(o.v[f[j + 1]]) - Vector(o.v[f[0]])) for j in range(1, len(f) - 1)), Vector()); a, b = outward(p), outward(q); good = all_ = 0.
        for f, turn in zip(q.f, b): m = side(q, f) * (-1 if turn else 1); k = T.find_nearest(sum((Vector(q.v[j]) for j in f), Vector()) / len(f))[2]; all_ += m.length; good += m.length * (m.dot(side(p, p.f[k]) * (-1 if a[k] else 1)) > 0)
        return good > .92 * all_
    for i, p in enumerate(P):
        n = SLIM[K.LOD].get(re.sub(r"(_\d+|_R|_L)+$", "", p.name)); have = mesh.tris([p])
        while n and n < have:
            q = thin(p, n / (.42 if K.LOD else 1))
            if right(p, q): P[i] = q; break
            n = n * 1.12 + 2
    return P


def build():
    """His Parts in the rest pose. Made once, handed out again and again: the kit asks for them before every picture."""
    if K.LOD and 0 not in _BUILT: K.LOD = 0; build(); K.LOD = 1          # the full one first: his stance is measured on it, and the light one has to stand the same way
    if K.LOD not in _BUILT: _hand(); stance(); waist(); K.CH.clear(); P = loosen(slim(unseen(enlarge(beneath(head() + clothes() + hung() + vault() + staff()))))); _BUILT[K.LOD] = P, [dict(c) for c in K.CH]
    P, C = _BUILT[K.LOD]; K.CH[:] = [dict(c) for c in C]; odd = [p.name for p in P if p.weights is not None and len(p.weights) != len(p.v)]; assert not odd, f"these have not one weight for each corner, and in the FBX everything after them would hang on the wrong bone: {odd}"; return [copy.copy(p) for p in P]
