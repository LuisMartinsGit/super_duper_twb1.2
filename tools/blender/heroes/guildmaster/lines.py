"""lines.py: what is painted on the Guildmaster by hand. surface() knows PLACES (his face, his hair, the trims of his clothes), draw() knows CHARTS (ironwork,
coins, the border of the cloak, the grooves in which his light runs). Widths are metres as the game draws him. A.ph is the phase of the glow: 0 at the door of
the vault, 1 at the gold, so its pulse climbs.

His script is a merchant's tally: small cubes in rows, as many as the number says. It stands on the three drawers: three, six and nine. The sign of his sect, a
cube on one corner, is on the gold, the staff, the greaves, the cloak's back and the case of arms.
"""
import math, random
import numpy as np
from mathutils import Vector
import model
from figure import figure
from kit import shapes as K
from kit.paint import cairo, inset, smooth, TAU
from model import BEARD_LOW, BEARD_UP, DRAWN, HAIR


# ------------------------------------------------------------------ painted by place
def into(q, m, bone):
    """The texels of a mask in the rest pose of a bone, in the metres of the 1.80 m man."""
    M = np.array(model.pose("bake")[bone].inverted()); P = q.P[m]; return (P @ M[:3, :3].T + M[:3, 3]) / DRAWN


def bent(k, x): return np.interp(x, [a for a, _ in k], [b for _, b in k])
def spot(x, y, at, r): return np.exp(-((x - at[0]) / r[0]) ** 2 - ((y - at[1]) / r[1]) ** 2)
def stripe(z, at, half): return smooth(half, half * .45, np.abs(z - at))


def surface(h, q):
    """Broad light goes into q.V, under the brush. What has to stay sharp comes back as `late`, on top of it."""
    V, late = q.V, np.zeros_like(q.V); part = np.array([c["part"] for c in q.CH] + [""])[q.ID]; rs = np.random.default_rng(7)
    face(V, late, q, part); hair(V, late, q, part, rs)
    for c in q.CH:                                            # his eyes: a dark iris, the pupil, one spark
        if c["name"] == "eye_L.side":
            yy, xx, u, v = q.at(c); r = v / DRAWN; a = u / c["w"] * TAU; V[yy, xx] = .50; t = np.full(len(yy), .62); t -= .10 * smooth(.0070, .0100, r); t = np.where(r < .0060, .24 + .10 * smooth(.6, -.8, np.sin(a)), t); t = np.where((r > .0052) & (r < .0064), .13, t); t = np.where(r < .0024, .09, t); x, y = r * np.cos(a), r * np.sin(a); t = np.where(np.hypot(x + .0022, y - .0010) < .0011, .90, t); late[yy, xx] = t - .50
        if c["name"] == "door.side": yy, xx, u, v = q.at(c); f = v > c["v"][5]; V[yy[f], xx[f]] *= .52                                                              # the inside of the door is dark iron
        if c["name"] == "frame.side": yy, xx, u, v = q.at(c); f = v < c["v"][1]; V[yy[f], xx[f]] *= .45                                                               # the inner wall of the round opening
    # trims of his clothes: the wide sleeves end in a light band, the cuffs and the boots in a dark one
    D = model.pose("bake"); J = lambda n: Vector(figure().joint[f"{n}____head"]) * DRAWN
    for S, end in (("R", .30), ("L", .62)):
        e, w = (np.array(D[b] @ J(f"{n}.{S}")) for b, n in ((f"forearm_{S}", "lowerarm01"), (f"hand_{S}", "wrist"))); ax = w - e; m = part == "robe"; t = (q.P[m] - e) @ ax / (ax @ ax); far = np.linalg.norm(q.P[m] - e - np.clip(t, 0, 1)[:, None] * ax, axis=1); on = far < .16; l = late[m]; l += on * (.20 * smooth(.045, .030, np.abs(t - end + .085)) - .07 * stripe(t, end - .150, .012)); late[m] = l
        if S == "L": m = part == "under_L"; t = (q.P[m] - e) @ ax / (ax @ ax); l = late[m]; l -= .16 * smooth(.875, .885, t) - .12 * stripe(t, .865, .012); late[m] = l
    m = part == "boot_L"; z = into(q, m, "shin_L")[:, 2]; l = late[m]; l += .13 * smooth(.462, .466, z) + .06 * (stripe(z, .300, .006) + stripe(z, .270, .006)); late[m] = l
    return dict(late=late)


