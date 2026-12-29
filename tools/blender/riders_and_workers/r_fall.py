"""r_fall.py - how a horse and its rider fall: the forelegs give way, it goes down on its chest and rolls onto its left
side; he goes down with it, his lance drops ahead of them. The same for the Outrider and the Cataphract."""
from fall import *
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
N=52                                                        # pictures, 30 a second
def keys(*ks):
    """(second, value) ... -> a value for every picture, eased from key to key."""
    t=np.arange(N)/FPS;T=[k[0] for k in ks];V=A([k[1] for k in ks],float);o=np.zeros((N,)+V.shape[1:])
    for i,x in enumerate(t):
        j=min(max(np.searchsorted(T,x,side="right")-1,0),len(T)-2);k=np.clip((x-T[j])/(T[j+1]-T[j]),0,1);k=k*k*(3-2*k);o[i]=V[j]*(1-k)+V[j+1]*k
    return o
def rider_fall(u,log=print):
    idle=u.clips["idle"];q=np.repeat(idle.q[:1],N,0).copy();l=np.repeat(idle.l[:1],N,0).copy();B=lambda b:u[b]
    def turn(b,*ks,axis=X,first=True):
        """b turns so many degrees more than it does while he waits."""
        r=qaxis(axis,keys(*ks));q[:,B(b)]=qmul(r,q[:,B(b)]) if first else qmul(q[:,B(b)],r)
    # --- the horse
    turn("body",(0,0),(.16,-4),(.52,17),(.80,7),(1.12,0),(1.73,0))
    turn("body",(0,0),(.40,-3),(.62,-22),(1.02,-88),(1.12,-84),(1.24,-87),(1.73,-87),axis=Z)
    turn("spine1",(0,0),(.5,-5),(1.1,3),(1.73,3));turn("hips",(0,0),(.55,6),(1.1,-8),(1.73,-8))
    turn("neck1",(0,0),(.18,-10),(.50,14),(.78,-6),(1.10,22),(1.73,24));turn("neck2",(0,0),(.18,-8),(.5,12),(.8,-4),(1.12,14),(1.73,16));turn("neck3",(0,0),(.18,-4),(.5,10),(.8,0),(1.14,8),(1.73,9))
    turn("neck1",(0,0),(.75,0),(1.12,-9),(1.73,-10),axis=Z);turn("head",(0,0),(.18,-14),(.5,10),(.9,-8),(1.2,4),(1.73,6))
    turn("neck1",(0,0),(.8,0),(1.14,6),(1.24,10),(1.73,11),axis=Y,first=False);turn("neck3",(0,0),(.8,0),(1.18,8),(1.73,9),axis=Y,first=False)
    for s,d in (("L",0.),("R",.05)):
        far=s=="L"                                          # the legs of the side it lies on
        turn(f"fscap_{s}",(0,0),(.45+d,-14),(1.1,-8 if far else 4),(1.73,-8 if far else 4))
        turn(f"fhum_{s}",(0,0),(.45+d,30),(.8,24),(1.15,6 if far else 16),(1.73,6 if far else 16))
        turn(f"farm_{s}",(0,0),(.20+d,-22),(.50+d,-62),(.85,-48),(1.2,-30 if far else -46),(1.73,-28 if far else -44))
        turn(f"fcannon_{s}",(0,0),(.20+d,46),(.50+d,122),(.85,96),(1.2,52 if far else 74),(1.73,48 if far else 70))
        turn(f"fhoof_{s}",(0,0),(.5+d,34),(1.2,22),(1.73,22))
        turn(f"hthigh_{s}",(0,0),(.52,-20),(.85,-26),(1.2,-22 if far else -8),(1.73,-20 if far else -6))
        turn(f"hgaskin_{s}",(0,0),(.52,34),(.85,38),(1.2,24 if far else 18),(1.73,22 if far else 16))
        turn(f"hcannon_{s}",(0,0),(.52,-22),(.85,-26),(1.2,-8),(1.73,-6));turn(f"hhoof_{s}",(0,0),(.8,16),(1.2,28),(1.73,28))
        # on its side: the upper legs come down onto the lower ones
        a=6 if far else 24;turn(f"fscap_{s}",(0,0),(.80,0),(1.16,a),(1.73,a+1),axis=Z);turn(f"hthigh_{s}",(0,0),(.80,0),(1.16,a-2),(1.73,a),axis=Z)
    # --- the man: thrown forward, then down on his side with it
    turn("k_pelvis",(0,0),(.5,8),(.9,0),(1.73,0));turn("k_pelvis",(0,0),(.6,10),(1.1,-12),(1.73,-14),axis=Z)
    turn("k_spine",(0,0),(.16,-6),(.50,20),(.85,6),(1.2,4),(1.73,4));turn("k_spine",(0,0),(.6,12),(1.12,-8),(1.73,-9),axis=Z)
    turn("k_chest",(0,0),(.16,-6),(.50,16),(.9,8),(1.73,8));turn("k_chest",(0,0),(.6,10),(1.14,-7),(1.73,-8),axis=Z)
    turn("k_neck",(0,0),(.5,16),(1.1,6),(1.73,6));turn("k_head",(0,0),(.5,14),(1.1,4),(1.73,8));turn("k_head",(0,0),(.7,14),(1.2,-16),(1.73,-18),axis=Z)
    turn("k_uarm_R",(0,0),(.45,-28),(.95,-40),(1.25,-24),(1.73,-22));turn("k_uarm_R",(0,0),(.6,-26),(1.0,-40),(1.3,18),(1.73,22),axis=Z);turn("k_farm_R",(0,0),(.5,18),(1.2,34),(1.73,34))
    turn("k_uarm_L",(0,0),(.45,-20),(.9,-52),(1.2,-60),(1.73,-60));turn("k_uarm_L",(0,0),(.7,22),(1.1,66),(1.73,70),axis=Z);turn("k_farm_L",(0,0),(.6,8),(1.2,24),(1.73,24))
    turn("k_thigh_R",(0,0),(.6,6),(1.15,14),(1.73,14));turn("k_shin_R",(0,0),(.6,8),(1.15,20),(1.73,20))
    c=Clip(q,l,(N-1)/FPS,False);P,Q=u.world(c)
    # --- something of them always bears on the ground
    m=u.mesh;j=m.ji[np.arange(len(m.ji)),m.jw.argmax(1)];hang=[i for i,b in enumerate(u.bones) if b.startswith(("weapon","pennant","shield","cloth","skirt","tail","tress")) or b in("k_thigh_L","k_shin_L","k_foot_L","k_hand_L","k_farm_L","k_uarm_L")]
    firm=m.only(~np.isin(j,hang));v=u.skinned(c,mesh=firm)[...,1];low=np.sort(v,1)[:,12];up=smooth(-low,2);P[:,:,1]+=up[:,None]
    log("raised by",up.round(2)[::6].tolist())
    return P,Q
