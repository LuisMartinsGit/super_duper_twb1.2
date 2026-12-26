"""Kit for the Age 0 set: what survivors build outside the old fortress, from stones they dragged out of the ruin, tree trunks, straw, woven rods, clay, hides and patched cloth.
Same hand and same colours as the Shelter (old5.py, kit_ol.py). Metres, z up, front faces -Y, the plot is centred on the origin."""
import bpy, sys
sys.path.insert(0, "<work>/shapes")
from kit_ol import *
import kits2, fort
GREY.update(daubm=.36, wattlem=.20, awicker=.30, orem=.10, oredm=.08, crag=.20, veilm=.50, veild=.30, pshield0=.30, alinen=.60, grainm=.40, asack=.40, alogd=.10, holy=.90, emberm=.10, flint=.10, berry=.10, leek=.30, waxm=.60, coinm=.40, vdoor=.15, atrunk=.16, atrunkd=.10, blog=.13, blogd=.09, trodm=.16, veilh=.7, soilm=.10, rustm=.13, ashsoil=.10, ironm=.35, gourdm=.25, vinem=.15, leaf0=.15, leaf1=.10, ringsand=.36, goldc=.6, goldd=.4, goldh=.8, maize=.42, squash=.28, pepper=.10, rustl=.12)
kits2.LAMP.update(veil=(.16, .85, 1.0), holy=(1.0, .70, .30))
nz = lambda *a: noise.noise(V(a))
def trunk(a, b, r=.11, r1=None, n=8, m="atrunk", name="trunk", ends=(1, 1)):
    """Heavy log with the bark off and pale sawn ends."""
    a, b = V(a), V(b); r1 = r*.90 if r1 is None else r1; o = log(a, b, r, r1, n, m, name); d = (b-a).normalized(); ends[0] and logend(a, -d, r); ends[1] and logend(b, d, r1); return o

# ── the ground it stands on ──
def base(hx, hy, deep, seed=0, L=1.05, H=.56, t=.44, inset=.05):
    """Under the ground: courses of old stones laid round a core, as deep as the steepest building ground asks for. On level ground nothing of it shows."""
    group("Underground base"); box(2*hx-.5, 2*hy-.5, deep-.09, (0, 0, -deep), "megadark", 0, "base core"); R = random.Random(seed*3 + 9); n = max(2, round((deep-.04)/H)); h = (deep-.04)/n
    for j in range(n):
        z = -.04 - h*(j+1)
        for i, ((dx, dy), rz, a, b) in enumerate((((0, -1), 0, hx, hy), ((1, 0), 90, hy, hx), ((0, 1), 180, hx, hy), ((-1, 0), 270, hy, hx))):
            u0, u1 = (-a+inset, a-inset-t) if j % 2 else (-a+inset+t, a-inset); k = max(1, round((u1-u0)/L)); us = [u0] + [u0 + (u1-u0)*(q + R.uniform(-.15, .15))/k for q in range(1, k)] + [u1]; tv, ov = V((-dy, dx, 0)), V((dx, dy, 0))
            for q in range(k): c = ov*(b-inset-t/2) + tv*(us[q]+us[q+1])/2; fit(us[q+1]-us[q]-.015, t, h-.012, (c.x, c.y, z), seed*300 + 900 + j*40 + i*10 + q, "mega", "base stone", rz, chips=0, worn=.03, wear=.018, rough=.008, taper=1.0)
def outline(hx, hy, seed=0, n=40, sq=4.2, amp=.13, inset=.06):
    """Uneven rim of a patch of ground: roughly the plot, corners rounded off, bays and tongues in between."""
    P = ring(hx-inset, hy-inset, sq, n); return [p*(1 - amp*(.5 + .5*max(-1, min(1, 2.2*nz(C(360*i/n)*1.7 + seed, Sn(360*i/n)*1.7, seed*.7)))) - .035*((i*7 + seed) % 5)/5) for i, p in enumerate(P)]
def yard(hx, hy, seed=0, h=.05, m="trodm", n=40, sq=4.2, green=0, pebbles=8, straw_=0, keep=lambda x, y: True, amp=.13):
    """Trodden earth over the plot, its rim uneven and dipping under the ground."""
    group("Yard ground"); R = random.Random(seed*7 + 3); out = outline(hx, hy, seed, n, sq, amp); v, f = [], []
    for q, z in ((1.0, -.07), (.955, .004), (.86, None), (.62, None), (.34, None)): v += [V((p.x*q, p.y*q, z if z is not None else h*(.50 + .85*nz(p.x*q*1.3, p.y*q*1.3, seed)))) for p in out]
    v.append(V((0, 0, h*.8))); f = [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(4) for i in range(n)] + [(4*n+i, 4*n+(i+1) % n, 5*n) for i in range(n)]; obj("trodden earth", v, f, m, 40)
    for i in range(pebbles):
        x, y, r = R.uniform(-hx+.2, hx-.2), R.uniform(-hy+.2, hy-.2), R.uniform(.035, .085)
        if keep(x, y): boulder(r, (x, y, h*.4), seed*60+i, "crag")
    for i in range(green):
        a = R.uniform(0, 360); q = R.uniform(.88, .98); x, y = [c*q for c in _onrim(out, a)]
        if keep(x, y): tuft((x, y, .0), R.randrange(6, 11), R.uniform(.13, .26), .10, seed*90+i, "gdry" if R.random() < .6 else "ggrn")
    if straw_: strewn((0, 0), min(hx, hy)*.45, straw_, seed, h*1.1)
