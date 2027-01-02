"""Cuts the carer, the vet and what they need (unity/ArtSource, made with Gemini on magenta) and sizes them for the game:
   both standing, walking and kneeling, the six foods, the bowl in two layers, the full bowl of the buttons, the sore foot
   and the healthy one in pieces, the vet's tools, and the truck with nobody at its wheel.
   python tools/cut-care.py [folder for everything, to look at it first]"""
import sys
from PIL import Image,ImageDraw,ImageFilter
import numpy as np
A='unity/ArtSource/';R='unity/Assets/HappyHerd/Resources/'
out=sys.argv[1] if len(sys.argv)>1 else None

def cut(name):
    im=Image.open(A+name+'.png').convert('RGB')
    if im.width!=1024:im=im.resize((1024,1024),Image.LANCZOS)
    a=np.asarray(im).astype(np.float32);key=np.minimum(a[...,0],a[...,2])-a[...,1]
    full=np.median(key[:20])*.86;low=40;al=1-np.clip((key-low)/(full-low),0,1);back=np.median(a[:20].reshape(-1,3),0)
    c=np.where((al<.999)[...,None],(a-(1-al[...,None])*back)/np.maximum(al,.05)[...,None],a)
    over=np.minimum(c[...,0],c[...,2])-c[...,1];f=over>12
    for k in(0,2):c[...,k]=np.where(f,c[...,k]-over*.9,c[...,k])
    c=np.clip(c,0,255);c[al<=0]=(74,42,32)
    return Image.fromarray(np.dstack([c,al*255]).astype(np.uint8),'RGBA')

def box(im):return Image.fromarray((np.asarray(im)[...,3]>127).astype(np.uint8)*255).getbbox()
def sized(im,w,h):return im.convert('RGBa').resize((w,h),Image.LANCZOS).convert('RGBA')
def save(im,name):
    im.save((out+'/'+name.split('/')[-1] if out else R+name)+'.png');print(name,im.size);return im

# The carer and the vet: one crop and one size for all, so a head stays as big; kneeling, the knees are on the ground.
L,RI,T,B=195,845,84,953
for n in[w+'-'+p for w in('carer','vet') for p in('stand','walk-1','walk-2','kneel')]:
    im=cut(n);foot=box(im)[3];o=Image.new('RGBA',(RI-L,B-T),(74,42,32,0))
    o.paste(im.crop((L,0,RI,1024)),(0,B-T-3-foot));save(sized(o,round((RI-L)*512/(B-T)),512),'Characters/'+n)

