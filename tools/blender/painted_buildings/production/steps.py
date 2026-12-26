"""steps.py <id> break|build|pack: one building through the toolchain. break: cut into stones and beams and dropped in three goes. build: what can be seen of it, its shade, fires and dust, standing, breaking and going up.
pack: the files Unity reads. production.py calls these in order. TUMBLE picks the fall, PARTS only some of the three stories (plain, story, build; for pack: stand, fall, build)."""
import os, subprocess, sys, time; B, what = sys.argv[1], sys.argv[2]; os.environ["B0"] = B; HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.environ["TWB_WORK"]; t0 = time.time()
sys.path[:0] = [HERE, WORK + "/set", WORK + "/shapes", WORK + "/paint"]; sys.path += [WORK + "/age0", WORK + "/heavy"]; os.chdir(WORK + "/shapes")
if what == "break":
    print(subprocess.run([sys.executable, HERE + "/shapes/shape.py", B], capture_output=True, text=True, check=True).stdout.strip(), flush=True)
    from env import *
    [os.remove(f"{WORK}/{d}/{q}") for d in ("data/wreck", "data/build", "data/move") for q in os.listdir(f"{WORK}/{d}") if q.startswith((Q.FID + ".", Q.FID + "_", "x_" + Q.FID + "_"))]
    frac6.crack(Q.FID, target=Q.NC); sim6.fall(Q.FID, int(os.environ.get("TUMBLE", 3))); geo8.parts(Q.FID)
if what == "build":
    os.environ["LIM5"] = "1.35"
    from env import *
    import plan; sys.modules["site8"] = plan.site8; import export9 as X
    OUT = WORK + "/out/viewset/"; X.OUT = OUT; f = Q.FID; X.ALIAS[f] = B + "1"; X.SETS[B] = ("set_" + B, [f]); X.HV = plate.HV; _load = X.np.load
    X.np.load = lambda k, *a, **q: _load(plate.HV + f"A_{B}1.npz") if str(k).endswith(f"A_{f}.npz") else _load(k, *a, **q)
    # every row remembers which piece of ours it comes from and what it is made of
    take, pack_, rows_of = X.Rows.take, X.Rows.pack, X.rows_of
    def take2(s, to, src, frm): take(s, to, src, frm); s.src = getattr(s, "src", np.full(s.n, -1)); s.src[to] = frm
    X.Rows.take = take2; X.Rows.pack = lambda s: dict(pack_(s), src=[int(x) for x in getattr(s, "src", np.full(s.n, -1))], mt=list(getattr(s, "mt", [""]*s.n)))
    def rows_of2(o, L): r = rows_of(o, L); r.mt = [p[0] for p in o.pc]; return r
    X.rows_of = rows_of2; import export9b as E; E.OUT, E.rows_of = OUT, rows_of2; parts = os.environ.get("PARTS", "plain,story,build").split(",")
    if "plain" in parts: X.plain(B)
    if "story" in parts: E.story(f)
    if "build" in parts: E.build(f, plan.plan)
if what == "pack":
    import numpy as np; MY = np.load(f"{WORK}/data_mine/{B}.npz"); g = {"__name__": "packed"}; exec(compile(open(WORK + "/unity/pack.py").read(), "pack.py", "exec"), g)
    # what shows where our pieces break, and what lies about: colours of the Fortress; a broken beam is dark inside, never raw wood
    COL = dict(brka=(.213, .188, .159), brkf=(.150, .125, .100), brko=(.180, .150, .120), wstone=(.3977, .3608, .3134), ashlar=(.308, .272, .228), stone2=(.3712, .3392, .2967), mega=(.2088, .1664, .127), dstone=(.1493, .12, .0967), cream=(.4428, .3974, .3263), tile=(.0986, .1083, .1326), tilep=(.063, .0711, .0799), splint=(.128, .046, .036), char=(.066, .048, .042), red=(.2504, .0335, .029), redd=(.1745, .0253, .0227), gold=(.3382, .1952, .0925), brass=(.1463, .0879, .0435), copper=(.1822, .0718, .0445), dkiron=(.0699, .0699, .084), bplate=(.093, .0968, .1101), moa=(.192, .165, .134), ahide=(.150, .090, .058), arope=(.234, .174, .105), thatchm=(.290, .205, .108))
    def mine(T, r):
        src, mt = np.array(r["src"]), r["mt"]; k = src >= 0; T[k] = MY["rows"].reshape(-1, 9, 4)[src[k]]
        for i in np.flatnonzero(~k):
            c = COL.get(mt[i])
            if c is None: continue
            q = float(T[i, 3, 0]); w = (q*7.31) % 1; T[i, 0, :3] = np.array(c)*(.78 + .44*q if mt[i] != "moa" else 1.)*(np.array([.93, .98, 1.08])*(1-w) + np.array([1.09, 1.01, .91])*w)
        return T
    class Ours(g["File"]):
        """The packer's own file, with our paint and our lamps in it."""
        def put(s, name, a, *q): super().put(name, mine(np.asarray(a, np.float32).reshape(-1, 9, 4), s.rows).reshape(-1, 36) if name == "rows" else MY["lamps"].reshape(-1, 7) if name == "lamps" and s.stands else a, *q)
    common = g["common"]
    def ours(f, d): f.rows = d["rows"]; common(f, d)
    g.update(File=Ours, common=ours, source=lambda kind, s: f"{WORK}/out/viewset/" + dict(stand=f"set_{s}", fall=f"story_al{s}1", build=f"build_al{s}1")[kind] + ".json")
    for k in os.environ.get("PARTS", "stand,fall,build").split(","): Ours.stands = k == "stand"; g[k](B)
print(B, what, round(time.time()-t0, 1), "s", flush=True)
