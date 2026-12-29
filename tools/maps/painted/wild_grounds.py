# wild_grounds.py - the grounds of the wild lands (grounds.py asks for them).
# Each list is sixteen: name, metres of a tile, (colour, relief). "Loam" is the
# roads' dirt on every map.
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from grounds import T, R, rec, recolour, noise, relief, strokes, leaves, mud, tile, lin

def small(a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((R, R), Image.BOX))
def ramp(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)

def clumps(beta, seed, widest=5):
    """Noise without its wide swells, 0..1: whatever is wider than a part of the tile is seen again in the next tile, and
    the ground shows its squares (Petalford, 2026-12-28). widest: how many of its largest shapes fit across a tile."""
    f = np.fft.fft2(np.random.default_rng(seed).normal(size=(T, T)))
    k = np.hypot(np.fft.fftfreq(T)[:, None], np.fft.fftfreq(T)[None]) * T
    k[0, 0] = 1
    a = np.real(np.fft.ifft2(f / k ** beta * (1 - np.exp(-(k / widest) ** 4))))
    lo, hi = np.percentile(a, (.2, 99.8))
    return np.clip((a - lo) / (hi - lo), 0, 1)

def grown(src, i, mean, own=.45, contrast=1.):
    """rec, for the approved turfs, with their bare spots grown over by grass from elsewhere in the tile: earth on green is seen
    again in every tile, and a meadow of many was full of small brown squares (Petalford and Trine Hollow, 2026-12-28)."""
    c, r = (a.copy() for a in tile(src, i)); c0, r0 = c.copy(), r.copy()
    red = ndi.gaussian_filter(c[..., 0] / np.maximum(c[..., 1], 1e-3), 7, mode="wrap")
    mid = np.median(red); wide = np.percentile(red, 99) - mid
    bare = ramp(ndi.maximum_filter(red, 15, mode="wrap"), mid + .10 * wide, mid + .34 * wide); left = bare.copy()
    all_bare = np.conj(np.fft.fft2(bare[::16, ::16]))
    for _ in range(3):                                                                          # each time from as far as covers most of what is left
        over = np.real(np.fft.ifft2(np.fft.fft2(left[::16, ::16]) * all_bare)); s = np.unravel_index(np.argmin(over), over.shape)
        b = np.roll(bare, (s[0] * 16, s[1] * 16), (0, 1)); w = left * (1 - b)
        c += (np.roll(c0, (s[0] * 16, s[1] * 16), (0, 1)) - c) * w[..., None]
        r += (np.roll(r0, (s[0] * 8, s[1] * 8), (0, 1)) - r) * small(w)[..., None]
        left = left * b
    return recolour(c, mean, own, contrast), r

def pool(seed):
    """Standing bog water: near black, duckweed drawn together in rafts, a little sky."""
    n, f = clumps(2.0, seed, 4), noise(1.2, seed + 1)
    c = np.array([.0125, .0165, .0135]) * (.7 + .7 * n[..., None])
    sky = ramp(clumps(2.4, seed + 2, 4), .60, .85)[..., None]
    c = c + (np.array([.050, .064, .062]) - c) * sky * .55
    def weed(d, r, x, y, i):
        s = r.uniform(3.0, 6.5); k = r.uniform(.70, 1.15)
        d.ellipse([x - s, y - s * .8, x + s, y + s * .8], fill=tuple(int(255 * v * k) for v in (.33, .37, .21)) + (255,))
    wc, wa = strokes(15000, seed + 3, weed)
    raft = ramp(n + .28 * (f - .5), .50, .58)[..., None]
    wa = wa * raft
    c = c * (1 - wa) + wc * wa
    return c, relief(np.clip(.22 + .08 * small(wa[..., 0]) + .02 * small(n), 0, 1), .25)

def bands(seed, hues, count, wander, contrast=.5):
    """Layered stone seen from the side: beds of different colours, thin dark seams, washed streaks. Repeats upward too."""
    r = np.random.default_rng(seed)
    y = np.arange(T)[:, None] / T + (noise(2.3, seed) - .5) * wander + (noise(1.4, seed + 1) - .5) * .010
    edges = np.sort(r.uniform(0, 1, count)); edges = edges - edges[0]
    tone = np.array([np.array(hues[r.integers(len(hues))]) * r.uniform(.82, 1.18) for _ in edges])
    y = y % 1.0
    k = np.searchsorted(edges, y, side="right") - 1
    c = tone[k].astype(np.float32)
    d = np.min([np.minimum(abs(y - e), 1 - abs(y - e)) for e in edges], 0)
    seam = np.exp(-(d / .0035) ** 2)
    c *= (1 - .42 * seam)[..., None]
    grain = noise(1.1, seed + 2); wash = noise(1.8, seed + 3)[:1].repeat(T, 0)
    c *= (1 + contrast * (grain - .5) + .30 * (wash - .5))[..., None]
    h = np.clip(.5 + .35 * ((k * 0.618) % 1 - .5) - .35 * seam + .4 * (grain - .5), 0, 1)
    return np.clip(c, 0, 1), relief(h, 1.3)

