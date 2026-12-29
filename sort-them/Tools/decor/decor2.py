import os, sys
os.environ['DECOR_ATLAS']='DecorAtlas2'; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from kit import *
from mathutils import noise
random.seed(11)
GLOSS=mat('Gloss'); NEON=mat('Neon'); X,Z=Vector((1,0,0)),Vector((0,0,1))
def tex(m): t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=img; return t.outputs[0]
g=GLOSS.node_tree.nodes['Principled BSDF']; g.inputs['Roughness'].default_value=.22; GLOSS.node_tree.links.new(tex(GLOSS),g.inputs['Base Color'])
g=NEON.node_tree.nodes['Principled BSDF']; g.inputs['Base Color'].default_value=(0,0,0,1); g.inputs['Emission Strength'].default_value=1.5; NEON.node_tree.links.new(tex(NEON),g.inputs['Emission Color'])
SLOT=[('',ATLAS),('~Glow',GLOW),('~Gloss',GLOSS),('~Metal',METAL),('~Neon',NEON)]; GL,GS,ME,NE=1,2,3,4
def done(m,name,sharp=40):
    m.bm.normal_update(); used=sorted(set(f.material_index for f in m.bm.faces))
    for k in used:
        b=m.bm.copy(); bmesh.ops.delete(b,geom=[f for f in b.faces if f.material_index!=k],context='FACES')
        for f in b.faces: f.material_index=0; f.smooth=True
        n=name+SLOT[k][0]; me=bpy.data.meshes.new(n); b.to_mesh(me); b.free(); me.materials.append(SLOT[k][1]); ob=bpy.data.objects.new(n,me); sc.collection.objects.link(ob)
        for o in bpy.context.selected_objects: o.select_set(False)
        ob.select_set(True); bpy.context.view_layer.objects.active=ob; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(sharp),keep_sharp_edges=True)
    m.bm.free()
def since(m,n0): return [v for v in m.bm.verts if not n0 or v not in n0]
def move(m,n0,mt): bmesh.ops.transform(m.bm,matrix=mt,verts=since(m,n0))
def quad(m,p,rg=None,col=None):
    f=m.bm.faces.new([m.bm.verts.new(q) for q in p])
    if rg:
        a=U[rg]
        for l,(u,v) in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[m.uv].uv=(a[0]+(a[2]-a[0])*u,a[1]+(a[3]-a[1])*v)
    else: m.sw([f],col)
    return f
def extr(m,pts,y0,y1,col,front=None,rect=None):
    a=[m.bm.verts.new((x,y0,z)) for x,z in pts]; b=[m.bm.verts.new((x,y1,z)) for x,z in pts]; n=len(pts); fs=[m.bm.faces.new(a),m.bm.faces.new(b[::-1])]+[m.bm.faces.new((a[(i+1)%n],a[i],b[i],b[(i+1)%n])) for i in range(n)]; m.sw(fs,col)
    if front: m.region(fs[0],front,X,Z,*rect)
    return fs
def ring(m,R,r,n,k,col,T=None,flat=1.0):
    vs=[[m.bm.verts.new(((R+r*math.cos(b))*math.cos(a),r*flat*math.sin(b),(R+r*math.cos(b))*math.sin(a))) for b in [2*math.pi*j/k for j in range(k)]] for a in [2*math.pi*i/n for i in range(n)]]; fs=[]
    for i in range(n):
        A,B=vs[i],vs[(i+1)%n]
        for j in range(k): fs.append(m.bm.faces.new((A[j],A[(j+1)%k],B[(j+1)%k],B[j])))
    m.sw(fs,col)
    if T: bmesh.ops.transform(m.bm,matrix=T,verts=[v for q in vs for v in q])
    return fs
RX=Matrix.Rotation(math.pi/2,4,'X')
def tubeT(m,path,rad,n,col,flat=1.0,up=None):
    P=[Vector(p) for p in path]; K=len(P); rings=[]; prev=None
    for i,p in enumerate(P):
        d=(P[min(i+1,K-1)]-P[max(i-1,0)]).normalized()
        if prev is None: q=up or (Z if abs(d.z)<.8 else X); u=(q-d*q.dot(d)).normalized()
        else: u=(prev-d*prev.dot(d)).normalized()
        prev=u; v=d.cross(u); rings.append([m.bm.verts.new(p+u*rad*math.cos(2*math.pi*j/n)+v*rad*flat*math.sin(2*math.pi*j/n)) for j in range(n)])
    fs=[m.bm.faces.new((a[j],a[(j+1)%n],b[(j+1)%n],b[j])) for a,b in zip(rings,rings[1:]) for j in range(n)]; fs.append(m.bm.faces.new(rings[0][::-1])); fs.append(m.bm.faces.new(rings[-1])); m.sw(fs,col); return fs
def corner(m,x,y,z,sx,sy,sz,q=.034,o=.0016): return list(m.box((x-sx*(q/2-o),y-sy*(q/2-o),z-sz*(q/2-o)),(q,q,q),.0045,'chrome'))
# toolboxes
for n,c in (('Red','red'),('Blue','blue')):
    m=M(); w,d,h=.46,.20,.15; mt=[]; fs=list(m.box((0,0,(h-.003)/2),(w,d,h-.003),.006,c)); m.box((0,0,h),(w-.008,d-.008,.012),0,'ink'); W,D=w+.004,d+.004
    pr=[(-D/2,h+.002),(D/2,h+.002),(D/2,h+.026),(D/2-.010,h+.040),(.050,h+.077),(.030,h+.081),(-.030,h+.081),(-.050,h+.077),(-D/2+.010,h+.040),(-D/2,h+.026)]; k=len(pr)
    a=[m.bm.verts.new((-W/2,y,z)) for y,z in pr]; b=[m.bm.verts.new((W/2,y,z)) for y,z in pr]; f2=[m.bm.faces.new(a[::-1]),m.bm.faces.new(b)]+[m.bm.faces.new((a[i],a[(i+1)%k],b[(i+1)%k],b[i])) for i in range(k)]; m.sw(f2,c); fs+=f2; m.mi(fs,GS)
    for x in (-.13,.13):
        mt+=list(m.box((x,-D/2-.0015,h+.016),(.036,.005,.022),.0015,'chrome')); mt+=list(m.box((x,-D/2-.005,h-.006),(.026,.005,.046),.002,'chrome')); mt+=list(m.box((x,-d/2-.0015,h-.030),(.036,.005,.020),.0015,'chrome')); mt+=m.cyl((x-.013,-D/2-.006,h+.017),(x+.013,-D/2-.006,h+.017),.0035,6,'chrome')
    for sx in (-1,1):
        for sy in (-1,1): mt+=corner(m,sx*w/2,sy*d/2,0,sx,sy,-1)
        mt+=list(m.box((sx*.105,0,h+.082),(.034,.030,.004),.0015,'chrome'))
    mt+=tubeT(m,spline([(-.105,0,h+.080),(-.105,0,h+.108),(-.092,0,h+.126),(-.070,0,h+.132),(.070,0,h+.132),(.092,0,h+.126),(.105,0,h+.108),(.105,0,h+.080)],2),.0055,7,'chrome'); m.mi(mt,ME); m.cyl((-.062,0,h+.132),(.062,0,h+.132),.0115,10,'ink')
    quad(m,[(-.05,-d/2-.0012,.045),(.05,-d/2-.0012,.045),(.05,-d/2-.0012,.095),(-.05,-d/2-.0012,.095)],'tools'); done(m,'ToolBox'+n)
