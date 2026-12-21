"""Original seamless porcelain cladding, One wall cassette per native UV square.
Run with Blender's embedded Python (NumPy), no editor or external images.
"""
from pathlib import Path
import ast, re, uuid, struct, zlib, binascii, numpy as np
ROOT=R=Path(__file__).resolve().parents[1]
NS=uuid.UUID('b8733d50-b0eb-4bc0-aa25-7f6d1bc240a7')
source=Path(__file__).with_name('build.py')
functions=[node for node in ast.parse(source.read_text(encoding='utf-8')).body
           if isinstance(node,ast.FunctionDef) and node.name in ('PNG','meta','uid','texmeta')]
exec(compile(ast.Module(body=functions,type_ignores=[]),str(source),'exec'))
def gid(n):return uuid.uuid5(NS,n).hex
n=1024
rng=np.random.default_rng(42)
Y,X=np.mgrid[0:n,0:n]
F=np.pi*2/n
def smooth(a,b,z):t=np.clip((z-a)/(b-a),0,1);return t*t*(3-2*t)
def field(freqs):
    v=np.zeros((n,n))
    for k,j,a in freqs:
        v+=a*np.sin(F*(k*X+j*Y)+rng.uniform(0,2*np.pi))
    return v
hue=field([(1,1,1),(3,-1,.49),(2,5,.31),(8,0,.24),(5,7,.21)])
grain=field([(12,13,.4),(24,-31,.3),(36,53,.28),(49,58,.21),(62,-26,.19),(81,35,.14),(63,124,.12)])
grain+=rng.normal(0,.35,(n,n))
# One factory-fired cassette per rectangle, beveled anthracite joint and compact tool slits.
d=np.minimum(np.minimum(X,1023-X),np.minimum(Y,1023-Y))
core=smooth(2,8,d)
liner=smooth(1.0,2.4,d)-smooth(3.2,6,d)
idMask=np.zeros_like(core)
height=np.copy(core)*.74 + grain*.049
for sx in (27,997):
    for sy in (28,994):
        rd=np.hypot(X-sx,Y-sy)
        idMask+=.52*(1-smooth(5.1,7.8,rd))+.13*((abs(X-sx)<.8)&(rd<5))
height-=.17*idMask
shade=(85+core*(149+2.55*hue+2.6*grain)+17*liner-60*idMask).astype(float)
shade=np.clip(shade,0,255)
warm=np.stack([shade,np.clip(shade-1.6*core,0,255),np.clip(shade-5.0*core,0,255)],axis=-1).astype('uint8')
PNG(R/'AtriumWallCeramic.png',warm)
nn=np.stack([(np.roll(height,1,1)-np.roll(height,-1,1))*.86,(np.roll(height,-1,0)-np.roll(height,1,0))*.86,np.ones((n,n))],axis=-1)
nn/=np.linalg.norm(nn,axis=-1)[...,None]
PNG(R/'AtriumWallCeramicNormal.png',np.asarray(np.clip((nn*.5+.5)*255,0,255),dtype='uint8'))
for name,mode in [('AtriumWallCeramic.png','color'),('AtriumWallCeramicNormal.png','normal')]:
    texmeta(name,mode)
# Unity URP/Lit. Texture scale 1,1 on each cassette face.
template=(R/'AT_Graphite.mat').read_text(encoding='utf-8')
for key,col,metal,smoothness in [('AT_WallCeramic',(.73,.722,.699),.12,.51)]:
    rgba='{r: %.4f, g: %.4f, b: %.4f, a: 1}' % col
    text=template.replace('m_Name: AT_Graphite','m_Name: '+key)
    text=text.replace(gid('AtriumBrushed.png'),gid('AtriumWallCeramic.png')).replace(gid('AtriumBrushedNormal.png'),gid('AtriumWallCeramicNormal.png'))
    for tag in ['_BaseColor','_Color']: text=re.sub(r'(- '+tag+r': )\{.*?\}',r'\g<1>'+rgba,text)
    for k,val in {'_Metallic':metal,'_Smoothness':smoothness,'_BumpScale':.70}.items():text=re.sub(r'(- '+k+': )[^\r\n]+',r'\g<1>'+str(val),text)
    file=R/(key+'.mat')
    file.write_text(text,encoding='utf-8')
    Path(str(file)+'.meta').write_text('fileFormatVersion: 2\nguid: '+gid(file.name)+'\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n',encoding='utf-8')
print('Baked original porcelain cassette: two 1024x1024 maps and one neutral URP material.')

