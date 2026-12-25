"""Alanthor on ruin A: an aether engine in a Roman rotunda. Level 1 lights the crystal, level 2 winds it, level 3 aims it."""
from kits2 import *
from ruins import *
from states import mend
X, F, ZB = 4.12, .38, 4.20
def A_al(L):
    XW, YB, c = X-.12, 3.93, (0, .42); ys = (-3.85, -1.15, 1.45, 4.05); rr = lambda r, d: ((r+d)/2**.5, (d-r)/2**.5)
    group("Infill walls"); mend(-X, 4.05, F+1.55, F+3.02, .84); mend(X, -3.85, F+2.1, F+3.02, .84)
    for s in (-1, 1):
        for i in range(3): a, b = (s*XW, ys[i]+.45), (s*XW, ys[i+1]-.45); al_arcade(*((a, b) if s > 0 else (b, a)), F, F+3.0, 1, .36)
    for a, b in ((-X, -1.35), (-1.35, 1.35), (1.35, X)): al_arcade((b-.45, YB), (a+.45, YB), F, F+3.0, 1, .36)
    for s in (-1, 1): al_arcade((s*3.07-.52, -3.70), (s*3.07+.52, -3.70), F, F+3.0, 1, .36)
    group("Foot lights"); [(lathe([(.17, 0), (.13, .10), (.09, .16)], 8, (-4.45, y, F), "brass", name="lamp foot"), crystal(.62, .14, (-4.45, y, F+.12), "aether", 6), lamp((-4.62, y, 1.05), "aether", 46)) for y in (-2.5, .15, 2.75)]
    group("Battlements")
    for s in (-1, 1): a, b = (s*X, -3.35), (s*X, 3.55); al_merlons(*((a, b) if s > 0 else (b, a)), ZB, .32, step=1.35, w=.66)
    al_merlons((3.35, 4.05), (-3.35, 4.05), ZB, .32, step=1.35, w=.66); [al_merlons((s*3.45-.75, -3.85), (s*3.45+.75, -3.85), ZB, .30, step=.8) for s in (-1, 1)]
    group("Gate"); al_arcade((-1.25, -3.30), (1.25, -3.30), F, F+4.4, 1, .5, .60, .60, False); al_door((0, -3.42, F), 1.3, 2.2); [column((s*.98, -3.98, F), 4.36, .16, "wall", 12) for s in (-1, 1)]
    torus((.05, -4.55, 5.40), .47, .06, at((.05, -4.55, 5.40), rx=87), "aether", 28); annulus((.05, -4.53, 5.40), .68, .53, .08, at((.05, -4.52, 5.40), rx=87), "brass", teeth=14, depth=.07)
    for s in (-1, 1): box(.44, 1.84, 1.34, (s*2.16, -3.72, 4.71), "brass", .03, "gate clamp"); box(.12, 1.88, 1.38, (s*2.16, -3.72, 4.69), "aether", 0, "clamp light")
    xs = [-3.12 + 6.24*i/24 for i in range(25)]; lo = lambda x: 5.99 + .46*(abs(x)/3.12)**3.6; slab([(x, lo(x)) for x in xs] + [(x, lo(x)+.13+.05*abs(x)/3) for x in reversed(xs)], .46, at((0, -3.72, 0)), "brass", .02, "swept cap")          # the one line borrowed from a Japanese gate
    # the Roman part: a white colonnade that stands clear of the old beams
    group("Rotunda"); al_tholos(c, 2.62, F, 2.35, 5.45, 12, .19); lathe([(1.74, 0), (1.74, 1.05), (1.86, 1.12), (1.86, 1.26)], 36, (*c, 5.50), "wall", name="upper drum")
    for i in range(8): q = pc(c, i*45+22.5, 1.74, 5.98); box(.34, .10, .52, tuple(q), "aether", 0, "slit window", rz=i*45+112.5)
    group("Turbine"); turbine(c, 5.98, 1.90, 3.02)
    group("Dome"); lathe([(1.72, 6.74), (1.62, 6.98), (1.40, 7.24), (1.10, 7.44), (.92, 7.52), (.92, 7.60), (.70, 7.60), (.70, 7.30)], 36, (*c, 0), "wall", name="dome", smooth=40)
    [tube([pc(c, i*45, r, z+.03) for r, z in ((1.74, 6.76), (1.63, 6.99), (1.41, 7.25), (1.11, 7.45), (.92, 7.54))], .055, "brass", 5, "dome rib", cap=False) for i in range(8)]; torus((*c, 7.60), .84, .085, m="brass", n=32); cyl(.72, .05, (*c, 7.48), "aether", 24, name="oculus light")
    group("Core"); crystal(1.42, .44, (*c, 7.62), "aether", 6, .60); [rib(c, i*90+45, [(.86, 7.55), (1.20, 7.80), (1.14, 8.20), (.74, 8.56)], (.11, .04), "brass") for i in range(4)]; lamp((*c, 8.3), "aether", 90)
    group("Aether mains"); [conduit([(s*1.10, c[1]-1.25, 6.70), (s*1.75, -1.75, 7.35), (s*2.16, -2.90, 7.35), (s*2.16, -3.55, 6.02)], .16, 3) for s in (-1, 1)]
    if L >= 2:
        z = 6.62; group("L2 Drive ring"); annulus((*c, z), 2.62, 1.98, .34, None, "brass", teeth=26, depth=.21); annulus((*c, z), 2.385, 2.275, .372, None, "player", n=56, name="gear enamel", bevel=0); torus((*c, z+.19), 2.22, .055, m="aether", n=56); [box(.24, .52, .40, tuple(pc(c, i*45+22.5, 1.98, z-.16)), "trim", .02, "roller", rz=i*45+112.5) for i in range(8)]
        q = pc(c, 203, 3.16, z); annulus(tuple(q), .78, .18, .32, None, "brass", teeth=10, depth=.19); tube([(q.x, q.y, 4.9), (q.x, q.y, z+.36)], .15, "silver", 10, "pinion shaft"); lathe([(.40, 0), (.40, .50), (.24, .62)], 12, (q.x, q.y, 5.02), "brass", name="gearbox")
        group("L2 Coil tower"); lathe([(1.36, 0), (1.42, .10), (1.42, .24), (1.24, .30), (1.02, .30), (1.02, .05)], 32, (*c, 7.46), "wall", name="coil base")
        cyl(1.09, 1.62, (*c, 7.74), "player", 32, name="coil core"); [torus((*c, 7.98+i*.36), 1.20, .12, m="brass", n=36, name="coil") for i in range(4)]; [tube([pc(c, i*60, 1.22, 7.7), pc(c, i*60, 1.22, 9.36)], .06, "silver", 6, "tie rod") for i in range(6)]
        lathe([(1.02, 0), (1.38, .05), (1.38, .17), (1.12, .20), (1.12, .30), (.80, .33), (.80, .44), (.60, .47), (.60, .56)], 32, (*c, 9.24), "brass", name="cradle seat", smooth=20); torus((*c, 9.44), 1.25, .045, m="aether", n=36); torus((*c, 9.60), .95, .04, m="wall", n=32); crystal(1.12, .30, (*c, 9.72), "aether", 6, .60); [rib(c, i*90, [(.60, 9.74), (.86, 9.94), (.80, 10.30), (.46, 10.62)], (.075, .03), "brass") for i in range(4)]; lamp((*c, 10.1), "aether", 60)
        group("L2 Aether mains"); [conduit([tuple(pc(c, a, 1.45, 7.62)), tuple(pc(c, a, 2.75, 8.10)), (s*3.92, c[1]+(y-c[1])*.90, 6.7), (s*X, y, ZB+.02)], .16, 4) for a, s, y in ((52, 1, 4.05), (128, -1, 4.05), (180, -1, .15), (0, 1, .15))]
        for s in (-1, 1): box(.20, 7.0, .12, (s*3.86, .1, ZB-.02), "brass", .01, "aether rail"); box(.09, 7.0, .05, (s*3.86, .1, ZB+.10), "aether", 0, "aether rail light")
        group("L2 Hour gate"); T = at((0, -3.72, 5.96), rx=90); sector(1.62, 1.20, .30, T, 0, 180, "brass", 13, .15); torus(None, 1.20, .055, T, "trim", 30, 6, 0, 180); [box(.24 if i % 3 else .34, .09, .36, (0, 0, 0), "aether", 0, "hour mark").__setattr__("matrix_world", ctx["T"] @ T @ Matrix.Rotation(D(i*22.5+22.5), 4, "Z") @ Matrix.Translation((1.36, 0, -.18))) for i in range(7)]
        sector(.62, .30, .26, T, 0, 180, "brass", 0, name="hour hub"); sector(.30, .0, .20, T, 0, 180, "aether", 0, name="hour light")
    if L >= 3:
        z = 11.62; ax = V((1, -1, 0)).normalized(); group("L3 Celestial crown"); crystal(3.20, .62, (*c, 10.18), "aether", 6, .60); lamp((*c, z), "aether", 160, .6)
        T = Matrix.Translation(V((*c, z))) @ Matrix((ax, V((0, 0, 1)), ax.cross(V((0, 0, 1))))).transposed().to_4x4()          # x = right on screen, y = up
        sector(2.36, 2.06, .34, T, 180, 360, "brass", name="cradle"); [tube([V((*c, z)) + ax*s*1.90, V((*c, z)) + ax*s*2.52], .17, "trim", 10, "pivot") for s in (-1, 1)]; frus(.74, .74, .46, .46, .60, (*c, 9.10), "brass", .02, "cradle foot")
        dial((*c, z), 1.98, T @ Matrix.Rotation(D(-40), 4, "X"), .36); torus((*c, z), 1.46, .07, at((*c, z), rz=35, rx=70), "brass", 44); torus((*c, z), 1.12, .055, at((*c, z), rz=10, rx=14), "silver", 40)
        annulus((*c, 9.02), 1.98, 1.44, .20, None, "brass", teeth=22, depth=.14)
        [shard(pc(c, i*72+12, 2.85, 12.1 + .55*math.sin(i*2.2)), .80, .19, tilt=12*math.sin(i), rz=i*40) for i in range(5)]
        group("L3 Wall wards")
        for x, y in ((-X, -1.15), (-X, 1.45), (X, -3.85), (X, -1.15), (X, 1.45), (X, 4.05), (-X, 4.05), (-1.35, 4.05), (1.35, 4.05), (-X, -3.85)): x2, y2 = x*.955, y*.955; lathe([(.26, 0), (.18, .12), (.10, .50), (.16, .60)], 8, (x2, y2, ZB+.02), "brass", name="ward foot"); torus((x2, y2, ZB+1.20), .36, .045, at((x2, y2, ZB+1.20), rz=-45, rx=60), "brass", 20); crystal(.92, .18, (x2, y2, ZB+.74), "aether", 6)
