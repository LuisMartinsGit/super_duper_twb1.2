"""What the breaking, the fires and the building work need to know about each Age 0 building. One building per process: B0=house."""
import os, sys, math
sys.path.insert(0, "<work>/age0")
B = os.environ.get("B0", "house"); os.environ["B0"] = B
import cfg0
c = dict(cfg0.C[B]); HX, HY = c["h"]; H = max(HX, HY); K = H/5.0; AREA = HX*HY/25.0; SMALL = H < 3; FID = "ag" + B + "1"; D1, D2, FIRES, NC = c["d1"], c["d2"], c["fires"], c["n"]
START = (-HX*.72, -HY*.80); SK = K**.5
# heap of fine rubble in the middle: half widths, height
MOUND = dict(house=(1.25, 1.25, .34), lookout=(.95, .95, .26), barracks=(2.5, 2.1, .50), temple=(1.6, 1.5, .24), vault=(1.7, 1.7, .55), palsection=(1.1, .32, .16), palhub=(1.2, 1.2, .40), palgate=(3.3, .70, .24))[B]
LEN, N3 = (96, 112, 104), {1: 60, 2: 72, 3: 76}
SECONDS = dict(house=6.5, lookout=6.5, barracks=9., temple=9., vault=9.5, palsection=4., palhub=6., palgate=7.5)[B]
FLAT = ("Underground base", "Yard ground", "Bank", "Path", "Ring stone", "Altar", "Earth on the roof")
def stays(g, nm, b):
    """Stones that stand or lie so firmly that nothing brings them down, and the ground itself."""
    if g == "Earth on the roof": return nm == "earth mound" and False
    if g in ("Underground base", "Yard ground", "Bank", "Path", "Ring stone", "Sparring ring") and nm not in ("spear shaft", "stone point", "lashing", "round shield", "shield rim", "shield boss"): return True
    x, y, z = [(b[i]+b[i+3])/2 for i in range(3)]
    if g in ("Old stones", "Old stones: footing"): return nm == "foot stone"
    if g == "Old stones: doorway": return nm in ("door stone", "door step")
    if g == "Old stones: great stone" or g == "Great mark" and False: return True
    if g == "Old stones: circle": return nm == "standing stone" and not (x*.8 - y*.6 > 1.9 or -x*.9 - y*.44 > 2.3)
    if g == "Altar": return nm in ("altar stone",)
    if g == "Old stones: chamber": return b[5] < 2.25 or nm == "corner stone" and x > 0
    if g == "Old stones: portal": return nm == "portal stone"
    if g == "Spring": return nm == "basin stone"
    if g == "Gate frame": return nm == "threshold stone"
    return False
BASKET = ("basket leg", "basket bar", "basket hoop", "basket coals", "iron spike", "fire pan", "pan rim")
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if nm in BASKET: return f"basket {round(c.x/1.2)} {round(c.y/1.2)} {int(c.z > 2)}"
    if g == "Vault door": return "vault door"
    if g == "Crank" and nm != "crank frame": return "crank"
    if g == "Scale": return "scale"
    if g == "Treasure" and nm.startswith("chest"): return f"chest {round(c.x)}"
    if g == "War drum": return "drum"
    if g == "Straw men": return f"straw man {round(c.x)} {round(c.y)}"
    if g in ("Door left", "Door right"): return g.lower()
    if nm in ("round shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.y*2)} {round(c.z)}"
    if g == "Cooking fire" and nm in ("cooking pot", "stew", "chain link"): return "pot"
    if nm in ("basket", "basket rim", "sheaf", "sheaf tie", "ears"): return f"wicker {round(c.x*1.5)} {round(c.y*1.5)}"
    if nm in ("sack", "sack tie"): return f"sack {round(c.x*2)} {round(c.y*2)}"
    if nm in ("clay pot", "pot lid"): return f"jar {round(c.x*2.5)} {round(c.y*2.5)}"
    return None
YARD = ("Yard fence", "Yard gate", "Straw men", "Sparring ring", "Weapon rack", "War drum", "Flint bench", "Yard fire", "War standard", "Firewood", "Cooking fire", "Yard things", "Foot", "Ladder", "Banners", "Scale", "Treasure", "Crank", "Sick beds", "Stone chimes", "Spring", "Offerings", "Altar", "Prayer ropes")
def region(c, g): return "yard" if g in YARD else "left" if g.startswith("Left") else "right" if g.startswith("Right") else "roof" if g.startswith(("Thatch", "Roof", "Smoke", "Porch", "Guard")) else "body"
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
BIT = max(.62, K**.42)                                                                       # small buildings shed smaller pieces
SM = max(.50, K**.55)                                                                        # and make less smoke
SPOTS = dict(house=("dry", 900, 560), lookout=("forest", 800, 600), barracks=("savannah", 735, 690), temple=("dry", 860, 560), vault=("winter", 960, 560), palsection=("volcano", 1010, 700), palhub=("volcano", 1010, 700), palgate=("volcano", 1010, 770))
