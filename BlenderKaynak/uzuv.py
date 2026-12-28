import pickle,bl,bpy,numpy as np,sys,mathutils
import gorem
O='/home/claude/out/';NB='pelvis spine_01 spine_02 spine_03 neck_01 head clavicle_l upperarm_l lowerarm_l hand_l clavicle_r upperarm_r lowerarm_r hand_r thigh_l calf_l foot_l ball_l thigh_r calf_r foot_r ball_r'.split()
PA=[-1,0,1,2,3,4,3,6,7,8,3,10,11,12,0,14,15,16,0,18,19,20]
def under(b,t):
    while b>t: b=PA[b]
    return b==t
def cut(d,b,t):
    i=NB.index(b);p=np.array(d['j'][b][0]);q=np.array(d['j'][NB[i+1]][0]);at=p+(q-p)*t;ax=(q-p)/np.linalg.norm(q-p);W=d['W'];share=sum(W[:,k] for k,n in enumerate(d['bones']) if under(NB.index(n),i))
    F=d['F'];c=d['V'][F].mean(1);on=((share[F]>.5).sum(1)>2)&((c-at)@ax>0);inn=np.zeros(len(W),int);inn[F[on].ravel()]|=1;inn[F[~on].ravel()]|=2;m=(inn==3)&(np.linalg.norm(d['V']-at,axis=1)<.22);rim=d['V'][m].mean(0);r=(d['V'][m]-rim);r=np.linalg.norm(r-np.outer(r@ax,ax),axis=1).mean()*1.04;print(b,t,on.sum(),'rim',m.sum(),'r',round(r,3),'kayma',np.round(np.linalg.norm(rim-at),3));return on,rim,ax,r
def ms(d):
    import os
    m=[bl.mat('k',O+'tex/'+d['name'])]
    if os.path.exists(O+'tex/'+d['name']+'_hair_A.png'): m.append(bl.mat('kh',O+'tex/'+d['name']+'_hair',alpha=True))
    return m
def cap(c,ax,r,off):
    o=gorem.kesik();o.scale=(r,r,r);o.rotation_euler=mathutils.Vector((0,0,1)).rotation_difference(mathutils.Vector(bl.tov(ax))).to_euler();o.location=bl.tov(np.array(c)+off)
bl.reset();n=sys.argv[1];d=pickle.load(open(O+n+'.pkl','rb'));M=ms(d);gone=np.zeros(len(d['F']),bool);x=.75
for b,t in(('neck_01',.6),('upperarm_r',.5),('lowerarm_l',.3),('thigh_l',.62),('calf_r',.25)):
    on,c,ax,r=cut(d,b,t);on&=~gone;gone|=on;off=np.array([x,.0-c[1]+1.0,.0-c[2]]);off[0]-=c[0];V=d['V']+off;bl.mesh('p',V,d['F'][on],d['UV'][on],M,d['mat'][on]);cap(c,-ax,r,off);cap(c,ax,r,0);x+=.42
bl.mesh('b',d['V'],d['F'][~gone],d['UV'][~gone],M,d['mat'][~gone])
l=bl.light('AREA',(-1.5,-3,3),160,(1,.95,.9),1);bl.look(l,(1,0,1));l=bl.light('AREA',(4,-2,2.5),120,(.7,.8,1),1);bl.look(l,(1,0,1));bl.cam((1.0,-3.6,2.3),(1.0,0,.98),46);bl.render('/tmp/uz.png',1500,1000,32,(.22,.22,.24))
