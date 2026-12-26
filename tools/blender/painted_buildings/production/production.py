"""Alanthor's production buildings made again, from their shapes to the files Unity reads: Garrison, Archery Range, Royal Stable and Siege Yard, three levels each. What each part does: README.md.

    python3 production.py garrison1 range2     these: standing, breaking, going up
    python3 production.py all                  all twelve (two at a time)
    python3 production.py check all            their plots, heights and the depth of the base
    python3 production.py put all              copy what was made into the project

It works in the toolchain's folder of work (TWB_WORK, or twb-painted-buildings in the system's temp folder; see ../make.py). The pictures the toolchain cuts out of the
project's packs are not needed here: where those packs are missing (they are not in git), plain ones stand in, in a folder of work of their own."""
import os, shutil, subprocess, sys, tempfile, time
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); TOOLS = os.path.dirname(HERE)
PROJECT = os.path.abspath(os.environ.get("TWB_PROJECT") or os.path.join(TOOLS, "..", "..", ".."))
PACKS = os.path.isdir(os.path.join(PROJECT, "Assets", "Synty"))
WORK = os.path.abspath(os.environ.get("TWB_WORK") or os.path.join(tempfile.gettempdir(), "twb-painted-buildings" + ("" if PACKS else "-plain")))
os.environ["TWB_PROJECT"], os.environ["TWB_WORK"] = PROJECT, WORK; sys.path.insert(0, TOOLS)
import make as M
NAMES = [n + str(k) for n in ("garrison", "range", "stable", "siegeyard") for k in (1, 2, 3)]
TUMBLE = dict(garrison2=5, garrison3=5, range3=4, siegeyard1=4, siegeyard2=5)                            # the falls in which domes and wheels stay on the plot and nothing is left hanging (tumbles.py tried them); 3 for all others
HIGHEST, DEEP, HALF = 9.0, 3.3, 4.0                                                        # metres: what an 8 x 8 m building has to keep (../check.py)
PLAIN = """import os, sys, runpy, numpy as np, cv2
from PIL import Image
read, load = cv2.imread, Image.open
cv2.imread = lambda p, *a: read(p, *a) if os.path.exists(p) else np.full((4096, 4096, 3), 128, np.uint8)
Image.open = lambda p, *a, **q: load(p, *a, **q) if not isinstance(p, str) or os.path.exists(p) else Image.new("RGB", (4096, 4096), (128, 128, 128)); sys.path.insert(0, '.')
"""


def ready():
    if PACKS: return M.ready()
    os.makedirs(WORK, exist_ok=True); first = not os.path.exists(M.at("ready")); open(M.at("ready"), "w").close()
    M.ready()                                                                              # its scripts, libraries and tables
    if not first: return
    os.remove(M.at("ready")); print("the first time: plain pictures, brushwork, the ruin", flush=True); import cv2, numpy as np
    def plain(what):
        r = subprocess.run([sys.executable, "-c", PLAIN + what], cwd=M.at("shapes"), capture_output=True, text=True)
        if r.returncode: sys.exit(r.stderr[-2000:])
    cv2.imwrite(M.at("data/plates/curse-look/t_s7.jpg"), np.full((1080, 1920, 3), 110, np.uint8))
    plain("import texs3, tex6; texs3.build(); tex6.noise(); tex6.puffs()"); plain("runpy.run_path('../paint/paints.py', run_name='__main__')")
    M.run("scene9.py", "site1"); M.ruin(); plain("sys.argv = ['export9.py', 'shared']; runpy.run_path('export9.py', run_name='__main__')"); open(M.at("ready"), "w").close()


def files(b): return [(M.at("files/bin", b + e), d + b + e) for e, d in ((".twbbuilding", M.ART + "Models/"), ("_fall.bytes", M.CLIPS), ("_build.bytes", M.CLIPS))]


def one(b):
    t = time.time(); said = []; env = {"TUMBLE": str(TUMBLE.get(b, 3)), **os.environ}
    for step in ("break", "build", "pack"):
        r = subprocess.run([sys.executable, os.path.join(HERE, "steps.py"), b, step], cwd=M.at("shapes"), env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
        if r.returncode: return f"{b}: {step} stopped\n{r.stdout[-2500:]}"
        said += [q for q in r.stdout.splitlines() if step == "pack" and "triangles" in q]
    for a, q in files(b): p = os.path.join(PROJECT, q); said.append(f"   {os.path.basename(a)}: " + ("not in the project yet" if not os.path.exists(p) else "the same as in the project" if open(a, "rb").read() == open(p, "rb").read() else "another than in the project"))
    return "\n".join(said) + f"\n{b}: {time.time()-t:.0f} s"


def check(b):
    import numpy as np; T = np.load(M.at("data_heavy/geo", f"A_{b}1.npz"))["T"].reshape(-1, 3, 3); w, top, low = np.abs(T[..., :2]).max(), T[..., 2].max(), -T[..., 2].min()
    bad = [s for s, no in (("WIDER THAN ITS PLOT", w > HALF + .005), ("TOO HIGH", top > HIGHEST + .005), ("BASE NOT DEEP ENOUGH", low < DEEP - .005)) if no]; print(f"{b:11s}{2*w:5.2f} m of {2*HALF:g}   top {top:4.2f}   base {low:4.2f} deep   " + ", ".join(bad)); return bool(bad)


if __name__ == "__main__":
    a = sys.argv[1:]; do = a.pop(0) if a[:1] and a[0] in ("check", "put") else "make"; a = NAMES if a == ["all"] else a
    if not a or [b for b in a if b not in NAMES]: sys.exit(__doc__ + "\n\nbuildings: " + " ".join(NAMES))
    if do == "check": sys.exit(any([check(b) for b in a]))
    if do == "put":
        for b in a:
            for f, q in files(b): shutil.copyfile(f, os.path.join(PROJECT, q)); print(q)
        sys.exit()
    print("work in", WORK, "for the project", PROJECT, flush=True); ready()
    with ThreadPoolExecutor(2) as two: [print(s, flush=True) for s in two.map(one, a)]
