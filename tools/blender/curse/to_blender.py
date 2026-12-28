"""to_blender.py - a creature as a Blender file: painted, ink round every crystal, a bone for every part, every motion an action.

    blender -b --factory-startup --python to_blender.py -- crystalling <folder with the paint> <out.blend> [picture.png]

The scripts' x right, y up, z ahead becomes Blender's x right, z up, y ahead. The bones have no parents: each carries the place of
its part in the creature, so that a part can also fly off or shrink away. Marks on an action: hit, step."""
import importlib, math, os, sys
import bpy
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from motion import MOVES, bake
from web_creatures import smooth
kind, paint, out, *shot = sys.argv[sys.argv.index("--") + 1:]; FPS, INK = 30, .0062

mod = importlib.import_module(kind); body = mod.build(); K = mod.SIZE; d = np.load(f"{paint}/{kind}_model.npz"); V, N, uv, T, tf, piece, part = (d[x] for x in ("V", "N", "uv", "T", "tf", "piece", "part")); swap = lambda a: np.asarray(a, float)[..., [0, 2, 1]]
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; scene.render.fps = FPS; home = bpy.data.collections.new(body.name); scene.collection.children.link(home)


def picture(name, what):
    im = bpy.data.images.load(os.path.abspath(f"{paint}/{kind}_{name}.png")); im.name = f"{body.name} {name}"; im.colorspace_settings.name = what; im.pack(); return im


def material(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; m.node_tree.nodes.clear(); t = m.node_tree; return m, t, lambda kind_, x, y, **k: _node(t, kind_, x, y, k)


def _node(t, kind_, x, y, k):
    n = t.nodes.new(kind_); n.location = (x, y)
    for a, b in k.items(): setattr(n, a, b)
    return n


crystal, t, node = material(body.name + " crystal"); a = node("ShaderNodeTexImage", -800, 200, image=picture("colour", "sRGB")); b = node("ShaderNodeTexImage", -800, -150, image=picture("mask", "Non-Color")); s = node("ShaderNodeSeparateColor", -500, -150); p = node("ShaderNodeBsdfPrincipled", 0, 0); o = node("ShaderNodeOutputMaterial", 320, 0); r = node("ShaderNodeMath", -250, -60, operation="MULTIPLY_ADD"); e = node("ShaderNodeMath", -250, -260, operation="MULTIPLY_ADD")
r.inputs[1].default_value, r.inputs[2].default_value = -.55, .85; e.inputs[1].default_value, e.inputs[2].default_value = 1.6, .10; L = t.links; L.new(a.outputs[0], p.inputs["Base Color"]); L.new(a.outputs[0], p.inputs["Emission Color"]); L.new(b.outputs[0], s.inputs[0]); L.new(s.outputs[1], r.inputs[0]); L.new(r.outputs[0], p.inputs["Roughness"]); L.new(s.outputs[0], e.inputs[0]); L.new(e.outputs[0], p.inputs["Emission Strength"]); L.new(p.outputs[0], o.inputs[0])
ink, t, node = material(body.name + " ink"); g, em, tr, mx, o = node("ShaderNodeNewGeometry", -400, 200), node("ShaderNodeEmission", -400, -50), node("ShaderNodeBsdfTransparent", -400, -200), node("ShaderNodeMixShader", -100, 0), node("ShaderNodeOutputMaterial", 150, 0); em.inputs[0].default_value = (.014, .018, .054, 1); L = t.links; L.new(g.outputs["Backfacing"], mx.inputs[0]); L.new(em.outputs[0], mx.inputs[1]); L.new(tr.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], o.inputs[0]); ink.use_backface_culling = True

# the bones
rig = bpy.data.objects.new(body.name, bpy.data.armatures.new(body.name)); home.objects.link(rig); bpy.context.view_layer.objects.active = rig; rig.show_in_front = True; bpy.ops.object.mode_set(mode="EDIT"); at = np.array([swap(q.at) * K for q in body.parts])
for q, h in zip(body.parts, at): bone = rig.data.edit_bones.new(q.name); bone.head, bone.tail = Vector(h), Vector(h + np.array([0, .10 * K, 0]))
bpy.ops.object.mode_set(mode="OBJECT")


def mesh(name, P, F, U, who, mat):
    m = bpy.data.meshes.new(name); m.from_pydata(P.tolist(), [], F.tolist()); m.materials.append(mat)
    if U is not None: m.uv_layers.new(name="Paint").data.foreach_set("uv", U[F.reshape(-1)].astype(np.float32).ravel())
    m.polygons.foreach_set("use_smooth", np.zeros(len(F), bool)); m.update(); ob = bpy.data.objects.new(name, m); home.objects.link(ob); ob.parent = rig; ob.modifiers.new("Bones", "ARMATURE").object = rig
    for i, q in enumerate(body.parts): ob.vertex_groups.new(name=q.name).add(np.nonzero(who == i)[0].tolist(), 1., "REPLACE")
    return ob


