"""balloon.py - the shape of the Runai's scouting balloon.

    blender -b --factory-startup -P balloon.py -- <work folder>          writes balloon.npz

A tall drop of silk, pointed like the domes of the Runai and never a ball: eight fields that belly out between their
seams, a silver crown, a scalloped hem, and under it a wicker basket with a spyglass and the sun-stone that lifts it.
Metres; y up, z the way it flies, the floor of the basket at 0. Three objects: Basket, Envelope (its origin is its
mouth: that is where it falls together when it is shot down) and Rope, one metre pointing up, which the game stretches.

Every part is a sheet of points over (u, v) and lies on a rectangle of one picture (RECTS, 1024 a side, y from below);
parts of one kind share a rectangle. How open to the sky each rectangle is goes into the file for paint.py."""
import math,os,sys
import numpy as np
SIDE=1024
RECTS=dict(gore0=(4,4,216,1016),gore1=(228,4,216,1016),crown=(452,4,150,230),wicker=(610,4,220,230),inside=(838,4,180,110),leather=(838,122,180,110),
    valance=(452,242,300,150),silver=(760,242,260,70),rope=(760,320,260,30),stake=(760,358,260,34),carpet=(452,400,216,300),sack=(676,400,160,170),pennant=(452,708,566,150))
GORES,MOUTH=8,1.06                                                          # how many fields; how high over the basket's floor the silk begins
PROFILE=((.0,.235),(.20,.262),(.55,.395),(1.00,.595),(1.45,.755),(1.86,.825),(2.22,.800),(2.54,.700),(2.80,.545),(3.00,.350),(3.13,.170),(3.24,.070))   # height over the mouth, radius of the seams
HEM,BAND=1.70,(1.72,1.93)                                                   # where the hem hangs from; the woven band over it
CROWN=.850                                                                  # where the silver begins, as a share of the way up
tau=2*math.pi
def curve(P,k=30):
    """A smooth line through the points, and how far along it each place is."""
    P=np.asarray(P,float);q=np.vstack([2*P[0]-P[1],P,2*P[-1]-P[-2]]);o=[]
    for i in range(1,len(q)-2):
        t=np.linspace(0,1,k,endpoint=False)[:,None];a,b,c,d=q[i-1:i+3];o.append(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t**2+(3*b-a-3*c+d)*t**3))
    o=np.vstack(o+[P[-1:]]);return o,np.r_[0,np.cumsum(np.linalg.norm(np.diff(o,axis=0),axis=1))]
LINE,ALONG=curve(PROFILE);LONG=ALONG[-1]
def seam(v):
    """Height and radius of a seam at the share v of its length, and the way out from there (height, radius)."""
    s=np.asarray(v,float)*LONG;y,r=np.interp(s,ALONG,LINE[:,0]),np.interp(s,ALONG,LINE[:,1]);e=.01;dy=np.interp(s+e,ALONG,LINE[:,0])-np.interp(s-e,ALONG,LINE[:,0]);dr=np.interp(s+e,ALONG,LINE[:,1])-np.interp(s-e,ALONG,LINE[:,1]);n=np.hypot(dy,dr);return y,r,-dr/n,dy/n
def at_height(y):return float(np.interp(y,LINE[:,0],ALONG)/LONG)
def belly(v):return .012+.150*np.interp(np.asarray(v,float)*LONG,ALONG,LINE[:,1])
def silk(g,u,v,lift=0.,share=1.):
    y,r,ny,nr=seam(v);b=lift+share*belly(v)*np.sin(np.pi*np.clip(u,0,1))**.72;a=(g+u)*tau/GORES;R=r+nr*b;return np.stack([R*np.sin(a),y+ny*b,R*np.cos(a)],-1)
def lathe(P,turn=1.,smooth=True):
    """Round a line of (radius, height); v runs along it."""
    q,s=curve([(y,r) for r,y in P]) if smooth else (np.array([(y,r) for r,y in P],float),None)
    if s is None:s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]
    f=lambda u,v:(lambda r,y:np.stack([r*np.sin(u*tau*turn),y,r*np.cos(u*tau*turn)],-1))(np.interp(v*s[-1],s,q[:,1]),np.interp(v*s[-1],s,q[:,0]));f.long=s[-1];return f
