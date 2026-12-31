"""paint.py - the colours: what each part is made of, and the light that is painted into it.

The game's light is soft, so the shape is in the paint as well (the Dota 2 character art guide): corners are darker,
what looks up is lighter, and he grows lighter from his boots to his head; his strongest colour is the player's, high
on him. Colours are written as one sees them.

He is painted with the Spearman's hand (Spearman_L1_Albedo.png, measured): broad strokes in place of fine thread, a
light from above and ahead painted into every surface, deep shade where one piece lies on another, edges rubbed pale;
weathered red-brown skin, mid-brown leather, steel that leans to blue."""
import numpy as np
from sdf import *
import man, body

CLOTH = .30                                   # how light the player's cloth is before its folds, linear (see cloth.py)
dec = lambda c: np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
enc = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
ease = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
bump = lambda d, w: np.exp(-(np.maximum(d, 0) / w) ** 2)
MASKS = dict(np.load(body.paths.HUMAN + "masks.npz"))


def mask(name, uv):
    """One of the base mesh's own masks (lips, ears, eyelids, nails) at places of its sheet."""
    m = MASKS[name]; h, w = m.shape; x = np.clip(uv[:, 0] * w - .5, 0, w - 1.001); y = np.clip((1 - uv[:, 1]) * h - .5, 0, h - 1.001); i = x.astype(int); j = y.astype(int); a = x - i; b = y - j
    return ((m[j, i] * (1 - a) + m[j, i + 1] * a) * (1 - b) + (m[j + 1, i] * (1 - a) + m[j + 1, i + 1] * a) * b).astype(F) / 255


def noise(p, scale, seed=0):
    """Soft blotches in space, 0..1: sums of waves, cheap and without seams."""
    r = np.random.default_rng(seed); k = r.normal(size=(9, 3)); k = k / np.linalg.norm(k, axis=1, keepdims=True) * scale * r.uniform(.6, 1.6, (9, 1)); f = r.uniform(0, 6.28, 9)
    return np.clip(.5 + sum(np.sin(p @ k[i].astype(F) + F(f[i])) for i in range(9)) / 8., 0, 1).astype(F)


def grain(p, scale, seed=0): return (noise(p, scale, seed) * .5 + noise(p, scale * 2.3, seed + 50) * .3 + noise(p, scale * 5.1, seed + 99) * .2).astype(F)


def weave(S, n, pitch, twill=0., bone=0.):
    """Threads: -1..1. Plain if twill is nought; else ribs that lean, turning every `bone` metres (herringbone)."""
    w = np.abs(n) ** 4 + F(1e-9); w /= w.sum(1, keepdims=True); k = F(2 * np.pi / pitch); out = np.zeros(len(S), F)
    for ax, (a, b) in enumerate(((2, 1), (0, 2), (0, 1))):
        u, v = S[:, a], S[:, b]
        if twill: s = np.where(np.floor(u / bone) % 2 == 0, 1., -1.) if bone else 1.; t = np.sin(k * (v + twill * s * u))
        else: t = np.sin(k * u) * np.sin(k * v)
        out += w[:, ax] * t
    return out


def brush(p, seed=0):
    """Broad strokes of a brush, 0..1: longer than they are wide, some down him, some across."""
    return np.clip(.55 * noise(p * A(1., .45, 1.), 26, seed) + .45 * noise(p * A(.55, 1., .55), 48, seed + 31), 0, 1).astype(F)


def mix(a, b, t): t = np.asarray(t, F)[:, None]; return a * (1 - t) + np.asarray(b, F) * t
def flat(col, n): return np.tile(np.asarray(col, F), (n, 1))


SKIN = A(.775, .560, .445); HAIR = A(.200, .140, .100); LINEN = A(.800, .765, .670); LEATHER = A(.420, .280, .175); DARK = A(.300, .200, .155); WOOL = A(.270, .245, .225)
BRASS = A(.720, .560, .270); STEEL = A(.370, .430, .520); WOOD = A(.520, .385, .245); LIP = A(.620, .365, .330); TAN = A(.627, .471, .274)
EYE = man.EYE; MOUTH = None; HS = float(man.HS)
KEY = unit((-.35, .80, .50))                 # the light the painter had in mind: from above, ahead of him and to his right


