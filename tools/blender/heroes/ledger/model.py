"""model.py: the Ledger's shapes, skeleton and poses. Everything is rigid to one bone except the ribbon.
Metres, facing -Y. "Book space" has its origin at the hinge between the covers, "U" at the turntable the upper body turns on."""
from kit.shapes import *
import numpy as np

UP = 1.41                                   # turntable height; 6 cm up from step 5 so raised thighs clear the drum
HIP, KNEE, ANK, FOOT = (.44, 1.16), (1.18, 1.84), (1.78, .78), (1.98, 0)
BZ, TILT = .82, 38                          # book hinge height above the turntable, lectern tilt
W, ZI, ZO, RISE, OPEN = 1.24, 1.20, 1.56, .30, 20
B = 1.10                                    # leg bulk
COGS = (("cogb", "steel", .135, 8, 40, -7.5, .022), ("cogc", "gold", .092, 6, -36, -24, .013))      # name, metal, radius, teeth, bearing, phase and overlap so the teeth mesh
BM = tr(0, .12, UP + BZ) @ rot("X", -TILT)  # book space to rest space
U = tr(0, 0, UP)
S0, L_UP, L_FO = Vector((.62, -.40, UP + 1.16)), .485, .74


def solve(r, z, lean):
    v = lambda p: Vector((p[0], 0, p[1]))
    H, K0, A0, F0 = v(HIP), v(KNEE), v(ANK), v(FOOT)
    l1, l2, l3 = (K0 - H).length, (A0 - K0).length, (F0 - A0).length
    F = Vector((FOOT[0] + r, 0, z)); a = math.radians(lean)
    A = F + Vector((-math.sin(a), 0, math.cos(a))) * l3
    d = A - H; D = min(d.length, (l1 + l2) * .999)
    th = math.atan2(d.z, d.x) + math.acos(max(-1, min(1, (l1 * l1 + D * D - l2 * l2) / (2 * l1 * D))))
    return H, H + Vector((math.cos(th), 0, math.sin(th))) * l1, A, F


REST = (0, 0, 12)
SCUTTLE = [(5, .06, 0, 12), (-7, -.08, 0, 7), (5, .12, 0, 16), (-9, .10, 0, 14), (-3, .54, .46, 27)]
LEGA = [-90 + 36 + 72 * i for i in range(5)]


# ------------------------------------------------------------------ parts
def leg():
    H, K, A, F = solve(*REST); side = Vector((0, 1, 0)); lat = rot("X", 90); o = []
    o.append(cyl("coxa", "hip", "iron", .150 * B, .27 * B, 12, tr(*H) @ lat, 1, bev=.022, rep=2))
    o.append(rod("strut", "hip", "iron", (H.x - .24, 0, H.z - .02), H, .10 * B, 8, .5))
    L = (K - H).length; fm = frame(H, K, side)
    fw = [(0, .070 * B), (.22, .058 * B), (.68, .100 * B), (1, .072 * B)]
    fh = [(0, .095 * B), (.2, .080 * B), (.62, .145 * B), (1, .092 * B)]
    ts = [0, .12, .28, .46, .64, .82, 1]
    o.append(loft("femur", "femur", "brass", L, fw, fh, CHAM, bow=.07, m=fm, ts=ts, caps=False))
    # armour shell riding the top of the femur
    pt = [0, .16, .38, .62, .84, 1]; s0, s1 = .48, .985
    P = loft("greave", "femur", "gold", L * (s1 - s0), [(0, .014), (.2, .078 * B), (.65, .128 * B), (1, .080 * B)],
             [(0, .006), (.2, .040 * B), (.65, .058 * B), (1, .030 * B)], ARCH, ts=pt, caps=True)
    k = len(ARCH)
    for i, t in enumerate(P.ts):
        g = s0 + (s1 - s0) * t; lift = .07 * 4 * g * (1 - g) + keys(fh, g) - .006
        for j in range(k): P.v[i * k + j] += Vector((L * s0, 0, lift))
    o.append(P.xf(fm))
    a, b = fm @ Vector((.06, 0, -.165 * B)), fm @ Vector((L * .68, 0, -.10 * B))
    o.append(rod("ram", "femur", "steel", a, b, .021 * B, 6, .7)); o.append(rod("ramsleeve", "femur", "iron", a, a.lerp(b, .55), .036 * B, 8, .7))
    o.append(gear("kneegear", "tibia", "steel", .195 * B, 11, .080 * B, .17, .32, tr(*K) @ lat, 1))
    o.append(cyl("kneeaxle", "tibia", "gold", .092 * B, .235 * B, 12, tr(*K) @ lat, 1.1, bev=.016, rep=2))
    L2 = (A - K).length; tm = frame(K, A, side)
    o.append(loft("tibia", "tibia", "brass", L2, [(0, .060 * B), (.16, .085 * B), (.7, .046 * B), (1, .040 * B)],
                  [(0, .10 * B), (.16, .155 * B), (.6, .085 * B), (1, .058 * B)], KEEL, ts=[0, .1, .22, .42, .62, .82, 1], bow=.10, m=tm, caps=False))
    a, b = tm @ Vector((L2 * .17, 0, -.15 * B)), tm @ Vector((L2 * .82, 0, -.045 * B))
    o.append(rod("ram2", "tibia", "steel", a, b, .018 * B, 6, .7)); o.append(rod("ram2sleeve", "tibia", "iron", a, a.lerp(b, .5), .030 * B, 8, .7))
    o.append(cyl("ankle", "tarsus", "brass", .085 * B, .155 * B, 10, tr(*A) @ lat, 1, bev=.014, rep=2))
    L3 = (F - A).length
    o.append(loft("talon", "tarsus", "iron", L3, [(0, .040 * B), (.14, .056 * B), (.55, .034 * B), (1, .005)],
                  [(0, .055 * B), (.14, .102 * B), (.55, .058 * B), (1, .007)], BLADE, ts=[0, .14, .34, .6, .82, 1], bow=.045, m=frame(A, F, side), caps=False))
    return o


