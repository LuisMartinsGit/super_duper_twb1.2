"""The sect buildings and the Litharch's five wards, from their shapes to the files Unity reads. What they are: README.md in this folder.

    python3 make.py stonehold wardheal     these: standing, breaking, going up
    python3 make.py all                    all nine
    python3 make.py stand reliquary        only as it stands, when nothing but the shape is being tried
    python3 make.py check                  plots, heights, bases, moving parts and lamps
    python3 make.py put all                copy what was made into the project

They go through the economy's tools (../economy), which break and build with the Fortress's own: only the shapes, the settings and the order of the work are here.
Needs what ../make.py needs (gcc, Python 3.13, bpy, numpy, scipy, opencv, pillow), and none of the texture packs. Work lies in twb-sects in the system's temp folder
(TWB_SECTS puts it elsewhere)."""
import os, shutil, subprocess, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(os.path.dirname(HERE), "economy")]
import where; from where import ECONOMY, IDS, PROJECT, TOOLS, at
CLIP = os.path.join(ECONOMY, "clip"); PB = at("tools"); ENV = {**os.environ, "TWB_WORK": PB, "TWB_PROJECT": PROJECT, "TWB_SECTS": where.WORK, "TWB_CLIPS": at("clip")}
KINDS = ((".twbbuilding", "Assets/GameData/Art/PaintedBuildings/Models/"), ("_fall.bytes", "Assets/Resources/PaintedBuildings/"), ("_build.bytes", "Assets/Resources/PaintedBuildings/"))
LIBS = dict(geo=os.path.join(ECONOMY, "geo.c"), skin=os.path.join(TOOLS, "paint", "skin.c"), wear=os.path.join(TOOLS, "wear.c"))
PLOT = {**{k: 8. for k in IDS[:4]}, **{k: 2. for k in IDS[4:]}}; HIGHEST, DEEP = {8.: 10.6, 2.: 3.6}, {8.: 3.3, 2.: .85}       # metres: no higher than the level 1 Fortress; a base for the steepest slope


def libs():
    os.makedirs(at("lib"), exist_ok=True); os.makedirs(at("files"), exist_ok=True)
    for n, src in LIBS.items():
        so = at("lib", n + ".so")
        if not os.path.exists(so) or os.path.getmtime(src) > os.path.getmtime(so): subprocess.run(["gcc", "-O3", "-march=native", "-ffast-math", "-fopenmp", "-w", "-shared", "-fPIC", src, "-o", so, "-lm"], check=True)


def run(*args, **env):
    t = time.time(); r = subprocess.run([sys.executable, os.path.join(HERE, "through.py"), *map(str, args)], cwd=os.path.join(PB, "shapes"), env={**ENV, **env}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
    print(f"   {' '.join([os.path.basename(args[0]), *map(str, args[1:])])}  {time.time()-t:.0f} s", flush=True)
    if r.returncode: sys.exit(r.stdout[-3000:] + f"\n{args[0]} stopped")
    [print("  ", q.strip()) for q in r.stdout.splitlines() if "stages" in q or "in the air" in q]


def shape(id):
    from crystal import K; import shapes; K.clear(); getattr(shapes, id)(); return K


def stand(id):
    K = shape(id); import bake; m = bake.Model(K, id); m.bake().save(at("files", id + ".twbbuilding")); return m


def clips(id):
    """Cut into blocks, dropped in three goes, told as a story, cut once more and put in the order it goes up."""
    for d in ("data/wreck", "data/build", "data/move"):
        for q in os.listdir(os.path.join(PB, d)):
            if id + "1" in q: os.remove(os.path.join(PB, d, q))
    run(os.path.join(CLIP, "dump.py"), id)
    for step in ("frac", "sim", "story", "geo", "plan"): run(os.path.join(CLIP, "breakit.py"), step, *([os.environ["TUMBLE"]] if step == "sim" and "TUMBLE" in os.environ else []), B0=id)
    for kind in ("fall", "build"): run(os.path.join(CLIP, "packit.py"), kind, id)


def check(id):
    import numpy as np; K = shape(id); P = [p for p in K.pieces if p is not None]; T = np.concatenate([p["T"].reshape(-1, 3) for p in P]); w, top, low = np.abs(T[:, :2]).max(), T[:, 2].max(), -T[:, 2].min(); s = PLOT[id]
    bad = [q for q, no in (("WIDER THAN ITS PLOT", w > s/2 + .005), ("TOO HIGH", top > HIGHEST[s] + .005), ("BASE NOT DEEP ENOUGH", low < DEEP[s] - .005), ("TOO MANY MOVING PARTS", len(K.movers) > 32), ("TOO MANY LAMPS", len(K.lamps) > 24)) if no]
    print(f"{id:12s}{2*w:5.2f} m of {s:g}   top {top:5.2f}   base {low:4.2f} deep   {sum(len(p['T']) for p in P):6d} triangles, {len(P)} pieces, {len(K.movers)} move, {len(K.lamps)} lamps   " + ", ".join(bad)); return bool(bad)


def files(id): return [(at("files", id + e), d + id + e) for e, d in KINDS]


if __name__ == "__main__":
    what = sys.argv[1:]; how = what.pop(0) if what[:1] and what[0] in ("put", "stand", "check") else ""; what = IDS if what == ["all"] or how == "check" and not what else what; wrong = [s for s in what if s not in IDS]
    if not what or wrong: sys.exit(__doc__ + f"\n\nthey are: {' '.join(IDS)}" + (f"\nnot known: {' '.join(wrong)}" if wrong else ""))
    if how == "put":
        for id in what:
            for a, b in files(id):
                if os.path.exists(a): shutil.copyfile(a, os.path.join(PROJECT, b)); print(b)
        sys.exit()
    libs()
    if how == "check": sys.exit(any([check(id) for id in what]))
    if not how:
        import importlib.util; s = importlib.util.spec_from_file_location("clip_tools", os.path.join(CLIP, "tools.py")); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); m.ready(PB)
    for id in what:
        t = time.time(); print(id, flush=True); stand(id)
        if not how: clips(id)
        for a, b in files(id):
            q = os.path.join(PROJECT, b)
            if os.path.exists(a) and os.path.getmtime(a) >= t: print(f"   {os.path.basename(a)}: {'the same as in the project' if os.path.exists(q) and open(a, 'rb').read() == open(q, 'rb').read() else 'another than in the project' if os.path.exists(q) else 'not in the project yet'}")
        print(f"   {time.time()-t:.0f} s in all", flush=True)