def ring(y,R,r):return lambda u,v:np.stack([(R+r*np.cos(v*tau))*np.sin(u*tau),y+r*np.sin(v*tau),(R+r*np.cos(v*tau))*np.cos(u*tau)],-1)
def tube(A,B,r0,r1=None):
    A,B=np.asarray(A,float),np.asarray(B,float);r1=r0 if r1 is None else r1;d=(B-A)/np.linalg.norm(B-A);x=np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]);x/=np.linalg.norm(x);z=np.cross(d,x)
    return lambda u,v:A+(B-A)*np.asarray(v)[...,None]+(x*np.cos(u*tau)[...,None]+z*np.sin(u*tau)[...,None])*(r0+(r1-r0)*np.asarray(v))[...,None]
class Part:
    def __init__(s,name,obj,rect,P,nu,nv,uv=((0,1),(0,1)),rows=None,mat="ScoutBalloon",flip=None,flat=False):
        """P(u,v); uv: which stretch of its rectangle it lies on (more than 1: it goes round again, whole times only)."""
        s.name,s.obj,s.rect,s.mat=name,obj,rect,mat;u=np.linspace(0,1,nu+1);v=np.linspace(0,1,nv+1) if rows is None else np.asarray(rows,float);nv=len(v)-1;U,V=np.meshgrid(u,v,indexing="ij");p=P(U,V);e=1e-3
        du,dv=P(np.clip(U+e,0,1),V)-P(np.clip(U-e,0,1),V),P(U,np.clip(V+e,0,1))-P(U,np.clip(V-e,0,1));n=np.cross(du,dv);l=np.linalg.norm(n,axis=-1,keepdims=True);n=n/np.maximum(l,1e-12)
        for bad in np.argwhere(l[...,0]<1e-10):i,j=bad;k=1 if j==0 else -1;n[i,j]=n[:,j+k].mean(0)/max(np.linalg.norm(n[:,j+k].mean(0)),1e-9)                                # a point where all come together
        i=np.arange(nu)[:,None]*(nv+1)+np.arange(nv);q=np.stack([i,i+nv+1,i+nv+2,i+1],-1).reshape(-1,4);f=np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]]);s.pos=p.reshape(-1,3);s.nrm=n.reshape(-1,3);s.u,s.v=U.ravel(),V.ravel();(a,b),(c,d)=uv;s.at=np.stack([a+(b-a)*s.u,c+(d-c)*s.v],1)
        t=s.pos[f];w=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);f=f[np.linalg.norm(w,axis=1)>1e-9]
        if flip:f=f[:,::-1];s.nrm=-s.nrm
        s.idx=f;s.wide=nu*(nv+1)
        if flat:s.pos,s.at=s.pos[f].reshape(-1,3),s.at[f].reshape(-1,2);w=np.cross(s.pos[1::3]-s.pos[::3],s.pos[2::3]-s.pos[::3]);s.nrm=np.repeat(w/np.linalg.norm(w,axis=1,keepdims=True),3,0);s.idx=np.arange(len(s.pos)).reshape(-1,3)
    def uv(s):x,y,w,h=RECTS[s.rect];q=s.at%1.0000001 if s.at.max()>1.001 else s.at;return np.stack([(x+q[:,0]*w)/SIDE,(y+q[:,1]*h)/SIDE],1)
def outwards(p,centre):
    """The faces look away from a place."""
    m=p.pos[p.idx].mean(1);t=p.pos[p.idx];w=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    if (w*(m-centre)).sum()<0:p.idx=p.idx[:,::-1]
    w=np.zeros_like(p.pos);t=p.pos[p.idx];c=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);[np.add.at(w,p.idx[:,i],c) for i in range(3)]
    if (w*p.nrm).sum()<0:p.nrm=-p.nrm
    return p
def around(name,obj,rect,P,times,nu,nv,centre,**k):
    """A part that goes all the way round, its picture `times` over: one piece for each, so that no piece crosses an edge of the picture."""
    return [outwards(Part(f"{name}{i}",obj,rect,lambda u,v,i=i:P((i+u)/times,v),nu,nv,**k),np.asarray(centre,float)) for i in range(times)]
