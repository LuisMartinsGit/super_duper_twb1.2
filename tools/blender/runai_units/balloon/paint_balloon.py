"""paint_balloon.py - the sheet of the Runai's scouting balloon.

    python paint_balloon.py <work folder> <art folder>

One sheet for all of it (ScoutBalloon_*, 1024 a side; balloon.py says what lies where): silk in the player's colour with
cream piping, a woven teal band, silver, wicker, carpets. Colours are thought of as they are seen in a match and go through
the same undoing of its light as the units' (riders_and_workers/grade.py); what is the player's is printed for every player
by UnitCoatDye.shader. Every fold and stitch is a height in metres, and the bumps are computed from it."""
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,"..","..","riders_and_workers")]
import numpy as np
from scipy.ndimage import map_coordinates
import grade,to_sheets as TS,balloon as B
sys.path.append(os.path.join(HERE,"..","worker"))                        # last: it has a cloth.py of its own
from paint import S,ease,noise,save
dec,enc=grade.dec,TS.enc
CREAM,TEAL,PLUM,SILVER,GOLD,RUST=S(.83,.765,.63),S(.14,.49,.51),S(.36,.19,.43),S(.62,.645,.69),S(.80,.60,.27),S(.44,.165,.125)
WICKER,LEATHER,CORD,LINEN,WOOD=S(.665,.505,.305),S(.40,.255,.165),S(.62,.50,.34),S(.67,.575,.425),S(.42,.29,.18)
PAD=4;N=B.SIDE
class Sheet:
    def __init__(s):s.c=np.zeros((N,N,3))+S(.5,.45,.4);s.n=np.zeros((N,N,3))+[0,0,1.];s.C=np.zeros((N,N));s.G=np.full((N,N),.3);s.shine=np.zeros((N,N));s.glow=np.zeros((N,N,3))
    def at(s,name):
        """The rectangle and a rim round it: rows and columns of the picture, u, v (0..1, clamped)."""
        x,y,w,h=B.RECTS[name];X=np.arange(x-PAD,x+w+PAD);Y=np.arange(y-PAD,y+h+PAD);U,V=np.meshgrid(np.clip((X+.5-x)/w,0,1),np.clip((Y+.5-y)/h,0,1));return np.ix_(N-1-Y,X),U,V
    def put(s,name,c,height,wide,high,cloth=None,light=None,shine=None,glow=None,deep=1.):
        """c: colour as seen; height (m), with the metres the rectangle measures there across and along."""
        r,U,V=s.at(name);w,h=B.RECTS[name][2:];hx=np.gradient(height,axis=1)*w/np.maximum(wide,.02);hy=np.gradient(height,axis=0)*h/np.maximum(high,.02);n=np.stack([-hx*deep,-hy*deep,np.ones_like(hx)],-1);n/=np.linalg.norm(n,axis=-1,keepdims=True);s.n[r]=n;s.c[r]=c
        for a,v in((s.C,cloth),(s.G,light),(s.shine,shine),(s.glow,glow)):
            if v is not None:a[r]=v
def sky(D,name,U,V):g=D["sky/"+name];return map_coordinates(g,[U*(g.shape[0]-1),V*(g.shape[1]-1)],order=1,mode="nearest")
def round_(d,r):
    """A cord of radius r lying on the cloth: its height at a distance d from its middle."""
    return np.sqrt(np.clip(1-(d/r)**2,0,1))*r
