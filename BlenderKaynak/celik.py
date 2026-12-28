from texlib import *
n=512;y,x=np.mgrid[0:n,0:n].astype('f4')/n;p=np.dstack([x,y,x*0])
br=fbm(p*np.array([4,40,1],'f4'),1,3,seed=3);st=fbm(p,5,5,seed=4);bl=ss(.12,.3,fbm(p,3.2,5,seed=8));sc=ss(.36,.4,fbm(p*np.array([2,30,1],'f4'),2,3,seed=11))
c=np.full((n,n,3),[.56,.57,.58],'f4')*(1+.16*br)[...,None];c=mix(c,[.33,.27,.21],ss(.18,.42,st)*.6);c=mix(c,[.17,.012,.01],bl*.9);c=mix(c,[.75,.76,.77],sc*.4)
saveset('/home/claude/out/env/celik',np.clip(c,0,1).astype('f4'),nrm((br*.25+st*.5-sc*.3).astype('f4'),.35,False),np.clip(1-bl*.9-ss(.2,.45,st)*.5,0,1).astype('f4'),np.ones((n,n),'f4')*.95,np.clip(.66+.14*br-ss(.18,.42,st)*.3+bl*.12,.1,.92).astype('f4'))
