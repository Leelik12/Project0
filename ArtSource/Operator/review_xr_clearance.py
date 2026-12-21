from pathlib import Path
import math,bpy
from mathutils import Vector
p=Path(__file__).resolve().parent;out=p.parents[1]/'Logs/HumanCast'
scene=next(s for s in bpy.data.scenes if s.name.startswith('Courier Source | Studio'));bpy.context.window.scene=scene
for obj in scene.objects:
 if obj.name in ('P_Head','P_GloveL','P_GloveR'):obj.hide_render=True;obj.hide_set(True)
cam=scene.camera
cam.data.type='PERSP';cam.data.sensor_fit='VERTICAL';cam.data.angle=math.radians(67);cam.data.clip_start=.04
cam.rotation_euler=Vector((0,-math.cos(math.radians(67)),-math.sin(math.radians(67)))).to_track_quat('-Z','Y').to_euler()
scene.render.resolution_x=500;scene.render.resolution_y=360;scene.cycles.samples=3
for b in [.075,.17,.205]:
 cam.location=(0,-b,1.665);bpy.context.view_layer.update()
 for u,v in [(.443,.858),(.558,.858),(.5,.79),(.47,.67),(.50,.83),(.50,.59)]:
  direction=cam.matrix_world.to_quaternion()@Vector(((2*u-1)*(500/360)*math.tan(math.radians(33.5)),(1-2*v)*math.tan(math.radians(33.5)),-1)).normalized()
  dg=bpy.context.evaluated_depsgraph_get(); hit,pt,n,fi,obj,mt=scene.ray_cast(dg,cam.location+direction*.04,direction)
  print('RAY',b,u,v,obj.name if hit else 'miss',tuple(round(x,3) for x in pt), round(n.dot(direction),3))
 scene.render.filepath=str(out/('XR_Torso_'+str(int(b*1000))+'.jpg'));scene.render.image_settings.file_format='JPEG';bpy.ops.render.render(write_still=True,scene=scene.name)

