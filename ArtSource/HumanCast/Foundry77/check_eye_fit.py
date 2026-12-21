import bpy
from pathlib import Path
from mathutils import Vector
sc=bpy.context.scene
eyes=next(o for o in sc.objects if o.name.startswith('F77_05'));pr=eyes.data.materials[0].node_tree.nodes.get('Principled BSDF')
pr.inputs['Specular IOR Level'].default_value=.15;pr.inputs['Roughness'].default_value=.43
base=[v.co.copy() for v in eyes.data.vertices]
cam=next(o for o in sc.objects if o.name.startswith('F77_PORTRAIT'));sc.camera=cam
cam.data.lens=107;cam.rotation_euler=(Vector((0,-.076,1.711))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.cycles.samples=6;sc.render.threads_mode='FIXED';sc.render.threads=6;sc.render.resolution_x=550;sc.render.resolution_y=480
for y in (.006,.010,.014):
 for v,co in zip(eyes.data.vertices,base):v.co=co+Vector((0,y,.0013))
 eyes.data.update()
 sc.render.filepath=str(Path(bpy.data.filepath).parent/('Review_Eyes_%02d.png'%(y*1000)));bpy.ops.render.render(write_still=True)
