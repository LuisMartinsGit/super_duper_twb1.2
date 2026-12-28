"""ground.py - the review page's cursed ground, ten metres of it, to look like the game's (TWBCurseGround.hlsl): pale sage facets,
violet where no light gets.   python ground.py <out.jpg>"""
import sys
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree

N, L = 1024, 10.0; q = np.random.default_rng(5); sun = np.array([-.45, .72, .52]); sun /= np.linalg.norm(sun)


def heap(count, slope, size):
    """Crystals side by side: every pixel's facet and height. A cell falls off towards each neighbour by a plane."""
    p = q.uniform(0, L, (count, 2)); s = q.uniform(*slope, count); top = q.uniform(0.25, 0.8, count) * size; W = np.concatenate([p + [i * L, j * L] for i in (-1, 0, 1) for j in (-1, 0, 1)]); own = np.tile(np.arange(count), 9); tree = cKDTree(W)
    y, x = np.mgrid[0:N, 0:N]; X = (np.stack([x, y], -1).reshape(-1, 2) + .5) * L / N; d, i = tree.query(X, 9); a = W[i[:, 0]]; b = W[i[:, 1:]]; v = b - a[:, None]; l = np.linalg.norm(v, axis=2); u = v / l[..., None]; far = l / 2 - ((X - a)[:, None] * u).sum(2)
    r = np.random.default_rng(9).uniform(.45, 1.7, (count, count)); k = s[own[i[:, 0]]][:, None] * r[own[i[:, :1]], own[i[:, 1:]]]; h = far * k; j = h.argmin(1); m = np.arange(len(X)); h = h[m, j]; t = top[own[i[:, 0]]]; n = np.stack([u[m, j, 0] * k[m, j], np.ones(len(X)), u[m, j, 1] * k[m, j]], 1); flat = h > t; c = own[i[:, 0]]; n[flat] = np.stack([.25 * np.sin(c * 7.), np.ones(len(c)), .25 * np.cos(c * 5.)], 1)[flat]
    two = np.sort(far * k, 1); edge = np.minimum(np.abs(two[:, 1] - two[:, 0]), np.abs(np.minimum(two[:, 0], 9) - t)); return np.minimum(h, t), n / np.linalg.norm(n, axis=1)[:, None], edge, far.min(1), q.uniform(-1, 1, count)[c]


big, small = heap(90, (.5, 1.1), .75), heap(300, (.6, 1.4), .40); use = small[0] + .10 > big[0]; h, n, e, rim, tone = (np.where(use if a.ndim == 1 else use[:, None], b, a) for a, b in zip(big, small))
light = np.clip(n @ sun, 0, 1); x = .13 + .60 * light + .10 * tone + .34 * np.clip(h, 0, .5) - .17 * np.clip(1 - rim / .07, 0, 1); x = np.clip(x + .16 * np.clip(1 - e / .018, 0, 1), 0, 1); st = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1)[:, None]
INK, VIO, GRN, PAL = map(np.array, ((.06, .045, .10), (.12, .095, .185), (.17, .205, .15), (.42, .47, .355))); c = INK + (VIO - INK) * st(.10, .34, x); c = c + (GRN - c) * st(.34, .56, x); c = c + (PAL - c) * st(.60, 1.02, x)
Image.fromarray((np.clip(c, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8).reshape(N, N, 3)).save(sys.argv[1], quality=82)
