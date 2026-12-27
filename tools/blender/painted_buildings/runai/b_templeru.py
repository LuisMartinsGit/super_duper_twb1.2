"""The Temple of Ridan as Runai keep it, 8 x 8 m: the old circle, its great stone, ring stone and altar where they always were, their cracks healed with melted sand. The golden crystal stands free over the altar in a climb of glowing sand.
What makes it Runai's is cloth and stone that floats: awnings from the old stones up towards the crystal, drapes in every opening and under the dome, and pieces of the temple that never touch the ground: its dome, the heads of its two towers, a tent of rest over the west wing. No balloon carries them."""
from kit_tv import *
from kit_ru import iwan, smerlon, corbel_ring, round5, rim5, dome5, finialS, lantern5, sail5, drape5, banner5, carpet5, awning5, silk5, tassel, vortex, grains, seam, palm5, jar5, pot5, cushion5, loop5, corbels5
c = (0, .10); Rr = 3.18                                              # the middle of the old circle, and how far its stones stand from it
KEEP = lambda g, nm: g in ("Underground base", "Old stones: circle", "Old stones: great stone", "Great mark", "Ring stone") or nm in ("altar stone", "altar slab", "path stone", "basin stone")
STONES = {249: 3.28, 291: 3.32, 178: 2.78, 2: 2.69}                 # the four free stones of the circle: angle, height
WINGS = ((104, 160), (20, 76)); FL, ZR = .30, 3.86                    # the arcade's two wings from angle to angle, its floor, its roof
TOWERS = ((155.5, 5.10, .62), (24.5, 5.75, .62)); RT = 3.30          # a tower closes each wing: angle, height, radius
ZD, RD_ = 6.15, 1.30                                                  # the flying dome: its lower edge and its radius
BOB = dict(bob=.045, beat=7.0)
PAV = (122, 3.02, 5.30, .84); HOVER = .34; LIFT = .92                             # the floating tent: angle, distance, floor, radius; how far a tower's head floats above its balcony
def court():
    """Sandstone round the old ring, with a line of light let into it."""
    group("Court"); z = .085
    for r0, r1, n, a0, a1 in ((1.50, 2.30, 4, 168, 247), (1.50, 2.30, 4, 293, 372), (2.46, 3.86, 4, 166, 270-13.5), (2.46, 3.86, 4, 270+13.5, 374)):
        for i in range(n): b0, b1 = a0 + (a1-a0)*i/n + .5, a0 + (a1-a0)*(i+1)/n - .5; sector(r1, r0, .22, at((*c, z-.11 - .012*((i*3) % 2))), b0, b1, "rpave" if (i + (r0 > 2)) % 2 else "rsand", n=3, name="paving", bevel=0)
    for a0, a1 in ((166, 250), (290, 374)): sector(2.45, 2.31, .20, at((*c, z-.085)), a0, a1, "stile", n=8, name="tile line", bevel=0)
def crystal_():
    """The crystal, and the sand that climbs round it."""
    group("Altar light"); zt = .866; raw.lathe([(.62, zt-.04), (.66, zt+.06), (.54, zt+.12), (.50, zt+.24), (.60, zt+.31), (.44, zt+.31)], 14, (*c, 0), "rsilver", name="crystal cup", smooth=0); raw.lathe([(.47, zt+.26), (.30, zt+.33), (0, zt+.37)], 14, (*c, 0), "sung", name="cup light", smooth=40)
    group("Sun crystal"); mover("sun crystal", ["Sun crystal"], "spin", (*c, 3), turn=60.0, bob=.05, beat=6.0); crystal((*c, 1.36), (0, 0, 1), 3.35, .66, 3, 6, tip=.30, foot=.08, belly=.46, name="sun crystal", set_=SUN, turn=8, shards=True)
    lamp((c[0]-.9, c[1]-1.0, 2.7), "holy", 74); lamp((c[0]+.7, c[1]+1.0, 3.6), "holy", 46)
    group("Rising sand"); mover("rising sand", ["Rising sand"], "spin", (*c, 3), turn=15.0); vortex(c, .34, ZD-.30, 1.24, .86, 1.16, None, .85, 3, w=(.30, .24, .17, .20, .28)); grains(c, .6, ZD-.35, 1.15, 1.20, 30, 4, (.022, .042))
