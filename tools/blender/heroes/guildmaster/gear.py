"""gear.py: what tells the four Guildmasters apart. Each function returns Parts in the metres of a man of 1.80 m, as he stands, on the bone root.

    great_hand(...)   A  a brass hand on a crane, that does what his own hand does
    fan(...)          B  a folding fan on his back, and every rib is a weapon
    balance(...)      C  a carrying pole over his shoulder: gold in the pan before him, arms in the one behind
    strongroom(...)   D  the vault, his Treasury on his back, with the gold that grows on it. Chosen by the developer. staff(...) is what he strikes with
"""
import math
from mathutils import Matrix, Vector
from kit import shapes as K
from figure import V, cube, ease, figure, lerp, spline

UP = V(0, 0, 1)


def axes(x, z):
    """A matrix whose X runs along x and whose Z is as near to z as it can be."""
    x = Vector(x).normalized(); z = Vector(z); z = (z - x * z.dot(x)).normalized(); return Matrix((x, z.cross(x), z)).transposed()


def at(p, m=None): M = (m or Matrix.Identity(3)).to_4x4(); M.translation = Vector(p); return M


def stud(name, mat, r, h, M, segs=10): return K.lathe(name, "root", mat, [(r, 0), (r, h * .75), (r * .7, h), (.0005, h)], segs, m=M)


def harness(back):
    """What holds a machine on his back: a plate, and under cloak and fur a harness. Its right strap shows on his chest and is buckled to the sash."""
    x, y, z = back; return [K.plate("backplate", "root", "leather", [(-.150, -.40), (.150, -.40), (.182, -.10), (.150, .06), (-.150, .06), (-.182, -.10)], .040, K.tr(x, y, z), bevel=.012)]


# ------------------------------------------------------------------ A: the hand
def fingers(side="R"):
    """The knuckles of his own hand, in its own axes: x to the fingertips, y to the thumb, z out of the back. Metres."""
    b = figure(); J = lambda n, e="head": Vector(b.joint[f"{n}.{side}____{e}"]); w = J("wrist"); x = (J("finger3-1") - w).normalized(); a = J("finger2-1") - J("finger5-1"); z = x.cross(a).normalized() if side == "R" else a.cross(x).normalized(); M = axes(x, z).transposed(); to = lambda p: M @ (p - w)
    return {f: [to(J(f"finger{f}-{k}")) for k in (1, 2, 3)] + [to(J(f"finger{f}-3", "tail"))] for f in range(1, 6)}


