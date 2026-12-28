import json,gzip,re,os,numpy as np,cv2,functools
from texlib import *
D='/home/claude/dl/an/x/anny/data/mpfb2/';M='/home/claude/dl/md/package/public/data/'
@functools.lru_cache(None)
def base():
    v=[];vt=[];f=[];g=None;gv={}
    for l in open(D+'3dobjs/base.obj'):
        s=l.split()
        if not s: continue
        if s[0]=='v': v.append([float(x) for x in s[1:4]])
        elif s[0]=='vt': vt.append([float(x) for x in s[1:3]])
        elif s[0]=='g': g=s[1]
        elif s[0]=='f':
            c=[[int(y) if y else 0 for y in x.split('/')] for x in s[1:]]
            a=[x[0]-1 for x in c];b=[x[1]-1 for x in c]
            if len(a)==3: a.append(a[0]);b.append(b[0])
            gv.setdefault(g,set()).update(a)
            if g=='body': f.append((a[:4],b[:4]))
    return np.array(v,'f8'),np.array(vt,'f4'),np.array([x[0] for x in f]),np.array([x[1] for x in f]),{k:np.array(sorted(s)) for k,s in gv.items()}
@functools.lru_cache(None)
def target(name):
    a=np.array([l.split() for l in gzip.open(D+'targets/'+name+'.target.gz','rt') if l.strip() and l[0]!='#'],'f8')
    if not len(a): return np.zeros(0,int),np.zeros((0,3))
    return a[:,0].astype(int),a[:,1:]
def shape(sex,age,race,mus,wei,hei=.5,prop=.6,extra={}):
    v=base()[0].copy()
    def ad(n,w):
        if abs(w)<1e-4: return
        try: i,d=target(n)
        except FileNotFoundError: print('missing',n);return
        v[i]+=d*w
    A={'young':1-age,'old':age}
    mu={'minmuscle':max(0,1-2*mus),'averagemuscle':1-abs(2*mus-1),'maxmuscle':max(0,2*mus-1)}
    we={'minweight':max(0,1-2*wei),'averageweight':1-abs(2*wei-1),'maxweight':max(0,2*wei-1)}
    for a,x in A.items():
        ad(f'macrodetails/{race}-{sex}-{a}',x)
        for m,y in mu.items():
            for w,z in we.items():
                k=x*y*z
                ad(f'macrodetails/universal-{sex}-{a}-{m}-{w}',k)
                if k:
                    if hei!=.5: ad(f'macrodetails/height/{sex}-{a}-{m}-{w}-'+('maxheight' if hei>.5 else 'minheight'),k*abs(hei-.5)*2)
                    if prop!=.5: ad(f'macrodetails/proportions/{sex}-{a}-{m}-{w}-'+('idealproportions' if prop>.5 else 'uncommonproportions'),k*abs(prop-.5)*2)
    for k,w in extra.items(): ad(k,w)
    return v
def proxy(path,v,infl=0):
    n=path.split('/')[-1];d=json.load(open(M+'proxies/'+path+'/'+n+'.json'))
    r=np.array(d['ref_vIdxs']);w=np.array(d['weights'],'f8');o=np.array(d['offsets'],'f8')
    p=(v[r]*w[...,None]).sum(1)+o
    F=np.array(d['faces']).reshape(-1,10);uv=np.array(d['uvs'][0],'f4').reshape(-1,2)
    dv=np.array(d['metadata'].get('deleteVerts') or [0]*19158,bool)
    return dict(p=p,f=F[:,1:5],fu=F[:,6:10],uv=uv,ref=r,rw=np.abs(w)/np.abs(w).sum(1,keepdims=True),dele=dv)
@functools.lru_cache(None)
def rig():
    R=json.load(open(D+'rigs/standard/rig.game_engine.json'));W=json.load(open(D+'rigs/standard/weights.game_engine.json'))['weights']
    names=list(R);m=np.zeros((19158,len(names)),'f4')
    for k,l in W.items():
        if k in names and l:
            a=np.array(l);m[a[:,0].astype(int),names.index(k)]=a[:,1]
    root=names.index('Root');m[:,root]=0
    s=m.sum(1);m[s==0,names.index('pelvis')]=1;m/=m.sum(1,keepdims=True)
    return R,names,m
def joints(v):
    R,names,_=rig();g=base()[4];o={}
    def pt(e):
        s=e['strategy']
        if s=='CUBE': return v[g[e['cube_name']]].mean(0)
        if s=='VERTEX': return v[e['vertex_index']]
        if s=='MEAN': return v[e['vertex_indices']].mean(0)
        raise Exception(s)
    for n in names: o[n]=(pt(R[n]['head']),pt(R[n]['tail']))
    return o
def vn(p,f):
    n=np.zeros_like(p);a,b,c,d=(p[f[:,i]] for i in range(4));fn=np.cross(c-a,d-b)
    for i in range(4): np.add.at(n,f[:,i],fn)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
def tris(f): return np.concatenate([f[:,[0,1,2]],f[:,[0,2,3]]])
def posmap(p,f,uv,fu,sz):
    n=vn(p,f);t=tris(f);tu=tris(fu);at=np.concatenate([p[t],n[t]],2);return raster(uv[tu].reshape(-1,6),at,sz,sz,8)
def img(path,sz):
    i=cv2.imread(M+path,-1)
    if i is None: raise Exception(path)
    i=cv2.resize(i,(sz,sz),interpolation=cv2.INTER_LANCZOS4).astype('f4')/255
    i=np.clip(i,0,1);return i[...,[2,1,0]] if i.shape[2]==3 else i[...,[2,1,0,3]]

def rot(ax,a):
    ax=ax/np.linalg.norm(ax);K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]);return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
FING=['index','middle','ring','pinky']
def curl(j,amt,thumb=.35):
    R,names,_=rig();X={}
    for s in 'lr':
        hd=j['hand_'+s][0];mid=j['middle_01_'+s][0];ix=j['index_01_'+s][0];pk=j['pinky_01_'+s][0]
        across=(pk-ix)/np.linalg.norm(pk-ix);along=(mid-hd)/np.linalg.norm(mid-hd);sg=1 if s=='l' else -1
        for f in FING:
            T=np.eye(4)
            for k in (1,2,3):
                n=f'{f}_0{k}_{s}';h=j[n][0];A=np.eye(4);r=rot(across,sg*amt[k-1]*AX);A[:3,:3]=r;A[:3,3]=h-r@h;T=T@A;X[n]=T
        T=np.eye(4)
        for k in (1,2,3):
            n=f'thumb_0{k}_{s}';h=j[n][0];ax=np.cross(along,across)*sg*-1;ax=ax*.6+across*.6*sg;A=np.eye(4);r=rot(ax,thumb*AX);A[:3,:3]=r;A[:3,3]=h-r@h;T=T@A;X[n]=T
    return X
AX=1
def applyx(p,w,X):
    R,names,_=rig();o=np.zeros_like(p);h=np.c_[p,np.ones(len(p))]
    for i,n in enumerate(names):
        k=w[:,i]
        if k.max()<=0: continue
        o+=k[:,None]*((h@X[n].T)[:,:3] if n in X else p)
    return o
def collapse(w,fingers=False):
    R,names,_=rig();keep=[n for n in names if n!='Root' and (fingers or not re.match('(index|middle|ring|pinky|thumb)_',n))]
    o=np.zeros((len(w),len(keep)),'f4')
    for i,n in enumerate(names):
        t=n
        if n=='Root': t='pelvis'
        while t not in keep: t=R[t]['parent']
        o[:,keep.index(t)]+=w[:,i]
    return o,keep
