"""What the builders bring along: crane, scaffolds, hoists, ladders. None of it stays."""
import frac6
from frac6 import *
import kit5, kit_fe
from kit5 import *
from kit_fe import pole, stake, links, bolt, strap, spike5
_bar, _pole, _tube = bar, pole, tube                                     # as stout as the rest of the new look
def bar(a, b, w, h=None, *k, **q): return _bar(a, b, w*(1.55 if w < .07 else 1.3), h*1.4 if h else h, *k, **q)
def pole(a, b, r, *k, **q): return _pole(a, b, r*1.35, *k, **q)
def tube(pts, r, *k, **q): return _tube(pts, [v*1.4 for v in r] if isinstance(r, (list, tuple)) else r*1.4, *k, **q)
TAGS = []
class part:
    """Everything made inside belongs together: when it comes and goes, how it arrives, which moving frame it hangs on."""
    def __init__(s, **k): s.k = k
    def __enter__(s): TAGS.append(s.k); group(f"prop {len(TAGS)-1}")
    def __exit__(s, *a): return False
def props(fn):
    """Runs fn, which builds the props, and returns plain arrays plus one set of tags per piece."""
    TAGS.clear()
    def scene_(k, st, L): c = bpy.data.collections.new("props"); bpy.context.scene.collection.children.link(c); begin(c); fort.MOVE.clear(); fn(); return c
    old = frac6.scene; frac6.scene = scene_
    try: pcs, lamps, fx, mv = gather("A", "props", 1)
    finally: frac6.scene = old
    T, N, U, P, out, tags = [], [], [], [], [], []
    for p in pcs:
        t, n, u, c = arrays(p["bm"])
        if not len(t): continue
        b = t.reshape(-1, 3); T.append(t); N.append(n); U.append(u); P.append(np.full(len(t), len(out))); g = TAGS[int(p["gp"].split()[1])]; out.append((p["mt"], p["nm"], "Works: " + (g.get("bone") or "scaffold"), [round(float(x), 3) for x in (*b.min(0), *b.max(0))], p["sm"], -1, -1)); tags.append(g)
    return tuple(np.concatenate(x).astype(float if i < 3 else int) for i, x in enumerate((T, N, U, P))) + (out, tags)
