"""What the breaking, the fires and the building work need to know about the Hall of Wheels. The names mean what they mean in set/cfg9.py; TIMES is when each part of it goes up (plan_fh.py)."""
import os, math
L = int(os.environ.get("L0", "1")); HX, WY = .80, -1.72; ZA = (1.98, 3.02, 4.92)[L-1]
_roof = {1: 4.4, 2: 6.2, 3: 6.2}; C = {}
for l in (1, 2, 3):
    r = _roof[l]; hb = (1.70, 2.75, 3.60)[l-1]; C[f"wheelhall{l}"] = dict(h=(4, 4), n=(150, 165, 185)[l-1], d1=((-1.3, 2.6, r-1.6, 1.05), (2.5, 1.4, r-1.4, .85), (3.6, -2.4, .7, .75)) + (((HX-.6, 2.6, 8.4, .70),) if l == 3 else ()), d2=((-.8, 2.2, r-1.1, 1.70), (2.2, 2.4, r-.9, 1.45), (-2.8, 2.8, hb, .95), (2.5, -3.6, 1.5, .9)) + (((HX, 2.8, 8.2, 1.9),) if l == 3 else ((HX, 2.9, 6.9, 1.2),) if l == 2 else ()),
        fires=(((-.9, 2.6, 1.05, 1), (2.4, 1.6, .85, 1), (3.0, -2.9, .50, 0)), ((-.8, 2.4, 1.30, 1), (2.2, 1.8, 1.10, 1), (HX, .6, .90, 0), (-2.8, 2.6, .60, 0)), ((-.4, 2.3, .95, 1), (2.0, 2.0, .80, 1), (HX, .6, .60, 0), (-2.7, 2.7, .46, 0))))
MOUND = (2.5, 2.3, (.55, .62, .74)[L-1]); HEAP = "mof"; SECONDS = (10., 12., 14.)[L-1]
NAMED = {2: ("dragon", "wheel 1")}; DROP = {}
def stays(g, nm, b):
    if g in ("Underground base", "Yard ground", "Ramp"): return True
    return nm in ("curb stone", "gate stone", "cradle stone", "grind trough", "hall floor")
def whole(g, nm, c):
    """Things worth seeing fall in one piece: each great wheel with its blades, the axle, the hull, the grindstone."""
    if g == "Great wheels": return "axle" if abs(c.x-HX) < .62 or nm == "axle" else f"wheel {int(c.x > HX)}"
    if g == "Path sign": return "path sign"                # all three in one: only one of them is ever seen
    if g in ("Spare wheel", "Axle on trestles"): return "wheel " + g.lower()
    if g == "Grindstone": return "grindstone"
    if g == "Hull" and nm != "hull block": return "hull"
    if g == "Blade rack" and nm in ("rack blade", "blade tang"): return f"blade {round(c.x*2.7)}"
    if nm in ("trough blood",): return "magic blood"
    if nm in ("hearth", "hearth coals"): return "hearth"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals") or nm == "iron spike" and g == "Yard fires": return f"basket {int(c.x > 0)}"
    if nm in ("war shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.z/2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.y)}"
    return None
def region(c, g):
    if g in ("Chimney", "Chimney crown"): return "tower"
    if g in ("Sign block", "Block spikes"): return "block"
    if g in ("Hall roof", "Fighting storey", "Bare rafters"): return "roof"
    if g in ("Cradle", "Great wheels"): return "cradle"
    if g in ("Yard wall", "Yard gate", "Chains", "Blade rack", "Yard fires", "Yard things", "Trestles", "Grind frame", "Chassis", "Hull", "Banners", "Side banners"): return "yard"
    return "hall " + ("l" if c.x < HX else "r")
TIMES = {"Yard wall": (.10, .34), "Hall walls": (.06, .30), "Sign block": (.14, .38), "Ramp": (.16, .30), "Doorway": (.27, .35), "Forge hearth": (.34, .40), "Fighting storey": (.28, .42), "Hoarding spikes": (.44, .50), "Bare rafters": (.32, .46), "Hall roof": (.40, .60), "Chimney": (.44, .62), "Chimney crown": (.62, .68), "Yard gate": (.30, .44),
    "Cradle": (.44, .58), "Great wheels": (.60, .72), "Chassis": (.56, .64), "Hull": (.66, .76), "Trestles": (.44, .50), "Axle on trestles": (.52, .58), "Grind frame": (.46, .54), "Grindstone": (.55, .60), "Spare wheel": (.66, .72), "Sparks": (.93, .96), "Blade rack": (.60, .74), "Block spikes": (.42, .48), "Chains": (.80, .88),
    "Yard things": (.70, .78), "Yard fires": (.74, .80), "Shields": (.80, .87), "Path sign": (.80, .88), "War standard": (.78, .90), "Banners": (.88, .95), "Side banners": (.88, .95), "Blood marks": (.92, .95)}
if L == 1: TIMES.update({"Hall roof": (.38, .56)})
PUFFS = [(HX, WY, ZA)]
