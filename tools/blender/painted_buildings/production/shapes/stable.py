"""The Royal Stable, 8 x 8 m: arched stalls along the back, the farrier's forge front right, the paddock front left.
Level 1: one long roof. Level 2: two pavilions, and an engine whose main reaches the forge. Level 3: the clock tower with the golden horse; the heavy cavalry's armour is out."""
from parts import *
X, YF, YB, YM, H, E = 3.60, 1.24, 3.52, 2.38, 2.12, 2.84              # the stall block
def stalls(L):
    with group("Stall walls"):
        room(2*X-.6, YB-YF-.6, 2.6, (0, YM+.1, .02), "dstone", "wall core", .20, "stone2", .02); M = arcade((-X, YF), (X, YF), 0, H, 5, 1.04, 1.12, .32, rows=2, back="dark", deep=.03, r2=.21)
        courses((-X, YB), (-X, YF), 0, H, 3, 1.1, .32, "ashlar", 81); courses((X, YF), (X, YB), 0, H, 3, 1.1, .32, "ashlar", 82); courses((X, YB), (-X, YB), 0, H, 3, 1.05, .32, "ashlar", 83)
        frame4(2*X+.10, YB-YF+.10, .10, (0, YM, H)); room(2*X-.10, YB-YF-.10, E-H-.04, (0, YM, H+.10))
    with group("Stall doors"):
        for i, p in enumerate(M):
            if i == 2: continue
            x = p[0]; box(1.02, .10, .98, (x, YF+.20, .06), "red", "stall door"); [box(1.02, .05, .11, (x, YF+.14, z), "gold", "door strap") for z in (.16, .82)]; bar((x-.42, YF+.135, .30), (x+.42, YF+.135, .82), .05, .10, "dkiron", "door brace", (0, 0, 1)); lathe([(.10, 0), (.08, .05), (0, .07)], 8, m="player" if i % 2 else "gold", T=at((x, YF+.12, .56), rx=90), name="door boss", smooth=0)
    with group("Stalled horses"):
        for i, (m, mane, bt) in enumerate((("horse1", "mane", 4.6), ("horse3", "mane", 5.7), None, ("horse2", "mane", 5.1), ("horse1", "mane", 6.3))) if False else enumerate((("horse1", "mane", 4.6), ("horse3", "mane", 5.7), (None, None, 0), ("horse2", "mane", 5.1), ("horse1", "mane", 6.3))):
            if m is None: continue
            x = M[i][0]
            with place(at((x + (.05 if i % 2 else -.04), YF+.70, -.06), (6, -9, 0, 10, -5)[i], s=.95)):
                with moving("rock", (0, -.42, 1.35), (1, 0, 0), bt, .055): horse_head(m, mane, 1 if L >= 3 and i in (1, 3) else 0)
    with group("Middle way"):
        x = M[2][0]; box(1.10, .06, 1.9, (x, YF+.34, 0), "dark", "dark way")
        for g in (-1, 1): box(.50, .10, 1.76, (x+g*.255, YF+.22, .05), "red", "gate leaf"); [box(.48, .05, .11, (x+g*.255, YF+.16, z), "gold", "door strap") for z in (.22, 1.36)]
        with moving("spin", (x, YF+.12, .84), (0, -1, 0), 14.): gear(at((x, YF+.12, .84), rx=90), .26, 12, .08, "brass", 4, .32)
        lathe([(.095, 0), (.08, .05), (0, .06)], 10, m="aether", T=at((x, YF+.05, .84), rx=90), name="lock light", smooth=0); pave(x-.62, YF-.62, x+.62, YF+.04, 2, 1, .0, .11, 12)
    with group("Stall posts"):
        for x, y in [(-X-.02, YF-.05), (X+.02, YF-.05), (-X-.02, YB+.02), (X+.02, YB+.02), (0, YB+.05), (-X-.05, YM), (X+.05, YM)] + [(g*.724, YF-.09) for g in (-1, 1)]: post((x, y, 0), E-.04, .115 if abs(x) < 1 and y < 2 else .125)
    with group("Bands"):
        for a, b in (((-X+.14, YF), (-.88, YF)), ((.88, YF), (X-.14, YF))): band(a, b, H+.13, .20, .075, 1, .05)
        for x, s in ((-X, 1), (X, -1)): [band(*(((x, q1), (x, q0)) if s > 0 else ((x, q0), (x, q1))), H+.13, .20, .075, 0, .05) for q0, q1 in ((YF+.12, YM-.16), (YM+.16, YB-.12))]
        [band((b, YB), (a, YB), H+.13, .20, .075, 1, .05) for a, b in ((-X+.12, -.16), (.16, X-.12))]
    with group("Eaves"): [brackets(a, b, 2.66, n, .26, .13, -.04) for a, b, n in (((-X, YF), (-1.0, YF), 4), ((1.0, YF), (X, YF), 4), ((-X, YB), (-X, YF), 4), ((X, YF), (X, YB), 4), ((X, YB), (-X, YB), 10))]
    with group("Stall roof"): hip_roof((0, YM), 3.92, 1.52, 2.42, .001, E+.04, 4.10, .58)
    with group("Royal gable"):
        y0 = YF-.62; gable_roof(at((0, y0, 0)), 1.14, 1.9, 3.02, 3.98, .5, inset=.15); T = at((0, y0+.12, 3.36), 0, 90); disc(T, .40, .30, .10, "brass", 13, .08, name="sign gear"); lathe([(.32, 0), (.32, .05), (0, .07)], 14, m="player", T=T, name="sign plate", smooth=0)
        with place(at((.06, y0-.02, 2.68), 90, s=.44) @ Tm((0, .75, -.40))): horse_head("gold", kind="brass")
        [bar((g*.98, y0+.18, 2.98), (g*.98, YF, 2.98), .12, .14, "red", "roof beam") for g in (-1, 1)]; [lantern((g*.98, y0+.10, 2.94), .38, .10, .8) for g in (-1, 1)]
    up = unit(V(0, 1.52, 4.10-E-.04)); m = V(-2.22, YM-1.52*.58, E+.04 + (4.06-E)*.42)
    if L < 3:
        with group("Roof works"): roof_works(slope(m, (1, 0, 0), up), .92, .62, turn=8.)
    if L == 1:
        with group("Vents"): [stack((1.9+.34*i, YM+.42, 3.3), 1.55-.32*i, .115 - .015*i, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2) for i in (0, 1)]; run([(1.9, YM+.42, 4.30), (1.30, YM+.10, 4.30), (.62, YM+.10, 4.30), (.62, YM+.10, 3.9)], .07, "steel", .2)
    with group("Stall works"):
        q = lambda y, z: (-X-.09, y, z)
        for y, z, R, n, t in ((1.86, .96, .44, 14, 18.), (1.86+.60*C(35), .96-.60*S(35), .24, 8, -18*8/14.)):
            with moving("spin", q(y, z), (-1, 0, 0), t): gear(at(q(y, z), -90, 90), R, n, .10, "brass" if R > .3 else "copper", 5 if R > .3 else 0, .28)
        run([(-X-.10, 2.86, .02), (-X-.10, 2.86, 1.56), (-X+.1, 2.86, 1.56)], .075); run([(-X-.09, 3.14, .02), (-X-.09, 3.14, 1.24), (-X+.1, 3.14, 1.24)], .055, "copper"); valve((-X-.24, 2.86, .86), (-1, 0, 0), .15); [lattice((X-.03, y, 1.02), 90, .50, .56, "warm" if L < 3 else "aetherm") for y in (1.86, 3.02)]; [lattice((x, YB-.03, 1.02), 180, .50, .56, "dark") for x in (-2.4, -1.0, 1.0, 2.4)]
