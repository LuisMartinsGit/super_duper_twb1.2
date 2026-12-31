"""phase1.py: draws phase 1 of the Guildmaster, the four ideas and the sheet of the vault, and measures what the kit does not.

    python tools/blender/heroes/guildmaster/phase1.py        about 19 minutes on two cores

It is make.py's own command `clay` with rows and measurements of his added. The kit itself is not changed, and the same lock stands before it: it draws
only while phase 1 is open.

    S3  how tall the chosen one is, with and without his gold
    S4  the four beside the real units of the game, in black, from the game's camera, and how much two outlines have in common
    S5  how much of each concept's main shape the camera sees, and how much of it stands clear of the man in black, in each of the eight facings
    S6  what cuts into what: the chosen one on every way between his gestures, his vault through all it can do, the arm of A likewise, B and C as they stand

and the sheet of the vault, sheets/1_vault.jpg, which the developer judges.
"""
import math, sys
from pathlib import Path
sys.path[:0] = [str(p) for p in (Path(__file__).resolve().parent, Path(__file__).resolve().parents[1]) if str(p) not in sys.path]
import kit, bpy, cv2
import numpy as np
from mathutils import Matrix, Vector
import figure, gear
from kit import mesh, shapes as K, stage
from kit.sheet import BRASS, INK, SOFT, font

PROJECT = Path(__file__).resolve().parents[4]; CIV = "Assets/GameData/TechTree/Civs/Alanthor/"
# name: (file, the meshes that are worn, a weapon from another file). All stand in the first pictures of their Idle clip.
UNITS = {"Spearman": ("Buildings/Garrison/Units/Spearman/Art/Spearman.fbx", ("Body_L3",), ("Buildings/Garrison/Units/Spearman/Art/Spearman_Weapons.fbx", "Weapon_T2")), "Swordsman": ("Buildings/Garrison/Units/Swordsman/Art/Swordsman.fbx", ("Body_L3",), ("Buildings/Garrison/Units/Swordsman/Art/Swordsman_Weapons.fbx", "Weapon_T2")),
         "Archer": ("Buildings/ArcheryRange/Units/Archer/Art/Archer.fbx", ("Body_L3", "Bow_T2", "Arrows_T2"), None), "Crossbowman": ("Buildings/ArcheryRange/Units/Crossbowman/Art/Crossbowman.fbx", ("Body_L3", "Crossbow_T2"), None), "Longbowman": ("Buildings/ArcheryRange/Units/Longbowman/Art/Longbowman.fbx", ("Body_L3", "Bow_T0", "Arrows_T2"), None),
         "Scout": ("Buildings/Fortress/Units/Scout/Art/ScoutAlanthor.fbx", ("Scout_Body", "Scout_Hand", "Scout_Scarf"), None), "Worker": ("Buildings/Fortress/Units/Worker/Art/Worker.fbx", ("Worker_LOD0",), None), "Litharch": ("Buildings/TempleOfRidan/Units/Litharch/Art/Litharch.fbx", ("Body",), None),
         "Outrider": ("Buildings/RoyalStable/Units/Outrider/Art/Outrider.fbx", ("Body", "Level_3", "Barding_3"), ("Buildings/RoyalStable/Units/Outrider/Art/Outrider_Lances.fbx", "Weapon_T2")), "Ledger": ("Units/Ledger/Art/LedgerHero.fbx", ("Ledger_LOD0",), None)}
MAIN = {"A": ("great_", "gold0", "gold1", "gold2", "wristball"), "B": ("leaf_fan", "fan_edge", "arm", "rib", "clip", "pivot"), "C": ("gold_", "arms_", "coin", "load", "helmet", "pole"), "D": ("room", "lid", "iron", "band", "rivet", "frame", "door", "hinge", "drawer", "growth", "seat", "case", "arms", "staff", "hoard")}
PX = 80                                                       # pixels a metre on the line-up, twice the size of a match


class Still(dict):
    """Every bone where it is: the concepts are frozen as they stand."""
    def __missing__(s, k): return Matrix()


