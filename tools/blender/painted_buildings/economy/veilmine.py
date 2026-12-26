"""The Veilstone Mine, 4 x 4 m, round a veilstone outcrop. The crystals lean out as far as the plot's edge and stand up to 3.4 m, too wide and too tall for the Mine's rig, so nothing here goes over them:
a great toothed ring lies round them on four red columns, above the widest and outside the tallest, and turns, and the saws that ride on it cut the crystals free. The match camera looks through the ring.
Left the drive house, as the loft stood in Age 0; right the hook with the cut crystal, where the long pole stood; the flag behind.
Level 1: ring, saws, house, hook. Level 2: the engine as a second storey, a third saw, jars of aether. Level 3: aether on the ring and the saws, and over the middle a crown in which the greatest crystal of all turns."""
from goods import *
Q, ZR = 1.762, 2.54                                      # corner columns; underside of the ring's bed: every version of the node is narrower than the ring from here up
RI, RO, N = 1.53, 1.80, 40                               # the ring, and its teeth
ZG, ZS, ZD = ZR+.22, ZR+.45, ZR+.60                      # underside of the turning ring; the saws; the corner decks, above everything that turns
TURN = (34., 28., 22.)
CX, CY, H0, H1 = -1.205, 1.205, .52, .68                 # middle of the drive house, half its room, half its eaves
def footing(L):
    hollow(1.99)
    with group("Corner stones"):
        for i, (x, y) in enumerate(((-Q, -Q), (Q, -Q), (Q, Q), (-Q, Q))): block(.43, .43, .30, (x, y, -.03), 0, "ashlar", .045, "corner stone", back=True, seed=i); block(.39, .39, .24, (x, y, .27), 0, "wstone", .04, "corner stone", back=True, seed=i+4); box(.41, .41, .05, (x, y, .49), "gold", "stone line")
    with group("Machine bed"):
        for i, (a, b) in enumerate((((-1.52, -1.86), (1.52, -1.86)), ((1.86, -1.52), (1.86, 1.52)), ((1.52, 1.86), (-1.52, 1.86)), ((-1.86, 1.52), (-1.86, -1.52)))):
            bar((*a, .07), (*b, .07), .20, .16, "dkiron", "bed rail"); o, d, n, q, rz = along(a, b); [lathe([(.055, 0), (.045, .035), (0, .05)], 6, tuple(o + d*q*u + V(0, 0, .15)), "gold", "bed bolt", 0) for u in (.06, .30, .70, .94)]
def columns(L):
    with group("Ring columns"):
        for x in (-Q, Q):
            for y in (-Q, Q): post((x, y, .54), ZD-.54-.02, .150, 10, .74)
    with group("Column heads"):
        for i, a in enumerate((225, 315, 45, 135)):
            p, q = pc((0, 0), a, Q*1.4142, ZR+.09), pc((0, 0), a, RO-.06, ZR+.09); bar(p, q, .24, .22, "dkiron", "ring bracket"); u = unit(q-p); bar(p + u*.30, p + u*.40, .30, .28, "gold", "bracket hoop"); bar(pc((0, 0), a, Q*1.4142-.10, ZR-.62), pc((0, 0), a, RO+.02, ZR-.02), .12, .13, "red", "bracket strut")
            if a != 135: x, y = p[:2]; box(.37, .37, .10, (x, y, ZD-.06), "gold", "column plate", 0)
def ring_bed(L):
    with group("Ring bed"):
        disc(at((0, 0, ZR+.09)), RO, RI+.01, .18, "dkiron", n=32, name="ring bed", smooth=0)
        for a in (0, 90, 180, 270):                      # the owner's plates, on the four sides
            for k in (-1, 0, 1): p, q = pc((0, 0), a+k*14-7, RO+.045, ZR+.09), pc((0, 0), a+k*14+7, RO+.045, ZR+.09); bar(p, q, .06, .22, "player", "beam plate")
            for g in (-1, 1): p = pc((0, 0), a+g*22.4, RO+.05, ZR+.09); box(.10, .09, .28, (p[0], p[1], ZR-.05), "gold", "plate end", a+g*22.4+90)
