from pathlib import Path
import bpy, math, json, re
from mathutils import Vector
src=Path(__file__).parent.resolve()
project=src.parents[2]
assets=project/'Assets/_Project/Art'
out=assets/'LevelOverhaul/Atrium'
report=json.loads((src/'mesh-report.json').read_text())
mats={}
for base in [assets/'Atrium',out]:
 for p in base.glob('*.mat.meta'):
  mt=re.search(r'(?m)^guid: (\w{32})',p.read_text(encoding='utf-8-sig'))
  if mt:mats[mt[1]]=p.name[:-9]
rows=[]
for row in report:
 name=row['name'];f=out/(name+'.fbx')
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f),use_anim=False)
 objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objects)==1,(name,len(objects))
 o=objects[0];bpy.context.view_layer.update();me=o.data;me.calc_loop_triangles()
 assert len(me.loop_triangles)==row['triangles'],name
 assert len(me.uv_layers)==1 and len(me.uv_layers.active.data)==len(me.loops)
 assert all(math.isfinite(c) for v in me.vertices for c in v.co)
 assert all(t.area>1e-12 for t in me.loop_triangles)
 pts=[o.matrix_world @ Vector(v) for v in o.bound_box]
 d=[max(q[i] for q in pts)-min(q[i] for q in pts) for i in range(3)]
 assert all(abs(x-y)<.001 for x,y in zip(d,row['dimensions_xyz_m'])),(name,d)
 m=f.with_name(f.name+'.meta').read_text(encoding='utf-8-sig')
 bindings=dict(re.findall(r'      name: (.+)\n    second: \{fileID: 2100000, guid: (\w{32})',m))
 assert all(mat.name in bindings and bindings[mat.name] in mats for mat in me.materials), (name,[q.name for q in me.materials],bindings)
 rows.append({'name':name,'imported_renderers':1,'triangles':len(me.loop_triangles),'matching_ground_space_bounds':True,'resolved_urp_submesh_slots':len(bindings),'bad_uvs':0,'unresolved_materials':0})
(src/'roundtrip-check.json').write_text(json.dumps(rows,indent=2))
print('A7_ROUNDTRIP',len(rows),'FBX,',sum(r['triangles'] for r in rows),'tris,',sum(r['resolved_urp_submesh_slots'] for r in rows),'material bindings verified')