def tower(k):
    """A slim sandstone tower with a silver dome, where a wing ends."""
    a, h, r = TOWERS[k]; p = tuple(pc(c, a, RT, 0).to_2d()); group(f"Tower {'AB'[k]}"); z1 = h-.62
    raw.lathe([(r*1.10, -.10), (r*1.10, .55), (r*1.02, .70)], 14, (*p, 0), "rpave", name="tower foot", smooth=0); round5(p, [(r*1.0, .66), (r*.88, z1)], "rblock", "tower drum", 14); R_ = lambda z: r*(1.0 - .12*(z-.66)/(z1-.66))
    for z in (1.60, 2.95): round5(p, [(R_(z)+.002, z), (R_(z)+.035, z), (R_(z+.17)+.035, z+.17), (R_(z+.17)+.002, z+.17)], "rdark", "dark course", 14)
    round5(p, [(R_(z1-.66)+.004, z1-.66), (R_(z1-.66)+.04, z1-.66), (R_(z1-.34)+.04, z1-.34), (R_(z1-.34)+.004, z1-.34)], "stile", "tile band", 14); [loop5(tuple(pc(p, b, R_(z)+.004, z)), b+90, .11, .66) for b, z in ((a+75 if k == 0 else a-75, 2.10), (a, 2.10), (270, 3.35 if k else 3.30))]
    corbel_ring(p, r*.86, z1-.18, .26, .16, 14, .10); round5(p, [(r*.80, z1), (r*1.18, z1), (r*1.18, z1+.24), (r*1.02, z1+.24), (r*1.0, z1+.10), (.02, z1+.10)], "rpale", "tower balcony", 14, smooth=0)
    crystal((*p, z1+.20), (0, 0, 1), .62, .15, 4, 6, name="sun-stone", set_=("sung", "sung", "sung")); lamp((*p, z1+.5), "sun", 16, .1)
    g = f"Head {'AB'[k]}"; group(g); z = z1 + .24 + LIFT; mover(f"head {'ab'[k]}", [g], "bob", (*p, z), bob=.035, beat=5.0 + 1.3*k); R = random.Random(20+k)
    rim5(p, [(r*.50, z), (r*.90, z), (r*.90, z+.40), (r*1.10, z+.46), (r*1.10, z+.58), (r*.50, z+.58)], "rblock", "tower head", 14); round5(p, [(r*.904, z+.10), (r*.95, z+.10), (r*.95, z+.32), (r*.904, z+.32)], "stile", "tile band", 14)
    [fit(.36*R.uniform(.9, 1.15), .26, q, tuple(pc(p, b, r*.72, z-q+.03)), 60+i+9*k, "mega", "hanging stone", b+90, chips=2, worn=.10, wear=.03, rough=.02, taper=1.35) for i, (b, q) in enumerate(((20, .20), (95, .32), (165, .18), (235, .28), (305, .22)))]; dome5(p, z+.56, r*.94, 1.06, 9, fin=.62, rib=.030)
    group("Head sand"); vortex(p, z1+.12, z+.02, .20, .26, .36, None, .6, 2, w=(.08, .12, .10, .12, .16), a0=80*k)
