"""shapes.py: the pieces a hero is built from.

Every function returns a Part: corners, faces, UV charts measured in metres, ONE bone, ONE metal (or cloth, page, glow).
Because a chart knows its size in metres, a line drawn 2 cm wide is 2 cm wide on every piece.
Metres, Z up, the hero faces -Y, his left hand is on +X.

    loft    a limb or beam along +X with its own width and height at every point      lathe  anything turned: domes, rings, cups
    cyl rod axles, rods, sleeves                                                      gear   a cog with real teeth
    plate   a flat shape with thickness, bevel gives it a sloped rim                  leaf   a curved sheet: book covers, pages, capes of metal
    tube    a bent pipe                                                               ribbon cloth on a chain of bones
    gem     a cut crystal with wide and narrow facets                                 crystal a rough shard
    drape   cloth given by a formula: skirts, cloaks, capes
    from_object  a mesh made elsewhere, with its own UVs and weights. A human body: see body.py

pack() lays all charts on one sheet as large as they go. LOD = 1 builds the light model on the same charts.
"""
import bpy, math, random
from mathutils import Vector, Matrix

TAU = math.tau
CH = []          # global chart list
LOD = 0          # 1 builds the light version on the same charts


def tr(*v): return Matrix.Translation(Vector(v))
def rot(axis, deg): return Matrix.Rotation(math.radians(deg), 4, axis)


def frame(p0, p1, side):
    p0, p1, side = Vector(p0), Vector(p1), Vector(side)
    x = (p1 - p0).normalized()
    z = x.cross(side).normalized()
    y = z.cross(x).normalized()
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = p0
    return m


def along(p0, p1):
    """Matrix with +Z from p0 to p1, origin at p0."""
    p0, p1 = Vector(p0), Vector(p1)
    m = (p1 - p0).to_track_quat("Z", "Y").to_matrix().to_4x4()
    m.translation = p0
    return m


def keys(k, t):
    if not isinstance(k, (list, tuple)): return k
    if t <= k[0][0]: return k[0][1]
    for (a, va), (b, vb) in zip(k, k[1:]):
        if t <= b:
            u = (t - a) / (b - a); u = u * u * (3 - 2 * u)
            return va + (vb - va) * u
    return k[-1][1]


def reset():
    """Forget all charts: before a model is built."""
    CH.clear()


def share(P, first):
    """P has the same shape as `first`, made earlier. It wears the same painted charts, its own go back."""
    n = max(P.ch) - min(P.ch) + 1; assert max(P.ch) == len(CH) - 1, "share() right after the piece is made"
    del CH[-n:]; a, b = min(P.ch), min(first.ch); P.ch = [c - a + b for c in P.ch]; P.rep = False; return P


def chart(part, tag, w, h, dens=1.0, **meta):
    CH.append(dict(id=len(CH), name=f"{part.name}.{tag}", part=part.name, tag=tag, mat=part.mat, w=max(w, 1e-3), h=max(h, 1e-3),
                   dens=dens * part.dens, **meta))
    return len(CH) - 1


class Part:
    def __init__(s, name, bone, mat, dens=1.0):
        s.name, s.bone, s.mat, s.dens = name, bone, mat, dens
        s.v, s.f, s.uv, s.ch, s.rep = [], [], [], [], True
        s.weights = None          # optional: list of {bone: w} per vertex
        s.smooth = 35
        s.round = False
        s.hem = None              # for cloth: from this face on they are its inside and its hem

    def face(s, idx, uv, ch):
        s.f.append(tuple(idx)); s.uv.append([tuple(u) for u in uv]); s.ch.append(ch)

    def xf(s, m):
        s.v = [m @ Vector(p) for p in s.v]; return s

    def copy(s, name, bone, m=None, mirror=False):
        q = Part(name, bone, s.mat, s.dens)
        q.v = [Vector(p) for p in s.v]; q.f = list(s.f); q.uv = [list(u) for u in s.uv]; q.ch = list(s.ch)
        q.rep, q.smooth, q.round = False, s.smooth, s.round
        q.weights = None if s.weights is None else [dict(w) for w in s.weights]
        if m is not None: q.xf(m)
        if mirror:
            q.v = [Vector((-p.x, p.y, p.z)) for p in q.v]
            q.f = [f[::-1] for f in q.f]; q.uv = [u[::-1] for u in q.uv]
        return q


# ------------------------------------------------------------------ sections (start at the underside so the seam hides)
CHAM = [(.55, -1), (1, -.55), (1, .55), (.55, 1), (-.55, 1), (-1, .55), (-1, -.55), (-.55, -1)]
KEEL = [(0, -1), (.6, -.8), (1, .15), (.62, .9), (0, 1.12), (-.62, .9), (-1, .15), (-.6, -.8)]
BLADE = [(0, -1), (.5, -.75), (1, 0), (.45, .8), (0, 1.15), (-.45, .8), (-1, 0), (-.5, -.75)]
ARCH = [(.9, -.55), (1, .1), (.55, .85), (0, 1.02), (-.55, .85), (-1, .1), (-.9, -.55)]
HEX = [(.5, -.87), (1, 0), (.5, .87), (-.5, .87), (-1, 0), (-.5, -.87)]


