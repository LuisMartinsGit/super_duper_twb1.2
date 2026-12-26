"""The Archery Range, 8 x 8 m: three lanes run from the firing step at the front to a roofed wall of targets at the back; the fletchers' hall stands along the right side.
Level 1: targets that slide on a toothed rail, a great gilded arrow for the wind. Level 2: an upper gallery, crossbows on stands and a steel man to shoot at. Level 3: the great target over it all and a range-finder tower."""
from parts import *
HX, HW, HY0, HY1 = 2.08, 1.38, -3.30, 3.42                          # the hall: middle, half its width, front, back
LANES = (-2.95, -1.60, -.25)
def lanes(L):
    """Strips of flat paving part the lanes: a kerb that stands up looks like a log."""
    with group("Lanes"):
        yard(-3.82, -3.82, HX-HW, 2.8, .035, 8, 7); yard(HX-HW, -3.82, 3.82, HY0, .035, 4, 8)
        for x in LANES: box(1.04, 4.7, .03, (x, .18, .055), "sand", "lane")
        for x in (-3.62, -2.275, -.925, .42): [block(.30, .565, .065, (x, -2.16 + .588*(j+.5), .02), 0, "wstone", .009, "lane paving", back=True) for j in range(8)]
    with group("Firing step"): pave(-3.70, -3.30, .50, -2.30, 4, 1, .0, .17, 4, "ashlar"); box(4.24, .08, .07, (-1.60, -2.27, .10), "player", "firing line"); box(4.30, .05, .04, (-1.60, -2.24, .06), "gold", "line edge")
    with group("Railing"): rail((-3.78, 2.5), (-3.78, -3.78), 4); rail((-3.78, -3.78), (-1.95, -3.78), 1, first=False); rail((-1.0, -3.78), (.55, -3.78), 1); [lathe([(0, 0), (.09, .05), (.115, .14), (.06, .27), (0, .32)], 8, (x, -3.78, .97), "aether" if L > 1 else "warmh", "pier lamp", 0) for x in (-3.78, -1.95, -1.0)]
def shooting(L):
    """What the archers stand at."""
    with group("Bow stands"):
        for i, x in enumerate(LANES):
            if i == 1 and L >= 2 or i == 2 and L >= 3:
                with place(at((x, -2.72, .16))):
                    for a in (90, 210, 330): tube([pc((0, 0), a, .34, 0), (0, 0, .72)], .045, "dkiron", 6, "stand leg", 0)
                    lathe([(.12, 0), (.12, .10), (.07, .16)], 8, (0, 0, .70), "gold", "stand head", 0); crossbow(at((0, 0, .98), 180), 1.12)
            else:
                with place(at((x, -2.72, .16))):
                    [bar((g*.36, 0, 0), (g*.36, 0, .80), .08, None, "dkiron", "stand post") for g in (-1, 1)]; bar((-.44, 0, .78), (.44, 0, .78), .09, None, "dkiron", "stand bar"); bow(frame((-.04, .10, .82), (0, .10, 1), (1, 0, 0)), 1.40, .30, .036, "red", True)
        for i, x in enumerate((-3.36, -.93)): quiver((x, -2.98, .16), .17, .46, 6, i)