owner = np.zeros(len(V), int); owner[T.reshape(-1)] = np.repeat(part[piece[tf]], 3); skin = mesh(body.name + "_Crystal", swap(V) * K, T[:, ::-1], uv, owner, crystal)
O = swap(smooth(V, N, T, tf, piece)).reshape(-1, 3); W = swap(V)[T.reshape(-1)] * K + O * INK; line = mesh(body.name + "_Ink", W, np.arange(len(W)).reshape(-1, 3), None, owner[T.reshape(-1)], ink); line.visible_shadow = line.visible_diffuse = line.visible_glossy = line.visible_transmission = False                      # only the eye sees the ink: light goes through it

# the motions
rig.animation_data_create()
for q in rig.pose.bones: q.rotation_mode = "QUATERNION"
for name, m in bake(body, MOVES[kind]()).items():
    act = bpy.data.actions.new(f"{body.name}_{name.capitalize()}"); act.use_fake_user = True; rig.animation_data.action = act; J = m["joints"]; n = m["frames"]; loop = m["loop"]; f = np.arange(n + (1 if loop else 0), dtype=float); idx = np.arange(len(f)) % n; f += 1
    if "round" in MOVES[kind]()[name]: f = 1 + (f - 1) * (m["round"] * K / dict(crystalling=5.5, veilstinger=4., godsplinter=1.8)[kind] * FPS / n)                       # one round at the speed the unit walks in the game
    for i, q in enumerate(body.parts):
        x = J[idx, i]; place = swap(x[:, :3]) * K - at[i]; turn = np.stack([x[:, 6], -x[:, 3], -x[:, 5], -x[:, 4]], 1)
        for path, rows in (("location", place), ("rotation_quaternion", turn), ("scale", np.repeat(x[:, 7:8], 3, 1))):
            for c in range(rows.shape[1]): fc = act.fcurve_ensure_for_datablock(rig, f'pose.bones["{q.name}"].{path}', index=c); fc.keyframe_points.add(len(f)); fc.keyframe_points.foreach_set("co", np.stack([f, rows[:, c]], 1).ravel()); fc.keyframe_points.foreach_set("interpolation", np.ones(len(f), int)); fc.update()
    act.use_frame_range = True; act.frame_start, act.frame_end = 1, float(f[-1]); act.use_cyclic = loop
    for h in m["hits"]: act.pose_markers.new("hit").frame = 1 + round(h * FPS)
    for h in m["steps"]: act.pose_markers.new("step").frame = round(float(1 + h * (f[-1] - 1)))
rig.animation_data.action = bpy.data.actions[f"{body.name}_Stand"]; rig.animation_data.action_slot = rig.animation_data.action.slots[0]; scene.frame_start, scene.frame_end = 1, int(rig.animation_data.action.frame_end); scene.frame_set(1)

# a stage to look at it on: the light the review page has, seen from where the concept sheet shows it
high = float(V[:, 1].max()) * K; az, el, far, look = dict(crystalling=(45, 23, 4.8, .30), veilstinger=(48, 20, 7.4, 1.02), godsplinter=(-40, 22, 17.0, 1.45))[kind]; stage = bpy.data.collections.new("Stage"); scene.collection.children.link(stage)
cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); stage.objects.link(cam); cam.data.angle = math.radians(29); u, v = math.radians(az), math.radians(el); eye = Vector((-math.sin(u) * math.cos(v), math.cos(u) * math.cos(v), math.sin(v))) * far + Vector((0, 0, look)); cam.location = eye; cam.rotation_euler = (Vector((0, 0, look)) - eye).to_track_quat("-Z", "Y").to_euler(); scene.camera = cam
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); stage.objects.link(sun); sun.data.energy = 3.0; sun.data.angle = .05; sun.data.color = (1, .95, .88); sun.rotation_euler = Vector((-.3, -.4, -.85)).to_track_quat("-Z", "Y").to_euler()
world = bpy.data.worlds.new("Sky"); scene.world = world; world.use_nodes = True; world.node_tree.nodes["Background"].inputs[0].default_value = (.42, .50, .64, 1); world.node_tree.nodes["Background"].inputs[1].default_value = .85
bpy.ops.mesh.primitive_plane_add(size=80); floor = bpy.context.object; floor.name = "Ground"; [c.objects.unlink(floor) for c in floor.users_collection]; stage.objects.link(floor); m, t, node = material("Ground"); q, o = node("ShaderNodeBsdfDiffuse", 0, 0), node("ShaderNodeOutputMaterial", 200, 0); q.inputs[0].default_value = (.050, .056, .064, 1); t.links.new(q.outputs[0], o.inputs[0]); floor.data.materials.append(m)
scene.render.engine = "CYCLES"; scene.cycles.device = "CPU"; scene.cycles.samples = 40; scene.cycles.use_denoising = True; scene.render.resolution_x, scene.render.resolution_y = 1400, 1000; scene.view_settings.view_transform = "Standard"
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(out), compress=True)
if shot: scene.render.filepath = os.path.abspath(shot[0]); bpy.ops.render.render(write_still=True)
low = min(float((skin.matrix_world @ Vector(c)).z) for c in skin.bound_box); print("BLEND", body.name, len(skin.data.polygons), "triangles", len(rig.data.bones), "bones", len(bpy.data.actions), "actions", "lowest %.3f" % low, os.path.getsize(out) // 1024, "KB")
