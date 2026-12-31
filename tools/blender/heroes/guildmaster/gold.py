"""gold.py: a coin and a cube of the Guildmaster's gold, for what flies between him and the soldiers (GuildmasterGold.cs in the game).

    python3 gold.py [--art <folder>]         writes GuildmasterGold.fbx beside his own model, which it reads

Both are cut out of his finished model and keep their place on his sheets, so they wear his paint: one of the three coins from his palm and one of the
small cubes that grow on his vault. Each stands in the origin with a size of one metre, the coin flat, the cube on its side: the game makes them as large as it
likes. Look at GuildmasterGold.asset for how large that is.
"""
import argparse, sys
from pathlib import Path
import bpy, bmesh
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve(); ROOT = HERE.parents[4]
ART = ROOT / "Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/Art"
TAKE = {"Coin": ("palm", 0), "Cube": ("gold1", 0)}                      # bone, which of the loose pieces that hang on it


def piece(o, bone, nth):
    """One loose piece of the skin that belongs to this bone alone: its corners, faces and places on the sheet."""
    me = o.data; g = o.vertex_groups[bone].index
    mine = {v.index for v in me.vertices if any(q.group == g and q.weight > .5 for q in v.groups)}
    near = {i: set() for i in mine}
    for e in me.edges:
        a, b = e.vertices
        if a in mine and b in mine: near[a].add(b); near[b].add(a)
    seen, found = set(), []
    for i in sorted(mine):
        if i in seen: continue
        todo, one = [i], set()
        while todo:
            j = todo.pop()
            if j not in one: one.add(j); todo += near[j] - one
        seen |= one; found.append(one)
    one = found[nth]; uv = me.uv_layers.active.data
    return [(tuple(p.vertices), [uv[l].uv.copy() for l in p.loop_indices], p.normal.copy(), p.area) for p in me.polygons if all(v in one for v in p.vertices)], {i: me.vertices[i].co.copy() for i in one}


def sides(faces):
    """The ways its faces look, as long as they are large; both ways of one axis taken together."""
    out = []
    for _, _, n, a in faces:
        for s in out:
            if abs(s.normalized().dot(n)) > .99: s += (n if s.dot(n) > 0 else -n) * a; break
        else: out.append(n * a)
    return sorted(out, key=lambda s: -s.length)


def upright(faces, at, flat):
    """Turned so that its largest side looks up, and made one metre large, in the metres of the scene."""
    s = sides(faces); up = s[0].normalized(); a = next(x for x in s if abs(x.normalized().dot(up)) < .05).normalized()
    turn = Matrix((up.cross(a), a, up)) if not flat else Matrix((a, up.cross(a), up))
    if turn.determinant() < 0: turn = Matrix((-turn[0], turn[1], turn[2]))
    p = {i: turn @ v for i, v in at.items()}; lo = Vector([min(v[k] for v in p.values()) for k in range(3)]); hi = Vector([max(v[k] for v in p.values()) for k in range(3)])
    size = (max((v - (lo + hi) / 2).to_2d().length for v in p.values()) * 2) if flat else max(hi - lo)
    return {i: (v - (lo + hi) / 2) / size for i, v in p.items()}, size, hi - lo


def make(name, faces, at):
    ids = sorted(at); where = {i: k for k, i in enumerate(ids)}
    me = bpy.data.meshes.new(name); me.from_pydata([at[i] for i in ids], [], [[where[v] for v in f[0]] for f in faces]); layer = me.uv_layers.new(name="UVMap").data
    for p, f in zip(me.polygons, faces):
        p.use_smooth = False
        for l, uv in zip(p.loop_indices, f[1]): layer[l].uv = uv
    bm = bmesh.new(); bm.from_mesh(me)
    if bm.calc_volume(signed=True) < 0: raise SystemExit(f"{name} is inside out")
    bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def main():
    a = argparse.ArgumentParser(); a.add_argument("--art", type=Path, default=ART); a = a.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(a.art / "Guildmaster.fbx"), use_anim=False)
    skin = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith("LOD0")); world = skin.matrix_world; made = []
    for name, (bone, nth) in TAKE.items():
        faces, at = piece(skin, bone, nth); at = {i: world @ v for i, v in at.items()}; turn = world.to_3x3().normalized(); faces = [(f, uv, (turn @ n).normalized(), s) for f, uv, n, s in faces]
        at, size, box = upright(faces, at, name == "Coin"); made.append(make(name, faces, at))
        print(f"{name}: {len(at)} corners, {len(faces)} faces, on him {size * 100:.1f} cm across, {min(box) * 100:.1f} cm thick")
    bpy.ops.object.select_all(action="DESELECT")
    for o in list(bpy.data.objects):
        if o not in made: bpy.data.objects.remove(o)
    for o in made: o.select_set(True)
    to = a.art / "GuildmasterGold.fbx"
    bpy.ops.export_scene.fbx(filepath=str(to), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False, path_mode="STRIP", embed_textures=False)
    print(to, to.stat().st_size, "bytes")


if __name__ == "__main__": main()
