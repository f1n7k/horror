import bpy, os, json
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.unit_settings.system='METRIC'
def material(name, folder, info):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree
    b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    col=info.get('color',[.5,.5,.5])
    b.inputs['Base Color'].default_value=(*[c**2.2 for c in col],1)
    b.inputs['Metallic'].default_value=info.get('metal',0); b.inputs['Roughness'].default_value=1-info.get('smooth',.4)
    def tex(suffix,data=False):
        p=os.path.join(folder,f'{name}_{suffix}.png')
        if not os.path.exists(p): return None
        n=nt.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(p)
        if data: n.image.colorspace_settings.name='Non-Color'
        return n
    t=tex('BaseColor')
    if t:
        nt.links.new(t.outputs['Color'],b.inputs['Base Color'])
        if 'alpha' in info:
            nt.links.new(t.outputs['Alpha'],b.inputs['Alpha'])
            if hasattr(m,'surface_render_method'): m.surface_render_method='BLENDED'
    t=tex('Normal',True)
    if t:
        nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(t.outputs['Color'],nm.inputs['Color']); nt.links.new(nm.outputs['Normal'],b.inputs['Normal'])
    t=tex('MetallicSmoothness',True)
    if t:
        s=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(t.outputs['Color'],s.inputs['Color']); nt.links.new(s.outputs['Red'],b.inputs['Metallic'])
        inv=nt.nodes.new('ShaderNodeInvert'); nt.links.new(t.outputs['Alpha'],inv.inputs['Color']); nt.links.new(inv.outputs['Color'],b.inputs['Roughness'])
    if 'emit' in info:
        if t is None and name=='Screen':
            e=tex('BaseColor'); nt.links.new(e.outputs['Color'],b.inputs['Emission Color'])
        else: b.inputs['Emission Color'].default_value=(*col,1)
        b.inputs['Emission Strength'].default_value=info['emit']
    return m
def point_light(name,pos,color,power):
    l=bpy.data.lights.new(name,'POINT'); l.color=color; l.energy=power; l.shadow_soft_size=.2
    o=bpy.data.objects.new(name,l); bpy.context.collection.objects.link(o); o.location=pos; return o
def shot(name,eye,target,lens=20,samples=48):
    from mathutils import Vector
    sc=bpy.context.scene; cam=bpy.data.cameras.new(name); cam.lens=lens
    o=bpy.data.objects.new('CAM_'+name,cam); sc.collection.objects.link(o); o.location=eye
    o.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler(); sc.camera=o
    sc.render.engine='CYCLES'; sc.cycles.samples=samples; sc.cycles.use_denoising=True
    sc.render.resolution_x,sc.render.resolution_y=1600,900
    os.makedirs(os.path.join(ROOT,'Screenshots'),exist_ok=True)
    sc.render.filepath=os.path.join(ROOT,'Screenshots',name+'.png'); bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(o)
def world(c=(.012,.022,.04)):
    w=bpy.data.worlds.new('W'); w.use_nodes=True; bg=w.node_tree.nodes['Background']
    bg.inputs['Color'].default_value=(*c,1); bpy.context.scene.world=w
def export_fbx(path,types,anim=False):
    bpy.ops.export_scene.fbx(filepath=path,object_types=types,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',axis_up='Y',bake_space_transform=not anim,use_mesh_modifiers=True,add_leaf_bones=False,
        bake_anim=anim,bake_anim_use_all_actions=anim,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,path_mode='RELATIVE')
