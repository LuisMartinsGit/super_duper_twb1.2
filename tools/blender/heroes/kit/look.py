"""look.py: pictures of the hero. Clay for shapes, grey for light and dark, colour with glow and bloom on a studio wall or on a ground."""
import math, os, tempfile
import bpy, cv2
import numpy as np
from mathutils import Matrix
from . import mesh, stage
from .brush import F, I, LIB
from .colour import lab2lin, srgb_dec, srgb_enc
from .paint import smooth, to_srgb
from .shapes import CH
from .stage import aim, no_lights, nodes, shoot, sun

TMP = os.path.join(tempfile.gettempdir(), f"twb_shot_{os.getpid()}.png")
WALL = tuple(float(q) for q in lab2lin(np.float32(88), np.float32(0), np.float32(1)))
GREY = tuple(float(q) for q in lab2lin(np.float32(58), np.float32(0), np.float32(-1)))
# stand-in grounds: a dark, a middle and a light tone in Lab. For the last word use the project's own maps
GROUNDS = dict(grass=((27, -9, 17), (39, -13, 27), (50, -9, 33)), sand=((52, 6, 20), (64, 6, 26), (75, 3, 27)), snow=((62, -2, -9), (71, -2, -6), (79, -1, -3)), rock=((13, 1, -5), (20, 0, -6), (29, -1, -5)), curse=((9, 7, -10), (16, 10, -14), (25, 16, -20)))


def write(path, lin):
    os.makedirs(os.path.dirname(str(path)), exist_ok=True); im = (srgb_enc(lin)[..., ::-1] * 255 + .5).astype(np.uint8); cv2.imwrite(str(path), im, [cv2.IMWRITE_JPEG_QUALITY, 93] if str(path).endswith("jpg") else [])


def studio(w, h, top=30, bot=74, mid=.46):
    """A wall that is dim behind the glow and light under the feet."""
    y = np.linspace(0, 1, h)[:, None]; x = np.linspace(-1, 1, w)[None]; t = smooth(mid - .34, mid + .34, y) * np.ones((1, w)); L = top + (bot - top) * t; L = L - 9 * (x ** 2) * (1 - t * .5)
    return lab2lin(L.astype(np.float32), np.zeros((h, w), np.float32) - .5, np.full((h, w), -2.5, np.float32) * (1 - t.astype(np.float32)))


def terrain(kind, S=1024, seed=4):
    rs = np.random.default_rng(seed); f = np.zeros((S, S), np.float32); z = np.zeros((S, S), np.float32); idm = np.zeros((S, S), np.int32)
    for ln, wd, j, n in ((210, 90, .8, 260), (90, 36, .7, 1500), (42, 15, .7, 6000)):
        p = np.stack([rs.uniform(0, S, n), rs.uniform(0, S, n), rs.uniform(0, 3.14, n), ln * rs.uniform(.5, 1.4, n), wd * rs.uniform(.5, 1.4, n), rs.normal(0, j, n), np.full(n, .55)], 1).astype(np.float32).copy(); LIB.strokes(n, F(p), I(np.zeros(n, np.int32)), S, I(idm), F(z), F(f), seed)
    t = np.clip(f * .28 + .5, 0, 1)[..., None]; c = [lab2lin(*[np.float32(q) for q in x]) for x in GROUNDS[kind]]; return np.where(t < .5, c[0] + (c[1] - c[0]) * t * 2, c[1] + (c[2] - c[1]) * (t * 2 - 1)).astype(np.float32)


def image(name, arr):
    h, w = arr.shape[:2]; i = bpy.data.images.get(name)
    if i is None or i.size[0] != w: i = bpy.data.images.new(name, w, h, alpha=False, float_buffer=True); i.colorspace_settings.name = "Non-Color"
    a = np.ones((h, w, 4), np.float32); a[..., :3] = arr; i.pixels.foreach_set(a[::-1].ravel()); i.update(); return i


def texture(nt, im): t = nt.nodes.new("ShaderNodeTexImage"); t.image = im; return t


