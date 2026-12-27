"""How the sects' halls go up, and how a ward comes (it is a spell: two seconds and a half). Stone is laid course after course, red columns push up like pistons, roofs are tiled from the
eave up, as Alanthor builds (../economy/clip/rise.py). The sculpture is the sect's own: pages are laid one on the other and turned; blades grow from their foot; a broken crystal comes
together again out of the air; slabs swing shut round their charge; cubes come out of cubes. Its light comes on last.
Table: group -> (begin, end) of its share of the work."""
import math, pickle, time, numpy as np
from env9 import load, Q
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
import show8
from export8 import seen_ever
VAULT = {"Court": (.01, .14), "Vault walls": (.07, .34), "Portal": (.16, .34), "Vault columns": (.10, .33), "Vault eaves": (.33, .42), "Vault bands": (.34, .42), "Vault roof": (.39, .57), "Door": (.40, .48), "Drum": (.50, .60), "Banners": (.90, .97), "Lanterns": (.88, .94), "Flags": (.90, .97), "Steles": (.62, .86)}
WARD = {"Ward slab": (.01, .30), "Plinth": (.14, .46)}
TIMES = dict(
    reliquary={**VAULT, "Turntable": (.59, .63), **{"Page %d" % (i+1): (.62 + .030*i, .67 + .030*i) for i in range(9)}, "Newest page": (.90, .95)},
    treasury={**VAULT, "Strongroom door": (.42, .54), "Cube seat": (.58, .66), "Cubes": (.64, .92), "Free cube": (.92, .96), "Young cubes": (.70, .90)},
    stonehold={"Court": (.01, .13), "Blockhouse": (.06, .40), "Corner stones": (.34, .56), "Portal": (.22, .40), "Gate": (.42, .50), "Bands": (.42, .50), "Shields": (.86, .92), "Drum": (.52, .60), "Roof": (.44, .58), "Charge": (.60, .72), "Slab 1": (.70, .84), "Slab 2": (.64, .78), "Slab 3": (.68, .82), "Slab 4": (.66, .80), "Pistons": (.58, .68), "Clamp": (.82, .93), "Lanterns": (.88, .94)},
    mendinghall={"Court": (.01, .12), "Podium": (.05, .22), "Ring of light": (.20, .28), "Hall columns": (.14, .32), "Hall beam": (.30, .38), "Hall walls": (.22, .42), "Hall roof": (.38, .56), "Beds": (.56, .66), **{"Blade %d" % (i+1): (.44 + .035*i, .62 + .062*i) for i in range(6)}, "Mended crystal": (.74, .93), "Drifting shards": (.86, .95), "Lanterns": (.88, .94), "Flags": (.90, .97)},
    wardcleanse={**WARD, "Bowl": (.44, .54), "Points": (.50, .74), "Spindle": (.68, .94)}, wardheal={**WARD, "Blades": (.44, .84), "Mended crystal": (.66, .95)}, wardlookout={**WARD, "Plates": (.44, .82), "Lens": (.80, .95)},
    wardbounty={**WARD, "Seat": (.44, .52), "Cubes": (.50, .88), "Free cube": (.86, .96)}, wardrepair={**WARD, "Charge": (.44, .58), "Slabs": (.56, .82), "Clamp": (.80, .94)},
    warddrum={**WARD, "Yoke": (.42, .60), "Drum of war": (.58, .82), "Hammers": (.80, .95)}, wardember={**WARD, "Claws": (.42, .64), "Embers": (.56, .95)},
    wardrust={**WARD, "Arch": (.42, .74), "White seam": (.74, .84), "Jack": (.82, .95)}, wardgrudge={**WARD, "Pylons": (.42, .64), "Chains": (.62, .78), "Hanging crystal": (.76, .95)})[Q.KIND]
