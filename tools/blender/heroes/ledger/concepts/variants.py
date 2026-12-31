"""The four concepts of phase 1, 2026-12-23: four silhouettes on one five-legged chassis. Older than the kit, so they build Blender
objects; hero.py turns them into Parts."""
from shapes_v1 import *

UP = 1.42  # turntable height for scale 1 legs


# ------------------------------------------------------------------ legs
def solve(P, r, z, lean):
    """Planar 3-link IK. Tarsus leans `lean` degrees out from vertical, then two-bone IK for the knee."""
    v = lambda p: Vector((p[0], 0, p[1]))
    H, K0, A0, F0 = v(P["hip"]), v(P["knee"]), v(P["ankle"]), v(P["foot"])
    l1, l2, l3 = (K0 - H).length, (A0 - K0).length, (F0 - A0).length
    F = Vector((r, 0, z))
    a = math.radians(lean)
    A = F + Vector((-math.sin(a), 0, math.cos(a))) * l3
    d = A - H
    D = min(d.length, (l1 + l2) * .999)
    base = math.atan2(d.z, d.x)
    c = max(-1, min(1, (l1 * l1 + D * D - l2 * l2) / (2 * l1 * D)))
    th = base + math.acos(c)
    K = H + Vector((math.cos(th), 0, math.sin(th))) * l1
    return H, K, A, F


def leg(i, ang, parent, M, P):
    root = empty(f"leg{i}", parent=parent)
    dy, r, z, lean = P["pose"][i]
    root.matrix_local = rot("Z", ang + dy)
    H, K, A, F = solve(P, P["foot"][0] + r, z, lean)
    side = Vector((0, 1, 0))
    b = P.get("bulk", 1.0)
    lat = rot("X", 90)

    # coxa
    cyl(f"leg{i}_coxa", .155 * b, .27 * b, M["dark"], 18, root, tr(*H) @ lat, .015)
    rod(f"leg{i}_strut", (H.x - .22, 0, H.z - .02), H, .10 * b, M["dark"], 12, root)
    # femur
    L = (K - H).length
    fm = frame(H, K, side)
    loft(f"leg{i}_femur", L, [(0, .070 * b), (.22, .058 * b), (.68, .105 * b), (1, .075 * b)],
         [(0, .095 * b), (.2, .080 * b), (.62, .150 * b), (1, .095 * b)], M["body"], bow=.07, sect=CHAMFER, n=12,
         parent=root, matrix=fm, bevel=.008)
    p0, p1 = fm @ Vector((.05, 0, -.17 * b)), fm @ Vector((L * .66, 0, -.10 * b))
    rod(f"leg{i}_piston", p0, p1, .032 * b, M["dark"], 10, root)
    # knee
    gear(f"leg{i}_kneegear", .195 * b, 12, .085 * b, M["dark"], .17, .30, root, tr(*K) @ lat, .006)
    cyl(f"leg{i}_kneeaxle", .095 * b, .235 * b, M["body"], 14, root, tr(*K) @ lat, .012)
    # knee spur
    d = ((K - H).normalized() * 1.0 + Vector((.45, 0, .55))).normalized()
    sp = K + d * P.get("spur", .34)
    loft(f"leg{i}_spur", (sp - K).length, [(0, .055 * b), (1, .004)], [(0, .105 * b), (.35, .075 * b), (1, .005)],
         M["body"], bow=.02, sect=BLADE, n=6, parent=root, matrix=frame(K, sp, side), bevel=0)
    # tibia
    L2 = (A - K).length
    tm = frame(K, A, side)
    loft(f"leg{i}_tibia", L2, [(0, .062 * b), (.16, .085 * b), (.7, .046 * b), (1, .040 * b)],
         [(0, .10 * b), (.16, .155 * b), (.6, .085 * b), (1, .058 * b)], M["body"], bow=.10, sect=KEEL, n=12,
         parent=root, matrix=tm, bevel=.006)
    q0, q1 = tm @ Vector((L2 * .18, 0, -.15 * b)), tm @ Vector((L2 * .80, 0, -.045 * b))
    rod(f"leg{i}_piston2", q0, q1, .024 * b, M["dark"], 8, root)
    # ankle + talon
    cyl(f"leg{i}_ankle", .085 * b, .15 * b, M["dark"], 14, root, tr(*A) @ lat, .010)
    L3 = (F - A).length
    loft(f"leg{i}_tarsus", L3, [(0, .040 * b), (.14, .055 * b), (.55, .032 * b), (1, .004)],
         [(0, .055 * b), (.14, .100 * b), (.55, .055 * b), (1, .006)], M["body"], bow=.045, sect=BLADE, n=10,
         parent=root, matrix=frame(A, F, side), bevel=0)
    return root


