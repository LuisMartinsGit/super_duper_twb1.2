"""body.py: a real human figure to build a person on: MakeHuman's base mesh, shapes and weights. Public domain (CC0, 2020).

    b = Body(1.80, male=1, age=.3, muscle=.7)          a man of 1.80 m, fetched once from GitHub (git is needed)
    b.fist("R")                                        his right hand closes; b.grip["R"] = (where a shaft runs, along which line)
    b.bones()                                          a skeleton for him, for hero.bones()
    b.skin("head", ("head", "neck"))                   a Part with the skin of these areas
    b.shell("tunic", ("chest", "spine", "upperarm"), "linen", .018)      cloth that lies on him, 18 mm off the skin, with a hem
    shapes.lighter(part, .4)                           the same Part with 40 % of its faces, on the same charts: he is far too dense as he comes

Areas: head neck chest spine hips clavicle upperarm forearm hand thigh shin foot, with _L or _R for one side.
Build on true proportions: no larger head, no larger hands, no face by hand. Leave out the skin that is covered.
"""
import json, math, os, re, subprocess, tempfile
from collections import defaultdict
from pathlib import Path
import numpy as np
from mathutils import Matrix, Vector
from . import shapes

SOURCE = "https://github.com/makehumancommunity/makehuman.git"
# our bones, and the beginnings of MakeHuman's names that go into each
INTO = [("neck", ("neck",)), ("chest", ("spine01", "spine02", "breast")), ("spine", ("spine03", "spine04")), ("hips", ("spine05", "root", "pelvis")), ("clavicle", ("clavicle", "shoulder")), ("upperarm", ("upperarm",)), ("forearm", ("lowerarm",)),
        ("thumb1", ("finger1-1",)), ("thumb2", ("finger1-",)), ("fing1", tuple(f"finger{i}-1" for i in range(2, 6))), ("fing2", ("finger",)), ("hand", ("wrist", "metacarpal")), ("thigh", ("upperleg",)), ("shin", ("lowerleg",)), ("toes", ("toe",)), ("foot", ("foot",))]
# bone: (parent, joint it starts at, joint it ends at)
BONES = dict(hips=("root", "spine05____head", "spine04____head"), spine=("hips", "spine04____head", "spine02____head"), chest=("spine", "spine02____head", "neck01____head"), neck=("chest", "neck01____head", "head____head"), head=("neck", "head____head", "head____tail"))
SIDES = dict(clavicle=("chest", "clavicle.S____head", "upperarm01.S____head"), upperarm=("clavicle", "upperarm01.S____head", "lowerarm01.S____head"), forearm=("upperarm", "lowerarm01.S____head", "wrist.S____head"), hand=("forearm", "wrist.S____head", "finger3-1.S____head"),
             thumb1=("hand", "finger1-1.S____head", "finger1-2.S____head"), thumb2=("thumb1", "finger1-2.S____head", "finger1-3.S____tail"), fing1=("hand", "finger3-1.S____head", "finger3-2.S____head"), fing2=("fing1", "finger3-2.S____head", "finger3-3.S____tail"),
             thigh=("hips", "upperleg01.S____head", "lowerleg01.S____head"), shin=("thigh", "lowerleg01.S____head", "foot.S____head"), foot=("shin", "foot.S____head", "toe2-1.S____head"), toes=("foot", "toe2-1.S____head", "toe2-3.S____tail"))


def data():
    """The folder of the figure, about 10 MB, fetched the first time. TWB_BODY names another copy."""
    d = Path(os.environ.get("TWB_BODY", Path(tempfile.gettempdir()) / "twb_makehuman"))
    if not (d / "makehuman/data/3dobjs/base.obj").exists():
        subprocess.run(["git", "clone", "--depth", "1", "--filter=blob:none", "--sparse", SOURCE, str(d)], check=True)
        subprocess.run(["git", "-C", str(d), "sparse-checkout", "set", "--no-cone", "/makehuman/data/3dobjs/base.obj", "/makehuman/data/rigs/default*", "/makehuman/data/targets/macrodetails/*", "/LICENSE.ASSETS.md"], check=True)
    return d / "makehuman/data"


