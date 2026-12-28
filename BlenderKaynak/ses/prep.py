import soundfile as sf,numpy as np,os,glob,re,shutil,json
from scipy.signal import butter,sosfilt,resample_poly,fftconvolve
from math import gcd
SR=44100;OUT='/home/claude/snd/final/';ZP='ZombiePlague/src/assets/sounds/';GS='game-sfx/public/sounds/';ML='molen/content/sounds/audio/'
shutil.rmtree(OUT,ignore_errors=True);MAN=[]
def rd(p,mono=True):
    x,r=sf.read(p,always_2d=True)
    if r!=SR: g=gcd(SR,r);x=resample_poly(x,SR//g,r//g,axis=0)
    return x.mean(1,keepdims=True) if mono else (np.repeat(x,2,1) if x.shape[1]==1 else x[:,:2])
def rms(x,w=.05):
    m=x.mean(1);n=int(w*SR)
    if len(m)<=n: return np.sqrt((m**2).mean())
    c=np.cumsum(np.r_[0,m**2]);return np.sqrt(((c[n:]-c[:-n])/n).max())
def norm(x,db,pk=-1.):
    x=x*10**(db/20)/max(rms(x),1e-6);p=np.abs(x).max();l=10**(pk/20)
    return x*(l/p) if p>l*1.6 else np.where(np.abs(x)>l*.8,np.sign(x)*(l*.8+l*.2*np.tanh((np.abs(x)-l*.8)/(l*.2))),x)
def filt(x,lo=None,hi=None):
    if lo: x=sosfilt(butter(2,lo/(SR/2),'high',output='sos'),x,axis=0)
    if hi: x=sosfilt(butter(2,hi/(SR/2),'low',output='sos'),x,axis=0)
    return x
def speed(x,s): n=int(len(x)/s);i=np.arange(n)*s;return np.stack([np.interp(i,np.arange(len(x)),c) for c in x.T],1)
def add(*l):
    n=max(int(o*SR)+len(x) for o,g,x in l);c=max(x.shape[1] for _,_,x in l);y=np.zeros((n,c))
    for o,g,x in l: k=int(o*SR);y[k:k+len(x)]+=x*10**(g/20)
    return y
def fade(x,a=.003,b=.03):
    x=x.copy();n=int(a*SR);m=min(len(x)//2,int(b*SR));x[:n]*=np.linspace(0,1,n)[:,None];x[-m:]*=np.linspace(1,0,m)[:,None];return x
RN=np.random.default_rng(4)
def verb(x,d=1.6,w=.35,hi=3000): t=np.arange(int(d*SR))/SR;ir=filt((RN.normal(size=len(t))*np.exp(-6.9*t/d))[:,None],150,hi);ir/=np.sqrt((ir**2).sum());y=fftconvolve(x,np.repeat(ir,x.shape[1],1),axes=0);y*=np.abs(x).max()/np.abs(y).max()*w;y[:len(x)]+=x;return y
def out(n,x,src,wav=False):
    p=OUT+n+('.wav' if wav else '.ogg');os.makedirs(os.path.dirname(p),exist_ok=True);x=np.clip(x,-.999,.999)
    if wav: sf.write(p,x.astype('f4'),SR,subtype='PCM_16')
    else:
        with sf.SoundFile(p,'w',SR,x.shape[1],format='OGG',subtype='VORBIS') as f:
            for i in range(0,len(x),SR): f.write(x[i:i+SR].astype('f4'))
    MAN.append((os.path.relpath(p,OUT),src))
S='shooter';mp=json.load(open('map_shooter.json'))['map'];src={o:p for p,o in mp}
for g,db in (('rifle',-9.),('pistol',-10.),('shotgun',-7.5)):
    for i in range(1,9):
        a=[(0,0,rd(f'new/Silah/{g}_snap_{i}.wav',False)),(0,0,rd(f'new/Silah/{g}_body_{i}.wav',False))]
        if g!='shotgun': a.append((.0,-5,rd(f'new/Silah/{g}_mech_{(i-1)%6+1}.wav',False)))
        out(f'Silah/{g}_shot_{i}',norm(fade(add(*a),.0005,.06),db,-.3),f'{S}:weapons snap+body+mech',True)
    ref=np.mean([rms(rd(f'new/Silah/{g}_tail_walls_{i}.ogg')) for i in range(1,9)])
    for t in('open','walls','small'):
        for i in range(1,9): x=rd(f'new/Silah/{g}_tail_{t}_{i}.ogg',False);out(f'Silah/{g}_tail_{t}_{i}',fade(x*10**(-15/20)/ref*(1.0),.001,.25),f'{S}:'+src[f'Silah/{g}_tail_{t}_{i}.ogg'])
for f in sorted(x for x in glob.glob('new/**/*.*',recursive=True) if 'Kesici' not in x):
    k=f[4:];b=os.path.splitext(k)[0]
    if re.search(r'_(snap|body|mech|tail_\w+)_\d',b): continue
    n=os.path.basename(b);st=bool(re.search(r'Ortam/|blast_|_(mid|far)_',b));x=rd(f,not st)
    L=-16
    if 'Adim/' in b: L=-17
    elif 'Isabet/' in b: L=-14
    elif re.search('_(mid|far)_',b): L=-10
    elif 'blast' in b: L=-8
    elif 'Ortam/' in b: L=-22
    elif re.search('draw|holster|ads|inspect|sprint|pouch|pin',b): L=-20
    elif 'breath' in b: L=-18
    elif re.search('_last_|bolt_release',b): L=-13
    out(b,norm(x,L,-1),f'{S}:'+src[k],wav=bool(re.search('_last_',b)))
def many(o,pat,db,tag,sp=1,lo=70,hi=None,**k):
    for i,f in enumerate(sorted(glob.glob(pat),key=lambda s:int(re.search(r'(\d+)\.\w+$',s)[1])),1): out(f'{o}_{i}',norm(fade(filt(speed(rd(f),sp),lo,hi),.005,.05),db),f'{tag}:'+f.split('/',1)[1])
Z='zombieplague'
for n,db in(('roam',-15),('alert',-12),('chase',-13),('attack',-12),('pain',-13),('die',-13)): many('Zombi/z_'+n,ZP+f'street/{n}[0-9]*.ogg',db,Z)
for i in range(1,6): out(f'Zombi/z_search_{i}',norm(fade(rd(GS+f'opengameart/zombie-{i}.mp3')),-15),f'game-sfx:opengameart/zombie-{i}.mp3')
for i in range(1,5):
    a=rd(f'new/Oyuncu/breath_hurt_in_{i}.ogg');b=rd(f'new/Oyuncu/breath_hurt_out_{i}.ogg');out(f'Zombi/z_breath_{i}',norm(fade(filt(add((0,-3,speed(a,.72)),(.85,0,speed(b,.66))),90,3800)),-20),f'{S}:player/breath_hurt_in_{i}+breath_hurt_out_{i}, yavaslatilmis')
many('Zombi/zs_chase',ZP+'matron/crawler-chase*.ogg',-13,Z);many('Zombi/zs_attack',ZP+'matron/crawler-attack*.ogg',-12,Z);many('Zombi/zs_die',ZP+'matron/crawler-die*.ogg',-12,Z)
sc=rd(GS+'opengameart/scream-1.mp3');c1=rd(ZP+'matron/crawler-chase1.ogg');c2=rd(ZP+'matron/crawler-chase2.ogg')
for i,s in enumerate((.92,1.02),1): out(f'Zombi/zs_scream_{i}',norm(verb(add((0,0,norm(speed(sc,s),-12)),(.12,-5,norm(speed(c1,.8*s),-12)),(.7,-6,norm(speed(c2,.75*s),-12))),2.4,.45),-9),'game-sfx:opengameart/scream-1.mp3 + zombieplague:matron/crawler-chase1,2, katmanli')
for i in(1,2): g=rd(ZP+f'bloater/gurgle{i}.ogg');z=rd(GS+f'opengameart/zombie-{i+2}.mp3');out(f'Zombi/zc_roam_{i}',norm(fade(add((0,0,norm(g,-14)),(.1,-8,norm(speed(z,.72),-14)))),-14),f'zombieplague:bloater/gurgle{i} + game-sfx:opengameart/zombie-{i+2}');out(f'Zombi/zc_wheeze_{i}',norm(fade(add((0,0,norm(speed(g,.8),-13)),(.2,-4,norm(speed(rd(f"new/Oyuncu/breath_hurt_in_{i}.ogg"),.45),-14)),(.9,-3,norm(speed(rd(f"new/Oyuncu/breath_hurt_out_{i}.ogg"),.42),-13)))),-12),f'zombieplague:bloater/gurgle{i} + shooter:player/breath_hurt')
many('Zombi/zc_burst',ZP+'bloater/burst*.ogg',-9,Z)
for i in range(1,6): r=rd(GS+f'opengameart/roar-{i}.mp3');out(f'Zombi/zk_roar_{i}',norm(verb(add((0,0,norm(speed(r,.74),-12)),(.03,-6,norm(filt(speed(r,.42),None,260),-12))),1.5,.25,1800),-9),f'game-sfx:opengameart/roar-{i}.mp3, agirlastirilmis')
many('Zombi/body_flesh',ZP+'street/flesh*.ogg',-14,Z);many('Zombi/body_gore',ZP+'street/gore*.ogg',-12,Z);many('Zombi/body_fall',ZP+'street/fall*.ogg',-14,Z,lo=40)
many('Oyuncu/hurt_male',ZP+'effects/hurt*.ogg',-15,Z);many('Oyuncu/heal',ZP+'effects/medkit*.ogg',-17,Z);many('Oyuncu/pickup',ZP+'effects/ammo*.ogg',-17,Z);many('Oyuncu/gear_up',ZP+'effects/armor*.ogg',-18,Z);many('Oyuncu/shove',ZP+'effects/shove*.ogg',-13,Z,lo=30);many('Oyuncu/swing',ZP+'effects/swing*.ogg',-16,Z)
cr=[rd(f) for f in sorted(glob.glob(ML+'foley/creak-*.mp3'))];me=[rd(f) for f in sorted(glob.glob(ZP+'street/metal*.ogg'))];dc=[rd(f) for f in sorted(glob.glob(ML+'foley/door-close-*.mp3'))];do=[rd(f) for f in sorted(glob.glob(ML+'foley/door-open-*.mp3'))]
for i in(0,1): out(f'Ortam/door_open_{i+1}',norm(verb(add((0,-3,norm(do[i],-14)),(.06,-6,norm(speed(me[i],.7),-14)),(.2,0,norm(speed(cr[i],.7),-15))),1.1,.3),-13),f'molen:foley/door-open-{i+1}, creak-{i+1} (Kenney) + zombieplague:street/metal{i+1}');out(f'Ortam/door_close_{i+1}',norm(verb(add((0,-6,norm(speed(cr[i+1],.85),-15)),(.55,0,norm(speed(dc[i],.75),-12)),(.57,-2,norm(speed(me[i+2],.55),-12))),1.4,.4),-10),f'molen:foley/door-close-{i+1}, creak-{i+2} (Kenney) + zombieplague:street/metal{i+3}')
def loop(o,x,db,s,b=.6):
    n=int(b*SR);y=x[:-n].copy();w=np.sqrt(np.linspace(0,1,n))[:,None];y[:n]=y[:n]*w+x[-n:]*w[::-1];y=y*10**(db/20)/np.sqrt((y**2).mean());out(o,np.tanh(y),s)
loop('Ortam/loop_wind',rd(ZP+'effects/wind1.ogg',False),-22,'zombieplague:effects/wind1.ogg');loop('Ortam/loop_generator',rd(ML+'vehicle/engine-diesel.mp3'),-17,'molen:vehicle/engine-diesel.mp3')
fm=rd(ML+'aircraft/flaps-motor.mp3');hd=rd(ML+'vehicle/engine-diesel-heavy.mp3');k=min(len(speed(hd,.7)),SR*12);fm=np.tile(speed(fm,.45),(20,1))[:k];loop('Ortam/loop_elevator',add((0,0,norm(fm,-16)),(0,-3,norm(filt(speed(hd,.7)[:k],None,500),-16))),-17,'molen:aircraft/flaps-motor.mp3 + vehicle/engine-diesel-heavy.mp3')
loop('Patlama/loop_fuse',rd(ZP+'bloater/sizzle1.ogg'),-20,'zombieplague:bloater/sizzle1.ogg',.4)
R=[rd(f) for k in('alert','chase','die') for f in sorted(glob.glob(ZP+f'street/{k}*.ogg'))]+[rd(GS+f'opengameart/roar-{i}.mp3') for i in(1,2)]
for q in(1,2):
    l=[(abs(RN.normal(0,1.1)),RN.uniform(-9,0),np.stack([(z:=norm(speed(R[RN.integers(len(R))],RN.uniform(.72,1.05)),-16))[:,0]*np.cos(p:=RN.uniform(0,1.57)),z[:,0]*np.sin(p)],1)) for _ in range(34)];out(f'Zombi/horde_{q}',norm(fade(filt(verb(add(*l),3.2,.9,2200),90,3600),.05,1.0),-11),'zombieplague:street/alert,chase,die + game-sfx:opengameart/roar, kalabalik katmani')

FF='FreeFirearmsSFXLibrary/Master Tracks/Marvel Suppressed .22 Handgun/'
a0=rd(FF+'J_0.wav',False);a1=rd(FF+'J_1.wav',False)
def cuts(x,n=.02):
    m=np.abs(x).max(1);w=int(.05*SR);e=m[:len(m)//w*w].reshape(-1,w).max(1);r=[];last=-9
    for i in range(1,len(e)-1):
        if e[i]>.3*e.max() and i-last>20: j=i*w-w;k=j+int(np.argmax(m[j:j+3*w]>.35*m[j:j+3*w].max()));r.append(max(0,k-int(n*SR*.2)));last=i
    return r
c0=cuts(a0);c1=cuts(a1)
for i in range(1,9):
    x=add((0,0,norm(fade(a0[c0[i-1]:c0[i-1]+int(1.1*SR)],.0005,.4),-13)),(0,-5,norm(fade(a1[c1[i]:c1[i]+int(1.1*SR)],.0005,.4),-13)),(.001,-9,rd(f'new/Silah/pistol_mech_{(i-1)%6+1}.wav',False)))
    out(f'Silah/pistol_quiet_{i}',norm(filt(x,60),-17,-3),'freefirearms:Master Tracks/Marvel Suppressed .22 Handgun/J_0.wav+J_1.wav + shooter:weapons pistol mech',True)
print('kesim',len(c0),len(c1))
for f in('win','lose','tank_music'): shutil.copy(f'/home/claude/snd/muzik/{f}.ogg',OUT+'Muzik/') if os.makedirs(OUT+'Muzik',exist_ok=True) is None else 0;MAN.append((f'Muzik/{f}.ogg','EMBERDEAD icin uretildi (muzik)'))

def diff(x,d,hi):
    n=int(d*SR);t=np.arange(n)/n;ir=RN.normal(size=(n,2))*np.sin(np.pi*np.clip(t*1.0,0,1)**.45)[:,None]**2*np.exp(-2.2*t)[:,None];ir=filt(ir,None,hi);ir/=np.sqrt((ir**2).sum(0));x=np.repeat(x,2,1) if x.shape[1]==1 else x
    return np.stack([fftconvolve(x[:,c],ir[:,c]) for c in(0,1)],1)
for g,db in(('rifle',-13.),('pistol',-14.5),('shotgun',-11.5)):
    S0=[rd(f'new/Silah/{g}_far_{i}.ogg',False) for i in range(1,5)]+[rd(f'new/Silah/{g}_mid_{i}.ogg',False) for i in range(1,5)]
    for v in range(1,5):
        y=np.zeros((int(7.5*SR),2));T=np.array([.16,.31,.52,.83,1.22,1.74,2.4,3.2,4.1])*RN.uniform(.9,1.12,9);side=RN.choice([-1,1])
        for k,t in enumerate(T):
            x=norm(S0[(4+(v+k)%4) if k<3 else (v+k)%4][:int(1.6*SR)],-14);x=diff(x,.05+.16*k**.9,max(420,4200*.72**k));x=x/max(rms(x),1e-6)*10**(-14/20);x=x*10**((-2.6*k+RN.uniform(-1.8,1.8))/20);side=-side;p=(side*RN.uniform(.45,.9)*(1 if k<6 else .4)+1)*np.pi/4;x=x*[np.cos(p)*1.35,np.sin(p)*1.35];o=int(t*SR);n=min(len(x),len(y)-o);y[o:o+n]+=x[:n]*np.minimum(1,np.arange(n)/(SR*(.004+.02*k)))[:,None]
        t=np.arange(len(y))/SR;y*=(1+.28*np.sin(2*np.pi*(.75*t-.06*t*t)+v))[:,None];y=filt(y,55,6000);y*=np.clip((7.5-t)/3.2,0,1)[:,None]**1.5
        y=y*10**(db/20)/rms(y,.3);out(f'Silah/{g}_roll_{v}',np.tanh(y*1.1)/1.1,f'{S}:weapons {g} far+mid, vadi yankisi katmani')

def pk(*l): return norm(fade(add(*l),.002,.06),-13)
for i in range(1,5):
    sw=rd(f'new/Kesici/knife_swing_{i}.ogg');ht=rd(f'new/Kesici/knife_hit_{i}.ogg');sl=rd(f'game-sfx/public/sounds/rpg-audio/knifeSlice{"" if i%2 else "2"}.mp3');ch=rd(ML+'weapon/chop.mp3');fl=rd(ZP+f'street/flesh{i}.ogg')
    out(f'Kesici/blade_swing_{i}',norm(fade(add((0,0,norm(sw,-15)),(.02,-9,norm(speed(rd(ML+f'weapon/slash-{(i-1)%2+1}.mp3'),.9),-15)))),-16),'shooter:foley/knife_swing + molen:weapon/slash (Kenney)')
    out(f'Kesici/heavy_swing_{i}',norm(fade(filt(add((0,0,norm(speed(sw,.62),-14)),(.03,-5,norm(speed(rd(ZP+'effects/swing.ogg') if __import__('os').path.exists(ZP+'effects/swing.ogg') else sw,.7),-14))),40)),-14),'shooter:foley/knife_swing, agirlastirilmis')
    out(f'Kesici/blade_hit_{i}',pk((0,0,norm(ht,-13)),(0,-4,norm(speed(sl,.85+.06*i),-14)),(.015,-3,norm(speed(fl,.9),-13))),'shooter:foley/knife_hit + game-sfx:rpg-audio/knifeSlice (Kenney) + zombieplague:street/flesh')
    out(f'Kesici/axe_hit_{i}',norm(fade(add((0,0,norm(speed(ch,.62+.05*i),-12)),(0,-1,norm(speed(ht,.72),-13)),(.02,0,norm(speed(fl,.7),-12)))),-11),'molen:weapon/chop (Kenney) + shooter:foley/knife_hit + zombieplague:street/flesh')
for i in range(1,4): (out(f'Kesici/draw_blade_{i}',norm(fade(rd(f'game-sfx/public/sounds/rpg-audio/drawKnife{i}.mp3')),-19),f'game-sfx:rpg-audio/drawKnife{i}.mp3 (Kenney)'),out(f'Kesici/holster_blade_{i}',norm(fade(filt(speed(rd(f'game-sfx/public/sounds/rpg-audio/drawKnife{i}.mp3'),.86),90)),-23),f'game-sfx:rpg-audio/drawKnife{i}.mp3 (Kenney), pes'))
th=[(ML+'ambience/thunder.mp3',1),(GS+'opengameart/thunder-1.mp3',1),(ML+'ambience/thunder.mp3',.78),(GS+'opengameart/thunder-1.mp3',.8)]
for i,(f,sp) in enumerate(th,1):
    x=speed(rd(f,False),sp)[:int(14*SR)];out(f'Ortam/amb_thunder_{i}',norm(fade(x,.05,2.5),-14,-1),('molen:' if 'molen' in f else 'game-sfx:')+f.split('sounds/',1)[1])
for i in(1,2): out(f'Ortam/amb_wolf_{i}',norm(verb(fade(rd(GS+f'freesound/wolf_howl-{i}.mp3')),2.6,.5,2500),-18),f'game-sfx:freesound/wolf_howl-{i}.mp3')
for i in(1,2,3): out(f'Ortam/amb_owl_{i}',norm(fade(rd(GS+f'freesound/owl-{i}.mp3')),-20),f'game-sfx:freesound/owl-{i}.mp3')
json.dump(MAN,open('manifest.json','w'));print(len(MAN));import subprocess;print(subprocess.run(['du','-sh',OUT],capture_output=True,text=True).stdout)
