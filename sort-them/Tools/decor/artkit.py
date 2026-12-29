import json, os, random, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
H=os.path.dirname(os.path.abspath(__file__)); P=os.path.join(H,'..','..','Assets','_Game','Art','Textures')
SZ=4096; random.seed(7)
F=lambda n,s: ImageFont.truetype(os.path.join(H,'fonts',n+'.ttf'),s)
SLAB,LOB,BEB,BUN,BAN,MARK='AlfaSlabOne-Regular','Lobster-Regular','BebasNeue-Regular','Bungee-Regular','Bangers-Regular','PermanentMarker-Regular'
RED=(196,46,38);CREAM=(243,229,196);NAVY=(28,52,92);TEAL=(52,140,134);YEL=(240,180,48);INK=(38,34,34);GREEN=(62,122,66);WHITE=(248,246,238);ORANGE=(224,112,40)
icons=Image.open(os.path.join(P,'SignIcons.png')).convert('RGBA')
def car(i,w):
    c=icons.crop((i%4*1024,i//4*512,i%4*1024+1024,i//4*512+512)); c=c.crop(c.getbbox()); return c.resize((w,int(c.height*w/c.width)),Image.LANCZOS)
def text(d,xy,s,font,size,fill,maxw=None,stroke=0,sf=None):
    f=F(font,size)
    while maxw and d.textlength(s,font=f)>maxw: size-=2; f=F(font,size)
    d.text(xy,s,font=f,fill=fill,anchor='mm',stroke_width=stroke,stroke_fill=sf)
def paste(im,c,cx,cy): im.paste(c,(int(cx-c.width/2),int(cy-c.height/2)),c)
def wear(im,k=1.0):
    w,h=im.size; n=Image.effect_noise((w//6,h//6),60).resize((w,h),Image.BICUBIC); im=Image.composite(im,Image.eval(im,lambda v:int(v*.86)),n.point(lambda v:255 if v>104 else 120))
    d=ImageDraw.Draw(im)
    for _ in range(int(46*k)):
        e=random.random(); x,y=(random.random()*w,random.choice((random.random()*14,h-random.random()*14))) if e<.5 else (random.choice((random.random()*14,w-random.random()*14)),random.random()*h)
        r=random.uniform(2,9); d.ellipse((x-r*1.5,y-r,x+r*1.5,y+r),fill=random.choice(((112,72,48),(134,88,56),(92,66,52))))
    return im
def base(w,h,bg,b1,b2,r=40):
    im=Image.new('RGB',(w,h),b1); d=ImageDraw.Draw(im); d.rounded_rectangle((14,14,w-14,h-14),r,fill=b2); d.rounded_rectangle((26,26,w-26,h-26),r-8,fill=bg); return im,d
def checker(d,x0,y0,x1,y1,n,a=INK,b=WHITE):
    s=(y1-y0)/n; m=round((x1-x0)/s); s2=(x1-x0)/m
    for i in range(m):
        for j in range(n): d.rectangle((x0+i*s2,y0+j*s,x0+(i+1)*s2,y0+(j+1)*s),fill=a if (i+j)%2 else b)
def wood(c,dk,n):
    im=Image.new('RGB',(512,512),c); d=ImageDraw.Draw(im)
    for _ in range(n):
        x=random.random()*512; k=random.uniform(-dk,dk); w=random.choice((2,3,5)); pts=[(x+math.sin(y/90+x)*5,y) for y in range(0,513,32)]; d.line(pts,fill=tuple(max(0,min(255,int(v+k))) for v in c),width=w)
    return im.filter(ImageFilter.GaussianBlur(1.2))
def burst(d,cx,cy,rad,c,n=24):
    for i in range(0,n,2):
        a,b=2*math.pi*i/n,2*math.pi*(i+1)/n; d.polygon(((cx,cy),(cx+rad*math.cos(a),cy+rad*math.sin(a)),(cx+rad*math.cos(b),cy+rad*math.sin(b))),fill=c)
def star(d,cx,cy,r1,c,n=12,k=.74):
    d.polygon([(cx+(r1 if i%2 else r1*k)*math.cos(math.pi*i/n),cy+(r1 if i%2 else r1*k)*math.sin(math.pi*i/n)) for i in range(2*n)],fill=c)
def lighter(c,k): return tuple(max(0,min(255,int(v*k))) for v in c)
