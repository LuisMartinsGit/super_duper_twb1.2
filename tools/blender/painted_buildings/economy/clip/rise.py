"""How each economic building goes up. Alanthor builds with clockwork: dressed stone is laid course after course, red columns push up like pistons with their rings riding on them, beams glide in and are riveted (sparks), roofs are
tiled from the eave up, wheels are screwed on turning, glass fills, cloth is let down last; when the work is done the light comes on. No crane and no scaffold: these are small.
Table per building: group -> (begin, end) of its share of the work."""
import math, pickle, time, numpy as np
from env9 import load, Q
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
import show8
from export8 import seen_ever
L = Q.L
TIMES = dict(
    guild={"Garden kerb": (.01, .13), "Main foot": (.03, .08), "House columns": (.06, .30), "End columns": (.09, .31), "Back garden wall": (.12, .36), "Right garden wall": (.15, .39), "Water main": (.17, .34), "Garden lantern": (.22, .30), "House beams": (.30, .36), "House floor": (.34, .43), "Back garden roof": (.38, .52), "Right garden roof": (.41, .55),
        "Surveyors' room": (.43, .58), "Guild shield": (.58, .61), "Room roof": (.56, .70), "Glass house": (.68, .77), "Water mains": (.80, .87), "Gable roof": (.70, .84) if L == 1 else (.76, .87), "Guild clockwork": (.86, .90), "Roof tip": (.88, .92), "Sun seat": (.76, .81), "Mirrors": (.81, .88), "Aether sun": (.87, .90), "Sun rings": (.89, .92), "Sun mast": (.91, .94), "Water pipes": (.55, .66), "Sprinklers": (.84, .93), "Survey glass": (.90, .94), "Flag": (.90, .97)},
    mine={"Corner stones": (.01, .09), "Machine bed": (.03, .13), "Shaft mouth": (.02, .08), "Rig columns": (.09, .30), "Rig beams": (.27, .47), "Spider beams": (.45, .51), "Corner decks": (.46, .54), "Drill": (.51, .59), "Bull gear": (.57, .65), "Drill engine": (.62, .75), "Engine roof": (.73, .86), "Roof lantern": (.85, .91), "Crown": (.75, .92), "Hoist": (.68, .80), "Hoist bucket": (.80, .86), "Smelter deck": (.50, .56), "Smelter": (.56, .72), "Stamp": (.60, .75), "Burning lenses": (.84, .92), "Beam lamps": (.88, .93), "Raw ore": (.87, .93), "Iron": (.89, .96), "Flag": (.90, .97)},
    veilmine={"Corner stones": (.01, .09), "Machine bed": (.03, .13), "Ring columns": (.07, .30), "House posts": (.10, .31), "Column heads": (.27, .38), "Ring bed": (.34, .46), "Great ring": (.44, .56), "House floor": (.38, .47), "Corner decks": (.45, .52), "Drive room": (.46, .60), "House roof": (.59, .73), "Skirt roof": (.58, .69), "Drive engine": (.67, .77), "Engine roof": (.75, .85), "Aether jars": (.84, .92), "Hook": (.62, .76), "Claw": (.80, .90), "Engine main": (.72, .82), "Crown ring": (.76, .86), "Crown crystal": (.84, .93), "Near lamp": (.86, .92), "Cut veilstone": (.87, .94), "Flag": (.90, .97)},
    farm={"Terrace": (.01, .15), "Basin": (.11, .18), "Sluices": (.15, .28), "Mill foot": (.12, .24), "Mill posts": (.16, .34), "Mill wall": (.24, .54), "Mill door": (.40, .48), "Skirt roof": (.42, .57), "Mill cap": (.54, .73), "Shaft hood": (.67, .75), "Mill shaft": (.74, .78), "Sails": (.77, .90), "Cap top": (.73, .78), "Terrace corn": (.20, .64), "Harvest": (.80, .93), "Water screw": (.60, .73), "Header tank": (.56, .71), "Mill gears": (.75, .82), "Sun lens": (.85, .91), "Sun rays": (.90, .94), "Door lantern": (.90, .93), "Flag": (.90, .97)},
    market={"Court": (.01, .17), "Hall walls": (.08, .36), "Hall columns": (.10, .34), "Court piers": (.20, .34), "Front beam": (.33, .40), "Bands": (.37, .44), "Eaves": (.39, .50), "Money chamber": (.41, .54), "Hall roof": (.46, .66), "Price clocks": (.63, .74), "Balance tower": (.61, .74), "Balance beam": (.74, .80), "Pan of supplies": (.80, .88), "Pan of iron": (.81, .89), "Veilstone": (.80, .85), "Stall left": (.48, .76), "Stall right": (.53, .80), "Goods left": (.82, .92), "Goods right": (.84, .94), "Hall lanterns": (.88, .93), "Flags": (.89, .97)})[Q.KIND]
