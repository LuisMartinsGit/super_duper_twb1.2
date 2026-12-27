"""The Labor Camp, 4 x 4 m, over a supplies node: a store of riveted iron on one pillar of black stone, the only place every version of the node leaves free, and on its roof the master's perch with the bell.
Level 1: store, porch, perch and bell. Level 2: a threshing wheel with iron flails at its side. Level 3: the store is a storey taller, and a blood wheel on the other side drives the flails."""
from kit_eco import *
def flails(c, R, turn):
    """A drum with chained hooks that beats the grain out of whatever is thrown under it; its axle along x."""
    group("Threshing wheel"); mover("threshing wheel", ["Threshing wheel"], "spin", c, (1, 0, 0), turn=turn); T = at(c, ry=90); P = lambda a, r, x=0: V(c) + V((x, r*C(a), r*Sn(a)))
    RAW["tube"]([V(c)-V((.24, 0, 0)), V(c)+V((.62, 0, 0))], .06, "firon", 7, "axle", smooth=0); RAW["lathe"]([(.17, -.16), (.20, 0), (.17, .16)], 9, m="fwheel", T=T, name="wheel hub", smooth=0); RAW["annulus"](None, R*.62, R*.62-.09, .10, T, "firon", n=14, name="wheel hoop", bevel=0)
    for i in range(8): a = 45*i+8; RAW["bar"](P(a, .12), P(a, R*.80), .085, .10, "fwheel", "flail arm", (1, 0, 0)); RAW["bar"](P(a+4, R*.76), P(a-16, R), .13, .11, "fsteel", "flail iron", (1, 0, 0)); spike5(P(a-16, R*.97), P(a-60, 1)-V(c), .20, .055, "fsteel")
