"""phase3.py: draws phase 3 of the Guildmaster: the kit's sheet of colour, and a second one with the coin throw at its real length and him at work in colour.

    python tools/blender/heroes/guildmaster/phase3.py            both sheets and all numbers
    python tools/blender/heroes/guildmaster/phase3.py work       only the second sheet and its numbers, from the paint that is there
    python tools/blender/heroes/guildmaster/phase3.py numbers    only its numbers

    sheets/3_colour.jpg     what `make.py Guildmaster colour` draws, unchanged
    sheets/3_work.jpg       the coin throw over REACH metres in the game's picture, four states in colour, and the two players who are hardest to tell apart
    numbers/3_more.txt      the three ways to spread the player's colour, what the lines of light changed in the painting of phase 2, the cyan beside the Ledger's

Nothing here changes the kit. The same lock stands before it: it draws only while phase 3 is open.
"""
import gc, math, sys, time
from pathlib import Path
sys.path[:0] = [str(p) for p in (Path(__file__).resolve().parent, Path(__file__).resolve().parents[1]) if str(p) not in sys.path]
import bpy, cv2, make
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from kit import bake, measure, paint, stage
from kit.colour import PLAYERS, Colours, hexlin, lin2lab, srgb_dec, srgb_enc, swatch
from kit.hero import load
from kit.look import GREY, Shot, write
from kit.sheet import Cell, Sheet, font
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw

Hero = type(load("Guildmaster")); model, lines = sys.modules["model"], sys.modules["lines"]      # his own files are found once the kit has loaded him
REACH = 12.0                                                  # metres from his hand to where the coins land: "range: 12" of the Litharch's Cleanse and of all eight sect wards
WAY = Vector((.80, -.60, 0))                                  # where he throws, seen from him: forward and to his left
RUNES = (.201, .776, .852)                                    # _NeonColor in Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/Art/LedgerRunes.mat, read on 2026-12-30
OWN, FOE = PLAYERS[0], PLAYERS[1]


class Throwing(Hero):
    """He with the coins in the air, drawn `big` times too large so that one sees them. They are there for the picture only: in the game they are an effect."""
    big, many = 3.0, 24
    def pose(s, BN, name="hero", grown=3): return {**super().pose(BN, name, grown), "air": Matrix()}

    def start(s): return model.pose("coin throw")["palm"] @ (Vector(model.bones_()["palm"][1]) * model.DRAWN)
    def lands(s): p = s.start() + WAY * REACH; return Vector((p.x, p.y, 0))

    def parts(s):
        P = super().parts(); c = next(p for p in P if p.name == "palmcoin_0"); q = [Vector(c.v[i]) for i in c.f[0]]; m = sum(q, Vector()) / len(q); z = (q[1] - q[0]).cross(q[2] - q[0]).normalized(); x = (q[0] - m).normalized(); own = Matrix((x, z.cross(x), z)).transposed().to_4x4(); own.translation = m
        a, side, rs, big = s.start(), Vector((.60, .80, 0)), np.random.default_rng(4), Matrix.Scale(s.big, 4); rise = 5.6
        def put(i, p, turn): P.append(c.copy(f"palmcoin_air{i}", "air", Matrix.Translation(p) @ turn @ big @ own.inverted()))
        for i in range(s.many): t = .02 + .97 * i / s.many; put(i, a + WAY * REACH * t + side * rs.normal(0, .04 + .16 * t) + Vector((0, 0, rise * t - (rise + a.z - .05) * t * t + rs.normal(0, .06))), Matrix.Rotation(rs.uniform(0, 6), 4, Vector(rs.normal(0, 1, 3)).normalized()))
        for i in range(13): put(30 + i, s.lands() + WAY * rs.normal(0, .34) + side * rs.normal(0, .34) + Vector((0, 0, .012)), Matrix.Rotation(rs.uniform(0, 6), 4, "Z"))
        return P


def facing(x, y, to): return math.degrees(math.atan2(to[0] - x, -(to[1] - y)))


