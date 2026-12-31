"""cloth.py - the wide trousers and the tails of the coat, hung on the man by Blender's cloth.

Both start as a plain shape, too wide for him, held where they are tied (belt, boots) and let fall on what is under
them. What comes out is the fine shape; the light one takes its places from it, so that both fit each other."""
import bpy, bmesh
import numpy as np
from base import world,back
def make(name,pos,faces,coll=None):
    me=bpy.data.meshes.new(name);me.from_pydata([tuple(p) for p in pos],[],[tuple(int(i) for i in f) for f in faces]);me.update()
    ob=bpy.data.objects.new(name,me);(coll or bpy.context.scene.collection).objects.link(ob);return ob
def places(ob,deps=None):
    e=ob.evaluated_get(deps or bpy.context.evaluated_depsgraph_get());me=e.data;c=np.empty(len(me.vertices)*3,np.float32);me.vertices.foreach_get("co",c);return c.reshape(-1,3).astype(float)
def welded(pos,idx,tol=4):
    """(places, faces over them, which place every vertex is at)"""
    _,first,inv=np.unique(np.round(pos,tol),axis=0,return_index=True,return_inverse=True);inv=inv.ravel();f=inv[idx];f=f[(f[:,0]!=f[:,1])&(f[:,1]!=f[:,2])&(f[:,0]!=f[:,2])];return pos[first],f,inv
def finer(pos,faces,times,extra=()):
    """Every edge cut in two; the first vertices stay what they were. extra: more values per vertex, carried along."""
    vals=[np.asarray(pos,float)]+[np.asarray(e,float) for e in extra];f=np.asarray(faces)
    for _ in range(times):
        n=len(vals[0]);e=np.sort(np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]),1);u,inv=np.unique(e,axis=0,return_inverse=True);inv=inv.ravel()+n;t=len(f);a,b,c=inv[:t],inv[t:2*t],inv[2*t:]
        vals=[np.concatenate([v,(v[u[:,0]]+v[u[:,1]])/2]) for v in vals];f=np.concatenate([np.stack([f[:,0],a,c],1),np.stack([f[:,1],b,a],1),np.stack([f[:,2],c,b],1),np.stack([a,b,c],1)])
    return vals[0],f,vals[1:]
def rounds(pos,faces,n,l=.5,hold=None):
    """n rounds of evening out."""
    e=np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]);e=np.unique(np.sort(e,1),axis=0);p=pos.copy();deg=np.bincount(e.ravel(),minlength=len(p)).astype(float)
    for _ in range(n):
        s=np.zeros_like(p);np.add.at(s,e[:,0],p[e[:,1]]);np.add.at(s,e[:,1],p[e[:,0]]);q=p+l*(s/np.maximum(deg,1)[:,None]-p);p=q if hold is None else np.where(hold[:,None],p,q)
    return p
def border(faces):
    e=np.sort(np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]),1);u,c=np.unique(e,axis=0,return_counts=True);return np.unique(u[c==1])
