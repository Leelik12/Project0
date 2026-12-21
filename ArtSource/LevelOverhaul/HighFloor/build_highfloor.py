from pathlib import Path
import math, json, os, re, sys, importlib.util
import bpy
import numpy as np
from mathutils import Vector
SRC=Path(__file__).resolve().parent
def mod(name):
 spec=importlib.util.spec_from_file_location(name,SRC/(name+'.py'));m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);return m
lib=mod('hf_mesh');srf=lib.sf;OUT=srf.OUT
def run():
 assets=lib.assets;mod('hf_assets').build(lib.Mesh);mod('hf_occupancy').finish(assets)
 mats={};imgs={};obs=[];report=[]
 wm=bpy.context.window;prev=wm.scene
 scene=bpy.data.scenes.new('F61 / HighFloor material collection');wm.scene=scene
 try:
  for key,(fam,col,metal,gl,em) in srf.palette.items():
   m=bpy.data.materials.new('HF_'+key);m.use_nodes=True;m.diffuse_color=(*col,1)
   tree=m.node_tree;link=tree.links.new;bs=tree.nodes.get('Principled BSDF');base=tuple(max(a*.79,.01)**1.85 for a in col)
   bs.inputs['Base Color'].default_value=(*base,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-gl
   if em:bs.inputs['Emission Color'].default_value=(*base,1);bs.inputs['Emission Strength'].default_value=em
   if fam:
    for s in ('Color','Normal','Surface'):
     name=fam+s+'.png'
     if not name in imgs:
      im=bpy.data.images.load(str(OUT/name),check_existing=False);im.colorspace_settings.name='sRGB' if s=='Color' else 'Non-Color';im.pack();imgs[name]=im
     node=tree.nodes.new('ShaderNodeTexImage');node.image=imgs[name];node.label=fam+' / '+s
     if s=='Color':
      mult=tree.nodes.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=1;mult.inputs[2].default_value=(*base,1);link(node.outputs['Color'],mult.inputs[1]);link(mult.outputs[0],bs.inputs['Base Color'])
     if s=='Normal':
      nm=tree.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.55;link(node.outputs[0],nm.inputs['Color']);link(nm.outputs['Normal'],bs.inputs['Normal'])
     if s=='Surface':
      invert=tree.nodes.new('ShaderNodeMath');invert.operation='SUBTRACT';invert.inputs[0].default_value=1;link(node.outputs['Alpha'],invert.inputs[1]);link(invert.outputs[0],bs.inputs['Roughness'])
   mats[key]=m
  tmpl=(srf.P/'Assets/_Project/Art/Atrium/AtriumClinicScanner.fbx.meta').read_text(encoding='utf-8-sig')
  for key,p in assets.items():
   mesh=bpy.data.meshes.new(key);mesh.from_pydata(p.v,[],p.f);mesh.validate();mesh.update()
   if len(mesh.polygons)!=len(p.f):raise ValueError(key+' collapsed invalid faces')
   ob=bpy.data.objects.new(key,mesh);scene.collection.objects.link(ob);obs.append(ob)
   l=list(dict.fromkeys(p.m));[mesh.materials.append(mats[x]) for x in l]
   mesh.polygons.foreach_set('material_index',np.array([l.index(x) for x in p.m],dtype=np.int32));mesh.polygons.foreach_set('use_smooth',np.asarray(p.sm,dtype=bool))
   # Meter-scaled triplanar projection written to an actual UV0 for FBX/Unity.
   verts=np.asarray(p.v,dtype=np.float32);vi=np.empty(len(mesh.loops),dtype=np.int32);mesh.loops.foreach_get('vertex_index',vi);co=verts[vi]
   ns=np.zeros(len(mesh.polygons)*3,dtype=np.float32);mesh.polygons.foreach_get('normal',ns);axes=np.argmax(np.abs(ns.reshape(-1,3)),axis=1)
   tot=np.empty(len(mesh.polygons),dtype=np.int32);mesh.polygons.foreach_get('loop_total',tot);axis=np.repeat(axes,tot)
   pair=np.stack((np.where(axis==0,co[:,1],co[:,0]),np.where(axis==2,co[:,1],co[:,2])),axis=1)*1.5
   uv=mesh.uv_layers.new(name='HF_meter');uv.data.foreach_set('uv',np.asarray(pair,dtype=np.float32).ravel())
   mesh.calc_loop_triangles()
   low=verts.min(axis=0);high=verts.max(axis=0)
   # Export scale in centimetres via FBX unit flag; FBX importer computes 1 metre.
   bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
   f=OUT/(key+'.fbx')
   kw=dict(filepath=str(f),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='STRIP',embed_textures=False,axis_forward='-Z',axis_up='Y',use_tspace=False,add_leaf_bones=False,mesh_smooth_type='FACE')
   bpy.ops.export_scene.fbx(**kw)
   mapping='  externalObjects:\n'+''.join('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+mats[k].name+'\n    second: {fileID: 2100000, guid: '+srf.guid('HF_'+k+'.mat')+', type: 2}\n' for k in l)
   meta=re.sub(r'  externalObjects:.*?  materials:',lambda _:mapping+'  materials:',tmpl,flags=re.S);meta=re.sub(r'guid: \w+','guid: '+srf.guid(f.name),meta,count=1)
   Path(str(f)+'.meta').write_text(meta)
   report.append(dict(asset=key,parts=p.parts,triangles=len(mesh.loop_triangles),dimensions_xyz_blender=[round(float(i),3) for i in high-low],materials=l,uv0=True,file_bytes=f.stat().st_size))
  # Contact-sheet staging is applied after exports; exported asset origins stay centered on floor.
  for i,ob in enumerate(obs):ob.location=(((i%4)-1.5)*3.95,(i//4)*3.3,0)
  scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
  bpy.data.libraries.write(str(SRC/'HighFloor_F61.blend'),{scene},fake_user=True,compress=True)
  (SRC/'geometry_report.json').write_text(json.dumps(report,indent=2))
  print('HF62 PASS',len(report),'FBXs',sum(r['triangles'] for r in report),'tris')
 finally:
  wm.scene=prev
  # Only remove data created by this invocation; never delete existing user objects.
  for o in obs:
   me=o.data;bpy.data.objects.remove(o,do_unlink=True)
   if me.users==0:bpy.data.meshes.remove(me)
  bpy.data.scenes.remove(scene)
  for m in mats.values():
   if m.users==0:bpy.data.materials.remove(m)
  for im in imgs.values():
   if im.users==0:bpy.data.images.remove(im)
if __name__=='__main__':
 previous_cache_setting=sys.dont_write_bytecode;sys.dont_write_bytecode=True
 try:run()
 finally:sys.dont_write_bytecode=previous_cache_setting