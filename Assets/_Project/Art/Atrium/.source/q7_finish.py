"""Q7 material pass. Re-export same mesh/node/pivot, with physically distinct region assignments.
Photographic source: existing Poly Haven Metal Plate 02 crop and MarketFabric (CC0; see CyberStreet/PhotoSources.md).
The dielectric micro normal and glass emissive mask are authored here, not photographic scans.
"""
from pathlib import Path
import math, json, re, sys, os, struct, tempfile
import numpy as np
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import bpy
import bench
import build as kit
P=kit.ROOT
S=P.parent/'CyberStreet'
ABS='Q7_ABS'
RUB='Q7_Rubber'
BR='Q7_BrushedAlloy'
PA='Q7_PowderCoat'
CL='Q7_RepairTextile'
GL='Q7_CRTGlass'
MAT={
 ABS: {'col':(.56,.60,.57),'smooth':.35,'metal':0,'normal':'Q7_MicroporeNormal.png','bump':.38},
 RUB: {'col':(.104,.119,.125),'smooth':.16,'metal':0,'normal':'Q7_MicroporeNormal.png','bump':.72},
 BR: {'col':(.88,.93,.95),'smooth':.43,'metal':.88,'base':'Q7_AlloyPhotoCrop.png','normal':'AtriumBrushedNormal.png','bump':.54},
 PA: {'col':(.255,.331,.358),'smooth':.30,'metal':0,'normal':'Q7_MicroporeNormal.png','bump':.43},
 CL: {'col':(.45,.58,.55),'smooth':.34,'metal':0,'base':S/'CS_MarketFabric_Base.png','normal':S/'CS_MarketFabric_Normal.png','bump':.61,'mask':S/'CS_MarketFabric_Mask.png','occlusion':.51},
 GL: {'col':(.71,.75,.73),'smooth':.87,'metal':0,'base':'UndercityBenchAtlas.png','emit':'Q7_PhosphorEmission.png','spec':(.035,.040,.037),'emcol':(.76,1.08,.88)}
}
def im(path):
    img=bpy.data.images.load(str(path),check_existing=True)
    img.colorspace_settings.name='Non-Color'
    w,h=img.size
    out=np.empty(w*h*4,dtype=np.float32)
    img.pixels.foreach_get(out)
    return out.reshape(h,w,4)[::-1].copy()
def png(name,rgb,mode='color'):
    kit.PNG(P/name,np.asarray(np.clip(rgb*255+.5,0,255),dtype='uint8'))
    kit.texmeta(name,mode)
def bake():
    rng=np.random.default_rng(7441)
    n=256;z=rng.normal(0,1,(n,n))
    h=.36*z+.10*np.roll(z,1,1)+.10*np.roll(z,1,0)-np.maximum(np.abs(z)-1.77,0)*.20
    normal=np.stack([.21*(np.roll(h,1,1)-np.roll(h,-1,1)),.21*(np.roll(h,-1,0)-np.roll(h,1,0)),np.ones_like(h)],axis=-1)
    normal/=np.linalg.norm(normal,axis=-1)[...,None]
    png('Q7_MicroporeNormal.png',normal*.5+.5,'normal')
    # One representative small neutral swatch inside an existing license-cleared plate; no visual tile seams.
    src=im(S/'CS_PatchDeck_Base.png')
    swatch=np.dot(src[397:639,838:1080,:3],np.array([.2126,.7152,.0722],dtype='float32'))
    assert swatch.shape==(242,242)
    swatch=swatch-np.median(swatch)
    photo=np.block([[swatch,swatch[:,::-1]],[swatch[::-1,:],swatch[::-1,::-1]]])
    xi=np.floor(np.arange(512)*484/512).astype(int);photo=photo[np.ix_(xi,xi)]
    grit=.017*rng.normal(0,1,(512,512));brush=sum(np.roll(grit,k,1) for k in range(-9,10))/math.sqrt(19)
    col=np.clip(.641+.39*photo+.51*brush,.549,.754)
    png('Q7_AlloyPhotoCrop.png',np.stack([col*.985,col,col*1.013],axis=-1))
    # Emission is independent of spec: only phosphor and engraved readouts emit.
    atlas=im(P/'UndercityBenchAtlas.png')[::2,::2,:3]
    assert atlas.shape==(512,512,3)
    y,x=np.ogrid[:512,:512];scope=(x>=7)&(x<=322)&(y>=123)&(y<=354)
    v=(.24*atlas[:,:,0]+.59*atlas[:,:,1]+.17*atlas[:,:,2])
    e=np.where(scope,np.clip((v-.245)*2.12,0,1),0)
    png('Q7_PhosphorEmission.png',np.repeat(e[...,None],3,axis=-1),'atlas')
