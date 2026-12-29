from artkit import *
SZ=2048; R={}
def add(n,im): R[n]=im.convert('RGB')
def fill(a,b): return ImageChops.multiply(a,b)
def cloth(im):
    im=im.resize((288,603),Image.LANCZOS); w,h=im.size; n=Image.effect_noise((w,h),26); im=Image.blend(im,Image.merge('RGB',(n,n,n)),.05); d=ImageDraw.Draw(im); d.rectangle((0,0,w,16),fill=(40,34,34)); return im
def oldcar(d,cx,cy,s,c,k):
    P=lambda q:[(cx+x*s,cy+y*s) for x,y in q]
    d.polygon(P([(-100,2),(-92,-12),(-40,-20),(-22,-34),(-4,-36),(10,-22),(20,-20),(34,-32),(46,-22),(80,-16),(104,-4),(104,8),(-96,12)]),fill=c)
    for x,r in ((-62,25),(66,28)): d.ellipse((cx+(x-r)*s,cy+(6-r)*s,cx+(x+r)*s,cy+(6+r)*s),fill=k); d.ellipse((cx+(x-r*.45)*s,cy+(6-r*.45)*s,cx+(x+r*.45)*s,cy+(6+r*.45)*s),fill=c)
BW,BH=320,670
im=Image.new('RGB',(BW,BH),CREAM); d=ImageDraw.Draw(im)
for x in (92,140,188): d.rectangle((x,0,x+34,330),fill=RED if x!=140 else ORANGE)
for x in (0,250): checker(d,x,16,x+70,226,6,(178,140,92),CREAM)
oldcar(d,160,398,1.18,INK,(70,60,56)); text(d,(160,500),'GRAND',SLAB,84,RED,280); text(d,(160,588),'PRIX',SLAB,92,RED,280); add('banner0',cloth(im))
im=Image.new('RGB',(BW,BH),(30,86,92)); d=ImageDraw.Draw(im)
for i,c in enumerate((CREAM,YEL,ORANGE,RED)):
    o=i*30; d.line([(20+o,0),(20+o,220),(120+o,400),(120+o,560)],fill=c,width=30,joint='curve')
d.ellipse((176,60,296,180),fill=CREAM); d.ellipse((186,70,286,170),fill=(30,86,92)); text(d,(236,124),'64',SLAB,62,CREAM); checker(d,0,540,320,670,4); add('banner1',cloth(im))
im=Image.new('RGB',(BW,BH),RED); d=ImageDraw.Draw(im); d.rectangle((0,0,44,540),fill=INK); d.rectangle((276,0,320,540),fill=INK); d.rectangle((52,0,64,540),fill=YEL); d.rectangle((256,0,268,540),fill=YEL)
t=Image.new('RGBA',(520,170)); text(ImageDraw.Draw(t),(260,85),'PIT CREW',SLAB,130,CREAM,490); t=t.rotate(90,expand=True); im.paste(t,(75,16),t); checker(d,0,540,320,670,4); add('banner2',cloth(im))
im=Image.new('RGB',(BW,BH),NAVY); d=ImageDraw.Draw(im); burst(d,160,330,520,(38,68,116),28); text(d,(160,110),'RACE',SLAB,104,YEL,290); text(d,(160,206),'DAY',SLAB,120,CREAM,290); paste(im,car(0,290),160,350); text(d,(160,470),'EVERY SUNDAY',BEB,56,CREAM,280); checker(d,0,540,320,670,4,RED,CREAM); add('banner3',cloth(im))
def neon(w,h,items):
    out=Image.new('RGB',(w,h))
    for m,c in items:
        g=ImageChops.add(m.filter(ImageFilter.GaussianBlur(26)).point(lambda v:min(255,int(v*2.0))),m.filter(ImageFilter.GaussianBlur(11)).point(lambda v:min(255,int(v*1.1)))); edge=Image.new('L',(w,h)); ImageDraw.Draw(edge).rounded_rectangle((26,26,w-26,h-26),40,fill=255); g=fill(g,edge.filter(ImageFilter.GaussianBlur(13)))
        lay=lambda a,col:Image.merge('RGB',[a.point(lambda v,q=q:int(v*q/255)) for q in col])
        core=m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.1)); out=ImageChops.add(out,lay(g,tuple(int(v*.80) for v in c))); out=ImageChops.lighter(out,lay(m.filter(ImageFilter.GaussianBlur(.8)),c)); out=ImageChops.lighter(out,lay(core,tuple(int(v+(255-v)*.62) for v in c)))
    return out.resize((496,248),Image.LANCZOS).point(lambda v:0 if v<7 else v)