# ── Alanthor: a clockwork tower crane that climbs with the walls ──
BOOM, BACK, CC = 6.35, 2.15, (0, .45)
def al_crane(t0=.035, t1=.80):
    w = .21
    for i in range(16):                                                 # the mast hangs from its top at height 0 and goes down into the court; as the crane climbs, more of it comes out of the floor
        z1, z0 = -.02 - i*.80, -.82 - i*.80; k = max(0, 5-i)*.004
        with part(bone="mast", t0=t0 + k, d=.012, how="lay", t1=t1+.045, d1=.01):
            for a, b in CORN: bar((a*w, b*w, z0), (a*w, b*w, z1), .062, None, "red", "mast post")
            for a, b, c, d in ((-1, -1, 1, -1), (1, -1, 1, 1), (1, 1, -1, 1), (-1, 1, -1, -1)): bar((a*w, b*w, z1-.02), (c*w, d*w, z1-.02), .040, .05, "dkiron", "mast tie"); s = 1 if i % 2 else -1; bar((a*w if s > 0 else c*w, b*w if s > 0 else d*w, z0+.02), (c*w if s > 0 else a*w, d*w if s > 0 else b*w, z1-.05), .028, None, "brass", "mast brace")
    with part(bone="mast", t0=t0+.024, d=.012, how="lay", t1=t1+.04, d1=.01): box(.62, .62, .08, (0, 0, -.02), "dkiron", 0, "mast head"); annulus(None, .50, .36, .07, T=at((0, 0, .10)), m="brass", teeth=30, depth=.06, name="slewing ring", bevel=0)
    with part(bone="boom", t0=t0+.030, d=.012, how="lay", t1=t1+.036, d1=.01): cyl(.30, .20, (0, 0, .13), "dkiron", 14, name="turntable"); cyl(.33, .035, (0, 0, .30), "gold", 14, name="turntable ring"); [bar((g*.13, q*.13, .30), (g*.03, q*.03, 1.72), .050, None, "red", "king post") for g in (-1, 1) for q in (-1, 1)]; [bar((-.10+.02*i, -.10, .62+.30*i), (.10-.02*i, -.10, .62+.30*i), .03, None, "gold", "king post tie") for i in range(3)]; lathe([(.07, 0), (.10, .06), (.05, .14), (.02, .30), (0, .34)], 10, (0, 0, 1.70), "gold", name="crane finial", smooth=0)
    n = 9; x = lambda i: .16 + (BOOM-.16)*i/n; hz = lambda i: .56 - .20*i/n
    for i in range(n):                                                  # the arm grows outwards, bay after bay
        with part(bone="boom", t0=t0+.034+.0032*i, d=.010, how="lay", t1=t1+.030-.0032*i, d1=.008):
            for g in (-1, 1): bar((x(i), g*.15, .24), (x(i+1), g*.15, .24), .045, .055, "red", "arm rail"); bar((x(i), g*.15, .25), ((x(i)+x(i+1))/2, 0, hz(i+.5)), .022, None, "brass", "arm web"); bar(((x(i)+x(i+1))/2, 0, hz(i+.5)), (x(i+1), g*.15, .25), .022, None, "brass", "arm web")
            bar((x(i+1), -.15, .24), (x(i+1), .15, .24), .030, None, "dkiron", "arm tie")
            if i: bar(((x(i-1)+x(i))/2, 0, hz(i-.5)), ((x(i)+x(i+1))/2, 0, hz(i+.5)), .038, None, "red", "arm top")
    with part(bone="boom", t0=t0+.064, d=.010, how="lay", t1=t1+.004, d1=.008): [bar((0, 0, 1.70), (x(q), 0, hz(q)+.02), .020, None, "dkiron", "stay rod") for q in (4.5, 8.5)]; bar((0, 0, 1.70), (-BACK+.1, 0, .34), .024, None, "dkiron", "stay rod"); T = frame((BOOM, 0, .24), (1, 0, 0), (0, 1, 0)); gear(T, .15, 12, .05, "gold", 0, .5, name="sheave", hm=None); cloth((BOOM-.5, 0, .20), (1, 0, 0), (0, 0, -1), .34, .62, "crane pennant")
    with part(bone="boom", t0=t0+.044, d=.012, how="lay", t1=t1+.020, d1=.008):
        for g in (-1, 1): bar((-.16, g*.17, .24), (-BACK, g*.17, .24), .050, .06, "red", "back rail")
        [box(.16, .44, .03, (-.38-.19*i, 0, .255), "plank", 0, "back deck") for i in range(9)]; box(.62, .60, .52, (-BACK+.18, 0, -.24), "wstone", .02, "counterweight"); [bar((-BACK+.18+q*.22, -.31, -.25), (-BACK+.18+q*.22, -.31, .30), .04, .02, "gold", "counterweight strap") for q in (-1, 1)]; [bar((-BACK+.18+q*.22, .31, -.25), (-BACK+.18+q*.22, .31, .30), .04, .02, "gold", "counterweight strap") for q in (-1, 1)]
        for g in (-1, 1): bar((-1.05, g*.12, .28), (-1.05, g*.12, .86), .05, .09, "dkiron", "winch frame")
    with part(bone="winch", t0=t0+.056, d=.012, how="lay", t1=t1+.012, d1=.008): T = frame((0, -.20, 0), (1, 0, 0), (0, -1, 0)); gear(T, .52, 32, .06, "brass", 6, name="winch wheel"); lathe([(.17, -.30), (.17, .02)], 12, T=T, m="copper", name="winch drum", smooth=0); T2 = frame((0, .22, 0), (1, 0, 0), (0, 1, 0)); gear(T2, .34, 22, .05, "copper", 5, name="winch wheel")
    with part(bone="trolley", t0=t0+.068, d=.010, how="lay", t1=t1, d1=.008): box(.30, .36, .06, (0, 0, .13), "dkiron", 0, "trolley"); [gear(frame((q*.10, g*.19, .20), (1, 0, 0), (0, g, 0)), .055, 8, .03, "gold", 0, .5, name="trolley wheel", hm=None) for q in (-1, 1) for g in (-1, 1)]
    with part(bone="rope", t0=t0+.070, d=.006, how="grow", t1=t1, d1=.006): [bar((0, g*.055, 0), (0, g*.055, -1), .020, None, "black", "crane rope", (1, 0, 0)) for g in (-1, 1)]
    with part(bone="hook", t0=t0+.070, d=.010, how="lay", t1=t1, d1=.006): T = frame((0, 0, .02), (1, 0, 0), (0, 1, 0)); gear(T, .115, 10, .07, "gold", 0, .5, name="hook block", hm=None); box(.10, .16, .16, (0, 0, -.14), "dkiron", 0, "hook block"); bar((0, 0, -.14), (0, 0, -.30), .035, None, "gold", "hook"); bar((-.06, 0, -.30), (.08, 0, -.30), .035, None, "gold", "hook")
