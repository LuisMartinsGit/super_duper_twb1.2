"""hero.py: the Lampkeeper. He is no hero of the game. He shows how a PERSON is described to the kit: a real body, clothes on it, a staff in a closed
hand, poses, a walk whose feet stay on the ground. Copy what you need, then make it better: his detail is far below the Ledger's."""
import functools, math
from mathutils import Matrix, Vector
import numpy as np
from kit import body, mesh, shapes as K
from kit.colour import CLOTH
from kit.hero import Hero as Base
from kit.paint import smooth

R = lambda axis, deg: Matrix.Rotation(math.radians(deg), 3, axis)
UP = Vector((0, 0, 1)); STAFF = (-.95, 1.18)                  # the staff below and above his fist


@functools.lru_cache
def figure(): b = body.Body(1.78, male=1, age=.5, muscle=.45, weight=.5); b.fist("R"); b.fist("L", .35); return b


class Hero(Base):
    name, HEIGHT = "Lampkeeper", 2.25
    ZONES = [("feet", ("boot", "sole")), ("legs", ("trousers", "skirt")), ("lamp", ("lamp", "flame")), ("staff", ("staff",)), ("head", ("face", "eyes", "hood")), ("arms", ("sleeve", "hand", "cuff")), ("body", ("tunic", "cape", "cloak", "belt", "buckle", "pouch", "flask"))]
    LOWER, CLIMB, FOCAL_POINT, AROUND = ("feet", "legs"), ("feet", "legs", "body", "lamp"), "lamp", "staff"
    FOCAL, QUIET, HIDDEN = ("lamp", "head", "arms"), ("legs", "feet"), .25
    GLOW, LAMP_PARTS, DROP = (80, 8, 52), ("flame",), ("lampbar", "buckle", "flask")
    POSES, PICK = ("rest", "hero", "stride"), "A"
    CLEAR = [("staff into him", lambda p: p.name.startswith(("staff", "lamp", "flame")), lambda p: not p.name.startswith(("staff", "lamp", "flame", "hand"))), ("boot into boot", lambda p: p.name.startswith("boot") and p.name.endswith("L"), lambda p: p.name.startswith("boot") and p.name.endswith("R"))]
    LAYERS = [("tunic", "cape"), ("tunic", "skirt"), ("trousers", "skirt"), ("face", "hood"), ("sleeve", "cloak"), ("skirt", "cloak")]
    PALETTE = [("Slate", ["#39424f"]), ("Leather", ["#6d4a33"]), ("Lamplight", ["#ffc46a"]), ("Blends", ["#4a3a30", "#8a7a66", "#b9a27c"])]
    CLOSEUPS = [("Lamp", 20, 10, (-.45, -.42, 2.02), 2.4, 22), ("Hood and face", 18, 4, (0, -.05, 1.62), 2.2, 20), ("Hand on the staff", -40, 12, (-.45, -.40, 1.18), 2.0, 20), ("Belt", 10, 8, (0, -.1, 1.02), 2.4, 20), ("Cloak: a calm area", 170, 8, (0, .1, 1.1), 3.4, 24)]

    # ---- the shape
    def bones(s): b = figure(); g, a = b.grip["R"]; return {**b.bones(), "staff": ("hand_R", g, g + a * .3)}

    def model(s, cloak=True):
        b = figure(); share = (lambda P, full, light: K.lighter(P, light if K.LOD else full)); o = []; add = o.append
        add(share(b.skin("face", ("head", "neck")), .34, .10)); add(b.eyes() if not K.LOD else K.lighter(b.eyes(), .2)); [add(share(b.skin(f"hand_{S}", (f"hand_{S}",)), .42, .14)) for S in "LR"]
        # hood and shoulder cape: cloth given by a formula. u runs round him, v from the face (or the neck) outward
        def hood(u, v): a, t = math.radians(-128 + 256 * u), math.radians(-14 + 104 * v); r = math.cos(max(t, 0)) ** .55 * (1 + .05 * math.sin(math.pi * v)); low = max(0, -math.cos(a)); return (math.sin(a) * .118 * max(r, .30) * (1 + .22 * low * v), -.112 + .275 * v ** .8 + .05 * low, 1.648 + math.cos(a) * (.150 if low == 0 else .175) * max(r, .16) + .045 * v * (1 - v) * 2 * (low == 0))
        add(K.drape("hood", "cloth", hood, 24, 9, .014, weigh=lambda u, v: {"head": 1 - .5 * abs(2 * u - 1) ** 6, "chest": .5 * abs(2 * u - 1) ** 6}))
        def cape(u, v): a = math.tau * u; w = K.keys([(0, .085), (.42, .262), (1, .365)], v); d = K.keys([(0, .095), (.42, .182), (1, .235)], v); f = 1 + .05 * v * math.sin(a * 8 + 1); return (math.sin(a) * w * f, -math.cos(a) * d * f + .012, K.keys([(0, 1.560), (.42, 1.488), (1, 1.225)], v) - .025 * math.cos(2 * a) * v)
        add(K.drape("cape", "cloth", cape, 40, 6, .015, ring=True, weigh=lambda u, v: {"chest": 1 - .7 * v * abs(math.sin(math.tau * u)) ** 2, "upperarm_L" if u < .5 else "upperarm_R": .7 * v * abs(math.sin(math.tau * u)) ** 2}))
        add(share(b.shell("tunic", ("chest", "spine", "hips", "clavicle", "upperarm"), "linen", .024, keep=lambda p: p.z > .88), .45, .16))
        for S in "LR":
            e, w = Vector(b.joint[f"lowerarm01.{S}____head"]), Vector(b.joint[f"wrist.{S}____head"]); t = lambda p, e=e, w=w: (p - e).dot(w - e) / (w - e).length_squared
            add(share(b.shell(f"sleeve_{S}", (f"forearm_{S}", f"upperarm_{S}"), "linen", lambda p, t=t: .022 + .022 * smooth(.2, .9, t(p)), keep=lambda p, t=t: -.25 < t(p) < .93, soft=5), .5, .2))
            add(share(b.shell(f"trousers_{S}", (f"thigh_{S}", f"shin_{S}"), "leather", .016, keep=lambda p: .30 < p.z < .74), .4, .16)); add(share(b.shell(f"boot_{S}", (f"shin_{S}", f"foot_{S}"), "leather", .018, keep=lambda p: .075 < p.z < .44, soft=6), .4, .16))
            k, to = Vector(b.joint[f"foot.{S}____head"]), Vector(b.joint[f"toe2-3.{S}____tail"]); f = Vector((to.x - k.x, to.y - k.y, 0)).normalized(); add(K.loft(f"bootfoot_{S}", f"foot_{S}", "leather", .315, [(0, .034), (.18, .046), (.62, .056), (.86, .046), (1, .016)], [(0, .040), (.25, .062), (.55, .046), (.85, .030), (1, .016)], n=8, m=K.frame(tuple(Vector((k.x, k.y, .052)) - f * .085), tuple(Vector((k.x, k.y, .034)) + f * .23), (-f.y, f.x, 0))))
        # what hangs: a long skirt that follows the thighs, and a cloak on his left side only, so that he looks different from every side
        def leg(u, v): a = math.sin(math.tau * u) * .5 + .5; k = .75 * v; return {"hips": 1 - k, "thigh_L": k * a, "thigh_R": k * (1 - a)}
        fold = lambda a, v: 1 + v * (.055 * math.sin(a * 9 + 1) + .03 * math.sin(a * 17))
        add(K.drape("skirt", "linen", lambda u, v: (math.sin(math.tau * u) * (.195 + .17 * v) * fold(math.tau * u, v), -math.cos(math.tau * u) * (.158 + .20 * v ** .7) * fold(math.tau * u, v) + .012, 1.03 - .66 * v), 44, 7, ring=True, weigh=leg))
        def mantle(u, v): a = math.radians(62 + 150 * u); f = fold(a, v); return (math.sin(a) * (.235 + .15 * v) * f, -math.cos(a) * (.165 + .20 * v) * f + .02, 1.44 - .05 * abs(2 * u - 1) ** 3 - (1.02 + .07 * math.sin(4 * u + 1)) * v)
        if cloak: add(K.drape("cloak", "cloth", mantle, 26, 9, .016, weigh=lambda u, v: {"chest": 1 - .6 * v, "hips": .6 * v}))
        add(K.lathe("belt", "hips", "leather", [(.985, -.034), (1.0, -.02), (1.0, .02), (.985, .034)], 28, m=K.tr(0, .012, 1.035) @ Matrix.Diagonal((.208, .172, 1, 1)))); add(K.plate("buckle", "hips", "brass", [(-.034, -.034), (.034, -.034), (.034, .034), (-.034, .034)], .014, K.tr(0, -.168, 1.035), bevel=.007))
        for i, (x, y, a) in enumerate(((.180, -.105, 58), (-.185, -.09, -62))): add(K.loft(f"pouch{i}", "hips", "leather", .13, [(0, .045), (.6, .058), (1, .05)], [(0, .022), (.6, .036), (1, .02)], n=4, m=K.tr(x, y, 1.03) @ K.rot("Z", a) @ K.rot("Y", 90)))
        # the staff, along the line that runs through his closed fist
        g, ax = b.grip["R"]; ax = ax if ax.z > 0 else -ax; M = K.along(g, g + ax); L = lambda z: M @ K.tr(0, 0, z); lo, hi = STAFF
        add(K.lathe("staff", "staff", "wood", [(.001, lo), (.018, lo + .02), (.021, lo + .6), (.019, .2), (.022, hi - .3), (.017, hi - .24)], 9, m=M)); [add(K.cyl(f"staffring{i}", "staff", "brass", .027, .028, 10, L(z), bev=.006)) for i, z in enumerate((lo + .10, .16, hi - .26))]
        top = hi - .10; add(K.lathe("lampfoot", "staff", "brass", [(.018, -.16), (.03, -.145), (.075, -.125), (.082, -.105), (.05, -.095)], 12, m=L(top))); add(K.lathe("lamproof", "staff", "brass", [(.085, .085), (.092, .10), (.05, .15), (.022, .17), (.026, .19), (.001, .215)], 12, m=L(top))); add(K.gem("flame", "staff", "crystal", .046, .05, .07, .05, .03, 6, 4, L(top - .03)))
        for i in range(4): a = math.tau * (i + .5) / 4; add(K.rod(f"lampbar_{i}", "staff", "brass", tuple(L(top) @ Vector((.07 * math.cos(a), .07 * math.sin(a), -.11))), tuple(L(top) @ Vector((.076 * math.cos(a), .076 * math.sin(a), .10))), .007, 6))
        return o

    # ---- how he stands and walks
    def pose(s, BN, name="hero", turns=None, hips=(0, 0, 0), feet=None, staff=((-.40, -.30, 1.16), (.02, -.05, 1)), left=(.33, -.10, .98)):
        if name in ("rest", "bake"): return mesh.still(BN)
        b = figure(); go = name == "stride"; D = mesh.fk(BN, turns or {"spine": R("X", 4) @ R("Z", 5), "chest": R("X", 3) @ R("Z", 4), "neck": R("X", 6), "head": R("X", -3) @ R("Z", -14), "clavicle_R": R("Y", 3)}, Vector(hips) + Vector((0, 0, -.025)))
        feet = feet or ({"L": (.10, -.30, .085, -8), "R": (-.10, .34, .125, 26)} if go else {"L": (.13, -.09, .085, 0), "R": (-.13, .10, .085, 0)})
        for S, (x, y, z, tip) in feet.items(): mesh.turned(BN, D, f"foot_{S}", R("X", tip) @ R("Z", 12 if S == "L" else -12)); mesh.reach(BN, D, f"thigh_{S}", f"shin_{S}", (x, y, z), (0, -1, 0))
        mesh.hold(BN, D, "R", b.grip["R"] if b.grip["R"][1].z > 0 else (b.grip["R"][0], -b.grip["R"][1]), *staff, (-.6, .5, -.5)); mesh.reach(BN, D, "upperarm_L", "forearm_L", left, (.4, .8, -.2)); mesh.turned(BN, D, "hand_L", D["forearm_L"].to_3x3() @ R("X", -8)); return D

    def concepts(s):
        BN = s.bones(); D = s.pose(BN); make = lambda **k: mesh.freeze(s.model(**k), D)
        def pack(): return make(cloak=False) + [K.loft("frame", "root", "wood", .75, .20, .11, n=2, m=K.tr(0, .30, .95) @ K.rot("Y", -90)), K.lathe("oil", "root", "brass", [(.001, 0), (.17, .02), (.19, .2), (.17, .42), (.06, .48), (.06, .55), (.001, .56)], 16, m=K.tr(0, .42, 1.02))]
        def hat(): return [p for p in make(cloak=False) if p.name != "hood"] + [K.lathe("hat", "root", "leather", [(.001, .26), (.05, .24), (.11, .06), (.15, .03), (.36, -.03), (.37, -.045), (.12, .0)], 24, m=K.tr(0, -.02, 1.72) @ K.rot("X", 8))]
        return {"A": ("Cloak", "A long staff on one side, a heavy cloak on the other.", make), "B": ("Oil bearer", "Bent under the barrel that feeds his lamp.", pack), "C": ("Wide hat", "A hat like a second lampshade.", hat)}

    # ---- light, dark, colour
    def value(s, c):
        q = c["part"]; t = dict(boot=(.12, .22), trousers=(.14, .20), skirt=(.20, .34), tunic=(.28, .42), sleeve=(.34, .52), cape=(.42, .60), hood=(.46, .66), cloak=(.26, .52), face=(.46, .62), eyes=(.40, .60), hand=(.50, .62), belt=(.20, .26), buckle=(.60, .72), pouch=(.24, .36), staffring=(.50, .60), staff=(.24, .40), lampbar=(.60, .66), lampfoot=(.50, .62), lamproof=(.52, .74), flame=(.76, .90))
        return next(v for k, v in t.items() if q.startswith(k))

    def surface(s, q):
        """The body's charts are MakeHuman's, so clothes and skin are painted by PLACE: q.P holds where every texel is, in the bake's pose."""
        name = np.array([c["part"] for c in q.CH] + [""]); part = name[q.ID]; x, y, z = q.P[..., 0], q.P[..., 1], q.P[..., 2]; V = q.V; band = lambda a, b: ((z > a) & (z < b))
        eye = np.hypot((np.abs(x) - .031) / .020, (z - 1.655) / .011); f = (part == "face") & (y < 0); V[f] *= 1 - .45 * smooth(2.0, .8, eye[f]) - .30 * smooth(.9, .2, np.hypot(x[f] / .026, (z[f] - 1.572) / .006)); V[f] *= 1 - .35 * smooth(.012, .004, np.abs(z[f] - 1.681 - .15 * np.abs(x[f] - .03) * 0)) * (np.abs(np.abs(x[f]) - .031) < .022)
        V[(part == "cape") & band(1.24, 1.268)] *= .62; V[(part == "skirt") & band(.36, .42)] *= .70; V[np.char.startswith(part.astype(str), "boot") & band(.40, .43)] *= 1.5; e = part == "eyes"; V[e] = np.where(np.hypot(np.abs(x[e]) - .031, z[e] - 1.655) < .006, .10, V[e]); return {}

    def art(s, A, C):
        c = C["skirt.side"]; [A.line("dark", c, [(c["w"] * k / 6, .02), (c["w"] * k / 6, c["h"] - .02)], .009, .6) for k in range(6)]; A.line("light", c, [(0, .055), (c["w"], .055)], .010, .5)
        c = C["cloak.side"]; [A.line("light", c, [(.02, v), (c["w"] - .02, v)], w, a) for v, w, a in ((.05, .014, .7), (.085, .007, .5))]; c = C["belt.side"]; [A.line("dark", c, [(0, v), (c["w"], v)], .005, .6) for v in (.012, c["h"] - .012)]

    RAMPS = {"slate": [(.08, 1, -7), (.20, -1, -9), (.36, -2, -8), (.55, -2, -4), (.80, 0, 5)]}
    def ramp(s, c): return "slate" if c["mat"] == "linen" else "ivory" if c["part"] == "eyes" else Base.ramp(s, c)
    def player(s, c): return CLOTH if c["mat"] == "cloth" else 0          # the flame is not the player's: it shines in GLOW
    def lamps(s, D): b = figure(); g, ax = b.grip["R"]; ax = ax if ax.z > 0 else -ax; return [(D["staff"] @ (g + ax * (STAFF[1] - .08)), 6, .05)]

    # ---- movement
    FEET = {f"foot_{S}": (.10 * k, 0, 0) for S, k in (("L", 1), ("R", -1))}
    def clips(s):
        BN = s.bones(); idle, walk, n, v, stay = [], [], 32, 1.6, .60; T = n / 30; step = v * T * stay
        for i in range(61): a = math.tau * i / 60; idle.append(s.pose(BN, hips=(.006 * math.sin(a), 0, .006 * math.cos(a)), turns={"spine": R("X", 4 + .8 * math.sin(a)) @ R("Z", 5), "chest": R("X", 3 + .6 * math.sin(a + .6)) @ R("Z", 4), "neck": R("X", 6), "head": R("X", -3) @ R("Z", -14 + 3 * math.sin(a))}))
        for i in range(n + 1):
            f = {}
            for S, x, o in (("L", .10, 0), ("R", -.10, .5)):
                p = (i / n + o) % 1
                if p < stay: f[S] = (x, -step / 2 + step * p / stay, .085, 0)
                else: q = (p - stay) / (1 - stay); e = q * q * (3 - 2 * q); f[S] = (x, step / 2 - step * e, .085 + .11 * math.sin(math.pi * q), 32 * math.sin(math.pi * q) * (1 - q))
            a = math.tau * i / n; walk.append(s.pose(BN, feet=f, hips=(.018 * math.sin(a), 0, -.02 + .016 * math.cos(2 * a)), staff=((-.40, -.32 - .10 * math.sin(a), 1.18), (.02, -.10 - .10 * math.sin(a), 1)), left=(.32, -.05 + .22 * math.sin(a), .98), turns={"spine": R("X", 7) @ R("Z", 5 * math.sin(a)), "chest": R("X", 3) @ R("Z", 6 * math.sin(a)), "neck": R("X", 2), "head": R("X", -4) @ R("Z", -8 * math.sin(a))}))
        return {"Idle": dict(frames=idle, loop=True), "Walk": dict(frames=walk, loop=True, speed=v)}
