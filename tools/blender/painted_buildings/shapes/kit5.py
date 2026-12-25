"""Tinkerer's kit for Alanthor, in the materials of the game's own Alanthor buildings: black tile, gold edges, red lacquer, cream walls, blue bands.
The gold eaves are toothed racks, the red posts are pistons, roofs open onto clockwork. Metres, z up, front faces -Y."""
from fort import *
from ruin_f import G1
GREY.update(tile=.05, tilep=.05, gold=.42, copper=.16, black=.02, red=.09, redd=.05, cream=.62, wstone=.16, ashlar=.36, stone2=.34, plank=.045, timber=.035, bplate=.04, player=.30, pcloth=.30, glass=.10, lens=.80, warm=.80, dkiron=.03)
C0 = (0, .45)                                                     # middle of the keep
def frame(o, x, z):
    """Matrix with local X along x, local Z along z (made square), at o."""
    z = V(z).normalized(); x = (V(x) - z*V(x).dot(z)).normalized(); y = z.cross(x); return Matrix.Translation(V(o)) @ Matrix([[x.x, y.x, z.x], [x.y, y.y, z.y], [x.z, y.z, z.z]]).to_4x4()
def poly(P, m, name, thick=0.0, T=None): return obj(name, P, [tuple(range(len(P)))], m, 0, solid=thick, T=T)
def bar(a, b, w, h=None, m="gold", name="bar", up=(0, 0, 1)):
    """Square bar from a to b, w wide, h tall."""
    a, b = V(a), V(b); d = b-a; L = d.length; h = h or w; u = V(up) if abs(d.normalized().dot(V(up).normalized())) < .98 else V((1, 0, 0)); dn = d.normalized(); u = (u - dn*u.dot(dn)).normalized(); T = frame((a+b)/2, dn, u); return obj(name, [(x*L/2, y*w/2, z*h/2) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, 0, T=T)
def rack(a, b, drop=(0, 0, -1), h=.055, tooth=.045, pitch=.13, t=.045, m="gold", name="toothed eave"):
    """Straight gold edge with small square teeth hanging from it: the eave trim, read as a machine's rack."""
    a, b, dn = V(a), V(b), V(drop).normalized(); d = b-a; L = d.length; d /= L; n = max(2, round(L/pitch)); q = L/n; top, bot = [V((0, 0))], [V((0, -h))]; out = V((d.y, -d.x, 0)).normalized()
    P = [(0, 0), (0, h)]
    for i in range(n): P += [(q*(i+.22), h), (q*(i+.30), h+tooth), (q*(i+.70), h+tooth), (q*(i+.78), h)]
    P += [(L, h), (L, 0)]; k = len(P); v = [a + d*x + dn*z + out*s*t/2 for s in (-1, 1) for x, z in P]; f = []
    # front and back as strips, so no odd-shaped faces
    for s in (0, k):
        for i in range(n): j = 2+4*i; f.append((s+j, s+j+1, s+j+2, s+j+3))
        f.append((s, s+1, s+k-2, s+k-1))
    f += [(i, (i+1) % k, k+(i+1) % k, k+i) for i in range(k)]; return obj(name, v, f, m, 0)
def ribs_on(E0, E1, T0, T1, step, r=.020, name="tile rib", skip_ends=True):
    """Cover tiles running up a flat roof side: E0-E1 is the eave, T0-T1 the top edge."""
    E0, E1, T0, T1 = V(E0), V(E1), V(T0), V(T1); d = (E1-E0); L = d.length; d /= L; n = max(1, round(L/step)); t0, t1 = (T0-E0).dot(d), (T1-E0).dot(d); up = ((T0+T1)/2 - (E0+E1)/2); up -= d*up.dot(d); nrm = d.cross(up).normalized(); nrm = nrm if nrm.z > 0 else -nrm
    for i in range(1, n):
        x = L*i/n; k = 1 if t0 <= x <= t1 else (x/t0 if x < t0 else (L-x)/(L-t1)); a = E0 + d*x; b = a + up*k*.985
        if k > .10: bar(a + nrm*r*.5, b + nrm*r*.5, r*2, r*2.1, "tilep", name, nrm)
def tiled_hip(c, a, b, ra, rb, z0, z1, step=.30, trim=True, sides=(0, 1, 2, 3), caps=True, hip=.045, name="tile roof", pitch=.13):
    """Straight-sided hip roof: black tile, toothed gold eave, gold shoes on the hips. No upturned corners."""
    q = lambda x, y, z: V((c[0]+x, c[1]+y, z)); E = [q(-a, -b, z0), q(a, -b, z0), q(a, b, z0), q(-a, b, z0)]; R = [q(-ra, -rb, z1), q(ra, -rb, z1), q(ra, rb, z1), q(-ra, rb, z1)]
    for i in sides:
        j = (i+1) % 4; P = [E[i], E[j], R[j], R[i]]
        if (R[j]-R[i]).length < 1e-3: P = P[:3]
        poly(P, "tile", name, .05); ribs_on(E[i], E[j], R[i], R[j], step)
        if trim: o = (E[j]-E[i]).normalized(); n = V((o.y, -o.x, 0)); rack(E[i] + n*.025 + V((0, 0, .025)), E[j] + n*.025 + V((0, 0, .025)), pitch=pitch)
    for i in range(4):
        d = (R[i]-E[i]); u = d.normalized(); bar(E[i] + V((0, 0, .03)), R[i] + V((0, 0, .03)), hip*2, hip*2, "tilep", "hip")
        if caps: bar(E[i] - u*.03 + V((0, 0, .035)), E[i] + u*.13 + V((0, 0, .035)), hip*2.7, hip*2.7, "gold", "hip shoe")
    return E, R
def tiled_cone(c, r0, z0, r1, z1, n=24, mid=1, rim=True, pitch=.13, name="tile roof", a0=0.0, rib=.020, cut=()):
    """Ring roof of n flat tiled sides with a toothed gold rim."""
    P = lambda i, r, z: pc(c, a0 + i*360/n, r, z)
    for i in range(n):
        if i in cut: continue
        o = poly([P(i, r0, z0), P(i+1, r0, z0), P(i+1, r1, z1), P(i, r1, z1)] if r1 > .02 else [P(i, r0, z0), P(i+1, r0, z0), V((*c, z1))], "tile", name, .045); o["uvc"] = 1
        for j in range(mid): t = (j+1)/(mid+1); a, b, e, f_ = P(i, r0, z0), P(i+1, r0, z0), P(i, r1, z1), P(i+1, r1, z1); up = (b-a).cross(e-a).normalized(); up = up if up.z > 0 else -up; bar(a.lerp(b, t) + up*rib*.5, e.lerp(f_, t).lerp(a.lerp(b, t), .02) + up*rib*.5, rib*2, rib*2.1, "tilep", "tile rib", up)
    for i in range(n):
        if i in cut and (i-1) % n in cut: continue
        bar(P(i, r0, z0) + V((0, 0, .02)), P(i, r1, z1) + V((0, 0, .02)), rib*2.5, rib*2.8, "tilep", "hip rib")
    if rim: annulus(None, r0+.045, r0-.05, .055, at((*c, z0+.012)), "gold", teeth=round(2*math.pi*r0/pitch), depth=.045, name="toothed rim", bevel=0)
def iris_roof(c, r0, z0, r1, z1, n=12, lift=.24, a0=0.0, glow="aether", pitch=.13, ribs=2, name="iris roof"):
    """Round roof of overlapping tiled blades, like a shutter: each blade rises along its leading edge and the gap under it is a strip of lit glass."""
    P = lambda a, r, z: pc(c, a, r, z); st = 360/n
    for i in range(n):
        a, b = a0 + i*st, a0 + (i+1)*st; A, B, C_, D_ = P(a, r0, z0), P(b, r0, z0+lift), P(b, r1, z1+lift*.62), P(a, r1, z1); o = poly([A, B, C_, D_], "tile", name, .045); o["uvd"] = [*(B-A).normalized(), *((A+B)/2)]; nr = (B-A).cross(D_-A).normalized(); nr = nr if nr.z > 0 else -nr
        for j in range(ribs): t = (j+1)/(ribs+1); bar(A.lerp(B, t) + nr*.012, D_.lerp(C_, t) + nr*.012, .040, .042, "tilep", "tile rib", nr)
        d = (B-A).normalized(); rack(A + V((d.y, -d.x, 0))*.02 + V((0, 0, .02)), B + V((d.y, -d.x, 0))*.02 + V((0, 0, .02)), pitch=pitch); lo0, lo1 = P(b, r0-.02, z0), P(b, r1, z1); hi0, hi1 = P(b, r0-.02, z0+lift-.03), P(b, r1, z1+lift*.62-.03); poly([lo0, lo1, hi1, hi0], glow, "blade glass")
        e0, e1 = P(b, r0+.015, z0+lift+.02), P(b, r1, z1+lift*.62+.02); bar(e0, e1, .055, .06, "tilep", "blade edge"); u_ = (e1-e0).normalized(); bar(e0 - u_*.03, e0 + u_*.10, .085, .09, "gold", "blade shoe"); [bar(lo0.lerp(lo1, t), hi0.lerp(hi1, t), .028, None, "dkiron", "glass bar", (C(b), Sn(b), 0)) for t in (.02, .34, .67, .98)]
def gear(T, R, teeth, t=.07, m="brass", spokes=5, hub=.22, rimw=.16, depth=None, name="gear", hm="gold", back=False):
    """Spoked gear wheel lying in the local XY plane of T."""
    d = depth or min(.075, 2.1*R/teeth); annulus(None, R, R*(1-rimw)-d, t, T, m, teeth=teeth, depth=d, name=name, bevel=0)
    for i in range(spokes): a = 360*i/spokes; q = Matrix.Rotation(D(a), 4, "Z"); w = R*.085; obj("gear spoke", [(x, y, z) for x in (R*hub*.7, R*(1-rimw)-d+.01) for y in (-w, w) for z in (-t*.32, t*.32)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, 0, T=T @ q)
    lathe([(R*hub, -t*.5), (R*hub, t*.55), (R*hub*.62, t*.72), (R*hub*.62, t*1.0), (0, t*1.0)], 10, m=m, T=T, name="gear hub", smooth=0)
    if hm: lathe([(R*hub*.40, t*.9), (R*hub*.40, t*1.35), (0, t*1.45)], 6, m=hm, T=T, name="axle nut", smooth=0)
def red_col(p, h, r=.10, n=10, band=.80, foot=True, name="lacquer post"):
    """Red lacquered post with a black band between two gold rings, as on the game's towers."""
    x, y, z = p; zb = z + h*band; b = min(.16, h*.10)
    if foot: lathe([(r*1.5, 0), (r*1.5, .05), (r*1.2, .09)], n, p, "stone2", name="post foot", smooth=0)
    cyl(r, h, p, "red", n, name=name); cyl(r*1.06, b, (x, y, zb-b/2), "black", n, name="post band"); [cyl(r*1.16, .032, (x, y, zz), "gold", n, name="post ring") for zz in (zb-b/2-.026, zb+b/2-.006)]
    cyl(r*1.22, .035, (x, y, z+h-.035), "gold", n, name="post cap")
def piston_col(p, h, r=.085, n=10, split=.60):
    """The same post as a working piston: red cylinder below, bright rod above."""
    x, y, z = p; zs = z + h*split; cyl(r*1.45, .06, p, "dkiron", n, name="piston foot", smooth=0); cyl(r, h*split, p, "red", n, name="piston cylinder"); cyl(r*1.08, .10, (x, y, zs-.20), "black", n, name="post band"); [cyl(r*1.18, .03, (x, y, zz), "gold", n, name="post ring") for zz in (zs-.23, zs-.11, zs-.02)]
    cyl(r*.52, h*(1-split), (x, y, zs), "brass", n, name="piston rod"); cyl(r*1.3, .06, (x, y, z+h-.06), "dkiron", n, name="piston head", smooth=0)
def pband(a, b, z, h=.16, t=.05, clasp=True):
    """The player's band as the game's walls wear it: gold ends, a black clasp in the middle. a->b has the outside on its right."""
    a, b = V((*a, z+h/2)), V((*b, z+h/2)); d = (b-a).normalized(); L = (b-a).length; n = V((d.y, -d.x, 0)); q = n*t/2; bar(a+q, b+q, t, h, "player", "player band")
    for e, s in ((a, 1), (b, -1)): bar(e+q, e+q+d*s*.075, t*1.5, h*1.18, "gold", "band end")
    if clasp: m = (a+b)/2 + q; bar(m-d*.10, m+d*.10, t*1.5, h*1.18, "black", "band clasp"); bar(m-d*.022+q*.9, m+d*.022+q*.9, t*.9, h*.62, "gold", "clasp plate")
def lattice(p, rz, w, h, glow="warm", bars=4, fr=.045, deep=.07, m="redd"):
    """Barred window: red frame and bars before a lit or dark room. p = middle of the sill on the wall face; local -Y looks out."""
    q = lambda x, y, z: ctx_p(p, rz, (x, y, z)); box(w, .02, h, q(0, -.004, 0), glow, 0, "lit window" if glow != "dark" else "window", rz=rz)
    for s in (-1, 1): box(fr, deep, h+2*fr, q(s*(w/2+fr/2), -deep/2, -fr), m, 0, "window frame", rz=rz); box(w, deep, fr, q(0, -deep/2, -fr if s < 0 else h), m, 0, "window frame", rz=rz)
    for i in range(bars): box(.022, deep*.5, h, q(-w/2 + w*(i+1)/(bars+1), -deep*.42, 0), m, 0, "window bar", rz=rz)
def pipe(P, r=.05, m="brass", seg=14, every=.75, fl="dkiron", n=8, name="pipe", ends=True):
    """Pipe through a few points with bolted flanges."""
    pts = [spline(P, i/seg) for i in range(seg+1)] if len(P) > 2 else [V(p) for p in P]; tube(pts, r, m, n, name); L = sum((pts[i+1]-pts[i]).length for i in range(len(pts)-1)); k = max(1, round(L/every)); at_ = [i/k for i in range(k+1)] if ends else [(i+.5)/k for i in range(k)]
    for t in at_:
        a, b = (spline(P, max(0, t-.01)), spline(P, min(1, t+.01))) if len(P) > 2 else (pts[0].lerp(pts[-1], max(0, t-.01)), pts[0].lerp(pts[-1], min(1, t+.01))); d = (b-a).normalized(); q = (a+b)/2; tube([q - d*.022, q + d*.022], r*1.55, fl, n, "flange", smooth=0)
def fan(p, rz, r=.48, blades=7, turn=6.0, nm="fan"):
    """Air intake: brass collar in the wall, dark throat, bent iron blades behind a grille ring."""
    g = ctx["grp"]; T = at(p, rz=rz, rx=90); annulus(None, r+.10, r, .10, T, "brass", teeth=28, depth=.045, name="intake collar", bevel=0); lathe([(r+.02, -.14), (0, -.14)], 20, m="warm", T=T, name="intake throat", smooth=0); lathe([(r, -.14), (r, .02)], 24, m="dkiron", T=T, name="intake duct"); o = T.translation; ax = T.to_3x3() @ V((0, 0, 1)); group(nm); mover(nm.lower(), [nm], "spin", tuple(o), tuple(ax), turn=turn)
    for i in range(blades): a = 360*i/blades; q = Matrix.Rotation(D(a), 4, "Z"); obj("fan blade", [(r*.16, -.03, -.03), (r*.93, -.02, -.07), (r*.93, .20, .01), (r*.16, .07, .03)], [(0, 1, 2, 3)], "copper", 0, solid=.012, T=T @ q)
    lathe([(r*.22, -.05), (r*.22, .03), (r*.12, .07), (0, .08)], 10, m="gold", T=T, name="fan hub", smooth=0); group(g); [bar(T @ V((-r*C(a), -r*Sn(a), .045)), T @ V((r*C(a), r*Sn(a), .045)), .022, None, "dkiron", "intake grille", ax) for a in (30, 90, 150)]; torus(None, r*.55, .012, T @ Matrix.Translation((0, 0, .045)), "dkiron", 20, 4, name="intake grille")
def valve(p, d, r=.10, m="red"):
    """Little hand wheel on a stem."""
    T = frame(p, (d[1], -d[0], .001) if abs(d[2]) < .9 else (1, 0, 0), d); torus(None, r, r*.14, T, m, 12, 4, name="valve wheel"); [bar(T @ V((r*C(a), r*Sn(a), 0)), T @ V((-r*C(a), -r*Sn(a), 0)), r*.16, None, m, "valve spoke", d) for a in (0, 90)]; tube([T @ V((0, 0, -.10)), T @ V((0, 0, .02))], r*.16, "brass", 5, "valve stem", smooth=0)
def gauge(p, rz, r=.16, a=40, rx=90):
    """Pressure gauge: cream face, black needle, gold rim."""
    T = at(p, rz=rz, rx=rx); lathe([(r*1.12, 0), (r*1.12, .05), (r, .06), (r, .035), (0, .035)], 18, m="gold", T=T, name="gauge rim", smooth=30); lathe([(r*.99, .036), (0, .040)], 18, m="cream", T=T, name="gauge face", smooth=0); q = lambda x, y: T @ V((x, y, .046)); bar(q(-.25*r*C(a), -.25*r*Sn(a)), q(.80*r*C(a), .80*r*Sn(a)), r*.09, .010, "black", "needle", T.to_3x3() @ V((0, 0, 1)))
    for i in range(9): b = -30 + 30*i; bar(q(.74*r*C(b), .74*r*Sn(b)), q(.92*r*C(b), .92*r*Sn(b)), r*.05, .006, "black", "gauge tick", T.to_3x3() @ V((0, 0, 1)))
def tank(p, h=.52, r=.13, L=2):
    """Glass jar of aether in a brass cage."""
    x, y, z = p; lathe([(r*1.35, 0), (r*1.35, .05), (r*1.1, .09)], 10, p, "dkiron", name="tank foot", smooth=0); cyl(r, h, (x, y, z+.08), "aether", 10, name="tank glass"); lathe([(r*1.12, 0), (r*1.12, .05), (r*.7, .10), (r*.25, .13), (r*.25, .20)], 10, (x, y, z+h+.06), "brass", name="tank cap"); [bar((x+r*1.1*C(a), y+r*1.1*Sn(a), z+.06), (x+r*1.1*C(a), y+r*1.1*Sn(a), z+h+.10), .022, None, "brass", "tank stay") for a in range(45, 405, 90)]
def cloth(o, side, down, w, h, name="banner", bar_=True, wave=.035, tail=.12, m="pcloth"):
    """Hanging banner with the clan's mark: o = middle of its top edge; side = direction of its width; swallow tail."""
    s = V(side).normalized(); dn = V(down).normalized(); n = s.cross(dn).normalized(); o = V(o); nu, nv = 6, 8; v, uv = [], []
    for j in range(nv+1):
        for i in range(nu+1): a, b = i/nu, j/nv; v.append(o + s*(a-.5)*w + dn*(b*h + (tail*(1 - abs(2*a-1)) * -1 + tail if j == nv else 0)*1.0) + n*wave*math.sin(5.2*a + 3.1*b)*b); uv.append((a, b))
    f = [(j*(nu+1)+i, j*(nu+1)+i+1, (j+1)*(nu+1)+i+1, (j+1)*(nu+1)+i) for j in range(nv) for i in range(nu)]; me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], f); L = me.uv_layers.new(name="uv")
    for p in me.polygons:
        p.use_smooth = True
        for li, vi in zip(p.loop_indices, p.vertices): L.data[li].uv = uv[vi]
    me.materials.append(mat(m)); ob = bpy.data.objects.new(name, me); (ctx["sub"].get(ctx["grp"]) or ctx["col"]).objects.link(ob); ob["mat"] = m; ob["uvx"] = 1; md = ob.modifiers.new("t", "SOLIDIFY"); md.thickness = .02
    if bar_: bar(o - s*(w/2+.06) + V((0, 0, .02)), o + s*(w/2+.06) + V((0, 0, .02)), .035, None, "black", "banner bar"); [bar(o + s*q*(w/2+.06) + V((0, 0, .02)) - s*.02, o + s*q*(w/2+.06) + V((0, 0, .02)) + s*.02, .055, None, "gold", "bar knob") for q in (-1, 1)]
    return ob
