import pickle,os,sys,glob,numpy as np
O='/home/claude/out/'
if sys.argv[1]=='b':
    from cast import CAST;from chars import build
    c=dict([c for c in CAST if c['name']==sys.argv[2]][0]);n=c['name'];c.update(name=n+'_eller',curl=(0,0,0),thumb=0,fingers=True);d=build(c)
    for p in glob.glob(O+'tex/'+n+'_eller*'): os.remove(p)
    arm=[i for i,b in enumerate(d['bones']) if b.split('_')[0] in('lowerarm','hand','upperarm','index','middle','ring','pinky','thumb')]
    w=d['W'][:,arm].sum(1);k=(w[d['F']].mean(1)>.6)&(d['V'][d['F']].mean(1)[:,1]>.5)
    e=dict(d);e['F']=d['F'][k];e['UV']=d['UV'][k];e['mat']=d['mat'][k];u=np.unique(e['F']);rm=np.zeros(len(d['V']),int);rm[u]=np.arange(len(u));e['V']=d['V'][u];e['W']=d['W'][u];e['F']=rm[e['F']]
    pickle.dump(e,open(O+n+'_eller.pkl','wb'));print(n,len(e['V']),len(e['F']),len(e['bones']))
else:
    import bl,bpy
    for n in sys.argv[2:]:
        bl.reset();d=pickle.load(open(O+n+'_eller.pkl','rb'));d=dict(d,name=n);o,a=bl.character(d,O+'tex/');o.name=o.data.name=n+'_eller';a.name=n+'_eller_rig'
        bl.fbx(O+'fbx/'+n+'_eller.fbx',[o,a],True)
        L=n+'_eller '+' '.join(f"{b}:{-p[0]:.4f}:{p[1]:.4f}:{p[2]:.4f}" for b,p in ((b,d['j'][b][0]) for b in d['bones']));R=[l for l in open('/home/claude/sim/rigs.txt').read().split('\n') if l and l.split()[0]!=n+'_eller'];open('/home/claude/sim/rigs.txt','w').write('\n'.join(R+[L])+'\n');print(L[:80],len(o.data.polygons))