def arm_joints():
    E = S0 + Vector((.90, -.42, -.08)).normalized() * L_UP
    WR = E + Vector((-.40, -.91, .06)).normalized() * L_FO
    return S0, E, WR, Vector((-.06, -1, 0)).normalized()


def curve(pts, n):
    """Catmull-Rom through the points, evenly resampled."""
    q = [Vector(p) for p in pts]; q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]; out = []
    for i in range(1, len(q) - 2):
        for k in range(12): t = k / 12; a, b, c, d = q[i - 1:i + 3]; out.append((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) / 2)
    out.append(q[-2]); acc = [0]
    for a, b in zip(out, out[1:]): acc.append(acc[-1] + (b - a).length)
    r = []
    for k in range(n):
        s = acc[-1] * k / (n - 1); i = next((j for j in range(1, len(acc)) if acc[j] >= s - 1e-9), len(acc) - 1); f = (s - acc[i - 1]) / max(acc[i] - acc[i - 1], 1e-9); r.append(out[i - 1].lerp(out[i], f))
    return r


def arm_side(E, WR):
    """Side vector that rolls the forearm so its top ridge looks up and slightly outward."""
    x = (WR - E).normalized(); z = Vector((.42, -.18, .9)); z = (z - x * z.dot(x)).normalized(); return z.cross(x)


def finger(tag, bones, a, b, c, lat, r):
    m = lat.to_track_quat("Z", "Y").to_matrix().to_4x4(); m.translation = b; o = []
    o.append(loft(f"{tag}a", bones[0], "brass", (b - a).length, [(0, r), (.5, r * .8), (1, r * .95)], [(0, r), (.5, r * .85), (1, r)], HEX, ts=[0, .5, 1], m=frame(a, b, lat), caps=False))
    o.append(cyl(f"{tag}k", bones[1], "iron", r * 1.32, r * 2.1, 8, m, .8, rep=2))
    o.append(loft(f"{tag}b", bones[1], "gold", (c - b).length, [(0, r * .9), (.62, r * .8), (.72, r * 1.04), (1, r * .30)],
                  [(0, r * .95), (.62, r * .85), (.72, r * 1.10), (1, r * .30)], HEX, ts=[0, .6, .72, .84, 1], m=frame(b, c, lat)))
    return o


