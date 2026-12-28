import numpy as np,json
from texlib import fbm
from models import MODELS,ry
D=np.deg2rad;P=[]
PATH=np.array([(0,-40),(0,0),(0,60),(0,118),(-3,136),(-14,154),(-32,172),(-50,190),(-62,212)],'f8')
YARD=np.array([-62,215.])
def seg(p):
    p=np.asarray(p,'f8');best=np.full(p.shape[:-1],1e9);s=np.zeros(p.shape[:-1]);L=0
    for a,b in zip(PATH[:-1],PATH[1:]):
        d=b-a;l=np.linalg.norm(d);t=np.clip(((p-a)@d)/(l*l),0,1);q=np.linalg.norm(p-(a+t[...,None]*d),axis=-1);m=q<best;s=np.where(m,L+t*l,s);best=np.minimum(best,q);L+=l
    return best,s
def lift(s): t=np.clip((s-172)/75,0,1);return 5*t*t*(3-2*t)
def height(x,z,road=False):
    p=np.stack([np.asarray(x,'f8'),np.asarray(z,'f8')],-1);d,s=seg(p);y=lift(s)
    town=np.where(p[...,1]<136,26.,np.where(p[...,1]<170,12.,16.));town=np.where(p[...,1]<136,26.,26-(np.clip((p[...,1]-136)/16,0,1))*13.)
    e=np.minimum(d-town,np.linalg.norm(p-YARD,axis=-1)-31);e=np.minimum(e,1e9);dz=np.maximum(0,p[...,1]*0+(-26-p[...,1]));e=np.where(p[...,1]<-26,np.maximum(e,-26-p[...,1]),e)
    q=np.stack([p[...,0],p[...,1],p[...,0]*0],-1);n=fbm(q,.045,4,seed=3);n2=fbm(q,.25,3,seed=4)
    up=np.clip(e,0,None);h=y+np.where(up>0,np.minimum(up*1.45,13+up*.32)*(1+.35*n)+n*3*np.clip(up/10,0,1),0)
    fl=np.clip((d-6.8)/4,0,1);yd=np.clip((np.linalg.norm(p-YARD,axis=-1)-8)/10,0,1);return h+np.where(up>0,0,n2*.10*np.minimum(fl,1))-.03
def put(m,x,z,yaw=0,y=None,s=1,dy=0):
    P.append(dict(m=m,p=[float(x),float((height(x,z) if y is None else y)+dy),float(z)],yaw=float(yaw),s=float(s)))
H=lambda *a:put(*a,y=0)
H('welcomesign',-8.5,-19,25);put('barrier',-3,-23,4);put('barrier',0,-23.2,-6);put('barrier',3.1,-22.8,8);put('roadblock',1,-20.8,180);put('policecar',-3.4,-18.6,72);put('sandbags',4.6,-20.4,175)
put('firestation',-14.2,8,90,0);put('safedoor',-8.72,8.5,90,.02)
put('store_b',14.2,14,-90,0);put('store_a',-14.2,30,90,0);put('store_c',-14.2,48,90,0);put('diner',16.5,38,-90,0)
put('coaltruck',-2.6,59.5,82,0);put('fence',-8.3,59.5,0);put('fence',-11.3,59.5,0);put('fence',-14.3,59.5,0);put('fence',-17.3,59.5,0);put('fence',-20.3,59.5,0);put('fence',-23.3,59.5,0)
put('fence',12.4,59.5,0);put('fence',15.4,59.5,0);put('fence',18.4,59.5,0);put('fence',21.4,59.5,0);put('fence',24.4,59.5,0);put('roadblock',5.6,55.2,190)
put('house_a',-15.5,73,90,0);put('house_b',-15.8,92,90,0);put('house_c',15.8,73,-90,0);put('church',21.5,97,-90,0);put('gasstation',-18.5,117,90,0)
for m,x,z,a in(('sedan_a',3.1,4,178),('pickup_a',-3.2,24,3),('sedan_b',2.2,31,148),('pickup_b',9.8,45,-80),('sedan_a',9.6,34,-96),('policecar',-1.8,51,-32),('sedan_b',-3.0,82,8),('pickup_a',2.6,90,170),('sedan_a',-10.4,121,95),('pickup_b',2.4,129,150),('sedan_b',-20,160,-128),('pickup_a',-72,198,40)): put(m,x,z,a)
for m,x,z,a in(('dumpster',-10,38.4,90),('dumpster',10.4,23.4,-88),('hydrant',-6.1,19,0),('hydrant',6.1,66,0),('mailbox',6.2,9,-90),('mailbox',-6.3,64,90),('bench',6.0,18,-90),('bench',-6.0,45,90),('barrel',-9.9,40.6,0),('barrel',-10.6,41,50),('fuelbarrel',8.8,54.2,0),('fuelbarrel',9.5,53.8,0),('crate',9.2,55.2,20),('pallet',-10.2,57.6,30),('crate',-9.8,56.8,12),('barrel',8.5,29.3,0),
 ('barrier',-4.4,70,40),('sandbags',4.4,72,-90),('sandbags',-4.6,101,80),('crate',-11,103,15),('crate',-10.6,104,55),('fuelbarrel',-9.8,127.6,0),('fuelbarrel',-10.4,128.2,0),('barrel',9,108,0),('roadblock',-4.5,136,-160),('barrier',7.4,137.5,60),('rock_b',5,141,30),('rock_a',8,140,90),('rock_b',1.8,144,120),('rock_a',4,146,10),('rock_c',1.0,140.4,0),('barrier',5,138,-80)): put(m,x,z,a)
