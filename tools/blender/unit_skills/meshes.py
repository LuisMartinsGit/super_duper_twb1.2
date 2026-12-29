"""meshes.py - the shapes the unit skills are drawn with (Blender 5.1, no window):

    blender -b --factory-startup --python meshes.py -- <out folder> [look]

One FBX, "Unit Skills.fbx", an object a shape. They are light, not things: the shaders (Assets/Shaders/Skills) make them
appear, run, and fly apart, and the mesh tells them what they have to know in its UVs. Everything here is said in
Unity's axes (x right, y up, z ahead; metres) and turned into Blender's when the mesh is made.

    what is made of tiles (TWBSkillHologram.shader)
        UV0  x: 0 in the middle of a tile, 1 at its edge; y: when it comes, 0..1
        UV1  the middle of its tile, x y       UV2  the middle of its tile, z; a number of its own, 0..1
    what is one sheet (TWBSkillEnergy.shader)
        UV0  x: once round, or across; y: along it, 0 where it begins
        UV1  x: when it comes, y: a number of its own"""
import math, os, random, sys
import bpy
from mathutils import Vector as V, Matrix

TAU = math.tau
B = lambda p: (-p[0], -p[2], p[1])                              # Unity to Blender
rnd = random.Random(11)


class Shape:
    def __init__(s, name): s.name = name; s.v, s.f, s.u0, s.u1, s.u2 = [], [], [], [], []

    def face(s, pts, uv0, uv1, uv2, out):
        """One face, seen from the side that out points to."""
        q = [V(B(p)) for p in pts]; n = (q[1] - q[0]).cross(q[2] - q[0]); o = V(B(out)); k = len(s.v); idx = list(range(len(q)))
        if n.dot(o) < 0: idx.reverse()
        s.v += [q[i] for i in idx]; s.f.append([k + i for i in range(len(q))]); s.u0.append([uv0[i] for i in idx]); s.u1.append([uv1[i] for i in idx]); s.u2.append([uv2[i] for i in idx])

    def tile(s, rim, out, order, gap=.94, middle=None, r=None):
        """A tile: a fan about its middle. gap: how much of its place it fills."""
        c = V(middle) if middle else sum((V(p) for p in rim), V((0, 0, 0))) / len(rim); r = rnd.random() if r is None else r
        p = [c + (V(q) - c) * gap for q in rim]; n = len(p)
        for i in range(n):
            a, b = p[i], p[(i + 1) % n]; s.face([c, a, b], [(0, order), (1, order), (1, order)], [(c.x, c.y)] * 3, [(c.z, r)] * 3, out)

    def sheet(s, grid, uv, out, order=lambda i, j: 0., own=0.):
        """A grid of points [i][j]; uv(i, j); out(i, j)."""
        for i in range(len(grid) - 1):
            for j in range(len(grid[0]) - 1):
                k = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; s.face([grid[a][b] for a, b in k], [uv(a, b) for a, b in k], [(order(a, b), own) for a, b in k], [(0, 0)] * 4, out(i, j))

    def make(s):
        me = bpy.data.meshes.new(s.name); me.from_pydata([tuple(v) for v in s.v], [], s.f)
        for name, u in (("UV0", s.u0), ("UV1", s.u1), ("UV2", s.u2)): l = me.uv_layers.new(name=name); l.data.foreach_set("uv", [c for f in u for p in f for c in p])
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.update(); ob = bpy.data.objects.new(s.name, me); bpy.context.scene.collection.objects.link(ob); return ob


# --- made of tiles --------------------------------------------------------------------------------------------------

