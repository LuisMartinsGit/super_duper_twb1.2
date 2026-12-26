"""Where the generator reads and writes. Work files stay out of the project; only pack.py writes into it."""
import os, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
WORK = os.environ.get("TWB_UI_WORK", os.path.join(tempfile.gettempdir(), "twb_ui_skins")); OUT = os.path.join(WORK, "out") + "/"; NEW = os.path.join(WORK, "flat") + "/"
ICONS = os.path.join(ROOT, "Assets/Resources/UI/icons") + "/"                                      # the game's own flat pictograms (not in git)
PACK = os.path.join(ROOT, "Assets/Tools/Layer Lab/GUI Pro-MinimalGame/Shared/Icons/PictoIcon/256") + "/"   # the bought pack they came from (not in git)
FONTS = os.path.join(ROOT, "Assets/GameData/UISkins/Fonts") + "/"
for d in (OUT, NEW): os.makedirs(d, exist_ok=True)
