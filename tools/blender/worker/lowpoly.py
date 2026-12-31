"""lowpoly.py - from the solids to the mesh the game draws: what is hidden goes, the rest is thinned out (Blender)."""
import numpy as np, time
import bpy
from sdf import *


def hidden(V, T, others, margin=.004):
    """Faces all of whose corners lie this deep inside another solid."""
    d = np.full(len(V), np.inf, F)
    for f, (lo, hi) in others:
        q = np.all((V > lo - .01) & (V < hi + .01), 1)
        if q.any(): d[q] = np.minimum(d[q], f(V[q]))
    return (d[T] < -margin).all(1)


def thinned(V, T, tris, sym=False, keep=None):
    """The mesh with about so many faces left (Blender's Decimate, collapsing edges)."""
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("m"); me.from_pydata(V.tolist(), [], T.tolist()); me.update(); ob = bpy.data.objects.new("m", me); bpy.context.scene.collection.objects.link(ob)
    md = ob.modifiers.new("d", "DECIMATE"); md.decimate_type = "COLLAPSE"; md.ratio = min(1., tris / max(len(T), 1)); md.use_collapse_triangulate = True
    if sym: md.use_symmetry = True; md.symmetry_axis = "X"
    dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh(); m2.calc_loop_triangles(); n = len(m2.vertices); v = np.empty(n * 3, np.float32); m2.vertices.foreach_get("co", v)
    t = np.empty(len(m2.loop_triangles) * 3, np.int32); m2.loop_triangles.foreach_get("vertices", t); out = v.reshape(-1, 3).copy(), t.reshape(-1, 3).copy(); ev.to_mesh_clear(); return out


def welded(V, T):
    """Without the corners no face uses."""
    used = np.unique(T); m = np.full(len(V), -1); m[used] = np.arange(len(used)); return V[used], m[T].astype(np.int32)


def normals(V, T):
    """Smooth normals: every face weighs in by its angle at the corner."""
    n = np.zeros_like(V, dtype=np.float64); a, b, c = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]; fn = np.cross(b - a, c - a); fl = np.linalg.norm(fn, axis=1, keepdims=True); fn = fn / np.maximum(fl, 1e-20)
    for i in range(3):
        p, q, r = V[T[:, i]], V[T[:, (i + 1) % 3]], V[T[:, (i + 2) % 3]]; u = q - p; w = r - p; ang = np.arccos(np.clip((u * w).sum(1) / np.maximum(np.linalg.norm(u, axis=1) * np.linalg.norm(w, axis=1), 1e-20), -1, 1)); np.add.at(n, T[:, i], fn * ang[:, None])
    return (n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-20)).astype(F)