def wing(a0, a1, k):
    """One half of the arcade: two pointed arches with silk and lamplight behind them, a terrace on the roof."""
    s = -1 if k == 0 else 1; b0, b1 = (a0, a1-10) if k == 0 else (a0+10, a1); n = 2; st = (b1-b0)/n; rf = 2.52; W = 2*rf*math.tan(D(st/2)); group("Arcade")
    arc_wall(c, 3.92, 3.92-2.10, a0, a1, -.10, .17, "rpave", "arcade floor", 5); arc_wall(c, 3.90, 3.90-2.28, a0, a1, .10, FL, "rsand", "arcade floor", 5)
    arc_wall(c, 3.88, .26, a0-1, a1+1, FL-.4, .95, "rpave", "arcade wall", 5); arc_wall(c, 3.82, .24, a0-1, a1+1, .95, ZR-.10, "rblock", "arcade wall", 5); [arc_wall(c, 3.86, .20, a0-1, a1+1, z, z+.16, "rdark", "dark course", 5) for z in (1.72,)]
    for i in range(n):
        a = b0 + st*(i+.5); iwan(tuple(pc(c, a, rf, FL-.02)), a-90, W*.68, 2.72, W+.02, ZR-FL-.06, .34, "rblock", None, .11, "stile", 0, name="arcade arch"); P = lambda x, y: ctx_p(tuple(pc(c, a, rf, FL)), a-90, (x, y, 0)); u, v = P(-W*.34, .20), P(W*.34, .20); drape5(u[:2], v[:2], FL+.02, FL+1.98, .44, "purpsilk", "creamsilk", .28, 4); lamp(tuple(pc(c, a, 3.1, 1.9)), "sun", 26, .3)
    [box(.36, .46, ZR-.02+.06, tuple(pc(c, b0 + st*i, 2.46, -.04)), "rsand", 0, "arcade pier", rz=b0+st*i-90) for i in range(n+1)]; [box(.46, .56, .20, tuple(pc(c, b0 + st*i, 2.46, z)), "rpale", 0, "pier band", rz=b0+st*i-90) for i in range(n+1) for z in (.28, 2.02)]
    e = a1 if k == 0 else a0; q = [pc(c, e, r, 0) for r in (2.30, 3.86)]; m = (q[0]+q[1])/2; box(1.56, .24, ZR-FL, (m.x, m.y, FL-.02), "rblock", 0, "end wall", rz=e)                   # towards the great stone
    group("Terrace"); arc_wall(c, 3.94, 3.94-2.22, a0, a1, ZR-.12, ZR+.10, "rpale", "terrace floor", 5); arc_wall(c, 3.94, .20, a0, a1, ZR+.08, ZR+.44, "rblock", "parapet", 5); arc_wall(c, 2.46, .22, a0, a1, ZR+.08, ZR+.32, "rblock", "parapet", 5); arc_wall(c, 2.26, .05, a0+1, a1-1, ZR+.12, ZR+.29, "stile", "tile band", 5) if False else None
    for a in ([a0+5 + i*13.5 for i in range(4)] if k == 0 else [a1-5 - i*13.5 for i in range(4)]): abs(a-TOWERS[k][0]) > 11 and smerlon(pc(c, a, 3.84, ZR+.42), a+90, w=.30, h=.40, t=.14, cap="stile")
    z = ZR+.10; e_ = (a1-12) if k == 0 else (a0+12); jar5(tuple(pc(c, e_, 2.86, z)), .62, "rteal"); cushion5(tuple(pc(c, e_-9*(-s), 2.95, z)), .30, "purpsilk") if False else None
    group("Arcade"); a = b0+st*(1.5 if k == 0 else .5); o = 135 if k == 0 else 45; T = tuple(pc(c, o, 3.90, .30)); iwan(T, o+90, .92, 1.72, 1.30, 2.10, .16, "rblock", "screen", .09, "stile", .06, name="wall niche", proud=True); lamp(tuple(pc(c, o, 4.35, 1.4)), "sun", 14, .2)
    group("Awnings"); awning5(tuple(pc(c, o, 3.92, 2.92)), o+90, 1.42, .82, .50, "psail" if k else "purpsilk", stripes=5, z_=-.05)
    group("Hangings"); q = pc(c, b0+st, 2.18, ZR+.02); banner5(tuple(q), (-Sn(b0+st), C(b0+st), 0), .50, 1.75, 11+k, m="purpsilk")
    group("Banners"); am = b0+st*.5 if k == 0 else b0+st*1.5; [banner5(tuple(pc(c, a, 3.98, 3.40)), (-Sn(a), C(a), 0), .62, 1.75, 3+k+i) for i, a in enumerate((am+(6 if k == 0 else -6),))]
