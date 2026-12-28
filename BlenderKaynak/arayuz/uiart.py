import numpy as np,cv2,os
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R=np.random.default_rng(7);O='/home/claude/emberdead/Assets/Resources/Ui/';W='/home/claude/emberdead/Assets/Resources/Duvar/';F='/home/claude/fonts/';os.makedirs(W,exist_ok=True)
def noise(h,w,sx,sy,o=4):
    a=np.zeros((h,w),'f4');k=1
    for i in range(o): a+=cv2.resize(R.normal(size=(max(2,int(h/sy*2**i)+2),max(2,int(w/sx*2**i)+2))).astype('f4'),(w,h),interpolation=cv2.INTER_CUBIC)*k;k*=.55
    return a/a.std()
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def save(p,rgb,al): im=np.dstack([np.clip(rgb,0,1)*255,np.clip(al,0,1)*255]).astype('u1');Image.fromarray(im).save(p)
def tape(n,w,h):
    y,x=np.mgrid[0:h,0:w].astype('f4');e=np.interp(np.arange(h),np.linspace(0,h,13),R.uniform(0,9,13));f=np.interp(np.arange(h),np.linspace(0,h,15),R.uniform(0,10,15));jag=R.uniform(0,2,h)
    al=ss(0,1.5,x-(e+jag)[:,None])*ss(0,1.5,(w-1-x)-(f+jag[::-1])[:,None])*ss(1,2.2,y)*ss(1,2.2,h-1-y);cr=noise(h,w,7,60,3);fi=noise(h,w,90,3,3);d=noise(h,w,70,40,4)
    v=.80+.022*cr+.02*fi-.05*ss(.4,2,d);wr=np.zeros((h,w),'f4')
    for _ in range(4): p=R.uniform(.1,.9)*w;s=R.uniform(-.35,.35);wr+=np.exp(-((x-p-s*y)/1.3)**2)*R.uniform(-.09,.07)
    v+=wr;rgb=np.dstack([v*1.0,v*.945,v*.80]);save(O+n+'.png',rgb,al*(.955+.02*fi))
for i in range(4): tape(f'bant{i}',360,74)
def smear(n,w,h,dry):
    y,x=np.mgrid[0:h,0:w].astype('f4');u=x/w;c=h/2+noise(1,w,220,1,2)*h*.035;t=np.abs(y-c)/(h/2);edge=.8+noise(h,w,40,30,3)*.07-ss(.0,.02,.02-u)*.6;br=noise(h,w,260,2.2,3);a=ss(edge,edge-.13,t);a*=1-ss(.9-dry,2.0-dry,br+1.3*u*dry)*.85;a*=ss(0,.012,u+.004*noise(h,w,9,5,2));a*=ss(0,.03,1-u+.02*br);save(O+n+'.png',np.ones((h,w,3)),a)
smear('firca',640,56,.55);smear('firca2',640,56,.9);smear('serit',700,120,.7)
def arc():
    n=512;y,x=np.mgrid[0:n,0:n].astype('f4')/n*2-1;r=np.hypot(x,y);a=np.degrees(np.arctan2(x,-y));k=np.exp(-(a/20)**2);nz=noise(n,n,40,40,4);al=ss(.62+.03*nz,.92,r)*ss(1.0,.95,r)*k*(.75+.18*nz);save(O+'yon.png',np.ones((n,n,3)),al)
arc()
for k in('pistol','shotgun','rifle','medkit','dynamite','ammo','bicak','pala','balta','katana'):
    im=Image.open(O+f'i_{k}.png').convert('RGBA');a=np.asarray(im).astype('f4')/255;h,w=a.shape[:2];g=ss(1.5,.7,noise(h,w,9,9,3));al=a[...,3]*(.45+.55*g);save(O+f'g_{k}.png',np.ones((h,w,3))*.95,al)
def font(f,s): return ImageFont.truetype(F+f,s)
def ink(w,h,items):
    im=Image.new('L',(w,h),0)
    for t,f,s,xy,rot in items:
        l=Image.new('L',(w*2,h*2),0);ImageDraw.Draw(l).text((w,h),t,font=font(f,s),fill=255,anchor='mm',align='center',spacing=int(s*.02));l=l.rotate(rot,resample=Image.BICUBIC);im.paste(255,(xy[0]-w,xy[1]-h),l)
    return np.asarray(im).astype('f4')/255
