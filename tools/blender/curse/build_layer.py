"""Grows the curse's crystal layer and takes it through Blender (docs/Design/Art_Direction.md, 6.6).

    python -m pip install bpy shapely numba pillow
    python tools/blender/curse/build_layer.py

(or  blender -b -P tools/blender/curse/build_layer.py  with shapely, numba and
pillow installed in Blender's own Python). It takes well under a minute.

Writes into Assets/GameData/Art/Curse:
    Curse Layer.fbx   four kinds of 12 m tile, one sheet of real facets each. Their
                      borders are all the same, so any kind fits beside any other
    Crust Data.png    the four from above, in one sheet: RG the facet's normal, B cut
                      edges, A height. For what has no room for the real thing
                      (cliffs, trees, buildings), and to bend the ground under it
Then run Waning Border > Art > Curse Crystal: Import Kit in Unity.

How it grows: every crystal is a handful of planes round a seed, its surface the
lowest of them; the layer is the highest crystal at every point. So they lie close,
each cut off by its neighbours, with no gaps and nothing hidden underneath. Along
branching seams they stand small, steep and pointed, away from them broad and flat.
The crystals that touch a border are the same in every kind.

What the mesh carries for TWB/Curse/Layer:
    colour      r the face's tone, g how much sky a corner sees
    UV0, UV1.x  metres to the face's three cut edges
    UV1.y       the face's mean height
"""

import math
import os

import bpy
import numpy as np
import shapely
from bpy_extras.io_utils import axis_conversion
from numba import njit, prange
from PIL import Image
from shapely.geometry import LineString, Polygon
from shapely.ops import polygonize, unary_union

PROJECT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")
ART = os.path.join(PROJECT, "Assets", "GameData", "Art", "Curse")

SIDE = 12.0  # metres a side; written out as 12.0 in the compiled functions
KINDS = 4
SEED = 77
PLANES = 12  # the most a crystal has
GRID = 500  # corners are shared to the 500th of a metre
PICTURE = 1024  # pixels a tile in Crust Data.png
PICTURE_TOP = 0.70  # the height that is white in it, metres


# ── where it grows, and how ──────────────────────────────────────────────


def noise(seed, cells):
    """Smooth noise, 0..1, that repeats with the tile."""
    values = np.random.default_rng(seed).random((cells, cells))

    def at(x, y):
        u, v = np.asarray(x) / SIDE * cells, np.asarray(y) / SIDE * cells
        i, j = np.floor(u).astype(int), np.floor(v).astype(int)
        a, b = u - i, v - j
        a, b = a * a * (3 - 2 * a), b * b * (3 - 2 * b)
        s = lambda p, q: values[q % cells, p % cells]
        return (s(i, j) * (1 - a) + s(i + 1, j) * a) * (1 - b) + (s(i, j + 1) * (1 - a) + s(i + 1, j + 1) * a) * b

    return at


_thick = noise(3, 3), noise(4, 6)
_seam = noise(11, 4), noise(12, 8), noise(13, 3)
_lean = noise(5, 2), noise(6, 2)
_turn = noise(7, 3)


def thickness(x, y):
    """0..1: slow swells of the whole layer."""
    return np.clip((_thick[0](x, y) * 0.62 + _thick[1](x, y) * 0.38 - 0.5) * 2.1 + 0.5, 0, 1)


def growth(x, y):
    """0 where it lies broad and glassy, 1 along the seams it grows from: they branch and close on themselves."""
    n = _seam[0](x, y) * 0.66 + _seam[1](x, y) * 0.34
    ridge = 1 - np.abs(n - 0.5) * 2 / 0.36
    return np.clip(ridge, 0, 1) ** 1.2 * np.clip(0.35 + 1.3 * _seam[2](x, y), 0, 1)


def spacing(g):
    """Metres from one crystal to the next."""
    return 0.30 + 1.12 * (1 - g) ** 1.6


