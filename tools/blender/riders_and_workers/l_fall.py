import paths
from fall import *
SRC=paths.PAGE+"fall.json"
def litharch_fall(u):
    src=Soldier(SRC);P,Q=body(u,src);m=u.mesh;W,C=u["weapon"],u["crystal"];held=np.isin(m.ji[:,0],[W,C]);cloth=[i for i,b in enumerate(u.bones) if b.startswith(("robe","cope","stole","sleeve","lappet"))]
    flesh=m.only(~held&~np.isin(m.ji[:,0],cloth));lifted(u,P,Q,flesh,settle=26,skin=.02)
    legs=[("k_thigh_L","k_shin_L",.105),("k_thigh_R","k_shin_R",.105),("k_shin_L","k_foot_L",.07),("k_shin_R","k_foot_R",.07)]
    trunk=[("k_pelvis","k_chest",.17),("k_chest","k_neck",.17)]
    # Front and sides spread on the ground; what hangs behind him comes to lie on his legs.
    down={"FL":[(.10,-.42,.02)]*2,"FR":[(-.10,-.42,.02)]*2,"SL":[(.12,-.41,.13),(.05,-.43,.02)],"SR":[(-.12,-.41,.13),(-.05,-.43,.02)],"BL":[(.03,-.42,.07),(.03,-.43,.02)],"BR":[(-.03,-.42,.07),(-.03,-.43,.02)]}
    for s in ("FL","FR","SL","SR","BL","BR"):
        a,b=u.head[u[f"robe{s}1"]],u.head[u[f"robe{s}2"]];string(P,Q,u,[f"robe{s}1",f"robe{s}2"],(b-a)*.98,stiff=.0025,drag=3.,thick=.035,solids=legs,lies=down[s])
    down={"SL":[(.13,-.40,.10),(.08,-.41,.10),(.03,-.42,.02)],"SR":[(-.13,-.40,.10),(-.08,-.41,.10),(-.03,-.42,.02)],"BL":[(.05,-.42,-.01),(.05,-.42,.09),(.04,-.42,.08)],"BR":[(-.05,-.42,-.01),(-.05,-.42,.09),(-.04,-.42,.08)]}
    for s in ("SL","SR","BL","BR"):
        a,b=u.head[u[f"cope{s}2"]],u.head[u[f"cope{s}3"]];string(P,Q,u,[f"cope{s}{k}" for k in (1,2,3)],(b-a)*.92,stiff=.0025,drag=3.,thick=.055,solids=[(x,y,r+.045) for x,y,r in legs],lies=down[s])
    for s in "LR": string(P,Q,u,[f"stole{s}1",f"stole{s}2"],(0,-.3,.02),stiff=.01,thick=.03,solids=legs)
    string(P,Q,u,["lappet1","lappet2"],(0,-.2,-.03),stiff=.03,thick=.03)
    for s in "LR": string(P,Q,u,[f"sleeve_{s}"],(0,-.2,.02),stiff=.02,thick=.03)
    t=m.pos[held]-u.head[W];ax=np.linalg.svd(t-t.mean(0))[2][0];ax=ax*np.sign(ax[1])
    dropped(P,Q,u,"weapon",t,.42,lay(t,ax,-28),.52,slide=(-.22,0,.15))
    P[:,C]=P[:,W]+qrot(Q[:,W],np.tile(u.head[C]-u.head[W],(len(P),1)));Q[:,C]=Q[:,W]
    return u.local(P,Q,Clip(Q,P,2.,False))
