"""check_touch.py <look> - where one part of him goes into another while he moves: his hammer into his head or his
back, his fists into what he wears. For every clip, the deepest it goes and how many places are inside."""
import sys
import numpy as np
import wpaths as paths
import build, man, unit as U
from scipy.spatial import cKDTree


def posed(u, c, f, m):
    M = U.qmat(u.world(c)[1][f]); nr = np.zeros_like(m.nrm, dtype=float)
    for k in range(4): nr += m.jw[:, k:k + 1] * np.einsum("vij,vj->vi", M[m.ji[:, k]], m.nrm)
    return u.skinned(c, [f], m)[0], nr / np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9)


def inside(P, V, N, reach=.03):
    """How deep each place of P lies under the surface (V, N), judged at the nearest place of it: more than nought is inside."""
    d, i = cKDTree(V).query(P); dep = -((P - V[i]) * N[i]).sum(1); return np.where(d < reach, dep, -1.)


if __name__ == "__main__":
    name = sys.argv[1]; look = man.LOOKS[name]; u, parts = build.kept(name + "_unit"); headp = [n for n in ("head", "cap", "hairw", "hair") if n in parts]; wear = [n for n in parts if n not in ("hammer", "arms", "eyes", "head", "legs") and n not in headp]
    hand = lambda sd: (parts["arms"].jw * (parts["arms"].ji == u["k_hand_" + sd])).sum(1) > .8
    for cn, c in u.clips.items():
        worst = dict(hammer_head=(0, 0, 0), hammer_body=(0, 0, 0), fistL=(0, 0, 0), fistR=(0, 0, 0)); frames = range(0, c.n, max(1, c.n // 30))
        for f in frames:
            H, _ = posed(u, c, f, parts["hammer"]); hv = np.concatenate([posed(u, c, f, parts[n])[0] for n in headp]); hn = np.concatenate([posed(u, c, f, parts[n])[1] for n in headp])
            bv = np.concatenate([posed(u, c, f, parts[n])[0] for n in wear]); bn = np.concatenate([posed(u, c, f, parts[n])[1] for n in wear]); A, _ = posed(u, c, f, parts["arms"])
            for key, d in (("hammer_head", inside(H, hv, hn)), ("hammer_body", inside(H, bv, bn)), ("fistL", inside(A[hand("L")], bv, bn)), ("fistR", inside(A[hand("R")], bv, bn))):
                k = d > .004
                if d.max() > worst[key][0]: worst[key] = (float(d.max()), int(k.sum()), f)
        print(f"{name} {cn:5s} ({c.n} pictures): " + "; ".join(f"{k} {1000 * v[0]:.0f} mm deep, {v[1]} places, picture {v[2]}" for k, v in worst.items()))
