from chars import *
def headinfo(c):
    v=c['v'][:13380];hy=c['j']['head'][0][1];h=v[v[:,1]>hy+.6*c['sc']];top=v[:,1].max();t=h[h[:,1]>top-.9*c['sc']];return top,(t[:,2].max()+t[:,2].min())/2,np.abs(t[:,0]).max(),(t[:,2].max()-t[:,2].min())/2
def hat(c,col='yellow',lamp=True,lift=.05):
    top,cz,a,b=headinfo(c);a+=.2;b+=.16;H=1.12;y=top-H+.16+lift;o=[]
    pr=[(max(1e-3,np.cos(t)),np.sin(t)*H) for t in np.linspace(np.pi/2,0,9)];pr=pr+[(1.0,-.06),(1.1,-.1),(1.1,-.14),(.96,-.1),(.93,0)]
    p,f=lathe(pr,28);ang=np.arctan2(p[:,2],p[:,0]);r=np.hypot(p[:,0],p[:,2]);br=(p[:,1]<-.05)&(r>1);p[br,2]+=np.maximum(0,np.sin(ang[br]))*.32
    p=p*[a,1,b]+[0,y,cz];o.append((p,f,col,1.9,'head'))
    for x in(-.28,0,.28):
        t=np.linspace(.25,2.75,14);q=np.c_[np.full(14,x*a),y+np.sin(t)*(H+.0)*np.sqrt(1-(x*.9)**2),cz+np.cos(t)*b*1.0*np.sqrt(1-(x*.9)**2)];o.append((*tube(q,.05,6),col,1.9,'head'))
    if lamp:
        z=cz+b*.93;o.append((*cbox((0,y+.42,z+.02),(.62,.5,.26),.07),'black',.7,'head'));o.append((*lathe([(.001,.3),(.2,.3),(.25,.28),(.25,0)],18,'z',(0,y+.42,z+.1)),'black',.6,'head'));o.append((*lathe([(.001,.0),(.2,0)],18,'z',(0,y+.42,z+.405)),'lamp',.6,'head'))
        t=np.linspace(0,2*np.pi,30);o.append((*tube(np.c_[np.sin(t)*(a+.02),np.full(30,y+.14),cz+np.cos(t)*(b+.02)],.06,5),'black',.8,'head'))
    return o
def rig_(c,col='olive'):
    k,p,f,uv,w=c['parts']['cloth'];top=p;j=c['j'];plates=False;pouch=True;o=[]
    ch=j['spine_03'][0];
    def front(x,y,back=False):
        k=np.hypot(top[:,0]-x,(top[:,1]-y));z=top[k<.45][:,2] if (k<.45).any() else top[:,2];return z.min() if back else z.max()
    if plates:
        yy=ch[1]+1.35;o.append((*cbox((0,yy,front(0,yy,True)+.02),(2.3,2.6,.34),.1),col,2.6,'spine_03'))
    if pouch:
        for x in(-.92,-.31,.31,.92):
            yy=j['spine_02'][0][1]+.55;z=front(x,yy);o.append((*cbox((x,yy,z+.08),(.54,.95,.34),.06),'olive',1.2,'spine_02'));o.append((*cbox((x,yy+.38,z+.12),(.56,.26,.36),.05),'olive',1.0,'spine_02'))
        yy=ch[1]+1.75;o.append((*cbox((.72,yy,front(.72,yy)+.06),(.4,.75,.26),.05),'black',1,'spine_03'));o.append((*tube([(.8,yy+.35,front(.72,yy)+.06),(.8,yy+1.0,front(.72,yy)+.04)],.03,5),'rubber',1,'spine_03'))
    return o
def pack(c,col='red',s=(2.6,3.4,1.1),cross=True):
    p=c['parts']['cloth'][1];ch=c['j']['spine_03'][0];y=ch[1]+.75;m=(np.abs(p[:,0])<.8)&(np.abs(p[:,1]-y)<1);z=p[m][:,2].min()
    o=[(*cbox((0,y,z-s[2]/2+.02),s,.22),col,3.4,'spine_03'),(*cbox((0,y-.7,z-s[2]-.12),(s[0]*.72,s[1]*.42,.4),.13),col,2.4,'spine_03')]
    if cross:
        for q in((.95,.28,.05),(.28,.95,.05)): o.append((*cbox((0,y+.95,z-s[2]+.0),q,.02),'white',1.2,'spine_03'))
    for x in(-1,1):
        pts=[(x*.85,y+s[1]*.42,z+.0)]
        for yy in np.linspace(y+1.55,y-1.2,9):
            k=(np.abs(p[:,0]-x*.95)<.3)&(np.abs(p[:,1]-yy)<.3);
            if k.any(): pts.append((x*.95,yy,p[k][:,2].max()+.1))
        pts.append((x*1.35,y-1.35,z+.9));pts.append((x*1.1,y-1.3,z-.1));o.append((*tube(pts,.11,6),'black',.9,'spine_03'))
    return o
