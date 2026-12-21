from pathlib import Path
import math, struct, zlib, uuid, re
import numpy as np
P=Path(__file__).resolve().parents[3]
OUT=P/'Assets/_Project/Art/LevelOverhaul/HighFloor'
SRC=Path(__file__).resolve().parent
def guid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'projectzero/highfloor-overhaul/2/'+s).hex
# Material library: texture family, display tint (sRGB), metal, smoothness, emissive intensity.
palette={
 'Anodised':('Alloy',(0.36,0.42,0.46),.79,.52,0),'Champagne':('Alloy',(.80,.64,.44),.76,.52,0),'Steel':('Alloy',(.68,.72,.74),.78,.65,0),'Oxide':('Enamel',(.44,.19,.12),.45,.31,0),
 'Jade':('Enamel',(.20,.36,.33),.33,.40,0),'Ivory':('Enamel',(.80,.77,.65),.37,.48,0),'Charcoal':('Enamel',(.16,.18,.20),.31,.45,0),'Glass':(None,(.13,.22,.26),.61,.91,0),
 'Walnut':('Veneer',(.67,.43,.27),.02,.52,0),'Felt':('Textile',(.35,.38,.39),.02,.16,0),'Linen':('Textile',(.76,.68,.46),.01,.22,0),'Rubber':('Enamel',(.12,.13,.14),.01,.18,0),
 'Amber':(None,(1.0,.62,.20),.13,.59,1.35),'Aqua':(None,(.33,.88,.90),.16,.58,1.2),'Ink':(None,(.82,.82,.71),.05,.34,0),'Carmine':('Enamel',(.66,.22,.14),.31,.42,0)}
def png(path,im):
 im=np.ascontiguousarray(im,dtype=np.uint8);h,w,c=im.shape
 def chk(code,dat):return struct.pack('!I',len(dat))+code+dat+struct.pack('!I',zlib.crc32(code+dat)&0xffffffff)
 data=b''.join(b'\0'+row.tobytes() for row in im);path.write_bytes(b'\x89PNG\r\n\x1a\n'+chk(b'IHDR',struct.pack('!2I5B',w,h,8,{3:2,4:6}[c],0,0,0))+chk(b'IDAT',zlib.compress(data,6))+chk(b'IEND',b''))
def textures(n=1024):
 rng=np.random.default_rng(8155)
 y,x=np.mgrid[0:n,0:n]/n
 def cloud(ax,ay):
  z=rng.uniform(-1,1,(ay,ax));X=(x*ax).astype(int);Y=(y*ay).astype(int);tx=x*ax-X;ty=y*ay-Y
  tx=tx*tx*(3-2*tx);ty=ty*ty*(3-2*ty)
  return (z[Y%ay,X%ax]*(1-tx)+z[Y%ay,(X+1)%ax]*tx)*(1-ty)+(z[(Y+1)%ay,X%ax]*(1-tx)+z[(Y+1)%ay,(X+1)%ax]*tx)*ty
 cloud0=cloud(8,7)*.7+cloud(31,27)*.3
 for family in ('Alloy','Enamel','Veneer','Textile'):
  grain=rng.normal(0,1,(n,n))
  if family=='Alloy':
   lines=cloud(5,410); scar=np.zeros((n,n)); under=cloud(31,63)
   for i in range(110):
    cx,cy=rng.random(2); L=rng.uniform(.016,.14); slope=rng.uniform(-.45,.45); dx=((x-cx+.5)%1)-.5;dy=((y-cy+.5)%1)-.5
    scar+=np.exp(-(dy-slope*dx)**2/(.00075**2))*np.maximum(0,1-np.abs(dx)/L)**1.4
   lum=.83+lines*.057+grain*.015+cloud0*.032-under*.02+scar*.061;ht=lines*.35+scar*.7; gl=.56+lines*.13+scar*.16
  elif family=='Enamel':
   micro=rng.normal(0,1,(n,n));flakes=np.maximum(0,cloud(185,173)-.45)*1.9; pocks=np.maximum(0,cloud(47,45)-.61)*3
   lum=.85+micro*.025+cloud0*.058-flakes*.05-pocks*.055;ht=micro*.16+cloud(156,139)*.32-flakes*.65;gl=.41+cloud0*.055-micro*.048-pocks*.20
  elif family=='Veneer':
   warp=cloud(6,4)*2+cloud(18,9)*.3; flute=(.5+.5*np.cos((y*52+warp)*2*math.pi))**5; fibre=cloud(9,340)
   lum=.84+cloud0*.07-flute*.16+fibre*.07+grain*.018;ht=flute*.45-fibre*.2;gl=.46+flute*.11+fibre*.06
  else:
   weft=np.sin(x*math.tau*128+.20*np.cos(y*math.tau*64)); warp=np.sin(y*math.tau*128+.20*np.cos(x*math.tau*64))
   weave=np.where(np.cos(x*math.tau*64)*np.cos(y*math.tau*64)>0,weft,warp)
   lum=.80+weave*.117+cloud0*.036+grain*.034;ht=weave*.54+grain*.11;gl=.24+weave*.07
  rgb=np.clip(lum[:,:,None]*np.array([1.01,1,.985])*255,0,255)
  dx=(np.roll(ht,-1,1)-np.roll(ht,1,1))*.34;dy=(np.roll(ht,-1,0)-np.roll(ht,1,0))*.34
  normal=np.stack((-dx,dy,np.ones_like(dx)),axis=-1);normal/=np.linalg.norm(normal,axis=-1)[:,:,None]
  for suffix,arr in [('Color',rgb),('Normal',(normal*.5+.5)*255),('Surface',np.stack([np.ones_like(gl)*255,gl*0,gl*0,np.clip(gl,0,1)*255],axis=-1))]:
   # Metal/smoothness is written below per material; the shared surface alpha stores finish.
   png(OUT/(family+suffix+'.png'),arr)
