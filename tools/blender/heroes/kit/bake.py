"""bake.py: lays the charts on one sheet and measures what the painter has to know at every texel:
where it is, which way it faces, which piece it belongs to, how shaded it is, and how much of the hero's own glow reaches it."""
import copy, math, pickle, time
import bpy, bmesh, cv2
import numpy as np
from . import mesh, stage
from .brush import F, I, LIB
from .shapes import CH, pack


def _split(p):
    """Cloth wears one paint on both sides. What the painter sees is its outside: the inside only throws shade."""
    if p.hem is None: return p, None
    out = set(p.ch[:p.hem]); mine = [i < p.hem or c not in out for i, c in enumerate(p.ch)]; q = []
    for side in (True, False): r = copy.copy(p); r.f, r.uv, r.ch = [[x for x, m in zip(l, mine) if m == side] for l in (p.f, p.uv, p.ch)]; q.append(r)
    q[1].rep = False; return q[0], q[1] if q[1].f else None


def bake(hero, size=2048, samples=48):
    t0 = time.time(); out = hero.atlas; out.mkdir(parents=True, exist_ok=True); half = size // 2
    parts = hero.parts(); BN = hero.bones(); D = hero.pose(BN, "bake")
    s, fill = pack(size, used={c for p in parts for c in p.ch})
    for c in CH:                                              # a chart nobody wears any more: a crumb in the corner
        if "x" not in c: c.update(x=0, y=0, s=s, rot=False, w=1e-3, h=1e-3)
    stage.reset(); stage.setup(samples, denoise=False); m = stage.clay("m", .8); one = lambda p: "m"
    reps, rest = [], [p for p in parts if not p.rep]          # painted once, and copies that wear the same paint
    for p in parts:
        if p.rep: a, b = _split(p); reps.append(a); rest += [b] if b else []
    ob, oc = mesh.build(reps, D, {"m": m}, one, "target", size), mesh.build(rest, D, {"m": m}, one, "others", size) if rest else None
    me = ob.data; me.calc_loop_triangles(); n = len(me.loop_triangles); chart_of = np.array([c for p in reps for c in p.ch], np.int32)
    li, pi = np.empty(n * 3, np.int32), np.empty(n, np.int32); me.loop_triangles.foreach_get("loops", li); me.loop_triangles.foreach_get("polygon_index", pi)
    vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi)
    co, cn, uv = np.empty(len(me.vertices) * 3, np.float32), np.empty(len(me.loops) * 3, np.float32), np.empty(len(me.loops) * 2, np.float32)
    me.vertices.foreach_get("co", co); me.corner_normals.foreach_get("vector", cn); me.uv_layers[0].data.foreach_get("uv", uv); co, cn, uv = co.reshape(-1, 3), cn.reshape(-1, 3), uv.reshape(-1, 2)
    uvp = np.stack([uv[:, 0] * size, (1 - uv[:, 1]) * size], 1).astype(np.float32); P, N, ID = np.zeros((size, size, 3), np.float32), np.zeros((size, size, 3), np.float32), np.full((size, size), -1, np.int32)
    tu, tp, tn, ti = uvp[li].copy(), co[vi[li]].copy(), cn[li].copy(), chart_of[pi].copy(); LIB.raster(n, F(tu), F(tp), F(tn), I(ti), size, F(P), F(N), I(ID)); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6)

    # sharp edges, as lines on the sheet, on both sides: + for an outer corner, - for an inner one
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); ul = bm.loops.layers.uv.active; seg, sid, sgn = [], [], []
    for e in bm.edges:
        if len(e.link_faces) != 2: continue
        a, b = e.link_faces; ang = a.normal.angle(b.normal, 0)
        if ang < math.radians(24): continue
        outer = (b.calc_center_median() - a.calc_center_median()).dot(a.normal) < 0
        for f in (a, b):
            q = next(([u0.x * size, (1 - u0.y) * size, u1.x * size, (1 - u1.y) * size] for lp in f.loops if lp.edge == e for u0, u1 in [(lp[ul].uv, lp.link_loop_next[ul].uv)]), None)
            if q: seg.append(q); sid.append(chart_of[f.index]); sgn.append((1 if outer else -1) * min(1, ang / math.radians(75)))
    bm.free()

    # shade between the pieces, the ground included
    nt = m.node_tree; tx = nt.nodes.new("ShaderNodeTexImage"); nt.nodes.active = tx
    def onto(name, o): im = bpy.data.images.new(name, half, half, float_buffer=True); im.colorspace_settings.name = "Non-Color"; tx.image = im; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; return im
    def pixels(im): a = np.array(im.pixels[:], np.float32).reshape(half, half, 4)[::-1, :, 0]; return cv2.resize(cv2.GaussianBlur(a, (0, 0), 1.2), (size, size), interpolation=cv2.INTER_LINEAR)
    stage.world(1); bpy.context.scene.world.light_settings.distance = .75
    bpy.ops.mesh.primitive_plane_add(size=20); bpy.context.object.data.materials.append(stage.clay("g", .5)); im = onto("ao", ob); bpy.ops.object.bake(type="AO", margin=3); ao = pixels(im)

    # the light its own glow throws on the pieces round it, with real shadows
    lamp = np.zeros((size, size), np.float32); lamps = hero.lamps(D)
    if lamps:
        for o in (ob, oc):
            if o: bpy.data.objects.remove(o)
        gone = tuple(hero.LAMP_PARTS); keep = lambda ps: [p for p in ps if not p.name.startswith(gone)]
        ob = mesh.build(keep(reps), D, {"m": m}, one, "target2", size); oc = mesh.build(keep(rest), D, {"m": m}, one, "others2", size) if keep(rest) else None; stage.world(0)
        for at, energy, soft in lamps: ld = bpy.data.lights.new("gl", "POINT"); ld.energy = energy; ld.shadow_soft_size = soft; lo = bpy.data.objects.new("gl", ld); lo.location = at; bpy.context.scene.collection.objects.link(lo)
        im = onto("gl", ob); bpy.context.scene.cycles.samples = 24; bpy.ops.object.bake(type="DIFFUSE", pass_filter={"DIRECT"}, margin=3); lamp = pixels(im)

    zr = {p.name: (min(z), max(z)) for p in reps for z in [[v.z for v in mesh.posed(p, D)]]}
    np.savez(out / "geo.npz", P=P, N=N, ID=ID, AO=ao, LAMP=lamp, seg=np.array(seg, np.float32), sid=np.array(sid, np.int32), sgn=np.array(sgn, np.float32))
    pickle.dump(dict(charts=CH, zr=zr, s=s, fill=fill, size=size, tris=mesh.tris(parts), parts=len(parts), bones=len(BN)), open(out / "charts.pkl", "wb"))
    print(f"sheet {size}: {round(s)} texels a metre, {fill:.0%} filled, {len(CH)} charts, {len(parts)} parts, {mesh.tris(parts)} triangles, {time.time() - t0:.0f} s"); return dict(texels=round(s), fill=round(fill, 3))
