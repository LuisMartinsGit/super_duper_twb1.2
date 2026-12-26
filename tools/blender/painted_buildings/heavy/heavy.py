"""The same buildings from fewer, heavier parts, the size the maps' own stones and rocks are built in.
Import after the kits: every kit part keeps its call, but answers with a thicker one, and rows of small things come in half the number."""
import sys, math, random; sys.path[:0] = ["<work>/age0", "<work>/shapes"]
import bpy, tx0
import kit_fe, kit_ol, kit0, kit5, kits2, old5, mega, fort, bkit, dug0
from kit_ol import *
import importlib, types
def patched(name, *ch):
    """A building's own file with a few places changed: (old, new) pairs, each of which must be there."""
    fn = "<work>/age0/" + name + ".py"; t = open(fn).read()
    for a, b in ch: assert t.count(a) == 1, (name, t.count(a), a[:60]); t = t.replace(a, b)
    m = types.ModuleType(name); m.__file__ = fn; sys.modules[name] = m; exec(compile(t, fn, "exec"), m.__dict__); return m
# the owner's colour on every side, also the back
patched("b_house", ('patch0(F_, .40, .30, .70, .66, W, 2, .125, "furm", turn=-16)', 'patch0(F_, .40, .30, .70, .66, W, 2, .125, "furm", turn=-16); patch0(F_, .215, .45, .92, .80, W, 5, .125, "pcl0p", turn=8)'), ('"fdark", (1, 1), 10, "inside of the wall", 0, 0, 3, flip=True)', '"daubm", (2.2, 1.9), 22, "inside of the wall", -.02, .015, 3, flip=True)'), ('box(1.02, .06, 1.98, (c[0], d+.42, .03), "fdark", 0, "dark room"); ', ''))          # inside, clay as outside: no black boards when it breaks
patched("b_barracks", ('box(2.44, .08, 2.7, (0, yf+.30, .02), "fdark", 0, "dark hall"); ', ''))
patched("b_lookout", ('mark((c[0]-s_-.12, c[1]+.04, zf+.78), (0, -1, 0), .74, 1.40, 4)', 'mark((c[0]-s_-.12, c[1]+.04, zf+.78), (0, -1, 0), .74, 1.40, 4); mark((c[0]+.06, c[1]+s_+.12, zf+.80), (-1, 0, 0), .74, 1.40, 6)'), ('log(p - V((.62, -.62, .34)), e, .040, .030, 6, name="signal boom")', 'log(p - V((.62, -.62, .34)), e, .085, .070, 7, name="signal boom")'))
patched("b_vault", ('patch0(F1, .24, .46, .82, .72, W, 2, .122, "ahide", turn=-10)', 'patch0(F1, .24, .46, .82, .72, W, 2, .122, "ahide", turn=-10); patch0(F2, .42, .50, 1.25, .95, W, 3, .122, "pcl0p", turn=7)'))
patched("b_palisade", ('mark((tc, -1.36, 2.46), (1, 0, 0), .84, 1.72, 2);', 'mark((tc, -1.36, 2.46), (1, 0, 0), .84, 1.72, 2); mark((-tc, 1.36, 2.46), (-1, 0, 0), .84, 1.50, 4); mark((tc, 1.36, 2.46), (-1, 0, 0), .84, 1.50, 5);'), ('@building("palhub",', 'def shields(): group("Shields"); pshield((0, -.20, 1.50), 0, .30, 4); pshield((0, .20, 1.50), 180, .30, 4)\n@building("palhub",'), ('    moss(.44, 14)\n@building("palgate"', '    group("Shields"); [pshield(tuple(pc((0, 0), a, 1.89, 1.72)), a+90, .30, -5) for a in (45, 135, 225, 315)]\n@building("palgate"'))
B = [importlib.import_module("b_" + n) for n in ("house", "barracks", "lookout", "temple", "vault", "palisade", "gatherer", "ironpit", "veilpit")]
b_barracks = B[1]; MODS = [kit_ol, kit0, old5, dug0] + B
O = {n: getattr(kit0, n) for n in dir(kit0) if callable(getattr(kit0, n))}; O.update({n: getattr(old5, n) for n in dir(old5) if callable(getattr(old5, n)) and n not in O})
def put(name, fn):
    for m in MODS:
        if hasattr(m, name): setattr(m, name, fn)
