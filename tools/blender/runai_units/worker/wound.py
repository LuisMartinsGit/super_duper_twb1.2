"""wound.py - what he has wound round himself: the cloth on his head and the sash.

A turn is a flat band laid round him, thick in its middle and folded along; turns lie over one another. All turns
together are the fine shape; the light one is a skin round them."""
import numpy as np
class Turn:
    """One turn: front (n, nv, 3), its outside from the low edge to the high one, going round; mesh(): thick, with a back."""
    def __init__(s,front,back,wide,wraps=True):s.front,s.back,s.wide,s.wraps=front,back,wide,wraps
    def mesh(s):
        n=len(s.front);ring=np.concatenate([s.front,s.back[:,::-1][:,1:-1]],1);m=ring.shape[1];i,j=np.meshgrid(np.arange(n if s.wraps else n-1),np.arange(m),indexing="ij");p=lambda a,b:(a%n)*m+b%m
        q=np.stack([p(i,j),p(i,j+1),p(i+1,j+1),p(i+1,j)],-1).reshape(-1,4);return ring.reshape(-1,3),np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]])
def turn(path,up,out,wide,thick,folds,phase=0.,nv=25,deep=.13,wraps=True):
    """path (n,3), up and out (n,3) unit: a band along it, wide across `up`, thick along `out`, with soft pleats."""
    n=len(path);s=np.linspace(-1,1,nv);t=np.arange(n)/n*2*np.pi;w0=np.broadcast_to(wide,n);thick=np.broadcast_to(thick,n)
    body=np.sqrt(np.clip(1-np.abs(s)**2.6,0,1));rows=[]
    for j,x in enumerate(s):
        # folds run along the band and wander a little across it
        w=x+.16*np.sin(2*t+phase)+.09*np.sin(5*t+2.1*phase);come=.55+.45*np.sin(3*t+1.7*phase)
        ripple=1+deep*body[j]*(np.cos(folds*np.pi*w)*come+.5*np.cos(folds*1.9*np.pi*w+1.3*phase)*(1-come))-.10*np.exp(-((x-.35*np.sin(t+phase))/.10)**2)
        rows.append(path+up*(x*w0*.5)[:,None]+out*(thick*body[j]*ripple)[:,None])
    return Turn(np.stack(rows,1),np.stack([path+up*(x*w0*.5)[:,None]-out*(.35*thick*body[j])[:,None] for j,x in enumerate(s)],1),float(np.mean(w0)),wraps)
class Skull:
    """An egg round his head. Up is y, ahead is z."""
    def __init__(s,c=(0.,1.655,.052),r=(.084,.112,.104)):s.c,s.r=np.array(c),np.array(r)
    def at(s,a,e,out=0.):
        """a: way round (0 ahead, + to his left), e: up from the level through its middle; both radians"""
        d=np.stack([np.sin(a)*np.cos(e),np.sin(e),np.cos(a)*np.cos(e)],-1);n=d/s.r;n/=np.linalg.norm(n,axis=-1,keepdims=True);return s.c+d*s.r+n*np.asarray(out)[...,None],n
# height of the turn's middle over the skull's (deg), how far it leans, which way it is low (180 = behind), how wide, how thick, how far out, pleats
HEAD=[(11.,  13., 180., .052, .0165, .003, 2.0),
      (22.,  19., 118., .056, .0180, .0085,2.4),
      (22.,  19.,-114., .056, .0180, .0145,2.0),
      (39.,  16.,  98., .054, .0165, .0110,2.4),
      (40.,  16., -92., .054, .0165, .0160,2.0),
      (59.,   9., 165., .054, .0135, .0085,2.4)]
