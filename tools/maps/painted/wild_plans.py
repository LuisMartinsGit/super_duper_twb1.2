# wild_plans.py - the wild lands: where everything goes, and what it wears.
#
# plan.py calls LOOKS[map].plan and writes the rest of the look to look.json in
# the plan's folder: the two lands' grounds, the materials and their numbers,
# which kind wears which, what is sown. TerrainWildsPass reads it in Unity,
# preview.py in Blender, so both show the same thing.
import json
import numpy as np
from types import SimpleNamespace as NS
from scipy import ndimage as ndi
from plan import Planter, Works, step, sow, WATER
from maps import MAPS

# ── what things wear ─────────────────────────────────────────────────────────
BROAD = ((.773, .675, .905), (.961, .874, .917))          # the last step to the game's light, for broad leaves
V = lambda p, *v: dict(p=p, x=float(v[0]), y=float(v[1]) if len(v) > 1 else 0., z=float(v[2]) if len(v) > 2 else 0., w=float(v[3]) if len(v) > 3 else 0.)
def mat(name, shader, grounds=(), vectors=(), floats=(), colours=(), atlas=False, leafy=False):
    return dict(name=name, shader=shader, atlas=atlas, leafy=leafy, grounds=[dict(p=p, a=a, b=b) for p, a, b in grounds], vectors=list(vectors), floats=[dict(p=p, v=float(v)) for p, v in floats], colours=list(colours))
def fit(f): return [V("_FitScale", *f[0]), V("_FitPower", *f[1])]
def rock(name, first, second, tops1, tops2, cover=(.30, .80), cover2=None, tint=(1, 1, 1), smooth=0., bounce=(.55, .50, .40), bounce2=None):
    """first: what a rock on the first land shows (the shader's 'dry' side), second: on the second ('forest')."""
    c2 = cover2 or cover; b2 = bounce2 or bounce
    return mat(name, "TWB/Citadel/Rock", (("_FaceDry", first, ""), ("_FaceForest", second, ""), ("_TopDry", *tops1), ("_TopForest", *tops2), ("_Snow", tops1[0], "")),
               [V("_CoverDry", *cover), V("_CoverForest", *c2), V("_BounceDry", *bounce), V("_BounceForest", *b2)], [("_Smoothness", smooth)], [V("_Tint", *tint, 1)])
BARE = (-1.2, -1.2)      # nothing grows on a loose stone: with the turf's dark green on it, it looked like glass
def crystal(name, inside, tint=(1, 1, 1), bounce=(.62, .52, .46)):
    """One looks into it. inside: the painted ground its depths are made of."""
    return mat(name, "TWB/Citadel/Crystal", (("_Inside", inside, ""),), [V("_FarSide", .75, .62, .62), V("_Mirrors", .06, .62), V("_Bounce", *bounce)],
               [("_Finer", 2.4), ("_Bends", 1.5), ("_Through", .8), ("_SkyHue", .22), ("_Flash", 1.5), ("_Edge", .7)], [V("_Tint", *tint, 1)])
def leaf(name, tint, sway, flutter, back=.30, f=BROAD, bark=None):
    return mat(name, "TWB/Citadel/Foliage", vectors=[V("_LeafTint", *tint)] + fit(f), floats=[("_Backlight", back), ("_Sway", sway), ("_Flutter", flutter), ("_SnowShare", 0)], colours=[V("_Bark", *bark, 1)] if bark else [], atlas=True)
def low(name, tint, sway=3., flutter=1.4, back=.30):
    return mat(name, "TWB/Citadel/Undergrowth", vectors=[V("_LeafTint", *tint)] + fit(BROAD), floats=[("_Backlight", back), ("_Sway", sway), ("_Flutter", flutter)], atlas=True, leafy=True)
def blade(name, root, body, tip, head, sway=9., flutter=2.5, lean=.06, gain=1.5):
    """The colours are linear, as the design has them."""
    return mat(name, "TWB/Citadel/Undergrowth", colours=[V(p, *c, 1) for p, c in (("_Root", root), ("_Body", body), ("_Tip", tip), ("_Head", head))], floats=[("_Gain", gain), ("_Sway", sway), ("_Flutter", flutter), ("_Lean", lean)],
               vectors=fit(((.834, .801, .786), (1.023, .962, .902))), atlas=True)
def stone(name, paving, rubble, dust, bounce): return mat(name, "TWB/Citadel/Stone", (("_Masonry", "Masonry", ""), ("_Paving", paving, ""), ("_Rubble", rubble, ""), ("_Dust", dust, "")), [V("_Bounce", *bounce)])
def cover(name, edge, brightness=1., steep=False, within="", share=0., water=False): return dict(name=name, edge=edge, brightness=brightness, steep=steep, within=within, share=share, water=water)
def land(ground, tile, second, turned, bounce, *covers): return dict(ground=ground, tile=tile, secondTile=second, turned=turned, bounce=dict(zip("xyz", bounce)), covers=list(covers))
def sown(plan, mesh, kinds, material, wide, tall): return dict(plan=plan + ".png", mesh=mesh, kinds=kinds, material=material, wideMin=wide[0], wideMax=wide[1], tallMin=tall[0], tallMax=tall[1])
def wears(**k): return [dict(mesh=n.replace("_", " "), material=v[0], stands=v[1]) for n, v in k.items()]

def write(m, look):
    water = bool(m.water)
    json.dump(dict(name=m.name, prefix=m.prefix, hasWater=water, waterX=m.water[0] if water else 0, waterZ=m.water[1] if water else 0, waterSide=m.water[2] if water else 0, drift=look.drift, runs=look.runs, clear=look.clear,
                   first=look.first, second=look.second, materials=look.materials, kinds=look.kinds, sown=look.sown, stone=look.stone, rock=look.rock),
              open(m.plan + "/look.json", "w", encoding="utf-8", newline="\n"), indent=1)

