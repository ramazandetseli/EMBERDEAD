import pickle,bl,bpy,numpy as np
from cast import CAST
O='/home/claude/out/'
def run(c,nm,lods,path):
    bl.reset();o,a=bl.character(c,O+'tex/');obs=[]
    n0=sum(len(p.vertices)-2 for p in o.data.polygons)
    for i,t in enumerate(lods):
        q=o.copy();q.data=o.data.copy();q.name=f'{nm}_LOD{i}' if len(lods)>1 else nm;q.data.name=q.name;bpy.context.scene.collection.objects.link(q)
        if t<n0:
            d=q.modifiers.new('d','DECIMATE');d.ratio=t/n0;bpy.context.view_layer.objects.active=q;bpy.ops.object.modifier_move_to_index(modifier='d',index=0);bpy.ops.object.modifier_apply(modifier='d')
        obs.append(q)
    bpy.data.objects.remove(o);a.name=nm+'_rig'
    bl.fbx(path,obs+[a],True);print(nm,n0,[sum(len(p.vertices)-2 for p in q.data.polygons) for q in obs],flush=True);return obs,a
import sys
for c in [c for c in CAST if len(sys.argv)<2 or c['name'] in sys.argv[1:]]:
    n=c['name'];d=pickle.load(open(O+n+'.pkl','rb'));inf=c.get('inf')
    run(d,n,[14000,5000,1800] if inf else [24000,8000],O+'fbx/'+n+'.fbx')
    bpy.ops.file.make_paths_relative() if 0 else None
    bpy.ops.wm.save_as_mainfile(filepath=O+'blend/'+n+'.blend',compress=True)
    if not inf:
        ia=[i for i,b in enumerate(d['bones']) if b[:-2] in('lowerarm','hand','upperarm')];w=d['W'][:,ia].sum(1);k=(w[d['F']].mean(1)>.6)&(d['V'][d['F']].mean(1)[:,1]>.5)
        e=dict(d);e['F']=d['F'][k];e['UV']=d['UV'][k];e['mat']=d['mat'][k];u=np.unique(e['F']);rm=np.full(len(d['V']),0);rm[u]=np.arange(len(u));e['V']=d['V'][u];e['W']=d['W'][u];e['F']=rm[e['F']]
        run(e,n+'_fp',[1e9],O+'fbx/'+n+'_fp.fbx')
