"""Independent beauty check of saved isolated source. Does not rebuild models."""
import bpy,math,sys
from pathlib import Path
from mathutils import Vector
src=Path(__file__).resolve().parent
sc=next(sc for sc in bpy.data.scenes if sc.name.startswith('F61 / HighFloor'))
bpy.context.window.scene=sc;objects=sorted([o for o in sc.objects if o.type=='MESH'],key=lambda o:o.name)
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True
sc.render.resolution_x=576;sc.render.resolution_y=492;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGB'
sc.world=bpy.data.worlds.new('Studio slate backdrop');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.31,.36,1);sc.world.node_tree.nodes['Background'].inputs[1].default_value=.47
sc.view_settings.view_transform='AgX';sc.view_settings.exposure=.5
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,at,power,size,color):
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
 o=bpy.data.objects.new(name,data);sc.collection.objects.link(o);o.location=at;aim(o,(0,0,.8))
lamp('Large silk',(-3,-4.8,5.6),820,4.0,(1,.89,.76));lamp('Window reflection',(3.7,1.3,4),1050,3.8,(.60,.79,1));lamp('Bounce',(-.4,.4,4.7),280,2.1,(1,.96,.89))
key=bpy.data.cameras.new('HF inspection');camera=bpy.data.objects.new('HF inspection',key);sc.collection.objects.link(camera);sc.camera=camera;key.type='ORTHO'
# Object source only, not a Unity in-game capture.
import os
for o in objects:o.hide_render=True
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.013));floor=bpy.context.object
mat=bpy.data.materials.new('Backdrop');mat.diffuse_color=(.061,.077,.087,1);mat.use_nodes=True;bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.061,.077,.087,1);bs.inputs['Roughness'].default_value=.85;floor.data.materials.append(mat)
out=src/'Review';out.mkdir(exist_ok=True)
for o in objects:
 old=o.location.copy();o.location=(0,0,0);o.hide_render=False;bpy.context.view_layer.update()
 pts=[Vector(v) for v in o.bound_box];mid=sum(pts,Vector())/8;size=o.dimensions
 # 3/4 front, a slightly higher lens for low tabletops and worker appliances.
 direction=Vector((.57,-1.34,.57 if size.z>1.3 else .82)).normalized()
 aimpt=mid.copy();camera.location=aimpt+direction*8;aim(camera,aimpt)
 inv=camera.rotation_euler.to_matrix().inverted()
 points=[inv @ (p-mid) for p in pts]
 width=max(p.x for p in points)-min(p.x for p in points);height=max(p.y for p in points)-min(p.y for p in points)
 key.ortho_scale=max(width,height*sc.render.resolution_x/sc.render.resolution_y)*1.13
 sc.render.filepath=str(out/(o.name+'.png'));bpy.ops.render.render(write_still=True)
 o.hide_render=True;o.location=old
print('HF inspection rendered',len(objects))
