from texlib import *
import sys
E_='/home/claude/out/env/';X='/home/claude/out/fx/'
def G(n,k=1.): y,x=np.mgrid[0:n,0:n].astype('f4');u=((x+.5)/n*2-1)*k;v=(1-(y+.5)/n*2)*k;return u,v,np.hypot(u,v),np.dstack([u,v,u*0]).astype('f4')
SK=1.18
def kesik():
    n=1024;u,v,d,p=G(n,SK);a=np.arctan2(v,u);w=fbm(p,2.2,5,seed=1);w2=fbm(p,7,4,seed=2);w3=fbm(p,26,3,seed=3);d=d+w*.10*ss(.1,.5,d)+w2*.025
    c1,c2,cid=worley(p+np.dstack([w2,w3*.6,w2*0]).astype('f4')*.05,9.5,seed=4);f1,f2,_=worley(p,46,seed=6);edge=ss(.0,.16,c2-c1);fib=ss(.0,.35,f2-f1)
    m=mix(np.full((n,n,3),[.25,.016,.014]),np.full((n,n,3),[.56,.05,.04]),ss(-.3,.35,w+.6*w2));m=m*(.62+.38*fib)[...,None];m=mix(np.full((n,n,3),[.52,.33,.24]),m,.35+.65*edge);m=mix(m,[.045,.002,.002],ss(.12,.42,fbm(p,3.1,4,seed=9))*.75)
    H=(edge*3.2+fib*.9+w2*1.6).astype('f4');S=np.full((n,n),.84,'f4')
    k1,k2,_=worley(p,24,seed=12);fat=mix(np.full((n,n,3),[.46,.17,.07]),np.full((n,n,3),[.72,.47,.24]),ss(.05,.4,k2-k1));fat=mix(fat,[.42,.03,.02],ss(-.15,.2,w2+w3*.4)*.8);t=ss(.85,.88,d+.05*w2);m=mix(m,fat,t);H=H*(1-t)+ss(0,.35,k2-k1)*2.4*t;S=S*(1-t*.12)
    t=ss(.925,.95,d);sk=mix(np.full((n,n,3),[.34,.07,.055]),np.full((n,n,3),[.19,.02,.018]),ss(-.2,.3,w2+w3));m=mix(m,sk,t);H=H*(1-t)+w3*.5*t
    db=np.hypot(u+.05,v-.03)+w2*.018;t=ss(.262,.242,db);b=mix(np.full((n,n,3),[.78,.68,.50]),np.full((n,n,3),[.62,.30,.20]),ss(-.15,.4,w2+.5*w3));m=mix(m,b,t);H=H*(1-t)+(w3*.5+2)*t;S=S*(1-t)+.55*t
    t=ss(.15,.125,db);h1,h2,_=worley(p,60,seed=22);mr=mix(np.full((n,n,3),[.10,.008,.006]),np.full((n,n,3),[.50,.16,.10]),ss(0,.3,h2-h1));m=mix(m,mr,t);H=H*(1-t)+ss(0,.3,h2-h1)*2*t;S=S*(1-t)+.8*t
    t=ss(.34,.262,db)*(1-ss(.262,.245,db));m=m*(1-.65*t)[...,None]
    saveset(E_+'kesik',m.astype('f4'),nrm(H,2.6,False),np.zeros((n,n),'f4'),np.clip(1-.5*ss(.34,.26,db)*ss(.24,.26,db)-.25*(1-edge)*ss(.84,.8,d),.3,1).astype('f4'),np.clip(S+.05*w2,0,.94).astype('f4'))
def kafa():
    n=512;p=grid(n)*4;a=fbm(p,1.2,5,seed=31,per=0);b=fbm(p,5,4,seed=32);k1,k2,_=worley(p,3,seed=33)
    c=mix(np.full((n,n,3),[.80,.72,.56]),np.full((n,n,3),[.60,.40,.27]),ss(-.2,.35,a));c=mix(c,[.30,.018,.014],ss(.02,.30,a+.5*b)*.92);c=mix(c,[.05,.003,.003],ss(.03,.0,np.abs(fbm(p,1.4,3,seed=35)))*.6)
    saveset(E_+'kafa',c.astype('f4'),nrm((a*3+b*1.5).astype('f4'),2,False),np.zeros((n,n),'f4'),np.ones((n,n),'f4'),np.clip(.58+.3*ss(.02,.3,a+.5*b),0,.92).astype('f4'))
    q=grid(n)*3;wv=fbm(q,2.0,4,seed=41);wr=np.abs(fbm(q+np.dstack([wv,wv,wv*0])*.35,3.2,3,seed=42));fo=ss(.0,.13,wr);c=mix(np.full((n,n,3),[.17,.012,.012]),np.full((n,n,3),[.72,.42,.36]),fo);c=mix(c,[.36,.02,.018],ss(-.1,.3,fbm(q,1.3,4,seed=43))*.72);v=ss(.05,.0,np.abs(fbm(q,2.4,3,seed=46)));c=mix(c,[.25,.015,.05],v*.6)
    saveset(E_+'bagir',c.astype('f4'),nrm((fo*7+wv).astype('f4'),2.4,False),np.zeros((n,n),'f4'),(.45+.55*fo).astype('f4'),np.full((n,n),.88,'f4'))
