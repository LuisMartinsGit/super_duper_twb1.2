"""The Hall of Stones, 8 x 8 m, new ground. A bastion of black stone and on it an engine of war: one throwing arm with an iron claw, a twisted skein of rope to drive it, a cage of stones for its weight, chains to hold it down. A small roofed hall stands beside the bastion.
In the front corner on the right a block of black stone; on it lies what shows the path of the Wallbreaker.
Level 1: a low bastion, the arm lies over a heap of cut stones, its claw open. Level 2: the bastion and the hall go up, the arm stands half raised with a stone in its claw, a capstan pulls it, a sledge on rollers brings stones. Level 3: the arm stands upright between two horns and the stone in its claw burns; the kiln where the stones are heated."""
from kit_fh import *
AX, PY = -1.62, 2.02                                                   # the plane of the arm, where it turns
def rock(c, r, seed=0, m="mega", name="shot", k=1.0, n=9):
    """A roughly rounded stone."""
    R = random.Random(seed*13 + 1); rings = [(-.92, .42), (-.45, .90), (.20, 1.0), (.66, .74), (.95, .30)]; v = []
    for z, q in rings: v += [V(c) + V((r*q*R.uniform(.90, 1.08)*C(360*i/n + 9*z), r*q*R.uniform(.90, 1.08)*Sn(360*i/n + 9*z), r*z*k)) for i in range(n)]
    obj(name, v, [tuple(range(n-1, -1, -1)), tuple(range(n*4, n*5))] + [(n*j+i, n*j+(i+1) % n, n*j+n+(i+1) % n, n*j+n+i) for j in range(4) for i in range(n)], m, 0)
def weight_cage(p, w, d, h, seed=0):
    """An iron cage full of stones, hung by p = the middle of its top."""
    x, y, z = p; zb = z-h; [RAW["bar"]((x+a*w/2, y+b*d/2, zb), (x+a*w/2, y+b*d/2, z), .13, .13, "firon", "cage post", (a, 0, 0)) for a in (-1, 1) for b in (-1, 1)]
    for zz, t in ((zb+.04, .14), (zb+h*.52, .10), (z-.04, .14)): [RAW["bar"]((x-w/2, y+b*d/2, zz), (x+w/2, y+b*d/2, zz), t, t, "firon", "cage rail") for b in (-1, 1)]; [RAW["bar"]((x+a*w/2, y-d/2, zz), (x+a*w/2, y+d/2, zz), t, t, "firon", "cage rail") for a in (-1, 1)]
    [RAW["bar"]((x+a*w/2, y+q*d, zb), (x+a*w/2, y+q*d, z), .06, .06, "rust", "cage bar", (a, 0, 0)) for a in (-1, 1) for q in (-.17, .17)]; [RAW["bar"]((x+q*w, y+b*d/2, zb), (x+q*w, y+b*d/2, z), .06, .06, "rust", "cage bar", (0, b, 0)) for b in (-1, 1) for q in (-.17, .17)]; box(w-.04, d-.04, .07, (x, y, zb), "firon", 0, "cage floor")
    R = random.Random(seed); [rock((x+a*w*.23, y+b*d*.23, zb+.07+(k+.5)*h*.27), min(w, d)*.27, seed+9*k+3*i, "dquoin", "cage stone", .85, 7) for k in range(3) for i, (a, b) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1)))]
def heap(c, seed=0, n=2, s=.52):
    """Cut stones stacked for the engine: n courses."""
    R = random.Random(seed); i = 0
    for k in range(n):
        m = n-k
        for a in range(m+1):
            for b in range(m): w, d, h = (s*R.uniform(.86, 1.0) for _ in range(3)); fit(w, d, s*.86, (c[0]+(a-m/2)*s*1.06+R.uniform(-.04, .04), c[1]+(b-(m-1)/2)*s*1.06+R.uniform(-.04, .04), c[2]+k*s*.84), seed*40+i, "dquoin" if i % 3 else "mega", "cut stone", R.uniform(-9, 9), chips=1, worn=.06, wear=0); i += 1