def awnings():
    """Shade: two great sails from the four free stones up to ropes that hang from the dome, and one over the east terrace."""
    group("Great awnings")
    for a, b, k in ((178, 249, 0), (2, 291, 1)):
        g = 1 if k == 0 else -1; A, B = pc(c, a + g*15, 1.98, 4.42), pc(c, b - g*13, 1.98, 4.62); D_, C_ = pc(c, a + g*3, Rr-.12, STONES[a]+.12+HOVER), pc(c, b - g*3, Rr-.12, STONES[b]+.30)
        sail5(tuple(A), tuple(B), tuple(C_), tuple(D_), .20, .22, 5, .05, 3, .22, "psail", "creamsilk", .13, 26, 10, .4+k, name="shade sail")
        for q, e in ((A, a + g*15), (B, b - g*13)): t = pc(c, e, RD_*1.10, ZD+.16); raw.tube([q, q.lerp(t, .5) - V((0, 0, .05)), t], .030, "creamcord", 5, "awning rope", smooth=0); raw.lathe([(.06, -.05), (.06, .05)], 6, m="rsilver", T=frame(q, (0, 0, 1), (C(e), Sn(e), 0)), name="awning ring", smooth=0)
    group("Terrace silk"); k = 1; a, h, r = TOWERS[k]; A, B = pc(c, a+6, RT+.42, h-.74), pc(c, 90-13.5, 3.66, ZR+1.42); D_, C_ = pc(c, a+13, 2.50, ZR+.86), pc(c, 90-13.5, 2.50, ZR+.98)
    sail5(tuple(A), tuple(B), tuple(C_), tuple(D_), .14, .26, 4, .05, 2, .14, "tealsilk", "creamsilk", .10, 20, 9, 1.6, name="terrace silk"); [raw.bar(V((q.x, q.y, ZR+.05)), q + V((0, 0, .08)), .11, .11, "cedar", "silk post") for q in (B, C_, D_)]
def hanging(p, a, r, w, z0, z1, m, ph=0., tie=.62, lean=.10, pleats=5):
    """A drape that follows a ring: gathered at its tie, blown out a little below it."""
    def f(u, v): pin = math.exp(-((v-tie)/.13)**2); b = a + (u-.5)*w*(1 - .10*v - .42*pin); q = r + .045*math.sin(2*math.pi*pleats*u + ph + 1.1*v)*(.5+.6*v) + lean*max(0, v-tie)*1.6 - .05*pin; return pc(p, b, q, z1 + (z0-z1)*v)
    silk5(f, pleats*4, 10, m, "hanging drape", solid=.014, v1=.92); silk5(f, pleats*4, 1, "creamsilk", "hanging hem", solid=.014, v0=.92, Lv=.2); tassel(tuple(f(.5, tie) + V((C(a)*.07, Sn(a)*.07, 0))), .22, "tealsilk")
def flying_dome():
    """The dome, on a ring of the temple's own stone, with nothing under it but the light; silk hangs from its ring."""
    mover("flying dome", ["Flying dome", "Dome drapes"], "bob", (*c, ZD), **BOB); group("Flying dome"); r = RD_; z = ZD
    rim5(c, [(r*.70, z-.02), (r*1.02, z-.02), (r*1.10, z+.10), (r*1.10, z+.26), (r*1.02, z+.32), (r*1.02, z+.62), (r*1.10, z+.68), (r*1.10, z+.80), (r*.72, z+.80)], "rpale", "dome ring stone", 24); rim5(c, [(r*1.02, z+.34), (r*1.055, z+.34), (r*1.055, z+.60), (r*1.02, z+.60)], "stile", "tile band", 24)
    R = random.Random(9); [fit(.62*R.uniform(.9, 1.1), .42, h, tuple(pc(c, a, r*.86, z-h+.04)), 90+i, "mega", "hanging stone", a+90, chips=2, worn=.10, wear=.03, rough=.02, taper=1.30) for i, (a, h) in enumerate(((15, .34), (75, .50), (135, .36), (195, .46), (255, .32), (315, .44)))]          # it was torn from the old house
    raw.lathe([(r*.72, z+.10), (r*.40, z+.26), (0, z+.30)], 16, (*c, 0), "sandm", name="burning heart", smooth=40); lamp((c[0]-.3, c[1]-.3, z-.35), "sun", 46, .5); dome5(c, z+.80, r*.97, .86, 12, fin=.95, rib=.036)
    group("Dome drapes"); n = 8                                                       # a canopy: a short hem of swags all the way round, four long drapes between the winds
    for i in range(n):
        a = 360*i/n + 22.5; f = lambda u, v, a=a: pc(c, a + (u-.5)*45, r*1.115 + .02 + .03*math.sin(math.pi*u)*v, z + .12 - (.16 + .40*math.sin(math.pi*u)**.8)*v); silk5(f, 8, 3, "psail", "dome swag", solid=.014, v1=.80); silk5(f, 8, 1, "creamsilk", "dome swag hem", solid=.014, v0=.80, Lv=.2); tassel(tuple(pc(c, a-22.5, r*1.16, z+.0)), .30, "purpsilk")
    for i, a in enumerate((45, 135, 200, 340)): hanging(c, a, r*1.03, 40, z-(1.75 if i < 2 else 1.45), z+.0, "purpsilk", i*1.4)
