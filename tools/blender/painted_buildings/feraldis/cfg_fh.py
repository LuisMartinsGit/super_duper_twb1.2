"""What the breaking, the fires and the building work need to know about the smaller buildings of Feraldis. The names mean what they mean in set/cfg9.py; the old stones fall and stay as they do in the Age 0 building."""
import os
B = os.environ.get("B0", "bloodhall"); L = int(os.environ.get("L0", "1"))
_roof = {1: 4.2, 2: 5.6, 3: 5.6}; C = {}
for l in (1, 2, 3):
    r = _roof[l]; C[f"bloodhall{l}"] = dict(h=(4, 4), n=(150, 165, 185)[l-1], d1=((2.7, 1.2, r-.3, 1.25), (-3.0, .5, r-1.6, .80), (-3.6, -2.9, .7, .75)) + (((-1.2, .8, 7.7, .80),) if l == 3 else ()), d2=((2.2, 1.6, r, 2.05), (-2.6, 1.4, r-.4, 1.55), (0, 2.0, r+.8, 1.15), (.4, -3.7, 2.3, 1.1)) + (((-1.9, 1.3, 7.9, 1.65),) if l == 3 else ()),
        fires=(((2.4, 1.1, 1.10, 1), (-2.8, 1.0, .85, 1), (2.9, -3.3, .50, 0)), ((2.2, 1.4, 1.45, 1), (-2.4, 1.3, 1.25, 1), (0, 1.8, 1.05, 0), (-3.2, -2.4, .60, 0)), ((1.6, 1.9, .95, 1), (-1.9, 2.0, .85, 1), (.2, .9, .60, 0), (-2.8, -2.4, .46, 0))))
MOUND = (2.6, 2.2, (.55, .62, .74)[L-1]); HEAP = "mof"; SECONDS = (10., 12., 14.)[L-1]
NAMED = {2: ("dragon", "fiend skull")}; DROP = {}
def stays(g, nm, b):
    x, y, z = [(b[i]+b[i+3])/2 for i in range(3)]
    if g in ("Underground base", "Yard ground", "Slab", "Blood channel"): return nm != "falling blood"
    if g == "Old stones: footing": return True
    if g == "Old stones: doorway": return nm in ("door stone", "door step", "carved ring", "carved cup") and not (nm.startswith("carved"))
    return nm in ("curb stone", "gate stone", "frame stone")
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    side = "l" if c.x < 0 else "r"
    if g in ("Blood wheel", "Wheel blood"): return "blood wheel"
    if g == "Wheel frame" and nm in ("axle", "rope drum"): return "blood wheel"
    if g == "Champion's armour": return "champion"
    if g == "Path sign": return "path sign"               # both in one: only one of them is ever seen
    if nm == "blood pool": return "magic vat"            # the blood runs out when the vat is struck
    if g == "Vat": return "vat"
    if g == "Hand winch" and nm not in ("winch leg",): return "winch"
    if g == "Door skull": return "fiend skull"
    if g == "Slab" and nm == "falling blood" or nm in ("chute blood", "channel blood", "blood groove"): return "magic blood"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals") or nm == "iron spike" and g in ("Yard fires", "Tower fire"): return f"basket {round(c.x/1.4)} {round(c.y/1.4)} {int(c.z > 3)}"
    if nm in ("war shield", "shield rim") or nm == "shield boss" and g != "Arms rack": return f"shield {round(c.x*2)} {round(c.z/2)}"
    if g == "Arms rack" and (nm in ("tower shield", "shield frame", "shield boss") or c.y < -.45 and nm not in ("axe haft", "axe blade", "axe socket", "iron spike")): return "tower shield"
    if nm in ("axe haft", "axe blade", "axe socket"): return f"axe {side if abs(c.x+2.52) < 0 else int(c.x > -2.52)}"
    if nm in ("barrel", "barrel hoop", "basin blood"): return f"barrel {round(c.x*2.2)} {round(c.y*2.2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.x)} {round(c.y)} {round(c.z/3)}"
    if g == "Yard gate" and nm in ("cloth bar", "war cloth"): return None
    return None
def region(c, g):
    if g in ("Hall tower", "Tower top", "Tower fire"): return "tower"
    if g in ("Vat tower", "Fire bed", "Vat crown"): return "vat"
    if g in ("Hall roof", "Door roof", "Fighting storey"): return "roof"
    if g in ("Yard wall", "Yard gate", "Slab frame", "Chains", "Arms rack", "Yard things", "Yard fires", "Hand winch", "Wheel frame", "Blood chutes", "Banners"): return "yard"
    return "hall " + ("l" if c.x < 0 else "r")
