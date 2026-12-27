"""Kit for the smaller buildings of Feraldis: the Fortress's heavy parts (heavy5.py) and the few that every hall of theirs needs.
The old stones are not made again: old() takes them from the Age 0 building, corner for corner. Metres, z up, the front looks along -Y."""
import sys; sys.path[:0] = [p for p in ("<work>/heavy", "<work>/temple_vault", "<work>/age0", "<work>/shapes") if p not in sys.path]
import random, math, bpy
import heavy5, kit_fe, fort, bkit
from kit_tv import old
from kit_fe import *
from fort import mover, fire, flame, fit
from fe5 import arch, millwheel, bloodband, vat, barrel, rchain
import kit0
RAW = heavy5.O                                                      # the same parts at the size that is asked for
XY = lambda x, y, z=0: V((x, y, z))
def mass(x0, x1, y0, y1, z0, z1, b=.07, seed=0, corners=(0, 1, 2, 3), size=.60, m="dstone", stones=(), name="hall wall"):
    """A battered block of black masonry: foot x0..x1, y0..y1, leaning in b metres a metre, rough blocks up the corners (0 front left, 1 front right, 2 back right, 3 back left), a few stones standing proud on the sides named in stones."""
    w, d, h = x1-x0, y1-y0, z1-z0; c = ((x0+x1)/2, (y0+y1)/2); R = random.Random(seed*19 + 7); frus(w, d, w-2*b*h, d-2*b*h, h, (*c, z0), m, 0, name)
    for k in corners:
        sx, sy = ((-1, -1), (1, -1), (1, 1), (-1, 1))[k]; z = z0; j = k
        while z < z1-.14:
            hh = min(size*R.uniform(.78, 1.05), z1-z); hh = z1-z if z1-z-hh < .16 else hh; i = b*(z-z0) - .035; p, q = (size*1.35, size*.74) if j % 2 else (size*.74, size*1.35); p = min(p*R.uniform(.9, 1.1), w*.48); q = min(q*R.uniform(.9, 1.1), d*.48); fit(p, q, hh-.012, (c[0] + sx*(w/2-i-p/2), c[1] + sy*(d/2-i-q/2), z), seed*100 + j*4 + k, "dquoin", "quoin", 0, chips=1, worn=.07, wear=0, rough=.012, taper=1-b*hh/p); z += hh; j += 1
    for dx, dy, n in stones:
        for i in range(n):
            z = z0 + .25 + (h-.6)*(i + R.uniform(.1, .9))/n; o = b*(z-z0); u = R.uniform(-.5, .5)*((d if dx else w) - 2*size*1.3); sw, sh = R.uniform(.42, .74), R.uniform(.26, .42); RAW["box"](*((sw, .16) if dy else (.16, sw)), sh, (c[0] + (dx*(w/2-o-.035) if dx else u), c[1] + (dy*(d/2-o-.035) if dy else u), z), "dquoin", .012, "proud stone", rz=R.uniform(-2, 2))
def slope(a, b, run, z0, z1, seed=0, row=.66, colour=1):
    """One side of a roof in courses of heavy shingles, each lapping over the one below it, its lower edge ragged. a->b = the eave (outside on the right), run = metres in to the ridge, colour = the course that wears the player's."""
    R = random.Random(seed*11 + 2); A, B = V((*a, z0)), V((*b, z0)); d = (B-A); L = d.length; d /= L; n = V((d.y, -d.x, 0)); U = -n*run + V((0, 0, z1-z0)); S = U.length; u = U/S; nr = d.cross(u).normalized(); nr = nr if nr.z > 0 else -nr; k = max(2, round(S/row)); c = S/k; q = lambda x, t, o=0: A + d*x + u*t + nr*o
    for j in range(k):
        m = "pshing" if j == colour else "shingle"; e = R.uniform(-.02, .02); t0, t1 = c*j + (.10 if j else .06), min(S, c*(j+1) + .14); obj("shingle roof", [q(0, t0, .075), q(L, t0, .075), q(L, t1, .015), q(0, t1, .015)], [(0, 1, 2, 3)], m, 0, solid=.06); g = max(3, round(L/.46)); ws = [R.uniform(.8, 1.25) for _ in range(g)]; x = 0
        for w in ws:
            w *= L/sum(ws); y = R.uniform(.02, .15); T = frame(q(x + w/2, t0 + .10 - y, .095 + R.uniform(0, .02)), d, nr) @ Matrix.Rotation(D(R.uniform(-3, 3)), 4, "Z"); v = [(a_*w*.47, b_, c_) for c_ in (0, .05) for a_, b_ in ((-1, -.12), (1, -.12), (1, .16), (-1, .16))]; obj("loose shingle", v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, 0, T=T); x += w
