"""Age 0 on ruin A: a makeshift stronghold. A thatched hall in the old court, sharpened stakes in every gap, lookouts on the broken towers."""
from fort import *
from ruin_f import G1
import states
def stakes(a, b, z, h, lean=(0, 0), seed=0, r=.13, step=.29, rail=True):
    """A row of sharpened trunks, none of them the same height."""
    R = random.Random(seed*19 + 5); A, B = V((*a, z)), V((*b, z)); L = (B-A).length; n = max(2, round(L/step)); d = (B-A)/L; ln = V((lean[0], lean[1], 0))
    for i in range(n):
        p = A + d*((i+.5)*L/n); q = h*R.uniform(.80, 1.14); e = p + ln*q + V((R.uniform(-.05, .05), R.uniform(-.05, .05), q)); k = r*R.uniform(.88, 1.12); tube([p - V((0, 0, .15)), p.lerp(e, .55), p.lerp(e, .82), e], [k, k*.96, k*.90, .012], "wood", 6, "stake", smooth=0)
    if rail: o = ln*h*.55; s = V((d.y, -d.x, 0))*(r*.9); tube([A + o + s + V((0, 0, h*.56)), B + o + s + V((0, 0, h*.60))], .055, "wood", 5, "stake rail", smooth=0)
def deck(c, w, d, z, rz=0, seed=0, n=6):
    R = random.Random(seed + 50); T = at((c[0], c[1], z), rz=rz)
    for i in range(n): x = -w/2 + (i+.5)*w/n; o = box(w/n*.94, d*R.uniform(.92, 1.06), .08, (0, 0, 0), "board", 0, "lookout deck"); o.matrix_world = ctx["T"] @ T @ at((x, R.uniform(-.05, .05), R.uniform(-.02, .02)), rz=R.uniform(-2, 2))
def lookout(c, z, w, h, seed=0, roof=True, cloth=None):
    """Deck, four poles, a lid of thatch."""
    deck(c, w+.35, w+.25, z, 3, seed); q = w/2-.08; [a0_pole((c[0]+x*q, c[1]+y*q, z-.1), (c[0]+x*q*.95, c[1]+y*q*.95, z+h + (.35 if y > 0 else 0)), .075) for x in (-1, 1) for y in (-1, 1)]
    for a, b in (((-q, -q), (q, -q)), ((-q, q), (-q, -q)), ((q, -q), (q, q))): tube([(c[0]+a[0], c[1]+a[1], z+.72), (c[0]+b[0], c[1]+b[1], z+.78)], .045, "wood", 5, "lookout rail", smooth=0)
    if roof: k = w/2+.32; a0_thatch(quad((c[0]-k, c[1]-k, z+h-.02), (c[0]+k, c[1]-k, z+h+.03), (c[0]+k, c[1]+k, z+h+.50), (c[0]-k, c[1]+k, z+h+.45)), 6, 3, seed, .12, .09, 2)