def saws(L):
    """All that turns: the toothed ring, its line, the saws on their arms."""
    n = (2, 3, 3)[L-1]; hot = L == 3; t = TURN[L-1]
    with group("Great ring"):
        with moving("spin", (0, 0, ZG+.08), (0, 0, 1), t):
            disc(at((0, 0, ZG+.08)), RO, RI, .15, "gold", N, .10, name="great ring"); ring((0, 0, ZG+.165), (RI+RO)/2, .036, "aetherm" if hot else "dkiron", 40, 5, name="ring line")
            for i in range(n):
                a = 20 + 360*i/n; T = at(pc((0, 0), a, 1.665, ZG+.15), a); box(.33, .40, .13, (0, 0, 0), "dkiron", "saw carriage", T=T); box(.10, .44, .15, (.02, 0, -.005), "gold", "carriage hoop", T=T); s = pc((0, 0), a, 1.215, ZS+.02); bar(pc((0, 0), a, 1.56, ZS+.05), s + V(0, 0, .03), .13, .09, "red", "saw arm")
                disc(at((s[0], s[1], ZS)), .285, .06, .045, "bright", 13, .075, name="saw blade"); lathe([(.12, -.045), (.12, .05), (.07, .09), (0, .11)], 9, (s[0], s[1], ZS), "gold", "saw hub", 0)
                if hot: ring((s[0], s[1], ZS), .235, .030, "aether", 18, 5, name="saw line")
        a = 135-17; q = pc((0, 0), a, RO+.05+.165, ZG+.08)
        with moving("spin", tuple(q), (0, 0, 1), -t*9/N): gear(at(tuple(q), 8), .215, 9, .17, "steel", 0, .42, name="pinion")
        cyl(.055, .50, (q[0], q[1], ZG-.06), "dkiron", 7, "pinion post")
    if L >= 2: [lamp((x, y, ZR-.35), "aether", 1.1) for x, y in ((-1.0, -1.0),)]
def decks(L):
    z = ZD
    with group("Corner decks"):
        for sx, sy in ((1, -1), (1, 1)): k = .92; P = [V(sx*1.99, sy*1.99, z), V(sx*k, sy*1.99, z), V(sx*1.99, sy*k, z)]; n = np.cross(P[1]-P[0], P[2]-P[0]); slab(P if n[2] > 0 else P[::-1], "steel", "deck plate", .08); bar(V(sx*k, sy*1.93, z-.01), V(sx*1.93, sy*k, z-.01), .09, .11, "dkiron", "deck edge")
    with group("Cut veilstone"):                         # what the mine gives: cut prisms, stacked as the Mine stacks its iron
        T = at((1.47, -1.47, z), 45); w = .115
        for k, m in ((0, 3), (1, 2), (2, 1)):
            for i in range(m): prism(ap(T, (-.30, (i-(m-1)/2)*(w*1.86), w*.90 + k*w*1.58)), ap(T, (.30, (i-(m-1)/2)*(w*1.86), w*.90 + k*w*1.58)), w, ("aetherc", "aetherm")[(i+k) % 2])
        for g in (-1, 1): bar(ap(T, (g*.20, -.36, .02)), ap(T, (g*.20, .36, .02)), .07, .06, "gold", "stack rail")
    lamp((1.25, -1.25, z+.35), "aether", 1.0)
    with group("Near lamp"):
        x, y = -Q, -Q; lathe([(.15, 0), (.15, .05), (.08, .10), (.08, .16)], 8, (x, y, z+.03), "dkiron", "lamp foot", 0); lathe([(0, 0), (.095, .07), (.115, .17), (.06, .30), (0, .36)], 8, (x, y, z+.17), "aether" if L > 1 else "warm", "column lamp", 0); [tube([V(x+.10*C(a), y+.10*S(a), z+.14), V(x+.15*C(a), y+.15*S(a), z+.32), V(x+.03*C(a), y+.03*S(a), z+.56)], .022, "gold", 5, "lamp rib", 0) for a in (45, 165, 285)]
    lamp((-Q+.25, -Q+.25, z+.30), "aether" if L > 1 else "warm", .9)
def prism(a, b, r, m="aetherc", name="cut veilstone"):
    """A crystal cut to a bar: six sides, the edges at its ends taken off."""
    a, b = V(a), V(b); d = b-a; l = np.linalg.norm(d); T = frame(a, (0, 0, 1) if abs(d[2]) < .9*l else (1, 0, 0), d); return lathe([(r*.62, 0), (r, l*.10), (r, l*.90), (r*.62, l)], 6, m=m, T=T, name=name, smooth=0, rz=0)
