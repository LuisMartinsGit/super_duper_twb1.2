"""Blood-forge kit for Feraldis, in the materials of the game's own Feraldis buildings: black stone, dark timber, sharpened stakes, red-brown shingles, black iron.
Fine parts only: nothing is thicker than the job asks. Wheels and bellows do the work; blood drives them. Metres, z up, front faces -Y."""
from kit5 import *
from fort import flame, fire, on_stone
GREY.update(pplank=.30, fwheel=.10, dstone=.07, dbrick=.07, dtrim=.09, dquoin=.06, ftimber=.05, fplank=.08, fpale=.20, shingle=.04, firon=.03, fsteel=.08, rust=.06, bronze=.09, bone=.50, hornm=.05, hornt=.26, hidem=.10, hided=.04, rope=.15, pshield=.30, pwar=.30, pshing=.30, bloodm=.10, coalm=.10, rune=.40, slit=.40, hotiron=.50, fdark=.01)
RW = random.Random(101)
def grain(o, d): o["uvd"] = [*V(d).normalized(), RW.uniform(0, 4), RW.uniform(0, 4), RW.uniform(0, 4)]; return o
def beam(a, b, w=.16, h=None, m="ftimber", name="timber", up=(0, 0, 1)): return grain(bar(a, b, w, h, m, name, up), V(b)-V(a))
def pole(a, b, r0, r1=None, n=7, m="ftimber", name="round timber", cap=True): return grain(tube([a, b], [r0, r0 if r1 is None else r1], m, n, name, cap=cap, smooth=50), V(b)-V(a))
def side_of(d): d = V(d).normalized(); s = V((-d.y, d.x, 0)) if abs(d.z) < .95 else V((1, 0, 0)); return s.normalized()
def stake(p, d, L, r, seed=0, m="ftimber", tip="fpale", n=6, sharp=3.2):
    """Sharpened log: dark weathered shaft, pale fresh cut at the point."""
    R = random.Random(seed); p, d = V(p), V(d).normalized(); s = side_of(d); q = d.cross(s); a0 = R.uniform(0, 6.28); t = r*sharp*R.uniform(.8, 1.25); e = p + d*(L-t); f = lambda o, k, w: o + (s*math.cos(a0 + 6.2832*k/n) + q*math.sin(a0 + 6.2832*k/n))*w
    grain(obj("stake", [f(p, k, r*1.05) for k in range(n)] + [f(e, k, r) for k in range(n)], [(k, (k+1) % n, n+(k+1) % n, n+k) for k in range(n)], m, 50), d); ap = e + d*t + s*r*R.uniform(-.25, .25) + q*r*R.uniform(-.25, .25); grain(obj("stake point", [f(e, k, r) for k in range(n)] + [ap], [(k, (k+1) % n, n) for k in range(n)], tip, 0), d)
def stake_row(a, b, z, n, h=(.75, 1.10), r=(.062, .082), lean=8, seed=0, skip=(), m="ftimber"):
    """Palisade along a->b (outside on the right), every log its own height, all leaning out."""
    R = random.Random(seed*13 + 5); A, B = V((*a, z)), V((*b, z)); d = (B-A); L = d.length; d /= L; o = V((d.y, -d.x, 0)); k = math.tan(D(lean))
    for i in range(n):
        hh, rr, ln, jt = R.uniform(*h), R.uniform(*r), k*R.uniform(.7, 1.3), R.uniform(-.012, .012)
        if i not in skip: stake(A + d*(L*(i+.5)/n + jt), o*ln + V((0, 0, 1)) + d*R.uniform(-.03, .03), hh, rr, seed*97 + i, m)
