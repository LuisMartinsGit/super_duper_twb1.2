# plan.py - where everything goes on a painted map, from its layout.
#
# Run:  python tools/maps/painted/plan.py <map>   (after models.py: it reads kit.csv)
# Reads heights.r16, the masks and layout.json of the layout; writes the ground
# masks, the paint and the water's painting into the kit, the minimap beside the
# scene, and trees.csv, works.csv and the undergrowth's images into the plan.
# Arrays run south to north (row 0 = south); pictures are saved north up.
import sys, csv, json, time
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from maps import MAPS, MAX_H, WATER, WADE
from grounds import srgb, lin

class Map:
    def __init__(self, m):
        self.m, self.S, self.Sz = m, m.size, m.sizez
        S, Sz = self.S, self.Sz
        self.h = np.fromfile(m.layout + "/heights.r16", "<u2").reshape(m.res, m.res).astype(np.float32) / 65535 * MAX_H
        gz, gx = np.gradient(self.h, Sz / (m.res - 1), S / (m.res - 1))
        self.gx, self.gz = gx, gz
        self.layout = json.load(open(m.layout + "/layout.json", encoding="utf-8"))
        # 1 m working grid, samples on whole metres
        self.n, self.nz = S + 1, Sz + 1
        img = lambda f: np.asarray(Image.open(f"{m.layout}/{f}.png"))[::-1].astype(np.float32) / 255
        self.nowalk, self.forest, self.dirt = img("nowalk") > .5, img("forest") > .5, img("dirt") > .5
        self.mtn = self.nowalk & ~self.forest
        self.H = self.at(self.h)
        self.slope = self.at(np.hypot(gx, gz))
        self.wet = self.H < WATER
        self.steep = self.slope > 1.0
        self.walk = ~self.nowalk & ~self.steep & (self.H > WATER - WADE)
        self.deep = self.H <= WATER - WADE
        self.d_walk = ndi.distance_transform_edt(~self.walk)
        self.d_block = ndi.distance_transform_edt(self.walk)
        self.d_wet = ndi.distance_transform_edt(~self.wet)
        self.d_cliff = ndi.distance_transform_edt(~(self.steep & ~self.wet))
        self.d_forest = ndi.distance_transform_edt(~self.forest)
        self.ramp = self.dirt & (self.d_wet > 9)
        self.d_ramp = ndi.distance_transform_edt(~self.ramp)
        self.starts = [(s["x"], s["z"]) for s in self.layout["starts"]]

    def at(self, a):
        return a if a.shape == (self.nz, self.n) else ndi.zoom(a, (self.nz / a.shape[0], self.n / a.shape[1]), order=1)[:self.nz, :self.n]
    def regions(self, *codes):
        im = Image.new("L", (self.n, self.nz)); d = ImageDraw.Draw(im)
        for r in self.layout["regions"]:
            if r["code"].split(".")[0].rstrip("0123456789") in codes:
                s = r["shape"]; d.polygon([(s[i] + self.S / 2, s[i + 1] + self.Sz / 2) for i in range(0, len(s), 2)], fill=255)
        return np.asarray(im) > 0
    def noise(self, metres, seed, n=None):
        """Smooth noise with features of so many metres, evenly spread over 0..1."""
        own = n is None
        n = n or self.n
        k = max(4, int(self.S / metres) + 3)
        a = np.zeros((n, n), np.float32); w = 1.0
        for o in range(4):
            g = np.random.default_rng(seed * 101 + o).normal(size=(k + 3, k + 3)).astype(np.float32)
            c = np.linspace(1, k + 1, n)
            z = ndi.zoom(g, (n + 0.0) / (k + 1), order=3)[:n, :n]
            if z.shape != (n, n): z = np.pad(z, ((0, n - z.shape[0]), (0, n - z.shape[1])), mode="edge")
            a += w * z; w *= 0.5; k *= 2
            if k > n / 2: break
        lo, hi = np.percentile(a[::4, ::4], [1, 99])
        return np.clip(((a[:self.nz] if own else a) - lo) / (hi - lo), 0, 1)
    def ij(self, x, z): return np.clip(np.rint(np.asarray(z) + self.Sz / 2).astype(int), 0, self.Sz), np.clip(np.rint(np.asarray(x) + self.S / 2).astype(int), 0, self.S)
    def y(self, x, z):
        return ndi.map_coordinates(self.h, self.on(x, z), order=1, mode="nearest")
    def on(self, x, z): k = self.m.res - 1; return [(np.atleast_1d(z) + self.Sz / 2) * k / self.Sz, (np.atleast_1d(x) + self.S / 2) * k / self.S]
    def trails(self, ends, seed):
        """Worn ways over walkable ground: distance to the nearest."""
        from skimage.graph import MCP_Geometric
        st = 3
        cost = np.where(self.walk & (self.d_block > 3), 1.0 + 14 * self.noise(46, seed) ** 2 + 6 / (1 + self.d_block), 400.0)[::st, ::st]
        on = np.zeros((self.nz, self.n), bool)
        for a, bs in ends:
            i, j = self.ij(*a); mcp = MCP_Geometric(cost); mcp.find_costs([(i // st, j // st)])
            for b in bs:
                i, j = self.ij(*b)
                p = np.array(mcp.traceback((i // st, j // st))) * st
                p = ndi.gaussian_filter1d(p.astype(float), 3, axis=0, mode='nearest')
                for a_, b_ in zip(p[:-1], p[1:]):
                    for t in (0, .33, .67): y, x = np.rint(a_ + (b_ - a_) * t).astype(int); on[y, x] = True
        return ndi.distance_transform_edt(~on)

def step(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
def up(a, n, nz=None): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((n, nz or n), Image.BICUBIC))
def picture(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1])

# ── placing ──────────────────────────────────────────────────────────────────
class Planter:
    def __init__(self, M, seed):
        self.M, self.r = M, np.random.default_rng(seed)
        self.kinds = {}
        for row in csv.DictReader(open(M.m.plan + "/kit.csv")):
            if int(row["kind"]) >= 0: self.kinds.setdefault(row["mesh"].rsplit(" ", 1)[0], []).append((int(row["kind"]), float(row["maxy"]) - max(float(row["miny"]), -0.5)))
        self.rows, self.free = [], np.ones((M.nz, M.n), bool)
    def spots(self, mask, gap):
        """Places in a mask, no two nearer than gap."""
        M, r = self.M, self.r
        c = gap / np.sqrt(2)
        k = int(M.S / c) + 1
        gx, gz = np.meshgrid(np.arange(k), np.arange(k))
        x = ((gx + r.uniform(.05, .95, gx.shape)) * c - M.S / 2).ravel(); z = ((gz + r.uniform(.05, .95, gx.shape)) * c - M.S / 2).ravel()
        ok = (abs(x) < M.S / 2 - .5) & (abs(z) < M.Sz / 2 - .5); x, z = x[ok], z[ok]
        i, j = M.ij(x, z); ok = (mask & self.free)[i, j]; x, z = x[ok], z[ok]
        from scipy.spatial import cKDTree
        t = cKDTree(np.c_[x, z]); dead = np.zeros(len(x), bool)
        near = t.query_ball_point(np.c_[x, z], gap)
        for a in r.permutation(len(x)):
            if not dead[a]:
                for b in near[a]:
                    if b != a: dead[b] = True
        return x[~dead], z[~dead]
    def put(self, name, x, z, wide, tall, sink=0.05, turn=None):
        k = self.kinds[name]; n = len(x)
        w = self.r.uniform(*wide, n)
        y = self.M.y(x, z) - sink
        for a in range(n):
            kind = k[self.r.integers(len(k))][0]
            t = self.r.uniform(0, 2 * np.pi) if turn is None else turn[a]
            self.rows.append((kind, x[a], y[a], z[a], t % (2 * np.pi), w[a], w[a] * self.r.uniform(*tall)))
        return n
    def clear(self, x, z, r):
        zz, xx = np.ogrid[:self.M.nz, :self.M.n]
        self.free &= (xx - x - self.M.S / 2) ** 2 + (zz - z - self.M.Sz / 2) ** 2 > r * r
    def cliffs(self, name, gap, wide):
        """Rock along every cliff: feet on the ground below, heads at the brink, faces downhill."""
        M = self.M
        face = M.steep & (M.d_ramp > 3.0) & ~M.mtn_deep & (M.H > WATER)
        x, z = self.spots(face, gap)
        k = (M.m.res - 1) / M.S
        smooth = lambda a: ndi.gaussian_filter(a, 1.5 * k)
        sx, sz = smooth(M.gx), smooth(M.gz)
        c = M.on(x, z)
        dx, dz = -ndi.map_coordinates(sx, c, order=1), -ndi.map_coordinates(sz, c, order=1)
        l = np.hypot(dx, dz) + 1e-6; dx, dz = dx / l, dz / l
        prof = np.stack([M.y(x + dx * t, z + dz * t) for t in np.arange(-5, 5.5, .5)])
        low, high = prof.min(0), prof.max(0)
        n = 0
        for a in range(len(x)):
            rise = high[a] - low[a]
            if rise < 1.6: continue
            kind, tall = self.kinds[name][self.r.integers(len(self.kinds[name]))]
            # its foot stands where the slope ends, drawn back so that it does not reach far over the way below
            t = np.arange(-5, 5.5, .5)[np.argmax(prof[:, a] < low[a] + 0.25 * rise)] - 1.3
            while abs(t) > .2 and M.d_block[M.ij(x[a] + dx[a] * t, z[a] + dz[a] * t)] > .5: t -= .25 * np.sign(t)     # never out on open ground
            h = min(1.5, (rise + 0.75) / tall)
            self.rows.append((kind, x[a] + dx[a] * t, low[a] - 0.5, z[a] + dz[a] * t, (np.arctan2(dx[a], dz[a]) + np.pi + self.r.normal(0, .12)) % (2 * np.pi), self.r.uniform(*wide), h * self.r.uniform(.92, 1.06)))
            n += 1
        return n
    def save(self):
        with open(self.M.m.plan + "/trees.csv", "w", newline="") as f:
            f.write("kind,x,y,z,turn,width,height\n")
            for r in self.rows: f.write("%d,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f\n" % r)
        return len(self.rows)

class Works:
    """The placed masonry: works.csv = piece, x, y, z, turn (degrees)."""
    def __init__(self, M): self.M, self.rows = M, []
    def put(self, piece, x, z, turn, sink=0.0, y=None): self.rows.append((piece, x, (float(self.M.y(x, z)[0]) if y is None else y) - sink, z, turn))
    def save(self):
        with open(self.M.m.plan + "/works.csv", "w", newline="") as f:
            f.write("piece,x,y,z,turn\n")
            for r in self.rows: f.write("%s,%.2f,%.2f,%.2f,%.1f\n" % r)

def sow(M, name, density, seed, metre=False):
    """How many tufts on each cell of the detail grid (red / 60), up to 4. metre: density is for a square metre, not for a cell."""
    n = 1024 if M.S > 512 else 512
    d = (M.S * M.Sz / n / n if metre else 1) * up(np.where(M.d_ramp < 2, 0, density), n)
    c = np.clip(np.floor(d + np.random.default_rng(seed).uniform(0, 1, (n, n))), 0, 4)
    Image.fromarray((c * 60).astype(np.uint8)[::-1]).save(f"{M.m.plan}/{name}.png")
    return int(c.sum())

# ── the two maps ─────────────────────────────────────────────────────────────
def highfold(M):
    P, W = Planter(M, 8), Works(M)
    N = M.noise
    high = M.regions("Crag", "Eyrie", "Cairn", "Ledge", "HollowS", "HollowW")
    barrow = M.regions("Barrow")
    second = high | M.mtn
    second = second | ndi.binary_closing(second, iterations=2)
    second[[0, -1]], second[:, [0, -1]] = second[[1, -2]], second[:, [1, -2]]
    M.mtn_deep = M.mtn & (M.d_walk > 7)
    ways = M.trails([(s, [t for t in M.starts if np.hypot(t[0]-s[0], t[1]-s[1]) < 330]) for s in M.starts], 3)
    way = step(ways + (N(7, 4) - .5) * 5, 3.4, 0.8)
    # snow: only what stands well above the high valleys
    snow = step(M.H + (N(24, 11) - .5) * 7 + (N(6, 12) - .5) * 3, 23.5, 28.0) * M.mtn
    cov = {
        "a": [np.where(second, step(M.d_forest + N(9, 21) * 5, 8, 2) + step(N(30, 22), .60, .74) * .9 * M.mtn, step(N(44, 23), .60, .70) * step(M.d_forest, 6, 14) * step(M.d_cliff, 5, 12)),
              np.where(second, step(N(26, 24), .58, .72) * step(M.d_cliff, 0, 5), step(N(34, 25), .54, .68)),
              np.where(second, np.maximum(way, step(M.d_ramp, 3, 0)), step(M.d_forest + (N(8, 26) - .4) * 9, 7, 1)),
              np.where(second, step(M.slope + (N(10, 27) - .5) * .7, .62, .95) * M.mtn, np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)))],
        "b": [np.where(second, snow, step(N(11, 29) + barrow * .55, .92, 1.08) * barrow),
              np.where(second, step(N(16, 30), .72, .84) * step(M.d_cliff, 6, 1) * ~M.mtn, step(M.d_wet, 2.5, 0) * (M.d_wet < 4))],
    }
    # masonry first: it needs room
    lab, k = ndi.label(M.mtn & ~ndi.binary_dilation(M.H > 21, iterations=2))
    for q in range(1, k + 1):
        a = lab == q
        if not 60 < a.sum() < 900: continue
        i, j = np.unravel_index(np.argmax(np.where(a, M.d_walk, 0)), a.shape); x, z = j - M.S / 2, i - M.S / 2
        if M.d_walk[i, j] < 3.2 or max(abs(x), abs(z)) > 300: continue
        W.put(f"Cairn {1 + (q % 2)}", x, z, (q * 77) % 360, 0.5); P.clear(x, z, 3.0)
    for sx in (-1, 1):
        for sz in (-1, 1):                                             # one fallen beacon over each massif
            i0, j0 = M.ij(sx * 250, sz * 250)
            zz, xx = np.ogrid[:M.n, :M.n]
            a = np.where(((xx - j0) ** 2 + (zz - i0) ** 2 < 110 ** 2) & M.mtn, np.minimum(M.d_walk, 14) + M.H * .25, 0)
            i, j = np.unravel_index(np.argmax(a), a.shape); x, z = j - M.S / 2, i - M.S / 2
            W.put("Beacon 1", x, z, np.degrees(np.arctan2(-sx, -sz)) % 360, 0.6); P.clear(x, z, 6.5)
    d_in = ndi.distance_transform_edt(M.forest); done = []
    for a in np.argsort(-np.where(d_in > 7.0, d_in, 0), axis=None)[:6000]:
        i, j = np.unravel_index(a, d_in.shape); x, z = j - M.S / 2, i - M.S / 2
        if d_in[i, j] <= 7.0 or len(done) >= 14: break
        if all(np.hypot(x - u, z - v) > 70 for u, v in done):
            done.append((x, z)); W.put(f"Steading {1 + len(done) % 2}", x, z, (len(done) * 53) % 360, 0.15); P.clear(x, z, 5.2)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 3.1, (.80, 1.2))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 4.5) & (M.slope > .35), 13); said.append(f"crag {P.put('Crag', x, z, (.8, 1.5), (.8, 1.2), 1.0)}")
    x, z = P.spots(M.mtn & (M.d_walk > 1.0) & (N(14, 41) > .52), 6.0); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.5), (.7, 1.1), .12)}")
    # dark fir high up and at the back, larch below and along the edges, broad crowns only in the fields
    larch = N(34, 42) + step(M.d_walk, 14, 3) * .35 - step(M.H, 20, 27) * .5
    room = M.mtn & (M.d_walk > 1.6) & (M.slope < 1.1) & (N(20, 43) + step(M.d_walk, 12, 2) * .4 > .40) & (snow < .85)
    for name, m in (("Larch", larch > .52), ("Fir", larch <= .52)):
        x, z = P.spots(room & m, 4.3); said.append(f"{name} {P.put(name, x, z, (.70, 1.20), (.9, 1.12))}")
    wood = ndi.binary_erosion(M.forest, iterations=1)
    x, z = P.spots(wood & second, 3.4); said.append(f"wood larch {P.put('Larch', x, z, (.75, 1.15), (.92, 1.1))}")
    pick = N(18, 44)
    x, z = P.spots(wood & ~second & (pick > .30), 4.0); said.append(f"maple {P.put('Maple', x, z, (.80, 1.20), (.9, 1.1))}")
    x, z = P.spots(wood & ~second & (pick <= .30), 3.4); said.append(f"field fir {P.put('Fir', x, z, (.75, 1.0), (.92, 1.1))}")
    x, z = P.spots(M.forest & ~wood, 2.2); said.append(f"shrub {P.put('Shrub', x, z, (.85, 1.35), (.85, 1.1), .04)}")
    open_ = M.walk & (M.d_wet > 2) & ~barrow
    said.append(f"golden grass {sow(M, 'golden_grass', np.where(open_ & ~second, (.05 + step(N(22, 51), .48, .80) * .46 + cov['a'][1] * .20) * (1 - way) * (1 - .8 * cov['a'][0]), 0) + np.where(M.forest & ~second, .15, 0), 1)}")
    said.append(f"bilberry {sow(M, 'bilberry', np.where(second & ~M.steep & (snow < .3), (.015 + step(N(26, 24), .54, .74) * .24) * (1 - way), 0), 2)}")
    P.save(); W.save()
    return cov, second.astype(np.float32), snow / 1.0, said

