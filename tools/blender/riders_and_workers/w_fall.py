"""w_fall.py - how a Worker falls, in either dress."""
import paths
from fall import *
import worker
SRC=paths.PAGE+"fall.json"
def worker_fall(u):
    src=Soldier(SRC);P,Q=body(u,src);m=u.mesh;W=u["weapon"];tool=m.ji[:,0]==W;man=m.only(~tool);n=len(P);loose=[b for b in("apron1","apron2") if b in u.bones and (m.jw*(m.ji==u[b])).sum()>1]
    lifted(u,P,Q,man.only(~np.isin(man.ji[:,0],[u[b] for b in loose])),settle=26)
    # the apron lies on his thighs and then below him
    if loose:string(P,Q,u,loose,(0,-.20,.03),stiff=.10,thick=.02,solids=[("k_thigh_L","k_shin_L",.11),("k_thigh_R","k_shin_R",.11)])
    t=m.pos[tool]-u.head[W];ax=np.linalg.svd(t-t.mean(0))[2][0];ax=ax if ax@A([.1,.49,.87])>0 else -ax
    dropped(P,Q,u,"weapon",t,.40,lay(t,ax,-58),.46,slide=(-.16,0,.12))
    like=Clip(Q,P,2.,False);return u.local(P,Q,like)