def ntext(w,h,xy,s,font,size,maxw,t=7):
    a=Image.new('L',(w,h)); text(ImageDraw.Draw(a),xy,s,font,size,255,maxw,t,255); b=Image.new('L',(w,h)); text(ImageDraw.Draw(b),xy,s,font,size,255,maxw); return ImageChops.subtract(a,b.filter(ImageFilter.MinFilter(5)))
def solid(w,h,xy,s,font,size,maxw): a=Image.new('L',(w,h)); text(ImageDraw.Draw(a),xy,s,font,size,255,maxw); return a
def lines(w,h,pl,wd=13,cl=False):
    a=Image.new('L',(w,h)); d=ImageDraw.Draw(a)
    for p in pl: d.line(p+[p[0],p[1]] if cl else p,fill=255,width=wd,joint='curve')
    return a
def circ(w,h,cs,wd=13):
    a=Image.new('L',(w,h)); d=ImageDraw.Draw(a)
    for x,y,r in cs: d.ellipse((x-r,y-r,x+r,y+r),outline=255,width=wd)
    return a
def smooth(p,n=8):
    p=[p[0]]+p+[p[-1]]; o=[]
    for i in range(1,len(p)-2):
        for k in range(n):
            t=k/n; o.append(tuple(.5*((2*p[i][q])+(p[i+1][q]-p[i-1][q])*t+(2*p[i-1][q]-5*p[i][q]+4*p[i+1][q]-p[i+2][q])*t*t+(3*p[i][q]-p[i-1][q]-3*p[i+1][q]+p[i+2][q])*t**3) for q in (0,1)))
    return o+[p[-1]]
OR,BL,PK,GN=(255,120,40),(60,190,255),(255,60,90),(90,255,140); NW,NH=620,310
body=smooth([(88,206),(72,196),(74,170),(96,158),(170,146),(236,102),(300,86),(372,92),(432,132),(520,146),(552,168),(556,196),(538,208)]); add('neonCar',neon(NW,NH,[(lines(NW,NH,[body,[(224,208),(394,208)],smooth([(196,146),(250,112),(306,102),(306,146),(196,146)],6),smooth([(326,146),(326,102),(368,106),(404,136),(326,146)],6)]),OR),(circ(NW,NH,[(156,208,42),(462,208,42),(156,208,18),(462,208,18)]),BL)]))
hexa=[(70,155),(120,62),(500,62),(550,155),(500,248),(120,248)]; add('neonGarage',neon(NW,NH,[(lines(NW,NH,[hexa],13,True),OR),(ntext(NW,NH,(310,162),'GARAGE',BEB,170,370),BL)]))
add('neonTurbo',neon(NW,NH,[(ntext(NW,NH,(318,160),'TURBO',SLAB,130,400),PK),(lines(NW,NH,[[(110,72),(470,72)],[(150,250),(540,250)],[(60,120),(108,120)],[(50,160),(100,160)],[(60,200),(108,200)]]),BL)]))
star5=[(310+(92 if i%2==0 else 40)*math.sin(math.pi*i/5),0) for i in range(10)]
add('neonOpen',neon(NW,NH,[(solid(NW,NH,(310,130),'Toy Cars',LOB,140,440),PK),(solid(NW,NH,(310,232),'OPEN 24 HOURS',BEB,62,360),GN),(lines(NW,NH,[smooth([(92,196),(70,130),(110,66),(310,50),(510,66),(550,130),(528,196)])]),YEL)]))
im=Image.new('RGB',(380,380),(58,54,50)); d=ImageDraw.Draw(im); d.ellipse((4,4,376,376),fill=(240,228,200)); d.ellipse((22,22,358,358),outline=(70,52,40),width=3)
for i in range(60):
    a=math.pi*i/30; r0=152 if i%5 else 140; d.line((190+r0*math.sin(a),190-r0*math.cos(a),190+164*math.sin(a),190-164*math.cos(a)),fill=INK,width=3 if i%5 else 8)
