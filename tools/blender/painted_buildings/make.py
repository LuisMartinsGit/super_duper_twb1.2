"""The painted buildings made again, from their shapes to the files Unity reads. What each part does and how to go on from here: README.md.

    python3 make.py al1 house           these buildings: standing, breaking, going up
    python3 make.py all                 all of them
    python3 make.py walls               Alanthor's stone wall: fifteen pieces and two engines
    python3 make.py towers              the Battle Tower, levels 1 to 3
    python3 make.py sheets              brushwork, grounds and pictures, and the table of the lands
    python3 make.py put al1 house       copy what was made into the project (also: put all, put sheets)

The scripts are copied to a folder of work first (TWB_WORK, or twb-painted-buildings in the system's temp folder) with the
paths filled in: <work>/ is that folder and <project>/ the Unity project (TWB_PROJECT, or the one this file lies in)."""
import os, shutil, subprocess, sys, tempfile, time
HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.environ.get("TWB_PROJECT") or os.path.join(HERE, "..", "..", ".."))
WORK = os.path.abspath(os.environ.get("TWB_WORK") or os.path.join(tempfile.gettempdir(), "twb-painted-buildings"))
FORTRESS = "site1 age01 al1 al2 al3 fe1 fe2 fe3 ru1 ru2 ru3".split()                       # the ruin, the Shelter, three levels a culture
AGE0 = "house gatherer ironpit veilpit barracks lookout temple vault palsection palhub palgate".split()
WALLS = "wallseg1 wallhub1 walltower1 wallgate1 wallseg2 wallhub2 walltower2 wallgate2 wallbal2 wallseg3 wallhub3 walltower3 wallgate3 wallbal3 wallcan3".split()          # Alanthor's stone wall (walls/), three levels
TOWERS = "battletower1 battletower2 battletower3".split()                                   # the Battle Tower, which stands by itself: made of the wall's parts, by the wall's tools
ENGINES = "wallballista wallcannon".split()                                                # the machines on its engine towers: they break and go up by themselves
TUMBLE = dict(fe2=7, fe3=4, wallseg1=5, wallseg2=5, wallseg3=4, battletower3=4)                       # the falls in which the great wheels and horns stay on the plot, and nothing is left hanging (shapes/seeds.py tried them); 3 for all others
CODE = {d: d for d in "shapes age0 heavy paint set walls".split()} | {"unity": ""}               # folder of work: folder here
LIBS = {"shapes/paint.so": "paint.c", "shapes/real.so": "real.c", "shapes/wx6.so": "real6.c", "shapes/raster.so": "raster.c", "shapes/seez.so": "seez.c", "heavy/libbrush.so": "brush.c",
        "heavy/libmapreal.so": "mapreal.c", "paint/libpaint2.so": "paint2.c", "paint/libskin.so": "skin.c", "unity/wear.so": "wear.c"}
DIRS = "data/geo5t data/geo data/tex3 data/plates/curse-look data/wreck data/build data/move data_heavy/geo data_heavy/paint data_age0/geo out/view9 out/view10 out/view12 out/viewset out/decals files/stand files/bin sheets/Textures sheets/Shaders".split()
ART, CLIPS, PAINT = "Assets/GameData/Art/PaintedBuildings/", "Assets/Resources/PaintedBuildings/", "Assets/Shaders/PaintedBuildings/"
at = lambda *p: os.path.join(WORK, *p)
newer = lambda a, b: not os.path.exists(b) or os.path.getmtime(a) > os.path.getmtime(b)


def run(script, *args, **env):
    t = time.time(); r = subprocess.run([sys.executable, at("shapes", script), *map(str, args)], cwd=at("shapes"), env={**os.environ, **{k: str(v) for k, v in env.items()}}, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, errors="replace")
    print(f"   {' '.join([os.path.basename(script), *map(str, args)])}  {time.time()-t:.0f} s", flush=True)
    if r.returncode: sys.exit(r.stdout[-3000:] + f"\n{script} stopped")


def ready():
    """Scripts that changed go over; pictures, brushwork and the ruin are made the first time."""
    for d in DIRS: os.makedirs(at(d), exist_ok=True)
    for d, here in CODE.items():
        os.makedirs(at(d), exist_ok=True)
        for fn in os.listdir(os.path.join(HERE, here)):
            a, b = os.path.join(HERE, here, fn), at(d, fn)
            if fn.endswith((".py", ".c")) and fn not in ("make.py", "check.py") and newer(a, b): s = open(a, encoding="utf-8").read().replace("<work>", WORK).replace("<project>", PROJECT); open(b, "w", encoding="utf-8").write(s)
    stale = max(os.path.getmtime(at(d, f)) for d in CODE for f in os.listdir(at(d)) if f.endswith(".c"))
    for so, src in LIBS.items():
        if not os.path.exists(at(so)) or os.path.getmtime(at(so)) < stale: subprocess.run(["gcc", "-O3", "-march=native", "-ffast-math", "-fopenmp", "-w", "-shared", "-fPIC", at(os.path.dirname(so), src), "-o", at(so), "-lm"], check=True)
    for fn, to in (("flips.json", "data_heavy"), ("peers.json", "data"), ("tests.json", "data")): shutil.copy(os.path.join(HERE, "data", fn), at(to, fn))
    if not os.path.exists(at("data/geo5")): os.symlink(at("data/geo5t"), at("data/geo5"))
    if os.path.exists(at("ready")): return
    print("the first time: pictures, brushwork, the ruin", flush=True); import cv2, numpy as np
    cv2.imwrite(at("data/plates/curse-look/t_s7.jpg"), np.full((1080, 1920, 3), 110, np.uint8))             # a view the scripts measure in; only its size counts
    subprocess.run([sys.executable, "-c", "import texs3, tex6; texs3.build(); tex6.noise(); tex6.puffs()"], cwd=at("shapes"), check=True, stdout=subprocess.DEVNULL)
    run("../paint/paints.py"); run("scene9.py", "site1"); ruin(); run("export9.py", "shared"); open(at("ready"), "w").write("")


