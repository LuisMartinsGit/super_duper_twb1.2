"""Alanthor's stone wall: every piece at its three levels, from the Fortress's own parts. x runs along the wall, both faces are the same. Everywhere the stone leans back, and every level is higher and thicker than the one before.
Level 1, Stone: a slanted wall no thicker than the palisade it takes the place of, under a tiled coping. Level 2, Battlemented: twice as thick, battlements under a roof with an aether main on its ridge; ballista towers rise above it. Level 3, Shielded: a rampart with an open walk 6 m up between shields and red pylons; its towers, hubs and gate are monuments, and it carries cannon towers too."""
from wparts import *
SET, INFO = {}, {}
def piece(key, title, hx, hy, deep):
    def w(f): SET[key] = f; INFO[key] = dict(title=title, hx=hx, hy=hy, deep=deep); return f
    return w
S1, S2, S3 = Prof(.86, .39, 2.70, 1.0), Prof(1.75, .98, 3.96, 1.08), Prof(2.95, 1.90, 5.60, 1.18)                     # the curtain's slant at each level
W0 = 1.98                                                              # half the gateway
def curtain(P, h0, L, seed=1, Lb=1.3): under(-1.5, 1.5, P.f+.02, 1.55, seed, L=Lb); body(-1.5, 1.5, P, rows(P.h, h0), seed, L=L)
def bands(x0, x1, P, z, h=.17, cx=0): group("Wall band"); [band(x0, x1, P(z+h/2)+.015, z, g, h) for g, _ in SIDES2]
def bands8(P, z, h=.17, inn=.06):
    group("Wall band"); y = P(z+h/2)+.015; w = y*math.tan(math.pi/8)-inn
    for a in range(0, 360, 45): pband((y*C(a) + w*Sn(a), y*Sn(a) - w*C(a)), (y*C(a) - w*Sn(a), y*Sn(a) + w*C(a)), z, h, .05, False)
def hub_base(P, h0, seed, k2=1.7, deep=1.8): drum(Prof(P.f, P.f, deep, 1., -deep), rows(deep-.06, .62), seed+9, "Underground base", m=("mega", "mega"), nm="base stone", k2=k2); drum(P, rows(P.h, h0), seed, k2=k2)
def tower_base(P, xt, flare, h0, seed, L=1.15, deep=1.55): under(-xt-flare, xt+flare, P.f+.02, deep, seed, L=L+.2); rbase(-xt, xt, P, rows(P.h, h0), seed, (flare, flare), L=L)
def gate_base(P, xo, flare, h0, seed, L=1.15, deep=1.6):
    under(-xo-flare, xo+flare, P.f+.02, deep, seed, L=L+.3); rbase(-xo, -W0, P, rows(P.h, h0), seed, (flare, 0), L=L); rbase(W0, xo, P, rows(P.h, h0), seed+1, (0, flare), L=L)
    group("Threshold"); paves(-W0+.02, W0-.02, -P.f+.05, P.f-.05, .05, 3, 3, seed, "mega", .26, "threshold stone")
def storey8(z0, z1, ap, lit=("warm",), win=(.46, .56), zw=None, m="cream", c=(0, 0)):
    """A plastered storey with a barred, lit window on every side."""
    octo(c, [(ap, z0), (ap, z1)], m, "upper wall"); [lattice(side8(k, ap-.012, zw or (z0+z1-win[1])/2, c=c)[0], 45*k+90, win[0], win[1], lit[k % len(lit)], 3) for k in range(8)]
def ring8o(ap, z, h=.16, out=.08, m="stone2", name="string course"): octo((0, 0), [(ap, z), (ap+out, z+.05), (ap+out, z+h), (ap*.7, z+h)], m, name)
def cone(r0, z0, r1, z1, n=12, blue=(.10, .34), open_=False, name="tower roof"):
    """Tiled cone with a toothed gold rim and the owner's enamel ring, like the turrets of the Fortress."""
    a0 = 180/n; tiled_cone((0, 0), r0, z0, r1, z1, n, 1, a0=a0, pitch=.125, rib=.024, name=name); q = lambda u: (r0 + (r1-r0)*u, z0 + (z1-z0)*u + .034); (a, za), (b, zb) = q(blue[0]), q(blue[1]); open_ring(a, za, b, zb, "player", "roof ring", n, a0)
def face_banners(xs, y, z, w, l): group("Banners"); [cloth((x, g*y, z), (1 if g < 0 else -1, 0, 0), (0, 0, -1), w, l) for g in (-1, 1) for x in xs]
def gate_doors(y, h, lit, R=.40): [leaf(f"Door {n}", x, q, f, w=1.92 if abs(x) > 1.9 else 1.77, h=h, lit=lit, R=R) for n, x, q, f in (("one", -1.95, -y, -1), ("two", 1.95, -y, -1), ("three", -1.80, y, 1), ("four", 1.80, y, 1))]
def gate_head(P, z0, z1, d=.52):
    """What the passage is roofed with: a stone beam over each mouth, the ceiling, dark door frames."""
    y = P(z0); group("Gate head"); [O["box"](4.10, d, z1-z0, (0, g*(y-d/2+.02), z0), "ashlar", 0, "door head") for g in (-1, 1)]; O["box"](4.0, 2*y-2*d+.1, .20, (0, 0, z1-.24), "timber", 0, "passage ceiling"); [O["box"](4.02, .14, .15, (0, g*(y+.03), z0-.02), "black", 0, "door frame") for g in (-1, 1)]; [O["box"](.15, .14, z0, (s*1.96, g*(y+.03), 0), "black", 0, "door frame") for s in (-1, 1) for g in (-1, 1)]
def hip2(c, a, b, ra, rb, z0, z1, nm="tower roof", blue=(.12, .36), step=.34): hip(c, a, b, ra, rb, z0, z1, step, nm); blue and hip_band(c, a, b, ra, rb, z0, z1, *blue)
# ── level 1 ──
@piece("wallseg1", "Stone Wall, section", 1.5, .95, 1.55)
def seg1():
    curtain(S1, .60, 1.15); bands(-1.5, 1.5, S1, 2.06); group("Posts"); [(col(0, g*.665, 3.06, .135, S1, .665, 2.7, (2.60,)), pylon_top(0, g*.665, 3.06, 1)) for g in (-1, 1)]
    group("Coping"); coping(-1.5, 1.5, 2.70, 0, .54, .16); [bar(V((-1.5, g*.60, 2.95)), V((1.5, g*.60, 2.95)), .12, .15, "red", "eave beam") for g in (-1, 1)]; O["box"](2.996, .92, .22, (0, 0, 2.84), "cream", 0, "coping wall")
    group("Roof"); gable(-1.5, 1.5, .80, 3.03, 3.55, .30); bar(V((-.16, 0, 3.62)), V((.16, 0, 3.62)), .23, .22, "gold", "ridge cap")
