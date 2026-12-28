#include <math.h>
#include <string.h>
#include <stdlib.h>
static inline unsigned h3(int x,int y,int z,unsigned s){unsigned h=x*374761393u+y*668265263u+z*2147483647u*3u+s*1274126177u;h=(h^(h>>13))*1274126177u;h^=h>>16;h*=2246822519u;return h^(h>>13);}
static inline float g3(unsigned h,float x,float y,float z){int k=h&15;float u=k<8?x:y,v=k<4?y:(k==12||k==14?x:z);return((k&1)?-u:u)+((k&2)?-v:v);}
static inline float fd(float t){return t*t*t*(t*(t*6-15)+10);}
static inline int md(int a,int p){if(!p)return a;a%=p;return a<0?a+p:a;}
static float pn(float x,float y,float z,int px,int py,int pz,unsigned s){
 int X=(int)floorf(x),Y=(int)floorf(y),Z=(int)floorf(z);x-=X;y-=Y;z-=Z;float u=fd(x),v=fd(y),w=fd(z),r=0;
 float c[2][2][2];for(int i=0;i<2;i++)for(int j=0;j<2;j++)for(int k=0;k<2;k++)c[i][j][k]=g3(h3(md(X+i,px),md(Y+j,py),md(Z+k,pz),s),x-i,y-j,z-k);
 #define L(a,b,t) ((a)+((b)-(a))*(t))
 float a0=L(L(c[0][0][0],c[1][0][0],u),L(c[0][1][0],c[1][1][0],u),v),a1=L(L(c[0][0][1],c[1][0][1],u),L(c[0][1][1],c[1][1][1],u),v);return L(a0,a1,w);}
void fbm(int n,const float*p,float f,int oct,float gain,int mode,unsigned seed,int per,float*o){
 for(int i=0;i<n;i++){float a=1,s=0,t=0,q=f;int P=per;for(int k=0;k<oct;k++){float v=pn(p[3*i]*q,p[3*i+1]*q,p[3*i+2]*q,P,P,P,seed+k*17);if(mode==1)v=1-fabsf(v)*2;else if(mode==2)v=fabsf(v);s+=v*a;t+=a;a*=gain;q*=2;P*=2;}o[i]=s/t;}}
void worley(int n,const float*p,float f,unsigned seed,int per,float*o1,float*o2,float*id){
 for(int i=0;i<n;i++){float x=p[3*i]*f,y=p[3*i+1]*f,z=p[3*i+2]*f;int X=floorf(x),Y=floorf(y),Z=floorf(z);float a=9,b=9,d0=0;
 int zz=per<0?0:1;int P=per<0?-per:per;
 for(int k=-zz;k<=zz;k++)for(int j=-1;j<=1;j++)for(int l=-1;l<=1;l++){unsigned h=h3(md(X+l,P),md(Y+j,P),zz?md(Z+k,P):0,seed);
 float ax=X+l+(h&1023)/1023.f-x,ay=Y+j+((h>>10)&1023)/1023.f-y,az=zz?Z+k+((h>>20)&1023)/1023.f-z:0;float d=ax*ax+ay*ay+az*az;if(d<a){b=a;a=d;d0=(h>>4&4095)/4095.f;}else if(d<b)b=d;}
 o1[i]=sqrtf(a);o2[i]=sqrtf(b);id[i]=d0;}}
void raster(int nt,const float*uv,const float*at,int na,int W,int H,float*out,unsigned char*m){
 for(int t=0;t<nt;t++){const float*u=uv+6*t;float x0=u[0]*W-.5f,y0=(1-u[1])*H-.5f,x1=u[2]*W-.5f,y1=(1-u[3])*H-.5f,x2=u[4]*W-.5f,y2=(1-u[5])*H-.5f;
 float d=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0);if(fabsf(d)<1e-9)continue;
 int a=(int)floorf(fminf(x0,fminf(x1,x2)))-1,b=(int)ceilf(fmaxf(x0,fmaxf(x1,x2)))+1,c=(int)floorf(fminf(y0,fminf(y1,y2)))-1,e=(int)ceilf(fmaxf(y0,fmaxf(y1,y2)))+1;
 if(a<0)a=0;if(c<0)c=0;if(b>=W)b=W-1;if(e>=H)e=H-1;
 float ex=1.0f*fabsf(1/d)*(fabsf(x1-x0)+fabsf(x2-x0)+fabsf(y1-y0)+fabsf(y2-y0))*.6f;if(ex>.4f)ex=.4f;
 for(int y=c;y<=e;y++)for(int x=a;x<=b;x++){float w1=((x-x0)*(y2-y0)-(x2-x0)*(y-y0))/d,w2=((x1-x0)*(y-y0)-(x-x0)*(y1-y0))/d,w0=1-w1-w2;
 int in=w0>=0&&w1>=0&&w2>=0;if(!in&&(m[y*W+x]||w0<-ex||w1<-ex||w2<-ex))continue;
 if(in&&m[y*W+x]==2)continue;
 float*o=out+(size_t)(y*W+x)*na;const float*A=at+3*na*t;for(int k=0;k<na;k++)o[k]=w0*A[k]+w1*A[na+k]+w2*A[2*na+k];m[y*W+x]=in?2:1;}}}
void dilate(int W,int H,int na,float*o,unsigned char*m,int it){
 unsigned char*q=malloc(W*H);for(int s=0;s<it;s++){memcpy(q,m,W*H);for(int y=0;y<H;y++)for(int x=0;x<W;x++)if(!q[y*W+x]){static const int D[8][2]={{1,0},{-1,0},{0,1},{0,-1},{1,1},{-1,-1},{1,-1},{-1,1}};
 for(int k=0;k<8;k++){int a=x+D[k][0],b=y+D[k][1];if(a<0||b<0||a>=W||b>=H||!q[b*W+a])continue;memcpy(o+(size_t)(y*W+x)*na,o+(size_t)(b*W+a)*na,4*na);m[y*W+x]=1;break;}}}free(q);}
