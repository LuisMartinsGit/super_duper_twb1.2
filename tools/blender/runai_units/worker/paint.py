"""paint.py - the sheets of the Runai's Worker.

    python paint.py <work folder> <art folder> [body|cloth]       (the two sheets do not need each other: run both at once)

Reads model.npz (build.py) and the Alanthor Worker's sheets. RunaiWorker is his sheet with other colours: every piece he
keeps lies where it lay. RunaiWorkerCloth is twice as wide as his cloth sheet: the waistcoat lies in its left half where
it lay, what is new in the right one. Colours are thought of as they are seen in a match and go through the same undoing
of its light as the other foot units' (riders_and_workers/grade.py). Writes uvs.npz: the uv of every part, both weights."""
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,os.path.join(HERE,"..","..","riders_and_workers"))
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt,gaussian_filter,zoom
from scipy.spatial import cKDTree
import grade,to_sheets as TS
sys.path.insert(0,HERE)
from sling import RECT
dec,enc=grade.dec,TS.enc
OLD=os.path.join(HERE,"..","..","..","..","Assets","GameData","TechTree","Civs","Alanthor","Buildings","Fortress","Units","Worker","Art")
S=lambda *c:dec(np.array(c,float))                                      # a colour as it is seen, sRGB 0..1
SHIRT,TROUSERS,LEATHER,WRAP,BELT=S(.80,.735,.61),S(.66,.565,.42),S(.45,.295,.19),S(.76,.665,.51),S(.38,.235,.15)
SILVER,THREAD,TEAL,PLUM,TAN=S(.56,.585,.62),S(.72,.735,.75),S(.13,.43,.46),S(.33,.20,.38),np.array([.95,.875,.80])
lum=lambda c:c@np.array([.2126,.7152,.0722])
ease=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
def img(n):return np.asarray(Image.open(os.path.join(OLD,n+".png"))).astype(np.float64)/255
def noise(shape,cells,seed,octaves=3):
    """Soft noise about 0, +-1 or so."""
    r=np.random.default_rng(seed);o=np.zeros(shape);a=1.
    for k in range(octaves):
        c=(max(2,int(cells[0]*2**k)),max(2,int(cells[1]*2**k)));g=r.normal(size=c);o+=a*zoom(np.pad(g,1,mode="wrap"),(shape[0]/(c[0])*1.0,shape[1]/(c[1])*1.0),order=3,mode="nearest")[:shape[0],:shape[1]] if min(shape)>0 else 0;a*=.5
    return o/1.6
class Sheet:
    """What lies where: for every texel the face it is on and where in it."""
    def __init__(s,w,h):s.w,s.h=w,h;s.face=np.full((h,w),-1,int);s.b=np.zeros((h,w,3));s.names=[];s.part=np.full((h,w),-1,int);s.parts=[]
    def put(s,name,uv,idx,skip=None):
        """Draw a part's faces; uv 0..1, v up."""
        k=len(s.parts);s.parts.append(name);p=uv*[s.w,s.h];p[:,1]=s.h-p[:,1]
        for i,f in enumerate(idx):
            if skip is not None and skip[i]:continue
            a,b,c=p[f];d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
            if abs(d)<1e-9:continue
            x0,y0=np.floor(p[f].min(0)-.5).astype(int);x1,y1=np.ceil(p[f].max(0)+.5).astype(int);x0,y0=max(x0,0),max(y0,0);x1,y1=min(x1,s.w-1),min(y1,s.h-1)
            if x1<x0 or y1<y0:continue
            X,Y=np.meshgrid(np.arange(x0,x1+1)+.5,np.arange(y0,y1+1)+.5);u=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d;v=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d;w=1-u-v
            e=-1e-3;ok=(u>=e)&(v>=e)&(w>=e);r=(slice(y0,y1+1),slice(x0,x1+1));s.part[r][ok]=k;s.face[r][ok]=i;s.b[r][ok]=np.stack([w,u,v],-1)[ok]
    def at(s,name):return s.part==s.parts.index(name)
    def full(s,a,reach=None):
        """What is painted carried out over the empty texels round it."""
        free=s.part<0
        if not free.any():return a
        d,(i,j)=distance_transform_edt(free,return_indices=True);return a[i,j]
