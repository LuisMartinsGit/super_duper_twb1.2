"""What each culture builds on each ruin. L = level 1..3, always additive: a level never moves or widens what stands."""
from kits import *
from ruins import *
BUILD = {}
def state(k, s):
    def w(f): BUILD[k, s] = f; return f
    return w
def tiers(c, spec, L, crest=1.0):
    """Stacked storeys: (level, w, d, z0, z1, windows, roof a, b, ra, rb, roof z1)."""
    top = 0
    for lv, w, d, z0, z1, n, a, b, ra, rb, zr in spec:
        if L < lv: continue
        group(f"L{lv} Keep storey" if lv > 1 else "Keep"); al_storey(c, w, d, z0, z1, n); al_roof(c, a, b, ra, rb, z1-.06, zr); top = zr
    if crest and L >= 3: group("L3 Crystal crown"); al_crest((c[0], c[1], top-.04), crest)
def mend(x, y, z0, z1, w=.92, m="wall", cap="trim"):
    """New masonry that brings a broken post back to height."""
    box(w, w, z1-z0, (x, y, z0), m, .02, "mended post"); box(w+.18, w+.18, .16, (x, y, z1-.02), cap, .02, "post cap")

# ═══ A: Pillared Hall ═══
X, F = 4.12, .38; ZB = F+3.05+.77
@state("A", "age0")
def A0(L):
    group("Hut"); a0_gable(at((.35, 1.75, F), rz=90), 5.2, 4.1, 2.0, 4.35, 3); group("Cloth")
    a0_cloth((-2.2, -3.15, 4.75), (2.2, -3.15, 4.75), (2.5, -.35, 2.75), (-2.3, -.35, 2.95), .55); a0_cloth((-4.0, -.9, 3.9), (-4.0, 1.3, 3.9), (-2.1, 1.6, 2.6), (-2.1, -.9, 2.5), .30)
    for p in ((2.5, -.35, 2.85), (-2.3, -.35, 3.05), (-2.1, -.9, 2.6)): a0_pole((p[0], p[1], F), p)
    group("Lookout"); zt = 5.90
    for x in (-1.0, .9): a0_pole((x, -4.15, zt), (x+.05, -4.1, zt+1.2)); a0_pole((x, -3.3, zt), (x, -3.35, zt+1.4))
    box(2.3, 1.15, .09, (-.05, -3.72, zt+.02), "board", 0, "deck", rz=1.5); a0_thatch(quad((-1.35, -4.55, zt+.95), (1.25, -4.55, zt+1.0), (1.2, -2.9, zt+1.5), (-1.3, -2.9, zt+1.45)), 6, 3, 8, .12, .08, 2); a0_ladder((-2.95, -4.45, .3), (-2.45, -3.9, 5.7)); flag((1.75, -3.6, 5.85), 2.0)
    group("Yard"); a0_fire((-1.6, -1.55, F)); a0_crates((3.0, -2.6, F), 1); a0_fence((2.7, -4.45), (4.5, -4.45), 1, z=.2); a0_fence((-4.55, -.6), (-4.55, 1.0), 2, z=.2); a0_planks((-1.0, 4.15), (1.0, 4.15), 2.6, F, 4)
    for a, b in (((3.2, 2.9, F), (4.0, 3.9, 3.9)), ((-3.0, 3.2, F), (-3.9, 3.9, 2.4))): a0_pole(a, b, .09)

@state("A", "al")
def A_al(L):
    XW, YB = X-.12, 3.93; group("Infill walls"); ys = (-3.85, -1.15, 1.45, 4.05); mend(-X, 4.05, F+1.55, F+3.02, .84); mend(X, -3.85, F+2.1, F+3.02, .84)
    for s in (-1, 1):
        for i in range(3): a, b = (s*XW, ys[i]+.45), (s*XW, ys[i+1]-.45); al_arcade(*((a, b) if s > 0 else (b, a)), F, F+3.0, 1, .36)
    for a, b in ((-X, -1.35), (-1.35, 1.35), (1.35, X)): al_arcade((b-.45, YB), (a+.45, YB), F, F+3.0, 1, .36)
    for s in (-1, 1): al_arcade((s*3.07-.52, -3.70), (s*3.07+.52, -3.70), F, F+3.0, 1, .36)
    group("Battlements")
    for s in (-1, 1): a, b = (s*X, -3.35), (s*X, 3.55); al_merlons(*((a, b) if s > 0 else (b, a)), ZB, .32)
    al_merlons((3.35, 4.05), (-3.35, 4.05), ZB, .32); [al_merlons((s*3.45-.75, -3.85), (s*3.45+.75, -3.85), ZB, .30, step=.8) for s in (-1, 1)]
    group("Gate"); al_arcade((-1.25, -3.30), (1.25, -3.30), F, F+4.4, 1, .5, .60, .60, False); al_door((0, -3.42, F), 1.3, 2.2); [column((s*.98, -3.98, F), 4.36, .16, "wall", 12) for s in (-1, 1)]
    box(3.7, .95, .62, (0, -3.62, 5.92), "wall", .02, "attic"); al_roof((0, -3.55), 2.20, .72, 1.45, .02, 6.50, 7.25, up=.24); al_pediment((0, -4.16, 6.12), 2.5, .86, .9)
    c = (0, 1.0); group("Podium"); al_base(c, 4.9, 4.4, F, 1.75); group("Temple storey"); al_peristyle(c, 3.75, 3.2, 1.75, 3.95, 5, 4, .15); al_roof(c, 2.55, 2.30, 1.45, 1.20, 3.92, 5.0); al_pediment((0, c[1]-2.02, 4.08), 2.1, .88, 1.2); al_pediment((-2.27, c[1], 4.08), 1.8, .80, 1.2, -90)
    tiers(c, [(1, 2.70, 2.30, 4.82, 5.95, 3, 2.08, 1.90, .88, .04, 7.45), (2, 2.10, 1.80, 6.72, 7.90, 2, 1.75, 1.60, .72, .04, 9.20), (3, 1.60, 1.40, 8.52, 9.52, 2, 1.40, 1.30, .10, .10, 10.80)], L)
    if L >= 2:
        group("L2 Front turrets")
        for s in (-1, 1): al_turret((s*3.80, -3.62), 1.50, ZB-.04, ZB+1.80, .96, 1.2)
        group("L2 Banners"); [banner((s*3.07, -3.98, F+2.75), .58, 1.55) for s in (-1, 1)]; banner((0, c[1]-1.20, 5.85), .55, .85)
    if L >= 3:
        group("L3 Rear turrets")
        for s in (-1, 1): al_turret((s*3.80, 3.72), 1.50, ZB-.04, ZB+2.25, .96, 1.3, "crystal")
        group("L3 Gatehouse"); al_storey((0, -3.55), 2.5, .95, 6.80, 7.55, 3); al_roof((0, -3.55), 1.75, .82, 1.05, .02, 7.50, 8.25, up=.24)