@piece("wallhub1", "Stone Wall, tower where walls meet", 2.06, 2.06, 1.8)
def hub1():
    P = Prof(2.04, 1.32, 3.2, 1.05); hub_base(P, .66, 5); bands8(P, 2.44); group("Posts"); [col(x, y, 4.46, .15, lambda z: P(z)*RIM, 1.84, 3.2, (2.0, 4.06), a) for x, y, a in corners8(1.84)]
    group("Storey"); ring8o(1.34, 3.2, .16, .12); storey8(3.34, 4.38, 1.30, win=(.44, .56)); ring8o(1.46, 4.30, .20, .36, "redd", "roof plate"); group("Roof"); cone(2.0, 4.50, .40, 5.72)
    group("Lantern"); z = 5.66; O["lathe"]([(.46, z), (.46, z+.12), (.36, z+.16)], 8, m="gold", name="lantern seat", smooth=0); O["cyl"](.27, .40, (0, 0, z+.14), "warm", 8, name="lantern"); [O["box"](.075, .075, .42, (.30*C(a), .30*Sn(a), z+.14), "dkiron", 0, "lantern post", rz=a) for a in range(0, 360, 90)]; O["lathe"]([(.46, z+.52), (.40, z+.60), (.10, z+.92)], 8, m="tilep", name="lantern roof", smooth=0); O["lathe"]([(.47, z+.50), (.47, z+.55), (.40, z+.56)], 8, m="gold", name="lantern rim", smooth=0); knob(0, 0, z+.86, .12); lamp((0, 0, z+.34), "sun", 14, .2)
@piece("walltower1", "Stone Wall, gun tower", 1.90, 2.06, 1.55)
def tower1():
    P = Prof(2.04, 1.30, 3.3, 1.05); tower_base(P, 1.18, .62, .66, 7); bands(-1.10, 1.10, P, 2.50); posts = [(sx*1.42, sy*1.60) for sx in (-1, 1) for sy in (-1, 1)]; group("Posts"); [col(x, y, 4.90, .155, P, 1.60, 3.3, (4.5,)) for x, y in posts]
    group("Storey"); O["box"](2.62, 2.92, .15, (0, 0, 3.30), "stone2", 0, "string course"); twall(-1.12, 1.12, 1.28, 3.45, 4.82); windows((-.44, .44), 1.275, 3.86, .50, .58); end_windows(1.115, (-.58, .58), 3.86, .48, .58, "warm"); [bar(V((-1.08, g*1.32, 3.60)), V((1.08, g*1.32, 3.60)), .10, .15, "red", "gallery beam") for g in (-1, 1)]; eave_beam(-1.10, 1.10, 1.36, 4.76, 3, .10)
    group("Roof"); hip((0, 0), 1.74, 1.94, .90, 1.0, 4.90, 5.50); turret((0, 0), 5.56, 1); face_banners((0,), 1.60, 3.20, .74, 1.45)
TRAIN = [("great wheel", -.50, .02, .47, 38, "brass", 6, 1), ("second wheel", .30, .08, .33, 26, "copper", 5, -1), ("third wheel", .80, -.12, .23, 18, "brass", 4, 1)]
@piece("wallgate1", "Stone Wall, gate", 4.9, 2.06, 1.6)
def gate1():
    P = Prof(2.04, 1.34, 3.3, 1.05); gate_base(P, 4.30, .60, .66, 9); bands(2.40, 4.14, P, 2.50); bands(-4.14, -2.40, P, 2.50); GP = [(s*x, g*1.62) for s in (-1, 1) for x in (2.24, 4.42) for g in (-1, 1)]; group("Posts"); [col(x, y, 4.90, .155, P, 1.62, 3.3, (4.5,)) for x, y in GP]; gate_head(P, 2.84, 3.45); [seal_wheel((0, g*1.52, 3.30), rz, .36) for g, rz in SIDES2]; gate_doors(1.20, 2.74, "warm")
    group("Flank storeys"); c = 3.30
    for s in (-1, 1): O["box"](2.46, 2.96, .15, (s*c-s*.10, 0, 3.30), "stone2", 0, "string course"); twall(s*c-1.02, s*c+1.02, 1.28, 3.45, 4.82); windows((s*c-.40, s*c+.40), 1.275, 3.86, .46, .58); [bar(V((s*c-.98, g*1.32, 3.60)), V((s*c+.98, g*1.32, 3.60)), .10, .15, "red", "gallery beam") for g in (-1, 1)]; eave_beam(s*c-1.0, s*c+1.0, 1.36, 4.76, 2, .10)
    group("Flank roofs"); [(hip((s*3.34, 0), 1.42, 1.94, .16, .80, 4.90, 5.70, nm="flank roof"), knob(s*3.34, -.72, 5.66, .11), knob(s*3.34, .72, 5.66, .11)) for s in (-1, 1)]
    group("Gatehouse"); twall(-2.10, 2.10, 1.18, 3.45, 5.24); windows((-1.5, -.5, .5, 1.5), 1.175, 4.26, .58, .60); [O["box"](.15, .15, 1.74, (x, g*1.20, 3.46), "red", 0, "wall post") for x in (-2.03, -1.0, 0, 1.0, 2.03) for g in (-1, 1)]; [bar(V((-2.08, g*1.24, 4.02)), V((2.08, g*1.24, 4.02)), .10, .15, "red", "gallery beam") for g in (-1, 1)]; [band(-1.96, 1.96, 1.20, 3.64, g, .20) for g, _ in SIDES2]
    a, b, ra, z0, z1 = 2.52, 1.74, 1.55, 5.26, 6.42; group("Gatehouse roof"); O["box"](2*a-.3, 2*b-.4, .10, (0, 0, z0-.07), "timber", 0, "roof plate"); tiled_hip((0, 0), a, b, ra, .001, z0, z1, .30, sides=(1, 3), name="gatehouse roof", hip=.036); X0, X1, u0, u1 = -1.12, 1.12, .14, .86; [open_slope(g, 0, a, b, ra, z0, z1, X0, X1, u0, u1) for g in (-1, 1)]; [clockwork(g, 0, b, z0, z1, X0, X1, u0, u1, TRAIN) for g in (-1, 1)]
    bar(V((-ra-.10, 0, z1+.05)), V((ra+.10, 0, z1+.05)), .14, .15, "tilep", "roof ridge"); [bar(V((s*(ra+.02), 0, z1+.055)), V((s*(ra+.22), 0, z1+.055)), .19, .21, "gold", "ridge cap") for s in (-1, 1)]; [flag((s*1.40, 0, z1-.03), 1.75, .46, 1.05) for s in (-1, 1)]; face_banners((-3.30, 3.30), 1.64, 3.20, .80, 1.50)
