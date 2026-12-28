import numpy as np
from scipy.signal import butter,sosfilt,lfilter,fftconvolve
from scipy.io import wavfile
SR=32000;R=np.random.default_rng(7);O='/home/claude/out/audio/'
T=lambda d:np.arange(int(d*SR))/SR
nz=lambda d:R.normal(size=int(d*SR))
def f(x,lo=None,hi=None,o=2):
    if lo: x=sosfilt(butter(o,lo/(SR/2),'high',output='sos'),x)
    if hi: x=sosfilt(butter(o,min(hi/(SR/2),.99),'low',output='sos'),x)
    return x
def ir(d,hi=5000,pre=.0): t=T(d);r=nz(d)*np.exp(-t*6.9/d);r=f(r,120,hi);r/=np.sqrt((r**2).sum());return r
def rev(x,d,w,hi=4500):
    y=fftconvolve(x,ir(d,hi));y*=np.abs(x).max()/max(np.abs(y).max(),1e-9);x=np.pad(x,(0,len(y)-len(x)));return x+y*w
def pad(x,d): return np.pad(x,(0,max(0,int(d*SR)-len(x))))
def mixa(*l): n=max(map(len,l));return sum(np.pad(a,(0,n-len(a))) for a in l)
def at(x,s): return np.pad(x,(int(s*SR),0))
def save(n,x,g=.9,loop=False,fade=.02):
    x=np.asarray(x,'f8');x=x-x.mean()
    if loop: k=int(1.0*SR);w=np.linspace(0,1,k);y=x[:-k].copy();y[:k]=y[:k]*np.sqrt(w)+x[-k:]*np.sqrt(1-w);x=y
    else: k=int(fade*SR);x[-k:]*=np.linspace(1,0,k)
    x=x/np.abs(x).max()*g;wavfile.write(O+n+'.wav',SR,(x*32767).astype('i2'))
def shot(crack,body,lowf,tail,d=1.4,drive=3):
    t=T(d);c=f(nz(d),1200)*np.exp(-t*crack);b=f(nz(d),150,2600)*np.exp(-t*body);l=np.sin(2*np.pi*(lowf*t+lowf*1.6*(1-np.exp(-t*30))/30))*np.exp(-t*14);m=np.exp(-t*900)*nz(d);x=np.tanh((c*1.0+b*1.6+l*2.4+m*1.5)*drive);return rev(x,tail,.45,3200)
save('pistol',shot(70,38,95,1.1));save('shotgun',shot(38,17,58,1.6,1.8,4.5));save('rifle',shot(85,34,105,1.2,1.2,3.6))
def click(fr,d=.06,k=90): t=T(d);return (f(nz(d),900,9000)*.8+sum(np.sin(2*np.pi*q*t+R.uniform(0,6))*.35 for q in fr))*np.exp(-t*k)
save('empty',click((2100,3400),.05,140),.5);save('mag_out',mixa(click((900,1900)),at(f(nz(.16),1500,6000)*np.hanning(int(.16*SR))*.25,.04)),.6);save('mag_in',mixa(click((700,1500,2600),.09,60)*1.2,at(click((1800,3100)),.13)),.7);save('pump',mixa(f(nz(.1),900,5000)*np.hanning(int(.1*SR))*.5,at(click((800,1700),.08),.09),at(f(nz(.1),900,5000)*np.hanning(int(.1*SR))*.4,.19),at(click((1100,2300),.08),.28)*1.2),.7);save('shell',mixa(click((1500,2600),.05),at(click((900,1400),.06),.06)),.55)
t=T(.32);save('shove',f(nz(.32),200,1800)*np.sin(np.pi*t/.32)**2,.6)
for i in range(4):
    d=.22;t=T(d);save(f'step{i}',mixa(f(nz(d),60,300)*np.exp(-t*45)*2.2,at(f(nz(d),700,4200)*np.exp(-t*38)*(R.random(len(t))>.6)*.8,.012*i/3+.01)),.5)
for i in range(3):
    d=.3;t=T(d);save(f'flesh{i}',mixa(np.sin(2*np.pi*(85-14*i)*t*np.exp(-t*3))*np.exp(-t*26)*1.6,f(nz(d),250,1500+300*i)*np.exp(-t*30),at(f(nz(.2),500,3200)*np.exp(-T(.2)*30)*(R.random(int(.2*SR))>.75)*1.2,.03)),.7)
