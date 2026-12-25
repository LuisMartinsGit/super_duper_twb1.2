"""Builds the curse's standing crystal in Blender (docs/Design/Art_Direction.md, 6.6).

    blender -b -P tools/blender/curse/build_crystals.py

Writes into Assets/GameData/Art/Curse:
    Curse Growth.fbx          blades, shards, teeth of the edge, spires
    Savannah Rocks Curse.fbx  for every rock and shrub of the savannah kit, the
                              crystal that breaks out of it, named "On_" + it
Then run Waning Border > Art > Curse Crystal: Import Kit in Unity.

What a mesh carries for TWB/Curse/Crystal:
    colour  r 0 at the root, 1 at the tip; b the facet's tone;
            a how high in the rock it grows
    UV0     place on the facet: x -1..1 across it, y 1 at the cut shoulder
    UV1, UV2.x  the spike's root: it grows out of that point
"""

import math
import os
import bpy
import numpy as np
from bpy_extras.io_utils import axis_conversion

PROJECT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")
ART = os.path.join(PROJECT, "Assets", "GameData", "Art", "Curse")
SAVANNAH = os.path.join(PROJECT, "Assets", "GameData", "Scenes", "Maps", "Yiel Lymwerra", "Savannah")
rng = np.random.default_rng(1224)


class Mesh:
    def __init__(s):
        s.v = []
        s.f = []
        s.c = []
        s.u = []
        s.b = []

    def face(s, pts, cols, us, base, h):
        i = len(s.v)
        s.v += [tuple(p) for p in pts]
        s.f.append(tuple(range(i, i + len(pts))))
        s.c += [(c, 0.0, cols[1], h) for c in cols[0]]
        s.u += list(us)
        s.b += [tuple(base)] * len(pts)


def frame(d):
    d = d / np.linalg.norm(d)
    a = np.array([0, 1.0, 0]) if abs(d[1]) < 0.92 else np.array([1.0, 0, 0])
    x = np.cross(a, d)
    x /= np.linalg.norm(x)
    return x, np.cross(d, x), d


def spike(m, base, direction, L, w, sides=6, flat=0.62, cut=0.80, sink=0.06, h=0.0, q=rng):
    """One cut crystal: straight sides, shoulders at different heights, a chisel tip. y is up."""
    x, z, d = frame(np.asarray(direction, float))
    a0 = q.uniform(0, 6.283)
    cr, sr = math.cos(a0), math.sin(a0)
    x, z = x * cr + z * sr, -x * sr + z * cr
    o = np.asarray(base, float)
    ang = [2 * math.pi * k / sides + q.uniform(-0.17, 0.17) for k in range(sides)]
    rad = [w * 0.5 * q.uniform(0.86, 1.08) for _ in ang]
    at = lambda t, k, s: o + d * t + (x * math.cos(ang[k]) + z * math.sin(ang[k]) * flat) * rad[k] * s
    lean = q.uniform(0, 6.283)
    sh = [L * min(0.97, max(0.45, cut + 0.17 * (w / L) * 2.2 * math.cos(ang[k] - lean) + q.uniform(-0.025, 0.025))) for k in range(sides)]
    tip = o + d * L + (x * math.cos(lean) + z * math.sin(lean) * flat) * w * 0.24
    B = [at(-sink, k, 0.92) for k in range(sides)]
    T = [at(sh[k], k, 1.0) for k in range(sides)]
    for k in range(sides):
        j = (k + 1) % sides
        tone = q.uniform(0.05, 1.0)
        m.face([B[k], T[k], T[j], B[j]], ([0, sh[k] / L, sh[j] / L, 0], tone), [(-1, 0), (-1, 1), (1, 1), (1, 0)], base, h)
        m.face([T[k], tip, T[j]], ([sh[k] / L, 1.0, sh[j] / L], min(1, 0.35 + 0.65 * q.random())), [(-1, 1), (0, 0), (1, 1)], base, h)


