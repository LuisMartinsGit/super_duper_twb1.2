"""fall.py - how a man falls: the soldiers' Death clip on another man's bones, his cloth and what he held.

The fall is the one the Garrison's men have in the game (to the knees, then forward onto his chest). The turns go over
bone by bone, the hips by the length of his legs; then nothing may sink into the ground. Skirts, copes and tails are
strings of beads that hang, swing and lie down; what he held leaves his hand and comes to rest."""
import json
import numpy as np
from unit import *

A = np.array
MAN = {"hips": "k_pelvis", "spine": "k_spine", "chest": "k_chest", "neck": "k_neck", "head": "k_head"}
for s in "LR": MAN.update({f"clav.{s}": f"k_clav_{s}", f"upper.{s}": f"k_uarm_{s}", f"fore.{s}": f"k_farm_{s}", f"hand.{s}": f"k_hand_{s}", f"thigh.{s}": f"k_thigh_{s}", f"shin.{s}": f"k_shin_{s}", f"foot.{s}": f"k_foot_{s}"})
NEXT = {"upper": "fore", "fore": "hand", "thigh": "shin", "shin": "foot"}
G = 9.81


class Soldier(Unit):
    """The soldier whose fall it is, only his bones."""
    def __init__(s, path):
        d = json.load(open(path)); s.name = d["unit"]; s.bones = list(d["bones"]); s.parent = list(d["parent"]); s.head = A(d["head"], float); s.clips = {}; c = d["clips"]["fall"]; n, B = c["n"], len(s.bones)
        q = np.tile(np.frombuffer(base64.b64decode(c["base"]), np.int16).reshape(B, 4) / 32767., (n, 1, 1)); l = np.zeros((n, B, 3)); q[:, c["turn"]] = np.frombuffer(base64.b64decode(c["q"]), np.int16).reshape(n, -1, 4) / 32767.
        l[:, c["move"]] = np.frombuffer(base64.b64decode(c["l"]), np.float32).reshape(n, -1, 3); s.clips["fall"] = Clip(qnorm(q), l, c["dur"], False)


def smooth(x, k=2):
    for _ in range(k): x = np.concatenate([x[:1], (x[:-2] + 2 * x[1:-1] + x[2:]) / 4, x[-1:]])
    return x


def body(u, src, hold=None):
    """His bones in the soldier's fall: places and turns in the world, everything that is not a limb at rest on its parent."""
    c = src.clips["fall"]; P0, Q0 = src.world(c); n = len(P0); B = len(u.bones); P = np.zeros((n, B, 3)); Q = np.zeros((n, B, 4)); back = {v: k for k, v in MAN.items()}; r = u.rest(); k = u.head[u["k_pelvis"], 1] / src.head[src["hips"], 1]
    fix = {}
    for a, b in MAN.items():
        kind, _, side = a.partition("."); fix[b] = A([0, 0, 0, 1.])
        if kind in NEXT:
            s0 = src.head[src[f"{NEXT[kind]}.{side}"]] - src.head[src[a]]; d0 = u.head[u[MAN[f"{NEXT[kind]}.{side}"]]] - u.head[u[b]]; fix[b] = qfromto(d0, s0)
    for s in "LR": fix[f"k_hand_{s}"] = fix[f"k_farm_{s}"]
    for i, b in enumerate(u.bones):
        p = u.parent[i]
        if b in back:
            j = src[back[b]]; Q[:, i] = qmul(Q0[:, j], np.tile(fix[b], (n, 1)))
            P[:, i] = (src.head[j] + (P0[:, j] - src.head[j])) * k if b == "k_pelvis" else P[:, p] + qrot(Q[:, p], np.tile(r[i], (n, 1)))
        elif p < 0: Q[:, i] = [0, 0, 0, 1]; P[:, i] = 0
        else: Q[:, i] = Q[:, p]; P[:, i] = P[:, p] + qrot(Q[:, p], np.tile(r[i], (n, 1)))
    return P, Q


def lifted(u, P, Q, mesh, settle=None, skin=.004):
    """Raises him so that no part of the mesh is in the ground, and lowers him to it once he lies."""
    c = u.local(P, Q, Clip(Q, P, 2., False)); v = u.skinned(c, mesh=mesh)[..., 1].min(1); need = skin - v; n = len(need); t = np.arange(n); s = settle if settle is not None else int(n * .5)
    up = np.where(t < s, np.maximum(need, 0), need); up = smooth(up, 3); up = np.maximum(up, need - .004); P[:, :, 1] += up[:, None]; return up


