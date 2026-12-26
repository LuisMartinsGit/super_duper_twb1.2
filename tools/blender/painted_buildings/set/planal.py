"""How the Alanthor House goes up: like a clock being wound. Stones are pressed in round the foot and red posts push up like pistons. At levels 2 and 3 the upper storey is put together on top of the walls, low enough to reach, and
jacked up on its pistons in five clicks. Then the roof opens like a fan: one blade after the other slides out from under the last, seven ticks once round the house. At level 3 the lantern screws itself up through the vault, and its ring is hung round it.
plan9.py hands over to this file when the building is the House of Alanthor. No crane: that is the Fortress's. A turn is stored in two bytes: less than 4 (radians) round each axis."""
import sys
from env9 import *
site8 = sys.modules["site8"]
from site8 import *
HC = np.array([0., .10, 0.]); LOW = 1.50                                                     # middle of the house; how far below its place the upper storey is put together: its vault lies on the walls like a lid
FAN = (1, 2, 3, 4, 5, 6, 7, 0)                                                               # the blades in the order in which they come to lie: the last one closes over the door
KEY = {1: dict(stones=(.05, .17), posts=(.07, .33), walls=(.11, .31), windows=(.29, .35), door=(.27, .40), roof=(.36, .42), fan=(.42, .60), porch=(.58, .68), works=(.65, .72), top=(.71, .80), yard=(.55, .91)),
       2: dict(stones=(.04, .14), posts=(.05, .26), walls=(.09, .24), windows=(.23, .28), door=(.21, .31), lid=(.25, .43), lift=(.44, .56), roof=(.52, .56), fan=(.56, .70), porch=(.68, .76), works=(.74, .79), mains=(.77, .83), top=(.82, .89), yard=(.60, .93)),
       3: dict(stones=(.04, .12), posts=(.05, .22), walls=(.08, .20), windows=(.19, .24), door=(.18, .27), lid=(.21, .36), lift=(.37, .47), roof=(.43, .47), fan=(.47, .59), porch=(.57, .64), works=(.62, .67), mains=(.65, .72), top=(.71, .92), yard=(.50, .94))}[int(Q.LV)]
def steps(V, a, b, z0, z1, n):
    """From z0 to z1 in n clicks, each with a rest after it (the Fortress's crane climbs the same way)."""
    u = np.clip((V-a)/(b-a), 0, 1)*n; k = math.floor(u); return z0 + (z1-z0)*(k + float(es(.40, .92, u-k)))/n
