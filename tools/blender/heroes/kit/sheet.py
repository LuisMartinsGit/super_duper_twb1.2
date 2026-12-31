"""sheet.py: lays out the sheet the developer sees at the end of a phase. All sheets look alike: grey page, pale panels, one bold title each.

    S = Sheet("Cinderwife, phase 3: colour", "Shown for player 1, blue.")
    S.row(1130, [Cell(pic="hero.png", bare=True, wide=1.2), Cell("Close up", pic="close.png")])
    S.row(620, [Cell("Game camera, front", pic="front.png"), Cell("Turned away", pic="back.png")])
    S.row(420, [Bars("Share of each area that is busy", "Brass leads, blue-grey rests.", {"Staff": (62, 1), "Skirt": (18, 0)})])
    S.save("3_colour.jpg")
"""
import os, shutil, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont

PAGE, PANEL, INK, SOFT, BRASS, REST, LINE = "#c6c6c2", "#dededb", "#17171a", "#55555a", "#8a5f14", "#6f7f97", "#b9b9b4"
WIDTH, MARGIN, GAP, TOP = 2490, 40, 30, 130
_fonts = {}


def font(style, size):
    k = (style, size)
    if k not in _fonts:
        f = None
        if shutil.which("fc-match"):
            p = subprocess.run(["fc-match", "-f", "%{file}|%{index}", f"Inter:style={style}"], capture_output=True, text=True).stdout.split("|")
            try: f = ImageFont.truetype(p[0], size, index=int(p[1]) & 0xFFFF)
            except Exception: pass
        for n in (() if f else ("arialbd.ttf", "DejaVuSans-Bold.ttf") if style != "Medium" else ("arial.ttf", "DejaVuSans.ttf")):
            try: f = ImageFont.truetype(n, size); break
            except OSError: pass
        _fonts[k] = f or ImageFont.load_default(size)
    return _fonts[k]


def picture(p):
    """A path, a PIL picture or an array (0 to 255) as a PIL picture."""
    if isinstance(p, Image.Image): return p
    return Image.fromarray(np.asarray(p).astype(np.uint8)) if isinstance(p, np.ndarray) else Image.open(p)


def window(pics, pad=.05):
    """The part of see-through pictures in which something stands, one box for all of them so that they keep one scale. Use it as crop."""
    box = None
    for p in pics:
        a = np.asarray(picture(p).convert("RGBA"))[..., 3] > 235; ys, xs = np.nonzero(a); b = (xs.min(), ys.min(), xs.max(), ys.max()) if len(xs) else (0, 0, a.shape[1], a.shape[0]); box = b if box is None else (min(box[0], b[0]), min(box[1], b[1]), max(box[2], b[2]), max(box[3], b[3]))
    w, h = a.shape[1], a.shape[0]; d = pad * max(box[2] - box[0], box[3] - box[1]); return (max(0, int(box[0] - d)), max(0, int(box[1] - d)), min(w, int(box[2] + d)), min(h, int(box[3] + d)))


def feather(a):
    """A see-through render: its ground shadow fades out toward the frame, the hero stays as he is."""
    m = np.asarray(a.convert("RGBA")).astype(np.float32); h, w = m.shape[:2]; yy, xx = np.mgrid[0:h, 0:w]; e = np.minimum(np.minimum(xx, w - 1 - xx) / (w * .22), np.minimum(yy, h - 1 - yy) / (h * .16)).clip(0, 1); e = e * e * (3 - 2 * e); al = m[..., 3] / 255
    m[..., 3] = np.where(al > .97, al, al * e * .62) * 255; return Image.fromarray(m.astype("uint8"), "RGBA")


class Cell:
    """title, sub: words above the picture. pic: fills the cell, or fit=True shows all of it. tag: a badge such as My pick. foot: a line below. bare: no panel. wide: its share of the row."""
    def __init__(s, title="", sub="", pic=None, crop=None, fit=False, tag="", foot="", bare=False, wide=1.0, back=PANEL, ink=INK, soft=False): s.__dict__.update({k: v for k, v in locals().items() if k != "s"})

    def draw(s, S, x, y, w, h):
        if not s.bare: S.panel(x, y, w, h, s.back)
        top = y + 12
        if s.title: S.text(x + 24, y + 16, s.title, "Bold", 32, s.ink); top = y + 68
        if s.sub: S.text(x + 24, top - 6, s.sub, "Medium", 26, SOFT if s.ink == INK else s.ink); top += 40
        if s.tag: f = font("Bold", 28); t = S.d.textlength(s.tag, font=f); S.d.rounded_rectangle((x + w - t - 68, y + 16, x + w - 24, y + 66), 25, fill=BRASS); S.d.text((x + w - t - 46, y + 23), s.tag, font=f, fill="#ffffff")
        end = y + h - 12
        if s.foot: S.text(x + 24, y + h - 52, s.foot, "Bold", 28, s.ink); end = y + h - 62
        if s.pic is not None: S.pic(s.pic, (x, y, w, h) if s.bare else (x + 12, top, w - 24, end - top), s.crop, s.fit, s.soft)


class Blank:
    """Keeps a place free, so that the last panel is as wide as the others."""
    def __init__(s, wide=1.0): s.wide = wide
    def draw(s, S, x, y, w, h): pass