for i in range(1,13): a=math.pi*i/6; text(d,(190+116*math.sin(a),190-116*math.cos(a)),str(i),SLAB,40,INK)
text(d,(190,128),'SPEEDY',LOB,34,RED); text(d,(190,250),'TOY GARAGE',BEB,24,INK); add('clock',im)
im=Image.new('RGB',(256,256),CREAM); d=ImageDraw.Draw(im); d.ellipse((4,4,252,252),outline=INK,width=6)
for i in range(20): a=2*math.pi*i/20; d.line((128+92*math.cos(a),128+92*math.sin(a),128+112*math.cos(a),128+112*math.sin(a)),fill=INK,width=5 if i%5==0 else 3)
text(d,(128,88),'LITRES',BEB,30,RED); text(d,(128,182),'TOY OIL',SLAB,28,NAVY); d.line((128,128,190,70),fill=RED,width=7); d.ellipse((116,116,140,140),fill=INK); add('dial',im)
im=Image.new('RGB',(256,256),(246,240,222)); d=ImageDraw.Draw(im); d.ellipse((8,8,248,248),outline=(24,110,112),width=16); text(d,(128,104),'Speedy',LOB,72,RED,200); text(d,(128,166),'GASOLINE',BEB,46,(24,110,112),180); add('globe2',im)
im=Image.new('RGB',(200,260),(246,236,210)); d=ImageDraw.Draw(im); d.rectangle((6,6,194,254),outline=RED,width=6); text(d,(100,60),'TOY',SLAB,58,RED); text(d,(100,118),'OIL',SLAB,64,NAVY); text(d,(100,190),'HIGH TEST',BEB,42,INK,170); text(d,(100,228),'NO. 64',BEB,34,INK); add('pumpplate',im)
for n,q in (('wood',((150,102,62),22,170)),('wooddark',((92,42,22),16,150)),('woodpine',((206,160,104),16,120))): add(n,wood(*q).resize((400,400),Image.LANCZOS))
def crate(t1,t2,c):
    im=wood((184,140,90),16,120).rotate(90).resize((384,256)); d=ImageDraw.Draw(im)
    for y in (0,127,254): d.line((0,y,384,y),fill=(96,64,38),width=5)
    text(d,(192,66),t1,SLAB,70,c,268); text(d,(192,190),t2,SLAB,50,c,268); return im
add('crate0',crate('EXPRESS','TOY CO.',(70,48,34))); add('crate1',crate('FRAGILE','SPARE PARTS',(164,48,36))); add('crateplain',crate('','',INK))
im,d=base(416,256,CREAM,INK,RED,24); checker(d,40,34,376,74,2); text(d,(208,128),'PIT STOP',SLAB,80,RED,340); text(d,(208,200),'FAST TIRE CHANGE',BEB,46,INK,330); add('signP',wear(im,.5))
im,d=base(416,256,(30,96,92),CREAM,INK,24); text(d,(208,84),'Spare Parts',LOB,80,CREAM,340); d.rectangle((50,130,366,136),fill=YEL); text(d,(208,186),'GEARS · BOLTS · WHEELS',BEB,46,YEL,330); add('signS',wear(im,.5))
im,d=base(416,256,YEL,INK,YEL,24); oldcar(d,208,100,1.25,RED,INK); text(d,(208,196),'CLASSIC RACING',SLAB,50,INK,350); add('signC',wear(im,.5))
for i,(bg,fg,t) in enumerate((((236,232,220),NAVY,'TOY 164'),(YEL,INK,'FUN 007'),((36,72,130),CREAM,'GO FAST'),((236,232,220),(30,110,60),'V8 1967'))):
    im=Image.new('RGB',(220,110),fg); d=ImageDraw.Draw(im); d.rounded_rectangle((6,6,214,104),12,fill=bg); text(d,(110,62),t,BEB,72,fg,180); text(d,(110,20),'TOY STATE',BEB,18,fg); add('plate%d'%i,wear(im,.15))
im=Image.new('RGB',(160,160),(206,160,104)); d=ImageDraw.Draw(im); d.ellipse((6,6,154,154),fill=CREAM); text(d,(80,82),'7',SLAB,120,INK); add('num7',im)
im=Image.new('RGB',(180,90),CREAM); d=ImageDraw.Draw(im); d.rectangle((4,4,176,86),outline=INK,width=5); text(d,(90,48),'TOOLS',SLAB,44,INK,150); add('tools',im)
A1=Image.open(os.path.join(H,'out','DecorAtlas.png')); U1=json.load(open(os.path.join(H,'out','atlas.json')))
for n,sz in (('tread',(100,260)),('tirewall',(256,256))): a=U1[n]; add(n,A1.crop((round(a[0]*4096),round((1-a[3])*4096),round(a[2]*4096),round((1-a[1])*4096))).resize(sz,Image.LANCZOS))
def lane(t1,t2,c,bg):
    w,h=1024,536; im=Image.new('RGB',(w,h),bg); d=ImageDraw.Draw(im); checker(d,0,110,300,426,4); checker(d,724,110,1024,426,4)
    P=lambda k:[(512+x*k*826,268-z*k*826) for x,z in CREST]
    d.polygon(P(1.0),fill=INK); d.polygon(P(.95),fill=c); d.polygon(P(.90),fill=CREAM); text(d,(512,196),t1,SLAB,150,c,400); text(d,(512,346),t2,SLAB,150,INK,400); d.rectangle((372,266,652,274),fill=YEL); return wear(im,.3).resize((512,268),Image.LANCZOS)
