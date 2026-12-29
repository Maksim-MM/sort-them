import bpy, bmesh, json, math, os, random, sys
from mathutils import Vector, Matrix
H=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(H,'out'); AT=os.environ.get('DECOR_ATLAS','DecorAtlas'); U=json.load(open(os.path.join(OUT,'atlas.json' if AT=='DecorAtlas' else AT+'.json')))
random.seed(5); bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
def mat(n,**k):
    m=bpy.data.materials.new(n); m.use_nodes=True; return m
ATLAS=mat('Decor'); img=bpy.data.images.load(os.path.join(OUT,AT+'.png')); nt=ATLAS.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=img; b=nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.7; nt.links.new(t.outputs[0],b.inputs['Base Color'])
GLOW=mat('Glow'); g=GLOW.node_tree.nodes['Principled BSDF']; g.inputs['Emission Color'].default_value=(1,.85,.55,1); g.inputs['Emission Strength'].default_value=3
GLASS=mat('Glass'); g=GLASS.node_tree.nodes['Principled BSDF']; g.inputs['Alpha'].default_value=.18; g.inputs['Roughness'].default_value=.05
METAL=mat('Metal'); mt=METAL.node_tree; t2=mt.nodes.new('ShaderNodeTexImage'); t2.image=img; g=mt.nodes['Principled BSDF']; g.inputs['Metallic'].default_value=1; g.inputs['Roughness'].default_value=.2; mt.links.new(t2.outputs[0],g.inputs['Base Color'])
class M:
    def __init__(s): s.bm=bmesh.new(); s.uv=s.bm.loops.layers.uv.new('UV')
    def sw(s,faces,c,smooth=False):
        a=U['c_'+c]; p=((a[0]+a[2])/2,(a[1]+a[3])/2)
        for f in faces:
            f.smooth=smooth
            for l in f.loops: l[s.uv].uv=p
    def region(s,f,r,ax,ay,x0,y0,x1,y1):
        a=U[r]
        for l in f.loops:
            u=(l.vert.co.dot(ax)-x0)/(x1-x0); v=(l.vert.co.dot(ay)-y0)/(y1-y0); l[s.uv].uv=(a[0]+(a[2]-a[0])*min(1,max(0,u)),a[1]+(a[3]-a[1])*min(1,max(0,v)))
    def wood(s,faces,r='wood',scale=1.3):
        a=U[r]
        for f in faces:
            n=f.normal; k=max(range(3),key=lambda i:abs(n[i])); ax=[i for i in range(3) if i!=k]; sz=[max(l.vert.co[i] for l in f.loops)-min(l.vert.co[i] for l in f.loops) for i in ax]
            if sz[0]>sz[1]: ax=ax[::-1]
            mn=[min(l.vert.co[i] for l in f.loops) for i in ax]; ext=[max(l.vert.co[i] for l in f.loops)-mn[j] for j,i in enumerate(ax)]; e=max(ext[0]*scale,ext[1]*scale,1e-4); k2=min(1,.96/e); ou=random.uniform(0,1-min(.99,ext[0]*scale*k2)); ov=random.uniform(0,1-min(.99,ext[1]*scale*k2))
            for l in f.loops:
                u=ou+(l.vert.co[ax[0]]-mn[0])*scale*k2; v=ov+(l.vert.co[ax[1]]-mn[1])*scale*k2; l[s.uv].uv=(a[0]+(a[2]-a[0])*min(1,u),a[1]+(a[3]-a[1])*min(1,v))
    def box(s,c,d,bev=.006,col=None,rot=None,wood=None):
        r=bmesh.ops.create_cube(s.bm,size=1); vs=r['verts']; bmesh.ops.scale(s.bm,vec=d,verts=vs)
        fs=set(f for v in vs for f in v.link_faces)
        if bev>0:
            es=list(set(e for f in fs for e in f.edges)); q=bmesh.ops.bevel(s.bm,geom=es,offset=min(bev,min(d)*.35),segments=1,affect='EDGES',profile=.5); fs=set(q['faces']); vs=set(v for f in fs for v in f.verts); fs=set(f for v in vs for f in v.link_faces); vs=set(v for f in fs for v in f.verts)
        vs=list(vs); s.bm.normal_update(); fs=list(fs)
        if col: s.sw(fs,col)
        else: s.wood(fs,wood or 'wood')
        if rot: bmesh.ops.rotate(s.bm,cent=(0,0,0),matrix=rot,verts=vs)
        bmesh.ops.translate(s.bm,vec=c,verts=vs); return fs
    def lathe(s,prof,n,cols,mtx=None,smooth=True,close=False):
        rings=[]
        for (r,z) in prof:
            rings.append([s.bm.verts.new((0,0,z))] if r<1e-5 else [s.bm.verts.new((r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n),z)) for i in range(n)])
        allf=[]; m=len(rings); rng=range(m if close else m-1)
        for k in rng:
            a,b=rings[k],rings[(k+1)%m]; fs=[]
            for i in range(n):
                j=(i+1)%n
                if len(a)==1 and len(b)==1: continue
                if len(a)==1: fs.append(s.bm.faces.new((a[0],b[j],b[i])))
                elif len(b)==1: fs.append(s.bm.faces.new((a[i],a[j],b[0])))
                else: fs.append(s.bm.faces.new((a[i],a[j],b[j],b[i])))
            c=cols if isinstance(cols,str) else cols[k]; s.sw(fs,c,smooth); allf+=fs
        vs=[v for r in rings for v in r]
        if mtx: bmesh.ops.transform(s.bm,matrix=mtx,verts=vs)
        return allf,vs
    def cyl(s,a,b,r,n,col,r2=None,caps=True):
        a,b=Vector(a),Vector(b); d=b-a; L=d.length; q=d.to_track_quat('Z','Y').to_matrix().to_4x4(); r2=r if r2 is None else r2; pr=[(r,0),(r2,L)]
        if caps: pr=[(0,0)]+pr+[(0,L)]
        f,v=s.lathe(pr,n,col,Matrix.Translation(a)@q); 
        return f
    def sphere(s,c,r,col,u=16,v=10,sz=1):
        pr=[(r*math.sin(math.pi*i/v),-r*sz*math.cos(math.pi*i/v)) for i in range(v+1)]; pr[0]=(0,-r*sz); pr[-1]=(0,r*sz); return s.lathe(pr,u,col,Matrix.Translation(c))[0]
    def plate(s,pts,th,region,rect,side,y0=0,back=False):
        """outline in XZ, front looks to -Y"""
        fr=[s.bm.verts.new((x,y0-th,z)) for x,z in pts]; bk=[s.bm.verts.new((x,y0,z)) for x,z in pts]; n=len(pts); F=s.bm.faces.new(fr); s.region(F,region,Vector((1,0,0)),Vector((0,0,1)),*rect); fs=[]
        for i in range(n): j=(i+1)%n; fs.append(s.bm.faces.new((fr[j],fr[i],bk[i],bk[j])))
        if back: fs.append(s.bm.faces.new(bk[::-1]))
        s.sw(fs,side); return F
    def mi(s,faces,i):
        for f in faces: f.material_index=i
    def done(s,name,sharp=40,mats=(ATLAS,GLOW,GLASS,METAL)):
        s.bm.normal_update()
        me=bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free(); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob)
        used=sorted(set(p.material_index for p in me.polygons)); 
        for i in used: me.materials.append(mats[i])
        for p in me.polygons: p.material_index=used.index(p.material_index); p.use_smooth=True
        for o in bpy.context.selected_objects: o.select_set(False)
        ob.select_set(True); bpy.context.view_layer.objects.active=ob; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(sharp),keep_sharp_edges=True)
        return ob