def geodesic(n):
    """The corners of a ball of triangles, and which of its triangles meet in each of them."""
    g = (1 + math.sqrt(5)) / 2; c = [V(p).normalized() for p in ((-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1))]
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    pts, key, tri = [], {}, []

    def add(p):
        p = p.normalized(); k = tuple(round(x, 5) for x in p)
        if k not in key: key[k] = len(pts); pts.append(p)
        return key[k]
    for a, b, d in F:
        a, b, d = c[a], c[b], c[d]; row = [[add(a + (b - a) * (i / n) + (d - a) * (j / n)) for j in range(n - i + 1)] for i in range(n + 1)]
        for i in range(n):
            for j in range(n - i):
                tri.append((row[i][j], row[i + 1][j], row[i][j + 1]))
                if j < n - i - 1: tri.append((row[i + 1][j], row[i + 1][j + 1], row[i][j + 1]))
    return pts, tri


def parry():
    """The swordsman's ball of hexagons, a metre in radius about its middle: 80 of them and the 12 pentagons no such ball
    goes without. It closes from the front to the back."""
    s = Shape("Parry Shell"); pts, tri = geodesic(3); mid = [sum((pts[k] for k in t), V((0, 0, 0))).normalized() for t in tri]
    for i, p in enumerate(pts):
        about = [m for m, t in zip(mid, tri) if i in t]; x = p.orthogonal().normalized(); y = p.cross(x)
        about.sort(key=lambda m: math.atan2(m.dot(y), m.dot(x))); s.tile([tuple(m) for m in about], tuple(p), .8 * (1 - p.z) / 2 + .2 * rnd.random(), .93)
    return s


def hexes(a, inside):
    """Hexagons standing on a point, a from middle to corner, whose middles are inside; (middle, corners)."""
    out = []; w = a * math.sqrt(3); h = a * 1.5
    for j in range(-40, 41):
        for i in range(-40, 41):
            c = (w * (i + (j % 2) * .5), h * j)
            if inside(*c): out.append((c, [(c[0] + a * math.cos(math.radians(90 + 60 * k)), c[1] + a * math.sin(math.radians(90 + 60 * k))) for k in range(6)]))
    return out


def charge_wall():
    """The wall an infantryman drives before him: hexagons on a curve, higher in its middle, with a bright sill."""
    s = Shape("Charge Wall"); R = 1.55; W = .98; H = 1.95; top = lambda x: H - .34 * (x / W) ** 2; on = lambda u, y: (R * math.sin(u / R), y, R * math.cos(u / R) - R + .16 * math.sin(math.pi * min(1, max(0, y / H))))
    for (u, y), rim in hexes(.158, lambda u, y: abs(u) < W and .10 < y < top(u)):
        t = u / R; s.tile([on(a, max(.02, b)) for a, b in rim], (math.sin(t), 0, math.cos(t)), min(1, .55 * abs(u) / W + .40 * y / H + .05 * rnd.random()), .92, on(u, max(.10, y)))
    for k in range(6): a, b = -W + 2 * W * k / 6, -W + 2 * W * (k + 1) / 6; s.tile([on(a, 0), on(b, 0), on(b, .075), on(a, .075)], (0, 0, 1), .3 * abs(a + b) / 2 / W, .97)
    return s


def tower_shield():
    """Shield Wall: a tower shield of light on the ground before the man; those of a rank stand edge to edge."""
    s = Shape("Tower Shield"); R = 1.5; W, H = .52, 1.78; on = lambda x, y, d=0.: ((R + d) * math.sin(x / R), y, (R + d) * math.cos(x / R) - R); o = (0, 0, 1)
    rows = (.03, .52, 1.26, H); x0, x1 = .11, W
    for q in (-1, 1):
        for i in range(3):
            a, b = rows[i], rows[i + 1]; c = .13 if i in (0, 2) else 0; e = [(q * x0, a), (q * (x1 - (c if i == 0 else 0)), a), (q * x1, a + (c if i == 0 else 0)), (q * x1, b - (c if i == 2 else 0)), (q * (x1 - (c if i == 2 else 0)), b), (q * x0, b)]
            e = [p for k, p in enumerate(e) if k == 0 or p != e[k - 1]]; s.tile([on(*p) for p in e], o, (a + b) / 2 / H * .7 + .1, .95)
    for a, b in ((.03, .60), (1.18, H + .10)): s.tile([on(-.09, a, .05), on(.09, a, .05), on(.09, b - (.09 if b > 1.5 else 0), .05), on(0, b, .05), on(-.09, b - (.09 if b > 1.5 else 0), .05)], o, a / H * .7 + .2, .93)
    s.tile([on(.235 * math.cos(math.radians(30 + 60 * k)), .89 + .235 * math.sin(math.radians(30 + 60 * k)), .10) for k in range(6)], o, .85, .97); s.tile([on(.12 * math.cos(math.radians(60 * k)), .89 + .12 * math.sin(math.radians(60 * k)), .14) for k in range(6)], o, 1., .97)
    return s


