"""Independent FBX round-trip; geometry-only, not a Unity play test."""
from pathlib import Path
import bpy,json,sys,re
from mathutils import Vector
here=Path(__file__).resolve().parent
runtime=here.parents[2]/'Assets/_Project/Art/LevelOverhaul/HighFloor'
expected=json.loads((here/'geometry_report.json').read_text())
res=[]
for row in expected:
 name=row['asset'];path=runtime/(name+'.fbx');meta=Path(str(path)+'.meta').read_text()
 old=set(bpy.data.objects)
 bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
 ob=next(o for o in set(bpy.data.objects)-old if o.type=='MESH')
 mesh=ob.data;mesh.calc_loop_triangles()
 pts=[ob.matrix_world@Vector(p) for p in ob.bound_box]
 dims=[max(p[i] for p in pts)-min(p[i] for p in pts) for i in range(3)]
 err=max(abs(a-b) for a,b in zip(dims,row['dimensions_xyz_blender']))
 mappedMaterials=len(re.findall(r'type: UnityEngine:Material',meta))
 invalid=mesh.validate(verbose=False,clean_customdata=False)
 nans=any(x!=x for p in mesh.vertices for x in p.co)
 zero=sum(t.area<1e-14 for t in mesh.loop_triangles)
 assert not invalid and not nans and zero==0 and err<.001 and len(mesh.loop_triangles)==row['triangles'] and len(mesh.uv_layers)>0 and mappedMaterials==len(row['materials']), (name,invalid,nans,zero,err,mappedMaterials)
 res.append(dict(asset=name,triangles=len(mesh.loop_triangles),materials=mappedMaterials,uv_layers=len(mesh.uv_layers),max_metre_error=round(err,6),degenerate_triangles=zero))
print('ROUNDTRIP',len(res),'FBX, all triangles/units/UV/material remaps valid')
(here/'import_verification.json').write_text(json.dumps(res,indent=2))