def ruin():
    for e in (".npz", ".json"): shutil.copy(at("data_heavy/geo/A_site1" + e), at("data/geo5t"))             # every Fortress is broken and built against these stones


def clean(f):
    """What was worked out from an earlier shape of it."""
    for d in ("data/wreck", "data/build", "data/move"): [os.remove(at(d, q)) for q in os.listdir(at(d)) if q.startswith((f + ".", f + "_", "x_" + f + "_"))]


def fortress(f):
    os.environ.pop("SKIN", None)
    if f[:2] == "fe": os.environ["SKIN"] = "fe"                                             # black stone and rusted metal (age0/skin_fe.py); its three levels have no B0 to go by
    clean(f); run("scene9.py", f)                                                          # the shape
    if f == "site1": ruin()
    else:
        run("frac6.py", f); run("sim6.py", f, TUMBLE.get(f, 3)); run("geo8.py", f)         # cut into stones and beams, dropped, and in the order it goes up
        run("export9.py", "story", f); run("export9.py", "build", f)
    run("../unity/stand.py", f); pack(f, ("stand",) if f == "site1" else ("stand", "fall", "build"))


def age0(b):
    f = "ag" + b + "1"; clean(f); run("scene9.py", b + "1"); run("../set/run9.py", "frac", B0=b); run("../set/run9.py", "sim", TUMBLE.get(b, 3), B0=b); run("../set/run9.py", "geo", B0=b); run("../set/export_set.py", B0=b); pack(b, ("stand", "fall", "build"))
    if b == "palgate": run("../unity/doors.py")                                            # its two leaves turn


def wall(b):
    f = "ag" + b + "1"; clean(f); run("../walls/wscene.py", b); w = lambda *a: run("../walls/wrun.py", *a, B0=b)
    w("frac"); w("sim", TUMBLE.get(b, 3)); w("geo"); w("story"); w("build"); run("../walls/quick.py", b, "x"); pack(b, ("fall", "build"))


def pack(s, kinds):
    for k in kinds: run("../unity/pack.py", k, s)


def sheets():
    import cv2, io, numpy as np; from PIL import Image
    run("export9.py", "shared"); run("../unity/sheets.py"); run("decal6.py", "burnt"); to = at("sheets/Textures") + "/"
    cv2.imwrite(to + "Painted Fire.jpg", cv2.imread(at("data/tex3/fire.png")), [cv2.IMWRITE_JPEG_QUALITY, 88]); Image.fromarray(cv2.imread(at("data/tex3/smoke6.png"))[..., ::-1]).save(to + "Painted Smoke.jpg", quality=90, subsampling=0)
    f = io.BytesIO(); Image.open(at("out/decals/Fortress_ground_burnt.png")).save(f, "WEBP", quality=80, alpha_quality=85, method=6, exact=True); cv2.imwrite(to + "Painted Burnt Earth.png", cv2.imdecode(np.frombuffer(f.getvalue(), np.uint8), -1))      # by way of WebP, as the approved one went


def files(s):
    """(made here, its place in the project)"""
    if s == "sheets": return [(at("sheets/Textures", f), ART + "Textures/" + f) for f in sorted(os.listdir(at("sheets/Textures")))] + [(at("sheets/Shaders/TWBPaintedLands.hlsl"), PAINT + "TWBPaintedLands.hlsl")]
    return [(at("files/bin", s + e), d + s + e) for e, d in ((".twbbuilding", ART + "Models/"), ("_fall.bytes", CLIPS), ("_build.bytes", CLIPS)) if s != "site1" or e == ".twbbuilding"]


def compare(s):
    for a, b in files(s):
        q = os.path.join(PROJECT, b); same = os.path.exists(q) and open(a, "rb").read() == open(q, "rb").read(); print(f"   {os.path.basename(a)}: {'the same as in the project' if same else 'another than in the project' if os.path.exists(q) else 'not in the project yet'}")


if __name__ == "__main__":
    what = sys.argv[1:]; put = what[:1] == ["put"]; what = what[put:]; ALL = FORTRESS + AGE0 + WALLS + ENGINES + TOWERS; what = ALL if what == ["all"] else WALLS + ENGINES if what == ["walls"] else TOWERS if what == ["towers"] else what; wrong = [s for s in what if s not in ALL + ["sheets"]]
    if not what or wrong: sys.exit(__doc__ + f"\n\nbuildings: {' '.join(ALL)}" + (f"\nnot known: {' '.join(wrong)}" if wrong else ""))
    if put:
        for s in what:
            for a, b in files(s): os.makedirs(os.path.dirname(os.path.join(PROJECT, b)), exist_ok=True); shutil.copyfile(a, os.path.join(PROJECT, b)); print(b)
        sys.exit()
    print("work in", WORK, "for the project", PROJECT, flush=True); ready()
    for s in what: os.environ.pop("SKIN", None); t = time.time(); print(s, flush=True); sheets() if s == "sheets" else fortress(s) if s in FORTRESS else wall(s) if s in WALLS + ENGINES + TOWERS else age0(s); compare(s); print(f"   {time.time()-t:.0f} s in all", flush=True)