def pavise():
    """The crossbowman's pavise: tall, gabled, with a keel down its middle; it leans back on its strut."""
    s = Shape("Pavise"); W, H = .50, 1.42; lean = math.tan(math.radians(9)); on = lambda x, y: (x, y, .17 * (1 - abs(x) / W) - y * lean); rows = (.03, .42, .84, 1.18)
    for q in (-1, 1):
        for i in range(3): a, b = rows[i], rows[i + 1]; s.tile([on(q * .075, a), on(q * W, a), on(q * W, b), on(q * .075, b)], (q * .35, 0, 1), (a + b) / 2 / H * .8, .95)
        s.tile([on(q * .075, rows[3]), on(q * W, rows[3]), on(q * W * .86, rows[3] + .10), on(q * .075, H + .06)], (q * .35, 0, 1), .85, .94)
    k = lambda x, y: (x, y, .235 - y * lean); s.tile([k(-.06, .03), k(.06, .03), k(.06, H + .05), k(0, H + .17), k(-.06, H + .05)], (0, 0, 1), .5, .95)
    for q in (-1, 1): s.tile([(q * .02 + .02, .80, -.10), (q * .02 - .02, .80, -.10), (q * .02 - .02, .02, -.62), (q * .02 + .02, .02, -.62)], (q, .3, 0), .95, .9)
    return s


def screens():
    """Siege Screens: a sail of hexagons that rises before an engine and bends over it, against what falls on it. Its foot
    is the middle of the mesh; it reaches back over it."""
    s = Shape("Siege Screens"); R, W, A = 2.15, 1.42, 108; L = R * math.radians(A)
    def on(x, l):
        t = l / R; bow = .30 * (x / W) ** 2; return (x * (1 - .10 * (l / L) ** 2), (R - bow) * math.sin(t) + .02, (R - bow) * math.cos(t) - R)
    for (x, l), rim in hexes(.232, lambda x, l: abs(x) < W * (1 - .16 * (l / L) ** 3) and .16 < l < L - .55 * (x / W) ** 2):
        t = l / R; s.tile([on(a, max(.0, b)) for a, b in rim], (0, math.sin(t), math.cos(t)), min(1, .82 * l / L + .13 * abs(x) / W + .05 * rnd.random()), .93, on(x, l))
    for k in range(8): a, b = -W + 2 * W * k / 8, -W + 2 * W * (k + 1) / 8; s.tile([on(a, 0), on(b, 0), on(b, .11), on(a, .11)], (0, 0, 1), .1 * rnd.random(), .97)
    return s


# --- one sheet ------------------------------------------------------------------------------------------------------

