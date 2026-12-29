"""What the smaller buildings of Runai share, drawn after their Temple (b_templeru.py): paved court, courses of sandstone with dark bands and glazed tiles, towers, and what makes them Runai's: heads, domes and tents that hang free in the air over a gap wide enough to be seen from the match camera, awnings, sails and drapes.
Every part that floats has a group of its own, "Float A", "Float B" ..., its cloth "Float A silk": cfg_rb.py and plan_rb.py go by these names. Metres, z up, the front looks along -Y."""
from kit_tv import *
import kit0
from kit_ru import iwan, smerlon, merlons5, merlon_circle, corbel_ring, corbels5, round5, rim5, dome5, finialS, lantern5, sail5, drape5, banner5, streamer, carpet5, awning5, silk5, tassel, vortex, grains, palm5, jar5, sack5, crate5, roll5, pot5, cushion5, loop5
SAIL, PURP, TEAL, CREAM = "psail", "purpsilk", "tealsilk", "creamsilk"
def ground(h, deep, seed=0, hollow=False):
    if hollow:
        from dug0 import hollow0; hollow0(h, deep, seed)
    else: kit0.base(h, h, deep, seed)
def paving(x0, x1, y0, y1, n, k, z=.09, seed=0, skip=lambda x, y: False):
    """Sandstone flags, a line of glazed tile along the rim."""
    group("Court"); R = random.Random(seed); w, d = (x1-x0)/n, (y1-y0)/k; box(x1-x0-.06, y1-y0-.06, z-.02+.10, ((x0+x1)/2, (y0+y1)/2, -.10), "rdark", 0, "paving bed")
    for i in range(n):
        for j in range(k):
            x, y = x0 + (i+.5)*w, y0 + (j+.5)*d
            if not skip(x, y): box(w-.03, d-.03, .16, (x, y, z-.13 + .014*R.random()), ("rpave", "rsand", "rpave", "rpale")[(i*3 + j*5 + R.randrange(2)) % 4], 0, "paving")
def wall(a, b, z0, z1, t=.30, g="Walls", tile=True, teeth=.0, foot=.5, course=True, pitch=.56, m="rblock"):
    """A straight wall from a to b."""
    A, B = V((*a, 0)), V((*b, 0)); d = B-A; L = d.length; rz = math.degrees(math.atan2(d.y, d.x)); q = (A+B)/2; f = min(foot, (z1-z0)*.3); group(g); P = lambda z: (q.x, q.y, z)
    box(L+.06, t+.10, f, P(z0), "rpave", 0, "wall foot", rz=rz); box(L, t, z1-z0-f, P(z0+f), m, 0, "sandstone wall", rz=rz)
    if course: [box(L+.02, t+.04, .13, P(z), "rdark", 0, "dark course", rz=rz) for z in ([z0+f+.42 + .95*i for i in range(9)]) if z < z1-(.62 if tile else .25)]
    if tile: box(L+.03, t+.05, .24, P(z1-.40), "stile", 0, "tile band", rz=rz)
    box(L+.10, t+.14, .12, P(z1-.05), "rpale", 0, "coping", rz=rz)
    if teeth: merlons5((*a, 0), (*b, 0), z1+.06, pitch, .10, w=pitch*.64, h=teeth, t=.18, cap="stile")
