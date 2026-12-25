# spankit.py — bridges and OVERPASSES over a chasm, for maps drawn with
# layoutkit.py (first map: Stillspan, 2026-12-25).
#
# layoutkit knows one walking level. A map of bridges needs two: the ground,
# and the decks above it. This file adds the second level WITHOUT touching
# layoutkit, so every older map is built exactly as before:
#
#   the chasm    authored as the kit's deep water (impassable, unclaimable);
#                its depth and walls are re-cut here, and in the game its
#                surface is the map's WaterPlane, wearing mist
#   decks        straight bridges, authored by two points on the land they
#                join. The rims are found on the finished ground, the ends run
#                OVERLAP metres onto the land, and the height follows a profile
#   overpasses   where a deck passes high over walkable ground, both levels
#                stay walkable: the lower way is always the GROUND (the game's
#                BridgeSurface only knows the highest deck at a point)
#   territories  a gap under a deck is shared like a ford: each half belongs
#                to the land beside it, so the two shores border each other
#   checks       reachability and walking distances over both levels, clear
#                height and width at every overpass, nobody builds or mines
#                under a deck
#   export       decks.json: the walking boxes and the piers, in world metres
import os, json
import numpy as np
from collections import deque
from PIL import Image
from scipy import ndimage
import layoutkit as K
from layoutkit import *

OVERLAP = 5.0            # m a deck runs onto the land at each end
DECK_LIFT = 0.10         # m a deck's top stands over the ground it lands on
MOUNT = 1.25             # BridgeSurface.MountStepLimit
DECK_THICK = 1.4         # m of stone under a deck's top at the crown of an arch
CLEAR_MIN = 6.0          # m of free height an army needs under a deck
WALL_RUN = 0.30          # m a chasm wall runs out per metre it falls
FLOOR = 0.4              # the chasm's floor
PARAPET = 1.0            # m of parapet outside the walking width, each side


def rbox(x0, z0, x1, z1, r, rough=1.5):
    """A rectangle with rounded corners and a rough edge."""
    cx, cz, hx, hz = (x0 + x1) / 2, (z0 + z1) / 2, abs(x1 - x0) / 2 - r, abs(z1 - z0) / 2 - r
    def f(X, Z, E):
        dx, dz = np.abs(X - cx) - hx, np.abs(Z - cz) - hz
        d = np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)) + np.minimum(np.maximum(dx, dz), 0) - r
        return d + E * rough < 0
    return f


def eased(t, soft=0.18):
    """0..1 with a constant slope in the middle and rounded ends."""
    t = np.clip(np.asarray(t, float), 0, 1)
    v = 1.0 / (1.0 - soft)                       # slope of the straight part
    a = v / (2 * soft)
    lo = a * t * t
    hi = 1 - a * (1 - t) ** 2
    mid = v * (t - soft / 2)
    return np.where(t < soft, lo, np.where(t > 1 - soft, hi, mid))


