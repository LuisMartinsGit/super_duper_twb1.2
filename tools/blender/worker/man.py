"""man.py - the Worker: one man, his hammer, and what he wears in each of his two ages.

The man himself is body.py's: MakeHuman's base human with the Spearman's build, in the Worker's rest pose. His head,
forearms and hands are that mesh. Everything he wears is modelled on him: each garment starts as his own surface,
pushed out as far as its cloth is thick and loose and smoothed as far as that cloth bridges his hollows, then cut to its
pattern. Its DETAIL adds what only the normal map and the paint show: folds, seams, grain.

He is cut as the game's soldiers are: thick cloth in big shapes, heavy edges, large buttons and buckles, and what is
drawn on the cloth is drawn broad (Strokes.bold)."""
import numpy as np
from sdf import *
import body, pose
from body import B

b0 = body.get(); JT = b0["joints"]
SH, EL, WRM = A(JT["upperarm_l"][0]), A(JT["lowerarm_l"][0]), A(JT["hand_l"][0])
HIP, KN, AN = A(JT["thigh_l"][0]), A(JT["calf_l"][0]), A(JT["foot_l"][0])
NK, HJ = A(JT["neck_01"][0]), A(JT["head"][0]); NAX = unit(HJ - NK)       # the neck's own line
G = A(-.4246, .8797, .1197); AX = unit((.1083, .4874, .8664))          # where his right fist holds the shaft, and the shaft
HEAD_AT = G + A(.0563, .2534, .4505); STRIKE = unit((.0166, -.2405, .1332)); SIDE = unit(np.cross(AX, STRIKE))
U = unit(EL - SH); ROLL = SH + (EL - SH) * F(.80)                         # his sleeves are rolled to above the elbow
FISTL = A(-G[0], G[1], G[2])
C0 = A(0, 1.462, .03); NC = unit((0, 1, .48))                             # the plane his collar lies in
HS = F(pose.HEAD); HC = A(JT["head"][0])                                  # his head is larger than a real man's, about the joint it turns on
def hd(*p): return (HC + (A(*p) - HC) * HS).astype(F)                      # a place measured on a head of a real man's size, on his
def unhd(q): return (HC + (q - HC) / HS).astype(F)                         # and back
Strokes.bold = (1.3, 1.45)


