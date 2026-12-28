import numpy as np,json
from prims import *
from texlib import fbm
SC=dict(celik=.4,gore=.16,asphalt=4,concrete=3,brick=2,siding_white=1.6,siding_green=1.6,planks=1.4,floorwood=1.6,shingle=2.5,corrugated=1.6,rust=2,paintmetal=2.5,gravel=2.5,leaves=2.5,grassground=3,bark=1.2,rock=3,tiles=3.6,plaster=3,glassdark=2,glasslit=2.4,coal=1.6,canvas=1,hazard=1,white=2,rubber=1,lampwarm=1,lampred=1,lampcold=1,signs=1,pinebranch=1,grassblade=1)
SG=json.load(open('/home/claude/src/signs.json'));MODELS={}
def ry(a): c,s=np.cos(a),np.sin(a);return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def rx(a): c,s=np.cos(a),np.sin(a);return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def rz(a): c,s=np.cos(a),np.sin(a);return np.array([[c,-s,0],[s,c,0],[0,0,1]])
class B:
    def __init__(s): s.p={};s.col=[];s.lights=[]
    def add(s,V,F,m,uv=None,R=None,t=(0,0,0)):
        V=np.asarray(V,'f8');F=np.asarray(F)
        if R is not None: V=V@np.asarray(R).T
        V=V+np.array(t)
        if uv is None: uv=boxuv(V,F,SC[m.split('_#')[0]])
        s.p.setdefault(m,[]).append((V,F,np.asarray(uv,'f4')));return s
    def box(s,c,z,m,ch=0,R=None,col=False):
        z=np.array(z,'f8')
        if ch: V,F=cbox((0,0,0),z,ch)
        else:
            h=z/2;V=np.array([[x,y,w] for x in(-h[0],h[0]) for y in(-h[1],h[1]) for w in(-h[2],h[2])]);F=np.array([[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]])
        uv=boxuv(V+(np.array(c) if R is None else 0),F,SC[m.split('_#')[0]]);s.add(V,F,m,uv,R,c)
        if col: s.col.append((list(map(float,c)),list(map(float,z))))
        return s
    def sign(s,k,c,w,R=None,back=True,h=None):
        u0,v0,u1,v1,a=SG[k];h=h or w/a;V=np.array([[-w/2,-h/2,.03],[w/2,-h/2,.03],[w/2,h/2,.03],[-w/2,h/2,.03]]);s.add(V,[[0,1,2,3]],'signs',[[[u0,v0],[u1,v0],[u1,v1],[u0,v1]]],R,c)
        if back: s.box(c,(w+.04,h+.04,.055),'rust',R=R)
        return s
    def merge(s,o,t=(0,0,0),yaw=0):
        R=ry(yaw)
        for m,l in o.p.items():
            for V,F,u in l: s.p.setdefault(m,[]).append((V@R.T+np.array(t),F,u))
        return s
    def data(s):
        V=[];F=[];U=[];M=[];n=0;ms=sorted(s.p)
        for i,m in enumerate(ms):
            for v,f,u in s.p[m]: V.append(v);F.append(f+n);U.append(u);M.append(np.full(len(f),i));n+=len(v)
        return np.vstack(V),np.vstack(F),np.vstack(U),np.concatenate(M),ms
def model(f): MODELS[f.__name__]=f;return f
def wall(b,p0,p1,y0,h,t,ops,out,inn):
    p0=np.array(p0,'f8');p1=np.array(p1,'f8');L=np.linalg.norm(p1-p0);d=(p1-p0)/L;n=np.array([d[1],-d[0]])
    xs=sorted({0,L,*[o[0] for o in ops],*[o[1] for o in ops]});ys=sorted({0,h,*[o[2] for o in ops],*[o[3] for o in ops]})
    P=lambda s_,y,k:[p0[0]+d[0]*s_+n[0]*k,y0+y,p0[1]+d[1]*s_+n[1]*k]
    hole=lambda a,c:any(o[0]-1e-6<=a and c<=o[1]+1e-6 for o in ops)
    for i in range(len(xs)-1):
        for j in range(len(ys)-1):
            cx=(xs[i]+xs[i+1])/2;cy=(ys[j]+ys[j+1])/2
            if any(o[0]<cx<o[1] and o[2]<cy<o[3] for o in ops): continue
            a,c,e,f=xs[i],xs[i+1],ys[j],ys[j+1]
            for k,m,sg in((0,out,1),(-t,inn,-1)):
                V=[P(a,e,k),P(c,e,k),P(c,f,k),P(a,f,k)];uv=np.array([[[a,e],[c,e],[c,f],[a,f]]])/SC[m];q=[0,1,2,3]
                nn=np.cross(np.array(V[1])-V[0],np.array(V[2])-V[1]);w=np.array([n[0],0,n[1]])*sg
                if nn@w<0: q=q[::-1];uv=uv[:,::-1]
                b.add(V,[q],m,uv)
    def cap(a,c,e,f,m,ctr):
        V=np.array([P(a,e,0),P(c,f,0),P(c,f,-t),P(a,e,-t)]);nn=np.cross(V[1]-V[0],V[2]-V[1]);q=[0,1,2,3] if nn@(np.array(ctr)-V.mean(0))>0 else [3,2,1,0];b.add(V,[q],m)
    for o in ops:
        ce=P((o[0]+o[1])/2,(o[2]+o[3])/2,-t/2)
        cap(o[0],o[1],o[3],o[3],out,ce);cap(o[0],o[0],o[2],o[3],out,ce);cap(o[1],o[1],o[2],o[3],out,ce)
        if o[2]>.05: cap(o[0],o[1],o[2],o[2],out,ce)
    R=np.array([[d[0],0,n[0]],[0,1,0],[d[1],0,n[1]]])
    for o in ops:
        k=o[4] if len(o)>4 else 'w';fr=o[5] if len(o)>5 else 'white';w=o[1]-o[0];H=o[3]-o[2];cx=(o[0]+o[1])/2
        for (sx,sy,cc,yy) in((w+.2,.1,cx,o[3]+.05),(w+.2,.1,cx,o[2]-.05),(.1,H,o[0]-.05,(o[2]+o[3])/2),(.1,H,o[1]+.05,(o[2]+o[3])/2)):
            if k in 'dD' and yy<o[2]: continue
            b.box(P(cc,yy,.02),(sx,sy,.1),fr,R=R)
        if k in 'wlb':
            g={'w':'glassdark','l':'glasslit','b':'glassdark'}[k];b.box(P(cx,(o[2]+o[3])/2,-t*.5),(w,H,.03),g,R=R)
            nx=max(1,int(round(w/.9)));ny=max(1,int(round(H/1.0)))
            for i in range(1,nx): b.box(P(o[0]+w*i/nx,(o[2]+o[3])/2,-t*.5),(.05,H,.07),fr,R=R)
            for i in range(1,ny+(ny==1)): b.box(P(cx,o[2]+H*i/max(ny,2),-t*.5),(w,.05,.07),fr,R=R)
        if k=='b':
            r=np.random.default_rng(int(abs(o[0]*91+p0[0]*7+p0[1]*13))+3)
            for i in range(int(H/.28)): b.box(P(cx+r.uniform(-.08,.08),o[2]+.14+i*.29,.09),(w+.35,.2,.04),'planks',R=R@rz(r.uniform(-.09,.09)))
        if k=='D': b.box(P(cx,(o[2]+o[3])/2,-t*.5),(w,H,.06),'rust' if fr=='rust' else 'planks',R=R)
def shell(b,w,d,h,out,inn,floor,ops,t=.25,ceil='plaster',roof=None):
    W,D=w/2,d/2;C=dict(S=((-W,D),(W,D)),N=((W,-D),(-W,-D)),E=((W,D),(W,-D)),O=((-W,-D),(-W,D)))
    for k,(a,c) in C.items():
        n=np.array([c[1]-a[1],-(c[0]-a[0])],'f8');n/=np.linalg.norm(n)
        if n@np.array([(a[0]+c[0])/2,(a[1]+c[1])/2])<0: a,c=c,a
        wall(b,a,c,0,h,t,ops.get(k,[]),out,inn)
    if out!='brick': [b.box((x*(W+.01),h/2,z*(D+.01)),(.16,h,.16),'white' if 'siding' in out else 'rust') for x in(-1,1) for z in(-1,1)]
    b.box((0,-.1,0),(w+.1,.24,d+.1),floor);b.box((0,h+.05,0),(w-.05,.1,d-.05),ceil)