def parts():
    o=[];up=np.array([0,1.5,0.]);env=lambda *a,**k:outwards(Part(*a,**k),up)
    # the silk: rows closer where it bends
    top=CROWN+.012;rows=np.r_[0,.05,.12,.20,.28,.36,at_height(HEM)-.004,at_height(HEM)+.004,np.linspace(at_height(HEM)+.06,top,8)]
    for g in range(GORES):
        o.append(env(f"silk{g}","Envelope",f"gore{g%2}",lambda u,v,g=g:silk(g,u,v),6,0,rows=rows,uv=((0,1),(0,1))))
        t=np.linspace(CROWN,1,6);o.append(env(f"crown{g}","Envelope","crown",lambda u,v,g=g:silk(g,u,CROWN+(1-CROWN)*v,.016,.85),4,5))
        hem=at_height(HEM)
        def valance(u,v,g=g):
            w=1-v;p=silk(g,u,np.full(np.shape(u),hem),.012);out=p*[1,0,1];l=np.linalg.norm(out,axis=-1,keepdims=True);out=out/l;fall=.115+.125*np.abs(np.sin(tau*u))**.75;return p+out*(.040*w**1.4+.014*w*np.cos(2*tau*u))[...,None]-np.array([0,1.,0])*(fall*w)[...,None]
        o.append(outwards(Part(f"hem{g}","Envelope","valance",valance,12,2),np.array([0,HEM,0.])))
    silver=dict(uv=((0,1),(0,1)));o+=[outwards(Part("finial","Envelope","silver",lathe(((.080,3.215),(.104,3.262),(.060,3.305),(.036,3.335),(.066,3.385),(.052,3.440),(.022,3.500),(.012,3.600),(.0,3.740))),8,8,**silver),np.array([0,3.4,0.]))]
    # a pennant from the finial, drawn out behind: both its faces
    def pennant(u,v):
        s=u*1.18;wide=np.interp(u,[0,.72,1],[.150,.215,.235]);w=v-.5;return np.stack([.075*np.sin(5.2*s+.4)*np.minimum(1,s*2.2)+.03*np.sin(9*s)*s,3.50-.20*s**1.4+w*wide+.03*np.sin(6.5*s+1)*s,-.012-s*.965],-1)
    for k in(0,1):o.append(Part(f"pennant{k}","Envelope","pennant",pennant,10,2,flip=bool(k)))
    # what hangs under it
    MID=np.array([0,.25,0.]);bas=lambda *a,**k:outwards(Part(*a,**k),MID)
    o+=around("wicker","Basket","wicker",lathe(((.265,.0),(.322,.055),(.352,.20),(.374,.34),(.392,.455))),4,4,3,MID)
    o.append(bas("floor","Basket","wicker",lambda u,v:np.stack([.265*v*np.sin(u*tau),0*u,.265*v*np.cos(u*tau)],-1),16,1,uv=((0,1),(.02,.06))));o[-1].idx=o[-1].idx if (np.cross(*[o[-1].pos[o[-1].idx][:,i]-o[-1].pos[o[-1].idx][:,0] for i in(1,2)])[:,1]).sum()<0 else o[-1].idx[:,::-1];o[-1].nrm[:]=[0,-1,0]
    inner=Part("inner","Basket","inside",lathe(((.0,.030),(.20,.031),(.290,.045),(.330,.24),(.362,.455)),smooth=False),16,4);t=inner.pos[inner.idx];w=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);m=t.mean(1)
    if (w*(np.array([0,.40,0.])-m)).sum()<0:inner.idx=inner.idx[:,::-1]
    if (inner.nrm*(np.array([0,.40,0.])-inner.pos)).sum()<0:inner.nrm=-inner.nrm
    o.append(inner)
    for i in range(4):p=Part(f"rim{i}","Basket","leather",lambda u,v,i=i:ring(.468,.380,.034)((i+u)/4,v),4,5);o.append(round_tube(p,lambda q:ring_middle(q,.468,.380)))
    for i in range(2):p=Part(f"load{i}","Basket","silver",lambda u,v,i=i:ring(MOUTH-.012,.262,.025)((i+u)/2,v),9,4,uv=((0,1),(0,.55)));o.append(round_tube(p,lambda q:ring_middle(q,MOUTH-.012,.262)))
    rod=lambda name,rect,A,B,r0,r1=None,sides=4,uv=((0,1),(0,1)):o.append(round_tube(Part(name,"Basket",rect,tube(A,B,r0,r1),sides,1,uv=uv),lambda q,A=np.asarray(A,float),B=np.asarray(B,float):A+np.outer(np.clip((q-A)@(B-A)/((B-A)@(B-A)),0,1),B-A)))
    pol=lambda deg,r,y:np.array([r*math.sin(math.radians(deg)),y,r*math.cos(math.radians(deg))])
    for k in range(8):rod(f"cord{k}","rope",pol(22.5+45*k,.384,.478),pol(22.5+45*k,.262,MOUTH-.012),.0125,.0105,uv=((0,1),(0,1)))
    # two carpets hung over the rim, left and right
    path,far=curve([(.400,.342),(.470,.350),(.512,.380),(.480,.424),(.390,.430),(.230,.402),(.060,.392)])
    for k,deg in enumerate((90,-90)):
        def carpet(u,v,deg=deg):
            w=1-v;y,r=np.interp(w*far[-1],far,path[:,0]),np.interp(w*far[-1],far,path[:,1]);a=math.radians(deg)+(u-.5)*(.345/.40);r=r+.014*np.sin(3*np.pi*u+.6)*np.clip((w-.35)/.65,0,1)**1.3+.010*np.clip((w-.5)/.5,0,1);return np.stack([r*np.sin(a),y,r*np.cos(a)],-1)
        o.append(bas(f"carpet{k}","Basket","carpet",carpet,5,7,rows=[0,.2,.42,.60,.70,.78,.87,1.]))
    # four sacks of sand
    for k,deg in enumerate((45,135,225,315)):
        c=pol(deg,.452,.0);f=lathe(((.0,.105),(.052,.112),(.076,.165),(.066,.225),(.036,.272),(.020,.292),(.034,.318)));o.append(outwards(Part(f"sack{k}","Basket","sack",lambda u,v,f=f,c=c:f(u,v)*[1,1,1]+c,7,6),c+[0,.2,0]));rod(f"hang{k}","rope",pol(deg,.452,.290),pol(deg,.405,.487),.010,sides=3,uv=((0,1),(0,.4)))
    # the spyglass on a fork, looking ahead and down
    A=np.array([.0,.640,.215]);d=np.array([0,-.34,1.]);d/=np.linalg.norm(d);x=np.array([1.,0,0]);z=np.cross(x,d);g=curve([(0,.030),(.06,.030)])[0];L=((.0,.0),(.032,.002),(.034,.05),(.026,.06),(.027,.215),(.037,.225),(.038,.385),(.050,.395),(.052,.470),(.040,.472),(.038,.452),(.0,.452))
    q=np.array([(y,r) for r,y in L]);s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))];r_=lambda v:np.interp(v*s[-1],s,q[:,1]);y_=lambda v:np.interp(v*s[-1],s,q[:,0]);glass=lambda u,v:A+d*y_(v)[...,None]+(x*np.cos(u*tau)[...,None]+z*np.sin(u*tau)[...,None])*r_(v)[...,None]
    p=Part("spyglass","Basket","silver",glass,8,0,rows=s/s[-1]);o.append(round_tube(p,lambda q_:A+np.outer(np.clip((q_-A)@d,.03,.44),d)));rod("fork","silver",(0,.480,.372),A+d*.17-[0,.02,0],.013,sides=4)
    # the sun-stone in its pan, on three stays
    pan=lathe(((.0,.770),(.050,.774),(.088,.800),(.104,.842),(.092,.842)),smooth=False);o.append(outwards(Part("pan","Basket","silver",pan,8,4),np.array([0,.86,0.])))
    for k in range(3):rod(f"stay{k}","silver",pol(120*k+60,.098,.840),pol(120*k+60,.250,MOUTH-.015),.0075,sides=3)
    for (y0,r0,y1,r1) in((.790,.0,.875,.068),(.875,.068,1.075,.0)):o.append(outwards(Part(f"stone{y0}","Basket","silver",lambda u,v,y0=y0,r0=r0,y1=y1,r1=r1:np.stack([(r0+(r1-r0)*v)*np.sin(u*tau),y0+(y1-y0)*v,(r0+(r1-r0)*v)*np.cos(u*tau)],-1),6,1,mat="SunStone",flat=True),np.array([0,.89,0.])))
    # what holds it down where it hangs: the rope, and a stake in the ground drawn flat, for the game makes them seven times as high
    o.append(round_tube(Part("line","Rope","rope",tube((0,0,0),(0,1,0),.017),4,1),lambda q:q*[0,1,0]));o.append(round_tube(Part("stake","Rope","stake",tube((.02,-.02,0),(-.012,.052,0),.050,.034),6,1),lambda q:q*[0,1,0]));return o
