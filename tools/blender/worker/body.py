"""body.py - the posed man as the things the rest of the work asks of him: his surface, coarse and fine; a field of
distances to it, which everything he wears is modelled from; and which of the game's bones moves each place of him."""
import os, pickle, sys
import numpy as np
from numba import njit, prange
import wpaths as paths, human as H, pose

HERE = paths.HERE; WORK = paths.WORK
F = np.float32
STEP = .003                                                               # of the field's grid
BLURS = (.005, .010, .020, .035)                                          # how far cloth bridges his hollows: one field for each


@njit(cache=True)
def _tri(p, a, b, c):
    """The nearest place of a triangle to p: (distance squared, and where on it as shares of b and c)."""
    ab = b - a; ac = c - a; ap = p - a; d1 = ab @ ap; d2 = ac @ ap
    if d1 <= 0 and d2 <= 0: return ap @ ap, 0., 0.
    bp = p - b; d3 = ab @ bp; d4 = ac @ bp
    if d3 >= 0 and d4 <= d3: return bp @ bp, 1., 0.
    vc = d1 * d4 - d3 * d2
    if vc <= 0 and d1 >= 0 and d3 <= 0:
        v = d1 / (d1 - d3); q = ap - v * ab; return q @ q, v, 0.
    cp = p - c; d5 = ab @ cp; d6 = ac @ cp
    if d6 >= 0 and d5 <= d6: return cp @ cp, 0., 1.
    vb = d5 * d2 - d1 * d6
    if vb <= 0 and d2 >= 0 and d6 <= 0:
        w = d2 / (d2 - d6); q = ap - w * ac; return q @ q, 0., w
    va = d3 * d6 - d5 * d4
    if va <= 0 and (d4 - d3) >= 0 and (d5 - d6) >= 0:
        w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); q = p - (b + w * (c - b)); return q @ q, 1. - w, w
    den = 1. / (va + vb + vc); v = vb * den; w = vc * den; q = ap - v * ab - w * ac; return q @ q, v, w


@njit(cache=True, parallel=True)
def _closest(P, V, T, ptr, adj, cand):
    n = len(P); od = np.empty(n, np.float64); ot = np.empty(n, np.int32); ob = np.empty((n, 2), np.float64)
    for q in prange(n):
        best = 1e30; bt = -1; b1 = 0.; b2 = 0.
        for k in range(cand.shape[1]):
            v = cand[q, k]
            for e in range(ptr[v], ptr[v + 1]):
                t = adj[e]; d, s1, s2 = _tri(P[q], V[T[t, 0]], V[T[t, 1]], V[T[t, 2]])
                if d < best: best = d; bt = t; b1 = s1; b2 = s2
        od[q] = np.sqrt(best); ot[q] = bt; ob[q, 0] = b1; ob[q, 1] = b2
    return od, ot, ob