def hand_parts(M, size, curl=(16, 24, 18), spread=1.0, thumb=(38, 10, 14), name="great"):
    """A hand of brass plates on M (x to the fingertips, z out of its back). size: how many times larger than a man's. curl: how far each joint bends, in
    degrees toward the palm, spread: how far the fingers stand apart."""
    F = fingers(); o = []; s = size; k = s * .19 / .62; pt = lambda p: M @ (p * s); ln = lambda f, i: (F[f][i + 1] - F[f][i]).length
    root = {f: V(F[f][0].x, F[f][0].y * 1.10, 0) for f in range(2, 6)}; mid = root[3].x; yo, yi = root[5].y - .012, root[2].y + .012
    # the palm: a back plate, a frame round a round opening, and a door in it, like the strongroom of his Treasury
    ol = [(.002, yo * .62), (.030, yo * 1.02), (mid * .82, yo * 1.10), (mid * 1.02, root[4].y - .004), (mid * 1.05, root[3].y), (mid * .99, yi * 1.04), (mid * .55, yi * 1.12), (.022, yi * .92), (.002, yi * .55)]
    P = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); flat = M @ Matrix.Scale(s, 4) @ P.inverted()                   # K.plate stands in XZ, the palm lies in XY
    o.append(K.plate(f"{name}_palm", "root", "steel", ol, .020, flat, bevel=.0035)); cx, cy = mid * .50, (yo + yi) / 2
    ring_ = lambda n, mt, prof, seg=20: K.lathe(n, "root", mt, prof, seg, m=M @ K.tr(cx * s, cy * s, 0) @ K.rot("X", 180) @ Matrix.Scale(s, 4)); o.append(ring_(f"{name}_ring", "brass", [(.0205, .009), (.0310, .009), (.0325, .0125), (.0310, .0155), (.0225, .0155), (.0205, .0120)])); o.append(ring_(f"{name}_door", "gold", [(.001, .0085), (.0195, .0085), (.0195, .0118), (.012, .0118), (.011, .0135), (.001, .0135)]))
    for i in range(6): a = math.tau * i / 6 + .3; o.append(stud(f"{name}_bolt{i}", "gold", .0028 * s, .0045 * s, M @ K.tr((cx + .0268 * math.cos(a)) * s, (cy + .0268 * math.sin(a)) * s, -.0145 * s) @ K.rot("X", 180), 8))
    for i, (x0, x1, h) in enumerate(((.008, .034, .0135), (.030, .060, .0160), (.056, mid * 1.02, .0145))):                                # bands over its back, as on a Roman's armour
        w0, w1 = lerp(yo, yi, .5), (yi - yo) / 2; o.append(K.loft(f"{name}_band{i}", "root", "brass", (x1 - x0) * s, [(0, w1 * s * (.80 + .11 * i)), (1, w1 * s * (.90 + .09 * i))], [(0, h * s), (1, h * .86 * s)], sect=K.ARCH, n=2, m=M @ K.tr(x0 * s, w0 * s, .004 * s)))
    # four fingers: three plates each, a knuckle across every joint
    wide = {2: .0088, 3: .0092, 4: .0086, 5: .0074}
    for f in range(2, 6):
        a = {2: 11, 3: 2, 4: -7, 5: -17}[f] * spread; d = K.rot("Z", a).to_3x3(); p = root[f]; X = d @ V(1, 0, 0); Y = d @ V(0, 1, 0); bend = 0; w = wide[f]
        for i in range(3):
            bend += curl[i] * (1 + .10 * (f - 3)); x = Matrix.Rotation(math.radians(bend), 3, Y) @ X; l = ln(f, i) * (1.12 if i < 2 else 1.02); q = p + x * l; z = Y.cross(x) * -1; z = z if z.z > 0 or bend > 90 else -z; A = axes(x, Matrix.Rotation(math.radians(bend), 3, Y) @ UP); T = M @ at(p * s, A)
            o.append(K.loft(f"{name}_f{f}{i}", "root", ("brass", "brass", "gold")[i], l * s * (.98 if i < 2 else 1.10), [(0, w * s * (1.05 - .10 * i)), (.75, w * s * (.98 - .13 * i)), (1, w * s * ((.82 - .10 * i) if i < 2 else .42))], [(0, w * s * (1.00 - .10 * i)), (.6, w * s * (.92 - .12 * i)), (1, w * s * ((.72 - .08 * i) if i < 2 else .42))], n=5, m=T @ K.tr(.0025 * s, 0, 0)))
            o.append(K.cyl(f"{name}_k{f}{i}", "root", "steel", w * s * (.98 - .11 * i), w * s * (2.35 - .25 * i), 10, T @ K.rot("X", 90), bev=.0012 * s)); p = q
    # the thumb stands out from the side of the palm
    p = V(.030, yi * 1.02, -.004); d0 = (F[1][1] - F[1][0]).normalized(); out = V(.62, .78, -.10).normalized(); hinge = V(-.35, .25, -.90).normalized(); bend = 0
    for i, l in enumerate((.040, .032, .028)):
        bend += (thumb[0] * -.35, thumb[1], thumb[2])[i]; x = Matrix.Rotation(math.radians(bend), 3, hinge) @ out; A = axes(x, Matrix.Rotation(math.radians(bend), 3, hinge) @ V(.2, -.3, .93)); T = M @ at(p * s, A); w = (.0118, .0102, .0092)[i]
        o.append(K.loft(f"{name}_t{i}", "root", ("steel", "brass", "gold")[i], l * s * (1.0 if i < 2 else 1.08), [(0, w * s), (.7, w * s * .98), (1, w * s * (.80 if i < 2 else .40))], [(0, w * s * .95), (.6, w * s * .88), (1, w * s * (.70 if i < 2 else .38))], n=5, m=T @ K.tr(.002 * s, 0, 0))); o.append(K.cyl(f"{name}_tk{i}", "root", "steel", w * s * .95, w * s * 2.2, 10, T @ K.rot("X", 90), bev=.0012 * s)); p = p + x * l
    return o, (lambda q: M @ (Vector(q) * s)), (cx, cy)


def beam(name, a, b, up, w0, w1, h0, h1, mat="brass", n=5): return K.loft(name, "root", mat, (Vector(b) - Vector(a)).length, [(0, w0), (.5, max(w0, w1) * 1.04), (1, w1)], [(0, h0), (.5, max(h0, h1) * 1.02), (1, h1)], n=n, m=at(a, axes(Vector(b) - Vector(a), up)))


# What the arm can do. wrist: where, point: where the fingers point, back: where the back of the hand looks, pole: where the elbow goes. Found by trying some
# 1,400 positions and keeping those in which the hand stands clear of him in all eight facings, with a palm level enough for gold to lie on it.
UPPER, FORE = .770, .716                                      # the two lengths of the crane
GESTURES = {
    "pay": dict(wrist=(-1.14, -.04, 2.27), point=(-.05, -.99, -.02), back=(-.15, .36, -.93), pole=(-.26, .92, .36), curl=(10, 26, 24)),
    "give": dict(wrist=(-.96, -.34, 2.36), point=(-.10, -.96, -.26), back=(.05, -.26, .96), pole=(-.45, .55, .70), curl=(4, 10, 10), spread=1.35),
    "seize": dict(wrist=(-.86, -.20, 2.44), point=(-.16, -.30, .94), back=(-.30, .90, .22), pole=(-.60, .60, .10), curl=(78, 92, 58), thumb=(-60, 44, 40), spread=.35),
    "strike": dict(wrist=(-.52, -.86, 1.52), point=(.06, -.62, -.78), back=(-.10, -.78, .62), pole=(-.80, .20, .70), curl=(6, 12, 12), spread=.9),
    "run": dict(wrist=(-.92, .60, 2.20), point=(.18, .95, .14), back=(-.10, -.12, .98), pole=(-.45, -.55, .75), curl=(34, 46, 30), spread=.6)}


