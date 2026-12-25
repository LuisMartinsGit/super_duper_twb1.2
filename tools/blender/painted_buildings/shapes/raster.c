/* depth-buffered id raster: tris n*9 floats (world), ids n, camera eye/r/u/f, s = focal in px, N px square; below-ground pixels are dropped */
#include <math.h>
#include <string.h>
void raster(const float*T,const unsigned char*id,int n,const float*c,float s,int N,unsigned char*out,float*zb){
  memset(out,0,N*N); memset(zb,0,sizeof(float)*N*N); const float*e=c,*r=c+3,*u=c+6,*f=c+9;
  for(int i=0;i<n;i++){ float X[3],Y[3],D[3],Z[3]; int ok=1; const float*t=T+9*i; if(t[2]<=0&&t[5]<=0&&t[8]<=0) continue;
    for(int k=0;k<3;k++){ float a=t[3*k]-e[0],b=t[3*k+1]-e[1],g=t[3*k+2]-e[2]; float d=a*f[0]+b*f[1]+g*f[2]; if(d<.1f){ok=0;break;} D[k]=1/d; X[k]=N*.5f+s*(a*r[0]+b*r[1]+g*r[2])/d; Y[k]=N*.5f-s*(a*u[0]+b*u[1]+g*u[2])/d; Z[k]=t[3*k+2]/d; }
    if(!ok) continue; float A=(X[1]-X[0])*(Y[2]-Y[0])-(X[2]-X[0])*(Y[1]-Y[0]); if(fabsf(A)<1e-9f) continue;
    int x0=(int)floorf(fminf(X[0],fminf(X[1],X[2]))),x1=(int)ceilf(fmaxf(X[0],fmaxf(X[1],X[2]))),y0=(int)floorf(fminf(Y[0],fminf(Y[1],Y[2]))),y1=(int)ceilf(fmaxf(Y[0],fmaxf(Y[1],Y[2])));
    if(x0<0)x0=0; if(y0<0)y0=0; if(x1>=N)x1=N-1; if(y1>=N)y1=N-1;
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){ float px=x+.5f,py=y+.5f; float w0=((X[1]-px)*(Y[2]-py)-(X[2]-px)*(Y[1]-py))/A,w1=((X[2]-px)*(Y[0]-py)-(X[0]-px)*(Y[2]-py))/A,w2=1-w0-w1;
      if(w0<-1e-4f||w1<-1e-4f||w2<-1e-4f) continue; float d=w0*D[0]+w1*D[1]+w2*D[2]; if(d<=zb[y*N+x]) continue; if((w0*Z[0]+w1*Z[1]+w2*Z[2])/d<0) continue; zb[y*N+x]=d; out[y*N+x]=id[i]; } }
}
