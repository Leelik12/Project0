"""Original procedural Atrium kit; use from Blender 5.1 background.
Generate atlas first: powershell -File .source/atlas.ps1 -Out "$(Get-Location)/AtriumDisplay.png"
Then run: blender -b --factory-startup --python-exit-code 1 --python .source/build.py -- [--render <review dir>]
Coordinates: Blender X width, Y depth and front -Y; Unity X width, Y up. Ground-centered pivots.
"""
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi,radians
import bpy, json, os, numpy as np, struct, zlib, binascii, uuid, sys
ROOT=Path(__file__).resolve().parents[1]
AXES=('-Z','Y')
PAL={
 "AT_Graphite":("#35444B",.64,.42,"opaque"),
 "AT_Alloy":("#A4ADA7",.74,.35,"opaque"),
 "AT_Shell":("#697E7C",.52,.40,"opaque"),
 "AT_Carbon":("#172226",.12,.64,"opaque"),
 "AT_Cyan":("#77DFDC",.20,.32,"emit"),
 "AT_Amber":("#E5AD70",.18,.38,"emit"),
 "AT_Glass":("#76B2BF",.03,.22,"glass"),
 "AT_Display":("#FFFFFF",.08,.42,"display"),
}
MAT={}
MESHES={}
IMAGE=None
rng=np.random.default_rng(763698)
NS=uuid.UUID('b8733d50-b0eb-4bc0-aa25-7f6d1bc240a7')

def uid(name):return uuid.uuid5(NS,name).hex
def meta(path,contents):
    p=Path(str(path)+'.meta')
    p.write_text("fileFormatVersion: 2\nguid: "+uid(path.name)+"\n"+"\n".join(line.rstrip() for line in contents.splitlines())+"\n",encoding='utf-8')
def PNG(path,img):
    h,w,c=img.shape
    def cc(t,b):return struct.pack('!I',len(b))+t+b+struct.pack('!I',binascii.crc32(t+b)&0xffffffff)
    buf=b"".join(b'\x00'+row.tobytes() for row in img)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+cc(b'IHDR',struct.pack('!IIBBBBB',w,h,8,2,0,0,0))+cc(b'IDAT',zlib.compress(buf,8))+cc(b'IEND',b''))
def srgb(h):
    c=[int(h[i:i+2],16)/255 for i in (1,3,5)]
    return [x/12.92 if x<.04045 else ((x+.055)/1.055)**2.4 for x in c]
def texmeta(name,mode='color'):
    meta(ROOT/name,f"""TextureImporter:
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {0 if mode=='normal' else 1}
  isReadable: 0
  textureType: {1 if mode=='normal' else 0}
  textureShape: 1
  textureFormat: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 4
    mipBias: 0
    wrapU: {1 if mode=='atlas' else 0}
    wrapV: {1 if mode=='atlas' else 0}
    wrapW: 0
  maxTextureSize: 1024
  compressionQuality: 60
  alphaSource: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: Android
    maxTextureSize: 1024
    resizeAlgorithm: 0
    textureFormat: 50
    textureCompression: 1
    compressionQuality: 60
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
""")
def prep_textures():
    size=512
    a=rng.normal(0,1,(size,size))
    a=np.mean([np.roll(a,k,axis=1) for k in range(-9,10)],axis=0)
    long=rng.normal(0,1,size).repeat(size).reshape((size,size))
    x,y=np.meshgrid(np.linspace(0,2*pi,size,endpoint=False),np.linspace(0,2*pi,size,endpoint=False))
    height=a*.22+long*.018+.025*np.sin(7*x+3*y)+.015*np.cos(13*y)
    b=np.clip(217+45*height,197,236).astype('uint8')
    PNG(ROOT/'AtriumBrushed.png',np.repeat(b[...,None],3,axis=-1))
    u=np.roll(height,1,1)-np.roll(height,-1,1)
    v=np.roll(height,-1,0)-np.roll(height,1,0)
    norm=np.stack([u*.33,v*.33,np.ones_like(u)],axis=-1)
    norm/=np.linalg.norm(norm,axis=-1)[...,None]
    PNG(ROOT/'AtriumBrushedNormal.png',np.asarray(np.clip((norm*.5+.5)*255,0,255),dtype='uint8'))
    texmeta('AtriumBrushed.png')
    texmeta('AtriumBrushedNormal.png','normal')
    texmeta('AtriumDisplay.png','atlas')