def guid(path):
    return re.search(r'(?m)^guid: (\w{32})$',path.with_name(path.name+'.meta').read_text(encoding='utf-8-sig'))[1]
def mat():
    source=(P/'UC_PaintedGraphite.mat').read_text(encoding='utf-8-sig')
    for n,opt in MAT.items():
        s=source.replace('m_Name: UC_PaintedGraphite','m_Name: '+n)
        tex={'_BaseMap':opt.get('base'),'_MainTex':opt.get('base'),'_EmissionMap':opt.get('emit'),
             '_BumpMap':opt.get('normal'),'_MetallicGlossMap':opt.get('mask'),'_OcclusionMap':opt.get('mask')}
        for k,f in tex.items():
            ref='{fileID: 0}' if not f else '{fileID: 2800000, guid: '+guid(P/f)+', type: 3}'
            s,count=re.subn(r'^    - '+k+r':\n        m_Texture: [^\n]+',r'    - '+k+':\n        m_Texture: '+ref,s,flags=re.M)
            assert count==1,(n,k,count)
        if n==GL:
            # Glass UV0 selects the authored CRT rectangle. Never inherit brushed-steel tiling.
            s=re.sub(r'(?m)^(        m_Scale: )\{[^\n]+\}$',r'\g<1>{x: 1, y: 1}',s)
            s=re.sub(r'(?m)^(        m_Offset: )\{[^\n]+\}$',r'\g<1>{x: 0, y: 0}',s)
        keys=set()
        if 'normal' in opt:keys.add('_NORMALMAP')
        if 'mask' in opt:keys.update(('_METALLICSPECGLOSSMAP','_OCCLUSIONMAP'))
        if 'emit' in opt:keys.add('_EMISSION')
        if 'spec' in opt:keys.add('_SPECULAR_SETUP')
        kwtxt='  m_ValidKeywords:' + ('\n  - '+'\n  - '.join(sorted(keys)) if keys else ' []')
        s=re.sub(r'^  m_ValidKeywords:[^\n]*(?:\n  - _[^\n]+)*',kwtxt,s,flags=re.M)
        def rgba(rgb):return '{r: %.4f, g: %.4f, b: %.4f, a: 1}' % rgb
        for k,c in (('_BaseColor',opt['col']),('_Color',opt['col']),('_SpecColor',opt.get('spec',(0.2,.2,.2))),('_EmissionColor',opt.get('emcol',(0,0,0)))):
            s,kc=re.subn(r'^(    - '+k+r': )\{.+\}$',r'\g<1>'+rgba(c),s,flags=re.M)
            assert kc==1,(n,k,kc)
        for k,val in (('_Metallic',opt['metal']),('_Smoothness',opt['smooth']),('_OcclusionStrength',opt.get('occlusion',1)),('_BumpScale',opt.get('bump',1)),('_WorkflowMode',0 if 'spec' in opt else 1)):
            s,kc=re.subn(r'^(    - '+k+': )[^\r\n]+$',r'\g<1>'+str(val),s,flags=re.M)
            assert kc==1,(n,k,kc)
        s=re.sub(r'^  m_LightmapFlags: .+$','  m_LightmapFlags: '+('2' if 'emit' in opt else '4'),s,flags=re.M)
        path=P/(n+'.mat')
        path.write_text('\n'.join(l.rstrip() for l in s.splitlines())+'\n',encoding='utf-8')
        kit.meta(path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')


def which(name,old):
    n=name.lower()
    if 'waveform and labels' in n:return GL
    if old==bench.L or old in (bench.A,bench.C):return old
    if 'curved padded restraint' in n:return CL
    if any(v in n for v in ('crt rear deep','crt front bezel','cathode neck','keyboard frame','key switch','palm access plate','tamper caps')):return ABS
    if any(v in n for v in ('wrist gasket','foam medical cradle','glass inset','power lead','wire','under tray lead','inspection lamp base','crt shock','umbilical','spool core','tool dish insert','tube air slot')) or old==bench.R:return RUB
    if old==bench.T or any(v in n for v in ('phalanx','fingertip','flex segment','wrist stem','thumb primary','steel grip','carry handle','spool raised rim')):return BR
    if old==bench.G and 'salvage' not in n:return PA
    if old==bench.O and any(v in n for v in ('grip','joint','pivot','lamp hood','cuff ring','feed cap','coiled supply cord')):return old
    if old in (bench.G,bench.O,bench.D):return PA
    return old

def uv_for(ob):
    # For photographed materials a projected metre is a metre, irrespective of individual cube proportions.
    # Hard-face triplanar laid out into standard UV0 on the mesh, no shader projection/draw calls.
    scale={ABS:(.12,.12),RUB:(.106,.106),BR:(.472,.472),PA:(.141,.141),CL:(.269,.267)}
    ob.data.update()
    uv=ob.data.uv_layers.active
    if uv is None:return
    num=sum((i+1)*ord(c) for i,c in enumerate(ob.name))
    offs=((num%79)/79,((num//79)%83)/83)
    for face in ob.data.polygons:
        material=ob.data.materials[face.material_index].name
        if material not in scale:continue
        uu,vv=scale[material]
        n=face.normal
        axis=max(range(3),key=lambda j:abs(n[j]))
        ie,je=((1,2),(2,0),(0,1))[axis]
        sign=1 if n[axis]>=0 else -1
        for li in face.loop_indices:
            p=ob.data.vertices[ob.data.loops[li].vertex_index].co
            uv.data[li].uv=(sign*p[ie]/uu+offs[0],p[je]/vv+offs[1])

def coatings():
    summary={}
    for o in bpy.context.scene.objects:
        if o.type!='MESH':continue
        old=o.data.materials[0].name
        new=which(o.name,old)
        o.data.materials[0]=kit.MAT[new]
        # Only selected contact bevels lose paint. Broad faces remain solid dielectric powdercoat.
        if new==PA and o.name.startswith(('Trestle / worn worktop','Drawer pan','Salvage crate edge','Salvage crate long lip','Door hangs ajar','Hood existing fascia')):
            o.data.materials.append(kit.MAT[BR])
            for poly in o.data.polygons:
                n=poly.normal
                if max(abs(x) for x in n)<.974 and n.z>.31 and n.y<-.11:poly.material_index=1
        uv_for(o)
        summary[new]=summary.get(new,0)+1
    assert all(n in summary for n in MAT),summary
    return summary

def export():
    for n in (bench.D,bench.T,bench.G,bench.O,bench.R,bench.C,bench.A,bench.L,*MAT):
        kit.MAT[n]=bpy.data.materials.new(n)
    bench.shell();bench.crt();bench.hand();bench.inspection_light();bench.breaker();bench.reel_and_tools();bench.drawers()
    summary=coatings()
    name='UndercityCyberRepairBench'
    mesh=kit.group_meshes(name)[0]
    mesh.data.calc_loop_triangles()
    pts=[mesh.matrix_world@v.co for v in mesh.data.vertices]
    dims=[round(max(p[i] for p in pts)-min(p[i] for p in pts),4) for i in range(3)]
    old=json.loads((P/'.source'/'bench-report.json').read_text(encoding='utf-8'))
    assert dims==old['bounds_width_depth_height'] and len(mesh.data.loop_triangles)==old['triangles'],(dims,len(mesh.data.loop_triangles),old)
    assert mesh.name==name
    path=P/(name+'.fbx')
    meta=path.with_name(path.name+'.meta')
    oldmeta=meta.read_text(encoding='utf-8-sig')
    entries=''
    present=set(re.findall(r'      name: (\w+)',oldmeta))
    slots={o.material.name for o in mesh.material_slots if o.material}
    for key in sorted(slots-present):
        entries+=f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {key}
    second: {{fileID: 2100000, guid: {guid(P/(key+'.mat'))}, type: 2}}
"""
    patched=oldmeta.replace('  materials:\n',entries+'  materials:\n',1)
    assert 'guid: '+kit.uid(path.name) in patched
    tmp=P/'.source'/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(tmp),use_selection=False,global_scale=1,
         apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
         bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='AUTO')
    binary=tmp.read_bytes()
    assert binary.startswith(b'Kaydara FBX Binary')
    assert all(n.encode() in binary for n in slots),(slots,binary[:25])
    os.replace(tmp,path)
    meta.write_text(patched,encoding='utf-8')
    print('Q7 SAME GEOMETRY',json.dumps({'bounds':dims,'tris':len(mesh.data.loop_triangles),'slots':sorted(slots),'assignments':summary}))

if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if '--export-only' not in sys.argv:
        bake()
        mat()
    export()

