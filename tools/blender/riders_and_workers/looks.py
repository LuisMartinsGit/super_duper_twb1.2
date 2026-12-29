"""looks.py - the riders' levels and barding tiers, on a sheet of their own (Gear) that both share."""
from gear import *
import sheet as SH, mailtex
def crest(u,uv):
    """A horsehair crest in the player's colour over the helmet's ridge, down to his neck."""
    arc=A([(.13,2.800),(.115,2.862),(.07,2.900),(.01,2.915),(-.05,2.905),(-.11,2.875),(-.155,2.825),(-.180,2.760),(-.195,2.690),(-.215,2.620),(-.245,2.560)]);n=len(arc)
    tall=A([.035,.075,.100,.112,.115,.112,.105,.098,.090,.075,.030]);wide=A([.012,.020,.025,.027,.028,.028,.027,.025,.023,.019,.010])*1.15;t=np.gradient(arc,axis=0);t/=np.linalg.norm(t,axis=1,keepdims=True);out=np.stack([-t[:,1],t[:,0]],1);out*=np.sign((out*(arc-A([0,2.74]))).sum(1,keepdims=True)+1e-9)
    prof=[(-1.,-.012,.0),(-1.05,.45,.45),(-.62,.86,.86),(0.,1.,1.),(.62,.86,.86),(1.05,.45,.45),(1.,-.012,.0)];pos,U,ji,jw=[],[],[],[];(u0,u1),(v0,v1)=uv
    for i in range(n):
        for x,h,v in prof:
            p=arc[i]+out[i]*tall[i]*h*(1+.05*(-1)**i*(h>.5));pos.append((x*wide[i],p[1],p[0]));U.append((u0+(u1-u0)*i/(n-1),v0+(v1-v0)*v));k=np.clip((i-6)/4,0,1);ji.append([u["k_head"],u["tress1"],0,0]);jw.append([1-k*.8,k*.8,0,0])
    m=len(prof);f=[]
    for i in range(n-1):
        for j in range(m-1):a=i*m+j;f+=[(a,a+m,a+m+1),(a,a+m+1,a+1)]
    f+=[(0,j,j+1) for j in range(1,m-1)]+[((n-1)*m,(n-1)*m+j+1,(n-1)*m+j) for j in range(1,m-1)]
    o=Mesh(A(pos,float),np.zeros((len(pos),3)),A(U,float),A(ji),A(jw,float),A(f));nn=o.fresh_normals(False)
    if (nn*(o.pos-o.pos.mean(0))).sum()<0:o.idx=o.idx[:,::-1];nn=o.fresh_normals(False)
    o.nrm=nn;return o
def even_cloth(sheet_c,sheet_m,size=60):
    """An even, light patch of plain cloth on a sheet: (u0,u1),(v0,v1)."""
    from scipy.ndimage import uniform_filter
    c=SH.read(sheet_c)[...,1];m=SH.read(sheet_m)[...,0];h,w=c.shape;a=uniform_filter(m,size);b=uniform_filter(c,size);v=uniform_filter(c*c,size)-b*b;s=np.where((a>.995)&(b>.66)&(b<.80),v,9);y,x=np.unravel_index(s.argmin(),s.shape);r=size/2-3;return ((x-r)/w,(x+r)/w),(1-(y+r)/h,1-(y-r)/h)
def steel(tiles):
    """Plates that lay under others carry their dark: it is taken off, gold and steel stay as they are painted."""
    c,m=tiles;L=c@A([.30,.59,.11]);sat=(c.max(-1)-c.min(-1))/np.maximum(c.max(-1),1e-3);g=np.clip((sat-.18)/.15,0,1);want=(1-g)*(.36+.62*L)+g*np.maximum(L,.20+.72*L);k=np.clip(want,0,1)/np.maximum(L,.02);tone=A([.60,.63,.67]);d=np.clip((.10-L)/.08,0,1)[...,None]*(1-g)[...,None];o=c*k[...,None];return [np.clip(o*(1-d)+tone*want[...,None]/(tone@A([.30,.59,.11]))*d,0,1),np.dstack([m[...,0]*0,m[...,1],np.maximum(m[...,2],.0)])]
def outrider(O,op,C,cp):
    horse=pick(O,op,[21]);skin=surface(horse);cloth=surface(pick(O,op,[21,19]));H=lambda ids:borrowed(pick(C,cp,ids),C,O,.875)
    head=pushed(H([74,81]),surface(pick(O,op,[21])),.008);front=pushed(H([40,86,28,126,30,128,78]),surface(pick(O,op,[21,20])),.014);low=pushed(H([34,115,31,132,33,131,61]),surface(horse),.016)
    neck=pushed(H([50,58,62,63]),surface(pick(O,op,[21,32])),.006);rump=pushed(H([32,130,71,112,46,29,135,107,43,36,116,66]),cloth,.014)
    n1=O.head[O["neck1"]];n3=O.head[O["neck3"]];ax=(n3-n1)/np.linalg.norm(n3-n1);chain=welded(rolled(mail(O,horse,["neck1","neck2","neck3"],lambda q:(q-n1)@ax-.10,lambda q:.80-(q-n1)@ax,.014),ax,n1,1.))
    K=lambda ids,w=.88:borrowed(pick(C,cp,ids),C,O,w)
    cuirass=pushed(K([48,47]),surface(pick(O,op,[28,27])),.010);arms=seated(K([20,123,15,141,21,143],.92),surface(pick(O,op,[16,73,10,72])),.008);legs=seated(K([24,110],.92),surface(pick(O,op,[55,17,15])),.010)
    hair=crest(O,even_cloth(ART+"outrider_c.webp",ART+"outrider_m.webp"))
    G="Gear";return {"Barding_1":[(G,head),(G,front)],"Barding_2":[(G,head),(G,front),("Mail",chain)],"Barding_3":[(G,head),(G,front),("Mail",chain),(G,neck),(G,low),(G,rump)],"Level_2":[(G,cuirass)],"Level_3":[(G,cuirass),(G,arms),(G,legs),("OutriderCloth",hair)]}