def uvobj(name, verts, faces, uv, m, T=None, smooth=40, solid=0.0):
    """Mesh with its own texture places, one (u, v) per corner point, in repeats of the texture."""
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces]); l = me.uv_layers.new(name="uv")
    for p in me.polygons:
        p.use_smooth = bool(smooth)
        for li, vi in zip(p.loop_indices, p.vertices): l.data[li].uv = uv[vi]
    me.materials.append(mat(m)); o = bpy.data.objects.new(name, me); (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects.link(o); o.matrix_world = ctx["T"] @ (T or Matrix()); o["mat"] = m; o["uvx"] = 1
    if smooth: me.set_sharp_from_angle(angle=D(smooth))
    if solid: s = o.modifiers.new("t", "SOLIDIFY"); s.thickness = solid; s.offset = 0
    return o
def disc(T, r, m, name, n=20, z=0.0, k=1.0, rings=(1.0, .55), dome=0.0):
    """Flat or slightly domed round face, texture laid on it square."""
    v, uv, f = [], [], []
    for j, q in enumerate(rings):
        for i in range(n): a = 6.2832*i/n; x, y = q*r*math.cos(a), q*r*math.sin(a); v.append((x, y, z + dome*(1-q*q))); uv.append((.5 + x*k, .5 - y*k))
    v.append((0, 0, z+dome)); uv.append((.5, .5)); K = len(rings)
    for j in range(K-1): f += [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i) for i in range(n)]
    f += [((K-1)*n+i, (K-1)*n+(i+1) % n, K*n) for i in range(n)]; return uvobj(name, v, f, uv, m, T, 60)
def shield(p, rz=0, r=.28, tilt=0, roll=0):
    """Round war shield in the player's colour: painted boards, iron rim and boss. Faces local -Y; tilt leans its top outwards."""
    T = at(p, rz=rz, rx=90-tilt) @ Matrix.Rotation(D(roll), 4, "Z"); disc(T, r*.97, "pshield", "war shield", 16, .034, .5/r, (1.0, .5), .038); lathe([(r*.95, 0), (r, .004), (r, .038), (r*.935, .048)], 16, m="firon", T=T, name="shield rim", smooth=0); lathe([(r*.27, .055), (r*.24, .095), (r*.12, .125), (0, .13)], 8, m="fsteel", T=T, name="shield boss", smooth=30)
def wcloth(o, side, down, w, h, seed=0, m="pwar", name="war cloth", bar_=True, wave=.045):
    """Heavy war cloth on an iron bar, torn along the foot. o = middle of the top edge."""
    R = random.Random(seed*5 + 1); s, dn = V(side).normalized(), V(down).normalized(); nr = s.cross(dn).normalized(); o = V(o); nu, nv = 9, 9; tear = [R.uniform(0, .10) + (.13 if i % 3 == 1 else 0) for i in range(nu+1)]; ph = R.uniform(0, 6); v, uv = [], []
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; t = tear[i]*b**5; v.append(o + s*(a-.5)*w*(1-.03*b) + dn*(b*h - t*h*.55) + nr*(wave*math.sin(6.0*a + ph + 2.4*b)*min(1, 1.8*b))); uv.append((a, b - t*.55))
    ob = uvobj(name, v, [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)], uv, m, None, 60, .018)
    if bar_: pole(o - s*(w/2+.07) + V((0, 0, .015)), o + s*(w/2+.07) + V((0, 0, .015)), .026, None, 6, "firon", "cloth bar"); [spike5(o + s*q*(w/2+.06) + V((0, 0, .015)), s*q, .13, .034) for q in (-1, 1)]
    return ob
def standard(p, h, side, w=.62, l=1.70):
    """Tall war standard: pole, crossbar and one long cloth on the clan's colour; side = +1 or -1, which way the cloth hangs as the match camera sees it."""
    x, y, z = p; s = V((C(-45), Sn(-45), 0))*side; top = V((x, y, z+h)); pole(p, top, .048, .036, 7); spike5(top - V((0, 0, .02)), (0, 0, 1), .30, .055, "fsteel", 4, "standard point"); c = top - V((0, 0, .16)); pole(c - s*.12, c + s*(w+.10), .026, None, 6); wcloth(c + s*(w/2+.035) - V((0, 0, .02)), s, (0, 0, -1), w, l, int(x*3 + y*5) % 9, bar_=False)