def tangents(pos,nrm,uv,idx):
    """Per corner: the way u goes along the surface (as MikkTSpace has it) and on which side the third axis is."""
    p,t=pos[idx],uv[idx];e1,e2=p[:,1]-p[:,0],p[:,2]-p[:,0];d1,d2=t[:,1]-t[:,0],t[:,2]-t[:,0];det=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1];sg=np.where(det<0,-1.,1.);T=(e1*d2[:,1:2]-e2*d1[:,1:2])*sg[:,None]
    T/=np.maximum(np.linalg.norm(T,axis=1,keepdims=True),1e-12);key=np.unique(np.round(np.concatenate([pos*1e5,nrm*1e3,uv*1e5],1)),axis=0,return_inverse=True)[1].ravel()
    acc={};o=np.zeros((len(pos),3));side=np.zeros(len(pos));K=np.zeros((key.max()+1,2,3))
    for i in range(3):
        a=p[:,(i+1)%3]-p[:,i];b=p[:,(i+2)%3]-p[:,i];ang=np.arccos(np.clip((a*b).sum(1)/np.maximum(np.linalg.norm(a,axis=1)*np.linalg.norm(b,axis=1),1e-12),-1,1));n=nrm[idx[:,i]];q=T-n*(T*n).sum(1,keepdims=True);q/=np.maximum(np.linalg.norm(q,axis=1,keepdims=True),1e-12);np.add.at(K,(key[idx[:,i]],(sg<0).astype(int)),q*ang[:,None])
    return K,key,sg
def to_tangent(sheet,part,name,fine):
    """The fine shape's normals (h,w,3) at the texels of a part, said in the light shape's own frame, 0..1."""
    m=sheet.at(name);pos,nrm,uv,idx=part;f=idx[sheet.face[m]];b=sheet.b[m][...,None];N=(nrm[f]*b).sum(1);K,key,sg=tangents(pos,nrm,uv,idx);s=sg[sheet.face[m]];T=K[key[f],(s<0).astype(int)[:,None]];T=T/np.maximum(np.linalg.norm(T,axis=2,keepdims=True),1e-12);T=(T*b).sum(1);B=np.cross(N,T)*s[:,None]
    A=np.stack([T,B,N],2);x=np.linalg.solve(A+np.eye(3)*1e-9,fine[m][...,None])[...,0];x/=np.maximum(np.linalg.norm(x,axis=1,keepdims=True),1e-12);x[:,2]=np.maximum(x[:,2],.15);x/=np.linalg.norm(x,axis=1,keepdims=True);return m,x*.5+.5
def seen(albedo,cache=[None]):
    """The colour (linear) that is seen for a colour of an old sheet (linear): undo() the other way round."""
    if cache[0] is None:
        g=np.linspace(0,1,72)**1.6;c=np.stack(np.meshgrid(g,g,g,indexing="ij"),-1).reshape(-1,3);cache[0]=(cKDTree(np.sqrt(np.clip(grade.undo(c),0,2))),c)
    t,c=cache[0];u,inv=np.unique((np.clip(albedo,0,1)**.5*255).round().astype(int).reshape(-1,3),axis=0,return_inverse=True);d,i=t.query(u/255.,k=6);w=1/(d+1e-4)**2;return ((c[i]*w[...,None]).sum(1)/w.sum(1,keepdims=True))[inv.ravel()].reshape(albedo.shape)
def grid_normals(g,wraps):
    a=(np.roll(g,-1,0)-np.roll(g,1,0)) if wraps else np.gradient(g,axis=0);n=np.cross(a,np.gradient(g,axis=1));return n/np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-12)
def take(g,u,v,wraps):
    """A grid (n,m,...) at u,v 0..1."""
    n,m=g.shape[:2];x=u*(n if wraps else n-1);y=np.clip(v*(m-1),0,m-1);i=np.floor(x).astype(int);j=np.minimum(np.floor(y).astype(int),m-2);fx,fy=x-i,y-j;e=(None,)*(g.ndim-2);fx,fy=fx[(...,)+e],fy[(...,)+e];q=lambda a:a%n if wraps else np.clip(a,0,n-1)
    return (g[q(i),j]*(1-fx)+g[q(i+1),j]*fx)*(1-fy)+(g[q(i),j+1]*(1-fx)+g[q(i+1),j+1]*fx)*fy