# per leg: yaw offset, extra reach, foot height, tarsus lean
SCUTTLE = [(5, .06, 0, 12), (-7, -.08, 0, 7), (5, .12, 0, 16), (-9, .10, 0, 14), (-3, .54, .46, 27)]
REST = [(0, 0, 0, 12)] * 5


def chassis(root, M, P):
    z = P["hip"][1]
    b = P.get("bulk", 1.0)
    r = P["hip"][0]
    prof = [(0, z - .62), (.035, z - .56), (.075, z - .44), (.05, z - .36), (.16, z - .27), (r * .70, z - .17),
            (r * .86, z - .06), (r * .86, z + .07), (r * .74, z + .15), (r * .74, P["up"] - .02)]
    lathe("hub", prof, M["body"], 30, root, bevel=.008)
    band("turntable", r * .80, .055, .16, M["dark"], 40, root, tr(0, 0, P["up"] - .015), .006)
    for i in range(5):
        # front is -Y; the gap between legs 0 and 4 faces forward, leg 2 points straight back
        leg(i, -90 + 36 + 72 * i, root, M, P)


# ------------------------------------------------------------------ arms
def arm(side, parent, M, S, E, W, aim, fingers=2, bulk=1.3, pauldron=.22, reach=.52, spread=34):
    sg = "R" if side < 0 else "L"
    flip = lambda p: Vector((p[0] * side, p[1], p[2]))
    S, E, W, aim = flip(S), flip(E), flip(W), flip(aim).normalized()
    outward = Vector((side, 0, 0))
    sphere(f"arm{sg}_shoulder", .125 * bulk, M["dark"], parent, tr(*S), 16)
    if pauldron:
        prof = [(pauldron, -.02), (pauldron * 1.02, .03), (pauldron * .86, .12), (pauldron * .5, .185), (0, .21)]
        d = (outward * .75 + Vector((0, 0, 1))).normalized()
        m = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        m.translation = S + d * .02
        lathe(f"arm{sg}_pauldron", prof, M["plate"], 20, parent, m, .008)
    n = (E - S).cross(W - E).normalized()
    L = (E - S).length
    loft(f"arm{sg}_upper", L, [(0, .055 * bulk), (.6, .068 * bulk), (1, .055 * bulk)],
         [(0, .06 * bulk), (.6, .078 * bulk), (1, .06 * bulk)], M["dark"], sect=CHAMFER, n=6, parent=parent,
         matrix=frame(S, E, n), bevel=.006)
    q = n.to_track_quat("Z", "Y").to_matrix().to_4x4()
    q.translation = E
    gear(f"arm{sg}_elbow", .125 * bulk, 10, .075 * bulk, M["dark"], .18, .3, parent, q, .005)
    cyl(f"arm{sg}_elbowaxle", .06 * bulk, .17 * bulk, M["body"], 12, parent, q, .008)
    L = (W - E).length
    loft(f"arm{sg}_fore", L, [(0, .055 * bulk), (.30, .110 * bulk), (.78, .100 * bulk), (.90, .135 * bulk), (1, .125 * bulk)],
         [(0, .060 * bulk), (.30, .135 * bulk), (.78, .110 * bulk), (.90, .150 * bulk), (1, .135 * bulk)], M["body"],
         sect=CHAMFER, n=14, parent=parent, matrix=frame(E, W, n), bevel=.006)
    # hand
    up = (aim.cross(outward * side)).normalized()
    if up.z < 0:
        up = -up
    lat = up.cross(aim).normalized()
    palm = W + aim * .13 * bulk
    loft(f"arm{sg}_palm", .17 * bulk, [(0, .045 * bulk), (1, .085 * bulk)], [(0, .045 * bulk), (1, .04 * bulk)], M["dark"],
         n=3, parent=parent, matrix=frame(W, palm + aim * .02, lat), bevel=.006)
    for k in range(fingers):
        u = k - (fingers - 1) / 2
        a = math.radians(u * spread)
        ln = reach
        d1 = (aim * math.cos(a) + lat * math.sin(a) + up * .30).normalized()
        d2 = (aim * math.cos(a) + lat * math.sin(a) * .7 - up * .42).normalized()
        b0 = palm + lat * u * .105 * bulk
        b1 = b0 + d1 * ln * .52
        b2 = b1 + d2 * ln * .56
        finger(f"arm{sg}_f{k}", b0, b1, b2, lat, .044 * bulk, M, parent)
    t0 = W + aim * .08 - up * .05 * bulk
    t1 = t0 + (aim * .62 - up * .78).normalized() * reach * .42
    t2 = t1 + (aim * 1.0 - up * .02).normalized() * reach * .46
    finger(f"arm{sg}_t", t0, t1, t2, lat, .046 * bulk, M, parent)


