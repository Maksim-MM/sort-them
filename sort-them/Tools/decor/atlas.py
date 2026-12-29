from artkit import *
R={}
def add(n,im): R[n]=im.convert('RGB')
im,d=base(832,512,CREAM,NAVY,TEAL); text(d,(416,120),'TOY CAR',BEB,130,NAVY); text(d,(416,262),'GARAGE',SLAB,170,RED,730); checker(d,60,372,772,412,2); text(d,(416,448),'SMALL CARS · BIG FUN',BEB,50,NAVY); add('sign0',wear(im))
im,d=base(832,512,YEL,INK,CREAM); text(d,(416,92),'TOY CARS',SLAB,120,RED,720,5,CREAM); paste(im,car(9,540),416,290); text(d,(416,456),'EVERY MODEL IN STOCK',BEB,56,INK); add('sign1',wear(im))
im=Image.new('RGB',(576,576),INK); d=ImageDraw.Draw(im); d.ellipse((4,4,572,572),fill=RED); d.ellipse((36,36,540,540),fill=CREAM); d.ellipse((52,52,524,524),fill=NAVY); d.rectangle((0,214,576,362),fill=CREAM); d.rectangle((0,226,576,350),fill=RED); text(d,(288,290),'MOTOR OIL',SLAB,110,CREAM,480); text(d,(288,142),'SPEEDY',LOB,84,CREAM); text(d,(288,432),'SMOOTH RUN',BEB,62,YEL); add('sign2',wear(im,.3))
im,d=base(832,448,NAVY,CREAM,RED); text(d,(416,140),'Fill it up!',LOB,170,CREAM,720); checker(d,60,246,772,286,2); text(d,(416,350),'TOY FUEL STATION',BEB,86,YEL,700); add('sign3',wear(im))
im,d=base(832,448,INK,YEL,INK); text(d,(416,130),'TIRE SHOP',SLAB,130,YEL,700); d.rectangle((60,216,772,226),fill=YEL); text(d,(416,318),'NEW · USED · TINY',BEB,104,CREAM,690); add('sign4',wear(im))
im,d=base(832,512,TEAL,CREAM,INK); paste(im,car(15,340),620,250); text(d,(255,150),'Hot Dog',LOB,120,CREAM,320); text(d,(255,280),'TRUCK',SLAB,104,YEL,320); text(d,(255,388),'BEST IN TOWN',BEB,60,CREAM); add('sign5',wear(im))
im=Image.new('RGB',(576,576),NAVY); d=ImageDraw.Draw(im); d.rectangle((0,0,576,170),fill=RED); d.rectangle((0,158,576,176),fill=CREAM); text(d,(288,108),'SPEEDWAY',SLAB,84,CREAM,400); text(d,(288,350),'7',SLAB,330,CREAM); add('sign6',wear(im,.3))
im,d=base(832,448,CREAM,RED,CREAM); text(d,(416,120),'PARKING',SLAB,140,RED,700); text(d,(416,250),'FOR TOY CARS ONLY',BEB,96,INK,700); d.polygon(((250,350),(330,310),(330,335),(590,335),(590,365),(330,365),(330,390)),fill=RED); add('sign7',wear(im))
im,d=base(832,512,RED,INK,CREAM); paste(im,car(0,480),416,300); text(d,(416,108),'Grand Prix',LOB,150,CREAM,700); checker(d,40,430,792,472,2); add('sign8',wear(im))
im=Image.new('RGB',(1536,256)); checker(ImageDraw.Draw(im),0,0,1536,256,4); add('checker',wear(im,.4))
def poster(i,bg,top,bot,tc,bc):
    im=Image.new('RGB',(480,640),WHITE); d=ImageDraw.Draw(im); d.rectangle((22,22,458,618),fill=bg); d.ellipse((70,150,410,490),fill=tuple(min(255,v+34) for v in bg)); paste(im,car(i,400),240,336); text(d,(240,94),top,SLAB,86,tc,400); text(d,(240,552),bot,BEB,72,bc,400); return im
