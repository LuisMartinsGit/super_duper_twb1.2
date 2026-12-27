# models.py - the meshes of a painted map's kit (Blender, no window).
#
# Run:  blender -b --factory-startup --python tools/maps/painted/models.py -- highfold|moatwatch
# Writes the FBX files into the kit and kit.csv (name, kind,
# box, triangles) into the plan. Rock, conifers, shrubs and blades come from the
# approved kit of Fiendstone Pass; broad-leaved trees, willows and all masonry
# are made here. Mesh paint and uv: what Shaders/Citadel expects.
#
# Work space: metres, y up, right-handed. Unity turns x round on import, so the
# boxes in kit.csv have x negated.
import bpy, sys, os, csv, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from maps import MAPS, SCENES
KEY = sys.argv[-1]; M = MAPS[KEY]
SRC = SCENES + "Fiendstone Pass/Citadel/"

class Mesh:
    def __init__(self): self.v, self.f, self.n, self.c, self.uv, self.uv2 = [], [], [], [], [], []
    def face(self, pts, normal, colours, uv, uv2=None):
        i = len(self.v); self.v += [tuple(p) for p in pts]; self.f.append(tuple(range(i, i + len(pts))))
        self.n += [tuple(n) for n in (normal if np.ndim(normal) == 2 else [normal] * len(pts))]
        self.c += [tuple(c) for c in (colours if np.ndim(colours) == 2 else [colours] * len(pts))]
        self.uv += [tuple(u) for u in uv]; self.uv2 += [uv2 or (0, 0)] * len(pts)

def load(file):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.fbx(filepath=SRC + file + ".fbx", colors_type="LINEAR")
    out = {}
    for o in bpy.data.objects:
        if o.type != "MESH": continue
        me = o.data; m = Mesh(); nl = len(me.loops)
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); m.v = co.reshape(-1, 3)
        m.f = [tuple(p.vertices) for p in me.polygons]
        m.n = np.array([tuple(c.vector) for c in me.corner_normals], np.float32)
        c = np.empty(nl * 4, np.float32); me.color_attributes[0].data.foreach_get("color", c); m.c = c.reshape(-1, 4)
        m.uv = m.uv2 = np.zeros((nl, 2), np.float32)
        if me.uv_layers:
            u = np.empty(nl * 2, np.float32); me.uv_layers[0].data.foreach_get("uv", u); m.uv = u.reshape(-1, 2)
        out[o.name] = m
    return out

rows = []; _kind = [0]
def export(file, meshes, planted, masonry=False):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for at, (name, m) in enumerate(meshes.items()):
        v = np.asarray(m.v, np.float32); me = bpy.data.meshes.new(name)
        me.from_pydata([(x, -z, y) for x, y, z in v.tolist()], [], m.f)
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.asarray(m.uv, np.float32).ravel())
        if masonry: me.uv_layers.new(name="Size").data.foreach_set("uv", np.asarray(m.uv2, np.float32).ravel())
        me.color_attributes.new("paint", "FLOAT_COLOR", "CORNER").data.foreach_set("color", np.asarray(m.c, np.float32).ravel())
        n = np.asarray(m.n, np.float32); me.normals_split_custom_set([(a, -c, b) for a, b, c in n.tolist()])
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        a, b = v.min(0), v.max(0)
        rows.append([name, _kind[0] if planted else -1] + [round(float(q), 4) for q in (-b[0], a[1], a[2], -a[0], b[1], b[2])] + [sum(len(f) - 2 for f in m.f)])
        if planted: _kind[0] += 1
    bpy.ops.export_scene.fbx(filepath=f"{M.kit}/{file}.fbx", object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")

# ── trees ────────────────────────────────────────────────────────────────────
def move_leaves(m, du, dv, thin=1.0):
    o = Mesh(); o.v = m.v * np.array([thin, 1, thin]); o.f, o.n, o.c = m.f, m.n, m.c
    o.uv = m.uv + np.array([du, dv]) * (m.c[:, 3:4] > .5); o.uv2 = m.uv2; return o

def limb(m, a, b, ra, rb, light=.5, sides=6):
    a, b = np.array(a, float), np.array(b, float); d = b - a; d /= np.linalg.norm(d)
    s = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); s /= np.linalg.norm(s); t = np.cross(d, s)
    ring = [math.cos(2*math.pi*i/sides) * s + math.sin(2*math.pi*i/sides) * t for i in range(sides)]
    for i in range(sides):
        p, q = ring[i], ring[(i + 1) % sides]
        pts = [a + p*ra, a + q*ra, b + q*rb, b + p*rb]
        nn = np.cross(pts[1] - pts[0], pts[3] - pts[0])
        if nn @ (p + q) < 0: pts = [pts[1], pts[0], pts[3], pts[2]]; p, q = q, p
        m.face(pts, [p, q, q, p], (light, 0, .5, 0), [(0, 0)] * 4)