@state("A", "ru")
def A_ru(L):
    c = (0, .85); mend(-X, 4.05, F+1.55, F+3.02, .84, "sand"); mend(X, -3.85, F+2.1, F+3.02, .84, "sand")
    group("Dome hall"); lathe([(3.15, 0), (3.15, .22), (2.95, .26)], 16, (*c, F-.02), "trim", name="dais"); ru_arcade(c, 2.62, F+.2, 3.05, 8); lathe([(2.42, 0), (2.36, .50), (2.5, .58)], 24, (*c, F+3.35), "sand", name="drum"); ru_dome(c, 2.36, F+3.90, .95)
    group("Gate"); ru_infill((0, -3.72, F), 2.45, 4.42, .84, .9); [ru_kiosk((s*1.95, -3.72), F+5.55, .46, .75, 6) for s in (-1, 1)]
    group("Silk")
    for s in (-1, 1): ru_awning((s*X, -.95, ZB), (s*X, 1.25, ZB), (s*2.35, 1.85, F+3.2), (s*2.35, -.15, F+3.2), .30); ru_sail((s*X, -3.85, 3.60), (s*2.55, -3.10, 5.35), (s*4.0, -1.35, 4.30), .42); ru_curtain((s*X, -.62), (s*X, .92), F, F+2.95)
    ru_awning((-1.2, 4.05, ZB), (1.2, 4.05, ZB), (1.0, 3.3, F+3.2), (-1.0, 3.3, F+3.2), .15)
    if L >= 2:
        group("L2 Rear minarets"); [ru_minaret((s*4.02, 3.95), F+3.12, 6.2, .40) for s in (-1, 1)]
        group("L2 Side domes"); [(lathe([(.86, 0), (.80, .36), (.88, .42)], 16, (s*X*.985, .15, ZB-.03), "sand", name="drum"), ru_dome((s*X*.985, .15), .76, ZB+.38, 1.0, ribs=8)) for s in (-1, 1)]
    if L >= 3:
        group("L3 Front minarets"); [ru_minaret((s*4.02, -3.80), F+3.12, 5.4, .36) for s in (-1, 1)]
        group("L3 Balloon"); ru_balloon((0, .85, 11.85), 1.38, .42)
        for x, y, z in ((-4.02, 3.95, 9.0), (4.02, 3.95, 9.0), (-4.02, -3.8, 8.2), (4.02, -3.8, 8.2)): rope((x, y, z), (x*.07, .85 + (y-.85)*.07, 9.72), .35)

@state("A", "fe")
def A_fe(L):
    mend(-X, 4.05, F+1.55, F+3.0, .90, "board", "iron"); mend(X, -3.85, F+2.1, F+3.0, .90, "board", "iron")
    group("Longhall"); fe_hall(at((0, .33, 0)), 5.7, 4.6, F, 2.15, 6.35, over=.35, rise=.65, prow=.95)
    group("Horned gate"); fe_horns((0, -3.72, 5.75), 4.3, 2.55, .30, m="trim"); [box(1.46, 1.66, .22, (s*1.86, -3.72, z), "iron", .02, "iron strap") for s in (-1, 1) for z in (1.6, 3.4)]
    group("Palisade"); [fe_palisade((s*X, y0), (s*X, y1), 2.5, F-.1, i+10*s) for s in (-1, 1) for i, (y0, y1) in enumerate(((-3.3, -1.7), (-.6, .9), (2.0, 3.5)))]; [fe_palisade((s*2.65, -3.85), (s*3.55, -3.85), 2.4, F-.1, 40+s) for s in (-1, 1)]
    if L >= 2:
        group("L2 Furnace"); fe_furnace((-3.30, 2.55), 1.20, 2.9, 235, F-.05); fe_stack((-3.30, 2.55), F+2.6, 6.6, .66)
        group("L2 Runestone"); fe_rune((3.15, -2.65, F), 2.7, 1.05, 30); fe_pyre((-3.0, -2.55, F), 1.0)
    if L >= 3:
        group("L3 Great stack"); fe_stack((3.30, 2.80), F, 11.9, .80, spikes=8); group("L3 Upper hall"); fe_hall(at((0, .45, 0)), 4.1, 2.3, 4.6, 6.75, 9.35, over=.35, rise=.55, prow=.95, door_=False, ov=.45)
        group("L3 Gate fires"); [fe_pyre((s*2.35, -3.72, 5.85), .62) for s in (-1, 1)]; [spike((s*X, y, F+3.0), (s*.18, 0, 1), 1.6, .13) for s in (-1, 1) for y in (-3.85, 4.05)]