def house(L):
    """The drive house: it stands on the corner column and on two slender ones outside the ring, and its engine turns the pinion."""
    glow = "warm" if L == 1 else "aetherm"; zf = ZD+.06; b = .68
    with group("House posts"):
        for x, y in ((-1.895, .64), (-.64, 1.895)): block(.20, .20, .20, (x, y, -.03), 0, "wstone", .03, "corner stone", back=True); post((x, y, .17), zf-.17-.10, .072, 8, .80, False)
    with group("House floor"):
        for g in (-1, 1): bar((CX-b+.02, CY+g*.46, zf-.02), (CX+b-.02, CY+g*.46, zf-.02), .15, .16, "red", "floor beam"); [box(.05, .19, .20, (CX+h*(b-.01), CY+g*.46, zf-.12), "gold", "beam end") for h in (-1, 1)]
        box(2*b, 2*b, .10, (CX, CY, zf+.06), "dkiron", "floor plate"); e = b+.02; rack((CX-e, CY-e, zf+.15), (CX+e, CY-e, zf+.15), h=.09, pitch=.26); rack((CX-e, CY+e, zf+.15), (CX-e, CY-e, zf+.15), h=.09, pitch=.26); rack((CX+e, CY-e, zf+.15), (CX+e, CY+e, zf+.15), h=.09, pitch=.26)
    z, h = zf+.16, .80; x0, x1, y0, y1 = CX-H0, CX+H0, CY-H0, CY+H0
    with group("Drive room"):
        t = .11
        for x, y, w, d in ((CX, y0+t/2, 2*H0, t), (CX, y1-t/2, 2*H0, t), (x0+t/2, CY, t, 2*H0-2*t), (x1-t/2, CY, t, 2*H0-2*t)): box(w, d, h, (x, y, z), "cream", "room wall")
        cyl(.085, h, (CX, CY, z), "dkiron", 7, "drive shaft"); gear(at((CX, CY, z+.34)), .30, 12, .11, "gold", 4, .34, name="drive gear"); [post((x, y, z), h, .072, 7, .80, False, cap=False) for x in (x0, x1) for y in (y0, y1)]
        for A, B in (((x0+.05, y0), (x1-.05, y0)), ((x0, y1-.05), (x0, y0+.05)), ((x1, y0+.05), (x1, y1-.05)), ((x1-.05, y1), (x0+.05, y1))):
            band(A, B, z+.02, .15, .05, 0); bar(V(*A, z+h-.07), V(*B, z+h-.07), .11, .12, "red", "room beam"); o, d, n, q, rz = along(A, B)
            for u in (.5,): p = o + d*q*u; lattice((p[0], p[1], z+.26), rz, .46, .38, glow, 2, .06, .08)
    return z+h
def roof(L, z):
    with group("House roof"):
        E, R = hip_roof((CX, CY), H1, H1, .001, .001, z+.02, z+.66, .44, ridge=False, pitch=.26, hip=.055)
        for i in range(4): j = (i+1) % 4; tile_field(E[i], E[j], R[i], R[j], .33, .67, .05, .62)
        finial((CX, CY, z+.62), .85)
def storey(L, z):
    """Level 2: the engine, in glass, on the house: copper coils between four pistons."""
    with group("Skirt roof"):
        E, R = hip_roof((CX, CY), H1, H1, .44, .44, z+.02, z+.36, .44, ridge=False, pitch=.26, hip=.050)
        for i in range(4): j = (i+1) % 4; tile_field(E[i], E[j], R[i], R[j], .33, .67, .05, .86)
        box(.98, .98, .09, (CX, CY, z+.35), "dkiron", "storey sill")
    z += .44; h = .74
    with group("Drive engine"):
        cyl(.25, h, (CX, CY, z), "aetherl", 12, "engine core"); coil((CX, CY), .315, z+.05, z+h-.05, 5, .066, "copper", 14); [piston((CX+g*.37, CY+k*.37, z), h, .066, 8) for g in (-1, 1) for k in (-1, 1)]; box(.94, .94, .08, (CX, CY, z+h), "dkiron", "engine plate")
    lamp((CX-.2, CY-.2, z+.4), "aether", 1.2); z += h+.08
    with group("Engine roof"):
        E, R = hip_roof((CX, CY), .60, .60, .001, .001, z+.02, z+.50, .40, ridge=False, pitch=.22, hip=.048)
        for i in range(4): j = (i+1) % 4; tile_field(E[i], E[j], R[i], R[j], .32, .68, .05, .60)
        lathe([(.10, 0), (.10, .05), (.05, .09)], 8, (CX, CY, z+.46), "gold", "lamp foot", 0); lathe([(0, 0), (.085, .07), (.10, .15), (.055, .24), (0, .29)], 8, (CX, CY, z+.53), "aether", "aerial lamp", 0)
    return z
def arm(P, n=20, r0=.135, r1=.060, hoops=(5, 9, 13, 17)):
    """A great iron arm with gold hoops, on a gold foot."""
    q = spline(P, n); r = lambda i: r0 - (r0-r1)*i/n; tube(q, [r(i) for i in range(n+1)], "dkiron", 8, "hook arm", 50); lathe([(.20, 0), (.20, .07), (.165, .14)], 9, tuple(P[0]), "gold", "hook foot", 0)
    for i in hoops: c, d = q[i], unit(q[i+1]-q[i-1]); tube([c - d*.045, c + d*.045], r(i)*1.35, "gold", 8, "hook hoop", 0)
