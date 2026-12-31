"""hero.py: the Ledger as the kit wants it. Its shapes are in model.py, its drawn lines in lines.py, its signs in runes.py, its walk in motion/."""
import json, math, subprocess, sys
import bpy, cv2
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from kit import shapes, stage
from kit.colour import CLOTH, CRYSTAL, TRIM, lab2lin, swatch
from kit.hero import Hero as Base
from kit.paint import smooth
import lines, model, runes
from model import BM, SCUTTLE, U, rot, tr

# lightness of each part at its lowest and its highest point. The lower body stays dark and close together, contrast opens up above the turntable
VALUES = {
    "talon": (.10, .20), "ankle": (.27, .33), "tibia": (.22, .37), "ram2": (.27, .27), "ram2sleeve": (.13, .13), "kneegear": (.19, .23), "kneeaxle": (.44, .50),
    "femur": (.27, .41), "greave": (.38, .55), "ram": (.29, .29), "ramsleeve": (.14, .14), "coxa": (.13, .16), "strut": (.12, .12), "hub": (.17, .31), "turntable": (.24, .28), "waist": (.22, .32),
    "core": (.11, .14), "beam": (.15, .18), "strutB": (.14, .14), "hinge": (.15, .15), "hingegear": (.26, .30), "cog": (.40, .50), "cogaxle": (.16, .16),
    "wheel": (.76, .84), "drumaxle": (.15, .17), "drumgear": (.28, .36), "cup": (.52, .64), "claw": (.58, .78), "conduit": (.80, .86), "crystal": (.70, .86),
    "shoulder": (.13, .16), "pauldron": (.58, .82), "upperarm": (.17, .20), "elbowgear": (.23, .27), "elbowaxle": (.46, .52), "forearm": (.44, .64), "palm": (.17, .20),
    "fing0a": (.36, .42), "fing1a": (.36, .42), "thumba": (.34, .38), "fing0k": (.17, .2), "fing1k": (.17, .2), "thumbk": (.17, .2), "fing0b": (.56, .66), "fing1b": (.56, .66), "thumbb": (.52, .6),
    "gauge": (.56, .70), "lens": (.48, .64), "uprod": (.32, .32), "uprods": (.42, .50), "wristring": (.54, .66), "tendon0": (.34, .34), "tendon1": (.34, .34), "bob": (.70, .80), "shard": (.66, .84),
    "rail0": (.60, .66), "rail1": (.62, .70), "window": (.50, .64), "pointer": (.80, .80), "card": (.30, .40), "cogb": (.27, .33), "cogbaxle": (.44, .48), "cogc": (.46, .54), "cogcaxle": (.16, .16),
    "jack": (.36, .36), "jacksleeve": (.30, .42), "jackcap": (.52, .58), "ferrule0": (.56, .62), "ferrule1": (.58, .66),
    "spine": (.24, .36), "rib": (.48, .60), "ribbon": (.46, .68), "cover": (.27, .44), "guardT": (.62, .82), "guardB": (.52, .70), "clasp": (.28, .36), "medallion": (.42, .54),
}
DARK = dict(page=(.13, .23), pageback=(.17, .27), rim=(.52, .60), inner=(.17, .22), tab=(.70, .78))            # the developer's choice, 2026-12-23
LIGHT = dict(page=(.40, .66), pageback=(.36, .52), rim=(.74, .80), inner=(.14, .18), tab=(.30, .34))
VALUES["cover"] = (.23, .40)
LEG = {"talon", "ankle", "tibia", "ram2", "ram2sleeve", "kneegear", "kneeaxle", "femur", "greave", "ram", "ramsleeve", "coxa", "strut", "hub"}