def gabled(x0, x1, y0, y1, ze, zr, seed=0, along="x", ends=(1, 1), dragons=(1, 1), s=.78, gable=.24, floor=None, lit=True):
    """A steep dark shingled roof with the player's colour along its eaves, plank gables, bargeboards and a dragon's head on each end of the ridge. x0..x1, y0..y1 = its eaves, along = which way the ridge runs."""
    if along == "x": P = lambda u, v, z: V((u, v, z)); u0, u1, v0, v1 = x0, x1, y0, y1; A = ((x0, y0), (x1, y0)); B = ((x1, y1), (x0, y1))
    else: P = lambda u, v, z: V((v, u, z)); u0, u1, v0, v1 = y0, y1, x0, x1; A = ((x0, y1), (x0, y0)); B = ((x1, y0), (x1, y1))
    vm = (v0+v1)/2; h = (v1-v0)/2; slope(*A, h, ze, zr, seed); slope(*B, h, ze, zr, seed+1); beam(P(u0+.02, vm, zr+.05), P(u1-.02, vm, zr+.05), .15, .15, name="ridge")
    for e, u, on, dr in ((-1, u0, ends[0], dragons[0]), (1, u1, ends[1], dragons[1])):
        if on:
            g = u - e*gable; zf = floor if floor is not None else ze; k = (zr-ze)/h; vv = h - (.16 if floor is None else .30); t = zr - .09 - k*vv; pts = [P(g, vm-vv, zf), P(g, vm+vv, zf), P(g, vm+vv, max(t, zf+.02)), P(g, vm, zr-.09), P(g, vm-vv, max(t, zf+.02))]; obj("gable", pts, [(0, 1, 2, 3, 4)], "fplank", 0, solid=.07, off=0)
            for vq in (-.5, 0, .5): zt = zr - .12 - k*abs(vq)*h; beam(P(g+e*.05, vm+vq*h, zf-.04), P(g+e*.05, vm+vq*h, zt), .10, .10, name="gable post", up=(1, 0, 0) if along == "x" else (0, 1, 0))
            for sd in (-1, 1): barge(P(u, vm+sd*(h+.03), ze+.0), P(u, vm, zr+.05), .16, .06, .24)
        if dr: dragon(tuple(P(u-e*.06, vm, zr+.04)), P(e, 0, 0), s)
