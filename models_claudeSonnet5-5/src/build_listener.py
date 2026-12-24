"""blender --background --factory-startup --python build_listener.py [-- --no-render]"""
import bpy, sys, os, numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bl_common import *
from skeleton import BONES, ORDER
from mathutils import Matrix, Vector, Quaternion
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(ROOT,'Listener'); TEX=os.path.join(OUT,'Textures')
reset(); sc=bpy.context.scene; sc.render.fps=30
d=dict(np.load(os.path.join(HERE,'listener_data.npz'))); clips=dict(np.load(os.path.join(HERE,'listener_clips.npz')))
MATS=[material('Listener',TEX,dict(smooth=.4)),material('ListenerEye',TEX,dict(color=[.55,.53,.5],smooth=.92)),
      material('ListenerPupil',TEX,dict(color=[.03,.02,.02],smooth=.95)),material('ListenerTeeth',TEX,dict(color=[.6,.55,.42],smooth=.55))]
# ---- скелет ----
arm=bpy.data.armatures.new('Listener_Rig'); rig=bpy.data.objects.new('Listener_Rig',arm); sc.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig; rig.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
root=arm.edit_bones.new('Root'); root.head=(0,0,0); root.tail=(0,0,.15)
for n in ORDER:
    p,h,t,r=BONES[n]; b=arm.edit_bones.new(n); b.head=Vector(h.tolist()); b.tail=Vector(t.tolist()); b.parent=arm.edit_bones[p or 'Root']
bpy.ops.object.mode_set(mode='OBJECT')
# ---- меш: тело + глаза + зрачки + зубы ----
v=[d['v']]; f=[d['f']]; mi=[np.zeros(len(d['f']),int)]; off=len(d['v'])
fixed=np.zeros((0,),int)
for k,(a,b,bi) in enumerate((('eye_v','eye_f',None),('pupil_v','pupil_f',None),('tooth_v','tooth_f','tooth_bone')),1):
    v.append(d[a]); f.append(d[b]+off); mi.append(np.full(len(d[b]),k)); off+=len(d[a])
    fixed=np.r_[fixed, d[bi] if bi else np.full(len(d[a]),ORDER.index('Head'))]
V=np.vstack(v); F=np.vstack(f); MI=np.concatenate(mi)
me=bpy.data.meshes.new('Listener_LOD0'); me.from_pydata(V.tolist(),[],F.tolist())
for m in MATS: me.materials.append(m)
uv=me.uv_layers.new(name='UVMap'); nb=len(d['f'])
for i,poly in enumerate(me.polygons):
    poly.material_index=int(MI[i]); poly.use_smooth=True
    if i<nb:
        for k,li in enumerate(poly.loop_indices): uv.data[li].uv=d['uv'][i,k].tolist()
assert not me.validate(), 'битая геометрия'
body=bpy.data.objects.new('Listener_LOD0',me); sc.collection.objects.link(body)
groups={n:body.vertex_groups.new(name=n) for n in ORDER}
W=d['W']
for i in range(len(W)):
    for b in np.nonzero(W[i])[0]: groups[ORDER[b]].add([i],float(W[i,b]),'REPLACE')
for j,b in enumerate(fixed): groups[ORDER[int(b)]].add([len(W)+j],1.0,'REPLACE')
# LOD1
low=body.copy(); low.data=body.data.copy(); low.name='Listener_LOD1'; sc.collection.objects.link(low)
md=low.modifiers.new('Dec','DECIMATE'); md.ratio=.35
with bpy.context.temp_override(object=low,active_object=low): bpy.ops.object.modifier_apply(modifier='Dec')
for o in (body,low):
    o.parent=rig; md=o.modifiers.new('Armature','ARMATURE'); md.object=rig
# ---- анимации ----
rest={n:arm.bones[n].matrix_local.to_3x3() for n in ORDER}
rig.animation_data_create(); errors={}
NAMES=['Idle','Stalk','Walk','Run','Lunge','Crawl','StandOver']
for name in NAMES:
    D=clips[name+'_D']; O=clips[name+'_off']
    act=bpy.data.actions.new(name); act.use_fake_user=True; rig.animation_data.action=act; prev={}
    for fr in range(len(D)):
        for j,n in enumerate(ORDER):
            pb=rig.pose.bones[n]; pb.rotation_mode='QUATERNION'
            q=(rest[n].inverted()@Matrix(D[fr,j].tolist())@rest[n]).to_quaternion()
            if n in prev: q.make_compatible(prev[n])
            prev[n]=q; pb.rotation_quaternion=q; pb.keyframe_insert('rotation_quaternion',frame=fr+1,group=n)
            if n=='Hips':
                pb.location=rest[n].inverted()@Vector(O[fr].tolist()); pb.keyframe_insert('location',frame=fr+1,group=n)
    # сверка: поза Blender против расчётной
    err=0
    for fr in range(0,len(D),max(1,len(D)//6)):
        sc.frame_set(fr+1); bpy.context.view_layer.update()
        err=max(err,max((rig.pose.bones[n].head-Vector(clips[name+'_P'][fr,j].tolist())).length for j,n in enumerate(ORDER)))
    errors[name]=err
rig.animation_data.action=bpy.data.actions['Idle']; sc.frame_start,sc.frame_end=1,len(clips['Idle_D']); sc.frame_set(1)
blend=os.path.join(OUT,'YOHaku_Listener_Source.blend')
bpy.ops.wm.save_as_mainfile(filepath=blend); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile()
fbx=os.path.join(OUT,'YOHaku_Listener.fbx'); export_fbx(fbx,{'ARMATURE','MESH'},anim=True)
report=['расхождение поз Blender/расчёт, м: '+', '.join(f'{k}={e:.4f}' for k,e in errors.items())]
if '--no-render' not in sys.argv:
    low.hide_render=True; world((.008,.012,.02))
    point_light('key',(-1.5,-2,3),(.6,.75,1),120); point_light('rim',(1.8,1.2,2.4),(1,.2,.12),90); point_light('fill',(1.5,-2,1),(.7,.8,1),30)
    def pose(n,fr): rig.animation_data.action=bpy.data.actions[n]; sc.frame_set(fr)
    rig.animation_data.action=None
    for pb in rig.pose.bones: pb.matrix_basis.identity()
    shot('06_listener_front',(0,-5.5,1.3),(0,0,1.25),50); shot('07_listener_side',(5.5,0,1.3),(0,0,1.25),50)
    shot('08_listener_back',(0,5.5,1.3),(0,0,1.25),50); shot('09_listener_face',(-.22,-.9,2.24),(.01,-.1,2.27),60)
    pose('StandOver',len(clips['StandOver_D'])); shot('10_standover_player_view',(0,-.8,.24),(0,-.4,.58),18)
reset(); bpy.ops.import_scene.fbx(filepath=fbx)
r=[o for o in bpy.data.objects if o.type=='ARMATURE']
report.append(f'реимпорт FBX: ригов {len(r)}, костей {len(r[0].data.bones) if r else 0}, клипов {len(bpy.data.actions)}: {[a.name for a in bpy.data.actions]}')
open(os.path.join(OUT,'blender_report.txt'),'w').write('\n'.join(report)); print('\n'.join(report))