# ── where the new pieces lie on the right half of the cloth sheet: x, y (from below), width, height, turned ──
GAP=4
def layout():
    o={};y=GAP
    o["tails"]=(1024+GAP,y,1016,318,False);y+=318+2*GAP
    for k in range(6):o[f"turn{k}"]=(1024+GAP,y,1016,62,False);y+=62+2*GAP
    for k in range(3):o[f"sash{k}"]=(1024+GAP,y,1016,50,False);y+=50+2*GAP
    x=1024+GAP;o["end0"]=(x,y,350,68,True);x+=358;o["end1"]=(x,y,276,62,True);x+=284;o["crown"]=(x,y,270,68,False);x+=278;o["knot"]=(x,y,84,68,False);assert y+68+GAP<=1024 and x+84+GAP<=2048,(x,y);return o
def lay(uv,r,W=2048,H=1024):x,y,w,h,t=r;u,v=(uv[:,1],uv[:,0]) if t else (uv[:,0],uv[:,1]);return np.stack([(x+u*w)/W,(y+v*h)/H],1)
WRAPS=lambda n:n[:4] in("turn","sash") or n=="crown"
def main(work,art,which="body cloth"):
    D=np.load(os.path.join(work,"model.npz"),allow_pickle=False);names={l:[k[2:-4] for k in D.files if k.startswith(f"{l}/") and k.endswith("/pos")] for l in(0,1)};R=layout();get=lambda l,n,a:D[f"{l}/{n}/{a}"]
    uv={(l,n):(lay(get(l,n,"uv"),R[n]) if n in R else get(l,n,"uv")*([.5,1] if n=="waistcoat" else [1,1])) for l in(0,1) for n in names[l]}
    np.savez(os.path.join(work,"uvs.npz"),**{f"{l}/{n}":v for (l,n),v in uv.items()});part=lambda n:(get(0,n,"pos"),get(0,n,"nrm"),uv[0,n],get(0,n,"idx"))
    os.makedirs(art,exist_ok=True)
    if "body" in which:body(D,names,get,uv,part,art)
    if "cloth" in which:cloth(D,names,get,uv,part,art,R)
def value(sheet,part,name,v):
    """A value per corner of a part, at its texels."""
    m=sheet.at(name);f=part[3][sheet.face[m]];b=sheet.b[m];return m,(v[f]*(b if v.ndim==1 else b[...,None])).sum(1)
