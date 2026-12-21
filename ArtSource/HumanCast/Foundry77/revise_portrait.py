"""Foundry77 portrait-only revision. No body or weapon assets regenerated. Official MakeHuman targets and assets under CC0."""
from pathlib import Path
import bpy, math, sys, json, zipfile, struct, zlib, binascii
import numpy as np
from mathutils import Vector
D=Path(__file__).resolve().parent
S=D.parent/'Shared'; files=D/'Source'; P=D/'Foundry77.blend'
old_active=bpy.context.window.scene
with bpy.data.libraries.load(str(P),link=False) as (a,b):
 b.scenes=[n for n in a.scenes if n.startswith('Foundry77')]
sc=b.scenes[0]
bpy.context.window.scene=sc
coll=next(c for c in sc.collection.children if c.name.startswith('CAST_EXPORT'))
body=next(o for o in coll.objects if o.name.startswith('F77_00'))
eyes=next(o for o in coll.objects if o.name.startswith('F77_05'))
brow=next(o for o in coll.objects if o.name.startswith('F77_04'))
before=[v.co.copy() for v in body.data.vertices]
land=json.loads((S/'hm08_landmarks.json').read_text())
scale=land['source_transform']['scale'];floor=land['source_transform']['source_floor_y']
idx=land['hm08_body_obj_zero_based_to_source_index']
lines=(S/'hm08_source.obj').read_text().splitlines()
raw=[tuple(map(float,l.split()[1:4])) for l in lines if l.startswith('v ')]
def pz(v):return Vector((v[0]*scale,-v[2]*scale,(v[1]-floor)*scale))
def dv(v):return Vector((v[0]*scale,-v[2]*scale,v[1]*scale))
heads={}
group=''
for l in lines:
 if l.startswith('g '):group=l[2:]
 if l.startswith('f ') and group.startswith('joint-'):
  heads.setdefault(group,set()).update(int(q.split('/')[0])-1 for q in l.split()[1:])
def target(n):
 return {int(w[0]):Vector(tuple(map(float,w[1:4]))) for l in (files/n).read_text().splitlines() if (w:=l.split()) and w[0].isdigit()}
allTargets={n:target(n) for n in ('macrodetails_caucasian-male-young.target','macrodetails_asian-male-young.target','caucasian_eye-left-slit.target','caucasian_eye-right-slit.target')}
def avg(tab,key):return sum((tab.get(i,Vector()) for i in heads[key]),Vector())/len(heads[key])
def ga(x):return math.exp(-min(40,x*x))
def sm(a,b,y):
 t=max(0.,min(1.,(y-a)/(b-a)));return t*t*(3.-2.*t)
Ca=allTargets['macrodetails_caucasian-male-young.target']; As=allTargets['macrodetails_asian-male-young.target']
cz=avg(Ca,'joint-head').y; az=avg(As,'joint-head').y
eL=allTargets['caucasian_eye-left-slit.target'];eR=allTargets['caucasian_eye-right-slit.target']
def common(v):
 x,y,z=v
 f=ga((y+.124)/.075)
 window=sm(1.502,1.596,z)
 # A little more cranial volume, a little less point at the chin. Not a hero jaw.
 sx=x*(1+.064*window+.034*ga((z-1.566)/.049)*f+.045*ga((z-1.603)/.059)*f)
 sy=y*(1-.025*window)-.0039*ga((z-1.611)/.034)*ga(x/.016)*ga((y+.160)/.031)
 sy-=.0010*ga((z-1.557)/.021)*ga(x/.046)*f
 z+=.0023*ga((z-1.526)/.033)*ga(x/.048)*f
 return Vector((sx,sy,z*1.065))
def shp(i,v,slit):
 c=Ca.get(i,Vector());a=As.get(i,Vector())
 q=Vector(v)+dv(Vector((c.x,c.y-cz,c.z))*.50+Vector((a.x,a.y-az,a.z))*.12)
 if slit:q+=dv(eL.get(i,Vector())*.76+eR.get(i,Vector())*.76)
 return q
def revise(i):
 base=pz(raw[i]);return common(shp(i,base,True))
for j,i in enumerate(idx):
 base=pz(raw[i]);mix=sm(1.467,1.536,base.z)
 if mix>0:body.data.vertices[j].co=before[j].lerp(revise(i),mix)
body.data.update()
# Match both eyes to the new anatomical eye pivot. Keep a single corneal size and axis, not eye-shaped ovals.
def group_center(k):
 ids=heads[k];return sum((pz(raw[i]) for i in ids),Vector())/len(ids)
def new_center(k):
 ids=heads[k];return sum((common(shp(i,pz(raw[i]),False)) for i in ids),Vector())/len(ids)
J={}
for s in ('l','r'):
 k='joint-'+s+'-eye';t0=group_center(k);J[s]=(Vector((t0.x,t0.y,t0.z*1.065)),new_center(k))
