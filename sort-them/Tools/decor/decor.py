import os, sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
# lamp, origin on the beam bottom
m=M(); m.lathe([(0,0),(.07,0),(.07,-.02),(.03,-.045),(0,-.045)][::-1],16,'iron'); m.cyl((0,0,-.52),(0,0,-.04),.007,6,'ink',caps=False)
m.lathe([(0,-.50),(.035,-.50),(.045,-.58),(.05,-.60),(.11,-.635),(.2,-.70),(.25,-.78),(.262,-.785),(.262,-.80),(.25,-.80)][::-1],24,'shade'); m.lathe([(.25,-.80),(.19,-.71),(.1,-.65),(0,-.62)][::-1],24,'shadein')
fs=m.sphere((0,0,-.735),.06,'cream',14,9,1.15); m.mi(fs,1)
for f in m.bm.faces: pass
m.done('Lamp')
# bunting 12 m
m=M(); L=12.0; N=30; sag=.42; zf=lambda x:-sag*(1-(2*x/L)**2); pal=['red','CH','blue','yellow','CH','green']; pts=[Vector((-L/2+L*i/24,0,zf(-L/2+L*i/24))) for i in range(25)]
for a,b2 in zip(pts,pts[1:]): m.cyl(a,b2,.008,4,'rope',caps=False)
chk=U['checker']
for i in range(N):
    x=-L/2+L*(i+.5)/N; w=.115; hh=.27; c=pal[i%6]
    for sgn in (1,-1):
        o=.004*sgn; tl=(x-w,o,zf(x-w)); tr=(x+w,o,zf(x+w)); bt=(x+random.uniform(-.012,.012) if False else x,o,zf(x)-hh); v=[m.bm.verts.new(q) for q in ((tl,bt,tr) if sgn<0 else (tr,bt,tl))]; f=m.bm.faces.new(v); m.sw([f],c if c!='CH' else 'white')
        if c=='CH':
            du=(chk[2]-chk[0])/24*5; dv=(chk[3]-chk[1])/4*4
            for l in f.loops: l[m.uv].uv=(chk[0]+du*(.5+(l.vert.co.x-x)/(2*w)*.9)+du*.2,chk[1]+dv*max(.02,min(.98,(l.vert.co.z-zf(x)+hh)/hh)))
m.done('Bunting')
# tin signs: origin in the center of the back
SG={0:(.92,.566),1:(.92,.566),2:(.6,.6),3:(.92,.495),4:(.92,.495),5:(.92,.566),6:(.6,.6),7:(.92,.495),8:(.92,.566)}
for k,(w,h) in SG.items():
    m=M()
    if k==2: p=[(w/2*math.cos(a),h/2*math.sin(a)) for a in [2*math.pi*i/28 for i in range(28)]]
    elif k==6: p=[(-w/2,h/2),(-w/2,-h*.12),(-w*.42,-h*.28),(-w*.25,-h*.41),(0,-h/2),(w*.25,-h*.41),(w*.42,-h*.28),(w/2,-h*.12),(w/2,h/2)]
    else: p=rrect(w,h,.05)
    m.plate(p,.02,'sign%d'%k,(-w/2,-h/2,w/2,h/2),'metal')
    if k not in (2,6):
        for x in (-w/2+.035,w/2-.035):
            for z in (-h/2+.035,h/2-.035): m.lathe([(.011,0),(.009,.006),(0,.009)],8,'steel',Matrix.Translation((x,-.02,z))@Matrix.Rotation(math.pi/2,4,'X'))
    m.done('Sign%d'%k)
