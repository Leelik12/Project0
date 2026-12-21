"""Reproducible art source for the human route courier. Blender 5; run via Blender MCP or batch.
Human, hair, eye, boot and field-jacket meshes & photo-textures: MakeHuman CC0.
Original: reshaping, tailored courier bag/strap/printed seal, palette, temple implant & integration."""
import bpy, math, os, re, json, zipfile, struct, zlib, binascii, collections, mathutils, sys
from pathlib import Path
from mathutils import Vector, Quaternion
from mathutils.kdtree import KDTree
import numpy as np
from math import sin,cos,pi
P=Path(__file__).absolute().parent
R=P.parents[1]; S=R/'ArtSource/HumanCast/Shared'; A=R/'Assets/_Project/Resources/ChromePlayer'
Z=zipfile.ZipFile(S/'makehuman_system_assets_cc0.zip')
prefix='Courier Source | '
def wb(k):return Z.read(k)
def zs(k):return wb(k).decode('utf-8',errors='replace')
def obj(text):
 v=[];uv=[];fs=[]
 for line in text.splitlines():
  a=line.split()
  if not a:continue
  if a[0]=='v':v.append(tuple(map(float,a[1:4])))
  elif a[0]=='vt':uv.append(tuple(map(float,a[1:3])))
  elif a[0]=='f':fs.append([(int(t.split('/')[0])-1,int(t.split('/')[1])-1) for t in a[1:]])
 return v,uv,fs
land=json.loads((S/'hm08_landmarks.json').read_text()); srcC=land['source_transform']
j={x:Vector(y) for x,y in land['joint_centers'].items()}
def xf(v):return Vector((v[0]*srcC['scale'],-v[2]*srcC['scale'],(v[1]-srcC['source_floor_y'])*srcC['scale']))
skin= obj((S/'hm08_body.obj').read_text()); skv=[Vector(t) for t in skin[0]]
for i,dx,dy,dz in json.loads((S/'hm08_faces.json').read_text())['displacements']['OPERATOR']:skv[i]+=Vector((dx,dy,dz))
src=[list(map(float,l.split()[1:4])) for l in (S/'hm08_source.obj').read_text().splitlines() if l.startswith('v ')]
vecs=json.loads((S/'hm08_weights17.json').read_text())['vertices']
kd=KDTree(len(skv))
for i,v in enumerate(skv):kd.insert(v,i)
kd.balance()
def autoweights(v):
 near=kd.find_n(v,4);o=collections.defaultdict(float)
 for _,i,d in near:
  for k,w in vecs[i].items():o[k]+=w/(.001+d*d*80)
 n=sum(o.values());return {k:w/n for k,w in o.items()}
def fit(key):
 directory=key.rsplit('/',1)[0]; n=key.split('/')[-1]; vv,uv,fs=obj(zs(key+'.obj')); meta=zs(key+'.mhclo').splitlines(); verts=[]; parse=False;co=[1.,1.,1.]
 for line in meta:
  a=line.split()
  if not a or a[0].startswith('#'):continue
  if a[0] in ('x_scale','y_scale','z_scale'):
   ii='xyz'.index(a[0][0]);co[ii]=abs(src[int(a[1])][ii]-src[int(a[2])][ii])/float(a[3])
  elif a[0]=='verts':parse=True
  elif parse:
   if not a[0].isdigit():
    if verts:break
    continue
   if len(a)==1:v=src[int(a[0])]
   elif len(a)==9:v=[sum(src[int(a[k])][ii]*float(a[k+3]) for k in range(3))+float(a[ii+6])*co[ii] for ii in range(3)]
   else:break
   verts.append(xf(v))
 if len(verts)!=len(vv):raise ValueError((key,len(verts),len(vv)))
 return verts,uv,fs
