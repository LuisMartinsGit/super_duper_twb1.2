/* Rays against a building's triangles: shade in the corners, what can be seen at all and from which side, shade on the ground. */
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
typedef struct { float lo[3],hi[3]; int l,n; } Nd;
static Nd*ND=0; static int NN=0,*IX=0; static float*TR=0; static int NT=0;
static inline float mn(float a,float b){return a<b?a:b;} static inline float mx(float a,float b){return a>b?a:b;} static inline float dot(const float*a,const float*b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
static inline float rf(uint32_t*s){ *s^=*s<<13;*s^=*s>>17;*s^=*s<<5; return (*s>>8)*(1.f/16777216.f); }
/* right child index is found by walking: store it */
static int*RC=0;
static int build2(int a,int b,const float*C,const float*T); 
void build(int n,const float*T){ free(ND);free(IX);free(TR);free(RC); NT=n; TR=malloc(36L*n+36);memcpy(TR,T,36L*n); IX=malloc(4L*n+4);ND=malloc(sizeof(Nd)*(2L*n+4));RC=malloc(4L*(2L*n+4));NN=0; float*C=malloc(12L*n+12);for(int i=0;i<n;i++){IX[i]=i;for(int q=0;q<3;q++)C[3*i+q]=(T[9*i+q]+T[9*i+3+q]+T[9*i+6+q])/3;} if(n)build2(0,n,C,T); free(C); }
static int build2(int a,int b,const float*C,const float*T){ /* same as split, keeping the right child */
  int me=NN++; Nd*n=ND+me; for(int q=0;q<3;q++){n->lo[q]=1e9f;n->hi[q]=-1e9f;} float cl[3]={1e9f,1e9f,1e9f},ch[3]={-1e9f,-1e9f,-1e9f};
  for(int i=a;i<b;i++){const float*t=T+9*IX[i],*c=C+3*IX[i];for(int k=0;k<3;k++)for(int q=0;q<3;q++){n->lo[q]=mn(n->lo[q],t[3*k+q]);n->hi[q]=mx(n->hi[q],t[3*k+q]);}for(int q=0;q<3;q++){cl[q]=mn(cl[q],c[q]);ch[q]=mx(ch[q],c[q]);}}
  if(b-a<=4){n->l=a;n->n=b-a;RC[me]=-1;return me;} int ax=0;for(int q=1;q<3;q++)if(ch[q]-cl[q]>ch[ax]-cl[ax])ax=q; int m=(a+b)/2; float w=ch[ax]-cl[ax];
  if(w>1e-6f){ enum{B=16}; int ct[B]={0}; float bl[B][3],bh[B][3]; for(int k=0;k<B;k++)for(int q=0;q<3;q++){bl[k][q]=1e9f;bh[k][q]=-1e9f;} for(int i=a;i<b;i++){int k=(int)((C[3*IX[i]+ax]-cl[ax])/w*B);if(k>=B)k=B-1;ct[k]++;const float*t=T+9*IX[i];for(int v=0;v<3;v++)for(int q=0;q<3;q++){bl[k][q]=mn(bl[k][q],t[3*v+q]);bh[k][q]=mx(bh[k][q],t[3*v+q]);}}
    float best=1e30f;int bk=-1; for(int s=1;s<B;s++){ float l1[3]={1e9f,1e9f,1e9f},h1[3]={-1e9f,-1e9f,-1e9f},l2[3]={1e9f,1e9f,1e9f},h2[3]={-1e9f,-1e9f,-1e9f};int c1=0,c2=0; for(int k=0;k<B;k++){if(!ct[k])continue;float*L=k<s?l1:l2,*H=k<s?h1:h2;if(k<s)c1+=ct[k];else c2+=ct[k];for(int q=0;q<3;q++){L[q]=mn(L[q],bl[k][q]);H[q]=mx(H[q],bh[k][q]);}} if(!c1||!c2)continue; float d1[3],d2[3];for(int q=0;q<3;q++){d1[q]=h1[q]-l1[q];d2[q]=h2[q]-l2[q];} float co=c1*(d1[0]*d1[1]+d1[1]*d1[2]+d1[2]*d1[0])+c2*(d2[0]*d2[1]+d2[1]*d2[2]+d2[2]*d2[0]); if(co<best){best=co;bk=s;} }
    if(bk>0){ int i=a,j=b-1; while(i<=j){int k=(int)((C[3*IX[i]+ax]-cl[ax])/w*B);if(k>=B)k=B-1;if(k<bk)i++;else{int t=IX[i];IX[i]=IX[j];IX[j]=t;j--;}} if(i>a&&i<b)m=i; } }
  n->n=0; int l=build2(a,m,C,T); int r=build2(m,b,C,T); ND[me].l=l; RC[me]=r; return me; }
static float trace(const float*o,const float*d,float R,int any,int*hit){ float inv[3];for(int q=0;q<3;q++)inv[q]=1.f/(fabsf(d[q])<1e-9f?(d[q]<0?-1e-9f:1e-9f):d[q]); float best=R;*hit=-1; if(!NT)return best; int st[64],sp=0;st[sp++]=0;
  while(sp){ int k=st[--sp];const Nd*n=ND+k; float t0=0,t1=best;for(int q=0;q<3;q++){float a=(n->lo[q]-o[q])*inv[q],b=(n->hi[q]-o[q])*inv[q];if(a>b){float c=a;a=b;b=c;}t0=mx(t0,a);t1=mn(t1,b);} if(t0>t1)continue;
    if(n->n){for(int i=n->l;i<n->l+n->n;i++){const float*t=TR+9*IX[i];float e1[3],e2[3],s[3];for(int q=0;q<3;q++){e1[q]=t[3+q]-t[q];e2[q]=t[6+q]-t[q];s[q]=o[q]-t[q];}float p[3]={d[1]*e2[2]-d[2]*e2[1],d[2]*e2[0]-d[0]*e2[2],d[0]*e2[1]-d[1]*e2[0]};float de=dot(e1,p);if(fabsf(de)<1e-12f)continue;float id=1/de,u=dot(s,p)*id;if(u<0||u>1)continue;float qv[3]={s[1]*e1[2]-s[2]*e1[1],s[2]*e1[0]-s[0]*e1[2],s[0]*e1[1]-s[1]*e1[0]};float v=dot(d,qv)*id;if(v<0||u+v>1)continue;float T=dot(e2,qv)*id;if(T>1e-5f&&T<best){best=T;*hit=IX[i];if(any)return best;}}}
    else {st[sp++]=RC[k];st[sp++]=n->l;} } return best; }
/* how open each point is: 1 = nothing within R */
void ao(int m,const float*P,const float*N,int ns,float R,float*out){
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<m;i++){ uint32_t s=(uint32_t)i*2654435761u+977u; if(!s)s=1; const float*n=N+3*i; float t1[3],t2[3]; if(fabsf(n[2])<.9f){t1[0]=-n[1];t1[1]=n[0];t1[2]=0;}else{t1[0]=0;t1[1]=-n[2];t1[2]=n[1];} float l=1/sqrtf(dot(t1,t1)+1e-20f);for(int q=0;q<3;q++)t1[q]*=l; t2[0]=n[1]*t1[2]-n[2]*t1[1];t2[1]=n[2]*t1[0]-n[0]*t1[2];t2[2]=n[0]*t1[1]-n[1]*t1[0];
    float o[3];for(int q=0;q<3;q++)o[q]=P[3*i+q]+n[q]*.006f; float oc=0,r0=rf(&s); for(int j=0;j<ns;j++){ float u=(j+rf(&s))/ns,ph=6.2831853f*(j*.61803399f+r0),r=sqrtf(u),z=sqrtf(1-u),d[3];for(int q=0;q<3;q++)d[q]=t1[q]*r*cosf(ph)+t2[q]*r*sinf(ph)+n[q]*z; int h; float t=trace(o,d,R,0,&h); if(t<R)oc+=1-t/R; } out[i]=1-oc/ns; } }