def finger(name, a, b, c, lat, r, M, parent):
    """Two rods, a knuckle and a rounded stylus tip."""
    m = lat.to_track_quat("Z", "Y").to_matrix().to_4x4()
    m.translation = b
    loft(name + "a", (b - a).length, [(0, r), (.5, r * .80), (1, r * .95)], [(0, r), (.5, r * .85), (1, r)], M["body"], n=4,
         parent=parent, matrix=frame(a, b, lat))
    cyl(name + "k", r * 1.30, r * 2.1, M["dark"], 12, parent, m, .004)
    loft(name + "b", (c - b).length, [(0, r * .90), (.62, r * .80), (.70, r * 1.02), (.80, r * .98), (1, r * .26)],
         [(0, r * .95), (.62, r * .85), (.70, r * 1.08), (.80, r * 1.02), (1, r * .26)], M["body"], n=12, parent=parent,
         matrix=frame(b, c, lat))


# ------------------------------------------------------------------ helpers for the uppers
def leaf(name, side, path, z0, zi, zo, thick, mat, parent, bevel=0.0, ease=.7, n=14, rise=0.0):
    """Curved page: `path` is a quadratic Bezier in XY (gutter, bulge, edge), extruded in Z.
    The top edge climbs from zi at the gutter to zo at the outer edge."""
    p0, p1, p2 = [Vector((x * side, y, 0)) for x, y in path]
    bm = bmesh.new()
    rows = []
    for i in range(n + 1):
        t = i / n
        c = p0 * (1 - t) ** 2 + p1 * 2 * t * (1 - t) + p2 * t * t
        d = ((p1 - p0) * (1 - t) + (p2 - p1) * t).normalized()
        nn = Vector((-d.y, d.x, 0)) * thick / 2
        top = zi + (zo - zi) * t ** ease
        bot = z0 + rise * t ** 1.25
        rows.append([bm.verts.new(c + nn + Vector((0, 0, z))) if k else bm.verts.new(c - nn + Vector((0, 0, z)))
                     for k, z in ((0, bot), (1, bot), (1, top), (0, top))])
    for r, q in zip(rows, rows[1:]):
        for k in range(4):
            bm.faces.new((r[k], q[k], q[(k + 1) % 4], r[(k + 1) % 4]))
    bm.faces.new(rows[0])
    bm.faces.new(rows[-1])
    return mesh_obj(name, bm, mat, parent, None, 40, bevel)


def two_arms(up, M, S, right, left, **kw):
    """right/left = (elbow, wrist, aim). Hands sit above knee height so the torso can turn freely."""
    arm(-1, up, M, S, *right, **kw)
    arm(1, up, M, S, *left, **kw)


