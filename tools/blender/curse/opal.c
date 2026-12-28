// opal.c : what the painter asks of every texel of a creature: how near a ridge of its own crystal is, and the noises its paint is mixed from.
#include <math.h>
#include <stdint.h>
#include <stdlib.h>
static inline uint32_t hs(uint32_t x){ x^=x>>16; x*=0x7feb352d; x^=x>>15; x*=0x846ca68b; x^=x>>16; return x; }
static inline uint32_t h3(int x,int y,int z,uint32_t s){ return hs(x*73856093u^hs(y*19349663u^hs(z*83492791u^s))); }
static inline float u01(uint32_t h){ return (h&0xffffff)/16777216.f; }
static inline float sm(float t){ return t*t*t*(t*(t*6-15)+10); }

// soft noise 0..1, some octaves of it
static float one(float x,float y,float z,uint32_t s){ int i=(int)floorf(x),j=(int)floorf(y),k=(int)floorf(z); float u=sm(x-i),v=sm(y-j),w=sm(z-k),o=0; for(int a=0;a<2;a++)for(int b=0;b<2;b++)for(int c=0;c<2;c++) o+=(a?u:1-u)*(b?v:1-v)*(c?w:1-w)*u01(h3(i+a,j+b,k+c,s)); return o; }
void noise(int n,const float*P,int oct,uint32_t seed,float*o){
  #pragma omp parallel for schedule(static)
  for(int i=0;i<n;i++){ float x=P[3*i],y=P[3*i+1],z=P[3*i+2],a=.5f,s=0,w=0; for(int k=0;k<oct;k++){ s+=a*one(x,y,z,seed+k*101); w+=a; a*=.5f; x=x*2.03f+7.1f; y=y*2.03f+3.7f; z=z*2.03f+5.3f; } o[i]=s/w; } }

// space broken into flat-sided cells: a number for each cell, and how far the wall to the next one is
void cells(int n,const float*P,uint32_t seed,float*id,float*id2,float*wall){
  #pragma omp parallel for schedule(static)
  for(int q=0;q<n;q++){ float x=P[3*q],y=P[3*q+1],z=P[3*q+2]; int i=(int)floorf(x),j=(int)floorf(y),k=(int)floorf(z); float b1=1e9f,b2=1e9f,p1[3]={0,0,0},p2[3]={0,0,0}; uint32_t w=0;
    for(int a=-1;a<2;a++)for(int b=-1;b<2;b++)for(int c=-1;c<2;c++){ uint32_t h=h3(i+a,j+b,k+c,seed); float X=i+a+.03f+.94f*u01(h),Y=j+b+.03f+.94f*u01(hs(h+1)),Z=k+c+.03f+.94f*u01(hs(h+2)),d=(X-x)*(X-x)+(Y-y)*(Y-y)+(Z-z)*(Z-z);
      if(d<b1){ b2=b1; p2[0]=p1[0]; p2[1]=p1[1]; p2[2]=p1[2]; b1=d; p1[0]=X; p1[1]=Y; p1[2]=Z; w=h; } else if(d<b2){ b2=d; p2[0]=X; p2[1]=Y; p2[2]=Z; } }
    float dx=p2[0]-p1[0],dy=p2[1]-p1[1],dz=p2[2]-p1[2],l=sqrtf(dx*dx+dy*dy+dz*dz)+1e-6f; id[q]=u01(hs(w+11)); id2[q]=u01(hs(w+23)); wall[q]=(b2-b1)/(2*l); } }

// E: a(3) b(3) light(1) number(1) of every ridge; off: where those of each piece begin. thin and wide: how wide the two lines are (metres, for each piece).
// How bright a ridge is changes along it.
void ridge(int np,const float*P,const int*piece,const int*off,const float*E,const float*thin,const float*wide,float*a,float*b,float*nearest){
  #pragma omp parallel for schedule(dynamic,4096)
  for(int i=0;i<np;i++){ int c=piece[i]; float A=0,B=0,m=9,tw=thin[c],ww=wide[c],x=P[3*i],y=P[3*i+1],z=P[3*i+2];
    for(int e=off[c];e<off[c+1];e++){ const float*q=E+8*e; float bx=q[3]-q[0],by=q[4]-q[1],bz=q[5]-q[2],sx=x-q[0],sy=y-q[1],sz=z-q[2],l=bx*bx+by*by+bz*bz,k=l>0?(sx*bx+sy*by+sz*bz)/l:0; k=k<0?0:k>1?1:k; float dx=sx-bx*k,dy=sy-by*k,dz=sz-bz*k,d=sqrtf(dx*dx+dy*dy+dz*dz); if(d<m) m=d; if(d>ww||q[6]<=0) continue;
      float len=sqrtf(l),v=.42f+.58f*sm(one(k*len*9.f+q[7]*17.f,q[7]*3.1f,.5f,77u)); float s=q[6]*v,t=d<tw*.45f?1:d>tw?0:1-(d-tw*.45f)/(tw*.55f),w=1-d/ww; if(s*t>A) A=s*t; if(s*w*w>B) B=s*w*w; }
    a[i]=A; b[i]=B; nearest[i]=m; } }

// distance to a line of points, and where along it (0..1)
void along(int np,const float*P,int m,const float*L,float*d,float*t){ float*c=malloc(4*m); c[0]=0; for(int k=1;k<m;k++){ float x=L[3*k]-L[3*k-3],y=L[3*k+1]-L[3*k-2],z=L[3*k+2]-L[3*k-1]; c[k]=c[k-1]+sqrtf(x*x+y*y+z*z); }
  #pragma omp parallel for schedule(static)
  for(int i=0;i<np;i++){ float best=1e9f,bt=0; for(int k=0;k<m-1;k++){ const float*q=L+3*k; float bx=q[3]-q[0],by=q[4]-q[1],bz=q[5]-q[2],sx=P[3*i]-q[0],sy=P[3*i+1]-q[1],sz=P[3*i+2]-q[2],l=bx*bx+by*by+bz*bz,s=l>0?(sx*bx+sy*by+sz*bz)/l:0; s=s<0?0:s>1?1:s; float dx=sx-bx*s,dy=sy-by*s,dz=sz-bz*s,e=dx*dx+dy*dy+dz*dz; if(e<best){ best=e; bt=(c[k]+s*(c[k+1]-c[k]))/c[m-1]; } } d[i]=sqrtf(best); t[i]=bt; } free(c); }