# Isolated data. Do not clear the user's active scene on the live MCP connection.
scene=bpy.data.scenes.new(prefix+'Studio')
oldscene=bpy.context.window.scene;bpy.context.window.scene=scene
bpy.context.preferences.filepaths.save_version=0
baseid='skins/middleage_asian_male/middleage_lightskinned_male_diffuse2.png'
suit='clothes/male_casualsuit05/male_casualsuit05';shoes='clothes/shoes02/shoes02'; hair='hair/short04/short04';brow='eyebrows/eyebrow007/eyebrow007';eye='eyes/high-poly/high-poly'
W,H=4096,2048
# Pixel regions use bottom-left convention; two-pixel gutters are edge-dilated.
tile={'skin':(0,0,2048,2048),'cloth':(2048,0,2048,1504),'hair':(2048,1504,640,544),'shoe':(2688,1504,576,544),'eye':(3264,1504,320,544),'brow':(3584,1504,256,544),'detail':(3840,1504,256,544)}
def loadpx(zpath,w,h):
 path=P/'CourierSource'/Path(zpath).name;path.parent.mkdir(parents=True,exist_ok=True)
 if not path.is_file():path.write_bytes(wb(zpath))
 im=bpy.data.images.load(str(path),check_existing=False);im.alpha_mode='CHANNEL_PACKED';im.colorspace_settings.name='Non-Color';im.scale(w,h)
 a=np.empty(w*h*4,np.float32);im.pixels.foreach_get(a);bpy.data.images.remove(im);return np.clip(a.reshape(h,w,4)*255+.5,0,255).astype(np.uint8)
def pwrite(path,a):
 def chunk(tag,data):return struct.pack('>I',len(data))+tag+data+struct.pack('>I',binascii.crc32(tag+data)&0xffffffff)
 h,w,c=a.shape
 raw=b''.join(b'\0'+v.tobytes() for v in a[::-1])
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6 if c==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(raw,4))+chunk(b'IEND',b''))
base=np.zeros((H,W,4),np.uint8);base[:,:,3]=255
normal=np.zeros((H,W,3),np.uint8);normal[:]=(128,128,255)
mask=np.zeros((H,W,4),np.uint8);mask[:]=(0,255,0,72)
diffs={'skin':baseid,'cloth':suit+'_diffuse.png','hair':hair+'_diffuse.png','shoe':shoes+'_diffuse.png','eye':'eyes/materials/bluegreen_eye.png','brow':brow+'.png'}
for k,filepath in diffs.items():
 x,y,w,h=tile[k]; px=loadpx(filepath,w-4,h-4)
 if k not in ('hair','brow','eye'):px[:,:,3]=255
 if k=='cloth':
  # Moss-green coat to dark petrol, retain stitched seams, lit ridges and denim.
  v=px[:,:,:3].astype(float);g=np.clip((v[:,:,1]-.5*(v[:,:,0]+v[:,:,2]))/12+.2,0,1)*np.clip((v[:,:,1]-v[:,:,2]+2)/10,0,1)
  v+=g[:,:,None]*np.array([-6,7,9]);px[:,:,:3]=v.clip(0,255).astype('u1')
 if k=='skin':
  # Film scan separation. Restore cheek/forehead detail and the nose-to-cheek color variation.
  v=px[:,:,:3].astype(float);soft=(v+np.roll(v,2,0)+np.roll(v,-2,0)+np.roll(v,2,1)+np.roll(v,-2,1))/5;v=v+(v-soft)*1.75;v=(v-108)*1.12+103;px[:,:,:3]=v.clip(0,255).astype('u1')
 if k=='cloth':
  v=px[:,:,:3].astype(float);v=(v-90)*1.09+83;px[:,:,:3]=v.clip(0,255).astype('u1')
 if k=='hair':
  v=px[:,:,:3].astype(float);px[:,:,:3]=(v*np.array([.80,.73,.68])).clip(0,255).astype('u1')
 base[y:y+h,x:x+w]=np.pad(px,((2,2),(2,2),(0,0)),'edge')
 mask[y:y+h,x:x+w,3]={'skin':100,'cloth':54,'hair':60,'shoe':72,'eye':187,'brow':80}[k]
 if k=='hair':
  v=px[:,:,:3].mean(axis=2);gy,gx=np.gradient(v);b=np.empty((h-4,w-4,3),dtype='u1');b[:,:,0]=np.clip(128-gx*1.35,67,191);b[:,:,1]=np.clip(128-gy*1.35,67,191);b[:,:,2]=252;normal[y:y+h,x:x+w]=np.pad(b,((2,2),(2,2),(0,0)),'edge')
 if k=='skin':
  v=px[:,:,:3].mean(axis=2);gy,gx=np.gradient(v);b=np.empty((h-4,w-4,3),dtype='u1');b[:,:,0]=np.clip(128-gx*1.25,92,163);b[:,:,1]=np.clip(128-gy*1.25,92,163);b[:,:,2]=253;normal[y:y+h,x:x+w]=np.pad(b,((2,2),(2,2),(0,0)),'edge')
 if k=='cloth':
  px=loadpx(suit+'_normal.png',w-4,h-4)[:,:,:3];normal[y:y+h,x:x+w]=np.pad(px,((2,2),(2,2),(0,0)),'edge')
  ao=loadpx(suit+'_ao.png',w-4,h-4)[:,:,0];mask[y:y+h,x:x+w,1]=np.pad(ao,((2,2),(2,2)),'edge')
