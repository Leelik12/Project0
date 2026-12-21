import bpy
from pathlib import Path
D=Path(r'G:\GitRepos\Project0\ArtSource\HumanCast\Hunter')
s=next(x for x in bpy.data.scenes if x.get('actor')=='MOTH')
# Native scene, not an asset library that opens on an empty scene.
bpy.context.window.scene=s
for other in list(bpy.data.scenes):
    if other!=s:bpy.data.scenes.remove(other)
for ws in bpy.data.workspaces:
    for scr in ws.screens:
        for ar in scr.areas:
            if ar.type=='VIEW_3D':ar.spaces.active.region_3d.view_distance=2.7;ar.spaces.active.region_3d.view_location=(0,0,.92);ar.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(D/'MOTH_Human.blend'),compress=True)
for name,file,w,h,ss in [('MOTH / likeness','MOTH_Face',800,800,17),('MOTH / three-quarter','MOTH_3Q',760,980,15),('MOTH / front','MOTH_Front',760,980,15)]:
    s.camera=next(o for o in s.objects if o.type=='CAMERA' and o.name.startswith(name));s.cycles.samples=ss;s.render.resolution_x=w;s.render.resolution_y=h;s.render.filepath=str(D/(file+'.png'));bpy.ops.render.render(write_still=True,scene=s.name)
