"""One Age 0 building for the review page: standing, breaking, being built. usage: B0=house export_set.py [plain,story,build]"""
import sys, os; os.environ["LIM5"] = "1.35"; sys.path.insert(0, "<work>/set")
from env9 import *
import plan9; sys.modules["site8"] = plan9.site8
import export9 as X
OUT = "<work>/out/viewset/"; os.makedirs(OUT, exist_ok=True); X.OUT = OUT; f = Q.FID; X.ALIAS[f] = Q.ONE; X.SETS[Q.NAME] = ("set_" + Q.NAME, [f])
X.HV = plate.HV; _load = X.np.load
def info_(k, **q): return _load(plate.HV + f"A_{Q.ONE}.npz") if str(k).endswith(f"A_{f}.npz") else _load(k, **q)
X.np.load = info_
want = (sys.argv[1] if len(sys.argv) > 1 else "plain,story,build").split(",")
if "plain" in want: X.plain(Q.NAME)
if "story" in want or "build" in want:
    import export9b as B; B.OUT = OUT
    if "story" in want: B.story(f)
    if "build" in want: B.build(f, plan9.plan)
