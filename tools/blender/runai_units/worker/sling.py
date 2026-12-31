"""sling.py - what Desert Trials teaches him: a stone from a sling, slung with the free left hand.

    python sling.py <work folder>

Reads moves.npz (build.py: the Alanthor's four clips) and writes clips.npz: the same with one more bone, `sling`, in his
left hand, the clip Attack, and the sling itself at both weights. In every other clip the sling has no size. The hammer
stays on his right shoulder and his feet where they stand. RELEASE is the picture in which the stone leaves (30 a
second); the prefab's UnitShotClip has to say the same."""
import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from scipy.interpolate import PchipInterpolator
from moves import *
PICTURES,RELEASE=48,28
LONG=.43                                                                # from his hand to the pouch
RECT=(73,796,240,150)                                                  # its place on the cloth sheet (px of 2048 x 1024, from below): where the cap's peak lay
def keys(f,t):
    """{picture: value} -> values at t, smooth, without overshooting"""
    x=np.array(sorted(f));return PchipInterpolator(x,np.array([np.atleast_1d(f[k]) for k in x],float),axis=0)(t)
def frame(a,h):a=unit(a);h=unit(h-a*(h@a));return np.stack([a,h,np.cross(a,h)],1)
def limb(root,to,pole,da,db,axis_):
    """Two bones from root to `to`, the joint towards pole: their turns in the world."""
    a,b=np.linalg.norm(da),np.linalg.norm(db);e=to-root;D=np.linalg.norm(e);e=e/D;D=min(D,(a+b)*.995);c=np.clip((a*a+D*D-b*b)/(2*a*D),-1,1);p=unit(pole-e*(pole@e));j=root+e*a*c+p*a*np.sqrt(1-c*c);end=root+e*D;h=np.cross(j-root,end-j);h=unit(h)
    return quat(frame(j-root,h)@frame(da,axis_).T),quat(frame(end-j,h)@frame(db,axis_).T),end
