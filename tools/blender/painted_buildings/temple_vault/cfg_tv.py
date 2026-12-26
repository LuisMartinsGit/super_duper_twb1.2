"""What the breaking, the fires and the building work need to know about Alanthor's Temple and Vault. The names mean what they mean in set/cfg9.py; the old stones fall and stay as they do in the Age 0 building."""
import math, os
B = os.environ.get("B0", "templeal"); L = int(os.environ.get("L0", "1")); TEMPLE = B == "templeal"
C = dict(templeal=dict(h=(4, 4), n=130, d1=((-2.80, 1.65, 6.7, 1.10), (1.15, 3.05, 6.8, .80), (2.95, 1.35, 4.9, .70)), d2=((-2.55, 1.95, 6.0, 2.10), (2.55, 1.75, 6.5, 1.30)),
    fires=(((-2.6, 1.7, 1.0, 1), (1.3, 3.0, .78, 0)), ((-2.4, 1.9, 1.35, 1), (2.5, 1.8, 1.15, 1), (1.0, 3.1, .90, 0)), ((-2.0, 2.1, .85, 1), (1.9, 2.0, .78, 1), (-.8, -1.1, .46, 0)))))
_top = {1: ((-1.7, -.4, 7.1, .95),), 2: ((-1.7, -.4, 7.1, .80),), 3: ()}
for l in (1, 2, 3): C[f"vaultal{l}"] = dict(h=(4, 4), n=(140, 150, 160)[l-1], d1=((-3.1, -2.9, 6.3, 1.25), (-3.0, 3.1, 5.7, .95), (3.75, -3.7, 6.7, .55)), d2=((-2.7, -2.7, 6.0, 2.10), (-3.1, -3.3, 3.7, 1.45), (-2.9, 1.6, 5.8, 1.55), (1.8, 2.9, 6.0, 1.10), *_top[l]),
    fires=(((-3.0, -2.6, 1.05, 1), (-2.8, 1.8, .80, 0)), ((-2.7, -2.4, 1.35, 1), (-2.6, 1.6, 1.20, 1), (1.8, 2.7, .95, 0), (2.8, -3.0, .70, 0)), ((-1.2, -.2, .90, 1), (1.6, 1.6, .80, 1), (-2.6, -2.9, .60, 0), (2.7, -2.6, .46, 0))))
MOUND = (1.6, 1.5, .24) if TEMPLE else (1.9, 1.8, .85); HEAP = "moa"; SECONDS = 13. if TEMPLE else (13., 15., 17.)[L-1]
NAMED = {2: ("sun outer ring", "lintel", "magic lintel", "pinion", "chain 178")} if TEMPLE else {1: ("drive l", "lid wheel 1"), 2: ("piston 3", "piston 4", "veilstone 2", "veilstone 3", "drive l", "lid wheel 1"), 3: ("piston 3", "piston 4", "lock 2", "drive l", "lid wheel 1")}[L]; NAMED = NAMED if isinstance(NAMED, dict) else {2: NAMED} if NAMED else {}
DROP = {"lintel": ((0, .15, 0), (0, 0, .1)), "sun outer ring": ((-.2, -.2, 0), (.2, .1, 0)), "lid wheel": ((0, 0, 0), (.3, .2, 0)), "lid": ((-.1, -.2, 0), (.08, .05, 0)), "great crystal": ((.1, .1, 0), (.2, .2, 0)), "sun wheel": ((0, -.4, 0), (.6, 0, 0)), "lock": ((0, -.2, 0), (.2, 0, 0)), "vault door": ((0, -.25, 0), (.5, 0, 0))}
FREE = (249, 291, 178, 2)                                           # the four stones of the circle that stand free
def _angle(c, m=(0, .10)): return math.degrees(math.atan2(c.y-m[1], c.x-m[0])) % 360
def _free(c): a = _angle(c); return min(FREE, key=lambda f: abs((a-f+180) % 360 - 180))
def stays(g, nm, b):
    x, y, z = [(b[i]+b[i+3])/2 for i in range(3)]
    if g in ("Underground base", "Path", "Ring stone", "Court", "Spring") or nm in ("hall floor", "coffer plinth"): return True
    if g in ("Old stones: great stone", "Great mark"): return True
    if g == "Old stones: circle": return nm == "standing stone" and not (x*.8 - y*.6 > 1.9 or -x*.9 - y*.44 > 2.3)
    if g == "Altar": return nm == "altar stone"
    if g == "Old stones: chamber": return b[5] < 2.25 or nm == "corner stone" and x > 0
    if g == "Old stones: portal": return nm in ("portal stone", "groove stone")
    return False
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if nm in ("beam of light", "altar light"): return "magic beam"
    if nm == "lifting light": return "magic lintel"
    if nm == "light seam": return "magic seam"
    if g in ("Sun crystal", "L3 Great veilstone"): return "great crystal " + nm.split()[-1]                 # it breaks in three
    if g in ("Collar", "Sun outer ring", "Sun inner ring"): return f"{g.lower()} {int(((_angle(c) - dict(Collar=0).get(g, 40 if 'outer' in g else 65)) % 360)//90)}"             # rings break in quarters
    if g in ("L3 Lock 1", "L3 Lock 2"): return f"{g[3:].lower()} {int(_angle(c, (0, 1.10))//90)}"
    if g in ("Sun wheel", "Vault door", "Door works", "Lid wheel 1", "Lid wheel 2"): return g.lower()
    if g == "Ring pinion": return "pinion"
    if g == "Mast" and TEMPLE: return "mast"
    if g in ("Lid", "Mast"): return "lid"
    if g == "Floating lintel": return "lintel"
    if g == "Altar light": return "lens stand"
    if g == "Hall lamps": return f"lamp {round(_angle(c))}"
    if g == "Stone caps" or nm == "standing stone": return f"pillar {_free(c)}"
    if g == "Chains": r = math.hypot(c.x, c.y-.10); return f"chain {_free(c) if c.y < 1 else 90} {min(2, int((r-.9)/.75))}"
    if nm in ("wheel fork", "fork shoe"): return "fork"
    if g == "Lock dial" or nm in ("dial ring", "gate seal", "dial plate"): return "dial"
    if g == "Horns": return f"horn {'l' if c.x < -1 else 'r' if c.x > 1 else 'm'}"
    if g == "L2 Pistons": return f"piston {round((_angle(c, (0, 1.10))-15)/60) % 6}" + (f" {int((c.z-7.62)/1.45)}" if L == 3 else "")
    if g == "Drive shafts": return f"drive {'l' if c.x < 0 else 'r'} {int(max(0, c.z-6.6)/1.6)}"
    if g == "L2 Veilstones": return "veilstone m" if math.hypot(c.x, c.y-1.10) < .42 else f"veilstone {round((_angle(c, (0, 1.10))-20)/72) % 5}"
    if g == "L2 Well" and nm == "tank glass": return "magic well"
    return None
def region(c, g):
    lr = "l" if c.x < 0 else "r"
    if TEMPLE: return "court" if g in ("Altar", "Court") else f"wing {lr}" if g in ("Hall", "Columns", "Lower roof", "Gallery", "Upper roof", "Hall ends", "Hall banners") else "great" if g == "Stone yoke" else "body"
    if g == "Coffers": return f"coffers {lr}"
    if g in ("Portico", "Aether mains"): return "portico"
    if g in ("Main roof", "Drive shafts"): return "roof"
    if g == "Strongroom" or g.startswith("L"): return "drum"
    if g.startswith("Old stones"): return "chamber"
    return "house " + ("b" if c.y > 3.2 else lr)