# ------------------------------------------------------------------ A: Orrery
def upper_A(up, M):
    lathe("waist", [(.32, 0), (.32, .07), (.18, .15), (.13, .28), (.18, .36), (.30, .42), (.30, .50), (.20, .58), (0, .62)],
          M["body"], 24, up, bevel=.006)
    gear("dial", .40, 18, .07, M["dark"], .13, .3, up, tr(0, 0, .33), .006)
    c = Vector((0, .02, 1.32))
    R = .84
    pts = [(math.sin(a) * R, .10, c.z - math.cos(a) * R) for a in [math.radians(x) for x in range(-94, 95, 8)]]
    tube("yoke", pts, .062, M["dark"], 10, up)
    tilt = tr(*c) @ rot("X", 90 - 16)
    band("ring_outer", .77, .17, .10, M["body"], 60, up, tilt, .012)
    band("ring_mid", .585, .10, .06, M["dark"], 48, up, tr(*c) @ rot("Y", 26) @ rot("X", 34), .006)
    for k in range(-3, 4):
        a = math.radians(k * 25)
        ln = .44 - abs(k) * .06
        d = Vector((math.sin(a), math.cos(a), 0))
        p0, p1 = tilt @ (d * .79), tilt @ (d * (.79 + ln))
        loft(f"ray{k}", ln, [(0, .042), (1, .004)], [(0, .088), (1, .006)], M["body"], sect=BLADE,
             n=3, parent=up, matrix=frame(p0, p1, tilt.to_3x3() @ Vector((0, 0, 1))))
    crystal("crystal", .235, .40, .54, .46, M["crystal"], 6, up, tr(0, 0, c.z - .27), 3)
    for s in (-1, 1):
        cyl(f"trunnion{s}", .13, .17, M["dark"], 18, up, tr(s * .85, .06, c.z) @ rot("Y", 90), .010)
    two_arms(up, M, (.92, .0, 1.24), ((1.18, -.40, 1.12), (.90, -.88, 1.66), (-.14, -.66, .72)),
             ((1.16, -.38, 1.14), (.70, -1.06, 1.24), (-.12, -1, .02)), bulk=1.15, pauldron=.19)
    rod("tail", (0, .10, .54), (0, .56, .96), .05, M["dark"], 10, up)
    gear("tailgear", .24, 12, .09, M["dark"], .17, .45, up, tr(0, .58, 1.00) @ rot("X", 58), .006)


# ------------------------------------------------------------------ B: Difference Engine
def upper_B(up, M):
    body = empty("bodyB", parent=up)
    body.matrix_local = rot("X", 13)
    lathe("barrel", [(.28, 0), (.36, .06), (.48, .20), (.60, .42), (.65, .66), (.62, .90), (.50, 1.10), (.32, 1.21), (0, 1.25)],
          M["body"], 32, body, bevel=.008, squash=(1, .88))
    for z, r in ((.36, .615), (.92, .625)):
        band(f"hoop{z}", r, .08, .08, M["dark"], 44, body, tr(0, 0, z) @ Matrix.Diagonal((1, .88, 1, 1)), .006)
    for k, (a, h, rr) in enumerate(((-56, 1.70, .185), (0, 2.02, .205), (56, 1.70, .185))):
        rad = math.radians(a)
        x, y = math.sin(rad) * .56, math.cos(rad) * .50
        rod(f"col{k}", (x, y, .30), (x, y, h), rr * .66, M["dark"], 14, body)
        nd = 5 if k != 1 else 6
        pitch = (h - .62) / (nd - 1)
        for j in range(nd):
            gear(f"drum{k}_{j}", rr, 12, pitch * .60, M["body"], .12, .5, body, tr(x, y, .52 + pitch * j) @ rot("Z", j * 11), .005)
        lathe(f"cap{k}", [(rr * 1.18, h + .03), (rr * 1.18, h + .09), (rr * .62, h + .15), (rr * .30, h + .19), (rr * .16, h + .34), (0, h + .37)],
              M["plate"], 18, body, tr(x, y, 0))
    m = tr(0, -.40, .90) @ rot("X", 56)
    band("collar", .32, .20, .09, M["dark"], 32, body, m @ tr(0, 0, .03), .010)
    crystal("crystal", .25, .20, .56, .46, M["crystal"], 6, body, m, 5)
    two_arms(up, M, (.70, -.20, 1.06), ((1.16, -.50, 1.06), (.98, -1.02, 1.56), (-.12, -.74, .60)),
             ((1.12, -.46, 1.06), (.82, -1.14, 1.14), (-.10, -1, .0)), bulk=1.62, pauldron=.30, reach=.44)