# ── what the plans share ─────────────────────────────────────────────────────
def torn(M, metres, seed, fine=.34):
    """The map's noise with frayed shapes in place of round ones. Spread as the plain one is: a threshold still says the same share."""
    plain = M.noise(metres, seed); mixed = (1 - fine) * plain + fine * M.noise(max(metres * .2, 3.0), seed + 300)
    return np.interp(mixed, np.sort(mixed.ravel())[::97], np.sort(plain.ravel())[::97]).astype(np.float32)
def old_floor(M, hill, seed, metres=8):
    """The paving on a Sanctum's hill: nearly whole round the middle, further out only patches of it that the ground has left."""
    d = ndi.distance_transform_edt(hill); return step(torn(M, metres, seed, .5) * .80 + d / max(d.max(), 1) * .50, .54, .66) * hill
def ground_of(M, a): i, j = np.unravel_index(np.argmax(a), a.shape); return i, j, j - M.S / 2, i - M.Sz / 2
def ways(M, seed, far, wide=3.0):
    t = M.trails([(s, [t for t in M.starts if t != s and np.hypot(t[0] - s[0], t[1] - s[1]) < far]) for s in M.starts], seed)
    return step(t + (M.noise(6, seed + 1) - .5) * 4, wide, .7)
def off_starts(M, r):
    zz, xx = np.ogrid[:M.nz, :M.n]; d = np.min([np.hypot(xx - x - M.S / 2, zz - z - M.Sz / 2) for x, z in M.starts], 0); return step(d, r, r + 6)
def on_outcrops(M, P, W, names, need, sink, most, apart, low=0., seed=1, rim=False):
    """A ruin on the widest places of blocked ground, not two too near."""
    k = 2 * int(need) + 1; level = ndi.maximum_filter(M.H, k) - ndi.minimum_filter(M.H, k)                      # it must not hang over a brink
    room = np.where(M.mtn & (level < sink + .7) & (M.H > low), np.minimum(M.d_walk, need + 4), 0); r = np.random.default_rng(seed); done = []
    cand = np.argwhere(room > need); r.shuffle(cand)
    for i, j in cand:
        x, z = j - M.S / 2, i - M.Sz / 2
        if len(done) >= most: break
        if max(abs(x) / M.S, abs(z) / M.Sz) > .47 or any(np.hypot(x - u, z - v) < apart for u, v in done): continue
        if rim and M.d_walk[i, j] > need + 9: continue
        done.append((x, z)); W.put(names[len(done) % len(names)], x, z, np.degrees(np.arctan2(-x, -z)) % 360, sink); P.clear(x, z, need + .6)
def piers(M, W, reach=14., both=(1, 2), need=2.3):
    """What is left of the old bridges: piers in deep water beside the fords."""
    lab, k = ndi.label(M.wet & ~M.deep & (M.d_block < 1) & (ndi.uniform_filter((M.wet & ~M.deep).astype(np.float32), 9) > .7)); seen = []
    for q in range(1, k + 1):
        if (lab == q).sum() < 40: continue
        ci, cj = ndi.center_of_mass(lab == q); x, z = cj - M.S / 2, ci - M.Sz / 2
        zz, xx = np.ogrid[:M.nz, :M.n]; d = np.hypot(xx - cj, zz - ci); a = np.where((d < reach + 12) & M.deep & (M.d_walk > need), M.d_walk * 4 - d, -99)
        for n in range(4):
            if a.max() < -90: break
            i, j, px, pz = ground_of(M, a)
            if all(np.hypot(px - u, pz - v) > 6 for u, v in seen): seen.append((px, pz)); W.put(f"Pier {both[len(seen) % len(both)]}", px, pz, np.degrees(np.arctan2(px - x, pz - z)) % 360, .4)
            a = np.where(np.hypot(xx - j, zz - i) < 7, -99, a)
def finish(P, W): P.save(); W.save()

# ── Sallowmere: the swamp ────────────────────────────────────────────────────
def sallowmere(M):
    P, W = Planter(M, 14), Works(M); N = M.noise
    second = ndi.binary_dilation(M.regions("Keep"), iterations=2); barrow = M.regions("Barrow"); M.mtn_deep = M.mtn & (M.d_walk > 7)
    ford = ndi.binary_dilation(M.wet & ~M.deep & (ndi.uniform_filter((M.wet & ~M.deep).astype(np.float32), 5) > .8), iterations=3); d_ford = ndi.distance_transform_edt(~ford)
    way = ways(M, 3, 400, 2.6); dry = step(M.d_ramp, 3, 7) * step(M.d_forest, 1, 3)
    n = .72 * N(17, 21) + .28 * N(6, 22)
    clear = off_starts(M, 13) * (1 - way) * step(M.d_wet, 3, 6) * step(M.d_block, 1.5, 4) * dry * np.where(barrow, 0, 1)
    pool = step(n, .615, .645) * step(clear, .4, .8); peat = np.maximum(step(n, .470, .590) * clear, step(M.d_wet + (N(6, 20) - .5) * 4, 4.5, 1.0))
    cov = {"a": [np.where(second, step(N(15, 23) + (M.d_forest < 5) * .35, .56, .72), step(N(19, 24), .54, .70)), peat, pool, np.maximum(way * (1 - pool), step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0))],
           "b": [old_floor(M, barrow, 29), step(WATER - M.H, .15, .9)]}
    piers(M, W, 12, need=1.6); said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 2.2, (.60, .90))}"]
    # cypresses in the black water of the moats and on every thicket, broader trees behind them
    wet = M.deep & (M.d_walk > .9) & (d_ford > 3.5) & (N(13, 41) > .20)
    x, z = P.spots(wet, 5.2); k0 = len(P.rows); said.append(f"cypress in the water {P.put('Cypress', x, z, (.62, .92), (.95, 1.15), .05)}")
    P.rows[k0:] = [(r[0], r[1], max(r[2], WATER - .45), *r[3:]) for r in P.rows[k0:]]
    wood = M.forest & (M.d_walk > .75)
    x, z = P.spots(wood, 3.3); said.append(f"cypress {P.put('Cypress', x, z, (.55, .98), (.92, 1.2))}")
    for u, v in zip(x, z): P.clear(u, v, 1.4)
    x, z = P.spots(M.forest & (N(12, 45) > .55), 3.6); said.append(f"gum {P.put('Gum', x, z, (.55, .85), (.85, 1.1))}")
    x, z = P.spots(M.forest, 1.9); said.append(f"shrub {P.put('Shrub', x, z, (.75, 1.25), (.75, 1.1), .04)}")
    land_ = M.walk & (M.H > WATER + .1) & ~barrow
    shore = step(abs(n - .620), .035, .010) * clear                                                # the pools' rims
    edge = step(abs(M.H - WATER + .05), .75, .25) * (M.d_wet < 4) * step(d_ford, .5, 4)
    said.append(f"reed {sow(M, 'reed', edge * 1.5 * step(N(9, 52), .15, .4) + np.where(land_, shore * step(N(10, 53), .35, .6) * .8, 0), 1, True)}")
    said.append(f"bog sedge {sow(M, 'bog_sedge', np.where(land_, (1 - pool) * (1 - way) * (M.d_wet > 1) * (.10 + .75 * step(N(12, 54), .46, .78)), 0) + M.forest * .4, 2, True)}")
    said.append(f"fern {sow(M, 'fern', np.where(M.forest | (M.d_forest < 3) & land_, .30, 0) + np.where(second & land_, step(N(13, 55), .66, .80) * .16 * (1 - way) * (1 - pool), 0), 3, True)}")
    finish(P, W); return cov, second.astype(np.float32), np.zeros_like(M.H), said

