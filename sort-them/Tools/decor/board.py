import sys
from artkit import *
W,HH=2048,1448
BG=(40,46,48); CH=(240,240,232); YE=(250,206,86); PI=(246,130,116); GR=(136,218,156); BL=(120,200,220)
ROWS=[446,708,970,1232]
def chalk(im,layer):
    n=Image.effect_noise((W//2,HH//2),70).resize((W,HH),Image.BICUBIC).point(lambda v:255 if v>96 else 150); a=layer.split()[3]; im.paste(layer.convert('RGB'),(0,0),ImageChops.multiply(a,n))
def carico(d,x,y,s,c,w=9,fill=None):
    p=[(-1,.0),(-.96,-.30),(-.56,-.36),(-.30,-.68),(.30,-.68),(.58,-.34),(.98,-.24),(1,.0)]; q=[(x+a*s,y+b*s) for a,b in p]
    d.polygon(q,fill=fill or BG+(255,)); d.line(q+[q[0]],fill=c,width=w,joint='curve')
    d.line([(x-.02*s,y-.66*s),(x-.02*s,y-.36*s)],fill=c,width=max(4,w-3)); d.line([(x-.52*s,y-.36*s),(x+.54*s,y-.35*s)],fill=c,width=max(4,w-3))
    for k in (-.55,.55): d.ellipse((x+k*s-.24*s,y-.22*s,x+k*s+.24*s,y+.26*s),fill=BG+(255,),outline=c,width=w)
def arrow(d,pts,c,w=11):
    d.line(pts,fill=c,width=w,joint='curve'); (x0,y0),(x1,y1)=pts[-2],pts[-1]; a=math.atan2(y1-y0,x1-x0)
    for q in (2.5,-2.5): d.line([(x1,y1),(x1+42*math.cos(a+q),y1+42*math.sin(a+q))],fill=c,width=w)
def board():
    im=Image.new('RGB',(W,HH),BG); n=Image.effect_noise((W//8,HH//8),46).resize((W,HH),Image.BICUBIC); im=Image.blend(im,Image.merge('RGB',(n,n,n)),.08)
    L=Image.new('RGBA',(W,HH),(0,0,0,0)); d=ImageDraw.Draw(L)
    d.arc((560,190,1488,294),12,168,fill=YE,width=12)
    for x,y in ((150,130),(1898,130),(236,214),(1812,214)):
        for a in range(4): t=math.pi*a/4; r=34 if a%2==0 else 18; d.line((x-r*math.cos(t),y-r*math.sin(t),x+r*math.cos(t),y+r*math.sin(t)),fill=BL,width=8)
    for i,(y,c) in enumerate(zip(ROWS,(BL,GR,YE,PI))):
        d.ellipse((66,y-72,210,y+72),outline=c,width=12); d.text((138,y-2),str(i+1),font=F(MARK,112),fill=c,anchor='mm')
        if i<3: d.line([(80+k*24,y+131+3*math.sin(k)) for k in range(80)],fill=CH+(70,),width=4)
    y=ROWS[0]; carico(d,352,y+78,88,CH,10); carico(d,548,y+78,88,CH,10); carico(d,448,y-16,88,BL,10); arrow(d,[(640,y+30),(676,y-24),(680,y-96)],YE,13)
    y=ROWS[1]; x0,x1=250,700
    d.line([(x0,y+92),(x0,y-104)],fill=CH,width=13); d.line([(x1,y+92),(x1,y-104)],fill=CH,width=13); d.line([(x0-6,y+92),(x1+6,y+92)],fill=CH,width=15); d.line([(x0,y-104),(x1,y-104)],fill=CH,width=9)
    for k in range(5): carico(d,x0+57+k*84,y-12,39,YE,7)
    for k in range(5): carico(d,x0+57+k*84,y+70,41,GR,8)
    y=ROWS[2]; carico(d,362,y+44,112,CH,11); d.ellipse((520,y-90,700,y+90),outline=YE,width=14); d.ellipse((544,y-66,676,y+66),outline=YE,width=5); text(d,(610,y-2),'$1',MARK,96,YE)
    y=ROWS[3]; x=352; q=[(-84,108),(-84,14),(-66,-6),(-66,-108),(66,-108),(66,-6),(84,14),(84,108),(-84,108)]; d.line([(x+a,y+b) for a,b in q],fill=BL,width=11,joint='curve'); d.rounded_rectangle((x-46,y-90,x+46,y-22),10,outline=CH,width=8)
    d.line([(x-26,y-42),(x,y-70),(x+26,y-42)],fill=YE,width=11,joint='curve'); d.line((x-84,y+18,x+84,y+18),fill=BL,width=9); d.line((x-34,y+14,x-34,y-8),fill=CH,width=8); d.ellipse((x-44,y-20,x-24,y),fill=PI)
    for a,c in ((14,GR),(44,YE)): d.ellipse((x+a-10,y-6,x+a+10,y+10),fill=c)
    d.rectangle((x-30,y+48,x+30,y+92),outline=BL,width=7)
    x=598; d.rounded_rectangle((x-76,y-108,x+76,y+4),22,outline=CH,width=10)
    for a,b,c in ((-48,-20,PI),(-14,-18,YE),(20,-20,BL),(50,-18,GR),(-32,-48,GR),(4,-48,PI),(36,-48,YE),(-8,-76,BL)): d.ellipse((x+a-17,y+b-17,x+a+17,y+b+17),fill=c)
    d.line([(x-76,y+4),(x-76,y+108),(x+76,y+108),(x+76,y+4),(x-76,y+4)],fill=PI,width=11,joint='curve'); d.ellipse((x-34,y+24,x+34,y+92),outline=YE,width=10); d.line((x-20,y+58,x+20,y+58),fill=YE,width=10)
    chalk(im,L); return im
TX={'ru':('КАК ИГРАТЬ',['Бери машинки из кучи','Ставь на полку 10\nодинаковых, в два ряда','Получай $1 за каждую','Покупай улучшения и призы\nв автоматах за спиной!']),
    'en':('HOW TO PLAY',['Grab cars from the pile','Put 10 of the same car\non a shelf, in two rows','Get $1 for each one','Buy upgrades and prizes\nat the machines behind you!'])}
def fnt(name,size,wght=None):
    f=F(name,size)
    if wght:
        try: f.set_variation_by_axes([wght])
        except Exception: pass
    return f
def preview(lang,size=100):
    im=board(); L=Image.new('RGBA',(W,HH),(0,0,0,0)); d=ImageDraw.Draw(L); t,rows=TX[lang]
    d.text((W/2,122),t,font=fnt('PlaypenSans',164,800),fill=YE,anchor='mm')
    f=fnt('PlaypenSans',size,700)
    while max(d.multiline_textbbox((0,0),s,font=f)[2] for s in rows)>1230: size-=2; f=fnt('PlaypenSans',size,700)
    for y,s in zip(ROWS,rows): d.multiline_text((764,y-6),s,font=f,fill=CH,anchor='lm',spacing=6)
    chalk(im,L); return im
if __name__=='__main__':
    O=sys.argv[1] if len(sys.argv)>1 else os.path.join(H,'out')
    board().save(os.path.join(O,'board_blank.png'))
    for l in ('ru','en'): preview(l).save(os.path.join(O,'board_%s.jpg'%l),quality=94)