# ── level 2: twice as thick, battlements under a roof, coils and aether mains ──
@piece("wallseg2", "Battlemented Wall, section", 1.5, 1.80, 1.55)
def seg2():
    curtain(S2, .76, 1.30, 2, 1.45); bands(-1.5, 1.5, S2, 3.16, .20); group("Posts"); [col(0, g*1.25, 5.10, .165, S2, 1.25, 3.96, (4.70,)) for g in (-1, 1)]
    group("Wall head"); O["box"](2.996, 2.40, .22, (0, 0, 3.95), "ashlar", 0, "wall head"); group("Battlements"); [O["box"](3.0, .24, .30, (0, g*1.03, 4.15), "ashlar", 0, "parapet", rz=rz) for g, rz in SIDES2]
    for g, rz in SIDES2: merlon(0, g*1.03, rz, 4.44, .80, .42, .28); [O["box"](.40, .28, .42, (s*1.30, g*1.03, 4.44), "ashlar", 0, "merlon", rz=rz) for s in (-1, 1)]; [O["box"](.43, .36, .10, (s*1.285, g*1.03, 4.86), "tilep", 0, "merlon cap", rz=rz) for s in (-1, 1)]
    group("Gallery"); O["box"](2.996, 1.44, .98, (0, 0, 4.14), "cream", 0, "gallery wall"); windows((-.75, .75), .715, 4.36, .66, .52, "warm", 3); [bar(V((-1.5, g*1.02, 5.03)), V((1.5, g*1.02, 5.03)), .15, .15, "red", "eave beam") for g in (-1, 1)]; [O["box"](.12, .44, .12, (x, g*1.02, 5.03), "gold", 0, "beam end") for x in (-.75, .75) for g in (-1, 1)]
    group("Roof"); gable(-1.5, 1.5, 1.30, 5.12, 5.92, .30, ridge=False); group("Ridge main"); ridge_main(-1.5, 1.5, 6.03, .095)
@piece("wallhub2", "Battlemented Wall, tower where walls meet", 2.62, 2.62, 1.8)
def hub2():
    P = Prof(2.56, 1.68, 4.5, 1.1); hub_base(P, .80, 6, 1.9); bands8(P, 3.64, .20); group("Posts"); [col(x, y, 6.06, .17, lambda z: P(z)*RIM, 2.08, 4.5, (3.2, 5.62), a) for x, y, a in corners8(2.08)]
    group("Storey"); ring8o(1.74, 4.5, .18, .10); storey8(4.66, 5.98, 1.54, ("aether", "warm"), (.54, .80), 4.92); ring8o(1.70, 5.88, .22, .36, "redd", "roof plate"); group("Roof"); cone(2.32, 6.12, 1.36, 6.72, blue=(.14, .62)); coil_engine((0, 0), 6.62, 8.36, .64, 5, 6, 40)
    group("Cap"); beacon((0, 0), 8.66, 1.60, .76); knob(0, 0, 9.36, .15); aerial((0, 0), 9.74, 3, .19, .74, .11)
@piece("walltower2", "Battlemented Wall, gun tower", 2.12, 2.60, 1.55)
def tower2():
    P = Prof(2.54, 1.56, 4.8, 1.1); tower_base(P, 1.30, .74, .82, 7, 1.3); bands(-1.24, 1.24, P, 3.84, .20); PT = [(sx*1.62, sy*1.94) for sx in (-1, 1) for sy in (-1, 1)]; group("Posts"); [col(x, y, 7.40, .175, P, 1.94, 4.8, (4.4, 6.96)) for x, y in PT]
    group("Storey"); O["box"](2.96, 3.50, .16, (0, 0, 4.80), "stone2", 0, "string course"); rbase(-1.24, 1.24, Prof(1.52, 1.48, 1.02, 1., 4.96), rows(1.02, .52), 31, grp="Upper courses"); group("Storey"); O["box"](2.72, 3.18, .14, (0, 0, 5.98), "stone2", 0, "string course"); twall(-1.18, 1.18, 1.44, 6.12, 7.32); windows((-.44, .44), 1.435, 6.44, .52, .62); end_windows(1.175, (-.62, .62), 6.44, .50, .62); [bar(V((-1.14, g*1.48, 6.24)), V((1.14, g*1.48, 6.24)), .10, .15, "red", "gallery beam") for g in (-1, 1)]; eave_beam(-1.16, 1.16, 1.52, 7.26, 3, .12)
    group("Aether tanks"); [aether_tank((x, g*1.68, 4.96), .70, .16) for g in (-1, 1) for x in (-.66, 0, .66)]; group("Roof"); hip2((0, 0), 1.96, 2.30, .96, 1.06, 7.40, 8.08); 
    with scaled((0, 0), 8.14, 1.12): turret((0, 0), 8.14, 2)
    face_banners((0,), 1.90, 4.70, .84, 1.90)
