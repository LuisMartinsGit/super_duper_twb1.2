"""mesh.py: Parts in a pose, as a Blender object, and the test for parts that touch."""
import math
import bpy, bmesh
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from .shapes import CH, px


def posed(P, D):
    """A Part's corners in a pose. D: bone name -> matrix from the rest pose to this one."""
    if P.weights is None: M = D[P.bone]; return [M @ v for v in P.v]
    return [sum(((D[b] @ v) * w for b, w in ws.items()), Vector((0, 0, 0))) for v, ws in zip(P.v, P.weights)]


def tris(parts): return sum(len(f) - 2 for p in parts for f in p.f)


def still(bones):
    """The rest pose: nothing is moved."""
    return {b: Matrix() for b in bones}


def fk(bones, turns, move=(0, 0, 0)):
    """A pose from turns: {bone: matrix that turns it about its own start}, in the axes of the rest pose. Children follow, move shifts everything."""
    D = {}
    def of(b):
        if b not in D: p, h, _ = bones[b]; M = of(p) if p else Matrix.Translation(Vector(move)); D[b] = M @ Matrix.Translation(Vector(h)) @ turns[b].to_4x4() @ Matrix.Translation(-Vector(h)) if b in turns else M.copy()
        return D[b]
    [of(b) for b in bones]; return D


def turned(bones, D, bone, R):
    """Gives a bone this turn against the world, about its own start, in pose D. What hangs on it goes along. Parents have to stand first in bones."""
    q = Vector(bones[bone][1]); k = Matrix.Translation(D[bone] @ q) @ R.to_4x4() @ Matrix.Translation(-q) @ D[bone].inverted(); kids = {bone}
    for n, (p, _, _) in bones.items(): kids |= {n} if p in kids else set()
    D.update({n: k @ D[n] for n in kids}); return D


def reach(bones, D, upper, lower, target, bend):
    """Bends a leg or an arm in pose D so that the end of `lower` stands on target; the knee or elbow points toward `bend`. Changes D, children included."""
    h, k, e = Vector(bones[upper][1]), Vector(bones[lower][1]), Vector(bones[lower][2]); a, b = (k - h).length, (e - k).length; H = D[upper] @ h; d = Vector(target) - H; l = min(max(d.length, abs(a - b) + 1e-4), a + b - 1e-4); d.normalize()
    x = (a * a - b * b + l * l) / (2 * l); side = Vector(bend) - d * Vector(bend).dot(d); K = H + d * x + side.normalized() * math.sqrt(max(a * a - x * x, 0)); E = H + d * l; old = {n: D[n].copy() for n in bones}
    def aim(M, p, q, P, Q): return Matrix.Translation(P) @ ((M.to_3x3() @ (q - p)).rotation_difference(Q - P).to_matrix() @ M.to_3x3()).to_4x4() @ Matrix.Translation(-p)
    D[upper] = aim(D[upper], h, k, H, K); D[lower] = aim(D[lower], k, e, K, E); done = [upper, lower]
    for n, (p, _, _) in bones.items():                        # hand and foot stay turned as they were, fingers and toes go along with them
        if p in done and n not in done: q = Vector(bones[n][1]); D[n] = Matrix.Translation(D[p] @ q) @ old[n].to_3x3().to_4x4() @ Matrix.Translation(-q) if p == lower else D[p] @ old[p].inverted() @ old[n]; done.append(n)
    return D


def hold(bones, D, side, grip, place, line, bend):
    """Brings a closed hand to `place` so that the shaft in it runs along `line`. grip: Body.grip[side]. Of all turns about the shaft it takes the one that
    bends the wrist least. The elbow points toward `bend`."""
    H, F, U = f"hand_{side}", f"forearm_{side}", f"upperarm_{side}"; g, ax = Vector(grip[0]), Vector(grip[1]); w = Vector(bones[H][1]); own = (Vector(bones[H][2]) - w).normalized(); line = Vector(line).normalized(); base = ax.rotation_difference(line).to_matrix(); best = None
    for k in range(48):
        R = Matrix.Rotation(k / 48 * math.tau, 3, line) @ base; T = Vector(place) - R @ (g - w); E = turned(bones, {n: m.copy() for n, m in D.items()}, H, R); reach(bones, E, U, F, T, bend); a = E[F].to_3x3() @ (w - Vector(bones[F][1])); c = (R @ own).angle(a)
        if (E[F] @ w - T).length < .01 and (best is None or c < best[0]): best = (c, E)
    if best is None: raise ValueError(f"the {side} arm does not reach {tuple(round(q, 2) for q in place)}")
    D.update(best[1]); return math.degrees(best[0])


def freeze(parts, D):
    """The Parts as they stand in a pose, for the concepts of phase 1."""
    for p in parts: p.v = posed(p, D); p.weights = None
    return parts


def build(parts, D, mats, slot, name="Hero", size=2048):
    """One Blender object. slot(part) or slot(part, chart id) gives the name of its material in mats."""
    V, F, UV, MI, SH = [], [], [], [], []; names = list(mats); per = slot.__code__.co_argcount == 2
    for p in parts:
        b = len(V); V += posed(p, D)
        for f, u, c in zip(p.f, p.uv, p.ch):
            F.append([b + i for i in f]); MI.append(names.index(slot(p, c) if per else slot(p))); SH.append(p.smooth > 1); ch = CH[c]
            UV += [(q[0] / size, 1 - q[1] / size) for q in (px(ch, *a) for a in u)] if "x" in ch else [(0, 0)] * len(f)
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in V], [], F)
    for m in mats.values(): me.materials.append(m)
    me.polygons.foreach_set("material_index", MI); me.polygons.foreach_set("use_smooth", SH)
    uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [x for q in UV for x in q]); me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    me.set_sharp_from_angle(angle=math.radians(34))
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob


def tree(parts, D):
    V, F, O = [], [], []
    for p in parts:
        b = len(V); V += posed(p, D); F += [[b + i for i in f] for f in p.f]; O += [p.name] * len(p.f)
    return BVHTree.FromPolygons(V, F), O


def touching(A, B, D, E=None):
    """Which parts of A (in pose D) cut into which parts of B (in pose E, or D). {(name, name): faces}, worst first."""
    a, an = tree(A, D); b, bn = tree(B, E or D); hit = {}
    for i, j in a.overlap(b): k = (an[i], bn[j]); hit[k] = hit.get(k, 0) + 1
    return dict(sorted(hit.items(), key=lambda q: -q[1]))