def face(V, late, q, part):
    """A man of forty: brows, a calm look from under them, a strong nose. His mouth is a line between moustache and beard."""
    m = part == "face"; x, y, z = into(q, m, "head").T; ax = np.abs(x); front = smooth(-.085, -.105, y); own = (.555 + .105 * smooth(1.570, 1.735, z) - .11 * (ax / .075) ** 2 - .45 * x) * (1 - .34 * (1 - np.clip(q.AO[m], 0, 1) ** .8)); v = own + (V[m] - own) * .12          # light by place: the few triangles of a game's face shade it in patches
    v *= 1 - front * (.34 * spot(ax, z, (.0310, 1.6880), (.0170, .0105)) + .17 * spot(ax, z, (.0470, 1.6400), (.0120, .0200)) + .20 * np.exp(-((ax - .0140) / .0045) ** 2) * smooth(1.632, 1.645, z) * smooth(1.694, 1.680, z) + .16 * spot(ax, z, (.0, 1.6320), (.0140, .0050)))
    v += front * (.050 * np.exp(-(x / .0050) ** 2) * smooth(1.636, 1.648, z) * smooth(1.704, 1.690, z) + .035 * spot(x, z, (0, 1.7350), (.038, .0170)) + .045 * spot(ax, z, (.0400, 1.6620), (.0130, .0070)))
    top = bent(BEARD_UP, y); top = np.where(y < -.125, 1.5985 + (top - 1.5985) * smooth(.017, .032, ax), top); near = np.minimum.reduce([top - z, z - bent(BEARD_LOW, y), -.050 - y, .0765 - ax]); v *= 1 - .34 * smooth(-.0110, .0010, near) - .14 * smooth(-.0080, .0010, z - bent(HAIR, y))          # stubble round beard and hair
    v *= 1 - .18 * smooth(1.575, 1.545, z); dark = np.zeros(len(x))
    zb = 1.7040 + .0034 * np.sin(np.pi * np.clip((ax - .012) / .036, 0, 1)) - .0070 * smooth(.038, .054, ax); th = .0046 * smooth(.0085, .0150, ax) * (1 - .55 * smooth(.032, .0520, ax)); grain = .5 + .5 * np.sin(x * 5200 + z * 3600 * np.sign(x)); dark = np.maximum(dark, (.78 + .16 * grain) * smooth(1.1, .45, np.abs(z - zb) / np.maximum(th, 1e-4)) * smooth(.0090, .0120, ax) * smooth(.0520, .0460, ax))          # brows
    zu = 1.6863 - .0024 * ((ax - .0315) / .0100) ** 2; dark = np.maximum(dark, .90 * smooth(.0026, .0010, np.abs(z - zu - .0006)) * smooth(.0135, .0120, np.abs(ax - .0318))); dark = np.maximum(dark, .34 * stripe(z, zu + .0066, .0016) * smooth(.0130, .0090, np.abs(ax - .0310)))                                  # the lid's edge, and its fold
    zl = 1.6782 + .0017 * ((ax - .0320) / .0100) ** 2; dark = np.maximum(dark, .30 * stripe(z, zl - .0008, .0014) * smooth(.0120, .0090, np.abs(ax - .0320))); dark = np.maximum(dark, .20 * stripe(z, zl - .0085 - .10 * np.abs(ax - .034), .0022) * smooth(.0150, .0080, np.abs(ax - .0300)))
    dark = np.maximum(dark, .80 * spot(ax, z, (.0072, 1.6335), (.0034, .0020)) * (y < -.13)); dark = np.maximum(dark, .85 * stripe(z, 1.6078, .0022) * smooth(.0230, .0180, ax)); dark = np.maximum(dark, .26 * smooth(1.5975, 1.5995, z) * smooth(1.6070, 1.6055, z) * smooth(.0220, .0170, ax))
    dark = np.maximum(dark, .20 * np.exp(-((ax - .0042) / .0012) ** 2) * smooth(1.697, 1.701, z) * smooth(1.714, 1.709, z)); [np.maximum(dark, a * stripe(z, at + .0016 * np.cos(x * 90), .0015) * smooth(.036, .024, ax), out=dark) for at, a in ((1.7265, .16), (1.7375, .12))]
    V[m] = .56; late[m] = v - .56 + front * (dark * (.105 - v) + .10 * spot(ax, z, (.0315, 1.6950), (.0100, .0028)))          # a stroke of the brush is 6 cm long: on a face it would drag his eyes over his cheeks


def hair(V, late, q, part, rs):
    """Combed: strands that run to the knot, strands that run down the beard, a soft shine across them."""
    noise = lambda n, k: np.interp(np.linspace(0, 1, 4096), np.linspace(0, 1, n), rs.normal(0, 1, n))[(k % 1 * 4095).astype(int)]
    m = part == "hair"; x, y, z = into(q, m, "head").T; a = np.arctan2(x, -(y - .030)) / TAU + .5; r = np.hypot(x, y - .030); late[m] += .040 * noise(170, a) * smooth(.015, .05, r) + .022 * noise(420, a); V[m] += .055 * np.exp(-((z - 1.785 + .10 * (y + .05)) / .012) ** 2)
    m = part == "beard"; x, y, z = into(q, m, "head").T; a = (x / (1 - 3.2 * np.clip(1.600 - z, 0, .06)) * 4.2 + .5); late[m] += .034 * noise(110, a) + .022 * noise(300, a); V[m] += .030 * np.exp(-((z - 1.588) / .012) ** 2)


