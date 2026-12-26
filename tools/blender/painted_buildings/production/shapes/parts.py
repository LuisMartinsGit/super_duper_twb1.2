"""Bigger parts that the Range, the Stable and the Siege Yard share. All of it dressed stone, plaster, lacquer, bronze and iron."""
from kit import *
def arcade(a, b, z0, z1, n, w, spring, t=.34, m="ashlar", trim="wstone", key="gold", k=7, rows=2, out=0., back="dark", deep=.10, posts=False, name="arcade wall", r2=.20):
    """Wall with n round arches in it; the outside is on the right of a-b. Gives back the middle of every opening."""
    o, d, nr, L, rz = along(a, b); bay = L/n; q = lambda u, z, e=0.: o + d*u + nr*(out - e) + V(0, 0, z); mid = []; r = w/2
    for i in range(n+1):
        u0, u1 = max(0, bay*i - (bay-w)/2), min(L, bay*i + (bay-w)/2)
        for j in range(rows): c = q((u0+u1)/2, z0 + (spring-z0)*j/rows, t/2); block(u1-u0, t, (spring-z0)/rows, tuple(c), rz, m, .04, name, back=True, seed=i*7+j)
        c = q((u0+u1)/2, spring, t/2); box(u1-u0 + (.08 if 0 < i < n else .04), t+.08, .10, tuple(c), trim, "impost", rz)
    s0 = spring + .10
    for i in range(n):
        c = bay*(i+.5); mid.append(q(c, z0)); R = r + r2; xs = [c-bay/2] + [c + R*C(180*(1-j/10)) for j in range(11)] + [c+bay/2]; lo = [s0] + [s0 + R*S(180*j/10) for j in range(11)] + [s0]; m_ = len(xs); v = [q(u, z) for u, z in zip(xs, lo)] + [q(u, z1) for u in xs] + [q(u, z, t) for u, z in zip(xs, lo)] + [q(u, z1, t) for u in xs]; f = []
        for j in range(m_-1): f += [(j, j+1, m_+j+1, m_+j), (2*m_+j+1, 2*m_+j, 3*m_+j, 3*m_+j+1), (j+1, j, 2*m_+j, 2*m_+j+1), (m_+j, m_+j+1, 3*m_+j+1, 3*m_+j)]
        obj(v, f + [(0, m_, 3*m_, 2*m_), (m_-1, 3*m_-1, 4*m_-1, 2*m_-1)], m, name)
        for j in range(k):
            a0, a1 = 180*j/k + .8, 180*(j+1)/k - .8; e = .05 if j == k//2 else 0; R1 = R + (.07 if j == k//2 else 0); W = [(c + r*C(180-a0), s0 + r*S(a0)), (c + R1*C(180-a0), s0 + R1*S(a0)), (c + R1*C(180-a1), s0 + R1*S(a1)), (c + r*C(180-a1), s0 + r*S(a1))]
            slab([q(u, z, -.045-e) for u, z in W[::-1]], key if j == k//2 and key else trim, "arch stone", t+.045+e)
        if back: x = q(c, z0, t+deep); box(w+.30, .06, spring+r-z0+.10, tuple(x), back, "room behind", rz)
    return mid
def rail(a, b, n, h=.86, piers=True, own=False, first=True, last=True):
    """Bronze railing between low stone piers."""
    o, d, nr, L, rz = along(a, b)
    for i in range(n+1):
        if (i == 0 and not first) or (i == n and not last): continue
        p = o + d*L*i/n; block(.30, .30, h, (p[0], p[1], 0), rz, "ashlar", .035, "rail pier", back=True); block(.38, .38, .09, (p[0], p[1], h), rz, "wstone", .028, "pier slab", back=True)
    for z in (h*.42, h*.80): bar(o + d*.10 + V(0, 0, z), o + d*(L-.10) + V(0, 0, z), .085 if z > h*.6 else .07, None, "dkiron", "rail")
    for i in range(n):
        p = o + d*L*(i+.5)/n; bar(p + V(0, 0, .02), p + V(0, 0, h*.80), .06, None, "dkiron", "rail post")
def bullseye(T, r=.58, cog=True, arrows=3, seed=0, back=True):
    """Round target, face to local +z: white, the owner's colour, white, red, gold, set in a toothed rim."""
    R = random.Random(seed*17+5)
    if cog: disc(T @ Tm((0, 0, -.03)), r*1.13, r*.92, .10, "brass", max(12, round(r*30)), .075, name="target rim")
    lathe([(r, -.06), (r, .03), (0, .03)], 18, m="white", T=T, name="target", smooth=0)
    for q, m, z in ((.80, "player", .042), (.60, "white", .054), (.40, "red", .066), (.19, "gold", .085)): lathe([(r*q, .0), (r*q, z), (0, z)], 16 if q > .3 else 10, m=m, T=T, name="target ring", smooth=0, caps=False)
    for i in range(arrows): a, q = R.uniform(0, 360), R.uniform(.05, .62)*r; p = V(q*C(a), q*S(a), .05); e = p + V(R.uniform(-.10, .10), R.uniform(-.02, .14), .62); arrow(ap(T, p), ap(T, e), .022, False)
def arrow(tip, tail, r=.022, head=True, own="player"):
    """Arrow or bolt with three vanes."""
    tip, tail = V(tip), V(tail); d = unit(tail-tip); L = np.linalg.norm(tail-tip); tube([tip, tail], r, "brass", 5, "arrow shaft", 0); u = unit(np.cross(d, V(0, 0, 1) if abs(d[2]) < .9 else V(1, 0, 0))); w = np.cross(d, u); s = max(.075, r*3.4)
    for a in (90, 210, 330): e = u*C(a) + w*S(a); c = np.cross(d, e); q = [tail - d*L*.30 + e*r*.5, tail - d*L*.24 + e*s, tail + d*.02 + e*s, tail - d*.03 + e*r*.5]; slab(q, own, "arrow vane", .022)
    if head: T = frame(tip, u, -d); lathe([(r*3.2, -.02), (r*1.4, r*7), (0, r*10)], 4, m="gold", T=T, name="arrow head", smooth=0)
def quiver(p, r=.20, h=.55, n=6, seed=0):
    """Bin of arrows."""
    x, y, z = p; R = random.Random(seed*5+1); lathe([(r*.85, 0), (r, .05), (r, h)], 10, p, "steel", "arrow bin", 30); [ring((x, y, z+h*q), r*1.01, .028, "gold", 10, 5, name="bin hoop") for q in (.12, .96)]
    for i in range(n): a = 360*i/n + R.uniform(-15, 15); q = r*(.55 if i % 2 else .25); b = V(x + q*C(a), y + q*S(a), z+h*.5); e = b + V(R.uniform(-.10, .10), R.uniform(-.10, .10), h*.5 + R.uniform(.28, .42)); arrow(b, e, .02, False)
def bow(T, w=1.5, d=.36, r=.045, m="gold", string=True):
    """Recurved bow in the local xy plane, its back up (+y)."""
    P = [(-.50, .02), (-.44, -.05), (-.33, .02), (-.17, .22), (0, .27), (.17, .22), (.33, .02), (.44, -.05), (.50, .02)]; q = [ap(T, (x*w, (y-.27)*d/.32, 0)) for x, y in P]; R = [r*.55, r*.7, r, r*1.15, r*1.35, r*1.15, r, r*.7, r*.55]; tube(spline(q, 16), np.interp(np.linspace(0, 1, 17), np.linspace(0, 1, 9), R), m, 6, "bow", 50)
    if string: bar(q[1], q[-2], .026, None, "white", "bow string")
def crossbow(T, s=1., m="red"):
    """Heavy crossbow on its stand's head: stock along local y (shoots towards -y), up is z."""
    with place(T @ Sc(s)):
        bar((0, .52, 0), (0, -.46, 0), .11, .13, m, "crossbow stock"); bow(frame((0, -.36, .02), (1, 0, 0), (0, 0, 1)) @ Rz(180), 1.05, .30, .042, "steel"); box(.17, .12, .19, (0, -.42, -.08), "gold", "crossbow cap"); gear(at((.085, .18, .02), 0, 0, 90), .14, 9, .06, "brass", 0, .34); arrow((0, -.72, .09), (0, .06, .09), .022)
def vane(p, h=1.1, L=1.75, turn=11., tilt=.42, own="player"):
    """Great gilded arrow that turns with the wind."""
    x, y, z = p; cyl(.055, h, p, "dkiron", 7, "vane pole"); lathe([(.12, 0), (.16, .07), (.10, .15)], 8, (x, y, z+h*.42), "gold", "vane boss", 0)
    with moving("rock", (x, y, z+h), (0, 0, 1), turn, tilt):
        lathe([(0, -.12), (.12, -.04), (.12, .06), (0, .16)], 8, (x, y, z+h), "gold", "vane hub", 0); d = V(C(-21), S(-21), 0); s = V(-d[1], d[0], 0); c = V(x, y, z+h+.02); bar(c - d*L*.46, c + d*L*.36, .095, None, "gold", "vane arrow"); u = V(0, 0, 1); t = c + d*L*.34
        obj([t + u*.24, t - u*.24, t + s*.075, t - s*.075, t + d*.48, t - d*.02], [(2, 0, 4), (0, 3, 4), (1, 2, 4), (3, 1, 4), (0, 2, 5), (3, 0, 5), (2, 1, 5), (1, 3, 5)], "gold", "vane head")
        for i in range(2): e = c - d*L*(.24+.15*i); [slab([e + u*.03*k, e - d*.16 + u*.27*k, e - d*.30 + u*.27*k, e - d*.15 + u*.03*k][::k], own if i else "red", "vane feather", .05) for k in (1, -1)]
def loft(P, R, m, n=8, name="limb", smooth=62, up=(0, 0, 1), caps=True):
    """Body through sections: P middles, R (half width, half height)."""
    P = [V(p) for p in P]; k = len(P); t = [unit(P[min(i+1, k-1)] - P[max(i-1, 0)]) for i in range(k)]; v, f = [], []; u0 = V(up)
    for i in range(k): u = u0 - t[i]*np.dot(u0, t[i]); u = unit(u) if np.linalg.norm(u) > .05 else u_; u_ = u; w = np.cross(t[i], u); v += [P[i] + w*C(360*(j+.5)/n)*R[i][0] + u*S(360*(j+.5)/n)*R[i][1] for j in range(n)]
    for i in range(k-1): f += [(i*n+j, (i+1)*n+j, (i+1)*n+(j+1) % n, i*n+(j+1) % n) for j in range(n)]
    if caps: f += [tuple(range(n)), tuple(range(k*n-1, (k-1)*n-1, -1))]
    return obj(v, f, m, name, smooth)
def horse_head(m="horse1", mane="mane", bard=0, kind="flesh"):
    """Neck and head of a horse that stands at the origin and looks towards -y; withers 1.75 m high."""
    brass = kind == "brass"; hm = m; loft([(0, -.42, 1.40), (0, -.66, 1.74), (0, -.86, 2.08), (0, -.96, 2.34)], [(.20, .34), (.155, .27), (.12, .20), (.10, .15)], hm, 8, "horse neck", up=(0, -1, .6)); loft([(0, -.86, 2.42), (0, -1.05, 2.36), (0, -1.28, 2.13), (0, -1.46, 1.92), (0, -1.51, 1.86)], [(.085, .10), (.125, .165), (.098, .125), (.082, .090), (.055, .06)], hm, 8, "horse head", up=(0, -.6, 1))
    for g in (-1, 1): lathe([(.055, 0), (.045, .08), (0, .20)], 5, m=hm if not brass else "gold", T=at((g*.075, -.92, 2.46), 0, 12, g*10), name="horse ear", smooth=40); lathe([(.028, 0), (.018, .025), (0, .03)], 6, m="aether" if brass else "dark", T=frame((g*.108, -1.10, 2.36), (0, 0, 1), (g, -.25, .1)), name="horse eye", smooth=0)
    P = [(0, -.28, 1.86), (0, -.47, 2.10), (0, -.64, 2.34), (0, -.80, 2.50), (0, -.97, 2.52)]; [slab([V(P[i]), V(P[i+1]), V(P[i+1]) + V(0, -.13, -.17), V(P[i]) + V(0, -.16, -.16)], mane if not brass else ("player" if i % 2 else "gold"), "horse mane", .09) for i in range(4)] if False else loft([V(p) + V(0, -.045, -.07) for p in P], [(.030, .06), (.045, .12), (.045, .13), (.045, .12), (.030, .06)], ("gold" if m != "gold" else "brass") if brass else mane, 6, "horse mane", 50, up=(0, .7, .7))
    ring(None, .108, .024, "gold", 10, 5, frame((0, -1.33, 2.06), (1, 0, 0), (0, -.66, -.75)), "bridle")
    if bard: loft([(0, -.93, 2.50), (0, -1.10, 2.47), (0, -1.36, 2.18)], [(.10, .06), (.135, .08), (.10, .06)], "steel", 6, "horse mask", 30, up=(0, -.6, 1)); lathe([(.05, 0), (.03, .10), (0, .26)], 5, m="gold", T=frame((0, -1.12, 2.54), (1, 0, 0), (0, -.62, .78)), name="mask spike", smooth=0); [ring(None, r, .036, "steel" if i % 2 else "gold", 12, 5, frame(p, (1, 0, 0), (0, -.55, .83)), "neck plate") for i, (r, p) in enumerate(((.27, (0, -.58, 1.62)), (.235, (0, -.70, 1.80)), (.20, (0, -.80, 1.98))))]
def horse(T, m="horse1", mane="mane", bard=0, kind="flesh", pose="stand", cloth=True):
    """A whole horse, 1.75 m at the withers. kind brass: a clockwork one. pose: stand, prance, rear."""
    brass = kind == "brass"; hm = m
    with place(T):
        lift = {"stand": 0, "prance": 7, "rear": 42}[pose]; B = Tm((0, .55, 1.0)) @ Rx(-lift) @ Tm((0, -.55, -1.0)); leg = lambda P, R, n: (tube(P, R, hm, 7, n, 55), lathe([(.085, -.11), (.075, 0)], 7, tuple(P[-1]), "dkiron" if not brass or m == "gold" else "gold", "hoof", 0))
        with place(B):
            loft([(0, -.80, 1.42), (0, -.66, 1.40), (0, -.32, 1.40), (0, .14, 1.42), (0, .52, 1.46), (0, .80, 1.44), (0, .93, 1.42)], [(.12, .18), (.26, .34), (.31, .385), (.32, .37), (.315, .375), (.24, .31), (.10, .15)], hm, 10, "horse body"); horse_head(m, mane, bard, kind)
            if brass: [ring(None, .335, .036, "gold", 14, 5, frame((0, y, 1.41), (1, 0, 0), (0, 1, 0)), "body hoop") for y in (-.52, .60)]; gear(at((.335, .04, 1.40), 0, 0, 90), .17, 10, .06, "gold", 0, .34); gear(at((-.335, .04, 1.40), 0, 0, 90), .17, 10, .06, "gold", 0, .34)
            if cloth:
                A = [-118, -80, -42, 0, 42, 80, 118]; Y = [-.40, .02, .44]; drop = lambda a: 1.0 if abs(a) < 100 else 1.16; v = [(.352*S(a)*drop(a), y, 1.415 + .415*C(a)*drop(a)) for y in Y for a in A] + [(.330*S(a)*drop(a), y, 1.415 + .393*C(a)*drop(a)) for y in Y for a in A]; n = len(A); k = n*len(Y); f = []
                for i in range(len(Y)-1):
                    for j in range(n-1): q = (i*n+j, (i+1)*n+j, (i+1)*n+j+1, i*n+j+1); f += [q[::-1], tuple(x+k for x in q)]
                rim = [(0, j) for j in range(n)] + [(i, n-1) for i in range(1, len(Y))] + [(len(Y)-1, j) for j in range(n-2, -1, -1)] + [(i, 0) for i in range(len(Y)-2, 0, -1)]; f += [(a[0]*n+a[1], b[0]*n+b[1], b[0]*n+b[1]+k, a[0]*n+a[1]+k) for a, b in zip(rim, rim[1:] + rim[:1])]; obj(v, f, "psaddle", "saddle cloth", 50)
                loft([(0, -.24, 1.84), (0, -.12, 1.83), (0, .14, 1.83), (0, .27, 1.88)], [(.12, .05), (.17, .06), (.18, .06), (.13, .09)], "dhide" if not brass else "red", 8, "saddle"); lathe([(.05, 0), (.03, .10), (0, .14)], 6, (0, -.25, 1.85), "gold", "saddle horn", 0)
            if bard: [loft([(0, y0, 1.41), (0, y1, 1.41)], [(r, r*1.18), (r+.035, (r+.035)*1.18)], "steel", 10, "barding", 40, caps=False) for y0, y1, r in ((-.42, -.66, .34), (.46, .72, .335))]
            loft([(0, .92, 1.55), (0, 1.08, 1.46), (0, 1.17, 1.12), (0, 1.13, .72)], [(.05, .06), (.085, .085), (.095, .09), (.03, .04)], ("gold" if m != "gold" else "brass") if brass else mane, 7, "horse tail", up=(0, 1, .2))
            up = pose != "stand"
            for g in (-1, 1):
                k = .10*g if not up else .16*g; leg([V(g*.17, -.55, 1.22), V(g*.175, -.60 - (.30 if up else 0) + k*.6, .80 + (.18 if up else 0)), V(g*.17, -.58 - (.08 if up else 0) + k, .15 + (.38 if up else -.02))], [.135, .078, .055], "horse leg")
                if pose != "rear": leg([V(g*.17, .62, 1.26), V(g*.18, .74 + k*.4, .76), V(g*.17, .70 - k, .13)], [.165, .080, .056], "horse leg")
        if pose == "rear": [leg([ap(B, (g*.17, .62, 1.26)), V(g*.18, .66 + .06*g, .72), V(g*.17, .52 + .08*g, .13)], [.165, .080, .056], "horse leg") for g in (-1, 1)]
def cart_wheel(p, r, t=.12, side=1, m="red"):
    """Spoked wheel standing in the local yz plane."""
    T = at(p, 0, 0, 90*side); ring(None, r-.05, .062, "dkiron", 16, 6, T, "wheel tyre"); disc(T, r-.075, r-.17, t, m, 0, n=16, name="wheel rim", smooth=0); [box(r*1.65, .075, t*.6, (0, 0, -t*.3), m, "wheel spoke", T=T @ Rz(a)) for a in (0, 60, 120)]; lathe([(r*.27, -t*.75), (r*.27, t*.8), (r*.15, t*1.5)], 10, m="gold", T=T, name="wheel hub", smooth=0)
def ram(T, L=1):
    """Armoured battering ram: a plated shell on four wheels, a bronze ram's head out of its front (-y)."""
    with place(T):
        for g in (-1, 1): [cart_wheel((g*.72, y, .40), .40, .13, g) for y in (-.86, .86)]; bar((g*.52, -1.40, .46), (g*.52, 1.40, .46), .15, .17, "red", "ram frame"); [bar((g*.56, y, .50), (g*.56, y, 1.28), .11, None, "red", "ram post") for y in (-1.30, 0, 1.30)]
        for y in (-.86, .86): bar((-.80, y, .40), (.80, y, .40), .09, None, "dkiron", "axle")
        hw, z0, z1, y0, y1 = .86, 1.16, 1.98, -1.52, 1.52; n = 4
        for g in (-1, 1):
            for i in range(n): a, b = y0 + (y1-y0)*i/n + .02, y0 + (y1-y0)*(i+1)/n - .02; P = [V(g*hw, a, z0), V(g*hw, b, z0), V(0, b, z1), V(0, a, z1)]; slab(P if g > 0 else P[::-1], "steel" if (i + (g > 0)) % 2 else "player", "ram plate", .07)
            for i in range(n+1): y = y0 + (y1-y0)*i/n; bar((g*(hw+.03), y, z0-.02), (0, y, z1+.04), .085, .07, "dkiron", "ram rib", (g*.6, 0, .8))
            box(.07, y1-y0-.1, .46, (g*.60, 0, .70), "steel", "ram skirt")
        bar((0, y0-.04, z1+.05), (0, y1+.04, z1+.05), .15, .15, "dkiron", "ram ridge"); [bar((0, y-.10, z1+.05), (0, y+.10, z1+.05), .22, .22, "gold", "ridge cap") for y in (y0-.02, y1+.02)]
        for y, s in ((y0-.05, 1), (y1+.05, -1)):
            for a_, b_ in (((-hw*s, y, z0), (0, y, z1+.02)), ((0, y, z1+.02), (hw*s, y, z0))): d = unit(V(b_)-V(a_)); dn = V(0, 0, -1); rack(a_, b_, unit(dn - d*np.dot(dn, d)), pitch=.22, h=.07, tooth=.07, t=.07)
        with moving("rock", (0, 0, 7.0), (1, 0, 0), 3.4, .055):
            tube([(0, -1.62, .98), (0, 1.30, .98)], .155, "red", 10, "ram beam"); [tube([(0, y-.05, .98), (0, y+.05, .98)], .19, "gold", 10, "beam hoop", 0) for y in (-1.45, -.9, .9)]
            loft([(0, -1.58, 1.00), (0, -1.72, 1.06), (0, -1.90, 1.02), (0, -2.10, .90), (0, -2.22, .80)], [(.19, .20), (.25, .27), (.215, .235), (.13, .14), (.10, .09)], "bright", 8, "ram head", 45)
            for g in (-1, 1): P = [(g*.15, -1.72, 1.27), (g*.34, -1.60, 1.34), (g*.47, -1.46, 1.18), (g*.51, -1.50, .94), (g*.49, -1.68, .80), (g*.46, -1.84, .88), (g*.45, -1.82, 1.02)]; tube(spline(P, 16), np.interp(np.linspace(0, 1, 17), [0, .3, 1], [.115, .105, .035]), "gold", 7, "ram horn"); lathe([(.035, 0), (0, .03)], 6, m="aether", T=frame((g*.185, -1.86, 1.10), (0, 0, 1), (g, -.4, .2)), name="ram eye", smooth=0)
def shot(p, r=.20, m="steel"): return lathe([(0, -r)] + [(r*C(a), r*S(a)) for a in (-54, -18, 18, 54)] + [(0, r)], 9, (p[0], p[1], p[2]+r), m, "shot", 60)
def shots(p, r=.19, n=3, m="steel", rz=0):
    """Pyramid of shot in an iron tray."""
    with place(at(p, rz)):
        w = 2*r*n; box(w+.14, w+.14, .09, (0, 0, 0), "dkiron", "shot tray"); [[shot(((i-(k-1)/2)*2*r, (j-(k-1)/2)*2*r, .08 + (n-k)*r*1.42), r, m) for i in range(k) for j in range(k)] for k in range(n, 0, -1)]
def trebuchet(T, h=3.1, arm=5.2, swing=True):
    """Alanthor's counterweight engine: iron-shod red frames, a tapering arm, a steel weight box. Throws towards -y."""
    with place(T):
        w = .72
        for g in (-1, 1):
            bar((g*w, -1.55, .16), (g*w, 1.55, .16), .20, .22, "red", "engine sill"); [bar((g*w, y, .22), (g*w*.72, 0, h), .165, .17, "red", "engine leg", (0, y, .2)) for y in (-1.25, 1.25)]; bar((g*w*.95, -.62, 1.45), (g*w*.95, .62, 1.45), .11, .12, "red", "engine tie"); bar((g*w*.90, 0, .20), (g*w*.72, 0, h), .13, None, "red", "engine leg", (0, 1, 0)); [box(.26, .30, .24, (g*w, y, .06), "dkiron", "engine shoe") for y in (-1.25, 1.25)]; lathe([(.23, -.10), (.23, .10)], 10, m="gold", T=at((g*w*.72, 0, h), 0, 0, 90), name="axle box", smooth=0); gear(at((g*(w*.72+.17), 0, h), 0, 0, 90), .34, 13, .08, "brass", 0, .3)
        for y in (-1.45, 1.45): bar((-w-.1, y, .16), (w+.1, y, .16), .18, .20, "red", "engine sill")
        bar((-w, 0, h), (w, 0, h), .13, None, "dkiron", "axle"); bar((-w*.9, 1.05, .62), (w*.9, 1.05, .62), .16, None, "dkiron", "winch drum"); gear(at((w+.14, 1.05, .62), 0, 0, 90), .30, 12, .07, "brass", 5, .3)
        d = unit(V(0, -.36, 1)); o = V(0, 0, h); q = lambda s: o + d*s; long, short = arm*.74, arm*.26
        with moving("rock", (0, 0, h), (1, 0, 0), 9., .06):
            loft([q(-short), q(0), q(long*.5), q(long)], [(.15, .20), (.17, .22), (.12, .15), (.065, .08)], "red", 6, "throwing arm", 30, up=(0, 1, 0)); [loft([q(s-.05), q(s+.05)], [(a, b), (a, b)], "gold" if i % 2 else "dkiron", 6, "arm hoop", 0, up=(0, 1, 0)) for i, (s, a, b) in enumerate(((-short*.8, .19, .24), (-.34, .205, .26), (.34, .20, .25), (long*.36, .165, .20), (long*.70, .125, .15), (long*.97, .095, .11)))]
            e = q(-short) - V(0, 0, .10); [bar(e + V(g*.30, 0, .10), e + V(g*.40, 0, -.42), .08, None, "dkiron", "weight strap") for g in (-1, 1)]; bar(e + V(-.40, 0, .08), e + V(.40, 0, .08), .10, None, "dkiron", "weight pin"); frus(.92, .78, 1.02, .92, .80, tuple(e - V(0, 0, 1.18)), "steel", "counterweight"); box(1.02, .92, .08, tuple(e - V(0, 0, .40)), "dkiron", "weight lid"); [bar(e + V(a*.53, -.48, -.40), e + V(a*.53, .48, -.40), .10, .11, "gold", "weight line") for a in (-1, 1)]; [bar(e + V(-.58, b*.48, -.40), e + V(.58, b*.48, -.40), .10, .11, "gold", "weight line") for b in (-1, 1)]; box(.70, .84, .42, tuple(e - V(0, 0, .98)), "player", "weight plate"); box(.94, .70, .42, tuple(e - V(0, 0, .98)), "player", "weight plate")
            t = q(long); s = t + V(0, .62, -1.45); [bar(t, s + V(g*.13, 0, .08), .035, None, "rope", "sling") for g in (-1, 1)]; shot(tuple(s - V(0, 0, .22)), .24, "steel"); lathe([(.10, 0), (.05, .16), (0, .30)], 6, m="gold", T=frame(t, (1, 0, 0), d), name="arm tip", smooth=0)
def hoist(p, top, R=1.3, w=1.5, lean=1.6, load="plate", motor=False, hang=1.0):
    """The Romans' great-wheel hoist: two lacquered legs that lean over the work, a treadwheel on their axle, a pulley head held by chains. p: between its feet."""
    x, y = p[:2]; ax = V(x, y-lean, top); zc = R+.14; f = zc/top; yc = y - lean*f; wx = w/2*(1-f); foot = lambda g: V(x+g*w/2, y, .20); leg = lambda g, t: foot(g) + (ax + V(g*.10, 0, 0) - foot(g))*t
    with group("Hoist"):
        for g in (-1, 1):
            block(.62, .62, .26, (x+g*w/2, y, 0), 0, "ashlar", .045, "hoist foot", back=True); box(.36, .38, .16, (x+g*w/2, y, .24), "dkiron", "leg shoe"); bar(leg(g, 0), leg(g, 1), .21, .23, "red", "hoist leg", (0, 1, 0)); [bar(leg(g, t-.05/top), leg(g, t+.05/top), .27, .29, "gold", "leg hoop", (0, 1, 0)) for t in (.10, .48, .70, .90)]
        for t in (.50, .72): bar(leg(-1, t), leg(1, t), .13, .15, "dkiron", "leg tie")
        box(.50, .44, .46, (ax[0], ax[1], ax[2]-.24), "dkiron", "hoist head"); [box(.56, .50, .07, (ax[0], ax[1], ax[2]+q), "gold", "head line") for q in (-.24, .18)]; [lathe([(.17, -.05), (.17, .05)], 12, m="gold", T=at((ax[0]+g*.14, ax[1]-.24, ax[2]-.10), 0, 0, 90), name="pulley", smooth=0) for g in (-1, 1)]; lathe([(.10, 0), (.14, .08), (.06, .20), (0, .52)], 8, (ax[0], ax[1], ax[2]+.24), "gold", "head tip", 0)
        for g in (-1, 1): q = V(x+g*(w/2+.10), y+1.22, 0); bar(ax + V(g*.2, .15, 0), q + V(0, 0, .30), .050, None, "dkiron", "stay chain"); block(.42, .42, .28, tuple(q), 0, "ashlar", .04, "stay stone", back=True); ring((q[0], q[1], .31), .10, .032, "gold", 10, 5, frame((q[0], q[1], .33), (1, 0, 0), (0, 1, 0)), "stay ring")
        lathe([(.15, -wx), (.15, wx)], 10, m="dkiron", T=at((x, yc, zc), 0, 0, 90), name="hoist drum", smooth=30); [ring(None, .18, .040, "rope", 12, 5, at((x+q, yc, zc), 0, 0, 90), "drum rope") for q in np.linspace(-wx*.55, wx*.55, 6)]; bar((x, yc-.12, zc+.12), (ax[0], ax[1]+.10, ax[2]-.10), .045, None, "rope", "hoist rope")
        for g in (-1, 1): lathe([(.24, -.08), (.24, .08)], 10, m="gold", T=at((x+g*wx, yc, zc), 0, 0, 90), name="axle box", smooth=0)
    X = x - wx - .46
    with group("Great wheel"):
        lathe([(.10, -.42), (.10, .42)], 8, m="dkiron", T=at((X+.10, yc, zc), 0, 0, 90), name="wheel axle", smooth=0)
        with moving("spin", (X, yc, zc), (-1, 0, 0), 15.):
            for g in (-1, 1):
                T = at((X+g*.24, yc, zc), 0, 0, 90); disc(T, R, R-.15, .085, "brass", round(R*16), .075, name="wheel rim"); disc(T, R-.15, R-.36, .050, "player", 0, n=22, name="wheel band", smooth=0); [box(2*R-.34, .10, .075, (0, 0, -.037), "red", "wheel spoke", T=T @ Rz(a)) for a in (0, 60, 120)]; lathe([(.22, -.07), (.22, .07), (.12, .14)] if g > 0 else [(.12, -.14), (.22, -.07), (.22, .07)], 10, m="gold", T=T, name="wheel hub", smooth=0)
            n = round(R*13); [box(.42, .15, .05, (0, 0, -.025), "redd", "wheel tread", T=at((X, yc + (R-.12)*C(360*i/n), zc + (R-.12)*S(360*i/n)), 0, 360*i/n+90)) for i in range(n)]
    if motor:
        with group("Hoist motor"):
            q = (X-.24, yc + (R+.28)*C(-28), zc + (R+.28)*S(-28))
            with moving("spin", q, (-1, 0, 0), -15.*.26/R): gear(at(q, 0, 0, 90), .27, 8, .13, "copper", 0, .34)
            box(.50, .46, q[2]+.10, (q[0]+.42, q[1]+.02, 0), "dkiron", "motor housing"); box(.56, .52, .07, (q[0]+.42, q[1]+.02, q[2]+.10), "gold", "housing line"); lathe([(.10, -.30), (.10, .16)], 8, m="dkiron", T=at((q[0]+.14, q[1], q[2]), 0, 0, 90), name="motor axle", smooth=0); cyl(.17, .46, (q[0]+.42, q[1]+.02, q[2]+.16), "aetherl", 10, "motor glass"); coil((q[0]+.42, q[1]+.02), .20, q[2]+.18, q[2]+.60, 3, .045, seg=12); lathe([(.23, 0), (.23, .07), (.10, .16)], 10, (q[0]+.42, q[1]+.02, q[2]+.62), "brass", "motor cap", 0)
    with group("Hoist load"):
        h = V(ax[0], ax[1]-.32, ax[2]-hang)
        with moving("bob", tuple(h), (0, 0, 1), 9., bob=.17, beat=9.):
            [bar(h + V(g*.10, 0, .28), h + V(g*.12, .04, hang-.12), .040, None, "dkiron", "hoist chain") for g in (-1, 1)]; box(.30, .22, .30, tuple(h), "gold", "pulley block"); ring(None, .11, .040, "dkiron", 10, 5, frame(h - V(0, 0, .09), (1, 0, 0), (0, 1, 0)), "hook")
            if load == "plate": q0 = h - V(0, 0, .98); slab([q0 + V(a, b, 0) for a, b in ((-.46, -.42), (.46, -.42), (.46, .42), (-.46, .42))], "player", "armour plate", .10); [bar(q0 + V(a*.42, -.44, .0), q0 + V(a*.42, .44, .0), .08, .13, "dkiron", "plate edge") for a in (-1, 1)]; [bar(q0 + V(a*.40, b*.36, .02), h - V(0, 0, .16), .036, None, "dkiron", "hoist chain") for a in (-1, 1) for b in (-1, 1)]
            else: shot(tuple(h - V(0, 0, 1.02)), .36, "steel"); ring(tuple(h - V(0, 0, .66)), .365, .040, "gold", 14, 5, name="load sling"); [bar(h - V(g*.34, 0, .66), h - V(0, 0, .16), .036, None, "dkiron", "hoist chain") for g in (-1, 1)]
def horseshoe(T, r=.40, k=.095, m="gold"):
    """Horseshoe, open side down, in the local xy plane."""
    P = [(r*.62, -r*1.02), (r*.86, -r*.55), (r*.96, 0), (r*.80, r*.50), (r*.42, r*.86), (0, r*.98), (-r*.42, r*.86), (-r*.80, r*.50), (-r*.96, 0), (-r*.86, -r*.55), (-r*.62, -r*1.02)]; q = [ap(T, (x, y, 0)) for x, y in P]; tube(spline(q, 20), k, m, 6, "horseshoe", 30, flat=.6, up=T[:3, 2]); [lathe([(k*.42, 0), (0, k*.5)], 5, m="dkiron", T=T @ Tm((x, y, k*.52)), name="shoe nail", smooth=0) for x, y in P[1:-1:2]]
def lance(a, b, side, r=.030, pennon=True):
    """Lacquered lance with a gold grip, steel head and the owner's pennon."""
    a, b = V(a), V(b); d = unit(b-a); L = np.linalg.norm(b-a); tube([a, a+d*L*.24, a+d*L*.30, b], [r*1.5, r*1.7, r, r*.8], "redd", 6, "lance", 0); tube([a+d*L*.235, a+d*L*.265], r*3.0, "gold", 8, "lance guard", 0); T = frame(b, V(1, 0, 0) if abs(d[0]) < .9 else V(0, 1, 0), d); lathe([(.045, -.06), (.055, .02), (.03, .14), (0, .32)], 5, m="bright", T=T, name="lance head", smooth=0)
    if pennon: s = unit(V(side)); p0, p1 = b - d*.10, b - d*.46; banner((p0+p1)/2 - (p0-p1)/2 if False else p0, s, .02, .02) if False else [slab(q, "pflag", "pennon", .03) for q in ([p0, p1, p1 + s*.42 + d*.06, p1 + s*.62 + d*.18, p0 + s*.42 - d*.06],)]

def chimney(x, y, z0, top, w=.62, bands=1, low=0.):
    """Square chimney of dressed stone under a small tiled cap on four short posts. low: where it begins under its roof."""
    k = max(1, round((z0+.04-low)/.62)); q = (z0+.04-low)/k; [block(w, w, q, (x, y, low+q*i), 0, "ashlar" if i % 2 else "wstone", .035, "chimney stone", back=True, seed=20+i) for i in range(k)]
    frus(w+.26, w+.26, w+.10, w+.10, .34, (x, y, z0), "ashlar", "chimney foot"); n = max(2, round((top-z0-.34)/.62)); h = (top-z0-.34)/n
    for i in range(n): block(w, w, h, (x, y, z0+.34+h*i), 0, "ashlar" if i % 2 else "wstone", .035, "chimney stone", back=True, seed=i)
    [box(w+.07, w+.07, .09, (x, y, z0+.34+h*(i+1)-.04), "dkiron", "chimney band") for i in range(min(bands, n-1))]
    block(w+.18, w+.18, .12, (x, y, top), 0, "wstone", .03, "chimney slab", back=True); box(w-.12, w-.12, .05, (x, y, top+.10), "forge", "chimney glow"); q = w*.36; [box(.10, .10, .27, (x+a*q, y+b*q, top+.12), "dkiron", "cap post") for a in (-1, 1) for b in (-1, 1)]; hip_roof((x, y), w*.72, w*.72, .05, .05, top+.42, top+.90, .9, trim=False, hip=.045, shoes=False, soffit=True, ridge=False); box(w*1.50, w*1.50, .06, (x, y, top+.37), "gold", "cap line"); lathe([(.07, 0), (.09, .05), (0, .20)], 7, (x, y, top+.88), "gold", "cap tip", 0)
def hammers(T, r=.42):
    """The Siege Yard's sign: two crossed hammers over a gear, on the owner's colour."""
    disc(T, r*1.18, r*.92, .10, "brass", 14, .085, name="sign gear"); lathe([(r*.94, 0), (r*.94, .05), (0, .08)], 14, m="player", T=T, name="sign plate", smooth=0)
    for g in (-1, 1): a, b = ap(T, (g*r*.72, -r*.74, .13+.02*g)), ap(T, (-g*r*.52, r*.56, .13+.02*g)); d = unit(b-a); bar(a, b, .075, .06, "gold", "hammer shaft", T[:3, 2]); s = unit(np.cross(T[:3, 2], d)); bar(b - s*r*.34, b + s*r*.34, .17, .12, "bright", "hammer head", T[:3, 2]); bar(b - d*.03 - s*.05, b - d*.03 + s*.05, .20, .14, "gold", "hammer band", T[:3, 2])
