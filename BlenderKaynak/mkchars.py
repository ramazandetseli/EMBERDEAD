import sys,pickle,time;from cast import *
w=sys.argv[1:]
for c in CAST:
    if w and c['name'] not in w: continue
    t=time.time();r=build(c);pickle.dump(r,open(f"/home/claude/out/{r['name']}.pkl",'wb'));print(r['name'],len(r['V']),len(r['F']),round(time.time()-t,1),flush=True)
