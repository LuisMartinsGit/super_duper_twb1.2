/* Worn edges in three steps, so that a building that is being built, stands, or breaks wears the very same ones.
   classes: which sides of every triangle are edges, and which triangles make one flat face.
   carry:   a cut-up copy takes both from the model it was cut from: the cuts themselves are no edges.
   near4:   for every triangle the four closest edges of its face, as distances from its corners. */
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <stdint.h>
static inline float mn(float a,float b){return a<b?a:b;} static inline float mx(float a,float b){return a>b?a:b;} static inline float dot(const float*a,const float*b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
typedef struct { long k; int t,e; } Eh;
static int cmpE(const void*a,const void*b){ long x=((const Eh*)a)->k,y=((const Eh*)b)->k; return x<y?-1:x>y; }
static int fnd(int*u,int a){ while(u[a]!=a){u[a]=u[u[a]];a=u[a];} return a; }
static float*norms(int n,const float*T){ float*N=malloc(12L*n); for(int i=0;i<n;i++){const float*x=T+9*i;float a[3],b[3];for(int q=0;q<3;q++){a[q]=x[3+q]-x[q];b[q]=x[6+q]-x[q];} float*o=N+3*i;o[0]=a[1]*b[2]-a[2]*b[1];o[1]=a[2]*b[0]-a[0]*b[2];o[2]=a[0]*b[1]-a[1]*b[0];float l=1/sqrtf(dot(o,o)+1e-20f);for(int q=0;q<3;q++)o[q]*=l;} return N; }
void classes(int n,const float*T,const int*P,const float*thr,int*G,signed char*cls){
  int*V=malloc(12L*n); { long cap=1; while(cap<8L*n)cap<<=1; int*h=malloc(4*cap); memset(h,-1,4*cap); float*vp=malloc(36L*n); int*vq=malloc(12L*n); int nv=0; for(int i=0;i<3*n;i++){ const float*x=T+3*i; int a=(int)floorf(x[0]*500+.5f),b=(int)floorf(x[1]*500+.5f),c=(int)floorf(x[2]*500+.5f),p=P[i/3]; uint64_t k=(uint64_t)(uint32_t)a*73856093u^(uint64_t)(uint32_t)b*19349663u^(uint64_t)(uint32_t)c*83492791u^(uint64_t)(uint32_t)p*2654435761u; long s=(k^(k>>17))&(cap-1); while(h[s]>=0){int j=h[s]; if(vq[j]==p&&fabsf(vp[3*j]-x[0])<.002f&&fabsf(vp[3*j+1]-x[1])<.002f&&fabsf(vp[3*j+2]-x[2])<.002f)break; s=(s+1)&(cap-1);} if(h[s]<0){h[s]=nv;vq[nv]=p;memcpy(vp+3*nv,x,12);nv++;} V[i]=h[s]; } free(h);free(vp);free(vq); }
  float*N=norms(n,T);
  Eh*E=malloc(sizeof(Eh)*3L*n); long ne=0; for(int i=0;i<n;i++)for(int e=0;e<3;e++){ int a=V[3*i+(e+1)%3],b=V[3*i+(e+2)%3]; if(a==b)continue; if(a>b){int c=a;a=b;b=c;} E[ne].k=(long)a<<32|(unsigned)b;E[ne].t=i;E[ne].e=e;ne++; } qsort(E,ne,sizeof(Eh),cmpE);
  memset(cls,0,3L*n); int*U=G; for(int i=0;i<n;i++)U[i]=i;                       /* 0: flat or soft, 1: worn outer edge, 2: inner corner */
  for(long i=0;i<ne;){ long j=i;while(j<ne&&E[j].k==E[i].k)j++; if(j-i==1)cls[3L*E[i].t+E[i].e]=1; else for(long a=i;a<j;a++){ int ta=E[a].t,best=0; for(long b=i;b<j;b++)if(b!=a){ int tb=E[b].t; float co=dot(N+3*ta,N+3*tb); const float*xa=T+9*ta,*xb=T+9*tb+3*E[b].e; float v[3];for(int q=0;q<3;q++)v[q]=xb[q]-xa[3*((E[a].e+1)%3)+q]; float side=dot(v,N+3*ta); if(co>.992f){ int x=fnd(U,ta),y=fnd(U,tb); if(x!=y)U[x]=y; best=0; break; } else if(co<cosf(thr[P[ta]]*.0174533f)) best=side<0?1:2; } cls[3L*ta+E[a].e]=best; } i=j; }
  for(int i=0;i<n;i++)U[i]=fnd(U,i); for(int i=0;i<n;i++)U[i]=U[i];
  free(V);free(N);free(E); }
static float ptri(const float*p,const float*t){ /* distance of a point from a triangle */
  float ab[3],ac[3],ap[3];for(int q=0;q<3;q++){ab[q]=t[3+q]-t[q];ac[q]=t[6+q]-t[q];ap[q]=p[q]-t[q];} float d1=dot(ab,ap),d2=dot(ac,ap); float c[3];
  if(d1<=0&&d2<=0){memcpy(c,t,12);goto e;} { float bp[3];for(int q=0;q<3;q++)bp[q]=p[q]-t[3+q]; float d3=dot(ab,bp),d4=dot(ac,bp); if(d3>=0&&d4<=d3){memcpy(c,t+3,12);goto e;} float vc=d1*d4-d3*d2; if(vc<=0&&d1>=0&&d3<=0){float v=d1/(d1-d3+1e-20f);for(int q=0;q<3;q++)c[q]=t[q]+v*ab[q];goto e;} float cp[3];for(int q=0;q<3;q++)cp[q]=p[q]-t[6+q]; float d5=dot(ab,cp),d6=dot(ac,cp); if(d6>=0&&d5<=d6){memcpy(c,t+6,12);goto e;} float vb=d5*d2-d1*d6; if(vb<=0&&d2>=0&&d6<=0){float w=d2/(d2-d6+1e-20f);for(int q=0;q<3;q++)c[q]=t[q]+w*ac[q];goto e;} float va=d3*d6-d5*d4; if(va<=0&&(d4-d3)>=0&&(d5-d6)>=0){float w=(d4-d3)/((d4-d3)+(d5-d6)+1e-20f);for(int q=0;q<3;q++)c[q]=t[3+q]+w*(t[6+q]-t[3+q]);goto e;} float s=va+vb+vc,den=1/(s==0?1e-20f:s),v=vb*den,w=vc*den;for(int q=0;q<3;q++)c[q]=t[q]+ab[q]*v+ac[q]*w; }
  e:; float r[3];for(int q=0;q<3;q++)r[q]=p[q]-c[q]; return sqrtf(dot(r,r)); }
static float pseg(const float*p,const float*a,const float*b){ float ab[3],w[3];for(int q=0;q<3;q++){ab[q]=b[q]-a[q];w[q]=p[q]-a[q];} float s=mn(mx(dot(w,ab)/(dot(ab,ab)+1e-20f),0),1);for(int q=0;q<3;q++)w[q]-=ab[q]*s; return sqrtf(dot(w,w)); }
/* Pt: the source piece of every cut triangle, or -1. Sources must be sorted by piece: first[p]..first[p+1]. Gt gets the source face, or -1 where none fits. */
int carry(int nt,const float*Tt,const int*Pt,int ns,const float*Ts,const int*first,const int*Gs,const signed char*cs,int*Gt,signed char*ct){
  float*Nt=norms(nt,Tt),*Ns=norms(ns,Ts); int*hd=malloc(4L*ns),*nx=malloc(12L*ns); memset(hd,-1,4L*ns); for(long i=0;i<3L*ns;i++)if(cs[i]){int g=Gs[i/3];nx[i]=hd[g];hd[g]=(int)i;} int lost=0;
  #pragma omp parallel for schedule(dynamic,256) reduction(+:lost)
  for(int i=0;i<nt;i++){ ct[3L*i]=ct[3L*i+1]=ct[3L*i+2]=0;Gt[i]=-1; int p=Pt[i]; if(p<0)continue; const float*x=Tt+9*i; float m[3];for(int q=0;q<3;q++)m[q]=(x[q]+x[3+q]+x[6+q])/3; float bd=.03f;int b=-1; for(int j=first[p];j<first[p+1];j++){ float co=dot(Nt+3*i,Ns+3*j); if(co<.985f)continue; const float*y=Ts+9*j; float off=fabsf((m[0]-y[0])*Ns[3*j]+(m[1]-y[1])*Ns[3*j+1]+(m[2]-y[2])*Ns[3*j+2]); if(off>bd)continue; float d=ptri(m,y)+(1-co)*.5f; if(d<bd){bd=d;b=j;} }
    if(b<0){lost++;continue;} int g=Gs[b]; Gt[i]=g; for(int e=0;e<3;e++){ const float*a=x+3*((e+1)%3),*c=x+3*((e+2)%3); float mid[3];for(int q=0;q<3;q++)mid[q]=(a[q]+c[q])/2; for(int j=hd[g];j>=0;j=nx[j]){ const float*y=Ts+9*(j/3),*u=y+3*((j%3+1)%3),*v=y+3*((j%3+2)%3); if(pseg(a,u,v)<.004f&&pseg(c,u,v)<.004f&&pseg(mid,u,v)<.004f){ct[3L*i+e]=cs[j];break;} } } }
  free(Nt);free(Ns);free(hd);free(nx); return lost; }
void near4(int n,const float*T,const int*G,int ng,const signed char*cls,float*ED,float*EU,float*EO){
  float*N=norms(n,T); int*hd=malloc(4L*ng),*nx=malloc(12L*n); memset(hd,-1,4L*ng); for(long i=0;i<3L*n;i++)if(cls[i]&&G[i/3]>=0){int g=G[i/3];nx[i]=hd[g];hd[g]=(int)i;}
  #pragma omp parallel for schedule(dynamic,256)
  for(int i=0;i<n;i++){ const float*x=T+9*i,*nn=N+3*i; float bd[4]={9,9,9,9}; for(int k=0;k<4;k++){EU[4*i+k]=.6f;for(int q=0;q<3;q++){ED[12*i+3*k+q]=9;EO[12*i+3*k+q]=0;}} int g=G[i],cnt=0; if(g<0)continue; float m[3];for(int q=0;q<3;q++)m[q]=(x[q]+x[3+q]+x[6+q])/3;
    float smp[7][3]; for(int q=0;q<3;q++){smp[0][q]=x[q];smp[1][q]=x[3+q];smp[2][q]=x[6+q];smp[3][q]=m[q];smp[4][q]=(x[q]+x[3+q])/2;smp[5][q]=(x[3+q]+x[6+q])/2;smp[6][q]=(x[q]+x[6+q])/2;}
    for(int j=hd[g];j>=0&&cnt<2000;j=nx[j],cnt++){ const float*y=T+9*(j/3); int e=j%3; const float*a=y+3*((e+1)%3),*b=y+3*((e+2)%3),*o=y+3*e; float ab[3],in[3];for(int q=0;q<3;q++)ab[q]=b[q]-a[q]; float L=sqrtf(dot(ab,ab)); if(L<.012f)continue; for(int q=0;q<3;q++)ab[q]/=L; in[0]=nn[1]*ab[2]-nn[2]*ab[1];in[1]=nn[2]*ab[0]-nn[0]*ab[2];in[2]=nn[0]*ab[1]-nn[1]*ab[0]; float v[3];for(int q=0;q<3;q++)v[q]=o[q]-a[q]; if(dot(v,in)<0)for(int q=0;q<3;q++)in[q]=-in[q];
      float md=9; for(int k=0;k<7;k++){ float w[3];for(int q=0;q<3;q++)w[q]=smp[k][q]-a[q]; float s=mn(mx(dot(w,ab),0),L); for(int q=0;q<3;q++)w[q]-=ab[q]*s; md=mn(md,sqrtf(dot(w,w))+(j/3==i?-1:0)); }
      if(md>.30f)continue; /* one line of an edge is enough: pieces of the same line count once */ int same=-1; for(int k=0;k<4;k++)if(bd[k]<8&&(EU[4*i+k]<-.5f)==(cls[j]==2)){ float a0=0;for(int q=0;q<3;q++)a0=mx(a0,fabsf((x[3*q]-a[0])*in[0]+(x[3*q+1]-a[1])*in[1]+(x[3*q+2]-a[2])*in[2]-ED[12*i+3*k+q])); if(a0<.004f){same=k;break;} } if(same>=0){bd[same]=mn(bd[same],md);continue;}
      int w=0; for(int k=1;k<4;k++)if(bd[k]>bd[w])w=k; if(md>=bd[w])continue; bd[w]=md; for(int k=0;k<3;k++){float v2[3];for(int q=0;q<3;q++)v2[q]=x[3*k+q]-a[q];ED[12*i+3*w+k]=dot(v2,in);} EU[4*i+w]=cls[j]==2?-1:.60f+.3253f*(nn[2]-in[2]); for(int q=0;q<3;q++)EO[12*i+3*w+q]=cls[j]==2?0:-in[q]; } }
  free(N);free(hd);free(nx); }