def card(m, c, right, up, normal, paint, cell):
    u0, v0 = cell; e = .012
    pts = [c - right - up, c + right - up, c + right + up, c - right + up]
    if np.cross(pts[1] - pts[0], pts[3] - pts[0]) @ normal[0] < 0: pass
    m.face(pts, normal, paint, [(u0 + e, v0 + e), (u0 + .5 - e, v0 + e), (u0 + .5 - e, v0 + .5 - e), (u0 + e, v0 + .5 - e)])

def unit(v): return v / max(np.linalg.norm(v), 1e-6)

def broad(seed, height, spread, blobs, cards):
    """A round crown on a forked trunk."""
    r = np.random.default_rng(seed); m = Mesh(); fork = height * .34
    limb(m, (0, -.5, 0), (r.normal(0, .12), fork, r.normal(0, .12)), .30, .20, .35, 7)
    mid = np.array([0, height * .64, 0])
    for b in range(blobs):
        a = 2 * math.pi * b / max(blobs - 1, 1) + r.uniform(-.3, .3)
        k = 0 if b == blobs - 1 else spread * r.uniform(.48, .62)
        c = np.array([k * math.cos(a), height * (.80 if k == 0 else r.uniform(.50, .68)), k * math.sin(a)])
        limb(m, (0, fork - .15, 0), c, .15, .05, .3, 5)
        R = spread * r.uniform(.46, .58)
        for i in range(cards):
            y = 1 - 2 * (i + .5) / cards; f = i * 2.39996 + seed + b; q = math.sqrt(1 - y * y)
            d = np.array([q * math.cos(f), y * .85, q * math.sin(f)]); p = c + d * R * r.uniform(.62, .92)
            out = unit(p - mid + (0, .6, 0)); face = unit(d + r.normal(0, .35, 3) + (0, .25, 0))
            s = unit(np.cross((0, 1, 0), face) + r.normal(0, .12, 3)); t = np.cross(face, s); g = R * r.uniform(.62, .86)
            h = (p[1] - height * .3) / (height * .75)
            light = float(np.clip(.18 + .50 * h + .30 * d[1], .05, 1))
            card(m, p, s * g, t * g, [unit(out + .25 * face)] * 4, [(light * .82, .5, r.uniform(), 1)] * 2 + [(light, .8, r.uniform(), 1)] * 2, (0, .5))
    return m

