import re,os
src=open('prep.py').read();pre=src[:src.index("S='shooter';mp=")].replace("shutil.rmtree(OUT,ignore_errors=True);","")
exec(pre);OUT='/home/claude/emberdead/Assets/Resources/Ses/';G=GS+'opengameart/'
def g(n): return rd(G+n+'.mp3')
def z(n): return rd(f'/home/claude/emberdead/Assets/Resources/Ses/Zombi/{n}.ogg')
def cut(x,a,b): return fade(x[int(a*SR):int(b*SR)],.02,.12)
def rise(x,a,b): t=np.arange(len(x));r=np.linspace(a,b,len(x));i=np.cumsum(r);i=i[i<len(x)-1];return np.interp(i,t,x[:,0])[:,None]
C=[g(f'chain-{i}') for i in(1,2,3,4)];src_='game-sfx:opengameart/'
for i in(1,2,3):
    m=norm(speed(g(f'zombie-{i+1}'),.66),-14);out(f'Zombi/zn_roam_{i}',norm(verb(add((0,0,m),(.03,-5,norm(speed(g(f"roar-{i}"),.62),-14)),(.2*i,-11,norm(speed(C[i],.8),-14)),(.9,-13,norm(speed(C[(i+1)%4],.72),-14))),1.2,.2),-14),src_+'zombie, roar, chain; yavaslatilmis, katmanli')
for i in(1,2,3):
    a=[(0,-2,norm(speed(g(f'whoosh-{i}'),.8),-12)),(0,-6,norm(speed(g(f'roar-{i+2}'),.8),-12))]+[(.08+k*.17,-4-k*1.2,norm(speed(C[1+(k+i)%3],.82+.05*k),-12)) for k in range(5)];out(f'Zombi/zn_throw_{i}',norm(fade(add(*a)),-10),src_+'whoosh, roar, chain; katmanli')
    out(f'Zombi/zn_hook_{i}',norm(fade(add((0,0,norm(speed(g(f'clang-{i}'),.7),-12)),(.01,-1,norm(speed(g(f'squish-{i}'),.62),-12)),(.05,-6,norm(speed(C[i],.9),-12)))),-9),src_+'clang, squish, chain; katmanli')
L=np.zeros((int(3.0*SR),1));r=np.random.default_rng(3)
for k in range(15): x=norm(speed(C[1+k%3],r.uniform(.7,.95)),-14)*10**(r.uniform(-5,0)/20);o=int((k*.2+r.uniform(-.03,.03)+.05)*SR);L[np.arange(o,o+len(x))%len(L),:]+=x
out('Zombi/loop_zincir',norm(L,-15),src_+'chain, dongu')
B=g('bubbles-1');B2=[g(f'bubbles-{i}') for i in(2,3,4,5)]
for i in(1,2,3):
    b=speed(cut(B,.9*i-.8,.9*i+.5),.55);out(f'Zombi/zt_roam_{i}',norm(fade(add((0,0,norm(filt(b,None,2600),-14)),(.1,-4,norm(speed(g(f"zombie-{i+2}"),.6),-14)),(.5,-7,norm(speed(B2[i],.6),-14)))),-14),src_+'bubbles, zombie; yavaslatilmis, katmanli')
    out(f'Zombi/zt_spit_{i}',norm(fade(add((0,-3,norm(speed(g(f"zombie-{i}"),.78),-12)),(.34,0,norm(speed(g(f'squish-{i+2}'),.55),-12)),(.36,-3,norm(speed(g(f'spray-{1+i%2}'),.6),-12)),(.4,-3,norm(speed(B2[i],.5),-12)))),-10),src_+'zombie, squish, spray, bubbles; katmanli')
    out(f'Zombi/zt_hit_{i}',norm(fade(add((0,0,norm(speed(g(f'splash-{i}'),.62),-12)),(0,-2,norm(speed(g(f'squish-{i+1}'),.5),-12)))),-10),src_+'splash, squish; yavaslatilmis')
for i in(1,2,3):
    h=np.vstack([fade(speed(g(f'hiss-{k}'),.55),.15,.5) for k in(i,i+1)]);out(f'Zombi/zg_roam_{i}',norm(fade(add((0,-4,norm(filt(h,None,6000),-14)),(.1,0,norm(speed(g(f"zombie-{(i+1)%5+1}"),.72),-14)),(.4,-5,norm(speed(B2[i],.7),-14)))),-14),src_+'hiss, zombie, bubbles; katmanli')
for i in(1,2):
    n=RN.normal(size=(int(1.6*SR),1));t=np.linspace(0,1,len(n))[:,None];n=(filt(n,1200,3400)*(1-t)+filt(n,2600,8000)*t)*(.12+.88*t**1.6);h=norm(rise(np.vstack([rd(G+'steam_whistle-1.mp3')]*3)[:int(2.4*SR)],.5,1.25)[:int(1.6*SR)],-14);y=add((0,0,norm(n,-13)),(0,-9,h),(0,-3,norm(rise(np.vstack([speed(g(f'zombie-{i+3}'),.8)]*2),.7,1.7)[:int(1.6*SR)],-13)));out(f'Zombi/zg_swell_{i}',norm(fade(y,.01,.03),-10),src_+'steam_whistle, zombie + sentez tislama')
MZ=open('muz.py').read();a=MZ.index('def sting(');b=MZ.index("sting('cue_ciglik'");head=MZ[:MZ.index('loop(',0) if 0 else a]
import json;json.dump(MAN,open('ozel_man.json','w'));print(len(MAN))
