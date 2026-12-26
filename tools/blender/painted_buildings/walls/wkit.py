"""Parts of the Alanthor stone wall, made with the Fortress's own kit (kit5 as heavy5 makes it heavier). Metres, z up; x runs along the wall, both faces (-y and +y) are the same."""
import sys
sys.path[:0] = [p for p in ("<work>/shapes", "<work>/heavy", "<work>/age0") if p not in sys.path]
import heavy5 as H5                                                    # puts the heavier parts into kit5 and al5
from kit5 import *
import al5, fort
from fort import fit, mover, along, slab_wall, octo
O = H5.O                                                               # the parts as they were, at exactly the size asked for
DECK = 6.0                                                             # the walk of level 3 (AlanthorWall.DeckHeight)
WALK = 1.62                                                            # half the walk between the parapets (AlanthorWall.DeckHalfWidth)
class Prof:
    """How a slanted wall narrows on its way up: half its depth at the foot and at the top, how high, and how much of the slant lies near the foot (1 = straight)."""
    def __init__(s, foot, top, high, pw=1.0, z0=0.): s.f, s.t, s.h, s.pw, s.z0 = foot, top, high, pw, z0
    def __call__(s, z): return s.t + (s.f-s.t)*max(0., 1-(z-s.z0)/s.h)**s.pw
    def lean(s, z, h): return math.degrees(math.atan2(s(z)-s(z+h), h))
SIDES2 = ((-1, 0), (1, 180))                                           # (which way the face looks along y, how far its parts are turned)
RIM = 1/math.cos(math.pi/8)                                            # from the flat of an octagon to its corner
# Which way a piece lies from the middle of a hub, or how far along a section: the game leaves some of them out where another wall arrives (_Gaps in TWBPaintedBuilding.hlsl)
GAP = {}
def gaps(names_before, b):
    """Every piece made since then can be left out by the game: b is its place, 0..59."""
    for o in ctx_objects():
        if o.name not in names_before: o["gap"] = int(b) % 60