def lerp(a, b, t): return A(a) + (A(b) - A(a)) * F(t)
def ease(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return (t * t * (3 - 2 * t)).astype(F)
def lies(p, blur, off, floor=.004, k=.006): return smin(B(p, blur) - F(off), B(p, 0) - F(floor), k)       # cloth on him: never nearer than its floor
def neck_r(q): d = q - NK; return L(d - np.outer(d @ NAX, NAX))                                              # how far from the neck's line
def collar_t(q): return ((q - C0) @ NC).astype(F)
def skin(p): return B(p, 0)


# ── his hammer ───────────────────────────────────────────────────────────────────────────────────────────────────────

HL = F(1.10)                                                                # and how much longer its head
HK = F(pose.R_SHAFT / .0225)                                                # how much heavier his hammer is than a real one: as his hands are


def hammer(p):
    R = np.stack([STRIKE, AX, SIDE], 1).astype(F); k = HK
    d = cyl(p, G - AX * .300, G + AX * .575, .019 * k, .004)
    d = np.minimum(d, cyl(p, G - AX * .125, G + AX * .120, .0225 * k, .005))                               # the grip
    d = np.minimum(d, cyl(p, G - AX * .328, G - AX * .272, .0272 * k, .007))                               # its cap
    h = np.maximum(box(p, HEAD_AT, (.1375 * HL, .054 * k, .050 * k), .006, R), box(p, HEAD_AT, (.2, .0735 * k, .0735 * k), .004, R @ rot((1, 0, 0), 45)))        # the head, its long edges cut
    for s in (-1, 1): h = smin(h, np.maximum(box(p, HEAD_AT + STRIKE * (s * .119 * HL), (.0185, .060 * k, .056 * k), .005, R), box(p, HEAD_AT + STRIKE * (s * .119 * HL), (.0185, .081 * k, .081 * k), .004, R @ rot((1, 0, 0), 45))), .004)
    h = smin(h, box(p, HEAD_AT, (.030, .058 * k, .054 * k), .004, R), .004)                                # the band round its eye
    d = np.minimum(d, h); d = np.minimum(d, cyl(p, G + AX * .470, G + AX * .400, .0245 * k, .004))         # a collar below the head
    Rn = np.stack([SIDE, STRIKE, AX], 1).astype(F); q = (p - (G + AX * (.536 + .054 * k))) @ Rn; ang = np.arctan2(q[:, 1], q[:, 0]); a = np.pi / 3
    hexd = np.hypot(q[:, 0], q[:, 1]) * np.cos((ang + a / 2) % a - a / 2) - .019 * k                       # the nut: six flats
    return np.minimum(d, np.maximum(hexd, np.abs(q[:, 2]) - .011) - .0015).astype(F)


def hammer_detail(p):
    t = (p - G) @ AX; r3 = (p - G) - np.outer(t, AX); ang = np.arctan2(r3 @ SIDE, r3 @ STRIKE); r = L(r3); h = np.zeros(len(p), F)
    wood = (r < .021 * HK) & ((t < -.127) | (t > .122)) & (t > -.27) & (t < .40); h = np.where(wood, .00035 * np.sin(ang * 9 + 5 * np.sin(t * 23)), h)             # the grain of the shaft
    grip = (t > -.127) & (t < .122); h = np.where(grip, .0011 * (np.abs(np.sin(t * 150 + ang)) ** .6 - .6), h)                                                 # leather wound round the grip
    return hammer(p) - h


# ── his eyes ─────────────────────────────────────────────────────────────────────────────────────────────────────────

EYE, EYE_R = A(b0["eyes"]["l"][0]), F(b0["eyes"]["l"][1])
def eyes(p): return sphere(both(p), EYE, EYE_R)


# ── what the Alanthor's Worker wears ─────────────────────────────────────────────────────────────────────────────────

def shirt_body(q): return lies(q, 10, .010)


def shirt(p):
    q = both(p); x, y, z = q.T; ax = capsule(q, SH + U * F(.03), EL, 0.); w = 1 - ease(.095, .155, ax); d = shirt_body(q) * (1 - w) + lies(q, 20, .016, .007) * w            # the sleeve is fuller than the body
    t = (q - ROLL) @ U; d = np.maximum(d, np.minimum(t, -capsule(q, SH, EL + U * F(.06), SLEEVE)))                                   # the sleeve ends above the elbow
    d = np.maximum(d, -capsule(q, EL, FISTL, .125))
    d = smin(d, np.maximum(np.maximum(np.abs(B(q, 5) - F(.0160)) - F(.0090), np.abs(t + F(.021)) - F(.022)), capsule(q, SH, EL + U * F(.06), SLEEVE)) - F(.005), .008)           # rolled up, in a thick roll
    tn = collar_t(q); rn = neck_r(q); d = np.maximum(d, np.minimum(tn, F(.092) - rn)); d = np.maximum(d, tn - F(.05))            # the neck's hole
    band = np.maximum(np.maximum(np.abs(B(q, 5) - F(.010)) - F(.0045), np.abs(tn - F(.012)) - F(.020)), rn - F(.135)) - F(.003)
    band = np.maximum(band, -np.maximum(x - (F(.010) + np.maximum(tn + .01, 0) * F(.55)), F(.03) - z))                              # the collar, open in front
    d = smin(d, band, .006); return np.maximum(d, F(.925) - y)


def vest_body(q): return smin(B(q, 20) - F(.0195), shirt_body(q) - F(.0080), .006)


def vest(p):
    q = both(p); x, y, z = q.T; d = vest_body(q); tn = collar_t(q); rn = neck_r(q)
    hem = 1.030 - .034 * np.clip(1 - np.abs(x - .055) / .058, 0, 1) * (z > 0); d = np.maximum(d, hem - y)
    d = cut(d, capsule(q, SH + A(-.016, .030, 0), SH + U * F(.30), ARMHOLE), .006)                            # the armhole
    d = cut(d, np.maximum(x - (y - 1.235) * F(.40), F(.02) - z), .005)                                       # open in a V in front
    d = cut(d, sphere(q, C0 + NC * F(.045), .101), .006); d = np.maximum(d, tn - F(.03))                     # and scooped round the neck
    for yb in BUTTONS: d = smin(d, sphere(p, BUTTON[yb], BUTTON_R), .003)
    return np.maximum(d, x - F(.29))


ARMHOLE = .106; BUTTON_R = .0125; SLEEVE = .128                            # SLEEVE: how far from the arm's line a sleeve is still sleeve, not body
BUTTONS = [1.085 + .049 * i for i in range(4)]; BUTTON = {}


def trousers_body(q): k = ease(1.02, .93, q[:, 1]); return smin(B(q, 20) - (F(.011) + F(.007) * k), B(q, 0) - (F(.005) + F(.004) * k), .008)          # snug at the waist, fuller below


def trousers(p):
    q = both(p); x, y, z = q.T; d = trousers_body(q) - F(.011) * (ease(.36, .45, y) * (1 - ease(.47, .60, y)))                    # bloused over the boot
    return np.maximum(np.maximum(d, y - F(1.058)), np.maximum(F(.33) - y, x - F(.32)))


def boots(p):
    q = both(p); x, y, z = q.T; qq = q.copy(); qq[:, 1] = np.maximum(y, F(.052)); welt = F(.005) * (1 - ease(.020, .034, y))
    d = smin(B(qq, 10) - F(.011) - welt, B(qq, 0) - F(.007), .006); d = smin(d, np.maximum(np.abs(B(q, 10) - F(.0195)) - F(.0070), np.abs(y - F(.385)) - F(.032)) - F(.004), .007)   # its top, turned down in a broad cuff
    return np.maximum(np.maximum(d, y - F(.421)), np.maximum(-y, x - F(.33)))


def belt(p):
    q = both(p); x, y, z = q.T; d = np.maximum(np.abs(trousers_body(q) - F(.0080)) - F(.0060), np.abs(y - F(1.0)) - F(.033)) - F(.002); d = np.maximum(d, x - F(.31)); d = np.minimum(d, box(p, BUCKLE, (.036, .033, .007), .005))
    return np.minimum(d, np.minimum(box(q, POUCH, (.028, .050, .054), .016), box(q, POUCH + A(.002, .030, 0), (.031, .023, .058), .014)))                                       # a pouch at each hip, and its flap


POUCH = A(.176, .943, .012); BUCKLE = A(0, 1.0, .2)


def apron_sheet(p):
    x, y, z = p.T; q = np.stack([np.abs(x), np.maximum(y, F(.80)), z + F(.07) * np.maximum(F(.80) - y, 0)], 1).astype(F); return smin(B(q, 35) - F(.022), trousers_body(both(p)) - F(.010), .012)


def apron(p):
    x, y, z = p.T; s = apron_sheet(p); d = np.maximum(s, -s - F(.010)); d = np.maximum(d, np.abs(x) * F(.55) - (z - F(.035)))                   # only in front of him
    d = np.maximum(d, (np.abs(x / .176) ** 5 + np.abs((y - .828) / .186) ** 5) ** .2 * F(.2) - F(.2)) - F(.003)                    # its corners rounded
    return d


def hairline(q):
    """Less than nought where hair grows: above a line from his forehead back over the ear, down the back of his head to
    the nape, and in a tongue before the ear. Measured on a head of a real man's size."""
    x, y, z = unhd(q).T; top = (F(1.664) + F(.62) * (z - F(.05)) + F(.35) * np.maximum(z - F(.10), 0)) - y; nape = F(1.576) + F(.55) * np.maximum(z + F(.03), 0) - y; back = np.maximum(nape, z - F(.030))
    w = F(.012) * np.clip((y - F(1.634)) / F(.038), 0, 1) ** F(.5); side = np.maximum(np.maximum(np.abs(z - F(.071)) - w, F(1.634) - y), np.maximum(y - F(1.70), F(.055) - x))
    return smin(smin(top, back, .012), side, .006) * HS


def hair_short(p):
    q = both(p); x, y, z = q.T; m = hairline(q); th = np.clip(-m * F(.45), F(.0015), F(.0085) * HS); d = np.maximum(B(q, 5) - th + F(.0005), m)
    return np.maximum(np.maximum(d, F(1.50) - y), -(B(q, 0) + F(.02)))


CAPC = hd(0, 1.674, .052); CAPN = unit((0, 1, -.30))                      # the plane his cap's band lies in
CROWN = hd(0, 1.742, .078); CAPTOP = hd(0, 1.786, .066)                   # the middle of its crown, and the button on it
PEAK = dict(c=hd(0, 1.703, .172), r=A(.078, .0095, .054) * HS, R=rot((1, 0, 0), 17))
def cap(p):
    x, y, z = p.T; q = p; t = (q - CAPC) @ CAPN; skull = B(q, 5) - F(.016); d = smin(skull, ellipsoid(q, CROWN, A(.111, .036, .136) * HS, rot((1, 0, 0), 13)), .026); d = np.maximum(d, -t)
    d = smin(d, np.maximum(np.maximum(np.abs(skull) - F(.0045), np.abs(t - F(.015)) - F(.017)), y - CAPTOP[1] + F(.02)) - F(.003), .005)                                    # its band
    d = smin(d, ellipsoid(q, PEAK["c"], PEAK["r"], PEAK["R"]), .008)                                                                                                    # the peak
    d = smin(d, sphere(q, CAPTOP, .0125), .005); return np.maximum(d, F(1.60) - y)


PART = {}                               # name -> (solid, box, step, colour for a clay picture)
DETAIL = {}                             # name -> the same solid with what only the normal map shows
def _box(lo, hi): return (A(lo), A(hi))
PART.update(head=(skin, _box((-.19, 1.36, -.17), (.19, 1.86, .27)), .002, (.80, .62, .52)), arms=(skin, _box((-.58, .74, -.16), (.58, 1.30, .31)), .002, (.80, .62, .52)),
            eyes=(eyes, _box((-.066, EYE[1] - .029, EYE[2] - .032), (.066, EYE[1] + .029, EYE[2] + .028)), .0008, (.93, .92, .90)),
            hammer=(hammer, _box((-.58, .56, -.23), (-.18, 1.34, .77)), .0015, (.45, .46, .50)),
            shirt=(shirt, _box((-.46, .90, -.21), (.46, 1.58, .28)), .002, (.86, .83, .76)), vest=(vest, _box((-.30, .98, -.21), (.30, 1.55, .29)), .002, (.20, .42, .80)),
            belt=(belt, _box((-.28, .87, -.19), (.28, 1.07, .27)), .0015, (.36, .23, .15)), apron=(apron, _box((-.23, .50, .0), (.23, 1.05, .30)), .0015, (.50, .33, .21)),
            trousers=(trousers, _box((-.33, .31, -.20), (.33, 1.07, .24)), .002, (.30, .28, .28)), boots=(boots, _box((-.28, -.01, -.20), (.28, .46, .30)), .002, (.27, .17, .12)),
            hair=(hair_short, _box((-.15, 1.47, -.11), (.15, 1.85, .22)), .0015, (.25, .17, .12)), cap=(cap, _box((-.18, 1.58, -.14), (.18, 1.89, .33)), .0015, (.20, .42, .80)))
def _front(f, x, y, z0=.40):
    """How far forward a solid reaches at x, y."""
    p = A(x, y, z0)[None].copy()
    for _ in range(80):
        d = float(f(p)[0])
        if d < 2e-4: break
        p[:, 2] -= d
    return float(p[0, 2])


def _side(f, y, z, x0=.27):
    """How far to his left a solid reaches at y, z."""
    p = A(x0, y, z)[None].copy()
    for _ in range(80):
        d = float(f(p)[0])
        if d < 2e-4: break
        p[:, 0] -= d
    return float(p[0, 0])


for yb in BUTTONS: BUTTON[yb] = A(.006, yb, _front(vest_body, .006, yb) + .002)                                # each button sits on the vest's front
BUCKLE = A(0, 1.0, _front(lambda p: trousers_body(p) - F(.014), 0, 1.0) + .003)
POUCH = A(_side(lambda p: trousers_body(p) - F(.014), .938, .012) + .012, .938, .012)                           # the pouches hang from the belt, at his sides


def spiral(a, b, t0, t1, r, a0, a1, n=14, up=(0, 0, 1)):
    """Places winding round the line from a to b: from t0 of the way at angle a0 to t1 at a1."""
    a = A(a); b = A(b); R = frame(b - a, up); th = np.radians(np.linspace(a0, a1, n)); t = np.linspace(t0, t1, n); return (a + np.outer(t, b - a) + r * (np.cos(th)[:, None] * R[:, 1] + np.sin(th)[:, None] * R[:, 0])).astype(F)


# his shirt: gathered into the roll, pulled from under the arm, seamed on the shoulder
SHIRT = Strokes()
for t0, t1, a0, a1, dep in ((.22, .30, -150, 30, .0040), (.40, .33, -40, 170, .0048), (.47, .56, -170, 20, .0045), (.62, .55, 10, 200, .0045), (.66, .70, -120, 70, .0040), (.12, .20, 60, 230, .0035)): SHIRT.add(spiral(SH, EL, t0, t1, .100, a0, a1), .009, dep, .6, shirt)
for e in ((.105, 1.365, .15), (.112, 1.315, .16), (.125, 1.265, .16)): SHIRT.add(line((.176, 1.335, .075), e, 5), .010, .0030, .7, shirt)
SHIRT.add(line((.082, 1.492, .012), (.196, 1.462, .020), 6), .0030, -.0016, .2, shirt)                         # the seam on the shoulder
SHIRT.add(line((.0045, 1.435, .16), (.0045, 1.26, .20), 7), .0028, -.0016, .15, shirt)                        # the placket
for xg in (.028, .052): SHIRT.add(line((xg, 1.438, .14), (xg * 1.25, 1.385, .17), 4), .006, .0022, .8, shirt)     # gathered under the collar
def shirt_detail(p): return shirt(p) - SHIRT(p)


# his vest: cut close, pulled by its buttons, stitched along its edges
VEST = Strokes(); VESTONE = Strokes(sym=False)
for yb in BUTTONS:
    for dy in (.013, -.011): VEST.add(line((.018, yb, .20), (.092, yb + dy, .20), 5), .008, .0020, .8, vest)
VEST.add([((y - 1.235) * .40 + .0115, y, .20) for y in np.linspace(1.262, 1.425, 9)], .0020, -.0013, .08, vest)                       # stitched along the V
VEST.add(ring(SH + A(-.016, .030, 0), SH + A(-.016, .030, 0) + U, .0, ARMHOLE + .013, 0, 360, 30), .0020, -.0012, 0, vest)                  # and round the armhole
VEST.add(line((.088, 1.075, .20), (.080, 1.300, .20), 8), .0022, -.0013, .2, vest)                                                  # a dart in front
VEST.add(line((.075, 1.075, -.14), (.085, 1.395, -.14), 9), .0022, -.0013, .2, vest)                                                # and one behind
VEST.add(line((.058, 1.128, .20), (.120, 1.136, .19), 5), .0042, .0028, .2, vest)                                                   # a pocket's welt
VEST.add(line((.0, 1.120, -.14), (.100, 1.128, -.12), 6), .0085, .0030, .12, vest)                                                  # the strap behind
VEST.add(line((.150, 1.105, .06), (.110, 1.082, .16), 4), .010, .0024, .8, vest).add(line((.155, 1.165, .04), (.118, 1.150, .16), 4), .010, .0020, .8, vest)
VESTONE.add(line((.0, 1.43, -.14), (.0, 1.06, -.14), 9), .0022, -.0013, .1, vest).add(line((.0065, 1.060, .22), (.0065, 1.245, .22), 8), .0020, -.0014, .08, vest)
def vest_detail(p): return vest(p) - VEST(p) - VESTONE(p)


# his trousers: pressed, bunched over the boots and behind the knee, pulled at the hip
TROUS = Strokes()
for y0, a0, a1, dep in ((.455, -110, 120, .0050), (.485, -160, 60, .0042), (.520, -60, 170, .0040)): TROUS.add(ring(lerp(KN, AN, .0), lerp(KN, AN, 1.), (KN[1] - y0) / (KN[1] - AN[1]), .092, a0, a1), .010, dep, .6, trousers)
for y0, a0, a1, dep in ((.530, 100, 260, .0040), (.500, 120, 250, .0035)): TROUS.add(ring(HIP, KN, (HIP[1] - y0) / (HIP[1] - KN[1]), .095, a0, a1), .010, dep, .7, trousers)
TROUS.add(line((.055, .900, .16), (.138, .935, .11), 4), .010, .0032, .7, trousers).add(line((.048, .855, .16), (.145, .880, .11), 4), .010, .0028, .7, trousers).add(line((.050, .800, .16), (.120, .812, .13), 4), .010, .0024, .7, trousers)
TROUS.add([(lerp(HIP, KN, t)[0] + .004, lerp(HIP, KN, t)[1], .20) for t in np.linspace(.12, 1.12, 9)], .0060, .0011, .3, trousers)     # the crease it was pressed to
TROUS.add([(.27, y, -.01) for y in np.linspace(.99, .46, 10)], .0024, -.0013, .1, trousers)                                           # the seam at the side
def trousers_detail(p): return trousers(p) - TROUS(p)


# his boots: creased at the ankle, a seam round the toe, the sole's edge
BOOT = Strokes(); _a = A(AN[0], .12, AN[2]); _b = A(KN[0], .41, .0)
for t, dep in ((.10, -.0034), (.20, .0034), (.31, -.0028), (.43, .0028)): BOOT.add(ring(_a, _b, t, .078, -115, 115), .0075, dep, .6, boots)
BOOT.add([(AN[0] + .004 + .072 * np.sin(a), .080, .112 + .024 * np.cos(a)) for a in np.linspace(-1.45, 1.45, 11)], .0026, -.0015, .15, boots)
def boots_detail(p):
    y = p[:, 1]; return boots(p) - BOOT(p) + F(.0020) * np.exp(-((y - F(.035)) / F(.0028)) ** 2)                 # the line where sole and upper meet


# his apron: thick hide, hanging in soft folds, stitched round, with a pocket
APRONS = Strokes(sym=False)
for x, dep in ((-.104, .0032), (-.036, .0028), (.042, .0036), (.112, .0028)): APRONS.add([(x + .012 * np.sin(y * 9 + x * 40), y, .30) for y in np.linspace(.97, .67, 9)], .017, dep, .8, apron)
APRONS.add([(x, .656 + .18 * (abs(x) / .165) ** 6, .30) for x in np.linspace(-.156, .156, 17)], .0022, -.0013, .05, apron)
for sx in (-1, 1): APRONS.add([(sx * (.169 - .004 * ((y - .80) / .2) ** 2), y, .28) for y in np.linspace(.70, .98, 9)], .0022, -.0013, .05, apron)
APRONS.add([(-.064, .900, .30), (-.064, .800, .30), (.064, .800, .30), (.064, .900, .30), (-.064, .900, .30)], .0032, .0024, 0, apron)
def apron_detail(p): return apron(p) - APRONS(p)


# his cap: eight panels to a button, stitched on its peak
CAPS = Strokes(sym=False)
for k in range(8):
    a = np.radians(22.5 + 45 * k); CAPS.add([CAPTOP + A(np.sin(a) * r, .0, np.cos(a) * r * 1.12) for r in np.linspace(.016, .118, 9) * HS], .0026, -.0017, .12, cap)
CAPS.add([hd(.070 * np.sin(a), 1.70, .172 + .048 * np.cos(a)) for a in np.linspace(-1.35, 1.35, 13)], .0020, -.0011, .05, cap)
def cap_detail(p): return cap(p) - CAPS(p)


def hair_detail(p):
    q = p - hd(0, 1.70, .03); t = np.arctan2(q[:, 0], q[:, 2]); return hair_short(p) - F(.0009) * np.sin(t * 58 + 3 * np.sin(q[:, 1] * 140))


DETAIL.update(hammer=hammer_detail, shirt=shirt_detail, vest=vest_detail, trousers=trousers_detail, boots=boots_detail, apron=apron_detail, cap=cap_detail, hair=hair_detail)


class Look:
    """One of his two dresses: which parts, how many faces each may keep, which sheet each is painted on."""
    def __init__(s, name, parts, faces, cloth, density=None, shows=None, stiff=None, skin=(), whole=()):
        s.name, s.parts, s.faces, s.cloth, s.shows = name, parts, faces, cloth, shows or {}; s.density = density or {}; s.sheets = {"main": 2048, "cloth": 1024}; s.stiff = stiff or {}; s.skin = tuple(skin); s.whole = tuple(whole)     # whole: seen from behind as well, so nothing of it may go
    def part(s, n): return PART[n]
    def sheet_of(s, n): return "cloth" if n in s.cloth else "main"
    def detail(s, n): return DETAIL.get(n, PART[n][0])
    def paint(s, n):
        import paint; return paint.PAINT[n]


ALANTHOR = Look("alanthor", ["head", "eyes", "arms", "hammer", "shirt", "vest", "belt", "apron", "trousers", "boots", "cap"],
                dict(head=4200, eyes=160, hair=500, cap=1000, shirt=1880, vest=1380, belt=680, apron=520, trousers=1280, boots=1480, arms=2700, hammer=1140),
                cloth={"vest", "cap"}, density=dict(head=1.8, eyes=2.5, arms=1.2, hair=.8, trousers=.75, apron=.7, boots=.85),
                stiff=dict(eyes="k_head", hair="k_head", cap="k_head", hammer="weapon", apron="apron", belt="k_pelvis"), skin=("head", "arms"), whole=("apron",))


# ── what the Age 0 Worker wears: the same man before any of that was his ─────────────────────────────────────────────

def _round(p, c):
    """The angle round an upright line through c, from ahead: the same on both of his sides only where it is meant to be."""
    return np.arctan2(p[:, 0] - F(c[0]), p[:, 2] - F(c[2]))


def tatter(a, k, seed=0.):
    """A torn edge: 0..1 round an angle, in points and notches."""
    return (.55 * np.abs(np.sin(a * k + seed)) ** .7 + .30 * np.abs(np.sin(a * k * 2.3 + seed * 1.7 + 1.)) ** .8 + .15 * np.sin(a * k * 5.1 + seed * 3.1)).astype(F)


def tunic_loose(q): return lies(q, 20, .021, .008)
def tunic_body(q):
    y = q[:, 1]; return tunic_loose(q) + F(.012) * np.exp(-((y - F(1.006)) / F(.034)) ** 2)                                      # pulled in by his rope


def tunic(p):
    q = both(p); x, y, z = q.T; ln = float(np.linalg.norm(EL - SH)); ax = capsule(q, SH + U * F(.03), EL, 0.); w = 1 - ease(.100, .160, ax); d = tunic_body(q) * (1 - w) + lies(q, 20, .023, .008) * w
    k = ease(.99, .88, y); d = d * (1 - k) + smin(B(q, 35) - (F(.028) + F(.016) * ease(.95, .72, y)), B(q, 0) - F(.012), .010) * k                                              # below the rope it hangs as a skirt
    left = p[:, 0] > 0; t = ((q - SH) @ U) / F(ln); a = np.arctan2((p - A(0, 0, SH[2]))[:, 2], q[:, 1] - SH[1]); tcut = np.where(left, F(.36), F(.56)) + F(.11) * tatter(a + np.where(left, F(.9), F(-.4)), 2.5, 1.3)
    d = np.maximum(d, np.minimum((t - tcut) * F(ln), -capsule(q, SH, EL + U * F(.06), .136))); d = np.maximum(d, -capsule(q, EL, FISTL, .125))                                       # its sleeves are torn off, one shorter
    th = _round(p, (0, 0, .02)); hem = F(.655) + F(.085) * tatter(th, 3.5, .4)
    for a0, wd, up in ((.55, .050, .13), (-2.2, .045, .10), (2.6, .040, .07)): da = np.arctan2(np.sin(th - a0), np.cos(th - a0)); hem = hem + F(up) * np.clip(1 - np.abs(da) / wd, 0, 1) ** F(1.5)       # ripped upward here
    d = np.maximum(d, hem - y)                                                                                                                                                     # its hem hangs in tatters
    tn = collar_t(q); d = cut(d, sphere(q, C0 + NC * F(.045), .106) - F(.005) * np.sin(_round(p, (0, 0, .03)) * 7), .005); d = np.maximum(d, tn - F(.03))
    d = cut(d, np.maximum(np.maximum(x - (y - F(1.325)) * F(.30), F(.03) - z), -(y - F(1.325))), .005)                                                                         # slit at the neck
    return np.maximum(d, x - F(.30) - F(8.) * np.maximum(y - F(1.10), 0))


def rope(p):
    q = both(p); x, y, z = q.T; a = _round(p, (0, 0, .03)); r = np.hypot(tunic_loose(q) + F(.0050), y - (F(1.006) + F(.006) * np.sin(a * 2 + .5))) - F(.0125)
    k = np.minimum(sphere(p, KNOT, .024), np.minimum(capsule(p, KNOT, KNOT + A(.026, -.150, .014), .0095), capsule(p, KNOT, KNOT + A(-.040, -.115, .012), .0095))); return smin(r, k, .005)


KNOT = A(.045, 1.0, .2)


def breeches(p):
    q = both(p); x, y, z = q.T; a = _round(p, (np.sign(p[:, 0]) * KN[0], 0, KN[2])); d = smin(B(q, 20) - F(.016), B(q, 0) - F(.0075), .008)
    cutoff = F(.438) + F(.060) * tatter(a + np.sign(p[:, 0]) * F(1.7), 2.5, 2.2); return np.maximum(np.maximum(d, y - F(1.03)), np.maximum(cutoff - y, x - F(.32)))


def wraps(p):
    q = both(p); x, y, z = q.T; qq = q.copy(); qq[:, 1] = np.maximum(y, F(.050)); welt = F(.004) * (1 - ease(.016, .028, y)); a = _round(p, (np.sign(p[:, 0]) * AN[0], 0, AN[2]))
    d = smin(B(qq, 10) - F(.010) - welt, B(qq, 0) - F(.006), .006); top = F(.292) + F(.030) * tatter(a, 1.5, .8); return np.maximum(np.maximum(d, y - top), np.maximum(-y, x - F(.33)))


def hairline_wild(q):
    """As hairline, but grown out: lower on his forehead, over the ear's top, down his neck."""
    x, y, z = unhd(q).T; top = (F(1.652) + F(.50) * (z - F(.05)) + F(.25) * np.maximum(z - F(.10), 0)) - y; nape = F(1.562) + F(.55) * np.maximum(z + F(.03), 0) - y; back = np.maximum(nape, z - F(.034))
    w = F(.016) * np.clip((y - F(1.630)) / F(.036), 0, 1) ** F(.5); side = np.maximum(np.maximum(np.abs(z - F(.071)) - w, F(1.630) - y), np.maximum(y - F(1.70), F(.055) - x))
    return smin(smin(top, back, .012), side, .006) * HS


def _lumps(p, scale, seed):
    r = np.random.default_rng(seed); k = r.normal(size=(7, 3)); k = k / np.linalg.norm(k, axis=1, keepdims=True) * scale * r.uniform(.7, 1.5, (7, 1)); f = r.uniform(0, 6.28, 7); return (sum(np.sin(p @ k[i].astype(F) + F(f[i])) for i in range(7)) / 7.).astype(F)


def hair_mass(p):
    q = both(p); x, y, z = q.T; u = unhd(p); m = hairline_wild(q) + F(.007) * HS * _lumps(u, 150, 3); th = np.clip(-m * F(.55), F(.0015), F(.024) * HS) * (F(.50) + F(1.00) * np.clip(_lumps(u, 44, 5) + .5, 0, 1.3)); d = np.maximum(B(q, 5) - th, m)
    return np.maximum(np.maximum(d, F(1.50) - y), -(B(q, 0) + F(.02)))


LOCKS = Strokes(sym=False); _r = np.random.default_rng(11); WHORL = A(0, 1.772, -.012)                # where his hair turns, at the back of his crown (on a head of a real man's size)
for k in range(44):                                                         # locks that fall away from there, no two the same way
    a = _r.uniform(0, 2 * np.pi); r0 = _r.uniform(.020, .055); r1 = _r.uniform(.085, .150); bend = _r.uniform(-1.0, 1.0)
    pts = [hd(WHORL + A(np.sin(a + bend * t) * (r0 + (r1 - r0) * t), -.10 * t * t, np.cos(a + bend * t) * (r0 + (r1 - r0) * t) * 1.2)) for t in np.linspace(0, 1, 7)]
    LOCKS.add(pts, _r.uniform(.010, .016) * HS, _r.uniform(.0050, .0100) * HS * _r.choice([1, 1, 1, -.6]), .45, hair_mass)
for k in range(30):                                                         # and short ones lying any way across them: it has not seen a comb
    d = _r.normal(size=3); d[1] = abs(d[1]) * .8 + .15; d /= np.linalg.norm(d); p0 = hd(A(0, 1.69, .045) + A(d) * .12); e = _r.normal(size=3); e -= (e @ d) * d; e /= np.linalg.norm(e)
    LOCKS.add(line(p0, p0 + A(e) * float(_r.uniform(.035, .065)) * HS, 5), _r.uniform(.009, .014) * HS, _r.uniform(.0040, .0075) * HS * _r.choice([1, 1, -.7]), .5, hair_mass)
def hair_wild(p):
    """The mesh has the mass and no more than a hint of its locks; they are the normal map's."""
    return hair_mass(p) - F(.4) * LOCKS(p)


def hair_wild_detail(p):
    u = unhd(p); q = u - A(0, 1.66, .03); t = np.arctan2(q[:, 0], q[:, 1]); far = ease(.025, .065, np.hypot(q[:, 0], q[:, 1])); return hair_mass(p) - LOCKS(p) - F(.0006) * HS * far * np.sin(t * 22 + 12 * _lumps(u, 30, 8) + q[:, 2] * 30)       # strands from his brow back over his head, none of them straight


KNOT = A(.045, 1.006, _front(tunic, .045, 1.006) + .012)
TUNIC = Strokes(sym=False); _r = np.random.default_rng(5)
for sx in (-1, 1):
    for t0, t1, a0, a1, dep in ((.20, .30, -150, 30, .0045), (.40, .32, -40, 170, .0050), (.46, .55, -170, 20, .0045)): TUNIC.add(spiral(SH * (sx, 1, 1), EL * (sx, 1, 1), t0, t1, .108, a0 * sx, a1 * sx), .011, dep, .6, tunic)
for k in range(9):                                                          # gathered under the rope, and hanging from it
    a = -1.25 + 2.5 * k / 8 + _r.uniform(-.1, .1); x0 = .19 * np.sin(a); TUNIC.add([(x0 * (1 + .25 * t), 1.065 - .30 * t, .08 + .19 * np.cos(a)) for t in np.linspace(0, 1, 7)], _r.uniform(.011, .017), _r.uniform(.0035, .0065), .55, tunic)
for k in range(5):
    a = 2.0 + 2.3 * k / 4; TUNIC.add([(.19 * np.sin(a) * (1 + .2 * t), 1.06 - .28 * t, .02 + .19 * np.cos(a)) for t in np.linspace(0, 1, 6)], .014, _r.uniform(.003, .0055), .55, tunic)
for sx in (-1, 1): TUNIC.add(line((sx * .176, 1.33, .09), (sx * .10, 1.27, .17), 5), .011, .0034, .7, tunic).add(line((sx * .06, 1.40, .15), (sx * .09, 1.30, .17), 4), .010, .0026, .7, tunic)
PATCHES = [(A(.090, 1.215, 0), (.062, .052), 12.), (A(-.074, .835, 0), (.070, .060), -8.), (A(-.110, 1.345, 0), (.050, .044), 20.)]                     # where it has been mended: place, half size, how it is turned
for c, (hw, hh), turn in PATCHES:
    z = _front(tunic, float(c[0]), float(c[1])); c[2] = z; R = rot((0, 0, 1), turn); TUNIC.add([c + R @ A(dx * hw, dy * hh, .01) for dx, dy in ((-1, 1), (1, 1), (1, -1), (-1, -1), (-1, 1))], .0030, .0020, 0, tunic)
def tunic_detail(p): return tunic(p) - TUNIC(p)


def rope_detail(p):
    a = _round(p, (0, 0, .03)); return rope(p) - F(.0018) * np.sin(a * 110 + (p[:, 1] - F(1.006)) * F(500))                    # its strands


BREECH = Strokes()
for y0, a0, a1, dep in ((.530, 100, 260, .0045), (.560, -60, 110, .0040), (.610, 80, 250, .0035)): BREECH.add(ring(HIP, KN, (HIP[1] - y0) / (HIP[1] - KN[1]), .098, a0, a1), .011, dep, .7, breeches)
BREECH.add(line((.055, .900, .16), (.138, .935, .11), 4), .010, .0032, .7, breeches).add(line((.048, .800, .16), (.130, .815, .13), 4), .011, .0030, .7, breeches)
def breeches_detail(p): return breeches(p) - BREECH(p)


WRAP = Strokes()
for k in range(7): WRAP.add(spiral(A(AN[0], .30, AN[2] + .01), A(AN[0], .09, AN[2]), k / 7., k / 7. + .20, .068, 200 * k, 200 * k + 300, 12), .0060, .0026, .1, wraps)      # wound round and round
for k in range(3): WRAP.add([(AN[0] + .004 + .074 * np.sin(a), .064 + .013 * k, .066 + .048 * k + .024 * np.cos(a)) for a in np.linspace(-1.5, 1.5, 9)], .0055, .0024, .15, wraps)
def wraps_detail(p):
    y = p[:, 1]; return wraps(p) - WRAP(p) + F(.0018) * np.exp(-((y - F(.029)) / F(.0026)) ** 2)


PART.update(legs=(skin, _box((-.27, .18, -.17), (.27, .58, .19)), .002, (.80, .62, .52)),
            tunic=(tunic, _box((-.48, .60, -.24), (.48, 1.58, .32)), .002, (.20, .42, .80)), rope=(rope, _box((-.29, .80, -.23), (.29, 1.07, .33)), .0012, (.62, .52, .36)),
            breeches=(breeches, _box((-.33, .38, -.20), (.33, 1.05, .24)), .002, (.42, .38, .33)), wraps=(wraps, _box((-.28, -.01, -.20), (.28, .37, .30)), .002, (.55, .50, .42)),
            hairw=(hair_wild, _box((-.18, 1.46, -.15), (.18, 1.90, .27)), .0015, (.25, .17, .12)))
DETAIL.update(tunic=tunic_detail, rope=rope_detail, breeches=breeches_detail, wraps=wraps_detail, hairw=hair_wild_detail)

RAGGED = Look("ragged", ["head", "eyes", "arms", "legs", "hammer", "tunic", "rope", "breeches", "wraps", "hairw"],
              dict(head=4300, eyes=160, hairw=1500, arms=3000, legs=420, tunic=3100, rope=420, breeches=1000, wraps=1400, hammer=1100),
              cloth={"tunic"}, density=dict(head=1.8, eyes=2.5, arms=1.2, hairw=1., breeches=.8, wraps=.85, legs=.8),
              stiff=dict(eyes="k_head", hairw="k_head", hammer="weapon", rope="k_pelvis"), skin=("head", "arms", "legs"))
RAGGED.arm_from = .30; ALANTHOR.arm_from = .52; RAGGED.chest_from = 1.29; ALANTHOR.chest_from = 1.385
LOOKS = {"alanthor": ALANTHOR, "ragged": RAGGED}


if __name__ == "__main__":
    import sys, raster, lowpoly, wpaths as paths
    lk = LOOKS[sys.argv[2]] if len(sys.argv) > 2 else ALANTHOR; names = sys.argv[1].split(",") if len(sys.argv) > 1 and sys.argv[1] != "all" else [n for n in lk.parts if n not in lk.skin]; M = []
    s = b0["s1"]; M.append((s["V"].astype(F), s["T"], s["N"], (.80, .62, .52)))
    for n in names:
        f, (lo, hi), h, col = PART[n]; V, T, N = surface(*volume(f, lo, hi, max(h, .003) if n != "eyes" else h)); M.append((V, T, lowpoly.normals(V, T), col)); print(n, len(T), flush=True)
    S = lambda yaw, pitch=6, tgt=(0, .92, .05), dist=4.9, w=460, h=760: raster.shoot(M, tgt, yaw, pitch, dist, w=w, h=h, bg=(.42, .44, .46))
    raster.sheet([S(15), S(100), S(195), S(15, 6, (0, 1.52, .05), 1.9, 620), S(120, 8, (0, 1.52, .05), 1.9, 620), S(200, 10, (0, 1.40, .0), 2.4, 620)], 6, paths.OUT + "man.png")
