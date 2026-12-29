"""A quick picture of a shape with its paint, before anything is broken or built: view.py <name> [land] [angles, as -45,35]   ->  out/view_<name>.png: the match camera, from its other side, and from the front"""
import sys, os, math; sys.path[:0] = ["<work>/paint", "<work>/shapes"]
import plate, mapreal, numpy as np, cv2, values
import glob; s = sys.argv[1]; [os.remove(f) for f in glob.glob(plate.HV + f"ao_{s}*.npy")]; land = sys.argv[2] if len(sys.argv) > 2 else "dry"; m = mapreal.Painted(plate.model("+" + s, "Blue"), land); o = []
sys.path.insert(0, "<work>/age0"); import skin_fe, skin_ru; z = {**skin_fe.SIZE, **skin_ru.SIZE}.get(s[:-1], 10); D = 21 + 3*int(s[-1]) if s.startswith("waystation") else 20 if s[:-1] in skin_ru.SIZE and z < 5 else 17 if z < 5 else 34 if s[:-1] in skin_ru.SIZE and z < 9 else 30 if z < 9 else 40 if z < 11 else 44          # the small ones from nearer
for az, pitch, d in ((-45, 40, D), (35, 38, D)) if len(sys.argv) < 4 else [(float(a), 39, D) for a in sys.argv[3].split(",")]:
    q = math.radians(pitch); a = math.radians(az); pl = plate.Plate("curse-look/t_s7.jpg", (math.sin(a)*math.cos(q)*d, -math.cos(a)*math.cos(q)*d, math.sin(q)*d)); x, y = pl.px(np.array([0., 0, 2.6])); l = plate.layer(m, pl, (0, 0), (520, 0, 1400, 860), 2, 1.0); o.append(plate.join(pl, [l], 1.0, (520, 0, 1400, 860)))
plate.save(f"<work>/out/view_{s}.png", np.concatenate(o, 1)); print(len(m.T)//1, "triangles, high", round(float(m.T[..., 2].max()), 2))