m=M(); m.plate([(-1.05,-.175),(1.05,-.175),(1.05,.175),(-1.05,.175)],.015,'checker',(-1.05,-.175,1.05,.175),'ink'); m.done('Checker')
# trophies
def cup(name,col,s,foot,bowl,handle,base=.15,wood=None,seg=20):
    m=M(); h0=.055
    if wood: m.box((0,0,h0/2),(base,base,h0),.006,wood=wood)
    else: m.box((0,0,h0/2),(base,base,h0),.006,'ink')
    m.box((0,0,h0+.007),(base*.8,base*.8,.014),.004,'ink'); met=list(m.box((0,-base/2-.001,h0/2),(base*.62,.004,h0*.5),0,col)); z0=h0+.014
    pr=[(0,z0)]+[(max(p.x,.001),z0+p.y) for p in spline([(x,y,0) for x,y in foot],2)]; f,_=m.lathe(pr,seg,col); met+=f; zb=pr[-1][1]
    out=[(max(p.x,.001),zb+p.y) for p in spline([(x,y,0) for x,y in bowl],3)]; R,Z=out[-1]; f,_=m.lathe(out+[(R+.005,Z+.002),(R+.006,Z+.007),(R+.001,Z+.010),(R-.004,Z+.006)]+[(max(q-.005,.001),z+.004) for q,z in out[::-3]]+[(0,out[0][1]+.006)],seg,col); met+=f
    if handle:
        for sx in (-1,1): met+=tube(m,[Vector((sx*p.x,0,zb+p.y)) for p in spline([(x,y,0) for x,y in handle],3)],lambda t:.0036+.0042*math.sin(math.pi*min(1,max(0,t)))**.8,6,col,1.25)
    m.mi(met,3)
    bmesh.ops.scale(m.bm,vec=(s,s,s),verts=m.bm.verts); return m.done(name,42)
FOOT=[(.054,0),(.052,.008),(.030,.018),(.014,.034),(.011,.050),(.020,.060),(.021,.066),(.012,.075),(.013,.090)]
TALL=[(.013,0),(.034,.012),(.060,.040),(.074,.085),(.080,.135),(.090,.180)]
THAND=[(.084,.150),(.098,.163),(.122,.168),(.143,.148),(.143,.112),(.124,.080),(.098,.058),(.074,.050),(.058,.046)]
WIDE=[(.013,0),(.050,.010),(.090,.030),(.112,.060),(.118,.092)]
WHAND=[(.113,.062),(.138,.056),(.158,.078),(.158,.112),(.138,.134),(.120,.124),(.128,.112)]
SLIM=[(.013,0),(.026,.016),(.040,.050),(.045,.095),(.056,.135)]
for n,c in (('Gold','gold'),('Silver','silver')): cup('CupTall'+n,c,1.22,FOOT,TALL,THAND)
for n,c in (('Silver','silver'),('Bronze','bronze')): cup('CupWide'+n,c,1.0,FOOT[:5]+[(.018,.058),(.012,.066)],WIDE,WHAND,.14,'wood')
for n,c in (('Gold','gold'),('Bronze','bronze')): cup('CupSlim'+n,c,.95,FOOT,SLIM,None,.115,seg=20)
# tires
m=M()
for i,(dx,dy,rt) in enumerate(((0,0,.3),(.03,-.022,1.9),(-.022,.016,4.0))): tire(m,.36,.21,Matrix.Translation((dx,dy,i*.21))@Matrix.Rotation(rt,4,'Z'),40,True)
tire(m,.36,.21,Matrix.Translation((-.02,-.50,.345))@Matrix.Rotation(math.radians(-14),4,'X')@Matrix.Rotation(math.pi/2,4,'X'),40,True); m.done('TireStack',35)
m=M()
for i,(dx,dy) in enumerate(((0,0),(.008,-.006),(-.007,.004))): tire(m,.17,.1,Matrix.Translation((dx,dy,i*.1))@Matrix.Rotation(i*1.4,4,'Z'),24,False)
tire(m,.17,.1,Matrix.Translation((.345,.05,.169))@Matrix.Rotation(math.radians(9),4,'Z')@Matrix.Rotation(math.pi/2,4,'X'),24,False); m.done('TiresSmall',35)
# window boxes and display cards, a real car goes inside in Unity
def quad(m,pts,col,rg=None):
    f=m.bm.faces.new([m.bm.verts.new(p) for p in pts]); m.sw([f],col); return f
