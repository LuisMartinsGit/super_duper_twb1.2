import paths
from unit import *
import bpy
A=np.array
U=paths.ALANTHOR
F={"Spearman":U+"Garrison/Units/Spearman/Art/Spearman","Swordsman":U+"Garrison/Units/Swordsman/Art/Swordsman","Archer":U+"ArcheryRange/Units/Archer/Art/Archer","Scout":U+"Fortress/Units/Scout/Art/ScoutAlanthor"}
def bodies(n):
    """Every body of a soldier: name -> (Mesh with bone names, bones, heads), in the page's axes."""
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=F[n]+".fbx",use_anim=False);arm=[o for o in bpy.data.objects if o.type=="ARMATURE"][0];bones=[b.name for b in arm.data.bones];T=lambda p:np.stack([p[...,0],p[...,2],-p[...,1]],-1);head=T(A([(arm.matrix_world@b.head_local)[:] for b in arm.data.bones]));out={}
    for o in bpy.data.objects:
        if o.type!="MESH":continue
        me=o.data;me.calc_loop_triangles();uvl=me.uv_layers.active.data;cn=me.corner_normals;gn=[g.name for g in o.vertex_groups];M=A(o.matrix_world);loops=A([l for t in me.loop_triangles for l in t.loops]);vi=A([l.vertex_index for l in me.loops])[loops];co=A([v.co[:] for v in me.vertices]);co=T(co@M[:3,:3].T+M[:3,3]);nr=T(A([cn[l].vector[:] for l in loops])@M[:3,:3].T);uv=A([uvl[l].uv[:] for l in loops])
        ji=np.zeros((len(co),4),int);jw=np.zeros((len(co),4))
        for v in me.vertices:
            g=sorted(((x.weight,x.group) for x in v.groups),reverse=True)[:4]
            for k,(w,i) in enumerate(g):ji[v.index,k]=bones.index(gn[i]);jw[v.index,k]=w
        jw/=np.maximum(jw.sum(1,keepdims=True),1e-9);key=np.round(np.concatenate([vi[:,None]*1.,nr*100,uv*8192],1)).astype(np.int64);_,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True)
        out[o.name]=Mesh(co[vi][first],nr[first],uv[first],ji[vi][first],jw[vi][first],inv.ravel().reshape(-1,3))
    return out,bones,head