class Surface:
    """A mesh that can be asked for its nearest place."""
    def __init__(s, V, T, **more):
        from scipy.spatial import cKDTree
        s.V = np.ascontiguousarray(V, np.float64); s.T = np.ascontiguousarray(T, np.int32); s.more = more; order = np.argsort(s.T.ravel(), kind="stable"); s.adj = (order // 3).astype(np.int32)
        s.ptr = np.concatenate([[0], np.cumsum(np.bincount(s.T.ravel(), minlength=len(s.V)))]).astype(np.int64); s.tree = cKDTree(s.V)
    def nearest(s, P, k=3):
        """(how far, which face, shares of its second and third corner)."""
        P = np.ascontiguousarray(P, np.float64); _, c = s.tree.query(P, k=k, workers=-1); return _closest(P, s.V, s.T, s.ptr, s.adj, np.ascontiguousarray(c.reshape(len(P), -1), np.int64))
    def at(s, t, b, a):
        """A value of the corners (or of each face's corners, if a has one row per face corner) at places on faces."""
        w0 = (1 - b[:, 0] - b[:, 1])[:, None]; w1 = b[:, 0:1]; w2 = b[:, 1:2]
        if a.shape[0] == len(s.T) and a.ndim == 3: return a[t, 0] * w0 + a[t, 1] * w1 + a[t, 2] * w2
        tt = s.T[t]; return a[tt[:, 0]] * w0 + a[tt[:, 1]] * w1 + a[tt[:, 2]] * w2


@njit(cache=True)
def _inside(X, Y, Z, T, nx, ny, nz, x0, y0, z0, h):
    """Which of a grid's places lie inside a closed mesh: every line along z counts the faces it has gone through."""
    cnt = np.zeros((nx, ny), np.int32); hits = np.zeros(1, np.float32); start = np.zeros((nx, ny), np.int64)
    for run in range(2):
        if run == 1:
            tot = 0
            for i in range(nx):
                for j in range(ny): start[i, j] = tot; tot += cnt[i, j]; cnt[i, j] = 0
            hits = np.zeros(tot, np.float32)
        for t in range(len(T)):
            a, b, c = T[t]; ax, ay, bx, by, cx, cy = X[a], Y[a], X[b], Y[b], X[c], Y[c]; ar = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
            if ar == 0: continue
            i0 = max(int(np.ceil((min(ax, bx, cx) - x0) / h)), 0); i1 = min(int(np.floor((max(ax, bx, cx) - x0) / h)), nx - 1); j0 = max(int(np.ceil((min(ay, by, cy) - y0) / h)), 0); j1 = min(int(np.floor((max(ay, by, cy) - y0) / h)), ny - 1)
            for i in range(i0, i1 + 1):
                px = x0 + i * h
                for j in range(j0, j1 + 1):
                    py = y0 + j * h; w1 = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / ar; w2 = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / ar; w0 = 1 - w1 - w2
                    if w0 < 0 or w1 < 0 or w2 < 0: continue
                    if run == 1: hits[start[i, j] + cnt[i, j]] = w0 * Z[a] + w1 * Z[b] + w2 * Z[c]
                    cnt[i, j] += 1
    ins = np.zeros((nx, ny, nz), np.bool_)
    for i in range(nx):
        for j in range(ny):
            n = cnt[i, j]
            if n < 2: continue
            zs = np.sort(hits[start[i, j]:start[i, j] + n])
            for k in range(0, n - 1, 2):
                a = max(int(np.ceil((zs[k] - z0) / h)), 0); b = min(int(np.floor((zs[k + 1] - z0) / h)), nz - 1)
                for m in range(a, b + 1): ins[i, j, m] = True
    return ins


def distances(S, lo, hi, h, band=.036):
    """The signed distance to a closed surface on a grid: exact near it, to the nearest grid place farther off."""
    from scipy.ndimage import distance_transform_edt, median_filter
    lo = np.asarray(lo, float) + (1.234e-5, 2.345e-5, 3.456e-5); n = np.ceil((np.asarray(hi) - lo) / h).astype(int) + 1; V = S.V
    ins = _inside(V[:, 0].copy(), V[:, 1].copy(), V[:, 2].copy(), S.T, n[0], n[1], n[2], lo[0], lo[1], lo[2], h); ins = median_filter(ins.astype(np.uint8), size=3).astype(bool)
    d = np.where(ins, -(distance_transform_edt(ins) - .5), distance_transform_edt(~ins) - .5).astype(F) * F(h); near = np.argwhere(np.abs(d) < band)
    e, _, _ = S.nearest(lo + near * h, k=2); d[near[:, 0], near[:, 1], near[:, 2]] = np.where(ins[near[:, 0], near[:, 1], near[:, 2]], -e, e); return d, lo


class Field:
    """A grid of values that can be asked anywhere."""
    order = 1
    def __init__(s, vol, lo, h): s.vol, s.lo, s.h = vol, np.asarray(lo, np.float64), h; s.spl = None
    def __call__(s, p):
        from scipy.ndimage import map_coordinates, spline_filter
        c = ((np.asarray(p, np.float64) - s.lo) / s.h).T
        if Field.order == 1: return map_coordinates(s.vol, c, order=1, mode="nearest").astype(F)
        if s.spl is None: s.spl = spline_filter(s.vol, order=3, output=np.float32, mode="nearest")
        return map_coordinates(s.spl, c, order=3, mode="nearest", prefilter=False).astype(F)


def subdivided(V, Q, UVc, UVq, groups, levels):
    """Catmull-Clark in Blender: (places, faces, each face corner's place on the base sheet, normals, the groups there)."""
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("body"); me.from_pydata(V.tolist(), [], Q.tolist()); uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", UVc[UVq.ravel()].astype(np.float32).ravel()); me.update()
    ob = bpy.data.objects.new("body", me); bpy.context.scene.collection.objects.link(ob)
    for name, w in groups.items():
        g = ob.vertex_groups.new(name=name)
        for i in np.nonzero(w > 1e-4)[0]: g.add([int(i)], float(w[i]), "REPLACE")
    m = ob.modifiers.new("s", "SUBSURF"); m.levels = levels; m.subdivision_type = "CATMULL_CLARK"; m.uv_smooth = "PRESERVE_BOUNDARIES"; dg = bpy.context.evaluated_depsgraph_get(); em = ob.evaluated_get(dg).to_mesh(); em.calc_loop_triangles()
    nv = len(em.vertices); P = np.empty(nv * 3, np.float32); em.vertices.foreach_get("co", P); N = np.empty(nv * 3, np.float32); em.vertices.foreach_get("normal", N); nt = len(em.loop_triangles); T = np.empty(nt * 3, np.int32); em.loop_triangles.foreach_get("vertices", T)
    lt = np.empty(nt * 3, np.int32); em.loop_triangles.foreach_get("loops", lt); luv = np.empty(len(em.loops) * 2, np.float32); em.uv_layers[0].data.foreach_get("uv", luv); luv = luv.reshape(-1, 2)[lt].reshape(-1, 3, 2)
    names = [g.name for g in ob.vertex_groups]; G = {n: np.zeros(nv, F) for n in names}
    for v in em.vertices:
        for g in v.groups: G[names[g.group]][v.index] = g.weight
    return P.reshape(-1, 3).astype(np.float64), T.reshape(-1, 3), luv, N.reshape(-1, 3), G


def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def game_weights(V, W, bones):
    """The base rig's weights as the game skeleton's: (places, bones)."""
    ix = {b: i for i, b in enumerate(bones)}; out = np.zeros((len(V), len(bones)), F); torso = np.zeros(len(V), F)
    def add(src, dst):
        if src in W: i, w = W[src]; out[i, ix[dst]] += w
    for src in ("pelvis", "spine_01", "spine_02", "spine_03", "Root"):
        if src in W: i, w = W[src]; torso[i] += w
    y = V[:, 1]; s1 = smooth(y, 1.035, 1.155); s2 = smooth(y, 1.21, 1.33); out[:, ix["k_pelvis"]] += torso * (1 - s1); out[:, ix["k_spine"]] += torso * s1 * (1 - s2); out[:, ix["k_chest"]] += torso * s1 * s2
    add("neck_01", "k_neck"); add("head", "k_head")
    for a, b in (("l", "L"), ("r", "R")):
        for src, dst in (("clavicle", "k_clav"), ("upperarm", "k_uarm"), ("lowerarm", "k_farm"), ("hand", "k_hand"), ("thigh", "k_thigh"), ("calf", "k_shin"), ("foot", "k_foot"), ("ball", "k_foot")): add(f"{src}_{a}", f"{dst}_{b}")
        for f in pose.FINGERS + ("thumb",):
            for k in "123": add(f"{f}_0{k}_{a}", f"k_hand_{b}")
    return out / np.maximum(out.sum(1, keepdims=True), 1e-9)


def build(say=print):
    import skeleton; u = skeleton.unit()
    f = pose.fitted(say); nb = H.NBODY; V = f["V"][:nb]; Q = H.faces(); assert Q.max() < nb and (Q[:, 2] != Q[:, 3]).all(); Wg = game_weights(V, {b: (i[i < nb], w[i < nb]) for b, (i, w) in f["W"].items()}, u.bones)
    edges = np.sort(np.concatenate([Q[:, [0, 1]], Q[:, [1, 2]], Q[:, [2, 3]], Q[:, [3, 0]]]), 1); _, c = np.unique(edges, axis=0, return_counts=True); say("the body's edges with one face:", int((c == 1).sum()), "with more than two:", int((c > 2).sum()))
    fq = np.nonzero(H.BODY_FACES)[0]; scalpf = np.isin(fq, np.array(sorted(int(k) for k in H.RAW["uv_layers"]["scalp_solid"]))); scalp = np.zeros(nb, F); scalp[np.unique(Q[scalpf])] = 1.
    groups = {b: Wg[:, i] for i, b in enumerate(u.bones) if Wg[:, i].max() > 0}; groups["scalp"] = scalp
    for name, tg in (("brow", "eyebrows/eyebrows-trans-up"), ("lash", "eyes/r-eye-eyefold-angle-up")):
        if tg in H.RAW["targets"]: i, o = H.RAW["targets"][tg]; m = np.zeros(nb, F); k = i < nb; m[i[k]] = np.linalg.norm(o[k], axis=1); groups[name] = m / max(m.max(), 1e-9)
    out = dict(V=V, Q=Q, bones=list(u.bones), joints={k: (at(f["A"][k], h), at(f["A"][k], t)) for k, (h, t, _) in f["sk"].items() for at in (pose.at,)}, eyes={})
    out["marks"] = {g[6:]: f["V"][H.group(g)].mean(0) for g in H.RAW["vgroups"] if g.startswith("joint-") and ("eye" in g or "lid" in g or g in ("joint-mouth", "joint-jaw", "joint-head", "joint-head-2", "joint-neck"))}
    for g in ("helper-l-eye", "helper-r-eye"): e = f["V"][H.group(g)]; c = e.mean(0); out["eyes"][g[7]] = (c, float(np.linalg.norm(e - c, axis=1).mean()))
    for lv in (1, 2):
        P, T, UV, N, G = subdivided(V, Q, H.RAW["VT"], H.RAW["FT"][H.BODY_FACES], groups, lv); out[f"s{lv}"] = dict(V=P, T=T, UV=UV, N=N, G=G); say("level", lv, len(P), "places", len(T), "faces")
    S = Surface(out["s1"]["V"], out["s1"]["T"]); lo = S.V.min(0) - .13; hi = S.V.max(0) + .13; lo[1] = -.03; d, lo = distances(S, lo, hi, STEP); say("the field", d.shape, "inside", float((d < 0).mean()))
    from scipy.ndimage import gaussian_filter
    np.save(WORK + "body_d0.npy", d); dc = np.clip(d, -.12, .12)
    for b in BLURS: np.save(WORK + f"body_d{int(b * 1000)}.npy", gaussian_filter(dc, b / STEP, mode="nearest").astype(F)); say("blurred by", b)
    out["lo"] = lo; pickle.dump(out, open(WORK + "body.pkl", "wb"), 4); return out


class _Fields(dict):
    """The body's fields, each read when it is first asked for and left on disk (a stage that paints needs one, not five)."""
    def __missing__(s, k): s[k] = Field(np.load(WORK + f"body_d{k}.npy", mmap_mode="r"), _B["lo"], STEP); return s[k]


_B = None
def get():
    """The body, built once."""
    global _B
    if _B is None:
        _B = pickle.load(open(WORK + "body.pkl", "rb"))
        if "marks" not in _B: V = pose.standing(); _B["marks"] = {g[6:]: V[H.group(g)].mean(0) for g in H.RAW["vgroups"] if g.startswith("joint-") and ("eye" in g or "lid" in g or g in ("joint-mouth", "joint-jaw", "joint-head", "joint-head-2", "joint-neck"))}
        _B["field"] = _Fields()
    return _B


def B(p, blur=0): return get()["field"][blur](p)


if __name__ == "__main__":
    import time; t0 = time.time(); b = build(lambda *a: print(f"[{time.time() - t0:6.1f}]", *a, flush=True)); print({k: (v[0].round(3), v[1].round(3)) for k, v in b["joints"].items() if k in ("neck_01", "head", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "foot_l")}); print(b["eyes"])
    print({k: float(v.max()) for k, v in b["s1"]["G"].items()})