def attack(R,q0,l0):
    """(q,l,k) of the Attack from the pose the Idle begins with. The last bone is the sling."""
    n=PICTURES+1;t=np.arange(n).astype(float);nb=len(R.bones);q=np.repeat(np.concatenate([q0,[[1,0,0,0]]])[None],n,0);l=np.repeat(np.concatenate([l0,[[0,0,0]]])[None],n,0);k=np.ones((n,nb));H=R.head;b=lambda x:R.bones.index(x);P0,Q0,_=R.world(q[:1],l[:1]);P0,Q0=P0[0],Q0[0]
    turn_=keys({0:0,6:12,14:22,22:26,RELEASE:-16,33:-30,40:-14,48:0},t)[:,0]   # to his left, deg (his left shoulder goes back)
    lean=keys({0:0,6:-1,14:-5,23:-8,RELEASE:7,33:15,40:7,48:0},t)[:,0];side=keys({0:0,14:-6,23:-7,RELEASE:-3,34:3,48:0},t)[:,0]
    shift=keys({0:(0,0,0),8:(-.010,-.010,-.020),22:(-.012,-.014,-.035),RELEASE:(.012,-.022,.045),34:(.016,-.030,.060),42:(.004,-.010,.020),48:(0,0,0)},t)
    S0=P0[b("k_uarm_L")];hand0=P0[b("k_hand_L")]-S0
    hand=keys({0:hand0,4:(.13,-.36,-.02),8:(.25,-.19,-.13),12:(.23,.18,-.08),15:(.17,.37,.00),20:(.16,.39,.02),24:(.18,.36,-.12),26:(.17,.38,.06),RELEASE:(.12,.32,.27),30:(.05,.13,.42),33:(-.05,-.16,.38),37:(-.03,-.31,.24),42:(.05,-.36,.12),48:hand0},t)
    pole=keys({0:P0[b("k_farm_L")]-S0,8:(.8,-.2,-.6),14:(1.,-.45,-.25),24:(1.,-.4,-.3),RELEASE:(1.,-.5,-.1),34:(.9,-.4,-.2),48:P0[b("k_farm_L")]-S0},t)
    way=keys({0:-560,7:-540,10:-500,13:-425,16:-318,19:-205,22:-104,25:-48,RELEASE:2,30:46,33:86,38:100,48:100},t)[:,0]   # round, deg: 0 to his left, 90 ahead
    droop=keys({0:90,7:84,10:52,14:14,20:4,RELEASE:4,31:16,35:62,40:86,48:90},t)[:,0];tilt=keys({0:0,8:0,14:-20,24:-20,RELEASE:-10,33:0,48:0},t)[:,0]
    size=keys({0:.001,1:.001,6:1.,38:1.,43:.001,48:.001},t)[:,0]
    du,df=H[b("k_farm_L")]-H[b("k_uarm_L")],H[b("k_hand_L")]-H[b("k_farm_L")];hinge=unit(np.cross(du,df));circle=.045*np.interp(t,[9,14,24,27],[0,1,1,0]);wrist=keys({0:0,14:10,23:22,RELEASE:-25,33:-35,42:-8,48:0},t)[:,0]
    for f in range(n):
        T=lambda s:mul(axis([0,1,0],turn_[f]*s),mul(axis([1,0,0],lean[f]*s),axis([0,0,1],side[f]*s)))
        Qw=Q0.copy();add={"k_pelvis":.22,"k_spine":.60,"k_chest":1.};l[f,b("k_pelvis")]=l0[b("k_pelvis")]+shift[f]
        for x,s in add.items():Qw[b(x)]=mul(T(s),Q0[b(x)])
        look=mul(axis([0,1,0],turn_[f]*.12),axis([1,0,0],lean[f]*.35));Qw[b("k_neck")]=mul(slerp(look,T(1.),.55),Q0[b("k_neck")]);Qw[b("k_head")]=mul(look,Q0[b("k_head")])
        up=np.interp(hand[f,1],[-.36,.10,.38],[0,6,20]);Qw[b("k_clav_L")]=mul(T(1.),mul(axis([0,0,1],up),Q0[b("k_clav_L")]))
        for x in("k_clav_R","k_uarm_R","k_farm_R","k_hand_R","weapon"):Qw[b(x)]=mul(T(1.),Q0[b(x)])
        # where the bones are so far
        P=np.zeros((nb,3))
        def places():
            for i,p in enumerate(R.parent):
                r=H[i]-(H[p] if p>=0 else 0)+l[f,i];P[i]=r if p<0 else P[p]+rot(Qw[p],r)
        places();a=np.radians(way[f]+75);sh=P[b("k_uarm_L")];half=T(.55);to=sh+rot(half,hand[f])+circle[f]*np.array([np.cos(a),0,np.sin(a)])
        U,F,_=limb(sh,to,rot(half,pole[f]),du,df,hinge);back=np.interp(f,[0,5,42,48],[0,1,1,0]);Qw[b("k_uarm_L")]=slerp(Q0[b("k_uarm_L")],U,back) if 0<f<48 else Q0[b("k_uarm_L")];Qw[b("k_farm_L")]=slerp(Q0[b("k_farm_L")],F,back) if 0<f<48 else Q0[b("k_farm_L")]
        Qw[b("k_hand_L")]=mul(axis(rot(Qw[b("k_farm_L")],hinge),-wrist[f]),Qw[b("k_farm_L")]) if 0<f<48 else Q0[b("k_hand_L")]
        for s in("L","R"):                                               # his feet stay where they stand
            th,shn,ft=b("k_thigh_"+s),b("k_shin_"+s),b("k_foot_"+s);places();a1,a2=H[shn]-H[th],H[ft]-H[shn];kn=P0[shn]-P0[th];foot=P0[ft];pl=kn-(foot-P0[th])*((kn@(foot-P0[th]))/((foot-P0[th])@(foot-P0[th])));pl=pl+np.array([0,0,.02]);ax=unit(np.cross(a1,a2)) if np.linalg.norm(np.cross(a1,a2))>1e-6 else np.array([1.,0,0]);A,B_,_=limb(P[th],foot,pl,a1,a2,ax);Qw[th],Qw[shn],Qw[ft]=A,B_,Q0[ft]
        Qw[nb-1]=mul(axis([0,0,1],tilt[f]),mul(axis([0,1,0],-way[f]),axis([0,0,1],90-droop[f])))
        for i,p in enumerate(R.parent):q[f,i]=Qw[i] if p<0 else mul(inv(Qw[p]),Qw[i])
        k[f,nb-1]=size[f]
    for f in range(1,n):m=(q[f]*q[f-1]).sum(-1)<0;q[f][m]*=-1
    return q,l,k