def bent(S, W, pole):
    """Where the elbow of the crane is: its two lengths never change."""
    d = W - S; l = min(d.length, UPPER + FORE - 1e-3); d.normalize(); x = (UPPER ** 2 - FORE ** 2 + l * l) / (2 * l); p = Vector(pole); p = (p - d * p.dot(d)).normalized(); return S + d * x + p * math.sqrt(max(UPPER ** 2 - x * x, 0)), S + d * l


def between(a, b, t):
    """A gesture on the way from one to the other."""
    A, B = {**dict(spread=1.15, thumb=(38, 10, 14)), **GESTURES[a]}, {**dict(spread=1.15, thumb=(38, 10, 14)), **GESTURES[b]}; mix = lambda x, y: x + (y - x) * t if isinstance(x, (int, float)) else tuple(p + (q - p) * t for p, q in zip(x, y))
    Q = axes(A["point"], A["back"]).to_quaternion().slerp(axes(B["point"], B["back"]).to_quaternion(), t).to_matrix(); G = {k: mix(A[k], B[k]) for k in A if k not in ("point", "back")}; W = Vector(G["wrist"]); W.z += math.sin(math.pi * t) * (.34 if {a, b} == {"run", "strike"} else .09 if "strike" in (a, b) else .22); W.x -= .62 * math.sin(math.pi * t) * ({a, b} == {"run", "strike"});          # from behind him to the front it goes round his head, not through it
    return {**G, "wrist": tuple(W), "point": tuple(Q @ V(1, 0, 0)), "back": tuple(Q @ V(0, 0, 1))}


def great_hand(wrist=GESTURES["pay"]["wrist"], point=GESTURES["pay"]["point"], back=GESTURES["pay"]["back"], elbow=None, size=4.6, curl=(10, 26, 24), spread=1.15, coins=True, foot=(-.02, .340, 1.44), pole=GESTURES["pay"]["pole"], thumb=(38, 10, 14), bracer=None):
    """The engine on his back, a crane of two arms, the hand. The gold lies on its palm."""
    if elbow is None: E_, W_ = bent(Vector(foot) + V(0, .02, .20), Vector(wrist), pole); elbow, wrist = tuple(E_), tuple(W_)
    o = []; W, E, B = Vector(wrist), Vector(elbow), Vector(foot); M = at(W, axes(point, back)); H, on, (cx, cy) = hand_parts(M, size, curl, spread, thumb); o += H; x = (M.to_3x3() @ V(1, 0, 0)); side = M.to_3x3() @ V(0, 1, 0)
    # wrist: a cuff like the bracer he wears, a ball in it
    f = (W - E).normalized(); o.append(K.lathe("wristball", "root", "steel", [(.001, -.085), (.060, -.060), (.085, 0), (.060, .060), (.001, .085)], 16, m=at(W - x * .035)))
    o.append(K.lathe("cuff", "root", "brass", [(.075, 0), (.108, .015), (.120, .060), (.106, .085), (.104, .180), (.118, .205), (.118, .245), (.098, .260), (.060, .262)], 20, m=K.along(W - f * .085, W - f * .30))); o.append(K.lathe("cuffring", "root", "gold", [(.100, -.016), (.128, -.012), (.128, .012), (.100, .016)], 20, m=K.along(W - f * .135, W - f * .30)))
    # forearm, elbow, upper arm: beams with a ram beside each
    n = (E - B).cross(W - E).normalized(); o.append(beam("forearm", E, W - f * .30, UP, .074, .060, .086, .062)); o += [K.rod("ram_a", "root", "steel", E + (B - E).normalized() * .17 + n * .0 + UP * -.02, W - f * .34 + UP * -.085, .022, 8), K.rod("ram_b", "root", "gold", E + (B - E).normalized() * .17 + UP * -.02, E + (B - E).normalized() * .17 + UP * -.02 + (W - f * .34 + UP * -.085 - E - (B - E).normalized() * .17 - UP * -.02) * .55, .034, 10)]
    G = at(E, axes(n.cross(UP), n)); o += [K.gear("elbowgear", "root", "gold", .165, 14, .060, hole=.36, m=G @ K.tr(0, 0, .105)), K.cyl("elbowaxle", "root", "steel", .070, .300, 16, G, bev=.010), K.cyl("elbowcap", "root", "brass", .112, .150, 18, G, bev=.014)]
    S = B + V(0, .02, .20); u = (E - S).normalized(); o.append(beam("upperarm", S, E, n.cross(u), .066, .076, .092, .086)); o += [K.cyl("shoulderaxle", "root", "steel", .066, .270, 16, at(S, axes(n.cross(UP), n)), bev=.010), K.gear("shouldergear", "root", "brass", .130, 12, .050, hole=.4, m=at(S, axes(n.cross(UP), n)) @ K.tr(0, 0, -.125))]
    # the engine: a cage of brass round a cube of his sect's gold
    o += [K.lathe("turntable", "root", "brass", [(.10, -.02), (.150, -.02), (.160, .010), (.150, .050), (.095, .070), (.085, .110)], 20, m=at(B + V(0, .02, .02))), *harness(B + V(0, -.120, 0))]
    c = B + V(0, .015, -.205); o += [K.lathe("cagetop", "root", "brass", [(.001, .165), (.150, .160), (.165, .140), (.150, .120), (.001, .118)], 18, m=at(c)), K.lathe("cagefoot", "root", "brass", [(.001, -.118), (.150, -.120), (.165, -.140), (.140, -.165), (.050, -.205), (.001, -.215)], 18, m=at(c))]
    for i in range(6): a = math.tau * (i + .5) / 6; o.append(K.tube(f"cagebar_{i}", "root", "gold", [c + V(math.cos(a) * r, math.sin(a) * r, z) for r, z in ((.140, -.125), (.166, -.06), (.170, 0), (.166, .06), (.140, .125))], .013, 6))
    o.append(cube("core", "root", .160, c, turn=20))
    if bracer: q = Vector(bracer); o.append(K.tube("hose", "root", "leather", spline([q, q + V(-.075, .100, -.090), V(-.500, .170, 1.075), V(-.410, .330, 1.090), V(-.250, .370, 1.170), V(-.150, .335, 1.250)], 16), .015, 7))          # from his bracer to the engine
    if coins:                                                 # what he is owed
        q = lambda x_, y_, h: on(V(x_, y_, -h)); o += [cube("gold0", "root", .185, q(cx * 1.02, cy, .043), 15), cube("gold1", "root", .125, q(cx * 1.75, cy - .016, .034), 40), cube("gold2", "root", .100, q(cx * .62, cy + .024, .031), 70)]
    return o


