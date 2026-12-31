"""phase6.py: his movements (motion.py) looked at, measured, filmed and written for Unity.

    python phase6.py numbers      R2 to R7 on every picture of every clip, and what the kit does not test: the light model in the FBX
    python phase6.py sheet        the sheet: the run picture by picture, every movement, the two models at game zoom, the skeleton
    python phase6.py film         the video: every picture of every movement, from the front, from behind, and as small as in a match
    python phase6.py unity        FBX with all clips and the three sheets, into <work folder>/Guildmaster/unity
    python phase6.py arms <Clip>  R5: every picture of his arms and hands from four sides, into <work folder>/Guildmaster/arms_<Clip>.png

The kit's `make.py Guildmaster export` draws only four of his nine movements and takes an hour, so the pictures here come from film.py.
"""
import re, sys, time
from pathlib import Path
import cv2
import numpy as np
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent)]
import make
import bpy
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw
from kit import colour, export, measure, mesh, shapes, stage
from kit.colour import PLAYERS, srgb_dec
from kit.sheet import Cell, Sheet, Strip, font
import film, motion

WHAT = {"Idle": ("Idle", "He leans on his staff and breathes. His eyes go over the field."), "Trade": ("Second idle", "He takes coins from his belt, throws them up twice and puts them away."), "Run": ("Run", "7 metres a second, short steps, low under his load."),
        "Attack": ("Blow", "The staff is up already and lands within a fifth of a second."), "Throw": ("Coin throw, level 1", "A handful from his belt, out to his left with an open hand."), "Bounty": ("Bounty, level 3", "Somebody dies near him and it pays: his hand takes it out of the air."),
        "Restock": ("Restock, level 6", "His staff strikes the ground, the drawers run out, the blades rise."), "Seize": ("Seize, level 10", "The round door opens on his gold, the staff goes over those he means."), "Death": ("Death", "One knee gives way, his Treasury carries him to the ground.")}
NOWHERE = Matrix.Diagonal((0, 0, 0, 1))
OWN = {"backpad": "the pads that press the cloak to his back carry the vault", "hand_L/coin": "his hand is at the coins", "hand_L/string": "his hand is at the coins"}          # what meets on purpose


def shown(name, f, D):
    """The pose as the game shows it: coins only while they are in his palm, the gold behind the round door only while it is open. In Unity GuildmasterHero does this."""
    D = dict(D); a, b = motion.made(name).get("coins", (1, 0))
    if not a <= f <= b: D["palm"] = NOWHERE
    if name != "Seize" or not 14 < f < 68: D["hoard"] = NOWHERE
    return D


def between(A, B, u): return A if u <= 0 else B if u >= 1 else {b: (A[b].lerp(B[b], u) if A[b] != NOWHERE and B[b] != NOWHERE else (A if u < .5 else B)[b]) for b in A}
def under(BN, top): o = {top}; [o.add(n) for n, (p, _, _) in BN.items() if p in o]; return o


def layered(BN, D, L, k, top="clavicle_L"):
    """The left arm of pose L on the body of pose D, with weight k: what a masked layer does in Unity."""
    D = dict(D); mine = under(BN, top); D0 = dict(D)
    for n, (p, _, _) in BN.items():
        if n not in mine: continue
        if L[n] == NOWHERE or D0[n] == NOWHERE: D[n] = L[n] if k > .5 else D0[n]; continue
        own = lambda Q: Q[p].inverted() @ Q[n]; D[n] = D[p] @ own(D0).lerp(own(L), k)
    return D


# ------------------------------------------------------------------ measured
def together(h, note):
    """R3 on every picture, not on every third one. What meets on purpose is counted apart and named."""
    P = h.parts(); all_, bad_ = 0, 0; tests = [(A, B) for _, A, B in h.CLEAR]
    for n in motion.CLIPS:
        fr = motion.made(n)["frames"]; pics, named = {}, {}
        for i, D in enumerate(fr):
            for A, B in tests:
                for (a, b), k in mesh.touching([p for p in P if A(p)], [p for p in P if B(p)], D).items():
                    if a.startswith("coin") and b.startswith("hand"): a, b = b, a
                    why = next((w for q, w in OWN.items() if f"{a}/{b}".startswith(q)), None)
                    if why: named.setdefault(why, set()).add(i)
                    else: pics.setdefault(i, {}); key = f"{export.base(a)}/{export.base(b)}"; pics[i][key] = max(pics[i].get(key, 0), k)
        all_ += len(fr) - 1; bad_ += len(pics); who = {}
        for q in pics.values():
            for w, k in q.items(): c, m = who.get(w, (0, 0)); who[w] = (c + 1, max(m, k))
        note(f"R3 {n}: {len(pics)} of {len(fr) - 1} pictures" + (": " + ", ".join(f"{w} in {c}, {m} faces at most" for w, (c, m) in sorted(who.items(), key=lambda q: -q[1][0])[:7]) if who else "") + (". On purpose: " + ", ".join(f"{w}, {len(q)} pictures" for w, q in named.items()) if named else ""))
    note(f"R3 all together: {bad_} of {all_} pictures, {100 * bad_ / all_:.1f} %")


