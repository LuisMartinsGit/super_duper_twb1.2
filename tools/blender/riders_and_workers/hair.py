"""hair.py - dishevelled hair: locks of the Scout's own hair, laid anew.

One of his loose locks (a prism of three sides with a tip) is the pattern. Each new lock starts on his head, sets off
in a direction of its own, bends down by its weight and never enters the head. The picture on it is the pattern's."""
from dress import *
from scipy.spatial import cKDTree
from riders import surface
def pattern(m):
    """The lock in rings from its root to its tip: (mesh, ring of each corner, which of the three each corner is)."""
    k=np.round(m.pos/1e-5).astype(np.int64);_,first,inv=np.unique(k,axis=0,return_index=True,return_inverse=True);inv=inv.ravel();P=m.pos[first];n=len(P);adj=[set() for _ in range(n)]
    for t in inv[m.idx]:
        for a in t:adj[a]|=set(t.tolist())-{a}
    tip=[i for i in range(n) if len(adj[i])==3];tip=max(tip,key=lambda i:min(np.linalg.norm(P[i]-P[j]) for j in adj[i]));d=np.full(n,-1);d[tip]=0;q=[tip]
    for a in q:
        for b in adj[a]:
            if d[b]<0:d[b]=d[a]+1;q.append(b)
    R=d.max();assert all((d==r).sum()==3 for r in range(1,R+1)),[(d==r).sum() for r in range(R+1)]
    # the three edges run through the rings
    slot=np.zeros(n,int);last=np.where(d==R)[0];slot[last]=[0,1,2]
    for r in range(R-1,0,-1):
        ring=np.where(d==r)[0];prev=np.where(d==r+1)[0];from itertools import permutations
        c0,c1=P[prev].mean(0),P[ring].mean(0);best=min(permutations(range(3)),key=lambda o:sum(np.linalg.norm((P[ring[i]]-c1)-(P[prev[np.where(slot[prev]==o[i])[0][0]]]-c0)) for i in range(3)))
        for i in range(3):slot[ring[i]]=best[i]
    return m,(R-d)[inv],slot[inv],R
class Head:
    """How far his head reaches in every direction from its middle."""
    def __init__(s,at,meshes):
        s.C=A(at)+[0,.118,.004];p=np.concatenate([surface(m,40000)[0] for m in meshes])-s.C;r=np.linalg.norm(p,axis=1);s.t=cKDTree(p/r[:,None]);s.r=r
    def far(s,d):
        q,i=s.t.query(unit(d),k=40);return np.percentile(s.r[i],88,axis=-1)
    def on(s,d,gap=0):return s.C+unit(d)*(s.far(d)+gap)[...,None] if np.ndim(d)>1 else s.C+unit(d)*(s.far(d)+gap)