def facet(seed, mean, pale, veins=.5):
    """Inside a crystal: clear depths and milky clouds, long fine flaws, a few flat planes that catch the light. Matte: nothing here glows."""
    r = np.random.default_rng(seed)
    n, g = noise(2.2, seed), noise(1.5, seed + 1)
    pts = r.uniform(0, 1, (26, 2)); yy, xx = np.mgrid[:T, :T] / T
    d = np.full((T, T), 9.0); own = np.zeros((T, T), int)
    for i, (a, b) in enumerate(pts):
        dx, dy = abs(xx - a), abs(yy - b); dx, dy = np.minimum(dx, 1 - dx) * 2.6, np.minimum(dy, 1 - dy)
        q = dx + dy * .8; w = q < d; d = np.where(w, q, d); own[w] = i
    plane = r.uniform(-1, 1, 26)[own]
    cloud = ramp(n + .25 * plane, .42, .78)[..., None]
    c = np.array(mean) + (np.array(pale) - np.array(mean)) * cloud
    c = c * (1 + .20 * plane[..., None] + .22 * (g[..., None] - .5))
    def flaw(dr, q, x, y, i):
        l, a = q.uniform(20, 120), q.normal(1.35, .22)
        dr.line([x, y, x + l * np.cos(a), y + l * np.sin(a)], fill=(255, 246, 240, int(q.uniform(50, 150))), width=int(q.integers(1, 4)))
    fc, fa = strokes(260, seed + 2, flaw)
    c = c + (np.minimum(np.array(pale) * 1.25, 1) - c) * fa * veins
    return np.clip(c, 0, 1), relief(np.clip(.5 + .10 * plane + .10 * (g - .5), 0, 1), .5)

def gravel(base, hues, count, seed, size=(4, 13)):
    """Splinters scattered over a ground."""
    c, r_ = base
    def chip(d, g, x, y, i):
        n = g.integers(4, 6); s = g.uniform(*size); a0 = g.uniform(0, 6.28); st = g.uniform(1.0, 2.2); q = g.uniform(0, 3.14)
        p = [(s * np.cos(a0 + 6.283 * k / n) * st, s * np.sin(a0 + 6.283 * k / n)) for k in range(n)]
        p = [(x + u * np.cos(q) - v * np.sin(q), y + u * np.sin(q) + v * np.cos(q)) for u, v in p]
        h = hues[g.integers(len(hues))]; k = g.uniform(.72, 1.12)
        d.polygon([(u + 2.5, v + 3) for u, v in p], fill=(24, 20, 24, 130))
        d.polygon(p, fill=tuple(int(255 * min(1, t * k)) for t in h) + (255,))
        d.polygon([p[0], p[1], (x, y)], fill=tuple(int(255 * min(1, t * k * 1.16)) for t in h) + (255,))
        d.polygon([p[2], p[3], (x, y)], fill=tuple(int(255 * min(1, t * k * .80)) for t in h) + (255,))
    gc, ga = strokes(count, seed, chip)
    keep = ramp(clumps(1.7, seed + 1), .26, .42)[..., None] * ga
    r_ = r_.copy(); r_[..., 2] = np.clip(r_[..., 2] * .75 + .25 * small(keep[..., 0]), 0, 1)
    return c * (1 - keep) + gc * keep, r_

def petals(base, hues, count, seed):
    """Petals the wind has brought: small, pale, drawn together in drifts."""
    c, r_ = base
    def petal(d, g, x, y, i):
        s, a = g.uniform(3.2, 6.4), g.uniform(0, 3.14); h = hues[g.integers(len(hues))]; k = g.uniform(.82, 1.05)
        u, v = np.array([np.cos(a), np.sin(a)]) * s, np.array([-np.sin(a), np.cos(a)]) * s * .62; p = np.array([x, y])
        d.polygon([tuple(p + q) for q in (-u, -u * .3 + v, u * .6 + v * .9, u, u * .6 - v * .9, -u * .3 - v)], fill=tuple(int(255 * min(1, t * k)) for t in h) + (255,))
    pc, pa = strokes(count, seed, petal)
    w = pa * ramp(clumps(1.9, seed + 1), .30, .56)[..., None]
    return c * (1 - w) + pc * w, r_