def black(objects): m = stage.flat("ink", (.012, .012, .014)); [(o.data.materials.clear(), o.data.materials.append(m)) for o in objects]


def shot(path, turn=0, px=PX, size=(7.0, 5.6)):
    """From the game's camera, without its perspective: at 37 m it hardly has any. The middle of the feet lies at half the width and 30 % of the height."""
    c = stage.camera(); w, h = size; p = math.radians(stage.GAME["pitch"]); up = .20 * h / math.cos(p); stage.aim(c, (0, 0, up), 24 - turn, stage.GAME["pitch"], 30, ortho=max(w, h)); stage.shoot(path, int(w * px), int(h * px)); bpy.data.objects.remove(c); return cv2.imread(str(path), -1)


def unit(name):
    """A unit of the game as it stands in Idle."""
    f, worn, arm_ = UNITS[name]; stage.reset(); bpy.ops.import_scene.fbx(filepath=str(PROJECT / CIV / f)); rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); act = next(a for a in bpy.data.actions if a.name.lower().endswith("|idle")); rig.animation_data.action = act
    if getattr(act, "slots", None): rig.animation_data.action_slot = act.slots[0]
    bpy.context.scene.frame_set(12); keep = [o for o in bpy.data.objects if o.type == "MESH" and o.name in worn]; [bpy.data.objects.remove(o) for o in [o for o in bpy.data.objects if o.type == "MESH" and o.name not in worn]]
    if arm_:
        had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(PROJECT / CIV / arm_[0])); new = [o for o in bpy.data.objects if o not in had]; w = next((o for o in new if o.name.startswith(arm_[1])), None) or next(o for o in new if o.type == "MESH"); w.parent = None; w.matrix_world = rig.matrix_world @ rig.pose.bones["weapon"].matrix; keep.append(w); [bpy.data.objects.remove(o) for o in new if o is not w]
    black(keep); return keep


def concept(parts):
    stage.reset(); return mesh.build(parts, Still(), {"i": stage.flat("ink", (.012, .012, .014))}, lambda p: "i")


def lineup(ideas, d, note):
    """S4. Every outline in eight facings, and which two have most in common."""
    d = Path(d); cover = {}; first = {}
    for n, (make, who) in {**{k: (v, "concept") for k, v in ideas.items()}, **{k: (None, "unit") for k in UNITS}}.items():
        if who == "concept": K.reset(); concept(make())
        else: unit(n)
        stage.setup(8, denoise=False); cover[n] = []
        for j in range(8): a = shot(d / f"line_{n}_{j}.png", 45 * j); cover[n].append(a[..., 3] > 127)
        first[n] = str(d / f"line_{n}_0.png")
    same = lambda a, b: max((p & q).sum() / (p | q).sum() for p, q in zip(cover[a], cover[b])); units = list(UNITS); foot = [u for u in units if u not in ("Ledger", "Outrider")]
    note("S4 outlines in common with a unit of the game, the worst of eight facings (100 % would be the same outline):")
    for k in ideas: r = sorted(((same(k, u), u) for u in units), reverse=True); note(f"   {k}: " + ", ".join(f"{u} {x:.0%}" for x, u in r[:3]))
    r = sorted(((same(a, b), a, b) for i, a in enumerate(foot) for b in foot[i + 1:]), reverse=True); note("   for comparison, the game's own units on foot among each other: " + ", ".join(f"{a}/{b} {x:.0%}" for x, a, b in r[:3]) + f", on average {np.mean([x[0] for x in r]):.0%}")
    return first


