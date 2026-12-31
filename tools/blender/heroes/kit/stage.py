"""stage.py: camera, lights, clay and the render, shared by every picture."""
import math, os
import bpy
from mathutils import Vector
from . import shapes as K

# The game's camera at the zoom a match starts with. From CameraController.asset, read on 2026-12-29. Read it again before you trust it.
GAME = dict(pitch=47.0, yaw=45.0, fov=40.0, dist=37.5)


def pixels_per_metre(screen=1080):
    """How large one metre is on a player's screen, where the camera looks."""
    return screen / (2 * GAME["dist"] * math.tan(math.radians(GAME["fov"] / 2)))


DRAFT = os.environ.get("TWB_DRAFT")                           # rough pictures in half the time, to look at yourself. The sheet says so
SCENE = [0]                                                   # counts the scenes: what belongs to an old one must not be touched any more


def reset(): SCENE[0] += 1; bpy.ops.wm.read_factory_settings(use_empty=True)


def alive(scene):
    """Blender crashes when somebody uses a thing from a scene that is gone. This says so instead."""
    if scene != SCENE[0]: raise RuntimeError("Another picture has cleared the scene since. Take everything from one Shot or Grey before you make the next one.")


def nodes(name, make):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); make(nt, nt.nodes.new("ShaderNodeOutputMaterial")); return m


def flat(name, rgb):
    """One colour, no light: outlines and maps."""
    def make(nt, o): e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*rgb, 1); nt.links.new(e.outputs[0], o.inputs[0])
    return nodes(name, make)


def clay(name, v, rough=.55, emit=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (v, v, v, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Specular IOR Level"].default_value = .35
    if emit: b.inputs["Emission Color"].default_value = (1, 1, 1, 1); b.inputs["Emission Strength"].default_value = emit
    return m


# how light each material is in clay; a hero can add its own
CLAY = dict(iron=.12, steel=.20, brass=.30, gold=.44, bronze=.26, board=.22, page=.34, ivory=.55, tab=.55, cloth=.20, crystal=.72, neon=.72, leather=.14, wood=.20, skin=.42, linen=.40, hair=.09, bone=.55)


def clay_mats(names, own=()): t = {**CLAY, **dict(own)}; return {n: clay(n, t.get(n, .3), .9 if n in ("cloth", "linen", "hair") else .30 if n == "crystal" else .55, .10 if n == "crystal" else 0) for n in names}


def ground(size=30, catcher=True, mat=None):
    bpy.ops.mesh.primitive_plane_add(size=size); g = bpy.context.object; g.name = "ground"; g.is_shadow_catcher = catcher
    if mat: g.data.materials.append(mat)
    return g


def world(v):
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (v, v, v, 1) if isinstance(v, (int, float)) else (*v, 1); bg.inputs[1].default_value = 1; return w


def camera():
    c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.scene.collection.objects.link(c); bpy.context.scene.camera = c; return c


def direction(azim, pitch): a, p = math.radians(azim), math.radians(pitch); return Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)))


def aim(cam, target, azim, pitch, dist, fov=None, ortho=None):
    """azim 0 looks at the hero's front, 90 at his left side, 180 at his back."""
    d = direction(azim, pitch); cam.location = Vector(target) + d * dist; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    if ortho: cam.data.type = "ORTHO"; cam.data.ortho_scale = ortho
    else: cam.data.type = "PERSP"; cam.data.angle = math.radians(fov or 30)


def sun(energy, azim, pitch, size=3.0, color=(1, 1, 1)):
    l = bpy.data.lights.new("sun", "SUN"); l.energy = energy; l.angle = math.radians(size); l.color = color
    o = bpy.data.objects.new("sun", l); bpy.context.scene.collection.objects.link(o); o.rotation_euler = direction(azim, pitch).to_track_quat("Z", "Y").to_euler(); return o


def no_lights(): [bpy.data.objects.remove(o) for o in [o for o in bpy.data.objects if o.type == "LIGHT"]]


def setup(samples=24, denoise=True, transparent=True):
    s = bpy.context.scene; r = s.render; r.engine = "CYCLES"; c = s.cycles; c.device = "CPU"; c.samples = max(4, samples // 4) if DRAFT else samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .03; c.use_denoising = denoise
    c.max_bounces = 4; c.diffuse_bounces = 2; c.glossy_bounces = 2; c.caustics_reflective = c.caustics_refractive = False
    r.film_transparent = transparent; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA" if transparent else "RGB"; r.image_settings.compression = 15; s.view_settings.view_transform = "Standard"; r.use_persistent_data = True; r.threads_mode = "AUTO"; return s


def shoot(path, w, h, samples=None):
    s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    if samples: s.cycles.samples = max(2, samples // 4) if DRAFT else samples
    s.render.filepath = str(path); os.makedirs(os.path.dirname(str(path)), exist_ok=True); bpy.ops.render.render(write_still=True)


def views(height):
    """The pictures every sheet uses, for a hero this tall: (turn, pitch, target height, distance, lens)."""
    k = height / 3.9; g = GAME["pitch"]
    return dict(hero=(24, 13, 1.90 * k, 11.5 * k, 27.0), front=(24, g, 1.62 * k, 20 * k, 17.5), back=(200, g, 1.62 * k, 20 * k, 17.5), straight=(0, g, 1.62 * k, 20 * k, 17.5), close=(12, 22, 2.62 * k, 7.4 * k, 27.0))


# what a stand-in soldier is made of, as light. His cloth is the player's colour, muted as the game's cloth is
SOLDIER = dict(iron=(.115, .12, .135), leather=(.060, .038, .024), linen=(.20, .17, .13), wood=(.085, .052, .030))


def soldier(x=0.0, y=0.0, turn=0.0):
    """A plain spearman, 1.8 m: for scale, and to fill a battlefield. Parts on the bone root."""
    T, R, o = K.tr, K.rot, []; m = T(x, y, 0) @ R("Z", turn)
    o.append(K.lathe("s_head", "root", "iron", [(0, -.14), (.09, -.10), (.125, 0), (.09, .11), (0, .145)], 10, 1, m @ T(0, 0, 1.655)))
    o.append(K.loft("s_body", "root", "cloth", .62, [(0, .15), (.75, .235), (1, .10)], [(0, .11), (.75, .14), (1, .07)], n=5, m=m @ K.frame((0, 0, .88), (0, 0, 1.50), (1, 0, 0))))
    o.append(K.loft("s_skirt", "root", "leather", .30, [(0, .20), (1, .16)], [(0, .15), (1, .12)], n=2, m=m @ K.frame((0, 0, .64), (0, 0, .94), (1, 0, 0))))
    for s in (-1, 1):
        o.append(K.loft("s_leg", "root", "leather", .88, [(0, .06), (.5, .085), (1, .09)], [(0, .10), (.08, .07), (.5, .085), (1, .10)], n=4, m=m @ K.frame((s * .12, 0, 0), (s * .10, 0, .88), (1, 0, 0))))
        o.append(K.rod("s_arm", "root", "linen", (s * .25, 0, 1.40), (s * .33, -.10, 1.06), .055, 6)); o[-1].xf(m)
    o.append(K.cyl("s_shield", "root", "cloth", .30, .05, 16, m @ T(.36, -.20, 1.12) @ R("X", 90))); o.append(K.rod("s_spear", "root", "wood", (-.36, -.16, .10), (-.36, -.16, 2.25), .022, 5)); o[-1].xf(m); return o
