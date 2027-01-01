from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
import numpy as np, random, math
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import os
# Paints the Sanctuary's ground and its own pieces (Resources/Places/sanctuary-*.png) from the game's drawn pictures.
# Run it from anywhere: python tools/paint-sanctuary.py  (needs pillow, numpy and scipy; about a minute).
# The places of the paths, the pond and the river are the same as in Sanctuary.cs.
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","unity")
R=os.path.join(ROOT,"Assets","HappyHerd","Resources","");A=os.path.join(ROOT,"ArtSource","");P_=os.path.join(R,"Places","")
K=1.2;W,H=2800,2600;w,h=int(W*K),int(H*K);rs=np.random.RandomState(3);rn=random.Random(5)
im=lambda n:Image.open(R+n+".png").convert("RGBA")
def noise(s,amp=1):
    n=rs.rand(int(h/s)+3,int(w/s)+3);n=nd.zoom(n,s,order=3)[:h,:w];return (n-.5)*2*amp
def tile(n,u):
    t=Image.open(R+n+".png").convert("RGB").resize((int(u*K),)*2,Image.LANCZOS);o=Image.new("RGB",(w,h))
    for x in range(0,w,t.width):
        for y in range(0,h,t.height):o.paste(t,(x,y))
    return np.asarray(o).astype(np.float32)
Y,X=np.mgrid[0:h,0:w].astype(np.float32);X/=K;Y/=K
n1,n2,n3=noise(70),noise(26),noise(9)
def mix(a,b,m):return a*(1-m[...,None])+np.asarray(b,np.float32)*m[...,None]
def step(v,a,b):return np.clip((v-a)/(b-a),0,1)
g=tile("Places/farm-floor",760)
# a fresher green, closer to spring, with big soft light and dark fields
g=g*np.array([.90,1.02,.80])+np.array([0,4,2]);g*=(1+.07*n1)[...,None]
wd=g.mean(2,keepdims=True);wild=(wd*.45+g*.55)*np.array([1.0,.88,.72])*.93+np.array([10,2,0])
fl=tile("Places/forest-floor",700)
for cx,cy,r in [(600,640,400),(1040,400,250),(300,1130,240)]:
    d=np.hypot(X-cx,(Y-cy)*1.15)+n1*45+n2*26+n3*8;m=step(d,r+6,r-26);g=mix(g,fl,m);wild=mix(wild,fl.mean(2,keepdims=True)*np.array([.92,.9,.66])*.5+wild*.5,m)
def curve(p,n=60):
    p=np.array([2*np.array(p[0])-np.array(p[1])]+list(map(np.array,p))+[2*np.array(p[-1])-np.array(p[-2])],float);o=[]
    for i in range(1,len(p)-2):
        for t in np.linspace(0,1,n,False):
            a,b,c,d=p[i-1:i+3];o.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
    return np.array(o)
def near(pts,lim):
    t=cKDTree(pts);q=np.c_[X[::2,::2].ravel(),Y[::2,::2].ravel()];d,i=t.query(q,distance_upper_bound=lim);s=X[::2,::2].shape
    return d.reshape(s),i.reshape(s)
up=lambda a:nd.zoom(a,2,order=1)[:h,:w]
# paths
paths=[[(1400,800),(1385,1000),(1400,1230)],[(1400,1330),(1620,1290),(1900,1240),(2200,1170)],[(1400,1330),(1560,1560),(1800,1740),(2060,1800)],[(1400,1330),(1180,1480),(980,1590)],[(1385,960),(1130,880),(880,800)],[(1640,1660),(1560,2000),(1600,2300),(1540,2680)],[(1395,930),(1700,880),(2000,770),(2130,690)]]
P=np.concatenate([curve(p) for p in paths]);d,_=near(P,120);d=up(np.minimum(d,120))+n2*7+n3*4
pl=np.hypot((X-1400),(Y-1330)*1.5)-165+30;d=np.minimum(d,np.maximum(pl,0)+n2*6+n3*3)
pm=step(d,37,34);dirt=np.array([214,166,108])+(n2*9+n3*9)[...,None]+np.array([16,14,10])*step(d,26,6)[...,None]
edge=step(d,37,34)*step(d,27,33)
def path(b,a):
    b=mix(b,dirt,pm*a);return mix(b,[150,106,64],edge*a*.75)
