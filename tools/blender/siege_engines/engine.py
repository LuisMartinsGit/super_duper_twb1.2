"""engine.py - from the Parts of an engine to its model, its painted sheets and its pictures (Blender 5.1).

    build(parts)            one object a Part, below the Part it moves with
    unwrap(objects)         one sheet for what is painted, one for what wears the player's colour
    bake(objects, ...)      Cycles paints the sheets: colour with its shade and worn edges, bevels as a normal map, and
                            the light that the aether throws on what is near it
    export(objects, path)   the FBX (front +Z, up +Y in Unity)
    picture(...)            a look at it, painted, by EEVEE

What the sheets hold is what the soldiers' hold (AlanthorSoldierAuthor.cs): three quarters of the colour answer to the
sun, a share of it is in the emission, so that no engine sinks into the shade."""
import math, os, sys, time
import bpy
import numpy as np
from mathutils import Vector as V, Matrix, Euler
import kit
from kit import PAL, PAINT, ENAMEL, AETHER

LIT, FLOOR, EMISSION_SCALE = .75, .45, 1.4                       # as on the soldiers
NEON = (.03, .30, 1.0)                                          # the light of the aether, linear
SLOTS = ("Paint", "Enamel", "Aether")


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _attr(me, name, kind, values):
    a = me.color_attributes.new(name, kind, "CORNER"); a.data.foreach_set("color", np.asarray(values, np.float32).ravel()); return a


def build(parts):
    mats = [bpy.data.materials.get(n) or bpy.data.materials.new(n) for n in SLOTS]
    obs = {}
    for p in parts:
        me = bpy.data.meshes.new(p.name); me.from_pydata([tuple(v) for v in p.v], [], p.f)
        used = sorted({s for _, s in p.m}); [me.materials.append(mats[s]) for s in used]
        me.polygons.foreach_set("material_index", [used.index(s) for _, s in p.m])
        n = [len(f) for f in p.f]; lin = lambda c: tuple((x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4) for x in c)
        col, prm = [], []
        for (m, s), k in zip(p.m, n):
            q = PAL[m]; c = (1., 1., 1.) if s == AETHER else lin(q[0]); r = (0., 0., 0.) if s == AETHER else q[1:4]
            col += [(*c, 1.)] * k; prm += [(*r, 1.)] * k
        _attr(me, "Col", "FLOAT_COLOR", col); _attr(me, "Prm", "FLOAT_COLOR", prm); _attr(me, "Fx", "BYTE_COLOR", [f for f, k in zip(p.fx, n) for _ in range(k)])
        uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", np.asarray([c for f in p.uv for c in f], np.float32).ravel())
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(34)); me.validate(); me.update()
        ob = bpy.data.objects.new(p.name, me); bpy.context.scene.collection.objects.link(ob); ob["gear"] = p.gear; obs[p.name] = ob
        if p.parent is not None: ob.parent = obs[p.parent.name]
        ob.location = p.pivot
        for name, pivot, turn in p.copies:
            c = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(c); c.parent = ob.parent; c.location = pivot; c.rotation_euler = (0, 0, math.radians(turn)); c["gear"] = p.gear; c["copy"] = True; obs[name] = c
    bpy.context.view_layer.update()
    return obs


def tris(obs):
    return {n: sum(len(f.vertices) - 2 for f in o.data.polygons) for n, o in obs.items()}


def unwrap(obs, margin=.0035):
    """Both sheets fill the square by themselves: the slots are packed one after the other."""
    own = [o for o in obs.values() if not o.get("copy")]
    for slot in (PAINT, ENAMEL):
        name = SLOTS[slot]; mine = [o for o in own if name in [m.name for m in o.data.materials]]
        if not mine: continue
        bpy.ops.object.select_all(action="DESELECT")
        for o in mine:
            o.select_set(True); k = [m.name for m in o.data.materials].index(name)
            for f in o.data.polygons: f.select = f.material_index == k
            o.data.edges.foreach_set("select", [False] * len(o.data.edges)); o.data.vertices.foreach_set("select", [False] * len(o.data.vertices))
            for f in o.data.polygons:
                if f.select:
                    for v in f.vertices: o.data.vertices[v].select = True
        bpy.context.view_layer.objects.active = mine[0]
        bpy.context.scene.tool_settings.mesh_select_mode = (False, False, True)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(58), island_margin=margin, area_weight=.6, correct_aspect=True, scale_to_bounds=False)
        bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, margin=margin, scale=True, shape_method="CONVEX")
        bpy.ops.object.mode_set(mode="OBJECT")