half=[(.30,-.13),(.32,0),(.30,.13),(.27,.20),(.19,.255),(.09,.285)]; CREST=half+[(0,.295)]+[(-x,z) for x,z in half[::-1]]+[(-.19,-.255+.0),(0,-.295),(.19,-.255)]
CREST=[(x,z) for x,z in CREST]
add('laneA',lane('FAST','LANE',RED,(64,40,28))); add('laneB',lane('PISTON','SHOP',(30,96,92),(64,40,28)))
for n,bg,rg,fg in (('71',CREAM,RED,INK),('24',NAVY,YEL,CREAM),('15',YEL,INK,INK)):
    im=Image.new('RGB',(800,800),rg); d=ImageDraw.Draw(im); d.ellipse((64,64,736,736),fill=bg); text(d,(400,424),n,SLAB,432,fg,544); add('num'+n,im.resize((200,200),Image.LANCZOS))
for k,(bg,a,b,c) in enumerate(((RED,'MOTOR','OIL',CREAM),((30,96,92),'GEAR','GREASE',YEL),(YEL,'RACE','WAX',INK))):
    im=Image.new('RGB',(300,120),bg); d=ImageDraw.Draw(im)
    for x in (75,225): text(d,(x,38),a,BEB,46,c,120); text(d,(x,80),b,SLAB,42,c,126)
    d.rectangle((0,0,300,7),fill=CREAM); d.rectangle((0,113,300,120),fill=CREAM); add('can%d'%k,im)
im=Image.new('RGB',(110,110),(24,24,26)); d=ImageDraw.Draw(im); d.ellipse((5,5,105,105),outline=YEL,width=5); star(d,55,55,30,YEL,5,.42); add('horn',im)
SW=dict(black=(30,30,33),rubber=(46,46,49),red=RED,cream=CREAM,white=WHITE,navy=NAVY,teal=(24,110,112),blue=(40,96,170),yellow=YEL,green=(70,150,72),leaf=(74,146,66),leaf2=(104,172,80),leafd=(44,104,58),stem=(110,130,62),soil=(66,46,34),pot=(188,98,62),gold=(250,196,92),chrome=(226,230,236),steel=(196,198,202),iron=(62,60,60),ink=INK,rope=(48,42,38),brass=(214,170,96),grey=(120,124,128),skin=(222,180,130))
for n,c in SW.items(): R['c_'+n]=Image.new('RGB',(56,56),c)
A=Image.new('RGB',(SZ,SZ)); x=y=6; rh=0; U={}; PAD=6; free=[]
for n,im in sorted(R.items(),key=lambda t:(-t[1].height,-t[1].width)):
    w,h=im.size; k=next((i for i,(fx,fy,fw,fh) in enumerate(free) if w<=fw and h<=fh),None)
    if k is None:
        if x+w+PAD>SZ:
            free.append([x,y,SZ-PAD-x,rh]); x=6; y+=rh+PAD*2; rh=0
        px,py=x,y; x+=w+PAD*2; rh=max(rh,h)
        if h<rh-60: free.append([px,y+h+PAD*2,w,rh-h-PAD*2])
    else:
        fx,fy,fw,fh=free.pop(k); px,py=fx,fy; free+=[[fx+w+PAD*2,fy,fw-w-PAD*2,h],[fx,fy+h+PAD*2,fw,fh-h-PAD*2]]; free=[f for f in free if f[2]>40 and f[3]>40]
    e=im.resize((w+PAD*2,h+PAD*2)); A.paste(e,(px-PAD,py-PAD)); A.paste(im,(px,py)); U[n]=[px/SZ,1-(py+h)/SZ,(px+w)/SZ,1-py/SZ]
print('used',y+rh); assert y+rh<=SZ
A.save(os.path.join(H,'out','DecorAtlas2.png')); json.dump(U,open(os.path.join(H,'out','DecorAtlas2.json'),'w')); A.resize((1500,1500),Image.LANCZOS).save(os.path.join(H,'out','atlas2_preview.jpg'),quality=90)