def duckweed(M, d, ns, px, col, alpha):
    """Rafts of duckweed on the still black water, torn where it moves."""
    n = .6 * ns(5.0, 63) + .4 * ns(1.6, 64); w = step(n, .53, .60) * step(d, .12, .35); speck = step(ns(.9, 65), .50, .62) * step(n, .42, .55) * step(d, .1, .3)
    a = np.maximum(w * .92, speck * .75)[..., None]; g = np.array([.120, .135, .052]) * (.70 + .60 * ns(1.1, 66)[..., None])
    return col + (g - col) * a, np.maximum(alpha, a[..., 0])

# ── Palecap: the giant mushrooms ─────────────────────────────────────────────
def palecap(M):
    P, W = Planter(M, 18), Works(M); N = M.noise; barrow = M.regions("Barrow"); M.mtn_deep = M.mtn & (M.d_walk > 7)
    second = M.regions("Crag", "Ledge", "Hollow") | M.mtn; second = second | ndi.binary_closing(second, iterations=2)
    way = ways(M, 3, 230, 2.8)
    moss = step(torn(M, 24, 23), .50, .64); web = step(torn(M, 17, 24), .66, .76) * off_starts(M, 8)
    cov = {"a": [np.where(second, step(torn(M, 22, 25), .52, .66), moss), np.where(second, step(torn(M, 30, 26), .60, .74) * .9, web), np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)), np.where(second, step(M.slope + (N(10, 27) - .5) * .7, .75, 1.0) * M.mtn, step(M.d_forest + (N(8, 29) - .4) * 8, 7, 1) + step(torn(M, 12, 30), .70, .82))],
           "b": [old_floor(M, barrow, 29), step(M.d_wet, 2.5, 0) * (M.d_wet < 4)]}
    cov["a"][3] = np.clip(cov["a"][3], 0, 1); c0, c1 = cov["a"][0], cov["a"][1]
    on_outcrops(M, P, W, ("Stump 1", "Cairn 1", "Cairn 2"), 3.4, .6, 8, 46, seed=5)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 2.9, (.70, 1.05))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 3.5) & (M.slope > .3), 12); said.append(f"crag {P.put('Crag', x, z, (.7, 1.2), (.7, 1.0), 1.0)}")
    group = N(15, 42); room = M.mtn & (M.slope < 1.2)
    for name, m, gap, wide in (("Palecap", (M.d_walk > 2.4) & (group > .42), 5.6, (.70, 1.25)), ("Russet", (M.d_walk > 1.5) & (group < .62), 4.2, (.55, 1.10)), ("Greycap", M.d_walk > 1.2, 4.0, (.50, 1.0))):
        x, z = P.spots(room & m, gap); said.append(f"{name} {P.put(name, x, z, wide, (.88, 1.12), .10)}")
        for u, v in zip(x, z): P.clear(u, v, 1.7)
    x, z = P.spots(M.forest & (M.d_walk > .8), 3.6); t = P.r.uniform(size=len(x))
    for name, m in (("Palecap", t < .40), ("Russet", (t >= .40) & (t < .75)), ("Greycap", t >= .75)): said.append(f"{name} in the copses {P.put(name, x[m], z[m], (.55, .95), (.9, 1.15), .08)}")
    for u, v in zip(x, z): P.clear(u, v, 1.0)
    ledge = M.steep & ~M.mtn & (M.d_walk > .9) & (M.d_ramp > 4) & (M.d_wet > 2) & (N(9, 43) > .45)                  # small ones out of the cliffs themselves
    x, z = P.spots(ledge, 3.4); said.append(f"on the cliffs {P.put('Russet', x, z, (.26, .46), (.9, 1.2), .15)}")
    x, z = P.spots(M.mtn & (M.d_walk > .8), 5.0); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.4), (.7, 1.1), .12)}")
    x, z = P.spots(M.forest, 2.3); said.append(f"shrub {P.put('Shrub', x, z, (.7, 1.2), (.7, 1.0), .04)}")
    open_ = M.walk & (M.d_wet > 1.5); free = (1 - way) * (1 - cov["b"][0]); moss1, heath, moss2 = np.where(second, 0, c0), np.where(second, c0, 0), np.where(second, c1, 0); web1 = np.where(second, 0, c1)
    said.append(f"button {sow(M, 'button', np.where(open_, (.03 + .30 * web1 + step(N(9, 51), .70, .88) * .30) * free, 0) + np.where(M.forest | M.mtn & (M.slope < .9), .20, 0), 1, True)}")
    said.append(f"heath grass {sow(M, 'heath_grass', np.where(open_, (.05 + .42 * moss1 + .70 * heath + .35 * step(N(17, 53), .54, .82)) * free * (1 - .8 * web1), 0), 2, True)}")
    said.append(f"fern {sow(M, 'fern', np.where(M.forest | M.mtn & (M.slope < .9), .22, 0) + np.where(open_, (.10 * np.maximum(moss1, moss2) + step(N(21, 54), .72, .86) * .12) * free, 0), 3, True)}")
    rim = step(abs(M.H - WATER + .05), .75, .25) * (M.d_wet < 4) * step(N(6, 55), .30, .52); said.append(f"reed {sow(M, 'reed', rim * 1.8, 4, True)}")
    said.append(f"pebbles {sow(M, 'pebbles', np.where(open_, (.015 + .16 * step(M.d_block + (N(7, 56) - .5) * 6, 5, 1)) * (1 - way), 0) + np.where(barrow, .05, 0), 5, True)}")
    finish(P, W); return cov, second.astype(np.float32), np.zeros_like(M.H), said