def make_materials():
    tb=bpy.data.images.load(str(ROOT/'AtriumBrushed.png'),check_existing=True)
    tb.colorspace_settings.name='sRGB'
    tn=bpy.data.images.load(str(ROOT/'AtriumBrushedNormal.png'),check_existing=True)
    tn.colorspace_settings.name='Non-Color'
    ui=bpy.data.images.load(str(ROOT/'AtriumDisplay.png'),check_existing=True)
    for key,(h,m,r,role) in PAL.items():
        col=srgb(h)
        mat=MAT[key]=bpy.data.materials.new(key)
        mat.diffuse_color=(*col,1)
        mat.use_nodes=True
        nodes=mat.node_tree.nodes
        links=mat.node_tree.links
        p=nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value=(*col,1)
        p.inputs['Metallic'].default_value=m
        p.inputs['Roughness'].default_value=r
        if role=='opaque':
            dust=nodes.new('ShaderNodeTexImage');dust.image=tb
            mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.85
            mix.inputs[1].default_value=(*col,1);links.new(dust.outputs['Color'],mix.inputs[2])
            links.new(mix.outputs[0],p.inputs['Base Color'])
            n=nodes.new('ShaderNodeTexImage');n.image=tn
            bump=nodes.new('ShaderNodeNormalMap');bump.inputs['Strength'].default_value=.19
            links.new(n.outputs['Color'],bump.inputs['Color']);links.new(bump.outputs['Normal'],p.inputs['Normal'])
        elif role=='display':
            scan=nodes.new('ShaderNodeTexImage');scan.image=ui
            links.new(scan.outputs['Color'],p.inputs['Base Color'])
            links.new(scan.outputs['Color'],p.inputs['Emission Color'])
            p.inputs['Emission Strength'].default_value=.72
        elif role=='emit':
            p.inputs['Emission Color'].default_value=(*col,1);p.inputs['Emission Strength'].default_value=1.28
        elif role=='glass':
            m_mix=nodes.new('ShaderNodeMixShader')
            p.inputs['Coat Weight'].default_value=.35
            m_mix.inputs[0].default_value=.19
            t=nodes.new('ShaderNodeBsdfTransparent')
            t.inputs[0].default_value=(.85,.94,.97,1)
            links.new(t.outputs[0],m_mix.inputs[1]);links.new(p.outputs[0],m_mix.inputs[2])
            links.new(m_mix.outputs[0],nodes.get('Material Output').inputs[0])
            mat.surface_render_method='DITHERED'

def assign(o,mat,name):
    o.name=name
    o.data.materials.append(MAT[mat] if isinstance(mat,str) else mat)
    return o
def active(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=o;o.select_set(True)
def bevel(o,amt=.012,segments=2):
    if amt<=0:return
    q=o.modifiers.new('Machined edges','BEVEL');q.width=amt;q.segments=segments;q.affect='EDGES'
    bpy.ops.object.modifier_apply(modifier=q.name)
    for poly in o.data.polygons:poly.use_smooth=True
    v=o.modifiers.new('Weighted normals','WEIGHTED_NORMAL');v.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=v.name)
def box(name,loc,dimensions,mat,bevel_size=.012,rx=0,ry=0,rz=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.scale=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bevel(o,bevel_size)
    o.rotation_euler=(radians(rx),radians(ry),radians(rz))
    return assign(o,mat,name)
def cylinder(name,loc,rad,depth,mat,segments=24,rounding=.01):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=rad,depth=depth,location=loc)
    o=bpy.context.object;bevel(o,rounding);return assign(o,mat,name)
def mesh(name,verts,faces,mat,uv_lookup=None):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);assign(o,mat,name)
    u=m.uv_layers.new(name='UVMap')
    for poly in m.polygons:
        for i in poly.loop_indices:
            vi=m.loops[i].vertex_index
            p=m.vertices[vi].co
            u.data[i].uv=uv_lookup(vi,poly.index) if uv_lookup else ((p.x+.27*p.y)*.5,p.z*.5+.21*p.y)
    return o
