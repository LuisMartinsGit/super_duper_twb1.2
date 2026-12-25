// more.c : light is traced for every fourth texel only; the rest take it from their neighbours on the same face.
#include <math.h>
#include <stdlib.h>
// grid: texel number at every place of the picture or -1. have: 1 where v was traced. need: set to 1 where no neighbour could be found
void spread(int W,int H,const int*grid,const int*comp,const float*N,const unsigned char*have,const float*a,const float*b,float*oa,float*ob,unsigned char*need,int R,float sig){
  float k[16][16]; for(int y=0;y<=R;y++)for(int x=0;x<=R;x++) k[y][x]=expf(-(x*x+y*y)/(2*sig*sig));
  #pragma omp parallel for schedule(dynamic,16)
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){ int i=grid[y*W+x]; if(i<0) continue; float s=0,u=0,v=0; const float*n=N+3*i;
    for(int dy=-R;dy<=R;dy++){ int Y=y+dy; if(Y<0||Y>=H) continue; for(int dx=-R;dx<=R;dx++){ int X=x+dx; if(X<0||X>=W) continue; int j=grid[Y*W+X]; if(j<0||!have[j]||comp[j]!=comp[i]) continue; const float*m=N+3*j; float d=n[0]*m[0]+n[1]*m[1]+n[2]*m[2]; if(d<.6f) continue; float w=k[abs(dy)][abs(dx)]*(d-.5f); s+=w; u+=w*a[j]; v+=w*b[j]; } }
    if(s>0){ oa[i]=u/s; ob[i]=v/s; need[i]=0; } else need[i]=1; } }