def target_wall(L):
    y0, y1, x0, x1, h = 2.92, 3.42, -3.72, .56, 2.16
    with group("Target wall"):
        courses((x0, y0), (x1, y0), 0, h, 3, 1.07, .30, "ashlar", 61); courses((x1, y1), (x0, y1), 0, h, 3, 1.07, .24, "ashlar", 62); courses((x0, y1), (x0, y0), 0, h, 3, .6, .30, "ashlar", 63); box(x1-x0-.3, .20, h, ((x0+x1)/2, (y0+y1)/2, 0), "dstone", "wall core")
        for x in (-3.66, -2.275, -.925, .46): post((x, y0-.12, 0), h+.10, .105, 9, band=.84)
        for x in LANES: box(1.06, .10, 1.62, (x, y0-.06, .30), "dhide", "arrow mat"); [box(1.10, .05, .09, (x, y0-.125, z), "gold", "mat batten") for z in (.34, 1.80)]
    with group("Target roof"): gable_roof(at((x0-.16, (y0+y1)/2, 0), -90), .66, x1-x0+.34, h+.16, h+.78, .52, back=True, wall="cream", inset=.12, pitch=.28)
    with group("Target rail"): rack((x0+.10, y0-.42, .30), (x1-.10, y0-.42, .30), pitch=.21, h=.07, tooth=.07, t=.12, m="brass", name="target rail"); bar((x0+.05, y0-.42, .36), (x1-.05, y0-.42, .36), .16, .09, "dkiron", "rail beam"); [block(.26, .34, .22, (x, y0-.42, 0), 0, "wstone", .03, "rail block", back=True) for x in (-3.60, -2.275, -.925, .44)]
    with group("Targets"):
        for i, x in enumerate(LANES):
            if i == 1 and L >= 2: continue
            s = (.36, -.36, .36)[i]; a = (.040, .034, .046)[i]
            with moving("rock", (x, y0-.42, -4.0), (0, 1, 0), (7.4, 9.0, 8.2)[i], a*(1 if s > 0 else -1)):
                xx = x + s*.62; box(.44, .22, .14, (xx, y0-.42, .40), "gold", "target carriage"); [lathe([(.10, -.04), (.10, .04)], 8, m="dkiron", T=at((xx+g*.14, y0-.56, .42), rx=90), name="carriage wheel", smooth=0) for g in (-1, 1)]; bar((xx, y0-.40, .5), (xx, y0-.40, 1.02), .11, None, "dkiron", "target post"); bullseye(at((xx, y0-.46, 1.24), 0, 90), .52, seed=i+1)
    with group("Rail drive"):
        for x, R, n, t in ((-2.60, .22, 9, 5.), (-.62, .22, 9, -5.)):
            with moving("spin", (x, y0-.42, .10), (0, -1, 0), t): gear(at((x, y0-.42, .10), rx=90), R, n, .10, "copper", 0, .34)
def steel_man(L):
    """Level 2: an armoured figure comes down the middle lane, for the crossbows to try their bolts on."""
    x = LANES[1]
    with group("Lane rail"):
        for g in (-1, 1): bar((x+g*.20, -.55, .10), (x+g*.20, 2.40, .10), .10, .09, "dkiron", "rail beam")
        rack((x+.045, -.55, .16), (x+.045, 2.40, .16), pitch=.21, h=.05, tooth=.07, t=.09, m="brass", name="target rail"); [block(.74, .26, .17, (x, y, .02), 0, "wstone", .03, "rail block", back=True) for y in (-.62, 2.46)]
    with group("Steel man"):
        y = 1.55
        with moving("rock", (x, y, -7.0), (1, 0, 0), 9.5, .062):
            box(.62, .66, .15, (x, y, .16), "dkiron", "figure carriage"); [box(.66, .06, .07, (x, y+g*.32, .24), "gold", "carriage line") for g in (-1, 1)]; gear(at((x+.38, y, .26), 0, 0, 90), .21, 9, .08, "copper", 0, .34); cyl(.075, .62, (x, y, .30), "dkiron", 7, "figure spine")
            lathe([(.20, .80), (.30, .92), (.335, 1.14), (.31, 1.36), (.19, 1.52)], 10, (x, y, 0), "bright", "figure cuirass", 50); [ring((x, y, z), r, .036, "gold", 12, 5, name="figure hoop") for z, r in ((.94, .308), (1.34, .315))]; lathe([(.21, .66), (.34, .82)], 10, (x, y, 0), "player", "figure skirt", 30)
            [lathe([(0, -.13), (.135, -.06), (.135, .05), (0, .14)], 8, (x+g*.40, y, 1.40), "steel", "shoulder plate", 45) for g in (-1, 1)]; [tube([(x+g*.42, y, 1.38), (x+g*.50, y-.10, 1.06), (x+g*.36, y-.34, .98)], .058, "steel", 6, "figure arm") for g in (-1, 1)]
            lathe([(.12, 1.52), (.19, 1.62), (.20, 1.78), (.15, 1.93), (0, 2.02)], 9, (x, y, 0), "steel", "figure helmet", 45); box(.24, .06, .055, (x, y-.175, 1.70), "aether", "figure eyes"); box(.05, .34, .17, (x, y+.02, 1.93), "player", "helmet crest")
            T = frame((x-.02, y-.42, 1.06), (1, 0, 0), (0, -1, .06)); bullseye(T, .37, cog=False, arrows=0); ring(None, .375, .042, "gold", 16, 5, T, "target rim")
            for i, (dx, z) in enumerate(((-.14, 1.16), (.10, .98), (.03, 1.24))): arrow((x+dx, y-.46, z), (x+dx*1.3, y-.92, z+.05), .026, False)
