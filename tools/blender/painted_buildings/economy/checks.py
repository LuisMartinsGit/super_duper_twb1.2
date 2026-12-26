"""What these buildings have to keep, measured on their shapes: python3 make.py check
Inside the plot, also whatever turns; no higher than 6.5 m on 4 x 4 m; the base as deep as the steepest slope needs. And the Guild and the two mines against every version
of the node they stand round, in every land and at every turn: only the low masonry may touch it."""
import importlib, os
from collections import defaultdict
import numpy as np
from kit import K
from where import PROJECT, at, split
KEEP = dict(guild=(2., 6.5, 1.75), mine=(2., 6.5, 1.75), veilmine=(2., 6.5, 1.75), farm=(2., 6.5, 1.75), market=(3., 9., 2.5))      # half the plot, height, depth of the base
NODE = dict(guild=("Supplies", range(0, 360, 90)), mine=("Iron", range(0, 360, 15)), veilmine=("Veilstone", range(0, 360, 15)))      # supplies turn by quarters, iron and veilstone any way (ResourceNodeVisual.cs)
LANDS = ("Savannah", "Forest", "Citadel", "Volcano")
DEEP = .20                                                                                                  # so far a stone at the foot may stand in the node


def build(id): n, level = split(id); K.clear(); getattr(importlib.import_module(n), n)(level); return [p for p in K.pieces if p]


def reach(p):
    """The box of a piece, or of the round it makes if it turns."""
    q = p["T"].reshape(-1, 3)
    if p["mv"] < 0 or K.movers[p["mv"]]["kind"] != "spin": return q.min(0), q.max(0)
    m = K.movers[p["mv"]]; c, a = m["pivot"], m["axis"]; d = q - c; h = d @ a; r = np.linalg.norm(d - h[:, None]*a, axis=1); e = np.sqrt(np.maximum(0, 1 - a**2)); on = c + h[:, None]*a; return (on - r[:, None]*e).min(0), (on + r[:, None]*e).max(0)


def plot(id):
    half, high, deep = KEEP[split(id)[0]]; P = build(id); bad = defaultdict(float)
    for p in P:
        lo, hi = reach(p); o = max(*(hi[:2] - half), *(-lo[:2] - half)); k = f"{p['grp']}/{p['name']}"
        if o > .002: bad[k] = max(bad[k], o)
    top, low = max(p["T"][..., 2].max() for p in P), min(p["T"][..., 2].min() for p in P); wrong = max(bad.values(), default=0) > .015 or top > high or -low < deep - .005
    print(f"{id:10s}{top:5.2f} m high, base {-low:4.2f} deep, over the plot: " + (", ".join(f"{k} {v*100:.1f} cm" for k, v in sorted(bad.items(), key=lambda x: -x[1])[:4]) or "nothing") + ("   WRONG" if wrong else "")); return wrong


def nodes(kind):
    """Every version of a node as triangles: x to the right, y away, z up, metres."""
    fn = at("nodes", kind + ".npz")
    if not os.path.exists(fn):
        import bpy; out = {}; os.makedirs(at("nodes"), exist_ok=True)
        for land in LANDS:
            bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(PROJECT, "Assets/GameData/TechTree/ResourceNodes/Art", f"{land} {kind}.fbx"))
            for o in sorted((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: o.name):
                m = o.data; m.calc_loop_triangles(); M = np.array(o.matrix_world); vi = np.empty(3*len(m.loop_triangles), np.int32); m.loop_triangles.foreach_get("vertices", vi); co = np.empty(3*len(m.vertices)); m.vertices.foreach_get("co", co); out[o.name] = (co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3])[vi].reshape(-1, 3, 3).astype(np.float32)
        np.savez(fn, **out)
    d = np.load(fn); return {k: d[k] for k in d.files}


def samples(T, step=.03):
    R = np.random.default_rng(1); a = np.linalg.norm(np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]), axis=1)/2; i = np.repeat(np.arange(len(T)), np.maximum(1, np.round(a/step**2)).astype(int)); u, v = R.random(len(i)), R.random(len(i)); f = u+v > 1; u[f], v[f] = 1-u[f], 1-v[f]
    return T[i, 0] + (T[i, 1]-T[i, 0])*u[:, None] + (T[i, 2]-T[i, 0])*v[:, None]


def inside(P, T):
    """Which points lie in a closed body: rays upwards, an odd number of crossings."""
    n = np.zeros(len(P), int); d = (T[:, 1, 0]-T[:, 0, 0])*(T[:, 2, 1]-T[:, 0, 1]) - (T[:, 2, 0]-T[:, 0, 0])*(T[:, 1, 1]-T[:, 0, 1])
    for (a, b, c), q in zip(T[abs(d) > 1e-10], d[abs(d) > 1e-10]):
        u = ((P[:, 0]-a[0])*(c[1]-a[1]) - (c[0]-a[0])*(P[:, 1]-a[1]))/q; v = ((b[0]-a[0])*(P[:, 1]-a[1]) - (P[:, 0]-a[0])*(b[1]-a[1]))/q; n += (u >= 0) & (v >= 0) & (u+v < 1) & (a[2] + u*(b[2]-a[2]) + v*(c[2]-a[2]) > P[:, 2])
    return n % 2 == 1


def depth(P, T): n = np.cross(T[:, 1]-T[:, 0], T[:, 2]-T[:, 0]); l = np.linalg.norm(n, axis=1); k = l > 1e-9; n = n[k]/l[k, None]; return np.abs(np.einsum("pkj,kj->pk", P[:, None]-T[k, 0][None], n)).min(1)


def clash(id): kind, turns = NODE[split(id)[0]]; return against(id, kind, turns, [p for p in build(id) if p["T"][..., 2].min() < 3.45 and p["T"][..., 2].max() > .03 and p["name"] not in ("water drop", "light drop", "screw blade", "screw edge", "screw core")])


def against(id, kind, turns, far):
    """Every version of a node, at every turn, put into a building: which of its pieces it stands in, and how deep."""
    worst = defaultdict(lambda: (0, "")); n = 0
    for name, T in nodes(kind).items():
        S = samples(T) - [0, 0, .04]; S = S[S[:, 2] > .03]                                                  # the model is set four centimetres into the ground
        for t in turns:
            a = np.radians(t); Q = np.c_[S[:, 0]*np.cos(a) - S[:, 1]*np.sin(a), S[:, 0]*np.sin(a) + S[:, 1]*np.cos(a), S[:, 2]]; n += 1
            for p in far:
                B = p["T"].reshape(-1, 3); q = Q[((Q > B.min(0)) & (Q < B.max(0))).all(1)]; q = q[inside(q, p["T"])] if len(q) else q
                if len(q): d = depth(q, p["T"]).max(); k = f"{p['grp']}/{p['name']}"; worst[k] = max(worst[k], (d, f"{name} at {t}"))
    wrong = max((d for d, _ in worst.values()), default=0) > DEEP
    print(f"{id:10s}{n} nodes and turns, deepest in it: " + ("; ".join(f"{k} {d*100:.0f} cm ({w})" for k, (d, w) in sorted(worst.items(), key=lambda x: -x[1][0])[:5]) or "nothing") + ("   WRONG" if wrong else "")); return wrong


def all(ids): return int(sum([plot(i) for i in ids]) + sum([clash(i) for i in ids if split(i)[0] in NODE]) > 0)
