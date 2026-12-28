"""to_unity.py - the three creatures, and what they throw, as the game takes them. Run by hand after a body, a paint or a motion changed:

    python to_unity.py <folder with the paint> [kind ...]        everything, or only these: crystalling veilstinger godsplinter shots

It writes into Assets/GameData/TechTree/Border/Units/<Kind>/Art (what they throw: Units/CreatureLook/Art):

  <Kind>.fbx           the whole creature in the place it rests in, metres, one mesh. It goes through Blender (BLENDER names the program).
  <Kind> Colour.png    the paint; <Kind> Mask.png: how much it glows, shines, and is open to the light
  <Kind> Moves.bytes   its parts and their joints, the marks light starts from, and every motion: 30 times a second where each part
                       is, how it is turned and how large (CurseCreatureMoves.cs reads it)

and creatures.csv beside this file: the box each mesh has to fill, by which Unity's import is checked.

What the shader needs of a corner travels as texture coordinates: 1 its part and which shade of the play of colours its facet has,
2 how much it plays and whether it is a vein, 3 and 4 the way out of its piece (of a burst: the foot its crystal grows from). Then, in the open project:
Waning Border > Art > Curse Creatures: Import Art."""
import importlib, os, struct, subprocess, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
UNITS = os.path.join(HERE, "../../../Assets/GameData/TechTree/Border/Units"); KINDS = ("crystalling", "veilstinger", "godsplinter"); SHOTS = ("dart", "great", "burst", "chip"); LIST = os.path.join(HERE, "creatures.csv")
BLENDER = os.environ.get("BLENDER", r"C:\Program Files\Blender Foundation\Blender 5.1\blender.exe")


STOWED = .1             # how small in the file what is folded away is (Part.stow)


def place(kind): return os.path.normpath(os.path.join(UNITS, "CreatureLook" if kind in SHOTS else kind.capitalize(), "Art"))


def body(kind):
    mod = importlib.import_module("shots" if kind in SHOTS else kind); return (mod.build(kind) if kind in SHOTS else mod.build()), mod.SIZE


def corners(kind, paint):
    """Name -> places, facet normals and the five pairs of numbers of every corner, in the game's space. The ball and its ring are two."""
    from web_creatures import smooth
    c, k = body(kind); d = np.load(f"{paint}/{kind}_model.npz"); V, N, uv, T, tf, piece, part = (d[x] for x in ("V", "N", "uv", "T", "tf", "piece", "part")); Q = [q for p in c.parts for q in p.pieces]; who = piece[tf]
    dull = {"joint": 0., "eye": 0., "limb": .6}; play = np.array([q.opal * (1 - .4 * q.calm) * dull.get(q.mat, 1.) for q in Q])[who]; facet = (d["facet"][tf] * .37) % 1; vein = (d["vein"][who] > 0) * 1.; out = smooth(V, N, T, tf, piece); three = lambda a: np.repeat(a[:, None], 3, 1)
    P = V[T]; S = np.array([k if p.hinge is None else k * STOWED for p in c.parts]); at = np.array([p.at for p in c.parts]); to = np.array([p.at if p.hinge is None else p.hinge for p in c.parts]); w = part[who]; P = (P - at[w][:, None]) * S[w][:, None, None] + to[w][:, None] * k; U = [uv[T], np.stack([three(part[who] * 1.), three(facet)], -1), np.stack([three(play), three(vein)], -1), out[..., :2], np.stack([out[..., 2], out[..., 2] * 0], -1)]
    if kind == "burst": at = np.array([p.at * k for p in c.parts])[part[who]]; U[3:] = np.stack([three(at[:, i]) for i in (0, 1)], -1), np.stack([three(at[:, 2]), three(at[:, 2] * 0 + 1)], -1)     # its crystals grow one after the other, each out of its own foot
    if kind != "great": return {kind.capitalize(): (P, U)}
    return {name: (P[part[who] == i], [u[part[who] == i] for u in U]) for i, name in enumerate(("Orb", "Ring"))}


