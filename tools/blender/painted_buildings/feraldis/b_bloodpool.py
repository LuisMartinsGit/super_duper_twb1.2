"""The Blood Pool, 8 x 8 m and low: a wide basin of black stone. From the four corner blocks, where the sacrificed bleed, a chute runs to its rim; a fiend's skull at the back pours. The game shows one of four levels of blood (signs 0 to 3); when it is full it seethes and the marks on the rim are lit."""
from kit_rest import *
def bloodpool(L):
    kit0.base(4, 4, 3.3, 71, 1.3, .64, .5); kit0.yard(4, 4, 71, h=.06, green=0, straw_=0, pebbles=16, amp=.10, sq=5, n=56, keep=lambda x, y: math.hypot(x, y) > 3.2); c = (0, 0)
    group("Basin floor"); RAW["lathe"]([(2.62, .02), (2.62, .80), (2.20, .56), (1.62, .36), (.95, .21), (0, .15)], 24, (0, 0, 0), "dstone", name="basin floor", smooth=0)      # a bowl: the less blood, the smaller the puddle in it
    group("Rim"); curb(c, 2.52, 3.16, -.10, 1.05, 16, 11, m="dquoin", name="rim stone"); curb(c, 3.12, 3.52, -.10, .50, 18, 12, m="dquoin", name="rim step"); hoop(c, 3.13, .60, .17, "rust", 32, "rim hoop", .06); [bolt(pc(c, a, 3.20, .685), (C(a), Sn(a), 0), .06) for a in range(0, 360, 24)]
    group("Rim marks"); [box(.30, .035, .30, tuple(pc(c, a, 3.205, .16+.10)), "fdark", 0, "rim mark", rz=a+90) for a in ()]
    # ── the four corners ──
    for i, a in enumerate((225, 315, 45, 135)):
        g = V((C(a), Sn(a), 0)); p = g*4.69; zc = (1.42, 1.42, 1.62, 1.62)[i]; group("Corner blocks"); fit(1.20, 1.20, zc+.10, (p.x, p.y, -.10), 81+i, "dquoin", "corner block", 0, chips=2, worn=.07, wear=0, rough=.014, taper=.92); RAW["box"](1.16, 1.16, .14, (p.x, p.y, zc-.02), "dtrim", .02, "corner slab"); RAW["box"](.66, .66, .03, (p.x, p.y, zc+.115), "bloodm", 0, "basin blood", rz=45)
        [RAW["bar"]((p.x+x0*.5, p.y+y0*.5, zc+.17), (p.x+x1*.5, p.y+y1*.5, zc+.17), .14, .12, "rust", "slab rim", (0, 0, 1)) for (x0, y0), (x1, y1) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))]
        group("Blood chutes"); chute([tuple(p - g*.62 + V((0, 0, zc-.02))), tuple(p - g*1.25 + V((0, 0, zc-.16))), tuple(g*2.62 + V((0, 0, 1.02)))], .46, .20, 7, fill=.55); group("Blood falls"); q = g*2.60; ribbon([tuple(q + V((0, 0, 1.12))), tuple(g*2.44 + V((0, 0, 1.0))), tuple(g*2.38 + V((0, 0, .14)))], (-Sn(a), C(a), 0), (.34, .40), seg=6, seed=31+i)
        group("Corner spikes"); [spike5((p.x + sx*.47, p.y + sy*.47, zc+.16), (sx*.25, sy*.25, 1), .62, .10) for sx in (-1, 1) for sy in (-1, 1) if (sx, sy) != (round(-g.x*1.4), round(-g.y*1.4))]; group("Bones"); skull((p.x+g.x*.30, p.y+g.y*.30, zc+.20), a+90+180, 1.30)
    # ── the skull that pours ──
    group("Spout"); mass(-1.02, 1.02, 3.02, 3.94, -.10, 2.30, .05, 91, size=.62, stones=(), name="spout wall"); fit(2.16, 1.02, .24, (0, 3.45, 2.26), 92, "dquoin", "spout cap", 0, chips=1, worn=.06, wear=0, taper=.96); [spike5((x, 3.45, 2.48), (x*.35, 0, 1), l, .12) for x, l in ((-.80, .55), (-.40, .80), (0, 1.05), (.40, .80), (.80, .55))]; group("Spout skull"); fiend_skull((0, 2.94, 1.48), 0, 1.45); group("Blood falls"); ribbon([(0, 2.58, 1.30), (0, 2.42, 1.12), (0, 2.36, .14)], (1, 0, 0), (.42, .54), seg=8, seed=41); lamp((0, 1.9, 1.5), "blood", 30, .4); lamp((0, -1.2, 1.2), "blood", 26, .4)
    # ── how full it is ──
    group("Pool blood")
    for k, (z, r) in enumerate(((.225, 1.00), (.375, 1.66), (.575, 2.22), (.82, 2.56))):
        with sign(k):
            pool(c, r, z)
            if k == 3:
                R = random.Random(5); [RAW["lathe"]([(r, 0), (r*.86, r*.45), (r*.45, r*.80), (0, r*.90)], 9, (*pc(c, R.uniform(0, 360), 2.1*math.sqrt(R.uniform(.02, 1)), 0).to_2d(), z), "bloodm", name="blood bubble", smooth=60) for r in [R.uniform(.10, .26) for _ in range(20)]]
                for a in range(11, 371, 45): [RAW["bar"](tuple(pc(c, a+x0, 3.16-.0*x0, 0) + V((0, 0, z0))), tuple(pc(c, a+x1, 3.16, 0) + V((0, 0, z1))), .085, .12, "rune", "rim mark", (C(a), Sn(a), 0)) for x0, z0, x1, z1 in ((-3, .66, -3, .97), (-3, .82, 3, .97), (3, .66, 3, .97))]
    group("Yard fires"); [cresset((x, y, .02), 1.05, 18, 9+i, 4) for i, (x, y) in enumerate(((-3.62, -.35), (3.62, -.35)))]; group("Banners"); [wcloth((g*3.33, -3.92, 1.24), (1, 0, 0), (0, 0, -1), .78, 1.02, 33+g) for g in (-1, 1)]; [wcloth((g*.62, 2.96, 2.14), (1, 0, 0), (0, 0, -1), .01, .01, 36) for g in ()]; group("War standard"); standard((-1.42, 3.59, 0), 4.6, -1, .60, 1.55)
