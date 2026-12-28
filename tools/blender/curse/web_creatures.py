"""web_creatures.py - a creature, or something it throws, as the review page (review/index.html) reads it.

    python web_creatures.py crystalling <folder with the paint> <folder of the page> [size of the pictures]

<kind>.json: corners, normals, where each lies on the paint, its part, joints and marks; <kind>_c.jpg the paint, <kind>_m.jpg how
much it glows, shines and is open to the light. x is mirrored for the page's right-handed world."""
import base64, importlib, json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

b64 = lambda a: base64.b64encode(a.tobytes()).decode()
M = np.array([-1., 1, 1])


def smooth(V, N, T, tf, piece):
    """One direction out of the piece for all corners that lie at the same place of it: the ink line round it must not gape."""
    P = V[T]; w = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); key, num = {}, np.empty((len(T), 3), int); q = np.round(P * 1e5).astype(np.int64); at = []
    for i in range(len(T)):
        for k in range(3): num[i, k] = key.setdefault((piece[tf[i]], *q[i, k]), len(key))
    S = np.zeros((len(key), 3)); n = N[tf]
    for k in range(3):
        a, b = P[:, (k + 1) % 3] - P[:, k], P[:, (k + 2) % 3] - P[:, k]; g = np.arccos(np.clip((a * b).sum(1) / np.maximum(np.linalg.norm(a, axis=1) * np.linalg.norm(b, axis=1), 1e-12), -1, 1)); np.add.at(S, num[:, k], n * g[:, None])
    S /= np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9); return S[num]


# marks the effects start from: (name, part)
MARKS = dict(crystalling=[("edgeR", "ScytheR"), ("edgeL", "ScytheL"), ("starR", "ScytheR"), ("starL", "ScytheL")], veilstinger=[("muzzle", "Lance"), ("barrel", "Lance")], godsplinter=[("muzzle", "Cannon"), ("bore", "Cannon"), ("horn", "Horn"), ("stars", "Front"), ("turret0", "Turret0"), ("turret1", "Turret1"), ("turret2", "Turret2"), ("turret3", "Turret3"), ("turret4", "Turret4"), ("tipR", "HindR"), ("tipL", "HindL")])


def pack(kind, paint, out, size=2048):
    from PIL import Image
    name, _, what = kind.partition(":"); mod = importlib.import_module(name); c = mod.build(what) if what else mod.build(); kind = what or name; k = mod.SIZE; d = np.load(f"{paint}/{kind}_model.npz"); V, N, uv, T, tf, piece, part = (d[x] for x in ("V", "N", "uv", "T", "tf", "piece", "part"))
    T = T[:, ::-1]; Q = [q for p in c.parts for q in p.pieces]; W = (V[T] * k * M).reshape(-1, 3); s = float(np.abs(W).max()); n = np.repeat(N[tf] * M, 3, 0); o = (smooth(V, N, T, tf, piece) * M).reshape(-1, 3); who = np.repeat(piece[tf], 3); i8 = lambda a: np.round(np.clip(a, -1, 1) * 127).astype(np.int8); u8 = lambda a: np.round(np.clip(a, 0, 1) * 255).astype(np.uint8)
    dull = {"joint": 0., "eye": 0., "limb": .6}; shift = np.array([q.opal * (1 - .4 * q.calm) * dull.get(q.mat, 1.) for q in Q])[who]; facet = np.repeat(d["facet"][tf], 3); extra = np.stack([(facet * .37) % 1, shift, d["vein"][who] > 0], 1)
    num = {p.name: i for i, p in enumerate(c.parts)}; joints = [dict(name=p.name, at=[round(float(x), 5) for x in p.at * k * M]) for p in c.parts]; mark = lambda m: [[round(float(x), 4) for x in np.asarray(v, float) * k * M] for v in (m if np.ndim(m) == 2 else [m])]
    J = dict(name=c.name, n=len(T), s=s, pos=b64(np.round(W / s * 32767).astype(np.int16)), nrm=b64(i8(n)), out=b64(i8(o)), uv=b64(np.round(np.clip(uv[T].reshape(-1, 2), 0, 1) * 65535).astype(np.uint16)), seg=b64(part[who].astype(np.uint8)), extra=b64(u8(extra)), joints=joints, marks={m: dict(part=p, at=mark(c.marks[m])) for m, p in MARKS.get(kind, ())})
    json.dump(J, open(f"{out}/{kind}.json", "w"), separators=(",", ":")); C = Image.open(f"{paint}/{kind}_colour.png").convert("RGB"); K = np.asarray(Image.open(f"{paint}/{kind}_mask.png")); size = min(size, C.width); C.resize((size, size), Image.LANCZOS).save(f"{out}/{kind}_c.jpg", quality=91, subsampling=0); K = np.stack([K[..., 0], (K[..., 1].astype(int) * (90 + K[..., 3] * 165 // 255) // 255).astype(np.uint8), K[..., 3]], -1); Image.fromarray(K).resize((size // 2, size // 2), Image.LANCZOS).save(f"{out}/{kind}_m.jpg", quality=90, subsampling=0)
    print("PAGE", kind, len(T), "triangles", [os.path.getsize(f"{out}/{kind}{e}") // 1024 for e in (".json", "_c.jpg", "_m.jpg")], "KB")


if __name__ == "__main__": pack(*sys.argv[1:4], *map(int, sys.argv[4:5]))
