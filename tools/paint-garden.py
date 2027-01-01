"""Paints what grows at the Sanctuary: the sunflowers, the carrots in their bed, the tilled soil, the fence and the log.
   The carrots and the log are made from their drawn pictures in unity/ArtSource.
   python tools/paint-garden.py [folder for everything, to look at it first]"""
import sys,os,math,random
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
from scipy import ndimage as nd
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','unity')
A=os.path.join(ROOT,'ArtSource','');P=os.path.join(ROOT,'Assets','HappyHerd','Resources','Places','')
out=sys.argv[1]+'/' if len(sys.argv)>1 else P
INK=(74,42,32,255);Q=4
def small(im,w):return im.convert('RGBa').resize((w,round(im.height*w/im.width)),Image.LANCZOS).convert('RGBA')
def save(im,name,w=None):
    im=im.crop(im.getbbox());im=small(im,w) if w else im;im.save(out+'sanctuary-'+name+'.png');print(name,im.size)
def key(name):  # off its green
    a=np.asarray(Image.open(A+name+'.png').convert('RGB')).astype(np.float32);k=a[...,1]-np.maximum(a[...,0],a[...,2])
    al=1-np.clip((k-70)/110,0,1);c=(a-(1-al[...,None])*np.array([0,255,0]))/np.maximum(al,.05)[...,None]
    edge=nd.binary_dilation(al<.99,iterations=3);o=c[...,1]-np.maximum(c[...,0],c[...,2]);c[...,1]=np.where(edge&(o>0),c[...,1]-o,c[...,1])
    return Image.fromarray(np.dstack([np.clip(c,0,255),al*255]).astype('uint8'),'RGBA')

# ---- soft shapes: a mask gives the ink round it, the colour and the light ----
def shape(size,pts):
    m=Image.new('L',size,0);ImageDraw.Draw(m).polygon([(x,y) for x,y in pts],fill=255);return m
def ink(layer,m,r,col=INK):
    k=int(r)|1;e=m.filter(ImageFilter.GaussianBlur(k*.5)).point(lambda v:255 if v>18 else 0).filter(ImageFilter.GaussianBlur(1.2));layer.paste(Image.new('RGBA',m.size,col),(0,0),e)
def fill(layer,m,col):layer.paste(Image.new('RGBA',m.size,tuple(col)+(255,)),(0,0),m)
def both(a,b):return Image.fromarray(np.minimum(np.asarray(a),np.asarray(b)))

def petal(a,r0,r1,wide,cx,cy,fx=1,fy=1,n=22):
    L=[];R=[]
    for i in range(n+1):
        t=i/n;w=wide*math.sin(math.pi*min(1,t*.86+.14)**.9)**.75 if t<1 else 0;r=r0+(r1-r0)*t
        L.append((r,w));R.append((r,-w))
    return [(cx+(r*math.cos(a)-w*math.sin(a))*fx,cy+(r*math.sin(a)+w*math.cos(a))*fy) for r,w in L+R[::-1]]
def flowerhead(layer,cx,cy,r,fx,fy,rn,turn=0):
    S=layer.size;dr=r*.50
    for ring,(n,r1,w,base,light) in enumerate([(15,1.0,.185,(240,160,32),(252,190,52)),(14,.90,.175,(250,186,44),(255,222,92))]):
        o=list(range(n));rn.shuffle(o)
        for i in o:
            a=(i+ring*.5)*2*math.pi/n+rn.uniform(-.06,.06);e=r*r1*rn.uniform(.94,1.05)
            pt=petal(a,dr*.6,e,r*w,cx,cy,fx,fy);m=shape(S,pt);ink(layer,m,r*.045);fill(layer,m,base)
            s=shape(S,petal(a-.045,dr*.9,e*.95,r*w*.62,cx-r*.012,cy-r*.02,fx,fy));fill(layer,both(m,s),light)
            d=ImageDraw.Draw(layer);d.line([(cx+math.cos(a)*dr*1.05*fx,cy+math.sin(a)*dr*1.05*fy),(cx+math.cos(a)*e*.68*fx,cy+math.sin(a)*e*.68*fy)],fill=(214,128,26,255),width=max(2,int(r*.018)))
    # its heart: a rim, a dome and the seeds in their spirals
    ox,oy=cx+turn*r*.07,cy
    def disc(z,x=0,y=0):return shape(S,[(ox+x+math.cos(t)*z*fx,oy+y+math.sin(t)*z*fy) for t in np.linspace(0,2*math.pi,72)])
    m=disc(dr);ink(layer,m,r*.05);fill(layer,m,(92,52,28));fill(layer,both(m,disc(dr*.95,-dr*.04,-dr*.06)),(122,72,36));fill(layer,disc(dr*.62,-dr*.03,-dr*.05),(98,56,30))
    d=ImageDraw.Draw(layer)
    for k in range(150):
        e=dr*.92*math.sqrt((k+.5)/150);t=k*2.39996;x,y=ox+math.cos(t)*e*fx,oy+math.sin(t)*e*fy;z=r*(.014+.012*e/dr)
        lit=(-math.cos(t)*.5-math.sin(t)*.7)*e/dr;c=(206,140,66) if lit>.25 else (168,106,52) if lit>-.25 else (132,80,42)
        if e<dr*.34:c=(150,140,58) if lit>0 else (116,110,46)
        d.ellipse([x-z*fx,y-z*fy,x+z*fx,y+z*fy],fill=c+(255,))