def _laid_brow():
    """His eyebrows' line, on a head of a real man's size, brought onto his: lowered as the targets lowered his brow."""
    i, o = body.H.RAW["targets"]["eyebrows/eyebrows-trans-down"]; down = float(np.abs(o[:, 1]).max()) * .1 * body.pose.DETAILS.get("eyebrows/eyebrows-trans-down", 0.)
    pts = np.array([(.0100, 1.6565, .16), (.0200, 1.6603, .16), (.0320, 1.6617, .16), (.0440, 1.6610, .15), (.0545, 1.6577, .14), (.0625, 1.6525, .13)], F) - A(0, down * .8, 0); return laid(man.skin, man.hd(pts), 24)     # low and level: a heavy brow
BROW = _laid_brow()


def skin(S, n, x):
    """His skin: weathered, redder where blood is near (cheeks, nose, ears, knuckles), duller where his beard is shaved.
    What is said of his face is said on a head of a real man's size (man.unhd)."""
    q = both(S); y = S[:, 1]; N = len(S); qh = man.unhd(q); Sh = man.unhd(S); yh = qh[:, 1]; zh = qh[:, 2]; c = flat(SKIN, N) * (.94 + .12 * brush(S, 1))[:, None]; c = c * (1 + (.06 * (noise(S, 110, 2) - .5))[:, None] * A(1., -.5, -.8)); head = ease(1.49, 1.53, yh)
    red = bump(L(qh - A(.047, 1.607, .112)) - .010, .022) + .75 * bump(L(qh - A(0, 1.604, .170)) - .004, .015) + .9 * bump(L(qh - A(.084, 1.622, .048)) - .010, .016) + .40 * bump(L(qh - A(0, 1.548, .140)) - .008, .014)
    hand = ease(1.04, 1.00, y) * (np.abs(S[:, 0]) > .34); red = red * head + .60 * hand * np.clip(x["edge"] * 1.6, 0, 1) + .30 * bump(L(q - man.EL) - .03, .04)
    c = c * (1 + .12 * np.clip(red, 0, 1.2)[:, None] * A(1., -.60, -.66)); c = c * (1 - .06 * hand[:, None] * A(.2, .6, 1.) * noise(S, 90, 3)[:, None])
    c = mix(c, A(.47, .25, .21), np.clip(x["cav"] * 1.3 - .1, 0, 1) * (.52 - .16 * head))                                       # folds of the skin, nostrils, the ear's hollow
    c = c * (1 + .10 * np.clip(x["edge"] * 1.5 - .25, 0, 1) * (1 - .5 * head))[:, None]                                             # knuckles, the bone of the wrist and the elbow, rubbed lighter
    if "uv0" in x:
        uv = x["uv0"]; lips = mask("lips", uv) * head; c = mix(c, LIP * (.92 + .16 * noise(S, 300, 4))[:, None], .55 * lips)
        nail = mask("fingernails", uv) * hand; c = mix(c, A(.80, .66, .60), .7 * nail); ear = mask("ears", uv) * head; c = c * (1 + .10 * ear[:, None] * A(1., -.5, -.6)); lid = mask("eyelids", uv) * head; c = c * (1 - .12 * lid[:, None] * A(.4, .9, 1.))
    else: lips = np.zeros(N, F)
    beard = head * ease(1.622, 1.585, yh) * ease(.035, .075, zh) * (1 - .9 * lips) * (1 - bump(L(qh - A(0, 1.607, .165)) - .012, .010)); beard = np.maximum(beard, head * ease(1.60, 1.575, yh) * ease(.0, .05, zh) * ease(1.50, 1.535, yh))
    c = mix(c, A(.44, .36, .34) if LOOK == "alanthor" else HAIR * 1.5, (.30 if LOOK == "alanthor" else .60) * beard * (.55 + .45 * grain(Sh, 1500, 5)))                                                    # shaved, and showing
    bd = tube(q, BROW, list(np.array([.0016, .0030, .0036, .0032, .0021, .0009]) * HS)); c = mix(c, HAIR * 1.15, ease(.0030, -.0016, bd + .0013 * (grain(Sh, 1800, 6) - .5)) * (.62 + .30 * grain(Sh, 2600, 26)) * head)
    e = L(q - EYE) - man.EYE_R; rim = ease(.0038, .0002, e) * head * (zh > .13); c = mix(c, A(.27, .16, .13), .70 * rim)                                                  # the lids' edge and lashes
    hl = HAIRLINE[LOOK](q) + .0045 * HS * (grain(Sh, 700, 7) - .5); on = ease(.0035 * HS, -.0035 * HS, hl) * head; st = grain(Sh * A(1., .25, 1.), 2400, 27); c = mix(c, HAIR * (.80 + .55 * st)[:, None], on * (.80 + .20 * st))   # cropped hair, thinning at its line
    soot = (.30 * bump(L(qh - A(.058, 1.598, .100)) - .006, .016) * (S[:, 0] > 0) + .22 * bump(L(Sh - A(-.030, 1.700, .135)) - .008, .014)) * head + .30 * hand * noise(S, 70, 28) ** 2 + .16 * (1 - head) * (1 - hand) * noise(S, 45, 29) ** 2
    soot = soot * GRIME[LOOK] + (GRIME[LOOK] - 1) * .10 * noise(S, 26, 31) ** 2; c = mix(c, A(.34, .29, .26), np.clip(soot, 0, .6) * (.4 + .6 * grain(S, 500, 30)))                                              # the day's work on him
    return c, 0, 0, .75


