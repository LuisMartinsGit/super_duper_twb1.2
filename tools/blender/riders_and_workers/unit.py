"""unit.py - a unit of the review page as plain arrays, and back again.

A unit file holds a skeleton without turns of its own at rest (a bone is only a place), one skinned mesh and its
clips: for every picture (30 a second) how each bone has turned against its parent and how far it has moved from its
place. Metres, Y up, +Z ahead, his left hand at +X. Everything here keeps that frame."""
import base64, copy, json
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

FPS = 30


def _raw(s, t): return np.frombuffer(base64.b64decode(s), t).copy()
def _b64(a): return base64.b64encode(a.tobytes()).decode()


# --- turns: quaternions as (x, y, z, w), last axis ----------------------------------------------------------------

def qmul(a, b):
    ax, ay, az, aw = np.moveaxis(np.asarray(a, float), -1, 0); bx, by, bz, bw = np.moveaxis(np.asarray(b, float), -1, 0)
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)
def qinv(a): return np.asarray(a, float) * np.array([-1., -1., -1., 1.])
def qnorm(a): a = np.asarray(a, float); return a / np.linalg.norm(a, axis=-1, keepdims=True)
def qrot(q, v):
    q = np.asarray(q, float); v = np.asarray(v, float); u = q[..., :3]; t = 2 * np.cross(u, v); return v + q[..., 3:4] * t + np.cross(u, t)
def qaxis(axis, deg): a = np.asarray(axis, float); a = a / np.linalg.norm(a, axis=-1, keepdims=True); h = np.radians(np.asarray(deg, float)) / 2; return np.concatenate([a * np.sin(h)[..., None], np.cos(h)[..., None]], -1)
def qfromto(a, b):
    """The shortest turn that brings direction a to direction b."""
    a = np.asarray(a, float); b = np.asarray(b, float); a = a / np.linalg.norm(a, axis=-1, keepdims=True); b = b / np.linalg.norm(b, axis=-1, keepdims=True)
    w = 1 + (a * b).sum(-1, keepdims=True); c = np.cross(a, b); q = np.concatenate([c, w], -1); bad = w[..., 0] < 1e-6
    if np.any(bad):
        o = np.where(np.abs(a[..., :1]) < .9, np.cross(a, [1., 0, 0]), np.cross(a, [0, 1., 0])); q = np.where(bad[..., None], np.concatenate([o, np.zeros_like(w)], -1), q)
    return qnorm(q)
def qslerp(a, b, t):
    a = np.asarray(a, float); b = np.asarray(b, float); t = np.asarray(t, float)[..., None] if np.ndim(t) else np.array([float(t)])
    d = (a * b).sum(-1, keepdims=True); b = np.where(d < 0, -b, b); d = np.clip(np.abs(d), 0, 1); th = np.arccos(d); s = np.sin(th)
    k = np.where(s < 1e-5, 1 - t, np.sin((1 - t) * th) / np.maximum(s, 1e-9)); m = np.where(s < 1e-5, t, np.sin(t * th) / np.maximum(s, 1e-9)); return qnorm(k * a + m * b)
def qmat(q):
    x, y, z, w = np.moveaxis(qnorm(q), -1, 0)
    return np.stack([np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], -1), np.stack([2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], -1), np.stack([2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1)], -2)


