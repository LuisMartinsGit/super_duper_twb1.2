"""tailor.py - the Worker of the Alanthor: the same man, tailored, with a hat.

The jacket is cut like the upper part of the Alanthor Scout's coat, in the player's colour, with a standing collar and
a row of brass buttons; below the belt the tunic, a half apron, the pouches and the boots are the review page's Worker's.
The hat is felt, its band in the player's colour."""
import paths
from dress import *
from riders import clipped,surface
from scipy.spatial import cKDTree
dec,enc=face.dec,face.enc
LINEN,BRASS,FELT=A([.86,.83,.75]),A([.80,.62,.30]),A([.560,.455,.335])
CLOTH=.300                                                              # how light the player's cloth is on the page, linear; .335 is his colour as it is
grey=lambda g:enc(np.clip(g,.015,.70))[...,None]*A([1.,1.,1.])
ease=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
TILT,SEAT=qaxis([1.,0,0],-7.),A([0,.150,.004])                          # his hat sits a little to the back, so that his face is seen from above
def ringed(rows,uv,closed=True):
    """A surface out of rings of places (rows, columns, 3); the pictures's places go with it."""
    R,C=rows.shape[:2];v=rows.reshape(-1,3);f=[]
    for i in range(R-1):
        for j in range(C-1):a=i*C+j;f+=[(a,a+C,a+C+1),(a,a+C+1,a+1)]
    f=A(f);n=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]);ok=np.linalg.norm(n,axis=1)>1e-10;m=Mesh(v,np.zeros_like(v),uv.reshape(-1,2),np.zeros((len(v),4),int),np.tile([1.,0,0,0],(len(v),1)),f[ok]);k=np.round(v/1e-5).astype(np.int64);_,g=np.unique(k,axis=0,return_inverse=True);g=g.ravel();t=np.zeros((g.max()+1,3));np.add.at(t,g[f.ravel()],np.repeat(n,3,0));m.nrm=unit(t[g]+1e-12);return m
def outward(m,c):
    """Its faces look away from c (a place or one for each corner)."""
    if ((m.pos-c)*m.nrm).sum()<0:m.idx=m.idx[:,::-1];m.nrm=-m.nrm
    return m