def headcloth(sk=None,n=120,plan=HEAD):
    """([Turn], crown): the turns from the brow up, and the crown under them as a grid (way round, up)."""
    sk=sk or Skull();a=np.arange(n)/n*2*np.pi;turns=[]
    for k,(e0,lean,low,wide,thick,out,folds) in enumerate(plan):
        e=np.radians(e0-lean*np.cos(a-np.radians(low)));p,nn=sk.at(a,e,np.full(n,out)+.0014*np.sin(3*a+k)+.0008*np.sin(7*a+2.3*k))
        along=np.roll(p,-1,0)-np.roll(p,1,0);along/=np.linalg.norm(along,axis=1,keepdims=True);up=np.cross(nn,along);up/=np.linalg.norm(up,axis=1,keepdims=True);up*=np.sign(up[:,1:2])
        turns.append(turn(p,up,nn,wide*(1+.09*np.sin(2*a+1.3*k)+.05*np.sin(5*a+k)),thick*(1+.12*np.sin(3*a+2*k)),folds,1.7*k))
    m=20;e=np.radians(np.linspace(40,90,m));P=[]
    for i in range(n):r=np.sin(8*a[i]+.6*np.sin(3*a[i]))*.0020*np.sin(np.linspace(0,np.pi,m));p,_=sk.at(np.full(m,a[i]),e,.0150+r);P.append(p)
    return turns,np.array(P)
def grid_mesh(g,wraps=True):
    n,m=g.shape[:2];i,j=np.meshgrid(np.arange(n if wraps else n-1),np.arange(m-1),indexing="ij");p=lambda u,v:(u%n)*m+v;q=np.stack([p(i,j),p(i,j+1),p(i+1,j+1),p(i+1,j)],-1).reshape(-1,4);return g.reshape(-1,3),np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]])
def sash(hull,n=120,low=1.0,high=1.094):
    """Three turns round his waist, over the coat: [Turn]."""
    a=np.arange(n)/n*2*np.pi;out=[]
    for k,(y,lean,way,wide,thick,lay) in enumerate([(1.010,.000,20.,.060,.0090,.0085),(1.070,.005,200.,.050,.0080,.003),(1.044,.013,75.,.052,.0085,.0080)]):
        h=y-lean*np.cos(a-np.radians(way));r=hull.r(a,h);r=np.real(np.fft.ifft(np.fft.fft(np.maximum(r,.8*r.mean()))*(np.abs(np.fft.fftfreq(n)*n)<7)));p=np.stack([hull.axis[0]+np.sin(a)*(r+lay),h,hull.axis[1]+np.cos(a)*(r+lay)],-1)
        o=np.stack([np.sin(a),0*a,np.cos(a)],-1);al=np.roll(p,-1,0)-np.roll(p,1,0);al/=np.linalg.norm(al,axis=1,keepdims=True);up=np.cross(o,al);up/=np.linalg.norm(up,axis=1,keepdims=True);up*=np.sign(up[:,1:2]);o=np.cross(al,up);o*=np.sign((o*np.stack([np.sin(a),0*a,np.cos(a)],-1)).sum(1,keepdims=True))
        out.append(turn(p,up,o,wide,thick,2.2,2.1*k,deep=.18))
    return out
def knot(at,out,size=.021):
    """Where the sash is tied: a small firm knot, two turns crossed."""
    parts=[]
    for k,(tilt,r) in enumerate([(.5,1.),(-.6,1.15)]):
        n=40;t=np.arange(n)/n*2*np.pi;o=np.asarray(out,float);o/=np.linalg.norm(o);s=np.cross([0,1,0],o);s/=np.linalg.norm(s);u=np.cross(o,s);u2=u*np.cos(tilt)+s*np.sin(tilt);s2=s*np.cos(tilt)-u*np.sin(tilt)
        c=np.asarray(at)+o*size*.55;p=c+(u2[None]*np.cos(t)[:,None]*size*1.05*r+o[None]*np.sin(t)[:,None]*size*.62*r);nn=(u2[None]*np.cos(t)[:,None]+o[None]*np.sin(t)[:,None]);parts.append(turn(p,np.repeat(s2[None],n,0),nn,size*1.5,size*.42,2.,k*1.3,nv=13))
    return parts