class Lineup:
    """All of them on one ground line, at one scale."""
    def __init__(s, title, sub, items, wide=1.0): s.title, s.sub, s.items, s.wide = title, sub, items, wide
    def draw(s, S, x, y, w, h):
        from PIL import Image
        S.panel(x, y, w, h); S.text(x + 26, y + 18, s.title, "Bold", 36); S.text(x + w - 26, y + 28, s.sub, "Medium", 26, SOFT, True); ims = []
        for name, p, mark in s.items: a = Image.open(p); q = np.asarray(a)[..., 3] > 127; xs = np.nonzero(q.any(0))[0]; ims.append((name, a.crop((xs.min(), 0, xs.max() + 1, a.height)), mark))
        say = lambda n, m: S.d.textlength(n, font=font("Bold" if m else "SemiBold", 28 if m else 22)); wide = [max(a.width, say(n, m) + 8) for n, a, m in ims]; gap = (w - 60 - sum(wide)) / (len(ims) - 1); assert gap >= 0, f"the line-up is {-gap * (len(ims) - 1):.0f} pixels too wide"; px = x + 30; ground = y + h - 180
        for (name, a, mark), full in zip(ims, wide):
            S.im.paste(a.convert("RGB"), (round(px + (full - a.width) / 2), round(ground - a.height * .70)), a.getchannel("A")); S.text(px + full / 2 - say(name, mark) / 2, y + h - 52, name, "Bold" if mark else "SemiBold", 28 if mark else 22, INK if mark else SOFT); px += full + gap


# ------------------------------------------------------------------ the four ideas, as the kit shows them
class Concept:
    """One idea: clay from the hero angle and from the game camera, outlines beside a soldier, the number, eight facings."""
    wide = 1.0
    def __init__(s, key, name, idea, d, score, pick): s.__dict__.update({k: v for k, v in locals().items() if k != "s"})
    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h); S.d.text((x + 34, y + 22), s.key, font=font("Black", 70), fill=INK); S.text(x + 104, y + 26, s.name, "Bold", 42); S.text(x + 105, y + 74, s.idea, "Medium", 28, SOFT); p = lambda n: str(s.d / f"{s.key}_{n}.png")
        if s.pick: f = font("Bold", 28); t = S.d.textlength(s.pick, font=f); S.d.rounded_rectangle((x + w - t - 78, y + 28, x + w - 34, y + 78), 25, fill=BRASS); S.d.text((x + w - t - 56, y + 35), s.pick, font=f, fill="#ffffff")
        S.pic(p("hero"), (x + 14, y + 118, 700, 650), None, True, True); S.pic(p("front"), (x + 716, y + 112, 450, 330), None, True, True); S.pic(p("back"), (x + 716, y + 442, 450, 330), None, True, True)
        for j, v in enumerate(("o_front", "o_side", "o_top")): S.pic(p(v), (x + 30 + j * 300, y + 772, 290, 232), None, True)
        S.text(x + 950, y + 820, f"{s.score * 100:.0f}%", "Bold", 58); [S.text(x + 952, y + 888 + 30 * i, t, "Medium", 24, SOFT) for i, t in enumerate(("of the outline", "changes when it", "turns its back"))]
        S.d.line((x + 34, y + 1016, x + w - 34, y + 1016), fill="#bdbdb9", width=2)
        for j in range(8): S.pic(p(f"f{j}"), (x + 27 + j * 142, y + 1026, 142, 172), None, True)