def turning(note):
    """R5 in numbers: the fastest turn of a joint against the part it hangs on, degrees from one picture to the next, and the biggest change of that speed. A hand that flips over shows here."""
    for n in motion.CLIPS:
        fr = motion.made(n)["frames"]; o = []
        for b, p in (("hand_L", "forearm_L"), ("forearm_L", "upperarm_L"), ("upperarm_L", "chest"), ("hand_R", "forearm_R"), ("forearm_R", "upperarm_R"), ("upperarm_R", "chest")):
            q = [(D[p].to_3x3().inverted() @ D[b].to_3x3()).to_quaternion() for D in fr]; w = [np.degrees(2 * np.arccos(min(abs(x.dot(y)), 1))) for x, y in zip(q, q[1:])]; j = [abs(x - y) for x, y in zip(w, w[1:])]; o.append((max(w), b, int(np.argmax(w)), max(j)))
        o.sort(reverse=True); note(f"R5 {n}: " + ", ".join(f"{b} {w:.0f} degrees at picture {i}, change {j:.0f}" for w, b, i, j in o[:3]))


def second(h, made):
    """R7 for both models, the worst corner in mm. Two things the kit's read_back does not do: it looks at the full model only, and it believes Blender's reader, which glues a
    bone to the tip of its parent wherever the two touch and then drops the bone's own shift. The cloak's lower bones have one, so they are set free first."""
    import addon_utils; bpy.ops.wm.read_factory_settings(use_empty=True); addon_utils.enable("io_scene_fbx"); bpy.ops.import_scene.fbx(filepath=str(made["path"]), use_anim=True, ignore_leaf_bones=False, automatic_bone_orientation=False); up = np.array(export.UP); rig = next(o for o in bpy.data.objects if o.type == "ARMATURE"); out = {}
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT"); [setattr(b, "use_connect", False) for b in rig.data.edit_bones]; bpy.ops.object.mode_set(mode="OBJECT")
    for tag, parts in (("full", h.parts()), ("light", export.light(h)[0])):
        ob = next(o for o in bpy.data.objects if o.name.endswith("_LOD0" if tag == "full" else "_LOD1")); worst = {}
        def world(): e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = e.data; co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); return (np.c_[co.reshape(-1, 3), np.ones(len(me.vertices))] @ np.array(e.matrix_world).T)[:, :3] @ up.T
        rig.data.pose_position = "REST"; bpy.context.view_layer.update(); worst["at rest"] = round(1000 * float(np.linalg.norm(world() - np.concatenate([np.array([tuple(v) for v in p.v]) for p in parts]) @ up.T, axis=1).max()), 3); rig.data.pose_position = "POSE"
        for n, c in made["clips"].items():
            act = next(a for a in bpy.data.actions if re.search(rf"\b{n}\b", a.name.replace("|", " "))); rig.animation_data.action = act
            if getattr(act, "slots", None) and rig.animation_data.action_slot is None: rig.animation_data.action_slot = act.slots[0]
            f0 = int(act.frame_range[0]); w = 0
            for i in range(0, len(c["frames"]), 5): bpy.context.scene.frame_set(f0 + i); bpy.context.view_layer.update(); T = np.concatenate([np.array([tuple(v) for v in mesh.posed(p, c["frames"][i])]) for p in parts]) @ up.T; w = max(w, float(np.linalg.norm(world() - T, axis=1).max()))
            worst[n] = round(w * 1000, 3)
        out[tag] = worst
    return out