class Bars:
    """rows: {name: (value, leads)}; values 0 to `full`."""
    def __init__(s, title, sub, rows, full=80, unit="%", wide=1.0): s.title, s.sub, s.rows, s.full, s.unit, s.wide = title, sub, rows, full, unit, wide

    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h); S.text(x + 26, y + 18, s.title, "Bold", 36); S.text(x + 26, y + 66, s.sub, "Medium", 26, SOFT); f = font("SemiBold", 30); left = max(S.d.textlength(n, font=f) for n in s.rows) + 60; rh = min((h - 130) / len(s.rows), 92); bw = w - left - 130
        for i, (n, (v, lead)) in enumerate(s.rows.items()): yy = y + 114 + i * rh + rh / 2; S.text(x + 26, yy - 19, n, "SemiBold", 30); S.d.rounded_rectangle((x + left, yy - 17, x + left + max(bw * min(v, s.full) / s.full, 6), yy + 17), 6, fill=lead if isinstance(lead, str) else BRASS if lead else REST, outline="#55555a" if isinstance(lead, str) else None); S.text(x + left + bw * min(v, s.full) / s.full + 16, yy - 19, f"{v:.0f}{s.unit}", "Bold", 30)


class Swatches:
    """groups: [(name, [#hex, ...]), ...]"""
    def __init__(s, title, groups, wide=1.0): s.title, s.groups, s.wide = title, groups, wide

    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h); S.text(x + 26, y + 16, s.title, "Bold", 30); n = sum(max(len(c), 2) for _, c in s.groups) + .4 * (len(s.groups) - 1); u = (w - 52) / n; q = x + 26
        for name, cs in s.groups:
            k = max(len(cs), 2) / len(cs)
            for i, c in enumerate(cs): S.d.rounded_rectangle((q + i * u * k, y + 66, q + (i + 1) * u * k - 8, y + h - 52), 8, fill=c)
            S.text(q, y + h - 44, name, "SemiBold", 25); q += (max(len(cs), 2) + .4) * u


class Strip:
    """Many small pictures in a row or a grid: the eight facings, the twelve players. items: [(picture, name, dot colour), ...]. scale: a fixed size, 1 shows every pixel as it is."""
    def __init__(s, title, items, cols=8, sub="", wide=1.0, crop=None, fit=False, back=PANEL, ink=INK, scale=None, soft=False): s.title, s.items, s.cols, s.sub, s.wide, s.crop, s.fit, s.back, s.ink, s.scale, s.soft = title, items, cols, sub, wide, crop, fit, back, ink, scale, soft

    def draw(s, S, x, y, w, h):
        S.panel(x, y, w, h, s.back); top = y + 16
        if s.title: S.text(x + 26, y + 18, s.title, "Bold", 36, s.ink); S.text(x + w - 26, y + 28, s.sub, "Medium", 26, SOFT, True); top = y + 78
        rows = -(-len(s.items) // s.cols); cw, ch = (w - 40) / s.cols, (y + h - 14 - top) / rows
        for i, it in enumerate(s.items):
            p, name, dot = (*it, "", "")[:3] if isinstance(it, tuple) else (it, "", ""); a, b = x + 20 + (i % s.cols) * cw, top + (i // s.cols) * ch; S.pic(p, (a + 5, b, cw - 10, ch - (52 if name else 8)), s.crop, s.fit, s.soft, scale=s.scale)
            if name and dot: S.d.ellipse((a + 10, b + ch - 44, a + 38, b + ch - 16), fill=dot, outline="#55555a", width=2)
            if name: S.text(a + (48 if dot else 10), b + ch - 47, name, "SemiBold", 26)


class Sheet:
    def __init__(s, title, note=""): s.title, s.note, s.rows = title, "ROUGH DRAFT, not to be sent" if os.environ.get("TWB_DRAFT") else note, []
    def row(s, height, cells): s.rows.append((height, cells))
    def text(s, x, y, t, st, sz, c=INK, right=False): f = font(st, sz); w = s.d.textlength(t, font=f); s.d.text((x - w if right else x, y), t, font=f, fill=c); return w
    def panel(s, x, y, w, h, fill=PANEL): s.d.rounded_rectangle((x, y, x + w, y + h), 14, fill=fill)

    def pic(s, src, box, crop=None, fit=False, soft=False, r=12, scale=None):
        a = picture(src); a = a.crop(crop) if crop else a; x, y, w, h = [round(q) for q in box]
        if soft: a = feather(a)
        if fit or scale:
            k = scale or min(w / a.width, h / a.height); a = a.resize((max(1, round(a.width * k)), max(1, round(a.height * k))), Image.LANCZOS); at = (round(x + (w - a.width) / 2), round(y + (h - a.height) / 2))
            s.im.paste(a.convert("RGB"), at, a.getchannel("A") if a.mode == "RGBA" else None); return
        k = max(w / a.width, h / a.height); a = a.convert("RGB").resize((max(w, round(a.width * k)), max(h, round(a.height * k))), Image.LANCZOS); ox, oy = (a.width - w) // 2, (a.height - h) // 2; a = a.crop((ox, oy, ox + w, oy + h)); m = Image.new("L", (w, h), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, w - 1, h - 1), r, fill=255); s.im.paste(a, (x, y), m)

    def save(s, path):
        H = TOP + sum(h for h, _ in s.rows) + GAP * (len(s.rows) - 1) + MARGIN; s.im = Image.new("RGB", (WIDTH, H), PAGE); s.d = ImageDraw.Draw(s.im); s.text(MARGIN, 34, s.title, "Bold", 58); s.text(WIDTH - MARGIN, 56, s.note, "Medium", 32, SOFT, True); y = TOP
        for h, cells in s.rows:
            unit = (WIDTH - 2 * MARGIN - GAP * (len(cells) - 1)) / sum(c.wide for c in cells); x = MARGIN
            for c in cells: c.draw(s, x, y, unit * c.wide, h); x += unit * c.wide + GAP
            y += h + GAP
        os.makedirs(os.path.dirname(os.path.abspath(str(path))), exist_ok=True); s.im.save(str(path), quality=90); print("sheet", path, s.im.size, f"{os.path.getsize(path) / 1e6:.1f} MB"); return path
