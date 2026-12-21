from pathlib import Path
import bpy, zipfile, re, json, math, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi
P=Path(__file__).resolve().parent; S=P.parent/'Shared'; T=P/'Surface'
zipf=zipfile.ZipFile(S/'makehuman_system_assets_cc0.zip')
def ztext(k):return zipf.read(k).decode('utf8',errors='replace')
def obj(text):
 v=[];t=[];f=[];ft=[];g=[];group=''
 for l in text.splitlines():
  a=l.split()
  if not a:continue
  if a[0]=='v':v.append(tuple(map(float,a[1:4])))
  elif a[0]=='vt':t.append(tuple(map(float,a[1:3])))
  elif a[0]=='g':group=a[1] 
  elif a[0]=='f':
   s=[x.split('/') for x in a[1:]]; f.append(tuple(int(x[0])-1 for x in s));ft.append(tuple(int(x[1])-1 if len(x)>1 and x[1] else 0 for x in s));g.append(group)
 return np.array(v),t,f,ft,g
src,t,f,ft,g=obj((S/'hm08_source.obj').read_text('utf8')); base=src.copy()
for nm,w in [('asian-female-young',.75),('caucasian-female-young',.25),('universal-female-young-averagemuscle-averageweight',1)]:
 for l in (P/(nm+'.target')).read_text().splitlines():
  a=l.split()
  if len(a)==4 and a[0].isdigit(): base[int(a[0])]+=w*np.array([float(i) for i in a[1:]])
ids=json.loads((S/'hm08_landmarks.json').read_text())['hm08_body_obj_zero_based_to_source_index']
floor=base[ids,1].min();scale=1.71/(base[ids,1].max()-floor)
def xf(ar):
 ar=np.asarray(ar); return np.stack((ar[:,0]*scale,-ar[:,2]*scale,(ar[:,1]-floor)*scale),axis=-1)
extras=json.loads((S/'hm08_faces.json').read_text())['displacements']['RUNNER']
for ii,x,y,z in extras:base[ids[ii]]+=np.array((x,z,-y))/scale
# Adult Runner face pass: closed neutral lips, eyelid weight and restrained asymmetry.
# Applied only on the morphable human face above the neck seam, not on the jacket, skin below or handed prosthesis.
pre_face_base=base.copy()
vv=xf(base[ids]);x,y,z=vv.T; ax=np.abs(x);side=np.sign(x)
def bell(q,w):return np.exp(-.5*(q/w)**2)
def eased(a,b,u):
 w=np.clip((u-a)/(b-a),0,1);return w*w*(3-2*w)
eligible=(z>1.483)*(y<-.048)*eased(1.483,1.51,z)
eye_x=bell(ax-.0304,.012)*eased(.008,.015,ax)*(1-eased(.046,.060,ax))
front=eased(.117,.139,-y)
upper=eye_x*bell(z-(1.6019+side*.00038),.0042)*front
lower=eye_x*bell(z-(1.5916+side*.00035),.0035)*front
# Upper lids move down over the top of each iris. Keep tissue volume over the eyeball.
dz=(-.00205*upper+.00072*lower)*(1+side*.083)
dy=-.00054*upper+.00018*lower
oral=bell(x,.024)*bell(z-1.526,.011)*eased(.128,.148,-y)
dz+=oral*np.tanh((1.5272-z)/.0025)*.00082
corner=bell(ax-.025,.008)*bell(z-1.527,.010)*eased(.103,.138,-y)
dz+=corner*(.00016-.00102*side)
dy+=oral*(.00185+.00056*bell(z-1.533,.006))
# Preserve soft mass in the cheek and taper the lower chin imperceptibly at each corner.
cheek=bell(ax-.047,.020)*bell(z-1.566,.021)*eased(.080,.121,-y)
dy-=cheek*(.0017-.00025*side)
bridge=bell(x,.011)*bell(z-1.579,.015)*eased(.124,.143,-y)
dy-=.00135*bridge
dx=-x*.020*bell(z-1.639,.026) + .0013*side*bell(ax-.043,.014)*bell(z-1.578,.020)
dx+=.00082*bell(x,.013)*bell(z-1.554,.027)
brow=bell(ax-.030,.021)*bell(z-1.615,.014)*eased(.092,.13,-y)
dz+=brow*(.0007+side*.00070)
base[ids]+=np.stack((dx,dz,-dy),axis=-1)*eligible[:,None]/scale
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
coll=bpy.data.collections.new('Runner_Export');sc.collection.children.link(coll)
rigref=bpy.data.collections.new('REFERENCE_NO_EXPORT');sc.collection.children.link(rigref)
def mat(name,pic=None,rough=.52,metal=0,color=(.2,.2,.2),nmap=None,alpha=False,sub=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1)
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal;bs.inputs['Subsurface Weight'].default_value=sub
 if sub:bs.inputs['Subsurface Scale'].default_value=.0009
 if pic:
  tx=m.node_tree.nodes.new('ShaderNodeTexImage'); tx.image=bpy.data.images.load(str(T/pic),check_existing=True);tx.label='Base Color';m.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
  if alpha:m.node_tree.links.new(tx.outputs['Alpha'],bs.inputs['Alpha']);m.surface_render_method='DITHERED';m.use_transparency_overlap=False
 if nmap:
  tx=m.node_tree.nodes.new('ShaderNodeTexImage');tx.image=bpy.data.images.load(str(T/nmap),check_existing=True);tx.image.colorspace_settings.name='Non-Color';no=m.node_tree.nodes.new('ShaderNodeNormalMap');no.inputs['Strength'].default_value=.62;m.node_tree.links.new(tx.outputs['Color'],no.inputs['Color']);m.node_tree.links.new(no.outputs['Normal'],bs.inputs['Normal'])
 return m
