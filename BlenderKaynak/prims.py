import numpy as np
def cbox(c,s,ch=.12,R=None):
    s=np.array(s,'f8')/2;ch=min(ch,s.min()*.95);V=[];idx={}
    for sx in(-1,1):
        for sy in(-1,1):
            for sz in(-1,1):
                S=np.array([sx,sy,sz])
                for a in range(3):
                    p=s-ch;p=p.copy();p[a]=s[a];idx[(sx,sy,sz,a)]=len(V);V.append(p*S)
    F=[]
    for a in range(3):
        b,c2=(a+1)%3,(a+2)%3
        for sg in(-1,1):
            q=[]
            for u,w in((-1,-1),(1,-1),(1,1),(-1,1)):
                S=[0,0,0];S[a]=sg;S[b]=u;S[c2]=w;q.append(idx[(*S,a)])
            F.append(q if sg>0 else q[::-1])
        for u in(-1,1):
            for w in(-1,1):
                S0=[0,0,0];S0[a]=-1;S0[b]=u;S0[c2]=w;S1=list(S0);S1[a]=1
                q=[idx[(*S0,b)],idx[(*S1,b)],idx[(*S1,c2)],idx[(*S0,c2)]];F.append(q if u*w<0 else q[::-1])
    for sx in(-1,1):
        for sy in(-1,1):
            for sz in(-1,1):
                q=[idx[(sx,sy,sz,k)] for k in range(3)];q=q if sx*sy*sz>0 else q[::-1];F.append(q+[q[0]])
    V=np.array(V)
    if R is not None: V=V@np.asarray(R).T
    V=V+np.array(c);F=np.array(F)
    return V,F
def lathe(prof,n=20,axis='y',c=(0,0,0),sx=1,sz=1,R=None):
    prof=np.array(prof,'f8');m=len(prof);a=np.linspace(0,2*np.pi,n,endpoint=False)
    V=np.array([[r*np.cos(t)*sx,y,r*np.sin(t)*sz] for r,y in prof for t in a]);F=[]
    for i in range(m-1):
        for k in range(n):
            q=(k+1)%n;F.append([i*n+k,(i+1)*n+k,(i+1)*n+q,i*n+q])
    if axis=='z': V=V[:,[0,2,1]]*[1,-1,1]
    if axis=='x': V=V[:,[1,0,2]]*[1,-1,1]
    if R is not None: V=V@np.asarray(R).T
    return V+np.array(c),np.array(F)
def tube(path,r,n=8):
    path=np.array(path,'f8');V=[];F=[];r=np.broadcast_to(r,len(path));up=None
    for i,p in enumerate(path):
        d=path[min(i+1,len(path)-1)]-path[max(i-1,0)];d/=np.linalg.norm(d)+1e-9
        if up is None: up=np.array([0,1,0.]) if abs(d[1])<.9 else np.array([1,0,0.])
        s=np.cross(d,up);s/=np.linalg.norm(s);up=np.cross(s,d)
        for k in range(n): t=2*np.pi*k/n;V.append(p+r[i]*(np.cos(t)*s+np.sin(t)*up))
    m=len(path)
    for i in range(m-1):
        for k in range(n): q=(k+1)%n;F.append([i*n+k,i*n+q,(i+1)*n+q,(i+1)*n+k])
    V=np.array(V);b=len(V);V=np.vstack([V,path[0],path[-1]])
    for k in range(n): q=(k+1)%n;F.append([b,q,k,b]);F.append([b+1,(m-1)*n+k,(m-1)*n+q,b+1])
    return V,np.array(F)
def boxuv(V,F,scale):
    P=V[F];n=np.cross(P[:,2]-P[:,0],P[:,3]-P[:,1]);z=np.abs(n).sum(1)<1e-9;n[z]=np.cross(P[z,1]-P[z,0],P[z,2]-P[z,0]);a=np.abs(n).argmax(1)
    ax=np.array([[2,1],[0,2],[0,1]])[a];uv=np.take_along_axis(P,ax[:,None,:].repeat(4,1),2)/scale
    return uv