def arm():
    """Left arm (+X), neutral pose."""
    S, E, WR, aim = arm_joints(); q = 1.32; o = []
    o.append(lathe("shoulder", "torso", "iron", [(0, -.165), (.082, -.143), (.143, -.082), (.165, 0), (.143, .082), (.082, .143), (0, .165)], 12, 2, tr(*S), .6))
    d = Vector((.75, -.05, 1)).normalized(); m = along(S + d * .02, S + d)
    o.append(lathe("pauldron", "torso", "gold", [(.205, -.035), (.222, -.02), (.222, .02), (.198, .045), (.170, .115), (.100, .180), (0, .205)], 16, 2, m, 1.15))
    n = (E - S).cross(WR - E).normalized()
    o.append(loft("upperarm", "upperarm_L", "iron", (E - S).length, [(0, .055 * q), (.6, .068 * q), (1, .055 * q)], [(0, .06 * q), (.6, .078 * q), (1, .06 * q)], CHAM,
                  ts=[0, .5, 1], m=frame(S, E, n), dens=.8, caps=False))
    m = n.to_track_quat("Z", "Y").to_matrix().to_4x4(); m.translation = E
    o.append(gear("elbowgear", "forearm_L", "steel", .125 * q, 10, .07 * q, .18, .34, m, 1))
    o.append(cyl("elbowaxle", "forearm_L", "gold", .06 * q, .17 * q, 10, m, 1, bev=.012, rep=2))
    fw = [(0, .055 * q), (.30, .110 * q), (.76, .100 * q), (.90, .135 * q), (1, .125 * q)]
    fh = [(0, .060 * q), (.30, .135 * q), (.76, .110 * q), (.90, .150 * q), (1, .135 * q)]
    o.append(loft("forearm", "forearm_L", "brass", (WR - E).length, fw, fh, CHAM, ts=[0, .10, .22, .36, .56, .76, .84, .91, 1], m=(FA := frame(E, WR, arm_side(E, WR))), dens=1.15))
    LF = (WR - E).length; d_ = (E - S).normalized(); dn = Vector((0, 0, -1)); o += [rod("uprod", "upperarm_L", "steel", S + d_ * .13 + dn * .105, E - d_ * .07 + dn * .095, .019, 6, .7), rod("uprods", "upperarm_L", "gold", S + d_ * .13 + dn * .105, S + d_ * .30 + dn * .101, .034, 8, .8)]
    o.append(lathe("wristring", "hand_L", "gold", [(.085, -.004), (.128, 0), (.136, .018), (.128, .036), (.085, .042)], 12, 3, along(WR + aim * .004, WR + aim)))
    up = Vector((0, 0, 1)); lat = up.cross(aim).normalized(); up = aim.cross(lat).normalized()
    palm = WR + aim * .17
    o.append(loft("palm", "hand_L", "iron", .20, [(0, .055 * q), (1, .105 * q)], [(0, .055 * q), (1, .045 * q)], CHAM, ts=[0, .4, 1], m=frame(WR, palm + aim * .03, lat), dens=.8))
    R = .52
    for i, s in enumerate((-.5, .5)):
        b0 = WR + aim * .035 + lat * s * .10 + up * .070; b1 = palm + lat * s * .105 * q + up * .062 + aim * .03; o.append(rod(f"tendon{i}", "hand_L", "steel", b0, b1, .013, 5, .7))
        a = math.radians(s * 34)
        d1 = (aim * math.cos(a) + lat * math.sin(a) + up * .30).normalized(); d2 = (aim * math.cos(a) + lat * math.sin(a) * .7 - up * .42).normalized()
        p0 = palm + lat * s * .105 * q; p1 = p0 + d1 * R * .52; p2 = p1 + d2 * R * .56
        o += finger(f"fing{i}", (f"fing{i}a_L", f"fing{i}b_L"), p0, p1, p2, lat, .044 * q)
    t0 = WR + aim * .10 - up * .05 * q; t1 = t0 + (aim * .62 - up * .78).normalized() * R * .42; t2 = t1 + (aim - up * .02).normalized() * R * .46
    o += finger("thumb", ("thumba_L", "thumbb_L"), t0, t1, t2, lat, .046 * q)
    return o


COVER = lambda: ((.07, .02), (W * math.cos(math.radians(OPEN)) * .5, .02 - W * math.sin(math.radians(OPEN)) * .36), (W * math.cos(math.radians(OPEN)), -W * math.sin(math.radians(OPEN))))


