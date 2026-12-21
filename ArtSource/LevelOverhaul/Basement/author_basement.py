"""MCP entry point: use runpy.run_path(__file__, run_name='__main__')."""
import bpy,sys,re,hashlib,json,math,uuid,traceback
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parent
proj=src.parents[2]
out=proj/'Assets/_Project/Art/LevelOverhaul/Basement'
art=proj/'Assets/_Project/Art'
out.mkdir(parents=True,exist_ok=True)
oldbyte=sys.dont_write_bytecode;sys.dont_write_bytecode=True
sys.path.insert(0,str(src))
oldmods={s:sys.modules.pop(s,None) for s in ('kit','modules')}
import kit,modules
oldscene=bpy.context.window.scene
scene=bpy.data.scenes.new('Basement_Workshop_Editorial')
scene.unit_settings.system='METRIC'
bpy.context.window.scene=scene
def guid(path):
    if path.exists():return re.search(r'(?m)^guid: (\w+)',path.read_text()).group(1)
    return uuid.uuid5(uuid.NAMESPACE_URL,'projectzero/basement/2026/'+path.name).hex
def replace_guid(txt,g):return re.sub(r'(?m)^guid: \w+',f'guid: {g}',txt,count=1)
def yml(p,s):p.write_text(s,encoding='utf-8')
def meta(p):return Path(str(p)+'.meta')
def matpaths():
    png=out/'BS_ServicePlates.png';mp=out/'BS_ServicePlates.mat'
    pngid=guid(meta(png));mid=guid(meta(mp))
    yml(meta(png),replace_guid((art/'CyberStreet/CS_SteelOcher_Base.png.meta').read_text(),pngid))
    old=(art/'Atrium/AP7_PaperAtlas.mat').read_text();old=old.replace('AP7_PaperAtlas','BS_ServicePlates')
    old=re.sub(r'(m_Texture: \{fileID: 2800000, guid: )\w+',lambda m:m.group(1)+pngid,old)
    yml(mp,old);yml(meta(mp),replace_guid((art/'Atrium/AP7_PaperAtlas.mat.meta').read_text(),mid))
    return {nm:(mp if nm==kit.paper else art/('CyberStreet' if nm.startswith('CS_') else 'Atrium')/(nm+'.mat')) for nm in kit.kitm}
def fmeta(p,mapping):
    f=(art/'Atrium/AtriumClinicScanner.fbx.meta').read_text()
    sec='  externalObjects:\n'
    for bname,pth in mapping.items():sec+=f'  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: {bname}\n    second: {{fileID: 2100000, guid: {guid(meta(pth))}, type: 2}}\n'
    f=re.sub(r'(?ms)^  externalObjects:.*?(?=^  materials:)',sec,f,count=1)
    yml(meta(p),replace_guid(f,guid(meta(p))))
def look(ob,target):
    ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,xyz,col,w,size,target):
    data=bpy.data.lights.new(name,'AREA');data.energy=w;data.color=col;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=xyz;look(o,target)
def main():
    paths=matpaths();kit.mkmats(art/'CyberStreet',out)
    records={};allobs={}
    for name,build in modules.modules:
        k=kit.Kit(name);build(k);obs=k.finish(scene);allobs[name]=obs
        for oo in scene.objects: oo.select_set(False)
        for oo in obs:oo.select_set(True)
        bpy.context.view_layer.objects.active=obs[0];bpy.context.view_layer.update()
        f=out/(name+'.fbx');bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'EMPTY','MESH'},use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS')
        assert f.stat().st_size>5000
        used={};tri=0;bad=0;uv_missing=0;coords=[]
        for ob in obs[1:]:
            me=ob.data;me.calc_loop_triangles();tri+=len(me.loop_triangles)
            bad+=sum(1 for p in me.polygons if p.area<=1e-11);uv_missing+=not bool(me.uv_layers.active)
            coords.extend([ob.matrix_world@v.co for v in me.vertices])
            for m in me.materials:used[m.name]=paths[m['fbx_slot']]
        assert not bad and not uv_missing,(name,bad,uv_missing)
        fmeta(f,used);bounds=[(min(p[j] for p in coords),max(p[j] for p in coords)) for j in range(3)]
        records[name]=dict(meshes=len(obs)-1,triangles=tri,width_m=round(bounds[0][1]-bounds[0][0],3),depth_m=round(bounds[1][1]-bounds[1][0],3),height_m=round(bounds[2][1]-bounds[2][0],3),part_pivots={kk:list(vv) for kk,vv in k.pivots.items() if kk!='Shell'},unity_materials=[q.stem for q in used.values()],bytes=f.stat().st_size)
    # Catalog as a workshop rather than a rack of disconnected proxies. All roots were exported at floor origin above.
    poses=[(-2.01,.60,0),(-.98,.60,0),(-.17,-.84,.01),(-1.50,.50,2.14),(.09,.67,0),(1.54,-.58,0),(1.13,.53,0),(.27,-.88,0),(-.70,-.83,0),(-.74,-.45,.94),(2.14,-.47,0),(2.56,.74,0)]
    for name,pos in zip(allobs,poses):allobs[name][0].location=pos
    allobs['B03_BladeDrawer'][0].location=(-.24,-1.58,0)
    allobs['B04_CableLadder'][0].rotation_euler.z=math.radians(90)
    allobs['B10_ValveManifold'][0].location=(.0,.62,1.44)
    # studio ground / overview camera as source-only datablocks
    mesh=bpy.data.meshes.new('StudioFloor');mesh.from_pydata([(-100,-100,-.01),(100,-100,-.01),(100,100,-.01),(-100,100,-.01)],[],[(0,1,2,3)])
    floor=bpy.data.objects.new('StudioFloor',mesh);scene.collection.objects.link(floor);mesh.materials.append(kit.mats[kit.coat])
    d=bpy.data.cameras.new('BasementCamera');cam=bpy.data.objects.new('BasementCamera',d);scene.collection.objects.link(cam);scene.camera=cam
    cam.location=(3.3,-9.6,3.54);d.type='ORTHO';d.ortho_scale=7.15;look(cam,(.22,-.02,1.12))
    lamp('Large overhead strip',(.2,-2.1,5.6),(1,.84,.69),690,5,(.2,0,.7))
    lamp('Cold uplink',(-4.2,-1.7,2.8),(.23,.66,1),410,2.5,(-1,0,1))
    lamp('Warm service practical',(3.7,-1.9,3.0),(1,.48,.21),340,2.5,(.8,.2,.9))
    lamp('Cable tray rim',(.0,3.0,3.5),(.30,.64,.79),510,3.5,(0,0,1))
    scene.world=bpy.data.worlds.new('BasementStudioWorld');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.19,.24,.31,1);scene.world.node_tree.nodes['Background'].inputs[1].default_value=.31
    scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True
    scene.render.resolution_x=1440;scene.render.resolution_y=824;scene.render.resolution_percentage=100
    scene.render.filepath=str(src/'Basement_Workshop.png');scene.render.image_settings.file_format='PNG'
    bpy.context.view_layer.update()
    bpy.data.libraries.write(str(src/'Basement_Workshop.blend'),{scene},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
    (src/'verified_models.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
    return sum(v['triangles'] for v in records.values())
try:
    result=main();print('BASEMENT COMPLETE:',result,'triangles in',len(modules.modules),'FBX files')
finally:
    bpy.context.window.scene=oldscene;sys.path.remove(str(src));sys.dont_write_bytecode=oldbyte
    for n,mod in oldmods.items():
        sys.modules.pop(n,None)
        if mod:sys.modules[n]=mod