# ------------------------------------------------------------------ what soldiers are given
def weapon(kind, name, M):
    """One weapon on M: it stands along z, the hand would hold it at the origin."""
    o = []; Z = M @ K.rot("Y", -90)                           # lofts run along x: turned so that x is up
    def shaft(a, b, r=.017, mat="wood"): o.append(K.lathe(f"{name}_shaft", "root", mat, [(.001, a), (r, a + .01), (r, b), (.001, b + .005)], 8, m=M))
    def sleeve(z, h=.10, r=.026, mat="brass"): o.append(K.lathe(f"{name}_sleeve{z:.2f}", "root", mat, [(.016, z), (r, z + .01), (r * .85, z + h - .01), (.014, z + h)], 10, m=M))
    if kind in ("sword", "long"):
        L, w = (.74, .046) if kind == "sword" else (.98, .044); o.append(K.loft(f"{name}_blade", "root", "steel", L, [(0, w), (.10, w * .92), (.80, w * .98), (1, .004)], [(0, .013), (1, .005)], sect=K.HEX, n=6, m=Z @ K.tr(.12, 0, 0))); o.append(K.loft(f"{name}_guard", "root", "gold", .26, [(0, .016), (.5, .024), (1, .016)], .020, n=2, m=M @ K.tr(-.13, 0, .105)))
        o.append(K.lathe(f"{name}_grip", "root", "leather", [(.001, -.10), (.019, -.095), (.021, 0), (.018, .10)], 8, m=M)); o.append(cube(f"{name}_pommel", "root", .052, M @ V(0, 0, -.125)))
    elif kind == "spear": shaft(-.45, .55); sleeve(.52); o.append(K.loft(f"{name}_head", "root", "steel", .42, [(0, .018), (.22, .070), (.55, .046), (1, .003)], [(0, .018), (.3, .016), (1, .004)], sect=K.HEX, n=8, m=Z @ K.tr(.60, 0, 0)))
    elif kind == "glaive": shaft(-.45, .50); sleeve(.46, .12); o.append(K.plate(f"{name}_head", "root", "steel", [(-.030, .56), (.030, .56), (.046, .72), (.036, .90), (-.004, 1.03), (-.062, 1.11), (-.040, .98), (-.034, .80), (-.044, .68)], .020, M, bevel=.007))
    elif kind == "axe": shaft(-.40, .96); o.append(K.plate(f"{name}_head", "root", "steel", [(.012, .70), (.060, .72), (.150, .62), (.196, .70), (.206, .80), (.186, .91), (.140, .98), (.056, .88), (.012, .90), (-.050, .88), (-.086, .80), (-.050, .72)], .026, M, bevel=.009)); sleeve(.94, .06)
    elif kind == "mace": shaft(-.35, .74); sleeve(.62, .08); o.append(K.gear(f"{name}_head", "root", "brass", .135, 8, .075, tooth=.30, hole=.20, m=M @ K.tr(0, 0, .84) @ K.rot("X", 90))); o.append(K.cyl(f"{name}_hub", "root", "gold", .050, .110, 12, M @ K.tr(0, 0, .84) @ K.rot("X", 90), bev=.008))
    elif kind == "trident":
        shaft(-.45, .64); sleeve(.58, .09); o.append(K.loft(f"{name}_mid", "root", "steel", .40, [(0, .014), (.62, .014), (.72, .030), (1, .002)], [(0, .014), (1, .004)], sect=K.HEX, n=6, m=Z @ K.tr(.66, 0, 0)))
        for s in (-1, 1): o.append(K.tube(f"{name}_side{s}", "root", "steel", [M @ V(s * x, 0, z) for x, z in ((.0, .66), (.070, .68), (.104, .74), (.108, .84), (.104, .98))], .014, 6, taper=[(0, 1), (.7, 1), (1, .15)]))
    elif kind == "crossbow":
        o.append(K.loft(f"{name}_stock", "root", "wood", .78, [(0, .034), (.3, .024), (1, .028)], [(0, .040), (.3, .026), (1, .030)], n=4, m=Z @ K.tr(.10, 0, 0))); o.append(K.tube(f"{name}_bow", "root", "steel", [M @ V(x, 0, z) for x, z in ((-.34, .62), (-.25, .72), (-.12, .79), (0, .81), (.12, .79), (.25, .72), (.34, .62))], .021, 6, taper=[(0, .5), (.5, 1), (1, .5)])); o.append(K.tube(f"{name}_string", "root", "linen", [M @ V(-.34, 0, .62), M @ V(0, 0, .52), M @ V(.34, 0, .62)], .007, 4)); sleeve(.74, .10, .042)
    return o


