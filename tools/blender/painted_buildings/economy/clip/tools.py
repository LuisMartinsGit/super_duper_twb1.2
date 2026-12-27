"""The tools that break and build the Fortress (../..), set up in a folder of work of their own. The pictures they paint a building with are not needed: flat
stand-ins take their place, because our own table (look.py) goes into the files in the end."""
import os, shutil, subprocess, sys
import numpy as np
TOOLS = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
STANDINS = '''import os, sys, numpy as np, cv2, PIL.Image as PI
W = sys.argv[1] + "/"; sys.path[:0] = [W + "shapes", W + "age0"]; grey = lambda n: np.full((n, n, 3), 128, np.uint8); read, open_ = cv2.imread, PI.open
def imread(fn, *a): q = read(fn, *a); return grey(4096) if q is None else q
cv2.imread = imread; PI.open = lambda fn, *a, **k: open_(fn, *a, **k) if os.path.exists(str(fn)) else PI.fromarray(grey(2048))
import texs3, tex6; rd = texs3.rd; texs3.rd = lambda fn: rd(fn) if os.path.exists(fn) else grey(4096)
texs3.build(); tex6.noise(); tex6.puffs(); import tx0; tx0.make(tx0.PROC)
cv2.imwrite(W + "data/plates/curse-look/t_s7.jpg", np.full((1080, 1920, 3), 110, np.uint8))
for n in "wood bark thatch cloth metal plaster slate hide stone sand block".split(): np.save(W + "data_heavy/paint/" + n + ".npy", np.ones((1024, 1024, 3), np.float32))
'''
def ready(work):
    at = lambda *p: os.path.join(work, *p); sys.path.insert(0, TOOLS); old = {k: os.environ.get(k) for k in ("TWB_WORK", "TWB_PROJECT")}; import importlib.util
    spec = importlib.util.spec_from_file_location("fortress_make", os.path.join(TOOLS, "make.py")); make = importlib.util.module_from_spec(spec); spec.loader.exec_module(make)      # its lists of folders, scripts and libraries
    for d in make.DIRS: os.makedirs(at(d), exist_ok=True)
    for d, here in make.CODE.items():
        os.makedirs(at(d), exist_ok=True)
        for fn in os.listdir(os.path.join(TOOLS, here)):
            if not fn.endswith((".py", ".c")) or fn in ("make.py", "check.py"): continue
            s = open(os.path.join(TOOLS, here, fn), encoding="utf-8").read().replace("<work>", work).replace("<project>", make.PROJECT)
            if fn == "paints.py": a, b = s.index("def ground(m, i):"), s.index("OWN = dict(wood=wood"); s = s[:a] + "def ground(m, i): return f32(np.full((S, S, 3), .18))\n" + s[b:]
            if not os.path.exists(at(d, fn)) or open(at(d, fn), encoding="utf-8").read() != s: open(at(d, fn), "w", encoding="utf-8").write(s)
    for so, src in make.LIBS.items():
        if not os.path.exists(at(so)) or os.path.getmtime(at(os.path.dirname(so), src)) > os.path.getmtime(at(so)): subprocess.run(["gcc", "-O3", "-march=native", "-ffast-math", "-fopenmp", "-w", "-shared", "-fPIC", at(os.path.dirname(so), src), "-o", at(so), "-lm"], check=True)
    for fn, to in (("flips.json", "data_heavy"), ("peers.json", "data"), ("tests.json", "data")): shutil.copy(os.path.join(TOOLS, "data", fn), at(to, fn))
    if not os.path.exists(at("data/geo5")): os.symlink(at("data/geo5t"), at("data/geo5"))
    if os.path.exists(at("ready")): return
    print("the first time: stand-ins for the pictures", flush=True); subprocess.run([sys.executable, "-c", STANDINS, work], cwd=at("shapes"), env={**os.environ, "TWB_WORK": work}, check=True, stdout=subprocess.DEVNULL); open(at("ready"), "w").write("")
