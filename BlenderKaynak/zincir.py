import numpy as np,bl,bpy
from gorem import M,tube
from cast import ring
O='/home/claude/out/'
def uvs(V,F): 
    e=np.linalg.norm(V[F[:,0]]-V[F[:,1]],axis=1);return np.stack([np.tile([0,.1,.1,0],(len(F),1))+(np.arange(len(F))%5)[:,None]*.1,(np.arange(len(F))//5)[:,None]*.12+np.array([[0,0,.12,.12]])],2)
def zincir():
    b=M()
    for i in range(8):
        V,F=ring(.040,.0085,14,5);V=V[:,[0,2,1]]
        if i%2: V=V[:,[1,0,2]]
        b.add(V+[0,0,.03+i*.06],F if i%2 else F[:,::-1],uvs(V,F),'celik')
    return b.make('zincir')
def kanca():
    b=M();t=np.linspace(-.35,np.pi*1.22,18);P=np.c_[np.zeros(18),np.cos(t)*-.075+.0,np.sin(t)*.075+.11];P=np.vstack([[0,-.0705,.0-.02],P[1:]]);P=np.vstack([[[0,0,-.06],[0,-.01,-.045]],P]);r=np.r_[.014,.015,.016*np.ones(len(P)-7),.0155,.014,.011,.007,.001];V,F=tube(P,r,8);b.add(V,F,np.stack([np.tile([0,.1,.1,0],(len(F),1))+(np.arange(len(F))%8)[:,None]*.1,(np.arange(len(F))//8)[:,None]*.1+np.array([[0,0,.1,.1]])],2),'celik')
    V,F=ring(.034,.009,14,6);V=V[:,[0,2,1]];U=np.stack([np.tile([0,.1,.1,0],(len(F),1)),np.tile([0,0,.1,.1],(len(F),1))],2);b.add(V+[0,0,-.09],F,U,'celik');return b.make('kanca')
if __name__=='__main__':
    for f in(zincir,kanca): bl.reset();o=f();bl.fbx(O+'fbxenv/'+f.__name__+'.fbx',[o]);print(f.__name__,len(o.data.polygons))
    bl.reset();o=zincir();k=kanca();k.location=(.15,0,0);l=bl.light('AREA',(-1,-1,1.5),30,(1,1,1),.6);bl.look(l,(0,0,0));bl.cam((-.7,-.35,.3),(.05,-.2,0),42);bl.render('/tmp/z.png',700,420,16,(.3,.3,.32))