def spike5(p, d, L, r, m="firon", n=4, name="iron spike"):
    p, d = V(p), V(d).normalized(); s = side_of(d); q = d.cross(s); return obj(name, [p + (s*math.cos(6.2832*k/n) + q*math.sin(6.2832*k/n))*r for k in range(n)] + [p + d*L], [(k, (k+1) % n, n) for k in range(n)], m, 0)
def bolt(p, d, r=.030, m="fsteel"): lathe([(r, 0), (r*.8, r*.7), (0, r*.9)], 6, m=m, T=frame(p, side_of(d), d), name="bolt", smooth=0)
def strap(a, b, d, w=.10, t=.025, bolts=2, m="firon", name="iron strap"):
    """Flat iron strap from a to b on a surface that looks along d."""
    a, b, d = V(a), V(b), V(d).normalized(); bar(a + d*t*.3, b + d*t*.3, w, t, m, name, d); [bolt(a.lerp(b, (i+.5)/bolts) + d*t*.75, d, w*.24) for i in range(bolts)]
def links(a, b, s=.13, w=.022, m="firon", name="chain link"):
    """Hanging chain of flat links, turned by turns."""
    a, b = V(a), V(b); L = (b-a).length; d = (b-a)/L; n = max(2, round(L/(s*.74))); u = side_of(d); q = d.cross(u)
    for i in range(n):
        p = a + d*(L*(i+.5)/n); e, f_ = (u, q) if i % 2 else (q, u); h = s*.5; k = s*.27; ring = [(0, h), (k, h*.55), (k, -h*.55), (0, -h), (-k, -h*.55), (-k, h*.55)]; v = [p + d*y*g + e*x*g + f_*z for z in (-w*.5, w*.5) for g in (1.0, .60) for x, y in ring]; N = 6
        obj(name, v, [(j, (j+1) % N, N+(j+1) % N, N+j) for j in range(N)] + [(2*N+(j+1) % N, 2*N+j, 3*N+j, 3*N+(j+1) % N) for j in range(N)] + [((j+1) % N, j, 2*N+j, 2*N+(j+1) % N) for j in range(N)], m, 0)
def ribbon(P, side, W, m="bloodm", name="falling blood", seg=12, bulge=.30, stretch=.38, seed=0, rag=.12, uw=None):
    """Sheet of running blood along the points P; its edges are uneven. The texture runs with the flow."""
    R = random.Random(seed*3 + 2); s = V(side).normalized(); q = [spline(P, i/seg) for i in range(seg+1)]; L = [0.0]; [L.append(L[-1] + (b-a).length) for a, b in zip(q, q[1:])]; K = 4; v, uv = [], []; ph = R.uniform(0, 6); M_ = 1.7
    for i, p in enumerate(q):
        t = i/seg; w = lerpw(W, t); d = (q[min(i+1, seg)] - q[max(i-1, 0)]).normalized(); n = d.cross(s).normalized(); n = n if n.z > -.3 else -n
        for k in range(K+1): x = 2*k/K-1; e = 1 + rag*math.sin(4.7*i*.9 + ph + (0 if x < 0 else 2.1))*abs(x); v.append(p + s*x*w/2*e + n*w*bulge*(1-x*x)*.5); uv.append((((uw or .5) + x*w*.5/M_)*1.6, L[i]/M_*stretch))
    return uvobj(name, v, [(i*(K+1)+k, i*(K+1)+k+1, (i+1)*(K+1)+k+1, (i+1)*(K+1)+k) for i in range(seg) for k in range(K)], uv, m, None, 80)