def throw(C, d, wide=2410, high=1040, across=24.0):
    """The skill in the game's own picture: its camera, its distance, only the picture cut out and enlarged. Enemies turn to where the last coins fell."""
    T = Throwing(); S = Shot(T, "coin throw", ground="grass", floor=80, samples=16); L = T.lands(); a = T.start(); off = Vector((-.60, -.80, 0)) * 1.55; rs = np.random.default_rng(8); foes, own = [], []; line = lambda p: (Vector((*p, 0)) - L - off).dot(Vector((.60, .80, 0)))          # how far behind the ruler, seen from the camera
    for i in range(900):
        r, w = rs.uniform(1.4, 6.0), rs.uniform(0, math.tau); p = (L.x + math.cos(w) * r, L.y + math.sin(w) * r)
        if len(foes) < 13 and all(math.dist(p, q) > 1.35 for q in foes) and math.dist(p, (0, 0)) > 6 and p[1] > L.y - 1.6 and p[0] < L.x + 4.2 and (line(p) > .9 or p[0] > L.x + .8): foes.append(p)
    for i in range(400):
        p = (rs.uniform(-5.5, 3.6), rs.uniform(-3.4, 3.4))
        if len(own) < 9 and all(math.dist(p, q) > 1.35 for q in own) and math.dist(p, (0, 0)) > 2.0 and not (p[0] > 0 and p[1] < .8) and not (-1.0 < p[0] < 1.7 and p[1] > 0) and (abs(line(p)) > 1.0 or p[0] < -1.5): own.append(p)          # nobody in his throw, nobody hidden behind his vault
    lin = lambda hx: tuple(float(q) * .8 for q in hexlin(hx)); S.men(lambda: [p for x, y in foes for p in stage.soldier(x, y, facing(x, y, L))], lin(FOE[1])); S.men(lambda: [p for x, y in own for p in stage.soldier(x, y, facing(x, y, L) + rs.uniform(-8, 8))], lin(OWN[1])); S.wear(C, OWN[1])
    g = stage.GAME; v = (-8, g["pitch"], (L.x / 2 - .35, L.y / 2 + .15, .95), g["dist"], 2 * math.degrees(math.atan(across / 2 / g["dist"]))); f = d / "throw.png"; write(f, S.take(v, wide, high, 16))
    at = lambda p: (lambda q: (q.x * wide, (1 - q.y) * high))(world_to_camera_view(bpy.context.scene, S.cam, Vector(p))); im = Image.open(f).convert("RGB"); D = ImageDraw.Draw(im); p, q = Vector((a.x, a.y, 0)) + off, L + off; shade, ink = "#20241c", "#f4f2e8"
    def ruler(p, q, w): [D.line([at(x), at(y)], fill=c, width=k) for c, k in ((shade, w + 5), (ink, w)) for x, y in ((p, q), (p - off * .16, p + off * .16), (q - off * .16, q + off * .16))]
    ruler(p, q, 5); F = font("Bold", 46); m = at(p + (q - p) * .5); t = f"{REACH:.0f} m"; D.text((m[0] - 40, m[1] + 16), t, font=F, fill=ink, stroke_width=4, stroke_fill=shade); im.save(f); return str(f)


def work(h, note, to):
    d = h.out / "work3"; d.mkdir(parents=True, exist_ok=True); C = Colours(h); f = throw(C, d)
    S = Sheet("The Guildmaster, phase 3: at work, in colour", "Rough poses. Movement comes in phase 6."); times = 2410 / 24.0 / stage.pixels_per_metre()
    S.row(1130, [Cell("The coin throw, now 12 m", f"The game's camera, enlarged {times:.1f} times. As far as the Litharch's Cleanse and the sect wards reach. The coins are drawn {Throwing.big:.0f} times too large, their look comes later.", pic=f)])
    states = [("The throw, close", Throwing, "coin throw", 3, (8, 13, (.42, -.30, 1.72), 9.2, 21)), ("Restock: the drawers", Hero, "restock", 3, (222, 18, (-.12, .10, 1.72), 9.2, 21)), ("Seize: light behind the door", Hero, "seize", 3, (204, 16, (-.10, .10, 1.72), 9.2, 21)), ("Level 1: one cube", Hero, "hero", 0, (24, stage.GAME["pitch"], (.0, .10, 1.35), 14.5, 15))]; cells = []
    for i, (t, kind, pose, g, v) in enumerate(states): q = kind(); q.big, q.many = 1.5, 90; X = Shot(q, pose, grown=g, samples=20); X.wear(C, OWN[1]); write(d / f"state{i}.png", X.take(v, 640, 720, 20, GREY)); cells.append(Cell(t, pic=str(d / f"state{i}.png")))
    del C, X; gc.collect(); S.row(760, cells); cells = []       # a painted sheet takes 400 MB
    for i, (t, got) in enumerate(choices(h, note)): cells.append(Cell(t, "The brown and the maroon player from behind", pic=got[1], foot=f"{got[0]:.1f} apart. The target is 10 or more"))
    S.row(610, cells); S.save(to / "sheets/3_work.jpg")