def eyes(S, n, x):
    """White, iris, pupil and a light in each eye. He looks ahead and a little down."""
    N = len(S); s = np.where(S[:, 0] > 0, 1., -1.).astype(F); cen = EYE * A(1, 1, 1) * np.stack([s, np.ones(N, F), np.ones(N, F)], 1); d = (S - cen) / man.EYE_R; g = unit((-.02, -.025, 1.)); gz = np.stack([g[0] * s, np.full(N, g[1]), np.full(N, g[2])], 1).astype(F)
    ang = np.arccos(np.clip((d * gz).sum(1), -1, 1)); c = flat((.870, .850, .815), N) * (1 - .22 * ease(.60, 1.2, ang))[:, None]; c = c * (1 + .10 * ease(.5, 1.0, ang)[:, None] * A(1., -.6, -.7) * noise(S, 900, 8)[:, None])
    phi = np.arctan2(d[:, 1] - gz[:, 1] * 0, d[:, 0]); fib = .5 + .5 * np.sin(phi * 34 + 5 * noise(S, 1500, 9)); iris = A(.300, .215, .125) * (1.28 - .62 * ease(.14, .385, ang))[:, None] * (.86 + .28 * fib)[:, None]
    c = mix(c, iris, ease(.395, .365, ang)); c = mix(c, A(.090, .060, .045), .8 * ease(.345, .392, ang) * ease(.41, .385, ang)); c = mix(c, A(.030, .024, .024), ease(.150, .125, ang))
    hi = unit((-.26, .30, 1.)); c = mix(c, A(.98, .98, .96), ease(.085, .045, np.arccos(np.clip(d @ hi, -1, 1)))); return c, 0, 0, .45                # little of the socket's shade: his eyes are to be seen from far


def hair(S, n, x):
    """Dark hair in strands that run from his brow back over his head: nothing in it points at his crown."""
    q = man.unhd(S) - A(0, 1.66, .03); t = np.arctan2(q[:, 0], q[:, 1]); streak = .5 + (.5 * ease(.025, .065, np.hypot(q[:, 0], q[:, 1]))) * np.sin(t * 15 + 12 * noise(S, 22, 3) + q[:, 2] * 30); c = flat(HAIR, len(S)) * (.62 + .46 * streak * (.4 + .6 * noise(S, 60, 4)) + .18 * brush(S, 4))[:, None]
    c = c * (1 + .42 * ease(.2, .9, x["edge"]))[:, None] * (1 - .30 * np.clip(x["cav"] * 1.4, 0, 1))[:, None]; return c, 0, 0, .9


