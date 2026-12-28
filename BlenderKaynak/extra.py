from prevm import *
import math,pickle,os
O='/home/claude/out/'
bl.reset()
for k in('helmet','gib_a','gib_b','gib_c','stump'):
    o,b=place(k);o.location=(0,0,0);bl.fbx(O+'fbxenv/'+k+'.fbx',[o]);print(k,b.data()[4],len(b.data()[1]))
