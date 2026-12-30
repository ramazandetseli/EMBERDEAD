from yap import *
import konus as K_
from konus import *
x,sr=sf.read('ek/campfire.mp3',always_2d=True);x=np.repeat(x,2,1)[:,:2] if x.shape[1]==1 else x;x=resample_poly(x,44100,sr,axis=0)[:44100*9];g=22050;x[:g]=x[:g]*np.linspace(0,1,g)[:,None]+x[-g:]*np.linspace(1,0,g)[:,None];x=x[:-g];w('loop_ates.ogg',x/np.abs(x).max()*.8,'Ortam')
OR=R+'Ses/Ortam/' if isinstance(R,str) else None
O2='/home/claude/work/EMBERDEAD/Assets/Resources/Ses/Ortam/'
for i,(tr,en) in enumerate(K_.rows('anons.txt',2)):
    for lang,t in(('tr',tr),('en',en)):
        v,k,sp=('tr_TR-fettah-medium',1.3,.84) if lang=='tr' else ('en_US-ljspeech-high',1.,.92)
        y,sr=K_.say(v,t,sp);y=K_.rs(y,k);y/=np.abs(y).max();y=K_.f(np.tanh(3*K_.f(y,sr,420,3000,3)),sr,350,3200);tt=np.arange(len(y))/sr;y*=1-.55*(np.sin(2*np.pi*.7*tt)>.93);y=np.r_[y,np.zeros(sr*2)]
        ir=np.random.default_rng(1).normal(size=int(1.6*sr))*np.exp(-np.arange(int(1.6*sr))/(.35*sr));z=K_.fftconvolve(y,ir)[:len(y)];y=y*.7+z/np.abs(z).max()*.5
        ch=np.concatenate([np.sin(2*np.pi*q*np.arange(int(.42*sr))/sr)*np.exp(-np.arange(int(.42*sr))/(.16*sr)) for q in(659,523,392)]);ch=np.r_[ch,np.zeros(sr//4)]*.35;K_.out(f'{O2}{lang}_anons_{chr(97+i)}.ogg',np.r_[ch,y],sr)
n={}
for a,b,tr,en in K_.rows('hikaye.txt',4):
    c=chr(97+n.get(a,0));n[a]=n.get(a,0)+1
    if a in('avm','ustkat','tunel'): K_.line(b,'tr',tr,f'{K_.K}tr_hikaye_{a}_{c}.ogg');K_.line(b,'en',en,f'{K_.K}en_hikaye_{a}_{c}.ogg')
print('TAMAM')