def A0(L):
    group("Hut"); a0_gable(at((.30, 1.55, F), rz=90), 5.0, 3.8, 2.1, 4.70, 3); group("Cloth")
    a0_cloth((-2.2, -3.05, 4.70), (2.2, -3.05, 4.70), (2.4, -.50, 2.85), (-2.3, -.50, 3.05), .50); a0_cloth((-3.75, -1.0, 4.05), (-3.75, 1.2, 4.05), (-2.1, 1.4, 2.8), (-2.1, -1.0, 2.7), .28)
    for p in ((2.4, -.50, 2.95), (-2.3, -.50, 3.15), (-2.1, -1.0, 2.8)): a0_pole((p[0], p[1], F), p)
    # stakes wherever the wall is gone
    group("Palisade"); stakes((-4.20, .92), (-4.20, -.62), 1.05, 2.35, (-.05, 0), 1); stakes((-4.32, -1.66), (-4.32, -2.40), .9, 2.3, (-.07, 0), 2); stakes((-4.32, 2.40), (-4.32, 1.98), 1.2, 2.2, (-.05, 0), 3); stakes((4.20, -.62), (4.20, .92), 1.05, 2.35, (.05, 0), 4); stakes((4.32, -2.40), (4.32, -1.66), 1.1, 2.3, (.05, 0), 5); stakes((4.32, 1.98), (4.32, 2.40), 1.2, 2.2, (.05, 0), 6)
    stakes((.80, 4.20), (-.80, 4.20), 1.8, 1.6, (0, .05), 7); stakes((-1.90, 4.28), (-2.36, 4.28), 1.6, 1.7, (0, .05), 8); stakes((2.36, 4.28), (1.90, 4.28), 1.6, 1.7, (0, .05), 9)
    # the nearest tower is only a stump: stakes lean out over it. The others carry lookouts.
    group("Near stump"); zn = 1.28; stakes((-2.50, -4.46), (-4.46, -4.46), zn-.15, 1.75, (0, -.12), 10, .155, .37); stakes((-4.46, -2.50), (-4.46, -4.46), zn+.66, 1.30, (-.16, 0), 11, .15, .37); a0_crates((-3.30, -3.55, zn), 5, 2)
    group("Lookouts"); lookout((3.56, -3.56), 3.98, 1.75, 1.75, 3); a0_ladder((2.55, -2.05, F), (2.72, -2.65, 4.05), side=(1, .3, 0)); deck((-3.70, 3.66), 2.15, 2.10, 3.96, 4, 5, 6); stakes((-4.60, 4.62), (-4.60, 2.72), 3.75, 1.55, (-.08, 0), 13, .14, .34); stakes((-4.52, 2.70), (-2.80, 2.70), 3.75, 1.25, (0, -.08), 15, .13, .34); stakes((-2.75, 4.60), (-4.60, 4.60), 3.75, 1.45, (0, .06), 16, .13, .34, False); lathe([(.16, 0), (.12, .30), (.34, .52), (.38, .66), (.30, .66)], 8, (-3.62, 3.58, 4.02), "prop", name="fire pot", smooth=0); crystal(.70, .20, (-3.62, 3.58, 4.60), "glow", 5, name="flame"); a0_ladder((-2.35, 2.35, F), (-2.72, 2.95, 4.35), side=(.6, .5, 0))
    group("Gate"); zt = 5.95
    for s in (-1, 1): old = ctx["T"]; ctx["T"] = old @ at((s*1.16, -3.55, F), rz=s*-62 if s > 0 else 38); a0_planks((0, 0) if s < 0 else (-1.05, 0), (1.05, 0) if s < 0 else (0, 0), 2.7, 0, 20+s); [box(1.02, .07, .16, ((.52 if s < 0 else -.52), -.07, z), "wood", .01, "gate batten") for z in (.55, 2.0)]; ctx["T"] = old
    for i, x in enumerate((-.62, .0, .62)): [tube([(x-.34*q, -4.76, .12), (x+.34*q, -4.42, 1.18)], [.075, .012], "wood", 5, "crossed stake", smooth=0) for q in (-1, 1)]
    tube([(-1.05, -4.62, .66), (1.05, -4.62, .66)], .07, "wood", 6, "barricade beam", smooth=0)
    deck((-.05, -3.72), 2.5, 1.25, zt+.03, 91, 7, 5); stakes((-1.30, -4.38), (1.25, -4.38), zt, .95, (0, -.10), 14, .10, .30, False); [a0_pole((x, -3.2, zt), (x, -3.25, zt+1.75), .07) for x in (-1.1, 1.0)]; [a0_pole((x, -4.25, zt), (x, -4.2, zt+1.35), .07) for x in (-1.1, 1.0)]; a0_thatch(quad((-1.45, -4.58, zt+1.25), (1.35, -4.58, zt+1.30), (1.3, -2.85, zt+1.85), (-1.4, -2.85, zt+1.80)), 7, 3, 8, .12, .08, 2)
    group("Flags"); flag((3.95, 4.05, 5.75), 2.35, 1.05, 1.45); flag((1.72, -3.55, 5.85), 2.0, .85, 1.25); [slab([(-.42, 0), (.42, 0), (.40, -1.75), (.12, -1.55), (-.10, -1.90), (-.40, -1.62)], .04, at((s*1.82, -4.54, 5.75)), "cloth", 0, "flag") for s in (1,)]
    group("Yard"); a0_fire((-1.55, -1.65, F)); a0_crates((2.6, -1.6, F), 1); a0_ladder((-2.35, -4.55, 1.2), (-2.05, -3.75, 5.9))
states.BUILD["A", "age0"] = A0
