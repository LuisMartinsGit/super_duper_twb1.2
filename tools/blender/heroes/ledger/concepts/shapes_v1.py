"""Hard-surface kit for the Ledger. Blender units = metres, character faces -Y."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Quaternion

TAU = math.tau


# ---------------------------------------------------------------- scene basics
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def empty(name, loc=(0, 0, 0), parent=None):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.12
    bpy.context.scene.collection.objects.link(e)
    e.location = loc
    if parent:
        e.parent = parent
    return e


def mesh_obj(name, bm, mat, parent=None, matrix=None, smooth=35, bevel=0.0, segs=2):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if mat is not None:
        me.materials.append(mat)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(smooth))
    if bevel > 0:
        m = ob.modifiers.new("bevel", "BEVEL")
        m.width = bevel
        m.segments = segs
        m.limit_method = "ANGLE"
        m.angle_limit = math.radians(38)
        m.harden_normals = False
    if parent:
        ob.parent = parent
    if matrix is not None:
        ob.matrix_local = matrix
    return ob


# ---------------------------------------------------------------- frames
def frame(p0, p1, side):
    """Matrix whose +X runs p0->p1 and whose +Y is as close to `side` as possible."""
    p0, p1, side = Vector(p0), Vector(p1), Vector(side)
    x = (p1 - p0).normalized()
    z = x.cross(side).normalized()
    y = z.cross(x).normalized()
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = p0
    return m


def lerp_keys(keys, t):
    """keys = [(t, v), ...] smooth interpolation."""
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            u = (t - t0) / (t1 - t0)
            u = u * u * (3 - 2 * u)
            return v0 + (v1 - v0) * u
    return keys[-1][1]


# ---------------------------------------------------------------- primitives
CHAMFER = [(1, .55), (.55, 1), (-.55, 1), (-1, .55), (-1, -.55), (-.55, -1), (.55, -1), (1, -.55)]
ROUND12 = [(math.cos(TAU * i / 12), math.sin(TAU * i / 12)) for i in range(12)]
KEEL = [(1, .15), (.62, .9), (0, 1.12), (-.62, .9), (-1, .15), (-.6, -.8), (0, -1), (.6, -.8)]
BLADE = [(1, 0), (.45, .8), (0, 1.15), (-.45, .8), (-1, 0), (-.5, -.75), (0, -1), (.5, -.75)]


def loft(name, length, width, height, mat, bow=0.0, sect=CHAMFER, n=10, parent=None,
         matrix=None, bevel=0.0, smooth=35, bow_keys=None, cap=True):
    """Segment running along +X, width in Y, height in Z; `bow` lifts the middle along Z."""
    bm = bmesh.new()
    rings = []
    for i in range(n + 1):
        t = i / n
        w, h = lerp_keys(width, t), lerp_keys(height, t)
        lift = lerp_keys(bow_keys, t) if bow_keys else bow * 4 * t * (1 - t)
        rings.append([bm.verts.new((t * length, u * w, lift + v * h)) for u, v in sect])
    k = len(sect)
    for a, b in zip(rings, rings[1:]):
        for j in range(k):
            bm.faces.new((a[j], a[(j + 1) % k], b[(j + 1) % k], b[j]))
    if cap:
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
    return mesh_obj(name, bm, mat, parent, matrix, smooth, bevel)


def lathe(name, profile, mat, segs=32, parent=None, matrix=None, bevel=0.0, smooth=35, squash=(1, 1),
          arc=TAU):
    """profile = [(r, z), ...] bottom to top, revolved about Z."""
    bm = bmesh.new()
    full = abs(arc - TAU) < 1e-6
    count = segs if full else segs + 1
    rings = []
    for r, z in profile:
        if r < 1e-5:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((r * math.cos(arc * i / segs) * squash[0],
                                        r * math.sin(arc * i / segs) * squash[1], z)) for i in range(count)])
    for a, b in zip(rings, rings[1:]):
        m = max(len(a), len(b))
        rng = range(m) if full else range(m - 1)
        for i in rng:
            j = (i + 1) % m
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                bm.faces.new((a[i], a[j], b[0]))
            else:
                bm.faces.new((a[i], a[j], b[j], b[i]))
    if full:
        for r in (rings[0], rings[-1]):
            if len(r) > 2:
                bm.faces.new(r)
    return mesh_obj(name, bm, mat, parent, matrix, smooth, bevel)


def cyl(name, r, depth, mat, segs=20, parent=None, matrix=None, bevel=0.0, r2=None):
    r2 = r if r2 is None else r2
    return lathe(name, [(r, -depth / 2), (r2, depth / 2)], mat, segs, parent, matrix, bevel)


def rod(name, p0, p1, r, mat, segs=10, parent=None, r2=None, bevel=0.0):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    m = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
    m.translation = (p0 + p1) / 2
    return cyl(name, r, d.length, mat, segs, parent, m, bevel, r2)


def sphere(name, r, mat, parent=None, matrix=None, segs=20, scale=(1, 1, 1)):
    n = max(6, segs // 2)
    prof = [(r * math.sin(math.pi * i / n) * 1.0, -r * math.cos(math.pi * i / n) * scale[2]) for i in range(n + 1)]
    prof[0] = (0, prof[0][1])
    prof[-1] = (0, prof[-1][1])
    return lathe(name, prof, mat, segs, parent, matrix, smooth=60, squash=scale[:2])


def gear(name, r, teeth, depth, mat, tooth=0.16, hole=0.45, parent=None, matrix=None, bevel=0.0, spokes=0):
    """Gear about Z. tooth and hole are fractions of r."""
    bm = bmesh.new()
    outer, inner = [], []
    ro, ri, rh = r, r * (1 - tooth), r * hole
    for i in range(teeth):
        a = TAU * i / teeth
        s = TAU / teeth
        for da, rad in ((-.30, ri), (-.17, ro), (.17, ro), (.30, ri)):
            ang = a + da * s
            outer.append((rad * math.cos(ang), rad * math.sin(ang)))
            inner.append((rh * math.cos(ang), rh * math.sin(ang)))
    n = len(outer)
    lo = [bm.verts.new((x, y, -depth / 2)) for x, y in outer]
    hi = [bm.verts.new((x, y, depth / 2)) for x, y in outer]
    il = [bm.verts.new((x, y, -depth / 2)) for x, y in inner]
    ih = [bm.verts.new((x, y, depth / 2)) for x, y in inner]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        bm.faces.new((hi[i], hi[j], ih[j], ih[i]))
        bm.faces.new((il[i], il[j], lo[j], lo[i]))
        bm.faces.new((ih[i], ih[j], il[j], il[i]))
    ob = mesh_obj(name, bm, mat, parent, matrix, 30, bevel)
    return ob


def band(name, R, width, thick, mat, segs=48, parent=None, matrix=None, bevel=0.0, arc=(0, TAU)):
    """Flat ring about Z: radial thickness `thick`, height `width`."""
    bm = bmesh.new()
    a0, a1 = arc
    full = abs((a1 - a0) - TAU) < 1e-6
    count = segs if full else segs + 1
    rings = []
    for i in range(count):
        a = a0 + (a1 - a0) * i / segs
        c, s = math.cos(a), math.sin(a)
        rings.append([bm.verts.new((rr * c, rr * s, z)) for rr, z in
                      ((R - thick / 2, -width / 2), (R + thick / 2, -width / 2),
                       (R + thick / 2, width / 2), (R - thick / 2, width / 2))])
    for i in range(segs):
        a, b = rings[i], rings[(i + 1) % count]
        for k in range(4):
            bm.faces.new((a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]))
    if not full:
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
    return mesh_obj(name, bm, mat, parent, matrix, 35, bevel)


def plate(name, outline, thick, mat, parent=None, matrix=None, bevel=0.0, smooth=35):
    """Polygon in the XZ plane, extruded along Y (centred)."""
    bm = bmesh.new()
    f = [bm.verts.new((x, -thick / 2, z)) for x, z in outline]
    b = [bm.verts.new((x, thick / 2, z)) for x, z in outline]
    bm.faces.new(f)
    bm.faces.new(b)
    n = len(outline)
    for i in range(n):
        bm.faces.new((f[i], f[(i + 1) % n], b[(i + 1) % n], b[i]))
    return mesh_obj(name, bm, mat, parent, matrix, smooth, bevel)


def tube(name, pts, r, mat, segs=8, parent=None, matrix=None, taper=None, closed=False):
    """Round tube through points (parallel-transport frames)."""
    pts = [Vector(p) for p in pts]
    n = len(pts)
    bm = bmesh.new()
    tang = []
    for i in range(n):
        a = pts[max(i - 1, 0)] if not closed else pts[(i - 1) % n]
        b = pts[min(i + 1, n - 1)] if not closed else pts[(i + 1) % n]
        tang.append((b - a).normalized())
    ref = Vector((0, 0, 1)) if abs(tang[0].z) < .9 else Vector((1, 0, 0))
    u = tang[0].cross(ref).normalized()
    rings = []
    for i in range(n):
        if i:
            q = tang[i - 1].rotation_difference(tang[i])
            u = (q @ u).normalized()
        v = tang[i].cross(u)
        rr = r if taper is None else r * lerp_keys(taper, i / (n - 1))
        rings.append([bm.verts.new(pts[i] + (u * math.cos(TAU * k / segs) + v * math.sin(TAU * k / segs)) * rr)
                      for k in range(segs)])
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for a, b in pairs:
        for k in range(segs):
            bm.faces.new((a[k], a[(k + 1) % segs], b[(k + 1) % segs], b[k]))
    if not closed:
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
    return mesh_obj(name, bm, mat, parent, matrix, 50)


def crystal(name, r, bottom, body, top, mat, sides=6, parent=None, matrix=None, seed=1, jitter=.12,
            lean=(0, 0), squash=(1, 1), waist=.86):
    """Faceted shard: apex, lower ring, upper ring, chiselled apex. Z axis, origin at the lower ring."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    lo, mid, hi = [], [], []
    for i in range(sides):
        a = TAU * (i + rnd.uniform(-jitter, jitter)) / sides
        c, s = math.cos(a) * squash[0], math.sin(a) * squash[1]
        lo.append(bm.verts.new((r * waist * c, r * waist * s, rnd.uniform(-.04, .04) * body)))
        hi.append(bm.verts.new((r * c, r * s, body * (1 + rnd.uniform(-.16, .1)))))
    ap0 = bm.verts.new((0, 0, -bottom))
    ap1 = bm.verts.new((lean[0], lean[1], body + top))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ap0, lo[j], lo[i]))
        bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
        bm.faces.new((hi[i], hi[j], ap1))
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    return mesh_obj(name, bm, mat, parent, matrix, smooth=0)


def rot(axis, deg):
    return Matrix.Rotation(math.radians(deg), 4, axis)


def tr(*v):
    return Matrix.Translation(Vector(v))
