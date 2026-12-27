"""The Hut, 4 x 4 m: a squat lodge of black stone under a roof of rusted plates, and before it the walled pit the Slaves come out of, grated over, with the hoist that brings them up.
Level 1: the lodge, spikes under its eaves, a hoist of three girders over the pit. Level 2: a storey of riveted plates leans out over it, a treadwheel turns the hoist, shields along the front. Level 3: a storey higher again, a chimney that burns, and cages hung out from the beams."""
from kit_eco import *
PX, PY, PR = -.98, -1.02, .60
def slavehut(L):
    kit0.base(2, 2, 1.75, 51); kit0.yard(2, 2, 51, h=.05, green=0, straw_=0, pebbles=8, amp=.08, keep=lambda x, y: y < 0)
    X0, X1, Y0, Y1, H = -1.42, 1.72, -.02, 1.78, (1.55, 1.80, 1.95)[L-1]; dx, dw = .84, .40
    group("Hut walls"); mass(X0, dx-dw, Y0, Y1, 0, H, .045, 301, (0, 3), size=.40, stones=((0, -1, 2), (-1, 0, 3))); mass(dx+dw, X1, Y0, Y1, 0, H, .045, 302, (1, 2), size=.36, stones=((1, 0, 3),)); box(2*dw+.3, 1.2, H, (dx, 1.16, 0), "dstone", 0, "hall wall"); box(2*dw+.24, .62, H-1.18, (dx, Y0+.40, 1.18), "dstone", 0, "hall wall"); girder((dx-dw-.24, Y0+.02, 1.20), (dx+dw+.24, Y0+.02, 1.20), .20, .22, name="door girder")
    group("Doorway"); box(2*dw+.06, .08, 1.18, (dx, .52, 0), "fdark", 0, "dark hall"); [bar((dx+x, Y0+.16, .74), (dx+x, Y0+.16, 1.18), .065, None, "firon", "portcullis", (1, 0, 0)) for x in (-.27, 0, .27)]; [spike5((dx+x, Y0+.16, .76), (0, 0, -1), .20, .05) for x in (-.27, 0, .27)]; lamp((dx, -.25, .7), "fire", 12, .3); fit(.98, .36, .12, (dx, -.18, -.02), 303, "dquoin", "door step", 0, chips=1, worn=.05, wear=0)
    # ── what stands on the walls ──
    ze = H-.05; ov = .16
    if L > 1:
        ze = (2.86, 3.06)[L-2]; group("Upper storey"); storey(X0-.14, X1+.10, Y0-.20, Y1+.08, H, ze+.02, .20, 304, pitch=.85)
    zr = ze + (1.32, 1.42, 1.56)[L-1]; group("Hut roof"); smallroof(X0-.26, X1+.22, Y0-(.26 if L == 1 else .36), Y1+.16, ze, zr, 305, "x", s=(.40, .46, .54)[L-1])
    group("Wall spikes")
    if L == 1: stake_row((X0+.04, Y1-.1), (X0+.04, Y0), 1.0, 6, (.36, .50), (.050, .062), 52, 306); stake_row((X0+.1, Y0+.02), (dx-dw-.30, Y0+.02), 1.0, 5, (.34, .48), (.050, .062), 52, 307)
    else: stake_row((X0-.10, Y1), (X0-.10, Y0-.1), H-.02, 7, (.36, .50), (.050, .062), 56, 306)
    if L == 3:
        group("Chimney"); cx, cy = 1.12, 1.30; mass(cx-.34, cx+.34, cy-.34, cy+.34, 3.3, 5.05, .025, 308, size=.30, stones=((0, -1, 1), (-1, 0, 1)), name="chimney wall"); group("Chimney fire"); fit(.80, .80, .16, (cx, cy, 5.02), 309, "dtrim", "chimney cap", 0, chips=1, worn=.05, wear=0); [spike5((cx+x*.30, cy+y*.30, 5.16), (x*.3, y*.3, 1), .36, .06) for x in (-1, 1) for y in (-1, 1)]; RAW["lathe"]([(.26, .14), (.16, .24), (0, .28)], 8, (cx, cy, 5.02), "coalm", name="chimney coals", smooth=0); fire((cx, cy, 5.26), .66, 3, 5, .22, 20)
    # ── the pit ──
    group("Pit wall"); n = 9; [fit(.46, .24, .30 + .05*(i % 2), pc((PX, PY), a, PR+.08, -.04), 310+i, "dquoin" if i % 3 else "mega", "pit stone", a+90, chips=1, worn=.06, wear=0) for i, a in enumerate(range(8, 368, 40))]; RAW["lathe"]([(PR-.02, 0), (0, .001)], 14, (PX, PY, .075), "fdark", name="dark hall", smooth=0); lamp((PX, PY, .35), "blood", 10, .3)
    group("Pit grate"); [RAW["bar"]((PX+q, PY-math.sqrt(max(.02, .40-q*q)), .31), (PX+q, PY+math.sqrt(max(.02, .40-q*q)), .31), .055, .055, "rust", "grate bar") for q in (-.44, -.22, 0)]; RAW["bar"]((PX-.58, PY, .345), (PX+.10, PY, .345), .08, .05, "firon", "grate bar"); ladder((PX+.30, PY-.16, .04), (PX+.36, PY+.44, 1.0), .30, (1, 0, 0), 4)
    # ── the hoist ──
    hc = V((PX-.12, PY, 0))
    if L == 1:
        group("Hoist"); top = V((PX-.10, PY+.02, 2.34)); [girder(p, top + (top-V(p)).normalized()*.22, .11, up=(0, 1, 0), name="hoist leg") for p in ((-1.84, -1.74, .02), (-.16, -1.78, .02), (-1.70, -.24, .02))]; RAW["lathe"]([(.17, -.12), (.19, 0), (.17, .12)], 8, tuple(top), "firon", name="hoist head", smooth=0); group("Hoist cage"); cage(tuple(top - V((0, 0, .06))), .84, .25, .34, 1)
    else:
        zb = H + .10; group("Hoist"); x, y = PX-.10, PY+.02; girder((x, .55, zb), (x, PY-.36, zb), .16, .20, name="hoist beam"); girder((x, Y0-.02, zb-.62), (x, PY+.30, zb-.08), .11, up=(1, 0, 0), name="hoist strut"); spike5((x, PY-.36, zb), (0, -1, .1), .24, .07); group("Hoist cage"); cage((x, y, zb-.06), .84, .25, .22 if L == 2 else .30, 1)
        group("Treadwheel"); tread((1.02, -1.20, .04), (.62, .70)[L-2], 3); group("Chains"); rchain((.62, -1.12, .70), (x+.05, PY-.24, zb-.10), .16, .085)
    if L == 3:
        group("Cages"); [girder((q, Y0-.18, H+.08), (q, Y0-.62, H+.08), .12, .14, name="cage beam") for q in (.12, 1.62)]; cage((.12, Y0-.54, H+.02), .72, .20, .18, 2); cage((1.62, Y0-.54, H+.02), .72, .20, .26, 3)
        girder((X0-.12, 1.30, H+.08), (X0-.48, 1.30, H+.08), .12, .14, name="cage beam", up=(0, 0, 1)); cage((X0-.42, 1.30, H+.02), .72, .20, .22, 4)
    # ── cloth and small things ──
    group("Banners"); wcloth((-.10, Y0-.08 if L == 1 else Y0-.24, 1.40 if L == 1 else ze-.14), (1, 0, 0), (0, 0, -1), .56, .86 if L == 1 else .92, 311)
    group("War standard"); standard((-1.69, 1.02, 0), (3.3, 4.5, 5.2)[L-1], 1 if L == 1 else -1, .34, 1.0) if L > 1 else None
    if L > 1: group("Shields"); [shield((x, Y0-.30, H+.42), 0, .21, 6, 31*i) for i, x in enumerate((.42, .90, 1.38))]
    group("Yard fire"); cresset((.22, -1.66, .03), .62, 9, 2, 3)
    group("Yard wall"); paling((1.80, -.26) if L == 1 else (1.84, -.30), (1.84, -1.80), 312, (.40, .56), .22, 6)