def chute(P, w=.34, h=.20, seg=9, legs=(), nm="chute", fill=.62):
    """Plank trough bound with iron, blood running in it."""
    q = [spline(P, i/seg) for i in range(seg+1)] if len(P) > 2 else [V(P[0]).lerp(V(P[1]), i/seg) for i in range(seg+1)]; F_ = []
    for i, p in enumerate(q): d = (q[min(i+1, seg)] - q[max(i-1, 0)]).normalized(); s = V((-d.y, d.x, 0)).normalized(); F_.append((p, d, s, s.cross(d) if s.cross(d).z > 0 else -s.cross(d)))
    for nme, x0, x1, z0, z1 in (("trough floor", -w/2, w/2, -.035, 0), ("trough side", -w/2-.035, -w/2, -.05, h), ("trough side", w/2, w/2+.035, -.05, h)):
        v = [p + s*x + n*z for p, d, s, n in F_ for x, z in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))]; f = [(i*4+k, i*4+(k+1) % 4, (i+1)*4+(k+1) % 4, (i+1)*4+k) for i in range(seg) for k in range(4)] + [(3, 2, 1, 0), (seg*4, seg*4+1, seg*4+2, seg*4+3)]; grain(obj(nme, v, f, "ftimber", 0), F_[0][1])
    L = sum((b-a).length for a, b in zip(q, q[1:])); n_ = max(2, round(L/.55))
    for i in range(n_+1):
        t = min(.985, max(.015, i/n_)); x = t*seg; j = min(seg-1, int(x)); u = x-j; p = F_[j][0].lerp(F_[j+1][0], u); d, s, n = F_[j][1:]; [bar(p + s*g*(w/2+.045) - n*.06 - d*.03, p + s*g*(w/2+.045) - n*.06 + d*.03, .02, h*2+.20, "firon", "trough band", n) for g in (-1, 1)]; bar(p - n*.05 - s*(w/2+.05), p - n*.05 + s*(w/2+.05), .07, .025, "firon", "trough band", n)
    v, uv, l = [], [], 0.0
    for i, (p, d, s, n) in enumerate(F_):
        l += (F_[i][0]-F_[i-1][0]).length if i else 0
        for x in (-w/2, 0, w/2): v.append(p + s*x + n*(h*fill + (.012 if x == 0 else 0))); uv.append((x/1.7*1.5 + .3, l/1.7*.45))
    uvobj("chute blood", v, [(i*3+k, i*3+k+1, i*3+k+4, i*3+k+3) for i in range(seg) for k in (0, 1)], uv, "bloodm", None, 80); return F_
def cresset(p, s=1.0, W=20, seed=0, n=4):
    """Iron fire basket on three legs, coals and a real fire in it."""
    x, y, z = p; zr = z + .50*s; [bar(pc(p, a, .30*s, z), pc(p, a+8, .12*s, zr-.06*s), .035*s, None, "firon", "basket leg", (C(a), Sn(a), 0)) for a in (20, 140, 260)]
    for i in range(9): a = i*40; [bar(pc(p, a, r0*s, zr + z0*s), pc(p, a, r1*s, zr + z1*s), .026*s, None, "firon", "basket bar", (C(a), Sn(a), 0)) for r0, z0, r1, z1 in ((.12, -.08, .27, .06), (.27, .06, .34, .34))]; spike5(pc(p, a, .34*s, zr + .33*s), (C(a)*.25, Sn(a)*.25, 1), .13*s, .022*s)
    [annulus(None, r*s, r*s-.022*s, .036*s, at((x, y, zr + zz*s)), "firon", n=9, name="basket hoop", bevel=0) for r, zz in ((.290, .08), (.350, .26))]; lathe([(.28*s, .06*s), (.27*s, .17*s), (.15*s, .27*s), (0, .30*s)], 9, (x, y, zr), "coalm", name="basket coals", smooth=0); fire((x, y, zr + .20*s), .92*s, n, seed, .17, W)