def shield(name, M, r=.30):
    """A round shield, its face along z: a rim, a gear for a boss."""
    return [K.lathe(f"{name}_face", "root", "cloth", [(.001, .070), (r * .30, .064), (r * .72, .040), (r * .94, .006), (r * .94, -.012), (.001, .040)], 24, m=M), K.lathe(f"{name}_rim", "root", "brass", [(r * .90, .004), (r * .97, .024), (r * 1.03, .008), (r * 1.02, -.018), (r * .92, -.016)], 24, m=M), K.gear(f"{name}_gear", "root", "brass", r * .36, 10, .034, hole=.4, m=M @ K.tr(0, 0, .070)), K.cyl(f"{name}_boss", "root", "gold", r * .18, .050, 14, M @ K.tr(0, 0, .085), bev=.010)]


# ------------------------------------------------------------------ B: the fan
def fan(hub=(.02, .36, 1.34), lean=13, yaw=-10, kinds=("sword", "glaive", "spear", "long", "trident", "axe", "mace", "sword", "crossbow"), spread=(-66, 78), offer=None):
    """A folding fan, as a Japanese one opens: brass ribs from one clockwork pivot, pleated cloth between them, and each rib is a weapon to be handed out."""
    o = []; H = K.tr(*hub) @ K.rot("Z", yaw) @ K.rot("X", -lean); n = len(kinds); A = [lerp(*spread, i / (n - 1)) for i in range(n)]; reach = [.90, .92, .98, 1.06, 1.00, .98, .94, .94, .90]
    # the leaf: pleats from rib to rib
    r0, r1 = .27, .66; k = 4 * (n - 1)
    def leaf(u, v): a = math.radians(lerp(*spread, u)); z = abs((u * (n - 1) * 1.0) % 1 - .5) * 2; r = lerp(r0, r1, v) * (1 + .012 * z * v); q = H @ V(math.sin(a) * r, .030 - .052 * z * lerp(.5, 1, v), math.cos(a) * r); return tuple(q)
    P = K.drape("leaf_fan", "mantle", leaf, k, 4, .010); P.smooth = 20; o.append(P); o.append(K.tube("fan_edge", "root", "gold", [Vector(leaf(i / k, 1)) for i in range(k + 1)], .010, 5))
    for i, (a, kd) in enumerate(zip(A, kinds)):
        R_ = H @ K.rot("Y", a); o.append(K.loft(f"rib_{i}", "root", "brass", .60, [(0, .020), (1, .015)], .011, n=2, m=R_ @ K.tr(0, .052, .10) @ K.rot("Y", -90))); s = reach[i] / 1.02; o += weapon(kd, f"arm{i}_{kd}", R_ @ K.tr(0, .015 + .012 * (i % 2), .22) @ Matrix.Scale(.80 * s, 4)); o.append(K.cyl(f"clip_{i}", "root", "gold", .034, .050, 10, R_ @ K.tr(0, .035, .60) @ K.rot("X", 90), bev=.006))
    # the pivot, seen from behind: a great cog, its cube, and the drum that carries it all
    B = H @ K.rot("X", -90); o += [K.gear("pivot", "root", "brass", .200, 16, .050, hole=.45, m=B @ K.tr(0, 0, .100)), K.cyl("pivotdrum", "root", "steel", .130, .180, 22, B @ K.tr(0, 0, .030), bev=.012), K.cyl("pivotcap", "root", "gold", .090, .060, 18, B @ K.tr(0, 0, .135), bev=.012), cube("pivotcube", "root", .085, B @ V(0, 0, .185))]
    o += harness((hub[0], hub[1] - .125, hub[2])); S = K.tr(hub[0], hub[1] + .02, hub[2] - .40); o.append(K.loft("quiver", "root", "leather", .30, [(0, .110), (1, .145)], [(0, .060), (1, .075)], n=2, m=S @ K.rot("Y", -90)))
    if offer: o += weapon("sword", "offer", offer)
    return o


