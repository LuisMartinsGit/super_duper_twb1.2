"""Holographic runes: an original star-chart script (rings, arcs, ticks), painted into one small atlas, plus the floating cards that carry it."""
import math, numpy as np, cv2
from kit.paint import cairo
from mathutils import Vector
TAU = math.tau; N, CELL = 4, 256                         # 4 x 4 cells
W_ = .088
def G(x, items):
    for it in items:
        k, a = it[0], it[1:]; x.new_path()
        if k == "l": x.move_to(a[0], a[1]); [x.line_to(a[i], a[i + 1]) for i in range(2, len(a), 2)]; x.stroke()
        if k == "a": x.arc(a[0], a[1], a[2], math.radians(a[3]), math.radians(a[4])); x.stroke()
        if k == "o": x.arc(a[0], a[1], a[2], 0, TAU); x.stroke()
        if k == "d": x.arc(a[0], a[1], a[2] if len(a) > 2 else .062, 0, TAU); x.fill()
GLYPHS = [
    [("l", .5, .08, .5, .30), ("o", .5, .50, .20), ("l", .5, .70, .5, .92), ("l", .30, .08, .70, .08), ("d", .5, .50)],
    [("a", .52, .5, .37, 45, 315), ("d", .52, .5, .075), ("l", .70, .5, .93, .5)],
    [("l", .24, .12, .24, .88), ("l", .76, .12, .76, .88), ("a", .5, .5, .26, 180, 360), ("d", .5, .74, .07)],
    [("l", .12, .30, .37, .76, .60, .28, .88, .70), ("d", .12, .30, .085), ("d", .37, .76, .085), ("d", .60, .28, .085), ("d", .88, .70, .085)],
    [("l", .5, .07, .5, .93), ("l", .5, .24, .82, .24), ("l", .5, .50, .18, .50), ("l", .5, .76, .82, .76), ("d", .20, .22, .07)],
    [("l", .5, .07, .84, .5, .5, .93, .16, .5, .5, .07), ("d", .5, .5, .09)],
    [("l", .5, .16, .86, .80, .14, .80, .5, .16), ("d", .5, .14, .085), ("d", .86, .80, .085), ("d", .14, .80, .085), ("d", .5, .60, .06)],
    [("l", .16, .12, .84, .12), ("l", .16, .88, .84, .88), ("o", .5, .5, .20), ("l", .5, .12, .5, .30), ("l", .5, .70, .5, .88)],
    [("a", .5, .48, .37, 90, 360), ("l", .87, .48, .87, .86), ("d", .5, .48, .08)],
    [("o", .5, .40, .28), ("d", .70, .20, .095), ("l", .12, .90, .88, .90), ("l", .5, .68, .5, .90)],
    [("a", .44, .5, .37, 62, 298), ("a", .44, .5, .17, 62, 298), ("l", .44, .5, .93, .5), ("d", .80, .24, .07)],
    [("l", .5, .06, .5, .34), ("l", .5, .66, .5, .94), ("l", .06, .5, .34, .5), ("l", .66, .5, .94, .5)] + [("d", .5 + x * .25, .5 + y * .25, .055) for x in (-1, 1) for y in (-1, 1)],
    [("a", .30, .5, .33, 270, 450), ("a", .70, .5, .33, 90, 270), ("d", .5, .10, .07), ("d", .5, .90, .07)],
    [("l", .5, .08, .5, .92), ("a", .5, .28, .27, 0, 180), ("a", .5, .76, .27, 180, 360)],
    [("o", .5, .5, .27), ("l", .5, .23, .5, .77), ("d", .5, .07, .065), ("d", .5, .93, .065), ("l", .06, .5, .23, .5), ("l", .77, .5, .94, .5)],
    [("l", .18, .16, .84, .16, .84, .84), ("o", .40, .62, .23), ("d", .40, .62, .06)],
]
def atlas(path=None):
    """R = crisp stroke, G = glow, B = scan-line shading. Additive in game."""
    S = N * CELL; su = cairo.ImageSurface(cairo.FORMAT_A8, S, S); x = cairo.Context(su); x.set_line_cap(cairo.LINE_CAP_ROUND); x.set_line_join(cairo.LINE_JOIN_ROUND); x.set_source_rgba(0, 0, 0, 1)
    for i, g in enumerate(GLYPHS):
        x.save(); m = CELL * .17; x.translate((i % N) * CELL + m, (i // N) * CELL + m); x.scale(CELL - 2 * m, CELL - 2 * m); x.set_line_width(W_); G(x, g); x.restore()
    su.flush(); a = np.frombuffer(su.get_data(), np.uint8).reshape(S, su.get_stride())[:, :S].astype(np.float32) / 255; gl = np.zeros_like(a)
    for i in range(N * N):                                 # glow stays inside its cell
        r, c = (i // N) * CELL, (i % N) * CELL; t = a[r:r + CELL, c:c + CELL]; f = .55 * cv2.GaussianBlur(t, (0, 0), 6, borderType=cv2.BORDER_CONSTANT) + .55 * cv2.GaussianBlur(t, (0, 0), 16, borderType=cv2.BORDER_CONSTANT)
        e = np.minimum(np.minimum(np.arange(CELL), CELL - 1 - np.arange(CELL)) / 26.0, 1); gl[r:r + CELL, c:c + CELL] = f * e[None] * e[:, None]
    sc = .80 + .20 * (np.sin(np.arange(S) * TAU / 9) > -.2).astype(np.float32); core = a * sc[:, None]; img = np.stack([core, np.clip(gl, 0, 1), np.repeat(sc[:, None], S, 1)], -1)
    if path: cv2.imwrite(path, (img[..., ::-1] * 246).astype(np.uint8))
    return img
SW, SH, SBEND = 1.30, .84, 1.8                            # hologram size in metres, how it curves round the hero
def screen(path=None, n=1024):
    """The hologram the hero works while it boosts a building: a hall in elevation, a filling dial with chevrons, rising bars. R = line, G = glow and pane."""
    su = cairo.ImageSurface(cairo.FORMAT_A8, n, n); x = cairo.Context(su); x.scale(n / SW, n / SH); x.set_line_cap(cairo.LINE_CAP_BUTT); x.set_line_join(cairo.LINE_JOIN_MITER); x.set_source_rgba(0, 0, 0, 1)
    def ln(w, *p, close=False, fill=False):
        x.set_line_width(w); x.new_path(); x.move_to(*p[0]); [x.line_to(*q) for q in p[1:]]
        if close: x.close_path()
        x.fill() if fill else x.stroke()
    m, c = .035, .10; edge = [(m + c, m), (SW - m, m), (SW - m, SH - m - c), (SW - m - c, SH - m), (m, SH - m), (m, m + c)]; ln(.012, *edge, close=True)
    for p in ([(m, m + c + .10), (m, m + c), (m + c, m), (m + c + .16, m)], [(SW - m, SH - m - c - .10), (SW - m, SH - m - c), (SW - m - c, SH - m), (SW - m - c - .16, SH - m)], [(SW - m - .15, m), (SW - m, m), (SW - m, m + .13)], [(m + .15, SH - m), (m, SH - m), (m, SH - m - .13)]): ln(.034, *p)
    bx, by, w = .385, .69, .215                              # hall: steps, columns, roof, crystal on the ridge
    ln(.026, (bx - w - .05, by), (bx + w + .05, by)); ln(.018, (bx - w, by - .035), (bx + w, by - .035))
    for k in range(5): q = bx - w + .03 + k * (2 * w - .06) / 4; ln(.026, (q, by - .035), (q, by - .235))
    ln(.022, (bx - w - .02, by - .245), (bx + w + .02, by - .245)); ln(.026, (bx - w - .045, by - .265), (bx, by - .415), (bx + w + .045, by - .265), close=True); ln(0.0, (bx, by - .53), (bx + .042, by - .465), (bx, by - .40), (bx - .042, by - .465), close=True, fill=True)
    cx, cy, r = .955, .345, .175; x.set_line_width(.012); x.new_path(); x.arc(cx, cy, r + .035, 0, TAU); x.stroke(); x.set_line_width(.036); x.new_path(); x.arc(cx, cy, r, math.radians(-90), math.radians(180)); x.stroke()
    for k in range(3): q = cy + .095 - k * .068; ln(.030, (cx - .080, q), (cx, q - .066), (cx + .080, q))
    for k in range(8): q = .80 + k * .046; h = .030 + .0150 * k; ln(0.0, (q - .015, .703), (q + .015, .703), (q + .015, .703 - h), (q - .015, .703 - h), close=True, fill=True)
    for k in range(6):
        x.save(); x.translate(.185 + k * .076, .075); x.scale(.056, .056); x.set_line_width(.13); x.set_line_cap(cairo.LINE_CAP_ROUND); G(x, GLYPHS[(k * 5 + 3) % 16]); x.restore()
    su.flush(); a = np.frombuffer(su.get_data(), np.uint8).reshape(n, su.get_stride())[:, :n].astype(np.float32) / 255; px = n / SW, n / SH
    gl = .60 * cv2.GaussianBlur(a, (0, 0), .012 * px[0], sigmaY=.012 * px[1]) + .55 * cv2.GaussianBlur(a, (0, 0), .035 * px[0], sigmaY=.035 * px[1])
    pane = np.zeros((n, n), np.uint8); cv2.fillPoly(pane, [np.array([(p * px[0], q * px[1]) for p, q in edge], np.int32)], 255); pane = cv2.GaussianBlur(pane.astype(np.float32) / 255, (0, 0), 1.2); rows = .84 + .16 * (np.sin(np.arange(n) * TAU / 12) > -.2).astype(np.float32)
    fall = .62 + .38 * np.abs(np.linspace(-1, 1, n, dtype=np.float32)) ** 1.6; g = np.clip(np.maximum(gl, 0) + pane * fall[None] * .50, 0, 1) * rows[:, None]; e = np.minimum(np.minimum(np.arange(n), n - 1 - np.arange(n)) / 12.0, 1).astype(np.float32); g *= e[None] * e[:, None]
    img = np.stack([a * (.86 + .14 * (rows > .9)[:, None]), g, np.zeros_like(a)], -1)
    if path: cv2.imwrite(path, (np.clip(img, 0, 1)[..., ::-1] * 255 + .5).astype(np.uint8))
    return img
def panel(mount, cols=8):
    """Curved pane around its mount, Y up, facing the player's side: vertices and UVs, two rows."""
    V, U = [], []
    for j in (0, 1):
        for i in range(cols + 1): a, b = i / cols, j; px_, py = (a - .5) * SW, (b - .5) * SH + .05; V.append((mount[0] + px_, mount[1] + py, mount[2] - .025 - px_ * px_ / (2 * SBEND))); U.append((a, b))
    return V, [(i, i + 1, i + cols + 2, i + cols + 1) for i in range(cols)], U
def cards():
    """(centre, half-size, glyph, phase) in book space for the +X side; mirrored for the other. Bigger near the crystal, two depths for parallax."""
    o = []; rows = [(1.44, .42, .215, -.80), (1.34, .86, .205, -.74), (1.00, .53, .225, -.84), (.86, .95, .195, -.75), (.55, .72, .160, -.80)]
    for i, (z, x, h, y) in enumerate(rows): o.append((Vector((x, y, z)), h, i, i * .17 % 1))
    return o