# ── Redmarch: the red rocks ──────────────────────────────────────────────────
def redmarch(M):
    P, W = Planter(M, 15), Works(M); N = M.noise; barrow = M.regions("Oathstone"); M.mtn_deep = M.mtn & (M.d_walk > 7)
    second = ndi.binary_dilation(M.regions("High", "Bastion", "Tarn"), iterations=1); way = ways(M, 3, 260, 3.0)
    slick = np.maximum(step(M.slope + (N(10, 27) - .5) * .6, .55, .9) * M.mtn, step(N(20, 31), .55, .70) * step(M.d_walk, .5, 2.5) * M.mtn)      # its slabs look like something to walk round: never on open ground
    cov = {"a": [np.where(second, step(torn(M, 28, 23), .52, .66), step(torn(M, 34, 23) + step(M.d_cliff, 14, 3) * .22, .56, .72)), np.where(second, step(torn(M, 20, 24), .60, .74), step(torn(M, 22, 25), .57, .70)), np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)), slick],
           "b": [old_floor(M, barrow, 29), step(M.d_cliff + (N(7, 30) - .5) * 5, 3.4, .8) * ~M.steep]}
    on_outcrops(M, P, W, ("Watchtower 1", "Stump 1", "Cairn 1", "Cairn 2"), 3.8, .7, 6, 60, seed=4)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 2.6, (.75, 1.10))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 2.6) & (N(18, 40) > .45), 8.0); said.append(f"crag {P.put('Crag', x, z, (.7, 1.15), (.6, 1.0), .9)}")
    for u, v in zip(x, z): P.clear(u, v, 2.2)
    x, z = P.spots(M.mtn & (M.d_walk > 1.3) & (M.slope < 1.4) & (N(14, 41) > .30), 5.0); said.append(f"hoodoo {P.put('Hoodoo', x, z, (.75, 1.25), (.75, 1.20), .10)}")
    for u, v in zip(x, z): P.clear(u, v, 1.6)
    x, z = P.spots(M.forest & (M.d_walk > .8), 4.6); said.append(f"hoodoo in the copses {P.put('Hoodoo', x, z, (.60, .95), (.70, 1.05), .10)}")
    for u, v in zip(x, z): P.clear(u, v, 1.3)
    x, z = P.spots((M.forest | M.mtn & (M.slope < .9)) & (M.d_walk > .7), 4.6); said.append(f"saguaro {P.put('Saguaro', x, z, (.75, 1.15), (.8, 1.1), .08)}")
    for u, v in zip(x, z): P.clear(u, v, .9)
    x, z = P.spots(M.mtn & (M.d_walk > .7), 3.2); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.6), (.7, 1.1), .12)}")
    x, z = P.spots(M.forest, 2.0); said.append(f"shrub {P.put('Shrub', x, z, (.7, 1.2), (.65, .95), .04)}")
    open_ = M.walk; free = (1 - way) * (1 - np.clip(slick, 0, 1)) * (1 - cov["b"][0]); c0, c1, wash = *cov["a"][:2], cov["b"][1]
    straw, sage = np.where(second, c0, 0), np.where(second, 0, c1)
    said.append(f"dry grass {sow(M, 'dry_grass', np.where(open_, (.05 + 1.05 * straw + .30 * sage + .40 * step(N(15, 51), .56, .80)) * free, 0) + M.forest * .5, 1, True)}")
    said.append(f"sage {sow(M, 'sage', np.where(open_, (.02 + .26 * sage + .05 * straw + step(N(13, 52), .58, .80) * .14) * free, 0) + np.where(M.mtn & (M.slope < .9), .07, 0), 2, True)}")
    said.append(f"pebbles {sow(M, 'pebbles', np.where(open_, .02 + .30 * wash + .10 * step(N(11, 53), .60, .78), 0) * (1 - way), 3, True)}")
    finish(P, W); return cov, second.astype(np.float32), np.zeros_like(M.H), said

