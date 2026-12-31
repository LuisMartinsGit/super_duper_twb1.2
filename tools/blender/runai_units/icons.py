"""icons.py - the signs on the buttons of the Runai's Fortress techs and of the Scout's balloon.

    python icons.py <out folder>

White on nothing, 256 points, like the rest of Assets/Resources/UI/Icons/Tech (compare unit_skills/icons.py). Drawn at
eight times the size in a square of 256, y down. No sign of a real faith (docs/Design/UI_Skins.md)."""
import math,os,sys
from PIL import Image,ImageDraw
K=8;N=256
class Pen:
    def __init__(s):s.im=Image.new("L",(N*K,N*K),0);s.d=ImageDraw.Draw(s.im)
    def poly(s,p,on=255):s.d.polygon([(x*K,y*K) for x,y in p],fill=on)
    def disc(s,x,y,r,on=255,ry=None):ry=ry or r;s.d.ellipse([(x-r)*K,(y-ry)*K,(x+r)*K,(y+ry)*K],fill=on)
    def line(s,p,w,on=255,round_=True):
        for a,b in zip(p,p[1:]):
            d=math.hypot(b[0]-a[0],b[1]-a[1]) or 1;nx,ny=-(b[1]-a[1])/d*w/2,(b[0]-a[0])/d*w/2;s.poly([(a[0]+nx,a[1]+ny),(b[0]+nx,b[1]+ny),(b[0]-nx,b[1]-ny),(a[0]-nx,a[1]-ny)],on)
        for q in(p if round_ else p[1:-1]):s.disc(q[0],q[1],w/2,on)
    def save(s,path):a=s.im.resize((N,N),Image.LANCZOS);o=Image.new("RGBA",(N,N),(255,255,255,0));o.putalpha(a);o.save(path)
def bezier(a,b,c,d,n=24):return [((1-t)**3*a[0]+3*(1-t)**2*t*b[0]+3*(1-t)*t*t*c[0]+t**3*d[0],(1-t)**3*a[1]+3*(1-t)**2*t*b[1]+3*(1-t)*t*t*c[1]+t**3*d[1]) for t in(i/n for i in range(n+1))]
def balloon(p,x,y,s,seams=True,basket=True):
    """The game's balloon: a pointed drop, seams, a basket on two cords. x, y: the middle of its silk; s: half its width."""
    f=lambda u,v:(x+u*s,y+v*s);right=bezier(f(0,-1.42),f(.10,-1.10),f(1.0,-.95),f(1.0,-.18))+bezier(f(1.0,-.18),f(1.0,.52),f(.42,.88),f(.27,1.22));left=[(2*x-a,b) for a,b in reversed(right)];p.poly(right+left)
    if seams:
        g=max(3.2,s*.085)
        for k in(-1,1):p.line(bezier(f(0,-1.30),f(.12*k,-1.0),f(.40*k,-.80),f(.40*k,-.16))+bezier(f(.40*k,-.16),f(.40*k,.45),f(.17*k,.90),f(.11*k,1.25)),g,0)
    if basket:
        for k in(-1,1):p.line([f(.24*k,1.22),f(.27*k,1.60)],max(3.,s*.07))
        p.poly([f(-.36,1.58),f(.36,1.58),f(.28,2.02),f(-.28,2.02)])
def scouting(p):
    """One that hangs on its rope, and what it sees round it."""
    balloon(p,128,92,50);p.line([(128,192),(128,222)],5);p.poly([(112,226),(144,226),(136,240),(120,240)])
    for k in(-1,1):
        for r,a0,a1 in((88,-24,30),(112,-20,26)):p.line([(128+k*r*math.cos(math.radians(a)),104+r*math.sin(math.radians(a))) for a in range(a0,a1+1,3)],8.5)
def send(p):
    """One on its way, the wind behind it."""
    im=Pen();balloon(im,128,104,56);im.im=im.im.rotate(-14,resample=Image.BICUBIC,center=(128*K,128*K),translate=(34*K,0));p.im.paste(255,(0,0),im.im);p.d=ImageDraw.Draw(p.im)
    for y,a,b in((66,22,84),(100,8,74),(134,22,88),(168,40,100)):p.line([(a,y),(b,y)],9.5)