def bones(p, rz=0, s=1.0, m="bone"):
    """What is left of a prisoner: skull, ribs, spine and long bones, slumped. p = under the pelvis."""
    q = lambda x, y, z: ctx_p(p, rz, (x*s, y*s, z*s)); hull([q(x, y, z) for x, y, z in ((-.075, -.06, .60), (.075, -.06, .60), (-.09, .07, .64), (.09, .07, .64), (-.07, -.07, .70), (.07, -.07, .70), (-.06, .08, .74), (.06, .08, .74), (0, 0, .78))], m, "skull", bevel=0, wear=0); hull([q(x, y, z) for x, y, z in ((-.045, -.085, .53), (.045, -.085, .53), (-.05, -.02, .60), (.05, -.02, .60), (-.045, -.09, .60), (.045, -.09, .60))], m, "jaw", bevel=0, wear=0); [box(.040*s, .02*s, .040*s, q(g*.036, -.074, .635), "fdark", 0, "eye socket", rz=rz) for g in (-1, 1)]
    tube([q(0, .05, .08), q(0, .08, .30), q(0, .03, .56)], .022*s, m, 4, "spine", smooth=0)
    for z, r in ((.24, .085), (.31, .105), (.38, .110), (.45, .09)): tube([q(r*C(a), r*Sn(a)*.8 - .005, z - .02*Sn(a)) for a in (80, 20, -40, -80, -140, -200, -260)], .011*s, m, 3, "rib", cap=False, smooth=0)
    hull([q(x, y, z) for x, y, z in ((-.10, .02, .06), (.10, .02, .06), (-.07, .08, .13), (.07, .08, .13), (0, -.03, .05), (0, .06, .02))], m, "pelvis", bevel=0, wear=0)
    for g in (-1, 1): tube([q(g*.07, 0, .07), q(g*.13, -.17, .16), q(g*.10, -.10, -.14)], .017*s, m, 4, "leg bone", smooth=0); tube([q(g*.11, .03, .47), q(g*.16, -.02, .28), q(g*.10, -.14, .18)], .013*s, m, 4, "arm bone", smooth=0)
def cage(p, h=.86, r=.215, hang=.30, seed=0):
    """Gibbet cage with its prisoner's bones. p = where its chain is fixed."""
    z = p[2]-hang; links(p, (p[0], p[1], z), .10, .018); zt, zb = z-.02, z-.02-h; lathe([(.03, .05), (.07, .02), (r*.98, -.11), (r*1.02, -.13), (r*1.02, -.165)], 8, (p[0], p[1], zt), "firon", name="cage cap", smooth=0)
    for i in range(8): a = i*45 + 10; tube([pc(p, a, r, zt-.14), pc(p, a, r*1.10, zt-.14-(h-.14)*.45), pc(p, a, r*.90, zb)], .011, "firon", 3, "cage bar", cap=False, smooth=0)
    [annulus(None, r*q+.006, r*q-.012, .026, at((p[0], p[1], zt-.14-(h-.14)*t)), "firon", n=8, name="cage hoop", bevel=0) for q, t in ((1.09, .30), (1.07, .66))]; lathe([(r*.60, -.05), (r*.96, 0), (r*.96, .025), (0, .025)], 8, (p[0], p[1], zb), "firon", name="cage floor", smooth=0); bones((p[0], p[1], zb+.05), -40 + 25*(seed % 3), .80)