def quad(name,width,height,loc,mat,rect=None,rx=0,rz=0):
    if rect:
        x0,y0,x1,y1=rect; uv=((x0/1024,1-y1/1024),(x1/1024,1-y1/1024),(x1/1024,1-y0/1024),(x0/1024,1-y0/1024))
    else:uv=((0,0),(1,0),(1,1),(0,1))
    o=mesh(name,[(-width/2,0,-height/2),(width/2,0,-height/2),(width/2,0,height/2),(-width/2,0,height/2)],[(0,1,2,3)],mat,lambda vi,fi:uv[vi])
    o.location=loc;o.rotation_euler=(radians(rx),0,radians(rz));return o
def radial(name,levels,mat,segments=32,phase=0):
    # Lathed profiles build real seams, shadow lines and curvature instead of flat cuboids.
    vs=[(r*cos(t*2*pi/segments+phase),r*sin(t*2*pi/segments+phase),z) for z,r in levels for t in range(segments)]
    fs=[(j*segments+i,j*segments+(i+1)%segments,(j+1)*segments+(i+1)%segments,(j+1)*segments+i) for j in range(len(levels)-1) for i in range(segments)]
    fs.extend([tuple(reversed(range(segments))),tuple(range((len(levels)-1)*segments,len(levels)*segments))])
    o=mesh(name,vs,fs,mat)
    for p in o.data.polygons:p.use_smooth=p.index<len(fs)-2
    # Tile the finish around the surface and avoid a visible seam.
    for p in o.data.polygons[:-2]:
        band,i=divmod(p.index,segments)
        for k,li in enumerate(p.loop_indices):o.data.uv_layers[0].data[li].uv=((i+int(k in (1,2)))/segments,levels[band+int(k>=2)][0]*.75)
    return o
def tube(name,points,r,mat,segs=8,oval=1):
    vs=[]
    for i,raw in enumerate(points):
        v=Vector(raw);d=(Vector(points[min(i+1,len(points)-1)])-Vector(points[max(i-1,0)])).normalized()
        a=d.cross(Vector((0,0,1)))
        if a.length<.05:a=d.cross(Vector((0,1,0)))
        a.normalize();b=d.cross(a)
        for k in range(segs):vs.append(v+r*(a*cos(2*pi*k/segs)+oval*b*sin(2*pi*k/segs)))
    fs=[(i*segs+k,i*segs+(k+1)%segs,(i+1)*segs+(k+1)%segs,(i+1)*segs+k) for i in range(len(points)-1) for k in range(segs)]
    fs.extend([tuple(reversed(range(segs))),tuple(range((len(points)-1)*segs,len(points)*segs))])
    o=mesh(name,vs,fs,mat)
    for p in o.data.polygons:p.use_smooth=p.index<len(fs)-2
    return o
def octplate(name,z,r,depth,material):
    levels=[(z-depth/2,r-.018),(z-depth/2+.011,r),(z+depth/2-.011,r),(z+depth/2,r-.018)]
    return radial(name,levels,material,12,pi/12)


def signal():
    octplate('Anchor / powder coated',.075,.44,.150,'AT_Graphite')
    octplate('Recessed inlet',.184,.375,.084,'AT_Carbon')
    octplate('Raw alloy crown',.260,.415,.088,'AT_Alloy')
    octplate('Signal base led',.308,.337,.018,'AT_Cyan')
    octplate('Signal plinth top',.349,.335,.064,'AT_Graphite')
    box('ID holder',(0,-.385,.245),(.45,.124,.13),'AT_Graphite',.017,rx=-8)
    quad('ID plaque',.414,.108,(0,-.451,.245),'AT_Display',(12,772,1012,1016),rx=-8)
    radial('Black structural mast',[(.36,.094),(.54,.117),(.63,.119),(.69,.091),(.711,.057),(2.67,.054),(2.72,.085),(2.77,.104),(2.89,.102),(2.96,.079)],'AT_Graphite',24)
    radial('Lower fiber ferrule',[(.686,.093),(.701,.104),(.723,.102)],'AT_Alloy',24)
    radial('Inner frosted fiber',[(.723,.079),(.82,.09),(2.14,.083),(2.677,.072)],'AT_Cyan',24)
    radial('Upper fiber ferrule',[(2.677,.089),(2.696,.094),(2.716,.095)],'AT_Alloy',24)
    # Static double gyre: sculptural twisted metal ribbons with shorter inset light runs, no motor or dynamic lights.
    for j in range(2):
        def spine(z):
            t=(z-.62)/2.32;a=(1.03*t+.50*j)*2*pi
            r=.219+.134*sin(pi*t)**.76 if 0<=t<=1 else .219
            return (r*cos(a),r*sin(a),z)
        tube('Swept alloy blade', [spine(.62+i*2.32/42) for i in range(43)], .081,'AT_Alloy',8,.28)
        for k in range(3):
            start=.78+.68*k
            points=[(x*1.10,y*1.10,z+.003) for x,y,z in (spine(start+i*.50/13) for i in range(14))]
            tube('Inlaid glow',points,.013,'AT_Cyan' if (j+k)%3 else 'AT_Amber',6,.66)
        for z in (.72,1.3,1.99,2.77):
            x,y,z=spine(z)
            nodes=[(x*t,y*t,z-.07*(1-t)) for t in (0.27,.6,1)]
            tube('Radial spar',nodes,.020,'AT_Shell',8)
    radial('Cap tapered assembly',[(2.91,.083),(2.96,.113),(3.06,.107),(3.092,.075),(3.145,.052)],'AT_Alloy',24)
    radial('Status ring',[(3.05,.11),(3.069,.103)],'AT_Amber',24)

