# maps.py - the maps this toolchain paints, and where their files go.
import os
from types import SimpleNamespace as NS
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")).replace("\\", "/")
SCENES = ROOT + "/Assets/GameData/Scenes/Maps/"
OUT = os.environ.get("PAINTED_OUT", SCENES)      # where kits are written; another folder while the editor must not be disturbed

def painted(key, name, size, res, seed, look, prefix, sizez=0, water=None):
    """look: the plan's folder. prefix: the kit's folder, and the first word of its files. water: the square it covers (x, z, side), None = dry."""
    return NS(key=key, name=name, size=size, sizez=sizez or size, res=res, seed=seed, prefix=prefix, water=water,
              layout=f"{ROOT}/tools/maps/{key}", plan=f"{ROOT}/tools/maps/{key}/{look}", folder=OUT + name, kit=f"{OUT}{name}/{prefix}")

MAPS = {m.key: m for m in (
    painted("highfold", "Highfold", 768, 1025, 8, "harvest", "Harvest", water=(-56, -56, 112)),
    painted("moatwatch", "Moatwatch", 512, 513, 4, "fen", "Fen", water=(-256, -256, 512)),
    # the wild lands (TerrainWildsPass)
    painted("sallowmere", "Sallowmere", 256, 513, 14, "swamp", "Swamp", water=(-128, -128, 256)),
    painted("palecap", "Palecap", 384, 513, 18, "mushrooms", "Mushrooms", water=(-14, -14, 28)),
    painted("redmarch", "Redmarch", 384, 513, 15, "redrock", "Redrock", sizez=224),
    painted("trine_hollow", "Trine Hollow", 640, 1025, 13, "crystal", "Crystal"),
    painted("petalford", "Petalford", 512, 513, 16, "blossom", "Blossom", water=(-256, -256, 512)),
)}
MAX_H, WATER, WADE = 72.0, 3.6, 0.5

# the cells of a wild land's leaves' sheet (wild_leaves.py): column and row of four, from the bottom left
CELL = {"spray": (2, 0), "strand": (3, 0), "cap": (2, 1), "cap2": (3, 1), "gill": (0, 2), "stem": (1, 2), "bloom": (2, 2), "bloom2": (3, 2), "silver": (0, 3), "cap3": (1, 3)}
def uv(name): return CELL[name][0] / 4, CELL[name][1] / 4
