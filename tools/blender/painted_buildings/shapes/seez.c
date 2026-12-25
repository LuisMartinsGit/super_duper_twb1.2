/* which triangles stand in front in a parallel view, the same pixel centres the rays used before, by a depth picture instead of rays */
#include <math.h>
#include <string.h>
void zsee(int n,const float*T,const float*c,const float*r,const float*u,const float*d,float rad,int W,int H,unsigned char*hit,float*Z,int*I){
  int N=W*H; for(int i=0;i<N;i++){Z[i]=-1e30f;I[i]=-1;}
  float kx=W/(2*rad),ky=H/(2*rad);
  for(int t=0;t<n;t++){ const float*v=T+9*t; float x[3],y[3],z[3];
    for(int k=0;k<3;k++){ float q0=v[3*k]-c[0],q1=v[3*k+1]-c[1],q2=v[3*k+2]-c[2]; x[k]=(q0*r[0]+q1*r[1]+q2*r[2])*kx+W*.5f-.5f; y[k]=-(q0*u[0]+q1*u[1]+q2*u[2])*ky+H*.5f-.5f; z[k]=q0*d[0]+q1*d[1]+q2*d[2]; }
    float lx=fminf(x[0],fminf(x[1],x[2])),hx=fmaxf(x[0],fmaxf(x[1],x[2])),ly=fminf(y[0],fminf(y[1],y[2])),hy=fmaxf(y[0],fmaxf(y[1],y[2]));
    int x0=(int)ceilf(lx),x1=(int)floorf(hx),y0=(int)ceilf(ly),y1=(int)floorf(hy); if(x0<0)x0=0; if(y0<0)y0=0; if(x1>W-1)x1=W-1; if(y1>H-1)y1=H-1; if(x0>x1||y0>y1)continue;
    float D=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0]); if(fabsf(D)<1e-9f)continue; float iD=1/D;
    float a1=(y[2]-y[0])*iD,b1=-(x[2]-x[0])*iD,a2=-(y[1]-y[0])*iD,b2=(x[1]-x[0])*iD, dz1=z[1]-z[0],dz2=z[2]-z[0], zx=a1*dz1+a2*dz2;
    for(int j=y0;j<=y1;j++){ float w1=(x0-x[0])*a1+(j-y[0])*b1,w2=(x0-x[0])*a2+(j-y[0])*b2,zz=z[0]+w1*dz1+w2*dz2; float*Zr=Z+j*W; int*Ir=I+j*W;
      for(int i=x0;i<=x1;i++,w1+=a1,w2+=a2,zz+=zx) if(w1>=-1e-5f&&w2>=-1e-5f&&w1+w2<=1.00001f&&zz>Zr[i]){Zr[i]=zz;Ir[i]=t;} } }
  for(int i=0;i<N;i++) if(I[i]>=0) hit[I[i]]=1;
}
