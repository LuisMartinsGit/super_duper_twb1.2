"""Tries other tumbles for one of the two until the great things come to rest well: on the plot, not standing on edge, the heap no higher than the old stones.
usage: B0=vaultal L0=3 tumble.py 3,4,5   (the seed that is kept goes into TUMBLE in temple_and_vault.py)"""
import sys; sys.path.insert(0, "<work>/set")
from env9 import *
import json, shutil
W = sim6.Wreck; f = Q.FID; fn = sim6.W6D + f"{f}_sim.npz"; WANT = ("lid", "great crystal", "sun wheel", "sun inner ring", "sun outer ring", "collar", "vault door", "lock"); FLAT = ("lid",); best = None
def score():
    w = W(f); z = np.load(fn); n = len(w.ch); s = 0.; says = []
    for q in (2, 3):
        loc, quat = z[f"loc{q}"][-1].astype(float), z[f"quat{q}"][-1].astype(float); st, dust = z["stage"], z["dust"]; T = w.place(loc, quat)[0]
        for k, c in enumerate(w.ch):
            if st[k] > q or c["kind"] == "gone" or (0 < dust[k] <= q and not z["burst"][k]): continue
            great = c["name"].startswith(WANT) and not c["name"].startswith("lid wheel")
            if z["burst"][k]:
                if dust[k] == q: s += (60 if c["name"].startswith(("lid", "great", "sun wheel", "vault door")) else 16) if great else 2.; great and says.append(f"{c['name']} bursts in {q}")
                continue
            v = T[w.K == k].reshape(-1, 3)
            if not len(v): continue
            o = np.maximum(np.abs(v[:, 0]) - Q.HX, np.abs(v[:, 1]) - Q.HY); e = o[v[:, 2] > .7].max() if (v[:, 2] > .7).any() else 0.; s += 14*max(0, e-.45)
            if q == 3: s += 9*max(0, v[:, 2].max() - (5.6 if Q.B == "templeal" else 4.3))
            if great and c["name"].startswith(FLAT) and q == 3: nz = abs(qrot_(quat[k])); s += 34*max(0, .86-nz); says.append(f"{c['name']} lies {nz:.2f}")
            if great: says.append(f"{c['name']} at {np.round(loc[k], 1).tolist()} out {e:.1f}") if q == 3 else None
    return s, says
def qrot_(q): w_, x, y, z = q; return 1 - 2*(x*x + y*y)
for sd in [int(x) for x in sys.argv[1].split(",")]:
    sim6.fall(f, sd); s, says = score(); print(f"== {f} seed {sd}: {s:.0f}", "; ".join(says), flush=True)
    if best is None or s < best[0]: best = (s, sd); shutil.copy(fn, fn + ".best")
shutil.copy(fn + ".best", fn); print(f"kept {f} seed {best[1]} {best[0]:.0f}", flush=True)
