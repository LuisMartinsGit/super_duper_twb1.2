"""icons.py: the four pictures on the Guildmaster's skill buttons, white on nothing, as the other skills have them.

    python3 icons.py [--to <folder>]         writes Guildmaster_Largesse, _Bounty, _Restock and _Seize.png, 256 x 256
    python3 icons.py --him [--to <folder>]   his own picture, Sect_Guildmaster_L0.png, for the button that trains him and for the panel: his finished model
                                             with all his gold, his cloth in the linen colour the other units have there

Shapes are drawn eight times too large and made smaller. cut() takes away: the fine lines between two white shapes are what makes them readable at 40 pixels.
"""
import argparse, math
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[4]; TO = ROOT / "Assets/Resources/UI/icons/Tech"; N, S = 256, 8
rot = lambda x, y, a: (x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a))


class Sheet:
    def __init__(s): s.im = Image.new("L", (N * S, N * S), 0); s.d = ImageDraw.Draw(s.im)
    def poly(s, pts, v=255): s.d.polygon([(x * S, y * S) for x, y in pts], fill=v)
    def disc(s, x, y, r, v=255, ry=None): ry = ry or r; s.d.ellipse([(x - r) * S, (y - ry) * S, (x + r) * S, (y + ry) * S], fill=v)
    def line(s, pts, w, v=255):
        s.d.line([(x * S, y * S) for x, y in pts], fill=v, width=int(w * S), joint="curve")
        for x, y in (pts[0], pts[-1]): s.disc(x, y, w / 2, v)
    def arc(s, x, y, r, a, b, w, v=255): s.line([(x + r * math.cos(math.radians(a + (b - a) * i / 40)), y + r * math.sin(math.radians(a + (b - a) * i / 40))) for i in range(41)], w, v)
    def head(s, x, y, a, size, v=255): a = math.radians(a); s.poly([(x + rot(px * size, py * size, a)[0], y + rot(px * size, py * size, a)[1]) for px, py in ((1, 0), (-.55, -.85), (-.55, .85))], v)
    def save(s, path): a = s.im.resize((N, N), Image.LANCZOS); w = Image.new("L", (N, N), 255); Image.merge("RGBA", (w, w, w, a)).save(path, optimize=True)

    def coin(s, x, y, r, turn=0., squash=1., gap=0.):
        """With a square hole, as at his belt. gap: a dark line round it, where it lies on something white."""
        t = math.radians(turn); ring = lambda q: [(x + rot(q * math.cos(a), q * squash * math.sin(a), t)[0], y + rot(q * math.cos(a), q * squash * math.sin(a), t)[1]) for a in (math.tau * i / 72 for i in range(72))]
        if gap: s.poly(ring(r + gap), 0)
        s.poly(ring(r)); w = max(3.2, r * .09); s.poly(ring(r * .80), 0); s.poly(ring(r * .80 - w)); h = r * .30
        s.poly([(x + rot(px, py * squash, t)[0], y + rot(px, py * squash, t)[1]) for px, py in ((-h, -h), (h, -h), (h, h), (-h, h))], 0)

    def cube(s, x, y, r, gap=0.):
        """The sign of his sect: a cube seen on its corner."""
        c = [(x + r * math.sin(math.tau * i / 6), y - r * math.cos(math.tau * i / 6)) for i in range(6)]
        if gap: s.poly([(x + (r + gap) * math.sin(math.tau * i / 6), y - (r + gap) * math.cos(math.tau * i / 6)) for i in range(6)], 0)
        s.poly(c); w = max(4., r * .13)
        for i in (1, 3, 5): s.d.line([(x * S, y * S), (c[i][0] * S, c[i][1] * S)], fill=0, width=int(w * S))


def largesse():
    s = Sheet()                                                         # three coins on their way, one after another, and what they leave behind them
    for (x, y, r, turn, q), (a, b) in (((178, 74, 58, -22, .92), (52, 30)), ((92, 140, 36, -28, .80), (34, 22)), ((176, 196, 40, 18, .62), (30, 20))):
        s.coin(x, y, r, turn, q)
    for x, y, l in ((30, 44, 66), (16, 74, 74), (44, 102, 34), (12, 176, 34), (30, 206, 74), (58, 236, 52)): s.line([(x, y), (x + l, y)], 9)
    return s


def bounty():
    s = Sheet(); x = 128                                                # a sword stands in the ground over somebody, and cubes rise from there
    s.poly([(x - 13, 104), (x + 13, 104), (x + 13, 206), (x, 232), (x - 13, 206)]); s.line([(x, 112), (x, 196)], 4.5, 0)
    s.line([(x - 40, 98), (x + 40, 98)], 15); s.line([(x, 52), (x, 94)], 14); s.disc(x, 42, 15); s.disc(x, 42, 5.5, 0)
    s.arc(x, 338, 128, 224, 316, 13); s.d.rectangle([0, 0, 0, 0], fill=0)
    s.poly([(x - 24, 200), (x + 24, 200), (x + 24, 226), (x - 24, 226)], 0); s.poly([(x - 13, 196), (x + 13, 196), (x + 13, 214), (x, 232), (x - 13, 214)]); s.line([(x, 190), (x, 200)], 4.5, 0)
    for cx, cy, r in ((52, 152, 25), (206, 128, 29), (54, 78, 20), (202, 58, 22), (62, 26, 14)): s.cube(cx, cy, r)
    return s


