"""moves.py - the Worker's movements as arrays, and the one the Runai adds: a stone from a sling.

Bones have no turn of their own at rest, so a turn is said in the man's own frame (Y up, ahead +Z, his left +X).
Quaternions are (w, x, y, z)."""
import numpy as np
def mul(a,b):
    aw,ax,ay,az=np.moveaxis(np.asarray(a,float),-1,0);bw,bx,by,bz=np.moveaxis(np.asarray(b,float),-1,0)
    return np.stack([aw*bw-ax*bx-ay*by-az*bz,aw*bx+ax*bw+ay*bz-az*by,aw*by-ax*bz+ay*bw+az*bx,aw*bz+ax*by-ay*bx+az*bw],-1)
def inv(a):return np.asarray(a,float)*np.array([1.,-1,-1,-1])
def unit(a):a=np.asarray(a,float);return a/np.linalg.norm(a,axis=-1,keepdims=True)
def rot(q,v):q=np.asarray(q,float);v=np.asarray(v,float);u=q[...,1:];t=2*np.cross(u,v);return v+q[...,:1]*t+np.cross(u,t)
def axis(a,deg):a=unit(a);h=np.radians(np.asarray(deg,float))/2;return np.concatenate([np.broadcast_to(np.cos(h)[...,None],h.shape+(1,)),np.sin(h)[...,None]*a],-1)
def slerp(a,b,t):
    a,b=unit(a),unit(b);d=(a*b).sum(-1,keepdims=True);b=np.where(d<0,-b,b);d=np.clip(np.abs(d),0,1);t=np.asarray(t,float)[...,None];th=np.arccos(d);s=np.sin(th);k=np.where(s<1e-5,1-t,np.sin((1-t)*th)/np.maximum(s,1e-9));m=np.where(s<1e-5,t,np.sin(t*th)/np.maximum(s,1e-9));return unit(k*a+m*b)
def mat(q):
    w,x,y,z=np.moveaxis(unit(q),-1,0);return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def quat(m):
    """Of a turn's matrix (columns: where its three axes go)."""
    m=np.asarray(m,float);t=np.trace(m)
    if t>0:s=np.sqrt(t+1)*2;return np.array([.25*s,(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s])
    i=int(np.argmax(np.diag(m)));j,k=(i+1)%3,(i+2)%3;s=np.sqrt(max(1+m[i,i]-m[j,j]-m[k,k],1e-12))*2;q=np.empty(4);q[0]=(m[k,j]-m[j,k])/s;q[1+i]=.25*s;q[1+j]=(m[j,i]+m[i,j])/s;q[1+k]=(m[k,i]+m[i,k])/s;return q
class Rig:
    def __init__(s,bones,parent,head):s.bones,s.parent,s.head=list(bones),list(parent),np.asarray(head,float)
    def __getitem__(s,b):return s.bones.index(b)
    def world(s,q,l,k=None):
        """q (frames,bones,4), l (frames,bones,3) moved from its place, k size: where every bone is, how it is turned, how large"""
        P,Q=np.zeros(l.shape),np.zeros(q.shape);K=np.ones(l.shape[:2]) if k is None else k.copy()
        for i,p in enumerate(s.parent):
            r=s.head[i]-(s.head[p] if p>=0 else 0)
            if p<0:P[:,i]=r+l[:,i];Q[:,i]=q[:,i]
            else:P[:,i]=P[:,p]+rot(Q[:,p],(r+l[:,i])*K[:,p:p+1]);Q[:,i]=mul(Q[:,p],q[:,i]);K[:,i]*=K[:,p]
        return P,Q,K
    def skin(s,q,l,f,pos,w,k=None):
        P,Q,K=s.world(q[f:f+1],l[f:f+1],None if k is None else k[f:f+1]);M=mat(Q[0])*K[0][:,None,None];T=P[0]-np.einsum("bij,bj->bi",M,s.head);v=np.einsum("bij,vj->vbi",M,pos)+T[None];return (v*w[...,None]).sum(1)
def read(arm):
    """(Rig, {name: (q, l)}) out of the base's armature and its actions."""
    import bpy
    B=[b.name for b in arm.data.bones];R=Rig(B,[B.index(b.parent.name) if b.parent else -1 for b in arm.data.bones],[b.head_local[:] for b in arm.data.bones])
    for b in arm.data.bones:
        assert np.abs(np.array(b.matrix_local)[:3,:3]-np.eye(3)).max()<1e-4,("a bone is turned at rest",b.name)
    arm.animation_data_create();sc=bpy.context.scene;out={}
    for a in bpy.data.actions:
        arm.animation_data.action=a;arm.animation_data.action_slot=a.slots[0];f0,f1=(int(round(x)) for x in a.frame_range);q=np.empty((f1-f0+1,len(B),4));l=np.empty((f1-f0+1,len(B),3))
        for f in range(f0,f1+1):
            sc.frame_set(f)
            for i,b in enumerate(B):
                t,r,_=arm.pose.bones[b].matrix_basis.decompose();q[f-f0,i]=r[:];l[f-f0,i]=t[:]
        out[a.name.split("|")[-1]]=(q,l)
    return R,out
