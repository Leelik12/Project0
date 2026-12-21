"""Assign the shared 2K photo PBR plates to CELL CO-OP's existing Unity Lit materials.
No meshes, import GUIDs, textures, material instances, or scenes are rewritten.
Photo sources/license live with Art/CyberStreet. Run from any working directory.
"""
from pathlib import Path
import re, struct

ROOT=Path(__file__).resolve().parents[1]
SHARED=ROOT.parent/'CyberStreet'

# Neutral paint scale keeps actual chipped regions spatially distinct from the physically modeled handles.
# Unity URP Lit interprets one packed texture as metallic R / occlusion G / smoothness A.
PROFILES={
    'UC_BakedOchre':     ('CS_SteelOcher',  (1,.94,.87),  .86,.52,.78, (1.34,1.34), (.093,.167)),
    'UC_BrushedTin':     ('CS_PatchDeck',   (1,.99,.96), .42,.70,.90, (2.36,2.36), (.206,.086)),
    'UC_PaintedGraphite':('CS_SteelPetrol', (.64,.73,.75), .62,.61,.76, (1.64,1.64), (.413,.250)),
    'UC_CellGreen':      ('CS_SteelPetrol', (.69,.90,.74), .51,.43,.65, (1.72,1.72), (.235,.484)),
}
def texture(source,channel):
    p=SHARED/(source+'_'+channel+'.png')
    with p.open('rb') as f:header=f.read(29)
    assert header[:8]==b'\x89PNG\r\n\x1a\n',p
    width,height=struct.unpack('!II',header[16:24])
    assert width>=2048 and height>=2048,(p,width,height)
    assert channel!='Mask' or header[25]==6,(p,'packed mask lacks RGBA')
    mt=p.with_name(p.name+'.meta').read_text(encoding='utf-8-sig')
    guid=re.search(r'^guid: ([0-9a-f]{32})$',mt,re.M)[1]
    if channel!='Base':
        assert 'sRGBTexture: 0' in mt,(p,'normal and mask must be linear')
    if channel=='Normal':
        assert re.search(r'(?m)^  textureType: 1$',mt),(p,'normal is not a Normal Map import')
    return '{fileID: 2800000, guid: '+guid+', type: 3}'
def patch(name,profile):
    source,tint,bump,ao,smoothness,scale,shift=profile
    paths=dict(_BaseMap=texture(source,'Base'),_MainTex=texture(source,'Base'),
               _BumpMap=texture(source,'Normal'),_MetallicGlossMap=texture(source,'Mask'),_OcclusionMap=texture(source,'Mask'))
    fp=ROOT/(name+'.mat')
    s=fp.read_text(encoding='utf-8-sig')
    def rewrite(pattern,value,body):
        result,count=re.subn(pattern,value,body,flags=re.M)
        assert count==1,(name,pattern,count)
        return result
    for channel,binding in paths.items():
        s=rewrite(r'^    - '+channel+r':\n        m_Texture:[^\n]+\n        m_Scale:[^\n]+\n        m_Offset:[^\n]+',
                   f'''    - {channel}:
        m_Texture: {binding}
        m_Scale: {{x: {scale[0]}, y: {scale[1]}}}
        m_Offset: {{x: {shift[0]}, y: {shift[1]}}}''',s)
    s=rewrite(r'^  m_ValidKeywords:[^\n]*(?:\n  - _[^\n]+)*', '  m_ValidKeywords:\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP\n  - _OCCLUSIONMAP',s)
    for k,v in (('_BumpScale',bump),('_Metallic',1),('_OcclusionStrength',ao),('_Smoothness',smoothness)):
        s=rewrite(r'^    - '+k+r': .+$','    - '+k+': '+str(v),s)
    rgba='{r: %.4f, g: %.4f, b: %.4f, a: 1}' % tint
    for k in ('_BaseColor','_Color'):
        s=rewrite(r'^    - '+k+r': \{.+\}$','    - '+k+': '+rgba,s)
    return fp, '\n'.join(l.rstrip() for l in s.splitlines())+'\n'

if __name__=='__main__':
    # Validate all image dimensions/packing before any write, even if a colleague is still exporting.
    variants=[patch(n,p) for n,p in PROFILES.items()]
    for path,text in variants:path.write_text(text,encoding='utf-8')
    print('Photo PBR shared bindings applied; the four existing material GUIDs and FBX are unchanged.')

