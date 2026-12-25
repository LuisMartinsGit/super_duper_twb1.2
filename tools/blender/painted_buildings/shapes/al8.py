"""Alanthor builds with a clockwork tower crane: cleaned old stones first, then iron cramps, red pistons that push up with the walls, course after course laid all round, turrets swung in one by one; last the crane folds away into the keep and the dome comes up through its roof."""
from site8 import *
CC = (0, .45); TW_ = 3.62; ORDER4 = (2, 3, 1, 0)                          # far corners first, the near one last
class Crane:
    """Where arm, trolley and hook are at any progress. moves: (from, to, pick-up point, set-down point) for the hook."""
    def __init__(s, moves, mast, start=(-.9, 3.4)):
        s.mast = mast; pol = lambda p: (math.atan2(p[1]-CC[1], p[0]-CC[0]), math.hypot(p[0]-CC[0], p[1]-CC[1])); s.ch = [[(0, start[0])], [(0, start[1])], [(0, 1.)]]; th = start[0]; hi = 1.; pv = None; s.moves = []
        for a, b, A, B in moves:
            w = b-a; ta, ra = pol(A); tb, rb = pol(B); g0 = pv if pv is not None else a-.02; g = a-g0; near = lambda x, y: y + round((x-y)/(2*math.pi))*2*math.pi; ta = near(th, ta); s.ch[0] += [(g0 + .12*g, th), (g0 + .82*g, ta)]; s.ch[1] += [(g0 + .15*g, s.ch[1][-1][1]), (g0 + .80*g, ra)]; s.ch[2] += [(g0, s.ch[2][-1][1]), (g0 + .30*g, 1.), (g0 + .62*g, 1.), (a, ("z", A[2]))]; tb = near(ta, tb)
            s.ch[0] += [(a + .20*w, ta), (a + .80*w, tb)]; s.ch[1] += [(a + .30*w, ra), (a + .78*w, rb)]; s.ch[2] += [(a + .02*w, ("z", A[2])), (a + .40*w, 1.), (a + .66*w, 1.), (b - .03*w, ("z", B[2])), (b, ("z", B[2]))]; th = tb; pv = b; s.moves.append((a, b, tb, B))
        s.ch[2] += [(pv + .015, 1.)]; s.ch[0] += [(pv+.012, th), (pv+.05, th + .6)]; s.ch[1] += [(pv+.012, s.ch[1][-1][1]), (pv+.04, 2.0)]
    def chan(s, k, V):
        C = s.ch[k]; val = lambda x: x[1] if isinstance(x, tuple) else s.high(V)
        for (a, x), (b, y) in zip(C, C[1:]):
            if a <= V < b: u = (V-a)/(b-a); u = u*u*(3-2*u); return (val(x) if k == 2 else x)*(1-u) + (val(y) if k == 2 else y)*u
        return (val(C[-1][1]) if k == 2 else C[-1][1]) if V >= C[-1][0] else (val(C[0][1]) if k == 2 else C[0][1])
    def high(s, V): return s.mast(V) - .75
    def state(s, V): return s.chan(0, V), s.chan(1, V), min(s.chan(2, V), s.high(V))
    def hook(s, V): t, r, z = s.state(V); return np.array([CC[0] + r*math.cos(t), CC[1] + r*math.sin(t), z]), t
def steps(V, a, b, z0, z1, n):
    """Climbs from z0 to z1 in n clicks."""
    u = np.clip((V-a)/(b-a), 0, 1)*n; k = math.floor(u); f = u-k; return z0 + (z1-z0)*(k + float(es(.55, 1, f)))/n