def willow(seed, height, spread):
    """A dome of hanging strands."""
    r = np.random.default_rng(seed); m = Mesh(); fork = height * .38
    lean = r.normal(0, .25, 2)
    limb(m, (0, -.5, 0), (lean[0], fork, lean[1]), .42, .28, .32, 7)
    for b in range(5):
        a = 2 * math.pi * b / 5 + r.uniform(-.2, .2); limb(m, (lean[0], fork - .2, lean[1]), (spread * .55 * math.cos(a), height * .80, spread * .55 * math.sin(a)), .18, .06, .3, 5)
    for ring, count, top in ((1.0, 15, .74), (.74, 12, .88), (.44, 9, .97)):
        for i in range(count):
            # each bough arches out of the crown and hangs: a card of three lengths
            a = 2 * math.pi * (i + r.uniform(-.25, .25)) / count + ring; k = spread * ring * r.uniform(.9, 1.08)
            y1 = height * top * r.uniform(.96, 1.04); long = height * (.60 if ring > .9 else .44) * r.uniform(.85, 1.1)
            d = np.array([math.cos(a), 0, math.sin(a)]); s = unit(np.array([-d[2], 0, d[0]]) + d * r.uniform(-.25, .25)); w = spread * .36 * r.uniform(.9, 1.2)
            path = [(d * k * .22 + (0, min(y1 + height * .10, height), 0), .55), (d * k * .74 + (0, y1 + height * .03, 0), 1.0), (d * k * 1.0 + (0, y1 - long * .32, 0), 1.0), (d * k * 1.06 + (0, max(.45, y1 - long), 0), .9)]
            tone = r.uniform(); e = .012; vv = [1 - e, .87, .72, .5 + e]
            ns = [unit(d * .3 + (0, 1, 0)), unit(d + (0, .9, 0)), unit(d + (0, .3, 0)), unit(d + (0, .05, 0))]
            li = [min(1, .55 + .45 * top), .50 + .45 * top, .34 + .30 * top, .20 + .22 * ring]
            for q in range(3):
                (p0, w0), (p1, w1) = path[q], path[q + 1]
                m.face([p1 - s*w*w1, p1 + s*w*w1, p0 + s*w*w0, p0 - s*w*w0], [ns[q + 1]] * 2 + [ns[q]] * 2, [(li[q + 1], .5, tone, 1)] * 2 + [(li[q], .8, tone, 1)] * 2,
                       [(.5 + e, vv[q + 1]), (1 - e, vv[q + 1]), (1 - e, vv[q]), (.5 + e, vv[q])])
    for i in range(9):                                       # leaves over the middle, where the boughs part
        a = i * 2.4; k = spread * .30 * math.sqrt((i + .5) / 9); p = np.array([k * math.cos(a), height * 1.0 - k * .25, k * math.sin(a)])
        n = unit(np.array([p[0], 1.6, p[2]])); s = unit(np.cross(n, (math.sin(a), 0, math.cos(a + .4)))); card(m, p, s * spread * .30, np.cross(n, s) * spread * .30, [n] * 4, (.95, .9, r.uniform(), 1), (0, .5))
    return m

# ── masonry: every face of a block one quad (TWBCitadelStone.shader) ─────────
KIND_STONE, KIND_CORE = 0, 2
def block(m, c, t, u, o, w, h, d, tone, faces="otlrib", kind=KIND_STONE):
    """c: centre. t, u, o: along, up, out. w, h, d: size along them."""
    c, t, u, o = (np.asarray(q, float) for q in (c, t, u, o))
    if np.cross(t, u) @ o < 0: t = -t
    for f in faces:
        n, a, b, x, y, z = {"o": (o, t, u, w, h, d), "i": (-o, -t, u, w, h, d), "t": (u, t, -o, w, d, h), "b": (-u, t, o, w, d, h), "r": (t, -o, u, d, h, w), "l": (-t, o, u, d, h, w)}[f]
        q = c + n * z / 2
        pts = [q - a*x/2 - b*y/2, q + a*x/2 - b*y/2, q + a*x/2 + b*y/2, q - a*x/2 + b*y/2]
        m.face(pts, n, [(kind / 255, float(np.clip(p[1] / 14, 0, 1)), tone, 1) for p in pts], [(0, 0), (x, 0), (x, y), (0, y)], (x, y))

def rubble(m, r, count, near, far, size=(.35, .9), y=0.0):
    for _ in range(count):
        a, k = r.uniform(0, 6.283), r.uniform(near, far)
        q = np.linalg.qr(r.normal(size=(3, 3)) * .5 + np.eye(3))[0]
        w, h, d = r.uniform(*size), r.uniform(*size) * .7, r.uniform(*size)
        block(m, (k * math.cos(a), y + h * .22, k * math.sin(a)), q[:, 0], q[:, 1] * np.sign(q[1, 1]), q[:, 2], w, h, d, r.uniform())

