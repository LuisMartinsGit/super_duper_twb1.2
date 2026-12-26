"""kit.py - the pieces the Alanthor siege engines are put together from (Blender 5.1).

Every piece is a small closed mesh made in code: turned (lathe), bent (tube), sawn (slab), cut (annulus, gear),
grown (crystal) or written (runes). It is added to the Part that is open, in that part's own space, with the name
of what it is made of (PAL). A Part becomes one object of the FBX: what moves by itself in the game, or is shown
by itself, is a Part of its own (engine.py).

The front of an engine is -Y, up is +Z, metres."""
import math, random
import bpy, bmesh
from mathutils import Vector as V, Matrix, Quaternion

TAU = math.tau
PAINT, ENAMEL, AETHER = 0, 1, 2

# what: (colour as seen (sRGB), metal, rough, how worn its edges are, sheet)
PAL = {
    "red":    ((.500, .085, .075), .00, .40, .55, PAINT),
    "redd":   ((.330, .060, .060), .00, .50, .45, PAINT),
    "gold":   ((.960, .690, .270), .45, .34, .85, PAINT),
    "brass":  ((.730, .500, .235), .40, .42, .75, PAINT),
    "copper": ((.800, .400, .225), .40, .40, .75, PAINT),
    "iron":   ((.215, .240, .300), .35, .48, .70, PAINT),
    "dark":   ((.105, .115, .150), .20, .60, .40, PAINT),
    "steel":  ((.560, .610, .680), .45, .34, .80, PAINT),
    "slate":  ((.185, .235, .320), .00, .62, .65, PAINT),
    "rock":   ((.470, .450, .430), .00, .85, .60, PAINT),
    "stone":  ((.760, .725, .650), .00, .70, .60, PAINT),
    "shot":   ((.265, .275, .320), .35, .42, .70, PAINT),
    "player": ((.500, .500, .500), .00, .36, .60, ENAMEL),
    "cloth":  ((.500, .500, .500), .00, .85, .15, ENAMEL),
    # light: (kind 0 liquid in glass, 1 crystal, 2 written, 3 lens; how bright)
    "aether": (0., 1.0), "gem": (1., 1.0), "rune": (2., 1.0), "eye": (3., 1.0),
}

_open = None


def at(p=(0, 0, 0), rx=0., ry=0., rz=0., s=1.):
    """Where a piece goes: turned about X, then Y, then Z (degrees), then moved."""
    m = Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(ry), 4, "Y") @ Matrix.Rotation(math.radians(rx), 4, "X")
    return Matrix.Translation(V(p)) @ m @ Matrix.Diagonal((s, s, s, 1.))


def frame(o, x, z):
    """A place with its own X and Z axes."""
    z = V(z).normalized(); x = V(x); x = (x - z * x.dot(z)).normalized(); y = z.cross(x)
    m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = V(o)
    return m


FRONT = frame((0, 0, 0), (1, 0, 0), (0, -1, 0))        # local Z looks forward (-Y), X to the right


class Part:
    """One object of the engine. gear: which look it belongs to ("" always there)."""
    def __init__(self, name, pivot=(0, 0, 0), parent=None, gear=""):
        self.name, self.pivot, self.parent, self.gear = name, V(pivot), parent, gear
        self.v, self.f, self.m, self.uv, self.fx = [], [], [], [], []
        self.copies = []                                # the same mesh again: (name, pivot, turn about Z)

    def __enter__(self):
        global _open
        self._was, _open = _open, self
        return self

    def __exit__(self, *a):
        global _open
        _open = self._was

    @property
    def world(self):
        p = V(self.pivot); q = self.parent
        while q is not None: p += q.pivot; q = q.parent
        return p


def _put(verts, faces, mat, T=None, uvs=None, glow=1., phase=None, outward=True):
    """Adds a piece. verts are in engine space unless the part is entered with local(); T places it."""
    part = _open
    pal = PAL[mat]
    bm = bmesh.new()
    vs = [bm.verts.new(V(p)) for p in verts]
    bm.verts.ensure_lookup_table()
    uvl = bm.loops.layers.uv.new("uv")
    made = []
    for i, f in enumerate(faces):
        if len(set(f)) < 3: continue
        try: face = bm.faces.new([vs[k] for k in f])
        except ValueError: continue
        if uvs is not None:
            for lp, k in zip(face.loops, range(len(f))): lp[uvl].uv = uvs[i][k]
        made.append(face)
    if outward: bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    _take(bm, mat, T, glow, phase)
    bm.free()


