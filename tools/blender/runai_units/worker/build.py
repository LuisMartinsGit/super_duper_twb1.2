"""build.py - the Runai's Worker: the Alanthor's man in the clothes of the desert, fine and light.

    blender -b --factory-startup -P build.py -- <work folder>

Leaves model.npz in the work folder: for every part its light shape at both weights, its uv, its weights, and the fine
shape it was taken from with how open to the sky every place of that is; paint.py reads its bumps and shades from there.
A strip's uv runs over its fine grid from 0 to 1, so that both know where they are on each other. The hung cloth is kept
there too (hung.npz): delete it to hang it anew."""
import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import base,cloth,wound,moves
from cloth import net,normals,smooth,welded
class Part:
    """One piece of him. sheet: 'body' or 'cloth' (what the player's colour dyes). uv in metres where fresh, in the old sheet's places where not."""
    def __init__(s,name,sheet,pos,idx,uv,w,nrm=None,fresh=True,fine=None,shared=None):
        s.name,s.sheet,s.pos,s.idx,s.uv,s.w,s.fresh,s.fine=name,sheet,np.asarray(pos,float),np.asarray(idx,int),np.asarray(uv,float),np.asarray(w,float),fresh,fine
        s.nrm=np.asarray(nrm,float) if nrm is not None else soft(s.pos,s.idx);s.shared=np.zeros(len(s.idx),bool) if shared is None else shared
def soft(p,f):
    """Normals that run over seams of the uv: corners at one place are one, unless they look opposite ways."""
    n=normals(p,f);_,g=np.unique(np.round(p*5e3).astype(int),axis=0,return_inverse=True);g=g.ravel();t=np.zeros((g.max()+1,3));fn=np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]])
    a=np.zeros_like(p);[np.add.at(a,f[:,i],fn) for i in range(3)];np.add.at(t,g,a);m=t[g];l=np.linalg.norm(m,axis=1,keepdims=True);m=np.where(l>1e-9,m/np.maximum(l,1e-9),n);return np.where(((m*n).sum(1)<.2)[:,None],n,m)
def outward(p,f,centre):
    """Faces turned so that they look away from the centre line."""
    c=p[f].mean(1);n=np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]]);return f if (n*(c-centre)).sum()>0 else f[:,::-1]
def closed(pos,idx,uv,most=12):
    """What small holes a piece has, closed; every new face takes one colour. Gives the faces to add and the corners to add (which old corner each is, and its uv)."""
    _,w=np.unique(np.round(pos,4),axis=0,return_inverse=True);w=w.ravel();f=w[idx];d={}
    for t in f:
        for a,b in((t[0],t[1]),(t[1],t[2]),(t[2],t[0])):d[(a,b)]=d.get((a,b),0)+1
    nxt={}
    for (a,b),n in d.items():
        if (b,a) not in d and a!=b:nxt.setdefault(b,[]).append(a)      # the hole runs the other way round
    first={};[first.setdefault(k,i) for i,k in enumerate(w)];new,like,at=[],[],[]
    while nxt:
        a=next(iter(nxt));loop=[a]
        while True:
            l=nxt.get(loop[-1])
            if not l:break
            b=l.pop()
            if not l:nxt.pop(loop[-1])
            if b==loop[0]:break
            loop.append(b)
        if 3<=len(loop)<=most:
            c=[first[k] for k in loop];base=len(pos)+len(like);like+=c;at+=[uv[c[0]]+np.array([np.cos(i),np.sin(i)])*6e-4 for i in range(len(c))];new+=[[base,base+i,base+i+1] for i in range(1,len(c)-1)]
    return np.array(new,int).reshape(-1,3),np.array(like,int),np.array(at).reshape(-1,2)
def near(src_p,src_f,src_w,p):
    """Weights of the nearest place on another piece."""
    t=BVHTree.FromPolygons(src_p.tolist(),src_f.tolist());o=np.zeros((len(p),src_w.shape[1]))
    for i,q in enumerate(p):
        h,_,k,_=t.find_nearest(Vector(q));a,b,c=src_p[src_f[k]];m=np.stack([b-a,c-a],1);uv=np.linalg.lstsq(m,np.array(h)-a,rcond=None)[0].clip(0,1);w=np.array([1-uv.sum(),uv[0],uv[1]]).clip(0,1);o[i]=(src_w[src_f[k]]*(w/w.sum())[:,None]).sum(0)
    return o/np.maximum(o.sum(1,keepdims=True),1e-9)