g=path(g,1);wild=path(wild,.38)
# river, bent along its course, and the pond it fills
rv=curve([(-90,1290),(250,1420),(560,1640),(860,1880),(960,2160),(860,2420),(900,2720)],90)
seg=np.r_[0,np.cumsum(np.hypot(*np.diff(rv,axis=0).T))];tx=np.gradient(rv,axis=0);tx/=np.hypot(*tx.T)[:,None]
d,i=near(rv,130);d=up(np.minimum(d,130));i=nd.zoom(i,2,order=0)[:h,:w];j=np.minimum(i,len(rv)-1)
dx,dy=X-rv[j,0],Y-rv[j,1];off=-dx*tx[j,1]+dy*tx[j,0];s=seg[j]+dx*tx[j,0]+dy*tx[j,1]
rt=np.asarray(Image.open(R+"Places/forest-river.png").convert("RGB")).astype(np.float32);ra=np.asarray(im("Places/forest-river"))[...,3]/255.
wv=78+n2*5
ok=np.abs(off)<wv;u=(s*1.35)%(rt.shape[1]-1);v=np.clip(125+off/wv*120,0,249)
rc=np.dstack([nd.map_coordinates(rt[...,c],[v,u],order=1) for c in range(3)]);al=nd.map_coordinates(ra,[v,u],order=1)*ok*(i<len(rv))
# pond
ang=np.arctan2((Y-1690)*1.45,X-640);pr=np.hypot(X-640,(Y-1690)*1.45);rad=285+26*np.sin(ang*3+1)+17*np.sin(ang*5)+n2*5;pd=rad-pr
pv=(Y*1.35)%220;pv=np.where(pv>110,220-pv,pv)+70;pw=np.dstack([nd.map_coordinates(rt[...,c],[pv,(X*1.35)%1332],order=1) for c in range(3)])
deep=step(pd,20,150);pw=pw*(1-.10*deep[...,None])
inriver=al*step(np.abs(off),wv*.66,wv*.60)
def water(b):
    b=b*(1-.22*(step(d,104,80)*(1-al))[...,None]);b=mix(b,rc,al)
    ring=step(pd,-1,1);b=mix(b,[74,48,34],ring*(1-inriver));b=mix(b,np.array([158,112,72])+(n3*10)[...,None],step(pd,3,5)*(1-inriver))
    b=mix(b,[84,58,42],step(pd,17,19)*(1-inriver));b=mix(b,pw,step(pd,19.5,21.5));return mix(b,[190,236,250],step(pd,21.5,23)*step(pd,30,27)*(1-inriver)*.8)
g=water(g);wild=water(wild)
G=Image.fromarray(np.clip(g,0,255).astype("uint8")).convert("RGBA");Wd=Image.fromarray(np.clip(wild,0,255).astype("uint8")).convert("RGBA")
wet=(pd>-14)|(al>.1);road=pm>.3
free=lambda x,y:0<x<W and 0<y<H and not wet[int(y*K),int(x*K)] and not road[int(y*K),int(x*K)]
def comp(t,s,x,y):
    x,y=int(x),int(y);sx,sy=max(0,-x),max(0,-y)
    if sx<s.width and sy<s.height and x<w and y<h:t.alpha_composite(s.crop((sx,sy,min(s.width,w-x),min(s.height,h-y))),(x+sx,y+sy))
def draw(t,x,y,a,b,f): # paint at 3x, then put it down
    q=3*K;L=Image.new("RGBA",(int(a*q),int(b*q)),(0,0,0,0));f(ImageDraw.Draw(L),q,L.width/2,L.height/2);L=L.resize((int(a*K),int(b*K)),Image.LANCZOS);comp(t,L,x*K-L.width/2,y*K-L.height/2)
INK=(74,42,32,255)
def tuft(t,x,y,c,s=1):
    def f(d,q,cx,cy):
        for a in (-.55,-.2,.15,.5):
            l=rn.uniform(9,15)*s*q;ex,ey=cx+math.sin(a)*l,cy-math.cos(a)*l;d.polygon([(cx-1.8*q*s,cy),(ex,ey),(cx+1.8*q*s,cy)],fill=c)
    draw(t,x,y,40*s,40*s,f)