def alike(h, F, note, D):
    """R6: the two models beside each other, as large as in a match, from eight sides."""
    A, B = F; o = []; bl = lambda x: cv2.GaussianBlur(srgb_dec(x / 255.).astype(np.float32), (0, 0), 1.2)
    for k in range(8):
        V = measure.true_view(24 + 45 * k, h.HEIGHT, 300); V = (V[0], V[1], (0, 0, V[2]), V[3], V[4]); a, b, c = (f.shot(D, V, 300, 300, at=(0, 0, z), dark=False) for f, z in ((A, 0), (B, 0), (A, -60))); m = (np.abs(a.astype(int) - c).sum(2) > 12) | (np.abs(b.astype(int) - c).sum(2) > 12); d = np.linalg.norm(measure.lab(bl(a)) - measure.lab(bl(b)), axis=2); o.append(100 * float((d[m] > 10).mean()))
    note(f"R6 full model {A.skin.tris} triangles, light model {B.skin.tris}. At the size of a match, from eight sides, " + ", ".join(f"{x:.1f}" for x in o) + f" % of his pixels differ after a blur of 1 pixel, {sum(o) / 8:.1f} % on average")


def unity(h, note=print):
    d = h.out / "unity"; colour.Colours(h).unity(d, h.name); got = export.fbx(h, d); note(f"files in {d}: {got['full']} and {got['light']} triangles, {got['bones']} bones, " + ", ".join(f"{n} {len(c['frames']) - 1}" for n, c in got["clips"].items())); return got


def numbers(h, to):
    note = make.Notes(to / "numbers/6_motion.txt", "Guildmaster, phase 6: Motion. python tools/blender/heroes/guildmaster/phase6.py numbers"); C = {n: motion.made(n) for n in motion.CLIPS}
    note("R1 clips, pictures at 30 a second: " + ", ".join(f"{n} {len(c['frames']) - 1}{' loop' if c['loop'] else ''}" for n, c in C.items()))
    note("R2 a foot that stands on the ground slides, mm:", measure.slides(h, C), "at every speed, because the clip is played as much faster or slower as he runs: 3.73 m of ground for each turn of the clip"); note("R4 gap between the last and the first picture, mm:", measure.closes(C)); together(h, note); turning(note)
    F = film.Film(h, h.out / "preview"), film.Film(h, h.out / "preview", lod=1); alike(h, F, note, shown("Idle", 0, C["Idle"]["frames"][0])); got = unity(h, note); odd = export.read_back(h, got)[1]; note("R7 nodes with a scale or a turn:", odd or "none"); [note(f"R7 the file read back, {t} model, worst corner in mm: " + ", ".join(f"{n} {x}" for n, x in w.items())) for t, w in second(h, got).items()]; note.save()


# ------------------------------------------------------------------ drawn
def label(a, *lines, at=(16, 12), size=22, fill="#ffffff"):
    im = Image.fromarray(a); d = ImageDraw.Draw(im); x, y = at
    for i, t in enumerate(lines): f = font("Bold" if i == 0 else "Medium", size if i == 0 else round(size * .74)); d.text((x + 1, y + 1), t, font=f, fill="#101010"); d.text((x, y), t, font=f, fill=fill); y += round(size * 1.35)
    return np.asarray(im)


def bones_over(h, F, D, view, w, hgt):
    """The skeleton on top of him."""
    cam = []; a = F.shot(D, view, w, hgt, more=lambda c, f: cam.append(c)); BN = h.bones(); im = Image.fromarray((a * .45 + 60).astype(np.uint8)); d = ImageDraw.Draw(im); at = lambda b, p: (lambda q: ((q[0] / q[3] * .5 + .5) * w, (.5 - q[1] / q[3] * .5) * hgt))(cam[0] @ np.array([*(D[b] @ Vector(p)), 1.]))
    for n, (p, s, e) in BN.items():
        if D[n] == NOWHERE or n == "root": continue
        c = "#ffd166" if n.startswith(("gold", "hoard", "vault", "door", "drawer", "arm0", "arm1", "arm2", "staff")) else "#63b3ff" if n.startswith("cloak") else "#ff9d5c" if n.startswith("coin") else "#ffffff"; q, r = at(n, s), at(n, e); d.line([q, r], fill="#202020", width=6); d.line([q, r], fill=c, width=3); d.ellipse((q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5), fill=c, outline="#202020")
    return np.asarray(im)


SIDE = {"Run": (62, 9, (0, .05, 1.50), 8.8, 25), "Death": (52, 14, (0, -.55, 1.15), 9.4, 25)}                      # turn, pitch, the point it looks at, distance, lens
PICK = {"Idle": (0, 18, 36, 56, 74, 90, 104, 112), "Trade": (11, 24, 40, 49, 66, 74, 97, 113), "Attack": (0, 2, 4, 5, 6, 8, 13, 24), "Throw": (0, 3, 7, 9, 11, 14, 19, 27), "Bounty": (0, 4, 8, 11, 13, 16, 20, 24), "Restock": (0, 7, 11, 13, 17, 22, 36, 44), "Seize": (8, 19, 26, 32, 43, 54, 63, 76), "Death": (4, 11, 18, 24, 28, 32, 37, 72)}
BACK = {"Restock": (232, 14, (0, .15, 1.55), 8.6, 24), "Seize": (205, 14, (0, .15, 1.62), 8.8, 25)}


