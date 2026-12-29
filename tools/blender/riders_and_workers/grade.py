import paths
import numpy as np
from PIL import Image
U=paths.ALANTHOR[:-1]
def dec(c): return np.where(c<=.04045,c/12.92,((np.maximum(c,0)+.055)/1.055)**2.4)
def enc(c): return np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
def load_lut(p=U+"/Art/Soldiers/SoldierGradeUndo.png",flip=True):
    L=np.asarray(Image.open(p).convert('RGB')).astype(np.float64)/255
    return dec(L[::-1] if flip else L).reshape(25,25,25,3)   # [g][b][r]
LUT=load_lut()
def undo(c,L=None):
    L=LUT if L is None else L; c=np.asarray(c,np.float64)
    q=np.sqrt(np.clip(c,0,1))*24;i=np.minimum(q.astype(int),23);f=q-i;o=np.zeros(c.shape)
    for k in range(8):
        s=np.array([k&1,(k>>1)&1,k>>2]);w=np.prod(np.where(s,f,1-f),-1)
        o+=L[i[...,1]+s[1],i[...,2]+s[2],i[...,0]+s[0]]*w[...,None]
    return o
