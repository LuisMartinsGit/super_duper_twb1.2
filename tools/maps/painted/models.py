# models.py - the meshes of a painted map's kit (Blender, no window).
#
# Run:  blender -b --factory-startup --python tools/maps/painted/models.py -- <map>
# Writes the FBX files into the kit and kit.csv (name, kind,
# box, triangles) into the plan. Rock, conifers, shrubs and blades come from the
# approved kit of Fiendstone Pass; broad-leaved trees, willows and all masonry
# are made in shapes.py, the wild lands' own trees, mushrooms, crystals and
# rocks in wild_models.py. Mesh paint and uv: what Shaders/Citadel expects.
import sys, os, csv
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from shapes import *
from shapes import rows
from wild_models import many, flowers, pebbles

os.makedirs(M.plan, exist_ok=True)
tr, rk, ug = load("Citadel Trees"), load("Citadel Rocks"), load("Citadel Undergrowth")
con = [tr[f"Conifer {i}"] for i in range(1, 6)]
stone = {k: v for k, v in rk.items() if not k.startswith("Butte")}
stone = renamed(stone, Boulder=[f"Boulder 0{i}" for i in range(1, 8)], Cliff=[f"Cliff {i:02d}" for i in range(1, 11)], Crag=[f"Crag 0{i}" for i in range(1, 8)])
shrubs = {f"Shrub {i}": (tr | ug)[f"Dry shrub {i}"] for i in range(1, 5)}
if KEY == "highfold":
    t = {f"Fir {i + 1}": c for i, c in enumerate(con)}
    t |= {f"Larch {i + 1}": move_leaves(c, .5, .5, .86) for i, c in enumerate(con)}
    t |= {f"Maple {i + 1}": broad(*q) for i, q in enumerate(((11, 7.0, 2.7, 6, 13), (12, 6.0, 2.5, 5, 13), (13, 7.8, 2.6, 6, 14), (14, 5.2, 2.3, 5, 12)))}
    export("Harvest Rocks", stone, True); export("Harvest Trees", t | shrubs, True)
    export("Harvest Undergrowth", renamed(ug, **{"Golden grass": [f"Dry grass {i}" for i in (1, 2, 3)], "Bilberry": [f"Bilberry {i}" for i in (1, 2, 3)]}), False)
    export("Harvest Works", {"Cairn 1": cairn(3), "Cairn 2": cairn(9), "Beacon 1": tower(21, 3.4, 9.5, 2.6), "Steading 1": steading(5), "Steading 2": steading(8)}, False, True)
elif KEY == "moatwatch":
    t = {f"Willow {i + 1}": willow(*q) for i, q in enumerate(((1, 7.2, 3.3), (2, 6.4, 3.0), (3, 8.0, 3.5)))}
    t |= {f"Alder {i + 1}": broad(*q) for i, q in enumerate(((31, 7.6, 2.3, 6, 12), (32, 6.4, 2.1, 5, 12), (33, 8.4, 2.3, 6, 13)))}
    export("Fen Rocks", stone, True); export("Fen Trees", t | shrubs, True)
    export("Fen Undergrowth", renamed(ug, **{"Meadow grass": [f"Forest grass {i}" for i in (1, 2, 3)], "Reed": ["Reed 1", "Reed 2"], "Fern": [f"Fern {i}" for i in (1, 2, 3)]})
        | many("Buttercup", flowers, ((101, 9, .42, .42, .078, 7, 5, .84), (102, 11, .50, .36, .072, 7, 5, .84), (103, 7, .36, .50, .084, 7, 5, .84))) | many("Daisy", flowers, ((111, 10, .46, .17, .066, 4, 7, .52), (112, 13, .55, .14, .060, 3, 7, .52))) | many("Pebbles", pebbles, ((91,), (92,), (93,))), False)
    export("Fen Works", {"Watchtower 1": tower(41, 3.0, 9.0, 3.2), "Watchtower 2": tower(42, 3.1, 7.4, 1.8), "Watchtower 3": tower(43, 2.9, 10.2, 4.4), "Stump 1": tower(44, 1.9, 3.4, 1.0, .6), "Stump 2": tower(45, 1.8, 4.6, 1.4, .6),
        "Keep 1": keep(50), "Curtain 1": curtain(61), "Curtain 2": curtain(62), "Curtain 3": curtain(63), "Pier 1": pier(71), "Pier 2": pier(72)}, False, True)
else:
    import wild_models
    wild_models.build(KEY, M.prefix, stone, shrubs, con, rk, ug)
with open(M.plan + "/kit.csv", "w", newline="") as f:
    w = csv.writer(f, lineterminator="\n"); w.writerow("mesh,kind,minx,miny,minz,maxx,maxy,maxz,triangles".split(",")); w.writerows(rows)
print("KIT", KEY, len(rows), "meshes", {r[0]: r[8] for r in rows if r[1] < 0 or r[0].endswith(" 1")})