def sling(bone, t0, t1, w, h, top=.30):
    """Four chains from the hook to the corners of a load whose top lies h below the hook."""
    with part(bone=bone, t0=t0, d=.002, how="there", t1=t1, d1=.004): [bar((0, 0, -top), (a*w, b*w, -h), .016, None, "black", "sling") for a, b in CORN]
def pallet(bone, t0, t1, seed, kind):
    R = random.Random(seed)
    with part(bone=bone, t0=t0, d=.012, how="there", t1=t1, d1=.018):
        box(1.0, .84, .06, (0, 0, -1.40), "plank", 0, "pallet"); [box(.10, .84, .06, (q*.38, 0, -1.46), "timber", 0, "pallet foot") for q in (-1, 1)]
        if kind == "stone": [box(.45-R.uniform(0, .03), .38-R.uniform(0, .02), .24, (-.25+.5*i, -.20+.40*j, -1.34+.25*k), "wstone", .01, "stone on the hook") for i in range(2) for j in range(2) for k in range(2)]
        else: [bar((-.72, -.30+.15*i, -1.28+.14*j), (.72, -.30+.15*i, -1.28+.14*j), .12, None, "redd" if kind == "beam" else "brass", "beam on the hook") for i in range(5) for j in range(2)]
    sling(bone, t0, t1, .42, 1.34)
def al_scaffold(L, when, leave):
    """Slim poles with gold clamps round the towers, along the walls and round the keep. when(z): progress at which the walls reach height z; leave(z): when the scaffold comes down again."""
    def bay(a, b, out, zs, top, n=2, planks=True, z00=0.0):
        a, b, o = V((*a, 0)), V((*b, 0)), V((*out, 0)); d = (b-a); L_ = d.length; t = d/L_; off = o*.40
        for lv in range(len(zs)):
            z0 = z00 if lv == 0 else zs[lv-1]; z1 = zs[lv]; up = z1 + (.95 if lv == len(zs)-1 else 0); T0 = when(z1-1.7) - .012
            with part(t0=T0, d=.014, how="grow", t1=leave(z1)+.006, d1=.012, foot=(0, 0, z0)): [bar(a + d*(i/n) + off + V((0, 0, z0)), a + d*(i/n) + off + V((0, 0, up)), .050, None, "apole", "scaffold pole") for i in range(n+1)]
            with part(t0=T0+.010, d=.010, how="lay", t1=leave(z1), d1=.012):
                bar(a + off - t*.12 + V((0, 0, z1-.05)), b + off + t*.12 + V((0, 0, z1-.05)), .042, None, "apole", "scaffold rail"); bar(a + off - t*.12 + V((0, 0, z1+.50)), b + off + t*.12 + V((0, 0, z1+.50)), .034, None, "apole", "scaffold rail"); [box(.085, .085, .085, tuple(a + d*(i/n) + off + V((0, 0, z1-.10))), "gold", 0, "scaffold clamp") for i in range(n+1)]
                [bar(a + d*(i/n) + off + V((0, 0, z1-.10)), a + d*(i/n) - o*.05 + V((0, 0, z1-.10)), .040, None, "apole", "putlog") for i in range(n+1)]; i = lv % n; bar(a + d*(i/n) + off + V((0, 0, z0+.08)), a + d*((i+1)/n) + off + V((0, 0, z1-.12)), .030, None, "apole", "scaffold brace")
            if planks:
                with part(t0=T0+.016, d=.010, how="lay", t1=leave(z1)-.004, d1=.012): [bar(a - t*.10 + o*(.07+.115*q) + V((0, 0, z1-.05)), b + t*.10 + o*(.07+.115*q) + V((0, 0, z1-.05)), .105, .028, "aplank", "scaffold board") for q in range(3)]
    H = TC + 1.13
    for sx, sy in CORN: bay((sx*(TC-1.05), sy*H), (sx*(TC+1.05), sy*H), (0, sy), (2.0, 3.8, 5.5), 6.2); bay((sx*H, sy*(TC-1.05)), (sx*H, sy*(TC+1.05)), (sx, 0), (2.0, 3.8, 5.5), 6.2)
    for s, (o, a, b) in dict(l=((-1, 0), (-4.66, -2.1), (-4.66, 2.1)), r=((1, 0), (4.66, -2.1), (4.66, 2.1)), b=((0, 1), (-2.1, 4.66), (2.1, 4.66))).items(): bay(a, b, o, (2.0, 3.6), 4.2, 3)
    n = 12                                                              # a ring round the keep
    for lv, (z0, z1) in enumerate(((.42, 2.6), (2.6, 4.6), (4.6, 6.4))):
        r = 2.62; P = lambda i, z, q=r: V((CC[0] + q*C(i*360/n + 15), CC[1] + q*Sn(i*360/n + 15), z)); T0 = when(z1-2.0) - .012
        with part(t0=T0, d=.014, how="grow", t1=leave(z1)+.006, d1=.012, foot=(0, 0, z0)): [bar(P(i, z0), P(i, z1 + (.8 if lv == 2 else 0)), .050, None, "apole", "scaffold pole", (1, 0, 0)) for i in range(n)]
        with part(t0=T0+.010, d=.010, how="lay", t1=leave(z1), d1=.012): [bar(P(i, z1-.05), P(i+1, z1-.05), .042, None, "apole", "scaffold rail") for i in range(n)]; [box(.085, .085, .085, tuple(P(i, z1-.10)), "gold", 0, "scaffold clamp", rz=i*30+15) for i in range(n)]; [bar(P(i, z0+.1), P(i+1, z1-.15), .028, None, "apole", "scaffold brace") for i in range(lv, n, 3)]
        if lv:
            with part(t0=T0+.016, d=.010, how="lay", t1=leave(z1)-.004, d1=.012): [bar(P(i, z1-.02, r-.10-.12*q), P(i+1, z1-.02, r-.10-.12*q), .11, .028, "aplank", "scaffold board") for i in range(n) for q in range(2)]
