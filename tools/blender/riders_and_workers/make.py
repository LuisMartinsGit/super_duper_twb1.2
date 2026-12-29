"""make.py <out folder> - everything the game gets for the two Workers, the Litharch, the Outrider and the Cataphract."""
import sys,time
OUT=sys.argv[1]
from looks import *
import to_sheets as TS, to_fbx as FX, tailor, ragged, w_fall, l_fall, r_fall
from dress import slim
T0=time.time();say=lambda *a:print(f"[{time.time()-T0:5.1f}]",*a,flush=True)
AL="Assets/GameData/TechTree/Civs/Alanthor/Buildings/"
DIR={"Worker":AL+"Fortress/Units/Worker/Art/","Ragged":"Assets/GameData/TechTree/Age0/Buildings/Fortress/Units/Worker/Art/","Litharch":AL+"TempleOfRidan/Units/Litharch/Art/","Outrider":AL+"RoyalStable/Units/Outrider/Art/","Cataphract":AL+"RoyalStable/Units/Cataphract/Art/","Gear":AL+"RoyalStable/Units/Art/"}
at=lambda n,f:f"{OUT}/{DIR[n]}{f}"
page=lambda n:(SH.read(ART+n+"_c.webp"),SH.read(ART+n+"_m.webp"))
def tri(o):return sum(len(m.idx) for _,m in o)
def worker(name,file,made):
    """One of the two Workers: made() gives him with his sheets."""
    w,(c,k)=made;w.clips["fall"]=w_fall.worker_fall(w);gone=slim(w);TS.write(at(name,file),c,k,True,False)
    FX.skinned(at(name,file+".fbx"),w,{"Body":[(file,w.mesh)]},{"Idle":w.clips["idle"],"Run":w.clips["move"],"Build":w.clips["mine"],"Death":w.clips["fall"]});say(file,len(w.mesh.idx),"triangles",len(w.bones),"bones, without",gone);return w
def foot():
    w=worker("Worker","Worker",tailor.dressed(say));r=worker("Ragged","WorkerRagged",ragged.dressed(say))
    l=Unit(ART+"litharch.json");l.clips["fall"]=l_fall.litharch_fall(l);c,m=page("litharch");c,m=(c,m) if c.shape[0]<=1024 else (TS.half(c),TS.half(m));TS.write(at("Litharch","Litharch"),c,m,True,False)
    FX.skinned(at("Litharch","Litharch.fbx"),l,{"Body":[("Litharch",l.mesh)]},{"Idle":l.clips["idle"],"Run":l.clips["move"],"Heal":l.clips["heal"],"Attack":l.clips["strike"],"Death":l.clips["fall"]});say("Litharch",len(l.mesh.idx),"triangles",c.shape)
    return w,r,l
def riders():
    O,op=load("outrider");C,cp=load("cataphract");S=spears();L,end,d,r=outrider_lances(O,op,C,cp,S);K=cataphract_lances(O,op,C,cp,S,end,d,r)
    Ob=O.mesh.only(~np.isin(op,[0,1,2,4,8,18]));Cb=C.mesh.only(~np.isin(cp,[0,2,3,14,1,6,7,13,18]));E=outrider(O,op,C,cp);F=cataphract(C,cp);gc,gm=gear_sheet([E,F],L,K,log=say);TS.write(at("Gear","CavalryGear"),gc,gm,False,True)
    for u,name,body,extra,lances in ((O,"Outrider",Ob,E,L),(C,"Cataphract",Cb,F,K)):
        c,m=page(u.name);main,dyed=TS.split(body,m[...,0]);own=[x for look in extra.values() for n,x in look if n==name+"Cloth"];uniq=[];[uniq.append(x) for x in own if not any(x is y for y in uniq)]
        cc,cm=TS.packed([dyed]+uniq,(c,m),512,say);TS.write(at(name,name+"Cloth"),cc,cm,True,False);TS.write(at(name,name),TS.half(c),TS.half(m),False,True)
        place=lambda n:name if n==name else name+"Cloth" if n==name+"Cloth" else "SoldierWeapons" if n=="Weapons" else "CavalryGear"
        def parts(look):
            o={}
            for n,x in look:o.setdefault(place(n),[]).append(x)
            return [(n,Mesh.join(*o[n]) if len(o[n])>1 else o[n][0]) for n in (name,name+"Cloth","CavalryGear","SoldierWeapons") if n in o]
        obs={"Body":[(name,main),(name+"Cloth",dyed)],**{k:parts(v) for k,v in extra.items()}};u.clips["fall"]=r_fall.fall(u,lambda *a:None)
        clips={"Idle":u.clips["idle"],"Run":u.clips["move"],**({"Charge":u.clips["charge"]} if "charge" in u.clips else {}),"Attack":u.clips["strike"],"Death":u.clips["fall"]}
        FX.skinned(at(name,name+".fbx"),u,obs,clips);FX.plain(at(name,name+"_Lances.fbx"),{f"Lance_T{i}":parts(l) for i,l in enumerate(lances)},u.head[u["weapon"]]);say(name,{k:tri(v) for k,v in obs.items()},"lances",[tri(parts(l)) for l in lances])
    return O,C
if __name__=="__main__":foot();riders();say("done")
