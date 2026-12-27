"""What the breaking, the fires and the building work need to know about the Hall of Arrows. The names mean what they mean in set/cfg9.py; TIMES is when each part of it goes up (plan_fh.py)."""
import os, math
L = int(os.environ.get("L0", "1")); HX, FY = -1.0, -1.42; HZ = (2.92, 4.25, 4.35)[L-1]
_roof = {1: 4.2, 2: 5.6, 3: 5.6}; C = {}
for l in (1, 2, 3):
    r = _roof[l]; hb = (2.35, 3.15, 3.75)[l-1]; C[f"arrowhall{l}"] = dict(h=(4, 4), n=(150, 165, 185)[l-1], d1=((-2.6, 1.0, r-.9, 1.15), (.9, 2.4, r-1.2, .80), (3.6, -2.6, .7, .75)) + (((-1.9, 1.7, 8.2, .80),) if l == 3 else ()), d2=((-2.2, 1.6, r-.6, 1.95), (.5, 2.0, r-.8, 1.45), (-.3, -1.3, r-.4, 1.05), (2.7, 2.8, hb, .95), (-1.0, -3.7, 2.1, 1.0)) + (((-1.0, 2.25, 8.5, 2.35),) if l == 3 else ()),
        fires=(((-2.3, 1.0, 1.10, 1), (.6, 2.2, .80, 1), (2.9, -2.9, .50, 0)), ((-2.0, 1.3, 1.45, 1), (.4, 2.0, 1.15, 1), (-1.0, -.4, .95, 0), (2.7, 2.4, .60, 0)), ((-1.6, 1.9, .95, 1), (.5, 1.6, .80, 1), (-1.0, .4, .60, 0), (2.7, 2.7, .46, 0))))
MOUND = (2.5, 2.3, (.55, .62, .74)[L-1]); HEAP = "mof"; SECONDS = (10., 12., 14.)[L-1]
NAMED = {2: ("dragon", "bow arm 2", "bow arm 7", "high arm", "high hub")}; DROP = {}
def stays(g, nm, b):
    if g in ("Underground base", "Yard ground", "Lane"): return True
    return nm in ("curb stone", "gate stone", "trough stone", "trough coals")
def whole(g, nm, c):
    """Things worth seeing fall in one piece: every bow of the fan with its arrow, the hub, the wheel."""
    if g in ("Bow fan", "High fan"):
        z = HZ if g == "Bow fan" else 8.35; n = "bow" if g == "Bow fan" else "high"
        if nm in ("fan hoop", "fan hub", "hub band"): return n + " hub"
        a = math.degrees(math.atan2(c.z-z, c.x-HX)); return f"{n} arm {min(9, max(0, round((a-9)/18)))}"
    if g.endswith("fan cam"): return ("bow" if g.startswith("Bow") else "high") + " hub"
    if g == "Path sign": return "path sign"                # all three in one: only one of them is ever seen
    if g.startswith("L2 Treadwheel") and not g.endswith("frames") and nm != "chain link": return "treadwheel"
    if nm in ("channel blood", "falling blood"): return "magic blood"
    if g == "Targets": return f"target {int(c.z > 2.1)}"
    if g == "Hand winch" and nm != "winch leg": return "winch"
    if g == "Arrow barrels": return f"barrel {min(range(3), key=lambda i: math.hypot(c.x-(1.02, 1.20, .52)[i], c.y-(-1.62, -2.32, -2.02)[i]))}"
    if g == "Axe block": return "axe block"
    if g == "Fire trough" and nm.startswith("arrow"): return f"dipped arrow {round(c.x*3)}"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals") or nm == "iron spike" and g in ("Yard fires", "Tower fire"): return f"basket {int(c.z > 3)}"
    if nm in ("war shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.z/2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.y)}"
    return None
def region(c, g):
    if g in ("Hall tower", "Tower top", "Tower fire") or g.startswith("High fan"): return "tower"
    if g in ("Butt", "Targets", "Butt spikes"): return "butt"
    if g in ("Hall roof", "Fighting storey") or g.startswith("Bow fan"): return "roof"
    if g in ("Yard wall", "Yard gate", "Chains", "Arrow barrels", "Axe block", "Yard fires", "Fire trough", "Hand winch", "Banners", "Side banners") or g.startswith("L2 Tread"): return "yard"
    return "hall " + ("l" if c.x < HX else "r")
TIMES = {"Yard wall": (.10, .34), "Hall walls": (.06, .30), "Butt": (.14, .38), "Lane": (.08, .20), "Doorway": (.27, .35), "Fighting storey": (.28, .42), "Hoarding spikes": (.44, .50), "Hall roof": (.40, .60), "Hall tower": (.40, .58), "Tower top": (.57, .67), "Tower fire": (.70, .73), "Yard gate": (.30, .44),
    "Bow fan frame": (.56, .62), "Bow fan": (.61, .78), "Bow fan cam": (.78, .82), "High fan frame": (.66, .70), "High fan": (.70, .84), "High fan cam": (.84, .87), "L2 Treadwheel frames": (.44, .52), "L2 Treadwheel A": (.52, .58), "Hand winch": (.50, .58), "Chains": (.82, .88), "Targets": (.52, .60), "Butt spikes": (.42, .48),
    "Arrow barrels": (.66, .76), "Axe block": (.64, .72), "Fire trough": (.60, .76), "Yard fires": (.74, .80), "Shields": (.80, .87), "Path sign": (.80, .88), "War standard": (.78, .90), "Banners": (.88, .95), "Side banners": (.88, .95), "Blood marks": (.92, .95)}
if L == 1: TIMES.update({"Hall roof": (.32, .54)})
PUFFS = [(HX, -1.5, HZ)]
