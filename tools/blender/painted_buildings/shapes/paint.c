/* Value painter: BVH ray caster that paints lightness on the fly (gradient, brush, worn edges) and lights it the way the game does. */
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
#include <omp.h>
typedef struct {float lo[3],hi[3]; int a,n;} Node;
static Node*ND=0; static int NN,*IX=0,NT; static float*TR=0,*CE=0,*BB=0;
static inline float mn(float a,float b){return a<b?a:b;} static inline float mx(float a,float b){return a>b?a:b;}
static inline float sst(float a,float b,float x){float t=mn(mx((x-a)/(b-a),0),1);return t*t*(3-2*t);}
static inline float dot(const float*a,const float*b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
static void bounds(int s,int e,float*lo,float*hi){for(int k=0;k<3;k++){lo[k]=1e9;hi[k]=-1e9;}for(int i=s;i<e;i++){const float*b=BB+6*IX[i];for(int k=0;k<3;k++){lo[k]=mn(lo[k],b[k]);hi[k]=mx(hi[k],b[3+k]);}}}
static float area(const float*l,const float*h){float x=h[0]-l[0],y=h[1]-l[1],z=h[2]-l[2];return x<0?0:x*y+y*z+z*x;}
static void split(int nd,int s,int e){
  Node*N=ND+nd; bounds(s,e,N->lo,N->hi); int n=e-s; if(n<=3){N->a=s;N->n=n;return;}
  float best=1e30;int ba=-1,bb=0; float cl[3],ch[3]; for(int k=0;k<3;k++){cl[k]=1e9;ch[k]=-1e9;} for(int i=s;i<e;i++)for(int k=0;k<3;k++){float c=CE[3*IX[i]+k];cl[k]=mn(cl[k],c);ch[k]=mx(ch[k],c);}
  enum{B=16}; for(int k=0;k<3;k++){ if(ch[k]-cl[k]<1e-6f)continue; float L[B][3],H[B][3];int C[B]; for(int b=0;b<B;b++){C[b]=0;for(int q=0;q<3;q++){L[b][q]=1e9;H[b][q]=-1e9;}} float sc=B*.9999f/(ch[k]-cl[k]);
    for(int i=s;i<e;i++){int b=(int)((CE[3*IX[i]+k]-cl[k])*sc);const float*x=BB+6*IX[i];C[b]++;for(int q=0;q<3;q++){L[b][q]=mn(L[b][q],x[q]);H[b][q]=mx(H[b][q],x[3+q]);}}
    float ra[B];int rc[B];float l[3]={1e9,1e9,1e9},h[3]={-1e9,-1e9,-1e9};int c=0; for(int b=B-1;b>0;b--){for(int q=0;q<3;q++){l[q]=mn(l[q],L[b][q]);h[q]=mx(h[q],H[b][q]);}c+=C[b];ra[b]=area(l,h);rc[b]=c;}
    for(int q=0;q<3;q++){l[q]=1e9;h[q]=-1e9;}c=0; for(int b=0;b<B-1;b++){for(int q=0;q<3;q++){l[q]=mn(l[q],L[b][q]);h[q]=mx(h[q],H[b][q]);}c+=C[b]; if(!c||!rc[b+1])continue; float f=area(l,h)*c+ra[b+1]*rc[b+1]; if(f<best){best=f;ba=k;bb=b;}}}
  if(ba<0||best>=area(N->lo,N->hi)*n*1.0f){ if(n<=8||ba<0){N->a=s;N->n=n;return;} }
  float sc=B*.9999f/(ch[ba]-cl[ba]); int i=s,j=e-1; while(i<=j){ if((int)((CE[3*IX[i]+ba]-cl[ba])*sc)<=bb)i++; else {int t=IX[i];IX[i]=IX[j];IX[j]=t;j--;} }
  if(i==s||i==e)i=(s+e)/2; int c=NN; NN+=2; ND[nd].a=c; ND[nd].n=0; split(c,s,i); split(c+1,i,e);
}
void build(int n,const float*T){
  free(ND);free(IX);free(TR);free(CE);free(BB); NT=n; IX=malloc(sizeof(int)*n);CE=malloc(12L*n);BB=malloc(24L*n);TR=malloc(36L*n);ND=malloc(sizeof(Node)*(2L*n+2)); NN=1;
  for(int i=0;i<n;i++){IX[i]=i;const float*t=T+9*i;for(int k=0;k<3;k++){BB[6*i+k]=mn(t[k],mn(t[3+k],t[6+k]));BB[6*i+3+k]=mx(t[k],mx(t[3+k],t[6+k]));CE[3*i+k]=(BB[6*i+k]+BB[6*i+3+k])*.5f;}}
  split(0,0,n); for(int i=0;i<n;i++){const float*t=T+9*IX[i];float*q=TR+9*i;for(int k=0;k<3;k++){q[k]=t[k];q[3+k]=t[3+k]-t[k];q[6+k]=t[6+k]-t[k];}}
}
/* closest hit (any=0) or any hit; returns distance, or 1e30 */
static float trace(const float*o,const float*d,float tm,int any,int*ti,float*bu,float*bv){
  float id[3]={1/(fabsf(d[0])<1e-9f?1e-9f:d[0]),1/(fabsf(d[1])<1e-9f?1e-9f:d[1]),1/(fabsf(d[2])<1e-9f?1e-9f:d[2])}; int st[64],sp=0; st[sp++]=0; float best=tm; int hit=0;
  while(sp){ const Node*N=ND+st[--sp]; float a=1e-4f,b=best; for(int k=0;k<3;k++){float x=(N->lo[k]-o[k])*id[k],y=(N->hi[k]-o[k])*id[k];a=mx(a,mn(x,y));b=mn(b,mx(x,y));} if(a>b)continue;
    if(N->n){for(int i=N->a;i<N->a+N->n;i++){const float*q=TR+9*i,*e1=q+3,*e2=q+6; float p[3]={d[1]*e2[2]-d[2]*e2[1],d[2]*e2[0]-d[0]*e2[2],d[0]*e2[1]-d[1]*e2[0]}; float de=dot(e1,p); if(fabsf(de)<1e-12f)continue; float iv=1/de,s[3]={o[0]-q[0],o[1]-q[1],o[2]-q[2]}; float u=dot(s,p)*iv; if(u<0||u>1)continue;
        float r[3]={s[1]*e1[2]-s[2]*e1[1],s[2]*e1[0]-s[0]*e1[2],s[0]*e1[1]-s[1]*e1[0]}; float v=dot(d,r)*iv; if(v<0||u+v>1)continue; float t=dot(e2,r)*iv; if(t>1e-4f&&t<best){best=t;hit=1;if(any)return t;*ti=IX[i];*bu=u;*bv=v;}}}
    else { int c=N->a; const Node*A=ND+c,*Bn=ND+c+1; float da=0,db=0; for(int k=0;k<3;k++){da+=(A->lo[k]+A->hi[k])*d[k];db+=(Bn->lo[k]+Bn->hi[k])*d[k];} if(da<db){st[sp++]=c+1;st[sp++]=c;}else{st[sp++]=c;st[sp++]=c+1;} } }
  return hit?best:1e30f;
}
static inline uint32_t xs(uint32_t*s){uint32_t x=*s;x^=x<<13;x^=x>>17;x^=x<<5;return *s=x;} static inline float rf(uint32_t*s){return (xs(s)&0xffffff)/16777216.f;}
/* occlusion for m points; the ground (z=0) counts too */
void ao(int m,const float*P,const float*N,int ns,float R,float*out){
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<m;i++){ uint32_t s=i*2654435761u+977; const float*n=N+3*i; float o[3]={P[3*i]+n[0]*.012f,P[3*i+1]+n[1]*.012f,P[3*i+2]+n[2]*.012f}; float t1[3]; if(fabsf(n[2])<.9f){t1[0]=-n[1];t1[1]=n[0];t1[2]=0;}else{t1[0]=0;t1[1]=-n[2];t1[2]=n[1];} float l=1/sqrtf(dot(t1,t1)+1e-12f);for(int k=0;k<3;k++)t1[k]*=l; float t2[3]={n[1]*t1[2]-n[2]*t1[1],n[2]*t1[0]-n[0]*t1[2],n[0]*t1[1]-n[1]*t1[0]}; float oc=0, r0=rf(&s);
    for(int j=0;j<ns;j++){ float u=(j+rf(&s))/ns, ph=6.2831853f*(j*.61803399f+r0), r=sqrtf(u), z=sqrtf(1-u); float d[3]; for(int k=0;k<3;k++)d[k]=t1[k]*r*cosf(ph)+t2[k]*r*sinf(ph)+n[k]*z; int ti;float bu,bv; float t=trace(o,d,R,0,&ti,&bu,&bv); if(d[2]<-1e-4f&&o[2]>0){float g=-o[2]/d[2]; if(g<t)t=g;} if(t<R)oc+=1-t/R; }
    out[i]=1-oc/ns; }
}
/* tiling brush strokes: channel 0 = big dabs, 1 = bristles. p = x y ang len wid value alpha */
void strokes(int n,const float*p,int S,float*dst,uint32_t seed){ uint32_t R=seed|1;
  for(int e=0;e<n;e++){const float*q=p+7*e;float v=q[5],ca=cosf(q[2]),sa=sinf(q[2]),HL=q[3]*.5f,HW=q[4]*.5f,ext=HL+HW;float br[16];for(int j=0;j<16;j++)br[j]=.55f+.45f*rf(&R);float curve=(rf(&R)-.5f)*.5f*HW/HL,tail=.35f+.5f*rf(&R);
    int x0=(int)floorf(q[0]-ext),x1=(int)ceilf(q[0]+ext),y0=(int)floorf(q[1]-ext),y1=(int)ceilf(q[1]+ext);
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){float dx=x+.5f-q[0],dy=y+.5f-q[1],a=(dx*ca+dy*sa)/HL,b=(-dx*sa+dy*ca)/HW;b+=curve*a*a*HL/HW;if(a<-1||a>1||b<-1||b>1)continue;float bb=(b+1)*7.5f;int j=(int)bb;if(j>14)j=14;float f=bb-j,bri=br[j]*(1-f)+br[j+1]*f;
      float m=(1-sst(1-tail*bri,1,a))*sst(-1,-.86f,a)*(1-sst(.72f,1,fabsf(b)))*(.55f+.45f*bri)*q[6];float*o=dst+(((y%S+S)%S)*S+((x%S+S)%S));*o+=(v+.16f*(bri-.77f)-*o)*m;}}
}
/* ---- picture ---- */
typedef struct {const float*T,*N,*V,*H,*K,*TI,*EM,*BA,*WE;const int*DF;const float*OF;const float*br;int bs;float btile;
  const float*gt;int gs;float gtile;const float*gm; const float*lamps;int nl; float eh,el; float sun[3],sc[3],shadow,sky[3],equ[3],gnd[3]; int mode;float gV; const int*RI; const float*RP;} Sc;
