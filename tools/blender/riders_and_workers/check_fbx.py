"""check_fbx.py <out folder> - reads the files make.py wrote back in and lays every clip over the source."""
import sys
import bpy
from looks import *
import tailor,ragged,w_fall,l_fall,r_fall
from dress import slim
OUT=sys.argv[1]+"/Assets/GameData/TechTree/";G=OUT+"Civs/Alanthor/Buildings/"
def scale_of(p):
    import re
    from io_scene_fbx import parse_fbx
    root,ver=parse_fbx.parse(p);out={}
    def walk(e,d=0):
        if e.id==b"P" and e.props and e.props[0] in(b"UnitScaleFactor",b"UpAxis",b"FrontAxis",b"CoordAxis",b"UpAxisSign",b"FrontAxisSign",b"CoordAxisSign",b"TimeMode"):out[e.props[0].decode()]=e.props[4]
        for c in e.elems:
            if d<3:walk(c,d+1)
    walk(root);return out
def check(path,u,objs,clips):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path,use_anim=True);sc=bpy.context.scene;arm=[o for o in sc.objects if o.type=="ARMATURE"][0]
    bpy.context.view_layer.objects.active=arm;bpy.ops.object.mode_set(mode="EDIT")       # Blender joins a bone to its parent when it reads the file, and then it cannot move
    for b in arm.data.edit_bones:b.use_connect=False
    bpy.ops.object.mode_set(mode="OBJECT");print(path.split("/")[-1],scale_of(path),"takes",sorted(a.name for a in bpy.data.actions),"objects",sorted(o.name for o in sc.objects))
    for a in bpy.data.actions:
        k=a.name.split("|")[-1];
        if k not in clips:print("   unknown take",a.name);continue
        c=clips[k];arm.animation_data_create();arm.animation_data.action=a
        if a.slots:arm.animation_data.action_slot=a.slots[0]
        n=c.n+(1 if c.loop else 0);err=0
        for f in (0,c.n//3,c.n-1,n-1):
            sc.frame_set(f+int(a.frame_range[0]));dg=bpy.context.evaluated_depsgraph_get()
            for name,parts in objs.items():
                o=sc.objects[name].evaluated_get(dg);me=o.to_mesh();v=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get("co",v);M=A(o.matrix_world);v=v.reshape(-1,3)@M[:3,:3].T+M[:3,3];v=np.stack([v[:,0],v[:,2],-v[:,1]],1)
                want=u.skinned(c,[f%c.n],Mesh.join(*[m for _,m in parts]) if len(parts)>1 else parts[0][1])[0];assert len(v)==len(want),(len(v),len(want));err=max(err,np.abs(v-want).max());o.to_mesh_clear()
        print(f"   {k}: pictures {a.frame_range[1]-a.frame_range[0]+1:.0f} of {n}, largest error {err*1000:.2f} mm")
for path,mod,name in((G+"Fortress/Units/Worker/Art/Worker.fbx",tailor,"Worker"),(OUT+"Age0/Buildings/Fortress/Units/Worker/Art/WorkerRagged.fbx",ragged,"WorkerRagged")):
    w,_=mod.dressed(lambda *a:None);w.clips["fall"]=w_fall.worker_fall(w);slim(w);check(path,w,{"Body":[(name,w.mesh)]},{"Idle":w.clips["idle"],"Run":w.clips["move"],"Build":w.clips["mine"],"Death":w.clips["fall"]})
l=Unit(ART+"litharch.json");l.clips["fall"]=l_fall.litharch_fall(l);check(G+"TempleOfRidan/Units/Litharch/Art/Litharch.fbx",l,{"Body":[("Litharch",l.mesh)]},{"Idle":l.clips["idle"],"Run":l.clips["move"],"Heal":l.clips["heal"],"Attack":l.clips["strike"],"Death":l.clips["fall"]})
for n,drop in (("outrider",[0,1,2,4,8,18]),("cataphract",[0,2,3,14,1,6,7,13,18])):
    import to_sheets as TS
    u,p=load(n);b=u.mesh.only(~np.isin(p,drop));m=SH.read(ART+n+"_m.webp");main,dyed=TS.split(b,m[...,0]);u.clips["fall"]=r_fall.fall(u,lambda *a:None);N=n.capitalize();clips={"Idle":u.clips["idle"],"Run":u.clips["move"],"Attack":u.clips["strike"],"Death":u.clips["fall"]}
    if "charge" in u.clips:clips["Charge"]=u.clips["charge"]
    check(G+f"RoyalStable/Units/{N}/Art/{N}.fbx",u,{"Body":[(N,main),(N+"Cloth",dyed)]},clips)
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=G+f"RoyalStable/Units/{N}/Art/{N}_Lances.fbx")
    for o in bpy.context.scene.objects:v=A([o.matrix_world@x.co for x in o.data.vertices]);print("   ",o.name,[m.name for m in o.data.materials],"box",v.min(0).round(2),v.max(0).round(2),"rot",tuple(round(x,3) for x in o.rotation_euler),"scale",tuple(o.scale))
