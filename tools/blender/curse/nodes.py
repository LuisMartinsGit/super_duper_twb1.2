"""nodes.py - resource nodes the curse has taken (Blender 5.1, no window):

    blender -b --factory-startup --python nodes.py -- <out folder> <Savannah|Forest|Citadel|Volcano> [web] [A B C D]

For each node of that land (tools/blender/resource_nodes) one that was it: its own body recut into facets that remember
their colour, crystal breaking out the way its kind breaks, and over it, held in claws, a heart. Same place, same turn.

Without "web": what the game takes. "Cursed <Land> <Kind>.fbx" with the versions as "Cursed <Land> <Kind> A".."D", the
one heart they all share in "Cursed Heart.fbx", and in cursed_nodes.csv beside this file where each keeps its heart and
the box it has to arrive in. README.md says the rest."""
import csv, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import bpy, bmesh
from crystal import *

ART = os.path.join(HERE, "..", "..", "..", "Assets", "GameData", "TechTree", "ResourceNodes", "Art")


def read(land, kind):
    """Every version of a node: corners and normals in Unity's space, where they lie on the texture, and the texture."""
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f"{ART}/{land} {kind}.fbx"); out = {}
    img = bpy.data.images.load(f"{ART}/Textures/{land}/{kind}.jpg"); w, h = img.size; px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)[..., :3]
    for o in bpy.data.objects:
        if o.type != "MESH": continue
        me = o.data; me.calc_loop_triangles(); L = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get("loops", L); vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi)
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); nr = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get("vector", nr); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].uv.foreach_get("vector", uv)
        m = np.array([-1, 1, 1]); out[o.name.split(".")[0]] = (co.reshape(-1, 3)[vi[L]] * m, nr.reshape(-1, 3)[L] * m, uv.reshape(-1, 2)[L])
    return out, px


def recut(P, solid, want, merge):
    """The body again, in few flat facets. solid: closed first, as rock is; else as it is, as leaves are."""
    me = bpy.data.meshes.new("body"); V_, inv = np.unique(np.round(P, 4), axis=0, return_inverse=True); F = inv.reshape(-1, 3); F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]
    me.from_pydata([tuple(v) for v in V_], [], [tuple(int(x) for x in f) for f in F]); me.validate(); o = bpy.data.objects.new("body", me); bpy.context.scene.collection.objects.link(o)
    if solid: r = o.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = .085
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); n = len(ev.data.polygons) * (2 if solid else 1)
    d = o.modifiers.new("d", "DECIMATE"); d.ratio = min(1, want / max(n, 1)); d.use_collapse_triangulate = True
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); bm = bmesh.new(); bm.from_mesh(ev.data)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(merge), verts=bm.verts, edges=bm.edges); bm.normal_update()
    out = [[np.array(v.co) for v in f.verts] for f in bm.faces if f.calc_area() > 4e-4]; bm.free(); bpy.data.objects.remove(o); return out