# Small packed tile: eight custom textile/hardware swatches; cross weave and scuff roughness.
palette=[(60,40,36),(125,63,38),(183,137,68),(203,198,161),(37,44,40),(147,146,132),(40,28,23),(59,42,33)]
x0,y0,tw,th=tile['detail']; rng=np.random.default_rng(7633)
for i,rgb in enumerate(palette):
 w=tw//2;h=th//4;x=x0+i%2*w;y=y0+i//2*h; yy,xx=np.mgrid[0:h,0:w]
 grain=rng.normal(0,2.4,(h,w))+(np.sin(xx*2.)*np.cos(yy*1.6)+np.sin((xx+2*yy)*.7))*2.2
 px=np.clip(np.array(rgb)[None,None,:]+grain[:,:,None],0,255)
 base[y:y+h,x:x+w,:3]=px; mask[y:y+h,x:x+w,0]=170 if i==5 else 0; mask[y:y+h,x:x+w,3]=148 if i==5 else 64
 gy,gx=np.gradient(grain);normal[y:y+h,x:x+w,0]=np.clip(128-gx*.85,0,255);normal[y:y+h,x:x+w,1]=np.clip(128+gy*.85,0,255)
# Barycentric 3D beard-shadow and follicle print into existing UV faces, not a flat floating card.
vskin=np.array(skv);uvskin=np.array(skin[1]);skinpix=base[:2048,:2048,:3];rr=np.random.default_rng(7464);seed=rr.random((2048,2048),dtype=np.float32)
for polyf in skin[2]:
 for kk in range(1,len(polyf)-1):
  hp=[polyf[0],polyf[kk],polyf[kk+1]];vs=vskin[[x[0] for x in hp]]
  ctr=vs.mean(axis=0)
  if not (1.493<ctr[2]<1.637 and ctr[1]<-.066 and abs(ctr[0])<.091):continue
  us=2+uvskin[[x[1] for x in hp]]*2044;x0,y0=np.maximum(0,np.floor(us.min(axis=0)).astype(int));x1,y1=np.minimum(2047,np.ceil(us.max(axis=0)).astype(int))
  dx,dy=us[1]-us[0];ex,ey=us[2]-us[0];det=dx*ey-dy*ex
  if abs(det)<.01:continue
  y,x=np.mgrid[y0:y1+1,x0:x1+1];x=x+.5-us[0,0];y=y+.5-us[0,1]
  aa=(x*ey-y*ex)/det;bb=(dx*y-dy*x)/det;inside=(aa>=0)&(bb>=0)&(aa+bb<=1)
  pos=vs[0]+aa[:,:,None]*(vs[1]-vs[0])+bb[:,:,None]*(vs[2]-vs[0]);ax=abs(pos[:,:,0]);zz=pos[:,:,2];yy=pos[:,:,1]
  def sat(x):return np.clip(x,0,1)
  beard=sat((1.549+ax*.68-zz)*125)*sat((zz-1.497)*85)*sat((-.070-yy)*28)
  lip=sat((.032-ax)*190)*sat((zz-1.55)*350)*sat((1.573-zz)*340)
  beard*=1-lip
  patch=skinpix[y0:y1+1,x0:x1+1,:];seedpart=seed[y0:y1+1,x0:x1+1]
  vv=patch.astype(float);amount=beard*inside*(.10+.23*(seedpart>.80))
  patch[:]=np.clip(vv*(1-amount[:,:,None])+np.array([36,32,31])*amount[:,:,None],0,255).astype('u1')
for fn,a in [('Base',base),('Normal',normal),('Mask',mask)]:pwrite(A/('Operator_'+fn+'.png'),a)
del base,normal,mask
def tex(k,uv):
 x,y,w,h=tile[k];return ((x+2+np.clip(uv[0],0,1)*(w-4))/W,(y+2+np.clip(uv[1],0,1)*(h-4))/H)
