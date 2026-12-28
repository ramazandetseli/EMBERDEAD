import re,glob,json,os,numpy as np
src=open('prep.py').read().split("S='shooter';mp=")[0].replace("shutil.rmtree(OUT,ignore_errors=True);","")
exec(src);R=np.random.default_rng(11);V='vsco/';P1=V+'VSCO 1 Percussion/';N={n:i for i,n in enumerate('C C# D D# E F F# G G# A A# B'.split())};K={}
def pit(s): m=re.match(r'([A-G]#?)(-?\d)',s);return N[m[1]]+12*int(m[2])
INS=dict(tuba=('Brass/Tuba/sus/Tuba3_sus_*',r'sus_([A-G]#?\d)_v(\d)'),horn=('Brass/F Horn/sus/*',r'sus_([A-G]#?\d)_v(\d)'),fall=('Brass/OldTrombone/Fall/*',r'Fall_([A-G]#?\d)_(\d)'),bspic=('Strings/Solo Contrabass/Spic/*',r'Spic_([A-G]#?\d)_v(\d)'),bpizz=('Strings/Solo Contrabass/Pizz/*',r'Pizz_([A-G]#?\d)_v(\d)'),btrem=('Strings/Solo Contrabass/Trem/*',r'Trem_([A-G]#?\d)_v(\d)'),bsus=('Strings/Solo Contrabass/SusNV/*',r'SusNV_([A-G]#?\d)_v(\d)'),cspic=('Strings/Cello Section/spic/*',r'spic_([A-G]#?\d)_v(\d)'),ctrem=('Strings/Cello Section/trem/*',r'trem_([A-G]#?\d)_v(\d)'),csus=('Strings/Cello Section/susvib/*',r'susvib_([A-G]#?\d)_v(\d)'),vspic=('Strings/Solo Violin/spic/*',r'spic_([A-G]#?\d)_v(\d)'),vpizz=('Strings/Solo Violin/Pizz/*',r'Pizz_([A-G]#?\d)_()'),vtrem=('Strings/Solo Violin/Trem/*',r'trem_([A-G]#?\d)_v(\d)'),vens=('Strings/Violin Section/Trem/*',r'Trem_([A-G]#?\d)_v(\d)'),bsn=('Woodwinds/Bassoon/sus/*',r'Bassoon_([A-G]#?\d)_v(\d)'))
T={k:[(pit(m[1]),int(m[2] or 1),f) for f in sorted(glob.glob(V+g+'.wav')) if (m:=re.search(r,os.path.basename(f)))] for k,(g,r) in INS.items()}
def ld(f):
    if f not in K:
        x=rd(f,False);e=np.abs(x).max(1);i=np.argmax(e>e.max()*.04);K[f]=x[max(0,i-60):]
    return K[f]
def note(ins,n,v=9,cut=None,rel=.12,cents=9):
    p=pit(n);c=T[ins];d=min(abs(q-p) for q,_,_ in c);L=[x for x in c if abs(x[0]-p)==d];vs=sorted({x[1] for x in L});vv=min(vs,key=lambda q:abs(q-v));L=[x for x in L if x[1]==vv];q,_,f=L[R.integers(len(L))]
    x=speed(ld(f),2**((p-q+R.normal()*cents/100)/12))
    if cut: x=fade(x[:int(cut*SR)],.002,rel)
    return x
def lv(x,db): return x*10**(db/20)/max(rms(x,.05),1e-6)
def hit(p,db,cut=None):
    f=sorted(glob.glob(p));x=speed(ld(f[R.integers(len(f))]),R.uniform(.97,1.03));x=x[:int(cut*SR)] if cut else x;return lv(fade(x,.0005,.1),db+R.normal()*.8)
class Mix:
    def __init__(s,sec): s.y=np.zeros((int(sec*SR),2))
    def put(s,t,x,pan=0):
        i=max(0,int((t)*SR));x=x[:len(s.y)-i];a=(pan+1)*np.pi/4;s.y[i:i+len(x)]+=x*[np.cos(a)*1.3,np.sin(a)*1.3]
