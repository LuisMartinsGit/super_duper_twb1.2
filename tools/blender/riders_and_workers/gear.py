"""gear.py - the riders' upgrades, piece by piece: lances by the stable's lance techs, barding by its barding techs,
armour by its level. Every look is a list of (sheet, mesh); sheets: Outrider, OutriderCloth, Cataphract, CataphractCloth,
Weapons (the soldiers' own), Mail."""
import paths
from riders import *
import bpy
SPEARS=paths.ALANTHOR+"Garrison/Units/Spearman/Art/Spearman_Weapons.fbx"
def spears():
    """The heads of the infantry's spears, tiers 0 to 3: along +Y, the shaft's end at 0."""
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=SPEARS);out={}
    for o in bpy.data.objects:
        if o.type!="MESH":continue
        me=o.data;me.calc_loop_triangles();uvl=me.uv_layers.active.data;n=me.corner_normals;pos,nrm,uv,idx=[],[],[],[]
        for t in me.loop_triangles:
            for l in t.loops:pos.append(o.matrix_world@me.loops[l].vertex_index.__class__(0) if False else me.vertices[me.loops[l].vertex_index].co[:]);nrm.append(n[l].vector[:]);uv.append(uvl[l].uv[:])
        pos=A(pos,float);M=A(o.matrix_world)[:3,:3];pos=pos@M.T+A(o.matrix_world)[:3,3];nrm=A(nrm,float)@np.linalg.inv(M);nrm/=np.linalg.norm(nrm,axis=1,keepdims=True)
        key=np.round(np.concatenate([pos/1e-5,nrm*200,A(uv)*8192],1)).astype(np.int64);_,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True)
        m=Mesh(pos[first],nrm[first],A(uv)[first],np.zeros((len(first),4),int),np.tile([1.,0,0,0],(len(first),1)),inv.ravel().reshape(-1,3));p=m.parts()
        keep=[k for k in range(p.max()+1) if m.pos[p==k][:,2].min()>.75];h=m.only(np.isin(p,keep));t=int(o.name[-1])
        # from Z along the shaft to Y along it: (x, y, z) -> (x, z, -y)
        z0=1.085;h.pos=np.stack([h.pos[:,0],h.pos[:,2]-z0,-h.pos[:,1]],1);h.nrm=np.stack([h.nrm[:,0],h.nrm[:,2],-h.nrm[:,1]],1);out[t]=h
    return out
def along(m):
    c=m.pos.mean(0);d=np.linalg.svd(m.pos-c)[2][0];return c,d
def set_on(h,end,axis,scale,turn=0.):
    """A head (along +Y) on the end of a shaft."""
    o=h.copy();q=qmul(qfromto([0,1,0],axis),qaxis([0,1,0],turn));o.pos=qrot(np.tile(q,(len(h.pos),1)),h.pos*scale)+end;o.nrm=qrot(np.tile(q,(len(h.nrm),1)),h.nrm);return o
def stiff(m,u):o=bound(m,u,"weapon");return o
def outrider_lances(O,op,C,cp,S):
    shaft=pick(O,op,[4,8,18]);c,d=along(pick(O,op,[4]));d=d if d[1]>0 else -d;t=(O.mesh.pos[op==4]-c)@d;end=c+d*t.max();r=np.linalg.norm((O.mesh.pos[op==4]-c)-t[:,None]*d,axis=1).max();ring=pick(O,op,[2]);out=[]
    for k in (0,1):out.append([("Outrider",Mesh.join(shaft,ring)),("Weapons",set_on(S[k],end-d*.02,d,r/.0185*1.06,90))])
    out.append([("Outrider",Mesh.join(shaft,ring,pick(O,op,[0,1])))])
    # the crystal head of the Cataphract's lance
    hc,hd=along(pick(C,cp,[3]));hd=hd if hd[1]>0 else -hd;ht=(C.mesh.pos[cp==3]-hc)@hd;ce=hc+hd*ht.max();h=pick(C,cp,[0,2]);rc=np.linalg.norm((C.mesh.pos[cp==2]-hc)-((C.mesh.pos[cp==2]-hc)@hd)[:,None]*hd,axis=1).min();q=qfromto(hd,d);s=1.0
    h.pos=qrot(np.tile(q,(len(h.pos),1)),(h.pos-ce)*s)+end+d*.0;h.nrm=qrot(np.tile(q,(len(h.nrm),1)),h.nrm);out.append([("Outrider",Mesh.join(shaft,ring)),("Cataphract",h)])
    return [[(n,stiff(m,O)) for n,m in l] for l in out],end,d,r
