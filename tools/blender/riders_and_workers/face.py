"""face.py - a normal man's head for the Worker: the Scout's, shaved, in the page's colours.

His face is the one the Scout has in the game. What was the ground of the Scout's beard is drawn in to a jaw and painted
as skin with a day's stubble; of his hair the part that shows under a hood is kept."""
import paths
from soldier_heads import *
import sheet as SH
from scipy.spatial import cKDTree
B=paths.TECH
dec=lambda c:np.where(c<=.04045,c/12.92,((np.maximum(c,0)+.055)/1.055)**2.4);enc=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
def as_painted(albedo):
    """The game's sheet back to the colours it was painted in: SoldierGradeUndo's other way round, for the Scout's own table."""
    L=dec(SH.read(B+"Age0/Buildings/Fortress/Units/Scout/Art/ScoutGradeUndo.png")[::-1]).reshape(25,25,25,3)                   # [g][b][r]
    g,b,r=np.meshgrid(np.arange(25),np.arange(25),np.arange(25),indexing="ij");src=(np.stack([r,g,b],-1)/24.)**2;t=cKDTree(np.sqrt(L.reshape(-1,3)));q=np.sqrt(dec(albedo).reshape(-1,3));u,inv=np.unique(np.round(q*255).astype(int),axis=0,return_inverse=True);d,i=t.query(u/255.,k=8);w=1/(d+.004)**3;w/=w.sum(1,keepdims=True);p=(np.sqrt(src.reshape(-1,3))[i]*w[...,None]).sum(1)**2;return enc(p[inv.ravel()]).reshape(albedo.shape)
SKIN=A([.835,.645,.505]);STUBBLE=A([.470,.375,.320])
AXIS=.02                                                            # his face is measured round an upright line this far ahead of the joint
def jaw():
    """What the Scout's beard hid: the jaw, the chin and the throat, from ear to ear. Metres from the joint of the head."""
    T=np.radians(np.linspace(-128,128,25));d=np.abs(np.degrees(T));at=lambda *k:np.interp(d,[0,15,30,45,60,75,90,105,120,130],k)
    top=at(-.010,-.005,.006,.012,.015,.019,.024,.031,.040,.046);chin=at(-.050,-.049,-.045,-.039,-.031,-.021,-.008,.008,.022,.030)
    r0=at(.1050,.1050,.1005,.0970,.0940,.0905,.0870,.0850,.0800,.0760)+.0012;r1=at(.1000,.0985,.0900,.0820,.0775,.0760,.0765,.0770,.0740,.0720);rows=[(r0,top),(r0*.62+r1*.38+.0022,top*.55+chin*.45),(r1+.0005,chin*.88+top*.12),(r1-.0065,chin-.0055),(r1*.70+.004,chin-.0105)]
    P=[np.stack([r*np.sin(T),y,AXIS+r*np.cos(T)],1) for r,y in rows]
    for y,R in((-.062,.058),(-.13,.060)):P.append(np.stack([R*np.sin(T),np.full(len(T),y)+np.where(d>60,(d-60)/70*.03,0)*(y>-.1),-.004+R*np.cos(T)],1))
    n=len(T);v=np.concatenate(P);f=[];uv=[]
    for i in range(len(P)):
        for j in range(n):uv.append((.02+.96*j/(n-1),1-(.02+.96*i/(len(P)-1))))
    for i in range(len(P)-1):
        for j in range(n-1):a=i*n+j;f+=[(a,a+n,a+n+1),(a,a+n+1,a+1)]
    m=Mesh(v,np.zeros_like(v),A(uv),np.zeros((len(v),4),int),np.tile([1.,0,0,0],(len(v),1)),A(f));m.nrm=m.fresh_normals(False)
    if (m.nrm[:n]*(v[:n]-[0,0,AXIS])).sum()<0:m.idx=m.idx[:,::-1];m.nrm=m.fresh_normals(False)
    return Mesh.join(m,neck())
def neck():
    """All the way round, up into the hair at his nape."""
    T=np.linspace(0,2*np.pi,17);rows=[(.045,.0600,-.022),(.0,.0585,-.016),(-.05,.0570,-.009),(-.09,.0580,-.006),(-.14,.0640,-.006)];n=len(T);v=np.concatenate([np.stack([R*np.sin(T),np.full(n,y),z+R*np.cos(T)],1) for y,R,z in rows]);uv=A([(.02+.96*j/(n-1),1-(.02+.96*i/(len(rows)-1))) for i in range(len(rows)) for j in range(n)]);f=[]
    for i in range(len(rows)-1):
        for j in range(n-1):a=i*n+j;f+=[(a,a+n,a+n+1),(a,a+n+1,a+1)]
    m=Mesh(v,np.zeros_like(v),uv,np.zeros((len(v),4),int),np.tile([1.,0,0,0],(len(v),1)),A(f));q=v-np.repeat(A([[0,y,z] for y,_,z in rows]),n,0);m.nrm=q/np.linalg.norm(q,axis=1,keepdims=True)
    if (m.fresh_normals(False)*m.nrm).sum()<0:m.idx=m.idx[:,::-1]
    return m
