"""One Age 0 building for the review page: standing, breaking, being built. usage: B0=house export_set.py [plain,story,build]"""
import sys, os; os.environ["LIM5"] = "1.35"; sys.path.insert(0, "<work>/set")
from env9 import *
import plan9; sys.modules["site8"] = plan9.site8
import export9 as X
OUT = "<work>/out/viewset/"; os.makedirs(OUT, exist_ok=True); X.OUT = OUT; f = Q.FID; X.ALIAS[f] = Q.ONE; X.SETS[Q.NAME] = ("set_" + Q.NAME, [f])
X.HV = plate.HV; _load = X.np.load
def info_(k, **q): return _load(plate.HV + f"A_{Q.ONE}.npz") if str(k).endswith(f"A_{f}.npz") else _load(k, **q)
X.np.load = info_
import skin_fe; SIGNS = Q.B in skin_fe.SIGNS                                                                   # pieces the game may leave out: the signs of its paths (kit_fh.sign)
if SIGNS: import wrows
if Q.B in skin_fe.UNDER:                                                                                       # what another sign or a finished front hides, and the game may bare: it is kept, and lit as if it were bare
    import json, trim, export_w6; J = json.load(open(plate.HV + f"A_{Q.ONE}.json"))["pieces"]; BOX = np.array([p[3] for p in J if skin_fe.UNDER[Q.B](p)]); assert len(BOX); print("kept though hidden:", len(BOX), "pieces")
    def under(T): lo, hi = T.min(1), T.max(1); return ((lo[:, None] > BOX[None, :, :3] - .004) & (hi[:, None] < BOX[None, :, 3:] + .004)).all(2).any(1)
    _see, _some, _shapes = trim.visible2, export_w6.seen_some, X.shapes
    trim.visible2 = lambda T: _see(T) | under(T)
    export_w6.seen_some = lambda T, step=3: _some(T, step) | under(T)
    def shapes(P, T, N, U, pid, rows, G, cls, corner=(), tri=()):
        u = under(T); fix = []
        for a, d, k, f in corner:
            if a == "y": d = d.copy(); q = d[u]; n = q.shape[-1] - (q.shape[-1] != 4); q[..., :n] = np.maximum(q[..., :n], 190); d[u] = q       # its shade; the last number of the others is the mover
            fix.append((a, d, k, f))
        return _shapes(P, T, N, U, pid, rows, G, cls, corner=fix, tri=tri)
    X.shapes = shapes
want = (sys.argv[1] if len(sys.argv) > 1 else "plain,story,build").split(",")
if "plain" in want: X.plain(Q.NAME)
if "story" in want or "build" in want:
    import export9b as B; B.OUT = OUT; B.shapes = X.shapes
    if SIGNS: B.rows_of = wrows.rows_of; whole = B.rows_for
    if "story" in want:
        if SIGNS: wrows.broken(B, "<work>/data/wreck/")
        B.story(f)
        if SIGNS: B.rows_for = whole                                                                           # a list of its own: the building work counts its pieces differently
    if "build" in want: B.build(f, plan9.plan)
