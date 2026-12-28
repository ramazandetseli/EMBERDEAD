import bpy,sys,os,math,mathutils,numpy as np
from PIL import Image
W='/home/claude/gun/weapons/';OUT='/home/claude/out/';T=OUT+'guntex/'
C=('Case','Cartridge')
SETS={'m4':'m4/m4','m1911':'pistol/pistol','m870':'m870/m870','reddot':'optics/reddot','susturucu':'suppressor/suppressor','fisek':'shared/cartridge'}
def textures():
    os.makedirs(T,exist_ok=True)
    for n,p in SETS.items():
        a=np.asarray(Image.open(W+p+'_albedo.png').convert('RGB'),'f4')/255;o=np.asarray(Image.open(W+p+'_orm.png').convert('RGB'),'f4')/255
        if n in('m4','m1911','m870','reddot','susturucu'):
            e=np.clip((o[...,0]-.5)*2,0,1)[...,None];a=a*(.72+.28*e)
            r=np.random.default_rng(5);s=a.shape[0];g=r.normal(size=(s//8,s//8)).astype('f4');g=np.asarray(Image.fromarray(g).resize((s,s),Image.BICUBIC));o[...,1]=np.clip(o[...,1]*(.9+.09*g)-.03,.12,1)
        Image.fromarray((np.clip(a,0,1)*255).astype('u1')).save(T+n+'_A.png');Image.fromarray((np.dstack([o[...,2],o[...,0],o[...,0]*0,1-o[...,1]])*255).astype('u1'),'RGBA').save(T+n+'_M.png')
        if os.path.exists(W+p+'_normal.png'): Image.open(W+p+'_normal.png').convert('RGB').save(T+n+'_N.png')
def mat(n):
    m=bpy.data.materials.get(n)
    if m: return m
    import bl
    return bl.mat(n,T+n)
R=mathutils.Matrix.Rotation(math.pi,4,'Z')
def load(p,main,keep,off=(0,0,0)):
    b4=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=W+p+'.glb');new=[o for o in bpy.data.objects if o not in b4];out={}
    bpy.context.view_layer.update();pos={o:o.matrix_world.copy() for o in new}
    for o in new:
        k=o.name.split('.')[0]
        if o.type!='MESH' or k not in keep: continue
        q=o.data.copy();q.transform(R@mathutils.Matrix.Translation(mathutils.Vector((off[0],off[2],off[1])))@pos[o]);c=any(x in q.materials[0].name for x in C);q.materials.clear();q.materials.append(mat('fisek' if c else main));out[k]=q
    for o in new: bpy.data.objects.remove(o)
    return out
def join(name,ms):
    os_=[]
    for m in ms: o=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(o);os_.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active=os_[0]
    if len(os_)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active;o.name=o.data.name=name;return o
def box(lo,hi,n):
    x0,y0,z0=lo;x1,y1,z1=hi;v=[(x,-z,y) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)];f=[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]
    m=bpy.data.meshes.new('b');m.from_pydata(v,[],f);u=m.uv_layers.new(name='UVMap')
    for i,l in enumerate(u.data): l.uv=(.02+.0006*(i%2),.02+.0006*(i%3))
    m.materials.append(mat(n));m.update();import bmesh;b=bmesh.new();b.from_mesh(m);bmesh.ops.recalc_face_normals(b,faces=b.faces);b.to_mesh(m);b.free();return m
def shell(p,at,rot=0):
    d=load('shared/casings','fisek',(p,));m=d[p];m.transform(mathutils.Matrix.Translation(mathutils.Vector((at[0],-at[2],at[1]))));return m
DOT=.012
def m4():
    d=load('m4/m4','m4',('Body','BoltCarrier','ChargingHandle','DustCover','Magazine','Rounds','Selector','Trigger'));r=load('optics/reddot','reddot',('Body',),(0,DOT,.0868))
    return [join('Body',[d['Body'],d['DustCover'],d['Selector'],d['Trigger'],d['ChargingHandle'],r['Body'],box((-.0105,-.030,.066),(.0105,DOT-.0185,.108),'reddot')]),join('Slide',[d['BoltCarrier']]),join('Mag',[d['Magazine'],d['Rounds']])]
def m1911():
    d=load('pistol/pistol','m1911',('Body','Hammer','MagRelease','Safety','SlideStop','Trigger','Slide','Magazine','Rounds'));s=load('suppressor/suppressor','susturucu',('Body',),(0,-.0143,.176))
    return [join('Body',[d[k] for k in('Body','Hammer','MagRelease','Safety','SlideStop','Trigger')]),join('Slide',[d['Slide']]),join('Mag',[d['Magazine'],d['Rounds']]),join('Can',[s['Body']])]
def m870():
    d=load('m870/m870','m870',('Body','Pump','BoltCarrier','Trigger'));return [join('Body',[d['Body'],d['Trigger']]),join('Pump',[d['Pump']]),join('Slide',[d['BoltCarrier']]),join('Shell',[shell('Shell12',(0,0,0))])]
def kovan(): return [join('kovan',[shell('Case556',(0,0,0))])]
def kovan45(): return [join('kovan45',[shell('Case45',(0,0,0))])]
def kartus(): return [join('kartus',[shell('Shell12',(0,0,0))])]
GUNS=dict(m4=m4,m1911=m1911,m870=m870,kovan=kovan,kovan45=kovan45,kartus=kartus)
class Fake:
    def __init__(s,o): s.o=o
    def data(s): V=np.array([[v.co[0],v.co[2],-v.co[1]] for v in s.o.data.vertices]);return V,None,None,None,[m.name for m in s.o.data.materials]
def one(n):
    skip=('Can','Shell');l=GUNS[n]()
    for o in [o for o in l if o.name.split('.')[0] in skip]: bpy.data.objects.remove(o)
    l=[o for o in l if o is not None and o.name.split('.')[0] not in skip] if 0 else [o for o in bpy.data.objects if o.name.split('.')[0] in('Body','Slide','Mag','Pump','kovan','kartus','kovan45')]
    o=join(n,[q.data for q in l]);[bpy.data.objects.remove(q) for q in l if q.name in bpy.data.objects and q!=o] if 0 else None
    for q in [q for q in bpy.data.objects if q.type=='MESH' and q!=o and q.name.split('.')[0] in('Body','Slide','Mag','Pump')]: bpy.data.objects.remove(q)
    return o,Fake(o)
if __name__=='__main__':
    import bl
    textures()
    for n in GUNS:
        bl.reset();l=GUNS[n]();bl.fbx(OUT+'fbxenv/'+n+'.fbx',l)
        for o in l:
            V=Fake(o).data()[0];print(n,o.name,sum(len(p.vertices)-2 for p in o.data.polygons),V.min(0).round(3),V.max(0).round(3),[m.name for m in o.data.materials])
