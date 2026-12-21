"""Render only; open StreetDress_08.blend in Blender background and run this file."""
from pathlib import Path
import bpy
from mathutils import Vector
D=Path(__file__).resolve().parent
scene=next(s for s in bpy.data.scenes if s.name.startswith('ARC09_OutdoorDressProof'))
cam=scene.camera
# Match author placement; use the last group anchor names without any bpy import/geometry edits.
views=[
 ('StreetDress_Curb',{'TarpFreight':(-1.75,0,0),'CourierRack':(-.27,0,0),'WallAirReturn':(1.00,0,.055),'TaskLamp':(1.92,0,.206)},(1.33,-7.0,3.98),(0,0,.44),5.28),
 ('StreetDress_Utilities',{'RainDownpipe':(-1.47,0,0),'DripRail':(.63,0,1.76),'PublicIntercom':(-.63,0,.70),'ConduitInspection':(.64,0,.45)},(.71,-7.0,2.60),(-.18,0,1.30),4.32)]
for name,a,eye,target,size in views:
 for o in scene.objects:
  if not o.name.startswith('ST08_'):continue
  key=o.name.split('.')[0][5:]
  o.hide_render=key not in a
  if key in a:o.location=a[key]
 scene.render.resolution_y=970 if name.endswith('_Utilities') else 720
 cam.location=eye;cam.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=size
 scene.render.filepath=str(D/'Review'/(name+'.png'))
 bpy.ops.render.render(write_still=True,scene=scene.name)
if bpy.context.window is not None:
 bpy.context.window.scene=scene
 for o in scene.objects:
  if o.name.startswith('ST08_'):o.hide_render=False
 for key,pos in views[0][1].items():
  ob=next(o for o in scene.objects if o.name.split('.')[0]=='ST08_'+key)
  ob.location=Vector(pos)+Vector((0,-2.2,0))
 cam.location=(3.8,-9.6,4.0); cam.rotation_euler=(Vector((0,-1.0,1.1))-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.ortho_scale=6.9
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(D/'StreetDress_08.blend'),compress=True)
print('Two street dress review shots rendered.')