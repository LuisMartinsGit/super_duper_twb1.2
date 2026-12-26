"""Which pieces have their faces the wrong way round, so that they would look hollow: their volume, measured from their own middle, comes out less than nothing.
usage: turned.py <names> prints them and writes them into <work>/data_heavy/flips.json, where scene9.py turns them; copy that file back to data/flips.json to keep them."""
import sys, json, os
import scene9, numpy as np, bpy
def wrong(st, L):
    f = f"{st}{L}"; d = json.load(open(scene9.FLIP)) if os.path.exists(scene9.FLIP) else {}; d.pop(f, None); json.dump(d, open(scene9.FLIP, "w")); out = []; col = scene9.scene("A", st, L); dg = bpy.context.evaluated_depsgraph_get()
    for o in [o for o in col.all_objects if o.type == "MESH"]:
        e = o.evaluated_get(dg); m = e.to_mesh(); m.calc_loop_triangles(); n = len(m.loop_triangles)
        if not n: e.to_mesh_clear(); continue
        v = np.empty(3*len(m.vertices)); m.vertices.foreach_get("co", v); v = v.reshape(-1, 3); M = np.array(o.matrix_world); v = v @ M[:3, :3].T + M[:3, 3]; ix = np.empty(3*n, np.int32); m.loop_triangles.foreach_get("vertices", ix); T = v[ix.reshape(-1, 3)]; T = T - T.reshape(-1, 3).mean(0); c = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); a = np.linalg.norm(c, axis=1).sum()/2; vol = (T[:, 0]*c).sum()/6; e.to_mesh_clear()
        if vol < -2e-3*a**1.5: out.append([o.name.split(".")[0], *[round(float(x), 1) for x in scene9.box_of(o)]])
    return f, out
if __name__ == "__main__":
    d = json.load(open(scene9.FLIP)) if os.path.exists(scene9.FLIP) else {}
    for n in sys.argv[1].split(","): f, o = wrong(n[:-1], int(n[-1])); d = json.load(open(scene9.FLIP)); d[f] = o; json.dump(d, open(scene9.FLIP, "w")); print(f, len(o), "turned:", *sorted({x[0] for x in o}), sep="\n   ")
