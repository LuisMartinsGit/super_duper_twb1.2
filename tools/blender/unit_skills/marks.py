"""marks.py - the circles the skills draw on the ground (Blender's Python, for its numpy and its PNG writer):

    blender -b --factory-startup --python marks.py -- <out folder>

"Skill Marks.png", 2048 x 2048, four drawings of 1024: below left the Arrow Shower's circle, below right the call of the
Volleys, above left the Ranging Shot's sight, above right the ring of planted stakes and raised guards. In every one
    R  the line itself      G  its light about it, wide and soft      B  what fills in while the player is warned
The signs are those of the engines (siege_engines/kit.py). TWBSkillGround.shader draws them."""
import math, os, random, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, "..", "siege_engines")); sys.dont_write_bytecode = True
import bpy
from kit import GLYPHS

N = 1024; TAU = math.tau
ax = (np.arange(N) + .5) / N * 2 - 1; X, Y = np.meshgrid(ax.astype(np.float32), ax.astype(np.float32)); Rr = np.hypot(X, Y); An = np.arctan2(Y, X)
PX = 2 / N


class Mark:
    """Distance to the nearest line, drawn line by line where it matters."""
    def __init__(s): s.line = np.zeros((N, N), np.float32); s.fill = np.zeros((N, N), np.float32)

    def _put(s, d, w, k=1., box=None):
        v = np.clip((w - d) / PX * .5 + .5, 0, 1) * k; t = s.line if box is None else s.line[box]; np.maximum(t, v, out=t)

    def ring(s, r, w, k=1., arc=None):
        d = np.abs(Rr - r)
        if arc: a, b = (math.radians(q) for q in arc); m = ((An - a) % TAU) <= (b - a) % TAU; d = np.where(m, d, 9.)
        s._put(d, w, k)

    def seg(s, a, b, w, k=1.):
        lo = [min(a[i], b[i]) - w * 2 - .01 for i in (0, 1)]; hi = [max(a[i], b[i]) + w * 2 + .01 for i in (0, 1)]; i0, i1 = (int(max(0, (lo[0] + 1) / PX)), int(min(N, (hi[0] + 1) / PX + 1))); j0, j1 = (int(max(0, (lo[1] + 1) / PX)), int(min(N, (hi[1] + 1) / PX + 1)))
        if i0 >= i1 or j0 >= j1: return
        box = (slice(j0, j1), slice(i0, i1)); x, y = X[box], Y[box]; dx, dy = b[0] - a[0], b[1] - a[1]; t = np.clip(((x - a[0]) * dx + (y - a[1]) * dy) / max(dx * dx + dy * dy, 1e-9), 0, 1); s._put(np.hypot(x - a[0] - t * dx, y - a[1] - t * dy), w, k, box)

    def runes(s, r, size, count, seed, w=.055, k=1., turn=0.):
        rnd = random.Random(seed); last = -1
        for i in range(count):
            g = rnd.randrange(len(GLYPHS)); g = (g + 1) % len(GLYPHS) if g == last else g; last = g; a = TAU * i / count + math.radians(turn); c, q = math.cos(a), math.sin(a)
            P = lambda p: ((r + p[1] * size) * c + p[0] * size * q, (r + p[1] * size) * q - p[0] * size * c)
            for a_, b_ in GLYPHS[g]: s.seg(P(a_), P(b_), size * w, k)

    def rays(s, r0, r1, n, w, k=1., turn=0.):
        for i in range(n): a = TAU * i / n + math.radians(turn); c, q = math.cos(a), math.sin(a); s.seg((r0 * c, r0 * q), (r1 * c, r1 * q), w, k)

    def poly(s, r, n, w, k=1., turn=0.):
        p = [(r * math.cos(TAU * i / n + math.radians(turn)), r * math.sin(TAU * i / n + math.radians(turn))) for i in range(n)]
        for a, b in zip(p, p[1:] + p[:1]): s.seg(a, b, w, k)

    def done(s):
        g = s.line.copy(); wide = np.zeros_like(g)
        for sigma, k in ((3, .55), (9, .75), (26, .95)): wide = np.maximum(wide, blur(g, sigma) * k * (1.4 if sigma > 5 else 1))
        return np.dstack([s.line, np.clip(wide, 0, 1), np.clip(s.fill, 0, 1), np.ones_like(g)])