def crystal(x, y, size, height, base, g, rng, lean):
    """One crystal as planes (a, b, c), height = a dx + b dy + c about its seed: a low
    cut point; its neighbours' sides hide its own."""
    turned = float(_turn(x, y) * 1.6) + rng.normal(0, 0.07)  # all of them nearly alike, as one lattice
    top = base + height
    planes = []
    # Broad ones are cut flat on top, with their edges bevelled; those in a seam come to a point.
    if rng.random() < 0.25 + 0.75 * (1 - g):
        a = turned + rng.integers(0, 6) * math.pi / 3 + rng.normal(0, 0.2)
        slope = math.tan(math.radians(rng.uniform(3, 9) + 16 * g))
        planes.append((-math.cos(a) * slope - lean[0] * 0.3, -math.sin(a) * slope - lean[1] * 0.3, top))
        flat = size * rng.uniform(0.22, 0.40)
    else:
        flat = size * rng.uniform(0.0, 0.08)
    faces = int(rng.choice([4, 5, 6], p=[0.25, 0.35, 0.40]))
    left_out = set(rng.choice(6, 6 - faces, replace=False).tolist())
    stretch = rng.uniform(1.0, 1.35)
    axis = turned + rng.integers(0, 3) * math.pi / 3
    for k in range(6):
        if k in left_out:
            continue
        a = turned + k * math.pi / 3 + rng.normal(0, 0.055)
        slope = math.tan(math.radians(rng.uniform(13 + 24 * g, 25 + 27 * g)))
        out = flat * rng.uniform(0.55, 1.25) * math.hypot(math.cos(a - axis) * stretch, math.sin(a - axis) / stretch)
        planes.append((-math.cos(a) * slope - lean[0], -math.sin(a) * slope - lean[1], top + slope * out))
    # Three steep sides all round: nothing grows without end.
    slope = math.tan(math.radians(56 + 10 * g))
    for k in range(3):
        a = turned + math.pi / 6 + k * 2.0944 + rng.normal(0, 0.2)
        planes.append((-math.cos(a) * slope, -math.sin(a) * slope, top + slope * size * rng.uniform(0.75, 1.0)))
    return np.array(planes)


def reach(planes):
    """How far from its seed a crystal is still above the ground."""
    a = np.linspace(0, 2 * math.pi, 48, endpoint=False)
    g = planes[:, 0] * np.cos(a)[:, None] + planes[:, 1] * np.sin(a)[:, None]
    return float(np.where(g < -1e-6, (0.0 - planes[:, 2]) / np.minimum(g, -1e-6), 1e9).min(1).max())


def crosses_border(x, y, r):
    return min(x, y, SIDE - x, SIDE - y) < r + 0.02


def sow(rng, tile, only_inside):
    """Fill a tile, from the broadest crystals to the finest, each as close to the others as its size asks."""
    seeds = [(x, y, float(spacing(growth(x, y)))) for x, y, _, _ in tile]
    for size in np.linspace(1.45, 0.28, 26):
        for _ in range(520):
            x, y = rng.uniform(0, SIDE, 2)
            g = float(growth(x, y))
            d = float(spacing(g))
            if d < size * 0.93:
                continue
            if seeds:
                near = np.array(seeds)
                apart = near[:, :2] - (x, y)
                apart -= np.round(apart / SIDE) * SIDE
                if (np.hypot(apart[:, 0], apart[:, 1]) < (near[:, 2] + d) * 0.5 * rng.uniform(0.78, 1.0)).any():
                    continue
            base = 0.045 + 0.11 * float(thickness(x, y)) + 0.20 * g**1.3
            tall = rng.random() ** (3.2 if g > 0.35 else 2)
            height = d * (0.10 + 0.12 * tall) + (d * 0.75 * tall * g)
            lean = ((_lean[0](x, y) - 0.5) * (0.10 + 0.5 * g), (_lean[1](x, y) - 0.5) * (0.10 + 0.5 * g))
            planes = crystal(x, y, d, height, base, g, rng, lean)
            r = reach(planes)
            if only_inside and crosses_border(x, y, r):
                continue
            rng.random()
            tile.append((x, y, r, planes))
            seeds.append((x, y, d))