TH = lambda r: r*1.42 + .012 if r < .10 else r*1.28
cnt = {}
def every(name, k): cnt[name] = cnt.get(name, -1) + 1; return cnt[name] % k == 0
def log(a, b, r=.09, r1=None, n=7, m="alog", name="log", cap=True):
    r1 = r*.86 if r1 is None else r1; k = 1.0 if name in ("rung", "dart shaft", "peg", "fire log") else 1; return kit_fe.pole(a, b, TH(r)*k, TH(r1)*k, max(6, n), m, name, cap)
put("log", log); put("logend", lambda p, d, r, m="apale": O["logend"](p, d, TH(r), m))
def tube(pts, r, m="trim", n=8, name="tube", cap=True, flat=1.0, up=None, smooth=40): r = r if name == "palisade trunk" else [q*1.5 for q in r] if isinstance(r, (list, tuple)) else r*(1.6 if m in ("arope", "rope") else 1.6 if r < .03 else 1.25); return bkit.tube(pts, r, m, n, name, cap, flat, up, smooth)
put("tube", tube)
def torus(c, R, r, T=None, m="brass", n=40, k=6, a0=0, a1=360, name="ring"): return kits2.torus(c, R*1.04, r*1.9, T, m, n, k, a0, a1, name)
put("torus", torus)
put("lash", lambda p, d, r, h=.11, n=7, turns=3: O["lash"](p, d, TH(r), h*1.45, n, 2))
put("stake", lambda p, d, L, r, seed=0, m="ftimber", tip="fpale", n=6, sharp=3.2: kit_fe.stake(p, d, L, r*1.75, seed, m, tip, n, 1.9))
def pales(a, b, z, n, h=(.8, 1.15), r=(.060, .085), lean=7, seed=0, skip=(), rail=.45, m="alog", zf=None):
    """Half as many stakes, twice as thick: they still stand shoulder to shoulder."""
    L = math.dist(a, b); w = 2*sum(r)/2; full = min(1.0, n*w/L*1.04); q = max(2, round(n*.50)); R_ = L*full/q/2; return O["pales"](a, b, z, q, (h[0]*1.02, h[1]*1.05), (R_/1.75*.92, R_/1.75*1.08), lean, seed, (), rail if isinstance(rail, (int, float)) or rail is None or len(rail) < 2 else rail, m, zf)