def hat(at):
    """A felt hat with a round crown and a short brim, rolled up at the sides and behind: (mesh, colour, mask) with a picture of its own."""
    n=28;T=np.radians(np.linspace(180,540,n+1));s,c=np.sin(T),np.cos(T);ax,bz=.1105,.1300
    crown=[(.000,1.000),(.016,1.004),(.030,1.000),(.052,.975),(.074,.915),(.092,.800),(.104,.600),(.109,.330),(.1095,.0)]
    rows=[];pinch=lambda h:ease((h-.045)/.05)
    for h,k in crown:
        x,z=ax*k*s,bz*k*c;x=x*(1-.16*pinch(h)*np.clip(c,0,1)**2);y=np.full(n+1,h)-.0065*pinch(h)*np.exp(-(x/.026)**2)*(k<.85)+.008*pinch(h)*(-c)*k;rows.append(np.stack([x,y,z],1))
    crown_=A(rows)
    def brim(t,under=0.):
        r=.058+.010*np.clip(c,0,1)**2-.004*np.clip(-c,0,1);x,z=(ax+r*t)*s,(bz+r*t)*c;roll=.034*np.abs(s)**2.2+.026*np.clip(-c,0,1)**2;y=roll*t**2.1-.013*np.clip(c,0,1)**2*t**1.4;return np.stack([x,y-under,z],1)
    top=A([brim(t) for t in(0,.28,.55,.80,.96)]+[brim(1.02,.003)]);low=A([brim(1.02,.003)]+[brim(t,.0065) for t in(.94,.70,.40,0)]+[np.stack([ax*.93*s,np.full(n+1,.012),bz*.93*c],1)])
    # the picture: crown 0..0.42 from below, brim above and below it; the band is a ring of its own
    U=np.linspace(0,1,n+1);uv=lambda a,b,k:np.stack([np.tile(.01+.98*U,(k,1)),np.repeat(np.linspace(a,b,k)[:,None],n+1,1)],-1)
    m1=outward(ringed(crown_,uv(.03,.42,len(crown_))),A([0,.03,0]));m2=ringed(top,uv(.47,.70,len(top)));m2=m2 if m2.nrm[:,1].sum()>0 else outward(m2,A([0,-9,0]));m3=ringed(low,uv(.74,.97,len(low)));m3=m3 if m3.nrm[:,1].sum()<0 else outward(m3,A([0,9,0]))
    b=[(.001,1.035),(.004,1.050),(.028,1.046),(.031,1.028)];band=outward(ringed(A([np.stack([ax*k*s*(1-.0*c),np.full(n+1,h),bz*k*c],1) for h,k in b]),np.stack([np.tile(.01+.98*U,(4,1)),np.repeat(A([.02,.12,.88,.98])[:,None],n+1,1)],-1)),A([0,.015,0]))
    def sit(m):m.pos=qrot(np.tile(TILT,(len(m.pos),1)),m.pos)+SEAT+A(at);m.nrm=qrot(np.tile(TILT,(len(m.nrm),1)),m.nrm);return m
    H,W=160,256;r=np.random.default_rng(3);v=1-(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;from scipy.ndimage import gaussian_filter
    cloud=gaussian_filter(r.normal(size=(H,W)),7,mode="wrap");cloud/=cloud.std();fuzz=gaussian_filter(r.normal(size=(H,W)),.8,mode="wrap");fuzz/=fuzz.std();L=np.ones((H,W));vv=np.tile(v[:,None],(1,W))
    q=vv<.445;h=np.clip((vv-.03)/.39,0,1);L[q]=(.80+.30*ease(h*1.25)-.10*np.exp(-((h-.93)/.10)**2))[q]                      # the crown: dark over the band, light on its shoulder
    q=(vv>=.445)&(vv<.72);h=np.clip((vv-.47)/.23,0,1);L[q]=(.70+.38*ease(h/.8)+.16*np.exp(-((h-.95)/.06)**2))[q]              # the brim above: dark at the crown, light at its edge
    q=vv>=.72;h=np.clip((vv-.74)/.23,0,1);L[q]=(.72-.32*ease(h))[q]
    L=L*(1+.035*cloud+.018*fuzz);col=np.clip(FELT*L[...,None],0,1);bh=np.zeros((48,128));y=(np.arange(48)+.5)/48;g=CLOTH*1.02*(1-.30*np.clip(np.abs(y-.5)*2,0,1)**3)[:,None]*np.ones((48,128));bc=grey(g);bm=np.dstack([np.ones((48,128)),bh,bh])
    # a brass pin on the band, at his left
    a=np.radians(62);d=A([np.sin(a),0,np.cos(a)]);p0=A([ax*1.055*d[0],.0155,bz*1.055*d[2]]);nn=unit(A([d[0]/ax,0,d[2]/bz]));t=unit(np.cross([0,1,0],nn));ring=np.linspace(0,2*np.pi,9);disc=A([[p0+(t*np.cos(x)+A([0,1.,0])*np.sin(x))*R+nn*o for x in ring] for R,o in((.0165,-.002),(.0150,.0045),(.0,.0060))]);pin=outward(ringed(disc,np.stack([np.tile(.1+.8*ring/6.2832,(3,1)),np.repeat(A([.1,.5,.9])[:,None],9,1)],-1)),p0-nn*.1);pc=np.clip(BRASS*np.interp(1-(np.arange(24)+.5)/24,[0,.5,1],[.62,.95,1.18])[:,None,None]*np.ones((24,24,1)),0,1)
    z=lambda x:np.zeros_like(x);return [(sit(m1),(col,z(col))),(sit(m2),(col,z(col))),(sit(m3),(col,z(col))),(sit(band),(bc,bm)),(sit(pin),(pc,z(pc)))]
def lowered(m,at):
    """The neck of the jacket comes down in front, for his chin and his throat."""
    r=np.hypot(m.pos[:,0],m.pos[:,2]+.004);f=ease((.150-r)/.070)*(m.pos[:,1]>1.40);t=np.clip(m.pos[:,2]/np.maximum(r,1e-6),-1,1);m.pos[:,1]-=f*(.020+.022*ease((t+.2)/1.1));return m
def collar(jacket):
    """A standing collar, open in front, with a hand's breadth of linen inside it: [(mesh, pictures)]."""
    P,N=surface(jacket,120000);q=(N[:,1]>.15)&(P[:,1]>1.38);P=P[q];rr=np.hypot(P[:,0],P[:,2]+.004);az=np.degrees(np.arctan2(P[:,0],P[:,2]+.004));n=24;gap=9.;mid=7.;T=np.linspace(mid+gap,mid+360-gap,n+1);y=[]
    for t in T:
        d=np.abs((az-t+180)%360-180);k=(d<9)&(np.abs(rr-.094)<.007);y.append(P[k,1].mean() if k.any() else np.nan)
    y=A(y);y=np.where(np.isfinite(y),y,np.nanmean(y));y=np.convolve(np.r_[y[0],y,y[-1]],[.25,.5,.25],"valid");a=np.radians(T);s,c=np.sin(a),np.cos(a);back=np.clip(-c,0,1);end=np.minimum(T-T[0],T[-1]-T);round_=ease(end/16);hgt=(.030+.016*back)*(.55+.45*round_)
    ring=lambda R,h:np.stack([R*s,y+h,-.004+R*c],1);rows=A([ring(.0985,-.006),ring(.0955,.006),ring(.0905,.0)+np.stack([0*s,hgt*.70,0*s],1),ring(.0885,.0)+np.stack([0*s,hgt,0*s],1),ring(.0835,.0)+np.stack([0*s,hgt+.001,0*s],1),ring(.0815,-.010)]);U=np.linspace(.03,.97,n+1);V=A([.04,.20,.62,.80,.90,.98]);m=ringed(rows,np.stack([np.tile(U,(6,1)),np.repeat(V[:,None],n+1,1)],-1))
    top=m.nrm[(3*(n+1)):(4*(n+1))]@A([0,1.,0]);m=m if top.sum()>0 else Mesh(m.pos,-m.nrm,m.uv,m.ji,m.jw,m.idx[:,::-1])
    H=64;v=1-(np.arange(H)+.5)/H;g=CLOTH*np.interp(v,[0,.10,.45,.72],[.62,.86,1.05,1.10]);c1=np.repeat(grey(g)[:,None],64,1);k=np.repeat(((v<.70)|(v>.93))[:,None]*1.,64,1);c1=c1*k[...,None]+(1-k[...,None])*LINEN*np.interp(v,[.68,.76,.92,1],[.86,1.02,.95,.6])[:,None,None];cm=np.dstack([k,k*0,k*0])
    li=A([ring(.0800,-.012),ring(.0790,.0)+np.stack([0*s,hgt+.0065,0*s],1),ring(.0745,.0)+np.stack([0*s,hgt+.0068,0*s],1),ring(.0735,-.020)]);l=ringed(li,np.stack([np.tile(U,(4,1)),np.repeat(A([.05,.45,.60,.97])[:,None],n+1,1)],-1));top=l.nrm[(n+1):(2*(n+1))]@A([0,1.,0]);l=l if top.sum()>0 else Mesh(l.pos,-l.nrm,l.uv,l.ji,l.jw,l.idx[:,::-1]);lc=np.clip(np.repeat((LINEN*np.interp(v,[0,.45,.62,1],[.66,1.03,1.0,.42])[:,None])[:,None],24,1),0,1);return [(m,(c1,cm)),(l,(lc,lc*0))]
def terms(p,n):
    """What the light of his jacket is told by: place and the way the cloth looks."""
    return np.stack([np.ones(len(p)),np.abs(p[:,0]),p[:,1]-1.25,p[:,2],n[:,1],n[:,2],(p[:,1]-1.25)**2,p[:,0]**2,n[:,1]**2,(p[:,1]-1.25)*n[:,1]],1)
def pieces(u):
    r=Scout("Ragged");R=rehand(u,r);s=Scout("Scout");on=fitted(u,s,R);p=u.mesh.parts();m=u.mesh;W=u["weapon"];jacket=lowered(on([max(s.ids(lambda k:s.lead[k] in("chest","spine")),key=lambda k:s.tri[k])]),u.head[u["k_head"]]);cuffs=on([25,31,137,138]);low=on(s.ids(lambda k:s.lead[k].startswith(("thigh","shin","foot","toe")) and s.hi[k][1]<1.12 and s.lo[k][1]<.62));low=clipped(low,lambda v:.885-v[:,1]);t=ease((low.pos[:,1]-.70)/.16);low.pos[:,0]*=1-.07*t;low.pos[:,2]*=1-.07*t;fist=on(s.ids(lambda k:s.lead[k]=="hand.R" and s.tri[k]>100))
    # of the page's Worker: from the belt down
    lead=A([np.bincount(m.ji[p==k].ravel(),weights=m.jw[p==k].ravel(),minlength=len(u.bones)).argmax() for k in range(p.max()+1)]);names=[u.bones[i] for i in lead];lo=A([m.pos[p==k].min(0) for k in range(p.max()+1)]);hi=A([m.pos[p==k].max(0) for k in range(p.max()+1)]);tri=A([(p[m.idx]==k).all(1).sum() for k in range(p.max()+1)]);ids=range(p.max()+1)
    tunic=max((k for k in ids if lo[k][1]<.72 and hi[k][1]>1.4),key=lambda k:tri[k]);apron=max((k for k in ids if lo[k][1]<.70 and 1.2<hi[k][1]<1.4),key=lambda k:tri[k]);hips=[k for k in ids if names[k]=="k_pelvis" and hi[k][1]<1.09];cut=lambda v:1.030-v[:,1]
    skirt=clipped(m.only(p==tunic),cut);half=clipped(m.only(p==apron),lambda v:1.022-v[:,1]);belt=m.only(np.isin(p,hips));tool=m.only(m.ji[:,0]==W)
    # his waist is slimmer than the dwarf's was: belt, tunic and apron come in to the jacket
    q=(jacket.pos[:,1]<1.06)&(np.abs(jacket.pos[:,0])<.25);b=max(hips,key=lambda k:tri[k]);bx=np.ptp(m.pos[p==b][:,0])/2;bz=np.ptp(m.pos[p==b][:,2])/2;kx,kz=(np.ptp(jacket.pos[q][:,0])/2+.016)/bx,(np.ptp(jacket.pos[q][:,2])/2+.016)/bz;cz=jacket.pos[q][:,2].min()/2+jacket.pos[q][:,2].max()/2;print(f"   his waist: {np.ptp(jacket.pos[q][:,0]):.3f} by {np.ptp(jacket.pos[q][:,2]):.3f}, belt times {kx:.2f}, {kz:.2f}")
    for x in(skirt,half,belt):t=ease((1.0-x.pos[:,1])/.33);ex,ez=kx+(.93-kx)*t,kz+(.93-kz)*t;x.pos[:,0]*=ex;x.pos[:,2]=x.pos[:,2]*ez+cz;x.nrm=unit(x.nrm/np.stack([ex,0*ex+1,ez],1))
    return dict(jacket=jacket,cuffs=cuffs,fr=fist,fl=mirrored(fist,u,"k_hand_L"),skirt=skirt,half=half,belt=belt,low=low,tool=tool)
def dressed(log=print):
    old,u=worker.build(lambda *a:None,True);g=pieces(u);at=u.head[u["k_head"]];chest,hd=u["k_chest"],u["k_head"];page=(SH.read(paths.PAGE+"worker_c.webp"),SH.read(paths.PAGE+"worker_m.webp"));c=face.as_painted(SH.read(F["Scout"]+"_Albedo.png"));k=SH.read(F["Scout"]+"_Cloth.png");coat=(c,k*A([1.,0,0])[:k.shape[2]] if k.shape[2]==3 else k[...,:3]*A([1.,0,0]));own=(c,c*0)
    H=hat(at);col=collar(g["jacket"]);parts=face.head(at,1.,True)
    # of his hair what the hat leaves free
    under=lambda v:.006-qrot(np.tile(qinv(TILT),(len(v),1)),v-SEAT-at)[:,1]
    for i in(0,1):
        m,pc=parts[i];x=m.copy();x.ji[:]=0;x.jw[:]=0;x.jw[:,0]=1
        if i==1:parts[i]=(clipped(x,under),pc)
        else:parts[i]=(clipped(x,lambda v:under(v)+.012),pc)
    for m,_ in parts+H:m.ji[:]=0;m.jw[:]=0;m.jw[:,0]=1;m.ji[:,0]=hd
    for m,_ in col:m.ji[:]=0;m.jw[:]=0;m.jw[:,0]=1;m.ji[:,0]=chest
    L=lambda x:dec(np.clip(x,0,1))@A([.2126,.7152,.0722])
    def green(t):
        """The page's green tunic: which of it is cloth (its hem is linen)."""
        c,m=t;l=L(c);q=np.clip(((c[...,1]-c[...,0])-.012)/.035,0,1);q=np.where(l<.12,1.,q);return [c,np.dstack([q,q*0,q*0])]
    ms=[g["jacket"],g["cuffs"],g["fr"],g["fl"],g["skirt"],g["half"],g["belt"],g["low"],g["tool"]]+[m for m,_ in col]+[m for m,_ in parts]+[m for m,_ in H];keep=[m.uv.copy() for m in ms]
    for f in np.arange(1.0,.5,-.02):
        P=SH.Pack(3);P.add(g["jacket"],coat,f*1.32);[P.add(g[n],own,f) for n in("cuffs","fr","fl","low")];P.add(g["skirt"],page,f,green);[P.add(g[n],page,f) for n in("half","belt","tool")];cache={}
        for m,pc in col:P.add(m,pc,1.)
        for m,pc in parts:P.add(m,cache.setdefault(id(pc[0]),pc),1.25)
        for m,pc in H:P.add(m,cache.setdefault(id(pc[0]),pc),1.)
        o=P.make(1024,1024,lambda *a:None)
        if o is not None:log(f"the tailored Worker's sheet at {f:.2f}");break
        for m,q_ in zip(ms,keep):m.uv=q_
    for i in(0,2):o[0]=face.painted(parts[i][0],o[0],face.clean_shaven(at))
    # --- the jacket: the painted folds stay, the shadows of scarf, straps and belt go
    j=g["jacket"];r=np.random.default_rng(1);fi=j.idx[np.repeat(np.arange(len(j.idx)),12)];w=r.dirichlet([1,1,1],len(fi));pp=np.einsum("fi,fij->fj",w,j.pos[fi]);nn=unit(np.einsum("fi,fij->fj",w,j.nrm[fi]));tt=np.einsum("fi,fij->fj",w,j.uv[fi]);yy,xx=np.clip(((1-tt[:,1])*1024).astype(int),0,1023),np.clip((tt[:,0]*1024).astype(int),0,1023);l=L(o[0][yy,xx]);dye=o[1][yy,xx,0]>.5;A_=terms(pp,nn);k=np.linalg.lstsq(A_[dye],np.log(l[dye]+.01),rcond=None)[0]
    for _ in range(25):e=np.log(l[dye]+.01)-A_[dye]@k;w_=np.where(e>0,.72,.28)/np.maximum(np.abs(e),.03);sw=np.sqrt(w_)[:,None];k=np.linalg.lstsq(A_[dye]*sw,np.log(l[dye]+.01)*sw[:,0],rcond=None)[0]
    mid=np.exp(np.median(A_[dye]@k))
    def cloth(p,n,x):
        c,m=x[:,:3],x[:,3:];E=np.exp(terms(p,n)@k);l=L(c);rel=np.clip((l+.01)/E,.80,1.16);q=m[:,0]>.5;q=q|((p[:,1]>1.375)&(p[:,2]>0));base=np.clip((E/mid)**.42,.78,1.22)*rel;front=(n[:,2]>.25)&(p[:,2]>.05)
        # the placket goes up to his throat, with a button every five centimetres
        w=p[:,0]-.004;front=((n[:,2]>.25)&(p[:,2]>.05)&(p[:,1]>1.02))*1.;on=lambda x,e=.0022:np.clip(x/e+.5,0,1);flat=np.clip((E/mid)**.42,.78,1.22);near=front*on(.026-np.abs(w-.016),.006);strip=front*on(w)*on(.032-w);line=front*np.maximum(np.exp(-(w/.0021)**2),.8*np.exp(-((w-.032)/.0019)**2))
        base=base*(1-near)+flat*near;base=base*(1+.10*strip)*(1-.40*line);q=np.maximum(q*1.,strip);by=1.082+.0525*np.round((p[:,1]-1.082)/.0525);d=np.hypot(w-.016,p[:,1]-by);ok=front*(by>1.05)*(by<1.475);b=ok*on(.0094-d,.0024);shade=ok*on(.0132-d,.006)*(1-b);lit=np.clip(1.02+((p[:,1]-by)-(w-.016)*.6)/.0092*.26,.6,1.3)
        o=x.copy();o[:,:3]=c*(1-q[:,None])+grey(CLOTH*base*(1-.32*shade))*q[:,None];o[:,3]=np.maximum(m[:,0]*(1-q),q)*(1-b);o[:,:3]=o[:,:3]*(1-b[:,None])+np.clip(BRASS*lit[:,None],0,1)*b[:,None];return o
    def below(p,n,x):
        """The tunic under the belt: smooth cloth in soft folds, dark under the belt."""
        t=np.degrees(np.arctan2(p[:,0],p[:,2]));d=np.clip((1.02-p[:,1])/.34,0,1);fold=np.sin(np.radians(t*9)+1.1*np.sin(np.radians(t*2)))*(.05+.09*d);b=(1.02-.30*np.exp(-((1.0-p[:,1])/.045)**2)*(p[:,1]<1.01)+fold)*np.where(p[:,1]>1.0,.70,1.);o=x.copy();q=np.where(p[:,1]>.735,1.,x[:,3]);o[:,:3]=np.clip(x[:,:3]*1.16,0,.90)*(1-q[:,None])+grey(CLOTH*np.clip(b,.5,1.2))*q[:,None];o[:,3]=q;return o
    both=face.painted(j,np.dstack(o),cloth);both=face.painted(g["skirt"],both,below);o=[both[...,:3],both[...,3:]]
    u.mesh=Mesh.join(*ms);u.name="worker";return u,o
