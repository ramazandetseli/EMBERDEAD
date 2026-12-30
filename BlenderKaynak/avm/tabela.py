from PIL import Image,ImageDraw,ImageFont,ImageFilter
import json,random
R='/home/claude/work/EMBERDEAD/Assets/';F=R+'Resources/Yazi/';W=2048;im=Image.new('RGB',(W,W),(18,18,20));em=Image.new('RGB',(W,W),(0,0,0));d=ImageDraw.Draw(im);e=ImageDraw.Draw(em);U={}
random.seed(4)
def f(n,s): return ImageFont.truetype(F+n,s)
B='BarlowCondensed-SemiBold.ttf';C='CaveatBrush-Regular.ttf'
def put(k,x,y,w,h,bg,rows,glow=0,frame=None):
    d.rectangle((x,y,x+w,y+h),fill=bg)
    if frame: d.rectangle((x+6,y+6,x+w-6,y+h-6),outline=frame,width=6)
    if glow==2: e.rectangle((x,y,x+w,y+h),fill=tuple(int(c*.75) for c in bg))
    for t,fn,s,c,dy in rows:
        q=f(fn,s)
        while d.textlength(t,font=q)>w*.93: s-=2;q=f(fn,s)
        d.text((x+w/2,y+h/2+dy),t,font=q,fill=c,anchor='mm')
        if glow: e.text((x+w/2,y+h/2+dy),t,font=q,fill=c if glow==1 else (20,20,20),anchor='mm')
    U[k]=[x/W,1-(y+h)/W,(x+w)/W,1-y/W,w/h]
rows=[('kafe','BEAN & BREW',C,(62,36,22),(255,214,150)),('avm','HARLOW CREEK MALL',B,(24,40,58),(230,238,245)),('eczane','RX  PHARMACY',B,(232,240,236),(20,130,80)),('spor','TRAIL & SPORT',B,(28,62,38),(238,232,200)),('hirdavat',"MURPHY'S HARDWARE",B,(150,30,20),(255,240,210)),('giyim','VOGUE',B,(20,20,22),(250,170,190)),('elektronik','PIXEL ELECTRONICS',B,(16,30,70),(120,210,255)),('kitap','PAGE ONE BOOKS',C,(64,22,28),(240,214,170))]
for i,(k,t,fn,bg,c) in enumerate(rows): put(k,(i%2)*1024+4,(i//2)*176+4,1016,166,bg,[(t,fn,130,c,-4)],1)
y=712
put('cikis',4,y,336,130,(12,120,60),[('EXIT',B,120,(235,255,240),-6)],2);put('otopark',348,y,640,130,(24,60,130),[('P   PARKING  <',B,96,(240,245,255),-4)],2);put('dikkat',996,y,520,130,(212,160,20),[('CAUTION  WET FLOOR',B,62,(20,18,12),0)]);put('personel',1524,y,516,130,(200,200,196),[('STAFF ONLY',B,84,(150,24,20),0)],0,(150,24,20))
y=850
put('menu',4,y,620,420,(26,24,22),[('BEAN & BREW',C,76,(255,214,150),-150),('ESPRESSO      2.50',B,46,(235,230,215),-80),('LATTE            3.75',B,46,(235,230,215),-26),('MINER\'S BLACK  2.00',B,46,(235,230,215),28),('APPLE PIE        4.25',B,46,(235,230,215),82),('OPEN 8 - 9',B,40,(200,120,70),150)],1)
put('kayip1',632,y,300,420,(224,220,206),[('MISSING',B,84,(150,20,16),-160),('SHIFT B',B,58,(30,30,30),-90),('14 MINERS',B,70,(30,30,30),-20),('LAST SEEN MONDAY',B,36,(60,60,60),50),('CALL THE COMPANY',B,34,(60,60,60),100),('NO ANSWER',C,60,(150,20,16),160)])
put('duman',940,y,560,420,(196,150,24),[('DO NOT',B,110,(20,18,12),-140),('BREATHE',B,110,(20,18,12),-40),('THE SMOKE',B,110,(20,18,12),60),('HARLOW COAL SAFETY OFFICE',B,38,(20,18,12),160)],0,(20,18,12))
put('indirim',1508,y,532,420,(170,24,30),[('WINTER',B,120,(255,240,230),-110),('SALE',B,200,(255,255,255),30),('EVERYTHING MUST GO',B,48,(255,230,210),160)])
y=1280
put('sprey1',4,y,1010,240,(150,146,138),[('THEY COME WITH THE SMOKE',C,120,(130,12,10),0)]);put('sprey2',1022,y,1018,240,(150,146,138),[('TUNNEL  >  TOWN',C,150,(20,20,22),0)])
y=1530
put('tunel',4,y,1010,200,(20,90,50),[('HARLOW CREEK   1/4 MI',B,110,(240,245,240),-4)],0,(240,245,240));put('kapali',1022,y,600,200,(200,196,186),[('CLOSED',B,150,(160,20,18),-6)]);put('tuvalet',1630,y,410,200,(30,60,120),[('RESTROOMS',B,88,(240,245,255),-4)],2)
y=1740
for i,(a,b,c) in enumerate((((120,40,40),'NOW SHOWING','NIGHT SHIFT'),((40,60,110),'LIVE MUSIC','FRIDAY'),((60,90,60),'HARLOW COAL','WE KEEP THE LIGHTS ON'),((130,90,40),'BAKED TODAY','CORNBREAD'))): put('afis%d'%i,4+i*510,y,500,300,a,[(b,B,64,(240,232,214),-60),(c,B,84,(255,250,240),40)])
# kir
n=Image.effect_noise((W//4,W//4),70).resize((W,W)).filter(ImageFilter.GaussianBlur(3)).convert('L');dk=Image.new('RGB',(W,W),(30,24,18));im=Image.composite(dk,im,n.point(lambda v:max(0,min(120,(v-140)*3))))
T=R+'Art/Textures/Env/avmtabela';im.save(T+'_A.jpg',quality=92);em.save(T+'_E.jpg',quality=88);json.dump(U,open('/home/claude/avm/uv.json','w'))
