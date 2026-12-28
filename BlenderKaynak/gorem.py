import numpy as np,bl,bpy,sys,math
from texlib import fbm,ss
O='/home/claude/out/';E_=O+'env/';SK=1.18
def N(p,f,s): return fbm(np.ascontiguousarray(p,'f4'),f,3,seed=s)
def grid(nr,na,wrap=True):
    F=[]
    for i in range(nr-1):
        for k in range(na): a=i*na+k;b=i*na+(k+1)%na;F.append([a,b,b+na,a+na])
    return np.array(F)
def tube(P,rad,m=6):
    P=np.asarray(P,float);V=[];
    for i,q in enumerate(P):
        t=P[min(i+1,len(P)-1)]-P[max(i-1,0)];t/=np.linalg.norm(t);a=np.cross(t,[.3,.9,.2]);a/=np.linalg.norm(a);b=np.cross(t,a);r=rad[i] if np.ndim(rad) else rad
        for k in range(m): c=2*np.pi*k/m;V.append(q+r*(np.cos(c)*a+np.sin(c)*b))
    return np.array(V),grid(len(P),m)
class M:
    def __init__(s): s.V=[];s.F=[];s.U=[];s.m=[];s.n=0;s.ms=[]
    def add(s,V,F,U,mat):
        if mat not in s.ms: s.ms.append(mat)
        s.V.append(V);s.F.append(F+s.n);s.U.append(U);s.m+= [s.ms.index(mat)]*len(F);s.n+=len(V)
    def make(s,name,sharp=60):
        o=bl.mesh(name,np.vstack(s.V),np.vstack(s.F),np.vstack(s.U),[bpy.data.materials.get(k) or bl.mat(k,E_+k) for k in s.ms],s.m);return o
