from prevm import *;import map01 as W,re
O='/home/claude/out/';FO=O+'fbxenv/';import os;os.makedirs(FO,exist_ok=True)
bl.reset();mats=set()
def ex(name,o,ms):
    for m in ms: mats.add(m)
    o.location=(0,0,0);bl.fbx(FO+name+'.fbx',[o])
nt={}
for k in MODELS:
    o,b=place(k);ex(k,o,b.data()[4]);nt[k]=sum(len(p.vertices)-2 for p in o.data.polygons)
print(nt)
V,F,U,M,ms=W.terrain();c=V[F].mean(1);cx=((c[:,0]+160)//64).astype(int);cz=((c[:,2]+90)//68).astype(int)
ter=[]
for i in range(cx.max()+1):
    for j in range(cz.max()+1):
        s=(cx==i)&(cz==j)
        if not s.any(): continue
        u=np.unique(F[s]);rm=np.zeros(len(V),int);rm[u]=np.arange(len(u));n=f'terrain_{i}_{j}';o=bl.mesh(n,V[u],rm[F[s]],U[s],[getmat(m) for m in ms],M[s]);ex(n,o,ms);ter.append(n)
b=W.roads();V,F,U,M,ms=b.data();o=bl.mesh('roads',V,F,U,[getmat(m) for m in ms],M,smooth=False);ex('roads',o,ms);ter.append('roads')
xyz=lambda q:dict(x=q[0],y=q[1],z=q[2])
fx=lambda p:[round(-p[0],3),round(p[1],3),round(p[2],3)]
def lt(l):
    return dict(p=fx(l['p']),f=[round(-l['f'][0],3),l['f'][1],round(l['f'][2],3)],c=l['c'],i=l['i'],r=l['r'],k=l['k'],src=l['src'])
d=dict(name='Harlow Creek',state='West Virginia',statics=ter,props=[dict(m=q['m'],p=fx(q['p']),yaw=round(-q['yaw'],2),s=q['s']) for q in W.P],lights=[lt(l) for l in W.world()],
 items=[dict(k=i['k'],p=fx(i['p']),yaw=-i['yaw']) for i in W.ITEMS],start=[xyz(fx((x,.1,z))) for x,z in W.START],path=[xyz(fx((x,float(W.lift(W.seg(np.array([x,z]))[1])),z))) for x,z in W.PATH],
 yard=fx((W.YARD[0],5,W.YARD[1])),instances=[dict(m=k,d=[round(v,2) for q in l for v in(-q[0],q[1],q[2],-q[3],q[4])]) for k,l in W.inst.items()])
json.dump(d,open(O+'map01.json','w'),separators=(',',':'));json.dump(sorted(mats),open(O+'mats.json','w'));print(len(mats),sorted(mats),len(d['lights']),{k:len(v) for k,v in W.inst.items()})
for o in bpy.data.objects: o.hide_render=False
i=0
for k in MODELS: q=bpy.data.objects[k];q.location=((i%10)*18,(i//10)*22,0);i+=1
bpy.ops.wm.save_as_mainfile(filepath=O+'blend/environment.blend',compress=True)