def hall(L):
    x0, x1, H, E = HX-HW, HX+HW, 2.34, 2.98
    with group("Hall walls"):
        room(2*HW-.60, HY1-HY0-.60, 2.7, (HX, (HY0+HY1)/2, .02), "dstone", "wall core", .20, "stone2", .02); M = arcade((x0, HY1), (x0, HY0), 0, H, 5, .84, 1.12, .30, trim="wstone", rows=2, back="dark", deep=.02)
        courses((x1, HY0), (x1, HY1), 0, H, 3, 1.1, .32, "ashlar", 71); courses((x1, HY1), (x0, HY1), 0, H, 3, 1.0, .32, "ashlar", 72); arcade((x0, HY0), (x1, HY0), 0, H, 1, 1.24, 1.34, .32, rows=3, back=None, r2=.24)
        frame4(2*HW+.10, HY1-HY0+.10, .10, (HX, (HY0+HY1)/2, H)); room(2*HW-.10, HY1-HY0-.10, E-H-.06, (HX, (HY0+HY1)/2, H+.10))
    with group("Arcade"):
        for i, p in enumerate(M):
            y = p[1]; lathe([(.13, 0), (.13, .30)], 8, (x0+.42, y, 1.30), "aetherl" if L > 1 else "warm", "arcade lamp", 0)
            with place(at((x0+.16, y, 0), -90)):
                if i % 2 == 0: box(.80, .16, .46, (0, 0, 0), "redd", "rack chest"); box(.84, .20, .07, (0, 0, .46), "gold", "chest line"); [bow(frame((q, .04, 1.0), (0, .04, 1), (1, 0, .2)), .98, .24, .030, "gold" if j else "red", True) for j, q in enumerate((-.20, .08))]
                else: quiver((-.18, 0, 0), .17, .52, 5, 40+i); quiver((.20, .02, 0), .17, .52, 5, 50+i)
    with group("Hall posts"):
        for x, y in ((x0-.04, HY0-.04), (x1+.02, HY0-.04), (x0-.04, HY1), (x1+.02, HY1), (x1+.05, -1.0), (x1+.05, 1.2)): post((x, y, 0), E-.04, .125)
    with group("Bands"): band((x0, HY1-.16), (x0, HY0+.12), H+.13, .20, .075, 2, .05); band((x0+.12, HY0), (x1-.12, HY0), H+.13, .20, .075, 1, .05); band((x1, HY0+.12), (x1, -1.16), H+.13, .20, .075, 0, .05); band((x1, -.84), (x1, 1.04), H+.13, .20, .075, 0, .05); band((x1, 1.36), (x1, HY1-.12), H+.13, .20, .075, 0, .05)
    with group("Eaves"): brackets((x0, HY1), (x0, HY0), 2.80, 8, .28, .13, -.02); brackets((x1, HY0), (x1, HY1), 2.80, 8, .28, .13, -.02)
    with group("Doorway"):
        y = HY0+.10; box(1.40, .08, 2.20, (HX, y+.10, 0), "dark", "dark hall")
        for g in (-1, 1):
            box(.60, .10, 1.95, (HX+g*.31, y, .06), "red", "door leaf"); [box(.58, .05, .12, (HX+g*.31, y-.06, z), "gold", "door strap") for z in (.24, 1.60)]; [lathe([(.05, 0), (.04, .035), (0, .05)], 6, m="gold", T=at((HX+g*(.17+.28*i), y-.05, z), rx=90), name="door stud", smooth=0) for i in (0, 1) for z in (.58, 1.30)]
        with moving("spin", (HX, y-.10, .96), (0, -1, 0), 14.): gear(at((HX, y-.10, .96), rx=90), .28, 12, .08, "brass", 4, .32)
        lathe([(.10, 0), (.08, .05), (0, .06)], 10, m="aether", T=at((HX, y-.18, .96), rx=90), name="lock light", smooth=0); pave(HX-.80, HY0-.50, HX+.80, HY0-.02, 2, 1, .0, .13, 9)
        for g in (-1, 1): lantern((HX+g*.92, HY0-.10, 2.24), .40, .11, .9); banner((HX+g*.94, HY0-.08, 1.78), (1, 0, 0), .42, 1.20) if L > 1 else None
    with group("Hall machinery"):
        for y, R, n, t in ((2.36, .42, 14, 20.), (1.76, .24, 8, -20.*8/14)):
            z = 1.05 if R > .3 else .74
            with moving("spin", (x1+.10, y, z), (1, 0, 0), t): gear(at((x1+.10, y, z), 90, 90), R, n, .10, "brass" if R > .3 else "copper", 5 if R > .3 else 0, .28)
        run([(x1+.12, .60, .02), (x1+.12, .60, 1.70), (x1-.10, .60, 1.70)], .075); run([(x1+.10, .30, .02), (x1+.10, .30, 1.40), (x1-.10, .30, 1.40)], .055, "copper"); valve((x1+.26, .60, .95), (1, 0, 0), .15); gauge((x1+.02, -2.2, 1.35), 90, .24, 60); [lattice((x1-.03, y, 1.10), 90, .50, .62, "warm" if L < 3 else "aetherm") for y in (-1.6, -2.8) if y != -2.2]