def detailUV(cell,u,v):return tex('detail',((cell%2+.03+.94*u)/2,(cell//2+.03+.94*v)/4))
orig={'Torso':Vector((0,0,1.08)),'Pelvis':j['pelvis'],'Head':j['neck']}
mats={}
for sign,alpha,srcside in [(1,'L','l'),(-1,'R','r')]:
 lr='Left' if sign==1 else 'Right';P0=j[srcside+'-shoulder'];P1=j[srcside+'-elbow'];P2=j[srcside+'-hand']
 a=Vector((.184*sign,-.018,1.421));b=Vector((.249*sign,-.013,1.191));c=Vector((.282*sign,-.078,.958))
 h=j[srcside+'-upper-leg'];k=j[srcside+'-knee'];ank=j[srcside+'-ankle']
 hip=Vector((h.x*.92,h.y,h.z));knee=Vector((.108*sign,k.y,k.z));foot=Vector((.116*sign,ank.y,ank.z))
 for part,lp,op,rest,posed,old,new in [('UpperArm','UpperArm',P0,P1-P0,b-a,P0,a),('LowerArm','Forearm',P1,P2-P1,c-b,P1,b),('Hand','Glove',P2,P2-P1,c-b,P2,c),('UpperLeg','Thigh',h,k-h,knee-hip,h,hip),('LowerLeg','Shin',k,ank-k,foot-knee,k,knee),('Foot','Foot',ank,Vector((0,-1,0)),Vector((0,-1,0)),ank,foot)]:
  q=rest.rotation_difference(posed);mats[lr+part]=(q,old,new);orig[lp+alpha]=new
def pose(v,weights):
 out=Vector((0,0,0)); 
 for b,w in weights.items():
  if b in mats:
   q,old,new=mats[b];out+=(q@(v-old)+new)*w
  else:out+=v*w
 return out
def pname(w):
 k=max(w,key=w.get)
 if k in ('Head','Neck'):return 'Head'
 if k=='Hips':return 'Pelvis'
 if k in ('Spine','Chest'):return 'Torso'
 side='L' if k.startswith('Left') else 'R'; piece=k[4:] if side=='L' else k[5:]
 return {'UpperArm':'UpperArm','LowerArm':'Forearm','Hand':'Glove','UpperLeg':'Thigh','LowerLeg':'Shin','Foot':'Foot'}[piece]+side
parts={s:[[],[],[],{}] for s in orig}
def addface(p,verts,uv,keys=None):
 vs,fs,loops,cache=parts[p];inds=[]
 for ii,v in enumerate(verts):
  k=keys[ii] if keys else None
  if k is None or k not in cache:
   idx=len(vs);vs.append(tuple(v-orig[p]))
   if k is not None:cache[k]=idx
  else:idx=cache[k]
  inds.append(idx)
 fs.append(inds);loops.extend(uv)
def hidden(key):
 meta=zs(key+'.mhclo').split('delete_verts')
 if len(meta)<2:return set()
 # vertices listed on following numeric lines, ranges inclusive
 s=set()
 for line in meta[1].splitlines():
  if not line.strip() or line.strip()[0]=='#':continue
  if not line.strip()[0].isdigit():break
  for a,b in re.findall(r'(\d+)(?:\s*-\s*(\d+))?',line):
   s.update(range(int(a),int(b or a)+1))
 return s
hide=hidden(suit)|hidden(shoes)
ind=land['hm08_body_obj_zero_based_to_source_index']
def addmesh(mat,model,method,forced=None):
 vv,uvv,ff=model
 if mat=='skin':vv=skv;ww=vecs
 elif forced:ww=[{'Head':1.}]*len(vv)
 else:ww=[autoweights(v) for v in vv]
 vv2=[pose(v,w) for v,w in zip(vv,ww)]
 for f in ff:
  if mat=='eye' and all(uvv[t[1]][0]>.82 and uvv[t[1]][1]<.19 for t in f):continue # transparent cornea shell
  ids=[t[0] for t in f]; ctr=sum((vv[i] for i in ids),Vector((0,0,0)))/len(ids)
  if mat=='skin':
   if not(ctr.z>1.396 or (abs(ctr.x)>.358 and ctr.z>.79)):continue
   if sum(ind[i] in hide for i in ids)>=len(ids)-1:continue
  w=collections.defaultdict(float)
  for i in ids:
   for b,wt in ww[i].items():w[b]+=wt
  p=forced or pname(w)
  if mat=='cloth' and p.startswith('Glove'):p='Forearm'+p[-1]
  if mat=='cloth' and p=='Head':p='Torso'
  if mat=='skin' and p=='Torso' and ctr.z>1.415:p='Head'
  if mat=='shoe' and p.startswith('Shin') and ctr.z<.125:p='Foot'+p[-1]
  addface(p,[vv2[i] for i in ids],[tex(mat,uvv[t[1]]) for t in f],[(mat,i) for i in ids])
 return vv2
cv=addmesh('cloth',fit(suit),None);addmesh('shoe',fit(shoes),None);addmesh('skin',skin,None)
hairmesh=fit(hair)
for n,mesh in [('eye',fit(eye)),('hair',hairmesh),('brow',fit(brow))]:addmesh(n,mesh,None,'Head')

from mathutils.bvhtree import BVHTree
def tree(partnames):
 V=[];F=[]
 for pn in partnames:
  vs,fs,_,_=parts[pn];off=len(V);V.extend(Vector(v)+orig[pn] for v in vs);F.extend([[i+off for i in f] for f in fs])
 return BVHTree.FromPolygons(V,F)
bodytree=tree(['Torso','Pelvis','UpperArmL','UpperArmR']);headtree=tree(['Head'])
def front(x,z,offset=.003):
 hit=bodytree.ray_cast(Vector((x,-1.,z)),Vector((0,1,0)),2.)[0]
 if hit is None:return -.095-offset
 return hit.y-offset
uid=0
def poly(p,vs,faces,cell,uv=None):
 global uid
 uid+=1
 for f in faces:
  coords=uv if uv and len(uv)==len(f) else [(0,0),(1,0),(1,1),(0,1)][:len(f)] if len(f)<=4 else [(0.5+.45*cos(i*2*pi/len(f)),.5+.45*sin(i*2*pi/len(f))) for i in range(len(f))]
  addface(p,[Vector(vs[i]) for i in f],[detailUV(cell,*c) for c in coords],[(uid,i) for i in f])
def line(p,pts,r,cell,n=7):
 vs=[];ff=[];vs_pts=[Vector(i) for i in pts]
 for i,v in enumerate(vs_pts):
  tang=(vs_pts[min(len(pts)-1,i+1)]-vs_pts[max(0,i-1)]).normalized();a=tang.cross(Vector((0,1,0)))
  if a.length<.05:a=tang.cross(Vector((0,0,1)))
  a.normalize();b=tang.cross(a).normalized()
  for k in range(n):vs.append(v+r*(a*cos(k*2*pi/n)+b*sin(k*2*pi/n)))
  if i:
   for k in range(n):ff.append([(i-1)*n+k,(i-1)*n+(k+1)%n,i*n+(k+1)%n,i*n+k])
 poly(p,vs,ff,cell)
def strapline(x,z,dep=.008):
 return Vector((x,front(x,z,dep),z))
# Continuous canvas belt across jacket; every strip and stitched edge conforms to real cloth.
path=[(-.117,1.435),(-.113,1.403),(-.099,1.37),(-.079,1.325),(-.062,1.292),(-.034,1.25),(-.009,1.212),(.023,1.17),(.047,1.129),(.081,1.088),(.104,1.05),(.132,1.016),(.139,.992)]
def strapuv(x,z,d,dy):return Vector((x,front(x,z,dy),z))+d
rows=[];wt=.024
for i,(x,z) in enumerate(path):
 tangent=Vector((path[min(len(path)-1,i+1)][0]-path[max(0,i-1)][0],0,path[min(len(path)-1,i+1)][1]-path[max(0,i-1)][1])).normalized();lat=Vector((-tangent.z,0,tangent.x))
 row=[]
 for f in [-1,-.82,-.65,0,.65,.82,1]:
  pt=Vector((x,0,z))+lat*wt*f;row.append(strapline(pt.x,pt.z,.010+(.002 if abs(f)<.9 else 0)))
 rows.append(row)
# Wrap the actual shoulder's top; no floating or abruptly cut strap end at the clavicle.
cap=[];yend=rows[0][3].y+.012
for sy in np.linspace(.075,yend,16):
 row=[]
 for f in [-1,-.82,-.65,0,.65,.82,1]:
  xx=-.117+f*wt
  hit=bodytree.ray_cast(Vector((xx,sy,1.65)),Vector((0,0,-1)),.28)[0]
  if hit is None:break
  row.append(Vector((xx,sy,hit.z+.0035+(.0015 if abs(f)<.9 else 0))))
 if len(row)==7:cap.append(row)
rows=cap+rows
for a,b in zip(rows,rows[1:]):
 for i in range(len(a)-1):poly('Torso',[a[i],a[i+1],b[i+1],b[i]],[[0,1,2,3]],0 if i in (0,5) else 4)
for t in [1,5]:
 for a,b in zip(rows,rows[1:]):
  for f in np.arange(0.,1.,.28):line('Torso',[a[t].lerp(b[t],f)+Vector((0,-.001,0)),a[t].lerp(b[t],min(1,f+.16))+Vector((0,-.001,0))],.00065,2,5)
# Box stitching, stamped route codes and silkscreen scan bars physically lie against the bag.
def bagp(u,v,d=0):
 x=.076+u*.098+v*.019;z=1.006+v*.059-u*.020
 return Vector((x,front(x,z,.009)-.035-.009*(1-u*u)*(1-v*v)-d,z))
shape=[(-.87,-.79),(-.67,-1),(.78,-.96),(1,-.71),(.96,.72),(.72,.99),(-.81,.94),(-1,.62)]
def pouch(scale,depth,cell):
 rows=[[bagp(u*sc,v*sc,dy) for u,v in shape] for sc,dy in [(scale*.83,-.032),(scale,-.019),(scale,depth-.006),(scale*.94,depth)]]
 vs=sum(rows,[]);ff=[]
 for j in range(len(rows)-1):
  for i in range(len(shape)):ff.append([j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i])
 ff.append(list(range(24,32)));poly('Torso',vs,ff,cell)
pouch(1.0,0,1)
for e in range(8):
 a=np.array(shape[e])*.875;b=np.array(shape[(e+1)%8])*.875;line('Torso',[bagp(*q,.0015) for q in [a,(a+b)*.5,b]],.0014,0)
for a,b in [((-.82,.20),(.85,.20)),((-.74,.29),(.81,.29))]:
 line('Torso',[bagp(*(np.array(a)*(1-t)+np.array(b)*t),.0025) for t in np.linspace(0,1,12)],.0018,4)
def bpatch(x,z,w,h,cell,depth=.005):
 us=[(x-w*.5,z-h*.5),(x+w*.5,z-h*.5),(x+w*.5,z+h*.5),(x-w*.5,z+h*.5)]
 poly('Torso',[bagp(*q,depth) for q in us],[[0,1,2,3]],cell)
bpatch(-.32,-.28,.65,.29,3,.006)
for i in range(14):bpatch(-.61+i*.035,-.26,.012+(i%3)*.003,.166,4,.0068)
bpatch(.43,-.26,.23,.29,2,.006)
def chestcorner(u,v):
 x=.102+.043*u;z=1.332+.020*v
 return Vector((x,front(x,z,.005),z))
def chestpatch(u0,v0,u1,v1,cell,depth=0):
 poly('Torso',[chestcorner(u,v)+Vector((0,-depth,0)) for u,v in [(u0,v0),(u1,v0),(u1,v1),(u0,v1)]],[[0,1,2,3]],cell)
chestpatch(-1,-.60,1,.60,4);chestpatch(-.92,-.47,-.65,.47,1,.0008)
# Two rows of print on a die-cut dispatch tag.
for ix,row in enumerate(('1110011101110111010','1010010101010101010','1010010101010101010','1110011101110101010')):
 for iy,bit in enumerate(row):
  if bit=='1':
   u=-.60+iy*.079;v=.38-ix*.19;chestpatch(u,v-.15,u+.065,v,3,.0018)
for s in [-1,1]:
 for z in [1.32,1.342]:
  x=.102+s*.038;spot=Vector((x,front(x,z,.006),z));line('Torso',[spot,spot+Vector((0,-.0012,0))],.00145,5,8)
# Single transit chip at left temple, thin dark bed and inlaid copper data trace.
def temple(y,z,off):
 hit=headtree.ray_cast(Vector((.28,y,z)),Vector((-1,0,0)),.35)[0]
 if hit is None:return Vector((.076+off,y,z))
 return Vector((hit.x+off,y,z))
PTH=[(-.124,1.634),(-.119,1.639),(-.102,1.640),(-.095,1.635),(-.096,1.626),(-.085,1.620),(-.069,1.619)]
line('Head',[temple(y,z,.0018) for y,z in PTH],.0018,4,8)
line('Head',[temple(y,z,.0031) for y,z in PTH[:-1]],.0008,5,8)
for y,z in [(-.124,1.634),(-.069,1.619)]:
 line('Head',[temple(y,z,.0005),temple(y,z,.0026)],.0030,5,16)
# Combed individual fibers follow the fitted cap, blending the coarse found mesh cards.
hn=hairmesh[0]; hfaces=[[v[0] for v in f] for f in hairmesh[2]]
hairtree=BVHTree.FromPolygons(hn,hfaces)
seed=np.random.default_rng(411)
taken=0
for i in range(6000):
 if taken>1150:break
 # Radial sample of the visible hairline, crown and sideburns (no stray fibers across the face).
 ph=seed.uniform(-pi,pi);el=seed.uniform(-.45,pi*.49)
 outward=Vector((cos(el)*sin(ph),cos(el)*cos(ph),sin(el))).normalized()
 center=Vector((0,-.077,1.663));start=center+outward*.3
 hit,n,_,_=hairtree.ray_cast(start,-outward,.28)
 if hit is None or hit.z<1.589 or (hit.y<-.120 and hit.z<1.661):continue
 if abs(hit.x)>.068 and hit.z<1.64 and hit.y<-.109:continue
 if n.dot(hit-center)<0:n=-n
 # Flow from forelock toward nape with mild sweep from the side part. Salient flyaways are rare.
 pts=[];ns=[];step=seed.uniform(.0028,.0068);height=seed.uniform(.0003,.0018);width=seed.uniform(.00016,.00043)
 for kk in range(8):
  look=Vector((.12+.09*sin(ph),1.0,-.15-(hit.y+.10)*5.))
  direction=look-n*look.dot(n)
  if direction.length<.05:break
  direction.normalize();pts.append(hit+n*(height*(.45+.5*sin(pi*kk/7))));ns.append(n.copy())
  target=hit+direction*step
  h,nn,_,dd=hairtree.find_nearest(target)
  if h is None or dd>.007 or h.z<1.575 or (h-hit).length>step*1.8:break
  if nn.dot(h-center)<0:nn=-nn
  hit,n=h,nn
 if len(pts)<4:continue
 vs=[];faces=[]
 for kk,(q,norm) in enumerate(zip(pts,ns)):
  d=(pts[min(kk+1,len(pts)-1)]-pts[max(0,kk-1)]).normalized();side=d.cross(norm).normalized()
  w=width*max(.06,sin((kk+.2)*pi/(len(pts)-.55)) if kk<len(pts)-1 else .09)
  vs.extend([q+side*w,q-side*w])
  if kk:faces.append((kk*2-2,kk*2-1,kk*2+1,kk*2))
 poly('Head',vs,faces,6 if seed.random()<.77 else 7);taken+=1

def bpy_mat():
 mat=bpy.data.materials.new('Route courier | cotton, skin and tempered glass');mat.use_nodes=True
 tr=mat.node_tree; shader=tr.nodes.get('Principled BSDF')
 def texnode(s,non):
  node=tr.nodes.new('ShaderNodeTexImage');image=bpy.data.images.load(str(A/('Operator_'+s+'.png')),check_existing=False);image.alpha_mode='CHANNEL_PACKED'
  if non:image.colorspace_settings.name='Non-Color'
  node.image=image;return node
 b=texnode('Base',False);norm=texnode('Normal',True);m=texnode('Mask',True)
 tr.links.new(b.outputs['Color'],shader.inputs['Base Color'])
 cmp=tr.nodes.new('ShaderNodeMath');cmp.operation='GREATER_THAN';cmp.inputs[1].default_value=.31;tr.links.new(b.outputs['Alpha'],cmp.inputs[0]);tr.links.new(cmp.outputs[0],shader.inputs['Alpha'])
 nm=tr.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.65;tr.links.new(norm.outputs['Color'],nm.inputs['Color']);tr.links.new(nm.outputs['Normal'],shader.inputs['Normal'])
 sep=tr.nodes.new('ShaderNodeSeparateColor');tr.links.new(m.outputs[0],sep.inputs[0]);tr.links.new(sep.outputs[0],shader.inputs['Metallic'])
 inv=tr.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;tr.links.new(m.outputs['Alpha'],inv.inputs[1]);tr.links.new(inv.outputs[0],shader.inputs['Roughness'])
 for node in [b,norm,m]:node.image.pack()
 return mat
mat=bpy_mat(); assets=[]
for s,(vs,fs,uv,cache) in parts.items():
 prior=bpy.data.objects.get('P_'+s)
 if prior is not None and any(sc.name.startswith(prefix) for sc in prior.users_scene):prior.name='Old studio '+s
 mesh=bpy.data.meshes.new('P_'+s);mesh.from_pydata(vs,[],fs);mesh.update()
 layer=mesh.uv_layers.new(name='CourierAtlas');layer.data.foreach_set('uv',np.asarray(uv,np.float32).ravel());mesh.polygons.foreach_set('use_smooth',np.ones(len(fs),dtype=bool))
 ob=bpy.data.objects.new('P_'+s,mesh);scene.collection.objects.link(ob);ob.location=orig[s];mesh.materials.append(mat);assets.append(ob)
# If another Blender file has P_ meshes, exporting from a freshly loaded background worker avoids suffixes.
if any(ob.name !='P_'+k for k,ob in zip(parts,assets)):raise ValueError('Name clash from unrelated open file; run this source in a clean Blender file.')

for a in assets:a.select_set(True)
bpy.context.view_layer.objects.active=assets[0];bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(A/'Operator.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP',bake_space_transform=True)
# Keep Unity import settings/GUIDs and the one-material contract, but let alpha-cut hair strands work.
matfile=A/'OperatorWeave.mat';t=matfile.read_text()
t=t.replace('  m_ValidKeywords:\n','  m_ValidKeywords:\n  - _ALPHATEST_ON\n') if '_ALPHATEST_ON' not in t else t
t=t.replace('_AlphaClip: 0','_AlphaClip: 1').replace('_Cutoff: 0.5','_Cutoff: 0.31').replace('m_CustomRenderQueue: -1','m_CustomRenderQueue: 2450').replace('RenderType: Opaque','RenderType: TransparentCutout');matfile.write_text(t)
for n in ('Base','Normal'):
 f=A/('Operator_'+n+'.png.meta');t=f.read_text()
 if n=='Base':t=t.replace('alphaUsage: 0','alphaUsage: 1').replace('alphaIsTransparency: 0','alphaIsTransparency: 1')
 f.write_text(t.replace('maxTextureSize: 2048','maxTextureSize: 4096'))
def light(label,loc,target,w,color,size):
 data=bpy.data.lights.new(label,'AREA');data.energy=w;data.color=color;data.shape='DISK';data.size=size
 ob=bpy.data.objects.new(label,data);scene.collection.objects.link(ob);ob.location=loc;ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
light('Broad daylight',(1.25,-2.30,2.95),(0,0,1.13),118,(1,.84,.69),1.45)
light('Cool fill',(-1.85,-1.7,1.85),(0,0,1.08),73,(.62,.76,1),2.05)
light('Edge strip',(-.74,.81,2.35),(0,0,1.15),85,(.82,.91,1),1.04)
light('Bounce',(.65,-.7,.45),(0,0,1.3),9,(.77,.75,1),1.0)
world=bpy.data.worlds.new('Courier graphite studio');world.use_nodes=True;world.node_tree.nodes.get('Background').inputs[0].default_value=(.22,.25,.28,1);world.node_tree.nodes.get('Background').inputs[1].default_value=.19;scene.world=world
def camera(n,loc,tgt,sz):
 d=bpy.data.cameras.new(n);o=bpy.data.objects.new(n,d);scene.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(tgt)-o.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=sz;return o
full=camera('01 Full | Transit courier',(.73,-3.3,1.44),(0,-.05,.91),1.98)
detail=camera('02 Detail | Cut and delivery stamp',(.85,-2.4,1.47),(0,-.07,1.20),.97)
face=camera('03 Portrait | Temple jack',(.72,-2.35,1.73),(0,-.085,1.59),.48)
scene.camera=full;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True;scene.render.resolution_x=720;scene.render.resolution_y=920;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='AgX'
bpy.data.libraries.write(str(P/'HumanTransitCourier.blend'),{scene},fake_user=True,compress=True)
print('COURIER_VERIFIED',len(assets),sum(len(f)-2 for p in parts.values() for f in p[1]),'triangles',str(P/'HumanTransitCourier.blend'))
bpy.context.window.scene=oldscene

