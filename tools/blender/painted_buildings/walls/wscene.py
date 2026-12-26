"""The wall's pieces as Blender objects, in the place of heavy5 for scene9. usage: wscene.py <piece>[,<piece>] writes data_heavy/geo/A_<piece>1"""
import sys
sys.path[:0] = [p for p in ("<work>/walls", "<work>/shapes") if p not in sys.path]; sys.path += [p for p in ("<work>/heavy", "<work>/age0") if p not in sys.path]
import bpy, wkit, al_walls, al_tower, fort, kit_fe, scene9
def scene_(k, st, L): wkit.H5.cnt.clear(); col = bpy.data.collections.new(f"{k} {st} {L}"); bpy.context.scene.collection.children.link(col); wkit.begin(col); kit_fe.RW.seed(101); fort.MOVE.clear(); fort.FX.clear(); al_walls.SET[st](); return col
_ME = sys.modules[__name__]; scene9._K[:] = ["wl", _ME]; scene9._kit = lambda st: _ME; scene9.LIM.update({k: (v["hx"], v["hy"]) for k, v in al_walls.INFO.items()})
if __name__ == "__main__":
    import time, dump5; dump5.OUT = scene9.HG; dump5.scene = scene9.scene
    for n in sys.argv[1].split(","): t = time.time(); print(n, *dump5.dump("A", n, 1), round(time.time()-t, 1), "s", flush=True)