# ------------------------------------------------------------------ C: Shard
def upper_C(up, M):
    lathe("cup", [(.26, 0), (.26, .05), (.17, .12), (.22, .22), (.42, .36), (.52, .54), (.49, .58), (.35, .48), (0, .42)], M["body"], 28,
          up, bevel=.008)
    m = tr(0, .05, .56) @ rot("X", -8)
    crystal("crystal", .35, .30, 1.38, .84, M["crystal"], 6, up, m, 7, lean=(.03, .06))
    for k, (x, y, r, h, tx, ty, sd) in enumerate(((-.31, .18, .14, .54, -20, -17, 2), (.32, .16, .12, .42, 17, -20, 4),
                                                 (.02, .40, .17, .74, 0, -26, 8))):
        crystal(f"shard{k}", r, .2, h, h * .45, M["crystal"], 6, up, tr(x, y, .50) @ rot("Y", tx) @ rot("X", ty), sd)
    collar = tr(0, .02, 1.22) @ rot("X", 6)
    gear("collar", .66, 20, .11, M["body"], .12, .74, up, collar, .010)
    for k in range(5):
        a = math.radians(90 + 72 * k)
        c, s = math.cos(a), math.sin(a)
        pts = [(c * r, s * r, z) for r, z in ((.42, .48), (.51, .70), (.56, .94), (.54, 1.16), (.44, 1.36), (.36, 1.48))]
        tube(f"claw{k}", pts, .060, M["dark"], 8, up, taper=[(0, 1), (.7, .8), (1, .10)])
    two_arms(up, M, (.66, -.12, 1.26), ((1.08, -.44, 1.18), (.84, -.94, 1.70), (-.14, -.66, .72)),
             ((1.06, -.42, 1.20), (.70, -1.10, 1.30), (-.12, -1, .02)), bulk=1.25, pauldron=.19)


