from texlib import *
from PIL import Image,ImageDraw,ImageFont
import glob,json
O='/home/claude/out/env/';G='/usr/share/fonts/truetype/google-fonts/'
import subprocess
def font(n,s,st=None):
    p=subprocess.run(['fc-match','-f','%{file}',n],capture_output=True,text=True).stdout;f=ImageFont.truetype(p,s)
    return f
S=2048;im=Image.new('RGB',(S,S),'#777');em=Image.new('RGB',(S,S),0);d=ImageDraw.Draw(im);e=ImageDraw.Draw(em);R={}
B='Anton';X='Anton';Sf='Archivo Black';H='Gelasio:bold:italic'
def sign(k,x,y,w,h,bg,lines,border=None,glow=None):
    R[k]=[x/S,1-(y+h)/S,(x+w)/S,1-y/S,w/h];d.rectangle([x,y,x+w,y+h],fill=bg)
    if border: d.rounded_rectangle([x+10,y+10,x+w-10,y+h-10],18,outline=border,width=8)
    for t,fn,sz,cx,cy,c in lines:
        f=font(fn,sz);
        while d.textlength(t,font=f)>w*.88: sz-=2;f=font(fn,sz)
        d.text((x+cx*w,y+cy*h),t,font=f,fill=c,anchor='mm')
        if glow: e.text((x+cx*w,y+cy*h),t,font=f,fill=glow if glow is not True else c,anchor='mm')