# ------------------------------------------------------------------ signs
def tally(A, layer, c, n, p, size, a=1.0, flip=1, hollow=False):
    """A number as small cubes in rows of three, the rest on top, a line under them."""
    s = size / 3.6; rows = [3] * (n // 3) + ([n % 3] if n % 3 else []); y = p[1] - size / 2 + s * .5
    A.line(layer, c, [(p[0] - size * .52, y - s * .35 * 1), (p[0] + size * .52, y - s * .35)], s * .22, a)
    for j, k in enumerate(rows):
        for i in range(k): box(A, layer, c, (p[0] + (i - (k - 1) / 2) * s * 1.22, y + s * .45 + j * s * 1.22), s * .92, a, hollow)


def box(A, layer, c, p, s, a=1.0, hollow=False):
    x = A.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.new_path(); x.rectangle(p[0] - s / 2, p[1] - s / 2, s, s)
    if hollow: x.set_line_width(s * .20); x.stroke()
    else: x.fill()


def clear(A, layer, c, p, s, a=1.0):
    """Takes a box out of a layer again: what stands raised lies in no shadow."""
    x = A.on(layer, c); x.set_operator(cairo.OPERATOR_DEST_OUT); x.set_source_rgba(0, 0, 0, a); x.new_path(); x.rectangle(p[0] - s / 2, p[1] - s / 2, s, s); x.fill(); x.set_operator(cairo.OPERATOR_OVER)


def area(A, layer, c, pts, a=1.0): x = A.on(layer, c); x.set_source_rgba(0, 0, 0, a); x.new_path(); x.move_to(*pts[0]); [x.line_to(*p) for p in pts[1:]]; x.close_path(); x.fill()


def cube_sign(A, layer, c, p, r, a=1.0, w=.010):
    """The sign of his sect: a cube on one corner, a hexagon with three lines in it."""
    h = [(p[0] + r * math.sin(TAU * i / 6), p[1] + r * math.cos(TAU * i / 6)) for i in range(6)]; A.line(layer, c, h, w, a, True); [A.line(layer, c, [p, h[i]], w, a) for i in (1, 3, 5)]


def blocks(A, c, u0, u1, v0, size, a=.5, mark=1):
    """Tumbling blocks: a row of cubes on their corners, as on Roman floors and on Japanese cloth. Their left and right sides are painted, the top stays."""
    w = size * math.sqrt(3) / 2; n = max(int((u1 - u0) / (2 * w)), 1); w = (u1 - u0) / n / 2; s = size
    for i in range(n): u = u0 + (2 * i + 1) * w; m = v0 + s; area(A, "light", c, [(u, m), (u, m - s), (u - w, m - s / 2), (u - w, m + s / 2)], a * .55 * mark); area(A, "light", c, [(u, m), (u - w, m + s / 2), (u, m + s), (u + w, m + s / 2)], a * 1.0 * mark); area(A, "dark", c, [(u, m), (u, m - s), (u + w, m - s / 2), (u + w, m + s / 2)], a * .55)


def frame(A, c, d, w, layer="light", a=.5): A.line(layer, c, [(d, d), (c["w"] - d, d), (c["w"] - d, c["h"] - d), (d, c["h"] - d)], w, a, True)


def coin_face(A, c):
    """A round coin with a square hole, as Japan's: a rim, the hole, a square struck round it."""
    m = (c["w"] / 2, c["h"] / 2); r = c["w"] / 2; box(A, "dark", c, m, r * .46, 1.0); box(A, "light", c, m, r * .64, .60, True); A.dot("dark", c, m, r * .82, .42, r * .06); A.dot("light", c, m, r * .91, .55, r * .08)


def ingot(A, c, a=1.0, sign=True, beads=0):
    """One side of a cube of gold: struck like a coin, a raised square in a sunk frame, and on it the sign of his sect. beads: how many small cubes stand in a
    row on each side of the frame, as on the edge of a coin; the tally of a whole ingot."""
    s = c["w"]; m = (s / 2, s / 2); f = lambda k, d=0: [(s * k + d, s * k - d), (s - s * k + d, s * k - d), (s - s * k + d, s - s * k - d), (s * k + d, s - s * k - d)]; o, i = (.128, .292) if beads else (.155, .265); x = A.on("dark", c); x.set_source_rgba(0, 0, 0, (.40 if beads else .26) * a); x.new_path()
    for q in (f(o), f(i)[::-1]): x.move_to(*q[0]); [x.line_to(*p) for p in q[1:]]; x.close_path()
    x.fill(); A.line("dark", c, f(o), s * .022, .66 * a, True); A.line("light", c, f(o - .021), s * .014, .60 * a, True); A.line("light", c, f(i), s * .022, .78 * a, True); A.line("dark", c, f(i + .020), s * .010, .45 * a, True)
    if beads:
        k, z = (o + i) / 2 + .002, s * .060
        for n in range(4 * beads):                            # one after the other round the frame, no two at a corner
            q, t = divmod(n, beads); u = k + (1 - 2 * k) * t / beads; p = ((u, k), (1 - k, u), (1 - u, 1 - k), (k, 1 - u))[q]; at = (s * p[0], s * p[1]); box(A, "dark", c, (at[0] + z * .15, at[1] - z * .15), z * 1.12, .60 * a); clear(A, "dark", c, at, z, .92); box(A, "light", c, at, z * .92, .62 * a)
    if sign: r, w = (.158, .024) if beads else (.125, .018); beads and cube_sign(A, "light", c, (m[0] + s * .013, m[1] - s * .013), s * r, .55 * a, s * w * .8); cube_sign(A, "dark", c, m, s * r, .74 * a if beads else .62 * a, s * w)


# ------------------------------------------------------------------ drawn on the charts
AETHER = True                                                 # phase3.py turns the lines of phase 3 off once, to measure what they changed


def draw(A, C):
    g = lambda n: C[n]; rnd = random.Random(11); L, W = "light", "dark"
    cloth(A, C, g, rnd, L, W); metal(A, C, g, rnd, L, W); chest(A, C, g, rnd, L, W)
    if AETHER: aether(A, g, W)
    for c in C.values():                                      # small scratches on every larger piece of metal
        if c["mat"] in ("brass", "gold", "steel", "iron") and c["w"] * c["h"] > .05 and c.get("kind") in ("crate", "lathe", "plate", "drape"):
            for _ in range(int(c["w"] * c["h"] * 30)): u, q, t, l = rnd.uniform(.05, .95) * c["w"], rnd.uniform(.05, .95) * c["h"], rnd.uniform(0, TAU), rnd.uniform(.015, .055); A.line(L if rnd.random() < .6 else W, c, [(u, q), (u + math.cos(t) * l, q + math.sin(t) * l)], .0035, .24)


def aether(A, g, W):
    """Lines of light that came with the colour, phase 3. The camera sees them from the front as well, where the grooves behind him are hidden: the light flows
    round the foot of the gold, stands in the gear on his belt that carries the vault, and under the cube of his staff. One more ring waits behind the round door."""
    def ring(c, v, w, ph): A.line(W, c, [(0, v), (c["w"], v)], w * 2.2, .85); A.ph = ph; A.line("neon", c, [(0, v), (c["w"], v)], w, 1)
    c = g("seat.side"); ring(c, (c["v"][2] + c["v"][3]) / 2, .013, (.64, .70)); c = g("staff_neck.side"); ring(c, (c["v"][1] + c["v"][2]) / 2, .011, (.90, 1)); c = g("well.side"); ring(c, c["h"] * .91, .016, (0, .05))
    c = g("regulatorcase.cap-1"); r = c["w"] / 2; A.dot(W, c, (r, r), r * .80, .85, .015); A.ph = (.45, .55); A.dot("neon", c, (r, r), r * .80, 1, .0065)


def cloth(A, C, g, rnd, L, W):
    # the cloak: a woven border that follows its whole hem. Above it nothing: that is the calm area
    c = g("cloak.side"); w = c["w"]; [A.line(L, c, [(0, v), (w, v)], t, a) for v, t, a in ((.018, .012, .70), (.128, .012, .70), (.150, .005, .45))]; A.line(W, c, [(0, .073), (w, .073)], .092, .30); blocks(A, c, 0, w, .031, .042, .72); r = .155; o = (c["t"], .375); wide = lambda p: (o[0] + (p[0] - o[0]) / c["squeeze"], p[1])
    for k, t, a in ((1, .013, .40), (.80, .006, .28)): h = [(o[0] + r * k * math.sin(TAU * i / 6), o[1] + r * k * math.cos(TAU * i / 6)) for i in range(6)]; A.line(L, c, [wide(p) for p in h], t, a, True); [A.line(L, c, [wide(o), wide(h[i])], t, a) for i in (1, 3, 5)]          # low on his back, under the vault, the sign of his house
    # the pleated skirt: a dark line in every valley, a light hem
    c = g("skirt.side"); w = c["w"]; [A.fade(W, c, [(w * (i + .5) / 22, c["h"] * t) for t in (0, .33, .66, 1)], .010, .55, .15) for i in range(22)]; A.line(L, c, [(0, .030), (w, .030)], .011, .42); A.line(W, c, [(0, .052), (w, .052)], .006, .45)
    c = g("strip_0.face"); p = c["poly"]; A.line(L, c, inset(p, .013), .0045, .34, True); A.line(W, c, [(c["w"] / 2, .03), (c["w"] / 2, c["h"])], .007, .55); [A.rivet(c, (c["w"] / 2, c["h"] - v), .009, .8) for v in (.050, .125)]
    c = g("striptip_0.face"); p = c["poly"]; A.line(W, c, inset(p, .016), .005, .55, True); A.rivet(c, (c["w"] / 2, c["h"] * .55), .010, .8)
    c = g("sash.side"); w, h = c["w"], c["h"]; n = 26
    for i in range(n):                                        # squares within squares, woven
        u = (i + .5) / n * w; [box(A, L, c, (u, h * .5), s, a, True) for s, a in ((.046, .50), (.020, .46))]; A.line(L, c, [(u + w / n / 2, .030), (u + w / n / 2, h - .030)], .004, .22)
    [A.line(L, c, [(0, v), (w, v)], .006, .34) for v in (.018, h - .018)]
    c = g("cord.side"); w, h = c["w"], c["h"]; n = 88; [A.line(W, c, [(i / n * w - .006, 0), (i / n * w + .010, h)], .006, .62) for i in range(n + 1)]
    for n in ("lapel_over", "lapel_under"):
        c = g(f"{n}.side"); w, h = c["w"], c["h"]; k = .30 if n.endswith("over") else .35; [A.line(W, c, [(0, v), (w, v)], t, a) for v, t, a in ((h * .10, .004, k), (h * .90, .004, k))]
        if n.endswith("over"): [A.fade(W, c, [(w * (u + d * t), h * (.16 + .68 * t)) for t in (0, .33, .66, 1)], .006, .02, .30) for u, d in ((.30, .05), (.42, .06), (.55, .05), (.63, .07), (.72, .05), (.80, .06), (.88, .05))]          # soft folds, drawn to the knot
    c = g("strap.side"); w, h = c["w"], c["h"]; [A.line(W, c, [(0, v), (w, v)], .004, .6) for v in (.009, h - .009)]; [A.rivet(c, (u, h / 2), .008, .8) for u in np.arange(.06, w - .04, .085)]
    # fur: locks, dark between them, light at their tips. v runs from the tips up to the neck
    c = g("fur.side"); w, h = c["w"], c["h"]
    for _ in range(520):
        u, v, l = rnd.uniform(0, w), rnd.uniform(.10, .95) * h, rnd.uniform(.35, .75) * h; s = rnd.uniform(-.012, .012); dark = rnd.random() < .55; A.fade(W if dark else L, c, [(u + s * t * t, max(v - l * t, 0)) for t in (0, .33, .66, 1)], rnd.uniform(.0035, .0065), *((.42, .0) if dark else (.10, .72)))
    A.line(W, c, [(0, h * .97), (w, h * .97)], .016, .45)
    c = g("neckband.isle0"); [A.line(W, c, [(0, v * c["h"]), (c["w"], v * c["h"])], .003, .15) for v in (.3, .6)]


def metal(A, C, g, rnd, L, W):
    # brass on his legs and arms
    c = g("greave_L.side"); w, h = c["w"], c["h"]; frame(A, c, .016, .006, W, .60); frame(A, c, .025, .004, L, .45); A.line(L, c, [(w / 2, .05), (w / 2, h * .62)], .007, .50); A.line(W, c, [(w / 2 + .007, .05), (w / 2 + .007, h * .62)], .005, .55); cube_sign(A, W, c, (w / 2, h * .80), .034, .72, .006); [A.line(W, c, [(w * .22, h * v), (w / 2, h * (v - .05)), (w * .78, h * v)], .006, .55) for v in (.66, .62)]
    c = g("instep_L.side"); A.line(W, c, [(.02, c["h"] / 2), (c["w"] - .02, c["h"] / 2)], .005, .5)
    c = g("bracer.side"); w, v = c["w"], c["v"]
    for k, a in ((2, .6), (3, .5), (4, .6), (5, .5), (6, .6), (8, .6)): A.line(W, c, [(0, v[k]), (w, v[k])], .007, a)
    n = 18; m = (v[3] + v[4]) / 2; [A.line(W, c, [((i + .5) / n * w, v[3] + .022), ((i + .5) / n * w, v[4] - .022)], .005, .50) for i in range(n)]; [A.line(L, c, [((i + .5) / n * w + .006, v[3] + .022), ((i + .5) / n * w + .006, v[4] - .022)], .004, .30) for i in range(n)]
    c = g("dial.cap-1"); r = c["w"] / 2; [A.line(W, c, [(r + math.cos(a) * r * .56, r + math.sin(a) * r * .56), (r + math.cos(a) * r * .74, r + math.sin(a) * r * .74)], .0030, .85) for a in [TAU * i / 12 for i in range(12)]]; A.line(W, c, [(r, r), (r + r * .40, r + r * .32)], .0045, .95); A.dot(W, c, (r, r), .0045, .95)
    # his belt, clasp and chain
    c = g("regulator.face"); r = c["r"]; o = (r, r); A.dot(W, c, o, c["ri"] * .94, .55, .005); [A.dot(W, c, (r + math.cos(TAU * i / 10) * c["ri"] * .80, r + math.sin(TAU * i / 10) * c["ri"] * .80), .0055, .8) for i in range(10)]
    c = g("regulatorcase.cap-1"); r = c["w"] / 2; A.dot(W, c, (r, r), r * .80, .6, .005); [A.line(W, c, [(r + math.cos(a) * r * .82, r + math.sin(a) * r * .82), (r + math.cos(a) * r * .95, r + math.sin(a) * r * .95)], .004, .7) for a in [TAU * i / 24 for i in range(24)]]
    c = g("claspgear.face"); r = c["r"]; A.dot(W, c, (r, r), c["ri"] * .92, .55, .005)
    c = g("link_0.face"); A.line(W, c, inset(c["poly"], .013), .004, .6, True); c = g("chain.side"); n = int(c["w"] / .020); [A.line(W, c, [(i / n * c["w"], 0), (i / n * c["w"] + .006, c["h"])], .005, .65) for i in range(n)]
    c = g("coin_00.face"); coin_face(A, c); c = g("leaf_R0.face"); w, h = c["w"], c["h"]; A.line(W, c, [(.004, h / 2), (w - .006, h / 2)], .0035, .65); [A.line(W, c, [(w * u, h / 2), (w * u + .010, h / 2 + d)], .0020, .35) for u in (.22, .38, .54, .70) for d in (-.009, .009)]          # a leaf has a rib
    # his shoulder: tiles from the ridge down to the eaves
    c = g("eave_R.side"); w, h = c["w"], c["h"]; [A.line(W, c, [(u, 0), (u, h)], .007, .70) for u in np.linspace(w * .06, w * .96, 9)]; [A.line(L, c, [(u + .007, 0), (u + .007, h)], .004, .34) for u in np.linspace(w * .06, w * .96, 9)]; [A.line(W, c, [(0, h * v), (w, h * v)], .005, .45) for v in (.16, .30, .70, .84)]
    # hair and moustache
    c = g("knot.side"); n = 26; [A.line(rnd.choice((L, W, W)), c, [(i / n * c["w"], 0), ((i + rnd.uniform(.5, 2.0)) / n * c["w"], c["h"])], .003, rnd.uniform(.15, .45)) for i in range(n)]; c = g("moustache_L.side"); [A.line(rnd.choice((L, W)), c, [(0, v * c["h"]), (c["w"], v * c["h"])], .0020, .25) for v in np.linspace(.06, .94, 9)]
    # his staff
    c = g("staff_wood.side"); w = c["w"]; v = c["v"]
    for i in range(4): k = v[2 + 3 * i]; A.line(W, c, [(0, k), (w, k)], .010, .70); [A.line(L, c, [(0, k + d), (w, k + d)], .005, .50) for d in (-.017, .017)]
    A.line(L, c, [(0, v[-1] - .100), (w, v[-1] - .100)], .007, .6); A.line(L, c, [(0, v[-1] - .120), (w, v[-1] - .120)], .004, .5)
    c = g("staff_neck.side"); [A.line(W, c, [(0, c["v"][k]), (c["w"], c["v"][k])], .005, .6) for k in (1, 2, 3)]; c = g("staff_cog.face"); r = c["r"]; A.dot(W, c, (r, r), c["ri"] * .94, .5, .005)
    for n in ("staff_cube", "pendant", "regulatorcube", "claspcube"):
        for t in ("up", "down"): ingot(A, g(f"{n}.{t}"), 1.0, n == "staff_cube", 5 if n == "staff_cube" else 0)


def chest(A, C, g, rnd, L, W):
    """The vault: ironwork like a merchant's sea chest, and the grooves in which light climbs from the door to the gold."""
    c = g("room.back"); w, h = c["w"], c["h"]; m = (w / 2, h * .445); e = .115
    for x in (-1, 1):                                         # corner irons with a scroll
        for y in (-1, 1):
            q = (w / 2 + x * (w / 2 - e), h / 2 + y * (h / 2 - .035)); A.line(L, c, [(q[0], q[1] - y * .150), (q[0], q[1]), (q[0] - x * .130, q[1])], .016, .30); A.dot(L, c, (q[0] - x * .052, q[1] - y * .060), .026, .34, .009); [A.rivet(c, p, .011, .7) for p in ((q[0], q[1] - y * .140), (q[0], q[1]), (q[0] - x * .120, q[1]))]
    A.dot(W, c, m, .345, .70, .030)
    for x in (-.045, .045): A.ph = (.12, .40); A.groove(c, [(w / 2 + x, h * .445 + .325), (w / 2 + x, h)], .022, a=1, a1=1)
    c = g("room.front"); frame(A, c, .13, .010, L, .16)       # behind his head: nothing that asks for attention
    c = g("room.flank"); w, h = c["w"], c["h"]; [A.line(L, c, [(0, h * v), (w, h * v)], .024, .22) for v in (.30, .62)]; [A.rivet(c, (w * u, h * v), .011, .6) for v in (.30, .62) for u in (.24, .42, .60, .78)]
    for t in ("wide", "narrow"): c = g(f"post_0.{t}"); w, h = c["w"], c["h"]; frame(A, c, .018, .005, W, .55); [A.rivet(c, (w / 2, v), .011, .8) for v in np.linspace(.09, h - .16, 7)]
    for n in ("band_0", "band_1"):
        for t in ("long", "rear", "short"): c = g(f"{n}.{t}"); w, h = c["w"], c["h"]; k = 6 if t == "short" else 9; [A.rivet(c, ((i + .5) / k * w, h / 2), .013, .9) for i in range(k)]; [A.line(W, c, [(0, v), (w, v)], .004, .5) for v in (.012, h - .012)]
    for n in ("lid", "lidplate"):
        for t in ("long", "rear", "short"):
            c = g(f"{n}.{t}"); w, h = c["w"], c["h"]; k = int(w / .060)
            if n == "lid": [box(A, L, c, ((i + .5) / k * w, h / 2), .026, .42, True) for i in range(k) if t != "rear" or abs((i + .5) / k * w - w / 2) > .10]
            else: [A.line(W, c, [(0, v), (w, v)], .005, .5) for v in (.012, h - .012)]
            if t == "rear": [(setattr(A, "ph", (.42, .50)), A.groove(c, [(w / 2 + x, 0), (w / 2 + x, h)], .022, a=1, a1=1)) for x in (-.045, .045)]
    c = g("band_1.rear"); [(setattr(A, "ph", (.38, .42)), A.groove(c, [(c["w"] / 2 + x, 0), (c["w"] / 2 + x, c["h"])], .022, a=1, a1=1)) for x in (-.045, .045)]
    c = g("lid.top"); frame(A, c, .030, .006, L, .40); [(setattr(A, "ph", (.48, .50)), A.groove(c, [(c["w"] / 2 + x, c["h"] - .08), (c["w"] / 2 + x, c["h"])], .022, a=1, a1=1)) for x in (-.045, .045)]; c = g("lidplate.top"); w, h = c["w"], c["h"]; frame(A, c, .022, .006, W, .55)
    for x in (-.045, .045): A.ph = (.52, .64); A.groove(c, [(w / 2 + x, h), (w / 2 + x, h / 2)], .022, a=1, a1=1)
    c = g("seat.side"); w, v = c["w"], c["v"]; [A.line(W, c, [(0, v[k]), (w, v[k])], .007, .55) for k in (1, 3, 4, 6)]; A.line(L, c, [(0, v[2]), (w, v[2])], .006, .35)
    for i in range(3): u = (i + .5) / 3 * w; A.ph = (.70, .96); A.groove(c, [(u, v[3] + .014), (u, v[4] - .012)], .024, a=.9, a1=1)
    A.line(W, c, [(0, v[7] - .022), (w, v[7] - .022)], .026, .85); A.ph = (.97, 1); A.line("neon", c, [(0, v[7] - .022), (w, v[7] - .022)], .012, 1)
    # the door: a ring that glows, a dial of tallies round the wheel
    c = g("door.side"); w, v = c["w"], c["v"]; at = lambda a, d: (a / TAU * w, d); A.line(W, c, [(0, v[1] - .012), (w, v[1] - .012)], .024, .85); A.ph = (0, .10); A.line("neon", c, [(0, v[1] - .012), (w, v[1] - .012)], .012, 1)
    A.line(W, c, [(0, v[2] + .010), (w, v[2] + .010)], .006, .6); A.line(L, c, [(0, v[3] - .008), (w, v[3] - .008)], .006, .5); [A.line(L, c, [(i / 48 * w, v[2] + .013), (i / 48 * w, v[2] + (.029 if i % 6 else .044))], .0075 if i % 6 else .013, 1) for i in range(48) if i % 6 != 3]          # gold inlay in the enamel: a tick for every coin, a long one between two bolts
    for d, t, k, q in ((.012, .009, .55, L), (.021, .006, .7, W), (.118, .006, .45, W), (.126, .005, .40, L)): A.line(q, c, [(0, v[7] + d), (w, v[7] + d)], t, k)          # its inside: a rim, and a ring round the gear that draws the bars
    [A.rivet(c, ((i + .75) / 6 * w, v[7] + .050), .013, .8) for i in range(6)]
    [A.line(W, c, [(i / 5 * w + d, .020), (i / 5 * w + d, .085)], .006, .35) for i in range(5) for d in (w * .1,)]; A.line(W, c, [(0, .088), (w, .088)], .005, .45)
    c = g("frame.side"); w, v = c["w"], c["v"]; k = 4; [A.rivet(c, ((i + .5) / k * w, (v[1] + v[2]) / 2), .012, .85) for i in range(k)]; [A.line(W, c, [(0, v[q]), (w, v[q])], .006, .5) for q in (1, 2)]
    c = g("doorarm.side"); A.line(W, c, [(.02, c["h"] / 2), (c["w"] - .02, c["h"] / 2)], .006, .5); c = g("doorhub.side"); A.line(W, c, [(0, c["v"][2]), (c["w"], c["v"][2])], .006, .6)
    # three drawers with their numbers, a panel round each, a plate behind the knob
    for j in range(3): c = g(f"drawer_{j}.face"); w, h = c["w"], c["h"]; frame(A, c, .020, .007, W, .75); frame(A, c, .029, .005, L, .42); tally(A, L, c, 3 * j + 3, (w * .24, h * .50), .062, .62); tally(A, L, c, 3 * j + 3, (w * .76, h * .50), .062, .62); A.dot(L, c, (w / 2, h / 2), .034, .30); A.dot(W, c, (w / 2, h / 2), .034, .6, .005)
    c = g("case.side"); w, v = c["w"], c["v"]; A.line(W, c, [(w * .5, v[1]), (w * .5, v[2])], .007, .7); [A.line(L, c, [(w * .5 - .012, z), (w * .5 + .012, z)], .004, .5) for z in np.arange(v[1] + .08, v[2] - .05, .026)]; [cube_sign(A, L, c, (w * u, (v[1] + v[2]) / 2), .055, .42, .008) for u in (0, .25, .75, 1)]
    c = g("backpad_R.side"); w, h = c["w"], c["h"]; [A.line(W, c, [(w * u, 0), (w * u, h)], .010, .75) for u in (.17, .335, .5, .665, .83)]; [A.line(L, c, [(w * u + .010, 0), (w * u + .010, h)], .005, .30) for u in (.17, .335, .5, .665, .83)]          # quilted, so that it stays soft
    c = g("yoke_R.side"); w, h = c["w"], c["h"]; [A.line(W, c, [(x, 0), (x, h)], .004, .6) for x in (.012, w - .012)]; [A.line(L, c, [(x, 0), (x, h)], .012, .55) for x in (0, w)]; [A.rivet(c, (w / 2, h - y), .011, .9) for y in (.030, .070)]; box(A, L, c, (w / 2, h * .50), w * .62, .7, True)          # two rivets on the wall, a buckle over his shoulder
    c = g("ramhead.cap-1"); r = c["w"] / 2; A.dot(W, c, (r, r), r * .72, .6, .005); A.line(W, c, [(r * .55, r * .55), (r * 1.45, r * 1.45)], .007, .85); c = g("doorgear.face"); r = c["r"]; A.dot(W, c, (r, r), c["ri"] * .92, .6, .006); [A.dot(W, c, (r + math.cos(TAU * i / 6) * c["ri"] * .68, r + math.sin(TAU * i / 6) * c["ri"] * .68), .008, .8) for i in range(6)]
    c = g("doorbar_0.top"); w, h = c["w"], c["h"]; A.line(W, c, [(.012, h / 2), (w - .012, h / 2)], .004, .5); [A.rivet(c, (u, h / 2), .008, .8) for u in (.022, w - .022)]
    c = g("casering_0.side"); [A.rivet(c, ((i + .5) / 10 * c["w"], c["h"] / 2), .009, .8) for i in range(10)]
    # the weapons he hands out
    for n, d in (("axehead", .030), ("glaivehead", .024)):    # dark from the forge, bright where they are ground
        c = g(f"{n}.face"); o, i, e = c["poly"], c["inner"], c["edge"]; area(A, W, c, i, .22); area(A, L, c, [o[k] for k in e] + [i[k] for k in e[::-1]], .85); A.line(W, c, [i[k] for k in e], .007, .80); A.line(L, c, [o[k] for k in e], .013, 1); A.line(W, c, inset(i, d * .8), .005, .45, True)
    c = g("axehead.face"); cube_sign(A, L, c, (c["w"] * .60, c["h"] * .47), .034, .55, .006); c = g("spearhead.side"); [A.line(q, c, [(.02, c["top"] + d), (c["w"] - .05, c["top"] + d)], t, k) for q, d, t, k in ((L, 0, .010, .8), (W, .010, .006, .5), (W, -.010, .006, .5))]
    for t in ("up", "down"): ingot(A, g(f"gold_0.{t}"), beads=7)
    ingot(A, g("hoard_0.up"), 1, True, 6)
