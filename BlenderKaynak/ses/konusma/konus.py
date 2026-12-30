import numpy as np,soundfile as sf,os,sys
from scipy.signal import resample_poly,butter,sosfilt,fftconvolve
P='/home/claude/ses/vits-piper-';R='/home/claude/work/EMBERDEAD/Assets/Resources/';K=R+'Ses/Konusma/';Z=R+'Ses/Zombi/';os.makedirs(K,exist_ok=True)
M={}
def tts(v):
    from piper import PiperVoice
    if v not in M: M[v]=PiperVoice.load(f'{P}{v}/{v}.onnx',config_path=f'{P}{v}/{v}.onnx.json')
    return M[v]
def say(v,t,sp=1.):
    from piper import SynthesisConfig
    m=tts(v);c=[a.audio_float_array for a in m.synthesize(t,SynthesisConfig(length_scale=1/sp,noise_scale=.7,noise_w_scale=.85))];g=np.zeros(int(.12*m.config.sample_rate));return np.concatenate(sum([[q,g] for q in c],[])).astype('f8'),m.config.sample_rate
def rs(x,k): q=np.arange(int(len(x)/k))*k;return np.interp(q,np.arange(len(x)),x)          # hız+perde
def f(x,sr,lo=None,hi=None,o=2):
    if lo: x=sosfilt(butter(o,lo,'highpass',fs=sr,output='sos'),x)
    if hi: x=sosfilt(butter(o,hi,'lowpass',fs=sr,output='sos'),x)
    return x
def out(p,x,sr):
    i=np.where(np.abs(x)>.012*np.abs(x).max())[0];x=x[max(0,i[0]-400):i[-1]+1500];x=f(x,sr,75);e=np.sqrt((x**2).mean());x=np.tanh(x/e*.16*1.5)/1.5*1.3;x/=max(1,np.abs(x).max()/.95);sf.write(p,x.astype('f4'),sr,format='OGG',subtype='VORBIS')
# kim: (ses, perde, konuşma hızı)
V=dict(tr=dict(wade=('tr_TR-fahrettin-medium',1.,1.08),hank=('tr_TR-fahrettin-medium',.86,1.12),eli=('tr_TR-fettah-medium',1.05,1.),june=('tr_TR-fettah-medium',1.33,.86)),en=dict(wade=('en_US-joe-medium',1.,1.05),hank=('en_US-norman-medium',.92,1.1),eli=('en_US-bryce-medium',1.04,1.),june=('en_US-ljspeech-high',1.08,1.02)))
def line(who,lang,t,p):
    v,k,sp=V[lang][who];x,sr=say(v,t.replace('...',', ').replace('…',', '),sp);out(p,rs(x,k),sr)
def rows(n,c): return [q for q in ([a.strip() for a in l.strip().split('|')] for l in open(R+'Metin/'+n,encoding='utf-8-sig') if l.strip() and l[0]!='#') if len(q)==c]
if __name__=='__main__':
    n={};N=0
    for a,b,tr,en in rows('replikler.txt',4):
        k=f'{a}_{b}';c=chr(97+n.get(k,0));n[k]=n.get(k,0)+1
        line(a,'tr',tr,f'{K}tr_{k}_{c}.ogg');line(a,'en',en,f'{K}en_{k}_{c}.ogg');N+=2
    n={}
    for a,b,tr,en in rows('hikaye.txt',4):
        c=chr(97+n.get(a,0));n[a]=n.get(a,0)+1
        line(b,'tr',tr,f'{K}tr_hikaye_{a}_{c}.ogg');line(b,'en',en,f'{K}en_hikaye_{a}_{c}.ogg');N+=2
    r=np.random.default_rng(5);gr=[q for q in os.listdir(Z) if q.startswith(('z_roam','z_breath'))]
    for i,(tr,en) in enumerate(rows('zombi.txt',2)):
        for lang,t in(('tr',tr),('en',en)):
            v=(['tr_TR-fettah-medium','tr_TR-fahrettin-medium'] if lang=='tr' else ['en_US-norman-medium','en_US-bryce-medium'])[i%2];x,sr=say(v,t.replace('...',', , '),.78);x=rs(x,.8+.1*r.random());x/=np.abs(x).max();tt=np.arange(len(x))/sr
            low=rs(np.repeat(x,1),1.);d=np.zeros(len(x)+int(.03*sr));d[:len(x)]+=x;d[int(.013*sr):int(.013*sr)+len(x)]+=x*.5;x=d[:len(x)]
            jit=np.cumsum(r.normal(size=len(x)))/sr;am=.62+.38*np.sign(np.sin(2*np.pi*(31*tt+.5*np.interp(tt,np.arange(0,tt[-1]+.1,.05),r.random(int(tt[-1]/.05)+4)[:len(np.arange(0,tt[-1]+.1,.05))]))));am=f(am,sr,None,240,1)
            x=np.tanh(3.4*x*am);nz=f(r.normal(size=len(x)),sr,700,3200);env=f(np.abs(x),sr,None,12,1);x=f(x,sr,90,3400)+nz*env*.35
            g,gs=sf.read(Z+gr[int(r.integers(len(gr)))]);g=g if g.ndim==1 else g[:,0];g=resample_poly(g,sr,gs);g=g/np.abs(g).max();y=np.zeros(max(len(x)+sr//3,len(x)));y[:len(x)]=x/np.abs(x).max();m=min(len(g),len(y));y[:m]+=g[:m]*.38
            ir=r.normal(size=int(.35*sr))*np.exp(-np.arange(int(.35*sr))/(.07*sr));y=y+.12*f(fftconvolve(y,ir)[:len(y)],sr,200,2500)/8
            out(f'{Z}{lang}_zsoz_{chr(97+i)}.ogg',y,sr);N+=1
    print('TAMAM',N)
