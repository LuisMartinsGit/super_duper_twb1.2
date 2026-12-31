"""phase7.py: the film and the sheet of the last phase, out of takes from running matches.

    python phase7.py film  <takes> <folder>      sheets/7_in_game.mp4, about a minute, with the game's own sound
    python phase7.py sheet <takes> <folder>      sheets/7_in_game.jpg

<takes> holds what the editor's Curse Look Probe has filmed in running matches (its orders stand at the top of CurseLookProbe.cs and CurseLookProbe.Heroes.cs): v1 to v7, c1 and a2 as .mp4, u2, u3 and u5 as .png.
<folder> is docs/Art/Heroes/Guildmaster.
"""
import subprocess, sys, tempfile
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parent)]
from kit.sheet import Cell, Sheet, Strip, font

W, H = 1600, 900
#        take, from, to, the part of the picture (x, y, width), heading, line below it
CUTS = [("v1", .20, 4.75, (300, 140, 1440), "The Guildmaster in a match", "The gold on his vault grows with his hero level: 1, 3, 6 and 10."),
        ("v1", 4.75, 11.40, (300, 140, 1440), "The Guildmaster in a match", "Forgefall, late morning. He runs, stops and turns."),
        ("v2", .75, 5.40, (0, 0, 1920), "Largesse, from level 1", "Enemies drop everything and go for the coins for 2 seconds."),
        ("v3", .90, 5.40, (60, 120, 1280), "Bounty, from level 3", "Every enemy who dies within 15 metres pays a quarter of what he cost."),
        ("v4", 1.00, 4.20, (160, 60, 1600), "Restock, from level 6", "30 health for everybody round him, and all that slows and hurts them is gone."),
        ("v5", .45, 6.40, (0, 0, 1920), "Seize, from level 10", "The 20 enemy soldiers nearest to him change sides."),
        ("v6", 1.50, 14.40, (260, 100, 1280), "All of it in one battle", "Yiel Lymwerra at dusk. The first three he casts by himself."),
        ("v7", .40, 9.00, (320, 90, 1280), "Yiel Lymwerra at midnight", "He strikes with his staff, and falls."),
        ("v7", 22.20, 24.60, (320, 90, 1280), "15 seconds later", "He dissolves in his own colours. The blood is the game's own, it stays under every body.")]


def words(title, line, to):
    im = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(im); a, b = font("Bold", 40), font("Medium", 28); w = max(d.textlength(title, font=a), d.textlength(line, font=b)); d.rounded_rectangle((36, H - 152, 36 + w + 56, H - 36), 14, fill=(16, 16, 18, 178)); d.text((64, H - 140), title, font=a, fill="#ffffff"); d.text((64, H - 86), line, font=b, fill="#dcdce0"); im.save(to)


