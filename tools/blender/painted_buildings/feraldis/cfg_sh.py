"""What the breaking, the fires and the building work need to know about the Hall of Stones. The names mean what they mean in set/cfg9.py; TIMES is when each part of it goes up (plan_fh.py)."""
import os, math
L = int(os.environ.get("L0", "1")); AX, PY = -1.62, 2.02; HB = (1.45, 2.45, 3.05)[L-1]; ZP = HB+2.05
_roof = {1: 3.9, 2: 5.4, 3: 5.4}; C = {}
for l in (1, 2, 3):
    r = _roof[l]; hb = (1.45, 2.45, 3.05)[l-1]; C[f"stonehall{l}"] = dict(h=(4, 4), n=(150, 165, 185)[l-1], d1=((2.9, 2.6, r-.9, 1.0), (-3.5, 1.4, hb, .80), (-3.6, -2.2, .7, .75)), d2=((2.0, 2.2, r-.7, 1.60), (3.0, 1.4, r-1.4, 1.05), (-3.4, 3.0, hb, 1.05), (.2, .9, hb, .90), (-1.6, -3.7, .8, .9)),
        fires=(((2.2, 2.4, 1.05, 1), (-3.0, 2.6, .70, 1), (.8, -3.0, .50, 0)), ((2.0, 2.3, 1.30, 1), (-3.0, 2.8, .90, 1), (2.9, 1.3, .85, 0), (.2, 1.2, .60, 0)), ((2.0, 2.4, .95, 1), (-2.4, 2.2, .80, 1), (2.8, 1.5, .60, 0), (-.4, 1.6, .46, 0))))
MOUND = (2.5, 2.3, (.55, .62, .74)[L-1]); HEAP = "mof"; SECONDS = (10., 12., 14.)[L-1]
NAMED = {2: ("dragon", "claw stone")}; DROP = {}
def stays(g, nm, b):
    if g in ("Underground base", "Yard ground", "Anchor stones"): return True
    return nm in ("curb stone", "gate stone", "capstan stone")
def whole(g, nm, c):
    """Things worth seeing fall in one piece: the arm with its claw, the cage of stones, the stone it holds."""
    if g == "Throwing arm": return "arm"
    if g == "Counterweight": return "cage"
    if g == "Claw stone": return "claw stone"
    if g == "Skein": return "skein"
    if g == "Path sign": return "path sign"                # both in one: only one of them is ever seen
    if g == "Capstan": return "capstan"
    if g == "Sledge": return "sledge"
    if g == "Hand winch" and nm != "winch leg": return "winch"
    if g == "Kiln": return "kiln"
    if nm in ("maul haft", "maul head"): return "maul"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals") or nm == "iron spike" and g == "Yard fires": return "basket"
    if nm in ("war shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.z/2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.y)}"
    return None
def region(c, g):
    if g in ("Bastion", "Bastion stakes", "Bastion steps", "Side banners", "Blood marks"): return "bastion"
    if g in ("Engine frame", "Skein", "Throwing arm", "Counterweight", "Claw stone"): return "engine"
    if g == "Sign block": return "block"
    if g in ("Hall roof", "Fighting storey"): return "roof"
    if g in ("Yard wall", "Yard gate", "Chains", "Hand winch", "Capstan", "Capstan foot", "Stone heap", "Rollers", "Sledge", "Mason's block", "Yard fires", "Kiln"): return "yard"
    return "hall"
TIMES = {"Yard wall": (.10, .34), "Bastion": (.04, .30), "Bastion steps": (.18, .34), "Hall walls": (.10, .32), "Sign block": (.20, .36), "Anchor stones": (.24, .32), "Doorway": (.30, .36), "Fighting storey": (.32, .44), "Hall roof": (.42, .60), "Bastion stakes": (.36, .46), "Yard gate": (.30, .44),
    "Engine frame": (.44, .58), "Skein": (.58, .64), "Throwing arm": (.64, .72), "Counterweight": (.72, .77), "Claw stone": (.90, .94), "Hand winch": (.52, .60), "Capstan foot": (.44, .48), "Capstan": (.50, .56), "Stone heap": (.54, .68), "Mason's block": (.56, .64), "Rollers": (.52, .60), "Sledge": (.62, .68), "Kiln": (.58, .64), "Chains": (.78, .88),
    "Yard fires": (.74, .80), "Shields": (.80, .87), "Path sign": (.80, .88), "War standard": (.78, .90), "Side banners": (.88, .95), "Blood marks": (.92, .95)}
if L == 1: TIMES.update({"Hall roof": (.36, .56)})
PUFFS = [(AX, PY, ZP)]
