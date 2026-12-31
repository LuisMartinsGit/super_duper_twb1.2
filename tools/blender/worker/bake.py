"""bake.py - the sheets: where each texel lies on the sculpture, which way the sculpture looks there, and how much
of the sky it sees. From that the normal map and the light that is painted into the colour.

Nothing is traced against meshes: a texel is brought onto the solid itself along the game mesh's normal, and the
solid says which way it looks."""
import numpy as np
import xatlas, bpy
from scipy.ndimage import map_coordinates, distance_transform_edt
from sdf import *
import raster


def unwrap(parts, density, size, padding=5):
    """parts: {name: (V, T)} -> {name: (V, T, UV, which corner each was)} with corners doubled along the seams; all on one sheet."""
    at = xatlas.Atlas(); names = list(parts)
    for n in names: at.add_mesh((parts[n][0] * density.get(n, 1.)).astype(np.float32), parts[n][1].astype(np.uint32))
    co = xatlas.ChartOptions(); po = xatlas.PackOptions(); po.resolution = size; po.padding = padding; po.bilinear = True; po.blockAlign = False; po.bruteForce = False; co.max_iterations = 2; co.max_cost = 3.0
    at.generate(co, po); assert at.atlas_count == 1, at.atlas_count; out = {}
    for i, n in enumerate(names):
        vm, idx, uv = at[i]; out[n] = (parts[n][0][vm], idx.astype(np.int32), uv.astype(np.float32), vm.astype(np.int64))
    return out, (at.width, at.height, at.chart_count, at.utilization)


def tangents(V, T, N, UV):
    """MikkTSpace, as Unity will work it out: per corner of the mesh a tangent and the side its bitangent is on."""
    bpy.ops.wm.read_factory_settings(use_empty=True); me = bpy.data.meshes.new("t"); me.from_pydata(V.tolist(), [], T.tolist()); uv = me.uv_layers.new(name="UVMap"); li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li)
    uv.data.foreach_set("uv", UV[li].astype(np.float32).ravel()); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set_from_vertices(N.tolist()); me.update(); me.calc_tangents(uvmap="UVMap")
    t = np.empty(len(me.loops) * 3, np.float32); me.loops.foreach_get("tangent", t); s = np.empty(len(me.loops), np.float32); me.loops.foreach_get("bitangent_sign", s); tv = np.zeros((len(V), 3), np.float32); sv = np.ones(len(V), np.float32)
    tv[li] = t.reshape(-1, 3); sv[li] = s; return tv, sv


def texels(T, UV, W, H):
    """Which face each texel of the sheet lies on, and where on it."""
    ids, _, bc = raster._fill((UV[:, 0] * W).astype(np.float32), ((1 - UV[:, 1]) * H).astype(np.float32), np.zeros(len(UV), np.float32), T.astype(np.int32), W, H); return ids, bc


def on(ids, bc, T, *arrays):
    """Values of the corners at the texels that lie on a face."""
    q = ids >= 0; t = T[ids[q]]; w1 = bc[q][:, 0:1]; w2 = bc[q][:, 1:2]; w0 = 1 - w1 - w2; return q, [a[t[:, 0]] * w0 + a[t[:, 1]] * w1 + a[t[:, 2]] * w2 for a in arrays]


def seat(f, P, N, reach=.03, n=9, steps=13):
    """Each place brought onto the solid along its normal: (place, how far it went, how well it sits). The solid's field
    is looked at all along the way and the crossing nearest to the place is closed in on by halving, so that a field
    that is no true distance (strokes, torn hems) is followed as well as one that is."""
    ts = np.linspace(-reach, reach, steps).astype(F); vals = np.stack([f(P + N * t) for t in ts], 1); sg = np.sign(vals); cross = sg[:, :-1] * sg[:, 1:] <= 0; tm = (ts[:-1] + ts[1:]) / 2
    cost = np.where(cross, np.abs(tm)[None], np.inf); k = cost.argmin(1); ok = np.isfinite(cost[np.arange(len(P)), k]); lo = ts[k].copy(); hi = ts[k + 1].copy(); flo = vals[np.arange(len(P)), k]
    for _ in range(n): mid = (lo + hi) / 2; fm = f(P + N * mid[:, None]); same = np.sign(fm) == np.sign(flo); lo = np.where(same, mid, lo); flo = np.where(same, fm, flo); hi = np.where(same, hi, mid)
    t = np.where(ok, (lo + hi) / 2, 0).astype(F); S = P + N * t[:, None]; return S, t, np.where(ok, np.abs(f(S)), 1.).astype(F)