# ------------------------------------------------------------------ C: the balance
def pan(name, hang, drop, r):
    """A pan on three chains."""
    h = Vector(hang); c = h - UP * drop; o = [K.lathe(f"{name}_pan", "root", "brass", [(.001, -.085), (r * .45, -.076), (r * .82, -.040), (r, .020), (r * 1.03, .030), (r * .97, .032), (r * .78, -.022), (r * .42, -.056), (.001, -.064)], 24, m=at(c)), K.lathe(f"{name}_rim", "root", "gold", [(r * .98, .016), (r * 1.06, .022), (r * 1.06, .042), (r * .98, .044)], 24, m=at(c)), K.cyl(f"{name}_ring", "root", "gold", .034, .024, 12, at(h - UP * .06), bev=.005)]
    for i in range(3): a = math.tau * i / 3 + .5; o.append(K.tube(f"{name}_chain{i}", "root", "gold", [h - UP * .07, c + V(math.cos(a) * r, math.sin(a) * r, .035)], .011, 6))
    return o, c


def pole(pivot, way=(-.38, -.92, 0), front=1.10, behind=1.02, tilt=6):
    """Its middle, its direction, and where it is at t (0 behind, 1 in front). It bends under its load."""
    p = Vector(pivot); w = Vector(way).normalized(); w = Matrix.Rotation(math.radians(-tilt), 3, w.cross(UP)) @ w; return p, w, lambda t: p + w * lerp(-behind, front, t) + UP * (-.10 * (2 * abs(t - behind / (front + behind))) ** 2)


def balance(pivot, way=(-.38, -.92, 0), front=1.10, behind=1.02, tilt=6):
    """The carrying pole of Japan's travelling merchants, and on it the pans of a Roman balance. His shoulder is its pivot."""
    o = []; p, w, bow = pole(pivot, way, front, behind, tilt); side = w.cross(UP).normalized()
    pts = [bow(i / 16) for i in range(17)]; o.append(K.tube("pole", "root", "brass", pts, .031, 8, taper=[(0, .62), (.48, 1), (1, .62)]))
    for i, t in enumerate((.06, .20, .34, .74, .85, .95)): q = bow(t); d = (bow(t + .02) - bow(t - .02)).normalized(); o.append(K.lathe(f"poleband_{i}", "root", "gold", [(.020, -.022), (.040, -.016), (.040, .016), (.020, .022)], 12, m=K.along(q, q + d)))
    # the pivot: a fork on the ridge of his shoulder, a cog on its axle, and the tongue that shows what outweighs what
    G = at(p, axes(w, side)); o += [K.gear("tongue", "root", "gold", .120, 14, .030, hole=.34, m=G @ K.tr(0, 0, -.082)), K.cyl("axle", "root", "steel", .038, .165, 14, G, bev=.008), K.loft("fork_a", "root", "brass", .155, .028, .012, n=1, m=at(p + side * .062 - UP * .140, axes(UP, side))), K.loft("fork_b", "root", "brass", .155, .028, .012, n=1, m=at(p - side * .062 - UP * .140, axes(UP, side))), K.loft("saddle", "root", "leather", .24, [(0, .070), (1, .070)], .016, n=2, m=at(p - w * .12 - UP * .150, axes(w, UP)))]
    A, ca = pan("gold", bow(.985), .78, .285); B_, cb = pan("arms", bow(.015), .74, .285); o += A + B_
    for i, (x, y, z, s, a) in enumerate(((0, .0, .085, .250, 10), (.150, .070, .040, .150, 35), (-.130, .100, .045, .160, 60), (-.040, -.160, .035, .140, 20), (.090, -.120, .030, .115, 75), (.020, .060, .270, .130, 50))): o.append(cube(f"coin{i}", "root", s, ca + V(x, y, z), a))
    # behind: a helmet, a bundle of blades, a shield against the chains
    o += [K.lathe("helmet", "root", "steel", [(.135, 0), (.145, .02), (.140, .10), (.105, .17), (.050, .205), (.001, .21)], 18, m=at(cb + V(.05, .06, -.02)) @ K.rot("Y", 14)), K.loft("helmetcrest", "root", "brass", .27, .013, [(0, .02), (.5, .055), (1, .02)], n=4, m=at(cb + V(.075, .06 - .135, .17), axes((0, 1, 0), UP)))]
    for i, (x, y, tx, ty) in enumerate(((-.12, .02, -8, 10), (-.09, -.07, 6, 4), (-.16, -.04, -3, -8))): o += weapon("sword", f"load{i}", at(cb + V(x, y, -.045)) @ K.rot("X", tx) @ K.rot("Y", ty) @ K.rot("Z", 40 * i) @ K.tr(0, 0, .80) @ K.rot("X", 180) @ Matrix.Scale(.92, 4))
    o += shield("loadshield", at(cb + V(.02, .20, .16)) @ K.rot("X", -72), .20); return o


# ------------------------------------------------------------------ D: the vault, the one that was chosen
FOOT, WIDE, DEEP, HIGH, LEAN = (.0, .290, .98), .60, .42, .88, 5
BUDS = ((-.42, .10, .32, .60), (-.24, .04, .80, .46), (.50, -.10, .04, .52), (.12, -.46, -.14, .46), (.18, .48, -.04, .46), (-.84, .16, .54, .42), (-.58, .10, 1.12, .34), (.62, .02, .44, .32))   # place and size of each new cube, the first one is 1
STAGES = ((.19, 0), (.28, 2), (.35, 5), (.39, 8))             # level 1, 3, 6 and 10: how large the first cube is, and how many have grown out of it