save('headshot',mixa(np.sin(2*np.pi*70*T(.35))*np.exp(-T(.35)*22)*1.5,f(nz(.35),900,6000)*np.exp(-T(.35)*48)*1.3,at(f(nz(.3),300,2400)*np.exp(-T(.3)*16)*(R.random(int(.3*SR))>.8)*1.3,.03)),.8)
def voice(d,f0,form,ts,bre=.35,rough=.5,vib=5):
    n=int(d*SR);t=np.arange(n)/SR;k=np.interp(t/d,np.linspace(0,1,len(f0)),f0);j=np.cumsum(R.normal(size=n));j-=np.linspace(j[0],j[-1],n);j=f(j,.5,18);j/=np.abs(j).max()+1e-9
    k=k*(1+.12*rough*j+.02*np.sin(2*np.pi*vib*t));ph=np.cumsum(k)/SR;s=2*(ph%1)-1;s=s-.6*(2*((ph*.5)%1)-1)*rough;am=1-rough*.55*(np.sin(2*np.pi*np.cumsum(k*.0+28+9*j)/SR)>.2);src=s*am+nz(d)*bre;src=f(src,60)
    o=np.zeros(n);H=int(.02*SR);
    for (fa,fb,bw,g) in form:
        y=np.zeros(n);zi=np.zeros(2);
        for a in range(0,n,H):
            fr=fa+(fb-fa)*a/n;r=np.exp(-np.pi*bw/SR);A=[1,-2*r*np.cos(2*np.pi*fr/SR),r*r];y[a:a+H],zi=lfilter([1-r],A,src[a:a+H],zi=zi)
        o+=y*g/max(np.abs(y).max(),1e-9)
    e=np.interp(t/d,*zip(*ts));return np.tanh(o*e*1.6)
E1=[(0,0),(.12,1),(.55,.8),(1,0)]
for i in range(6):
    b=R.uniform(75,125);d=R.uniform(.9,1.7);save(f'groan{i}',rev(voice(d,[b,b*R.uniform(1.1,1.5),b*.8],[(R.uniform(450,700),R.uniform(350,600),110,1),(R.uniform(900,1300),R.uniform(800,1200),160,.6),(2400,2300,260,.25)],E1,.45,.8),.5,.15),.7)
for i in range(5):
    b=R.uniform(150,240);d=R.uniform(.55,1.0);save(f'rage{i}',rev(voice(d,[b,b*1.6,b*1.2],[(700,900,130,1),(1400,1700,200,.8),(2800,3000,300,.4)],[(0,0),(.06,1),(.6,.9),(1,0)],.55,.95),.6,.18),.8)