def packed(n, N, Tn, sg):
    """A normal in the frame the game builds at the texel from the mesh's normal and tangent."""
    B = np.cross(N, Tn) * sg[:, None]; M = np.stack([Tn, B, N], 2).astype(np.float64); bad = np.abs(np.linalg.det(M)) < 1e-6
    if bad.any():                                                           # a face with no room on the sheet has no tangent: any frame about its normal will do there
        Nb = N[bad].astype(np.float64); Nb /= np.maximum(np.linalg.norm(Nb, axis=1, keepdims=True), 1e-12); a = np.where(np.abs(Nb[:, :1]) < .9, [[1., 0, 0]], [[0, 1., 0]]); T2 = np.cross(a, Nb); T2 /= np.linalg.norm(T2, axis=1, keepdims=True); M[bad] = np.stack([T2, np.cross(Nb, T2), Nb], 2)
    c = np.linalg.solve(M, n.astype(np.float64)[..., None])[..., 0]
    c[~np.isfinite(c).all(1)] = (0., 0., 1.); c[:, 2] = np.maximum(c[:, 2], .05); c /= np.linalg.norm(c, axis=1, keepdims=True); return (c * .5 + .5).astype(F)       # where even that fails (a face without area), the mesh's own normal


class Space:
    """The whole man as one field on a grid: for the light that reaches a place."""
    def __init__(s, fields, lo, hi, h=.004):
        def union(p):
            d = np.full(len(p), 1e3, F)
            for f, (a, b) in fields:
                c = (a + b) / 2; e = (b - a) / 2 + .06; q = np.all(np.abs(p - c) < e, 1)
                if q.any(): d[q] = np.minimum(d[q], f(p[q]))
                far = ~q; d[far] = np.minimum(d[far], L(np.maximum(np.abs(p[far] - c) - (e - .06), 0)) + F(.02))
            return d
        s.vol, s.lo, s.h = volume(union, lo, hi, h, coarse=2, slack=30.); s.lo = np.asarray(s.lo, F)
    def __call__(s, p): return map_coordinates(s.vol, ((p - s.lo) / s.h).T, order=1, mode="nearest").astype(F)

    def occlusion(s, P, n, steps=(.008, .018, .04, .08, .14), weights=(.22, .24, .22, .18, .14)):
        """0 in the open, towards 1 in a corner."""
        o = np.zeros(len(P), F)
        for h, w in zip(steps, weights): o += w * np.clip((h - s(P + n * F(h))) / h, 0, 1)
        return o

    def sky(s, P, n, to=(0, 1, .25), reach=.45, steps=14, soft=5.):
        """How much of the light from above gets there: 1 open, 0 under a roof."""
        l = unit(to); v = np.ones(len(P), F); t = np.full(len(P), .012, F); p0 = P + n * F(.006)
        for _ in range(steps):
            d = s(p0 + l * t[:, None]); live = t < reach; v = np.where(live, np.minimum(v, np.clip(soft * d / t, 0, 1)), v); t = t + np.maximum(d, F(.012))
        return v


def fill(img, got, grow=8):
    """Texels beside an island take the island's nearest colour, so that no seam shows a rim."""
    d, (iy, ix) = distance_transform_edt(~got, return_indices=True); q = (d > 0) & (d <= grow); out = img.copy(); out[q] = img[iy[q], ix[q]]; return out