def direction(az,el):a,e=np.radians(az),np.radians(el);return A([np.sin(e)*np.sin(a),np.cos(e),np.sin(e)*np.cos(a)])
def lock(H,pat,root,to,up,length,width,thick,fall,rng,gap=.004,hug=.62):
    """root: (round from ahead to his left, down from the crown); to: which way it sets off, 0 is down his head, 90 to his left; up: how far it stands off; fall: how soon it bends down."""
    m,ring,slot,R=pat;d=direction(*root);p=H.on(d,-.010);n=unit(d);e=1e-2;down=unit(H.on(direction(root[0],root[1]+3))-H.on(direction(root[0],root[1])));left=np.cross(down,n);a,b=np.radians(to),np.radians(up);v=unit((down*np.cos(a)-left*np.sin(a))*np.cos(b)+n*np.sin(b));pts=[p];sides=[];norm=[]
    st=length/R
    for i in range(R):
        q=pts[-1]+v*st;w=q-H.C;l=np.linalg.norm(w);f=H.far(w)+gap
        if l<f:q=H.C+w/l*f
        v=unit(q-pts[-1]);k=unit(q-H.C);v=unit(v*(1-hug)+unit(v-k*(v@k))*hug+A([0,-1,0])*fall*st+rng.normal(0,.07,3)+k*(.16*rng.random() if i==R-2 else 0));pts.append(q)
    pts=A(pts);tn=np.gradient(pts,axis=0);tn=unit(tn);out=unit(pts-H.C);sd=unit(np.cross(tn,out));nn=unit(np.cross(sd,tn));prof=np.interp(np.arange(R+1)/R,[0,.25,.6,1],[.78,1.,.80,0]);tw=np.radians(rng.normal(0,14));off={0:(-.5,0),1:(.5,0),2:(0,1.)}
    pos=np.zeros_like(m.pos)
    for r in range(R+1):
        for k in range(3):
            q=(ring==r)&(slot==k)
            if not q.any():continue
            x,h=off[k];x,h=x*width*prof[r],h*thick*prof[r];c,s_=np.cos(tw*r/R),np.sin(tw*r/R);pos[q]=pts[r]+sd[r]*(x*c-h*s_)+nn[r]*(x*s_+h*c)
    o=m.copy();o.pos=pos;f=o.idx;fn=np.cross(pos[f[:,1]]-pos[f[:,0]],pos[f[:,2]]-pos[f[:,0]]);c=pos[f].mean(1);mid=pts[np.clip(np.round(ring[f].mean(1)).astype(int),0,R)]
    if ((fn*(c-mid)).sum(1)).sum()<0:o.idx=f[:,::-1]
    key=np.round(pos/1e-5).astype(np.int64);_,g=np.unique(key,axis=0,return_inverse=True);g=g.ravel();f=o.idx;fn=np.cross(pos[f[:,1]]-pos[f[:,0]],pos[f[:,2]]-pos[f[:,0]]);t=np.zeros((g.max()+1,3));np.add.at(t,g[f.ravel()],np.repeat(fn,3,0));o.nrm=unit(t[g]+1e-12);return o
def dishevelled(at,s,base,seed=4):
    """New locks over the hair he has: at is the joint of his head, base what is there already (skin and hair)."""
    rng=np.random.default_rng(seed);H=Head(at,base);ids=[k for k in s.ids(lambda k:s.tri[k]==27 and s.lead[k].startswith("pony"))];pats=[]
    for k in ids:
        try:pats.append(pattern(s.m.only(s.p==k)))
        except AssertionError as e:print("not a prism",k,e)
    J=lambda x,a:x+rng.uniform(-a,a);out=[];add=lambda root,to,up,length,width,thick,fall:out.append(lock(H,pats[rng.integers(len(pats))],root,to,up,length,width,thick,fall,rng))
    for az in(78,103,127,150,172,195,217,240,262,284):add((J(az,7),J(66,5)),J(0,22),J(9,6),J(.086,.014),J(.054,.006),.017,J(8,2))        # the lowest row: his nape, over his ears
    for az in(68,96,124,152,180,208,236,264,292):add((J(az,9),J(44,6)),J(0,30),J(13,8),J(.100,.016),J(.057,.007),.018,J(9,3))
    for az in(-50,-34,-17,1,18,35,51):add((J(az,5),J(27,4)),J(-az*.35+6,24),J(13,6),J(.106,.020),J(.046,.007),.015,J(11,3))                 # falls into his forehead
    for az in(-160,-115,-72,-25,20,68,110,158):add((J(az,14),J(16,6)),J(0,48),J(20,9),J(.098,.016),J(.054,.007),.017,J(9,3))
    for az in(-125,-30,75,170):add((J(az,30),J(8,5)),J(0,60),J(34,8),J(.066,.012),J(.046,.006),.015,J(5,2))                                     # a few stand up
    return out
BROWN=A([[.085,.058,.048],[.215,.142,.105],[.43,.295,.205],[.60,.44,.31]])
def recoloured(tiles):
    """His locks in the brown of the rest of his hair: the Scout's are lit blue at their edges."""
    c=tiles[0];L=c@A([.30,.59,.11]);k=np.clip((L-.05)/.42,0,1)**.85;return [np.stack([np.interp(k,[0,.33,.72,1],BROWN[:,i]) for i in range(3)],-1),*tiles[1:]]