def mix(a,b,t):t=np.clip(t,0,1)[...,None];return a*(1-t)+b*t
def strokes(shape,along,across,seed):return noise(shape,(along,across),seed)
def gore(s,D,k):
    name=f"gore{k}";r,U,V=s.at(name);y,rad,_,_=B.seam(V);wide=(rad+.62*B.belly(V))*B.tau/B.GORES;sk=sky(D,name,U,V);e=(.5-np.abs(U-.5))*wide;side=np.sign(U-.5);n1=noise(U.shape,(26,5),3+k)
    pucker=np.exp(-e/.085)*np.sin(V*B.LONG/.092*B.tau+n1*1.6+side*.8)*ease(.25,.7,y)*ease(3.2,2.7,y);pleat=np.sin(U*B.tau*4+n1*.8)*(ease(.85,.10,y)*.9+ease(2.35,2.95,y)*.75);H=.0050*pucker+.0055*pleat+.0022*noise(U.shape,(9,4),11+k)
    g=(.335 if k==0 else .255)*(.50+.80*sk**.85)*(1+.13*pucker+.11*pleat)*(1+.055*strokes(U.shape,16,34,5+k)+.03*strokes(U.shape,60,70,8+k));C=np.ones(U.shape);c=S(.5,.5,.5)*np.ones(U.shape+(1,))
    # panels sewn together, one row of stitches each
    rows=(y-.36)/.455;f=np.abs(rows-np.round(rows))*.455;sew=ease(.0085,.003,f)*(np.round(rows)>-1);g=g*(1-.30*sew);H=H-.0035*sew
    # the woven band over the hem, and a narrow one round the mouth
    lit=(.46+.80*sk**.85)*(1+.05*strokes(U.shape,16,34,21+k));a,b=B.BAND;x=U*4;q=(y-a)/(b-a);on=(q>0)&(q<1);d=np.abs(x%1-.5)*2*.095+np.abs(q-.5)*(b-a);star=ease(.060,.054,d)-ease(.040,.034,d)+ease(.022,.016,d);dots=ease(.019,.013,np.hypot(((x+.5)%1-.5)*wide/4,(np.abs(q-.5)-.235)*(b-a)));edge=np.minimum(q,1-q)*(b-a)
    band=mix(TEAL*np.ones(U.shape+(1,)),CREAM,np.maximum(star,dots));band=mix(band,CREAM,ease(.024,.020,edge));band=mix(band,PLUM*1.15,ease(.0355,.0325,edge)*ease(.0245,.0275,edge));c=np.where(on[...,None],band*lit[...,None],c);C=np.where(on,0,C);H=np.where(on,.0030*(star+dots)+.004*ease(.024,.016,edge)+.25*H,H)
    on=(y>.070)&(y<.150);c=np.where(on[...,None],mix(GOLD*np.ones(U.shape+(1,)),CREAM,ease(.017,.013,np.minimum(y-.070,.150-y)))*lit[...,None],c);C=np.where(on,0,C)
    # cream piping down the seams
    p=.0185;on=e<p;c=np.where(on[...,None],CREAM*((.74+.42*sk**.85)*(.70+.42*round_(e,p)/p))[...,None],c);C=np.where(on,0,C);H=np.where(on,.0015+round_(e,p)*.9,H);g=g*(1-.34*ease(.050,p,e)*(~on))
    # the sun-stone lights the woven band over the mouth and the piping near it; on the player's own colour its gold would turn violet or brown
    warm=np.exp(-np.maximum(y-.10,0)/.22);s.put(name,c,H,wide,np.full(U.shape,B.LONG),C,g,None,S(1,.62,.26)[None,None]*(warm*.55*(C<.5))[...,None],1.25)