def wall(m, r, layout, courses, course, thick, top, gaps=()):
    """layout(s) -> (point, along, out) for s in metres round or along; courses from below the ground up; top(s) = how high it still stands."""
    length, at, closed = layout
    w0 = 1.05; n = max(3, int(round(length / w0))); w0 = length / n
    def stands(i, k):
        if k < 0: return True
        if closed: i %= n
        elif not 0 <= i < n: return False
        s = (i + .5) * w0; y = (k + 1) * course
        return y <= top(s) and not any(a < s < b and y0 < y - course / 2 < y1 for a, b, y0, y1 in gaps)
    low = -3
    for k in range(low, courses):
        for i in range(n):
            if not stands(i, k): continue
            s = (i + .5 + (.25 if k % 2 else -.25) * (1 if closed else 0)) * w0
            p, t, o = at(s); bulge = r.normal(0, .025)
            f = "oi" + ("t" if not (stands(i, k + 1)) or k % 5 == 4 else "")
            if not stands(i - 1, k): f += "lr"
            elif not stands(i + 1, k): f += "lr"
            if k + 1 > 0 and not stands(i, k - 1): f += "b"
            block(m, np.array(p) + np.array(o) * bulge + (0, (k + .5) * course, 0), t, (0, 1, 0), o, w0 * (.985 if not closed else 1.0 + .5 * thick * 2 * math.pi / length), course * .985, thick, r.uniform(), "".join(dict.fromkeys(f)))

def round_(R):
    def at(s): a = s / R; o = np.array([math.cos(a), 0, math.sin(a)]); return o * R, np.array([-o[2], 0, o[0]]), o
    return 2 * math.pi * R, at, True
def straight(a, b):
    a, b = np.array([a[0], 0, a[1]], float), np.array([b[0], 0, b[1]], float); l = np.linalg.norm(b - a); t = (b - a) / l
    return l, (lambda s: (a + t * s, t, np.array([t[2], 0, -t[0]]))), False

def tower(seed, R, height, low, thick=.8, door=True):
    """A round tower, broken down on one side."""
    r = np.random.default_rng(seed); m = Mesh(); C = 2 * math.pi * R; j = r.uniform(0, 6.28, 4)
    def top(s):
        a = s / R; return low + (height - low) * (.5 + .5 * math.cos(a - math.pi / 2)) ** .8 + .5 * math.sin(3 * a + j[0]) + .3 * math.sin(7 * a + j[1])
    g = [(C * .75 - .8, C * .75 + .8, -.1, 2.3)] if door else []
    g += [(C * q - .5, C * q + .5, y, y + 1.1) for q, y in ((.16, height * .42), (.36, height * .62))]
    wall(m, r, round_(R), int(height / .52) + 2, .52, thick, top, g)
    # a string course where it stands, and a floor of core inside
    n = int(C / .9)
    for i in range(n):
        s = (i + .5) * C / n
        if top(s) > height * .60: p, t, o = round_(R + thick * .30)[1](s); block(m, p + (0, height * .56, 0), t, (0, 1, 0), o, C / n, .24, thick * .8, r.uniform(), "otblr")
    block(m, (0, .1, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), R * 1.3, .3, R * 1.3, .5, "t", KIND_CORE)
    rubble(m, r, int(R * 6), R * .2, R + thick * .5 + .5); return m

