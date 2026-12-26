"""What the breaking, the fires and the building work need to know about each economic building (the part that set/cfg9.py plays for Age 0). One building per process: B0=guild3."""
import os, math
B = os.environ["B0"]; KIND = B.rstrip("123"); L = int(B[-1]) if B[-1] in "123" else 1; FID = "ag" + B.rstrip("123") + str(L)
HUB = (3.10, 3.74, 4.20)[L-1]; top_ = (0, 1, 2)[L-1]
# h: half its plot. d1, d2: what gives way first and when it is nearly gone (balls). fires: (x, y, size, smoke) damaged, critical, rubble. n: into how many parts it falls. mound: the heap in the middle
C = dict(
    guild=dict(h=(2, 2), n=(112, 120, 124)[L-1], s=(7., 8., 9.)[L-1], mound=(1.40, 1.40, .32),
        d1=((.15, .15, 3.75, .78), (-1.55, 1.70, 2.15, .62)) + (((.45, .45, 4.75, .62),) if L > 1 else ()),
        d2=((.60, .50, 3.95, 1.22), (-1.25, 1.70, 1.90, 1.10), (1.70, -1.40, 2.20, .75)) + (((.80, .75, 5.0, 1.05),) if L > 1 else ()) + (((.88, .88, 5.6, 1.10),) if L > 2 else ()),
        fires=(((.35, .25, .74, 1), (-1.35, 1.62, .52, 0)), ((.60, .50, .98, 1), (-1.20, 1.60, .82, 1), (1.62, -.95, .60, 0)), ((.75, .70, .64, 1), (-.95, 1.25, .44, 0), (1.30, -.60, .36, 0)))),
    mine=dict(h=(2, 2), n=(96, 106, 110)[L-1], s=(7., 8., 9.)[L-1], mound=(1.55, 1.55, .42),
        d1=((-.72, -.62, 4.25, .82), (-1.72, .30, 3.70, .60)), d2=((-.20, -.20, 4.55, 1.30), (-1.60, .40, 3.30, 1.00), (1.50, -1.45, 3.05, .75)) + (((0, 0, 5.5, 1.0),) if L > 2 else ()),
        fires=(((-.60, -.45, .72, 1), (-1.45, .55, .50, 0)), ((-.30, -.30, .96, 1), (-1.45, .60, .80, 1), (1.25, -1.45, .58, 0)), ((.10, -.20, .62, 1), (-1.10, .60, .42, 0), (1.00, -.90, .36, 0)))),
    veilmine=dict(h=(2, 2), n=(110, 122, 126)[L-1], s=(7., 8., 9.)[L-1], mound=(1.30, 1.30, .22),
        d1=((-1.35, 1.10, 4.45, .80), (1.45, -1.45, 4.35, .55)) + (((-1.15, 1.15, 5.60, .62),) if L > 1 else ()), d2=((-1.20, 1.20, 4.10, 1.15), (1.50, -1.50, 3.60, 1.00), (.55, -.55, 4.60, .95), (1.70, 1.70, 3.60, .70)) + (((-1.20, 1.20, 5.50, 1.05),) if L > 1 else ()) + (((0, 0, 4.7, 1.0),) if L > 2 else ()),
        fires=(((-1.30, 1.15, .72, 1), (1.40, -1.40, .46, 0)), ((-1.15, 1.15, .98, 1), (1.40, -1.40, .72, 1), (-1.55, -1.30, .50, 0)), ((-1.25, 1.15, .64, 1), (1.35, -1.20, .44, 0), (-1.35, -1.10, .36, 0)))),
    farm=dict(h=(2, 2), n=(108, 118, 122)[L-1], s=(7., 8., 9.)[L-1], mound=(1.35, 1.35, .84),
        d1=((.02, -.05, HUB+.55, .80), (-1.35, -1.05, HUB-.15, .80)), d2=((.30, .25, HUB+.55, 1.30), (-.80, -.80, HUB, 1.45), (1.48, -1.48, 2.3, .8)),
        fires=(((.15, .05, .76, 1), (-1.35, 1.35, .46, 0)), ((.35, .30, 1.0, 1), (-1.35, 1.35, .70, 1), (1.35, -1.35, .58, 0)), ((.45, .40, .66, 1), (-1.20, 1.30, .46, 0), (1.30, -1.20, .36, 0)))),
    market=dict(h=(3, 3), n=170, s=10., mound=(2.30, 1.90, .60),
        d1=((-1.95, -1.20, 1.95, .95), (1.65, .85, 3.35, .95)), d2=((-1.85, -1.15, 1.55, 1.50), (1.35, 1.20, 3.55, 1.60), (.10, 1.55, 5.30, 1.25), (1.95, -1.20, 1.85, 1.15), (-2.3, 1.2, 3.0, .9)),
        fires=(((-1.90, -1.20, .82, 1), (1.55, 1.05, .98, 1)), ((-1.80, -1.20, 1.05, 1), (1.40, 1.30, 1.32, 1), (-1.55, 1.45, 1.05, 0), (1.90, -1.25, .72, 0)), ((-.95, 1.60, .84, 1), (1.30, 1.20, .78, 1), (-1.75, -1.30, .52, 0), (1.70, -1.55, .42, 0)))))
