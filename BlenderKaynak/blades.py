from prevm import *
O='/home/claude/out/'
bl.reset()
for k in('katana','pala','balta','bicak'):
    o,b=place(k);o.location=(0,0,0);bl.fbx(O+'fbxenv/'+k+'.fbx',[o]);print(k,b.data()[4],len(b.data()[1]))