def smithy(L):
    """The farrier's forge: stone at its back and side, open to the court under a lacquered beam, a gold horseshoe for its sign."""
    x0, x1, y0, y1, h, e = .98, 3.52, -3.34, -.62, 1.98, 2.36; ym = (y0+y1)/2; hw = (y1-y0)/2+.40; z1 = 3.62
    with group("Forge walls"):
        M = arcade((x0, y0), (x1, y0), 0, h, 1, 1.26, 1.02, .32, rows=2, back=None, r2=.22); courses((x1, y0), (x1, y1), 0, h, 3, 1.0, .30, "ashlar", 121); courses((x1, y1), (x0, y1), 0, h, 3, 1.0, .30, "ashlar", 122); box(x1-x0+.08, .40, .10, ((x0+x1)/2, y0+.16, h), "wstone", "string course"); box(.40, y1-y0+.08, .10, (x1-.16, ym, h), "wstone", "string course"); box(x1-x0+.08, .40, .10, ((x0+x1)/2, y1-.16, h), "wstone", "string course")
        for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1))): band((a[0]+.12*np.sign(b[0]-a[0]), a[1]+.12*np.sign(b[1]-a[1])), (b[0]-.12*np.sign(b[0]-a[0]), b[1]-.12*np.sign(b[1]-a[1])), h+.12, .18, .07, 1, .02)
    with group("Forge posts"): [post((x, y, 0), e-.02, .12) for x, y in ((x0-.04, y0-.04), (x0-.04, y1+.02), (x0-.04, ym), (x1+.04, y0-.04), (x1+.04, y1+.04))]; bar((x0-.04, y0-.10, e-.14), (x0-.04, y1+.08, e-.14), .16, .18, "red", "forge beam"); [brackets((x0-.04, y1), (x0-.04, y0), e-.06, 5, .26, .12, .04)]
    with group("Forge roof"): gable_roof(at((x0-.42, ym, 0), -90), hw, x1-x0+.80, e+.04, z1, .52, back=True, wall="player", inset=.14, pitch=.28, own=(0, 1))
    with group("Horseshoe"): T = at((x0-.42, ym, 2.80), -90, 90); horseshoe(T @ Tm((0, 0, .06)), .50, .125)
    with group("Forge hearth"):
        pave(x0-.30, y0+.10, x1-.2, y1-.1, 3, 3, .0, .08, 31); block(1.10, .86, .74, (x1-.86, y1-.76, .06), 0, "stone2", .05, "hearth", back=True); box(.76, .56, .06, (x1-.86, y1-.76, .80), "forge", "hearth fire"); frus(1.16, .92, .50, .50, .70, (x1-.86, y1-.70, 1.42), "copper", "hearth hood"); lamp((x0+.75, ym, 1.0), "fire", 1.2 + .3*(L-1))
        with moving("rock", (x1-1.75, y1-.72, .52), (0, 1, 0), 3.2, .10): loft([(x1-2.05, y1-.72, .56), (x1-1.75, y1-.72, .56), (x1-1.45, y1-.72, .60)], [(.24, .26), (.20, .22), (.08, .08)], "dhide", 8, "bellows", 30)
    with group("Shoeing place"):
        with place(at((.62, -2.52, 0), -20)): lathe([(.30, 0), (.30, .06), (.24, .40)], 9, m="ashlar", name="anvil stone", smooth=0); frus(.52, .26, .40, .20, .20, (0, 0, .40), "steel", "anvil"); lathe([(.10, 0), (.05, .22), (0, .30)], 6, m="steel", T=at((-.22, 0, .52), 0, 0, -90), name="anvil horn", smooth=0); horseshoe(at((.08, 0, .635), 20), .12, .035, "bright")
        lathe([(.24, 0), (.29, .08), (.29, .44), (.25, .44), (.25, .36)], 11, (.66, -1.04, 0), "steel", "quench tub", 30); lathe([(.255, .37), (0, .37)], 11, (.66, -1.04, 0), "water", "water", 0, caps=False); [ring((.66, -1.04, z), .30, .028, "gold", 11, 5, name="tub hoop") for z in (.12, .38)]
    with group("Forge stack"):
        chimney(x1-.60, y1-.56, 2.62, (4.05, 4.55, 4.95)[L-1], .60, L, 1.90)
