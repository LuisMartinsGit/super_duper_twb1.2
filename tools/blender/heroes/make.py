#!/usr/bin/env python3
"""make.py: one command for each phase of drawing a hero. The hero is described in <hero>/hero.py, how is said in kit/hero.py.

    python make.py <Hero> clay      phase 1: every concept in clay, its outline, its eight facings
    python make.py <Hero> values    phase 2: the sheet, light and dark, five flat tones, lightness by zone
    python make.py <Hero> colour    phase 3: colour, glow, the 12 players
    python make.py <Hero> model     phase 4: close-ups, where fine detail sits, parts that cut through parts
    python make.py <Hero> field     phase 5: true size, every ground, day and night, among soldiers
    python make.py <Hero> preview   phase 5: the model and its sheets without clips, to look at in the game's own light
    python make.py <Hero> export    phase 6: the light model, clips, FBX and sheets for Unity, and the check that reads them back

Each one writes a sheet to docs/Art/Heroes/<Hero>/sheets/ and its measurements to numbers/. It refuses to run while its phase is
locked (tools/hero_gate.py). Everything heavy goes to the system's temp folder, TWB_WORK puts it elsewhere.
Needs Blender 5.1 as a Python module and a C compiler:  pip install bpy==5.1.2 numpy opencv-python-headless pillow cairocffi
"""
import re, sys, time
from pathlib import Path

HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parents[1])]
import hero_gate
import bpy
import cv2
import numpy as np
from kit import bake, colour, export, look, measure, mesh, paint, shapes, stage
from kit.colour import PLAYERS, srgb_enc, swatch
from kit.hero import load
from kit.look import GREY, GROUNDS, Grey, Shot, studio, write
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector
from PIL import Image
from kit.sheet import BRASS, INK, SOFT, Bars, Blank, Cell, Sheet, Strip, Swatches, font, window

PHASE = dict(clay=1, values=2, colour=3, model=4, field=5, preview=5, export=6)


class Notes:
    """What was measured, on the screen and in numbers/."""
    def __init__(s, path, title): s.path, s.lines = path, [title, time.strftime("%Y-%m-%d %H:%M"), ""]
    def __call__(s, *a): t = " ".join(str(q) for q in a); print(t, flush=True); s.lines.append(t)
    def save(s): s.path.parent.mkdir(parents=True, exist_ok=True); s.path.write_text("\n".join(s.lines) + "\n", encoding="utf-8")


def pic(lin): return (srgb_enc(lin) * 255 + .5).astype(np.uint8)


# ---------------------------------------------------------------- phase 1
class Concept:
    """One idea: clay from the hero angle and from the game camera, outlines beside a soldier, the number, eight facings."""
    wide = 1.0
    def __init__(s, key, name, idea, d, score, pick): s.__dict__.update({k: v for k, v in locals().items() if k != "s"})
    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h); S.d.text((x + 34, y + 22), s.key, font=font("Black", 70), fill=INK); S.text(x + 104, y + 26, s.name, "Bold", 42); S.text(x + 105, y + 74, s.idea, "Medium", 28, SOFT); p = lambda n: str(s.d / f"{s.key}_{n}.png")
        if s.pick: f = font("Bold", 28); t = S.d.textlength("My pick", font=f); S.d.rounded_rectangle((x + w - t - 78, y + 28, x + w - 34, y + 78), 25, fill=BRASS); S.d.text((x + w - t - 56, y + 35), "My pick", font=f, fill="#ffffff")
        S.pic(p("hero"), (x + 14, y + 118, 700, 650), None, True, True); S.pic(p("front"), (x + 716, y + 112, 450, 330), None, True, True); S.pic(p("back"), (x + 716, y + 442, 450, 330), None, True, True)
        for j, v in enumerate(("o_front", "o_side", "o_top")): S.pic(p(v), (x + 30 + j * 300, y + 772, 290, 232), None, True)
        S.text(x + 950, y + 820, f"{s.score * 100:.0f}%", "Bold", 58); [S.text(x + 952, y + 888 + 30 * i, t, "Medium", 24, SOFT) for i, t in enumerate(("of the outline", "changes when it", "turns its back"))]
        S.d.line((x + 34, y + 1016, x + w - 34, y + 1016), fill="#bdbdb9", width=2)
        for j in range(8): S.pic(p(f"f{j}"), (x + 27 + j * 142, y + 1026, 142, 172), None, True)