def tuft(seed, n, small, hi, wide, splay):
    """grass, taken: a few tall blades, straight and cut, each its own height"""
    q = np.random.default_rng(seed)
    m = Mesh()
    a0 = q.uniform(0, 6.28)
    for i in range(n):
        a = a0 + i * 2.399 + q.uniform(-0.35, 0.35)
        r = (0.05 + 0.20 * math.sqrt(i / max(n - 1, 1))) * wide
        big = 1 - 0.50 * i / max(n - 1, 1)
        s = q.uniform(0.55, 1.0) * splay * (0.20 + 0.9 * i / max(n - 1, 1))
        spike(
            m,
            [math.cos(a) * r, 0, math.sin(a) * r],
            [math.cos(a) * s, 1, math.sin(a) * s],
            hi * big * q.uniform(0.88, 1.10),
            q.uniform(0.27, 0.36) * (0.62 + 0.5 * big),
            6 if i < 2 else 5,
            q.uniform(0.50, 0.70),
            q.uniform(0.72, 0.86),
            q=q,
        )
    for i in range(small):
        a = q.uniform(0, 6.28)
        r = q.uniform(0.22, 0.46) * wide
        s = q.uniform(0.35, 0.9)
        spike(
            m,
            [math.cos(a) * r, 0, math.sin(a) * r],
            [math.cos(a) * s, 1, math.sin(a) * s],
            hi * q.uniform(0.20, 0.36),
            q.uniform(0.14, 0.20),
            4,
            0.8,
            0.70,
            q=q,
        )
    return m


def teeth(seed, n, hi):
    """shards along the edge, thrust out over the clean ground: they lean toward +z, which the shader turns out of the curse"""
    q = np.random.default_rng(seed)
    m = Mesh()
    for i in range(n):
        k = abs(i - (n - 1) / 2) / max((n - 1) / 2, 0.5)
        L = hi * (1 - 0.50 * k) * q.uniform(0.85, 1.12)
        spike(
            m,
            [(i - (n - 1) / 2) * 0.27 + q.uniform(-0.07, 0.07), 0, q.uniform(-0.12, 0.08)],
            [(i - (n - 1) / 2) * 0.22 + q.uniform(-0.2, 0.2), 1, q.uniform(0.45, 1.0)],
            L,
            q.uniform(0.24, 0.34) * (1.1 - 0.35 * k),
            6 if k < 0.5 else 5,
            0.78,
            0.72,
            sink=0.10,
            q=q,
        )
    return m


def spires(seed, n, hi):
    q = np.random.default_rng(seed)
    m = Mesh()
    a0 = q.uniform(0, 6.28)
    for i in range(n):
        a = a0 + i * 2.399 + q.uniform(-0.3, 0.3)
        k = i / max(n - 1, 1)
        r = 0.10 + 0.62 * math.sqrt(k)
        s = 0.10 + 0.62 * k * q.uniform(0.7, 1.2)
        spike(
            m,
            [math.cos(a) * r, 0, math.sin(a) * r],
            [math.cos(a) * s, 1, math.sin(a) * s],
            hi * (1 - 0.62 * k) * q.uniform(0.85, 1.1),
            (0.52 - 0.22 * k) * q.uniform(0.85, 1.15),
            6,
            q.uniform(0.7, 0.95),
            q.uniform(0.76, 0.86),
            sink=0.25,
            q=q,
        )
    for i in range(7):
        a = q.uniform(0, 6.28)
        r = q.uniform(0.45, 1.05)
        s = q.uniform(0.4, 1.0)
        spike(
            m,
            [math.cos(a) * r, 0, math.sin(a) * r],
            [math.cos(a) * s, 1, math.sin(a) * s],
            hi * q.uniform(0.12, 0.24),
            q.uniform(0.14, 0.24),
            5,
            0.8,
            0.70,
            sink=0.12,
            q=q,
        )
    return m