def mesh(name,verts,uv,faces,uvfaces,m,coll=coll):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(q) for q in verts],[],faces);me.update();o=bpy.data.objects.new(name,me);coll.objects.link(o)
 for poly in me.polygons:poly.use_smooth=True
 if len(uv)>0:
  layer=me.uv_layers.new(name='UVMap')
  for uvf,poly in zip(uvfaces,me.polygons):
   for j,ix in zip(poly.loop_indices,uvf):layer.data[j].uv=uv[ix]
 if m:me.materials.append(m)
 return o
def fit(prefix,name,m,fitting=None):
 shape=base if fitting is None else fitting
 short=prefix.split('/')[-1]; text=ztext(prefix+'/'+short+'.mhclo')
 raw,uv,fc,ftc,_=obj(ztext(prefix+'/'+short+'.obj'))
 sca=np.ones(3); refs=[]; deleted=set();mode=''
 for line in text.splitlines():
  q=line.split()
  if not q:continue
  if q[0] in ('x_scale','y_scale','z_scale'):
   ax='xyz'.index(q[0][0]);sca[ax]=abs(shape[int(q[1]),ax]-shape[int(q[2]),ax])/float(q[3])
  elif q[0]=='verts':mode='verts'
  elif q[0]=='delete_verts':mode='delete'
  elif q[0].isdigit() and mode=='verts':
   if len(q)==1: refs.append(shape[int(q[0])])
   elif len(q)==9:refs.append(np.array([float(x) for x in q[3:6]])@shape[[int(x) for x in q[:3]]]+np.array([float(x) for x in q[6:9]])*sca)
   else:raise ValueError((name,q))
  elif mode=='delete':
   for k in re.findall(r'(\d+)\s*-\s*(\d+)|(\d+)',line):
    if k[2]:deleted.add(int(k[2]))
    else:deleted.update(range(int(k[0]),int(k[1])+1))
 assert len(refs)==len(raw),(name,len(refs),len(raw))
 o=mesh(name,xf(refs),uv,fc,ftc,m);return o,deleted
