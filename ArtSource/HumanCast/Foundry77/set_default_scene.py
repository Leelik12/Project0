# Set a human-readable active scene and a framed UI on double-click; does not alter cast meshes.
import bpy,sys
from pathlib import Path
from mathutils import Vector
p=Path(bpy.data.filepath)
sc=next(x for x in bpy.data.scenes if x.name.startswith('Foundry77'))
bpy.context.window.scene=sc
sc.name="Foundry77 | Cast"
coll=next(c for c in sc.collection.children if c.name.startswith("CAST_EXPORT"))
coll.name="CAST_EXPORT"
print("READY_COLLECTION",coll.name,len(coll.objects),sum(len(o.data.polygons) for o in coll.objects if o.type=="MESH"))
for s in list(bpy.data.scenes):
 if s!=sc and not s.objects: bpy.data.scenes.remove(s)
for scr in bpy.data.screens:
 for area in scr.areas:
  if area.type=='VIEW_3D':
   space=area.spaces.active;space.overlay.show_overlays=False
   space.region_3d.view_distance=3.0;space.region_3d.view_location=(0,0,.98)
   space.region_3d.view_rotation=(Vector((.4,-3.3,1.43))-Vector((0,0,.98))).to_track_quat('Z','Y')
   space.shading.color_type='TEXTURE'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(p),compress=True)
print('OPEN_AT',bpy.context.scene.name,len(sc.objects))


