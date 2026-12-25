// bake.c : what the painter needs to know about every texel: which triangle it lies on, how much light
// reaches it, how open it is to the sky, how near it is to a lit or a shaded edge of its own stone.
#include <math.h>
#include <stdlib.h>
#include <string.h>
#include <stdint.h>
typedef struct { float x,y,z; } v3;
static inline v3 V(float x,float y,float z){ v3 a={x,y,z}; return a; }
static inline v3 add(v3 a,v3 b){ return V(a.x+b.x,a.y+b.y,a.z+b.z); }
static inline v3 sub(v3 a,v3 b){ return V(a.x-b.x,a.y-b.y,a.z-b.z); }
static inline v3 mul(v3 a,float s){ return V(a.x*s,a.y*s,a.z*s); }
static inline float dot(v3 a,v3 b){ return a.x*b.x+a.y*b.y+a.z*b.z; }
static inline v3 crs(v3 a,v3 b){ return V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x); }

// ── unwrapped triangles to texels. reach: texels beyond the edge that still get the nearest point of the triangle
void raster(int W,int H,int nt,const float*uv,float reach,int*tri,float*bc){
  float*best=malloc(sizeof(float)*W*H); for(int i=0;i<W*H;i++){ tri[i]=-1; best[i]=1e9f; }
  for(int t=0;t<nt;t++){ float ax=uv[6*t]*W,ay=uv[6*t+1]*H,bx=uv[6*t+2]*W,by=uv[6*t+3]*H,cx=uv[6*t+4]*W,cy=uv[6*t+5]*H;
    float ar=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay); if(fabsf(ar)<1e-9f) continue;
    int x0=(int)floorf(fminf(ax,fminf(bx,cx))-reach),x1=(int)ceilf(fmaxf(ax,fmaxf(bx,cx))+reach),y0=(int)floorf(fminf(ay,fminf(by,cy))-reach),y1=(int)ceilf(fmaxf(ay,fmaxf(by,cy))+reach);
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>W)x1=W; if(y1>H)y1=H;
    for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){ float px=x+.5f,py=y+.5f; float u=((bx-px)*(cy-py)-(cx-px)*(by-py))/ar, v=((cx-px)*(ay-py)-(ax-px)*(cy-py))/ar, w=1-u-v; float d=0;
      if(u<0||v<0||w<0){ // nearest point of the triangle
        float bd=1e9f,bu=0,bv=0; float ex[3]={ax,bx,cx},ey[3]={ay,by,cy};
        for(int e=0;e<3;e++){ int f=(e+1)%3; float dx=ex[f]-ex[e],dy=ey[f]-ey[e],l=dx*dx+dy*dy,s=l>0?((px-ex[e])*dx+(py-ey[e])*dy)/l:0; s=s<0?0:s>1?1:s; float qx=ex[e]+dx*s-px,qy=ey[e]+dy*s-py,q=qx*qx+qy*qy; if(q<bd){ bd=q; float w3[3]={0,0,0}; w3[e]=1-s; w3[f]=s; bu=w3[0]; bv=w3[1]; } }
        d=sqrtf(bd); if(d>reach) continue; u=bu; v=bv; }
      int k=y*W+x; if(d<best[k]){ best[k]=d; tri[k]=t; bc[2*k]=u; bc[2*k+1]=v; } } }
  free(best); }