def four(h, note, out, sheet):
    """What `make.py Guildmaster clay` draws, with three differences: the pictures are taken closer and round the middle of what reaches far to one side, the
    badge says whose pick it was, and below it stand his own measurements, the neighbours, and the sheet of the vault."""
    from kit import measure, shapes
    from kit.sheet import Blank, Sheet
    note.lines[0] = "Guildmaster, phase 1: Silhouette. python tools/blender/heroes/guildmaster/phase1.py"
    ideas = h.concepts(); d = h.out / "clay"; cells = []; k = h.HEIGHT / 3.9; V = stage.views(h.HEIGHT); near = stage.views(h.VIEW or h.HEIGHT); ink = lambda: {"i": stage.flat("ink", (.012, .012, .014))}
    if len(ideas) < 3: sys.exit("concepts() in hero.py must return three ideas or more: {letter: (name, one line, function that returns its Parts in its stance)}")
    still = lambda ps: {b: Matrix() for p in ps for b in ([p.bone] if p.weights is None else {q for w in p.weights for q in w})}
    for key, (name, idea, make) in ideas.items():
        shapes.reset(); parts = make(); D = still(parts); stage.reset(); s = stage.setup(28); stage.world(.42); mesh.build(parts, D, stage.clay_mats(dict.fromkeys(p.mat for p in parts), h.CLAY), lambda p: p.mat); g = stage.ground(); c = stage.camera(); at = lambda z: (*h.MIDDLE.get(key, (0, .05 * k)), z)
        for v, w, hh in (("hero", 1000, 1000), ("front", 720, 620), ("back", 720, 620)):
            az, pi, tz, di, fo = near[v]; stage.no_lights(); a0 = 0 if v == "hero" else az - 24; stage.sun(3.4, a0 - 42, 62, 9); stage.sun(1.6, a0 + 150, 40, 9); stage.aim(c, at(tz), az, pi, di, fo); stage.shoot(d / f"{key}_{v}.png", w, hh)
        stage.reset(); s = stage.setup(12, denoise=False); mesh.build(parts, D, ink(), lambda p: "i"); n = len(shapes.CH); man = mesh.build(stage.soldier(-.70 * h.HEIGHT), {"root": Matrix()}, {"i": stage.flat("ink2", (.012, .012, .014))}, lambda p: "i", "man"); del shapes.CH[n:]; c = stage.camera()
        for v, az, pi, t in (("o_front", 0, 0, (-.09 * h.HEIGHT, 0, .49 * h.HEIGHT)), ("o_side", 90, 0, (0, 0, .49 * h.HEIGHT)), ("o_top", 0, 89.9, (0, 0, 0))): man.hide_render = v != "o_front"; stage.aim(c, t, az, pi, 20, ortho=1.38 * h.HEIGHT * 1.15); stage.shoot(d / f"{key}_{v}.png", 480, 400)
        man.hide_render = True; cover = []; az, pi, tz, di, fo = V["straight"]
        for j in range(8):                                    # it turns, the camera stays; a walker whose legs do not turn says so with TURNS
            if h.TURNS: bpy.data.objects.remove(next(o for o in bpy.data.objects if o.name.startswith("Hero"))); R = shapes.rot("Z", 45 * j); shapes.reset(); ps = make(); [p.xf(R) for p in ps if h.TURNS(p)]; mesh.build(ps, D, ink(), lambda p: "i"); a = 0
            else: a = -45 * j
            stage.aim(c, (0, 0, tz), a, pi, di, fo); stage.shoot(d / f"{key}_f{j}.png", 480, 480); cover.append(cv2.imread(str(d / f"{key}_f{j}.png"), -1)[..., 3] / 255.)
        r = measure.turning(cover); note(f"{key} {name}: S2 outline that changes when it turns its back {r['back']:.0%} (worst side {r['back_worst']:.0%}), with 45 degrees {r['step']:.0%} (worst {r['step_worst']:.0%}); {mesh.tris(parts)} triangles in clay"); cells.append(Concept(key, name, idea, d, r["back"], h.PICKED if key == h.PICK else ""))
    note(f"S5 one metre is {stage.pixels_per_metre():.0f} pixels at the zoom a match starts with: the hero is about {h.HEIGHT * stage.pixels_per_metre():.0f} pixels tall")
    S = Sheet(f"The {h.title}, phase 1: silhouette", "Middle: the game's camera. The soldier is 1.8 m tall."); [S.row(1210, (cells[i:i + 2] + [Blank()])[:2]) for i in range(0, len(cells), 2)]; rest(h, S, d, out, note); S.save(sheet)


def rest(h, S, d, out, note):
    """His own part: the measurements the kit does not make, the row of neighbours, and the sheet of the vault."""
    from hero_guildmaster import armed, carrying, man, vault, way
    ideas = {k: v[2] for k, v in h.concepts().items()}; clear(ideas, note); seen(ideas, note); touch(man, note)
    for k, own in (("A", ("hose", "ownhand")), ("B", ("offer",)), ("C", ("pole", "saddle", "fork"))): stands(k, ideas[k], man if k != "C" else carrying, own, note)
    works(way, note); first = lineup(ideas, d, note); S.row(620, [Lineup("Beside the units he will stand among", "The game's own models, from the game's camera, twice as large as in a match.", [(n, p, n in ideas) for n, p in first.items()])])
    vault_sheet(h, vault, armed, first, true_size(ideas, h, out, note), d, out, note)


