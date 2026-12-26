"""Alanthor's Battle Tower, the tower that stands by itself: the stone wall's gun tower on a plot of its own, 4 x 4 m, at three levels. All four sides are the same but for the door, which is in front (-y).
It is a tall and slender tower from the first level on, and no level is taller than the one before: its foot, its columns, its eave and its gun stay where they are (EAVE to HIGH), and what a level adds is ornament. Its courses, columns, roofs and turret are those of the wall of the same level.
Level 1: a long slanted shaft with a slit in it, a lit storey, a plain roof, a gun under a gold point. Level 2: jars of aether on a ledge, slits lit by aether, enamel on the roof, coils on the gun, a lamp on its point. Level 3: battlements with the owner's shields, an engine of aether in the open head, columns that go up through the roof as the wall's pylons and carry lamps, two barrels.
The owner's colour is on its bands, roofs, turret and shields, and on a banner on each side."""
from al_walls import *
SIDES4 = (0, 90, 180, 270)                                             # how far the parts of a side are turned; 0 is the front
DEEP = 1.80                                                            # its base, for the steepest slope a plot of 4 m may lie on
EAVE, RIDGE, GUN, HIGH = 7.66, 8.30, 8.36, 10.50                       # at every level: where its roof begins and ends, what its turret stands on, its tip. It may not be taller than the Fortress of level 1 (check.py)
BIG = 1.02                                                             # how large its turret is beside those of the wall of level 1
def at4(rz, u, out, z): return (out*Sn(rz) + u*C(rz), -out*C(rz) + u*Sn(rz), z)      # a place on a side: u along it, out from the middle
def foot4(P, h0, seed, L=1.05):
    """What is under the ground, closed on all four sides, and the slanted courses on it."""
    group("Underground base"); R = random.Random(seed+40); f = P.f+.02; n = round(DEEP/.62); h = (DEEP-.06)/n; O["box"](2*f-.40, 2*f-.40, DEEP-.10, (0, 0, -DEEP), "megadark", 0, "base core")
    for j in range(n):
        for q, rz in enumerate(SIDES4):
            e = f if q % 2 == j % 2 else f-.35                          # the corners go over and under
            us = cuts(-e, e, 3, R, .12); [stone(b-a-.012, .34, h-.012, at4(rz, (a+b)/2, f-.17, -.06-h*(j+1)), seed*50 + j*20 + q*4 + i, "mega", "base stone", rz, 0, 0, .03, .016) for i, (a, b) in enumerate(zip(us, us[1:]))]
    rbase(-P.t, P.t, P, rows(P.h, h0), seed, (P.f-P.t, P.f-P.t), L=L, Ls=L)
def bands4(P, z, w, h=.17):
    group("Wall band"); y = P(z+h/2)+.015; [pband(at4(rz, -w, y, 0)[:2], at4(rz, w, y, 0)[:2], z, h, .05, False) for rz in SIDES4]
def posts4(c, z1, r, P, bands, head=False): group("Posts"); [col(sx*c, sy*c, z1, r, P, c, P.h, bands, head=head) for sx in (-1, 1) for sy in (-1, 1)]
def door4(P, h, w=.84, deep=.72): group("Lift doors"); ground_door(at4(0, 0, P.f, 0), 0, w, h, deep=deep)
def lattice4(us, y, z, w, h, lit="warm", bars=3): [lattice(at4(rz, u, y, z), rz, w, h, lit, bars) for rz in SIDES4 for u in us]
def loops4(us, y, z, h, w, lit="aether", sides=SIDES4): [arrow_loop(at4(rz, u, y, z), rz, h, w, lit) for rz in sides for u in us]
def beams4(w, y, z, a=.10, b=.15, m="red", name="gallery beam"):
    """One along each side. Those on the left and the right are of two lengths, or they would stick out when the front of the head has fallen."""
    [bar(V(at4(rz, u, y, z)), V(at4(rz, v, y, z)), a, b, m, name) for rz in SIDES4 for u, v in (((-w, 0), (0, w)) if rz % 180 else ((-w, w),))]
def eave4(w, y, z, n=3, out=.10):
    beams4(w, y, z, .15, .17, "red", "eave beam")
    for rz in SIDES4:
        for i in range(n): u = -w + 2*w*(i+.5)/n; O["box"](.12, .34, .13, at4(rz, u, y+out, z+.03), "redd", 0, "bracket", rz=rz); O["box"](.13, .05, .14, at4(rz, u, y+out+.17, z+.025), "gold", 0, "bracket end", rz=rz)