def body(D,names,get,uv,part,art):
    sh=Sheet(2048,2048);mine=[n for n in names[0] if str(get(0,n,"sheet"))=="body"]
    for n in mine:sh.put(n,uv[0,n],get(0,n,"idx"),get(0,n,"shared"))
    A,N,M=dec(img("Worker_Albedo")),img("Worker_Normal"),img("Worker_Mask");c=seen(A);pos=np.zeros_like(c);sky=np.ones(c.shape[:2]);shine=np.clip((M[...,3]-.28)/.34,0,1)
    for n in mine:
        p=part(n);m,v=value(sh,p,n,p[0]);pos[m]=v
        if n!="trousers" and f"0/{n}/sky" in D.files:m,v=value(sh,p,n,np.clip(get(0,n,"sky"),.5,1.15));sky[m]=v
    def dye(m,to,how=.75,low=.5,high=1.5):
        l=lum(c[m]);d=np.clip((l/np.median(l))**how,low,high);c[m]=to*d[:,None]
    gold=(shine>.35)&(c[...,0]>c[...,2]*1.7)&(sh.part>=0)
    dye(sh.at("shirt"),SHIRT,.8,.35,1.22)
    m=sh.at("belt")&~gold;dye(m,BELT,.8)
    c[gold]=SILVER*np.clip((lum(c[gold])/np.median(lum(c[gold])))**.9,.35,1.4)[:,None]
    # the trousers: the folds as they hang
    q,f=D["0/trousers/fine_p"],D["0/trousers/fine_f"];ti,tn,pv=trousers_fine(D,get,sh);sk=ti["sky"];m=sh.at("trousers");y=pos[m][:,1];t=np.clip(sk**.8,.12,1);light=(.50+.62*t)*(1+.20*np.clip(tn[m][:,1],-1,1))*(1+np.clip(ti["bend"]*1.0,-.22,.20))
    grain=1+.035*noise((2048,2048),(60,60),5)[m];dust=ease(.62,.34,y)[:,None]*.30;base=TROUSERS*(1-dust)+S(.60,.49,.35)*dust;c[m]=base*(light*grain)[:,None]
    mm,x=to_tangent(sh,part("trousers"),"trousers",tn);N[mm]=x
    # the boots: soft leather, the shaft wound with linen
    for n,side in(("boot_L",1),("boot_R",-1)):
        m=sh.at(n);l=lum(c[m]);d=np.clip((l/np.median(l))**.75,.45,1.6);p=pos[m];y=p[:,1];a=np.arctan2(p[:,0]-side*.112,p[:,2]+.030)*side;pitch=.046;t=(y+a/(2*np.pi)*pitch*1.0)/pitch;w=t-np.floor(t);on=ease(.130,.135,y+.010*np.sin(a*2+1))*(y<.42)
        roll=(.72+.36*np.sin(np.pi*np.clip(w*1.08,0,1))**.6)*np.where(w>.93,.62,1.)*(1+.06*np.sin(np.floor(t)*7.3+a*2));linen=WRAP*roll[:,None]*np.clip(d,.75,1.12)[:,None];sole=ease(.034,.026,y);lea=LEATHER*(1-sole)[:,None]+S(.20,.14,.10)*sole[:,None];cuff=ease(.128,.118,y)*ease(.100,.108,y);lea=lea*(1-.30*cuff)[:,None];c[m]=lea*d[:,None]*(1-on)[:,None]+linen*on[:,None]
    # a strip of linen wound round each wrist
    for n,side in(("arm_L",1),("arm_R",-1)):
        m=sh.at(n);p=pos[m];b=list(D["bones"]);H=HEADS(D);e,h=H[b.index("k_farm_L" if side>0 else "k_farm_R")],H[b.index("k_hand_L" if side>0 else "k_hand_R")];ax=h-e;L=np.linalg.norm(ax);ax/=L;t=(p-e)@ax/L;r=p-e-np.outer((p-e)@ax,ax);x=np.cross(ax,[0,0,1.]);x/=np.linalg.norm(x);z=np.cross(ax,x);a=np.arctan2(r@x,r@z);on=ease(.60,.615,t+.012*np.sin(a+1))*ease(.965,.95,t+.010*np.sin(a*2))
        k=(t*L+a/(2*np.pi)*.021)/.021;w=k-np.floor(k);roll=(.74+.34*np.sin(np.pi*np.clip(w*1.1,0,1))**.6)*np.where(w>.92,.62,1.);l=lum(c[m]);c[m]=c[m]*(1-on)[:,None]+WRAP*(roll*np.clip((l/np.median(l))**.5,.7,1.2))[:,None]*on[:,None]
    c*=np.where(sh.part>=0,sky,1.)[...,None]**1.1
    # the sun of the desert on his skin
    for n in("head","arm_L","arm_R"):m=sh.at(n);l=c[m];r=ease(1.05,1.35,l[:,0]/np.maximum(l[:,2],1e-4));c[m]=l*(1-r[:,None]*(1-TAN))
    c,N,shine=sh.full(c),sh.full(N),sh.full(shine);out(os.path.join(art,"RunaiWorker"),c);save(os.path.join(art,"RunaiWorker_Normal.png"),N)
    save(os.path.join(art,"RunaiWorker_Mask.png"),np.dstack([.22*shine,np.ones_like(shine),np.zeros_like(shine),.28+.34*shine]));print("body",{n:int(sh.at(n).sum()) for n in mine})
def HEADS(D):return D["heads"]
def trousers_fine(D,get,sh):
    """At the trousers' texels: how open the fine shape is there, its bend, its normal (as a whole picture)."""
    q,f,sk=D["0/trousers/fine_p"],D["0/trousers/fine_f"],D["0/trousers/sky"];from_=normals(q,f);e=np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]);s=np.zeros_like(q);np.add.at(s,e[:,0],q[e[:,1]]);np.add.at(s,e[:,1],q[e[:,0]]);k=np.bincount(e.ravel(),minlength=len(q));mean=s/np.maximum(k,1)[:,None];bend=((q-mean)*from_).sum(1)/.0016
    for _ in range(2):t=np.zeros(len(q));np.add.at(t,e[:,0],bend[e[:,1]]);np.add.at(t,e[:,1],bend[e[:,0]]);bend=.5*bend+.5*t/np.maximum(k,1)
    m=sh.at("trousers");idx=get(0,"trousers","idx");pos=get(0,"trousers","pos");P=(pos[idx[sh.face[m]]]*sh.b[m][...,None]).sum(1);L=(get(0,"trousers","nrm")[idx[sh.face[m]]]*sh.b[m][...,None]).sum(1);t=cKDTree(q);d,i=t.query(P,k=8);w=np.clip((from_[i]*L[:,None]).sum(2),.02,1)**2/(d+2e-3)**3;w/=w.sum(1,keepdims=True);n=(from_[i]*w[...,None]).sum(1);n/=np.linalg.norm(n,axis=1,keepdims=True);N=np.zeros((sh.h,sh.w,3));N[m]=n;return dict(sky=(sk[i]*w).sum(1),bend=(bend[i]*w).sum(1)),N,P
