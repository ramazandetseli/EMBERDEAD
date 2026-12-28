import bpy,numpy as np,math,mathutils
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def img(p,nc=False):
    i=bpy.data.images.load(p,check_existing=True)
    if nc: i.colorspace_settings.name='Non-Color'
    return i
def mat(name,base,emi=False,alpha=False,mask=True,nstr=1,scale=None):
    m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;b=nt.nodes['Principled BSDF'];L=nt.links.new
    def tx(p,nc):
        t=nt.nodes.new('ShaderNodeTexImage');t.image=img(p,nc);return t
    import os
    ap=base+'_A.jpg' if os.path.exists(base+'_A.jpg') else base+'_A.png';a=tx(ap,False);L(a.outputs[0],b.inputs['Base Color'])
    if alpha: L(a.outputs[1],b.inputs['Alpha'])
    if os.path.exists(base+'_N.png'):
        n=tx(base+'_N.png',True);nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs[0].default_value=nstr;L(n.outputs[0],nm.inputs[1]);L(nm.outputs[0],b.inputs['Normal'])
    if os.path.exists(base+'_M.png'):
        k=tx(base+'_M.png',True);s=nt.nodes.new('ShaderNodeSeparateColor');L(k.outputs[0],s.inputs[0]);L(s.outputs[0],b.inputs['Metallic']);iv=nt.nodes.new('ShaderNodeMath');iv.operation='SUBTRACT';iv.inputs[0].default_value=1;L(k.outputs[1],iv.inputs[1]);L(iv.outputs[0],b.inputs['Roughness'])
    else: b.inputs['Roughness'].default_value=.55
    if os.path.exists(base+'_E.jpg'):
        e=tx(base+'_E.jpg',False);L(e.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=4
    return m
def tov(p): p=np.asarray(p,'f8');return np.stack([p[...,0],-p[...,2],p[...,1]],-1)
def mesh(name,V,F,UV,mats,mi,smooth=True,yup=True):
    V=tov(V) if yup else np.asarray(V);faces=[];lu=[];mm=[]
    for f,u,m in zip(F.tolist(),UV,mi):
        if len(f)==4 and (f[3]==f[0] or f[3]==f[2]): f=f[:3];u=u[:3]
        if len(set(f))<3: continue
        faces.append(f);lu.append(u);mm.append(m)
    me=bpy.data.meshes.new(name);me.from_pydata(V.tolist(),[],faces);ul=me.uv_layers.new(name='UVMap');ul.data.foreach_set('uv',np.concatenate(lu).astype('f4').ravel())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index',np.array(mm,'i4'));me.polygons.foreach_set('use_smooth',np.full(len(faces),smooth));me.validate(verbose=False);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob);return ob
def character(c,tex):
    import os
    ms=[mat(c['name'],tex+c['name'])]
    if os.path.exists(tex+c['name']+'_hair_A.png'): ms.append(mat(c['name']+'_hair',tex+c['name']+'_hair',alpha=True))
    ob=mesh(c['name'],c['V'],c['F'],c['UV'],ms,c['mat'])
    ar=bpy.data.armatures.new(c['name']+'_rig');ao=bpy.data.objects.new(c['name']+'_rig',ar);bpy.context.scene.collection.objects.link(ao);bpy.context.view_layer.objects.active=ao;bpy.ops.object.mode_set(mode='EDIT')
    for b in c['bones']:
        e=ar.edit_bones.new(b);e.head=tov(c['j'][b][0]);e.tail=tov(c['j'][b][1])
        if (e.tail-e.head).length<.01: e.tail=e.head+mathutils.Vector((0,0,.05))
    for b in c['bones']:
        if c['parent'][b]: ar.edit_bones[b].parent=ar.edit_bones[c['parent'][b]]
    bpy.ops.object.mode_set(mode='OBJECT')
    W=c['W'].copy()
    k=np.sort(W,1)[:,-4][:,None];W[W<k]=0;W/=W.sum(1,keepdims=True)
    for i,b in enumerate(c['bones']):
        g=ob.vertex_groups.new(name=b);nz=np.where(W[:,i]>.004)[0]
        q=np.round(W[nz,i],3)
        for val in np.unique(q): g.add(nz[q==val].tolist(),float(val),'REPLACE')
    ob.parent=ao;md=ob.modifiers.new('rig','ARMATURE');md.object=ao;return ob,ao
def fbx(path,objs,arm=False):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',object_types={'MESH','ARMATURE'},use_mesh_modifiers=not arm,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',use_tspace=False,path_mode='STRIP',bake_space_transform=not arm)
def light(kind,loc,energy,color=(1,1,1),size=1,rot=(0,0,0),angle=None):
    l=bpy.data.lights.new('l',kind);l.energy=energy;l.color=color
    if kind=='AREA': l.size=size
    if kind=='SPOT': l.spot_size=angle or 1;l.shadow_soft_size=.05
    if kind=='SUN': l.angle=.05
    o=bpy.data.objects.new('l',l);o.location=loc;o.rotation_euler=rot;bpy.context.scene.collection.objects.link(o);return o
def look(o,t):
    o.rotation_euler=(mathutils.Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def cam(loc,t,fov=40):
    c=bpy.data.cameras.new('c');c.angle=math.radians(fov);o=bpy.data.objects.new('c',c);o.location=loc;bpy.context.scene.collection.objects.link(o);look(o,t);bpy.context.scene.camera=o;return o
def render(path,w,h,spp=32,bg=(.02,.025,.035),bgs=1):
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=spp;s.cycles.use_denoising=True;s.cycles.max_bounces=4;s.cycles.use_adaptive_sampling=True;s.render.resolution_x=w;s.render.resolution_y=h;s.render.resolution_percentage=100;s.render.filepath=path;s.render.image_settings.file_format='PNG'
    if not s.world: s.world=bpy.data.worlds.new('w');s.world.use_nodes=True
    b=s.world.node_tree.nodes.get('Background')
    if b: b.inputs[0].default_value=(*bg,1);b.inputs[1].default_value=bgs
    bpy.ops.render.render(write_still=True)