def roofs(L):
    x0, x1, E = HX-HW, HX+HW, 2.98; hw = HW+.44; y0, y1 = HY0-.42, HY1+.34
    split = y1 if L == 1 else -.62
    with group("Hall roof"): gable_roof(at((HX, y0, 0)), hw, (y1 if L == 1 else .1)-y0, E+.04, 4.62, .56, back=L == 1, inset=.34, field=((.10, .245), (.755, .90)) if L == 1 else ((.30, .70),))
    with group("Range sign"):
        T = at((HX, y0+.30, 3.58), 0, 90); disc(T, .50, .38, .10, "brass", 14, .085, name="sign gear"); lathe([(.40, 0), (.40, .05), (0, .08)], 14, m="player", T=T, name="sign plate", smooth=0)
        bow(frame((HX, y0+.15, 3.70), (1, 0, 0), (0, -1, 0)), 1.50, .40, .052, "gold"); arrow((HX, y0+.10, 4.16), (HX, y0+.10, 3.16), .036, True, "white")
    if L == 1:
        with group("Wind tower"):
            z = 4.40; y = 1.55; frus(1.10, 1.10, .92, .92, .36, (HX, y, z), "dkiron", "tower seat"); cyl(.40, .50, (HX, y, z+.34), "aetherl", 12, "lantern glass"); disc(at((HX, y, z+.40)), .56, .42, .10, "brass", 18, .085, name="ring gear"); [bar(pc((HX, y), 30+60*i, .43, z+.34), pc((HX, y), 30+60*i, .43, z+.86), .075, None, "dkiron", "lantern bar") for i in range(6)]; cone_roof((HX, y), .68, z+.86, .10, z+1.30, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); vane((HX, y, z+1.26), .72, 1.75)
        lamp((HX, 1.55, 5.0), "aether", .8)
    if L >= 2:
        ya, yb, z0, z1 = -.42, HY1-.10, 3.30, 4.86; b = HW-.10
        with group("Upper gallery"):
            room(2*b, yb-ya, z1-z0, (HX, (ya+yb)/2, z0), floor="dkiron", fz=z1-z0-.42); frame4(2*b+.14, yb-ya+.14, .12, (HX, (ya+yb)/2, 3.56)); n = 4
            for i in range(n+1): y = ya + (yb-ya)*i/n; [post((HX+g*(b+.02), y, 3.62), 1.22, .085, 8, foot=False, band=.84) for g in (-1, 1)]
            for i in range(n): y = ya + (yb-ya)*(i+.5)/n; lattice((HX-b, y, 3.98), -90, .62, .52, "aetherl", 2); lattice((HX+b, y, 3.98), 90, .62, .52, "aetherl", 2)
            [lattice((HX+g*.55, ya, 3.98), 0, .62, .52, "aetherl", 2) for g in (-1, 1)]; band((HX-b, yb-.1), (HX-b, ya+.1), 3.70, .15, .06, 0, .05); band((HX+b, ya+.1), (HX+b, yb-.1), 3.70, .15, .06, 0, .05); band((HX-b+.1, ya), (HX+b-.1, ya), 3.70, .15, .06, 0, .05)
        with group("Skirt roof"): hip_roof((HX, (ya+yb)/2), hw, (yb-ya)/2+.44, b, (yb-ya)/2, E+.04, 3.52, .56, ridge=False)
        with group("Upper roof"): gable_roof(at((HX, ya-.42, 0)), b+.46, yb-ya+.84, z1+.02, 6.26, .56, back=True, inset=.34, field=((.30, .70),))
        with group("Upper sign"): bullseye(at((HX, ya-.12, 5.42), 0, 90), .36, arrows=0)
        yt = 1.70; zt = 6.02
        if L == 2:
            with group("Wind tower"): frus(1.10, 1.10, .92, .92, .36, (HX, yt, zt), "dkiron", "tower seat"); cyl(.34, .66, (HX, yt, zt+.34), "aetherl", 12, "engine core"); coil((HX, yt), .41, zt+.40, zt+.98, 3, .078, seg=16); lathe([(.60, 0), (.60, .08), (.48, .12)], 14, (HX, yt, zt+1.0), "dkiron", "engine plate", 0); cone_roof((HX, yt), .72, zt+1.12, .10, zt+1.52, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); vane((HX, yt, zt+1.46), .66, 1.75)
            lamp((HX, yt, zt+.7), "aether", 1.4)
        with group("Gallery mains"):
            run([(HX+.4, yt+.10, zt+.62), (HX+1.42, yt+.10, zt+.62), (x1+.32, yt+.10, zt+.10), (x1+.32, yt+.10, 3.3)], .085, "steel", .26); valve((HX+1.0, yt+.10, zt+.82), (0, 0, 1), .15); [stack((HX-.55-.34*i, HY1-.62, 5.2), 1.55-.35*i, .115 - .015*i, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2) for i in (0, 1)]
    else:
        with group("Vents"): [stack((HX+.62+.34*i, HY1-.62, 3.5), 1.62-.32*i, .115 - .015*i, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2) for i in (0, 1)]; run([(HX+.62, HY1-.62, 4.72), (HX+.62, 2.1, 4.72), (HX+.36, 1.75, 4.72)], .07, "steel", .2)