# ── Feraldis: four black trunks on the towers, four chains, and the vat hanging between them over the fire ──
def ring_link(z, s=.30, w=.045, turn=0):
    """One link of a heavy chain lying along z."""
    h, k = s*.62, s*.32; R0 = [(0, h), (k*.8, h*.72), (k, 0), (k*.8, -h*.72), (0, -h), (-k*.8, -h*.72), (-k, 0), (-k*.8, h*.72)]; N = 8; v = []
    for y in (-w*.5, w*.5):
        for g in (1.0, .58): v += [(x*g, y, z + q*(g if abs(q) < h*.9 else 1 - w/h*1.0)) if not turn else (y, x*g, z + q*(g if abs(q) < h*.9 else 1 - w/h*1.0)) for x, q in R0]
    F = [(j, (j+1) % N, N+(j+1) % N, N+j) for j in range(N)] + [(2*N+(j+1) % N, 2*N+j, 3*N+j, 3*N+(j+1) % N) for j in range(N)] + [((j+1) % N, j, 2*N+j, 2*N+(j+1) % N) for j in range(N)] + [(N+j, N+(j+1) % N, 3*N+(j+1) % N, 3*N+j) for j in range(N)]
    obj("hoist chain", v, F, "firon", 0)
def fe_posts(tops, when, leave, L):
    """tops: (x, y, height). Each trunk goes up in three lengths, hooped with iron; a sheave and spikes at its head."""
    for k, (x, y, zt) in enumerate(tops):
        z = [.40, .40 + (zt-.4)*.36, .40 + (zt-.4)*.70, zt]; r = lambda q: .20 - .055*(q-.4)/(zt-.4)
        for i in range(3):
            T0 = when(i, k); more = dict(D=np.array([0, 0, 2.2]), ease=1, fade=.25)
            with part(t0=T0, d=.016, how="lay", t1=leave + .006*(2-i) + .003*k, d1=.014, more=more): pole((x, y, z[i]-.12), (x, y, z[i+1]), r(z[i]), r(z[i+1]), 9, "ftimber", "hoist trunk")
            with part(t0=T0+.014, d=.008, how="lay", t1=leave + .006*(2-i) + .003*k - .001, d1=.010): [cyl(r(q)+.020, .11, (x, y, q), "firon", 9, name="trunk hoop") for q in (z[i]+.06, z[i+1]-.24)]
        s = -1 if x > 0 else 1; o = V((-x, -y, 0)).normalized(); side = V((-o.y, o.x, 0))
        with part(t0=when(2, k)+.016, d=.010, how="lay", t1=leave + .003*k - .002, d1=.010): T = frame(V((x, y, zt-.10)) + o*.20, o, side); lathe([(.20, -.07), (.155, -.03), (.155, .03), (.20, .07)], 12, m="firon", T=T, name="hoist sheave", smooth=0); [bar(V((x, y, zt-.34)) + side*g*.10, V((x, y, zt+.02)) + side*g*.10 + o*.26, .07, None, "ftimber", "sheave cheek") for g in (-1, 1)]; [spike5((x + a*.10, y + b*.10, zt-.02), (a*.45, b*.45, 1), .42, .035) for a, b in CORN]
def fe_chain(k, zs, gone, t0, t1):
    """One chain of links; a link disappears over the sheave when the chain has become shorter than its place on it."""
    for i, z in enumerate(zs):
        with part(bone=f"chain{k}", t0=t0, d=.002, how="there", t1=min(t1, gone[i]), d1=.001): ring_link(z, turn=i % 2)
