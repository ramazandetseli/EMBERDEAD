import bpy,bmesh,math,numpy as np
from mathutils import Vector,Matrix,Euler
pi=math.pi
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def lin(h):
    c=[int(h[i:i+2],16)/255 for i in(0,2,4)];return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)+(1,)
class N:
    def __init__(s,m): s.t=m.node_tree;s.t.nodes.clear()
    def __call__(s,k,inp=None,**kw):
        n=s.t.nodes.new('ShaderNode'+k)
        for a,b in kw.items(): setattr(n,a,b)
        for a,b in (inp or {}).items():
            i=n.inputs[a]
            if hasattr(b,'is_output'): s.t.links.new(b,i)
            else: i.default_value=b
        return n
def mat(name,base,metal=0,rough=.5,wear=None,wearamt=.5,wmetal=1,wrough=.3,noise=60,var=.25,bump=.12,dirt=.55,dirtcol='14110e',coat=0,edge=.0012,grain=None,stripes=None,scratch=.25,grime=.55):
    m=bpy.data.materials.get(name)
    if m: return m
    m=bpy.data.materials.new(name);m.use_nodes=True;n=N(m);out=n('OutputMaterial');p=n('BsdfPrincipled');n.t.links.new(p.outputs[0],out.inputs[0])
    tc=n('TexCoord').outputs['Object']
    def noi(sc,d=4,r=.6,v=tc): return n('TexNoise',{'Vector':v,'Scale':sc,'Detail':d,'Roughness':r}).outputs[0]
    def mth(op,a,b=0,c=0,cl=False):
        q=n('Math',operation=op,use_clamp=cl)
        for i,v in enumerate((a,b,c)):
            if i<len(q.inputs):
                if hasattr(v,'is_output'): n.t.links.new(v,q.inputs[i])
                else: q.inputs[i].default_value=v
        return q.outputs[0]
    def mix(f,a,b):
        q=n('Mix',data_type='RGBA')
        for i,v in((0,f),(6,a),(7,b)):
            if hasattr(v,'is_output'): n.t.links.new(v,q.inputs[i])
            else: q.inputs[i].default_value=v
        return q.outputs[2]
    def ramp(v,a,b): return mth('SMOOTHSTEP',v) if 0 else n('MapRange',{'Value':v,'From Min':a,'From Max':b},interpolation_type='SMOOTHSTEP').outputs[0]
    B=lin(base);big=noi(noise*.12,5);fine=noi(noise*4,3)
    col=mix(ramp(big,.3,.7),tuple(x*(1-var) for x in B[:3])+(1,),tuple(min(1,x*(1+var)) for x in B[:3])+(1,))
    if stripes:
        w=n('Separate'+'XYZ',{'Vector':tc});k=mth('FRACT',mth('MULTIPLY',mth('ADD',w.outputs[0],w.outputs[2]),stripes[1]));col=mix(mth('GREATER_THAN',k,.5),col,lin(stripes[0]))
    if grain:
        mp=n('Mapping',{'Vector':tc,'Scale':(1.6,22,22)});g=noi(9,8,.65,mp.outputs[0]);g2=noi(60,4,.6,mp.outputs[0])
        col=mix(ramp(g,.36,.66),lin(grain),B);col=mix(mth('MULTIPLY',ramp(g2,.52,.75),.45),col,tuple(x*.35 for x in lin(grain)[:3])+(1,))
    r=mth('ADD',rough,mth('MULTIPLY',mth('SUBTRACT',fine,.5),.22));met=metal
    if scratch:
        a=n('Mapping',{'Vector':tc,'Scale':(6,130,130),'Rotation':(.3,.5,.4)});b=n('Mapping',{'Vector':tc,'Scale':(120,9,120),'Rotation':(.8,.2,1.1)})
        sc=mth('MAXIMUM',ramp(noi(3,2,.5,a.outputs[0]),.68,.74),ramp(noi(3,2,.5,b.outputs[0]),.7,.76));sc=mth('MULTIPLY',sc,mth('MULTIPLY',scratch,ramp(noi(noise*.3),.42,.62)))
    else: sc=0
    if wear:
        bv=n('Bevel',{'Radius':edge},samples=6);geo=n('NewGeometry');dt=n('VectorMath',operation='DOT_PRODUCT');n.t.links.new(bv.outputs[0],dt.inputs[0]);n.t.links.new(geo.outputs['Normal'],dt.inputs[1])
        e=mth('MULTIPLY',mth('SUBTRACT',1,dt.outputs['Value']),14);e=mth('MULTIPLY',e,mth('ADD',.35,mth('MULTIPLY',ramp(noi(noise*.9,5),.35,.62),1.5)))
        chips=mth('MULTIPLY',ramp(noi(noise*.45,8,.7),.66-.12*wearamt,.70-.1*wearamt),wearamt)
        w=mth('MAXIMUM',mth('MULTIPLY',e,wearamt*1.6),chips,cl=True);w=mth('MAXIMUM',w,sc,cl=True)
        col=mix(w,col,lin(wear));r=mth('ADD',mth('MULTIPLY',r,mth('SUBTRACT',1,w)),mth('MULTIPLY',wrough,w))
        met=mth('ADD',mth('MULTIPLY',metal,mth('SUBTRACT',1,w)),mth('MULTIPLY',wmetal,w))
    elif scratch: r=mth('ADD',r,mth('MULTIPLY',sc,.25))
    if grime:
        gg=mth('MULTIPLY',ramp(noi(7,9,.72),.44,.72),grime);gs=mth('MULTIPLY',ramp(noi(38,7,.75),.5,.7),grime*.55);gg=mth('MAXIMUM',gg,gs,cl=True)
        col=mix(gg,col,mix(noi(30,5),lin('1a130d'),lin('4a3018')));r=mth('ADD',r,mth('MULTIPLY',gg,.4));met=mth('MULTIPLY',met,mth('SUBTRACT',1,mth('MULTIPLY',gg,.7)))
    if dirt:
        ao=n('AmbientOcclusion',{'Distance':.02},samples=5);d=mth('SUBTRACT',1,ao.outputs['AO']);d=mth('MULTIPLY',ramp(mth('ADD',d,mth('MULTIPLY',mth('SUBTRACT',noi(noise*.35,6),.5),.7)),.22,.75),dirt,cl=True)
        col=mix(d,col,lin(dirtcol));r=mth('ADD',r,mth('MULTIPLY',d,.35));met=mth('MULTIPLY',met,mth('SUBTRACT',1,mth('MULTIPLY',d,.8)))
    L=n.t.links.new;L(col,p.inputs['Base Color'])
    for v,k in((r,'Roughness'),(met,'Metallic')):
        if hasattr(v,'is_output'): L(v,p.inputs[k])
        else: p.inputs[k].default_value=v
    p.inputs['Coat Weight'].default_value=coat;p.inputs['Coat Roughness'].default_value=.18
    if bump:
        h=mth('ADD',mth('MULTIPLY',fine,.5),mth('MULTIPLY',noi(noise,6),1));bp=n('Bump',{'Strength':bump,'Distance':.0006,'Height':h});L(bp.outputs[0],p.inputs['Normal'])
    return m