def laborcamp(L):
    hollow0(seed=31); zf = 1.86; X0, X1, Y0, Y1 = -1.18, 1.18, -.52, 1.40; ym = (Y0+Y1)/2
    group("Pillar"); mass(-.46, .48, -.44, .46, -.10, 1.50, .05, 321, size=.36, stones=((0, -1, 2), (-1, 0, 2), (1, 0, 2)), name="pillar"); fit(1.22, 1.20, .20, (.01, .01, 1.42), 322, "dtrim", "pillar cap", 0, chips=2, worn=.07, wear=0)
    group("Floor girders"); [girder((X0-.12, y, zf-.18), (X1+.12, y, zf-.18), .17, .18, name="floor girder") for y in (-.34, 1.12)]; [girder((x, -1.42, zf-.17), (x, Y1+.08, zf-.17), .14, .16, name="floor girder") for x in (-.92, .92)]; [girder((g*.42, s*.40+.01, .82), (g*1.02, .30+s*.78, zf-.24), .13, up=(0, 0, 1), name="floor strut") for g in (-1, 1) for s in (-1, 1)]
    group("Porch"); plates(X0, X1, -1.50, Y0, zf); [girder((x, -1.46, zf), (x, -1.46, zf+.58), .10, up=(0, 1, 0), name="rail post") for x in (X0+.06, .10, X1-.06)]; girder((X0, -1.46, zf+.56), (.14, -1.46, zf+.56), .09, name="rail"); [spike5((x, -1.46, zf+.56), (0, -.2, 1), .24, .05) for x in (X0+.06, .10, X1-.06)]; ladder((.62, -1.72, .02), (.62, -1.52, zf+.42), .38, (1, 0, 0))
    # ── the store ──
    z1 = (2.84, 3.10, 3.90)[L-1]; group("Store"); storey(X0, X1, Y0, Y1, zf, z1, .1, 323, struts=False, slits=False, pitch=1.2)
    if L == 3: [girder((x0_, y0_, 2.86), (x1_, y1_, 2.86), .13, .16, name="store band") for x0_, y0_, x1_, y1_ in ((X0-.05, Y0-.03, X1+.05, Y0-.03), (X0-.03, Y0, X0-.03, Y1), (X1+.03, Y0, X1+.03, Y1))]; [slit5((x, Y0-.02, 3.18), 0, .10, .36) for x in (-.70, .70)]; [slit5((X0-.02, y, 3.18), 270, .10, .36) for y in (.0, .9)]
    group("Store door"); box(.86, .06, .86, (.12, Y0-.045, zf+.01), "fdark", 0, "dark hall"); [girder((.12+g*.46, Y0-.06, zf), (.12+g*.46, Y0-.06, zf+.92), .10, up=(0, 1, 0), name="door post") for g in (-1, 1)]; girder((-.46, Y0-.07, zf+.93), (.70, Y0-.07, zf+.93), .13, name="door girder"); lamp((.12, Y0-.35, zf+.5), "fire", 9, .3)
    lumps0("stored grain", [(.12 + (i-2)*.17 + .05*(k % 2), Y0-.13-.04*(1-k), zf+.09+.16*k, .115) for k in range(3) for i in range(5-k)], "maize", 6)
    ze = z1-.03; zr = ze + 1.10; group("Store roof"); smallroof(X0-.20, X1+.20, Y0-.26, Y1+.24, ze, zr, 324, "x", dragons=(0, 1), s=.42)
    # ── the master's perch ──
    group("Perch"); px, pw = -.50, .46; zp = zr+.02; [girder((px+g*.36, ym+s*.36, zr-.62), (px+g*.36, ym+s*.36, zp), .10, up=(0, 1, 0), name="perch post") for g in (-1, 1) for s in (-1, 1)]; plates(px-pw, px+pw, ym-pw, ym+pw, zp+.08, .09, "perch floor")
    r = .30; [stake_row(a, b, zp+.04, 4, (.30, .44), (.046, .056), 8, 325+i) for i, (a, b) in enumerate((((px-pw+.05, ym+pw-.05), (px-pw+.05, ym-pw+.05)), ((px-pw+.05, ym-pw+.05), (px+pw-.05, ym-pw+.05))))]; group("Bell"); tripod_bell((px+.02, ym+.06, zp+.08), .98, 1.0)
    # ── what drives the work ──
    if L > 1:
        c = (-1.62, .42, 2.86 if L == 2 else 3.02); flails(c, (.86, .96)[L-2], -34. if L == 3 else -20.); group("Thresher frame"); [girder((X0-.02, c[1]+s*.34, 2.06), (-1.80, c[1]+s*.10, c[2]-.02), .09, up=(0, 1, 0), name="wheel strut") for s in (-1, 1)]; box(.16, .26, .22, (-1.86, c[1], c[2]-.11), "firon", 0, "bearing"); group("Bins"); ironbin((-.86, -1.16, zf), .22, .28, "maize", 6, .10, 1)
    if L == 3:
        wc = (1.60, .30, 3.02); wr = .92; millwheel(wc, wr, .30, 12, 12., "Blood wheel", 6, .24, .17, .07); bloodband(wc, wr, .20, 95, 205, .24, 10); lamp((1.6, -.9, 3.2), "blood", 14, .3); group("Wheel frame"); tube([(1.20, .30, 3.02), (1.90, .30, 3.02)], .055, "firon", 7, "axle", smooth=30); box(.12, .24, .22, (1.88, .30, 2.91), "firon", 0, "bearing"); [girder((1.88, .30+s*.52, 1.76), (1.88, .30+s*.05, 2.96), .09, up=(1, 0, 0), name="wheel strut") for s in (-1, 1)]; [girder((1.10, .30+s*.52, 1.74), (1.93, .30+s*.52, 1.74), .10, name="wheel strut") for s in (-1, 1)]
        group("Blood tank"); tx, ty, tz = 1.52, 1.52, 3.66; RAW["lathe"]([(.24, 0), (.33, .08), (.35, .50), (.30, .50), (.29, .40), (0, .40)], 10, (tx, ty, tz), "rust", name="blood tank", smooth=0); [RAW["lathe"]([(.345, z), (.375, z+.03), (.345, z+.06)], 10, (tx, ty, tz), "firon", name="tank hoop", smooth=0) for z in (.06, .42)]; RAW["lathe"]([(.30, .43), (0, .431)], 10, (tx, ty, tz), "bloodm", name="blood pool", smooth=0); [girder((x, y, 2.7), (tx+(x-tx)*.4, ty+(y-ty)*.4, tz+.03), .09, up=(0, 1, 0), name="tank strut") for x, y in ((1.14, 1.34), (1.14, 1.08))]; girder((1.10, 1.50, tz-.02), (1.86, 1.50, tz-.02), .10, name="tank beam")
        group("Blood chute"); chute([(1.56, 1.30, tz+.34), (1.60, .84, tz+.26), (1.60, .46, wc[2]+wr+.10)], .22, .12, 4)
    # ── cloth and small things ──
    group("Banners"); wcloth((.92, Y0-.10, z1-.12), (1, 0, 0), (0, 0, -1), .42, .86, 326); wcloth((X0-.10, 1.16, z1-.10), (0, -1, 0), (0, 0, -1), .44, .90, 327)
    group("Bins"); ironbin((.98, -1.20, zf), .20, .26, "pepper", 6, .09, 2); [RAW["lathe"]([(.10, 0), (.15, .10), (.13, .28), (.05, .36), (.07, .42), (0, .42)], 8, (x, y, zf), "asack", name="grain sack", smooth=0) for x, y in ((-.50, -.80), (-.24, -.86))]