for i in range(3): b=R.uniform(110,170);save(f'die{i}',rev(voice(.9,[b*1.5,b,b*.5],[(700,400,130,1),(1300,900,200,.6)],[(0,0),(.05,1),(.4,.6),(1,0)],.6,.9),.4,.15),.7)
x=voice(2.6,[520,980,1150,1080,900],[(1100,1300,150,1),(2300,2700,260,.8),(3600,3900,400,.5)],[(0,0),(.12,.8),(.3,1),(.8,.95),(1,0)],.4,.55,11);save('scream',rev(np.tanh(2*(x+.6*voice(2.6,[510,960,1190,1040,860],[(1200,1500,200,1),(3100,3300,300,.8)],[(0,0),(.12,.8),(.3,1),(.8,.95),(1,0)],.6,.9,7))),1.8,.5),.95)
save('ciglik_cry',rev(voice(3.2,[330,300,360,310,280],[(500,600,90,1),(1300,1200,150,.5)],[(0,0),(.1,.5),(.25,.15),(.4,.6),(.55,.1),(.75,.5),(1,0)],.5,.2,6),2,.6),.6)
for i in range(2): save(f'kazici{i}',rev(np.tanh(2.5*(voice(2.4,[62,88+i*9,52],[(300,420,80,1),(700,820,120,.7),(1700,1600,260,.3)],[(0,0),(.1,1),(.7,.9),(1,0)],.6,1.0)+.6*f(nz(2.4),40,180)*np.interp(T(2.4),[0,.3,1.8,2.4],[0,.4,.3,0]))),1.4,.4),.95)
save('ciger_wheeze',mixa(f(nz(2.2),500,2600)*np.sin(np.pi*T(2.2)/2.2)**1.5*(1+.5*np.sin(2*np.pi*23*T(2.2)))*.6,voice(2.2,[70,60,75],[(400,350,100,1),(900,800,160,.5)],[(0,0),(.3,.7),(1,0)],.9,1)),.75)
d=2.8;t=T(d);save('explosion',rev(np.tanh(4*(f(nz(d),25,900)*np.exp(-t*4.2)*2+np.sin(2*np.pi*(38*t+60*(1-np.exp(-t*9))/9))*np.exp(-t*3.4)*2+f(nz(d),1500)*np.exp(-t*24))),2.2,.4,1800),.98,fade=.5)
t=T(.07);save('beep',np.sin(2*np.pi*2350*t)*np.minimum(1,(.07-t)*200),.5);save('fuse',f(nz(3),2500)*(.6+.4*(R.random(int(3*SR))>.97)),.4,loop=True)
save('pickup',mixa(click((600,1200),.08,50),at(f(nz(.18),700,3500)*np.hanning(int(.18*SR))*.5,.03)),.6);save('heal',mixa(*[at(f(nz(.35),1200,7000)*np.hanning(int(.35*SR))*(R.random(int(.35*SR))>.5),s) for s in(.0,.7,1.4,2.2,2.9)]),.5)
t=T(1.0);h=lambda s:np.sin(2*np.pi*(48+18*np.exp(-s*25))*s)*np.exp(-s*16);save('heart',mixa(h(T(.4)),at(h(T(.4))*.7,.27),np.zeros(int(1.0*SR))),.9)
t=T(1.6);save('door',rev(mixa(np.sin(2*np.pi*np.cumsum(260+130*np.sin(t*2.6)+40*R.normal(size=len(t)))/SR)*np.sin(np.pi*t/1.6)*.35*(1+.6*np.sin(2*np.pi*31*t)),at(click((180,410,760),.4,14)*2,1.35)),.9,.4),.7)
def wind(d,a,b,s): t=T(d);l=f(np.r_[nz(d)],.05,.35);l=(l-l.min())/np.ptp(l);return f(nz(d),a,b)*(.25+l)*s
d=24;t=T(d);dr=sum(np.sin(2*np.pi*q*t+3*np.sin(2*np.pi*.04*t*(i+1))) *.2*(.6+.4*np.sin(2*np.pi*.05*t+i)) for i,q in enumerate((41,61.5,82.6,87.2)));save('ambience',mixa(wind(d,80,420,2.2),wind(d,500,1700,.7),dr*.8),.6,loop=True)
d=9;t=T(d);save('generator',f(np.sign(np.sin(2*np.pi*27*t))*.6+nz(d)*.5,30,700)*(1+.4*np.sin(2*np.pi*13.5*t)),.6,loop=True);save('elevator',mixa(f(nz(d),60,500)*.7,np.sin(2*np.pi*58*t)*.6,np.sin(2*np.pi*117*t+np.sin(2*np.pi*3*t))*.3,f(nz(d),2000,5000)*(np.sin(2*np.pi*3.1*t)>.96)*.8),.7,loop=True)
def bow(fr,d,a,sw): t=T(d);v=1+.006*np.sin(2*np.pi*5.4*t+R.uniform(0,6));p=np.cumsum(fr*v*(1+sw*t/d))/SR;return f(sum(np.sin(2*np.pi*p*k)/k**1.1 for k in range(1,14))+.15*nz(d),80,3600)*np.interp(t/d,[0,a,.8,1],[0,1,.8,0])
save('horde',rev(mixa(*[bow(q,3.4,.25,.09) for q in(196,207.6,220,293.7,311)],at(np.tanh(3*h(T(.8))),.0)*7,at(np.tanh(3*h(T(.8))),1.1)*7),2.2,.5),.9);save('tension',rev(mixa(*[bow(q,6,.5,.02) for q in(98,103.8,146.8)]),2.5,.5),.6)
def drum(fq,k,d=.6): t=T(d);return np.sin(2*np.pi*(fq*t+fq*.9*(1-np.exp(-t*28))/28))*np.exp(-t*k)+f(nz(d),200,1800)*np.exp(-t*50)*.3
b=60/132;x=np.zeros(int(b*16*SR));
for i in range(32):
    p=int(i*b/2*SR);g=1 if i%8 in(0,3,6) else (.35 if i%2 else .5);q=drum(52 if i%8 in(0,3,6) else 92,9 if i%8 in(0,3,6) else 18)*g;e=min(len(x),p+len(q));x[p:e]+=q[:e-p]
y=mixa(*[bow(q,b*16,.05,.03) for q in(73.4,77.8,110)])[:len(x)];x=np.tanh(1.6*(x+.22*y));wavfile.write(O+'tank_music.wav',SR,(x/np.abs(x).max()*.8*32767).astype('i2'))
save('win',rev(mixa(*[at(bow(q,4.5,.3,0),i*.35) for i,q in enumerate((146.8,220,277.2,293.7,440))]),2.5,.5),.7);save('lose',rev(mixa(*[bow(q,5,.1,-.12) for q in(110,116.5,164.8,174.6)],np.pad(np.tanh(3*h(T(.8)))*6,(0,1))),2.5,.5),.8)
save('ui',click((1200,2400),.05,120),.4);save('hurt',mixa(f(nz(.18),120,900)*np.exp(-T(.18)*28)*2,voice(.3,[190,160],[(600,500,120,1),(1200,1100,180,.5)],[(0,0),(.1,.8),(1,0)],.5,.3)*.6),.6);save('glass',mixa(*[at(click((R.uniform(2500,7000),R.uniform(3000,8000)),.25,28),R.uniform(0,.3)) for _ in range(14)]),.6)