def linen(S, n, x):
    """His shirt: unbleached linen, greyer where it is handled."""
    w = weave(S, x["n"], .0036); c = flat(LINEN, len(S)) * (.90 + .13 * brush(S, 5) + .008 * w)[:, None]; c = c * (1 + (.05 * (noise(S, 110, 15) - .5))[:, None] * A(.6, .1, -1.))
    q = both(S); dirt = .30 * bump(np.abs((q - man.ROLL) @ man.U + .022) - .016, .014) * ease(.17, .11, capsule(q, man.SH, man.EL, 0.)) + .22 * bump(np.abs(man.collar_t(q) - .014) - .014, .009) * ease(.145, .11, man.neck_r(q))
    c = mix(c, A(.60, .55, .46), dirt * (.5 + .5 * grain(S, 300, 16))); c = mix(c, A(.54, .49, .41), .60 * np.clip(x["cav"] * 1.3, 0, 1)); c = c * (1 + .07 * ease(.4, .9, x["edge"]))[:, None]; return c, 0, 0, 1.


def cloth(seed, dark=1.):
    def f(S, n, x):
        """The player's cloth: a heavy wool, grey here (the game dyes it), lighter on its worn edges, dark in its folds."""
        w = weave(S, x["n"], .0042, twill=1., bone=.014); g = np.full(len(S), CLOTH * dark, F) * (.82 + .26 * brush(S, seed) + .030 * w) * (1 + .34 * ease(.35, .95, x["edge"])) * (1 - .40 * np.clip(x["cav"] * 1.3, 0, 1)); return np.repeat(enc(np.clip(g, 0, 1))[:, None], 3, 1), np.ones(len(S), F), 0, 1.
    return f


def vest(S, n, x):
    c, m, _, k = cloth(6)(S, n, x); r = man.BUTTON_R + .0008; b = np.min([L(S - man.BUTTON[yb]) for yb in man.BUTTONS], 0); isb = b < r; shine = np.clip(.72 + .5 * x["n"][:, 1] + .25 * x["n"][:, 2], .5, 1.35)
    c = np.where(isb[:, None], BRASS * shine[:, None], c); m = np.where(isb, 0, m); c = c * (1 - .40 * (bump(b - r, .0050) * ~isb))[:, None]; return c, m, isb * 1., k


def cap(S, n, x):
    c, m, _, k = cloth(12, 1.04)(S, n, x); peak = (ellipsoid(S, man.PEAK["c"], man.PEAK["r"], man.PEAK["R"]) < .005) & (S[:, 2] > man.PEAK["c"][2] - .035 * HS); g = dec(c[:, 0]) * np.where(peak, .78, 1.); return np.repeat(enc(g)[:, None], 3, 1), m, 0, k


def leather(base, seed=7, wear=1.):
    def f(S, n, x):
        """Leather: blotched by use, dark in its creases, rubbed pale and tan along edges."""
        base_ = np.asarray(base, F); c = flat(base_, len(S)) * (.80 + .34 * brush(S, seed))[:, None]; c = c * (1 + (.10 * (noise(S, 60, seed + 2) - .5))[:, None] * A(1., .1, -.9))
        c = mix(c, base_ * 1.45 + TAN * .28, wear * .72 * ease(.25, .85, x["edge"]) * (.55 + .45 * grain(S, 260, seed + 3))); c = mix(c, base_ * .42, .66 * np.clip(x["cav"] * 1.4, 0, 1)); c = c * (.98 + .04 * grain(S, 1300, seed + 4))[:, None]; return c, 0, 0, 1.
    return f