def emit(name,c,s):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=N(m);e=n('Emission',{'Color':lin(c),'Strength':s});n.t.links.new(e.outputs[0],n('OutputMaterial').inputs[0]);return m
def glass(name,c='88a0b0',rough=.05):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=N(m);p=n('BsdfPrincipled',{'Base Color':lin(c),'Roughness':rough,'Transmission Weight':.0,'Metallic':.0,'Coat Weight':1});n.t.links.new(p.outputs[0],n('OutputMaterial').inputs[0]);return m
ROOT=[None]
def obj(me,m,loc=(0,0,0),rot=(0,0,0),bevel=0,seg=3,sub=0,smooth=True,name='p'):
    o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o);o.location=loc;o.rotation_euler=rot
    if m: me.materials.append(m)
    if smooth:
        for f in me.polygons: f.use_smooth=True
    if sub: s=o.modifiers.new('s','SUBSURF');s.levels=s.render_levels=sub
    if bevel: b=o.modifiers.new('b','BEVEL');b.width=bevel;b.segments=seg;b.limit_method='ANGLE';b.angle_limit=math.radians(32);b.harden_normals=True;b.use_clamp_overlap=True
    elif smooth and not sub: me.set_sharp_from_angle(angle=math.radians(38))
    if ROOT[0]: o.parent=ROOT[0]
    return o