def pavilion():
    """A tent of rest over the west wing: a round floor broken out of the old gallery, with a roof of the player's silk, and sand rising under it."""
    a, d, z, r = PAV; p = tuple(pc(c, a, d, 0).to_2d()); group("Pavilion"); mover("pavilion", ["Pavilion"], "bob", (*p, z), bob=.05, beat=8.5); R = random.Random(4)
    round5(p, [(0, z-.16), (r*.86, z-.16), (r, z-.06), (r, z+.08), (.02, z+.08)], "rpale", "pavilion floor", 16, smooth=0); [fit(.50*R.uniform(.9, 1.1), .40, h, tuple(pc(p, b, r*.55, z-.10-h)), 130+i, "mega", "hanging stone", b+90, chips=2, worn=.10, wear=.03, rough=.02, taper=1.4) for i, (b, h) in enumerate(((10, .34), (82, .22), (150, .40), (222, .28), (295, .36)))]
    n = 6; [raw.lathe([(.055, 0), (.040, .05), (.036, 1.18), (.06, 1.24)], 6, tuple(pc(p, b, r*.86, z+.06)), "cedar", name="tent post", smooth=0) for b in range(0, 360, 60)]
    def roof(u, v): q = 6*u % 1; s_ = math.sin(math.pi*q); return pc(p, 360*u, .05 + (r*1.16 - .05)*v*(1 - .07*s_*v), z + 1.24 + .98*(1-v)**1.7 - .06*s_*v)
    silk5(roof, 36, 7, "psail", "tent roof", solid=.016, v1=.88); silk5(roof, 36, 1, "creamsilk", "tent hem", solid=.016, v0=.88, Lv=.2)
    for i in range(n): f = lambda u, v, i=i: roof((i+u)/n, 1) - V((0, 0, (.05 + .20*math.sin(math.pi*u)**.7)*v)); silk5(f, 6, 2, "purpsilk", "tent swag", solid=.014)
    raw.lathe([(.10, 0), (.12, .06), (.05, .12), (.08, .22), (.03, .30), (0, .56)], 8, (*p, z+2.16), "rsilver", name="tent finial", smooth=30); [hanging(p, b, r*.88, 44, z+.10, z+1.24, m, b, .6, .03, 4) for b, m in ((30, "creamsilk"), (90, "purpsilk"), (150, "creamsilk"), (210, "purpsilk"))]
    cushion5((p[0]+.1, p[1]-.2, z+.09), .32, "tealsilk", 20); cushion5((p[0]+.34, p[1]+.16, z+.09), .26, "purpsilk", 70); lamp((p[0], p[1], z+.9), "sun", 16, .2)
    group("Pavilion sand"); mover("pavilion sand", ["Pavilion sand"], "spin", (*p, z), turn=24.0); vortex(p, ZR+.14, z-.30, .20, .30, .50, None, .7, 2, w=(.10, .15, .12, .14, .18))
def moorings():
    """Three ropes keep the dome from drifting off: to the towers and the great stone."""
    group("Moorings"); z = ZD+.18; T = [(*pc(c, TOWERS[k][0], RT-.60, TOWERS[k][1]-.46),) for k in (0, 1)] + [(0, 3.05, 5.02)]
    for p in T: p = V(p); d = V((p.x-c[0], p.y-c[1], 0)).normalized(); q = V((*c, z)) + d*RD_*1.12; raw.tube([p.lerp(q, i/6) - V((0, 0, .22*4*(i/6)*(1-i/6))) for i in range(7)], .042, "rope", 5, "mooring rope", smooth=0); raw.lathe([(.12, -.08), (.12, .08)], 8, m="rsilver", T=frame(p, (0, 0, 1), d), name="mooring ring", smooth=0)