def keep(seed):
    """The corner of a square keep, two walls standing, a stair turret."""
    r = np.random.default_rng(seed); m = Mesh(); a = 4.4; H = 9.5
    side = lambda hi, lo, ph: (lambda s: lo + (hi - lo) * max(0, 1 - s / (2 * a)) ** .7 + .5 * math.sin(s * 1.7 + ph))
    wall(m, r, straight((a, a), (-a, a)), 21, .52, 1.0, side(H, 5.0, 0), [(3.2, 4.2, 3.2, 5.0), (6.0, 6.9, 2.6, 4.2)])
    wall(m, r, straight((a, a), (a, -a)), 21, .52, 1.0, side(H, 3.6, 1), [(3.4, 4.6, 3.2, 5.0)])
    wall(m, r, straight((-a, a), (-a, -a)), 21, .52, 1.0, side(4.6, .6, 2)); wall(m, r, straight((a, -a), (-a, -a)), 21, .52, 1.0, side(3.0, .4, 3), [(3.2, 5.4, -.1, 9)])
    t = tower(seed + 1, 1.9, 12.0, 10.4, .6, False); i = len(m.v)
    m.v += [(x + a, y, z + a) for x, y, z in t.v]; m.f += [tuple(q + i for q in f) for f in t.f]; m.n += t.n; m.c += t.c; m.uv += t.uv; m.uv2 += t.uv2
    block(m, (0, .1, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), 2 * a - 1, .3, 2 * a - 1, .5, "t", KIND_CORE)
    rubble(m, r, 34, 1.5, 5.2); return m

def curtain(seed):
    r = np.random.default_rng(seed); m = Mesh(); ph = r.uniform(0, 6, 2); hi = r.uniform(3.0, 5.0)
    wall(m, r, straight((-2.8, 0), (2.8, 0)), 12, .52, 1.2, lambda s: hi + .9 * math.sin(s * 1.1 + ph[0]) + .5 * math.sin(s * 2.7 + ph[1]))
    rubble(m, r, 8, .9, 2.2); return m

def pier(seed):
    """A bridge's pier in the water, a stub of the arch still on it."""
    r = np.random.default_rng(seed); m = Mesh(); h = r.uniform(4.2, 5.2)
    for a, b in (((-1.3, -1.0), (1.3, -1.0)), ((1.3, -1.0), (1.3, 1.0)), ((1.3, 1.0), (-1.3, 1.0)), ((-1.3, 1.0), (-1.3, -1.0))):
        ph = r.uniform(0, 6); wall(m, r, straight(a, b), 12, .52, .55, lambda s, ph=ph: h + .4 * math.sin(2 * s + ph))
    block(m, (0, h - .5, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), 2.4, .3, 1.8, .4, "t", KIND_CORE)
    for i in range(3): block(m, (1.55 + i * .5, h - .55 + i * .20, r.normal(0, .08)), (0, 0, 1), unit(np.array((-.35 - .1 * i, 1, 0))), unit(np.array((1, .35 + .1 * i, 0))), 1.9 - .25 * i, .5, .55, r.uniform())
    return m

def cairn(seed):
    r = np.random.default_rng(seed); m = Mesh(); y, w = -.6, 2.3
    while w > .45:
        h = r.uniform(.30, .52); a = r.uniform(0, 1.57)
        for k in range(4 if w > 1.2 else 1):
            q = a + k * math.pi / 2; o = np.array([math.cos(q), 0, math.sin(q)]); t = np.array([-o[2], 0, o[0]]); d = w * .5 if w > 1.2 else w
            c = o * w * .27 if w > 1.2 else np.zeros(3)
            block(m, c + (0, y + h / 2, 0), t, unit(np.array((r.normal(0, .04), 1, r.normal(0, .04)))), o, d * r.uniform(1.0, 1.12), h, d * r.uniform(1.0, 1.12), r.uniform())
        y += h * .97; w *= r.uniform(.86, .93)
    rubble(m, r, 9, 1.2, 2.4, (.3, .7)); return m

def steading(seed):
    """What is left of a farmhouse: low walls, one gable."""
    r = np.random.default_rng(seed); m = Mesh(); a, b = 3.6, 2.4; p = r.uniform(0, 6, 4)
    low = lambda k: (lambda s: 1.1 + .5 * math.sin(s * 1.3 + p[k]) + .3 * math.sin(s * 3.1 + p[k]))
    wall(m, r, straight((-a, -b), (a, -b)), 9, .42, .6, low(0), [(2.8, 4.2, -.1, 9)]); wall(m, r, straight((a, b), (-a, b)), 9, .42, .6, low(1))
    wall(m, r, straight((-a, b), (-a, -b)), 12, .42, .6, low(2)); wall(m, r, straight((a, -b), (a, b)), 14, .42, .7, lambda s: 4.4 - 1.25 * abs(s - b) - .2 * math.sin(s * 4), [(2.0, 2.9, 1.3, 2.4)])
    rubble(m, r, 14, .6, 4.2, (.3, .7)); return m

