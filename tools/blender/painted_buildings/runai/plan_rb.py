"""How Runai's smaller buildings go up, as their Temple does (plan_ru.py): blocks climb out of the sand and wheel round the site into their places. What will float is put together on the roof under it; then the light wakes and lifts it.
Sand begins to climb after it, and awnings, drapes, wares and flags come last."""
from env9 import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
from cfg_rb import B, SMALL
TIMES = {"Court": (.04, .16), "Pillar": (.05, .22), "Piers": (.05, .26), "Walls": (.12, .32), "Gate": (.16, .40), "Gatehouse": (.10, .32), "Hall": (.12, .40), "Wings": (.16, .40), "Arcade": (.30, .44), "Arches": (.20, .36), "Deck": (.20, .32), "Gallery": (.32, .44), "Kiosk": (.30, .46), "Upper hall": (.38, .52), "Upper arcade": (.46, .55), "Drum": (.40, .52), "Crane": (.30, .56), "Slip": (.18, .30), "Watch": (.52, .60), "Bay": (.44, .54), "Steps": (.44, .52),
    "Drill ring": (.40, .44), "Range": (.40, .45), "Trough": (.42, .50), "Fence": (.50, .58), "Stalls": (.62, .70), "Lanterns": (.70, .78), "Fire bowls": (.62, .70), "Drill posts": (.72, .80), "Weapon rack": (.74, .82), "Bow rack": (.74, .82), "Targets": (.72, .82), "Workbench": (.64, .72), "Planks": (.66, .74), "Wheels": (.74, .80), "Load": (.80, .84), "Saddles": (.82, .88), "Hay": (.78, .84), "Palms": (.80, .88), "Sun crystal": (.56, .62), "Rising ore": (.80, .88), "Rising sand": (.76, .82), "Moorings": (.79, .83), "Awnings": (.80, .90), "Bay silk": (.82, .88), "Goods": (.84, .92), "Hangings": (.86, .92), "Banners": (.90, .95)}