def half_book():
    o = []; z0 = .02; (hx, hy), (bx, by), (ex, ey) = COVER()
    o.append(leaf("cover", "cover_L", "board", COVER(), z0, ZI, ZO, .10, RISE, m=BM, dens=1.05))
    d = Vector((ex - bx, ey - by, 0)).normalized()
    m = Matrix((d, Vector((0, 0, 1)).cross(d), Vector((0, 0, 1)))).transposed().to_4x4(); m.translation = Vector((ex, ey, 0)); m = BM @ m
    g = .36
    o.append(plate("guardT", "cover_L", "gold", [(.05, ZO + .055), (-g, ZO - .055), (.05, ZO - g)], .175, m, 1.1, .030))
    o.append(plate("guardB", "cover_L", "gold", [(.05, z0 + RISE - .06), (.05, z0 + RISE + g * .9), (-g, z0 + RISE - .12)], .175, m, 1.1, .030))
    zc = (ZO + z0 + RISE) / 2
    o.append(plate("clasp", "cover_L", "steel", [(-.22, zc - .09), (.10, zc - .11), (.19, zc), (.10, zc + .11), (-.22, zc + .09)], .185, m, 1, .024))
    # medallion on the outside of the cover
    t = .52; c = Vector((hx, hy, 0)) * (1 - t) ** 2 + Vector((bx, by, 0)) * 2 * t * (1 - t) + Vector((ex, ey, 0)) * t * t
    dd = ((Vector((bx, by, 0)) - Vector((hx, hy, 0))) * (1 - t) + (Vector((ex, ey, 0)) - Vector((bx, by, 0))) * t).normalized()
    out = Vector((-dd.y, dd.x, 0)); c = c + out * .05 + Vector((0, 0, .80))
    mm = along(c, c + out)
    o.append(lathe("medallion", "cover_L", "gold", [(.205, -.01), (.205, .022), (.165, .030), (.150, .018), (.060, .018), (.045, .050), (0, .058)], 16, 1, BM @ mm, 1))
    ang = math.radians(OPEN)
    for k in range(1, 5):
        a2 = ang + math.radians(5 + 9 * k); w = W * (.955 - .075 * k); x, y = w * math.cos(a2), -w * math.sin(a2)
        path = ((.05, -.04 - .028 * k), (x * .42 - y * .10, y * .22 - .15 - .03 * k), (x, y))
        lo, hi, zo, rise = z0 + .06 + .05 * k, ZI - .05 - .012 * k, ZO - .12 - .035 * k, RISE + .035 * k
        o.append(leaf(f"page{k}", f"page{k}_L", "page", path, lo, hi, zo, .028, rise, .8, n=6, m=BM, dens=1.12))
        # index tab, stepped down page by page like a real ledger
        p1, p2 = Vector((*path[1], 0)), Vector((*path[2], 0)); dt = (p2 - p1).normalized()
        mt = Matrix((dt, Vector((0, 0, 1)).cross(dt), Vector((0, 0, 1)))).transposed().to_4x4(); mt.translation = Vector((x, y, 0))
        zt = zo - .17 - .235 * (k - 1)
        o.append(plate(f"tab{k}", f"page{k}_L", "tab", [(-.02, zt - .085), (.085, zt - .065), (.085, zt + .065), (-.02, zt + .085)], .036, BM @ mt, 1.3))
    return o