def gallery():
    box('Anchor sill',(0,0,.066),(3.2,.274,.132),'AT_Graphite',.015)
    box('Floating stone kick plate',(0,0,.167),(3.13,.18,.116),'AT_Carbon',.006)
    box('Tall inner rail',(0,0,.281),(3.14,.205,.121),'AT_Alloy',.010)
    box('Lintel',(0,0,3.396),(3.2,.278,.208),'AT_Graphite',.019)
    box('Inset curtain track',(0,.048,3.236),(3.10,.111,.134),'AT_Carbon',.006)
    for x in (-1.554,-.517,.517,1.554):
        box('Structural mullion',(x,0,1.789),(.086,.184,3.11),'AT_Graphite',.008)
        box('Brushed pressure cap',(x,-.100,1.789),(.046,.032,3.11),'AT_Alloy',.005)
        box('Pinned support shoe',(x,0,.330),(.099,.211,.144),'AT_Shell',.009)
        for sign in (-1,1):
            box('Lintel end slot',(x,sign*.134,3.38),(.053,.015,.083),'AT_Cyan',.005)
    for center in (-1.035,0,1.035):
        quad('Clear laminated glazing',.958,2.781,(center,.014,1.776),'AT_Glass')
        box('Wide mid transom',(center,-.019,1.250),(.957,.094,.069),'AT_Graphite',.009)
        for z in (.396,3.108):box('Gloss gasket',(center,0,z),(.973,.084,.043),'AT_Carbon',.006)
        for z in (.421,3.085):box('Edge brass flush trim',(center,-.057,z),(.955,.019,.016),'AT_Alloy',.003)
    box('Linear locator',(0,-.141,3.445),(3.01,.016,.015),'AT_Cyan',.003)
    box('Inverse locator',(0,.141,.083),(3.01,.012,.014),'AT_Amber',.003)

def kiosk():
    box('Floor shoe',(0,0,.059),(1.472,.682,.118),'AT_Graphite',.040)
    box('Beveled insert',(0,0,.140),(1.395,.600,.082),'AT_Alloy',.021)
    box('Service enclosure',(0,0,.755),(1.18,.49,1.23),'AT_Graphite',.055)
    box('Tapered shell watch',(0,0,1.561),(1.420,.486,1.01),'AT_Shell',.044)
    for x in (-.613,.613):
        box('Bumper',(x,0,.665),(.108,.48,1.006),'AT_Carbon',.033)
        box('Pilot light edge',(x,-.244,.654),(.042,.025,.938),'AT_Cyan' if x<0 else 'AT_Amber',.008)
    for sign in (-1,1):
        rotation=0 if sign==-1 else 180
        box('Tilted bezel',(0,sign*.293,1.60),(1.257,.084,.901),'AT_Graphite',.031,rx=-9,rz=rotation)
        quad('Directory display',1.089,.806,(0,sign*.337,1.60),'AT_Display',(8,5,619,743),rx=-9,rz=rotation)
        box('Acoustic grille pocket',(0,sign*.256,.963),(.583,.049,.043),'AT_Carbon',.006)
        for i in range(7):
            box('Quiet vent',(i*.066-.198,sign*.255,.319),(.031,.029,.121),'AT_Alloy',.008)
        box('Badge rail',(0,sign*.246,.498),(.537,.033,.068),'AT_Carbon',.017)
        box('Idle indicator',(.178*sign,sign*.267,.497),(.115,.007,.012),'AT_Amber' if sign==1 else 'AT_Cyan',.003)
    box('Lid panel',(0,0,2.082),(1.395,.496,.046),'AT_Alloy',.019)
    box('Top status slit',(0,-.201,2.108),(.815,.044,.008),'AT_Cyan',.003)

