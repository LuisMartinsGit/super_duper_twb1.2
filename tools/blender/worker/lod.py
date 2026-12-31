"""lod.py - the second, lighter mesh of a look: the first one thinned out in Blender, on the same sheets."""
import sys
import numpy as np
import bpy
from scipy.spatial import cKDTree
import wpaths as paths
import unit as U, lowpoly


def lower(m, share):
    """A U.Mesh with about `share` of its faces: same sheet, the weights of the nearest corners of the first."""
    key = np.round(m.pos / 1e-5).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); P = m.pos[first]; T = inv[m.idx]; ok = (T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2]); T = T[ok]; cuv = m.uv[m.idx[ok]]
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("m"); me.from_pydata(P.tolist(), [], T.tolist()); assert len(me.polygons) == len(T), (len(me.polygons), len(T)); uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", cuv.astype(np.float32).ravel()); me.update()
    ob = bpy.data.objects.new("m", me); bpy.context.scene.collection.objects.link(ob); md = ob.modifiers.new("d", "DECIMATE"); md.decimate_type = "COLLAPSE"; md.ratio = float(share); md.use_collapse_triangulate = True
    dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh(); m2.calc_loop_triangles(); nv = len(m2.vertices); v = np.empty(nv * 3, np.float32); m2.vertices.foreach_get("co", v); v = v.reshape(-1, 3).astype(np.float64)
    nt = len(m2.loop_triangles); t = np.empty(nt * 3, np.int32); m2.loop_triangles.foreach_get("vertices", t); t = t.reshape(-1, 3); lt = np.empty(nt * 3, np.int32); m2.loop_triangles.foreach_get("loops", lt); luv = np.empty(len(m2.loops) * 2, np.float32); m2.uv_layers[0].data.foreach_get("uv", luv); cu = luv.reshape(-1, 2)[lt].reshape(-1, 3, 2)
    N = lowpoly.normals(v.astype(np.float32), t); k = np.concatenate([t.reshape(-1, 1), np.round(cu.reshape(-1, 2) * 16384)], 1).astype(np.int64); _, f2, i2 = np.unique(k, axis=0, return_index=True, return_inverse=True); i2 = i2.ravel(); vi = t.ravel()[f2]
    pos = v[vi]; _, near = cKDTree(m.pos).query(pos); ev.to_mesh_clear(); return U.Mesh(pos, N[vi], cu.reshape(-1, 2)[f2], m.ji[near], m.jw[near], i2.reshape(-1, 3))
