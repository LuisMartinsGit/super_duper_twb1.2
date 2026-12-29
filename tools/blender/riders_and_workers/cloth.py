"""cloth.py - how light the review page's cloth is, said the way UnitCoatDye.shader reads it."""
import numpy as np
M=np.array([[.4124564,.3575761,.1804375],[.2126729,.7151522,.0721750],[.0193339,.1191920,.9503041]]);W=np.array([.95047,1,1.08883])
dec=lambda c:np.where(c<=.04045,c/12.92,((np.maximum(c,0)+.055)/1.055)**2.4)
def lab(c):
    x=np.asarray(c,float)@M.T/W;d=6/29;f=np.where(x>d**3,np.cbrt(np.maximum(x,1e-9)),x/(3*d*d)+4/29);return np.stack([116*f[...,1]-16,500*(f[...,0]-f[...,1]),200*(f[...,1]-f[...,2])],-1)
POOL=np.array([(.20,.55,1.),(1.,.20,.25),(.20,.90,.35),(1.,.85,.20),(.80,.40,1.),(1.,.55,.15),(.20,1.,.95),(.75,.75,.75),(1.,.40,.70),(.60,.35,.15),(.10,.10,.10),(.55,0,0)])
ease=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def page(T,g):
    """Lightness of the page's cloth in the colour T (sRGB) where the sheet's green is g (linear)."""
    t=dec(np.asarray(T,float));l=t@M[1];g=np.asarray(g,float)[...,None];return lab(np.clip(t*g/.335+max(.05-l,0)*.45*ease(.02,.40,g),0,.92))[...,0]
def game(T,G,B=1.):
    d=lab(dec(np.asarray(T,float)));s=np.hypot(d[1],d[2]);h=np.degrees(np.arctan2(d[2],d[1]));warm=ease(38,62,h)*ease(128,100,h) if s>12 else 0.
    tone=max(15.5,10.3-1.3*B+(.25+.35*B)*d[0]+(11-6.5*B)*warm*ease(50,72,d[0]));return np.clip(tone+(np.asarray(G,float)-.5)*24*(1. if tone>26 else .8)*tone**.35,8,95)
def table(n=65,share=1.,B=1.):
    """green of the sheet (linear, 0..1) -> G. share: how far from the soldiers' cloth to the page's."""
    g=np.linspace(0,1,n);G=np.linspace(0,1,257);w=np.array([1.]*8+[.6]*4);want=np.array([page(T,g) for T in POOL]);have=np.array([game(T,G,B) for T in POOL]);cost=(((want[:,:,None]-have[:,None,:])**2)*w[:,None,None]).sum(0);return g,G[cost.argmin(1)]