# ═══ B: Broken Tower ═══
C_, BR = (.25, .70), BRK_DIR
rb = lambda z: TB["r0"] + (TB["r1"]-TB["r0"])*z/TB["H"]
pol = lambda a, r, c=C_: (c[0] + r*math.cos(D(a)), c[1] + r*math.sin(D(a)))
CORN = [(-3.68, -3.68), (3.68, -3.68), (3.68, 3.68), (-3.68, 3.68)]
@state("B", "age0")
def B0(L):
    group("Thatch cone"); ax, ay = .45, .55
    a0_thatch(lambda u, v: (C_[0] + ax*v + 2.62*(1-v)*math.cos(6.2832*u), C_[1] + ay*v + 2.62*(1-v)*math.sin(6.2832*u), 2.55 + 3.55*v), 16, 5, 11, .16, .12, 4)
    a0_pole((C_[0]+ax, C_[1]+ay, 5.6), (C_[0]+ax+.1, C_[1]+ay+.05, 6.9)); [a0_pole((*pol(a, 1.2), 4.9), (*pol(a+180, .1), 6.75), .05) for a in (100, 220, 340)]
    group("Lookout"); q = pol(38, 2.35); box(1.9, 1.7, .10, (q[0], q[1], 5.72), "board", 0, "deck", rz=38); P = [(q[0]+x, q[1]+y) for x, y in ((-.7, -.7), (.7, -.7), (.7, .7), (-.7, .7))]
    for i, p in enumerate(P): a0_pole((*p, 5.7), (*p, 6.85 + .3*(i > 1)))
    a0_thatch(quad((P[0][0]-.3, P[0][1]-.3, 6.75), (P[1][0]+.3, P[1][1]-.3, 6.8), (P[2][0]+.3, P[2][1]+.3, 7.2), (P[3][0]-.3, P[3][1]+.3, 7.15)), 5, 3, 12, .12, .08, 2); flag((q[0]+.95, q[1]-.75, 5.6), 2.2)
    group("Awning"); a, b = pol(158, 2.9), pol(208, 2.9); a0_cloth((*a, 2.9), (*b, 2.9), (-4.62, -1.45, 1.95), (-4.55, 1.75, 2.15), .35); a0_pole((-4.62, -1.45, 0), (-4.62, -1.45, 2.1)); a0_pole((-4.55, 1.75, 0), (-4.55, 1.75, 2.3)); a0_pole((-4.72, .15, 0), (-4.70, .15, 2.0)); a, b = pol(222, 2.9), pol(252, 3.0); a0_cloth((*a, 3.1), (*b, 3.4), (-1.15, -4.55, 2.2), (-3.3, -2.95, 2.05), .3); a0_pole((-1.15, -4.55, 0), (-1.15, -4.55, 2.35)); a0_pole((-3.3, -2.95, 0), (-3.3, -2.95, 2.2))
    group("Patches"); [box(.27, .08, 1.35 + .25*math.sin(i*2.1), (*pol(147 + i*5.6, 2.72), 1.75), "board", 0, "plank", rz=147 + i*5.6 + 90, ry=3*math.sin(i*3)) for i in range(12)]
    group("Yard"); a0_fire((2.35, -3.35, .2)); a0_crates((3.6, -1.9, .1), 2); a0_fence((-4.5, 2.4), (-4.5, -.6), 4); a0_ladder((*pol(300, 3.9), .1), (*pol(312, 2.6), 4.4), side=(.8, .6, 0)); box(1.5, .06, 2.1, (C_[0], C_[1]-3.25, .15), "canvas", 0, "door hide")