static inline float bil(const float*t,int S,float u,float v){u=u*S-.5f;v=v*S-.5f;int x=(int)floorf(u),y=(int)floorf(v);float a=u-x,b=v-y;int X=((x%S)+S)%S,Y=((y%S)+S)%S,X1=(X+1)%S,Y1=(Y+1)%S;return (t[Y*S+X]*(1-a)+t[Y*S+X1]*a)*(1-b)+(t[Y1*S+X]*(1-a)+t[Y1*S+X1]*a)*b;}
static float paintV(const Sc*c,int t,const float*w,const float*p,const float*n){
  const float*v=c->V+3*t; float V=w[0]*v[0]+w[1]*v[1]+w[2]*v[2]; float ax=fabsf(n[0]),ay=fabsf(n[1]),az=fabsf(n[2]),u,q; const float*of=c->OF+2*t;
  if(az>ax&&az>ay){u=p[0];q=p[1];}else if(ax>ay){u=p[1];q=p[2];}else{u=p[0];q=p[2];} if(c->DF[t]&1){float s=u;u=q;q=s;} if(c->DF[t]&2){float s=(u+q)*.70710678f;q=(q-u)*.70710678f;u=s;}
  float it=1/c->btile; int S2=c->bs*c->bs; float b0=bil(c->br,c->bs,(u+of[0])*it,(q+of[1])*it)-.5f,b1=bil(c->br+S2,c->bs,(u+of[1])*it*1.0f,(q+of[0])*it)-.5f; float ba=c->BA[t];
  V+=ba*(b0+.45f*b1)*(.30f+V)*1.9f; float hi=0,lo=0,we=c->WE[t]; for(int i=0;i<3;i++){float k=c->K[3*t+i];if(k==0)continue;float d=w[i]*c->H[3*t+i],W=(k>0?we:we*1.5f)*(.95f+2.4f*b1+1.1f*b0);if(W<.004f)W=.004f;float m=1-sst(W*.40f,W,d);if(k>0)hi=mx(hi,m*k);else lo=mx(lo,-m*k);}
  V+=hi*c->eh*(1.02f-V)*(.72f+1.2f*(b1+.25f)); V*=1-lo*c->el; return mn(mx(V,.03f),.97f);
}
static inline void ramp(const float*RP,int r,float V,float*o){float x=mn(mx(V,0),1)*63;int i=(int)x;if(i>62)i=62;float f=x-i;const float*p=RP+(r*64+i)*3;for(int q=0;q<3;q++)o[q]=p[q]*(1-f)+p[3+q]*f;}
static inline float v2a(float V){float L=V*100;if(L>8){float q=(L+16)/116;return q*q*q;}return L/903.3f;}
void render(const Sc*c,const float*cam,float tanv,int W,int H,int ns,float*rgb,float*z,float*nrm,int*pid,const int*P,float*val,float*cov){
  const float*eye=cam,*r=cam+3,*u=cam+6,*f=cam+9; int tot=ns*ns,mid=tot/2;
  #pragma omp parallel for schedule(dynamic,4)
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){ uint32_t s=(y*9781u+x*6271u)*2654435761u+13; float C[3]={0,0,0},VV=0,CO=0; int i=y*W+x; z[i]=1e4;pid[i]=-1;nrm[3*i]=nrm[3*i+1]=nrm[3*i+2]=0;
    for(int k=0;k<tot;k++){ float px=(x+((k%ns)+.5f)/ns)/W*2-1,py=1-(y+((k/ns)+.5f)/ns)/H*2; px*=tanv*W/H;py*=tanv; float d[3];for(int q=0;q<3;q++)d[q]=f[q]+r[q]*px+u[q]*py; float l=1/sqrtf(dot(d,d));for(int q=0;q<3;q++)d[q]*=l;
      int t=-1;float bu=0,bv=0,T=trace(eye,d,1e4f,0,&t,&bu,&bv),g=d[2]<-1e-6f?-eye[2]/d[2]:1e30f; if(g<T){T=g;t=-2;} if(T>9e3f)continue;
      float p[3],n[3];for(int q=0;q<3;q++)p[q]=eye[q]+d[q]*T; float alb[3],em[3]={0,0,0},V;
      if(t==-2){n[0]=n[1]=0;n[2]=1; if(c->gt){int G=c->gs;float uu=p[0]/c->gtile,vv=p[1]/c->gtile;for(int q=0;q<3;q++)alb[q]=bil(c->gt+q*G*G,G,uu,vv)*c->gm[q];}else for(int q=0;q<3;q++)alb[q]=c->gm[q]; V=c->gV;}
      else{ float w[3]={1-bu-bv,bu,bv};const float*N=c->N+9*t;for(int q=0;q<3;q++)n[q]=w[0]*N[q]+w[1]*N[3+q]+w[2]*N[6+q];float m=1/sqrtf(dot(n,n)+1e-12f);for(int q=0;q<3;q++)n[q]*=m; if(dot(n,d)>0)for(int q=0;q<3;q++)n[q]=-n[q];
        V=paintV(c,t,w,p,n);float a=v2a(V);const float*ti=c->TI+3*t;for(int q=0;q<3;q++){alb[q]=a*(c->RP?1:ti[q]);em[q]=c->EM[3*t+q];}
        if(c->RP){ const float*T3=c->TI+9*t; float sat=w[0]*T3[0]+w[1]*T3[3]+w[2]*T3[6],mo=w[0]*T3[1]+w[1]*T3[4]+w[2]*T3[7]; float r1[3],r2[3]; ramp(c->RP,c->RI[t],V,r1); if(mo>.003f){ const float*of=c->OF+2*t; float ax=fabsf(n[0]),ay=fabsf(n[1]),az=fabsf(n[2]),u,v; if(az>ax&&az>ay){u=p[0];v=p[1];}else if(ax>ay){u=p[1];v=p[2];}else{u=p[0];v=p[2];} int S2=c->bs*c->bs; float it=1/(c->btile*2.6f); float b0=bil(c->br,c->bs,(u+of[1])*it,(v+of[0])*it),b1=bil(c->br+S2,c->bs,(u+of[0])*it*3.1f,(v+of[1])*it*3.1f); float k=mo*sst(.62f-.42f*mo,.74f-.30f*mo,b0*.72f+b1*.28f); ramp(c->RP,0,V*.94f,r2); for(int q=0;q<3;q++)r1[q]=r1[q]*(1-k)+r2[q]*k; }
          float y=.2126f*r1[0]+.7152f*r1[1]+.0722f*r1[2]; for(int q=0;q<3;q++)alb[q]=mx(0,y+(r1[q]-y)*sat); } if(em[0]+em[1]+em[2]>0){float e=v2a(V)/.18f;for(int q=0;q<3;q++){em[q]*=e;alb[q]*=.22f;}} CO+=1;}
      VV+=V; if(c->mode==1){float a=v2a(V);C[0]+=a;C[1]+=a;C[2]+=a;}
      else{ float nl=mx(0,dot(n,c->sun)),vis=1; if(nl>0){float o[3];for(int q=0;q<3;q++)o[q]=p[q]+n[q]*.02f; float sd[3];for(int q=0;q<3;q++)sd[q]=c->sun[q]+(rf(&s)-.5f)*.035f; int a;float b1,b2; if(trace(o,sd,60,1,&a,&b1,&b2)<1e29f)vis=0;}
        float sl=nl*(1-c->shadow*(1-vis)),up=mx(n[2],0),dn=mx(-n[2],0); float L[3];for(int q=0;q<3;q++)L[q]=c->sc[q]*sl+c->equ[q]+(c->sky[q]-c->equ[q])*up+(c->gnd[q]-c->equ[q])*dn;
        for(int j=0;j<c->nl;j++){const float*lp=c->lamps+7*j;float v[3]={lp[0]-p[0],lp[1]-p[1],lp[2]-p[2]},d2=dot(v,v),R=lp[6];if(d2>R*R)continue;float di=sqrtf(d2)+1e-5f,c1=mx(0,dot(v,n)/di);float win=d2/(R*R);win=1-win*win;win*=win;float a=c1*win/mx(d2,.08f);for(int q=0;q<3;q++)L[q]+=lp[3+q]*a;}
        for(int q=0;q<3;q++)C[q]+=.96f*alb[q]*L[q]+em[q]; }
      if(k==mid){z[i]=T*dot(d,f);for(int q=0;q<3;q++)nrm[3*i+q]=n[q];pid[i]=t>=0?P[t]:-2;} }
    for(int q=0;q<3;q++)rgb[3*i+q]=C[q]/tot; val[i]=VV/tot; cov[i]=CO/tot; }
}
/* which triangles can be seen from outside: any sample point with a free line to any of nd directions (both sides are tried) */
void seen(int m,const float*T,const float*N,int nd,const float*D,int np,const float*B,unsigned char*out){
  #pragma omp parallel for schedule(dynamic,64)
  for(int i=0;i<m;i++){ const float*t=T+9*i,*n=N+3*i; out[i]=0;
    for(int s=1;s>=-1&&!out[i];s-=2)for(int j=0;j<np&&!out[i];j++){ const float*b=B+3*j; float o[3]; for(int k=0;k<3;k++)o[k]=b[0]*t[k]+b[1]*t[3+k]+b[2]*t[6+k]+s*n[k]*.004f;
      for(int q=0;q<nd;q++){ const float*d=D+3*q; if(s*dot(d,n)<.02f)continue; int a;float u,v; if(trace(o,d,60,1,&a,&u,&v)>1e29f){out[i]=1;break;} } } }
}
/* does the segment A->B pass through anything? returns the hit triangle or -1 */
void cross_(int m,const float*A,const float*B,int*out){
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<m;i++){ float d[3],l=0; for(int k=0;k<3;k++){d[k]=B[3*i+k]-A[3*i+k];l+=d[k]*d[k];} l=sqrtf(l); out[i]=-1; if(l<1e-5f)continue; for(int k=0;k<3;k++)d[k]/=l; int a=-1;float u,v; if(trace(A+3*i,d,l,0,&a,&u,&v)<1e29f)out[i]=a; }
}
/* how much of each triangle can be seen: share of sample points with a free line to at least one of nd directions */
void seenfrac(int m,const float*T,const float*N,int nd,const float*D,int np,const float*B,float*out){
  #pragma omp parallel for schedule(dynamic,64)
  for(int i=0;i<m;i++){ const float*t=T+9*i,*n=N+3*i; int c=0;
    for(int j=0;j<np;j++){ const float*b=B+3*j; int ok=0; for(int s=1;s>=-1&&!ok;s-=2){ float o[3]; for(int k=0;k<3;k++)o[k]=b[0]*t[k]+b[1]*t[3+k]+b[2]*t[6+k]+s*n[k]*.004f;
        for(int q=0;q<nd;q++){ const float*d=D+3*q; if(s*dot(d,n)<.02f)continue; int a;float u,v; if(trace(o,d,60,1,&a,&u,&v)>1e29f){ok=1;break;} } } c+=ok; }
    out[i]=(float)c/np; }
}
/* the painter's picture laid out flat: colour, glow and player mask for a texture. UV in texels, 3 corners per triangle */
static void colourAt(const Sc*c,int t,const float*w,const float*p,const float*n,float*alb,float*em){
  float V=paintV(c,t,w,p,n),a=v2a(V); const float*T3=c->TI+9*t; float sat=w[0]*T3[0]+w[1]*T3[3]+w[2]*T3[6],mo=w[0]*T3[1]+w[1]*T3[4]+w[2]*T3[7]; float r1[3],r2[3]; ramp(c->RP,c->RI[t],V,r1);
  if(mo>.003f){ const float*of=c->OF+2*t; float ax=fabsf(n[0]),ay=fabsf(n[1]),az=fabsf(n[2]),u,v; if(az>ax&&az>ay){u=p[0];v=p[1];}else if(ax>ay){u=p[1];v=p[2];}else{u=p[0];v=p[2];} int S2=c->bs*c->bs; float it=1/(c->btile*2.6f); float b0=bil(c->br,c->bs,(u+of[1])*it,(v+of[0])*it),b1=bil(c->br+S2,c->bs,(u+of[0])*it*3.1f,(v+of[1])*it*3.1f); float k=mo*sst(.62f-.42f*mo,.74f-.30f*mo,b0*.72f+b1*.28f); ramp(c->RP,0,V*.94f,r2); for(int q=0;q<3;q++)r1[q]=r1[q]*(1-k)+r2[q]*k; }
  float y=.2126f*r1[0]+.7152f*r1[1]+.0722f*r1[2]; for(int q=0;q<3;q++){alb[q]=mx(0,y+(r1[q]-y)*sat);em[q]=c->EM[3*t+q];}
  if(em[0]+em[1]+em[2]>0){float e=a/.18f;for(int q=0;q<3;q++){em[q]*=e;alb[q]=a*.22f;}}
}
void bake(const Sc*c,int m,const float*UV,const unsigned char*own,int W,int H,int ss,float*alb,float*em,float*mask,float*cov){
  #pragma omp parallel for schedule(dynamic,32)
  for(int t=0;t<m;t++){ const float*q=UV+6*t; float x0=mn(q[0],mn(q[2],q[4])),x1=mx(q[0],mx(q[2],q[4])),y0=mn(q[1],mn(q[3],q[5])),y1=mx(q[1],mx(q[3],q[5])); float D=(q[2]-q[0])*(q[5]-q[1])-(q[4]-q[0])*(q[3]-q[1]); if(fabsf(D)<1e-9f)continue; const float*P=c->T+9*t,*N=c->N+9*t;
    for(int y=(int)floorf(y0-.6f);y<=(int)ceilf(y1+.6f);y++)for(int x=(int)floorf(x0-.6f);x<=(int)ceilf(x1+.6f);x++){ if(x<0||y<0||x>=W||y>=H)continue; float A[3]={0,0,0},E[3]={0,0,0};int cnt=0;
      for(int k=0;k<ss*ss;k++){ float px=x+((k%ss)+.5f)/ss,py=y+((k/ss)+.5f)/ss; float b=((px-q[0])*(q[5]-q[1])-(q[4]-q[0])*(py-q[1]))/D,g=((q[2]-q[0])*(py-q[1])-(px-q[0])*(q[3]-q[1]))/D,a=1-b-g; if(a<-1e-4f||b<-1e-4f||g<-1e-4f)continue;
        float w[3]={mx(a,0),mx(b,0),mx(g,0)},p[3],n[3]; for(int e=0;e<3;e++){p[e]=w[0]*P[e]+w[1]*P[3+e]+w[2]*P[6+e];n[e]=w[0]*N[e]+w[1]*N[3+e]+w[2]*N[6+e];} float al[3],ee[3]; colourAt(c,t,w,p,n,al,ee); for(int e=0;e<3;e++){A[e]+=al[e];E[e]+=ee[e];} cnt++; }
      if(!cnt)continue; int i=y*W+x; 
      #pragma omp critical
      { for(int e=0;e<3;e++){alb[3*i+e]+=A[e];em[3*i+e]+=E[e];} mask[i]+=own[t]*cnt; cov[i]+=cnt; } } }
}