# --- paint ----------------------------------------------------------------------------------------------------------

class Nodes:
    def __init__(s, mat):
        mat.use_nodes = True; s.t = mat.node_tree; s.t.nodes.clear()

    def __call__(s, kind, _out=0, **inputs):
        n = s.t.nodes.new(kind)
        for k, v in inputs.items():
            if k.startswith("p_"): setattr(n, k[2:], v); continue
            i = n.inputs[int(k[1:])] if k[0] == "i" and k[1:].isdigit() else n.inputs[k.replace("_", " ")]
            if isinstance(v, bpy.types.NodeSocket): s.t.links.new(v, i)
            else: i.default_value = v
        return n

    def math(s, op, a, b=0., c=0., clamp=False): return s("ShaderNodeMath", p_operation=op, p_use_clamp=clamp, i0=a, i1=b, i2=c).outputs[0]
    def vec(s, op, a, b=(0, 0, 0)): n = s("ShaderNodeVectorMath", p_operation=op, i0=a, i1=b); return n.outputs["Value"] if op == "DOT_PRODUCT" else n.outputs[0]
    def mix(s, f, a, b):
        n = s.t.nodes.new("ShaderNodeMix"); n.data_type = "RGBA"; ins = [i for i in n.inputs if i.enabled]
        for i, v in zip(ins, (f, a, b)): (s.t.links.new(v, i) if isinstance(v, bpy.types.NodeSocket) else setattr(i, "default_value", v if not isinstance(v, tuple) or len(v) == 4 else (*v, 1.)))
        return [o for o in n.outputs if o.enabled][0]
    def attr(s, name, out="Color"): return s("ShaderNodeAttribute", p_attribute_name=name).outputs[out]


