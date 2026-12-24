import bpy
from mathutils import Vector
from pathlib import Path
out=Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.world=bpy.data.worlds.new('Hangar');s.world.color=(.095,.165,.25)
s.render.engine='CYCLES';s.cycles.samples=8;s.cycles.use_denoising=True
s.render.resolution_x=1440;s.render.resolution_y=1000;s.render.resolution_percentage=100
s.view_settings.look='AgX - Medium High Contrast'
bpy.ops.object.camera_add(location=(33,-45,33))
cam=s.camera=bpy.context.object;cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=43
rotation=cam.rotation_euler.to_matrix()
for n in range(2,6):
    name='Jet0'+str(n)
    with bpy.data.libraries.load(str(out/name/(name+'.blend'))) as (src,dst):
        dst.objects=[x for x in src.objects if not x.startswith(('Camera','Area'))]
    cx=-10.5 if n%2==0 else 10.5
    cy=7.3 if n<4 else -6.8
    for o in dst.objects:
        s.collection.objects.link(o)
        o.location+=rotation@Vector((cx,cy,0))
    bpy.ops.object.text_add(location=rotation@Vector((cx-8.8,cy+4.5,1.5)),rotation=cam.rotation_euler)
    t=bpy.context.object;t.data.body='JET  /  0'+str(n);t.data.size=.78;t.data.space_character=1.24
    m=bpy.data.materials.new(name);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Emission Color'].default_value=(.65,.86,.96,1);bs.inputs['Emission Strength'].default_value=1;t.data.materials.append(m)
for pos,e in [((-8,-8,27),9200),((6,10,19),5600),((19,-12,8),3800)]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler();o.data.energy=e;o.data.size=17
s.render.filepath=str(out/'Fleet.png');bpy.ops.render.render(write_still=True)