def grow_kinds():
    """The four tiles, each a list of (x, y, reach, planes); what touches a border is the first one's in all of them."""
    first = []
    sow(np.random.default_rng(SEED), first, False)
    shared = [c for c in first if crosses_border(c[0], c[1], c[2])]
    kinds = [first]
    for k in range(1, KINDS):
        tile = list(shared)
        sow(np.random.default_rng(SEED + 100 * k), tile, True)
        kinds.append(tile)
    return kinds


def pack(tile):
    """A tile as arrays: planes, how many each crystal has, (x, y, reach)."""
    planes = np.zeros((len(tile), PLANES, 3))
    count = np.zeros(len(tile), np.int64)
    for i, c in enumerate(tile):
        planes[i, : len(c[3])] = c[3]
        count[i] = len(c[3])
    return planes, count, np.array([c[:3] for c in tile])


# ── asking the layer ─────────────────────────────────────────────────────


@njit(cache=True)
def surface(x, y, planes, count, seeds, near, near_count):
    """Height at a point, and which crystal and which of its planes lie on top there."""
    best, crystal_, plane = -0.02, -1, -1
    for a in range(near_count):
        i = near[a]
        dx, dy = x - seeds[i, 0], y - seeds[i, 1]
        dx -= np.round(dx / 12.0) * 12.0
        dy -= np.round(dy / 12.0) * 12.0
        if dx * dx + dy * dy > (seeds[i, 2] + 0.01) ** 2:
            continue
        z, f = 1e9, -1
        for k in range(count[i]):
            v = planes[i, k, 0] * dx + planes[i, k, 1] * dy + planes[i, k, 2]
            if v < z:
                z, f = v, k
        if z > best:
            best, crystal_, plane = z, i, f
    return best, crystal_, plane


@njit(parallel=True, cache=True)
def picture(size, planes, count, seeds):
    """The tile from above: height, normal (x, y), metres to the nearest edge of its own crystal's facets."""
    cells, many = 12, seeds.shape[0]
    near = np.zeros((cells * cells, many), np.int64)
    near_count = np.zeros(cells * cells, np.int64)
    for j in range(cells):
        for i in range(cells):
            for s in range(many):
                dx, dy = (i + 0.5) - seeds[s, 0], (j + 0.5) - seeds[s, 1]
                dx -= np.round(dx / 12.0) * 12.0
                dy -= np.round(dy / 12.0) * 12.0
                if np.hypot(dx, dy) < seeds[s, 2] + 0.75:
                    near[j * cells + i, near_count[j * cells + i]] = s
                    near_count[j * cells + i] += 1
    height = np.zeros((size, size), np.float32)
    normal = np.zeros((size, size, 2), np.float32)
    edge = np.full((size, size), 9.0, np.float32)
    for r in prange(size):
        for c in range(size):
            x, y = (c + 0.5) * 12.0 / size, (r + 0.5) * 12.0 / size
            k = int(y) * cells + int(x)
            z, i, f = surface(x, y, planes, count, seeds, near[k], near_count[k])
            height[r, c] = z
            if i < 0:
                continue
            a, b = planes[i, f, 0], planes[i, f, 1]
            long_ = np.sqrt(a * a + b * b + 1)
            normal[r, c, 0], normal[r, c, 1] = -a / long_, -b / long_
            dx, dy = x - seeds[i, 0], y - seeds[i, 1]
            dx -= np.round(dx / 12.0) * 12.0
            dy -= np.round(dy / 12.0) * 12.0
            for q in range(count[i]):
                if q == f:
                    continue
                over = planes[i, q, 0] * dx + planes[i, q, 1] * dy + planes[i, q, 2] - z
                d = over / (np.sqrt((planes[i, q, 0] - a) ** 2 + (planes[i, q, 1] - b) ** 2) + 1e-6)
                if d < edge[r, c]:
                    edge[r, c] = d
    return height, normal, edge