add('poster0',poster(5,(222,196,140),'MUSCLE','PURE POWER',RED,INK)); add('poster1',poster(4,(98,158,170),'MINI','CITY RACER',CREAM,CREAM)); add('poster2',poster(1,(206,120,60),'MONSTER','BIG WHEELS SHOW',CREAM,INK))
im=Image.new('RGB',(480,640),WHITE); d=ImageDraw.Draw(im); d.rectangle((22,22,458,618),fill=(38,84,150))
for x in range(22,459,31): d.line((x,22,x,618),fill=(62,108,172),width=2)
for y in range(22,619,31): d.line((22,y,458,y),fill=(62,108,172),width=2)
c=car(12,390); e=c.convert('L').filter(ImageFilter.FIND_EDGES).point(lambda v:min(255,v*5)); a=c.split()[3]; e=ImageChops.lighter(ImageChops.multiply(e,a),a.filter(ImageFilter.FIND_EDGES)); im.paste(Image.new('RGB',c.size,(226,238,255)),(45,220),e); text(d,(240,110),'MODEL 12',BEB,90,(226,238,255)); d.line((60,480,420,480),fill=(226,238,255),width=4); text(d,(240,540),'SCALE 1:64',BEB,56,(226,238,255)); add('poster3',im)
for k,(i,bg,t) in enumerate(((9,TEAL,'CLASSIC SEDAN'),(14,NAVY,'OFF-ROAD KING'),(4,YEL,'LITTLE RACER'),(5,RED,'STREET LEGEND'),(15,GREEN,'FOOD TRUCK'),(6,ORANGE,'HEAVY DUTY'))):
    im=Image.new('RGB',(640,400),bg); d=ImageDraw.Draw(im); d.rectangle((0,296,640,400),fill=CREAM); d.rounded_rectangle((44,30,596,286),30,fill=tuple(min(255,int(v*.5+110)) for v in bg)); paste(im,car(i,400 if i!=15 else 300),320,166); text(d,(320,350),t,SLAB,64,bg if bg!=YEL else RED,580); add('toy%d'%k,im)
im=Image.new('RGB',(768,1024),(40,44,46)); n=Image.effect_noise((192,256),50).resize((768,1024),Image.BICUBIC); im=Image.blend(im,Image.merge('RGB',(n,n,n)),.07); d=ImageDraw.Draw(im)
text(d,(384,150),'WELCOME!',MARK,130,(244,244,236),680); d.arc((130,190,640,260),10,170,fill=(110,196,214),width=9); text(d,(384,390),'TOY CAR',MARK,150,(250,206,86),680); text(d,(384,560),'GARAGE',MARK,160,(244,124,112),680)
d.rounded_rectangle((230,760,540,850),28,outline=(130,214,150),width=10); d.arc((290,690,480,830),180,360,fill=(130,214,150),width=10); d.ellipse((270,815,350,895),outline=(130,214,150),width=10,fill=(40,44,46)); d.ellipse((420,815,500,895),outline=(130,214,150),width=10,fill=(40,44,46))
for x,y in ((110,700),(650,680),(120,900),(655,900)): d.line((x-26,y,x+26,y),fill=(250,206,86),width=8); d.line((x,y-26,x,y+26),fill=(250,206,86),width=8)
add('chalk',im)
im=Image.new('RGB',(1024,640),(170,120,72)); n=Image.effect_noise((1024,640),90); im=Image.blend(im,Image.merge('RGB',(n,n,n)),.16); d=ImageDraw.Draw(im); d.rectangle((34,34,990,606),outline=INK,width=16); text(d,(512,330),'WELCOME',SLAB,190,INK,860); checker(d,90,92,934,152,2,INK,(170,120,72)); checker(d,90,488,934,548,2,INK,(170,120,72)); add('mat',im)
im=Image.new('RGB',(512,512),WHITE); d=ImageDraw.Draw(im); d.rectangle((0,0,512,512),fill=INK); d.rounded_rectangle((18,18,494,494),30,fill=WHITE)
for j,(l,v) in enumerate((('PRICE','0.05'),('LITRES','42.0'))):
    y=60+j*190; d.rounded_rectangle((60,y,452,y+120),14,fill=(30,32,36)); text(d,(256,y+62),v,BEB,120,WHITE); text(d,(256,y+148),l,BEB,42,INK)
