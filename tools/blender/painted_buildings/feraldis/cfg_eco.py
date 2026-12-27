"""What the breaking, the fires and the building work need to know about the small economy buildings of Feraldis: Hut, Labor Camp, Mine. The names mean what they mean in set/cfg9.py; TIMES is when each part of them goes up (plan_fh.py)."""
import os
B = os.environ.get("B0", "slavehut"); L = int(os.environ.get("L0", "1")); C = {}
for l in (1, 2, 3):
    r = (2.3, 3.7, 4.0)[l-1]; C[f"slavehut{l}"] = dict(h=(2, 2), n=(84, 104, 124)[l-1], d1=((1.1, .2, r, .80), (-1.3, .3, r-.6, .66)), d2=((.9, .4, r, 1.35), (-1.1, .6, r-.5, 1.05), (.1, 1.0, r+.7, .75)), fires=(((.9, .3, .72, 1), (-1.0, .5, .55, 0)), ((.8, .4, .95, 1), (-.9, .7, .85, 1), (.2, 1.2, .66, 0)), ((.4, .9, .62, 1), (-.8, .9, .42, 0), (1.0, -.6, .36, 0))))
    r = (3.2, 3.4, 4.0)[l-1]; C[f"laborcamp{l}"] = dict(h=(2, 2), n=(84, 98, 116)[l-1], d1=((1.0, -.4, r, .80), (-1.2, .2, r-.4, .60)), d2=((.9, -.2, r, 1.20), (-.5, .5, r+.8, .85), (-1.4, .4, r-.4, .75)), fires=(((.8, -.5, .70, 1), (-.8, -.3, .50, 0)), ((.7, -.4, .92, 1), (-.7, -.1, .82, 1), (.2, .9, .62, 0)), ((.4, .3, .58, 1), (-.7, .5, .42, 0), (.9, -.6, .36, 0))))
    C[f"bloodmine{l}"] = dict(h=(2, 2), n=(84, 100, 120)[l-1], d1=((1.3, 1.4, 3.6, .75), (-1.4, 1.5, 3.2, .62)), d2=((1.2, 1.4, 3.6, 1.15), (0, 0, 4.3, .95), (1.5, -1.4, 2.9, .80), (-1.3, 1.4, 3.0, .85)), fires=(((1.1, 1.35, .72, 1), (1.45, -.50, .44, 0)), ((1.1, 1.35, .92, 1), (1.45, -.40, .70, 1), (-1.30, 1.45, .56, 0)), ((-1.35, 1.15, .60, 1), (1.35, -1.20, .42, 0), (1.45, .90, .36, 0))))
MOUND = ((1.3, 1.1, .34) if B == "slavehut" else (.7, .7, .22)); HEAP = "mof"; SECONDS = (6.5, 7.5, 8.5)[L-1]
NAMED = {2: ("dragon", "fang", "bell")}; DROP = {}
def stays(g, nm, b):
    if g in ("Underground base", "Yard ground"): return True
    return g in ("Pillar", "Piers") and b[5] < .72 or g == "Pit wall" and nm == "pit stone" or nm == "door step"
def whole(g, nm, c):
    """Things worth seeing fall in one piece."""
    if g.startswith("L2 Treadwheel ") and g != "L2 Treadwheel frames": return "treadwheel"
    if g in ("Blood wheel", "Wheel blood", "Threshing wheel", "Fang", "Second fang", "Blood tank") and "strut" not in nm and nm != "tank beam": return {"Wheel blood": "blood wheel"}.get(g, g.lower())
    if g == "Hoist cage": return "cage of the hoist"
    if g == "Cages" and nm != "cage beam": return f"cage {round(c.x)} {round(c.y)}"
    if g in ("Bins", "Ore bins"): return f"bin {round(c.x*1.7)} {round(c.y*1.7)}" if nm != "grain sack" else None
    if g == "Bell" and nm.startswith("bell") and nm not in ("bell post", "bell beam"): return "bell"
    if nm in ("basket leg", "basket bar", "basket hoop", "basket coals", "basket foot") or nm == "iron spike" and g in ("Yard fire", "Deck fire"): return "basket"
    if nm in ("war shield", "shield rim", "shield boss"): return f"shield {round(c.x*2)} {round(c.z/2)}"
    if nm in ("dragon head", "dragon eye", "dragon tooth"): return f"dragon {round(c.x)} {round(c.y)}"
    return None
def region(c, g):
    if g in ("Hut roof", "Store roof", "Shed roof", "Perch", "Bell"): return "roof"
    if g in ("Chimney", "Chimney fire", "Furnace", "Furnace fire"): return "tower"
    if g in ("Gallows", "Pulleys", "Fang", "Second fang", "Chains"): return "engine"
    if g in ("Pit wall", "Pit grate", "Hoist", "Hoist cage", "Yard wall", "Yard fire") or g.startswith("L2 Treadwheel"): return "yard"
    return "hall"
TIMES = {
    # the hut
    "Hut walls": (.08, .32), "Doorway": (.28, .36), "Pit wall": (.10, .22), "Pit grate": (.24, .32), "Upper storey": (.32, .46), "Hut roof": (.44, .62), "Wall spikes": (.60, .70), "Chimney": (.44, .60), "Chimney fire": (.60, .66), "Hoist": (.50, .60), "Hoist cage": (.64, .70), "Cages": (.68, .80), "Shields": (.76, .84), "Yard fire": (.72, .76), "Yard wall": (.30, .46),
    # the labor camp
    "Pillar": (.03, .20), "Floor girders": (.18, .30), "Porch": (.28, .42), "Store": (.32, .50), "Store door": (.48, .56), "Store roof": (.52, .68), "Perch": (.68, .78), "Bell": (.78, .85), "Thresher frame": (.56, .62), "Threshing wheel": (.64, .70), "Bins": (.72, .80), "Blood tank": (.66, .74), "Blood chute": (.74, .80),
    # the mine
    "Piers": (.03, .24), "Deck girders": (.22, .34), "Iron deck": (.32, .42), "Gallows": (.42, .58), "Pulleys": (.58, .62), "Shed": (.44, .54), "Shed roof": (.54, .66), "Furnace": (.42, .60), "Furnace fire": (.60, .66), "Hot bars": (.74, .82), "Fang": (.66, .72), "Second fang": (.72, .78), "Ore bins": (.70, .78), "Ladder": (.62, .68), "Deck fire": (.76, .80), "Deck spikes": (.62, .72),
    # what more than one has
    "L2 Treadwheel frames": (.52, .60), "L2 Treadwheel D": (.60, .66), "Wheel frame": (.50, .56), "Blood wheel": (.56, .62), "Wheel blood": (.94, .97), "Chains": (.80, .88), "Banners": (.88, .95), "War standard": (.80, .90)}
PUFFS = [((-.98, -1.02, .3) if B == "slavehut" else (0, 0, 1.6) if B == "laborcamp" else (1.4, 1.4, 2.5))]