def normals(p,f):
    n=np.zeros_like(p);t=p[f];c=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]);[np.add.at(n,f[:,i],c) for i in range(3)];return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
def cloth(D,names,get,uv,part,art,R):
    W,H=2048,1024;sh=Sheet(W,H);mine=[n for n in names[0] if str(get(0,n,"sheet"))=="cloth"]
    for n in mine:sh.put(n,uv[0,n],get(0,n,"idx"),get(0,n,"shared"))
    a,nn,cl=dec(img("WorkerCloth_Albedo")),img("WorkerCloth_Normal"),img("WorkerCloth_Cloth");c=np.zeros((H,W,3));N=np.zeros((H,W,3))+[.5,.5,1];C=np.zeros((H,W));G=np.full((H,W),.335)
    c[:,:1024]=seen(a);N[:,:1024]=nn;C[:,:1024]=cl[...,0];green=np.interp(cl[...,1],TS.TABLE[1],TS.TABLE[0]) if np.all(np.diff(TS.TABLE[1])>=0) else np.interp(np.arange(0),[],[]);G[:,:1024]=green
    # the waistcoat: silver buttons, a braid along its edges
    p=part("waistcoat");m,P=value(sh,p,"waistcoat",p[0]);_,Q=value(sh,p,"waistcoat",p[1]);sk=value(sh,p,"waistcoat",np.clip(get(0,"waistcoat","sky"),.6,1.1))[1];btn=C[m]<.5;l=lum(c[m]);c[m]=np.where(btn[:,None],SILVER*np.clip((l/np.median(l[btn]))**.9,.35,1.5)[:,None],c[m]);G[m]*=sk;mid=np.median(G[m][~btn])
    G[m]=np.clip(mid*(G[m]/mid)**1.25,0,1);edge=np.concatenate([e for e in(rim(p),opening(p)) if len(e)]);d=cKDTree(edge).query(P)[0];outer=((Q*(P-[0,0,.022])*[1,.2,1]).sum(1)>0);b=outer*(P[:,1]>1.09);braid(c,C,m,d,b*~btn,G[m]/mid);print("waistcoat green",round(float(mid),3),"rim",len(edge))
    lift=1.06*mid
    for n in mine:
        if n=="waistcoat":continue
        m=sh.at(n);p=part(n);k=np.argwhere(m);x,y,w,h,turned=R[n];px=(k[:,1]+.5-x)/w;py=(H-k[:,0]-.5-y)/h;u,v=(py,px) if turned else (px,py);u,v=np.clip(u,0,1),np.clip(v,0,1)
        if n=="knot":
            q,f=D["0/knot/fine_p"],D["0/knot/fine_f"];PP=(p[0][p[3][sh.face[m]]]*sh.b[m][...,None]).sum(1);dd,i=cKDTree(q).query(PP,k=4);ww=1/(dd+1e-3)**3;ww/=ww.sum(1,keepdims=True);fn=normals(q,f);NN=(p[1][p[3][sh.face[m]]]*sh.b[m][...,None]).sum(1);fn=fn*np.sign((fn*(q-q.mean(0))).sum(1,keepdims=True));z=(fn[i]*ww[...,None]).sum(1);z/=np.linalg.norm(z,axis=1,keepdims=True);sky=(D["0/knot/sky"][i]*ww).sum(1);F=np.zeros((H,W,3));F[m]=z;mm,x_=to_tangent(sh,p,n,F);N[mm]=x_;c[m]=TEAL*((.55+1.0*sky)*(1+.25*z[:,1]))[:,None];continue
        g,wr=D[f"0/{n}/fine"],WRAPS(n);gn=grid_normals(g,wr);z=take(gn,u,v,wr);z/=np.linalg.norm(z,axis=1,keepdims=True);NN=(p[1][p[3][sh.face[m]]]*sh.b[m][...,None]).sum(1);z=z*np.sign(np.median((z*NN).sum(1)));F=np.zeros((H,W,3));F[m]=z;mm,x_=to_tangent(sh,p,n,F);N[mm]=x_
        s0=D[f"0/{n}/sky"];sky=take(s0,u*(1 if wr else 1),v,wr);bend=take(hollow(g,gn,wr),u,v,wr);bend=bend*np.sign((take(gn,u,v,wr)*NN).sum(1).mean())
        light=(.42+.72*np.clip(sky,0,1)**.8)*(1+.24*z[:,1])*(1+np.clip(bend,-.30,.24));threads=1+.045*noise((H,W),(150,12) if not turned else (12,150),9)[m]+.02*noise((H,W),(40,40),3)[m];light=light*threads
        if n[:4]=="sash" or n[:3]=="end":
            t=TEAL*light[:,None]*1.05;wide=.05 if n[:4]=="sash" else .064;e=np.minimum(v,1-v)*wide if n[:4]=="sash" else np.minimum(u,1-u)*wide;line=ease(.0062,.0052,np.abs(e-.0085))*ease(.0008,.0016,np.abs(np.abs(e-.0085)-.0030)+.0009)
            line=(np.abs(e-.0100)<.0016)|(np.abs(e-.0055)<.0009);t=np.where(line[:,None],THREAD*light[:,None],t)
            if n[:3]=="end":
                long=.335 if n=="end0" else .255;z0=(1-v)*long;fr=z0<.034;strand=.55+.55*np.abs(np.sin(u*wide/.0046*np.pi));t=np.where(fr[:,None],THREAD*(light*strand*np.where(z0>.030,.75,1.))[:,None],t);bar=(np.abs(z0-.050)<.0042)|(np.abs(z0-.064)<.0016);t=np.where((bar&~fr)[:,None],THREAD*light[:,None],t);bar=np.abs(z0-.0575)<.0028;t=np.where((bar&~fr)[:,None],PLUM*light[:,None]*1.3,t)
            c[m]=t
        else:
            C[m]=1;G[m]=np.clip(lift*light*(1.06 if n[:4]=="turn" else .97),0,1);c[m]=(S(.55,.55,.53)*light[:,None])
            if n=="tails":
                a=u*np.interp(v,[0,1],[.74,1.12]);full=np.interp(v,[0,1],[.74,1.12]);e=np.minimum(np.minimum(u,1-u)*full,(1-v)*.345);braid(c,C,m,e,np.ones(len(e)),light,.030)
            elif n in("turn2","turn4"):
                e=(1-v)*.056-.0255;s=(np.abs(e)<.0032);t=(np.abs(e)<.0058)&~s;q=np.where(s[:,None],PLUM*1.25,THREAD)*light[:,None];on=s|t;k=np.zeros(len(e));c[m]=np.where(on[:,None],q,c[m]);C[m]=np.where(on,0,C[m])
    c,N,G,C=[sh.full(x) for x in(c,N,G,C)]
    # the sling: two cords of twisted linen, a leather pouch and the stone in it
    x0,y0,w,h=RECT;r=(slice(H-y0-h,H-y0),slice(x0,x0+w));V,U=np.meshgrid(1-(np.arange(h)+.5)/h,(np.arange(w)+.5)/w,indexing="ij");C[r]=0;N[r]=[.5,.5,1.];assert not (sh.part[r]>=0).any()
    twist=.70+.42*np.abs(np.sin((U*26+V*40)*np.pi));cord=S(.70,.58,.41)*twist[...,None];lea=LEATHER*1.15*(1+.10*noise((h,w),(6,9),4)-.45*np.exp(-((V-.31)/.03)**2))[...,None];stone=S(.52,.50,.47)*(1+.16*noise((h,w),(9,12),8))[...,None];c[r]=np.where((V>.61)[...,None],cord,np.where((V>.34)[...,None],stone,lea))
    out(os.path.join(art,"RunaiWorkerCloth"),c);save(os.path.join(art,"RunaiWorkerCloth_Normal.png"),N);save(os.path.join(art,"RunaiWorkerCloth_Cloth.png"),np.dstack([C,np.interp(G,*TS.TABLE),np.ones_like(G),np.full_like(G,.5)]));print("cloth",{n:int(sh.at(n).sum()) for n in mine})
