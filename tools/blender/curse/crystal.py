"""crystal.py - what the curse's nodes are cut from (Blender 5.1).

Space is Unity's: x right, y up, z forward, metres. Every facet is a fan of triangles about its own middle, so that
the shader (TWB/Curse/Node) knows how far each point is from the facet's cut edge. A corner carries:

    colour  r 0 at the piece's root, 1 at its tip; g how much sky it sees; b the facet's tone; a the heart's light on it
    UV0     1 on the cut edge, 0 in the facet's middle; metres from one to the other
    UV1, UV2.x   the piece's root: it grows out of that point
    UV2.y   when it grows, 0 first .. 1 last; + 2 when it is the heart itself: light, not crystal
    UV3     what the thing was before the curse took it: its colour, five bits a channel (sRGB), as whole numbers a half
            float holds exactly, for the player build makes one of this channel. x: 1 + red * 32 + green (0: it was never anything else), y: blue
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from bpy_extras.io_utils import axis_conversion

TAU = math.tau
A = lambda *p: np.array(p, float)
unit = lambda v: np.asarray(v, float) / max(np.linalg.norm(v), 1e-9)


class Piece:
    """An object of the FBX: what moves by itself is one."""

    def __init__(s, name, seed=1):
        s.name, s.q = name, np.random.default_rng(seed)
        s.tris, s.t, s.tone, s.edge, s.root, s.order, s.was, s.of = [], [], [], [], [], [], [], []
        s.pieces = 0

    def facet(s, pts, ts, tone, root, order, heart=False, was=0.0, fan=True):
        pts = [np.asarray(p, float) for p in pts]
        order = min(order, 1.0) + (2.0 if heart else 0.0)
        if not fan:
            s._tri(pts, ts, tone, [(0, 9)] * 3, root, order, was)
            return
        c, tc = sum(pts) / len(pts), sum(ts) / len(ts)
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            if np.linalg.norm(np.cross(b - a, c - a)) < 1e-9: continue
            far = np.linalg.norm(np.cross(b - a, c - a)) / max(np.linalg.norm(b - a), 1e-9)
            s._tri([a, b, c], [ts[i], ts[(i + 1) % len(pts)], tc], tone, [(1, far), (1, far), (0, far)], root, order, was)

    def _tri(s, p, t, tone, edge, root, order, was):
        s.tris.append(p); s.t.append(t); s.tone.append(tone); s.edge.append(edge); s.root.append(tuple(root)); s.order.append(order); s.was.append(was); s.of.append(s.pieces)

    def rnd(s, a, b): return s.q.uniform(a, b)

    # ── pieces ──────────────────────────────────────────────────────────

    def loft(s, spine, size, sides=6, up=(0, 1, 0), roll=0.0, order=0.0, jag=0.06, heart=False, tones=(0.05, 0.95), ts=None, root=None, step=0.5):
        """A crystal grown along a line: spine = points, size = (width, height) at each, 0 for a point. Every ring is turned
        half a side against the last, so its faces are triangles and catch the light apart."""
        s.pieces += 1; P = [np.asarray(p, float) for p in spine]; n = len(P); up = np.asarray(up, float)
        size = [(z, z) if np.isscalar(z) else z for z in size]
        lens = np.cumsum([0] + [np.linalg.norm(P[i + 1] - P[i]) for i in range(n - 1)]); ts = ts or list(lens / lens[-1])
        root = P[0] if root is None else root
        rings = []
        for i in range(n):
            d = unit((P[min(i + 1, n - 1)] - P[max(i - 1, 0)]))
            x = np.cross(up, d); x = unit(x) if np.linalg.norm(x) > 1e-3 else unit(np.cross(A(0, 0, 1), d)); y = np.cross(d, x)
            w, h = size[i][0] / 2, size[i][1] / 2
            if max(w, h) < 1e-4: rings.append([P[i]]); continue
            r = []
            for k in range(sides):
                a = TAU * (k + step * (i % 2)) / sides + roll
                j = 1 + s.rnd(-jag, jag)
                r.append(P[i] + x * math.cos(a) * w * j + y * math.sin(a) * h * j + d * s.rnd(-jag, jag) * min(w, h))
            rings.append(r)
        tone = lambda: s.rnd(*tones)
        for i in range(n - 1):
            a, b = rings[i], rings[i + 1]
            if len(a) == 1 and len(b) == 1: continue
            for k in range(sides):
                m = (k + 1) % sides
                if len(a) == 1: s.facet([a[0], b[k], b[m]], [ts[i], ts[i + 1], ts[i + 1]], tone(), root, order, heart)
                elif len(b) == 1: s.facet([a[m], a[k], b[0]], [ts[i], ts[i], ts[i + 1]], tone(), root, order, heart)
                elif step == 0: s.facet([a[k], b[k], b[m], a[m]], [ts[i], ts[i + 1], ts[i + 1], ts[i]], tone(), root, order, heart)
                elif i % 2 == 0:
                    s.facet([a[k], b[k], a[m]], [ts[i], ts[i + 1], ts[i]], tone(), root, order, heart)
                    s.facet([a[m], b[k], b[m]], [ts[i], ts[i + 1], ts[i + 1]], tone(), root, order, heart)
                else:
                    s.facet([a[k], b[k], b[m]], [ts[i], ts[i + 1], ts[i + 1]], tone(), root, order, heart)
                    s.facet([a[k], b[m], a[m]], [ts[i], ts[i + 1], ts[i]], tone(), root, order, heart)
        for ring, i, end in ((rings[0], 0, True), (rings[-1], n - 1, False)):
            if len(ring) > 1: s.facet(ring if end else ring[::-1], [ts[i]] * len(ring), tone(), root, order, heart)

    def spike(s, base, direction, L, w, sides=6, cut=0.78, flat=0.7, order=0.0, sink=0.06, heart=False):
        """A cut crystal: straight sides, shoulders at different heights, a chisel tip."""
        s.pieces += 1; d = unit(direction); o = np.asarray(base, float)
        a = A(0, 1, 0) if abs(d[1]) < 0.92 else A(1, 0, 0); x = unit(np.cross(a, d)); z = np.cross(d, x)
        a0 = s.rnd(0, TAU); x, z = x * math.cos(a0) + z * math.sin(a0), z * math.cos(a0) - x * math.sin(a0)
        ang = [TAU * k / sides + s.rnd(-0.17, 0.17) for k in range(sides)]; rad = [w / 2 * s.rnd(0.86, 1.08) for _ in ang]; lean = s.rnd(0, TAU)
        at = lambda t, k, r: o + d * t + (x * math.cos(ang[k]) + z * math.sin(ang[k]) * flat) * rad[k] * r
        sh = [L * min(0.96, max(0.4, cut + 0.37 * (w / L) * math.cos(ang[k] - lean) + s.rnd(-0.03, 0.03))) for k in range(sides)]
        tip = o + d * L + (x * math.cos(lean) + z * math.sin(lean) * flat) * w * 0.2
        B, T = [at(-sink, k, 0.86) for k in range(sides)], [at(sh[k], k, 1.0) for k in range(sides)]
        for k in range(sides):
            m = (k + 1) % sides; tone = s.rnd(0.05, 1)
            s.facet([B[k], B[m], T[m], T[k]][::-1], [0, 0, sh[m] / L, sh[k] / L][::-1], tone, o, order, heart)
            s.facet([T[k], T[m], tip][::-1], [sh[k] / L, sh[m] / L, 1][::-1], min(1, 0.4 + 0.6 * s.q.random()), o, order, heart)

    def claw(s, base, way, bend, L, w, h=None, segs=5, sides=4, order=0.0, thin=1.0, up=None, belly=0.25):
        """A blade that bends as it grows: from base along way, turning toward bend, to a point."""
        p, d, b = np.asarray(base, float), unit(way), np.asarray(bend, float); pts, size = [], []
        for i in range(segs + 1):
            t = i / segs; pts.append(p.copy()); r = (1 - t) ** thin * (1 + belly * math.sin(math.pi * min(1, t * 1.6)))
            size.append((w * r, (h or w) * r) if i < segs else 0.0); d = unit(d + b / segs); p = p + d * L / segs
        if up is None: up = np.cross(unit(way), unit(b)) if np.linalg.norm(np.cross(way, b)) > 1e-3 else A(0, 1, 0)
        s.loft(pts, size, sides, up=up, order=order, jag=0.05)

    def druse(s, p, n, L, w, count, order=0.0, spread=0.6, up=0.5):
        """Crystals grown side by side from one spot."""
        n = unit(n); d0 = unit(n + A(0, up, 0)); a = A(0, 1, 0) if abs(n[1]) < 0.92 else A(1, 0, 0); x = unit(np.cross(a, n)); z = np.cross(n, x)
        for i in range(count):
            a = i * 2.399 + s.rnd(-0.4, 0.4); r = 0.55 * w * math.sqrt(i); o = x * math.cos(a) + z * math.sin(a)
            s.spike(np.asarray(p) + o * r, d0 + o * spread * (i / max(count - 1, 1)), L * (1 - 0.62 * i / max(count, 1)) * s.rnd(0.85, 1.12), w * (1 - 0.4 * i / count) * s.rnd(0.85, 1.15), 6 if i < 2 else 5, s.rnd(0.68, 0.82), order=min(1, order + 0.02 * i), sink=0.25 * w)


# ── light ────────────────────────────────────────────────────────────────────────────────────────────────────────────

def light(pieces, places=None, hearts=(), reach=0.9, rays=28, ground=None, far=1.1):
    """How much sky each corner sees, with everything where it stands at rest, and how much of the hearts' light it gets.
    places: piece name -> (matrix 3x3, offset) for each time it is there; hearts: (point, strength)."""
    places = places or {}; vs, fs = [], []
    where = {p.name: places.get(p.name) or [(np.eye(3), A(0, 0, 0))] for p in pieces}
    for p in pieces:
        T = np.array(p.tris)
        for M, o in where[p.name]: i = len(vs); W = (T.reshape(-1, 3) @ M.T) + o; vs += [tuple(v) for v in W]; fs += [(i + 3 * k, i + 3 * k + 1, i + 3 * k + 2) for k in range(len(T))]
    if ground is not None: i = len(vs); vs += [(-30, ground, -30), (30, ground, -30), (30, ground, 30), (-30, ground, 30)]; fs += [(i, i + 1, i + 2), (i, i + 2, i + 3)]
    tree = BVHTree.FromPolygons(vs, fs); q = np.random.default_rng(5); g = (1 + 5 ** 0.5) / 2
    dirs = np.array([[math.sqrt(1 - (z := 1 - (2 * i + 1) / (2 * rays)) ** 2) * math.cos(TAU * i / g), math.sqrt(1 - z * z) * math.sin(TAU * i / g), z] for i in range(rays)])
    for p in pieces:
        M, o = where[p.name][0]; p.sky, p.glow = [], []
        for tri, order in zip(p.tris, p.order):
            W = [M @ v + o for v in tri]; n = unit(np.cross(W[1] - W[0], W[2] - W[0])); mid = sum(W) / 3
            x = unit(np.cross(n, A(0.3, 0.9, 0.1))); y = np.cross(n, x); D = dirs @ np.array([x, y, n])
            sky, glow = [], []
            for w in W:
                at = V(w * 0.86 + mid * 0.14 + n * 0.008); hit = 0.0
                for d in D:
                    r = tree.ray_cast(at, V(d), far)
                    if r[0] is not None: hit += 1 - r[3] / far
                sky.append(max(0.0, 1 - 1.35 * hit / rays))
                e = 0.0
                for h, k in hearts:
                    to = np.asarray(h) - w; l = np.linalg.norm(to); e += k * (0.55 + 0.45 * float(n @ to) / max(l, 1e-6)) / (1 + (l / (reach * 0.45)) ** 2)
                glow.append(min(1.0, max(0.0, e)))
            p.sky.append(sky); p.glow.append([1.0] * 3 if order >= 2 else glow)


# ── into Blender and out ─────────────────────────────────────────────────────────────────────────────────────────────

def pack(rgb):
    r, g, b = (int(round(min(max(float(c), 0), 1) * 31)) for c in rgb)
    return (1 + r * 1024 + g * 32 + b) / 32769.0                           # sRGB, five bits each; never 0


def whole(was):
    v = round(was * 32769) - 1; return (1 + (v >> 5), v & 31) if v >= 0 else (0, 0)


def mesh(p):
    me = bpy.data.meshes.new(p.name); n = len(p.tris)
    P = np.array(p.tris).reshape(-1, 3) * A(-1, 1, 1)
    me.from_pydata([tuple(v) for v in P], [], [(3 * i + 2, 3 * i + 1, 3 * i) for i in range(n)])       # right-handed in the file: mirrored, and turned
    c = me.color_attributes.new("paint", "BYTE_COLOR", "CORNER"); uv = [me.uv_layers.new(name=k) for k in ("cut", "rootA", "rootB", "was")]
    for i, poly in enumerate(me.polygons):
        poly.use_smooth = False
        for li in poly.loop_indices:
            k = me.loops[li].vertex_index % 3
            c.data[li].color_srgb = (p.t[i][k], p.sky[i][k], p.tone[i], p.glow[i][k]); uv[0].data[li].uv = p.edge[i][k]
            r = p.root[i]; uv[1].data[li].uv = (r[0], r[1]); uv[2].data[li].uv = (r[2], p.order[i]); uv[3].data[li].uv = whole(p.was[i])
    me.update(); return me


def outward(p):
    """Every piece is closed: turns the facets that look in. (A lofted line may run either way.)"""
    groups = {}
    for i, k in enumerate(p.of): groups.setdefault(k, []).append(i)
    for ids in groups.values():
        vol = sum(np.dot(p.tris[i][0] - np.asarray(p.root[i]), np.cross(p.tris[i][1] - np.asarray(p.root[i]), p.tris[i][2] - np.asarray(p.root[i]))) for i in ids)
        if vol < 0:
            for i in ids:
                a, b, c = p.tris[i]; p.tris[i] = [b, a, c]
                x, y, z = p.t[i]; p.t[i] = [y, x, z]; e = p.edge[i]; p.edge[i] = [e[1], e[0], e[2]]


def soften(p, flat=16, sharp=46):
    """A cut edge shows where the crystal turns: between facets that nearly lie in one plane it is thin, or gone."""
    N = [unit(np.cross(t[1] - t[0], t[2] - t[0])) for t in p.tris]; at = {}; key = lambda v: tuple(np.round(v, 4))
    ids = [i for i in range(len(p.tris)) if p.edge[i][0][0] == 1]
    for i in ids: at.setdefault((p.of[i], frozenset((key(p.tris[i][0]), key(p.tris[i][1])))), []).append(i)
    for (_, _), two in at.items():
        for i in two:
            far = p.edge[i][0][1]; turn = max((math.degrees(math.acos(max(-1, min(1, float(N[i] @ N[j]))))) for j in two if j != i), default=30)
            k = min(1.0, max(0.0, (turn - flat) / (sharp - flat))); p.edge[i] = [(0, 9)] * 3 if k < .08 else [(1, far / k), (1, far / k), (0, far / k)]


def export(pieces, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for p in pieces:
        o = bpy.data.objects.new(p.name, mesh(p)); bpy.context.scene.collection.objects.link(o)
        o.matrix_world = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted()
    bpy.ops.export_scene.fbx(filepath=path, use_selection=False, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=False, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, colors_type="SRGB", use_custom_props=False)


# ── a look at it ─────────────────────────────────────────────────────────────────────────────────────────────────────

DEEP, BODY, TIP, HEART = (0.060, 0.022, 0.125), (0.200, 0.330, 0.190), (0.760, 0.800, 0.720), (0.80, 0.16, 1.0)


class Nodes:
    def __init__(s, mat): mat.use_nodes = True; s.t = mat.node_tree; s.t.nodes.clear()

    def __call__(s, kind, _out=None, **inputs):
        n = s.t.nodes.new(kind)
        for k, v in inputs.items():
            if k.startswith("p_"): setattr(n, k[2:], v); continue
            i = n.inputs[int(k[1:])] if k[0] == "i" and k[1:].isdigit() else n.inputs[k.replace("_", " ")]
            if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, i)
            else: i.default_value = v
        return n if _out is None else n.outputs[_out]

    def m(s, op, a, b=0.0, c=0.0): return s("ShaderNodeMath", 0, p_operation=op, i0=a, i1=b, i2=c)
    def step(s, a, b, x): return s("ShaderNodeMapRange", 0, p_interpolation_type="SMOOTHSTEP", Value=x, From_Min=a, From_Max=b)

    def mix(s, f, a, b):
        n = s.t.nodes.new("ShaderNodeMix"); n.data_type = "RGBA"
        for i, v in zip([i for i in n.inputs if i.enabled], (f, a, b)):
            if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, i)
            else: i.default_value = (*v, 1.0) if isinstance(v, tuple) and len(v) == 3 else v
        return [o for o in n.outputs if o.enabled][0]


def material():
    """As the game's shader paints it, near enough to judge a shape and its light by."""
    old = bpy.data.materials.get("Crystal")
    if old: return old
    mat = bpy.data.materials.new("Crystal"); g = Nodes(mat)
    paint = g("ShaderNodeAttribute", p_attribute_name="paint"); sep = g("ShaderNodeSeparateColor", i0=paint.outputs["Color"]); lin = lambda x: g.m("POWER", x, 1 / 2.2)
    t, sky, tone, glow = lin(sep.outputs[0]), lin(sep.outputs[1]), lin(sep.outputs[2]), paint.outputs["Alpha"]
    uv = g("ShaderNodeSeparateXYZ", i0=g("ShaderNodeUVMap", 0, p_uv_map="cut")); b = g("ShaderNodeSeparateXYZ", i0=g("ShaderNodeUVMap", 0, p_uv_map="rootB")); heart = g.m("GREATER_THAN", b.outputs[1], 1.5)
    was = g("ShaderNodeAttribute", 0, p_attribute_name="wascolour"); taken = g("ShaderNodeAttribute", p_attribute_name="wascolour").outputs["Alpha"]
    edge = g.m("SUBTRACT", 1.0, g.step(0.008, 0.022, g.m("MULTIPLY", g.m("SUBTRACT", 1.0, uv.outputs[0]), uv.outputs[1])))
    body = g.mix(g.step(0.1, 0.62, tone), tuple(c * 1.7 for c in DEEP), BODY); body = g.mix(g.m("MULTIPLY", g.step(0.62, 1.0, tone), 0.55), body, TIP)
    c = g.mix(g.step(0.0, 0.7, t), tuple(c * 1.2 for c in DEEP), body); c = g.mix(g.m("MULTIPLY", g.step(0.6, 1.0, t), 0.5), c, TIP)
    c = g.mix(g.m("MULTIPLY", taken, 0.55), c, was)
    co = g("ShaderNodeTexCoord", "Object"); vor = g("ShaderNodeTexVoronoi", 1, Vector=co, Scale=5.5); inner = g("ShaderNodeSeparateColor", 0, i0=vor)
    k = g.m("MULTIPLY", g.m("ADD", 0.62, g.m("MULTIPLY", inner, 0.7)), g.m("ADD", 0.22, g.m("MULTIPLY", sky, 0.85)))
    c = g("ShaderNodeVectorMath", 0, p_operation="SCALE", i0=c, Scale=k); c = g.mix(g.m("MULTIPLY", edge, g.m("ADD", 0.25, g.m("MULTIPLY", t, 0.5))), c, TIP)
    lw = g("ShaderNodeLayerWeight", "Facing", Blend=0.35); c = g.mix(g.m("MULTIPLY", g.m("POWER", lw, 2.5), 0.35), c, TIP)
    e = g("ShaderNodeVectorMath", 0, p_operation="SCALE", i0=(*HEART,), Scale=g.m("MULTIPLY", g.m("POWER", glow, 1.4), 1.5))
    s = g("ShaderNodeBsdfPrincipled", Base_Color=c, Roughness=0.24, Emission_Color=e, Emission_Strength=1.0)
    core = g("ShaderNodeEmission", 0, Color=g.mix(g.m("POWER", lw, 1.0), (1.0, 0.72, 1.0), HEART), Strength=3.2)
    g.t.links.new(g("ShaderNodeMixShader", 0, i0=heart, i1=s.outputs[0], i2=core), g("ShaderNodeOutputMaterial").inputs[0]); return mat