@njit(parallel=True, cache=True)
def openness(height, corners, size):
    """How much sky a corner sees, 0..1."""
    per = size / 12.0
    out = np.empty(len(corners), np.float32)
    for v in prange(len(corners)):
        seen = 0.0
        for k in range(16):
            dx, dy = np.cos(k * np.pi / 8), np.sin(k * np.pi / 8)
            t, steepest = 2.5, 0.0
            for _ in range(14):
                z = height[int(corners[v, 1] * per + dy * t + 16 * size) % size, int(corners[v, 0] * per + dx * t + 16 * size) % size]
                steepest = max(steepest, (z - corners[v, 2] - 0.008) / (t / per))
                t *= 1.34
            seen += 1 - steepest / np.sqrt(1 + steepest * steepest)
        out[v] = seen / 16
    return out


# ── from planes to faces ─────────────────────────────────────────────────


def cut(poly, a, b, c):
    """The part of a convex polygon where a x + b y + c <= 0."""
    if len(poly) == 0:
        return poly
    d = poly[:, 0] * a + poly[:, 1] * b + c
    if (d <= 0).all():
        return poly
    if (d > 0).all():
        return poly[:0]
    out = []
    for i in range(len(poly)):
        j = (i + 1) % len(poly)
        if d[i] <= 0:
            out.append(poly[i])
        if (d[i] <= 0) != (d[j] <= 0):
            out.append(poly[i] + (poly[j] - poly[i]) * (d[i] / (d[i] - d[j])))
    return np.array(out)


def pieces(shape):
    return shape.geoms if hasattr(shape, "geoms") else [shape]


def visible_faces(planes, count, seeds):
    """The flat faces that show, as (polygon, (crystal, plane)), every corner shared with its neighbours."""
    box = np.array([[0, 0], [SIDE, 0], [SIDE, SIDE], [0, SIDE]], float)
    copies = []  # planes in the tile's own coordinates, for each crystal and its repeats next door
    for i, (sx, sy, r) in enumerate(seeds):
        for ox in (-SIDE, 0, SIDE):
            for oy in (-SIDE, 0, SIDE):
                if -r < sx + ox < SIDE + r and -r < sy + oy < SIDE + r:
                    a, b, c = planes[i, : count[i]].T
                    copies.append((a, b, c - a * (sx + ox) - b * (sy + oy), sx + ox, sy + oy, r))

    lines = [LineString(np.vstack([box, box[:1]]))]
    for n, (a, b, c, x, y, r) in enumerate(copies):
        others = [o for m, o in enumerate(copies) if m != n and math.hypot(o[3] - x, o[4] - y) < o[5] + r]
        for k in range(len(a)):
            # Where this plane is the crystal's lowest, above ground, and no other crystal is higher.
            poly = box
            for j in range(len(a)):
                if j != k:
                    poly = cut(poly, a[k] - a[j], b[k] - b[j], c[k] - c[j])
            poly = cut(poly, -a[k], -b[k], -c[k] - 0.02)
            if len(poly) < 3:
                continue
            hidden = []
            for oa, ob, oc, *_ in others:
                under = poly
                for j in range(len(oa)):
                    under = cut(under, a[k] - oa[j], b[k] - ob[j], c[k] - oc[j])
                    if len(under) < 3:
                        break
                if len(under) >= 3:
                    hidden.append(Polygon(under).buffer(0))
            face = Polygon(poly).buffer(0)
            if hidden:
                face = face.difference(unary_union(hidden))
            lines += [p.boundary for p in pieces(face) if p.geom_type == "Polygon" and p.area > 1e-6]

    # Laid over each other on one fine grid, the outlines give faces that share every corner.
    net = shapely.union_all(np.array(lines, dtype=object), grid_size=1.0 / GRID)
    everything = np.arange(len(seeds))
    owned = {}
    for p in polygonize(net):
        if p.area <= 4e-6:
            continue
        at = p.representative_point()
        _, i, f = surface(at.x, at.y, planes, count, seeds, everything, len(everything))
        owned.setdefault((i, f), []).append(p)
    return [(g, key) for key, parts in owned.items() for g in pieces(unary_union(parts))]


def key(c):
    return round(c[0] * GRID), round(c[1] * GRID)


