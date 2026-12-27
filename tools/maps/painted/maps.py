# maps.py - the maps this toolchain paints, and where their files go.
import os
from types import SimpleNamespace as NS
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")).replace("\\", "/")
SCENES = ROOT + "/Assets/GameData/Scenes/Maps/"
OUT = os.environ.get("PAINTED_OUT", SCENES)      # where kits are written; another folder while the editor must not be disturbed
MAPS = {
    "highfold": NS(key="highfold", name="Highfold", size=768, res=1025, seed=8,
                   layout=ROOT + "/tools/maps/highfold", plan=ROOT + "/tools/maps/highfold/harvest",
                   folder=OUT + "Highfold", kit=OUT + "Highfold/Harvest"),
    "moatwatch": NS(key="moatwatch", name="Moatwatch", size=512, res=513, seed=4,
                    layout=ROOT + "/tools/maps/moatwatch", plan=ROOT + "/tools/maps/moatwatch/fen",
                    folder=OUT + "Moatwatch", kit=OUT + "Moatwatch/Fen"),
}
MAX_H, WATER, WADE = 72.0, 3.6, 0.5