def sandcutting(p):
    """A block of sandstone with two courses, and the saw that is halfway through it."""
    p.poly([(26,150),(118,196),(118,240),(26,194)]);p.poly([(26,150),(118,104),(210,150),(118,196)]);p.poly([(210,150),(210,194),(118,240),(118,196)])
    for a,b in(((26,150),(118,196)),((118,196),(210,150)),((118,196),(118,240))):p.line([a,b],6,0)
    p.line([(26,173),(118,219)],4.5,0);p.line([(118,219),(210,173)],4.5,0);p.line([(72,174),(72,196)],4.5,0,False);p.line([(164,196),(164,218)],4.5,0,False)
    # the cut, and the blade standing in it
    p.line([(84,121),(166,162)],17,0,False);n=11;a,b=(56,20),(228,106);u=((b[0]-a[0])/n,(b[1]-a[1])/n);top=[a,b];low=[]
    for i in range(n,-1,-1):
        q=(a[0]+u[0]*i,a[1]+u[1]*i);low.append((q[0]-2,q[1]+38))
        if i:low.append((q[0]-u[0]*.5-6,q[1]-u[1]*.5+53))
    p.poly(top+low);p.poly([(232,86),(250,95),(250,150),(232,141)]);p.line([(236,150),(236,150)],1)
def wayfinding(p):
    """A lantern tower and how far it is seen from."""
    p.poly([(104,240),(152,240),(145,128),(111,128)]);p.poly([(98,116),(158,116),(150,130),(106,130)]);p.poly([(112,74),(144,74),(144,112),(112,112)]);p.poly([(121,82),(135,82),(135,112),(121,112)],0)
    dome=bezier((104,72),(102,44),(124,44),(128,16));p.poly(dome+[(2*128-a,b) for a,b in reversed(dome)]);p.line([(107,168),(149,168)],5,0,False);p.line([(105,204),(151,204)],5,0,False)
    for k in(-1,1):
        for a,r0,r1,w in((-27,44,104,7.5),(0,44,116,9),(27,44,104,7.5)):
            c,s=math.cos(math.radians(a))*k,math.sin(math.radians(a));q=lambda r,t:(128+c*r-s*t,93+s*r+c*t);p.poly([q(r0,-w*.45),q(r1,-w),q(r1+4,0),q(r1,w),q(r0,w*.45)])
def trials(p):
    """A Worker with a wound head cloth, swinging his sling over his head."""
    p.poly(bezier((44,240),(48,204),(66,190),(100,182))+[(136,182)]+bezier((136,182),(170,190),(188,204),(192,240)));p.poly([(100,186),(118,212),(136,186)],0);p.poly([(105,160),(131,160),(131,186),(118,200),(105,186)])
    p.disc(118,146,25,ry=29);p.disc(118,124,38,0,ry=25);p.disc(118,120,37,ry=24);p.line(bezier((84,126),(104,108),(130,104),(150,112)),5,0);p.line(bezier((92,136),(112,122),(136,118),(154,124)),5,0)
    p.line([(172,204),(214,176),(204,112)],25);p.disc(204,104,15)
    ring=[(118+104*math.cos(math.radians(a)),62+36*math.sin(math.radians(a))) for a in range(28,232,4)]
    for i,(a,b) in enumerate(zip(ring,ring[1:])):p.line([a,b],3.+6.5*i/len(ring))
    p.line([(204,104),ring[0]],3.5);x,y=ring[-1];s=[(x+6+u*.92,y-2+v*.92) for u,v in((-26,2),(-17,-20),(4,-28),(23,-16),(28,6),(14,25),(-10,24))];p.poly([((q[0]-x-6)*1.35+x+6,(q[1]-y+2)*1.35+y-2) for q in s],0);p.poly(s)
SIGNS=dict(Runai_ScoutingBalloons=scouting,SendBalloon=send,Runai_Sandcutting=sandcutting,Runai_Wayfinding=wayfinding,Runai_DesertTrials=trials)
if __name__=="__main__":
    out=sys.argv[1];os.makedirs(out,exist_ok=True)
    for n,f in SIGNS.items():p=Pen();f(p);p.save(os.path.join(out,n+".png"))
    print(len(SIGNS),"signs")