def web(base, colour, seed):
    """Mycelium: pale threads that branch and knot over a ground."""
    c, r_ = base
    w = np.zeros((T, T), np.float32)
    for k in range(3):
        n = clumps(1.65, seed + 10 * k)
        w = np.maximum(w, np.exp(-((n - n.mean()) / (.014 + .007 * k)) ** 2) * (1 - .2 * k))
    knot = ramp(clumps(1.8, seed + 5), .60, .78)
    a = np.clip(w * ramp(clumps(2.0, seed + 7), .26, .50) * .9 + knot * .5, 0, 1)[..., None]
    r_ = r_.copy(); r_[..., 2] = np.clip(r_[..., 2] * .8 + .2 * small(a[..., 0]), 0, 1)
    return c + (np.array(colour) * (.8 + .4 * noise(1.0, seed + 9)[..., None]) - c) * a, r_

def sallowmere():
    turf = grown("span", 3, (.074, .072, .038), .6)
    loam = rec("span", 4, (.082, .063, .044), .6)
    moss = rec("citadel", 0, (.046, .054, .024), .6)
    return [
        ("Bog turf", 10.0, turf),
        ("Sphagnum", 9.0, rec("citadel", 0, (.064, .056, .030), .55)),
        ("Peat", 8.5, mud(rec("span", 4, (.050, .037, .026), .5), clumps(1.9, 21, 4))),
        ("Loam", 9.0, loam),
        ("Black pool", 15.0, pool(81)),
        ("Old flags", 9.5, rec("span", 8, (.135, .138, .108), .8)),
        ("Mire bed", 8.2, rec("citadel", 13, (.030, .032, .020), .6)),
        ("Root bank", 8.5, rec("citadel", 9, (.078, .066, .046), .6)),
        ("Hummock moss", 9.5, moss),
        ("Cypress litter", 8.0, leaves(rec("citadel", 1, (.056, .042, .027)), [(.33, .23, .14), (.29, .22, .14), (.35, .30, .18)], 1500, 91)),
        ("Bog stone", 8.5, rec("citadel", 9, (.108, .108, .088), .6)),
        ("Rubble", 8.0, rec("span", 5, (.098, .096, .074), .8)),
        ("Masonry", 6.4, rec("citadel", 15, (.118, .122, .098), .6)),
        ("Spare 1", 9.0, loam), ("Spare 2", 9.0, loam), ("Spare 3", 9.0, loam)]

def palecap():
    mould = leaves(rec("citadel", 1, (.112, .080, .050)), [(.40, .30, .20), (.33, .24, .16), (.46, .37, .25)], 900, 101)
    loam = rec("span", 4, (.185, .145, .102), .5)
    lichen = grown("span", 3, (.150, .146, .108), .5)
    return [
        ("Leaf mould", 9.0, mould),
        ("Deep moss", 9.5, rec("citadel", 0, (.060, .070, .034), .55)),
        ("Mycelium", 10.0, web(mould, (.42, .375, .29), 111)),
        ("Loam", 9.0, loam),
        ("Pale litter", 8.0, leaves(rec("citadel", 1, (.140, .108, .074)), [(.60, .52, .40), (.50, .40, .29), (.55, .38, .27)], 1700, 121)),
        ("Old flags", 9.5, rec("citadel", 6, (.180, .168, .138), .6)),
        ("Pond bed", 8.2, rec("citadel", 13, (.070, .066, .046), .6)),
        ("Chalk face", 8.5, rec("citadel", 9, (.250, .225, .182), .6)),
        ("Grey lichen", 9.5, lichen),
        ("Heath moss", 8.4, rec("citadel", 2, (.112, .084, .052), .5, .9)),
        ("Chalk", 20.0, rec("citadel", 8, (.265, .240, .196), .5)),
        ("Scree", 8.0, rec("span", 5, (.200, .182, .148), .5)),
        ("Masonry", 6.4, rec("citadel", 15, (.185, .172, .142), .7)),
        ("Spare 1", 9.0, loam), ("Spare 2", 9.0, loam), ("Spare 3", 9.0, loam)]

