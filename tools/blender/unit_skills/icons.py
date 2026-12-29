"""icons.py - the pictograms of the Siege Yard's skills: the Cannon's two, Iron-Shod Ram, Incendiary Shot (Blender 5.1, no window):

    blender -b --factory-startup --python icons.py -- <out folder>

White on nothing, 256 points, like the rest of Assets/Resources/UI/icons/Tech: the look of the interface chases them in its
own metal. A shape is an outline in a square of 256, y up."""
import math, sys
import bpy


def disc(x, y, r, n=48): return [(x + r * math.cos(math.tau * k / n), y + r * math.sin(math.tau * k / n)) for k in range(n)]


def turned(pts, a, x, y): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); return [(x + px * c - py * s, y + px * s + py * c) for px, py in pts]


def needle(a, near, far, w): return turned([(near, -w * .45), (near + (far - near) * .72, -w), (far, 0), (near + (far - near) * .72, w), (near, w * .45)], a, 62, 62)


def barrel(x, y, a): return [turned([(-52, -25), (28, -19), (28, -25), (42, -25), (42, 25), (28, 25), (28, 19), (-52, 25), (-62, 12), (-62, -12)], a, x, y)]


# The muzzle in the corner, and what comes out of it opening like a fan.
SHRAPNEL = [turned([(-46, -24), (8, -20), (8, -27), (22, -27), (22, 27), (8, 27), (8, 20), (-46, 24)], 45, 50, 50)]
SHRAPNEL += [needle(a, near, far, w) for a, near, far, w in ((45, 46, 212, 8), (31, 48, 190, 7), (59, 48, 190, 7), (17, 50, 172, 6.5), (73, 50, 172, 6.5), (4, 54, 146, 5.5), (86, 54, 146, 5.5))]
# Three balls on their way, one behind the other, each with its tail.
RAPID = barrel(70, 128, 0)
for x, r in ((138, 13), (180, 16), (228, 20)): RAPID.append(disc(x, 128, r))
for y, x0, x1 in ((178, 118, 226), (78, 118, 226), (204, 146, 204), (52, 146, 204)): RAPID.append([(x0, y - 2), (x1, y - 6), (x1 + 8, y), (x1, y + 6), (x0, y + 2)])
# A beam shod with iron runs into something.
RAM = [[(22, 112), (138, 112), (138, 144), (22, 144)], [(146, 98), (160, 98), (160, 158), (146, 158)], [(168, 102), (190, 102), (214, 116), (220, 128), (214, 140), (190, 154), (168, 154)]]
RAM += [turned([(20, -4), (54, -1), (54, 1), (20, 4)], a, 206, 128) for a in (-78, -42, 42, 78)]
RAM += [[(x0, y - 4), (x1, y - 4), (x1, y + 4), (x0, y + 4)] for y, x0, x1 in ((184, 44, 118), (72, 44, 118), (208, 74, 118), (48, 74, 118))]


def curve(*stops, n=10):
    """Through the corners given, each stretch bent towards the point between two of them."""
    pts = [stops[0]]
    for b, c in zip(stops[1::2], stops[2::2]):
        a = pts[-1]
        pts += [((1 - t) ** 2 * a[0] + 2 * t * (1 - t) * b[0] + t * t * c[0], (1 - t) ** 2 * a[1] + 2 * t * (1 - t) * b[1] + t * t * c[1]) for t in (k / n for k in range(1, n + 1))]
    return pts


# A ball in flight, its fire streaming behind it.
BALL = (166, 90)
FIRE = [disc(*BALL, 45)]
FIRE += [curve((196, 142), (204, 196), (152, 236), (158, 198), (130, 182), (126, 214), (74, 230), (92, 192), (82, 162), (62, 182), (20, 180), (54, 152), (62, 122), (48, 112), (22, 94), (66, 92), (112, 62))
         + [(BALL[0] + 60 * math.cos(math.radians(a)), BALL[1] + 60 * math.sin(math.radians(a))) for a in range(206, 59, -6)]]


def draw(name, shapes, out):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    m = bpy.data.materials.new("white"); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); e = t.nodes.new("ShaderNodeEmission"); o = t.nodes.new("ShaderNodeOutputMaterial"); t.links.new(e.outputs[0], o.inputs[0])
    for i, pts in enumerate(shapes):
        me = bpy.data.meshes.new("s"); me.from_pydata([(x / 256 - .5, y / 256 - .5, i * 1e-4) for x, y in pts], [], [list(range(len(pts)))]); me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("s", me))
    c = bpy.data.objects.new("eye", bpy.data.cameras.new("eye")); c.data.type = "ORTHO"; c.data.ortho_scale = 1; c.location = (0, 0, 2); sc.collection.objects.link(c); sc.camera = c
    sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 32; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; sc.render.filepath = f"{out}/{name}.png"; bpy.ops.render.render(write_still=True)


out = sys.argv[sys.argv.index("--") + 1]; draw("CannonShrapnel", SHRAPNEL, out); draw("CannonRapidFire", RAPID, out); draw("IronShodRam", RAM, out); draw("IncendiaryShot", FIRE, out)