def ring_middle(q,y,R):a=np.arctan2(q[:,0],q[:,2]);return np.stack([R*np.sin(a),np.full(len(q),y),R*np.cos(a)],1)
def round_tube(p,middle):
    """The faces of something thin look away from its own middle line."""
    t=p.pos[p.idx];m=t.mean(1);w=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    if (w*(m-middle(m))).sum()<0:p.idx=p.idx[:,::-1]
    if (p.nrm*(p.pos-middle(p.pos))).sum()<0:p.nrm=-p.nrm
    return p
def open_sky(P,N,tree,rays=48):
    """The share of the sky over each place that nothing hides; the sky is lighter above."""
    from mathutils import Vector
    i=np.arange(rays)+.5;ph=np.arccos(1-2*i/rays);th=np.pi*(1+5**.5)*i;D=np.stack([np.sin(ph)*np.cos(th),np.cos(ph),np.sin(ph)*np.sin(th)],1);o=np.zeros(len(P))
    for k,(p,n) in enumerate(zip(P,N)):
        w=D@n;q=Vector(p+n*.006);s=t=0.
        for d,c in zip(D[w>.05],w[w>.05]):
            g=c*(.62+.38*d[1]);t+=c*.81
            if tree.ray_cast(q,Vector(d),4.)[0] is None:s+=g
        o[k]=s/max(t,1e-9)
    return o