class Mesh:
    """Corners with place, normal, picture place (v up) and four bones; faces of three."""
    def __init__(s, pos, nrm, uv, ji, jw, idx): s.pos, s.nrm, s.uv, s.ji, s.jw, s.idx = [np.asarray(a) for a in (pos, nrm, uv, ji, jw, idx)]

    @staticmethod
    def read(q):
        w = _raw(q["jw"], np.uint8).reshape(-1, 4).astype(float); n = _raw(q["nrm"], np.int8).reshape(-1, 3).astype(float)
        return Mesh(_raw(q["pos"], np.int16).reshape(-1, 3) / 32767. * q["s"], n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9), _raw(q["uv"], np.uint16).reshape(-1, 2) / 65535., _raw(q["ji"], np.uint8).reshape(-1, 4).astype(int), w / w.sum(1, keepdims=True), _raw(q["idx"], np.uint16).reshape(-1, 3).astype(int))

    def write(s):
        S = float(np.abs(s.pos).max()); w = np.round(s.jw * 255).astype(int); w[np.arange(len(w)), w.argmax(1)] += 255 - w.sum(1); assert len(s.pos) < 65536
        return {"s": S, "nv": len(s.pos), "tris": len(s.idx), "pos": _b64(np.round(s.pos / S * 32767).astype(np.int16)), "nrm": _b64(np.round(np.clip(s.nrm, -1, 1) * 127).astype(np.int8)), "uv": _b64(np.round(np.clip(s.uv, 0, 1) * 65535).astype(np.uint16)), "ji": _b64(s.ji.astype(np.uint8)), "jw": _b64(w.astype(np.uint8)), "idx": _b64(s.idx.astype(np.uint16))}

    def copy(s): return copy.deepcopy(s)

    def parts(s, tol=1e-4):
        """Which piece each corner belongs to: corners at one place are one, whatever their normal."""
        k = np.round(s.pos / tol).astype(np.int64); _, w = np.unique(k, axis=0, return_inverse=True); w = w.ravel(); f = w[s.idx]; n = w.max() + 1
        r = np.concatenate([f[:, 0], f[:, 1]]); c = np.concatenate([f[:, 1], f[:, 2]]); return connected_components(coo_matrix((np.ones(len(r)), (r, c)), shape=(n, n)), directed=False)[1][w]

    def only(s, keep):
        """The faces whose corners are all kept."""
        keep = np.asarray(keep, bool); f = s.idx[keep[s.idx].all(1)]; used = np.unique(f); m = np.full(len(s.pos), -1); m[used] = np.arange(len(used))
        return Mesh(s.pos[used], s.nrm[used], s.uv[used], s.ji[used], s.jw[used], m[f])

    @staticmethod
    def join(*ms):
        o = np.cumsum([0] + [len(m.pos) for m in ms]); return Mesh(*[np.concatenate([getattr(m, k) for m in ms]) for k in ("pos", "nrm", "uv", "ji", "jw")], np.concatenate([m.idx + o[i] for i, m in enumerate(ms)]))

    def fresh_normals(s, like=True):
        """Normals after a change of shape: smooth across corners at one place whose old normals agreed, hard where they did not."""
        p, f = s.pos, s.idx; fn = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]); a = np.zeros_like(p); np.add.at(a, f.ravel(), np.repeat(fn, 3, 0))
        key = np.round(np.concatenate([p / 1e-4, s.nrm * 12], 1)).astype(np.int64) if like else np.arange(len(p))[:, None]; _, g = np.unique(key, axis=0, return_inverse=True); g = g.ravel()
        t = np.zeros((g.max() + 1, 3)); np.add.at(t, g, a); n = t[g]; l = np.linalg.norm(n, axis=1, keepdims=True); return np.where(l > 1e-12, n / np.maximum(l, 1e-12), s.nrm)


class Clip:
    """q[picture, bone] how it has turned against its parent, l[picture, bone] how far it has moved from its place."""
    def __init__(s, q, l, dur, loop, speed=0., hit=None): s.q, s.l, s.dur, s.loop, s.speed, s.hit = np.asarray(q, float), np.asarray(l, float), dur, loop, speed, hit
    n = property(lambda s: len(s.q))
    def copy(s): return copy.deepcopy(s)


