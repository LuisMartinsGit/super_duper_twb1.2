"""cyc.py - pictures of the finished game mesh with its sheets, by Blender's Cycles: sun, sky and grass as in a match."""
import math, os
import numpy as np
import bpy
from mathutils import Vector


def scene(objs, sun=(-.5, .9, .65), samples=28, studio=True):
    """objs: [dict(V, T, UV, colour=png, normal=png or None, rough=.7)] in the unit's axes (Y up, +Z ahead)."""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
    sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"; sc.render.film_transparent = False; sw = lambda p: (float(p[0]), float(-p[2]), float(p[1]))
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.70, .73, .78, 1) if studio else (.62, .72, .95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .85
    sd = bpy.data.lights.new("sun", "SUN"); sd.energy = 3.2; sd.angle = math.radians(6); sd.color = (1., .95, .86); so = bpy.data.objects.new("sun", sd); sc.collection.objects.link(so); d = Vector(sw(sun)).normalized(); so.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    g = bpy.data.meshes.new("ground"); g.from_pydata([(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)], [], [(0, 1, 2, 3)]); go = bpy.data.objects.new("ground", g); sc.collection.objects.link(go); gm = bpy.data.materials.new("ground"); gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.20, .21, .22, 1) if studio else (.115, .165, .055, 1); gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1.; g.materials.append(gm)
    for k, o in enumerate(objs):
        me = bpy.data.meshes.new(f"m{k}"); me.from_pydata([sw(p) for p in o["V"]], [], o["T"].tolist()); uv = me.uv_layers.new(name="UVMap"); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); uv.data.foreach_set("uv", o["UV"][li].astype(np.float32).ravel())
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.update()
        if o.get("N") is not None: me.normals_split_custom_set_from_vertices([sw(n) for n in o["N"]])        # the game's own normals: smooth across the sheet's seams
        ob = bpy.data.objects.new(f"m{k}", me); sc.collection.objects.link(ob); m = bpy.data.materials.new(f"m{k}"); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes["Principled BSDF"]
        im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(o["colour"]); nt.links.new(im.outputs["Color"], bs.inputs["Base Color"]); bs.inputs["Roughness"].default_value = o.get("rough", .72)
        if o.get("normal"):
            ni = nt.nodes.new("ShaderNodeTexImage"); ni.image = bpy.data.images.load(o["normal"]); ni.image.colorspace_settings.name = "Non-Color"; nm = nt.nodes.new("ShaderNodeNormalMap"); nm.uv_map = "UVMap"; nt.links.new(ni.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], bs.inputs["Normal"])
        me.materials.append(m)
    cd = bpy.data.cameras.new("cam"); co = bpy.data.objects.new("cam", cd); sc.collection.objects.link(co); sc.camera = co; return sc


def shoot(sc, target, yaw, pitch, dist, w, h, path, fov=24):
    y, p = math.radians(yaw), math.radians(pitch); back = np.array([math.sin(y) * math.cos(p), math.sin(p), math.cos(y) * math.cos(p)]); eye = np.asarray(target, float) + back * dist; sw = lambda q: Vector((float(q[0]), float(-q[2]), float(q[1])))
    co = sc.camera; co.location = sw(eye); co.rotation_euler = (sw(target) - sw(eye)).to_track_quat("-Z", "Y").to_euler(); co.data.sensor_fit = "VERTICAL"; co.data.angle = math.radians(fov); sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.resolution_percentage = 100
    sc.render.filepath = path; sc.render.image_settings.file_format = "PNG"; bpy.ops.render.render(write_still=True)
