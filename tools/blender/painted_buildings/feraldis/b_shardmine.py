"""The Veilstone Mine, 4 x 4 m, round an outcrop whose crystals stand open. In three corners black legs rise and bend together over the middle, and what tears the crystal loose hangs from where they meet. The only building of Feraldis with cyan in it: what has been cut; it lies on the fourth corner, the one a match is looked at from, so that nothing stands before the outcrop.
Level 1: one chained hook. Level 2: a turning beam over the legs with a hook on each end. Level 3: a clamp of iron jaws under it."""
from kit_rest import *
CUT = ("veilcd", "veilc", "veilch")
def hook(p, top, s=1.0):
    """A barbed hook on its chain; p = the lowest point of its bow."""
    x, y, z = p; P = [V((x, y, z+.95*s)), V((x, y, z+.55*s)), V((x-.20*s, y+.02, z+.12*s)), V((x+.08*s, y, z+.0)), V((x+.34*s, y-.02, z+.26*s)), V((x+.30*s, y, z+.50*s))]; W = curve(P, 12); r = [(.075 + .035*math.sin(math.pi*min(1, i/9)))*s if i < 10 else .085*s*(12-i)/2.2+.008 for i in range(13)]; RAW["tube"](W, r, "fsteel", 7, "hook", smooth=30); RAW["lathe"]([(.13*s, 0), (.16*s, .08*s), (.13*s, .22*s)], 8, (x, y, z+.86*s), "rust", name="hook head", smooth=0); rchain((x, y, z+1.06*s), tuple(top), 0, .11)
def cut(p, n, seed, s=1.0):
    R = random.Random(seed); [kit0.crystal0((p[0]+R.uniform(-.17, .17)*s, p[1]+R.uniform(-.17, .17)*s, p[2]), (R.uniform(-.6, .6), R.uniform(-.6, .6), 1), R.uniform(.36, .62)*s, R.uniform(.075, .11)*s, seed*10+i, "veilc", set_=CUT, name="cut crystal") for i in range(n)]
