from prevm import *
bl.reset();out=sys.argv[1];n=sys.argv[3:];sp=float(sys.argv[2]);nc=math.ceil(math.sqrt(len(n)*1.8))
for i,k in enumerate(n):
    o,b=place(k);o.location=((i%nc-(nc-1)/2)*sp,(i//nc)*sp,0)
r=math.ceil(len(n)/nc);bl.mesh('fl',np.array([[-90,-.01,-90],[90,-.01,-90],[90,-.01,90],[-90,-.01,90]]),np.array([[0,3,2,1]]),[[[0,0],[0,40],[40,40],[40,0]]],[getmat('concrete')],[0])
s=bl.light('SUN',(0,0,9),2.5,(1,.95,.88),rot=(.75,.25,.4));W=nc*sp
bl.cam((W*.1,-W*.85-sp*.3,W*.5),(0,(r-1)*sp*.42,sp*.18),44);t=time.time();bl.render(out,1500,900,16,(.35,.42,.52),.7);print('T',time.time()-t)