text(d,(256,462),'TOY FUEL',SLAB,54,RED); add('gauge',im)
im=Image.new('RGB',(512,512),RED); d=ImageDraw.Draw(im); d.ellipse((0,0,512,512),fill=RED); d.ellipse((34,34,478,478),fill=WHITE); text(d,(256,200),'TOY',SLAB,150,RED); text(d,(256,336),'FUEL',SLAB,130,NAVY,370); add('globe',im)
add('wood',wood((134,84,48),20,150)); add('woodlight',wood((196,146,92),18,130))
im=Image.new('RGB',(512,512),(190,142,92)); n=Image.effect_noise((512,512),40); im=Image.blend(im,Image.merge('RGB',(n,n,n)),.06); add('card',im)
im=im.copy(); d=ImageDraw.Draw(im); C=(96,62,38); text(d,(256,208),'TOY CARS',SLAB,88,C,340); d.rounded_rectangle((60,155,452,262),16,outline=C,width=8); text(d,(150,346),'64',SLAB,110,C)
for x in (300,390): d.polygon(((x,300),(x-34,340),(x-14,340),(x-14,388),(x+14,388),(x+14,340),(x+34,340)),fill=C)
d.line((250,404,440,404),fill=C,width=9); add('cardstamp',im)
for k,(bg,ac,brand,name,sub) in enumerate(((NAVY,WHITE,'City Patrol','POLICE','PULL OVER!'),(INK,ORANGE,'Street Kings','MUSCLE CAR','V8 POWER'),(GREEN,YEL,'Mud & Glory','RALLY CHAMP','DIRT SERIES'),(RED,YEL,'Top Speed','SUPERCAR','LIMITED RUN'),(TEAL,CREAM,'Big Haul','PICKUP','WORK HARD'))):
    im=Image.new('RGB',(640,340),bg); d=ImageDraw.Draw(im); burst(d,320,170,520,lighter(bg,1.28) if bg!=INK else (62,56,54),40)
    d.polygon(((0,258),(640,250),(640,340),(0,340)),fill=ac); d.polygon(((0,250),(640,242),(640,250),(0,258)),fill=CREAM if ac!=CREAM else RED)
    text(d,(168,36),brand,LOB,62,CREAM,290); text(d,(470,36),sub,BEB,48,ac if ac!=WHITE else YEL,230)
    text(d,(262,300),name,SLAB,60,bg if ac!=ORANGE else INK,420); star(d,576,292,42,RED if bg!=RED else NAVY); text(d,(576,284),'1:64',BEB,38,WHITE); text(d,(576,308),'SCALE',BEB,20,WHITE); add('win%d'%k,im)
for k,(bg,ac,a1,a2,sub) in enumerate(((ORANGE,YEL,'TURBO','Racer','COLLECT THEM ALL'),(RED,CREAM,'RESCUE','Team','ALWAYS ON DUTY'),((58,74,140),(120,200,220),'RETRO','Cruiser','CLASSIC SERIES'))):
    im=Image.new('RGB',(480,436),bg); d=ImageDraw.Draw(im); burst(d,240,250,460,lighter(bg,1.22),36); d.rectangle((0,0,479,435),outline=CREAM,width=9)
    d.rounded_rectangle((196,22,284,42),10,fill=INK); d.ellipse((226,14,254,50),fill=INK)
    d.polygon(((26,86),(454,62),(454,170),(26,194)),fill=INK); d.polygon(((26,194),(454,170),(454,180),(26,204)),fill=ac); t=Image.new('RGBA',(480,150)); text(ImageDraw.Draw(t),(240,75),a1,SLAB,118,ac,400); t=t.rotate(3.2,Image.BICUBIC); im.paste(t,(0,53),t)
    text(d,(330,222),a2,LOB,74,CREAM,240,5,INK); star(d,84,252,48,YEL if ac!=YEL else RED); text(d,(84,252),'1:64',BEB,44,INK if ac!=YEL else WHITE); text(d,(306,284),sub,BEB,40,CREAM,320); add('card%d'%k,im)
