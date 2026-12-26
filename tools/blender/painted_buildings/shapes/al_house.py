"""The Alanthor House, 4 x 4 m, on the plan of the Age 0 House it grows out of (age0/b_house.py): the round hut is a house of eight sides between red posts, the straw
that lifted over the doorway is an arch with half a gear wheel for its rim, the old stones stand where they stood, and what lay in the yard is there in its Alanthor form.
Every level pushes one more room up through the roof, for five more people; the ground storey, its roof and the yard stay as they are.
Level 1: a roof that opens like a shutter, its clockwork, a brass cowl that follows the wind. Level 2: a vaulted storey of dark plates on pistons, a coil under the cowl.
Level 3: a lantern of glass on a ring gear, an orrery round it, an aether light at the very top."""
from kit5 import *                                                # the Fortress's own parts; heavy5.py loads this file after it has made them few and heavy
import al5, kit0, kits2
from fort import octo

HC = (0, .10)                                                     # middle of the hut
A8, TAN = [22.5 + 45*i for i in range(8)], math.tan(math.pi/8)    # corners of the eight sides; half a side for each metre from the middle
FACE = lambda i: 270 + 45*i                                       # 0 the front, 2 the right, 4 the back, 6 the left, 7 the one that looks at the match camera
RV = lambda d: d/math.cos(math.pi/8)                              # from the distance of a side to that of its corners
WALL, EAVE, ZE, RISE, LIFT = 1.43, 1.78, 2.36, 1.16, .30          # distance of walls and eaves from the middle, height of the eaves, how steep the roof is, how far its blades open

# ── parts of its own ──
def on(i, d, z, u=0.0):
    """A point on side i, d from the middle, u along it (to the right as one looks at it)."""
    a = FACE(i); return V((HC[0] + d*C(a) - u*Sn(a), HC[1] + d*Sn(a) + u*C(a), z))
def dressed(w, d, h, p, rz=0, m="ashlar", ch=.035, name="dressed block"):
    """A squared block whose outer face (local -Y) has its edges taken off, so that every joint of a wall shows. p = middle of its foot."""
    x, y = w/2, d/2; v = [(-x, y, 0), (x, y, 0), (x, y, h), (-x, y, h), (-x, -y+ch, 0), (x, -y+ch, 0), (x, -y+ch, h), (-x, -y+ch, h), (-x+ch, -y, ch), (x-ch, -y, ch), (x-ch, -y, h-ch), (-x+ch, -y, h-ch)]
    return obj(name, v, [(0, 3, 2, 1), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 9, 8), (5, 6, 10, 9), (6, 7, 11, 10), (7, 4, 8, 11), (8, 9, 10, 11)], m, 0, T=at(p, rz=rz))
def blade(i, d0, z0, d1, z1, lift=LIFT):
    """Corners of a roof blade: along the eave from where it lies to where it is lifted, then the same at its top."""
    r0, r1 = RV(d0), RV(d1); a, b = FACE(i)-22.5, FACE(i)+22.5; P = lambda a, r, z: pc(HC, a, r, z); return P(a, r0, z0), P(b, r0, z0+lift), P(b, r1, z1+lift*.62), P(a, r1, z1)
def shutter(d0, z0, d1, z1, lift=LIFT, glow="warm", name="iris roof"):
    """The keep's roof on eight sides: overlapping tiled blades, each rising along one edge, with a strip of lit glass in the gap under it."""
    r0, r1 = RV(d0), RV(d1); P = lambda a, r, z: pc(HC, a, r, z)
    for i in range(8):
        b = FACE(i)+22.5; A, B, C_, D_ = blade(i, d0, z0, d1, z1, lift); o = poly([A, B, C_, D_], "tile", name, .05); o["uvd"] = [*(B-A).normalized(), *((A+B)/2)]; nr = (B-A).cross(D_-A).normalized(); nr = nr if nr.z > 0 else -nr
        for t in (.34, .67): bar(A.lerp(B, t) + nr*.018, D_.lerp(C_, t) + nr*.018, .070, .065, "tilep", "tile rib", nr)
        d = (B-A).normalized(); q = V((d.y, -d.x, 0))*.02 + V((0, 0, .02)); rack(A + q, B + q, pitch=.105); lo0, lo1, hi0, hi1 = P(b, r0-.03, z0+.02), P(b, r1, z1), P(b, r0-.03, z0+lift-.03), P(b, r1, z1+lift*.62-.03); poly([lo0, lo1, hi1, hi0], glow, "blade glass", .02)
        k = V((HC[0], HC[1], 0)); a_, b_ = [(v-k)*.965 + k for v in (A, B)]; poly([V((a_.x, a_.y, z0-.04)), V((b_.x, b_.y, z0-.04)), V((b_.x, b_.y, z0+lift-.02)), V((a_.x, a_.y, z0))], "redd", "eave board", .03)
        e0, e1 = P(b, r0+.012, z0+lift+.02), P(b, r1, z1+lift*.62+.02); u = (e1-e0).normalized(); bar(e0, e1, .060, .060, "tilep", "blade edge"); bar(e0 - u*.02, e0 + u*.10, .085, .090, "gold", "blade shoe"); [bar(lo0.lerp(lo1, t), hi0.lerp(hi1, t), .036, None, "dkiron", "glass post", (C(b), Sn(b), 0)) for t in (.02, .5)]