def clay(h, note, out, sheet):
    ideas = h.concepts(); d = h.out / "clay"; cells = []; k = h.HEIGHT / 3.9; V = stage.views(h.HEIGHT); ink = lambda: {"i": stage.flat("ink", (.012, .012, .014))}
    if len(ideas) < 3: sys.exit("concepts() in hero.py must return three ideas or more: {letter: (name, one line, function that returns its Parts in its stance)}")
    still = lambda ps: {b: Matrix() for p in ps for b in ([p.bone] if p.weights is None else {q for w in p.weights for q in w})}
    for key, (name, idea, make) in ideas.items():
        shapes.reset(); parts = make(); D = still(parts); stage.reset(); s = stage.setup(28); stage.world(.42); mesh.build(parts, D, stage.clay_mats(dict.fromkeys(p.mat for p in parts), h.CLAY), lambda p: p.mat); g = stage.ground(); c = stage.camera(); at = lambda z: (0, .05 * k, z)
        for v, w, hh in (("hero", 1000, 1000), ("front", 720, 620), ("back", 720, 620)):
            az, pi, tz, di, fo = V[v]; stage.no_lights(); a0 = 0 if v == "hero" else az - 24; stage.sun(3.4, a0 - 42, 62, 9); stage.sun(1.6, a0 + 150, 40, 9); stage.aim(c, at(tz), az, pi, di, fo); stage.shoot(d / f"{key}_{v}.png", w, hh)
        stage.reset(); s = stage.setup(12, denoise=False); mesh.build(parts, D, ink(), lambda p: "i"); n = len(shapes.CH); man = mesh.build(stage.soldier(-.70 * h.HEIGHT), {"root": Matrix()}, {"i": stage.flat("ink2", (.012, .012, .014))}, lambda p: "i", "man"); del shapes.CH[n:]; c = stage.camera()
        for v, az, pi, t in (("o_front", 0, 0, (-.09 * h.HEIGHT, 0, .49 * h.HEIGHT)), ("o_side", 90, 0, (0, 0, .49 * h.HEIGHT)), ("o_top", 0, 89.9, (0, 0, 0))): man.hide_render = v != "o_front"; stage.aim(c, t, az, pi, 20, ortho=1.38 * h.HEIGHT * 1.15); stage.shoot(d / f"{key}_{v}.png", 480, 400)
        man.hide_render = True; cover = []; az, pi, tz, di, fo = V["straight"]
        for j in range(8):                                    # it turns, the camera stays; a walker whose legs do not turn says so with TURNS
            if h.TURNS: bpy.data.objects.remove(next(o for o in bpy.data.objects if o.name.startswith("Hero"))); R = shapes.rot("Z", 45 * j); shapes.reset(); ps = make(); [p.xf(R) for p in ps if h.TURNS(p)]; mesh.build(ps, D, ink(), lambda p: "i"); a = 0
            else: a = -45 * j
            stage.aim(c, (0, 0, tz), a, pi, di, fo); stage.shoot(d / f"{key}_f{j}.png", 480, 480); cover.append(cv2.imread(str(d / f"{key}_f{j}.png"), -1)[..., 3] / 255.)
        r = measure.turning(cover); note(f"{key} {name}: S2 outline that changes when it turns its back {r['back']:.0%} (worst side {r['back_worst']:.0%}), with 45 degrees {r['step']:.0%} (worst {r['step_worst']:.0%}); {mesh.tris(parts)} triangles in clay"); cells.append(Concept(key, name, idea, d, r["back"], key == h.PICK))
    note(f"S5 one metre is {stage.pixels_per_metre():.0f} pixels at the zoom a match starts with: the hero is about {h.HEIGHT * stage.pixels_per_metre():.0f} pixels tall")
    S = Sheet(f"The {h.title}, phase 1: silhouette", "Middle: the game's camera. The soldier is 1.8 m tall."); [S.row(1210, (cells[i:i + 2] + [Blank()])[:2]) for i in range(0, len(cells), 2)]; S.save(sheet)