_onrim = lambda out, a: out[int(a/360*len(out)) % len(out)].to_2d()
def strewn(c, s, n, seed=0, z=.06, lim=2.1):
    R = random.Random(seed + 80); v, f = [], []
    for i in range(n): x, y = [max(-lim*s, min(lim*s, R.gauss(q, s))) for q in c]; a = R.uniform(0, 3.14); d = V((math.cos(a), math.sin(a), 0))*R.uniform(.05, .13); s_ = V((-d.y, d.x, 0)).normalized()*.008; q = V((x, y, z + R.uniform(0, .015))); k = len(v); v += [q-d-s_, q-d+s_, q+d]; f.append((k, k+1, k+2))
    obj("strewn straw", v, f, "gdry", 0)
def oldstone(w, d, h, p, seed=0, rz=0, rx=0, ry=0, chips=2, worn=.07, taper=.95, name="old stone", rough=.016, wear=.034, snap=None): return fit(w, d, h, p, seed, "mega", name, rz, chips=chips, worn=worn, wear=wear, rough=rough, taper=taper, rx=rx, ry=ry, snap=snap)
def moss(green=.45, seed=2): overgrow(green, seed)
def less_moss(names, share, seed=0):
    """On big flat tops the mossy picture would repeat; part of them stay bare."""
    R = random.Random(seed)
    for o in ctx["col"].all_objects:
        if o.type == "MESH" and o.get("mat") == "megat" and o.name.split(".")[0] in names and R.random() < share: o["mat"] = "megaw"

# ── walls and roofs ──
def curved(c, r, z0, z1, a0, a1, m, tex, n=16, name="clay wall", lean=0.0, wob=.018, seed=0, t=.0, flip=False):
    """Piece of a round wall from angle a0 to a1; the texture runs along it in metres. lean = how much wider it gets at the top."""
    v, uv, f = [], [], []; k = max(2, round(abs(a1-a0)/360*n)); zs = (z0, (z0+z1)/2, z1)
    for j, z in enumerate(zs):
        for i in range(k+1): a = a0 + (a1-a0)*i/k; rr = (r + lean*(z-z0)/(z1-z0))*(1 + wob*nz(C(a)*1.4 + seed, Sn(a)*1.4, z)); v.append(pc(c, a, rr, z)); uv.append((D(a)*r/tex[0], -z/tex[1]))
    f = [(j*(k+1)+i, j*(k+1)+i+1, (j+1)*(k+1)+i+1, (j+1)*(k+1)+i) for j in range(2) for i in range(k)]; f = [q[::-1] for q in f] if flip else f
    return uvobj(name, v, f, uv, m, None, 50, t)