def sheet(h, to):
    F = film.Film(h, h.out / "preview"); G = film.Film(h, h.out / "preview", lod=1); C = {n: motion.made(n) for n in motion.CLIPS}; S = Sheet("The Guildmaster, phase 6: movement", "The same model, skeleton and clips as in the Unity project. Thirty pictures a second."); W, H = 560, 620
    def one(n, i, v, w=W, hgt=H): c = C[n]; return F.shot(shown(n, i, c["frames"][i]), v, w, hgt, time=i / 30, run=(0, -c.get("speed", 0) * i / 30))
    S.row(790, [Strip("The run, picture by picture: 16 pictures, two steps, 3.73 metres", [(one("Run", i, SIDE["Run"]), f"{i}") for i in range(16)], 8, "The tiles are 50 cm wide. A foot that stands stays on its tile.")])
    for n in ("Attack", "Death"): S.row(440, [Strip(f"{WHAT[n][0]}, {(len(C[n]['frames']) - 1) / 30:.1f} s", [(one(n, i, SIDE.get(n, (30, 10, (0, -.1, 1.5), 8.6, 25))), f"{i / 30:.2f} s") for i in PICK[n]], 8, WHAT[n][1])])
    for n in ("Throw", "Bounty", "Restock", "Seize", "Idle", "Trade"):
        S.row(440, [Strip(f"{WHAT[n][0]}, {(len(C[n]['frames']) - 1) / 30:.1f} s", [(one(n, i, (30, 10, (0, -.1, 1.55), 8.6, 25) if n in BACK else (22, 8, (.05, -.1, 1.62), 5.6, 24)), f"{i / 30:.2f} s") for i in PICK[n]], 8, WHAT[n][1])])
        if n in BACK: S.row(440, [Strip("The same from behind", [(one(n, i, BACK[n]), f"{i / 30:.2f} s") for i in PICK[n]], 8, "")])
    D = shown("Idle", 0, C["Idle"]["frames"][0]); near = (24, 20, (0, .1, 1.62), 8.2, 25); V = measure.true_view(24, h.HEIGHT, 230); V = (V[0], V[1], (0, .1, V[2]), V[3], V[4]); big = lambda a: np.asarray(Image.fromarray(a).resize((a.shape[1] * 3, a.shape[0] * 3), Image.NEAREST))
    S.row(780, [Cell(f"Full model, {F.skin.tris:,} triangles", pic=F.shot(D, near, 600, 720)), Cell(f"Light model, {G.skin.tris:,} triangles", pic=G.shot(D, near, 600, 720)), Cell("Full, as in a match, 3 times", pic=big(F.shot(D, V, 230, 270))), Cell("Light, as in a match, 3 times", pic=big(G.shot(D, V, 230, 270)))])
    k = C["Seize"]["frames"][36]; S.row(860, [Cell("The skeleton: 60 bones", "White: he. Gold: staff, vault. Blue: cloak. Orange: coins.", pic=bones_over(h, F, shown("Idle", 0, C["Idle"]["frames"][0]), (24, 12, (0, .1, 1.6), 8.4, 25), 800, 740)), Cell("The same at work, in Seize", "", pic=bones_over(h, F, shown("Seize", 36, k), (24, 12, (0, .0, 1.6), 8.8, 25), 800, 740)), Cell("From behind, the round door open", "", pic=bones_over(h, F, shown("Seize", 36, k), (205, 14, (0, .15, 1.62), 8.8, 25), 800, 740))]); S.save(to / "sheets/6_motion.jpg")


