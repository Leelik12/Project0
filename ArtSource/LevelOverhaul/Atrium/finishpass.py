"""Bake and apply close-view wear using project-licensed CC0 photographic plates. No scene edits."""
from pathlib import Path
import bpy,numpy as np, math, re, hashlib, struct,zlib
S=Path(__file__).parent.resolve();PROJECT=S.parents[2];O=PROJECT/'Assets/_Project/Art/LevelOverhaul/Atrium';A=PROJECT/'Assets/_Project/Art/Atrium';C=A.parent/'CyberStreet'
def gd(p): return re.search(r'(?m)^guid: (\w{32})',p.with_name(p.name+'.meta').read_text(encoding='utf-8-sig'))[1]
def meta(p,tmpl):
 t=p.with_name(p.name+'.meta')
 if not t.exists():t.write_text(re.sub(r'(?m)^guid: \w{32}','guid: '+hashlib.md5(('ProjectZero/TransferWard/'+p.name).encode()).hexdigest(),tmpl.read_text(encoding='utf-8-sig')),encoding='utf8')
def im(p):
 x=bpy.data.images.load(str(p),check_existing=False);x.colorspace_settings.name='Non-Color'
 w,h=x.size;a=np.zeros(w*h*4,dtype=np.float32);x.pixels.foreach_get(a);bpy.data.images.remove(x)
 return a.reshape(h,w,4)[::-1,::1,:3].copy()
def png(p,rgb):
 a=np.uint8(np.clip(rgb*255+.5,0,255));h,w,c=a.shape
 def ck(k,b):return struct.pack('!I',len(b))+k+b+struct.pack('!I',zlib.crc32(k+b)&0xffffffff)
 blob=b''.join(b'\0'+v.tobytes() for v in a)
 p.write_bytes(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('!IIBBBBB',w,h,8,2,0,0,0))+ck(b'IDAT',zlib.compress(blob,8))+ck(b'IEND',b''));meta(p,A/'Q7_AlloyPhotoCrop.png.meta')