def belt(c,col='leather',holster=True):
    k,p,f,uv,w=c['parts']['cloth'];y=c['info']['waist']/.1;N=c['names'];arm=sum(w[:,N.index(b+s)] for b in('upperarm_','lowerarm_','hand_') for s in 'lr');m=(np.abs(p[:,1]-y)<.35)&(arm<.05);q=p[m];cz=(q[:,2].max()+q[:,2].min())/2;a=np.abs(q[:,0]).max()+.05;b=(q[:,2].max()-q[:,2].min())/2+.06;t=np.linspace(0,2*np.pi,33);o=[]
    P=np.c_[np.sin(t)*a,np.full(33,y),cz+np.cos(t)*b]
    for d in(-.12,0,.12): o.append((*tube(P+[0,d,0],.09,6),col,1.2,'pelvis'))
    o.append((*cbox((0,y,cz+b+.08),(.5,.42,.1),.03),'steel',.8,'pelvis'))
    if holster: o+=[(*cbox((-a-.12,y-.75,cz+.05),(.3,1.5,.62),.08),'leather',1.6,'pelvis'),(*cbox((-a-.14,y+.05,cz-.1),(.2,.5,.3),.05),'black',.8,'pelvis')]
    for x in(-.8,.75): o.append((*cbox((x,y-.02,cz-b*.8 if x<0 else cz+b*.72),(.55,.6,.32),.07),'leather',1,'pelvis'))
    return o
def crust(c,bones,col='coal',n=26,sz=(.35,.9),seed=3):
    r=np.random.default_rng(seed);p=c['v'][:13380];w=c['parts']['skin'][4][:13380];n0=vn(c['v'],base()[2])[:13380];N=c['names'];o=[]
    for bn,cnt in bones:
        q=w[:,N.index(bn)];m=np.where(q>.6*q.max())[0]
        for i in r.choice(m,cnt):
            s=r.uniform(*sz);R=rot(r.normal(size=3),r.uniform(0,3));V,F=cbox(p[i]+n0[i]*s*.1,(s,s*r.uniform(.5,.9),s*r.uniform(.5,1)),s*.18,R);o.append((V,F,col,1.3,bn))
    return o
def armor(c):
    p=c['parts']['cloth'][1];j=c['j'];ch=j['spine_03'][0];o=[]
    def z(x,y,back=False):
        k=np.hypot(p[:,0]-x,p[:,1]-y)<.5;q=p[k][:,2] if k.any() else p[:,2];return q.min() if back else q.max()
    y=ch[1]+.95;o.append((*cbox((0,y,z(0,y)+.02),(2.5,2.7,.42),.14),'black',2.4,'spine_03'));o.append((*cbox((0,y+.15,z(0,y,True)-.02),(2.7,3.0,.42),.14),'black',2.4,'spine_03'))
    o.append((*cbox((0,y+.5,z(0,y)+.26),(1.5,.42,.06),.03),'white',1.4,'spine_03'))
    for x in(-.8,0,.8): o.append((*cbox((x,y-1.0,z(x,y-1.0)+.24),(.62,.8,.34),.06),'olive',1.1,'spine_02'))
    for s,b in((-1,'r'),(1,'l')):
        for a,e,t,w,l in(('upperarm_','lowerarm_',.18,.95,1.15),('calf_','foot_',.12,.95,1.1),('thigh_','calf_',.3,1.25,1.5)):
            A=np.array(j[a+b][0]);E=np.array(j[e+b][0]);q=A+(E-A)*t;d=(E-A)/np.linalg.norm(E-A);f=np.array([s*.9,.1,.35]) if a=='upperarm_' else np.array([s*.25,0,1.]);f=f-d*(f@d);f/=np.linalg.norm(f);r=np.cross(-d,f);R=np.c_[r,-d,f];off=.62 if a=='upperarm_' else .62 if a=='calf_' else .92
            V,F=cbox(q+f*off,(w,l,.2),.08,R);o.append((V,F,'black',1.6,a+b))
    return o
def ring(R,r,n=12,m=5):
    P=np.array([[np.cos(a)*R*.62,np.sin(a)*R,0] for a in np.linspace(0,2*np.pi,n+1)]);return tube(P,r,m)
