"""Cuts the Sanctuary's drawings (unity/ArtSource, made with Gemini) from their backdrops and sizes them for the game.
   python tools/cut-sanctuary.py [folder for everything, to look at it first]"""
import sys
from PIL import Image, ImageDraw
import numpy as np
A='unity/ArtSource/';R='unity/Assets/HappyHerd/Resources/'
out=sys.argv[1] if len(sys.argv)>1 else None

def cut(name):
    im=Image.open(A+name+'.png').convert('RGB');a=np.asarray(im).astype(np.float32);r,g,b=a[...,0],a[...,1],a[...,2]
    magenta=r[5,5]>g[5,5];pig='pig' in name
    key=np.minimum(r,b)-g if magenta else g-np.maximum(r,b)
    full=np.median(key[:20])*.86;low=40 if magenta else 30
    al=1-np.clip((key-low)/(full-low),0,1);back=np.median(a[:20].reshape(-1,3),0)
    c=np.where((al<.999)[...,None],(a-(1-al[...,None])*back)/np.maximum(al,.05)[...,None],a)
    if magenta:
        over=np.minimum(c[...,0],c[...,2])-c[...,1];f=over>12
        for k in(0,2):c[...,k]=np.where(f,c[...,k]-over*.9,c[...,k])
    else:
        over=c[...,1]-np.maximum(c[...,0],c[...,2]);c[...,1]=np.where(over>(0 if pig else 14),c[...,1]-over,c[...,1])
    c=np.clip(c,0,255);c[al<=0]=(74,42,32)
    o=Image.fromarray(np.dstack([c,al*255]).astype(np.uint8),'RGBA')
    x,y,X,Y=Image.fromarray((al>.5).astype(np.uint8)*255).getbbox()
    return o.crop((x-3,y-3,X+3,Y+3)),(x-3,y-3)

def save(im,name,wide=None):
    if wide:im=im.convert('RGBa').resize((wide,round(im.height*wide/im.width)),Image.LANCZOS).convert('RGBA')
    im.save((out+'/'+name.split('/')[-1] if out else R+name)+'.png');print(name,im.size)

for p in('asleep','digging','swimming','rolling','leaping'):save(cut('pig-'+p)[0],'Characters/pig-'+p,600)
save(cut('sanctuary-tree')[0],'Places/sanctuary-tree')
save(cut('sanctuary-shelter')[0],'Places/sanctuary-shelter',640)

# the bridge in two layers: she walks between its rails
im,(ox,oy)=cut('sanctuary-bridge');q=4;m=Image.new('L',(im.width*q,im.height*q),0);d=ImageDraw.Draw(m)
half=[[(104,536),(130,530),(154,540),(165,640),(187,770),(160,783),(134,776),(122,640)],   # posts
      [(337,494),(360,485),(386,494),(394,676),(371,684),(354,678)],
      [(80,574),(108,568),(108,604),(86,606)],[(146,556),(345,513),(347,546),(150,590)],  # rails
      [(154,634),(345,540),(347,566),(158,660)],
      [(374,512),(512,507),(512,541),(376,542)],[(382,572),(512,572),(512,600),(382,604)]]
for poly in half:
    d.polygon([((x-ox)*q,(y-oy)*q) for x,y in poly],fill=255);d.polygon([((1024-x-ox)*q,(y-oy)*q) for x,y in poly],fill=255)
m=np.asarray(m.resize(im.size,Image.LANCZOS)).astype(float)/255
a=np.asarray(im).astype(float);f=a.copy();f[...,3]*=m;f=Image.fromarray(f.astype(np.uint8),'RGBA')
save(im,'Places/sanctuary-bridge',640);save(f,'Places/sanctuary-bridge-front',640)