# ------------------------------------------------------------------ the sheet of the chosen one
def clay(P, h, path, w, hh, az, pi, tz, di, fo, at=(-.12, .10), samples=22):
    """One picture in clay, lit as the kit lights its own."""
    stage.reset(); stage.setup(samples); stage.world(.42); mesh.build(P, Still(), stage.clay_mats(dict.fromkeys(p.mat for p in P), h.CLAY), lambda p: p.mat); stage.ground(); c = stage.camera(); a0 = 0 if az == 24 else az - 24; stage.sun(3.4, a0 - 42, 62, 9); stage.sun(1.6, a0 + 150, 40, 9); stage.aim(c, (*at, tz), az, pi, di, fo); stage.shoot(path, w, hh); return str(path)


LEVELS = ((0, "Level 1"), (1, "Level 3: Bounty"), (2, "Level 6: Restock"), (3, "Level 10: Seize"))


def vault_sheet(h, make, sword, first, facings, d, out, note):
    """The sheet the developer judges: the chosen one from three sides, staff or sword, at work, growing, at true size and beside the real units."""
    from kit.sheet import Cell, Sheet, Strip, feather, window
    from PIL import Image
    d = Path(d); new = lambda *a: (K.reset(), make(*a))[1]; tall = []
    for s in range(4): P = new("rest", s); tall.append(max(v.z for p in P if p.name.startswith("growth") for v in p.v))
    top = lambda *n: max(v.z for p in P if p.name.startswith(n) for v in p.v); note(f"S3 heights as drawn in the game: the man {top('hair', 'knot'):.2f} m with his hair, his staff {top('staff'):.2f} m, the lid of the vault {top('lid'):.2f} m, the arms beside it {top('arms'):.2f} m, the highest gold " + ", ".join(f"{z:.2f} m at {t.split(':')[0].lower()}" for (_, t), z in zip(LEVELS, tall)))
    sides = (("The Vault", "He leans on a walking staff.", 24, 13, h.PICKED), ("From behind", "The round door, the drawers, the case of arms.", 205, 18, ""), ("From his right", "The staff goes first, the vault comes behind.", -66, 13, "")); pics = [clay(new("rest"), h, d / f"vault_{i}.png", 1200, 1400, az, pi, 1.60, 10.4, 21) for i, (_, _, az, pi, _) in enumerate(sides)]; one = window(pics, .07); three = [Cell(t, sub, pic=p, crop=one, fit=True, soft=True, tag=tag) for p, (t, sub, _, _, tag) in zip(pics, sides)]
    # the open choice: the same man, the same stance, only the weapon changes
    pair = {n: [clay((K.reset(), f())[1], h, d / f"weapon_{n}{i}.png", 1000, 1000, *v) for i, v in enumerate(((24, 13, 1.60, 10.4, 21), (24, 47, 1.42, 13.6, 17.5, (-.10, .18))))] for n, f in (("staff", make), ("sword", sword))}; near, far = (window([pair[n][i] for n in pair], .05) for i in (0, 1)); cells = []
    for n, title, sub, tag in (("staff", "1  Walking staff", "It carries part of his load, and it says merchant.", "My pick"), ("sword", "2  Sword", "Quicker to read as a weapon, but it says soldier.", "")):
        A, B = feather(Image.open(pair[n][0]).crop(near)), feather(Image.open(pair[n][1]).crop(far)); B = B.resize((round(B.width * A.height / B.height), A.height), Image.LANCZOS); m = Image.new("RGBA", (A.width + B.width + 60, A.height)); m.paste(A, (0, 0)); m.paste(B, (A.width + 60, 0)); m.save(d / f"weapon_{n}.png"); cells.append(Cell(title, sub, pic=str(d / f"weapon_{n}.png"), fit=True, tag=tag))
    does = (("restock", "Restock: drawers open, arms rise", 216, 20), ("seize", "Seize: the vault opens", 208, 20), ("seize", "Seize: he points, they are his", 24, 14), ("strike", "He strikes with the staff", -48, 14), ("run", "He runs", -62, 14)); pics = [clay(new(g), h, d / f"work_{i}.png", 860, 1000, az, pi, 1.60, 10.4, 21) for i, (g, _, az, pi) in enumerate(does)]; work = Strip("What it does", [(p, q[1], "") for p, q in zip(pics, does)], 5, "Rough poses, to test that nothing gets in the way. Movement comes in phase 6.", crop=window(pics, .06), fit=True, soft=True)
    pics = [clay(new("rest", s), h, d / f"grow_{s}.png", 900, 900, 24, 47, 1.42, 13.6, 17.5, (-.10, .18)) for s, _ in LEVELS]; grow = Strip("Bounty: the gold on the vault grows as he rises", [(p, t, "") for p, (_, t) in zip(pics, LEVELS)], 4, "The game's camera. A player sees at a glance how far he has come.", crop=window(pics, .06), fit=True, soft=True)
    K.reset(); concept(make("rest", 0)); stage.setup(8, denoise=False); shot(d / "line_low_0.png"); units = [(n, p, False) for n, p in first.items() if n in UNITS]
    S = Sheet("The Guildmaster, phase 1: the vault", "Clay on purpose. Light and colour come next."); S.row(1100, three); S.row(900, cells); S.row(760, [work]); S.row(700, [grow]); S.row(320, [Strip("Eight facings, as large as in a match", [(q, "", "") for q in facings], 8, "At 100 % every pixel is a pixel of a 1080p screen.", scale=1)])
    S.row(600, [Lineup("Beside the units he will stand among", "The game's own models, from the game's camera, twice as large as in a match.", [("Level 1", str(d / "line_low_0.png"), True), ("Level 10", first["D"], True)] + units)]); S.save(Path(out) / "sheets/1_vault.jpg")


