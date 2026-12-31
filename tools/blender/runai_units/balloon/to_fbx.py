"""to_fbx.py - the Runai's scouting balloon as the FBX Unity gets.

    blender -b --factory-startup -P to_fbx.py -- <work folder> <file.fbx>

Three objects, Basket, Envelope (standing at its mouth) and Rope, with a place each for the materials ScoutBalloon and
SunStone. What the exporter is told is what the Worker's is told (worker/to_fbx.py): Y up, ahead +Z."""
import math,os,sys
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE)
import bpy
import numpy as np
import balloon as B
def mesh(name,D,keys):
    mats=sorted({str(D[k+"mat"]) for k in keys});pos,nrm,uv=[np.concatenate([D[k+a] for k in keys]) for a in("pos","nrm","uv")];n=np.cumsum([0]+[len(D[k+"pos"]) for k in keys]);idx=np.concatenate([D[k+"idx"]+n[i] for i,k in enumerate(keys)]);mi=np.concatenate([np.full(len(D[k+"idx"]),mats.index(str(D[k+"mat"]))) for k in keys])
    o=np.argsort(mi,kind="stable");idx,mi=idx[o],mi[o];me=bpy.data.meshes.new(name);me.from_pydata(pos.tolist(),[],idx.tolist())
    for m in mats:me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    assert len(me.polygons)==len(idx);me.polygons.foreach_set("material_index",mi.astype(np.int32));l=me.uv_layers.new(name="UVMap");v=np.empty(len(me.loops),np.int32);me.loops.foreach_get("vertex_index",v);l.data.foreach_set("uv",uv[v].astype(np.float32).ravel());me.polygons.foreach_set("use_smooth",[True]*len(me.polygons));me.normals_split_custom_set_from_vertices((nrm/np.maximum(np.linalg.norm(nrm,axis=1,keepdims=True),1e-9)).tolist());me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob);ob.rotation_euler=(math.pi/2,0,0);print(name,len(idx),"triangles",mats);return ob
def main(work,path):
    D=np.load(work+"/balloon.npz");bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.unit_settings.system="METRIC";sc.unit_settings.scale_length=1.;keys=sorted({k[:k.rindex("/")+1] for k in D.files if k.endswith("/pos")})
    for obj in("Basket","Envelope","Rope"):
        ob=mesh(obj,D,[k for k in keys if str(D[k+"obj"])==obj])
        if obj=="Envelope":ob.location=(0,0,B.MOUTH)
    os.makedirs(os.path.dirname(path),exist_ok=True);bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="OFF",use_mesh_modifiers=False,bake_anim=False,colors_type="NONE",use_custom_props=False,path_mode="STRIP",embed_textures=False)
if __name__=="__main__":a=sys.argv[sys.argv.index("--")+1:];main(a[0],os.path.abspath(a[1]))
