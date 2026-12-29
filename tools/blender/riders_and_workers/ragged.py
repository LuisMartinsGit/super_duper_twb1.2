"""ragged.py - the Worker of Age 0: the same man and the same hammer, in tatters, with dishevelled hair.

His smock, trousers, rope and foot-cloths are the ones the Scout of Age 0 wears in the game: one people, before any
culture. The smock is in the player's colour, faded and soiled; the patches on it are not."""
import paths
from dress import *
import hair
from riders import clipped
dec,enc=face.dec,face.enc
DIRT=A([.300,.245,.195])
# where his clothes are torn: place, which way the cloth looks there, slant, half its length and width
TEARS=[((-.205,1.375,.045),(-.7,.35,.6),62,.040,.013),((-.075,1.215,.150),(-.25,.05,1),24,.036,.010),((.105,1.395,-.095),(.35,.35,-1),-38,.046,.014),((-.095,1.150,-.120),(-.4,0,-1),18,.034,.010),((-.112,.515,.100),(-.1,0,1),8,.036,.017)]
# patches of sacking over the two the Scout has: place, which way the cloth looks there, slant, half its width and height
PATCHES=[((.068,1.241,.128),(.25,0,1),-9,.050,.050),((-.036,1.283,-.135),(0,.05,-1),7,.060,.054)]
def local(p,n,c0,nn,ang):
    c0,nn=A(c0),unit(A(nn));t=unit(np.cross([0,1.,0],nn));v=np.cross(nn,t);d=p-c0;U,V=d@t,d@v;ca,sa=np.cos(np.radians(ang)),np.sin(np.radians(ang));return U*ca+V*sa,-U*sa+V*ca,(np.abs(d@nn)<.05)&((n@nn)>.25)
def pieces(u):
    s=Scout("Ragged");R=rehand(u,s);on=fitted(u,s,R)
    keep=s.ids(lambda k:s.tri[k]>60 and not s.lead[k].startswith(("head","light","pony","scarf","neck")) and s.lo[k][1]<1.42);hands=[k for k in keep if s.lead[k].startswith("hand")];right=[k for k in hands if s.lead[k].endswith("R")]
    body=on([k for k in keep if k not in hands]);fist=on(right);skin=max(s.ids(lambda k:s.lead[k]=="head"),key=lambda k:s.tri[k])
    # the skirt of the smock goes with his legs
    sk=[i for i,b in enumerate(s.bones) if b.startswith("skirt")];src=s.m.only(np.isin(s.p,[k for k in keep if k not in hands]));w=sum(src.jw[:,k]*np.isin(src.ji[:,k],sk) for k in range(4));with_legs(body,u,w>.02)
    # what the open neck of the smock shows of his chest
    h=s.bones.index("head");w=(s.m.jw*(s.m.ji==h)).sum(1);chest=clipped(on((s.p==skin)&(w<.98)),lambda v:u.head[u["k_head"]][1]-.082-v[:,1]);return s,body,fist,mirrored(fist,u,"k_hand_L"),chest
def noise(p,scale,seed):
    """Soft blotches in space, 0..1."""
    r=np.random.default_rng(seed);k=r.normal(size=(10,3));k=k/np.linalg.norm(k,axis=1,keepdims=True)*scale*r.uniform(.6,1.5,(10,1));f=r.uniform(0,6.28,10);return np.clip(.5+sum(np.sin(p@k[i]+f[i]) for i in range(10))/9.,0,1)
def dyed(tiles):
    """The Scout's painted smock as cloth of the player's colour: only its light and shade are kept."""
    c,k=tiles;L=dec(np.clip(c,0,1))@A([.2126,.7152,.0722]);q=k[...,0:1];g=enc(np.clip((L/.105)**.80*.215,.02,.62))[...,None]*A([1.0,.985,.955]);return [c*(1-q)+g*q,np.dstack([q[...,0]*.90,q[...,0]*0,q[...,0]*0])]