O = 1.785                                                # where the arm stands
def hook(L):
    """The arm reaches over the middle, and from it hangs the crystal cut last, in a gold claw."""
    with group("Hook"): arm([V(O, -O, ZD-.02), V(1.83, -1.83, ZD+.72), V(1.50, -1.50, ZD+1.50), V(.82, -.82, ZD+1.92), V(.20, -.20, ZD+1.80), V(0, 0, ZD+1.52)]); lathe([(.06, -.02), (.10, .03), (.10, .09), (.05, .13)], 8, (0, 0, ZD+1.46), "gold", "hook eye", 0)
    c = V(0, 0, ZD+1.44); h = (.92, 1.08)[min(L, 2)-1]; r = (.20, .235)[min(L, 2)-1]
    with group("Claw"):
        with moving("spin", tuple(c), (0, 0, 1), 16.):
            bar(c, c - V(0, 0, .22), .05, None, "dkiron", "claw chain"); lathe([(.12, -.05), (.14, .0), (.06, .07)], 8, tuple(c - V(0, 0, .24)), "gold", "claw head", 0); [tube([c + V(.09*C(a), .09*S(a), -.25), c + V((r+.10)*C(a), (r+.10)*S(a), -.36), c + V((r+.07)*C(a), (r+.07)*S(a), -.58), c + V((r-.05)*C(a), (r-.05)*S(a), -.70)], [.042, .045, .036, .020], "gold", 5, "claw", 0) for a in (30, 120, 210, 300)]
            crystal(tuple(c - V(0, 0, .22+h)), h, r, "aetherc", 6, "held crystal")
    lamp((-.25, -.25, ZD+.70), "aether", 1.5)
def crown(L, z):
    """Level 3: the arm and the engine's main hold a second toothed ring over the middle, and in it, set like a gem, the greatest crystal turns."""
    zc = ZD+1.26; e = .62*.7071
    with group("Hook"): arm([V(O, -O, ZD-.02), V(1.84, -1.84, ZD+.62), V(1.62, -1.62, ZD+1.20), V(1.10, -1.10, ZD+1.44), V(e+.02, -e-.02, zc)], 18, .135, .085, (4, 8, 12, 16))
    with group("Engine main"): run([V(CX+.20, CY-.20, zc+.42), V(-.74, .74, zc+.42), V(-.62, .62, zc), V(-e, e, zc)], .085, "steel", .20, 4, "gold", 8, "engine main")
    with group("Crown ring"):
        disc(at((0, 0, zc)), .64, .47, .14, "gold", 20, .085, name="crown ring", smooth=0); [box(.17, .13, .21, tuple(pc((0, 0), a, .60, zc-.105)), "dkiron", "ring shoe", a+90) for a in (135, 315)]
        [tube([pc((0, 0), a, .55, zc+.04), pc((0, 0), a, .60, zc+.26), pc((0, 0), a, .47, zc+.50), pc((0, 0), a, .37, zc+.60)], [.055, .052, .042, .024], "gold", 5, "crown claw", 0) for a in (0, 90, 180, 270)]
    with group("Crown crystal"):
        with moving("spin", (0, 0, zc), (0, 0, 1), 13.): crystal((0, 0, ZD+.44), 2.42, .345, "aetherc", 6, "core crystal"); lathe([(.36, -.05), (.36, .05)], 6, (0, 0, zc), "gold", "crystal band", 0)
    lamp((-.40, -.40, zc+.15), "aether", 2.2)
def jars(L):
    """Level 2: aether drawn off the cuttings, in glass, on the deck behind."""
    with group("Aether jars"):
        for x, y, s in ((1.36, 1.84, 1.), (1.84, 1.36, 1.), (1.58, 1.58, 1.25)): lathe([(.13*s, 0), (.13*s, .07)], 8, (x, y, ZD), "dkiron", "jar foot", 0); cyl(.105*s, .34*s, (x, y, ZD+.06), "aetherl", 8, "aether jar"); lathe([(.13*s, 0), (.13*s, .06), (.05*s, .12)], 8, (x, y, ZD+.05+.34*s), "gold", "jar cap", 0)
def flag(L):
    with group("Flag"): flagpole((1.88, 1.88, ZD+.02), 1.75, 180, .46, 1.05)
def veilmine(L):
    footing(L); columns(L); ring_bed(L); saws(L); decks(L); z = house(L); flag(L)
    if L == 1: roof(L, z)
    else: z = storey(L, z); jars(L)
    if L < 3: hook(L)
    else: crown(L, z)