# ------------------------------------------------------------------ D: Open Ledger
def upper_D(up, M, tilt=34, W=1.24, zi=1.20, zo=1.56, rise=.30, open_deg=20):
    lathe("waist", [(.32, 0), (.33, .07), (.23, .14), (.21, .24), (.31, .34), (.31, .44), (0, .46)], M["body"], 26, up, bevel=.008)
    back = empty("book", parent=up)
    bookm = tr(0, .12, .55) @ rot("X", -tilt)
    back.matrix_local = bookm
    top = zi + .03
    lathe("spine", [(0, -.10), (.15, -.05), (.19, .04), (.19, top), (.14, top + .08), (0, top + .11)], M["body"], 20, back, bevel=.008)
    for k in range(4):
        band(f"rib{k}", .205, .10, .065, M["dark"], 26, back, tr(0, 0, .12 + k * (top - .22) / 3), .006)
    z0 = .02
    ang = math.radians(open_deg)
    ex, ey = W * math.cos(ang), -W * math.sin(ang)
    for s in (-1, 1):
        sg = "L" if s > 0 else "R"
        leaf(f"cover{sg}", s, ((.07, .02), (ex * .5, .02 + ey * .36), (ex, ey)), z0, zi, zo, .10, M["plate"], back, .014, rise=rise)
        e = Vector((ex * s, ey, 0))
        d = Vector(((ex * .5) * s, ey * .64 - .02, 0)).normalized()
        m = Matrix((d, Vector((0, 0, 1)).cross(d), Vector((0, 0, 1)))).transposed().to_4x4()
        m.translation = e
        g = .36
        plate(f"guardT{sg}", [(.05, zo + .055), (-g, zo - .055), (.05, zo - g)], .165, M["body"], back, m, .012)
        plate(f"guardB{sg}", [(.05, z0 + rise - .06), (.05, z0 + rise + g * .9), (-g, z0 + rise - .12)], .165, M["body"], back, m, .012)
        zc = (zo + z0 + rise) / 2
        plate(f"clasp{sg}", [(-.22, zc - .09), (.10, zc - .11), (.19, zc), (.10, zc + .11), (-.22, zc + .09)], .175, M["dark"], back, m, .012)
        for k in range(1, 5):
            a2 = ang + math.radians(5 + 9 * k)
            w = W * (.955 - .075 * k)
            x, y = w * math.cos(a2), -w * math.sin(a2)
            bulge = (x * .42 - y * .10, y * .22 - .15 - .03 * k)
            leaf(f"page{sg}{k}", s, ((.05, -.04 - .028 * k), bulge, (x, y)), z0 + .06 + .05 * k, zi - .05 - .012 * k,
                 zo - .12 - .035 * k, .030, M["dark"] if k % 2 else M["body"], back, 0, ease=.8, rise=rise * 1.0 + .035 * k)
    # engine block, shoulder beam, number drum
    loft("core", .62, [(0, .27), (.5, .31), (1, .22)], [(0, .23), (.5, .26), (1, .17)], M["dark"], n=6, parent=up,
         matrix=frame((0, -.04, .38), (0, -.06, 1.00), (1, 0, 0)), bevel=.012)
    tube("beam", [(-.60, -.38, 1.14), (-.36, -.26, .98), (0, -.18, .90), (.36, -.26, .98), (.60, -.38, 1.14)], .090, M["dark"], 10, up)
    cyl("drum", .185, .58, M["dark"], 26, up, tr(0, -.28, .60) @ rot("Y", 90), .010)
    for k in range(-2, 3):
        gear(f"wheel{k}", .225, 16, .080, M["body"], .09, .5, up, tr(k * .115, -.28, .60) @ rot("Y", 90) @ rot("Z", k * 9), .005)
    crystal("crystal", .25, .34, .66, .54, M["crystal"], 6, up, tr(0, -.34, 1.18) @ rot("X", -4), 3)
    for s in (-1, 1):
        pts = [(s * .20, -.12, .78), (s * .35, -.26, .92), (s * .36, -.36, 1.14), (s * .27, -.39, 1.34)]
        tube(f"cradle{s}", pts, .052, M["body"], 8, up, taper=[(0, 1), (.7, .8), (1, .15)])
    two_arms(up, M, (.62, -.40, 1.16), ((1.08, -.58, 1.12), (.88, -1.08, 1.62), (-.14, -.66, .72)),
             ((1.06, -.56, 1.12), (.72, -1.22, 1.22), (-.12, -1, .02)), bulk=1.32, pauldron=.21)
    # ribbon bookmark trailing from the head of the spine
    h = bookm @ Vector((0, 0, top + .06))
    y, z = h.y, h.z
    pts = [(0, y - .14, z + .08), (0, y + .06, z + .10), (.02, y + .22, z - .06), (.05, y + .30, z - .32), (.06, y + .46, z - .54),
           (.02, y + .72, z - .54), (-.05, y + .96, z - .66)]
    ribbon("ribbon", pts, .16, M["ribbon"], up)


