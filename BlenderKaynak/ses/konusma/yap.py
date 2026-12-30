import numpy as np,soundfile as sf,os,subprocess,sys
from scipy.signal import butter,sosfilt,resample_poly
SR=44100;O='/home/claude/work/EMBERDEAD/Assets/Resources/Ses/';R=np.random.default_rng(3)
D={'A':'1911','D':'AR-15','W':'Tikka','N':'Mossberg','H':None}
os.makedirs('ham',exist_ok=True)
L=[l.strip() for l in open('liste.txt')]
def raw(n):
    f=f'ham/{n}.wav'
    if not os.path.exists(f):
        p=next(l for l in L if l.endswith(f'/{n}.wav') and 'Master' in l);open(f,'wb').write(subprocess.run(['git','-C','fire','show','HEAD:'+p],capture_output=True).stdout)
    x,sr=sf.read(f,always_2d=True);x=x[:,:2] if x.shape[1]>1 else np.repeat(x,2,1)
    return resample_poly(x,SR,sr,axis=0) if sr!=SR else x
def hits(x,gap=.35,rel=.35):
    e=np.abs(x).max(1);T=e.max()*rel;i=0;h=[]
    while i<len(e):
        w=np.argmax(e[i:]>T)
        if e[i+w]<=T: break
        h.append(i+w);i+=w+int(gap*SR)
    return h
def hp(x,f,o=2): return sosfilt(butter(o,f,'highpass',fs=SR,output='sos'),x,axis=0)
def lp(x,f,o=2): return sosfilt(butter(o,f,'lowpass',fs=SR,output='sos'),x,axis=0)
def cut(n,l,pre=.004,k=None):
    x=raw(n);H=hits(x);H=[h for h in H if h+int(.3*SR)<len(x)];h=H[(k or 0)%len(H)];y=x[max(0,h-int(pre*SR)):h+int(l*SR)];return np.pad(y,((0,int((pre+l)*SR)-len(y)),(0,0))) if len(y)<int((pre+l)*SR) else y
def fin(o,peak=.97,dr=1.6,fade=.35):
    # hafif doygunluk: yakındaki silahın kulağı dolduran hali, ama doğal kuyruk kalıyor
    o=hp(o,32);o/=np.abs(o).max();e=np.abs(o).max(1);w=int(.004*SR);env=np.convolve(e,np.ones(w)/w,'same');g=1/np.maximum(env,.06)**(1-1/dr);g=np.convolve(g/g[:int(.02*SR)].mean(),np.ones(w*3)/(w*3),'same');o=o*np.clip(g,.5,4)[:,None]
    o/=np.abs(o).max();o=np.tanh(1.5*o)/np.tanh(1.5);n=len(o);f=int(fade*SR);o[-f:]*=np.linspace(1,0,f)[:,None]**2;return o*peak
def w(n,x,d='Silah'): x=x.astype('f4');sf.write(O+d+'/'+n,x,SR,format='OGG' if n.endswith('ogg') else None,subtype='VORBIS' if n.endswith('ogg') else 'PCM_16')
def gun(g,near,back,l,sub,n=8):
    for i in range(n):
        a=cut(near[i%len(near)],l,k=i//len(near));b=cut(back[i%len(back)],l,k=i//len(back));a=a/np.abs(a).max();b=b/np.abs(b).max();o=a+b*.45
        t=np.arange(len(o))/SR;th=np.sin(2*np.pi*(sub*t+ (110-sub)*.03*(1-np.exp(-t/.03))))*np.exp(-t/.07)*(1-np.exp(-t/.002));o=o+th[:,None]*.38
        k=R.uniform(.985,1.015);q=np.arange(int(len(o)/k))*k;o=np.stack([np.interp(q,np.arange(len(o)),o[:,c]) for c in(0,1)],1);w(f'{g}_shot_{i+1}.{EXT[g]}',fin(o))
import glob
EXT={g:(os.path.basename(glob.glob(O+f'Silah/{g}_shot_1.*')[0]).split('.')[-1] if glob.glob(O+f'Silah/{g}_shot_1.*') else 'ogg') for g in('pistol','rifle','shotgun','av')}
if __name__=='__main__':
    print(EXT);gun('pistol',['A_41','A_42'],['A_35','A_36'],.75,58);gun('rifle',['D_31','D_32'],['D_27','D_29'],.8,52);gun('shotgun',['H_19','H_21','K_20','K_22'],['H_18','H_20','K_19','O_18'],1.1,42);gun('av',['W_27','W_29'],['W_26','W_28'],1.7,40,4)
    for i,n in enumerate(('W_22','W_24')): w(f'av_mid_{i+1}.ogg',fin(cut(n,1.8),.9,1.3))
    for i,n in enumerate(('W_23','W_25')): w(f'av_far_{i+1}.ogg',fin(cut(n,2.2),.9,1.2))
    for nm,ns in dict(av_bolt_back=('W_7','W_8','W_9'),av_bolt_fwd=('W_10','W_11','W_12'),av_shell=('W_21',),av_dry=('W_13',)).items():
        for i,n in enumerate(ns):
            x=raw(n);h=hits(x,rel=.2)[0];y=x[max(0,h-int(.05*SR)):h+int(.5*SR)];y=hp(y,90);y/=np.abs(y).max();f=int(.06*SR);y[-f:]*=np.linspace(1,0,f)[:,None];w(f'{nm}_{i+1}.ogg',y*.8)
    # alev: gerçek ateş kaydı, alçaltılıp basınç uğultusuyla
    x,sr=sf.read('ek/campfire.mp3',always_2d=True);x=np.repeat(x,2,1)[:,:2] if x.shape[1]==1 else x;x=resample_poly(x,SR,sr,axis=0)[:SR*8]
    def spd(x,k): q=np.arange(int(len(x)/k))*k;return np.stack([np.interp(q,np.arange(len(x)),x[:,c]) for c in(0,1)],1)
    a=spd(x,.55)[:SR*6];a/=np.abs(a).max();b=R.normal(size=(len(a)+SR,2));b=lp(hp(b,70),900,1);b/=np.abs(b).max();m=np.interp(np.arange(len(a)),np.arange(0,len(a)+2000,2000),.75+.25*R.random(len(a)//2000+2));o=b[:len(a)]*m[:,None]*.9+hp(a,300)*.8
    f=SR//2;o[:f]=o[:f]*np.linspace(0,1,f)[:,None]+o[-f:]*np.linspace(1,0,f)[:,None];o=o[:-f];w('loop_alev.ogg',o/np.abs(o).max()*.8)