for k,(oc,ic) in enumerate((('navy','steel'),('ink','orange'),('green','yellow'),('red','cream'),('teal','cream'))):
    m=M(); w,d,h=.46,.21,.245; x,y=w/2,d/2; hx,z0,z1=.205,.066,.196
    ov=[m.bm.verts.new(p) for p in ((-x,-y,0),(x,-y,0),(x,-y,h),(-x,-y,h))]; hv=[m.bm.verts.new((a,-y,b)) for a,b in rrect(hx*2,z1-z0,.022,3,0,(z0+z1)/2)]
    ed=[m.bm.edges.new((q[i],q[(i+1)%len(q)])) for q in (ov,hv) for i in range(len(q))]; geo=bmesh.ops.triangle_fill(m.bm,use_beauty=True,edges=ed)['geom']; fs=[f for f in geo if isinstance(f,bmesh.types.BMFace)]
    for f in fs:
        f.normal_update()
        if f.normal.y>0: f.normal_flip()
        m.region(f,'win%d'%k,Vector((1,0,0)),Vector((0,0,1)),-x,0,x,h)
    bk=[m.bm.verts.new((v.co.x,-y+.008,v.co.z)) for v in hv]; n=len(hv); m.sw([m.bm.faces.new((hv[(i+1)%n],hv[i],bk[i],bk[(i+1)%n])[::-1]) for i in range(n)],'white')
    for q,c in ((((-x,y,0),(-x,y,h),(x,y,h),(x,y,0)),oc),(((-x,-y,h),(x,-y,h),(x,y,h),(-x,y,h)),oc),(((-x,-y,0),(-x,-y,h),(-x,y,h),(-x,y,0)),oc),(((x,-y,0),(x,y,0),(x,y,h),(x,-y,h)),oc),(((-x,-y,0),(-x,y,0),(x,y,0),(x,-y,0)),oc)): quad(m,q,c)
    a,b,c0,c1=x-.006,y-.006,.058,h-.02; f0=-y+.008
    for q in (((-a,b,c0),(a,b,c0),(a,b,c1),(-a,b,c1)),((-a,f0,c0),(a,f0,c0),(a,b,c0),(-a,b,c0)),((-a,f0,c1),(-a,b,c1),(a,b,c1),(a,f0,c1)),((-a,f0,c0),(-a,b,c0),(-a,b,c1),(-a,f0,c1)),((a,f0,c0),(a,f0,c1),(a,b,c1),(a,b,c0))): quad(m,q,ic)
    m.done('WindowBox%d'%k,20)
for k,c in enumerate(('yellow','cream','blue')):
    m=M(); w,h=.44,.40; m.plate(rrect(w,h,.02,3,0,h/2),.007,'card%d'%k,(-w/2,0,w/2,h),'white',y0=.085,back=True)
    m.box((0,0,.012),(.404,.140,.024),0,c)
    for q in (((0,-.074,.024),(.42,.008,.048)),((-.206,.004,.024),(.008,.148,.048)),((.206,.004,.024),(.008,.148,.048))): m.box(q[0],q[1],.002,c)
    m.done('DisplayCard%d'%k)
# toy boxes
for k,c in enumerate(('teal','navy','yellow','red','green','orange')):
    m=M(); w,d,h=.32,.17,.2; fs=m.box((0,0,h/2),(w,d,h),.004,c); m.bm.normal_update()
    for f in fs:
        if f.normal.y<-.99: m.region(f,'toy%d'%k,Vector((1,0,0)),Vector((0,0,1)),-w/2,0,w/2,h)
        if f.normal.y>.99: m.region(f,'toy%d'%k,Vector((-1,0,0)),Vector((0,0,1)),-w/2,0,w/2,h)
    m.done('ToyBox%d'%k)
# framed posters
for k in range(4):
    m=M(); w,h=.345,.46; b=.028
    for c,d in (((0,-.0125,h/2+b/2),(w+2*b,.025,b)),((0,-.0125,-h/2-b/2),(w+2*b,.025,b)),((-w/2-b/2,-.0125,0),(b,.025,h)),((w/2+b/2,-.0125,0),(b,.025,h))): m.box(c,d,.004,wood='woodlight' if k%2 else 'wood')
    m.plate([(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)],.012,'poster%d'%k,(-w/2,-h/2,w/2,h/2),'ink'); m.done('Poster%d'%k)
