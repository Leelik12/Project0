"""Preserve Unity-created GUIDs; bind one existing-project URP shader across all four exports."""
from pathlib import Path
import re,uuid,json
R=Path(__file__).resolve().parents[3]
D=R/'Assets/_Project/Art/LevelOverhaul/Street'
T=R/'Assets/_Project/Art/Atrium'
def put(p,t):
 if not p.exists() or p.read_text(encoding='utf-8-sig')!=t:p.write_text(t,encoding='utf-8',newline='\n')
def idof(p):
 if p.exists():
  m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)
  if m:return m[1]
 return uuid.uuid5(uuid.NAMESPACE_URL,'projectzero://street/arc09/'+p.name).hex
def swap(t,n,o):return re.sub(r'(?m)^(\s*'+re.escape(n)+r':\s*)[^\n]*',lambda m:m[1]+str(o),t)
matid=idof(D/'StreetArc09PBR.mat.meta');guid={}
for nm in ['BaseColor','Normal','MetalSmooth','Emission']:
 dest=D/('Arc09_'+nm+'.png.meta');guid[nm]=idof(dest)
 src=T/('CookwareCharNormal.png.meta' if nm=='Normal' else 'CookwareLabels.png.meta')
 t=swap(src.read_text(),'guid',guid[nm]);t=swap(t,'maxTextureSize',2048 if nm in ('BaseColor','Normal') else 1024);t=swap(t,'sRGBTexture',int(nm in ('BaseColor','Emission')))
 t=swap(t,'textureFormat',48 if nm in ('BaseColor','Normal') else 50) if False else t
 t=swap(t,'alphaSource',1 if nm=='MetalSmooth' else 0);put(dest,t)
src=(T/'CK_Stainless.mat').read_text();src=src.replace('  m_Name: CK_Stainless','  m_Name: StreetArc09PBR',1)
src=swap(src,'m_LightmapFlags',0)
src=src.replace('  - _NORMALMAP','  - _EMISSION\n  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP')
for slot,nm in [('_BaseMap','BaseColor'),('_MainTex','BaseColor'),('_BumpMap','Normal'),('_MetallicGlossMap','MetalSmooth'),('_EmissionMap','Emission')]:
 src=re.sub(r'('+slot+r':\n\s+m_Texture: )\{[^}]+\}',lambda m:m[1]+'{fileID: 2800000, guid: '+guid[nm]+', type: 3}',src)
for slot,val in [('_BaseColor','{r: 1, g: 1, b: 1, a: 1}'),('_Color','{r: 1, g: 1, b: 1, a: 1}'),('_EmissionColor','{r: 1.5, g: 1.5, b: 1.5, a: 1}'),('_Metallic',1),('_GlossMapScale',1),('_Smoothness',1),('_BumpScale',.55)]:
 src=re.sub(r'(?m)^    - '+slot+r': [^\n]*','    - '+slot+': '+str(val),src)
put(D/'StreetArc09PBR.mat',src)
put(D/'StreetArc09PBR.mat.meta',swap((T/'CK_Stainless.mat.meta').read_text(),'guid',matid))
model=(T/'AtriumFoodCookware.fbx.meta').read_text()
model=re.sub(r'  externalObjects:.*?\n  materials:',f'''  externalObjects:
  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: StreetArc09PBR
    second: {{fileID: 2100000, guid: {matid}, type: 2}}
  materials:''',model,flags=re.S)
stats=R/'ArtSource/LevelOverhaul/Street/Review/StreetStats.json'
if stats.exists():
 actual=json.loads(stats.read_text()).get('_surface_name','StreetArc09PBR')
 model=model.replace('      name: StreetArc09PBR\n','      name: '+actual+'\n')
for nm in ['Arc09_ServiceKiosk','Arc09_FieldStool','Arc09_GridCabinet','Arc09_DrainSump']:
 p=D/(nm+'.fbx.meta')
 if (D/(nm+'.fbx')).exists():put(p,swap(model,'guid',idof(p)))
print('URP references',matid,guid)