put("pales", pales)
put("boards", lambda a, b, z, h=(.80, 1.12), w=(.15, .24), seed=0, t=.035, m="aplank", lean=0, tip=.6, rails=(.22, .72), gap=.012: O["boards"](a, b, z, h, (w[0]*2.1, w[1]*2.1), seed, t*2.0, m, lean, tip, rails, .02))
put("gable", lambda E, y0, y1, x, ze, zr, m="aplank", t=.035, seed=0, w=(.16, .25), axis="x", z0=0.0, skip=lambda u: False, name="gable board": O["gable"](E, y0, y1, x, ze, zr, m, t*1.8, seed, (w[0]*2.1, w[1]*2.1), axis, z0, skip, name))
def panel(a, b, z0, z1, m="wattlem", tex=(.95, .66), t=.05, name="woven wall", lean=0.0, z1b=None): return kit_ol.boards(a[:2] if len(a) > 2 else a, b[:2] if len(b) > 2 else b, z0, ((z1-z0)*.90, (z1-z0)*1.06), (.17, .26), int(abs(a[0]*31 + a[1]*17)) % 97, .04, "aplank", 0, .4, (.3, .78))
put("panel", panel)
def deck0(c, w, d, z, rz=0, seed=0, t=.045, over=.06, joists=True, m="aplank"):
    R = random.Random(seed*3 + 4); T = at((c[0], c[1], z), rz=rz); y = -d/2; t *= 1.5
    while y < d/2 - .06: h = min(R.uniform(.34, .50), d/2-y); h = d/2-y if d/2-y-h < .18 else h; e = R.uniform(-over, over); grain(obj("deck plank", [(sx*(w/2) + e, y + (h-.02)*sy, zz + R.uniform(-.008, .008)) for zz in (0, t) for sx, sy in ((-1, 0), (1, 0), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m if R.random() < .75 else "aplankd", 0, T=T), T.to_3x3() @ V((1, 0, 0))); y += h
    if joists: [log(T @ V((x, -d/2-.14, -.095)), T @ V((x, d/2+.14, -.095)), .070, n=6, name="joist") for x in (-w*.34, w*.34)]
put("deck0", deck0)
put("ladder0", lambda a, b, w=.36, side=None, r=.030, pitch=.27: O["ladder0"](a, b, w*1.12, side, r*1.05, pitch*1.45))
def straw(S_, W, nu, nc, t=.10, seed=0, closed=False, over=.30, wild=.045, lump=.030, m="thatchm", name="thatch", rep=1.1, stalks=26, drop_=.10, eave=.14):
    """Thick coats of straw: few courses, each a hand and a half deep, soft lumps on top and a fringe of straw ends along the lip."""
    R = random.Random(seed*11 + 3); big = max(3 if not closed else 6, round(W[0]/.80)); per = 6; nu = big*per; nc = max(2, round(nc*.50)); t = t*1.80; cn = nu if closed else nu+1; W1 = max(W[1], .1)
    for j in range(nc):
        lo = [R.uniform(-1, 1) for _ in range(big+1)]; lo[-1] = lo[0] if closed else lo[-1]; sm = lambda i, A: (lambda q, f: A[q]*(1-f*f*(3-2*f)) + A[min(q+1, big)]*f*f*(3-2*f))(min(i//per, big-1), i/per - min(i//per, big-1)); l2 = [R.uniform(-1, 1) for _ in range(big+1)]; l2[-1] = l2[0] if closed else l2[-1]
        jag = [sm(i, l2)*.060 + ((.034 if i % 2 else -.034) + R.uniform(-.020, .020)) for i in range(cn)]; lp = [sm(i, lo)*.045 for i in range(cn)]; vb, vt = (j - (over*.9 if j else eave))/nc, (j+1.05)/nc; off = R.uniform(0, 1); v, uv = [], []
        for q, (k, th, vv) in enumerate(((0.0, .015, 0.0), (.40, .66*t, .40), (.80, t, .80), (1.0, .52*t, .97), (.96, -.015, 1.0))):
            for i in range(cn): u = i/nu; a = vt + (vb-vt)*k + ((jag[i] if q > 2 else sm(i, l2)*.060)/W1 if q > 1 else 0); p, n = S_(u, a); v.append(p + n*(th + (lp[i] if 0 < q < 4 else 0)) - V((0, 0, drop_*(j == 0)*(q > 1)*.6))); uv.append((u*W[0]/rep + off, vv))
        cuts = [0]
        while cuts[-1] < nu: cuts.append(min(nu, cuts[-1] + per*R.choice((2, 2, 3))))
        if len(cuts) > 2 and cuts[-1]-cuts[-2] < per: cuts.pop(-2)
        for c0, c1 in zip(cuts, cuts[1:]):
            sh = R.uniform(-.015, .025); w_ = c1-c0+1; v2, uv2 = [], []
            for q in range(5):
                for i in range(c0, c1+1): k = q*cn + i % cn; n = S_(min(1, i/nu), max(0, min(1, vt)))[1]; v2.append(v[k] + n*sh*(q > 0)); uv2.append((i/nu*W[0]/rep + off, uv[k][1]))
            f = [(q*w_+i, q*w_+i+1, (q+1)*w_+i+1, (q+1)*w_+i) for q in range(4) for i in range(w_-1)] + [tuple(q*w_ + (w_-1) for q in range(5)), tuple(q*w_ for q in reversed(range(5)))]; mid_ = 2*w_ + w_//2; fn_ = (v2[mid_+1]-v2[mid_]).cross(v2[mid_+w_]-v2[mid_]); f = f if fn_.dot(S_(min(1, (c0+w_//2)/nu), max(0, min(1, (vt+vb)/2)))[1]) > 0 else [tuple(reversed(q)) for q in f]; uvobj(name, v2, f, uv2, m if R.random() < .84 else "thatchd", None, 40)
put("straw", straw)
put("roll0", lambda P, r, seed=0, m="thatchm", wraps=.55, name="straw roll", seg=12: O["roll0"](P, r*1.5, seed, m, wraps*1.9, name, max(4, round(seg*.8))))
put("weigh", lambda F_, us, vs=(.92, .02), t=.135, seg=8, seed=0, stone=.085, hang=.24, lim=None: O["weigh"](F_, list(us)[::2], vs, t*1.85, seg, seed, stone*1.8, hang*1.1, lim))
kit_ol.HIDE = ((-.46, -.42), (-.24, -.46), (0, -.43), (.24, -.47), (.45, -.41), (.48, -.14), (.44, .12), (.49, .38), (.26, .45), (.04, .41), (-.20, .47), (-.44, .40), (-.49, .12), (-.43, -.14))
put("patch0", lambda S_, u, v, w, h, W, seed=0, t=.13, m="ahide", pegs=True, turn=0: O["patch0"](S_, u, v, w*1.12, h*1.12, W, seed, t*1.95, m, False, turn))
put("crossed", lambda p, d, L=.62, r=.026, spread=.32, seed=0: O["crossed"](p, d, L*1.25, r*1.35, spread*1.15, seed) if every("crossed", 2) else None)
put("pshield", lambda p, rz=0, r=.30, tilt=0, roll=0, m="pshield0": O["pshield"](p, rz, r*1.32, tilt, roll, m))
put("flintspear", lambda a, b, r=.017, head=.20, tie=True: O["flintspear"](a, b, r*1.7, head*1.6, tie) if every("spear", 2) else None)
put("stoneaxe", lambda p, d, up, L=.62, s=1.0: O["stoneaxe"](p, d, up, L*1.3, s*1.6))
put("flintdart", lambda *a, **k: None)
put("firewood", lambda p, rz=0, n=(4, 3, 2), L=.62, r=.062, seed=0: O["firewood"](p, rz, tuple(max(1, x-1) for x in n[:-1]) or (2, 1), L*1.05, r*1.45, seed))
put("cresset", lambda p, s=1.0, W=20, seed=0, n=4: kit_fe.cresset(p, s*1.22, W, seed, n))
put("mark", lambda o, side, w, h, seed=0, bar_=True, m="pban0", wave=.045: O["mark"](o, side, w*1.16, h*1.10, seed, bar_, m, wave))
put("basket0", lambda p, r=.17, h=.24, seed=0, fill="gdry": O["basket0"](p, r*1.35, h*1.35, seed, fill)); put("wickers", lambda p, r=.20, h=.30, fill=None, seed=0, m="awicker": O["wickers"](p, r*1.3, h*1.3, None, seed, "aplank"))
put("yard", lambda hx, hy, seed=0, h=.05, m="trodm", n=40, sq=4.2, green=0, pebbles=8, straw_=0, keep=lambda x, y: True, amp=.13: O["yard"](hx, hy, seed, h, m, n, sq, 0, 0, 0, keep, amp))
for n_ in ("moss", "overgrow", "less_moss", "strewn", "grass", "crack", "cracks", "slits", "growth", "grown", "trodden", "tuft"): put(n_, lambda *a, **k: None)
put("rubble", lambda c, n, spread, seed, size=(.14, .42), keep=lambda x, y: True, lim=4.85: mega.rubble(c, max(2, round(n*.45)), spread, seed, (size[0]*1.5, size[1]*1.3), keep, lim))
def bar(a, b, w, h=None, m="gold", name="bar", up=(0, 0, 1)): return kit5.bar(a, b, max(w*1.5, .036), max(h*1.5, .036) if h else None, m, name, up)
kit_fe.bar = bar; put("bar", bar)
def logwall(a, b, z0, z1, r=.115, seed=0, over=.16, m="atrunk", ends=(1, 1), skip=None):
    R = random.Random(seed*3 + 1); r = .195; A, B_ = V((*a, 0)), V((*b, 0)); d = (B_-A).normalized(); n = round((z1-z0)/(2*r*.90)); h = (z1-z0)/n
    for i in range(n): z = z0 + h*(i+.5); e0, e1 = (over + R.uniform(-.06, .08) if e else 0 for e in ends); q = r/1.28; kit0.trunk(A - d*e0 + V((0, 0, z)), B_ + d*e1 + V((0, 0, z + R.uniform(-.015, .015))), q*R.uniform(.95, 1.06), q*R.uniform(.90, 1.03), 8, m if R.random() < .7 else "atrunkd", "wall log", ends=ends)
b_barracks.logwall = logwall
def scene_(k, st, L):
    import dump0, set0, ruins, states
    cnt.clear()
    if st in set0.SET: c = _old_scene()(k, st, L); st == "palsection" and sys.modules["b_palisade"].shields(); return c
    col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); kit0.begin(col); kit_fe.RW.seed(101); fort.MOVE.clear(); fort.FX.clear(); old5.ruin5(st); st == "age0" and old5.A0_5(L); return col
_os = None
def _old_scene():
    global _os
    if _os is None: import dump0; _os = dump0.scene
    return _os
