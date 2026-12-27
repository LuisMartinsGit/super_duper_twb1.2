"""What the breaking, the fires and the building work need to know about the smaller buildings of Runai. The names mean what they mean in set/cfg9.py; the old stones fall and stay as they do in the Age 0 building."""
import math, os
B = os.environ.get("B0", "templeru"); L = int(os.environ.get("L0", "1"))
C = dict(templeru1=dict(h=(4, 4), n=130, d1=((3.0, 1.47, 5.5, 1.15), (-2.1, 2.9, 4.1, .85)), d2=((2.7, 1.9, 4.2, 1.75), (-2.3, 2.5, 3.8, 1.50)),
    fires=(((2.5, 1.9, 1.0, 1), (-2.2, 2.5, .75, 0)), ((2.4, 1.9, 1.35, 1), (-2.2, 2.3, 1.10, 1), (.5, 2.4, .80, 0)), ((1.9, 2.1, .85, 1), (-1.9, 2.0, .75, 1), (-.8, -1.2, .46, 0)))))
MOUND = (1.7, 1.6, .30); HEAP = "mor"; SECONDS = 13.
NAMED = {1: ("ropes m1", "ropes sand B", "head B", "head stone B"), 2: ("ropes", "great awning", "pavilion", "head stone A", "head A", "flying dome", "great crystal")}               # the east tower loses its head and its rope; then the light fails, and all that floated comes down, the dome on the altar
DROP = {"pavilion": ((-.4, .5, 0), (.35, .25, .1)), "head A": ((-.5, .1, 0), (.1, -.5, .1)), "head B": ((.6, .1, 0), (.1, .6, .1)), "flying dome": ((-.5, -.9, 0), (.45, -.3, .1)), "great crystal": ((.1, .1, 0), (.2, .2, 0))}
FREE = (249, 291, 178, 2)                                           # the four stones of the circle that stand free
def _angle(c, m=(0, .10)): return math.degrees(math.atan2(c.y-m[1], c.x-m[0])) % 360
def _free(c): a = _angle(c); return min(FREE, key=lambda f: abs((a-f+180) % 360 - 180))
def stays(g, nm, b):
    x, y = (b[0]+b[3])/2, (b[1]+b[4])/2
    if g in ("Underground base", "Path", "Ring stone", "Court", "Spring") or nm in ("arcade floor", "tower foot", "basin stone", "path stone", "spring water"): return True
    if g in ("Old stones: great stone", "Great mark"): return True
    if g == "Old stones: circle": return nm == "standing stone" and not (x*.8 - y*.6 > 1.9 or -x*.9 - y*.44 > 2.3)
    return nm in ("altar stone", "ring stone")
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if g == "Great awnings": return f"ropes awning {0 if c.x < 0 else 1}" if nm in ("awning rope", "awning ring") else f"great awning {0 if c.x < 0 else 1}"
    if g == "Pavilion": return "pavilion"
    if g.startswith("Head ") and g != "Head sand": return "head " + g[-1]
    if nm in ("mooring rope", "mooring ring"): a = _angle(c); return f"ropes m{0 if 120 < a < 200 else 1 if a < 60 or a > 330 else 4 if a < 120 else 2 if a < 270 else 3}"
    if g == "Head sand": return f"ropes sand {'A' if c.x < 0 else 'B'}"                                # sand and light go out with what they held up
    if nm == "burning heart" or g in ("Pavilion sand", "Rising sand"): return "ropes light"
    if nm in ("cup light", "cap light"): return "magic"
    if g in ("Flying dome", "Dome drapes"): return "flying dome"
    if g == "Sun crystal": return "great crystal " + nm.split()[-1]                                 # it breaks in three
    if g == "Altar light": return "crystal cup"
    if nm in ("great finial",): return "finial"
    if g == "Stone caps" and c.y < 3 or nm == "standing stone": return f"pillar {_free(c)}"
    if g.startswith("Tower") and nm == "sun-stone": return "head stone " + g[-1]
    if nm.startswith("palm") or nm in ("frond rib", "dates"): return "palm"
    if g == "Rest" and nm in ("glazed pot", "bush leaf"): return "pot"
    if nm in ("jar", "jar band"): return f"jar {round(c.x*2)} {round(c.y*2)}"
def region(c, g):
    lr = "l" if c.x < 0 else "r"; return f"tower {lr}" if g.startswith("Tower") else f"wing {lr}" if g in ("Arcade", "Terrace", "Terrace silk", "Awnings", "Hangings", "Banners") and c.y > 0 else "body"
UNITS = ()
