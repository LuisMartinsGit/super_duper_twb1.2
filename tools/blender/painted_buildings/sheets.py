"""Brushwork, grounds and pictures as sheets, and the table of the maps for the shader."""
import sys, os, json; os.environ["LIM5"] = "1.35"; sys.path[:0] = ["<work>/shapes", "<work>/paint"]
import export9 as X, numpy as np, cv2
from export9 import *
OUT = "<work>/sheets/"; S = 512; enc = lambda a, k: (G.l2s(np.clip(cv2.resize(a, (S, S), interpolation=cv2.INTER_AREA)*k, 0, 1))*255 + .5).astype(np.uint8)[..., ::-1]
for m in ("dry", "forest", "winter", "volcano", "savannah"):                                 # the same order as in the page's file
    M = MAPS[m]; [slice_of(M[k][0]) for k in ("ledge", "foot", "yard", "yard2")]; [slice_of(k) for k, t, c in LAND[m]]
SH = json.load(open("<work>/out/view12/shared.json")); n = len(OWNP) + len(SLICES); assert n == SH["own"] + SH["slices"], n
tiles = [enc(PT.get(k), .30) for k in OWNP] + [enc(PT.ground(*k), 1.) for k in SLICES]; tiles += [np.full((S, S, 3), 188, np.uint8)]*(32-n)
page = cv2.imread("<work>/out/view12/paint.webp"); d = [float(np.abs(cv2.GaussianBlur(t, (0, 0), 6).astype(int) - cv2.GaussianBlur(page[i*S:i*S+S], (0, 0), 6)).mean()) for i, t in enumerate(tiles[:n])]; print("slices", n, "largest difference to the page's sheet", max(d))
sheet = lambda T, c: np.concatenate([np.concatenate(T[i:i+c], 1) for i in range(0, len(T), c)], 0)
cv2.imwrite(OUT + "Textures/Painted Brushwork.png", sheet(tiles, 8), [cv2.IMWRITE_PNG_COMPRESSION, 7])
st = [cv2.resize(cv2.imread(R5.texs3.TD + k + ".png"), (S, S), interpolation=cv2.INTER_AREA) for k in STUFF]; st += [np.zeros((S, S, 3), np.uint8)]*(16-len(st)); cv2.imwrite(OUT + "Textures/Painted Pictures.png", sheet(st, 4), [cv2.IMWRITE_PNG_COMPRESSION, 7])
f = lambda v: ", ".join(f"{float(x):.5g}" for x in v)
def row(name, get, w): return f"static const float{w} {name}[5] =\n{{\n" + ",\n".join(f"    float{w}({f(get(m))})" for m in SH["maps"]) + "\n};\n"
g = lambda k: (lambda m: [*m[k]["tint"], m[k]["tile"]])
t = '''// TWBPaintedLands.hlsl
// What each kind of land lays on a painted building: the sand, moss, snow or ash
// on its ledges and at its foot, the trodden ground round it, and the light the
// ground throws up. Written by the export (tools/blender/painted_buildings);
// the numbers are those of the approved pictures.
//
//   0 dry   1 forest   2 winter   3 volcano   4 savannah
#ifndef TWB_PAINTED_LANDS_INCLUDED
#define TWB_PAINTED_LANDS_INCLUDED

''' + f"#define TWBPB_OWN_LIGHT {1/SH['ownk']:.6g}      // the brushwork is stored this much darker than it is\n\n" \
 + "// x: the ground on the ledges, y: at the foot, z, w: trodden, two of them. Slices of the brushwork.\nstatic const int4 TWBPB_Slices[5] =\n{\n" + ",\n".join(f"    int4({m['ledge']['s']}, {m['foot']['s']}, {m['yard']['s']}, {m['yard2']['s']})" for m in SH["maps"]) + "\n};\n\n" \
 + "// rgb: colour, a: metres of a tile\n" + row("TWBPB_Ledge", g("ledge"), 4) + "\n" + row("TWBPB_Foot", g("foot"), 4) + "\n" + row("TWBPB_Yard", g("yard"), 4) + "\n" \
 + "// x: how much lies on a ledge, y, z: from which slope of its normal, w: how whole the cover is\n" + row("TWBPB_Lies", lambda m: [m["much"], *m["slope"], m["cover"]], 4) + "\n" \
 + "// x: how high it is blown against the foot (m), y: how much, z: how well it holds, w: metres of a tile of the second trodden ground\n" + row("TWBPB_Blown", lambda m: [m["fh"], m["fk"], m["grip"], m["yard2"]["tile"]], 4) + "\n" \
 + row("TWBPB_Bounce", lambda m: m["bounce"], 3) + "\n// The old stones and the timber take a little of the land's own colour.\n" + row("TWBPB_Rock", lambda m: m["rock"], 3) + "\n" + row("TWBPB_Wood", lambda m: m["wood"], 3) + "\n// What is stirred up when a building falls.\n" + row("TWBPB_Dust", lambda m: m["dust"], 3) + "\n#endif\n"
open(OUT + "Shaders/TWBPaintedLands.hlsl", "w").write(t); print(t[:1500]); print({k: round(os.path.getsize(OUT + "Textures/" + k)/1e6, 2) for k in os.listdir(OUT + "Textures")})