def chain(P,col='steel',r=.045,R=.17,step=.26,bone='spine_03'):
    P=np.asarray(P,float);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))];o=[]
    for i,s in enumerate(np.arange(.1,d[-1],step)):
        q=np.array([np.interp(s,d,P[:,k]) for k in range(3)]);t=np.array([np.interp(min(s+.05,d[-1]),d,P[:,k])-np.interp(max(s-.05,0),d,P[:,k]) for k in range(3)]);t/=np.linalg.norm(t);a=np.cross(t,[0,0,1.] if abs(t[2])<.9 else [1.,0,0]);a/=np.linalg.norm(a);b=np.cross(t,a)
        if i%2: a,b=b,-a
        V,F=ring(R,r);o.append((V@np.array([a,t,b])+q,F,col,.6,bone))
    return o
def zincirli(c):
    p=c['parts']['cloth'][1];j=c['j'];N=c['names'];w=c['parts']['cloth'][4];arm=sum(w[:,N.index(b+s)] for b in('upperarm_','lowerarm_','hand_') for s in 'lr');p=p[arm<.1];o=[]
    y0=j['spine_01'][0][1];y1=j['neck_01'][0][1]
    def round_(y,th,off):
        k=np.abs(p[:,1]-y)<.35;q=p[k]
        if len(q)<5: return None
        cz=(q[:,2].max()+q[:,2].min())/2;d=np.array([np.sin(th),np.cos(th)]);v=q[:,[0,2]]-[0,cz];return np.array([d[0]*(np.max(v@d)+off),y,cz+d[1]*(np.max(v@d)+off)])
    for sg,a in((1,0),(-1,.15)):
        P=[round_(y0+.5+(y1-y0-.9)*(.5+.5*np.sin(t-1.2))+a,sg*t,.10) for t in np.linspace(0,2*np.pi,40)];o+=chain([q for q in P if q is not None],'steel',.05,.17,.27)
    for k in range(3): P=[round_(y0-.35+k*.2+.05*np.sin(t*3),t,.12+.05*k) for t in np.linspace(0,2*np.pi,36)];o+=chain([q for q in P if q is not None],'steel',.05,.17,.27,'pelvis')
    return o
def damla(c):
    r=np.random.default_rng(5);m=c['info']['mouth']/.1;o=[]
    for i in range(9):
        x=r.uniform(-.38,.38);L=r.uniform(.2,.62);a=np.array([x,m[1]-.35,m[2]+.12-.25*abs(x)]);P=[a+[0,-L*t,.10*np.sin(t*3)] for t in np.linspace(0,1,7)];w=r.uniform(.03,.07);o.append((*tube(P,[w*1.3,w,w*.7,w*.55,w*.6,w*1.2,w*.3],6),'rubber',.5,'head'))
    return o
def kabarcik(c):
    r=np.random.default_rng(8);p=c['v'][:13380];n0=vn(c['v'],base()[2])[:13380];w=c['parts']['skin'][4][:13380];N=c['names'];o=[]
    for bn,cnt,a,b in(('spine_03',20,.22,.62),('spine_02',12,.25,.7),('neck_01',7,.12,.34),('head',5,.10,.24),('upperarm_l',7,.15,.38),('upperarm_r',7,.15,.38),('clavicle_l',3,.2,.45),('clavicle_r',3,.2,.45)):
        q=w[:,N.index(bn)];m=np.where((q>.55*q.max())&(p[:,1]>c['j']['spine_01'][0][1]+.6))[0]
        for i in r.choice(m,cnt):
            s=r.uniform(a,b);t=np.linspace(0,np.pi,7);V=[];F=[]
            for e in t: V+=[[np.sin(e)*np.cos(g),np.cos(e),np.sin(e)*np.sin(g)] for g in np.linspace(0,2*np.pi,10,endpoint=False)]
            V=np.array(V)*s*np.array([1,.8,1]);F=np.array([[u*10+v,u*10+(v+1)%10,(u+1)*10+(v+1)%10,(u+1)*10+v] for u in range(6) for v in range(10)]);nn=n0[i];ax=np.cross([0,1,0],nn);l=np.linalg.norm(ax);R=rot(ax/l,np.arccos(np.clip(nn[1],-1,1))) if l>1e-4 else np.eye(3)
            o.append((V@R.T+p[i]+nn*(.10-s*.30),F,'ember' if r.random()<.62 else 'bone',.9,bn))
    return o
