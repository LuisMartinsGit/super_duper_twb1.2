"""The nine culture fortresses from fewer, heavier parts. Same plans, same silhouettes: rows of small things come in half the number and twice the size, thin lines are at least a hand thick."""
import sys, math, random, inspect; sys.path[:0] = ["<work>/age0", "<work>/shapes"]
import bpy, tx0, kit5, kit_fe, kit_ru, kits2, bkit, fort, mega, old5, types
SRC = "<work>/shapes/"
def patched(name, *ch):
    """A culture's own file with a few places changed: (old, new) pairs, each of which must be there."""
    t = open(SRC + name + ".py").read()
    for a, b in ch: assert a in t, (name, a[:60]); t = t.replace(a, b)
    m = types.ModuleType(name); m.__file__ = SRC + name + ".py"; sys.modules[name] = m; exec(compile(t, m.__file__, "exec"), m.__dict__); return m
al5 = patched("al5",
    ('for q in (zz-.119, zz+.085)]', 'for q in (zz+.085,)]'), ('cyl(PR*1.15, .034, (x, y, q), "gold", n, name="post ring")', 'cyl(PR*1.13, .060, (x, y, q), "gold", n, name="post ring")'), ('; cyl(PR*1.12, .030, (x, y, za), "gold", n, name="post ring")', ''),
    ('.84, .84, z2+.01, 5.86, .264, hip=.032)', '.84, .84, z2+.01, 5.86, .264, hip=.032); box(1.74, 1.74, .05, (*c, 5.80), "tile", 0, "roof crown")'))
fe5 = patched("fe5")
ru5 = patched("ru5", ("n = max(2, round(L_/.46)); [smerlon(", "n = max(2, round(L_/1.04)); [smerlon("))
from kit5 import *
MODS = [kit5, kit_fe, kit_ru, al5, fe5, ru5, kits2]; import kit_ol
O = {}
for m in (al5, fe5, ru5, kit_ru, kit_fe, kit5, kits2, bkit):
    for n in dir(m):
        if callable(getattr(m, n)) and n not in O: O[n] = getattr(m, n)
O["box"], O["cyl"], O["lathe"], O["tube"], O["annulus"], O["torus"] = (getattr(kit5, n) for n in ("box", "cyl", "lathe", "tube", "annulus", "torus"))
ORIG = {m: {n: getattr(m, n) for n in dir(m) if callable(getattr(m, n))} for m in MODS}; OWNER = {"kit5": ("rack ribs_on tiled_hip tiled_cone iris_roof pband lattice pipe valve gauge fan tank cloth flagpole red_col piston_col gear"), "kit_fe": "stake_row stake beam pole shroof quoins knobs strap shield links cresset slit5 wcloth standard spike5 tally bones barge", "kit_ru": "smerlon merlons5 merlon_circle corbels5 corbel_ring loop5 coursed dome5 sail5 awning5 drape5 tassel seam palm5 banner5 lantern5 pegs5 skyboat"}
for k_, ns_ in OWNER.items():
    for n in ns_.split(): O[n] = getattr(sys.modules[k_], n)
cnt = {}
def every(k, n): cnt[k] = cnt.get(k, -1) + 1; return cnt[k] % n == 0
def put(name, fn, mods=MODS):
    for m in mods:
        if hasattr(m, name): setattr(m, name, fn)
def wrap(name, nth=1, mods=MODS, **tr):
    """Calls the old part with some of its settings changed: number = factor, function = f(value)."""
    f = O[name]; sig = inspect.signature(f)
    def g(*a, **k):
        if nth > 1 and not every(name, nth): return None
        b = sig.bind(*a, **k); b.apply_defaults(); v = b.arguments
        for q, t in tr.items():
            if v.get(q) is not None: v[q] = t(v[q]) if callable(t) else max(1, round(v[q]*t)) if isinstance(v[q], int) and q in ("n", "bolts", "blades") else v[q]*t
        return f(*b.args, **b.kwargs)
    for m in mods:
        if ORIG.get(m, {}).get(name) is f: setattr(m, name, g)                 # only where this very part is used, not another of the same name
    return g