def paint_nodes(mat, mode, image, enamel=False):
    """mode: colour / mask / normal / light."""
    g = Nodes(mat); out = g("ShaderNodeOutputMaterial")
    link = lambda sh: g.t.links.new(sh, out.inputs["Surface"])
    geo = g("ShaderNodeNewGeometry"); wide = g("ShaderNodeBevel", p_samples=6, Radius=.022); fine = g("ShaderNodeBevel", p_samples=6, Radius=.010)
    prm = g("ShaderNodeSeparateColor", i0=g.attr("Prm"))
    if mode == "normal": link(g("ShaderNodeBsdfDiffuse", Normal=fine.outputs[0]).outputs[0])
    elif mode == "light": link(g("ShaderNodeBsdfDiffuse", Color=(1, 1, 1, 1)).outputs[0])
    else:
        ao = g("ShaderNodeAmbientOcclusion", p_samples=12, Distance=.42).outputs["AO"]
        near = g("ShaderNodeAmbientOcclusion", p_samples=8, Distance=.07).outputs["AO"]
        edge = g.math("SUBTRACT", 1., g.vec("DOT_PRODUCT", wide.outputs[0], geo.outputs["Normal"]))
        edge = g.math("MULTIPLY", g.math("MULTIPLY", edge, 7., clamp=True), g.math("POWER", near, 3.))                   # on what stands out only
        co = g("ShaderNodeTexCoord").outputs["Object"]
        long_ = g("ShaderNodeMapping", Vector=co, Scale=(1., 1., .35)).outputs[0]
        broad = g("ShaderNodeTexNoise", Vector=long_, Scale=3.1, Detail=3., Roughness=.55).outputs[0]
        strokes = g("ShaderNodeTexNoise", Vector=long_, Scale=17., Detail=2., Roughness=.6).outputs[0]
        if mode == "mask":
            rough = g.math("ADD", prm.outputs[1], g.math("MULTIPLY", g.math("SUBTRACT", strokes, .5), .16))
            c = g("ShaderNodeCombineColor", Red=prm.outputs[0], Green=ao, Blue=g.math("SUBTRACT", 1., rough, clamp=True)).outputs[0]
        else:
            base = g.attr("Col"); up = g("ShaderNodeSeparateXYZ", i0=geo.outputs["Normal"]).outputs[2]
            shade = g.math("MULTIPLY", g.math("POWER", ao, 1.15), g.math("POWER", near, .55))
            tint = g.mix(shade, (.20, .21, .36), (1., 1., 1.))
            c = g("ShaderNodeMix", p_data_type="RGBA", p_blend_type="MULTIPLY", i0=1., i6=base, i7=tint).outputs[2]
            lift = g.math("ADD", g.math("MULTIPLY", g.math("SUBTRACT", broad, .5), .55), g.math("MULTIPLY", g.math("SUBTRACT", strokes, .5), .34))
            lift = g.math("ADD", g.math("ADD", lift, 1.), g.math("MULTIPLY", up, .16))
            c = g.vec("MULTIPLY", c, g("ShaderNodeCombineXYZ", X=lift, Y=lift, Z=g.math("SUBTRACT", lift, g.math("MULTIPLY", up, .05))).outputs[0])
            # The edges are worn bright, unevenly.
            worn = g.math("MULTIPLY", g.math("MULTIPLY", edge, prm.outputs[2]), g.math("ADD", .35, g.math("MULTIPLY", strokes, 1.1)), clamp=True)
            bright = g.vec("ADD", g.vec("MULTIPLY", base, (1.55, 1.50, 1.40)), (.045, .043, .040))
            c = g.mix(worn, c, bright)
            # Dust from the road, low down.
            z = g("ShaderNodeSeparateXYZ", i0=geo.outputs["Position"]).outputs[2]
            low = g.math("MULTIPLY", g.math("SUBTRACT", 1., g.math("DIVIDE", z, .55), clamp=True), g.math("ADD", .10, g.math("MULTIPLY", broad, .42)), clamp=True)
            if not enamel: c = g.mix(low, c, (.155, .125, .098))
        link(g("ShaderNodeEmission", Color=c, Strength=1.).outputs[0])
    tex = g("ShaderNodeTexImage", p_image=image); g.t.nodes.active = tex; tex.select = True


def aether_nodes(mat, strength, dummy=None):
    g = Nodes(mat); out = g("ShaderNodeOutputMaterial"); g.t.links.new(g("ShaderNodeEmission", Color=(*NEON, 1), Strength=strength).outputs[0], out.inputs["Surface"])
    if dummy: tex = g("ShaderNodeTexImage", p_image=dummy); g.t.nodes.active = tex


def _cycles(samples):
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; c = sc.cycles; c.samples = samples; c.use_denoising = False; c.max_bounces = 3; c.diffuse_bounces = 2; c.use_adaptive_sampling = False
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        for kind in ("OPTIX", "CUDA"):
            try: pr.compute_device_type = kind
            except TypeError: continue
            pr.get_devices(); on = [d for d in pr.devices if d.type == kind]
            if on:
                for d in pr.devices: d.use = d.type == kind
                c.device = "GPU"; return kind
    except Exception as e: print("no GPU:", e)
    c.device = "CPU"; return "CPU"


def _joined(obs, gear):
    """What belongs to one look, as one object: a bake costs as much for a bolt as for a wagon."""
    mine = [o for o in obs.values() if o.get("gear", "") == gear and not o.get("copy")]
    if not mine: return None
    bpy.ops.object.select_all(action="DESELECT"); made = []
    for o in mine:
        c = bpy.data.objects.new("bake " + o.name, o.data.copy()); c.matrix_world = o.matrix_world.copy(); bpy.context.scene.collection.objects.link(c); c.select_set(True); made.append(c)
    bpy.context.view_layer.objects.active = made[0]
    if len(made) > 1: bpy.ops.object.join()
    j = bpy.context.view_layer.objects.active; j.name = "bake [" + gear + "]"; return j