def shardmine(L):
    hollow0(seed=91); zh = (4.55, 4.75, 5.05)[L-1]
    group("Piers"); zc = (1.05, 1.15, 1.25)[L-1]
    for i, (x, y) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))): fit(.64, .64, (zc if i else .80)+.10, (x*1.65, y*1.65, -.10), 601+i, "dquoin", "pier stone", 0, chips=1, worn=.07, wear=0, rough=.012, taper=.90); RAW["box"](.58, .58, .16, (x*1.65, y*1.65, (zc if i else .80)-.03), "rust", .01, "pier shoe")
    for i, a in enumerate((315, 45, 135)):
        group("Legs"); q = lambda r, z: tuple(pc((0, 0), a, r, z)); W = curve([q(2.38, zc+.05), q(2.52, 2.1), q(2.12, 3.45), q(1.10, zh-.18), q(.20, zh)], 14); r = [.215-.085*j/14 for j in range(15)]; RAW["tube"](W, r, "firon", 8, "leg", smooth=30); [RAW["tube"]([W[j], W[j+1]], [r[j]*1.18, r[j+1]*1.20], "rust", 8, "leg band", smooth=0) for j in (0, 4, 9)]; u = V((C(a), Sn(a), 0)); [spike5(W[j] + u*.08 + V((0, 0, .06)), (u.x*(.9-.1*j/5), u.y*(.9-.1*j/5), .8), .36, .07) for j in (6, 8, 11)]
        group("Leg chains") if False else None
    group("Hub"); RAW["lathe"]([(.16, -.34), (.34, -.22), (.40, .02), (.32, .20), (.20, .30)], 10, (0, 0, zh), "rust", name="hub", smooth=0); RAW["lathe"]([(.42, -.06), (.46, 0), (.42, .06)], 10, (0, 0, zh), "firon", name="hub band", smooth=0); RAW["annulus"](None, .11, .05, .07, at((0, 0, zh-.40), rx=90), "firon", n=9, name="hub ring", bevel=0)
    if L < 3: group("Hook"); mover("hook", ["Hook"], "rock", (0, 0, zh-.42), (1, .5, 0), tilt=.05, beat=5.0); hook((0, 0, 2.95 if L == 1 else 3.20), (0, 0, zh-.45), .82)
    if L > 1:
        zt = zh+.62; group("Hub post"); RAW["tube"]([(0, 0, zh+.2), (0, 0, zt-.02)], .13, "firon", 8, "hub post", smooth=0); group("Turning beam"); mover("turning beam", ["Turning beam"], "spin", (0, 0, zt), (0, 0, 1), turn=26.0); RAW["lathe"]([(.24, -.10), (.28, 0), (.24, .24), (.12, .30)], 10, (0, 0, zt), "rust", name="beam hub", smooth=0); beam((-1.50, 0, zt+.10), (1.50, 0, zt+.10), .17, .21, name="turning arm"); [spike5((g*1.48, 0, zt+.10), (g, 0, 0), .26, .09) for g in (-1, 1)]; spike5((0, 0, zt+.28), (0, 0, 1), .50, .11); [RAW["bar"]((g*.15, 0, zt+.52), (g*1.20, 0, zt+.18), .05, .05, "firon", "beam stay") for g in (-1, 1)]; [hook((g*1.36, 0, zt-.98), (g*1.36, 0, zt+.02), .52) for g in (-1, 1)]; cut((1.36, 0, zt-1.00), 1, 21, .7)
    if L == 3:
        group("Jaws"); mover("jaws", ["Jaws"], "bob", (0, 0, zh-.5), beat=6.5, bob=.10); rchain((0, 0, zh-.38), (0, 0, zh-.70), 0, .10); RAW["lathe"]([(.18, 0), (.30, .10), (.26, .24), (.10, .30)], 9, (0, 0, zh-1.02), "rust", name="jaw head", smooth=0)
        for a in (30, 120, 210, 300): q = lambda r, z: tuple(pc((0, 0), a, r, zh-1.0+z)); claw([q(.22, .10), q(.62, -.02), q(.70, -.50), q(.30, -.98)], .105, 9, "fsteel", "jaw", (2, 5), 7, .6)
        cut((0, 0, zh-1.72), 3, 31, 1.15); lamp((0, -.5, zh-1.5), "aether", 10, .2)
    # ── what has been cut, on the pier that stands nearest ──
    group("Shards"); x, y = -1.66, -1.66; zz = .93; [RAW["box"](*d, (x+a, y+b, zz), "fplank", 0, "crate side") for d, a, b in (((.56, .05, .30), 0, -.26), ((.56, .05, .30), 0, .26), ((.05, .52, .30), -.26, 0), ((.05, .52, .30), .26, 0))]; RAW["box"](.52, .52, .06, (x, y, zz), "fplank", 0, "crate floor"); [RAW["box"](.07, .07, .36, (x+a*.27, y+b*.27, zz), "firon", 0, "crate post") for a in (-1, 1) for b in (-1, 1)]; cut((x, y, zz+.08), 3+2*L, 11, .95); lamp((x-.3, y-.3, zz+.6), "aether", 5+2*L, .15)
    group("Deck fire"); cresset((1.66, -1.66, zc+.12), .56, 9, 2, 3); group("Pier spikes"); [spike5((sx*1.66+dx, 1.66+dy, zc+.10), (dx, dy, 1), .40, .075) for sx in (-1, 1) for dx in (-.13, .13) for dy in (-.13, .13)] if False else None
    group("Banners"); [wcloth(tuple(pc((0, 0), a, 2.36, 2.75)), (-Sn(a), C(a), 0), (0, 0, -1), .52, 1.15, 81+i) for i, a in enumerate((315, 135))]; [wcloth(tuple(pc((0, 0), a, 2.36, 2.75)), (-Sn(a), C(a), 0), (0, 0, -1), .52, 1.15, 81+i) for i, a in enumerate((45,))] if L > 1 else None