def hall(x,d=2.6,w=.3,hi=3200):
    n=int(d*SR);t=np.arange(n)/SR;ir=RN.normal(size=(n,2))*np.exp(-6.9*t/d)[:,None]*np.minimum(1,t/.018)[:,None];ir=filt(ir,140,hi);ir/=np.sqrt((ir**2).sum(0));y=np.stack([fftconvolve(x[:,c],ir[:,c])[:len(x)] for c in(0,1)],1);return x+y*w*rms(x,.4)/max(rms(y,.4),1e-6)
BD=P1+'drums/bass/bdrum_fff*';BM=P1+'drums/bass/bdrum_muted_f*';GH=P1+'drums/other/ethnic/giant/hand/*hit_f*';GM=P1+'drums/other/ethnic/giant/mallet/*f_*';GS2=P1+'drums/other/ethnic/giant/sticks/*f_*';TI=V+'Percussion/Timpani/Timpani{}_Hit_v3*';BR=P1+'varMetal/various/brake_*';RS=P1+'drums/other/ethnic/giant/EthnicLargeStick_rim*'
SRCN='VSCO-2-CE (Versilian, CC0) orneklerinden';NEW=[]
def save(n,x,db,tail=.8,src=SRCN):
    x=filt(x,28,None);x=x*10**(db/20)/rms(x,.4);x=np.tanh(x*1.15)/1.15;out(n,fade(x,.002,tail),src);NEW.append(n)
# suru cagrisi: uc nota, asagi inen triton. her surum ayri enstruman yorumu
for i,(a,b,c) in enumerate((('D2','G#1','G1'),('D2','D#2','G#1'),('F2','D2','G#1')),1):
    m=Mix(7.5);t=.02
    for k,(n,l) in enumerate(((a,.62),(b,.62),(c,3.2))):
        o=t+R.normal()*.018
        for ins,d,pan in(('tuba',-15,-.2),('horn',-17,.35)): m.put(o+R.uniform(0,.03),fade(lv(note(ins,n,3,l+.5,.35),d),.012,.3),pan)
        m.put(o,lv(note('bsus',n.replace('2','1') if '2' in n else n,3,l+.7,.4),-17),-.4);m.put(o-.01,hit(BD if k!=1 else BM,-14),0)
        if k==2: m.put(o,hit(TI.format(1),-15),.2);m.put(o+.05,lv(note('fall',n.replace('1','2'),1),-21),.6);m.put(o+.1,fade(lv(note('btrem','G#1',2,3.6,1.6),-24),.7,1.5),-.5)
        t+=l+R.normal()*.03
    save(f'Muzik/cue_horde_{i}',hall(m.y,3.2,.4),-15,2)
# davul katmani, dongu
def loop(bars,bpm,fn,name,db,rv=.22):
    B=60/bpm;L=bars*4*B;m=Mix(L*2+4)
    for r in(0,1):
        st=R.bit_generator.state if r==0 else st
        R.bit_generator.state=st;fn(m,r*L,B)
    y=hall(m.y,2.2,rv);i=int(L*SR);x=y[i:i+i].copy();x=x*10**(db/20)/rms(x,.4);x=np.tanh(x*1.15)/1.15;f=int(.01*SR);x[-f:]=x[-f:]*np.linspace(1,0,f)[:,None]+y[i-f:i]*(10**(db/20)/rms(y[i:2*i],.4))*np.linspace(0,1,f)[:,None];out(name,x,SRCN,True);NEW.append(name)
def hz(): return R.normal()*.009
def drums(m,o,B):
    P=[0,.75,1.5,2,2.75,3.25]
    for b in range(8):
        for p in([0,1.5,2,3.5] if b%2==0 else [0,.75,2,2.5]): m.put(o+(b*4+p)*B+hz(),hit(BD if p==0 else BM,-13 if p==0 else -17),0)
        for q in range(8):
            if R.random()<(.8 if q%2==0 else .5): m.put(o+(b*4+q*.5)*B+hz(),hit(GH if R.random()<.6 else GS2,-20 if q%2 else -17),R.uniform(-.7,.7))
        if b%4==3:
            for q in range(6): m.put(o+(b*4+2.5+q*.25)*B+hz(),hit(TI.format(R.integers(2,5)),-22+q),.3)
        if b%2==1: m.put(o+(b*4+3)*B+hz(),hit(BR,-25),-.6)
