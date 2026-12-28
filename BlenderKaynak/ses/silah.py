import numpy as np,soundfile as sf,sys
from scipy.signal import resample_poly,butter,sosfilt,sosfiltfilt
from olc import hits,bands
SR=44100;R=np.random.default_rng(11);OUT='/home/claude/emberdead/Assets/Resources/Ses/Silah/'
C={}
def raw(n):
    if n not in C:
        x,sr=sf.read(f'ham/{n}.wav',always_2d=True)
        if x.shape[1]==1: x=np.repeat(x,2,1)
        x=x[:,:2];H=hits(x,sr);C[n]=[resample_poly(x[max(0,h-int(.004*sr)):h+int(1.2*sr)],147,int(147*sr/SR)) if sr!=SR else x[max(0,h-int(.004*sr)):h+int(1.2*sr)] for h in H if h+.25*sr<len(x)]
    return C[n]
def speed(x,k): t=np.arange(int(len(x)/k))*k;return np.stack([np.interp(t,np.arange(len(x)),x[:,c]) for c in(0,1)],1)
def f(x,lo=None,hi=None,o=2):
    if lo: x=sosfilt(butter(o,lo,'highpass',fs=SR,output='sos'),x,axis=0)
    if hi: x=sosfilt(butter(o,hi,'lowpass',fs=SR,output='sos'),x,axis=0)
    return x
def env(x,a,r):
    m=np.abs(x).max(1);o=np.zeros(len(m));e=0;ka=np.exp(-1/(a*SR));kr=np.exp(-1/(r*SR))
    for i,v in enumerate(m): k=ka if v>e else kr;e=k*e+(1-k)*v;o[i]=e
    return o
def lift(x,ratio,most):
    e=env(x,.0004,.018);p=e.max();g=np.minimum((e/p+1e-6)**(1/ratio-1),10**(most/20));g=sosfiltfilt(butter(1,60,'lowpass',fs=SR,output='sos'),g);return x/np.abs(x).max()*np.maximum(g,1)[:,None]
def thump(f0,f1,d,n):
    t=np.arange(n)/SR;ph=2*np.pi*np.cumsum(f1+(f0-f1)*np.exp(-t/.03))/SR;s=np.sin(ph)*np.exp(-t/(d*.45))*(1-np.exp(-t/.0012));z=f(R.normal(size=(n,1)),50,260)[:,0];z=z/np.abs(z).max()*np.exp(-t/(d*.8))*(1-np.exp(-t/.002));o=np.tanh(1.7*(.7*s+.75*z));return np.stack([o,o],1)
def pad(x,n): x=x[:n];return np.pad(x,((0,n-len(x)),(0,0)))
def tilt(x,g):
    F=np.fft.rfft(x,axis=0);q=np.fft.rfftfreq(len(x),1/SR);c=np.interp(np.log2(np.maximum(q,10)),np.log2([20,50,120,350,1000,2500,5000,9000,16000]),g);return np.fft.irfft(F*10**(c/20)[:,None],len(x),axis=0)
def db(k): return 10**(k/20)
def limit(x,top=.965):
    e=np.abs(x).max(1);w=int(.0015*SR);m=np.array([e[max(0,i-8):i+w].max() for i in range(len(e))]);g=np.minimum(1,top/np.maximum(m,1e-6));g=sosfiltfilt(butter(1,400,'lowpass',fs=SR,output='sos'),g);return np.clip(x*g[:,None],-top,top)
GUN={
 'pistol':dict(near=['A_41','A_42'],back=['A_35','A_36'],mech=('A_9',.050,-19),body=-6,th=(210,92,.055,-9.5),sp=(.86,.92),ratio=3.4,len=.55,eq=[-4,-1,4,-2,-1,2,4,4,2],lvl=-9.5),
 'rifle':dict(near=['D_31','D_32'],back=['D_27','D_29'],mech=('D_12',.045,-18),body=-5,th=(190,80,.07,-9),sp=(.84,.90),ratio=3.6,len=.60,eq=[-4,-1,4,-3,-1,3,6,6,3],lvl=-8.6),
 'shotgun':dict(near=['H_19','H_21','K_20','K_22'],back=['H_18','H_20','K_19','O_18'],mech=None,body=-4,th=(165,62,.10,-6.5),sp=(.78,.85),ratio=4.2,len=.85,eq=[-3,0,5,-3,-1,2,4,4,2],lvl=-7.4)}
def make(g,i):
    d=GUN[g];n=int(d['len']*SR);a=[s for k in d['near'] for s in raw(k)];b=[s for k in d['back'] for s in raw(k)]
    k=R.uniform(*d['sp']);x=pad(lift(speed(a[i%len(a)],k),d['ratio'],30),n);y=pad(lift(speed(b[i%len(b)],k*R.uniform(.97,1.03)),d['ratio']+.8,34),n)
    t=np.arange(n)/SR;z=(x+y*db(-3))*1.25;hp=f(z,3500);z=(z-hp)*np.minimum(1,np.exp(-(t-.085*d['len']/.55)/(.045*d['len']/.55)))[:,None]+hp*np.minimum(1,np.exp(-(t-.035*d['len']/.55)/(.04*d['len']/.55)))[:,None]
    o=z+pad(thump(*[v*R.uniform(.95,1.05) for v in d['th'][:2]],d['th'][2],n),n)*db(d['th'][3])
    q,_=sf.read(f'new/Silah/{g}_body_{i%8+1}.wav',always_2d=True);q=np.repeat(q,2,1)[:,:2] if q.shape[1]==1 else q;o+=pad(q/np.abs(q).max(),n)*db(d['body'])
    if d['mech']:
        s=raw(d['mech'][0]);s=s[i%len(s)];s=f(s/np.abs(s).max(),500);t=int(d['mech'][1]*R.uniform(.9,1.1)*SR);o[t:]+=pad(s,n)[:n-t]*db(d['mech'][2]+20*np.log10(4))
    o=tilt(o,d['eq']);o=f(o,28);o/=np.abs(o).max();o=.6*np.tanh(2.6*o)+.4*o
    t=np.arange(n)/SR;o*=np.minimum(1,np.exp(-(t-d['len']*.55)/(d['len']*.13)))[:,None]*np.clip((n-np.arange(n))/(.05*SR),0,1)[:,None]
    r=lambda z:20*np.log10(np.sqrt((z[:int(.12*SR)]**2).mean()));
    for _ in range(4): o=limit(o*db(d['lvl']-r(o)))
    return o
if __name__=='__main__':
    for g in GUN:
        for i in range(8):
            o=make(g,i);sf.write(OUT+f'{g}_shot_{i+1}.wav',o.astype('f4'),SR,subtype='PCM_16')
            if i<3:
                e=lambda a,b:round(20*np.log10(np.sqrt((o[int(a*SR):int(b*SR)]**2).mean())+1e-9));print(g,i,[e(a,b) for a,b in((0,.02),(.02,.06),(.06,.15),(.15,.3),(.3,.5))],bands(o,SR),'uyum',[round(float(np.abs(o[:,c]).max()),2) for c in(0,1)])
