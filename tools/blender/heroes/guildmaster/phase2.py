"""phase2.py: draws phase 2 of the Guildmaster: the kit's sheet of light and dark, and a second one of him at work, in the same paint.

    python tools/blender/heroes/guildmaster/phase2.py            about 11 minutes on two cores
    python tools/blender/heroes/guildmaster/phase2.py work       only the second sheet and its numbers, from the paint that is there
    python tools/blender/heroes/guildmaster/phase2.py numbers    only its numbers, half a minute

    sheets/2_values.jpg     what `make.py Guildmaster values` draws, unchanged
    sheets/2_work.jpg       the coin throw, Restock, Seize, the blow, the run, and the four steps of the gold
    numbers/2_poses.txt     what cuts into what in every pose he has to hold, what the model costs, V2 for both vaults, and how much of the outline of phase 1
                            is left

Nothing here changes the kit. The same lock stands before it: it draws only while phase 2 is open.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(p) for p in (Path(__file__).resolve().parent, Path(__file__).resolve().parents[1]) if str(p) not in sys.path]
import cv2, make
import numpy as np
from kit import measure, mesh, paint, shapes, stage
from kit.hero import load
from kit.look import Grey
from kit.sheet import Cell, Sheet, Strip, window
from mathutils import Matrix, Vector

Hero = type(load("Guildmaster")); model = sys.modules["model"]      # his own files are found once the kit has loaded him
sys.modules["lines"].AETHER = False                           # the lines of light that came in phase 3 are not on the sheets of phase 2
SAY = "Rough poses, to test that nothing gets in the way. Movement comes in phase 6."
LEVELS = ((0, "Level 1: coin throw"), (1, "Level 3: Bounty"), (2, "Level 6: Restock"), (3, "Level 10: Seize"))


class Throwing(Hero):
    """He with the coins in the air, 1.4 times as large as on his belt so that the sheet shows them. They are drawn for the picture only: in the game they
    are an effect of their own, not a part of him."""
    def pose(s, BN, name="hero", grown=3): return {**super().pose(BN, name, grown), "air": Matrix()}

    def parts(s):
        P = super().parts(); c = next(p for p in P if p.name == "palmcoin_0"); q = [Vector(c.v[i]) for i in c.f[0]]; m = sum(q, Vector()) / len(q); z = (q[1] - q[0]).cross(q[2] - q[0]).normalized(); x = (q[0] - m).normalized(); own = Matrix((x, z.cross(x), z)).transposed().to_4x4(); own.translation = m
        D = model.pose("coin throw"); start = D["palm"] @ (Vector(model.bones_()["palm"][1]) * model.DRAWN); way = Vector((.80, -.60, 0)); side = Vector((.60, .80, 0)); rs = np.random.default_rng(4); big = Matrix.Scale(1.4, 4)
        def put(i, p, turn): P.append(c.copy(f"palmcoin_air{i}", "air", Matrix.Translation(p) @ turn @ big @ own.inverted()))
        for i in range(14): t = .04 + .068 * i; put(i, start + way * 2.0 * t + side * rs.normal(0, .03 + .08 * t) + Vector((0, 0, .95 * t - (.95 + start.z - .02) * t * t + rs.normal(0, .03))), Matrix.Rotation(rs.uniform(0, 6), 4, Vector(rs.normal(0, 1, 3)).normalized()))
        for i in range(9): put(20 + i, start + way * (2.0 + rs.normal(0, .13)) + side * rs.normal(0, .15) - Vector((0, 0, start.z - .006)), Matrix.Rotation(rs.uniform(0, 6), 4, "Z"))
        return P


def work(h, note, to):
    """The second sheet. Every picture wears the paint of the first."""
    d = h.out / "work"; k = h.HEIGHT / 3.9; cells = []; samples = 30
    def shot(name, hero, pose, view, w, hh, **kw):
        G = Grey(hero, pose, samples=samples, **kw); az, pi, x, y, z, di, fo = view; stage.no_lights(); a0 = az - 24; stage.sun(2.9, a0 - 58, 58, 8); stage.sun(1.0, a0 + 130, 35, 8); stage.aim(G.cam, (x, y, z), az, pi, di, fo); stage.shoot(d / f"{name}.png", w, hh); return str(d / f"{name}.png")
    T = Throwing(); a = shot("throw_side", T, "coin throw", (4, 11, .66, -.30, 1.52, 11.6, 25.5), 1900, 1500); b = shot("throw_game", T, "coin throw", (24, stage.GAME["pitch"], .52, -.46, 1.02, 16.4, 19.5), 1500, 1500)
    S = Sheet("The Guildmaster, phase 2: at work", SAY); S.row(1080, [Cell("Coin throw, his new skill for level 1", "The left hand leaves the belt and scatters the coins. Where they land, enemies have to go.", pic=a, crop=window([a], .03), fit=True, soft=True, wide=1.25), Cell("The same from the game's camera", "", pic=b, crop=window([b], .03), fit=True, soft=True)])
    four = [("restock", "Restock: drawers open, arms rise", (216, 20)), ("seize", "Seize: the vault opens", (206, 20)), ("strike", "He strikes with the staff", (-48, 14)), ("run", "He runs", (-62, 14))]; pics = [shot(p, h, p, (*v, -.05, .08, 1.62, 9.6, 24), 1000, 1150) for p, _, v in four]
    S.row(860, [Strip("What else he does", [(q, t[1], "") for q, t in zip(pics, four)], 4, "", crop=window(pics, .04), fit=True, soft=True)])
    pics = [shot(f"grow{g}", h, "hero", (24, stage.GAME["pitch"], -.05, .10, 1.36, 16.4, 13.2), 900, 1000, grown=g) for g, _ in LEVELS]
    S.row(800, [Strip("The gold grows with him", [(q, t, "") for q, (_, t) in zip(pics, LEVELS)], 4, "The game's camera. At level 1 one cube has to hold the eye.", crop=window(pics, .05), fit=True, soft=True)]); S.save(to / "sheets/2_work.jpg")


def poses(h, note):
    """What the picture cannot prove."""
    P = h.parts(); note(f"{mesh.tris(P)} triangles, {len(P)} parts, {len(h.bones())} bones, {len({c for p in P for c in p.ch})} charts"); hit = measure.touches(h, h.POSES); note(f"parts through parts in {len(h.POSES)} poses ({', '.join(h.POSES)}), {len(h.CLEAR)} pairs of groups each: " + ("; ".join(f"{p}, {w}: " + ", ".join(f"{a}/{b} {n}" for (a, b), n in list(q.items())[:5]) for (p, w), q in hit.items()) or "0 touches"))
    by = {}; [by.setdefault(w, []).append((n, p)) for (p, w), n in measure.pokes(h, h.POSES).items()]; note("cloth on cloth, corners of the lower layer that stand out through the upper one, the worst pose: " + ("; ".join(f"{w} {max(q)[0]} ({max(q)[1]})" for w, q in by.items()) or "none"))
    one = Hero(); one.ZONES = [("first", ("gold_0",)), ("staff's head", ("staff_cube",)), ("wheel", ("doorwheel", "doorhub", "doorspoke")), ("coins", ("coin_",)), *h.ZONES]; z = measure.zones(one); dark = measure.zones(h)["vault"][0]; note(f"V2 at level 1, where one cube stands alone: {z['first'][0]:.0f} against a vault of {dark:.0f}, {z['first'][0] - dark:.0f} steps"); note("the lesser lights: " + ", ".join(f"{n} {z[n][0]:.0f}" for n in ("staff's head", "wheel", "coins")) + ", the wheel is the one on the round door")
    for g, t in LEVELS: D = h.pose(h.bones(), "hero", g); top = max(v.z for p in P if p.name.startswith("gold_") for v in mesh.posed(p, D)); note(f"highest gold at {t.split(':')[0].lower()}: {top:.2f} m, {top * stage.pixels_per_metre():.0f} pixels tall in a match")


def vaults(note):
    """Question 1 in numbers: V2 for both vaults, and for each without the gold behind the shut door, which the kit counts as part of the vault. My pick comes
    last, so that he wears it afterwards."""
    for name, _, other in Hero.VALUE_CHOICE[::-1]:
        q = Hero(); [setattr(q, k, v) for k, v in other.items()]; paint.paint(q); z = measure.zones(q); q.ZONES = [("inside", ("hoard",)), *Hero.ZONES]; y = measure.zones(q); g, a, b = z["gold"][0], z["vault"][0], y["vault"][0]
        note(f"V2 for the vault of {name[3:].lower()}: gold {g:.1f} against {a:.1f}, {g - a:.0f} steps; without the gold behind its door {b:.1f}, {g - b:.0f} steps")


def outline(h, note):
    """Is he still the shape the developer approved? Check S2 of phase 1 once more, with make.py's camera and its eight turns, and how much of that outline he kept.
    It builds phase 1's vault again and with it a new list of charts, so nothing may be painted after this."""
    az, pi, tz, di, fo = stage.views(h.HEIGHT)["straight"]; d = h.out / "work"; P = h.parts(); BN = h.bones()
    def covers(parts, D, tag):
        stage.reset(); stage.setup(12, denoise=False); mesh.build(parts, D, {"i": stage.flat("ink", (.012, .012, .014))}, lambda p: "i"); c = stage.camera(); o = []
        for j in range(8): f = d / f"{tag}{j}.png"; stage.aim(c, (0, 0, tz), -45 * j, pi, di, fo); stage.shoot(f, 480, 480); o.append(cv2.imread(str(f), -1)[..., 3] > 127)
        return o
    new = {}
    for t, pose, g in (("standing", "hero", 3), ("standing at level 1", "hero", 0), ("throwing coins", "coin throw", 3)):
        new[t] = covers(P, h.pose(BN, pose, g), "ink_" + t.replace(" ", "_")); r = measure.turning(new[t]); note(f"S2 of phase 1 once more, {t}: the outline changes by {r['back']:.0%} when he turns his back (worst side {r['back_worst']:.0%}), with 45 degrees by {r['step']:.0%} (worst {r['step_worst']:.0%})")
    shapes.reset(); V = sys.modules["hero_guildmaster"].vault(); old = covers(V, {b: Matrix() for p in V for b in ([p.bone] if p.weights is None else {q for w in p.weights for q in w})}, "ink_approved")
    same = [(a & b).sum() / (a | b).sum() for a, b in zip(old, new["standing"])]; note(f"outline in common with the vault approved in phase 1, eight facings: {', '.join(f'{x:.0%}' for x in same)}; least {min(same):.0%}")


def main():
    only = next((a for a in sys.argv[1:] if a in ("work", "numbers")), None)
    if not only: sys.argv = ["make.py", "Guildmaster", "values"]; make.main()
    g = make.hero_gate.require("Guildmaster", 2); to = g.dir if g.current.n == 2 and g.current.status == "open" else Hero().out / "again"; h = Hero(); note = make.Notes(to / "numbers/2_poses.txt", "Guildmaster, phase 2: the poses. python tools/blender/heroes/guildmaster/phase2.py")
    if only != "numbers": work(h, note, to)
    poses(h, note); vaults(note); outline(h, note); note.save()


if __name__ == "__main__": main()
