"""Caravan-fortress kit for Runai, in the materials of the game's own Runai buildings: golden sandstone, plaster, silver domes, teal glaze, purple and teal silk, cedar and rope.
Nothing here is a plain ball or a plain box: domes are ribbed, walls are coursed and corbelled, balloons are long silk envelopes cinched by ropes. Gold light is the desert's old magic: sand that runs upwards. Metres, z up, front faces -Y."""
from kit_fe import *
GREY.update(rmirror=.70, rmirrord=.45, rgilt=.40, sunseam=.40, rsand=.36, rblock=.33, rpale=.52, rdark=.16, rpave=.14, rsilver=.62, rsteel=.30, rteal=.22, rpurp=.08, stile=.30, tealsilk=.16, purpsilk=.06, creamsilk=.60, creamcord=.60, psail=.10, pgore=.30, pgored=.14, pbanr=.30, cedar=.12, palmw=.20, rug1=.14, rug2=.12, leafm=.12, leafd=.07, sandm=.60, sung=.80, screen=.40, sunline=.70, clayjar=.22, sack=.30, water=.12)
RR = random.Random(77)
# ── arches ──
ARCH = [(-.5, 0), (-.494, .19), (-.452, .41), (-.352, .62), (-.205, .80), (-.075, .935), (0, 1.0)]
def arch_pts(w, h, hs=None, n=8):
    """Curve of a pointed desert arch from the left spring over the tip to the right spring."""
    hs = h - w*.68 if hs is None else hs; L = [spline([(x, 0, z) for x, z in ARCH], i/n) for i in range(n+1)]; L = [(p.x*w, hs + p.z*(h-hs)) for p in L]; return L + [(-x, z) for x, z in L[-2::-1]]
def strip(name, A, B, m, T=None, close=False, smooth=0, uv=None):
    """Faces between two rows of points."""
    n = len(A); v = list(A) + list(B); f = [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n if close else n-1)]
    return uvobj(name, v, f, uv, m, T, smooth) if uv else obj(name, v, f, m, smooth, T=T)
def iwan(p, rz, w, h, W=None, H=None, deep=.30, face="rblock", back="screen", rim=.07, spandrel="stile", frame_=.07, hs=None, n=8, z0=0.0, rimm="rpale", inner="rsand", name="iwan", proud=False):
    """Pointed niche or gate in a wall. p = middle of the sill on the wall's face, local -Y looks out; the recess runs inwards. face = None leaves the wall around it alone."""
    T = at(p, rz=rz); T = T @ at((0, -deep, 0)) if proud else T; hs = h - w*.68 if hs is None else hs; c = arch_pts(w, h, hs, n); W = W or w + 2*(rim+frame_) + .10; H = H or h + rim + frame_ + .10; y0 = -.012
    if face:
        obj(name + " wall", [(x, y0, z) for x, z in ((-W/2, z0), (-w/2, z0), (-w/2, hs), (-W/2, hs), (w/2, z0), (W/2, z0), (W/2, hs), (w/2, hs))], [(0, 1, 2, 3), (4, 5, 6, 7)], face, 0, T=T)
    if proud: obj(name + " side", [(x, y, z) for x in (-W/2, W/2) for z in (z0, H) for y in (y0, deep)], [(0, 1, 3, 2), (4, 5, 7, 6), (2, 3, 7, 6)], face or inner, 0, T=T)
    if spandrel:
        lo = [(-W/2, hs)] + c + [(W/2, hs)]; obj(name + " spandrel", [(x, y0, z) for x, z in lo] + [(x, y0, H) for x, z in lo], [(i, i+1, len(lo)+i+1, len(lo)+i) for i in range(len(lo)-1)], spandrel, 0, T=T)
    q = [(-w/2, z0)] + c + [(w/2, z0)]; strip(name + " reveal", [(x, y0, z) for x, z in q], [(x, deep, z) for x, z in q], inner, T, smooth=40)
    if back:
        P = [(x, deep-.004, z) for x, z in q]
        if back in ("screen", "sandm"): uvobj("lit screen", P, [tuple(range(len(P)))], [(x/.62 + .5, -z/.62) for x, _, z in P], back, T, 0)
        else: obj(name + " back", P, [tuple(range(len(P)))], back, 0, T=T)
    if rim:                                                             # raised band that follows the arch
        o = []
        for i, (x, z) in enumerate(q):
            a, b = q[max(0, i-1)], q[min(len(q)-1, i+1)]; d = V((b[0]-a[0], b[1]-a[1])); d = d.normalized() if d.length > 1e-6 else V((0, 1)); nx, nz = -d.y, d.x; k = 1.25 if abs(x) < 1e-3 else 1; o.append((x + nx*rim*k, z + nz*rim*k if i not in (0, len(q)-1) else z))
        t = .034; A = [(x, y0-t, z) for x, z in q]; B = [(x, y0-t, z) for x, z in o]; m = len(q); obj(name + " rim", A + B + [(x, y0+.02, z) for x, z in q] + [(x, y0+.02, z) for x, z in o], [(i, i+1, m+i+1, m+i) for i in range(m-1)] + [(2*m+i, 2*m+i+1, i+1, i) for i in range(m-1)] + [(m+i, m+i+1, 3*m+i+1, 3*m+i) for i in range(m-1)], rimm, 0, T=T)
    if frame_: [bar(T @ V(a), T @ V(b), frame_, .06, rimm, name + " frame", T.to_3x3() @ V((0, -1, 0))) for a, b in (((-W/2+frame_/2, y0, z0), (-W/2+frame_/2, y0, H)), ((W/2-frame_/2, y0, z0), (W/2-frame_/2, y0, H)), ((-W/2, y0, H-frame_/2), (W/2, y0, H-frame_/2)))]
    return T
def loop5(p, rz, w=.085, h=.52, m="sung", frame_=.045, mf="rpale"):
    """Arrow loop with lamplight behind it: narrow, pointed, in a pale frame."""
    T = at(p, rz=rz); t = [(-w/2, 0), (w/2, 0), (w/2, h*.80), (0, h), (-w/2, h*.80)]; obj("lit slit", [(x, -.006, z) for x, z in t], [(0, 1, 2, 3, 4)], m, 0, T=T); g = w/2 + frame_; o = [(-g, -.05), (g, -.05), (g, h*.82), (0, h + frame_*1.7), (-g, h*.82)]
    A, B = [(x, -.045, z) for x, z in t], [(x, -.045, z) for x, z in o]; obj("loop frame", A + B + [(x, .02, z) for x, z in t] + [(x, .02, z) for x, z in o], [(i, (i+1) % 5, 5+(i+1) % 5, 5+i) for i in range(5)] + [(10+i, 10+(i+1) % 5, (i+1) % 5, i) for i in range(5)] + [(5+i, 5+(i+1) % 5, 15+(i+1) % 5, 15+i) for i in range(5)], mf, 0, T=T)
