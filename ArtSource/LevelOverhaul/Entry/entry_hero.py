from pathlib import Path
import bpy
from mathutils import Vector
s=bpy.data.scenes['EN07 Product Review'];bpy.context.window.scene=s
cf=bpy.data.materials['EN07_SampleRoomFloor'];cf.use_nodes=True;bs=cf.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.022,.031,.038,1);bs.inputs['Roughness'].default_value=.36;bs.inputs['Metallic'].default_value=.36
s.world.node_tree.nodes.get('Background').inputs[1].default_value=.15
for o in s.objects:
 if o.name=='Shop ceiling key':o.data.energy=360;o.data.color=(.73,.86,1)
 if o.name=='Loading bay daylight':o.data.energy=685;o.data.color=(.62,.86,1)
 if o.name=='Panel edge':o.data.energy=210;o.data.color=(1,.63,.36)
 if o.name.startswith('EN07_InspectionDesk_') or o.name.startswith('EN07_SampleCase_') or o.name.startswith('EN07_InspectionTray_'):o.location+=Vector((2.30,-.10,0))
 if o.name.startswith('EN07_CredentialReader_'):o.location+=Vector((-2.94,-2.62,0))
s.camera.location=(-4.8,-7.65,4.35);s.camera.rotation_euler=(Vector((.25,.04,1.02))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.camera.data.lens=41
s.render.resolution_x=1440;s.render.resolution_y=900;s.cycles.samples=22
s.render.filepath=str(Path(__file__).parent/'Review'/'EntryNightShift.png')
bpy.ops.render.render(write_still=True,scene=s.name)