def bundle(m, q, p, nn, d0, big, L0, c, top, wide):
    """crystals grown side by side from one spot, the way a druse breaks through a wall"""
    x, z, _ = frame(nn)
    for i in range(c):
        a = i * 2.399 + q.uniform(-0.4, 0.4)
        r = (0.02 + 0.30 * math.sqrt(i / c)) * big
        b = p + (x * math.cos(a) + z * math.sin(a)) * r
        s = 0.05 + 0.34 * i / c
        hh = float(np.clip(b[1] / top, 0, 1))
        w = wide * (1 - 0.42 * i / c) * q.uniform(0.82, 1.2) * big
        spike(
            m,
            b,
            d0 + (x * math.cos(a) + z * math.sin(a)) * s,
            L0 * (1 - 0.60 * i / c) * q.uniform(0.82, 1.12),
            w,
            6 if i < 2 else 5,
            q.uniform(0.72, 0.95),
            q.uniform(0.70, 0.84),
            sink=0.22 * big,
            h=hh,
            q=q,
        )


def overgrowth(seed, P, N):
    """Druses on a rock: P, N per triangle corner, in the rock's own space."""
    q = np.random.default_rng(seed)
    m = Mesh()
    T = P.reshape(-1, 3, 3)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    A = np.linalg.norm(n, axis=1) / 2
    n /= 2 * A[:, None] + 1e-9
    if (n * N.reshape(-1, 3, 3).mean(1)).sum() < 0:
        n = -n
    top = P[:, 1].max()
    size = float(np.linalg.norm(P.max(0) - P.min(0)))
    big = float(np.clip(size / 7.0, 0.30, 1.15))
    score = A * np.clip(n[:, 1] * 0.9 + 0.55, 0, 1) * (T[:, :, 1].mean(1) > 0.06 * top) * (1 - 0.50 * np.clip(T[:, :, 1].mean(1) / top, 0, 1))
    score /= score.sum()
    want = int(np.clip(2 + size * 0.75, 2, 9))
    at = []
    for _ in range(1500):
        if len(at) >= want:
            break
        k = q.choice(len(T), p=score)
        r = np.sort(q.random(2))
        p = T[k][0] * r[0] + T[k][1] * (r[1] - r[0]) + T[k][2] * (1 - r[1])
        if any(np.linalg.norm(p - o[0]) < 1.25 * big for o in at):
            continue
        at.append((p, n[k]))
    for j, (p, nn) in enumerate(at):
        d0 = nn * 0.80 + np.array([0, 0.62, 0])
        d0 /= np.linalg.norm(d0)
        bundle(m, q, p, nn, d0, big, q.uniform(0.95, 2.0) * big * (1.25 if j < 2 else 0.9), int(q.integers(3, 6)), top, 0.46)
    return m


def burst(seed, P):
    """A shrub taken whole: shards break out of it from the inside."""
    q = np.random.default_rng(seed)
    m = Mesh()
    lo, hi = P.min(0), P.max(0)
    c = (lo + hi) / 2
    R = (hi - lo) / 2
    o = np.array([c[0], lo[1] + 0.30 * (hi[1] - lo[1]), c[2]])
    n = int(np.clip(9 + R.max() * 3, 9, 15))
    top = hi[1]
    for i in range(n):
        y = 0.10 + 0.88 * ((i + 0.5) / n)
        a = i * 2.399 + q.uniform(-0.3, 0.3)
        d = np.array([math.cos(a) * math.sqrt(1 - y * y), y, math.sin(a) * math.sqrt(1 - y * y)])
        rr = 1 / np.linalg.norm(d / np.array([R[0], hi[1] - o[1], R[2]]))
        L = rr * q.uniform(1.10, 1.42)
        spike(
            m,
            o + d * rr * 0.18,
            d,
            L * 0.86,
            (0.30 + 0.14 * q.random()) * float(np.clip(R.max(), 0.5, 1.3)),
            6 if i % 2 else 5,
            q.uniform(0.7, 0.95),
            q.uniform(0.68, 0.80),
            sink=0.05,
            h=float(np.clip((o + d * rr * 0.5)[1] / top, 0, 1)),
            q=q,
        )
    return m


kit = {}
for i, (n, s, h, w, sp) in enumerate(
    [
        (4, 2, 1.42, 1.0, 0.26),
        (5, 2, 1.62, 1.1, 0.32),
        (3, 3, 1.12, 1.15, 0.42),
        (4, 2, 1.90, 0.85, 0.20),
        (5, 2, 1.30, 1.25, 0.38),
        (3, 2, 1.55, 0.95, 0.30),
    ]
):
    kit[f"Curse_Blades_{i+1}"] = tuft(100 + i, n, s, h, w, sp)
