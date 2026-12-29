"""mailtex.py - a tile of mail: colour as seen and bumps."""
import numpy as np
from PIL import Image
def tile(n=256,rows=8):
    y,x=np.mgrid[0:n,0:n].astype(float)/n*rows;h=np.zeros((n,n));R,r=.50,.135
    for dy in range(-1,rows+2):
        for dx in range(-1,rows+2):
            cx=dx+(.5 if dy%2 else 0);cy=dy*1.0
            for ox in (0,):
                d=np.hypot((x-cx),(y-cy)*1.0);k=np.abs(d-R*.86);a=np.clip(1-(k/r)**2,0,1)**.5;lean=((y-cy)*(1 if dy%2 else 1))*.35;h=np.maximum(h,a*(0.72+lean)*(a>0))
    h=(h-h.min())/(np.ptp(h)+1e-9);gx=(np.roll(h,-1,1)-np.roll(h,1,1))*n/rows*.045;gy=(np.roll(h,-1,0)-np.roll(h,1,0))*n/rows*.045
    N=np.dstack([-gx,gy,np.ones_like(h)]);N/=np.linalg.norm(N,axis=2,keepdims=True);light=np.clip(N@np.array([-.35,.55,.76]),0,1);c=np.array([.52,.56,.62])*(.16+.95*h[...,None]**1.2*light[...,None]);c+=np.array([.9,.95,1.])*(np.clip(light-.86,0,1)*3.2*h)[...,None]*.35;return np.clip(c,0,1),N