def ribbon(name, pts, half, mat, parent, thick=.022, n=20):
    """Swallow-tailed cloth strip through points (Catmull-Rom)."""
    P = [Vector(p) for p in pts]
    P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]
    bm = bmesh.new()
    rows = []
    for i in range(n + 1):
        u = i / n * (len(P) - 3)
        k = min(int(u), len(P) - 4)
        t = u - k
        a, b, c, d = P[k:k + 4]
        p = .5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
        w = half * (1 + .25 * i / n)
        notch = .16 if i == n else 0
        q = [Vector((-w, notch, 0)), Vector((0, 0, 0)), Vector((w, notch, 0))]
        rows.append([[bm.verts.new(p + o + Vector((0, 0, z))) for o in q] for z in (-thick / 2, thick / 2)])
    for r, s in zip(rows, rows[1:]):
        for j in range(2):
            bm.faces.new((r[1][j], r[1][j + 1], s[1][j + 1], s[1][j]))
            bm.faces.new((r[0][j + 1], r[0][j], s[0][j], s[0][j + 1]))
        bm.faces.new((r[0][0], r[1][0], s[1][0], s[0][0]))
        bm.faces.new((r[1][2], r[0][2], s[0][2], s[1][2]))
    for r in (rows[0], rows[-1]):
        for j in range(2):
            bm.faces.new((r[0][j], r[0][j + 1], r[1][j + 1], r[1][j]))
    return mesh_obj(name, bm, mat, parent, None, 60)


# ------------------------------------------------------------------ assemble
LEGS = {
    "A": dict(hip=(.42, 1.24), knee=(1.10, 1.96), ankle=(1.66, .82), foot=(1.86, 0), bulk=.98, spur=.20, up=1.44),
    "B": dict(hip=(.52, 1.02), knee=(1.32, 1.62), ankle=(1.96, .68), foot=(2.16, 0), bulk=1.28, spur=.18, up=1.40),
    "C": dict(hip=(.42, 1.16), knee=(1.16, 1.98), ankle=(1.76, .88), foot=(1.98, 0), bulk=.92, spur=.22, up=1.34),
    "D": dict(hip=(.44, 1.16), knee=(1.18, 1.84), ankle=(1.78, .78), foot=(1.98, 0), bulk=1.10, spur=.20, up=1.35),
}
NAMES = {"A": "Orrery", "B": "Engine", "C": "Shard", "D": "Open Ledger"}
UPPER = {"A": upper_A, "B": upper_B, "C": upper_C, "D": upper_D}


def build(key, M, pose=None, lean=5, twist=0):
    M.setdefault("ribbon", M["plate"])
    root = empty(f"Ledger_{key}")
    low = empty("lower", parent=root)
    P = dict(LEGS[key], pose=pose or SCUTTLE)
    chassis(low, M, P)
    turn = empty("turntable_pivot", (0, 0, P["up"]), root)
    up = empty("upper", parent=turn)
    up.matrix_local = rot("X", lean)
    UPPER[key](up, M)
    turn.rotation_euler.z = math.radians(twist)
    return root, low, turn


def footman(M, loc=(0, 0, 0), yaw=0, scale=1.0, key="body"):
    """1.8 m stand-in infantry for scale: helmet, torso, legs, shield, spear."""
    r = empty("footman", loc)
    r.rotation_euler = (0, 0, math.radians(yaw))
    r.scale = (scale,) * 3
    m = M[key]
    sphere("fh", .125, m, r, tr(0, 0, 1.62), 14, (1, 1, 1.15))
    loft("ft", .62, [(0, .15), (.75, .235), (1, .10)], [(0, .11), (.75, .14), (1, .07)], m, n=6, parent=r,
         matrix=frame((0, 0, .88), (0, 0, 1.50), (1, 0, 0)))
    loft("fs", .30, [(0, .20), (1, .16)], [(0, .15), (1, .12)], m, n=2, parent=r, matrix=frame((0, 0, .64), (0, 0, .94), (1, 0, 0)))
    for s in (-1, 1):
        loft("fl", .88, [(0, .06), (.5, .085), (1, .09)], [(0, .10), (.08, .07), (.5, .085), (1, .10)], m, n=5, parent=r,
             matrix=frame((s * .12, 0, 0), (s * .10, 0, .88), (1, 0, 0)))
        rod("fa", (s * .25, 0, 1.40), (s * .33, -.10, 1.06), .055, m, 8, r)
    cyl("fsh", .30, .05, m, 20, r, tr(.36, -.20, 1.12) @ rot("X", 90))
    rod("fsp", (-.36, -.16, .10), (-.36, -.16, 2.25), .022, m, 6, r)
    return r
