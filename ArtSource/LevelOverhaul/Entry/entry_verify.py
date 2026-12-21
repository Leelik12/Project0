from pathlib import Path
import bpy,json,math,re
from mathutils import Vector
src=Path(__file__).parent
out=src.parents[2]/'Assets/_Project/Art/LevelOverhaul/Entry'
manifest=json.loads((src/'manifest.json').read_text())
results={}
for name,orig in manifest.items():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(out/(name+'.fbx')),use_anim=False)
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'];coords=[o.matrix_world@Vector(v) for o in obs for v in o.bound_box];sz=[max(v[i] for v in coords)-min(v[i] for v in coords) for i in range(3)]
 for o in obs:o.data.calc_loop_triangles()
 tris=sum(len(o.data.loop_triangles) for o in obs); actual={m.name for o in obs for m in o.data.materials if m}
 meta=(out/(name+'.fbx.meta')).read_text(); uvmissing=[o.name for o in obs if not o.data.uv_layers]
 distance=max(abs(x-y) for x,y in zip(sz,orig['size_blender_xyz'])); ready=tris==orig['triangles'] and set(orig['materials'])==actual and len(obs)==len(orig['parts']) and not uvmissing and distance<.002 and all(('name: '+m+'\n') in meta for m in actual)
 results[name]={'ok':ready,'mesh_count':len(obs),'triangles_reimported':tris,'size_m':[round(v,4) for v in sz],'error_m':round(distance,4),'missingUV':uvmissing,'materials':sorted(actual)}
(src/'Review'/'FBX-check.json').write_text(json.dumps(results,indent=2)); assert all(r['ok'] for r in results.values()),results