class Shot:
    """The coloured hero in a pose. ground: None (a wall, or see-through) or one of GROUNDS. men: Parts that stand beside it."""
    def __init__(s, hero, pose="hero", samples=28, ground=None, night=False, floor=24, **kw):
        stage.reset(); stage.setup(samples); stage.world((.54, .59, .66) if not night else (.21, .27, .45)); s.scene = stage.SCENE[0]; s.hero, s.night, s.kind, s.crowds = hero, night, ground, []; s.V = stage.views(hero.HEIGHT)
        s.parts = hero.parts(); BN = hero.bones(); CH[:] = hero.charts(); s.D = kw.pop("D", None) or hero.pose(BN, pose, **kw); z = np.zeros((8, 8, 3), np.float32)
        def beauty(nt, o):
            N, L = nt.nodes.new, nt.links.new; a, e = texture(nt, image("alb", z)), texture(nt, image("emi", z)); s.ta, s.te = a, e; b = N("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = .46; b.inputs["Specular IOR Level"].default_value = .30
            f = N("ShaderNodeEmission"); f.inputs[1].default_value = .95 if not night else .34; mx = N("ShaderNodeMixShader"); mx.inputs[0].default_value = .66; g = N("ShaderNodeEmission"); ad = N("ShaderNodeAddShader")          # a third painted light, two thirds lit
            L(a.outputs[0], b.inputs["Base Color"]); L(a.outputs[0], f.inputs[0]); L(f.outputs[0], mx.inputs[1]); L(b.outputs[0], mx.inputs[2]); L(e.outputs[0], g.inputs[0]); L(mx.outputs[0], ad.inputs[0]); L(g.outputs[0], ad.inputs[1])
            lw, pw, r, a2 = N("ShaderNodeLayerWeight"), N("ShaderNodeMath"), N("ShaderNodeEmission"), N("ShaderNodeAddShader"); lw.inputs[0].default_value = .5; pw.operation = "POWER"; pw.inputs[1].default_value = 2.5; r.inputs[0].default_value = (*((.09, .10, .115) if not night else (.055, .088, .145)), 1)          # the soft rim of light LedgerBody.shader gives
            L(lw.outputs["Facing"], pw.inputs[0]); L(pw.outputs[0], r.inputs[1]); L(ad.outputs[0], a2.inputs[0]); L(r.outputs[0], a2.inputs[1]); L(a2.outputs[0], o.inputs[0])
        def emit(nt, o): e = texture(nt, image("emi", z)); s.te2 = e; g = nt.nodes.new("ShaderNodeEmission"); nt.links.new(e.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], o.inputs[0])
        s.mb, s.me, s.black = nodes("beauty", beauty), nodes("emit", emit), stage.flat("blk", (0, 0, 0)); s.ob = mesh.build(s.parts, s.D, {"m": s.mb}, lambda p: "m"); s.extras = hero.extras(s.D) or []
        for o, _ in s.extras: o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
        s.cam = stage.camera(); s.ground = stage.ground(floor, ground is None); c = bpy.context.scene.cycles; c.max_bounces = 2; c.diffuse_bounces = 1; c.adaptive_threshold = .06
        if ground:
            def gm(nt, o): N, L = nt.nodes.new, nt.links.new; t = texture(nt, image("terr", terrain(ground))); t.extension = "REPEAT"; mp, tc = N("ShaderNodeMapping"), N("ShaderNodeTexCoord"); mp.inputs["Scale"].default_value = (2.6 * floor / 24,) * 3; b = N("ShaderNodeBsdfDiffuse"); L(tc.outputs["UV"], mp.inputs[0]); L(mp.outputs[0], t.inputs[0]); L(t.outputs[0], b.inputs[0]); L(b.outputs[0], o.inputs[0])
            s.ground.data.materials.append(nodes("gnd", gm))

    def men(s, make, colour):
        """Soldiers beside the hero, their cloth in one colour (light). make() returns their Parts (stage.soldier)."""
        n = len(CH); parts = make(); M = {k: stage.clay(k, 1) for k in ("cloth", *stage.SOLDIER)}
        for k, m in M.items(): m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*stage.SOLDIER.get(k, tuple(.06 + .55 * q for q in colour)), 1)
        o = mesh.build(parts, {"root": Matrix()}, M, lambda p: p.mat, "men"); del CH[n:]; s.crowds.append((o, list(M.values()))); return o

    def wear(s, C, hx, half=False):
        """Colours C for the player hx."""
        stage.alive(s.scene); rgb, e = C.tint(hx)
        if half: rgb, e = [cv2.resize(q.astype(np.float32), (C.size // 2,) * 2, interpolation=cv2.INTER_AREA) for q in (rgb, e)]
        s.ta.image = image("alb", rgb.astype(np.float32)); s.te.image = s.te2.image = image("emi", e.astype(np.float32))

    def raw(s, w, h, spp, film): stage.alive(s.scene); sc = bpy.context.scene; sc.render.film_transparent = film; sc.render.image_settings.color_mode = "RGBA"; sc.cycles.use_denoising = spp > 7; shoot(TMP, w, h, spp); return cv2.imread(TMP, -1)[..., [2, 1, 0, 3]].astype(np.float32) / 255

    def take(s, view, w, h, spp=28, bg=None, bloom=1.0):
        """A picture as light. view: a name from stage.views or (turn, pitch, target or its height, distance, lens). bg: a colour or a picture; without one the alpha comes along."""
        az, pi, tz, di, fo = s.V[view] if isinstance(view, str) else view; at = (0, .1 * s.hero.HEIGHT / 3.9, tz) if isinstance(tz, (int, float)) else tz; no_lights(); a0 = az - 24 if view != "hero" else 0; n = .46 if s.night else 1.06          # night is dark, not black
        sun(3.0 * n, a0 - 58, 56, 7, (1, .945, .86) if not s.night else (.62, .74, 1)); sun(1.0 * n, a0 + 130, 34, 8, (.80, .90, 1)); aim(s.cam, at, az, pi, di, fo); sc = bpy.context.scene; mats = s.ob.data.materials
        for o, _ in s.extras: o.hide_render = True
        mats[0] = s.mb; s.ground.hide_render = False
        for o, ms in s.crowds:
            for i, m in enumerate(ms): o.data.materials[i] = m
        b = s.raw(w, h, spp, s.kind is None); a = b[..., 3:]; rgb = srgb_dec(b[..., :3]); wd = sc.world; sc.world = None; no_lights(); s.ground.hide_render = True; mats[0] = s.me
        for o, ms in s.crowds:
            for i in range(len(ms)): o.data.materials[i] = s.black
        E = srgb_dec(s.raw(w, h, 6, False)[..., :3]); G = np.zeros_like(E); mats[0] = s.black
        for o, k in s.extras:
            if k > .02: o.hide_render = False; G += srgb_dec(s.raw(w, h, 10, False)[..., :3]) * k; o.hide_render = True
        sc.world = wd; k = h / 900 * (1 if di / (s.hero.HEIGHT / 3.9) < 15 else .62); B = E + G * 1.1; gl = sum(q * cv2.GaussianBlur(B.astype(np.float32), (0, 0), max(r * k, .5)) for q, r in ((.22, 5), (.20, 15), (.16, 42))) * bloom
        if bg is None and s.kind is None: return rgb, a, G + gl
        base = rgb * a + np.array(bg) * (1 - a) if s.kind is None else rgb; return np.clip(base + (G + gl) * (1 - np.clip(base, 0, 1) * .55), 0, 1)

    def cover(s, view, w, h):
        """Which pixels the hero covers, 0 to 1."""
        az, pi, tz, di, fo = s.V[view] if isinstance(view, str) else view; aim(s.cam, (0, .1 * s.hero.HEIGHT / 3.9, tz) if isinstance(tz, (int, float)) else tz, az, pi, di, fo); s.ground.hide_render = True; s.ob.data.materials[0] = s.black; hide = [o for o, _ in s.extras + s.crowds]; [setattr(o, "hide_render", True) for o in hide]; a = s.raw(w, h, 7, True)[..., 3]; s.ground.hide_render = False; [setattr(o, "hide_render", False) for o, _ in s.crowds]; return a


class Grey:
    """The painted hero without colour, for phase 2. tones: flat greys by chart instead of the painting."""
    def __init__(s, hero, pose="hero", tones=None, samples=40, **kw):
        stage.reset(); stage.setup(samples if tones is None else 16, denoise=tones is None); stage.world(.62); s.scene = stage.SCENE[0]; parts = hero.parts(); D = hero.pose(hero.bones(), pose, **kw); CH[:] = hero.charts(); s.flat = tones is not None; s.V = stage.views(hero.HEIGHT); s.k = hero.HEIGHT / 3.9
        if tones is None:
            def make(nt, o):
                N, L = nt.nodes.new, nt.links.new; t = N("ShaderNodeTexImage"); t.image = bpy.data.images.load(str(hero.atlas / "value.png")); t.interpolation = "Cubic"; b = N("ShaderNodeBsdfPrincipled"); b.inputs["Roughness"].default_value = .55; b.inputs["Specular IOR Level"].default_value = .18
                e = N("ShaderNodeEmission"); e.inputs[1].default_value = .92; mx = N("ShaderNodeMixShader"); mx.inputs[0].default_value = .62; L(t.outputs[0], b.inputs["Base Color"]); L(t.outputs[0], e.inputs[0]); L(e.outputs[0], mx.inputs[1]); L(b.outputs[0], mx.inputs[2]); L(mx.outputs[0], o.inputs[0])
            mesh.build(parts, D, {"m": nodes("m", make)}, lambda p: "m"); stage.ground()
        else:
            steps, of = tones; lin = [float(srgb_dec(to_srgb(np.array([t])))[0]) for t in steps]; mesh.build(parts, D, {str(i): stage.flat(f"t{i}", (v,) * 3) for i, v in enumerate(lin)}, lambda p, c: str(of[c]))
        s.cam = stage.camera()

    def take(s, path, view, w, h, spp=None):
        stage.alive(s.scene); az, pi, tz, di, fo = s.V[view] if isinstance(view, str) else view; no_lights()
        if not s.flat: a0 = 0 if view == "hero" else az - 24; sun(2.9, a0 - 58, 58, 8); sun(1.0, a0 + 130, 35, 8)
        aim(s.cam, (0, .1 * s.k, tz), az, pi, di, fo); shoot(path, w, h, spp)