def mesh(v,f): me=bpy.data.meshes.new('m');me.from_pydata([tuple(map(float,q)) for q in v],[],[tuple(q) for q in f]);me.validate();me.update();return me
def fixn(me):
    b=bmesh.new();b.from_mesh(me);bmesh.ops.recalc_face_normals(b,faces=b.faces);b.to_mesh(me);b.free();return me
def box(c,s,m,rot=(0,0,0),bevel=.0015,seg=3,taper=1):
    x,y,z=[q/2 for q in s];v=[(sx*x*(taper if sz>0 else 1),sy*y*(taper if sz>0 else 1),sz*z) for sz in(-1,1) for sy in(-1,1) for sx in(-1,1)]
    return obj(mesh(v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]),m,c,rot,min(bevel,min(s)*.45),seg)
def lathe(pr,m,c=(0,0,0),axis='x',n=48,bevel=0,rot=None):
    v=[];f=[];k=len(pr)
    for i in range(n):
        a=2*pi*i/n
        for r,h in pr:
            r=max(r,1e-5);p=(h,r*math.cos(a),r*math.sin(a));v.append(p if axis=='x' else (p[1],p[2],h) if axis=='z' else (p[2],h,p[1]))
    for i in range(n):
        for j in range(k-1): f.append((i*k+j,((i+1)%n)*k+j,((i+1)%n)*k+j+1,i*k+j+1))
    me=fixn(mesh(v,f));b=bmesh.new();b.from_mesh(me);bmesh.ops.remove_doubles(b,verts=b.verts,dist=2e-5);bmesh.ops.recalc_face_normals(b,faces=b.faces);b.to_mesh(me);b.free()
    return obj(me,m,c,rot or (0,0,0),bevel)
def cyl(a,b,r,m,n=40,bevel=.001,r2=None):
    a=Vector(a);b=Vector(b);d=b-a;L=d.length;o=lathe([(0,0),(r,0),(r if r2 is None else r2,L),(0,L)],m,n=n,bevel=bevel);o.location=a;o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector((1,0,0)).rotation_difference(d);return o
def pipe(a,b,r,t,m,n=40,bevel=.0006):
    a=Vector(a);b=Vector(b);d=b-a;L=d.length;o=lathe([(r-t,0),(r,0),(r,L),(r-t,L),(r-t,0)],m,n=n,bevel=bevel);o.location=a;o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector((1,0,0)).rotation_difference(d);return o
def tube(pts,r,m,n=14,res=10,cyc=False):
    P=[Vector(p) for p in pts];Q=[]
    if len(P)>2:
        for i in range(len(P)-(0 if cyc else 1)):
            p0,p1,p2,p3=[P[(i+j)%len(P)] if cyc else P[max(0,min(len(P)-1,i+j))] for j in(-1,0,1,2)]
            for k in range(res):
                t=k/res;Q.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
        if not cyc: Q.append(P[-1])
    else: Q=P
    v=[];f=[];u=None;M=len(Q)
    for i,q in enumerate(Q):
        d=(Q[(i+1)%M]-Q[i-1] if cyc else Q[min(M-1,i+1)]-Q[max(0,i-1)]).normalized()
        u=(Vector((0,0,1)) if abs(d.z)<.9 else Vector((0,1,0))) if u is None else u
        u=(u-d*u.dot(d)).normalized();w=d.cross(u);rr=r(i/(M-1)) if callable(r) else r
        for k in range(n): a=2*pi*k/n;v.append(q+(u*math.cos(a)+w*math.sin(a))*rr)
    for i in range(M if cyc else M-1):
        for k in range(n): f.append((i*n+k,i*n+(k+1)%n,((i+1)%M)*n+(k+1)%n,((i+1)%M)*n+k))
    if not cyc: f+=[tuple(range(n))[::-1],tuple(range((M-1)*n,M*n))]
    return obj(fixn(mesh(v,f)),m)