def arch(y0, y1, x, zs, m="bplate", belt="player", n=8, ribs=(), thick=.05, name="vault plate"):
    """Vault along Y: flat plates over half a circle, the lowest one on each side in the owner's colour; ribs: where the gold bands lie."""
    P = lambda i, y, k=0.0: V(((x+k)*C(180*i/n), y, zs + (x+k)*Sn(180*i/n)))
    for i in range(n): poly([P(i, y0), P(i+1, y0), P(i+1, y1), P(i, y1)], belt if belt and i in (0, n-1) else m, name if not (belt and i in (0, n-1)) else "vault belt", thick)
    for y in ribs: tube([P(i, y, .018) for i in range(n+1)], .030, "gold", 4, "vault rib", smooth=0)
def halfgear(y, x, zs, teeth=9, w=.085, tooth=.075, t=.10, m="gold", name="gear rim"):
    """Half a gear wheel standing on the ends of an arch: few square teeth, as long as those of the eaves."""
    A, Rr = [0.0], [0]; st = 180/teeth
    for k in range(teeth): A += [st*(k+q) for q in (.27, .32, .68, .73)]; Rr += [0, 1, 1, 0]
    A.append(180.0); Rr.append(0); n = len(A); r0, r1 = x - w*.45, x + w*.55; v = [((r1 + tooth*g if o else r0)*C(a), y + e*t/2, zs + (r1 + tooth*g if o else r0)*Sn(a)) for e in (-1, 1) for o in (0, 1) for a, g in zip(A, Rr)]; I = lambda e, o, i: (2*e+o)*n + i; f = []
    for i in range(n-1): f += [(I(0, 0, i), I(0, 0, i+1), I(0, 1, i+1), I(0, 1, i)), (I(1, 0, i+1), I(1, 0, i), I(1, 1, i), I(1, 1, i+1)), (I(0, 1, i), I(0, 1, i+1), I(1, 1, i+1), I(1, 1, i)), (I(0, 0, i+1), I(0, 0, i), I(1, 0, i), I(1, 0, i+1))]
    f += [(I(0, 0, 0), I(0, 1, 0), I(1, 1, 0), I(1, 0, 0)), (I(0, 1, n-1), I(0, 0, n-1), I(1, 0, n-1), I(1, 1, n-1))]; return obj(name, v, f, m, 0)
def gable(y, x, zs, m="cream", n=10, name="arch wall", thick=.06, foot=None):
    """Wall under an arch; foot: how far it goes on straight down, in one piece."""
    v = ([(x, y, foot)] if foot is not None else []) + [(x*C(180*i/n), y, zs + x*Sn(180*i/n)) for i in range(n+1)] + ([(-x, y, foot)] if foot is not None else []); obj(name, v, [tuple(range(len(v)))], m, 0, solid=thick)
