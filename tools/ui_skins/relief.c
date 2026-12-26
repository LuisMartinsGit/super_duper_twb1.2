/* Light on fine relief: a height map, a stuff a pixel, one soft key light and a dark room round it. */
#include <math.h>
#include <stdlib.h>
#include <stdint.h>
typedef struct { float f0[3], alb[3], pat[3]; float metal, rough, grain, scratch, patk, wear, emit, spec; } Mat;
static inline float mx(float a,float b){return a>b?a:b;} static inline float mn(float a,float b){return a<b?a:b;} static inline float sat(float x){return x<0?0:x>1?1:x;}
static inline float sst(float a,float b,float x){x=sat((x-a)/(b-a));return x*x*(3-2*x);}
static inline float h2(int x,int y){uint32_t n=(uint32_t)x*374761393u+(uint32_t)y*668265263u;n=(n^(n>>13))*1274126177u;return ((n^(n>>16))&0xffffff)/16777215.f;}
static inline float vn(float x,float y){int i=(int)floorf(x),j=(int)floorf(y);float u=x-i,v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v);float a=h2(i,j),b=h2(i+1,j),c=h2(i,j+1),d=h2(i+1,j+1);return a+(b-a)*u+(c-a)*v+(a-b-c+d)*u*v;}
static inline float fbm(float x,float y){return .5f*vn(x,y)+.25f*vn(x*2.1f+7,y*2.1f+3)+.125f*vn(x*4.3f+1,y*4.3f+9)+.0625f*vn(x*8.7f+5,y*8.7f+2);}
static inline void nrm(float*v){float l=1/sqrtf(v[0]*v[0]+v[1]*v[1]+v[2]*v[2]+1e-12f);v[0]*=l;v[1]*=l;v[2]*=l;}
/* the room: x right, y up, z to the viewer */
static void room(const float*d,float r,const float*K,float*o){
  float up=d[1]; float sky=sst(-.25f-.4f*r,.95f+.2f*r,up); float g=sst(.1f,-.9f,up);
  float c=d[0]*K[0]+d[1]*K[1]+d[2]*K[2]; float w=.10f+.62f*r; float key=sst(.86f-w,.985f-w*.25f,c)*(3.4f/(1+5.5f*r));
  float side=sst(.55f-.4f*r,.95f,-d[0]*.78f+d[1]*.16f+d[2]*.60f)*.42f/(1+2*r); float band=1-.62f*(1-r)*expf(-(up-.05f)*(up-.05f)/(.02f+.10f*r));
  o[0]=(.035f+.36f*sky*.86f)*band+key*1.00f+side*.62f+g*.10f; o[1]=(.038f+.36f*sky*.95f)*band+key*.945f+side*.76f+g*.075f; o[2]=(.046f+.36f*sky*1.12f)*band+key*.84f+side*1.0f+g*.055f; }
void relief(int W,int H,const float*h,const uint8_t*m,const float*tint,const float*ao,const float*cav,const float*edge,const Mat*M,float px,const float*key,float*out){
  float K[3]={key[0],key[1],key[2]};nrm(K);
  #pragma omp parallel for schedule(dynamic,8)
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){ int i=y*W+x; float*o=out+3*i; if(!m[i]){o[0]=o[1]=o[2]=0;continue;} const Mat*q=M+m[i];
    int x0=x?x-1:x,x1=x<W-1?x+1:x,y0=y?y-1:y,y1=y<H-1?y+1:y; float dx=(h[y*W+x1]-h[y*W+x0])*.5f,dy=(h[y1*W+x]-h[y0*W+x])*.5f; float ux=x/px,uy=y/px;
    float n[3]={-dx*px,dy*px,1}; float g1=fbm(ux*.9f,uy*.9f)-.47f,g2=vn(ux*3.1f,uy*3.1f)-.5f,g3=vn(ux*3.1f+31,uy*3.1f+17)-.5f; n[0]+=g2*q->grain;n[1]+=g3*q->grain;
    if(q->scratch>0){ float a=vn(ux*.05f+uy*.9f,uy*.02f)*6.28f; float s=vn((ux*.12f+uy*2.7f),(uy*.12f-ux*.05f)*1.0f); s=sst(.80f,.97f,s); float s2=sst(.84f,.98f,vn(ux*2.9f+uy*.35f,uy*.10f+ux*.02f)); n[0]+=(s2-.5f*s2)*q->scratch;n[1]+=s*q->scratch; (void)a; }
    nrm(n); float c=cav[i],e=edge[i]*q->wear; float rough=sat(q->rough*(1+.55f*g1*2)+.30f*c-.16f*e); rough=mx(.05f,rough);
    float f0[3],al[3]; float pk=sat(q->patk*(c*1.25f+.42f*sst(.05f,.35f,g1))); for(int k=0;k<3;k++){ float t=tint?tint[3*i+k]:1; f0[k]=(q->f0[k]*(1-pk)+q->pat[k]*pk)*t; al[k]=(q->alb[k]*(1-pk)+q->pat[k]*pk)*t; f0[k]=mn(1,f0[k]*(1+.75f*e)); al[k]*=1+.6f*e; }
    float r[3]={2*n[2]*n[0],2*n[2]*n[1],2*n[2]*n[2]-1}; float E[3]; room(r,rough,K,E);
    float sh=1; { float lx=K[0]/K[2]/px*0,s0=h[i]; (void)lx; float sx=K[0],sy=-K[1],sl=K[2]/sqrtf(K[0]*K[0]+K[1]*K[1]); float l=1/sqrtf(sx*sx+sy*sy);sx*=l;sy*=l; float occ=0; for(int t=1;t<=22;t++){ float d=(t+.4f*h2(x,y))*px*.42f; int xx=(int)(x+sx*d),yy=(int)(y+sy*d); if(xx<0||yy<0||xx>=W||yy>=H)break; float dh=h[yy*W+xx]-s0-d/px*sl*.8f; if(dh>0)occ=mx(occ,sat(dh*1.6f)*(1-t/26.f)); } sh=1-.78f*occ; }
    float nl=mx(0,n[0]*K[0]+n[1]*K[1]+n[2]*K[2]); float a=ao[i]; float amb=.34f*(.62f+.38f*n[1]); float fr=powf(1-mx(0,n[2]),5)*(1-rough)*.5f;
    for(int k=0;k<3;k++){ float dif=al[k]*(amb*(k==0?.92f:k==1?1.f:1.16f)*a+nl*sh*(k==0?1.32f:k==1?1.24f:1.10f)); float sp=(f0[k]+(1-f0[k])*fr)*E[k]*(.30f+.70f*sh)*(.25f+.75f*a)*q->spec; o[k]=dif*(1-q->metal)+sp+q->emit*al[k]; } }
}
void strands(int W,int H,const float*u,const float*v,const float*mask,int n,float per,float amp,float w,float rise,float bh,float*out){
  /* a plait: n strands that weave along u and swing across v; the higher one wins at a crossing */
  #pragma omp parallel for
  for(long i=0;i<(long)W*H;i++){ out[i]=-1; if(mask[i]<=0)continue; float b=-1; for(int k=0;k<n;k++){ float ph=6.2831853f*(u[i]/per+(float)k/n); float c=amp*sinf(ph),s=amp*cosf(ph)*6.2831853f/per; float d=fabsf(v[i]-c)/sqrtf(1+s*s); if(d<w){ float t=d/w; float z=bh*sqrtf(1-t*t*.92f)+rise*(1+sinf(2*ph+1.5708f))*.5f; if(z>b)b=z; } } out[i]=b; }
}