c = C[KIND]; HX, HY = c["h"]; H = max(HX, HY); K = H/5.0; AREA = HX*HY/25.0; SMALL = H < 3; D1, D2, FIRES, NC = c["d1"], c["d2"], c["fires"], c["n"]
START = (-HX*.72, -HY*.80); SK = K**.5; MOUND = c["mound"]; SECONDS = c["s"]
LEN, N3 = (96, 112, 104), {1: 60, 2: 72, 3: 76}
LIKE, NAMED, DROP, HEAP = "al", {}, {}, "moo"               # whose dust and splinters they leave; the heap in the middle is trodden earth
raw = lambda nm: nm.rsplit("#", 1)[0]; num = lambda nm: int(nm.rsplit("#", 1)[1]) if "#" in nm else -1; grp = lambda g: g.split("@")[0]
CLOTH = ("pflag", "pcloth", "psail", "sail", "awn", "pawn")
def stays(g, nm, b):
    """What nothing brings down: the ground, low masonry, the beds."""
    g, nm = grp(g), raw(nm); zt = b[5]
    if g in ("Underground base", "Garden kerb", "Machine bed", "Shaft mouth", "Main foot", "Terrace", "Basin", "Terrace corn", "Court"): return True
    if nm in ("corner stone", "stone line", "post foot"): return zt < .62
    if g == "Sluices": return zt < .72 and nm in ("sluice water", "sluice fall", "sluice cheek")
    if nm in ("wall block", "round wall block", "arcade wall", "pier block", "mill core"): return zt < (.86 if g == "Mill foot" else .42)
    if nm in ("hall floor", "hall plinth", "stall foot"): return True
    return False
def side(c): return ("n" if c.x < 0 else "p") + ("n" if c.y < 0 else "p")
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    i = num(nm); mv = g.split("@")[1] if "@" in g else None; g, nm = grp(g), raw(nm)
    if nm == "banner" or nm == "mill sail": return f"cloth {i}"
    if nm.startswith("awning") and nm not in ("awning post", "awning bar"): return "awning " + ("l" if c.x < 0 else "r")
    if g in ("Flag", "Flags"): return "pole " + side(c)
    if nm in ("water drop", "light drop"): return f"ropes {round(c.x*1.4)} {round(c.y*1.4)}"          # it simply stops
    if g == "Guild shield": return "shield"
    if g == "Survey glass": return "telescope" if mv else "telescope stand"
    if g == "Garden lantern": return "lantern"
    if g == "Sprinklers": return f"sprinkler {round(c.x*1.4)} {round(c.y*1.4)}"
    if g == "Mirrors": return f"petal {round((math.degrees(math.atan2(c.y-.88, c.x-.88))+345) % 360/60)}"
    if g in ("Aether sun", "Sun rings", "Sun mast"): return "sun"
    if g == "Guild clockwork": return "gable gear"
    if g == "Water mains": return "main back" if c.y > c.x else "main right"
    if g == "Drill": return "drill"
    if g == "Bull gear": return "bull gear" if mv else None
    if g == "Great ring" and nm in ("saw carriage", "carriage hoop", "saw arm", "saw blade", "saw hub", "saw line"): return f"saw {round(((math.degrees(math.atan2(c.y, c.x))+340) % 360)/(180 if L == 1 else 120))}"
    if nm in ("pinion", "pinion post") and KIND == "veilmine": return "ring pinion"
    if g == "Claw": return "claw"
    if g in ("Crown crystal", "Crown ring"): return "crown crystal" if g == "Crown crystal" or nm == "crown claw" else None
    if g == "Cut veilstone": return "cut veilstone"
    if g == "Near lamp": return "near lamp"
    if g == "Aether jars": return f"aether jar {round(c.x*4)} {round(c.y*4)}"
    if g == "Hoist" and mv: return "hoist wheel"
    if g == "Hoist bucket": return "bucket"
    if g == "Burning lenses": return "lens " + side(c)
    if g == "Crown" and nm in ("core crystal", "crown stone", "engine coil"): return "crown crystal"
    if g in ("Sun lens", "Sun rays"): return "sun lens"
    if g == "Mill gears": return f"mill gear {mv}"
    if g == "Water screw" and mv: return "water screw"
    if g == "Mill shaft" or nm == "sail hub": return "sail hub"
    if nm == "wind jar" or nm == "spar tip": return None
    if g == "Header tank" and nm in ("tank glass", "tank hoop", "tile roof", "hip rib", "roof plate", "toothed rim", "finial"): return "tank"
    if g == "Price clocks": return "clock " + ("l" if c.x < 0 else "r")
    if g == "Pan of supplies": return "pan l"
    if g == "Pan of iron": return "pan r"
    if g == "Veilstone": return "veilstone"
    if g == "Money chamber" and nm not in ("wall block",): return "money door"
    if g in ("Hall lanterns", "Door lantern"): return f"lamp {round(c.x)}"
    if nm in ("clay jar", "jar band", "jar lid"): return f"jar {round(c.x*3)} {round(c.y*3)}"
    if nm in ("sack", "sack tie"): return f"sack {round(c.x*3)} {round(c.y*3)}"
    if nm in ("sheaf", "sheaf tie", "ear", "ears", "corn ear"): return f"sheaf {round(c.x*2.4)} {round(c.y*2.4)}"
    return None