for z in(-8,20,44,68,94,122): put('lamppost' if z not in(20,94) else 'lamppost_off',5.9,z,-90)
for z in(6,32,56,80,108): put('lamppost' if z not in(56,) else 'lamppost_off',-5.9,z,90)
for z in(-30,-6,18,42,66,90,114): put('powerpole',7.2,z,0);put('wires',7.2,z,0,height(7.2,z))
def along(s0,off):
    L=0
    for a,b in zip(PATH[:-1],PATH[1:]):
        d=b-a;l=np.linalg.norm(d)
        if L+l>=s0: q=a+d*(s0-L)/l;n=np.array([d[1],-d[0]])/l;return q+n*off,np.rad2deg(np.arctan2(d[0],d[1]))
        L+=l
for s in range(182,242,4):
    for o in(-6.2,6.2): (x,z),a=along(s,o);put('guardrail',x,z,a+90)
for s,o in((190,5.6),(214,-5.6),(236,5.6)): (x,z),a=along(s,o);put('lamppost',x,z,a-90*np.sign(o))
YX,YZ=YARD
for m,x,z,a in(('headframe',-62,224,180),('cage',-62,224,180),('tipple',-83,214,90),('mineportal',-62,243.5,180),('coalpile',-80,230,0),('coalpile',-41,226,60),('coalpile',-46,235,160),('generator',-49.5,212,-60),('floodlight',-52,203.5,-26),('floodlight',-73,203,26),('floodlight',-50.5,231,-125),('minecart',-62.4,236.6,4),('minecart',-62,232,0),('minecart',-57.8,236,50),('sandbags',-57,212.4,170),('sandbags',-67.4,213,190),('sandbags',-62.3,209.4,180),('crate',-70,221,10),('crate',-70.6,222.2,40),('fuelbarrel',-71.4,209,0),('fuelbarrel',-52.6,218.6,0),('fuelbarrel',-51.9,219.2,0),('barrel',-73.6,220,0),('pallet',-55,228.6,20),('coaltruck',-38,212,35)): put(m,x,z,a)
for z in(230,236,241): put('rails',-62,z,0,dy=.02)
r=np.random.default_rng(12);inst=dict(pine_a=[],pine_b=[],pine_c=[],deadtree=[],fern=[],grass_a=[],grass_b=[],rock_a=[],rock_c=[])
def clear(x,z):
    for q in P:
        rr=dict(firestation=11,store_a=11,store_b=10,store_c=10,diner=10,house_a=8,house_b=8,house_c=8,church=13,gasstation=11,tipple=9,headframe=5,coalpile=4,coaltruck=6,generator=2).get(q['m'],1.0)
        if (q['p'][0]-x)**2+(q['p'][2]-z)**2<rr*rr: return False
    return True
def scatter(kinds,n,f,mind,smin,smax):
    pts=[];t=0
    while len(pts)<n and t<n*30:
        t+=1;x=r.uniform(-150,80);z=r.uniform(-80,300);d,_=seg(np.array([x,z]));yd=np.hypot(x-YX,z-YZ);tw=26 if z<136 else 26-min(1,(z-136)/16)*13;e=min(d-tw,yd-31)
        if z<-26: e=max(e,-26-z)
        if not f(e,d,yd) or not clear(x,z): continue
        if mind and any((x-a)**2+(z-b)**2<mind*mind for a,b in pts[-400:]): continue
        pts.append((x,z));k=kinds[r.integers(len(kinds))];inst[k].append([x,float(height(x,z))-.06,z,r.uniform(0,360),r.uniform(smin,smax)])
scatter(['pine_a','pine_b','pine_c','pine_a','pine_c'],1150,lambda e,d,y:1.5<e<48,2.7,.8,1.35);scatter(['deadtree'],70,lambda e,d,y:-7<e<14 and d>11,5,.8,1.4)
scatter(['fern'],700,lambda e,d,y:-9<e<20 and d>9,0,.7,1.5);scatter(['grass_a','grass_b','grass_a'],7000,lambda e,d,y:-19<e<12 and d>7.2 and y>27,0,.6,1.35);scatter(['rock_a','rock_c','rock_c'],260,lambda e,d,y:-3<e<30 and d>9,1.5,.6,1.9)
def terrain():
    xs=np.arange(-160,92,2.);zs=np.arange(-90,312,2.);X,Z=np.meshgrid(xs,zs);Y=height(X,Z);n=len(xs);V=np.dstack([X,Y,Z]).reshape(-1,3);i,k=np.mgrid[0:len(zs)-1,0:n-1];a=(i*n+k).ravel();F=np.c_[a,a+n,a+n+1,a+1]
    c=V[F].mean(1);d,s=seg(c[:,[0,2]]);yd=np.hypot(c[:,0]-YX,c[:,2]-YZ);nn=fbm(np.c_[c[:,0],c[:,2],c[:,0]*0],.06,4,seed=9);m=np.where(nn>.02,1,0);m=np.where((yd<29+nn*8)|((d<8+nn*4)&(c[:,2]>130)),2,m);sl=np.abs(np.ptp(V[F][:,:,1],axis=1));m=np.where((sl>4.2)&(nn<-.12),3,m)
    uv=V[F][:,:,[0,2]]/np.array([2.5,3.,2.5,5.])[m][:,None,None]
    return V,F,uv,m,['leaves','grassground','gravel','rock']
