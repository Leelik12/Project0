from pathlib import Path
import bpy,sys,runpy,types,math,re,uuid,json
from mathutils import Vector
src=Path(r'G:\GitRepos\Project0\ArtSource\LevelOverhaul\Entry')
prior=bpy.context.window.scene; scene=bpy.data.scenes.new("EN07 Product Review"); bpy.context.window.scene=scene
exec(compile((src/'entry_geometry.py').read_text('utf-8'),str(src/'entry_geometry.py'),'exec'))
exec(compile((src/'entry_furniture.py').read_text('utf-8'),str(src/'entry_furniture.py'),'exec'))
sc=bpy.context.scene
def guid(f): return re.search(r'(?m)^guid: (\w+)',Path(str(f)+'.meta').read_text()).group(1)
def meta(f,template):
 path=Path(str(f)+'.meta')
 if not path.exists():
  val=re.sub(r'(?m)^guid: \w+','guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'projectzero/'+f.name).hex,Path(str(template)+'.meta').read_text(),count=1)
  path.write_text(val,encoding='utf-8')
 return guid(f)
ap=A/'Atrium'; cp=A/'CyberStreet'; atl=OUT/'EN07_Press.png'; atlmat=OUT/'EN07_Press.mat'
meta(atl,ap/'AlleyProvisionsLabels.png')
template=ap/'AP7_PaperAtlas.mat'
mt=template.read_text().replace('m_Name: AP7_PaperAtlas','m_Name: EN07_Press')
mt=re.sub(r'(fileID: 2800000, guid: )\w+',lambda m:m.group(1)+guid(atl),mt)
atlmat.write_text(mt,encoding='utf-8'); meta(atlmat,template)
mapping={name:(cp if name.startswith('CS_') else ap)/(name+'.mat') for name in (steel,rubber,paint,och,black,cyan,yellow)}
mapping[printmat]=atlmat
def mat(n):
 if n in mats:return mats[n]
 m=bpy.data.materials.new('E7_'+n);m.use_nodes=True;mats[n]=m
 bs=m.node_tree.nodes.get('Principled BSDF'); colors={steel:(.42,.47,.49),rubber:(.024,.033,.036),paint:(.12,.25,.27),och:(.49,.22,.07),black:(.085,.10,.10),cyan:(.19,.83,.76),yellow:(1,.55,.12),printmat:(.85,.85,.85)}
 c=colors[n];m.diffuse_color=(*c,1);bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Metallic'].default_value={steel:.77,paint:.52,och:.38,black:.35}.get(n,.02);bs.inputs['Roughness'].default_value={steel:.36,paint:.49,och:.61,rubber:.73}.get(n,.45)
 if n in (yellow,cyan):bs.inputs['Emission Color'].default_value=(*c,1);bs.inputs['Emission Strength'].default_value=2.2
 def tex(f,norm=False):
  image=bpy.data.images.load(str(f),check_existing=True);node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=image
  if norm:
   image.colorspace_settings.name='Non-Color';no=m.node_tree.nodes.new('ShaderNodeNormalMap');no.inputs['Strength'].default_value=.31;m.node_tree.links.new(node.outputs['Color'],no.inputs['Color']);m.node_tree.links.new(no.outputs['Normal'],bs.inputs['Normal'])
  else:m.node_tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
 if n in (paint,och):tex(cp/(n+'_Base.png'));tex(cp/(n+'_Normal.png'),True)
 if n==steel:tex(ap/'Q7_AlloyPhotoCrop.png');tex(ap/'Q7_MicroporeNormal.png',True)
 if n==printmat:tex(atl)
 return m
def make(a,g,d):
 verts,faces,names,sm,uvs,piv=d
 if not verts:return
 pv=Vector(piv);mesh=bpy.data.meshes.new(a+'_'+g);mesh.from_pydata([Vector(z)-pv for z in verts],[],faces);mesh.update(); obj=bpy.data.objects.new(a+'_'+g,mesh); col.objects.link(obj);obj.location=piv
 matslots=sorted(set(names))
 for n in matslots:mesh.materials.append(mat(n))
 layer=mesh.uv_layers.new(name='SurfaceUV')
 for poly,n,s,U in zip(mesh.polygons,names,sm,uvs):
  poly.material_index=matslots.index(n);poly.use_smooth=s;normal=poly.normal;axis=max(range(3),key=lambda j:abs(normal[j]));scale={paint:.42,och:.68,steel:1.75}.get(n,1)
  for j,idx in enumerate(poly.loop_indices):
   xyz=verts[mesh.loops[idx].vertex_index]
   uv= (xyz[0],xyz[1]) if axis==2 else (xyz[0],xyz[2]) if axis==1 else (xyz[1],xyz[2])
   layer.data[idx].uv=U[j] if U else (uv[0]*scale+.23,uv[1]*scale+.16)
 # recalc only solid islands; cards keep authored fronts
 bm=bmesh.new();bm.from_mesh(mesh)
 bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if f.material_index!=matslots.index(printmat)] if printmat in matslots else list(bm.faces))
 bm.to_mesh(mesh);bm.free();mesh.update();mesh.calc_loop_triangles();assets[a].append(obj)