for x in eyes.data.vertices:
 s='l' if x.co.x>0 else 'r';p0,p1=J[s]
 x.co=p1+(x.co-p0)*.985+Vector((0,.00115,-.00015))
# Original HM eyelid/eyebrow proxy map is refit to the revised skin in source-index coordinates.
z=zipfile.ZipFile(S/'makehuman_system_assets_cc0.zip')
def st(k):return z.read(k).decode('utf-8-sig',errors='replace')
def file(k):
 p=files/Path(k).name
 if not p.exists():p.write_bytes(z.read(k))
 return p
def obj(s):
 vs=[];ts=[];fs=[];uv=[]
 for rawline in s.splitlines():
  w=rawline.split()
  if not w:continue
  if w[0]=='v':vs.append(tuple(map(float,w[1:4])))
  elif w[0]=='vt':ts.append(tuple(map(float,w[1:3])))
  elif w[0]=='f':
   a=[t.split('/') for t in w[1:]];fs.append(tuple(int(t[0])-1 for t in a));uv.append([ts[int(t[1])-1] for t in a])
 return vs,fs,uv
def fit(path,kind):
 mh=st(path+'.mhclo').splitlines();i=next(i for i,s in enumerate(mh) if s.startswith('verts '))+1
 factors=[1.0]*3
 for line in mh[:i]:
  t=line.split()
  if t and t[0] in ('x_scale','y_scale','z_scale'):
   j=('x_scale','y_scale','z_scale').index(t[0]);factors[j]=abs(raw[int(t[1])][j]-raw[int(t[2])][j])/float(t[3])
 v,fs,uv=obj(st(path+'.obj'));vs=[]
 for ln in mh[i:]:
  w=ln.split()
  if not w or w[0][0]=='#':continue
  if w[0]=='material':continue
  if not w[0].isdigit():break
  if len(w)==1:vec=shp(int(w[0]),pz(raw[int(w[0])]),kind!='hair')
  else:
   vec=sum((shp(int(w[j]),pz(raw[int(w[j])]),kind!='hair')*float(w[3+j]) for j in range(3)),Vector())
   vec+=dv([factors[j]*float(w[j+6]) for j in range(3)])
  if kind=='hair' and vec.z>1.656:vec.z=1.656+(vec.z-1.656)*.89
  vs.append(common(vec))
 assert len(vs)==len(v),(path,len(vs),len(v))
 return vs,fs,uv
def get(path):
 im=bpy.data.images.load(str(path),check_existing=False);im.pack();return im
def rgba(image):
 w,h=image.size;data=np.empty(w*h*4,np.float32);image.pixels.foreach_get(data);return data.reshape((h,w,4))
def save_image(p,a,srgb=False):
 h,w,_=a.shape; arr=np.clip(a.copy(),0,1)
 if srgb:
  c=arr[:,:,:3];arr[:,:,:3]=np.where(c<=.0031308,12.92*c,1.055*np.power(c,1/2.4)-.055)
 arr=np.uint8(np.clip(arr*255+.5,0,255))
 def ck(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d)&0xffffffff)
 rows=b''.join(b'\0'+v.tobytes() for v in arr[::-1]);path=files/(p+'.png')
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+ck(b'IDAT',zlib.compress(rows,6))+ck(b'IEND',b''))
 return get(path)
def bind(m,k,image,alpha=False,encoding='sRGB',kind='Color'):
 ns=m.node_tree.nodes;lk=m.node_tree.links;pr=ns.get('Principled BSDF');t=ns.new('ShaderNodeTexImage');t.image=image;t.image.colorspace_settings.name=encoding
 if kind=='Normal':
  n=ns.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.28;lk.new(t.outputs['Color'],n.inputs['Color']);lk.new(n.outputs['Normal'],pr.inputs[k])
 else:lk.new(t.outputs[kind],pr.inputs[k])
 if alpha:lk.new(t.outputs['Alpha'],pr.inputs['Alpha'])
def material(n,rough,spec,cut=None):
 m=bpy.data.materials.new(n);m.use_nodes=True;pr=m.node_tree.nodes.get('Principled BSDF');pr.inputs['Roughness'].default_value=rough;pr.inputs['Specular IOR Level'].default_value=spec
 if cut is not None:m['human_alpha']=1;m['human_cutoff']=cut;m['human_twosided']=True
 return m
def add(n,vs,fs,uv,mt):
 me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();m=bpy.data.objects.new(n,me);coll.objects.link(m);me.materials.append(mt);m['human_bone']='Head'
 u=me.uv_layers.new(name='UVMap')
 for p,q in zip(me.polygons,uv):
  p.use_smooth=True
  for i,t in zip(p.loop_indices,q):u.data[i].uv=t
 return m
