"""The economic buildings of Alanthor made again, from their shapes to the files Unity reads. What they are: README.md in this folder.

    python3 make.py guild1 mine3        these: standing, breaking, going up
    python3 make.py all                 all ten
    python3 make.py stand farm2         only as it stands (half a minute), when nothing but the shape is being tried
    python3 make.py check               plots, heights, bases; and every version of every node, at every turn, against the Guild and the Mine
    python3 make.py put guild1 mine3    copy what was made into the project (also: put all)

Needs what ../make.py needs (gcc, Python 3.13, bpy, numpy, scipy, opencv, pillow), and none of the texture packs: how these are painted
stands in look.py, in the numbers of the finished Fortress. Work lies in twb-economy in the system's temp folder (TWB_ECONOMY puts it elsewhere)."""
import importlib, os, shutil, subprocess, sys, time
import where; from where import HERE, IDS, PROJECT, TOOLS, at
CLIP = os.path.join(HERE, "clip"); PB = at("tools"); ENV = {**os.environ, "TWB_WORK": PB, "TWB_PROJECT": PROJECT, "TWB_ECONOMY": where.WORK, "TWB_CLIPS": at("clip")}
KINDS = ((".twbbuilding", "Assets/GameData/Art/PaintedBuildings/Models/"), ("_fall.bytes", "Assets/Resources/PaintedBuildings/"), ("_build.bytes", "Assets/Resources/PaintedBuildings/"))
LIBS = dict(geo=os.path.join(HERE, "geo.c"), skin=os.path.join(TOOLS, "paint", "skin.c"), wear=os.path.join(TOOLS, "wear.c"))


def libs():
    os.makedirs(at("lib"), exist_ok=True); os.makedirs(at("files"), exist_ok=True)
    for n, src in LIBS.items():
        so = at("lib", n + ".so")
        if not os.path.exists(so) or os.path.getmtime(src) > os.path.getmtime(so): subprocess.run(["gcc", "-O3", "-march=native", "-ffast-math", "-fopenmp", "-w", "-shared", "-fPIC", src, "-o", so, "-lm"], check=True)


def run(*args, **env):
    t = time.time(); r = subprocess.run([sys.executable, *map(str, args)], cwd=os.path.join(PB, "shapes"), env={**ENV, **env}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
    print(f"   {' '.join([os.path.basename(args[0]), *map(str, args[1:])])}  {time.time()-t:.0f} s", flush=True)
    if r.returncode: sys.exit(r.stdout[-3000:] + f"\n{args[0]} stopped")


def stand(id):
    from kit import K; import bake
    n, level = where.split(id); K.clear(); getattr(importlib.import_module(n), n)(level); bake.Model(K, id).bake().save(at("files", id + ".twbbuilding"))


def clips(id):
    """Cut into stones and beams, dropped in three goes, told as a story, cut once more and put in the order it goes up."""
    for d in ("data/wreck", "data/build", "data/move"):
        for q in os.listdir(os.path.join(PB, d)):
            if where.split(id)[0] + str(where.split(id)[1]) in q: os.remove(os.path.join(PB, d, q))
    run(os.path.join(CLIP, "dump.py"), id)
    for step in ("frac", "sim", "story", "geo", "plan"): run(os.path.join(CLIP, "breakit.py"), step, B0=id)
    for kind in ("fall", "build"): run(os.path.join(CLIP, "packit.py"), kind, id)


def files(id): return [(at("files", id + e), d + id + e) for e, d in KINDS]


if __name__ == "__main__":
    what = sys.argv[1:]; how = what.pop(0) if what[:1] and what[0] in ("put", "stand", "check") else ""; what = IDS if what == ["all"] or how == "check" and not what else what; wrong = [s for s in what if s not in IDS]
    if not what or wrong: sys.exit(__doc__ + f"\n\nbuildings: {' '.join(IDS)}" + (f"\nnot known: {' '.join(wrong)}" if wrong else ""))
    if how == "put":
        for id in what:
            for a, b in files(id):
                if os.path.exists(a): shutil.copyfile(a, os.path.join(PROJECT, b)); print(b)
        sys.exit()
    libs()
    if how == "check": import checks; sys.exit(checks.all(what))
    if not how: import clip.tools as tools; tools.ready(PB)
    for id in what:
        t = time.time(); print(id, flush=True); stand(id)
        if not how: clips(id)
        for a, b in files(id):
            q = os.path.join(PROJECT, b)
            if os.path.exists(a) and os.path.getmtime(a) >= t: print(f"   {os.path.basename(a)}: {'the same as in the project' if os.path.exists(q) and open(a, 'rb').read() == open(q, 'rb').read() else 'another than in the project' if os.path.exists(q) else 'not in the project yet'}")
        print(f"   {time.time()-t:.0f} s in all", flush=True)