def body():
    o = []; z = HIP[1]; r = HIP[0]
    o.append(lathe("hub", "lower", "brass", [(.026, z - .47), (.066, z - .44), (.070, z - .41), (.045, z - .35), (.16, z - .27), (r * .70, z - .17), (r * .86, z - .06), (r * .86, z + .07),
                                            (r * .74, z + .13), (r * .74, UP - .05)], 20, 5, None, 1))
    o.append(lathe("bob", "lower", "neon", [(0, z - .665), (.046, z - .565), (.030, z - .485), (0, z - .465)], 8, 2, None, 1, flat=True))
    o.append(lathe("turntable", "turret", "steel", [(r * .60, UP - .018), (r * .80, UP - .014), (r * .84, UP + .010), (r * .80, UP + .036), (r * .62, UP + .040)], 20, 5))
    o.append(lathe("waist", "turret", "brass", [(.33, .02), (.34, .07), (.235, .14), (.215, .24), (.30, .33), (.31, .42), (.20, .47), (0, .48)], 20, 5, U))
    o.append(loft("core", "torso", "iron", .64, [(0, .27), (.5, .31), (1, .22)], [(0, .23), (.5, .26), (1, .17)], CHAM, ts=[0, .3, .65, 1],
                  m=U @ frame((0, -.04, .38), (0, -.06, 1.02), (1, 0, 0)), dens=.7))
    o.append(tube("beam", "torso", "iron", [U @ Vector(p) for p in ((-.62, -.40, 1.16), (-.36, -.27, .98), (0, -.18, .90), (.36, -.27, .98), (.62, -.40, 1.16))], .09, 8, dens=.6))
    # number drum: five odometer wheels
    X = U @ tr(0, -.258, .605) @ rot("Y", 90)
    wheel = [(.186, -.0575), (.234, -.0575), (.234, -.041), (.207, -.041), (.207, .041), (.234, .041), (.234, .0575), (.186, .0575)]
    for k in range(5):
        P = lathe("wheel", f"wheel{k}", "ivory", wheel, 12, 1, None, 1.35)
        P.smooth = 20
        M = X @ tr(0, 0, (k - 2) * .118) @ rot("Z", 90 + 60 * k + 15)
        if k: [CH.pop() for _ in range(max(P.ch) - min(P.ch) + 1)]; P.ch = [c - min(P.ch) + base for c in P.ch]; P.rep = False
        else: base = min(P.ch)
        P.name = f"wheel{k}"; o.append(P.xf(M))
    o.append(cyl("drumaxle", "torso", "iron", .095, .76, 10, X, .6, bev=.015, rep=2))
    g = gear("drumgear", "wheel4", "steel", .218, 14, .035, .12, .36, X @ tr(0, 0, .318), 1); o.append(g)
    q = g.copy("drumgearR", "wheel0", mirror=True); o.append(q)
    # crystal, its cup and claws
    GM = U @ tr(0, -.34, 1.18) @ rot("X", -4); o.append(gem("crystal", "crystal", "crystal", .255, .34, .62, .33, .27, 6, 3, GM, 1.30, 3.2))
    for i, (a, h, k) in enumerate(((205, 14, 1.0), (262, 20, .78), (318, 15, .92), (28, 17, .85), (152, 19, .70))):
        P = crystal("shard", "torso", "crystal", .054 * k, .030, .17 * k, .14 * k, 5, 5, .10, None, 1.2)
        if i: [CH.pop() for _ in range(max(P.ch) - min(P.ch) + 1)]; P.ch = [c - min(P.ch) + sb for c in P.ch]; P.rep = False
        else: sb = min(P.ch)
        P.name = f"shard{i}"; ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); o.append(P.xf(U @ tr(ca * .155, -.335 + sa * .150, .965) @ rot("Z", a) @ rot("Y", h)))
    # counter window: two rails and pointers frame the row being read
    for i, t in enumerate((20, 50)): p = (-.258 - .262 * math.cos(math.radians(t)), .605 + .262 * math.sin(math.radians(t))); o.append(rod(f"rail{i}", "torso", "gold", U @ Vector((-.335, *p)), U @ Vector((.335, *p)), .0155, 6, .8))
    # punched ledger cards looping out of the drum
    path = [Vector((0, *p)) for p in ((-.452, .455), (-.490, .355), (-.478, .250), (-.410, .175), (-.318, .185), (-.262, .270))]
    for i in range(5):
        P = plate("card", "torso", "steel", [(-.115, -.047), (.115, -.047), (.115, .047), (-.115, .047)], .013, None, 1.35)
        if i: [CH.pop() for _ in range(max(P.ch) - min(P.ch) + 1)]; P.ch = [c - min(P.ch) + cb for c in P.ch]; P.rep = False
        else: cb = min(P.ch)
        P.name = f"card{i}"; a, b = path[i], path[i + 1]; t = (b - a).normalized(); q = Matrix((Vector((1, 0, 0)), t.cross(Vector((1, 0, 0))) * -1, -t)).transposed().to_4x4(); q.translation = (a + b) / 2; o.append(P.xf(U @ q))
    o.append(lathe("cup", "torso", "gold", [(.05, -.06), (.135, -.02), (.165, .05), (.150, .075), (.125, .05)], 12, 3, U @ tr(0, -.335, .905), 1))
    return o


def sided():
    """Left-side parts of the torso, mirrored later."""
    o = []
    pts = [(.20, -.12, .78), (.33, -.24, .90), (.355, -.35, 1.10), (.30, -.385, 1.28), (.25, -.39, 1.36)]
    o.append(tube("claw", "torso", "gold", [U @ Vector(p) for p in pts], .054, 6, [(0, 1), (.7, .8), (1, .16)], 1))
    m = U @ tr(.315, -.125, .775) @ rot("X", 90)
    o.append(gear("cog", "cog_L", "gold", .215, 13, .055, .17, .34, m, 1)); o.append(cyl("cogaxle", "cog_L", "iron", .078, .10, 10, m, .9, bev=.012, rep=2))
    for nm, mt, rr, nt, dg, ph, ov in COGS:
        dist = .215 + rr - ov; p = Vector((.315 + dist * math.cos(math.radians(dg)), -.125, .775 + dist * math.sin(math.radians(dg)))); o.append(gear(nm, f"{nm}_L", mt, rr, nt, .050, .20, .36, U @ tr(*p) @ rot("X", 90) @ rot("Z", ph), 1)); o.append(cyl(nm + "axle", f"{nm}_L", "iron", rr * .40, .095, 8, U @ tr(*p) @ rot("X", 90), .8, bev=.010, rep=2))
    a, b = U @ Vector((.255, .075, .055)), U @ Vector((.330, .030, .93)); o.append(rod("jack", "torso", "steel", a, b, .024, 8, .8)); o.append(rod("jacksleeve", "torso", "brass", a, a.lerp(b, .52), .044, 10, .9)); o.append(cyl("jackcap", "torso", "gold", .054, .030, 10, along(a.lerp(b, .52), b), .9, rep=2))
    o.append(tube("window", "torso", "gold", [U @ Vector((.335, -.258 - .262 * math.cos(math.radians(t)), .605 + .262 * math.sin(math.radians(t)))) for t in (2, 20, 35, 50, 68)], .021, 6, None, .9))
    t = math.radians(35); o.append(lathe("pointer", "torso", "neon", [(0, -.050), (.022, 0), (0, .012)], 6, 2, along(U @ Vector((.300, -.258 - .275 * math.cos(t), .605 + .275 * math.sin(t))), U @ Vector((.6, -.258 - .275 * math.cos(t), .605 + .275 * math.sin(t)))), 1))
    for i, (p, q) in enumerate((((.128, -.334, .932), (.19, -.375, .895)), ((.531, -.443, 1.135), (.50, -.46, 1.06)))): o.append(cyl(f"ferrule{i}", "torso", "gold", .043, .052, 8, along(U @ Vector(p), U @ Vector(q)), .9, bev=.008, rep=2))
    o.append(tube("conduit", "torso", "neon", [U @ p for p in curve(((.13, -.335, .93), (.19, -.375, .895), (.27, -.415, .885), (.36, -.445, .915), (.44, -.46, .98), (.50, -.46, 1.06), (.53, -.445, 1.13)), 14)], .027, 7, None, .9))
    o.append(rod("strutB", "torso", "iron", U @ Vector((.17, .03, .40)), U @ Vector((.17, .12, BZ)), .055, 8, .6))
    m = U @ tr(.27, .12, BZ) @ rot("Y", 90)
    o.append(gear("hingegear", "book", "steel", .165, 12, .055, .17, .4, m, .9))
    return o


