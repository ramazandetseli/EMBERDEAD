import sys,os,time;sys.path.insert(0,'/home/claude/bl')
import bpy,math,numpy as np,importlib,kit
from mathutils import Vector,Matrix
from kit import pi
NAME=sys.argv[1];RES=int(os.environ.get('RES',2048));SPP=int(os.environ.get('SPP',6));TEST=os.environ.get('TEST')
# --- düşük detay
_ob,_la,_bx,_cy,_pi,_tu,_lo,_pr=kit.obj,kit.lathe,kit.box,kit.cyl,kit.pipe,kit.tube,kit.loft,kit.prof
def obj(me,m,loc=(0,0,0),rot=(0,0,0),bevel=0,seg=3,sub=0,smooth=True,name='p'):
    o=_ob(me,m,loc,rot,bevel if bevel>=.0012 else 0,1,sub,smooth,name)
    return o
def lathe(pr,m,c=(0,0,0),axis='x',n=48,bevel=0,rot=None): return _la(pr,m,c,axis,n if n<=8 else max(8,int(n*.42)),bevel if n<=8 else 0,rot)
def box(c,s,m,rot=(0,0,0),bevel=.0015,seg=3,taper=1): return _bx(c,s,m,rot,bevel if max(s)>.018 else 0,1,taper)
def cyl(a,b,r,m,n=40,bevel=.001,r2=None): return _cy(a,b,r,m,n if n<=8 else max(6,int(n*.42)),0,r2)
def pipe(a,b,r,t,m,n=40,bevel=.0006): return _pi(a,b,r,t,m,max(12,int(n*.45)),0)
def tube(pts,r,m,n=14,res=10,cyc=False): return _tu(pts,r,m,max(5,int(n*.55)),max(2,int(res*.5)) if len(pts)<60 else 1,cyc)
def loft(sec,m,n=32,res=8,sub=0): return _lo(sec,m,max(12,int(n*.55)),max(2,int(res*.45)),0)
def prof(pts,w,m,y=0,bevel=.002,seg=3,holes=(),smoothcurve=False,rot=(0,0,0),loc=(0,0,0)): return _pr(pts,w,m,y,bevel if bevel>=.0015 else 0,1 if bevel<.006 else 2,holes,smoothcurve,rot,loc)
for k,f in dict(obj=obj,lathe=lathe,box=box,cyl=cyl,pipe=pipe,tube=tube,loft=loft,prof=prof).items(): setattr(kit,k,f)
SRC=dict(arbalet='crossbow',alev='flame',civi='nail',matkap='drill',tufek='rifle')[NAME]
SHIFT=dict(arbalet=(.18,0,-.045),alev=(.125,0,-.03),civi=(.03,0,-.03),matkap=(.16,0,-.03),tufek=(.1,0,-.04))[NAME]
kit.reset();kit.root();src=open(SRC+'.py').read()
src=src.replace('n=260','n=84')
if NAME=='civi':
    import re;src,k=re.subn(r"org=mat\('org'[^)]*\)","org=mat('org','6d2e14',0,.72,'5e4a3c',1,.75,.55,55,.35,.22,coat=0,grime=.85,dirt=.8)",src);assert k==1
g={'__name__':SRC};exec(compile(src,SRC,'exec'),g)
g['build']()
S=bpy.context.scene;bpy.context.view_layer.update()
mats=lambda o:[m.name for m in o.data.materials if m]
def bounds(o):
    c=[o.matrix_world@Vector(b) for b in o.bound_box];return Vector(map(min,*c)),Vector(map(max,*c))
obs=[o for o in S.objects if o.type=='MESH' and not o.hide_render]
if NAME=='alev':
    for o in obs:
        for m in list(o.modifiers):
            if m.type=='BEVEL' and any(q.type=='SOLIDIFY' for q in o.modifiers): o.modifiers.remove(m)
# modifikatörleri uygula
dg=bpy.context.evaluated_depsgraph_get();new=[]
for o in obs:
    me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg);new.append((o,me))
for o,me in new:
    o.modifiers.clear();mt=[m for m in o.data.materials];o.data=me
    if not me.materials:
        for m in mt: me.materials.append(m)
for o in list(S.objects):
    if o.type=='MESH' and o not in obs: bpy.data.objects.remove(o)
import bmesh
for o in obs:
    b=bmesh.new();b.from_mesh(o.data)
    if o.matrix_world.determinant()<0: bmesh.ops.reverse_faces(b,faces=b.faces)
    b.to_mesh(b and o.data);b.free()