def four(w,n=4):
    """At most four bones to a corner."""
    k=np.argsort(-w,1)[:,n:];w=w.copy();np.put_along_axis(w,k,0,1);w[w<.01]=0;return w/w.sum(1,keepdims=True)
# ── the light shapes ──────────────────────────────────────────────────
def join(parts):
    P,F=[],[];n=0
    for p,f in parts:P.append(p);F.append(np.asarray(f)+n);n+=len(p)
    return np.concatenate(P),np.concatenate(F)
def skin_from(centre,tree,dirs,none):
    o=np.empty(len(dirs))
    for i,d in enumerate(dirs):
        h=tree.ray_cast(Vector(centre+d*.5),Vector(-d),.5);o[i]=.5-h[3] if h[0] is not None else none
    return o
def strip(front,cu,cv,wraps=True):
    """A light grid out of a fine one: cu columns, the rows cv names. (places, faces, uv 0..1)"""
    n,m=front.shape[:2];ku=np.round(np.linspace(0,n if wraps else n-1,cu+1 if wraps else cu)).astype(int);kv=np.asarray(cv);g=front[ku%n][:,kv];u=np.stack(np.meshgrid(ku/(n if wraps else n-1),kv/(m-1),indexing="ij"),-1);return g.reshape(-1,3),net(len(ku),len(kv)),u.reshape(-1,2)
def two_sided(nu,nv,p,thick,uv,bulge=0.):
    """A strip with a front and a back that share its edge. p (nu,nv,3), front looking out."""
    f=net(nu,nv);P=p.reshape(-1,3);n=normals(P,f);edge=np.zeros((nu,nv),bool);edge[[0,-1]]=edge[:,[0,-1]]=True;edge=edge.ravel();back=np.where(edge[:,None],P,P-n*thick);fr=np.where(edge[:,None],P,P+n*bulge)
    return np.concatenate([fr,back]),np.concatenate([f,f[:,::-1]+len(P)]),np.concatenate([uv.reshape(-1,2)]*2),n
def grid_at(q,nu,nv,ku,kv):
    """A coarser grid out of a finer one: every column and row it names."""
    return q.reshape(nu,nv,3)[np.ix_(ku,kv)]
def finer_grid(q,nu,nv,k):
    """A grid k times finer, its bends rounded."""
    g=cloth.rounds(q,net(nu,nv),1).reshape(nu,nv,3);u=np.arange((nu-1)*k+1)/k;v=np.arange((nv-1)*k+1)/k
    def along(a,x):
        n=len(a);i=np.minimum(x.astype(int),n-2);t=(x-i).reshape((-1,)+(1,)*(a.ndim-1));p=lambda j:a[np.clip(j,0,n-1)];p0,p1,p2,p3=p(i-1),p(i),p(i+1),p(i+2);return .5*(2*p1+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3)
    return np.moveaxis(along(np.moveaxis(along(g,u),1,0),v),0,1)