TRAIN2 = [("great wheel", -.62, .02, .54, 38, "brass", 6, 1), ("second wheel", .28, .10, .38, 26, "copper", 5, -1), ("third wheel", .86, -.16, .26, 18, "brass", 4, 1), ("small wheel", -1.22, -.26, .20, 14, "copper", 4, -1)]
@piece("wallgate2", "Battlemented Wall, gate", 5.2, 2.62, 1.6)
def gate2():
    P = Prof(2.56, 1.62, 4.6, 1.1); gate_base(P, 4.36, .76, .80, 9, 1.3); bands(2.42, 4.20, P, 3.66, .20); bands(-4.20, -2.42, P, 3.66, .20); GP = [(s*x, g*1.98) for s in (-1, 1) for x in (2.26, 4.60) for g in (-1, 1)]; group("Posts"); [col(x, y, 7.24, .175, P, 1.98, 4.6, (4.3, 6.8)) for x, y in GP]; gate_head(P, 3.60, 4.76); [seal_wheel((0, g*1.92, 4.24), rz, .52) for g, rz in SIDES2]; gate_doors(1.42, 3.48, "aether", .50); c = 3.36
    for s in (-1, 1):
        group("Flank storeys"); O["box"](2.62, 3.60, .16, (s*c-s*.10, 0, 4.60), "stone2", 0, "string course"); rbase(s*c-1.10, s*c+1.10, Prof(1.56, 1.52, 1.02, 1., 4.76), rows(1.02, .52), 41 + (s > 0), grp="Upper courses"); group("Flank storeys"); O["box"](2.44, 3.26, .14, (s*c, 0, 5.78), "stone2", 0, "string course"); twall(s*c-1.05, s*c+1.05, 1.46, 5.92, 7.16); windows((s*c-.42, s*c+.42), 1.455, 6.24, .50, .64); [bar(V((s*c-1.0, g*1.50, 6.04)), V((s*c+1.0, g*1.50, 6.04)), .10, .15, "red", "gallery beam") for g in (-1, 1)]; eave_beam(s*c-1.02, s*c+1.02, 1.54, 7.10, 3, .12)
        group("Flank roofs"); hip2((s*3.43, 0), 1.60, 2.34, .72, 1.05, 7.24, 7.94, "flank roof"); coil_engine((s*3.43, 0), 7.88, 8.98, .40, 4, 4, 16, nm="Flank engine"); beacon((s*3.43, 0), 9.24, 1.0, .54); aerial((s*3.43, 0), 9.74, 2, .16, .62, .095)
    group("Gatehouse"); twall(-2.24, 2.24, 1.38, 4.76, 6.96); windows((-1.6, -.54, .54, 1.6), 1.375, 5.56, .62, .92); [O["box"](.16, .16, 2.14, (x, g*1.40, 4.78), "red", 0, "wall post") for x in (-2.16, -1.07, 0, 1.07, 2.16) for g in (-1, 1)]; [bar(V((-2.2, g*1.44, 5.34)), V((2.2, g*1.44, 5.34)), .10, .16, "red", "gallery beam") for g in (-1, 1)]; [band(-2.08, 2.08, 1.40, 4.96, g, .22) for g, _ in SIDES2]
    a, b, ra, z0, z1 = 2.34, 1.98, 1.80, 6.98, 8.30; group("Gatehouse roof"); O["box"](2*a-.1, 2*b-.4, .10, (0, 0, z0-.07), "timber", 0, "roof plate"); tiled_hip((0, 0), a, b, ra, .001, z0, z1, .32, sides=(1, 3), name="gatehouse roof", hip=.036); X0, X1, u0, u1 = -1.50, 1.50, .12, .90; back = [("idle", .55, .34, .30, 24, "dkiron", 5, .11), ("idle", -.10, -.42, .26, 18, "dkiron", 4, .11)]; [open_slope(g, 0, a, b, ra, z0, z1, X0, X1, u0, u1) for g in (-1, 1)]; [clockwork(g, 0, b, z0, z1, X0, X1, u0, u1, TRAIN2, back) for g in (-1, 1)]; group("Ridge main"); ridge_main(-ra, ra, z1+.10, .095, (-1.6, -.53, .53, 1.6)); [flag((s*1.85, 0, z1), 2.1, .52, 1.20) for s in (-1, 1)]; face_banners((-c, c), 1.96, 4.50, .92, 2.10)
HIGH2, HIGH3 = 6.55, 9.24                                              # the engines' platforms (AlanthorWall.EmplacementHeight)
def platform(z, wx, wy, m1=.46):
    """The head of an engine tower: red beams that reach out, a stone floor, the owner's band, battlements with shields."""
    group("Platform"); [bar(V((x, -wy+.02, z-.38)), V((x, wy-.02, z-.38)), .22, .22, "red", "platform beam") for x in (-wx+.34, 0, wx-.34)]; [O["box"](.17, .10, .17, (x, g*(wy+.01), z-.465), "gold", 0, "beam end") for x in (-wx+.34, 0, wx-.34) for g in (-1, 1)]; O["box"](2*wx, 2*wy, .27, (0, 0, z-.27), "stone2", 0, "platform floor"); [band(-wx+.06, wx-.06, wy+.005, z-.22, g, .17) for g, _ in SIDES2]
    group("Battlements"); [merlon(s*(wx-.42), g*(wy-.16), rz, z-.01, .80, m1, .29, True, .30) for s in (-1, 1) for g, rz in SIDES2]; [O["box"](2*wx-1.62, .20, .22, (0, g*(wy-.14), z-.01), "ashlar", 0, "parapet", rz=rz) for g, rz in SIDES2]; [merlon(s*(wx-.16), y, 90*s, z-.01, .70, m1, .29) for s in (-1, 1) for y in (-.62, .62)]
@piece("wallbal2", "Battlemented Wall, ballista tower", 2.15, 2.62, 1.55)
def bal2():
    P = Prof(2.56, 1.60, 5.92, 1.12); tower_base(P, 1.34, .76, .88, 21, 1.3); bands(-1.26, 1.26, P, 4.96, .20); PT = [(sx*1.62, sy*1.96) for sx in (-1, 1) for sy in (-1, 1)]; group("Posts"); [col(x, y, HIGH2-.40, .175, P, 1.96, 5.92, (HIGH2-.84,)) for x, y in PT]
    group("Loops"); [arrow_loop((x, g*(P(3.9)+.05), 3.72), rz, .86, .56, "aether") for g, rz in SIDES2 for x in (-.86, .86)]; platform(HIGH2, 1.96, 2.24); turn_ring(HIGH2, 1.16); group("Stores"); bolt_rack((-1.52, 0, HIGH2), -90, 3); face_banners((0,), 2.02, 5.80, .92, 2.10)
# ── level 3: a rampart with an open walk, and monuments on it ──
D3 = DECK
def walk(x0, x1, nx=3, seed=3, hw=1.62, ny=2):
    group("Walk"); paves(x0, x1, -hw+.14, hw-.14, D3, nx, ny, seed); [O["box"](x1-x0, .08, .05, ((x0+x1)/2, g*(hw-.08), D3-.045), "aether", 0, "walk light") for g in (-1, 1)]; [O["box"](x1-x0, .06, .16, ((x0+x1)/2, g*(hw-.01), D3-.16), "ashlar", 0, "walk kerb") for g in (-1, 1)]