def spine():
    o = []; top = ZI + .03
    o.append(cyl("hinge", "book", "iron", .075, .64, 10, U @ tr(0, .12, BZ) @ rot("Y", 90), .6, bev=.012, rep=2))
    o.append(lathe("spine", "book", "board", [(0, -.10), (.15, -.05), (.19, .04), (.19, top), (.14, top + .08), (0, top + .11)], 14, 2, BM, .9))
    for k in range(4):
        P = lathe("rib", "book", "gold", [(.188, -.052), (.232, -.045), (.238, 0), (.232, .045), (.188, .052)], 14, 2, None, .9)
        if k: [CH.pop() for _ in range(max(P.ch) - min(P.ch) + 1)]; P.ch = [c - min(P.ch) + base for c in P.ch]; P.rep = False
        else: base = min(P.ch)
        P.name = f"rib{k}"; o.append(P.xf(BM @ tr(0, 0, .12 + k * (top - .22) / 3)))
    h = BM @ Vector((0, 0, top + .06)); y, z = h.y, h.z
    pts = [(0, y - .14, z + .08), (0, y + .06, z + .10), (.02, y + .22, z - .06), (.05, y + .30, z - .32), (.06, y + .46, z - .54), (.02, y + .72, z - .54), (-.05, y + .96, z - .66)]
    o.append(ribbon("ribbon", ["book", "ribbon1", "ribbon2", "ribbon3", "ribbon4"], "cloth", pts, .16, dens=1))
    o[-1].path = [Vector(p) for p in pts]
    return o


def build_parts():
    CH.clear(); out = []
    lg = leg()
    for i, a in enumerate(LEGA):
        for p in lg: q = p.copy(f"{p.name}_{i}", f"leg{i}_{p.bone}", rot("Z", a)); q.rep = i == 0; out.append(q)
    out += body() + spine()
    S, E, WR, aim = arm_joints(); FA = frame(E, WR, arm_side(E, WR)); at = FA @ tr((WR - E).length * .33, 0, .172); prof = [(.098, -.03), (.102, .018), (.090, .034), (.078, .026), (0, .028)]
    out.append(lathe("gauge", "forearm_L", "gold", prof, 14, 1, at, 1.35)); mir = Matrix.Scale(-1, 4, Vector((1, 0, 0))); out.append(lathe("lens", "forearm_R", "gold", [(.092, -.03), (.096, .022), (.080, .040), (.066, .030), (.040, .052), (0, .058)], 14, 2, mir @ at @ mir, 1.35))
    for src in (arm(), half_book(), sided()):
        for p in src:
            out.append(p); q = p.copy(p.name + "_R", p.bone.replace("_L", "_R"), mirror=True); out.append(q)
    return out


