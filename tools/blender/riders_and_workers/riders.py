"""riders.py - what the riders wear for their upgrades, cut from the review page's own models.

The Outrider wears the Cataphract's plates (each bone brings its pieces to the same bone of the other horse), the
Cataphract gets more of his own. Everything is in the wearer's rest pose, on his bones."""
import paths
from unit import *
from scipy.spatial import cKDTree
A=np.array
ART=paths.PAGE
def load(n):u=Unit(ART+n+".json");return u,u.mesh.parts()
def pick(u,p,ids):return u.mesh.only(np.isin(p,ids))
def borrowed(m,src,dst,wide=1.,grow=1.,about=None):
    """A piece of src's, at the same bones of dst. wide: how much narrower or wider the wearer is."""
    o=m.copy();d=np.zeros_like(m.pos)
    for k in range(4):
        for i in np.unique(m.ji[:,k][m.jw[:,k]>0]):
            q=(m.ji[:,k]==i)&(m.jw[:,k]>0);j=dst[src.bones[i]];rel=m.pos[q]-src.head[i];S=A([wide,1.,1.])*grow;new=dst.head[j]*A([1,1,1])+rel*S+A([src.head[i,0]*wide-dst.head[j,0],0,0]);d[q]+=m.jw[q,k:k+1]*new;o.ji[q,k]=j
    o.pos=d;o.ji[o.jw==0]=0;n=o.nrm/A([wide,1,1]);o.nrm=n/np.linalg.norm(n,axis=1,keepdims=True);return o
def surface(m,n=60000,seed=1):
    r=np.random.default_rng(seed);a,b,c=(m.pos[m.idx[:,i]] for i in range(3));N=np.cross(b-a,c-a);ar=np.linalg.norm(N,axis=1);f=r.choice(len(ar),n,p=ar/ar.sum());u,v=r.random(n),r.random(n);k=u+v>1;u[k]=1-u[k];v[k]=1-v[k];return a[f]+(b-a)[f]*u[:,None]+(c-a)[f]*v[:,None],N[f]/np.maximum(ar[f],1e-12)[:,None]
def seated(m,on,gap=.012,rigid=True):
    """Every piece moves out by itself until none of it is in what it lies on."""
    P,N=on;t=cKDTree(P);p=m.parts();o=m.copy()
    for _ in range(4):
        d,i=t.query(o.pos,k=6);s=((o.pos[:,None]-P[i])*N[i]).sum(-1).mean(1);near=d[:,0]<.16
        for k in range(p.max()+1):
            q=p==k;bad=np.maximum(gap-s,0)*near*q
            if bad.max()<1e-3:continue
            if rigid:w=N[i][:,0][q&(bad>1e-3)].mean(0);w/=np.linalg.norm(w)+1e-9;o.pos[q]+=w*np.percentile(bad[q],96)
            else:o.pos[q]+=N[i][q].mean(1)*bad[q][:,None]
    return o
def clipped(m,f):
    """What of a mesh lies where f(places) > 0, cut along the line."""
    d=f(m.pos);W=np.zeros((len(m.pos),64));np.put_along_axis(W,m.ji,0,1)
    for k in range(4):W[np.arange(len(W)),m.ji[:,k]]+=m.jw[:,k]
    P,N,U,WW=[*m.pos],[*m.nrm],[*m.uv],[*W];cut={};out=[]
    def edge(a,b):
        k=(min(a,b),max(a,b))
        if k not in cut:t=d[a]/(d[a]-d[b]);cut[k]=len(P);P.append(P[a]*(1-t)+P[b]*t);n=N[a]*(1-t)+N[b]*t;N.append(n/(np.linalg.norm(n)+1e-9));U.append(U[a]*(1-t)+U[b]*t);WW.append(WW[a]*(1-t)+WW[b]*t)
        return cut[k]
    for t in m.idx:
        poly=[]
        for i in range(3):
            a,b=t[i],t[(i+1)%3]
            if d[a]>0:poly.append(a)
            if (d[a]>0)!=(d[b]>0):poly.append(edge(a,b))
        for i in range(1,len(poly)-1):out.append((poly[0],poly[i],poly[i+1]))
    W=A(WW);j=np.argsort(-W,1)[:,:4];w=np.take_along_axis(W,j,1);w/=w.sum(1,keepdims=True);o=Mesh(A(P),A(N),A(U),j,w,A(out,int));return o.only(np.ones(len(P),bool))
def pushed(m,on,gap=.012,reach=.13):
    """A set of pieces moves out together: where one of them is in what it lies on, its neighbours go with it."""
    P,N=on;t=cKDTree(P);o=m.copy();near=cKDTree(m.pos).query_ball_point(m.pos,reach)
    for _ in range(3):
        d,i=t.query(o.pos,k=8);s=((o.pos[:,None]-P[i])*N[i]).sum(-1).mean(1);n=N[i].mean(1);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9;need=np.maximum(gap-s,0)*(d[:,0]<.2)
        if need.max()<1e-3:break
        D=np.zeros_like(o.pos)
        for a,b in enumerate(near):
            b=A(b);w=(1-(np.linalg.norm(m.pos[b]-m.pos[a],axis=1)/reach)**2)**2;v=need[b]*w;k=v.argmax()
            if v[k]>0:u=(n[b]*v[:,None]).sum(0);D[a]=u/(np.linalg.norm(u)+1e-9)*v[k]
        o.pos=o.pos+D
    return o
def welded(m):
    """Corners at one place with one place on the sheet are one."""
    k=np.round(np.concatenate([m.pos/2e-5,m.uv*20000],1)).astype(np.int64);_,a,b=np.unique(k,axis=0,return_index=True,return_inverse=True);b=b.ravel();n=np.zeros((len(a),3));np.add.at(n,b,m.nrm);n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9);return Mesh(m.pos[a],n,m.uv[a],m.ji[a],m.jw[a],b[m.idx])
def moved(m,by=(0,0,0),grow=(1,1,1),about=None):
    o=m.copy();c=o.pos.mean(0) if about is None else A(about,float);o.pos=(o.pos-c)*A(grow,float)+c+A(by,float);return o
def bound(m,u,bone):o=m.copy();o.ji[:]=0;o.ji[:,0]=u[bone];o.jw[:]=0;o.jw[:,0]=1;return o
