"""blender --background --factory-startup --python build_station.py [-- --no-render]"""
import bpy, sys, os, json
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import station_data as S, meshes, geom
from bl_common import *
from mathutils import Vector
reset()
OUT=os.path.join(ROOT,'Station'); TEX=os.path.join(OUT,'Textures')
INFO=json.load(open(os.path.join(TEX,'materials.json')))
MATS={n:material(n,TEX,i) for n,i in INFO.items()}
cols={}
def coll(n):
    if n not in cols:
        cols[n]=bpy.data.collections.new(n); bpy.context.scene.collection.children.link(cols[n])
    return cols[n]
def link(o,group,parent=None):
    coll(group).objects.link(o)
    if parent: o.parent=parent
    return o
def mesh_obj(name,V,F,UV,M,pivot,lightmap=True):
    me=bpy.data.meshes.new(name)
    me.from_pydata([tuple(v[k]-pivot[k] for k in range(3)) for v in V],[],F)
    names=sorted(set(M))
    for n in names: me.materials.append(MATS[n])
    uv=me.uv_layers.new(name='UVMap')
    for poly,u,m in zip(me.polygons,UV,M):
        poly.material_index=names.index(m); poly.use_smooth=False
        for li,c in zip(poly.loop_indices,u): uv.data[li].uv=c
    if lightmap:
        l2=me.uv_layers.new(name='Lightmap')
        for poly,u in zip(me.polygons,meshes.lightmap_uv(F)):
            for li,c in zip(poly.loop_indices,u): l2.data[li].uv=c
    assert not me.validate(), name+': исправлена битая геометрия'
    return bpy.data.objects.new(name,me)
roots={}
for name,info in S.OBJ.items():
    V,F,UV,M=meshes.object_mesh(name); group=info['group']
    if info['pivot']: pivot=geom.B(info['pivot'])
    else: pivot=tuple((min(v[k] for v in V)+max(v[k] for v in V))/2 for k in range(3))
    low=meshes.object_mesh(name,1) if info['lod'] else None
    bevel=group in('Props','Doors') and not name.startswith(('Documents','Frost','Cables'))
    if low and len(low[1]) and (len(low[0])<len(V)):
        e=link(bpy.data.objects.new(name,None),group); e.location=pivot
        a=link(mesh_obj(name+'_LOD0',V,F,UV,M,pivot,not bevel),group,e)
        link(mesh_obj(name+'_LOD1',*low,pivot,True),group,e); roots[name]=e
    else:
        a=link(mesh_obj(name,V,F,UV,M,pivot,not bevel),group); a.location=pivot; roots[name]=a
    if bevel:
        md=a.modifiers.new('Bevel','BEVEL'); md.width=.008; md.segments=1; md.limit_method='ANGLE'; md.use_clamp_overlap=True
bpy.context.view_layer.update()
count={}
for name,c,s,parent in S.COL:
    i=count.get(name,0); count[name]=i+1
    v,f=geom.box(c,s); ctr=geom.B(c)
    me=bpy.data.meshes.new(f'COL_{name}_{i}'); me.from_pydata([tuple(p[k]-ctr[k] for k in range(3)) for p in v],[],f)
    o=link(bpy.data.objects.new(me.name,me),'Colliders'); o.location=ctr; o.display_type='WIRE'; o.hide_render=True
    if parent:
        o.parent=roots[parent]; o.matrix_parent_inverse.identity(); o.location=Vector(ctr)-roots[parent].location
for name,pos in S.MARK:
    e=bpy.data.objects.new(name,None); e.location=geom.B(pos); e.empty_display_size=.25; link(e,'Markers')
e=bpy.data.objects.new('AxisCheck_EAST',None); e.location=geom.B((25,0,0)); link(e,'Markers')
bpy.context.view_layer.update()
blend=os.path.join(OUT,'YOHaku_Station_Source.blend')
bpy.ops.wm.save_as_mainfile(filepath=blend); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile()
fbx=os.path.join(OUT,'YOHaku_Station_Blockout.fbx'); export_fbx(fbx,{'MESH','EMPTY'})
n_obj=len(bpy.data.objects); report=[f'объектов в blend: {n_obj}']
if '--no-render' not in sys.argv:
    world()
    LC={'Cool':(.45,.72,1),'Red':(1,.1,.05),'Amber':(1,.55,.18)}
    for n,p in S.MARK:
        if n.startswith('LIGHT'): point_light('R_'+n,geom.B(p),LC[n.split('_')[1]],60)
    sun=bpy.data.lights.new('moon','SUN'); sun.energy=.8; sun.color=(.5,.65,1)
    so=bpy.data.objects.new('moon',sun); bpy.context.collection.objects.link(so); so.rotation_euler=(.7,.5,0)
    G=geom.B
    shot('01_facade',G((-19,6,-24)),G((0,1,8)),30)
    shot('03_lobby',G((7.8,1.7,11)),G((-3,1,5.5)),18)
    shot('04_generator',G((-8,2,16)),G((-17,.9,25)),20)
    shot('05_operator',G((-5,2.1,16)),G((3,.9,25)),20)
    for n in ('Roof',):
        for o in cols[n].objects: o.hide_render=True
    for o in bpy.data.objects:
        if o.name.startswith(('Ceiling','Lamp')): o.hide_render=True
    shot('02_top',G((0,52,13)),G((0,0,13.01)),32)
bpy.ops.wm.open_mainfile(filepath=blend); report.append(f'blend открыт повторно: {len(bpy.data.objects)==n_obj}')
reset(); bpy.ops.import_scene.fbx(filepath=fbx); bpy.context.view_layer.update()
report.append(f'объектов после реимпорта FBX: {len(bpy.data.objects)} (ожидалось {n_obj})')
report.append(f"отрицательных масштабов: {sum(min(o.scale)<0 for o in bpy.data.objects)}")
open(os.path.join(OUT,'blender_report.txt'),'w').write('\n'.join(report)); print('\n'.join(report))