RIM = round(SIDE * GRID)


def corners_on_sides(faces):
    """Where corners lie along the tile's sides: along x, along y."""
    along = (set(), set())
    for g, _ in faces:
        for c in g.exterior.coords:
            x, y = key(c)
            if y in (0, RIM):
                along[0].add(x)
            if x in (0, RIM):
                along[1].add(y)
    return along


def with_neighbours_corners(ring, along):
    """A face's outline with every corner any tile has on that side, so that borders match corner for corner."""
    c = [key(p) for p in ring.coords]
    out = []
    for a, b in zip(c[:-1], c[1:]):
        out.append(a)
        for ax in (0, 1):
            if a[1 - ax] == b[1 - ax] and a[1 - ax] in (0, RIM) and a[ax] != b[ax]:
                lo, hi = sorted((a[ax], b[ax]))
                between = sorted((v for v in along[ax] if lo < v < hi), reverse=a[ax] > b[ax])
                out += [(v, a[1]) if ax == 0 else (a[0], v) for v in between]
    return [(x / GRID, y / GRID) for x, y in out]


def triangles(faces, planes, count, seeds, along, border_height):
    """Three rows a triangle: x, height, y, tone, sky seen, metres to the three cut edges, the face's mean height."""
    everything = np.arange(len(seeds))
    faces = [(Polygon(with_neighbours_corners(g.exterior, along), [list(h.coords) for h in g.interiors]), k) for g, k in faces]
    sides = {}  # an edge of the net: the crystals on either side
    flat = []
    for n, (g, k) in enumerate(faces):
        for ring in [g.exterior] + list(g.interiors):
            c = list(ring.coords)
            for a, b in zip(c[:-1], c[1:]):
                sides.setdefault(frozenset((key(a), key(b))), []).append(k[0])
        for t in shapely.constrained_delaunay_triangles(g).geoms:
            c = np.array(t.exterior.coords)[:3]
            if (c[1, 0] - c[0, 0]) * (c[2, 1] - c[0, 1]) - (c[1, 1] - c[0, 1]) * (c[2, 0] - c[0, 0]) < 0:
                c = c[::-1]
            flat.append((c, k, n))

    index = {}
    for c, _, _ in flat:
        for p in c:
            index.setdefault(key(p), len(index))
    corners = np.zeros((len(index), 3))
    for (x, y), n in index.items():
        corners[n, :2] = x / GRID, y / GRID
        corners[n, 2] = max(0.0, surface(x / GRID % SIDE, y / GRID % SIDE, planes, count, seeds, everything, len(everything))[0])
    height = picture(PICTURE, planes, count, seeds)[0]
    sky = openness(height, corners, PICTURE)
    if border_height is not None:  # a border belongs to every tile: it has the first one's shade
        rim = (np.minimum(corners[:, 0], SIDE - corners[:, 0]) < 1e-6) | (np.minimum(corners[:, 1], SIDE - corners[:, 1]) < 1e-6)
        sky[rim] = openness(border_height, corners[rim], PICTURE)

    rng = np.random.default_rng(9)
    face_tone, crystal_tone = rng.random(len(faces)), rng.random(len(seeds))
    mean, size = np.zeros(len(faces)), np.zeros(len(faces))
    for c, _, n in flat:
        w = corners[[index[key(p)] for p in c]]
        area = np.linalg.norm(np.cross(w[1] - w[0], w[2] - w[0]))
        mean[n] += area * w[:, 2].mean()
        size[n] += area
    mean /= np.maximum(size, 1e-9)

    rows = []
    for c, k, n in flat:
        i = [index[key(p)] for p in c]
        w = corners[i]
        area = np.linalg.norm(np.cross(w[1] - w[0], w[2] - w[0]))
        cuts = np.full((3, 3), 9.0)
        for j in range(3):
            a, b = c[(j + 1) % 3], c[(j + 2) % 3]
            beside = sides.get(frozenset((key(a), key(b))), [])
            if len(beside) == 2 and beside[0] == beside[1] and beside[0] >= 0:  # between two facets of one crystal
                cuts[:, j] = 0
                cuts[j, j] = area / (np.linalg.norm(w[(j + 1) % 3] - w[(j + 2) % 3]) + 1e-9)
        for j in range(3):
            rows.append([w[j, 0], w[j, 2], w[j, 1], 0.6 * face_tone[n] + 0.4 * crystal_tone[k[0]], sky[i[j]], *cuts[j], mean[n]])
    return np.array(rows, np.float32), height


