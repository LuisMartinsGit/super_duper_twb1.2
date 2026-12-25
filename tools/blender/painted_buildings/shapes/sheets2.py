"""Round 2 sheets, sized for a phone. levels: the nine fortresses. parts: each level 3 with its parts named."""
import json, sys
from PIL import Image, ImageDraw, ImageFont
S = "<work>/out/s1/"; OUT = "<work>/out/"; FP = "/usr/share/fonts/opentype/inter/Inter-%s.otf"
font = lambda st, z: ImageFont.truetype(FP % st, z)
PAGE, PANEL, INK, SOFT, OLD = "#c9c9c5", "#dfdfdc", "#17171a", "#4b4b50", "#8f7355"; GL = dict(al="#2f7bff", ru="#e8962a", fe="#c4201a")
T = json.load(open("<work>/data/tests.json"))["A"]; W, M, G, PAD, CG = 1664, 32, 26, 18, 14; CW = (W - 2*M - 2*PAD - 2*CG)//3; CH = round(CW*640/516)
NAME = dict(al=("Alanthor", "an aether engine in a Roman rotunda"), ru=("Runai", "a caravanserai hung from balloons"), fe=("Feraldis", "a fortress that runs on blood"))
ADD = dict(al=("Crystal lit,\nturbine turning", "Gears, coils,\naether mains", "Great ring,\nwall wards"), ru=("One hall in the\nair, two baskets", "All rises, second\nhall hangs below", "Third hall, stones\nin a ring of light"), fe=("Blood wheel,\nfirst bellows", "Upper keep, great\nvat, two bellows", "Horns, hanging\ncages"))
def rounded(im, a, x, y, r=16): k = Image.new("L", (a.width*2, a.height*2), 0); ImageDraw.Draw(k).rounded_rectangle((0, 0, a.width*2-1, a.height*2-1), r*2, fill=255); im.paste(a, (x, y), k.resize(a.size, Image.LANCZOS))
def heading(d, x, y, c, z=52):
    f, g = font("Bold", z), font("Medium", round(z*.80)); d.text((x, y), NAME[c][0], font=f, fill=INK); d.text((x + d.textlength(NAME[c][0], font=f) + 20, y + z*.165), NAME[c][1], font=g, fill=SOFT)
def levels():
    TX, HD = 158, 82; top = 204; RW = HD + CH + TX + PAD; H = top + 3*RW + 2*G + M; im = Image.new("RGB", (W, H), PAGE); d = ImageDraw.Draw(im)
    d.text((M+2, 28), "Fortress, step 1, round 2", font=font("Bold", 70), fill=INK); x = M+4; f = font("Medium", 38)
    for col, t in ((OLD, "Old stone"), ("#8b8b8b", "Added"), (None, "Magic and fire")):
        if col: d.rounded_rectangle((x, 131, x+32, 163), 7, fill=col); x += 44
        else:
            for c in ("al", "ru", "fe"): d.ellipse((x, 131, x+32, 163), fill=GL[c]); x += 38
            x += 8
        d.text((x, 122), t, font=f, fill=INK); x += d.textlength(t, font=f) + 44
    for j, c in enumerate(("al", "ru", "fe")):
        y = top + j*(RW+G); d.rounded_rectangle((M, y, W-M, y+RW), 24, fill=PANEL); heading(d, M+PAD+4, y+12, c)
        for L in (1, 2, 3):
            X, Y = M+PAD + (L-1)*(CW+CG), y+HD; a = Image.open(S + f"A_{c}{L}.png").convert("RGB").resize((CW, CH), Image.LANCZOS); rounded(im, a, X, Y)
            k = Image.open(S + f"A_{c}{L}_ink.png").convert("L"); w = 104; k = k.resize((w, round(w*k.height/k.width)), Image.LANCZOS); im.paste(Image.new("RGB", k.size, (23, 23, 26)), (X+10, Y+8), k)
            t = f"Level {L}"; d.text((X+6, Y+CH+8), t, font=font("Bold", 40), fill=INK); d.text((X+6 + d.textlength(t, font=font("Bold", 40)) + 16, Y+CH+10), f"{T[c+str(L)]['h']+1e-6:.1f} m", font=font("Medium", 38), fill=SOFT); d.multiline_text((X+6, Y+CH+60), ADD[c][L-1], font=font("Medium", 37), fill=INK, spacing=5)
    im.save(OUT + "Fortress_round2_levels.png"); print(im.size)