def region(c, g):
    """Which part of the building a piece belongs to, so that no chunk ties a wall to what stands behind it."""
    g = grp(g)
    if KIND == "guild":
        if g.startswith("Back garden"): return "wall back"
        if g.startswith("Right garden"): return "wall right"
        if g in ("Water pipes", "End columns", "Water lenses"): return "wall back" if c.y > c.x else "wall right"
        if g == "Water main": return "main"
        if g in ("House columns", "House beams"): return "legs"
        if g in ("Glass house", "Gable roof", "Roof tip", "Sun seat"): return "upper"
        if g == "Room roof": return "roof"
        return "house"
    if KIND == "mine":
        if g == "Rig columns": return "column " + side(c)
        if g == "Rig beams": return "beam " + ("x" if abs(c.y) > abs(c.x) else "y") + ("n" if (c.y if abs(c.y) > abs(c.x) else c.x) < 0 else "p")
        if g in ("Drill engine", "Spider beams", "Bull gear"): return "engine"
        if g in ("Engine roof", "Roof lantern", "Crown"): return "roof"
        return "decks " + side(c)
    if KIND == "veilmine":
        if g in ("Ring columns", "Column heads"): return "column " + side(c)
        if g in ("Ring bed", "Great ring"): return ("bed " if g == "Ring bed" else "ring ") + side(c)
        if g == "House posts": return "post " + ("l" if c.y < c.x + 2.5 and c.x < -1.5 else "b")
        if g in ("House roof", "Skirt roof"): return "roof"
        if g in ("Drive engine", "Engine roof"): return "upper"
        if g in ("Hook", "Engine main", "Crown ring"): return "arm"
        if g == "Corner decks": return "deck " + side(c)
        return "house"
    if KIND == "farm":
        if g in ("Mill cap", "Shaft hood", "Cap top", "Skirt roof"): return "cap" if g != "Skirt roof" else "skirt"
        if g == "Sails": return "sails"
        if g in ("Mill posts",): return "posts"
        if g in ("Water screw", "Header tank", "Sluices", "Harvest"): return "yard " + side(c)
        return "mill"
    if g == "Stall left": return "stall l"
    if g == "Stall right": return "stall r"
    if g.startswith("Goods") or g in ("Court piers",): return "goods " + side(c)
    if g in ("Hall roof", "Eaves"): return "roof f" if c.y < 1.55 else "roof b"
    if g in ("Balance tower", "Balance beam"): return "balance"
    return "hall l" if c.x < -.9 else "hall r" if c.x > .9 else "hall m"
def place_of(c): return "all"
def dist0(c): return ((c[0]-START[0])**2 + (c[1]-START[1])**2)**.5
def firetime(q, x, y, i): return 8 + dist0((x, y))/SK*1.6 + 5*i if q < 3 else 44 + 5*i
def outside(x, y, m=1.0): return max(abs(x)-HX, abs(y)-HY) > m*(.55 + .8*K)
def spot(R):
    """Where a loose piece may come to lie when all has fallen: mostly inside, some along the foot."""
    u = R.random()
    if u < .56: return R.uniform(-HX*.62, HX*.62), R.uniform(-HY*.62, HY*.62)
    if u < .70: return R.uniform(-HX*.98, HX*.98), R.uniform(-HY*.98, HY*.98)
    g = .02 + abs(R.gauss(0, .30 + .18*K)); p = HX/(HX+HY)
    if R.random() < p: return R.uniform(-HX*1.04, HX*1.04), R.choice((-1, 1))*(HY + g)
    return R.choice((-1, 1))*(HX + g), R.uniform(-HY*1.04, HY*1.04)
_n = max(.10, AREA)**.62; NB = (max(5, round(26*_n*1.4)), max(12, round(66*_n*1.4)), max(26, round(170*_n*1.25)))
BIT, SM = max(.62, K**.42), max(.50, K**.55); SPOTS = {B: ("dry", 900, 560)}
def __getattr__(k):
    """What the tools ask of other buildings only: nothing of it here."""
    if k.startswith("__"): raise AttributeError(k)
    return {}