def leaf(layer,x,y,a,long,wide,dark=False):
    S=layer.size;n=26;up=[];dn=[]
    for i in range(n+1):
        t=i/n;w=wide*(math.sin(math.pi*t**.62)**.85 if 0<t<1 else 0)*(1+.05*math.sin(t*34));bend=-.16*long*math.sin(t*math.pi*.9)
        up.append((t*long,bend-w));dn.append((t*long,bend+w*.92))
    T=lambda q:(x+q[0]*math.cos(a)-q[1]*math.sin(a)*(1 if math.cos(a)>0 else -1),y+q[0]*math.sin(a)+q[1]*abs(math.cos(a)))
    m=shape(S,[T(q) for q in up+dn[::-1]]);ink(layer,m,9);fill(layer,m,(74,134,54) if not dark else (58,112,48))
    mid=[(t*long,-.16*long*math.sin(t*math.pi*.9)) for t in np.linspace(0,.94,14)]
    fill(layer,both(m,shape(S,[T((q[0]+4,q[1]+7)) for q in up]+[T(q) for q in mid[::-1]])),(118,178,76) if not dark else (84,144,60))
    d=ImageDraw.Draw(layer);v=(50,96,42,255);d.line([T(q) for q in mid],fill=v,width=6,joint='curve')
    for t in (.24,.42,.60,.76):
        b=(t*long,-.16*long*math.sin(t*math.pi*.9));w=wide*math.sin(math.pi*t**.62)*.62
        for s in(-1,1):d.line([T(b),T((b[0]+long*.12,b[1]+s*w))],fill=v,width=4)
def sunflower(seed,fx,fy,lean,r,tall,turn,leaves):
    rn=random.Random(seed);W,H=230*Q,380*Q;L=Image.new('RGBA',(W,H),(0,0,0,0));x0,y0=W/2,H-12*Q;hx,hy=W/2+lean*Q,H-tall*Q
    stem=[(x0+(hx-x0)*t**2.2+math.sin(t*3)*5*Q,y0+(hy-y0)*t) for t in np.linspace(0,1,30)]
    def band(w0,w1,o=0):return [(x-(w0+(w1-w0)*i/29)*Q+o*Q,y) for i,(x,y) in enumerate(stem)]+[(x+(w0+(w1-w0)*i/29)*Q+o*Q,y) for i,(x,y) in reversed(list(enumerate(stem)))]
    at=lambda t:stem[int(t*29)]
    for t,s,l,w,a in leaves:
        if a<0:x,y=at(t);leaf(L,x,y,(math.pi-a if s<0 else a)*1.0 if s>0 else math.pi+(-a),l*Q,w*Q,True)
    m=shape((W,H),band(7.5,5));ink(L,m,10);fill(L,m,(78,136,50));fill(L,both(m,shape((W,H),band(4,2.6,-1.8))),(128,186,80))
    for t,s,l,w,a in leaves:
        if a>=0:x,y=at(t);leaf(L,x,y,a if s>0 else math.pi-a,l*Q,w*Q)
    # green sepals behind the head, then the head
    for k in range(9):
        a=k*2*math.pi/9+.3;m=shape((W,H),petal(a,r*.4*Q,r*1.0*Q,r*.16*Q,hx,hy,fx*.94,fy*.94));ink(L,m,8);fill(L,m,(88,146,56))
    flowerhead(L,hx,hy,r*Q,fx,fy,rn,turn);return L
Ls=[(.18,-1,74,24,.10),(.30,1,80,26,.16),(.48,-1,66,21,.22),(.60,1,58,18,.05)]
save(sunflower(3,1,.96,4,68,300,0,Ls),'sunflower',240)
save(sunflower(8,.84,.97,-20,64,284,-1,[(.14,1,78,25,.12),(.28,-1,82,26,.14),(.47,1,64,20,.20),(.60,-1,54,17,.08)]),'sunflower-2',240)
save(sunflower(5,.95,.86,14,54,236,1,[(.20,-1,70,23,.05),(.36,1,74,24,.12),(.56,-1,56,17,.18)]),'sunflower-3',210)

