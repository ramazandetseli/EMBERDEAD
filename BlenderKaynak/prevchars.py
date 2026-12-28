import sys,pickle,bl,bpy,time
bl.reset();n=sys.argv[2:];out=sys.argv[1]
x=0
for i,k in enumerate(n):
    c=pickle.load(open(f'/home/claude/out/{k}.pkl','rb'));o,a=bl.character(c,'/home/claude/out/tex/');a.location=((i-(len(n)-1)/2)*1.25,0,0)
W=len(n)
import numpy as np
bl.mesh('fl',[[-20,0,-20],[20,0,-20],[20,0,20],[-20,0,20]],np.array([[0,3,2,1]]),np.zeros((1,4,2)),[bpy.data.materials.new('f')],[0])
a=bl.light('AREA',(-3,-4,4),260,(1,.93,.85),2);bl.look(a,(0,0,1));a=bl.light('AREA',(4,2.5,3.2),330,(.6,.75,1),1.5);bl.look(a,(0,0,1.2));a=bl.light('AREA',(-4,3,2.5),200,(1,.6,.35),1);bl.look(a,(0,0,1.2))
bl.cam((0,-1.9*W-1.5,1.35),(0,0,.92),34);t=time.time();bl.render(out,min(1600,420*W),800,24,(.05,.06,.075));print(time.time()-t)