/* bit 1: its front can be seen from somewhere above the horizon, bit 2: its back */
void seen(int n,const float*T,int np,int ns,float lowest,unsigned char*out){
  #pragma omp parallel for schedule(dynamic,64)
  for(int i=0;i<n;i++){ uint32_t s=(uint32_t)i*2654435761u+31u; if(!s)s=1; const float*x=T+9*i; float a[3],b[3],m[3];for(int q=0;q<3;q++){a[q]=x[3+q]-x[q];b[q]=x[6+q]-x[q];} m[0]=a[1]*b[2]-a[2]*b[1];m[1]=a[2]*b[0]-a[0]*b[2];m[2]=a[0]*b[1]-a[1]*b[0]; float l=1/sqrtf(dot(m,m)+1e-30f); int r=0;
    for(int side=0;side<2;side++){ float n0[3];for(int q=0;q<3;q++)n0[q]=m[q]*l*(side?-1:1); int got=0; for(int k=0;k<np*ns&&!got;k++){ float u=rf(&s),v=rf(&s);if(u+v>1){u=1-u;v=1-v;} u=.02f+u*.94f;v=.02f+v*.94f;if(u+v>.985f){float f=.985f/(u+v);u*=f;v*=f;} float o[3];for(int q=0;q<3;q++)o[q]=x[q]+a[q]*u+b[q]*v+n0[q]*.004f; float z=lowest+(1-lowest)*rf(&s),ph=6.2831853f*rf(&s),w=sqrtf(mx(0,1-z*z)),d[3]={w*cosf(ph),w*sinf(ph),z}; if(dot(d,n0)<=.02f)continue; int h; if(trace(o,d,1e4f,1,&h)>9e3f)got=1; } if(got)r|=side?2:1; } out[i]=r; } }
/* contact shade on the ground, G x G over 32 m */
void groundao(int G,int ns,float R,float*out){
  #pragma omp parallel for schedule(dynamic,2)
  for(int y=0;y<G;y++)for(int x=0;x<G;x++){ uint32_t s=(uint32_t)(y*G+x)*2654435761u+977u; if(!s)s=1; float o[3]={(x+.5f)*32/G-16,(y+.5f)*32/G-16,.01f},oc=0,r0=rf(&s); for(int j=0;j<ns;j++){ float u=(j+rf(&s))/ns,ph=6.2831853f*(j*.61803399f+r0),r=sqrtf(u); float d[3]={r*cosf(ph),r*sinf(ph),sqrtf(1-u)}; int h; float t=trace(o,d,R,0,&h); if(t<R)oc+=1-t/R; } out[y*G+x]=1-oc/ns; } }
/* first thing hit along many rays: distance and triangle */
void rays(int m,const float*O,const float*D_,float R,float*t,int*h){
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<m;i++)t[i]=trace(O+3*i,D_+3*i,R,0,h+i); }
