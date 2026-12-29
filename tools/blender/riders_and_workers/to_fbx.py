"""to_fbx.py - a unit as an FBX for Unity (Blender 5.1's exporter).

The bones have no turn of their own at rest and the file's axes are the unit's (Y up, +Z ahead), so what is made in the
frame of a bone hangs from it as it is. A clip is a take of its name; one that runs round ends with its first picture."""
import math, os
import bpy
import numpy as np
from mathutils import Quaternion, Vector
from bpy_extras import anim_utils
from unit import *
UP=(math.pi/2,0,0)
def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;sc.render.fps=30;sc.render.fps_base=1.;sc.unit_settings.system="METRIC";sc.unit_settings.scale_length=1.
def mesh(name,parts,bones=None):
    """parts: [(material, Mesh)]: one object, a place for every material, in that order."""
    me=bpy.data.meshes.new(name);ms=[m for _,m in parts];a=Mesh.join(*ms) if len(ms)>1 else ms[0];me.from_pydata(a.pos.tolist(),[],a.idx.tolist())
    for n,_ in parts:me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
    me.polygons.foreach_set("material_index",np.concatenate([np.full(len(m.idx),i) for i,m in enumerate(ms)]).astype(np.int32));uv=me.uv_layers.new(name="UVMap");loops=np.empty(len(me.loops),np.int32);me.loops.foreach_get("vertex_index",loops);uv.data.foreach_set("uv",a.uv[loops].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth",[True]*len(me.polygons));assert len(me.polygons)==len(a.idx);me.normals_split_custom_set_from_vertices(a.nrm.tolist());me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob)
    if bones:
        g=[ob.vertex_groups.new(name=b) for b in bones]
        for i in range(len(bones)):
            w=(a.jw*(a.ji==i)).sum(1)
            for v in np.unique(np.round(w[w>1e-4],4)):g[i].add(np.where(np.round(w,4)==v)[0].tolist(),float(v),"REPLACE")
    return ob
def armature(u):
    ar=bpy.data.armatures.new(u.name.capitalize());ob=bpy.data.objects.new(u.name.capitalize(),ar);bpy.context.scene.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;ob.select_set(True);bpy.ops.object.mode_set(mode="EDIT");eb={}
    for i,b in enumerate(u.bones):
        e=ar.edit_bones.new(b);k=[np.linalg.norm(u.head[c]-u.head[i]) for c in u.children(i)];L=float(np.clip(min(k) if k else .08,.02,.3));e.head=Vector(u.head[i]);e.tail=Vector(u.head[i])+Vector((0,L,0));e.roll=0.;e.use_connect=False
        if u.parent[i]>=0:e.parent=eb[u.parent[i]]
        eb[i]=e
    bpy.ops.object.mode_set(mode="OBJECT")
    for b in ob.pose.bones:b.rotation_mode="QUATERNION"
    m=max(np.abs(np.array(b.matrix_local)[:3,:3]-np.eye(3)).max() for b in ar.bones);assert m<1e-5,("a bone is turned at rest",m);return ob
def action(ob,u,name,c):
    q,l=c.q.copy(),c.l.copy()
    if c.loop:q=np.concatenate([q,q[:1]]);l=np.concatenate([l,l[:1]])
    for f in range(1,len(q)):m=(q[f]*q[f-1]).sum(-1)<0;q[f][m]*=-1
    act=bpy.data.actions.new(name);act.use_fake_user=True;ob.animation_data_create();ob.animation_data.action=act;slot=act.slots.new(id_type="OBJECT",name=ob.name);ob.animation_data.action_slot=slot;bag=anim_utils.action_ensure_channelbag_for_slot(act,slot);fr=np.arange(len(q),dtype=np.float32)
    for i,b in enumerate(u.bones):
        for path,val in((f'pose.bones["{b}"].rotation_quaternion',q[:,i][:,[3,0,1,2]]),(f'pose.bones["{b}"].location',l[:,i])):
            for k in range(val.shape[1]):fc=bag.fcurves.new(path,index=k);fc.keyframe_points.add(len(fr));fc.keyframe_points.foreach_set("co",np.stack([fr,val[:,k].astype(np.float32)],1).ravel());fc.keyframe_points.foreach_set("interpolation",[1]*len(fr));fc.update()
    act.use_frame_range=True;act.frame_start=0;act.frame_end=len(q)-1;return act
def save(path,anim):
    os.makedirs(os.path.dirname(path),exist_ok=True);bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={"ARMATURE","MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=False,apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="OFF",use_mesh_modifiers=False,add_leaf_bones=False,primary_bone_axis="Y",secondary_bone_axis="X",use_armature_deform_only=False,bake_anim=anim,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=anim,bake_anim_force_startend_keying=True,bake_anim_step=1.,bake_anim_simplify_factor=0.,colors_type="NONE",use_custom_props=False,path_mode="STRIP",embed_textures=False)
def skinned(path,u,objects,clips):
    """objects: {name: [(material, Mesh)]}; clips: {take: Clip}."""
    fresh();ob=armature(u);ob.rotation_euler=UP
    for n,parts in objects.items():
        m=mesh(n,parts,u.bones);m.parent=ob;md=m.modifiers.new("Armature","ARMATURE");md.object=ob
    for n,c in clips.items():action(ob,u,n,c)
    sc=bpy.context.scene;sc.frame_start=0;sc.frame_end=max(c.n for c in clips.values());ob.animation_data.action=None
    for b in ob.pose.bones:b.rotation_quaternion=(1,0,0,0);b.location=(0,0,0)
    save(path,True)
def plain(path,objects,origin):
    """What hangs from a bone, in the bone's own frame."""
    fresh()
    for n,parts in objects.items():
        o=[(k,m.copy()) for k,m in parts]
        for _,m in o:m.pos=m.pos-np.asarray(origin)
        mesh(n,o).rotation_euler=UP
    save(path,False)