def upright(p, line, side=(-.6, -.8, 0)):
    """A matrix at p whose Z runs along line and whose X looks as near to side as it can."""
    z = Vector(line).normalized(); x = Vector(side); x = (x - z * x.dot(z)).normalized(); return at(p, Matrix((x, z.cross(x), z)).transposed())


TALL = 1.32                                                   # of the staff, from its foot to where its head begins


def staff(M, grip=1.12):
    """His walking staff, and what he strikes with. It stands along z on M, the fist closes round the origin, grip is how far that is from its foot: 1.12 when
    he walks, less when he strikes. Lacquered wood with the knots of a bamboo cane, a brass foot, for a head the cube of his sect in a cog. 1.53 m in all."""
    Z = M @ K.tr(0, 0, -grip); o = [K.lathe("staff_wood", "root", "wood", [(.017, .09), *[(r, z + d) for z in (.30, .53, .76, .99) for d, r in ((-.030, .0175), (-.012, .0235), (.012, .0235), (.030, .0175))], (.0175, TALL)], 10, m=Z)]
    o += [K.lathe("staff_foot", "root", "brass", [(.001, 0), (.024, .002), (.030, .020), (.030, .085), (.020, .110)], 12, m=Z), K.lathe("staff_neck", "root", "gold", [(.018, TALL - .070), (.031, TALL - .062), (.031, TALL - .030), (.024, TALL - .020), (.040, TALL + .004), (.040, TALL + .016), (.001, TALL + .020)], 14, m=Z), K.gear("staff_cog", "root", "brass", .080, 10, .030, hole=.42, m=Z @ K.tr(0, 0, TALL + .012))]
    c = Z @ V(0, 0, TALL + .122); o.append(cube("staff_cube", "root", .125, c, 15)); o += [K.tube(f"staff_claw{i}", "root", "brass", [Z @ V(math.cos(w) * r, math.sin(w) * r, TALL + z) for r, z in ((.050, .015), (.082, .050), (.086, .095), (.066, .130))], .0085, 5, taper=[(0, 1), (1, .5)]) for i in range(4) for w in (math.tau * (i + .5) / 4,)]
    return o


def growth(stage, F):
    """The cubes of his sect, grown out of one another, a climb of steps to one side. stage: 0 to 3, or anything between."""
    i = min(int(stage), 2); t = stage - i; s = lerp(STAGES[i][0], STAGES[i + 1][0], t); n = lerp(STAGES[i][1], STAGES[i + 1][1], t); c = F @ V(0, DEEP / 2, HIGH + .020 + s * .82); o = [K.lathe("seat", "root", "steel", [(.150, -.005), (.190, .015), (.205, .055), (.180, .100), (.110, .145)], 18, m=at(F @ V(0, DEEP / 2, HIGH))), cube("growth0", "root", s, c, 20)]
    for k, (x, y, z, q) in enumerate(BUDS[:math.ceil(n)]): o.append(cube(f"growth{k + 1}", "root", s * q * min(n - k, 1), c + V(x, y, z) * s, (35, 5, 50, 70, 15, 60, 40, 25)[k]))
    return o


def flask(name, M, r=.030, h=.135): return [K.lathe(name, "root", "brass", [(.001, 0), (r, .004), (r, h * .58), (r * .45, h * .76), (r * .45, h * .92), (r * .62, h * .94), (r * .62, h), (.001, h)], 10, m=M)]