def b_shell(z1, m, prof=()): al_drum(C_, [(rb(0)-.24, 0), (rb(z1)-.22, z1)] + list(prof), m=m)
@state("B", "al")
def B_al(L):
    group("New masonry"); b_shell(5.35, "wall"); [lathe([(rb(z)-.24, 0), (rb(z)-.12, .05), (rb(z)-.12, .15), (rb(z)-.24, .20)], 36, (*C_, z), "trim", name="string course") for z in (2.75, 4.25)]
    for i, a in enumerate(range(125, 245, 24)): q = pol(a, rb(3.4)-.30); box(.66, .30, 1.15, (*q, 3.0), "trim", .02, "window frame", rz=a+90); box(.36, .36, .92, (*q, 3.10), "dark", 0, "window", rz=a+90)
    merlon_ring(C_, 2.62, 5.45, 16); cyl(2.25, .10, (*C_, 5.58), "stone", 32, name="roof deck")
    group("Curtain wall")
    for a, b, n in (((-4.20, 2.7), (-4.20, -2.7), 3), ((4.20, -2.7), (4.20, 2.7), 3), ((2.7, 4.20), (-2.7, 4.20), 3), ((-2.7, -4.20), (-1.25, -4.20), 1), ((1.75, -4.20), (2.7, -4.20), 1)): al_panel(a, b, 0, 2.15, .40, n, 0); al_merlons(a, b, 2.15, .03, step=.88)
    group("Bastions")
    for x, y in CORN: lathe([(1.0, 0), (.96, 2.75)], 20, (x, y, 0), "wall", name="new masonry"); merlon_ring((x, y), .98, 2.86, 8, .38, th=.24, foot=.18)
    group("Gate"); al_arcade((-1.25, -4.10), (1.75, -4.10), 0, 3.0, 1, .62, .56, .82, False); al_door((.25, -4.30, 0), 1.35, 2.1); al_roof((.25, -4.02), 1.80, .72, 1.1, .02, 2.98, 3.85, up=.24); al_pediment((.25, -4.56, 3.08), 1.5, .62, .6)
    group("Temple storey"); [column((*pol(a, 1.70), 5.68), 1.25, .13, "wall", 10) for a in range(0, 360, 36)]; lathe([(1.25, 0), (1.25, 1.2)], 20, (*C_, 5.68), "stone", name="cella"); lathe([(1.92, 0), (1.92, .20)], 20, (*C_, 6.84), "wall", name="entablature")
    al_roof(C_, 2.15, 2.15, .90, .04, 6.96, 8.25)
    tiers(C_, [(2, 2.05, 1.90, 7.55, 8.62, 2, 1.72, 1.62, .70, .04, 9.80), (3, 1.55, 1.40, 9.18, 10.08, 2, 1.36, 1.28, .10, .10, 11.15)], L, .92)
    if L >= 2: group("L2 Front turrets"); [al_round((x, y), .80, 3.05, 4.65, rh=1.45, over=.36) for x, y in CORN[:2]]
    if L >= 3: group("L3 Rear turrets"); [al_round((x, y), .80, 3.05, 5.35, rh=1.55, fin="crystal", over=.36) for x, y in CORN[2:]]

@state("B", "ru")
def B_ru(L):
    group("New masonry"); b_shell(4.35, "sand"); lathe([(2.70, 0), (2.88, .12), (2.88, .26), (2.60, .32)], 36, (*C_, 4.30), "trim", name="cornice"); ru_dome(C_, 2.42, 4.55, .98, ribs=12)
    group("Great arch"); q = pol(BR, 2.95); ru_arch((*q, 0), 1.75, 3.75, 2.95, 4.75, .85, BR+90); [ru_minaret(pol(BR+s*28.5, 3.32), 0, 5.5, .17, False) for s in (-1, 1)]
    group("Bastions")
    for (x, y), h in zip(CORN, (2.0, 2.75, 2.4, 3.1)): lathe([(1.02, 0), (.97, h), (1.10, h+.04), (1.10, h+.18)], 16, (x, y, 0), "sand", name="new masonry")
    ru_cap(CORN[0], 2.16, 1.10)
    group("Silk"); ru_awning((-1.2, -2.05, 3.3), (1.7, -2.35, 3.3), (2.35, -4.55, 2.5), (-1.75, -4.5, 2.4), .32, poles=((2.35, -4.55, 2.5), (-1.75, -4.5, 2.4))); ru_awning((3.05, .1, 3.4), (3.05, 2.3, 3.4), (4.72, 2.4, 2.5), (4.72, -.4, 2.4), .3, poles=((4.72, 2.4, 2.5), (4.72, -.4, 2.4)))
    if L >= 2: group("L2 Side minarets"); ru_minaret(CORN[3], 3.25, 6.3, .42); ru_minaret(CORN[1], 2.90, 6.4, .42)
    if L >= 3:
        group("L3 Rear minaret"); ru_minaret(CORN[2], 2.55, 7.9, .42); group("L3 Balloon"); ru_balloon((C_[0], C_[1], 11.95), 1.36, .42)
        for x, y, z in ((-3.68, 3.68, 9.1), (3.68, -3.68, 8.9), (3.68, 3.68, 9.9)): rope((x, y, z), (C_[0] + (x-C_[0])*.07, C_[1] + (y-C_[1])*.07, 9.82), .3)