# ---------------------------------------------------------------- phase 2
def values(h, note, out, sheet):
    info = bake.bake(h); paint.paint(h); d = h.out / "values"; G = Grey(h); [G.take(d / f"{v}.png", v, w, w) for v, w in (("hero", 1100), ("front", 760), ("back", 760), ("straight", 760))]
    other = [p for p in h.POSES if p not in ("rest", "hero")][:1]
    if other: Grey(h, other[0]).take(d / "other.png", "front", 760, 760)
    r = int(h.HEIGHT * stage.pixels_per_metre() * 1.3)
    for j, a in enumerate((25, 115, 205, 295)): Grey(h, samples=24, **(dict(yaw=a) if h.TURNS else {})).take(d / f"turn{j}.png", measure.true_view(0 if h.TURNS else -a, h.HEIGHT, r), r, r, 24)
    T = measure.tones(h); F = Grey(h, tones=T); F.take(d / "tones.png", "hero", 1100, 1100); z = measure.zones(h); a = np.load(h.atlas / "layers.npz")["out"][..., 0]; on = np.load(h.atlas / "geo.npz")["ID"] >= 0
    note("V1 average lightness, 0 black to 100 white:", ", ".join(f"{n} {v[0]:.0f}" for n, v in z.items() if n.islower())); note("   it has to climb:", " < ".join(f"{n} {z[n][0]:.0f}" for n in h.CLIMB if n in z)); note(f"V2 {h.FOCAL_POINT} {z[h.FOCAL_POINT][0]:.0f} against {h.AROUND} {z[h.AROUND][0]:.0f}: {z[h.FOCAL_POINT][0] - z[h.AROUND][0]:.0f} steps")
    note(f"V3 darkest {100 * a[on].min():.0f}, lightest {100 * a[on].max():.0f}"); note(f"V4 spread of lightness: lower body {z['LOWER'][1]:.0f}, upper body {z['UPPER'][1]:.0f}"); note(f"V7 sheet {h.sheet_size}, {info['fill']:.0%} filled, {info['texels']} texels a metre")
    g = lambda v: "#%02x%02x%02x" % ((round(float(paint.to_srgb(v)) * 255),) * 3); S = Sheet(f"The {h.title}, phase 2: light and dark", "Grey on purpose. Colour comes next and keeps these values.")
    one = lambda *f: window([d / q for q in f]); four = [(t, f) for t, f in (("Game camera, front", "front.png"), ("Turned away", "back.png"), ("Straight on", "straight.png"))] + ([(f"State: {other[0]}", "other.png")] if other else []); w4 = one(*(f for _, f in four)); w1 = one("hero.png")
    S.row(1040, [Cell("Painted", pic=str(d / "hero.png"), crop=w1, fit=True, soft=True, wide=1.25), Cell("Five flat tones", pic=str(d / "tones.png"), crop=w1, fit=True)]); S.row(640, [Cell(t, pic=str(d / f), crop=w4, fit=True, soft=True) for t, f in four])
    if h.VALUE_CHOICE:
        cells = []; keep = dict(h.__dict__)
        for i, (t, sub, what) in enumerate(h.VALUE_CHOICE):
            h.__dict__.update(what); paint.paint(h); G = Grey(h, samples=24); ims = []
            for v in ("front", "back"): G.take(d / f"choice{i}_{v}.png", v, 640, 640); ims.append(cv2.imread(str(d / f"choice{i}_{v}.png"), -1))
            x0, y0, x1, y1 = window([d / f"choice{i}_{v}.png" for v in ("front", "back")]); cv2.imwrite(str(d / f"choice{i}.png"), np.concatenate([q[y0:y1, x0:x1] for q in ims], 1)); cells.append(Cell(t, sub, pic=str(d / f"choice{i}.png"), fit=True, soft=True, tag="My pick" if i == 0 else ""))
        h.__dict__.clear(); h.__dict__.update(keep); paint.paint(h); S.row(720, cells)
    cw = one(*(f"turn{j}.png" for j in range(4))); S.row(max(440, 140 + 2 * (cw[3] - cw[1])), [Bars("Average lightness by zone", "0 black to 100 white", {n.capitalize(): (z[n][0], g(z[n][0] / 100)) for n in sorted((q for q in z if q.islower() and q != "rest"), key=lambda q: -z[q][0])[:7]}, 100, "")] + [Strip(t, [str(d / f"turn{j}.png") for j in range(4)], 2, crop=cw, scale=1, soft=True, back=g(v), ink=INK if v > .6 else "#ffffff", wide=.8) for t, v in (("Dark ground, true size", .22), ("Middle ground", .48), ("Light ground", .76))]); S.save(sheet)