def plan(f):
    s = Site(f); t, lo, hi, c = s.tab, s.lo, s.hi, s.c; L = int(f[-1]); rnd = np.random.default_rng(7).random(len(c)); a01 = ((np.arctan2(c[:, 1]-.45, c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi); out = c[:, :2]/np.maximum(np.linalg.norm(c[:, :2], axis=1, keepdims=True), .3)
    when = lambda z: .115 + .40*np.clip((np.asarray(z, float)-.3)/5.6, 0, 2); keep = lambda z: .115 + .43*np.clip((np.asarray(z, float)-.3)/7.2, 0, 2); leave = lambda z: .885 - .013*float(z)
    s.lay(np.ones(len(c), bool), when(lo[:, 2]) + .010*a01 + .006*rnd, .013); K = s.group("Keep"); s.lay(K, keep(lo[K, 2]) + .010*a01[K] + .005*rnd[K], .013)
    g = s.group("Stone cramps"); s.press(g, .045 + .055*(.4*c[g, 2]/3 + .6*a01[g]), .010)
    # red posts push up like pistons, their rings ride past
    posts = np.isin(s.nm, ("lacquer post",)) & s.group("Towers")
    for i in np.where(posts)[0]:
        z0, z1 = lo[i, 2], hi[i, 2]; a, d = .10, float(when(z1)) + .012 - .10; s.grow([i], a, d, (c[i, 0], c[i, 1], z0), EVEN); m = s.group("Towers") & np.isin(s.nm, ("post ring", "post band", "post cap", "post foot")) & (np.hypot(c[:, 0]-c[i, 0], c[:, 1]-c[i, 1]) < .06); t.put(m, t0=a + d*np.clip((c[m, 2]-z0)/(z1-z0), 0, 1))
    # roofs: rows of tiles from the eave up, ribs and gold after them
    def roof(m, a, b, z0, z1): tl = m & np.isin(s.mt, ("tile",)); rb = m & np.isin(s.nm, ("tile rib", "hip rib", "hip", "hip shoe", "toothed eave", "toothed rim", "blade edge", "blade shoe")); q = lambda x: a + (b-a)*np.clip((c[x, 2]-z0)/(z1-z0), 0, 1); s.lay(tl, q(tl) + .004*rnd[tl], .012, up=.40); s.lay(rb, q(rb) + .022 + .004*rnd[rb], .010, up=.35)
    T = s.group("Towers")
    for k, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): m = T & (np.sign(c[:, 0]) == sx) & (np.sign(c[:, 1]) == sy) & (lo[:, 2] > 5.55); d = .012*ORDER4.index(k); s.lay(m, .535 + d + .03*(c[m, 2]-5.6)/2.6 + .004*rnd[m], .012); roof(m, .545+d, .59+d, 5.75, 7.0)
    G = s.group("Gatehouse"); s.lay(G, .50 + .10*np.clip((lo[G, 2]-5.9)/2.2, 0, 1) + .01*rnd[G], .012); roof(G, .56, .63, 6.9, 8.2); roof(K, .56, .65, 6.1, 7.6)
    B = s.group("Battlements"); s.lay(B, np.maximum(when(lo[B, 2]), .455) + .07*a01[B] + .012*np.clip(lo[B, 2]-4.4, 0, 1.3), .012)
    for i, n in enumerate(("great", "second", "third", "small")): m = s.group(f"Clockwork {n} wheel"); s.unit(m, .655 + .012*i, .018, D=(0, -.55, 1.1), ease=FALL, fade=.2)
    for x, n in enumerate(("left", "right", "back")): m = s.group(f"Fan {n}"); s.unit(m, .60 + .01*x, .014, D=(*(out[m].mean(0)*1.0), 0), ease=GLIDE, fade=.2)
    m = s.group("Gate"); s.lay(m, .36 + .10*rnd[m]*0 + .10*np.clip((lo[m, 2]-.4)/5.6, 0, 1) + .01*rnd[m], .012); m = s.group("Gate lock"); s.unit(m, .52, .016, D=(0, -.9, 0), ease=GLIDE, fade=.2)
    m = s.group("Wall mains", "L2 Aether tanks"); s.lay(m, .665 + .085*a01[m] + .01*(lo[m, 2]-4.1), .012); m = s.group("Crane"); s.lay(m, .61 + .04*(lo[m, 2]-5)/2.7, .012)
    far = np.zeros(len(s.pieces)); np.maximum.at(far, np.repeat(s.P, 3), np.hypot(s.T[..., 0], s.T[..., 1]-.45).ravel())             # how far out each block reaches: a block with a bit of the wall in it stays
    inner = K & np.isin(s.nm, ("engine house", "keep cornice", "keep base")) & (far < 1.88) & (lo[:, 2] > 4.4); t.put(inner, t0=8.)      # nothing closes the shaft: the crane stands in it, later the engine does
    # the crane and what it carries
    top = 11.55; mast = lambda V: steps(V, .115, .55, 4.75, top, 9) if V < .80 else top - (top-3.0)*float(es(.81, .86, V)); moves = []; loads = []
    for i, (a, k) in enumerate(zip((.13, .20, .27, .34, .41), ((-1.6, 1.9), (1.8, -.6), (-3.6, .2), (0, -3.7), (3.7, .4)))): moves.append((a, a+.044, (0, -5.6, 1.55), (*k, float((keep if i < 2 else when)(0)*0) + 1.55 + (np.interp(a+.044, keep([.3, 7.5]), [.3, 7.5]) if i < 2 else np.interp(a+.044, when([.3, 5.9]), [.3, 5.9])))))
    for i, k in enumerate(ORDER4): sx, sy = ((-1, -1), (1, -1), (1, 1), (-1, 1))[k]; a = .565 + .058*i; tk = s.group(f"Turret {k+1}"); cen = c[tk]; zt = hi[tk, 2].max(); bx = (lo[tk, 0].min() + hi[tk, 0].max())/2, (lo[tk, 1].min() + hi[tk, 1].max())/2; moves.append((a, a+.040, (0, -5.6, zt - 5.88 + .40), (sx*TW_, sy*TW_, zt + .35))); loads.append((k, tk, zt))
    rig = Crane(moves, mast); at_ = lambda V: rig.state(V); O3 = lambda V: np.array([CC[0], CC[1], mast(V)]); one = np.array([1., 0, 0, 0])
    b = {}; b["mast"] = s.bone("mast", lambda V: (one, O3(V), 1.)); b["boom"] = s.bone("boom", lambda V: (qz(at_(V)[0]), O3(V), 1.)); b["trolley"] = s.bone("trolley", lambda V: (qz(at_(V)[0]), O3(V) + (at_(V)[1]*math.cos(at_(V)[0]), at_(V)[1]*math.sin(at_(V)[0]), 0), 1.)); b["rope"] = s.bone("rope", lambda V: (qz(at_(V)[0]), O3(V) + (at_(V)[1]*math.cos(at_(V)[0]), at_(V)[1]*math.sin(at_(V)[0]), .12), max(.05, mast(V) + .12 - at_(V)[2]))); b["hook"] = s.bone("hook", lambda V: (qz(at_(V)[0]), rig.hook(V)[0], 1.))
    b["winch"] = s.bone("winch", lambda V: (qmul(qz(at_(V)[0]), np.array([math.cos(at_(V)[2]*1.1), 0, math.sin(at_(V)[2]*1.1), 0])), O3(V) + qrot(qz(at_(V)[0])[None], np.array([[-1.05, 0, .60]]))[0], 1.))
    for i, (a, e, th, B_) in enumerate(rig.moves): b[f"load{i}"] = s.bone(f"load{i}", lambda V, a=a, e=e, th=th, B_=B_: (qz(rig.hook(V)[1] - th), rig.hook(V)[0], 1.) if V < e else (one, np.array(B_), 1.))
    import props8 as PR
    def build():
        PR.al_crane(.035, .80); PR.al_scaffold(L, lambda z: float(when(z)), leave)
        for i, (a, e, th, B_) in enumerate(rig.moves):
            if i < 5: PR.pallet(f"load{i}", a-.006, e+.012, i, ("stone", "stone", "beam", "beam", "stone")[i])
            else: k, tk, zt = loads[i-5]; PR.sling(f"load{i}", a-.006, e+.002, .62, zt-5.88+.35-.9)
    for i, (k, tk, zt) in enumerate(loads):
        a, e, th, B_ = rig.moves[5+i]; n = b[f"turret{k}"] = s.bone(f"turret{k}", lambda V, e=e, th=th, B_=np.array(B_): ((lambda q, h: (q, h - qrot(q[None], B_[None])[0], 1.))(qz(rig.hook(V)[1] - th), rig.hook(V)[0]) if V < e else (one, np.zeros(3), 1.))); m = s.group(f"Turret {k+1}"); t.put(m, t0=a-.010, d=.008, D=0, W=0, fade=.99, ease=EVEN, bone=n); p = s.group(f"Turret pinion {k+1}"); s.lay(p, e + .006, .010)
    # last act: engine, dome and orrery come up through the roof of the keep
    core = s.like("L2 Engine") | s.like("Great ring") | s.like("Pinion ") | s.like("Ring gear") | s.like("Dome") | s.like("Keep finial") | s.like("L3 ") | (s.nm == "ring wall"); zt = hi[core, 2].max(); zb = lo[core, 2].min(); H = min(zb-.5, zt-7.1); rise = lambda V: -H*(1 - float(es(.862, .955, V))); n = s.bone("core", lambda V: (one, np.array([0, 0, rise(V)]), 1.)); t.put(core, t0=.852, d=.004, D=0, W=0, fade=0, ease=EVEN, bone=n); m = s.group("L2 Aether mains"); s.lay(m, .950 + .012*a01[m], .010)
    fl = np.isin(s.mt, ("pcloth",)) & ~core; s.unroll(fl,   .945 + .03*a01[fl], .020); s.props(PR.props(build), b); s.ruin(.005, .050); s.covered()
    # light: dark while they build; then the core lights up and the light runs outwards along the pipes
    r = np.hypot(s.c[:, 0], s.c[:, 1]-.45); s.delay = .10*r + .25*(s.c[:, 2] < 7); s.shine = np.isin(s.mt, ("aether", "warm", "lens")); heavy = np.where(np.isin(s.mt, ("wstone", "ashlar", "stone2", "cream")) & (s.tab.t0 > .1) & (np.prod(np.maximum(s.hi-s.lo, .05), 1) > .06) & ~s.like("Works"))[0]; s.landing(heavy, 110, .42, .55); s.puffs_at([(0, .45, 7.6)], .90, 14, 2.0, .75, up=1.2); return s
a01_ = lambda s: ((np.arctan2(s.c[:, 1]-.45, s.c[:, 0]) + .75*math.pi) % (2*math.pi))/(2*math.pi)