RB,GR=(47,47,50),(17,17,18)
im=Image.new('RGB',(200*3,520),RB); d=ImageDraw.Draw(im)
for i in range(-1,7):
    x=i*100
    for top in (0,1):
        f=lambda y:y if top==0 else 520-y
        o=0 if top==0 else 46; q=[(x+o+20,0),(x+o+38,60),(x+o+30,122)]
        d.line([(a,f(b)) for a,b in q],fill=GR,width=15,joint='curve'); d.line([(a+9,f(b)) for a,b in q],fill=(66,66,70),width=3)
        d.line([(x+o+72,f(0)),(x+o+84,f(50)),(x+o+78,f(104))],fill=(28,28,30),width=4)
        d.line([(x+o+14,f(150)),(x+o+50,f(208))],fill=GR,width=9); d.line([(x+o+20,f(150)),(x+o+56,f(208))],fill=(62,62,66),width=3); d.line([(x+o+64,f(150)),(x+o+96,f(204))],fill=(27,27,29),width=4)
    d.line([(x,248),(x+50,272),(x+100,248)],fill=GR,width=9,joint='curve'); d.line([(x,255),(x+50,279),(x+100,255)],fill=(60,60,64),width=2)
    d.line([(x+22,222),(x+34,246)],fill=(26,26,28),width=5); d.line([(x+66,276),(x+78,298)],fill=(26,26,28),width=5)
for y in (136,384): d.rectangle((0,y-11,600,y+11),fill=GR); d.line((0,y-13,600,y-13),fill=(68,68,72),width=2)
for y in (214,306): d.rectangle((0,y-5,600,y+5),fill=GR)
add('tread',im.filter(ImageFilter.GaussianBlur(.8)).crop((200,0,400,520)))
im=Image.new('RGB',(512,512),(44,44,47)); d=ImageDraw.Draw(im)
for rr,c,w in ((253,(34,34,36),12),(236,(62,62,66),3),(229,(36,36,38),4),(166,(60,60,64),4),(160,(35,35,37),4),(152,(52,52,55),3)): d.ellipse((256-rr,256-rr,256+rr,256+rr),outline=c,width=w)
for i in range(80): a=2*math.pi*i/80; d.line((256+238*math.cos(a),256+238*math.sin(a),256+254*math.cos(a+.012),256+254*math.sin(a+.012)),fill=(20,20,21),width=4)
def ring(s,a0,step,size,rad,c):
    f=F(SLAB,size); x=a0
    for ch in s:
        t=Image.new('L',(90,90)); ImageDraw.Draw(t).text((45,45),ch,font=f,fill=255,anchor='mm'); t=t.rotate(-x-90,Image.BICUBIC); a=math.radians(x); im.paste(Image.new('RGB',(90,90),c),(int(256+rad*math.cos(a)-45),int(256+rad*math.sin(a)-45)),t); x+=step
ring('GRAND TOUR',-126,7.6,25,200,(82,82,86)); ring('RADIAL 64',60,7.6,25,200,(82,82,86)); add('tirewall',im.filter(ImageFilter.GaussianBlur(.6)))
SW=dict(black=(44,44,48),rubber=(52,52,56),rubber2=(74,74,78),red=RED,cream=CREAM,white=WHITE,navy=NAVY,teal=TEAL,yellow=YEL,green=(70,150,72),leaf=(74,146,66),leaf2=(104,172,80),stem=(110,130,62),soil=(66,46,34),gold=(250,196,92),gold2=(226,160,60),silver=(222,226,232),bronze=(206,128,78),metal=(150,152,156),iron=(62,60,60),steel=(196,198,202),blue=(48,112,196),orange=(236,130,44),pink=(232,110,150),shade=(44,48,48),shadein=(250,232,190),rope=(70,60,50),tape=(214,178,124),ink=INK,purple=(126,86,170),brown=(110,70,42))
for n,c in SW.items(): R['c_'+n]=Image.new('RGB',(80,80),c)
A=Image.new('RGB',(SZ,SZ),(120,100,80)); x=y=8; rh=0; U={}; PAD=8
for n,im in sorted(R.items(),key=lambda t:-t[1].height):
    w,h=im.size
    if x+w+PAD>SZ: x=8; y+=rh+PAD*2; rh=0
    e=im.resize((w+PAD*2,h+PAD*2)); A.paste(e,(x-PAD,y-PAD)); A.paste(im,(x,y)); U[n]=[x/SZ,1-(y+h)/SZ,(x+w)/SZ,1-y/SZ]; x+=w+PAD*2; rh=max(rh,h)
print('used',y+rh); assert y+rh<=SZ
A.save(os.path.join(H,'out','DecorAtlas.png')); json.dump(U,open(os.path.join(H,'out','atlas.json'),'w'))
A.resize((1600,1600),Image.LANCZOS).save(os.path.join(H,'out','atlas_preview.jpg'))