STONE = ("wstone", "ashlar", "stone2", "dstone", "cream", "marble", "marbled"); METAL = ("dkiron", "steel", "bright", "gold", "red", "redd")
def plan(D):
    s = site8.Site(Q.FID); s.T_ = Q.SECONDS; t, lo, hi, c = s.tab, s.lo, s.hi, s.c; n = len(c); R = np.random.default_rng(5); rnd = R.random(n); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; small = Q.SMALL; kk = .34 if small else .62 + .38*Q.K; long_ = d3.max(1); T0 = np.full(n, .5)
    nm = np.array([Q.raw(x) for x in s.nm]); gp = np.array([Q.grp(g) for g in s.gp]); mvr = np.array([int(g.split("@")[1]) if "@" in g else -1 for g in s.gp]); mt = s.mt; isn = lambda *k: np.isin(nm, k); has = lambda *k: np.any([np.char.find(nm, q) >= 0 for q in k], 0); dur = lambda q: q*(3.4 if small else 1.)
    left = [g for g in dict.fromkeys(gp) if g not in TIMES and g != "Underground base"]
    if left: raise SystemExit(f"groups without a time: {left}")
    for g, (a, b) in TIMES.items():
        m = gp == g
        if m.any(): z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .12); T0[m] = a + (b-a-dur(.03))*np.clip(.74*z + .26*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    T0 = np.maximum(T0, .01); s.lay(np.ones(n, bool), T0, dur(.022), up=.42*kk, side=.08); stone = np.isin(mt, STONE); s.lay(stone, T0[stone], dur(.024), up=.50*kk, side=.05)
    beam = np.isin(mt, METAL) & (long_ > .85) & ~has("post", "tooth", "rack", "rib", "hip", "eave", "rim", "clamp", "piston", "strong", "door") & (hi[:, 2] > .9) & ~small; q = c[beam]; o = q[:, :2]/np.maximum(np.hypot(q[:, 0], q[:, 1]), .3)[:, None]; t.put(beam, t0=T0[beam], d=.034, D=np.concatenate([o*.35*kk, -(q[:, 2:]-.4)*.55], 1), W=np.stack([o[:, 1]*.30, -o[:, 0]*.30, .30*(rnd[beam]-.5)], 1), ease=GLIDE, fade=.18, arc=.22*kk)
    for i in np.where(isn("lacquer post") & (long_ > .7))[0]:
        a, b = TIMES[gp[i]]; f = .30*rnd[i]; a = a + (b-a)*f*.5; e = b - (b-a)*.16*(1-f); z0, z1 = lo[i, 2], hi[i, 2]; s.grow([i], a, e-a, (c[i, 0], c[i, 1], z0), EVEN, (1, 1, .03)); m = (gp == gp[i]) & isn("post ring", "post band", "post cap") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10); t.put(m, t0=a + (e-a)*np.clip((c[m, 2]-z0)/(z1-z0), 0, 1.02), d=.012, D=np.array([0, 0, .10]), W=0, ease=FALL, fade=.4, arc=0); m = (gp == gp[i]) & isn("post foot") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .10); t.t0[m] = np.minimum(t.t0[m], a-.010)
    for i in np.where(isn("piston cylinder", "piston rod"))[0]: a, b = TIMES[gp[i]]; s.grow([i], a + (b-a)*(.10 if nm[i] == "piston cylinder" else .52), (b-a)*.38, (c[i, 0], c[i, 1], lo[i, 2]), EVEN, (1, 1, .03))
    for g in dict.fromkeys(gp[isn("tile roof")]):
        a, b = TIMES[g]; m = gp == g; z0, z1 = lo[m, 2].min(), hi[m, 2].max(); f = np.clip((c[:, 2]-z0)/max(z1-z0, .1), 0, 1); tl = m & isn("tile roof"); s.lay(tl, a + (b-a-.05)*(.10 + .30*f[tl] + .45*a01[tl]) + .010*rnd[tl], .018, up=.36*kk); q = m & has("rib", "hip", "eave", "rim", "ridge", "line", "shoe", "cap", "roof ring"); s.lay(q, a + (b-a-.04)*(.36 + .60*np.maximum(f[q], a01[q]*.9)) + .010*rnd[q], .016, up=.30*kk); q = m & isn("roof plate", "roof throat"); s.lay(q, a, .022, up=.30*kk)
    def unit(m, t0, d=.034, D=(0, 0, .6), W=(0, 0, 0), **k): np.any(m) and s.unit(m, t0, dur(d) if not k.pop("same", 0) else d, tuple(np.array(D, float)*kk), W, **{**dict(ease=FALL, fade=.35, arc=0), **k})
    lab = np.array([Q.whole(g, x, type("P", (), dict(x=p[0], y=p[1], z=p[2]))) or "" for g, x, p in zip(s.gp, s.nm, c)])
    for k in dict.fromkeys(lab[lab != ""]):
        m = lab == k; a, b = TIMES[gp[m][0]]; r = float(R.random())
        if not k.startswith(("cloth", "pole")): unit(m, a + max(0., b-a-dur(.04))*r, W=(.22*(r-.5), .18*(r-.5), .5*(r-.5)))
    line = lambda g: np.where(gp == g)[0]
    # light let into the ground runs round its square; the ring of light too
    m = isn("ward sign", "floor light", "floor ring"); a, b = next(iter(TIMES.values())); s.lay(m, a + (b-a)*(.35 + .60*a01[m]), dur(.012), up=0.); t.put(m, fade=.9, D=0)
    # ── the sculptures ──
    for g in [g for g in TIMES if g.startswith("Page ")] + (["Plates"] if Q.KIND == "wardlookout" else []):                          # a page comes down turning and lies still
        for k in dict.fromkeys(mvr[gp == g]): m = (gp == g) & (mvr == k); a, b = TIMES[g]; i = 0 if g != "Plates" else k; f = a if g != "Plates" else a + (b-a-dur(.05))*k/5; unit(m, f, .046, (0, 0, 1.5 if not small else 1.2), (0, 0, 2.2), pivot=(0, 0, float(lo[m, 2].min())), ease=GLIDE, fade=.25)
        m = (gp == g) & (mvr < 0); m.any() and [t.put(j, t0=TIMES[g][0] - .004 if g != "Plates" else float(TIMES[g][0] + (TIMES[g][1]-TIMES[g][0]-dur(.05))*q/5 - .01), d=dur(.012), D=0, W=0, fade=.9, arc=0) for q, j in enumerate(sorted(np.where(m)[0], key=lambda j: c[j, 2]))]
    for g in [g for g in TIMES if g.startswith("Blade ")]:                                                                              # a blade grows out of its shoe, length after length, each out of the end of the one before
        a, b = TIMES[g]; shoe = (gp == g) & has("shoe"); s.lay(shoe, a, .02, up=.30*kk); m = (gp == g) & ~shoe; z0, z1 = lo[m, 2].min(), hi[m, 2].max()
        for i in np.where(m)[0]: f = (lo[i, 2]-z0)/(z1-z0); p = c[i].copy(); p[2] = lo[i, 2]; top = c[(gp == g) & isn("crystal blade") & (np.abs(lo[:, 2]-lo[i, 2]) < .35)]; p[:2] = top[:, :2].mean(0) if len(top) else p[:2]; s.unit(np.arange(n) == i, a + .02 + (b-a-.075)*f, .055, pivot=tuple(p), ease=GROW, fade=0, arc=0, g=np.array([.10, .10, .02]))
    if Q.KIND == "wardheal":
        a, b = TIMES["Blades"]
        for j, k in enumerate(dict.fromkeys(mvr[gp == "Blades"])):
            m = (gp == "Blades") & (mvr == k); z0, z1 = lo[m, 2].min(), hi[m, 2].max(); f0 = a + .035*j
            for i in np.where(m)[0]: f = (lo[i, 2]-z0)/(z1-z0); p = c[i].copy(); p[2] = lo[i, 2]; s.unit(np.arange(n) == i, f0 + (b-f0-.16)*f, .15, pivot=tuple(p), ease=GROW, fade=0, arc=0, g=np.array([.10, .10, .02]))
    m = (gp == "Mended crystal")
    if m.any():                                                                                                                          # the broken crystal comes together out of the air, and then the gold runs into its cracks
        a, b = TIMES["Mended crystal"]; j = np.where(m & isn("crystal"))[0]; mid = c[j].mean(0) if len(j) else c[m].mean(0); seams = m & isn("gold seam")
        for q, i in enumerate(j): o = c[i]-mid; o = o/max(np.linalg.norm(o), .05); x = np.array([math.cos(2.4*q), math.sin(2.4*q), 0])*.8; s.unit(np.arange(n) == i, a + (b-a)*.10*q/max(1, len(j)-1), (b-a)*.62, D=tuple((o*np.array([.5, .5, 1.1]) + x)*(1.7 if not small else .62)), W=tuple(np.array([math.sin(3.1*q), math.cos(1.7*q), .9])*1.9), ease=GLIDE, fade=.22, arc=0)
        s.lay(seams, a + (b-a)*(.74 + .18*rnd[seams]), dur(.010), up=0.); t.put(seams, fade=.9, D=0); q = m & isn("crystal heart"); q.any() and [s.grow([i], b-.03, .03, tuple(c[i]), GROW, (.05, .05, .05)) for i in np.where(q)[0]]
    for g in ("Embers", "Charge", "Corner stones", "Steles", "Points", "Young cubes"):                                                            # crystal that comes out of what it stands on
        for k in dict.fromkeys([(l or f"{Q.side(type('P', (), dict(x=p[0], y=p[1])))}") for l, p in zip(lab[gp == g], c[gp == g])]):
            m = (gp == g) & np.array([(l or f"{Q.side(type('P', (), dict(x=p[0], y=p[1])))}") == k if h == g else False for l, p, h in zip(lab, c, gp)]); a, b = TIMES[g]; r = float(R.random()) if g != "Charge" else 0.; e = min(b-a, dur(.09)); foot = m & has("foot", "line"); m = m & ~foot; s.lay(foot, a + (b-a-e)*r*.9, dur(.016), up=.3*kk); m.any() and s.unit(m, a + dur(.01)*(1 if foot.any() else 0) + (b-a-e)*r, e*.9, pivot=(*c[m].mean(0)[:2], float(lo[m, 2].min())), ease=GROW, fade=0, arc=0, g=np.array([.35, .35, .02]))
    for i in range(1, 5):                                                                                                                # the slabs swing shut round their charge
        g = f"Slab {i}"; m = gp == g
        if m.any(): a, b = TIMES[g]; o = c[m].mean(0)[:2]; o = o/np.hypot(*o); s.unit(m, a, b-a-.01, D=(*(o*.9), -.6), W=tuple(np.array([-o[1], o[0], 0])*.85), pivot=(*(c[m].mean(0)[:2]*1.3), float(lo[m, 2].min())), ease=SLAM, fade=.12, arc=0)
    if Q.KIND == "wardrepair":
        a, b = TIMES["Slabs"]
        for j, k in enumerate(dict.fromkeys(mvr[gp == "Slabs"])): m = (gp == "Slabs") & (mvr == k); o = c[m].mean(0)[:2]; o = o/np.hypot(*o); s.unit(m, a + .03*j, .16, D=(*(o*.35), -.15), W=tuple(np.array([-o[1], o[0], 0])*.8), pivot=(*(c[m].mean(0)[:2]*1.3), float(lo[m, 2].min())), ease=SLAM, fade=.12, arc=0)
    m = gp == "Clamp"; m.any() and s.unit(m, TIMES["Clamp"][0], TIMES["Clamp"][1]-TIMES["Clamp"][0], D=(0, 0, 2.6 if not small else .9), W=(0, 0, 0), ease=SLAM, fade=.10, arc=0)
    m = gp == "Cubes"
    if m.any():                                                                                                                          # the first cube comes out of its seat, the others out of it, the large ones first
        a, b = TIMES["Cubes"]; j = np.where(m & isn("crystal cube", "crystal edge"))[0]; size = np.array([d3[i].max() for i in j]); edge = isn("crystal edge")
        if small: first = m & (mvr < 0); rest = [np.where(m & (mvr == k))[0] for k in dict.fromkeys(mvr[m & (mvr >= 0)])]
        else:
            P = [p for p in D["pieces"] if p["gp"] == "Cubes"]; first = m.copy(); rest = []; cube_ = [i for i in j if nm[i] == "crystal cube"]; big = max(cube_, key=lambda i: np.prod(d3[i])); r0 = d3[big].max()*.44; seen = set()
            for i in cube_:
                if i in seen or np.linalg.norm(c[i]-c[big]) < d3[big].max()*.30: continue
                q = [x for x in cube_ if x not in seen and np.linalg.norm(c[x]-c[i]) < .55*max(d3[x].max(), d3[i].max()) and abs(d3[x].max()-d3[i].max()) < .45*d3[i].max() and np.linalg.norm(c[x]-c[big]) >= d3[big].max()*.30]; seen |= set(q); rest.append(np.array(q)); first[q] = False
        z0 = float(lo[first, 2].min()); mid = c[first].mean(0); s.unit(first, a, (b-a)*.42, pivot=(0, 0, z0), ease=GROW, fade=0, arc=0, g=np.array([.05, .05, .05])); rest.sort(key=lambda q: -d3[q].max())
        for k, q in enumerate(rest): w = np.zeros(n, bool); w[q] = True; p = mid + (c[q].mean(0)-mid)*.45; s.unit(w, a + (b-a)*(.36 + .50*k/max(1, len(rest)-1)), dur(.05), pivot=tuple(p), ease=GROW, fade=0, arc=0, g=np.array([.05, .05, .05]))
    for g in ("Newest page", "Free cube", "Lens", "Spindle", "Drifting shards"):
        for k in dict.fromkeys(mvr[gp == g]):
            m = (gp == g) & (mvr == k); a, b = TIMES[g]; r = float(R.random()) if g == "Drifting shards" else 0.; unit(m, a + max(0., b-a-dur(.045))*r, .045, (0, 0, -.5), (0, 0, 3.0), ease=GROW, fade=.5, pivot=tuple(c[m].mean(0)))
    m = gp == "Strongroom door"; k = m & ((mvr >= 0) | isn("strong door", "door bolt", "door gear")); k.any() and (unit(k & (mvr < 0), TIMES["Strongroom door"][0]+.04, .05, (-1.6, -1.2, .2), (0, 0, -.9), ease=GLIDE, fade=.2), unit(k & (mvr >= 0), TIMES["Strongroom door"][1]-.045, .045, (0, -1.0, 0), (0, 4.0, 0), ease=GLIDE, fade=.2))
    # cloth last: poles are set upright, flags drop from their upper edge
    for w in dict.fromkeys(lab[np.char.startswith(lab, "pole")]):
        m = lab == w; a, b = TIMES[gp[m][0]]; r = .012*(sum(map(ord, w)) % 3); unit(m, a+r, .035, (0, 0, 0), (0, 0, 0), ease=SLAM, fade=.25); foot = c[m][lo[m, 2].argmin()].copy(); foot[2] = lo[m, 2].min(); t.put(m, c=foot, W=np.array([1.15, 1.15, 0])*.7071*(-1 if foot[0]+foot[1] > 0 else 1)*np.array([1, -1, 0])); q = [i for i in np.where(isn("banner"))[0] if np.hypot(*(c[i, :2]-foot[:2])) < .75]; len(q) and s.unroll(np.isin(np.arange(n), q), a+r+.036, .030)
    m = (gp == "Banners") & isn("banner"); m.any() and s.unroll(m, TIMES["Banners"][0]+.02 + .02*rnd[m], .035)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0, g=1.); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .985-t.d)); s.shine = np.isin(mt, [k for k in Q.CRYSTAL if k[-1] in "lge"] + ["warm"]); s.delay = np.where(s.shine, (.02 if small else .10) + (.06 if small else .10)*np.linalg.norm(c[:, :2], axis=1) + .05*c[:, 2], 0.)
    heavy = np.where(stone & (t.t0 > .01) & (np.prod(np.maximum(d3, .05), 1) > .010))[0]; len(heavy) and s.landing(heavy, max(8 if small else 14, round(80*Q.AREA**.6)), .30*kk + .06, .42)
    iron = np.where((beam | isn("clamp corner")) & (t.t0 > .1))[0]; len(iron) and s.strike(iron, min(16, len(iron)))
    print("   ", n, "pieces,", int(beam.sum()), "beams, last piece at", round(float((t.t0+t.d).max()), 3), "seconds", s.T_, "dust", len(s.dust), "sparks", len(s.sparks), flush=True); return s
def run(Q, D, OUT):
    t0 = time.time(); s = plan(D); real = s.pieces; s.pieces = [("wstone", p[1], p[2], p[3], p[4]) for p in real]; sh = show8.Show8(s, quick=False); vis = seen_ever(sh); s.pieces = real; t = s.tab
    pickle.dump(dict(T=sh.RT, N=sh.RN, U=np.array(sh.UV, float), P=np.array(sh.P), a0=sh.AO0, a1=sh.AO1, vis=vis, pm=np.array(sh.pm), pieces=[tuple(p[:5]) for p in real], tab={k: getattr(t, k) for k in t.COLS}, shine=s.shine, delay=np.broadcast_to(s.delay, t.n), dust=s.dust, sparks=s.sparks, T_=s.T_, g0=sh.G[show8.SNAPS[0]], g1=sh.G[show8.SNAPS[-1]], shade=__import__("fall6").SHADE["ag"], coat=list(show8.COAT["ag"])), open(OUT + Q.B + "_rise.pkl", "wb")); print(Q.B, "goes up:", sh.n, "triangles,", int(vis.sum()), "ever seen", round(time.time()-t0, 1), "s", flush=True)