for n,c in (('Red','red'),('Teal','teal')):
    m=M(); w,d,h=.56,.29,.42; mt=[]; y=-d/2; ft=.012; fs=list(m.box((0,0,(h+ft)/2-.001),(w,d,h-ft-.002),.006,c)); m.box((0,0,h),(w-.010,d-.010,.012),0,'ink'); fs+=list(m.box((0,0,h+.021),(w+.006,d+.006,.038),.010,c))
    hs=[.062,.062,.078,.104]; gap=.007; tot=sum(hs)+gap*3; z=h-.026; m.box((0,y-.0005,z-tot/2),(w-.062,.003,tot-.012),0,'ink')
    for i,q in enumerate(hs):
        o=.10 if (i==1 and n=='Red') or (i==2 and n=='Teal') else 0; zc=z-q/2; z-=q+gap; fs+=list(m.box((0,y-.006-o,zc),(w-.050,.012,q),.0035,c)); mt+=list(m.box((0,y-.018-o,zc+q*.20),(w-.17,.006,.012),.002,'chrome'))
        for s in (-1,1): mt+=list(m.box((s*(w/2-.105),y-.014-o,zc+q*.20),(.012,.008,.010),0,'chrome'))
        if o:
            for s in (-1,1): m.box((s*(w/2-.038),y-o/2,zc-.006),(.004,o,q*.66),0,'steel')
            m.box((0,y-o/2,zc-q*.33),(w-.080,o,.004),0,'steel'); mt+=m.cyl((-.19,y-o*.55,zc-q*.33+.013),(-.06,y-o*.45,zc-q*.33+.013),.010,8,'chrome'); mt+=m.cyl((-.02,y-o*.35,zc-q*.33+.012),(.13,y-o*.6,zc-q*.33+.012),.009,8,'chrome'); m.cyl((.10,y-o*.3,zc-q*.33+.013),(.19,y-o*.45,zc-q*.33+.013),.011,8,'yellow')
    for s in (-1,1):
        for yy in (-.055,.055): mt+=list(m.box((s*(w/2+.0015),yy,h*.62),(.005,.026,.034),.0015,'chrome'))
        mt+=tubeT(m,spline([(s*(w/2),-.055,h*.62),(s*(w/2+.020),-.054,h*.62),(s*(w/2+.031),-.040,h*.62),(s*(w/2+.031),.040,h*.62),(s*(w/2+.020),.054,h*.62),(s*(w/2),.055,h*.62)],3),.0055,7,'chrome')
        for sy in (-1,1): mt+=corner(m,s*(w+.006)/2,sy*(d+.006)/2,h+.040,s,sy,1,.030)
        for yy in (-.10,.10): m.box((s*.23,yy,.006),(.045,.045,.013),.002,'ink')
    mt+=list(m.box((0,-(d+.006)/2-.0015,h+.014),(.044,.005,.020),.0015,'chrome')); mt+=list(m.box((0,-(d+.006)/2-.005,h+.002),(.028,.005,.036),.002,'chrome')); m.mi(fs,GS); m.mi(mt,ME); done(m,'ToolChest'+n)
# cloth banners, origin on the beam bottom
for k in range(4):
    m=M(); w,h=.56,1.17; a=U['banner%d'%k]; nx,nz=6,9; top=-.075
    P=lambda i,j,s:Vector((-w/2+w*i/nx,(.020*math.sin(3.1*i/nx*2+k)+.016*math.sin(5*j/nz+k*2))*(j/nz)+s*.002,top-h*j/nz))
    for s in (-1,1):
        v=[[m.bm.verts.new(P(i,j,s)) for i in range(nx+1)] for j in range(nz+1)]
        for j in range(nz):
            for i in range(nx):
                q=[(j,i),(j+1,i),(j+1,i+1),(j,i+1)]; q=q if s<0 else q[::-1]; f=m.bm.faces.new([v[p][r] for p,r in q])
                for l,(p,r) in zip(f.loops,q): u=r/nx if s<0 else 1-r/nx; l[m.uv].uv=(a[0]+(a[2]-a[0])*(.004+.992*u),a[3]-(a[3]-a[1])*(.004+.992*p/nz))
    m.cyl((-w/2-.04,0,top),(w/2+.04,0,top),.013,8,'brass')
    for x in (-w/2-.05,w/2+.05): m.sphere((x,0,top),.02,'brass',8,6)
    for s in (-1,1): m.cyl((s*w*.42,0,top),(s*w*.30,0,0),.004,4,'rope',caps=False)
    done(m,'Banner%d'%k,60)
# bulb string 12 m
m=M(); L=12.0; sag=.40; zf=lambda x:-sag*(1-(2*x/L)**2); pts=[Vector((-L/2+L*i/24,0,zf(-L/2+L*i/24))) for i in range(25)]
for a,b2 in zip(pts,pts[1:]): m.cyl(a,b2,.010,4,'ink',caps=False)
for i in range(13):
    x=-L/2+L*(i+.5)/13; z=zf(x); T=Matrix.Translation((x,0,z)); m.lathe([(0,.012),(.016,.010),(.020,-.02),(.026,-.075),(.0,-.076)][::-1],8,'ink',T)
    f=m.lathe([(0,-.205),(.022,-.198),(.036,-.165),(.032,-.125),(.017,-.09),(.013,-.076)],8,'cream',T)[0]; m.mi(f,GL)
    for j in range(5):
        t=2*math.pi*j/5+.3*i; q=[(.027,-.074),(.058,-.125),(.054,-.19),(.0,-.242)]; q=[Vector((x+r*math.cos(t),r*math.sin(t),z+zz)) for r,zz in q]
        for a,b2 in zip(q,q[1:]): m.cyl(a,b2,.0032,3,'brass',caps=False)
    n0=set(m.bm.verts); ring(m,.0585,.0032,10,3,'brass'); move(m,n0,Matrix.Translation((x,0,z-.135))@RX)
done(m,'BulbString',50)
# steering wheel clock, origin on the beam bottom, face to -Y
m=M(); C=-1.08; R=.37; TC=Matrix.Translation((0,0,C)); wd=U['wooddark']; seg,k=48,10; vs=[]
for i in range(seg):
    a=2*math.pi*i/seg; row=[]
    for j in range(k): b=2*math.pi*j/k; g2=.0016*(1-abs(math.sin(a*12)))*(math.cos(b)<-.3); row.append(m.bm.verts.new(TC@Vector(((R+(.026-g2)*math.cos(b))*math.cos(a),(.023-g2)*math.sin(b),(R+(.026-g2)*math.cos(b))*math.sin(a)))))
    vs.append(row)