skin=mat('RL07 / human skin','RL07_SkinAlbedo.png',rough=.53,sub=.07,nmap='RL07_SkinMicroNormal.png')
active=mat('RL07 / charcoal ribbing and sunset compression jersey','RL07_RaceLayers.png',.7,nmap='female_sportsuit01_normal.png')
nylon=mat('RL07 / oxblood nylon and washed denim','RL07_FadedOxbloodJacket.png',.61,nmap='male_casualsuit05_normal.png')
hair=mat('RL07 / garnet hair cards','RL07_SmokyAuburnHair.png',.52,alpha=True)
brow=mat('RL07 / eyebrows','RL07_SoftBrows.png',.68,alpha=True);lash=mat('RL07 / lashes','RL07_SoftLashes.png',.65,alpha=True); eye=mat('RL07 / iris and sclera','RL07_HazelEyes.png',.235,alpha=False)
foot=mat('RL07 / reflective street trainers','RL07_RubberSole.png',.60)
jersey,de1=fit('clothes/female_sportsuit01','RL07.Compression crop jersey and sprint leggings',active,pre_face_base)
coat,_=fit('clothes/male_casualsuit05','RL07.Reworked down jacket, layers and jeans',nylon,pre_face_base)
# Keep only the actual down jacket island. Preserve its real upper lapels, leather hems and zipper.
import bmesh
def keep_islands(ob,seeds):
 bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table();seen=set();todo=[bm.verts[i] for i in seeds]
 while todo:
  v=todo.pop()
  if v in seen:continue
  seen.add(v);todo.extend(e.other_vert(v) for e in v.link_edges)
 bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in seen],context='VERTS')
 bm.to_mesh(ob.data);bm.free();ob.data.update()
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
keep_islands(coat,[236])
# Keep the entire front and both original tailored sleeves. Fit the jacket without slicing at chest height.
for v in coat.data.vertices:
 x,y,z=v.co
 vx=1.056 if abs(x)<.22 else 1.015
 v.co.x*=vx;v.co.y=(y+.025)*1.06-.025
 # Resize panel length independently of sleeves, preserving the original hem and arm mobility.
 if z<1.064 and abs(x)<.245:
  v.co.z += (1.064-z)*.348*(1-smooth((abs(x)-.212)/.033))
coat.name='RL07.Closed full-sleeve racing jacket'
bm=bmesh.new();bm.from_mesh(coat.data)
def boundary_group(bm,side):
 # The real cuff mouth in this .mhclo is the extremal enclosed boundary loop.
 seen=set();loops=[]
 for seed in [e for e in bm.edges if e.is_boundary]:
  if seed in seen:continue
  order=[seed];seen.add(seed);cur=[seed]
  while cur:
   e=cur.pop()
   for v in e.verts:
    for adj in v.link_edges:
     if adj.is_boundary and adj not in seen:seen.add(adj);cur.append(adj);order.append(adj)
  ctr=sum((v.co for v in set(v for e in order for v in e.verts)),Vector((0,0,0)))/len(set(v for e in order for v in e.verts))
  loops.append((ctr,order))
 matches=[(ct,group) for ct,group in loops if side*ct.x>.32]
 if not matches:return []
 center,path=max(matches,key=lambda item:side*item[0].x)
 return [(e.verts[0].co.copy(),e.verts[1].co.copy()) for e in path]
cuffs=[boundary_group(bm,k) for k in (-1,1)]
bm.free()
# Remove the separate vivid jersey top that occluded the lapels and seam. Keep real UV compression trousers.
keep_islands(jersey,[871]);jersey.name='RL07.Compression sprint trousers'
for v in jersey.data.vertices:
 x,y,z=v.co
 if .69<z<1.10:
  v.co.x=x*1.042;v.co.y=(y+.035)*1.074-.035
shoe,de2=fit('clothes/shoes06','RL07.Trainers',foot,pre_face_base); hairstyle,_=fit('hair/ponytail01','RL07.Garnet tied street ponytail',hair)
keep_islands(shoe,[0,4])
eyes,_=fit('eyes/high-poly','RL07.Eyes',eye); brows,_=fit('eyebrows/eyebrow001','RL07.Brows',brow); lashes,_=fit('eyelashes/eyelashes02','RL07.Lashes',lash)
# Remove the two transparent cornea-shell islands (245 faces each) from the authored CC0 high-poly asset.
# The textured globe stays opaque with physically shaded specular; the former masked shell cannot turn black in Unity.
keep_islands(eyes,[265,797])
# Small binocular depth correction: do not flatten the texture onto the lids.
en=eye.node_tree.nodes.get('Principled BSDF');en.inputs['Specular IOR Level'].default_value=.31
for v in eyes.data.vertices:
 v.co.y += .00026
 v.co.z += .00048 if v.co.x<0 else .00019
