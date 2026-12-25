"""Measures every build from the real game camera: old stone still visible, likeness to neighbours, growth per level, heights, plot limits."""
import ctypes, json, sys
from look import *
import numpy as np, cv2
LIB = ctypes.CDLL("<work>/shapes/raster.so"); N, FV, TG = 480, 28.0, np.array([0, 0, 4.35])
PE = json.load(open("<work>/data/peers.json"))
def poly(s, n=N):
    m = np.zeros((n, n), np.uint8); cv2.fillPoly(m, [np.array([[int(v)*n//480 for v in p.split(",")] for p in q.split()]) for q in s.split(" | ")], 255); return m
def tri_ids(col):
    """1 = old floor, 2 = old stone, 3 = everything added."""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); T, I = [], []
    for o in col.all_objects:
        if o.type != 'MESH': continue
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); k = len(me.loop_triangles)
        if not k: continue
        v = np.empty(len(me.vertices)*3); me.vertices.foreach_get("co", v); t = np.empty(k*3, int); me.loop_triangles.foreach_get("vertices", t); M = np.array(e.matrix_world); v = v.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
        old = o["mat"] in ("mega", "megadark"); T.append(v[t].reshape(-1, 9)); I.append(np.full(k, (1 if "floor" in o.users_collection[0].name else 2) if old else 3, np.uint8)); e.to_mesh_clear()
    return np.concatenate(T).astype(np.float32), np.concatenate(I)
def raster(T, I, az=AZ, n=N, fov=FV, tgt=TG, zoom=ZOOM):
    a, p = math.radians(az), math.radians(tilt(zoom)); d = np.array([math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), math.sin(p)]); f = -d; r = np.cross(f, [0, 0, 1]); r /= np.linalg.norm(r); u = np.cross(r, f)
    c = np.concatenate([tgt + d*zoom, r, u, f]).astype(np.float32); out = np.zeros((n, n), np.uint8); zb = np.zeros((n, n), np.float32); pt = lambda x: x.ctypes.data_as(ctypes.c_void_p)
    LIB.raster(pt(T), pt(I), len(T), pt(c), ctypes.c_float(n/2/math.tan(math.radians(fov/2))), n, pt(out), pt(zb)); return out
def norm(m, a=22000):
    ys, xs = np.nonzero(m); s = (a/len(xs))**.5; return cv2.warpAffine((m > 0).astype(np.uint8)*255, np.array([[s, 0, 240-s*xs.mean()], [0, s, 240-s*ys.mean()]]), (N, N), flags=cv2.INTER_AREA) > 127
iou = lambda a, b: float((a & b).sum()/(a | b).sum())
STATES = [("site", 1), ("age0", 1)] + [(c, L) for c in ("al", "ru", "fe") for L in (1, 2, 3)]
if __name__ == "__main__":
    P = {c: {k: norm(poly(s)) for k, s in d.items()} for c, d in PE.items()}; res = {}
    for k in (sys.argv[1] if len(sys.argv) > 1 else "ABCD"):
        R = {}; M = {}
        for st, L in STATES:
            bpy.ops.wm.read_factory_settings(use_empty=True); T, I = tri_ids(scene(k, st, L)); V9 = T.reshape(-1, 3); up = T[(T.reshape(-1, 3, 3)[:, :, 2] >= -.001).all(1)].reshape(-1, 3); im = [raster(T, I, AZ + 45*q) for q in range(8)]; M[st, L] = [x > 0 for x in im]
            old = [float((x == 2).sum()/max(1, (x >= 2).sum())) for x in im]; g = V9[V9[:, 2] > .02]
            R[f"{st}{L}"] = dict(old=round(old[0], 3), old8=[round(o, 2) for o in old], h=round(float(V9[:, 2].max()), 2), x=[round(float(g[:, 0].min()), 2), round(float(g[:, 0].max()), 2)], y=[round(float(g[:, 1].min()), 2), round(float(g[:, 1].max()), 2)], tris=len(T))
        for c in ("al", "ru", "fe"):
            q = norm(M[c, 3][0]); lk = {n: round(iou(q, p), 2) for n, p in P[c].items()}; w = max(lk, key=lk.get)
            R[c] = dict(like=lk[w], who=w, up=[round(1-iou(M[c, a][0], M[c, a+1][0]), 3) for a in (1, 2)])
        nn = {c: norm(M[c, 3][0]) for c in ("al", "ru", "fe")}; R["cultures"] = {a+"-"+b: round(iou(nn[a], nn[b]), 2) for a, b in (("al", "ru"), ("al", "fe"), ("ru", "fe"))}; res[k] = R
        print("==", k, ruins.NAMES[k][0]); print("  old stone visible, default view:", {s: R[s]["old"] for s in ("age01", "al1", "al3", "ru1", "ru3", "fe1", "fe3")}); print("  old stone, mean of 8 turns at L3:", {c: round(sum(R[c+"3"]["old8"])/8, 2) for c in ("al", "ru", "fe")}, " worst:", {c: min(R[c+"3"]["old8"]) for c in ("al", "ru", "fe")})
        print("  closest neighbour:", {c: (R[c]["who"], R[c]["like"]) for c in ("al", "ru", "fe")}, " cultures alike:", R["cultures"], " growth:", {c: R[c]["up"] for c in ("al", "ru", "fe")})
        print("  heights:", {s: R[s]["h"] for s in ("site1", "age01", "al1", "al2", "al3", "ru1", "ru2", "ru3", "fe1", "fe2", "fe3")}); print("  over the plot:", {s: (v["x"], v["y"]) for s, v in R.items() if "x" in v and max(-v["x"][0], v["x"][1], -v["y"][0], v["y"][1]) > 5.02}, flush=True)
    old = json.load(open("<work>/data/tests.json")) if os.path.exists("<work>/data/tests.json") else {}; old.update(res); json.dump(old, open("<work>/data/tests.json", "w"))