def prof(pts,w,m,y=0,bevel=.002,seg=3,holes=(),smoothcurve=False,rot=(0,0,0),loc=(0,0,0)):
    def ch(p,k=6):
        P=[Vector((a,b)) for a,b in p];Q=[]
        for i in range(len(P)):
            p0,p1,p2,p3=[P[(i+j)%len(P)] for j in(-1,0,1,2)]
            for q in range(k): t=q/k;Q.append(.5*((2*p1)+(p2-p0)*t+(2*p0-5*p1+4*p2-p3)*t*t+(3*p1-p0-3*p2+p3)*t**3))
        return Q
    P=ch(pts) if smoothcurve else [Vector(p) for p in pts];n=len(P);v=[(p.x,-w/2,p.y) for p in P]+[(p.x,w/2,p.y) for p in P];f=[tuple(range(n)),tuple(range(n,2*n))[::-1]]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    o=obj(fixn(mesh(v,f)),m,(loc[0],y+loc[1],loc[2]),rot,0)
    for h in holes:
        c=prof(h,w*3,None,y,0,1,(),True);c.parent=None;c.hide_render=True;c.location=o.location;b=o.modifiers.new('h','BOOLEAN');b.object=c;b.solver='EXACT'
    if bevel: b=o.modifiers.new('b','BEVEL');b.width=bevel;b.segments=seg;b.limit_method='ANGLE';b.angle_limit=math.radians(35);b.harden_normals=True
    return o
def cut(o,c): c.hide_render=True;c.parent=None;b=o.modifiers.new('h','BOOLEAN');b.object=c;b.solver='EXACT';o.modifiers.move(len(o.modifiers)-1,0);return o
def loft(sec,m,n=32,res=8,sub=0):
    S=np.array(sec,float);k=len(S);x=np.arange(k);t=np.linspace(0,k-1,(k-1)*res+1);R=[]
    for j in range(S.shape[1]):
        y=S[:,j];d=np.gradient(y);i=np.minimum(t.astype(int),k-2);u=t-i;h=(2*u**3-3*u**2+1)*y[i]+(u**3-2*u**2+u)*d[i]+(-2*u**3+3*u**2)*y[i+1]+(u**3-u**2)*d[i+1];R.append(h)
    R=np.array(R).T;v=[];f=[]
    for q in R:
        X,yc,zc,w,h,e=q[:6]
        for a in range(n):
            t_=2*pi*a/n;c,s=math.cos(t_),math.sin(t_);v.append((X,yc+w/2*math.copysign(abs(c)**(2/e),c),zc+h/2*math.copysign(abs(s)**(2/e),s)))
    M=len(R);f=[(i*n+a,i*n+(a+1)%n,(i+1)*n+(a+1)%n,(i+1)*n+a) for i in range(M-1) for a in range(n)]+[tuple(range(n))[::-1],tuple(range((M-1)*n,M*n))]
    return obj(fixn(mesh(v,f)),m,sub=sub)
def hexb(c,r,h,m,axis='y',slot=None):
    o=lathe([(0,0),(r,0),(r,h*.85),(r*.86,h),(0,h)],m,c,axis,6,bevel=r*.06);me=o.data
    lathe([(0,-.0001),(r*1.35,-.0001),(r*1.35,h*.22),(0,h*.22)],m,c,axis,24,bevel=r*.05);return o
def screw(c,r,m,axis='y',s=1):
    o=lathe([(0,0),(r,0),(r,.35*r*s),(r*.8,.6*r*s),(r*.42,.62*r*s),(r*.42,.15*r*s),(0,.15*r*s)],m,c,axis,24);return o
def wrap(x0,x1,ry,rz,zc,m,turns,yc=0,t=.0022,tilt=.004):
    P=[]
    for i in range(int(turns*16)+1):
        a=2*pi*i/16;k=i/(turns*16);P.append((x0+(x1-x0)*k+tilt*math.sin(a),yc+ry*math.cos(a),zc+rz*math.sin(a)))
    return tube(P,t,m,8,2)