def look(pieces, path, places=None, eye=(-3, 2, 4), at=(0, .5, 0), wide=2.6, size=(1000, 760), man=None):
    """Everything where it stands, painted. man: x, z of a post as tall as a soldier (1.8 m)."""
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    sc = bpy.context.scene; col = sc.collection; turn = np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0]], float)       # Unity's space as Blender sees it, unmirrored
    for p in pieces:
        T = np.array(p.tris).reshape(-1, 3); n = len(p.tris)
        for M, o in (places or {}).get(p.name) or [(np.eye(3), A(0, 0, 0))]:
            me = bpy.data.meshes.new(p.name); W = ((T.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3) @ np.asarray(M).T) + o) @ turn.T
            me.from_pydata([tuple(v) for v in W], [], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(n)])
            c = me.color_attributes.new("paint", "FLOAT_COLOR", "CORNER"); w = me.color_attributes.new("wascolour", "FLOAT_COLOR", "CORNER"); a, b = me.uv_layers.new(name="cut"), me.uv_layers.new(name="rootB")
            srgb = lambda x: x ** 2.2
            c.data.foreach_set("color", np.array([(srgb(p.t[i][k]), srgb(p.sky[i][k]), srgb(p.tone[i]), p.glow[i][k]) for i in range(n) for k in (2, 1, 0)], np.float32).ravel())
            def before(x):
                if x <= 0: return (0, 0, 0, 0)
                v = int(round(x * 32769)) - 1; return (*(srgb(y / 31) for y in (v >> 10, v >> 5 & 31, v & 31)), 1)
            w.data.foreach_set("color", np.array([before(p.was[i]) for i in range(n) for _ in range(3)], np.float32).ravel())
            a.data.foreach_set("uv", np.array([p.edge[i][k] for i in range(n) for k in (2, 1, 0)], np.float32).ravel()); b.data.foreach_set("uv", np.array([(p.root[i][2], p.order[i]) for i in range(n) for _ in range(3)], np.float32).ravel())
            me.materials.append(material()); o = bpy.data.objects.new(p.name, me); col.objects.link(o)
    def plain(name, c, verts, faces):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(turn @ A(*v)) for v in verts], [], faces); m = bpy.data.materials.new(name); g = Nodes(m)
        g.t.links.new(g("ShaderNodeBsdfDiffuse", 0, Color=(*c, 1)), g("ShaderNodeOutputMaterial").inputs[0]); me.materials.append(m); col.objects.link(bpy.data.objects.new(name, me))
    plain("ground", (0.085, 0.088, 0.062), [(-40, 0, -40), (40, 0, -40), (40, 0, 40), (-40, 0, 40)], [(0, 1, 2, 3)])
    if man:
        x, z = man; r = 0.22; plain("man", (0.45, 0.20, 0.10), [(x + a * r, y, z + b * r) for y in (0, 1.8) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    w = bpy.data.worlds.get("sky") or bpy.data.worlds.new("sky"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.42, 0.50, 0.66, 1); bg.inputs[1].default_value = 0.7
    l = bpy.data.lights.new("sun", "SUN"); l.energy = 3.4; l.color = (1, 0.9, 0.76); l.angle = 0.05; o = bpy.data.objects.new("sun", l); o.rotation_euler = (math.radians(46), math.radians(8), math.radians(140)); col.objects.link(o)
    sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 24; sc.render.resolution_x, sc.render.resolution_y = size; sc.view_settings.view_transform = "Standard"; sc.render.image_settings.file_format = "PNG"
    c = bpy.data.objects.new("eye", bpy.data.cameras.new("eye")); col.objects.link(c); e, a = V(turn @ A(*eye)), V(turn @ A(*at)); c.location = e; c.rotation_euler = (a - e).to_track_quat("-Z", "Y").to_euler()
    c.data.lens_unit = "FOV"; c.data.angle = 2 * math.atan(wide / 2 / (a - e).length); sc.camera = c; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
