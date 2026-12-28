from prevm import *
import math,pickle
from PIL import Image,ImageFilter
R='/home/claude/out/ui/';import os;os.makedirs(R,exist_ok=True)
def world(c,s):
    w=bpy.data.worlds.new('w');bpy.context.scene.world=w;w.use_nodes=True;b=w.node_tree.nodes['Background'];b.inputs[0].default_value=(*c,1);b.inputs[1].default_value=s
def shot(p,x,y,sm):
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=sm;s.cycles.device='CPU';s.cycles.use_denoising=True;s.render.film_transparent=True;s.render.resolution_x=x;s.render.resolution_y=y;s.render.resolution_percentage=100;s.render.filepath=p;s.render.image_settings.color_mode='RGBA';bpy.ops.render.render(write_still=True)
for k in(sys.argv[1:] or ('pistol','shotgun','rifle','medkit','dynamite')):
    bl.reset();import prevm;prevm.MC.clear();place.__defaults__[0].clear();o,b=place(k);V=bl.tov(b.data()[0]);lo,hi=V.min(0),V.max(0);c=(lo+hi)/2;side=k in('m1911','m870','m4','pistol','shotgun','rifle','katana','pala','balta','bicak');world((1,1,1),1)
    cam=bpy.data.cameras.new('c');q=bpy.data.objects.new('c',cam);bpy.context.collection.objects.link(q);cam.type='ORTHO';bpy.context.scene.camera=q
    if side: q.location=(c[0]+5,c[1],c[2]);q.rotation_euler=(math.pi/2,0,math.pi/2);w=hi[1]-lo[1];h=hi[2]-lo[2]
    else: q.location=(c[0],c[1]-5,c[2]);q.rotation_euler=(math.pi/2,0,0);w=hi[0]-lo[0];h=hi[2]-lo[2]
    x=256 if k in('m870','m4','shotgun','rifle','katana','pala','balta','bicak') else 128;y=96 if x==256 else 128 if not side else 96;cam.ortho_scale=max(w,h*x/y)*1.08;shot('/tmp/i.png',x*3,y*3,8);a=Image.open('/tmp/i.png').split()[3].resize((x,y),Image.LANCZOS);L=np.asarray(Image.open('/tmp/i.png').convert('L').resize((x,y),Image.LANCZOS),'f4')/255;l=np.clip(.78+.22*(L-L[np.asarray(a)>128].mean())*4,.62,1);im=np.dstack([l*255]*3+[np.asarray(a)]).astype('u1');Image.fromarray(im).save(R+'i_'+k+'.png')
for k,h in () if sys.argv[1:] else (('wade',1.0),('nora',1.0),('eli',1.0),('june',1.0)):
    bl.reset();d=pickle.load(open(O+k+'.pkl','rb')) if 0 else pickle.load(open('/home/claude/out/'+k+'.pkl','rb'));o,a=bl.character(d,'/home/claude/out/tex/');hd=bl.tov(d['j']['head'][0])
    world((.25,.3,.36),.35);l=bl.light('AREA',(-1.2,-1.4,2.4),45,(1,.9,.78),.8);bl.look(l,tuple(hd));l=bl.light('AREA',(1.3,.7,2.1),60,(.45,.65,1),.6);bl.look(l,tuple(hd))
    c=bl.cam((hd[0]-.16,-1.25,hd[2]+.09),(hd[0],hd[1],hd[2]+.055),19);shot('/tmp/i.png',384,384,48);im=Image.open('/tmp/i.png').resize((192,192),Image.LANCZOS);im.save(R+'p_'+k+'.png')
