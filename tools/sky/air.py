"""air.py - what the wind carries (docs/Design/Sky_And_Weather.md, § 3, 4).

Models and renders the sixteen small pictures AirDrift draws with, as one sheet of
4 x 4, and writes it as "Air.png" (straight alpha, colours as painted: the game lights
them). Run by Blender without its window:

    blender -b --factory-startup --python tools/sky/air.py -- <folder> [--blend file]

Row by row from the top:
  0 dust puff      1 dust puff       2 long wisp        3 round glow
  4 maple leaf     5 larch/willow    6 petal            7 petal, curled
  8 flying seed    9 snowflake      10 snowflake       11 ash flake
 12 ash flake     13 glint          14 midge           15 ember
"""
import math
import random
import sys

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
OUT, SIDE = argv[0], 256
random.seed(12)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 48
scene.cycles.use_denoising = False
scene.cycles.transparent_max_bounces = 64
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = SIDE * 4
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"
scene.world = bpy.data.worlds.new("none")

cam = bpy.data.cameras.new("cam")
cam.type = "ORTHO"
cam.ortho_scale = 4.0
eye = bpy.data.objects.new("cam", cam)
eye.location = (0, 0, 10)
scene.collection.objects.link(eye)
scene.camera = eye


def middle(i):
    return -1.5 + (i % 4), 1.5 - (i // 4)


def plain(name, build):
    """A material that shines in its own colour; build(nodes, links) gives colour and alpha sockets."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    out = n.new("ShaderNodeOutputMaterial")
    mix, clear, shine = n.new("ShaderNodeMixShader"), n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeEmission")
    l.new(clear.outputs[0], mix.inputs[1])
    l.new(shine.outputs[0], mix.inputs[2])
    l.new(mix.outputs[0], out.inputs[0])
    colour, alpha = build(n, l)
    if colour is not None:
        l.new(colour, shine.inputs[0])
    if alpha is not None:
        l.new(alpha, mix.inputs[0])
    else:
        mix.inputs[0].default_value = 1.0
    return m


def mesh(name, verts, faces, colours, at, z=0.0, material=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x, y, z) for x, y in verts], [], faces)
    ob = bpy.data.objects.new(name, me)
    ob.location = (at[0], at[1], 0)
    scene.collection.objects.link(ob)
    if colours is not None:
        ca = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for i, c in enumerate(colours):
            ca.data[i].color = (*c[:3], c[3] if len(c) > 3 else 1.0)
    me.materials.append(material)
    return ob


def by_vertex(n, l):
    a = n.new("ShaderNodeVertexColor")
    a.layer_name = "Col"
    return a.outputs[0], a.outputs[1]


PAINT = plain("paint", by_vertex)


def quad(name, at, material, w=0.96, h=0.96):
    me = bpy.data.meshes.new(name)
    a, b = w / 2, h / 2
    me.from_pydata([(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new()
    for k, c in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))):
        uv.data[k].uv = c
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    ob.location = (at[0], at[1], 0)
    scene.collection.objects.link(ob)
    return ob


def smoke(seed, stretch, rough, falloff):
    """A soft heap: noise eats into a round fade."""
    def build(n, l):
        uv = n.new("ShaderNodeUVMap")
        sub = n.new("ShaderNodeVectorMath"); sub.operation = "SUBTRACT"; sub.inputs[1].default_value = (0.5, 0.5, 0)
        l.new(uv.outputs[0], sub.inputs[0])
        sc = n.new("ShaderNodeVectorMath"); sc.operation = "MULTIPLY"; sc.inputs[1].default_value = (2, 2 * stretch, 0)
        l.new(sub.outputs[0], sc.inputs[0])
        wob = n.new("ShaderNodeTexNoise"); wob.noise_dimensions = "4D"; wob.inputs["W"].default_value = seed
        wob.inputs["Scale"].default_value = 1.7; wob.inputs["Detail"].default_value = 3.0
        l.new(sc.outputs[0], wob.inputs["Vector"])
        shift = n.new("ShaderNodeVectorMath"); shift.operation = "MULTIPLY_ADD"
        shift.inputs[1].default_value = (0.75, 0.75, 0); shift.inputs[2].default_value = (-0.375, -0.375, 0)
        l.new(wob.outputs["Color"], shift.inputs[0])
        add = n.new("ShaderNodeVectorMath"); add.operation = "ADD"
        l.new(sc.outputs[0], add.inputs[0]); l.new(shift.outputs[0], add.inputs[1])
        ln = n.new("ShaderNodeVectorMath"); ln.operation = "LENGTH"; l.new(add.outputs[0], ln.inputs[0])
        fade = n.new("ShaderNodeMapRange"); fade.interpolation_type = "SMOOTHERSTEP"
        fade.inputs["From Min"].default_value = falloff; fade.inputs["From Max"].default_value = 0.05
        l.new(ln.outputs["Value"], fade.inputs["Value"])
        noise = n.new("ShaderNodeTexNoise"); noise.noise_dimensions = "4D"; noise.inputs["W"].default_value = seed + 5
        noise.inputs["Scale"].default_value = 2.6; noise.inputs["Detail"].default_value = 6.0; noise.inputs["Roughness"].default_value = 0.6
        l.new(sc.outputs[0], noise.inputs["Vector"])
        eat = n.new("ShaderNodeMapRange"); eat.inputs["From Min"].default_value = 0.34; eat.inputs["From Max"].default_value = 0.68
        eat.inputs["To Min"].default_value = 1 - rough
        l.new(noise.outputs[0], eat.inputs["Value"])
        a = n.new("ShaderNodeMath"); a.operation = "MULTIPLY"
        l.new(fade.outputs[0], a.inputs[0]); l.new(eat.outputs[0], a.inputs[1])
        # never as far as the cell's rim
        ln2 = n.new("ShaderNodeVectorMath"); ln2.operation = "LENGTH"
        whole = n.new("ShaderNodeVectorMath"); whole.operation = "MULTIPLY"; whole.inputs[1].default_value = (2, 2, 0)
        l.new(sub.outputs[0], whole.inputs[0]); l.new(whole.outputs[0], ln2.inputs[0])
        rim = n.new("ShaderNodeMapRange"); rim.interpolation_type = "SMOOTHSTEP"
        rim.inputs["From Min"].default_value = 0.98; rim.inputs["From Max"].default_value = 0.62
        l.new(ln2.outputs["Value"], rim.inputs["Value"])
        b = n.new("ShaderNodeMath"); b.operation = "MULTIPLY"
        l.new(a.outputs[0], b.inputs[0]); l.new(rim.outputs[0], b.inputs[1])
        tone = n.new("ShaderNodeMapRange"); tone.inputs["To Min"].default_value = 0.80; tone.inputs["To Max"].default_value = 1.0
        l.new(noise.outputs[0], tone.inputs["Value"])
        return tone.outputs[0], b.outputs[0]
    return plain(f"smoke{seed}", build)


def glow(power):
    def build(n, l):
        uv = n.new("ShaderNodeUVMap")
        sub = n.new("ShaderNodeVectorMath"); sub.operation = "SUBTRACT"; sub.inputs[1].default_value = (0.5, 0.5, 0)
        l.new(uv.outputs[0], sub.inputs[0])
        ln = n.new("ShaderNodeVectorMath"); ln.operation = "LENGTH"; l.new(sub.outputs[0], ln.inputs[0])
        f = n.new("ShaderNodeMapRange"); f.inputs["From Min"].default_value = 0.47; f.inputs["From Max"].default_value = 0.0
        l.new(ln.outputs["Value"], f.inputs["Value"])
        p = n.new("ShaderNodeMath"); p.operation = "POWER"; p.inputs[1].default_value = power
        l.new(f.outputs[0], p.inputs[0])
        w = n.new("ShaderNodeRGB"); w.outputs[0].default_value = (1, 1, 1, 1)
        return w.outputs[0], p.outputs[0]
    return plain(f"glow{power}", build)


def fan(name, outline, heart, inner, rim, at, turn=0.0, size=1.0, z=0.0, tones=None):
    """A flat thing with a rim: painted from its heart outwards."""
    c, s = math.cos(turn), math.sin(turn)
    put = lambda p: ((p[0] * c - p[1] * s) * size, (p[0] * s + p[1] * c) * size)
    rings = (0.0, 0.45, 0.8, 1.0)
    verts, cols, faces = [put(heart)], [inner], []
    n = len(outline)
    for r in rings[1:]:
        for i, p in enumerate(outline):
            q = (heart[0] + (p[0] - heart[0]) * r, heart[1] + (p[1] - heart[1]) * r)
            verts.append(put(q))
            t = r * (tones[i] if tones else 1.0)
            cols.append(tuple(inner[k] + (rim[k] - inner[k]) * t for k in range(3)))
    for i in range(n):
        j = (i + 1) % n
        faces.append((0, 1 + i, 1 + j))
        for ring in range(len(rings) - 2):
            a = 1 + ring * n
            faces.append((a + i, a + n + i, a + n + j, a + j))
    return mesh(name, verts, faces, cols, at, z, PAINT)


def line(name, a, b, wa, wb, colour, at, turn=0.0, size=1.0, z=0.02):
    dx, dy = b[0] - a[0], b[1] - a[1]
    d = math.hypot(dx, dy) or 1
    nx, ny = -dy / d, dx / d
    pts = [(a[0] + nx * wa, a[1] + ny * wa), (a[0] - nx * wa, a[1] - ny * wa), (b[0] - nx * wb, b[1] - ny * wb), (b[0] + nx * wb, b[1] + ny * wb)]
    c, s = math.cos(turn), math.sin(turn)
    pts = [((x * c - y * s) * size, (x * s + y * c) * size) for x, y in pts]
    return mesh(name, pts, [(0, 1, 2, 3)], [colour] * 4, at, z, PAINT)


# 0..3: dust and light
quad("puff a", middle(0), smoke(1.0, 1.05, 0.85, 1.0))
quad("puff b", middle(1), smoke(7.3, 1.25, 0.95, 1.0))
quad("wisp", middle(2), smoke(3.1, 2.3, 0.95, 1.05))
quad("glow", middle(3), glow(2.2))

# 4: maple leaf. Colours stay near white: the game gives each its own.
half = [(0.00, 0.45), (0.05, 0.30), (0.12, 0.33), (0.11, 0.18), (0.24, 0.27), (0.27, 0.21), (0.42, 0.17), (0.33, 0.07), (0.36, 0.01), (0.20, -0.07),
        (0.21, -0.14), (0.08, -0.12), (0.02, -0.16)]
maple = half + [(-x, y) for x, y in reversed(half[1:])]
at = middle(4)
fan("maple", maple, (0, 0.0), (1.0, 0.97, 0.90), (0.66, 0.60, 0.55), at, 0.12, 0.98)
for tip in ((0, 0.38), (0.33, 0.15), (-0.33, 0.15), (0.17, -0.09), (-0.17, -0.09)):
    line("vein", (0, -0.12), tip, 0.010, 0.003, (0.50, 0.44, 0.38), at, 0.12, 0.98)
line("stalk", (0, -0.12), (0.03, -0.44), 0.012, 0.008, (0.52, 0.42, 0.34), at, 0.12, 0.98)

# 5: a long leaf
long = [(math.sin(t * math.pi) ** 0.8 * 0.115 * (1 - 0.25 * t), 0.44 - 0.86 * t) for t in [i / 14 for i in range(15)]]
long += [(-x, y) for x, y in reversed(long[1:-1])]
at = middle(5)
fan("long leaf", long, (0, 0.02), (1.0, 0.98, 0.92), (0.70, 0.66, 0.58), at, -0.35, 1.0)
line("rib", (0, -0.47), (0, 0.40), 0.010, 0.002, (0.55, 0.48, 0.40), at, -0.35, 1.0)

# 6, 7: petals
petal = [(0.0, -0.36), (0.12, -0.20), (0.27, 0.06), (0.28, 0.24), (0.17, 0.35), (0.05, 0.32), (0.0, 0.25), (-0.05, 0.32), (-0.17, 0.35), (-0.28, 0.24), (-0.27, 0.06), (-0.12, -0.20)]
at = middle(6)
fan("petal", petal, (0, -0.05), (0.96, 0.86, 0.90), (1.0, 1.0, 1.0), at, 0.4, 1.05)
for k in (-0.5, 0, 0.5):
    line("pvein", (0, -0.30), (k * 0.33, 0.20), 0.006, 0.002, (0.90, 0.74, 0.80), at, 0.4, 1.05)
curl = [(0.0, -0.34), (0.16, -0.16), (0.24, 0.08), (0.16, 0.28), (0.02, 0.34), (-0.10, 0.22), (-0.13, 0.0), (-0.10, -0.20)]
at = middle(7)
fan("petal curled", curl, (0.05, 0.0), (0.93, 0.80, 0.86), (1.0, 0.99, 1.0), at, -0.5, 1.05)
fan("petal lip", [(0.02, 0.34), (0.16, 0.28), (0.24, 0.08), (0.16, -0.16), (0.12, 0.06), (0.07, 0.22)], (0.15, 0.1), (0.84, 0.70, 0.78), (0.90, 0.78, 0.84), at, -0.5, 1.05, 0.03)

# 8: a seed under its parachute
at = middle(8)
line("stem", (0, -0.40), (0, 0.02), 0.007, 0.006, (0.82, 0.78, 0.66), at, 0.15)
fan("grain", [(0.0, -0.47), (0.028, -0.42), (0.024, -0.33), (0.0, -0.30), (-0.024, -0.33), (-0.028, -0.42)], (0, -0.39), (0.62, 0.50, 0.34), (0.42, 0.32, 0.20), at, 0.15)
for k in range(17):
    a = math.radians(18 + 144 * k / 16)
    r = 0.36 + 0.05 * random.random()
    tip = (math.cos(a) * r, 0.02 + math.sin(a) * r)
    line("hair", (0, 0.02), tip, 0.0045, 0.0035, (0.97, 0.97, 0.94), at, 0.15)
    for j in (-1, 1):
        b = a + j * 0.35
        line("tuft", tip, (tip[0] + math.cos(b) * 0.05, tip[1] + math.sin(b) * 0.05), 0.004, 0.003, (1, 1, 0.98), at, 0.15)


def flake(i, seed, tufts):
    """Snow falls in down, not in balls: a soft heap of tufts, no edge and no star anywhere."""
    at, rnd = middle(i), random.Random(seed)
    quad("flake heart", at, glow(1.1), 0.36, 0.36)
    for k in range(tufts):
        a, d = math.tau * rnd.random(), 0.15 * math.sqrt(rnd.random())
        w = 0.34 + 0.22 * rnd.random()
        tuft = quad("flake tuft", (at[0] + math.cos(a) * d, at[1] + math.sin(a) * d), smoke(seed + 11.7 * (k + 1), 1.0 + 0.5 * rnd.random(), 0.45, 1.0), w, w)
        tuft.rotation_euler[2] = math.tau * rnd.random()
        tuft.location[2] = 0.01 * (k + 1)


# 9, 10: snow falls in down
flake(9, 21.0, 7)
flake(10, 34.0, 5)
random.seed(7)
# 11, 12: ash is thin and torn
for i, stretch in ((11, 1.0), (12, 0.6)):
    at = middle(i)
    ring = []
    for j in range(22):
        t = math.tau * j / 22
        r = 0.30 * (0.55 + 0.75 * random.random())
        ring.append((math.cos(t) * r, math.sin(t) * r * stretch))
    fan("ash", ring, (0, 0), (1.0, 0.98, 0.96), (0.62, 0.60, 0.60), at, 0.6 * i, 1.0, 0, [0.4 + random.random() for _ in ring])
# 13: a face of a crystal that has caught the light
at = middle(13)
for a, r, w in ((0.3, 0.46, 0.030), (0.3 + math.pi / 2, 0.40, 0.026), (0.3 + math.pi / 4, 0.20, 0.018), (0.3 - math.pi / 4, 0.20, 0.018)):
    d, o = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a))
    mesh("ray", [(d[0] * r, d[1] * r), (o[0] * w, o[1] * w), (-d[0] * r, -d[1] * r), (-o[0] * w, -o[1] * w), (0, 0)],
         [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], [(1, 1, 1, 0.0), (1, 1, 1, 0.25), (1, 1, 1, 0.0), (1, 1, 1, 0.25), (1, 1, 1, 1.0)], at, 0.05, PAINT)
quad("halo", at, glow(5.0), 0.5, 0.5)
# 14: a midge: body and two blurred wings
at = middle(14)
fan("wing", [(0.02, 0.02), (0.20, 0.20), (0.36, 0.22), (0.38, 0.12), (0.22, 0.02)], (0.22, 0.12), (0.75, 0.75, 0.72), (0.55, 0.55, 0.52), at)
fan("wing", [(-0.02, 0.02), (-0.20, 0.20), (-0.36, 0.22), (-0.38, 0.12), (-0.22, 0.02)], (-0.22, 0.12), (0.75, 0.75, 0.72), (0.55, 0.55, 0.52), at)
fan("body", [(0, 0.16), (0.05, 0.08), (0.055, -0.08), (0.02, -0.26), (-0.02, -0.26), (-0.055, -0.08), (-0.05, 0.08)], (0, 0), (0.42, 0.38, 0.34), (0.25, 0.22, 0.20), at, 0, 1, 0.04)
# 15: an ember: hot in the middle, burnt at the rim
at = middle(15)
quad("ember glow", at, glow(3.2), 0.9, 0.9)
ring = [(math.cos(math.tau * j / 13) * 0.11 * (0.6 + 0.8 * random.random()), math.sin(math.tau * j / 13) * 0.11 * (0.6 + 0.8 * random.random())) for j in range(13)]
fan("ember", ring, (0, 0), (1, 1, 1), (1.0, 0.9, 0.8), at, 0, 1, 0.05)

import os
path = os.path.join(OUT, "Air.png")
scene.render.filepath = path
bpy.ops.render.render(write_still=True)
if "--blend" in argv:
    bpy.ops.wm.save_as_mainfile(filepath=argv[argv.index("--blend") + 1])
print("written", path)
