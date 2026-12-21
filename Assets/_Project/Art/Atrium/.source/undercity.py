"""Undercity battery exchange micro-story. Fictional, original geometry + artwork.
Run under Blender 5.1 -b --python-exit-code 1 --python this.py -- --preview <dir>.
"""
from pathlib import Path
import math, json, re, sys, numpy as np
from mathutils import Vector
import bpy
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import build as kit
R=kit.ROOT
PAL={
    "UC_BakedOchre":("#A76535",.48,.46),
    "UC_PaintedGraphite":("#384448",.54,.46),
    "UC_BrushedTin":("#A3A79C",.72,.38),
    "UC_CellGreen":("#5A7170",.39,.51),
}
def srgbcol(h):return [int(h[i:i+2],16)/255 for i in (1,3,5)]
def chip_texture():
    r=np.random.default_rng(77);n=1024
    Y,X=np.mgrid[0:n,0:n];F=np.pi*2/n
    def wave(angles):
        return sum(a*np.sin(F*(i*X+j*Y)+r.uniform(0,2*np.pi)) for i,j,a in angles)
    broad=wave([(2,1,.6),(5,-1,.49),(2,6,.41),(7,4,.34),(11,-1,.26)])
    mottled=wave([(23,33,.66),(73,-26,.34),(145,56,.21),(83,-128,.25),(187,104,.09)])
    speck=wave([(167,61,.64),(286,-108,.23),(295,213,.13),(386,297,.09)])
    grit=r.normal(0,.35,(n,n))
    oxid=np.clip((.47*broad+.57*mottled+.16*speck-.73)*1.95,0,1)
    streaks=np.clip((wave([(170,2,.56),(93,4,.38),(221,23,.22)])-.75)*.6,0,.7)
    v=222+12*broad+4*mottled+2.6*grit-71*oxid-30*streaks
    # Warm grain on rust with otherwise neutral tint, no scan data.
    image=np.stack([v+7*oxid,v-4*oxid,v-11*oxid],axis=-1)
    kit.PNG(R/'UndercityWear.png',np.asarray(np.clip(image,0,255),dtype='uint8'))
    kit.texmeta('UndercityWear.png');kit.texmeta('UndercitySign.png','atlas')
