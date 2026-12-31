"""lines.py: what is drawn on the Ledger by hand: page streams, star chart, figures, rivets, energy lines.
Widths are metres. A.ph is the phase of the glow: 0 where it leaves the crystal, 1 at the shins, so its pulse runs outward."""
import math, random
import numpy as np
from kit.paint import inset, smooth, TAU
import runes


def sign(A, layer, c, i, p, size, a=1.0): A.sign(layer, c, lambda x: runes.G(x, runes.GLYPHS[i]), p, size, a)


def leaf_poly(c, d):
    lo, hi = c["lo"], c["hi"]; return inset([tuple(p) for p in lo] + [tuple(p) for p in hi[::-1]], d)


def leaf_at(c, u, f):
    us = [p[0] for p in c["lo"]]; return (u, np.interp(u, us, [p[1] for p in c["lo"]]) * (1 - f) + np.interp(u, us, [p[1] for p in c["hi"]]) * f)


def draw(A, C):
    """Every drawn line of the Ledger. A: paint.Art, C: the charts by name."""
    charts = list(C.values()); g = lambda n: C[n]
    rnd = random.Random(11)
    # ---- pages: aether streams fan out of the gutter, with ledger entries between them
    for k in range(1, 5):
        for sd in ("front", "back"):
            c = g(f"page{k}.{sd}"); W = c["w"]; full = sd == "front" and k == 4; quiet = sd == "front" and k < 4
            A.line("light", c, leaf_poly(c, .040), .013, .55, True)
            n = 7 if full else 0 if quiet else 3
            for j in range(n):
                f0 = .5 + (j - (n - 1) / 2) * .075; f1 = (j + .62) / (n + .24); ph = rnd.uniform(0, TAU)
                end = W * (rnd.uniform(.58, .70) if j % 2 == 0 else rnd.uniform(.40, .52))
                pts = []
                for i in range(41):
                    t = i / 40; u = W * .06 + (end - W * .06) * t; s = smooth(0, .62, t); pts.append(leaf_at(c, u, f0 * (1 - s) + f1 * s + .010 * math.sin(ph + t * 9) * s))
                A.ph = (.06 + .015 * (4 - k), .30 + .30 * (end / W)); A.fade("neon", c, pts, .016 if j % 2 == 0 else .010, 1, 0); e = pts[-1]
            for j in range(7 if sd == "front" else 0):          # entries: rows of short strokes, like written figures
                f = (j + 1.0) / 8; u = W * rnd.uniform(.50, .56)
                while u < W * .88:
                    l = rnd.uniform(.018, .055); A.line("light", c, [leaf_at(c, u, f), leaf_at(c, min(u + l, W * .89), f)], .010, .42); u += l + .026
    # ---- covers
    c = g("cover.back"); A.line("light", c, leaf_poly(c, .062), .020, .62, True); A.line("dark", c, leaf_poly(c, .092), .014, .55, True); A.line("light", c, leaf_poly(c, .120), .008, .34, True)
    m = leaf_at(c, c["w"] * .52, .5); m = (m[0], .80 - .02)
    for r, a, w in ((.275, .30, .012), (.355, .22, .010)): A.dot("light", c, m, r, a, w)
    for i in range(24):
        t = TAU * i / 24; A.line("light", c, [(m[0] + math.cos(t) * .285, m[1] + math.sin(t) * .285), (m[0] + math.cos(t) * (.345 if i % 2 else .32), m[1] + math.sin(t) * (.345 if i % 2 else .32))], .011, .24)
    A.line("dark", c, [leaf_at(c, .085, .03), leaf_at(c, .085, .97)], .020, .6); st = []; tries = 0
    while len(st) < 15 and tries < 4000:
        tries += 1; u = rnd.uniform(.17, c["w"] - .17); f = rnd.uniform(.12, .88); q = leaf_at(c, u, f)
        if math.dist(q, m) > .40 and all(math.dist(q, z) > .16 for z in st): st.append(q)
    done = [st[0]]; left = st[1:]
    while left: d_, i_, j_ = min((math.dist(p_, q_), i_, j_) for i_, p_ in enumerate(done) for j_, q_ in enumerate(left)); (A.line("light", c, [done[i_], left[j_]], .007, .34) if d_ < .46 else None); done.append(left.pop(j_))
    for i, q in enumerate(st):
        r = .018 if i % 4 == 0 else .011; A.dot("light", c, q, r, .72)
        if i % 4 == 0: [A.line("light", c, [(q[0] + math.cos(t) * r * 1.5, q[1] + math.sin(t) * r * 1.5), (q[0] + math.cos(t) * r * 2.9, q[1] + math.sin(t) * r * 2.9)], .006, .55) for t in (0, TAU / 4, TAU / 2, TAU * .75)]
    c = g("cover.front"); A.line("light", c, leaf_poly(c, .055), .022, .75, True); A.ph = (.55, .62); A.line("neon", c, leaf_poly(c, .098), .012, .62, True)
    c = g("cover.rim"); [A.line("dark", c, [(0, v), (c["w"], v)], .012, .5) for v in (.05, .15)]
    for n in ("guardT.face", "guardB.face"):
        c = g(n); A.line("dark", c, inset(c["poly"], .066), .012, .55, True); A.line("light", c, inset(c["poly"], .078), .007, .45, True); ctr = np.mean(c["poly"], 0); sign(A, "dark", c, 5 if n[5] == "T" else 3, ctr, .105, .62)
        for q in inset(c["poly"], .052): A.rivet(c, tuple(np.array(q) + (ctr - q) * .13), .012, .8)
    c = g("clasp.face"); A.line("dark", c, inset(c["poly"], .034), .013, .6, True); A.dot("dark", c, (c["w"] * .72, c["h"] / 2), .028, .8); A.dot("light", c, (c["w"] * .72, c["h"] / 2 + .005), .016, .8)
    for k, t in enumerate(("I", "II", "III", "IIII"), 1):
        c = g(f"tab{k}.face"); A.text("dark", c, t, (.062, c["h"] / 2), .066 if k < 4 else .052, "Gelasio", True, .85, 0, (1, -1))
    c = g("medallion.side"); v = c["v"]
    for i in range(16): u = (i + .5) / 16 * c["w"]; A.line("dark", c, [(u, v[3] + .008), (u, v[4] - .012)], .016, .55)
    A.line("dark", c, [(0, v[2] + .006), (c["w"], v[2] + .006)], .010, .6); A.line("light", c, [(0, v[4]), (c["w"], v[4])], .010, .5)
    c = g("spine.side"); v = c["v"]
    for i in range(5):
        a = v[2] + (i - .5) * (v[3] - v[2] + .10) / 4 + .08; b = a + .16
        if b < v[3] and a > v[2]: A.line("light", c, [(.15, a - .012), (c["w"] - .15, a - .012), (c["w"] - .15, b + .012), (.15, b + .012)], .009, .5, True); sign(A, "light", c, (i * 5 + 1) % 11, (c["w"] / 2, (a + b) / 2), .115, .72)
    # ---- crystal: inner fractures
    c = g("crystal.side"); cols = c["cols"]
    for i in range(len(cols) - 1):
        if not c["wide"][i]: continue
        for _ in range(2): u = cols[i] + (cols[i + 1] - cols[i]) * rnd.uniform(.25, .75); a = rnd.uniform(.38, .85); ln = rnd.uniform(.10, .26); A.fade("light", c, [(u + (t - .5) * .035, a + t * ln) for t in np.linspace(0, 1, 7)], rnd.uniform(.004, .009), .0, .45)
    # ---- drum: odometer figures; their upright runs around the wheel
    c = g("wheel.side"); v = c["v"]; mid = (v[3] + v[4]) / 2
    for i, t in enumerate("0123456789✦⚙"):
        u = (i + .5) / 12 * c["w"]
        if t in "✦⚙": A.dot("dark", c, (u, mid), .020, .8, .010); A.dot("dark", c, (u, mid), .007, .9)
        else: A.text("dark", c, t, (u, mid), .092, "Gelasio", True, .92, math.pi / 2, (1, -1))
        A.line("dark", c, [(i / 12 * c["w"], v[3]), (i / 12 * c["w"], v[4])], .007, .45)
    for q in (3, 4): A.line("dark", c, [(0, v[q]), (c["w"], v[q])], .012, .6)
    # ---- cogs: painted cut-outs between spokes
    for n, k in (("kneegear.face", 5), ("drumgear.face", 7), ("elbowgear.face", 5), ("cog.face", 6), ("hingegear.face", 6)):
        c = g(n); r = c["r"]; o = (r, r); a = (c["rh"] + c["ri"]) / 2 + .004; h = min((c["ri"] - c["rh"]) * .34, a * math.sin(math.pi / k) * .74)
        for i in range(k): t = TAU * i / k; p = (r + a * math.cos(t), r + a * math.sin(t)); A.dot("light", c, (p[0], p[1]), h * 1.16, .35, .008); A.dot("dark", c, p, h, .92)
        A.dot("dark", c, o, c["ri"] * .985, .45, .009)
    # ---- legs: one channel from hip to shin, fading before the foot
    c = g("greave.side"); t = c["top"]; L = c["w"]; A.ph = (.34, .56); A.groove(c, [(u, t) for u in np.linspace(.05, L - .05, 9)], .036, a=1, a1=1)
    for u in np.arange(.14, L - .10, .125): A.ph = (.34 + .22 * u / L,) * 2; A.line("neon", c, [(u - .026, t - .042), (u, t), (u - .026, t + .042)], .011, .9)
    for q in (-1, 1): A.line("light", c, [(.05, t + q * .115), (L * .55, t + q * .135), (L - .05, t + q * .105)], .010, .42)
    for u in (.10, L - .10):
        for q in (-1, 1): A.rivet(c, (u, t + q * .078), .013, .7)
    c = g("femur.side"); t = c["top"]; L = c["w"]
    for q in (-1, 1):
        for u in (.24, .80): A.dot("dark", c, (L * u, t + q * .22), .020, .75); A.dot("light", c, (L * u - .004, t + q * .22 - .004), .012, .75)
    for u in (.13, .19, .88): A.line("dark", c, [(L * u, 0), (L * u, c["h"])], .015, .62); A.line("light", c, [(L * u + .014, 0), (L * u + .014, c["h"])], .009, .5)
    c = g("tibia.side"); t = c["top"]; L = c["w"]; A.ph = (.62, .98); A.groove(c, [(u, t) for u in np.linspace(.08, L * .74, 18)], .032, a=1, a1=.05)
    for u in (.045, .46, .86, .91): A.line("dark", c, [(L * u, 0), (L * u, c["h"])], .015, .62); A.line("light", c, [(L * u + .014, 0), (L * u + .014, c["h"])], .009, .5)
    for q in (-1, 1): A.dot("dark", c, (L * .25, t + q * .19), .020, .75); A.dot("light", c, (L * .25 - .004, t + q * .19 - .004), .012, .75)
    # feet stay dark, but a brass cuff and spine keep them visible on dark rock
    c = g("talon.side"); t = c["top"]; L = c["w"]; A.line("light", c, [(L * .075, 0), (L * .075, c["h"])], .060, .62); A.line("dark", c, [(L * .125, 0), (L * .125, c["h"])], .010, .8); A.fade("light", c, [(L * u, t) for u in np.linspace(.13, .84, 14)], .046, .74, .10)
    # ---- hub, waist, turntable
    c = g("hub.side"); v = c["v"]; m = (v[6] + v[7]) / 2; w = c["w"]
    for q in (.27, .73): A.line("dark", c, [(w * q, m - .032), (w * q, m + .032)], .052, .85); A.ph = (.24, .26); A.line("neon", c, [(w * q, m - .028), (w * q, m + .028)], .024, .9)
    for q in (.0, .5, 1): A.dot("light", c, (w * q, m), .012, .5)
    for z in (v[6], v[7], v[5]): A.line("dark", c, [(0, z), (w, z)], .010, .5)
    for n in ("kneeaxle.cap0", "kneeaxle.cap-1"):
        c = g(n); r = c["w"] / 2; A.ph = (.58, .60); A.dot("dark", c, (r, r), r * .66, .7, r * .26); A.dot("neon", c, (r, r), r * .66, .95, r * .13)
    c = g("hub.side"); v = c["v"]; w = c["w"]
    c = g("waist.side"); v = c["v"]; w = c["w"]; A.line("dark", c, [(0, v[2] + .05), (w, v[2] + .05)], .030, .6); A.ph = (.15, .15); A.line("neon", c, [(0, v[2] + .05), (w, v[2] + .05)], .013, .95)
    for z in (v[1] - .006, v[4], v[5]): A.line("light", c, [(0, z), (w, z)], .010, .4)
    c = g("turntable.side"); w = c["w"]; [A.dot("dark", c, ((i + .5) / 4 * w, (c["v"][1] + c["v"][2]) / 2), .012, .7) for i in range(4)]
    # ---- arms
    c = g("forearm.side"); t = c["top"]; L = c["w"]; A.ph = (.40, .54); A.groove(c, [(u, t) for u in np.linspace(L * .47, L * .60, 5)], .030, a=1, a1=1); A.groove(c, [(u, t) for u in np.linspace(.05, L * .19, 4)], .030, a=1, a1=1); [A.line("dark", c, [(L * z, 0), (L * z, c["h"])], .012, .55) for z in (.055, .095)]; [A.line("light", c, [(L * z + .012, 0), (L * z + .012, c["h"])], .008, .5) for z in (.055, .095)]; [A.rivet(c, (L * .80, t + q * w_), .013, .75) for q in (-1, 1) for w_ in (.24, .42, .58)]
    A.ph = (.54, .62)
    for q in (-1, 1): A.groove(c, [(L * .60, t), (L * .67, t + q * .06), (L * .84, t + q * .075)], .019, a=1, a1=1); A.dot("dark", c, (L * .24, t + q * .22), .022, .75); A.dot("light", c, (L * .24 - .004, t + q * .22 - .004), .013, .75)
    A.line("dark", c, [(L * .885, 0), (L * .885, c["h"])], .034, .7); A.ph = (.64, .64); A.line("neon", c, [(L * .885, 0), (L * .885, c["h"])], .016, 1)
    for u in (.835, .94): A.line("light", c, [(L * u, 0), (L * u, c["h"])], .012, .55)
    c = g("pauldron.side"); v = c["v"]; w = c["w"]; A.line("dark", c, [(0, v[4]), (w, v[4])], .018, .6); A.ph = (.22, .22); A.line("neon", c, [(0, v[4] + .001), (w, v[4] + .001)], .008, .85)
    for i in range(8): A.line("dark", c, [((i + .5) / 8 * w, v[5] - .01), ((i + .5) / 8 * w, v[6] - .02)], .009, .32)
    for i in range(8): u0 = i / 8 * w; A.line("light", c, [(u0 + w / 8 * z, v[3] + .012 + .030 * math.sin(math.pi * z)) for z in np.linspace(0, 1, 9)], .007, .42); A.rivet(c, (u0 + w / 16, (v[1] + v[2]) / 2), .010, .7)
    c = g("card.face"); w, h = c["w"], c["h"]; A.line("dark", c, [(.012, .010), (w - .012, .010), (w - .012, h - .010), (.012, h - .010)], .005, .5, True); pat = "101101011010110100101011"
    for k_ in range(24): p_ = (.030 + (k_ % 8) * (w - .060) / 7, .024 + (k_ // 8) * (h - .048) / 2); A.dot("dark", c, p_, .0085, .95); A.ph = (.10, .10); (A.dot("neon", c, p_, .0062, .95) if pat[k_] == "1" else None)
    c = g("gauge.side"); v = c["v"]; w = c["w"]; A.line("dark", c, [(0, v[3]), (w, v[3])], .010, .8); [A.line("dark", c, [(w * i / 20, v[3] + .012), (w * i / 20, v[3] + (.030 if i % 5 == 0 else .021))], .007 if i % 5 == 0 else .004, .85) for i in range(3, 18)]; A.ph = (.42, .42); A.line("neon", c, [(w * .64, v[3] + .020), (w * .64, v[4] - .012)], .016, 1)
    c = g("lens.side"); v = c["v"]; w = c["w"]; A.line("dark", c, [(0, v[3]), (w, v[3])], .014, .8); A.ph = (.44, .44); A.line("neon", c, [(0, (v[4] + v[5]) / 2 - .006), (w, (v[4] + v[5]) / 2 - .006)], .052, 1)
    for n, k_ in (("cogb.face", 4), ("cogc.face", 3)): c = g(n); r = c["r"]; A.dot("dark", c, (r, r), c["ri"] * .94, .5, .008)
    c = g("jacksleeve.side"); [A.line("dark", c, [(0, z), (c["w"], z)], .008, .5) for z in (.04, c["h"] - .05)]
    for n in ("fing0b.side", "fing1b.side", "thumbb.side"): c = g(n); A.ph = (.76, .76); A.line("neon", c, [(c["w"] * .715, 0), (c["w"] * .715, c["h"])], .016, .95)
    c = g("cup.side"); v = c["v"]; A.line("dark", c, [(0, v[2] - .03), (c["w"], v[2] - .03)], .018, .6); A.ph = (.02, .02); A.line("neon", c, [(0, v[2] - .03), (c["w"], v[2] - .03)], .009, .95)
    c = g("rib.side"); A.line("dark", c, [(0, c["h"] * .30), (c["w"], c["h"] * .30)], .010, .5); A.line("dark", c, [(0, c["h"] * .70), (c["w"], c["h"] * .70)], .010, .5)
    c = g("ribbon.side"); w, h = c["w"], c["h"]
    for q in (-1, 1): A.line("light", c, [(0, h / 2 + q * .128), (w * .55, h / 2 + q * .144), (w - .06, h / 2 + q * .163)], .017, .70); A.line("light", c, [(0, h / 2 + q * .098), (w * .55, h / 2 + q * .110), (w - .10, h / 2 + q * .125)], .006, .45)
    p = (w * .80, h / 2); A.dot("light", c, p, .062, .75, .013); A.dot("light", c, p, .020, .8)
    for i in range(10): t = TAU * i / 10; A.line("light", c, [(p[0] + math.cos(t) * .066, p[1] + math.sin(t) * .066), (p[0] + math.cos(t) * .086, p[1] + math.sin(t) * .086)], .017, .75)
    for c in charts:
        if c["mat"] in ("brass", "gold", "steel") and c["w"] * c["h"] > .08 and c.get("kind") in ("loft", "lathe", "plate"):
            for _ in range(int(c["w"] * c["h"] * 26)): u, q, t, l = rnd.uniform(.05, .95) * c["w"], rnd.uniform(.05, .95) * c["h"], rnd.uniform(0, TAU), rnd.uniform(.02, .07); A.line("light" if rnd.random() < .6 else "dark", c, [(u, q), (u + math.cos(t) * l, q + math.sin(t) * l)], .004, .24)