def strip(w0,w1,y,m,sc,smax=1e9,crown=0,jag=0,s0=0):
    L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(PATH,axis=0),axis=1))];S=np.arange(s0,min(L[-1]-22,smax),1.5);V=[];F=[];U=[];k=7;w=np.linspace(w0,w1,k)
    pc=np.stack([np.interp(S,L,PATH[:,i]) for i in(0,1)],1)
    ker=np.ones(9)/9;pc=np.stack([np.convolve(np.pad(pc[:,i],4,mode='edge'),ker,'valid') for i in(0,1)],1);d=np.gradient(pc,axis=0);d/=np.linalg.norm(d,axis=1,keepdims=True);nr=np.c_[d[:,1],-d[:,0]]
    for i,s in enumerate(S):
        for j,o in enumerate(w):
            q=pc[i]+nr[i]*o;e=1 if j in(0,k-1) else 0;q=q+nr[i]*(e*jag*fbm(np.array([[s*.4,o,0.]]),1,3)[0]*np.sign(o));V.append((q[0],lift(np.array(s))+y+crown*(1-(o/max(abs(w0),abs(w1)))**2),q[1]));U.append((o/sc,s/sc))
    n=len(S);F=[[i*k+j,(i+1)*k+j,(i+1)*k+j+1,i*k+j+1] for i in range(n-1) for j in range(k-1)];U=np.array(U);return np.array(V),np.array(F),U[np.array(F)],m
def roads():
    from models import B
    b=B();V,F,U,m=strip(-6.4,6.4,.0,'gravel',2.5,jag=1.6,s0=172);b.add(V,F,m,U);V,F,U,m=strip(-4.5,4.5,.03,'asphalt',5,crown=.07,jag=.35);b.add(V,F,m,U)
    def side(a,c,z0,z1):
        for z in np.arange(z0,z1,1.6): b.box(((a+c)/2,.055+.012*np.sin(z*7.3),z+.8),(abs(c-a),.15,1.585),'concrete')
        k=a if abs(a)<abs(c) else c;b.box((k,.07,(z0+z1)/2),(.22,.2,z1-z0),'concrete')
    side(-4.7,-8.4,-14,134);side(4.7,8.4,-14,134)
    b.box((13,.02,38),(9,.06,16),'asphalt');b.box((-13,.02,117),(12,.06,17),'concrete')
    for z in np.arange(-34,134,6.): b.box((0,.108,z),(.13,.012,2.6),'hazard' if 0 else 'white_#a88a2a')
    return b
ITEMS=[dict(k=k,p=[x,y,z],yaw=a) for k,x,y,z,a in(('shotgun',-17.8,.53,3.6,8),('rifle',-17.75,.56,4.7,12),('ammo',-17.8,.5,5.6,80),('medkit',-18.8,.82,8.95,90),('medkit',-18.75,.82,9.36,84),('medkit',-18.85,.82,9.76,95),('medkit',-18.8,.82,10.12,90),
 ('dynamite',18.0,1.18,34.5,0),('ammo',18.05,1.18,36.6,90),('medkit',18.0,1.18,39.6,-80),('ammo',-14.5,.42,69.55,80),('shotgun',-14.4,.45,70.1,10),('dynamite',-14.6,.42,70.55,0),('medkit',28.1,1.21,97.5,-90),('ammo',28.1,1.21,96.9,90),('rifle',28.0,1.24,96.4,0),('dynamite',-26.3,1.01,113.1,0),('medkit',-26.3,1.01,113.6,90),('ammo',-26.3,1.01,114.1,85),('ammo',-53.4,5.03,214,20),('medkit',-66,5.03,216,0),('medkit',-65.4,5.03,216.5,40),('dynamite',-58.8,5.03,216.4,0),('dynamite',-58.4,5.03,216.8,0),('ammo',-68.4,5.03,217.6,0))]
START=[(-13.5,7.0),(-13.2,9.0),(-15.2,7.2),(-15.0,9.2)]
def world():
    li=[]
    for q in P:
        for l in MODELS[q['m']]().lights if q['m'] not in LC else LC[q['m']]:
            v=ry(D(q['yaw']))@np.array(l['p'])*q['s']+q['p'];f=ry(D(q['yaw']))@np.array([0,0,1.]);li.append({**l,'p':v.tolist(),'f':f.tolist(),'src':q['m']})
    return li
LC={}