@state("B", "fe")
def B_fe(L):
    group("Furnace tower"); b_shell(3.7, "rune", [(2.52, 4.2), (1.90, 5.4), (1.38, 6.5), (1.16, 7.6), (1.42, 7.68), (1.42, 7.95), (1.10, 7.95), (.98, 7.6)]); cyl(1.02, .06, (*C_, 7.66), "glow", 16, name="fire glow")
    [lathe([(r+.02, -.10), (r+.12, -.07), (r+.12, .07), (r+.02, .10)], 28, (*C_, z), "metal", name="iron band") for r, z in ((2.42, 4.32), (1.90, 5.38), (1.41, 6.42), (1.20, 7.20))]; [spike((*pol(a, 1.32), 7.8), (math.cos(D(a))*.28, math.sin(D(a))*.28, 1), .95, .10) for a in range(0, 360, 45)]
    group("Longhall"); q = pol(BR, 2.55); fe_hall(at((*q, 0), rz=BR+90), 3.4, 3.4, 0, 1.75, 4.65, over=.32, rise=.45, prow=.70, back=False)
    group("Palisade"); [fe_palisade(a, b, 2.3, 0, i) for i, (a, b) in enumerate((((1.5, -4.2), (2.65, -4.2)), ((-2.6, -4.2), (-.9, -4.2)), ((4.2, -2.6), (4.2, 2.6)), ((2.6, 4.2), (-2.6, 4.2))))]
    for i, ((x, y), h) in enumerate(zip(CORN, (1.75, 2.45, 2.1, 2.85))): cyl(.98, .16, (x, y, h+.28), "board", 12, name="deck"); [spike((x+.92*math.cos(D(a)), y+.92*math.sin(D(a)), h-.1), (math.cos(D(a))*.26, math.sin(D(a))*.26, 1), 1.35, .09, "wood") for a in range(15, 375, 45)]
    if L >= 2: group("L2 Second stack"); fe_stack(CORN[3], 2.9, 6.4, .56); group("L2 Fires"); fe_pyre((*CORN[0], 2.15), .9); fe_rune((3.0, -2.75, 0), 2.7, 1.05, 35)
    if L >= 3:
        group("L3 Third stack"); fe_stack(CORN[2], 2.1, 9.9, .64, spikes=8); group("L3 Iron crown"); lathe([(1.22, 0), (1.0, 1.0), (.90, 2.35), (1.18, 2.45), (1.18, 2.75), (.86, 2.75), (.80, 2.40)], 16, (*C_, 7.65), "iron", name="upper stack"); cyl(.80, .06, (*C_, 10.07), "glow", 14, name="fire glow"); [spike((*pol(a, 1.08), 10.2), (math.cos(D(a))*.34, math.sin(D(a))*.34, 1), 1.35, .10) for a in range(0, 360, 45)]
        fe_horns((*pol(BR, 3.75), 4.9), 1.7, 1.7, .17, rz=BR+90, m="trim")

# ═══ C: Great Capstone ═══
ZT = CAP["z"]+CAP["t"]-.06
COR = [(.05, -3.82), (-2.75, -3.45), (-4.3, -1.65), (-4.0, 1.5), (-2.05, -1.15)]
def slab_corner(z0, z1, m, k=0.0, name="new corner"):
    """Fills the missing corner of the capstone between two heights; k grows the outer edges."""
    g = [(0, -1), (-.45, -.9), (-.9, -.45), (-1, .1), (0, 0)]; p = [(x+a*k, y+c*k) for (x, y), (a, c) in zip(COR, g)]; n = len(p)
    obj(name, [(x, y, z) for z in (z0, z1) for x, y in p], [tuple(range(n)), tuple(reversed(range(n, 2*n)))] + [(i, (i+1) % n, n+(i+1) % n, n+i) for i in range(n)], m, 0, .03)
@state("C", "age0")
def C0(L):
    group("Hut on top"); a0_gable(at((1.15, .75, ZT), rz=20), 3.5, 3.0, 1.35, 3.0, 5); flag((3.2, 2.6, ZT-.05), 2.6); a0_crates((-1.9, 2.2, ZT-.02), 4, 2)
    group("Props"); [a0_pole((x*1.02-.1, y*1.02-.1, .2), (x, y, CAP["z"]+.15), .13) for x, y in ((-3.6, 1.35), (-2.65, .05), (-1.45, -1.65), (-.35, -3.05))]
    group("Lean-to"); a0_thatch(quad((-4.85, -.75, 2.75), (-2.15, -4.45, 2.6), (-.15, -3.35, 5.05), (-3.75, 1.25, 5.05)), 8, 5, 21, .15, .12); a0_pole((-4.75, -.75, 0), (-4.7, -.7, 2.9)); a0_pole((-2.2, -4.35, 0), (-2.15, -4.3, 2.75)); a0_pole((-3.55, -2.65, 0), (-3.5, -2.6, 2.75))
    group("Walls below"); a0_planks((.45, -2.75), (2.15, -2.85), 3.1, .28, 6); a0_cloth((2.2, -3.2, 3.6), (4.0, -2.7, 3.6), (4.15, -2.95, .5), (2.4, -3.6, .5), .05); a0_planks((3.75, -1.4), (3.75, 1.3), 2.9, .28, 7); a0_fire((-1.2, -3.9, .28)); a0_ladder((1.3, -4.75, .1), (1.5, -3.6, ZT+.2)); a0_fence((3.0, -4.6), (4.7, -4.6), 8)