def fall(name,start,faces,pinned,under,frames=60,shrink=0.,mass=.25,stiff=12.,bend=.4,gap=.004,own=True,goal=None,quality=7,press=0.,damp=5.):
    """Let it fall. pinned: 0..1 per vertex; goal: where the pinned ones are held (None: where they start); under: objects it lies on."""
    ob=make(name,start,faces);g=ob.vertex_groups.new(name="pin")
    for w in np.unique(np.round(pinned,2)):
        if w>0:g.add(np.where(np.round(pinned,2)==w)[0].tolist(),float(w),"REPLACE")
    if goal is not None:                                                # the pins walk to their places over the first third
        ob.shape_key_add(name="Basis");k=ob.shape_key_add(name="held")
        k.data.foreach_set("co",np.asarray(goal,np.float32).ravel());k.value=0;k.keyframe_insert("value",frame=1);k.value=1;k.keyframe_insert("value",frame=max(2,frames//3))
    for u in under:
        if not any(m.type=="COLLISION" for m in u.modifiers):u.modifiers.new("c","COLLISION");u.collision.thickness_outer=gap;u.collision.cloth_friction=12;u.collision.use_culling=False
    m=ob.modifiers.new("cloth","CLOTH");s=m.settings;s.quality=quality;s.mass=mass;s.tension_stiffness=s.compression_stiffness=stiff;s.shear_stiffness=stiff*.6;s.bending_stiffness=bend;s.tension_damping=s.compression_damping=damp;s.bending_damping=.5;s.air_damping=2.
    s.vertex_group_mass="pin";s.pin_stiffness=5.;s.shrink_min=shrink
    if press:s.use_pressure=True;s.uniform_pressure_force=press
    c=m.collision_settings;c.collision_quality=4;c.distance_min=gap;c.use_self_collision=own;c.self_distance_min=gap;c.self_friction=4
    m.point_cache.frame_start=1;m.point_cache.frame_end=frames;sc=bpy.context.scene;sc.frame_start=1;sc.frame_end=frames
    for f in range(1,frames+1):sc.frame_set(f)
    p=places(ob);me=ob.data;bpy.data.objects.remove(ob);bpy.data.meshes.remove(me);return p
# ── the trousers ──────────────────────────────────────────────────────
def trousers(piece,boots,belt,log=print,**how):
    """The Alanthor's own, let out: wide from the hip down, gathered into the boots. (dense places, dense faces, n: the first n are the piece's welded ones, which place each vertex is at)"""
    # as coarse as the folds are to be: a finer net crumples
    p,f,inv=welded(piece.pos,piece.idx);d,df,_=finer(p,f,1);x,y,z=d.T
    # how far out from the middle of the leg (below) or of the hips (above)
    low=(y<.80);side=np.sign(x);cx=np.where(low,side*np.interp(y,[.33,.5,.8],[.128,.118,.098]),0.);cz=np.interp(y,[.33,.5,.62,.8,1.05],[-.02,.02,.03,.02,.025])
    out=np.interp(y,[.33,.385,.44,.52,.66,.80,.93,1.0,1.05],[0,.004,.050,.066,.052,.040,.026,.006,0]);r=np.stack([x-cx,z-cz],1);n=np.linalg.norm(r,axis=1,keepdims=True)+1e-6
    # between the legs there is less room
    inner=np.clip(-(x-cx)*side/n[:,0],0,1);out=out*(1-.55*inner*low);s=d.copy();s[:,[0,2]]+=r/n*out[:,None]
    pin=np.clip(np.maximum(np.interp(y,[.33,.36,.40],[1,1,0]),np.interp(y,[.985,1.02],[0,1])),0,1)
    log(f"trousers: {len(d)} places");inside=rounds(d,df,3);nr=normals(inside,df);body=make("legs",world(inside-nr*.006),df);bo=[make("boot",world(b.pos),b.idx) for b in boots]
    q=fall("sirwal",world(s),df,pin,[body]+bo,goal=world(d),**{**dict(frames=60,quality=6,shrink=-.06,mass=.25,stiff=12.,bend=1.,gap=.005,press=.8),**how})
    for o in [body]+bo:bpy.data.objects.remove(o)
    return back(q),df,len(p),inv
def smooth(p,f,times=2,hold=None):
    """Loop's subdivision, near enough: cut every edge in two, even out, again."""
    for _ in range(times):
        n=len(p);p,f,_=finer(p,f,1);b=border(f);h=np.zeros(len(p),bool);h[b]=True;p=rounds(p,f,2,.5,h)
    return p,f
def normals(p,f):
    n=np.zeros_like(p);t=p[f];c=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    for i in range(3):np.add.at(n,f[:,i],c)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
# ── what hangs round him ──────────────────────────────────────────────
class Hull:
    """The outside of what he has on, seen from an upright axis: how far out it is at a height, in a direction (0 = ahead, + = to his left)."""
    def __init__(s,parts,axis=(0.,.022)):
        from mathutils.bvhtree import BVHTree
        s.axis=np.array(axis);P,F,n=[],[],0
        for p,f in parts:P.append(p);F.append(np.asarray(f)+n);n+=len(p)
        s.t=BVHTree.FromPolygons(np.concatenate(P).tolist(),np.concatenate(F).tolist())
    def way(s,a):return np.stack([np.sin(a),np.zeros_like(a),np.cos(a)],-1)
    def r(s,a,y,far=.8,none=.12):
        from mathutils import Vector
        a,y=np.broadcast_arrays(np.asarray(a,float),np.asarray(y,float));o=np.empty(a.shape)
        for i in np.ndindex(a.shape):
            w=np.array([np.sin(a[i]),0,np.cos(a[i])]);c=np.array([s.axis[0],y[i],s.axis[1]]);h=s.t.ray_cast(Vector(c+w*far),Vector(-w),far)
            o[i]=far-h[3] if h[0] is not None else none
        return o
    def at(s,a,y,out=0.):
        a,y=np.broadcast_arrays(np.asarray(a,float),np.asarray(y,float));r=s.r(a,y)+out;return np.stack([s.axis[0]+np.sin(a)*r,y,s.axis[1]+np.cos(a)*r],-1)
def net(nu,nv,wraps=False):
    """Triangles of a grid: nu places along, nv down."""
    i=np.arange((nu if wraps else nu-1));a,b=np.meshgrid(i,np.arange(nv-1),indexing="ij");p=lambda u,v:(u%nu)*nv+v
    A,B,C,D=p(a,b),p(a+1,b),p(a+1,b+1),p(a,b+1);return np.concatenate([np.stack([A,D,C],-1).reshape(-1,3),np.stack([A,C,B],-1).reshape(-1,3)])
TAIL=(64,15)
def tails(legs,lf,top,log=print,**how):
    """The coat below the belt: open in front, down over the thighs. legs: the trousers as they hang; top: what he wears above."""
    nu,nv=TAIL;h=Hull([(legs,lf)]+top);a=np.radians(np.linspace(33,327,nu));y0,y1=1.0,.655;v=np.linspace(0,1,nv)
    ring=h.r(a,np.full(nu,.992))+.006;start=np.empty((nu,nv,3));r=ring
    for j,t in enumerate(v):                                            # never inside what it is to lie on, and wider the lower
        y=y0-(y0-y1)*(t*.90);wide=h.r(a,np.full(nu,y))+.014 if j else ring
        r=np.maximum(np.maximum(ring+t*.135,wide),r);e=np.pad(r,4,mode="edge");r=np.maximum(np.convolve(e,np.ones(9)/9,"valid"),wide if j else ring)
        start[:,j]=np.stack([np.sin(a)*r,np.full(nu,y),h.axis[1]+np.cos(a)*r],-1)
    f=net(nu,nv);pin=np.zeros((nu,nv));pin[:,0]=1;pin[:,1]=.6
    body=make("legs",world(legs),lf);q=fall("tails",world(start.reshape(-1,3)),f,pin.ravel(),[body],**{**dict(frames=60,quality=6,mass=.45,stiff=14.,bend=1.2,gap=.007,shrink=0.,damp=6.),**how})
    bpy.data.objects.remove(body);return back(q),f
END=(7,22)
def ends(legs,lf,over,log=print,**how):
    """The two loose ends of the sash, from its knot down over coat and thigh."""
    nu,nv=END;h=Hull([(legs,lf)]+over);out=[]
    body=[make("legs",world(legs),lf)]+[make("over",world(p),f) for p,f in over]
    for k,(a0,wide,long,lay) in enumerate([(27.,.062,.335,.016),(38.,.056,.255,.027)]):
        t=np.linspace(0,1,nv);u=np.linspace(-.5,.5,nu);y=1.035-long*t;w=wide*np.interp(t,[0,.12,.3,1],[.45,.62,.92,1.08]);A=np.radians(a0+3*t)
        r=np.array([h.r(np.radians(a0)+np.linspace(-.25,.25,5),np.full(5,yy)).max() for yy in y]);r=np.maximum.accumulate(r*.0+np.maximum(r,r[0]))+lay;p=np.empty((nu,nv,3))
        for i,uu in enumerate(u):
            side=np.stack([np.cos(A),0*A,-np.sin(A)],-1);p[i]=np.stack([np.sin(A)*r,y,h.axis[1]+np.cos(A)*r],-1)+side*(uu*w)[:,None]+np.stack([np.sin(A),0*A,np.cos(A)],-1)*(.004*np.cos(uu*2*np.pi*1.5))[None].T
        pin=np.zeros((nu,nv));pin[:,0]=1;pin[:,1]=.7;q=fall("end%d"%k,world(p.reshape(-1,3)),net(nu,nv),pin.ravel(),body,**{**dict(frames=40,quality=6,mass=.4,stiff=25.,bend=9.,gap=.006,own=False),**how})
        out.append(back(q));body.append(make("e",world(back(q)),net(nu,nv)))
    for b in body:bpy.data.objects.remove(b)
    return out,net(nu,nv)