def loft(name, bone, mat, L, width, height, sect=CHAM, n=8, bow=0.0, m=None, dens=1.0, ts=None, caps=True):
    """Segment along +X. Chart: u = length, v = around the section. meta.top = v of the upper ridge."""
    P = Part(name, bone, mat, dens)
    ts = ts or [i / n for i in range(n + 1)]
    wm = max(keys(width, t) for t in ts); hm = max(keys(height, t) for t in ts)
    k = len(sect)
    acc = [0.0]
    for j in range(k):
        a, b = sect[j], sect[(j + 1) % k]
        acc.append(acc[-1] + math.hypot((b[0] - a[0]) * wm, (b[1] - a[1]) * hm))
    top = acc[max(range(k), key=lambda j: sect[j][1] * 10 - abs(sect[j][0]))]
    c = chart(P, "side", L, acc[-1], top=top if sect[0][0] == 0 or sect is ARCH else acc[-1] / 2, kind="loft", v=acc)
    if LOD and len(ts) > 3: ts = [t for i, t in enumerate(ts) if i in (0, len(ts) - 1) or (i % 2 == 0 and i < len(ts) - 2) or (len(ts) == 4 and i == 2)]
    P.ts = ts
    for t in ts:
        w, h = keys(width, t), keys(height, t)
        for (a, b) in sect:
            P.v.append(Vector((t * L, a * w, bow * 4 * t * (1 - t) + b * h)))
    for i in range(len(ts) - 1):
        for j in range(k):
            q = (j + 1) % k
            P.face((i * k + j, i * k + q, (i + 1) * k + q, (i + 1) * k + j),
                   ((ts[i] * L, acc[j]), (ts[i] * L, acc[j + 1]), (ts[i + 1] * L, acc[j + 1]), (ts[i + 1] * L, acc[j])), c)
    if caps:
        for end, base in ((0, 0), (1, (len(ts) - 1) * k)):
            w, h = keys(width, ts[-end]), keys(height, ts[-end])
            if min(w, h) < .012: continue
            cc = chart(P, f"cap{end}", 2 * w, 2 * h, .45, kind="cap")
            P.face([base + j for j in range(k)], [((a + 1) * w, (b + 1) * h) for a, b in sect], cc)
    if m is not None: P.xf(m)
    return P