def flower(t,x,y,r,c,leaf=True):
    a0=rn.random()*6
    def f(d,q,cx,cy):
        if leaf:
            for a in (rn.uniform(.3,1.1),rn.uniform(2,2.9)):
                ex,ey=cx+math.cos(a)*r*2.1*q,cy+math.sin(a)*r*1.7*q;d.ellipse([ex-r*.9*q,ey-r*.5*q,ex+r*.9*q,ey+r*.5*q],fill=(78,136,52,255),outline=(50,84,34,255),width=int(.9*q))
        for o,cc in ((1.5,INK),(0,c)):
            for k in range(5):
                a=a0+k*2*math.pi/5;px,py=cx+math.cos(a)*r*.72*q,cy+math.sin(a)*r*.66*q;z=(r*.56+o)*q;d.ellipse([px-z,py-z,px+z,py+z],fill=cc)
        z=r*.4*q;d.ellipse([cx-z,cy-z,cx+z,cy+z],fill=(255,206,74,255) if c[2]>120 or c[1]<150 else (150,82,34,255))
    draw(t,x,y,r*7,r*7,f)
white,pink,yel,pur,red=(255,250,238,255),(244,140,168,255),(255,205,64,255),(176,138,222,255),(232,92,82,255)
def clump(x,y,n,sp,cols,r=8):
    for p in sorted([(y+rn.gauss(0,sp*.55),x+rn.gauss(0,sp)) for _ in range(n)]):
        if free(p[1],p[0]):flower(G,p[1],p[0],r*rn.uniform(.8,1.25),rn.choice(cols))
def rock(t,x,y,r,moss=0,dark=1):
    n=9;ph=[rn.uniform(.86,1.12) for _ in range(n)]
    def f(d,q,cx,cy):
        P=lambda z,ox=0,oy=0,fy=.72:[(cx+(ox+math.cos(i*2*math.pi/n)*z*ph[i])*q,cy+(oy+math.sin(i*2*math.pi/n)*z*fy*ph[i])*q) for i in range(n)]
        d.ellipse([cx-r*1.1*q,cy+r*.2*q,cx+r*1.25*q,cy+r*.95*q],fill=(50,70,30,70));c=lambda v:tuple(int(z*dark) for z in v)+(255,)
        d.polygon(P(r+2.2),fill=INK);d.polygon(P(r),fill=c((140,130,122)));d.polygon(P(r*.82,-r*.07,-r*.1),fill=c((176,166,155)));d.polygon(P(r*.45,-r*.2,-r*.24),fill=c((205,196,184)))
        if moss:d.polygon(P(r*.4,r*.2,-r*.2,.5),fill=(120,160,66,255))
    draw(t,x,y,r*3.2,r*3.2,f)
# beds of flowers round the tree, by the barn and along the ways
for a in np.linspace(0,2*math.pi,46,False):
    if abs(math.sin(a))<.93:
        x,y=1400+math.cos(a)*182,1318+math.sin(a)*124
        if free(x,y):flower(G,x,y,rn.uniform(8,11),rn.choice([white,pink,yel]))
for x,y in [(1240,845),(1560,865),(1180,815),(1610,835)]:clump(x,y,9,30,[pink,white,pur,red],9)
for x,y in [(1690,1190),(1250,1090),(1540,1120),(1180,1370),(1700,1450),(1030,1480),(1850,1620),(1480,1830),(1960,1090),(1030,960)]:clump(x,y,8,36,[white,pink,yel,pur],8)
clump(1290,1960,95,120,[white,pink,pur,yel,white],9) # Lola's meadow
for x,y in [(2280,1330),(2440,1500),(2300,2330),(2520,2400),(1130,2380),(2200,830),(1900,620)]:clump(x,y,12,55,[white,yel,pink],8)
for _ in range(520):
    x,y=rn.uniform(20,W-20),rn.uniform(20,H-20)
    if free(x,y):tuft(G,x,y,rn.choice([(104,148,50,255),(178,212,96,255),(92,134,48,255)]),rn.uniform(.7,1.1))
for _ in range(900):
    x,y=rn.uniform(20,W-20),rn.uniform(20,H-20)
    if free(x,y):tuft(Wd,x,y,rn.choice([(132,122,58,255),(168,150,82,255),(108,104,52,255),(190,168,98,255)]),rn.uniform(.9,1.7))
for _ in range(70):
    x,y=rn.uniform(60,W-60),rn.uniform(60,H-60)
    if free(x,y):rock(Wd,x,y,rn.uniform(10,24))
# stones and reeds by the water, in both
for t in (G,Wd):
    rn.seed(11)
    for a in (.35,.62,2.3,2.55,3.9,5.5,5.75):
        rr=285+26*math.sin(a*3+1)+17*math.sin(a*5)-4;x,y=640+math.cos(a)*rr,1690+math.sin(a)*rr/1.45;rock(t,x,y,rn.uniform(17,30),1)