def moatwatch(M):
    P, W = Planter(M, 4), Works(M)
    N, S = M.noise, M.S
    zz, xx = np.mgrid[:M.n, :M.n] - S / 2
    corner = np.hypot(S / 2 - abs(xx), S / 2 - abs(zz))
    second = corner < 155
    barrow = M.regions("Barrow")
    M.mtn_deep = M.mtn & (M.d_walk > 7)
    ford = ndi.binary_dilation(M.wet & ~M.deep & (ndi.uniform_filter((M.wet & ~M.deep).astype(np.float32), 7) > .8), iterations=5)
    d_ford = ndi.distance_transform_edt(~ford)
    ways = M.trails([(s, [t for t in M.starts if t != s]) for s in M.starts], 3)
    way = step(ways + (N(6, 4) - .5) * 4, 3.0, 0.7)
    bank = step(M.d_wet + (N(6, 20) - .5) * 4, 4.0, .8)
    leaf = step(M.d_forest + (N(8, 26) - .4) * 8, 6, 1)
    cov = {
        "a": [np.where(second, step(N(30, 23), .56, .70), step(N(40, 23), .56, .70) * step(M.d_forest, 3, 9)),
              np.where(second, np.maximum(step(N(24, 24), .60, .74), leaf * .9), np.maximum(step(N(30, 25), .60, .74), step(M.d_wet + (N(9, 27) - .5) * 9, 12, 5))),
              np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)),
              np.maximum(bank, step(M.d_ramp, 1, 0) * 0)],
        "b": [step(N(11, 29) + barrow * .5, .86, 1.04) * barrow, step(WATER - M.H, .15, .9)],
    }
    # a watchtower on each outcrop, turned to the moat it watched; a keep on the tor
    lab, k = ndi.label(M.mtn)
    t = 0
    for q in range(1, k + 1):
        a = lab == q
        if a.sum() < 40: continue
        # where its flat top is widest: a tower must not hang over the brink
        top = ndi.distance_transform_edt(M.H > np.percentile(M.H[a], 80) - 1.0)
        i, j = np.unravel_index(np.argmax(np.where(a, top, 0)), a.shape); x, z = j - S / 2, i - S / 2
        if np.hypot(x, z) < 60: continue
        to = np.degrees(np.arctan2(np.sign(x), np.sign(z)))
        if top[i, j] >= 4.2: W.put(f"Watchtower {1 + t % 3}", x, z, to % 360, .9); P.clear(x, z, 5.0); t += 1
        elif top[i, j] >= 2.6: W.put(f"Stump {1 + t % 2}", x, z, to % 360, .5); P.clear(x, z, 3.4); t += 1
    tor = M.mtn & (np.hypot(xx, zz) < 60); ends = []
    top = ndi.distance_transform_edt(M.H > np.percentile(M.H[tor], 80) - 1.0)
    for s in (-1, 1):
        a = np.where(tor & (zz * s > 6), np.minimum(top, 9) + .02 * abs(zz) - .001 * abs(xx), 0)
        i, j = np.unravel_index(np.argmax(a), a.shape); ends.append((j - S / 2, i - S / 2))
    for e, (x, z) in enumerate(ends): W.put("Keep 1", x, z, 0 if e else 180, 1.2); P.clear(x, z, 7.5)
    (x0, z0), (x1, z1) = ends
    n = int((np.hypot(x1 - x0, z1 - z0) - 12) // 5.6); u = np.array([x1 - x0, z1 - z0]); u = u / np.hypot(*u)
    mid = np.array([(x0 + x1) / 2, (z0 + z1) / 2])
    for a in range(n):
        p = mid + u * (a - (n - 1) / 2) * 5.6
        i, j = M.ij(*p)
        if tor[i, j] and M.d_walk[i, j] > 1.8: W.put(f"Curtain {1 + a % 3}", p[0], p[1], np.degrees(np.arctan2(-u[1], u[0])) % 360, 1.4); P.clear(p[0], p[1], 2.6)
    # what is left of the old bridges: piers in the deep water on both sides of each ford
    lab, k = ndi.label(M.wet & ~M.deep & (M.d_block < 1) & (ndi.uniform_filter((M.wet & ~M.deep).astype(np.float32), 9) > .75))
    for q in range(1, k + 1):
        if (lab == q).sum() < 60: continue
        ci, cj = ndi.center_of_mass(lab == q); x, z = cj - S / 2, ci - S / 2
        cx, cz = np.sign(x) * S / 2, np.sign(z) * S / 2
        r, th = np.hypot(x - cx, z - cz), np.arctan2(z - cz, x - cx)
        for side in (-1, 1):
            th2 = th + side * 17.5 / r
            for b, rr in enumerate((r - 3.2, r + 3.2)):
                px, pz = cx + rr * np.cos(th2), cz + rr * np.sin(th2); i, j = M.ij(px, pz)
                if M.deep[i, j] and M.d_walk[i, j] > 2.2: W.put(f"Pier {1 + (q + b + side) % 2}", px, pz, np.degrees(-th2) % 360, .4)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 2.2, (.72, 1.05))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 2.5), 7.5); said.append(f"crag {P.put('Crag', x, z, (.55, .95), (.6, .95), .8)}")
    x, z = P.spots(M.mtn & (M.d_walk > .8), 3.0); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.5), (.7, 1.1), .12)}")
    wood = ndi.binary_erosion(M.forest, iterations=1)
    damp = N(20, 42) + step(M.d_wet, 60, 10) * .45
    for name, m, gap in (("Willow", damp > .60, 5.0), ("Alder", damp <= .60, 3.9)):
        x, z = P.spots(wood & m, gap); said.append(f"{name} {P.put(name, x, z, (.80, 1.20), (.9, 1.1))}")
    x, z = P.spots(M.forest & ~wood, 2.0); x2, z2 = P.spots(M.mtn & (M.d_walk > 1) & (M.slope < .9), 6)
    said.append(f"shrub {P.put('Shrub', np.r_[x, x2], np.r_[z, z2], (.85, 1.4), (.85, 1.1), .04)}")
    dry = M.H > WATER + .1
    edge = step(abs(M.H - WATER + .05), .75, .25) * (M.d_wet < 4) * step(d_ford, 1, 6) * step(N(12, 52), .25, .5)
    said.append(f"reed {sow(M, 'reed', edge * 2.4, 1)}")
    said.append(f"meadow grass {sow(M, 'meadow_grass', np.where((M.walk | M.forest) & dry & ~barrow, (.07 + step(N(20, 53), .46, .80) * .72) * (1 - way) * (1 - bank), 0), 2)}")
    said.append(f"fern {sow(M, 'fern', np.where(M.forest | (M.mtn & (M.slope < .9)), .16, 0) + np.where(M.walk & dry & ~barrow, step(N(13, 54), .70, .88) * .13 * (1 - way), 0), 3)}")
    # flowers stand in drifts: buttercups where the ground has them painted, daisies in the short turf of the garths
    open_ = M.walk & dry & ~barrow; free = (1 - way) * (1 - bank) * step(M.d_block, .4, 1.6)
    said.append(f"buttercup {sow(M, 'buttercup', np.where(open_ & ~second, .020 + cov['a'][0] * (.10 + .72 * step(N(9, 61), .46, .78)) + .30 * step(N(17, 62), .68, .86), 0) * free, 4)}")
    said.append(f"daisy {sow(M, 'daisy', np.where(open_ & second, .03 + .62 * step(N(10, 63), .56, .82), 0) * (1 - cov['a'][1]) * free, 5)}")
    said.append(f"pebbles {sow(M, 'pebbles', np.where(open_, .007 + .12 * step(M.d_block + (N(7, 56) - .5) * 6, 5, 1) + .045 * step(ways, 5, 2) + .13 * step(d_ford + (N(6, 57) - .5) * 5, 5, 1), 0), 6)}")
    P.save(); W.save()
    return cov, second.astype(np.float32), np.zeros_like(M.H), said

