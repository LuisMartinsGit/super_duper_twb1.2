"""The Temple of Ridan as Feraldis keep it, 8 x 8 m: the old circle, its great stone, ring stone and altar stand where they always stood. The golden crystal has grown to the height of the circle and wants away; three iron claws hold it down on the altar.
From a fiend's skull on the great stone blood falls into a trough, and round the altar in a ring that is cut into black stone. Only the crystal stays gold."""
from kit_rest import *
c = (0, .10); Rr = 3.18; KEEP = lambda g, nm: g in ("Underground base", "Old stones: circle", "Old stones: great stone", "Great mark", "Ring stone") or nm in ("altar stone", "altar slab", "path stone", "basin stone")
TOP = {249: 3.28, 291: 3.32, 178: 2.78, 2: 2.69}                    # the free stones of the circle, by angle, and their height
SUN = ("suncrd", "suncr", "suncrh", "suncre")
def bloodtemple(L):
    old("temple", KEEP, {"mossm": "mega", "megat": "mega", "megaw": "mega"}); kit0.yard(4, 4, 8, h=.06, green=0, straw_=0, pebbles=14, amp=.12, sq=3.6, n=56, keep=lambda x, y: math.hypot(x, y) > 2.4)
    # ── the crystal ──
    group("Sun crystal"); crystal((c[0], c[1], .80), (.02, -.03, 1), 4.35, .74, 3, 6, tip=.30, foot=.12, belly=.42, name="sun crystal", set_=SUN, turn=8, shards=True); [crystal((c[0]+x, c[1]+y, .80), d, l, r, 7+i, 5, tip=.34, name="sun crystal", set_=SUN) for i, (x, y, d, l, r) in enumerate(((.42, -.20, (.42, -.20, 1), 1.55, .21), (-.44, -.05, (-.44, -.10, 1), 1.75, .23), (.05, .46, (.1, .5, 1), 1.40, .20)))]
    lamp((c[0]-.9, c[1]-1.0, 2.6), "holy", 70); lamp((c[0]+.7, c[1]+1.0, 3.6), "holy", 44)
    # ── what holds it ──
    for i, a in enumerate((168, 288, 48)):
        group("Claw feet"); fit(1.02, .86, .74, tuple(pc(c, a, 2.42, -.08)), 60+i, "dquoin", "claw foot", a+90, chips=1, worn=.07, wear=0, rough=.014, taper=.88); RAW["box"](.70, .62, .26, tuple(pc(c, a, 2.42, .62)), "firon", .02, "claw shoe", rz=a+90)
        g = f"Claw {'ABC'[i]}"; group(g); q = lambda r, z: tuple(pc(c, a, r, z)); W = claw([q(2.42, .74), q(2.86, 1.90), q(2.52, 3.34), q(1.50, 4.30), q(.62, 3.90), q(.42, 3.10)], .27, 14, bands=(1, 4, 8), thin=.62)
        u = V((C(a), Sn(a), 0)); [spike5(W[j] + u*.16 + V((0, 0, .1)), (u.x, u.y, .9), .50, .085) for j in (5, 7, 9)]; group("Claw chains"); rchain(tuple(W[7] - V((0, 0, .15))), q(1.98, .66), .10, .15)
    group("Collar"); z = 2.36; r = .80; [RAW["lathe"]([(r+.02, -.10), (r+.10, -.06), (r+.10, .10), (r+.02, .14)], 12, (*c, z), "firon", name="collar", smooth=0)]; hoop(c, r+.09, z-.03, .10, "rust", 12, "collar band", .035); [spike5(pc(c, a, r+.10, z+.02), (C(a), Sn(a), .1), .30, .075) for a in range(18, 378, 60)]
    group("Claw chains"); [rchain(tuple(pc(c, b, .92, z)), tuple(pc(c, a, 2.78, zz-.34)), .16, .15) for a, b, zz in ((249, 249, 3.28), (2, 2, 2.69), (118, 118, 3.0))]
    # ── the ring of blood ──
    group("Blood ring"); curb(c, 1.98, 2.24, -.06, .40, 18, 3, m="dquoin", name="ring curb"); curb(c, 1.40, 1.62, -.06, .38, 14, 4, m="dquoin", name="ring curb"); v = [pc(c, 360*i/40, r_, .23) for i in range(40) for r_ in (1.58, 2.02)]; group("Ring blood"); uvobj("basin blood", v, [(2*i, 2*i+1, (2*i+3) % 80, (2*i+2) % 80) for i in range(40)], [(p.x/1.7, p.y/1.7) for p in v], "bloodm", None, 60); [lamp(tuple(pc(c, a, 1.9, .7)), "blood", 14, .3) for a in (225, 320, 100)]
    group("Trough"); fit(1.10, .62, .64, (0, 2.56, -.06), 71, "dquoin", "trough stone", 0, chips=1, worn=.07, wear=0, taper=.96); RAW["box"](.80, .36, .03, (0, 2.56, .565), "bloodm", 0, "basin blood"); group("Great skull"); fiend_skull((0, 2.90, 1.92), 0, 1.10); [box(1.46-.06*i, .98, .16, (0, 3.42, zz), "firon", 0, "stone strap") for i, zz in enumerate((1.60, 3.10))]
    group("Blood falls"); ribbon([(0, 2.62, 1.82), (0, 2.56, 1.66), (0, 2.54, .60)], (1, 0, 0), (.26, .32), seg=7, seed=5); ribbon([(0, 2.30, .56), (0, 2.22, .50), (0, 2.16, .26)], (1, 0, 0), (.30, .34), seg=4, seed=6)
    # ── iron on the old stones ──
    group("Stone iron")
    for a, zt in TOP.items():
        p = pc(c, a, Rr, 0); [box(1.00-.06*i, .74, .15, (p.x, p.y, z_), "firon", 0, "stone strap", rz=a+90) for i, z_ in enumerate((zt-1.95, zt-.50))]; [spike5((p.x + x*C(a+90), p.y + x*Sn(a+90), zt-.05), (x*C(a+90)*.5, x*Sn(a+90)*.5, 1), l, .10) for x, l in ((-.24, .42), (.02, .66), (.26, .38))]
    for a in (47.5, 132.5): p = pc(c, a, Rr-.34, 3.10); group("Stone iron"); [spike5(pc(c, a+x*9, Rr-.10, 3.45), (0, 0, 1), l, .10) for x, l in ((-1, .45), (0, .70), (1, .45))]; group("Cages"); cage(tuple(pc(c, a, Rr-.18, 3.10)), 1.06, .27, .22, int(a) % 5)
    group("Blood marks"); [tally((pc(c, a, Rr, 0).x, pc(c, a, Rr-.0, 0).y-.36, 1.15), (1, 0, 0), (0, 0, 1), .85, int(a), .036, .17, old=False) for a in ()]
    group("Yard fires"); [cresset((g*2.35, -3.30, .02), 1.25, 26, 5+g, 4) for g in (-1, 1)]; group("Bones"); [skull((x, y, .10), rz, 1.35) for x, y, rz in ((-1.00, -2.42, 20), (-.72, -2.62, -30), (1.02, -2.50, 10), (1.3, -2.26, 60))]
    group("Banners"); [wcloth((pc(c, a, Rr, 0).x, pc(c, a, Rr, 0).y - .47, 2.84), (1, 0, 0), (0, 0, -1), .72, 1.70, 3+i) for i, a in enumerate((249, 291))]; [wcloth(tuple(pc(c, a, Rr+.42, 2.62)), (-Sn(a), C(a), 0), (0, 0, -1), .80, 1.55, 7+i) for i, a in enumerate((47.5, 132.5))]