def hall(x0, x1, y0, y1, z0, z1, g="Hall", t=.28, teeth=.34, tile=True, pitch=.56, lit=(1, 2, 3), silk=False):
    """Four walls and a flat roof with stepped merlons; lit = the faces with windows (0 front, 1 right, 2 back, 3 left), silk = long cloths hang between them."""
    c = [(x0+t/2, y0+t/2), (x1-t/2, y0+t/2), (x1-t/2, y1-t/2), (x0+t/2, y1-t/2)]; e = t/2; group(g); box(x1-x0-t, y1-y0-t, .16, ((x0+x1)/2, (y0+y1)/2, z1-.10), "rsand", 0, "flat roof")
    for i, (dx, dy) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1))): a, b = c[i], c[(i+1) % 4]; wall((a[0]-dx*e, a[1]-dy*e), (b[0]+dx*e, b[1]+dy*e), z0, z1, t, g, tile, teeth, pitch=pitch)
    F = [((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))]; H = z1-z0; hw = min(1.15, H*.46); zw = z0 + max(.30, H*.24)
    for i in lit:
        A, B = V((*F[i][0], 0)), V((*F[i][1], 0)); d = B-A; L = d.length; n = max(1, round(L/1.55)); rz = math.degrees(math.atan2(d.y, d.x)); o = V((d.y, -d.x, 0)).normalized()
        for k in range(n): p = A + d*(k+.5)/n; iwan((p.x, p.y, zw), rz, .46, hw, .66, hw+.22, .10, "rblock", "screen", .06, "stile", .05, name="window", proud=True); k % 2 == 0 and lamp(tuple(p + o*.4 + V((0, 0, zw+.5))), "sun", 9, .15)
        if silk:
            group("Hangings")
            for k in range(1, n): p = A + d*k/n + o*.07; banner5((p.x, p.y, z1-.44), tuple(d.normalized()), .44, H*.52, i*3+k, m=(PURP, "pbanr", TEAL)[k % 3])
            group(g)
def gate(p, rz, w, h, W, H, g, deep=.30, cloth=PURP, back=None, dark="rdark", lampw=22, inner=.28):
    """A pointed arch that stands out of its wall under a frame of glazed tile, lamplight and drapes in it."""
    group(g); iwan(p, rz, w, h, W, H, deep, "rblock", back or "screen", .09, "stile", .08, name="gate arch", proud=True); T = at(p, rz=rz)
    if cloth: u, v = T @ V((-w/2+.02, -deep+.12, 0)), T @ V((w/2-.02, -deep+.12, 0)); drape5((u.x, u.y), (v.x, v.y), p[2]+.02, p[2]+h*.72, .46, cloth, CREAM, inner, 4)
    if lampw: lamp(tuple(T @ V((0, -deep-.25, h*.55))), "sun", lampw, .2)