# label: (text, side, y of its first line, anchor name, optional shift of the anchor)
LAB = {"al": [("Brass mains carry\nthe charge", "l", 330, "main", (0, 0)), ("White arches and\ncolumns: the\nRoman part", "l", 640, "arch", (0, 0)), ("Great ring aims\nthe crystal", "r", 120, "ring", (0, 0)), ("Coils wind it up", "r", 372, "coil", (0, 0)), ("Swept gate cap:\nthe Japanese note", "r", 520, "cap", (0, 0)), ("Brass clamps hold\nthe old gate", "r", 716, "clamp", (0, 0))],
       "ru": [("Balloons lift a\ngarden...", "l", 300, "garden", (-50, -10)), ("Silk shades\nthe yard", "l", 560, "silk", (0, 0)), ("Fallen stones float\nback into place", "l", 860, "left", (0, 0)), ("The sun well\npowers it all", "l", 1080, "well", (-26, -16)), ("The big balloon\ncarries three halls", "r", 96, "ball2", (0, 0)), ("...and a trading\npost", "r", 380, "post", (0, 0)), ("Old stones ride\na ring of light", "r", 566, "ring2", (0, 0))],
       "fe": [("Cages hang over\nthe blood vat", "l", 120, "cage2", (0, 0)), ("Blood turns\nthe wheel", "l", 340, "wheel2", (0, 0)), ("Iron and black walls\nbind the old stones", "l", 1010, "post2", (0, 0)), ("Blood pours\non the fire", "r", 230, "fall", (0, 0)), ("Two bellows\nfeed the fire", "r", 440, "bellows", (30, 0)), ("Tree trunks for\nlost beams", "r", 880, "log", (26, 6))]}
def leaders(im, marks):
    """Antialiased pointer lines and dots."""
    import cairocffi as cairo, numpy as np
    sf = cairo.ImageSurface(cairo.FORMAT_ARGB32, *im.size); q = cairo.Context(sf); q.set_line_cap(cairo.LINE_CAP_ROUND)
    for sx, sy, ax, ay in marks:
        for w, col in ((8, (.87, .87, .86, .75)), (3.4, (.09, .09, .10, 1))): q.set_source_rgba(*col); q.set_line_width(w); q.move_to(sx, sy); q.line_to(ax, ay); q.stroke()
        for r, col in ((12, (.09, .09, .10)), (6.5, (1, 1, 1))): q.set_source_rgb(*col); q.arc(ax, ay, r, 0, 6.2832); q.fill()
    b = np.frombuffer(sf.get_data(), np.uint8).reshape(im.height, sf.get_stride()//4, 4)[:, :im.width]; al = b[..., 3:].astype(np.uint16); out = np.array(im); out[:] = (b[..., 2::-1] + out*(255-al)//255).clip(0, 255).astype(np.uint8); return Image.fromarray(out)
def parts():
    PX, PY = 1592, 1240; A = json.load(open("<work>/data/anchors.json")); top = 140; H = top + 3*PY + 2*G + M; im = Image.new("RGB", (W, H), PAGE); d = ImageDraw.Draw(im); d.text((M+2, 34), "Level 3, close up", font=font("Bold", 70), fill=INK); f = font("SemiBold", 38); X0 = (W-PX)//2
    for j, c in enumerate(("al", "ru", "fe")):
        Y0 = top + j*(PY+G); a = Image.open(S + f"hero_{c}.png").convert("RGB")
        if a.size != (PX, PY): a = a.resize((PX, PY), Image.LANCZOS)
        g = ImageDraw.Draw(a); g.text((30, 22), NAME[c][0], font=font("Bold", 62), fill=INK)
        marks = []
        for t, s, y, n, (dx, dy) in LAB[c]:
            bx = g.multiline_textbbox((0, 0), t, font=f, spacing=6); w, h = bx[2]-bx[0], bx[3]; x = 30 if s == "l" else PX-30-w; ax, ay = A[c][n]; ax += dx; ay += dy; sx = x+w+16 if s == "l" else x-16; sy = y + h/2 + 4
            g.multiline_text((x, y), t, font=f, fill=INK, spacing=6); marks.append((sx, sy, ax, ay))
        a = leaders(a, marks)
        rounded(im, a, X0, Y0, 24)
    im.save(OUT + "Fortress_round2_level3_parts.png"); print(im.size)
if __name__ == "__main__": [dict(levels=levels, parts=parts)[k]() for k in (sys.argv[1:] or ("levels", "parts"))]