# ── Trine Hollow: the crystal wilderness ─────────────────────────────────────
def trine_hollow(M):
    P, W = Planter(M, 13), Works(M); N = M.noise; saddle = M.regions("Saddle"); M.mtn_deep = M.mtn & (M.d_walk > 7)
    second = M.regions("Throne", "Aerie", "Spire", "Saddle") | M.mtn; second = second | ndi.binary_closing(second, iterations=2)
    second[[0, -1]], second[:, [0, -1]] = second[[1, -2]], second[:, [1, -2]]
    way = ways(M, 3, 900, 3.2); near = step(M.d_block, 11, 2)
    chips = step(torn(M, 20, 24) + near * .22, .66, .80); geode = step(torn(M, 26, 31), .60, .74) * M.mtn * step(M.d_walk, 2, 6)
    cov = {"a": [np.where(second, step(torn(M, 30, 23), .54, .68), step(torn(M, 36, 23), .54, .68)), chips * np.where(M.mtn, .8, 1), np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)), np.where(second, step(M.slope + (N(10, 27) - .5) * .7, .58, .92) * M.mtn, step(torn(M, 24, 25), .70, .82))],
           "b": [old_floor(M, saddle, 29), geode]}
    on_outcrops(M, P, W, ("Cairn 1", "Beacon 1", "Cairn 2"), 4.6, .7, 12, 70, seed=6, rim=True)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 3.1, (.80, 1.2))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 15) & (N(44, 39) > .52), 21); said.append(f"giant {P.put('Giant', x, z, (.75, 1.35), (.80, 1.20), .6)}")
    for u, v in zip(x, z): P.clear(u, v, 4.6)
    # veins: each stretch of rock has its own crystal; big ones only well behind the edge
    vein = N(46, 42); lode = N(17, 43); room = M.mtn & (M.slope < 1.5)
    kinds = (("Rose", vein < .55), ("Milk", (vein >= .55) & (vein < .74)), ("Smoke", vein >= .74))
    for name, m in kinds:
        x, z = P.spots(room & m & (M.d_walk > 6) & (lode > .38), 7.6); n = P.put(name, x, z, (.80, 1.35), (.85, 1.15), .25)
        for u, v in zip(x, z): P.clear(u, v, 2.8)
        x, z = P.spots(room & m & (M.d_walk > 1.9) & (M.d_walk < 16) & (lode > .27), 4.4); n += P.put(name, x, z, (.46, .82), (.85, 1.20), .15)
        for u, v in zip(x, z): P.clear(u, v, 1.4)
        x, z = P.spots(M.forest & m & (M.d_walk > 1.0), 5.6); n += P.put(name, x, z, (.45, .80), (.85, 1.1), .12)
        for u, v in zip(x, z): P.clear(u, v, 1.6)
        x, z = P.spots(M.steep & ~M.mtn & m & (M.d_walk > .9) & (M.d_ramp > 4) & (lode > .30), 3.4); n += P.put(name, x, z, (.28, .56), (.85, 1.2), .15)
        said.append(f"{name} {n}")
    x, z = P.spots(M.mtn & (M.d_walk > 5) & (M.slope > .35), 15); said.append(f"crag {P.put('Crag', x, z, (.8, 1.5), (.8, 1.2), 1.0)}")
    x, z = P.spots(M.mtn & (M.d_walk > 1) & (M.d_walk < 60) & (N(14, 41) > .55), 7.0); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.5), (.7, 1.1), .12)}")
    x, z = P.spots(M.forest & (M.d_walk > 1), 3.8); said.append(f"silverleaf {P.put('Silverleaf', x, z, (.70, 1.05), (.9, 1.1))}")
    x, z = P.spots(M.mtn & (M.d_walk > 1.8) & (M.d_walk < 26) & (M.slope < .9) & (N(26, 44) > .60), 5.2); said.append(f"silverleaf on the rim {P.put('Silverleaf', x, z, (.65, 1.0), (.85, 1.05))}")
    x, z = P.spots(M.forest, 2.3); said.append(f"shrub {P.put('Shrub', x, z, (.75, 1.25), (.75, 1.05), .04)}")
    open_ = M.walk; c0, c3 = cov["a"][0], cov["a"][3]; free = (1 - way) * (1 - cov["b"][0]); plume, blush = np.where(second, 0, c0), np.where(second, c0, c3)
    said.append(f"feather grass {sow(M, 'feather_grass', np.where(open_, (.13 + .85 * plume + .24 * blush + .46 * step(N(24, 51), .48, .80)) * free * (1 - .8 * chips), 0) + M.forest * .45, 1, True)}")
    said.append(f"splinter {sow(M, 'splinter', np.where(open_, chips * .32 * (1 - way), 0) + np.where(M.mtn & (M.d_walk < 40), geode * .30 + .05, 0), 2, True)}")
    said.append(f"pebbles {sow(M, 'pebbles', np.where(open_, .015 + .10 * chips + .12 * step(near, .5, 1), 0) * (1 - way), 3, True)}")
    finish(P, W); return cov, second.astype(np.float32), np.zeros_like(M.H), said

