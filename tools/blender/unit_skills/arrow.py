"""arrow.py - the arrow every bow shoots, and the crossbow's bolt (Blender 5.1, no window):

    blender -b --factory-startup --python arrow.py -- <out folder> [look]

Two objects, "Arrow" and "Bolt", without textures: the colour of every corner is in the mesh, and TWBArrow.shader thickens
them with the distance and draws a dark line round them, so that they are seen from afar, on snow as on dark earth. An
arrow has to be read in 60 pixels: a long shaft of plain ash, a broad dark steel head, large pale feathers with a dark
band. (A yellow shaft with a white end is a pencil; head and feathers that leave no bare shaft between them, a rocket.)
The point is ahead (Unity's +Z); its middle is where the simulation has it."""
import math, os, sys
import bpy
from mathutils import Vector as V

TAU = math.tau
B = lambda p: (-p[0], -p[2], p[1])                              # Unity to Blender
lin = lambda c: tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)
WOOD, HEAD, EDGE, BIND, FEATHER, BAND = (.54, .42, .30), (.30, .34, .41), (.72, .78, .86), (.22, .15, .11), (.95, .93, .90), (.24, .25, .31)


class Shape:
    def __init__(s, name): s.name = name; s.v, s.f, s.c, s.u = [], [], [], []

    def face(s, pts, cols, wide, out):
        """wide: 1 where the corner may be moved outwards when it is thickened (its normal says where to)."""
        q = [V(B(p)) for p in pts]; o = V(B(out)); idx = list(range(len(q)))
        if (q[1] - q[0]).cross(q[2] - q[0]).dot(o) < 0: idx.reverse()
        k = len(s.v); s.v += [q[i] for i in idx]; s.f.append([k + i for i in range(len(q))]); s.c.append([(*lin(cols[i]), 1.) for i in idx]); s.u.append([(wide[i], pts[i][2]) for i in idx])

    def turned(s, prof, n, col, wide=1.):
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            for i in range(n):
                a, b = TAU * i / n, TAU * (i + 1) / n; P = lambda r, z, t: (r * math.sin(t), r * math.cos(t), z); m = (a + b) / 2; pts = [P(r0, z0, a), P(r0, z0, b), P(r1, z1, b), P(r1, z1, a)]
                if r1 < 1e-5: pts = pts[:3]
                elif r0 < 1e-5: pts = [pts[0], pts[2], pts[3]]
                s.face(pts, [col] * len(pts), [wide] * len(pts), (math.sin(m), math.cos(m), .2))

    def make(s):
        import bmesh
        me = bpy.data.meshes.new(s.name); me.from_pydata([tuple(v) for v in s.v], [], s.f)
        c = me.color_attributes.new("Colour", "BYTE_COLOR", "CORNER"); c.data.foreach_set("color", [x for f in s.c for q in f for x in q]); u = me.uv_layers.new(name="UV0"); u.data.foreach_set("uv", [x for f in s.u for q in f for x in q])
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5); bm.to_mesh(me); bm.free()
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(50)); me.update(); ob = bpy.data.objects.new(s.name, me); bpy.context.scene.collection.objects.link(ob); return ob


def head(s, z0, z1, w, t):
    """A broad head: two edges and a ridge on either side."""
    for q in (-1, 1):
        for y in (-1, 1): s.face([(0, y * t, z0 + .05), (q * w, 0, z0), (0, 0, z1)], [HEAD, EDGE, EDGE], [1, 1, 1], (q * t, y * w, .2)); s.face([(0, y * t, z0 + .05), (q * w, 0, z0), (0, 0, z0 + .035)], [HEAD, HEAD, HEAD], [1, 1, 1], (0, y * .5, -1))


def feathers(s, z0, z1, h, many=3):
    """Vanes, a dark band across each."""
    for k in range(many):
        a = TAU * k / many + math.pi / many; d = V((math.sin(a), math.cos(a), 0)); n = V((math.cos(a), -math.sin(a), 0)); L = z1 - z0
        rows = [(z1, .0), (z1 - .30 * L, .52), (z1 - .56 * L, .84), (z1 - .72 * L, .94), (z0 - .05, 1.)]; cols = [FEATHER, FEATHER, FEATHER, BAND, FEATHER]
        for side in (-1, 1):
            for (za, ha), (zb, hb), c in zip(rows, rows[1:], cols[1:]):
                e = n * .004 * side; p = [d * .008 + V((0, 0, za)) + e, d * (.008 + h * ha) + V((0, 0, za)) + e, d * (.008 + h * hb) + V((0, 0, zb)) + e, d * .008 + V((0, 0, zb)) + e]
                if ha == 0: p = [p[0], p[2], p[3]]
                s.face([tuple(q) for q in p], [c] * len(p), [1] * len(p), tuple(n * side))


def arrow():
    s = Shape("Arrow"); s.turned([(.0, -.56), (.013, -.55), (.013, .40)], 6, WOOD); s.turned([(.0, -.585), (.016, -.58), (.016, -.55), (.013, -.54)], 6, BIND); s.turned([(.013, .34), (.017, .36), (.017, .41), (.0, .43)], 6, BIND)
    head(s, .38, .62, .054, .018); feathers(s, -.53, -.25, .068); return s


def bolt():
    s = Shape("Bolt"); s.turned([(.0, -.36), (.018, -.35), (.018, .24)], 6, WOOD); s.turned([(.018, .165), (.023, .185), (.023, .24), (.0, .25)], 6, BIND); head(s, .22, .43, .054, .026); feathers(s, -.33, -.12, .062); return s


def main(out, look):
    bpy.ops.wm.read_factory_settings(use_empty=True); obs = [arrow().make(), bolt().make()]; os.makedirs(out, exist_ok=True)
    for o in obs: print(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), "triangles", len(o.data.vertices), "corners", flush=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=out + "/Arrow.fbx", use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR")
    if not look: return
    sc = bpy.context.scene; m = bpy.data.materials.new("m"); m.use_nodes = True; t = m.node_tree; a = t.nodes.new("ShaderNodeAttribute"); a.attribute_name = "Colour"; t.links.new(a.outputs[0], t.nodes["Principled BSDF"].inputs[0])
    for i, o in enumerate(obs): o.data.materials.append(m); o.location = (.35 * i, 0, 0)
    l = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); l.data.energy = 3; l.rotation_euler = (.7, .3, .4); sc.collection.objects.link(l); w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.12, .15, .12, 1)
    c = bpy.data.objects.new("eye", bpy.data.cameras.new("eye")); sc.collection.objects.link(c); c.location = (1.2, -.9, 1.3); c.rotation_euler = (V((.17, 0, 0)) - c.location).to_track_quat("-Z", "Y").to_euler(); c.data.lens = 50; sc.camera = c
    sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.resolution_x, sc.render.resolution_y = 900, 520; sc.view_settings.view_transform = "Standard"; sc.render.filepath = out + "/arrow.png"; bpy.ops.render.render(write_still=True)


a = sys.argv[sys.argv.index("--") + 1:]; main(a[0], len(a) > 1)