class SpanPlan(Plan):
    def __init__(self, *a, **kw):
        super().__init__(*a, **kw)
        self.deck_specs = []
        self.decks = []
        self.relief = {}             # level -> factor on the kit's rolling ground
        self.sunk = []               # (exact shape, metres): ground set lower than its level
        self.built = []              # (exact shape, metres out per metre down): walls of masonry, not of rock
        self.flat = []               # (x, z, r): no rolling ground within r of a landing

    # ── authoring ───────────────────────────────────────────────────────────
    def paint_exact(self, canon, level, rtype, fn, shared=False):
        """region_paint without the edge warp: ground a bridge lands on."""
        for k, g in enumerate(self.G):
            X = g[0, 0] * self.wx + g[1, 0] * self.wz
            Z = g[0, 1] * self.wx + g[1, 1] * self.wz
            m = fn(X, Z, self.E * 0) & (self.region < 0)
            rid = self._new_region(canon, k, level, rtype, shared, "land")
            self.region[m] = rid
            self.terrain[m] = LAND; self.wade[m] = False

    def land_exact(self, fn):
        """Land with a clean, unwarped edge (an abutment); the territory
        painted or split over it later takes it."""
        for k, g in enumerate(self.G):
            X = g[0, 0] * self.wx + g[1, 0] * self.wz
            Z = g[0, 1] * self.wx + g[1, 1] * self.wz
            self.terrain[fn(X, Z, self.E * 0)] = LAND

    def void_exact(self, fn):
        """Chasm again where fn says so, in unwarped coordinates (the map's border)."""
        m = fn(self.wx, self.wz, self.E)
        self.terrain[m] = WATERT; self.region[m] = -1

    def deck(self, name, p0, p1, half_width, over=(), reach=26.0, arch=34.0):
        """A bridge from the land at p0 to the land at p1 (canonical points,
        both well inside their land). over = the crossings, in order, as
        (point, arch width): an arch is centred on each. When the two ends
        differ in height the deck stays level until `reach` metres past the
        FIRST crossing and comes down evenly from there."""
        self.deck_specs.append(dict(name=name, p0=np.array(p0, float), p1=np.array(p1, float),
                                    hw=float(half_width), over=[(np.array(q, float), float(w)) for q, w in over],
                                    reach=reach, arch=arch))

    # ── the hook: layoutkit calls _forest() right after the heights ─────────
    def _forest(self):
        self._flatten()
        self._carve()
        self._resolve_decks()
        self._share_gaps()
        super()._forest()

    def _flatten(self):
        for lv, f in self.relief.items():
            m = self.land & (self.level == lv)
            base = LEVEL_H[lv]
            self.h[m] = base + (self.h[m] - base) * f
        lh = np.array(LEVEL_H)[np.maximum(self.level, 0)]
        for x, z, r in self.flat:
            for g in self.G:
                q = g @ np.array([x, z], float)
                t = np.clip((np.hypot(self.wx - q[0], self.wz - q[1]) - r) / 26.0, 0, 1)
                t = np.where(self.land, t * t * (3 - 2 * t), 1)
                self.h = (lh + (self.h - lh) * t).astype(np.float32)
        for fn, drop in self.sunk:
            for g in self.G:
                X = g[0, 0] * self.wx + g[1, 0] * self.wz
                Z = g[0, 1] * self.wx + g[1, 1] * self.wz
                self.h[fn(X, Z, self.E * 0) & self.land] -= drop

    def _carve(self):
        """The chasm's walls: from the height of the rim beside it down to the
        floor, running out WALL_RUN metres a metre, a little broken."""
        void = self.water
        d, idx = ndimage.distance_transform_edt(void, return_indices=True)
        rim = np.where(self.land, self.h, 0)[idx[0], idx[1]]
        rough = 1.0 + 0.22 * np.tanh(self.noise(14, 141)) + 0.10 * np.tanh(self.noise(5, 142))
        run = WALL_RUN * rough
        for fn, r in self.built:
            for g in self.G:
                X = g[0, 0] * self.wx + g[1, 0] * self.wz
                Z = g[0, 1] * self.wx + g[1, 1] * self.wz
                run = np.where(fn(X, Z, self.E * 0)[idx[0], idx[1]], r, run)
        fall = (d - 0.4) / run
        floor = FLOOR + 0.5 * (self.noise(30, 143) * 0.5 + 0.5).clip(0, 1)
        h = np.maximum(rim - np.maximum(fall, 0), floor)
        self.h = np.where(void, h, self.h).astype(np.float32)
        self.h = self._fold_field(self.h, 1).astype(np.float32)
        self.d_void = ndimage.distance_transform_edt(~void)       # m from the rim, on land

    # ── decks on the finished ground ────────────────────────────────────────
    def at(self, a, x, z, order=1):
        r = np.atleast_1d(self.sz / 2 - np.asarray(z, float)); c = np.atleast_1d(np.asarray(x, float) + self.sx / 2)
        return ndimage.map_coordinates(a.astype(np.float32), [r, c], order=order, mode="nearest")

    def _resolve_decks(self):
        self.decks = []
        for spec in self.deck_specs:
            for k, g in enumerate(self.G):
                p0, p1 = g @ spec["p0"], g @ spec["p1"]
                L = float(np.hypot(*(p1 - p0))); u = (p1 - p0) / L
                s = np.arange(0, L + 0.01, 0.25)
                land = self.at(self.land, p0[0] + u[0] * s, p0[1] + u[1] * s, 0) > 0.5
                assert land[0] and land[-1], f"{spec['name']}.{k}: an end is not on land"
                r0 = float(s[np.argmin(land)])                       # first metre off the land at p0
                r1 = float(s[len(s) - 1 - np.argmin(land[::-1])])    # and off the land at p1
                n = np.array([-u[1], u[0]])
                # the rim may cut the deck askew: take the worst across its width
                for off in np.linspace(-spec["hw"] - PARAPET, spec["hw"] + PARAPET, 9):
                    q = p0 + n * off
                    ld = self.at(self.land, q[0] + u[0] * s, q[1] + u[1] * s, 0) > 0.5
                    near0 = (s < r0 + 20); near1 = (s > r1 - 20)
                    e0 = s[near0 & ~ld]; e1 = s[near1 & ~ld]
                    if len(e0): r0 = min(r0, float(e0.min()))
                    if len(e1): r1 = max(r1, float(e1.max()))
                a0, a1 = p0 + u * (r0 - 3), p0 + u * (r1 + 3)          # the landings are flat
                h0 = round(float(self.at(self.h, *a0)[0]), 2) + DECK_LIFT
                h1 = round(float(self.at(self.h, *a1)[0]), 2) + DECK_LIFT
                so = [(float((g @ q - p0) @ u), w) for q, w in spec["over"]]
                d = dict(name=spec["name"], k=k, p0=p0, u=u, n=n, hw=spec["hw"], r0=r0, r1=r1,
                         s0=r0 - OVERLAP, s1=r1 + OVERLAP, h0=h0, h1=h1, over=so, arch=spec["arch"])
                lo, hi = r0, r1
                if so and abs(h1 - h0) > 0.5:
                    lo = so[0][0] + spec["reach"]
                elif h0 > h1 + 0.5: lo = r0 + 4          # the rim is not square to the bridge: stay level until clear of it
                elif h1 > h0 + 0.5: hi = r1 - 4
                d["slope_from"], d["slope_to"] = lo, hi
                self.decks.append(d)
        self._raster_decks()

    def deck_height(self, d, s):
        if abs(d["h1"] - d["h0"]) < 0.01:
            return np.full(np.shape(s), d["h0"], float)
        t = (np.asarray(s, float) - d["slope_from"]) / (d["slope_to"] - d["slope_from"])
        return d["h0"] + (d["h1"] - d["h0"]) * eased(t)

    def _sl(self, d):
        dx, dz = self.wx - d["p0"][0], self.wz - d["p0"][1]
        return dx * d["u"][0] + dz * d["u"][1], dx * d["n"][0] + dz * d["n"][1]

    def _raster_decks(self):
        self.deck_h = np.full(self.h.shape, np.nan, np.float32)
        self.deck_id = np.full(self.h.shape, -1, np.int32)
        self.deck_wide = np.zeros(self.h.shape, bool)       # with the parapets
        self.pier = np.zeros(self.h.shape, bool)
        self.pier_list = []
        for i, d in enumerate(self.decks):
            s, l = self._sl(d)
            on = (s >= d["s0"]) & (s <= d["s1"]) & (np.abs(l) <= d["hw"])
            hh = self.deck_height(d, s)
            clash = on & np.isfinite(self.deck_h) & (np.abs(self.deck_h - hh) > 0.3)
            if clash.any():
                r, c = np.argwhere(clash)[0]
                print(f"WARNING: {d['name']}.{d['k']} meets {self.decks[self.deck_id[r, c]]['name']} at another height"
                      f" ({c - self.sx / 2:.0f}, {self.sz / 2 - r:.0f}), {int(clash.sum())} m2")
            take = on & ~(self.deck_h >= hh)
            self.deck_h[take] = hh[take]; self.deck_id[take] = i
            self.deck_wide |= (s >= d["r0"] - 1) & (s <= d["r1"] + 1) & (np.abs(l) <= d["hw"] + PARAPET)
            self._piers(i, d, s, l)
        gap = self.deck_h - self.h
        self.under = self.land & np.isfinite(self.deck_h) & (gap > MOUNT)
        self.mount = self.land & np.isfinite(self.deck_h) & (gap <= MOUNT)

    def _piers(self, i, d, s, l):
        """Where the arches stand. Over a crossing the arch is centred on it;
        every other span is as near `arch` metres as fits a whole number."""
        def between(a, b):
            n = max(1, int(round((b - a) / d["arch"])))
            return list(np.linspace(a, b, n + 1))
        st, a = [], d["r0"]
        for c, w in d["over"]:
            st += between(a, c - w / 2)
            a = c + w / 2
        st += between(a, d["r1"])
        d["stations"] = [float(v) for v in st]
        for q in st[1:-1]:
            m = (np.abs(s - q) <= 2.4) & (np.abs(l) <= d["hw"] + PARAPET + 0.4)
            p = d["p0"] + d["u"] * q
            on_land = bool((m & self.land).any())
            self.pier_list.append(dict(deck=i, s=float(q), x=float(p[0]), z=float(p[1]), on_land=on_land))
            if on_land: self.pier |= m & self.land

    def _share_gaps(self):
        """Each half of a gap under a deck joins the land on its side."""
        for d in self.decks:
            s, l = self._sl(d)
            strip = (np.abs(l) <= d["hw"] + PARAPET) & (s > d["r0"] - 6) & (s < d["r1"] + 6)
            sv = np.arange(d["r0"] - 6, d["r1"] + 6, 0.25)
            ax = d["p0"][0] + d["u"][0] * sv; az = d["p0"][1] + d["u"][1] * sv
            reg = self.at(self.region, ax, az, 0).round().astype(int)
            i = 0
            while i < len(sv):
                if reg[i] >= 0: i += 1; continue
                j = i
                while j < len(sv) and reg[j] < 0: j += 1
                if i > 0 and j < len(sv):
                    a, b = reg[i - 1], reg[j]
                    mid = (sv[i] + sv[j - 1]) / 2
                    free = strip & (self.region < 0) & self.water
                    self.region[free & (s >= sv[i] - 4) & (s <= mid)] = a
                    self.region[free & (s > mid) & (s <= sv[j - 1] + 4)] = b
                i = j
        self.valid = self.region >= 0

    # ── two walking levels ──────────────────────────────────────────────────
    def _walk(self, forest=None):
        w = super()._walk(forest)
        if hasattr(self, "pier"): w &= ~self.pier
        return w

    def _cost3(self, walk, st=2):
        """[ground, step, deck]: the step layer only exists where the deck and
        the ground are within a stride of each other, so nothing climbs from
        an underpass to the deck above it."""
        on = np.isfinite(self.deck_h)
        inner = ndimage.binary_erosion(on, iterations=1)
        g = np.where(walk & ~(self.mount & False), 1.0, np.inf)
        dk = np.where(inner, 1.0, np.inf)
        stp = np.where(walk & self.mount & on, 1.0, np.inf)
        return np.stack([g, stp, dk])[:, ::st, ::st]

    def _spread(self, walk, p, st=2):
        from skimage.graph import MCP_Geometric
        m = MCP_Geometric(self._cost3(walk, st), fully_connected=True)
        r, c = self.img(*p)
        cum, _ = m.find_costs([(0, r // st, c // st)])
        return cum

    def _unreachable(self, walk):
        st = 2
        cum = self._spread(walk, self.homes()[0][1], st)[0]
        reg = self.region[::st, ::st]
        ok = np.isfinite(cum)
        return [rec["code"] for rec in self.R if not (ok & (reg == rec["id"])).any()]

    def _distances(self):
        st = 2
        homes = self.homes()
        self.dist, self.spread = {}, {}
        for i, (rid, p) in enumerate(homes):
            cum = self._spread(self.walk, p, st)
            if i == 0: self.spread0 = cum
            row = []
            for _, pj in homes:
                r, c = self.img(*pj)
                v = cum[0, r // st, c // st]
                row.append(None if not np.isfinite(v) else int(v * st))
            self.dist[i] = row

    # nobody mines or builds under a deck, on a landing or at a pier
    def _node_probe(self):
        keep = self.walk
        self.walk = keep & ~ndimage.binary_dilation(self.under | self.mount | self.pier, iterations=2)
        super()._node_probe()
        self.walk = keep

    def _room_probe(self):
        keep = self.walk
        self.walk = keep & ~ndimage.binary_dilation(self.under | self.mount | self.pier, iterations=1)
        super()._room_probe()
        self.walk = keep

    # ── the overpass report ─────────────────────────────────────────────────
    def overpasses(self):
        out = []
        for d in self.decks:
            s, l = self._sl(d)
            for so, w in d["over"]:
                c = d["p0"] + d["u"] * so
                here = self.under & (np.abs(l) <= d["hw"]) & (np.abs(s - so) < 8.0)
                clear = float((self.deck_h - self.h)[here].min() - DECK_THICK) if here.any() else 0.0
                rid = int(self.at(self.region, c[0], c[1], 0)[0])
                out.append(dict(deck=d["name"], k=d["k"], x=float(c[0]), z=float(c[1]), clear=clear,
                                width=w - 4.8, over=self.R[rid]["code"]))
        return out

    def report(self):
        super().report()
        print(f"{len(self.decks)} decks, {len(self.pier_list)} piers"
              f" ({sum(p['on_land'] for p in self.pier_list)} on land)")
        for name in dict.fromkeys(d["name"] for d in self.decks):
            d = next(q for q in self.decks if q["name"] == name)
            sv = np.linspace(d["s0"], d["s1"], 400); hv = self.deck_height(d, sv)
            print(f"  {name:16} x{sum(q['name'] == name for q in self.decks)}  gap {d['r1'] - d['r0']:5.1f} m,"
                  f" {2 * d['hw']:.0f} m wide, {d['h0']:.1f} -> {d['h1']:.1f} m,"
                  f" steepest {np.abs(np.gradient(hv, sv)).max():.2f}, arches {np.round(np.diff(d['stations']), 1).tolist()}")
        for o in self.overpasses():
            if o["k"] == 0:
                print(f"  overpass: {o['deck']} over {o['over']} at ({o['x']:.0f},{o['z']:.0f}),"
                      f" free height {o['clear']:.1f} m{'' if o['clear'] >= CLEAR_MIN else ' TOO LOW'}, {o['width']:.0f} m between piers")
        void = self.water.mean(); dk = (np.isfinite(self.deck_h) & self.water).mean()
        print(f"chasm {void * 100:.0f} % of the map, {dk / void * 100:.0f} % of it bridged")

    # ── export ──────────────────────────────────────────────────────────────
    def boxes(self, d, step=7.0):
        """The deck as straight walking pieces: (s, height) of every joint."""
        cuts = [d["s0"], d["s1"]]
        if abs(d["h1"] - d["h0"]) > 0.01:
            a, b = d["slope_from"], d["slope_to"]
            n = max(6, int(round((b - a) / step)))
            cuts += list(np.linspace(a, b, n + 1))
        cuts = sorted(set(round(float(c), 3) for c in cuts))
        return [(c, float(self.deck_height(d, c))) for c in cuts]

    def export(self, map_name, display):
        # the piers standing on walkable ground are NoWalk like the trees
        keep = self.forest
        self.forest = self.forest | self.pier
        super().export(map_name, display)
        self.forest = keep
        out = []
        for d in self.decks:
            js = self.boxes(d)
            pts = []
            for s, h in js:
                p = d["p0"] + d["u"] * s
                pts += [round(float(p[0]), 3), round(h, 3), round(float(p[1]), 3)]
            s0 = js[0][0]                        # everything along a deck is counted from its first joint
            out.append(dict(name=d["name"], copy=int(d["k"]), halfWidth=d["hw"], joints=pts,
                            over=[round(float(q) - s0, 3) for q, _ in d["over"]],
                            stations=[round(float(v) - s0, 3) for v in d["stations"]]))
        with open(os.path.join(self.here, "decks.json"), "w", encoding="utf-8") as f:
            json.dump(dict(overlap=OVERLAP, lift=DECK_LIFT, decks=out), f, indent=1)
        # the chasm is not a waded river: its own mask, for the builder's paint
        Image.fromarray((self.water * 255).astype(np.uint8)).save(os.path.join(self.here, "chasm.png"))
        Image.fromarray((ndimage.binary_dilation(self.under | self.mount, iterations=1) * 255).astype(np.uint8)).save(
            os.path.join(self.here, "underdeck.png"))
        print("exported", len(out), "decks")
