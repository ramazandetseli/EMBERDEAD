import soundfile as sf,numpy as np,glob,sys
def hits(x,sr,th=.3,gap=.5):
    m=np.abs(x).max(1);k=int(.004*sr);m=m[:len(m)//k*k].reshape(-1,k).max(1);o=[];last=-9e9
    for i in np.where(m>m.max()*th)[0]:
        if (i-last)*k/sr>gap: o.append(i*k)
        last=i
    return o
def bands(x,sr):
    F=np.abs(np.fft.rfft(x*np.linspace(1,0,len(x))[:,None],axis=0)).max(1)**2;f=np.fft.rfftfreq(len(x),1/sr);b=np.array([F[(f>=a)&(f<c)].sum() for a,c in((20,80),(80,200),(200,800),(800,3000),(3000,8000),(8000,20000))]);return (10*np.log10(b/b.sum()+1e-9)).round().astype(int)
if __name__=='__main__':
    for p in sys.argv[1:]:
        x,sr=sf.read(p,always_2d=True);H=hits(x,sr);m=np.abs(x).max(1)
        for i in H[:4]:
            i=max(0,i-int(.002*sr));e=lambda a,b:(lambda q:round(20*np.log10(np.sqrt((q**2).mean())+1e-9)) if len(q) else -99)(x[i+int(a*sr):i+int(b*sr)]);s=x[i:i+int(.5*sr)]
            print(p.split('/')[-1],sr,x.shape[1],'dur%.1f'%(len(x)/sr),'t%.2f'%(i/sr),'pk%.2f'%np.abs(s).max(),'clip%d'%(np.abs(s)>.985*m.max()).sum(),[e(a,b) for a,b in((0,.02),(.02,.06),(.06,.15),(.15,.4),(.4,.9),(.9,1.6))],bands(s,sr))