# the garden
def garden(x,y,a,n):
    for i in range(n):
        yy=y+i*44
        def f(d,q,cx,cy):
            pts=[(cx+(-a/2+k*a/24)*q,cy+(-15+rn.uniform(-2,2))*q) for k in range(25)]+[(cx+(a/2-k*a/24)*q,cy+(17+rn.uniform(-2,2))*q) for k in range(25)]
            d.polygon(pts,fill=(122,74,44,255));d.line(pts+[pts[0]],fill=INK,width=int(2.4*q),joint="curve")
            d.rounded_rectangle([cx-(a/2-9)*q,cy-9*q,cx+(a/2-9)*q,cy-1*q],4*q,fill=(160,102,62,255))
        draw(G,x,yy,a+12,50,f)
        for k in range(8):
            px=x-a/2+28+k*(a-56)/7
            def l(d,q,cx,cy):
                for z in (-.8,-.45,-.1,.25,.6,.9):
                    e=17*q;d.line([(cx,cy+6*q),(cx+math.sin(z)*e,cy+6*q-math.cos(z)*e)],fill=(46,92,36,255),width=int(4.4*q));d.line([(cx,cy+6*q),(cx+math.sin(z)*e*.94,cy+6*q-math.cos(z)*e*.94)],fill=(96,166,58,255),width=int(2.5*q))
                d.ellipse([cx-5*q,cy+2*q,cx+5*q,cy+10*q],fill=(242,132,40,255),outline=INK,width=int(1.4*q))
            draw(G,px,yy-10,44,44,l)
BED=Image.new('RGBA',(w,h),(0,0,0,0));GK=G;G=BED;garden(2340,560,360,5);G=GK;BED.crop(BED.getbbox()).save(P_+'sanctuary-garden.png');print('garden',[round(v/K) for v in BED.getbbox()])
def dug(cx,cy,rx,ry):
    def f(d,q,X0,Y0):
        def blob(x,y,a,b,c,o=0):
            n=12;ph=[rn.uniform(.82,1.15) for _ in range(n)];P=lambda e:[(x+(a+e)*ph[i]*math.cos(i*2*math.pi/n),y+(b+e)*ph[i]*math.sin(i*2*math.pi/n)) for i in range(n)]
            if o:d.polygon(P(1.8*q),fill=(74,44,28,255))
            d.polygon(P(0),fill=c)
        o=list(range(64));rn.shuffle(o)
        for i in o:t=(i+rn.uniform(-.4,.4))/64*2*math.pi;z=rn.uniform(.6,1.4);blob(X0+rx*q*math.cos(t),Y0+ry*q*math.sin(t),13*q*z,9*q*z,(140,94,58,255),1)
        d.ellipse([X0-rx*q,Y0-ry*q,X0+rx*q,Y0+ry*q],fill=(114,74,45,255))
        for _ in range(230):
            t=rn.uniform(0,6.28);e=math.sqrt(rn.random())*.95;z=rn.uniform(3,11)*q;blob(X0+rx*q*e*math.cos(t),Y0+ry*q*e*math.sin(t),z,z*.66,rn.choice([(150,102,63,255),(130,86,53,255),(98,62,38,255),(166,116,74,255)]),rn.random()<.4)
    draw(G,cx,cy,rx*2+50,ry*2+50,f)
