"""sheet.py - cuts pieces out of painted sheets and packs them on a new one."""
import numpy as np
from PIL import Image
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def charts(m):
    """Which island of the sheet each corner is on."""
    n=len(m.pos);r=np.concatenate([m.idx[:,0],m.idx[:,1]]);c=np.concatenate([m.idx[:,1],m.idx[:,2]]);return connected_components(coo_matrix((np.ones(len(r)),(r,c)),shape=(n,n)),directed=False)[1]
class Pack:
    """Rows of rectangles, tallest first. add() what is to go on it, then make(size)."""
    def __init__(s,margin=3):s.items=[];s.margin=margin
    def add(s,mesh,pics,scale=1.,clean=None):
        """pics: arrays (h, w, k), 0..1, rows from the top. Its uv is changed when the sheet is made."""
        s.items.append((mesh,pics,scale,clean))
    def make(s,W,H,log=print):
        M=s.margin;rect=[];key={}
        for i,(m,pics,sc,clean) in enumerate(s.items):
            h,w=pics[0].shape[:2];c=charts(m);px=np.stack([m.uv[:,0]*w,(1-m.uv[:,1])*h],1)
            for k in range(c.max()+1):
                q=np.where(c==k)[0]
                if not len(q):continue
                lo=np.floor(px[q].min(0)).astype(int);hi=np.ceil(px[q].max(0)).astype(int);kk=(id(pics[0]),sc,clean,*lo,*hi);size=np.maximum(np.ceil((hi-lo)*sc).astype(int),1)
                if kk not in key:key[kk]=len(rect);rect.append(dict(lo=lo,hi=hi,size=size,item=i,sc=sc))
                rect[key[kk]].setdefault("who",[]).append((i,q))
        order=sorted(range(len(rect)),key=lambda r:(-rect[r]["size"][1],-rect[r]["size"][0]));fits=s._shelves(rect,order,W,H,M)
        if not fits:return None
        out=[np.zeros((H,W,p.shape[2]),float) for p in s.items[0][1]];done=np.zeros((H,W),bool)
        for r in rect:
            m,pics,sc,clean=s.items[r["item"]];x,y=r["at"];sw,sh=r["size"];h,w=pics[0].shape[:2]
            # with its margin, straight from the old sheet
            X=(np.arange(-M,sw+M)+.5)/sc+r["lo"][0]-.5;Y=(np.arange(-M,sh+M)+.5)/sc+r["lo"][1]-.5
            tiles=[sampled(p,X,Y,sc) for p in pics];tiles=clean(tiles) if clean else tiles;y0,x0=y-M,x-M
            for o,t in zip(out,tiles):
                ys,xs=slice(max(y0,0),min(y0+t.shape[0],H)),slice(max(x0,0),min(x0+t.shape[1],W));o[ys,xs]=t[ys.start-y0:ys.stop-y0,xs.start-x0:xs.stop-x0]
            for i,q in r["who"]:
                mm=s.items[i][0];p=np.stack([mm.uv[q,0]*w,(1-mm.uv[q,1])*h],1);r.setdefault("new",[]).append((i,q,(p-r["lo"])*sc+[x,y]))
        for r in rect:
            for i,q,p in r["new"]:s.items[i][0].uv[q]=np.stack([p[:,0]/W,1-p[:,1]/H],1)
        log(f"{len(rect)} islands on {W} x {H}, filled to {100*sum(np.prod(r['size']+2*M) for r in rect)/W/H:.0f}%");return out
    def _shelves(s,rect,order,W,H,M):
        shelves=[];y=0
        for i in order:
            w,h=rect[i]["size"]+2*M
            if w>W:return False
            best=None
            for sh in shelves:
                # a shelf holds columns: a column is filled from the top as long as pieces fit under one another
                for col in sh["cols"]:
                    if col["w"]>=w and col["y"]+h<=sh["h"]:
                        waste=col["w"]-w
                        if best is None or waste<best[0]:best=(waste,sh,col)
                if sh["x"]+w<=W and h<=sh["h"]:
                    waste=(sh["h"]-h)*.5+6
                    if best is None or waste<best[0]:best=(waste,sh,None)
            if best is None:
                if y+h>H:return False
                sh=dict(y=y,h=h,x=0,cols=[]);shelves.append(sh);y+=h;best=(0,sh,None)
            _,sh,col=best
            if col is None:col=dict(x=sh["x"],w=w,y=0);sh["cols"].append(col);sh["x"]+=w
            rect[i]["at"]=(col["x"]+M,sh["y"]+col["y"]+M);col["y"]+=h
        return True
def sampled(p,X,Y,sc):
    """Values of a picture at columns X and rows Y, averaged when it is made smaller."""
    n=max(1,int(round(1/sc)));o=0
    for a in range(n):
        for b in range(n):
            x=X+(a+.5)/n/sc-.5/sc;y=Y+(b+.5)/n/sc-.5/sc;h,w=p.shape[:2];x=np.clip(x,0,w-1);y=np.clip(y,0,h-1);x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);x1=np.minimum(x0+1,w-1);y1=np.minimum(y0+1,h-1);fx=(x-x0)[None,:,None];fy=(y-y0)[:,None,None]
            o=o+(p[y0][:,x0]*(1-fx)+p[y0][:,x1]*fx)*(1-fy)+(p[y1][:,x0]*(1-fx)+p[y1][:,x1]*fx)*fy
    return o/n/n
def read(path,mode="RGB"):return np.asarray(Image.open(path).convert(mode)).astype(float)/255
