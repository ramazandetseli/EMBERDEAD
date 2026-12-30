from yap import *
import glob
def ld(f): x,sr=sf.read(f,always_2d=True);x=np.repeat(x,2,1)[:,:2] if x.shape[1]==1 else x[:,:2];return resample_poly(x,SR,sr,axis=0) if sr!=SR else x
x=ld('ek/flamethrower-fire.wav');x=x/np.abs(x).max();x=x+lp(x,160)*1.2;w('loop_alev.ogg',x/np.abs(x).max()*.85)
x=ld('ek/flamethrower-light.wav');w('alev_ates_1.ogg',x/np.abs(x).max()*.9)
print({f:round(sf.info(f).duration,2) for f in glob.glob('ek/minigun*')})