def cataphract_lances(O,op,C,cp,S,oend,od,orad):
    shaft=pick(C,cp,[3,14,1,6,7,13,18]);c,d=along(pick(C,cp,[3]));d=d if d[1]>0 else -d;P=C.mesh.pos[cp==3];t=(P-c)@d;end=c+d*t.max();top=t>t.max()-.05;r=np.linalg.norm((P-c)-t[:,None]*d,axis=1)[top].max();out=[]
    for k in (0,1):out.append([("Cataphract",shaft),("Weapons",set_on(S[k],end-d*.02,d,max(1.45,r/.0185*1.06),90))])
    h=pick(O,op,[0,1]);q=qfromto(od,d);s=1.22;h.pos=qrot(np.tile(q,(len(h.pos),1)),(h.pos-oend)*s)+end;h.nrm=qrot(np.tile(q,(len(h.nrm),1)),h.nrm);out.append([("Cataphract",shaft),("Outrider",h)])
    out.append([("Cataphract",Mesh.join(shaft,pick(C,cp,[0,2])))]);return [[(n,stiff(m,C)) for n,m in l] for l in out]
def mail(u,horse,bones,low,high,out=.016):
    """Mail over the horse's neck: its own skin between two planes, a little larger."""
    m=clipped(clipped(horse,low),high);j=m.ji[np.arange(len(m.ji)),m.jw.argmax(1)];leg=np.isin(j,[i for i,b in enumerate(u.bones) if b.startswith(("fscap","fhum","farm","head"))]);m.idx=m.idx[~leg[m.idx].all(1)];m=m.only(np.ones(len(m.pos),bool))
    k=np.round(m.pos/1e-4).astype(np.int64);_,g=np.unique(k,axis=0,return_inverse=True);g=g.ravel();N=np.zeros((g.max()+1,3));fn=np.cross(m.pos[m.idx[:,1]]-m.pos[m.idx[:,0]],m.pos[m.idx[:,2]]-m.pos[m.idx[:,0]]);np.add.at(N,g[m.idx].ravel(),np.repeat(fn,3,0));N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-9);n=N[g];m.pos=m.pos+n*out;m.nrm=n;return m
def rolled(m,axis,centre,tile=.17):
    """Puts a pattern round an axis: metres round it and along it, over the size of a tile."""
    axis=A(axis,float)/np.linalg.norm(axis);c=A(centre,float);x=np.cross(axis,[1.,0,0]);x/=np.linalg.norm(x);y=np.cross(axis,x);r=m.pos-c;a=np.arctan2(r@y,r@x);l=r@axis;rad=np.hypot(r@x,r@y).mean()
    f=m.idx;aa=a[f];wrap=(aa.max(1)-aa.min(1))>np.pi;pos,nrm,ji,jw,uv,idx=[m.pos],[m.nrm],[m.ji],[m.jw],[np.stack([a*rad,l],1)],f.copy();n=len(m.pos)
    for i in np.where(wrap)[0]:
        for k in range(3):
            v=f[i,k]
            if a[v]<0:pos.append(m.pos[v:v+1]);nrm.append(m.nrm[v:v+1]);ji.append(m.ji[v:v+1]);jw.append(m.jw[v:v+1]);uv.append(A([[(a[v]+2*np.pi)*rad,l[v]]]));idx[i,k]=n;n+=1
    return Mesh(np.concatenate(pos),np.concatenate(nrm),np.concatenate(uv)/tile,np.concatenate(ji),np.concatenate(jw),idx)