def yara():
    N=1024;A=np.zeros((N,N,4),'f4');HH=np.zeros((N,N),'f4');M=np.zeros((N,N),'f4');n=512
    for q in range(4):
        u,v,d,p=G(n);p=p+np.array([q*7.3,q*3.1,0],'f4');w=fbm(p,2.4,5,seed=60+q);w2=fbm(p,8,4,seed=70+q);w3=fbm(p,30,3,seed=80+q)
        if q==3: d0=np.hypot(u*2.6+w*.25,v*.62);hole=.30
        else: d0=d+w*.10;hole=(.115,.14,.20)[q]
        e=d0+w2*.05;soak=ss(.74,.16,np.hypot(u,v*(.82 if v is None else 1))+w*.55+w2*.10)
        run=np.zeros((n,n),'f4');r=np.random.default_rng(q)
        for _ in range(7):
            x0=r.uniform(-.28,.28);L=r.uniform(.35,.92);wd=r.uniform(.012,.034);t=-v;run=np.maximum(np.maximum(run,ss(1,.45,np.abs(u-x0-.03*np.sin(t*6+_)-.02*w2)/wd)*(t>0)*ss(L,L-.02,t)),ss(1,.6,np.hypot(u-x0-.03*np.sin(t*6+_)-.02*w2,(t-L+wd)*.7)/(wd*1.4)))
        sp=np.zeros((n,n),'f4')
        for _ in range(26): a=r.uniform(0,6.28);R_=r.uniform(.3,.9);s=r.uniform(.006,.024);sp=np.maximum(sp,ss(1,.6,np.hypot(u-R_*np.cos(a),v-R_*np.sin(a))/s))
        al=np.maximum(np.maximum(soak*.93,run*.95),sp*.9);torn=ss(hole*1.9,hole*1.5,e);in_=ss(hole,hole*.72,e)
        c=mix(np.full((n,n,3),[.17,.009,.009]),np.full((n,n,3),[.085,.004,.004]),soak);f1,f2,_=worley(p,20,seed=90+q);meat=mix(np.full((n,n,3),[.22,.012,.012]),np.full((n,n,3),[.56,.07,.055]),ss(-.1,.35,w2+.6*w3)*(.55+.45*ss(0,.3,f2-f1)));c=mix(c,meat,torn);rim=ss(hole*1.95,hole*1.6,e)*ss(hole*1.35,hole*1.6,e);c=mix(c,[.60,.22,.15],rim*.55*ss(-.1,.2,w2));c=mix(c,[.012,.001,.001],in_)
        al=np.maximum(al,torn)*ss(1,.94,np.maximum(np.abs(u),np.abs(v)));H=rim*7-in_*9+torn*(ss(0,.4,f2-f1)*2)+soak*1.2+run*1.6
        y0,x0=(q//2)*n,(q%2)*n;A[y0:y0+n,x0:x0+n]=np.dstack([c,al]);HH[y0:y0+n,x0:x0+n]=H;M[y0:y0+n,x0:x0+n]=.80+.1*torn-.5*in_
    save(E_+'yara_A.png',A);save(E_+'yara_N.png',nrm(HH,1.8,False)*.5+.5);save(E_+'yara_M.png',np.dstack([M*0,M*0+1,M*0,M]))
def fx():
    n=512;r=np.random.default_rng(3)
    u,v,d,p=G(n);h=ss(.42,.30,np.hypot(u,v-.5)+fbm(p,3,4,seed=5)*.2)
    for i in range(13):
        x0=r.uniform(-.36,.36);top=.5+r.uniform(-.15,.1);L=r.uniform(.3,1.36);wd=r.uniform(.008,.022);t=top-v;x=u-x0-.012*np.sin(t*7+i);h=np.maximum(np.maximum(h,ss(1,.5,np.abs(x)/wd)*(t>0)*ss(L,L-.018,t)),ss(1,.7,np.hypot(x,(t-L+wd)*.7)/(wd*1.55)))
    for i in range(40): a=r.uniform(0,6.28);R_=r.uniform(.3,.6);s=r.uniform(.005,.02);h=np.maximum(h,ss(1,.6,np.hypot(u-R_*np.cos(a),v-.5-R_*np.sin(a)*.8)/s))
    c=mix(np.full((n,n,3),[.15,.008,.008]),np.full((n,n,3),[.07,.003,.003]),cv2.GaussianBlur(h,(0,0),6));h*=ss(1,.95,np.maximum(np.abs(u),np.abs(v)));save(X+'fx_akan.png',np.dstack([c,h*.95]));save(X+'fx_akan_N.png',nrm(cv2.GaussianBlur(h,(0,0),2.2)*5,2,False)*.5+.5)
    u,v,d,p=G(n);h=np.zeros((n,n),'f4')
    for i in range(90):
        a=r.normal()*.34;L=r.uniform(.25,1.85)*np.exp(-abs(a)*1.1);wd=r.uniform(.006,.026);X0=u*np.cos(a)+(v+.92)*np.sin(a)*0;t=(v+.92)*np.cos(a)+u*np.sin(a);x=u*np.cos(a)-(v+.92)*np.sin(a);k=np.clip(t/L,0,1);h=np.maximum(h,ss(1,.45,np.abs(x+.012*np.sin(t*9+i))/(wd*(.35+1.1*k)))*(t>0)*ss(L,L*.96,t)*ss(0,.1,fbm(np.dstack([x*3+i,t*5,u*0]).astype('f4'),1.5,2,seed=i)+.28))
        q=L*r.uniform(.98,1.12);h=np.maximum(h,ss(1,.6,np.hypot(x,t-q)/(wd*r.uniform(.6,1.5))))
    save(X+'fx_fiskiye.png',np.dstack([np.ones((n,n,3)),h*ss(1,.95,np.maximum(np.abs(u),np.abs(v)))]))
if __name__=='__main__':
    for f in(kesik,kafa,yara,fx): f();print(f.__name__,flush=True)