def gable(b,w,d,h,rise,over=.5,m='shingle',end='siding_white',axis='x'):
    L=(w if axis=='x' else d)/2+over;S=(d if axis=='x' else w)/2;an=np.arctan2(rise,S);ln=np.hypot(rise,S)+over
    for sg in(-1,1):
        c=np.array([0,h+rise-np.sin(an)*ln/2+.08,sg*np.cos(an)*ln/2]);R=rx(sg*an);V=(2*L,.14,ln)
        if axis=='x': b.box(c,V,m,R=R)
        else: b.box(c[[2,1,0]],V,m,R=ry(np.pi/2)@rx(sg*an))
        e=(L-over)*sg;q=[[e,h,-S],[e,h,S],[e,h+rise,0]]
        if axis!='x': q=[[a[2],a[1],a[0]] for a in q]
        b.add(q,[[0,1,2,0],[2,1,0,2]],end,np.array([[[-S,0],[S,0],[0,rise],[-S,0]],[[0,rise],[S,0],[-S,0],[0,rise]]])/SC[end])
def lampbox(b,ce,s,m='lampwarm',**l):
    b.box(ce,s,m);b.lights.append(dict(p=list(map(float,ce)),**l))
def crates(b,L):
    for x,y,z,s,a in L: b.box((x,y+s/2,z),(s,s,s),'planks',.03,ry(a))
@model
def firestation():
    b=B();shell(b,14,11,4.4,'brick','plaster','concrete',dict(S=[(1,5,0,3.6,'o','rust'),(6.2,7.5,0,2.25,'o','rust'),(9.2,12.2,1,2.4,'b')],E=[(3,5,1.2,2.4,'b')],O=[(3,5,1.2,2.4,'b')]))
    b.box((0,4.75,0),(14.3,.5,11.3),'concrete',.05);b.sign('fire',(2.2,3.7,5.56),4.6);b.box((4,1.8,5.36),(4,3.6,.08),'corrugated')
    for i in range(6): b.box((-6.2+i*.72,1.0,-5.1),(.66,2,.5),'paintmetal_#7a1a16',.02)
    b.box((3.5,.45,-3.6),(3,.08,1),'planks',.01);[b.box((3.5+x,.2,-3.6+z),(.08,.45,.08),'planks') for x in(-1.4,1.4) for z in(-.4,.4)]
    b.box((6.2,1.,0),(.6,2,3),'rust',.03);[lampbox(b,(x,4.2,z),(1.4,.08,.25),'lampcold',c='cfe0ff',i=2.2,r=8,k='point') for x,z in((-3,0),(3.5,-1))];b.box((-1.5,.4,-4.6),(1.6,.8,.7),'canvas',.1);crates(b,[(5.4,0,3.8,.8,.2),(5.2,.8,3.9,.6,.5),(4.4,0,4.2,.7,1)])
    lampbox(b,(.85,2.7,5.7),(.3,.2,.2),c='ffc27a',i=3,r=9,k='point');return b
@model
def safedoor():
    b=B();b.box((.65,1.12,0),(1.28,2.22,.09),'paintmetal_#8a1f18',.02);[b.box((.65,y,.06),(1.2,.12,.05),'rust',.02) for y in(.25,1.12,2.0)];b.box((.65,1.55,.05),(.5,.14,.05),'glassdark');b.box((1.12,1.05,.1),(.08,.32,.1),'white_#30302f',.02);b.sign('safe',(.62,.68,.055),.55,back=False);return b
@model
def diner():
    b=B();shell(b,13,8,3.4,'paintmetal','plaster','tiles',dict(S=[(1,4.6,.9,2.6,'l','rust'),(5.6,7.0,0,2.3,'o','rust'),(8,12,.9,2.6,'l','rust')],E=[(2,6,.9,2.6,'l','rust')],N=[(3,4.2,0,2.2,'o','rust')]))
    b.box((0,3.75,0),(13.5,.7,8.5),'paintmetal_#8e1f1a',.12);b.box((0,.55,4.05),(13.05,.18,.1),'paintmetal_#8e1f1a');b.sign('diner',(0,4.75,4.0),7);[b.box((x,4.0,3.95),(.1,.8,.1),'rust') for x in(-3,3)]
    b.box((-1,.55,-1.6),(8,1.1,.7),'paintmetal_#a9a59a',.05);b.box((-1,1.13,-1.6),(8.2,.08,.9),'white_#3a3c3e',.03)
    for i in range(7): V,F=lathe([(.001,.72),(.2,.72),(.2,.62),(.04,.6),(.04,.05),(.2,.03),(.2,0)],12);b.add(V,F,'rust',t=(-4.4+i*1.1,0,-.8))
    for i in range(4):
        x=-5+i*3.2
        if i==2: continue
        for s in(-1,1): b.box((x+s*.75,.5,2.9),(.5,.45,1.5),'canvas_#7a1a16',.08);b.box((x+s*1.0,.9,2.9),(.16,.9,1.5),'canvas_#7a1a16',.06)
        b.box((x,.78,2.9),(.7,.06,1.4),'white_#c9c4b4',.02);b.box((x,.4,2.9),(.1,.76,.1),'rust')
    [lampbox(b,(x,2.9,1),(.35,.25,.35),c='ffb060',i=3,r=8,k='point') for x in(-4,3.5)];b.sign('open',(5.3,2,4.02),.9,back=False);b.lights.append(dict(p=[0,4.6,5.2],c='ff4030',i=4,r=11,k='point'));return b
@model
def gasstation():
    b=B();c=B();shell(c,10,6,3.2,'siding_white','plaster','tiles',dict(S=[(1,4.2,.8,2.5,'l','rust'),(5,6.3,0,2.2,'o','rust'),(7,9.4,.8,2.5,'b','rust')],E=[(4,5,0,2.1,'o','rust')]));c.box((0,3.5,0),(10.5,.5,6.5),'paintmetal_#8e1f1a',.05)
    for x in(-3,-.5): 
        c.box((x,.8,-.8),(1.8,1.6,.5),'rust',.03)
        for y in(.5,1.0,1.5): c.box((x,y,-.5),(1.8,.04,.35),'paintmetal')
    c.box((3.4,.5,-1.8),(2,1,.7),'planks',.02);c.sign('gas',(-2.4,3.5,3.32),3.6)
    b.merge(c,(0,0,-6));[lampbox(b,(x,2.95,-6),(1.2,.06,.2),'lampcold',c='cfe4ff',i=2.2,r=8,k='point') for x in(-2.5,2.5)]
    b.box((0,5.0,3.5),(11,.55,7),'paintmetal_#b8b2a0',.06);b.box((0,5.0,3.5),(11.06,.2,7.06),'paintmetal_#8e1f1a',.02);[b.box((x,2.4,3.5),(.3,4.8,.3),'paintmetal',.03,col=1) for x in(-4.2,4.2)]
    for x in(-2.4,2.4):
        b.box((x,.1,3.5),(1.1,.2,3.2),'concrete',.04)
        for z in(2.7,4.3): b.box((x,1.0,z),(.6,1.6,.45),'paintmetal_#8e1f1a',.05);b.box((x,1.95,z),(.64,.35,.48),'white',.04);b.box((x+.31,1.3,z),(.03,.4,.3),'glassdark');V,F=tube([(x+.3,1.0,z+.24),(x+.5,.5,z+.3),(x+.45,.25,z+.1),(x+.33,1.2,z+.1)],.025,6);b.add(V,F,'rubber')
    for x in(-3,0,3): lampbox(b,(x,4.7,3.5),(1.2,.05,.4),'lampcold',c='d8e8ff',i=9 if x else 5,r=11,k='spot')
    b.sign('gas',(0,5.0,7.03),3.0,back=False,h=.5);return b