STONE = ("wstone", "ashlar", "stone2", "dstone", "cream", "mega", "ore", "rust"); GLOWS = ("aether", "aetherl", "aetherm", "aetherc", "warm", "forge"); METAL = ("dkiron", "steel", "bright", "gold", "brass", "copper", "red", "redd", "pig")
def plan(D):
    s = site8.Site(Q.FID); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; kk = .62 + .38*Q.K; long_ = d3.max(1); T0 = np.full(n, .5)
    nm = np.array([Q.raw(x) for x in s.nm]); no = np.array([Q.num(x) for x in s.nm]); gp = np.array([Q.grp(g) for g in s.gp]); mvr = np.array([int(g.split("@")[1]) if "@" in g else -1 for g in s.gp]); mt = s.mt; isn = lambda *k: np.isin(nm, k); has = lambda *k: np.any([np.char.find(nm, q) >= 0 for q in k], 0)
    left = [g for g in dict.fromkeys(gp) if g not in TIMES and g != "Underground base"]
    if left: raise SystemExit(f"groups without a time: {left}")
    for g, (a, b) in TIMES.items():
        m = gp == g
        if m.any(): z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .12); T0[m] = a + (b-a-.03)*np.clip(.74*z + .26*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    s.lay(np.ones(n, bool), T0, .022, up=.42*kk, side=.08)
    stone = np.isin(mt, STONE); s.lay(stone, T0[stone], .024, up=.50*kk, side=.05)
    # beams, pipes and plates glide up from the ground to their place, and are riveted there
    beam = np.isin(mt, METAL) & (long_ > .85) & ~has("post", "tooth", "rack", "rib", "hip", "eave", "rim") & (hi[:, 2] > .9); q = c[beam]; o = q[:, :2]/np.maximum(np.hypot(q[:, 0], q[:, 1]), .3)[:, None]; t.put(beam, t0=T0[beam], d=.034, D=np.concatenate([o*.35*kk, -(q[:, 2:]-.4)*.55], 1), W=np.stack([o[:, 1]*.30, -o[:, 0]*.30, .30*(rnd[beam]-.5)], 1), ease=GLIDE, fade=.18, arc=.22*kk)
    # red columns push up like pistons, their rings ride along
    for i in np.where(isn("lacquer post") & (long_ > .7))[0]:
        a, b = TIMES[gp[i]]; f = .30*rnd[i]; a = a + (b-a)*f*.5; e = b - (b-a)*.16*(1-f); z0, z1 = lo[i, 2], hi[i, 2]; s.grow([i], a, e-a, (c[i, 0], c[i, 1], z0), EVEN, (1, 1, .03)); m = (gp == gp[i]) & isn("post ring", "post band", "post cap", "column head", "column tip", "column lamp") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10); t.put(m, t0=a + (e-a)*np.clip((c[m, 2]-z0)/(z1-z0), 0, 1.02), d=.012, D=np.array([0, 0, .10]), W=0, ease=FALL, fade=.4, arc=0); m = (gp == gp[i]) & isn("post foot") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10); t.t0[m] = np.minimum(t.t0[m], a-.010)
    for i in np.where(isn("piston cylinder", "piston rod"))[0]: a, b = TIMES[gp[i]]; s.grow([i], a + (b-a)*(.10 if nm[i] == "piston cylinder" else .52), (b-a)*.38, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .03))
    # roofs: rows of tiles from the eave up; ribs, racks and coloured fields after them
    for g in dict.fromkeys(gp[isn("tile roof", "hood roof")]):
        a, b = TIMES[g]; m = gp == g; z0, z1 = lo[m, 2].min(), hi[m, 2].max(); f = np.clip((c[:, 2]-z0)/max(z1-z0, .1), 0, 1); tl = m & isn("tile roof", "hood roof"); s.lay(tl, a + (b-a-.05)*(.10 + .62*f[tl]) + .010*rnd[tl], .018, up=.36*kk); q = m & has("rib", "hip", "eave", "rim", "ridge", "line", "shoe", "cap", "field"); s.lay(q, a + (b-a-.04)*(.30 + .66*f[q]) + .010*rnd[q], .016, up=.30*kk); q = m & isn("roof plate", "storey sill", "gable foot"); s.lay(q, a, .022, up=.30*kk)
    # glass and water fill from below; corn grows
    m = np.isin(mt, ("aetherl", "pool")) & (d3[:, 2] > .16); [s.grow([i], T0[i], .050, (c[i, 0], c[i, 1], lo[i, 2]), GROW, (1, 1, .02)) for i in np.where(m)[0]]; m = np.isin(mt, ("pool",)) & (d3[:, 2] <= .16); s.lay(m, TIMES[gp[m][0]][1]-.02 if m.any() else 0., .03, up=.0); t.put(m, fade=.9, D=0)
    m = np.isin(mt, ("ear", "hay")) & (gp == "Terrace corn")
    if m.any(): a, b = TIMES["Terrace corn"]; k = a + (b-a-.10)*(.15 + .85*(.6*a01[m] + .4*rnd[m])); g = np.where(m)[0]; cell = {}; [cell.setdefault((round(c[i, 0]*9), round(c[i, 1]*9)), len(cell)) for i in g]; w = R.random(len(cell)+1); tt = np.array([a + (b-a-.10)*(.10 + .88*w[cell[(round(c[i, 0]*9), round(c[i, 1]*9))]]) for i in g]); foot = np.array([[c[i, 0], c[i, 1], Q_SOIL] for i in g]); t.put(g, t0=tt, d=.090, c=foot, D=0, W=0, g=np.array([.25, .25, .02]), ease=GROW, fade=0, arc=0)
    # things that belong together arrive together
    def unit(m, t0, d=.034, D=(0, 0, .6), W=(0, 0, 0), **k): np.any(m) and s.unit(m, t0, d, tuple(np.array(D)*kk), W, **{**dict(ease=FALL, fade=.35, arc=0), **k})
    lab = np.array([(lambda w: w if w and not w.startswith("ropes") else "")(Q.whole(g, x, type("P", (), dict(x=p[0], y=p[1], z=p[2])))) for g, x, p in zip(s.gp, s.nm, c)])
    for k in dict.fromkeys(lab[lab != ""]):
        m = lab == k; g = gp[m][0]; a, b = TIMES[g]; r = float(R.random()); mid = c[m].mean(0); o = mid[:2]/max(np.hypot(*mid[:2]), .3)
        if k.startswith(("cloth", "pole", "awning", "shield", "sail hub", "drill", "clock", "sun", "main")): continue
        unit(m, a + (b-a-.04)*r, W=(.22*(r-.5), .18*(r-.5), .5*(r-.5)))
    m = gp == "Guild shield"; unit(m, TIMES.get("Guild shield", (0, 0))[0], .03, (-.55, -.55, .10), (0, 0, 0), ease=SLAM, fade=.2)
    m = gp == "Drill"; unit(m, TIMES.get("Drill", (0, 0))[0], .075, (0, 0, 2.4), (0, 0, -9.0), ease=GLIDE, fade=.10)                                              # screwed down through the rock
    for k in (0, 1): m = (gp == "Water mains") & ((c[:, 1] > c[:, 0]) == bool(k)); unit(m, TIMES.get("Water mains", (0, 0))[0] + .025*k, .045, (-.5*k, -.5*(1-k), 1.0), (.25, -.25, 0), ease=GLIDE, fade=.15)
    for g in ("Aether sun", "Sun lens", "Veilstone"): m = gp == g; unit(m, TIMES.get(g, (0, 0))[0], .045, (0, 0, -.45), (0, 0, 2.2), ease=GROW, fade=.45)
    for g in ("Sun mast", "Sun rays"): m = gp == g; s.lay(m, TIMES.get(g, (0, 0))[0] + .02*rnd[m], .016, up=.22)
    for i in range(6): m = lab == f"petal {i}"; unit(m, TIMES.get("Mirrors", (0, 0))[0] + .009*i, .030, (0, 0, .15), (0, 0, 0), ease=GROW, fade=.3); np.any(m) and t.put(m, W=np.cross([0, 0, 1], np.append(c[m].mean(0)[:2]-(.88, .88), 0)/max(1e-6, np.hypot(*(c[m].mean(0)[:2]-(.88, .88)))))*-1.2, c=np.append(c[m].mean(0)[:2]*.55 + .45*.88, lo[m, 2].min()))
    for k in ("l", "r"): m = lab == "clock " + k; unit(m, TIMES.get("Price clocks", (0, 0))[0] + (.0 if k == "l" else .045), .040, (0, -1.0, .5), (0, 0, 0), ease=GLIDE, fade=.2)
    # wheels are put on turning
    for k in dict.fromkeys(mvr[mvr >= 0]):
        m = (mvr == k); g = gp[m][0]; e = D["movers"][k]
        if g in ("Drill", "Sails", "Sprinklers", "Survey glass", "Hoist bucket", "Price clocks", "Pan of supplies", "Pan of iron"): continue
        a, b = TIMES[g]; ax = np.array(e["axis"]); out_ = ax if abs(ax[2]) < .5 else np.array([0, 0, 1.]); unit(m, b-.045, .040, tuple(out_*.75), tuple(ax*2.4), pivot=e["pivot"] if e["kind"] == "spin" else None, ease=GLIDE, fade=.2)
    # the mill's wheel: hub, spars outwards, stays, then the cloth is let out along them
    if (gp == "Sails").any():
        a, b = TIMES["Sails"]; e = D["movers"][0]; o = np.array(e["pivot"]); m = (gp == "Sails"); hub = m & isn("sail hub"); unit(hub, a, .03, (-.5, -.5, 0), tuple(np.array(e["axis"])*2.), ease=GLIDE, fade=.2); j = np.where(m & isn("sail spar"))[0]
        for q, i in enumerate(sorted(j, key=lambda i: math.atan2(c[i, 2]-o[2], (c[i, 0]-o[0])*.7071 - (c[i, 1]-o[1])*.7071))): s.unit(np.arange(n) == i, a + .025 + .006*q, .022, D=tuple((o-c[i])*.0), W=(0, 0, 0), pivot=tuple(o), ease=GROW, fade=.6, arc=0, g=np.array([.05, .05, .05])); k = m & isn("spar tip") & (np.linalg.norm(c-(o + (c[i]-o)*1.86), axis=1) < .30); t.put(k, t0=a + .045 + .006*q, d=.012)
        k = m & isn("sail stay", "wind jar"); t.put(k, t0=a + .080 + .010*rnd[k], d=.012, D=0, W=0, fade=.9, arc=0); k = np.where(m & isn("mill sail"))[0]; [s.unit(np.arange(n) == i, b-.035 + .008*q, .034, pivot=tuple(o), ease=GROW, fade=0, arc=0, g=np.array([.04, .04, .04])) for q, i in enumerate(k)]
    # cloth last: poles are set upright, flags drop from their upper edge, awnings are let out
    for w in dict.fromkeys(lab[np.char.startswith(lab, "pole")]):
        m = lab == w; a, b = TIMES[gp[m][0]]; r = .012*(sum(map(ord, w)) % 3); unit(m, a+r, .035, (0, 0, 0), (0, 0, 0), ease=SLAM, fade=.25); foot = c[m][lo[m, 2].argmin()].copy(); foot[2] = lo[m, 2].min(); t.put(m, c=foot, W=np.array([1.15, 1.15, 0])*.7071*(-1 if foot[0]+foot[1] > 0 else 1)*np.array([1, -1, 0])); q = np.where(isn("banner"))[0]; q = [i for i in q if np.hypot(*(c[i, :2]-foot[:2])) < .75]; len(q) and s.unroll(np.isin(np.arange(n), q), a+r+.036, .030)
    for k in ("l", "r"): m = lab == "awning " + k; g = gp[m][0] if m.any() else None; m.any() and unit(m, TIMES[g][1]-.05, .045, pivot=(float(c[m, 0].mean()), float(hi[m, 1].max()), float(hi[m, 2].max())), D=(0, 0, 0), ease=GROW, fade=0); m.any() and t.put(m, g=np.array([1., .05, .05]))
    m = np.char.startswith(nm, "water drop") | np.char.startswith(nm, "light drop"); s.lay(m, .955, .012, up=.0); t.put(m, fade=.95, D=0)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0, g=1.); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .975-t.d)); s.shine = np.isin(mt, GLOWS); s.delay = np.where(s.shine, .10 + .10*np.linalg.norm(c[:, :2]-np.array([0, 0]), axis=1) + .05*c[:, 2], 0.)
    heavy = np.where(stone & (t.t0 > .01) & (np.prod(np.maximum(d3, .05), 1) > .010) | beam & (long_ > 1.2))[0]; len(heavy) and s.landing(heavy, max(14, round(80*Q.AREA**.6)), .30*kk + .06, .42)
    iron = np.where(beam & (t.t0 > .1))[0]; len(iron) and s.strike(iron, min(16, len(iron)))
    print("   ", n, "pieces,", int(beam.sum()), "beams, last piece at", round(float((t.t0+t.d).max()), 3), "seconds", s.T_, "dust", len(s.dust), "sparks", len(s.sparks), flush=True); return s
Q_SOIL = .46
def run(Q, D, OUT):
    t0 = time.time(); s = plan(D); real = s.pieces; s.pieces = [("wstone", p[1], p[2], p[3], p[4]) for p in real]; sh = show8.Show8(s, quick=False); vis = seen_ever(sh); s.pieces = real; t = s.tab
    pickle.dump(dict(T=sh.RT, N=sh.RN, U=np.array(sh.UV, float), P=np.array(sh.P), a0=sh.AO0, a1=sh.AO1, vis=vis, pm=np.array(sh.pm), pieces=[tuple(p[:5]) for p in real], tab={k: getattr(t, k) for k in t.COLS}, shine=s.shine, delay=np.broadcast_to(s.delay, t.n), dust=s.dust, sparks=s.sparks, T_=s.T_, g0=sh.G[show8.SNAPS[0]], g1=sh.G[show8.SNAPS[-1]], shade=__import__("fall6").SHADE["ag"], coat=list(show8.COAT["ag"])), open(OUT + Q.B + "_rise.pkl", "wb")); print(Q.B, "goes up:", sh.n, "triangles,", int(vis.sum()), "ever seen", round(time.time()-t0, 1), "s", flush=True)
