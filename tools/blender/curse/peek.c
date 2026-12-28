// peek.c : a quick look at a model: which triangle stands foremost at every place of a picture. x, y in pixels, z towards the eye.
#include <math.h>
#include <stdlib.h>
void front(int W,int H,int nt,const float*p,int*tri,float*bc,float*dep){
  for(int i=0;i<W*H;i++){ tri[i]=-1; dep[i]=-1e9f; }
  for(int t=0;t<nt;t++){ const float*q=p+9*t; float ax=q[0],ay=q[1],bx=q[3],by=q[4],cx=q[6],cy=q[7],ar=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay); if(fabsf(ar)<1e-6f) continue;
    int x0=(int)floorf(fminf(ax,fminf(bx,cx))),x1=(int)ceilf(fmaxf(ax,fmaxf(bx,cx))),y0=(int)floorf(fminf(ay,fminf(by,cy))),y1=(int)ceilf(fmaxf(ay,fmaxf(by,cy))); if(x0<0)x0=0; if(y0<0)y0=0; if(x1>W)x1=W; if(y1>H)y1=H;
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){ float px=x+.5f,py=y+.5f,u=((bx-px)*(cy-py)-(cx-px)*(by-py))/ar,v=((cx-px)*(ay-py)-(ax-px)*(cy-py))/ar,w=1-u-v; if(u<0||v<0||w<0) continue; float z=u*q[2]+v*q[5]+w*q[8]; int k=y*W+x; if(z>dep[k]){ dep[k]=z; tri[k]=t; bc[2*k]=u; bc[2*k+1]=v; } } } }
// boxes laid out on a square, tallest first, each as low and as far left as it will go; 0 if they do not fit
int pack(int n,const int*w,const int*h,int W,int H,int*X,int*Y){ int*top=calloc(W,4); for(int r=0;r<n;r++){ int a=w[r],best=1<<30,bx=-1; if(a>W){ free(top); return 0; } for(int x=0;x+a<=W;x++){ int m=0; for(int i=x;i<x+a;i++) if(top[i]>m){ m=top[i]; if(m>=best) break; } if(m<best){ best=m; bx=x; } } if(bx<0||best+h[r]>H){ free(top); return 0; } X[r]=bx; Y[r]=best; for(int i=bx;i<bx+a;i++) top[i]=best+h[r]; } free(top); return 1; }