class Hero(Base):
    name, HEIGHT = "Ledger", 3.9
    ZONES = [("feet", ("talon", "ankle")), ("counter", ("strutB", "hingegear", "wheel", "drum", "rail", "window", "pointer", "card", "cog", "jack", "core", "beam")), ("legs", ("femur", "tibia", "greave", "kneegear", "kneeaxle", "ram", "coxa", "strut")),
             ("hub", ("hub", "turntable", "waist", "bob")), ("crystal", ("crystal", "shard")), ("cup", ("cup", "claw", "conduit", "ferrule")), ("pages", ("page", "tab")), ("arms", ("shoulder", "pauldron", "upperarm", "uprod", "forearm", "elbow", "gauge", "lens", "wristring", "tendon", "palm", "fing", "thumb")),
             ("book", ("cover", "guard", "clasp", "medallion", "spine", "rib", "hinge", "ribbon"))]
    LOWER, CLIMB, FOCAL_POINT, AROUND = ("feet", "legs", "hub"), ("feet", "legs", "arms", "crystal"), "crystal", "pages"
    FOCAL, QUIET = ("counter", "arms", "crystal", "pages"), ("legs", "feet")
    EDGE_PARTS = {"talon": 2.3, "ankle": 1.8, "tibia": 1.45, "femur": 1.35, "greave": 1.3, "kneegear": 1.5, "hub": 1.3}      # dark legs need a lighter rim to hold on dark ground
    CALM, NOT_ROUND, CLIMBS = ("femur", "tibia", "forearm", "hub", "waist", "talon"), ("medallion",), (.2, 2.7)
    LAMP_PARTS = ("crystal", "shard")
    DROP = ("tendon0", "tendon1", "uprod", "uprods", "ferrule0", "ferrule1", "jackcap", "cogbaxle", "cogcaxle", "cogaxle", "elbowaxle", "strut", "card3", "card4", "strutB", "ram", "ram2")
    POSES = ("rest", "hero", "fold", "work")
    CLEAR = [("legs into the upper body", lambda p: p.bone.startswith("leg"), lambda p: not p.bone.startswith("leg") and p.bone != "lower"),
             ("arms into the body", lambda p: p.bone.startswith(("forearm", "hand", "fing", "thumb")), lambda p: not p.bone.startswith(("forearm", "hand", "fing", "thumb", "upperarm", "leg")) and not p.name.startswith(("shoulder", "pauldron")))] + [
             (f"leg {i} into the next", lambda p, i=i: p.bone.startswith(f"leg{i}"), lambda p, i=i: p.bone.startswith(f"leg{(i + 1) % 5}")) for i in range(5)]
    FEET = {f"leg{i}_tarsus": tuple(rot("Z", a) @ model.solve(*model.REST)[3]) for i, a in enumerate(model.LEGA)}
    CLOSEUPS = [("Crystal: cut facets, small shards", 10, 16, (0, -.42, 2.78), 5.6, 22.5), ("Counter: window, punched cards", 14, 17, (.02, -.5, 1.90), 4.3, 17), ("Gears that mesh, lift rams", 154, 5, (.44, -.02, 2.08), 4.2, 15.5), ("Arm: gauge, tendons, wrist ring", 50, 28, (1.02, -1.10, 2.52), 4.7, 20.5), ("Cover: a calm area", 198, 20, (0, .45, 2.55), 6.2, 26)]

    # ---- what the developer was asked, your pick first
    PICK, leaves, enamel = "D", DARK, "midnight"
    CLAY = dict(body=.30, dark=.115, plate=.46, ribbon=.20)
    VALUE_CHOICE = [("Dark pages", "Crystal and streams jump out. Best base for neon.", {}), ("Light pages", "Reads as a paper book at once. Neon will look weaker.", dict(leaves=LIGHT))]
    COLOUR_CHOICE = [("Midnight enamel", "Night-sky blue. Brass and cyan stand out most.", {}), ("Oxblood leather", "Antique ledger. Warm, but near maroon and brown.", dict(enamel="oxblood")), ("Verdigris copper", "Aged metal, but the teal player almost vanishes.", dict(enamel="verdigris"))]
    PALETTE = [("Brass", [swatch(60, 6, 48)]), ("Midnight", [swatch(20, 4, -18)]), ("Aether cyan", [swatch(74, -28, -24)]), ("Blends: bronze, gold, page, ivory", [swatch(*q) for q in ((34, 5, 25), (47, 11, 52), (70, 5, 58), (16, 1, -11), (38, -13, 1), (33, 2, -19), (80, 1, 17))])]
    def TURNS(s, p): return not p.bone.startswith("leg") and p.bone != "lower"      # the legs stand, the rest turns

    def concepts(s):
        """The four of 2026-12-23. They are older than the kit: concepts/ builds Blender objects, which become Parts here."""
        sys.path.insert(0, str(s.dir / "concepts")); import variants
        def make(key):
            old = set(bpy.data.objects); variants.build(key, {n: bpy.data.materials.new(n) for n in ("body", "dark", "plate", "crystal", "ribbon")}); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); out = []; new = [o for o in bpy.data.objects if o not in old]
            for o in new:
                if o.type != "MESH": continue
                e = o.evaluated_get(dg); me = e.to_mesh(); up = o
                while up and up.name.split(".")[0] not in ("lower", "upper"): up = up.parent
                P = shapes.Part(o.name, up.name.split(".")[0] if up else "lower", me.materials[0].name.split(".")[0]); P.smooth = 35; c = shapes.chart(P, "all", 1, 1); P.v = [e.matrix_world @ v.co for v in me.vertices]; [P.face(f.vertices, [(0, 0)] * len(f.vertices), c) for f in me.polygons]; out.append(P); e.to_mesh_clear()
            [bpy.data.objects.remove(o) for o in new]; return out
        return {k: (n, t, lambda k=k: make(k)) for k, n, t in (("A", "Orrery", "Crystal inside a ringed eye. Celestial, scholarly."), ("B", "Engine", "Number columns on a hunched barrel. Crystal as the prow."), ("C", "Shard", "One huge crystal in a brass cup. Simple and loud."), ("D", "Open Ledger", "A book opened to show the machine. Crystal in the gutter."))}

    def model(s): return model.build_parts()
    def bones(s): return model.bones()

    def pose(s, BN, name="hero", yaw=0, **kw):
        if name in ("rest", "bake"): return model.pose(BN, None, lean=0, right="neutral", left="neutral")
        return model.pose(BN, SCUTTLE, yaw=yaw, **{**dict(hero={}, fold=dict(close=1, right="reach"), work=dict(right="reach", left="reach"))[name], **kw})

    # ---- light and dark
    def value(s, c):
        q, tag = c["part"], c["tag"]
        if q.startswith("page"): return s.leaves["rim" if tag == "rim" else "pageback" if tag == "back" else "page"]
        if q.startswith("tab"): return s.leaves["tab"]
        if q == "cover" and tag != "back": return s.leaves["inner"] if tag == "front" else (.50, .62)
        return VALUES[q]

    def shade(s, c):
        if c["tag"] == "rim" and c["part"].startswith(("page", "cover")): return .22
        return .44 if c["part"] in ("pauldron", "forearm", "claw", "cup") else Base.shade(s, c)

    def surface(s, q):
        """The crystal's planes, the wheels' flanks, the dial and the folds of the ribbon."""
        V, N, ID, S = q.V, q.N, q.ID, q.size; out = {}
        for c in q.CH:
            if c["name"] == "crystal.side":
                yy, xx, u, v = q.at(c); m = ID == c["id"]; z0, z1 = np.float32(q.z(c)); sh = (N[m] @ np.array((-.42, -.62, .66))).clip(-1, 1); h = (q.P[m][:, 2] - z0) / (z1 - z0); cols = np.array(c["cols"]); wide = np.array(c["wide"])
                col = np.clip(np.searchsorted(c["cols"], u) - 1, 0, len(wide) - 1); lv = np.searchsorted(c["levels"], v); narrow = ~wide[col]; core = np.exp(-((h - .46) / .26) ** 2); fx = np.clip((u - cols[col]) / np.maximum(cols[col + 1] - cols[col], 1e-6), 0, 1); br = np.zeros_like(u); rq = np.random.default_rng(12)
                for i in range(len(wide)):                    # broken planes inside the glass, crisp over the brushwork
                    f = col == i
                    if wide[i]:
                        for amp, a, b in ((.085, .02, .26), (-.075, .22, .48), (.075, .46, .74), (-.05, .70, .95)): k = rq.uniform(.10, .30) * rq.choice((-1, 1)); br[f] += amp * smooth(-.012, .012, v[f] - c["levels"][0] - rq.uniform(a, b) - k * (fx[f] - .5))
                V[m] = .665 + .06 * h + .15 * sh + .045 * np.sin(col * 2.7 + lv * 1.9) + .085 * core
                late, strip = np.zeros((S, S), np.float32), np.zeros((S, S), np.float32); late[yy, xx] = br + .055 * narrow * (.4 + .6 * (np.sin(col * 1.9 + 2) > 0)); strip[yy, xx] = narrow * (.20 + .80 * np.sin(v * 4.2 + col * 1.3) ** 4); out = dict(late=late, edge=strip * .11)
            if c["name"] == "wheel.side": yy, xx, u, v = q.at(c); f = (v < c["v"][3]) | (v > c["v"][4]); V[yy[f], xx[f]] *= .50
            if c["name"] == "shard.side": m = ID == c["id"]; V[m] = .74 + .14 * (N[m] @ np.array((-.42, -.62, .66))).clip(-1, 1)
            if c["name"] == "gauge.side": yy, xx, u, v = q.at(c); f = v > c["v"][3]; V[yy[f], xx[f]] = .76
            if c["name"] == "ribbon.side": yy, xx, u, v = q.at(c); V[yy, xx] += .035 * np.sin(u * 13) + .02 * np.sin(u * 29 + 1)
        return out

    def edges(s, q, ks):
        """The crystal's long edges shine, its cross edges hardly."""
        c = q.chart("crystal.side"); on = q.sid == c["id"]; dx, dy = np.abs(q.seg[:, 2] - q.seg[:, 0]), np.abs(q.seg[:, 3] - q.seg[:, 1]); level = (dy > dx) if c["rot"] else (dx > dy); ks[on & level] = .15; ks[on & ~level] = .035

    def art(s, A, C): lines.draw(A, C)

    # ---- colour
    def ramp(s, c): return s.enamel if c["mat"] == "board" else "bronze" if c["mat"] == "brass" and c["part"] in LEG else Base.ramp(s, c)
    def lower(s, c): return c["part"] in LEG or c["part"] in ("waist", "turntable")
    def inlaid(s, c): return Base.inlaid(s, c) or c["part"] == "talon"           # the feet's brass cuff and spine, phase 5

    def recolour(s, C, c, m, a, b, ramp):
        if c and c["name"] == "medallion.side": q = m & (C.across(c) > c["v"][4]); C.team[q] = 1; C.kind[q] = TRIM                                   # the gem in the cover
        if c is None: g = next(x for x in C.CH if x["name"] == "gauge.side"); q = (C.idx == g["id"]) & (C.across(g) > g["v"][3]); a[q], b[q] = ramp("ivory", C.V[q])                                  # the gauge's dial

    def quieter(s, C, core):
        for c in C.CH:
            if c["part"].startswith("page"): core[C.idx == c["id"]] *= .58      # streams sit back so the floating runes lead

    # ---- glow
    def lamps(s, D): T = D["crystal"] @ U @ tr(0, -.34, 1.18) @ rot("X", -4); return [(T @ Vector((0, 0, z)), 10, .17) for z in (-.02, .20, .42, .64, .84)]

    def extras(s, D):
        """Ten runes that float over the pages. They fade as the book folds."""
        V, F, UV = [], [], []; M = D["book"] @ BM; cy = lab2lin(*[np.float32(q) for q in s.GLOW])
        for co, uv, _, _ in s.cards(): b = len(V); V += [M @ q for q in co]; F.append((b, b + 1, b + 2, b + 3)); UV += uv
        def make(nt, o):
            N, L = nt.nodes.new, nt.links.new; a = runes.atlas(); im = bpy.data.images.new("rune", a.shape[1], a.shape[0], alpha=False, float_buffer=True); im.colorspace_settings.name = "Non-Color"; px = np.ones((*a.shape[:2], 4), np.float32); px[..., :3] = a; im.pixels.foreach_set(px[::-1].ravel()); im.update()
            t = N("ShaderNodeTexImage"); t.image = im; t.extension = "CLIP"; sp = N("ShaderNodeSeparateColor"); L(t.outputs[0], sp.inputs[0]); a1, a2 = N("ShaderNodeEmission"), N("ShaderNodeEmission"); a1.inputs[0].default_value = (.36, .90, .90, 1); a2.inputs[0].default_value = (*[float(q) for q in cy], 1)
            for k, (e, i) in enumerate(((a1, 1.25), (a2, .42))): m = N("ShaderNodeMath"); m.operation = "MULTIPLY"; m.inputs[1].default_value = i; L(sp.outputs[k], m.inputs[0]); L(m.outputs[0], e.inputs[1])
            x, y, clear = N("ShaderNodeAddShader"), N("ShaderNodeAddShader"), N("ShaderNodeBsdfTransparent"); L(a1.outputs[0], x.inputs[0]); L(a2.outputs[0], x.inputs[1]); L(x.outputs[0], y.inputs[0]); L(clear.outputs[0], y.inputs[1]); L(y.outputs[0], o.inputs[0])
        me = bpy.data.meshes.new("cards"); me.from_pydata([tuple(v) for v in V], [], F); me.uv_layers.new().data.foreach_set("uv", [x for q in UV for x in q]); me.materials.append(stage.nodes("card", make)); o = bpy.data.objects.new("cards", me); bpy.context.scene.collection.objects.link(o)
        shut = abs((D["cover_L"].to_3x3() @ D["book"].to_3x3().inverted()).to_quaternion().angle) / math.radians(46); return [(o, max(0.0, 1 - shut))]

    def cards(s):
        """Corners in book space, place on the rune sheet, phase and half size of the ten runes."""
        for sg in (1, -1):
            for c, h, g, ph in runes.cards():
                g = g if sg > 0 else g + 6; cx = Vector((c.x * sg, c.y, c.z)); R = Matrix.Rotation(math.radians(-9 * sg), 3, "Z"); r, u = R @ Vector((h, 0, 0)), Vector((0, 0, h)); q, w = g % 4, g // 4
                yield [cx - r - u, cx + r - u, cx + r + u, cx - r + u], [(q / 4, 1 - (w + 1) / 4), ((q + 1) / 4, 1 - (w + 1) / 4), ((q + 1) / 4, 1 - w / 4), (q / 4, 1 - w / 4)], round(ph + (0 if sg > 0 else .43), 3) % 1, h

    # ---- movement: worked out by motion/rig.js, the twin of LedgerRig.cs
    def clips(s):
        from motion import spec
        (s.out / "motion").mkdir(parents=True, exist_ok=True); json.dump(spec.spec(), open(s.out / "motion/spec.json", "w")); subprocess.run(["node", str(s.dir / "motion/clips.js"), str(s.out / "motion")], check=True); raw = json.load(open(s.out / "motion/clips.json")); return {n: dict(frames=[spec.matrices(f) for f in c["frames"]], loop=c["loop"], speed=.35 / .12 if n == "scuttle" else 0, spins=("cog", "wheel"), moves=("lower", "turret")) for n, c in raw.items()}
    def axes(s): from motion import spec; return {n: q[3] for n, q in spec.full_bones().items()}
