"""Headless Cycles studio plates, exact modeled source with real UVs and production finish previews."""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
s=Path(__file__).resolve().parent
proof=s/'Proof';proof.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
with bpy.data.libraries.load(str(s/'TransferWard.blend'),link=False) as (src,dst):
 dst.collections=[n for n in src.collections if 'TransferWard' in n]
col=dst.collections[0];sc.collection.children.link(col)
objs=sorted(col.objects,key=lambda o:o.name);assert len(objs)==12
for o in objs:o.hide_render=True
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True;sc.render.threads_mode='FIXED';sc.render.threads=6
sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG';sc.render.film_transparent=False
world=bpy.data.worlds.new('Studio sky');sc.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.24,.29,.34,1);world.node_tree.nodes['Background'].inputs[1].default_value=.31
sc.view_settings.view_transform='AgX';sc.view_settings.exposure=.50
def area(name,xyz,col,power,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size;d.color=col
 o=bpy.data.objects.new(name,d);sc.collection.objects.link(o);o.location=xyz;o.rotation_euler=(Vector((0,0,.4))-o.location).to_track_quat('-Z','Y').to_euler()
area('Large key',(-2.2,-4.6,4.4),(1,.88,.71),440,3.8);area('Gallery fill',(3.6,-2.4,2.1),(.62,.85,1),295,3);area('Strip rim',(1.0,2.8,3.8),(.61,.86,1),650,2.7)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.004))
floor=bpy.context.object;floor.name='Studio floor ONLY';mat=bpy.data.materials.new('ground');mat.diffuse_color=(.037,.053,.063,1);mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.034,.046,.054,1);floor.data.materials.append(mat)
data=bpy.data.cameras.new('Studio lens');data.type='ORTHO';cam=bpy.data.objects.new('Studio camera',data);sc.collection.objects.link(cam);sc.camera=cam
for o in objs:
 o.hide_render=False;sc.render.resolution_x=540;sc.render.resolution_y=480
 bb=[Vector(x) for x in o.bound_box];lower,upper=[Vector([op(p[k] for p in bb) for k in range(3)]) for op in [min,max]]
 scale=1.27/max(upper-lower);o.scale=(scale,)*3;o.location=(-scale*(lower.x+upper.x)/2,-scale*(lower.y+upper.y)/2,-scale*lower.z)
 tgt=Vector((0,0,(upper.z-lower.z)*scale*.50));ray=Vector((1.10,-3.35,1.56))
 if 'Carrier' in o.name:ray=Vector((2.29,-3.3,1.95))
 if 'Analyser' in o.name or 'Returns' in o.name:ray=Vector((1.80,-3.40,2.20))
 if 'Shutter' in o.name or 'Map' in o.name:ray=Vector((1.20,-4.7,1.06))
 cam.location=tgt+ray;cam.rotation_euler=(-ray).to_track_quat('-Z','Y').to_euler()
 bpy.context.view_layer.update(); inv=cam.matrix_world.inverted()
 pts=[inv @ (o.matrix_world @ q) for q in bb]
 dx=max(q.x for q in pts)-min(q.x for q in pts);dy=max(q.y for q in pts)-min(q.y for q in pts)
 data.ortho_scale=max(dx,dy*sc.render.resolution_x/sc.render.resolution_y)*1.12
 sc.render.filepath=str(proof/(o.name+'.png'));bpy.ops.render.render(write_still=True)
 o.hide_render=True;o.scale=(1,1,1);o.location=(0,0,0)
print('A7_PROOF_12')