def cursed(name, kind, P, N, UV, px, seed):
    p = Piece("Body", seed); q = p.q; T = P.reshape(-1, 3, 3); top = float(P[:, 1].max()); tree = BVHTree.FromPolygons([tuple(v) for v in P], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(T))])
    mid = UV.reshape(-1, 3, 2).mean(1); h, w = px.shape[:2]; paint = px[np.clip((mid[:, 1] % 1 * h).astype(int), 0, h - 1), np.clip((mid[:, 0] % 1 * w).astype(int), 0, w - 1)]
    fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); area = np.linalg.norm(fn, axis=1) / 2; fn /= 2 * area[:, None] + 1e-12
    if (fn * N.reshape(-1, 3, 3).mean(1)).sum() < 0: fn = -fn
    # Where the heart hangs: over the lowest place near the middle, so nothing stands in it.
    best = None
    for r in np.linspace(0, .85, 6):
        for a in np.linspace(0, TAU, 12, endpoint=False):
            x, z = r * math.cos(a), r * math.sin(a); near = P[(P[:, 0] - x) ** 2 + (P[:, 2] - z) ** 2 < .42 ** 2]; y = float(near[:, 1].max()) if len(near) else 0; cost = max(y + .75, 2.0) + .45 * r
            if best is None or cost < best[0]: best = (cost, x, max(y + .75, 2.0) + .1, z, y)
    _, hx, hy, hz, floor = best; heart = A(hx, hy, hz)
    for f in recut(P, kind == "Iron", {"Iron": 620, "Supplies": 1500, "Veilstone": 1000}[kind], {"Iron": 13, "Supplies": 8, "Veilstone": 9}[kind]):
        c = sum(f) / len(f)
        if c[1] < -.12: continue
        hit = tree.find_nearest(V(c)); k = hit[2]; n = unit(sum((np.cross(f[i] - c, f[(i + 1) % len(f)] - c) for i in range(len(f))), A(0, 0, 0)))
        if n @ fn[k] < 0 and kind != "Iron": f = f[::-1]
        elif kind == "Iron" and n @ fn[k] < -.4: f = f[::-1]
        p.pieces += 1; far = math.hypot(c[0] - hx, c[2] - hz) / 2.6 + .25 * abs(c[1] - floor) / max(top, 1)
        p.facet(f, [min(.8, .15 + .6 * max(0, v[1]) / max(top, .5)) for v in f], q.uniform(0, .75), c - n * .06, min(.55, far * .6), was=pack(paint[k]))
    body = len(p.tris)
    # What breaks out of it.
    score = area * np.clip(fn[:, 1] * .8 + .6, 0, 1) * (T[:, :, 1].mean(1) > .12) * (T[:, :, 1].mean(1) < .8 * top + .1); score /= score.sum(); at = []
    def spots(n, apart, clear=.55):
        got = []
        for _ in range(900):
            if len(got) >= n: break
            k = q.choice(len(T), p=score); c = T[k].mean(0)
            if any(np.linalg.norm(c - o) < apart for o in at) or math.hypot(c[0] - hx, c[2] - hz) < clear or math.hypot(c[0], c[2]) > 1.75: continue
            at.append(c); got.append((c, fn[k]))
        return got
    if kind == "Iron":
        # Rock is split: few great spires, straight, out of the cracks they opened.
        for i, (c, n) in enumerate(spots(4, 1.0)): out = unit(A(c[0], 0, c[2]) + A(1e-3, 0, 0)); p.druse(c - n * .15, unit(n * .35 + out * .35 + A(0, 1.0, 0)), q.uniform(1.75, 2.35) * (1 - .14 * i), .50, 4, .45 + .06 * i, .45, .2)
        for c, n in spots(5, .6): p.druse(c, n, q.uniform(.5, .8), .22, 3, .7, .6, .4)
    elif kind == "Supplies":
        # What lived is run through: thorns out of it on every side, bending up.
        for i, (c, n) in enumerate(spots(8, .62)): out = unit(A(c[0], 0, c[2]) + A(1e-3, 0, 0)); p.claw(A(c[0], max(0, c[1] - .35), c[2]), unit(out * .9 + A(0, .8, 0)), out * -.55 + A(0, 1.0, 0), q.uniform(1.15, 1.75), .27, .20, 5, 5, .4 + .04 * i, belly=.15)
        for c, n in spots(8, .5): p.druse(c - A(0, .1, 0), unit(n * .6 + A(0, .8, 0)), q.uniform(.45, .85), .19, 3, .65, .6, .4)
    else:
        # Crystal it was before: its own blades, taken; smaller ones crowd their feet.
        for c, n in spots(7, .65): out = unit(A(c[0], 0, c[2]) + A(1e-3, 0, 0)); p.druse(A(c[0], max(0, min(c[1], .5) - .1), c[2]), unit(out * .8 + A(0, 1, 0)), q.uniform(.75, 1.25), .27, 4, .5, .55, .2)
    # The claws that hold the heart.
    for i in range(4):
        a = TAU * i / 4 + .6; o = A(math.cos(a), 0, math.sin(a)); y0 = max(-.1, min(floor, hy - 1.5)) - .15; L = (hy + .42 - y0) * 1.12
        p.claw(A(hx, y0, hz) + o * .34, unit(o * .55 + A(0, 1, 0)), o * -1.25 + A(0, .8, 0), L * q.uniform(.92, 1.06), .26, .19, 6, 4, .55 + .05 * i, belly=.1)
    outer = Piece("tmp"); mark = p.of[body] if body < len(p.of) else 10 ** 9                       # the body's facets are open: only what grew is turned outward
    keep = [i for i in range(len(p.of)) if p.of[i] >= mark]
    for field in ("tris", "t", "tone", "edge", "root", "order", "was", "of"): setattr(outer, field, [getattr(p, field)[i] for i in keep])
    outward(outer)
    for j, i in enumerate(keep):
        for field in ("tris", "t", "edge"): getattr(p, field)[i] = getattr(outer, field)[j]
    # Facets of the body are pieces of their own; as neighbours they are one.
    of = p.of; p.of = [0 if i < body else k for i, k in enumerate(of)]; soften(p, 14, 44); p.of = of
    H = Piece("Heart", 61); H.loft([(0, -.42, 0), (0, -.10, 0), (0, .12, 0), (0, .50, 0)], [0, .40, .37, 0], 6, heart=True, jag=.03)
    for k in range(5): a = TAU * k / 5; o = A(math.cos(a), 0, math.sin(a)); H.loft([o * .20 + A(0, -.40, 0), o * .30 + A(0, -.05, 0), o * .18 + A(0, .34, 0)], [0, (.11, .05), 0], 4, up=o, order=.5, jag=.05, ts=[0, .5, 1])
    outward(H); soften(H); light([p, H], {"Heart": [(np.eye(3), heart)]}, [(heart, 1.0)], 1.5, 20, ground=0, far=1.0)
    p.floor, p.top = floor, max(top, 1); return p, H, heart