def belt(S, n, x):
    c, _, _, k = leather(DARK * .92, 21)(S, n, x); q = both(S); buckle = box(S, man.BUCKLE, (.036, .033, .011), .005) < .0012 if man.BUCKLE is not None else np.zeros(len(S), bool)
    c = np.where(buckle[:, None], BRASS * np.clip(.70 + .5 * x["n"][:, 1] + .3 * x["n"][:, 2], .5, 1.4)[:, None], c); return c, 0, buckle * 1., k


def apron(S, n, x):
    c, _, _, k = leather(LEATHER, 31, 1.1)(S, n, x); y = S[:, 1]; c = mix(c, LEATHER * .60, .40 * ease(.74, .58, y) * noise(S, 22, 33)); c = mix(c, A(.20, .16, .13), .35 * bump(L((S - A(-.05, .70, .12)) * A(1, .6, 0)) - .02, .03) * noise(S, 70, 34)); return c, 0, 0, k


def wool(S, n, x):
    """His trousers: dark wool, dusty towards the boots and pale on the knees."""
    w = weave(S, x["n"], .0040, twill=1.); c = flat(WOOL, len(S)) * (.84 + .24 * brush(S, 9) + .012 * w)[:, None]; q = both(S)
    c = mix(c, A(.39, .35, .31), .34 * bump(L(q - man.KN - A(0, 0, .085)) - .035, .055) * noise(S, 30, 10)); c = mix(c, A(.36, .31, .26), .40 * ease(.60, .40, S[:, 1]) * noise(S, 26, 11)); c = mix(c, WOOL * .45, .58 * np.clip(x["cav"] * 1.3, 0, 1)); c = c * (1 + .16 * ease(.4, .9, x["edge"]))[:, None]; return c, 0, 0, 1.


def boots(S, n, x):
    c, _, _, k = leather(DARK, 41, 1.1)(S, n, x); y = S[:, 1]; c = mix(c, A(.090, .072, .062), ease(.036, .028, y)); c = mix(c, A(.36, .29, .22), .45 * ease(.16, .03, y) * noise(S, 30, 43) * ease(.028, .040, y)); c = mix(c, DARK * 1.6, .30 * bump(L(both(S) - A(man.AN[0] + .004, .075, .150)) - .025, .035) * grain(S, 120, 44)); return c, 0, 0, k


def hammer(S, n, x):
    K = float(man.HK); t = (S - man.G) @ man.AX; r3 = (S - man.G) - np.outer(t, man.AX); r = L(r3); c = flat(WOOD, len(S)) * (.78 + .32 * (.5 + .5 * np.sin(r * 700 + t * 45 + 6 * noise(S, 20, 13))))[:, None]; c = mix(c, WOOD * .55, .5 * bump(np.abs(t - .0) - .13, .05) * noise(S, 60, 17)); metal = np.zeros(len(S), F)
    grip = (t > -.127) & (t < .122) & (r > .019 * K); c = np.where(grip[:, None], DARK * (.72 + .42 * (.5 + .5 * np.sin(t * 300 + np.arctan2(r3 @ man.SIDE, r3 @ man.STRIKE))))[:, None], c)
    st = (t < -.268) | ((t > .395) & (r > .0185)) | (L(S - man.HEAD_AT) < .16 * float(man.HL) + .02) & (r > .0185); steel = flat(STEEL, len(S)) * (.70 + .32 * brush(S, 14) * (.7 + .3 * grain(S, 500, 18)))[:, None]; steel = mix(steel, A(.70, .76, .84), .85 * ease(.2, .75, x["edge"])); steel = mix(steel, A(.30, .21, .16), .28 * np.clip(x["cav"] * 2, 0, 1) + .12 * noise(S, 45, 19) ** 3)
    c = np.where(st[:, None], steel, c); metal = np.where(st, 1, metal)
    br = (np.abs((S - man.HEAD_AT) @ man.STRIKE) < .031) & (L(S - man.HEAD_AT) < .09 * K) & (r > .03 * K) | (t > .524 + .054 * K); c = np.where(br[:, None], BRASS * (.74 + .45 * ease(.2, .8, x["edge"]))[:, None], c); return c, 0, np.maximum(metal, br), 1.


