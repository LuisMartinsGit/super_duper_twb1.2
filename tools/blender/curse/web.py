"""web.py - a node as a page in the browser reads it: numbers in base64, x mirrored for a right-handed world."""
import base64, json
import numpy as np

MIRROR, FAR = np.array([-1.0, 1, 1]), 1.5
b64 = lambda a: base64.b64encode(a.tobytes()).decode()


def part(p):
    T = np.array(p.tris)[:, ::-1] * MIRROR; n = len(T); R = np.repeat(np.array(p.root, float) * MIRROR, 3, axis=0); P = T.reshape(-1, 3); s = float(max(np.abs(P).max(), np.abs(R).max()))
    N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); N = np.repeat(N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12), 3, axis=0)
    q = lambda a: np.round(np.asarray(a, float) / s * 32767).astype(np.int16); u8 = lambda a: np.round(np.clip(np.asarray(a, float), 0, 1) * 255).astype(np.uint8)
    o = np.array(p.order, float); one = lambda a: np.repeat(np.asarray(a, float), 3); turn = lambda a: np.array(a, float)[:, ::-1].reshape(-1)
    e = np.array(p.edge, float)[:, ::-1].reshape(-1, 2)
    d = dict(name=p.name, s=s, n=n, pos=b64(q(P)), root=b64(q(R)), nrm=b64(np.round(N * 127).astype(np.int8)), a=b64(u8(np.stack([turn(p.t), turn(p.sky), one(p.tone), turn(p.glow)], 1))),
             b=b64(u8(np.stack([e[:, 0], e[:, 1] / FAR, one(np.where(o >= 2, o - 2, o)), one(o >= 2)], 1))))
    if any(p.was): w = np.array([0 if x <= 0 else round(x * 32769) for x in p.was]); v = np.maximum(w - 1, 0); d["was"] = b64(u8(np.stack([one((v >> 10) / 31), one((v >> 5 & 31) / 31), one((v & 31) / 31), one(w > 0)], 1)))
    return d