RED = [(.285, .108, .070), (.335, .150, .100), (.235, .080, .056), (.370, .225, .165), (.300, .122, .082), (.410, .300, .228)]
def redmarch():
    earth = rec("citadel", 4, (.285, .122, .066), .45)
    loam = rec("span", 4, (.345, .190, .118), .5)
    return [
        ("Red earth", 11.0, earth),
        ("Blown sand", 11.0, rec("citadel", 14, (.440, .236, .140), .4)),
        ("Sage flat", 9.5, grown("span", 3, (.190, .150, .092), .7)),
        ("Loam", 9.0, loam),
        ("Slickrock", 12.0, rec("citadel", 8, (.335, .148, .086), .4)),
        ("Old flags", 9.5, rec("citadel", 6, (.330, .215, .148), .6)),
        ("Wash gravel", 8.0, rec("span", 5, (.350, .215, .150), .6)),
        ("Banded rock", 8.5, bands(131, RED, 15, .030)),
        ("Pale shelf", 11.5, rec("citadel", 4, (.390, .245, .155), .45)),
        ("Dry grass", 9.5, grown("span", 1, (.330, .235, .112), .6)),
        ("Pan", 11.0, rec("citadel", 11, (.420, .290, .200), .5)),
        ("Masonry", 6.4, rec("citadel", 15, (.340, .205, .138), .7)),
        ("Spare 1", 9.0, loam), ("Spare 2", 9.0, loam), ("Spare 3", 9.0, loam), ("Spare 4", 9.0, loam)]

def trine_hollow():
    tundra = grown("span", 3, (.176, .190, .168), .30)
    loam = rec("span", 4, (.215, .178, .146), .5)
    chips = [(.84, .62, .60), (.76, .48, .47), (.88, .82, .78), (.60, .47, .43)]
    return [
        ("Silver steppe", 10.0, tundra),
        ("Feather grass", 10.5, grown("span", 1, (.268, .272, .222), .35)),
        ("Splinter field", 8.5, gravel(rec("span", 5, (.200, .168, .144), .5), chips, 1500, 141)),
        ("Loam", 9.0, loam),
        ("Blush moss", 9.0, rec("citadel", 0, (.232, .152, .140), .45)),
        ("Old flags", 9.5, rec("citadel", 6, (.225, .200, .176), .6)),
        ("Geode floor", 9.0, gravel(rec("citadel", 8, (.300, .180, .145), .4), chips, 2300, 151, (6, 18))),
        ("Slate face", 8.5, rec("citadel", 9, (.105, .096, .096), .5)),
        ("Shadow heath", 9.5, grown("span", 0, (.108, .118, .114), .30)),
        ("Slate", 20.0, rec("citadel", 8, (.120, .110, .110), .5)),
        ("Rose crystal", 7.0, facet(161, (.380, .135, .150), (.740, .460, .460))),
        ("Smoke crystal", 7.0, facet(171, (.150, .098, .072), (.380, .285, .225))),
        ("Milk crystal", 7.0, facet(181, (.460, .400, .365), (.760, .710, .665))),
        ("Masonry", 6.4, rec("citadel", 15, (.205, .186, .170), .7)),
        ("Spare 1", 9.0, loam), ("Spare 2", 9.0, loam)]

def petalford():
    meadow = grown("span", 1, (.140, .190, .070), .65)
    turf = grown("span", 0, (.128, .160, .078), .7)
    loam = rec("span", 4, (.225, .178, .122), .6)
    pink = [(.96, .80, .82), (.98, .90, .89), (.93, .70, .75), (.99, .95, .93)]
    return [
        ("Spring meadow", 10.0, meadow),
        ("Petal drift", 9.0, petals(meadow, pink, 9500, 191)),
        ("May flowers", 10.5, grown("span", 2, (.200, .222, .092), .8)),
        ("Loam", 9.0, loam),
        ("River shingle", 8.0, rec("span", 5, (.255, .240, .205), .6)),
        ("Old flags", 9.5, rec("span", 8, (.260, .250, .215), .9)),
        ("River bed", 8.2, rec("citadel", 13, (.085, .100, .078), .6)),
        ("Limestone face", 8.5, rec("citadel", 9, (.300, .280, .232), .6)),
        ("Terrace turf", 9.5, turf),
        ("Fallen blossom", 8.0, petals(rec("citadel", 0, (.092, .112, .050), .6), pink, 14000, 201)),
        ("Limestone", 20.0, rec("citadel", 8, (.320, .300, .252), .5)),
        ("Masonry", 6.4, rec("citadel", 15, (.270, .254, .215), .7)),
        ("Moss", 9.0, rec("citadel", 0, (.082, .112, .046), .6)),
        ("Spare 1", 9.0, loam), ("Spare 2", 9.0, loam), ("Spare 3", 9.0, loam)]
