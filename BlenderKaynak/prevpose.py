import sys,pickle,bl,bpy,numpy as np,math,mathutils
from prevm import place
import chars
sys.argv
L=[l.split() for l in open('/home/claude/stub/poses.txt')];off={l[1]:np.array(l[2:],float) for l in L if l[0]=='off'};L=[l for l in L if l[0]!='off']
def Q(q): x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
MX=np.diag([-1.,1,1])
def posed(l,arms=False):
    n=l[1].replace('_fp','');d=pickle.load(open(f'/home/claude/out/{n}.pkl','rb'));P={p.split(':')[0]:np.array(p.split(':')[1:],float) for p in l[3:]}
    V=d['V']@MX;o=np.zeros_like(V)
    for i,b in enumerate(d['bones']):
        w=d['W'][:,i:i+1]
        if w.max()>0: o+=w*((V-d['j'][b][0]@MX)@Q(P[b][3:]).T+P[b][:3])
    d=dict(d);
    if arms:
        ia=[i for i,b in enumerate(d['bones']) if b[:-2] in('lowerarm','hand','upperarm')];w=d['W'][:,ia].sum(1);k=(w[d['F']].mean(1)>.6)&(d['V'][d['F']].mean(1)[:,1]>.5);d['F']=d['F'][k];d['UV']=d['UV'][k];d['mat']=d['mat'][k]
    d['V']=o@MX;return d,P
mode=sys.argv[1];out=sys.argv[2];bl.reset();S=bpy.context.scene.collection.objects
def go(l,x,arms=False,o3=None):
    d,P=posed(l,arms);ms=[bl.mat(l[0],'/home/claude/out/tex/'+d['name'])]
    import os
    if os.path.exists(f"/home/claude/out/tex/{d['name']}_hair_A.png"): ms.append(bl.mat(l[0]+'h',f"/home/claude/out/tex/{d['name']}_hair",alpha=True))
    t=np.array([x,0,0]) if o3 is None else o3@MX
    bl.mesh(l[0],d['V']+t,d['F'],d['UV'],ms,d['mat'])
    if 'gun' in P:
        g,_=place(l[2]);q=bpy.data.objects.new('g',g.data);S.link(q);R=MX@Q(P['gun'][3:])@MX;p=P['gun'][:3]@MX+t;C=np.array([[1,0,0],[0,0,-1],[0,1,0]]);M=np.eye(4);M[:3,:3]=C@R@C.T;M[:3,3]=C@p;q.matrix_world=mathutils.Matrix(M.tolist())
if mode=='v':
    l=[x for x in L if x[0]==sys.argv[3]][0];go(l,0,True,off[l[0]]);place(l[2])[0].hide_render=True
    c=bl.cam((0,0,0),(0,-1,0),62);a=bl.light('AREA',(-.5,.3,1),14,(1,.95,.88),.6);bl.look(a,(0,-.5,-.1));c.data.sensor_fit='VERTICAL';c.data.angle=math.radians(62);c.data.clip_start=.02
    bl.render(out,960,540,20,(.1,.12,.15))
else:
    q=[l for l in L if l[0][0]==mode]
    for i,l in enumerate(q): go(l,(i-(len(q)-1)/2)*1.35)
    for l in q:
        if 'gun' in ' '.join(l[3:]): place(l[2])[0].hide_render=True
    bl.mesh('fl',[[-20,0,-20],[20,0,-20],[20,0,20],[-20,0,20]],np.array([[0,3,2,1]]),np.zeros((1,4,2)),[bpy.data.materials.new('f')],[0])
    a=bl.light('AREA',(-4,-4,5),500,(1,.94,.86),3);bl.look(a,(0,0,1));a=bl.light('AREA',(5,1,4),300,(.7,.8,1),2);bl.look(a,(0,0,1))
    bl.cam((-3.2,-8.2,1.9),(0,-.1,.85),46);bl.render(out,1600,560,16,(.1,.12,.15))