CAST=[
 dict(name='wade',shape=('male',.62,'caucasian',.72,.62,.55),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',hair='short02',hairc='6b6258',eye='grey_eye',seed=11,bot='8a4a1c',top='6f6c64',dirt=.45,soot=.35,bands=[('leg',.62,.70,'b9d62a'),('leg',.36,.43,'b9d62a')],gear=lambda c:hat(c)+belt(c,'black',False)+pack(c,'olive',(2.2,2.8,.9),False)),
 dict(name='nora',shape=('female',.35,'african',.55,.42,.5),skin='young_african_female/textures/young_darkskinned_female_diffuse.png',suit='female_casualsuit01',delogo=1,shoes='shoes01',hair='braid01' if 0 else 'ponytail01',hairc='17110e',eye='brown_eye',seed=12,top='27324a',vestc='b9d62a',vestt=.12,bot='1f2530',dirt=.25,bands=[('leg',.50,.57,'b9d62a')],gear=lambda c:pack(c)+belt(c,'black',False)),
 dict(name='eli',shape=('male',.12,'asian',.6,.42,.45),skin='young_asian_male/textures/young_lightskinned_male_diffuse3.png',suit='male_casualsuit05',shoes='shoes02',hair='short01',hairc='1b1512',eye='brown_eye',seed=13,dirt=.4,gear=lambda c:belt(c,'leather',True)),
 dict(name='june',shape=('female',.45,'caucasian',.6,.45,.62),skin='middleage_caucasian_female/textures/middleage_lightskinned_female_diffuse.png',suit='female_elegantsuit01' if 0 else 'female_casualsuit01',delogo=1,shoes='shoes04',hair='bob02',hairc='4a3020',eye='green_eye',seed=14,top='6d6147',vestc='1d1f23',vestt=.22,bot='3a382f',dirt=.3,gear=lambda c:rig_(c)+belt(c,'black',True)),
]
G={'head/head-fat-decr':.6,'head/head-age-incr':.5,'cheek/l-cheek-volume-decr':.9,'cheek/r-cheek-volume-decr':.9}
def gm(o=.35,**k):
    d=dict(G);d['expression/units/caucasian/mouth-open']=o
    for s in('left','right'): d[f'expression/units/caucasian/eyebrows-{s}-down']=.6;d[f'expression/units/caucasian/nose-{s}-elevation']=.6
    d.update({a.replace('__','/').replace('_','-'):b for a,b in k.items()});return d
CL=dict(inf=1,curl=(.35,.75,.6),thumb=.2)
CAST+=[
 dict(name='inf_miner',shape=('male',.4,'caucasian',.5,.4,.5),morph=gm(.4),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',hair='short01',hairc='1a1816',seed=21,bot='39404e',top='7d776b',dirt=.7,soot=.75,gear=lambda c:hat(c,'white'),**CL),
 dict(name='inf_plaid',shape=('male',.2,'caucasian',.45,.3,.5),morph=gm(.55),skin='young_caucasian_male/textures/young_lightskinned_male_diffuse.png',suit='male_casualsuit03',shoes='shoes02',hair='short02',hairc='4a3a2a',seed=22,dirt=.55,soot=.15,**CL),
 dict(name='inf_heavy',shape=('male',.6,'caucasian',.35,.85,.45),morph=gm(.3),skin='old_caucasian_male/textures/old_lightskinned_male_diffuse.png',suit='male_casualsuit06',delogo=1,shoes='shoes06',hair='short04',hairc='77716a',seed=23,top='7a6f58',dirt=.6,soot=.1,**CL),
 dict(name='inf_woman',shape=('female',.35,'caucasian',.4,.3,.5),morph=gm(.6),skin='middleage_caucasian_female/textures/middleage_lightskinned_female_diffuse.png',suit='female_casualsuit01',delogo=1,shoes='shoes06',hair='long01',hairc='3b2a1d',seed=24,top='7a3f3a',dirt=.55,soot=.1,**CL),
 dict(name='inf_suit',shape=('male',.75,'african',.4,.4,.6),morph=gm(.45),skin='old_african_male/textures/old_darkskinned_male_diffuse.png',suit='male_casualsuit01',shoes='shoes04',hair='short04',hairc='8a8680',seed=25,tone='6d6a62',dirt=.6,soot=.2,**CL),
 dict(name='sp_kazici',shape=('male',.45,'caucasian',1.0,.8,.7,.3),scale=1.2,morph=gm(.5,arms__upperarms_scale_horiz_incr=0),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',seed=31,bot='2c2f35',top='3a3631',dirt=.9,soot=1.0,vein=.3,glow=(-.55,-.12,'chest'),eyeglow=1.3,gear=lambda c:hat(c,'coal')+crust(c,[('upperarm_r',34),('lowerarm_r',34),('hand_r',12),('clavicle_r',12),('upperarm_l',10),('spine_03',14)]),inf=1,curl=(.9,1.1,.8),thumb=.4),
 dict(name='sp_ciglik',shape=('female',.55,'caucasian',.15,.0,.95,.2),scale=1.04,morph=gm(1.25),skin='old_caucasian_female/textures/old_lightskinned_female_diffuse.png',suit='female_elegantsuit01',hair='long01',hairc='b9b2a4',seed=32,top='4a4550',tone='a3a69a',dirt=.5,vein=.3,glow=(-.24,-.05,'neck'),eyeglow=1.2,shoes='shoes04',pants=0,inf=1,curl=(.2,.4,.3),thumb=.1),
 dict(name='sp_ciger',shape=('male',.55,'caucasian',.3,1.0,.4),scale=1.05,morph=gm(.7,**{'stomach__stomach_tone_decr':1.0,'torso__torso_scale_depth_incr':1.3}),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',seed=33,bot='3d3a34',top='57524a',dirt=.8,soot=.8,vein=.25,glow=(-.34,-.08,'neck'),eyeglow=1.0,hair='short04',hairc='2a2622',gear=lambda c:crust(c,[('neck_01',10),('spine_03',16),('head',5)],sz=(.2,.5)),inf=1,curl=(.4,.6,.5),thumb=.2),
 dict(name='inf_kosucu',shape=('male',.12,'caucasian',.72,.12,.62),morph=gm(1.0),skin='young_caucasian_male/textures/young_lightskinned_male_diffuse.png',suit='male_casualsuit04',delogo=1,shoes='shoes02',hair='short01',hairc='241a12',seed=41,top='5a2f2b',bot='2a2c31',tone='9a9486',dirt=.7,soot=.1,vein=.35,eyeglow=1.3,inf=1,curl=(.25,.55,.45),thumb=.15),
 dict(name='inf_zirhli',shape=('male',.45,'caucasian',.7,.5,.6),scale=1.04,morph=gm(.35),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',seed=42,top='23262b',bot='1c1f24',vestc='15171a',vestt=.35,dirt=.55,soot=.35,gear=lambda c:armor(c)+belt(c,'black',False),**CL),
 dict(name='inf_kor',shape=('male',.35,'caucasian',.35,.05,.5),morph=gm(.9),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',seed=43,bot='1b1714',top='1d1815',tone='3a2a22',dirt=.95,soot=1.0,vein=.9,glow=(-.62,-.05,'chest'),eyeglow=1.6,gear=lambda c:crust(c,[('spine_03',34),('head',12),('upperarm_l',14),('upperarm_r',14),('lowerarm_l',14),('lowerarm_r',14),('thigh_l',8),('thigh_r',8)],sz=(.18,.55),seed=9),inf=1,curl=(.3,.6,.5),thumb=.2),
 dict(name='sp_kancaci',shape=('male',.5,'caucasian',.62,.08,.80),scale=1.04,morph=gm(.8),skin='old_caucasian_male/textures/old_lightskinned_male_diffuse.png',suit='male_worksuit01',shoes='shoes04',seed=51,bot='23262a',top='5a5234',tone='8b8c78',dirt=.85,soot=.25,vein=.3,eyeglow=1.1,gear=lambda c:hat(c,'olive',False)+zincirli(c),inf=1,curl=(.7,.9,.7),thumb=.35),
 dict(name='sp_katranci',shape=('male',.4,'caucasian',.18,.22,.75),scale=1.0,morph=gm(1.35),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_casualsuit03',shoes='shoes02',seed=52,bot='26231f',top='4a4338',tone='6f7268',dirt=.8,soot=.3,vein=.7,tar=.75,eyeglow=.9,gear=lambda c:damla(c),inf=1,curl=(.25,.5,.45),thumb=.15),
 dict(name='sp_grizu',shape=('male',.5,'caucasian',.15,1.0,.36),scale=1.02,morph=gm(.9,**{'stomach__stomach_tone_decr':1.0,'stomach__stomach_pregnant_incr':1.0,'torso__torso_scale_depth_incr':1.6}),skin='middleage_caucasian_male/textures/middleage_lightskinned_male_diffuse.png',suit='male_casualsuit06',delogo=1,shoes='shoes06',seed=53,bot='3a3428',top='6a5a33',tone='a08d62',dirt=.75,soot=.2,vein=.9,glow=(-.70,-.10,'chest'),eyeglow=1.4,gear=lambda c:kabarcik(c),inf=1,curl=(.3,.5,.4),thumb=.15),
]