def wheel(L):
    """Level 3: the great target, seen from the far end of any field, on a toothed wheel."""
    c = V(LANES[1]+.04, 3.02, 4.62); R = 1.72
    with group("Great target frame"):
        for g in (-1, 1): bar((c[0]+g*1.30, 3.52, 2.30), (c[0]+g*.10, 3.52, c[2]), .17, .19, "red", "wheel frame", (0, 1, 0)); box(.34, .32, .24, (c[0]+g*1.30, 3.52, 2.14), "dkiron", "frame shoe")
        for g in (-1, 1): x = c[0]+g*.92; box(.46, .60, .62, (x, 3.10, 2.42), "dkiron", "cradle"); box(.52, .66, .07, (x, 3.10, 2.98), "gold", "cradle line"); lathe([(.10, -.30), (.17, -.26), (.17, .26), (.10, .30)], 9, m="copper", T=at((c[0]+g*.86, c[1], 2.90), rx=90), name="cradle roller", smooth=0)
        bar((c[0]-.72, 3.52, 3.42), (c[0]+.72, 3.52, 3.42), .11, .13, "dkiron", "frame tie"); lathe([(.26, -.09), (.26, .09)], 10, m="gold", T=at((c[0], 3.54, c[2]), rx=90), name="axle box", smooth=0); bar((c[0], 2.94, c[2]), (c[0], 3.62, c[2]), .15, None, "dkiron", "axle")
    with group("Great target"):
        T = at(tuple(c), rx=90)
        with moving("spin", tuple(c), (0, -1, 0), 40.):
            disc(T, R, R-.17, .16, "brass", 30, .11, name="great gear"); ring(None, R-.19, .055, "gold", 30, 6, T @ Tm((0, 0, .06)), "wheel rim"); [box(R*2-.4, .13, .10, (0, 0, -.13), "red", "wheel spoke", T=T @ Rz(a)) for a in (0, 45, 90, 135)]
            for r0, r1, m, z in ((R-.21, 1.18, "white", .03), (1.18, .86, "player", .05), (.86, .56, "white", .07), (.56, .27, "red", .09)): disc(T @ Tm((0, 0, z-.02)), r0, r1, .08, m, 0, n=28, name="target ring", smooth=0)
            lathe([(.29, .05), (.29, .15), (.16, .24), (0, .26)], 12, m="gold", T=T, name="target boss", smooth=0); [lathe([(.075, 0), (.06, .05), (0, .065)], 7, m="gold", T=T @ Rz(22.5*i) @ Tm((1.33, 0, .05)), name="rim stud", smooth=0) for i in range(16)]
            for a, r, dx, dz in ((62, .78, .08, .10), (205, .98, -.10, .06), (318, .52, .10, -.02)): p = ap(T, (r*C(a), r*S(a), .06)); arrow(p, p + V(dx, -1.02, dz), .040, False)
    with group("Wheel drive"):
        q = (c[0]+R+.17, c[1], 3.38)
        with moving("spin", q, (0, -1, 0), -40*9/30.): gear(at(q, rx=90), .42, 9, .15, "copper", 0, .3)
        box(.30, .60, .80, (q[0], q[1]+.32, 2.58), "dkiron", "drive housing"); box(.36, .66, .08, (q[0], q[1]+.32, 3.36), "gold", "housing line")
