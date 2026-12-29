"""dress.py - the Scout's clothes on the Worker's bones, and hands that hold his hammer.

Both Scouts of the game (rags in Age 0, a coat for the Alanthor) are cut on the soldiers' skeleton. Their pieces are
taken from bone to bone onto the Worker's, whose movements are the review page's. The Scout's fists come with a wrist:
each is turned about the shaft it holds until its wrist meets the forearm, in every picture of every clip."""
import paths
from soldier_heads import *
import face,worker,sheet as SH
from worker import limb,arm
RAG=paths.AGE0+"Fortress/Units/Scout/Art/ScoutRagged"
F["Ragged"]=RAG
MX=np.diag([-1.,1,1]);unit=lambda v:v/np.linalg.norm(v,axis=-1,keepdims=True)
def frames(a,f):
    """Turn that has a for its first direction and f as near as can be to its second."""
    a=unit(a);n=unit(f-(f*a).sum(-1,keepdims=True)*a);return np.stack([a,n,np.cross(a,n)],-1)
def quat(M):
    """Turns out of matrices (n, 3, 3)."""
    from scipy.spatial.transform import Rotation as R;return R.from_matrix(M).as_quat()
def shaft(u):
    """(a point of the hammer's shaft nearest to the weapon's joint, its direction towards the head), at rest."""
    W=u["weapon"];t=u.mesh.pos[u.mesh.ji[:,0]==W];p=u.mesh.parts();best=None
    for k in np.unique(p[u.mesh.ji[:,0]==W]):
        v=u.mesh.pos[p==k];s=np.linalg.svd(v-v.mean(0),compute_uv=False)
        if best is None or s[0]/s[1]>best[0]:best=(s[0]/s[1],v)
    v=best[1];c=v.mean(0);a=np.linalg.svd(v-c)[2][0];a=a if a@A([.1,.49,.87])>0 else -a;o=u.head[W];return c+a*((o-c)@a),a
class Scout:
    """One of the two Scouts: his body in pieces."""
    def __init__(s,name):
        o,s.bones,s.H=bodies(name);s.m=o["Scout_Body"];s.p=s.m.parts();n=s.p.max()+1;s.lead=[s.bones[np.bincount(s.m.ji[s.p==k].ravel(),weights=s.m.jw[s.p==k].ravel(),minlength=len(s.bones)).argmax()] for k in range(n)];s.tri=A([(s.p[s.m.idx]==k).all(1).sum() for k in range(n)]);s.lo=A([s.m.pos[s.p==k].min(0) for k in range(n)]);s.hi=A([s.m.pos[s.p==k].max(0) for k in range(n)])
    def __getitem__(s,b):return s.H[s.bones.index(b)]
    def ids(s,f):return [k for k in range(s.p.max()+1) if f(k)]
def grip(u,s):
    """How the Scout's right fist is turned to hold the shaft, and where his wrist is then: (turn, wrist, fist on the shaft)."""
    t=max(s.ids(lambda k:s.lead[k]=="light"),key=lambda k:s.hi[k][2]-s.lo[k][2]);v=s.m.pos[s.p==t];c=v.mean(0);d=np.linalg.svd(v-c)[2][0];d=d if d[2]>0 else -d;h=s.ids(lambda k:s.lead[k]=="hand.R" and s.tri[k]>200);hc=s.m.pos[np.isin(s.p,h)].mean(0);fist=c+d*((hc-c)@d);G,a=shaft(u);X=G.copy();e=u.head[u["k_farm_R"]]
    for _ in range(12):R=frames(a,e-X)@frames(d,s["fore.R"]-s["hand.R"]).T;X=G-R@(fist-s["hand.R"])
    return R,X,G,a
