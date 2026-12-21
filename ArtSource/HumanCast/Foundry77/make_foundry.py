"""Foundry 77 / Ilya Verin. Blender authoring file, executed inside the installed Blender MCP.
Portrait skin: jartur69 middleage Slavic male, CC0 (MakeHuman community skins02). Source bases, UVs and selected workwear are MakeHuman CC0, adapted and fitted here; see Shared/MakeHuman_LICENSE.md."""
import bpy, math, sys, json, zipfile, re, mathutils
from pathlib import Path
import numpy as np
from mathutils import Vector
D=Path(__file__).resolve().parent
S=D.parent/'Shared'; files=D/'Source'; files.mkdir(exist_ok=True)
z=zipfile.ZipFile(S/'makehuman_system_assets_cc0.zip')
def st(k):return z.read(k).decode('utf-8-sig',errors='replace')
def file(k):
 p=files/Path(k).name
 if not p.exists():p.write_bytes(z.read(k))
 return p
land=json.loads((S/'hm08_landmarks.json').read_text())
scale=land['source_transform']['scale'];floor=land['source_transform']['source_floor_y']
def zup(p):return (p[0]*scale,-p[2]*scale,(p[1]-floor)*scale)
def objtext(s):
 vs=[];ts=[];fs=[];uv=[]
 for ln in s.splitlines():
  w=ln.split()
  if not w:continue
  if w[0]=='v':vs.append(tuple(map(float,w[1:4])))
  elif w[0]=='vt':ts.append(tuple(map(float,w[1:3])))
  elif w[0]=='f':
   a=[t.split('/') for t in w[1:]];fs.append(tuple(int(t[0])-1 for t in a));uv.append([ts[int(t[1])-1] for t in a])
 return vs,fs,uv
raw=[tuple(map(float,s.split()[1:])) for s in (S/'hm08_source.obj').read_text().splitlines() if s.startswith('v ')]
prev=bpy.context.window.scene; scene=bpy.data.scenes.new('Foundry77 | Cast');bpy.context.window.scene=scene
coll=bpy.data.collections.new('CAST_EXPORT');scene.collection.children.link(coll)
rigcol=bpy.data.collections.new('Portrait studio | not exported');scene.collection.children.link(rigcol)
def mesh(n,vs,fs,mat,uv=None,smooth=True):
 me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();ob=bpy.data.objects.new(n,me);coll.objects.link(ob)
 me.materials.append(mat)
 if uv:
  u=me.uv_layers.new(name='UVMap')
  for p,coords in zip(me.polygons,uv):
   for j,co in zip(p.loop_indices,coords):u.data[j].uv=co
 for p in me.polygons:p.use_smooth=smooth
 return ob
def im(k):
 if isinstance(k,str) and '/' in k and not Path(k).is_absolute():p=file(k)
 else:p=Path(k)
 a=bpy.data.images.load(str(p),check_existing=True);a.pack();return a