# ── the pictures ─────────────────────────────────────────────────────────────
ORDER = {   # each land's own ground and its covers, as the pass names them
    "highfold": (["Autumn turf", "Stubble", "Late meadow", "Fallen leaves", "Loam", "Old flags", "Pond bed", "Crag face"],
                 ["Alp turf", "Larch litter", "Bilberry", "Trodden earth", "Crag", "Snow", "Scree", "Crag face"]),
    "moatwatch": (["Water meadow", "Buttercups", "Sedge", "Loam", "Mud", "Old flags", "Moat bed", "Rock face"],
                  ["Garth turf", "Moss", "Willow litter", "Loam", "Mud", "Old flags", "Moat bed", "Rock face"]),
}
CROWN = {"Fir": (.020, .040, .026), "Larch": (.27, .165, .045), "Maple": (.25, .125, .035), "Shrub": (.10, .09, .035),
         "Willow": (.105, .150, .052), "Alder": (.040, .085, .030), "Cliff": (.17, .17, .17), "Crag": (.19, .19, .19), "Boulder": (.17, .17, .17)}

TEAL = dict(deep=(.016, .050, .062), mid=(.040, .100, .100), pale=(.150, .215, .165), foam=(.50, .56, .48), foamy=1.0, clear=.46)

def water(M, n, rect, tone=TEAL):
    """The painted water: deep and dark in the middle, pale over the fords, foam along the shore, lily pads in still corners."""
    x0, z0, w = rect
    c = (np.arange(n) + .5) / n * w
    k = (M.m.res - 1) / M.S                                      # only square maps have painted water
    gz, gx = np.meshgrid((c + z0 + M.S / 2) * k, (c + x0 + M.S / 2) * k, indexing="ij")
    h = ndi.map_coordinates(ndi.gaussian_filter(M.h, .6 * k), [gz, gx], order=1, mode="nearest")
    d = WATER - h
    ns = lambda m, s: np.asarray(Image.fromarray(M.noise(m, s)).transform((n, n), Image.EXTENT, (x0 + M.S/2, z0 + M.S/2, x0 + w + M.S/2, z0 + w + M.S/2), Image.BICUBIC))
    a = ns(9, 61); b = ns(3.5, 62)
    deep, mid, pale = (np.array(tone[k_]) for k_ in ('deep', 'mid', 'pale'))
    t = (d + (a - .5) * .5)[..., None]
    col = pale + (mid - pale) * step(t, .15, .75) + (deep - mid) * step(t, .8, 2.1)
    col = col * (0.86 + .28 * b[..., None])
    alpha = step(d, .0, .10) * (tone['clear'] + (.92 - tone['clear']) * step(d + (a - .5) * .3, .3, 1.2))
    foam = np.exp(-((d - .10 - .07 * a) / .045) ** 2) * step(b, .30, .62) * .75
    foam = np.maximum(foam, np.exp(-((b - .5) / .025) ** 2) * step(d, .15, .3) * step(d, .62, .45) * .35)
    foam = foam * tone['foamy']
    col = col + (np.array(tone['foam']) - col) * foam[..., None]
    alpha = np.maximum(alpha, foam * .85) * (d > 0)
    if "over" in tone: col, alpha = tone["over"](M, d, ns, n / w, col, alpha)
    if M.m.key == "moatwatch":
        rng = np.random.default_rng(6); px = n / w
        im = Image.new("RGBA", (n, n)); dr = ImageDraw.Draw(im)
        i, j = np.nonzero((d > .7) & (ns(17, 63) > .66)); take = rng.choice(len(i), 5200, replace=False)
        for y, x in zip(i[take], j[take]):
            r = rng.uniform(.18, .46) * px; q = rng.uniform(0, 360); g = rng.uniform(.75, 1.2)
            dr.ellipse([x - r + 1, y - r - 1, x + r + 1, y + r - 1], fill=(14, 30, 30, 170))
            dr.pieslice([x - r, y - r, x + r, y + r], q, q + 325, fill=(int(74 * g), int(112 * g), int(58 * g), 255))
            if rng.uniform() < .07: dr.ellipse([x - r*.35, y - r*.35, x + r*.35, y + r*.35], fill=(226, 218, 190, 255))
        l = np.asarray(im, np.float32) / 255
        col = col + (lin(l[..., :3]) - col) * l[..., 3:]; alpha = np.maximum(alpha, l[..., 3])
    Image.fromarray((np.dstack([srgb(col), np.clip(alpha, 0, 1)]) * 255 + .5).astype(np.uint8)[::-1]).save(M.m.kit + "/Textures/Water Paint.png")
    return h, col, alpha