# Gather the frontal strands with a soft off-centre hairline, rather than a hard pasted hair cap.
for v in hairstyle.data.vertices:
 x,y,z=v.co
 ff=eased(.052,.098,-y)*bell(z-1.653,.019)*bell(x+.022,.046)
 v.co.z-=.0046*ff
 v.co.x+=.0023*ff
 v.co.y-=.0038*ff
ind={j:i for i,j in enumerate(ids)}
allbody=[i for i,q in enumerate(g) if q=='body']
def joint(name):
 sel={j for i,q in enumerate(g) if q=='joint-'+name for j in f[i]}
 assert sel,name
 return Vector(xf(base[sorted(sel)]).mean(axis=0))
Lw=joint('l-hand');Le=joint('l-elbow');arm=(Lw-Le).normalized()
def is_prosthesis(c):
 c=Vector(c)
 return c.x>.37 and (c-Lw).dot(arm)>-.012
# Sleeves define visibility, not X or Z alone: preserve human neck and right hand while hiding all skin under fabric.
def is_under_jacket(c):
 x,y,z=c
 if abs(x)<.26 and .90<z<1.373:return True
 if abs(x)<.16 and z<1.379:return True
 if abs(x)>.18 and z<1.448:
  marker=Vector((abs(x),y,z))
  if (marker-Lw).dot(arm)<.009 and (marker-Le).length<.271:return True
 return False
def skinobj(name,sel,coll):
 return mesh(name,xf(base[ids]),t,[tuple(ind[k] for k in f[i]) for i in sel],[ft[i] for i in sel],skin,coll)
ref=skinobj('Runner_AnatomyBindReference',allbody,rigref);ref.hide_render=True;ref.hide_viewport=True;sc['human_joint_source_object']=ref.name
# Do not leave any torso, soles or denim-only skin protrusions. Keep complete original hands and head.
def keep_skin(i):
 if set(f[i]) <= (de1|de2):return False
 c=xf(base[list(f[i])]).mean(axis=0)
 return not (c[2]<.897 and abs(c[0])<.345) and not is_under_jacket(c) and not is_prosthesis(c)
body=skinobj('RL07.Face, neck, hands and skin',[i for i in allbody if keep_skin(i)],coll)
def bvh(o):return BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons])
# Trim fringe around the pupil by hand; preserve the hair card's authored UV and scalp attachment.
hair.node_tree.nodes.get('Principled BSDF').inputs['Specular IOR Level'].default_value=.18
hair.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.64
skinb=bvh(ref); shellb=bvh(coat);coatb=shellb;jerseyb=bvh(jersey);hairb=bvh(hairstyle); insertb=None
# Keep the front strands above scalp when lowering the temples, including areas abutting the face implant.
for v in hairstyle.data.vertices:
 x,y,z=v.co
 if z>1.611 and y<-.095 and abs(x)<.078:
  h,_,_,_=skinb.ray_cast(Vector((x,-.73,z)),Vector((0,1,0)),.72)
  if h is not None:v.co.y=min(y,h.y-.0018)
def hit(tree,x,z,off=.002):
 h,_,_,_=tree.ray_cast(Vector((x,-1.,z)),Vector((0,1,0)),3.)
 if tree is coatb:
  if insertb is not None:
   p,_,_,_=insertb.ray_cast(Vector((x,-1.,z)),Vector((0,1,0)),3.)
   if p is not None and (h is None or p.y<h.y):h=p
  other,_,_,_=jerseyb.ray_cast(Vector((x,-1.,z)),Vector((0,1,0)),3.)
  if other is not None and (h is None or other.y<h.y):h=other
  sk,_,_,_=skinb.ray_cast(Vector((x,-1.,z)),Vector((0,1,0)),3.)
  if sk is not None and (h is None or sk.y<h.y):h=sk
 if not h:return None
 return Vector((x,h.y-off,z))