class Unit:
    def __init__(s, path):
        d = json.load(open(path)); s.name = d["unit"]; s.bones = list(d["bones"]); s.parent = list(d["parent"]); s.head = np.array(d["head"], float); s.pts = d["pts"]; s.hits = d["hits"]; s.size = d["size"]
        s.mesh = Mesh.read(d["full"]); s.light = Mesh.read(d["light"]) if d.get("light") else None; s.clips = {}
        for k, c in d["clips"].items():
            n, B = c["n"], len(s.bones); q = np.tile(_raw(c["base"], np.int16).reshape(B, 4) / 32767., (n, 1, 1)); l = np.zeros((n, B, 3)); q[:, c["turn"]] = _raw(c["q"], np.int16).reshape(n, -1, 4) / 32767.
            l[:, c["move"]] = _raw(c["l"], np.float32).reshape(n, -1, 3); s.clips[k] = Clip(qnorm(q), l, c["dur"], bool(c["loop"]), c.get("speed", 0.), c.get("hit"))

    def __getitem__(s, bone): return s.bones.index(bone)
    def copy(s): return copy.deepcopy(s)

    def children(s, b): return [i for i, p in enumerate(s.parent) if p == b]

    def rest(s):
        r = s.head.copy()
        for i, p in enumerate(s.parent):
            if p >= 0: r[i] = s.head[i] - s.head[p]
        return r

    def world(s, clip):
        """Where every bone is and how it is turned: (pictures, bones, 3), (pictures, bones, 4)."""
        c = s.clips[clip] if isinstance(clip, str) else clip; r = s.rest(); P = np.zeros(c.l.shape); Q = np.zeros(c.q.shape)
        for i, p in enumerate(s.parent):
            if p < 0: P[:, i] = r[i] + c.l[:, i]; Q[:, i] = c.q[:, i]
            else: P[:, i] = P[:, p] + qrot(Q[:, p], r[i] + c.l[:, i]); Q[:, i] = qmul(Q[:, p], c.q[:, i])
        return P, Q

    def local(s, P, Q, like):
        """A clip out of places and turns in the world."""
        r = s.rest(); q = np.zeros(Q.shape); l = np.zeros(P.shape)
        for i, p in enumerate(s.parent):
            if p < 0: q[:, i] = Q[:, i]; l[:, i] = P[:, i] - r[i]
            else: q[:, i] = qmul(qinv(Q[:, p]), Q[:, i]); l[:, i] = qrot(qinv(Q[:, p]), P[:, i] - P[:, p]) - r[i]
        for f in range(1, len(q)): m = (q[f] * q[f - 1]).sum(-1) < 0; q[f][m] *= -1
        return Clip(q, l, like.dur, like.loop, like.speed, like.hit)

    def skinned(s, clip, frames=None, mesh=None):
        m = mesh or s.mesh; P, Q = s.world(clip); fr = range(len(P)) if frames is None else frames; out = []
        for f in fr:
            M = qmat(Q[f]); T = P[f] - np.einsum("bij,bj->bi", M, s.head); v = np.zeros_like(m.pos)
            for k in range(4): j = m.ji[:, k]; v += m.jw[:, k:k + 1] * (np.einsum("vij,vj->vi", M[j], m.pos) + T[j])
            out.append(v)
        return np.array(out)

    def write(s, path, sheet=None):
        d = {"unit": s.name, "bones": s.bones, "parent": [int(p) for p in s.parent], "head": np.round(s.head, 5).tolist(), "full": s.mesh.write(), "light": (s.light or s.mesh).write(), "clips": {}, "pts": s.pts, "hits": s.hits, "size": s.size}
        if sheet: d["sheet"] = sheet
        for k, c in s.clips.items():
            q = c.q.copy(); turn = [i for i in range(len(s.bones)) if np.abs(q[:, i] - q[0, i]).max() > 2e-4]; move = [i for i in range(len(s.bones)) if np.abs(c.l[:, i]).max() > 1e-5]
            d["clips"][k] = {"n": c.n, "dur": c.dur, "loop": bool(c.loop), "speed": c.speed, "hit": c.hit, "base": _b64(np.round(q[0] * 32767).astype(np.int16)), "turn": turn, "q": _b64(np.round(q[:, turn] * 32767).astype(np.int16)), "move": move, "l": _b64(c.l[:, move].astype(np.float32))}
        json.dump(d, open(path, "w"), separators=(",", ":"))
