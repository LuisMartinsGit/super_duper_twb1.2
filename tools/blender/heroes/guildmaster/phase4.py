"""phase4.py: draws phase 4 of the Guildmaster: the kit's sheet of the finished model, and a second one with every repair beside the model of phase 3.

    python tools/blender/heroes/guildmaster/phase4.py            both sheets and all numbers
    python tools/blender/heroes/guildmaster/phase4.py work       only the second sheet, from the paint that is there
    python tools/blender/heroes/guildmaster/phase4.py numbers    only what the kit does not measure

    sheets/4_model.jpg      what `make.py Guildmaster model` draws, unchanged
    sheets/4_work.jpg       eight pairs, phase 3 and now: six repairs close up, and him as the player sees him, every pixel four times as large
    numbers/4_more.txt      M1 on average, what the game would leave out of him, the colour checks of phase 3 once more, how much of the approved outline is left
    numbers/4_before.jpg    the same eight views of the model of phase 3. This script drew them (`phase4.py before <file>`) with the files of that phase
                            before anything was changed; the sheet cuts them out of this picture

Nothing here changes the kit. The same lock stands before it: it draws only while phase 4 is open.
"""
import gc, json, math, sys, time
from pathlib import Path
sys.path[:0] = [str(p) for p in (Path(__file__).resolve().parent, Path(__file__).resolve().parents[1]) if str(p) not in sys.path]
import bpy, bmesh, cv2, make
import numpy as np
from kit import measure, mesh, stage
from kit.colour import PLAYERS, Colours, srgb_enc
from kit.hero import load
from kit.look import GREY, Shot, studio
from kit.sheet import Cell, Sheet, font
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image, ImageDraw

Hero = type(load("Guildmaster"))
W, H, OWN = 660, 600, PLAYERS[0]
PAIRS = [("What carries the vault", "It hung in the air. Now a strut on a bolt, leather at his back, two straps.", "hero", (-104, 14, (-.32, .10, 1.52), 4.0, 19)),
         ("The gold", "Struck like coins, a beaded edge. No corner breaks out of its neighbour.", "hero", (-35, 20, (.02, .42, 2.60), 4.8, 18)),
         ("The wreath", "Paper tabs have become laurel. His linen collar has a clean edge.", "hero", (-20, 13, (.0, -.06, 1.96), 2.3, 16)),
         ("Fur, folds and linen", "The fur ran out in cut boards, the linen under the cube looked like wood.", "hero", (0, 8, (.02, -.2, 1.62), 2.5, 17)),
         ("The weapons he hands out", "Flat plates have become blades, bright where they are ground.", "hero", (72, 10, (.55, .42, 2.86), 3.4, 18)),
         ("Seize: the inside of the round door", "It was bare. Six bars lock it, a gear draws them.", "seize", (200, 24, (-.30, .90, 1.62), 4.6, 20))]
FAR = [("As the player sees him, from the front", 24), ("The same, turned away", 204)]
ZOOM = 4                                                      # his pixels in the last pictures, four times as large