def rest(s,D):
    # the silver crown: beaten plates between ribs
    r,U,V=s.at("crown");v=B.CROWN+(1-B.CROWN)*V;_,rad,_,_=B.seam(v);wide=(rad+.5*B.belly(v))*B.tau/B.GORES;e=(.5-np.abs(U-.5))*wide;long=(1-B.CROWN)*B.LONG;sk=sky(D,"crown",U,V);st=strokes(U.shape,5,9,31);rib=ease(.0165,.0125,e);foot=ease(.034,.030,V*long);l=(.62+.62*sk)*(1+.17*st+.07*strokes(U.shape,20,20,33));plate=np.abs(((V*long/.115)%1)-.5)*.115;l=l*(1-.30*ease(.0045,.0015,plate)*(V*long>.05))
    c=SILVER*l[...,None];c=mix(c,S(.78,.80,.83)*(.80+.40*round_(e,.0165)/.0165)[...,None]*(.75+.40*sk)[...,None],rib);c=c*(1-.30*ease(.034,.0165,e)*(1-rib))[...,None];c=mix(c,CREAM*(.75+.4*sk)[...,None],foot);s.put("crown",c,round_(e,.0165)*.9+.003*st+.004*foot,wide,np.full(U.shape,long),0,None,1-.9*foot,0)
    # the hem: scallops of the player's silk with a cream border
    r,U,V=s.at("valance");fall=.115+.125*np.abs(np.sin(B.tau*U))**.75;d=V*fall;wide=np.full(U.shape,.71);sk=sky(D,"valance",U,V);slope=np.abs(np.gradient(fall,axis=1)*B.RECTS["valance"][2]/.71);d=d/np.sqrt(1+slope**2);w=np.cos(U*B.tau*8+.5)*(1-V);g=.30*(.55+.62*sk)*(1+.16*w)*(1+.07*strokes(U.shape,12,20,41))*(1-.35*ease(.80,1,V));hem=ease(.030,.0265,d);lit=(.62+.50*sk)*(1+.13*w)
    c=mix(np.zeros(U.shape+(3,)),CREAM*lit[...,None],hem);thin=ease(.0475,.0450,d)*ease(.0385,.0410,d);c=mix(c,S(.70,.71,.73)*lit[...,None],thin);s.put("valance",c,.007*w+.004*hem,wide,fall,1-np.maximum(hem,thin),g,0,0)
    # wicker: rows of split cane that go over and under
    r,U,V=s.at("wicker");wide,high=.60,.47;y=V*high;row=y/.0295;j=np.floor(row);fy=row-j;x=U*12+.5*(j%2);over=np.abs(np.sin(np.pi*x));cane=np.sqrt(np.clip(1-(2*fy-1)**2,0,1));h=cane*(.35+.65*over);tone=1+.10*np.sin(j*2.4+np.floor(x)*1.7)+.05*strokes(U.shape,30,12,51);sk=sky(D,"wicker",U,V);c=WICKER*((.26+.80*h**.9)*tone*(.55+.95*sk))[...,None]
    dark=ease(.115,.125,y)*ease(.190,.180,y);c=c*(1-dark[...,None]*(1-S(.60,.42,.40)));dark=ease(.330,.340,y)*ease(.375,.365,y);c=c*(1-dark[...,None]*(1-S(.42,.72,.72)));c=c*(.72+.28*ease(0,.10,y))[...,None];s.put("wicker",c,.0105*h,np.full(U.shape,wide),np.full(U.shape,high),0,None,0,0)
    r,U,V=s.at("inside");y=V*.62;row=y/.03;j=np.floor(row);h=np.sqrt(np.clip(1-(2*(row-j)-1)**2,0,1))*(.4+.6*np.abs(np.sin(np.pi*(U*40+.5*(j%2)))));s.put("inside",WICKER*((.20+.55*h)*(.30+.55*ease(.35,1,V)))[...,None],.006*h,np.full(U.shape,2.1),np.full(U.shape,.62),0,None,0,0)
    # the rim, bound with leather
    r,U,V=s.at("leather");t=(U*11+V*1.0)%1;f=np.sqrt(np.clip(1-(2*t-1)**2,0,1));top=.5+.5*np.sin(V*B.tau);s.put("leather",LEATHER*((.45+.62*f)*(.62+.62*top)*(1+.06*strokes(U.shape,8,20,61)))[...,None],.006*f,np.full(U.shape,.60),np.full(U.shape,.21),0,None,0,0)
    # a carpet: rust ground, borders, a lozenge, fringes
    r,U,V=s.at("carpet");wide,high=.345,.80;x=(U-.5)*wide;y=V*high;fr=.055;e=np.minimum(np.minimum(U,1-U)*wide,np.minimum(y-fr,high-y+.03));sk=sky(D,"carpet",U,V);yy=(y-fr)%.215-.1075;loz=np.abs(x)/.085+np.abs(yy)/.095;c=RUST*np.ones(U.shape+(1,));c=mix(c,CREAM,ease(1.04,.99,loz)-ease(.84,.79,loz));c=mix(c,TEAL*1.05,ease(.80,.75,loz));c=mix(c,GOLD,ease(.40,.33,loz))
    tri=(np.abs(((y-fr)/.043)%1-.5)*.043<(.026-np.abs(e-.040))*.62)&(np.abs(e-.040)<.022);c=np.where(tri[...,None],CREAM,c);c=mix(c,PLUM*.95,ease(.018,.015,e));c=mix(c,CREAM*.96,ease(.0065,.0045,np.abs(e-.0205)));strand=np.abs(np.sin(np.pi*x/.0125));f=y<fr;c=np.where(f[...,None],CREAM*(.42+.62*strand**.6)[...,None],c);wv=1+.06*strokes(U.shape,60,24,71)+.05*strokes(U.shape,10,40,72);s.put("carpet",c*((.52+.66*sk)*wv)[...,None],np.where(f,.003*strand,.0016*np.sin(y/.010*B.tau)+.0016*strokes(U.shape,50,24,71)),np.full(U.shape,wide),np.full(U.shape,high),0,None,0,0)
    # silver of rings, spyglass and pan: brushed round, bright on one side
    r,U,V=s.at("silver");l=(.74+.34*np.sin(U*B.tau*2+.7))*(1+.10*strokes(U.shape,14,3,81));gr=ease(.030,.012,np.abs(((V*6)%1)-.5));s.put("silver",SILVER*(l*(1-.30*gr))[...,None],-.002*gr,np.full(U.shape,.25),np.full(U.shape,.40),0,None,1,0)
    r,U,V=s.at("rope");t=np.abs(np.sin(np.pi*(U*2+V*9)));s.put("rope",CORD*((.50+.58*t)*1.0)[...,None],.0022*t,np.full(U.shape,.08),np.full(U.shape,.55),0,None,0,0)
    r,U,V=s.at("stake");g=strokes(U.shape,3,40,91);s.put("stake",WOOD*((.80+.18*g)*(.75+.35*V))[...,None],.001*g,np.full(U.shape,.27),np.full(U.shape,.5),0,None,0,0)
    # sacks of linen, tied at the neck
    r,U,V=s.at("sack");y=V*.33;fold=np.sin(U*B.tau*7+.6*np.sin(U*B.tau*2))*ease(.10,.20,y);tie=ease(.0145,.0115,np.abs(y-.262));sk=sky(D,"sack",U,V);c=LINEN*((.52+.75*sk)*(1+.16*fold)*(1+.07*strokes(U.shape,16,14,95)))[...,None];c=mix(c,LEATHER*.75,tie);s.put("sack",c,.005*fold+.004*tie,np.full(U.shape,.42),np.full(U.shape,.33),0,None,0,0)
    # the pennant: plum with cream borders, and three stars
    r,U,V=s.at("pennant");x=U*1.18;half=np.interp(U,[0,.72,1],[.150,.215,.235]);e=(.5-np.abs(V-.5))*half;e=np.minimum(e,(1-U)*1.18);sk=.75;w=np.cos(5.2*x+.4)*.5+np.cos(9*x)*.25;l=(.86+.22*w)*(1+.07*strokes(U.shape,6,30,97));c=PLUM*np.ones(U.shape+(1,));c=mix(c,CREAM,ease(.0235,.0205,e));d=np.hypot((x+.12)%.30-.15,(V-.5)*half);c=mix(c,CREAM,(ease(.048,.043,d)-ease(.030,.026,d))*(x>.12)*(x<1.0));s.put("pennant",c*l[...,None],.002*w+.002*ease(.0235,.0195,e),np.full(U.shape,1.18),np.full(U.shape,.2),0,None,0,0)
def main(work,art):
    D=np.load(os.path.join(work,"balloon.npz"));s=Sheet();gore(s,D,0);gore(s,D,1);rest(s,D);os.makedirs(art,exist_ok=True);P=os.path.join(art,"ScoutBalloon")
    c=np.clip(s.c,0,1);u,inv=np.unique((enc(c)*255).round().astype(np.uint8).reshape(-1,3),axis=0,return_inverse=True);A=np.clip(grade.undo(dec(u/255.)),0,1)[inv.ravel()].reshape(c.shape);save(P+"_Albedo.png",enc(A));save(P+"_Emission.png",enc(np.clip((TS.FLOOR*A+s.glow)/TS.SCALE,0,1)));save(P+"_Normal.png",s.n*.5+.5)
    save(P+"_Cloth.png",np.dstack([s.C,np.interp(np.clip(s.G,0,1),*TS.TABLE),np.ones((N,N)),np.full((N,N),.5)]));save(P+"_Mask.png",np.dstack([.30*s.shine,np.ones((N,N)),np.zeros((N,N)),.26+.38*s.shine]));print("painted",P)
if __name__=="__main__":main(*sys.argv[1:3])
