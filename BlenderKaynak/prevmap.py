import sys;from prevm import *;import map01 as W;from mathutils import Matrix,Euler
bl.reset();views=json.loads(sys.argv[1]);w,h,spp=map(int,sys.argv[2:5]);night=len(sys.argv)<6
V,F,U,M,ms=W.terrain();o=bl.mesh('terrain',V,F,U,[getmat(m) for m in ms],M);b=W.roads();V,F,U,M,ms=b.data();bl.mesh('roads',V,F,U,[getmat(m) for m in ms],M,smooth=False)
S=bpy.context.scene.collection.objects
def dup(k,p,yaw,s):
    o,_=place(k);q=bpy.data.objects.new(k,o.data);S.link(q);q.location=(p[0],-p[2],p[1]);q.rotation_euler=(0,0,math.radians(yaw));q.scale=(s,s,s)
vx=np.array([v[0][:2] for v in views])
for q in W.P: dup(q['m'],q['p'],q['yaw'],q['s'])
for k,l in W.inst.items():
    for x,y,z,a,s in l:
        if min(np.hypot(vx[:,0]-x,vx[:,1]-z))<75: dup(k,(x,y,z),a,s)
for it in W.ITEMS: dup(dict(ammo='ammobox').get(it['k'],it['k']),it['p'],it['yaw'],1)
for k in list(bpy.data.objects):
    if k.name in MODELS: k.hide_render=True
if night:
    for l in W.world():
        c=[int(l['c'][i:i+2],16)/255 for i in(0,2,4)];p=l['p']
        if min(np.hypot(vx[:,0]-p[0],vx[:,1]-p[2]))>70: continue
        if l['k']=='spot': f=np.array(l['f']);d=np.array([f[0]*.5,-1,f[2]*.5]) if l['src']!='floodlight' else np.array([f[0],-.45,f[2]]);o=bl.light('SPOT',(p[0],-p[2],p[1]-.06),l['i']*75,c,angle=1.9);bl.look(o,(p[0]+d[0],-(p[2]+d[2]),p[1]-.06+d[1]))
        else: bl.light('POINT',(p[0],-p[2],p[1]),l['i']*16,c)
    bl.light('SUN',(0,0,9),.12,(.55,.68,1),rot=(.8,.3,.5))
import pickle
for i,v in enumerate(views):
    (x,z,y),(a,c,e)=v[0],v[1];ch=v[3] if len(v)>3 else []
    cc=bl.cam((x,-z,y),(a,-c,e),v[2])
    t=time.time();s=bpy.context.scene
    if not s.world: s.world=bpy.data.worlds.new('w');s.world.use_nodes=True
    if night:
        nt=s.world.node_tree;vol=nt.nodes.new('ShaderNodeVolumePrincipled');vol.inputs['Density'].default_value=.016;vol.inputs['Color'].default_value=(.75,.85,1,1);nt.links.new(vol.outputs[0],nt.nodes['World Output'].inputs['Volume']);s.cycles.volume_step_rate=4;s.cycles.volume_max_steps=64;s.view_settings.exposure=.9
    bl.render(f'/home/claude/prev/map{i}.png',w,h,spp,(.02,.03,.05) if night else (.4,.47,.55),1);print('T',time.time()-t,flush=True)