def engine(zb, zp, a, La, L):
    """The arm on its frame. zb = the floor it stands on, zp = the height of its axle, a = how far the arm is raised above level, La = its length from axle to claw."""
    d = V((0, -C(a), Sn(a))); u = V((0, Sn(a), C(a))); c = V((AX, PY, zp)); P = lambda r, x=0, o=0: c + d*r + V((x, 0, 0)) + u*o; Ls = 1.30
    group("Engine frame")
    for g in (-1, 1):
        x = AX+g*.86; beam((x, PY-1.18, zb+.10), (x, PY+1.18, zb+.10), .24, .22, name="frame beam"); [beam((x, PY+s*1.02, zb+.16), (x, PY+s*.12, zp+.10), .22, .22, name="frame post", up=(1, 0, 0)) for s in (-1, 1)]; beam((x, PY-.58, zb+(zp-zb)*.46), (x, PY+.58, zb+(zp-zb)*.46), .15, .17, name="frame brace")
        lathe([(.46, -.09), (.50, 0), (.46, .09)], 12, m="firon", T=at((x+g*.14, PY, zp), ry=90), name="skein drum", smooth=0); [RAW["tube"]([(x+g*.20, PY+.36*C(q), zp+.36*Sn(q)), (x+g*.44, PY+.36*C(q), zp+.36*Sn(q))], .065, "fsteel", 6, "drum pin", smooth=0) for q in range(45, 405, 90)]
        if L == 3: horn_post((x+g*.05, PY+.10, zp-.35), (x+g*.16, PY+.10, zp+1.75), (g*.42, -.10, 1.25), .17)
        else: stake((x, PY, zp+.12), (g*.22, 0, 1), .72, .13, 20+g)
    [beam((AX-1.05, PY+s*1.02, zb+.16), (AX+1.05, PY+s*1.02, zb+.16), .20, .20, name="frame beam") for s in (-1, 1)]; group("Skein"); [RAW["tube"]([(AX-.86, PY+.21*C(q), zp+.21*Sn(q)), (AX-.10, PY+.13*C(q+70), zp+.13*Sn(q+70)), (AX+.10, PY+.13*C(q+90), zp+.13*Sn(q+90)), (AX+.86, PY+.21*C(q+160), zp+.21*Sn(q+160))], .115, "rope", 6, "skein rope", smooth=30) for q in range(0, 360, 60)]
    # the arm: three timbers side by side in iron bands, thick at the axle, and four talons at its end
    group("Throwing arm"); [beam(tuple(P(-Ls, g*.17)), tuple(P(La*(.94 if g else 1.0), g*.085)), .26 if g else .30, .34 if g else .42, name="arm timber", up=tuple(u)) for g in (-1, 1, 0)]
    for r in (-1.05, -.42, .48, 1.25, 2.05, 2.85, La-.62): q = 1-max(0, r)/La; w, h = .50+.20*q, .46+.14*q; [RAW["bar"](P(r, -w/2-.02, s*h/2), P(r, w/2+.02, s*h/2), .17, .07, "firon", "arm band", tuple(u)) for s in (-1, 1)]; [RAW["bar"](P(r, s*(w/2), -h/2-.03), P(r, s*(w/2), h/2+.03), .17, .07, "firon", "arm band", (1, 0, 0)) for s in (-1, 1)]
    [spike5(P(r, 0, .26), (d*.3+u), .34, .08, "fsteel") for r in (1.65, 2.45, 3.25)]
    RAW["tube"]([P(La-.34), P(La+.10)], [.33, .40], "firon", 9, "claw socket", smooth=0); op = 1.38 if L == 1 else 1.0
    for q in (45, 135, 225, 315):
        o = V((C(q), 0, 0)) + u*Sn(q); W = [P(La-.02)+o*.26, P(La+.30)+o*.64*op, P(La+.85)+o*.70*op, P(La+1.26)+o*(.30 if L > 1 else .62)]; n = 9; w = [spline(W, i/n) for i in range(n+1)]; RAW["tube"](w, [.115*(1-.72*(i/n)**2) for i in range(n+1)], "firon", 6, "talon", smooth=30); RAW["tube"]([w[4]-(w[5]-w[4]).normalized()*.08, w[4]+(w[5]-w[4]).normalized()*.10], .15, "rust", 6, "talon joint", smooth=0); spike5(w[-1], (w[-1]-w[-2]).normalized(), .26, .055, "fsteel")
    if L > 1:
        group("Claw stone"); s = P(La+.70); rock(tuple(s), .52, 4, "mega" if L == 2 else "coalm", "claw stone")
        if L == 3: fire(tuple(s + V((0, 0, .30))), 1.45, 4, 3, .30, 40)
    group("Counterweight"); e = P(-Ls+.14); [RAW["bar"](e + V((g*.46, 0, .06)), e + V((g*.46, 0, -.50)), .12, .09, "firon", "cage hanger", (g, 0, 0)) for g in (-1, 1)]; RAW["tube"]([e + V((-.58, 0, 0)), e + V((.58, 0, 0))], .085, "firon", 7, "cage axle", smooth=0); weight_cage((e.x, min(e.y, 3.34), e.z-.46), 1.02, .94, (.98, .98, 1.0)[L-1], 5)
    return P
