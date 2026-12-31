// brush.c: what numpy is too slow for. Built by itself the first time, see brush.py.
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#ifdef _WIN32
#define API __declspec(dllexport)
#else
#define API
#endif
static inline float mn(float a, float b){return a<b?a:b;}
static inline float mx(float a, float b){return a>b?a:b;}
static inline float sst(float a, float b, float x){float t=(x-a)/(b-a); t=mn(mx(t,0),1); return t*t*(3-2*t);}
static uint32_t R; static inline float rnd(void){R^=R<<13;R^=R>>17;R^=R<<5;return (R&0xffffff)/16777216.0f;}

// triangles in pixel space -> position, normal, id. Slightly fat so chart borders are covered.
API void raster(int n, const float*uv, const float*pos, const float*nor, const int*id, int S, float*op, float*on, int*oi){
  for(int t=0;t<n;t++){
    const float*u=uv+6*t; float d=(u[2]-u[0])*(u[5]-u[1])-(u[4]-u[0])*(u[3]-u[1]); if(fabsf(d)<1e-7f) continue;
    int x0=(int)floorf(mn(u[0],mn(u[2],u[4]))-1), x1=(int)ceilf(mx(u[0],mx(u[2],u[4]))+1), y0=(int)floorf(mn(u[1],mn(u[3],u[5]))-1), y1=(int)ceilf(mx(u[1],mx(u[3],u[5]))+1);
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>S)x1=S; if(y1>S)y1=S;
    float h0=fabsf(d)/ (hypotf(u[4]-u[2],u[5]-u[3])+1e-9f), h1=fabsf(d)/(hypotf(u[4]-u[0],u[5]-u[1])+1e-9f), h2=fabsf(d)/(hypotf(u[2]-u[0],u[3]-u[1])+1e-9f);
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
      float px=x+.5f,py=y+.5f; float b=((px-u[0])*(u[5]-u[1])-(u[4]-u[0])*(py-u[1]))/d, c=((u[2]-u[0])*(py-u[1])-(px-u[0])*(u[3]-u[1]))/d, a=1-b-c;
      float slack=mn(a*h0,mn(b*h1,c*h2)); if(slack<-.75f) continue; int i=y*S+x; if(slack<0 && oi[i]>=0) continue;
      oi[i]=id[t]; for(int k=0;k<3;k++){op[3*i+k]=a*pos[9*t+k]+b*pos[9*t+3+k]+c*pos[9*t+6+k]; on[3*i+k]=a*nor[9*t+k]+b*nor[9*t+3+k]+c*nor[9*t+6+k];}
    }}
}
// painted edge lines: value = strongest line, width wobbles along the edge
API void edges(int n, const float*s, const int*id, const float*w, const float*k, int S, const int*oi, float*out, uint32_t seed){
  R=seed|1;
  for(int e=0;e<n;e++){ const float*q=s+4*e; float dx=q[2]-q[0],dy=q[3]-q[1],L=hypotf(dx,dy); if(L<1.5f)continue; float W=w[e];
    float ph[4],fr[4]; for(int j=0;j<4;j++){ph[j]=rnd()*6.283f;fr[j]=(.02f+.09f*rnd());}
    int x0=(int)mx(0,floorf(mn(q[0],q[2])-W*2)),x1=(int)mn(S,ceilf(mx(q[0],q[2])+W*2)),y0=(int)mx(0,floorf(mn(q[1],q[3])-W*2)),y1=(int)mn(S,ceilf(mx(q[1],q[3])+W*2));
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){int i=y*S+x; if(oi[i]!=id[e])continue;
      float t=((x+.5f-q[0])*dx+(y+.5f-q[1])*dy)/(L*L); float tc=mn(mx(t,0),1); float ds=hypotf(x+.5f-q[0]-tc*dx,y+.5f-q[1]-tc*dy); float a=tc*L;
      float nz=0; for(int j=0;j<4;j++)nz+=sinf(a*fr[j]+ph[j])*.25f; float ww=W*(.85f+.75f*nz); float m=(1-sst(ww*.45f,ww*1.15f+.4f,ds))*(.72f+.42f*nz)*k[e];
      if(m>out[i])out[i]=m; }
  }}
// brush strokes with bristles, clipped to their chart. val<-9 means "sample src at the centre plus jitter"
API void strokes(int n, const float*p /*x y ang len wid jit alpha*/, const int*id, int S, const int*oi, const float*src, float*dst, uint32_t seed){
  R=seed|1;
  for(int e=0;e<n;e++){ const float*q=p+7*e; int cx=(int)q[0],cy=(int)q[1]; if(cx<0||cy<0||cx>=S||cy>=S)continue; if(oi[cy*S+cx]!=id[e])continue;
    float v=src[cy*S+cx]+q[5]; float ca=cosf(q[2]),sa=sinf(q[2]),HL=q[3]*.5f,HW=q[4]*.5f,ext=HL+HW; float br[16]; for(int j=0;j<16;j++)br[j]=.55f+.45f*rnd(); float curve=(rnd()-.5f)*.5f*HW/HL, tail=.35f+.5f*rnd();
    int x0=(int)mx(0,q[0]-ext),x1=(int)mn(S,q[0]+ext+1),y0=(int)mx(0,q[1]-ext),y1=(int)mn(S,q[1]+ext+1);
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){int i=y*S+x; if(oi[i]!=id[e])continue; float dx=x+.5f-q[0],dy=y+.5f-q[1]; float a=(dx*ca+dy*sa)/HL,b=(-dx*sa+dy*ca)/HW; b+=curve*a*a*HL/HW; if(a<-1||a>1||b<-1||b>1)continue;
      float bb=(b+1)*7.5f; int j=(int)bb; if(j>14)j=14; float f=bb-j; float bri=br[j]*(1-f)+br[j+1]*f; float end=1-sst(1-tail*bri,1,a), st=sst(-1,-.86f,a), sd=1-sst(.72f,1,fabsf(b));
      float m=end*st*sd*(.55f+.45f*bri)*q[6]; dst[i]+= (v-dst[i])*m; }
  }}
// grow painted texels outward so mip-mapping never picks up empty background
API void grow(int S, int C, float*im, int*oi, int it){
  int*nx=malloc(sizeof(int)*S*S); static const int DX[8]={1,-1,0,0,1,1,-1,-1},DY[8]={0,0,1,-1,1,-1,1,-1};
  for(int k=0;k<it;k++){ memcpy(nx,oi,sizeof(int)*S*S);
    for(int y=0;y<S;y++)for(int x=0;x<S;x++){int i=y*S+x; if(oi[i]>=0)continue; float ac[4]={0,0,0,0}; int c=0,last=-1; for(int d=0;d<8;d++){int X=x+DX[d],Y=y+DY[d]; if(X<0||Y<0||X>=S||Y>=S)continue; int j=Y*S+X; if(oi[j]<0)continue; for(int q=0;q<C;q++)ac[q]+=im[C*j+q]; c++; last=oi[j];}
      if(c){for(int q=0;q<C;q++)im[C*i+q]=ac[q]/c; nx[i]=last;}}
    memcpy(oi,nx,sizeof(int)*S*S);} free(nx);}