def cataphract(C,cp):
    horse=pick(C,cp,[35]);P=lambda ids:pick(C,cp,ids);skirt=surface(P([22,106]))
    lames=pushed(moved(P([34,115,31,132,33,131]),(0,-.165,0),(1.12,1,1.06),(0,1.05,.35)),skirt,.020);rear=pushed(moved(P([26,136,29,135,36,116]),(0,-.175,0),(1.12,1,1.03),(0,1.1,-.7)),skirt,.020)
    n1=C.head[C["neck1"]];n3=C.head[C["neck3"]];ax=(n3-n1)/np.linalg.norm(n3-n1);chain=welded(rolled(mail(C,horse,["neck1","neck2","neck3"],lambda q:(q-n1)@ax-.10,lambda q:.80-(q-n1)@ax,.010),ax,n1,1.))
    spikes=[]
    for src,z,y,s,lean in ((90,-.44,1.535,.95,-28),(92,-.60,1.540,1.12,-32),(91,-.76,1.515,1.0,-38),(89,-.91,1.455,.85,-46)):
        m=P([src]);c0=m.pos[m.pos[:,1]<np.percentile(m.pos[:,1],30)].mean(0);far=m.pos[np.argmax(np.linalg.norm(m.pos-c0,axis=1))];d=far-c0;d/=np.linalg.norm(d);t=np.radians(lean);q=qfromto(d,A([0,np.cos(t),np.sin(t)]));m.pos=qrot(np.tile(q,(len(m.pos),1)),(m.pos-c0)*s*.62)+A([0,y-.02,z]);m.nrm=qrot(np.tile(q,(len(m.nrm),1)),m.nrm);spikes.append(bound(m,C,"hips"))
    G="Gear";return {"Barding_2":[(G,lames)],"Barding_3":[(G,lames),("Mail",chain)],"Barding_4":[(G,lames),("Mail",chain),(G,rear)]+[("Crystal",s) for s in spikes]}
def flat(look):
    """One mesh a sheet."""
    d={}
    for n,m in look:d.setdefault(n,[]).append(m)
    return {n:Mesh.join(*ms) if len(ms)>1 else ms[0] for n,ms in d.items()}
def gear_sheet(looks,lances_o,lances_c,W=1024,H=1024,log=print):
    """Everything that is not on a rider's own sheet goes on one. Changes the pieces' uv; returns colour and mask."""
    c=[SH.read(ART+"cataphract_c.webp"),SH.read(ART+"cataphract_m.webp")];o=[SH.read(ART+"outrider_c.webp"),SH.read(ART+"outrider_m.webp")]
    R=40;N=1536;t,_=mailtex.tile(128,8);reps=N//128;ring=np.tile(t,(reps,reps,1));mm=np.zeros((N,N,3));mm[...,2]=.55;M=[ring,mm];                                             # R rings to the metre, reps * 8 on the picture
    jobs=[];seen=set()
    def add(m,src,clean,scale):
        if id(m) in seen:return
        seen.add(id(m));jobs.append((m,src,clean,scale))
    for l in looks:
        for look in l.values():
            for i,(n,m) in enumerate(look):
                if n=="Gear":add(m,c,steel,.52)
                elif n=="Crystal":add(m,c,None,.40)
                elif n=="Mail" and id(m) not in seen:
                    k=R/(reps*8);m.uv=(m.uv-m.uv.min(0))*k+.004;assert m.uv.max()<1,m.uv.max();add(m,M,None,.42)
    for l,own,src in ((lances_o,"Outrider",c),(lances_c,"Cataphract",o)):
        for look in l:
            for n,m in look:
                if n not in(own,"Weapons"):add(m,src,None,.55)
    for f in np.arange(1.25,.3,-.03):
        P=SH.Pack(3)
        for m,src,clean,scale in jobs:P.add(m,src,scale*f,clean)
        keep=[m.uv.copy() for m,*_ in jobs];out=P.make(W,H,lambda *a:None)
        if out is not None:log(f"gear sheet: {len(jobs)} pieces at {f:.2f}");return out
        for (m,*_),k in zip(jobs,keep):m.uv=k
    raise RuntimeError("the pieces do not fit")
