import ctypes,numpy as np,cv2,os
L=ctypes.CDLL(os.path.join(os.path.dirname(os.path.abspath(__file__)),'tex.so'))
F=ctypes.c_float;P=lambda a:a.ctypes.data_as(ctypes.c_void_p)
def fbm(p,f=1,oct=4,gain=.5,mode=0,seed=0,per=0):
    p=np.ascontiguousarray(p,'f4');n=p.size//3;o=np.empty(n,'f4');L.fbm(n,P(p),F(f),oct,F(gain),mode,seed,per,P(o));return o.reshape(p.shape[:-1])
def worley(p,f=1,seed=0,per=0):
    p=np.ascontiguousarray(p,'f4');n=p.size//3;a,b,c=(np.empty(n,'f4') for _ in range(3));L.worley(n,P(p),F(f),seed,per,P(a),P(b),P(c));s=p.shape[:-1];return a.reshape(s),b.reshape(s),c.reshape(s)
def raster(uv,at,W,H,dil=6):
    uv=np.ascontiguousarray(uv,'f4');at=np.ascontiguousarray(at,'f4');nt=uv.shape[0];na=at.shape[2];o=np.zeros((H,W,na),'f4');m=np.zeros((H,W),'u1');L.raster(nt,P(uv),P(at),na,W,H,P(o),P(m));L.dilate(W,H,na,P(o),P(m),dil);return o,m
def grid(n):
    y,x=np.mgrid[0:n,0:n].astype('f4');return np.dstack([(x+.5)/n,(y+.5)/n,np.zeros_like(x)])
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def mix(a,b,t):
    if np.ndim(t)==2 and np.ndim(a)!=2: t=t[...,None]
    return np.asarray(a,'f4')*(1-t)+np.asarray(b,'f4')*t
def nrm(h,s,wrap=True):
    h=np.asarray(h,'f4')
    if wrap:
        dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
    else: dx=cv2.Sobel(h,cv2.CV_32F,1,0,ksize=3)/8;dy=cv2.Sobel(h,cv2.CV_32F,0,1,ksize=3)/8
    n=np.dstack([-dx*s,dy*s,np.ones_like(h)]);return n/np.linalg.norm(n,axis=2,keepdims=True)
def blend(n1,n2):
    n=np.dstack([n1[...,0]+n2[...,0],n1[...,1]+n2[...,1],n1[...,2]*n2[...,2]]);return n/np.linalg.norm(n,axis=2,keepdims=True)
def rgb(h): return np.array([int(h[i:i+2],16)/255 for i in(0,2,4)],'f4')
def save(path,a,q=94):
    a=np.clip(a,0,1);a=(a*255+.5).astype('u1')
    if a.ndim==3: a=a[...,[2,1,0]+([3] if a.shape[2]==4 else [])]
    cv2.imwrite(path,a,[cv2.IMWRITE_JPEG_QUALITY,q] if path.endswith('jpg') else [cv2.IMWRITE_PNG_COMPRESSION,6])
def saveset(base,alb,n,metal,ao,smooth,emi=None):
    save(base+'_A.jpg' if alb.shape[2]==3 else base+'_A.png',alb);save(base+'_N.png',n*.5+.5)
    o=np.ones(alb.shape[:2],'f4');save(base+'_M.png',np.dstack([metal*o,ao*o,0*o,smooth*o]))
    if emi is not None: save(base+'_E.jpg',emi)