# Photograph-derived stock diffuse from the existing package, untouched tonal landmarks and no painted hair cap.
src=get(next(files.glob('Jartur_mid_old_*.png')));sk=rgba(src);sk[:,:,:3]*=np.array([.86,.80,.76])
skin=material('F77 | natural adult face / micro-surface skin',.65,.24)
bind(skin,'Base Color',save_image('F77_natural_portrait_v3',sk,True))
# Fabric-free micro-normal follows original scanned pore color structure, no added drawn wrinkles.
a=sk[::2,::2,:3];lum=a@np.array([.21,.70,.09],np.float32);rng=np.random.default_rng(7748).random(lum.shape,dtype=np.float32)
height=(lum-(np.roll(lum,2,axis=0)+np.roll(lum,-2,axis=0)+np.roll(lum,2,axis=1)+np.roll(lum,-2,axis=1))*.25)*.36
height+=.012*(rng-.5)
u=(np.roll(height,1,1)-np.roll(height,-1,1))*.37;v=(np.roll(height,1,0)-np.roll(height,-1,0))*.37
no=np.stack([.5+u,.5+v,np.sqrt(np.clip(1.-u*u-v*v,0,1)),np.ones_like(u)],axis=2)
bind(skin,'Normal',save_image('F77_natural_portrait_micro_N',no),encoding='Non-Color',kind='Normal')
sidx=len(body.data.materials);body.data.materials.append(skin)
for p in body.data.polygons:
 if all(pz(raw[idx[i]]).z>1.493 for i in p.vertices):p.material_index=sidx
# Natural near-brown iris desaturated and kept darker; sclera is warm gray, never pure white.
ec=rgba(get(files/'brown_eye.png')); rgb=ec[:,:,:3];V=rgb@np.array([.2126,.7152,.0722]);colored=np.clip((rgb[:,:,0]-rgb[:,:,1])/(V+.03)*1.8,0,1)
rgb[:]=rgb*(1-.40*colored[:,:,None])+V[:,:,None]*.40*colored[:,:,None]
rgb*=np.array([.675,.74,.72]);rgb+=np.array([.028,.028,.032])*(1.-colored[:,:,None]);ec[:,:,:3]=np.clip(rgb,0,1)
eye=material('F77 | warm gray sclera, natural dark hazel',.310,.36,.25)
bind(eye,'Base Color',save_image('F77_faded_hazel_eye',ec,True),True);eyes.data.materials[0]=eye;eyes['human_bone']='Head'
# Relax the high angular brows along actual curved facial plane.
vs,fs,uv=fit('eyebrows/eyebrow009/eyebrow009','brow')
assert len(vs)==len(brow.data.vertices)
for v,p in zip(brow.data.vertices,vs):v.co=p
brow['human_bone']='Head'
lash=material('F77 | fine natural lashes',.83,.24,.31)
bind(lash,'Base Color',get(file('eyelashes/eyelashes02/eyelashes02.png')),True)
add('F77_27 | fitted natural lashes',*fit('eyelashes/eyelashes02/eyelashes02','lash'),lash)
hc=rgba(get(file('hair/short04/short04_diffuse.png')))
hc[:,:,:3]=hc[:,:,:3]*np.array([.62,.49,.40])+.004
hm=material('F77 | natural tobacco-black textured hair',.765,.19,.28)
bind(hm,'Base Color',save_image('F77_short04_chestnut_hair',hc,True),True)
add('F77_28 | short brushed crop and fitted hairline',*fit('hair/short04/short04','hair'),hm)
# Face implant fits to the new skin and moves with the skinned head.
from mathutils.bvhtree import BVHTree
body.data.calc_loop_triangles()
tree=BVHTree.FromPolygons([v.co.copy() for v in body.data.vertices],[tuple(t.vertices) for t in body.data.loop_triangles],all_triangles=True)
bases={}
for k in ('F77_07','F77_08','F77_09'):
 part=next(o for o in coll.objects if o.name.startswith(k));part['human_bone']='Head'
 for i,v in enumerate(part.data.vertices):
  q=v.co.copy(); q.z-=.0055;hit,_,_,_=tree.ray_cast(q+Vector((.12,0,0)),Vector((-1,0,0)),.23)
  if hit:v.co=hit+Vector(({'F77_07':.0010,'F77_08':.00165,'F77_09':.00225}[k],0,0))
for o in sc.objects:
 if o.type=='CAMERA' and o.name.startswith('F77_PORTRAIT'):
  o.location=(.22,-1.23,1.72);o.rotation_euler=(Vector((0,-.055,1.651))-o.location).to_track_quat('-Z','Y').to_euler()
 if o.type=='LIGHT' and o.name.startswith('Edge strip'):o.data.energy*=.68
assert sum((body.data.vertices[j].co-before[j]).length>1e-8 for j,i in enumerate(idx) if pz(raw[i]).z<=1.467)==0
for m in coll.objects:
 if m.type=='MESH':m.data.update()
print('HEAD-ONLY lib save',sc.name,len(coll.objects),len(body.data.vertices),flush=True)
bpy.data.libraries.write(str(P),{sc},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=old_active