def choices(h, note, pictures=True):
    """The open choice in numbers, checks C4, C6 and C7 for each, and in a picture the two players it fails for, from behind."""
    d = h.out / "work3"; d.mkdir(parents=True, exist_ok=True); o, C = [], None
    for i, (t, _, what) in enumerate(h.COLOUR_CHOICE):
        S = C = None; gc.collect(); S = Shot(h, samples=16); q = Hero(); [setattr(q, k, v) for k, v in what.items()]; C = Colours(q); S.wear(C, OWN[1]); sh = measure.shares(S, C); f = None          # a fresh scene for each: the kit keeps every sheet a scene has worn
        if pictures:
            ims = []
            for n in ("Brown", "Maroon"): S.wear(C, dict(PLAYERS)[n]); ims.append(S.take("back", 760, 720, 16, GREY)[60:560, 170:590])
            f = d / f"behind{i}.png"; write(f, np.concatenate(ims, 1)); f = str(f)
        pics = {"front": {}, "back": {}}
        for n, hx in PLAYERS:
            S.wear(C, hx, True)
            for v in pics: pics[v][n] = S.take(v, 300, 284, 8, GREY)
        pr = {v: measure.pairs(pics[v])[0] for v in pics}; fo = min(((a - b, n) for n, (a, b) in measure.focal(q, C).items())); two = next(x for x, a, b in pr["back"] if {a, b} == {"Brown", "Maroon"}); o.append((t, (two, f)))
        note(f"player's colour on {t[3:].lower()}: {sh['front']['player']} % from the front, {sh['back']['player']} % from behind; closest players, front: {pr['front'][0][1]}/{pr['front'][0][2]} {pr['front'][0][0]}, behind: {pr['back'][0][1]}/{pr['back'][0][2]} {pr['back'][0][0]}; the gold leads by {fo[0]} steps or more ({fo[1]})")
    return o


def paintings(h, note):
    """C1 against the painting he approved, not against today's: the lines of light came to it, and the lightest gold was taken back. Leaves today's painting."""
    def grey(on): lines.AETHER = on; paint.paint(h); return np.load(h.atlas / "layers.npz")["out"][..., 0].copy()
    a, b = grey(False), grey(True); on = np.load(h.atlas / "geo.npz")["ID"] >= 0; k = np.abs(a - b)[on] * 100; note(f"the new lines of light changed {100 * float((k > 1).mean()):.2f} % of the painting of phase 2 by more than one step of lightness")
    C = Colours(h); L = lin2lab(C.lin)[..., 0]; m = C.on & (C.core < .05) & (C.halo < .08) & (C.team < .02); k = np.abs(L - a * 100); g = np.isin(C.idx, [c["id"] for c in C.CH if c["part"].startswith(h.bullion)]); bed = cv2.dilate((np.abs(a - b) * 100 > 1).astype(np.uint8), np.ones((5, 5))) > 0; lid = np.isin(C.idx, [c["id"] for c in C.CH if c["part"] == "lid"]); note(f"C1 against the painting of phase 2 itself, outside glow and player's colour: {k[m].mean():.2f} steps on average; the lightest faces of the gold lost up to {k[m & g & ~bed].max():.0f}, the gold inlay of the lid rose by {k[m & lid & ~bed].max():.0f} together with its enamel, the dark beds of the new lines lost up to {k[m & bed & ~lid].max():.0f}, everything else moved by {k[m & ~g & ~bed & ~lid].max():.1f} at the most")