def build(work,log=print):
    arm,B,L=base.load();A,A1=L["LOD0"],L["LOD1"];global HEADS;HEADS=np.array([b.head_local[:] for b in arm.data.bones]);R,C=moves.read(arm);np.savez(os.path.join(work,"moves.npz"),bones=np.array(B),parent=np.array(R.parent),head=R.head,**{k+"_q":v[0] for k,v in C.items()},**{k+"_l":v[1] for k,v in C.items()})
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    kept=os.path.join(work,"hung.npz")
    if not os.path.exists(kept):
        q,f,n,inv=cloth.trousers(A["trousers"],[A["boot_L"],A["boot_R"]],A["belt"],log);T,TF=cloth.tails(q,f,[]);E,EF=cloth.ends(q,f,[(T,TF)]);np.savez(kept,q=q,f=f,n=n,inv=inv,T=T,TF=TF,E0=E[0],E1=E[1],EF=EF)
    H=np.load(kept);q,f,n,inv,T,TF,E=H["q"],H["f"],int(H["n"]),H["inv"],H["T"],H["TF"],[H["E0"],H["E1"]];hu=cloth.Hull([(q,f),(A["waistcoat"].pos,A["waistcoat"].idx),(A["waistband"].pos,A["waistband"].idx)]);out={0:[],1:[]}
    # what he keeps, with the places it has in the old sheets
    for l,S in ((0,A),(1,A1)):
        for k,p in S.items():
            if k in("cap","apron","trousers","waistband"):continue          # the last lies under the sash
            pos,idx=p.pos.copy(),p.idx
            if k[:4]=="boot":                                            # the cuff goes under the gathered trousers
                m=np.array([.124*np.sign(pos[:,0].mean()),0,-.017]);t=np.interp(pos[:,1],[.322,.345],[1,.78])[:,None];pos=np.where([[True,False,True]],m+(pos-m)*t,pos)
            if k=="belt":                                                # only its pouches: they hang from the sash, over the coat
                a=np.abs(pos);on=(a[:,0]>.1535)&(pos[:,1]<.9955)&(pos[:,2]>-.041)&(pos[:,2]<.064);idx=idx[on[idx].all(1)];pos=pos+np.sign(pos[:,:1])*[.014,0,0]-[0,.004,0]
            u,i=np.unique(idx,return_inverse=True);out[l].append(Part(k,"cloth" if k=="waistcoat" else "body",pos[u],i.reshape(-1,3),p.uv[u],four(p.w[u]),p.nrm[u],False))
    # the trousers: the old net, let out
    p0=A["trousers"];Q,QF=smooth(q,f,2);low=Q[:n][inv];nr=normals(Q,QF)[:n][inv];wT=four(p0.w);out[0].append(Part("trousers","body",low,p0.idx,p0.uv,wT,nr,False,(Q,QF)))
    p1=A1["trousers"];t=BVHTree.FromPolygons(p0.pos.tolist(),p0.idx.tolist());m,mn=np.empty_like(p1.pos),np.empty_like(p1.pos)
    for i,x in enumerate(p1.pos):
        h,_,k,_=t.find_nearest(Vector(x));tri=p0.idx[k];a,b,c=p0.pos[tri];g=np.linalg.lstsq(np.stack([b-a,c-a],1),np.array(h)-a,rcond=None)[0].clip(0,1);w=np.array([1-g.sum(),*g]).clip(0,1);w/=w.sum();m[i]=(low[tri]*w[:,None]).sum(0);mn[i]=(nr[tri]*w[:,None]).sum(0)
    out[1].append(Part("trousers","body",m,p1.idx,p1.uv,four(p1.w),mn/np.linalg.norm(mn,axis=1,keepdims=True),False))
    for l in(0,1):
        k=next(i for i,p in enumerate(out[l]) if p.name=="trousers");p=out[l][k];new,like,at=closed(p.pos,p.idx,p.uv);print("trousers",l,"holes closed with",len(new),"faces")
        if len(new):out[l][k]=Part("trousers","body",np.concatenate([p.pos,p.pos[like]]),np.concatenate([p.idx,new]),np.concatenate([p.uv,at]),np.concatenate([p.w,p.w[like]]),np.concatenate([p.nrm,p.nrm[like]]),False,p.fine,np.concatenate([np.zeros(len(p.idx),bool),np.ones(len(new),bool)]))
    # the cloth on his head
    turns,crown=wound.headcloth();mid=wound.Skull().c;hw=np.zeros(len(B));hw[B.index("k_head")]=1
    for l,(cols,rows,cc,cr) in enumerate(((24,(0,5,12,19,24),12,(0,7,14,19)),(12,(0,8,16,24),6,(0,10,19)))):
        for k,t in enumerate(turns):
            c=cols if k<5 else cols*2//3;r=rows if k<5 or l else (0,8,16,24);p,i,u=strip(t.front,c,r);i=outward(p,i,mid);out[l].append(Part(f"turn{k}","cloth",p,i,u,np.tile(hw,(len(p),1)),fine=t.front))
        p,i,u=strip(crown,cc,cr);i=i[np.linalg.norm(np.cross(p[i[:,1]]-p[i[:,0]],p[i[:,2]]-p[i[:,0]]),axis=1)>1e-12];i=outward(p,i,mid);out[l].append(Part("crown","cloth",p,i,u,np.tile(hw,(len(p),1)),fine=crown))
    # the tails of the coat
    nu,nv=cloth.TAIL;fold=finer_grid(T,nu,nv,4);wt=np.zeros((nu*nv,len(B)));base_w=near(low,p0.idx,wT,T);wt[:]=base_w;y=T[:,1];pel=np.interp(y,[.92,.99],[0,1]);wt=cloth.rounds(wt,TF,14);one=np.zeros(len(B));one[B.index("k_pelvis")]=1;wt=wt*(1-pel)[:,None]+one*pel[:,None]
    U=np.stack(np.meshgrid(np.linspace(0,1,nu),np.linspace(0,1,nv),indexing="ij"),-1);S=smooth_tail(T,nu,nv)
    for l,(cu,cv) in enumerate(((22,6),(12,4))):
        ku=np.round(np.linspace(0,nu-1,cu)).astype(int);kv=np.round(np.linspace(0,nv-1,cv)).astype(int);g=S[np.ix_(ku,kv)];p,i,u,nn=two_sided(cu,cv,g,.006,U[np.ix_(ku,kv)]);h=len(i)//2
        c=np.array([0,.8,.022]);away=(nn*(g.reshape(-1,3)-c)).sum()>0
        if not away:i=i[:,::-1]
        w=four(wt.reshape(nu,nv,-1)[np.ix_(ku,kv)].reshape(-1,len(B)));sh=np.zeros(len(i),bool);sh[h:]=True;out[l].append(Part("tails","cloth",p,i,u,np.concatenate([w,w]),fine=fold,shared=sh))
    # the sash: three turns round his waist, its knot and its two loose ends
    turns=wound.sash(hu);mid=np.array([0,1.046,.022])
    for l,(cols,rows) in enumerate(((20,(0,5,12,19,24)),(10,(0,12,24)))):
        for k,t in enumerate(turns):
            p,i,u=strip(t.front,cols,rows);i=outward(p,i,mid);w=four(near(A["waistcoat"].pos,A["waistcoat"].idx,A["waistcoat"].w,p));lo=np.interp(p[:,1],[1.0,1.05],[1,0]);w=w*(1-lo)[:,None]+one*lo[:,None];out[l].append(Part(f"sash{k}","cloth",p,i,u,four(w),fine=t.front))
    ka=np.radians(31.);o=np.array([np.sin(ka),0,np.cos(ka)]);at=hu.at(ka,1.046,.012);K=wound.knot(at,o);P,F=join([k.mesh() for k in K]);t=BVHTree.FromPolygons(P.tolist(),F.tolist());side=np.cross([0,1.,0],o)
    for l,(cols,rows) in enumerate(((12,4),(7,3))):
        c=at-o*.004;pos,uv=[c+o*(skin_from(c,t,o[None],.03)[0])],[[.5,.5]];a=np.arange(cols)/cols*2*np.pi;th=np.radians(np.linspace(0,92,rows+1)[1:])
        for e in th:
            d=o*np.cos(e)+(side*np.cos(a)[:,None]+np.array([0,1.,0])*np.sin(a)[:,None])*np.sin(e);r=skin_from(c,t,d,.018);pos+=list(c+d*r[:,None]);uv+=list(np.stack([np.cos(a),np.sin(a)],1)*.5*e/np.radians(92)+.5)
        i=[[0,1+k,1+(k+1)%cols] for k in range(cols)]+[x for r in range(rows-1) for k in range(cols) for x in ([1+r*cols+k,1+(r+1)*cols+k,1+(r+1)*cols+(k+1)%cols],[1+r*cols+k,1+(r+1)*cols+(k+1)%cols,1+r*cols+(k+1)%cols])]
        p=np.array(pos);i=outward(p,np.array(i),c);w=near(A["waistcoat"].pos,A["waistcoat"].idx,A["waistcoat"].w,p)*.5+one*.5;out[l].append(Part("knot","cloth",p,i,np.array(uv),four(w),fine=(P,F)))
    nu,nv=cloth.END
    for k,e in enumerate(E):
        fold=finer_grid(e,nu,nv,5);U=np.stack(np.meshgrid(np.linspace(0,1,nu),np.linspace(0,1,nv),indexing="ij"),-1);we=near(T,TF,wt,e);we=cloth.rounds(we,net(nu,nv),6);up=np.interp(e[:,1],[.90,1.0],[0,1]);we=we*(1-up)[:,None]+one*up[:,None]
        for l,(cu,cv) in enumerate(((4,10),(3,5))):
            ku=np.round(np.linspace(0,nu-1,cu)).astype(int);kv=np.round(np.linspace(0,nv-1,cv)).astype(int);g=cloth.rounds(e,net(nu,nv),2).reshape(nu,nv,3)[np.ix_(ku,kv)];p,i,u,nn=two_sided(cu,cv,g,.005,U[np.ix_(ku,kv)],.002);h=len(i)//2
            if (nn*(g.reshape(-1,3)-np.array([0,.8,.022]))).sum()<0:i=i[:,::-1]
            w=four(we.reshape(nu,nv,-1)[np.ix_(ku,kv)].reshape(-1,len(B)));sh=np.zeros(len(i),bool);sh[h:]=True;out[l].append(Part(f"end{k}","cloth",p,i,u,np.concatenate([w,w]),fine=fold,shared=sh))
    return B,arm,out,A