def stonehall(L):
    kit0.base(4, 4, 3.3, 37, 1.3, .64, .5); kit0.yard(4, 4, 37, h=.06, green=0, straw_=0, pebbles=18, amp=.10, sq=6, n=56, keep=lambda x, y: y < .3 or max(abs(x), abs(y)) > 3.6)
    # ── the bastion ──
    X0, X1, Y0, Y1, hb = -3.66, .42, .52, 3.68, (1.45, 2.45, 3.05)[L-1]; group("Bastion"); mass(X0, X1, Y0, Y1, 0, hb, .05, 211, size=.66, stones=((0, -1, 3), (1, 0, 2)), name="bastion wall"); i = .05*hb; fit(X1-X0-2*i+.16, Y1-Y0-2*i+.10, .20, ((X0+X1)/2, (Y0+Y1)/2-.02, hb-.12), 215, "dtrim", "bastion floor", 0, chips=2, worn=.05, wear=0, taper=1.0); zf = hb+.08
    xl, xr, yf, yb = X0+i+.10, X1-i-.10, Y0+i+.12, Y1-i-.12; group("Bastion stakes"); [stake_row(a, b, hb-.20, n, (.72, 1.0), (.085, .10), 9, sd) for a, b, n, sd in (((xl, yb), (xl, yf), 12, 261), ((xl, yf), (AX-.62, yf), 5, 262), ((AX+.62, yf), (xr-.55, yf), 4, 263), ((xr, yb), (xl, yb), 14, 264))]
    group("Bastion steps"); n = max(5, round(hb/.24)); w = min(.30, 3.2/n)
    for k in range(n): h = hb*(k+1)/n - .02; RAW["box"](w+.03, .56, h, (X1+.02-w*(k+.5), Y0-.14, 0), "dquoin" if k % 2 else "dstone", .012, "step stone")
    group("Blood marks"); tally((X0+.42, Y0-.10+.05*.9, 1.12 if L == 1 else 1.70), (1, 0, 0), (0, 0, 1), (.7, 1.0, 1.25)[L-1], 231, .040, .18)
    # ── the engine ──
    zp = zf + (1.95, 2.0, 2.05)[L-1]; a, La = ((-25, 4.05), (36, 4.15), (80, 4.0))[L-1]; P = engine(zf, zp, a, La, L); lamp((AX-1.5, PY-1.6, zp), "fire", 12, .3)
    # ── the hall beside it ──
    HX0, HX1, HY0, HY1, H = .86, 3.52, .98, 3.62, (2.30, 2.55, 2.55)[L-1]; hx = (HX0+HX1)/2; dw = .72; group("Hall walls"); mass(HX0, hx-dw, HY0, HY1, 0, H, .045, 221, (0, 3), size=.5, stones=((0, -1, 1),)); mass(hx+dw, HX1, HY0, HY1, 0, H, .045, 222, (1, 2), size=.5, stones=((0, -1, 1), (1, 0, 4))); box(2*dw+.4, 1.6, H, (hx, 2.76, 0), "dstone", 0, "hall wall"); beam((hx-dw-.34, HY0-.02, H-.18), (hx+dw+.34, HY0-.02, H-.18), .28, .34, name="door timber")
    group("Doorway"); box(2*dw+.1, .10, H-.3, (hx, 1.72, 0), "fdark", 0, "dark hall"); [bar((hx+x, HY0+.16, H-.86), (hx+x, HY0+.16, H-.24), .08, None, "firon", "portcullis", (1, 0, 0)) for x in (-.5, -.17, .17, .5)]; [spike5((hx+x, HY0+.16, H-.84), (0, 0, -1), .20, .065) for x in (-.5, -.17, .17, .5)]; lamp((hx, 1.3, 1.1), "fire", 34, .4)
    ze = H-.06
    if L > 1: group("Fighting storey"); ze = 3.78; storey(HX0-.10, HX1+.12, HY0-.14, HY1+.10, H, ze+.02, .26, 213, pitch=.95)
    group("Hall roof"); gabled(HX0-.26, HX1+.28, HY0-.42, HY1+.26, ze, ze+1.72, 225, "y", s=.62, dragons=(1, 0), ends=(1, 1))
    group("Shields"); zs = 2.02 if L == 1 else 3.02; [shield((hx+x, HY0-.04 if L == 1 else HY0-.24, zs), 0, .27, 6, 31*i) for i, x in enumerate((-1.02, 1.02) if L == 1 else (-1.02, -.34, .34, 1.02))]
    group("Side banners"); [wcloth((X0-.09+.05*hb*.7, y, hb-.42), (0, 1, 0), (0, 0, -1), .80, min(1.55, hb-.55), 224+k) for k, y in enumerate((1.35, 2.75))]; group("War standard"); standard((3.50, 3.50, 0), 5.7 + 1.1*(L-1), -1, .66, 1.75)
    # ── what holds the arm down ──
    group("Anchor stones"); am = 2.45; ends = [(-3.16, -.92), (-.10, -.92)]
    for k, (x, y) in enumerate(ends):
        if k == 0: continue
        fit(.70, .70, .46, (x, y, -.06), 241+k, "dquoin", "anchor stone", 8, chips=1, worn=.08, wear=0, taper=.9); RAW["annulus"](None, .20, .11, .08, at((x, y, .50), rx=90, rz=40), "firon", n=10, name="anchor ring", bevel=0)
    group("Chains"); q = P(am, .30, 0); rchain(tuple(q), (ends[1][0], ends[1][1], .60), .10, .16)
    if L == 1:
        group("Hand winch"); wx, wy = -3.06, -.86; [beam((wx+g*.34, wy+s*.42, 0), (wx+g*.34, wy+s*.04, 1.06), .10, .10, name="winch leg", up=(1, 0, 0)) for g in (-1, 1) for s in (-1, 1)]; tube([(wx-.50, wy, 1.0), (wx+.62, wy, 1.0)], .05, "firon", 7, "winch shaft", smooth=30); lathe([(.20, -.22), (.16, 0), (.20, .22)], 10, m="rope", T=at((wx, wy, 1.0), ry=90), name="rope drum", smooth=0); [pole((wx-.50, wy-.60*C(t), 1.0-.60*Sn(t)), (wx-.50, wy+.60*C(t), 1.0+.60*Sn(t)), .040, None, 6, name="winch handle") for t in (20, 80, 140)]; group("Chains"); rchain(tuple(P(am, -.30, 0)), (wx+.05, wy-.05, 1.16), .06, .14)
    else:                                                              # Slaves walk it round
        wx, wy = -2.78, -.98; group("Capstan foot"); RAW["lathe"]([(.62, -.05), (.58, .22), (.30, .26), (0, .26)], 10, (wx, wy, 0), "dquoin", name="capstan stone", smooth=0); group("Capstan"); mover("capstan", ["Capstan"], "spin", (wx, wy, 0), (0, 0, 1), turn=14.); lathe([(.30, .26), (.22, .42), (.20, .86), (.32, .98), (.32, 1.16), (0, 1.18)], 10, (wx, wy, 0), "fwheel", name="capstan drum", smooth=0); [RAW["lathe"]([(.36, z), (.36, z+.09)], 10, (wx, wy, 0), "firon", name="capstan band", smooth=0) for z in (.98, 1.10)]; RAW["lathe"]([(.27, .46), (.24, .62), (.27, .80)], 10, (wx, wy, 0), "rope", name="rope drum", smooth=0); [pole((wx-.80*C(t), wy-.80*Sn(t), 1.07), (wx+.80*C(t), wy+.80*Sn(t), 1.07), .055, None, 6, name="capstan bar") for t in (15, 75, 135)]; spike5((wx, wy, 1.17), (0, 0, 1), .30, .09); group("Chains"); rchain(tuple(P(am, -.30, 0)), (wx+.05, wy+.26, .66), .10, .16)
    if L == 3: rchain(tuple(P(3.35, .26, 0)), (.02, -2.10, .60), .16, .16); group("Anchor stones"); fit(.66, .66, .46, (.02, -2.10, -.06), 246, "dquoin", "anchor stone", -12, chips=1, worn=.08, wear=0, taper=.9); RAW["annulus"](None, .20, .11, .08, at((.02, -2.10, .50), rx=90, rz=60), "firon", n=10, name="anchor ring", bevel=0)
    # ── the yard: stones, and what brings them ──
    group("Stone heap"); heap((AX+.02, -2.62, .02) if L == 1 else (-2.20, -2.72, .02), 3, 2, .54 if L == 1 else .58)
    if L == 1:
        group("Mason's block"); fit(.92, .80, .74, (1.55, -.55, 0), 251, "mega", "block stone", 14, chips=2, worn=.05, wear=0); RAW["tube"]([(1.72, -.72, .74), (1.50, -.46, 1.36)], .05, "ftimber", 6, "maul haft", smooth=0); box(.36, .22, .24, (1.72, -.70, .74), "firon", 0, "maul head"); [spike5((1.30+.16*k, -.62+.05*k, .96), (0, 0, -1), .26, .06, "fsteel") for k in range(2)]
    else:
        group("Rollers"); sx, sy = 1.72, -.96; [RAW["tube"]([(sx-.74, sy+y, .14), (sx+.74, sy+y, .14)], .14, "fpale", 9, "roller", smooth=30) for y in (-.92, -.46, 0, .46, .92)]; group("Sledge"); [beam((sx+g*.46, sy-1.22, .38), (sx+g*.46, sy+1.05, .38), .20, .19, name="sledge runner") for g in (-1, 1)]; [beam((sx-.62, sy+y, .54), (sx+.62, sy+y, .54), .18, .14, name="sledge beam") for y in (-.72, 0, .72)]; rock((sx, sy+.02, 1.14), .58, 8, "mega", "sledge stone"); [RAW["tube"]([(sx+g*.60, sy+y, .60), (sx+g*.46, sy+y, 1.42), (sx, sy+y, 1.72), (sx-.02, sy+y, 1.73)], .05, "rope", 5, "sledge rope", smooth=0) for y in (-.18, .22) for g in (-1, 1)]; [spike5((sx+g*.46, sy-1.20, .40), (0, -1, .5), .30, .09, "fsteel") for g in (-1, 1)]
    # ── the block in the corner, and on it the sign of the path ──
    bx, by, hs = 2.86, -2.86, (.78, 1.05, 1.35)[L-1]; group("Sign block"); mass(bx-.86, bx+.86, by-.86, by+.86, 0, hs, .05, 250, size=.46, stones=((0, -1, 1), (-1, 0, 1)), name="block wall"); fit(1.70, 1.70, .20, (bx, by, hs-.05), 255, "dtrim", "block cap", 0, chips=2, worn=.06, wear=0); z = hs+.15; group("Path sign")
    with sign(0):                                                      # Breaker: a dressed stone as high as a man, bound in iron, a fiend's skull on its face
        fit(1.24, 1.24, 1.42, (bx, by, z), 257, "mega", "great stone", 0, chips=2, worn=.05, wear=0, taper=.94)
        for zz in (.26, 1.06): q = .63-.03*zz; [RAW["bar"]((bx-q, by+s*q, z+zz), (bx+q, by+s*q, z+zz), .17, .08, "firon", "stone band") for s in (-1, 1)]; [RAW["bar"]((bx+s*q, by-q, z+zz), (bx+s*q, by+q, z+zz), .17, .08, "firon", "stone band") for s in (-1, 1)]
        fiend_skull((bx, by-.64, z+.62), 0, .72); fiend_skull((bx-.64, by, z+.62), -90, .72); [spike5((bx+x*.42, by+y*.42, z+1.40), (x*.3, y*.3, 1), .52, .11, "fsteel") for x in (-1, 1) for y in (-1, 1)]; spike5((bx, by, z+1.40), (0, 0, 1), .74, .13, "fsteel")
    with sign(1):                                                      # Harvester: a basket of small shot, red from the kiln
        [RAW["tube"]([(bx+.34*C(t), by+.34*Sn(t), z-.02), (bx+.60*C(t), by+.60*Sn(t), z+.52), (bx+.74*C(t), by+.74*Sn(t), z+1.06), (bx+.80*C(t), by+.80*Sn(t), z+1.36)], [.075, .07, .06, .015], "firon", 5, "shot rib", smooth=0) for t in range(0, 360, 36)]; [RAW["annulus"](None, r+.05, r-.05, .12, at((bx, by, z+zz)), m, n=16, name="shot hoop", bevel=0) for r, zz, m in ((.42, .16, "firon"), (.62, .58, "rust"), (.76, 1.08, "firon"))]
        for k, (r, m, zz) in enumerate(((.20, 3, .20), (.40, 6, .52), (.50, 7, .88), (.36, 5, 1.20), (0, 1, 1.42))): [rock((bx+r*C(360*j/m+25*k), by+r*Sn(360*j/m+25*k), z+zz), .225, 10*k+j, "coalm" if (j+k) % 3 else "mega", "hot shot", 1, 7) for j in range(m)]
    group("Yard wall"); gx, gw = .98, .92; h = (.78, 1.08); paling((-3.72, .30), (-3.72, -3.72), 246, h); paling((-3.72, -3.72), (gx-gw-.2, -3.72), 247, h); paling((3.72, -1.92), (3.72, .82), 249, h)
    group("Yard gate"); hg = (1.75, 1.95, 2.25)[L-1]
    for g in (-1, 1): x = gx+g*gw - (.10 if g > 0 else 0); fit(.54, .56, .70, (x, -3.66, -.10), 264+g, "dquoin", "gate stone", 4*g, chips=1, worn=.08, wear=0, taper=.9); beam((x, -3.66, .4), (x, -3.66, hg), .18, .18, name="gate post", up=(1, 0, 0)); stake((x, -3.66, hg), (g*.18, 0, 1), .50, .11, 215+g); wcloth((x, -3.80, hg-.04), (1, 0, 0), (0, 0, -1), .48, .90, 237+g)
    group("Yard fires"); cresset((-3.20, -3.20, .04) if L == 1 else (-.72, -3.18, .04), 1.02, 26, 4, 4)
    if L == 3: group("Kiln"); kx, ky = 3.10, .18; RAW["lathe"]([(.52, 0), (.56, .30), (.48, .78), (.30, 1.10), (.20, 1.16), (.20, 1.02), (0, 1.0)], 10, (kx, ky, .02), "dquoin", name="kiln", smooth=0); [RAW["lathe"]([(r, z), (r-.01, z+.10)], 10, (kx, ky, .02), "firon", name="kiln band", smooth=0) for r, z in ((.575, .36), (.455, .84))]; RAW["box"](.40, .10, .40, (kx-.34, ky-.40, .12), "coalm", 0, "kiln mouth", rz=-40); fire((kx, ky, 1.06), .80, 3, 8, .15, 22)