# baslik: dokulmus boya
w,h=1500,330;im=Image.new('L',(w,h),0);f=font('BigShouldersStencil%5Bopsz,wght%5D.ttf',330);f.set_variation_by_axes([900,72] if f.get_variation_axes()[0]['maximum']>500 else [72,900]);ImageDraw.Draw(im).text((8,h/2),'EMBERDEAD',font=f,fill=255,anchor='lm');bb=im.getbbox();print('baslik',bb);a=np.asarray(im).astype('f4')/255;a=a[max(0,bb[1]-10):bb[3]+10,:bb[2]+12];h,w=a.shape
ch=noise(h,w,34,26,5);al=a*ss(1.55,1.2,ch+.55*noise(h,w,160,120,2))*(.93+.07*noise(h,w,4,4,1).clip(-1,1));yy=np.linspace(0,1,h)[:,None];c=np.dstack([.86+.02*ch,.83+.02*ch,.76+.02*ch])*(1-.22*ss(.35,1,yy+.1*noise(h,w,120,40,3)))[...,None];save(O+'baslik.png',c,al);print('baslik boy',w,h)
# fotograflar
for i,(k,n) in enumerate((('wade','Wade'),('nora','Nora'),('eli','Eli'),('june','June'))):
    p=Image.open(O+f'p_{k}.png').convert('RGBA').resize((264,264),Image.LANCZOS);bg=np.zeros((264,264,3),'f4')+[.16,.17,.17];bg+=noise(264,264,120,120,3)[...,None]*.02;q=np.asarray(p).astype('f4')/255;x=bg*(1-q[...,3:])+q[...,:3]*q[...,3:]*1.12
    g=x.mean(2,keepdims=True);x=g+(x-g)*.62;x=x*[1.05,.99,.88]+[.05,.045,.05];x+=R.normal(size=x.shape)*.022;yy,xx=np.mgrid[-1:1:264j,-1:1:264j];x*=(1-.35*ss(.7,1.4,np.hypot(xx,yy)))[...,None];x=x+ss(.9,.0,np.hypot(xx-1,yy+1))[...,None]*[.22,.12,.04]
    H,V=372,300;fr=np.zeros((H,V,3),'f4')+[.83,.81,.74];fr+=noise(H,V,50,50,4)[...,None]*.012-.05*ss(1.2,2.4,noise(H,V,60,60,4))[...,None];fr[20:284,18:282]=x;im=Image.fromarray((np.clip(fr,0,1)*255).astype('u1'));d=ImageDraw.Draw(im);d.text((150+R.integers(-14,14),324),n,font=font('CaveatBrush-Regular.ttf',58),fill=(38,36,44),anchor='mm');im=np.asarray(im).astype('f4')/255
    for _ in range(3):
        a0=R.uniform(0,3.14);dd=np.abs((np.mgrid[0:H,0:V][1]-R.uniform(40,260))*np.cos(a0)+(np.mgrid[0:H,0:V][0]-R.uniform(60,340))*np.sin(a0));im+=(np.exp(-(dd/.8)**2)*.12*ss(-.3,.8,noise(H,V,80,80,2)))[...,None]
    pad=30;full=np.zeros((H+pad*2,V+pad*2,4),'f4');full[pad:-pad,pad:-pad,:3]=im;full[pad:-pad,pad:-pad,3]=1;sh=cv2.GaussianBlur(np.pad(np.ones((H,V),'f4'),pad),(0,0),9)*.55;sh=np.roll(sh,7,0);al=np.maximum(full[...,3],sh);rgb=full[...,:3]*full[...,3:]
    t=np.asarray(Image.open(O+f'bant{i}.png').resize((130,40),Image.LANCZOS).rotate([-5,4,-3,6][i],expand=True,resample=Image.BICUBIC)).astype('f4')/255;ty,tx=6,(V+2*pad)//2-t.shape[1]//2+[-20,16,8,-10][i];ta=t[...,3:]*.86;s=(slice(ty,ty+t.shape[0]),slice(tx,tx+t.shape[1]));rgb[s]=rgb[s]*(1-ta)+t[...,:3]*ta;al[s]=np.maximum(al[s],ta[...,0]);save(O+f'k_{k}.png',rgb,al)
# duvar yazilari
def drip(a,n,l):
    h,w=a.shape;b=a.copy();ys,xs=np.where((a[:-1]>=.5)&(a[1:]<.5))
    for _ in range(n):
        i=R.integers(len(ys));y,x=ys[i],xs[i];L=int(R.uniform(.2,1)*l);wd=R.uniform(1.4,3.4)
        for q in range(L):
            if y+q<h: xx=np.arange(max(0,int(x-6)),min(w,int(x+7)));b[y+q,xx]=np.maximum(b[y+q,xx],np.clip(wd*(1-.4*q/L)-np.abs(xx-x-np.sin(q*.03)*1.2),0,1))
    return b