def true_size(ideas, h, out, note):
    """S5. The four in eight facings, one metre 40 pixels, as large as on a 1080p screen. Open it at 100 %."""
    from PIL import Image
    rows = []; chosen = None
    for k, make in ideas.items():
        K.reset(); P = make(); stage.reset(); stage.setup(24); stage.world(.42); mesh.build(P, Still(), stage.clay_mats(dict.fromkeys(p.mat for p in P), h.CLAY), lambda p: p.mat); stage.ground(); row = []
        for j in range(8): stage.no_lights(); a = 24 - 45 * j; stage.sun(3.4, a - 66, 62, 9); stage.sun(1.6, a + 126, 40, 9); q = shot("/tmp/true.png", 45 * j, 40, (5.4, 5.4)); al = q[..., 3:] / 255.; row.append((q[..., :3] * al + np.array((150, 156, 150)) * (1 - al)).astype(np.uint8)[..., ::-1])
        rows.append(np.concatenate(row, 1)); chosen = row if k == h.PICK else chosen
    f = Path(out) / "numbers/1_true_size.png"; f.parent.mkdir(parents=True, exist_ok=True); Image.fromarray(np.concatenate(rows)).save(f); note(f"S5 look at {f.name} at 100 %: the four in eight facings as large as in a match"); return chosen


# ------------------------------------------------------------------ S5
def flat(parts, a, px=60, W=360):
    """The outline of Parts from the game's camera without rendering. a: the camera's turn in degrees."""
    a = math.radians(a); p = math.radians(stage.GAME["pitch"]); r = np.array([math.cos(a), math.sin(a), 0]); u = np.array([-math.sin(a), math.cos(a), 0]) * math.sin(p) + np.array([0, 0, math.cos(p)]); m = np.zeros((W, W), np.uint8)
    for q in parts:
        v = np.array([tuple(c) for c in q.v]); xy = np.stack([(v @ r * px + W / 2).round(), (W * .78 - v @ u * px).round()], 1).astype(int); [cv2.fillPoly(m, [xy[list(f)]], 255) for f in q.f]
    return m > 0