PLAN = os.path.join(HERE, "cursed_nodes.csv"); HEAD = ["mesh", "min x", "min y", "min z", "max x", "max y", "max z", "triangles", "heart x", "heart y", "heart z", "floor", "top"]


def row(p, heart=(0, 0, 0), floor=0, top=0):
    T = np.array(p.tris).reshape(-1, 3); return [p.name] + ["%.3f" % v for v in (*T.min(0), *T.max(0))] + [len(p.tris)] + ["%.3f" % v for v in (*heart, floor, top)]


def keep(rows):
    """The list again, with these rows in place of the ones of the same names."""
    old = [r for r in csv.reader(open(PLAN)) if r and r[0] != "mesh"] if os.path.exists(PLAN) else []; new = {r[0] for r in rows}
    with open(PLAN, "w", newline="") as h: w = csv.writer(h); w.writerow(HEAD); w.writerows(sorted([r for r in old if r[0] not in new] + rows, key=lambda r: r[0]))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]; out, land = args[:2]; web = "web" in args; vers = [a for a in args[2:] if a in "ABCD"] or list("ABCD"); os.makedirs(out, exist_ok=True)
    if web: from web import part, b64
    elif len(vers) < 4: sys.exit("an FBX holds all four versions of its kind: leave the letters out")
    sheets = {v: {} for v in vers}; rows = []
    for ki, kind in enumerate(("Supplies", "Iron", "Veilstone")):
        nodes, px = read(land, kind)
        made = []
        for v in vers:
            name = f"{land} {kind} {v}"; P, N, UV = nodes[name]; p, H, heart = cursed(name, kind, P.astype(float), N, UV, px, 100 + 10 * ki + ord(v)); print(name, len(p.tris), "was", len(P) // 3, "heart", np.round(heart, 2), flush=True)
            if web:
                Q = P * [-1, 1, 1]; M = N * [-1, 1, 1]; s = float(np.abs(Q).max()); rows_ = np.concatenate([np.round(Q / s * 32767), np.round(M * 127), np.round((UV % 1.00001) * 65535)], 1).astype(np.int64); u, inv = np.unique(rows_, axis=0, return_inverse=True); I = inv.reshape(-1, 3)[:, ::-1].reshape(-1)
                sheets[v][kind] = dict(floor=p.floor, top=p.top, heart=[-float(heart[0]), float(heart[1]), float(heart[2])], parts=[part(p), part(H)], was=dict(s=s, pos=b64(u[:, :3].astype(np.int16)), nrm=b64(u[:, 3:6].astype(np.int8)), uv=b64(u[:, 6:].astype(np.uint16)), idx=b64(I.astype(np.uint16)), n=len(u)))
            else: p.name = f"Cursed {name}"; H.name = "Cursed Heart"; made.append(p); rows.append(row(p, heart, p.floor, p.top))
        if web:
            im = bpy.data.images.load(f"{ART}/Textures/{land}/{kind}.jpg", check_existing=True); im.scale(1024, 1024); im.file_format = "JPEG"; im.save(filepath=f"{out}/{land.lower()}_{kind.lower()}.jpg", quality=80)
        else: export(made, f"{out}/Cursed {land} {kind}.fbx")
    if web:
        for v in vers: json.dump(sheets[v], open(f"{out}/{land.lower()}_{v.lower()}.json", "w"), separators=(",", ":"))
    else: export([H], f"{out}/Cursed Heart.fbx"); keep(rows + [row(H)])
