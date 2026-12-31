"""export.py: the files Unity needs. One FBX with a skeleton, the full and the light model and the clips, and a check that reads it back.

The data in the file stands Y up and faces +Z, so no node carries a rotation and Unity must not turn anything (bakeAxisConversion off).
Every rigid piece hangs on one bone, cloth on up to four. The light model wears the same sheet: shapes.LOD = 1 builds it on the same charts.
"""
import math, re, time
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Vector
from . import mesh, shapes
from .shapes import CH, px

UP = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))               # Blender (Z up, facing -Y) to Unity (Y up, facing +Z)


def base(n): return re.sub(r"(_\d+|_R|_L)+$", "", n)


def light(hero):
    """The light model: fewer sides on everything, the thinnest pieces left out (hero.DROP), the same charts."""
    full = {c["name"]: c for c in hero.charts()}; assert len(full) == len(hero.charts()), "two charts have the same name"; shapes.LOD = 1
    try: parts = [p for p in hero.parts() if base(p.name) not in hero.DROP]
    finally: shapes.LOD = 0
    charts = list(CH)
    for c in charts: q = full.get(c["name"]); c.update({k: q[k] for k in ("x", "y", "s", "rot")} if q else {})
    lost = sorted({charts[c]["name"] for p in parts for c in p.ch if "x" not in charts[c]}); assert not lost, f"the light model has charts the full one lacks: {lost[:5]}"
    return parts, charts


def _skin(col, arm, parts, charts, name, mat, soft, size):
    V, F, UV, W, SM = [], [], [], [], []
    for p in parts:
        b = len(V); V += [tuple(UP @ Vector(v)) for v in p.v]; W += [{p.bone: 1.0}] * len(p.v) if p.weights is None else [{k: w for k, w in q.items() if w > 1e-4} for q in p.weights]
        for f, u, c in zip(p.f, p.uv, p.ch): F.append([b + i for i in f]); UV.append([(q[0] / size, 1 - q[1] / size) for q in (px(charts[c], *a) for a in u)]); SM.append((p.smooth, p.round))
    me = bpy.data.meshes.new(name); me.from_pydata(V, [], F); uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [x for f in UV for q in f for x in q]); me.polygons.foreach_set("use_smooth", [s > 1 for s, _ in SM]); me.materials.append(mat)
    a = me.attributes.new("rd", "INT", "FACE"); a.data.foreach_set("value", [int(r) for _, r in SM]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); rd = bm.faces.layers.int["rd"]
    for e in bm.edges:
        if len(e.link_faces) == 2: q = e.link_faces; e.smooth = q[0].normal.angle(q[1].normal, 0) < math.radians(soft if q[0][rd] and q[1][rd] else 34)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method="BEAUTY", ngon_method="BEAUTY"); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() < 1e-9], context="FACES_ONLY"); bm.to_mesh(me); bm.free(); me.attributes.remove(me.attributes["rd"]); me.update()
    ob = bpy.data.objects.new(name, me); col.objects.link(ob); ob.parent = arm; ob.matrix_parent_inverse = Matrix(); G = {}
    for i, q in enumerate(W):
        for b, w in q.items(): G.setdefault((b, round(w, 4)), []).append(i)
    for b in arm.data.bones:
        if b.parent and b.use_deform: ob.vertex_groups.new(name=b.name)
    for (b, w), ids in G.items(): (ob.vertex_groups.get(b) or ob.vertex_groups.new(name=b)).add(ids, w, "REPLACE")
    m = ob.modifiers.new("Armature", "ARMATURE"); m.object = arm; print(f"{name}: {len(me.polygons)} triangles, {len(me.vertices)} corners"); return len(me.polygons)