G=Image.new('RGBA',(w,h),(0,0,0,0));dug(620,800,185,95);G.crop(G.getbbox()).save(P_+'sanctuary-soil.png');print('soil',[round(v/K) for v in G.getbbox()]);G=GK
G=G.convert("RGB")
for i,(x,y) in enumerate([(0,0),(w//2,0),(0,h//2),(w//2,h//2)]):G.crop((x,y,x+w//2,y+h//2)).save(P_+f"sanctuary-floor-{i+1}.png")
Wd.convert("RGB").resize((w//2,h//2),Image.LANCZOS).save(P_+"sanctuary-floor-wild.png")
# a blob with a brushy edge, to let the green grow in
S=640;yy,xx=np.mgrid[0:S,0:S];rs=np.random.RandomState(8);nz=sum(nd.zoom(rs.rand(S//c+3,S//c+3),c,order=3)[:S,:S]*z for c,z in((90,70),(36,44),(12,26),(4,12)))
m=np.clip((S/2-76-np.hypot(xx-S/2,yy-S/2)-nz+76+0)/10,0,1);Image.fromarray(np.dstack([np.full((S,S,3),255),m*255]).astype("uint8"),"RGBA").save(P_+"sanctuary-blob.png")

# ---- pieces that stand on it ----
def sz(m,h):m=m.crop(m.getbbox());return m.convert("RGBa").resize((round(m.width*h/m.height),h),Image.LANCZOS).convert("RGBA")
def keyany(n):
    a=np.asarray(Image.open(A+n+".png").convert("RGB")).astype(float);c=a[5,5];print(n,c)
    if c[0]>c[1]: # drawn on magenta
        q=np.minimum(a[...,0],a[...,2])-a[...,1];z=np.clip(1-(q-20)/60,0,1);lim=a[...,1]+20
        sp=q>0;a[...,0]=np.where(sp&(z<1),np.minimum(a[...,0],lim),a[...,0]);a[...,2]=np.where(sp&(z<1),np.minimum(a[...,2],lim),a[...,2])
    return Image.fromarray(np.dstack([a,z*255]).astype("uint8"),"RGBA")
if not os.path.exists(A+'sanctuary-tree.png'):  # until the Friendship Tree is drawn
    big=keyany("map-forest-tree");big=sz(big,1000)
    a=np.asarray(big).astype(float);r=a[...,:3];gm=(r[...,1]>r[...,0]*1.02)[...,None];r=np.where(gm,r*np.array([1.28,1.10,.62])+np.array([12,10,0]),r);big=Image.fromarray(np.dstack([np.clip(r,0,255),a[...,3]]).astype("uint8"),"RGBA");big.save(P_+"sanctuary-tree.png")
bush=sz(im("Places/forest-bush"),200).resize((230,190),Image.LANCZOS)
b=bush.copy();be=sz(im("Food/berries"),54)
for x,y in [(38,40),(104,22),(160,58),(64,104),(128,112)]:b.alpha_composite(be,(x,y))
b.save(P_+"sanctuary-berries.png")
g=np.asarray(bush).astype(float);l=g[...,:3].mean(2,keepdims=True);Image.fromarray(np.dstack([np.clip((l*.5+g[...,:3]*.5)*np.array([1.30,1.02,.74])+14,0,255),g[...,3]]).astype("uint8"),"RGBA").save(P_+"sanctuary-bramble.png")
# a sunflower of our own
q=4;L=Image.new("RGBA",(130*q,230*q),(0,0,0,0));d=ImageDraw.Draw(L);I=(74,42,32,255)
d.line([(65*q,60*q),(62*q,140*q),(66*q,226*q)],fill=I,width=12*q,joint="curve");d.line([(65*q,60*q),(62*q,140*q),(66*q,224*q)],fill=(96,158,60,255),width=7*q,joint="curve")
for s,y in((-1,150),(1,176)):
    t=[(64,y),(64+s*26,y-24),(64+s*54,y-12),(64+s*34,y+10)];d.polygon([(a*q,b*q) for a,b in t],fill=(110,176,66,255));d.line([(a*q,b*q) for a,b in t+[t[0]]],fill=I,width=3*q,joint="curve")
for o,c,e in((2.6,I,0),(0,(255,196,46,255),0),(0,(255,221,92,255),.5)):
    for k in range(14):
        a=(k+e)*2*math.pi/14;rr=(40 if not e else 31);x,y=65+math.cos(a)*rr,56+math.sin(a)*rr;P=Image.new("RGBA",(44*q,26*q),(0,0,0,0));ImageDraw.Draw(P).ellipse([(22-17-o)*q,(13-8.5-o)*q,(22+17+o)*q,(13+8.5+o)*q],fill=c);P=P.rotate(-math.degrees(a),expand=True,resample=Image.BICUBIC);L.alpha_composite(P,(int(x*q-P.width/2),int(y*q-P.height/2)))
d=ImageDraw.Draw(L);d.ellipse([(65-25)*q,(56-25)*q,(65+25)*q,(56+25)*q],fill=(112,66,34,255),outline=I,width=3*q);rn=random.Random(2)
for _ in range(60):
    a,e=rn.random()*6.28,math.sqrt(rn.random())*19;x,y=65+math.cos(a)*e,56+math.sin(a)*e;d.ellipse([(x-2)*q,(y-2)*q,(x+2)*q,(y+2)*q],fill=(160,104,54,255))
L.resize((130,230),Image.LANCZOS).save(P_+"sanctuary-sunflower.png")