def breaking_wheel(p, h, r=.46, face=-45, tilt=52, seed=0):
    """Wheel raised on a pole for the birds, ropes and bones still on it. It leans towards `face`."""
    top = V((p[0], p[1], p[2]+h)); pole(p, top, .055, .040, 6); T = Matrix.Translation(top) @ Matrix.Rotation(D(face+90), 4, "Z") @ Matrix.Rotation(D(tilt), 4, "X"); annulus(None, r, r-.075, .07, T, "fwheel", n=18, name="wagon wheel", bevel=0); annulus(None, r+.012, r-.010, .05, T, "firon", n=18, name="wheel tyre", bevel=0); lathe([(.085, -.08), (.085, .08), (.05, .12)], 8, m="fwheel", T=T, name="wheel hub", smooth=0)
    [beam(T @ V((.07*C(a), .07*Sn(a), 0)), T @ V(((r-.05)*C(a), (r-.05)*Sn(a), 0)), .042, .042, "fwheel", "wheel spoke", up=T.to_3x3() @ V((0, 0, 1))) for a in range(0, 360, 45)]; M_ = ctx["T"]; ctx["T"] = M_ @ T @ at((0, .10, .05), rx=-90, rz=0); bones((0, 0, 0), 0, .74); ctx["T"] = M_
def skull(p, rz=0, s=1.0, tilt=-8):
    M_ = ctx["T"]; ctx["T"] = M_ @ at(p, rz=rz, rx=tilt); hull([(x*s, y*s, z*s) for x, y, z in ((-.075, -.07, .06), (.075, -.07, .06), (-.095, .06, .07), (.095, .06, .07), (-.075, -.085, .16), (.075, -.085, .16), (-.07, .10, .17), (.07, .10, .17), (-.03, 0, .225), (.03, 0, .225))], "bone", "skull", bevel=0, wear=0); hull([(x*s, y*s, z*s) for x, y, z in ((-.045, -.095, -.03), (.045, -.095, -.03), (-.05, -.02, .06), (.05, -.02, .06), (-.05, -.10, .05), (.05, -.10, .05))], "bone", "jaw", bevel=0, wear=0); [box(.046*s, .03*s, .046*s, (g*.040*s, -.080*s, .085*s), "fdark", 0, "eye socket") for g in (-1, 1)]; box(.02*s, .02*s, .03*s, (0, -.092*s, .055*s), "fdark", 0, "nose"); ctx["T"] = M_
def fiend_skull(p, rz=0, s=1.0, tilt=0):
    """Skull of some horned thing, hung over the gate: long snout, lit eyes, two swept horns. Looks along local -Y."""
    M_ = ctx["T"]; ctx["T"] = M_ @ at(p, rz=rz, rx=tilt); q = lambda L: [(x*s, y*s, z*s) for x, y, z in L]; sy = lambda L: [(g*x, y, z) for x, y, z in L for g in (-1, 1)]
    hull(q(sy([(.20, .05, .10), (.25, .02, .30), (.17, .04, .44), (.12, -.10, .46), (.21, -.12, .33), (.17, -.13, .16)])), "bone", "fiend skull", bevel=0, wear=0); hull(q(sy([(.13, -.06, .34), (.10, -.20, .10), (.075, -.24, -.10), (.055, -.20, -.22), (.115, -.05, -.02), (.05, -.05, -.20)])), "bone", "snout", bevel=0, wear=0); [hull(q([(g*x, y, z) for x, y, z in ((.10, -.16, .33), (.25, -.13, .39), (.25, -.05, .43), (.10, -.10, .40), (.12, -.08, .30), (.24, -.05, .34))]), "bone", "brow", bevel=0, wear=0) for g in (-1, 1)]
    [box(.085*s, .05*s, .060*s, (g*.150*s, -.150*s, .225*s), "slit", 0, "fiend eye", ry=g*-14) for g in (-1, 1)]; [box(.028*s, .04*s, .07*s, (g*.030*s, -.245*s, -.075*s), "fdark", 0, "nostril") for g in (-1, 1)]; [spike5((g*x*s, y*s, z*s), (0, -.15, -1), .10*s, .020*s, "bone", 4, "tooth") for g in (-1, 1) for x, y, z in ((.045, -.215, -.19), (.075, -.20, -.12), (.09, -.17, -.05))]
    for g in (-1, 1):
        P = [(g*.20, .02, .34), (g*.42, .02, .40), (g*.64, -.02, .56), (g*.74, -.04, .82), (g*.66, -.08, 1.06)]; W = q([spline(P, i/12) for i in range(13)]); r = [s*(.085*(1-i/12)**.8 + .004)*(1.07 if i % 2 else .95) for i in range(13)]; grain(tube(W[:10], r[:10], "hornm", 6, "skull horn", smooth=0), (1, 0, 0)); grain(tube(W[9:], r[9:], "hornt", 6, "skull horn tip", smooth=0), (0, 0, 1))
    ctx["T"] = M_
