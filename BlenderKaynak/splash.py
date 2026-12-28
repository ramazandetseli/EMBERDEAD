from gore import *
def splash(seed,core,n,reach):
    r=np.random.default_rng(seed);u,v,d,p=G(384);w=fbm(p,2.4,4,seed=seed)*.06;U=u+w;V=v+fbm(p,2.4,4,seed=seed+9)*.06;h=ss(core,core*.6,np.hypot(U*1.1,V)+fbm(p,2.6,4,seed=seed+3)*core*.9)
    for i in range(n):
        a=r.uniform(0,6.28);q=core*.8+r.beta(1.2,2.2)*reach;s=r.uniform(.006,.05)*(1.15-q);c,t=np.cos(a),np.sin(a);x,y=c*q,t*q;st=r.uniform(1,2.6) if r.random()<.5 else 1;du=(U-x)*c+(V-y)*t;dv=-(U-x)*t+(V-y)*c;h=np.maximum(h,ss(1.15,.75,np.hypot(du/(s*st),dv/s)))
        if r.random()<.16: h=np.maximum(h,ss(1.1,.6,np.abs(dv)/(s*.35))*(du<0)*(du>-r.uniform(.05,.22)))
    return h*ss(1,.94,d)
h=splash(5,.3,90,.62);save('/home/claude/emberdead/Assets/Resources/Ui/splash.png',np.dstack([np.ones((384,384,3),'f4')*(.75+.25*ss(.2,.9,cv2.GaussianBlur(h,(0,0),5)))[...,None],np.clip(h,0,1)]))
sv('fx_spray',[1,1,1],cv2.resize(splash(11,.2,130,.75),(256,256)))