# ── out ──────────────────────────────────────────────────────────────────


def build(tiles):
    packed = [pack(t) for t in tiles]
    faces = [visible_faces(*p) for p in packed]
    along = (set(), set())
    for f in faces:
        for ax, corners in enumerate(corners_on_sides(f)):
            along[ax].update(corners)
    out, first = [], None
    for k in range(len(tiles)):
        rows, height = triangles(faces[k], *packed[k], along, first)
        first = height if first is None else first
        out.append(rows)
        print(f"tile {k + 1}: {len(tiles[k])} crystals, {len(rows) // 3} triangles, up to {rows[:, 1].max():.2f} m")

    def border(rows, across, at):
        return {(round(float(r[2 - across]), 4), round(float(r[1]), 3)) for r in rows[np.abs(rows[:, across] - at) < 1e-6]}

    for across in (0, 2):
        if any(border(r, across, at) != border(out[0], across, 0.0) for r in out for at in (0.0, SIDE)):
            raise SystemExit("the borders of the tiles do not match")
    return out, packed


def export(tiles, path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for n, rows in enumerate(tiles):
        name = f"Curse_Layer_{n + 1}"
        me = bpy.data.meshes.new(name)
        corners = rows[:, :3] * np.array([-1, 1, 1], np.float32)  # Unity mirrors x again when it reads the file
        faces = np.arange(len(rows)).reshape(-1, 3)
        up = np.cross(corners[faces[:, 1]] - corners[faces[:, 0]], corners[faces[:, 2]] - corners[faces[:, 0]])[:, 1]
        faces[up < 0] = faces[up < 0][:, ::-1]
        me.from_pydata(corners.tolist(), [], faces.tolist())
        of = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", of)
        colour = np.zeros((len(of), 4), np.float32)
        colour[:, 0], colour[:, 1], colour[:, 3] = rows[of, 3], rows[of, 4], 1
        me.color_attributes.new("paint", "BYTE_COLOR", "CORNER").data.foreach_set("color_srgb", colour.ravel())
        for uv, columns in (("cutsA", [5, 6]), ("cutsB", [7, 8])):
            me.uv_layers.new(name=uv).data.foreach_set("uv", rows[of][:, columns].ravel())
        me.polygons.foreach_set("use_smooth", np.zeros(len(faces), bool))
        me.update()
        o = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(o)
        o.matrix_world = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted()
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


def bake(packed, path):
    """All four from above, two by two, north up: TWBC_LayerUV of TWBCurseLook.hlsl finds its way in it."""
    sheet = np.zeros((2 * PICTURE, 2 * PICTURE, 4))
    for k, p in enumerate(packed):
        height, normal, edge = picture(PICTURE, *p)
        grown = np.clip((height + 0.035 - 0.10) / 0.52, 0, 1)
        t = np.clip((edge - 0.008) / 0.014, 0, 1)
        line = (1 - t * t * (3 - 2 * t)) * np.clip(0.3 + grown, 0, 1)
        y, x = k // 2 * PICTURE, k % 2 * PICTURE
        sheet[y : y + PICTURE, x : x + PICTURE] = np.dstack(
            [normal[..., 0] * 0.5 + 0.5, normal[..., 1] * 0.5 + 0.5, line, np.clip(height / PICTURE_TOP, 0, 1)]
        )
    Image.fromarray((np.clip(sheet, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1]).save(path, compress_level=3)


if __name__ == "__main__":
    tiles, packed = build(grow_kinds())
    export(tiles, os.path.join(ART, "Curse Layer.fbx"))
    bake(packed, os.path.join(ART, "Crust Data.png"))
