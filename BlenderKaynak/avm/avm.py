import sys,json,math,numpy as np
SC=dict(concrete=3,brick=2,floorwood=1.6,corrugated=1.6,rust=2,paintmetal=2.5,tiles=3.6,plaster=3,glassdark=2,glasslit=2.4,canvas=1,hazard=1,white=2,rubber=1,planks=1.4,lampcold=1,lampwarm=1,lampred=1,asphalt=4,coal=1.6,leaves=2.5,signs=1,rock=3)
UV=json.load(open('/home/claude/avm/uv.json'));r=np.random.default_rng(8)
P={};L=[];SPOT={}      # grup -> malzeme -> [(V,F,U)]
G='avm'
def R(ax,a):
    a=math.radians(a);c,s=math.cos(a),math.sin(a)
    return np.array({'y':[[c,0,s],[0,1,0],[-s,0,c]],'x':[[1,0,0],[0,c,-s],[0,s,c]],'z':[[c,-s,0],[s,c,0],[0,0,1]]}[ax])
def add(V,F,m,U,g=None): P.setdefault(g or G,{}).setdefault(m,[]).append((np.asarray(V,'f8'),np.asarray(F),np.asarray(U,'f4')))
FC=[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]]
def box(c,z,m,rot=None,g=None,sc=None):
    h=np.array(z,'f8')/2;V=np.array([[x,y,w] for x in(-h[0],h[0]) for y in(-h[1],h[1]) for w in(-h[2],h[2])]);s=sc or SC[m.split('_#')[0]];off=np.array(c,'f8') if rot is None else 0;U=[]
    for k,f in enumerate(FC):
        a=[(2,1),(2,1),(0,2),(0,2),(0,1),(0,1)][k];q=(V[f]+off)[:,a]/s;U.append(q)
    if rot is not None: V=V@np.asarray(rot).T
    add(V+np.array(c),FC,m,U,g)