def rail(x0, x1, y, xs, mw=.84, shields=True, sr=.38, cut=False):
    """Battlements along the walk."""
    if cut: parapet(x0, x1, D3, xs, y, .42, .56, mw, shields, .25, sr, .27); return
    for g, rz in SIDES2: O["box"](x1-x0, .27, .45, ((x0+x1)/2, g*y, D3-.03), "ashlar", 0, "parapet", rz=rz); [merlon(x, g*y, rz, D3+.42, mw, .56, .32, shields, sr) for x in xs]
@piece("wallseg3", "Shielded Wall, section", 1.5, 3.02, 1.55)
def seg3():
    curtain(S3, .94, 1.50, 3, 1.6); bands(-1.5, 1.5, S3, 4.62, .22); group("Main"); [main_pipe(-1.5, 1.5, S3(z)+.07, z, r, m, a) for z, r, m, a in ((2.50, .075, "brass", (-.75, .75)), (2.14, .050, "copper", ()))]
    group("Wall head"); O["box"](2.996, 4.0, .28, (0, 0, 5.58), "ashlar", 0, "wall head"); [O["box"](.20, .26, .30, (x, g*1.90, 5.30), "stone2", 0, "corbel", rz=rz) for g, rz in SIDES2 for x in (-1.14, -.42, .42, 1.14)]; walk(-1.5, 1.5); group("Battlements"); rail(-1.5, 1.5, 1.775, (-.78, .78), .80, cut=True)
    group("Pylons")
    with gap(spot(0)): [(col(0, g*2.14, 7.90, .19, S3, 2.14, 5.6, (7.44,)), pylon_top(0, g*2.14, 7.90, 3, .19, 9)) for g in (-1, 1)]
def rim8(ap, h=.42, mh=.56, mw=.92, sr=.40):
    """The hub's own battlements; the game leaves out what stands in the way of a wall that arrives."""
    group("Battlements"); w = 2*ap*math.tan(math.pi/8)
    for k in range(8):
        a = 45*k; rz = a+90
        for s in (-1, 1):
            with gap(HALF_N(2*k + (0 if s > 0 else 15))): p, _ = side8(k, ap, D3-.03, s*w/4); O["box"](w/2-.01, .27, h+.03, p, "ashlar", 0, "parapet", rz=rz)
        with gap(MERLON_N(k)): p, _ = side8(k, ap, D3); merlon(p[0], p[1], rz, D3+h, mw, mh, .32, True, sr)