def spray(n,w,h,items,col,dr=9,L=130):
    a=ink(w,h,items);a=np.maximum(cv2.GaussianBlur(a,(0,0),2.6)*1.1,0).clip(0,1);a=drip(a,dr,L);m=cv2.GaussianBlur(a,(0,0),13);sp=(R.random((h,w))<m*.05)*R.uniform(.3,.9,(h,w));sp=cv2.GaussianBlur(sp.astype('f4'),(0,0),.8)*1.6;a=np.maximum(a*(.86+.1*noise(h,w,30,30,3)),sp)*ss(2.3,1.3,noise(h,w,26,20,4));save(W+n+'.png',np.ones((h,w,3))*col,a*.94)
def marker(n,w,h,items,col=(.05,.05,.07)):
    a=ink(w,h,items);a=cv2.GaussianBlur(a,(0,0),.9)*(.8+.12*noise(h,w,60,8,3)).clip(.45,1);save(W+n+'.png',np.ones((h,w,3))*col,a*.92)
CB='CaveatBrush-Regular.ttf';PM='PermanentMarker-Regular.ttf';NY='NothingYouCouldDo.ttf';GH='GochiHand-Regular.ttf'
spray('asansor',1024,512,[('MINE ELEVATOR',PM,112,(512,120),2),('STILL WORKS',PM,124,(500,262),-1),('--->',PM,150,(530,400),1)],(.62,.05,.03))
marker('notlar',1024,768,[('Mom, we waited 3 days.\nGone to aunt Ruth\nin Elkins.  Dale + kids',CB,64,(330,140),3),('6 of us left\n4 of us left\n2',PM,50,(800,170),-4),('they come when\nthe guns come',GH,66,(250,395),-3),('DON\'T OPEN IT FOR HIM\nhe isn\'t Tom anymore',PM,46,(730,500),2),('IIII  IIII  II',PM,64,(230,620),1),('ha ha. nobody\'s coming',NY,48,(730,640),-5)])
spray('gunah',1024,420,[('HARLOW COAL',PM,120,(512,120),-2),('DID THIS',PM,150,(505,285),1)],(.07,.07,.075),12,110)
spray('yakit',800,520,[('NO GAS',PM,120,(400,100),2),('NO FOOD',PM,120,(390,240),-1),('NO DOCTOR',PM,108,(400,385),2)],(.78,.76,.70),8,90)
spray('duman',1024,420,[('THEY LIVE',PM,130,(500,120),1),('IN THE SMOKE',PM,124,(512,275),-2)],(.62,.05,.03),14,120)
spray('oku',640,320,[('MINE',PM,130,(320,95),-3),('--->',PM,140,(330,225),2)],(.80,.78,.71),6,70)
def paper(n,lines):
    H,V=520,384;g=np.zeros((H,V,3),'f4')+[.80,.78,.70];g+=noise(H,V,60,60,4)[...,None]*.016;g-=(.18*ss(.9,2.4,noise(H,V,140,140,3)))[...,None]*[.6,.8,1];im=Image.fromarray((g.clip(0,1)*255).astype('u1'));d=ImageDraw.Draw(im)
    for t,f,s,y in lines: d.text((V/2,y),t,font=font(f,s),fill=(30,28,28),anchor='mm',align='center')
    g=np.asarray(im).astype('f4')/255;al=np.ones((H,V),'f4');e=noise(H,V,20,20,3);yy,xx=np.mgrid[0:H,0:V];al*=ss(0,2,np.minimum(np.minimum(xx,V-xx),np.minimum(yy,H-yy))-3-1.8*e);cn=np.hypot(xx-V,yy-H);al*=ss(46,49,cn+6*e);save(W+n+'.png',g,al)
paper('kayip',[('MISSING',PM,62,60),('SHIFT B, HARLOW No. 4',CB,34,118),('14 men went down\nMonday night.\n\nIf your father came\nhome, do not let\nhim in the house.',GH,34,282),('Sheriff\'s Office  555-0142',CB,30,462)])
for f in('BarlowCondensed-Medium','BarlowCondensed-SemiBold','CaveatBrush-Regular'):
    os.makedirs('/home/claude/emberdead/Assets/Resources/Yazi',exist_ok=True);import shutil;shutil.copy(F+f+'.ttf','/home/claude/emberdead/Assets/Resources/Yazi/')