# ---------------------------------------------------------------- phase 3
def colours(h, note, out, sheet):
    if not (h.atlas / "layers.npz").exists(): bake.bake(h); paint.paint(h)
    C = colour.Colours(h); d = h.out / "colour"; S3 = Shot(h); S3.wear(C, PLAYERS[0][1]); hero = S3.take("hero", 1080, 1080, 18, studio(1080, 1080)); write(d / "hero.png", hero); write(d / "close.png", S3.take("close", 1080, 1000, 16, studio(1080, 1000, 27, 60, .62)))
    for v in ("front", "back"): write(d / f"{v}.png", S3.take(v, 700, 664, 12, GREY))
    sh = measure.shares(S3, C); pics = {v: {} for v in ("front", "back")}
    for n, hx in PLAYERS:
        S3.wear(C, hx, True)
        for v in ("front", "back"): p = S3.take(v, 300, 284, 8, GREY); write(d / f"p_{n}_{v}.png", p); pics[v][n] = p
    lo, hi = measure.limits(C); st = measure.strength(h, C); fo = measure.focal(h, C); worst = min(fo.items(), key=lambda q: q[1][0] - q[1][1])
    note(f"C1 lightness moved by {measure.drift(C)} on average"); note("C3 strength of colour by zone:", ", ".join(f"{n} {v}" for n, v in st.items() if v is not None)); note(f"C4 player's colour covers {sh['front']['player']} % from the front, {sh['back']['player']} % from behind"); note(f"C5 glow covers {sh['front']['glow']} % and {sh['back']['glow']} %")
    for v in ("front", "back"): pr, px = measure.pairs(pics[v]); note(f"C6 closest players, {v}:", ", ".join(f"{a}/{b} {x}" for x, a, b in pr[:4]), f"({px} pixels)")
    note(f"C7 {h.FOCAL_POINT} against {h.AROUND}, weakest player {worst[0]}: {worst[1][0]} to {worst[1][1]}, {worst[1][0] - worst[1][1]} steps"); note(f"C8 darkest channel {lo}, lightest {hi} of 255")
    dark = Shot(h, ground="rock"); dark.wear(C, PLAYERS[0][1], True); write(d / "dark.png", dark.take("front", 560, 531, 12))
    S = Sheet(f"The {h.title}, phase 3: colour", f"Shown for player 1, {PLAYERS[0][0].lower()}."); S.row(1130, [Cell(pic=str(d / "hero.png"), bare=True), Cell(pic=str(d / "close.png"), bare=True, wide=1.05)]); S.row(230, [Swatches("Three source colours, everything else is a blend", h.PALETTE or [("Main", ["#b08c36"]), ("Second", ["#262e49"]), ("Accent", [swatch(*h.GLOW)])])])
    S.row(620, [Cell("Same picture in grey", pic=cv2.cvtColor(cv2.cvtColor(pic(hero), cv2.COLOR_RGB2GRAY), cv2.COLOR_GRAY2RGB)), Cell("Game camera, front", pic=str(d / "front.png")), Cell("Turned away", pic=str(d / "back.png")), Cell("Dark ground", pic=str(d / "dark.png"))])
    if h.COLOUR_CHOICE:
        S3 = Shot(h); cells = []; keep = dict(h.__dict__)
        for i, (t, sub, what) in enumerate(h.COLOUR_CHOICE):
            h.__dict__.update(what); Q = colour.Colours(h); S3.wear(Q, PLAYERS[0][1]); a = [S3.take(v, 560, 531, 10, GREY)[:, 80:480] for v in ("front", "back")]; write(d / f"choice{i}.png", np.concatenate(a, 1)); cells.append(Cell(t, sub, pic=str(d / f"choice{i}.png"), tag="My pick" if i == 0 else ""))
        h.__dict__.clear(); h.__dict__.update(keep); S.row(640, cells)
    two = []
    for n, hx in PLAYERS: write(d / f"p_{n}.png", np.concatenate([pics["front"][n], np.ones((284, 6, 3)) * .72, pics["back"][n]], 1)); two.append((str(d / f"p_{n}.png"), n, "#" + hx))
    S.row(1160, [Strip("The 12 player colours, front and back", two, 4, f"The player's colour covers {sh['front']['player']:.0f} % from the front, {sh['back']['player']:.0f} % from behind. Glow covers {sh['front']['glow']:.0f} % and {sh['back']['glow']:.0f} %.")]); S.save(sheet)