for i, (n, s, h, w, sp) in enumerate([(3, 3, 0.46, 1.1, 0.6), (2, 4, 0.36, 1.4, 0.7), (4, 2, 0.56, 1.0, 0.55)]):
    kit[f"Curse_Shards_{i+1}"] = tuft(200 + i, n, s, h, w, sp)
for i, (n, h) in enumerate(((3, 0.62), (4, 0.74), (2, 0.50), (5, 0.92))):
    kit[f"Curse_Teeth_{i+1}"] = teeth(300 + i, n, h)
for i, (n, h) in enumerate(((7, 3.1), (6, 2.5), (8, 2.8), (5, 2.1))):
    kit[f"Curse_Spires_{i+1}"] = spires(400 + i, n, h)


def corners(mesh):
    """Every triangle corner of an imported mesh, in Unity's space: position, normal, paint."""
    mesh.calc_loop_triangles()
    loops = np.empty(len(mesh.loop_triangles) * 3, np.int32)
    mesh.loop_triangles.foreach_get("loops", loops)
    verts = np.empty(len(mesh.loops), np.int32)
    mesh.loops.foreach_get("vertex_index", verts)
    co = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", co)
    nr = np.empty(len(mesh.loops) * 3, np.float32)
    mesh.corner_normals.foreach_get("vector", nr)
    mirror = np.array([-1, 1, 1], np.float32)
    return co.reshape(-1, 3)[verts[loops]] * mirror, nr.reshape(-1, 3)[loops] * mirror


def savannah():
    kit_of = {}
    for file in ("Savannah Rocks.fbx", "Savannah Shrubs.fbx"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=os.path.join(SAVANNAH, file))
        for o in bpy.data.objects:
            if o.type == "MESH":
                kit_of[o.name] = corners(o.data)
    return kit_of


rocks = savannah()
for i, name in enumerate(sorted(rocks)):
    P, N = (x.astype(float) for x in rocks[name])
    kit["On_" + name] = burst(700 + i, P) if name.startswith("Shrub") else overgrowth(500 + i, P, N)


# ── into Blender ────────────────────────────────────────────────────────────────
def to_object(name, m, col):
    # kit space is Unity's (x right, y up, z north, left-handed); the file is right-handed, so x is mirrored and the faces turned
    me = bpy.data.meshes.new(name)
    V = [(-x, y, z) for x, y, z in m.v]
    F = [tuple(reversed(f)) for f in m.f]
    me.from_pydata(V, [], F)
    ca = me.color_attributes.new("paint", "BYTE_COLOR", "CORNER")
    us = [me.uv_layers.new(name=n) for n in ("facet", "rootA", "rootB")]
    for p in me.polygons:
        p.use_smooth = False
        for li in p.loop_indices:
            vi = me.loops[li].vertex_index
            ca.data[li].color_srgb = m.c[vi]
            us[0].data[li].uv = m.u[vi]
            b = m.b[vi]
            us[1].data[li].uv = (b[0], b[1])
            us[2].data[li].uv = (b[2], m.c[vi][3])
    me.update()
    o = bpy.data.objects.new(name, me)
    col.objects.link(o)
    o.matrix_world = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted()
    return o  # the data is Y-up already: no transform in the file, as the savannah kit


def export(path, names):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    col = bpy.context.scene.collection
    for n in names:
        to_object(n, kit[n], col)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="OFF",
        use_mesh_modifiers=False,
        add_leaf_bones=False,
        bake_anim=False,
        colors_type="SRGB",
        use_custom_props=False,
    )


G = [n for n in kit if not n.startswith("On_")]
O = [n for n in kit if n.startswith("On_")]
export(os.path.join(ART, "Curse Growth.fbx"), G)
export(os.path.join(ART, "Savannah Rocks Curse.fbx"), O)
print(len(G), "pieces,", len(O), "overgrown rocks and shrubs")