# lantern, origin on the wall
m=M(); m.box((0,-.008,.0),(.06,.016,.14),.004,'iron'); m.cyl((0,-.01,.04),(0,-.15,.075),.008,6,'iron'); m.cyl((0,-.15,.08),(0,-.15,.03),.005,6,'iron'); T=Matrix.Translation((0,-.15,0)); m.lathe([(.062,-.205),(.062,-.19),(.05,-.18),(0,-.18)],12,'iron',T); m.lathe([(0,-.205),(.062,-.205)],12,'iron',T,close=False); m.lathe([(.055,-.025),(.075,-.03),(.07,-.018),(.035,.012),(.02,.03),(0,.03)],12,'iron',T); m.lathe([(0,-.03),(.055,-.03)],12,'iron',T)
for i in range(4): a=math.pi/4+i*math.pi/2; m.cyl((.052*math.cos(a),-.15+.052*math.sin(a),-.185),(.052*math.cos(a),-.15+.052*math.sin(a),-.025),.005,4,'iron',caps=False)
fs=m.lathe([(0,-.178),(.034,-.176),(.042,-.12),(.036,-.05),(0,-.035)],12,'cream',T)[0]; m.mi(fs,1); m.done('Lantern')
# cartons
def carton(name,w,d,h,seed):
    m=M(); fs=m.box((0,0,h/2),(w,d,h),.004,'tape'); m.wood(fs,'card',1.0); m.bm.normal_update()
    for f in fs:
        if abs(f.normal.y)>.99: q=1 if f.normal.y<0 else -1; hw=min(w,h*1.0)/2; m.region(f,'cardstamp',Vector((q,0,0)),Vector((0,0,1)),-w/2,-(w-h)/2 if w>h else 0,w/2,h+(w-h)/2 if w>h else h)
    m.box((0,0,h+.0005),(w+.002,.055,.002),0,'tape'); m.box((0,-d/2-.0005,h-.03),(.055,.002,.062),0,'tape'); m.box((0,d/2+.0005,h-.03),(.055,.002,.062),0,'tape'); return m.done(name)
carton('CartonL',.52,.40,.36,1); carton('CartonS',.40,.32,.26,2)
# fuel pump
m=M(); m.box((0,0,.05),(.54,.42,.1),.012,'ink'); m.box((0,0,.52),(.46,.35,.84),.03,'red'); m.box((0,0,1.17),(.43,.33,.46),.03,'red'); m.box((0,0,.955),(.48,.37,.035),.008,'cream'); m.box((0,0,1.415),(.47,.36,.04),.01,'cream')
m.plate(rrect(.33,.33,.02,3,0,1.18),.012,'gauge',(-.165,1.015,.165,1.345),'steel',y0=-.165); m.box((0,-.178,.55),(.34,.012,.5),.004,'cream'); m.box((0,-.186,.55),(.28,.01,.44),.004,'red')
for i in range(4): m.box((0,-.192,.42+i*.032),(.2,.008,.014),0,'ink')
m.cyl((0,0,1.43),(0,0,1.50),.07,16,'cream'); T=Matrix.Translation((0,0,1.665))@Matrix.Rotation(math.pi/2,4,'X'); m.lathe([(0,-.055),(.165,-.055),(.19,-.03),(.19,.03),(.165,.055),(0,.055)],28,'cream',T)
for s in (1,-1): 
    p=[(.166*math.cos(a)*1,1.665+.166*math.sin(a)) for a in [2*math.pi*i/28 for i in range(28)]]
    v=[m.bm.verts.new((x*s,-.0565*s,z)) for x,z in p]; f=m.bm.faces.new(v); m.region(f,'globe',Vector((s,0,0)),Vector((0,0,1)),-.17,1.495,.17,1.835)