def wayfinder():
    box('Ground plate',(0,0,.052),(.63,.422,.104),'AT_Graphite',.033)
    box('Inset foot',(0,0,.133),(.530,.331,.074),'AT_Alloy',.019)
    box('Spine',(0,0,1.149),(.537,.273,2.015),'AT_Graphite',.038)
    box('Sculpted crown',(0,0,2.176),(.555,.291,.097),'AT_Shell',.026)
    for sign in (-1,1):
        rotation=0 if sign==-1 else 180
        box('Sign bezel',(0,sign*.147,1.263),(.470,.034,1.652),'AT_Carbon',.012)
        quad('Directional glass',.416,1.578,(0,sign*.169,1.263),'AT_Display',(647,8,1015,745),rz=rotation)
        box('Warm locator',(-sign*.238,sign*.149,.85),(.019,.028,1.18),'AT_Amber',.006)
        box('Cool locator',(sign*.228,sign*.149,1.626),(.016,.029,.88),'AT_Cyan',.005)
    box('Cast anodized strip',(0,0,2.231),(.504,.236,.012),'AT_Alloy',.004)

def group_meshes(label):
    src=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert src
    # Merge opaque geometry into one mesh; glass remains its own renderer across all three panels.
    merged=[]
    groups=[(group,[o for o in src if (o.data.materials[0].name=='AT_Glass')==(group=='Glazing')]) for group in ('Shell','Glazing')]
    for group,batch in groups:
        if not batch:continue
        bpy.ops.object.select_all(action='DESELECT')
        for o in batch:o.select_set(True)
        bpy.context.view_layer.objects.active=batch[0]
        if len(batch)>1:bpy.ops.object.join()
        ob=bpy.context.object
        ob.name=label if len(batch)==len(src) else label+'_'+group
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        for p in ob.data.polygons:p.material_index=int(p.material_index)
        merged.append(ob)
    return merged