def renamed(src, **names): return {f"{new} {i + 1}": src[o] for new, olds in names.items() for i, o in enumerate(olds)}

os.makedirs(M.plan, exist_ok=True)
tr, rk, ug = load("Citadel Trees"), load("Citadel Rocks"), load("Citadel Undergrowth")
con = [tr[f"Conifer {i}"] for i in range(1, 6)]
stone = {k: v for k, v in rk.items() if not k.startswith("Butte")}
stone = renamed(stone, Boulder=[f"Boulder 0{i}" for i in range(1, 8)], Cliff=[f"Cliff {i:02d}" for i in range(1, 11)], Crag=[f"Crag 0{i}" for i in range(1, 8)])
shrubs = {f"Shrub {i}": (tr | ug)[f"Dry shrub {i}"] for i in range(1, 5)}
if KEY == "highfold":
    t = {f"Fir {i + 1}": c for i, c in enumerate(con)}
    t |= {f"Larch {i + 1}": move_leaves(c, .5, .5, .86) for i, c in enumerate(con)}
    t |= {f"Maple {i + 1}": broad(*q) for i, q in enumerate(((11, 7.0, 2.7, 6, 13), (12, 6.0, 2.5, 5, 13), (13, 7.8, 2.6, 6, 14), (14, 5.2, 2.3, 5, 12)))}
    export("Harvest Rocks", stone, True); export("Harvest Trees", t | shrubs, True)
    export("Harvest Undergrowth", renamed(ug, **{"Golden grass": [f"Dry grass {i}" for i in (1, 2, 3)], "Bilberry": [f"Bilberry {i}" for i in (1, 2, 3)]}), False)
    export("Harvest Works", {"Cairn 1": cairn(3), "Cairn 2": cairn(9), "Beacon 1": tower(21, 3.4, 9.5, 2.6), "Steading 1": steading(5), "Steading 2": steading(8)}, False, True)
else:
    t = {f"Willow {i + 1}": willow(*q) for i, q in enumerate(((1, 7.2, 3.3), (2, 6.4, 3.0), (3, 8.0, 3.5)))}
    t |= {f"Alder {i + 1}": broad(*q) for i, q in enumerate(((31, 7.6, 2.3, 6, 12), (32, 6.4, 2.1, 5, 12), (33, 8.4, 2.3, 6, 13)))}
    export("Fen Rocks", stone, True); export("Fen Trees", t | shrubs, True)
    export("Fen Undergrowth", renamed(ug, **{"Meadow grass": [f"Forest grass {i}" for i in (1, 2, 3)], "Reed": ["Reed 1", "Reed 2"], "Fern": [f"Fern {i}" for i in (1, 2, 3)]}), False)
    export("Fen Works", {"Watchtower 1": tower(41, 3.0, 9.0, 3.2), "Watchtower 2": tower(42, 3.1, 7.4, 1.8), "Watchtower 3": tower(43, 2.9, 10.2, 4.4), "Stump 1": tower(44, 1.9, 3.4, 1.0, .6), "Stump 2": tower(45, 1.8, 4.6, 1.4, .6),
        "Keep 1": keep(50), "Curtain 1": curtain(61), "Curtain 2": curtain(62), "Curtain 3": curtain(63), "Pier 1": pier(71), "Pier 2": pier(72)}, False, True)
with open(M.plan + "/kit.csv", "w", newline="") as f:
    w = csv.writer(f, lineterminator="\n"); w.writerow("mesh,kind,minx,miny,minz,maxx,maxy,maxz,triangles".split(",")); w.writerows(rows)
print("KIT", KEY, len(rows), "meshes", {r[0]: r[8] for r in rows if r[1] < 0 or r[0].endswith(" 1")})