sign('welcome',0,0,1024,512,'#24402f',[('WELCOME TO',B,58,.5,.17,'#e8e2cc'),('HARLOW CREEK',Sf,130,.5,.42,'#f0ead6'),('WEST VIRGINIA',B,70,.5,.67,'#e8e2cc'),('POP. 1,846',B,50,.5,.86,'#d8b65a')],'#e8e2cc')
sign('diner',1024,0,1024,300,'#3a0f12',[("DOTTIE'S DINER",H,190,.5,.5,'#ff5a4a')],'#ffb48a',True)
sign('gas',1024,300,1024,212,'#b8b2a0',[('RIDGELINE FUEL',Sf,130,.5,.5,'#8e1f1a')],None,'#a01c14')
sign('mine',0,512,1024,400,'#1d1d1f',[('HARLOW COAL CO.',Sf,120,.5,.33,'#d8a23a'),('SHAFT No. 3',B,100,.5,.72,'#e8e2cc')],'#d8a23a')
sign('fire',1024,512,1024,230,'#7a1a16',[('HARLOW CREEK VOL. FIRE DEPT.',B,92,.5,.5,'#f0ead6')],'#f0ead6')
sign('hardware',1024,742,1024,190,'#2c3a4a',[('CALLOWAY HARDWARE',Sf,100,.5,.5,'#e8d9b0')])
sign('pharmacy',0,912,1024,190,'#29493a',[('MOUNTAIN DRUG',Sf,110,.5,.5,'#f0ead6')])
sign('bar',1024,932,512,256,'#141416',[('THE LAMP',H,120,.5,.36,'#ffb03a'),('ROOM',H,110,.5,.72,'#ffb03a')],None,True)
sign('open',1536,932,512,256,'#101012',[('OPEN',B,170,.5,.5,'#ff3a50')],'#3a6cff',True)
sign('church',0,1102,768,384,'#e0dccd',[('HARLOW CREEK CHURCH',B,64,.5,.18,'#222'),('PRAY FOR THE',B,76,.5,.46,'#222'),('NIGHT SHIFT',B,96,.5,.74,'#222')],'#333')
sign('danger',768,1188,420,420,'#ddd6c2',[('DANGER',Sf,90,.5,.2,'#b01a14'),('QUARANTINE',B,70,.5,.48,'#1a1a1a'),('DO NOT ENTER',B,60,.5,.74,'#1a1a1a')],'#b01a14')
sign('safe',1188,1188,420,420,'#b9b3a2',[('SAFE',Sf,140,.5,.33,'#1d6a34'),('ROOM',Sf,140,.5,.69,'#1d6a34')],'#1d6a34')
sign('elev',1608,1188,440,300,'#c49a16',[('ELEVATOR',B,96,.5,.35,'#111'),('SHAFT 3',B,80,.5,.7,'#111')],'#111')
sign('plate',1608,1488,300,150,'#d8d6c8',[('H4R-1OW',B,90,.5,.58,'#1d2c55')],'#1d2c55')
d.rectangle([0,1486,760,2048],fill='#8a8578');R['graffiti']=[0,1-1.0,760/S,1-1486/S,760/562]
r=np.random.default_rng(2)
for i,t in enumerate(['STAY OFF','THE COAL SEAM','IT BURNS','INSIDE THEM']): d.text((380,1560+i*125),t,font=font('Comic Relief:bold',104),fill='#1a1412',anchor='mm')
R['blankmetal']=[1700/S,1-1990/S,1900/S,1-1700/S,1];d.rectangle([1200,1650,2048,2048],fill='#6d6f70')
a=np.asarray(im,'f4')/255;E=np.asarray(em,'f4')/255;y,x=np.mgrid[0:S,0:S].astype('f4');p=np.dstack([x/S,y/S,x*0]);di=ss(-.1,.4,fbm(p,6,6,seed=5));ru=ss(.27,.33,fbm(p,14,6,seed=6));a=mix(a,a*.45,di*.7);a=mix(a,rgb('5a3018')*(1+fbm(p,120,3,seed=7))[...,None],ru);E=E*(1-ru)[...,None]
saveset(O+'signs',a,nrm(ru*2+fbm(p,150,3)*.3,1.5,False),.15,1,np.clip(.45-.25*di-.2*ru,.08,1),E);json.dump(R,open('signs.json','w'))
def ink(c): return tuple(float(v) for v in rgb(c))
def branch(path,seed,needle):
    r=np.random.default_rng(seed);Z=1024;c=np.zeros((Z,Z,3),'f4');al=np.zeros((Z,Z),'f4');c[:]=ink('1d2a17')
    def ln(p,q,w,col): 
        P=np.int32(np.array([p,q])*16);cv2.line(c,tuple(map(int,P[0])),tuple(map(int,P[1])),col,w,cv2.LINE_AA,4);cv2.line(al,tuple(map(int,P[0])),tuple(map(int,P[1])),1.,w,cv2.LINE_AA,4)
    if needle:
        def twig(p,ang,L,w):
            n=int(L/7);
            for i in range(n+1):
                t=i/n;q=p+np.array([np.sin(ang),-np.cos(ang)])*L*t
                for s in(-1,1):
                    for k in range(3):
                        a2=ang+s*r.uniform(.45,1.1);l=r.uniform(26,46)*(1-.45*t);g_=r.uniform(.6,1.35);col=tuple(v*g_ for v in ink('31452a' if r.random()<.93 else '6b5a34'));ln(q,q+np.array([np.sin(a2),-np.cos(a2)])*l,2,col)
            ln(p,p+np.array([np.sin(ang),-np.cos(ang)])*L,w,ink('3b2c1f'))
        b=np.array([512.,1015.])
        for i in range(17):
            t=i/17;q=b+np.array([0,-960*t])
            for s in(-1,1): twig(q,s*(1.02-.35*t)+r.uniform(-.1,.1),430*(1-t)**.75*r.uniform(.75,1.05)+50,4)
        twig(b,0,960,9)
    else:
        for i in range(150):
            x=r.normal(512,190);h=r.uniform(380,950);be=r.normal(0,190);pts=[];w=r.uniform(5,11);col=np.array(ink(['4b5a2a','5d6432','7a6c3c','39471f'][r.integers(4)]))*r.uniform(.6,1.2);x0=512+(x-512)*.45
            for t in np.linspace(0,1,14): pts.append((x0+(x-x0)*t+be*t*t,1023-h*t+abs(be)*.35*t**3))
            pts=np.array(pts)
            for j in range(13):
                W=max(1,int(w*(1-j/13)));ln(pts[j],pts[j+1],W,tuple(float(v) for v in col*(.55+.6*j/13)))
    al=np.clip(al,0,1)
    m=al>.4;k=cv2.blur(np.where(m[...,None],c,0),(31,31));kk=cv2.blur(m.astype('f4'),(31,31))[...,None];c=np.where(m[...,None],c,k/np.maximum(kk,.02)*(kk>.02)+c*(kk<=.02))
    save(path+'_A.png',np.dstack([c,al]));h=cv2.GaussianBlur(al*c.mean(2)*8,(0,0),1);save(path+'_N.png',nrm(h,2,False)*.5+.5);save(path+'_M.png',np.dstack([al*0,al*0+1,al*0,al*0+.22]))
branch(O+'pinebranch',1,True);branch(O+'grassblade',2,False)