def rrect(w,h,r,n=4,cx=0,cz=0):
    p=[]
    for (x,z,a) in ((w/2-r,-h/2+r,-90),(w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180)):
        for i in range(n+1): t=math.radians(a+90*i/n); p.append((cx+x+r*math.cos(t),cz+z+r*math.sin(t)))
    return p
def spline(pts,n):
    P=[Vector(p) for p in pts]; P=[2*P[0]-P[1]]+P+[2*P[-1]-P[-2]]; out=[]
    for i in range(1,len(P)-2):
        a,b,c,d=P[i-1:i+3]
        for k in range(n):
            t=k/n; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out+[P[-2]]
def tube(m,path,rad,n,col,flat=1.0):
    rings=[]; K=len(path)
    for i,p in enumerate(path):
        d=(path[min(i+1,K-1)]-path[max(i-1,0)]).normalized(); nrm=Vector((0,1,0)); sd=d.cross(nrm).normalized(); q=rad(i/(K-1)); rings.append([m.bm.verts.new(p+sd*q*math.cos(2*math.pi*j/n)+nrm*q*flat*math.sin(2*math.pi*j/n)) for j in range(n)])
    fs=[]
    for a,b in zip(rings,rings[1:]):
        for j in range(n): k=(j+1)%n; fs.append(m.bm.faces.new((a[j],b[j],b[k],a[k])))
    fs.append(m.bm.faces.new(rings[0])); fs.append(m.bm.faces.new(rings[-1][::-1])); m.sw(fs,col); return fs
def tire(m,R,W,T,seg,grooves):
    half=[(.60,.13),(.615,.05),(.68,.012),(.80,.0),(.90,.022),(.955,.065),(.985,.115)]; g=[(.997,.245),(.955,.25),(.955,.285),(.999,.29)] if grooves else [(.998,.27)]
    pr=half+g+[(1.0,.5)]; pr=pr+[(a,1-b) for a,b in pr[::-1][1:]]; n=len(pr); tw,wl=U['tread'],U['tirewall']; e=.115
    rings=[[m.bm.verts.new(T@Vector((q*R*math.cos(2*math.pi*i/seg),q*R*math.sin(2*math.pi*i/seg),w*W))) for q,w in pr] for i in range(seg)]
    for i in range(seg):
        A,B=rings[i],rings[(i+1)%seg]
        for k in range(n-1):
            f=m.bm.faces.new((A[k],B[k],B[k+1],A[k+1])); L=[(i,k),(i+1,k),(i+1,k+1),(i,k+1)]
            for l,(ii,kk) in zip(f.loops,L):
                q,w=pr[kk]
                if 6<=k<n-7: l[m.uv].uv=(tw[0]+(tw[2]-tw[0])*(ii-i),tw[1]+(tw[3]-tw[1])*(w-e)/(1-2*e))
                else: a=2*math.pi*ii/seg; sg=-1 if k<n//2 else 1; l[m.uv].uv=((wl[0]+wl[2])/2+(wl[2]-wl[0])*.496*min(q,.99)*math.cos(a)*sg,(wl[1]+wl[3])/2+(wl[3]-wl[1])*.496*min(q,.99)*math.sin(a))
        f=m.bm.faces.new((A[-1],B[-1],B[0],A[0])); m.sw([f],'black')