def finder(L):
    """Level 3: twin telescopes on a turntable measure the distance."""
    y, z = 1.70, 5.96; c = (HX, y)
    with group("Finder tower"):
        frus(1.62, 1.50, 1.34, 1.26, .42, (HX, y, z), "dkiron", "tower seat"); lathe([(.60, 0), (.60, .72)], 8, (HX, y, z+.40), "cream", "tower wall", 0, 22.5); [post(tuple(pc(c, 22.5+45*i, .62, z+.40)), .74, .060, 7, foot=False, band=.80) for i in range(8)]; [lattice(tuple(pc(c, 45*i, .565, z+.62)), 45*i+90, .24, .32, "aetherl", 1) for i in range(8)]; lathe([(.80, 0), (.80, .10), (.70, .15)], 18, (HX, y, z+1.12), "dkiron", "turntable", 0); disc(at((HX, y, z+1.32)), .76, .56, .11, "brass", 22, .09, name="toothed ring")
    with group("Range finder"):
        with moving("rock", (HX, y, z), (0, 0, 1), 15., .62):
            zz = z+1.66; a = 267.; d, s = V(C(a), S(a), 0), V(-S(a), C(a), 0); o = V(HX, y, zz); lathe([(.46, -.28), (.46, .06), (.34, .16)], 10, tuple(o), "steel", "finder house", 0); [lathe([(.50, q), (.50, q+.06)], 10, tuple(o), "gold", "finder hoop", 0) for q in (-.24, -.02)]
            for g in (-1, 1):
                p = o + s*g*.27 + V(0, 0, .24); u = unit(d + V(0, 0, .10)); tube([p - u*.62, p - u*.20], .115, "copper", 9, "telescope", 40); tube([p - u*.22, p + u*.50], .145, "brass", 9, "telescope", 40); tube([p + u*.46, p + u*.86], .185, "brass", 9, "telescope", 40); [tube([p + u*q, p + u*(q+.07)], r, "gold", 9, "telescope ring", 0) for q, r in ((-.24, .175), (.44, .225), (.82, .225))]; tube([p + u*.885, p + u*.90], .165, "aether", 9, "lens", 0)
            box(.16, .70, .16, tuple(o + V(0, 0, .16)), "dkiron", "telescope yoke", a); bar(o + V(0, 0, .2), o + V(0, 0, .62), .09, None, "dkiron", "finder mast"); lathe([(.30, 0), (.34, .05), (.10, .26), (0, .34)], 10, tuple(o + V(0, 0, .56)), "player", "finder cap", 0); ring(tuple(o + V(0, 0, .60)), .325, .035, "gold", 12, 5, name="cap rim")
    lamp((HX, y, z+1.5), "aether", 1.2)
def archery(L):
    foundation(3.98, 3.98, 3.3, 5, .0); lanes(L); shooting(L); target_wall(L); hall(L); roofs(L)
    if L >= 2: steel_man(L)
    if L >= 3: wheel(L); finder(L)
    with group("Range standard"): flagpole((-3.78, 3.40, 0), (5.2, 6.0, 6.6)[L-1], -45, .72, 1.8) if L < 3 else flagpole((-3.80, 3.30, 0), 6.9, -45, .72, 1.9)