def make():
    kit.make_materials()
    wear=bpy.data.images.load(str(R/'UndercityWear.png'),check_existing=True)
    atlas=bpy.data.images.load(str(R/'UndercitySign.png'),check_existing=True)
    for name in (*PAL,'UC_Sign'):
        label=name=='UC_Sign'
        m=bpy.data.materials.new(name);m.use_nodes=True;kit.MAT[name]=m
        nodes=m.node_tree.nodes;links=m.node_tree.links
        p=nodes.get('Principled BSDF')
        h,metal,rough=PAL.get(name,('#FFFFFF',.07,.42))
        p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
        t=nodes.new('ShaderNodeTexImage');t.image=atlas if label else wear
        if label:
            links.new(t.outputs['Color'],p.inputs['Base Color'])
            links.new(t.outputs['Color'],p.inputs['Emission Color'])
            p.inputs['Emission Strength'].default_value=.13
        else:
            c=(*kit.srgb(h),1)
            tint=nodes.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=1;tint.inputs[1].default_value=c
            links.new(t.outputs['Color'],tint.inputs[2]);links.new(tint.outputs[0],p.inputs['Base Color'])
            bump=nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.16;bump.inputs['Distance'].default_value=.008
            links.new(t.outputs['Color'],bump.inputs['Height']);links.new(bump.outputs['Normal'],p.inputs['Normal'])
        source='AT_Display' if label else 'AT_Graphite'
        mat=(R/(source+'.mat')).read_text(encoding='utf-8')
        mat=mat.replace('m_Name: '+source,'m_Name: '+name)
        mat=mat.replace(kit.uid(('AtriumDisplay' if label else 'AtriumBrushed')+'.png'),kit.uid(('UndercitySign' if label else 'UndercityWear')+'.png'))
        if label:
            mat=re.sub(r'(- _EmissionColor: )\{.*?\}',r'\g<1>{r: 0.13, g: 0.13, b: 0.13, a: 1}',mat)
            mat=re.sub(r'(- _Smoothness: )[^\r\n]+',r'\g<1>0.35',mat)
        else:
            rgba='{r: %.4f, g: %.4f, b: %.4f, a: 1}' % tuple(srgbcol(h))
            for k in ('_BaseColor','_Color'):mat=re.sub(r'(- '+k+r': )\{.*?\}',r'\g<1>'+rgba,mat)
            for k,v in (('_Metallic',metal),('_Smoothness',1-rough),('_BumpScale',.36)):
                mat=re.sub(r'(- '+k+': )[^\r\n]+',r'\g<1>'+str(v),mat)
        path=R/(name+'.mat');path.write_text(mat,encoding='utf-8')
        kit.meta(path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
O='UC_BakedOchre';D='UC_PaintedGraphite';T='UC_BrushedTin';G='UC_CellGreen';C='AT_Carbon';A='AT_Amber';B='AT_Cyan';U='UC_Sign'
quad,tube=kit.quad,kit.tube
def box(name,loc,dimensions,mat,bevel_size=.012,rx=0,ry=0,rz=0):
    ob=kit.box(name,loc,dimensions,mat,0,rx,ry,rz)
    limit=min(dimensions)
    if bevel_size>0 and limit>.018:
        kit.bevel(ob,min(bevel_size,limit*.29),2 if limit>.085 and max(dimensions)>.54 else 1)
    return ob
def ridge(name, at, size, material):return box(name,at,size,material,.006)
def striped_step(x,y,z):
    ridge('Wear plate',(x,y,z),(.68,.154,.032),T)
    for k in range(6):
        ridge('Boot grip',(x+(k-2.5)*.084,y-.015,z+.018),(.057,.118,.008),C)
def case(x,z,d,serial=False,ochre=False):
    box('Chassis - field cell',(x,d,z),(.294,.393,.276),G if not ochre else O,.027)
    box('Isolated wear sleeve',(x,d-.170,z),(.285,.051,.260),D,.016)
    ridge('Grip into casing',(x,d-.214,z+.056),(.168,.026,.067),C)
    tube('Recessed carry handle',[(x-.065,d-.214,z+.055),(x-.065,d-.239,z+.066),(x-.051,d-.252,z+.077),
              (x+.051,d-.252,z+.077),(x+.065,d-.239,z+.066),(x+.065,d-.214,z+.055)],.016,T,8)
    ridge('Cell level light',(x+.092,d-.199,z-.031),(.027,.015,.075),B if not ochre else A)
    if serial:
        quad('Reconditioned stencil',.183,.045,(x-.026,d-.202,z-.068),U,(8,739,1010,1009))
def build():
    box('Lower stand foot',(0,.014,.067),(2.245,.824,.134),D,.028)
    box('Reclaimed base sill',(0,-.013,.152),(2.161,.741,.064),T,.014)
    for x in (-.98,.958):box('Welded column',(x,.015,1.105),(.188,.68,1.957),O,.029)
    box('Rear enclosure',(0,.313,1.112),(1.858,.104,1.951),D,.025)
    box('Middle jamb',(-.045,-.020,1.162),(.119,.579,1.74),D,.020)
    box('Top splash hood',(0,.027,2.214),(2.23,.816,.091),D,.025)
    box('Sign panel old chassis',(0,-.338,2.041),(2.08,.184,.259),O,.025)
    quad('Trade name & cooperative seal',1.954,.230,(0,-.435,2.041),U,(2,5,1021,245))
    ridge('Warm hood locator',(0,-.385,1.893),(1.943,.035,.021),A)
    for x in (-1.015,.973):
        for z in (.260,1.811):
            ridge('Flange trim',(x,-.348,z),(.115,.058,.103),T)
    # Tall framed storage gallery with three shelf ports and a partially empty face.
    for z in (.362,.809,1.255,1.702):
        box('Dock rail',(-.506,-.045,z),(.848,.521,.060),T,.011)
        ridge('Recessed rail face',(-.506,-.319,z-.013),(.817,.036,.034),D)
    box('Rack recess',(-.506,.250,1.072),(.856,.041,1.435),C,.007)
    for x in (-.693,-.314):
        for z in (.475,.925,1.375):
            ridge('Cell stop',(x,.119,z),(.305,.033,.184),D)
    for x,z,d,serial,ochre in [(-.692,.549,-.103,True,False),(-.311,.548,-.080,True,True),
                               (-.309,1.001,-.059,True,False),(-.695,1.442,-.111,True,False)]:
        case(x,z,d,serial,ochre)
    for z in (.763,1.21,1.656):
        for k in range(3):ridge('Bay occupancy lamp',(-.214+k*.037,-.328,z),(.018,.014,.016),(B,A,B)[k])
    striped_step(-.513,-.334,.209)
    # Right service opening: hinged collection tray, rolling shutters and counter monitor.
    box('Shutter back panel',(.479,.212,1.09),(.861,.132,1.421),D,.015)
    box('Return mouth shadow',(.493,.126,1.005),(.728,.079,.436),C,.015)
    for x in (.094,.868):box('Door U channel',(x,-.073,1.087),(.061,.406,1.527),T,.009)
    for k in range(6):
        z=1.770-k*.061
        box('Pressed shutter lamella',(.485,-.101,z),(.749,.157,.052),D,.008)
    box('Receipt fascia',(.486,-.195,1.313),(.727,.123,.192),D,.015)
    ridge('Receipt / latch slit',(.478,-.262,1.311),(.432,.018,.022),C)
    ridge('Service ready',(.759,-.264,1.314),(.059,.017,.024),A)
    box('Sloped return lip',(.486,-.246,.794),(.726,.285,.063),T,.016,rx=-8)
    box('Battered operation plate',(.485,-.198,.476),(.704,.183,.514),O,.020)
    quad('Swap instructions',.618,.392,(.485,-.296,.474),U,(394,282,1016,700))
    for k in range(4):ridge('Shelf edge clip',(.487+(k-1.5)*.154,-.346,.213),(.111,.145,.024),D)
    # Retrofit external feed, conduit and loop silhouette outside the gameplay hand path.
    for off,m in ((0,C),(.055,O)):
        xyz=[(1.026+off,.199,1.915),(1.039+off,.199,1.675),(1.034+off,.184,1.366),
             (1.025+off,.154,1.129),(1.008+off,.141,.931),(1.006+off,.100,.699),(1.011+off,-.055,.549),
             (1.026+off,-.208,.448),(1.004+off,-.284,.419),(.948+off,-.311,.483)]
        tube('Wire loom / recycled jacket',xyz,.025 if off else .034,m,10)
    for z in (.693,1.177,1.722):ridge('Conduit keeper',(1.043,.180,z),(.123,.092,.057),T)
    # Small side access section for in-world inspection; graphic only, not a gameplay promise.
    side=quad('Side serial',.172,.191,(-1.082,.041,.533),U,(17,282,350,706),rz=-90)
    for z in (.50,.565,.63,.695):
        box('Side vent louver',(-1.071,.074,z+.657),(.031,.37,.025),T,.008)
def model():
    label='UndercityBatterySwap'
    kit.clear()
    build()
    meshes=kit.group_meshes(label)
    mats={s.material.name for o in meshes for s in o.material_slots}
    for o in meshes:o.data.calc_loop_triangles()
    pts=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
    dim=[round(max(p[i] for p in pts)-min(p[i] for p in pts),4) for i in range(3)]
    tri=sum(len(o.data.loop_triangles) for o in meshes)
    assert tri<8000,tri
    assert min(p[2] for p in pts)>-.002
    assert all(o.data.uv_layers.active for o in meshes)
    bpy.ops.export_scene.fbx(filepath=str(R/(label+'.fbx')),use_selection=False,global_scale=1,
            apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
            bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='AUTO')
    kit.fbx_meta(label,mats)
    out={'size_x_depth_z_m':dim,'triangles':tri,'materials':sorted(mats),'pivot':'ground center','forward':'Blender -Y'}
    (R/'.source'/'undercity-report.json').write_text(json.dumps(out,indent=2),encoding='utf-8')
    print('UNDERCITY FBX QA',json.dumps(out))
def preview(folder):
    kit.clear()
    p=R/'UndercityBatterySwap.fbx'
    bpy.ops.import_scene.fbx(filepath=str(p),use_image_search=False)
    for o in bpy.context.scene.objects:
        if o.type=='MESH':
            for slot in o.material_slots:slot.material=kit.MAT[slot.material.name.split('.')[0]]
    stage=bpy.data.materials.new('Cool studio ground')
    stage.diffuse_color=(.030,.043,.049,1)
    stage.use_nodes=True
    p=stage.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(.03,.044,.049,1);p.inputs['Roughness'].default_value=.44
    box('Studio ground / not exported',(0,0,-.08),(300,300,.16),stage,0)
    s=bpy.context.scene
    s.world=bpy.data.worlds.new('Workshop ambient');s.world.use_nodes=True
    p=s.world.node_tree.nodes.get('Background');p.inputs[0].default_value=(.17,.23,.26,1);p.inputs[1].default_value=.46
    kit.view((3.41,-6.76,3.54),(0,-.043,1.10),66)
    kit.lighting('Amber shade',(1.3,-2.61,4.1),610,(1,.72,.44),3.7,(0,0,1.31))
    kit.lighting('Receipts',(-3.5,-1.34,3.1),430,(.52,.83,1),2.65,(0,0,1.1))
    kit.lighting('Silhouette',(1.14,1.7,3.38),730,(.71,.89,1),2.2,(0,0,1.4))
    kit.lighting('Under hood',(0,-3.6,1.9),106,(1,.88,.71),2.5,(0,0,1.04))
    s.render.engine='CYCLES';s.cycles.samples=16;s.cycles.use_denoising=True;s.cycles.max_bounces=4
    s.render.resolution_x=1440;s.render.resolution_y=1184;s.render.resolution_percentage=100
    s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
    folder.mkdir(exist_ok=True,parents=True)
    s.render.filepath=str(folder/'04_Undercity_Battery_Swap.png')
    bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    chip_texture()
    make()
    model()
    if '--preview' in args:preview(Path(args[args.index('--preview')+1]))