def bake(obs, size, enamel_size, samples=8, light_samples=48, log=print):
    """Returns the sheets as float arrays, linear, rows from the bottom: {slot: {colour, mask, normal, light}}."""
    t0 = time.time(); dev = _cycles(samples); mats = {n: bpy.data.materials[n] for n in SLOTS}
    looks = [""] + sorted({o.get("gear", "") for o in obs.values()} - {""})
    joined = {k: _joined(obs, k) for k in looks}
    copies = [o for o in obs.values() if o.get("copy")]
    for o in obs.values(): o.hide_render = True
    for c in copies: c.hide_render = c.get("gear", "") != ""                                   # the other wheels throw their shade as well
    img = {}
    for slot, px in ((0, size), (1, enamel_size)):
        for mode in ("colour", "mask", "normal", "light"):
            i = bpy.data.images.new(SLOTS[slot] + mode, px, px, alpha=True, float_buffer=True); i.colorspace_settings.name = "Non-Color"
            i.generated_color = (.5, .5, 1., 0.) if mode == "normal" else (0., 0., 0., 0.); img[slot, mode] = i
    dummy = bpy.data.images.new("none", 8, 8, float_buffer=True)
    sc = bpy.context.scene; world = bpy.data.worlds.new("dark"); sc.world = world; world.use_nodes = True; world.node_tree.nodes["Background"].inputs[1].default_value = 0.
    sc.render.bake.margin = 6; sc.render.bake.margin_type = "ADJACENT_FACES"; sc.render.bake.use_clear = False; sc.render.bake.use_selected_to_active = False
    for mode in ("colour", "mask", "normal", "light"):
        t = time.time(); sc.cycles.samples = light_samples if mode == "light" else samples
        for s in (0, 1): paint_nodes(mats[SLOTS[s]], mode, img[s, mode], s == 1)
        aether_nodes(mats["Aether"], 5. if mode == "light" else 0., dummy)
        for look in looks:
            j = joined[look]
            if j is None: continue
            for k, q in joined.items():
                if q is not None: q.hide_render = not (k == look or k == "")                    # a look is painted on the bare engine
            if not any(m.name != "Aether" for m in j.data.materials): continue
            bpy.ops.object.select_all(action="DESELECT"); j.select_set(True); bpy.context.view_layer.objects.active = j
            if mode == "normal": bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT")
            elif mode == "light": bpy.ops.object.bake(type="DIFFUSE", pass_filter={"DIRECT", "INDIRECT"})
            else: bpy.ops.object.bake(type="EMIT")
        log(f"  {mode}: {time.time() - t:.1f} s")
    out = {}
    for (slot, mode), i in img.items():
        a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a); out.setdefault(slot, {})[mode] = a.reshape(i.size[1], i.size[0], 4)
    for j in joined.values():
        if j is not None: bpy.data.objects.remove(j)
    for o in obs.values(): o.hide_render = False
    log(f"  baked by {dev} in {time.time() - t0:.1f} s"); return out


# --- sheets ---------------------------------------------------------------------------------------------------------

srgb = lambda x: np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - .055)


def soft(a, n=1):
    for _ in range(n):
        for ax in (0, 1): a = (np.roll(a, 1, ax) + 2 * a + np.roll(a, -1, ax)) / 4
    return a


def write(path, a, colour):
    """a: h x w x 3 or 4, 0..1, rows from the bottom; colour: it is encoded as sRGB."""
    h, w = a.shape[:2]; a = np.clip(a, 0, 1); a = a if a.shape[2] == 4 else np.dstack([a, np.ones((h, w), a.dtype)])
    i = bpy.data.images.new("out", w, h, alpha=True, float_buffer=False); i.colorspace_settings.name = "Non-Color"; i.alpha_mode = "CHANNEL_PACKED"
    b = a.copy(); b[..., :3] = srgb(a[..., :3]) if colour else a[..., :3]
    i.pixels.foreach_set(b.astype(np.float32).ravel()); i.filepath_raw = path; i.file_format = "PNG"; i.save(); bpy.data.images.remove(i)