def rehand(u,s,forearm=.25,slant=26.):
    """Gives the Worker wrists: his hand bones move there, and his clips are set again so that both fists hold and both
    wrists follow. slant: how far (degrees) the shaft may lie across a palm before the wrist has to bend."""
    old=u.copy();W=u["weapon"];LH=A([-.026,-.117,-.208]);_,a=shaft(u);LH=a*(LH@a)
    for _ in range(3):                                                            # his forearm gets its length, and at rest the hammer goes along
        R,X,G,a=grip(u,s);e=u.head[u["k_farm_R"]];d=e+unit(X-e)*forearm-X;u.mesh.pos[u.mesh.ji[:,0]==W]+=d;u.head[W]+=d
    R,X,G,a=grip(u,s);u.head[u["k_hand_R"]]=X;u.head[u["k_hand_L"]]=MX@X
    for name,c in old.clips.items():
        P,Q=old.world(c);n=len(P);aw=qrot(Q[:,W],np.tile(a,(n,1)))
        for sd,M in(("R",np.eye(3)),("L",MX)):
            h,f=u["k_hand_"+sd],u["k_farm_"+sd];ar,Gr,Xr=M@a,M@G,M@X;rest=frames(ar,u.head[f]-Xr);off=Gr-Xr
            if sd=="R":g=P[:,W]+qrot(Q[:,W],np.tile(G-u.head[W],(n,1)))
            elif name=="mine":g=P[:,W]+qrot(Q[:,W],np.tile(LH,(n,1)))
            else:g=P[:,h].copy()
            free=sd=="L" and name!="mine";x=g-qrot(Q[:,h],np.tile(off,(n,1)));far=0
            for _ in range(14):
                if free:                                                          # an empty fist goes on where the forearm ends
                    Q[:,h]=Q[:,f]
                else:
                    fd=unit(P[:,f]-x);b=np.degrees(np.arccos(np.clip((fd*aw).sum(1),-1,1)))-np.degrees(np.arccos(np.clip(unit(u.head[f]-Xr)@ar,-1,1)));t=np.clip(b*.62,-slant,slant);ax=np.cross(aw,fd);Q[:,h]=quat(frames(qrot(qaxis(unit(ax),t),aw),fd)@rest.T)
                x=g-qrot(Q[:,h],np.tile(off,(n,1)));far=arm(P,Q,u,sd,x)
            if far:print("   arm",sd,"at full stretch in",far,"of",n,"pictures of",name)
            bend=np.degrees(np.arccos(np.clip((unit(qrot(Q[:,h],np.tile(unit(u.head[f]-Xr),(n,1))))*unit(P[:,f]-P[:,h])).sum(1),-1,1)));print(f"   {name} {sd}: wrist bent {bend.mean():.0f} (at most {bend.max():.0f}) degrees, fist off the shaft {1000*np.linalg.norm(P[:,h]+qrot(Q[:,h],np.tile(off,(n,1)))-g,axis=1).max():.1f} mm")
        u.clips[name]=u.local(P,Q,c)
    return R
