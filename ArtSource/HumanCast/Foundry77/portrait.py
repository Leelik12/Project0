import bpy,sys
from pathlib import Path
sc=next(x for x in bpy.data.scenes if x.name.startswith('Foundry77'))
d=Path(bpy.data.filepath).parent
for name,out,x,y in [('F77_FRONT','Foundry77_front.png',750,1020),('F77_FULL','Foundry77_full.png',750,1020),('F77_PORTRAIT','Foundry77_portrait.png',780,790),('F77_CYBERARM','Foundry77_arm.png',900,720)]:
 sc.camera=next(o for o in sc.objects if o.name.startswith(name));sc.render.resolution_x=x;sc.render.resolution_y=y;sc.render.threads_mode='FIXED';sc.render.threads=6;sc.cycles.samples=10
 sc.render.filepath=str(d/out);bpy.ops.render.render(write_still=True,scene=sc.name)