def storey(x0, x1, y0, y1, z0, z1, over=.22, seed=0, sides="fblr", slits=True, struts=True, pitch=1.15):
    """A timber fighting storey hung out over the wall below it: planks, posts, rails, struts, firing slits lit red. x0..x1, y0..y1 = its outside."""
    h = z1-z0; nx, ny = max(2, round((x1-x0)/1.7)), max(2, round((y1-y0)/1.7)); wx, wy = (x1-x0)/nx, (y1-y0)/ny
    for i in range(nx):
        for j in range(ny): box(wx, wy, .09, (x0+wx*(i+.5), y0+wy*(j+.5), z1-.09), "fplank", 0, "storey deck")
        for y in (y0+.08, y1-.08): box(wx, .10, h-.09, (x0+wx*(i+.5), y, z0), "fplank", 0, "hoarding")
    for j in range(ny):
        for x in (x0+.08, x1-.08): box(.10, wy, h-.09, (x, y0+wy*(j+.5), z0), "fplank", 0, "hoarding")
    box(x1-x0-.1, y1-y0-.1, .08, ((x0+x1)/2, (y0+y1)/2, z0-.02), "fplank", 0, "storey floor")
    for a, b, o, rz, k in (((x0, y0), (x1, y0), (0, -1), 0, "f"), ((x1, y0), (x1, y1), (1, 0), 90, "r"), ((x1, y1), (x0, y1), (0, 1), 180, "b"), ((x0, y1), (x0, y0), (-1, 0), 270, "l")):
        if k not in sides: continue
        A, B, O = V((*a, 0)), V((*b, 0)), V((*o, 0)); L = (B-A).length; n = max(2, round(L/pitch)); up = tuple(O)
        for zz in (z0+.05, z1-.05): beam(A + V((0, 0, zz)), B + V((0, 0, zz)), .11, .11, name="rail", up=(0, 0, 1))
        for i in range(n+1):
            q = A.lerp(B, i/n); 
            if i < n: beam(q + V((0, 0, z0-.12)), q + V((0, 0, z1+.04)), .13 if i else .17, .13 if i else .17, name="gallery post" if i else "corner post", up=up)
            if struts and 0 < i < n: beam(q - O*(over+.02) + V((0, 0, z0-.62)), q - O*.03 + V((0, 0, z0-.05)), .10, .11, name="gallery strut", up=up)
            if slits and i < n: slit5(tuple(A.lerp(B, (i+.5)/n) + O*.01 + V((0, 0, z0 + h*.40))), rz, .11, h*.36)
def paling(a, b, seed=0, h=(.70, 1.05), foot=.36, n=None):
    """The yard's wall: a low curb of black blocks with sharpened logs rammed in behind it."""
    A, B = V((*a, 0)), V((*b, 0)); L = (B-A).length; d = (B-A)/L; rz = math.degrees(math.atan2(d.y, d.x)); R = random.Random(seed*7 + 2); k = max(1, round(L/.95)); x = 0; ws = [R.uniform(.8, 1.2) for _ in range(k)]; s = L/sum(ws)
    for i, w in enumerate(ws): w *= s; p = A + d*(x+w/2); fit(w-.02, .44, foot*R.uniform(.85, 1.15)+.10, (p.x, p.y, -.10), seed*50+i, "dquoin", "curb stone", rz, chips=1, worn=.07, wear=0, rough=.014, taper=.94); x += w
    stake_row(a, b, foot-.16, n or round(L/.205), h, (.070, .092), 6, seed)
def horn_post(p, top, bend, r=.17, name="frame horn", n=9):
    """A post of dark timber that sweeps out at its top like a horn and ends in an iron point."""
    P = [V(p), V(p).lerp(V(top), .55), V(top), V(top) + V(bend)]; w = [spline(P, i/n) for i in range(n+1)]; q = [r*(1 - .62*max(0, i/n-.45)/.55) for i in range(n+1)]; grain(RAW["tube"](w, q, "ftimber", 8, name, smooth=30, up=(0, 1, 0)), (0, 0, 1)); d = (w[-1]-w[-2]).normalized(); RAW["tube"]([w[-1] - d*.16, w[-1] + d*.04], [q[-1]*1.25, q[-1]*1.15], "firon", 8, "horn shoe", smooth=0); spike5(w[-1], d, .36, q[-1]*.75, "fsteel"); return w