def fitted(u,s,R=None):
    """keep -> those pieces of the Scout's on the Worker's bones. R: how his right fist is turned (rehand)."""
    N,S,to,pv={},{},{},{};W=lambda n:u.head[u[n]];ix=s.bones.index
    def put(b,dst,at,M=np.eye(3),about=None):N[b]=A(at,float);S[b]=M;to[b]=u[dst];pv[b]=s[b] if about is None else about
    for a,b in(("hips","k_pelvis"),("spine","k_spine"),("chest","k_chest"),("neck","k_neck"),("head","k_head")):put(a,b,W(b))
    for d in "LR":
        put("clav."+d,"k_clav_"+d,W("k_chest")+(s["clav."+d]-s["chest"]))
        for a,b,c1,c2 in(("upper.","k_uarm_","fore.","k_farm_"),("thigh.","k_thigh_","shin.","k_shin_"),("shin.","k_shin_","foot.","k_foot_")):put(a+d,b+d,W(b+d),limb(s[c1+d]-s[a+d],W(c2+d)-W(b+d),1.))
        wr=W("k_hand_"+d) if R is not None else W("k_farm_"+d)+unit(W("k_hand_"+d)-W("k_farm_"+d))*(np.linalg.norm(W("k_hand_"+d)-W("k_farm_"+d))-.075)
        f=limb(s["hand."+d]-s["fore."+d],wr-W("k_farm_"+d),1.);put("fore."+d,"k_farm_"+d,W("k_farm_"+d),f);put("twist."+d,"k_farm_"+d,W("k_farm_"+d),f,s["fore."+d])
        M=np.eye(3) if R is None else R if d=="R" else MX@R@MX;put("hand."+d,"k_hand_"+d if R is not None else "k_farm_"+d,wr,M)
        k=np.diag([1.,W("k_foot_"+d)[1]/s["foot."+d][1],1.]);put("foot."+d,"k_foot_"+d,W("k_foot_"+d),k);put("toe."+d,"k_foot_"+d,W("k_foot_"+d),k,s["foot."+d])
    for b in s.bones:
        if b.startswith(("skirt","tail")):put(b,"k_pelvis",W("k_pelvis"),np.eye(3),s["hips"])
    def onto(keep):
        g=s.m.only(np.isin(s.p,keep) if not isinstance(keep,np.ndarray) or keep.dtype!=bool else keep);v=np.zeros_like(g.pos);n=np.zeros_like(g.nrm);ji=np.zeros_like(g.ji)
        for k in range(4):
            for i in np.unique(g.ji[:,k][g.jw[:,k]>0]):
                b=s.bones[i];r=(g.ji[:,k]==i)&(g.jw[:,k]>0);b=b if b in N else "head" if b.startswith("pony") else "chest";w=g.jw[r,k:k+1];v[r]+=w*(N[b]+(g.pos[r]-pv[b])@S[b].T);n[r]+=w*(g.nrm[r]@np.linalg.inv(S[b]));ji[r,k]=to[b]
        g.pos=v;g.nrm=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);g.ji=ji;return g
    return onto
def mirrored(m,u,bone):
    """The other hand: its likeness, all of it on one bone."""
    l=m.copy();l.pos=l.pos*A([-1,1,1]);l.nrm=l.nrm*A([-1,1,1]);l.idx=l.idx[:,::-1];l.ji[:]=0;l.ji[:,0]=u[bone];l.jw[:]=0;l.jw[:,0]=1;return l
def with_legs(g,u,src=None,top=None,much=.80):
    """Below his belt the cloth goes with his legs. src: which corners."""
    hip=u.head[u["k_pelvis"]][1]-.005 if top is None else top;pel=u["k_pelvis"];q=(g.pos[:,1]<hip)&(np.ones(len(g.pos),bool) if src is None else src);t=np.clip((hip-g.pos[:,1])/.30,0,1);side=np.clip((g.pos[:,0]+.085)/.17,0,1);side=side*side*(3-2*side);a=much*t
    for i in np.where(q)[0]:
        w={}
        for j,x in zip(g.ji[i],g.jw[i]):w[j]=w.get(j,0)+x
        k=a[i]*w.get(pel,0);w[pel]=w.get(pel,0)-k;w[u["k_thigh_L"]]=w.get(u["k_thigh_L"],0)+k*side[i];w[u["k_thigh_R"]]=w.get(u["k_thigh_R"],0)+k*(1-side[i]);z=sorted(w.items(),key=lambda e:-e[1])[:4];s=sum(max(x,0) for _,x in z);g.ji[i]=[j for j,_ in z]+[0]*(4-len(z));g.jw[i]=[max(x,0)/s for _,x in z]+[0]*(4-len(z))
    return g
def slim(u):
    """Without the bones that move nothing."""
    used=set(np.unique(u.mesh.ji[u.mesh.jw>0]).tolist())|{u["weapon"]};keep=set()
    for b in used:
        while b>=0 and b not in keep:keep.add(b);b=u.parent[b]
    keep=sorted(keep);new={b:i for i,b in enumerate(keep)};drop=[u.bones[b] for b in range(len(u.bones)) if b not in new];u.mesh.ji=np.vectorize(lambda j:new.get(j,0))(u.mesh.ji);u.bones=[u.bones[b] for b in keep];u.parent=[new[u.parent[b]] if u.parent[b]>=0 else -1 for b in keep];u.head=u.head[keep]
    for c in u.clips.values():c.q=c.q[:,keep];c.l=c.l[:,keep]
    return drop