def store(sg,seed,m2='brick',w=16):
    r=np.random.default_rng(seed);b=B();H=8.2;ops=[];n=int(w//5.3)
    for i in range(n): x=.8+i*w/n;ops+=[(x,x+2.6,.7,2.9,r.choice(['b','w','b'])),(x+3.1,x+4.2,0,2.4,'D')]
    k=int(w//2.6)
    for i in range(k): x=.9+i*(w-1)/k;ops.append((x,x+1.15,4.6,6.6,r.choice(['w','w','l','b','w'])))
    side=[(2,3.2,4.6,6.6,'w'),(6,7.2,4.6,6.6,'b')];shell(b,w,11,H,m2,'plaster','concrete',dict(S=ops,E=side,O=side))
    b.box((0,H+.35,5.45),(w+.5,.7,.5),'concrete',.08);b.box((0,H+.35,-5.4),(w+.3,.7,.35),'concrete');[b.box((s*(w/2),H+.35,0),(.35,.7,11),'concrete') for s in(-1,1)];b.box((0,3.55,5.6),(w+.2,.35,.3),'concrete',.05)
    for i in range(k): x=-w/2+.9+i*(w-1)/k+.575;b.box((x,6.85,5.62),(1.6,.28,.18),'concrete',.04);b.box((x,4.45,5.62),(1.5,.14,.22),'concrete',.03)
    for i in range(int(w/.8)): b.box((-w/2+.4+i*.8,H-.12,5.6),(.3,.26,.25),'concrete',.03)
    a=3.2;an=.42;b.box((-w/4+.5,3.05,6.3),(w*.42,.05,1.6),'canvas_#6a2320',R=rx(an));b.sign(sg,(w/4-.8,3.95,5.75),4.4)
    V,F=tube([(w/2-.3,H,5.62),(w/2-.3,.3,5.62),(w/2-.3,.1,5.9)],.07,7);b.add(V,F,'rust')
    lampbox(b,(-.2,3.3,5.75),(.25,.25,.25),c='ffb870',i=3,r=9,k='point');return b
@model
def store_a(): return store('hardware',3)
@model
def store_b(): return store('pharmacy',8,'siding_green',14)
@model
def store_c():
    b=store('bar',12,'brick',12);b.lights.append(dict(p=[2.2,3.9,6.6],c='ffa030',i=3,r=8,k='point'));return b
def house(m,seed,hollow):
    b=B();w,d,h=10,8,3.1;lit='l' if seed%2 else 'w'
    shell(b,w,d,h,m,'plaster','floorwood',dict(S=[(1,2.6,.9,2.4,lit),(4.3,5.4,0,2.2,'o' if hollow else 'D'),(7,8.8,.9,2.4,'b')],N=[(4.4,5.5,0,2.2,'o' if hollow else 'D'),(1.5,3,.9,2.3,'w')],E=[(3,4.4,.9,2.4,'w')],O=[(3,4.4,.9,2.4,'b')]));gable(b,w,d,h+.1,2.6,end=m)
    b.box((0,.1,5.0),(w,.2,2.2),'planks',.02);b.box((0,2.75,5.1),(w+.4,.1,2.6),'shingle',R=rx(.12));[b.box((x,1.4,6.0),(.14,2.6,.14),'white',.02) for x in(-4.8,-1.6,1.6,4.8)]
    for x0,x1 in((-4.8,-1.6),(1.6,4.8)): 
        b.box(((x0+x1)/2,1.0,6.0),(x1-x0,.08,.08),'white');b.box(((x0+x1)/2,.35,6.0),(x1-x0,.08,.06),'white');[b.box((x,.68,6.0),(.05,.62,.05),'white') for x in np.arange(x0+.2,x1,.2)]
    b.box((0,.05,6.3),(1.8,.1,.5),'planks',.02);b.box((3.2,5.2,-1.2),(.8,2.6,.8),'brick')
    if hollow:
        b.box((-3.4,.45,-2.8),(2,.8,.9),'canvas_#4a3a2c',.15);b.box((-3.4,.8,-3.3),(2,.7,.25),'canvas_#4a3a2c',.1);b.box((3,.38,1),(1.5,.06,.9),'planks',.02);[b.box((3+x,.2,1+z),(.07,.4,.07),'planks') for x in(-.65,.65) for z in(-.35,.35)];b.box((4.5,.9,-2.6),(.6,1.8,1.6),'planks',.03)
        wall(b,(0,-3.8),(0,1),0,h,.12,[(1.2,2.3,0,2.15,'o')],'plaster','plaster')
    lampbox(b,(0,2.45,4.6),(.18,.22,.18),c='ffb060',i=2.4,r=8,k='point');return b
@model
def house_a(): return house('siding_white',1,True)
@model
def house_b(): return house('siding_green',2,False)
@model
def house_c(): return house('siding_white',3,False)
@model
def church():
    b=B();w,d,h=9,16,4.6;win=[(2+i*3.4,3.2+i*3.4,1.4,3.8,'l') for i in range(4)];shell(b,w,d,h,'siding_white','plaster','floorwood',dict(S=[(3.6,5.4,0,2.7,'o')],E=win,O=win));gable(b,w,d,h+.1,3.6,axis='z')
    b.box((0,3.8,8.6),(3.4,7.6,3),'siding_white') if 0 else None
    for sx in(-1,1): b.box((sx*1.55,3.6,9.2),(.3,7.2,2.6),'siding_white')
    b.box((0,5.1,10.4),(3.4,4.2,.3),'siding_white');b.box((0,5.0,9.3),(3,.1,2.4),'plaster');b.box((0,8.4,9.3),(3.0,2.4,2.8),'siding_white');b.box((0,7.2,9.3),(3.8,.25,3.4),'white',.05);b.box((0,9.6,9.3),(3.5,.2,3.2),'white',.05)
    [b.box((0,8.4,9.3+z),(1.1,1.5,.1),'glassdark') for z in(-1.42,1.42)]
    V,F=lathe([(1.95,0),(.05,5.6)],4);b.add(V,F,'shingle',R=ry(np.pi/4),t=(0,9.7,9.3));b.box((0,15.9,9.3),(.1,1.5,.1),'rust');b.box((0,16.1,9.3),(.8,.1,.1),'rust')
    for i in range(6):
        for s in(-1,1): b.box((s*2.3,.42,4-i*1.7),(3.2,.08,.5),'planks',.02);b.box((s*2.3,.75,3.75-i*1.7),(3.2,.8,.07),'planks',.02)
    b.box((0,.6,-6.6),(1.8,1.2,.8),'planks',.04);[lampbox(b,(x,1.5,-6.4),(.08,.2,.08),c='ff9a40',i=2.5,r=8,k='point') for x in(-.6,.6)];b.sign('church',(5.8,1.4,11),2);[b.box((5.8+x,.5,11),(.1,1.2,.08),'planks') for x in(-.8,.8)];return b
@model
def headframe():
    b=B();T=17
    def bar(a,c,s=.22,m='rust'):
        a=np.array(a,'f8');c=np.array(c,'f8');d=c-a;L=np.linalg.norm(d);d/=L;u=np.cross([0,1,0] if abs(d[1])<.95 else [1,0,0],d);u/=np.linalg.norm(u);v=np.cross(d,u);b.box((a+c)/2,(s,s,L),m,R=np.stack([u,v,d],1))
    P=lambda i,y:np.array([(-1,1,1,-1)[i],0,(-1,-1,1,1)[i]])*(2.6-1.1*y/T)+[0,y,0]
    lv=[0,3.2,6.4,9.6,12.8,16]
    for i in range(4):
        bar(P(i,0),P(i,T),.3)
        for k in range(5):
            if k==0 and i==2: continue
            bar(P(i,lv[k]),P((i+1)%4,lv[k+1]),.14);bar(P((i+1)%4,lv[k]),P(i,lv[k+1]),.14);bar(P(i,lv[k+1]),P((i+1)%4,lv[k+1]),.18)
    for x in(-1,1): bar((x*1.4,15.8,-1.2),(x*2.2,0,-10),.3);[bar((-1.4-.8*t,15.8*(1-t),-1.2-8.8*t),(1.4+.8*t,15.8*(1-t),-1.2-8.8*t),.16) for t in(.25,.5,.75)]
    for x in(-.7,.7):
        t=np.linspace(0,2*np.pi,29);V,F=tube(np.c_[t*0+x,17.6+np.sin(t)*1.35,np.cos(t)*1.35],.1,7);b.add(V,F,'rust')
        for a in np.arange(6)*np.pi/6: bar((x,17.6+np.sin(a)*1.3,np.cos(a)*1.3),(x,17.6-np.sin(a)*1.3,-np.cos(a)*1.3),.06)
        V,F=tube([(x,16.4,1.35),(x,3,.6)],.03,5);b.add(V,F,'rubber');V,F=tube([(x,18.9,-.2),(x,3.5,-16)],.03,5);b.add(V,F,'rubber')
    b.box((0,17.0,0),(3.6,.2,3.8),'planks');b.box((0,19.4,0),(3.6,.12,4.2),'corrugated');[bar((x*1.6,17,z*1.8),(x*1.6,19.4,z*1.8),.14) for x in(-1,1) for z in(-1,1)]
    b.sign('mine',(0,6.6,2.55),4.4);lampbox(b,(0,19.8,0),(.25,.3,.25),'lampred',c='ff2010',i=6,r=14,k='point');lampbox(b,(0,5.2,2.7),(.7,.3,.3),c='ffd9a0',i=16,r=20,k='spot');return b
@model
def cage():
    b=B();b.box((0,.06,0),(2.7,.12,2.7),'rust');b.box((0,2.75,0),(2.7,.1,2.7),'corrugated');[b.box((x*1.3,1.4,z*1.3),(.1,2.7,.1),'hazard') for x in(-1,1) for z in(-1,1)]
    for y in np.arange(.3,2.7,.3):
        for x in(-1,1): b.box((x*1.3,y,0),(.03,.03,2.6),'rust')
        b.box((0,y,-1.3),(2.6,.03,.03),'rust')
    for q in np.arange(-1.2,1.3,.3):
        for x in(-1,1): b.box((x*1.3,1.4,q),(.03,2.6,.03),'rust')
        b.box((q,1.4,-1.3),(.03,2.6,.03),'rust')
    lampbox(b,(0,2.6,0),(.4,.08,.4),c='ffcf90',i=4,r=7,k='point');return b
@model
def tipple():
    b=B();[b.box((x,2.5,z),(.35,5,.35),'rust',.04) for x in(-4,0,4) for z in(-2.6,2.6)];c=B();shell(c,10,7,5,'corrugated','corrugated','planks',dict(S=[(1,2.4,1.5,3,'w','rust'),(4,5.4,1.5,3,'w','rust'),(7,8.4,1.5,3,'l','rust')],E=[(2,3.4,1.5,3,'w','rust')],O=[(2,3.4,1.5,3,'b','rust')]),t=.1);gable(c,10,7,5,1.8,m='corrugated',end='corrugated');b.merge(c,(0,5,0))
    an=.38;L=22;b.box((5+np.cos(an)*L/2,8.2-np.sin(an)*L/2,0),(L,2,2.2),'corrugated',R=rz(-an));[b.box((5+k,(8.2-np.tan(an)*k)/2-.6,z),(.25,8.2-np.tan(an)*k,.25),'rust') for k in(6,12) for z in(-1,1)]
    V,F=lathe([(1.4,0),(.5,-2)],4);b.add(V,F,'rust',R=ry(np.pi/4),t=(0,4.9,0));lampbox(b,(0,4.7,2.9),(.5,.3,.3),c='ffc27a',i=10,r=16,k='spot');return b
@model
def mineportal():
    b=B();[b.box((x*2.1,1.7,0),(.6,3.4,.6),'planks',.04) for x in(-1,1)];b.box((0,3.6,0),(5.4,.6,.7),'planks',.04);[b.box((x*3.6,1.9,-.5),(2.4,3.8,1),'rock') for x in(-1,1)];b.box((0,4.9,-.6),(9.6,2.2,1.2),'rock')
    for z in(-2,-4,-6): [b.box((x*2.0,1.6,z),(.4,3.2,.4),'planks',.03) for x in(-1,1)];b.box((0,3.3,z),(4.4,.4,.4),'planks',.03)
    b.box((0,1.7,-8),(4.6,3.6,.3),'rubber');[b.box((x*2.3,1.7,-4),(.2,3.6,8),'rock') for x in(-1,1)];b.box((0,3.6,-4),(4.8,.2,8),'rock');b.sign('danger',(1.9,2,.42),1.0);return b
@model
def lamppost():
    b=B();V,F=lathe([(.16,0),(.14,.3),(.09,.5),(.07,5.6)],10);b.add(V,F,'rust');V,F=tube([(0,5.5,0),(0,6.1,.15),(0,6.35,.7),(0,6.3,1.5)],.055,7);b.add(V,F,'rust');b.box((0,6.28,1.7),(.34,.16,.75),'paintmetal_#45484a',.05);lampbox(b,(0,6.18,1.75),(.24,.04,.5),c='ffb45e',i=22,r=15,k='spot');return b
@model
def lamppost_off():
    b=lamppost();b.lights=[];b.p={k:(v if k!='lampwarm' else []) for k,v in b.p.items() if k!='lampwarm'};return b
@model
def powerpole():
    b=B();V,F=lathe([(.17,0),(.12,9.5),(.001,9.55)],9);b.add(V,F,'bark');b.box((0,8.9,.16),(2.4,.14,.12),'planks');b.box((0,8.1,.16),(1.8,.14,.12),'planks');[b.box((x,9.05,.16),(.08,.18,.08),'white') for x in(-1.1,-.4,.4,1.1)];V,F=lathe([(.001,.9),(.24,.88),(.26,.8),(.26,.1),(.2,0),(.001,0)],14);b.add(V,F,'paintmetal_#6a6e6c',t=(.42,6.8,0));return b
@model
def wires():
    b=B()
    for x in(-1.1,-.4,.4,1.1): t=np.linspace(0,1,14);V,F=tube(np.c_[t*0+x,9.15-1.5*4*t*(1-t),t*24+.16],.018,4);b.add(V,F,'rubber')
    return b
def carbody(kind,col):
    b=B();pk=kind=='pickup';L=5.3 if pk else 4.7;w=.96 if pk else .9;ax=(1.62,-1.72) if pk else (1.42,-1.36);wr=.38 if pk else .33;ar=wr+.09
    if pk: roof=lambda z:np.interp(z,[-.42,-.36,.75,1.35],[1.12,1.82,1.82,1.12]);belt=lambda z:np.interp(z,[-2.65,1.3,2.5,2.65],[1.12,1.12,1.0,.92]);cab=(-.42,1.35)
    else: roof=lambda z:np.interp(z,[-1.75,-.95,.35,1.15],[.95,1.4,1.42,.95]);belt=lambda z:np.interp(z,[-2.35,-1.75,1.15,2.2,2.35],[.84,.95,.95,.8,.7]);cab=(-1.75,1.15)
    zs=sorted({*np.linspace(-L/2,L/2,24).round(3),*[round(a+ar*np.cos(t),3) for a in ax for t in np.linspace(0,np.pi,11)],*cab,*([-.36,.75] if pk else [-.95,.35])});V=[];n=0
    for z in zs:
        sl=.3 if pk else .22
        for a in ax:
            if abs(z-a)<ar: sl=max(sl,wr+np.sqrt(max(0,ar*ar-(z-a)**2)))
        e=1-.10*(abs(z)/(L/2))**6;bt=belt(z);rf=max(roof(z) if cab[0]<=z<=cab[1] else bt,bt);mid=max(sl+.02,(sl+bt)*.5+.05);k=(rf-bt);tw=w*e
        half=[(tw*.93,sl),(tw*.985,min(sl+.12,mid)),(tw,mid),(tw*.985,bt-.06),(tw*.95,bt),(tw*(.95-.26*k),bt+k*.86+.0),(tw*(.86-.28*k),bt+k*.97),(0.35*tw,bt+k+.02),]
        row=half+[(-x,y) for x,y in half[::-1]];V+= [(x,y,z) for x,y in row];n=len(row)
    V=np.array(V);m=len(zs);Fp=[];Fg=[];h=n//2
    for i in range(m-1):
        zc=(zs[i]+zs[i+1])/2;inn=cab[0]<zc<cab[1]
        for k in range(n-1):
            q=[i*n+k,i*n+k+1,(i+1)*n+k+1,(i+1)*n+k];kk=min(k,n-2-k);g=False
            if inn:
                piz=(-.36,.75) if pk else (-.95,.35)
                if kk==4: g=not any(abs(zc-p)<.07 for p in((piz[0]+piz[1])/2,))
                if kk in(5,6,7) and not (piz[0]<zc<piz[1]): g=True
            (Fg if g else Fp).append(q)
    for i in(0,m-1): 
        for k in range(h-1): q=[i*n+k,i*n+k+1,i*n+n-2-k,i*n+n-1-k];Fp.append(q if i else q[::-1])
    P='paintmetal_#'+col;b.add(V,Fp,P);b.add(V,Fg,'glassdark')
    if pk: b.box((0,1.145,-1.55),(1.5,.02,1.9),'rubber');[b.box((x*.86,1.18,-1.55),(.12,.12,2.1),P,.03) for x in(-1,1)];b.box((0,1.18,-2.58),(1.8,.12,.1),P,.03)
    b.box((0,.42,0),(w*1.5,.25,L*.86),'rubber')
    for a in ax:
        for s in(-1,1):
            pr=[(.001,.1),(wr*.5,.1),(wr*.62,.12),(wr*.66,.13)];Vv,F=lathe(pr,18,'x');R=ry(np.pi if s<0 else 0);b.add(Vv,F,'paintmetal_#8a8c8c',R=R,t=(s*(w-.13),wr,a));b.add(Vv[:, :],F[:, ::-1],'paintmetal_#8a8c8c',R=R,t=(s*(w-.13),wr,a))
            pr=[(wr*.62,.1),(wr*.7,.13),(wr*.95,.12),(wr,.06),(wr,-.1),(wr*.9,-.13),(.001,-.13)];Vv,F=lathe(pr,22,'x');b.add(Vv,F,'rubber',R=R,t=(s*(w-.13),wr,a));b.add(Vv,F[:, ::-1],'rubber',R=R,t=(s*(w-.13),wr,a))
    yb=.5 if not pk else .58;b.box((0,yb,L/2+.02),(w*1.98,.2,.18),'paintmetal_#6d7072',.06);b.box((0,yb,-L/2-.02),(w*1.98,.2,.18),'paintmetal_#6d7072',.06);yl=belt(L/2)-.14
    b.box((0,yl,L/2+.0),(w*1.0,.17,.05),'rubber',.02);[b.box((0,yl-.05+.05*i,L/2+.03),(w*.98,.015,.02),'paintmetal') for i in range(3)]
    for s in(-1,1): b.box((s*w*.72,yl,L/2+.005),(.34,.17,.06),'white_#c8ccc8',.03);b.box((s*w*.78,belt(-L/2)-.13,-L/2-.005),(.24,.16,.06),'white_#6a100c',.02);b.box((s*(w+.1),belt(.9)+.1,.85),(.16,.13,.08),P,.03)
    b.sign('plate',(0,yb+.02,L/2+.1),.32,back=False);dz=((-.38,.72,.05) if pk else (-.95,.02,.95))
    for s in(-1,1):
        for z in dz[:1]+dz[2:]: b.box((s*(w-.006),.72,z),(.012,.62,.014),'rubber')
        b.box((s*(w+.0),.88,dz[0]+.22 if pk else -.12),(.03,.03,.16),'paintmetal_#6d7072',.01)
    return b,L,w
@model
def sedan_a(): return carbody('sedan','4a5a68')[0]
@model
def sedan_b(): return carbody('sedan','6b1f1a')[0]
@model
def pickup_a(): return carbody('pickup','3f4a38')[0]
@model
def pickup_b(): return carbody('pickup','8a7a55')[0]
@model
def policecar():
    b=carbody('sedan','23262b')[0];b.box((0,1.48,-.3),(1.1,.08,.3),'rubber',.02);lampbox(b,(-.32,1.56,-.3),(.42,.1,.24),'lampred',c='ff2010',i=5,r=10,k='flash');b.box((.32,1.56,-.3),(.42,.1,.24),'white_#2038a0');[b.box((s*.905,.72,-.45),(.01,.34,.95),'white') for s in(-1,1)];return b
@model
def coaltruck():
    b=B();b.box((0,1.0,-1),(1.0,.35,9),'rust');b.box((0,1.9,3.9),(2.4,1.9,1.9),'paintmetal_#8a4a1c',.18);b.box((0,1.5,5.2),(2.0,1.2,1.2),'paintmetal_#8a4a1c',.16);b.box((0,2.35,4.88),(2.1,.8,.05),'glassdark');[b.box((s*1.21,2.35,4.0),(.03,.7,1.1),'glassdark') for s in(-1,1)];b.box((0,1.4,5.83),(1.4,.9,.06),'rubber');b.box((0,.7,5.95),(2.5,.35,.25),'paintmetal_#6d7072',.05)
    for s in(-1,1): b.box((s*1.25,2.5,-1.7),(.1,1.9,6.6),'rust',.02);[b.box((s*1.33,2.5,-4.6+i*1.0),(.1,1.9,.12),'rust') for i in range(7)];b.box((s*.8,1.35,5.85),(.28,.28,.06),'white',.03)
    [b.box((0,2.5,z),(2.5,1.9,.1),'rust') for z in(-5,1.6)];b.box((0,1.6,-1.7),(2.5,.1,6.6),'rust');xs,zs=np.linspace(-1.2,1.2,9),np.linspace(-4.9,1.5,18);X,Z=np.meshgrid(xs,zs);pp=np.dstack([X,Z,X*0]);Y=3.2+.45*(1-(X/1.2)**2)+.2*fbm(pp,1.5,3);V=np.dstack([X,Y,Z]).reshape(-1,3);F=[[i*9+k,(i+1)*9+k,(i+1)*9+k+1,i*9+k+1] for i in range(17) for k in range(8)];b.add(V,F,'coal')
    for z in(4.9,-2.6,-3.8):
        for s in(-1,1):
            for q in((0,1)[:1 if z>0 else 2]): V,F=lathe([(.001,.1),(.3,.1),(.34,.16),(.5,.14),(.52,.05),(.52,-.1),(.45,-.14),(.001,-.14)],20,'x');R=ry(np.pi if s<0 else 0);t=(s*(1.1-q*.32),.52,z);b.add(V,F,'rubber',R=R,t=t);b.add(V,F[:, ::-1],'rubber',R=R,t=t)
    return b
@model
def dumpster():
    b=B();P='paintmetal_#2f4a3a';b.box((0,.75,0),(2.1,1.1,1.2),P,.03);[b.box((x,.75,.63),(.08,1.1,.08),P,.02) for x in(-.9,-.3,.3,.9)];b.box((0,1.36,-.05),(2.15,.07,1.25),'rubber',.02,rx(.08));[b.box((x,.1,z),(.12,.2,.12),'rubber') for x in(-.9,.9) for z in(-.45,.45)];return b
@model
def barrel():
    b=B();r=.3;pr=[(.001,.84),(r*.92,.84),(r*.95,.88),(r,.87),(r,.6),(r*1.05,.58),(r,.56),(r,.32),(r*1.05,.3),(r,.28),(r,.0),(.001,0)];V,F=lathe(pr,20);b.add(V,F,'rust');return b
@model
def fuelbarrel():
    b=B();r=.3;pr=[(.001,.84),(r*.92,.84),(r*.95,.88),(r,.87),(r,.6),(r*1.05,.58),(r,.56),(r,.32),(r*1.05,.3),(r,.28),(r,.0),(.001,0)];V,F=lathe(pr,20);b.add(V,F,'paintmetal_#a02018');V,F=lathe([(r*1.01,.52),(r*1.01,.37)],20);b.add(V,F,'hazard');return b
@model
def crate(): return B().box((0,.4,0),(.76,.76,.76),'planks',.02).box((0,.76,0),(.84,.08,.84),'planks',.02).box((0,.04,0),(.84,.08,.84),'planks',.02).box((.38,.4,0),(.06,.7,.14),'planks').box((-.38,.4,0),(.06,.7,.14),'planks').box((0,.4,.38),(.14,.7,.06),'planks').box((0,.4,-.38),(.14,.7,.06),'planks')
@model
def pallet():
    b=B();[b.box((x,.13,0),(.13,.025,1.1),'planks') for x in np.linspace(-.55,.55,7)];[b.box((0,.06,z),(1.2,.1,.09),'planks') for z in(-.5,0,.5)];return b
@model
def sandbags():
    b=B();r=np.random.default_rng(4)
    for y in range(4):
        for i in range(5-(y%2)): b.box((-1.1+i*.55+(y%2)*.27,.11+y*.19,r.uniform(-.03,.03)),(.58,.22,.36),'canvas_#6b6248',.1,ry(r.uniform(-.12,.12)))
    return b
@model
def barrier():
    b=B();q=np.array([(-.3,0),(-.3,.08),(-.12,.3),(-.09,.82),(.09,.82),(.12,.3),(.3,.08),(.3,0)]);n=8;V=np.array([[x,p[1],p[0]] for x in(-1.2,1.2) for p in q]);F=[[i,i+8,(i+1)%8+8,(i+1)%8] for i in range(8)]+[[0,1,6,7],[1,2,5,6],[2,3,4,5],[15,14,9,8],[14,13,10,9],[13,12,11,10]];b.add(V,F,'concrete');b.box((0,.66,.105),(1.6,.2,.02),'hazard',R=rx(-.05));return b
@model
def roadblock():
    b=B();[b.box((x,.55,z),(.06,1.1,.06),'planks',R=rx(.18*np.sign(z))) for x in(-1,1) for z in(-.18,.18)];[b.box((0,y,.12),(2.4,.2,.03),'hazard') for y in(.6,.95)];lampbox(b,(.9,1.18,.1),(.16,.18,.12),'lampred',c='ff5020',i=2.5,r=7,k='flash');b.sign('danger',(-.1,1.45,.1),.6);return b
@model
def fence():
    b=B();[b.box((x,1.1,0),(.06,2.2,.06),'rust') for x in(-1.5,1.5)];[b.box((0,y,0),(3,.045,.045),'rust') for y in(.08,2.15)];n=13
    for i in range(-n,n+1):
        for s in(-1,1):
            a=np.array([i*.23,0]);x0,x1=i*.23-s*1.05,i*.23+s*1.05;y0,y1=.08,2.15
            c0=np.clip([x0,x1],-1.5,1.5);t=(c0-x0)/(x1-x0);t=np.clip(t,0,1)
            if abs(c0[1]-c0[0])<.05: continue
            V,F=tube([(c0[0],y0+(y1-y0)*t[0],0),(c0[1],y0+(y1-y0)*t[1],0)],.008,3);b.add(V,F,'paintmetal')
    return b
@model
def guardrail():
    b=B();q=np.array([(0,.45),(.06,.5),(.0,.56),(.0,.6),(.06,.66),(0,.72)]);V=np.array([[x,p[1],p[0]+.08] for x in(-2,2) for p in q]);F=np.array([[i,i+6,i+7,i+1] for i in range(5)]);b.add(V,F,'paintmetal');b.add(V,F[:, ::-1],'paintmetal');[b.box((x,.38,0),(.12,.76,.12),'planks') for x in(-1.6,0,1.6)];return b
@model
def welcomesign():
    b=B();b.sign('welcome',(0,2.2,.1),4);[b.box((x,1.6,-.05),(.2,3.4,.2),'planks',.03) for x in(-1.7,1.7)];return b
@model
def minecart():
    b=B();V,F=lathe([(.62,0),(.86,.75),(.9,.75),(.9,.8),(.82,.8),(.58,.08),(.001,.08)],4);b.add(V,F,'rust',R=ry(np.pi/4),t=(0,.35,0));b.box((0,.3,0),(.7,.1,1.3),'rust')
    for x in(-.42,.42):
        for z in(-.4,.4): V,F=lathe([(.001,.04),(.2,.04),(.2,-.02),(.24,-.03),(.24,-.05),(.001,-.05)],14,'x');b.add(V,F,'rust',t=(x,.2,z));b.add(V,F[:, ::-1],'rust',t=(x,.2,z))
    V,F=lathe([(.001,.35),(.35,.22),(.62,0)],9);b.add(V,F,'coal',t=(0,1.0,0));return b
@model
def rails():
    b=B();[b.box((x,.12,0),(.07,.12,6),'rust') for x in(-.45,.45)];[b.box((0,.03,z),(1.5,.1,.2),'planks') for z in np.arange(-2.7,3,.6)];return b
@model
def generator():
    b=B();b.box((0,.75,0),(1.2,1.1,2),'paintmetal_#c49a16',.06);b.box((0,.1,0),(1.3,.2,2.1),'rubber',.03);[b.box((.61,.75,-.6+i*.12),(.02,.6,.06),'rubber') for i in range(8)];V,F=tube([(.3,1.2,-.7),(.3,1.8,-.7),(.3,1.9,-.9)],.05,7);b.add(V,F,'rust');b.box((-.61,.95,.55),(.04,.4,.5),'rubber',.01);b.box((-.64,1.02,.55),(.02,.08,.08),'lampred');b.sign('elev',(0,.8,1.03),.8,back=False);return b
@model
def floodlight():
    b=B();[b.box((x*.35,.9,z*.35),(.05,1.9,.05),'rust',R=rx(-z*.18)@rz(x*.18)) for x,z in((-1,-1),(1,-1),(0,1.2))];V,F=tube([(0,1.7,0),(0,3.3,0)],.04,7);b.add(V,F,'rust');b.box((0,3.3,0),(1.2,.06,.06),'rust')
    for x in(-.35,.35): b.box((x,3.42,.06),(.5,.36,.16),'paintmetal_#33363a',.03,rx(.35))
    [lampbox(b,(x,3.39,.15),(.42,.28,.03),'lampcold',c='e4efff',i=14,r=18,k='spot') for x in(-.35,.35)];return b
@model
def bench():
    b=B();[b.box((0,.45,z),(1.6,.04,.1),'planks',.01) for z in(-.15,0,.15)];[b.box((0,.65+i*.14,-.26),(1.6,.1,.04),'planks',.01) for i in range(2)];[b.box((x,.25,0),(.06,.5,.45),'rust') for x in(-.65,.65)];return b
@model
def hydrant():
    b=B();V,F=lathe([(.001,.75),(.06,.74),(.12,.66),(.14,.6),(.11,.58),(.11,.1),(.16,.08),(.16,0)],14);b.add(V,F,'paintmetal_#a02018');b.box((0,.42,0),(.36,.1,.1),'paintmetal_#a02018',.02);return b
@model
def mailbox():
    b=B();b.box((0,.75,0),(.5,.9,.5),'paintmetal_#22365a',.08);b.box((0,1.2,0),(.5,.12,.46),'paintmetal_#22365a',.05);[b.box((x*.2,.15,z*.2),(.06,.3,.06),'rust') for x in(-1,1) for z in(-1,1)];return b
def blob(seed,s,m,fr=.9,amp=.5,n=14):
    u=np.linspace(0,np.pi,n);v=np.linspace(0,2*np.pi,2*n,endpoint=False);V=np.array([[np.sin(a)*np.cos(c),np.cos(a),np.sin(a)*np.sin(c)] for a in u for c in v]);k=2*n;F=[[i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j] for i in range(n-1) for j in range(k)];d=1+amp*fbm(V+seed*7,fr,4,mode=0,seed=seed)*2;d=np.round(d*9)/9*.35+d*.65;V=V*d[:,None]*np.array(s);b=B();b.add(V,F,m,t=(0,s[1]*.45,0));return b
@model
def rock_a(): return blob(1,(1.1,.75,.9),'rock')
@model
def rock_b(): return blob(2,(1.9,1.5,1.5),'rock')
@model
def rock_c(): return blob(3,(.5,.35,.6),'rock',n=9)
@model
def coalpile():
    b=blob(5,(4,2.1,3.6),'coal',1.5,.25,18);return b
def pine(seed,h,cards,low=.16):
    r=np.random.default_rng(seed);b=B();t=np.linspace(0,1,9);p=np.c_[np.sin(t*2+seed)*.12,t*h,np.cos(t*2.3+seed)*.12-.1];V,F=tube(p,.19*h/9*(1-t)**.8+.012,8);b.add(V,F,'bark')
    for i in range(cards):
        u=(i+.5)/cards;y=h*(low+(1-low)*u**.92);L=(1-u)**.8*h*.27+.45;a=i*2.399+r.uniform(-.3,.3);dr=.30+.35*(1-u)+r.uniform(-.1,.1);W=L*.82
        pts=[]
        for j in range(4):
            k=j/3;c=np.array([0,-np.sin(dr)*L*k-.18*L*k*k+.1*L*k,np.cos(dr)*L*k]);pts+= [c+[-W/2,-.10*L*(1 if 1 else 0),0],c+[0,.03*L,0],c+[W/2,-.10*L,0]]
        V=np.array(pts);F=[];uv=[]
        for j in range(3):
            for s in range(2): q=[j*3+s,j*3+s+1,(j+1)*3+s+1,(j+1)*3+s];F.append(q);uv.append([[s/2,j/3],[(s+1)/2,j/3],[(s+1)/2,(j+1)/3],[s/2,(j+1)/3]])
        b.add(V,F,'pinebranch',uv,ry(a),(np.interp(y,p[:,1],p[:,0]),y,np.interp(y,p[:,1],p[:,2])))
    return b
@model
def pine_a(): return pine(1,11,64)
@model
def pine_b(): return pine(2,8,52,.08)
@model
def pine_c(): return pine(3,14,70,.3)
@model
def deadtree():
    b=B();r=np.random.default_rng(6)
    def br(p,d,L,w,k):
        q=[p]
        for i in range(5): d=d+r.normal(0,.16,3)+[0,.05,0];d/=np.linalg.norm(d);q.append(q[-1]+d*L/5)
        V,F=tube(q,np.linspace(w,w*.45,6),6 if k<2 else 4);b.add(V,F,'bark')
        if k<3:
            for i in range(3 if k else 5): j=r.integers(2,6);n=d+r.normal(0,.75,3);n[1]=abs(n[1])*.6+.15;br(q[j],n/np.linalg.norm(n),L*r.uniform(.45,.68),w*.45,k+1)
    br(np.zeros(3),np.array([0,1,0.]),4.6,.2,0);return b
def cards(n,s,m,seed,R0=.3):
    r=np.random.default_rng(seed);b=B()
    for i in range(n):
        a=i*np.pi/n*2.1+r.uniform(0,.5);w=s*r.uniform(.8,1.2);o=r.normal(0,R0,2);V=[[-w/2,0,0],[w/2,0,0],[w/2,w*.9,.15*w],[-w/2,w*.9,.15*w]];b.add(V,[[0,1,2,3]],m,[[[0,0],[1,0],[1,1],[0,1]]],ry(a),(o[0],-.03,o[1]))
    return b
@model
def grass_a(): return cards(5,.75,'grassblade',1,.18)
@model
def grass_b(): return cards(8,1.15,'grassblade',2,.35)
@model
def fern():
    b=B();r=np.random.default_rng(3)
    for i in range(9):
        L=r.uniform(.6,.95);pts=[];a=i*2*np.pi/9+r.uniform(-.2,.2)
        for j in range(4): k=j/3;c=np.array([0,np.sin(k*2.0)*L*.55,L*k]);pts+=[c+[-.22*L,0,0],c+[.22*L,0,0]]
        b.add(pts,[[j*2,j*2+1,j*2+3,j*2+2] for j in range(3)],'pinebranch',[[[0,j/3],[1,j/3],[1,(j+1)/3],[0,(j+1)/3]] for j in range(3)],ry(a))
    return b
@model
def pistol():
    b=B();K='paintmetal_#2a2c30';b.box((0,.02,.045),(.026,.032,.2),K,.004);b.box((0,-.006,.04),(.024,.024,.17),'rubber',.004);b.box((0,-.07,-.045),(.028,.12,.05),'rubber',.008,rx(-.22));V,F=tube([(0,-.02,.03),(0,-.05,.035),(0,-.055,-.005),(0,-.05,-.03)],.004,6);b.add(V,F,K);b.box((0,-.03,.005),(.006,.02,.006),K);V,F=tube([(0,.02,.13),(0,.02,.155)],.008,10);b.add(V,F,'rust');[b.box((s*.0135,.022,-.035+i*.007),(.001,.02,.003),'rubber') for i in range(6) for s in(-1,1)];b.box((0,.04,-.045),(.014,.008,.008),K);b.box((0,.04,.135),(.004,.008,.006),K);return b
@model
def shotgun():
    b=B();K='paintmetal_#26282b';V,F=lathe([(.001,.62),(.007,.62),(.012,.62),(.012,.0)],14,'z');b.add(V,F,K,t=(0,.028,.14));V,F=lathe([(.001,.5),(.011,.49),(.0115,0)],14,'z');b.add(V,F,K,t=(0,-.004,.14));b.box((0,.012,.03),(.036,.066,.24),K,.008);b.box((0,-.004,.36),(.04,.042,.17),'planks',.012);[b.box((0,-.004,.30+i*.018),(.043,.038,.006),'rubber') for i in range(8)]
    b.box((0,-.045,-.16),(.034,.06,.2),'planks',.012,rx(-.28));b.box((0,-.085,-.33),(.036,.115,.2),'planks',.014,rx(-.1));b.box((0,-.095,-.435),(.036,.125,.016),'rubber',.005,rx(-.1));V,F=tube([(0,-.02,.06),(0,-.055,.055),(0,-.055,.0),(0,-.03,-.03)],.004,6);b.add(V,F,K);b.box((.0185,.02,.05),(.002,.022,.07),'rust');V,F=lathe([(.001,.004),(.003,.002),(.003,-.004)],8);b.add(V,F,'lampwarm',t=(0,.044,.75));return b
@model
def rifle():
    b=B();K='paintmetal_#2b2d2f';b.box((0,.01,.03),(.036,.06,.26),K,.007);b.box((0,.012,.27),(.042,.05,.24),'rubber',.012);[b.box((s*.0215,.014,.18+i*.028),(.002,.02,.014),K) for i in range(8) for s in(-1,1)];V,F=lathe([(.001,.3),(.006,.3),(.011,.3),(.011,.24),(.008,.235),(.008,0)],12,'z');b.add(V,F,K,t=(0,.016,.39));b.box((0,.047,.12),(.018,.012,.5),K,.003);[b.box((0,.054,-.1+i*.02),(.018,.004,.01),K) for i in range(23)]
    b.box((0,-.085,.07),(.026,.15,.055),K,.006,rx(.14));b.box((0,-.075,-.075),(.03,.105,.042),'rubber',.009,rx(-.3));V,F=lathe([(.014,.17),(.014,0)],10,'z');b.add(V,F,K,t=(0,.012,-.27));b.box((0,-.012,-.3),(.034,.085,.12),'rubber',.01);b.box((0,-.02,-.365),(.034,.12,.016),'rubber',.005);b.box((0,.062,.03),(.034,.008,.06),K,.002);b.box((0,.0985,.03),(.034,.005,.06),K,.002);[b.box((x*.0155,.08,.03),(.003,.034,.06),K,.001) for x in(-1,1)];b.box((0,.0675,.052),(.005,.003,.004),'lampred');V,F=tube([(0,-.02,.03),(0,-.05,.03),(0,-.05,-.02),(0,-.02,-.05)],.004,6);b.add(V,F,K);b.box((.027,.02,.34),(.02,.024,.07),K,.006);b.box((.027,.02,.377),(.014,.016,.003),'lampcold');return b
@model
def dynamite():
    b=B();[b.add(*lathe([(.001,.2),(.018,.2),(.019,.195),(.019,.005),(.018,0),(.001,0)],12),'canvas_#8e2a1c',t=(.02*np.cos(a),0,.02*np.sin(a))) for a in np.arange(3)*2.094];V,F=lathe([(.042,.12),(.042,.08)],14);b.add(V,F,'rubber');V,F=tube([(0,.2,0),(.01,.24,.01),(.03,.27,0),(.02,.3,-.02)],.003,5);b.add(V,F,'canvas');b.box((.045,.1,0),(.02,.05,.035),'rubber',.004);b.box((.056,.11,0),(.002,.01,.01),'lampred');return b
@model
def medkit():
    b=B();b.box((0,.1,0),(.36,.2,.14),'canvas_#9a2018',.03);b.box((0,.1,.072),(.1,.03,.006),'white');b.box((0,.132,.072),(.03,.034,.006),'white');b.box((0,.068,.072),(.03,.034,.006),'white');V,F=tube([(-.07,.2,0),(-.06,.235,0),(.06,.235,0),(.07,.2,0)],.009,6);b.add(V,F,'rubber');b.box((0,.155,0),(.362,.008,.142),'rubber');return b
@model
def ammobox():
    b=B();b.box((0,.11,0),(.42,.22,.2),'paintmetal_#4a4f35',.012);b.box((0,.225,0),(.44,.03,.22),'paintmetal_#4a4f35',.01);V,F=tube([(-.08,.24,0),(-.07,.28,0),(.07,.28,0),(.08,.24,0)],.007,6);b.add(V,F,'rust');b.box((0,.12,.101),(.2,.08,.002),'hazard');return b
@model
def shelltable():
    b=B();b.box((0,.82,0),(2,.06,.8),'planks',.01);[b.box((x,.4,z),(.07,.8,.07),'planks') for x in(-.9,.9) for z in(-.3,.3)];return b
@model
def helmet():
    b=B();K='paintmetal_#2b2d2f';V,F=lathe([(max(1e-3,.128*np.cos(t)),.15*np.sin(t)) for t in np.linspace(np.pi/2,-.12,9)]+[(.133,-.022),(.133,-.034),(.122,-.034),(.118,.0)],22);V=V*[1,1,1.18];b.add(V,F,K,t=(0,.045,.0))
    b.box((0,.0,-.105),(.2,.11,.05),K,.02);[b.box((x*.122,-.01,-.01),(.022,.1,.12),K,.01) for x in(-1,1)]
    t=np.linspace(-1.05,1.05,9);P=[];
    for y,r in((.075,.158),(-.075,.165)): P+=[(r*np.sin(a),y,r*np.cos(a)*1.02) for a in t]
    P=np.array(P);n=len(t);F=np.array([[i,i+1,n+i+1,n+i] for i in range(n-1)]);F=np.vstack([F,F[:,::-1]]);b.add(P,F,'glassdark',t=(0,.02,.0));b.box((0,.098,.155),(.2,.02,.02),K,.006);return b
def meat(seed,s):
    r=np.random.default_rng(seed);b=B();m=9;V=[];F=[]
    for i in range(m+1):
        for k in range(12):
            a,t=k/12*2*np.pi,i/m*np.pi;d=np.array([np.sin(t)*np.cos(a),np.cos(t),np.sin(t)*np.sin(a)]);V.append(d)
    V=np.array(V);w=r.normal(size=(7,3))*3.2;ph=r.uniform(0,6,7);q=1+.17*sum(np.sin(V@w[j]+ph[j]) for j in range(7))/1.6;V=V*q[:,None]*np.array(s)
    for i in range(m):
        for k in range(12): F.append([i*12+k,(i*12+(k+1)%12),(i+1)*12+(k+1)%12,(i+1)*12+k])
    b.add(V,np.array(F)[:,::-1],'gore');return b
@model
def gib_a(): return meat(1,(.05,.035,.04))
@model
def gib_b(): return meat(2,(.035,.06,.03))
@model
def gib_c(): return meat(3,(.028,.024,.05))
@model
def stump(): return meat(5,(.062,.045,.062))
def blade(prof,th,edge,mat='celik'):
    # prof: (z,ust y,alt y) kesit listesi; alt taraf keskin
    b=B();V=[];F=[]
    for z,u,l in prof: m=u+(l-u)*edge;V+=[(-th/2,u,z),(th/2,u,z),(th/2,m,z),(0,l,z),(-th/2,m,z)]
    n=len(prof)
    for i in range(n-1):
        for k in range(5): a=i*5+k;c=i*5+(k+1)%5;F.append([a,a+5,c+5,c])
    F.append([0,1,2,3]);F.append([0,3,4,4]);e=(n-1)*5;F.append([e+3,e+2,e+1,e]);F.append([e+4,e+3,e,e]);b.add(np.array(V,float),np.array(F),mat);return b
def grip(b,z0,z1,r,mat,n=9,sx=.72):
    for i in range(n):
        z=z0+(z1-z0)*(i+.5)/n;V,F=lathe([(.001,(z1-z0)/n*1.02),(r*.92,(z1-z0)/n*1.02),(r,(z1-z0)/n*.5),(r*.92,0),(.001,0)],12,'z');V=V*[sx,1.15,1];b.add(V,F,mat,t=(0,0,z))
@model
def katana():
    t=np.linspace(0,1,15);b=blade([(.1+.7*q,.013+.05*q*q,(-.017+.05*q*q) if q<.94 else (.055+(.013+.05-.055)*0-.02*(1-(q-.94)/.06))) for q in t],.0065,.72);grip(b,-.17,.085,.0155,'rubber',11);V,F=lathe([(.001,.007),(.036,.007),(.038,.0035),(.036,0),(.001,0)],22,'z');b.add(V,F,'paintmetal_#2b2d2f',t=(0,0,.088));b.box((0,0,-.172),(.024,.036,.018),'paintmetal_#2b2d2f',.004);return b
@model
def pala():
    b=blade([(.06,.016,-.02),(.12,.018,-.024),(.25,.02,-.032),(.38,.022,-.044),(.46,.02,-.05),(.505,.008,-.044),(.53,-.012,-.03)],.004,.7);grip(b,-.085,.06,.017,'rubber',6);b.box((0,-.004,-.086),(.022,.05,.022),'rubber',.006);return b
@model
def balta():
    b=B();P=[(0,0,-.3),(0,-.012,-.18),(0,-.004,0),(0,.004,.25),(0,0,.5)];V,F=tube(P,.0165,10);b.add(V*[.8,1.25,1],F,'paintmetal_#a8761a');V,F=tube([(0,.0,-.302),(0,-.0121,-.18),(0,-.0095,-.1)],.0176,10);b.add(V*[.84,1.25,1],F,'rubber');h=blade([(-.052,.03,-.02),(-.04,.03,-.06),(-.046,.03,-.115),(.05,.03,-.115),(.044,.03,-.06),(.05,.03,-.02)],.03,.5) if 0 else None
    V=[];F=[];S=[(.03,.017,.034),(-.03,.016,.032),(-.075,.010,.044),(-.102,.0056,.0535)]
    for y,x,z in S: V+=[(-x,y,-z),(x,y,-z),(x,y,z),(-x,y,z)]
    for i in range(3):
        for k in range(4): a=i*4+k;c=i*4+(k+1)%4;F.append([a,c,c+4,a+4])
    F.append([3,2,1,0]);F.append([12,13,14,15]);V=np.array(V)+[0,0,.45];b.add(V[:],np.array(F),'paintmetal_#7a1a16');V2=[];F2=[]
    y0,y1=-.1,-.146
    V2=np.array([(-.0058,y0,-.054),(.0058,y0,-.054),(.0058,y0,.054),(-.0058,y0,.054),(0,y1,-.068),(0,y1,.068)])+[0,0,.45];b.add(V2,np.array([[0,1,4,4],[2,3,5,5],[1,2,5,4],[3,0,4,5],[0,3,2,1]]),'celik');b.box((0,.06,.45),(.02,.07,.03),'paintmetal_#7a1a16',.004);return b
@model
def bicak():
    b=blade([(.055,.014,-.014),(.1,.014,-.016),(.15,.012,-.017),(.185,.004,-.014),(.21,-.008,-.0105)],.0042,.6);grip(b,-.07,.045,.0145,'rubber',7);b.box((0,0,.05),(.014,.055,.01),'paintmetal_#2b2d2f',.003);b.box((0,0,-.071),(.022,.032,.014),'paintmetal_#2b2d2f',.004);return b