def line(name,points,r,m,closed=False):
 points=[p for p in points if p is not None]
 if len(points)<2:return
 c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.bevel_resolution=2;c.resolution_u=1
 s=c.splines.new('POLY');s.points.add(len(points)-1)
 for q,p in zip(s.points,points):q.co=(*p,1)
 s.use_cyclic_u=closed;c.materials.append(m);o=bpy.data.objects.new(name,c);coll.objects.link(o)
 dg=bpy.context.evaluated_depsgraph_get();bpy.context.view_layer.update(); m2=bpy.data.meshes.new_from_object(o.evaluated_get(dg));out=bpy.data.objects.new(name+'_mesh',m2);coll.objects.link(out);bpy.data.objects.remove(o,do_unlink=True);return out
chrome=mat('RL07 / brushed titanium',rough=.25,metal=.85,color=(.41,.4,.36));rubber=mat('RL07 / recessed graphite',rough=.78,color=(.018,.011,.014)); rust=mat('RL07 / faded coral',rough=.56,color=(.46,.061,.041));amber=mat('RL07 / amber signal',rough=.24,metal=.23,color=(.96,.29,.034));ecru=mat('RL07 / ivory thread',rough=.84,color=(.56,.54,.43))
# Unilateral temple inlays conform to cheek/temple rather than masking the facial landmarks.
eyex,eyez=np.mean([v.co.x for v in eyes.data.vertices if v.co.x>0]),np.mean([v.co.z for v in eyes.data.vertices])
pts=[(.056,.013),(.063,.012),(.073,.017),(.077,.023),(.078,.031)]
for idx,dd in enumerate((0,.004)):
 xy=[(x,z+dd) for x,z in pts];line('RL07.Temple titanium rail '+str(idx),[hit(skinb,x,eyez+z,.0016) for x,z in xy],.00145,chrome)
p=[(.042,-.01),(.052,-.014),(.055,-.023),(.069,-.035),(.078,-.031)]
line('RL07.Cheek dermal channel',[hit(skinb,x,eyez+z,.0013) for x,z in p],.00155,rubber)
line('RL07.Cheek tracer',[hit(skinb,x,eyez+z,.0021) for x,z in p],.00065,chrome)
for j in range(3):
 x=.057+.004*j;z=eyez+.004;line('RL07.Temple signal '+str(j),[hit(skinb,x,z,.0028),hit(skinb,x+.002,z+.001,.0028)],.0010,amber)
# Overlapping closure matches the original quilted front: heavy leather storm flap on reinforced textile.
strapmat=mat('RL07 / charcoal seatbelt canvas',rough=.79,color=(.023,.024,.027))
storm=mat('RL07 / charcoal storm flap',rough=.67,color=(.056,.025,.023),nmap='male_casualsuit05_normal.png')
def ribbon(name,coord,w,mt,offset=.003,segments=3,tree=None):
 vs=[];fc=[];uv=[]
 for j,(x,z) in enumerate(coord):
  for i in range(segments):
   u=i/(segments-1);xx=x+w*(2*u-1);h=hit(tree or coatb,xx,z,offset)
   if h is None:h=Vector((xx,-.13,z))
   vs.append(h);uv.append((u,j/max(1,len(coord)-1)))
   if j and i:
    k=j*segments+i;fc.append((k-segments-1,k-segments,k,k-1))
 return mesh(name,vs,uv,fc,fc,mt)
# A skeletal under-panel follows a continuous fit along the torso. It stays slightly inside the outer quilt.
panel=[]
for j in range(44):
 u=j/43; z=.899+.492*u
 panel.append((-.015-.006*sin(pi*u),z))
panelv=[];panelf=[];paneluv=[];nseg=11
for j,(x,z) in enumerate(panel):
 u=j/43; wid=.079+.011*sin(pi*u); wid*=1-.305*smooth((u-.90)/.10)
 for i in range(nseg):
  v=i/(nseg-1);xx=x+(v*2-1)*wid
  fallback=-.094-.057*sin(pi*u*.91)
  h=hit(skinb,xx,z,.018)
  if z>1.370:
   good=hit(skinb,xx,z,.003)
   fy=good.y if good else -.103
   fallback=min(fallback,fy-.004)
  else: fallback=min(h.y if h else -.115,fallback)
  panelv.append((xx,fallback,z));paneluv.append((.2+.22*v,.24+.53*u))
  if j and i:
   k=j*nseg+i;panelf.append((k-nseg-1,k-nseg,k,k-1))