def fbx(hero, folder, still=False):
    """Writes <name>.fbx, without clips if it should stand still. hero.clips() gives {name: {"frames": [pose, ...], "loop": bool}}, 30 pictures a second, a pose being {bone: matrix from rest}."""
    t0 = time.time(); size = hero.sheet_size; folder.mkdir(parents=True, exist_ok=True); path = folder / f"{hero.name}.fbx"; P0 = hero.parts(); C0 = hero.charts(); P1, C1 = light(hero); BN = hero.bones(); clips = {} if still else hero.clips()
    import addon_utils; bpy.ops.wm.read_factory_settings(use_empty=True); addon_utils.enable("io_scene_fbx"); sc = bpy.context.scene; sc.render.fps = 30; sc.unit_settings.system = "METRIC"; sc.unit_settings.scale_length = 1
    col = bpy.data.collections.new(hero.name); sc.collection.children.link(col); ad = bpy.data.armatures.new(hero.name); arm = bpy.data.objects.new(hero.name, ad); col.objects.link(arm); arm.matrix_world = UP.to_4x4().inverted(); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT"); axes = hero.axes()
    for n, (p, h, t) in BN.items():
        e = ad.edit_bones.new(n); e.head, e.tail = UP @ Vector(h), UP @ Vector(t if p else Vector(h) + Vector((0, 0, .3))); e.parent = ad.edit_bones[p] if p else None; e.use_connect = False; y = (e.tail - e.head).normalized(); x = UP @ Vector(axes.get(n, (1, 0, 0))); x = x - y * x.dot(y)      # the root points up, so it carries no rotation
        e.align_roll(x.normalized().cross(y) if x.length > 1e-4 else Vector((0, 0, 1))); e.use_deform = not n.startswith(("socket", "foot"))
    bpy.ops.object.mode_set(mode="OBJECT"); rest = {b.name: b.matrix_local.copy() for b in ad.bones}; mat = bpy.data.materials.new(f"{hero.name}_Body"); tri = [_skin(col, arm, P0, C0, f"{hero.name}_LOD0", mat, 34, size), _skin(col, arm, P1, C1, f"{hero.name}_LOD1", mat, 64, size)]
    for q in hero.export_extras(): col.objects.link(q) if q.name not in col.objects else None; q.parent = arm; q.matrix_parent_inverse = Matrix()
    if clips: arm.animation_data_create()
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    R4 = UP.to_4x4(); RI = R4.inverted()
    for name, clip in clips.items():
        act = bpy.data.actions.new(name); act.use_fake_user = True; arm.animation_data.action = act; last = {}
        for f, D in enumerate(clip["frames"]):
            W = {}
            for b in ad.bones:
                n = b.name; pb = arm.pose.bones[n]; par = pb.parent; M = R4 @ D[n] @ RI @ rest[n] if n in D else W[par.name] @ rest[par.name].inverted() @ rest[n]; W[n] = M
                L = (rest[par.name].inverted() @ rest[n]).inverted() @ (W[par.name].inverted() @ M) if par else rest[n].inverted() @ M; q = L.to_quaternion()
                if n in last and last[n].dot(q) < 0: q.negate()
                last[n] = q.copy(); pb.rotation_quaternion = q; pb.location = L.translation; pb.keyframe_insert("rotation_quaternion", frame=f)
                if L.translation.length > 1e-5 or n in clip.get("moves", ()): pb.keyframe_insert("location", frame=f)
    if clips: arm.animation_data.action = None
    for pb in arm.pose.bones: pb.matrix_basis = Matrix()
    bpy.context.view_layer.update(); sc.frame_start, sc.frame_end = 0, max([len(c["frames"]) for c in clips.values()] or [1]); bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in col.objects]; bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, axis_forward="-Z", axis_up="Y", apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False, use_mesh_modifiers=False, mesh_smooth_type="OFF", add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X", use_armature_deform_only=False, bake_anim=bool(clips), bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0, path_mode="STRIP", embed_textures=False, use_custom_props=False)
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / f"{hero.name}.blend")); print(f"{path} {path.stat().st_size / 1e6:.1f} MB, {len(clips)} clips, {time.time() - t0:.0f} s"); return dict(path=path, full=tri[0], light=tri[1], bones=len(BN), clips=clips)


def read_back(hero, made):
    """R7. Reads the FBX into an empty scene: worst distance (mm) of any corner at rest and in every clip, and nodes that carry a scale or a turn."""
    import addon_utils; bpy.ops.wm.read_factory_settings(use_empty=True); addon_utils.enable("io_scene_fbx"); from io_scene_fbx import parse_fbx
    root, _ = parse_fbx.parse(str(made["path"])); find = lambda e, n: [c for c in e.elems if c.id == n]; odd = []; ob = find(root, b"Objects")[0]; first = [n for n, (p, _, _) in hero.bones().items() if not p]
    for m in find(ob, b"Model"):
        n = m.props[1].split(b"\x00")[0].decode(); P = {p.props[0].decode(): list(p.props[4:]) for p in find(m, b"Properties70")[0].elems}
        if max(abs(x - 1) for x in P.get("Lcl Scaling", [1])) > 1e-4: odd.append(f"{n} scaled")
        if (m.props[2] != b"LimbNode" or n in first) and max(abs(x) for x in P.get("Lcl Rotation", [0])) > .01: odd.append(f"{n} turned")
    bpy.ops.import_scene.fbx(filepath=str(made["path"]), use_anim=True, ignore_leaf_bones=False, automatic_bone_orientation=False); rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); L0 = next(o for o in bpy.data.objects if o.name.endswith("_LOD0")); up = np.array(UP); parts = hero.parts(); V = np.concatenate([np.array([tuple(v) for v in p.v]) for p in parts]) @ up.T
    def world(): e = L0.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.data; co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); return (np.c_[co.reshape(-1, 3), np.ones(len(me.vertices))] @ np.array(e.matrix_world).T)[:, :3] @ up.T
    rig.data.pose_position = "REST"; bpy.context.view_layer.update(); out = {"rest": round(float(np.linalg.norm(world() - V, axis=1).max()) * 1000, 3)}; rig.data.pose_position = "POSE"
    for name, clip in made["clips"].items():
        act = next((a for a in bpy.data.actions if re.search(rf"\b{re.escape(name)}\b", a.name.replace("|", " "))), None)
        if act is None: out[name] = None; continue
        rig.animation_data.action = act
        if getattr(act, "slots", None) and rig.animation_data.action_slot is None: rig.animation_data.action_slot = act.slots[0]
        f0 = int(act.frame_range[0]); worst = 0
        for i in range(0, len(clip["frames"]), 7): bpy.context.scene.frame_set(f0 + i); bpy.context.view_layer.update(); T = np.concatenate([np.array([tuple(v) for v in mesh.posed(p, clip["frames"][i])]) for p in parts]) @ up.T; worst = max(worst, float(np.linalg.norm(world() - T, axis=1).max()))
        out[name] = round(worst * 1000, 3)
    return out, odd
