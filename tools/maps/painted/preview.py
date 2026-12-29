# preview.py - a wild land as the game's camera sees it, before Unity has seen it.
#
# Run:  python tools/maps/painted/preview.py <map> <picture.png> x z [distance] [pitch] [yaw] [side]
# Lays the painted ground together as TWBPaintedGround.hlsl does, then has
# Blender (Cycles) set the plan's trees, rocks, ruins and undergrowth on it, with
# the arithmetic of the Citadel shaders, the match's sun and sky
# (DayNightCycle.asset) and its grading, but for the colour table. The blue
# figures are men, 1.8 m. A help to judge a look by; the game does not read it,
# and the last word is a match's. PREVIEW_WORK: a folder for what it needs on the
# way. PREVIEW_BLEND: keep the scene as this .blend.
import sys, os, json, csv, math
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from maps import MAPS, MAX_H, WATER, ROOT
try: import bpy
except ImportError: bpy = None
WORK = os.environ.get("PREVIEW_WORK", ROOT + "/Temp/preview").replace("\\", "/")

# ── the ground, laid together outside Blender ────────────────────────────────
def compose(key, x, z, side):
    from PIL import Image
    from scipy import ndimage as ndi
    from grounds import srgb, lin
    Image.MAX_IMAGE_PIXELS = None
    m = MAPS[key]; os.makedirs(WORK, exist_ok=True)
    look = json.load(open(m.plan + "/look.json", encoding="utf-8"))
    g = {r["ground"]: (int(r["slice"]), float(r["tile"])) for r in csv.DictReader(open(m.plan + "/grounds.csv"))}
    pic = lambda f: np.asarray(Image.open(f"{m.kit}/Textures/{f}"), np.float32) / 255
    sheet, rel = pic("Grounds.jpg"), pic("Grounds Relief.png")
    tiles = {}
    for name, (i, metres) in g.items():
        r, c = i // 4, i % 4
        a, b = sheet[r*1024:r*1024+1024, c*1024:c*1024+1024], rel[r*512:r*512+512, c*512:c*512+512, 2]
        Image.fromarray((a * 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(f"{WORK}/tile {i}.png")
        tiles[name] = (np.dstack([lin(a).reshape(256, 4, 256, 4, 3).mean((1, 3)), b.reshape(256, 2, 256, 2).mean((1, 3))])[::-1].astype(np.float32), metres)
    n = 2560; c = ((np.arange(n) + .5) / n * side - side / 2).astype(np.float32); X, Z = np.meshgrid(c + np.float32(x), c + np.float32(z))
    H = np.fromfile(m.layout + "/heights.r16", "<u2").reshape(m.res, m.res).astype(np.float32) / 65535 * MAX_H; k = m.res - 1
    def on(a, X=X, Z=Z): return ndi.map_coordinates(a, [(Z + m.sizez / 2) / m.sizez * (a.shape[0] - 1), (X + m.size / 2) / m.size * (a.shape[1] - 1)], order=1, mode="nearest").astype(np.float32)
    gz, gx = np.gradient(H, m.sizez / k, m.size / k); Y, GX, GZ = on(H), on(gx), on(gz); ny = 1 / np.sqrt(1 + GX ** 2 + GZ ** 2)
    A, B = pic("Ground Mask A.png")[::-1], pic("Ground Mask B.png")[::-1]
    a, b = [on(A[..., i]) for i in range(4)], [on(B[..., i]) for i in range(3)]
    def st(v, lo, hi): t = np.clip((v - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
    def read(name, u, v, metres=None):
        t, own = tiles[name]; q = np.float32(256 / (metres or own))
        return t[(v * q).astype(np.int32) % 256, (u * q).astype(np.int32) % 256]
    def sided(name):
        s = st(ny, .78, .58)[..., None]; flat = read(name, X, Z)
        return flat if s.max() == 0 else flat * (1 - s) + s * np.where((abs(GX) > abs(GZ))[..., None], read(name, Z, Y), read(name, X, Y))
    patch = st(ndi.zoom(np.random.default_rng(2).normal(size=(12, 12)), n / 12, order=3)[:n, :n], -.3, .3)[..., None].astype(np.float32)
    out = []
    for l in (look["first"], look["second"]):
        co, s = math.cos(l["turned"]), math.sin(l["turned"])
        r = read(l["ground"], X, Z, l["tile"]); r = r + (read(l["ground"], co * X - s * Z, s * X + co * Z, l["secondTile"]) - r) * patch
        for q, v in zip(l["covers"], [*a, *b[:2], st(ny, .80, .66) * (1 - st(b[1], .05, .5))]):
            if v.max() < .004: continue
            fetch = sided if q["steep"] else lambda name: read(name, X, Z)
            t = fetch(q["name"]); f = st((t[..., 3] - r[..., 3]) * .55 + v * 2 - 1, -q["edge"], q["edge"]) * st(v, 0, .06)
            if q["share"] > 0: t = t + (fetch(q["within"]) - t) * q["share"]
            t[..., :3] *= q["brightness"]; r = r + (t - r) * f[..., None]
        out.append(r)
    v = st(b[2], .35, .65)[..., None]; r = out[0] * (1 - v) + out[1] * v
    paint = lin(pic("Ground Paint.jpg")[::-1]); r[..., :3] *= 2 * np.dstack([on(paint[..., i]) for i in range(3)])
    Image.fromarray((srgb(r[..., :3]) * 255 + .5).astype(np.uint8)[::-1]).save(WORK + "/ground.png")
    Image.fromarray((np.clip(r[..., 3], 0, 1) * 255).astype(np.uint8)[::-1]).save(WORK + "/relief.png")
    u = np.linspace(-side / 2, side / 2, int(side / m.size * k) + 1); gx_, gz_ = np.meshgrid(u + x, u + z)
    np.save(WORK + "/mesh.npy", np.dstack([gx_, gz_, on(H, gx_, gz_)]))
    plants = []; rng = np.random.default_rng(1)
    for q in look["sown"]:
        d = (np.asarray(Image.open(f"{m.plan}/{q['plan']}"))[::-1] / 60.).round().astype(int); cw, ch = m.size / d.shape[1], m.sizez / d.shape[0]
        for i, j in np.argwhere(d > 0):
            for _ in range(d[i, j]):
                px, pz = (j + rng.uniform()) * cw - m.size / 2, (i + rng.uniform()) * ch - m.sizez / 2
                if max(abs(px - x), abs(pz - z)) < side / 2:
                    plants.append((f"{q['mesh']} {rng.integers(q['kinds']) + 1}", px, float(on(H, np.array([px]), np.array([pz]))[0]), pz, rng.uniform(0, 6.28), rng.uniform(q["wideMin"], q["wideMax"]), rng.uniform(q["tallMin"], q["tallMax"])))
    json.dump(plants, open(WORK + "/plants.json", "w")); json.dump(g, open(WORK + "/tiles.json", "w"))

# ── arithmetic on shader nodes ───────────────────────────────────────────────
class N:
    tree = None
    def __init__(self, s): self.s = s
def new(kind, **k):
    n = N.tree.nodes.new(kind)
    for a, b in k.items(): setattr(n, a, b)
    return n
def into(sock, v):
    if isinstance(v, N): N.tree.links.new(v.s, sock)
    elif np.ndim(v): sock.default_value = tuple(v) if len(sock.default_value) == len(v) else (*v, 1)
    elif hasattr(sock.default_value, "__len__"): sock.default_value = (float(v),) * len(sock.default_value)
    else: sock.default_value = float(v)
def op(kind, what, *a):
    n = new(kind, operation=what)
    for s, v in zip(n.inputs, a): into(s, v)
    return N(n.outputs[0])
def f(what, *a): return op("ShaderNodeMath", what, *a)
def vec(what, *a): return op("ShaderNodeVectorMath", what, *a)
def mul(a, b): return vec("MULTIPLY", a, b)
def mix(a, b, t):
    n = new("ShaderNodeMix", data_type="VECTOR", clamp_factor=True)
    into(n.inputs[0], t); into(n.inputs[4], a); into(n.inputs[5], b); return N(n.outputs[1])
def smooth(v, lo, hi):
    n = new("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP"); into(n.inputs[0], v)
    n.inputs[1].default_value, n.inputs[2].default_value = lo, hi; return N(n.outputs[0])
def split(v): n = new("ShaderNodeSeparateXYZ"); into(n.inputs[0], v); return [N(o) for o in n.outputs]
def power(a, p):
    c = split(a); n = new("ShaderNodeCombineXYZ")
    for s, q, e in zip(n.inputs, c, p): into(s, f("POWER", f("MAXIMUM", q, .001), e))
    return N(n.outputs[0])
def image(path, at=None, colour=True, **k):
    im = bpy.data.images.load(path, check_existing=True); im.colorspace_settings.name = "sRGB" if colour else "Non-Color"
    n = new("ShaderNodeTexImage", image=im, **k)
    if at: into(n.inputs[0], at)
    return N(n.outputs[0]), N(n.outputs[1])
def fbm(p, s): n = new("ShaderNodeTexNoise"); into(n.inputs["Vector"], p); n.inputs["Scale"].default_value = s; return N(n.outputs[0])
def shaders(kind, x, y, fac=None):
    n = new(kind); ins = [s for s in n.inputs if s.type == "SHADER"]
    if fac is not None: into(n.inputs[0], fac)
    N.tree.links.new(x.s, ins[0]); N.tree.links.new(y.s, ins[1]); return N(n.outputs[0])

def material(d, atlas, tiles, wet):
    """One of look.json's, as Shaders/Citadel would draw it."""
    ve = {q["p"]: (q["x"], q["y"], q["z"]) for q in d["vectors"]}; co = {q["p"]: (q["x"], q["y"], q["z"]) for q in d["colours"]}
    fl = {q["p"]: q["v"] for q in d["floats"]}; gr = {q["p"]: (q["a"], q["b"]) for q in d["grounds"]}
    mt = bpy.data.materials.new(d["name"]); mt.use_nodes = True; N.tree = mt.node_tree; mt.node_tree.nodes.clear()
    p = new("ShaderNodeVertexColor", layer_name="paint"); R, G, B = split(N(p.outputs[0])); alpha = N(p.outputs[1])
    info = new("ShaderNodeObjectInfo"); rnd = N(info.outputs["Random"]); fr = lambda k: f("FRACT", f("MULTIPLY", rnd, k))
    geo = new("ShaderNodeNewGeometry"); P = N(geo.outputs["Position"]); up = split(N(geo.outputs["Normal"]))[2]
    kind = d["shader"].rsplit("/", 1)[1]; glow = clip = None; back = 0
    if kind in ("Rock", "Stone", "Crystal"):
        own = vec("SUBTRACT", P, N(info.outputs["Location"]))
        def tile(name, at): i, metres = tiles[name]; return image(f"{WORK}/tile {i}.png", vec("DIVIDE", at, (metres,) * 3), projection="BOX", projection_blend=.15)[0]
        if kind == "Crystal":                                                   # only what it is made of and how it shines: its depths are the shader's
            c = mul(tile(gr["_Inside"][0], own), mix((.70, .70, .73), (1.30, 1.28, 1.24), B))
            c = mix(c, (.80, .78, .76), f("MULTIPLY", smooth(R, .74, .95), .45)); c = mul(c, co.get("_Tint", (1, 1, 1))); bounce = ve["_Bounce"]
        elif kind == "Rock":
            c = mul(tile(gr["_FaceDry"][0], own), (.95, .93, .87))
            c = mul(c, mix((.58, .535, .60), (1.19, 1.15, 1.065), smooth(G, 0, .95)))
            c = mul(c, mix((.86, .87, .90), (1.12, 1.08, 1.02), B)); c = mul(c, mix((.92, .93, .96), (1.08, 1.05, .99), rnd))
            c = mix(c, vec("MINIMUM", mul(c, (1.62, 1.55, 1.36)), (1, 1, 1)), f("MULTIPLY", smooth(R, .52, .95), .62))
            c = mix(c, (.042, .032, .045), f("MULTIPLY", f("SUBTRACT", 1, smooth(R, .12, .48)), .5))
            s0, s1 = ve["_CoverDry"][:2]
            if s0 > -1:
                pt = fbm(P, .55); share = f("ADD", s0, f("MULTIPLY", fr(7.3), s1 - s0))
                reach = f("SUBTRACT", f("ADD", up, f("MULTIPLY", f("SUBTRACT", pt, .5), .75)), f("SUBTRACT", 1.02, f("MULTIPLY", share, .42)))
                a, b = gr["_TopDry"]; t = tile(a, P)
                if b: t = mix(t, tile(b, P), smooth(pt, .42, .62))
                c = mix(c, t, f("MULTIPLY", smooth(reach, -.05, .07), smooth(G, .30, .65)))
            if wet: c = mix(c, (.03, .05, .056), f("MULTIPLY", f("SUBTRACT", 1, smooth(split(P)[2], WATER + .1, WATER + .55)), .55))
            c = mul(c, co.get("_Tint", (1, 1, 1))); bounce = ve["_BounceDry"]
        else:
            c = mul(tile("Masonry", own), mul((1.0, .98, .92), mix((.76,) * 3, (1.24,) * 3, B)))
            c = mul(c, mix((.80, .79, .84), (1.13, 1.10, 1.05), smooth(G, 0, .5)))
            c = mix(c, tile(gr["_Dust"][0], P), f("MULTIPLY", smooth(f("ADD", up, f("MULTIPLY", f("SUBTRACT", fbm(P, .9), .5), .55)), .62, .86), .78)); bounce = ve["_Bounce"]
        glow = mul(mul(c, bounce), f("SUBTRACT", 1, f("MAXIMUM", up, 0)))           # the ground's light on what stands upright
    else:
        back = fl.get("_Backlight", .12); tint = ve.get("_LeafTint", (1.5, 1.46, 1.28))
        if kind == "Undergrowth" and not d["leafy"]:
            c = mix(mix(co["_Root"], co["_Body"], smooth(R, 0, .46)), co["_Tip"], smooth(R, .38, 1)); c = mul(mix(c, co["_Head"], G), (fl["_Gain"],) * 3)
            c = mul(c, mix((.78, .80, .84), (1.20, 1.16, 1.10), B)); c = mul(c, mix((.74, .80, .86), (1.22, 1.16, 1.04), rnd))
        else:
            tex, a = image(atlas); c = mul(mul(tex, tint), mix((1.06, 1, .94), (.94, 1, 1.06), fr(3.1)))
            c = mul(c, mix((.30, .36, .46), (1.34, 1.36, 1.16), R)); c = mul(c, mix((.84, .88, .92), (1.14, 1.12, 1.06), B)); c = mul(c, mix((.68, .78, .88), (1.34, 1.24, .98), fr(5.7)))
            leaf = f("GREATER_THAN", alpha, .5); clip = f("GREATER_THAN", a, .45)
            if kind == "Foliage":
                c = mix(mul(co.get("_Bark", (.267, .221, .210)), mix((.45, .42, .50), (1.25, 1.15, 1.0), R)), c, leaf); clip = f("MAXIMUM", clip, f("SUBTRACT", 1, leaf))
        c = mul(ve.get("_FitScale", (.405, .70, .51)), power(c, ve.get("_FitPower", (.67, .848, .893))))
    b = new("ShaderNodeBsdfPrincipled"); into(b.inputs["Base Color"], c); s = fl.get("_Smoothness", 0)
    shiny = kind == "Crystal"                                                    # the others mirror nothing (TWBCitadelLook.hlsl)
    b.inputs["Roughness"].default_value = .16 if shiny else 1 - .8 * s; b.inputs["Specular IOR Level"].default_value = .5 if shiny else 0
    sh = N(b.outputs[0])
    if glow: e = new("ShaderNodeEmission"); into(e.inputs[0], glow); sh = shaders("ShaderNodeAddShader", sh, N(e.outputs[0]))
    if back: t = new("ShaderNodeBsdfTranslucent"); into(t.inputs[0], mul(c, (back,) * 3)); sh = shaders("ShaderNodeAddShader", sh, N(t.outputs[0]))
    if clip: sh = shaders("ShaderNodeMixShader", N(new("ShaderNodeBsdfTransparent").outputs[0]), sh, clip)
    N.tree.links.new(sh.s, new("ShaderNodeOutputMaterial").inputs[0]); return mt

def graded(px):
    """URP's: contrast in LogC, saturation, neutral tone mapping."""
    c = np.maximum(px[..., :3].astype(np.float64), 0)
    log = lambda x: np.where(x > .011361, .244161 * np.log10(5.555556 * x + .047996) + .386036, 5.301883 * x + .092819)
    back = lambda y: np.where(y > .1502776, (10 ** ((y - .386036) / .244161) - .047996) / 5.555556, (y - .092819) / 5.301883)
    c = np.maximum(back((log(c) - .4135884) * 1.16 + .4135884), 0); l = (c @ np.array([.2126, .7152, .0722]))[..., None]
    c = np.maximum(l + (c - l) * 1.18, 0)
    A, B, C, D, E, F = .2, .29, .24, .272, .02, .3; h = lambda x: (x * (A * x + C * B) + D * E) / (x * (A * x + B) + D * F) - E / F
    w = 1 / h(5.3); c = np.clip(h(c * w) * w, 0, 1)
    return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)

# ── the scene ────────────────────────────────────────────────────────────────
def scene(key, out, x, z, dist, pitch, yaw, side):
    from mathutils import Vector
    m = MAPS[key]; look = json.load(open(m.plan + "/look.json", encoding="utf-8")); tiles = json.load(open(WORK + "/tiles.json")); sc = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    def put(name, data, **k):
        o = bpy.data.objects.new(name, data); sc.collection.objects.link(o)
        for a, b in k.items(): setattr(o, a, b)
        return o
    def painted(name, corner, wide, colour):
        mt = bpy.data.materials.new(name); mt.use_nodes = True; N.tree = mt.node_tree; b = mt.node_tree.nodes["Principled BSDF"]
        b.inputs["Roughness"].default_value = 1; b.inputs["Specular IOR Level"].default_value = 0
        at = vec("DIVIDE", vec("SUBTRACT", N(new("ShaderNodeNewGeometry").outputs["Position"]), (*corner, 0)), (wide, wide, 1)); c, a = image(colour, at); into(b.inputs["Base Color"], c); return mt, b, at, a
    P = np.load(WORK + "/mesh.npy"); n = P.shape[0]; i = np.arange(n * n).reshape(n, n); me = bpy.data.meshes.new("Ground")
    me.from_pydata(P.reshape(-1, 3).tolist(), [], np.dstack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]]).reshape(-1, 4).tolist()); me.shade_smooth(); put("Ground", me)
    mt, b, at, _ = painted("Ground", (x - side / 2, z - side / 2), side, WORK + "/ground.png")
    bp = new("ShaderNodeBump"); bp.inputs["Distance"].default_value = .12; bp.inputs["Strength"].default_value = .6; into(bp.inputs["Height"], image(WORK + "/relief.png", at, False)[0]); into(b.inputs["Normal"], N(bp.outputs[0])); me.materials.append(mt)
    if look["hasWater"]:
        s, X0, Z0 = look["waterSide"], look["waterX"], look["waterZ"]; me = bpy.data.meshes.new("Water")
        me.from_pydata([(X0, Z0, WATER), (X0 + s, Z0, WATER), (X0 + s, Z0 + s, WATER), (X0, Z0 + s, WATER)], [], [(0, 1, 2, 3)]); put("Water", me)
        mt, b, at, a = painted("Water", (X0, Z0), s, m.kit + "/Textures/Water Paint.png"); into(b.inputs["Alpha"], a); me.materials.append(mt)
    mats = {d["name"]: material(d, m.kit + "/Textures/Leaves.png", tiles, look["hasWater"]) for d in look["materials"]}
    by = {k["mesh"]: k["material"] for k in look["kinds"] + look["sown"]}; meshes = {}
    for what in ("Rocks", "Trees", "Undergrowth", "Works"):
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{m.kit}/{m.prefix} {what}.fbx", colors_type="LINEAR")
        for o in set(bpy.data.objects) - before:
            if o.type == "MESH":
                me = o.data; me.transform(o.matrix_world); name = o.name.split(".")[0]; me.materials.clear()
                me.materials.append(mats[look["stone"] if what == "Works" else by[name.rsplit(" ", 1)[0]]]); meshes[name] = me
            bpy.data.objects.remove(o)
    table = lambda file: list(csv.reader(open(f"{m.plan}/{file}")))[1:]
    kinds = {int(r[1]): r[0] for r in table("kit.csv") if int(r[1]) >= 0}
    rows = [(kinds[int(r[0])], *map(float, r[1:])) for r in table("trees.csv")] + json.load(open(WORK + "/plants.json")) + [(r[0], *map(float, r[1:4]), math.radians(float(r[4])), 1, 1) for r in table("works.csv")]
    for name, px, y, pz, turn, w, h in rows:
        # Unity's x, z, y are Blender's x, y, z; the kit's x is turned round on import
        if max(abs(px - x), abs(pz - z)) < side / 2: put(name, meshes[name], location=(px, pz, y), rotation_euler=(0, 0, math.pi - turn), scale=(w, w, h))
    ground = lambda u, v: float(P[int(np.clip((v - z + side / 2) / side * (n - 1), 0, n - 1)), int(np.clip((u - x + side / 2) / side * (n - 1), 0, n - 1)), 2])
    man = bpy.data.materials.new("Man"); man.use_nodes = True; man.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.05, .13, .42, 1)
    for i in range(12):
        u, v = x + (i % 4) * 1.5 - 2, z + (i // 4) * 1.5 - 1.5
        bpy.ops.mesh.primitive_cylinder_add(radius=.3, depth=1.5, location=(u, v, ground(u, v) + .75)); bpy.context.object.data.materials.append(man)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=.24, location=(u, v, ground(u, v) + 1.62)); bpy.context.object.data.materials.append(man)
    L = lambda *c: tuple(((q + .055) / 1.055) ** 2.4 for q in c)
    look_at = lambda d: d.to_track_quat("-Z", "Y").to_euler()
    ray = lambda pitch, yaw: Vector((math.sin(yaw) * math.cos(pitch), math.cos(yaw) * math.cos(pitch), -math.sin(pitch)))
    for share, shade in ((.75, True), (.25, False)):                                 # shadows of strength .75
        s = bpy.data.lights.new("Sun", "SUN"); s.energy = 2.7 * math.pi * share; s.angle = .02; s.color = L(1, .95, .87); s.use_shadow = shade
        put("Sun", s, rotation_euler=look_at(ray(math.radians(42), math.radians(-35))))
    w = bpy.data.worlds.new("Sky"); sc.world = w; w.use_nodes = True; N.tree = w.node_tree; q = split(N(new("ShaderNodeTexCoord").outputs["Generated"]))[2]
    into(w.node_tree.nodes["Background"].inputs[0], mix(mix(L(.34, .42, .46), L(.36, .45, .62), q), L(.24, .25, .29), f("MULTIPLY", q, -1)))
    cam = bpy.data.cameras.new("Eye"); cam.sensor_fit = "VERTICAL"; cam.angle = math.radians(40); d = ray(math.radians(pitch), math.radians(yaw))
    sc.camera = put("Eye", cam, location=Vector((x, z, ground(x, z) + 1)) - d * dist, rotation_euler=look_at(d))
    sc.render.engine = "CYCLES"; cy = sc.cycles; cy.samples = 40; cy.use_denoising = True; cy.max_bounces = 2; cy.diffuse_bounces = 0; cy.transparent_max_bounces = 24
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices()
        for dv in pr.devices: dv.use = dv.type == "OPTIX"
        cy.device = "GPU"
    except Exception as e: print("no GPU:", e)
    W, H = 1600, 900; r = sc.render; r.resolution_x, r.resolution_y = W, H; r.image_settings.file_format = "OPEN_EXR"; r.image_settings.color_depth = "32"; r.filepath = WORK + "/raw.exr"
    if os.environ.get("PREVIEW_BLEND"): bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.environ["PREVIEW_BLEND"], compress=True)
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(WORK + "/raw.exr"); px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4); px[..., :3] = graded(px); px[..., 3] = 1
    o = bpy.data.images.new("Graded", W, H); o.colorspace_settings.name = "Non-Color"; o.pixels.foreach_set(px.ravel()); o.filepath_raw = out; o.file_format = "PNG"; o.save()
    print("PREVIEW", out, len(sc.objects), "objects")

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if bpy else sys.argv[1:]
    key, out = a[0], os.path.abspath(a[1]); WORK += "/" + key; v = [float(q) for q in a[2:]]
    v += [None, None, 45., 50., 45.][len(v):]
    if len(v) < 6: v.append(min(v[2] * 3.2, 260.))
    if bpy: scene(key, out, *v)
    else:
        import subprocess
        compose(key, v[0], v[1], v[5])
        subprocess.run([os.environ.get("BLENDER", "C:/Program Files/Blender Foundation/Blender 5.1/blender.exe"), "-b", "--factory-startup", "--python", os.path.abspath(__file__), "--", key, out, *map(str, v)], check=True)
