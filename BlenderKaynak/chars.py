import sys,numpy as np,cv2,json,os
from human import *
from prims import *
O='/home/claude/out/'
AT=2048
REG=dict(skin=(0,0,1024),cloth=(1024,0,1024),shoe=(0,1024,512),eye=(512,1024,256),teeth=(768,1024,256),kit=(1024,1024,1024))
PATCH=['yellow','rubber','steel','olive','black','lamp','red','white','leather','navy','hivis','coal','gold','grey','ember','bone']
def ruv(uv,r,sub=None):
    x,y,s=REG[r]
    if sub is not None: q=s/4;x+=q*(sub%4);y+=q*(sub//4);s=q;uv=np.clip(uv,0,1)*.94+.03
    o=np.empty_like(uv);o[...,0]=(x+uv[...,0]*s)/AT;o[...,1]=1-(y+(1-uv[...,1])*s)/AT;return o
class Atlas:
    def __init__(s):
        s.a=np.full((AT,AT,3),.2,'f4');s.n=np.zeros((AT,AT,3),'f4');s.n[...,2]=1;s.m=np.zeros((AT,AT),'f4');s.o=np.ones((AT,AT),'f4');s.s=np.full((AT,AT),.2,'f4');s.e=np.zeros((AT,AT,3),'f4')
    def put(s,r,a,n,m,o,sm,e=None):
        x,y,z=REG[r];q=(slice(y,y+z),slice(x,x+z));s.a[q]=a;s.n[q]=n;s.m[q]=m;s.o[q]=o;s.s[q]=sm
        if e is not None: s.e[q]=e
def kit(seed=0):
    A=np.zeros((1024,1024,3),'f4');H=np.zeros((1024,1024),'f4');Mt=np.zeros_like(H);S=np.zeros_like(H);E=np.zeros_like(A);g=grid(256)
    C=dict(yellow='c9971c',rubber='1c1c1d',steel='6d6f70',olive='4a4a33',black='202226',lamp='fff2cf',red='8e1f1a',white='c9c6bd',leather='4b2f1d',navy='232c40',hivis='b9d62a',coal='141210',gold='b08a3a',grey='55585a',ember='ff6a14',bone='b9a88a')
    for i,k in enumerate(PATCH):
        y,x=(i//4)*256,(i%4)*256;q=(slice(y,y+256),slice(x,x+256));f=fbm(g+i,4,5,seed=seed+i);sc=np.abs(fbm(g*[1,6,1]+i*3,6,3,seed=9+i));scr=1-ss(0,.02,sc);dirt=ss(-.05,.35,fbm(g+i*7,3,5,seed=seed+40))
        c=rgb(C[k])*(1+.25*f[...,None]);h=f*.15;s=.3;m=0
        if k in('olive','black','navy','red','hivis','grey'):
            u=np.arange(256);w=np.sin(u*np.pi/2)[None]*np.sin(u*np.pi/2)[:,None];h=h+w*.12;c=c*(1+.1*w[...,None]);s=.18
        if k in('yellow','white','rubber'): s=.55;c=mix(c,[.25,.22,.18],scr*.5);h-=scr*.4
        if k in('steel','gold'): m=1;s=.6-.25*dirt;c=mix(c,[.8,.8,.78],scr*.6)
        if k=='leather': w1,w2,_=worley(g,24,3,-24);h+=w1*.4;s=.42
        if k=='coal': w1,w2,_=worley(g,9,3,-9);h+=w1*2;c=c*(.6+w1[...,None]);s=.45;v=1-ss(0,.09,w2-w1);E[q]=(np.array([1,.28,.04])*(v*ss(.0,.3,fbm(g,3,3,seed=5)))[...,None])
        if k=='lamp': E[q]=[1,.85,.6];c=np.broadcast_to(rgb(C[k]),c.shape)
        if k=='ember': E[q]=np.array([1,.35,.05])*(.5+.5*ss(-.2,.3,f))[...,None]
        if k not in('lamp','ember','coal'): c=mix(c,c*[.42,.38,.33],dirt*.7);s=s*(1-.5*dirt)
        A[q]=c;H[q]=h;Mt[q]=m;S[q]=s
    return A,nrm(H,3,False),Mt,np.ones_like(H),S,E
def paint(ch,P,N,mk,kind,a,nm0,ao,info):
    sz=a.shape[0];inf=ch.get('inf',0);H=np.zeros((sz,sz),'f4');E=np.zeros((sz,sz,3),'f4');sd=ch['seed']
    g=grid(sz);up=N[...,1];y=P[...,1];soot=ch.get('soot',.0)
    big=fbm(P,9,5,seed=sd);fine=fbm(P,60,4,seed=sd+1)
    if kind=='skin':
        w1,_,_=worley(P,420,sd);H+=-(1-ss(0,.45,w1))*.35+fine*.5
        sm=.36+.1*fine;md_=info['mouth'];d=np.linalg.norm((P-md_)*[1,.8,1],axis=2)
        de=np.minimum(*[np.linalg.norm(P-e,axis=2) for e in info['eyes']])
        if inf:
            l=a.mean(2,keepdims=True);t=rgb(ch.get('tone','8f9384'));a=mix(a,l/ max(l[mk>0].mean(),.1)*t*.78,.72)
            a=mix(a,a*[.72,.58,.62],ss(.0,.45,big)*.8)
            wp=P+np.dstack([fbm(P+k,14,3,seed=sd+k) for k in(2,5,8)])*.025
            r1=np.abs(fbm(wp,16,2,seed=sd+11));r2=np.abs(fbm(wp,38,2,seed=sd+12));reg=ss(-.12,.3,fbm(P,5,3,seed=sd+13)+.12*(de<.12)+ch.get('vein',.1))
            v=np.maximum(1-ss(.0,.05,r1),.75*(1-ss(0,.07,r2)))*reg;H+=v*1.3
            a=mix(a,[.075,.07,.085],v*.82)
            if ch.get('glow'):
                gl=(1-ss(0,.028,r1))*reg*ss(ch['glow'][0],ch['glow'][1],-np.linalg.norm(P-info[ch['glow'][2]],axis=2));E+=np.array([1,.3,.05])*gl[...,None]
            a=mix(a,[.16,.09,.1],(1-ss(.012,.034,de))*.8)
            wn=ss(.33,.42,fbm(P,11,4,seed=sd+21));a=mix(a,mix([.22,.03,.025],[.36,.09,.07],ss(-.2,.2,fine)),wn);H-=wn*1.6-fine*wn*1.5;sm=sm+wn*.3
            bl=1-ss(.015,.075,d+.035*fbm(P,40,4,seed=sd+3));drip=(1-ss(.0,.035,np.abs(P[...,0]-md_[0])+.02*fbm(P*[1,.2,1],70,3,seed=sd)))*(y<md_[1])*(y>md_[1]-.3)*(P[...,2]>md_[2]-.12);bl=np.maximum(bl,drip*.8)
            hd=ss(.05,.0,np.minimum(np.linalg.norm(P-info['hl'],axis=2),np.linalg.norm(P-info['hr'],axis=2))-.12);bl=np.maximum(bl,hd*ss(-.1,.25,fbm(P,18,4,seed=sd+4)))
            a=mix(a,[.17,.02,.018],bl*.88);sm=sm+bl*.35;H+=bl*.3
        else:
            a=a*(1+.10*fine[...,None]);a=mix(a,a*[.95,.75,.72],(1-ss(.0,.03,d))*.0)
            sw=ss(.05,.35,fbm(P,7,3,seed=sd+5));sm=sm+.14*sw
        so=ss(-.15,.35,fbm(P,8,5,seed=sd+31))*(soot);a=mix(a,[.06,.055,.05],so);sm=sm*(1-.5*so)
        st=3.2
    elif kind=='cloth' or kind=='shoe':
        if kind=='cloth':
            sat=a.max(2)-a.min(2);logo=((a[...,0]>a[...,2]*(.8 if ch['suit'][0]=='f' else 1.06))&(sat>.05)&(info['low']<.5)&(np.abs(P[...,0])<.17)&(y>info['waist']+.12)&(N[...,2]>.2)) if ch.get('delogo') else None
            if logo is not None:
                lm=cv2.dilate(logo.astype('u1')*255,np.ones((15,15)));a=cv2.inpaint((a*255).astype('u1'),lm,7,cv2.INPAINT_TELEA).astype('f4')/255
                if nm0 is not None: nm0=np.where(lm[...,None]>0,np.array([0,0,1.]),nm0).astype('f4')
            jean=ss(.4,.6,info['low'])
            tp=ch.get('top');bt=ch.get('bot')
            l=a.mean(2,keepdims=True)
            def tint(c,mskk):
                q=(l/ max(1e-3,np.median(l[(mk>0)&(mskk>.5)])))**.8*rgb(c);return np.clip(q,0,1)
            if tp: a=mix(a,tint(tp,1-jean),1-jean)
            if bt: a=mix(a,tint(bt,jean),jean)
            if ch.get('vestc'):
                vm=info['vestf'](P);bd=ss(.02,.10,vm);a=mix(a,rgb(ch['vestc'])*(.8+.4*l),bd*(1-jean));H+=bd*3;H-=(ss(.12,.2,vm)*(1-ss(.2,.28,vm)))*1.2
                if ch['vestc']=='b9d62a':
                    for x0 in (.085,):
                        o=ss(.022,.016,np.abs(np.abs(P[...,0])-x0))*bd*(1-jean);a=mix(a,[.74,.75,.74],o)
                    o=ss(.024,.018,np.abs(y-info['chest'][1]+.05))*bd*(1-jean);a=mix(a,[.74,.75,.74],o);a=mix(a,[.25,.27,.3],ss(.004,.001,np.abs(P[...,0]))*(N[...,2]>0)*bd*(1-jean))
            for (kk,y0,y1,c) in ch.get('bands',[]):
                yy=y if kk!='arm' else info['armt'](P);o=ss(y0-.002,y0+.002,yy)*ss(y1+.002,y1-.002,yy)*((info['isarm'](P)>.5) if kk=='arm' else (info['isarm'](P)<.5))
                ed=o*(ss(y0+.012,y0+.016,yy)*ss(y1-.012,y1-.016,yy));a=mix(a,rgb(c),o*.95);a=mix(a,[.72,.73,.72],ed)
            u=(np.arange(sz)*np.pi/2.0);w=np.sin(u)[None]*np.sin(u)[:,None];di=np.sin((np.arange(sz)[None]+np.arange(sz)[:,None])*np.pi/3);H+=.18*w*(1-jean)+.25*di*jean;a=a*(1+.06*(w*(1-jean)+di*jean))[...,None]
            wr=fbm(P*[1,.6,1],16,4,mode=1,seed=sd+6);H+=wr*2.2;a=a*(.92+.16*wr[...,None])
            sm=np.full((sz,sz),.16,'f4');st=2.4
        else: sm=np.full((sz,sz),.4,'f4');st=1.8;H+=fine*.6
        dl=ch.get('dirt',.35);mud=ss(.45,.0,y+.25*big)*.85*min(1,dl*1.6);gr=ss(.05,.45,fbm(P,6,6,seed=sd+7))*dl*1.4
        a=mix(a,a*[.42,.38,.34],np.clip(gr,0,1));a=mix(a,mix([.12,.095,.07],[.2,.165,.125],ss(-.2,.2,fine)),np.clip(mud,0,.9));H+=mud*fine*2
        if inf:
            b=ss(.18,.36,fbm(P,7,5,seed=sd+8)+.25*ss(.35,.0,np.linalg.norm((P-info['mouth'])*[1,.6,1],axis=2)));a=mix(a,mix([.09,.012,.012],[.17,.025,.02],ss(-.2,.2,fine)),b*.93);sm=sm+b*.28
            t=ss(.36,.385,fbm(P,10,4,seed=sd+9));ed=ss(.31,.36,fbm(P,10,4,seed=sd+9))*(1-t);a=mix(a,[.1,.08,.07],ed*.7);sk=mix([.30,.08,.07],rgb(ch.get('tone','8f9384'))*.6,ss(-.1,.2,big));a=mix(a,sk,t);H-=t*4;sm=sm+t*.3
        so=ss(-.2,.35,fbm(P,5,5,seed=sd+33))*soot;a=mix(a,[.045,.042,.04],so)
        wet=ch.get('wet',.12);sm=sm+wet
    if ch.get('tar') and kind in('skin','cloth'):
        mo=info['mouth'];nz=fbm(P,9,4,seed=sd+61);dr=fbm(P*np.array([1,.10,1],'f4'),42,3,seed=sd+62);dn=mo[1]-y;fr=ss(-.02,.05,P[...,2]-info['chest'][2]+.09);wd=.055+.16*np.clip(dn/.3,0,1)
        t=ss(.035,.0,np.linalg.norm((P-mo)*[.8,.9,1],axis=2)-.045+.03*nz)
        t=np.maximum(t,ss(.0,.05,wd*(1+.6*nz)-np.abs(P[...,0]))*(dn>0)*ss(ch['tar'],ch['tar']*.55,dn+.22*dr+.08*nz)*fr)
        ha=np.minimum(np.linalg.norm(P-info['hl'],axis=2),np.linalg.norm(P-info['hr'],axis=2));t=np.maximum(t,ss(.30,.10,ha+.08*nz+.05*dr))
        a=mix(a,mix([.010,.009,.009],[.035,.028,.022],ss(0,.4,fine)),t*.985);sm=sm*(1-t)+t*(.9+.03*fine);H=H*(1-.75*t)+t*(2.4+dr*3);E=E*(1-t)[...,None]
    n=nrm(cv2.GaussianBlur(H,(0,0),.7),st,False)
    if nm0 is not None: n=blend(nm0,n)
    cav=np.clip(1+(H-cv2.GaussianBlur(H,(0,0),6))*.12,.5,1);o=cav*(ao if ao is not None else 1)
    return a*(.55+.45*o[...,None]),n,np.zeros((sz,sz),'f4'),o,np.clip(sm,.03,.92),E
def decode(i): n=i[...,:3]*2-1;n[...,2]=np.maximum(n[...,2],.1);return n/np.linalg.norm(n,axis=2,keepdims=True)
def build(ch):
    v=shape(*ch['shape'],extra=ch.get('morph',{}));_,vt,bf,bfu,grp=base();gy=v[:13380,1].min()
    v=v-[0,gy,0];sc=ch.get('scale',1);v=v*sc
    prox=[]
    if ch.get('suit'): prox.append(('cloth','clothes/'+ch['suit']))
    if ch.get('shoes'): prox.append(('shoe','clothes/'+ch['shoes']))
    prox+=[('eye','eyes/Low-Poly'),('teeth','teeth/Teeth_Base')]
    if ch.get('hair'): prox.append(('hair','hair/'+ch['hair']))
    parts=[];dele=np.zeros(19158,bool);R,names,W=rig()
    j=joints(v);X=curl(j,ch.get('curl',(.7,.9,.6)),ch.get('thumb',.35))
    for k,p in prox:
        d=proxy(p,v/sc);d['p']*=sc
        if k in('cloth','shoe'): dele|=d['dele']
        w=(W[d['ref']]*d['rw'][...,None]).sum(1)
        if k=='cloth':
            lab=np.arange(len(d['p']))
            while True:
                mn=lab[d['f']].min(1);o_=lab.copy()
                for q in range(4): np.minimum.at(lab,d['f'][:,q],mn)
                if (o_==lab).all(): break
            ymn=np.full(len(lab),1e9);np.minimum.at(ymn,lab,d['p'][:,1]);lowv=(ymn[lab]<6.0*sc).astype('f4')
        if k=='shoe':
            for sd_ in 'lr':
                f0=j['foot_'+sd_][0];f1=j['calf_'+sd_][0];m_=(np.sign(d['p'][:,0])==np.sign(f0[0]))&(d['p'][:,1]>f0[1]+.12*sc);ax=f0+(f1-f0)*((d['p'][m_,1:2]-f0[1])/(f1[1]-f0[1]));d['p'][m_]=ax+(d['p'][m_]-ax)*np.array([.8,1,.8])
        parts.append([k,d['p'],d['f'],d['uv'][d['fu']],w])
    if ch.get('pants',1):
        fy=v[bf].mean(1);ak=j['foot_l'][0][1];wx=j['thigh_l'][0][1];lg=W[:,[names.index(b+x) for b in('thigh_','calf_') for x in 'lr']].sum(1)[bf].mean(1);dele_f=(fy[:,1]>ak+.45)&(fy[:,1]<wx+.6)&(lg>.35)
    else: dele_f=np.zeros(len(bf),bool)
    keep=~dele[bf].all(1)&~dele_f;parts.insert(0,['skin',v,bf[keep],vt[bfu[keep]],W])
    M=.1
    gm=lambda n:v[grp[n]].mean(0)*M
    info=dict(mouth=(gm('helper-upper-teeth')+gm('helper-lower-teeth'))/2+[0,0,.035],eyes=[gm('helper-l-eye'),gm('helper-r-eye')],hl=j['hand_l'][1]*M,hr=j['hand_r'][1]*M,waist=j['spine_01'][0][1]*M+ch.get('waist',.0),chest=j['spine_03'][0]*M+[0,.12,.1],belly=j['spine_01'][0]*M+[0,.02,.12],neck=j['neck_01'][0]*M+[0,.03,.06])
    ua=[j['upperarm_'+s][0]*M for s in 'lr'];ha=[j['hand_'+s][0]*M for s in 'lr']
    def armt(P):
        o=None
        for a,b in zip(ua,ha):
            d=b-a;t=((P-a)@d)/(d@d);t=np.where(np.sign(P[...,0])==np.sign(a[0]),t,-9);o=t if o is None else np.maximum(o,t)
        return o
    info['armt']=armt;info['isarm']=lambda P:(armt(P)>.18).astype('f4')*(np.abs(P[...,0])>abs(ua[0][0])*1.02)
    npt=(j['neck_01'][0]+[0,.25,.2])*M;ax_=abs(ua[0][0]);sy=ua[0][1]
    def vestf(P):
        x=np.abs(P[...,0]);y=P[...,1];arm=np.where(y>sy-.13,ax_*.80-x,np.where(y>sy-.2,(ax_*.80+(sy-.13-y)*1.6)-x,ax_*1.35-x))
        nk=np.linalg.norm((P-npt)*[1,.75,.9],axis=-1)-.098;lo=(y-(info['waist']+.0))
        return np.clip(np.minimum(np.minimum(arm*1.6,nk*1.3),lo),-1,1)*4
    info['vestf']=vestf
    A=Atlas();A.put('kit',*kit(ch['seed']))
    def full(kind):
        q=[x for x in parts if x[0]==kind][0];p,m=posmap(*[q[1]*M,q[2]],q[3].reshape(-1,2),np.arange(q[3].shape[0]*4).reshape(-1,4),REG[kind][2]);n=p[...,3:]/np.maximum(np.linalg.norm(p[...,3:],axis=2,keepdims=True),1e-6);return p[...,:3],n,m
    P,N,mk=full('skin');A.put('skin',*paint(ch,P,N,mk,'skin',img('skins/'+ch['skin'],1024)[...,:3],None,None,info))
    for k in('cloth','shoe'):
        if any(x[0]==k for x in parts):
            n=ch['suit'] if k=='cloth' else ch['shoes'];P,N,mk=full(k);z=REG[k][2]
            if k=='cloth':
                q=[x for x in parts if x[0]==k][0];t=tris(q[2]);tu=tris(np.arange(q[3].shape[0]*4).reshape(-1,4));info['low']=raster(q[3].reshape(-1,2)[tu].reshape(-1,6),lowv[t][...,None],z,z,8)[0][...,0]
                if ch.get('vestc'):
                    vv=ss(.0,.16,vestf(q[1]*M))*(1-lowv);q[1]=q[1]+vn(q[1],q[2])*(vv*ch.get('vestt',.1))[:,None]
            b=f'proxies/clothes/{n}/textures/{n}_'
            nm=decode(img(b+'normal.png',z)) if os.path.exists(M_(b+'normal.png')) else None;ao=img(b+'ao.png',z)[...,0]*.7+.3 if os.path.exists(M_(b+'ao.png')) else None
            A.put(k,*paint(ch,P,N,mk,k,img(b+'diffuse.png',z)[...,:3],nm,ao,info))
    e=img('proxies/eyes/Low-Poly/textures/'+ch.get('eye','brown_eye')+'.png',256)[...,:3];em=np.zeros((256,256,3),'f4')
    if ch.get('inf'):
        l=e.mean(2);mkk=ss(.75,.35,l);e=mix(mix(e,[.62,.56,.42],.6),[.35,.06,.03],0.25);em=np.array([1,.38,.07])*(mkk*ch.get('eyeglow',.8))[...,None];e=mix(e,[.9,.4,.1],mkk*.7)
    fl=np.zeros((256,256,3),'f4');fl[...,2]=1;A.put('eye',e,fl,0,1,.9,em)
    t=np.full((256,256,3),[.72,.66,.52],'f4') if not ch.get('inf') else np.full((256,256,3),[.42,.33,.2],'f4');tp=img('proxies/teeth/Teeth_Base/textures/'+os.listdir(M_('proxies/teeth/Teeth_Base/textures/'))[0],256)[...,:3] if os.path.exists(M_('proxies/teeth/Teeth_Base/textures/')) else t
    A.put('teeth',tp*(np.array([.75,.6,.42]) if ch.get('inf') else 1),fl,0,1,.6)
    V=[];Fc=[];UV=[];Wt=[];mat=[];off=0
    def add(p,f,uv,w,m):
        nonlocal off;V.append(p);Fc.append(f+off);UV.append(uv);Wt.append(w);mat.append(np.full(len(f),m));off+=len(p)
    for k,p,f,uv,w in parts:
        p=applyx(p,w,X);u=np.unique(f);rm=np.full(len(p),-1);rm[u]=np.arange(len(u))
        add(p[u],rm[f],uv if k=='hair' else ruv(np.clip(uv,0,1),k),w[u],1 if k=='hair' else 0)
    ctx=dict(v=v,j=j,parts={x[0]:x for x in parts},names=names,M=M,sc=sc,info=info)
    for p,f,patch,scale,bone in (ch['gear'](ctx) if ch.get('gear') else []):
        if isinstance(bone,str): w=np.zeros((len(p),len(names)),'f4');w[:,names.index(bone)]=1
        else: w=bone
        uv=boxuv(p,f,scale);lo=uv.min(1,keepdims=True);uv=uv-np.floor(lo);uv=np.where(uv.max(1,keepdims=True)>1,uv/np.maximum(uv.max(1,keepdims=True),1),uv)
        add(p,f,ruv(uv.astype('f4'),'kit',PATCH.index(patch)),w,0)
    V=np.vstack(V)*M;Fc=np.vstack(Fc);UV=np.vstack(UV);Wt=np.vstack(Wt);mat=np.concatenate(mat);Wt,bones=collapse(Wt,ch.get('fingers',False))
    jt={n:(j[n][0]*M,(j[n][1])*M) for n in bones}
    nme=ch['name'];saveset(O+'tex/'+nme,A.a,A.n,A.m,A.o,A.s,A.e if A.e.max()>.05 else None)
    if ch.get('hair'):
        h=img(f"proxies/hair/{ch['hair']}/textures/"+[x for x in os.listdir(M_(f"proxies/hair/{ch['hair']}/textures")) if 'diff' in x][0],1024)
        c=h[...,:3]
        if ch.get('hairc'): l=c.mean(2,keepdims=True);c=np.clip(l/max(np.median(l[h[...,3]>.5]),.02)*rgb(ch['hairc']),0,1)
        if ch.get('inf'): c=c*[.7,.62,.55]
        save(O+'tex/'+nme+'_hair_A.png',np.dstack([c,h[...,3]]))
    return dict(name=nme,V=V,F=Fc,UV=UV,W=Wt,mat=mat,bones=bones,j=jt,parent={b:(R[b]['parent'] if R[b]['parent'] in bones else None) for b in bones})
def M_(p): return '/home/claude/dl/md/package/public/data/'+p