# ---------------------------------------------------------------- phase 4
def model(h, note, out, sheet):
    bake.bake(h); paint.paint(h); C = colour.Colours(h); d = h.out / "model"; S3 = Shot(h); S3.wear(C, PLAYERS[0][1]); write(d / "hero.png", S3.take("hero", 1476, 1416, 18, studio(1476, 1416, 34, 70))); k = h.HEIGHT; cells = []
    for i, (t, az, pi, at, di, fo) in enumerate(h.CLOSEUPS): write(d / f"c{i}.png", S3.take((az, pi, at, di, fo), 1000, 820, 14, studio(1000, 820, 34, 66))); cells.append(Cell(t, pic=str(d / f"c{i}.png")))
    looks = [(0, 12, .60), (50, 18, .60), (-40, 10, .70), (30, 10, .38), (10, -8, .30), (180, 12, .66), (90, 8, .55), (20, 68, .66)]; tiles = [pic(S3.take((a, p, (0, 0, z * k), 5.4 * k / 3.9, 27), 620, 540, 9, studio(620, 540, 34, 66))) for a, p, z in looks]; see = out / "numbers/4_eight_angles.jpg"; see.parent.mkdir(exist_ok=True)
    cv2.imwrite(str(see), np.concatenate([np.concatenate(tiles[i:i + 4], 1) for i in (0, 4)])[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 88]); parts = h.parts(); T = mesh.tris(parts); hits = measure.touches(h, h.POSES); z = measure.zones(h); D, maps = measure.detail(h, C); show = {}
    for v in ("front", "back"): note(f"M1 busy share by zone, {v}:", ", ".join(f"{n} {q[1]} % (of {q[0]} % of the figure)" for n, q in D[v].items()))
    for n in (*h.FOCAL, *h.QUIET): v = max((D[q][n] for q in D if n in D[q]), default=None, key=lambda q: q[0]); show.update({n.capitalize(): (v[1], n in h.FOCAL)} if v else {})
    note(f"M2 {T} triangles, {len(parts)} parts, {len(h.bones())} bones"); [note(f"M3 pose {p}, {w}:", ", ".join(f"{a}/{b} {n}" for (a, b), n in list(q.items())[:6])) for (p, w), q in hits.items()]; note(f"M3 poses tested: {', '.join(h.POSES)}; contacts in {len(hits)}"); [note(f"M3 pose {p}: {w} at {n} corners") for (p, w), n in measure.pokes(h, h.POSES).items()]; note(f"M5 look at {see.name} at full size and write down every fault"); note("M6 average lightness:", ", ".join(f"{n} {v[0]:.0f}" for n, v in z.items() if n.islower()))
    heat = np.concatenate([measure.heat(*maps[v]) for v in ("front", "back")], 1); ys, xs = np.nonzero(heat[..., 3]); heat = heat[ys.min():ys.max(), xs.min():xs.max()]; S = Sheet(f"The {h.title}, phase 4: final model and detail", f"{T:,} triangles. Shown for player 1.")
    S.row(1130, [Cell(pic=str(d / "hero.png"), bare=True, wide=1.0)] + cells[:1]); [S.row(600, (cells[i:i + 4] + [Blank()] * 3)[:4]) for i in range(1, len(cells), 4)]; S.row(700, [Cell("Where the fine detail sits", "Light is busy, dark is calm. Game camera, front and turned away.", pic=Image.fromarray(heat, "RGBA"), fit=True, wide=1.3), Bars("Share of each zone that is busy", "Brass bars should lead, blue-grey bars should rest.", show)]); S.save(sheet)