# ── Petalford: the blossom ───────────────────────────────────────────────────
def petalford(M):
    P, W = Planter(M, 16), Works(M); N = M.noise; M.mtn_deep = M.mtn & (M.d_walk > 7)
    second = M.regions("PassC", "PlW", "PlE", "Sh", "P", "Sp") | M.mtn; second = second | ndi.binary_closing(second, iterations=2)
    second[[0, -1]], second[:, [0, -1]] = second[[1, -2]], second[:, [1, -2]]
    way = ways(M, 3, 460, 3.0); ford = ndi.binary_dilation(M.wet & ~M.deep & (ndi.uniform_filter((M.wet & ~M.deep).astype(np.float32), 9) > .8), iterations=5); d_ford = ndi.distance_transform_edt(~ford)
    # where the trees are to stand first: their petals lie round them
    grove = N(30, 42); room = (M.mtn & (M.d_walk > 1.5) & (M.slope < 1.1) & (M.H < 33)) | (M.forest & (M.d_walk > .9)); trees = room & (grove > .34)
    under = step(ndi.distance_transform_edt(~trees) + (N(7, 21) - .5) * 8, 8, 1); drift = np.maximum(step(torn(M, 26, 23, .42), .66, .80) * .95, under * step(N(11, 24), .25, .45))
    cov = {"a": [drift * (1 - way), np.where(second, step(torn(M, 28, 25), .62, .74) * step(M.d_cliff, 9, 2), step(torn(M, 30, 25), .56, .70)), np.maximum(way, step(M.d_ramp + (N(6, 28) - .5) * 4, 4, 0)), np.where(second, step(M.slope + (N(10, 27) - .5) * .7, .62, .95) * M.mtn, step(M.d_wet + (N(6, 20) - .5) * 4, 4.2, .8))],
           "b": [np.zeros_like(M.H), step(WATER - M.H, .15, .9)]}
    piers(M, W, 26); on_outcrops(M, P, W, ("Arch 1", "Watchtower 1", "Cairn 1", "Steading 1"), 5.0, .6, 16, 58, seed=8)
    said = [f"works {len(W.rows)}", f"cliff {P.cliffs('Cliff', 3.0, (.78, 1.15))}"]
    x, z = P.spots(M.mtn & (M.d_walk > 4.5) & (M.slope > .35), 13); said.append(f"crag {P.put('Crag', x, z, (.8, 1.4), (.8, 1.15), 1.0)}")
    x, z = P.spots(M.mtn & (M.d_walk > 1.0) & (N(14, 41) > .55), 6.5); said.append(f"boulder {P.put('Boulder', x, z, (.6, 1.5), (.7, 1.1), .12)}")
    rose = N(38, 43) > .52
    for name, m in (("White blossom", ~rose), ("Rose blossom", rose)):
        x, z = P.spots(trees & m, 5.0); said.append(f"{name} {P.put(name, x, z, (.75, 1.20), (.9, 1.1))}")
    x, z = P.spots(room & (grove <= .34) & (M.H < 24), 4.8); said.append(f"beech {P.put('Beech', x, z, (.75, 1.1), (.9, 1.1))}")
    x, z = P.spots(M.mtn & (M.d_walk > 3) & (M.slope < 1.1) & (N(24, 44) > .50), 5.2); 
    keep = P.M.H[P.M.ij(x, z)] >= 24; said.append(f"fir {P.put('Fir', x[keep], z[keep], (.60, 1.0), (.9, 1.1))}")
    x, z = P.spots(M.forest, 2.4); said.append(f"shrub {P.put('Shrub', x, z, (.8, 1.3), (.8, 1.1), .04)}")
    open_ = M.walk & (M.H > WATER + .1); edge = step(abs(M.H - WATER + .05), .75, .25) * (M.d_wet < 4) * step(d_ford, 1, 6) * step(N(12, 52), .45, .65)
    said.append(f"reed {sow(M, 'reed', edge * 1.6, 1, True)}")
    c1, c3 = cov["a"][1], cov["a"][3]; may, moss, shingle = np.where(second, 0, c1), np.where(second, c1, 0), np.where(second, 0, c3)
    said.append(f"meadow grass {sow(M, 'meadow_grass', np.where(open_, (.06 + .70 * may + .30 * moss + .34 * step(N(20, 53), .52, .82)) * (1 - way) * (1 - shingle), 0) + M.forest * .35, 2, True)}")
    said.append(f"pebbles {sow(M, 'pebbles', np.where(open_, .012 + .22 * shingle + .10 * step(M.d_block + (N(7, 56) - .5) * 6, 5, 1), 0) * (1 - way), 4, True)}")
    said.append(f"fern {sow(M, 'fern', np.where(M.forest | M.mtn & (M.slope < .9) & (M.d_walk < 30), .13, 0), 3, True)}")
    finish(P, W); return cov, second.astype(np.float32), np.zeros_like(M.H), said

# ── the looks ────────────────────────────────────────────────────────────────
ORD = lambda a, b: ([a["ground"]] + [c["name"] for c in a["covers"]], [b["ground"]] + [c["name"] for c in b["covers"]])
def look(plan, first, second, materials, kinds, sown_, crown, water=None, drift=.2, runs=False, clear=1.3):
    rocks = [m["name"] for m in materials if m["shader"].endswith("Rock")]
    return NS(plan=plan, first=first, second=second, order=ORD(first, second), materials=materials, kinds=kinds, sown=sown_, crown=crown, water=water or dict(deep=(0, 0, 0), mid=(0, 0, 0), pale=(0, 0, 0), foam=(0, 0, 0), foamy=0, clear=.4), drift=drift, runs=runs, clear=clear,
              stone=next(m["name"] for m in materials if m["shader"].endswith("Stone")), rock=rocks[0])
STONE = {"Cliff": ((.17, .17, .16), 1.3), "Crag": ((.19, .19, .18), 1.8), "Boulder": ((.17, .17, .16), .6)}
def stones(c): return {k: (tuple(c), r) for k, (_, r) in STONE.items()}
NONE = (-5, -5)

def _sallowmere():
    c = lambda a: (a, cover("Peat", .36), cover("Black pool", .20, water=True), cover("Loam", .42), cover("Old flags", .26), cover("Mire bed", .30), cover("Root bank", .18, .9, True))
    return look(sallowmere, land("Bog turf", 10, 15.2, .9, (.60, .58, .40), *c(cover("Sphagnum", .42))), land("Hummock moss", 9.5, 14.3, .38, (.55, .62, .38), *c(cover("Cypress litter", .36))),
        [rock("Swamp Rock", "Bog stone", "Bog stone", ("Hummock moss", "Bog turf"), ("Hummock moss", "Cypress litter"), (.35, .85)), stone("Swamp Stone", "Old flags", "Rubble", "Hummock moss", (.45, .46, .34)),
         leaf("Cypress", (.92, .96, 1.00), 1.0, .6, bark=(.300, .300, .195)), leaf("Gum", (.40, .40, .46), 1.4, .8), leaf("Shrub", (.46, .45, .50), 2.0, .9),
         blade("Bog Sedge", (.050, .052, .024), (.150, .150, .058), (.330, .300, .125), (.36, .25, .12)), blade("Reed", (.036, .050, .026), (.120, .135, .054), (.290, .250, .110), (.20, .11, .055), lean=.12), low("Fern", (.36, .34, .40))],
        wears(Cypress=("Cypress", False), Gum=("Gum", True), Shrub=("Shrub", True), Boulder=("Swamp Rock", True), Cliff=("Swamp Rock", False), Crag=("Swamp Rock", False)),
        [sown("bog_sedge", "Bog sedge", 3, "Bog Sedge", (.65, 1.15), (.65, 1.25)), sown("reed", "Reed", 2, "Reed", (.60, 1.05), (.55, 1.0)), sown("fern", "Fern", 3, "Fern", (.55, 1.05), (.6, 1.15))],
        {"Cypress": ((.080, .088, .040), 2.5), "Gum": ((.050, .062, .028), 1.7), "Shrub": ((.075, .075, .036), .8)} | stones((.11, .11, .09)),
        dict(deep=(.010, .014, .012), mid=(.022, .028, .021), pale=(.060, .062, .040), foam=(.16, .17, .12), foamy=.25, clear=.62, over=duckweed), .08, clear=.7)

