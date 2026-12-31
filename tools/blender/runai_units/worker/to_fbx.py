"""to_fbx.py - the Runai's Worker as the FBX Unity gets.

    blender -b --factory-startup -P to_fbx.py -- <work folder> <file.fbx>

Two weights under one skeleton (RunaiWorker_LOD0, _LOD1), two places for a material each (RunaiWorker, RunaiWorkerCloth),
the Alanthor's four clips and his own Attack (sling.py). What the exporter is told is what the other foot units' is told
(riders_and_workers/to_fbx.py), so that the file's axes are the unit's: Y up, ahead +Z."""
import math,os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Vector
from bpy_extras import anim_utils
import base,moves
def mesh(name,parts,bones,mats):
    """parts: [(which material, pos, nrm, uv, w, idx)]"""
    n=np.cumsum([0]+[len(p[1]) for p in parts]);pos,nrm,uv,w=[np.concatenate([p[k] for p in parts]) for k in(1,2,3,4)];idx=np.concatenate([p[5]+n[i] for i,p in enumerate(parts)]);mi=np.concatenate([np.full(len(p[5]),p[0]) for p in parts])
    o=np.argsort(mi,kind="stable");idx,mi=idx[o],mi[o];me=bpy.data.meshes.new(name);me.from_pydata(pos.tolist(),[],idx.tolist())
    for m in mats:me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    assert len(me.polygons)==len(idx);me.polygons.foreach_set("material_index",mi.astype(np.int32));l=me.uv_layers.new(name="UVMap");v=np.empty(len(me.loops),np.int32);me.loops.foreach_get("vertex_index",v);l.data.foreach_set("uv",uv[v].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth",[True]*len(me.polygons));me.normals_split_custom_set_from_vertices((nrm/np.maximum(np.linalg.norm(nrm,axis=1,keepdims=True),1e-9)).tolist());me.update();ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob)
    for i,b in enumerate(bones):
        g=ob.vertex_groups.new(name=b);x=np.round(w[:,i],4)
        for u in np.unique(x[x>1e-4]):g.add(np.where(x==u)[0].tolist(),float(u),"REPLACE")
    return ob
def armature(name,bones,parent,heads):
    ar=bpy.data.armatures.new(name);ob=bpy.data.objects.new(name,ar);bpy.context.scene.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;ob.select_set(True);bpy.ops.object.mode_set(mode="EDIT");eb={}
    for i,b in enumerate(bones):
        e=ar.edit_bones.new(b);k=[np.linalg.norm(heads[c]-heads[i]) for c,p in enumerate(parent) if p==i];L=float(np.clip(min(k) if k else .08,.02,.3));e.head=Vector(heads[i]);e.tail=Vector(heads[i])+Vector((0,L,0));e.roll=0.;e.use_connect=False
        if parent[i]>=0:e.parent=eb[parent[i]]
        eb[i]=e
    bpy.ops.object.mode_set(mode="OBJECT")
    for b in ob.pose.bones:b.rotation_mode="QUATERNION"
    m=max(np.abs(np.array(b.matrix_local)[:3,:3]-np.eye(3)).max() for b in ar.bones);assert m<1e-5,("a bone is turned at rest",m);return ob
def action(ob,bones,name,q,l,k):
    q=q.copy()
    for f in range(1,len(q)):m=(q[f]*q[f-1]).sum(-1)<0;q[f][m]*=-1
    act=bpy.data.actions.new(name);act.use_fake_user=True;ob.animation_data_create();ob.animation_data.action=act;slot=act.slots.new(id_type="OBJECT",name=ob.name);ob.animation_data.action_slot=slot;bag=anim_utils.action_ensure_channelbag_for_slot(act,slot);fr=np.arange(len(q),dtype=np.float32)
    for i,b in enumerate(bones):
        for path,val in((f'pose.bones["{b}"].rotation_quaternion',q[:,i]),(f'pose.bones["{b}"].location',l[:,i]),(f'pose.bones["{b}"].scale',np.repeat(k[:,i:i+1],3,1))):
            for c in range(val.shape[1]):fc=bag.fcurves.new(path,index=c);fc.keyframe_points.add(len(fr));fc.keyframe_points.foreach_set("co",np.stack([fr,val[:,c].astype(np.float32)],1).ravel());fc.keyframe_points.foreach_set("interpolation",[1]*len(fr));fc.update()
    act.use_frame_range=True;act.frame_start=0;act.frame_end=len(q)-1;return act
def main(work,path):
    name=os.path.splitext(os.path.basename(path))[0];D=np.load(work+"/model.npz");U=np.load(work+"/uvs.npz");C=np.load(work+"/clips.npz");bones=[str(b) for b in C["bones"]];parent=[int(p) for p in C["parent"]];heads=C["head"];nb=len(D["bones"])
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.render.fps=30;sc.render.fps_base=1.;sc.unit_settings.system="METRIC";sc.unit_settings.scale_length=1.;ob=armature("Worker",bones,parent,heads);ob.rotation_euler=(math.pi/2,0,0)
    for l in(0,1):
        parts=[]
        for n in[k[2:-4] for k in D.files if k.startswith(f"{l}/") and k.endswith("/pos")]:
            g=lambda a:D[f"{l}/{n}/{a}"];w=g("w");w=np.concatenate([w,np.zeros((len(w),len(bones)-w.shape[1]))],1) if w.shape[1]<len(bones) else w;parts.append((0 if str(g("sheet"))=="body" else 1,g("pos"),g("nrm"),U[f"{l}/{n}"],w,g("idx")))
        if f"sling{l}/pos" in C.files:parts.append((1,*[C[f"sling{l}/{a}"] for a in("pos","nrm","uv","w","idx")]))
        m=mesh(f"{name}_LOD{l}",parts,bones,[name,name+"Cloth"]);m.parent=ob;md=m.modifiers.new("Armature","ARMATURE");md.object=ob;print(m.name,len(m.data.polygons),"triangles",len(m.data.vertices),"corners")
    n=0
    for t in("Idle","Run","Build","Death","Attack"):
        if t+"_q" not in C.files:continue
        q,l=C[t+"_q"],C[t+"_l"];k=C[t+"_k"] if t+"_k" in C.files else np.ones(l.shape[:2]);action(ob,bones,t,q,l,k);n=max(n,len(q));print(t,len(q),"pictures")
    sc.frame_start=0;sc.frame_end=n;ob.animation_data.action=None
    for b in ob.pose.bones:b.rotation_quaternion=(1,0,0,0);b.location=(0,0,0);b.scale=(1,1,1)
    os.makedirs(os.path.dirname(path),exist_ok=True);bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={"ARMATURE","MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="OFF",use_mesh_modifiers=False,add_leaf_bones=False,primary_bone_axis="Y",secondary_bone_axis="X",use_armature_deform_only=False,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_force_startend_keying=True,bake_anim_step=1.,bake_anim_simplify_factor=0.,colors_type="NONE",use_custom_props=False,path_mode="STRIP",embed_textures=False)
if __name__=="__main__":a=sys.argv[sys.argv.index("--")+1:];main(a[0],os.path.abspath(a[1]))
