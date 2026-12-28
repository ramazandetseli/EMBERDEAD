from texlib import *
from PIL import Image,ImageDraw,ImageFont
import glob
O='/home/claude/out/env/';N=1024;g=grid(N);U=g[...,0];Vv=g[...,1]
def f(fr,o=5,m=0,s=0,st=(1,1),gain=.5): return fbm(g*[st[0],st[1],1],fr,o,gain,m,s,fr)
def w(fr,s=0): return worley(g,fr,s,-fr)
def out(n,a,h,k,metal=0,ao=None,sm=.2,e=None):
    if ao is None: ao=np.clip(1+(h-cv2.GaussianBlur(h,(0,0),14,borderType=cv2.BORDER_WRAP if 0 else cv2.BORDER_REFLECT))*.35,.35,1)
    saveset(O+n,a,nrm(h,k),metal,ao,sm if np.ndim(sm) else np.full((N,N),sm,'f4'),e);print(n,flush=True)
def C(h): return np.broadcast_to(rgb(h),(N,N,3)).astype('f4')
A=f(4,6,s=1);B=f(8,5,s=2);F=f(64,3,s=3);M=f(3,5,s=4)
w1,w2,wi=w(110,5);h=(1-ss(0,.55,w1))*1.2+F*.7;cr=np.abs(fbm(g+np.dstack([B,A,A*0])*.05,5,3,seed=8,per=5));ck=1-ss(0,.012,cr);ck*=ss(-.05,.15,M)
a=mix(C('2f3032'),C('47464a'),ss(0,1,wi)*.55);a=mix(a,C('26241f'),ss(-.1,.4,A)*.6);a=mix(a,C('0c0c0d'),ck);h=h-ck*4
pud=ss(.02,.16,M+.25*B);a=a*(1-.55*pud[...,None]);h=h*(1-pud*.97);out('asphalt',a,h,1.6,sm=np.clip(.34+.1*wi+pud*.58,0,.95))
h=f(6,7,s=11)*2+F*.4;p=ss(.25,.5,f(40,3,s=12));h2=h-p*2.2;ck=1-ss(0,.01,np.abs(f(3,4,s=13)));a=mix(C('6b6963'),C('4c4a45'),ss(-.3,.3,f(3,6,s=14)));a=mix(a,C('2f2c27'),ck*.8+p*.4);st=ss(.05,.4,f(4,5,s=15,st=(3,.0+1)))*.5;a=mix(a,C('33312c'),st);out('concrete',a,h2-ck*3,1.6,sm=.24+.12*st)
def bricks(nx,ny,mo=.035):
    y=Vv*ny;r=np.floor(y);x=U*nx+(r%2)*.5;c=np.floor(x)%nx;fx=x-np.floor(x);fy=y-r;as_=ny/nx;d=np.minimum(np.minimum(fx,1-fx)*as_,np.minimum(fy,1-fy));i=np.sin(c*127.1+r*311.7)*43758.5;return ss(mo*.6,mo*1.9,d+.02*f(32,3,s=20)),i-np.floor(i),fx,fy
b,i,_,_=bricks(8,24,.05);a=mix(C('6e3326'),C('8a4a35'),i);a=mix(a,C('40211b'),(i>.82)*.6);a=a*(1+.35*f(32,4,s=21))[...,None];a=mix(C('6a645a'),a,b);d=ss(-.1,.4,A);a=mix(a,a*.45,d*.8);ef=ss(.22,.45,f(5,5,s=22));a=mix(a,C('9a9186'),ef*.35*b);out('brick',a,b*2.6+f(48,3,s=23)*.8,2.4,sm=.18+.1*d)
def planks(n,vert=False): 
    c=(U if vert else Vv)*n;k=np.floor(c);fr=c-k;i=np.sin(k*91.7+3)*43758.5;return fr,i-np.floor(i),k
def wood(st,s): return fbm(np.dstack([g[...,0]*st[0],g[...,1]*st[1],g[...,2]]),8,5,seed=s,per=8)
for nm,col,und in(('siding_white','b7b3a6','5d5348'),('siding_green','4f5c4c','5a4f43')):
    fr,i,k=planks(10);h=fr*2.4;h=np.where(fr<.05,-1.5,h);gr=wood((1,12),31);pe=ss(.19,.25,f(7,6,s=32,st=(1,2))+.25*(fr<.15)+.1*gr);a=C(col)*(.9+.16*i)[...,None]*(1+.18*gr)[...,None];a=mix(a,C(und)*(1+.6*gr)[...,None],pe);st=ss(0,.45,f(8,5,s=33,st=(3,1)));a=mix(a,a*[.5,.47,.4],st*.75);a=mix(a,a*.3,(fr<.05)*1.);out(nm,a,h+gr*.4-pe*.6,2.6,sm=.24-.1*pe)
