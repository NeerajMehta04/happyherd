"""Paints the Sanctuary's mushrooms: brown ones that are good to eat (the red ones with white spots are poisonous), alone
   and in little groups, and one for the button. Also the blackberry bush without its berries, as the game hangs them in it.
   python tools/paint-mushrooms.py [folder for everything, to look at it first]"""
import sys,os,math,random
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','unity','Assets','HappyHerd','Resources','')
look=sys.argv[1]+'/' if len(sys.argv)>1 else None
INK=(74,42,32,255);Q=5
def poly(S,p):m=Image.new('L',S,0);ImageDraw.Draw(m).polygon(p,fill=255);return m
def both(a,b):return Image.fromarray(np.minimum(np.asarray(a),np.asarray(b)))
def soft(m,r):return m.filter(ImageFilter.GaussianBlur(r))
def put(L,m,c):L.paste(Image.new('RGBA',L.size,tuple(c)+(255,)),(0,0),m)
def ink(L,m,r):
    a=np.asarray(soft(m,r*.5)).astype(float);L.paste(Image.new('RGBA',L.size,INK),(0,0),soft(Image.fromarray(np.where(a>14,255,0).astype('uint8')),1.5))
def smooth(p,n=14):  # a round line through the points
    o=[]
    for i in range(len(p)):
        a,b,c,d=(np.array(p[(i+k-1)%len(p)],float) for k in range(4))
        for j in range(n):
            t=j/n;o.append(tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return o
def mushroom(L,x,y,s,lean=0,seed=1,hue=0):
    """Its foot at (x, y); s: how wide its cap is."""
    S=L.size;rn=random.Random(seed);ca,sa=math.cos(lean),math.sin(lean);h=s*.50
    T=lambda u,v:(x+(u*ca-v*sa)*s,y+(u*sa+v*ca)*s)
    F=lambda p:[T(*q) for q in smooth(p)]
    line=s*.062
    # a fat stem, widest at its foot
    stem=F([(-.17,-.50),(-.20,-.26),(-.27,-.10),(-.22,.0),(0,.03),(.22,.0),(.27,-.10),(.20,-.26),(.17,-.50)])
    m=poly(S,stem);ink(L,m,line);put(L,m,(222,196,156));put(L,soft(both(m,poly(S,[(a-s*.055,b-s*.015) for a,b in stem])),s*.008),(246,229,196))
    sh=poly(S,F([(-.3,-.60),(.3,-.60),(.27,-.33),(0,-.29),(-.27,-.35)]));L.paste(Image.new('RGBA',S,(178,142,104,255)),(0,0),soft(both(m,sh),s*.02))
    # the cap and, below it, its pale underside
    cap=F([(-.50,-.48),(-.47,-.68),(-.28,-.90),(0,-.975),(.28,-.90),(.47,-.68),(.50,-.48),(.36,-.375),(0,-.335),(-.36,-.375)])
    c=poly(S,cap);ink(L,c,line)
    base=[(150,88,46),(166,102,54),(134,76,42)][hue];mid=[(184,116,62),(198,132,74),(168,100,56)][hue];top=[(216,156,94),(226,170,108),(200,136,80)][hue]
    put(L,c,base);put(L,soft(both(c,poly(S,[(a-s*.035,b-s*.07) for a,b in cap])),s*.018),mid)
    hi=poly(S,F([(-.38,-.60),(-.28,-.82),(-.04,-.91),(.16,-.86),(.02,-.77),(-.20,-.66)]));put(L,both(c,soft(hi,s*.035)),top)
    gl=poly(S,F([(-.30,-.72),(-.20,-.83),(-.09,-.86),(-.14,-.78),(-.24,-.70)]));put(L,both(c,soft(gl,s*.010)),(248,214,164))
    under=poly(S,F([(-.46,-.465),(-.24,-.50),(0,-.515),(.24,-.50),(.46,-.465),(.34,-.395),(0,-.36),(-.34,-.395)]))
    un=both(c,under);ink(L,un,line*.45);put(L,un,(236,206,150));put(L,both(un,poly(S,F([(-.5,-.46),(0,-.56),(.5,-.46),(.3,-.455),(0,-.452),(-.3,-.455)]))),(204,166,112))
    # the stem's top again, in front of the underside
    for _ in range(4):
        u,v=rn.uniform(-.30,.34),rn.uniform(-.80,-.60);r=s*rn.uniform(.012,.022);a,b=T(u,v);d=ImageDraw.Draw(L);d.ellipse([a-r,b-r*.8,a+r,b+r*.8],fill=tuple(int(k*.86) for k in mid)+(255,))
def grass(L,x,y,s,n,seed):
    rn=random.Random(seed);d=ImageDraw.Draw(L)
    for i in range(n):
        u=x+(i/(n-1)-.5)*s;h=s*rn.uniform(.16,.30);l=(i/(n-1)-.5)*s*.30;w=s*.030
        p=[(u-w,y),(u+l*.4-w*.6,y-h*.6),(u+l,y-h),(u+l*.4+w*.8,y-h*.55),(u+w,y)];m=poly(L.size,p);ink(L,m,s*.020);put(L,m,rn.choice([(104,166,62),(128,190,74),(84,146,54)]))
def save(L,path,h):
    L=L.crop(L.getbbox());L=L.convert('RGBa').resize((round(L.width*h/L.height),h),Image.LANCZOS).convert('RGBA')
    f=(look+os.path.basename(path)) if look else R+path;L.save(f);print(f,L.size)
def sheet():return Image.new('RGBA',(300*Q,240*Q),(0,0,0,0))
L=sheet();mushroom(L,150*Q,200*Q,120*Q,.03,1,0);grass(L,150*Q,206*Q,92*Q,7,3);save(L,'Places/sanctuary-mushroom.png',150)
L=sheet();mushroom(L,206*Q,190*Q,70*Q,.16,5,1);mushroom(L,128*Q,196*Q,112*Q,-.05,2,2);mushroom(L,186*Q,206*Q,52*Q,.05,8,0);grass(L,112*Q,206*Q,70*Q,6,5);save(L,'Places/sanctuary-mushroom-2.png',150)
L=sheet();mushroom(L,128*Q,198*Q,78*Q,-.14,4,1);mushroom(L,182*Q,206*Q,56*Q,.12,7,0);grass(L,150*Q,210*Q,64*Q,6,9);save(L,'Places/sanctuary-mushroom-3.png',120)
L=sheet();mushroom(L,150*Q,200*Q,130*Q,.0,1,0);save(L,'Food/mushroom-brown.png',100)
b=Image.open(R+'Places/forest-bush.png').convert('RGBA');b=b.crop(b.getbbox()).convert('RGBa').resize((230,190),Image.LANCZOS).convert('RGBA');b.save((look or R+'Places/')+'sanctuary-bush.png')
