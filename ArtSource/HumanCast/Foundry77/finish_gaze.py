"""Final portraits: seat eyes behind eyelids, reserve a genuine eye aperture, blend forehead into hairline."""
from pathlib import Path
import bpy,math,struct,zlib,json
import numpy as np
from mathutils import Vector
D=Path(__file__).resolve().parent
S=D.parent/'Shared';P=D/'Foundry77.blend'
old=bpy.context.window.scene
with bpy.data.libraries.load(str(P),link=False) as (a,b):b.scenes=[n for n in a.scenes if n.startswith('Foundry77')]
sc=b.scenes[0];bpy.context.window.scene=sc;coll=next(c for c in sc.collection.children if c.name.startswith('CAST_EXPORT'))
body=next(o for o in coll.objects if o.name.startswith('F77_00'));eyes=next(o for o in coll.objects if o.name.startswith('F77_05'))
land=json.loads((S/'hm08_landmarks.json').read_text());scale=land['source_transform']['scale'];floor=land['source_transform']['source_floor_y']
idx=land['hm08_body_obj_zero_based_to_source_index']
lines=(S/'hm08_source.obj').read_text().splitlines();raw=np.array([tuple(map(float,l.split()[1:4])) for l in lines if l.startswith('v ')])
# Rest retarget keeps a relaxed narrow/almond shape, but removes three fifths of the expression key that pinched the aperture shut.
remap={source:i for i,source in enumerate(idx)}
for side in ('left','right'):
 for l in (D/'Source'/f'caucasian_eye-{side}-slit.target').read_text().splitlines():
  w=l.split()
  if not w or not w[0].isdigit():continue
  n=int(w[0]);i=remap.get(n)
  if i is None:continue
  x,y,z=map(float,w[1:4]);body.data.vertices[i].co-=Vector((x,-z,y*1.065))*scale*.48
for v in eyes.data.vertices:v.co+=Vector((0,.0063,.0013))
eyes.data.update();body.data.update()
pr=eyes.data.materials[0].node_tree.nodes.get('Principled BSDF')
pr.inputs['Specular IOR Level'].default_value=.22;pr.inputs['Roughness'].default_value=.387
# Keep the existing body map untouched. On the head texture only, take the genuine sampled forehead
# color instead of the earlier painted buzz cap, smoothly matching the same luma and undertones.
head=body.data.materials[-1].node_tree.nodes.get('Principled BSDF')
t=head.inputs['Base Color'].links[0].from_node
src=bpy.data.images.load(str(next((D/'Source').glob('Jartur_mid_old_*.png'))),check_existing=False)
w,h=src.size
def get(im):
 a=np.empty(w*h*4,np.float32);im.pixels.foreach_get(a);return a.reshape(h,w,4)
a=get(t.image);clean=get(src);clean[:,:,:3]*=np.array([.86,.80,.76])
mask=np.zeros((h,w),np.float32)
origz=(raw[idx,1]-floor)*scale
uv=body.data.uv_layers.active.data
def smooth(a,b,x):
 q=np.clip((x-a)/(b-a),0,1);return q*q*(3-2*q)
for p in body.data.polygons:
 if max(origz[list(p.vertices)])<1.649:continue
 face=list(p.vertices);tx=np.array([uv[j].uv[:] for j in p.loop_indices])*np.array([w,h])-.5
 for k in range(1,len(face)-1):
  ix=[0,k,k+1];xyz=origz[np.array(face)[ix]];q=tx[ix]
  mi=np.maximum(0,np.floor(q.min(axis=0)).astype(int));ma=np.minimum(np.array([w-1,h-1]),np.ceil(q.max(axis=0)).astype(int))
  if (ma<mi).any():continue
  xx=np.arange(mi[0],ma[0]+1)[None,:];yy=np.arange(mi[1],ma[1]+1)[:,None]
  dx=xx-q[0,0];dy=yy-q[0,1];b,c=q[1]-q[0];d,e=q[2]-q[0];det=b*e-c*d
  if abs(det)<.001:continue
  l=(e*dx-d*dy)/det;k=(-c*dx+b*dy)/det
  valid=(l>=-.04)&(k>=-.04)&(l+k<=1.04)
  if not valid.any():continue
  yi,xi=np.where(valid);aa=xyz[0]+l[valid]*(xyz[1]-xyz[0])+k[valid]*(xyz[2]-xyz[0])
  iy=yi+mi[1];ix=xi+mi[0]
  # Original brown eyes/skin are untouched; restore only pixels where the painted fade substantially darkened scalp.
  diff=clean[iy,ix,0]-a[iy,ix,0]
  mask[iy,ix]=np.maximum(mask[iy,ix],smooth(1.649,1.687,aa)*smooth(.035,.18,diff))
for iy,ix in [(1,0),(-1,0),(0,1),(0,-1),(2,0),(0,2),(-2,0),(0,-2)]:
 mask=np.maximum(mask,.90*np.roll(np.roll(mask,iy,0),ix,1))
a[:,:,:3]=a[:,:,:3]*(1-mask[:,:,None])+clean[:,:,:3]*mask[:,:,None]
a=np.uint8(np.clip(a*255+.5,0,255));path=D/'Source'/'F77_clean_hairline.png'
def ck(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d)&0xffffffff)
rows=b''.join(b'\0'+v.tobytes() for v in a[::-1])
path.write_bytes(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+ck(b'IDAT',zlib.compress(rows,6))+ck(b'IEND',b''))
image=bpy.data.images.load(str(path),check_existing=False);image.pack();t.image=image
print('F77 eyelid key relaxed and sphere depth seated; brow-to-hair mask',np.count_nonzero(mask>.025),flush=True)
bpy.data.libraries.write(str(P),{sc},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=old