def lances(L):
    """The riders' lances stand ready by the gate."""
    with group("Lance rack"):
        with place(at((-.18, .02, 0), 0)):
            [post((g*.70, 0, 0), 1.30, .065, 7, foot=False, band=.88) for g in (-1, 1)]; [bar((-.78, y, z), (.78, y, z), .085, None, "red", "rack bar") for y, z in ((-.02, 1.08), (-.05, .40))]
            for i in range(5): x = -.52+.26*i; lance((x, -.24, .03), (x + (.05 if i % 2 else -.04), .16, 3.0 + (.16 if i % 2 else 0)), (.72, -.70, 0))
def mains(L):
    """Level 2: the engine's power reaches the forge by a pipe across the court."""
    with group("Forge main"): run([(.50, YM-.30, 4.50), (2.02, YM-.30, 4.50), (2.02, -.10, 4.50), (2.02, -.80, 3.20)], .085, "steel", .30); valve((2.02, .55, 4.70), (0, 0, 1), .15); [bar((2.02, y, 4.42), (2.02, y, 3.02), .09, None, "dkiron", "pipe stand") for y in (.62,)]
def paddock(L):
    with group("Yard ground"): yard(-3.82, -3.82, 3.82, YF, .04, 9, 11); pave(-.76, -3.92, .16, -.62, 1, 4, -.02, .09, 4)
    with group("Railing"): rail((-3.78, YF-.2), (-3.78, -3.78), 4, .92, first=False); rail((-3.78, -3.78), (-.92, -3.78), 2, .92, first=False)
    with group("Yard piers"), place(at((0, .04, 0))):
        for x in (-.86, .24): pier((x, -3.74, 0), 1.72 if L < 3 else 1.9, .42, rows=2); z = 1.91 if L < 3 else 2.09; box(.48, .06, .36, (x, -3.98, .92), "player", "gate plate"); lathe([(.15, 0), (.15, .06), (.09, .10)], 8, (x, -3.74, z), "gold", "lamp foot", 0); lathe([(0, 0), (.10, .06), (.13, .16), (.07, .30), (0, .36)], 8, (x, -3.74, z+.08), "aether" if L > 1 else "warmh", "gate lamp", 0)
    with group("Hurdle"):
        with place(at((-2.05, -2.62, 0), 0)):
            for g in (-1, 1): block(.34, .34, .16, (g*.92, 0, 0), 0, "wstone", .03, "hurdle foot", back=True); post((g*.92, 0, .12), 1.05, .07, 8, foot=False, band=.86)
            for z in (.42, .78):
                bar((-.90, -.09, z), (.90, -.09, z), .11, None, "red", "hurdle bar"); [bar((x-.05, -.09, z), (x+.05, -.09, z), .15, None, "gold", "bar hoop") for x in (-.55, 0, .55)]
    with group("Paddock horse"):
        T = at((-2.35, -.72, .02), -28)
        horse_body(T, L)
    with group("Trough"):
        with place(at((-3.24, .52, 0), 90)): block(1.36, .58, .52, (0, 0, 0), 0, "wstone", .05, "trough", back=True); box(1.10, .34, .03, (0, 0, .51), "water", "water"); [box(1.42, .06, .08, (0, g*.28, .47), "gold", "trough line") for g in (-1, 1)]
        run([(-3.56, 1.12, .02), (-3.56, 1.12, .98), (-3.30, .98, .98), (-3.30, .98, .70)], .06, "copper", .14); valve((-3.56, 1.12, 1.16), (0, 0, 1), .14)
    with group("Hay rack"):
        with place(at((-1.22, .62, 0), 4)):
            for g in (-1, 1): bar((g*.44, .10, 0), (g*.44, .10, 1.02), .08, None, "dkiron", "rack post")
            loft([(-.42, 0, .66), (-.2, -.02, .72), (.14, .0, .70), (.42, 0, .66)], [(.20, .20), (.27, .27), (.26, .26), (.19, .19)], "hay", 7, "hay", 30); [bar((-.46, -.24, z), (.46, -.24, z), .06, None, "gold" if z > .8 else "dkiron", "rack bar") for z in (.52, .90)]; [bar((-.40+.20*i, -.05, .38), (-.40+.20*i, -.26, .92), .05, None, "dkiron", "rack bar") for i in range(5)]