def restock():
    s = Sheet(); cx, cy = 128, 88                                       # a heart comes out of an open case
    heart = [(16 * math.sin(t) ** 3, -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in (math.tau * i / 120 for i in range(120))]
    s.poly([(cx + x * 4.7, cy + y * 4.7) for x, y in heart]); s.line([(cx, cy - 26), (cx, cy + 26)], 15, 0); s.line([(cx - 26, cy), (cx + 26, cy)], 15, 0)
    s.poly([(34, 172), (222, 172), (212, 238), (44, 238)]); s.poly([(16, 172), (50, 138), (70, 152), (40, 172)]); s.poly([(240, 172), (206, 138), (186, 152), (216, 172)])
    s.line([(24, 172), (232, 172)], 6, 0); s.line([(84, 186), (84, 232)], 6, 0); s.line([(172, 186), (172, 232)], 6, 0); s.coin(128, 206, 20, gap=4)
    return s


def helmet(s, x, y, k, gap=0):
    """A soldier: helmet with a slit, neck guard, shoulders."""
    p = lambda pts: [(x + a * k, y + b * k) for a, b in pts]
    dome = [(-30, 10)] + [(-30 * math.cos(math.radians(a)), 2 - 40 * math.sin(math.radians(a))) for a in range(0, 181, 6)] + [(30, 10), (24, 34), (8, 44), (0, 34), (-8, 44), (-24, 34)]
    body = [(-58, 98), (-56, 70), (-38, 54), (-16, 50), (0, 60), (16, 50), (38, 54), (56, 70), (58, 98)]
    if gap:
        for q in (dome, body):
            mx = sum(a for a, _ in q) / len(q); my = sum(b for _, b in q) / len(q); s.poly(p([(mx + (a - mx) * (1 + gap / 40), my + (b - my) * (1 + gap / 40)) for a, b in q]), 0)
    s.poly(p(dome)); s.poly(p(body)); s.line(p([(-22, 6), (22, 6)]), 7 * k, 0); s.line(p([(0, 8), (0, 34)]), 6 * k, 0); s.poly(p([(-4, -52), (4, -52), (6, -34), (-6, -34)]))


def seize():
    s = Sheet()                                                         # a soldier inside a coin that turns him round
    for a in (0, 180):
        s.arc(128, 128, 106, a - 52, a + 84, 15); x, y = (128 + 106 * f(math.radians(a + 90)) for f in (math.cos, math.sin)); s.head(x, y, a + 184, 27)
    helmet(s, 128, 112, .86); return s


LINEN = "c9b48c"


def him(to):
    import sys; sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    import numpy as np
    from kit.look import Shot
    from kit.colour import Colours, srgb_enc
    from hero import Hero
    h = Hero(); s = Shot(h, "hero", samples=64, grown=3); s.ground.location.z = -90; s.wear(Colours(h), LINEN); rgb, a, glow = s.take((27, 14, 1.66, 13.5, 17), 1400, 1400, 64)
    ys, xs = np.where(a[..., 0] > .03); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    y1 -= (y1 - y0) * .27; k = (y1 - y0) * 256 / 250; y0 -= k * 6 / 256                                            # from the knees up, like the Swordsman: he is tall and narrow, and the picture is small
    c = np.dstack([np.clip(srgb_enc(np.clip(rgb * 1.08 + glow * .5, 0, 1)), 0, 1) * a, a])                       # colour already times how much of it there is, or the edge turns dark when it gets smaller
    im = [Image.fromarray(c[..., i].astype(np.float32)).crop((int((x0 + x1 - k) / 2), int(y0), int((x0 + x1 + k) / 2), int(y0 + k))).resize((256, 256), Image.LANCZOS) for i in range(4)]
    q = np.stack([np.asarray(i) for i in im], -1); al = np.clip(q[..., 3:], 0, 1); Image.fromarray((np.clip(np.dstack([q[..., :3] / np.maximum(al, 1e-3), al]), 0, 1) * 255 + .5).astype(np.uint8), "RGBA").save(to / "Sect_Guildmaster_L0.png", optimize=True)
    print(to / "Sect_Guildmaster_L0.png")


def main():
    a = argparse.ArgumentParser(); a.add_argument("--to", type=Path); a.add_argument("--him", action="store_true"); a = a.parse_args(); to = a.to or (TO.parent / "Units" if a.him else TO); to.mkdir(parents=True, exist_ok=True)
    if a.him: return him(to)
    for name, f in (("Largesse", largesse), ("Bounty", bounty), ("Restock", restock), ("Seize", seize)): f().save(to / f"Guildmaster_{name}.png"); print(to / f"Guildmaster_{name}.png")


if __name__ == "__main__": main()
