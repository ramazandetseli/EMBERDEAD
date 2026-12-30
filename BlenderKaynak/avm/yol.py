import sys;sys.path.insert(0,'/home/claude/avm')
from cikar import *
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from collections import deque
V=[];F=[];n=0
for k,p in P.items():
    if k=='avm_sus': continue
    for m,l in p.items():
        for v,f,u in l:
            V+=[tuple(q) for q in v];F+=[[a+n for a in (q[:3] if q[2]==q[3] else q)] for q in f.tolist()];n+=len(v)
T=BVHTree.FromPolygons(V,F);D=Vector((0,-1,0));dirs=[Vector((math.cos(a),0,math.sin(a))) for a in np.linspace(0,2*np.pi,8,endpoint=False)]
S=.25
def floor(x,y,z):
    h=T.ray_cast(Vector((x,y+.5,z)),D,1.05);return None if h[0] is None else h[0].y
def ok(x,y,z):
    if T.ray_cast(Vector((x,y+.3,z)),Vector((0,1,0)),1.5)[0] is not None: return False
    return all(T.ray_cast(Vector((x,y+h,z)),d,.33)[0] is None for h in(.55,1.3) for d in dirs)
st=(round(-16.6/S),round(-146.6/S));y0=floor(st[0]*S,0,st[1]*S);seen={(st[0],st[1],round(y0*4))};Q=deque([(st[0],st[1],y0)]);goal={'atriyum':(0,0,-138),'ust':(9.3,4.2,-125),'koridor':(0,4.2,-108.5),'otopark':(-22.6,0,-104),'tunel':(0,0,-60),'kasaba':(0,0,-27),'eczane':(-16,0,-131.5),'spor':(15,0,-133.6),'hirdavat':(14.8,0,-128),'yemekkati':(-16,4.2,-135),'kitap':(14,0,-144)};hit={}
while Q:
    x,z,y=Q.popleft()
    for k,g in goal.items():
        if k not in hit and abs(x*S-g[0])<.6 and abs(z*S-g[2])<.6 and abs(y-g[1])<.6: hit[k]=1
    for dx,dz in((1,0),(-1,0),(0,1),(0,-1)):
        X,Z=x+dx,z+dz
        if Z*S>-26.5: continue
        h=floor(X*S,y,Z*S)
        if h is None or abs(h-y)>.45: continue
        k=(X,Z,round(h*4))
        if k in seen or not ok(X*S,h,Z*S): continue
        seen.add(k);Q.append((X,Z,h))
print('YOL',len(seen),'ulaşılan',sorted(hit),'ULAŞILAMAYAN',sorted(set(goal)-set(hit)))
