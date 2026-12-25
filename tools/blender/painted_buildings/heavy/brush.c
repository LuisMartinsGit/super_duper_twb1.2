/* A painter that works with a bristle brush on a picture that repeats at its edges. Strokes follow a field of directions, take their colour from a guide picture and leave the marks of single bristles. */
#include <math.h>
#include <stdlib.h>
#include <stdint.h>
static inline float rf(uint32_t*s){ *s^=*s<<13;*s^=*s>>17;*s^=*s<<5; return (*s>>8)*(1.f/16777216.f); }
static inline int wr(int a,int S){ a%=S; return a<0?a+S:a; }
/* img, guide: S*S*3; dir: S*S angle in radians (picture axes, y down). keep: S*S share of a stroke that takes hold (or NULL) */
void strokes(int S,float*img,const float*guide,const float*dir,const float*keep,int n,uint32_t seed,float l0,float l1,float w0,float w1,float alpha,float jv,float jh,float wob,float taper){
  uint32_t s=seed*2654435761u+977;
  for(int k=0;k<n;k++){
    float x=rf(&s)*S,y=rf(&s)*S,L=l0+(l1-l0)*rf(&s),W=w0+(w1-w0)*rf(&s)*rf(&s); int ix=wr((int)x,S),iy=wr((int)y,S); const float*g=guide+3*(iy*S+ix); float v=1+(rf(&s)*2-1)*jv,h=(rf(&s)*2-1)*jh; float c[3]={g[0]*v*(1+h),g[1]*v,g[2]*v*(1-h)};
    int nb=(int)(W/1.6f)+2; if(nb>48)nb=48; float ba[48],bv[48]; float q=rf(&s); for(int b=0;b<nb;b++){ q=.55f*q+.45f*rf(&s); ba[b]=.25f+1.1f*q; bv[b]=1+(rf(&s)*2-1)*.05f; }
    float bend=(rf(&s)*2-1)*wob; int sgn=rf(&s)<.5f?-1:1; float a0=alpha*(.55f+.9f*rf(&s));
    for(float t=0;t<L;t+=1.f){ int jx=wr((int)x,S),jy=wr((int)y,S); float an=dir[jy*S+jx]+bend*t/L,ca=cosf(an)*sgn,sa=sinf(an)*sgn; float u=t/L,e=u<taper?u/taper:u>1-taper?(1-u)/taper:1; e=sqrtf(e<0?0:e); float dry=1-.45f*u; float half=W*.5f*(.55f+.45f*e);
      for(float o=-half;o<=half;o+=1.f){ int b=(int)((o/W+.5f)*(nb-1)); if(b<0)b=0; if(b>=nb)b=nb-1; float ed=1-fabsf(o)/(half+.5f); float a=a0*e*ba[b]*dry*(ed<.3f?ed/.3f:1); if(keep)a*=keep[jy*S+jx]; if(a<=.002f)continue; if(a>1)a=1; int px=wr((int)floorf(x-sa*o),S),py=wr((int)floorf(y+ca*o),S); float*d=img+3*(py*S+px); for(int m=0;m<3;m++)d[m]+=(c[m]*bv[b]-d[m])*a; }
      x+=ca;y+=sa; }
  } }
/* thin cracks and grain lines: dark, with a pale lip on one side. path wanders round the field */
void lines(int S,float*img,const float*dir,int n,uint32_t seed,float l0,float l1,float w,float dark,float pale,float wander,float off){
  uint32_t s=seed*2654435761u+4211;
  for(int k=0;k<n;k++){ float x=rf(&s)*S,y=rf(&s)*S,L=l0+(l1-l0)*rf(&s),turn=(rf(&s)*2-1)*off,dr=0; int sgn=rf(&s)<.5f?-1:1; float a0=.6f+.4f*rf(&s);
    for(float t=0;t<L;t+=.7f){ int jx=wr((int)x,S),jy=wr((int)y,S); dr=.97f*dr+(rf(&s)*2-1)*wander*.12f; float an=dir[jy*S+jx]+turn+dr,ca=cosf(an)*sgn,sa=sinf(an)*sgn,u=t/L,e=u<.15f?u/.15f:u>.8f?(1-u)/.2f:1;
      for(float o=-w-1.5f;o<=w+2.5f;o+=.7f){ int px=wr((int)floorf(x-sa*o),S),py=wr((int)floorf(y+ca*o),S); float*d=img+3*(py*S+px); float ad=e*a0*dark*fmaxf(0,1-fabsf(o)/(w+.5f)),ap=e*a0*pale*fmaxf(0,1-fabsf(o-w-1.2f)/1.4f); for(int m=0;m<3;m++){d[m]*=1-ad*.7f; d[m]*=1+ap*.7f;} }
      x+=ca*.7f;y+=sa*.7f; } } }