def B(x0,x1,y0,y1,z0,z1,m,g=None): box(((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),(abs(x1-x0),abs(y1-y0),abs(z1-z0)),m,None,g)
def sign(k,c,w,yaw=0,back='rust',rot=None,g='avm_sus'):
    u0,v0,u1,v1,a=UV[k];h=w/a;M=R('y',yaw) if rot is None else rot;V=np.array([[-w/2,-h/2,.04],[w/2,-h/2,.04],[w/2,h/2,.04],[-w/2,h/2,.04]])@M.T+np.array(c);add(V,[[0,1,2,3]],'avmtabela',[[[u0,v0],[u1,v0],[u1,v1],[u0,v1]]],g)
    if back: box(c,(w+.06,h+.06,.07),back,M,g)
def cyl(c,rad,h,m,n=12,g=None,r2=None):
    a=np.linspace(0,2*np.pi,n,endpoint=False);r2=rad if r2 is None else r2;V=np.r_[np.c_[rad*np.cos(a),0*a,rad*np.sin(a)],np.c_[r2*np.cos(a),0*a+h,r2*np.sin(a)],[[0,0,0],[0,h,0]]]+np.array(c);s=SC[m.split('_#')[0]]
    F=[];U=[]
    for i in range(n):
        j=(i+1)%n;F.append([i,n+i,n+j,j]);U.append([[i/n*6.28*rad/s,0],[i/n*6.28*rad/s,h/s],[(i+1)/n*6.28*rad/s,h/s],[(i+1)/n*6.28*rad/s,0]])
        F.append([n+i,2*n+1,2*n+1,n+j]);U.append([[0,0],[.1,.1],[.1,.1],[.1,0]]);F.append([j,2*n,2*n,i]);U.append([[0,0],[.1,.1],[.1,.1],[.1,0]])
    add(V,F,m,U,g)
def light(p,c,i,r_,k='point',f=(0,-1,0)): L.append(dict(p=p,c=c,i=i,r=r_,k=k,f=f))
D='avm_sus'
STEEL,DARK,OFF='paintmetal_#8a8c8c','paintmetal_#26282b','paintmetal_#a9a59a'
def rail(x0,z0,x1,z1,y):
    n=max(1,int(math.hypot(x1-x0,z1-z0)/2));B(min(x0,x1)-.04,max(x0,x1)+.04,y+1.02,y+1.1,min(z0,z1)-.04,max(z0,z1)+.04,STEEL);B(min(x0,x1)-.012,max(x0,x1)+.012,y+.1,y+.98,min(z0,z1)-.012,max(z0,z1)+.012,'glassdark')
    for i in range(n+1): t=i/n;B(x0+(x1-x0)*t-.03,x0+(x1-x0)*t+.03,y,y+1.04,z0+(z1-z0)*t-.03,z0+(z1-z0)*t+.03,STEEL,D)
def shell():
    global G
    G='avm_zemin'
    for i in range(6):
        for j in range(6): B(-24+i*8,-16+i*8,-.3,0,-152+j*7,-145+j*7,'tiles')
    B(-24,24,-.3,0,-110,-107,'concrete')
    for s in(-1,1):
        B(12*s,24*s,4.0,4.2,-152,-110,'tiles');B(8*s,12*s,4.0,4.2,-150,-110,'tiles');B(7.7*s,8*s,3.75,4.22,-150,-110,OFF)
    B(-12,12,4.0,4.2,-152,-147,'tiles');B(-8,8,4.0,4.2,-115,-110,'tiles');B(-8,8,4.0,4.2,-128,-124,'tiles')
    for z,s in((-147,1),(-115,-1),(-128,-1),(-124,1)): B(-8,8,3.75,4.22,z-.1,z+.1,OFF)
    for s in(-1,1): B(12.2*s,24*s,3.94,4.0,-152,-110,'plaster');B(8.1*s,12.1*s,3.94,4.0,-150,-110,'plaster')
    G='avm_duvar'
    B(-24.3,-24,0,8.8,-152,-107,'plaster');B(24,24.3,0,8.8,-152,-107,'plaster');B(-24.3,24.3,0,8.8,-152.3,-152,'plaster')
    # kuzey duvarı: altta kepenk, üstte koridor kapısı
    B(-24,-5,0,4,-110.3,-110,'plaster');B(5,24,0,4,-110.3,-110,'plaster');B(-5,5,0,3.4,-110.25,-110.05,'corrugated');B(-5,5,3.4,4,-110.3,-110,'plaster')
    B(-24,8.2,4.2,8.8,-110.3,-110,'plaster');B(10.4,24,4.2,8.8,-110.3,-110,'plaster');B(8.2,10.4,6.6,8.8,-110.3,-110,'plaster')
    # çatı ve ışıklık
    B(-24.3,-5,8.6,8.9,-152.3,-106.7,'concrete');B(5,24.3,8.6,8.9,-152.3,-106.7,'concrete');B(-5,5,8.6,8.9,-152.3,-146,'concrete');B(-5,5,8.6,8.9,-114,-106.7,'concrete')
    for z in np.arange(-146,-113.9,2.0): box((-2.6,9.35,z),(5.4,.14,.1),DARK,R('z',16),D);box((2.6,9.35,z),(5.4,.14,.1),DARK,R('z',-16),D)
    for x,y in((-5,8.65),(0,10.1),(5,8.65)): B(x-.07,x+.07,y-.07,y+.07,-146,-114,DARK,D)
    for i,z in enumerate(np.arange(-145,-114,2.0)):
        for s in(-1,1):
            if r.random()<.62: box((s*2.55,9.38,z),(5.2,.03,1.9),'glassdark',R('z',-16*s),D)
    # galeri korkulukları
    for s in(-1,1): rail(8*s,-147,8*s,-128,4.2);rail(8*s,-124,8*s,-115,4.2)
    rail(-8,-147,8,-147,4.2);rail(-8,-115,8,-115,4.2);rail(-8,-124,8,-124,4.2);rail(-8,-128,-3.1,-128,4.2);rail(3.1,-128,8,-128,4.2)
    # kolonlar
    for z in(-146,-137,-128,-119):
        for s in(-1,1):
            B(8.1*s-.35,8.1*s+.35,0,4,z-.35,z+.35,'plaster');B(8.1*s-.42,8.1*s+.42,0,.5,z-.42,z+.42,'white_#3a3c3e');B(8.1*s-.42,8.1*s+.42,3.5,3.7,z-.42,z+.42,OFF,D)
def escal():
    global G
    G='avm_merdiven';n=21;rise=4.2/n;run=.38;z0=-128-n*run
    for s in(-1.5,1.5):
        for i in range(n): B(s-.62,s+.62,max(0,i*rise-.5),(i+1)*rise,z0+i*run,z0+(i+1)*run+.02,'rubber' if i%2 else 'paintmetal_#45484a')
        a=math.degrees(math.atan2(4.2,n*run));ln=math.hypot(4.2,n*run)
        for k in(-.78,.78): box((s+k,2.1+.42,z0+n*run/2),(.13,1.05,ln+.3),STEEL,R('x',-a));box((s+k,2.1+1.02,z0+n*run/2),(.17,.1,ln+.7),'rubber',R('x',-a),D)
        for k in(-.78,.78): B(s+k-.065,s+k+.065,0,1.05,z0-.75,z0+.1,STEEL)
    B(-3.1,3.1,0,.02,z0-1.4,z0,'paintmetal_#45484a',D);SPOT['merdiven']=[0,z0-1.2]
def front(s,z0,z1,key,mode,floor=0,back=None):
    global G
    G='avm_duvar';y=floor;x=12*s;w=.15;a,b=z0+1.0,z1-1.0;lo,hi=min(x-w,x+w),max(x-w,x+w)
    B(lo,hi,y,y+3.8,z0,a,'plaster');B(lo,hi,y,y+3.8,b,z1,'plaster');B(lo,hi,y+2.85,y+3.8,a,b,OFF)
    B(lo,hi,y+3.8,y+4.4,z0,z1,'plaster')
    sign(key,(x-.2*s,y+3.32,(z0+z1)/2),4.6,-90*s,DARK)
    light([x-1.2*s,y+2.9,(z0+z1)/2],'ffd9a8' if key in('kafe','kitap','hirdavat') else 'cfe4ff',1.6,7)
    if mode=='kepenk':
        for i in range(24): B(x-.04+.015*(i%2),x+.04+.015*(i%2),y+i*.119,y+(i+1)*.119,a,b,'paintmetal_#6d7072' if i else 'rust')
        sign('kapali',(x-.12*s,y+1.5,(z0+z1)/2+1.4),.8,-90*s,None);return
    m=(z0+z1)/2;B(lo+.1,hi-.1,y,y+.35,a,m-1.3,'paintmetal_#2a2c30');B(lo+.1,hi-.1,y,y+.35,m+1.3,b,'paintmetal_#2a2c30')
    for q in(a,m-1.3,m+1.3,b): B(x-.05,x+.05,y,y+2.85,q-.05,q+.05,DARK)
    for q0,q1 in((a,m-1.3),(m+1.3,b)):
        if r.random()<.45: B(x-.012,x+.012,y+.35,y+2.85,q0,q1,'glassdark')
        else:        # kırık cam: sivri parçalar
            for _ in range(7):
                q=r.uniform(q0,q1);h=r.uniform(.15,.7);V=[[x,y+.35,q-.16],[x,y+.35,q+.16],[x,y+.35+h,q+r.uniform(-.12,.12)]];V+=[[v[0]+.012,v[1],v[2]] for v in V];add(V,[[0,1,2,2],[5,4,3,3]],'glassdark',[[[0,0],[.1,0],[.05,.2],[.05,.2]]]*2,D)
            for _ in range(14): q=r.uniform(q0,q1);box((x-s*r.uniform(-.5,1.2),y+.008,q),(r.uniform(.05,.2),.012,r.uniform(.05,.18)),'glassdark',R('y',r.uniform(0,90)),D)
def shelf(x,z,l,yaw,h=1.9,fill=.65,cols=('white','paintmetal_#8e1f1a','paintmetal_#22365a','canvas_#6b6248'),y=0):
    M=R('y',yaw);T=lambda p:(M@np.array(p)+np.array([x,y,z]))
    box(T((0,h/2,0)),(l,h,.05),'paintmetal_#6d7072',M)
    for k in range(4):
        hy=.12+k*(h-.2)/4;box(T((0,hy,0)),(l,.04,.75),'paintmetal_#a9a59a',M,None if k==0 else D)
        for sd in(-1,1):
            q=-l/2+.12
            while q<l/2-.15:
                w=r.uniform(.1,.26);hh=r.uniform(.14,.32)
                if r.random()<fill: box(T((q+w/2,hy+.02+hh/2,sd*.2)),(w*.9,hh,r.uniform(.12,.26)),cols[r.integers(len(cols))],M@R('y',r.uniform(-14,14)),D)
                q+=w+.02
def fallen(x,z,y=0,n=10,s=1.6):
    for _ in range(n): box((x+r.normal()*s,y+.05,z+r.normal()*s),(r.uniform(.12,.32),r.uniform(.03,.14),r.uniform(.1,.3)),['white','canvas_#6b6248','paintmetal_#8e1f1a','planks','paintmetal_#22365a'][r.integers(5)],R('y',r.uniform(0,180)),D)
def table(x,z,y=0,tip=False):
    if tip: box((x,y+.35,z),(.75,.05,.75),'planks',R('x',80)@R('z',12));box((x+.3,y+.12,z+.3),(.07,.07,.7),DARK,R('y',30),D)
    else: cyl((x,y,z),.24,.03,DARK,12,D);cyl((x,y,z),.04,.72,DARK,8);cyl((x,y+.72,z),.4,.045,'planks',18);cyl((x+.12,y+.765,z-.1),.045,.1,'white',10,D,.055);cyl((x-.16,y+.765,z+.08),.045,.1,'white',10,D,.055);cyl((x-.16,y+.77,z+.08),.09,.012,'white',12,D)
def chair(x,z,yaw,y=0,down=False):
    M=R('y',yaw)@(R('x',88) if down else np.eye(3));T=lambda p:M@np.array(p)+np.array([x,y+(.22 if down else 0),z]);box(T((0,.45,0)),(.42,.05,.42),'planks',M);box(T((0,.78,-.2)),(.42,.5,.04),'planks',M,D)
    for a in(-.17,.17):
        for b in(-.17,.17): box(T((a,.22,b)),(.035,.45,.035),DARK,M,D)
def shops():
    global G
    G='avm_duvar'
    for z in(-140,-130,-120):
        for s in(-1,1): B(12*s,24*s,0,4,z-.1,z+.1,'plaster')
    L_=[(-150,-140,'kafe','ac'),(-140,-130,'eczane','ac'),(-130,-120,'giyim','ac'),(-120,-110,'elektronik','kepenk')];R_=[(-150,-140,'kitap','ac'),(-140,-130,'spor','ac'),(-130,-120,'hirdavat','ac'),(-120,-110,'indirim','kepenk')]
    for s,l in((-1,L_),(1,R_)):
        for a,b,k,m in l: front(s,a,b,k,m)
        for i,(a,b,k,m) in enumerate(l): front(s,a,b,('giyim','kitap','elektronik','spor')[(i+(s>0))%4],'ac' if s<0 and i==1 else 'kepenk',4.2)
        B(12*s-.15,12*s+.15,0,8.6,-152,-150,'plaster')
    for a in(-140,-130): B(-24,-12,4.2,8.6,a-.1,a+.1,'plaster')
    G='avm_ic'
    # KAFE (x -24..-12, z -150..-140)
    B(-24,-12.2,.0,.012,-150,-140.1,'floorwood',D);B(-21.2,-20.5,0,1.08,-149,-142.5,'planks');B(-21.3,-20.35,1.08,1.14,-149.1,-142.4,'white_#3a3c3e');B(-23.9,-23.3,0,.95,-149.5,-142,'white_#c9c4b4')
    for z,h in((-148.2,.55),(-146.9,.5),(-145.2,.35)): B(-23.8,-23.35,.95,.95+h,z-.4,z+.4,STEEL,D);B(-23.36,-23.3,1.1,1.25,z-.25,z+.25,DARK,D)
    B(-21.1,-20.6,1.14,1.5,-143.6,-142.9,DARK,D);B(-21.1,-20.5,1.14,1.6,-147.2,-145.8,'glassdark',D)
    for z in(-148,-146,-144): sign('menu',(-23.85,2.65,z),1.7,90,DARK)
    for y in(1.75,2.05): B(-23.95,-23.7,y,y+.04,-149.4,-142,'planks',D)
    for i in range(16): cyl((-23.8,1.79+.3*(i%2),-149.2+i*.44),.05,.12,'white',8,D)
    for x,z,t in((-18.4,-148.2,0),(-15.6,-148,1),(-18.3,-145.2,0),(-15.2,-144.6,0),(-17.8,-142,1),(-14.4,-141.8,0)):
        table(x,z,0,t)
        for k in range(3): a=r.uniform(0,360);d=.75 if not t else 1.1;chair(x+d*math.sin(math.radians(a)),z+d*math.cos(math.radians(a)),a+180,0,r.random()<(.75 if t else .2))
    for x,z in((-18.4,-148),(-15.4,-144.6),(-18,-142.4)): cyl((x,2.75,z),.02,1.2,DARK,6,D);cyl((x,2.5,z),.2,.25,DARK,14,D,.06);cyl((x,2.49,z),.08,.05,'lampwarm',10,D);light([x,2.4,z],'ffb36a',2.6,6.5)
    fallen(-17,-145,0,14,2)
    # ECZANE
    for z in(-137.6,-135.4,-133): shelf(-17.6,z,6.5,0)
    B(-23.4,-22.6,0,1.05,-138,-132,'white');B(-23.5,-22.5,1.05,1.1,-138.1,-131.9,'white_#3a3c3e');shelf(-23.75,-135,6,90,2.3,.4);fallen(-15.5,-134,0,22,2.4)
    # GİYİM
    for x,z in((-15.5,-127.5),(-18.8,-126),(-15.8,-123.4),(-20.5,-122.8)):
        B(x-1,x+1,1.35,1.39,z-.02,z+.02,STEEL,D);[B(x+k-.02,x+k+.02,0,1.36,z-.02,z+.02,STEEL) for k in(-1,1)]
        for k in np.arange(-.9,.95,.16):
            if r.random()<.75: box((x+k,.88,z),(.05,.86,.42),['canvas_#6a2320','canvas_#6b6248','canvas_#4a3a2c','paintmetal_#22365a','white_#30302f'][r.integers(5)],R('y',r.uniform(-20,20)),D)
    for x,z,a in((-13.2,-128,30),(-13.2,-122,-20),(-13.4,-121.2,80)): cyl((x,0,z),.2,.04,DARK,12,D);cyl((x,.04,z),.09,.85,'white_#c9c4b4',10,None,.13);cyl((x,.86,z),.15,.62,'canvas_#6a2320',12,D,.17);cyl((x,1.52,z),.05,.1,'white_#c9c4b4',8,D);cyl((x,1.6,z),.09,.2,'white_#c9c4b4',10,D,.07)
    fallen(-18,-124,0,16,2.6)
    # KİTAPÇI
    for z in(-147.6,-145,-142.4): shelf(18,z,7,0,2.1,.85,('canvas_#6a2320','canvas_#4a3a2c','paintmetal_#2f4a3a','paintmetal_#22365a','white_#c9c4b4'))
    fallen(15,-145,0,30,2.2);B(13.2,14.2,0,1.05,-149.4,-147.6,'planks')
    # SPOR
    for z in(-137.8,-132.4): shelf(18.5,z,6.5,0,1.9,.5,('paintmetal_#2f4a3a','canvas_#6b6248','white','paintmetal_#8a4a1c'))
    B(15.5,20.5,0,1,-135.6,-134.6,'planks');B(15.4,20.6,1,1.05,-135.7,-134.5,'glassdark',D);B(23.6,24,0.6,3,-138.5,-131.5,'planks')
    for z in np.arange(-138,-131.8,.9): B(23.45,23.6,1.2,1.26,z,z+.7,DARK,D);B(23.45,23.6,2.0,2.06,z,z+.7,DARK,D)
    # HIRDAVAT
    for z in(-127.8,-125.2,-122.4): shelf(18.6,z,7,0,2.2,.6,('rust','paintmetal_#c49a16','paintmetal_#8e1f1a','planks'))
    B(13.1,14.1,0,1.02,-129.4,-126.6,'planks');B(13.0,14.2,1.02,1.07,-129.5,-126.5,'paintmetal_#6d7072');fallen(16,-124,0,18,2.2)
    # ÜST KAT KAFETERYA (x -24..-12, z -140..-130, y 4.2)
    for x,z,t in((-14.6,-137.8,0),(-17.6,-137,1),(-20.8,-138,0),(-15,-133.6,1),(-18.4,-132.4,0),(-21.4,-133.4,0)):
        table(x,z,4.2,t)
        for k in range(3): a=r.uniform(0,360);chair(x+.8*math.sin(math.radians(a)),z+.8*math.cos(math.radians(a)),a+180,4.2,r.random()<.4)
    B(-23.4,-22.7,4.2,5.25,-139,-131,OFF);B(-23.5,-22.6,5.25,5.3,-139.1,-130.9,'white_#3a3c3e');sign('menu',(-23.9,6.9,-136.4),1.7,90,DARK);sign('menu',(-23.9,6.9,-133.8),1.7,90,DARK)
def atrium():
    global G
    G='avm_ic'
    # kuru süs havuzu
    cyl((0,0,-143),2.4,.5,'concrete',20);cyl((0,.5,-143),2.2,.02,'leaves',20,D);cyl((0,.5,-143),.45,1.1,'concrete',14,None,.3);cyl((0,1.6,-143),1,.12,'concrete',16,D,1.15)
    for x,z in((-5.6,-139),(5.6,-139),(-5.6,-121),(5.6,-121),(-5.2,-148.6),(5.2,-148.6)):
        B(x-.9,x+.9,0,.55,z-.9,z+.9,'white_#6a6e6c' if 0 else 'white_#3a3c3e');B(x-.8,x+.8,.55,.6,z-.8,z+.8,'leaves',D)
        for _ in range(9): a,b=r.uniform(-50,50),r.uniform(0,360);M=R('y',b)@R('x',a);box(np.array([x,.6,z])+M@np.array([0,.55,0]),(.035,1.15,.035),'bark' if 'bark' in SC else 'planks',M,D)
        for k in(-1,1): B(x+k*1.35-.22,x+k*1.35+.22,.4,.46,z-.8,z+.8,'planks');B(x+k*1.35-.18,x+k*1.35+.18,0,.4,z-.7,z-.6,DARK,D);B(x+k*1.35-.18,x+k*1.35+.18,0,.4,z+.6,z+.7,DARK,D)
    # stand
    B(-1.3,1.3,0,1.0,-120.6,-118.4,OFF);B(-1.4,1.4,1,1.05,-120.7,-118.3,'white_#3a3c3e');[B(x-.04,x+.04,0,2.5,z-.04,z+.04,STEEL) for x in(-1.3,1.3) for z in(-120.6,-118.4)];B(-1.5,1.5,2.5,2.9,-120.8,-118.2,'paintmetal_#22365a');sign('avm',(0,2.7,-118.1),2.6,0,None);sign('avm',(0,2.7,-120.9),2.6,180,None)
    sign('avm',(0,7.4,-151.9),9,0,DARK);sign('indirim',(-4.6,2.2,-109.9),1.9,180,None);sign('indirim',(4.4,2.2,-109.9),1.9,180,None)
    # asma afişler
    for i,z in enumerate((-141,-135,-120)):
        for s in(-1,1): sign('afis%d'%((i+(s>0)*2)%4),(s*7.5,6.9,z),2.4,-90*s if 0 else 0,None);sign('afis%d'%((i+1)%4),(s*7.5,6.9,z),2.4,180,None);B(s*7.5-.01,s*7.5+.01,7.6,8.6,z-.01,z+.01,DARK,D)
    # devrilmiş arabalar, valizler, çöp
    for x,z,a in((3.6,-133,20),(-4.2,-126,70),(4.8,-116.5,-30)): box((x,.3,z),(1.0,.5,.6),STEEL,R('y',a)@R('z',85));cyl((x+.4,0,z+.3),.06,.05,'rubber',8,D)
    for x,z in((-3,-137),(2.6,-146),(-6.5,-131),(6.6,-126.5),(-2,-114),(6.8,-144)): box((x,.22,z),(.7,.44,.26),['canvas_#4a3a2c','paintmetal_#22365a','canvas_#6a2320'][r.integers(3)],R('y',r.uniform(0,180)))
    for z in(-145,-136,-122,-114): fallen(r.uniform(-5,5),z,0,9,2.4)
    for x,z in((-9.6,-134),(9.4,-141),(10,-120)): fallen(x,z,4.2,8,.9)
    # dökülen tavan, sarkan kablo
    for _ in range(34): x=r.choice([-1,1])*r.uniform(8.5,11.5);z=r.uniform(-149,-112);box((x,.02,z),(r.uniform(.2,.6),.025,r.uniform(.2,.6)),'plaster',R('y',r.uniform(0,90)),D)
    for z in np.arange(-148,-111,6.0):
        for s in(-1,1):
            tilt=r.choice([0,0,0,22]);box((s*10,3.92-(.12 if tilt else 0),z),(1.2,.06,.22),'lampcold' if r.random()<.55 else 'glassdark',R('x',tilt),D);light([s*10,3.7,z],'cfe4ff',1.5,7)
            box((s*10,8.5,z+2),(1.2,.06,.22),'lampcold' if r.random()<.4 else 'glassdark',None,D)
            if r.random()<.5: light([s*10,8.1,z+2],'bcd4ff',1.3,7.5)
    light([0,8.2,-130],'8fb0e0',2.0,17);light([0,8.2,-143],'8fb0e0',1.8,16)
    sign('cikis',(9.3,6.95,-110.4),.9,180,DARK);light([9.3,6.6,-111],'40ff90',1.4,5);sign('otopark',(9.3,7.5,-110.4),2,180,DARK);sign('cikis',(0,4.95,-128.2) if 0 else (0,3.55,-128.3),.9,180,DARK);sign('otopark',(0,3.0,-128.3),2,180,DARK)
    for (x,y,z,yw) in((-11.8,1.8,-139.95,90),(11.8,1.8,-129.9,-90),(11.8,1.7,-150.8,-90)): sign('kayip1',(x,y,z),.6,yw,None)
def back():
    global G
    G='avm_arka'
    # servis koridoru y 4.2, z -110..-107, x -21.6..12
    B(-14,12,4.0,4.2,-110,-107,'concrete');B(-24.3,12.3,4.2,7.6,-107,-106.8,'plaster');B(12,12.3,4.2,7.6,-110,-107,'plaster');B(-24.3,12.3,7.4,7.6,-110,-106.8,'concrete')
    for x in(-10,-2,6): box((x,7.3,-108.5),(1.2,.06,.2),'lampcold' if x!=-2 else 'glassdark',None,D);light([x,7,-108.5],'d8e8ff',1.5 if x!=-2 else .5,7)
    B(2,3.2,4.2,5.4,-107.8,-107.1,'planks');B(-6,-5.2,4.2,5.2,-107.9,-107.1,'canvas_#4a3a2c');B(-9,-7.6,4.2,4.9,-110,-109.3,'planks');sign('personel',(6,6,-107.02),1.1,180,None);sign('sprey1',(-3.5,5.9,-107.02),3.4,180,None)
    for y in(6.9,7.1): cyl((-24,y,-109.7),.06,.01,'rust',6,D);B(-24,12,y-.05,y+.05,-109.85,-109.75,'rust',D)
    # merdiven: x -14 -> -21.98
    n=21;rise=4.2/n;run=.38
    for i in range(n): B(-14-(i+1)*run-.02,-14-i*run,max(0,4.2-(i+1)*rise-.6),4.2-i*rise-rise,-110,-107,'concrete');B(-14-(i+1)*run-.02,-14-(i+1)*run+.05,4.2-(i+1)*rise,4.2-(i+1)*rise+.012,-110,-107,'hazard',D)
    B(-24,-21.9,-.02,0.005,-110,-107,'concrete',D);light([-19,6.4,-108.5],'ffc88a',1.6,8);light([-23,2.8,-108.6],'ff5040',1.6,6);box((-23.9,3,-108.6),(.12,.2,.3),'lampred',None,D)
    # otopark x -24..24, z -107..-93, tavan 4.4
    G='avm_otopark'
    for i in range(6): B(-24+i*8,-16+i*8,-.3,0,-107,-93,'asphalt')
    B(-24,-22.9,0,4.2,-107,-106.8,'concrete') if 0 else None
    B(-21.7,24.3,0,4.2,-107,-106.7,'concrete');B(-24.3,-23.6,0,4.2,-107,-106.7,'concrete');B(-23.6,-21.7,2.3,4.2,-107,-106.7,'concrete')
    B(-24.3,-24,0,4.6,-107,-93,'concrete');B(24,24.3,0,4.6,-107,-93,'concrete');B(-24.3,-3.6,0,4.6,-93,-92.6,'concrete');B(3.6,24.3,0,4.6,-93,-92.6,'concrete');B(-24.3,24.3,4.4,4.7,-107,-92.6,'concrete')
    for x in(-16,-8,8,16):
        for z in(-103.5,-97): B(x-.3,x+.3,0,4.4,z-.3,z+.3,'concrete');B(x-.31,x+.31,.2,1.1,z-.31,z+.31,'hazard',D)
    for x in np.arange(-22,23,3.0): B(x-.05,x+.05,0,.012,-106,-101.4,'white',D)
    for x in(-20,-4,12): B(x-.07,x+.07,3.9,4.0,-107,-93,'rust',D)
    for x,z in((-20,-100),(-4,-100),(4,-104),(12,-100),(20,-97)): box((x,4.32,z),(1.3,.07,.2),'lampcold' if x in(-20,4,12) else 'glassdark',None,D);light([x,4.1,z],'e0ecff',1.9 if x in(-20,4,12) else .5,9)
    sign('tunel',(0,3.55,-93.2) if 0 else (-6.6,3.2,-93.15),2.8,180,DARK);sign('sprey2',(6.8,2.2,-93.05),3.4,180,None);sign('duman',(-11,2,-93.05),1.6,180,None)
    for x,z,a in((9.6,-95.2,15),(-12,-105.8,0),(20.5,-105,40)): box((x,.6,z),(1.2,1.2,1.2),'planks',R('y',a));box((x+.2,1.5,z),(.7,.6,.7),'planks',R('y',a+20))
    fallen(3,-100,0,12,4);fallen(-14,-99,0,10,3)
def tunnel():
    global G
    G='avm_tunel';z0,z1=-93,-26;H=4.5
    for i in range(9):
        a=z0+i*7.45;b=min(z1,a+7.45);B(-3.6,3.6,-.3,0.0 if b<-41 else -.05,a,b,'asphalt')
        for s in(-1,1):
            B(3.6*s,4.3*s,-.3,3.3,a,b,'concrete');B(3.05*s,3.6*s,-.02,.22,a,b,'concrete')
            box((s*3.05,3.72,(a+b)/2),(.3,1.75,b-a),'concrete',R('z',44*s))
        B(-2.7,2.7,H-.2,H+.3,a,b,'concrete');B(-3.7,3.7,H-.02,H+.5,a,b,'concrete')
        B(-3.62,3.62,3.05,3.12,(a+b)/2-.1,(a+b)/2+.1,'rust',D)
    for z in np.arange(z0+2,z1,4.0): B(-.06,.06,0,.012,z,z+1.6,'white_#a88a2a',D)
    for s in(-1,1): B(3.5*s-.05,3.5*s+.05,2.4,2.5,z0,z1,'rust',D);B(3.5*s-.03,3.5*s+.03,2.6,2.66,z0,z1,'rubber',D)
    for i,z in enumerate(np.arange(z0+5,z1-2,8.0)):
        on=i in(0,2,3,6);box((3.35 if i%2 else -3.35,3.0,z),(.16,.14,.8),'lampwarm' if on else 'glassdark',None,D)
        if on: light([2.9 if i%2 else -2.9,2.9,z],'ff9a4a',2.2,8.5)
    sign('sprey1',(-3.5,1.6,-70),3.4,90,None);sign('kayip1',(3.52,1.7,-60),.7,-90,None);sign('duman',(3.5,1.8,-47),1.3,-90,None);sign('kayip1',(-3.52,1.7,-52),.7,90,None)
    # göçük: sağ/sol sıkışmalar
    for z,s in((-78,1),(-63,-1),(-44,1)):
        for _ in range(11): k=r.uniform(.35,1.1);box((s*r.uniform(1.4,3.4),k*.3,z+r.normal()*1.1),(k,k*.8,k),'rock' if r.random()<.6 else 'concrete',R('y',r.uniform(0,90))@R('x',r.uniform(-25,25)))
    # kasaba ağzı
    B(-5,-3.6,0,5.6,-27,-25.6,'concrete');B(3.6,5,0,5.6,-27,-25.6,'concrete');B(-5,5,4.5,5.7,-27,-25.6,'concrete');B(-5.2,5.2,5.7,6.0,-27.4,-25.4,'concrete')
    for s in(-1,1): box((s*8.4,2.2,-26.6),(7.2,5.4,.6),'concrete',R('z',-9*s))
    sign('avm',(0,5.1,-25.5),4.2,0,None);B(-5.05,-4.2,0,4.6,-36,-26,'concrete');B(4.2,5.05,0,4.6,-36,-26,'concrete');B(-5.05,5.05,4.7,5.4,-36,-26,'concrete')
shell();escal();shops();atrium();back();tunnel()