def cloth_and_arms(u,P,Q,log=print):
    m=u.mesh;j=m.ji[np.arange(len(m.ji)),m.jw.argmax(1)];has=lambda b:b in u.bones
    string(P,Q,u,["tail1","tail2","tail3","tail4"],(0,-.45,-.06),stiff=.004,drag=3.,thick=.05,solids=[("hthigh_L","hgaskin_L",.12),("hthigh_R","hgaskin_R",.12)])
    if has("tress1"):string(P,Q,u,["tress1","tress2"],(0,-.16,-.03),stiff=.03,thick=.03)
    W=u["weapon"];held=j==W;t=m.pos[held]-u.head[W];ax=np.linalg.svd(t-t.mean(0))[2][0]
    if has("pennant1"):ax=ax*np.sign((u.head[u["pennant1"]]-u.head[W])@ax)
    else:far=t[np.argmax(np.linalg.norm(t,axis=1))];ax=ax*np.sign(far@ax)
    dropped(P,Q,u,"weapon",t,.50,lay(t,ax,-24),.50,slide=(-.55,0,.55))
    if has("pennant1"):string(P,Q,u,["pennant1","pennant2","pennant3"],(0,-.06,-.20),stiff=.0002,drag=4.,thick=.02)
    legs=[(f"fhum_{s}",f"farm_{s}",.11) for s in "LR"]+[(f"farm_{s}",f"fcannon_{s}",.09) for s in "LR"]+[(f"hthigh_{s}",f"hgaskin_{s}",.15) for s in "LR"]+[(f"hgaskin_{s}",f"hcannon_{s}",.09) for s in "LR"]
    for b in ("cloth_L","cloth_R"):
        if has(b):string(P,Q,u,[b],(.06 if b[-1]=="L" else -.06,-.42,-.05),stiff=.03,drag=3.,thick=.04)
    for b in [x for x in u.bones if x.startswith("skirt")]:
        e=(.05 if b.endswith("_L") else -.05 if b.endswith("_R") else 0,-.52,.10 if "F_C" in b else -.08 if "B_C" in b else 0);string(P,Q,u,[b],e,stiff=.02,drag=3.,thick=.05,solids=legs)
    return u.local(P,Q,Clip(Q,P,(N-1)/FPS,False))
def fall(u,log=print):P,Q=rider_fall(u,log);return cloth_and_arms(u,P,Q,log)