// ── bounding tree
typedef struct { float lo[3],hi[3]; int a,n; } Node;
typedef struct { Node*nd; int cnt; int*id; const float*V; const int*F; float*c,*lo,*hi; } Tree;
static void fit(Tree*t,Node*n,int a,int b){ for(int k=0;k<3;k++){ n->lo[k]=1e9f; n->hi[k]=-1e9f; } for(int i=a;i<b;i++)for(int k=0;k<3;k++){ float l=t->lo[3*t->id[i]+k],h=t->hi[3*t->id[i]+k]; if(l<n->lo[k])n->lo[k]=l; if(h>n->hi[k])n->hi[k]=h; } }
static float area(const float*l,const float*h){ float x=h[0]-l[0],y=h[1]-l[1],z=h[2]-l[2]; return x<0?0:x*y+y*z+z*x; }
static void split(Tree*t,int ni,int a,int b){ Node*n=&t->nd[ni]; fit(t,n,a,b); if(b-a<=3){ n->a=a; n->n=b-a; return; }
  float cl[3]={1e9f,1e9f,1e9f},ch[3]={-1e9f,-1e9f,-1e9f}; for(int i=a;i<b;i++)for(int k=0;k<3;k++){ float c=t->c[3*t->id[i]+k]; if(c<cl[k])cl[k]=c; if(c>ch[k])ch[k]=c; }
  float bc=1e30f; int bk=-1,bs=0; enum{NB=12};
  for(int k=0;k<3;k++){ float w=ch[k]-cl[k]; if(w<1e-6f) continue; int cn[NB]={0}; float lo[NB][3],hi[NB][3]; for(int j=0;j<NB;j++)for(int q=0;q<3;q++){ lo[j][q]=1e9f; hi[j][q]=-1e9f; }
    for(int i=a;i<b;i++){ int e=t->id[i],j=(int)((t->c[3*e+k]-cl[k])/w*NB); if(j>=NB)j=NB-1; cn[j]++; for(int q=0;q<3;q++){ if(t->lo[3*e+q]<lo[j][q])lo[j][q]=t->lo[3*e+q]; if(t->hi[3*e+q]>hi[j][q])hi[j][q]=t->hi[3*e+q]; } }
    for(int s=1;s<NB;s++){ float l1[3]={1e9f,1e9f,1e9f},h1[3]={-1e9f,-1e9f,-1e9f},l2[3]={1e9f,1e9f,1e9f},h2[3]={-1e9f,-1e9f,-1e9f}; int n1=0,n2=0; for(int j=0;j<NB;j++){ float*l=j<s?l1:l2,*h=j<s?h1:h2; if(j<s)n1+=cn[j]; else n2+=cn[j]; for(int q=0;q<3;q++){ if(lo[j][q]<l[q])l[q]=lo[j][q]; if(hi[j][q]>h[q])h[q]=hi[j][q]; } }
      if(!n1||!n2) continue; float c=n1*area(l1,h1)+n2*area(l2,h2); if(c<bc){ bc=c; bk=k; bs=s; } } }
  int m; if(bk<0) m=(a+b)/2; else { float w=ch[bk]-cl[bk]; int i=a,j=b-1; while(i<=j){ int e=t->id[i],q=(int)((t->c[3*e+bk]-cl[bk])/w*NB); if(q>=NB)q=NB-1; if(q<bs)i++; else { t->id[i]=t->id[j]; t->id[j]=e; j--; } } m=i; if(m<=a||m>=b) m=(a+b)/2; }
  int l=t->cnt; t->cnt+=2; n->a=l; n->n=0; split(t,l,a,m); split(t,l+1,m,b); }
static Tree build(const float*Vx,int nf,const int*F){ Tree t; t.V=Vx; t.F=F; t.nd=malloc(sizeof(Node)*(2*nf+2)); t.id=malloc(4*nf); t.c=malloc(12*nf); t.lo=malloc(12*nf); t.hi=malloc(12*nf); t.cnt=1;
  for(int i=0;i<nf;i++){ t.id[i]=i; for(int k=0;k<3;k++){ float a=Vx[3*F[3*i]+k],b=Vx[3*F[3*i+1]+k],c=Vx[3*F[3*i+2]+k]; t.lo[3*i+k]=fminf(a,fminf(b,c)); t.hi[3*i+k]=fmaxf(a,fmaxf(b,c)); t.c[3*i+k]=(a+b+c)/3; } } split(&t,0,0,nf); return t; }
static void drop(Tree*t){ free(t->nd); free(t->id); free(t->c); free(t->lo); free(t->hi); }
// nearest hit within tm; returns its distance or -1, the triangle in *who
static float hit(const Tree*t,v3 o,v3 d,float tm,int*who){ v3 id=V(1/(fabsf(d.x)<1e-9f?1e-9f:d.x),1/(fabsf(d.y)<1e-9f?1e-9f:d.y),1/(fabsf(d.z)<1e-9f?1e-9f:d.z)); int st[64],sp=0; st[sp++]=0; float best=tm; int w=-1;
  while(sp){ const Node*n=&t->nd[st[--sp]]; float a=(n->lo[0]-o.x)*id.x,b=(n->hi[0]-o.x)*id.x,t0=fminf(a,b),t1=fmaxf(a,b); a=(n->lo[1]-o.y)*id.y; b=(n->hi[1]-o.y)*id.y; t0=fmaxf(t0,fminf(a,b)); t1=fminf(t1,fmaxf(a,b)); a=(n->lo[2]-o.z)*id.z; b=(n->hi[2]-o.z)*id.z; t0=fmaxf(t0,fminf(a,b)); t1=fminf(t1,fmaxf(a,b));
    if(t1<0||t0>t1||t0>best) continue; if(!n->n){ st[sp++]=n->a; st[sp++]=n->a+1; continue; }
    for(int i=n->a;i<n->a+n->n;i++){ int e=t->id[i]; const float*A=t->V+3*t->F[3*e],*B=t->V+3*t->F[3*e+1],*C=t->V+3*t->F[3*e+2]; v3 p0=V(A[0],A[1],A[2]),e1=sub(V(B[0],B[1],B[2]),p0),e2=sub(V(C[0],C[1],C[2]),p0),h=crs(d,e2); float q=dot(e1,h); if(fabsf(q)<1e-12f) continue; float f=1/q; v3 s=sub(o,p0); float u=f*dot(s,h); if(u<0||u>1) continue; v3 g=crs(s,e1); float v=f*dot(d,g); if(v<0||u+v>1) continue; float x=f*dot(e2,g); if(x>1e-5f&&x<best){ best=x; w=e; } } }
  if(who)*who=w; return w<0?-1:best; }
static inline uint32_t hs(uint32_t x){ x^=x>>16; x*=0x7feb352d; x^=x>>15; x*=0x846ca68b; x^=x>>16; return x; }
static inline float fr(float x){ return x-floorf(x); }