def ours(n):
    side = {".L": "_L", ".R": "_R"}.get(n[-2:], ""); b = next((k for k, w in INTO if n.startswith(w)), "head"); return b + (side if b in SIDES else "")


class Body:
    def __init__(s, height=1.8, male=1.0, age=.25, muscle=.6, weight=.5, people=(1 / 3, 1 / 3, 1 / 3)):
        """male, age (0 is 25 years, 1 is 90), muscle and weight (.5 is average) run from 0 to 1. people: African, Asian, European."""
        d = data(); V, T, F, g = [], [], defaultdict(list), ""
        for l in open(d / "3dobjs/base.obj", encoding="utf-8"):
            q = l.split()
            if not q: continue
            if q[0] == "v": V.append([float(x) for x in q[1:4]])
            elif q[0] == "vt": T.append([float(x) for x in q[1:3]])
            elif q[0] == "g": g = q[1]
            elif q[0] == "f": F[g].append([tuple(int(y) - 1 for y in x.split("/")[:2]) for x in q[1:]])
        V = np.array(V); three = lambda x, n: {n[0]: max(0, 1 - 2 * x), n[1]: 1 - abs(2 * x - 1), n[2]: max(0, 2 * x - 1)}
        for sex, a in (("male", male), ("female", 1 - male)):
            for old, b in (("young", 1 - age), ("old", age)):
                for p, c in zip(("african", "asian", "caucasian"), people): s._shape(V, d / f"targets/macrodetails/{p}-{sex}-{old}.target", a * b * c)
                for m, x in three(muscle, ("minmuscle", "averagemuscle", "maxmuscle")).items():
                    for w, y in three(weight, ("minweight", "averageweight", "maxweight")).items(): s._shape(V, d / f"targets/macrodetails/universal-{sex}-{old}-{m}-{w}.target", a * b * x * y)
        body = sorted({v for f in F["body"] for v, _ in f}); lo, hi = V[body, 1].min(), V[body, 1].max(); k = height / (hi - lo); V = np.stack([V[:, 0] * k, -V[:, 2] * k, (V[:, 1] - lo) * k], 1)          # metres, up is Z, he looks toward -Y
        s.uv, s.faces, s.balls = np.array(T), F["body"], F["helper-l-eye"] + F["helper-r-eye"]; sk = json.load(open(d / "rigs/default.mhskel")); s.tree = {n: b["parent"] for n, b in sk["bones"].items()}; s.joint = {n: V[i].mean(0) for n, i in sk["joints"].items()}
        W = [dict() for _ in range(len(V))]
        for n, q in json.load(open(d / "rigs/default_weights.mhw"))["weights"].items():
            for v, w in q: W[v][n] = w
        s.V, s.W, s.grip = V, W, {}; s._join()

    def _shape(s, V, path, k):
        if k < 1e-4 or not path.exists(): return
        for l in open(path, encoding="utf-8"):
            q = l.split()
            if len(q) == 4 and q[0][0] != "#": V[int(q[0])] += [k * float(x) for x in q[1:]]

    def _join(s):
        """The weights on our bones, and the area every corner belongs to."""
        s.w = []
        for q in s.W:
            o = defaultdict(float)
            for n, w in q.items(): o[ours(n)] += w
            top = sorted(o.items(), key=lambda x: -x[1])[:4]; top = [(b, w) for b, w in top if w > .01 * top[0][1]]; t = sum(w for _, w in top) or 1; s.w.append({b: w / t for b, w in top} or {"hips": 1.0})
        f = lambda b: "hand" + b[-2:] if b.startswith(("fing", "thumb")) else "foot" + b[-2:] if b.startswith("toes") else b; s.area = [f(max(q, key=q.get)) for q in s.w]

    def turn(s, turns):
        """Bends him for good: {MakeHuman bone: matrix that turns about its joint}. Skin and joints follow."""
        M = {}
        def of(n):
            if n is None: return Matrix()
            if n not in M: M[n] = of(s.tree[n]) @ (Matrix.Translation(Vector(s.joint[f"{n}____head"])) @ turns[n].to_4x4() @ Matrix.Translation(-Vector(s.joint[f"{n}____head"])) if n in turns else Matrix())
            return M[n]
        A = {n: np.array(of(n)) for n in s.tree}; H = np.c_[s.V, np.ones(len(s.V))]
        for i, q in enumerate(s.W):
            t = sum(q.values())
            if t: s.V[i] = sum(w * (A[n] @ H[i])[:3] for n, w in q.items()) / t
        for j, p in list(s.joint.items()): n = j.split("____")[0]; m = A[n] if j.endswith("tail") else A.get(s.tree.get(n) or n, np.eye(4)); s.joint[j] = (m @ np.append(p, 1))[:3]

    def fist(s, side, close=1.0):
        """Closes a hand round a shaft of about 4 cm. grip[side] is where that shaft runs: a point and a direction."""
        J = lambda f, k, e="head": Vector(s.joint[f"finger{f}-{k}.{side}____{e}"]); d = lambda f, k: (J(f, k, "tail") - J(f, k)).normalized()
        hinge = sum((d(f, 1).cross(d(f, 2)) + d(f, 2).cross(d(f, 3)) for f in range(2, 6)), Vector()).normalized(); R = lambda ax, a: Matrix.Rotation(math.radians(a * close), 3, ax); t = {}
        for f in range(2, 6): t.update({f"finger{f}-1.{side}": R(hinge, 62), f"finger{f}-2.{side}": R(hinge, 88), f"finger{f}-3.{side}": R(hinge, 46)})
        along = (J(3, 1) - Vector(s.joint[f"wrist.{side}____head"])).normalized(); palm = along.cross(hinge); palm = palm if palm.dot(d(3, 2) - d(3, 1)) > 0 else -palm; th = d(1, 1).cross(palm).normalized()
        t.update({f"finger1-1.{side}": R(th, 34) @ R(along, 18 if hinge.dot(d(1, 1)) < 0 else -18), f"finger1-2.{side}": R(th, 34), f"finger1-3.{side}": R(th, 30)}); s.turn(t); s._join()
        q = [Vector(s.joint[f"finger{f}-{k}.{side}____head"]) for f in (2, 3, 4, 5) for k in (1, 2, 3)] + [Vector(s.joint[f"finger{f}-3.{side}____tail"]) for f in (2, 3, 4, 5)]; s.grip[side] = (sum(q, Vector()) / len(q), hinge)

    def bones(s):
        """{name: (parent, head, tail)} for hero.bones()."""
        o = {"root": (None, Vector((0, 0, 0)), Vector((0, 0, .3)))}; o.update({b: (p, Vector(s.joint[h]), Vector(s.joint[t])) for b, (p, h, t) in BONES.items()})
        for S in "LR":
            for b, (p, h, t) in SIDES.items(): o[f"{b}_{S}"] = (f"{p}_{S}" if p in SIDES else p, Vector(s.joint[h.replace(".S", "." + S)]), Vector(s.joint[t.replace(".S", "." + S)]))
        return o

    def _take(s, areas, keep):
        a = set(areas); inside = lambda v: (s.area[v] in a or s.area[v][:-2] in a) and (keep is None or keep(Vector(s.V[v]))); return [f for f in s.faces if sum(inside(v) for v, _ in f) * 2 > len(f)]

    def _part(s, name, mat, faces, V, W, dens, smooth):
        """Faces as a Part: every island of MakeHuman's own layout becomes a chart in metres."""
        P = shapes.Part(name, "root", mat, dens); P.smooth = smooth; P.round = True; ids = sorted({v for f in faces for v, _ in f}); new = {v: i for i, v in enumerate(ids)}; P.v = [Vector(V[v]) for v in ids]; P.weights = [dict(W[v]) for v in ids]; up = list(range(len(faces))); seen = {}
        def find(a):
            while up[a] != a: up[a] = up[up[a]]; a = up[a]
            return a
        for i, f in enumerate(faces):
            for q in f: up[find(i)] = find(seen.setdefault(q, i))
        isl = defaultdict(list); [isl[find(i)].append(f) for i, f in enumerate(faces)]
        area2 = lambda q: abs(sum(q[i][0] * q[(i + 1) % len(q)][1] - q[(i + 1) % len(q)][0] * q[i][1] for i in range(len(q)))) / 2; area3 = lambda q: (sum(((q[i] - q[0]).cross(q[i + 1] - q[0]) for i in range(1, len(q) - 1)), Vector())).length / 2
        for n, fs in enumerate(sorted(isl.values(), key=len, reverse=True)):
            U = [[s.uv[t] for _, t in f] for f in fs]; a = sum(area2(q) for q in U); b = sum(area3([Vector(V[v]) for v, _ in f]) for f in fs); k = math.sqrt(b / a) if a > 1e-12 else 1; x0, y0 = min(q[0] for f in U for q in f), min(q[1] for f in U for q in f)
            c = shapes.chart(P, f"isle{n}", max((q[0] - x0) * k for f in U for q in f), max((q[1] - y0) * k for f in U for q in f), kind="isle")
            for f, u in zip(fs, U): P.face([new[v] for v, _ in f], [((q[0] - x0) * k, (q[1] - y0) * k) for q in u], c)
        return P

    def skin(s, name, areas, mat="skin", keep=None, dens=1.0): return s._part(name, mat, s._take(areas, keep), s.V, s.w, dens, 60)
    def eyes(s, name="eyes", mat="ivory", dens=1.0): return s._part(name, mat, s.balls, s.V, [{"head": 1.0}] * len(s.V), dens, 60)

    def shell(s, name, areas, mat, off, keep=None, dens=1.0, hem=True, shape=None, soft=2):
        """The body's own surface pushed out by `off` metres (or off(place)). keep(place) cuts it, shape(place) moves what is left: a flare, a fold.
        hem closes its edges back to the skin, so that no edge is thin as paper. soft: how often it is smoothed, 2 for a shirt, 12 for a boot."""
        faces = s._take(areas, keep); N = defaultdict(Vector)
        for f in faces: q = [Vector(s.V[v]) for v, _ in f]; n = (q[2] - q[0]).cross(q[3 % len(q)] - q[1]); [N.__setitem__(v, N[v] + n) for v, _ in f]
        for _ in range(3):                                    # the pushed surface is smoother than skin: no nipples, no knuckles
            M = defaultdict(Vector); [M.__setitem__(v, M[v] + sum((N[w].normalized() for w, _ in f), Vector())) for f in faces for v, _ in f]; N = M
        o = off if callable(off) else lambda p: off; V = {v: Vector(s.V[v]) + n.normalized() * o(Vector(s.V[v])) for v, n in N.items()}
        A = defaultdict(list); [A[f[i][0]].extend((f[i - 1][0], f[(i + 1) % len(f)][0])) for f in faces for i in range(len(f))]
        for _ in range(soft): V = {v: p * .4 + sum((V[w] for w in A[v]), Vector()) * (.6 / len(A[v])) for v, p in V.items()}
        if shape: V = {v: Vector(shape(p)) for v, p in V.items()}
        P = s._part(name, mat, faces, V, s.w, dens, 60)
        P.hem = len(P.f)
        if hem:
            count = defaultdict(int); ids = sorted({v for f in faces for v, _ in f}); new = {v: i for i, v in enumerate(ids)}; E = [(f[i][0], f[(i + 1) % len(f)][0]) for f in faces for i in range(len(f))]; [count.__setitem__(frozenset(e), count[frozenset(e)] + 1) for e in E]; rim = [e for e in E if count[frozenset(e)] == 1]; inner = {}
            for a, b in rim:
                for v in (a, b):
                    if v not in inner: inner[v] = len(P.v); q = Vector(s.V[v]); P.v.append(q + (V[v] - q) * .25); P.weights.append(dict(s.w[v]))
            if rim: c = shapes.chart(P, "hem", sum((V[a] - V[b]).length for a, b in rim), .03, kind="isle"); u = 0
            for a, b in rim: l = (V[a] - V[b]).length; P.face((new[b], new[a], inner[a], inner[b]), ((u + l, 0), (u, 0), (u, .03), (u + l, .03)), c); u += l
        return P