def film(takes, to):
    with tempfile.TemporaryDirectory() as t:
        t = Path(t); ins, fil = [], []
        for i, (n, a, b, (x, y, w), title, line) in enumerate(CUTS):
            words(title, line, t / f"{i}.png"); ins += ["-ss", str(a), "-to", str(b), "-i", str(takes / f"{n}.mp4"), "-i", str(t / f"{i}.png")]
            fil += [f"[{2 * i}:v]crop={w}:{w * 9 // 16}:{x}:{y},scale={W}:{H}:flags=lanczos,setsar=1,fps=30,setpts=PTS-STARTPTS[p{i}]", f"[p{i}][{2 * i + 1}:v]overlay=0:0,format=yuv420p[v{i}]", f"[{2 * i}:a]aresample=48000,aformat=channel_layouts=stereo,asetpts=PTS-STARTPTS,afade=t=in:d=0.08,afade=t=out:st={b - a - .12:.2f}:d=0.12[a{i}]"]
        fil += ["".join(f"[v{i}][a{i}]" for i in range(len(CUTS))) + f"concat=n={len(CUTS)}:v=1:a=1[v][q]", "[q]volume=2.2,alimiter=limit=0.9[a]"]
        out = to / "sheets/7_in_game.mp4"; subprocess.run(["ffmpeg", "-y", "-v", "error", *ins, "-filter_complex", ";".join(fil), "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "slow", "-crf", "25", "-maxrate", "5M", "-bufsize", "10M", "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", str(out)], check=True)
    print("film", out, f"{sum(b - a for _, a, b, *_ in CUTS):.1f} s, {out.stat().st_size / 1e6:.1f} MB")


def still(takes, n, at, part):
    x, y, w = part; h = w * 9 // 16
    with tempfile.NamedTemporaryFile(suffix=".png") as f: subprocess.run(["ffmpeg", "-y", "-v", "error", "-ss", str(at), "-i", str(takes / f"{n}.mp4"), "-frames:v", "1", "-vf", f"crop={w}:{h}:{x}:{y}", f.name], check=True); return Image.open(f.name).convert("RGB").copy()


class Lines:
    """A panel with a list: [(bold words, the rest), ...]"""
    def __init__(s, title, lines, wide=1.0): s.title, s.lines, s.wide = title, lines, wide

    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h); S.text(x + 26, y + 18, s.title, "Bold", 36)
        for i, (a, b) in enumerate(s.lines): q = S.text(x + 26, y + 84 + i * 47, a, "Bold", 27); S.text(x + 26 + q + 12, y + 84 + i * 47, b, "Medium", 27, "#3c3c42")


CHANGED = [("New:", "his model with nine movements, four skills with their gold and their sounds, a portrait, four icons."),
           ("Gone from his panel:", "Stake, Liquidate and Windfall. Their files are still there, until you say yes."),
           ("For every unit:", "only an order, a stun or death breaks a skill that takes time. An enemy he turns on by himself no longer does."),
           ("For every hero:", "a level 10 skill pressed during a short gesture comes right after it. The press used to be lost."),
           ("Computer players", "let go of soldiers who have changed sides, and use Seize themselves from 8 soldiers on."),
           ("Saved games", "keep coins that lie on the ground."),
           ("The Ledger", "shares his paint with him, so he too now dissolves in his own colours."),
           ("Texts:", "skills, Field Guide and training card, in English and Portuguese."),
           ("Design documents:", "Heroes, Sects, Spells, Sound Effects, Art Direction 6.16, decision 155, the changelog.")]


def sheet(takes, to):
    S = Sheet("The Guildmaster, phase 7: in the game", "Every picture is from a running match, taken by the game's own camera."); pic = lambda n, *q: Image.open(takes / f"{n}.png").convert("RGB").crop(q)
    row = lambda title, sub, n, part, *t: S.row(520, [Strip(title, [(still(takes, n, a, part), s) for a, s in t], len(t), sub)])
    row("Largesse, level 1", "Forgefall, late morning. Enemies within 15 m of the coins go for them, for 2 seconds.", "v2", (260, 60, 1360), (1.45, "He throws, over their heads"), (2.3, "The coins are down"), (2.95, "They turn and run for them"), (4.75, "Then they go on as before"))
    row("Bounty, level 3", "Always on. Supplies from level 3, iron from 6, veilstone from 10.", "v3", (60, 150, 1200), (1.45, "The first one falls"), (2.85, "What he cost flies to the vault"), (3.2, "And the next"), (3.85, "A quarter of it, every time"))
    row("Restock, level 6", "Violet is the game's own sign for slowed soldiers.", "v4", (260, 40, 1440), (1.6, "Hurt, slowed, bleeding"), (2.2, "The staff strikes the ground"), (2.7, "A cube for everybody"), (3.3, "30 health back, and free again"))
    row("Seize, level 10", "The one the player presses. Every 10 minutes.", "v5", (300, 236, 1500), (.8, "They have him surrounded"), (1.75, "The vault opens"), (2.4, "He pays"), (4.4, "20 of 20 fight for him"))
    row("One battle, everything he does", "Yiel Lymwerra at dusk, closer than a player usually looks.", "v6", (260, 100, 1280), (3.4, "Largesse"), (7.6, "Restock"), (11.0, "Seize"), (12.7, "The fight is over"))
    row("Midnight: he fights, falls and dissolves", "15 seconds after his death. The blood is the game's own.", "v7", (420, 150, 1080), (2.7, "The staff strikes"), (6.4, "He falls"), (8.6, "His gold rolls away"), (23.3, "He is gone in 1.5 seconds"))
    S.row(560, [Cell("His panel", "Largesse and Restock cast themselves, Bounty is always on", pic=pic("u2", 106, 604, 640, 800), fit=True, wide=1.3), Cell("Selected", "Ring and bar fit him. The border stays on the ground", pic=pic("u3", 1525, 165, 2155, 535), wide=1.15), Cell("As far away as a match begins", "Level 10 and level 1. The bar clears the gold", pic=pic("u5", 1560, 230, 2240, 640), wide=1.05)])
    S.row(520, [Strip("He goes over to another player", [(still(takes, "c1", a, (560, 60, 960)), s) for a, s in ((.6, "Blue's"), (1.7, "Red's, in the same moment"))], 2, "", wide=1.0), Strip("Against a computer player's real army", [(still(takes, "a2", a, (300, 0, 1500)), s) for a, s in ((1.61, "He seizes 20 of 58 on the march"), (3.71, "It goes on without them"))], 2, "", wide=1.0)])
    S.row(530, [Lines("What has changed in the project", CHANGED)])
    S.save(to / "sheets/7_in_game.jpg")


if __name__ == "__main__":
    if len(sys.argv) != 4 or sys.argv[1] not in ("film", "sheet"): sys.exit(__doc__)
    globals()[sys.argv[1]](Path(sys.argv[2]), Path(sys.argv[3]))