for i in range(seg):
    for j in range(k):
        q=[(i,j),(i,j+1),(i+1,j+1),(i+1,j)]; f=m.bm.faces.new([vs[a%seg][b%k] for a,b in q]); f.material_index=GS; s=i%12
        for l,(a,b) in zip(f.loops,q): l[m.uv].uv=(wd[0]+(wd[2]-wd[0])*(.05+.4*b/k+.5*((i//12)%2)),wd[1]+(wd[3]-wd[1])*(.02+.96*(a-i+s)/12))
mt=[]
for a in (90,210,330):
    n0=set(m.bm.verts); o=[(-.040,.13),(.040,.13),(.026,.25),(.036,R-.004),(-.036,R-.004),(-.026,.25)]; mt+=extr(m,o,-.006,.006,'chrome')
    for r in (.185,.235,.285): m.lathe([(0,-.0085),(.013,-.0085),(.015,-.006)],10,'ink',Matrix.Translation((0,0,r))@RX@Matrix.Rotation(math.pi,4,'X')); m.lathe([(0,-.0085),(.013,-.0085),(.015,-.006)],10,'ink',Matrix.Translation((0,0,r))@RX)
    for s in (-1,1):
        for y in (-1,1): mt+=m.sphere((s*.020,y*.008,R-.030),.007,'chrome',6,4)
    move(m,n0,TC@Matrix.Rotation(math.radians(a-90),4,'Y'))
mt+=m.lathe([(.150,-.030),(.158,-.030),(.164,-.036),(.166,.026),(.172,.034),(.172,.046),(.162,.052),(.152,.046),(.150,.036)],40,'chrome',TC@RX)[0]
f=m.bm.faces.new([m.bm.verts.new((.153*math.cos(a),-.036,C+.153*math.sin(a))) for a in [2*math.pi*i/36 for i in range(36)]]); m.region(f,'clock',X,Z,-.153*1.02,C-.153*1.02,.153*1.02,C+.153*1.02)
mt+=m.lathe([(0,-.074),(.05,-.072),(.10,-.062),(.135,-.044),(.150,-.030),(.166,-.026)],36,'chrome',TC@RX)[0]; mt+=m.lathe([(0,-.088),(.022,-.086),(.030,-.078),(.034,-.070)],20,'chrome',TC@RX)[0]
for i in range(8):
    a=2*math.pi*i/8+.2; n0=set(m.bm.verts); mt+=m.lathe([(0,.011),(.011,.011),(.013,.008),(.013,0)][::-1],6,'chrome')[0]; move(m,n0,Matrix.Translation((.122*math.cos(a),.050,C+.122*math.sin(a)))@Matrix.Rotation(-math.pi/2,4,'X'))
for s in (-1,1):
    x0=.21; zr=C+math.sqrt(R*R-x0*x0)+.012; mt+=ring(m,.034,.006,12,5,'iron',Matrix.Translation((s*x0,0,zr-.012))@Matrix.Rotation(math.pi/2,4,'Z')); n=int((-.03-zr)/.036)
    for i in range(n+1): z=zr+.030+i*(-.045-zr-.030)/n; mt+=ring(m,.0155,.0042,8,4,'iron',Matrix.Translation((s*x0,0,z))@Matrix.Rotation(math.pi/2*(i%2),4,'Z')@Matrix.Diagonal((.62,1,1.45,1)))
    m.box((s*x0,0,-.036),(.05,.05,.016),.003,'iron')
m.box((0,0,-.014),(.56,.09,.028),.006,wood='wooddark'); m.mi(mt,ME); done(m,'WheelClock',38)
for n,Ln,w,c,y in (('ClockHour',.080,.017,'ink',0),('ClockMinute',.120,.011,'ink',-.003),('ClockSecond',.126,.004,'red',-.006)):
    m=M(); extr(m,[(-w*.5,-.024),(w*.5,-.024),(w*.62,Ln*.62),(0,Ln),(-w*.62,Ln*.62)],y-.002,y,c); m.cyl((0,y,0),(0,y-.005,0),.011 if c=='ink' else .007,12,c); done(m,n)
# wheels with rims; T maps wheel axis Z (0..W) into place
def rim(m,R,W,T,kind):
    n0=set(m.bm.verts); r=R*.60; mt=[]; col={'wire':'chrome','rally':'gold','steel':'cream'}[kind]
    f,_=m.lathe([(r*1.03,.05*W),(r*.97,.03*W),(r*.93,.10*W),(r*.90,.30*W),(r*.90,.70*W),(r*.93,.90*W),(r*.97,.97*W),(r*1.03,.95*W)][::-1],24,'chrome' if kind!='steel' else 'cream'); (mt if kind!='steel' else []).extend(f); hub=.62*W
    if kind=='wire':
        mt+=m.lathe([(0,.18*W),(r*.13,.18*W),(r*.16,.24*W),(r*.13,.34*W),(r*.13,.90*W),(0,.92*W)],12,'chrome')[0]
        for s in (1,-1): mt+=list(m.box((s*r*.13,0,.95*W),(r*.2,r*.10,.05*W),.002,'chrome'))
        for i in range(20):
            a=2*math.pi*i/20; b=a+(.32 if i%2 else -.32); z0=(.80 if i%4<2 else .36)*W; mt+=m.cyl((r*.13*math.cos(b),r*.13*math.sin(b),z0),(r*.92*math.cos(a),r*.92*math.sin(a),.52*W),r*.018,3,'chrome',caps=False)
    elif kind=='rally':
        mt+=m.lathe([(0,.80*W),(r*.12,.80*W),(r*.15,.74*W),(r*.30,.70*W),(r*.30,.55*W),(0,.55*W)][::-1],16,'gold')[0]
        for i in range(8):
            a=2*math.pi*i/8; n1=set(m.bm.verts); mt+=extr(m,[(-r*.10,r*.24),(r*.10,r*.24),(r*.07,r*.6),(r*.13,r*.95),(-r*.13,r*.95),(-r*.07,r*.6)],-.70*W,-.58*W,'gold'); move(m,n1,Matrix.Rotation(a,4,'Z')@Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1))))
        m.lathe([(0,.50*W),(r*.86,.50*W),(r*.905,.46*W)][::-1],24,'black'); m.lathe([(0,.40*W),(r*.30,.40*W),(r*.86,.44*W),(r*.905,.46*W)],24,'gold')
    else:
        m.lathe([(0,.60*W),(r*.28,.60*W),(r*.42,.50*W),(r*.72,.66*W),(r*.92,.52*W)][::-1],24,'red'); mt+=m.lathe([(0,.86*W),(r*.12,.85*W),(r*.24,.76*W),(r*.27,.60*W)][::-1],18,'chrome')[0]
        m.lathe([(0,.44*W),(r*.28,.44*W),(r*.42,.36*W),(r*.72,.54*W),(r*.905,.46*W)],24,'red')
        for i in range(10): a=2*math.pi*i/10; m.lathe([(0,.668*W),(r*.055,.655*W)][::-1],8,'black',Matrix.Translation((r*.70*math.cos(a),r*.70*math.sin(a),.004)))
    m.mi(mt,ME); move(m,n0,T)
UP=Matrix.Rotation(math.pi/2,4,'X')
for n,kind in (('Wire','wire'),('Rally','rally'),('Steel','steel')):
    m=M(); R=.19; W=.105; T=Matrix.Translation((0,W/2,R*.995))@Matrix.Rotation(math.radians(-7),4,'X')@Matrix.Rotation(.4,4,'Y')@UP; tire(m,R,W,T,26,False); rim(m,R,W,T,kind); done(m,'Wheel'+n,35)
m=M()
for i,(dx,dy,rt) in enumerate(((0,0,.5),(.03,.02,2.2))): tire(m,.33,.19,Matrix.Translation((dx,dy,i*.19))@Matrix.Rotation(rt,4,'Z'),32,False)
T=Matrix.Translation((.02,.02,.38))@Matrix.Rotation(1.2,4,'Z'); tire(m,.33,.19,T,32,False); rim(m,.33,.19,T,'wire'); T=Matrix.Translation((-.10,-.40,.325))@Matrix.Rotation(math.radians(8),4,'Z')@Matrix.Rotation(math.radians(-13),4,'X')@Matrix.Rotation(.3,4,'Y')@UP; tire(m,.33,.19,T,32,False); rim(m,.33,.19,T,'rally'); done(m,'WheelStack',35)
# old fuel pump
m=M(); fs=[]; mt=[]; m.box((0,0,.045),(.56,.46,.09),.014,'ink'); fs+=list(m.box((0,0,.13),(.48,.38,.09),.02,'teal'))
arch=lambda w,z0,z1,n=12:[(-w/2,z0),(w/2,z0)]+[(w/2*math.cos(math.pi*i/n),z1+w/2*math.sin(math.pi*i/n)) for i in range(n+1)]
def slab(pts,d,b,col):
    n=len(pts); cx=sum(p[0] for p in pts)/n; cz=sum(p[1] for p in pts)/n; ins=[(cx+(x-cx)*(1-b/.2),cz+(z-cz)*(1-b/.62)) for x,z in pts]; L=[(ins,-d/2),(pts,-d/2+b),(pts,d/2-b),(ins,d/2)]; V=[[m.bm.verts.new((x,y,z)) for x,z in p] for p,y in L]; o=[m.bm.faces.new(V[0]),m.bm.faces.new(V[3][::-1])]
    for A,B in zip(V,V[1:]): o+=[m.bm.faces.new((A[(i+1)%n],A[i],B[i],B[(i+1)%n])) for i in range(n)]
    m.sw(o,col); return o
fs+=slab(arch(.42,.17,1.19),.33,.022,'teal'); T=Matrix.Translation((0,0,1.19))@RX
for sg in (0,math.pi):
    Q=Matrix.Rotation(sg,4,'Z')@T; mt+=m.lathe([(.150,.150),(.178,.152),(.186,.172),(.178,.190),(.160,.186),(.152,.176)],28,'chrome',Q)[0]
    f=m.bm.faces.new([m.bm.verts.new(Matrix.Rotation(sg,4,'Z')@Vector((.156*math.cos(a),-.176,1.19+.156*math.sin(a)))) for a in [2*math.pi*i/28 for i in range(28)]]); s=1 if sg==0 else -1; m.region(f,'dial',X*s,Z,-.158,1.032,.158,1.348)
quad(m,[(-.085,-.168,.72),(.085,-.168,.72),(.085,-.168,.94),(-.085,-.168,.94)],'pumpplate')
for z in (.26,.62): mt+=list(m.box((0,-.166,z),(.34,.010,.014),.002,'chrome'))
for i in range(5): m.box((0,-.166,.34+i*.045),(.20,.008,.016),0,'ink')
mt+=m.lathe([(0,1.40),(.085,1.40),(.085,1.425),(.055,1.44),(.055,1.475),(.075,1.49),(0,1.49)],18,'chrome')[0]
T=Matrix.Translation((0,0,1.655))@RX; m.lathe([(0,-.05),(.15,-.05),(.172,-.03),(.172,.03),(.15,.05),(0,.05)],28,'white',T)
for s in (1,-1): f=m.bm.faces.new([m.bm.verts.new((s*.150*math.cos(a),-s*.0515,1.655+.150*math.sin(a))) for a in [2*math.pi*i/28 for i in range(28)]]); m.region(f,'globe2',X*s,Z,-.152,1.503,.152,1.807)
m.box((.225,0,.98),(.04,.08,.12),.008,'ink'); mt+=m.cyl((.262,0,1.05),(.262,0,.90),.017,8,'brass'); mt+=m.cyl((.262,0,.91),(.262,-.10,.84),.011,8,'brass')
h=spline([(.262,0,1.05),(.30,.02,1.16),(.37,.04,1.02),(.385,.05,.62),(.33,.05,.36),(.24,.03,.30),(.20,.02,.33)],4); tube(m,[Vector(p) for p in h],lambda t:.013,7,'ink'); m.mi(fs,GS); m.mi(mt,ME); done(m,'PumpOld',35)
# wooden crates
def slat(m,c,d,wd='crateplain'): 
    fs=m.box(c,d,.003,'pot'); a=U[wd]; m.bm.normal_update(); o=random.random()*.6; ro=random.randrange(3)
    for f in fs:
        n=f.normal; k=max(range(3),key=lambda i:abs(n[i])); ax=[i for i in range(3) if i!=k]; e=max(ax,key=lambda i:d[i]); q=[i for i in ax if i!=e][0]
        for l in f.loops: u=o+(l.vert.co[e]-c[e]+d[e]/2)/1.4; v=(ro+.12+.76*(l.vert.co[q]-c[q]+d[q]/2)/max(d[q],.03))/3; l[m.uv].uv=(a[0]+(a[2]-a[0])*min(.99,u),a[1]+(a[3]-a[1])*min(.99,max(.01,v)))
def gear(m,c,r,t,rot,n=10):
    n0=set(m.bm.verts); p=[]
    for i in range(n):
        for da,q in ((0,.80),(.22,1),(.52,1),(.74,.80)): a=2*math.pi*(i+da)/n; p.append((r*q*math.cos(a),r*q*math.sin(a)))
    fs=extr(m,p,-t/2,t/2,'steel'); fs+=m.cyl((0,-t*.8,0),(0,t*.8,0),r*.34,10,'steel'); m.cyl((0,-t*.86,0),(0,t*.86,0),r*.16,8,'ink'); move(m,n0,Matrix.Translation(c)@rot); return fs
m=M(); w,d,h=.52,.36,.27
for z in (.045,.135,.225):
    for s in (-1,1): slat(m,(0,s*(d/2-.009),z),(w,.018,.078)); slat(m,(s*(w/2-.009),0,z),(.018,d-.036,.078))
for sx in (-1,1):
    for sy in (-1,1): slat(m,(sx*(w/2-.034),sy*(d/2+.006),h/2),(.045,.012,h))
slat(m,(0,0,.01),(w-.04,d-.04,.02)); m.box((0,0,.16),(w-.04,d-.04,.004),0,'soil'); E=lambda x,y,z:Matrix.Rotation(z,4,'Z')@Matrix.Rotation(x,4,'X')@Matrix.Rotation(y,4,'Y'); mt=[]
mt+=gear(m,(-.12,-.03,.255),.10,.024,E(.9,.2,.3)); mt+=gear(m,(.05,.06,.235),.075,.022,E(1.3,.5,1.1)); mt+=gear(m,(.17,-.07,.24),.06,.02,E(.5,.2,2.0),8)
for i in range(1):
    q=[Vector((.028*math.cos(t*.9),.028*math.sin(t*.9),.0036*t)) for t in range(0,42)]; n0=set(m.bm.verts); mt+=tubeT(m,q,.005,5,'chrome'); move(m,n0,Matrix.Translation((.15,.03,.20))@E(.35,.5,0))
n0=set(m.bm.verts); mt+=m.cyl((0,0,0),(0,0,.075),.040,14,'steel'); m.cyl((0,0,.052),(0,0,.056),.0405,14,'ink',caps=False); mt+=m.cyl((0,0,-.10),(0,0,.0),.012,8,'steel'); mt+=ring(m,.022,.008,12,6,'steel',Matrix.Translation((0,0,-.115))); move(m,n0,Matrix.Translation((-.02,-.10,.27))@E(.6,-.5,.2))
n0=set(m.bm.verts); mt+=extr(m,[(-.012,-.13),(.012,-.13),(.010,.09),(.030,.115),(.030,.15),(.010,.135),(-.010,.135),(-.030,.15),(-.030,.115),(-.010,.09)],-.005,.005,'grey'); move(m,n0,Matrix.Translation((-.19,.07,.29))@E(-.5,.5,.4))
mt+=tubeT(m,[Vector(p) for p in spline([(.02,-.13,.19),(.05,-.06,.28),(.12,.0,.31),(.21,.04,.28),(.23,.10,.21)],4)],.017,8,'brass'); m.mi(mt,ME); done(m,'CrateParts',35)
for k in (0,1):
    m=M(); w,d,h=.50,.36,.33
    fs=m.box((0,0,h/2),(w-.02,d-.02,h-.01),0,'pot'); m.bm.normal_update(); st='crate%d'%k
    for f in fs:
        n=f.normal; r=st if abs(n.y)>.9 else 'crateplain'; ax=X*(-1 if n.y>.9 else 1) if abs(n.x)<.9 else Vector((0,1,0)); ay=Z if abs(n.z)<.9 else Vector((0,1,0)); e=(w if abs(n.x)<.9 else d)/2; m.region(f,r,ax,ay,-e,0 if abs(n.z)<.9 else -d/2,e,h if abs(n.z)<.9 else d/2)
    for s in (-1,1):
        for x in (-1,1): slat(m,(x*(w/2-.02),s*(d/2-.004),h/2),(.042,.016,h))
        slat(m,(0,s*(d/2-.004),h-.018),(w-.084,.016,.036)); slat(m,(0,s*(d/2-.004),.018),(w-.084,.016,.036))
        for z in (.018,h-.018): slat(m,(s*(w/2-.004),0,z),(.016,d-.028,.036))
    done(m,'Crate%s'%'AB'[k])
# wooden racing car, nose to +X, length 1 m
m=M(); wp=U['woodpine']; sec=[(-.47,.008,.150,.010),(-.45,.045,.150,.040),(-.36,.085,.155,.072),(-.24,.112,.160,.090),(-.10,.120,.158,.092),(.06,.116,.152,.086),(.22,.102,.146,.076),(.36,.082,.140,.066),(.45,.066,.138,.058),(.475,.050,.138,.046)]; n=20; rows=[]
sec=[(p[0],q[0],q[1],q[2]) for p,q in zip(spline([(a,b,0) for a,b,c,e in sec],2),spline([(b,c,e) for a,b,c,e in sec],2))]
for x,hw,zc,hh in sec: rows.append([m.bm.verts.new((x,hw*math.copysign(abs(math.cos(t))**.85,math.cos(t)),zc+hh*math.copysign(abs(math.sin(t))**.85,math.sin(t)))) for t in [2*math.pi*j/n for j in range(n)]])
def wuv(f,r=wp):
    for l in f.loops: c=l.vert.co; l[m.uv].uv=(r[0]+(r[2]-r[0])*min(.98,max(.02,.5+c.y*1.6+(c.z-.15)*1.1)),r[1]+(r[3]-r[1])*min(.98,max(.02,.5+c.x*.95)))
body=[]
for A,B in zip(rows,rows[1:]):
    for j in range(n): f=m.bm.faces.new((A[j],A[(j+1)%n],B[(j+1)%n],B[j])); wuv(f); body.append(f)
for r,rev in ((rows[0],True),(rows[-1],False)): f=m.bm.faces.new(r if not rev else r[::-1]); wuv(f); body.append(f)
m.bm.normal_update()
for f in body:
    c=f.calc_center_median()
    if .24<c.x<.33: m.sw([f],'red')
f=[m.bm.verts.new((.476,.040*math.cos(a),.138+.036*math.sin(a))) for a in [2*math.pi*i/14 for i in range(14)]]; m.sw([m.bm.faces.new(f)],'black')
for i in range(-2,3): m.box((.478,i*.014,.138),(.004,.005,.058),0,'brass')
def wd(fs): 
    for f in fs: wuv(f)
wd(m.lathe([(0,0),(.075,0),(.082,.012),(.070,.022),(.066,.006),(0,.004)],18,'pot',Matrix.Translation((-.10,0,.240))@Matrix.Diagonal((1.25,.95,1,1)))[0]); m.lathe([(0,0),(.066,0)][::-1],18,'black',Matrix.Translation((-.10,0,.2465))@Matrix.Diagonal((1.25,.95,1,1)))
wd(m.sphere((-.235,0,.232),.055,'pot',12,8,.95));
n0=set(m.bm.verts); extr(m,[(-.055,0),(.055,0),(.040,.052),(-.040,.052)],-.003,.003,'cream'); move(m,n0,Matrix.Translation((.005,0,.238))@Matrix.Rotation(math.radians(-25),4,'Y')@Matrix.Rotation(math.pi/2,4,'Z'))
m.cyl((-.115,0,.20),(-.115,0,.285),.036,12,'navy',r2=.026); m.sphere((-.115,0,.312),.034,'skin',12,8); m.lathe([(0,.040),(.020,.036),(.034,.020),(.038,.0)][::-1],12,'red',Matrix.Translation((-.117,0,.314))); m.box((-.079,0,.316),(.008,.046,.012),.002,'ink')
ring(m,.030,.005,12,5,'ink',Matrix.Translation((-.045,0,.262))@Matrix.Rotation(math.pi/2,4,'Z')@Matrix.Rotation(.4,4,'X'))
for s in (-1,1):
    y=s*.128; m.cyl((-.42,y,.118),(.10,y,.118),.014,8,'brass')
    for i in range(4): m.cyl((-.05+i*.043,s*.095,.155),(-.075+i*.043,y,.120),.009,6,'brass',caps=False)
    nn=[m.bm.verts.new((.165+.040*math.cos(t)*(-s),s*.1125,.166+.040*math.sin(t))) for t in [2*math.pi*i/18 for i in range(18)]]; f=m.bm.faces.new(nn); m.region(f,'num7',X*(-s),Z,.165*(-s)-.0415,.1245,.165*(-s)+.0415,.2075)
for x,r,w in ((.315,.108,.062),(-.325,.125,.078)):
    m.cyl((x,-.225,r),(x,.225,r),.012,8,'brass')
    for s in (-1,1):
        n0=set(m.bm.verts); m.lathe([(r*.60,.0),(r*.93,.0),(r,w*.16),(r,w*.84),(r*.93,w),(r*.60,w)],26,'black'); wd(m.lathe([(r*.60,w*.94),(r*.56,w*.80),(r*.20,w*.80),(r*.17,w*1.08),(0,w*1.10)],22,'pot')[0]); m.lathe([(0,.02*w),(r*.60,.02*w)],22,'brass')
        for i in range(6): a=2*math.pi*i/6; m.lathe([(0,w*.806),(r*.085,w*.804)][::-1],8,'ink',Matrix.Translation((r*.38*math.cos(a),r*.38*math.sin(a),0)))
        m.lathe([(0,w*1.105),(.011,w*1.103)][::-1],8,'red'); move(m,n0,Matrix.Translation((x,s*.150,r))@Matrix.Rotation(-s*math.pi/2,4,'X'))
done(m,'WoodRacer',42)
# flower pots
def pot(m,r,h): m.lathe([(0,0),(r*.70,0),(r*.92,h*.78),(r*1.04,h*.78),(r*1.06,h),(r*.94,h),(r*.90,h*.86),(0,h*.86)],16,['pot']*6+['soil'])
def blade(m,b0,d,Ln,W,bend,c1,c2,K=5,prof=(.55,.95,1.,.72,.0),fold=0):
    sd=d.cross(Z).normalized() if abs(d.normalized().z)<.98 else X; out=Vector((d.x,d.y,0)); rows=[]
    for i in range(K): t=i/(K-1); p=b0+d.normalized()*Ln*t+out*bend*t*t*Ln-Z*bend*.5*t*t*Ln; q=W*prof[i]; rows.append((p-sd*q,p-out.normalized()*q*fold+Vector((0,0,-q*.25)),p+sd*q))
    for off,fl in ((0,False),(.0015,True)):
        vr=[[m.bm.verts.new(p+Z*off) for p in r] for r in rows]
        for i in range(K-1):
            for j in (0,1): q=[vr[i][j],vr[i][j+1],vr[i+1][j+1],vr[i+1][j]]; q=q if fl else q[::-1]; m.sw([m.bm.faces.new(q)],c1 if j else c2)
m=M(); pot(m,.115,.17)
for i in range(13): a=i*2.4; t=i/12; r=.05*(1-t)+.01; blade(m,Vector((r*math.cos(a),r*math.sin(a),.145)),Vector((math.cos(a)*.22*(1.1-t),math.sin(a)*.22*(1.1-t),1)),.20+.16*t,.022,.10,'leafd','leaf2',fold=.55)
done(m,'PotSnake',60)
m=M(); pot(m,.115,.16)
for i in range(26):
    a=i*2.39996; t=(i+.5)/26; e=math.radians(18+66*t); d=Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e))); blade(m,Vector((.03*math.cos(a),.03*math.sin(a),.14)),d,.17+.05*random.random(),.030,.10,'leaf','leaf2' if i%2 else 'green',4,(.18,.85,1.,.0))