def sheets(baked, folder, name, spill=.75):
    """Writes <name>_Albedo, _Emission, _Normal, _Mask and the enamel's own, whose cloth map UnitCoatDye.shader reads.
    Where the aether lights a thing, its own colour gives way: gold and neon added up are pink."""
    os.makedirs(folder, exist_ok=True)
    for slot, tag in ((0, ""), (1, "Enamel")):
        s = baked.get(slot)
        if s is None: continue
        c = np.clip(s["colour"][..., :3], 0, 1).astype(np.float32); light = soft(s["light"][..., :3].astype(np.float32), 2).max(-1, keepdims=True); mask = s["mask"]
        lit = 1 - np.exp(-np.maximum(light, 0) * spill); c = c * (1 - .72 * lit); glow = lit * np.array([.015, .27, .95], np.float32) * .85
        write(f"{folder}/{name}{tag}_Albedo.png", c, True)
        write(f"{folder}/{name}{tag}_Emission.png", (FLOOR * c + glow) / EMISSION_SCALE, True)
        n = s["normal"].copy(); n[n[..., 3] < .5] = (.5, .5, 1., 1.); write(f"{folder}/{name}{tag}_Normal.png", n[..., :3], False)
        if slot == 0: write(f"{folder}/{name}_Mask.png", np.dstack([mask[..., 0], mask[..., 1], np.zeros_like(mask[..., 0]), mask[..., 2]]), False)
        else:
            lum = (c * np.array([.2126, .7152, .0722], np.float32)).sum(-1); on = s["colour"][..., 3] > .5
            L = lambda y: np.where(y > .008856, 116 * np.cbrt(np.maximum(y, 1e-6)) - 16, 903.3 * y)
            l = L(lum); mean = l[on].mean() if on.any() else 50.
            write(f"{folder}/{name}Enamel_Cloth.png", np.dstack([np.ones_like(l), np.clip(.5 + (l - mean) / 62., 0, 1), np.full_like(l, 1.), np.full_like(l, .5)]), False)


# --- a look at it ---------------------------------------------------------------------------------------------------

def dressed(folder, name, player=(.16, .38, .95), charge=1.):
    """The materials as the game wears them, as near as EEVEE comes."""
    for slot, tag in ((0, ""), (1, "Enamel")):
        m = bpy.data.materials[SLOTS[slot]]; f = f"{folder}/{name}{tag}_"
        if not os.path.exists(f + "Albedo.png"): continue
        g = Nodes(m); tex = lambda k, sp: g("ShaderNodeTexImage", p_image=_load(f + k + ".png", sp)).outputs[0]
        a, e = tex("Albedo", "sRGB"), tex("Emission", "sRGB"); nm = g("ShaderNodeNormalMap", Color=tex("Normal", "Non-Color")).outputs[0]
        if slot == 1:
            lin = tuple(((x + .055) / 1.055) ** 2.4 * 3.4 for x in player); a, e = g.vec("MULTIPLY", a, lin), g.vec("MULTIPLY", e, lin)
        metal, rough = (0., .4)
        if slot == 0:
            t = g("ShaderNodeTexImage", p_image=_load(f + "Mask.png", "Non-Color")); sep = g("ShaderNodeSeparateColor", i0=t.outputs[0]); metal, rough = sep.outputs[0], g.math("SUBTRACT", 1., t.outputs[1])
        b = g("ShaderNodeBsdfPrincipled", Base_Color=g.vec("MULTIPLY", a, (LIT,) * 3), Metallic=metal, Roughness=rough, Normal=nm, Emission_Color=e, Emission_Strength=EMISSION_SCALE)
        g.t.links.new(b.outputs[0], g("ShaderNodeOutputMaterial").inputs[0])
    g = Nodes(bpy.data.materials["Aether"]); uv = g("ShaderNodeUVMap", p_uv_map="UVMap").outputs[0]; fx = g("ShaderNodeSeparateColor", i0=g.attr("Fx"))
    co = g("ShaderNodeTexCoord").outputs["Object"]; swirl = g("ShaderNodeTexNoise", Vector=co, Scale=9., Detail=3., Roughness=.6, Distortion=1.6).outputs[0]
    face = g("ShaderNodeLayerWeight", Blend=.45).outputs["Facing"]; vein = g.math("POWER", g.math("SUBTRACT", 1., g.math("ABSOLUTE", g.math("MULTIPLY", g.math("SUBTRACT", swirl, .5), 5.)), clamp=True), 2.5)
    k = g.math("ADD", g.math("ADD", .30, g.math("MULTIPLY", vein, 1.1)), g.math("MULTIPLY", face, .45)); flat = g.math("GREATER_THAN", fx.outputs[0], .5)
    k = g.math("ADD", g.math("MULTIPLY", k, g.math("SUBTRACT", 1., flat)), g.math("MULTIPLY", flat, 1.25))
    c = g.mix(g.math("SUBTRACT", k, .75, clamp=True), (.012, .17, .95), (.45, .86, 1.0))
    g.t.links.new(g("ShaderNodeEmission", Color=c, Strength=g.math("MULTIPLY", k, 1.9 * charge)).outputs[0], g("ShaderNodeOutputMaterial").inputs[0])


