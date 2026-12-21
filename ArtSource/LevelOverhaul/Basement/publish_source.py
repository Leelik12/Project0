"""Convert the isolated MCP library scene into an immediately openable studio .blend without unrelated workspace data. Run only in fresh background Blender."""
import bpy
from pathlib import Path
assert bpy.app.background, 'Open the isolated model library in a fresh background Blender'
src=Path(__file__).resolve().parent
dst=src/'Basement_Workshop.blend'
assert Path(bpy.data.filepath).resolve()==dst.resolve()
s=next(sc for sc in bpy.data.scenes if sc.name.startswith('Basement_Workshop_Editorial'))
bpy.context.window.scene=s
# The inspection blade gets its own floor-space in the line-up instead of intersecting the bench power supply.
s.objects['B03_BladeDrawer'].location=(-.24,-1.58,0)
for sc in list(bpy.data.scenes):
    if sc!=s and len(sc.objects)==0:bpy.data.scenes.remove(sc)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.region_3d.view_camera_zoom=3
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(dst),compress=True)
print('SUB-09 authoring studio active:',bpy.context.scene.name)