def main(work):
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    P=parts();world=[p for p in P if p.obj!="Rope"];lift={"Envelope":np.array([0,MOUTH,0.]),"Basket":np.zeros(3),"Rope":np.zeros(3)}
    V=np.concatenate([p.pos+lift[p.obj] for p in world]);n=np.cumsum([0]+[len(p.pos) for p in world]);F=np.concatenate([p.idx+n[i] for i,p in enumerate(world)]);tree=BVHTree.FromPolygons([Vector(v) for v in V],F.tolist());o={};sky={}
    for i,p in enumerate(P):
        k=f"{i:02d}/{p.name}/";o.update({k+"obj":p.obj,k+"mat":p.mat,k+"rect":p.rect,k+"pos":p.pos,k+"nrm":p.nrm,k+"uv":p.uv(),k+"idx":p.idx});
        if p.obj!="Rope" and p.mat=="ScoutBalloon":s=open_sky(p.pos+lift[p.obj],p.nrm,tree);sky.setdefault(p.rect,[]).append(np.stack([p.at[:,0]%1.0000001 if p.at.max()>1.001 else p.at[:,0],p.at[:,1],s],1))
    for r,l in sky.items():
        q=np.concatenate(l);nu,nv=(9,25) if r[:4]=="gore" else (9,9);g=np.zeros((nu,nv));U,Vv=np.meshgrid(np.linspace(0,1,nu),np.linspace(0,1,nv),indexing="ij")
        for a in range(nu):
            for b in range(nv):w=np.exp(-((q[:,0]-U[a,b])/.10)**2-((q[:,1]-Vv[a,b])/(.03 if nv>9 else .10))**2)+1e-9*np.exp(-((q[:,0]-U[a,b])**2+(q[:,1]-Vv[a,b])**2)*20)+1e-14;g[a,b]=(w*q[:,2]).sum()/w.sum()
        o["sky/"+r]=g
    os.makedirs(work,exist_ok=True);np.savez(os.path.join(work,"balloon.npz"),**o)
    for obj in("Envelope","Basket","Rope"):m=[p for p in P if p.obj==obj];print("LOD",obj,sum(len(p.idx) for p in m),"triangles",sum(len(p.pos) for p in m),"corners")
    print("LOD height",max((p.pos+lift[p.obj])[:,1].max() for p in world),"wide",2*max(np.hypot(p.pos[:,0],p.pos[:,2]).max() for p in P if p.name[:4]=="silk"),"length of a seam",round(LONG,3));print("LOD sky",{k:round(float(v.mean()),2) for k,v in o.items() if k[:4]=="sky/"})
if __name__=="__main__":main(sys.argv[sys.argv.index("--")+1])