insert=mesh('RL07.Zipped front closure panel',panelv,paneluv,panelf,panelf,storm)
insertb=bvh(insert)
# A high-grade desaturated zipper is visible at distance; the inner channels are distinct on close-up.
# A proper ribbed standing collar wraps the actual neck cut; flared base hides the old lapel mesh edges.
collarmat=mat('RL07 / charcoal ribbed stand collar',rough=.79,color=(.034,.028,.029),nmap='male_casualsuit05_normal.png')
rows=[]; collarv=[]; collaruv=[]; collarf=[]
N=48
for k in range(7):
 u=k/6
 for j in range(N+1):
  a=2*pi*j/N
  x=sin(a);y=-cos(a)
  c=Vector((0,-.013,1.376+.080*u+.010*(1+cos(a))*.5))
  r=Vector((x,y,0.0))
  h,_,_,_=skinb.ray_cast(c+r*.195,-r,.194)
  if h is None:h=c+r*.059
  delta=.003+.023*(1-u)**1.4
  vv=h+r*(delta+.0007*cos(j*2.0*pi/3))
  collarv.append(vv);collaruv.append((.19+.26*j/N,.31+.19*u))
  if j and k:
   i=k*(N+1)+j;collarf.append((i-N-2,i-N-1,i,i-1))
skinband=mesh('RL07.Ribbed overlap stand collar',collarv,collaruv,collarf,collarf,collarmat)
line('RL07.Collar top binding',collarv[-N-1:-1],.0018,rubber,True)
for side in [-1,1]:
 line('RL07.Front closure rail',[hit(coatb,x+side*.0038,z,.0028) for x,z in panel[2:-4]],.00090,chrome if side==1 else rubber)
steelzip=mat('RL07 / blackened zipper teeth',rough=.57,metal=.48,color=(.16,.145,.143))
for j,(x,z) in enumerate(panel[3:-7]):
 hp=hit(coatb,x,z,.0042)
 if hp is not None: line('RL07.Zipper tooth', [hp+Vector((-.002,0,0)),hp+Vector((.002,0,0))],.00055,steelzip)
xp,zp=panel[-9]
line('RL07.Brushed zipper pull',[hit(coatb,xp-.004,zp,.005),hit(coatb,xp-.004,zp-.018,.006),hit(coatb,xp+.004,zp-.021,.006),hit(coatb,xp+.004,zp,.005)],.00135,chrome,True)
# Bar-tacked reflective tape supports the shoulder silhouette; no floating messenger bag in melee.
for side in (-1,1):
 x0=.147*side
 coords=[(x0+side*.067*j/22,1.411-.085*j/22) for j in range(23)]
 ribbon('RL07.Reinforced shoulder panel',coords,.027,strapmat,.0039,7)
 for dx in [-.019,.019]:
  for j in range(2,20,3):
   x,z=coords[j];xx,zz=coords[j+1]
   line('RL07.Bartack',[hit(coatb,x+dx,z,.0054),hit(coatb,xx+dx,zz,.0054)],.00058,ecru)
# Labeled sewn chest patch with wrapped edges. UV top up.
patch=mat('RL07 / Night Transit embroidered patch','RL07_CourierTag.png',.78)
def stamp(name,cx,cz,w,h):
 vs=[];fs=[];uv=[]
 for j in range(6):
  for i in range(10):
   u=i/9;v=j/5;x=cx+(u-.5)*w;z=cz+(v-.5)*h;p=hit(coatb,x,z,.0048)
   if p is None:p=Vector((x,-.15,z))
   vs.append(p);uv.append((u,v))
   if i and j:k=j*10+i;fs.append((k-11,k-10,k,k-1))
 return mesh(name,vs,uv,fs,fs,patch)
stamp('RL07.Courier issue chest label',.086,1.314,.083,.045)
for side in [-1,1]:
 for j in range(3):
  xc=side*(.196+.009*j);zc=1.356-.014*j
  line('RL07.Reflective sleeve welts',[hit(coatb,xc+side*t*.006,zc-t*.006,.0044) for t in range(6)],.0024,ecru if j==1 else rust)