def flagpole(p, h, rz=-45, w=.44, l=1.25, side=1):
    """Tall pole with a long banner fixed along it, as on the game's wall towers."""
    x, y, z = p; cyl(.030, h, p, "black", 7, name="flag pole", r1=.022); s = V((C(rz), Sn(rz), 0))*side; top = V((x, y, z+h-.14)); bar(top - s*.05, top + s*(w+.06), .028, None, "black", "banner bar"); lathe([(.045, 0), (.05, .04), (.02, .09), (0, .20)], 7, (x, y, z+h-.02), "gold", name="pole tip"); cloth(top + s*(w/2+.02) - V((0, 0, .01)), s, (0, 0, -1), w, l, bar_=False)
def lantern(p, h=.24, r=.085, W=16):
    x, y, z = p; cyl(r, h*.62, (x, y, z-h*.80), "warm", 8, name="lantern"); lathe([(r*1.35, 0), (r*1.2, .03), (r*.4, .07)], 8, (x, y, z-h*.20), "black", name="lantern cap", smooth=0); cyl(r*1.12, .025, (x, y, z-h*.84), "black", 8, name="lantern foot", smooth=0); lamp((x, y, z-h*.5), "sun", W, .1)
def crane(p, h, reach, az, load=.9, back=.55, up=.55):
    """Workshop crane: red lattice arm on an iron mast, gold sheaves, a gear wheel on the hook."""
    x, y, z = p; d = V((C(az), Sn(az), 0)); s = V((-d.y, d.x, 0)); top = V((x, y, z+h)); box(.42, .42, .10, (x, y, z), "dkiron", 0, "crane foot", rz=az); [bar((x+sx*.10, y+sy*.10, z+.08), (x+sx*.045, y+sy*.045, z+h), .045, None, "timber", "mast") for sx in (-1, 1) for sy in (-1, 1)]; [bar((x-.09+.012*i, y-.09+.012*i, z+.35+.45*i), (x+.09-.012*i, y+.09-.012*i, z+.62+.45*i), .024, None, "timber", "mast brace") for i in range(max(1, int((h-.5)/.45)))]
    tip = top + d*reach + V((0, 0, up)); tail = top - d*back - V((0, 0, .06)); [bar(tail + s*q*.09, tip + s*q*.03, .045, None, "red", "jib") for q in (-1, 1)]; k = 6; hi = lambda t: top + d*(t*reach) + V((0, 0, .20 + (up-.10)*t + .10*(1-t))); lo = lambda t: (top + V((0, 0, 0))).lerp(tip, t); bar(hi(0) - d*back*.5 - V((0, 0, .1)), tip, .035, None, "red", "jib top")
    [bar(lo(i/k), hi((i+.5)/k), .022, None, "red", "jib web") for i in range(k)]; [bar(hi((i+.5)/k), lo((i+1)/k), .022, None, "red", "jib web") for i in range(k)]
    T = frame(tip, d, s); gear(T, .085, 10, .05, "gold", 0, .5, name="sheave", hm=None); box(.26, .26, .26, tuple(tail - V((0, 0, .15))), "dkiron", 0, "counterweight", rz=az); gear(frame(top + s*.12, d, s), .17, 16, .04, "brass", 4, name="winch gear", hm=None); e = tip + d*.07 - V((0, 0, load)); bar(tip + d*.07, e, .014, None, "black", "cable", (1, 0, 0)); return e