fr,i,k=planks(7,True);gr=fbm(np.dstack([U*12,Vv+i*.0,k*.37]),8,5,seed=41,per=0) if 0 else wood((10,1),41);ed=ss(.0,.035,np.minimum(fr,1-fr));a=mix(C('4a3a2b'),C('6b5842'),i)*(1+.8*gr)[...,None];a=mix(a,C('5d5a55'),ss(-.2,.4,A)*.5);a=a*(.25+.75*ed)[...,None];kn=ss(.07,.02,w(4,44)[0]);a=mix(a,a*.5,kn*.7);out('planks',a,ed*2.5+gr*1.3,2.2,sm=.2)
a=mix(C('57422f'),C('6e543a'),i)*(1+.6*gr)[...,None]*(.4+.6*ed)[...,None];sc=ss(0,.3,B);a=mix(a,a*.5,sc*.6);out('floorwood',a,ed*1.2+gr*.5,1.4,sm=.42-.2*sc)
b,i,fx,fy=bricks(12,14,.02);sl=1-fy;a=mix(C('302c2b'),C('4a4240'),i)*(1+.5*f(64,3,s=51))[...,None];ms=ss(.12,.32,f(6,6,s=52));a=mix(a,C('3c4527'),ms*.8);a=a*(.35+.65*b)[...,None];out('shingle',a,b*1.5+(fy)*2.2+ms*1.2+f(64,3,s=53)*.8,2,sm=.2)
s=np.sin(U*2*np.pi*14);ru=ss(-.08,.22,f(5,7,s=61,st=(1,1))+.12*f(20,4,s=62,st=(2,1)));gr=f(48,4,s=63);a=mix(C('70736f')*(1+.2*gr)[...,None],mix(C('5a2f18'),C('86481f'),ss(-.25,.25,f(24,4,s=64))),ru);a=a*(.82+.18*s)[...,None];nl=ss(.012,.006,np.abs(((Vv*3)%1)-.5)*.5);out('corrugated',a,s*7+ru*gr*2,1.7,metal=.85*(1-ru),sm=.5-.36*ru)
ru=ss(-.25,.2,f(6,7,s=71));a=mix(C('3c2a22'),C('7c4222'),ss(-.3,.3,f(16,5,s=72)));a=mix(C('45474a'),a,ru);out('rust',a,f(24,6,s=73)*1.8+ru*.8,2,metal=.9*(1-ru)+.05,sm=.45-.28*ru)
ch=1-ss(0,.012,np.abs(f(4,5,s=81))+(.03-ss(-.1,.3,B)*.03));ru=ss(.2,.3,f(6,7,s=82));a=C('8f9291')*(1+.12*F)[...,None];a=mix(a,C('5b3018')*(1+f(32,4,s=83))[...,None],ru);out('paintmetal',a,ru*f(48,4,s=84)*2-ch*.6,1.6,metal=.1+.2*(1-ru),sm=.52-.36*ru)
w1,w2,wi=w(36,91);w3,w4,wj=w(90,92);h=(1-ss(0,.7,w1))*3+(1-ss(0,.7,w3))*1.4+f(8,6,s=93)*2;a=mix(C('4b443b'),C('7b7469'),wi)*(.6+.55*(1-w1))[...,None];mu=ss(-.05,.3,M);a=mix(a,C('2d2319'),mu*.8);h=h*(1-.75*mu);out('gravel',a,h,1.8,sm=.18+.4*mu)
lf=np.zeros((N,N),'f4');la=np.zeros((N,N,3),'f4');la[:]=rgb('231b12')*(1);r=np.random.default_rng(5);lh=np.zeros((N,N),'f4');cols=[rgb(c) for c in('5a3a1c','6e4a22','4a2c17','7a5a2c','3a2716','5e4a2c','44401f')]
for k in range(5200):
    x,y=r.integers(0,N,2);L=r.uniform(9,24);an=r.uniform(0,6.3);W_=L*r.uniform(.22,.42);c=cols[r.integers(7)]*r.uniform(.6,1.25);t=np.linspace(0,1,9);sd=np.sin(t*np.pi)**.8*W_;bd=np.sin(t*np.pi)*L*r.uniform(-.2,.2);p=np.r_[np.c_[t*L*2-L,sd+bd],np.c_[(t*L*2-L)[::-1],(-sd+bd)[::-1]]];R=np.array([[np.cos(an),-np.sin(an)],[np.sin(an),np.cos(an)]]);p=p@R.T
    for ox in(-N,0,N):
        for oy in(-N,0,N):
            if -30<x+ox<N+30 and -30<y+oy<N+30:
                q=np.int32((p+[x+ox,y+oy])*8);cv2.fillPoly(la,[q],c.tolist(),cv2.LINE_AA,3);cv2.fillPoly(lh,[q],float(1+k/1500),cv2.LINE_AA,3);cv2.polylines(la,[np.int32((np.c_[t*L*2-L,bd]@R.T+[x+ox,y+oy])*8)],False,(c*.55).tolist(),1,cv2.LINE_AA,3)
