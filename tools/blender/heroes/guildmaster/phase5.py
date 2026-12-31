"""phase5.py: what the kit's `field` and `preview` do not do for a man in clothes.

    python phase5.py unity              his model with one clip, "Idle", in which he only stands: the kit's preview shows the bind pose, and nobody ever sees him in that
    python phase5.py sheet <folder>     the second sheet: the pictures the game's own camera took of him on the project's maps, and the weakest case
"""
import sys
from itertools import combinations
from pathlib import Path
import cv2
import numpy as np
from PIL import Image
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent)]
import make
from kit import colour, export
from kit.sheet import Bars, Cell, Sheet, Strip


def whole(h, D):
    """The pose without what is shrunk in it: an FBX clip carries no scale. The gold behind the vault's door and the coins in his palm are shown and hidden by his script in the game."""
    D = dict(D); up = {b: p for b, (p, _, _) in h.bones().items()}
    for b in ("hoard", "palm"): D[b] = D[up[b]].copy()
    return D


def unity(h):
    make.hero_gate.require("Guildmaster", 5); d = h.out / "preview"; BN = h.bones(); D = whole(h, h.pose(BN, "hero")); h.clips = lambda: {"Idle": {"frames": [D] * 31, "loop": True}}
    colour.Colours(h).unity(d, h.name); got = export.fbx(h, d); print(f"{got['full']} and {got['light']} triangles, {got['bones']} bones, in {d}")
    back, odd = export.read_back(h, got); print("worst corner after reading the file back, mm:", back, "nodes with a scale or a turn:", odd or "none")


NAMES = [n for n, _ in colour.PLAYERS]


def players(folder, note):
    """B3 in the game's own light. m_<12|00>_<0..11>.jpg are the same two heroes from the same spot, one turned to the camera and one away, in one player's colour after
    another: what changes between those pictures is the area that wears it."""
    lab = lambda a: cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_BGR2LAB); pairs = {}
    for tag, hour in (("12", "noon"), ("00", "midnight")):
        A = np.stack([cv2.imread(str(folder / f"m_{tag}_{i:02d}.jpg")).astype(np.float32) for i in range(12)]); spread = (A.max(0) - A.min(0)).max(-1)
        for side, (x0, x1, y0, y1) in {"front": (740, 880, 400, 560), "back": (1050, 1170, 420, 580)}.items():
            q = spread[y0:y1, x0:x1]; m = cv2.morphologyEx((q > max(28, .33 * np.percentile(q, 99.5))).astype(np.uint8), cv2.MORPH_OPEN, np.ones((2, 2), np.uint8)) > 0; L = [lab(A[i, y0:y1, x0:x1])[m].mean(0) for i in range(12)]
            d = sorted((float(np.linalg.norm(L[a] - L[b])), NAMES[a], NAMES[b]) for a, b in combinations(range(12), 2)); pairs[hour, side] = d
            note(f"B3 in the game, {hour}, {side}: {int(m.sum())} pixels wear his colour. Closest: " + ", ".join(f"{a}/{b} {v:.1f}" for v, a, b in d[:5]))
    return pairs