at_least = lambda lo, k=1.0: (lambda v: max(lo, v*k))
# ── small things by name: which go, which come in every second one, how much bigger ──
GONE = {"gauge tick", "needle", "clasp plate", "axle nut", "rivet", "stone cramp x", "tassel", "carpet fringe", "eye socket", "rib", "spine", "arm bone", "leg bone", "lantern bar", "tank stay", "gear spoke x", "bar knob", "glass bar", "lining band", "sling", "cell cap", "band end"}
HALF = {"bracket": 1.9, "bracket end": 1.9, "corbel": 1.8, "door stud": 1.9, "cramp bolt": 1.8, "bolt": 1.8, "iron spike": 1.7, "loose shingle": 1.0, "chain link": 1.0, "corner iron": 1.5, "beam end": 1.3, "proud stone": 1.5, "basket bar": 1.6, "iron dog": 1.6, "floor beam": 1.35, "mirror ray": 1.6, "corbel ring": 1.6}
LO = .062
def box_(w, d, h, p=(0, 0, 0), m="stone", *a, **k):
    nm = k.get("name") or (a[1] if len(a) > 1 else "box")
    if nm in GONE: return None
    s = HALF.get(nm)
    if s:
        if not every(nm, 2): return None
        z = h*s; p = (p[0], p[1], p[2] - (z-h)*(.5 if nm != "bracket" else .7)); return O["box"](w*s, d*(1.15 if nm in ("bracket", "corbel") else 1.4), z, p, m, *a, **k)
    if nm in ("lit window", "window", "lit slit"): return O["box"](w, d, h, p, m, *a, **k)
    lo = LO if nm not in ("window bar",) else .075; W, D_, H = max(w, lo), max(d, lo), max(h, lo) if h > .004 else h; return O["box"](W, D_, H, (p[0], p[1], p[2] - (H-h)/2), m, *a, **k)
put("box", box_)
def bar_(a, b, w, h=None, m="gold", name="bar", up=(0, 0, 1)):
    if name in GONE: return None
    if name in ("tile rib", "hip rib"): return O["bar"](a, b, w, h, m, name, up)
    if name in ("jib web", "coil bar", "mast brace", "basket bar") and not every(name, 2): return None
    h = h or w; return O["bar"](a, b, max(LO, w*1.35 if w < .12 else w*1.1), max(.045, h*1.35 if h < .12 else h*1.1), m, name, up)
put("bar", bar_)
def tube_(pts, r, m="trim", n=8, name="tube", *a, **k):
    if name in GONE: return None
    if name == "chain link" and not every(name, 2): return None
    f = lambda q: max(.034, q*1.5) if q < .06 else q*1.18; r = [f(q) for q in r] if isinstance(r, (list, tuple)) else f(r); return O["tube"](pts, r, m, n, name, *a, **k)
put("tube", tube_)
def cyl_(r, h, p=(0, 0, 0), m="stone", n=16, *a, **k):
    nm = k.get("name", ""); 
    if nm in GONE: return None
    if "r1" in k and k["r1"]: k["r1"] = max(.032, k["r1"]*1.5) if k["r1"] < .06 else k["r1"]*1.1
    return O["cyl"](max(.044, r*1.5) if r < .06 else r*1.10, max(h, .05) if h > .01 else h, p, m, n, *a, **k)
put("cyl", cyl_)
def lathe_(prof, n=24, p=(0, 0, 0), m="stone", *a, **k):
    nm = k.get("name", "lathe")
    if nm in GONE: return None
    s = HALF.get(nm)
    if s and not every(nm, 2): return None
    if s: prof = [(r*s, z*s) for r, z in prof]
    elif max(r for r, z in prof) < .13 and nm not in ("lantern", "shield boss"): prof = [(r*1.35, z*1.2) for r, z in prof]
    return O["lathe"](prof, n, p, m, *a, **k)
put("lathe", lathe_)
def torus_(c, R, r, T=None, m="brass", n=40, k=6, a0=0, a1=360, name="ring"): return O["torus"](c, R, max(.036, r*1.7), T, m, n, k, a0, a1, name)
put("torus", torus_)
def annulus_(c, r0, r1, h, *a, **k):
    if k.get("teeth"): k["teeth"] = max(6, round(k["teeth"]*(.42 if k["teeth"] > 24 else .60))); k["depth"] = k.get("depth", .05)*2.1
    return O["annulus"](c, r0, r1, h*1.35, *a, **k)
put("annulus", annulus_)
O["frus"] = al5.frus
def frus_(w0, d0, w1, d1, h, p, m="stone", *a, **k):
    nm = k.get("name") or (a[1] if len(a) > 1 else ""); return O["frus"](w0, d0, w1, d1, h*2.3 if nm == "merlon cap" else h, p, m, *a, **k)