def string(P, Q, u, bones, end, fps=30, sub=10, thick=.03, stiff=.0, drag=2.2, solids=(), start=None, floor=0., lies=None, when=(.45, .95)):
    """A string of beads that hangs from its first bone's parent: each bone's end is a bead. end: how far below the last
    bone the cloth goes on. solids: (bone a, bone b, radius) it cannot enter. lies: which way each bead wants to lie
    once he is down, seen from the bone it hangs on; it comes to that over the seconds `when`."""
    ids = [u[b] for b in bones]; pa = u.parent[ids[0]]; n = len(P); H = u.head
    rest = [H[ids[i + 1]] - H[ids[i]] for i in range(len(ids) - 1)] + [A(end, float)]; L = [np.linalg.norm(x) for x in rest]; r0 = H[ids[0]] - H[pa]
    anchor = P[:, pa] + qrot(Q[:, pa], np.tile(r0, (n, 1))); x = [anchor[0] + sum((qrot(Q[0, pa], rest[k]) for k in range(i + 1)), np.zeros(3)) for i in range(len(ids))] if start is None else [A(v, float) for v in start]
    x = A(x); v = np.zeros_like(x); out = []; dt = 1 / fps / sub; lim = [(u[a], u[b], r) for a, b, r in solids]
    for step in range(-14, n):                               # it hangs still first
        f = max(step, 1); go = step > 0; want = rest
        if lies is not None and go: k = np.clip((step / fps - when[0]) / (when[1] - when[0]), 0, 1); k = k * k * (3 - 2 * k); want = [r * (1 - k) + A(l_, float) / np.linalg.norm(l_) * L[i] * k for i, (r, l_) in enumerate(zip(rest, lies))]; want = [w / np.linalg.norm(w) * L[i] for i, w in enumerate(want)]
        for s in range(sub):
            t = (s + 1) / sub if go else 0.; a = anchor[f - 1] * (1 - t) + anchor[f] * t; q = qslerp(Q[f - 1, pa], Q[f, pa], t); old = x.copy(); v[:, 1] -= G * dt; v *= max(0., 1 - drag * dt); x = x + v * dt
            for it in range(6):
                prev = a
                for i in range(len(x)):
                    d = x[i] - prev; l = np.linalg.norm(d) + 1e-9; e = (l - L[i]) * d / l
                    if i: x[i] -= e * .55; x[i - 1] += e * .45
                    else: x[i] -= e
                    prev = x[i]
                if stiff:                                   # it keeps a little of the way it was cut
                    prev = a
                    for i in range(len(x)): x[i] += (prev + qrot(q, want[i]) - x[i]) * stiff; prev = x[i]
                for i in range(len(x)):
                    for ia, ib, r in lim:
                        pa_, pb = P[f - 1, ia] * (1 - t) + P[f, ia] * t, P[f - 1, ib] * (1 - t) + P[f, ib] * t; ab = pb - pa_; k = np.clip((x[i] - pa_) @ ab / (ab @ ab + 1e-9), 0, 1); d = x[i] - (pa_ + ab * k); l = np.linalg.norm(d)
                        if l < r: x[i] += d / max(l, 1e-6) * (r - l)
                    if x[i, 1] < thick + floor: x[i, 1] = thick + floor; x[i, [0, 2]] = old[i, [0, 2]] + (x[i, [0, 2]] - old[i, [0, 2]]) * .4
            v = (x - old) / dt; sp = np.linalg.norm(v, axis=1, keepdims=True); v *= np.minimum(1., 3.2 / np.maximum(sp, 1e-6))
        if step >= 0: out.append(x.copy())
    out = A(out); prev = anchor
    for i, b in enumerate(ids):
        q = Q[:, u.parent[b]] if i == 0 else Q[:, ids[i - 1]]; was = qrot(q, np.tile(rest[i], (n, 1))); d = out[:, i] - prev; Q[:, b] = qmul(qfromto(was, d), q); P[:, b] = prev; prev = prev + d / np.linalg.norm(d, axis=1, keepdims=True) * L[i]
    return out


def dropped(P, Q, u, bone, tool, at, lie, seconds=.42, fps=30, side=None, slide=(0, 0, 0), under=.0):
    """What he held: with his hand until `at` seconds, then it falls and lies. tool: its corners in the bone's own frame.
    lie: how it is turned when it lies (a turn in the world)."""
    b = u[bone]; n = len(P); f0 = int(round(at * fps)); m = max(2, int(round(seconds * fps))); p0, q0 = P[f0, b].copy(), Q[f0, b].copy(); lie = A(lie, float); v0 = (P[f0, b] - P[f0 - 1, b]) * fps
    low = (qrot(np.tile(lie, (len(tool), 1)), tool))[:, 1].min(); end = p0 + v0 * A([.6, 0, .6]) * seconds + A(slide, float); end[1] = -low + .006 + under
    for f in range(f0 + 1, n):
        t = min(1., (f - f0) / m); s = t * t * (3 - 2 * t) if t < 1 else 1.; q = qslerp(q0, lie, s); p = p0 * (1 - s) + end * s; h = p0[1] + (end[1] - p0[1]) * t * t; p[1] = h
        lowest = qrot(np.tile(q, (len(tool), 1)), tool)[:, 1].min(); p[1] = max(p[1], -lowest + .006); hop = 0.
        if t >= 1: k = (f - f0 - m) / fps; hop = max(0., .035 * np.sin(min(1., k / .16) * np.pi)) if k < .16 else 0.
        P[f, b] = p + [0, hop, 0]; Q[f, b] = q
    return end


def lay(tool, along, heading, flat=None):
    """The turn that lays a tool down: its own direction `along` level, pointing to `heading` (degrees from ahead, to his left)."""
    h = np.radians(heading); q = qfromto(A(along, float), A([np.sin(h), 0, np.cos(h)])); best = min(range(0, 360, 5), key=lambda r: np.ptp(qrot(np.tile(qmul(qaxis([np.sin(h), 0, np.cos(h)], r), q), (len(tool), 1)), tool)[:, 1])); return qmul(qaxis([np.sin(h), 0, np.cos(h)], best), q)