@piece("wallhub3", "Shielded Wall, tower where walls meet", 3.46, 3.46, 1.8)
def hub3():
    P = Prof(3.36, 2.36, 5.6, 1.2); hub_base(P, .94, 8, 2.3); bands8(P, 4.62, .22); group("Wall head"); hoop([(1.8, 5.57), (2.50, 5.57), (2.50, 5.875), (1.8, 5.875)], "ashlar", "wall head")
    group("Walk"); [wedge(2.40, 1.34, D3+.03, 45*k-21.7, 45*k+21.7) for k in range(8)]; O["lathe"]([(1.33, D3-.12), (1.33, D3+.02), (1.20, D3+.035), (0, D3+.035)], 24, m="dkiron", name="lift plate", smooth=0); O["torus"]((0, 0, D3+.03), 1.27, .05, m="aether", n=28, k=4, name="walk light"); annulus(None, 1.10, .82, .05, at((0, 0, D3+.045)), "brass", teeth=20, depth=.05, name="lift wheel", bevel=0); [O["box"](.80, .07, .05, (.41*C(a), .41*Sn(a), D3+.02), "brass", 0, "lift rib", rz=a) for a in range(0, 360, 60)]
    rim8(2.32); group("Lift doors")
    for k in (0, 2, 4, 6):
        with gap(DOOR_N(k//2)): ground_door(side8(k, 3.41, 0)[0], 45*k+90, 1.0, 1.95, deep=.80)
    group("Posts")
    for k, (x, y, a) in enumerate(corners8(2.74)):
        with gap(COLUMN_N(k)): col(x, y, 8.52, .235, lambda z: P(z)*RIM, 2.74, 5.6, (5.3, 7.98), a, head=True)
    group("First roof"); hoop([(2.24, 8.50), (2.74, 8.50), (2.74, 8.76), (2.24, 8.76)], "red", "crown beam"); octo((0, 0), [(2.3, 8.64), (0, 8.64)], "timber", "passage ceiling"); O["torus"]((0, 0, 8.58), 2.10, .055, m="aether", n=24, k=4, name="crown light"); cone(3.20, 8.74, 1.70, 9.62, 16, (.12, .40))
    group("Arrow storey"); octo((0, 0), [(1.66, 9.46), (1.66, 10.98)], "cream", "upper wall"); ring8o(1.66, 9.56, .16, .10, "redd", "gallery beam"); [O["cyl"](.11, 1.36, (x, y, 9.58), "red", 8, name="wall post") for x, y, a in corners8(1.76)]; [arrow_loop(side8(k, 1.67, 9.90)[0], 45*k+90, .84, .66, "warm") for k in range(8)]; ring8o(1.68, 10.88, .16, .50, "redd", "roof plate")
    group("Second roof"); cone(2.50, 11.02, .98, 11.76, 12, (.12, .42)); group("Core"); O["lathe"]([(1.04, 11.70), (1.04, 11.84), (.60, 11.92), (.42, 12.02), (.50, 12.10), (.30, 12.16)], 12, m="brass", name="core stand", smooth=0); [O["tube"]([(.96*C(a), .96*Sn(a), 11.84), (1.02*C(a), 1.02*Sn(a), 12.16), (.60*C(a), .60*Sn(a), 12.30), (.40*C(a), .40*Sn(a), 12.42)], [.075, .070, .055, .035], "gold", 6, "core claw", smooth=0) for a in (45, 135, 225, 315)]; core_sphere((0, 0), 12.62, .46, 90); arm_ring("Outer ring", (0, 0), 12.62, 1.20, .16, 24, 30, 26, "brass", 24, True); arm_ring("Inner ring", (0, 0), 12.62, .84, .12, 64, -20, -18, "copper"); group("Core"); aerial((0, 0), 13.04, 3, .19, .58, .10)
    group("Banners")
    for k in (1, 3, 5, 7):
        with gap(BANNER_N(k//2)): p, rz = side8(k, 2.60, 5.44); cloth(p, (C(rz), Sn(rz), 0), (0, 0, -1), 1.0, 2.30)
P3, PT3 = Prof(3.38, 2.26, 5.6, 1.2), [(sx*1.68, sy*2.52) for sx in (-1, 1) for sy in (-1, 1)]
def tower_foot3(seed, top=8.76):
    """The lower half of every tower on the rampart: a slanted bastion, four great red columns, the walk between them."""
    tower_base(P3, 1.44, .92, .94, seed, 1.45); bands(-1.32, 1.32, P3, 4.62, .22); group("Wall head"); O["box"](3.20, 4.84, .28, (0, 0, 5.58), "ashlar", 0, "wall head"); group("Lift doors"); [ground_door((0, g*3.43, 0), rz, 1.0, 1.95, deep=.80) for g, rz in SIDES2]
    group("Posts"); [col(x, y, top, .235, P3, 2.52, 5.6, (5.3, top-.54), head=True) for x, y in PT3]; walk(-1.5, 1.5, 3, seed+6); [O["box"](3.0, .70, .14, (0, g*1.97, 5.85), "stone2", 0, "walk flag") for g in (-1, 1)]; group("Battlements"); rail(-1.5, 1.5, 2.22, (0,), 1.10, sr=.46); [O["box"](.27, .52, .45, (s*1.37, g*1.96, D3-.03), "ashlar", 0, "parapet") for s in (-1, 1) for g in (-1, 1)]
def tower_beams(z, wx=1.68, wy=2.40, cx=0): [bar(V((cx-wx-.16, g*wy, z)), V((cx+wx+.16, g*wy, z)), .26, .30, "red", "pavilion beam") for g in (-1, 1)]; [bar(V((cx+s*wx, -wy-.10, z)), V((cx+s*wx, wy+.10, z)), .26, .30, "red", "pavilion beam") for s in (-1, 1)]; O["box"](2*wx, 2*wy, .10, (cx, 0, z+.12), "timber", 0, "passage ceiling")
@piece("walltower3", "Shielded Wall, gun tower", 2.46, 3.48, 1.55)
def tower3():
    tower_foot3(7, 8.52); group("First roof"); tower_beams(8.66); hip2((0, 0), 2.36, 3.10, 1.34, 1.74, 8.82, 9.68)
    group("Gun storey"); O["box"](2.70, 3.56, .14, (0, 0, 9.60), "stone2", 0, "string course"); twall(-1.22, 1.22, 1.64, 9.72, 11.00); corner_posts(0, 1.24, 1.66, 9.72, 10.94); [arrow_loop((x, g*1.65, 10.02), rz, .80, .60, "aether") for g, rz in SIDES2 for x in (-.58, .58)]; [arrow_loop((s*1.23, y, 10.02), 90*s, .80, .60, "aether") for s in (-1, 1) for y in (-.78, .78)]; eave_beam(-1.20, 1.20, 1.72, 10.92, 3, .14)
    group("Second roof"); hip2((0, 0), 1.98, 2.42, .98, 1.08, 11.06, 11.70)
    with scaled((0, 0), 11.76, .95): turret((0, 0), 11.76, 3)
    face_banners((0,), 2.56, 5.42, 1.10, 2.40)
@piece("wallgate3", "Shielded Wall, gate", 5.72, 3.56, 1.6)
def gate3():
    P = Prof(3.46, 2.36, 5.6, 1.2); xo = 4.66; gate_base(P, xo, .92, .94, 9, 1.45); bands(2.50, 4.44, P, 4.62, .22); bands(-4.44, -2.50, P, 4.62, .22); group("Gate head"); gate_head(P, 4.62, 5.60, .70); [seal_wheel((0, g*2.62, 5.62), rz, .92) for g, rz in SIDES2]; gate_doors(1.95, 4.48, "aether", .62)
    group("Wall head"); [O["box"](2.94, 4.98, .28, (s*3.38, 0, 5.58), "ashlar", 0, "wall head") for s in (-1, 1)]; O["box"](3.84, 4.90, .27, (0, 0, 5.585), "ashlar", 0, "wall head"); walk(-4.5, 4.5, 8, 17); [O["box"](9.0, .74, .14, (0, g*1.99, 5.85), "stone2", 0, "walk flag") for g in (-1, 1)]; group("Battlements"); rail(-4.62, 4.62, 2.26, (-3.50, -1.52, 1.52, 3.50), 1.0, sr=.44); [O["box"](.27, .56, .45, (s*4.49, g*1.98, D3-.03), "ashlar", 0, "parapet") for s in (-1, 1) for g in (-1, 1)]
    GP = [(s*x, g*2.64) for s in (-1, 1) for x in (2.28, 4.88) for g in (-1, 1)]; group("Posts"); [col(x, y, 8.54, .26, P, 2.64, 5.6, (5.4, 7.98), head=True) for x, y in GP]; group("Lift doors"); [ground_door((s*3.70, g*3.51, 0), rz, 1.0, 1.95, deep=.80) for g, rz in SIDES2 for s in (-1, 1)]; c = 3.58
    for s in (-1, 1):
        group("First roofs"); tower_beams(8.68, 1.30, 2.52, s*c); hip2((s*c, 0), 2.04, 3.32, 1.16, 1.84, 8.84, 9.72, "flank roof")
        group("Arrow storeys"); O["box"](2.40, 3.76, .14, (s*c, 0, 9.64), "stone2", 0, "string course"); twall(s*c-1.08, s*c+1.08, 1.74, 9.76, 11.12); corner_posts(s*c, 1.10, 1.76, 9.76, 11.06); [arrow_loop((s*c+x, g*1.75, 10.08), rz, .82, .62, "aether") for g, rz in SIDES2 for x in (-.52, .52)]; [arrow_loop((s*c+q*1.09, y, 10.08), 90*q, .82, .62, "aether") for q in (-1, 1) for y in (-.80, .80)]; eave_beam(s*c-1.06, s*c+1.06, 1.82, 11.04, 3, .14)
        group("Second roofs"); hip2((s*c, 0), 1.80, 2.52, .78, 1.08, 11.18, 11.86, "flank roof"); coil_engine((s*c, 0), 11.80, 12.60, .42, 3, 4, 22, nm="Flank engine"); beacon((s*c, 0), 12.86, 1.06, .50); aerial((s*c, 0), 13.32, 2, .15, .34, .09)
    zw = 10.34; R = 1.52; group("Great wheel frame")
    for g in (-1, 1):
        A = [(-2.04, g*.46, 8.92), (-2.06, g*.46, 10.48), (-1.42, g*.46, 12.00), (0, g*.46, 12.58), (1.42, g*.46, 12.00), (2.06, g*.46, 10.48), (2.04, g*.46, 8.92)]; path(A, [.145, .145], "red", 8, 20, "wheel arch"); [O["tube"]([spline(A, t-.012), spline(A, t+.012)], .215, "gold", 8, "arch ring", smooth=0) for t in (.12, .30, .70, .88)]; O["box"](.44, .22, .50, (0, g*.46, 12.34), "gold", 0, "arch crown"); O["box"](.20, .13, zw and 2.05, (0, g*.46, zw-.02), "brass", 0, "wheel hanger")
    O["tube"]([(0, -.60, zw), (0, .60, zw)], .21, "gold", 10, "wheel axle", smooth=0)
    group("Great wheel"); mover("great wheel", ["Great wheel"], "spin", (0, 0, zw), (0, 1, 0), turn=34); T = at((0, 0, zw), rx=90); O["annulus"](None, R, R*.76, .26, T, "brass", teeth=20, depth=.19, n=40, name="great wheel", bevel=0); O["annulus"](None, R*.87, R*.80, .30, T, "player", n=40, name="ring enamel", bevel=0); [O["box"](R*1.54, .16, .17, (0, 0, 0), "brass", 0, "gear spoke").__setattr__("matrix_world", ctx["T"] @ T @ Matrix.Rotation(D(a), 4, "Z") @ Matrix.Translation((0, 0, -.08))) for a in (0, 60, 120)]
    group("Core"); core_sphere((0, 0), zw, .50, 90); group("Core mains"); [mains([(s*(c-.45), 0, 12.42), (s*2.30, 0, 12.98), (s*1.10, 0, 13.00), (0, 0, 12.78)], .095, bands=3) for s in (-1, 1)]; [flag((s*(c+1.05), 0, 11.50), 2.18, .62, 1.45) for s in (-1, 1)]; face_banners((-c, c), 2.70, 5.44, 1.24, 2.90)
def engine_tower3(seed):
    """An engine tower on the rampart: troops walk through beneath the platform."""
    tower_foot3(seed); platform(HIGH3, 2.12, 2.80, .52); turn_ring(HIGH3, 1.16); group("Beacons"); [(O["cyl"](.13, .95, (x*1.12, y*1.0, HIGH3-.02), "red", 8, name="lacquer post"), O["cyl"](.17, .08, (x*1.12, y*1.0, HIGH3+.86), "gold", 8, name="post ring"), aether_drop((x*1.12, y*1.0, HIGH3+.92), .46, .13, 5)) for x, y in PT3]
@piece("wallbal3", "Shielded Wall, ballista tower", 2.46, 3.48, 1.55)
def bal3(): engine_tower3(23); group("Stores"); [bolt_rack((s*1.66, 0, HIGH3), 90*s, 4) for s in (-1, 1)]; face_banners((0,), 2.56, 5.42, 1.10, 2.40)
@piece("wallcan3", "Shielded Wall, cannon tower", 2.46, 3.48, 1.55)
def can3():
    engine_tower3(25); group("Stores"); [aether_tank((s*1.70, y, HIGH3), .66, .16) for s in (-1, 1) for y in (-.5, 0, .5)]; group("Coils"); [O["torus"]((x, y, 6.9+.24*i), .33, .070, m="copper", n=14, k=5, name="coil") for x, y in PT3 for i in range(4)]; face_banners((0,), 2.56, 5.42, 1.10, 2.40)
# ── the engines that stand on the platforms: they look to -y and turn with what they aim at ──
ENGINES = ("wallballista", "wallcannon")
AIMS = 10                                                              # degrees its muzzle rises when the game opens its "doors" (PaintedEngine.cs); as made it looks up 5 and 9
def carriage(w, z, d0=.72, d1=.30, y=.10):
    """Turntable and the two red cheeks that carry the engine on a gold axle."""
    group("Carriage"); O["lathe"]([(1.02, .05), (1.02, .15), (.90, .21)], 20, m="dkiron", name="engine foot", smooth=0); O["torus"]((0, 0, .15), 1.02, .040, m="gold", n=24, k=4, name="foot ring"); O["lathe"]([(.62, .19), (.62, .27), (.50, .30)], 16, m="brass", name="foot plate", smooth=0)
    for s in (-1, 1): T = at((s*w, y, 0), rz=90); slab_([(-d0, .20), (d0, .20), (d1, z+.10), (-d1, z+.10)], .13, T, "red", "carriage cheek"); slab_([(-d0-.05, .17), (d0+.05, .17), (d0+.02, .32), (-d0-.02, .32)], .19, T, "gold", "cheek foot"); O["tube"]([(s*(w-.10), y, z), (s*(w+.13), y, z)], .15, "gold", 10, "axle cap", smooth=0)
    O["tube"]([(-w, y, z), (w, y, z)], .085, "dkiron", 8, "axle", smooth=0)
@piece("wallballista", "Emplaced ballista", 2.0, 2.0, 0)
def ballista():
    z, y0 = 1.02, .10; carriage(.30, z, y=y0); tl = math.radians(5); P = lambda x, y, q: (x, y*math.cos(tl) - q*math.sin(tl)*0, z + .10 + q - y*math.sin(tl))      # along the stock, which looks up a little
    group("Stock"); bar(P(0, 1.10, 0), P(0, -1.20, 0), .24, .20, "redd", "stock"); bar(P(0, 1.05, .13), P(0, -1.30, .13), .10, .06, "brass", "bolt rail"); [bar(P(0, y+.05, 0), P(0, y-.05, 0), .31, .27, "gold", "stock band") for y in (.98, .20, -.62)]
    group("Bow"); O["box"](1.02, .30, .16, P(0, -1.02, -.20), "dkiron", 0, "bow frame"); O["box"](1.02, .30, .14, P(0, -1.02, .46), "dkiron", 0, "bow frame"); [O["box"](1.08, .34, .06, P(0, -1.02, q), "gold", 0, "frame lip") for q in (-.05, .43)]
    for s in (-1, 1):
        O["cyl"](.105, .52, P(s*.36, -1.02, -.04), "aether", 10, name="spring glass"); [O["torus"](P(s*.36, -1.02, .05 + .11*i), .125, .036, m="copper", n=12, k=5, name="coil") for i in range(4)]
        A = [P(s*.44, -1.04, .22), P(s*.82, -1.10, .23), P(s*1.18, -.92, .24), P(s*1.42, -.60, .25)]; O["tube"]([spline(A, i/8) for i in range(9)], [.105, .10, .095, .09, .082, .075, .068, .060, .052], "red", 8, "bow arm", smooth=40); [O["tube"]([spline(A, t-.03), spline(A, t+.03)], r, m, 8, "arm band", smooth=0) for t, r, m in ((.18, .135, "gold"), (.42, .118, "player"), (.66, .100, "gold"))]; O["lathe"]([(.075, -.04), (.085, .04), (.03, .12)], 8, tuple(spline(A, 1.)), "gold", name="arm tip", smooth=0); bar(spline(A, .985), P(0, .16, .20), .045, .045, "cream", "bow string")
        T = at(P(s*.86, -1.24, -.02), rz=s*14, rx=90-10); slab_([(-.27, -.26), (.27, -.26), (.27, .20), (0, .34), (-.27, .20)], .07, T @ Matrix.Rotation(D(-90), 4, "X"), "player", "engine shield"); slab_([(-.31, -.31), (.31, -.31), (.31, .23), (0, .39), (-.31, .23)], .05, T @ Matrix.Rotation(D(-90), 4, "X") @ Matrix.Translation((0, .045, 0)), "gold", "shield rim")
    group("Winch"); O["tube"]([P(-.30, .86, .02), P(.30, .86, .02)], .10, "brass", 10, "winch drum", smooth=0); [gear(frame(P(s*.27, .86, .02), (0, 1, 0), (s, 0, 0)), .26, 10, .07, "brass", 5, hm="gold", name="winch wheel") for s in (-1, 1)]; [bar(P(s*.36, .86, .02), P(s*.36, 1.16, .24), .06, .06, "red", "winch arm") for s in (-1, 1)]
    mover("stock", ["Stock", "Bow", "Winch", "Bolt"], "door", (0, y0, z), (1, 0, 0), tilt=-AIMS)
    with gap(0): group("Bolt"); O["tube"]([P(0, .18, .22), P(0, -1.52, .22)], .050, "plank", 8, "bolt shaft"); O["lathe"]([(.085, 0), (.070, .10), (0, .34)], 8, m="aether", T=frame(P(0, -1.50, .22), (1, 0, 0), (0, -math.cos(tl), math.sin(tl))), name="bolt head", smooth=0); O["tube"]([P(0, -1.44, .22), P(0, -1.52, .22)], .085, "gold", 8, "bolt collar", smooth=0); [bar(P(0, .14, .22 + q*.09), P(0, -.10, .22 + q*.02), .03, .10, "player", "bolt feather") for q in (1,)]
@piece("wallcannon", "Emplaced cannon", 2.0, 2.0, 0)
def cannon():
    z = 1.06; carriage(.46, z, .80, .34, .14); mover("barrel", ["Barrel", "Elevation"], "door", (0, .14, z), (1, 0, 0), tilt=-AIMS); tl = math.radians(9); d = V((0, -math.cos(tl), math.sin(tl))); u = V((0, math.sin(tl), math.cos(tl))); o = V((0, .14, z)); P = lambda x, l, q=0.: tuple(o + d*l + V((1, 0, 0))*x + u*q); tb = lambda a, b, r, m, nm, n=14, sm=0: O["tube"]([P(0, a), P(0, b)], r, m, n, nm, smooth=sm)
    group("Barrel"); tb(-1.02, -.86, .24, "gold", "breech cap"); tb(-.88, -.18, .37, "dkiron", "cannon breech"); [tb(a, a+.09, .415, "gold", "breech ring") for a in (-.90, -.26)]; tb(-.66, -.42, .405, "player", "breech enamel"); tb(-.18, .62, .26, "aether", "charge glass", 14, 30); [tb(a, a+.10, .335, "copper", "cannon coil") for a in (-.10, .09, .28, .47)]; tb(.60, .74, .34, "gold", "barrel ring"); tb(.72, 1.62, .235, "brass", "cannon barrel", 14, 30); [tb(a, a+.07, .275, "gold", "barrel ring") for a in (1.02, 1.32)]; tb(1.56, 1.78, .315, "gold", "muzzle"); tb(1.775, 1.785, .215, "aether", "cannon mouth"); [bar(P(s*.30, -.16, 0), P(s*.30, .66, 0), .07, .10, "dkiron", "coil bar") for s in (-1, 1)]; bar(P(0, -.16, .31), P(0, .66, .31), .10, .07, "dkiron", "coil bar")
    group("Tanks"); [aether_tank((s*.80, .62, .20), .66, .17) for s in (-1, 1)]; [pipe([(s*.80, .62, 1.16), (s*.80, .70, 1.38), (s*.55, .86, 1.36), (s*.30, .84, 1.12)], .05, "copper", every=.5) for s in (-1, 1)]; valve((0, 1.20, 1.10), (0, 1, 0), .15)
    group("Shields")
    for s in (-1, 1): T = at((s*.78, -.66, .74), rz=s*10); slab_([(-.29, -.44), (.29, -.44), (.29, .26), (0, .42), (-.29, .26)], .08, T, "player", "engine shield"); slab_([(-.34, -.49), (.34, -.49), (.34, .29), (0, .48), (-.34, .29)], .05, T @ Matrix.Translation((0, .055, 0)), "gold", "shield rim"); O["lathe"]([(.10, 0), (.10, .05), (.05, .08)], 8, m="gold", T=T @ at((0, -.03, 0), rx=90), name="shield boss", smooth=0); bar((s*.52, -.10, .66), (s*.78, -.60, .66), .09, .09, "dkiron", "shield arm")
    group("Elevation"); [O["annulus"](None, .52, .40, .07, frame((s*.60, .14, z), (0, 1, 0), (1, 0, 0)), "brass", teeth=14, depth=.07, n=28, name="elevation wheel", bevel=0) for s in (-1, 1)]