def pictures(kind, paint):
    from PIL import Image
    out, name = place(kind), kind.capitalize(); C = Image.open(f"{paint}/{kind}_colour.png").convert("RGB"); C.save(f"{out}/{name} Colour.png", optimize=True); K = np.asarray(Image.open(f"{paint}/{kind}_mask.png")).astype(int)
    K = np.stack([K[..., 0], K[..., 1] * (90 + K[..., 3] * 165 // 255) // 255, K[..., 3]], -1).astype(np.uint8); Image.fromarray(K).resize((C.width // 2, C.width // 2), Image.LANCZOS).save(f"{out}/{name} Mask.png", optimize=True)


def moves(kind):
    from motion import MOVES, bake
    from web_creatures import MARKS
    c, k = body(kind); num = {p.name: i for i, p in enumerate(c.parts)}; text = lambda s: bytes([len(s)]) + s.encode("ascii"); i32 = lambda *v: struct.pack(f"<{len(v)}i", *v); f32 = lambda a: np.asarray(a, "<f4").tobytes(); o = [b"TWBM", i32(1, len(c.parts))]
    joint = lambda p: p.at if p.hinge is None else p.hinge; small = np.array([1. if p.hinge is None else STOWED for p in c.parts])
    for p in c.parts: o += [text(p.name), i32(num.get(p.parent, -1)), f32(joint(p) * k)]
    marks = MARKS[kind]; o.append(i32(len(marks)))
    for m, p in marks: q = c.by[p]; v = ((np.asarray(c.marks[m], float).reshape(-1, 3) - q.at) * small[num[p]] + joint(q)) * k; o += [text(m), i32(num[p], len(v)), f32(v)]
    clips = bake(c, MOVES[kind]()); o.append(i32(len(clips)))
    for name, m in clips.items():
        J = m["joints"] * np.array([k] * 3 + [1] * 5); J = J[..., [0, 1, 2, 7, 3, 4, 5, 6]]; J[..., 3] /= small                                                      # place and size, turn
        o += [text(name), i32(m["frames"], int(m["loop"])), f32([m["seconds"], m["round"] * k]), i32(len(m["hits"])), f32(m["hits"]), i32(len(m["steps"])), f32(m["steps"]), f32(m["charge"]), f32(J)]
    path = f"{place(kind)}/{kind.capitalize()} Moves.bytes"; open(path, "wb").write(b"".join(o)); print("MOVES", kind, {n: m["frames"] for n, m in clips.items()}, os.path.getsize(path) // 1024, "KB")


# ── Blender's half ───────────────────────────────────────────────────────────────────────────────────────────────────

def models(kinds, paint):
    import bpy
    from bpy_extras.io_utils import axis_conversion
    rows = [r for r in (open(LIST).read().splitlines()[1:] if os.path.exists(LIST) else [])]
    for kind in kinds:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        for name, (P, U) in corners(kind, paint).items():
            n = len(P); me = bpy.data.meshes.new(name); me.from_pydata((P.reshape(-1, 3) * [-1, 1, 1]).tolist(), [], [(3 * i + 2, 3 * i + 1, 3 * i) for i in range(n)]); me.polygons.foreach_set("use_smooth", np.zeros(n, bool)); order = np.empty(3 * n, int); me.loops.foreach_get("vertex_index", order)     # right-handed in the file: mirrored, and turned
            for layer, u in zip(("paint", "part", "play", "outA", "outB"), U): me.uv_layers.new(name=layer).data.foreach_set("uv", u.reshape(-1, 2)[order].astype(np.float32).ravel())
            me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = axis_conversion(to_forward="-Z", to_up="Y").to_4x4().inverted()
            lo, hi = P.reshape(-1, 3).min(0), P.reshape(-1, 3).max(0); rows = [r for r in rows if r.split(",")[0] != name] + [",".join([name] + ["%.4f" % v for v in (*lo, *hi)] + [str(n)])]; print("MODEL", name, n, "triangles", lo.round(2), hi.round(2))
        bpy.ops.export_scene.fbx(filepath=f"{place(kind)}/{kind.capitalize()}.fbx", use_selection=False, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", bake_space_transform=False, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False, use_custom_props=False)
    open(LIST, "w", newline="\n").write("\n".join(["mesh,min x,min y,min z,max x,max y,max z,triangles"] + sorted(rows)) + "\n")


if __name__ == "__main__":
    inside = "--" in sys.argv; paint, *want = sys.argv[sys.argv.index("--") + 1:] if inside else sys.argv[1:]; want = [k for w in (want or [*KINDS, "shots"]) for k in (SHOTS if w == "shots" else [w])]
    if inside: models(want, paint); sys.exit()
    for k in want: os.makedirs(place(k), exist_ok=True)
    b = subprocess.Popen([BLENDER, "-b", "--factory-startup", "--python-exit-code", "1", "--python", os.path.abspath(__file__), "--", os.path.abspath(paint), *want], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(3) as pool:
        for job in [pool.submit(moves, k) for k in want if k in KINDS] + [pool.submit(pictures, k, paint) for k in want]: job.result()
    said = b.communicate()[0]; print("\n".join(l for l in said.splitlines() if l.startswith(("MODEL", "Traceback", "  File", "Error")) or "Error" in l)); sys.exit(b.returncode)