def gold(h, note, root):
    """The gold on his back beside the gold of his sect's Treasury, by lightness: strength of colour and hue in degrees, 90 is yellow, less is warmer."""
    def table(q): L = lin2lab(srgb_dec(q)); return {f"{lo} to {hi}": (len(m) / len(L), float(np.hypot(m[:, 1], m[:, 2]).mean()), math.degrees(math.atan2(m[:, 2].mean(), m[:, 1].mean()))) for lo, hi in ((60, 70), (70, 78), (78, 85), (85, 90), (90, 94)) for m in [L[(L[:, 0] >= lo) & (L[:, 0] < hi)]] if len(m) > 20}
    f = root / "Assets/Resources/UI/icons/Buildings/Sect_Treasury.png"
    if not f.exists(): return
    a = np.asarray(Image.open(f).convert("RGBA")).astype(np.float32) / 255; hh, w = a.shape[:2]; q = a[int(.02 * hh):int(.50 * hh), int(.28 * w):int(.75 * w)]; q = q[q[..., 3] > .98][:, :3]; L = lin2lab(srgb_dec(q)); his = table(q[(L[:, 2] > 25) & (L[:, 1] > -6)])
    S = Shot(h, samples=16); S.wear(Colours(h), OWN[1]); q = np.concatenate([np.clip(srgb_enc(S.take(v, 700, 664, 16, GREY))[y0:y1, x0:x1], 0, 1).reshape(-1, 3) for v, x0, y0, x1, y1 in (("front", 280, 80, 410, 230), ("back", 255, 165, 400, 280))]); L = lin2lab(srgb_dec(q)); q = q[(L[:, 0] > 45) & (L[:, 2] > 25) & (L[:, 1] > -12)]; L = lin2lab(srgb_dec(q))[:, 0]; own = table(q)
    note("his gold beside the Treasury's, strength of colour and hue by lightness: " + "; ".join(f"{k}: {own[k][1]:.0f} at {own[k][2]:.0f} beside {his[k][1]:.0f} at {his[k][2]:.0f}" for k in his if k in own) + f"; lighter than any gold of the Treasury: {100 * float((L > 94).mean()):.0f} %")


def cyan(h, note):
    a, b = np.array(h.GLOW, float), lin2lab(srgb_dec(np.array(RUNES))); note(f"the glow {swatch(*a)} beside the Ledger's holograms #{''.join(f'{round(q * 255):02x}' for q in RUNES)}: {float(np.linalg.norm(a - b)):.1f} apart in Lab, below 2.3 nobody sees a difference")


def main():
    t = time.time(); only = next((a for a in sys.argv[1:] if a in ("work", "numbers")), None); g = make.hero_gate.require("Guildmaster", 3); h = Hero()
    if not only:
        if not (h.atlas / "geo.npz").exists(): bake.bake(h)
        paint.paint(h); sys.argv = ["make.py", "Guildmaster", "colour"]; make.main()
    to = g.dir if g.current.n == 3 and g.current.status == "open" else h.out / "again"; note = make.Notes(to / "numbers/3_more.txt", "Guildmaster, phase 3: what the kit does not measure. python tools/blender/heroes/guildmaster/phase3.py"); paintings(h, note); cyan(h, note); gold(h, note, g.root)
    note(f"the coin throw: {REACH:.0f} m from his hand to where the coins land, {REACH / 2:.0f} times as far as on sheets/2_work.jpg; thrown straight across a 1080p screen that is {REACH * stage.pixels_per_metre():.0f} pixels. The coins of sheets/3_work.jpg are drawn {Throwing.big:.0f} times too large, on its close picture 1.5 times")
    if only == "numbers": choices(h, note, False)
    else: work(h, note, to)
    note.save(); print(f"{time.time() - t:.0f} s")


if __name__ == "__main__": main()