def _take(bm, mat, T, glow, phase):
    part = _open
    pal = PAL[mat]
    light = len(pal) == 2
    slot = AETHER if light else pal[4]
    T = T if T is not None else Matrix()
    flip = T.to_3x3().determinant() < 0
    base = len(part.v)
    bm.verts.index_update()
    uvl = bm.loops.layers.uv.active
    w = part.world
    part.v += [T @ v.co - w for v in bm.verts]
    ph = random.random() if phase is None else phase
    for f in bm.faces:
        idx = [base + l.vert.index for l in f.loops]; uv = [tuple(l[uvl].uv) for l in f.loops] if uvl else [(0, 0)] * len(idx)
        if flip: idx.reverse(); uv.reverse()
        part.f.append(idx); part.m.append((mat, slot)); part.uv.append(uv)
        part.fx.append((pal[0] / 3., ph, glow * pal[1] * .5, 1.) if light else (0., 0., 0., 1.))


# --- turned ---------------------------------------------------------------------------------------------------------

def lathe(profile, mat, T=None, n=20, glow=1., phase=None, arc=1.):
    """(radius, height) from bottom to top round the local Z axis. Radius 0 closes it. The light in it runs along Z."""
    vs, rings, along = [], [], 0.
    us = [0.]
    for a, b in zip(profile, profile[1:]): us.append(us[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    for r, z in profile:
        if r < 1e-6: rings.append([len(vs)] * n); vs.append((0, 0, z))
        else:
            rings.append(list(range(len(vs), len(vs) + n))); vs += [(r * math.cos(TAU * i / n), r * math.sin(TAU * i / n), z) for i in range(n)]
    fs, uv = [], []
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        for i in range(n):
            j = (i + 1) % n; q = [a[i], a[j], b[j], b[i]]; t = [(i / n, us[k]), ((i + 1) / n, us[k]), ((i + 1) / n, us[k + 1]), (i / n, us[k + 1])]
            keep = [x for x in range(4) if q[x] != q[x - 1]]
            if len(keep) >= 3: fs.append([q[x] for x in keep]); uv.append([t[x] for x in keep])
    for k, end in ((0, True), (len(rings) - 1, False)):
        if profile[k][0] >= 1e-6 and abs(profile[0][0] - profile[-1][0]) + abs(profile[0][1] - profile[-1][1]) > 1e-6:
            ring = rings[k]; fs.append(ring[::-1] if end else ring[:]); uv.append([(i / n, us[k]) for i in range(n)])
    _put(vs, fs, mat, T, uv, glow, phase)


def cyl(a, b, r, mat, n=14, r1=None, glow=1., phase=None):
    """A rod from a to b."""
    a, b = V(a), V(b); d = b - a; x = (1, 0, 0) if abs(d.normalized().x) < .9 else (0, 1, 0)
    lathe([(r, 0), (r if r1 is None else r1, d.length)], mat, frame(a, x, d), n, glow, phase)


def ball(c, r, mat, n=16, squash=1., T=None, glow=1.):
    m = max(4, n // 2)
    lathe([(r * math.sin(math.pi * k / m), -r * squash * math.cos(math.pi * k / m)) for k in range(m + 1)], mat, (T or Matrix()) @ Matrix.Translation(V(c)), n, glow)


def torus(R, r, mat, T=None, n=32, k=8, glow=1., flat=1.):
    vs = [((R + r * math.cos(TAU * j / k)) * math.cos(TAU * i / n), (R + r * math.cos(TAU * j / k)) * math.sin(TAU * i / n), r * flat * math.sin(TAU * j / k)) for i in range(n) for j in range(k)]
    fs = [[i * k + j, ((i + 1) % n) * k + j, ((i + 1) % n) * k + (j + 1) % k, i * k + (j + 1) % k] for i in range(n) for j in range(k)]
    uv = [[(j / k, i / n * TAU * R), (j / k, (i + 1) / n * TAU * R), ((j + 1) / k, (i + 1) / n * TAU * R), ((j + 1) / k, i / n * TAU * R)] for i in range(n) for j in range(k)]
    _put(vs, fs, mat, T, uv, glow)


# --- bent -----------------------------------------------------------------------------------------------------------

def bend(points, r=.12, seg=5):
    """The path with its corners rounded."""
    P = [V(p) for p in points]; out = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]):
        u, w = (a - b), (c - b); q = min(r, u.length * .48, w.length * .48); s, e = b + u.normalized() * q, b + w.normalized() * q
        out += [(s * (1 - t) ** 2 + b * 2 * t * (1 - t) + e * t * t) for t in [k / seg for k in range(seg + 1)]]
    return out + [P[-1]]


def tube(points, r, mat, n=10, glow=1., phase=None):
    """A pipe along a path; r may be one number or one for every point."""
    P = [V(p) for p in points]; m = len(P); rs = [r] * m if not isinstance(r, (list, tuple)) else list(r)
    tan = [((P[min(i + 1, m - 1)] - P[max(i - 1, 0)])).normalized() for i in range(m)]
    x = tan[0].orthogonal().normalized(); vs, us = [], [0.]
    for i in range(m):
        if i: x = (tan[i - 1].rotation_difference(tan[i]) @ x); us.append(us[-1] + (P[i] - P[i - 1]).length)
        x = (x - tan[i] * x.dot(tan[i])).normalized(); y = tan[i].cross(x)
        vs += [P[i] + (x * math.cos(TAU * j / n) + y * math.sin(TAU * j / n)) * rs[i] for j in range(n)]
    fs = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(m - 1) for j in range(n)]
    uv = [[(j / n, us[i]), ((j + 1) / n, us[i]), ((j + 1) / n, us[i + 1]), (j / n, us[i + 1])] for i in range(m - 1) for j in range(n)]
    fs += [list(range(n))[::-1], [(m - 1) * n + j for j in range(n)]]; uv += [[(0, us[0])] * n, [(0, us[-1])] * n]
    _put(vs, fs, mat, None, uv, glow, phase)


