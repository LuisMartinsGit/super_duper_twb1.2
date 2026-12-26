"""A first look at wall pieces, standing only: shape, paint, packed. usage: quick.py <piece>[,<piece>]"""
import sys, os, subprocess, time
W = "<work>"; names = sys.argv[1].split(",")
if len(sys.argv) < 3: t = time.time(); r = subprocess.run([sys.executable, W + "/walls/wscene.py", sys.argv[1]], cwd=W + "/shapes"); r.returncode and sys.exit(1); print("shapes", round(time.time()-t, 1), "s", flush=True)
sys.path[:0] = [W + "/walls", W + "/shapes", W + "/paint"]; os.environ["LIM5"] = "1.35"
import export9 as X, wrows
import plate; X.HV = plate.HV; X.OUT = W + "/out/viewset/"
for n in names: X.SETS[n] = ("set_" + n, [n + "1"]); X._R.clear(); X.plain(n)
subprocess.run([sys.executable, W + "/unity/pack.py", "stand", *names], cwd=W + "/shapes", check=True)