def _load(p, space):
    i = bpy.data.images.load(p, check_existing=False); i.colorspace_settings.name = space; i.alpha_mode = "CHANNEL_PACKED"; return i


def stage(ground=True, sky=(.42, .50, .66), sun=3.2):
    sc = bpy.context.scene; w = bpy.data.worlds.new("sky"); sc.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (*sky, 1); b.inputs[1].default_value = .75
    l = bpy.data.lights.new("sun", "SUN"); l.energy = sun; l.color = (1., .90, .76); l.angle = .05; o = bpy.data.objects.new("sun", l); o.rotation_euler = (math.radians(48), math.radians(8), math.radians(38)); sc.collection.objects.link(o)
    if ground:
        me = bpy.data.meshes.new("ground"); me.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); g = bpy.data.objects.new("ground", me); sc.collection.objects.link(g)
        m = bpy.data.materials.new("ground"); n = Nodes(m); n.t.links.new(n("ShaderNodeBsdfDiffuse", Color=(.075, .082, .058, 1)).outputs[0], n("ShaderNodeOutputMaterial").inputs[0]); me.materials.append(m)


def picture(path, eye, look, wide=6., size=(900, 640), samples=16, clear=False):
    sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = samples; sc.render.resolution_x, sc.render.resolution_y = size; sc.render.film_transparent = clear
    sc.view_settings.view_transform = "Standard"; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA" if clear else "RGB"
    c = bpy.data.objects.get("eye") or bpy.data.objects.new("eye", bpy.data.cameras.new("eye"))
    if c.name not in sc.collection.objects: sc.collection.objects.link(c)
    c.location = eye; c.rotation_euler = (V(look) - V(eye)).to_track_quat("-Z", "Y").to_euler(); c.data.lens_unit = "FOV"; c.data.angle = 2 * math.atan(wide / 2 / (V(look) - V(eye)).length); sc.camera = c
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def export(obs, path):
    """Every object with its own middle, below what it moves with."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    for o in obs.values():
        for n in ("Col", "Prm"):
            a = o.data.color_attributes.get(n)
            if a: o.data.color_attributes.remove(a)
    # The materials go along for their names only. With a picture in them Unity would find the normal map before it is marked as one, and ask.
    for n in SLOTS: t = bpy.data.materials[n].node_tree; [t.nodes.remove(x) for x in list(t.nodes) if x.type == "TEX_IMAGE"]
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs.values()]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH", "EMPTY"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR", use_custom_props=False)
