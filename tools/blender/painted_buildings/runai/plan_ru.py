"""How Runai's temple goes up. No scaffold: people raise the old stones, gold runs into their cracks, and the desert's magic does the rest. Blocks climb out of the sand and wheel round the circle into their places.
The dome is put together low, over the altar, the tent on the terrace, the heads of the towers on their balconies; then the light wakes and lifts them all to where they hang. The crystal rises, the sand begins to climb, and awnings, drapes, palm and flags come last."""
from env9 import *
site8 = load("site8", ('c[:, 2]/6.5', 'c[:, 2]/6.5'))
from site8 import *
TIMES = {"Old stones: great stone": (.01, .10), "Old stones: circle": (.03, .17), "Great mark": (.18, .20), "Ring stone": (.06, .14), "Altar": (.12, .19), "Path": (.10, .16), "Spring": (.12, .17), "Court": (.14, .24), "Stone caps": (.26, .34), "Healed stones": (.18, .28),
    "Arcade": (.18, .46), "Tower A": (.20, .52), "Tower B": (.22, .54), "Terrace": (.42, .52), "Flying dome": (.40, .54), "Head A": (.48, .58), "Head B": (.50, .60), "Pavilion": (.48, .60), "Altar light": (.61, .63), "Sun crystal": (.70, .80), "Rising sand": (.76, .82), "Head sand": (.72, .78), "Pavilion sand": (.72, .78), "Moorings": (.79, .83), "Great awnings": (.80, .90), "Awnings": (.82, .88), "Dome drapes": (.84, .90), "Hangings": (.86, .92), "Terrace silk": (.84, .90), "Rest": (.86, .94), "Banners": (.90, .95)}
