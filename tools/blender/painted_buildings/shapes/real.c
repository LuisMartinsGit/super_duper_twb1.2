/* The game's plain look: flat albedo from its own tiling textures, URP-style light, a little sheen on metal. No brushwork, no painted edges. */
#include "paint.c"
typedef struct { const float*T,*N,*UV,*AO,*TI,*EM,*MR; const int*TX; const float*tex; const long*moff; int S,levels; const float*met; const float*gt; int gs; float gtile; const float*gm; const float*lamps; int nl; float sun[3],sc[3],shadow,sky[3],equ[3],gnd[3]; float spec; int mode; const float*GAO; const float*fx; int nfx; const float*fl; const long*foff; int fs,flv; float gx,gy,g0; } Rc;
static void texl(const Rc*c,int k,float u,float v,float lod,float*o){
  long base=(long)k*c->moff[c->levels]; lod=mn(mx(lod,0),(float)(c->levels-1)); int l0=(int)lod; float f=lod-l0; int l1=l0+1<c->levels?l0+1:l0; float a[3],b[3];
  for(int q=0;q<3;q++){ int s=c->S>>l0; a[q]=bil(c->tex+base+c->moff[l0]+(long)q*s*s,s,u,v); s=c->S>>l1; b[q]=f>0?bil(c->tex+base+c->moff[l1]+(long)q*s*s,s,u,v):a[q]; o[q]=a[q]*(1-f)+b[q]*f; }
}
static void flame(const Rc*c,int fr,float u,float v,float lod,float*o){   /* one of sixteen pictures, 4 x 4; v grows upwards */
  lod=mn(mx(lod,0),(float)(c->flv-1)); int l=(int)(lod+.5f),s=c->fs>>l,F=s/4; const float*a=c->fl+c->foff[l]; float x=mn(mx(u*F-.5f,0),F-1.001f),y=mn(mx((1-v)*F-.5f,0),F-1.001f); int X=(int)x,Y=(int)y; float p=x-X,q=y-Y; X+=(fr&3)*F; Y+=(fr>>2)*F; long k=(long)s*s;
  for(int i=0;i<3;i++){const float*b=a+i*k+(long)Y*s+X; o[i]=(b[0]*(1-p)+b[1]*p)*(1-q)+(b[s]*(1-p)+b[s+1]*p)*q;}
}
void real(const Rc*c,const float*cam,float tanv,int W,int H,int ns,float*rgb,float*z,int*pid,const int*P,float*cov){
  const float*eye=cam,*r=cam+3,*u=cam+6,*f=cam+9; int tot=ns*ns,mid=tot/2; float pix=2*tanv/H;
  float fU[3]={u[0]*.45f,u[1]*.45f,u[2]*.45f+.55f},fl_=1/sqrtf(dot(fU,fU)),fN[3]; for(int q=0;q<3;q++)fU[q]*=fl_; fN[0]=r[1]*fU[2]-r[2]*fU[1];fN[1]=r[2]*fU[0]-r[0]*fU[2];fN[2]=r[0]*fU[1]-r[1]*fU[0];
  float gn[3]={-c->gx,-c->gy,1},gl_=1/sqrtf(dot(gn,gn)); for(int q=0;q<3;q++)gn[q]*=gl_;
  #pragma omp parallel for schedule(dynamic,4)
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){ uint32_t s=(y*9781u+x*6271u)*2654435761u+13; float C[3]={0,0,0},CO=0; int i=y*W+x; z[i]=1e4;pid[i]=-1;
    for(int k=0;k<tot;k++){ float px=(x+((k%ns)+.5f)/ns)/W*2-1,py=1-(y+((k/ns)+.5f)/ns)/H*2; px*=tanv*W/H;py*=tanv; float d[3];for(int q=0;q<3;q++)d[q]=f[q]+r[q]*px+u[q]*py; float l=1/sqrtf(dot(d,d));for(int q=0;q<3;q++)d[q]*=l;
      int t=-1;float bu=0,bv=0,T=trace(eye,d,1e4f,0,&t,&bu,&bv),gd=d[2]-c->gx*d[0]-c->gy*d[1],g=gd<-1e-6f?-(eye[2]-c->gx*eye[0]-c->gy*eye[1]-c->g0)/gd:1e30f; if(g<T){T=g;t=-2;} if(T>9e3f)continue;
      float p[3],n[3];for(int q=0;q<3;q++)p[q]=eye[q]+d[q]*T; float alb[3],em[3]={0,0,0},ao=1,sm=.12f,me=0;
      if(t==-2){ for(int q=0;q<3;q++)n[q]=gn[q]; int G=c->gs;float uu=p[0]/c->gtile,vv=p[1]/c->gtile;for(int q=0;q<3;q++)alb[q]=bil(c->gt+q*G*G,G,uu,vv)*c->gm[q]; sm=.05f; if(c->GAO){ float gx=(p[0]+16)*8-.5f,gy=(p[1]+16)*8-.5f; if(gx>=0&&gy>=0&&gx<255&&gy<255){int X=(int)gx,Y=(int)gy;float a=gx-X,b=gy-Y;const float*A=c->GAO; ao=(A[Y*256+X]*(1-a)+A[Y*256+X+1]*a)*(1-b)+(A[Y*256+256+X]*(1-a)+A[Y*256+257+X]*a)*b;} } }
      else{ float w[3]={1-bu-bv,bu,bv};const float*N=c->N+9*t,*A=c->AO+3*t,*uv=c->UV+6*t;for(int q=0;q<3;q++)n[q]=w[0]*N[q]+w[1]*N[3+q]+w[2]*N[6+q];float m=1/sqrtf(dot(n,n)+1e-12f);for(int q=0;q<3;q++)n[q]*=m; if(dot(n,d)>0)for(int q=0;q<3;q++)n[q]=-n[q];
        ao=.16f+.84f*(w[0]*A[0]+w[1]*A[1]+w[2]*A[2]); sm=c->MR[2*t]; me=c->MR[2*t+1]; int k2=c->TX[t]; const float*ti=c->TI+3*t; for(int q=0;q<3;q++){alb[q]=ti[q];em[q]=c->EM[3*t+q];}
        if(k2>=0){ float U=w[0]*uv[0]+w[1]*uv[2]+w[2]*uv[4],V=w[0]*uv[1]+w[1]*uv[3]+w[2]*uv[5],o[3]; float foot=pix*T/mx(.25f,fabsf(dot(n,d)))/ns*1.4f/c->met[2*k2]*c->S; texl(c,k2,U,V,foot>1?log2f(foot):0,o); for(int q=0;q<3;q++)alb[q]*=o[q]; if(me<-1.5f)for(int q=0;q<3;q++)em[q]*=o[q]; } if(me<-1.5f){me=0; float g=.72f+.34f*ao;for(int q=0;q<3;q++)em[q]*=g;} else if(c->MR[2*t+1]<-.5f){float nv=fabsf(dot(n,d)),g=.30f+.95f*nv*nv*nv;for(int q=0;q<3;q++)em[q]*=g+(q<2?.5f*nv*nv*nv*nv:0);me=0;} else if(em[0]+em[1]+em[2]>0){float g=.50f+.62f*mn(1,ao*1.25f);for(int q=0;q<3;q++)em[q]*=g;} CO+=1; }
      float S[3]={0,0,0}; float nl=mx(0,dot(n,c->sun)),vis=1; if(nl>0){float o[3];for(int q=0;q<3;q++)o[q]=p[q]+n[q]*.012f; float sd[3];for(int q=0;q<3;q++)sd[q]=c->sun[q]+(rf(&s)-.5f)*.03f; int a;float b1,b2; if(trace(o,sd,60,1,&a,&b1,&b2)<1e29f)vis=0;}
      float sl=nl*(1-c->shadow*(1-vis)),up=mx(n[2],0),dn=mx(-n[2],0); float L[3];for(int q=0;q<3;q++)L[q]=c->sc[q]*sl*(1-.25f*(1-ao))+(c->equ[q]+(c->sky[q]-c->equ[q])*up+(c->gnd[q]-c->equ[q])*dn)*ao;
      for(int j=0;j<c->nl;j++){const float*lp=c->lamps+7*j;float v[3]={lp[0]-p[0],lp[1]-p[1],lp[2]-p[2]},d2=dot(v,v),R=lp[6];if(d2>R*R)continue;float di=sqrtf(d2)+1e-5f,c1=mx(0,dot(v,n)/di);float win=d2/(R*R);win=1-win*win;win*=win;float a=c1*win/mx(d2,.08f);for(int q=0;q<3;q++)L[q]+=lp[3+q]*a;}
      float ro=1-sm; ro*=ro; if(ro<.02f)ro=.02f; float h[3];for(int q=0;q<3;q++)h[q]=c->sun[q]-d[q];float hl=1/sqrtf(dot(h,h)+1e-9f);for(int q=0;q<3;q++)h[q]*=hl; float nh=mx(0,dot(n,h)),lh=mx(.1f,dot(c->sun,h)),dd=nh*nh*(ro*ro-1)+1.00001f,D=ro*ro/(dd*dd*mx(.1f,lh*lh)*(ro*4+2)); float sun=D*nl*vis;                /* URP's direct specular */
      float rv[3],nd=-dot(n,d);for(int q=0;q<3;q++)rv[q]=d[q]+2*nd*n[q]; float ez=mn(mx(rv[2],-1),1),fr=powf(1-mx(nd,0),4),occ=ao*ao; float env[3]; for(int q=0;q<3;q++){float a=ez>0?c->equ[q]*1.5f+(c->sky[q]*1.35f-c->equ[q]*1.5f)*ez:c->equ[q]*1.5f+(c->gnd[q]*.8f-c->equ[q]*1.5f)*mn(1,-ez*3);env[q]=a;}
      for(int q=0;q<3;q++){ float F0=.04f+(alb[q]-.04f)*me,df=alb[q]*(1-me)*.96f; float gr=mn(1,sm+.04f+me*.6f); S[q]=df*L[q]+c->spec*(F0*sun*c->sc[q]+env[q]*occ*(F0+(gr-F0)*fr*sm)/(ro*ro+1)*(me>.01f?1:sm*sm*2.0f))+em[q]+(me>.01f?alb[q]*me*.10f*L[q]:0); }
      for(int j=0;j<c->nfx;j++){const float*e=c->fx+8*j; float v[3]={e[0]-eye[0],e[1]-eye[1],e[2]-eye[2]},dn_=dot(d,fN),t2=dot(v,fN)/dn_; if(!(t2>0)||t2>=T)continue; float h2[3];for(int q=0;q<3;q++)h2[q]=d[q]*t2-v[q]; float a=dot(h2,r)/e[3]*e[6]+.5f,b=dot(h2,fU)/e[4]; if(a<0||a>1||b<0||b>1)continue; float o[3],foot=pix*t2/ns*1.3f/e[3]*(c->fs/4); flame(c,(int)e[5],a,b,foot>1?log2f(foot):0,o); float so=mn(1,(T-t2)/.30f),al=mn(1,mx(o[0],mx(o[1],o[2]))*1.25f)*.72f*so; for(int q=0;q<3;q++)S[q]=S[q]*(1-al)+o[q]*e[7]*so; }
      for(int q=0;q<3;q++)C[q]+=S[q];
      if(k==mid){z[i]=T*dot(d,f);pid[i]=t>=0?P[t]:-2;} }
    for(int q=0;q<3;q++)rgb[3*i+q]=C[q]/tot; cov[i]=CO/tot; }
}
/* contact shade on the ground, 256 x 256 over 32 m */
void groundao(int ns,float R,float*out,float gx,float gy,float g0){ float nn[3]={-gx,-gy,1},l=1/sqrtf(dot(nn,nn)); for(int q=0;q<3;q++)nn[q]*=l; float t1[3]={nn[2],0,-nn[0]},m=1/sqrtf(dot(t1,t1)); for(int q=0;q<3;q++)t1[q]*=m; float t2[3]={nn[1]*t1[2]-nn[2]*t1[1],nn[2]*t1[0]-nn[0]*t1[2],nn[0]*t1[1]-nn[1]*t1[0]};
  #pragma omp parallel for schedule(dynamic,2)
  for(int y=0;y<256;y++)for(int x=0;x<256;x++){ uint32_t s=(y*256+x)*2654435761u+977; float X=(x+.5f)/8-16,Y=(y+.5f)/8-16,o[3]={X,Y,gx*X+gy*Y+g0+.01f},oc=0,r0=rf(&s); for(int j=0;j<ns;j++){ float u=(j+rf(&s))/ns,ph=6.2831853f*(j*.61803399f+r0),r=sqrtf(u); float d[3];for(int q=0;q<3;q++)d[q]=t1[q]*r*cosf(ph)+t2[q]*r*sinf(ph)+nn[q]*sqrtf(1-u); int ti;float a,b; float t=trace(o,d,R,0,&ti,&a,&b); if(t<R)oc+=1-t/R; } out[y*256+x]=1-oc/ns; }
}