def mesh(at,nb,far):
    """The sling hanging from his palm: two cords and the pouch with its stone. (pos, nrm, uv, w, idx)"""
    x0,y0,w,h=RECT;P,N,U,F=[],[],[],[];n=0;seg=1 if far else 3
    def add(p,u,i,c):
        nonlocal n
        p=np.array(p);v=p-c(p);v/=np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-9);P.append(p);N.append(v);U.append(np.array(u));F.append(np.array(i)+n);n+=len(p)
    for s in(-1,1):
        p,u,i=[],[],[];line=lambda t:np.stack([s*.024*t**1.6,-LONG*t,0*t],-1)
        for a in range(seg+1):
            t=np.array(a/seg);c=line(t)
            for j in range(4):g=j%3*2*np.pi/3;p.append(c+np.array([np.cos(g),0,np.sin(g)])*.0060);u.append([a/seg*.98+.01,.66+.14*j/3+(.17 if s>0 else 0)])
        for a in range(seg):
            for j in range(3):o=a*4+j;i+=[[o,o+1,o+5],[o,o+5,o+4]]
        add(p,u,i,lambda q:np.stack([np.interp(-q[:,1]/LONG,[0,1],[0,1])**1.6*s*.024,q[:,1],0*q[:,0]],1))
    c=np.array([0,-LONG-.012,0]);A,B=(5,3) if far else (8,4);p,u,i=[],[],[]
    for a in range(A+1):
        for b_ in range(B+1):
            g,e=a/A*2*np.pi,(b_/B-.5)*np.pi;p.append(c+np.array([np.cos(g)*np.cos(e)*.042,np.sin(e)*.027,np.sin(g)*np.cos(e)*.029]));u.append([.02+.60*a/A,.04+.54*b_/B])
    for a in range(A):
        for b_ in range(B):
            o=a*(B+1)+b_
            if b_<B-1:i.append([o,o+1,o+B+2])
            if b_>0:i.append([o,o+B+2,o+B+1])
    add(p,u,i,lambda q:np.repeat(c[None],len(q),0));p,v,u,f=np.concatenate(P)+at,np.concatenate(N),np.concatenate(U),np.concatenate(F)
    fn=np.cross(p[f[:,1]]-p[f[:,0]],p[f[:,2]]-p[f[:,0]]);m=(fn*v[f].mean(1)).sum(1)<0;f[m]=f[m][:,::-1];W=np.zeros((len(p),nb));W[:,-1]=1;return p,v,(np.array([x0,y0])+u*[w,h])/[2048,1024],W,f
def main(work):
    M=np.load(work+"/moves.npz");bones=[str(b) for b in M["bones"]]+["sling"];hand=bones.index("k_hand_L");H=M["head"];palm=H[hand]+unit(H[hand]-H[bones.index("k_farm_L")])*.088;H=np.concatenate([H,[palm]]);parent=[int(p) for p in M["parent"]]+[hand];R=Rig(bones,parent,H);d=dict(bones=np.array(bones),parent=np.array(parent),head=H)
    for c in("Idle","Run","Build","Death"):
        q,l=M[c+"_q"],M[c+"_l"];n=len(q);one=np.zeros((n,1,4));one[...,0]=1;d[c+"_q"]=np.concatenate([q,one],1);d[c+"_l"]=np.concatenate([l,np.zeros((n,1,3))],1);k=np.ones((n,len(bones)));k[:,-1]=.001;d[c+"_k"]=k
    d["Attack_q"],d["Attack_l"],d["Attack_k"]=attack(R,M["Idle_q"][0],M["Idle_l"][0])
    for l in(0,1):
        for a,v in zip(("pos","nrm","uv","w","idx"),mesh(palm,len(bones),l==1)):d[f"sling{l}/{a}"]=v
    np.savez(work+"/clips.npz",**d);P,Q,_=R.world(d["Attack_q"],d["Attack_l"],d["Attack_k"]);F=[bones.index(x) for x in("k_foot_L","k_foot_R")];print("sling:",len(d["sling0/idx"]),"and",len(d["sling1/idx"]),"triangles; feet move",(np.abs(P[:,F]-P[:1,F]).max()*1000).round(1),"mm; released at",P[RELEASE,-1].round(2))
if __name__=="__main__":main(sys.argv[1])
