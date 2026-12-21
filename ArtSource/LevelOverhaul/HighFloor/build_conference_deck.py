"""Detailed F61 archive/mezzanine deck for Project0; one isolated authored Blender / FBX kit."""
from pathlib import Path
import math,sys,re,importlib.util
import bpy
import numpy as np
from mathutils import Vector
src=Path(__file__).resolve().parent
def mod(name):
 spec=importlib.util.spec_from_file_location(name,src/(name+'.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);return m
sys.dont_write_bytecode=True
lib=mod('hf_mesh');srf=lib.sf;out=srf.OUT
def run():
 a=lib.Mesh('HF15_ConferenceRise')
 # Z positive in Unity follows -Y in Blender. 4.12 m ascent; width 1.86m.
 half=.93;l=4.12;rise=1.05;flat=2.65;t=l+flat
 def z(y):return min(1.,y/l)*rise
 def piece(x0,x1,y0,y1,depth,mat,offset=0):
  a.add([(x,-y,z(y)+off+offset) for off in (-depth,0) for y in (y0,y1) for x in (x0,x1)],[
   (1,3,2,0),(6,7,5,4),(4,5,1,0),(5,7,3,1),(6,2,3,7),(4,0,2,6)],mat)
 for lo,hi in [(0,l),(l,t)]:
  piece(-half,half,lo,hi,.123,'Anodised')
  piece(-.818,.818,lo,hi,.025,'Felt',.006)
  for direction in (-1,1):
   x=half*direction
   x0,x1=sorted((x*.923,x))
   piece(x0,x1,lo,hi,.067,'Champagne',.017)
   for xx in (x0+.011,x1-.011):
    a.band((xx,-lo,z(lo)-.055),(xx,-hi,z(hi)-.055),.011,'Steel',8)
 # Face-clad closed ground wedge, enabling only the walkable upper volume.
 for side in (-1,1):
  x=side*.955
  for i in range(1,9):
   y=i*.48;l0=y-.2;l1=y+.2
   a.add([(x,-l0,.025),(x,-l1,.025),(x,-l1,max(z(l1)-.14,.033)),(x,-l0,max(z(l0)-.14,.033))],
         [(3,2,1,0) if side==1 else (0,1,2,3)],'Charcoal')
  a.rr(x,-(l+flat/2),.455,.029,flat-.018,.86,.032,'Charcoal')
  # Sealed electric tray, internal guide strip and bolted stanchion plates.
  for y in (.70,1.98,3.27,4.52,5.63,6.65):
   a.rr(x,-y,z(y)+.026,.155,.166,.064,.036,'Anodised')
   a.band((x,-y,z(y)+.037),(x,-y,z(y)+1.04),.026,'Steel',14)
   for k in (-1,1):a.turn(x,-y+k*.051,z(y)+.052,[(0,.012),(.007,.010)],'Champagne',8)
  a.tube([(x,-k,z(k)+1.038) for k in (.53,.73,3.23,l,5.55,t-.06)],.031,'Champagne',16)
  a.tube([(x,-k,z(k)+.53) for k in (.62,1.88,l,5.75,t-.04)],.017,'Anodised',12)
  a.tube([(x,-k,z(k)+.098) for k in (.6,l,5.72,t-.06)],.010,'Aqua',10)
 for yy in (.18,.44,1.49,2.52,3.46,l+.09,l+1.13,l+2.17):
  piece(-.81,.81,yy,yy+.023,.009,'Anodised',.010)
 for h,r,m in [(.53,.018,'Anodised'),(1.038,.031,'Champagne')]:
  a.band((-.955,-t+.059,rise+h),(.955,-t+.059,rise+h),r,m,16)
 a.face(0,-t+.069,rise+.705,1.17,.218,.048,.045,'Jade')
 a.label(-.42,-t+.036,rise+.688,'NORTH OVERLOOK',.069,'Ink')
 scene=bpy.data.scenes.new('F61 / Overlook deck')
 w=bpy.context.window;prev=w.scene;w.scene=scene
 owned=[]
 try:
  me=bpy.data.meshes.new(a.n);me.from_pydata(a.v,[],a.f);me.validate();me.update()
  if len(me.polygons)!=len(a.f):raise ValueError('Malformed ramp')
  o=bpy.data.objects.new(a.n,me);scene.collection.objects.link(o)
  keys=list(dict.fromkeys(a.m))
  for key in keys:
   fam,col,metal,gl,em=srf.palette[key];m=bpy.data.materials.new('HF_'+key);owned.append(m);m.diffuse_color=(*col,1);me.materials.append(m)
  me.polygons.foreach_set('material_index',np.array([keys.index(m) for m in a.m],dtype=np.int32));me.polygons.foreach_set('use_smooth',np.asarray(a.sm,dtype=bool))
  verts=np.asarray(a.v,dtype=np.float32);vi=np.empty(len(me.loops),dtype=np.int32);me.loops.foreach_get('vertex_index',vi);co=verts[vi]
  ns=np.zeros(len(me.polygons)*3,dtype=np.float32);me.polygons.foreach_get('normal',ns);axes=np.argmax(np.abs(ns.reshape(-1,3)),axis=1)
  cnt=np.empty(len(me.polygons),dtype=np.int32);me.polygons.foreach_get('loop_total',cnt);axis=np.repeat(axes,cnt)
  pair=np.stack((np.where(axis==0,co[:,1],co[:,0]),np.where(axis==2,co[:,1],co[:,2])),axis=1)*1.5
  me.uv_layers.new(name='HF_meter').data.foreach_set('uv',np.asarray(pair,dtype=np.float32).ravel())
  o.select_set(True);bpy.context.view_layer.objects.active=o
  f=out/(a.n+'.fbx')
  bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='STRIP',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,mesh_smooth_type='FACE')
  mt=(out/'HF14_GalleryRail.fbx.meta').read_text(encoding='utf-8-sig')
  mapping='  externalObjects:\n'+''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+m.name+'\n    second: {fileID: 2100000, guid: '+srf.guid('HF_'+key+'.mat')+', type: 2}\n' for key,m in zip(keys,owned))
  mt=re.sub(r'  externalObjects:.*?  materials:',lambda _:mapping+'  materials:',mt,flags=re.S);mt=re.sub(r'guid: \w+','guid: '+srf.guid(f.name),mt,count=1)
  Path(str(f)+'.meta').write_text(mt)
  bpy.data.libraries.write(str(src/'HighFloor_ConferenceRise.blend'),{scene},fake_user=True,compress=True)
  me.calc_loop_triangles();print('HF15 PASS',len(me.loop_triangles),'tris,',len(keys),'material remaps')
 finally:
  w.scene=prev
  if 'o' in locals():bpy.data.objects.remove(o,do_unlink=True)
  if 'me' in locals() and me.users==0:bpy.data.meshes.remove(me)
  bpy.data.scenes.remove(scene)
  for m in owned:
   if not m.users:bpy.data.materials.remove(m)
if __name__=='__main__':run()