DRAGON = [(-.13, -.05), (-.15, .22), (-.10, .46), (-.03, .62), (-.12, .78), (-.27, .86), (-.10, .90), (.04, .82), (.13, .88), (.30, .87), (.44, .77), (.60, .72), (.70, .64), (.66, .57), (.50, .60), (.36, .58), (.27, .53), (.38, .47), (.54, .47), (.62, .42), (.50, .36), (.30, .38), (.17, .32), (.12, .14), (.13, -.05)]
def dragon(p, d, s=1.0, t=.13, lift=0):
    """Carved prow head at the end of a ridge: open jaws, swept crest, one ember eye each side. d = where it looks."""
    d = V((d[0], d[1], 0)).normalized(); T = frame(p, d, V((0, 0, 1))) @ Matrix.Rotation(D(-lift), 4, "Y"); n = len(DRAGON); v = [(x*s, y*t*s/2*g, z*s) for g, y in ((-1, 1), (1, 1)) for x, z in DRAGON]; v = [(x, y*(1 - .30*max(0, min(1, x/(.7*s)))), z) for x, y, z in v]; grain(obj("dragon head", v, [tuple(range(n)), tuple(reversed(range(n, 2*n)))] + [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], "ftimber", 0, .014, T=T), (0, 0, 1))
    for g in (-1, 1): box(.055*s, .03*s, .045*s, tuple(T @ V((.24*s, g*t*s*.46, .74*s))), "slit", 0, "dragon eye", rz=math.degrees(math.atan2(d.y, d.x))); [spike5(T @ V((x*s, g*t*s*.26, .585*s)), (0, 0, -1), .07*s, .016*s, "bone", 3, "dragon tooth") for x in (.42, .52, .61)]
def tally(p, x, z, L, seed=0, w=.036, tick=.17, old=True):
    """The count of the dead, cut into the stone and full of blood: one long groove with slanting strokes on both sides, in groups. p = its top end; it runs L along -z on a face spanned by x and z. Every stroke lies on the real surface."""
    R = random.Random(seed*7 + 2); x, z = V(x).normalized(), V(z).normalized(); n = x.cross(z); p = V(p); S_ = (lambda q: on_stone(q, n) + n*.004) if old else (lambda q: q); m = max(2, round(L/.22)); pts = [S_(p - z*L*i/m + x*R.uniform(-.012, .012)) for i in range(m+1)]; [bar(a, b, w, .014, "rune", "blood mark", n) for a, b in zip(pts, pts[1:])]; u, g = .10, R.choice((-1, 1))
    while u < L-.10:
        for i in range(R.choice((2, 3, 3, 4, 5))):
            if u > L-.06: break
            o = p - z*u; bar(S_(o), S_(o + x*g*tick*R.uniform(.82, 1.12) + z*tick*.42), w*R.uniform(.70, .90), .014, "rune", "blood mark", n); u += w*2.2
        u += .11; g = -g