loop(8,136,drums,'Muzik/mus_horde',-19)
def low(m,o,B):
    S=['D1','D1','F1','D1','G#1','D1','D#1','D1']
    for b in range(8):
        for q in range(8):
            if q in(5,) or R.random()<.12: continue
            n=S[(q+b)%8] if b%4!=3 else ['G#1','G1','D#1','D1'][q//2];m.put(o+(b*4+q*.5)*B+hz(),lv(note('bspic',n,3,.5),-18+(2 if q==0 else 0)+R.normal()),-.35)
            if q%2==0: m.put(o+(b*4+q*.5)*B+hz(),lv(note('cspic',n.replace('1','2'),2,.5),-21+R.normal()),.4)
loop(8,136,low,'Muzik/mus_low',-21)
# dagilan keman: bolgenin calgisi, hastalanmis
def fid(m,o,B):
    S=['D4','F4','G#4','A4','C5','D5','D#5'];
    for b in range(8):
        t=0
        while t<4:
            r=R.random()
            if r<.45:
                n=R.integers(0,7);k=R.integers(2,6)
                for q in range(k): m.put(o+(b*4+t+q*.25)*B+hz()*1.6,lv(note('vspic',S[(n+q*R.choice([1,1,-1]))%7],2,.4,cents=28),-22+R.normal()*2),R.uniform(-.8,.8))
                t+=k*.25+.25
            elif r<.6: m.put(o+(b*4+t)*B,fade(lv(note('vtrem',R.choice(S),2,1.1,.5,40),-24),.06,.4),R.uniform(-.8,.8));t+=1.5
            else: t+=R.choice([.5,1,1.5])
loop(8,136,fid,'Muzik/mus_fiddle',-23,.35)
# kazici
def tank(m,o,B):
    H=['D1','D1','D#1','D1','G#1','G1','D#1','D1']
    for b in range(8):
        for p in(0,2): m.put(o+(b*4+p)*B+hz(),hit(BD,-12),0);m.put(o+(b*4+p)*B+hz(),hit(TI.format(1 if p==0 else 2),-15),.2)
        for p in(1,3): m.put(o+(b*4+p)*B+hz(),hit(BR,-22),-.5);m.put(o+(b*4+p)*B+hz(),hit(GM,-17),.4)
        for ins,d,pan in(('tuba',-15,-.2),('horn',-18,.4),('bsn',-21,.1)): m.put(o+b*4*B+hz(),fade(lv(note(ins,H[b],3,2.6*B,.3),d),.02,.3),pan)
        m.put(o+b*4*B,fade(lv(note('ctrem',H[b].replace('1','2'),3,4*B,.3),-22),.05,.2),.5)
        if b in(3,7):
            for q in range(4): m.put(o+(b*4+2+q*.5)*B+hz(),fade(lv(note('fall',['D2','D#2','G2','G#2'][q],1,.8),-20+q),.004,.2),.3)
loop(8,104,tank,'Muzik/tank_music',-15,.3)
# sakin: piyano duvari ve tek keman, cok seyrek
UP=sorted(glob.glob(V+'Keys/Upright Piano/Player_dyn1*'));
for i,S in enumerate(((0,3,7,8),(12,7,3,1),(5,3,0,-4),(8,7,3,0)),1):
    m=Mix(17);t=.1
    for k,s in enumerate(S): f=UP[min(range(len(UP)),key=lambda q:abs(int(UP[q][-7:-4])-(26+s)))];x=speed(ld(f),2**((26+s-int(f[-7:-4]))/12*0+R.normal()*.006));m.put(t,lv(fade(x[:int(6*SR)],.001,2.5),-22+R.normal()*1.5),-.3);t+=R.uniform(1.7,2.9)
    m.put(R.uniform(2,4),fade(lv(note('csus','D2',1,6,2.5),-31),1.6,2.4),.4);m.put(R.uniform(7,9),fade(lv(note('vtrem','A3' if i%2 else 'D#4',1,4,2),-34),1.2,1.8),-.6);save(f'Muzik/cue_calm_{i}',hall(m.y,4,.7,2600),-27,3)
# tur ipuclari
def sting(name,seq,ins,gap,db,ex=None):
    for i in(1,2):
        m=Mix(5);t=.02
        for n in seq: m.put(t+hz()*2,fade(lv(note(ins,n,2,1.6,.8,18),-18),.01,.6),R.uniform(-.4,.4));t+=gap*R.uniform(.94,1.08)
        if ex: ex(m)
        save(f'Muzik/{name}_{i}',hall(m.y,3,.5),db,1.2)
sting('cue_ciglik',('G#5','G5','C6'),'vtrem',.34,-22);sting('cue_ciger',('D#1','D1'),'bsn',.8,-19)
m=Mix(6);m.put(0,hit(BD,-13));m.put(.02,fade(lv(note('btrem','D1',2,4.5,2),-19),.02,2));m.put(.05,fade(lv(note('vens','D#5',2,3.5,2),-26),.05,1.8),.4);save('Muzik/cue_down',hall(m.y,3,.45),-19,1.5)
m=Mix(12);t=.1
for n,l in(('D2',1.3),('C2',1.3),('G#1',1.5),('D1',5)): m.put(t,fade(lv(note('csus',n,1,l+1.4,1.2),-19),.12,1),-.3);m.put(t+.03,fade(lv(note('horn',n,1,l+.9,.9),-24),.1,.8),.4);t+=l
m.put(0,hit(BD,-20));save('Muzik/lose',hall(m.y,4,.5),-18,3)
m=Mix(12);t=.1
for n,l in(('D2',1.1),('A2',1.1),('F2',1.2),('C3',1.1),('D3',4.5)): m.put(t,fade(lv(note('csus',n,2,l+1.3,1.2),-19),.1,1),-.3);m.put(t+.02,fade(lv(note('horn',n,2,l+.8,.9),-22),.08,.8),.4);t+=l
save('Muzik/win',hall(m.y,4,.5),-18,3)
# canavar kapidan cikis: tek vurus
m=Mix(5);m.put(0,hit(BD,-15));m.put(.0,fade(lv(note('bpizz','D1',3),-17),.001,1.5),-.2);m.put(.9,fade(lv(note('bpizz','G#1',2),-20),.001,1.5),.2);save('Muzik/cue_out',hall(m.y,3,.45),-20,1.5)
# replikler
KV='kv_opengameart-kenney-sound-effect/voiceover-pack-40-lines/Voiceover Pack/'
def vo(i,ev,f,sp,eq,src,k=1):
    x=rd(f);e=np.abs(x[:,0]);q=np.where(e>e.max()*.02)[0];x=x[max(0,q[0]-300):q[-1]+1500];x=speed(x,sp);x=filt(x,95,None);x=x+eq*filt(x,1800,4200);out(f'Replik/vo{i}_{ev}_{k}',norm(fade(x,.002,.03),-15),src);NEW.append(f'vo{i}_{ev}')
for ev,f in dict(reload='reloading',contact='taking_fire',medic='hit_hard',go='on_me',grenade='frag_out',kill='enemy_down').items(): vo(0,ev,f'new/Replik/{f}.ogg',.97,.15,'shooter:voice/'+f)
for i,sex,sp,eq in((1,'Female',.985,.1),(2,'Male',1.03,.2),(3,'Female',.925,-.15)):
    for ev,l in dict(reload=['reloading'],contact=['look_out','get_down'],cover=['cover_me','watch_my_back'],medic=['medic'],go=['go_go_go'],grenade=['fire_in_the_hole'],kill=['target_destroyed'],backup=['call_for_backup']).items():
        for k,f in enumerate(l,1): vo(i,ev,KV+sex+f'/war_{f}.ogg',sp,eq,f'Kenney Voiceover Pack:{sex}/war_{f}',k)
M=[x for x in json.load(open('manifest.json')) if not x[0].startswith(('Muzik','Replik'))]+MAN;json.dump(M,open('manifest.json','w'));print(len(MAN),len(M))