def clear(ideas, note):
    note("S5 share of the main shape that stands clear of the man, by facing (front, then turned 45 degrees each time):")
    for k, make in ideas.items():
        K.reset(); P = make(); main = [p for p in P if p.name.startswith(MAIN[k])]; rest = [p for p in P if not p.name.startswith(MAIN[k])]; v = []
        for j in range(8): a, b = flat(main, -45 * j), flat(rest, -45 * j); v.append(float((a & ~b).sum() / a.sum()))
        note(f"   {k}: " + ", ".join(f"{x:.0%}" for x in v) + f"; least {min(v):.0%}")


def seen(ideas, note, px=60):
    """S5. How much of the main shape the camera sees, by facing: what the man hides of it is lost, what it hides of him is not."""
    note("S5 share of the main shape that the camera sees, the rest is behind him or behind itself:")
    for k, make in ideas.items():
        cover = []
        for only in (False, True):
            K.reset(); P = make(); P = [p for p in P if p.name.startswith(MAIN[k])] if only else P; stage.reset(); mesh.build(P, Still(), {"w": stage.flat("white", (1, 1, 1)), "k": stage.flat("black", (0, 0, 0))}, lambda p: "w" if p.name.startswith(MAIN[k]) else "k"); stage.setup(4, denoise=False); cover.append([(lambda q: ((q[..., :3].mean(-1) > 127) & (q[..., 3] > 127)).sum())(shot("/tmp/seen.png", 45 * j, px)) for j in range(8)])
        v = [min(a / max(b, 1), 1) for a, b in zip(*cover)]; note(f"   {k}: " + ", ".join(f"{x:.0%}" for x in v) + f"; least {min(v):.0%}")


# ------------------------------------------------------------------ S6
FIXED = ("turntable", "backplate", "cage", "core", "shoulder", "hose", "wrist")                                                                        # what stands still on his back, and joints that sit in one another
MOVES = [("pay", "give"), ("give", "pay"), ("pay", "seize"), ("seize", "pay"), ("pay", "strike"), ("strike", "pay"), ("pay", "run"), ("run", "strike")]


def touch(man, note, steps=12):
    """The arm of A on every way between two gestures, against the whole man and against its own engine."""
    I = Still(); K.reset(); P, _ = man(); n = 0; bad = {}
    for a, b in MOVES:
        for i in range(steps + 1):
            G = gear.great_hand(coins=False, **gear.between(a, b, i / steps)); arm = [p for p in G if not p.name.startswith(FIXED)]; own = [p for p in G if p.name.startswith(("cage", "core", "backplate"))]; hit = {**mesh.touching(arm, P, I), **mesh.touching(arm, own, I)}; n += 1
            for (x, y), c in hit.items(): bad.setdefault((a, b), {})[x, y] = max(c, bad.get((a, b), {}).get((x, y), 0))
    note(f"S6 A, the arm against the man and its engine, {n} pictures on {len(MOVES)} ways between {len(gear.GESTURES)} gestures: " + ("; ".join(f"{a} to {b}: " + ", ".join(f"{x}/{y} {c}" for (x, y), c in list(h.items())[:4]) for (a, b), h in bad.items()) or "0 touches")); return bad


WAYS = [("rest", "restock"), ("rest", "seize"), ("rest", "raise"), ("raise", "strike"), ("strike", "rest"), ("rest", "run"), ("run", "raise")]
ARM = ("hand_R", "bracer", "dial")                              # what of his right arm is bare. Sleeves may touch the robe, they are the same cloth
ROOF = ("eave_R", "ridge_R", "eavefront_R", "ridgeend_R")