def tunic(S, n, x):
    """The Age 0 Worker's one garment: coarse cloth in the player's colour, faded, grimed, mended with what was at hand."""
    N = len(S); w = weave(S, x["n"], .0050); y = S[:, 1]; g = np.full(N, CLOTH * .92, F) * (.78 + .32 * brush(S, 51) + .040 * w) * (1 + .34 * ease(.35, .95, x["edge"])) * (1 - .40 * np.clip(x["cav"] * 1.3, 0, 1))
    g = g * (1 + .30 * ease(1.34, 1.47, y) * noise(S, 18, 52)); grime = np.clip(.75 * noise(S, 17, 53) * noise(S, 41, 55) * 2.2 * (.35 + .65 * ease(1.10, .68, y)) + .45 * ease(.80, .66, y) * noise(S, 60, 56) + .30 * bump(np.abs(y - 1.006) - .016, .028) + .35 * bump(capsule(both(S), man.SH + A(0, -.07, 0), man.SH + A(-.02, -.2, .02), 0.) - .05, .045), 0, 1)
    g = g * (1 - .78 * np.clip(grime * 1.7, 0, 1) * (.7 + .3 * grain(S, 260, 57)))                                                                                                        # bleached on the shoulders, grimed below and where he sweats
    c = np.repeat(enc(np.clip(g, 0, 1))[:, None], 3, 1); m = np.ones(N, F); hempc = A(.58, .50, .37)
    fray = (x["edge"] > .72) & (grain(S, 1100, 59) > .45); c = np.where(fray[:, None], A(.62, .58, .50), c); m = np.where(fray, 0, m)                                                                                  # worn through to the thread
    for (ctr, (hw, hh), turn), tone in zip(man.PATCHES, (1., .82, 1.12)):
        q = (S - ctr) @ rot((0, 0, 1), turn); inside = (np.abs(q[:, 0]) < hw) & (np.abs(q[:, 1]) < hh) & (np.abs(q[:, 2]) < .06); edge = np.minimum(hw - np.abs(q[:, 0]), hh - np.abs(q[:, 1]))
        pc = hempc * tone * (.80 + .30 * brush(S, 54) + .04 * w)[:, None]; st = inside & (edge < .0105) & (edge > .0050) & (np.sin((q[:, 0] + q[:, 1]) * 560) > .1); pc = np.where(st[:, None], A(.20, .17, .14), pc); c = np.where(inside[:, None], pc, c); m = np.where(inside, 0, m)
    return c, m, 0, 1.


def hemp(base, seed):
    def f(S, n, x):
        """Rough undyed cloth, dirty."""
        w = weave(S, x["n"], .0048); c = flat(base, len(S)) * (.80 + .30 * brush(S, seed) + .030 * w)[:, None]; c = c * (1 + (.08 * (noise(S, 90, seed + 1) - .5))[:, None] * A(1., .2, -1.)); c = mix(c, np.asarray(base) * .50, .40 * noise(S, 22, seed + 2) ** 2 + .52 * np.clip(x["cav"] * 1.3, 0, 1))
        c = mix(c, np.asarray(base) * 1.38, .42 * ease(.4, .95, x["edge"])); return c, 0, 0, 1.
    return f


def rope(S, n, x):
    a = np.arctan2(S[:, 0], S[:, 2] - .03); tw = .5 + .5 * np.sin(a * 110 + (S[:, 1] - 1.006) * 500); c = flat((.62, .51, .33), len(S)) * (.70 + .40 * tw * (.6 + .4 * grain(S, 700, 61)))[:, None]; c = mix(c, A(.34, .27, .18), .55 * np.clip(x["cav"] * 1.5, 0, 1)); return c, 0, 0, 1.


def wraps(S, n, x):
    c, _, _, k = hemp(A(.58, .53, .44), 71)(S, n, x); y = S[:, 1]; c = mix(c, A(.34, .29, .23), .55 * ease(.18, .04, y) * (.5 + .5 * noise(S, 35, 73))); c = mix(c, A(.16, .12, .09), ease(.031, .024, y)); return c, 0, 0, k