def stones():
    """What has been done to the old stones."""
    group("Stone caps")
    for a, zt in STONES.items():
        if a in (178, 2): raw.lathe([(.30, zt-.02), (.20, zt+.02), (0, zt+.03)], 10, (*pc(c, a, Rr, 0).to_2d(), 0), "sung", name="cap light", smooth=0); zt += HOVER
        p = pc(c, a, Rr, 0); rz = a+90; box(1.00, .74, .16, (p.x, p.y, zt-.06), "rpale", 0, "stone cap", rz=rz); box(.80, .56, .12, (p.x, p.y, zt+.09), "rteal", 0, "stone cap", rz=rz)
        if a in (178, 2): raw.lathe([(.22, 0), (.26, .05), (.20, .12), (.13, .16), (.24, .30), (.24, .36), (.16, .36)], 10, (p.x, p.y, zt+.20), "rsilver", name="fire bowl", smooth=0); crystal((p.x, p.y, zt+.42), (0, 0, 1), .56, .16, int(a), 6, name="sun-stone", set_=("sung", "sung", "sung")); lamp((p.x, p.y-.3, zt+.9), "sun", 14, .15)
    y = 3.42; box(1.24, .98, .20, (0, y, 5.36), "rpale", 0, "stone cap", rz=2); box(1.02, .80, .14, (0, y, 5.55), "rteal", 0, "stone cap", rz=2); raw.lathe([(.36, 0), (.38, .08), (.22, .16), (.16, .30), (.26, .44), (.22, .62), (.08, .74), (.05, 1.0), (0, 1.35)], 10, (0, y, 5.68), "rsilver", name="great finial", smooth=30)
    group("Healed stones")
    for a, h, j in ((249, 2.7, 0), (291, 2.9, 1)): p = pc(c, a, Rr+.0, h); seam((p.x + (.26 if j else -.26), p.y-.36, h), (0, -1, 0), 1.9, 40+j, .040, wild=.34, forks=1)
    for a, h, j in ((178, 2.3, 2), (2, 2.2, 3)): p = pc(c, a, Rr, h); seam((p.x + (.34 if a == 2 else -.34), p.y-.1, h), (1 if a == 2 else -1, 0, 0), 1.6, 40+j, .036, wild=.34, forks=1)
    seam((-.36, 2.99, 3.45), (0, -1, 0), 2.1, 47, .040, (.1, 0, -1), .30, 1)
    group("Banners"); [banner5((pc(c, a, Rr, 0).x, pc(c, a, Rr, 0).y-.46, 2.98), (1, 0, 0), .60, 1.70, i) for i, a in enumerate((249, 291))]
def rest():
    """For those who come in from the sun."""
    group("Rest"); palm5((3.02, -2.28, .02), 2.30, (-.22, .05), 5, .78, 9); jar5((1.98, -2.60, .03), .62); jar5((1.62, -2.32, .03), .44, "rteal"); water = at((2.60, -1.86, .485), rz=50); obj("spring water", [water @ V((x*.40, y*.27, .008)) for x, y in ((-1, -.7), (-.7, -1), (.7, -1), (1, -.7), (1, .7), (.7, 1), (-.7, 1), (-1, .7))], [tuple(range(8))], "water", 0)
    carpet5((-2.05, -1.72, .125), (.78, .62, 0), (-.62, .78, 0), .86, 1.36, "rug1", .004); cushion5((-1.72, -1.50, .14), .30, "purpsilk", 20); cushion5((-2.40, -2.02, .10), .28, "tealsilk", 50); pot5((-3.02, -.92, .06), 1.25, 3)
def temple(L=1):
    old("temple", KEEP, dict(goldd="sung", goldh="sung")); court(); crystal_(); stones(); [wing(a0, a1, k) for k, (a0, a1) in enumerate(WINGS)]; [tower(k) for k in (0, 1)]; awnings(); flying_dome(); pavilion(); moorings(); rest()