def takes(h):
    """The film, picture by picture: (heading, line below it, pose, how far the ground has gone by, clock)."""
    BN = h.bones(); C = {n: motion.made(n) for n in motion.CLIPS}; at = lambda n, f: shown(n, min(max(round(f), 0), len(C[n]["frames"]) - 1), pose(n, f)); now = [0.]
    def pose(n, f): fr = C[n]["frames"]; f = min(max(f, 0), len(fr) - 1); i = int(f); return fr[i] if f - i < 1e-6 else between(fr[i], fr[i + 1], f - i)
    def give(n, D, gone=0., line=None, head=None): now[0] += 1 / 30; return (head or WHAT[n][0], line or WHAT[n][1], D, gone, now[0])
    for f in range(120): yield give("Idle", at("Idle", f))
    for f in range(135): yield give("Trade", at("Trade", f))
    gone = 0.; f = 0.
    for speed, k in ((7, 96), (3.5, 64), (10, 64)):
        for _ in range(k): yield give("Run", at("Run", f), gone, None if speed == 7 else "Slowed to half: the same steps, half as fast." if speed < 7 else "Hasted to 10 metres a second."); f = (f + speed / 7) % 16; gone += speed / 30
    last = at("Attack", 24)
    for r in range(3):
        for f in range(30): D = at("Attack", f); D = between(last, D, f / 4) if r and f < 4 else D; yield give("Attack", D)
    for f in range(12): yield give("Attack", between(last, at("Idle", 0), (f + 1) / 12))
    for f in range(44): yield give("Throw", at("Throw", f))
    gone = 0.
    for f in range(64): k = min(max((f - 12) / 3, 0), 1) * min(max((49 - f) / 5, 0), 1); D = at("Run", f % 16); L = at("Throw", f - 12); yield give("Throw", layered(BN, D, L, k), gone, "While he runs, the left arm throws and the rest of him runs on."); gone += 7 / 30
    for f in range(40): yield give("Bounty", at("Bounty", f))
    for f in range(66): yield give("Restock", at("Restock", f))
    for f in range(100): yield give("Seize", at("Seize", f))
    for f in range(110): yield give("Death", at("Death", f - 6))


def filmed(h, to):
    F = film.Film(h, h.out / "preview"); V = measure.true_view(24, h.HEIGHT, 280); V = (V[0], V[1], (0, .1, V[2]), V[3], V[4]); t0 = time.time()
    def pictures():
        for i, (head, line, D, gone, clock) in enumerate(takes(h)):
            down = head == "Death"; k = dict(time=clock, run=(0, -gone)); a = F.shot(D, (24, 10, (0, -.5 if down else -.05, 1.32 if down else 1.52), 9.6 if down else 8.6, 24), 800, 900, **k); b = F.shot(D, (212, 13, (0, -.45 if down else .1, 1.32 if down else 1.52), 9.6 if down else 8.6, 24), 800, 900, **k); c = F.shot(D, V, 280, 300, **k)
            o = np.concatenate([a, b], 1); o[:, 799:801] = 40; o[900 - 316:, 1600 - 296:] = 40; o[900 - 300 - 8:900 - 8, 1600 - 280 - 8:1600 - 8] = c; o = label(o, "Size in a match", at=(1600 - 278, 900 - 302), size=17); top = label(np.full((64, 1600, 3), 36, np.uint8), head, at=(26, 12), size=34); yield np.concatenate([label(top, line, at=(520, 19), size=25, fill="#c9c9c4"), o])
            if i % 150 == 0: print(i, f"{time.time() - t0:.0f} s", flush=True)
    path = to / "sheets/6_motion.mp4"; path.parent.mkdir(parents=True, exist_ok=True); film.save(path, pictures(), 30, 24); print(path, f"{path.stat().st_size / 1e6:.1f} MB, {time.time() - t0:.0f} s")


def arms(h, n, step=1):
    F = film.Film(h, h.out / "preview"); fr = motion.made(n)["frames"]; v = motion.made(n).get("speed", 0); rows = []
    for az in (10, 100, 190, 280):
        r = [label(F.shot(shown(n, i, fr[i]), (az, 14, (0, -.2, 1.55), 4.8, 22), 236, 236, run=(0, -v * i / 30)), str(i), at=(6, 4), size=14) for i in range(0, len(fr), step)]; r += [np.zeros_like(r[0])] * (-len(r) % 8); rows += [np.concatenate(r[k:k + 8], 1) for k in range(0, len(r), 8)]
    p = h.out / f"arms_{n}.png"; Image.fromarray(np.concatenate(rows)).save(p); print(p)


def main():
    g = make.hero_gate.require("Guildmaster", 6); h = make.load("Guildmaster"); to = g.dir if g.current.n == 6 and g.current.status == "open" else h.out / "again"; what = sys.argv[1:]          # what he has approved stays as he saw it
    if what[:1] == ["arms"]: return arms(h, what[1], int(what[2]) if len(what) > 2 else 1)
    if what[:1] == ["unity"]: return unity(h)
    for n, f in (("numbers", numbers), ("sheet", sheet), ("film", filmed)):
        if not what or n in what: f(h, to)


if __name__ == "__main__": main()