def iron_hammer(S, n, x):
    """The Age 0 hammer: the same tool with nothing fine about it - black iron on a grey, weathered shaft."""
    c, _, metal, k = hammer(S, n, x); iron = flat((.215, .205, .200), len(S)) * (.70 + .40 * noise(S, 60, 81) * (.6 + .4 * grain(S, 400, 82)))[:, None]; iron = mix(iron, A(.50, .49, .48), .55 * ease(.3, .85, x["edge"])); iron = mix(iron, A(.34, .20, .13), .30 * noise(S, 38, 83) ** 2)
    st = (metal > .5); c = np.where(st[:, None], iron, c * A(.80, .84, .90)); return c, 0, st * 1., k


PAINT = dict(head=skin, arms=skin, legs=skin, eyes=eyes, hair=hair, hairw=hair, shirt=linen, vest=vest, belt=belt, apron=apron, trousers=wool, boots=boots, cap=cap, hammer=hammer, tunic=tunic, rope=rope, breeches=hemp(A(.47, .41, .32), 65), wraps=wraps)
BY_LOOK = dict(ragged=dict(hammer=iron_hammer)); LOOK = "alanthor"; HAIRLINE = dict(alanthor=man.hairline, ragged=man.hairline_wild); GRIME = dict(alanthor=1., ragged=2.2)


def lit(base, x, cloth, k=1.):
    """The light painted in: from above and ahead of him, less in corners and under roofs, less at his feet; shade leans
    to blue, light to gold."""
    occ, sky, y = x["occ"], x["sky"], x["S"][:, 1]; key = np.clip(x["n"] @ KEY, -1, 1); up = np.clip(x["lown"][:, 1], -1, 1)
    l = (1 - .68 * k * occ) * (1 - .26 * k * (1 - sky)) * (.76 + .24 * np.clip(y / 1.5, 0, 1)) * (.91 + .12 * up) * (1 + .15 * k * key)
    c = base * l[:, None]; tint = 1 + (l[:, None] - .78) * A(.10, .0, -.14); return np.where((np.broadcast_to(np.asarray(cloth, F), l.shape) > .5)[:, None], c, np.clip(c * tint, 0, 1))


def sheets(look, baked):
    """{sheet: (colour, mask, normal map)} as the review page's shader reads them."""
    global LOOK
    out = {}; LOOK = look.name
    for sheet, d in baked["sheets"].items():
        t = d["tex"]; H, W = t["part"].shape; c = np.zeros((H, W, 3), F); m = np.zeros((H, W, 3), F)
        for k, n in enumerate(d["names"]):
            q = t["part"] == k; x = {a: t[a][q] for a in ("S", "n", "occ", "sky", "cav", "edge", "lown")}
            if n in look.skin: x["uv0"] = t["uv0"][q]
            r = BY_LOOK.get(look.name, {}).get(n, PAINT[n])(x["S"], x["n"], x); base, cloth, metal = r[:3]; c[q] = lit(np.asarray(base, F), x, cloth, r[3] if len(r) > 3 else 1.); m[q, 0] = cloth; m[q, 2] = metal
        got = t["part"] >= 0; out[sheet] = (bake_fill(np.clip(c, 0, 1), got), bake_fill(m, got), bake_fill(np.where(got[..., None], t["nm"], A(.5, .5, 1.)), got))
    return out


def bake_fill(img, got):
    import bake; return bake.fill(img, got, 10)


def dyed(c, m, team):
    """A sheet as the page shows it for a player's colour (cloth.py's page())."""
    t = dec(np.asarray(team, float)); l = t @ np.array([.2126729, .7151522, .0721750]); g = dec(c[..., 1:2]); col = np.clip(t * g / .335 + max(.05 - l, 0) * .45 * ease(.02, .40, g), 0, .92); return np.where(m[..., 0:1] > .5, enc(col), c)
