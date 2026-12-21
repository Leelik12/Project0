"""Publish the eight explicitly named Blender-reviewed FBX assets into the project.
Run only after Unity has stopped importing. Existing ARC/09 files are read-only."""
from pathlib import Path
import json,re,uuid,sys
D=Path(__file__).resolve().parent
R=D.parents[2]
A=R/'Assets/_Project/Art/LevelOverhaul/Street'
V=D/'Review'
STATS=V/'StreetDressStats.json'
assets=('TarpFreight','CourierRack','WallAirReturn','TaskLamp','RainDownpipe','DripRail','PublicIntercom','ConduitInspection')
S=json.loads(STATS.read_text())
assert len([p for p in S if p.startswith('ST08_')])==len(assets),S.keys()
print('Street dress triangles:',sum(S['ST08_'+n]['triangles'] for n in assets))
mat=A/'StreetArc09PBR.mat'
st=mat.read_text()
assert 'm_ValidKeywords:' in st and 'm_LightmapFlags:' in st
materialGUID=uuid.uuid5(uuid.NAMESPACE_URL,'projectzero://assets/leveloverhaul/street/StreetDressPBR').hex
if '--promote' in sys.argv:
 st=st.replace('  m_Name: StreetArc09PBR','  m_Name: StreetDressPBR',1)
 st=re.sub(r'^  m_LightmapFlags: \d+$','  m_LightmapFlags: 2',st,count=1,flags=re.M)
 if '  - _EMISSION\n' not in st:st=st.replace('  m_ValidKeywords:\n','  m_ValidKeywords:\n  - _EMISSION\n',1)
 dst=A/'StreetDressPBR.mat'; dstmeta=dst.with_suffix('.mat.meta')
 if dstmeta.exists():materialGUID=re.search(r'^guid: (\w+)$',dstmeta.read_text(encoding='utf-8-sig'),re.M)[1]
 newmeta=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+materialGUID,(A/'StreetArc09PBR.mat.meta').read_text(encoding='utf-8-sig'),count=1,flags=re.M)
 dstmeta.write_text(newmeta,encoding='utf-8',newline='\n'); dst.write_text(st,encoding='utf-8',newline='\n')
template=(A/'Arc09_ServiceKiosk.fbx.meta').read_text(encoding='utf-8-sig')
assert '  externalObjects:' in template and '    materialImportMode: 2' in template
for suffix in assets:
 stem='ST08_'+suffix
 f=A/(stem+'.fbx'); stage=V/(stem+'.fbx'); meta=f.with_suffix('.fbx.meta')
 source=stage if S['_stage_only'] and stage.exists() else f
 assert source.exists(),source
 assert source.open('rb').read(21)==b'Kaydara FBX Binary  \x00',source
 if '--promote' not in sys.argv:continue
 if meta.exists():
  guid=re.search(r'^guid: (\w+)$',meta.read_text(encoding='utf-8-sig'),re.M)[1]
 else:
  guid=uuid.uuid5(uuid.NAMESPACE_URL,'projectzero://assets/leveloverhaul/street/'+stem).hex
 out=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid,template,count=1,flags=re.M)
 out=re.sub(r'(?<=second: \{fileID: 2100000, guid: )[0-9a-f]{32}',materialGUID,out,count=1)
 out=re.sub(r'      name: StreetArc09PBR[^\n]*',f"      name: {S['_surface_name']}",out,count=1)
 assert f"      name: {S['_surface_name']}\n" in out
 # Load one runtime renderer/atlas per FBX; props are decorative, not colliders.
 out=re.sub(r'^(    addColliders: )\d+$',r'\g<1>0',out,flags=re.M)
 out=re.sub(r'^(  importAnimation: )\d+$',r'\g<1>0',out,flags=re.M)
 meta.write_text(out,encoding='utf-8',newline='\n')
 if source!=f:source.replace(f)
 print(f'{stem} {S[stem]["triangles"]:>5} tris GUID {guid}')