def head(at,scale=1.,bare=False):
    """[(mesh, sheet)] on the joint `at`, all of it on bone 0: the Scout's skin, the jaw, and of his hair what shows under
    a hood, or all of it on a bare head."""
    o,bones,H=bodies("Scout");m=o["Scout_Body"];h=bones.index("head");w=(m.jw*(m.ji==h)).sum(1);g=m.only(w>.5);p=g.parts();J=H[h];order=sorted(range(p.max()+1),key=lambda k:-(p[g.idx]==k).all(1).sum());skin,_,hair=order[:3]
    c=as_painted(SH.read(F["Scout"]+"_Albedo.png"));plain=np.ones((48,150,3))*SKIN;
    top=[k for k in range(p.max()+1) if k!=skin and g.pos[p==k][:,1].max()-J[1]>.110 and g.uv[p==k].size] if bare else [hair];ring=[k for k in top if (p[g.idx]==k).all(1).sum()==54];top=[k for k in top if k not in ring]
    out=[(g.only(p==skin),(c,c*0)),(g.only(np.isin(p,top)),(c,c*0)),(jaw(),(plain,plain*0))]
    # what hung in rags under the beard is cut off along the jaw that is there now
    from riders import clipped
    x=out[0][0];x.ji[:]=0;x.jw[:]=0;x.jw[:,0]=1
    def above(v):q=v-J;t=np.degrees(np.abs(np.arctan2(q[:,0],q[:,2]-AXIS)));return np.where(t<118,q[:,1]-np.interp(t,[0,15,30,45,60,75,90,105,118],[-.0130,-.0085,.0025,.0085,.0115,.0155,.0205,.0275,.036]),1.)
    out[0]=(clipped(x,above),out[0][1])
    for i,(x,_) in enumerate(out):x.pos=(x.pos-(J if i<2 else 0))*scale+A(at);x.ji[:]=0;x.jw[:]=0;x.jw[:,0]=1
    return out
def painted(m,sheet,fn,grow=3):
    """Paints a sheet by where each spot of it lies on the mesh: fn(places, normals, colours) -> colours."""
    H,W=sheet.shape[:2];got=np.zeros((H,W),bool);out=sheet.copy()
    for t in m.idx:
        u=np.stack([m.uv[t,0]*W-.5,(1-m.uv[t,1])*H-.5],1);lo=np.maximum(np.floor(u.min(0)-1).astype(int),0);hi=np.minimum(np.ceil(u.max(0)+1).astype(int),[W-1,H-1]);X,Y=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1));e=(u[1]-u[0])[0]*(u[2]-u[0])[1]-(u[1]-u[0])[1]*(u[2]-u[0])[0]
        if abs(e)<1e-9:continue
        b=((X-u[0,0])*(u[2]-u[0])[1]-(Y-u[0,1])*(u[2]-u[0])[0])/e;c=((u[1]-u[0])[0]*(Y-u[0,1])-(u[1]-u[0])[1]*(X-u[0,0]))/e;a=1-b-c;q=(a>-.02)&(b>-.02)&(c>-.02)
        if not q.any():continue
        k=np.stack([a[q],b[q],c[q]],1);out[Y[q],X[q]]=fn(k@m.pos[t],k@m.nrm[t],sheet[Y[q],X[q]]);got[Y[q],X[q]]=True
    from scipy.ndimage import distance_transform_edt
    d,(iy,ix)=distance_transform_edt(~got,return_indices=True);q=(d>0)&(d<=grow);out[q]=out[iy[q],ix[q]];return out
def clean_shaven(at,stubble=.22):
    """No beard: clean skin where the Scout has one, a day's stubble on it, his own mouth."""
    ease=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
    def fn(p,n,c):
        q=p-A(at);t=np.degrees(np.abs(np.arctan2(q[:,0],q[:,2]-AXIS)));line=np.interp(t,[0,14,24,40,58,74,88,100,180],[.043,.042,.038,.030,.027,.033,.050,.066,.066]);s=ease((line-q[:,1])/.014+.5)
        lips=1-ease((np.hypot(q[:,0]/.034,(q[:,1]-.009)/.0125)-.86)/.30);lips*=(q[:,2]>.095)
        under=ease((-.10-n[:,1])/.55);shade=1.02-.30*under-.05*ease((t-55)/50);clean=SKIN*shade[:,None];red=np.exp(-((t-34)/16)**2-((q[:,1]-.045)/.02)**2)[:,None]*.05;clean=clean*(1+red*A([1,-.6,-.6]));few=(stubble*ease((q[:,1]+.105)/.045))[:,None];beard=clean*(1-few)+STUBBLE*few*shade[:,None];k=(s*(1-lips))[:,None];o=c*(1-k)+beard*k
        return np.clip(o,0,1)
    return fn