def smooth_tail(T,nu,nv):return cloth.rounds(T,net(nu,nv),1).reshape(nu,nv,3)
def open_sky(P,N,parts,rays=48,far=.22,lift=.0035):
    """How open the places P (looking N) are to the light: 0..1. parts: [(places, faces)] that stand in the way."""
    pp,ff=join(parts);t=BVHTree.FromPolygons(pp.tolist(),ff.tolist());g=(np.arange(rays)+.5)/rays;z=np.sqrt(1-g);r=np.sqrt(g);a=np.arange(rays)*2.39996;d=np.stack([np.cos(a)*r,np.sin(a)*r,z],1)
    x=np.cross(N,np.where(np.abs(N[:,1:2])<.9,[[0,1.,0]],[[1.,0,0]]));x/=np.linalg.norm(x,axis=1,keepdims=True);y=np.cross(N,x);o=np.empty(len(P))
    for i in range(len(P)):
        D=d@np.stack([x[i],y[i],N[i]]);q=Vector(P[i]+N[i]*lift);s=0.
        for v in D:
            h=t.ray_cast(q,Vector(v),far)
            if h[0] is not None:s+=1-(h[3]/far)**.5
        o[i]=1-s/rays
    return o
def skies(out,old,log=print):
    """{name: how open every place of its fine shape is}; for what he keeps: how much more or less open than he was in his old clothes."""
    parts=[]
    for p in out[0]:
        f=p.fine
        if f is None:parts.append((p.pos,p.idx))
        elif isinstance(f,tuple):parts.append(f)
        else:parts.append(wound.grid_mesh(f,p.name[:4] in("turn","sash") or p.name=="crown"))
    o={}
    for p in out[0]:
        f=p.fine
        if f is None:
            if p.name in("hammer","eye_L","eye_R"):continue
            u,first,inv=np.unique(np.round(np.concatenate([p.pos*1e4,p.nrm*3],1)),axis=0,return_index=True,return_inverse=True);q,n=p.pos[first],p.nrm[first]
            now,was=open_sky(q,n,parts,24),open_sky(q,n,[(k.pos,k.idx) for k in old.values()],24);o[p.name]=((.25+now)/(.25+was))[inv.ravel()]
        elif isinstance(f,tuple):
            q,i=f;n=normals(q,i);n=n if p.name!="knot" else soft(q,i);o[p.name]=open_sky(q,n,parts,32)
        else:
            wraps=p.name[:4] in("turn","sash") or p.name=="crown";su,sv=(2,2) if wraps else (4,4) if p.name=="tails" else (3,5);g=f[::su,::sv];n=normals(*wound.grid_mesh(f,wraps)).reshape(f.shape)[::su,::sv].reshape(-1,3);q=g.reshape(-1,3);mid=np.array([0,1.655,.052]) if p.name[0] in"tc" and p.name!="tails" else np.array([0,.95,.022])
            if (n*(q-mid)).sum()<0:n=-n
            o[p.name]=open_sky(q,n,parts,32).reshape(g.shape[:2])
    log("skies:",", ".join(f"{k} {v.mean():.2f}" for k,v in o.items()));return o
if __name__=="__main__":
    work=sys.argv[sys.argv.index("--")+1];os.makedirs(work,exist_ok=True);B,arm,out,old=build(work)
    for l in out:print("LOD",l,sum(len(p.idx) for p in out[l]),"triangles:",", ".join(f"{p.name} {len(p.idx)}" for p in out[l]))
    d=dict(bones=np.array(B),heads=HEADS)
    for l in out:
        for p in out[l]:
            k=f"{l}/{p.name}/"
            for a in("pos","idx","uv","w","nrm","shared"):d[k+a]=getattr(p,a)
            d[k+"sheet"]=p.sheet;d[k+"fresh"]=p.fresh
            if l or p.fine is None:continue
            if isinstance(p.fine,tuple):d[k+"fine_p"],d[k+"fine_f"]=p.fine
            else:d[k+"fine"]=p.fine
    for k,v in skies(out,old).items():d[f"0/{k}/sky"]=v
    np.savez(os.path.join(work,"model.npz"),**d);print("written")