# ------------------------------------------------------------------ bones: name -> (parent, head, tail)
def bones():
    H, K, A, F = solve(*REST); b = {}
    b["root"] = (None, Vector((0, 0, 0)), Vector((0, .3, 0)))
    b["lower"] = ("root", Vector((0, 0, HIP[1])), Vector((0, 0, HIP[1] + .15)))
    for i, a in enumerate(LEGA):
        R = rot("Z", a)
        b[f"leg{i}_hip"] = ("lower", R @ H, R @ (H + Vector((0, 0, .15))))
        b[f"leg{i}_femur"] = (f"leg{i}_hip", R @ H, R @ K); b[f"leg{i}_tibia"] = (f"leg{i}_femur", R @ K, R @ A); b[f"leg{i}_tarsus"] = (f"leg{i}_tibia", R @ A, R @ F)
    b["turret"] = ("root", Vector((0, 0, UP)), Vector((0, 0, UP + .2)))
    b["torso"] = ("turret", Vector((0, 0, UP + .3)), Vector((0, 0, UP + .8)))
    b["crystal"] = ("torso", U @ Vector((0, -.34, 1.18)), U @ Vector((0, -.34, 1.6)))
    for k in range(5): p = U @ Vector(((k - 2) * .118, -.258, .605)); b[f"wheel{k}"] = ("torso", p, p + Vector((.1, 0, 0)))
    b["book"] = ("torso", U @ Vector((0, .12, BZ)), BM @ Vector((0, 0, .5)))
    top = ZI + .03; h = BM @ Vector((0, 0, top + .06)); y, z = h.y, h.z
    rp = [Vector(p) for p in ((0, y + .06, z + .10), (.02, y + .22, z - .06), (.055, y + .38, z - .43), (.02, y + .72, z - .54), (-.05, y + .96, z - .66))]
    for k in range(4): b[f"ribbon{k + 1}"] = ("book" if k == 0 else f"ribbon{k}", rp[k], rp[k + 1])
    S, E, WR, aim = arm_joints()
    for sg, s in (("L", 1), ("R", -1)):
        f = lambda p, s=s: Vector((p[0] * s, p[1], p[2]))
        b[f"cover_{sg}"] = ("book", BM @ Vector((s * .07, .02, 0)), BM @ Vector((s * .07, .02, 1.2)))
        for k in range(1, 5): b[f"page{k}_{sg}"] = ("book", BM @ Vector((s * .05, -.04 - .028 * k, 0)), BM @ Vector((s * .05, -.04 - .028 * k, 1.1)))
        p = U @ Vector((.315 * s, -.125, .775)); b[f"cog_{sg}"] = ("torso", p, p + Vector((0, -.12, 0)))
        for nm, _, rr, _, dg, _, ov in COGS: dist = .215 + rr - ov; p = U @ Vector((s * (.315 + dist * math.cos(math.radians(dg))), -.125, .775 + dist * math.sin(math.radians(dg)))); b[f"{nm}_{sg}"] = ("torso", p, p + Vector((0, -.10, 0)))
        b[f"upperarm_{sg}"] = ("torso", f(S), f(E)); b[f"forearm_{sg}"] = (f"upperarm_{sg}", f(E), f(WR)); b[f"hand_{sg}"] = (f"forearm_{sg}", f(WR), f(WR + aim * .2))
        up = Vector((0, 0, 1)); lat = up.cross(aim).normalized(); up = aim.cross(lat).normalized(); palm = WR + aim * .17; R = .52
        for i, q in enumerate((-.5, .5)):
            a = math.radians(q * 34); d1 = (aim * math.cos(a) + lat * math.sin(a) + up * .30).normalized(); d2 = (aim * math.cos(a) + lat * math.sin(a) * .7 - up * .42).normalized()
            p0 = palm + lat * q * .105 * 1.32; p1 = p0 + d1 * R * .52; p2 = p1 + d2 * R * .56
            b[f"fing{i}a_{sg}"] = (f"hand_{sg}", f(p0), f(p1)); b[f"fing{i}b_{sg}"] = (f"fing{i}a_{sg}", f(p1), f(p2))
        t0 = WR + aim * .10 - up * .05 * 1.32; t1 = t0 + (aim * .62 - up * .78).normalized() * R * .42; t2 = t1 + (aim - up * .02).normalized() * R * .46
        b[f"thumba_{sg}"] = (f"hand_{sg}", f(t0), f(t1)); b[f"thumbb_{sg}"] = (f"thumba_{sg}", f(t1), f(t2))
    return b


# ------------------------------------------------------------------ posing: returns one armature-space matrix per bone
def pivot(p, R): return tr(*p) @ R.to_4x4() @ tr(*-Vector(p))
def basis(d, n):
    d = Vector(d).normalized(); w = d.cross(Vector(n)).normalized(); n = w.cross(d).normalized()
    return Matrix((d, n, w)).transposed()


ARMS = dict(neutral=None,
            reach=dict(E=(1.10, -.52, 1.12), W=(1.04, -1.20, 1.18), aim=(-.02, -1, .04)),
            tap=dict(E=(1.08, -.58, 1.12), W=(.88, -1.08, 1.62), aim=(-.14, -.66, .72)))