def strongroom(grown=3, drawers=0.0, door=0.0, arms=0.0):
    """A safe of riveted iron on his back. Behind, a round door on a hinge. On his right three drawers with what heals, on his left a case with arms. On the lid
    the gold that grows while he earns. No roof, no columns: a roofed box with gold on top would be a portable shrine. drawers, door, arms: 0 shut, 1 open."""
    o = []; F = K.tr(*FOOT) @ K.rot("X", LEAN); wide, deep, high = WIDE, DEEP, HIGH
    b = lambda n, mt, x, y, z, w, d, h, bv=.012: o.append(K.plate(n, "root", mt, [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)], d, F @ K.tr(x, y + d / 2, z), bevel=bv))
    b("room", "board", 0, .010, .02, wide, deep - .02, high - .10, .020)
    for i, (x, y) in enumerate(((-1, 0), (1, 0), (-1, 1), (1, 1))): b(f"iron_{i}", "steel", x * (wide / 2 - .028), y * (deep - .068), 0, .078, .086, high - .06)
    for i, z in enumerate((.045, high - .135)): b(f"band_{i}", "brass", 0, -.006, z, wide + .034, deep + .022, .050, .008)
    for i in range(7): x = lerp(-.245, .245, i / 6); [o.append(stud(f"rivet_{i}{j}", "gold", .013, .012, F @ K.tr(x, deep + .016, z) @ K.rot("X", -90), 8)) for j, z in enumerate((.070, high - .110))]
    b("lid_a", "steel", 0, -.030, high - .078, wide + .110, deep + .070, .050); b("lid_b", "brass", 0, .015, high - .030, wide - .060, deep - .020, .040)
    # the round door on its hinge, and the gold that shows when it stands open
    D_ = F @ K.tr(0, deep, high * .455) @ K.rot("X", -90); h_ = V(-.292, 0, .052); O = D_ @ K.tr(*h_) @ K.rot("Y", -165 * door) @ K.tr(*(-h_)); on = lambda r, a, z: O @ V(r * math.cos(a), r * math.sin(a), z)
    o += [K.lathe("frame", "root", "steel", [(.212, -.02), (.268, -.02), (.272, .030), (.256, .050), (.212, .050)], 28, m=D_), K.lathe("door", "root", "brass", [(.001, .080), (.150, .080), (.165, .068), (.225, .066), (.232, .058), (.232, .052), (.205, .048), (.205, .010), (.001, .010)], 28, m=O), K.lathe("door_hub", "root", "gold", [(.001, .140), (.030, .138), (.040, .12), (.040, .075)], 14, m=O), K.tube("door_wheel", "root", "gold", [on(.118, math.tau * i / 24, .125) for i in range(25)], .015, 6)]
    o += [K.rod(f"door_spoke{i}", "root", "gold", O @ V(0, 0, .125), on(.118, math.tau * i / 5, .125), .011, 6) for i in range(5)] + [K.rod(f"door_bolt{i}", "root", "steel", on(.168, math.tau * (i + .5) / 8, .080), on(.222, math.tau * (i + .5) / 8, .080), .016, 8) for i in range(8)]
    o += [K.cyl(f"hinge_{i}", "root", "brass", .026, .075, 12, D_ @ K.tr(h_.x, y, h_.z) @ K.rot("X", 90), bev=.005) for i, y in enumerate((-.085, .085))] + [K.loft("door_arm", "root", "brass", .140, [(0, .105), (1, .070)], .016, n=2, m=O @ K.tr(h_.x + .012, 0, .078))]
    if door > .02: o += [cube(f"hoard{i}", "root", s, D_ @ V(x, y, .012), a) for i, (x, y, s, a) in enumerate(((0, .02, .150, 10), (.105, .075, .120, 40), (-.100, .085, .125, 65), (.070, -.080, .110, 20), (-.075, -.065, .115, 50), (.0, .135, .115, 75), (.0, -.140, .080, 30)))]
    for j in range(3):                                        # drawers on his right, flasks in them
        out = .010 + .250 * min(max(drawers * 1.5 - .25 * j, 0), 1); T = F @ K.tr(-wide / 2 + .012 - out, deep / 2, .112 + .215 * j); o.append(K.plate(f"drawer_{j}", "root", "leather", [(-.120, 0), (.120, 0), (.120, .185), (-.120, .185)], .028, T @ K.rot("Z", 90), bevel=.008)); o.append(K.cyl(f"drawer_knob{j}", "root", "gold", .024, .034, 10, T @ K.tr(-.028, 0, .092) @ K.rot("Y", 90), bev=.004))
        if out > .03: o.append(K.plate(f"drawer_box{j}", "root", "wood", [(-.105, .012), (.105, .012), (.105, .105), (-.105, .105)], out, T @ K.tr(out / 2 + .010, 0, 0) @ K.rot("Z", 90), bevel=.004)); n = int(out / .078); [o.extend(flask(f"drawer_flask{j}{k}{m}", T @ K.tr(.052 + .078 * k, y, .060))) for k in range(n) for m, y in enumerate((-.066, 0, .066))]
    # a case of arms for the soldiers on his left
    Q = F @ K.tr(wide / 2 + .108, deep * .40, .04); o += [K.lathe("case", "root", "leather", [(.001, 0), (.075, .004), (.082, .40), (.070, .41), (.066, .05)], 14, m=Q), *(K.lathe(f"case_ring{i}", "root", "brass", [(.074, z), (.091, z + .004), (.092, z + .036), (.076, z + .040)], 14, m=Q) for i, z in enumerate((.05, .375)))]
    for i, (kd, x, y, r) in enumerate((("spear", .022, .018, 3), ("axe", -.022, .022, -4), ("glaive", .0, -.035, 2))): o += weapon(kd, f"arms{i}", Q @ K.tr(x, y, .46 + arms * (.30, .16, .23)[i]) @ K.rot("X", r) @ K.rot("Z", 70 * i) @ Matrix.Scale(.92, 4))
    # what carries it: a brass frame round his hips, with a ram that takes the weight
    f = lambda *p: F @ V(*p); hip = [f(-.315, .10, .070), V(-.312, .230, 1.045), V(-.282, .060, 1.050), V(-.222, -.105, 1.058), V(-.140, -.200, 1.066), V(-.070, -.222, 1.068)]; o += [K.tube("hipframe", "root", "brass", spline(hip, 14), .020, 8), K.rod("ram_a", "root", "steel", V(-.300, .150, 1.048), f(-.318, -.005, .420), .013, 8), K.rod("ram_b", "root", "brass", V(-.300, .150, 1.048), V(-.300, .150, 1.048).lerp(f(-.318, -.005, .420), .55), .021, 10)]
    return o + growth(grown, F) + harness((FOOT[0], FOOT[1] - .012, FOOT[2] + .46))