def pictures(h, C):
    """All views of the second sheet, W by H pixels each: the PAIRS, then FAR on grass, where one pixel of a 1080p screen covers ZOOM by ZOOM."""
    o, S, last = [], None, None; eight = lambda q: (np.clip(srgb_enc(q), 0, 1) * 255 + .5).astype(np.uint8)
    for _, _, pose, v in PAIRS:
        if pose != last: S = None; gc.collect(); S = Shot(h, pose, samples=20); S.wear(C, OWN[1]); last = pose                                                    # the kit keeps every sheet a scene has worn
        o.append(eight(S.take(v, W, H, 20, studio(W, H, 34, 66))))
    S = None; gc.collect(); S = Shot(h, "hero", ground="grass", floor=24, samples=20); S.wear(C, OWN[1]); n = W // ZOOM; k = (n - H // ZOOM) // 2
    for _, turn in FAR: o.append(np.kron(eight(S.take(measure.true_view(turn, h.HEIGHT, n), n, n, 24))[k:k + H // ZOOM], np.ones((ZOOM, ZOOM, 1), np.uint8)))
    return o


def before(path):
    """The eight views in one picture, two rows of four."""
    h = Hero(); q = pictures(h, Colours(h)); a = np.concatenate([np.concatenate(q[i:i + 4], 1) for i in (0, 4)]); cv2.imwrite(str(path), a[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 94]); print(path, a.shape[1::-1])


def work(h, C, to, home):
    old = Image.open(home / "numbers/4_before.jpg").convert("RGB"); new = pictures(h, C); F = font("Bold", 30); cells = []
    for i, (t, s) in enumerate([p[:2] for p in PAIRS] + [(t, "The game's camera, each pixel of a 1080p screen four times as large.") for t, _ in FAR]):
        im = Image.new("RGB", (2 * W + 14, H), "#dededb"); im.paste(old.crop((i % 4 * W, i // 4 * H, (i % 4 + 1) * W, (i // 4 + 1) * H)), (0, 0)); im.paste(Image.fromarray(new[i]), (W + 14, 0)); d = ImageDraw.Draw(im)
        for x, w in ((0, "Phase 3"), (W + 14, "Now")): l = d.textlength(w, font=F); d.rounded_rectangle((x + 16, H - 62, x + 48 + l, H - 16), 23, fill="#17171a" if x == 0 else "#8a5f14"); d.text((x + 32, H - 57), w, font=F, fill="#ffffff")
        cells.append(Cell(t, s, pic=im, fit=True))
    S = Sheet("The Guildmaster, phase 4: before and after", "The same camera, the same light. Blue is player 1.")
    for i in range(0, len(cells), 2): S.row(646, cells[i:i + 2])
    S.save(to / "sheets/4_work.jpg")


def inside_out(h, note, w=380):
    """The game draws only the outside of a face, a picture made here both sides. How much of him, seen from the game's camera and from eye level, would be left
    out because the export takes the inside of a shell for its outside, or because he is open there."""
    P = h.parts(); BN = h.bones(); bad, all_, who = 0, 0, {}; sign = []
    for p in P:                                               # which side of every face is out is settled in the rest pose, as kit/export.py does it
        me = bpy.data.meshes.new("t"); me.from_pydata([tuple(v) for v in p.v], [], p.f); me.update(); a = [f.normal.copy() for f in me.polygons]; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.update(); sign += [1 if x.dot(f.normal) > 0 else -1 for x, f in zip(a, me.polygons)]; bpy.data.meshes.remove(me)
    for pose in ("hero", "coin throw", "seize", "run"):
        D = h.pose(BN, pose); V, F, O = [], [], []
        for p in P: b = len(V); V += mesh.posed(p, D); F += [[b + i for i in f] for f in p.f]; O += [p.name] * len(p.f)
        me = bpy.data.meshes.new("t"); me.from_pydata([tuple(v) for v in V], [], F); me.update(); N = [f.normal * k for f, k in zip(me.polygons, sign)]; T = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(f.vertices) for f in me.polygons]); bpy.data.meshes.remove(me)
        for turn in range(0, 360, 45):
            for pitch in (stage.GAME["pitch"], 10):
                a, e = math.radians(turn), math.radians(pitch); back = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); r = back.cross(Vector((0, 0, 1))).normalized() * -1; u = back.cross(r); m = Vector((0, .1, h.HEIGHT * .5)); k = h.HEIGHT * 1.25 / w
                for y in range(w):
                    for x in range(w):
                        q = T.ray_cast(m + back * 9 + r * (x - w / 2) * k + u * (y - w / 2) * k, -back)
                        if q[0] is None: continue
                        all_ += 1
                        if N[q[2]].dot(back) < 0: bad += 1; n = O[q[2]]; who[n] = who.get(n, 0) + 1
    note(f"what the game would leave out, because it draws only the outside of a face: {100 * bad / all_:.2f} % of him, in 4 poses, from 8 sides, from the game's camera and from eye level" + (": " + ", ".join(f"{n} {k}" for n, k in sorted(who.items(), key=lambda q: -q[1])[:8]) if who else ""))


def through(h, note, rays=120):
    """M3 for clothes. The kit counts corners of a lower layer that lie outside the nearest face of the upper one, and with them everything that comes out beside
    its edge: a sleeve below the hem, the cloak between two tufts of fur. Here only what truly stands on the upper layer counts, and only if somebody can see it."""
    P = h.parts(); BN = h.bones(); D_ = [Vector((math.cos(i * 2.4) * math.sqrt(1 - z * z), math.sin(i * 2.4) * math.sqrt(1 - z * z), z)) for i in range(rays) for z in [1 - 1.2 * (i + .5) / rays]]; o = {}
    for pose in h.POSES:
        D = h.pose(BN, pose); W = {p.name: [Vector(v) for v in mesh.posed(p, D)] for p in P}; V, F = [], []
        for p in P: b = len(V); V += W[p.name]; F += [[b + i for i in f] for f in p.f]
        A = BVHTree.FromPolygons(V, F)
        for low, up in h.LAYERS:
            for c in (p for p in P if p.name.startswith(up)):
                me = bpy.data.meshes.new("t"); me.from_pydata([tuple(v) for v in W[c.name]], [], c.f); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.update(); N = [f.normal.copy() for f in me.polygons][:c.hem]; bpy.data.meshes.remove(me); T = BVHTree.FromPolygons(W[c.name], c.f[:c.hem])
                for p in (p for p in P if p.name.startswith(low) and p is not c):
                    for v in W[p.name]:
                        at, _, i, d = T.find_nearest(v, .05)
                        if at is None or d < .004 or (v - at).normalized().dot(N[i]) < .7 or T.ray_cast(v + N[i] * .002, -N[i], .06)[0] is None: continue
                        if sum(A.ray_cast(v + q * .004, q)[0] is None for q in D_) > rays * .05: k = (pose, f"{p.name} through {c.name}"); o[k] = o.get(k, 0) + 1
    note(f"M3 for clothes, corners that truly stand on the layer above them and can be seen, {len(h.LAYERS)} pairs of layers in {len(h.POSES)} poses: " + ("; ".join(f"{p}: {w} {n}" for (p, w), n in o.items()) or "none"))


def more(h, C, note):
    D, _ = measure.detail(h, C); best = lambda n: max((D[v][n] for v in D if n in D[v]), key=lambda q: q[0])[1]; a, b = [best(n) for n in h.FOCAL], [best(n) for n in h.QUIET]
    note(f"M1 on average, every zone in the view where more of it shows: {sum(a) / len(a):.0f} % where the eye should go ({', '.join(f'{n} {q}' for n, q in zip(h.FOCAL, a))}), {sum(b) / len(b):.0f} % where it should rest ({', '.join(f'{n} {q}' for n, q in zip(h.QUIET, b))})")
    P = h.parts(); f = h.out / "unseen_0.json"
    if f.exists(): q = json.loads(f.read_text()); note(f"{q['cut']} triangles that nobody can ever see, in no pose and from no side, are cut away; {mesh.tris(P)} are left")
    for g, t in enumerate((1, 3, 6, 10)): D = h.pose(h.bones(), "hero", g); top = max(v.z for p in P if p.name.startswith("gold_") for v in mesh.posed(p, D)); note(f"highest gold at level {t}: {top:.2f} m, {top * stage.pixels_per_metre():.0f} pixels tall in a match")


def colours(h, C, note):
    """The checks of phase 3 that new paint could break: C4, C5, C6 and C7."""
    S = Shot(h, samples=16); S.wear(C, OWN[1]); sh = measure.shares(S, C); pics = {"front": {}, "back": {}}
    for n, hx in PLAYERS:
        S.wear(C, hx, True)
        for v in pics: pics[v][n] = S.take(v, 300, 284, 8, GREY)
    pr = {v: measure.pairs(pics[v])[0] for v in pics}; fo = min(((a - b, n) for n, (a, b) in measure.focal(h, C).items()))
    note("the colour checks of phase 3 once more: " + "; ".join(f"{v}: " + ", ".join(f"{k} {x} %" for k, x in sh[v].items()) for v in ("front", "back")) + f"; closest players, front: {pr['front'][0][1]}/{pr['front'][0][2]} {pr['front'][0][0]}, behind: {pr['back'][0][1]}/{pr['back'][0][2]} {pr['back'][0][0]}; the gold leads by {fo[0]} steps or more ({fo[1]})")


def main():
    if "before" in sys.argv: return before(sys.argv[-1])
    t = time.time(); only = next((a for a in sys.argv[1:] if a in ("work", "numbers")), None); g = make.hero_gate.require("Guildmaster", 4); h = Hero()
    if not only: sys.argv = ["make.py", "Guildmaster", "model"]; make.main()
    to = g.dir if g.current.n == 4 and g.current.status == "open" else h.out / "again"; C = Colours(h)
    if only != "numbers": work(h, C, to, g.dir)
    if only != "work":
        note = make.Notes(to / "numbers/4_more.txt", "Guildmaster, phase 4: what the kit does not measure. python tools/blender/heroes/guildmaster/phase4.py"); more(h, C, note); through(h, note); inside_out(h, note); colours(h, C, note)
        import phase2; sys.modules["lines"].AETHER = True; phase2.outline(h, note); note.save()          # last: it builds phase 1's vault, and with it another list of charts
    print(f"{time.time() - t:.0f} s")


if __name__ == "__main__": main()
