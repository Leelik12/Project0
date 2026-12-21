"""Headless review AFTER the live Blender MCP authoring step. Reimports every final FBX, not source meshes."""
import bpy, json, re, math
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parent
out=src.parents[2]/'Assets/_Project/Art/LevelOverhaul/Basement'
records=json.loads((src/'verified_models.json').read_text())
main=next(s for s in bpy.data.scenes if s.name.startswith('Basement_Workshop_Editorial'))
bpy.context.window.scene=main
# Fast editorial and close-up, not a Unity/Quest screenshot.
for fname,camloc,target,scale,res in [
 ('Basement_Workshop',(3.3,-9.6,3.54),(.22,-.02,1.12),7.15,(1440,824)),
 ('Basement_Closeup',(-2.10,-4.05,2.13),(-.70,-.83,1.035),1.81,(1240,754))]:
    cam=main.camera;cam.location=camloc;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale
    main.render.resolution_x,main.render.resolution_y=res;main.render.resolution_percentage=100
    main.render.filepath=str(src/(fname+'.png'));bpy.ops.render.render(write_still=True,scene=main.name)
assert len(records)==12
qa=bpy.data.scenes.new('Transient FBX import check');bpy.context.window.scene=qa
res={}
for name,base in records.items():
    expected={o.name for o in qa.objects}
    bpy.ops.import_scene.fbx(filepath=str(out/(name+'.fbx')),use_image_search=False,use_anim=False)
    obs=[o for o in qa.objects if o.name not in expected and o.type=='MESH']
    bpy.context.view_layer.update()
    assert len(obs)==base['meshes'],(name,len(obs),base['meshes'])
    tri=0;bad=0;coords=[];mats=set()
    for ob in obs:
        m=ob.data;m.calc_loop_triangles();tri+=len(m.loop_triangles)
        bad+=sum(t.area<=1e-12 for t in m.loop_triangles)
        assert m.uv_layers.active,(name,ob.name)
        assert m.materials and all(m.materials),(name,ob.name)
        coords.extend([ob.matrix_world@v.co for v in m.vertices])
        mats.update(x.name for x in m.materials)
    dim=[round(max(p[i] for p in coords)-min(p[i] for p in coords),3) for i in range(3)]
    assert all(abs(a-b)<.003 for a,b in zip(dim,[base['width_m'],base['depth_m'],base['height_m']])),(name,dim,base)
    assert tri==base['triangles'],(name,tri,base['triangles'])
    remap=(out/(name+'.fbx.meta')).read_text();serialized=set(re.findall(r'(?m)^      name: (.+)$',remap))
    assert all(any(m==ss or re.fullmatch(re.escape(ss)+r'\.\d+',m) for ss in serialized) for m in mats),(name,mats,serialized)
    assert bad==0,(name,bad)
    res[name]={'fbx_triangles':tri,'fbx_meshes':len(obs),'meters':dim,'material_slots_resolved':len(mats),'zero_area_triangles':bad}
(src/'roundtrip_qa.json').write_text(json.dumps(res,indent=2))
print('BASEMENT_FBX_ROUNDTRIP_PASS',len(res),'review images:',[p.name for p in src.glob('*.png')])