# Sculpt nonuniform hem relief and contrast piping retained at game distance.
# Embroidered runner chevrons, pressed heat seam and a cloth module on the left thigh.
for side in [-1,1]:
 for j in range(2):
  coords=[(side*(.119+.053*i/22)+.0045*j,.801-.235*i/22) for i in range(23)]
  line('RL07.Thigh bonded reflective piping',[hit(coatb,x,z,.0026) for x,z in coords],.0016,ecru if j==0 else rubber)
for j in range(3):
 coords=[(-.090-.067*i/12,.794-.014*j-.025*i/12) for i in range(13)]
 line('RL07.Oxblood sprint chevrons',[hit(coatb,x,z,.003) for x,z in coords],.0032,rust)
# Two continuous cuff welts, captured from the true jacket seam, not a primitive sleeve.
def edges_as_cords(name,paths,m,length):
 cv=bpy.data.curves.new(name,'CURVE');cv.dimensions='3D';cv.bevel_depth=length;cv.bevel_resolution=1
 for aa,bb in paths:
  sp=cv.splines.new('POLY');sp.points.add(1);sp.points[0].co=(*aa,1);sp.points[1].co=(*bb,1)
 cv.materials.append(m);ob=bpy.data.objects.new(name,cv);coll.objects.link(ob);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ne=bpy.data.meshes.new_from_object(ob.evaluated_get(dg));oo=bpy.data.objects.new(name,ne);coll.objects.link(oo);bpy.data.objects.remove(ob,do_unlink=True)
for sx,path in zip((-1,1),cuffs):
 if path:edges_as_cords('RL07.Ribbed sleeve cuff '+str(sx),path,rubber,.0023)
# Articulated in-world prosthetic: derive geometry from the articulated human hand, keep existing animation.
# The rubber palm and fluted alloy phalanges reuse source anatomical topology rather than bolted-on toy shapes.
sel=[i for i in allbody if is_prosthesis(xf(base[list(f[i])]).mean(axis=0))]
parts={k:j for j,k in enumerate(sorted(set(k for i in sel for k in f[i])))}
vh=xf(base[list(parts)])
prox=mesh('RL07.Cybernetic left hand shell',vh,t,[tuple(parts[k] for k in f[i]) for i in sel],[ft[i] for i in sel],rubber)
hard=mat('RL07 / satin exposed alloy',rough=.42,metal=.72,color=(.44,.45,.43))
steel=mat('RL07 / smoked alloy seal',rough=.44,metal=.61,color=(.085,.10,.118))
prox.data.materials.append(hard);prox.data.materials.append(steel)
digit=[]
for d in range(1,6):
 for i in range(1,4):
  aa,bb=joint(f'l-finger-{d}-{i}'),joint(f'l-finger-{d}-{i+1}')
  digit.append((aa,bb,d,i))
def seg(p,a,b):
 dd=b-a;u=(p-a).dot(dd)/dd.length_squared
 v=a+dd*max(0,min(1,u));return (p-v).length,u
for poly in prox.data.polygons:
 c=poly.center
 # Explicit knuckle break and exposed shell panel; dark flexible seams remain between phalanges.
 ds,u,d,i=min(((*seg(c,aa,bb), d,i) for aa,bb,d,i in digit), key=lambda k:k[0])
 if ds<.0125 and .19<u<.87:
  poly.material_index=1 if (poly.normal.x>-.54 or i==3) else 2
 elif (c-Lw).dot(arm)<.027 and (c-Lw).length<.049:
  poly.material_index=2
# Make a chamfered wrist coupler in-plane with the true wrist opening, transitioning cleanly from the sleeve.
refside=arm.cross(Vector((0,0,1))).normalized();refupper=arm.cross(refside).normalized()
def wrist_ring(h,wr,hr):
 return [Lw+arm*h+refside*wr*cos(2*pi*i/24)+refupper*hr*sin(2*pi*i/24) for i in range(24)]
rows=[wrist_ring(h,wr,hr) for h,wr,hr in [(-.022,.026,.021),(-.012,.029,.022),(.006,.026,.019),(.017,.020,.013)]]
wv=[p for row in rows for p in row];wfaces=[]
for n in range(3):
 for i in range(24):
  ni=(i+1)%24;wfaces.append((n*24+i,n*24+ni,(n+1)*24+ni,(n+1)*24+i))