def _palecap():
    return look(palecap, land("Leaf mould", 9, 13.7, .9, (.74, .60, .44), cover("Deep moss", .40), cover("Mycelium", .30), cover("Loam", .42), cover("Pale litter", .36), cover("Old flags", .26), cover("Pond bed", .30), cover("Chalk face", .18, .95, True)),
        land("Grey lichen", 9.5, 14.4, .38, (.72, .68, .54), cover("Heath moss", .36), cover("Deep moss", .40), cover("Loam", .42), cover("Chalk", .26, .9, True, "Chalk face", .45), cover("Old flags", .26), cover("Pond bed", .30), cover("Chalk face", .18, .95, True)),
        [rock("Mushroom Rock", "Chalk face", "Chalk face", ("Deep moss", "Leaf mould"), ("Grey lichen", "Heath moss"), (.25, .70), tint=(1.12, 1.16, 1.26), bounce=(.46, .47, .46)), rock("Mushroom Pebble", "Chalk face", "Chalk face", ("Deep moss", "Leaf mould"), ("Grey lichen", "Heath moss"), BARE, tint=(.86, .84, .82), bounce=(.46, .45, .42)), stone("Mushroom Stone", "Old flags", "Scree", "Deep moss", (.60, .54, .42)),
         leaf("Mushroom", (.92, .96, .96), .12, .04, .05), leaf("Shrub", (.72, .74, .68), 2.0, .9), low("Button", (.90, .94, .92), .4, .15, .05), low("Fern", (.38, .38, .42)),
         blade("Heath Grass", (.060, .054, .026), (.165, .145, .062), (.340, .290, .140), (.42, .33, .18)), blade("Reed", (.036, .050, .026), (.120, .135, .054), (.290, .250, .110), (.20, .11, .055), lean=.12)],
        wears(Palecap=("Mushroom", True), Russet=("Mushroom", True), Greycap=("Mushroom", True), Shrub=("Shrub", True), Boulder=("Mushroom Rock", True), Cliff=("Mushroom Rock", False), Crag=("Mushroom Rock", False)),
        [sown("button", "Button", 3, "Button", (.7, 1.25), (.7, 1.25)), sown("heath_grass", "Heath grass", 3, "Heath Grass", (.85, 1.45), (.65, 1.15)), sown("fern", "Fern", 3, "Fern", (.6, 1.1), (.6, 1.15)), sown("reed", "Reed", 2, "Reed", (.60, 1.05), (.55, 1.0)), sown("pebbles", "Pebbles", 3, "Mushroom Pebble", (.7, 1.3), (.7, 1.2))],
        {"Palecap": ((.52, .45, .33), 2.6), "Russet": ((.26, .105, .055), 2.1), "Greycap": ((.27, .24, .19), 1.7), "Shrub": ((.11, .085, .04), .8)} | stones((.24, .22, .18)),
        dict(deep=(.020, .036, .034), mid=(.046, .070, .058), pale=(.150, .165, .115), foam=(.42, .42, .34), foamy=.6, clear=.5), .1, clear=1.2)

def _redmarch():
    return look(redmarch, land("Red earth", 11, 16.6, .9, (.95, .52, .34), cover("Blown sand", .42), cover("Sage flat", .42), cover("Loam", .42), cover("Slickrock", .24, .92), cover("Old flags", .26), cover("Wash gravel", .32), cover("Banded rock", .16, 1.0, True)),
        land("Pale shelf", 11.5, 17.2, .38, (.95, .62, .42), cover("Dry grass", .42), cover("Pan", .36), cover("Loam", .42), cover("Slickrock", .24, .98), cover("Old flags", .26), cover("Wash gravel", .32), cover("Banded rock", .16, 1.0, True)),
        [rock("Red Rock", "Banded rock", "Banded rock", ("Blown sand", "Red earth"), ("Pale shelf", "Pan"), (.02, .30), bounce=(.46, .33, .28)), stone("Red Stone", "Old flags", "Wash gravel", "Blown sand", (.70, .44, .30)),
         leaf("Saguaro", (1, 1, 1), .10, .05, bark=(.400, .455, .300)), leaf("Shrub", (.90, .92, .84), 1.8, .8), low("Sage", (.80, .86, .84), 1.6, .8),
         blade("Dry Grass", (.170, .105, .045), (.440, .300, .125), (.700, .520, .260), (.74, .56, .30), 12., 3., .10)],
        wears(Hoodoo=("Red Rock", True), Saguaro=("Saguaro", True), Shrub=("Shrub", True), Boulder=("Red Rock", True), Cliff=("Red Rock", False), Crag=("Red Rock", False)),
        [sown("dry_grass", "Dry grass", 3, "Dry Grass", (.95, 1.65), (.60, 1.10)), sown("sage", "Sage", 3, "Sage", (.45, .90), (.5, .95)), sown("pebbles", "Pebbles", 3, "Red Rock", (.7, 1.5), (.7, 1.3))],
        {"Hoodoo": ((.36, .15, .08), 1.2), "Saguaro": ((.10, .13, .07), .7), "Shrub": ((.17, .165, .10), .8)} | stones((.33, .14, .08)))