def slab4(w, h, z, m="stone2", name="string course"): O["box"](2*w, 2*w, h, (0, 0, z), m, 0, name)
def banners4(y, z, w, ls): group("Banners"); [cloth(at4(rz, 0, y, z), (C(rz), Sn(rz), 0), (0, 0, -1), w, l) for rz, l in zip(SIDES4, ls)]
def gun4(L):
    """The turret, at the same place and of the same size at every level, and its point, up to HIGH."""
    O["box"](1.66, 1.66, .05, (0, 0, RIDGE-.02), "tile", 0, "roof crown")          # or one looks in at the corners round the turntable
    with scaled((0, 0), GUN, BIG): turret((0, 0), GUN, L, tip=False)
    group("Turret"); z = GUN + 1.44*BIG; h = HIGH - z
    if L == 1: O["lathe"]([(.055, 0), (.095, .10), (.045, .20), (.032, .32), (0, h)], 8, (0, 0, z), "gold", name="finial tip", smooth=0); return
    O["cyl"](.032, h-.20, (0, 0, z), "dkiron", 6, name="aerial"); [O["torus"]((0, 0, z+.13+.115*i), .165-.028*i, .032, m="copper", n=14, k=4, name="aerial coil") for i in range(L)]; O["lathe"]([(0, 0), (.080, .07), (.095, .14), (.050, .23), (0, .28)], 8, (0, 0, HIGH-.28), "aether", name="aerial lamp", smooth=0)
@piece("battletower1", "Battle Tower, level 1", 2.0, 2.0, DEEP)
def battle1():
    P = Prof(1.86, 1.00, 6.10, 1.40); foot4(P, .66, 27, .95); bands4(P, 2.50, .84); posts4(1.27, EAVE, .150, P, (7.22,)); door4(P, 1.62, .82); group("Loops"); loops4((0,), P(1.55)+.05, 1.36, .74, .46, "warm", SIDES4[1:])
    group("Storey"); slab4(1.18, .17, 6.10); twall(-.99, .99, .99, 6.25, 7.58); lattice4((-.36, .36), .985, 6.64, .42, .62); beams4(.94, 1.03, 6.40); eave4(.96, 1.07, 7.52)
    group("Roof"); hip((0, 0), 1.60, 1.60, .82, .82, EAVE, RIDGE); gun4(1); banners4(1.27, 5.86, .70, (2.3, 2.3, 2.3, 2.3))
@piece("battletower2", "Battle Tower, level 2", 2.0, 2.0, DEEP)
def battle2():
    P = Prof(1.88, 1.05, 5.00, 1.30); foot4(P, .82, 28, 1.05); bands4(P, 3.84, .80, .20); posts4(1.30, EAVE, .165, P, (4.7, 7.14)); door4(P, 1.75, .88, .76); group("Loops"); loops4((0,), P(2.23)+.05, 2.05, .84, .52, sides=SIDES4[1:])
    group("Storey"); slab4(1.26, .18, 5.00); rbase(-.98, .98, Prof(1.02, .98, 1.04, 1., 5.16), rows(1.04, .52), 33, (.04, .04), grp="Upper courses")
    group("Storey"); slab4(1.18, .16, 6.20); twall(-.98, .98, .98, 6.34, 7.58); lattice4((-.36, .36), .975, 6.68, .42, .62); beams4(.93, 1.02, 6.46); eave4(.95, 1.06, 7.52, 3, .12)
    group("Aether tanks"); [aether_tank(at4(rz, u, 1.16, 5.16), .72, .125) for rz in SIDES4 for u in (-.50, 0, .50)]
    group("Roof"); hip2((0, 0), 1.64, 1.64, .82, .82, EAVE, RIDGE); gun4(2); banners4(1.36, 4.90, .76, (2.0, 1.5, 1.5, 1.5))
@piece("battletower3", "Battle Tower, level 3", 2.0, 2.0, DEEP)
def battle3():
    P = Prof(1.90, 1.12, 4.70, 1.25); foot4(P, .94, 29, 1.2); bands4(P, 3.84, .82, .22); door4(P, 1.95, .94, .80); group("Loops"); loops4((0,), P(2.30)+.05, 2.10, .92, .56, sides=SIDES4[1:]); W = 1.34
    posts4(W, 8.32, .18, P, (4.7, 7.10)); [(O["cyl"](.255, .09, (sx*W, sy*W, 7.90), "gold", 12, name="post ring"), [O["torus"]((sx*W, sy*W, 8.07+.14*i), .22, .048, m="copper", n=12, k=5, name="coil") for i in range(2)], aether_drop((sx*W, sy*W, 8.32), .60, .155)) for sx in (-1, 1) for sy in (-1, 1)]
    D = 5.00; group("Wall head"); slab4(1.38, .28, 4.68, "ashlar", "wall head"); group("Walk"); paves(-1.18, 1.18, -1.18, 1.18, D, 3, 3, 35)
    group("Battlements"); beams4(1.08, 1.15, D-.02, .05, .05, "aether", "walk light"); [O["box"](2.24, .25, .42, at4(rz, 0, 1.26, D-.03), "ashlar", 0, "parapet", rz=rz) for rz in SIDES4]; [merlon(*at4(rz, 0, 1.26, 0)[:2], rz, D+.39, .98, .46, .30, True, .41) for rz in SIDES4]
    coil_engine((0, 0), D+.02, 7.14, .39, 5, 6, 34); group("Roof"); beams4(1.48, 1.30, 7.41, .23, .27, "red", "pavilion beam"); O["box"](2.60, 2.60, .10, (0, 0, 7.53), "timber", 0, "passage ceiling"); hip2((0, 0), 1.64, 1.64, .82, .82, EAVE, RIDGE); gun4(3); banners4(1.42, 4.56, .84, (2.0, 1.2, 1.2, 1.2))