def roundwindow(p, r, rz=0, spokes=6, glow="warm"):
    """Round window whose frame is a wheel."""
    T = at(p, rz=rz, rx=90); lathe([(r, -.05), (r, .0), (r*.70, .002), (r*.34, .003), (0, .004)], 16, m=glow, T=T, name="lit window", smooth=0); annulus(None, r+.085, r-.02, .075, T, "brass", teeth=26, depth=.036, name="window gear", bevel=0); [bar(T @ V((-r*C(a), -r*Sn(a), .03)), T @ V((r*C(a), r*Sn(a), .03)), .042, .042, "redd", "window bar", T.to_3x3() @ V((0, 0, 1))) for a in range(0, 180, 360//spokes)]; lathe([(.09, .02), (.09, .06), (.05, .085), (0, .09)], 8, m="gold", T=T, name="window hub", smooth=0)
def clockwork(i, d0, z0, d1, z1, w=.88, h=.64, v=.44, turn=9.0):
    """A window in a roof blade that shows what opens the roof: two wheels in a gold frame."""
    A, B, C_, D_ = blade(i, d0, z0, d1, z1); x = (B-A).normalized(); n = x.cross(D_-A).normalized(); n = n if n.z > 0 else -n; y = n.cross(x); o = (A.lerp(B, .5)).lerp(D_.lerp(C_, .5), v); q = lambda a, b, c=0: o + x*a + y*b + n*c; group("Roof works")
    bar(q(-w/2, 0, .062), q(w/2, 0, .062), h, .060, "dkiron", "clockwork bed", n); [bar(q(*a, .095), q(*b, .095), .055, .075, "gold", "clockwork frame", n) for a, b in (((-w/2-.03, -h/2), (w/2+.03, -h/2)), ((-w/2-.03, h/2), (w/2+.03, h/2)), ((-w/2, -h/2), (-w/2, h/2)), ((w/2, -h/2), (w/2, h/2)))]
    for k, (a, b, R, t_, m, sp, s) in enumerate(((-.145, -.020, .285, 24, "gold", 5, 1), (.262, .090, .165, 14, "copper", 0, -1))): group(f"Clockwork {k+1}"); mover(f"clockwork {k+1}", [f"Clockwork {k+1}"], "spin", tuple(q(a, b)), tuple(n), turn=s*turn*t_/24); gear(frame(q(a, b, .125), x, n), R, t_, .045, m, sp, .28)
def cowl(p, s=1.0, L=1, face=296):
    """A brass hood that turns its back to the wind, a vane in the owner's colour behind it; the house breathes through it."""
    x, y, z = p; q = lambda r, a, h: V((x + r*s*C(a), y + r*s*Sn(a), z + h*s)); group("Cowl seat"); lathe([(.40*s, -.10*s), (.40*s, .02*s), (.30*s, .06*s)], 8, p, "dkiron", name="cowl seat", smooth=0, rz=22.5); annulus(None, .40*s, .24*s, .07*s, at((x, y, z+.09*s)), "brass", teeth=26, depth=.042*s, name="ring gear", bevel=0)
    group("Cowl"); mover("cowl", ["Cowl"], "rock", p, tilt=.42, beat=11.0); lathe([(.21*s, .08*s), (.21*s, .50*s), (.12*s, .60*s)], 8, p, "warm" if L == 1 else "aether", name="lantern", smooth=0)
    prof = ((.31, .10), (.335, .30), (.30, .50), (.20, .66), (.05, .74)); n = 7; a0, a1 = face+62, face+298; v = [q(r, a0 + (a1-a0)*i/n, h) for r, h in prof for i in range(n+1)]; obj("cowl hood", v, [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(len(prof)-1) for i in range(n)], "brass", 0, solid=.045*s, off=1)
    for a in (a0, a1): tube([q(r+.02, a, h) for r, h in prof], .030*s, "gold", 5, "hood edge", smooth=0)
    tube([q(.335, a0 + (a1-a0)*i/8, .12) for i in range(9)], .026*s, "gold", 4, "hood edge", smooth=0); lathe([(.07*s, 0), (.10*s, .05*s), (.04*s, .12*s), (0, .26*s)], 7, (x, y, z + .70*s), "gold", name="finial", smooth=0)
    b = face+180; obj("wind vane", [q(.34, b, .16), q(.98, b, .04), q(.84, b, .33), q(.98, b, .62), q(.30, b, .62)], [(0, 1, 2, 3, 4)], "player", 0, solid=.05*s, off=0); bar(q(.28, b, .66), q(1.04, b, .66), .05*s, None, "gold", "vane bar")

# ── the ground storey, the same at every level ──
def old_stones():
    """What the hut was built against, exactly where it was: the two old stones at its back, the door step, the rough stones round its foot."""
    group("Old stones"); kit0.oldstone(.86, .52, 1.62, (-1.50, 1.44, -.08), 11, 47, rx=-5, ry=3, chips=3, taper=.84); kit0.oldstone(.50, .40, .46, (-1.72, .62, -.06), 12, 80, chips=2, taper=.9); kit0.oldstone(1.02, .44, .12, (HC[0], HC[1]-1.43-.20, -.02), 41, 2, chips=2, name="door step")
    [kit0.oldstone(.46 + .10*(i % 3), .30, .30 + .06*(i % 2), tuple(pc(HC, a, 1.48, -.05)), 20+i, a+90, chips=1 + i % 2, worn=.08, name="foot stone") for i, a in enumerate(range(304, 611, 25))]
def walls():
    group("House walls"); octo(HC, [(WALL-.16, .02), (WALL-.16, ZE-.04)], "cream", "upper wall"); w = 2*WALL*TAN
    for i in range(1, 8):                                          # a course of dressed stone, the owner's band over it
        rz = FACE(i)+90; [dressed(w*k-.012, .30, .60, tuple(on(i, WALL-.15, .02, u*w)), rz) for u, k in (((-.23, .54), (.27, .46)) if i % 2 else ((-.27, .46), (.23, .54)))]
        a, b = on(i, WALL+.01, .645, -w/2), on(i, WALL+.01, .645, w/2); bar(a, b, .16, .06, "stone2", "string course"); pband(on(i, WALL-.12, 0, -w/2+.10).to_2d(), on(i, WALL-.12, 0, w/2-.10).to_2d(), .70, .15, .05, clasp=False)
    group("House posts"); [red_col(tuple(pc(HC, a, RV(WALL)+.03, 0)), ZE, .098, 9, .84) for a in A8]
    group("Windows"); [lattice(tuple(on(i, WALL-.16, 1.06)), FACE(i)+90, .52, .74, "warm", 3) for i in (1, 2, 3, 5, 6, 7)]
def doorway():
    group("Doorway"); y = HC[1]-WALL; dressed(1.12, .30, .23, (0, y+.10, 2.08), 0, "stone2", name="door head")
    for s in (-1, 1):
        box(.13, .26, 2.06, (s*.485, y+.08, .03), "stone2", 0, "door jamb"); box(.415, .07, 1.98, (s*.212, y+.10, .05), "red", 0, "door leaf"); [box(.40, .035, .10, (s*.212, y+.055, z), "gold", 0, "door strap") for z in (.18, 1.80)]
        [lathe([(.036, 0), (.028, .022), (0, .032)], 6, m="gold", T=at((s*x, y+.06, z), rx=90), name="door stud", smooth=0) for x in (.12, .31) for z in (.48, .66, 1.42, 1.62)]
    o = (0, y+.02, 1.05); group("Door lock"); mover("door lock", ["Door lock"], "spin", o, (0, -1, 0), turn=14.0); gear(at(o, rx=90), .235, 20, .06, "brass", 5, .30); group("Doorway"); cyl(.062, .035, (0, y-.03, 1.05), "aether", 10, name="lock light", rx=90)
def porch():
    """Where the straw lifted over the door like an eyebrow: an arch in the owner's colour, rimmed with half a gear wheel, the house's sign in it."""
    group("Porch"); x, zs, y0, y1 = .645, 2.42, -1.86, -.94; arch(y0, y1, x, zs, "player", None, 8, ribs=(-1.36,), name="porch vault"); halfgear(y0, x, zs, 7); gable(y0+.10, x-.05, zs)
    bar(V((-x-.02, y0+.06, zs-.02)), V((x+.02, y0+.06, zs-.02)), .12, .13, "red", "porch beam"); [bar(V((s*(x+.01), y0-.03, zs-.02)), V((s*(x+.01), y1, zs-.02)), .10, .11, "red", "porch beam") for s in (-1, 1)]; [box(.17, .16, .17, (s*(x+.01), y0+.03, zs-.11), "gold", 0, "beam shoe") for s in (-1, 1)]
    T = at((0, y0+.035, zs+.28), rx=90); annulus(None, .215, .150, .06, T, "brass", teeth=22, depth=.042, name="sign gear", bevel=0); lathe([(.150, 0), (.150, .03), (.08, .055), (0, .06)], 12, m="player", T=T, name="house shield", smooth=30); lathe([(.05, .05), (.035, .09), (0, .10)], 7, m="gold", T=T, name="shield boss", smooth=0)
    group("Porch lanterns"); [lantern((s*(x-.05), y0+.03, zs-.08), .30, .075, 14) for s in (-1, 1)]

# ── the yard: each thing in the place it had ──
def cells(T, rows=(3, 2, 1), r=.105, l=.54):
    """Aether for the house, stacked as the firewood was: glass between iron caps."""
    q = lambda *a: T @ V(a); [tube([q(-.38, y, .10), q(.38, y, .10)], .03, "dkiron", 5, "rack rail") for y in (-.16, .16)]; [bar(q(x, s*.34, .04), q(x, s*.30, .30), .05, None, "dkiron", "rack arm", (1, 0, 0)) for x in (-.30, .30) for s in (-1, 1)]
    for j, n in enumerate(rows):
        for i in range(n): y, z = (i-(n-1)/2)*r*2.35, .24 + j*r*2.05; [tube([q(e*l*.29, y, z), q(e*l/2, y, z)], r*.86, "dkiron", 8, "fuel jar", smooth=30) for e in (-1, 1)]; tube([q(-l*.30, y, z), q(l*.30, y, z)], r*.72, "aether", 8, "tank glass", smooth=30)
def stove(L):
    group("Stove"); q = (1.44, -1.38); lathe([(.31, 0), (.31, .07), (.25, .11)], 10, (*q, .02), "stone2", name="stove foot", smooth=0); lathe([(.20, .12), (.27, .20), (.285, .46), (.27, .74), (.17, .90), (.09, .95)], 12, (*q, 0), "brass", name="stove", smooth=40); [torus((*q, z), rr, .020, m="gold", n=14, k=4, name="stove hoop") for z, rr in ((.24, .272), (.68, .272))]
    box(.24, .06, .22, (q[0]-.17, q[1]-.215, .29), "dkiron", 0, "stove door", rz=-40); box(.15, .05, .12, (q[0]-.187, q[1]-.237, .34), "warm", 0, "lantern", rz=-40); lamp((q[0]-.35, q[1]-.42, .40), "fire", 9); gauge((q[0]+.06, q[1]-.275, .60), 10, .085, 60); g = on(1, WALL-.12, .46); pipe([(q[0]-.16, q[1]+.16, .46), tuple(g)], .070, "copper", 2, .5); zc = 3.02; pipe([(*q, .90), (*q, zc)], .070, "copper", 2, .95); lathe([(.10, 0), (.135, .03), (.135, .10), (.07, .13)], 9, (*q, zc-.02), "gold", name="flue head", smooth=0); lathe([(.05, .10), (.05, .22), (.14, .24), (.03, .34)], 9, (*q, zc), "copper", name="flue cap", smooth=0); e = on(1, EAVE+.02, ZE+.10); bar(e, (*q, ZE+.10), .05, None, "dkiron", "flue bracket")
def yard_things(L):
    group("Fuel rack"); cells(at((-1.50, -.93, .03), rz=92), (2, 1))                                                                                                                                                       # the firewood
    group("Work stone"); dressed(.36, .36, .28, (-1.44, -1.56, -.02), 20, "stone2"); box(.17, .20, .12, (-1.44, -1.56, .26), "dkiron", 0, "anvil", rz=-35); frus(.17, .20, .40, .17, .10, (-1.44, -1.56, .38), "dkiron", 0, "anvil", rz=-35)          # the chopping block
    stove(L)                                                                                                                                                                                                                     # the cooking fire
    group("Yard wall"); [dressed(.40, .24, .46, (-1.85, y, -.02), -90, "ashlar") for y in (.08, -.33)]; box(.30, .88, .07, (-1.85, -.125, .44), "stone2", 0, "wall coping")                                       # the woven fence
    group("Water butt"); p = (1.60, 1.10); lathe([(.21, 0), (.235, .30), (.22, .70), (.235, .74)], 11, (*p, .02), "copper", name="water butt", smooth=40); [torus((*p, z), .238, .020, m="dkiron", n=14, k=4, name="butt hoop") for z in (.16, .58)]; pipe([(1.50, .74, 2.26), (1.60, .92, 1.92), (1.60, 1.06, 1.30), (1.60, 1.10, .80)], .045, "copper", 8, .8)          # the baskets and jars
    group("Bench"); box(.52, .22, .08, (.86, -1.72, .25), "stone2", 0, "bench seat", rz=-8); [box(.12, .18, .24, (.86 + s*.17, -1.72 - s*.024, .01), "ashlar", 0, "bench foot", rz=-8) for s in (-1, 1)]          # the log to sit on

# ── the levels ──
def jar(p, h, r):
    """A tall glass of aether between iron and brass, with gold hoops."""
    x, y, z = p; lathe([(r*1.34, 0), (r*1.34, .07), (r*1.08, .12)], 10, p, "dkiron", name="tank foot", smooth=0); cyl(r, h, (x, y, z+.10), "aether", 10, name="tank glass"); lathe([(r*1.20, 0), (r*1.20, .08), (r*.72, .16), (r*.42, .19), (r*.42, .26)], 10, (x, y, z+.09+h), "brass", name="tank cap", smooth=0); [torus((x, y, z+.10 + h*q), r*1.03, .016, m="gold", n=12, k=4, name="tank hoop") for q in (.34, .68)]
def mains(L):
    """What the upper rooms live on comes up from the old stones: a tall jar of aether on the low one, with an iron main over the roof; at level 3 a second one on the high stone."""
    group("Mains"); jar((-1.78, .74, .32), 1.18, .135); pipe([(-1.78, .74, 1.80), (-1.78, .74, 1.98), (-1.865, .76, 2.22), (-1.865, .76, 2.46), (-1.62, .75, 2.94), (-1.00, .73, 3.58), (-.80, .72, 3.64)], .058, "dkiron", 18, .60, "gold"); lamp((-2.05, .60, 1.1), "aether", 7)
    if L == 3: jar((-1.52, 1.40, 1.44), .44, .115); pipe([(-1.52, 1.40, 2.14), (-1.52, 1.40, 2.34), (-1.46, 1.34, 2.66), (-1.12, 1.12, 3.18), (-.84, .98, 3.58), (-.78, .95, 3.62)], .048, "dkiron", 16, .60, "gold")
def vault(L):
    """The storey that is pushed up through the roof: a vault of dark plates, carried by pistons, with a great round window over the door."""
    x, y0, y1, zb, zs = .80, -.78, 1.10, 2.86, 3.96; R = x+.10; group("Upper storey"); box(2*x, y1-y0-.08, zs-zb, (0, (y0+y1)/2, zb), "cream", 0, "upper wall"); gable(y0+.03, x, zs, foot=zb); gable(y1-.06, x, zs, foot=zb)
    [box(.10, y1-y0+.10, .10, (s*(x+.03), (y0+y1)/2, zs-.10), "stone2", 0, "string course") for s in (-1, 1)]
    group("Vault"); arch(y0-.16, y1+.10, R, zs, "bplate", "player", 10, ribs=(-.24, .50)); halfgear(y0-.16, R, zs, 9); halfgear(y1+.10, R, zs, 9)
    group("Pistons"); [piston_col((s*(x+.09), y, zb+.02), zs-zb-.02, .064, 8, .62) for s in (-1, 1) for y in ((y0+y1)/2, y1-.06)]; [piston_col((s*(x-.05), y0-.07, zb+.02), zs-zb-.06, .064, 8, .62) for s in (-1, 1)]; [o.__setitem__("mat", "gold") for o in ctx["col"].all_objects if o.name.startswith("piston rod")]          # bright: brass in the shade would pass for wood
    group("Upper windows"); roundwindow((0, y0-.035, zs+.17), .40, 0, 6, "warm"); [lattice((s*x, y, 3.60), s*90, .46, .30, "warm", 2, .04) for s in (-1, 1) for y in (-.32, .60)]; lattice((0, y1, 3.62), 180, .60, .44, "warm", 3, .04); return zs+R
def lantern_room(z, L):
    """Level 3: a room of glass that turns after the stars."""
    c = (0, -.10); group("Lantern seat"); lathe([(.60, z-.16), (.60, z+.02), (.50, z+.06)], 12, (*c, 0), "dkiron", name="lantern seat", smooth=0); g = "Lantern"; group(g); mover("lantern", [g], "rock", (*c, z), tilt=.5, beat=18.0); annulus(None, .60, .42, .08, at((*c, z+.10)), "brass", teeth=36, depth=.046, name="ring gear", bevel=0)
    z0, h, r = z+.13, .50, .40; lathe([(r-.03, z0), (r-.03, z0+h)], 8, (*c, 0), "aether", name="dome lamp", smooth=0, rz=22.5); [bar(pc(c, a, r, z0), pc(c, a, r, z0+h), .055, .055, "gold", "lantern post", (C(a), Sn(a), 0)) for a in A8]; lathe([(r+.04, z0+.0), (r+.04, z0+.07)], 8, (*c, 0), "bplate", name="lantern foot", smooth=0, rz=22.5)
    zt = z0+h; lathe([(r+.10, zt), (r+.10, zt+.07)], 8, (*c, 0), "player", name="lantern band", smooth=0, rz=22.5); lathe([(r+.12, zt+.06), (r+.02, zt+.16), (r-.14, zt+.27), (.10, zt+.33)], 8, (*c, 0), "bplate", name="lantern cap", smooth=0, rz=22.5); [tube([pc(c, a, q, zz) for q, zz in ((r+.13, zt+.065), (r+.03, zt+.17), (r-.13, zt+.28), (.10, zt+.34))], .022, "gold", 4, "dome rib", cap=False, smooth=0) for a in A8]
    lamp((*c, z0+h*.5), "aether", 34); group("Finial"); lathe([(.10, 0), (.12, .05), (.06, .11)], 8, (*c, zt+.32), "gold", name="finial", smooth=0); cyl(.020, .28, (*c, zt+.38), "dkiron", 6, name="mast"); torus((*c, zt+.47), .085, .014, m="copper", n=12, k=4, name="mast coil"); lathe([(0, 0), (.060, .05), (.074, .11), (.040, .20), (0, .25)], 8, (*c, zt+.59), "aether", name="mast lamp", smooth=0)
    zc = z0+h*.60; T = at((*c, zc), rz=20, rx=16); ax = T.to_3x3() @ V((0, 0, 1)); group("Orrery"); mover("orrery", ["Orrery"], "spin", (*c, zc), tuple(ax), turn=26.0); annulus(None, .82, .725, .060, T, "gold", n=32, name="armillary ring", bevel=0)
    for a, rr, m in ((20, .125, "copper"), (200, .090, "brass")): p = T @ V((.77*C(a), .77*Sn(a), 0)); lathe([(rr*C(b), rr*Sn(b)) for b in range(-90, 91, 36)], 9, tuple(p), m, name="planet", smooth=50)
def house(L):
    kit0.base(2, 2, 1.75, 1); kit0.yard(2, 2, 1, green=0, pebbles=0, straw_=0); old_stones(); walls(); doorway(); yard_things(L); d1 = .36 if L == 1 else .74; z1 = ZE + (EAVE-d1)*RISE
    group("Lower roof"); octo(HC, [(EAVE-.06, ZE-.08), (EAVE-.06, ZE-.02)], "black", "roof plate"); shutter(EAVE, ZE, d1, z1); porch(); clockwork(7, EAVE, ZE, d1, z1, v=.33/(EAVE-d1)); lamp((HC[0]-.9, HC[1]-1.9, 1.7), "sun", 14)
    if L == 1: cowl((*HC, z1+.09), .80, 1); return
    z = vault(L); mains(L); y = .64; group("Coil"); lathe([(.34, z-.10), (.34, z+.03), (.24, z+.06)], 8, (0, y, 0), "dkiron", name="engine bed", smooth=0, rz=22.5); [torus((0, y, z+.09+.10*i), .235, .032, m="copper", n=16, k=5, name="engine coil") for i in range(2)]; lathe([(.20, z), (.20, z+.24)], 10, (0, y, 0), "aether", name="engine core", smooth=30); lamp((0, y, z+.4), "aether", 16)
    if L == 2: cowl((0, y, z+.28), .56, L); return
    lathe([(.27, z+.24), (.27, z+.29), (.12, z+.36)], 8, (0, y, 0), "dkiron", name="engine cap", smooth=0, rz=22.5); lathe([(.07, 0), (.09, .04), (.03, .09), (0, .15)], 7, (0, y, z+.34), "gold", name="finial", smooth=0); lantern_room(z+.06, L)
