from gore2 import *
O='/home/claude/emberdead/Assets/Resources/Ui/'
for q in range(3):
    n=640;r=np.random.default_rng(40+q);u,v,d,p=G(n);p=p+np.array([q*5.,q*2.,0],'f4');h=ss(.50,.44,np.hypot(u*.9,(v-.34)*1.15)+fbm(p,2.4,5,seed=50+q)*.5)
    for i in range(17):
        x0=r.normal()*.25;L=r.uniform(.3,1.3);wd=r.uniform(.007,.034);t=.30-v;x=u-x0-.02*np.sin(t*5+i);w_=wd*(1.5-.6*np.clip(t/L,0,1));h=np.maximum(np.maximum(h,ss(1,.8,np.abs(x)/w_)*(t>0)*ss(L,L-.02,t)),ss(1,.85,np.hypot(x,(t-L+wd)*.75)/(wd*1.6)))
    for i in range(44): a=r.uniform(0,6.28);R_=r.uniform(.35,.95);s=r.uniform(.006,.05)*(1.15-R_);h=np.maximum(h,ss(1,.85,np.hypot((u-R_*np.cos(a))*.8,(v-.3-R_*np.sin(a)*.7))/s))
    ds=cv2.distanceTransform((h>.5).astype('u1'),cv2.DIST_L2,5);H=np.minimum(ds,26)**.6*1.7+fbm(p,4,4,seed=9)*3.0;H=cv2.GaussianBlur(H.astype('f4'),(0,0),1.6);gx=cv2.Sobel(H,cv2.CV_32F,1,0)/8;gy=cv2.Sobel(H,cv2.CV_32F,0,1)/8;N=np.dstack([-gx*2,-gy*2,np.ones_like(gx)]);N/=np.linalg.norm(N,axis=2,keepdims=True);L=np.array([-.4,-.62,.67]);sp=np.clip(N@L,0,1)**26
    c=np.dstack([.010+.34*sp,.009+.33*sp,.009+.33*sp]);save(O+f'katran{q}.png',np.dstack([c,np.clip(h*ss(1,.95,np.maximum(np.abs(u),np.abs(v))),0,1)*.985]))
