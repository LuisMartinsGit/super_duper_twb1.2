/* The game's plain look with weather, soot, smoke and a ground decal on top. Clear weather gives exactly the picture real.c gives. */
#include "real.c"
typedef struct { int kind; float cov,cc[3],csm,lo,hi,lip,wet,pud,film,gr,gh,gc[3],plm,pl[3],fade,fog,fc[3],fogn,soft,heat; const float*nz; int ns; const float*zm; int zs; float zw; const float*wm; const float*so; const float*dc; int ds; float dw,da; const float*sm; int ss; float gcov; float pudg; float coat,ctc[3]; } Wx;
static inline float n1(const Wx*w,float u,float v){return bil(w->nz,w->ns,u,v);}
static inline float zat(const Wx*w,float x,float y){int X=(int)((x+w->zw)/(2*w->zw)*w->zs),Y=(int)((y+w->zw)/(2*w->zw)*w->zs); if(X<0||Y<0||X>=w->zs||Y>=w->zs)return -9; return w->zm[Y*w->zs+X];}
/* how much of the sky a point sees straight up: 1 open, 0 under a roof */
static float sky9(const Wx*w,float x,float y,float z,float r,float eps){float s=0; for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)s+=z+eps>=zat(w,x+i*r,y+j*r); return s/9;}
void heights(int n,float half,float*out){
  #pragma omp parallel for schedule(dynamic,8)
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){ float o[3]={((x+.5f)/n*2-1)*half+1.3e-4f,((y+.5f)/n*2-1)*half+2.1e-4f,40},d[3]={0,0,-1}; int t;float a,b; float T=trace(o,d,60,0,&t,&a,&b); out[y*n+x]=T<1e29f?40-T:-9; } }
/* the same, seen from a given height only: what lies under a roof */
void heights2(int n,float cx,float cy,float half,float z0,float*out){
  #pragma omp parallel for schedule(dynamic,8)
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){ float o[3]={cx+((x+.5f)/n*2-1)*half+1.3e-4f,cy+((y+.5f)/n*2-1)*half+2.1e-4f,z0},d[3]={0,0,-1}; int t;float a,b; float T=trace(o,d,60,0,&t,&a,&b); out[y*n+x]=T<1e29f?z0-T:0; } }
static inline float lum(const float*c){return .2126729f*c[0]+.7151522f*c[1]+.072175f*c[2];}
/* weather on a surface: alb, em, smoothness, metal and normal change in place. wm = cover, wet, leaf, cloth */
static void wear_(const Wx*w,const float*p,float*n,float*alb,float*em,float*sm,float*me,const float*wm,int land,float warm){
  float cov=wm[0],wet=wm[1]; float nn=.65f*n1(w,p[0]/2.9f,p[1]/2.9f)+.35f*n1(w,p[0]/.61f,p[1]/.61f),L;
  if(wm[2]>0&&w->plm>0){L=lum(alb);float k=w->plm*wm[2];for(int q=0;q<3;q++)alb[q]=alb[q]*(1-k)+L*w->pl[q]*k;}
  if(wm[3]>0&&w->fade>0){L=lum(alb);for(int q=0;q<3;q++)alb[q]=alb[q]*(1-w->fade)+(L*.8f+.05f*w->cc[q])*w->fade;}
  if(w->film>0&&cov>0&&!land){float k=w->film*mn(1,cov*1.3f)*(.55f+.9f*nn);for(int q=0;q<3;q++)alb[q]=alb[q]*(1-k)+w->cc[q]*k;}
  float hl=sqrtf(n[0]*n[0]+n[1]*n[1])+1e-6f,ox=n[0]/hl,oy=n[1]/hl,side=mn(1,hl*1.6f);
  float out=sky9(w,p[0]+ox*side*.16f,p[1]+oy*side*.16f,p[2],.05f,.10f);
  if(w->wet>0&&wet>0){ float st=n1(w,(p[0]*oy-p[1]*ox)*.55f+p[0]*.05f,p[2]*.07f),k=w->wet*wet*(.30f+.70f*out)*(.70f+.60f*(n[2]>.6f?nn:st)); k=mn(k,1); float dk=1-.50f*k*mn(1,wm[1]); L=lum(alb); for(int q=0;q<3;q++)alb[q]=mx(0,(L+(alb[q]-L)*(1+.22f*k))*dk); *sm=mx(*sm,*sm+((land?.42f:.80f)-*sm)*k*(n[2]>.6f?1.f:.72f));
    if(w->pud>0&&n[2]>.93f&&out>.5f){ float a=land?w->pudg:w->pud,q0=land?.86f*n1(w,p[0]/17.f+.31f,p[1]/17.f+.17f)+.14f*nn:nn,z=(1-sst(a*(land?.80f:.86f),a*(land?1.10f:1.06f),q0))*(land?.82f:.9f); for(int q=0;q<3;q++)alb[q]*=1-.62f*z; *sm=*sm+(.965f-*sm)*z; if(z>.5f){n[0]*=1-z;n[1]*=1-z;n[2]=1;} } }
  if(w->cov>0&&cov>0){ float sl=wm[2]>.5f?mx(.55f,sst(w->lo,w->hi,n[2])):sst(w->lo,w->hi,n[2]),m=0,up=0; float amt=land?w->gcov:w->cov;
    if(sl>0){float e=sky9(w,p[0],p[1],p[2],.05f,.12f); m=land?.86f*sst(-.10f,.62f,amt*1.30f-nn*.95f):sst(0,.20f,amt*mn(1,cov)*e*sl*1.30f-nn*1.02f);}
    if(n[2]<.55f&&w->lip>0&&!land){ float zt=zat(w,p[0]-ox*.035f,p[1]-oy*.035f),d=zt-p[2],l=w->lip*mn(1,cov)*(.45f+1.1f*n1(w,(p[0]*oy-p[1]*ox)/.9f+.13f*p[2],p[2]*.12f+.5f)); if(d<l&&d>-.10f){float t=mx(0,d)/l; m=mx(m,1-sst(.86f,1,t)); up=1-t;} }
    m*=1-mn(1,warm*w->heat);
    if(m>0){float k=.90f+.16f*n1(w,p[0]/.43f+.2f,p[1]/.43f+p[2]*.7f);for(int q=0;q<3;q++){alb[q]=alb[q]*(1-m)+w->cc[q]*k*m;em[q]*=1-m;} *sm=*sm*(1-m)+w->csm*m; if(*me>-.4f)*me*=1-m; if(up>0){n[0]*=1-.75f*up*m;n[1]*=1-.75f*up*m;n[2]+=(1-n[2])*.75f*up*m; float l=1/sqrtf(dot(n,n));for(int q=0;q<3;q++)n[q]*=l;}} }
  if(w->gr>0&&!land&&p[2]<w->gh*1.6f&&cov>0){ float k=w->gr*sst(w->gh*(.55f+.9f*nn),.02f,p[2]-.10f*n1(w,(p[0]+p[1])/.7f,p[2]/.7f)); for(int q=0;q<3;q++)alb[q]=alb[q]*(1-k)+w->gc[q]*k; *sm=*sm*(1-k)+.05f*k; if(*me>-.4f)*me*=1-k; }
}
void real6(const Rc*c,const Wx*w,const float*cam,float tanv,int W,int H,int ns,float*rgb,float*z,int*pid,const int*P,float*cov,const float*FX,int nf){
  const float*eye=cam,*r=cam+3,*u=cam+6,*f=cam+9; int tot=ns*ns,mid=tot/2; float pix=2*tanv/H;
  float fU[3]={u[0]*.45f,u[1]*.45f,u[2]*.45f+.55f},fl_=1/sqrtf(dot(fU,fU)),fN[3]; for(int q=0;q<3;q++)fU[q]*=fl_; fN[0]=r[1]*fU[2]-r[2]*fU[1];fN[1]=r[2]*fU[0]-r[0]*fU[2];fN[2]=r[0]*fU[1]-r[1]*fU[0];
  float gn[3]={-c->gx,-c->gy,1},gl_=1/sqrtf(dot(gn,gn)); for(int q=0;q<3;q++)gn[q]*=gl_;
  /* soft cards, far to near: x y z w h frame mirror gain | kind alpha shade turn.  kind 0 flame (stands on its point), 1 smoke or dust (centred) */
  float*bx=malloc(16L*(nf+1)); for(int j=0;j<nf;j++){const float*e=FX+12*j; float v[3]={e[0]-eye[0],e[1]-eye[1],e[2]-eye[2]},d=dot(v,f),R=mx(e[3],e[4])*1.25f; if(d<.2f){bx[4*j]=1;bx[4*j+1]=0;continue;} float X=(dot(v,r)/d/(tanv*W/H)*.5f+.5f)*W,Y=(.5f-dot(v,u)/d/tanv*.5f)*H,S=R/d/tanv*.5f*H+2; bx[4*j]=X-S;bx[4*j+1]=X+S;bx[4*j+2]=Y-S;bx[4*j+3]=Y+S; }
  #pragma omp parallel for schedule(dynamic,4)
  for(int y=0;y<H;y++){ int*row=malloc(sizeof(int)*(nf+1)),nr=0; for(int j=0;j<nf;j++)if(bx[4*j]<bx[4*j+1]&&y+1>=bx[4*j+2]&&y<=bx[4*j+3])row[nr++]=j;
   for(int x=0;x<W;x++){ uint32_t s=(y*9781u+x*6271u)*2654435761u+13; float C[3]={0,0,0},CO=0; int i=y*W+x; z[i]=1e4;pid[i]=-1; int px_[256],np=0; for(int j=0;j<nr&&np<256;j++){int k=row[j];if(x+1>=bx[4*k]&&x<=bx[4*k+1])px_[np++]=k;}
    for(int k=0;k<tot;k++){ float px=(x+((k%ns)+.5f)/ns)/W*2-1,py=1-(y+((k/ns)+.5f)/ns)/H*2; px*=tanv*W/H;py*=tanv; float d[3];for(int q=0;q<3;q++)d[q]=f[q]+r[q]*px+u[q]*py; float l=1/sqrtf(dot(d,d));for(int q=0;q<3;q++)d[q]*=l;
      int t=-1;float bu=0,bv=0,T=trace(eye,d,1e4f,0,&t,&bu,&bv),gd=d[2]-c->gx*d[0]-c->gy*d[1],g=gd<-1e-6f?-(eye[2]-c->gx*eye[0]-c->gy*eye[1]-c->g0)/gd:1e30f; if(g<T){T=g;t=-2;} if(T>9e3f)continue;
      float p[3],n[3];for(int q=0;q<3;q++)p[q]=eye[q]+d[q]*T; float alb[3],em[3]={0,0,0},ao=1,sm=.12f,me=0,wm[4]={1,1,0,0}; int own=0; float warm=0;
      if(w->heat>0)for(int j=0;j<c->nl;j++){const float*lp=c->lamps+7*j;float v[3]={lp[0]-p[0],lp[1]-p[1],lp[2]-p[2]},R=.40f+.034f*sqrtf(mx(lp[3],mx(lp[4],lp[5]))*79);warm=mx(warm,1-sst(R*.45f,R,sqrtf(dot(v,v))));}
      if(t==-2){ for(int q=0;q<3;q++)n[q]=gn[q]; int G=c->gs;float uu=p[0]/c->gtile,vv=p[1]/c->gtile;for(int q=0;q<3;q++)alb[q]=bil(c->gt+q*G*G,G,uu,vv)*c->gm[q]; sm=.05f; if(c->GAO){ float gx=(p[0]+16)*8-.5f,gy=(p[1]+16)*8-.5f; if(gx>=0&&gy>=0&&gx<255&&gy<255){int X=(int)gx,Y=(int)gy;float a=gx-X,b=gy-Y;const float*A=c->GAO; ao=(A[Y*256+X]*(1-a)+A[Y*256+X+1]*a)*(1-b)+(A[Y*256+256+X]*(1-a)+A[Y*256+257+X]*a)*b;} }
        float da=0,dr[4]={0,0,0,0}; if(w->dc&&fabsf(p[0])<w->dw*.998f&&fabsf(p[1])<w->dw*.998f){int D=w->ds;float X=(p[0]/w->dw*.5f+.5f)*D-.5f,Y=(.5f-p[1]/w->dw*.5f)*D-.5f;X=mn(mx(X,0),D-1.001f);Y=mn(mx(Y,0),D-1.001f);int a=(int)X,b=(int)Y;float s_=X-a,t_=Y-b;const float*q0=w->dc+4*((long)b*D+a);for(int q=0;q<4;q++)dr[q]=(q0[q]*(1-s_)+q0[4+q]*s_)*(1-t_)+(q0[4L*D+q]*(1-s_)+q0[4L*D+4+q]*s_)*t_;da=dr[3]*w->da;}
        if(w->kind){float pn[3]={p[0],p[1],p[2]};wear_(w,pn,n,alb,em,&sm,&me,wm,1,warm);} if(da>0){for(int q=0;q<3;q++)alb[q]=alb[q]*(1-da)+dr[q]*da; if(w->kind!=1)sm=sm*(1-da)+.06f*da;} }
      else{ float b3[3]={1-bu-bv,bu,bv};const float*N=c->N+9*t,*A=c->AO+3*t,*uv=c->UV+6*t;for(int q=0;q<3;q++)n[q]=b3[0]*N[q]+b3[1]*N[3+q]+b3[2]*N[6+q];float m=1/sqrtf(dot(n,n)+1e-12f);for(int q=0;q<3;q++)n[q]*=m; if(dot(n,d)>0)for(int q=0;q<3;q++)n[q]=-n[q];
        ao=.16f+.84f*(b3[0]*A[0]+b3[1]*A[1]+b3[2]*A[2]); sm=c->MR[2*t]; me=c->MR[2*t+1]; int k2=c->TX[t]; const float*ti=c->TI+3*t; for(int q=0;q<3;q++){alb[q]=ti[q];em[q]=c->EM[3*t+q];}
        if(k2>=0){ float U=b3[0]*uv[0]+b3[1]*uv[2]+b3[2]*uv[4],V=b3[0]*uv[1]+b3[1]*uv[3]+b3[2]*uv[5],o[3]; float foot=pix*T/mx(.25f,fabsf(dot(n,d)))/ns*1.4f/c->met[2*k2]*c->S; texl(c,k2,U,V,foot>1?log2f(foot):0,o); for(int q=0;q<3;q++)alb[q]*=o[q]; if(me<-1.5f)for(int q=0;q<3;q++)em[q]*=o[q]; }
        if(w->so){const float*S0=w->so+3*t;float so=b3[0]*S0[0]+b3[1]*S0[1]+b3[2]*S0[2]; if(so>.003f){float nz=.6f*n1(w,(p[0]+.4f*p[1])/1.3f,(p[2]+.5f*p[1])/1.3f)+.4f*n1(w,(p[0]-.6f*p[1])/.33f,(p[2]-.4f*p[1])/.33f);so=sst(.08f,.92f,so*1.45f-.55f*nz*(1.2f-so));for(int q=0;q<3;q++){alb[q]=alb[q]*(1-so)+(.012f+.004f*(q==0))*so; if(me>-1.5f)em[q]*=1-so;} sm*=1-.6f*so; if(me>-.4f)me*=1-.8f*so;}}
        if(w->coat>0&&w->wm[4*t]>0){float a=.62f*n1(w,p[0]/1.7f+.1f*p[2],p[1]/1.7f)+.38f*n1(w,(p[0]+p[2])/.39f,(p[1]-p[2])/.39f),kc=mn(.92f,w->coat*(w->wm[4*t+3]>.5f?.55f:1.f)*(.34f+.66f*mx(0,n[2]))*(.35f+1.15f*a));for(int q=0;q<3;q++)alb[q]=alb[q]*(1-kc)+w->ctc[q]*kc;sm*=1-.7f*kc;if(me>-.4f)me*=1-.8f*kc;}
        if(w->kind){for(int q=0;q<4;q++)wm[q]=w->wm[4*t+q]; if(wm[0]>0||wm[1]>0)wear_(w,p,n,alb,em,&sm,&me,wm,0,warm);}
        if(me<-1.5f){me=0; float g=.72f+.34f*ao;for(int q=0;q<3;q++)em[q]*=g;} else if(c->MR[2*t+1]<-.5f){float nv=fabsf(dot(n,d)),g=.30f+.95f*nv*nv*nv;for(int q=0;q<3;q++)em[q]*=g+(q<2?.5f*nv*nv*nv*nv:0);me=0;} else if(em[0]+em[1]+em[2]>0){float g=.50f+.62f*mn(1,ao*1.25f);for(int q=0;q<3;q++)em[q]*=g;} CO+=1; }
      float S[3]={0,0,0}; float nl=mx(0,dot(n,c->sun)),vis=1; if(nl>0){float o[3];for(int q=0;q<3;q++)o[q]=p[q]+n[q]*.012f; float sd[3];for(int q=0;q<3;q++)sd[q]=c->sun[q]+(rf(&s)-.5f)*w->soft; int a;float b1,b2; if(trace(o,sd,60,1,&a,&b1,&b2)<1e29f)vis=0;}
      float sl=nl*(1-c->shadow*(1-vis)),up=mx(n[2],0),dn=mx(-n[2],0); float L[3];for(int q=0;q<3;q++)L[q]=c->sc[q]*sl*(1-.25f*(1-ao))+(c->equ[q]+(c->sky[q]-c->equ[q])*up+(c->gnd[q]-c->equ[q])*dn)*ao;
      for(int j=0;j<c->nl;j++){const float*lp=c->lamps+7*j;float v[3]={lp[0]-p[0],lp[1]-p[1],lp[2]-p[2]},d2=dot(v,v),R=lp[6];if(d2>R*R)continue;float di=sqrtf(d2)+1e-5f,c1=mx(0,dot(v,n)/di);float win=d2/(R*R);win=1-win*win;win*=win;float a=c1*win/mx(d2,.08f);for(int q=0;q<3;q++)L[q]+=lp[3+q]*a;}
      float ro=1-sm; ro*=ro; if(ro<.02f)ro=.02f; float h[3];for(int q=0;q<3;q++)h[q]=c->sun[q]-d[q];float hl=1/sqrtf(dot(h,h)+1e-9f);for(int q=0;q<3;q++)h[q]*=hl; float nh=mx(0,dot(n,h)),lh=mx(.1f,dot(c->sun,h)),dd=nh*nh*(ro*ro-1)+1.00001f,D=ro*ro/(dd*dd*mx(.1f,lh*lh)*(ro*4+2)); float sun=D*nl*vis; if(w->kind==1)sun=mn(sun,3.f);
      float rv[3],nd=-dot(n,d);for(int q=0;q<3;q++)rv[q]=d[q]+2*nd*n[q]; float ez=mn(mx(rv[2],-1),1),fr=powf(1-mx(nd,0),4),occ=ao*ao; float env[3]; for(int q=0;q<3;q++){float a=ez>0?c->equ[q]*1.5f+(c->sky[q]*1.35f-c->equ[q]*1.5f)*ez:c->equ[q]*1.5f+(c->gnd[q]*.8f-c->equ[q]*1.5f)*mn(1,-ez*3);env[q]=a;}
      float wetk=w->kind==1&&me<=.01f?(t==-2?1.0f:1.6f)*sst(.45f,.95f,sm):0;                                                   /* a wet face mirrors a grey sky more than a dry one */
      for(int q=0;q<3;q++){ float F0=.04f+(alb[q]-.04f)*me,df=alb[q]*(1-me)*.96f; float gr=mn(1,sm+.04f+me*.6f); S[q]=df*L[q]+c->spec*(F0*sun*c->sc[q]+env[q]*occ*(F0+(gr-F0)*fr*sm)/(ro*ro+1)*(me>.01f?1:sm*sm*2.0f+wetk))+em[q]+(me>.01f?alb[q]*me*.10f*L[q]:0); }
      if(w->fog>0){ float fz=mx(0,T-w->fogn*0-20.f)*w->fog*(.35f+.65f*expf(-mx(0,p[2])/4.5f)); if(w->fogn>0){float a=n1(w,(p[0]*.8f+p[1]*.6f)/26.f+.1f*p[2]/3,(p[1]*.8f-p[0]*.6f)/5.5f);fz*=1+w->fogn*(a-.5f)*2.6f;} float a=1-expf(-mx(0,fz)); for(int q=0;q<3;q++)S[q]=S[q]*(1-a)+w->fc[q]*a; }
      for(int m=0;m<np;m++){const float*e=FX+12*px_[m]; int smoke=e[8]>.5f; const float*UU=smoke?u:fU,*NN=smoke?f:fN; float v[3]={e[0]-eye[0],e[1]-eye[1],e[2]-eye[2]},dn_=dot(d,NN),t2=dot(v,NN)/dn_; float t3=smoke?t2-.30f*e[3]:t2; if(!(t2>0)||t3>=T)continue; float h2[3];for(int q=0;q<3;q++)h2[q]=d[q]*t2-v[q];
        if(!smoke){ float a=dot(h2,r)/e[3]*e[6]+.5f,b=dot(h2,fU)/e[4]; if(a<0||a>1||b<0||b>1)continue; float o[3],foot=pix*t2/ns*1.3f/e[3]*(c->fs/4); flame(c,(int)e[5],a,b,foot>1?log2f(foot):0,o); float so=mn(1,(T-t2)/.30f),al=mn(1,mx(o[0],mx(o[1],o[2]))*1.25f)*.72f*so*e[9]; for(int q=0;q<3;q++)S[q]=S[q]*(1-al)+o[q]*e[7]*so*e[9]; }
        else { float a=dot(h2,r)/e[3],b=dot(h2,u)/e[4],ca=cosf(e[11]),sa=sinf(e[11]); float a2=(a*ca-b*sa)*e[6]+.5f,b2=a*sa+b*ca+.5f; if(a2<0||a2>1||b2<0||b2>1)continue; int fr_=(int)e[5]&15,F=w->ss/4; float X=mn(mx(a2*F-.5f,0),F-1.001f),Y=mn(mx((1-b2)*F-.5f,0),F-1.001f); int x0=(int)X,y0=(int)Y;float s1=X-x0,t1=Y-y0; const float*o=w->sm+2*(((long)y0+(fr_>>2)*F)*w->ss+x0+(fr_&3)*F); float de=0,sh=0; de=(o[0]*(1-s1)+o[2]*s1)*(1-t1)+(o[2*w->ss]*(1-s1)+o[2*w->ss+2]*s1)*t1; sh=(o[1]*(1-s1)+o[3]*s1)*(1-t1)+(o[2*w->ss+1]*(1-s1)+o[2*w->ss+3]*s1)*t1;
          float so=mn(1,(T-t3)/mx(.35f,.35f*e[3])),al=mn(1,de*e[9]*so); float lit=.35f+1.0f*sh; int du=e[8]>1.5f; float ml=(c->equ[0]+c->equ[1]+c->equ[2])*.45f; for(int q=0;q<3;q++){float am=c->equ[q]*.9f+c->sky[q]*.55f; if(du)am=am*.35f+ml*.75f; float co=(du?w->ctc[q]*e[10]:e[10])*(am*1.15f+c->sc[q]*.52f*lit*lit)+e[7]*(q==0?1.f:q==1?.32f:.06f)*(1-sh)*de; S[q]=S[q]*(1-al)+co*al;} } }
      for(int q=0;q<3;q++)C[q]+=S[q];
      if(k==mid){z[i]=T*dot(d,f);pid[i]=t>=0?P[t]:-2;} }
    for(int q=0;q<3;q++)rgb[3*i+q]=C[q]/tot; cov[i]=CO/tot; } free(row); }
  free(bx);
}
