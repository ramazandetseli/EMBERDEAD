import sys;sys.path.insert(0,'/home/claude/avm')
from avm import *
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
O='/home/claude/work/EMBERDEAD/Assets/Art/Models/Environment/';MT={}
def mat(n):
    k=n.replace('#','')
    if k not in MT: MT[k]=bpy.data.materials.new(k)
    return MT[k]
def make(n,p):
    V=[];F=[];U=[];M=[];ms=sorted(p);nv=0
    for i,m in enumerate(ms):
        for v,f,u in p[m]:
            v=np.c_[v[:,0],-v[:,2],v[:,1]];V.append(v)
            for a,b in zip(f.tolist(),u):
                if a[2]==a[3]: a=a[:3];b=b[:3]
                F.append([q+nv for q in a]);U.append(b);M.append(i)
            nv+=len(v)
    me=bpy.data.meshes.new(n);me.from_pydata(np.vstack(V).tolist(),[],F);ul=me.uv_layers.new(name='UVMap');ul.data.foreach_set('uv',np.concatenate(U).astype('f4').ravel())
    for m in ms: me.materials.append(mat(m))
    me.polygons.foreach_set('material_index',np.array(M,'i4'));import bmesh;b=bmesh.new();b.from_mesh(me);bmesh.ops.recalc_face_normals(b,faces=b.faces) if n!='avm_sus' else None;b.to_mesh(me);b.free()
    o=bpy.data.objects.new(n,me);bpy.context.scene.collection.objects.link(o);return o
def out(f,l):
    bpy.ops.object.select_all(action='DESELECT');[o.select_set(True) for o in l];bpy.context.view_layer.objects.active=l[0]
    bpy.ops.export_scene.fbx(filepath=O+f+'.fbx',use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',object_types={'MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',path_mode='STRIP',bake_space_transform=True)
if __name__=='__main__':
    a=[make(k,p) for k,p in P.items() if k!='avm_sus']
    # süs: bölgelere böl (görünmeyen çizilmesin)
    cells={}
    for m,l in P['avm_sus'].items():
        for v,f,u in l:
            c=v.mean(0);k=('t%d'%int((c[2]+93)//17)) if c[2]>-92.5 else 'o' if c[2]>-107 else ('a%d_%d_%d'%(int(c[0]>-12)+int(c[0]>12),int((c[2]+152)//15),int(c[1]>4)));cells.setdefault(k,{}).setdefault(m,[]).append((v,f,u))
    b=[make('avm_sus_'+k,p) for k,p in cells.items()]
    out('avm',a);out('avm_sus',b);tri=lambda l:sum(len(p.vertices)-2 for o in l for p in o.data.polygons)
    print('UCGEN',tri(a),tri(b),len(b),'isik',len(L));print(sorted({m.name for m in MT.values()}))
    json.dump([dict(p=[round(-l['p'][0],2),round(l['p'][1],2),round(l['p'][2],2)],c=l['c'],i=l['i'],r=l['r']) for l in L],open('/home/claude/avm/isik.json','w'))
