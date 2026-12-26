"""The game's flat white pictograms, chased in metal."""
from rl import *
import sys
from paths import ICONS, NEW, PACK
STYLE = dict(al=("icl", "#d9c49a", "#6b5433"), fe=("icf", "#c9b79e", "#4a3527"), ru=("icr", "#dfe0e4", "#5a5670"), ag=("ica", "#cbb998", "#56452f"))
mat("icl", "#d9bf8a", "#e0cb9a", "#4a3820", metal=.35, rough=.34, grain=.02, scratch=.03, patk=.6, wear=.35); mat("icf", "#cfc3b2", "#8d7d6a", "#33251b", metal=.55, rough=.42, grain=.09, scratch=.12, patk=.7, wear=.4); mat("icr", "#d6d9e2", "#dcdde4", "#4b4860", metal=.35, rough=.28, grain=.02, scratch=.03, patk=.6, wear=.3); mat("ica", "#5a5044", "#cdbb9c", "#4d3d2a", metal=0., rough=.62, grain=.12, scratch=.12, patk=.8, wear=.3, spec=.5)
def forge(look, f, n=128, bw=6.5):
    p = NEW+f+".png" if os.path.exists(NEW+f+".png") else PACK+f[5:]+".png" if f.startswith("Pack/") else ICONS+f+".png"
    im = cv2.imread(p, -1); a = im[..., 3].astype(np.float32)/255*(im[..., :3].mean(-1)/255 if im[..., :3].std() > 30 else 1); k = 3; a = cv2.resize(a, (n*k, n*k), interpolation=cv2.INTER_CUBIC); a = cv2.GaussianBlur(a, (0, 0), 1.6*k*n/256); a = np.clip((a-.5)*2.2+.5, 0, 1); pad = 6*k; a = cv2.copyMakeBorder(a, pad, pad, pad, pad, cv2.BORDER_CONSTANT); N = a.shape[0]
    r = R(0, 0, N/6, N/6, 2, 3); r.W = r.H = N; r.z = np.zeros((N, N), np.float32); r.m = np.zeros((N, N), np.uint8); r.t = np.ones((N, N, 3), np.float32); r.a = np.zeros((N, N), np.float32); r.g = np.zeros((N, N, 3), np.float32); r.lay(a, STYLE[look][0], .2, bw/2, 2.3); y = np.linspace(1.10, .80, N, dtype=np.float32)[:, None]; r.t *= y[..., None]
    o = OUT + "ic/" + look + "/" + f; os.makedirs(os.path.dirname(o), exist_ok=True); r.done("ic/" + look + "/" + f, shadow=.6, shw=3, sho=(0, -1.4))
# left out: shapes that stand for a real faith (two hexagrams, a cross, a double axe, a hooked star, an eight-pointed one); newpicto.py draws what takes their place
NEVER = {"magic_symbol_1", "magic_symbol_2", "priest", "warrior", "shuriken", "light"}
# straight from the pack: the entity pictograms of GameUICatalog and the signs of the menus
FROM_PACK = """anchor axe_2 backward badge_1 cancle check coins_1 control critical crown_2 dice divider drop dynamite edit energy energy_round exit_1 
feather flower_1 folder forward friend gem_3 gem_4 gem_circle guild headgear horn info key map_1 mappin meat music orb palette pause play question 
refresh safe_box sandglass_1 saw scroll_1 scroll_2 search setting_1 skull_1 sound stun sun thunder time_1 trophy_1 video""".split()
if __name__ == "__main__":
    fs = ["Picto/candle", "Picto/smoke", "Picto/blind"]
    for d in ("Picto", "Tech"):
        for q in sorted(os.listdir(ICONS + d)):
            if q.endswith(".png") and q[:-4] not in ("IronWeapons", "StoneWeapons", "VeilstoneWeapons", "ShardInfusedWeapons") and q[:-4] not in NEVER: fs.append(d + "/" + q[:-4])
    fs += ["Pack/"+q for q in FROM_PACK]
    if "--new" in sys.argv: sys.argv.remove("--new"); fs = [f for f in fs if f.startswith("Pack/")]
    for l in sys.argv[1:] or STYLE: [forge(l, f) for f in fs]; print(l, len(fs))
