from pathlib import Path
import bpy
p=Path(__file__).parent
sc=bpy.context.scene
for im in bpy.data.images:
 if im.source=='FILE' and im.filepath and not Path(bpy.path.abspath(im.filepath)).is_file(): raise RuntimeError('MISSING '+repr(im.filepath))
for key,cam,x,y in [('RL07_Full','CAM01_Full',670,860),('RL07_Portrait','CAM02_Portrait',760,820),('RL07_Hand','CAM03_Cuff',740,800)]:
 sc.camera=bpy.data.objects[cam];sc.render.resolution_x=x;sc.render.resolution_y=y;sc.cycles.samples=14;sc.render.filepath=str(p/(key+'.png'));bpy.ops.render.render(write_still=True)
print('Rendered Runner body & face')