@state("C", "al")
def C_al(L):
    zc = CAP["z"]; group("Lower walls"); al_arcade((.42, -2.80), (2.25, -2.80), .28, zc+.1, 1, .5, .72, .70, False); al_door((1.33, -3.02, .28), 1.25, 2.15); al_arcade((3.62, -1.65), (3.52, 1.35), .28, zc+.1, 2, .5)
    for a, b in (((2.4, 3.0), (1.3, 3.2)), ((-.9, 3.2), (-1.9, 2.9)), ((-3.15, 1.9), (-3.6, 1.35))): al_arcade(a, b, .28, zc+.1, 1, .5)
    group("New corner"); slab_corner(-1.2, zc+.02, "stone", -.10); slab_corner(zc+.02, ZT, "wall", .0, "new slab"); slab_corner(zc-.12, zc+.06, "trim", .10, "string course")
    for a, b, n in (((-4.0, 1.35), (-4.28, -1.55), 2), ((-4.25, -1.72), (-2.82, -3.38), 1), ((-2.68, -3.46), (.0, -3.81), 2)): al_arcade(a, b, 0, zc-.10, n, .30, .62, .76)
    group("Battlements"); R = [(.0, -3.68), (.95, -3.76), (3.52, -3.05), (4.20, -.3), (3.95, 2.45), (2.1, 3.85), (-1.0, 4.0), (-3.30, 3.35), (-3.78, 1.5), (-4.08, -1.55), (-2.66, -3.24)]
    for i in range(len(R)): al_merlons(R[i], R[(i+1) % len(R)], ZT, .10, .46, .42, .28, .95)
    c = (.45, .55); group("Temple storey"); al_peristyle(c, 3.45, 2.95, ZT+.14, 6.42, 5, 4, .13); al_roof(c, 2.35, 2.10, 1.10, .04, 6.38, 8.00); al_pediment((.45, .55-1.80, 6.56), 1.9, .80, 1.2); al_pediment((.45-2.05, .55, 6.56), 1.7, .74, 1.2, -90)
    tiers(c, [(2, 2.35, 2.05, 7.30, 8.45, 2, 1.88, 1.72, .75, .04, 9.80), (3, 1.65, 1.45, 9.10, 10.05, 2, 1.45, 1.35, .10, .10, 11.20)], L, .95)
    if L >= 2: group("L2 Corner turret"); al_turret((-2.95, -2.15), 1.55, ZT+.02, ZT+2.05, 1.12, 1.3)
    if L >= 3: group("L3 Rear turrets"); al_turret((-2.45, 2.70), 1.30, ZT+.10, ZT+2.0, .98, 1.2, "crystal"); al_turret((3.05, 1.95), 1.30, ZT+.10, ZT+2.0, .98, 1.2, "crystal"); group("L3 Gate porch"); al_roof((1.33, -3.95), 1.45, .82, .85, .02, 2.95, 3.75, up=.22); [column((1.33+s*1.05, -4.42, .25), 2.7, .13, "wall", 10) for s in (-1, 1)]; al_pediment((1.33, -4.62, 3.04), 1.3, .52, .6, disc=False)

@state("C", "ru")
def C_ru(L):
    zc = CAP["z"]; group("Lower arches"); ru_infill((1.33, -2.75, .28), 1.85, zc-.18, .84, .4, 0); ru_infill((3.5, -.05, .28), 2.7, zc-.18, .84, .4, 90); ru_curtain((3.75, -1.2), (3.75, 1.2), .3, zc-.05); ru_curtain((.45, -3.0), (2.2, -3.0), .3, zc-.05)
    group("New corner"); [column((x, y, .2), zc-.15, .16, "sand", 10) for x, y in ((-2.6, -3.15), (-3.98, -1.58), (-.45, -3.52), (-3.82, .55), (-3.4, -2.45), (-1.55, -3.4))]; slab_corner(zc, ZT-.30, "sand", -.02); slab_corner(ZT-.30, ZT-.14, "trim", .08)
    c = (.55, .75); group("Dome"); lathe([(2.42, 0), (2.42, .14), (2.20, .18), (2.14, .55), (2.30, .64)], 24, (*c, ZT-.02), "sand", name="drum"); ru_dome(c, 2.14, ZT+.58, .92, ribs=12)
    group("Silk"); A = ((-1.95, -.75, 6.75), (.0, -2.75, 6.75), (-1.45, -3.55, 6.15), (-3.95, -.95, 6.15)); ru_awning(*A, .30); [cyl(.055, z-ZT+.25, (x, y, ZT-.15), "wood", 8, name="pole") for x, y, z in A]
    ru_sail((3.9, -2.5, 4.3), (4.8, .2, 2.5), (4.0, 2.0, 4.3), .2); cyl(.055, 2.6, (4.8, .2, 0), "wood", 8, name="pole")
    if L >= 2: group("L2 Side minarets"); [ru_minaret((x, y), 0, z, .42) for x, y, z in ((-4.2, 4.2, 10.0), (4.2, -4.2, 9.5))]; group("L2 Kiosks"); [ru_kiosk(p, ZT, .62, 1.0) for p in ((3.05, -1.95), (-2.45, 2.55))]
    if L >= 3:
        group("L3 Rear minaret"); ru_minaret((4.2, 4.2), 0, 10.6, .42); group("L3 Balloon"); ru_balloon((.55, .75, 11.95), 1.36, .42)
        for x, y, z in ((-4.2, 4.2, 9.1), (4.2, 4.2, 9.8), (4.2, -4.2, 8.6)): rope((x, y, z), (.55 + (x-.55)*.07, .75 + (y-.75)*.07, 9.82), .3)