m.box((.245,-.02,1.02),(.04,.09,.16),.008,'ink'); m.cyl((.285,-.02,1.10),(.285,-.02,.93),.018,8,'steel'); m.cyl((.285,-.02,.94),(.285,-.12,.86),.012,8,'steel')
q=[Vector((.285+.03*math.sin(math.pi*t),-.0+.05*t,1.1+.0*t-.72*math.sin(math.pi*t)**.8+(-.95+0)*0)) if False else Vector((.27+.075*math.sin(math.pi*t),-.02+.1*t,1.08*(1-t)+.30*t-.62*math.sin(math.pi*t)*(1-.45*t))) for t in [i/14 for i in range(15)]]
for a,b2 in zip(q,q[1:]): m.cyl(a,b2,.013,7,'ink',caps=False)
m.done('Pump')
# A-frame board
m=M(); w,h=.62,1.05
for s in (-1,1):
    n0=set(m.bm.verts)
    for c,d in (((-w/2+.025,0,h/2),(.05,.028,h)),((w/2-.025,0,h/2),(.05,.028,h)),((0,0,h-.025),(w-.1,.026,.05)),((0,0,.17),(w-.1,.026,.05))): m.box(c,d,.005,wood='wood')
    p=[(-w/2+.05,.195),(w/2-.05,.195),(w/2-.05,h-.05),(-w/2+.05,h-.05)]; m.plate(p,.012,'chalk',(-w/2+.05,.195,w/2-.05,h-.05),'ink',y0=.006,back=True)
    vs=[v for v in m.bm.verts if v not in n0]; R=Matrix.Translation((0,0,h*math.cos(math.radians(13))))@Matrix.Rotation(math.radians(-13),4,'X')@Matrix.Translation((0,-.014,-h)); 
    if s>0: R=Matrix.Rotation(math.pi,4,'Z')@R
    bmesh.ops.transform(m.bm,matrix=R,verts=vs)
m.done('AFrame')
# gumball machine
m=M(); m.lathe([(0,0),(.21,0),(.21,.015),(.19,.03),(.07,.05),(.03,.075),(.022,.1),(.022,.62),(.05,.64),(.05,.655),(0,.655)],20,'iron'); m.lathe([(0,.655),(.10,.655),(.115,.67),(.10,.86),(.112,.875),(.112,.89),(.09,.9),(0,.9)],20,'red'); m.box((0,-.105,.775),(.11,.03,.13),.006,'steel'); m.box((0,-.122,.735),(.07,.012,.045),.003,'ink'); T=Matrix.Translation((0,-.12,.81))@Matrix.Rotation(math.pi/2,4,'X'); m.lathe([(.026,0),(.024,.014),(0,.014)],14,'metal',T); m.box((0,-.139,.81),(.044,.012,.012),.002,'steel')
fs=m.sphere((0,0,1.05),.17,'white',20,12); m.mi(fs,2); m.lathe([(.075,1.195),(.08,1.205),(.07,1.225),(.02,1.24),(.018,1.255),(0,1.262)],18,'red'); cs=['red','yellow','blue','green','orange','pink','white','purple']; balls=[]; tr=0
while len(balls)<62 and tr<60000:
    tr+=1; p=Vector((random.uniform(-.14,.14),random.uniform(-.14,.14),random.uniform(-.145,.045)))
    if p.length<.14 and (p.length>.085 or p.z>0) and all((p-q).length>.043 for q in balls): balls.append(p)
for i,p in enumerate(balls):
    m.sphere(p+Vector((0,0,1.05)),.0235,cs[i%8],7,5)
m.done('Gumball')
# plant in a barrel
m=M(); m.lathe([(0,0),(.19,0),(.225,.12),(.235,.22),(.225,.32),(.20,.42),(.175,.42),(.175,.38),(0,.38)],16,['brown']*5+['brown','brown','soil'],smooth=False)
n=16; a=U['wood']
for f in m.bm.faces:
    c=f.calc_center_median()
    if .01<c.z<.41 and Vector((c.x,c.y)).length>.19: m.wood([f],'wood',1.6)