def arches(a, b, z0, h, n, g="Arcade", W=None, H=None, deep=.34, cloth=None, back="screen", lit=16):
    """A row of n pointed arches along the face from a to b, the outside on its right."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A)/n; rz = math.degrees(math.atan2(d.y, d.x)); L = d.length; H = H or h+.34; group(g)
    for i in range(n):
        m = A + d*(i+.5); p = (m.x, m.y, z0); iwan(p, rz, L*.70, h, L, H, deep, "rblock", back, .07, "stile", .05, name="arcade arch"); T = at(p, rz=rz)
        if cloth: q = cloth[i % len(cloth)]; u, v = T @ V((-L*.34, .10, 0)), T @ V((L*.34, .10, 0)); q and drape5((u.x, u.y), (v.x, v.y), z0+.02, z0+h*.70, .46, q, CREAM, .26, 4)
        if lit and (n < 4 or i % 2 == 0): lamp(tuple(T @ V((0, -.3, h*.5))), "sun", lit, .2)
def pier(p, w, z0, z1, g, cap=True, rz=0, foot=.12):
    group(g); x, y = p; f = min(.42, (z1-z0)*.25); box(w+foot, w+foot, f, (x, y, z0), "rpave", 0, "pier foot", rz=rz); box(w, w, z1-z0-f, (x, y, z0+f), "rblock", 0, "sandstone pier", rz=rz); [box(w+.04, w+.04, .11, (x, y, z), "rdark", 0, "dark course", rz=rz) for z in (z0+f+.32, z0+f+1.15) if z < z1-.5]
    box(w+.05, w+.05, .18, (x, y, z1-.30), "stile", 0, "tile band", rz=rz); cap and box(w+.16, w+.16, .12, (x, y, z1-.05), "rpale", 0, "pier cap", rz=rz)
def roots(p, z, r, n, seed, s=.5, h=(.18, .42)):
    """The broken stones a floating piece still carries on its underside."""
    R = random.Random(seed); [fit(s*R.uniform(.9, 1.15), s*.72, q, tuple(pc(p, 360*i/n+17, r, z-q+.04)), 60+i+9*seed, "mega", "hanging stone", 360*i/n+107, chips=2, worn=.10, wear=.03, rough=.02, taper=1.35) for i, q in enumerate([R.uniform(*h) for _ in range(n)])]
def hung(p, a, r, w, z0, z1, m, ph=0., tie=.62, lean=.10, pleats=4, g=None):
    """A drape that follows a ring: gathered at its tie, blown out a little below it."""
    g and group(g)
    def f(u, v): pin = math.exp(-((v-tie)/.13)**2); b = a + (u-.5)*w*(1 - .10*v - .42*pin); q = r + .035*math.sin(2*math.pi*pleats*u + ph + 1.1*v)*(.5+.6*v) + lean*max(0, v-tie)*1.6 - .05*pin; return pc(p, b, q, z1 + (z0-z1)*v)
    silk5(f, pleats*3, 8, m, "hanging drape", solid=.014, v1=.90); silk5(f, pleats*3, 1, CREAM, "hanging hem", solid=.014, v0=.90, Lv=.2); tassel(tuple(f(.5, tie) + V((C(a)*.06, Sn(a)*.06, 0))), .20, TEAL)
def swags(p, r, z, n, drop=.40, m=SAIL, m2=CREAM, a0=22.5):
    """A short hem of swags round a ring."""
    for i in range(n):
        a = 360*i/n + a0; f = lambda u, v, a=a: pc(p, a + (u-.5)*360/n, r + .03*math.sin(math.pi*u)*v, z - (.10 + drop*math.sin(math.pi*u)**.8)*v); silk5(f, 7, 3, m, "dome swag", solid=.014, v1=.78); silk5(f, 7, 1, m2, "dome swag hem", solid=.014, v0=.78, Lv=.2); tassel(tuple(pc(p, a-180/n, r+.04, z-.04)), .22, PURP)
def flying(k, p, z, r, tall=.90, m="rsilver", swag=True, drapes=(), long=1.2, seed=1, beat=7., stones=6, ribs=12, fin=.8, lit=30, ring=1.):
    """A dome on a ring of stone with nothing under it: z = lower edge of the ring. Returns the height of its tip."""
    g = f"Float {k}"; group(g); mover(f"float {k.lower()}", [g, g+" silk"], "bob", (*p, z), bob=.045, beat=beat); q = max(.5, min(1, r/1.2))*ring; h = .58*q
    rim5(p, [(r*.66, z), (r*1.0, z), (r*1.09, z+.10*q), (r*1.09, z+.20*q), (r*1.01, z+.25*q), (r*1.01, z+.46*q), (r*1.09, z+.50*q), (r*1.09, z+h), (r*.68, z+h)], "rpale", "dome ring stone", 22); rim5(p, [(r*1.01, z+.26*q), (r*1.05, z+.26*q), (r*1.05, z+.45*q), (r*1.01, z+.45*q)], "stile", "tile band", 22); roots(p, z, r*.80, stones, seed, .52*q, (.18*q, .46*q))
    raw.lathe([(r*.70, z+.05), (r*.40, z+.16), (0, z+.20)], 14, (*p, 0), "sandm", name="burning heart", smooth=40); lit and lamp((p[0]-.2, p[1]-.3, z-.3), "sun", lit, .4); top = dome5(p, z+h, r*.98, tall, ribs, m, fin=fin, rib=.034)
    if swag or drapes: group(g+" silk")
    if swag: swags(p, r*1.11, z+.10*q, 8, .24*q)
    for i, a in enumerate(drapes): hung(p, a, r*1.03, 42, z-long*(1 if i % 2 else .86), z, PURP, i*1.4)
    return top
def climb(p, z0, z1, r0, r1, a0=0, g="Rising sand", n=2, w=(.10, .15, .12, .14, .18), turn=24.):
    """Glowing sand that climbs from what stands to what floats."""
    group(g); mover(g.lower(), [g], "spin", (*p, z0), turn=turn); vortex(p, z0, z1, r0, (r0+r1)*.56, r1, None, .7, n, w=w, a0=a0)
def tower(k, p, r, h, lift=.80, face=-90, foot=.10, tall=1.0, loops=((-90, .5),), tile=True, bands=True, swag=False, head=True, seed=3):
    """A slim round tower whose head hangs free over its balcony on a climb of sand. h = height of the balcony. Returns the height of its tip."""
    g = f"Tower {k}"; group(g); z1 = h-.24; f = min(.7, h*.2); R_ = lambda z: r*(1.0 - .10*(z-f)/(z1-f)); raw.lathe([(r*1.12, -.10), (r*1.12, f-.10), (r*1.02, f+.04)], 14, (*p, 0), "rpave", name="tower foot", smooth=0); round5(p, [(r, f), (r*.90, z1)], "rblock", "tower drum", 14)
    if bands: [round5(p, [(R_(z)+.002, z), (R_(z)+.035, z), (R_(z+.15)+.035, z+.15), (R_(z+.15)+.002, z+.15)], "rdark", "dark course", 14) for z in [f+.55+1.15*i for i in range(9)] if z < z1-1.05]
    round5(p, [(R_(z1-.62)+.004, z1-.62), (R_(z1-.62)+.04, z1-.62), (R_(z1-.32)+.04, z1-.32), (R_(z1-.32)+.004, z1-.32)], "stile", "tile band", 14)
    for a, t in loops: z = f + (z1-f)*t; loop5(tuple(pc(p, a, R_(z)+.004, z)), a+90, .11, .60)
    corbel_ring(p, r*.88, z1-.18, .26, .15, 12, .10); round5(p, [(r*.82, z1), (r*1.20, z1), (r*1.20, z1+.24), (r*1.04, z1+.24), (r*1.02, z1+.10), (.02, z1+.10)], "rpale", "tower balcony", 14, smooth=0)
    if not head: return h
    crystal((*p, h-.06), (0, 0, 1), min(.62, lift*.74), .13, 4+seed, 6, name="sun-stone", set_=("sung", "sung", "sung")); lamp((p[0], p[1]-.1, h+.35), "sun", 14, .1); g = f"Float {k}"; group(g); z = h+lift; mover(f"float {k.lower()}", [g, g+" silk"], "bob", (*p, z), bob=.035, beat=5.0+.37*seed)
    rim5(p, [(r*.50, z), (r*.94, z), (r*.94, z+.36), (r*1.13, z+.42), (r*1.13, z+.54), (r*.50, z+.54)], "rblock", "tower head", 14); round5(p, [(r*.944, z+.08), (r*.99, z+.08), (r*.99, z+.29), (r*.944, z+.29)], "stile", "tile band", 14); roots(p, z, r*.72, 5, seed, .62*r, (.14, .28)); top = dome5(p, z+.52, r*.98, tall, 9, fin=.62, rib=.030)
    if swag: group(g+" silk"); swags(p, r*1.17, z+.46, 6, .26)
    climb(p, h+.02, z+.02, r*.32, r*.58, 80*seed, f"Sand {k}", 2, (.07, .11, .09, .11, .14)); return top
def tent(k, p, z, r, hw=1.18, tall=.95, floats=True, n=6, m=SAIL, drapes=((30, CREAM), (90, PURP), (150, CREAM), (210, PURP)), seed=4, floor=True, a0=0):
    """A round tent of silk on thin posts; floating, it carries its floor with it. Returns the height of its tip."""
    g = f"Float {k}" if floats else f"Tent {k}"; group(g); floats and mover(f"float {k.lower()}", [g, g+" silk"], "bob", (*p, z), bob=.05, beat=8.5+.3*seed)
    if floor: round5(p, [(0, z-.16), (r*.88, z-.16), (r, z-.06), (r, z+.08), (.02, z+.08)], "rpale", "pavilion floor", 16, smooth=0)
    if floats: roots(p, z-.08, r*.56, 5, seed, .60*r, (.20, .42))
    [raw.lathe([(.055, 0), (.040, .05), (.036, hw), (.06, hw+.06)], 6, tuple(pc(p, a0+360*i/n, r*.88, z+.06)), "cedar", name="tent post", smooth=0) for i in range(n)]; group(g+" silk" if floats else f"Tent {k} silk"); zt = z+hw+.06
    def roof(u, v): s_ = math.sin(math.pi*(n*u % 1)); return pc(p, a0+360*u, .05 + (r*1.18 - .05)*v*(1 - .07*s_*v), zt + tall*(1-v)**1.7 - .06*s_*v)
    silk5(roof, n*6, 7, m, "tent roof", solid=.016, v1=.88); silk5(roof, n*6, 1, CREAM, "tent hem", solid=.016, v0=.88, Lv=.2)
    for i in range(n): f = lambda u, v, i=i: roof((i+u)/n, 1) - V((0, 0, (.05 + .20*math.sin(math.pi*u)**.7)*v)); silk5(f, 6, 2, PURP, "tent swag", solid=.014)
    raw.lathe([(.10, 0), (.12, .06), (.05, .12), (.08, .22), (.03, .30), (0, .56)], 8, (*p, zt+tall-.04), "rsilver", name="tent finial", smooth=30); [hung(p, b, r*.90, 44, z+.10, zt-.04, q, b, .6, .03, 4) for b, q in drapes]; lamp((p[0], p[1], z+.8), "sun", 14, .2); return zt+tall+.52
def sail(A, B, C_, D_, m=SAIL, g="Awnings", sag=.18, peak=.14, folds=4, scallop=3, bite=.14, ph=.4, posts=(), foot=.05):
    """A shade sail; posts = which of its corners stand on masts of their own."""
    group(g); sail5(A, B, C_, D_, sag, peak, folds, .05, scallop, bite, m, CREAM, .12, 24, 9, ph, name="shade sail")
    for i in posts: q = V((A, B, C_, D_)[i]); raw.lathe([(.10, 0), (.065, .10), (.050, q.z-foot), (.075, q.z-foot+.05), (0, q.z-foot+.24)], 7, (q.x, q.y, foot), "cedar", name="sail mast", smooth=0)
def shade(p, rz, w, out, drop, m=SAIL, m2=CREAM, stripes=5, z_=.05, poles=True): group("Awnings"); awning5(p, rz, w, out, drop, m, m2, stripes, poles, .16, z_)
def flag(p, side, w, h, seed=0, m="pbanr"): group("Banners"); banner5(p, side, w, h, seed, m=m)
def goods(L, g="Goods"):
    """Wares: (kind, x, y, z, size, turn)."""
    group(g)
    for k, x, y, z, s, a in L:
        if k == "jar": jar5((x, y, z), s, "rteal" if a else "clayjar")
        elif k == "sack": sack5((x, y, z), s, a)
        elif k == "crate": crate5((x, y, z), s, a)
        elif k == "pot": pot5((x, y, z), s, int(a))
        elif k == "cushion": cushion5((x, y, z), s, (PURP, TEAL)[int(a) % 2], a)
        elif k == "roll": d = V((C(a), Sn(a), 0))*s/2; roll5(V((x, y, z+.09))-d, V((x, y, z+.09))+d, .09, ("rug1", "rug2")[int(x*10) % 2])
def rooftop(x, y, z, rz=0, m="rug1"):
    """Where people sit on a roof in the evening: a carpet, cushions, a jar."""
    group("Goods"); s, d = V((C(rz), Sn(rz), 0)), V((Sn(rz), -C(rz), 0)); carpet5(V((x, y, z+.075)) - d*.62, s, d, .92, 1.24, m, .004); [cushion5(tuple(V((x, y, z+.085)) + s*a + d*b), .26, c, 20*i) for i, (a, b, c) in enumerate(((-.24, -.40, PURP), (.26, -.34, TEAL), (.02, .42, PURP)))]; jar5(tuple(V((x, y, z+.06)) + s*.66 - d*.30), .40, "rteal")
def rope(a, b, sag=.2, r=.036, g="Moorings", rings=True):
    group(g); a, b = V(a), V(b); raw.tube([a.lerp(b, i/7) - V((0, 0, sag*4*(i/7)*(1-i/7))) for i in range(8)], r, "rope", 5, "mooring rope", smooth=0); rings and [raw.lathe([(.09, -.05), (.09, .05)], 7, m="rsilver", T=frame(q, (0, 0, 1), (b-a).normalized()), name="mooring ring", smooth=0) for q in (a, b)]
