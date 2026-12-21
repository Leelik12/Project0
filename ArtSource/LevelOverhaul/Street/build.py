"""ARC/09 street kit. Execute with __file__ via live Blender MCP. No global scene reset.
Builds single-material static models; store raw sources in this checkout only."""
import bpy,math,random,json,time
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
P=Path(__file__).resolve().parent
OUT=P.parents[2]/'Assets/_Project/Art/LevelOverhaul/Street'
REV=P/'Review'; REV.mkdir(exist_ok=True)
rnd=random.Random(44); old=bpy.context.window.scene
scene=bpy.data.scenes.new('ARC09_AssetProof')
bpy.context.window.scene=scene
mat=bpy.data.materials.new('StreetArc09PBR');mat.use_nodes=True
nt=mat.node_tree; p=nt.nodes.get('Principled BSDF')
def tex(name,non=False):
 im=bpy.data.images.load(str(OUT/('Arc09_'+name+'.png'))); im.colorspace_settings.name='Non-Color' if non else 'sRGB'
 n=nt.nodes.new('ShaderNodeTexImage');n.image=im;return n
a=tex('BaseColor');n=tex('Normal',True);m=tex('MetalSmooth',True);e=tex('Emission')
nt.links.new(a.outputs['Color'],p.inputs['Base Color'])
nn=nt.nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.55;nt.links.new(n.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],p.inputs['Normal'])
sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(m.outputs[0],sep.inputs[0]);nt.links.new(sep.outputs[0],p.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(m.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],p.inputs['Roughness'])
nt.links.new(e.outputs[0],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=1.5
def mapped(k,u,v):
 return ((k%4+.012+.976*max(0,min(1,u)))/4,(3-k//4+.012+.976*max(0,min(1,v)))/4)
groups=[]; counts={}
class Batch:
 def __init__(s,name):
  s.name=name;s.v=[];s.f=[];s.uv=[];s.smooth=[];s.parts=0;groups.append(s)
 def add(s,verts,faces,k,smooth=(),forced=None):
  idx=len(s.v); vv=[Vector(q) for q in verts];s.v+=list(verts);s.parts+=1
  lo=[min(q[i] for q in vv) for i in range(3)]; delta=[max(q[i] for q in vv)-lo[i] for i in range(3)];bias=[rnd.uniform(.03,.25) for _ in range(3)]
  for j,face in enumerate(faces):
   ff=list(face);s.f.append(tuple(i+idx for i in ff));s.smooth.append(j in smooth)
   norm=(vv[ff[1]]-vv[ff[0]]).cross(vv[ff[2]]-vv[ff[0]]); t=max(range(3),key=lambda p:abs(norm[p]));axes=((1,2),(0,2),(0,1))[t]
   if forced is not None:coords=forced
   else:
    coords=[]
    for i in ff:
     u,v=[(vv[i][ax]-lo[ax])/max(.33,delta[ax],.001)*.66+bias[ax] for ax in axes];coords.append((u,v))
   s.uv.append([mapped(k,u,v) for u,v in coords])
 def finish(s):
  me=bpy.data.meshes.new(s.name);me.from_pydata(s.v,[],s.f);me.update();me.materials.append(mat);uv=me.uv_layers.new(name='SurfaceUV')
  for f,us,sm in zip(me.polygons,s.uv,s.smooth):
   f.use_smooth=sm
   for i,coords in zip(f.loop_indices,us):uv.data[i].uv=coords
  o=bpy.data.objects.new(s.name,me);scene.collection.objects.link(o);me.calc_loop_triangles();counts[s.name]={'parts':s.parts,'triangles':len(me.loop_triangles),'vertices':len(me.vertices),'local_bounds':[list(q) for q in o.bound_box],'material':mat.name}
  return o
def slab(x,y,z,w,d,h,k,r=.025):
 # stacked rounded-rectangle rings with separately rolled bottom and top rims
 r=min(r,w*.24,d*.24,h*.40); rr=max(.0004,min(w*.15,d*.15,r*1.6));N=4
 rings=[]
 for dz,inset in [(-h*.5,r*.84),(-h*.5+r*.29,r*.33),(-h*.5+r,0),(h*.5-r,0),(h*.5-r*.29,r*.33),(h*.5,r*.84)]:
  pts=[];rx=w/2-inset;ry=d/2-inset;rad=min(rr,rx*.47,ry*.47)
  for sx,sy,offset in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,3*pi/2)]:
   for j in range(N):
    an=offset+(pi/2)*j/(N-1);pts.append((x+sx*(rx-rad)+rad*cos(an),y+sy*(ry-rad)+rad*sin(an),z+dz))
  rings.append(pts)
 L=len(rings[0]);f=[tuple(reversed(range(L)))]
 for i in range(len(rings)-1):
  for j in range(L):f.append((i*L+j,i*L+(j+1)%L,(i+1)*L+(j+1)%L,(i+1)*L+j))
 f.append(tuple(range((len(rings)-1)*L,len(rings)*L)))
 g.add(sum(rings,[]),f,k,range(1,len(f)-1))
def sweep(pts,r,k,seg=9, radii=None):
 pts=[Vector(p) for p in pts];vs=[];ref=None
 for i,pnt in enumerate(pts):
  dire=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  if ref is None:ref=Vector((.22,.91,.35)) if abs(dire.dot(Vector((0,0,1))))>.7 else Vector((0,0,1))
  ax=(ref-dire*ref.dot(dire)).normalized();by=dire.cross(ax).normalized();ref=ax.copy()
  for j in range(seg):
   a=2*pi*j/seg;vs.append(tuple(pnt+(ax*cos(a)+by*sin(a))*(radii[i] if radii else r)))
 ff=[tuple(reversed(range(seg)))]+[(i*seg+j,i*seg+(j+1)%seg,(i+1)*seg+(j+1)%seg,(i+1)*seg+j) for i in range(len(pts)-1) for j in range(seg)]+[tuple(range((len(pts)-1)*seg,len(pts)*seg))]
 g.add(vs,ff,k,range(1,len(ff)-1))
def lat(x,y,z,profile,k,seg=20):
 sweep([(x,y,z+h) for h,r in profile],1,k,seg,[r for h,r in profile])
def sign(x,y,z,w,h,k):
 vs=[(x-w/2,y,z-h/2),(x+w/2,y,z-h/2),(x+w/2,y,z+h/2),(x-w/2,y,z+h/2)]
 g.add(vs,[(0,1,2,3)],k,forced=[(0,0),(1,0),(1,1),(0,1)])
def stripx(x,y,z,w,r,k):sweep([(x-w/2,y,z),(x+w/2,y,z)],r,k,12)
def bar(a,b,r,k):sweep([a,b],r,k)
def conduit(pts,r,k=3):sweep(pts,r,k,12)
def stool(x,y):
 lat(x,y,.49,[(0,.235),(.015,.25),(.049,.25),(.064,.229)],2,32);lat(x,y,.471,[(0,.200),(.025,.215)],0,26)
 for i in range(4):
  a=i*pi/2+pi/4;b=(cos(a),sin(a));bar((x+b[0]*.15,y+b[1]*.15,.488),(x+b[0]*.23,y+b[1]*.23,.035),.016,3)
 pts=[(x+.199*cos(j*pi/18),y+.199*sin(j*pi/18),.204) for j in range(37)];sweep(pts,.012,3,7)
# Main kiosk - asymmetric hood, inventory at eye height, shallow lower cabinets.
g=Batch('Arc09_ServiceKiosk')
for x in (-1.47,1.47):
 for y in (-.58,.64):
  slab(x,y,1.245,.065,.09,2.44,0,.009);slab(x,y,.051,.14,.15,.09,3,.009);slab(x,y,1.97,.115,.126,.041,3,.006)
slab(0,.655,1.31,2.97,.07,2.19,1);slab(0,.582,1.53,2.80,.030,.88,0,.009)
for x in (-1.0,0,1.0):
 slab(x,.04,.48,.984,1.09,.92,1)
 for z,h in ((.63,.40),(.242,.32)):
  slab(x,-.521,z,.943,.043,h,1,.019)
  conduit([(x-.23,-.546,z+.10),(x-.23,-.61,z+.10),(x+.23,-.61,z+.10),(x+.23,-.546,z+.10)],.011,3)
slab(0,-.015,.973,3.10,1.35,.105,3,.025)
# Service opening, stamped edges and folded corrugated canopy.
for x in (-1.38,1.38):
 for y in (.60,-.57):bar((x,y,2.11),(x,-.83,2.33),.023,0)
vs=[]
for j in range(97):
 x=-1.68+3.36*j/96; h=.027*max(0,cos(j*pi/3));vs.extend([(x,-.87,2.48+h),(x,.77,2.63+h),(x,.77,2.615+h),(x,-.87,2.465+h)])
ff=[]
for j in range(96):
 for a,b in [(0,1),(1,2),(2,3),(3,0)]:ff.append((4*j+a,4*(j+1)+a,4*(j+1)+b,4*j+b))
g.add(vs,ff,1)
slab(0,-.874,2.422,3.39,.11,.14,0);stripx(0,-.936,2.438,3.26,.012,9)
conduit([(-1.64,-.91,2.402),(-1.69,-.91,2.337),(-1.69,-.59,2.248),(-1.625,-.53,2.16),(-1.625,-.53,.14),(-1.64,-.61,.08),(-1.64,-.663,.075)],.029)
for z in (.50,1.26,1.98):slab(-1.60,-.508,z,.098,.107,.041,0,.004)
# Main sign left hangs from rainscreen; right fascia crossed tape and shelf above.
slab(-.59,-.60,2.20,1.70,.094,.344,0,.02);sign(-.59,-.648,2.20,1.63,.296,12)
for x in (-1.32,.16):conduit([(x,-.61,2.39),(x,-.61,2.36)],.011)
for z in (1.42,1.79,2.10):
 slab(.72,.36,z,1.24,.39,.042,3,.007)
 for x in (.22,1.19):bar((x,.532,z-.131),(x,.25,z-.019),.012,0)
# Coils of wire on flanged spools; ceramic relays on their shelf.
for row,z in enumerate((1.443,1.812)):
 for j in range(5-row):
  x=.22+j*.21+row*.05;y=.32+(j%2)*.027
  lat(x,y,z,[(0,.073),(.015,.081),(.024,.051),(.143,.052),(.149,.079),(.163,.077)],0,16)
  # closely wound continuous enamel wire, actual helical loops and short clipped free end
  pts=[(x+.057*cos(t*pi/6),y+.057*sin(t*pi/6),z+.033+t*.00072) for t in range(145)]
  sweep(pts,.0048,(7,2,1)[(j+row)%3],6)
  sweep([(x+.057,y,z+.137),(x+.064,y-.018,z+.132),(x+.083,y-.024,z+.114)],.0035,7,6)
for j in range(5):
 x=.20+j*.21;lat(x,.32,2.121,[(0,.042),(.019,.052),(.045,.037),(.068,.040),(.073,.052),(.090,.039),(.108,.052),(.123,.038),(.143,.032)],6,12)
# Diagnostic CRT: chunky rubber housing, metal lip, raster display, rows of keyed buttons.
slab(-.77,.27,1.06,1.05,.48,.07,5);slab(-.79,.30,1.305,.91,.432,.477,2,.052)
slab(-.84,.077,1.341,.64,.029,.319,5,.010);sign(-.84,.061,1.342,.577,.261,13)
for j in range(3):sweep([(-.405,.074,1.20+j*.093),(-.405,.044,1.20+j*.093)],.027,3,16)
for j in range(5):slab(-1.10+j*.115,.043,1.12,.068,.018,.024,(0,0,6,9,10)[j],.004)
# Solder station: trapped braided leads, spring iron holder and precision meter.
slab(.14,-.27,1.09,.43,.305,.132,2,.018);slab(.14,-.434,1.097,.379,.020,.095,0,.004)
for x in (.018,.22):sweep([(x,-.45,1.09),(x,-.47,1.09)],.030,3,14)
sweep([(.06,-.426,1.055),(-.09,-.496,1.042),(-.38,-.50,1.032),(-.48,-.41,1.038),(-.47,-.26,1.06),(-.36,-.19,1.19)],.009,5)
sweep([(-.41,-.16,1.09),(-.335,-.21,1.27),(-.302,-.23,1.36)],.022,5,16,[.011,.023,.014]);slab(-.40,-.165,1.035,.13,.17,.019,3,.004)
sweep([(-.401+.014*sin(j*pi/4)+.00085*j,-.153+.014*cos(j*pi/4),1.045+j*.003) for j in range(49)],.004,3,6)
# field battery packs in ribbed tray; small hand tool / debris on bench
slab(.88,-.27,1.049,.60,.37,.036,0,.009)
for i in range(4):
 x=.66+.134*i;slab(x,-.28,1.112,.10,.245,.11,(1,1,2,0)[i],.008);slab(x,-.28,1.176,.076,.068,.015,3,.003)
 for s in (-1,1):slab(x+s*.032,-.32,1.186,.015,.022,.012,7,.002)
for yy in (-.24,-.12):
 bar((-.99,yy,1.038),(-.67,yy+.023,1.04),.008,3);bar((-1.12,yy-.013,1.040),(-.98,yy,1.040),.016,2)
slab(-1.32,.49,1.795,.266,.022,.335,11,.007);sign(-1.32,.477,1.795,.251,.318,15)
# Task lamps locate source of warm highlights; visible metal shade and glowing inner diffusers.
for x in (-.95,.87):
 bar((x,.38,2.30),(x,.03,2.201),.018,0);lat(x,.03,2.102,[(0,.135),(.011,.141),(.085,.045),(.115,.033)],0,28)
 lat(x,.03,2.099,[(0,.110),(.006,.129)],8,24)
# Custom compact backlit slotted tubes in rear service alcove.
for x in (-1.42,-.01,1.41):conduit([(x,.532,1.06),(x,.532,1.87),(x+.036,.532,1.91)],.012,7)
sign(.998,-.547,.65,.25,.174,14)
exec(compile((P/'bench_detail.inc').read_text(encoding='utf-8'),str(P/'bench_detail.inc'),'exec'),globals())
# Separate street props (independent model pivots centered at floor).
g=Batch('Arc09_GridCabinet')
slab(0,0,.044,.70,.46,.088,4);slab(0,0,.578,.616,.37,1.003,1,.036)
slab(0,-.20,.60,.547,.048,.883,0,.019);slab(0,-.228,.608,.499,.023,.841,1,.013)
sign(-.054,-.241,.85,.282,.174,14);slab(.193,-.243,.6,.053,.033,.165,3,.010)
for j in range(7):
 slab(-.032,-.253,.260+j*.039,.362,.024,.021,0,.004)
for x in (-.23,.23):
 for z in (.22,.96):sweep([(x,-.236,z),(x,-.247,z)],.011,3,8)
slab(0,0,1.094,.668,.412,.092,0,.018)
g=Batch('Arc09_FieldStool');stool(0,0)
g=Batch('Arc09_DrainSump')
# Surface sits slightly above finished road; recessed grating and downstream contact flange.
slab(0,0,.014,1.1,.42,.028,0,.008)
for y in (-.167,.167):slab(0,y,.034,1.07,.041,.035,3,.005)
for i in range(21):
 x=-.495+i*.0495
 ff=[(-.008,-.15,-.013),(.008,-.15,-.013),(.0095,-.15,-.008),(.0095,-.15,.011),(.006,-.15,.016),(-.006,-.15,.016),(-.0095,-.15,.011),(-.0095,-.15,-.008)]
 vv=[(x+a,y+dy,.032+z) for dy in (0,.30) for a,y,z in ff]
 g.add(vv,[tuple(range(8)),tuple(range(15,7,-1))]+[(j,j+8,(j+1)%8+8,(j+1)%8) for j in range(8)],3)
for x in (-.498,.498):
 for y in (-.168,.168):lat(x,y,.050,[(0,.011),(.005,.010)],0,6)
objs=[s.finish() for s in groups]
for src,o in zip(groups,objs):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.export_scene.fbx(filepath=str(OUT/(src.name+'.fbx')),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,global_scale=1.0,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_space_transform=True,bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
counts['_surface_name']=mat.name
(REV/'StreetStats.json').write_text(json.dumps(counts,indent=2),encoding='utf-8')
# review setup (no studio lights in Unity export). Save only this isolated scene as an author stage.
for ob,loc in zip(objs,[(0,0,0),(1.98,-.10,0),(-1.71,-.96,0),(1.00,-1.24,0)]):ob.location=loc
def area(name,where,power,col,size,target):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=col;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=where;o.rotation_euler=(Vector(target)-Vector(where)).to_track_quat('-Z','Y').to_euler()
area('Arc09 soft front',(-2.8,-3.3,4.4),320,(.67,.82,1),3.7,(0,0,1.16))
area('Arc09 copper edge',(2.7,.45,3.7),280,(1,.57,.29),2,(0,0,1.15))
area('Arc09 mint pavement',(1.7,-2.6,.6),85,(.49,.90,1),2,(0,0,.94))
for x in (-.95,.87):area('Arc09 visible worklamp',(x,.03,2.08),23,(1,.56,.25),.24,(x,-.18,.99))
# neutral rain-dark studio stage; excluded from FBX files.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.009));floor=bpy.context.object;floor.name='ARC09 review floor only'
floorM=bpy.data.materials.new('ARC09 stage asphalt');floorM.diffuse_color=(.027,.035,.040,1);floorM.use_nodes=True;fp=floorM.node_tree.nodes.get('Principled BSDF');fp.inputs['Base Color'].default_value=(.027,.035,.040,1);fp.inputs['Roughness'].default_value=.36;floor.data.materials.append(floorM)
world=bpy.data.worlds.new('ARC09 Night');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.111,.145,.186,1);world.node_tree.nodes['Background'].inputs[1].default_value=.35;scene.world=world
cd=bpy.data.cameras.new('ARC09 Proof');cam=bpy.data.objects.new('ARC09 Proof',cd);scene.collection.objects.link(cam);scene.camera=cam
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100;scene.render.resolution_x=1120;scene.render.resolution_y=720;scene.render.image_settings.file_format='PNG'
def look(loc,target,lens):
 cam.location=loc;cam.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler();cd.lens=lens
look((3.78,-7.28,2.92),(.05,0,1.22),47)
bpy.data.libraries.write(str(P/'Arc09_Kiosk.blend'),{scene},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
for nm,loc,target,lens in [('Kiosk_Overview',(3.78,-7.28,2.92),(.05,0,1.20),47),('Kiosk_Bench',(-.25,-2.75,1.78),(-.10,.08,1.42),43)]:
 look(loc,target,lens);scene.render.filepath=str(REV/(nm+'.png'));bpy.ops.render.render(write_still=True,scene=scene.name)
bpy.context.window.scene=old
print('ARC/09 COMPLETE',counts,flush=True)