def _trine_hollow():
    return look(trine_hollow, land("Silver steppe", 10, 15.2, .9, (.74, .77, .68), cover("Feather grass", .42), cover("Splinter field", .30), cover("Loam", .42), cover("Blush moss", .40), cover("Old flags", .26), cover("Geode floor", .28), cover("Slate face", .18, 1.1, True)),
        land("Shadow heath", 9.5, 14.4, .38, (.58, .60, .57), cover("Blush moss", .40), cover("Splinter field", .30), cover("Loam", .42), cover("Slate", .26, 1., True, "Slate face", .42), cover("Old flags", .26), cover("Geode floor", .28), cover("Slate face", .18, 1.1, True)),
        [rock("Crystal Rock", "Slate face", "Slate face", ("Silver steppe", "Blush moss"), ("Shadow heath", "Blush moss"), (.15, .60)), rock("Crystal Pebble", "Slate face", "Slate face", ("Silver steppe", "Blush moss"), ("Shadow heath", "Blush moss"), BARE, tint=(1.95, 2.00, 2.15), bounce=(.46, .48, .52)), stone("Crystal Stone", "Old flags", "Splinter field", "Shadow heath", (.56, .50, .44)),
         crystal("Rose Crystal", "Rose crystal", (1, .97, 1.08)), crystal("Smoke Crystal", "Smoke crystal", (1, 1, 1)), crystal("Milk Crystal", "Milk crystal", (1, 1, 1)),
         leaf("Silverleaf", (.80, .86, .90), 1.4, .9), leaf("Shrub", (.84, .84, .80), 2.0, .9),
         blade("Feather Grass", (.105, .110, .085), (.340, .350, .285), (.680, .690, .600), (.86, .84, .75), 13., 3., .12)],
        wears(Rose=("Rose Crystal", True), Smoke=("Smoke Crystal", True), Milk=("Milk Crystal", True), Giant=("Rose Crystal", False), Silverleaf=("Silverleaf", True), Shrub=("Shrub", True), Boulder=("Crystal Rock", True), Cliff=("Crystal Rock", False), Crag=("Crystal Rock", False)),
        [sown("feather_grass", "Feather grass", 3, "Feather Grass", (1.10, 1.90), (.75, 1.35)), sown("splinter", "Splinter", 3, "Rose Crystal", (.9, 1.7), (.9, 1.8)), sown("pebbles", "Pebbles", 3, "Crystal Pebble", (.7, 1.4), (.7, 1.3))],
        {"Rose": ((.50, .24, .19), 1.7), "Smoke": ((.20, .14, .11), 1.6), "Milk": ((.58, .53, .48), 1.6), "Giant": ((.55, .29, .23), 3.6), "Silverleaf": ((.24, .25, .18), 2.0), "Shrub": ((.20, .13, .09), .8)} | stones((.12, .11, .11)))

def _petalford():
    return look(petalford, land("Spring meadow", 10, 15.2, .9, (.78, .84, .54), cover("Petal drift", .34), cover("May flowers", .44), cover("Loam", .42), cover("River shingle", .32), cover("Old flags", .26), cover("River bed", .30), cover("Limestone face", .18, .95, True)),
        land("Terrace turf", 9.5, 14.4, .38, (.76, .80, .56), cover("Fallen blossom", .34), cover("Moss", .38), cover("Loam", .42), cover("Limestone", .26, .9, True, "Limestone face", .45), cover("Old flags", .26), cover("River bed", .30), cover("Limestone face", .18, .95, True)),
        [rock("Blossom Rock", "Limestone face", "Limestone face", ("Terrace turf", "Moss"), ("Terrace turf", "Moss"), (.25, .70)), rock("Blossom Pebble", "Limestone face", "Limestone face", ("Terrace turf", "Moss"), ("Terrace turf", "Moss"), BARE, tint=(.74, .84, 1.08)), stone("Blossom Stone", "Old flags", "River shingle", "Moss", (.66, .64, .48)),
         leaf("Blossom", (1.08, 1.0, .86), 1.5, .9, .35, bark=(.205, .160, .150)), leaf("Beech", (.56, .56, .58), 1.4, .8), mat("Fir", "TWB/Citadel/Foliage", vectors=[V("_LeafTint", .95, .80, .95)], floats=[("_SnowShare", 0)], atlas=True), leaf("Shrub", (.72, .78, .68), 2.0, .9),
         blade("Meadow Grass", (.050, .082, .030), (.145, .235, .074), (.320, .430, .150), (.80, .74, .66)), blade("Reed", (.034, .062, .034), (.105, .160, .062), (.270, .285, .115), (.26, .15, .075), lean=.12), low("Fern", (.46, .46, .52))],
        wears(White_blossom=("Blossom", True), Rose_blossom=("Blossom", True), Beech=("Beech", True), Fir=("Fir", True), Shrub=("Shrub", True), Boulder=("Blossom Rock", True), Cliff=("Blossom Rock", False), Crag=("Blossom Rock", False)),
        [sown("meadow_grass", "Meadow grass", 3, "Meadow Grass", (.85, 1.45), (.60, 1.10)), sown("pebbles", "Pebbles", 3, "Blossom Pebble", (.7, 1.4), (.7, 1.2)), sown("reed", "Reed", 2, "Reed", (.8, 1.4), (.8, 1.4)), sown("fern", "Fern", 3, "Fern", (.7, 1.3), (.7, 1.3))],
        {"White blossom": ((.70, .62, .60), 2.6), "Rose blossom": ((.66, .36, .39), 2.4), "Beech": ((.115, .175, .055), 2.2), "Fir": ((.022, .048, .028), 1.9), "Shrub": ((.10, .14, .05), .8)} | stones((.29, .27, .23)),
        dict(deep=(.022, .066, .070), mid=(.052, .125, .112), pale=(.175, .235, .175), foam=(.56, .58, .52), foamy=1., clear=.46), .25, runs=True, clear=1.7)

LOOKS = {"sallowmere": _sallowmere(), "palecap": _palecap(), "redmarch": _redmarch(), "trine_hollow": _trine_hollow(), "petalford": _petalford()}
