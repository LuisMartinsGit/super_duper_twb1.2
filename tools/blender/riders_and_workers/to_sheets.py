"""to_sheets.py - the review page's sheets as the game wears them.

Colour goes through SoldierGradeUndo (what the match's light and grading do to a colour, undone), a share of it into the
emission with what glows, and the cloth gets the map UnitCoatDye.shader reads."""
import os
import numpy as np
from PIL import Image
from grade import undo
import cloth as CL, sheet as SH
FLOOR,SCALE,GLOW=.45,1.4,1.25
dec=CL.dec;enc=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
TABLE=CL.table()
def png(path,a):
    os.makedirs(os.path.dirname(path),exist_ok=True);a=(np.clip(a,0,1)*255+.5).astype(np.uint8);Image.fromarray(a,"RGBA" if a.shape[2]==4 else "RGB").save(path,optimize=True)
def half(a):h,w=a.shape[:2];return a.reshape(h//2,2,w//2,2,-1).mean((1,3))
def write(path,c,m,cloth,shine):
    """c, m: colour and mask as on the page. cloth: a map for the dye; shine: a mask for what is steel."""
    lin=undo(dec(c));A=np.clip(lin,.0,1);png(path+"_Albedo.png",enc(A));png(path+"_Emission.png",enc(np.clip((FLOOR*A+GLOW*m[...,1:2]*A)/SCALE,0,1)))
    if cloth:g=dec(c[...,1]);png(path+"_Cloth.png",np.dstack([m[...,0],np.interp(g,*TABLE),np.ones_like(g),np.full_like(g,.5)]))
    if shine:s=m[...,2];png(path+"_Mask.png",np.dstack([.22*s,np.ones_like(s),np.zeros_like(s),.28+.34*s]))
def cloth_faces(mesh,mask):
    """The faces with any cloth of the player's colour on them."""
    h,w=mask.shape;uv=mesh.uv[mesh.idx];n=7;best=np.zeros(len(uv))
    for i in range(n):
        for j in range(n-i):
            a,b=(i+.33)/n,(j+.33)/n;p=uv[:,0]*(1-a-b)+uv[:,1]*a+uv[:,2]*b;best=np.maximum(best,mask[np.clip(((1-p[:,1])*h).astype(int),0,h-1),np.clip((p[:,0]*w).astype(int),0,w-1)])
    return best>.35
def split(mesh,mask):
    """(what is not dyed, what is)"""
    q=cloth_faces(mesh,mask);a,b=mesh.copy(),mesh.copy();a.idx=mesh.idx[~q];b.idx=mesh.idx[q];full=np.ones(len(mesh.pos),bool);return a.only(full),b.only(full)
def packed(meshes,pics,size,log=print):
    """The meshes' islands on a sheet of their own; changes their uv."""
    for f in np.arange(.75,.2,-.02):
        P=SH.Pack(3);[P.add(m,pics,f) for m in meshes];keep=[m.uv.copy() for m in meshes];o=P.make(size,size,lambda *a:None)
        if o is not None:log(f"cloth at {f:.2f} on {size}");return o
        for m,k in zip(meshes,keep):m.uv=k
    raise RuntimeError("does not fit")
