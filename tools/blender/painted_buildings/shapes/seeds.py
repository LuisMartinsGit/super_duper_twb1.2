"""Tries other tumbles until the great things (wheels, horns, domes) come to rest inside the plot. usage: seeds.py <state> <seeds> <names that must stay>"""
import sys, shutil; from sim6 import *
f = sys.argv[1]; want = sys.argv[3].split("+"); best = None; fn = W6D + f"{f}_sim.npz"; shutil.copy(fn, fn + ".first")
def score(z, j): b = z["burst"]; vol = lambda c: float(np.prod([c["hi"][q]-c["lo"][q] for q in range(3)])); lost = [c["name"] for k, c in enumerate(j) if b[k] and any(c["name"].startswith(w) for w in want)]; return len(lost)*100 + sum(vol(c) for k, c in enumerate(j) if b[k] and c["kind"] == "whole") + .15*sum(vol(c) for k, c in enumerate(j) if b[k] and c["kind"] == "reg"), lost
j = json.load(open(W6D + f + ".json"))["chunks"]; best = (*score(np.load(fn), j), 3); print(f, "seed 3", round(best[0], 1), best[1], flush=True); shutil.copy(fn, fn + ".best")
for sd in [int(x) for x in sys.argv[2].split(",")]:
    fall(f, sd); s, lost = score(np.load(fn), j); print(f, "seed", sd, round(s, 1), lost, flush=True)
    if s < best[0]: best = (s, lost, sd); shutil.copy(fn, fn + ".best")
    if not best[1] and best[0] < 30: break
shutil.copy(fn + ".best", fn); print(f, "kept seed", best[2], round(best[0], 1), best[1], flush=True)