for start in (scanner,sorter,gate,reader,turnstile,lockers,stand):start()
for (a,g),d in data.items():make(a,g,d)
def externalmeta(f,objs):
 temp=ap/'AtriumClinicScanner.fbx'; meta(f,temp); mpath=Path(str(f)+'.meta'); own=guid(f); base=Path(str(temp)+'.meta').read_text()
 base=re.sub(r'(?m)^guid: \w+','guid: '+own,base,count=1)
 used={s.material.name for ob in objs for s in ob.material_slots};li=[]
 for n in sorted(mats):
  if mats[n].name not in used:continue
  li.append('  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+mats[n].name+'\n    second: {fileID: 2100000, guid: '+guid(mapping[n])+', type: 2}\n')
 base=re.sub(r'(?s)(  externalObjects:\n).*?(  materials:\n)',lambda r:r.group(1)+''.join(li)+r.group(2),base,count=1);mpath.write_text(base,encoding='utf-8')
for a,objs in assets.items():
 bpy.ops.object.select_all(action='DESELECT')
 for ob in objs:ob.select_set(True)
 bpy.context.view_layer.objects.active=objs[0]
 f=OUT/(a+'.fbx'); bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_space_transform=True,bake_space_transform=True,bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
 externalmeta(f,objs)
 mins=[min(v[i] for (aa,gg),d in data.items() if aa==a for v in d[0]) for i in range(3)];maxs=[max(v[i] for (aa,gg),d in data.items() if aa==a for v in d[0]) for i in range(3)]
 report[a]={'parts':[o.name for o in objs],'triangles':sum(len(o.data.loop_triangles) for o in objs),'size_blender_xyz':[round(mx-mn,3) for mx,mn in zip(maxs,mins)],'materials':sorted({s.material.name for o in objs for s in o.material_slots}),'fbx_bytes':f.stat().st_size}
(SRC/'manifest.json').write_text(json.dumps(report,indent=2))
layout={'InspectionTunnel':(-.75,0,0),'RollerSorter':(1.95,0,0),'SplitGate':(-.70,2.2,0),'InspectionTray':(.1,-2.0,.889),'CredentialReader':(.88,1.63,0),'TriarmTurnstile':(1.99,1.93,0),'PassLockers':(3.35,2.23,0),'InspectionDesk':(.18,-2.02,0),'SampleCase':(.75,-2.24,.899)}
for a,objs in assets.items():
 offset=Vector(layout[a[5:]])
 for ob in objs:ob.location+=offset
def light(name,L,T,power,size,color):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size;d.color=color
 o=bpy.data.objects.new(name,d);col.objects.link(o);o.location=L;o.rotation_euler=(Vector(T)-o.location).to_track_quat('-Z','Y').to_euler()
light('Shop ceiling key',(-4.5,-4.7,6),(0,0,0),790,5.1,(1,.86,.73))
light('Loading bay daylight',(2.4,1.5,5),(0,0,0),1020,4.4,(.67,.85,1));light('Panel edge',(3,-4.5,3),(0,0,0),440,3,(.76,1,1))
floor=bpy.data.meshes.new('StudioFloor');floor.from_pydata([(-60,-60,-.006),(60,-60,-.006),(60,60,-.006),(-60,60,-.006)],[],[(0,1,2,3)]); ob=bpy.data.objects.new('StudioFloor',floor);col.objects.link(ob)
floor_m=bpy.data.materials.new('EN07_SampleRoomFloor');floor_m.diffuse_color=(.049,.057,.063,1);floor.materials.append(floor_m)
world=bpy.data.worlds.new('EN07 Studio ambient');world.use_nodes=True;world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.27,.31,1);world.node_tree.nodes.get('Background').inputs[1].default_value=.45;sc.world=world
cam=bpy.data.cameras.new('EN07 Review');camera=bpy.data.objects.new('EN07 Review',cam);col.objects.link(camera);sc.camera=camera
camera.location=(-5.8,-8.2,4.8);target=(.33,.10,1.02);camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler();cam.lens=48
sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=True;sc.render.resolution_x=1200;sc.render.resolution_y=780;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG';sc.render.filepath=str(REVIEW/'EntryWorkshop.png')
sc.render.threads_mode='FIXED';sc.render.threads=6
bpy.data.libraries.write(str(SRC/'EN07_InspectionSet.blend'),{sc},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=prior
print('EN07 complete:',len(assets),'exports;',sum(v['triangles'] for v in report.values()),'triangles')