def blur(a, s):
    n = int(s * 3); k = np.exp(-.5 * (np.arange(-n, n + 1) / s) ** 2).astype(np.float32); k /= k.sum(); F = np.fft.rfft; m = a.shape[0] + 2 * n
    fk = F(k, m)
    for axis in (0, 1): f = np.fft.irfft(F(a, m, axis=axis) * (fk[:, None] if axis == 0 else fk[None, :]), m, axis=axis); a = np.take(f, np.arange(n, n + a.shape[axis]), axis=axis)
    return a.astype(np.float32)


def shower():
    """Where the arrows will fall: a double rim full of signs, a wheel of arrow points that face its middle."""
    s = Mark(); s.ring(.955, .0085); s.ring(.80, .0045); s.ring(.775, .0020, .7); s.runes(.878, .098, 26, 5); s.ring(.52, .0045); s.ring(.20, .0060); s.ring(.165, .0025, .8); s.runes(.60, .064, 16, 9, .055, .9, 6)
    s.poly(.752, 6, .0030, .8, 0); s.poly(.752, 6, .0030, .8, 30)
    for i in range(12):
        a = TAU * i / 12; c, q = math.cos(a), math.sin(a); P = lambda u, v: (u * c - v * q, u * q + v * c); L = .27 if i % 2 else .235; s.seg(P(.50, 0), P(L, 0), .0042); [s.seg(P(L, 0), P(L + .055, v), .0048) for v in (-.030, .030)]; [s.seg(P(.50, v), P(.455, 0), .0032, .8) for v in (-.022, .022)]
    s.poly(.115, 6, .0050); s.fill = np.where(Rr < .955, 1 - Rr / .955, 0).astype(np.float32); return s


def volleys():
    """The call to shoot faster, round the longbowman who gives it: chevrons that run outward, three rings, signs."""
    s = Mark(); s.ring(.94, .0060); s.ring(.68, .0045); s.ring(.655, .0022, .7); s.runes(.805, .115, 18, 21); s.ring(.36, .0060)
    for i in range(8):
        a = TAU * i / 8; c, q = math.cos(a), math.sin(a); P = lambda u, v: (u * c - v * q, u * q + v * c)
        for u in (.44, .51, .58): [s.seg(P(u - .045, v), P(u, 0), .0062, 1 if u < .5 else .75) for v in (-.060, .060)]
    s.poly(.34, 8, .0035, .8, 22.5); s.poly(.24, 4, .0045, 1, 0); s.poly(.24, 4, .0045, 1, 45); s.fill = np.where((Rr < .94) & (Rr > .1), Rr / .94, 0).astype(np.float32); return s


def sight():
    """Where the ranged shot will come down: a gunner's sight."""
    s = Mark(); [s.ring(.90, .0110, 1, (a + 9, a + 81)) for a in (0, 90, 180, 270)]; s.ring(.70, .0035, .8); s.ring(.40, .0070); s.rays(.70, .64, 72, .0022, .8); s.rays(.70, .58, 12, .0050); s.rays(1.0, .46, 4, .0075); s.rays(.30, .12, 4, .0060); s.ring(.045, .018); s.runes(.80, .070, 20, 33, .060, .85, 9)
    s.fill = np.where(Rr < .90, 1 - np.abs(Rr - .40), 0).astype(np.float32); return s


def guard():
    """Under what is raised to guard a man: a ring with six teeth, and marks between them."""
    s = Mark(); s.ring(.86, .0100); s.ring(.74, .0040, .8); s.runes(.62, .105, 12, 47, .060, .9); s.ring(.49, .0050)
    for i in range(6):
        a = TAU * i / 6 + math.pi / 6; c, q = math.cos(a), math.sin(a); P = lambda u, v: (u * c - v * q, u * q + v * c); [s.seg(P(.88, v), P(.99, 0), .0085) for v in (-.075, .075)]
    s.rays(.74, .86, 48, .0025, .7); s.fill = np.where(Rr < .86, Rr / .86, 0).astype(np.float32); return s


out = sys.argv[sys.argv.index("--") + 1]; os.makedirs(out, exist_ok=True); a = np.zeros((2 * N, 2 * N, 4), np.float32)
for k, f in enumerate((shower, volleys, sight, guard)): j, i = divmod(k, 2); a[j * N:(j + 1) * N, i * N:(i + 1) * N] = f().done(); print(f.__name__, flush=True)
i = bpy.data.images.new("m", 2 * N, 2 * N, alpha=False); i.colorspace_settings.name = "Non-Color"; i.pixels.foreach_set(a.ravel()); i.filepath_raw = out + "/Skill Marks.png"; i.file_format = "PNG"; i.save(); print(os.path.getsize(out + "/Skill Marks.png") // 1024, "KB")