def armour(T, s=1.0, eyes=False, arms=True):
    """The armour of a dead champion, twice the size of a man, held together by nothing but its straps. Its feet stand at T's origin, it looks along -Y."""
    M_ = ctx["T"]; ctx["T"] = M_ @ T @ Matrix.Scale(s, 4); L = lambda prof, n, p, m, nm, sx=1, sy=1, T_=None: RAW["lathe"](prof, n, p, m, name=nm, smooth=0, sx=sx, sy=sy, **(dict(T=T_) if T_ is not None else {}))
    for g in (-1, 1):
        x = g*.34; RAW["box"](.34, .62, .20, (x, -.10, 0), "firon", .03, "armour boot"); L([(.19, .14), (.17, .30), (.235, .72), (.25, .98), (.17, 1.06)], 7, (x, 0, 0), "firon", "armour greave"); L([(.12, 0), (.17, .10), (.10, .22), (0, .25)], 6, None, "fsteel", "armour knee", T_=at((x, -.17, .98), rx=90)); L([(.18, 1.02), (.25, 1.22), (.27, 1.52)], 7, (x, 0, 0), "firon", "armour thigh")
    for i, (r, z, w) in enumerate(((.60, 1.36, .24), (.56, 1.56, .24))): L([(r, z), (r*.93, z+w), (r*.80, z+w)], 9, (0, 0, 0), ("hided", "firon")[i], "armour skirt", 1, .70)
    L([(.50, 1.72), (.53, 1.90), (.70, 2.24), (.72, 2.48), (.52, 2.72), (.22, 2.80)], 10, (0, 0, 0), "firon", "breastplate", 1, .66); L([(.545, 1.74), (.555, 1.88)], 10, (0, 0, 0), "rust", "armour belt", 1, .70); L([(.735, 2.36), (.735, 2.46)], 10, (0, 0, 0), "fsteel", "breastplate band", 1, .665); RAW["box"](.10, .06, .78, (0, -.475, 1.90), "fsteel", 0, "breastplate ridge", rx=0)
    for g in (-1, 1):
        for r, z, a in ((.44, 2.44, 18), (.36, 2.60, 22)): L([(r, 0), (r*.92, .16), (r*.55, .30), (0, .36)], 8, None, "firon", "shoulder plate", T_=at((g*.82, 0, z), ry=g*a))
        [spike5((g*(.80+.20*i), 0, 2.90-.10*i), (g*(.25+.35*i), 0, 1), .34, .065, "fsteel") for i in (0, 1)]
        if arms: L([(.17, 0), (.19, .40), (.14, .52)], 7, None, "firon", "arm plate", T_=at((g*.98, -.02, 1.90), ry=-g*6)); L([(.13, 0), (.21, .44), (.17, .50)], 7, None, "hided", "arm plate", T_=at((g*1.00, -.16, 1.40), ry=0, rx=-12)); RAW["box"](.26, .28, .26, (g*1.00, -.22, 1.20), "firon", .04, "gauntlet")
    L([(.25, 2.74), (.30, 2.86), (.315, 3.12), (.25, 3.34), (.10, 3.46), (0, 3.48)], 9, (0, 0, 0), "firon", "helm", 1, 1.08); L([(.335, 2.98), (.335, 3.06)], 9, (0, 0, 0), "fsteel", "helm band", 1, 1.08); RAW["box"](.40, .10, .085, (0, -.32, 3.075), "slit" if eyes else "fdark", 0, "helm eyes"); RAW["box"](.09, .08, .34, (0, -.35, 2.82), "firon", 0, "helm nose")
    for g in (-1, 1): W = [spline([(g*.26, 0, 3.18), (g*.52, 0, 3.24), (g*.70, -.02, 3.46), (g*.68, -.06, 3.78)], i/8) for i in range(9)]; r = [.105*(1-i/8)**.75+.006 for i in range(9)]; grain(RAW["tube"](W, r, "hornm", 7, "helm horn", smooth=30), (0, 0, 1))
    ctx["T"] = M_
class sign:
    """with sign(k): what is made inside shows that the hall follows its path number k, counted from 0. The game leaves out the signs of all other paths (PaintedBuilding.Path). SIGN=k in the environment: only this one is made, for a picture."""
    def __init__(s, k): s.k = k
    def __enter__(s): s.was = {o.name for o in bkit.ctx["col"].all_objects}
    def __exit__(s, *a):
        only = __import__("os").environ.get("SIGN")
        for o in [o for o in bkit.ctx["col"].all_objects if o.name not in s.was]:
            if only and int(only) != s.k: bpy.data.objects.remove(o)
            else: o["gap"] = s.k