mo=ss(.12,.3,f(5,6,s=95));mg=mix(C('2c3516'),C('4a5524'),ss(-.3,.3,f(64,3,s=96)));a=mix(la*(1+.3*F)[...,None],mg,mo);out('leaves',a,lh*.9+mo*(2+f(64,3,s=97)*4),1.7,sm=.2+.12*ss(0,.3,B))
gr=f(90,4,s=101);tu=w(60,102)[0];a=mix(C('2b3218'),C('525a2c'),ss(-.3,.35,gr));a=mix(a,C('5e5430'),ss(0,.35,f(6,5,s=103))*.6);a=a*(.55+.6*tu)[...,None];out('grassground',a,gr*3+(1-tu)*2,1.6,sm=.16)
r1=fbm(np.dstack([U*5,Vv,U*0]),5,6,seed=111,per=5,mode=1);h=r1*7+f(32,4,s=112);a=mix(C('241b14'),C('5a493a'),ss(.2,.75,r1))*(1+.4*f(48,3,s=113))[...,None];a=mix(a,C('444a2c'),ss(.15,.35,f(4,5,s=114))*.55);out('bark',a,h,2.4,sm=.16)
h=f(3,8,1,121,gain=.55)*7+f(24,5,s=122)*2;a=mix(C('4a4a48'),C('7d7a74'),ss(.2,.7,f(3,7,s=123)*.5+.5));a=a*(1+.3*f(64,3,s=124))[...,None];ms=ss(.05,.25,f(5,6,s=125));a=mix(a,C('39421f')*(1+.5*F)[...,None],ms*.85);out('rock',a,h+ms*1.5,2.4,sm=.22)
x=U*12;y=Vv*12;q=(np.floor(x)+np.floor(y))%2;d=np.minimum(np.minimum(x%1,1-x%1),np.minimum(y%1,1-y%1));e=ss(.012,.035,d);di=ss(-.1,.35,f(5,6,s=131));a=mix(C('b3ab98'),C('2b2d30'),q)*(1+.08*F)[...,None];a=mix(a,C('4a4033'),di*.6);a=a*(.35+.65*e)[...,None];out('tiles',a,e*1.5+f(12,3,s=132)*.4,1.5,sm=np.clip(.72-.5*di,.1,.8)*e)
a=C('8b8a72')*(1+.1*f(8,5,s=141))[...,None];st=ss(.05,.4,f(4,6,s=142));a=mix(a,C('4e4331'),st*.7);ck=1-ss(0,.01,np.abs(f(4,4,s=143)));ck*=ss(0,.2,B);out('plaster',a,F*.5-ck*3+f(16,4,s=144)*.8,1.5,sm=.22)
a=C('151b1f');sm_=ss(-.1,.4,f(5,6,s=151));a=mix(a,C('57564c'),sm_*.35);out('glassdark',a,f(4,2,s=152)*.6,1,sm=np.clip(.94-.55*sm_,0,1))
lit=ss(-.5,.5,f(2,3,s=153));e=C('ffb865')*(.35+.65*lit)[...,None]*(1-.45*sm_[...,None]);fold=.75+.25*np.sin(U*2*np.pi*9+f(4,2,s=1)*3);out('glasslit',C('3a2c1b'),f(4,2,s=152)*.6,1,sm=np.clip(.9-.5*sm_,0,1),e=e*fold[...,None])
h=(1-w(26,161)[0])*4+(1-w(60,162)[0])*2+f(32,4,s=163);a=C('1b1a1b')*(.6+.9*w(26,161)[2])[...,None]*(1+.5*F)[...,None];out('coal',a,h,2.4,sm=.2+.45*ss(.5,.9,w(26,161)[2]))
a=C('d8d6cf');out('white',a*(1+.05*B)[...,None],F*.2,1,sm=.4)
a=C('17181a')*(1+.3*F)[...,None];out('rubber',a,F*.6,1.2,sm=.3)
k=np.sin(U*2*np.pi*40)*np.sin(Vv*2*np.pi*40);a=C('4c4b38')*(1+.12*k+.3*A)[...,None];out('canvas',mix(a,a*.5,ss(0,.4,B)),k*.8+f(6,4,1,s=171)*3,1.6,sm=.14)
def em(n,c,v): out(n,C(c),F*0,1,sm=.6,e=C(c)*v)
em('lampwarm','ffd9a0',1);em('lampred','ff2a18',1);em('lampcold','cfe4ff',1)
x=(U*8+Vv*8)%1;s=(x<.5)*1.;a=mix(C('c49a16'),C('18181a'),s)*(1+.25*B)[...,None];a=mix(a,C('4b2f1c'),ss(.15,.3,f(7,6,s=181)));out('hazard',a,F*.4,1.4,metal=.2,sm=.4)
