from pathlib import Path
import bpy, math
from mathutils import Vector
r=Path(__file__).resolve().parents[2];out=r/'Assets/_Project/Resources/ChromePlayer'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(out/'Operator.fbx'))
m=bpy.data.materials.new('Studio | courier atlas');m.use_nodes=True;s=m.node_tree.nodes.get('Principled BSDF')
node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(out/'Operator_Base.png'));m.node_tree.links.new(node.outputs['Color'],s.inputs['Base Color'])
node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(out/'Operator_Mask.png'));node.image.colorspace_settings.name='Non-Color';bs=m.node_tree.nodes.new('ShaderNodeSeparateColor');m.node_tree.links.new(node.outputs['Color'],bs.inputs[0]);m.node_tree.links.new(bs.outputs[0],s.inputs['Metallic'])
inv=m.node_tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;m.node_tree.links.new(node.outputs['Alpha'],inv.inputs[1]);m.node_tree.links.new(inv.outputs[0],s.inputs['Roughness'])
for obj in bpy.context.scene.objects:
 if obj.type=='MESH':obj.data.materials.clear();obj.data.materials.append(m)
def light(loc,target,w,col,size):
 data=bpy.data.lights.new('Softbox','AREA');data.energy=w;data.shape='DISK';data.size=size;data.color=col
 ob=bpy.data.objects.new('Softbox',data);bpy.context.scene.collection.objects.link(ob);ob.location=loc;ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
light((1.9,-2.8,3.8),(0,0,1.15),230,(1.0,.87,.7),2)
light((-2.1,-.8,2.1),(0,0,1),170,(.6,.78,1),1.6)
light((1.2,1.2,2.8),(0,0,1),320,(.64,.86,1),.85)
cam=bpy.data.cameras.new('Studio');go=bpy.data.objects.new('Studio',cam);bpy.context.scene.collection.objects.link(go)
go.location=(1.03,-3.04,1.48);target=Vector((0,.0,.93));go.rotation_euler=(target-go.location).to_track_quat('-Z','Y').to_euler();cam.type='ORTHO';cam.ortho_scale=2.04
sc=bpy.context.scene;sc.camera=go;sc.render.engine='CYCLES';sc.cycles.samples=6;sc.cycles.use_denoising=True;sc.render.resolution_x=560;sc.render.resolution_y=720;sc.render.resolution_percentage=100
sc.world.color=(.19,.215,.23);sc.render.image_settings.file_format='JPEG';sc.render.filepath=str(r/'Logs/ChromePlayer-Studio.jpg');bpy.ops.render.render(write_still=True)