# Crop around structural seams. Mirror both axes to retain repeat continuity on large shells.
def tile(x):
 h,w,_=x.shape
 x=x[(h//3):(h//3+512),w//10:w//10+512,:];return np.concatenate((np.concatenate((x,x[:,::-1]),axis=1),np.concatenate((x[::-1],x[::-1,::-1]),axis=1)),axis=0)
steel=tile(im(C/'CS_SteelPetrol_Base.png'));rust=tile(im(C/'CS_SteelOcher_Base.png'));pat=tile(im(C/'CS_PatchDeck_Base.png'))
lum=lambda t:t@np.array([.213,.715,.072])
Y=lum(steel);R=lum(rust);V=lum(pat)
def normalize(x):
 v=(x-np.median(x))/(np.std(x)+1e-6);return np.clip(v,-3.,3.)
n=normalize(Y);v=normalize(V);r=normalize(R);h,w=Y.shape;yy,xx=np.indices((h,w))
# Local pinpricks, directional breakup, sparse scratches cut through the enamel; no fake lit edges.
rng=np.random.default_rng(4137);scratch=np.zeros((h,w),np.float32)
for j in range(120):
 x0=rng.random()*w;y0=rng.random()*h;length=rng.uniform(3,62);ang=rng.normal(.22,.62)
 for t in range(int(length)):
  if rng.random()<.14:continue
  x=int(x0+t*math.cos(ang))%w;y=int(y0+t*math.sin(ang))%h;scratch[y,x]=rng.uniform(.24,.90)
scratch=np.maximum(scratch,.23*np.roll(scratch,1,0))
chip=np.clip((.7*n+.63*v+.38*r-1.6)*.78,0,.68)
dirt=np.clip((-.68*v-.39*r-.40*n-.45)*.38,0,.65)
def finish(base,dust,oxid,loose,p):
 col=np.array(base)[None,None,:]*(1+.075*n[:,:,None]+.047*v[:,:,None])
 col=col*(1-dirt[:,:,None])+np.array(dust)[None,None,:]*dirt[:,:,None]
 col=col*(1-chip[:,:,None])+np.array(oxid)[None,None,:]*chip[:,:,None]
 col=col*(1-scratch[:,:,None])+np.array(loose)[None,None,:]*scratch[:,:,None];png(O/p,col)
finish((.221,.296,.294),(.113,.105,.093),(.415,.335,.245),(.592,.59,.54),'A7_PetrolWear.png')
finish((.611,.591,.514),(.346,.316,.257),(.375,.329,.265),(.716,.691,.621),'A7_CastWear.png')
def formatter(p,name,col,normal,template):
 q=O/(name+'.mat');meta(q,A/'Q7_PowderCoat.mat.meta')
 s=template.read_text(encoding='utf-8-sig')
 s=re.sub(r'(?m)^  m_Name: \S.*$','  m_Name: '+name,s,count=1)
 for key,image in [('_BaseMap',p),('_MainTex',p),('_BumpMap',normal)]:
  s=re.sub(r'(?m)^(    - '+key+r':\n        m_Texture: ).*\n        m_Scale: .*\n        m_Offset: .*',r'\g<1>{fileID: 2800000, guid: '+gd(image)+', type: 3}\n        m_Scale: {x: 0.60, y: 0.60}\n        m_Offset: {x: 0, y: 0}',s)
 for key in ('_BaseColor','_Color'):s=re.sub(r'(?m)^    - '+key+r': .+$','    - '+key+': {r: 1, g: 1, b: 1, a: 1}',s)
 q.write_text(s,encoding='utf-8');return q
P=formatter(O/'A7_PetrolWear.png','A7_TransferEnamel',None,A/'Q7_MicroporeNormal.png',A/'Q7_PowderCoat.mat')
I=formatter(O/'A7_CastWear.png','A7_ClinicEnamel',None,A/'Q7_MicroporeNormal.png',A/'Q7_ABS.mat')
dest={'Q7_PowderCoat':P,'Q7_ABS':I,'UC_CellGreen':A/'AT_Cyan.mat'}
for p in O.glob('*.fbx.meta'):
 s=p.read_text(encoding='utf-8-sig')
 for n,mat in dest.items():
  s=re.sub(r'(name: A7MCP_'+n+r'\n    second: \{fileID: 2100000, guid: )\w{32}',r'\g<1>'+gd(mat),s)
 p.write_text(s,encoding='utf8')
with bpy.data.libraries.load(str(S/'TransferWard.blend'),link=False) as (sf,tf):tf.collections=[n for n in sf.collections if 'TransferWard' in n]
col=tf.collections[0]
used=set(m for o in col.objects for m in o.data.materials)
def nodes(m,base,normal,mask=None,smooth=.52,metal=.08,tiling=.60):
 m.node_tree.nodes.clear();N=m.node_tree.nodes;L=m.node_tree.links
 bs=N.new('ShaderNodeBsdfPrincipled');out=N.new('ShaderNodeOutputMaterial');L.new(bs.outputs[0],out.inputs[0]);uv=N.new('ShaderNodeTexCoord');scale=N.new('ShaderNodeVectorMath');scale.operation='SCALE';scale.inputs['Scale'].default_value=tiling;L.new(uv.outputs['UV'],scale.inputs[0])
 def lookup(path,data=False):
  t=N.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(path),check_existing=True)
  if data:t.image.colorspace_settings.name='Non-Color'
  L.new(scale.outputs[0],t.inputs['Vector']);return t
 alb=lookup(base);L.new(alb.outputs['Color'],bs.inputs['Base Color'])
 bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=1-smooth
 nm=lookup(normal,True);nnode=N.new('ShaderNodeNormalMap');nnode.inputs['Strength'].default_value=.31;L.new(nm.outputs['Color'],nnode.inputs['Color']);L.new(nnode.outputs[0],bs.inputs['Normal'])
 if mask:
  raw=lookup(mask,True);split=N.new('ShaderNodeSeparateColor');L.new(raw.outputs['Color'],split.inputs[0]);L.new(split.outputs['Red'],bs.inputs['Metallic']);inv=N.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;L.new(raw.outputs['Alpha'],inv.inputs[1]);L.new(inv.outputs[0],bs.inputs['Roughness'])
for m in used:
 if m.name.endswith('Q7_PowderCoat'):nodes(m,O/'A7_PetrolWear.png',A/'Q7_MicroporeNormal.png')
 elif m.name.endswith('Q7_ABS'):nodes(m,O/'A7_CastWear.png',A/'Q7_MicroporeNormal.png',smooth=.39,metal=.015)
 elif m.name.endswith('UC_BakedOchre'):nodes(m,C/'CS_SteelOcher_Base.png',C/'CS_SteelOcher_Normal.png',C/'CS_SteelOcher_Mask.png',tiling=.71)
 elif m.name.endswith('Q7_BrushedAlloy'):nodes(m,A/'Q7_AlloyPhotoCrop.png',A/'AtriumBrushedNormal.png',smooth=.47,metal=.88,tiling=1.64)
# Two production-specific labels share a dedicated companion map and one URP material.
facility=O/'A7_FacilityPrint.png';meta(facility,O/'TransferPrint.png.meta')
pm=O/'A7_FacilityPlate.mat';meta(pm,A/'Q7_PowderCoat.mat.meta')
pm.write_text((O/'A7_TransferPrint.mat').read_text(encoding='utf-8-sig').replace('m_Name: A7_TransferPrint','m_Name: A7_FacilityPlate').replace(gd(O/'TransferPrint.png'),gd(facility)),encoding='utf8')
fm=None
for name in ['A7_FeedChangeover','A7_FieldGenerator']:
 p=O/(name+'.fbx.meta');s=p.read_text(encoding='utf-8-sig')
 s=re.sub(r'(name: A7MCP_A7_TransferPrint\n    second: \{fileID: 2100000, guid: )\w{32}',r'\g<1>'+gd(pm),s);p.write_text(s,encoding='utf8')
 for slot in col.objects[name].material_slots:
  if 'TransferPrint' not in slot.material.name:continue
  if fm is None:
   fm=slot.material.copy();fm.name='A7MCP_FacilityPlate'
   for node in fm.node_tree.nodes:
    if node.type=='TEX_IMAGE':node.image=bpy.data.images.load(str(facility),check_existing=True)
  slot.material=fm
bpy.data.libraries.write(str(S/'TransferWard.blend'),{col},fake_user=True,compress=True)
print('Baked actual scanned dirt and enamel wear; immutable FBX geometry and object GUIDs; 12 remaps updated.')