def horse_body(T, L):
    """The horse of the unit that this level brings: an Outrider's, then a Cataphract's in its armour."""
    K_ = len(K.pieces); horse(T, "horse3" if L >= 3 else "horse1", bard=1 if L >= 3 else 0)
def saddles(L):
    with group("Saddle rack"):
        with place(at((-3.30, -2.15, 0), 90)):
            [bar((g*.62, 0, 0), (g*.62, 0, .92), .09, None, "dkiron", "rack post") for g in (-1, 1)]; bar((-.74, 0, .92), (.74, 0, .92), .10, None, "red", "saddle bar")
            for i, x in enumerate((-.36, .10)): loft([(x-.17, 0, .90), (x+.17, 0, .90)], [(.24, .15), (.24, .15)], "psaddle", 8, "saddle cloth", 50); loft([(x-.12, 0, 1.02), (x, 0, 1.0), (x+.13, 0, 1.05)], [(.13, .06), (.15, .06), (.12, .08)], "red", 7, "saddle", 50)
def pavilions(L):
    """Level 2: rooms over both ends."""
    a, z0, z1 = .92, 3.30, 4.72
    for g in (-1, 1):
        if g < 0 and L >= 3: continue
        x = g*2.62
        with group("Pavilion"):
            room(2*a, 2*a, z1-z0, (x, YM, z0), floor="dkiron", fz=z1-z0-.42); frame4(2*a+.16, 2*a+.16, .12, (x, YM, 3.62)); [post((x+sx*a, YM+sy*a, 3.70), 1.0, .085, 8, foot=False, band=.82) for sx in (-1, 1) for sy in (-1, 1)]
            for rz, (dx, dy) in ((0, (0, -a)), (180, (0, a)), (-90, (-a, 0)), (90, (a, 0))): lattice((x+dx, YM+dy, 3.98), rz, .74, .46, "aetherl", 3)
            c = [(x-a, YM-a), (x+a, YM-a), (x+a, YM+a), (x-a, YM+a)]; [band(c[i], c[(i+1) % 4], 3.76, .14, .06, 0, .05) for i in range(4)]
        with group("Pavilion roof"): hip_roof((x, YM), a+.42, a+.42, .10, .10, z1+.02, 5.72, .5, ridge=False); finial((x, YM, 5.68), 1.0)
    with group("Coil engine"):
        zc = 3.98; frus(1.5, 1.2, 1.25, 1.0, .28, (0, YM, zc-.10), "dkiron", "engine seat"); h = .86; cyl(.34, h, (0, YM, zc+.18), "aetherl", 12, "engine core"); coil((0, YM), .41, zc+.22, zc+.18+h-.04, 5, .075, seg=16); [piston(tuple(pc((0, YM), 45+90*i, .58, zc+.16)), h+.06, .060, 8) for i in range(4)]; lathe([(.72, 0), (.72, .08), (.56, .12)], 16, (0, YM, zc+.18+h), "dkiron", "engine plate", 0); disc(at((0, YM, zc+.18+h+.18)), .58, .42, .10, "brass", 18, .085, name="ring gear"); cone_roof((0, YM), .56, zc+h+.42, .08, zc+h+.78, 12, 15, own=(1, 2, 5, 6, 9, 10), pitch=.26); aerial((0, YM, zc+h+.72), .42, 1); lamp((0, YM, zc+.7), "aether", 1.5)
        [stack((-.95-.32*i, YM+.5, 3.6), 1.7-.3*i, .11 - .012*i, "steel" if i == 0 else "copper", "copper" if i == 0 else "gold", 2) for i in (0, 1)]