def prow():
    """What a rider breaks the air with: a bow wave from its point ahead back over horse and man, and the streaks it leaves."""
    s = Shape("Prow"); N, M, A = 14, 22, math.radians(128); L = 2.5
    def on(u, f): r = 1.02 * u ** .56; return (r * .92 * math.sin(f), 1.02 + r * 1.10 * math.cos(f) * (1.02 if math.cos(f) > 0 else .84), 2.55 - L * u)
    g = [[on(i / N + 1e-3, -A + 2 * A * j / M) for j in range(M + 1)] for i in range(N + 1)]; s.sheet(g, lambda i, j: (j / M, i / N), lambda i, j: (math.sin(-A + 2 * A * j / M), math.cos(-A + 2 * A * j / M), .4), lambda i, j: i / N * .5, 0.)
    for k in range(13):
        f = -A * .98 + 2 * A * .98 * k / 12 + rnd.uniform(-.06, .06); u = rnd.uniform(.55, 1.0); p = V(on(u, f)); n = V((math.sin(f), math.cos(f), 0)); w = V((math.cos(f), -math.sin(f), 0)) * rnd.uniform(.018, .040); ln = rnd.uniform(1.5, 2.9); o = rnd.random()
        g = [[tuple(p + n * .05 * i / 6 + V((0, 0, -ln * i / 6)) + w * q * (1 - .8 * i / 6)) for q in (-1, 1)] for i in range(7)]; s.sheet(g, lambda i, j: (j, i / 6), lambda i, j: tuple(n), lambda i, j: .4 + .1 * i / 6, .1 + .9 * o)
    return s


def sweep():
    """The full circle of a reckless blow, a metre in radius: a blade of light, and two thinner ones that follow it."""
    s = Shape("Sweep"); N = 72
    for y, r0, r1, rise, own in ((.0, .30, 1.0, .10, 0.), (.17, .52, .93, .06, .5), (-.15, .46, .97, .04, 1.)):
        g = [[((r0 + (r1 - r0) * j / 3) * math.sin(TAU * i / N), y + rise * (j / 3) ** 2, (r0 + (r1 - r0) * j / 3) * math.cos(TAU * i / N)) for j in range(4)] for i in range(N + 1)]
        s.sheet(g, lambda i, j: (i / N, j / 3), lambda i, j: (0, 1, 0), lambda i, j: 0., own)
    return s


def wave():
    """A ring of force, a metre in radius: a low wall that leans out."""
    s = Shape("Wave"); N = 64; g = [[((1 - .16 * (1 - j / 4)) * math.sin(TAU * i / N), j / 4, (1 - .16 * (1 - j / 4)) * math.cos(TAU * i / N)) for j in range(5)] for i in range(N + 1)]
    s.sheet(g, lambda i, j: (i / N, j / 4), lambda i, j: (math.sin(TAU * i / N), 0, math.cos(TAU * i / N))); return s


def ball(name, r=1., n=24, m=12, squeeze=(1, 1, 1)):
    s = Shape(name); g = [[(r * squeeze[0] * math.sin(math.pi * j / m) * math.sin(TAU * i / n), r * squeeze[1] * math.sin(math.pi * j / m) * math.cos(TAU * i / n), -r * squeeze[2] * math.cos(math.pi * j / m)) for j in range(m + 1)] for i in range(n + 1)]
    s.sheet(g, lambda i, j: (i / n, j / m), lambda i, j: tuple(V(g[i][j]) + V(g[i + 1][j + 1]))); return s


def gather():
    """What draws in to a charge: 22 needles that point to one place, from every side of it, their heads there."""
    s = Shape("Gather")
    for k in range(22):
        z = 1 - 2 * (k + .5) / 22; a = k * 2.39996; d = V((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)); x = d.orthogonal().normalized(); w = .020 + .016 * rnd.random(); o = rnd.random()
        for y in (x, d.cross(x)): g = [[tuple(d * (.18 + .82 * i / 4) + y * w * q * math.sin(math.pi * min(1, .12 + i / 4))) for q in (-1, 1)] for i in range(5)]; s.sheet(g, lambda i, j: (j, i / 4), lambda i, j: tuple(d.cross(y)), lambda i, j: 0., o)
    return s


