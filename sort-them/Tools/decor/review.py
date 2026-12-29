import bpy, sys, os, math
from mathutils import Vector
H=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(H,'out','review'); os.makedirs(OUT,exist_ok=True)
a=sys.argv[sys.argv.index('--')+1:]; fbx,atlas,names=a[0],a[1],(a[2].split(',') if len(a)>2 else None)
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; bpy.ops.import_scene.fbx(filepath=fbx); img=bpy.data.images.load(os.path.join(H,'out',atlas))
def mat(n,metal,rough,emit=0):
    m=bpy.data.materials.new(n); m.use_nodes=True; t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=img; g=m.node_tree.nodes['Principled BSDF']; g.inputs['Metallic'].default_value=metal; g.inputs['Roughness'].default_value=rough; m.node_tree.links.new(t.outputs[0],g.inputs['Emission Color' if emit else 'Base Color']); g.inputs['Emission Strength'].default_value=emit; m.use_backface_culling=True; return m
MS={'':mat('b',0,.7),'Gloss':mat('g',0,.22),'Metal':mat('m',1,.2),'Neon':mat('n',0,1,1.5),'Glow':mat('w',0,1,2)}
G={}
for o in list(sc.objects):
    if o.type!='MESH': continue
    k,_,s=o.name.partition('~'); G.setdefault(k,[]).append(o)
    if atlas!='DecorAtlas.png': o.data.materials.clear(); o.data.materials.append(MS[s])
    else:
        for i,q in enumerate(o.data.materials): o.data.materials[i]=MS['Metal' if 'Metal' in q.name else 'Glow' if 'Glow' in q.name else 'Gloss' if 'Glass' in q.name else '']
    o.hide_render=True
sc.render.engine='CYCLES'; sc.cycles.samples=10; sc.cycles.use_denoising=True; sc.view_settings.view_transform='Standard'
pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='METAL'; pr.get_devices(); [setattr(d,'use',True) for d in pr.devices]; sc.cycles.device='GPU'
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.55,.60,.68,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
l=bpy.data.lights.new('s','SUN'); l.energy=2.4; l.angle=.3; lo=bpy.data.objects.new('s',l); sc.collection.objects.link(lo); lo.rotation_euler=(math.radians(48),0,math.radians(-28))
cd=bpy.data.cameras.new('c'); c=bpy.data.objects.new('c',cd); sc.collection.objects.link(c); sc.camera=c; cd.lens=60; sc.render.resolution_x=sc.render.resolution_y=480; sc.render.image_settings.file_format='JPEG'
for k,os_ in G.items():
    if names and k not in names: continue
    for o in os_: o.hide_render=False
    P=[o.matrix_world@Vector(b) for o in os_ for b in o.bound_box]; mn=Vector([min(p[i] for p in P) for i in range(3)]); mx=Vector([max(p[i] for p in P) for i in range(3)]); ce=(mn+mx)/2; r=max((mx-mn).length/2,.02)
    if k=='BulbString': ce,r=mn+Vector((1.2,0,.25)),.6; ce.y=0
    for i,(az,el) in enumerate(((-35,18),(40,28),(150,20))):
        A,E_=math.radians(az),math.radians(el); d=Vector((math.sin(A)*math.cos(E_),-math.cos(A)*math.cos(E_),math.sin(E_))); c.location=ce+d*r*3.55; c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); cd.clip_start=.01; sc.render.filepath=os.path.join(OUT,'%s_%d.jpg'%(k,i)); bpy.ops.render.render(write_still=True)
    for o in os_: o.hide_render=True
print('REVIEW',len(G))