bpy.context.view_layer.update()
def part(o):
    lo,hi=bounds(o);m=mats(o);c=(lo+hi)/2
    if NAME=='arbalet':
        if o.parent and o.parent.name.startswith('ok') and abs(o.parent.location.y)<.001: return 'Bolt'
        if 'cord' in m and hi.z>.02: return 'String'
        if 'serv' in m: return 'String'
        return 'Body'
    if NAME=='alev': return 'Mag' if (lo.y<-.03 and hi.z<-.07 and lo.x>-.13 and hi.x<.21 and any(q in m for q in('red','sari','brass'))) else 'Body'
    if NAME=='civi':
        if c.z<-.03 and c.x>.05 and 'red' not in m and lo.x>.0: return 'Mag'
        return 'Body'
    if NAME=='matkap': return 'Bit' if lo.x>.21 else 'Body'
    if NAME=='tufek':
        if 'steel' in m and hi.x<.04 and lo.z>-.06 and lo.x<-.1 and c.z<.03: return 'Slide'
        return 'Body'
    return 'Body'
P={o:part(o) for o in obs}
if NAME=='arbalet':          # gevşek kiriş
    kit.ROOT[0]=None
    for s in(-1,1): pass
    sl=tube([(.16,-.275,-.003),(.158,0,.016),(.16,.275,-.003)],.0017,bpy.data.materials['cord'],8,6);obs.append(sl);P[sl]='Slack'
    sv=tube([(.158,-.05,.0155),(.158,0,.016),(.158,.05,.0155)],.0024,bpy.data.materials['serv'],8,4);obs.append(sv);P[sv]='Slack'
if NAME=='matkap':
    T=Matrix.Rotation(pi/2,4,'X')
    for o in obs:
        lo,hi=bounds(o);c=(lo+hi)/2
        if .035<c.x<.085 and (lo.y<-.06 or max(hi.y-lo.y,hi.z-lo.z)>.13): o.matrix_world=T@o.matrix_world
bpy.context.view_layer.update()
cnt={}
for o in obs: cnt[P[o]]=cnt.get(P[o],0)+sum(len(f.vertices)-2 for f in o.data.polygons)
print('PARCA',NAME,cnt,sum(cnt.values()))
for k in sorted(set(P.values())):
    B=[bounds(o) for o in obs if P[o]==k];lo=[min(b[0][i] for b in B)+SHIFT[i] for i in range(3)];hi=[max(b[1][i] for b in B)+SHIFT[i] for i in range(3)]
    print('SINIR',k,'sağ',round(-hi[1],3),round(-lo[1],3),'yuk',round(lo[2],3),round(hi[2],3),'ileri',round(lo[0],3),round(hi[0],3))
if TEST=='1': sys.exit()
# --- UV
for o in obs:
    if not o.data.materials: o.data.materials.append(kit.mat('blk0','202224',.6,.45,'7f8285',.4))
    for u in list(o.data.uv_layers): o.data.uv_layers.remove(u)
    o.data.uv_layers.new(name='UVMap')
KEYS=sorted(set(P.values()))
for o in obs:                 # özgün doku koordinatı ve parça no sakla, sonra tek nesnede birleştir
    o.data=o.data.copy() if o.data.users>1 else o.data;me=o.data;n=len(me.vertices)
    c=np.empty(n*3,np.float32);me.vertices.foreach_get('co',c);q=me.attributes.new('oc','FLOAT_VECTOR','POINT');q.data.foreach_set('vector',c)
    q=me.attributes.new('parca','INT','POINT');q.data.foreach_set('value',np.full(n,KEYS.index(P[o]),np.int32))
    w=o.matrix_world.copy();o.parent=None;me.transform(w);o.matrix_world=Matrix()
bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True)
bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.join();one=bpy.context.view_layer.objects.active;obs=[one]
bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True)
bpy.context.view_layer.objects.active=obs[0]
for o in obs:
    pass
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.0012,area_weight=.3,correct_aspect=True,scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
A=0
for o in obs:
    u=o.data.uv_layers[0].data
    for f in o.data.polygons:
        q=[u[i].uv for i in f.loop_indices]
        for i in range(1,len(q)-1): a,b=q[i]-q[0],q[i+1]-q[0];A+=abs(a.x*b.y-a.y*b.x)/2
print('UV doluluk',round(A,3))
# --- pişirme
S.render.engine='CYCLES';S.cycles.samples=SPP;S.cycles.use_denoising=False;S.render.bake.margin=5;S.render.bake.use_clear=False;S.cycles.max_bounces=0
allm={m for o in obs for m in o.data.materials if m};info={}
for m in allm:
    if not m.use_nodes: m.use_nodes=True
    t=m.node_tree
    for tc in [n for n in t.nodes if n.type=='TEX_COORD']:
        at=t.nodes.new('ShaderNodeAttribute');at.attribute_name='oc'
        for l in list(tc.outputs['Object'].links): t.links.new(at.outputs['Vector'],l.to_socket)
    p=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED');out=next(n for n in t.nodes if n.type=='OUTPUT_MATERIAL');e=t.nodes.new('ShaderNodeEmission');tx=t.nodes.new('ShaderNodeTexImage');bv=t.nodes.new('ShaderNodeBevel');bv.inputs['Radius'].default_value=.0009;bv.samples=6
    nl=p.inputs['Normal'].links
    if nl:
        bp=nl[0].from_node
        if bp.type=='BUMP': t.links.new(bv.outputs[0],bp.inputs['Normal'])
    else: t.links.new(bv.outputs[0],p.inputs['Normal'])
    info[m]=(t,p,out,e,tx)