def braid(c,C,m,d,on,light,wide=.0125):
    """A woven border: silver, plum, silver, within `wide` of an edge (d: how far a texel is from it)."""
    a=(d<wide)&(np.asarray(on)>0);t=d/wide;col=np.where((t<.20)[:,None]|((t>.78)&(t<.97))[:,None],THREAD,PLUM*1.25);l=np.clip(np.asarray(light),.35,1.5)[:,None];x=c[m];x[a]=(col*l)[a];c[m]=x;y=C[m];y[a]=0;C[m]=y
def opening(p):
    """The edge of the coat's opening down to its first button: the innermost place in front at every height, both sides."""
    pos,nrm,_,idx=p;f=idx[(pos[idx].mean(1)[:,2]>.05)&(nrm[idx].mean(1)[:,2]>.12)];T=pos[f];o=[]
    for s in(1,-1):
        line=[]
        for y in np.arange(1.246,1.468,.004):
            x=[]
            for i,j in((0,1),(1,2),(2,0)):
                A,B=T[:,i],T[:,j];c=(A[:,1]-y)*(B[:,1]-y)<0;t=(y-A[c,1])/(B[c,1]-A[c,1]);x.append(A[c]+(B[c]-A[c])*t[:,None])
            x=np.concatenate(x);x=x[x[:,0]*s>.004]
            if len(x):a=np.abs(x[:,0]);x=x[x[:,2]>x[a<a.min()+.02][:,2].max()-.010];line.append(x[np.argmin(np.abs(x[:,0]))])          # the front of the edge, not its side
        for A,B in zip(line,line[1:]):
            if np.linalg.norm(A-B)<.05:o.append(A+(B-A)*np.linspace(0,1,6)[:,None])
    return np.concatenate(o)