def pose(BN, legs=None, yaw=0, lean=5, right="tap", left="reach", close=0.0, fan=1.0, tilt=0.0, sway=0.0):
    """close: 0 open book, 1 folded round the crystal."""
    D = {}
    def put(name, L): p = BN[name][0]; D[name] = (D[p] if p else Matrix()) @ L
    I = Matrix(); put("root", I); put("lower", I)
    H0, K0, A0, F0 = solve(*REST)
    ang = lambda a, b: math.atan2((b - a).z, (b - a).x)
    for i, a in enumerate(LEGA):
        dy, r, z, ln = (legs[i] if legs else (0,) + REST); H, K, A, F = solve(r, z, ln); R = rot("Z", a); n = R.to_3x3() @ Vector((0, 1, 0))
        t = [ang(p, q) - ang(p0, q0) for p, q, p0, q0 in ((H, K, H0, K0), (K, A, K0, A0), (A, F, A0, F0))]
        put(f"leg{i}_hip", pivot(R @ H0, Matrix.Rotation(math.radians(dy), 3, "Z")))
        put(f"leg{i}_femur", pivot(R @ H0, Matrix.Rotation(-t[0], 3, n)))
        put(f"leg{i}_tibia", pivot(R @ K0, Matrix.Rotation(-(t[1] - t[0]), 3, n))); put(f"leg{i}_tarsus", pivot(R @ A0, Matrix.Rotation(-(t[2] - t[1]), 3, n)))
    put("turret", pivot((0, 0, UP), Matrix.Rotation(math.radians(yaw), 3, "Z")))
    put("torso", pivot((0, 0, UP), Matrix.Rotation(math.radians(lean), 3, "X")))
    put("crystal", I); [put(f"wheel{k}", I) for k in range(5)]
    put("book", pivot(BN["book"][1], Matrix.Rotation(math.radians(tilt), 3, "X")))
    for k in range(4): put(f"ribbon{k + 1}", pivot(BN[f"ribbon{k + 1}"][1], Matrix.Rotation(math.radians(sway), 3, "X")))
    ax = (BM.to_3x3() @ Vector((0, 0, 1))).normalized()
    for sg, s in (("L", 1), ("R", -1)):
        c = close * 46
        put(f"cover_{sg}", pivot(BN[f"cover_{sg}"][1], Matrix.Rotation(math.radians(-s * c), 3, ax)))
        for k in range(1, 5):
            gap = 5 + 9 * k; want = c + close * (2.0 * k) - close * gap       # pages stack against the cover as it folds
            put(f"page{k}_{sg}", pivot(BN[f"page{k}_{sg}"][1], Matrix.Rotation(math.radians(-s * (want if close else (fan - 1) * gap)), 3, ax)))
        [put(f"{q}_{sg}", I) for q in ("cog", "cogb", "cogc")]
        A = left if sg == "L" else right
        if isinstance(A, str): A = ARMS[A]
        else: a0, a1, q = ARMS[A[0]], ARMS[A[1]], A[2]; A = {k_: tuple(u_ + (v_ - u_) * q for u_, v_ in zip(a0[k_], a1[k_])) for k_ in a0}      # blend of two arm poses
        S, E, WR, aim = arm_joints(); m = Vector((s, 1, 1)); f = lambda p: Vector((p[0] * s, p[1], p[2]))
        S, E, WR, aim = f(S), f(E), f(WR), f(aim)
        if A is None: [put(f"{q}_{sg}", I) for q in ("upperarm", "forearm", "hand")]
        else:
            Et, Wt, at = f(U @ Vector(A["E"])), f(U @ Vector(A["W"])), f(A["aim"]); n0 = (E - S).cross(WR - E)
            d1 = (Et - S).normalized(); E1 = S + d1 * L_UP; d2 = (Wt - E1).normalized(); n1 = d1.cross(d2)
            R1 = basis(d1, n1) @ basis(E - S, n0).transposed(); R2 = basis(d2, n1) @ basis(WR - E, n0).transposed()
            W1 = E1 + d2 * L_FO; upv = Vector((0, 0, 1)); l0 = upv.cross(aim); l1 = upv.cross(at); l1 = l1 if l1.length > .1 else Vector((s, 0, 0))
            R3 = basis(at, l1) @ basis(aim, l0).transposed(); T = D["torso"]
            D[f"upperarm_{sg}"] = T @ pivot(S, R1); D[f"forearm_{sg}"] = T @ tr(*E1) @ R2.to_4x4() @ tr(*-E); D[f"hand_{sg}"] = T @ tr(*W1) @ R3.to_4x4() @ tr(*-WR)
        for q in ("fing0a", "fing0b", "fing1a", "fing1b", "thumba", "thumbb"): put(f"{q}_{sg}", I)
    return D