# --- sawn and cut ---------------------------------------------------------------------------------------------------

def slab(poly, thick, mat, T=None, chamfer=.0, glow=1.):
    """A board of this outline (local XY), its middle in the plane. chamfer: its edges are broken by so much."""
    bm = bmesh.new(); bm.loops.layers.uv.new("uv")
    f = bm.faces.new([bm.verts.new((x, y, -thick / 2)) for x, y in poly])
    r = bmesh.ops.extrude_face_region(bm, geom=[f]); up = [e for e in r["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=up, vec=(0, 0, thick)); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if chamfer > 0:
        rim = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6]
        bmesh.ops.bevel(bm, geom=rim, offset=min(chamfer, thick * .45), segments=1, affect="EDGES", profile=.5, clamp_overlap=True)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    uvl = bm.loops.layers.uv.active
    for face in bm.faces:
        for lp in face.loops: lp[uvl].uv = (lp.vert.co.x, lp.vert.co.y)
    _take(bm, mat, T, glow, None); bm.free()


def box(size, p, mat, T=None, chamfer=.012, rx=0., ry=0., rz=0.):
    """A block with its middle at p."""
    w, d, h = size
    m = (T or Matrix()) @ at(p, rx, ry, rz)
    slab([(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)], h, mat, m, chamfer)


def beam(a, b, w, h, mat, chamfer=.014, up=(0, 0, 1)):
    """A squared beam from a to b, w wide and h high."""
    a, b = V(a), V(b); d = b - a; z = d.normalized(); u = V(up)
    if abs(z.dot(u)) > .98: u = V((0, 1, 0))
    x = u.cross(z).normalized(); m = frame((a + b) / 2, x, z)
    slab([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], d.length, mat, m, chamfer)


def annulus(ro, ri, thick, mat, T=None, teeth=0, depth=.05, n=32, arc=(0., 360.), glow=1.):
    """A flat ring, toothed on its outside if asked; a piece of one with arc."""
    pts = []                                            # (angle, outer radius)
    whole = abs(arc[1] - arc[0] - 360.) < 1e-6
    if teeth:
        for i in range(teeth):
            for t, r in ((.0, ro - depth), (.22, ro - depth), (.34, ro), (.66, ro), (.78, ro - depth)): pts.append(((i + t) / teeth, r))
    else: pts = [(i / n, ro) for i in range(n if whole else n + 1)]
    a0, a1 = math.radians(arc[0]), math.radians(arc[1]); m = len(pts); vs = []
    for t, r in pts:
        a = a0 + (a1 - a0) * t; c, s = math.cos(a), math.sin(a)
        vs += [(r * c, r * s, -thick / 2), (r * c, r * s, thick / 2), (ri * c, ri * s, thick / 2), (ri * c, ri * s, -thick / 2)]
    fs, uv = [], []
    for i in range(m if whole else m - 1):
        j = (i + 1) % m; p, q = i * 4, j * 4; u0, u1 = pts[i][0] * TAU * ro, (pts[i][0] if j else pts[i][0]) * TAU * ro
        for k in range(4): fs.append([p + k, q + k, q + (k + 1) % 4, p + (k + 1) % 4]); uv.append([(k / 4, u0), (k / 4, u1), ((k + 1) / 4, u1), ((k + 1) / 4, u0)])
    if not whole:
        fs += [[0, 1, 2, 3], [(m - 1) * 4 + k for k in (3, 2, 1, 0)]]; uv += [[(0, 0)] * 4, [(0, 0)] * 4]
    _put(vs, fs, mat, T, uv, glow)


def gear(r, thick, teeth, mat, T=None, spokes=5, hub=.26, depth=None, light=None):
    """A spoked wheel with teeth. light: what its hub is made of, if not of the same."""
    T = T or Matrix(); depth = depth or r * .13; annulus(r, r * .70, thick, mat, T, teeth, depth)
    for i in range(spokes):
        m = T @ at(rz=360 / spokes * i); slab([(r * hub * .7, -r * .075), (r * .74, -r * .055), (r * .74, r * .055), (r * hub * .7, r * .075)], thick * .7, mat, m, thick * .12)
    lathe([(r * hub, -thick * .7), (r * hub, thick * .7)], mat, T, 14)
    if light: lathe([(r * hub * .62, -thick * .8), (r * hub * .62, thick * .8)], light, T, 12)


# --- grown ----------------------------------------------------------------------------------------------------------

def crystal(h, r, mat="gem", T=None, n=6, foot=.22, tip=.34, seed=0, glow=1.):
    """A crystal standing on its lower point: h high, r thick."""
    rnd = random.Random(seed); T = T or Matrix(); off = rnd.random() * TAU
    ring = lambda z, k: [(r * k * (1 + .10 * (rnd.random() - .5)) * math.cos(off + TAU * i / n), r * k * (1 + .10 * (rnd.random() - .5)) * math.sin(off + TAU * i / n), z + h * .05 * (rnd.random() - .5)) for i in range(n)]
    vs = [(0, 0, 0)] + ring(h * foot, .92) + ring(h * (1 - tip), 1.) + [(r * .12 * (rnd.random() - .5), 0, h)]
    fs, uv = [], []
    for i in range(n):
        j = (i + 1) % n; a, b, c, d = 1 + i, 1 + j, 1 + n + j, 1 + n + i; u, w = i / n, (i + 1) / n
        for f, t in (([0, b, a], [(u, 0), (w, h * foot), (u, h * foot)]), ([a, b, c, d], [(u, h * foot), (w, h * foot), (w, h * (1 - tip)), (u, h * (1 - tip))]), ([d, c, 1 + 2 * n], [(u, h * (1 - tip)), (w, h * (1 - tip)), (u, h)])): fs.append(f); uv.append(t)
    _put(vs, fs, mat, T, uv, glow, None)


def rock(c, r, mat, seed=0, T=None, cuts=2, rough=.16):
    """A lump of stone, cut into facets."""
    rnd = random.Random(seed); bm = bmesh.new(); bm.loops.layers.uv.new("uv")
    bmesh.ops.create_icosphere(bm, subdivisions=cuts, radius=r)
    for v in bm.verts: v.co *= 1 + rough * (rnd.random() * 2 - 1)
    for _ in range(9):
        d = V((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized(); q = r * rnd.uniform(.78, .92)
        for v in bm.verts:
            k = v.co.dot(d)
            if k > q: v.co -= d * (k - q)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    _take(bm, mat, (T or Matrix()) @ Matrix.Translation(V(c)), 1., None); bm.free()


# --- written --------------------------------------------------------------------------------------------------------
# The marks of an instrument, not of an alphabet: arcs, dots, wedges and bars that stand about a middle line.
def _c(x, y, r, n=8, a=0., b=TAU):
    q = [(x + r * math.cos(a + (b - a) * i / n), y + r * math.sin(a + (b - a) * i / n)) for i in range(n + 1)]; return list(zip(q, q[1:]))


_dot = lambda x, y, s=.07: [((x - s, y), (x + s, y))]
_A = math.radians
GLYPHS = [
    _c(0, -.10, .34, 6, _A(200), _A(340)) + _c(0, -.10, .16, 5, _A(200), _A(340)) + _dot(0, .30),                      # two bowls and a dot
    [((-.34, -.30), (0, .10)), ((0, .10), (.34, -.30)), ((-.34, .02), (0, .42)), ((0, .42), (.34, .02))],              # two roofs
    _c(0, .0, .36, 8, _A(20), _A(160)) + [((-.34, -.30), (-.12, -.30)), ((.12, -.30), (.34, -.30))] + _dot(0, .0),      # a dome over a gap
    [((0, .46), (.30, .0)), ((.30, .0), (0, -.46)), ((0, -.46), (-.30, .0)), ((-.30, .0), (0, .46))] + _dot(0, .0),     # a lozenge with a middle
    [((-.36, .30), (.36, .30)), ((-.24, .0), (.24, .0)), ((-.12, -.30), (.12, -.30))],                                 # bars that grow short
    _c(0, .12, .20, 8) + [((-.34, -.22), (0, -.44)), ((0, -.44), (.34, -.22))],                                        # a ring over a wedge
    _c(-.22, 0, .34, 6, _A(-55), _A(55)) + _c(.22, 0, .34, 6, _A(125), _A(235)) + _dot(0, .42) + _dot(0, -.42),         # an eye on end
    [((-.32, -.40), (-.32, -.06)), ((0, -.40), (0, .22)), ((.32, -.40), (.32, -.06))] + _dot(-.32, .12) + _dot(.32, .12) + _dot(0, .42),   # three rods and their sparks
    _c(0, 0, .34, 8, _A(-70), _A(70)) + _c(0, 0, .34, 8, _A(110), _A(250)) + [((-.12, 0), (.12, 0))],                   # a ring, cut
    [((-.34, .36), (0, .06)), ((0, .06), (.34, .36))] + _c(0, -.24, .17, 7),                                           # a wedge over a ring
]


def _flat(quads, mat, T, glow):
    """Flat pieces, one side only: the aether is drawn from both."""
    vs, fs = [], []
    for q in quads: fs.append(list(range(len(vs), len(vs) + 4))); vs += [(x, y, 0.) for x, y in q]
    _put(vs, fs, mat, T, [[(0, 0), (1, 0), (1, 1), (0, 1)]] * len(fs), glow, outward=False)


def runes(R, size, count, mat="rune", T=None, seed=0, width=.12, glow=1., arc=(0., 360.), lines=True, lift=0.):
    """Marks round a circle, their feet to its middle, between two thin lines."""
    rnd = random.Random(seed); T = (T or Matrix()) @ at((0, 0, lift)); last = -1; quads = []
    for i in range(count):
        g = rnd.randrange(len(GLYPHS)); g = (g + 1) % len(GLYPHS) if g == last else g; last = g
        m = at(rz=arc[0] + (arc[1] - arc[0]) * (i + (.5 if arc[1] - arc[0] < 359 else 0)) / count) @ at((R, 0, 0), rz=-90, s=size)
        for p, q in GLYPHS[g]:
            p, q = V((*p, 0)), V((*q, 0)); d = (q - p).normalized(); n = V((-d.y, d.x, 0)) * width / 2; d *= width * .35
            quads.append([(m @ c).xy[:] for c in (p - d - n, q + d - n, q + d + n, p - d + n)])
    if lines:
        k = max(28, count * 3); a0, a1 = math.radians(arc[0]), math.radians(arc[1])
        for r in (R - size * .90, R + size * .90):
            c = [(math.cos(a0 + (a1 - a0) * i / k), math.sin(a0 + (a1 - a0) * i / k)) for i in range(k + 1)]; u, w = r - size * .055, r + size * .055
            quads += [[(c[i][0] * u, c[i][1] * u), (c[i][0] * w, c[i][1] * w), (c[i + 1][0] * w, c[i + 1][1] * w), (c[i + 1][0] * u, c[i + 1][1] * u)] for i in range(k)]
    _flat(quads, mat, T, glow)


# --- woven ----------------------------------------------------------------------------------------------------------

def pennant(T, w, h, mat="cloth", swallow=.35, waves=.10, nx=6, ny=14, trim="gold"):
    """A hanging banner (local X wide, -Y down, facing +Z) with a forked end, cut double so that both sides are seen."""
    def side(z, back):
        vs, fs = [], []
        for j in range(ny + 1):
            for i in range(nx + 1):
                u, t = i / nx * 2 - 1, j / ny; low = h * (1 - swallow * (1 - abs(u)) * 1.0); y = -t * low
                bulge = waves * w * (math.sin(t * 5.2 + u * .9) * t * .9 + .35 * math.sin(u * 3.0 + t * 2.) * t)
                vs.append((u * w / 2 * (1 - .06 * t), y, bulge + z))
        for j in range(ny):
            for i in range(nx):
                a = j * (nx + 1) + i; q = [a, a + nx + 1, a + nx + 2, a + 1]; fs.append(q[::-1] if back else q)
        _put(vs, fs, mat, T, None, outward=False)
    side(.006, False); side(-.006, True)


def rivets(points, r, mat, normal, n=6):
    for p in points: lathe([(r, 0), (r * .8, r * .55), (0, r * .8)], mat, frame(p, V(normal).orthogonal(), normal), n)