for z0,z1,r in ((.075,.115,.222),(.315,.355,.2235)): m.lathe([(r,z0),(r+.006,z0),(r+.004,z1),(r-.004,z1)],16,'iron',smooth=False)
def leaf(base,tip_dir,Ln,Wd,droop,col):
    d=tip_dir.normalized(); side=d.cross(Vector((0,0,1))).normalized(); K=9; rows=[]
    prof=[.0,.55,.88,1.,.98,.84,.62,.34,.0]
    for i in range(K):
        t=i/(K-1); p=base+d*Ln*t+Vector((0,0,-droop*t*t)); w=Wd*prof[i]; nrm=side.cross(d).normalized()
        rows.append((p-side*w-nrm*w*-.28,p,p+side*w-nrm*w*-.28))
    for off,flip in ((.0,False),(-.0025,True)):
        vr=[[m.bm.verts.new(q+Vector((0,0,off))) for q in r] for r in rows]
        for i in range(K-1):
            for j in (0,1):
                q=[vr[i][j],vr[i][j+1],vr[i+1][j+1],vr[i+1][j]]; q=q[::-1] if not flip else q; f=m.bm.faces.new(q); m.sw([f],col if j else ('leaf2' if col=='leaf' else 'leaf'))
for i in range(15):
    a=i*2.39996; t=i/14; hh=.30+.72*t; rad=.26-.17*t; b0=Vector((.045*math.cos(a),.045*math.sin(a),.38)); top=Vector((rad*math.cos(a),rad*math.sin(a),.38+hh)); mid=b0.lerp(top,.5)+Vector((-.03*math.cos(a),-.03*math.sin(a),.04))
    m.cyl(b0,mid,.010,5,'stem',.009,False); m.cyl(mid,top,.009,5,'stem',.006,False); dr=Vector((math.cos(a),math.sin(a),.35+.55*t)); leaf(top,dr,.50-.10*t,.165-.03*t,.30-.06*t,'leaf' if i%2 else 'green')
m.done('Plant',60)
# pencil cup
m=M(); m.lathe([(0,0),(.042,0),(.044,.005),(.044,.1),(.04,.1),(.04,.01),(0,.01)],14,'steel')
for i,c in enumerate(('red','yellow','blue','green','orange')):
    a=i*1.25; b0=Vector((.012*math.cos(a),.012*math.sin(a),.012)); t0=Vector((.045*math.cos(a),.045*math.sin(a),.165+.01*(i%3))); m.cyl(b0,t0,.0042,6,c); d=(t0-b0).normalized(); m.cyl(t0,t0+d*.014,.0042,6,'tape',.0008)
for s,c in ((-1,'CH'),(1,'red')):
    b0=Vector((.01*s,.02,.012)); t0=Vector((.05*s,.03,.27)); m.cyl(b0,t0,.0025,5,'tape'); d=(t0-b0).normalized(); p0=t0; p1=t0-d*.07
    for flip in (0,1):
        o=Vector((0,.0006*(1 if flip else -1),0)); q=[p1+o,p1+Vector((.1*s,0,.006))+o,p0+Vector((.1*s,0,.006))+o,p0+o]
        if (s>0)==bool(flip): q=q[::-1]
        f=m.bm.faces.new([m.bm.verts.new(x) for x in q]); m.sw([f],c if c!='CH' else 'white')
        if c=='CH':
            du=(chk[2]-chk[0])/24*6
            for l in f.loops: l[m.uv].uv=(chk[0]+du*abs(l.vert.co.x-p1.x)/.1,chk[1]+(chk[3]-chk[1])*max(0,min(1,(l.vert.co.z-p1.z)/.07)))
m.done('PencilCup')
# mat
m=M(); fs=m.box((0,0,.009),(1.0,.625,.018),.005,'tape'); m.bm.normal_update()
for f in fs:
    if f.normal.z>.99: m.region(f,'mat',Vector((1,0,0)),Vector((0,1,0)),-.5,-.3125,.5,.3125)