def plan(f):
    s = Site(f); s.T_ = Q.SECONDS; t, lo, hi, c, nm, mt, gp = s.tab, s.lo, s.hi, s.c, s.nm, s.mt, s.gp; n = len(c); rnd = np.random.default_rng(5).random(n); G = s.group; isn = lambda *k: np.isin(nm, k); one = np.array([1., 0, 0, 0])
    box = np.array([p[7] for p in s.pieces]); mid = (box[:, :3]+box[:, 3:])/2                 # of the whole part a piece was cut from
    turn = lambda q: np.degrees(np.arctan2(q[:, 1]-HC[1], q[:, 0])); a01 = ((turn(c)-225) % 360)/360; w = c[:, :2]-HC[:2]; out = w/np.maximum(np.linalg.norm(w, axis=1, keepdims=True), .25); of = lambda k, u: k[0] + (k[1]-k[0])*np.clip(u, 0, 1)
    def push(m, t0, d, far=.55, up=0., turn_=0., ease=SLAM):
        """From outside, straight towards the middle of the house."""
        o = out[m]; t.put(m, t0=t0, d=d, D=np.concatenate([o*far, np.full((len(o), 1), up)], 1), W=np.stack([-o[:, 1]*turn_, o[:, 0]*turn_, 0*o[:, 0]], 1), ease=ease, fade=.3, arc=0, bone=0)
    def unit(m, t0, d=.030, D=(0, 0, .55), W=(0, 0, 0), **k): np.any(m) and s.unit(m, t0, d, D, W, **{**dict(ease=FALL, fade=.3, arc=0), **k})
    whole = np.array([Q.whole(g, k, type("P", (), dict(x=x, y=y, z=z))) or "" for g, k, (x, y, z) in zip(gp, nm, mid)]); s.lay(np.ones(n, bool), .5, .024, up=.45, side=.10)
    # the old stones: the two big ones are tipped upright, the rest is laid
    ground = gp == "Yard ground"; s.grow(ground, 0., .10, (0, 0, -.02), GROW, (.05, .05, 1)); m = isn("foot stone"); push(m, .012 + .05*a01[m], .020, .35, .10); s.lay(isn("door step"), .055, .022, up=.35)
    for j, i in enumerate(np.where(isn("old stone"))[0]):
        v = s.T[s.P == i].reshape(-1, 3); a = v[v[:, 2] < v[:, 2].min() + .12].mean(0); o = np.array([*(a[:2]/np.hypot(*a[:2])), 0.]); t.put([i], t0=.008 + .022*j, d=.050, c=a, D=0, W=np.cross([0, 0, 1], o)*1.40, ease=SLAM, fade=.22, arc=0)
    # ground storey: dressed stones in from all sides, posts that push up and let their rings ride past, walls course by course between them
    H_ = G("House walls"); m = H_ & isn("dressed block"); push(m, of(KEY["stones"], a01[m]*.8 + .2*rnd[m]), .020); m = H_ & isn("string course"); push(m, KEY["stones"][1] - .005 + .030*a01[m], .016, .40); m = H_ & isn("upper wall"); s.lay(m, of(KEY["walls"], .82*c[m, 2]/2.4 + .18*a01[m]), .018, up=.40, side=.06); m = H_ & isn("player band"); push(m, KEY["walls"][1] + .035*a01[m], .016, .35)
    P0, P1 = KEY["posts"]; posts = G("House posts")
    for i in np.where(posts & isn("lacquer post"))[0]: a = P0 + .03*a01[i]; s.grow([i], a, P1-a, (c[i, 0], c[i, 1], lo[i, 2]), EVEN); m = posts & ~isn("lacquer post", "post foot") & (np.hypot(mid[:, 0]-c[i, 0], mid[:, 1]-c[i, 1]) < .10); t.put(m, t0=a + (P1-a)*np.clip((c[m, 2]-lo[i, 2])/(hi[i, 2]-lo[i, 2]), 0, .97), d=.010, D=0, W=0, fade=.9, ease=EVEN)
    m = posts & isn("post foot"); s.lay(m, P0 - .015 + .03*a01[m], .014, up=.25)
    side = np.round((turn(mid)-270)/45).astype(int) % 8; W_ = G("Windows")
    for k in range(8): m = W_ & (side == k); m.any() and unit(m, of(KEY["windows"], ((k+1) % 8)/8), .022, (*out[m].mean(0)*.60, 0), ease=GLIDE)
    # the door: jambs and head, then its two leaves swing shut, and the lock turns
    D0, D1 = KEY["door"]; D_ = G("Doorway"); m = D_ & isn("door jamb"); unit(m, D0, .025, (0, -.10, .8)); unit(D_ & isn("door head"), D0 + .030, .024, (0, -.15, .7)); leaf = D_ & ~isn("door jamb", "door head", "lock light")
    for k in (-1, 1): m = leaf & (np.sign(mid[:, 0]) == k); unit(m, D0 + .50*(D1-D0), .050, (0, 0, 0), (0, 0, k*1.9), pivot=(k*.42, float(lo[m, 1].min()), 1.0), ease=GLIDE)
    m = G("Door lock") | (D_ & isn("lock light")); unit(m, D1 - .012, .040, (0, -.45, 0), (0, -3.9, 0), ease=GLIDE)
    # the upper storey: put together low, then up it goes
    if "lid" in KEY:
        I0, I1 = KEY["lid"]; A, B = KEY["lift"]; lift = lambda V: steps(V, A, B, 0., 1., 5); storey = s.bone("storey", lambda V: (one, np.array([0, 0, -LOW*(1-lift(V))]), 1.)); q = lambda u: of((I0, I1), u); zs = 3.96
        m = G("Upper storey"); s.lay(m, q(.45*np.clip((c[m, 2]-2.86)/2.0, 0, 1) + .06*rnd[m]), .018, up=.45, side=.05); v = G("Vault"); pl = v & isn("vault plate", "vault belt"); a = np.arctan2(mid[:, 2]-zs, np.abs(mid[:, 0])); m = pl; g = np.sign(mid[m, 0]); s.lay(m, q(.36 + .34*np.clip(a[m]/(math.pi/2), 0, 1)), .024, up=.30, side=0); t.put(m, D=np.stack([g*.75, 0*g, .20 + 0*g], 1), W=np.stack([0*g, g*.95, 0*g], 1), ease=GLIDE)
        m = v & isn("vault rib"); s.lay(m, q(.74 + .06*rnd[m]), .014, up=.35, side=0)
        for k in (-1, 1): unit(v & isn("gear rim") & (np.sign(c[:, 1]) == k), q(.78 + .05*(k > 0)), .028, (0, k*.75, 0), (0, 1.0, 0), pivot=(0, k, zs), ease=GLIDE)
        u = G("Upper windows"); m = u & (whole == "round window"); unit(m, q(.88), .034, (0, -.75, 0), (0, -3.9, 0), ease=GLIDE); m = u & ~m; t.put(m, t0=q(.80), d=.010, D=0, W=0, fade=.9, ease=EVEN)
        m = G("Coil"); s.lay(m, q(.80 + .16*np.clip((c[m, 2]-4.7)/.7, 0, 1)), .018, up=.45, side=0); p = G("Pistons"); up = p & isn("piston rod", "piston head"); t.put(up, t0=A-.004, d=.004, D=0, W=0, fade=0, ease=EVEN); t.put(m | v | u | up | G("Upper storey"), bone=storey)
        # what they stand on stays where it is and comes up beside the vault as soon as that has made room
        a, d = A + .40*(B-A), .45*(B-A); cy = p & isn("piston cylinder", "piston foot")
        for i in np.where(cy)[0]: s.grow([i], a, d, (c[i, 0], c[i, 1], 2.86), EVEN)
        r = p & isn("post band", "post ring"); t.put(r, t0=a + d*np.clip((c[r, 2]-2.86)/.72, 0, 1), d=.008, D=0, W=0, fade=.9, ease=EVEN)
        for k in range(5): [s.cloud((x, y, 2.95), A + (B-A)*(k+.72)/5, .34, .50, 2, .9, .55) for x in (-.95, .95) for y in (-.70, .95)]            # steam
        # the mains come from outside, one after the other
        m = G("Mains"); M0, M1 = KEY["mains"]
        pipes = np.where(m & isn("pipe"))[0]; near = np.array([np.argmin([np.hypot(*(c[i, 1:]-np.clip(c[i, 1:], lo[p_, 1:], hi[p_, 1:]))) + .3*abs(c[i, 1]-c[p_, 1]) for p_ in pipes]) for i in range(n)]) if len(pipes) > 1 else np.zeros(n, int)
        for j in range(len(pipes)): unit(whole == f"tank {j+1}", M0 + .030*j, .026, (-.35, .10, .55)); unit(m & (whole == "") & (near == j), M0 + .022 + .030*j, .030, (-.70, .25, .15), ease=GLIDE)
    # the roof: its first blade is laid row by row with all the others under it, then the fan opens
    Rf = G("Lower roof"); s.lay(Rf & isn("roof plate"), KEY["roof"][0] - .015, .020, up=.40); F0, F1 = KEY["fan"]; ANG = lambda V: steps(V, F0, F1, 0., 315., 7); edge = isn("blade glass", "blade edge", "blade shoe", "glass post"); of_ = np.where(edge, np.round((turn(mid)-292.5)/45), np.round((turn(mid)-270)/45)).astype(int) % 8
    for j, i in enumerate(FAN):
        def frame(V, w=45.*j): g = ANG(V); q = qz(math.radians(min(g, w)-w)); o = HC - qrot(q[None], HC[None])[0]; o[2] = -.006*max(0., w-g)/45; return q, o, 1.
        m = Rf & ~isn("roof plate") & (of_ == i); t.put(m, t0=F0-.002, d=.002, D=0, W=0, g=1, fade=0, ease=EVEN, arc=0, bone=s.bone(f"blade {j}", frame))
        if not j: b = t.bone[m]; s.lay(m, of(KEY["roof"], .80*np.clip((c[m, 2]-2.36)/1.7, 0, 1) + .12*edge[m]), .014, up=.38, side=.05); t.put(m, bone=b)
    # the porch closes over the door from both sides
    B0, B1 = KEY["porch"]; pr = G("Porch"); q = lambda u: of((B0, B1), u); bm = pr & isn("porch beam", "beam shoe"); s.lay(bm, q(.30*(c[bm, 1] < -1.7)), .022, up=.10, side=0); t.put(bm, D=np.array([0, -.70, .12]), ease=GLIDE); m = pr & isn("arch wall"); unit(m, q(.34), .022, (0, -.10, .55)); m = pr & isn("porch vault"); g = np.sign(mid[m, 0]); a = np.arctan2(mid[m, 2]-2.42, np.abs(mid[m, 0])); s.lay(m, q(.38 + .36*np.clip(a/(math.pi/2), 0, 1)), .022, up=.25, side=0); t.put(m, D=np.stack([g*.55, 0*g, .15 + 0*g], 1), W=np.stack([0*g, g*.9, 0*g], 1), ease=GLIDE)
    s.lay(pr & isn("vault rib"), q(.80), .014, up=.30, side=0); unit(pr & isn("gear rim"), q(.82), .028, (0, -.65, 0), (0, 1.2, 0), pivot=(0, -1.86, 2.42), ease=GLIDE); unit(pr & (whole == "sign"), q(.96), .032, (0, -.60, 0), (0, -3.9, 0), ease=GLIDE); [unit(whole == k, q(.98) + .012*j, .020, (0, -.30, .25)) for j, k in enumerate(("lamp 0", "lamp 1"))]
    # the window in the roof, and the wheels behind it
    o = np.array([-.7071*.757, -.7071*.757, .653]); K0, K1 = KEY["works"]; unit(G("Roof works"), K0, .026, o*.70, ease=GLIDE); [unit(G(f"Clockwork {k}"), K0 + .020 + .018*k, .032, o*.55, o*(5. if k == 1 else -6.), ease=GLIDE) for k in (1, 2)]
    # what stands on top
    T0, T1 = KEY["top"]; m = G("Cowl seat"); s.lay(m, T0 + .012*np.clip((c[m, 2]-lo[m, 2].min())/.2 if m.any() else 0, 0, 1), .018, up=.45, side=0); unit(G("Cowl"), T0 + .030, T1-T0-.030, (0, 0, 1.05), (0, 0, 3.9), ease=GLIDE)
    if G("Lantern").any():
        s.lay(G("Lantern seat"), T0, .020, up=.40, side=0); a, b = T0 + .025, T0 + .62*(T1-T0); m = G("Lantern", "Finial"); ax = np.array([0., -.10, 0.]); rise = lambda V: float(es(a, b, V)); k = s.bone("lantern", lambda V: (qz(-4.0*(1-rise(V))), ax - qrot(qz(-4.0*(1-rise(V)))[None], ax[None])[0] + (0, 0, -1.62*(1-rise(V))), 1.)); t.put(m, t0=a-.003, d=.003, D=0, W=0, fade=0, ease=EVEN, bone=k)
        o = G("Orrery"); m = o & isn("armillary ring"); unit(m, b, .040, (0, 0, .95), (.35, 0, 3.8), ease=GLIDE); [s.grow([i], b + .050 + .018*j, .022, tuple(c[i]), GROW, (.05, .05, .05)) for j, i in enumerate(np.where(o & isn("planet"))[0])]
    # the yard
    Y0, Y1 = KEY["yard"]; y = lambda u: of((Y0, Y1), u); m = G("Yard wall"); s.lay(m, y(.02 + .10*(c[m, 2] > .42) + .04*rnd[m]), .018, up=.35); m = G("Bench"); s.lay(m, y(.16 + .08*isn("bench seat")[m]), .018, up=.35); m = G("Water butt"); unit(whole == "butt", y(.28), .024); unit(m & (whole == ""), y(.36), .026, (.30, .10, .40), ease=GLIDE)
    st = G("Stove"); flue = st & isn("pipe") & (hi[:, 2]-lo[:, 2] > 1.4); s.lay(st & isn("stove foot"), y(.40), .020, up=.35); unit(whole == "stove", y(.46), .030, (0, 0, .75), (0, 0, .5)); m = st & (whole == "") & ~flue & (c[:, 2] < 1.2) & ~isn("stove foot"); s.lay(m, y(.54), .020, up=.20, side=.30); f0, f1 = y(.56), y(.74)
    for i in np.where(flue)[0]: s.grow([i], f0, f1-f0, (c[i, 0], c[i, 1], lo[i, 2]), EVEN); m = st & isn("flange", "flue bracket") & (c[:, 2] > 1.2); t.put(m, t0=f0 + (f1-f0)*np.clip((c[m, 2]-lo[i, 2])/(hi[i, 2]-lo[i, 2]), 0, .98), d=.010, D=0, W=0, fade=.9, ease=EVEN)
    unit(st & isn("flue head", "flue cap"), f1, .024, (0, 0, .50), (0, 0, 2.5)); m = G("Work stone"); s.lay(m & (whole == ""), y(.76), .020, up=.35); unit(whole == "anvil", y(.82), .022, (0, 0, .60)); s.lay(whole == "rack", y(.84), .018, up=.30); [unit(whole == f"jar {k}", y(.90 + .035*k), .020, (-.25, 0, .45), (0, 0, .3)) for k in range(3)]
    left = [g for g in dict.fromkeys(gp[(t.t0 == .5) & (t.d == .024)]) if g != "Underground base"]
    if left: print("pieces nobody brings:", left)
    # dark while they build; then the light climbs from the stove to the top
    t.put(gp == "Underground base", t0=-1., d=.01, D=0, W=0, fade=0, arc=0); s.stones = np.zeros(n, bool); s.wave = (0, .02); t.t0 = np.where(t.t0 < 0, t.t0, np.minimum(t.t0, .975-t.d)); s.shine = np.isin(mt, ("aether", "warm", "lens")); s.delay = .14*np.clip(s.c[:, 2], 0, 9)
    big = np.where((isn("old stone", "dressed block", "door head", "upper wall", "arch wall", "wall coping", "bench seat", "stove foot") | whole.astype(bool) & isn("stove", "anvil", "water butt")) & (t.t0 > .01))[0]; s.landing(big, 34 + 6*int(Q.LV), .30, .42); return s