def material(name,col,rough=.7,metal=0,tex=None,norm=None,alpha=False,emit=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True;m.roughness=rough;m.metallic=metal
 ns=m.node_tree.nodes;lk=m.node_tree.links;pr=ns.get('Principled BSDF');pr.inputs['Base Color'].default_value=(*col,1);pr.inputs['Roughness'].default_value=rough;pr.inputs['Metallic'].default_value=metal
 if emit:pr.inputs['Emission Color'].default_value=(*col,1);pr.inputs['Emission Strength'].default_value=emit
 if tex:
  t=ns.new('ShaderNodeTexImage');t.image=im(tex);lk.new(t.outputs['Color'],pr.inputs['Base Color'])
  if alpha:lk.new(t.outputs['Alpha'],pr.inputs['Alpha'])
 if norm:
  t=ns.new('ShaderNodeTexImage'); t.image=im(norm);t.image.colorspace_settings.name='Non-Color'; n=ns.new('ShaderNodeNormalMap');n.inputs['Strength'].default_value=.60;lk.new(t.outputs[0],n.inputs[1]);lk.new(n.outputs[0],pr.inputs['Normal'])
 return m
def ga(s):return math.exp(-min(40,s*s))
def smooth(a,b,v):
 t=max(0.,min(1.,(v-a)/(b-a)));return t*t*(3-2*t)
def lerp(a,b,t):return a+(b-a)*t
def armside(p):
 x,y,h=p;return (1 if x>=0 else -1,abs(x))
def project(p,a,b):
 q=Vector(p)-Vector(a);k=Vector(b)-Vector(a);return q.dot(k)/k.length_squared
LH=land['joint_centers']['l-hand']; LE=land['joint_centers']['l-elbow']
def fore_t(p):
 side,x=armside(p);return project((x,p[1],p[2]),LE,LH)
def shape(p):
 x,y,h=p;side,xx=armside(p)
 root=ga((h-.965)/.142);torso=ga((h-1.255)/.268)*ga(xx/.265)
 chest=ga((h-1.275)/.153)*ga(xx/.198)
 top=ga((h-1.412)/.110)*smooth(.14,.28,xx)
 # Lift the underdeveloped base hips, balance bulk, then build each thigh around its own centerline.
 s=x*(1+.11*root+.035*torso)-side*.015*top
 d=y*(1+.16*torso+.16*root)-(.018*chest if y<0 else 0)
 limb=1-smooth(.79,.99,h);k=smooth(.47,.915,h)
 cx=lerp(lerp(.232,.165,smooth(.08,.47,h)),.113,k)
 cy=lerp(-.036,-.018,k);thigh=ga((h-.672)/.19);calf=ga((h-.302)/.151)
 thick=(.23*thigh+.105*calf)*limb
 s+=side*(xx-cx)*thick
 d+=(y-cy)*thick*1.52
 # Adult human head: natural oval and rounded chin. No geometric jaw width multiplier.
 front=ga((y+.133)/.072);mass=ga((h-1.547)/.043)*front
 s-=x*.055*mass;s+=.0020*ga((h-1.606)/.023)*ga(x/.025)*front
 d+=.0041*ga((h-1.528)/.030)*ga(x/.062)*front
 d-=.0045*ga((h-1.648)/.020)*ga((abs(x)-.038)/.031)*ga((y+.14)/.05)
 # Keep the actual wrist/pivot position; grow only palm and fingers in place (10%).
 arm=smooth(.29,.40,xx);hand=smooth(1.015,1.30,fore_t(p))*arm*.105
 s+=side*(xx-LH[0])*hand;d+=(y-LH[1])*hand
 h+= (h-LH[2])*hand
 return s,d,h*1.065

def proxy(path,mat,name):
 # MakeClothes three-point barycentric fits are essential: raw wardrobe OBJ files were authored on a differently sized male.
 mh=st(path+'.mhclo').splitlines();i=next(i for i,s in enumerate(mh) if s.startswith('verts '))+1
 factors=[1.0]*3
 for line in mh[:i]:
  t=line.split()
  if t and t[0] in ('x_scale','y_scale','z_scale'):
   j=('x_scale','y_scale','z_scale').index(t[0]);factors[j]=abs(raw[int(t[1])][j]-raw[int(t[2])][j])/float(t[3])
 v,fs,uv=objtext(st(path+'.obj'));vs=[]
 for ln in mh[i:]:
  w=ln.split()
  if not w or w[0][0]=='#':continue
  if not w[0].isdigit():break
  if len(w)==1:vec=raw[int(w[0])]
  else:
   vec=[sum(raw[int(w[b])][j]*float(w[3+b]) for b in range(3)) + factors[j]*float(w[j+6]) for j in range(3)]
  vs.append(shape(zup(vec)))
 assert len(vs)==len(v),(path,len(vs),len(v))
 return mesh(name,vs,fs,mat,uv),mh
def selects(mh):
 i=next((i for i,l in enumerate(mh) if l.strip()=='delete_verts'),len(mh))
 s=' '.join(mh[i+1:]);s=s.split('weights')[0];found=set()
 for a,b in re.findall(r'(\d+)\s*-\s*(\d+)|(\d+)', ''):pass
 for m in re.finditer(r'(\d+)(?:\s*-\s*(\d+))?',s):
  a=int(m[1]);found.update(range(a,int(m[2])+1) if m[2] else [a])
 return found
# Suite alterations: disused foundry livery. Workwear texture is recoloured artistically, preserving all seams,
# hardware, hand-painted highlights and abrasion already present in the CC0 base.
def worktex():
 dest=files/'F77_floor_shift_canvas.png'
 if dest.exists():return dest
 orig=im('clothes/male_worksuit01/male_worksuit01_diffuse.png');w,h=orig.size
 pix=np.empty(w*h*4,np.float32);orig.pixels.foreach_get(pix);p=pix.reshape((h,w,4))
 lum=np.maximum(.00001,p[:,:,:3]@np.array([.213,.715,.072],np.float32))
 blue=np.clip((p[:,:,2]-p[:,:,0])/(lum+.02)*1.7,-1,1).clip(0,1)
 # Blend into oxblood dye for overalls, oil-charcoal ribbed undershirt on original near-neutral fabric.
 fabric=np.stack([.42*lum+.066*lum**.5,.247*lum+.032*lum**.5,.123*lum+.022*lum**.5],axis=2)
 undershirt=np.stack([.155*lum+.008,.216*lum+.009,.205*lum+.008],axis=2)
 y,x=np.ogrid[0:1:h*1j,0:1:w*1j];grain=.64+.15*np.sin(x*67+y*27)*np.sin(y*31-x*29)+.15*np.cos(x*11+y*32)+.03*np.sin(x*325+y*398)
 grit=np.clip((grain-.69)*1.1,0,.53)[...,None]
 p[:,:,:3]=np.clip((fabric*blue[:,:,None]+undershirt*(1-blue[:,:,None]))*(.87+.22*grain[...,None])+grit*np.array([.051,.042,.032]),0,1)
 oi=bpy.data.images.new('F77 Wash',width=w,height=h,alpha=True);oi.pixels.foreach_set(p.ravel());oi.filepath_raw=str(dest);oi.file_format='PNG';oi.save()
 return dest
cloth=material('F77 | furnace-red faded duck bib over oxidized teal jersey',(.31,.09,.04),.84,tex=worktex(),norm='clothes/male_worksuit01/male_worksuit01_normal.png')
boot=material('F77 | broken-in oiled boot leather',(.07,.046,.032),.54,tex='clothes/shoes03/shoes03_diffuse.png')
vskin,fskin,uskin=objtext((S/'hm08_body.obj').read_text());exec((D/'complexion.py').read_text(encoding='utf-8-sig'));skintex=complexion(next(files.glob('Jartur_mid_old_*.png')),vskin,fskin,uskin)
skin=material('F77 | middle-aged skin, pores and age lines',(.46,.22,.13),.76,tex=skintex)
hair=material('F77 | brushed crop graphite',(.04,.031,.023),.60,tex='hair/short01/short01_diffuse.png',alpha=True)
brow=material('F77 | dense broken brow',(.06,.046,.03),.7,tex='eyebrows/eyebrow009/eyebrow009.png',alpha=True)
iris=material('F77 | storm grey irises',(.29,.32,.28),.25,tex='eyes/materials/brown_eye.png',alpha=True)
suit,dm=proxy('clothes/male_worksuit01/male_worksuit01',cloth,'F77_01 | tailored workwear and bib')
shoes,dm2=proxy('clothes/shoes03/shoes03',boot,'F77_02 | oil-black steel toe boots')
v,f,u=objtext((S/'hm08_body.obj').read_text());ids=land['hm08_body_obj_zero_based_to_source_index']
invisible=selects(dm)|selects(dm2)
f,u=zip(*[(ff,uv) for ff,uv in zip(f,u) if not all(ids[idx] in invisible for idx in ff)])
for j,dx,dy,dz in json.loads((S/'hm08_faces.json').read_text())['displacements']['FOUNDRY']:
 t=.19+.56*smooth(1.553,1.609,v[j][2]);v[j]=(v[j][0]+dx*t,v[j][1]+dy*t,v[j][2]+dz*t)
body=mesh('F77_00 | Anton Vey - age 48',list(map(shape,v)),f,skin,u)
scene['human_joint_source_object']=body.name
src=body.data.attributes.new(name='hm08_source_id',type='INT',domain='POINT');src.data.foreach_set('value',ids)
# Cropped hairline and beard are painted into the scalp on the portrait UV; no wig shell.
eyebr,_=proxy('eyebrows/eyebrow009/eyebrow009',brow,'F77_04 | natural brows')
eyes,_=proxy('eyes/high-poly/high-poly',iris,'F77_05 | eyes')
# Face-fit under the skin / worn receiver, not an armour plate. Shaped patch samples actual head and garment surfaces.
graphite=material('F77 | graphite ceramic',(.028,.039,.037),.34,.42)
steel=material('F77 | champagne nickel',(.31,.235,.145),.31,.82)
teal=material('F77 | phosphor mint',(.08,.62,.34),.39,.12,emit=.5)
rub=material('F77 | aged leather binding',(.112,.042,.022),.7,.1)
def patch(n,obj,origin,udir,vdir,width,height,outline,normal,mat,offset=.003,uvrect=False):
 from mathutils.bvhtree import BVHTree
 obj.data.calc_loop_triangles();tree=BVHTree.FromPolygons([v.co.copy() for v in obj.data.vertices],[tuple(t.vertices) for t in obj.data.loop_triangles],all_triangles=True)
 a,b,nn,org=map(Vector,(udir,vdir,normal,origin));vs=[];uv=[]
 def coord(x,y,off):
  pos=org+x*width*a+y*height*b;hit,_,_,_=tree.ray_cast(pos+nn*.40,-nn,.80);return (hit if hit is not None else pos)+nn*off
 # rings and center sample nonflat surface
 for size in (1,.87,.49):
  vs.extend([coord(x*size,y*size,offset+(1-size)*.0008) for x,y in outline])
 vs.append(coord(0,0,offset+.001));N=len(outline);fs=[];tx=[]
 def uvv(i):
  if i==3*N:return(.5,.5)
  k=(1,.87,.49)[i//N];x,y=outline[i%N];return(x*k+.5,y*k+.5)
 for j in range(2):
  for i in range(N):
   face=(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i);fs.append(face);tx.append([uvv(k) for k in face])
 for i in range(N):
  face=(2*N+i,2*N+(i+1)%N,3*N);fs.append(face);tx.append([uvv(k) for k in face])
 return mesh(n,vs,fs,mat,tx)
badge=material('F77 | punched shift badge',(.58,.42,.19),.56,.12,tex=files/'F77_nameplate.png')
oct=[(-.45,-.5),(.44,-.5),(.5,-.35),(.5,.37),(.43,.5),(-.43,.5),(-.5,.38),(-.5,-.32)]
patch('F77_06 | foundry union ID',suit,(.075,-.1,1.249*1.065),(1,0,0),(0,0,1),.071,.031,oct,(0,-1,0),badge,.003)
# Slim asymmetric bonded interface on the left temple, in hair-free space between brow and ear.
orig=shape((.082,-.087,1.637));udir=(0,.970,.24);vdir=(0,-.24,.970);normal=(1,0,0)
chip=[(-.47,-.5),(.12,-.46),(.48,-.10),(.45,.44),(.1,.5),(-.48,.06)]
patch('F77_07 | ceramic mastoid interface',body,orig,udir,vdir,.039,.013,chip,normal,graphite,.0018)
patch('F77_08 | nickel implant inlay',body,orig,udir,vdir,.030,.007,chip,normal,steel,.0026)
patch('F77_09 | implant heartbeat glass',body,orig,udir,vdir,.014,.0025,chip,normal,teal,.0033)
# Non-planar shoulder identifier with worn reflective foil. Keep the major body proportions human.
sleeve=material('F77 | arc hazard ID',(.64,.39,.09),.68,.1,tex=files/'F77_sleeve.png')
r0=shape((-.27,-.015,1.325))
patch('F77_10 | shift foreman sleeve patch',suit,r0,(0,-1,0),(-.345,0,.938),.085,.088,oct,(-.938,0,-.345),sleeve,.004)
exec((D/'garment.py').read_text(encoding='utf-8-sig'))
anchors={k:shape(v) for k,v in land['joint_centers'].items()}
(D/'F77_joint_centres.json').write_text(json.dumps(anchors,indent=2))
# Three-quarter portrait and full figure. Camera and lights never enter runtime collection.
def camera(n,point,where,lens):
 d=bpy.data.cameras.new(n);ob=bpy.data.objects.new(n,d);rigcol.objects.link(ob);ob.location=where;ob.rotation_euler=(Vector(point)-ob.location).to_track_quat('-Z','Y').to_euler();d.lens=lens;d.clip_start=.01;return ob
def light(n,pos,p,size,col):
 d=bpy.data.lights.new(n,'AREA');d.energy=p;d.shape='DISK';d.size=size;d.color=col
 ob=bpy.data.objects.new(n,d);rigcol.objects.link(ob);ob.location=pos;ob.rotation_euler=(Vector((0,0,1.31))-ob.location).to_track_quat('-Z','Y').to_euler()
light('Broad overcast key',(2.4,-3.3,3.8),320,1.8,(1,.846,.72));light('Blue bounce',(-2,-2.8,1.9),115,2.5,(.63,.8,1));light('Edge strip',(-1.3,1.2,2.6),220,1.4,(.79,.9,1));light('Face bounce',(0,-2.2,1.75),16,1.5,(1,.88,.79))
world=bpy.data.worlds.new('F77 | blue graphite backdrop');scene.world=world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.084,.109,.137,1);world.node_tree.nodes['Background'].inputs[1].default_value=.51
full=camera('F77_FULL',(0,-.00,.96),(1.60,-3.83,1.46),66)
front=camera('F77_FRONT',(0,-.00,.96),(0,-4.10,1.22),64)
portrait=camera('F77_PORTRAIT',(0,-.055,1.655),(.26,-1.25,1.72),75)
rigshot=camera('F77_CYBERARM',(.409,-.09,1.225),(1.10,-1.84,1.52),73)
scene.camera=full;scene.render.engine='CYCLES';scene.cycles.samples=10;scene.cycles.use_denoising=True
scene.render.threads_mode='FIXED';scene.render.threads=3;scene.render.resolution_x=700;scene.render.resolution_y=885;scene.render.resolution_percentage=100
opts={o.name:len(o.data.polygons) for o in coll.objects};print(opts)
scene['F77_credits']='Adapted MakeHuman CC0 hm08, system workwear, eyes, hair, boots, brows and skin. Custom sculpt, refit, livery, ID and implants by Project Zero.'
bpy.data.libraries.write(str(D/'Foundry77.blend'),{scene},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=prev
print('F77 saved',sum(opts.values()),flush=True)