def fbx_meta(label,keys):
    path=ROOT/(label+'.fbx')
    project=ROOT.parents[3]
    base=project/'Assets/Samples/XR Interaction Toolkit/3.1.1/Starter Assets/DemoSceneAssets/Models/Primitive_Blaster.fbx.meta'
    template=base.read_text(encoding='utf-8-sig')
    entries='\n'.join(f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {key}
    second: {{fileID: 2100000, guid: {uid(key+'.mat')}, type: 2}}""" for key in sorted(keys))
    tail=template.split('  materials:',1)[1]
    tail=tail.replace('    importBlendShapes: 1','    importBlendShapes: 0').replace('    importCameras: 1','    importCameras: 0').replace('    importLights: 1','    importLights: 0')
    tail=tail.replace('    generateSecondaryUV: 0','    generateSecondaryUV: 1').replace('  importAnimation: 1','  importAnimation: 0').replace('  animationType: 2','  animationType: 0')
    meta(path,'ModelImporter:\n  serializedVersion: 21300\n  internalIDToNameTable: []\n  externalObjects:\n'+entries+'\n  materials:'+tail)
def mat_yaml():
    for key,(h,m,r,role) in PAL.items():
        path=ROOT/(key+'.mat')
        glass=role=='glass';em=role in ('emit','display');textured=role=='opaque'
        base=uid('AtriumDisplay.png') if role=='display' else uid('AtriumBrushed.png') if textured else None
        bump=uid('AtriumBrushedNormal.png') if textured else None
        tex=[]
        for k,g in (('_BaseMap',base),('_MainTex',base),('_BumpMap',bump),('_EmissionMap',base if role=='display' else None)):
            ref=f'fileID: 2800000, guid: {g}, type: 3' if g else 'fileID: 0'
            tex.append(f'    - {k}:\n        m_Texture: {{{ref}}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}')
        keywords=['_NORMALMAP'] if textured else ['_EMISSION'] if em else ['_SURFACE_TYPE_TRANSPARENT'] if glass else []
        ktxt='\n  m_ValidKeywords: []' if not keywords else '\n  m_ValidKeywords:\n  - '+'\n  - '.join(keywords)
        col=[int(h[i:i+2],16)/255 for i in (1,3,5)]
        def rgba(c,a=1):return '{r: '+f'{c[0]:.6f}, g: {c[1]:.6f}, b: {c[2]:.6f}, a: {a}'+'}'
        floats={
            '_BaseColorMap_ST':1,'_Metallic':m,'_Smoothness':1-r,'_BumpScale':.19 if textured else 1,
            '_Surface':int(glass),'_AlphaClip':0,'_Blend':0,'_BlendModePreserveSpecular':0,'_QueueOffset':0,
            '_Cull':0 if glass else 2,'_SrcBlend':5 if glass else 1,'_DstBlend':10 if glass else 0,
            '_SrcBlendAlpha':1,'_DstBlendAlpha':10 if glass else 0,'_ZWrite':0 if glass else 1,
            '_AlphaToMask':0,'_ReceiveShadows':0 if glass else 1,'_SpecularHighlights':1,'_EnvironmentReflections':1,
            '_WorkflowMode':1,'_Cutoff':.5,'_CastShadows':0 if glass else 1
        }
        ftxt='\n'.join(f'    - {k}: {v}' for k,v in floats.items())
        etuple=[x*(1.16 if role=='emit' else .52) for x in col] if em else [0]*3
        t='Transparent' if glass else 'Opaque'
        path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {key}
  m_Shader: {{fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0{ktxt}
  m_InvalidKeywords: []
  m_LightmapFlags: {2 if em else 4}
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: {int(glass)}
  m_CustomRenderQueue: {3000 if glass else -1}
  stringTagMap:
    RenderType: {t}
  disabledShaderPasses:
  - MOTIONVECTORS
{('  - ShadowCaster'+chr(10)) if glass else ''}  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
{chr(10).join(tex)}
    m_Ints: []
    m_Floats:
{ftxt}
    m_Colors:
    - _BaseColor: {rgba(col,.17 if glass else 1)}
    - _Color: {rgba(col,.17 if glass else 1)}
    - _EmissionColor: {rgba(etuple)}
  m_BuildTextureStacks: []
""",encoding='utf-8')
        meta(path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

BUILDERS=[('AtriumSignalSpire',signal),('AtriumGalleryBay',gallery),('AtriumInfoKiosk',kiosk),('AtriumWayfinder',wayfinder)]
def clear():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def models(only=None):
    report=json.loads((ROOT/'.source'/'report.json').read_text(encoding='utf-8')) if only else {}
    for label,builder in BUILDERS:
        if only and label not in only:continue
        clear()
        builder()
        merged=group_meshes(label)
        keys=set(slot.material.name for o in merged for slot in o.material_slots)
        for o in merged:o.data.calc_loop_triangles()
        points=[o.matrix_world@v.co for o in merged for v in o.data.vertices]
        dims=[round(max(p[i] for p in points)-min(p[i] for p in points),3) for i in range(3)]
        assert min(p[2] for p in points)>-.001,(label,dims)
        assert all(o.data.uv_layers.active for o in merged)
        assert sum(len(o.data.loop_triangles) for o in merged)<8000
        path=ROOT/(label+'.fbx')
        bpy.ops.export_scene.fbx(filepath=str(path),use_selection=False,global_scale=1.0,apply_unit_scale=True,
             apply_scale_options='FBX_SCALE_UNITS',axis_forward=AXES[0],axis_up=AXES[1],bake_anim=False,
             object_types={'MESH'},use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='AUTO')
        fbx_meta(label,keys)
        report[label]={'size_x_depth_z_m':dims,
                      'triangles':sum(len(o.data.loop_triangles) for o in merged),
                      'drawMaterialSlots':sum(len(o.material_slots) for o in merged),
                      'materials':sorted(keys),'bytes':path.stat().st_size}
    print('ATRIUM MODEL QA',json.dumps(report))
    (ROOT/'.source'/'report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')

def lighting(name,at,watts,color,size,target):
    data=bpy.data.lights.new(name,'AREA');data.energy=watts;data.color=color;data.size=size
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=at;obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
def view(at,target,lens):
    data=bpy.data.cameras.new('Review')
    obj=bpy.data.objects.new('Review',data);bpy.context.collection.objects.link(obj)
    obj.location=at;obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    data.lens=lens;bpy.context.scene.camera=obj
def render(out,only=None):
    out.mkdir(exist_ok=True,parents=True)
    s=bpy.context.scene
    s.world=bpy.data.worlds.new('Studio environment');s.world.use_nodes=True
    background=s.world.node_tree.nodes.get('Background');background.inputs[0].default_value=(.24,.32,.39,1);background.inputs[1].default_value=.31
    s.render.engine='CYCLES';s.cycles.samples=20;s.cycles.use_denoising=True
    s.cycles.max_bounces=4;s.cycles.transparent_max_bounces=4
    s.render.resolution_x=1440;s.render.resolution_y=1184;s.render.resolution_percentage=100
    s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
    s.render.image_settings.file_format='PNG'
    stage=bpy.data.materials.new('Studio / neutral charcoal');stage.diffuse_color=(.038,.052,.059,1)
    stage.use_nodes=True
    p=stage.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.038,.052,.059,1);p.inputs['Roughness'].default_value=.43
    backdrop=bpy.data.materials.new('Studio / wall');backdrop.diffuse_color=(.016,.028,.034,1)
    frames=[
       ('01_Signal_Spire',(4.2,-6.8,3.80),(0,0,1.48),61,('AtriumSignalSpire',)),
       ('02_Gallery_Glazing',(5.6,-7.0,3.92),(0,0,1.64),55,('AtriumGalleryBay',)),
       ('03_Kiosk_and_Wayfinder',(4.55,-6.9,3.05),(0,0,1.0),69,('AtriumInfoKiosk','AtriumWayfinder')),
    ]
    for name,camera,look,lens,assets in frames:
        if only and not any(a in only for a in assets):continue
        clear()
        for i,label in enumerate(assets):
            before=set(bpy.context.scene.objects)
            bpy.ops.import_scene.fbx(filepath=str(ROOT/(label+'.fbx')),use_image_search=False)
            imported=set(bpy.context.scene.objects)-before
            assert any(o.type=='MESH' for o in imported),label
            for o in imported:
                if o.type=='MESH':
                    for slot in o.material_slots:
                        key=slot.material.name.split('.')[0]
                        assert key in MAT,key
                        slot.material=MAT[key]
            if len(assets)==2:
                for o in imported:
                    if o.parent in imported:continue
                    o.location.x+=-.47 if i==0 else .78
                    o.location.y+=0 if i==0 else .33
        box('Studio ground',(0,0,-.11),(200,200,.22),stage,0)
        if 'Gallery' in name:
            # Warm proxy bay behind glazing for easy read-through; excluded from every game model export.
            box('Studio wall / outside asset',(0,2.1,1.76),(7.5,.4,4.2),backdrop,0)
            for x in (-1.89,0,1.89):
                box('Studio reveal / outside asset',(x,1.86,1.6),(.22,.086,3.25),'AT_Carbon',.015)
                box('Studio amber / outside asset',(x,1.804,1.68),(.028,.014,2.95),'AT_Amber',.003)
        view(camera,look,lens)
        lighting('Key soft amber',(1.4,-3.6,5.7),900,(1,.82,.62),3.7,(0,0,1.4))
        lighting('Rake ice',(-4.4,-2.5,4.1),690,(.40,.77,1),2.8,(0,0,1.2))
        lighting('Crown soft strip',(0,2.5,5.4),1120,(.58,.82,1),2.63,(0,0,1.4))
        lighting('Front print',(0,-4,2.32),180,(1,.943,.862),2.1,(0,0,1.25))
        s.render.filepath=str(out/(name+'.png'))
        bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    # Repair orientation for sculpted tube custom normals at source.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    only=set(args[args.index('--only')+1].split(',')) if '--only' in args else None
    if '--render-only' in args:make_materials()
    elif only:make_materials();models(only)
    else:
        prep_textures();make_materials();mat_yaml();models()
        meta(ROOT.parent,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
        meta(ROOT,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    if '--render' in args:render(Path(args[args.index('--render')+1]),only)

