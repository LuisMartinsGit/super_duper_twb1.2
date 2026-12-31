"""base.py - the Alanthor's Worker taken apart: the same man is dressed again as the Runai's.

Read back out of the game's own FBX (Z up, his front towards -Y, metres): skeleton, clips and both meshes, each cut
into its pieces (head, arms, shirt, waistcoat...), every piece with its uv and its weights."""
import os
import bpy
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__))
PROJECT=os.path.abspath(os.path.join(HERE,"..","..","..",".."))
TREE=os.path.join(PROJECT,"Assets","GameData","TechTree")
ART=os.path.join(TREE,"Civs","Alanthor","Buildings","Fortress","Units","Worker","Art")
# what a piece is, by where it lies (LOD0 and LOD1 alike): name, the box its middle is in (x, y up, z ahead), its share of cloth
def _name(lo,hi,mat):
    c,s=(lo+hi)/2,hi-lo
    if mat==1:return "cap" if lo[1]>1.55 else "waistcoat"
    if lo[1]>1.6 and s[0]<.06:return "eye_L" if c[0]>0 else "eye_R"
    if lo[1]>1.4:return "head"
    if hi[2]>.5:return "hammer"
    if c[0]>.25:return "arm_L"
    if c[0]<-.25:return "arm_R"
    if hi[1]<.5:return "boot_L" if c[0]>0 else "boot_R"
    if lo[1]>1.1:return "shirt"
    if lo[2]>.05:return "apron"
    if lo[1]<.5:return "trousers"
    return "belt" if s[1]<.135 and s[2]>.26 else "waistband"
class Piece:
    """tris over their own vertices: pos (n,3) Y up, nrm, uv, w (n,bones), idx (t,3)"""
    def __init__(s,pos,nrm,uv,w,idx,name=""):s.pos,s.nrm,s.uv,s.w,s.idx,s.name=pos,nrm,uv,w,idx,name
def load(path=None):
    """(armature object, bones, {lod: {piece name: Piece}})"""
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=path or os.path.join(ART,"Worker.fbx"))
    arm=next(o for o in bpy.data.objects if o.type=="ARMATURE");bones=[b.name for b in arm.data.bones];out={}
    for o in [o for o in bpy.data.objects if o.type=="MESH"]:
        me=o.data;me.calc_loop_triangles();nl=len(me.loops);n=len(me.vertices)
        co=np.empty(n*3,np.float32);me.vertices.foreach_get("co",co);co=co.reshape(-1,3).astype(float)
        lv=np.empty(nl,np.int32);me.loops.foreach_get("vertex_index",lv);nr=np.empty(nl*3,np.float32);me.corner_normals.foreach_get("vector",nr);nr=nr.reshape(-1,3)
        uv=np.empty(nl*2,np.float32);me.uv_layers[0].data.foreach_get("uv",uv);uv=uv.reshape(-1,2)
        tl=np.array([t.loops[:] for t in me.loop_triangles]);tm=np.array([t.material_index for t in me.loop_triangles])
        W=np.zeros((n,len(bones)));gi=[bones.index(g.name) for g in o.vertex_groups]
        for v in me.vertices:
            for g in v.groups:W[v.index,gi[g.group]]=g.weight
        # one vertex for each corner that differs
        key=np.concatenate([lv[:,None],np.round(nr*500),np.round(uv*8192)],1);_,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);inv=inv.ravel()
        pos,nrm,uvs,w=co[lv[first]],nr[first].astype(float),uv[first].astype(float),W[lv[first]];idx=inv[tl]
        # pieces: what hangs together by place
        _,place=np.unique(np.round(pos,4),axis=0,return_inverse=True);place=place.ravel();par=np.arange(place.max()+1)
        def root(a):
            while par[a]!=a:par[a]=par[par[a]];a=par[a]
            return a
        for t in place[idx]:
            a=root(t[0])
            for b in t[1:]:par[root(b)]=a
        r=np.array([root(p) for p in place[idx[:,0]]]);lod={}
        for q in np.unique(r):
            f=idx[r==q];u,i=np.unique(f,return_inverse=True);p=Piece(pos[u],nrm[u],uvs[u],w[u],i.reshape(-1,3));k=_name(p.pos.min(0),p.pos.max(0),tm[r==q][0]);p.name=k
            if len(f)<8:continue
            if k in lod:raise RuntimeError(f"two pieces called {k}: {p.pos.min(0)} {p.pos.max(0)}")
            lod[k]=p
        out[o.name[-4:]]=lod
    return arm,bones,out
def world(p):return np.stack([p[...,0],-p[...,2],p[...,1]],-1)          # Y up, ahead +Z -> Z up, ahead -Y
def back(p):return np.stack([p[...,0],p[...,2],-p[...,1]],-1)
if __name__=="__main__":
    arm,bones,L=load()
    for k,v in L.items():
        for n,p in v.items():print(k,n,len(p.idx),p.pos.min(0).round(3),p.pos.max(0).round(3))
