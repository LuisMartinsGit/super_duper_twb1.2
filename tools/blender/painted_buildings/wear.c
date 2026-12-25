/* The four closest worn edges of every triangle's flat face, as the review page works them out: how far its corners are from each, which way it looks, and the way out over it.
   Edges come in a fixed order, so that triangles of one face can share their corners. */
#include <math.h>
#include <stdlib.h>
#include <string.h>
#define F (16.0f/32767.0f)
typedef struct { float d; int kind; float Dv[3], I[3], Up; int key[4]; } Slot;
static int cmp(const Slot*a, const Slot*b){ for(int k=0;k<4;k++){ if(a->key[k]!=b->key[k]) return a->key[k]<b->key[k]?-1:1; } return 0; }
void wear(int n, const short*P /*n*9, in 16/32767 m*/, const int*g, const unsigned char*e, short*D /*n*3*4*/, signed char*E /*n*3*16*/){
  int ng=0; for(int t=0;t<n;t++) if(g[t]+1>ng) ng=g[t]+1;
  int*head=malloc(sizeof(int)*ng),*next=malloc(sizeof(int)*n*3); for(int i=0;i<ng;i++) head[i]=-1;
  double*gn=calloc(ng*3,sizeof(double)); float*go=calloc(ng*3,sizeof(float)); char*has=calloc(ng,1);
  for(int t=0;t<n;t++){ const short*p=P+t*9; float a[3],b[3]; for(int k=0;k<3;k++){a[k]=(p[3+k]-p[k])*F;b[k]=(p[6+k]-p[k])*F;} double c[3]={a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]}; double*q=gn+g[t]*3; double s=q[0]*c[0]+q[1]*c[1]+q[2]*c[2]<0?-1:1; for(int k=0;k<3;k++) q[k]+=s*c[k]; if(!has[g[t]]){has[g[t]]=1;for(int k=0;k<3;k++)go[g[t]*3+k]=p[k]*F;} }
  for(int i=0;i<ng;i++){ double*q=gn+i*3,l=sqrt(q[0]*q[0]+q[1]*q[1]+q[2]*q[2]); if(l<1e-12)l=1e-12; for(int k=0;k<3;k++)q[k]/=l; }
  for(int t=0;t<n;t++) for(int c=0;c<3;c++) if((e[t]>>2*c)&3){ int i=t*3+c; next[i]=head[g[t]]; head[g[t]]=i; }
  for(int t=0;t<n;t++){ const short*p=P+t*9; float X[9],s[21]; Slot S[4]; memset(S,0,sizeof S); for(int k=0;k<9;k++)X[k]=p[k]*F; for(int k=0;k<4;k++)S[k].d=9; int i=head[g[t]];
    if(i>=0){ double ax=X[3]-X[0],ay=X[4]-X[1],az=X[5]-X[2],bx=X[6]-X[0],by=X[7]-X[1],bz=X[8]-X[2]; double*q=gn+g[t]*3,nx=q[0],ny=q[1],nz=q[2]; if((ay*bz-az*by)*nx+(az*bx-ax*bz)*ny+(ax*by-ay*bx)*nz<0){nx=-nx;ny=-ny;nz=-nz;}
      for(int k=0;k<3;k++){ s[k]=X[k];s[3+k]=X[3+k];s[6+k]=X[6+k];s[9+k]=(X[k]+X[3+k]+X[6+k])/3;s[12+k]=(X[k]+X[3+k])/2;s[15+k]=(X[3+k]+X[6+k])/2;s[18+k]=(X[k]+X[6+k])/2; }
      for(int guard=0;i>=0&&guard<1500;i=next[i],guard++){ int u=i/3,c=i%3,a=(u*3+(c+1)%3)*3,b=(u*3+(c+2)%3)*3,w=(u*3+c)*3; double x0=P[a]*F,y0=P[a+1]*F,z0=P[a+2]*F,ex=P[b]*F-x0,ey=P[b+1]*F-y0,ez=P[b+2]*F-z0,l=sqrt(ex*ex+ey*ey+ez*ez); if(l<.012)continue; ex/=l;ey/=l;ez/=l;
        double ix=ny*ez-nz*ey,iy=nz*ex-nx*ez,iz=nx*ey-ny*ex; if((P[w]*F-x0)*ix+(P[w+1]*F-y0)*iy+(P[w+2]*F-z0)*iz<0){ix=-ix;iy=-iy;iz=-iz;}
        double md=9; for(int k=0;k<21;k+=3){ double px=s[k]-x0,py=s[k+1]-y0,pz=s[k+2]-z0,h=px*ex+py*ey+pz*ez; h=h<0?0:h>l?l:h; double qx=px-ex*h,qy=py-ey*h,qz=pz-ez*h,d=qx*qx+qy*qy+qz*qz; if(d<md)md=d; } md=sqrt(md)-(u==t?1:0); if(md>.30)continue;
        double d0=(X[0]-x0)*ix+(X[1]-y0)*iy+(X[2]-z0)*iz,d1=(X[3]-x0)*ix+(X[4]-y0)*iy+(X[5]-z0)*iz,d2=(X[6]-x0)*ix+(X[7]-y0)*iy+(X[8]-z0)*iz; int kind=(e[u]>>2*c)&3,same=-1; for(int k=0;k<4;k++) if(S[k].kind==kind&&fabs(S[k].Dv[0]-d0)<.004&&fabs(S[k].Dv[1]-d1)<.004&&fabs(S[k].Dv[2]-d2)<.004){same=k;break;} if(same>=0){ if(md<S[same].d)S[same].d=md; continue; }
        int k=0; for(int j=1;j<4;j++) if(S[j].d>S[k].d)k=j; if(md>=S[k].d)continue; S[k].d=md;S[k].kind=kind;S[k].Dv[0]=d0;S[k].Dv[1]=d1;S[k].Dv[2]=d2;S[k].I[0]=ix;S[k].I[1]=iy;S[k].I[2]=iz;S[k].Up=.60+.3253*(nz-iz);
        float*o=go+g[t]*3; S[k].key[0]=(int)lrint(ix*20);S[k].key[1]=(int)lrint(iy*20);S[k].key[2]=(int)lrint(iz*20);S[k].key[3]=(int)lrint(((o[0]-x0)*ix+(o[1]-y0)*iy+(o[2]-z0)*iz)*200)*4+kind; } }
    for(int k=0;k<4;k++) if(!S[k].kind) S[k].key[0]=1<<20;
    for(int a=1;a<4;a++) for(int b=a;b>0&&cmp(&S[b],&S[b-1])<0;b--){Slot q=S[b];S[b]=S[b-1];S[b-1]=q;}
    for(int c=0;c<3;c++) for(int k=0;k<4;k++){ int at=(t*3+c)*4+k; signed char*r=E+(t*3+c)*16+k*4; if(!S[k].kind){D[at]=9216;r[0]=r[1]=r[2]=0;r[3]=76;} else { double v=rint(S[k].Dv[c]*1024); D[at]=v<-32767?-32767:v>32767?32767:(short)v; if(S[k].kind==2){r[0]=r[1]=r[2]=0;r[3]=-127;} else { r[0]=(signed char)(-S[k].I[0]*127);r[1]=(signed char)(-S[k].I[1]*127);r[2]=(signed char)(-S[k].I[2]*127);r[3]=(signed char)(S[k].Up*127); } } } }
  free(head);free(next);free(gn);free(go);free(has);
}
/* which side of every triangle shows in a parallel view: bit 1 the side its winding faces, bit 2 the other */
void sides(int n,const float*T,const float*c,const float*r,const float*u,const float*d,float rad,int W,int H,unsigned char*hit,float*Z,int*I){
  int N=W*H; for(int i=0;i<N;i++){Z[i]=-1e30f;I[i]=-1;} float kx=W/(2*rad),ky=H/(2*rad);
  for(int t=0;t<n;t++){ const float*v=T+9*t; float x[3],y[3],z[3]; for(int k=0;k<3;k++){ float q0=v[3*k]-c[0],q1=v[3*k+1]-c[1],q2=v[3*k+2]-c[2]; x[k]=(q0*r[0]+q1*r[1]+q2*r[2])*kx+W*.5f-.5f; y[k]=-(q0*u[0]+q1*u[1]+q2*u[2])*ky+H*.5f-.5f; z[k]=q0*d[0]+q1*d[1]+q2*d[2]; }
    float lx=fminf(x[0],fminf(x[1],x[2])),hx=fmaxf(x[0],fmaxf(x[1],x[2])),ly=fminf(y[0],fminf(y[1],y[2])),hy=fmaxf(y[0],fmaxf(y[1],y[2])); int x0=(int)ceilf(lx),x1=(int)floorf(hx),y0=(int)ceilf(ly),y1=(int)floorf(hy); if(x0<0)x0=0; if(y0<0)y0=0; if(x1>W-1)x1=W-1; if(y1>H-1)y1=H-1; if(x0>x1||y0>y1)continue;
    float D=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0]); if(fabsf(D)<1e-9f)continue; float iD=1/D,a1=(y[2]-y[0])*iD,b1=-(x[2]-x[0])*iD,a2=-(y[1]-y[0])*iD,b2=(x[1]-x[0])*iD,dz1=z[1]-z[0],dz2=z[2]-z[0],zx=a1*dz1+a2*dz2;
    for(int j=y0;j<=y1;j++){ float w1=(x0-x[0])*a1+(j-y[0])*b1,w2=(x0-x[0])*a2+(j-y[0])*b2,zz=z[0]+w1*dz1+w2*dz2; float*Zr=Z+j*W; int*Ir=I+j*W; for(int i=x0;i<=x1;i++,w1+=a1,w2+=a2,zz+=zx) if(w1>=-1e-5f&&w2>=-1e-5f&&w1+w2<=1.00001f&&zz>Zr[i]){Zr[i]=zz;Ir[i]=t;} } }
  for(int i=0;i<N;i++) if(I[i]>=0){ const float*v=T+9*I[i]; float a[3],b[3]; for(int k=0;k<3;k++){a[k]=v[3+k]-v[k];b[k]=v[6+k]-v[k];} float q=(a[1]*b[2]-a[2]*b[1])*d[0]+(a[2]*b[0]-a[0]*b[2])*d[1]+(a[0]*b[1]-a[1]*b[0])*d[2]; hit[I[i]]|=q>0?1:2; }
}