def lathe(name, bone, mat, prof, segs=16, rep=1, m=None, dens=1.0, squash=(1, 1), flat=False, turn=0.0):
    """Revolve (r, z). Chart: u = around (one repeat), v = along the profile."""
    P = Part(name, bone, mat, dens); P.round = not flat
    if LOD and segs > 5: q = max(5, round(segs * (.52 if segs > 10 else .62))); segs = max(rep * (1 if rep > 2 else 2), q - q % rep) if rep > 1 else q
    R = max(r for r, _ in prof)
    acc = [0.0]
    for a, b in zip(prof, prof[1:]): acc.append(acc[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    cw = TAU * R / rep; per = segs // rep
    c = chart(P, "side", cw, acc[-1], kind="lathe", v=acc, rs=[r for r, _ in prof], per=per)
    rows = []
    for r, z in prof:
        if r < 1e-6: rows.append([len(P.v)]); P.v.append(Vector((0, 0, z)))
        else:
            rows.append(list(range(len(P.v), len(P.v) + segs)))
            P.v += [Vector((r * math.cos(TAU * (i + turn) / segs) * squash[0], r * math.sin(TAU * (i + turn) / segs) * squash[1], z)) for i in range(segs)]
    for q, (a, b) in enumerate(zip(rows, rows[1:])):
        for i in range(segs):
            j = (i + 1) % segs; u0 = (i % per) / per * cw; u1 = u0 + cw / per; um = (u0 + u1) / 2
            if len(a) == 1 and len(b) == 1: continue
            if len(a) == 1: P.face((a[0], b[j], b[i]), ((um, acc[q]), (u1, acc[q + 1]), (u0, acc[q + 1])), c)
            elif len(b) == 1: P.face((a[i], a[j], b[0]), ((u0, acc[q]), (u1, acc[q]), (um, acc[q + 1])), c)
            else: P.face((a[i], a[j], b[j], b[i]), ((u0, acc[q]), (u1, acc[q]), (u1, acc[q + 1]), (u0, acc[q + 1])), c)
    for q in (0, -1):
        if len(rows[q]) > 1 and prof[q][0] > .02 and prof[q] != prof[-1 - q if q == 0 else 0]:
            r = prof[q][0]
            cc = chart(P, f"cap{q}", 2 * r, 2 * r, .5, kind="cap")
            P.face(rows[q], [(r + r * math.cos(TAU * (i + turn) / segs), r + r * math.sin(TAU * (i + turn) / segs)) for i in range(segs)], cc)
    if flat: P.smooth = 1
    if m is not None: P.xf(m)
    return P


def cyl(name, bone, mat, r, d, segs=12, m=None, dens=1.0, r2=None, bev=0.0, rep=1):
    r2 = r if r2 is None else r2
    prof = [(r, -d / 2), (r2, d / 2)]
    if bev: prof = [(r - bev, -d / 2), (r, -d / 2 + bev), (r2, d / 2 - bev), (r2 - bev, d / 2)]
    return lathe(name, bone, mat, prof, segs, rep, m, dens)


def rod(name, bone, mat, p0, p1, r, segs=8, dens=.8, r2=None):
    p0, p1 = Vector(p0), Vector(p1)
    m = along(p0, p1); m.translation = (p0 + p1) / 2
    return cyl(name, bone, mat, r, (p1 - p0).length, segs, m, dens, r2, rep=2)


def gear(name, bone, mat, r, teeth, d, tooth=.17, hole=.3, m=None, dens=1.0):
    """Cog about Z. Both faces share one planar chart; the rim repeats per tooth. The hole stays open for an axle."""
    P = Part(name, bone, mat, dens)
    ri, rh, s = r * (1 - tooth), r * hole, TAU / teeth
    out = []
    if LOD: return light_gear(P, r, teeth, d, ri, rh, s, m)
    for i in range(teeth):
        for da, q in ((-.30, ri), (-.17, r), (.17, r), (.30, ri)):
            out.append((TAU * i / teeth + da * s, q))
    n = len(out)
    cf = chart(P, "face", 2 * r, 2 * r, kind="gear", r=r, ri=ri, rh=rh, teeth=teeth)
    seg = [math.hypot(out[(j + 1) % n][1] * math.cos(out[(j + 1) % n][0]) - out[j][1] * math.cos(out[j][0]),
                      out[(j + 1) % n][1] * math.sin(out[(j + 1) % n][0]) - out[j][1] * math.sin(out[j][0])) for j in range(4)]
    acc = [0]
    for q in seg: acc.append(acc[-1] + q)
    cr = chart(P, "rim", acc[-1], d, .8, kind="rim")
    pt = lambda a, q, z: Vector((q * math.cos(a), q * math.sin(a), z))
    for z in (-d / 2, d / 2):
        P.v += [pt(a, q, z) for a, q in out] + [pt(a, rh, z) for a, _ in out]
    U = lambda a, q: (r + q * math.cos(a), r + q * math.sin(a))
    for i in range(n):
        j = (i + 1) % n; k = i % 4
        P.face((i, j, 2 * n + j, 2 * n + i), ((acc[k], 0), (acc[k + 1], 0), (acc[k + 1], d), (acc[k], d)), cr)
        for o, rev in ((2 * n, False), (0, True)):
            f = [o + i, o + j, o + n + j, o + n + i]; u = [U(*out[i]), U(*out[j]), U(out[j][0], rh), U(out[i][0], rh)]
            P.face(f[::-1] if rev else f, u[::-1] if rev else u, cf)
    P.smooth = 30
    if m is not None: P.xf(m)
    return P


def light_gear(P, r, teeth, d, ri, rh, s, m):
    """Two points per tooth, no axle hole."""
    cf = chart(P, "face", 2 * r, 2 * r, kind="gear", r=r, ri=ri, rh=rh, teeth=teeth); pitch = TAU * r / teeth; cr = chart(P, "rim", pitch, d, .8, kind="rim")
    out = [(TAU * i / teeth + da * s, q) for i in range(teeth) for da, q in ((-.5, ri * .97), (0, r))]; n = len(out); U = lambda a, q: (r + q * math.cos(a), r + q * math.sin(a))
    for z in (-d / 2, d / 2): P.v += [Vector((q * math.cos(a), q * math.sin(a), z)) for a, q in out]
    for i in range(n): j = (i + 1) % n; k = i % 2; P.face((i, j, n + j, n + i), ((k * pitch / 2, 0), ((k + 1) * pitch / 2, 0), ((k + 1) * pitch / 2, d), (k * pitch / 2, d)), cr)
    P.face(range(n - 1, -1, -1), [U(*out[i]) for i in range(n - 1, -1, -1)], cf); P.face(range(n, 2 * n), [U(*q) for q in out], cf); P.smooth = 30
    if m is not None: P.xf(m)
    return P


def shrink(poly, d):
    n = len(poly); ar = sum(poly[i][0] * poly[(i + 1) % n][1] - poly[(i + 1) % n][0] * poly[i][1] for i in range(n)); sg = 1 if ar > 0 else -1; out = []
    for i in range(n):
        p, a, b = Vector(poly[i]), Vector(poly[i - 1]), Vector(poly[(i + 1) % n]); u, v = (p - a).normalized(), (b - p).normalized(); n1, n2 = Vector((-u.y, u.x)) * sg, Vector((-v.y, v.x)) * sg
        m = (n1 + n2).normalized(); out.append(tuple(p + m * d / max(.35, m.dot(n1))))
    return out


def plate(name, bone, mat, outline, thick, m=None, dens=1.0, bevel=0.0):
    """Polygon in XZ, extruded along Y. Front and back share a chart. A bevel adds a sloped rim that catches light."""
    if bevel: return bevel_plate(name, bone, mat, outline, thick, m, dens, bevel)
    P = Part(name, bone, mat, dens)
    x0 = min(x for x, _ in outline); z0 = min(z for _, z in outline)
    w = max(x for x, _ in outline) - x0; h = max(z for _, z in outline) - z0
    cf = chart(P, "face", w, h, kind="plate", poly=[(x - x0, z - z0) for x, z in outline])
    acc = [0]; n = len(outline)
    for i in range(n): acc.append(acc[-1] + math.dist(outline[i], outline[(i + 1) % n]))
    cs = chart(P, "rim", acc[-1], thick, .8, kind="rim")
    P.v = [Vector((x, -thick / 2, z)) for x, z in outline] + [Vector((x, thick / 2, z)) for x, z in outline]
    uv = [(x - x0, z - z0) for x, z in outline]
    P.face(range(n), uv, cf); P.face(range(2 * n - 1, n - 1, -1), uv[::-1], cf)
    for i in range(n):
        j = (i + 1) % n
        P.face((i, j, n + j, n + i), ((acc[i], 0), (acc[i + 1], 0), (acc[i + 1], thick), (acc[i], thick)), cs)
    P.smooth = 20
    if m is not None: P.xf(m)
    return P


def bevel_plate(name, bone, mat, outline, thick, m, dens, bv):
    P = Part(name, bone, mat, dens); x0 = min(x for x, _ in outline); z0 = min(z for _, z in outline); w = max(x for x, _ in outline) - x0; h = max(z for _, z in outline) - z0; n = len(outline); inn = shrink(outline, bv)
    cf = chart(P, "face", w, h, kind="plate", poly=[(x - x0, z - z0) for x, z in outline], inner=[(x - x0, z - z0) for x, z in inn]); acc = [0]
    for i in range(n): acc.append(acc[-1] + math.dist(outline[i], outline[(i + 1) % n]))
    t = thick / 2; e = t - bv * .75; cs = chart(P, "rim", acc[-1], 2 * e, .8, kind="rim")
    U = lambda o, i: (o[i][0] - x0, o[i][1] - z0)
    if LOD:
        P.v = [Vector((x, y, z)) for y in (-t, t) for x, z in outline]; P.face(range(n), [U(outline, i) for i in range(n)], cf); P.face(range(2 * n - 1, n - 1, -1), [U(outline, i) for i in range(n - 1, -1, -1)], cf)
        for i in range(n): j = (i + 1) % n; P.face((i, j, n + j, n + i), ((acc[i], 0), (acc[i + 1], 0), (acc[i + 1], 2 * e), (acc[i], 2 * e)), cs)
        P.smooth = 20
        if m is not None: P.xf(m)
        return P
    P.v = [Vector((x, y, z)) for y, o in ((-t, inn), (-e, outline), (e, outline), (t, inn)) for x, z in o]
    P.face(range(n), [U(inn, i) for i in range(n)], cf); P.face(range(4 * n - 1, 3 * n - 1, -1), [U(inn, i) for i in range(n - 1, -1, -1)], cf)
    for i in range(n):
        j = (i + 1) % n
        P.face((i, j, n + j, n + i), (U(inn, i), U(inn, j), U(outline, j), U(outline, i)), cf); P.face((2 * n + i, 2 * n + j, 3 * n + j, 3 * n + i), (U(outline, i), U(outline, j), U(inn, j), U(inn, i)), cf)
        P.face((n + i, n + j, 2 * n + j, 2 * n + i), ((acc[i], 0), (acc[i + 1], 0), (acc[i + 1], 2 * e), (acc[i], 2 * e)), cs)
    P.smooth = 20
    if m is not None: P.xf(m)
    return P


def gem(name, bone, mat, r, bot, body, crown, top, sides=6, seed=3, m=None, dens=1.4, cut=6.0):
    """Cut crystal: broad facets separated by narrow bevel facets, with a sloped crown below the tip."""
    P = Part(name, bone, mat, dens); rnd = random.Random(seed); ang, wide = [], []
    for i in range(sides):
        a = TAU * (i + rnd.uniform(-.10, .10)) / sides; ang += [a - math.radians(cut), a + math.radians(cut)]; wide += [False, True]
    n = len(ang); jz = [rnd.uniform(-.05, .05) for _ in range(sides)]; jc = [rnd.uniform(-.06, .05) for _ in range(sides)]; rings = []
    for q, zz, j in ((.84, 0, jz), (1, body, jz), (.52, body + crown, jc)): rings.append([Vector((r * q * math.cos(a), r * q * math.sin(a), zz + j[i // 2] * (.6 if zz == 0 else 1))) for i, a in enumerate(ang)])
    P.v = [v for R in rings for v in R] + [Vector((0, 0, -bot)), Vector((.012, .018, body + crown + top))]; A, B = 3 * n, 3 * n + 1; acc = [0]
    for i in range(n): acc.append(acc[-1] + (rings[1][(i + 1) % n] - rings[1][i]).length)
    H = bot + body + crown + top; c = chart(P, "side", acc[-1], H, kind="gem", cols=acc, wide=wide, bot=bot, levels=[bot, bot + body, bot + body + crown]); hz = lambda v: v.z + bot
    for i in range(n):
        j = (i + 1) % n; u0, u1 = acc[i], acc[i + 1]; um = (u0 + u1) / 2; a0, a1, b0, b1, c0, c1 = i, j, n + i, n + j, 2 * n + i, 2 * n + j; V = P.v
        def sq(k, u, u2=um): return (u, hz(V[k]))
        P.face((A, a1, a0), ((um, 0), (u1, hz(V[a1])), (u0, hz(V[a0]))), c)
        for (p, q, s, t) in ((a0, a1, b1, b0), (b0, b1, c1, c0)): P.face((p, q, s), ((u0, hz(V[p])), (u1, hz(V[q])), (u1, hz(V[s]))), c); P.face((p, s, t), ((u0, hz(V[p])), (u1, hz(V[s])), (u0, hz(V[t]))), c)
        P.face((c0, c1, B), ((u0, hz(V[c0])), (u1, hz(V[c1])), (um, H)), c)
    P.smooth = 0
    if m is not None: P.xf(m)
    return P


def leaf(name, bone, mat, path, z0, zi, zo, thick, rise=0.0, ease=.7, n=8, m=None, dens=1.0, two=True):
    """Curved sheet for the +X side: quadratic Bezier in XY (gutter, bulge, edge) extruded in Z.
    Charts: front (faces the reader, -Y), back, rim. u runs gutter to edge, v = height from the lowest point."""
    P = Part(name, bone, mat, dens)
    p0, p1, p2 = [Vector((x, y, 0)) for x, y in path]
    C, N, T = [], [], []
    for i in range(n + 1):
        t = i / n
        C.append(p0 * (1 - t) ** 2 + p1 * 2 * t * (1 - t) + p2 * t * t)
        d = ((p1 - p0) * (1 - t) + (p2 - p1) * t).normalized(); N.append(Vector((d.y, -d.x, 0))); T.append(t)
    acc = [0]
    for a, b in zip(C, C[1:]): acc.append(acc[-1] + (b - a).length)
    lo = [z0 + rise * t ** 1.25 for t in T]; hi = [zi + (zo - zi) * t ** ease for t in T]
    H = max(hi) - min(lo); W = acc[-1]
    meta = dict(kind="leaf", lo=[(u, v - min(lo)) for u, v in zip(acc, lo)], hi=[(u, v - min(lo)) for u, v in zip(acc, hi)])
    cf = chart(P, "front", W, H, **meta)
    cb = chart(P, "back", W, H, **meta) if two else cf
    cr = chart(P, "rim", W, thick * 3, .9, kind="leafrim", t=thick)
    for i in range(n + 1):
        for s in (1, -1):
            q = C[i] + N[i] * thick / 2 * s
            P.v += [q + Vector((0, 0, lo[i])), q + Vector((0, 0, hi[i]))]
    z = min(lo)
    if LOD: P.v = [v for i in range(0, n + 1, 2) for v in P.v[i * 4:i * 4 + 4]]; acc, lo, hi = acc[::2], lo[::2], hi[::2]; n //= 2
    for i in range(n):
        a, b = i * 4, (i + 1) * 4
        U = [(acc[i], lo[i] - z), (acc[i + 1], lo[i + 1] - z), (acc[i + 1], hi[i + 1] - z), (acc[i], hi[i] - z)]
        P.face((a, b, b + 1, a + 1), U, cf)
        P.face((a + 3, b + 3, b + 2, a + 2), U[::-1][0:1] + [U[2], U[1], U[0]], cb)
        P.face((a + 1, b + 1, b + 3, a + 3), ((acc[i], 0), (acc[i + 1], 0), (acc[i + 1], thick), (acc[i], thick)), cr)
        P.face((a + 2, b + 2, b, a), ((acc[i], thick), (acc[i + 1], thick), (acc[i + 1], 2 * thick), (acc[i], 2 * thick)), cr)
    e = n * 4; hh = hi[-1] - lo[-1]
    P.face((e, e + 2, e + 3, e + 1), ((0, 2 * thick), (0, 3 * thick), (min(hh, W), 3 * thick), (min(hh, W), 2 * thick)), cr)
    hh = hi[0] - lo[0]
    P.face((2, 0, 1, 3), ((0, 3 * thick), (0, 2 * thick), (min(hh, W), 2 * thick), (min(hh, W), 3 * thick)), cr)
    P.smooth = 40
    if m is not None: P.xf(m)
    return P


def tube(name, bone, mat, pts, r, segs=6, taper=None, dens=.9, m=None):
    P = Part(name, bone, mat, dens)
    pts = [Vector(p) for p in pts]; n = len(pts)
    T = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
    u = T[0].cross(Vector((0, 0, 1)) if abs(T[0].z) < .9 else Vector((1, 0, 0))).normalized()
    acc = [0]
    for a, b in zip(pts, pts[1:]): acc.append(acc[-1] + (b - a).length)
    c = chart(P, "side", acc[-1], TAU * r, kind="tube")
    if LOD: K = [i for i in range(n) if i in (0, n - 1) or i % (3 if n > 9 else 2) == 0]; pts, T, acc, n, segs = [pts[i] for i in K], [T[i] for i in K], [acc[i] for i in K], len(K), max(4, segs - 2)
    for i in range(n):
        if i: u = (T[i - 1].rotation_difference(T[i]) @ u).normalized()
        w = T[i].cross(u); rr = r * (keys(taper, i / (n - 1)) if taper else 1)
        P.v += [pts[i] + (u * math.cos(TAU * k / segs) + w * math.sin(TAU * k / segs)) * rr for k in range(segs)]
    for i in range(n - 1):
        for k in range(segs):
            q = (k + 1) % segs; v0, v1 = k / segs * TAU * r, (k + 1) / segs * TAU * r
            P.face((i * segs + k, i * segs + q, (i + 1) * segs + q, (i + 1) * segs + k),
                   ((acc[i], v0), (acc[i], v1), (acc[i + 1], v1), (acc[i + 1], v0)), c)
    for base, rr in ((0, r), ((n - 1) * segs, r)):
        P.face([base + k for k in range(segs)], [(acc[-1] * .5, 0)] * segs, c)
    P.smooth = 55
    if m is not None: P.xf(m)
    return P


def crystal(name, bone, mat, r, bot, body, top, sides=6, seed=3, jitter=.12, m=None, dens=1.4, waist=.86):
    """Faceted shard. Each side is one column of a strip chart so facets can be painted separately."""
    P = Part(name, bone, mat, dens); rnd = random.Random(seed)
    lo, hi = [], []
    for i in range(sides):
        a = TAU * (i + rnd.uniform(-jitter, jitter)) / sides; c, s = math.cos(a), math.sin(a)
        lo.append(Vector((r * waist * c, r * waist * s, rnd.uniform(-.04, .04) * body)))
        hi.append(Vector((r * c, r * s, body * (1 + rnd.uniform(-.16, .1)))))
    P.v = lo + hi + [Vector((0, 0, -bot)), Vector((.015, .02, body + top))]
    w = r * 1.05; H = bot + body + top
    c = chart(P, "side", w * sides, H, kind="crystal", sides=sides, cw=w, bot=bot, body=body, top=top,
              lo=[p.z + bot for p in lo], hi=[p.z + bot for p in hi])
    A, B = 2 * sides, 2 * sides + 1
    for i in range(sides):
        j = (i + 1) % sides; u0, u1, um = i * w, (i + 1) * w, (i + .5) * w
        zl0, zl1, zh0, zh1 = lo[i].z + bot, lo[j].z + bot, hi[i].z + bot, hi[j].z + bot
        P.face((A, j, i), ((um, 0), (u1, zl1), (u0, zl0)), c)
        P.face((i, j, sides + j), ((u0, zl0), (u1, zl1), (u1, zh1)), c)
        P.face((i, sides + j, sides + i), ((u0, zl0), (u1, zh1), (u0, zh0)), c)
        P.face((sides + i, sides + j, B), ((u0, zh0), (u1, zh1), (um, H)), c)
    P.smooth = 0
    if m is not None: P.xf(m)
    return P


def ribbon(name, bones, mat, pts, half, n=14, thick=.016, dens=1.0):
    """Swallow-tailed cloth strip, smooth weights along a bone chain. Both sides share a chart."""
    P = Part(name, bones[0], mat, dens)
    Q = [Vector(p) for p in pts]; Q = [Q[0] * 2 - Q[1]] + Q + [Q[-1] * 2 - Q[-2]]
    C = []
    for i in range(n + 1):
        u = i / n * (len(Q) - 3); k = min(int(u), len(Q) - 4); t = u - k; a, b, c, d = Q[k:k + 4]
        C.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    acc = [0]
    for a, b in zip(C, C[1:]): acc.append(acc[-1] + (b - a).length)
    L = acc[-1] + .14; hw = half * 1.25
    ch = chart(P, "side", L, 2 * hw, kind="ribbon", notch=.14)
    P.weights = []
    for i in range(n + 1):
        t = i / n; w = half * (1 + .25 * t); d = (C[min(i + 1, n)] - C[max(i - 1, 0)]).normalized()
        up = Vector((1, 0, 0)).cross(d).normalized()
        f = t * (len(bones) - 1); k = min(int(f), len(bones) - 2); fr = f - k
        for s in (.5, -.5):
            for x, nt in ((-w, .14 if i == n else 0), (0, 0), (w, .14 if i == n else 0)):
                P.v.append(C[i] + Vector((x, 0, 0)) + d * nt + up * thick * s)
                P.weights.append({bones[k]: 1 - fr, bones[k + 1]: fr})
    if LOD: rows = [i for i in range(n + 1) if i % 2 == 0]; P.v, P.weights = [[q[i * 6 + j] for i in rows for j in range(6)] for q in (P.v, P.weights)]; acc = acc[::2]; n //= 2
    for i in range(n):
        a, b = i * 6, (i + 1) * 6; e = .14 if i == n - 1 else 0
        w0, w1 = half * (1 + .25 * i / n), half * (1 + .25 * (i + 1) / n)
        for j in range(2):
            uv = [(acc[i], hw + (j - 1) * w0), (acc[i], hw + j * w0), (acc[i + 1] + (e if j == 1 else 0), hw + j * w1), (acc[i + 1] + (e if j == 0 else 0), hw + (j - 1) * w1)]
            P.face((a + j, a + j + 1, b + j + 1, b + j), uv, ch)
            P.face((a + 3 + j + 1, a + 3 + j, b + 3 + j, b + 3 + j + 1), [uv[1], uv[0], uv[3], uv[2]], ch)
        for j in (0, 2):
            v = hw + (j - 1) * w0
            P.face((a + j, b + j, b + 3 + j, a + 3 + j), ((acc[i], v), (acc[i + 1], v), (acc[i + 1], v), (acc[i], v)), ch)
    e = n * 6
    for j in range(2): P.face((e + j, e + j + 1, e + 4 + j, e + 3 + j), [(L - .02, hw)] * 4, ch)
    P.smooth = 60
    return P


def from_object(ob, name, mat, bone=None, dens=1.0, smooth=60):
    """A Blender mesh with a UV map (a human body, a sculpt brought down to game size) as a Part. Every UV island becomes a
    chart in metres. Weights come from its vertex groups; without groups it hangs on `bone`."""
    me = ob.data; uvl = me.uv_layers.active.data; P = Part(name, bone or "root", mat, dens); P.smooth = smooth; W = ob.matrix_world
    P.v = [W @ v.co for v in me.vertices]; names = [g.name for g in ob.vertex_groups]
    if bone is None:
        P.weights = []
        for v in me.vertices:
            w = sorted(((names[g.group], g.weight) for g in v.groups if g.weight > .01), key=lambda q: -q[1])[:4]; t = sum(q[1] for q in w) or 1; P.weights.append({b: q / t for b, q in w} or {"root": 1.0})
    key = lambda l: (me.loops[l].vertex_index, round(uvl[l].uv.x, 5), round(uvl[l].uv.y, 5)); up = list(range(len(me.polygons))); seen = {}
    def find(a):
        while up[a] != a: up[a] = up[up[a]]; a = up[a]
        return a
    for p in me.polygons:                                     # faces that share a corner on the sheet are one island
        for l in p.loop_indices:
            k = key(l)
            if k in seen: up[find(p.index)] = find(seen[k])
            else: seen[k] = p.index
    isl = {}; [isl.setdefault(find(p.index), []).append(p) for p in me.polygons]
    for ps in isl.values():
        ls = [[uvl[l].uv for l in p.loop_indices] for p in ps]; flat = [q for f in ls for q in f]
        area = lambda f: abs(sum(f[i].x * f[(i + 1) % len(f)].y - f[(i + 1) % len(f)].x * f[i].y for i in range(len(f)))) / 2
        a2 = sum(map(area, ls)) or 1e-9; a3 = sum(p.area for p in ps) * abs(W.determinant()) ** (2 / 3); k = math.sqrt(a3 / a2); x0, y0 = min(q.x for q in flat), min(q.y for q in flat)
        c = chart(P, f"isle{len([1 for q in CH if q['part'] == name])}", (max(q.x for q in flat) - x0) * k, (max(q.y for q in flat) - y0) * k, kind="isle")
        for p, f in zip(ps, ls): P.face(p.vertices, [((q.x - x0) * k, (q.y - y0) * k) for q in f], c)
    return P


def drape(name, mat, place, nu, nv, thick=.014, weigh=None, bone="root", ring=False, dens=1.0):
    """Cloth as a grid. place(u, v) says where it is, u and v from 0 to 1, v runs down; ring closes it round the body, a skirt. weigh(u, v) gives
    {bone: share}. Outside and inside wear the same paint, the hem has its thickness."""
    if LOD: nu, nv = max(6, nu // 2), max(2, nv // 2)
    P = Part(name, bone, mat, dens); P.smooth = 60; P.round = True; k = nu if ring else nu + 1; g = [[Vector(place(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]; W = sum((g[nv // 2][i + 1] - g[nv // 2][i]).length for i in range(nu)); H = sum((g[j + 1][nu // 2] - g[j][nu // 2]).length for j in range(nv)); c = chart(P, "side", W, H, kind="drape")
    def normal(i, j): return (g[j][(i + 1) % nu if ring else min(i + 1, nu)] - g[j][(i - 1) % nu if ring else max(i - 1, 0)]).cross(g[min(j + 1, nv)][i] - g[max(j - 1, 0)][i]).normalized()
    N = [[normal(i, j) for i in range(k)] for j in range(nv + 1)]; mid = sum((g[j][i] for j in range(nv + 1) for i in range(k)), Vector()) / (k * (nv + 1)); out = 1 if sum((g[j][i] - mid).dot(N[j][i]) for j in range(nv + 1) for i in range(k)) > 0 else -1          # the side that looks away from the middle is the outside
    if weigh: P.weights = [dict(weigh(i / nu, j / nv)) for _ in (0, 1) for j in range(nv + 1) for i in range(k)]
    P.v = [g[j][i] + N[j][i] * thick * h * out for h in (.5, -.5) for j in range(nv + 1) for i in range(k)]
    n = k * (nv + 1); at = lambda i, j, s: s * n + j * k + i % k; uv = lambda i, j: (i / nu * W, H - j / nv * H)
    for s in (0, 1):
        for j in range(nv):
            for i in range(nu): q = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)][::1 if (s == 0) == (out < 0) else -1]; P.face([at(*x, s) for x in q], [uv(*x) for x in q], c)
        P.hem = P.hem or len(P.f)
    for i in range(nu):
        for j in (0, nv): e = [at(i, j, 0), at(i, j, 1), at(i + 1, j, 1), at(i + 1, j, 0)]; P.face(e if j else e[::-1], [uv(i, j)] * 2 + [uv(i + 1, j)] * 2, c)
    if not ring:
        for j in range(nv):
            for i in (0, nu): e = [at(i, j, 0), at(i, j + 1, 0), at(i, j + 1, 1), at(i, j, 1)]; P.face(e[::-1] if i else e, [uv(i, j), uv(i, j + 1), uv(i, j + 1), uv(i, j)], c)
    return P


def lighter(P, share):
    """The same Part with this share of its faces, on the same charts. For bodies and sculpted cloth."""
    hem = len(P.f) if P.hem is None else P.hem; key = [(i >= hem, c) for i, c in enumerate(P.ch)]; ids = sorted(set(key)); me = bpy.data.meshes.new("light"); me.from_pydata([tuple(v) for v in P.v], [], P.f); [me.materials.append(None) for _ in ids]; me.polygons.foreach_set("material_index", [ids.index(c) for c in key])
    me.uv_layers.new(name="u").data.foreach_set("uv", [x for f in P.uv for q in f for x in q]); ob = bpy.data.objects.new("light", me); bpy.context.scene.collection.objects.link(ob); names = sorted({b for w in P.weights or [] for b in w}); G = {n: ob.vertex_groups.new(name=n) for n in names}
    for i, w in enumerate(P.weights or []): [G[b].add((i,), x, "REPLACE") for b, x in w.items()]
    m = ob.modifiers.new("d", "DECIMATE"); m.ratio = share; m.use_collapse_triangulate = True; bpy.context.view_layer.update(); e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh(); uv = q.uv_layers.active.data
    R = Part(P.name, P.bone, P.mat, P.dens); R.smooth, R.round, R.rep = P.smooth, P.round, P.rep; R.v = [v.co.copy() for v in q.vertices]
    if P.weights is not None: R.weights = [{names[g.group]: g.weight / t for g in v.groups} for v in q.vertices for t in [sum(g.weight for g in v.groups) or 1]]
    fs = sorted((p for p in q.polygons if p.area > 1e-10), key=lambda p: p.material_index); [R.face(p.vertices, [tuple(uv[l].uv) for l in p.loop_indices], ids[p.material_index][1]) for p in fs]; R.hem = None if P.hem is None else sum(not ids[p.material_index][0] for p in fs); e.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me); return R


# ------------------------------------------------------------------ packing
def pack(size=2048, pad=5, used=None):
    """MaxRects, best short side fit, rotation allowed. Finds the largest uniform scale that fits."""
    todo = [c for c in CH if used is None or c["id"] in used]
    def attempt(S):
        R = sorted(todo, key=lambda c: -max(c["w"], c["h"]) * c["dens"])
        free = [(0, 0, size, size)]; out = {}
        for c in R:
            w, h = math.ceil(c["w"] * c["dens"] * S) + 2 * pad, math.ceil(c["h"] * c["dens"] * S) + 2 * pad
            best = None
            for (x, y, fw, fh) in free:
                for rt, (a, b) in ((0, (w, h)), (1, (h, w))):
                    if a <= fw and b <= fh:
                        sc = (min(fw - a, fh - b), max(fw - a, fh - b))
                        if best is None or sc < best[0]: best = (sc, x, y, a, b, rt)
            if best is None: return None
            _, x, y, a, b, rt = best; out[c["id"]] = (x, y, rt)
            nf = []
            for (fx, fy, fw, fh) in free:
                if x >= fx + fw or x + a <= fx or y >= fy + fh or y + b <= fy: nf.append((fx, fy, fw, fh)); continue
                if x > fx: nf.append((fx, fy, x - fx, fh))
                if x + a < fx + fw: nf.append((x + a, fy, fx + fw - x - a, fh))
                if y > fy: nf.append((fx, fy, fw, y - fy))
                if y + b < fy + fh: nf.append((fx, y + b, fw, fy + fh - y - b))
            free = [f for i, f in enumerate(nf) if not any(j != i and g[0] <= f[0] and g[1] <= f[1] and g[0] + g[2] >= f[0] + f[2]
                    and g[1] + g[3] >= f[1] + f[3] and (g != f or j < i) for j, g in enumerate(nf))]
        return out
    lo, hi = 50.0, 2000.0; best = None
    for _ in range(18):
        mid = (lo + hi) / 2; o = attempt(mid)
        if o: lo, best = mid, o
        else: hi = mid
    for c in todo:
        x, y, rt = best[c["id"]]; c.update(x=x + pad, y=y + pad, rot=rt, s=lo * c["dens"])
    area = sum(c["w"] * c["h"] * c["s"] ** 2 for c in todo) / size ** 2
    return lo, area


def px(c, u, v):
    """Chart metres to atlas pixels (row 0 at the top)."""
    return (c["x"] + v * c["s"], c["y"] + u * c["s"]) if c["rot"] else (c["x"] + u * c["s"], c["y"] + v * c["s"])