def panel(a, b, z0, z1, m="wattlem", tex=(.95, .66), t=.05, name="woven wall", lean=0.0, z1b=None):
    """Straight wall panel from a to b (outside on the right); z1b lets the top slope. lean = how far the top stands out."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A); L = d.length; d /= L; o = V((d.y, -d.x, 0)); k = max(1, round(L/.6)); v, uv = [], []; z1b = z1 if z1b is None else z1b
    for j in (0, 1):
        for i in range(k+1): q = i/k; z = (z1 + (z1b-z1)*q) if j else z0; v.append(A + d*L*q + o*lean*j + V((0, 0, z))); uv.append((L*q/tex[0], -z/tex[1]))
    return uvobj(name, v, [(i, i+1, k+2+i, k+1+i) for i in range(k)], uv, m, None, 0, t)
def hurdle(a, b, z=.0, h=.62, seed=0, t=.05):
    """Woven fence: rods round a row of stakes."""
    R = random.Random(seed+70); A, B = V((*a, z)), V((*b, z)); L = (B-A).length; n = max(2, round(L/.34)); panel(a, b, z+.03, z+h, "awicker", (.95, .66), t, "woven fence", 0, z+h*R.uniform(.93, 1.05)); [log(A.lerp(B, i/n) - V((0, 0, .05)), A.lerp(B, i/n) + V((R.uniform(-.02, .02), R.uniform(-.02, .02), h*R.uniform(1.12, 1.38))), .026, .020, 5, "apole", "fence stake") for i in range(n+1)]
def gable(E, y0, y1, x, ze, zr, m="aplank", t=.035, seed=0, w=(.16, .25), axis="x", z0=0.0, skip=lambda u: False, name="gable board"):
    """End wall of upright split boards that follow the roof: y0..y1 is the width of the house, the ridge in its middle at zr, the eaves at ze. axis = the direction the wall looks along."""
    R = random.Random(seed*3 + 1); ym, hw = (y0+y1)/2, (y1-y0)/2; u = y0; f = lambda q: zr - (zr-ze)*abs(q-ym)/hw
    while u < y1 - .03:
        ww = min(R.uniform(*w), y1-u); a, b = u + .006, u + ww - .006; zb = z0 + R.uniform(-.03, .03); P = [(a, zb), (b, zb), (b, f(b))] + ([(ym, f(ym))] if a < ym < b else []) + [(a, f(a))]; dx = R.uniform(0, .018)
        if not skip((a+b)/2): k = len(P); pt = (lambda p, s: (x + dx*E + s, p[0], p[1])) if axis == "x" else (lambda p, s: (p[0], x + dx*E + s, p[1])); grain(obj(name, [pt(p, s) for s in (-t/2, t/2) for p in P], [tuple(range(k)), tuple(reversed(range(k, 2*k)))] + [(i, (i+1) % k, k+(i+1) % k, k+i) for i in range(k)], m if R.random() < .74 else "aplankd", 0), (0, 0, 1))
        u += ww
def eyebrow(c, r0, z0, r1, z1, door=270, lift=.5, wide=24, out=.0, sag=.06, tilt=(0, 0), wob=.05, seed=0, sq=2.0, squash=1.0):
    """Shape for straw(): a round roof that lifts over the doorway like an eyebrow. sq > 2 makes the plan squarish."""
    def P(u, v):
        a = 360*u; r = r0 + (r1-r0)*v; r *= 1 + wob*nz(C(a)*1.3 + seed, Sn(a)*1.3, v); d = (a-door+180) % 360 - 180; e = lift*math.exp(-(d/wide)**2)*max(0, 1-max(v, 0)*1.6)**1.5; k = (abs(C(a))**sq + abs(Sn(a))**sq)**(-1/sq); k = 1 + (k-1)*max(0, 1-max(0, v)); g = 1 + out/r0*e/max(lift, 1e-6)
        return V((c[0] + r*k*g*C(a) + tilt[0]*v, c[1] + r*k*g*Sn(a)*squash + tilt[1]*v, z0 + (z1-z0)*v - sag*math.sin(math.pi*min(1, max(0, v))) + e))
    def S_(u, v): e = .010; p = P(u, v); n = (P(u+e, v)-P(u-e, v)).cross(P(u, v+e)-P(u, v-e)).normalized(); o = V((p.x-c[0], p.y-c[1], .2)); return p, (n if n.dot(o) > 0 else -n)
    return S_
def weigh(F_, us, vs=(.92, .02), t=.135, seg=8, seed=0, stone=.085, hang=.24, lim=None):
    """Ropes over the straw with stones on their ends, against the wind."""
    R = random.Random(seed+4)
    for i, u in enumerate(us):
        u += R.uniform(-.008, .008); P = [F_(u, vs[0] + (vs[1]-vs[0])*j/seg) for j in range(seg+1)]; tube([p + n*t for p, n in P], .012, "arope", 4, "roof rope", cap=False, smooth=0); e = P[-1][0] + P[-1][1]*(t*.7); z = e.z - R.uniform(hang*.7, hang*1.3); k = 1.0
        if lim: k = min(1, (lim-stone)/max(abs(e.x), abs(e.y), 1e-6))
        q = V((e.x*k, e.y*k, z)); rope0(e, q, r=.010); boulder(stone*R.uniform(.85, 1.1), (q.x, q.y, q.z - stone*1.4), 700 + seed*20 + i, "mega", .95)
def curtain(o, side, w, h, seed=0, m="pcl0", gather=.0, name="door curtain", folds=4.0, amp=.05):
    """Cloth or hide that hangs in a doorway, drawn to one side by gather (0..1)."""
    R = random.Random(seed*5 + 2); s = V(side).normalized(); nr = V((s.y, -s.x, 0)); o = V(o); nu, nv = 10, 7; ph = R.uniform(0, 6); v, uv = [], []
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; pull = gather*math.sin(math.pi*min(1, b*1.35)/2)*(1-.35*b); x = (a-.5)*w*(1 - pull) - w/2*pull*1.0; v.append(o + s*x + nr*(amp*math.sin(folds*6.283*a + ph)*(1 + 1.2*pull) + .01) - V((0, 0, b*h*(1 - .02*math.sin(9*a + ph))))); uv.append((a*w/1.9 + seed*.31, b*h/1.9 + seed*.17))
    return uvobj(name, v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, 70, .016)
def forked(p, h, r=.075, r1=None, seed=0, lean=(0, 0), fork=True, m="alog"):
    """Post cut from a tree where it forks, so a beam can lie in it."""
    a, b = V(p), V(p) + V((lean[0], lean[1], h)); log(a, b, r, r1 or r*.84, 7, m, "post")
    if fork: [log(b - V((0, 0, r*2.0)), b + V((g*r*1.9, 0, r*1.5)), r*.50, r*.36, 5, m, "fork") for g in (-1, 1)]
    return b
def crossed(p, d, L=.62, r=.026, spread=.32, seed=0):
    """Two poles crossed over a ridge."""
    R = random.Random(seed); d = V(d).normalized(); s = V((-d.y, d.x, 0)); p = V(p); [log(p + s*g*spread - V((0, 0, L*.62)) + d*g*.03, p - s*g*spread*.62 + V((0, 0, L*.42 + R.uniform(0, .05))) - d*g*.03, r, r*.78, 5, "apole", "crossed pole") for g in (-1, 1)]; lash(p + V((0, 0, .03)), d, r*1.15, .06, 6, 2)

# ── things people use ──
def pegs(P, d, L=.12, r=.012): [log(V(p), V(p) + V(d).normalized()*L, r, n=4, m="apole", name="peg") for p in P]
def pshield(p, rz=0, r=.30, tilt=0, roll=0, m="pshield0"):
    """Round shield of split planks with the rings painted on; faces local -Y, tilt leans its top back."""
    T = at(p, rz=rz, rx=90-tilt) @ Matrix.Rotation(D(roll), 4, "Z"); disc(T, r*.98, m, "round shield", 14, .026, .5/r, (1.0, .5), .026); lathe([(r*.96, 0), (r, .004), (r, .030), (r*.94, .036)], 14, m="ahide", T=T, name="shield rim", smooth=0); lathe([(r*.20, .040), (r*.17, .080), (0, .10)], 7, m="aplankd", T=T, name="shield boss", smooth=30)
def flintspear(a, b, r=.017, head=.20, tie=True):
    """Shaft with a knapped stone point: what militia fight with before they have iron."""
    a, b = V(a), V(b); d = (b-a).normalized(); log(a, b, r, r*.86, 5, "apole", "spear shaft"); s = side_of(d); q = d.cross(s); o = b - d*.03; obj("stone point", [o - s*.030, o + s*.030, o + d*head*.42 + s*.046, o + d*head, o + d*head*.42 - s*.046, o + d*head*.35 + q*.020, o + d*head*.35 - q*.020], [(0, 1, 5), (1, 2, 5), (2, 3, 5), (3, 4, 5), (4, 0, 5), (1, 0, 6), (2, 1, 6), (3, 2, 6), (4, 3, 6), (0, 4, 6)], "flint", 0); lash(b - d*.05, d, r, .09, 5, 2) if tie else None
def stoneaxe(p, d, up, L=.62, s=1.0):
    """Haft along d from p, a ground stone head across its far end pointing along up."""
    p, d = V(p), V(d).normalized(); u = V(up); u = (u - d*u.dot(d)).normalized(); e = p + d*L; log(p, e + d*.05, .017, .020, 5, "apole", "axe haft"); T = frame(e - d*.03, d, u); hull([T @ (V(q)*s) for q in ((-.035, -.022, -.09), (.035, -.022, -.09), (-.035, .022, -.09), (.035, .022, -.09), (-.052, -.028, .03), (.052, -.028, .03), (-.052, .028, .03), (.052, .028, .03), (-.060, -.004, .15), (.060, -.004, .15), (-.060, .004, .15), (.060, .004, .15))], "flint", "stone axe head", bevel=0, wear=0); lash(e - d*.03, d, .022, .11, 5, 2)
def pell(p, rz=0, seed=0, h=1.72, sh=True, m="thatchm"):
    """Straw man on a post for weapon drill: straw rolls bound round a cross, a sack for a head, an old shield."""
    R = random.Random(seed+11); T = at(p, rz=rz, rx=R.uniform(-3, 3), ry=R.uniform(-4, 4)); q = lambda x, y, z: T @ V((x, y, z)); log(q(0, 0, -.1), q(0, 0, h-.12), .052, .045, 6, name="post"); log(q(-.52, 0, 1.24), q(.52, 0, 1.27), .034, n=5, m="apole", name="arm pole"); roll0([q(0, 0, .72), q(0, 0, 1.02), q(0, 0, 1.36)], .185, seed, m, .28, "straw body", 6); [roll0([q(g*.16, 0, 1.25), q(g*.47, 0, 1.25)], .080, seed+2+g, m, .24, "straw arm", 3) for g in (-1, 1)]; lathe([(.05, 0), (.115, .05), (.128, .15), (.085, .26), (.03, .30)], 8, m="asack", T=T @ Matrix.Translation((0, 0, h-.26)), name="sack head", smooth=50); torus(None, .075, .014, T @ Matrix.Translation((0, 0, h-.22)), "arope", 7, 4, name="neck rope")
    for i in range(3): a = R.uniform(-30, 30); z = R.uniform(.80, 1.25); o = q(.185*Sn(a), -.185*C(a), z); d = (T.to_3x3() @ V((Sn(a) + R.uniform(-.4, .4), -C(a), R.uniform(.0, .5)))).normalized(); (i == 0 and seed % 2 == 0) and stoneaxe(o + d*.52, -d, (0, 0, -1), .48) or flintdart(o, d, seed*5+i)
    if sh: pshield(q(.44, -.13, 1.10), rz, .25, 4, seed*40)
def flintdart(o, d, seed=0): R = random.Random(seed); L = R.uniform(.34, .50); log(o - d*.05, o + d*L, .010, n=4, m="apole", name="dart shaft"); obj("dart feather", [o + d*(L-.13) + side_of(d)*.028, o + d*(L-.13) - side_of(d)*.028, o + d*L - side_of(d)*.032, o + d*L + side_of(d)*.032], [(0, 1, 2, 3)], "alinen", 0)
def drumhide(p, r=.44, h=.62, tilt=22, rz=0, m="ahide"):
    """War drum: a hollowed trunk with a hide laced over it, on crossed legs."""
    T = at(p, rz=rz) @ Matrix.Translation((0, 0, .46)) @ Matrix.Rotation(D(-tilt), 4, "X"); q = lambda x, y, z: T @ V((x, y, z)); n = 12; lathe([(r*.80, 0), (r*.97, h*.45), (r*.94, h*.96)], n, m="alog", T=T, name="drum shell", smooth=50); disc(T, r*.97, m, "drum skin", n, h, .5/1.5, (1.0, .55), .012); lathe([(r*.985, h*.84), (r*1.02, h*.86), (r*1.02, h*.97), (r*.97, h*1.012)], n, m="furm", T=T, name="drum rim", smooth=0)
    [rope0(q(r*.985*C(360*i/n), r*.985*Sn(360*i/n), h*.86), q(r*.86*C(360*(i+g*.5)/n), r*.86*Sn(360*(i+g*.5)/n), h*.10), 0, .008) for i in range(n) for g in (-1, 1)]; torus(None, r*.87, .016, T @ Matrix.Translation((0, 0, h*.10)), "arope", n, 4, name="drum cord")
    P = V(p); Q = at(p, rz=rz); [log(Q @ V((g*.46, y, 0)), Q @ V((-g*.40, y*.9, .78)), .034, n=5, name="drum leg") for g in (-1, 1) for y in (-.26, .30)]; [log(Q @ V((.05*g, .02 + .1*g, .46 + h*C(tilt) + .10)), Q @ V((.34*g, -.42, .46 + h*C(tilt) + .02)), .014, n=4, m="apole", name="drumstick") for g in (1,)]
def sheaf(p, h=1.05, r=.17, lean=(0, 0), seed=0, ears_=22):
    """Sheaf of ripe grain: stalks spread at the foot, tied at the waist, a loose brush of heavy ears on top."""
    R = random.Random(seed*3 + 5); p = V(p); n = 9; o = R.uniform(0, 1); up = lambda k, a, z: p + V((r*k*C(a) + lean[0]*z*z*h, r*k*Sn(a) + lean[1]*z*z*h, z*h)); jag = [R.uniform(-.05, .07) for _ in range(n)]; kj = [R.uniform(.88, 1.16) for _ in range(n)]; v, uv = [], []
    for k, z, w in ((1.10, 0, .99), (.74, .28, .74), (.58, .47, .60), (.80, .66, .40), (1.22, .86, .10)):
        for i in range(n+1): q = i % n; t = z + (jag[q] if z > .8 else 0); v.append(up(k*(kj[q] if z > .6 or z == 0 else 1), 360*i/n, t)); uv.append((i/n + o, w))
    f = [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(4) for i in range(n)]; m = len(v)
    for i in range(n+1): v.append(up(.52*kj[i % n], 360*i/n, .80)); uv.append((i/n + o, .34))
    f += [(4*(n+1)+i, 4*(n+1)+i+1, m+i+1, m+i) for i in range(n)]; v.append(up(0, 0, .84)); uv.append((o, .5)); f += [(m+i, m+i+1, len(v)-1) for i in range(n)]; uvobj("sheaf", v, f, uv, "grainm", None, 40); torus(tuple(up(0, 0, .47)), r*.63, .019, None, "arope", 9, 4, name="sheaf tie"); V_, uvs, F_ = [], [], []
    for i in range(ears_):                                                     # single ears: long thin leaves with the picture of an ear on them
        a = R.uniform(0, 360); q = R.uniform(.2, 1.1); c = up(q, a, R.uniform(.78, .92)); d = V((C(a)*(.25 + q*.7), Sn(a)*(.25 + q*.7), R.uniform(.35, 1.1))).normalized(); s = V((-Sn(a), C(a), 0)); L = R.uniform(.15, .27); w = .024; k = len(V_); e = c + d*L*.62; t = e + (d + V((0, 0, -R.uniform(.3, 1.1)))).normalized()*L*.45; V_ += [c - s*w*.5, c + s*w*.5, e + s*w, t, e - s*w]; u = R.random(); uvs += [(u, .42), (u+.05, .42), (u+.06, .18), (u+.03, .02), (u-.01, .18)]; F_.append((k, k+1, k+2, k+3, k+4))
    uvobj("ears", V_, F_, uvs, "grainm", None, 0)
def hay(c, r, h, seed=0, m="thatchm"):
    """Heap of straw or grain."""
    R = random.Random(seed+31); n = 11; v, uv = [], []; ph = [R.uniform(.82, 1.16) for _ in range(n)]
    for q, z in ((1.0, -.02), (.90, .30), (.62, .72), (.28, .96)):
        for i in range(n+1): a = 360*i/n; v.append((c[0] + r*q*ph[i % n]*C(a), c[1] + r*q*ph[i % n]*Sn(a), c[2] + h*z)); uv.append((i/n*r*5.2, .25 + .70*(1-z)))
    v.append((c[0], c[1], c[2] + h)); uv.append((0, .3)); f = [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(3) for i in range(n)] + [(3*(n+1)+i, 3*(n+1)+i+1, 4*(n+1)) for i in range(n)]; uvobj("straw heap", v, f, uv, m, None, 60)
def wheel0(T, r=.36, t=.07, seed=0):
    """Solid plank wheel: three boards, two cleats, a hub."""
    R = random.Random(seed); xs = (-r, -r*.34, r*.34, r); n = 6
    for a, b in zip(xs, xs[1:]):
        P = []
        for i in range(n+1): x = a + .006 + (b-a-.012)*i/n; P.append((x, math.sqrt(max(0, r*r-x*x))))
        P += [(x, -y) for x, y in reversed(P)]; P = [p for i, p in enumerate(P) if i == 0 or (V(p)-V(P[i-1])).length > 1e-4]; k = len(P); grain(obj("wheel board", [T @ V((x, y, z)) for z in (-t/2, t/2) for x, y in P], [tuple(range(k)), tuple(reversed(range(k, 2*k)))] + [(i, (i+1) % k, k+(i+1) % k, k+i) for i in range(k)], "aplank" if R.random() < .6 else "aplankd", 0), T.to_3x3() @ V((0, 1, 0)))
    [beam(T @ V((-r*.80, g*r*.38, t*.5 + .012)), T @ V((r*.80, g*r*.38, t*.5 + .012)), .07, .03, "aplankd", "wheel cleat", T.to_3x3() @ V((0, 0, 1))) for g in (-1, 1)]; lathe([(r*.20, -t*.9), (r*.20, t*.9), (r*.10, t*1.2), (0, t*1.2)], 7, m="alog", T=T, name="wheel hub", smooth=30)
def cart0(p, rz=0, L=1.05, W=.66, tip=12, seed=0, r=.32, load=None):
    """Handcart on two plank wheels, resting on its handles."""
    T = at(p, rz=rz); q = lambda x, y, z: T @ V((x, y, z)); z = r + .06; B = T @ Matrix.Translation((0, 0, z)) @ Matrix.Rotation(D(tip), 4, "X"); b = lambda x, y, zz: B @ V((x, y, zz)); [wheel0(T @ Matrix.Translation((g*(W/2+.09), 0, r)) @ Matrix.Rotation(D(90*g), 4, "Y") @ Matrix.Rotation(D(20*g), 4, "Z"), r, .06, seed+g) for g in (-1, 1)]; log(q(-W/2-.17, 0, r), q(W/2+.17, 0, r), .034, n=6, name="axle")
    [log(b(g*W*.40, -L*.95, 0), b(g*W*.40, L*.52, 0), .030, .027, 6, "apole", "cart shaft") for g in (-1, 1)]; y = -L*.42
    while y < L*.46: grain(obj("cart board", [B @ V((sx*W/2, y + sy*.145, zz)) for zz in (.03, .06) for sx, sy in ((-1, 0), (1, 0), (1, 1), (-1, 1))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], "aplank", 0), B.to_3x3() @ V((1, 0, 0))); y += .16
    for a, c in (((-W/2, -L*.42), (-W/2, L*.48)), ((W/2, L*.48), (W/2, -L*.42)), ((-W/2, L*.48), (W/2, L*.48))):
        for zz in (.16, .30): log(b(*a, zz), b(*c, zz), .020, n=4, m="apole", name="cart rail")
        [log(b(*e, .02), b(*e, .38), .022, n=4, m="apole", name="cart stake") for e in (a, c)]
    if load: load(B)
def wickers(p, r=.20, h=.30, fill=None, seed=0, m="awicker"):
    """Woven basket with a real weave."""
    n = 9; v, uv = [], []; prof = ((.72, 0), (.92, .45), (1.0, .94), (1.06, 1.0))
    for k, z in prof:
        for i in range(n+1): a = 360*i/n; v.append((p[0] + r*k*C(a), p[1] + r*k*Sn(a), p[2] + h*z)); uv.append((i/n*round(6.28*r/.95*2)/1.0, -z*h/.33))
    uvobj("basket", v, [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(3) for i in range(n)], uv, m, None, 60, .014); torus((p[0], p[1], p[2]+h), r*1.05, .016, None, m if m != "awicker" else "wattlem", 9, 4, name="basket rim")
    if fill:
        kind, mm = fill
        if kind == "flat": lathe([(r*.94, h*.80), (r*.45, h*.98), (0, h*1.02)], 9, p, mm, name="basket fill", smooth=0)
        else:
            R = random.Random(seed+50); lathe([(r*.94, h*.72), (0, h*.80)], 9, p, mm, name="basket fill", smooth=0)
            for i in range(kind): a, q = R.uniform(0, 360), r*.78*R.random()**.5; s = R.uniform(.26, .40)*r; ball((p[0] + q*C(a), p[1] + q*Sn(a), p[2] + h*.84 + s*.25 + .04*(1-q/r)), s, mm, seed*20+i)
def ball(p, r, m, seed=0, name="fruit", flat=.85): lathe([(0, -r*flat), (r*.80, -r*.45*flat), (r, .1*r), (r*.72, r*.62*flat), (0, r*.88*flat)], 6, p, m, name=name, smooth=60, rz=seed*37)
def sack0(p, s=1.0, rz=0, rx=0, m="asack", seed=None):
    """Full sack that has settled: flat foot, bulging sides, a tied neck and two ears."""
    R = random.Random(seed if seed is not None else int(p[0]*91 + p[1]*57 + rz)); T = at(p, rz=rz, rx=rx); n = 10; kj = [R.uniform(.90, 1.10) for _ in range(n)]; v, uv = [], []; prof = ((.86, 0), (1.06, .07), (1.0, .22), (.78, .35), (.30, .43), (.20, .47), (.42, .56))
    for j, (k, z) in enumerate(prof):
        for i in range(n+1): a = 360*(i % n)/n; q = k*(kj[i % n] if j < 5 else 1 + .25*C(2*a))*(1 + (.05*C(a*5) if 1 < j < 5 else 0)); v.append(T @ V((.24*s*q*1.12*C(a), .24*s*q*.92*Sn(a), z*s + (.02*Sn(3*a)*s if j == 6 else 0)))); uv.append((i/n*.80 + rz*.01, .1 + z*.85))
    uvobj("sack", v, [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(len(prof)-1) for i in range(n)], uv, m, None, 60); torus(None, .058*s, .013*s, T @ Matrix.Translation((0, 0, .455*s)), "arope", 7, 4, name="sack tie")
def pot0(p, h=.42, m="clayjar", lid=False):
    lathe([(.22*h, 0), (.42*h, .20*h), (.48*h, .46*h), (.36*h, .72*h), (.20*h, .84*h), (.27*h, .97*h), (.24*h, h), (.15*h, .92*h)], 9, p, m, name="clay pot", smooth=45)
    if lid: lathe([(.26*h, .97*h), (.18*h, 1.05*h), (.05*h, 1.08*h), (.05*h, 1.14*h), (0, 1.15*h)], 8, p, "aplankd", name="pot lid", smooth=0)
def oreboulder(r, p, seed=0, m="orem", flat=.78): o = boulder(r, p, seed, m, flat); o.name = "ore"; return o
def heap(c, r, h, n, seed=0, m="orem", size=(.10, .26), fn=None, name="ore"):
    """A pile: big pieces below, small ones on top, no two alike."""
    R = random.Random(seed*11 + 1)
    for i in range(n):
        t = (i/n)**.9; q = r*(1-t)**.75*R.random()**.45; a = R.uniform(0, 360); s = size[1] - (size[1]-size[0])*t*R.uniform(.7, 1.0); p = (c[0] + q*C(a), c[1] + q*Sn(a), c[2] + h*t*(1 - .45*q/r) - .04); (fn or oreboulder)(s, p, seed*40+i, m if not callable(m) else m(i))
def crystal0(p, d, L, r, seed=0, m="veilm", n=6, tip=.26, name="veilstone", foot=.86, set_=("veild", "veilm", "veilh")):
    """One crystal: six uneven sides, a slanted point; light runs along it."""
    R = random.Random(seed*13 + 7); p, d = V(p), V(d).normalized(); s = side_of(d); q = d.cross(s); a0 = R.uniform(0, 360); rr = [r*R.uniform(.80, 1.16) for _ in range(n)]; aa = [a0 + 360*(i + R.uniform(-.16, .16))/n for i in range(n)]; at_ = lambda i, k, z: p + (s*C(aa[i]) + q*Sn(aa[i]))*rr[i]*k + d*z; sh = [L*(1-tip)*(1 + R.uniform(-.09, .09)) for _ in range(n)]; ap = p + d*L + (s*R.uniform(-1, 1) + q*R.uniform(-1, 1))*r*.22; o = R.uniform(0, 1)
    for i in range(n):                                                         # every side is a piece of its own, so each catches the light differently
        j = (i+1) % n; P = [at_(i, foot, 0), at_(j, foot, 0), at_(j, 1, sh[j]), at_(i, 1, sh[i])]; w = max(.06, (P[1]-P[0]).length/1.1); u = o + i*.37; g = (i*2 + seed) % 5; vt = tip*.92; uvobj(name, P, [(0, 1, 2, 3)], [(u, .97), (u+w, .97), (u+w, vt), (u, vt)], set_[0] if g in (0, 3) else (m if set_[1] == "veilm" else set_[1]), None, 0); uvobj(name + " point", [P[3], P[2], ap], [(0, 1, 2)], [(u, vt), (u+w, vt), (u+w/2, .02)], (set_[2], set_[0], set_[1], set_[2], set_[1])[(i*3 + seed) % 5], None, 0)
def shardpile(c, r, n, seed=0, size=(.10, .22), z=0.0):
    R = random.Random(seed*3 + 2); [crystal0((c[0] + r*R.random()**.6*C(a), c[1] + r*R.random()**.6*Sn(a), c[2] + z), (C(a)*R.uniform(.2, 1), Sn(a)*R.uniform(.2, 1), R.uniform(.25, 1)), R.uniform(*size)*1.5, R.uniform(*size)*.34, seed*9+i, n=5) for i, a in enumerate([R.uniform(0, 360) for _ in range(n)])]
def windlass(a, b, h, r=.11, seed=0, crank=True, wraps=(.38, .62)):
    """Log drum in two forked posts, rope wound on it, a cross of handles at each end."""
    a, b = V(a), V(b); d = (b-a).normalized(); s = side_of(d); A, B = a + V((0, 0, h)), b + V((0, 0, h)); [log(p + s*g*.34, q + s*g*.03 + V((0, 0, .10)), .050, .042, 6, name="windlass post") for p, q in ((a, A), (b, B)) for g in (-1, 1)]; log(A - d*.16, B + d*.16, r, r, 9, "apole", "windlass drum"); L = (B-A).length; m0, m1 = A + d*L*wraps[0], A + d*L*wraps[1]; k = max(3, round((m1-m0).length/.05)); [torus(None, r+.012, .017, frame(m0.lerp(m1, i/k), s, d), "arope", 9, 4, name="wound rope") for i in range(k+1)]
    if crank: [log(p + d*g*.12 - q*.40, p + d*g*.12 + q*.40, .022, n=5, m="apole", name="windlass handle") for p, g in ((A, -1), (B, 1)) for q in ((s*.80 + V((0, 0, .60))), (s*-.60 + V((0, 0, .80))))]
    return m0.lerp(m1, .5) + V((0, 0, r))
def bucket(p, r=.20, h=.32, fill="orem", seed=0, hang=.42):
    """Stave bucket with a rope handle; p = its foot."""
    x, y, z = p; lathe([(r*.80, 0), (r, h), (r*.90, h), (r*.86, h*.80)], 10, p, "aplank", name="bucket", smooth=0); [torus((x, y, z + h*q), r*(.80 + .20*q) + .008, .014, None, "arope", 10, 4, name="bucket hoop") for q in (.22, .78)]; R = random.Random(seed); [oreboulder(r*R.uniform(.34, .50), (x + r*.45*C(a), y + r*.45*Sn(a), z + h*.78), seed*7+i, fill) for i, a in enumerate((20, 140, 260))] if fill else None; [rope0((x + g*r*.95, y, z+h*.94), (x, y, z+h+hang), 0, .012) for g in (-1, 1)]
def pick0(p, d, L=.85, s=1.0):
    """Antler-shaped pick: a haft and one curved horn of flint-hard wood."""
    p, d = V(p), V(d).normalized(); e = p + d*L; sd = side_of(d); log(p, e, .019, .022, 5, "apole", "pick haft"); tube([e - sd*.26*s - d*.10, e - sd*.12*s + d*.01, e + sd*.02 + d*.03, e + sd*.16*s + d*.0, e + sd*.28*s - d*.11], [.006, .018, .026, .018, .006], "flint", 5, "pick head", smooth=30)
def slatebench(p, w=1.0, d=.5, h=.62, seed=0, rz=0): T = at(p, rz=rz); [oldstone(.30, d*.72, h-.12, tuple(T @ V((g*w*.33, 0, 0))), seed+g, rz, chips=1, name="bench foot") for g in (-1, 1)]; oldstone(w, d, .15, tuple(T @ V((0, 0, h-.13))), seed+5, rz+2, chips=3, name="bench slab")
def candle(p, h=.16, r=.032, lit=True): lathe([(r*1.25, 0), (r, .02), (r*.96, h), (0, h-.01)], 6, p, "waxm", name="candle", smooth=40); lathe([(0, 0), (.014, .02), (.010, .055), (0, .085)], 5, (p[0], p[1], p[2]+h), "holy", name="candle flame", smooth=60) if lit else None
def pennon(o, side, L=.9, h=.34, seed=0, m="pcl0"):
    """Small streamer that flies sideways from a pole."""
    R = random.Random(seed); s = V(side).normalized(); nr = V((s.y, -s.x, 0)); o = V(o); nu = 8; ph = R.uniform(0, 6); v, uv = [], []
    for j in range(3):
        for i in range(nu+1): a, b = i/nu, j/2; w = h*(1-.72*a); v.append(o + s*L*a + nr*(.10*math.sin(7*a + ph)*a) + V((0, 0, -b*w - .10*a*a*L + .03*math.sin(6*a+ph)))); uv.append((a*L/1.9, b*w/1.9))
    return uvobj("streamer", v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(2) for i in range(nu)], uv, m, None, 70, .012)