def studio(res=(1600,900),spp=96,bg='2b2d2f',key=1,warm='ffb070',cool='a9c8ff',cam=((.9,-1.5,.5),(0,0,0),70),floor=None,size=1.0):
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=spp;s.cycles.use_denoising=True;s.cycles.denoiser='OPENIMAGEDENOISE';s.cycles.use_adaptive_sampling=True;s.cycles.adaptive_threshold=.02;s.cycles.max_bounces=6;s.render.resolution_x,s.render.resolution_y=res;s.render.threads_mode='AUTO'
    s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast';s.view_settings.exposure=.2
    w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;t=w.node_tree;t.nodes.clear();b=t.nodes.new('ShaderNodeBackground');b.inputs[0].default_value=lin('2a3038');b.inputs[1].default_value=.35;o=t.nodes.new('ShaderNodeOutputWorld');t.links.new(b.outputs[0],o.inputs[0])
    C=bpy.data.cameras.new('c');c=bpy.data.objects.new('c',C);s.collection.objects.link(c);c.location=cam[0];c.rotation_euler=(Vector(cam[1])-Vector(cam[0])).to_track_quat('-Z','Y').to_euler();C.lens=cam[2];s.camera=c;C.dof.use_dof=True;C.dof.focus_distance=(Vector(cam[1])-Vector(cam[0])).length;C.dof.aperture_fstop=9;C.clip_start=.01
    def area(loc,to,sx,sy,e,col):
        L=bpy.data.lights.new('a','AREA');L.shape='RECTANGLE';L.size=sx*size;L.size_y=sy*size;L.energy=e*key*size*size;L.color=lin(col)[:3];o=bpy.data.objects.new('a',L);s.collection.objects.link(o);o.location=Vector(loc)*size;o.rotation_euler=(Vector(to)*size-Vector(loc)*size).to_track_quat('-Z','Y').to_euler();o.visible_camera=False;return o
    area((-.5,-1.15,1.25),(0,0,-.02),1.5,.55,44,'fff6ea');area((1.35,.75,.55),(0,0,0),.35,1.1,30,warm);COOL=area((-1.35,.6,.75),(0,0,0),.3,1.0,34,cool);area((.5,-1.7,.15),(0,0,-.03),2.0,.3,15,'dfe8f5');area((0,.25,1.6),(0,0,0),2.2,.2,26,'ffffff')
    if floor is not None:
        fm=bpy.data.materials.new('floor');fm.use_nodes=True;n=N(fm);p=n('BsdfPrincipled',{'Base Color':lin(bg),'Roughness':.42});n.t.links.new(p.outputs[0],n('OutputMaterial').inputs[0]);nz=n('TexNoise',{'Scale':9,'Detail':8});mr=n('MapRange',{'Value':nz.outputs[0],'To Min':.3,'To Max':.62});n.t.links.new(mr.outputs[0],p.inputs['Roughness'])
        v=[(-6,-4,floor),(6,-4,floor),(6,1.2,floor),(-6,1.2,floor)]+[(x,1.2+1.0*math.sin(a),floor+1-math.cos(a)) for a in np.linspace(.15,pi/2,10) for x in(6,-6)]+[(6,2.2,5),(-6,2.2,5)];f=[(0,1,2,3)];p0=(3,2)
        ids=[(4+2*i+1,4+2*i) for i in range(11)]
        for a,b_ in ids: f.append((p0[0],p0[1],b_,a));p0=(a,b_)
        q=ROOT[0];ROOT[0]=None;fl=obj(fixn(mesh(v,f)),fm);ROOT[0]=q
        co=bpy.data.collections.new('silah');[co.objects.link(o) for o in s.objects if o.type=='MESH' and o!=fl];COOL.light_linking.receiver_collection=co
def root(rot=(0,0,0),loc=(0,0,0)):
    e=bpy.data.objects.new('root',None);bpy.context.scene.collection.objects.link(e);e.rotation_euler=rot;e.location=loc;ROOT[0]=e;return e
def render(path): bpy.context.scene.render.filepath=path;bpy.ops.render.render(write_still=True)

def fit(fx=.86,fy=.74):
    from bpy_extras.object_utils import world_to_camera_view as wc
    s=bpy.context.scene;c=s.camera;bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
    P=[o.matrix_world@Vector(b) for o in s.objects if o.type=='MESH' and not o.hide_render and max(o.dimensions)<3 for b in o.bound_box]
    for _ in range(12):
        bpy.context.view_layer.update();q=[wc(s,c,p) for p in P];x=[a.x for a in q];y=[a.y for a in q];d=sum(a.z for a in q)/len(q)
        k=max((max(x)-min(x))/fx,(max(y)-min(y))/fy);cx=(max(x)+min(x))/2-.5;cy=(max(y)+min(y))/2-.5;C=c.data;W=C.sensor_width/C.lens*d;H=W*s.render.resolution_y/s.render.resolution_x
        m=c.matrix_world.to_3x3();c.location+=m@Vector((cx*W,cy*H,0));c.location+=(m@Vector((0,0,1)))*d*(k-1)
    C.dof.focus_distance=d