def against(folder, note):
    """B6: the same spots on him in the game's picture at noon (y_12_front.png) and in mine from the same angle (ref_noon.png), L of Lab."""
    g = Image.open(folder / "y_12_front.png").convert("RGB"); w = g.width; g = np.asarray(g.crop((w // 2 - 450, 0, w // 2 + 450, 824))); r = np.asarray(Image.open(folder / "ref_noon.png").convert("RGB"))[:, :900]
    L = lambda a, b: cv2.cvtColor((a[b[1]:b[3], b[0]:b[2]].reshape(-1, 1, 3) / 255.).astype(np.float32), cv2.COLOR_RGB2LAB).reshape(-1, 3).mean(0)[0]
    spots = {"gold": ((452, 265, 464, 272), (455, 243, 467, 250)), "lid": ((449, 322, 461, 329), (449, 299, 461, 306)), "cloak": ((492, 393, 504, 400), (500, 381, 512, 388)), "fur": ((471, 395, 483, 402), (476, 375, 488, 382)), "skirt": ((441, 537, 453, 544), (434, 545, 446, 552)), "greaves": ((470, 587, 482, 594), (472, 599, 484, 606)),
             "vault": ((413, 354, 425, 361), (406, 333, 418, 340)), "sleeve": ((388, 413, 400, 420), (374, 409, 386, 416)), "brass": ((424, 514, 436, 521), (424, 515, 436, 522))}
    note("B6 lightness at noon on Yiel Lymwerra, the game / my picture from the same angle: " + ", ".join(f"{n} {L(g, a):.0f}/{L(r, b):.0f}" for n, (a, b) in spots.items()))
    return Image.fromarray(np.concatenate([r[40:800, 170:730], g[40:800, 170:730]], 1))


def sheet(folder):
    folder = Path(folder); g = make.hero_gate.require("Guildmaster", 5); note = make.Notes(g.dir / "numbers/5_more.txt", "Guildmaster, phase 5: what was measured on pictures of the game itself. python tools/blender/heroes/guildmaster/phase5.py sheet <folder with the pictures>")
    pic = lambda n: Image.open(folder / n).convert("RGB"); pairs = players(folder, note); same = against(folder, note); H = 760; W = 1166
    S = Sheet("The Guildmaster, phase 5: in the game itself", "Taken by the game's own camera, in its own light. No picture is retouched.")
    S.row(H, [Cell("A fight at noon, true size, as the match starts", pic=pic("fight_12.jpg").crop((330, 230, 330 + W, 230 + H - 80))), Cell("The same fight at midnight", pic=pic("fight_00.jpg").crop((330, 230, 330 + W, 230 + H - 80)))])
    near = lambda n: pic(n + ".jpg").crop((700, 170, 1220, 690) if n != "y_noon_near" else (560, 0, 1360, 800)); day = [("y_07", "Savannah, 7 h"), ("y_09", "Savannah, 9 h"), ("y_noon_near", "Savannah, 12 h"), ("y_18", "Savannah, 17:40 h"), ("y_00", "Savannah, 0 h"), ("y_rain", "Savannah, rain"), ("f_12", "Dark rock, 12 h"), ("f_12_back", "Dark rock, from behind"), ("f_18", "Dark rock, 18 h"), ("f_00", "Dark rock, 0 h"), ("f_00_back", "Dark rock, 0 h, behind"), ("f_rain", "Dark rock, rain")]
    S.row(1010, [Strip("Every hour and rain, on Yiel Lymwerra and on Forgefall", [(near(a), b) for a, b in day], 6, "Hero level 1 on the savannah, level 10 on dark rock.")])
    row = lambda n: pic(n + ".jpg").crop((110, 362, 1820, 572) if "front" in n else (110, 390, 1820, 600)); rows = [(row("q_12_front"), "Noon, front"), (row("q_00_front"), "Midnight, front"), (row("q_12_back"), "Noon, from behind"), (row("q_00_back"), "Midnight, from behind")]
    S.row(1470, [Strip("Twelve players: blue, red, green, yellow, purple, orange, teal, silver, pink, brown, black, maroon", rows, 1, "")])
    odd = lambda n, x=0, y=0, k=1.: pic(n + ".jpg").crop((round(960 - 330 * k) + x, round(480 - 300 * k) + y, round(960 + 330 * k) + x, round(480 + 300 * k) + y))
    S.row(560, [Strip("Beside what he could be mistaken for, at midnight", [(odd("b5_veil_00"), "Teal player, veilstone"), (odd("b5_curse_00"), "Purple player, the curse"), (odd("b5_iron_00"), "Iron"), (odd("b5_supply_00"), "Supplies"), (odd("b5_hall_00", -60, 30, 1.25), "The lights of the hall")], 5, "")])
    d = pairs["midnight", "back"]; rank = {f"{a} and {b}": (v, 1 if v < 10 else 0) for v, a, b in d[:5]}
    S.row(620, [Cell("The weakest case: midnight, from behind", "Brown, maroon, black, orange, red.", pic=pic("weak_00_back.jpg").crop((290, 258, 1640, 687)), wide=1.75), Bars("How far apart they look there", "10 is the target. Only brown and maroon miss it.", rank, 20, "")])
    S.row(640, [Cell("The same man: my picture on the left, the game on the right", pic=same, fit=True, wide=1.1), Bars("Closest two players, in the game", "Brown and maroon every time. The target is 10.", {f"{h.capitalize()}, {s}": (q[0][0], 0 if q[0][0] >= 10 else 1) for (h, s), q in pairs.items()}, 20, "")])
    S.save(g.dir / "sheets/5_work.jpg"); note.save()


if __name__ == "__main__":
    if sys.argv[1:2] == ["sheet"]: sheet(sys.argv[2])
    elif sys.argv[1:] == ["unity"]: unity(make.load("Guildmaster"))