@state("C", "fe")
def C_fe(L):
    group("Furnace corner"); fe_furnace((-2.88, -2.40), 1.50, 3.7, 225, 0); fe_stack((-2.88, -2.40), 3.3, 5.0, .80, spikes=8); [strut(a, b, .26, "wood") for a, b in (((-4.6, .5, 0), (-3.5, 1.3, 4.0)), ((-.9, -4.6, 0), (-.05, -3.4, 4.0)), ((-4.5, 1.9, 0), (-3.7, 1.9, 4.0)))]
    group("Longhall"); fe_hall(at((1.05, .55, 0)), 5.6, 3.8, ZT-.05, 6.0, 7.75, over=.36, rise=.50, prow=.85)
    group("Lower forge"); fe_palisade((.45, -2.75), (2.2, -2.85), 2.7, .2, 3); fe_palisade((3.8, -1.4), (3.8, 1.3), 2.7, .2, 4); [box(2.0, .5, .30, (3.05, -2.95, z), "iron", .03, "iron strap", rz=12) for z in (1.2, 2.6)]
    group("Rim spikes"); R = [(3.75, -2.6), (4.2, -1.0), (4.15, .8), (3.9, 2.3), (.6, -3.75), (2.2, -3.4), (-3.75, 1.9), (-3.2, 3.2)]; [spike((x*.97, y*.97, CAP["z"]+.7), (x*.13, y*.13, .95), 1.45, .13, "wood") for x, y in R]
    if L >= 2: group("L2 Second stack"); fe_stack((-2.45, 2.35), ZT-.1, 5.0, .58); group("L2 Runestones"); fe_rune((4.25, -4.0, 0), 2.8, 1.05, 30); fe_pyre((-.15, -3.0, ZT), .85)
    if L >= 3: group("L3 Upper hall"); fe_hall(at((1.05, .75, 0)), 3.7, 2.0, 6.4, 8.25, 10.3, over=.32, rise=.5, prow=.9, door_=False, ov=.42); group("L3 Third stack"); fe_stack((3.10, 2.95), ZT-.1, 7.6, .62, spikes=8); group("L3 Horns"); fe_horns((2.05, -3.40, 4.6), 2.7, 2.3, .26, rz=12)

# ═══ D: Empty Throne ═══
ZS = 1.42
@state("D", "age0")
def D0(L):
    group("Lean-to"); a0_thatch(quad((-2.75, -1.25, 3.0), (2.55, -1.25, 2.85), (2.35, 2.9, 5.05), (-2.55, 2.9, 5.3)), 10, 6, 31, .17, .13, 4)
    for x, z in ((-2.6, 3.1), (-.9, 3.0), (.9, 2.95), (2.4, 2.9)): a0_pole((x, -1.15, ZS), (x+.05, -1.1, z+.3), .09)
    a0_planks((-2.55, 2.6), (-2.55, -.9), 2.3, ZS, 8); a0_planks((-2.4, -1.0), (-1.0, -1.0), 1.75, ZS, 9); a0_cloth((-.8, -1.12, 2.95), (.85, -1.12, 2.95), (.7, -1.2, 1.55), (-.7, -1.2, 1.55), .04)
    group("Arm cover"); a0_cloth((3.05, -3.2, 4.3), (4.55, -3.0, 3.95), (4.6, .6, 3.9), (3.1, .8, 4.4), .3); [a0_pole((x, y, 2.6), (x, y, z+.15)) for x, y, z in ((3.05, -3.2, 4.3), (4.55, -3.0, 3.95), (4.6, .6, 3.9), (3.1, .8, 4.4))]
    group("Lookout"); box(1.7, 1.4, .10, (0, 3.55, 7.72), "board", 0, "deck", rz=4); [a0_pole((x, y, 7.7), (x, y, 8.6)) for x, y in ((-.7, 3.0), (.7, 3.0), (.7, 4.1), (-.7, 4.1))]; tube([(-.7, 3.0, 8.45), (.7, 3.0, 8.45), (.7, 4.1, 8.5), (-.7, 4.1, 8.4), (-.7, 3.0, 8.45)], .04, "wood", 5, "rail"); a0_ladder((.35, 1.9, 5.1), (.2, 2.7, 7.8)); flag((.62, 3.3, 7.7), 1.9)
    group("Yard"); a0_fire((-.2, -3.9, .36)); a0_crates((1.5, -2.7, .8), 6); a0_fence((-4.6, -1.0), (-4.6, 1.5), 9)

@state("D", "al")
def D_al(L):
    group("Back wall"); box(6.7, 1.10, 7.05, (0, 3.95, 0), "wall", .02, "new masonry"); box(6.9, 1.30, .16, (0, 3.95, 4.55), "trim", .02, "string course"); al_battle((3.35, 3.95), (-3.35, 3.95), 7.0, 1.2, .28, .46); al_battle((-3.35, 3.55), (-1.25, 3.55), 7.0, .4, .28, .40); al_battle((1.25, 3.55), (3.35, 3.55), 7.0, .4, .28, .40)
    al_arcade((1.25, 3.28), (3.15, 3.28), 4.6, 7.0, 1, .30, .62, .84)
    group("Arms")
    for s in (-1, 1): a, b = (s*3.95, -1.75), (s*3.95, 2.95); al_battle(*((a, b) if s > 0 else (b, a)), 2.68, 1.15, .24, .44)
    group("Front wall")
    for s in (-1, 1): a, b = sorted((s*2.92, s*1.15)); al_arcade((a, -3.05), (b, -3.05), .3, 2.75, 1, .5); al_battle((a, -3.05), (b, -3.05), 2.72, .7, .22, .42)
    group("Gate"); al_arcade((-1.2, -3.17), (1.2, -3.17), .34, 3.35, 1, .7, .60, .80, False); al_door((0, -3.37, .34), 1.25, 2.1); al_roof((0, -3.17), 1.75, .95, 1.05, .02, 3.32, 4.30, up=.28); al_pediment((0, -3.90, 3.42), 1.5, .65, .8)
    c = (0, .80); group("Temple storey"); al_peristyle(c, 4.35, 3.0, ZS, 3.62, 5, 4, .15); al_roof(c, 3.0, 2.30, 1.70, 1.10, 3.58, 4.75); al_pediment((0, .80-1.95, 3.78), 2.3, .92, 1.2)
    tiers(c, [(1, 3.05, 2.15, 4.55, 5.75, 3, 2.25, 1.80, 1.05, .04, 7.30), (2, 2.30, 1.75, 6.55, 7.80, 2, 1.85, 1.55, .75, .04, 9.25), (3, 1.65, 1.40, 8.55, 9.55, 2, 1.42, 1.30, .10, .10, 10.80)], L)
    if L >= 2: group("L2 Arm turrets"); [al_turret((s*3.80, -.95), 1.50, 2.70, 4.75, .96, 1.2) for s in (-1, 1)]
    if L >= 3: group("L3 Back towers"); [box(1.45, 1.45, 3.6, (s*3.72, 3.72, 2.7), "wall", .02, "tower shaft") for s in (-1, 1)]; [al_turret((s*3.72, 3.72), 1.60, 6.2, 8.45, 1.04, 1.4, "crystal") for s in (-1, 1)]