al5.frus = frus_
# ── Alanthor ──
wrap("rack", h=1.7, tooth=2.4, pitch=3.1, t=1.7); wrap("ribs_on", step=2.4, r=2.3); wrap("tiled_hip", hip=1.6); wrap("tiled_cone", mid=lambda v: 0, rib=1.9); wrap("iris_roof", ribs=lambda v: 1)
wrap("pband", h=1.35, t=1.5); wrap("lattice", bars=lambda v: max(1, v//2), fr=1.55, deep=1.3); wrap("pipe", r=1.25, every=1.8, n=lambda v: v); wrap("valve", r=1.45); wrap("gauge", r=1.2); wrap("fan", blades=lambda v: 5)
wrap("tank", 2, h=1.25, r=1.5); wrap("cloth", w=1.16, wave=1.0); wrap("flagpole", w=1.45, l=1.12); wrap("red_col", r=1.28); wrap("piston_col", r=1.25); wrap("shell", n=lambda v: v)
wrap("merlon_row", n=lambda v: max(2, v//2), w=2.0, h=1.22, t=1.45, mods=[al5]); wrap("dome", n=lambda v: 10, tel=1.12, mods=[al5]); al5.PR = .175
def staple(p, rz, L=.46, up=True):
    if every("staple", 2): L *= 1.65; q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); w, h = (.15, L) if up else (L, .15); O["box"](w, .10, h, q(0, -.03, -h/2), "dkiron", 0, "stone cramp", rz=rz); [(O["box"](.26, .11, .22, q(e[0], -.032, e[1]-.11), "dkiron", 0, "cramp plate", rz=rz), O["lathe"]([(.065, 0), (.055, .05), (0, .06)], 6, m="gold", T=at(q(e[0], -.085, e[1]), rz=rz, rx=90), name="cramp bolt", smooth=0)) for s in (-1, 1) for e in [(0, s*(L/2-.06)) if up else (s*(L/2-.06), 0)]]
al5.staple = staple
# ── Feraldis ──
def stake_row(a, b, z, n, h=(.75, 1.10), r=(.062, .082), lean=8, seed=0, skip=(), m="ftimber"):
    L = math.dist(a, b); q = max(2, round(n*.52)); w = L/q/2*.93; return O["stake_row"](a, b, z, q, (h[0]*1.02, h[1]*1.04), (w*.92, w*1.05), lean, seed, (), m)
put("stake_row", stake_row); wrap("stake", sharp=.62, mods=[kit_fe, fe5])
wrap("beam", w=1.35, h=1.35); wrap("pole", r0=1.4, r1=1.4, mods=[kit_fe, fe5]); wrap("shroof", step=2.3, band=1.15, over=1.5); wrap("quoins", size=1.30); wrap("knobs", n=.55, size=lambda v: (v[0]*1.6, v[1]*1.6)); wrap("strap", w=1.6, t=2.0, bolts=lambda v: max(1, v//2))
wrap("shield", r=1.22); wrap("links", s=1.75, w=2.2); wrap("cresset", s=1.18); wrap("slit5", w=1.35); wrap("wcloth", w=1.18, wave=1.5); wrap("standard", w=1.3, l=1.05); wrap("spike5", L=1.15, r=1.6); wrap("tally", w=1.35, tick=1.25); wrap("bones", s=1.25); wrap("barge", w=1.35, t=1.7)
wrap("millwheel", spokes=lambda v: 6, rimw=1.5, th=1.1, mods=[fe5]) if "millwheel" in O else None
# ── Runai ──

def smerlon(p, rz, w=.34, h=.46, t=.20, m="rpale", cap=None):
    """Battlement with one shoulder instead of three, half as many of them, twice as wide."""
    w, h, t = w*2.05, h*1.20, t*1.55; q = w/2; T = at(tuple(p), rz=rz); kit_ru.slab([(-q, 0), (q, 0), (q, .52*h), (q*.50, .52*h), (q*.50, h), (-q*.50, h), (-q*.50, .52*h), (-q, .52*h)], t, T, m, .03, "stepped merlon", 0)
    if cap: O["box"](q*1.0+.06, t+.06, .05, tuple(T @ V((0, 0, h))), cap, 0, "merlon cap", rz=rz)
put("smerlon", smerlon); wrap("merlons5", pitch=2.25); wrap("merlon_circle", n=lambda v: max(5, round(v*.46)), skip=lambda v: ()); wrap("corbels5", pitch=2.0, w=1.9, h=1.1, out=1.1); wrap("corbel_ring", n=.55, w=1.8); wrap("loop5", w=1.35, frame_=1.7); wrap("coursed", h=1.25)
wrap("dome5", ribs=lambda v: max(6, round(v*.66)), rib=2.1); wrap("sail5", folds=lambda v: max(2, round(v*.6)), amp=1.5, hemw=1.6, tassels=lambda v: False); wrap("awning5", stripes=lambda v: 5 if v > 5 else 3, val=1.25); wrap("drape5", pleats=lambda v: 4); wrap("tassel", mods=[kit_ru, ru5]); put("tassel", lambda *a, **k: None)
wrap("seam", w=1.9, forks=lambda v: 1); wrap("palm5", fronds=lambda v: 7, s=1.12); wrap("banner5", w=1.2, wave=1.5); wrap("lantern5", s=1.35); wrap("pegs5", r=1.6); wrap("skyboat", gores=lambda v: 8 if v >= 10 else v); wrap("gateseal", w=1.15, mods=[ru5])
BU = dict(al=al5.A_al5, fe=fe5.A_fe5, ru=ru5.A_ru5)
def scene_(k, st, L):
    cnt.clear(); col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); begin(col); kit_fe.RW.seed(101); fort.MOVE.clear(); fort.FX.clear()
    if hasattr(kit_ru, "RW"): kit_ru.RW.seed(101)
    for n_ in ("growth", "grown", "trodden", "slits", "cracks"):
        if hasattr(old5, n_): setattr(old5, n_, lambda *a, **k: None)
    if st == "houseal": import al_house; al_house.house(L); return col                  # of the same parts, but not on the old fortress
    old5.ruin5(st); BU[st](L); return col