def ctx_objects(): return (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects
class gap:
    """with gap(b): what is made inside can be left out as number b (0..59)."""
    def __init__(s, b): s.b = b
    def __enter__(s): s.was = {o.name for o in ctx["col"].all_objects}
    def __exit__(s, *a): [o.__setitem__("gap", int(s.b) % 60) for o in ctx["col"].all_objects if o.name not in s.was]
# The pieces of a hub that make way for a wall, by number: half parapets, merlons, columns, doors, banners (PaintedWallGaps.cs knows their directions)
HALF_N, MERLON_N, COLUMN_N, DOOR_N, BANNER_N = (lambda i: i % 16), (lambda i: 16 + i % 8), (lambda i: 24 + i % 8), (lambda i: 32 + i % 4), (lambda i: 36 + i % 4)
spot = lambda x: min(59, max(0, int((x + 1.5)/3*60)))                  # number of a piece at x of a section
def band(x0, x1, y, z, g, h=.17, t=.05, clasp=False): a, b = (x0, x1) if g < 0 else (x1, x0); pband((a, g*y), (b, g*y), z, h, t, clasp)
def stone(w, d, h, p, seed, m="wstone", name="wall stone", rz=0, rx=0, chips=1, worn=.045, wear=.024): return fit(w, d, h, p, seed, m, name, rz, chips=chips, worn=worn, wear=wear, rough=.010, taper=1.0, rx=rx)
def cuts(x0, x1, n, R, jig=.16): return [x0] + [x0 + (x1-x0)*(i + R.uniform(-jig, jig))/n for i in range(1, n)] + [x1]
def under(x0, x1, hy, deep, seed=0, ends=(0, 0), L=1.3, m="mega"):
    """The wall goes on under the ground, flush at its ends so that sections meet."""
    group("Underground base"); R = random.Random(seed+40); n = max(1, round(deep/.62)); h = (deep-.06)/n; box(x1-x0, 2*hy-.36, deep-.10, ((x0+x1)/2, 0, -deep), "megadark", 0, "base core")
    for j in range(n):
        for g, rz in SIDES2:
            us = cuts(x0, x1, max(1, round((x1-x0)/L)), R, .12); [stone(b-a-.012, .34, h-.012, ((a+b)/2, g*(hy-.17), -.06-h*(j+1)), seed*50 + j*20 + q*2 + (g > 0), m, "base stone", rz, 0, 0, .03, .016) for q, (a, b) in enumerate(zip(us, us[1:]))]
        for e, x in ((0, x0), (1, x1)):
            if ends[e]: [stone(.34, w-.012, h-.012, (x + (.17 if e == 0 else -.17), y, -.06-h*(j+1)), seed*50 + 400 + j*7 + i, m, "base stone", 0, 0, 0, .03, .016) for i, (y, w) in enumerate(((-hy*.5, hy), (hy*.5, hy)))]
def rows(H, h0, k=.94):
    """Courses that get lower on the way up."""
    n = max(1, round(H/(h0*(1+k**(H/h0))/2))); q = [k**i for i in range(n)]; return [H*v/sum(q) for v in q]
def core(prof, zs, wx, grp_x=0., c=(0, 0), inn=.32):
    """Dark rubble behind the stones."""
    for z, z1 in zip(zs, zs[1:]): a, b = prof(z)-inn, prof(z1)-inn; wa, wb = (wx(z), wx(z1)) if callable(wx) else (wx, wx); frus(wa, 2*a, wb, 2*b, z1-z, (c[0]+grp_x, c[1], z), "megadark", 0, "wall heart")
def course(p0, p1, y, z, h, lean, n, R, seed, d=.46, rz=0, m=("wstone", "ashlar"), nm="wall stone", chips=1, axis="x"):
    """A row of stones on one leaning face, from p0 to p1 along it; y: where its foot is."""
    us = cuts(p0, p1, n, R); c = math.cos(math.radians(lean)); sg = {0: -1, 180: 1, 90: 1, -90: -1}[rz]
    for q, (a, b) in enumerate(zip(us, us[1:])):
        t = (a+b)/2; o = sg*(y - d/2*c); pos = (t, o, z) if axis == "x" else (o, t, z); stone(b-a-.018, d, h/c-.014, pos, seed + q, m[0] if R.random() < .72 else m[1], nm, rz, -lean, chips if q % 2 else chips+1)
def body(x0, x1, prof, hs, seed=0, grp="Wall courses", L=1.3, flip=0, m=("wstone", "ashlar")):
    """The curtain's masonry: slanted courses on both faces round a rubble heart."""
    group(grp); R = random.Random(seed*7 + 3); z = prof.z0; zs = [z]
    for j, h in enumerate(hs):
        n = max(1, round((x1-x0)/L)) + (1 if (j + flip) % 2 and x1-x0 > 1.6 else 0)
        for g, rz in SIDES2: course(x0, x1, prof(z), z, h, prof.lean(z, h), n, R, seed*60 + j*12 + (g > 0)*6, rz=rz, m=m)
        z += h; zs.append(z)
    core(prof, zs[::2] + ([zs[-1]] if len(zs) % 2 == 0 else []), x1-x0-.004, (x0+x1)/2); return z
def rbase(x0, x1, prof, hs, seed=0, flare=(0, 0), grp="Tower courses", L=1.15, Ls=1.25, sides=(1, 1), m=("wstone", "ashlar"), pwx=None):
    """A slanted base with four faces: x0, x1 at its top, flare: how far the foot reaches out at either end. sides: which ends are built."""
    group(grp); R = random.Random(seed*11 + 7); H = prof.h; px = [Prof(f, 0., H, pwx or prof.pw, prof.z0) for f in flare]; z = prof.z0; zs = [z]
    for j, h in enumerate(hs):
        a, b = x0 - px[0](z), x1 + px[1](z); a1, b1 = x0 - px[0](z+h), x1 + px[1](z+h); n = max(1, round((b-a)/L)) + (j % 2 if b-a > 2 else 0)
        for g, rz in SIDES2: course((a+a1)/2, (b+b1)/2, prof(z), z, h, prof.lean(z, h), n, R, seed*70 + j*20 + (g > 0)*7, rz=rz, m=m)
        w = (prof(z)+prof(z+h))/2 - .02; k = max(1, round(2*w/Ls)) + (j+1) % 2
        for e, (rz, x) in enumerate(((-90, -a), (90, b))):
            if sides[e]: course(-w, w, x, z, h, px[e].lean(z, h), k, R, seed*70 + 500 + j*14 + e*7, rz=rz, axis="y", m=m)
        z += h; zs.append(z)
    q = zs[::2] + ([zs[-1]] if len(zs) % 2 == 0 else []); [frus(x1-x0+px[0](u)+px[1](u)-.6*sides[0]*.5-.6*sides[1]*.5, 2*prof(u)-.64, x1-x0+px[0](v)+px[1](v)-.6*sides[0]*.5-.6*sides[1]*.5, 2*prof(v)-.64, v-u, ((x0+x1)/2 + (px[1]((u+v)/2)-px[0]((u+v)/2))/2 + (sides[0]-sides[1])*.15, 0, u), "megadark", 0, "wall heart") for u, v in zip(q, q[1:])]; return z
def drum(prof, hs, seed=0, grp="Tower courses", c=(0, 0), d=.46, m=("wstone", "ashlar"), nm="wall stone", k2=1.7):
    """Eight slanted faces; prof: from the middle to the flat of a side."""
    group(grp); R = random.Random(seed*7 + 5); z = prof.z0; zs = [z]
    for j, h in enumerate(hs):
        lean = prof.lean(z, h); y = prof(z); w = (prof(z)+prof(z+h))*math.tan(math.pi/8); q_ = math.cos(math.radians(lean))
        for s in range(8):
            a = 45*s; k = max(1, round(w/k2)) + (j + s) % 2; us = cuts(-w/2, w/2, k, R, .2)
            for q, (u, v) in enumerate(zip(us, us[1:])): t = (u+v)/2; o = y - d/2*q_; stone(v-u-.016, d, h/q_-.014, (c[0] + o*C(a) - t*Sn(a), c[1] + o*Sn(a) + t*C(a), z), seed*70 + j*31 + s*3 + q, m[0] if R.random() < .72 else m[1], nm, a+90, -lean, 1 if (j+q+s) % 3 else 2)
        z += h; zs.append(z)
    octo(c, [(prof(u)-.32, u) for u in zs[::2]] + [(prof(zs[-1])-.32, zs[-1]), (0, zs[-1])], "megadark", "wall heart"); return z
def ring8(prof, m, name, c=(0, 0)): return octo(c, prof, m, name)      # an eight-sided ring, by its flats
def side8(k, ap, z, u=0., out=0., c=(0, 0)): a = 45*k; return (c[0] + (ap+out)*C(a) - u*Sn(a), c[1] + (ap+out)*Sn(a) + u*C(a), z), a+90      # a place on side k of an octagon, and how far its parts are turned
def corners8(r, c=(0, 0)): return [(c[0] + r*C(22.5+45*k), c[1] + r*Sn(22.5+45*k), 22.5+45*k) for k in range(8)]
def rpost(x, y, z1, r=.165, n=12, z0=.02, foot=True, bands=None, rz=0, cap=True):
    """Thick red post that stands on the ground, as at the corners of the Fortress: stone foot, black band and gold ring near both ends, gold cap."""
    za = z0
    if foot: O["lathe"]([(r*1.55, z0), (r*1.55, z0+.16), (r*1.25, z0+.25)], n, (x, y, 0), "stone2", name="post foot", smooth=0, rz=rz); za = z0+.23
    O["cyl"](r, z1-za, (x, y, za), "red", n, name="lacquer post")
    for zz in (bands if bands is not None else ((z0+.62, z1-.40) if foot else (z1-.40,))): O["cyl"](r*1.07, .17, (x, y, zz-.085), "black", n, name="post band"); O["cyl"](r*1.18, .062, (x, y, zz+.075), "gold", n, name="post ring")
    if cap: O["cyl"](r*1.26, .070, (x, y, z1-.070), "gold", n, name="post cap")
def knob(x, y, z, r=.13): O["lathe"]([(r*1.05, 0), (r*1.05, .05), (r*.55, .08), (r*.95, .17), (r*.80, .27), (r*.28, .33), (0, .42)], 8, (x, y, z), "gold", name="finial", smooth=0)
def gable(x0, x1, y1, z0, z1, step=.30, pitch=.13, plates=True, ridge=True, n=1, rim=None):
    """Tiled roof along the wall: gold toothed eaves, cover tiles, a ridge. Its ends are closed with plaster, to be seen when a neighbour is gone."""
    for g in (-1, 1):
        a, b = (x0, x1) if g < 0 else (x1, x0); E0, E1, T0, T1 = V((a, g*y1, z0)), V((b, g*y1, z0)), V((a, g*.03, z1)), V((b, g*.03, z1)); poly([E0, E1, T1, T0], "tile", "tile roof", .06); ribs_on(E0, E1, T0, T1, step); rack(E0 + V((0, g*.025, .03)), E1 + V((0, g*.025, .03)), pitch=pitch)
        if rim: u0, u1 = rim; nr = V((0, g*(z1-z0), y1)).normalized()*.022; poly([E0.lerp(T0, u0)+nr, E1.lerp(T1, u0)+nr, E1.lerp(T1, u1)+nr, E0.lerp(T0, u1)+nr], "player", "roof band", .02)
    if ridge: bar(V((x0, 0, z1+.04)), V((x1, 0, z1+.04)), .17, .16, "tilep", "roof ridge")
    if plates: [poly([(x + e*.012, -y1+.10, z0-.03), (x + e*.012, y1-.10, z0-.03), (x + e*.012, 0, z1-.07)][::e], "cream", "gable plate", .05) for e, x in ((1, x0), (-1, x1))]
def eave_beam(x0, x1, y, z, n=4, out=.13, w=.15):
    """Red beam under the eave with gold-headed brackets."""
    for g, rz in SIDES2:
        bar(V((x0, g*y, z)), V((x1, g*y, z)), w, .17, "red", "eave beam")
        for i in range(n): x = x0 + (x1-x0)*(i+.5)/n; O["box"](.12, .34, .13, (x, g*(y+out), z+.03), "redd", 0, "bracket", rz=rz); O["box"](.13, .05, .14, (x, g*(y+out+.17), z+.025), "gold", 0, "bracket end", rz=rz)
def main_pipe(x0, x1, y, z, r=.060, m="brass", at_=(-.5, .5), clip=True, both=True):
    """The aether main that runs along the wall, flush from section to section."""
    for g, rz in SIDES2 if both else SIDES2[:1]:
        O["tube"]([(x0, g*y, z), (x1, g*y, z)], r, m, 8, "pipe", cap=True)
        for x in at_: O["tube"]([(x-.040, g*y, z), (x+.040, g*y, z)], r*1.6, "dkiron", 8, "flange", smooth=0); clip and O["box"](.10, .16, .10, (x, g*(y-.09), z-.05), "dkiron", 0, "pipe clip", rz=rz)
def disc_shield(p, rz, r=.34, tilt=8, m="player", n=12):
    """The shields that give the third level its name: the owner's enamel in a gold rim round a boss of aether."""
    T = at(p, rz=rz, rx=90-tilt); O["lathe"]([(r*.95, 0), (r*.95, .045), (r*.34, .10)], n, m=m, T=T, name="shield plate", smooth=0); O["torus"](None, r*.96, .052, T @ Matrix.Translation((0, 0, .045)), "gold", n, 5, name="shield rim"); O["lathe"]([(r*.40, .080), (r*.40, .125), (r*.26, .15)], 8, m="gold", T=T, name="shield boss", smooth=0); O["lathe"]([(r*.25, .145), (r*.15, .19), (0, .20)], 8, m="aether", T=T, name="shield eye", smooth=0)
def hoop(prof, m, name, n=8, rz=22.5, c=(0, 0), k=RIM, smooth=0):
    """A ring whose section is the closed line prof (radius, height): nothing closes its middle. k: from the radii given to the corners."""
    P = [(r*k*C(rz + 360*i/n) + c[0], r*k*Sn(rz + 360*i/n) + c[1], z) for r, z in prof for i in range(n)]; q = len(prof); return obj(name, P, [(j*n + i, j*n + (i+1) % n, (j+1) % q*n + (i+1) % n, (j+1) % q*n + i) for j in range(q) for i in range(n)], m, smooth)
def open_ring(r0, z0, r1, z1, m, name, n=12, rz=15, c=(0, 0), t=.03): hoop([(r0, z0), (r1, z1), (r1, z1-t), (r0, z0-t)], m, name, n, rz, c, 1.)      # an enamel ring on a roof that is open in its middle
def aether_drop(p, h=.34, r=.105, W=0, claw=True, n=8):
    """A drop of aether in gold claws."""
    x, y, z = p; O["lathe"]([(r*.95, 0), (r*1.10, .05), (r*.55, .10)], n, p, "gold", name="lamp seat", smooth=0); O["lathe"]([(r*.45, .08), (r, .08+h*.36), (r*.82, .08+h*.64), (0, .08+h)], n, p, "aether", name="post lamp", smooth=0)
    if claw: [O["tube"]([(x + r*.9*C(a), y + r*.9*Sn(a), z+.03), (x + r*1.45*C(a), y + r*1.45*Sn(a), z+.08+h*.36), (x + r*.75*C(a), y + r*.75*Sn(a), z+.08+h*.86)], [r*.28, r*.27, r*.14], "gold", 4, "lamp claw", smooth=0) for a in (45, 135, 225, 315)]
    if W: lamp((x, y, z+.08+h*.5), "aether", W, .2)
def coils(c, r, z0, z1, n, t=.05, m="copper", seg=16): [O["torus"]((*c, z0 + (z1-z0)*i/max(1, n-1)), r, t, m=m, n=seg, k=5, name="coil") for i in range(n)]
def ground_door(p, rz, w=.84, h=1.58, lit="aether", deep=.34):
    """Small arched door at the foot of a tower: the way up to the walk. p: the middle of its sill, on the plane of its leaf; deep: how far its porch reaches back into the slanted wall."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); r = w/2; R = r+.17; arch = [(-r, 0), (r, 0), (r, h-r)] + [(r*C(a), h-r + r*Sn(a)) for a in range(30, 180, 30)] + [(-r, h-r)]; m = deep/2-.045
    [O["box"](.17, deep, h-r, q(s*(r+.085), m, 0), "ashlar", 0, "door frame", rz=rz) for s in (-1, 1)]
    for a in range(0, 180, 36): b = a+34.5; slab_([(r*C(a), h-r + r*Sn(a)), (R*C(a), h-r + R*Sn(a)), (R*C((a+b)/2), h-r + R*Sn((a+b)/2)), (R*C(b), h-r + R*Sn(b)), (r*C(b), h-r + r*Sn(b))], deep, at(q(0, m, 0), rz=rz), "ashlar", "door frame")
    slab_(arch, .10, at(q(0, .05, .02), rz=rz), "red", "door leaf"); [O["box"](w-.04, .05, .10, q(0, .005, z), "gold", 0, "door strap", rz=rz) for z in (.24, h-r-.08)]; T = at(q(0, -.0, h*.50), rz=rz, rx=90); O["lathe"]([(.15, 0), (.15, .03), (.10, .045)], 8, m="gold", T=T, name="lock ring", smooth=0); O["lathe"]([(.095, .03), (0, .055)], 8, m=lit, T=T, name="lock light", smooth=0)
def slab_(P, t, T, m, name): return slab(P, t, T, m, 0, name, 0)
def coping(x0, x1, z, y0, y1, h=.14, m="stone2", name="string course"): slab_wall((x0, -y1), (x1, -y1), z, z+h, 2*y1, m, name, bevel=0)
def flag(p, h, w=.42, l=1.2, rz=-45, side=1): flagpole(p, h, rz, w, l, side)
def paves(x0, x1, y0, y1, z, nx, ny, seed=0, m="stone2", t=.16, name="walk flag"):
    """Big flags, laid in shifted rows."""
    R = random.Random(seed*13 + 1); us = cuts(x0, x1, nx, R, .10)
    for i, (a, b) in enumerate(zip(us, us[1:])): vs = cuts(y0, y1, ny + (i % 2), R, .12); [stone(b-a-.014, v-u-.014, t, ((a+b)/2, (u+v)/2, z-t), seed*40 + i*7 + j, m, name, 0, 0, 1, .03, .016) for j, (u, v) in enumerate(zip(vs, vs[1:]))]
def arrow_loop(p, rz, h=1.0, w=.62, lit="warm"):
    """A loophole for archers: a stone panel with a tall lit slit, round at both ends, under a gold head."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); O["box"](w, .13, h+.14, q(0, -.045, -.07), "ashlar", 0, "loop stone", rz=rz); O["box"](.15, .05, h-.26, q(0, -.115, .13), lit, 0, "lit slit", rz=rz); [O["lathe"]([(.135, 0), (.135, .03), (0, .03)], 8, m=lit, T=at(q(0, -.11, z), rz=rz, rx=90), name="lit slit", smooth=0) for z in (.15, h-.13)]; O["box"](w+.14, .22, .13, q(0, -.08, h+.05), "gold", 0, "loop head", rz=rz); O["box"](w+.10, .20, .11, q(0, -.08, -.16), "redd", 0, "loop sill", rz=rz)
def reach(f, want, hi):
    """The height at which a slant that starts far out has drawn back to want."""
    lo = 0.
    if f(lo) <= want: return 0.
    for _ in range(30): m = (lo+hi)/2; lo, hi = (m, hi) if f(m) > want else (lo, m)
    return hi
def pier(x, y, zb, zt, r, rz=22.5, m="ashlar"):
    """Stone pillar that comes out of the slanted wall and carries a red column."""
    R = r+.15; O["lathe"]([(R, zb), (R, zt-.16), (R*1.16, zt-.10), (R*1.16, zt)], 8, (x, y, 0), m, name="post pier", smooth=0, rz=rz)
def col(x, y, z1, r, f, out, high, bands=None, rz=0, cap=True, head=False, **k):
    """A red column on its stone pier. f(z): how far out the slant is at height z in the column's own direction; out: where the column's axis stands."""
    zt = reach(f, out + r*.10, high); zb = max(0., reach(f, out + r + .16, high) - .25); zt = max(zt, .30); pier(x, y, zb, zt, r); O["cyl"](r*1.22, .10, (x, y, zt-.01), "gold", 12, name="post ring"); rpost(x, y, z1, r=r, z0=zt, foot=False, bands=[b for b in (bands or (z1-.42,)) if b > zt+.35], rz=rz, cap=cap)
    if head: O["lathe"]([(r*1.28, z1-.20), (r*1.88, z1-.02), (r*1.88, z1+.06)], 8, (x, y, 0), "gold", name="post head", smooth=0, rz=rz)