wr=mesh('RL07.Scalloped titanium wrist coupler',wv,[],wfaces,[],steel)
wr.data.materials.append(chrome)
for pp in wr.data.polygons:
 pp.material_index=pp.index//24 in (0,2)
line('RL07.Implant cuff rim',rows[1],.0013,chrome,True)
line('RL07.Implant thumb seam',[joint('l-finger-1-2')+refside*.007,joint('l-finger-1-3')+refside*.007],.0010,rust)
# Cut and painted badge on the same gang's shoulder armour: orange service strip with two off-white hash strokes.
tabx=.202;tabz=1.337
for j in range(3):
 x=tabx+j*.004
 line('RL07.Gang service tape',[hit(coatb,x-.010+(i/15)*.025,tabz-.030*(i/15),.0058) for i in range(16)],.0024,amber)
for j in range(2):
 bx=tabx+.0065+j*.010
 line('RL07.Gang ivory hash',[hit(coatb,bx,tabz-.008+j*.003,.0078),hit(coatb,bx+.012,tabz+.009+j*.003,.0078)],.00135,ecru)
def setlook(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
studio=bpy.data.collections.new('REVIEW_STUDIO_NO_EXPORT');sc.collection.children.link(studio)
def light(n,pos,power,col,size):
 d=bpy.data.lights.new(n,'AREA');d.energy=power;d.color=col;d.shape='DISK';d.size=size;o=bpy.data.objects.new(n,d);studio.objects.link(o);o.location=pos;setlook(o,(0,0,1.26));return o
light('softbox',(-1.6,-2.5,2.65),145,(1,.79,.69),1.7);light('skyfill',(1.55,-1.7,1.8),45,(.48,.66,1),1.6);light('edge',(.65,1.35,2.52),120,(.90,.32,.28),1.3);light('hair',(-.35,.8,2.5),62,(.45,.75,1.),.9)
world=bpy.data.worlds.new('Night blue studio');sc.world=world;world.use_nodes=True;bg=world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.105,.13,.167,1);bg.inputs[1].default_value=.32
def cam(n,pos,target,size):
 dat=bpy.data.cameras.new(n);dat.type='ORTHO';dat.ortho_scale=size;o=bpy.data.objects.new(n,dat);studio.objects.link(o);o.location=pos;setlook(o,target);return o
front=cam('CAM01_Full',(1.32,-5.7,1.43),(0,-.045,.86),1.89)
head=cam('CAM02_Portrait',(.48,-1.48,1.61),(0,-.065,1.46),.662)
hand=cam('CAM03_Cuff',(1.08,-1.32,1.36),(.445,-.138,1.075),.442)
sc.camera=front;sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True;sc.render.resolution_x=720;sc.render.resolution_y=900;sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast';sc.render.image_settings.file_format='PNG';sc.render.film_transparent=False
for ob in coll.objects:ob['role']='Runner';ob['source_mesh_set']='REDLINE.7'
semantic={'body_skin':'hm08 with Asian/caucasian female young sculpt, original Runner facial displacement','clothes':'clothes/female_sportsuit01 (base), clothes/male_casualsuit05 (full tailored sleeves, closed overlap, reflective shoulder reinforcement)','shoes':'clothes/shoes06','hair':'hair/ponytail01','eyebrows':'eyebrows/eyebrow001','eyelashes':'eyelashes/eyelashes02','eyes':'eyes/high-poly + materials/grey_eye.png (source atlas, custom warm hazel and sclera treatment)','skin_texture':'skins/young_asian_female/young_lightskinned_female_diffuse3.png','original':'face-only warm skin UV glazing, relaxed geometry-based eyelids/mouth, auburn hairline, tailored zipper and front overlap, fitted shoulder pads and stitched cuffs, anatomically derived bionic left hand with alloy phalanges, temple implant, dyed hair, authored courier patch, garment texture grading'}
(P/'asset_manifest.json').write_text(json.dumps(semantic,indent=2))
for im in bpy.data.images:
 if im.source=='FILE' and im.filepath:
  im.filepath='//Surface/'+Path(im.filepath).name
sc.render.filepath='//Runner_full.png';bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(P/'Runner.blend'))
print('RUNNER SAVED',len(coll.objects),sum(len(o.data.polygons) for o in coll.objects if o.type=='MESH'),'polys',eyex,eyez)