LOW = 4.30; UP = (.635, .775); UPS = {"Head A": (.90, .650, .740), "Head B": (.90, .665, .755), "Pavilion": (.92, .645, .750)}                                       # how much lower the dome is put together, and when it is carried up
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; s.magic = (.17, .088, .018); t, lo, hi, c, nm, mt, gp = s.tab, s.lo, s.hi, s.c, s.nm, s.mt, s.gp; n = len(c); R = np.random.default_rng(23); rnd = R.random(n); ax = R.normal(size=(n, 3)); ax /= np.linalg.norm(ax, axis=1, keepdims=True); m0 = np.array([0, .10]); r = np.hypot(c[:, 0], c[:, 1]-.10); a01 = ((np.arctan2(c[:, 1]-.10, c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); d3 = hi-lo; T0 = np.full(n, .5); isn = lambda *k: np.isin(nm, k); G = lambda *g: np.isin(gp, g)
    for g, (a, b) in TIMES.items():
        m = gp == g
        if m.any(): z = (lo[m, 2]-lo[m, 2].min())/max(float(np.ptp(lo[m, 2])), .15); T0[m] = a + (b-a-.018)*np.clip(.80*z + .20*(a01[m] if m.sum() > 8 else rnd[m]), 0, 1)
    left = [g for g in dict.fromkeys(gp) if g not in TIMES and g != "Underground base"]
    if left: print("groups without a time:", left)
    s.lay(np.ones(n, bool), T0 + .004*rnd, .018, up=.42, side=.10)
    # the old stones, as people raise them
    old = np.char.startswith(gp, "Old stones") | G("Altar", "Path", "Ring stone", "Spring"); stone = old & np.isin(mt, ("mega", "megadark", "crack")); up_ = d3[:, 2] > .62*d3.max(1); big = stone & (d3.min(1) > .25) & up_ & (d3.max(1) > 1.3)
    for i in np.where(big)[0]: v = s.T[s.P == i].reshape(-1, 3); a = v[v[:, 2] < v[:, 2].min() + .12*max(float(np.ptp(v[:, 2])), .2)].mean(0); q = a[:2]-m0; w = np.hypot(*q); o = np.array([*(q/w if w > .25 else (1., 0.)), 0.]); t.put([i], t0=T0[i], d=.055, c=a, D=0, W=np.cross([0, 0, 1], o)*1.45, ease=SLAM, fade=.22, arc=0)
    m = stone & isn("lintel stone"); q = c[m]; t.put(m, t0=T0[m], d=.050, D=np.concatenate([0*q[:, :2] + np.array([0., -.7]), -.55*q[:, 2:]], 1), W=np.array([.35, 0, 0]), ease=GLIDE, fade=.12, arc=.30); m = isn("lit ring", "lit cup", "lit groove", "groove stone"); t.put(m, d=.012, D=0, W=0, fade=.9, ease=EVEN)
    m = G("Healed stones"); t.put(m, t0=.18 + .08*np.clip(c[m, 2]/4, 0, 1) + .012*rnd[m], d=.012, D=0, W=0, fade=.95, ease=EVEN, glow=2.2, arc=0)
    # sandstone: out of the sand, round the site in a widening climb, softly into place
    def drift(m, t0, d=.075, turn=1.7, z0=.30, tumble=.9, low=0., bone=0):
        q = c[m] - np.array([0, .10, 0]); o = q[:, :2]/np.maximum(r[m], .3)[:, None]; w = np.where(r[m] > 2.6, 1.0, .8); t.put(m, t0=t0, d=d, D=np.concatenate([o*w[:, None], -(q[:, 2:]-z0) + low], 1), W=ax[m]*(tumble*(.5 + rnd[m]))[:, None], swirl=-turn*(.65 + .7*rnd[m]), ease=GLIDE, fade=.10, glow=1., bone=bone, arc=0)
    m = G("Court", "Arcade", "Tower A", "Tower B", "Terrace", "Stone caps") & ~isn("gate drape", "drape hem", "drape tie"); drift(m, T0[m] + .012*rnd[m])
    inlay = isn("lit slit", "loop frame", "tile band", "tile line", "lit screen", "dark course", "dome rib", "dome ring", "coping", "merlon cap", "wall niche rim", "wall niche frame", "wall niche spandrel", "arcade arch rim") & G("Court", "Arcade", "Tower A", "Tower B", "Terrace"); s.lay(inlay, T0[inlay] + .080, .014, up=.30, side=.05); t.put(inlay, swirl=0, glow=0)
    m = isn("gate drape", "drape hem", "drape tie"); s.unroll(m, .885 + .02*rnd[m], .030)
    one = np.array([1., 0, 0, 0])
    def flight(name, low, a, b): return s.bone(name, lambda V: (one, np.array([0, 0, -low*(1-float(es(a, b, V)))]), 1.))
    # the dome: put together low, then carried up
    one = np.array([1., 0, 0, 0]); ris = lambda V: float(es(*UP, V)); sway = lambda V: np.array([.05*math.sin(V*60), .05*math.cos(V*47), 0])*4*ris(V)*(1-ris(V)); B1 = s.bone("dome", lambda V: (one, np.array([0, 0, -LOW*(1-ris(V))]) + sway(V), 1.))
    m = G("Flying dome"); drift(m, .39 + .12*np.clip((lo[m, 2]-5.7)/2.6, 0, 1) + .012*rnd[m], .070, low=LOW, bone=B1); q = m & isn("tile band", "dome rib", "dome ring", "rope eye", "dome boss"); s.lay(q, .535 + .012*rnd[q], .014, up=.30, side=.05); t.put(q, bone=B1, swirl=0, glow=0); q = m & isn("burning heart"); t.put(q, t0=.615, d=.02, D=0, W=0, swirl=0, fade=.9, bone=B1)
    # what else floats: put together where it can be reached, then let go of
    for g, (low, u0, u1) in UPS.items():
        b_ = flight(g.lower(), low, u0, u1); m = G(g); cl = np.isin(nm, ("hanging drape", "hanging hem", "tassel", "tent swag", "tent roof", "tent hem")) & m; drift(m & ~cl, T0[m & ~cl] + .012*rnd[m & ~cl], .060, turn=1.2, low=low, bone=b_, tumble=.5); q = m & isn("tile band", "dome rib", "dome ring"); s.lay(q, TIMES[g][1] + .012 + .010*rnd[q], .014, up=.30, side=.05); t.put(q, bone=b_, swirl=0, glow=0)
        q = cl & isn("tent roof", "tent hem"); s.unit(q, .600, .034, D=(0, 0, .5), ease=GLIDE, fade=.4, bone=b_); q = cl & ~isn("tent roof", "tent hem"); s.unroll(q, .845 + .03*rnd[q], .030)
    # the light
    m = G("Altar light"); s.unit(m, .605, .024, D=(0, 0, .8), ease=GLIDE, fade=.3); m = G("Sun crystal"); s.unit(m, .700, .080, D=(0, 0, -1.2), W=(0, 0, 2.4), ease=GLIDE, fade=.75); t.put(m, glow=1.)
    ix = np.where(G("Rising sand", "Head sand", "Pavilion sand"))[0]; t.put(ix, t0=.760 + .02*rnd[ix], d=.050, c=np.stack([c[ix, 0], c[ix, 1], lo[ix, 2]], 1), D=0, W=0, swirl=0, g=np.array([.6, .6, .03]), ease=GROW, fade=0, glow=0, arc=0)
    m = G("Moorings"); t.put(m, t0=.835 + .02*a01[m], d=.022, c=np.array([[c[i, 0], c[i, 1], hi[i, 2]] for i in np.where(m)[0]]), D=0, W=0, g=np.array([.6, .6, .05]), swirl=0, ease=GROW, fade=.1, glow=0, arc=0)
    # silk, palm, water, flags
    posts = isn("silk post"); s.lay(posts, .845 + .01*rnd[posts], .014, up=.4)
    for i in np.where(G("Terrace silk") & ~posts)[0]: v = s.T[s.P == i].reshape(-1, 3); t.put([i], t0=.872, d=.034, c=v[v[:, 2].argmax()], D=0, W=0, g=np.array([.04, .04, .04]), ease=GROW, fade=0, arc=0)
    pal = G("Rest") & isn("palm frond", "frond rib", "palm trunk", "palm heart", "dates"); tr = c[isn("palm trunk")][0]; t.put(pal, t0=.870, d=.050, c=np.array([tr[0], tr[1], lo[pal, 2].min()]), D=0, W=np.array([0, 0, .8]), g=np.array([.03, .03, .03]), ease=GROW, fade=0, swirl=0, glow=.3, arc=0)
    m = (mt == "pbanr"); s.unroll(m, .930 + .03*rnd[m], .030); bars = G("Banners") & ~m; s.lay(bars, .915 + .01*rnd[bars], .010, up=.2)
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .978-t.d))
    s.shine = np.isin(mt, ("warm", "screen", "sung", "sandm", *("suncr suncrd suncrh suncre".split()))) & ~G("Healed stones"); s.delay = .10*r + .05*np.abs(c[:, 2]-4)
    s.work_light = [((0, .10, 1.6), "sun", 50, .16, .60), ((0, .10, 5.2), "sun", 60, .60, 1.02)]; Rr = s.R
    for i in range(90): V = Rr.uniform(.16, .80); a = Rr.uniform(0, 6.283); q = Rr.uniform(2.8, 4.6) if i % 3 else Rr.uniform(.4, 2.0); s.dust.append((q*math.cos(a), q*math.sin(a), Rr.uniform(.2, .7) + (2.4*V if i % 3 == 0 else 0), -math.sin(a)*.9, math.cos(a)*.9, Rr.uniform(1.0, 2.0), .30, Rr.uniform(.8, 1.5), V, Rr.uniform(2.0, 3.2), Rr.uniform(.20, .38), Rr.randrange(16), Rr.uniform(0, 6.283), Rr.choice((-1, 1))))
    heavy = np.where(big & (t.t0 > .01))[0]; len(heavy) and s.landing(heavy, 40, .34, .45); s.puffs_at([(0, .10, 1.8)], UP[0], 16, 1.5, .6, up=-.2); return s