# ---------------------------------------------------------------- phase 5
def field(h, note, out, sheet):
    C = colour.Colours(h); d = h.out / "field"; H = h.HEIGHT; own, foe = PLAYERS[0], PLAYERS[1]; rng = np.random.default_rng(3); lin = lambda hx: tuple(float(q) * .8 for q in colour.hexlin(hx)); near = H * .5 + 1.4
    rows = [(-near - 1.1 * (i % 2), (i // 2 - 3) * 1.15) for i in range(14)] + [((i % 5 - 2) * 1.15, near + 1.2 + 1.1 * (i // 5)) for i in range(10)]; enemy = [(near + 6 + 1.1 * (i % 2), (i // 2 - 3) * 1.15) for i in range(14)]; W, HH = 1190, 830; cells = []
    def men(where, turn): return lambda: [p for i, (x, y) in enumerate(where) for p in stage.soldier(x, y, turn + rng.uniform(-6, 6))]
    lead = 0; scenes = 0; grounds = []; names = list(GROUNDS)
    for night in (False, True):
        for g in names:
            S5 = Shot(h, ground=g, night=night, floor=80, samples=16); S5.men(men(rows, 90), lin(own[1])); S5.men(men(enemy, -90), lin(foe[1])); S5.wear(C, own[1], True); v = measure.true_view(24, H, W); p = S5.take(v, W, HH, 16); cov = S5.cover(v, W, HH); spots = [(q.x * W, (1 - q.y) * HH) for x, y in rows for q in [world_to_camera_view(bpy.context.scene, S5.cam, Vector((x, y, 1.0)))]]
            o, (a, b) = measure.outline(p, cov), measure.pull(p, cov, spots); scenes += 1; lead += a >= b * .97; when = "night" if night else "day"; note(f"B1 {g}, {when}: {o} % of the outline stands out. B2 pull: hero {a}, strongest soldier of his army {b}"); ys, xs = np.nonzero(cov > .5); cy, cx = int((ys.min() + ys.max()) / 2), int((xs.min() + xs.max()) / 2); r = int(max(np.ptp(ys), np.ptp(xs)) * .62) + 6; q = p[max(0, cy - r):cy + r, max(0, cx - r):cx + r]; grounds.append((cv2.resize(pic(q), None, fx=3, fy=3, interpolation=cv2.INTER_LINEAR), f"{g.capitalize()}, {when}  {o} %"))
            if g == "grass": write(d / f"{when}.png", p); cells.append(Cell(f"{when.capitalize()}, at true 1080p size", pic=str(d / f"{when}.png")))
    note(f"B2 the hero leads or is level in {lead} of {scenes} scenes"); turns, two = [], []; pics = {}
    for j in range(8): S5 = Shot(h, ground="grass", samples=16, **(dict(yaw=45 * j) if h.TURNS else {})); S5.wear(C, own[1], True); r = int(H * 40 * 1.25); turns.append(pic(cv2.resize(S5.take(measure.true_view(0 if h.TURNS else -45 * j, H, r), r, r, 16).astype(np.float32), None, fx=2, fy=2)))
    for night in (False, True):
        S5 = Shot(h, ground="grass", night=night, samples=16)
        for t, v in (("front", 24), ("back", 200)):
            r = int(H * 40 * 1.25)
            for n, hx in PLAYERS: S5.wear(C, hx, True); pics.setdefault((night, t), {})[n] = S5.take(measure.true_view(v, H, r), r, r, 8)
            pr, px = measure.pairs(pics[night, t]); note(f"B3 closest players, {'night' if night else 'day'}, {t}:", ", ".join(f"{a}/{b} {x}" for x, a, b in pr[:4]), f"({px} pixels)")
    for n, hx in PLAYERS: two.append((pic(cv2.resize(np.concatenate([pics[False, "front"][n], pics[True, "back"][n]], 1).astype(np.float32), None, fx=2, fy=2)), n, "#" + hx))
    note("B6 these grounds are stand-ins. Take the last pictures on the project's own maps, in its own light"); S = Sheet(f"The {h.title}, phase 5: on the battlefield", "Stand-in soldiers and grounds, true size at 1080p."); S.row(900, cells); S.row(960, [Strip("Five grounds by day and by night, enlarged", grounds, 5, "How much of the outline stands out from the ground.")]); S.row(420, [Strip("Eight facings", turns, 8, "Enlarged twice.")]); S.row(1160, [Strip("Twelve players: front by day, back by night", two, 4)]); S.save(sheet)


def preview(h, note, out, sheet):
    d = h.out / "preview"; colour.Colours(h).unity(d, h.name); got = export.fbx(h, d, still=True)
    print(f"{got['full']} and {got['light']} triangles in {d}. Put the folder under Assets/_HeroPreview/, look at him on two maps in the morning, at noon, in the evening, at night and in rain, save the screenshots in {out / 'sheets'}, then take the folder out again.")


# ---------------------------------------------------------------- phase 6
def files(h, note, out, sheet):
    C = colour.Colours(h); C.unity(h.out / "unity", h.name); got = export.fbx(h, h.out / "unity"); note(f"M2 full model {got['full']} triangles, R6 light model {got['light']}, {got['bones']} bones, clips:", ", ".join(n + " " + str(len(c["frames"])) for n, c in got["clips"].items()) or "none")
    note("R2 planted feet slide, mm:", measure.slides(h, got["clips"]) or "no clip says its speed"); gaps = measure.closes(got["clips"]); note("R4 gap of the looping clips, mm:", gaps or "no looping clip"); mv = measure.moving(h, got["clips"]); [note(f"R3 {n}: {k} pictures,", "; ".join(f"{w} in {q[0]} ({'/'.join(q[1])})" for w, q in b.items()) or "nothing touches") for n, (k, b) in mv.items()]
    for n, c in got["clips"].items():
        for (_, w), k in list(measure.pokes(h, frames={i: D for i, D in enumerate(c["frames"]) if i % 6 == 0}).items())[:4]: note(f"R3 {n}: {w} at {k} corners")
    back, odd = export.read_back(h, got); note("R7 worst corner after reading the file back, mm:", back); note("R7 nodes with a scale or a turn:", odd or "none"); V = measure.true_view(24, h.HEIGHT, 400); pics = {}
    for k in ("full", "light"):
        S6 = Shot(h, ground="grass", samples=24)
        if k == "light": n = [dict(c) for c in shapes.CH]; ps, ch = export.light(h); shapes.CH[:] = ch; bpy.data.objects.remove(S6.ob); S6.ob = mesh.build(ps, S6.D, {"m": S6.mb}, lambda p: "m"); shapes.CH[:] = n
        S6.wear(C, PLAYERS[0][1]); pics[k] = (S6.take(V, 400, 400, 24), S6.cover(V, 400, 400)); pics[k + "2"] = S6.take((24, stage.GAME["pitch"], h.HEIGHT * .42, 20 * h.HEIGHT / 3.9, 17.5), 700, 700, 18)
    m = np.maximum(pics["full"][1], pics["light"][1]) > .5; bl = lambda x: cv2.GaussianBlur(x.astype(np.float32), (0, 0), 1.2); df = np.linalg.norm(measure.lab(bl(pics["full"][0])) - measure.lab(bl(pics["light"][0])), axis=2); note(f"R6 at game zoom {100 * float((df[m] > 10).mean()):.0f} % of the pixels differ between the two models after a 1 pixel blur")
    S = Sheet(f"The {h.title}, phase 6: movement and files", "The same model, sheets and clips as in the Unity folder."); d = h.out / "files"
    for n, c in list(got["clips"].items())[:4]:
        fr = c["frames"]; ims = []
        for i in np.linspace(0, len(fr) - (2 if c.get("loop") else 1), 6).astype(int): S6 = Shot(h, D=fr[i], samples=12); S6.wear(C, PLAYERS[0][1], True); ims.append((pic(S6.take((52, 14, h.HEIGHT * .46, 12.9 * h.HEIGHT / 3.9, 27), 420, 420, 10, look.WALL)), f"{i / 30:.2f} s", ""))
        S.row(470, [Strip(f"{n}, {(len(fr) - 1) / 30:.1f} seconds", ims, 6)])
    S.row(760, [Cell(f"Full model, {got['full']:,} triangles", pic=pic(pics["full2"])), Cell(f"Light model, {got['light']:,} triangles", pic=pic(pics["light2"])), Cell("Full, at true size, enlarged twice", pic=pic(cv2.resize(pics["full"][0].astype(np.float32), None, fx=2, fy=2))), Cell("Light, at true size, enlarged twice", pic=pic(cv2.resize(pics["light"][0].astype(np.float32), None, fx=2, fy=2)))]); S.save(sheet); note("files in", h.out / "unity")


def main():
    if len(sys.argv) < 3 or sys.argv[2] not in PHASE: sys.exit(__doc__)
    name, what = sys.argv[1], sys.argv[2]; h = load(name); n = PHASE[what]; h.title = getattr(h, "title", None) or re.sub(r"(?<=[a-z])(?=[A-Z])", " ", h.name)
    try: g = hero_gate.require(h.name, n)
    except hero_gate.Stop as e: sys.exit(str(e))
    tag = f"{n}_{hero_gate.PHASES[n]['name'].lower()}"; d = g.current; live = d.n == n and d.status == "open"; to = g.dir if live else h.out / "again"          # what the developer has approved stays as he saw it
    note = Notes(to / f"numbers/{tag}.txt", f"{h.name}, phase {n}: {hero_gate.title(n)}. python make.py {h.name} {what}"); sheet = to / f"sheets/{tag}.jpg"; t = time.time()
    dict(clay=clay, values=values, colour=colours, model=model, field=field, preview=preview, export=files)[what](h, note, to, sheet)
    if what == "preview": return
    note.save()
    print(f"{time.time() - t:.0f} s. Sheet and numbers are in {g.show(to)}. " + (f"Look at the sheet at full size, write it up in {hero_gate.filename(n)}, then: python tools/hero_gate.py check {h.name}" if live else f"Phase {n} is closed, so its document and its pictures were left alone. To change it: python tools/hero_gate.py redo {h.name} \"his words\" --phase {n}"))


if __name__ == "__main__": main()