def bake(kind,sock=None,cs='sRGB'):
    im=bpy.data.images.new(kind+(sock or ''),RES,RES,float_buffer=True,is_data=True);im.generated_color=(0,0,0,1)
    for m,(t,p,out,e,tx) in info.items():
        tx.image=im;t.nodes.active=tx
        for n in t.nodes: n.select=n==tx
        if sock:
            i=p.inputs[sock]
            for l in list(e.inputs[0].links): t.links.remove(l)
            if i.links: t.links.new(i.links[0].from_socket,e.inputs[0])
            else:
                v=i.default_value;e.inputs[0].default_value=tuple(v) if hasattr(v,'__len__') else (v,v,v,1)
            t.links.new(e.outputs[0],out.inputs[0])
        else: t.links.new(p.outputs[0],out.inputs[0])
    t0=time.time();bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    bpy.ops.object.bake(type='EMIT' if sock else kind,use_clear=False,margin=5)
    a=np.empty(RES*RES*4,np.float32);im.pixels.foreach_get(a);print('  pişti',kind,sock,round(time.time()-t0),'s',flush=True);return a.reshape(RES,RES,4)[::-1,:,:3]
from PIL import Image
srgb=lambda x:np.where(x<=.0031308,x*12.92,1.055*np.clip(x,0,None)**(1/2.4)-.055)
T='/home/claude/work/EMBERDEAD/Assets/Art/Textures/Env/'+NAME
col=bake('EMIT','Base Color');rg=bake('EMIT','Roughness')[...,0];me=bake('EMIT','Metallic')[...,0]
S.cycles.samples=max(SPP,8);ao=bake('AO')[...,0]
S.cycles.samples=SPP;no=bake('NORMAL')
u8=lambda x:(np.clip(x,0,1)*255+.5).astype('u1')
Image.fromarray(u8(srgb(col))).save(T+'_A.jpg',quality=93,subsampling=0)
Image.fromarray(u8(no)).save(T+'_N.png',optimize=True)
Image.fromarray(np.dstack([u8(me),u8(.35+.65*ao),u8(ao*0),u8(1-rg)]),'RGBA').save(T+'_M.png',optimize=True)
# --- birleştir, dışa aktar
mm=bpy.data.materials.new(NAME)
Z=Matrix.Rotation(-pi/2,4,'Z')@Matrix.Translation(Vector(SHIFT));res=[]
one.data.transform(Z)
one.data.materials.clear();one.data.materials.append(mm)
one.data.polygons.foreach_set('material_index',np.zeros(len(one.data.polygons),np.int32))
pv=np.empty(len(one.data.vertices),np.int32);one.data.attributes['parca'].data.foreach_get('value',pv)
for i,k in enumerate(KEYS):
    d=one.copy();d.data=one.data.copy();S.collection.objects.link(d);b=bmesh.new();b.from_mesh(d.data);b.verts.ensure_lookup_table()
    bmesh.ops.delete(b,geom=[v for v in b.verts if pv[v.index]!=i],context='VERTS');b.to_mesh(d.data);b.free()
    for q in('oc','parca'): d.data.attributes.remove(d.data.attributes[q])
    d.name=d.data.name=k;res.append(d)
bpy.data.objects.remove(one)
if NAME=='matkap':           # uç kendi ekseninde dönsün
    b=next(o for o in res if o.name=='Bit');c=Z@Vector((0,0,0));b.data.transform(Matrix.Translation(-c));b.location=c
sys.path.insert(0,'/home/claude/work/EMBERDEAD/BlenderKaynak')
M='/home/claude/work/EMBERDEAD/Assets/Art/Models/Environment/'
def out(path,l):
    bpy.ops.object.select_all(action='DESELECT')
    for o in l: o.select_set(True)
    bpy.context.view_layer.objects.active=l[0]
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',object_types={'MESH'},use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',use_tspace=False,path_mode='STRIP',bake_space_transform=True)
out(M+NAME+'.fbx',res)
if NAME=='arbalet':          # tek ok: ucu ileri, dip orijinde
    b=next(o for o in res if o.name=='Bolt').copy();b.data=b.data.copy();S.collection.objects.link(b);b.name='ok';lo=min(v.co.y for v in b.data.vertices);hi=max(v.co.y for v in b.data.vertices);cz=(.0275+SHIFT[2]);b.data.transform(Matrix.Translation((0,-hi,-cz)));out(M+'ok.fbx',[b])
print('BITTI',NAME,flush=True)
