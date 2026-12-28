from texlib import *
r=np.random.default_rng(8)
def G(n): y,x=np.mgrid[0:n,0:n].astype('f4');u=(x+.5)/n*2-1;v=(y+.5)/n*2-1;return u,v,np.hypot(u,v),np.dstack([u,v,u*0])
O='/home/claude/out/fx/'
def sv(n,c,a): save(O+n+'.png',np.dstack([np.broadcast_to(np.asarray(c,'f4') if np.ndim(c)==1 else c,(*a.shape,3)),np.clip(a,0,1)]))
u,v,d,p=G(512);a=fbm(p,3,5,seed=1);b=fbm(p,9,4,seed=2);f=np.abs(fbm(p*np.array([1,5,1],'f4'),4,4,seed=3));c=mix(np.full((512,512,3),[.16,.012,.012]),np.full((512,512,3),[.42,.05,.045]),ss(-.25,.3,a));c=mix(c,[.55,.38,.24],ss(.33,.42,fbm(p,5,4,seed=6))*.75);c=mix(c,[.05,.004,.004],ss(.2,.0,f)*.6)
H=(a*4+b*1.5+f*5).astype('f4');saveset('/home/claude/out/env/gore',c.astype('f4'),nrm(H,2.4,False),np.zeros((512,512),'f4'),np.clip(.6+a,.3,1).astype('f4'),np.clip(.72+.2*b,0,.95).astype('f4'))
u,v,d,p=G(64);sv('fx_drop',[1,1,1],ss(.95,.6,d+fbm(p,1.6,3,seed=4)*.25))
u,v,d,p=G(256);h=np.zeros((256,256),'f4')
for i in range(46):
    t=r.uniform(0,6.28);L=r.uniform(.3,.97);wd=r.uniform(.012,.05);c0,s0=np.cos(t),np.sin(t);x=u*c0+v*s0;y=-u*s0+v*c0;h=np.maximum(h,ss(1.1,.5,np.abs(y+.05*np.sin(x*9+i))/(wd*np.clip(1.25-x/L,.15,1.2)))*(x>0)*ss(L,L*.93,x))
    q=L*r.uniform(.9,1.02);h=np.maximum(h,ss(1.1,.6,np.hypot(x-q*.95,y)/(wd*r.uniform(.5,1.1))))
h=np.maximum(h,ss(.3,.12,d+fbm(p,3,4,seed=9)*.35))*ss(1,.92,d);sv('fx_spray',[1,1,1],h)
n=512;u,v,d,p=G(n);h=ss(.78,.7,d+fbm(p,1.7,4,seed=51)*.42);t=ss(.78,.5,d+fbm(p,1.7,4,seed=51)*.42);sv('fx_pool',mix(np.full((n,n,3),[.10,.006,.006]),np.full((n,n,3),[.045,.002,.002]),t),h*(.82+.16*t));save(O+'fx_pool_N.png',nrm((cv2.GaussianBlur(h,(0,0),7)*9).astype('f4'),2,False)*.5+.5)