@state("D", "ru")
def D_ru(L):
    c = (0, .45); group("Dome hall"); ru_arcade(c, 2.32, ZS, 2.75, 8); lathe([(2.16, 0), (2.10, .55), (2.24, .64)], 24, (*c, ZS+2.85), "sand", name="drum"); ru_dome(c, 2.12, ZS+3.44, .92, ribs=12)
    group("Back"); ru_kiosk((-2.18, 3.62), 6.05, .74, 1.2); ru_kiosk((2.18, 3.62), 4.30, .74, 1.2)
    group("Arms")
    for s in (-1, 1):
        for y in (-1.55, .55, 2.7): [column((x, y, 2.62), 1.52, .10, "sand", 10) for x in (s*3.2, s*4.42)]
        ru_awning((s*3.05, -1.75, 4.45), (s*4.62, -1.75, 4.25), (s*4.62, .55, 4.25), (s*3.05, .55, 4.45), .20); ru_awning((s*3.05, .65, 4.45), (s*4.62, .65, 4.25), (s*4.62, 2.95, 4.25), (s*3.05, 2.95, 4.45), .20)
    group("Front arch"); ru_arch((0, -3.30, .34), 1.95, 3.35, 3.2, 4.25, .6); [ru_minaret((s*1.62, -3.30), .3, 5.2, .17, False) for s in (-1, 1)]
    if L >= 2: group("L2 Rear minarets"); [ru_minaret((s*4.15, 4.15), 0, 9.9, .42) for s in (-1, 1)]
    if L >= 3:
        group("L3 Front minarets"); [ru_minaret((s*4.35, -4.35), .3, 7.6, .34) for s in (-1, 1)]; group("L3 Balloon"); ru_balloon((0, .6, 11.95), 1.36, .42)
        for x, y, z in ((-4.15, 4.15, 9.5), (4.15, 4.15, 9.5), (-4.35, -4.35, 7.5), (4.35, -4.35, 7.5)): rope((x, y, z), (x*.07, .6+(y-.6)*.07, 9.82), .3)

@state("D", "fe")
def D_fe(L):
    group("Longhall"); fe_hall(at((0, .45, 0)), 5.2, 4.3, ZS, 3.0, 6.55, over=.42, rise=.6, prow=1.0, back=False)
    group("Bound back"); [box(6.7, 1.9, .30, (0, 3.62, z), "iron", .03, "iron strap") for z in (2.3, 3.8)]; [spike((x, 3.6, z), (x*.10, .10, 1), 1.7, .15) for x, z in ((-2.8, 5.9), (-1.7, 5.9), (1.7, 4.1), (2.7, 3.8))]
    group("Arms")
    for s in (-1, 1): fe_palisade((s*4.35, -1.7), (s*4.35, 2.8), 1.55, 2.5, 20+s, .14); [strut((s*4.86, y, .1), (s*4.4, y+.1, 2.9), .22) for y in (-.9, .6, 2.1)]
    group("Gate"); [box(.42, .42, 3.9, (s*1.35, -3.35, .3), "wood", .04, "gate post") for s in (-1, 1)]; box(3.9, .46, .42, (0, -3.35, 3.75), "wood", .04, "gate beam"); fe_palisade((-2.75, -3.35), (-1.6, -3.35), 2.3, .3, 31); fe_palisade((1.6, -3.35), (2.75, -3.35), 2.3, .3, 32); fe_horns((0, -3.35, 3.95), 2.5, 1.7, .20)
    if L >= 2: group("L2 Stack"); fe_stack((-4.02, 4.02), 0, 9.6, .60); group("L2 Arm fires"); [fe_pyre((s*3.78, -2.62, 3.08), .95) for s in (-1, 1)]; fe_rune((4.2, -4.4, 0), 2.6, 1.0, 25)
    if L >= 3: group("L3 Great stack"); fe_stack((3.98, 3.98), 0, 12.3, .66, spikes=8); group("L3 Upper hall"); fe_hall(at((0, .55, 0)), 3.6, 2.2, 5.0, 6.95, 9.2, over=.32, rise=.5, prow=.95, door_=False, ov=.42, back=False); group("L3 Horned back"); fe_horns((0, 3.62, 7.55), 1.7, 2.6, .27)