def clock(L):
    """Level 3: the clock tower and the golden horse."""
    x, a, z0, z1 = -2.62, .90, 3.10, 6.50
    with group("Clock tower"):
        room(2*a, 2*a, z1-z0, (x, YM, z0), floor="dkiron", fz=z1-z0-.42); c = [(x-a, YM-a), (x+a, YM-a), (x+a, YM+a), (x-a, YM+a)]
        for i in range(4): courses(c[i], c[(i+1) % 4], 3.2, 3.86, 1, .92, .20, "ashlar", 90+i, out=.06); band(c[i], c[(i+1) % 4], 4.57, .15, .06, 0, .05)
        for z in (3.86, 4.75): frame4(2*a+.20, 2*a+.20, .11, (x, YM, z))
        [post((p[0], p[1], 3.90), z1-3.94, .095, 8, foot=False, band=.88) for p in c]
        for rz, (dx, dy) in ((0, (0, -a)), (180, (0, a)), (-90, (-a, 0)), (90, (a, 0))): lattice((x+dx, YM+dy, 4.02), rz, .80, .44, "aetherl", 3)
    for rz, (dx, dy) in ((0, (0, -a-.02)), (-90, (-a-.02, 0)), (90, (a+.02, 0)), (180, (0, a+.02))):
        with group("Clock"):
            T = at((x+dx, YM+dy, 5.69), rz, 90); disc(T @ Tm((0, 0, .04)), .74, .60, .11, "brass", 20, .09, name="clock gear"); lathe([(.60, 0), (.60, .06), (0, .06)], 20, m="white", T=T, name="clock face", smooth=0); lathe([(0, -.03), (.60, -.03), (.60, 0)], 20, m="dkiron", T=T, name="clock back", smooth=0); ring(None, .60, .045, "gold", 24, 5, T @ Tm((0, 0, .07)), "clock rim"); [box(.055, .15, .03, (0, .46, .055), "dkiron" if i % 3 else "aether", "hour mark", T=T @ Rz(30*i)) for i in range(12)]; lathe([(.10, 0), (.08, .09), (0, .11)], 10, m="gold", T=T @ Tm((0, 0, .05)), name="clock hub", smooth=0)
            if rz in (0, -90):
                o = ap(T, (0, 0, .09)); n = T[:3, 2]
                with moving("spin", o, n, -60.): bar(ap(T, (0, -.08, .11)), ap(T, (0, .48, .11)), .07, .035, "dkiron", "minute hand", n)
                with moving("spin", o, n, -720.): bar(ap(T, (.05, .03, .085)), ap(T, (-.30, -.17, .085)), .09, .035, "red", "hour hand", n)
            else: bar(ap(T, (0, -.08, .11)), ap(T, (0, .48, .11)), .07, .035, "dkiron", "minute hand", T[:3, 2]); bar(ap(T, (.05, .03, .085)), ap(T, (-.30, -.17, .085)), .09, .035, "red", "hour hand", T[:3, 2])
    with group("Clock roof"): hip_roof((x, YM), a+.44, a+.44, .26, .26, z1+.02, 7.34, .5, ridge=False); frus(.72, .72, .60, .60, .20, (x, YM, 7.28), "gold", "statue foot")
    with group("Golden horse"): horse(at((x, YM+.02, 7.48), -45, s=.47), "gold", kind="brass", pose="rear", cloth=False)
    lamp((x-1.2, YM-1.2, 5.7), "aether", .8)
def stable(L):
    foundation(3.98, 3.98, 3.3, 5, .0); paddock(L); stalls(L); smithy(L); lances(L); saddles(L)
    if L >= 2: pavilions(L); mains(L)
    if L >= 3: clock(L)
    with group("Stable standard"): flagpole((3.34, .36, 0), (5.4, 6.2, 6.9)[L-1], -45, .72, 1.9)