for i in range(7): a=i*2.4+.5; e=math.radians(35+48*i/7); p=Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)))*.21+Vector((0,0,.15)); m.cyl((0,0,.14),p,.004,4,'stem',caps=False); m.lathe([(0,-.020),(.013,-.014),(.018,-.002),(.016,.012),(.020,.024),(.011,.018),(0,.012)],6,'red' if i%2 else 'yellow',Matrix.Translation(p)@Matrix.Rotation((90-math.degrees(e))*.01,4,Vector((-math.sin(a),math.cos(a),0))))
done(m,'PotFlowers',60)
# signs, plates, neon; origin in the center of the back
for n,r in (('SignPit','signP'),('SignSpare','signS'),('SignClassic','signC')):
    m=M(); w,h=.76,.468; m.plate(rrect(w,h,.04),.02,r,(-w/2,-h/2,w/2,h/2),'steel')
    for x in (-w/2+.03,w/2-.03):
        for z in (-h/2+.03,h/2-.03): m.lathe([(.010,0),(.008,.005),(0,.008)],8,'steel',Matrix.Translation((x,-.02,z))@RX)
    done(m,n)
m=M(); w,h=.33,.165
for i,(x,z,a) in enumerate(((-.18,.095,2),(.18,.10,-3),(-.17,-.10,-2),(.185,-.095,4))): n0=set(m.bm.verts); m.plate(rrect(w,h,.018,3),.012,'plate%d'%i,(-w/2,-h/2,w/2,h/2),'steel'); move(m,n0,Matrix.Translation((x,0,z))@Matrix.Rotation(math.radians(a),4,'Y'))
done(m,'Plates')
for n in ('Car','Garage','Turbo','Open'): m=M(); w,h=1.32,.66; f=quad(m,[(-w/2,0,-h/2),(w/2,0,-h/2),(w/2,0,h/2),(-w/2,0,h/2)],'neon'+n); f.material_index=NE; done(m,'Neon'+n)
# wall steering wheels, back on y=0, face to -Y
YR=-.075
def rimwood(m,R,r,reg):
    fs=ring(m,R,r,48,9,'ink',Matrix.Translation((0,YR,0))); a=U[reg]
    for i in range(48):
        for j in range(9):
            for l,(p,q) in zip(fs[i*9+j].loops,((0,j),(0,j+1),(1,j+1),(1,j))): l[m.uv].uv=(a[0]+(a[2]-a[0])*(.05+.4*q/9+.5*((i//12)%2)),a[1]+(a[3]-a[1])*(.02+.96*(i%12+p)/12))
    m.mi(fs,GS); return fs
def hub(m,pr,col,n=28,mi=ME): f=m.lathe(pr[::-1],n,col,RX)[0]; m.mi(f,mi); return f
def column(m): m.cyl((0,0,0),(0,YR+.01,0),.034,16,'ink')
def disc(m,r,y,reg):
    f=m.bm.faces.new([m.bm.verts.new((r*math.cos(a),y,r*math.sin(a))) for a in [2*math.pi*i/24 for i in range(24)]]); m.region(f,reg,X,Z,-r*1.02,-r*1.02,r*1.02,r*1.02); return f
def spoke(m,o,ang,col,y0=YR-.004,y1=YR+.004,mi=ME):
    n0=set(m.bm.verts); f=extr(m,o,y0,y1,col); m.mi(f,mi); move(m,n0,Matrix.Rotation(math.radians(90-ang),4,'Y')); return f
def hole(m,ang,z,w,h):
    n0=set(m.bm.verts); p=rrect(w,h,min(w,h)*.499,4,0,z); v=[m.bm.verts.new((x,YR-.0048,zz)) for x,zz in p]; m.sw([m.bm.faces.new(v)],'ink'); move(m,n0,Matrix.Rotation(math.radians(90-ang),4,'Y'))
m=M(); column(m); R=.29; f=ring(m,R,.0165,48,9,'cream',Matrix.Translation((0,YR,0))); m.mi(f,GS); mt=[]
for a in (30,150,270):
    n0=set(m.bm.verts)
    for k in range(4): x=(k-1.5)*.013; mt+=m.cyl((x*.8,YR,.045),(x,YR,R-.010),.0033,5,'chrome',caps=False)
    mt+=list(m.box((0,YR,R-.020),(.058,.016,.018),.004,'chrome')); move(m,n0,Matrix.Rotation(math.radians(90-a),4,'Y'))
m.mi(mt,ME); hub(m,[(0,-.118*0+.112),(.030,.110),(.044,.102),(.052,.090),(.060,.086),(.062,.066),(.050,.060)],'chrome'); hub(m,[(0,.118),(.022,.116),(.032,.109)],'cream',20,GS); done(m,'SteerBanjo',40)
m=M(); column(m); R=.28; rimwood(m,R,.0175,'wood')
for a in (0,180,270):
    spoke(m,[(-.030,.050),(.030,.050),(.019,.14),(.022,.21),(.034,R-.002),(-.034,R-.002),(-.022,.21),(-.019,.14)],a,'steel')
    for z,h in ((.098,.040),(.153,.036),(.203,.030)): hole(m,a,z,.015,h)
mt=[]
for i in range(16): a=2*math.pi*(i+.5)/16; mt+=m.sphere((R*math.cos(a),YR-.0165,R*math.sin(a)),.0042,'brass',6,4)
m.mi(mt,ME); hub(m,[(.044,.092),(.050,.096),(.056,.092),(.060,.082),(.060,.066)],'chrome'); disc(m,.046,-.0925,'horn')
for i in range(6): a=2*math.pi*i/6+.3; m.mi(m.sphere((.0535*math.cos(a),-.094,.0535*math.sin(a)),.004,'steel',6,4),ME)
done(m,'SteerWood',40)
m=M(); column(m); R=.30; f=ring(m,R,.019,48,9,'teal',Matrix.Translation((0,YR,0))); f+=list(spoke(m,[(-.050,.040),(.050,.040),(.026,.17),(.030,R-.006),(-.030,R-.006),(-.026,.17)],0,'teal',YR-.011,YR+.009,GS))+list(spoke(m,[(-.050,.040),(.050,.040),(.026,.17),(.030,R-.006),(-.030,R-.006),(-.026,.17)],180,'teal',YR-.011,YR+.009,GS)); m.mi(f,GS)
mt=tubeT(m,[Vector((.185*math.cos(math.radians(a)),YR-.022,.185*math.sin(math.radians(a)))) for a in range(180,361,12)],.0062,7,'chrome',up=Vector((0,1,0)))
for s in (-1,1): mt+=m.cyl((s*.185,YR-.022,0),(s*.060,YR-.020,.0),.0062,7,'chrome')
for s in (-1,1):
    for k in range(3): mt+=list(m.box((s*.235,YR-.0125,(k-1)*.013),(.050,.004,.004),0,'chrome'))
m.mi(mt,ME); hub(m,[(.052,.110),(.066,.104),(.074,.094),(.078,.066)],'chrome'); hub(m,[(0,.124),(.030,.121),(.046,.114),(.054,.105)],'red',24,GS); hub(m,[(0,.130),(.010,.129),(.014,.124),(.014,.118)],'chrome',14); done(m,'SteerCruiser',40)
m=M(); column(m); R=.265; f=ring(m,R,.0215,48,9,'black',Matrix.Translation((0,YR,0)))
m.sw([q for i in range(11,13) for q in f[i*9:i*9+9]],'red')
for a in (0,180,270):
    spoke(m,[(-.036,.040),(.036,.040),(.024,R-.012),(-.024,R-.012)],a,'steel')
    for z,q in ((.095,.026),(.140,.022),(.180,.019),(.215,.016)): hole(m,a,z,q,q)
hub(m,[(.040,.090),(.066,.090),(.070,.086),(.070,.066)],'steel'); hub(m,[(0,.108),(.022,.106),(.034,.100),(.040,.088)],'black',20,GS); hub(m,[(0,.113),(.012,.112),(.016,.107),(.016,.100)],'yellow',14,GS)
for i in range(6): a=2*math.pi*i/6; mt=m.lathe([(0,.0965),(.0055,.0965),(.0065,.094),(.0065,.088)][::-1],6,'chrome',Matrix.Translation((.054*math.cos(a),0,.054*math.sin(a)))@RX)[0]; m.mi(mt,ME)
done(m,'SteerRace',40)
m=M(); column(m); R=.30; rimwood(m,R,.0155,'wooddark')
for a in (45,135,225,315): spoke(m,[(-.020,.030),(.020,.030),(.010,.12),(.010,.22),(.020,R-.006),(-.020,R-.006),(-.010,.22),(-.010,.12)],a,'gold')
hub(m,[(0,.120),(.012,.118),(.018,.110),(.018,.100),(.040,.096),(.050,.088),(.052,.066)],'gold')
mt=tubeT(m,[Vector((.105*math.cos(math.radians(a)),YR-.014,.105*math.sin(math.radians(a)))) for a in range(20,161,14)],.005,6,'gold',up=Vector((0,1,0))); mt+=m.cyl((0,YR-.026,0),(.055,YR-.020,.110),.0045,6,'gold'); m.mi(mt,ME); m.sphere((.058,YR-.020,.116),.011,'ink',8,6); done(m,'SteerBrass',40)
# round numbers
for k in ('71','24','15'):
    m=M(); m.plate([(.235*math.cos(a),.235*math.sin(a)) for a in [2*math.pi*i/36 for i in range(36)]],.018,'num'+k,(-.237,-.237,.237,.237),'steel')
    for x in (-.205,.205): m.lathe([(.008,0),(.006,.004),(0,.006)],8,'steel',Matrix.Translation((x,-.018,0))@RX)
    done(m,'Number'+k)
# wooden sign on chains, origin on the beam bottom, both sides painted
half=[(.62,-.175),(.62,.175),(.355,.175),(.335,.20),(.29,.255),(.20,.30),(.10,.32)]; OUTL=half+[(0,.325)]+[(-x,z) for x,z in half[::-1]]+[(-.355,-.175),(-.335,-.20),(-.29,-.255),(-.20,-.30),(-.10,-.32),(0,-.325),(.10,-.32),(.20,-.30),(.29,-.255),(.335,-.20),(.355,-.175)]
for nm,reg in (('SignLane','laneA'),('SignPiston','laneB')):
    m=M(); C=-.72; fs=extr(m,OUTL,-.024,.024,'ink'); m.bm.normal_update()
    if fs[0].normal.y>0: bmesh.ops.reverse_faces(m.bm,faces=fs); m.bm.normal_update()
    q=[f for f in fs if abs(f.normal.y)>.9]; m.wood([f for f in fs if f not in q],'wooddark')
    for f in q:
        s=1 if f.normal.y<0 else -1; g=bmesh.ops.inset_region(m.bm,faces=[f],thickness=.030,depth=0,use_even_offset=True)['faces']; m.wood(g,'wooddark')
        for v in f.verts: v.co.y+=s*.008
        m.region(f,reg,X*s,Z,-.60,-.314,.60,.314)
    move(m,0,Matrix.Translation((0,0,C))); mt=[]
    for s in (-1,1):
        zb=C+.175; mt+=ring(m,.014,.004,10,5,'iron',Matrix.Translation((s*.50,0,zb+.012))); n=int((-.02-zb-.02)/.036)
        for i in range(n+1): z=zb+.030+i*(-.030-zb-.030)/n; mt+=ring(m,.0155,.0042,8,4,'iron',Matrix.Translation((s*.50,0,z))@Matrix.Rotation(math.pi/2*(i%2),4,'Z')@Matrix.Diagonal((.62,1,1.45,1)))
        m.box((s*.50,0,-.006),(.05,.05,.014),.003,'iron')
    m.mi(mt,ME); done(m,nm,38)
# racing helmets, stand on z=0
def helmet(nm,c1,c2,num,full):
    m=M(); a,b,c=.125,.152,.140; N=24; EL=[78,64,50,36,23.1,11,0]; rows=[(math.cos(math.radians(e)),c*math.sin(math.radians(e)),0) for e in EL]+[(.998,-.035,.010),(.975,-.072,.026),(.935,-.106,.028),(.875,-.122,.016)]
    if not full: rows=rows[:7]+[(.998,-.035,0),(.985,-.070,0),(.955,-.100,0)]
    def pt(s,z,ch,az,o=0): f=max(0,math.cos(az)); return Vector((math.sin(az)*(a*s+o),-math.cos(az)*(b*s+o)-ch*f*f,z))
    az=lambda j:2*math.pi*j/N; V=[[m.bm.verts.new(pt(s,z,ch,az(j))) for j in range(N)] for s,z,ch in rows]; top=m.bm.verts.new((0,0,c)); of=[]
    face=lambda j:j<4 or j>=N-4
    for j in range(N): of.append((m.bm.faces.new((top,V[0][j],V[0][(j+1)%N])),False))
    for i in range(len(rows)-1):
        for j in range(N):
            if not full and face(j) and i>=4: continue
            of.append((m.bm.faces.new((V[i][j],V[i+1][j],V[i+1][(j+1)%N],V[i][(j+1)%N])),full and face(j) and 4<=i<=6))
    m.bm.normal_update(); o0=[f for f,_ in of]; m.sw([f for f,v in of if not v],c1); m.sw([f for f,v in of if v],'ink'); m.mi(o0,GS)
    n0=set(m.bm.faces); bmesh.ops.solidify(m.bm,geom=o0,thickness=.010); m.bm.normal_update(); inn=[f for f in m.bm.faces if f not in n0]; m.sw(inn,'ink'); m.mi(inn,0)
    def patch(P,col,mi=GS):
        v=[[m.bm.verts.new(p) for p in r] for r in P]; fs=[m.bm.faces.new((v[i][j],v[i+1][j],v[i+1][j+1],v[i][j+1])) for i in range(len(v)-1) for j in range(len(v[0])-1)]; m.bm.normal_update()
        for f in fs:
            if f.normal.dot(f.calc_center_median())<0: f.normal_flip()
        m.sw(fs,col); m.mi(fs,mi); return fs
    up=lambda e,x,o:Vector((x,-math.cos(math.radians(e))*(b+o)*math.sqrt(max(0,1-(x/a)**2)),math.sin(math.radians(e))*(c+o)*math.sqrt(max(0,1-(x/a)**2))))
    e0=27 if full else 26
    for x0,x1,q in ((-.016,.016,c2),(-.031,-.022,c2),(.022,.031,c2)): patch([[up(e,x0+(x1-x0)*k/2,.0022) for k in range(3)] for e in [e0+(180-e0)*i/18 for i in range(19)]],q)
    if full:
        patch([[pt(s,z,ch,az(j*.5)+0,.0045) for j in range(-7,8)] for s,z,ch in [(math.cos(math.radians(e)),c*math.sin(math.radians(e)),0) for e in (20.5,11,0)]+[(.998,-.029,.008)]],'navy')
        for s in (-1,1): m.mi(m.lathe([(0,.008),(.010,.007),(.013,.003),(.013,-.004)][::-1],12,'chrome',Matrix.Translation(pt(1,.010,0,s*math.radians(66)))@(Vector((s*math.sin(math.radians(62)),-math.cos(math.radians(62)),0)).to_track_quat('Z','Y').to_matrix().to_4x4()))[0],ME)
        for k in (-1,0,1): m.box((k*.022,-b*.955-.0225+abs(k)*.0015,-.082),(.013,.010,.006),0,'ink')
    else:
        patch([[pt(math.cos(math.radians(e)),c*math.sin(math.radians(e)),0,az(j),.004) for j in range(0,N+1)] for e in (31,24)],'ink',0)
        for s in (-1,1):
            q=Vector((s*.046,-.146,.066)); T=Matrix.Translation(q)@(Vector((s*.28,-1,.42)).to_track_quat('Z','Y').to_matrix().to_4x4())@Matrix.Diagonal((1.15,.85,1,1)); m.mi(m.lathe([(.026,.012),(.034,.012),(.037,.006),(.036,-.012)][::-1],16,'brass',T)[0],ME); m.mi(m.lathe([(0,.013),(.018,.0115),(.027,.009)][::-1],16,'navy',T)[0],GS)
        m.mi(m.box((0,-.158,.066),(.030,.010,.010),.002,'brass'),ME)
    for s in (-1,1):
        r=.040; c0=Vector((s*a,.030,.030)); on=lambda y,z:Vector((s*((a+.003)*math.sqrt(max(0,1-(y/b)**2-(max(z,0)/c)**2))+.0016),y,z)); RR=[[m.bm.verts.new(on(c0.y+r*q*math.cos(2*math.pi*t/20),c0.z+r*q*math.sin(2*math.pi*t/20))) for t in range(20)] for q in (1,.66,.33)]; ce=m.bm.verts.new(on(c0.y,c0.z)); g=[]
        for A_,B_ in zip(RR,RR[1:]): g+=[m.bm.faces.new((A_[t],A_[(t+1)%20],B_[(t+1)%20],B_[t])) for t in range(20)]
        g+=[m.bm.faces.new((RR[2][t],RR[2][(t+1)%20],ce)) for t in range(20)]; m.bm.normal_update()
        for f in g:
            if f.normal.x*s<0: f.normal_flip()
            m.region(f,num,Vector((0,s,0)),Z,s*c0.y-r*1.02,c0.z-r*1.02,s*c0.y+r*1.02,c0.z+r*1.02)
        m.mi(g,GS)
    move(m,0,Matrix.Translation((0,0,.122 if full else .118))); done(m,nm,42)
helmet('HelmetRed','red','cream','num71',True); helmet('HelmetWhite','white','blue','num15',True); helmet('HelmetOpen','green','cream','num24',False)
# carpenter tote
m=M(); w,d=.50,.24; P=[(-d/2,0),(d/2,0),(d/2,.135),(.036,.285),(.018,.297),(-.018,.297),(-.036,.285),(-d/2,.135)]
for s in (-1,1): n0=set(m.bm.verts); fs=extr(m,P,-.009,.009,'ink'); move(m,n0,Matrix.Translation((s*(w/2-.009),0,0))@Matrix.Rotation(math.pi/2,4,'Z')); m.bm.normal_update(); m.wood(fs,'woodpine')
for s in (-1,1): m.box((0,s*(d/2-.008),.064),(w-.036,.014,.120),.003,wood='woodpine')
m.box((0,0,.010),(w-.036,d-.028,.016),0,wood='woodpine'); f=m.cyl((-w/2-.012,0,.262),(w/2+.012,0,.262),.0145,12,'pot'); m.bm.normal_update()
wp=U['wood']
for q in f:
    for l in q.loops: c0=l.vert.co; l[m.uv].uv=(wp[0]+(wp[2]-wp[0])*(.1+c0.y*8+.2),wp[1]+(wp[3]-wp[1])*(.5+c0.x*1.7))
mt=[]
for s in (-1,1):
    for y,z in ((-.09,.03),(.09,.03),(-.09,.10),(.09,.10)): mt+=m.sphere((s*(w/2+.0005),y,z),.004,'steel',6,4)
def lay(m,n0,foot,a,side):
    a=Vector(a).normalized(); x=(Vector(side)-a*a.dot(Vector(side))).normalized(); y=a.cross(x); move(m,n0,Matrix(((x.x,y.x,a.x,foot[0]),(x.y,y.y,a.y,foot[1]),(x.z,y.z,a.z,foot[2]),(0,0,0,1))))
def over(m,n0,foot,xt,r):
    f=Vector(foot); e=Vector((xt,-(d/2-.015),.124)); t=e
    for _ in range(12): a=(t-f).normalized(); t=e+(Z-a*a.z).normalized()*r
    lay(m,n0,f,t-f,X)
n0=set(m.bm.verts); m.cyl((0,0,0),(0,0,.262),.0105,10,'brass'); mt+=m.cyl((-.045,0,.268),(.030,0,.268),.0145,12,'steel'); mt+=m.cyl((.030,0,.268),(.046,0,.268),.018,12,'steel'); mt+=list(m.box((-.058,0,.268),(.034,.020,.010),.002,'steel')); over(m,n0,(-.085,.082,.026),-.135,.0115)
for fx,fy,xt,cc in ((.035,-.012,.020,'red'),(.085,.012,.115,'yellow')):
    n0=set(m.bm.verts); m.lathe([(0,.105),(.010,.109),(.014,.135),(.011,.180),(.014,.195),(.008,.205),(0,.205)],10,cc); mt+=m.cyl((0,0,0),(0,0,.107),.0038,6,'steel'); over(m,n0,(fx,fy,.0195),xt,.0142)
n0=set(m.bm.verts); mt+=extr(m,[(-.011,0),(.011,0),(.009,.21),(.028,.232),(.028,.265),(.010,.250),(-.010,.250),(-.028,.265),(-.028,.232),(-.009,.21)],-.004,.004,'steel'); th=math.radians(31); lay(m,n0,(.066,.055,.0245),(math.sin(th),0,math.cos(th)),X); m.mi(mt,ME); done(m,'ToolTote',38)
# brass desk lamp
m=M(); mt=m.lathe([(0,0),(.078,0),(.082,.006),(.080,.014),(.050,.022),(.018,.030),(.014,.045),(0,.045)],24,'gold')[0]; A,B,Cc=Vector((0,0,.040)),Vector((.075,0,.235)),Vector((-.075,0,.365))
for y in (-.007,.007): mt+=m.cyl(A+Vector((0,y,0)),B+Vector((0,y,0)),.0042,6,'gold'); mt+=m.cyl(B+Vector((0,y,0)),Cc+Vector((0,y,0)),.0042,6,'gold')
for q in (A,B,Cc): mt+=m.cyl(q-Vector((0,.016,0)),q+Vector((0,.016,0)),.011,10,'gold')
T=Matrix.Translation(Cc)@Matrix.Rotation(math.radians(212),4,'Y'); mt+=m.lathe([(0,-.030),(.016,-.028),(.022,-.010),(.024,.012),(.040,.024),(.066,.060),(.076,.092),(.079,.092),(.079,.094),(.072,.092),(.060,.062),(.034,.030),(0,.026)],22,'gold',T)[0]; m.mi(mt,ME); f=m.sphere(T@Vector((0,0,.058)),.026,'cream',12,8); m.mi(f,GL); done(m,'DeskLamp',40)
# cans
def can(m,x,y,z,k,rot,r=.048,h=.125):
    a=U['can%d'%k]; n=18; v=[[m.bm.verts.new((x+r*math.cos(2*math.pi*i/n+rot),y+r*math.sin(2*math.pi*i/n+rot),z+q)) for i in range(n+1)] for q in (.006,h-.006)]
    for i in range(n):
        f=m.bm.faces.new((v[0][i],v[0][i+1],v[1][i+1],v[1][i]))
        for l,(u,w_) in zip(f.loops,((i,0),(i+1,0),(i+1,1),(i,1))): l[m.uv].uv=(a[0]+(a[2]-a[0])*u/n,a[1]+(a[3]-a[1])*w_)
        f.material_index=GS
    T=Matrix.Translation((x,y,z)); q=m.lathe([(0,.002),(r-.004,.002),(r,0),(r+.002,.003),(r,.007)],n,'steel',T)[0]+m.lathe([(r,h-.007),(r+.002,h-.003),(r,h),(r-.004,h-.001),(r-.006,h-.005),(0,h-.005)],n,'steel',T)[0]; m.mi(q,ME)
m=M()
for x,y,z,k,ro in ((-.115,0,0,0,.25),(0,.012,0,1,-.2),(.112,-.006,0,2,-.35),(-.055,.004,.126,2,-.15),(.052,.006,.126,0,.3)): can(m,x,y,z,k,ro)
done(m,'OilCans',40)
m=M(); f=m.lathe([(0,0),(.052,0),(.056,.006),(.052,.040),(.030,.080),(.014,.100),(.010,.112),(0,.112)],20,'red')[0]; m.mi(f,GS); mt=tubeT(m,spline([(0,0,.105),(.004,0,.15),(.030,0,.20),(.085,0,.245)],4),.0042,7,'gold'); mt+=m.lathe([(.0145,.094),(.018,.098),(.018,.108),(.010,.114)],14,'gold')[0]; mt+=tubeT(m,spline([(-.046,0,.045),(-.085,0,.070),(-.088,0,.115),(-.050,0,.135),(-.012,0,.110)],4),.0050,7,'gold'); m.mi(mt,ME); can(m,.13,.01,0,1,-.2); done(m,'Oiler',40)
# frame of the instruction board, face plane at y=0, centre at the origin
m=M(); w,h,f=1.56,1.104,.052
for sz in (-1,1): m.box((0,-.008,sz*(h+f)/2),(w+2*f,.036,f),.006,wood='wood')
for sx in (-1,1): m.box((sx*(w+f)/2,-.008,0),(f,.036,h),.006,wood='wood')
z=-h/2-f+.004; m.box((0,-.052,z),(w*.62,.070,.012),.003,wood='wood'); m.box((0,-.085,z+.010),(w*.62,.008,.014),.002,wood='wood')
for x,c,a in ((-.30,'white',8),(-.20,'yellow',-14),(.12,'teal',5)): T=Matrix.Translation((x,-.056,z+.0125))@Matrix.Rotation(math.radians(a),4,'Z'); m.cyl(T@Vector((-.036,0,0)),T@Vector((.036,0,0)),.0065,8,c)
m.box((.33,-.054,z+.014),(.11,.042,.014),.002,wood='woodpine'); m.box((.33,-.054,z+.026),(.108,.040,.012),.003,'ink'); done(m,'HowToFrame',40)
obs=[o for o in sc.objects if o.type=='MESH']; tot={}
for o in obs: o.data.calc_loop_triangles(); k=o.name.split('~')[0]; tot[k]=tot.get(k,0)+len(o.data.loop_triangles)
print('OBJ',' '.join('%s:%d'%t for t in tot.items())); print('TOTAL',sum(tot.values()))
for o in sc.objects: o.select_set(o.type=='MESH')
dst=os.path.join(H,'..','..','Assets','_Game','Art','Models','Decor') if '--export' in sys.argv else OUT
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,'Decor2.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,mesh_smooth_type='OFF',bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP',add_leaf_bones=False)
if '--norender' in sys.argv: sys.exit()
pos={'ToolBoxRed':(0,0,0),'ToolBoxBlue':(.6,0,0),'ToolChestRed':(1.3,0,0),'ToolChestTeal':(2.05,0,0),'WheelWire':(2.65,0,0),'WheelRally':(3.1,0,0),'WheelSteel':(3.55,0,0),'WoodRacer':(.4,-.85,0),'PotSnake':(1.3,-.8,0),'PotFlowers':(1.7,-.8,0),'CrateParts':(2.3,-.8,0),'CrateA':(2.95,-.8,0),'CrateB':(3.5,-.8,0),
 'PumpOld':(7,.2,0),'WheelStack':(8,.2,0),'WheelClock':(9.6,0,2.0),'ClockHour':(9.6,-.040,.92),'ClockMinute':(9.6,-.040,.92),'ClockSecond':(9.6,-.040,.92),'Banner0':(5.0,.8,2.5),'Banner1':(5.7,.8,2.5),'Banner2':(6.4,.8,2.5),'Banner3':(7.1,.8,2.5),'SignPit':(8,.95,1.6),'SignSpare':(8.85,.95,1.6),'SignClassic':(8.4,.95,2.15),'Plates':(10.4,.95,1.9),'NeonCar':(-.2,.93,1.6),'NeonGarage':(1.2,.93,1.6),'NeonTurbo':(2.6,.93,1.6),'NeonOpen':(3.9,.93,1.6),'BulbString':(4,.6,2.9)}
for o in obs: o.location=pos.get(o.name.split('~')[0],(0,0,-50))
for n,a in (('ClockHour',-300),('ClockMinute',-60),('ClockSecond',-200)): bpy.data.objects[n].rotation_euler=(0,-math.radians(a),0)
def box(loc,s,c):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.scale=s; mm=mat('x'); mm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*c,1); o.data.materials.append(mm)
box((5,0,-.05),(18,8,.1),(.45,.36,.28)); box((5,1.02,2),(18,.1,6),(.06,.13,.24))
sc.render.engine='CYCLES'; sc.cycles.samples=16; sc.cycles.use_denoising=True; sc.view_settings.view_transform='Standard'
try: pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.cycles.device='GPU'
except Exception as e: print(e)
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.8,.86,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
for x in (1.5,8.5): l=bpy.data.lights.new('k','AREA'); l.energy=200; l.size=3; o=bpy.data.objects.new('k',l); o.location=(x-1,-4.5,4.5); o.rotation_euler=(Vector((x,0,.6))-o.location).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
cd=bpy.data.cameras.new('c'); c=bpy.data.objects.new('c',cd); sc.collection.objects.link(c); sc.camera=c
def shot(n,loc,tg,lens,res):
    c.location=loc; c.rotation_euler=(Vector(tg)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); cd.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=os.path.join(OUT,n); sc.render.image_settings.file_format='JPEG'; bpy.ops.render.render(write_still=True)
shot('p3.jpg',(9.3,-1.35,1.05),(9.6,0,1.0),42,(900,800)); shot('p4.jpg',(9.35,.93,1.15),(9.6,0,.95),24,(900,800)); shot('p5.jpg',(.75,-2.1,.55),(.42,-.85,.14),50,(900,560)); shot('p6.jpg',(2.2,-2.4,1.0),(2.0,-.7,.2),40,(1300,600))