# ── walls ──
def smerlon(p, rz, w=.34, h=.46, t=.20, m="rpale", cap=None):
    """Stepped merlon, slimmer than a man's shoulders; cap = glazed plate on its top step."""
    q = w/2; T = at(tuple(p), rz=rz); slab([(-q, 0), (q, 0), (q, .42*h), (q*.62, .42*h), (q*.62, .74*h), (q*.26, .74*h), (q*.26, h), (-q*.26, h), (-q*.26, .74*h), (-q*.62, .74*h), (-q*.62, .42*h), (-q, .42*h)], t, T, m, 0, "stepped merlon", 0)
    if cap: box(q*.52+.05, t+.05, .035, tuple(T @ V((0, 0, h))), cap, 0, "merlon cap", rz=rz)
def merlons5(a, b, z, pitch=.50, inset=.0, **k):
    L = (V(b)-V(a)).length; n = max(1, round((L-2*inset)/pitch)); [smerlon((p.x, p.y, z), rz, **k) for p, rz in along(a, b, n, inset)]
def merlon_circle(c, r, z, n, a0=0, skip=(), **k): [smerlon(pc(c, a0 + i*360/n, r, z), a0 + i*360/n + 90, **k) for i in range(n) if i not in skip]
def corbels5(a, b, z, h=.26, out=.17, pitch=.24, w=.11, m="rpale", lip=.07, lipm="rpale", inset=.06):
    """Row of brackets that carries a wall head outwards: a->b is the wall's face with the outside on its right."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A).normalized(); o = V((d.y, -d.x, 0)); L = (B-A).length; n = max(2, round((L-2*inset)/pitch)); side_ = [(.03, 0), (-out*.42, h*.18), (-out*.62, h*.46), (-out, h*.60), (-out, h), (.03, h)]; v, f = [], []; k = len(side_)
    for i in range(n+1):
        c = A + d*(inset + (L-2*inset)*i/n); b_ = len(v); v += [c + d*s*w/2 - o*y + V((0, 0, z+zz)) for s in (-1, 1) for y, zz in side_]; f += [tuple(b_+j for j in range(k)), tuple(b_+k+j for j in reversed(range(k)))] + [(b_+j, b_+(j+1) % k, b_+k+(j+1) % k, b_+k+j) for j in range(k)]
    obj("corbel", v, f, m, 0)
    if lip: q = o*(out/2 + .02); T = frame(A.lerp(B, .5) + q + V((0, 0, z+h+lip/2)), d, (0, 0, 1)); box(L, out+.10, lip, tuple(A.lerp(B, .5) + q + V((0, 0, z+h))), lipm, 0, "corbel course", rz=math.degrees(math.atan2(d.y, d.x)))
def corbel_ring(c, r, z, h=.30, out=.20, n=16, w=.12, m="rpale", a0=0):
    v, f = [], []; side_ = [(-.04, 0), (out*.38, h*.16), (out*.60, h*.46), (out, h*.62), (out, h), (-.04, h)]; k = len(side_)
    for i in range(n):
        a = a0 + i*360/n; o = V((C(a), Sn(a), 0)); d = V((-Sn(a), C(a), 0)); b_ = len(v); v += [V((*c, z+zz)) + o*(r+y) + d*s*w/2 for s in (-1, 1) for y, zz in side_]; f += [tuple(b_+j for j in range(k)), tuple(b_+k+j for j in reversed(range(k)))] + [(b_+j, b_+(j+1) % k, b_+k+(j+1) % k, b_+k+j) for j in range(k)]
    obj("corbel", v, f, m, 0)
def round5(c, prof, m, name, n=28, smooth=30, **k):
    """Round masonry: the stone courses run round it."""
    o = lathe(prof, n, (*c, 0), m, name=name, smooth=smooth, **k); o["drum"] = max(r for r, z in prof); return o
def rim5(c, prof, m, name, n=28, smooth=0):
    """Ring with an open middle; the profile closes on itself."""
    k = len(prof); v = [pc(c, 360*i/n, r, z) for r, z in prof for i in range(n)]; o = obj(name, v, [(j*n+i, j*n+(i+1) % n, ((j+1) % k)*n+(i+1) % n, ((j+1) % k)*n+i) for j in range(k) for i in range(n)], m, smooth); o["drum"] = max(r for r, z in prof); return o
def skin(prof, n, m, T, name, smooth=40):
    """Turned shape without any lids."""
    v = [T @ V((r*C(360*i/n), r*Sn(360*i/n), z)) for r, z in prof for i in range(n)]; return obj(name, v, [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for j in range(len(prof)-1) for i in range(n)], m, smooth)
def coursed(c, h0, b, zb, zs, m="rdark", h=.13, out=.012, name="dark course"):
    """Dark courses in a square battered tower: half width h0 at zb, leaning in b per metre."""
    for z in zs: H, H1 = h0 - b*(z-zb) + out, h0 - b*(z+h-zb) + out; frus(2*H, 2*H, 2*H1, 2*H1, h, (*c, z), m, 0, name)
def pegs5(P, L=.26, r=.030):
    for p, d in P: p, d = V(p), V(d).normalized(); pole(p - d*.05, p + d*L, r, r*.8, 5, "palmw", "wall peg")
# ── silver ──
DOME = [(1.0, 0), (1.045, .10), (1.055, .22), (1.02, .40), (.93, .58), (.78, .75), (.58, .90), (.36, 1.02), (.17, 1.11), (.06, 1.20), (0, 1.30)]
def finial5(p, s=1.0, m="rsilver"):
    """Silver ball, collar and long needle, as on the game's domes and minarets."""
    lathe([(.030, 0), (.075, .03), (.055, .07), (.10, .13), (.118, .20), (.10, .27), (.045, .33), (.060, .37), (.030, .42), (.016, .60), (0, .98)], 10, p, m, name="finial", smooth=40).scale = (1, 1, 1)