# ---- carrots: the drawn one, upright in a little heap of soil, its leaves in two sizes ----
c=key('food-carrot');c=c.crop(c.getbbox());big=Image.new('RGBA',(1400,1400),(0,0,0,0));big.alpha_composite(c,(700-c.width//2,700-c.height//2));up=big.rotate(43,resample=Image.BICUBIC);up=up.crop(up.getbbox())
def carrot(mirror,turn):
    W,H=680,520;L=Image.new('RGBA',(W,H),(0,0,0,0));top=up.crop((0,0,up.width,470))
    leaves=up.crop((0,0,up.width,300)).copy()
    back=leaves.transpose(Image.FLIP_LEFT_RIGHT) if not mirror else leaves
    a=np.asarray(back).astype(float);a[...,:3]*=.84;back=Image.fromarray(a.astype('uint8'),'RGBA')
    for d,x in((24,-58),(-24,58)):
        b=back.rotate(d,expand=True,resample=Image.BICUBIC);L.alpha_composite(b,(max(0,W//2-b.width//2+x),60))
    f=top.transpose(Image.FLIP_LEFT_RIGHT) if mirror else top;p=Image.new('RGBA',(f.width+120,f.height),(0,0,0,0));p.alpha_composite(f,(60,0));f=p.rotate(turn,resample=Image.BICUBIC,center=(f.width/2,f.height));L.alpha_composite(f,(W//2-f.width//2,10))
    # the heap
    rn=random.Random(4+mirror);S=(W,H);n=40;pts=[(W/2+math.cos(t)*190*rn.uniform(.94,1.06),H-76+math.sin(t)*54*rn.uniform(.9,1.1)) for t in np.linspace(0,2*math.pi,n,False)]
    m=shape(S,pts).filter(ImageFilter.GaussianBlur(7)).point(lambda v:255 if v>127 else 0).filter(ImageFilter.GaussianBlur(1))
    keep=np.asarray(L).copy();keep[H-62:,:,3]=0;yy,xx=np.mgrid[0:H,0:W];keep[...,3]=np.where((yy>H-100)&(((xx-W/2)/118.)**2+((yy-(H-100))/30.)**2>1),0,keep[...,3]);L=Image.fromarray(keep,'RGBA');front=Image.new('RGBA',S,(0,0,0,0));ink(front,m,13);fill(front,m,(112,68,40));fill(front,both(m,shape(S,[(x-8,y-15) for x,y in pts])),(146,94,56))
    d=ImageDraw.Draw(front)
    for _ in range(15):
        t,e=rn.random()*6.28,rn.random()**.5*.8;x,y=W/2+math.cos(t)*e*175,H-76+math.sin(t)*e*42;z=rn.uniform(7,15);d.ellipse([x-z,y-z*.62,x+z,y+z*.62],fill=rn.choice([(168,112,68,255),(96,58,35,255),(128,80,48,255)]))
    hole=shape(S,[(W/2+math.cos(t)*118,H-100+math.sin(t)*30) for t in np.linspace(0,6.283,40)]);behind=Image.new('RGBA',S,(0,0,0,0));behind.alpha_composite(front)
    fa=np.asarray(front).copy();yy=np.mgrid[0:H,0:W][0];cut=(np.asarray(hole)>127)|(yy<H-106);fa[...,3]=np.where(cut,0,fa[...,3]);front=Image.fromarray(fa,'RGBA')
    o=Image.new('RGBA',S,(0,0,0,0));o.alpha_composite(behind);ImageDraw.Draw(o).ellipse([W/2-122,H-128,W/2+122,H-68],fill=(74,44,28,255));o.alpha_composite(L);o.alpha_composite(front);return o
save(carrot(0,0),'carrot',150);save(carrot(1,3),'carrot-2',150)

# ---- tilled soil: long soft ridges, lit from above, with a crumbly rim ----
def plot(name,w,h,rows,seed):
    z=2;W,H=(w+28)*z,(h+28)*z;rs=np.random.RandomState(seed);rn=random.Random(seed)
    def noise(s):return nd.zoom(rs.rand(H//s+4,W//s+4),s,order=3)[:H,:W]-.5
    Y,X=np.mgrid[0:H,0:W].astype(np.float32);n1,n2,n3=noise(64),noise(22),noise(7)
    x=(X-W/2)/(w*z/2);y=(Y-H/2)/(h*z/2);far=(np.abs(x)**7+np.abs(y)**7)**(1/7.)+n1*.05+n2*.05+n3*.02
    m=np.clip((1-far)*h*z/2/1.2,0,1);rim=np.clip((1.0-far)*h*z/2/(4.2*z),0,1)
    p=((y+1)/2*rows+n1*.10+n2*.07)%1;ridge=.5-.5*np.cos(2*np.pi*p)   # 0 in the furrow, 1 on top
    v=ridge*.9+.35*np.sin(2*np.pi*p)*-1*-1+n2*.25+n3*.35
    c=np.zeros((H,W,3),np.float32)+np.array([104,62,38])
    def lay(c,t,col,s=.05):a=np.clip((v-t)/s,0,1)[...,None];return c*(1-a)+np.array(col)*a
    c=lay(c,.10,(122,75,45));c=lay(c,.48,(142,90,54));c=lay(c,.92,(164,108,66),.07);c=lay(c,1.22,(182,124,78),.06)
    edge=np.clip((1-far)*h*z/2/(11*z),0,1)[...,None];c=c*(.80+.20*edge);c=c*rim[...,None]+np.array(INK[:3])*(1-rim[...,None])
    im=Image.fromarray(np.dstack([np.clip(c,0,255),m*255]).astype('uint8'),'RGBA');d=ImageDraw.Draw(im)
    def clod(x,y,r,col,o=True):
        q=[(x+math.cos(i*.785)*r*rn.uniform(.8,1.15),y+math.sin(i*.785)*r*.68*rn.uniform(.8,1.15)) for i in range(8)]
        d.polygon(q,fill=col)
        if o:d.line(q+q[:1],fill=INK,width=int(1.6*z),joint='curve')
        d.polygon([(a*.5+x*.5-r*.14,b*.5+y*.5-r*.16) for a,b in q],fill=tuple(min(255,int(k*1.16)) for k in col[:3])+(255,))
    for _ in range(w*h//1300):
        a,b=rn.uniform(-.93,.93),rn.uniform(-.9,.9);clod(W/2+a*w*z/2,H/2+b*h*z/2,rn.uniform(1.6,4.2)*z,rn.choice([(150,98,60,255),(126,78,48,255),(112,68,41,255)]),False)
    for i in range(int((w+h)/15)):
        t=(i+rn.random()*.7)/int((w+h)/15)*2*math.pi;k=(abs(math.cos(t))**7+abs(math.sin(t))**7)**(-1/7.);clod(W/2+math.cos(t)*k*w*z/2*.985,H/2+math.sin(t)*k*h*z/2*.975,rn.uniform(4,8.5)*z,rn.choice([(138,88,54,255),(150,98,60,255),(124,76,46,255)]))
    save(im,name,int((w+20)*1.35))
plot('garden',420,236,4,6);plot('sunflower-bed',470,238,3,9)

# ---- a low fence, one length of it ----
W,H=236*Q,86*Q;L=Image.new('RGBA',(W,H),(0,0,0,0));rn=random.Random(3)
def plank(x0,y0,x1,y1,cap=0):
    S=(W,H);hor=x1-x0>y1-y0;n=12;p=[]
    if hor:p=[(x0+(x1-x0)*i/n,y0+rn.uniform(-1,1)*Q) for i in range(n+1)]+[(x1-(x1-x0)*i/n,y1+rn.uniform(-1,1)*Q) for i in range(n+1)]
    else:p=[(x0,y0+cap*.5),((x0+x1)/2-2*Q,y0-cap*.3),(x1,y0+cap*.4)]+[(x1+rn.uniform(-.7,.7)*Q,y0+(y1-y0)*i/6) for i in range(1,7)]+[(x0+rn.uniform(-.7,.7)*Q,y1-(y1-y0)*i/6) for i in range(0,6)]
    m=shape(S,p);ink(L,m,11);fill(L,m,(150,96,56))
    o=3.2*Q;fill(L,both(m,shape(S,[(x-(0 if hor else o),y-(o if hor else 0)) for x,y in p])),(188,128,78))
    d=ImageDraw.Draw(L)
    for _ in range(5 if hor else 2):
        if hor:a=rn.uniform(x0+8*Q,x1-60*Q);b=rn.uniform(y0+3*Q,y1-4*Q);d.line([(a,b),(a+rn.uniform(18,50)*Q,b+rn.uniform(-1,1)*Q)],fill=(134,84,48,255),width=5)
        else:a=rn.uniform(x0+4*Q,x1-5*Q);b=rn.uniform(y0+10*Q,y1-30*Q);d.line([(a,b),(a,b+rn.uniform(10,24)*Q)],fill=(134,84,48,255),width=5)
for y in(24,48):plank(6*Q,y*Q,230*Q,(y+12)*Q)
for x in(12,104,196):plank(x*Q,8*Q,(x+22)*Q,80*Q,8*Q)
save(L,'fence',260)

# ---- the log, lying ----
l=key('forest-log');l=l.crop(l.getbbox()).rotate(90,expand=True);save(l,'log',520)