def main(key):
    t0 = time.time(); m = MAPS[key]; M = Map(m)
    wild = None
    if key in ("highfold", "moatwatch"): cov, land, snow, said = {"highfold": highfold, "moatwatch": moatwatch}[key](M)
    else:
        import wild_plans
        wild = wild_plans.LOOKS[key]; cov, land, snow, said = wild.plan(M)
        wild_plans.write(m, wild)
    print(key, ", ".join(said), f"[{time.time() - t0:.0f} s]")
    n = 2048
    soft = lambda a: np.clip(up(ndi.gaussian_filter(a.astype(np.float32), .5), n), 0, 1)
    A = [soft(a) for a in cov["a"]]; B = [soft(b) for b in cov["b"]]
    L = soft(ndi.gaussian_filter(land, .8)); D = soft(snow)
    Image.merge("RGBA", [picture(a) for a in A]).save(m.kit + "/Textures/Ground Mask A.png")
    Image.merge("RGBA", [picture(a) for a in (*B, L, D)]).save(m.kit + "/Textures/Ground Mask B.png")
    # the paint: shade at the foot of cliffs and woods, light on the brinks, broad washes
    fine = 4096 if M.S > 512 else 2048
    H = M.H; curve = ndi.gaussian_filter(H, 3.5) - H
    v = 1 - .30 * step(curve, .15, 1.6) + .10 * step(-curve, .15, 1.4) - .24 * step(M.d_forest, 3.5, 0) + .13 * (M.noise(60, 71) - .5) + .09 * (M.noise(12, 72) - .5)
    warm = (M.noise(80, 73) - .5) * .12
    paint = np.stack([v * (1 + warm), v, v * (1 - warm)], -1)
    P = np.stack([up(paint[..., i], fine) for i in range(3)], -1)
    P *= 1 + (.05 * (M.noise(2.2, 74, 2048) - .5) if fine == 2048 else .05 * (up(M.noise(2.2, 74, 2048), fine) - .5))[..., None]
    Image.fromarray((srgb(np.clip(P * .5, 0, 1)) * 255 + .5).astype(np.uint8)[::-1]).save(m.kit + "/Textures/Ground Paint.jpg", quality=92, subsampling=0)
    if m.water: water(M, 2048 if m.water[2] > 200 else 1024, m.water, wild.water if wild else TEAL)
    # the minimap: what one sees from above, a little dark so that the players' dots show
    k = 1024; kz = round(k * M.Sz / M.S)
    g = {r["ground"]: np.array([float(r[c]) for c in "rgb"]) for r in csv.DictReader(open(m.plan + "/grounds.csv"))}
    s = lambda a: up(a, k, kz)
    lands = []
    cliff = step(1 / np.sqrt(1 + M.slope ** 2), .80, .66)
    for names in wild.order if wild else ORDER[key]:
        c = np.broadcast_to(g[names[0]], (kz, k, 3)).copy()
        for w, nm in zip([*cov["a"], *cov["b"], cliff], names[1:]): c += (g[nm] - c) * np.clip(s(w), 0, 1)[..., None]
        lands.append(c)
    l = np.clip(s(land), 0, 1)[..., None]; out = lands[0] * (1 - l) + lands[1] * l
    gz, gx = np.gradient(M.H); sun = np.clip(1 + .55 * (-gx * -.6 + -gz * .8) / np.sqrt(1 + gx**2 + gz**2), .45, 1.5)
    out *= s(v * sun)[..., None]
    im = Image.fromarray((srgb(np.clip(out, 0, 1)) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    name = {int(r["kind"]): r["mesh"].rsplit(" ", 1)[0] for r in csv.DictReader(open(m.plan + "/kit.csv")) if int(r["kind"]) >= 0}
    q = k / M.S; rng = np.random.default_rng(5)
    for off in (1, 0):
        for kd, x, y, z, *_ in sorted(csv.reader(list(open(m.plan + "/trees.csv"))[1:]), key=lambda r: float(r[2])):
            nm = name[int(kd)]; r = {"Boulder": .6, "Shrub": .8, "Cliff": 1.3, "Crag": 1.8}.get(nm, 2.0) * q
            if wild: r = wild.crown[nm][1] * float(_[1]) * q
            cx, cz = (float(x) + M.S/2) * q, (float(z) + M.Sz/2) * q
            if off: d.ellipse([cx - r + q, cz - r - q, cx + r + q, cz + r - q], fill=(24, 26, 34))
            else: d.ellipse([cx - r, cz - r, cx + r, cz + r], fill=tuple(int(255 * v_) for v_ in srgb(np.array(wild.crown[nm][0] if wild else CROWN[nm]) * rng.uniform(.75, 1.3))))
    hw = s(M.H); wet = step(WATER - hw, 0, .12)[..., None]; dp = step(WATER - hw, .3, 1.2)[..., None]
    a = np.asarray(im, np.float32) / 255
    shoal, sea = (np.array(wild.water['pale']), np.array(wild.water['mid'])) if wild and m.water else (np.array([.13, .20, .17]), np.array([.030, .080, .095]))
    if not m.water: wet = wet * 0
    wc = srgb(shoal * (1 - dp) + sea * dp)
    a = a * (1 - wet) + wc * wet
    big = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)[::-1]); big.save(m.plan + "/overview.png")
    side = 576 if M.S > 512 else 512
    small = big.resize((side, round(side * M.Sz / M.S)), Image.LANCZOS).point(lambda v_: int(v_ * .92)).convert("RGBA")
    small.save(f"{m.folder}/{m.name} Minimap.png")
    print(key, f"done [{time.time() - t0:.0f} s]")

if __name__ == "__main__": main(sys.argv[1])