def kesik():
    r=np.random.default_rng(3);b=M();na=56
    R=[0,.05,.10,.14,.15,.24,.255,.262,.30,.42,.56,.70,.82,.89,.95,1.0,1.035,1.03,1.0];nr=len(R);V=[];UV=[]
    ang=np.arange(na)/na*2*np.pi;ca,sa=np.cos(ang),np.sin(ang);jag=N(np.c_[ca*2.3,sa*2.3,ca*0],1.6,5)*1.2;fl=np.clip(N(np.c_[ca,sa,ca*0+4],2.3,8)*2.6,-.7,1)
    for i,q in enumerate(R):
        x,z=ca*q,sa*q;ns=N(np.c_[x*1,z*1,x*0],2.6,11);n2=N(np.c_[x,z,x*0+3],7,12)
        if q<=.14: y=.30-.06*(1-q/.14)+n2*.05+jag*.02
        elif q<=.24: y=.36+jag*.20+n2*.04
        elif q<=.255: y=.24+jag*.10
        elif q<=.262: y=-.02+0*q
        elif q<=.82: y=.05+ns*.34+n2*.10-.05*ss(.3,.26,q)
        elif q<=.95: y=.02+ns*.12+n2*.06
        elif i==nr-4: y=.05+fl*.10
        elif i==nr-3: y=.07+fl*.17
        elif i==nr-2: y=-.02+fl*.08
        else: y=-.2+0*q
        q2=q
        if i>=nr-4: q2=q*(1+.05*fl)
        if i==nr-1: q2=.99
        ox=-.05*ss(.45,.25,q);oz=.03*ss(.45,.25,q)
        V.append(np.c_[ca*q2+ox,np.broadcast_to(y,na)*1.0,sa*q2+oz]);qu=min(q,.255) if q<=.262 else q;qu=min(qu,1.03);UV.append(np.c_[.5+.5*(ca*qu+ox)/SK,.5+.5*(sa*qu+oz)/SK])
    V=np.vstack(V);UV=np.vstack(UV);F=grid(nr,na)[:,::-1];b.add(V,F,UV[F],'kesik')
    for i in range(9):
        a=r.uniform(0,6.28);q=r.uniform(.36,.92);L=r.uniform(.22,.62);p=np.array([np.cos(a)*q,.02,np.sin(a)*q]);d=np.array([np.cos(a)*.5,1,np.sin(a)*.5])+r.normal(size=3)*.35;P=[p]
        for k in range(5): d=d+np.array([np.cos(a)*.35,-.42,np.sin(a)*.35])+r.normal(size=3)*.12;P.append(P[-1]+d/np.linalg.norm(d)*L/5)
        w=r.uniform(.022,.05);V,F=tube(P,[w,w*.95,w*.8,w*.75,w*.6,w*.12],5);c=.5+.5*np.array([np.cos(a),np.sin(a)])*(.88 if i%3==0 else .6)/SK;U=c+r.normal(size=(len(F),4,2))*.0+np.stack([np.tile([0,.03,.03,0],(len(F),1)),np.repeat((np.arange(len(F))//5)[:,None]*.02,4,1)+np.array([0,0,.02,.02])],2);b.add(V,F[:,::-1],U,'kesik')
    return b.make('kesik')
def shard(seed,ext):
    b=M();r=np.random.default_rng(seed);nu,nv=11,11;u=np.linspace(-1,1,nu);v=np.linspace(-1,1,nv);R=.088;P=[];ed=[]
    for i in u:
        for k in v:
            th=i*ext[0]*(1+.25*N(np.array([[k*1.3,seed,0]]),1.5,seed)[0]);ph=k*ext[1]*(1+.35*N(np.array([[i*1.3,seed,3]]),1.7,seed+1)[0]);P.append([np.sin(th)*np.cos(ph),np.cos(th)*np.cos(ph)-.8,np.sin(ph)])
    P=np.array(P)*R;n=P+[0,.8*R,0];n/=np.linalg.norm(n,axis=1,keepdims=True);out=P+n*.0065;fl=P+n*(.0075+.006*(N(P*22,1,seed+5)[:,None]>0));q=np.array([[i*nv+k,i*nv+k+1,(i+1)*nv+k+1,(i+1)*nv+k] for i in range(nu-1) for k in range(nv-1)]);m=len(P)
    U=lambda V,F,s: np.stack([V[F][...,0],V[F][...,2]],-1)*s+.5
    b.add(P,q[:,::-1],U(P,q[:,::-1],6),'kafa')
    k=np.array([(fl[f]-out[f]).sum()>0 for f in q]);b.add(fl,q,U(fl,q,5.4),'kesik' if 0 else 'gore')
    e=[(i*nv,(i+1)*nv) for i in range(nu-1)]+[((nu-1)*nv+k,(nu-1)*nv+k+1) for k in range(nv-1)]+[(i*nv+nv-1+nv,i*nv+nv-1) for i in range(nu-1)]+[(k+1,k) for k in range(nv-1)]
    V=np.vstack([P,fl]);F=np.array([[a,c,c+m,a+m] for a,c in e]);b.add(V,F,U(V,F,7)+.2,'kafa');return b
def kafatasi_a(): return shard(4,(.95,.8)).make('kafatasi_a')
def kafatasi_b(): return shard(9,(.6,1.0)).make('kafatasi_b')
def beyin():
    b=M();n1,n2=16,20;V=[]
    for i in range(n1+1):
        for k in range(n2): t=np.pi*i/n1;a=2*np.pi*k/n2;V.append([np.sin(t)*np.cos(a),np.cos(t),np.sin(t)*np.sin(a)])
    V=np.array(V);w=N(V,2.2,3);g=np.abs(N(V+w[:,None]*.4,3.4,4));d=1+.10*ss(0,.12,g)+.16*N(V,1.1,6);d*=1-.5*ss(.25,.0,np.abs(V[:,0]))*ss(.2,.9,V[:,1])*.4;P=V*d[:,None]*[.047,.034,.056];P[:,1]*=np.where(P[:,1]<0,.6+.5*N(V,3,9),1);F=grid(n1+1,n2);U=np.stack([V[F][...,0]*.5+.5,V[F][...,2]*.5+.5+V[F][...,1]*.2],-1)*1.6;b.add(P,F,U,'bagir');return b.make('beyin')
def bagirsak():
    b=M();r=np.random.default_rng(5);P=[np.zeros(3)];d=np.array([1.,0,0])
    for i in range(40): a=i*.62;d=np.array([np.cos(a)*1.0+.35,.16*np.sin(i*1.3),np.sin(a)*1.15])+r.normal(size=3)*.1;P.append(P[-1]+d/np.linalg.norm(d)*.021)
    P=np.array(P);P-=P.mean(0);P[:,1]=np.abs(P[:,1])*.7+.012*np.sin(np.arange(41)*.9);ra=.0145*(1+.16*np.sin(np.arange(41)*2.1)+.1*r.normal(size=41));ra[0]=ra[-1]=.004;V,F=tube(P,ra,8);U=np.stack([np.tile([0,.18,.18,0],(len(F),1))+(np.arange(len(F))%8)[:,None]*.18,(np.arange(len(F))//8)[:,None]*.16+np.array([[0,0,.16,.16]])],2);b.add(V,F,U,'bagir');return b.make('bagirsak')
def kaburga():
    b=M();r=np.random.default_rng(7)
    for i in range(4):
        t=np.linspace(-.9,.75-.2*r.random(),9);R=.105+.006*i;P=np.c_[np.sin(t)*R*1.15,np.full(9,i*.030)+t*.012,np.cos(t)*R-.07];V,F=tube(P,[.0065]*8+[.0045],6);V=(V-P.repeat(6,0))*[1,1.35,.8]+P.repeat(6,0);U=np.stack([np.tile([0,.05,.05,0],(len(F),1))+(np.arange(len(F))%6)[:,None]*.05,(np.arange(len(F))//6)[:,None]*.09+i*.21+np.array([[0,0,.09,.09]])],2);b.add(V,F,U,'kafa')
    g=[];t=np.linspace(-.8,.45,10);y=np.linspace(-.012,.105,7)
    for j in y:
        for k in t: q=.103+.007*np.sin(j*200)+.004*r.normal();g.append([np.sin(k)*q*1.12,j+k*.012,np.cos(k)*q-.07])
    g=np.array(g);F=np.array([[j*10+k,j*10+k+1,j*10+k+11,j*10+k+10] for j in range(6) for k in range(9) if r.random()>.14]);F=np.vstack([F,F[:,::-1]]);b.add(g,F,np.stack([g[F][...,0]*5,g[F][...,1]*5],-1)+.5,'gore');return b.make('kaburga')
A=[kesik,kafatasi_a,kafatasi_b,beyin,bagirsak,kaburga]
if __name__=='__main__':
    if len(sys.argv)<2:
        for f in A: bl.reset();o=f();bl.fbx(O+'fbxenv/'+f.__name__+'.fbx',[o]);print(f.__name__,sum(len(p.vertices)-2 for p in o.data.polygons))
    bl.reset()
    for i,f in enumerate(A): o=f();s=.09 if i==0 else 1.;o.scale=(s,s,s);o.location=((i%3-1)*.3,(i//3)*-.26+.1,0)
    l=bl.light('AREA',(.6,-.6,1),22,(1,.95,.9),.4);bl.look(l,(0,0,0));l=bl.light('AREA',(-1,.3,.5),12,(.7,.8,1),.4);bl.look(l,(0,0,0));bl.cam((0,-.75,.85),(0,-.03,0),38);bl.render('/tmp/gm.png',1300,900,32,(.25,.25,.27))
