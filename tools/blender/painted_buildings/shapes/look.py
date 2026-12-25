"""Quick looks. usage: look.py <options> <state[:level]>,... [hero|game|both] [px]"""
import sys, time
from stage import *
from mega import *
import ruins
import states, states2, ruin_f, fo_al, fo_ru, fo_fe, fo_a0
O = "<work>/out/prev/"
def scene(k, st, L=3, T=None):
    col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); begin(col, T); ruins.RUIN[k](st)
    if states and st != "site": states.BUILD[k, st](L)
    return col
def tris(objs=None):
    dg = bpy.context.evaluated_depsgraph_get(); n = 0
    for o in objs or bpy.context.scene.objects:
        if o.type == "MESH" and o.name != "ground": me = o.evaluated_get(dg).to_mesh(); me.calc_loop_triangles(); n += len(me.loop_triangles)
    return n
def men(y=-5.7):
    begin(bpy.data.collections.new("men")); bpy.context.scene.collection.children.link(ctx["col"]); soldier((.55, y, 0)); soldier((-.55, y, 0))
def light(s=2.75): sun(s, -85, 50, 4); sun(.75, 60, 35, 8)
if __name__ == "__main__":
    ks, sts = sys.argv[1], sys.argv[2].split(","); view = sys.argv[3] if len(sys.argv) > 3 else "game"; px = int(sys.argv[4]) if len(sys.argv) > 4 else 560
    from PIL import Image
    vs = ["game", "hero"] if view == "both" else [view]; tiles = []
    for k in ks:
        for s in sts:
            st, L = (s.split(":") + ["3"])[:2]; t = time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); setup(12, transparent=False); world(.50); col = scene(k, st, int(L)); n = tris(); men(); ground(.46); light(); c = camera(); row = []
            for v in vs:
                if v == "game": game(c, (0, 0, 4.35), crop=28.5)
                elif v == "back": game(c, (0, 0, 4.35), azim=AZ+180, crop=28.5)
                elif v == "side": game(c, (0, 0, 4.35), azim=AZ+90, crop=28.5)
                else: aim(c, (0, 0, 5.4), -32, 14, 40, 26)
                shoot(O + f"{k}_{st}{L}_{v}.png", px, px); row.append(O + f"{k}_{st}{L}_{v}.png")
            tiles.append(row); P = [o.matrix_world @ V(b) for o in col.all_objects if o.type == "MESH" for b in o.bound_box]; print(k, s, "tris", n, "objs", len(col.all_objects), "x %.2f..%.2f y %.2f..%.2f z..%.2f" % (min(p.x for p in P), max(p.x for p in P), min(p.y for p in P), max(p.y for p in P), max(p.z for p in P)), round(time.time()-t, 1), "s", flush=True)
    cols = len(sts)*len(vs) if len(ks) > 1 else max(1, min(4, len(tiles)*len(vs))); flat = [f for r in tiles for f in r]
    W = Image.new("RGB", (px*cols, px*-(-len(flat)//cols)))
    for i, f in enumerate(flat): W.paste(Image.open(f).convert("RGB"), (px*(i % cols), px*(i//cols)))
    W.save(O + "look.png"); print(W.size)
