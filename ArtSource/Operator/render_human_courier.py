from pathlib import Path
import bpy, math, sys
from mathutils import Vector
p=Path(__file__).resolve().parent
sc=next(x for x in bpy.data.scenes if x.name.startswith('Courier Source | Studio'));bpy.context.window.scene=sc
# Turn the dependency-only bundle received from the non-destructive MCP session into a normal editable .blend.
for scene in list(bpy.data.scenes):
 if scene!=sc and not len(scene.objects):bpy.data.scenes.remove(scene)
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(p/'HumanTransitCourier.blend'),compress=True)
out=p.parents[1]/'Logs/HumanCast';out.mkdir(parents=True,exist_ok=True)
for nm,slug in [('03 Portrait','Portrait'),('01 Full','Full'),('02 Detail','Jacket')]:
 sc.camera=next(x for x in sc.objects if x.type=='CAMERA' and x.name.startswith(nm));sc.render.filepath=str(out/('Courier_'+slug+'.png'));bpy.ops.render.render(write_still=True,scene=sc.name)
print('COURIER_REVIEW',out)
bpy.ops.wm.read_factory_settings(use_empty=True)
fbx=p.parents[1]/'Assets/_Project/Resources/ChromePlayer/Operator.fbx'
bpy.ops.import_scene.fbx(filepath=str(fbx))
meshes=[x for x in bpy.context.scene.objects if x.type=='MESH']
floor=[x.matrix_world@Vector(v) for x in meshes for v in x.bound_box];extents=[max(v[i] for v in floor)-min(v[i] for v in floor) for i in range(3)]
assert len(meshes)==15 and all(x.name.startswith('P_') for x in meshes)
assert .5<extents[0]<.77 and 1.7<extents[2]<1.9,extents
print('VERIFIED_FBX',len(meshes),[x.name for x in meshes],extents)