def rim(p):
    """Places along the edges of a piece that is turned in at them."""
    pos,_,_,idx=p;_,w=np.unique(np.round(pos,4),axis=0,return_inverse=True);w=w.ravel();q=np.zeros((w.max()+1,3));q[w]=pos;f=w[idx];n=np.cross(q[f[:,1]]-q[f[:,0]],q[f[:,2]]-q[f[:,0]]);n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12);from collections import defaultdict
    e=defaultdict(list)
    for i,t in enumerate(f):
        for a,b in((0,1),(1,2),(2,0)):e[tuple(sorted((t[a],t[b])))].append(i)
    o=[]
    for (a,b),l in e.items():
        if a==b:continue
        if len(l)==1 or min(float(n[i]@n[j]) for i in l for j in l)<.35:L=np.linalg.norm(q[a]-q[b]);o.append(q[a]+(q[b]-q[a])*np.linspace(0,1,max(2,int(L/.002)))[:,None])
    o=np.concatenate(o);return o[~((o[:,2]>.04)&(o[:,1]<1.27)&(np.abs(o[:,0])<.13))]                       # not round buttons and pocket
def hollow(g,n,wraps):
    """Above 0 on a ridge of the cloth, below in a fold."""
    q=g.copy();ax=(0,1)
    for _ in range(6):
        a=(np.roll(q,1,0)+np.roll(q,-1,0))/2 if wraps else np.concatenate([q[:1],(q[:-2]+q[2:])/2,q[-1:]]);b=np.concatenate([a[:,:1],(a[:,:-2]+a[:,2:])/2,a[:,-1:]],1);q=.5*a+.5*b
    return ((g-q)*n).sum(2)/.0030
def save(path,a):a=(np.clip(a,0,1)*255+.5).astype(np.uint8);Image.fromarray(a,"RGBA" if a.shape[2]==4 else "RGB").save(path,compress_level=6)
def out(path,c):
    u,inv=np.unique((enc(np.clip(c,0,1))*255).round().astype(np.uint8).reshape(-1,3),axis=0,return_inverse=True);A=np.clip(grade.undo(dec(u/255.)),0,1)[inv.ravel()].reshape(c.shape);save(path+"_Albedo.png",enc(A));save(path+"_Emission.png",enc(TS.FLOOR*A/TS.SCALE))
if __name__=="__main__":main(*sys.argv[1:4])