def works(way, note, steps=12):
    """S6 for the chosen one. Staff and right arm on every way between his gestures, against the rest of him and the vault; then the door through its whole swing,
    the drawers, the rising arms and every stage of the gold, against him and against each other."""
    I = Still(); figure.RIGHT[0] = .55; BN, D = figure.stand(right=way("rest", "rest", 0)["right"]); worn = figure.clothes(); arm = [p for p in worn if p.name.startswith(ARM)]; lift = [p for p in worn if p.name in ROOF]; P = [p for p in figure.dressed(D) if not p.name.startswith((*ARM, *ROOF, "sleeve_R", "under_R"))]; S = gear.strongroom(3); n = 0; bad = {}; wrist = 0; frozen = lambda ps, E: [(lambda q: (setattr(q, "v", mesh.posed(p, E)), setattr(q, "f", p.f), q)[2])(K.Part(p.name, "root", p.mat)) for p in ps]
    for a, b in WAYS:
        for i in range(steps + 1):
            w = way(a, b, i / steps); _, E = figure.stand(right=w["right"], shrug=w["shrug"]); cane = gear.staff(gear.upright(figure.held(E), w["right"][1]), w["grip"]); A = frozen(arm, E); wrist = max(wrist, figure.BEND[0])
            V_ = P + frozen(lift, E) + [p for p in (gear.strongroom(3, *w["vault"]) if any(w["vault"]) else S) if not p.name.startswith("backplate")]; hit = {**mesh.touching(cane, V_ + [p for p in A if p.name != "hand_R"], I), **mesh.touching(A, V_, I)}; n += 1
            for (x, y), c in hit.items(): bad.setdefault(f"{a} to {b}", {})[x, y] = max(c, bad.get(f"{a} to {b}", {}).get((x, y), 0))
    note(f"S6 D, staff and right arm against the man and the vault, his wrist never bent by more than {wrist:.0f} degrees, {n} pictures on {len(WAYS)} ways between {len({q for w in WAYS for q in w})} gestures: " + ("; ".join(f"{k}: " + ", ".join(f"{x}/{y} {c}" for (x, y), c in list(h.items())[:5]) for k, h in bad.items()) or "0 touches"))
    m = 0; own = {}; still_ = lambda G, *names: [p for p in G if not p.name.startswith(names)]; pick = lambda G, *names: [p for p in G if p.name.startswith(names)]
    for i in range(25): G = gear.strongroom(3, 0, i / 24, 0); m += 1; [own.setdefault("door", {}).update({q: c}) for q, c in mesh.touching(pick(G, "door"), P + still_(G, "door", "hinge", "frame", "backplate", "hoard", *(("room",) if i == 0 else ())), I).items()]
    for i in range(13): G = gear.strongroom(3, i / 12, 0, i / 12); m += 1; [own.setdefault("drawers and arms", {}).update({q: c}) for q, c in {**mesh.touching(pick(G, "drawer"), P + pick(G, "door", "case", "arms", "hipframe", "ram"), I), **mesh.touching(pick(G, "arms"), P + pick(G, "growth", "lid", "seat", "room", "iron", "band"), I)}.items()]
    for i in range(13): G = gear.strongroom(i / 4); m += 1; [own.setdefault("gold", {}).update({q: c}) for q, c in mesh.touching(pick(G, "growth"), P + pick(G, "arms", "case", "lid"), I).items()]
    note(f"S6 D, the vault at work, {m} pictures of its door, drawers, arms and gold: " + ("; ".join(f"{k}: " + ", ".join(f"{x}/{y} {c}" for (x, y), c in list(h.items())[:6]) for k, h in own.items()) or "0 touches")); return bad, own


def stands(k, make, man, allowed, note):
    """Each as it stands: what of the machine cuts into the man, apart from what is meant to rest on him, the plate on his back and `allowed`."""
    K.reset(); names = {p.name for p in man()[0]}; K.reset(); P = make(); I = Still(); hit = mesh.touching([p for p in P if p.name not in names and not p.name.startswith(("backplate", *allowed))], [p for p in P if p.name in names], I); note(f"S6 {k}, standing: " + (", ".join(f"{x}/{y} {c}" for (x, y), c in list(hit.items())[:8]) or "0 touches")); return hit


if __name__ == "__main__":
    import make
    make.clay = four; sys.argv = ["make.py", "Guildmaster", "clay"]; make.main()                           # the lock, the folders and the notes are make.py's
