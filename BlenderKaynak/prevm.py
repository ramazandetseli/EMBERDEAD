import sys,bl,bpy,numpy as np,math,time
from models import *
import colorsys
MC={}
def getmat(m):
    if m in MC: return MC[m]
    t,_,c=m.partition('_#');x=bl.mat(m.replace('#',''),'/home/claude/out/env/'+t,alpha=t in('pinebranch','grassblade'))
    if c:
        nt=x.node_tree;b=nt.nodes['Principled BSDF'];l=b.inputs['Base Color'].links[0];s=l.from_socket;n=nt.nodes.new('ShaderNodeMix');n.data_type='RGBA';n.blend_type='MULTIPLY';n.inputs[0].default_value=1
        lin=[((int(c[i:i+2],16)/255)**2.2)*(3.2 if t=='paintmetal' else 1.1 if t=='white' else 9 if t=='canvas' else 1) for i in(0,2,4)];nt.links.new(s,n.inputs[6]);n.inputs[7].default_value=(*lin,1);nt.links.new(n.outputs[2],b.inputs['Base Color'])
    MC[m]=x;return x
def place(name,cache={}):
    import guns
    if name in guns.GUNS and name not in cache: cache[name]=guns.one(name)
    if name not in cache:
        b=MODELS[name]();V,F,U,M,ms=b.data();o=bl.mesh(name,V,F,U,[getmat(m) for m in ms],M,smooth=False)
        k=o.data;k.shade_smooth();k.set_sharp_from_angle(angle=math.radians(38));cache[name]=(o,b)
    return cache[name]