m.done('Mat')
obs=[o for o in sc.objects if o.type=='MESH']; tot=0
for o in obs: o.data.calc_loop_triangles(); k=len(o.data.loop_triangles); tot+=k; d=o.dimensions; print('OBJ %-11s tris %5d  %.2f x %.2f x %.2f'%(o.name,k,*d))
print('TOTAL',tot)
for o in sc.objects: o.select_set(o.type=='MESH')
dst=os.path.join(H,'..','..','Assets','_Game','Art','Models','Decor') if '--export' in sys.argv else OUT; os.makedirs(dst,exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Decor.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,mesh_smooth_type='OFF',bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP',add_leaf_bones=False)
# preview
pos={'Lamp':(-2.6,.2,2.35),'Bunting':(0,1.6,2.95),'Checker':(1.6,1.6,2.25),'TireStack':(-1.1,.5,0),'TiresSmall':(-1.6,-1.3,0),'Lantern':(-1.9,1.55,1.6),'CartonL':(.15,.4,0),'CartonS':(.15,.4,.363),'Pump':(-.35,.6,0),'AFrame':(.95,.1,0),'Gumball':(1.75,.2,0),'Plant':(2.6,.5,0),'PencilCup':(-.9,-1.5,0),'Mat':(.4,-1.0,0)}
for i in range(9): pos['Sign%d'%i]=(-2.6+1.02*(i%6)+(0 if i<6 else .0),1.6,2.35-.62*(i//6)) if i<4 else (-2.6+1.02*(i-4)+.2,1.6,1.62)
for i in range(6): pos['ToyBox%d'%i]=(-.6+.37*(i%3)+(i//3)*.05,-1.55 if i<3 else -1.5,0 if i<3 else .2)
for i in range(4): pos['Poster%d'%i]=(-1.4+.45*i,1.6,1.02)
for i,n in enumerate(('CupTallGold','CupTallSilver','CupWideSilver','CupWideBronze','CupSlimGold','CupSlimBronze')): pos[n]=(6+.36*i,0,0)
for i in range(5): pos['WindowBox%d'%i]=(6+.5*(i%4),-.9,0) if i<4 else (6.1,-.9,.246)
for i in range(3): pos['DisplayCard%d'%i]=(6.1+.5*i,.6,0)
pos['TireStack']=(8.6,.2,0); pos['TiresSmall']=(8.4,-.9,0)
for n,p in pos.items(): bpy.data.objects[n].location=p
def box(loc,s,c):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.scale=s; mm=mat('x'); mm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*c,1); o.data.materials.append(mm)
box((0,0,-.05),(12,8,.1),(.45,.36,.28)); box((8,1.66,2),(16,.1,6),(.12,.24,.38)); box((8,0,-.05),(12,8,.1),(.45,.36,.28))
sc.render.engine='CYCLES'; sc.cycles.samples=24; sc.cycles.use_denoising=True; sc.view_settings.view_transform='Standard'
try: pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.cycles.device='GPU'
except Exception as e: print(e)
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.86,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
l=bpy.data.lights.new('k','AREA'); l.energy=260; l.size=3; o=bpy.data.objects.new('k',l); o.location=(-3,-5,5); o.rotation_euler=(Vector((0,0,.8))-o.location).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
cd=bpy.data.cameras.new('c'); c=bpy.data.objects.new('c',cd); sc.collection.objects.link(c); sc.camera=c
def shot(n,loc,tg,lens,res):
    c.location=loc; c.rotation_euler=(Vector(tg)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); cd.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=os.path.join(OUT,n); sc.render.image_settings.file_format='JPEG'; bpy.ops.render.render(write_still=True)
if '--norender' not in sys.argv:
    l.energy=300; o.location=(5,-5,5); o.rotation_euler=(Vector((7.2,0,.2))-o.location).to_track_quat('-Z','Y').to_euler()
    shot('new.jpg',(7.3,-3.6,1.5),(7.3,0,.2),42,(1600,900)); shot('cups.jpg',(6.9,-1.5,.75),(6.9,0,.2),38,(1600,700)); shot('tires.jpg',(8.1,-2.6,.9),(8.55,0,.33),50,(1200,800))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'Decor.blend'))