// ao: 0 dark .. 1 open, looking up to `far` metres; sky: share of the sky straight above that is free; low: how close something lies overhead or beside
void light(const float*Vx,int nf,const int*F,const float*P,const float*N,int np,int rays,float far,float ground,float*ao,float*sky){ Tree t=build(Vx,nf,F);
  #pragma omp parallel for schedule(dynamic,2048)
  for(int i=0;i<np;i++){ v3 n=V(N[3*i],N[3*i+1],N[3*i+2]); v3 o=add(V(P[3*i],P[3*i+1],P[3*i+2]),mul(n,.0035f)); v3 h=fabsf(n.z)<.9f?V(0,0,1):V(1,0,0); v3 tx=crs(h,n); float l=1/sqrtf(dot(tx,tx)+1e-12f); tx=mul(tx,l); v3 ty=crs(n,tx);
    uint32_t r=hs(i*2654435761u+17u); float r1=(r&0xffff)/65536.f,r2=(r>>16)/65536.f; float s=0,w=0;
    for(int k=0;k<rays;k++){ float u=fr(r1+(k+.5f)*.7548776662f),v=(k+fr(r2+k*.5698402910f))/rays; float a=6.2831853f*u,rr=sqrtf(v),z=sqrtf(1-v); v3 d=add(add(mul(tx,cosf(a)*rr),mul(ty,sinf(a)*rr)),mul(n,z)); float x=hit(&t,o,d,far,0); float oc=0; if(x>=0) oc=1-x/far*.75f; 
      if(d.z<-1e-4f){ float g=(ground-o.z)/d.z; if(g>=0&&g<far&&(x<0||g<x)) oc=.62f*(1-g/far); else if(g<0) oc=.9f; }
      s+=1-oc; w+=1; } ao[i]=s/w;
    float c=0; int m=rays/3; if(m<6)m=6; for(int k=0;k<m;k++){ float u=fr(r2+(k+.5f)*.7548776662f),v=(k+.5f)/m; float a=6.2831853f*u,z=1-v*.36f,rr=sqrtf(1-z*z); v3 d=V(cosf(a)*rr,sinf(a)*rr,z); v3 q=o; q.z+=.004f; if(hit(&t,q,d,6.f,0)<0) c+=1; } sky[i]=c/m; }
  drop(&t); }

// straight down onto the model from above: height, triangle
void above(const float*Vx,int nf,const int*F,int n,const float*xy,float top,float*z,int*who){ Tree t=build(Vx,nf,F);
  #pragma omp parallel for schedule(dynamic,512)
  for(int i=0;i<n;i++){ int w=-1; float d=hit(&t,V(xy[2*i],xy[2*i+1],top),V(0,0,-1),top+3,&w); who[i]=w; z[i]=d<0?-9.f:top-d; } drop(&t); }

// nearest sharp edges of the texel's own stone. E: a(3) b(3) middle normal(3) strength; off: where each stone's edges begin
void edges(const float*P,const int*comp,int np,const int*off,const float*E,const float*reach,float*lit,float*dark,float*nearest){
  #pragma omp parallel for schedule(dynamic,4096)
  for(int i=0;i<np;i++){ int c=comp[i]; float L=0,D=0,m=9; float R=reach[c]; v3 p=V(P[3*i],P[3*i+1],P[3*i+2]);
    for(int e=off[c];e<off[c+1];e++){ const float*q=E+10*e; v3 a=V(q[0],q[1],q[2]),b=sub(V(q[3],q[4],q[5]),a),s=sub(p,a); float l=dot(b,b),k=l>0?dot(s,b)/l:0; k=k<0?0:k>1?1:k; v3 w=sub(s,mul(b,k)); float d2=dot(w,w); if(d2>R*R) continue; float d=sqrtf(d2); if(d<m)m=d; float x=(1-d/R)*q[9]; float up=(q[8]+.30f*(.426f*q[6]-.609f*q[7])+.30f)/.75f; up=up<0?0:up>1?1:up; up=up*up*(3-2*up); if(x*up>L)L=x*up; if(x*(1-up)>D)D=x*(1-up); }
    lit[i]=L; dark[i]=D; nearest[i]=m; } }

// colour of the nearest painted texel for the empty ones, up to n steps out
void bleed(int W,int H,int ch,unsigned char*im,unsigned char*full,int n){ unsigned char*next=malloc(W*H); for(int s=0;s<n;s++){ memcpy(next,full,W*H);
  #pragma omp parallel for
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){ int k=y*W+x; if(full[k]) continue; int sum[4]={0,0,0,0},c=0; for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){ int X=x+dx,Y=y+dy; if(X<0||Y<0||X>=W||Y>=H) continue; int j=Y*W+X; if(!full[j]) continue; c++; for(int q=0;q<ch;q++) sum[q]+=im[ch*j+q]; } if(c){ for(int q=0;q<ch;q++) im[ch*k+q]=sum[q]/c; next[k]=1; } }
  memcpy(full,next,W*H); } free(next); }