def dressed(log=print):
    old,u=worker.build(lambda *a:None,True);W=u["weapon"];s,body,fr,fl,chest=pieces(u);tool=u.mesh.only(u.mesh.ji[:,0]==W);at=u.head[u["k_head"]];parts=face.head(at,1.,True);locks=Mesh.join(*hair.dishevelled(at,s,[parts[0][0],parts[1][0]]))
    page=(SH.read(paths.PAGE+"worker_c.webp"),SH.read(paths.PAGE+"worker_m.webp"));c=face.as_painted(SH.read(RAG+"_Albedo.png"));k=SH.read(RAG+"_Cloth.png");rag=(c,k);own=(c,c*0);plain=np.ones((96,96,3))*face.SKIN;skin=(plain,plain*0)
    lo,hi=chest.pos.min(0),chest.pos.max(0);chest.uv=np.stack([.1+.8*(chest.pos[:,0]-lo[0])/(hi[0]-lo[0]),.1+.8*(chest.pos[:,1]-lo[1])/(hi[1]-lo[1])],1)
    for m in [m for m,_ in parts]+[locks]:m.ji[:]=0;m.jw[:]=0;m.jw[:,0]=1;m.ji[:,0]=u["k_head"]
    ms=[body,fr,fl,chest,tool,*[m for m,_ in parts],locks];keep=[m.uv.copy() for m in ms]
    for f in np.arange(1.0,.5,-.02):
        P=SH.Pack(3);P.add(body,rag,f,dyed);P.add(fr,own,f);P.add(fl,own,f);P.add(chest,skin,f);P.add(tool,page,f);cache={}
        for m,pics in parts:P.add(m,cache.setdefault(id(pics[0]),pics),1.25)
        P.add(locks,own,1.2,hair.recoloured);o=P.make(1024,1024,lambda *a:None)
        if o is not None:log(f"the ragged Worker's sheet at {f:.2f}");break
        for m,q in zip(ms,keep):m.uv=q
    head=ms[5:8]
    for m in (head[0],head[2]):o[0]=face.painted(m,o[0],face.clean_shaven(at,.38))
    def bust(p,n,c):
        """His chest: skin, darker under the edge of the smock and towards his arms."""
        d=np.clip((at[1]-.13-p[:,1])/.13,0,1);return face.SKIN*(1.-.20*d-.12*np.clip(np.abs(p[:,0])/.09,0,1)**2)[:,None]
    o[0]=face.painted(chest,o[0],bust)
    # soot and dust: he has no other clothes and no water
    def soiled(p,n,c):
        q=p-at;s=np.exp(-((q[:,0]-.060)/.016)**2-((q[:,1]-.055)/.012)**2)+.8*np.exp(-((q[:,0]+.030)/.020)**2-((q[:,1]-.135)/.010)**2)+.6*np.exp(-((q[:,0]+.055)/.014)**2-((q[:,1]-.020)/.016)**2);k=np.clip(s*.42,0,.45)[:,None]*(q[:,2]>.03)[:,None];return c*(1-k)+A([.27,.22,.19])*k
    for m in (head[0],head[2]):o[0]=face.painted(m,o[0],soiled)
    both=np.dstack(o)
    def worn(p,n,x):
        """Dirt on the dyed cloth: at the hems, at the elbows, in blotches. There the colour is gone."""
        c,k=x[:,:3],x[:,3:];q=k[:,0]>.3;hem=np.clip((.86-p[:,1])/.26,0,1)**1.3;b=noise(p,26,3)*.55+noise(p,61,5)*.45;d=np.clip(.95*hem*(.45+.9*b)+np.clip(b-.56,0,1)*2.1,0,.86)*q;L=(c@A([.3,.59,.11]))/.52;dirt=DIRT*np.clip(L,.45,1.35)[:,None];o=x.copy();o[:,:3]=c*(1-d)[:,None]+dirt*d[:,None];o[:,3]=k[:,0]*(1-d);return o
    both=face.painted(body,both,worn)
    def torn(p,n,x):
        """Tears: his skin shows, dark under the upper edge, the threads pale round them."""
        o=x.copy()
        for c0,nn,ang,a,b in TEARS:
            U,V,near=local(p,n,c0,nn,ang)
            j=.22*np.sin(U*260+c0[1]*90)+.16*np.sin(U*610+1.3)+.10*np.sin(U*1130);r=np.hypot(U/a,V/(b*(1+j)));inn=np.clip((1-r)/.16,0,1)*near;edge=np.clip(1-np.abs(r-1.06)/.20,0,1)*near;up=np.clip(V/b*.9+.25,0,1)
            sk=face.SKIN*(.74-.42*up)[:,None];o[:,:3]=o[:,:3]*(1-.45*edge[:,None])+.45*edge[:,None]*A([.60,.54,.45]);o[:,3]*=1-.55*edge;o[:,:3]=o[:,:3]*(1-inn[:,None])+sk*inn[:,None];o[:,3]*=1-inn
        return o
    def patched(p,n,x):
        """Sacking sewn on with coarse thread, and the open neck of the smock down to his chest."""
        o=x.copy()
        for c0,nn,ang,a,b in PATCHES:
            U,V,near=local(p,n,c0,nn,ang);u_,v_=U/a,V/b;e=np.maximum(np.abs(u_+.04*np.sin(V*90)),np.abs(v_+.05*np.sin(U*80)));inn=np.clip((1-e)/.05,0,1)*near;weave=.94+.05*np.sin(U*1500)*np.sin(V*1500)+.06*np.sin(U*70+1)*np.sin(V*55);col=A([.66,.555,.405])*(weave*(1-.28*np.clip((e-.72)/.28,0,1)))[:,None]
            shade=np.clip(1-np.abs(e-1.10)/.12,0,1)*near;o[:,:3]*=(1-.35*shade)[:,None];o[:,:3]=o[:,:3]*(1-inn[:,None])+col*inn[:,None];o[:,3]*=1-inn
            along=np.where(np.abs(u_)>np.abs(v_),V,U);st=(np.abs(e-1.0)<.19)&(np.abs(((along/.0165)%1)-.5)<.15)&near;o[st,:3]=[.80,.72,.56];o[st,3]=0
        w=np.interp(p[:,1],[1.402,1.43,1.45,1.47,1.49,1.52],[-.004,.0225,.031,.043,.057,.072]);k=np.clip((w-np.abs(p[:,0]))/.006+.5,0,1)*(p[:,2]>.03)*(p[:,1]>1.38);sk=bust(p,n,None)*(.62+.38*np.clip((w-np.abs(p[:,0]))/.02,0,1))[:,None];o[:,:3]=o[:,:3]*(1-k[:,None])+sk*k[:,None];o[:,3]*=1-k;return o
    both=face.painted(body,both,patched);both=face.painted(body,both,torn);o=[both[...,:3],both[...,3:]];u.mesh=Mesh.join(*ms);u.name="ragged";return u,o