def finialS(p, s=1.0, m="rsilver"): lathe([(r*s, z*s) for r, z in ((.030, 0), (.075, .03), (.055, .07), (.10, .13), (.118, .20), (.10, .27), (.045, .33), (.060, .37), (.030, .42), (.016, .60), (0, .98))], 10, p, m, name="finial", smooth=40)
def dome5(c, z, r, tall=1.0, ribs=12, m="rsilver", ribm="rsilver", fin=1.0, sub=3, rib=.022, prof=DOME, lit=None):
    """Ribbed dome with a slight onion swell: each panel bellies out between its ribs. Returns the height of its tip."""
    n = ribs*sub; k = 22; P = [spline([(x, 0, y) for x, y in prof], i/k) for i in range(k+1)]; P = [(max(p.x, 0)*r, p.z*r*tall) for p in P]; v, uv = [], []; l = 0
    for j, (q, zz) in enumerate(P):
        l += math.hypot(q-P[j-1][0], zz-P[j-1][1]) if j else 0
        for i in range(n+1): a = 360*i/n; b = math.sin(math.pi*((i % sub)/sub)); w = q*(1 + .028*b*min(1, q/r*2)); v.append((c[0] + w*C(a), c[1] + w*Sn(a), z + zz)); uv.append((i/sub/3, -l/1.1))
    uvobj("dome", v, [(j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i) for j in range(k) for i in range(n)], uv, m, None, 50)
    for i in range(ribs):
        a = 360*i/ribs; o = V((C(a), Sn(a), 0)); d = V((-Sn(a), C(a), 0)); R_ = [V((c[0], c[1], z)) + o*q + V((0, 0, zz)) for q, zz in P[:-1:2]]; w = [rib*(.35 + .65*min(1, q/r*1.3)) for q, zz in P[:-1:2]]; N = [(o*1.0 + V((0, 0, .5*j/len(R_)))).normalized() for j in range(len(R_))]; v = []; f = []
        for j, p in enumerate(R_): v += [p - d*w[j] - N[j]*.01, p + N[j]*w[j]*1.5, p + d*w[j] - N[j]*.01]
        obj("dome rib", v, [(3*j+k_, 3*j+k_+1, 3*j+k_+4, 3*j+k_+3) for j in range(len(R_)-1) for k_ in (0, 1)], ribm, 0)
    lathe([(r*1.02, -.02), (r*1.09, 0), (r*1.10, .05), (r*1.04, .085)], n, (*c, z), ribm, name="dome ring", smooth=0); tip = z + P[-1][1]
    if fin: finialS((*c, tip - .08*fin), fin); tip += .90*fin
    return tip
def lantern5(p, s=1.0, W=0, drop=.30):
    """Pierced silver lantern on a chain; p = the hook."""
    x, y, z = p; bar((x, y, z), (x, y, z-drop), .012, None, "rsteel", "lantern chain", (1, 0, 0)); z -= drop; lathe([(0, 0), (.035*s, -.03*s), (.11*s, -.10*s), (.115*s, -.12*s)], 8, (x, y, z), "rsilver", name="lantern cap", smooth=0); cyl(.075*s, .15*s, (x, y, z-.27*s), "sung", 8, name="lantern", smooth=0); [bar((x + .092*s*C(a), y + .092*s*Sn(a), z-.12*s), (x + .092*s*C(a), y + .092*s*Sn(a), z-.27*s), .016*s, None, "rsteel", "lantern bar", (C(a), Sn(a), 0)) for a in range(0, 360, 60)]; lathe([(.105*s, -.27*s), (.095*s, -.30*s), (0, -.38*s)], 8, (x, y, z), "rsilver", name="lantern foot", smooth=0)
    if W: lamp((x, y, z-.20*s), "sun", W, .1)
def sunmirror(p, az, tilt, r=.55, L=1, stone=True):
    """The burning mirror, this people's gun: a silver sun on a yoke that throws the light of its sun-stone. Its rim burns with rays; more of them with every level."""
    x, y, z = p; lathe([(.30, 0), (.30, .06), (.17, .11), (.12, .30), (.15, .33)], 12, p, "rsteel", name="mirror foot", smooth=0); h = .36 + r*1.04; F = at((x, y, z+h), rz=az) @ Matrix.Rotation(D(90-tilt), 4, "Y"); ax = V((-Sn(az), C(az), 0)); o = V((x, y, z))
    for g in (-1, 1): q = [o + V((0, 0, .31)), o + ax*g*r*.72 + V((0, 0, .36)), o + ax*g*(r+.10) + V((0, 0, .36 + r*.40)), o + ax*g*(r+.10) + V((0, 0, h+.05))]; tube([spline(q, i/7) for i in range(8)], [.050]*6 + [.040, .034], "rsteel", 6, "mirror yoke"); lathe([(.055, -.05), (.055, .05)], 8, m="rsilver", T=frame(o + ax*g*(r+.10) + V((0, 0, h)), (0, 0, 1), ax), name="yoke pin", smooth=0)
    n = 24; R_ = random.Random(int(az)); prof = [(r, .055), (r*.66, -.045), (r*.30, -.098)]; q3 = lambda d, a_, zz: F @ V((d*C(a_), d*Sn(a_), zz))
    for j, m_ in ((0, 16), (1, 12)):
        (d0, z0_), (d1, z1_) = prof[j], prof[j+1]
        for i in range(m_): a0, a1 = 360*(i+.03)/m_, 360*(i+.97)/m_; e_ = R_.uniform(-.026, .026); g_ = R_.uniform(-.026, .026); obj("mirror face", [q3(d0*.985, a0, z0_+e_), q3(d0*.985, a1, z0_+g_), q3(d1*1.03, a1, z1_-e_*.6), q3(d1*1.03, a0, z1_-g_*.6)], [(0, 1, 2, 3)], "rmirror" if (i+j) % 2 else "rmirrord", 0)
    lathe([(r*.30, -.098), (r*.22, -.070), (r*.08, -.060), (0, -.055)], 12, m="rgilt", T=F, name="mirror heart", smooth=0); skin([(r, .055), (r*1.05, .035), (r*1.02, -.03), (r*.55, -.14), (.10, -.18), (.08, -.28), (.001, -.28)], n, "rsteel", F, "mirror back")
    k = (12, 16, 20)[L-1]
    for i in range(k): a = 360*i/k; l = r*((.20, .26, .34)[L-1] if i % 2 == 0 else (.11, .15, .20)[L-1]); w = 360/k*.36; q = lambda b, d, zz: F @ V((d*C(b), d*Sn(b), zz)); hullp = [q(a-w, r*1.01, .045), q(a+w, r*1.01, .045), q(a, r*1.02+l, .07), q(a-w, r*1.01, .010), q(a+w, r*1.01, .010)]; obj("mirror ray", hullp, [(0, 1, 2), (4, 3, 2), (3, 0, 2), (1, 4, 2)], "rsilver", 0)
    [annulus(None, r*q+w_, r*q-w_, .018, F @ at((0, 0, zz+.012)), "rgilt", n=24, name="mirror ring", bevel=0) for q, zz, w_ in ((1.0, .052, .022), (.655, -.040, .016))]
    if stone: crystal(.34*r/.55, .085*r/.55, (0, 0, 0), "sung", 6, name="sun-stone", ).matrix_world = ctx["T"] @ F @ at((0, 0, .10)); [bar(F @ V((r*.92*C(b), r*.92*Sn(b), .035)), F @ V((.055*C(b), .055*Sn(b), .25)), .022, None, "rsteel", "mirror arm", F.to_3x3() @ V((0, 0, 1))) for b in (90, 210, 330)]; g = F @ V((0, 0, .35)); lamp(tuple(g), "sun", 12 + 6*L, .12)
    return F