def run():
 OUT.mkdir(parents=True,exist_ok=True)
 tem=P/'Assets/_Project/Art/Atrium'
 mt=(tem/'MarketDressing/Kitchen brushed steel.mat').read_text(encoding='utf-8-sig')
 tx=(tem/'RouteIdentity/ATX_HazardColor.png.meta').read_text(encoding='utf-8-sig')
 nm=(tem/'RouteIdentity/ATX_HazardNormal.png.meta').read_text(encoding='utf-8-sig')
 mm=(tem/'MarketDressing/Kitchen brushed steel.mat.meta').read_text(encoding='utf-8-sig')
 textures()
 for p in OUT.glob('*.png'):
  s=(nm if 'Normal' in p.name else tx);s=re.sub(r'guid: \w+', 'guid: '+guid(p.name),s,count=1);s=re.sub(r'maxTextureSize: \d+', 'maxTextureSize: 1024',s)
  if 'Surface' in p.name:s=s.replace('sRGBTexture: 1','sRGBTexture: 0').replace('alphaUsage: 0','alphaUsage: 1')
  Path(str(p)+'.meta').write_text(s)
 for key,(fam,col,metal,gl,em) in palette.items():
  name='HF_'+key;p=OUT/(name+'.mat');s=mt.replace('Kitchen brushed steel',name).replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1')
  def val(prop,v):
   nonlocal s
   s=re.sub(r'(- '+prop+': )[^\r\n]+',r'\g<1>'+str(v),s)
  def rgb(v):return '{r: %.5f, g: %.5f, b: %.5f, a: 1}'%tuple(v)
  val('_BaseColor',rgb(col));val('_Color',rgb(col));val('_Metallic',metal);val('_Smoothness',gl);val('_BumpScale',.55)
  if em:val('_EmissionColor',rgb([a*em for a in col]));s=s.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _EMISSION').replace('m_LightmapFlags: 4','m_LightmapFlags: 2')
  if fam:
   # URP metallic/smoothness maps override uniform metallic; keep cloth dielectric,
   # preserve per-surface F0 by packing family-metal into R instead of painting all objects chrome.
   assignments={'_BaseMap':fam+'Color.png','_MainTex':fam+'Color.png','_BumpMap':fam+'Normal.png'}
   if metal>.7:
    assignments['_MetallicGlossMap']=fam+'Surface.png'
    val('_Smoothness',min(1,gl*1.35))
   s=s.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP'+ ('\n  - _METALLICSPECGLOSSMAP' if metal>.7 else ''))
   for prop,f in assignments.items():s=re.sub(r'(- '+prop+r':\s+m_Texture: )\{fileID: 0\}',r'\g<1>{fileID: 2800000, guid: '+guid(f)+', type: 3}',s)
  p.write_text(s);Path(str(p)+'.meta').write_text(re.sub(r'guid: \w+','guid: '+guid(p.name),mm,count=1))
if __name__=='__main__':run()