def slit5(p, rz, w=.10, h=.50, m="slit"):
    """Firing slit with red light behind it, in an iron frame."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); box(w, .02, h, q(0, -.002, 0), m, 0, "lit slit", rz=rz); [box(.05, .12, h+.08, q(g*(w/2+.022), -.055, -.04), "firon", 0, "slit frame", rz=rz) for g in (-1, 1)]; [box(w+.15, .13, .055, q(0, -.056, z), "firon", 0, "slit frame", rz=rz) for z in (-.05, h)]
def quoins(c, h0, b, z0, z1, seed=0, corners=(0, 1, 2, 3), size=.52, m="dquoin", zb=None):
    """Rough blocks up the corners of a battered mass: half width h0 at z = zb, leaning in b per metre."""
    R = random.Random(seed*19 + 7); zb = z0 if zb is None else zb
    for k in corners:
        sx, sy = CORN[k]; z = z0; j = k
        while z < z1-.12:
            h = min(size*R.uniform(.72, 1.05), z1-z); H = h0 - b*(z-zb) + .035; a, e = (size*1.35, size*.72) if j % 2 else (size*.72, size*1.35); a *= R.uniform(.88, 1.1); e *= R.uniform(.88, 1.1); fit(a, e, h-.012, (c[0] + sx*(H-a/2), c[1] + sy*(H-e/2), z), seed*100 + j*4 + k, m, "quoin", 0, chips=1, worn=.07, wear=0, rough=.012, taper=1 - 2*b*h/a*.5); z += h; j += 1
def knobs(c, h0, b, z0, z1, seed, faces, n=7, m="dquoin", zb=None, size=(.26, .50)):
    """A few stones that stand proud of a flat wall, so that it reads as rough."""
    R = random.Random(seed*23 + 1); zb = z0 if zb is None else zb
    for dx, dy in faces:
        for i in range(n): z = z0 + (z1-z0)*(i + R.uniform(.1, .9))/n; H = h0 - b*(z-zb); u = R.uniform(-.72, .72)*H; w, h = R.uniform(*size), R.uniform(.16, .28); t = .12; box(*((w, t) if dx == 0 else (t, w)), h, (c[0] + (dx*(H-t/2+.040) if dx else u), c[1] + (dy*(H-t/2+.040) if dy else u), z), m, .012, "proud stone", rz=R.uniform(-1.5, 1.5))
def shroof(a, b, up, z0, z1, m="shingle", band=.26, step=.17, seed=0, over=.10, ends=True, pband_=True):
    """One flat side of a shingled roof. a->b is its eave (outside on the right), up = horizontal run to the ridge. The lowest rows are painted in the player's colour; loose shingles break the eave."""
    R = random.Random(seed*11 + 2); A, B = V((*a, z0)), V((*b, z0)); d = (B-A); L = d.length; d /= L; n = V((d.y, -d.x, 0)); U = -n*up + V((0, 0, z1-z0)); q = lambda x, t: A + d*x + U*t; nr = d.cross(U).normalized(); nr = nr if nr.z > 0 else -nr
    if pband_: k0, k1 = .16, .16 + band; [obj("shingle roof", [q(0, t0), q(L, t0), q(L, t1), q(0, t1)], [(0, 1, 2, 3)], mm, 0, solid=.055) for t0, t1, mm in ((0, k0, m), (k0, k1, "pshing"), (k1, 1, m))]
    else: obj("shingle roof", [q(0, 0), q(L, 0), q(L, 1), q(0, 1)], [(0, 1, 2, 3)], m, 0, solid=.055)
    if ends:
        k = max(2, round(L/step)); Ul = U.normalized()
        for i in range(k): x = L*(i+.5)/k; w = L/k*R.uniform(.80, .96); o = R.uniform(.02, over); T = frame(q(x, 0) + Ul*(.09-o) + nr*(.012 + R.uniform(0, .012)), d, nr) @ Matrix.Rotation(D(R.uniform(-4, 4)), 4, "Z"); obj("loose shingle", [(x_*w/2, y_, z_) for z_ in (0, .022) for x_, y_ in ((-1, -.11), (1, -.11), (1, .13), (-1, .13))], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (3, 0, 4, 7)], m, 0, T=T)
    return q
def barge(a, b, w=.14, t=.05, ext=.28, m="ftimber"): a, b = V(a), V(b); d = (b-a).normalized(); beam(a - d*.10, b + d*ext, t, w, m, "bargeboard")
