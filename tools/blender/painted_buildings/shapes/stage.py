"""Cameras, lights and render helpers, using the game's real camera (CameraController.asset)."""
import bpy, math, os
from mathutils import Vector
FOV, ZOOM, ZMIN, ZMAX, TILT_IN, TILT_OUT, RIG_H = 40.0, 37.5, 15.0, 80.0, 35.0, 70.0, 2.0
AZ = -45.0        # match start: yaw 45, building turned 180 -> we see its front (-Y) and its -X side, corner-on
def tilt(z=ZOOM): return TILT_IN + (TILT_OUT - TILT_IN) * (z - ZMIN) / (ZMAX - ZMIN)
PITCH = tilt()

def flatmat(name, rgb):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (*rgb, 1)
    nt.links.new(e.outputs[0], nt.nodes.new("ShaderNodeOutputMaterial").inputs[0]); return m

def clay(name, v, rough=.6, emit=0.0, tint=(1, 1, 1)):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (v*tint[0], v*tint[1], v*tint[2], 1); b.inputs["Roughness"].default_value = rough
    b.inputs["Specular IOR Level"].default_value = .3; m.diffuse_color = (v*tint[0], v*tint[1], v*tint[2], 1)
    if emit: b.inputs["Emission Color"].default_value = (*tint, 1); b.inputs["Emission Strength"].default_value = emit
    return m

def world(v):
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (v, v, v, 1) if isinstance(v, (int, float)) else (*v, 1); return bg

def camera(name="cam"):
    c = bpy.data.objects.new(name, bpy.data.cameras.new(name)); bpy.context.scene.collection.objects.link(c); bpy.context.scene.camera = c
    c.data.clip_end = 500; return c

def aim(cam, target, azim, pitch, dist, fov=None, ortho=None):
    t = Vector(target); a, p = math.radians(azim), math.radians(pitch)
    d = Vector((math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), math.sin(p)))
    cam.location = t + d*dist; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    if ortho: cam.data.type = "ORTHO"; cam.data.ortho_scale = ortho
    else: cam.data.type = "PERSP"; cam.data.sensor_fit = "VERTICAL"; cam.data.angle_y = math.radians(fov or FOV)

def game(cam, target=(0, 0, 2.6), azim=AZ, zoom=ZOOM, crop=None):
    """The in-game view; crop = vertical field of view of the part we keep (same perspective, just cropped)."""
    aim(cam, target, azim, tilt(zoom), zoom, crop or FOV)

def sun(energy, azim, pitch, size=3.0, color=(1, 1, 1)):
    l = bpy.data.lights.new("sun", "SUN"); l.energy = energy; l.angle = math.radians(size); l.color = color
    o = bpy.data.objects.new("sun", l); bpy.context.scene.collection.objects.link(o)
    a, p = math.radians(azim), math.radians(pitch)
    o.rotation_euler = Vector((math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), math.sin(p))).to_track_quat("Z", "Y").to_euler(); return o

def ground(v=.3, size=60, z=0.0, catcher=False, tint=(1, 1, 1)):
    me = bpy.data.meshes.new("ground"); s = size/2; me.from_pydata([(-s, -s, z), (s, -s, z), (s, s, z), (-s, s, z)], [], [(0, 1, 2, 3)])
    o = bpy.data.objects.new("ground", me); bpy.context.scene.collection.objects.link(o); me.materials.append(clay(f"ground{v}", v, .9, tint=tint)); o.is_shadow_catcher = catcher; return o

def setup(samples=24, denoise=True, transparent=True, view="Standard"):
    s = bpy.context.scene; s.render.engine = "CYCLES"; c = s.cycles; c.device = "CPU"; c.samples = samples
    c.use_adaptive_sampling = True; c.adaptive_threshold = .03; c.use_denoising = denoise; c.max_bounces = 4; c.diffuse_bounces = 2; c.glossy_bounces = 2
    c.caustics_reflective = c.caustics_refractive = False; s.render.film_transparent = transparent
    s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_mode = "RGBA" if transparent else "RGB"; s.render.image_settings.compression = 15
    s.view_settings.view_transform = view; s.render.use_persistent_data = True; return s

def shoot(path, w, h, samples=None):
    s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    if samples: s.cycles.samples = samples
    s.render.filepath = path; os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.render.render(write_still=True)