def ring(name, r=1., w=.05, n=56, teeth=0):
    """A thin ring about z, with marks on it if asked."""
    s = Shape(name)
    g = [[((r - w + 2 * w * j) * math.cos(TAU * i / n), (r - w + 2 * w * j) * math.sin(TAU * i / n), 0) for j in range(2)] for i in range(n + 1)]; s.sheet(g, lambda i, j: (i / n, j), lambda i, j: (0, 0, 1))
    for k in range(teeth):
        a = TAU * k / teeth; c, q = math.cos(a), math.sin(a); L = .20 if k % (teeth // 4) == 0 else .09; h = .012 if k % (teeth // 4) else .022; P = lambda u, v: (u * c - v * q, u * q + v * c, 0)
        s.face([P(r - w - L, -h), P(r - w - .015, -h), P(r - w - .015, h), P(r - w - L, h)], [(k / teeth, 0), (k / teeth, 1), (k / teeth, 1), (k / teeth, 0)], [(0, 1)] * 4, [(0, 0)] * 4, (0, 0, 1))
    return s


def lance():
    """The charged shot: a needle of light a metre and a half long, four swept fins, and two ribbons wound about it."""
    s = Shape("Lance"); n, m = 10, 10; prof = lambda t: .085 * (math.sin(math.pi * min(1., t * 1.0) ** .62)) ** .8 * (1 - .55 * t) + .002
    g = [[(prof(j / m) * math.sin(TAU * i / n), prof(j / m) * math.cos(TAU * i / n), .62 - 1.5 * j / m) for j in range(m + 1)] for i in range(n + 1)]; s.sheet(g, lambda i, j: (i / n, j / m), lambda i, j: (math.sin(TAU * i / n), math.cos(TAU * i / n), 0), own=0.)
    for k in range(4):
        a = TAU * k / 4 + math.pi / 4; d = V((math.sin(a), math.cos(a), 0)); q = [V((0, 0, .34)), V((0, 0, -.30)), d * .27 + V((0, 0, -.62)), d * .20 + V((0, 0, -.26))]
        s.face([tuple(p) for p in q], [(0, .1), (0, .7), (1, 1), (1, .6)], [(0, .35)] * 4, [(0, 0)] * 4, tuple(d.cross(V((0, 0, 1)))))
    for k in range(2):
        g = []
        for i in range(37): t = i / 36; a = TAU * (1.6 * t + k / 2); r = .10 + .16 * t; c = V((r * math.sin(a), r * math.cos(a), .46 - 1.9 * t)); w = .030 * math.sin(math.pi * (t * .9 + .08)); u = V((math.sin(a), math.cos(a), 0)); g.append([tuple(c - u * w), tuple(c + u * w)])
        s.sheet(g, lambda i, j: (j, i / 36), lambda i, j: (1, 0, 0), own=.7)
    return s


def flash():
    """Light that breaks out ahead: a star of eight blades, the longest straight on."""
    s = Shape("Flash")
    for k in range(9):
        d = V((0, 0, 1)) if k == 0 else V((math.cos(TAU * k / 8) * .75, math.sin(TAU * k / 8) * .75, .55)).normalized(); L = 1. if k == 0 else (.62 if k % 2 else .40); x = d.orthogonal().normalized()
        for y in (x, d.cross(x)): g = [[tuple(d * L * i / 5 + y * q * .10 * math.sin(math.pi * min(1, .10 + .9 * (1 - i / 5) ** 1.4)) * (1 if k == 0 else .7)) for q in (-1, 1)] for i in range(6)]; s.sheet(g, lambda i, j: (j, i / 5), lambda i, j: tuple(d.cross(y)), own=k / 9)
    return s


def fan():
    """What a cannon loads with splinters: needles of light out of one point, a metre long, eighteen degrees to each side
    and flatter than it is wide. The needles in its middle go farthest; each is a cross of two blades."""
    s = Shape("Fan"); own = random.Random(5); n = 44
    for k in range(n):
        side = (k + .5) / n * 2 - 1; a = math.radians(18) * side; up = math.radians(own.uniform(-2.5, 7)); d = V((math.sin(a) * math.cos(up), math.sin(up), math.cos(a) * math.cos(up))).normalized()
        L = (1 - .16 * side * side) * own.uniform(.72, 1); near = own.uniform(.02, .10); w = own.uniform(.006, .012); x = d.orthogonal().normalized(); when = own.uniform(0, .25)
        for y in (x, d.cross(x)): g = [[tuple(d * (near + (L - near) * i / 5) + y * q * w * math.sin(math.pi * min(1, .12 + .88 * (i / 5) ** .7))) for q in (-1, 1)] for i in range(6)]; s.sheet(g, lambda i, j: (j, i / 5), lambda i, j, y=y, d=d: tuple(d.cross(y)), order=lambda i, j, when=when: when, own=k / n)
    return s


SHAPES = [parry, charge_wall, tower_shield, pavise, screens, prow, sweep, wave, lambda: ball("Orb"), lambda: ball("Arrow Glow", 1., 14, 12, (.105, .105, .74)), gather, lambda: ring("Ring"), lambda: ring("Sight", 1., .028, 64, 24), lance, flash, fan]


def main(out, look):
    bpy.ops.wm.read_factory_settings(use_empty=True); obs = [f().make() for f in SHAPES]
    for o in obs: b = [V(c) for c in o.bound_box]; lo = [min(c[i] for c in b) for i in range(3)]; hi = [max(c[i] for c in b) for i in range(3)]; print(f"{o.name:14s} {sum(len(p.vertices) - 2 for p in o.data.polygons):5d} triangles  x {-hi[0]:.2f}..{-lo[0]:.2f}  y {lo[2]:.2f}..{hi[2]:.2f}  z {-hi[1]:.2f}..{-lo[1]:.2f}", flush=True)
    os.makedirs(out, exist_ok=True); bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=out + "/Unit Skills.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False)
    if look: picture(obs, out)


def picture(obs, out):
    """All of them side by side, lit as light."""
    sc = bpy.context.scene; m = bpy.data.materials.new("light"); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
    uv = N("ShaderNodeUVMap"); uv.uv_map = "UV0"; sep = N("ShaderNodeSeparateXYZ"); L(uv.outputs[0], sep.inputs[0]); p = N("ShaderNodeMath"); p.operation = "POWER"; L(sep.outputs[0], p.inputs[0]); p.inputs[1].default_value = 7
    e = N("ShaderNodeEmission"); mix = N("ShaderNodeMix"); mix.data_type = "RGBA"; L(p.outputs[0], mix.inputs[0]); mix.inputs[6].default_value = (.01, .10, .55, 1); mix.inputs[7].default_value = (.25, .85, 1., 1); L(mix.outputs[2], e.inputs[0]); e.inputs[1].default_value = 1.4
    tr = N("ShaderNodeBsdfTransparent"); ms = N("ShaderNodeMixShader"); f = N("ShaderNodeMath"); f.operation = "MULTIPLY_ADD"; L(p.outputs[0], f.inputs[0]); f.inputs[1].default_value = .6; f.inputs[2].default_value = .3; L(f.outputs[0], ms.inputs[0]); L(tr.outputs[0], ms.inputs[1]); L(e.outputs[0], ms.inputs[2]); o = N("ShaderNodeOutputMaterial"); L(ms.outputs[0], o.inputs[0]); m.surface_render_method = "BLENDED"
    for i, ob in enumerate(obs): ob.data.materials.append(m); ob.location = (-(i % 5) * 3.5, (i // 5) * 4.4, 0 if ob.name not in ("Parry Shell", "Orb", "Gather", "Ring", "Sight") else 1)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.035, .045, .05, 1)
    c = bpy.data.objects.new("eye", bpy.data.cameras.new("eye")); sc.collection.objects.link(c); c.location = (-3, -15, 11); c.rotation_euler = (V((-7, 4.6, 0)) - V((-3, -15, 11))).to_track_quat("-Z", "Y").to_euler(); c.data.lens = 38; sc.camera = c
    sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.resolution_x, sc.render.resolution_y = 1400, 900; sc.view_settings.view_transform = "Standard"; sc.render.filepath = out + "/shapes.png"; bpy.ops.render.render(write_still=True)


a = sys.argv[sys.argv.index("--") + 1:]; main(a[0], len(a) > 1)