# ── silk ──
def silk5(f, nu, nv, m, name="silk", su=1.3, sv=1.3, Lu=None, Lv=None, solid=.014, u0=0, u1=1, v0=0, v1=1, smooth=70):
    """Cloth from a function f(u, v); the weave runs true to its real size."""
    P = [[f(u0 + (u1-u0)*i/nu, v0 + (v1-v0)*j/nv) for i in range(nu+1)] for j in range(nv+1)]; Lu = Lu or sum((P[nv//2][i+1]-P[nv//2][i]).length for i in range(nu)); Lv = Lv or sum((P[j+1][nu//2]-P[j][nu//2]).length for j in range(nv)); v = [p for r in P for p in r]; uv = [(i/nu*Lu/su, j/nv*Lv/sv) for j in range(nv+1) for i in range(nu+1)]
    return uvobj(name, v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, smooth, solid)
def sail5(A, B, C_, D_, sag=.35, peak=.25, folds=5, amp=.055, scallop=3, bite=.16, m="psail", hem="creamsilk", hemw=.10, nu=30, nv=12, ph=0.0, tassels=True, ropes=None, name="shade sail", bands=False):
    """Shade sail: A-B is its high edge, tied up at the two ends and hanging between them; D-C the low edge, tied at `scallop`+1 points and drawn in between them. Folds run from tie to tie."""
    a, b, c, d = V(A), V(B), V(C_), V(D_); up = V((0, 0, 1)); mid = ((c+d)-(a+b))/2; inn = -V((mid.x, mid.y, 0)).normalized(); nn = (b-a).cross(d-a).normalized(); nn = nn if nn.z > 0 else -nn; W = ((b-a).length + (d-c).length)/2; H = mid.length
    def f(u, v):
        s = abs(math.sin(math.pi*scallop*u)); p = a.lerp(b, u).lerp(d.lerp(c, u), v); p = p - up*(peak*math.sin(math.pi*u)*(1-v)**1.6 + sag*math.sin(math.pi*v)**.9*(.55 + .45*math.sin(math.pi*u))) + (inn*bite + up*bite*.25)*s*v**3
        g = math.sin(2*math.pi*folds*u + ph + 1.6*v)*(.35 + .65*v) + .45*math.sin(2*math.pi*folds*1.7*u + 2.3*ph - 2.1*v); return p + nn*amp*g*math.sin(math.pi*min(1, .12 + v*.95))**.6
    e, h = hemw/W, hemw/H*1.05; silk5(f, nu, nv, m, name, u0=e, u1=1-e, v0=.02, v1=1-h)
    if hem: silk5(f, nu, 2, hem, "sail hem", v0=1-h, v1=1.0, Lv=.20); [silk5(f, 2, nv, hem, "sail hem", u0=q, u1=q+e, v0=.02, v1=1-h, Lu=.20) for q in (0, 1-e)]
    if bands: [silk5(lambda u, v, i=i: f(i/scallop + (u-.5)*.055/W*(1.3 - .6*v), v) + nn*.012, 1, nv, hem, "sail band", solid=0, v0=.02, v1=.97, Lu=.1) for i in range(1, scallop)]
    ties = [f(i/scallop, 1) for i in range(scallop+1)]
    if tassels: [tassel(f((i+.5)/scallop, 1) - up*.01, .16) for i in range(scallop)]
    if ropes: [pole(t, V(r), .013, None, 4, "rope", "guy rope", cap=False) for t, r in zip(ties, ropes)]
    return f
def tassel(p, L=.16, m="purpsilk"): x, y, z = p; lathe([(.006, 0), (.022, -.02), (.014, -.045), (.030, -.065), (.040, -L)], 5, (x, y, z), m, name="tassel", smooth=0)
def awning5(p, rz, w, out, drop, m="tealsilk", m2="creamsilk", stripes=7, poles=True, val=.15, z_=0.0, polem="cedar"):
    """Trader's awning on two poles: p = middle of its upper edge on the wall; striped cloth with a scalloped front."""
    T = at(p, rz=rz); f = lambda u, v: T @ V(((u-.5)*w*(1+.06*v), -out*v, -drop*v - .07*math.sin(math.pi*v)*(1-.4*abs(2*u-1)) + .012*math.sin(u*math.pi*stripes*2)*v))
    for i in range(stripes): silk5(f, 3, 6, m if i % 2 == 0 else m2, "awning", u0=i/stripes, u1=(i+1)/stripes, solid=.012)
    for i in range(stripes): u0, u1 = i/stripes, (i+1)/stripes; a, b = f(u0, 1), f(u1, 1); obj("awning edge", [a, b, b - V((0, 0, val*.55)), a.lerp(b, .5) - V((0, 0, val)), a - V((0, 0, val*.55))], [(0, 1, 2, 3, 4)], m if i % 2 == 0 else m2, 0, solid=.012)
    bar(T @ V((-w/2, .01, 0)), T @ V((w/2, .01, 0)), .035, None, polem, "awning rail"); q = [f(u, 1) for u in (.0, 1.0)]; pole(q[0] - (q[1]-q[0]).normalized()*.05, q[1] + (q[1]-q[0]).normalized()*.05, .020, None, 6, polem, "awning rail")
    if poles: [(pole(V((e.x, e.y, z_)), e + V((0, 0, .05)), .026, .020, 6, polem, "awning pole"), lathe([(.03, 0), (.04, .03), (0, .11)], 6, tuple(e + V((0, 0, .05))), "rsilver", name="pole tip", smooth=0)) for e in q]
    return f
def banner5(o, side, w, h, seed=0, wave=.04, bar_=True, m="pbanr", tail=.16):
    """Caravan banner: silver bar, long cloth with the lifted sun, tapered foot with tassels."""
    s = V(side).normalized(); dn = V((0, 0, -1)); n = s.cross(dn).normalized(); o = V(o); nu, nv = 6, 12; ph = seed*1.7; v, uv = [], []
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; t = tail*(1-abs(2*a-1)); v.append(o + s*(a-.5)*w + dn*(b*h + (t*b**6)) + n*(wave*math.sin(4.6*a + ph + 3.0*b)*min(1, 1.6*b))); uv.append((a, b*(1 if j < nv else 1)))
    uvobj("caravan banner", v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, 60, .016)
    if bar_: pole(o - s*(w/2+.07), o + s*(w/2+.07), .022, None, 6, "rsilver", "banner bar"); [lathe([(.018, 0), (.040, .02), (.030, .05), (0, .08)], 6, m="rsilver", T=frame(o + s*g*(w/2+.06), dn, s*g), name="bar knob", smooth=0) for g in (-1, 1)]
    [tassel(o + s*g*w/2 + dn*h, .13) for g in (-1, 1)]; tassel(o + dn*(h+tail), .15)
def streamer(P, W, side=(0, 0, 1), m="psail", hem="creamsilk", seed=0, nv=22, ripple=.07, waves=2.6):
    """Long loose silk in the wind along the points P; W = widths along it."""
    s = V(side).normalized(); ph = seed*1.9
    def f(u, v):
        p = spline(P, v); w = lerpw(W, v); t = (spline(P, min(1, v+.02)) - spline(P, max(0, v-.02))).normalized(); q = (s - t*s.dot(t)).normalized(); n = t.cross(q).normalized(); return p + q*w*(u-.5) + n*ripple*math.sin(6.283*(waves*v + .30*u) + ph)*min(1, v*2.5)
    silk5(f, 5, nv, m, "streamer", solid=0, u0=.10, u1=.90); [silk5(f, 1, nv, hem, "streamer hem", solid=0, u0=q, u1=q+.10) for q in (0, .90)] if hem else None
def carpet5(o, side, down, w, h, m="rug1", wave=.018, over=.0, rz=None):
    """Carpet hung over a wall or laid on a floor, fringed at both ends."""
    s, dn = V(side).normalized(), V(down).normalized(); n = s.cross(dn).normalized(); o = V(o); nu, nv = 4, 7; v, uv = [], []
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; v.append(o + s*(a-.5)*w + dn*b*h + n*wave*math.sin(5*a + 3*b)*b); uv.append((a, b))
    uvobj("carpet", v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, 60, .018); k = max(4, round(w/.055)); [obj("carpet fringe", [o + s*((i+.12)/k-.5)*w + dn*h, o + s*((i+.88)/k-.5)*w + dn*h, o + s*((i+.5)/k-.5)*w + dn*(h+.075)], [(0, 1, 2)], "creamsilk", 0, solid=.008) for i in range(k)]
def drape5(a, b, z0, z1, tie=.55, m="purpsilk", hem="creamsilk", inner=.30, pleats=7):
    """Two heavy curtains drawn to the sides of a gate and tied."""
    A, B = V((*a, 0)), V((*b, 0)); d = (B-A); L = d.length; d /= L; n = V((d.y, -d.x, 0)); zt = z0 + (z1-z0)*tie
    for g, o in ((1, A), (-1, B)):
        def f(u, v, g=g, o=o):
            z = z1 + (z0-z1)*v; k = (z1-zt)/(z1-z0); w = L*(.5 + (inner-.5)*(1-(1-min(1, v/k))**2.2)) if v < k else L*(inner + .10*((v-k)/(1-k))**.8); w = w*(1 if v < k or True else 1); pin = math.exp(-((v-k)/.07)**2); w *= 1 - .22*pin; return o + d*g*w*u + V((0, 0, z)) + n*(.055*math.sin(2*math.pi*pleats*u + .8*v)*(.5 + .5*v)*(1-.5*pin) + .05)
        silk5(f, pleats*4, 12, m, "gate drape", solid=.012, u1=.93); silk5(f, 2, 12, hem, "drape hem", solid=.012, u0=.93, Lu=.2); q = f(.5, (z1-zt)/(z1-z0)); w = (f(1, (z1-zt)/(z1-z0)) - f(0, (z1-zt)/(z1-z0))).length; bar(q - d*w*.52 + n*.07, q + d*w*.52 + n*.07, .07, .05, "rsilver", "drape tie", n); tassel(q + d*g*w*.40 + n*.11, .22, "tealsilk")
# ── balloons: long pointed silk envelopes, never a ball ──
def skyboat(c, ax, L=3.5, W=1.0, Hu=.95, Hd=.80, rise=.42, bays=6, gores=10, seed=0, spar=None, stern=.7, flameW=22, ridge=.24, tail=1):
    """A lifting envelope shaped like a seed pod: long, pointed at both ends, its back a soft ridge that bends upwards, ropes and hoops biting into the cloth so that every field bellies out by its own amount.
    c = its middle, ax = the way it lies (level, towards the stern), W, Hu, Hd = how far it reaches sideways, up and down; spar = the beam under it that its ropes hold."""
    R = random.Random(seed*31 + 5); a = V((ax[0], ax[1], 0)).normalized(); s = V((-a.y, a.x, 0)); up = V((0, 0, 1)); c = V(c); nb = 4; ng = 4; amp = [[R.uniform(.45, 1.55) for _ in range(gores)] for _ in range(bays)]; sw = [R.uniform(-.05, .05) for _ in range(4)]
    k = lambda t: max(0, math.sin(math.pi*t**.86))**.78                              # blunt bow, long tapering stern
    mid = lambda t: c + a*L*(t-.5) + up*(rise*(2*t-1)**2 + .10*(t-.5)) + s*(sw[0]*math.sin(3.1*t) + sw[1]*math.sin(6.3*t))
    def ring_(t, ph, bay, g, u, w):
        q = k(t); co, si = C(ph), Sn(ph); x = W*q*co*(1 - .30*max(0, -si)**1.2); z = ((Hu*(si + ridge*max(0, 1-abs(co)/.52)**1.5)) if si > 0 else Hd*si)*q; b = .135*amp[bay][g]*(math.sin(math.pi*u)**.75)*(.25 + .75*math.sin(math.pi*w)**.7) - .045*(1-math.sin(math.pi*w)); return mid(t) + s*x + up*z + (s*co + up*si)*b*q**.5
    st = [i/bays for i in range(bays+1)]; md = (bays//2-1, bays//2) if bays % 2 == 0 else (bays//2,)
    for g in range(gores):
        p0 = 360*g/gores + 90; V_, U_, F_ = [], [], []                  # a seam runs along the ridge
        for bay in range(bays):                                          # woven fields amidships, plain ones towards the ends
            base = len(V_)
            for r in range(nb+1):
                t = .012 + .976*(bay + r/nb)/bays; V_ += [ring_(t, p0 + 360/gores*i/ng, bay, g, i/ng, r/nb) for i in range(ng+1)]; U_ += [(i/ng, (.505 + .49*r/nb) if bay in md else (.005 + .49*r/nb)) for i in range(ng+1)]
            F_ += [(base + r*(ng+1)+i, base + r*(ng+1)+i+1, base + (r+1)*(ng+1)+i+1, base + (r+1)*(ng+1)+i) for r in range(nb) for i in range(ng)]
        uvobj("balloon silk", V_, F_, U_, "pgore" if g % 2 else "pgored", None, 75)
    hoop = lambda t, grow=1.0: [mid(t) + (ring_(t, 90 + 360*i/24, min(bays-1, int(t*bays)), 0, 0, 0) - mid(t))*grow for i in range(25)]
    for i, t in enumerate(st[1:-1]): e_ = i in (0, bays-2); tube(hoop(t, 1.015), .030 if e_ else .022, "rsilver" if e_ else "rope", 4, "balloon hoop", cap=False, up=a)
    for g in range(gores):
        ph = 360*g/gores + 90; q = [ring_(.02 + .96*j/14, ph, min(bays-1, int((.02+.96*j/14)*bays)), g, 0, .5) + (s*C(ph) + up*Sn(ph))*.010 for j in range(15)]
        if g == 0: tube(q, .030, "creamcord", 5, "balloon crest", cap=False)
        else: tube(q, .012, "rope", 3, "balloon rope", cap=False)
    for g, t in ((-1, 0), (1, 1)): d = (mid(t) - mid(t - g*.06)).normalized(); o = 1.0 if g < 0 else .72; lathe([(.21*o, -.27), (.17*o, -.12), (.075, -.01), (.09, .03), (.032, .08), (.018, .22), (0, .36)], 10, m="rsilver", T=frame(mid(t), s, d), name="balloon cap", smooth=40)
    if tail:                                                            # a scalloped valance along both flanks, like the edge of a caravan tent
        n = 14
        for g in (0, 180):
            q = [ring_(.10 + .80*j/n, g-9 if g == 0 else g+9, min(bays-1, int((.10 + .80*j/n)*bays)), 0, 0, .5) + s*(.012 if g == 0 else -.012) for j in range(n+1)]; v, f = [], []; out = s*(1 if g == 0 else -1)
            for j in range(n): k_ = len(v); A_, B_ = q[j], q[j+1]; h = .15*(.55 + .45*math.sin(math.pi*(j+.5)/n)); v += [A_, B_, B_ - up*h*.35 + out*.02, A_.lerp(B_, .5) - up*h + out*.03, A_ - up*h*.35 + out*.02]; f.append(tuple(range(k_, k_+5)))
            obj("balloon valance", v, f, "creamsilk", 0, solid=.010); tube(q, .014, "purpsilk", 4, "valance cord", cap=False)
    # the mouth: a short silk neck, a silver pan and the sun-stone that burns in it
    m_ = mid(.46) - up*(Hd*.97); lathe([(.30, .16), (.25, .02), (.27, -.10), (.31, -.15)], 14, tuple(m_), "psail", name="balloon neck", smooth=60); lathe([(.05, -.52), (.17, -.47), (.21, -.38), (.19, -.38), (.12, -.44)], 10, tuple(m_), "rsilver", name="burner pan", smooth=0); crystal(.26, .075, tuple(m_ - up*.46), "sung", 6, name="sun-stone"); [bar(m_ + V((.20*C(q), .20*Sn(q), -.40)), m_ + V((.28*C(q), .28*Sn(q), -.13)), .014, None, "rsteel", "burner stay") for q in (30, 150, 270)]; flame(tuple(m_ - up*.42), .34, .52, seed*5 + 2, 1, 1.35); lamp(tuple(m_ - up*.62), "sun", flameW, .2)
    if spar:                                                            # a pair of ropes from every hoop to the beam it carries
        A, B = V(spar[0]), V(spar[1])
        for i, t in enumerate(st[1:-1]):
            q = A.lerp(B, .04 + .92*i/(len(st)-3)); [pole(ring_(t, ph, min(bays-1, int(t*bays)), 0, 0, 0), q + up*.03, .013, None, 4, "rope", "lifting rope", cap=False) for ph in (196, 344)]; torus(None, .055, .013, frame(q + up*.02, a, s), "rsilver", 8, 4, name="rope eye")
    return mid
# ── old magic: sand that runs upwards ──
def sandribbon(P, W, nrm=None, seg=26, name="rising sand", bulge=.22, seed=0, uv0=.5, m="sandm", stretch=.55):
    """Band of glowing sand along the points P; its texture runs with the flow."""
    q = P if len(P) > 12 else [spline(P, i/seg) for i in range(seg+1)]; n_ = len(q)-1; L = [0.0]; [L.append(L[-1] + (b-a).length) for a, b in zip(q, q[1:])]; K_ = 4; v, uv = [], []; R = random.Random(seed); ph = R.uniform(0, 6)
    for i, p in enumerate(q):
        t = i/n_; w = lerpw(W, t); d = (q[min(i+1, n_)] - q[max(i-1, 0)]).normalized(); u_ = V(nrm(t) if callable(nrm) else (nrm or (0, 0, 1))); s = (u_ - d*u_.dot(d)).normalized(); nn = d.cross(s)
        for k in range(K_+1): x = 2*k/K_-1; e = 1 + .14*math.sin(5.1*i*.8 + ph + (0 if x < 0 else 2.0))*abs(x); v.append(p + s*x*w/2*e + nn*w*bulge*(1-x*x)*.5); uv.append((uv0 + x*w*.5/.70, -L[i]/.70*stretch))
    return uvobj(name, v, [(i*(K_+1)+k, i*(K_+1)+k+1, (i+1)*(K_+1)+k+1, (i+1)*(K_+1)+k) for i in range(n_) for k in range(K_)], uv, m, None, 80)
def vortex(c, z0, z1, r0, rm, r1, zt=None, turns=.95, n=3, w=(.26, .20, .15, .18, .24), a0=20, name="rising sand"):
    """The lift: bands of sand wind up out of the well, draw together and open again under what they carry, like an hourglass that runs the wrong way."""
    rad = lambda t: (r0*(1-t)**2 + 2*rm*.55*t*(1-t) + r1*t*t) + .05*math.sin(9*t); N = 34
    for j in range(n):
        P = [pc(c, a0 + 360*j/n + 360*turns*(i/N)**.9, rad(i/N), z0 + (z1-z0)*(i/N)) for i in range(N+1)]; sandribbon(P, w, (0, 0, 1), name=name, seed=j)
        P = [pc(c, a0 + 60 + 360*j/n + 360*turns*1.25*(i/N), rad(i/N)*.74, z0 + ((zt or z1)-z0)*(i/N)) for i in range(N+1)]; tube(P, [.012 + .020*math.sin(math.pi*max(.02, min(.98, i/N))) for i in range(N+1)], "sunline", 4, "sand thread", smooth=60)
def grains(c, z0, z1, r0, r1, n=46, seed=3, s=(.016, .034)):
    """Single grains caught in the rising sand."""
    R = random.Random(seed); v, f = [], []
    for i in range(n):
        t = R.random(); a = R.uniform(0, 360); r = r0 + (r1-r0)*t + R.uniform(-.12, .30); q = R.uniform(*s)*(1.2 - .5*t); p = pc(c, a, r, z0 + (z1-z0)*t); b = len(v); v += [p + V((q, 0, 0)), p + V((0, q, 0)), p - V((q, 0, 0)), p - V((0, q, 0)), p + V((0, 0, q*1.7)), p - V((0, 0, q*1.7))]; f += [(b+i_, b+(i_+1) % 4, b+4) for i_ in range(4)] + [(b+(i_+1) % 4, b+i_, b+5) for i_ in range(4)]
    obj("sand grain", v, f, "sung", 0)
def sunring(c, z, R, L=2, stones=(), seed=70):
    """Ring of running light between two silver hoops, rays on its rim; stones torn from the old walls ride on it."""
    n = 60; v, uv = [], []
    for i in range(n+1):
        a = 360*i/n
        for r, zz in ((R-.085, .0), (R, .022), (R+.085, .0)): v.append(pc(c, a, r, z+zz)); uv.append((.5 + (r-R)/1.3*1.6, a/360*round(2*math.pi*R/1.3*.55)))
    uvobj("ring of light", v, [(3*i+k, 3*i+k+1, 3*i+k+4, 3*i+k+3) for i in range(n) for k in (0, 1)], uv, "sandm", None, 80); [torus((*c, z), r, .020, None, "rsilver", 60, 5, name="ring hoop") for r in (R-.105, R+.105)]
    k = 36
    for i in range(k):
        a = 360*i/k
        if any(abs((a-s+180) % 360-180) < 12 for s in stones): continue
        l = .26 if i % 3 == 0 else .13; w = 2.0 if i % 3 == 0 else 1.5; obj("ring ray", [pc(c, a-w, R+.12, z), pc(c, a+w, R+.12, z), pc(c, a, R+.12+l, z), pc(c, a, R+.13, z+.03)], [(0, 1, 2), (0, 3, 1), (1, 3, 2), (2, 3, 0)], "rsilver", 0)
    for i, a in enumerate(stones):
        w, d, h = [(.56, .38, .66), (.46, .38, .52), (.52, .36, .58)][i % 3]; p = pc(c, a, R+.02, z - h*.52); T = at(tuple(p), rz=a+8, ry=8*(-1)**i, rx=7*(1 if i % 3 else -1)); fit(w, d, h, tuple(p), seed+i, "mega", "riding stone", a+8, chips=3, worn=.10, wear=.035, taper=.90, rx=7*(1 if i % 3 else -1), ry=8*(-1)**i); [torus(None, 1, .012, T @ Matrix.Translation((0, 0, h*q)) @ Matrix.Diagonal((w*.54, d*.54, 1, 1)), "sunline", 14, 4, name="stone band") for q in (.36, .62)]
def seam(p, n, L, seed=0, w=.022, down=(0, 0, -1), wild=.42, forks=2, m="sunseam"):
    """A crack in the old stones, healed: melted sand has run into it and still glows a little. It wanders along the real surface from p, wide where it starts, a hair where it ends."""
    R = random.Random(seed*11 + 3); n = V(n).normalized(); d = V(down).normalized(); s = n.cross(d).normalized()
    def S_(q): h = on_stone(q, n); return None if (h-q).length < 1e-6 and q is not None and (h - q).dot(n) == 0 else h + n*.003
    def run(o, d, L, w, wild):
        k = max(3, round(L/.10)); q = [S_(o)]; o = V(o); dr = R.uniform(-wild, wild)
        for i in range(k): dr = dr*.70 + R.uniform(-wild, wild)*.62; o = o + (d + s*dr).normalized()*(L/k)*R.uniform(.7, 1.3); q.append(S_(o))
        for i, (a, b) in enumerate(zip(q, q[1:])):
            t = i/k; j = R.uniform(.75, 1.2)
            if a is None or b is None or (b-a).length > .26 or abs((b-a).normalized().dot(n)) > .72: break                # the crack ends where its stone ends
            bar(a, b, w*(1 - t)**.7*j + .004, .010, m, "sun seam", n)
        return [p for p in q if p is not None]
    q = run(V(p), d, L, w, wild)
    for j in range(forks):
        if len(q) > 2: i = R.randrange(1, max(2, int(len(q)*.7))); g = R.choice((-1, 1)); run(q[i] - n*.003, (d + s*g*R.uniform(.45, .9)).normalized(), L*R.uniform(.22, .42), w*.68, wild*.8)
def rootstones(c, z, r=1.95, drop=1.45, seed=7):
    """What the upper house stands on: a piece of the old building, torn out of the ground. Rough stones hang in three rings, light burning in the joints."""
    R = random.Random(seed); lathe([(.10, -drop*.80), (.55, -drop*.62), (1.05, -drop*.34), (r*.78, -.16), (r*.80, -.02)], 14, (*c, z), "sandm", name="burning heart", smooth=40)
    for n, rr, hh, w, d, a0, up in ((8, r*.80, .64, 1.18, .86, 22.5, 0), (6, r*.50, 1.02, .92, .80, 8, .06), (3, r*.20, 1.42, .74, .66, 40, .10)):
        for i in range(n):
            a = a0 + 360*i/n + R.uniform(-5, 5); h = hh*R.uniform(.82, 1.14)*drop/1.45; p = pc(c, a, rr*R.uniform(.96, 1.03), z - h - up); fit(w*R.uniform(.88, 1.06), d*R.uniform(.9, 1.08), h, tuple(p), seed*90 + i + n*17, "mega", "hanging stone", a + 90 + R.uniform(-8, 8), chips=3, worn=.16, wear=.045, rough=.028, taper=R.uniform(1.18, 1.40), rx=R.uniform(-5, 9), ry=R.uniform(-5, 5))
# ── trade and rest ──
def palm5(p, h=2.2, lean=(.3, .1), seed=0, s=1.0, fronds=11):
    """Date palm: ringed trunk, arching fronds of thin leaflets."""
    R = random.Random(seed); P = [V(p), V(p) + V((lean[0]*.20, lean[1]*.20, h*.40)), V(p) + V((lean[0]*.62, lean[1]*.62, h*.78)), V(p) + V((lean[0], lean[1], h))]; q = [spline(P, i/12) for i in range(13)]; grain(tube(q, [(.115 - .045*i/12)*s*(1.14 if i % 2 else .95) for i in range(13)], "palmw", 7, "palm trunk", smooth=20), (0, 0, 1)); t = q[-1]; lathe([(.07*s, -.10*s), (.13*s, 0), (.06*s, .12*s)], 7, tuple(t), "palmw", name="palm heart", smooth=0)
    for i in range(fronds):
        a = 360*i/fronds + R.uniform(-12, 12); L = s*R.uniform(.82, 1.08); hi = R.uniform(.18, .46); dr = R.uniform(.25, .62); d = V((C(a), Sn(a), 0)); sd = V((-Sn(a), C(a), 0)); C_ = [t, t + d*L*.36 + V((0, 0, hi*s)), t + d*L*.78 + V((0, 0, hi*s*.75 - dr*s*.25)), t + d*L*1.04 + V((0, 0, hi*s*.2 - dr*s))]; k = 11; v, f = [], []
        for j in range(k):
            x = .10 + .88*j/(k-1); b = spline(C_, x); e = (spline(C_, min(1, x+.04)) - spline(C_, x-.04)).normalized(); l = s*.30*math.sin(math.pi*min(.97, .16 + .80*x))**.8; w = s*.030
            for g in (-1, 1): m_ = len(v); o = (sd*g*.86 + e*.52 - V((0, 0, .26 + .35*x))).normalized(); v += [b - e*w, b + e*w, b + o*l]; f.append((m_, m_+1, m_+2))
        obj("palm frond", v, f, "leafm" if i % 3 else "leafd", 0); tube([spline(C_, j/6) for j in range(7)], [.016*s*(1-.7*j/6) for j in range(7)], "leafd", 3, "frond rib", cap=False, smooth=0)
    [lathe([(0, 0), (.035*s, -.03*s), (.045*s, -.10*s), (0, -.17*s)], 6, tuple(t + V((.10*s*C(a), .10*s*Sn(a), -.05*s))), "rust", name="dates", smooth=40) for a in (30, 150, 270)]
def jar5(p, h=.5, m="clayjar"): lathe([(.24*h, 0), (.42*h, .22*h), (.46*h, .46*h), (.34*h, .70*h), (.17*h, .82*h), (.17*h, .90*h), (.24*h, .97*h), (.21*h, h), (.13*h, .94*h)], 9, p, m, name="jar", smooth=45); torus((p[0], p[1], p[2]+.60*h), .425*h, .012, None, "rteal" if m != "rteal" else "rgilt", 9, 3, name="jar band")
def sack5(p, s=1.0, rz=0): lathe([(.13*s, 0), (.19*s, .06*s), (.20*s, .18*s), (.14*s, .29*s), (.05*s, .33*s), (.08*s, .39*s)], 9, p, "sack", name="sack", smooth=50, sx=1.1, rz=rz)
def crate5(p, s=.36, rz=0):
    box(s, s, s*.86, p, "fplank", 0, "crate", rz=rz); T = at(p, rz=rz); [bar(T @ V((x*s/2, y*s/2, 0)), T @ V((x*s/2, y*s/2, s*.88)), .045, None, "cedar", "crate edge") for x in (-1, 1) for y in (-1, 1)]; [bar(T @ V((-s/2, y*s*.51, z)), T @ V((s/2, y*s*.51, z)), .045, .02, "cedar", "crate edge", (0, 1, 0)) for y in (-1, 1) for z in (.03, s*.83)]
def roll5(a, b, r=.085, m="rug1"):
    a, b = V(a), V(b); d = (b-a).normalized(); T = frame(a, side_of(d), d); L = (b-a).length; n = 12; v = [T @ V((r*C(360*i/n), r*Sn(360*i/n), z)) for z in (0, L) for i in range(n+1)]; uvobj("rolled carpet", v, [(i, i+1, n+2+i, n+1+i) for i in range(n)], [(j*1.0, i/n*.5) for j in (0, 1) for i in range(n+1)], m, None, 60); [lathe([(r, 0), (r*.60, .012), (r*.55, 0), (r*.2, .012), (0, 0)], n, m="creamsilk", T=T @ (at((0, 0, L)) if g else at((0, 0, 0), rx=180)), name="carpet end", smooth=0) for g in (0, 1)]; [torus(None, r*1.03, .012, T @ at((0, 0, L*q)), "rope", 12, 4, name="carpet cord") for q in (.25, .75)]
def cushion5(p, s=.20, m="purpsilk", rz=0): lathe([(0, 0), (s*.80, .01), (s, .055), (s*.80, .10), (0, .125)], 10, p, m, name="cushion", smooth=50)
def pot5(p, s=1.0, seed=0, m="rteal"):
    """Glazed pot with a leafy bush."""
    lathe([(.11*s, 0), (.18*s, .10*s), (.20*s, .24*s), (.23*s, .27*s), (.23*s, .31*s), (.18*s, .31*s), (.16*s, .26*s)], 10, p, m, name="glazed pot", smooth=0); R = random.Random(seed); v, f = [], []; o = V(p) + V((0, 0, .27*s))
    for i in range(26): a = R.uniform(0, 360); e = R.uniform(18, 86); d = V((C(a)*C(e), Sn(a)*C(e), Sn(e))); l = s*R.uniform(.26, .44); q = side_of(d)*s*R.uniform(.035, .055); b = len(v); m_ = o + d*l*.55; v += [o + d*.04, m_ + q, o + d*l - V((0, 0, .05*s)), m_ - q]; f.append((b, b+1, b+2, b+3))
    obj("bush leaf", v, f, "leafm", 0)