LATE = {"A": .0, "B": .02, "C": .035, "D": .05, "E": .065, "S": -.02}; LOW = .62 if SMALL else .85
PULL = ("gate drape", "drape hem", "drape tie", "hanging drape", "hanging hem", "dome swag", "dome swag hem", "tent swag", "tassel")
INLAY = ("lit slit", "loop frame", "tile band", "tile line", "lit screen", "dark course", "dome rib", "dome ring", "coping", "merlon cap", "window rim", "window frame", "window spandrel", "arcade arch rim", "gate arch rim", "gate arch frame")
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; s.magic = (.17, .088, .018); t, lo, hi, c, nm, mt, gp = s.tab, s.lo, s.hi, s.c, s.nm, s.mt, s.gp; n = len(c); R = np.random.default_rng(23); rnd = R.random(n); ax = R.normal(size=(n, 3)); ax /= np.linalg.norm(ax, axis=1, keepdims=True); r = np.hypot(c[:, 0], c[:, 1]); a01 = ((np.arctan2(c[:, 1], c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); T0 = np.full(n, .5); isn = lambda *k: np.isin(nm, k); G = lambda *g: np.isin(gp, g); k_ = .55 if SMALL else 1.
    times = dict(TIMES)
    for g in dict.fromkeys(gp):
        if g.startswith("Tower "): times[g] = (.18 + LATE[g[-1]], .48 + LATE[g[-1]]) if not (SMALL and g != "Tower S") else (.44 + LATE[g[-1]], .56 + LATE[g[-1]])
        if g.startswith("Float "): times[g] = (.47 + LATE[g[6]], .60 + LATE[g[6]])
        if g.startswith("Sand "): times[g] = (.74, .80)
    if B == "waystation": times["Tower S"] = (.26, .54)
    for g, (a, b) in times.items():
        m = gp == g
        if m.any(): z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.018)*np.clip(.80*z + .20*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    left = [g for g in dict.fromkeys(gp) if g not in times and g != "Underground base"]
    if left: print("groups without a time:", left)
    s.lay(np.ones(n, bool), T0 + .004*rnd, .018, up=.42*k_, side=.10*k_)
    def drift(m, t0, d=.075, turn=1.7, z0=.20, tumble=.9, low=0., bone=0):
        """Out of the sand, round the site in a widening climb, softly into place."""
        q = c[m]; o = q[:, :2]/np.maximum(r[m], .3)[:, None]; w = k_*np.where(r[m] > 2.6*k_, 1.0, .8); t.put(m, t0=t0, d=d, D=np.concatenate([o*w[:, None], -(q[:, 2:]-z0) + low], 1), W=ax[m]*(tumble*(.5 + rnd[m]))[:, None], swirl=-turn*(.65 + .7*rnd[m]), ease=GLIDE, fade=.10, glow=1., bone=bone, arc=0)
    stone = np.isin(gp, ("Pillar", "Piers", "Walls", "Gate", "Gatehouse", "Hall", "Wings", "Arcade", "Arches", "Deck", "Gallery", "Kiosk", "Upper hall", "Upper arcade", "Drum", "Crane", "Slip", "Bay", "Watch", "Court")) | np.char.startswith(gp, "Tower "); pull = isn(*PULL) | np.isin(mt, ("psail", "purpsilk", "tealsilk", "creamsilk", "pbanr"))
    m = stone & ~pull; drift(m, T0[m] + .012*rnd[m]); q = m & isn(*INLAY); s.lay(q, T0[q] + .080, .014, up=.30*k_, side=.05); t.put(q, swirl=0, glow=0); q = stone & pull; s.unroll(q, .885 + .02*rnd[q], .030)
    one = np.array([1., 0, 0, 0]); start = .62
    for g in [g for g in dict.fromkeys(gp) if g.startswith("Float ") and not g.endswith("silk")]:
        l = LATE[g[6]]; u0, u1 = start + max(l, 0), start + max(l, 0) + .125; low = LOW if g != "Float S" else .45; b_ = s.bone(g.lower(), lambda V, u0=u0, u1=u1, low=low: (one, np.array([0, 0, -low*(1-float(es(u0, u1, V)))]), 1.))
        m = (gp == g) | (gp == g + " silk"); cloth = m & pull; hard = m & ~pull; T0[m] = np.minimum(T0[m], u0-.075); drift(hard, T0[hard] + .012*rnd[hard], .060, turn=1.2, low=low, bone=b_, tumble=.5); q = hard & isn(*INLAY); s.lay(q, u0 - .028 + .010*rnd[q], .014, up=.30*k_, side=.05); t.put(q, bone=b_, swirl=0, glow=0); q = hard & isn("burning heart"); t.put(q, t0=u0-.02, d=.02, D=0, W=0, swirl=0, fade=.9, bone=b_)
        q = cloth & isn("tent roof", "tent hem", "barge sail", "sail hem"); s.unit(q, u0-.03, .026, D=(0, 0, .5), ease=GLIDE, fade=.4, bone=b_); q = cloth & ~isn("tent roof", "tent hem", "barge sail", "sail hem"); s.unroll(q, .845 + .03*rnd[q], .030)
    m = isn("sun-stone") | G("Sun crystal"); t.put(m, t0=start-.03, d=.030, D=np.array([0, 0, -.5]), W=0, swirl=0, ease=GLIDE, fade=.75, glow=1.)
    ix = np.where(G("Rising sand", "Rising ore") | np.char.startswith(gp, "Sand "))[0]; t.put(ix, t0=.760 + .03*rnd[ix], d=.050, c=np.stack([c[ix, 0], c[ix, 1], lo[ix, 2]], 1), D=0, W=0, swirl=0, g=np.array([.6, .6, .03]), ease=GROW, fade=0, glow=0, arc=0)
    m = G("Moorings"); t.put(m, t0=.835 + .02*a01[m], d=.022, c=np.array([[c[i, 0], c[i, 1], hi[i, 2]] for i in np.where(m)[0]]).reshape(-1, 3), D=0, W=0, g=np.array([.6, .6, .05]), swirl=0, ease=GROW, fade=.1, glow=0, arc=0)
    for i in np.where(isn("shade sail", "sail hem", "saddle cloth") | G("Bay silk"))[0]: v = s.T[s.P == i].reshape(-1, 3); gp[i] == "Float S silk" or t.put([i], t0=.862 + .02*(a01[i] > .5), d=.034, c=v[v[:, 2].argmax()], D=0, W=0, g=np.array([.04, .04, .04]), ease=GROW, fade=0, arc=0)
    m = isn("awning", "awning edge"); s.unroll(m, .860 + .02*a01[m], .026); m = isn("sail mast", "awning pole", "awning rail", "pole tip"); s.lay(m, .815 + .02*rnd[m], .014, up=.4*k_)
    if G("Palms").any():
        for i in np.where(isn("palm trunk"))[0]: m = G("Palms") & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < 1.4); t.put(m, t0=.820, d=.050, c=np.array([c[i, 0], c[i, 1], lo[i, 2]]), D=0, W=np.array([0, 0, .8]), g=np.array([.03, .03, .03]), ease=GROW, fade=0, swirl=0, glow=.3, arc=0)
    m = G("Hangings") | (G("Banners") & (mt == "pbanr")); s.unroll(m, .915 + .03*rnd[m], .030); bars = G("Banners") & ~(mt == "pbanr"); s.lay(bars, .905 + .01*rnd[bars], .010, up=.2)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .978-t.d))
    s.shine = np.isin(mt, ("warm", "screen", "sung", "sandm", "suncr", "suncrd", "suncrh", "suncre")); s.delay = .10*r + .05*np.abs(c[:, 2]-3)
    s.work_light = [((0, 0, 1.4 if SMALL else 1.6), "sun", 26 if SMALL else 50, .10, .60), ((0, 0, 3.6 if SMALL else 5.2), "sun", 30 if SMALL else 60, .60, 1.02)]; Rr = s.R; H = 2. if SMALL else 4.
    for i in range(44 if SMALL else 90): V = Rr.uniform(.08, .78); a = Rr.uniform(0, 6.283); q = H*(Rr.uniform(.70, 1.15) if i % 3 else Rr.uniform(.1, .5)); s.dust.append((q*math.cos(a), q*math.sin(a), Rr.uniform(.2, .7) + (.6*H*V if i % 3 == 0 else 0), -math.sin(a)*.9, math.cos(a)*.9, Rr.uniform(1.0, 2.0), .30, Rr.uniform(.8, 1.5)*(.7 if SMALL else 1), V, Rr.uniform(2.0, 3.2), Rr.uniform(.20, .38), Rr.randrange(16), Rr.uniform(0, 6.283), Rr.choice((-1, 1))))
    s.puffs_at([(0, 0, 1.6)], start, 10 if SMALL else 16, 1.0 if SMALL else 1.5, .6, up=-.2); return s