# The foods, each in the middle of a square.
sheet=cut('dinner-foods');food={}
for i,n in enumerate(('pellets','lettuce','pumpkin','bread','green-potato','chocolate')):
    x,y=(0,370,670)[i%3],i//3*512;im=sheet.crop((x,y,(370,670,1024)[i%3],y+512));im=im.crop(box(im))
    s=240/max(im.size);w,h=round(im.width*s),round(im.height*s);o=Image.new('RGBA',(256,256),(74,42,32,0))
    o.paste(sized(im,w,h),((256-w)//2,(256-h)//2));food[n]=save(o,'Food/'+n)

# The bowl: all of it, and its front, which covers the foot of what lies in it.
im=cut('dinner-bowl');a=np.asarray(im).copy();y,x=np.mgrid[:1024,:1024]
edge=421+76*np.sqrt(np.clip(1-((x-512)/227.)**2,0,1));front=a.copy();front[...,3]=a[...,3]*np.clip(y-edge+2,0,1)
b=box(im);b=(b[0]-3,b[1]-3,b[2]+3,b[3]+3);w,h=320,round(320*(b[3]-b[1])/(b[2]-b[0]))
whole=save(sized(im.crop(b),w,h),'Places/dinner-bowl');front=save(sized(Image.fromarray(front,'RGBA').crop(b),w,h),'Places/dinner-bowl-front')

# A full bowl, for the buttons and the bubbles.
o=Image.new('RGBA',(340,340),(74,42,32,0));o.alpha_composite(whole,(10,340-h-4))
for n,x,y,s in(('lettuce',20,6,190),('pumpkin',150,26,170),('pellets',92,96,160)):o.alpha_composite(sized(food[n],s,s),(x,y))
o.alpha_composite(front,(10,340-h-4));save(sized(o,256,256),'Food/dinner')

# The foot: the healthy one, each of its hooves by itself (drawn longer, they are the overgrown ones), and the sore one
# with the mud, which is wiped off it, and its stone by itself.
X,Y,X2,Y2=170,400,790,880;FW,FH=465,360
well,sore=cut('foot-well'),cut('foot-sore')
def piece(im,points,blur=1.2):
    m=Image.new('L',(4096,4096),0);ImageDraw.Draw(m).polygon([(x*4,y*4) for x,y in points],fill=255)
    a=np.asarray(im).copy();a[...,3]=a[...,3]*(np.asarray(m.resize((1024,1024),Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))).astype(float)/255);return Image.fromarray(a,'RGBA')
foot=lambda im,n:save(sized(im.crop((X,Y,X2,Y2)),FW,FH),'Places/'+n)
foot(well,'foot-well');foot(sore,'foot-sore')
foot(piece(well,[(300,606),(322,603),(350,608),(374,630),(389,660),(394,690),(384,712),(366,760),(340,784),(262,786),(214,776),(216,740),(250,670)]),'foot-hoof-1')
foot(piece(well,[(410,668),(432,654),(470,649),(505,653),(540,672),(566,704),(581,740),(577,778),(520,815),(430,842),(352,836),(340,815),(352,770),(380,715)]),'foot-hoof-2')
st=piece(sore,[(306,735),(318,708),(352,690),(382,690),(396,704),(388,730),(370,772),(350,784),(318,782)]);st=st.crop((300,684,402,788));save(sized(st,102,104),'Places/foot-stone')

# His things, each in the middle of a square, and the foot as a small sign.
sheet=cut('vet-tools')
for i,n in enumerate(('Icons/vet-brush','Icons/vet-trimmer','Icons/vet-file','Food/apple-medicine')):
    x,y=i%2*512,i//2*512;im=sheet.crop((x,y,x+512,y+512));im=im.crop(box(im));k=240/max(im.size);w,h=round(im.width*k),round(im.height*k)
    o=Image.new('RGBA',(256,256),(74,42,32,0));o.paste(sized(im,w,h),((256-w)//2,(256-h)//2));save(o,n)
save(sized(well.crop((180,330,800,950)),128,128),'Icons/vet-foot')

# The Sanctuary's truck: the vet walks about there, so its window is empty, as it was drawn.
t=Image.open(R+'Places/farm-truck.png').convert('RGBA');c=Image.open(R+'Places/getaway-pickup.png').convert('RGBA');src=Image.open(A+'getaway-pickup.png').convert('RGB');a=np.asarray(src).astype(int)
bx=Image.fromarray(((a[...,1]-np.maximum(a[...,0],a[...,2])<90)*255).astype(np.uint8)).getbbox();cb=c.getchannel('A').point(lambda v:255*(v>127)).getbbox();k=(cb[2]-cb[0])/(bx[2]-bx[0])
plain=src.resize((round(1024*k),round(1024*k)),Image.LANCZOS);dx,dy=round(bx[0]*k)-cb[0],round(bx[1]*k)-cb[1];down=t.height-c.height
win=(428,60,566,192);m=Image.new('L',t.size,0);ImageDraw.Draw(m).rounded_rectangle(win,10,fill=255);m=m.filter(ImageFilter.GaussianBlur(2))
p=plain.crop((dx,dy-down,dx+t.width,dy-down+t.height)).convert('RGBA');o=t.copy();o.paste(p,(0,0),m);o.putalpha(t.getchannel('A'));save(o,'Places/sanctuary-truck')
