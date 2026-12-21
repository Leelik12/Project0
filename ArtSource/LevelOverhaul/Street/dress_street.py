"""ARC/09 complementary outdoor kit, original models. Run from local Blender MCP.
Set STREET_DRESS_STAGE_ONLY=1 to keep FBX in Review pending Unity's exit.
Leaves existing kiosk geometry/texture/scene files untouched."""
import os,runpy,types,sys
from pathlib import Path
src=Path(__file__).resolve().parent
head=(src/'build.py').read_text(encoding='utf-8').split('# Main kiosk - asymmetric hood')[0]
exec(compile(head.replace("'ARC09_AssetProof'","'ARC09_OutdoorDressProof'").replace("'StreetArc09PBR'","'StreetDressAtlasSlot'"),str(src/'build.py'),'exec'))
STAGE=os.environ.get('STREET_DRESS_STAGE_ONLY','1')=='1'
DEST=REV if STAGE else OUT
def prism(pnts,axis,u,v,k,rounded=False):
 # Outward winding of simple convex/concave planar silhouette.
 axes={0:(1,2),1:(2,0),2:(0,1)}
 aa,bb=axes[axis]
 vs=[]
 for z in (u,v):
  for x,y in pnts:
   q=[0.,0.,0.];q[axis]=z;q[aa]=x;q[bb]=y;vs.append(tuple(q))
 n=len(pnts)
 area=sum(x*pnts[(i+1)%n][1]-y*pnts[(i+1)%n][0] for i,(x,y) in enumerate(pnts))
 lo=tuple(reversed(range(n))) if area>0 else tuple(range(n))
 fs=[lo,tuple(i+n for i in reversed(lo))]
 for i in range(n):
  a,b=i,(i+1)%n
  fs.append((a,b,b+n,a+n) if area>0 else (b,a,a+n,b+n))
 g.add(vs,fs,k,range(2,len(fs)) if rounded else ())
def cub(x,y,z,w,d,h,k,b=.008): 
 # A low segment chamfered section, suited to narrow trim.
 cc=min(b,w*.25,h*.25); ll=[(z-h/2,x-w/2+cc),(z-h/2,x+w/2-cc),(z-h/2+cc,x+w/2),(z+h/2-cc,x+w/2),(z+h/2,x+w/2-cc),(z+h/2,x-w/2+cc),(z+h/2-cc,x-w/2),(z-h/2+cc,x-w/2)]
 prism(ll,1,y-d/2,y+d/2,k)
def nut(x,y,z,rad=.010,depth=.009,k=3):
 sweep([(x,y+depth*.45,z),(x,y-depth*.35,z),(x,y-depth*.5,z)],rad,k,6,[rad,rad,rad*.86])
 bar((x-rad*.56,y-depth*.52,z+rad*.24),(x+rad*.56,y-depth*.52,z-rad*.24),rad*.10,0)
def xy_band(a,b,w,t,k):
 va,vb=Vector(a),Vector(b);d=(vb-va).normalized();wide=d.cross(Vector((1,0,0))).normalized() if abs(d.x)>.95 else Vector((1,0,0)).cross(d).cross(d).normalized();nn=d.cross(wide).normalized()
 pts=[tuple(q+s*wide*w/2+r*nn*t/2) for q in (va,vb) for s,r in ((-1,-1),(1,-1),(1,1),(-1,1))]
 g.add(pts,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],k)
def round2(rx,ry,rad,n=5):
 a=[]
 for sx,sy,ofs in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,3*pi/2)]:
  for i in range(n):
   th=ofs+pi/2*i/(n-1);a.append((sx*(rx-rad)+rad*cos(th),sy*(ry-rad)+rad*sin(th)))
 return a
def frame_y(x,y,z,rx,rz,r,rr,depth,k):
 a=round2(rx,rz,r);b=round2(rx-rr,rz-rr,max(.003,r-rr*.82))
 v=[(x+xx,y+j*depth,z+zz) for j in (0,1) for per in (a,b) for xx,zz in per]
 L=len(a);f=[]
 for i in range(L):
  ni=(i+1)%L
  f.extend([(i,ni,L+ni,L+i),(2*L+i,3*L+i,3*L+ni,2*L+ni),(i,2*L+i,2*L+ni,ni),(L+i,L+ni,3*L+ni,3*L+i)])
 g.add(v,f,k)
# 01. Weather-hooped freight cover, used instead of an exposed foam crate.
g=Batch('ST08_TarpFreight')
for x in (-.43,0,.43):
 slab(x,0,.042,.126,.762,.084,0,.018)
slab(0,0,.132,1.087,.777,.118,5,.026)
def cloth(x,y):
 # sagged fabric under alternating tension straps; a thick rolled seam and proper rear hem.
 edge=(x/.54)**2;wy=abs(y)/.39
 return .74-.085*edge-.065*wy**4+.013*cos(x*37+1.6*y)*(.35+wy*.75)+.009*sin(y*44+x*16)
nx,ny=29,21; vv=[]
for j in range(ny):
 for i in range(nx):
  x=-.543+1.086*i/(nx-1);y=-.389+.778*j/(ny-1);vv.append((x,y,cloth(x,y)))
ff=[(j*nx+i,j*nx+i+1,(j+1)*nx+i+1,(j+1)*nx+i) for j in range(ny-1) for i in range(nx-1)];g.add(vv,ff,1,range(len(ff)))
for key in (-1,1):
 for side in ('front','end'):
  verts=[]; div=30;rows=8
  for j in range(rows):
   t=j/(rows-1)
   for i in range(div+1):
    a=2*i/div-1
    x,y=(a*.543,key*.389) if side=='front' else (key*.543,a*.389)
    dx,dy=(0,key) if side=='front' else (key,0)
    sh=(.007*sin(a*37+t*2)+.012*sin(a*16-t*2))*(sin(t*pi)+.34*t)
    verts.append((x+dx*sh,y+dy*sh,cloth(x,y)*(1-t)+(.245+.013*sin(9*a)) * t))
  faces=[]
  for j in range(rows-1):
   for i in range(div):
    a=j*(div+1)+i;d=(a,a+div+1,a+div+2,a+1)
    faces.append(d[::-1] if (key==1)==(side=='front') else d)
  g.add(verts,faces,1,range(len(faces)))
  sweep(verts[-(div+1):],.008,0,6)
for x in (-.342,.337):
 vals=[(x,-.402,.196),(x,-.395,.40),(x,-.389,.55)]
 vals.extend((x,-.387+.774*j/28,cloth(x,-.387+.774*j/28)+.007) for j in range(29))
 vals.extend([(x,.395,.40),(x,.396,.20)])
 for a,b in zip(vals,vals[1:]):xy_band(a,b,.052,.007,2)
 frame_y(x,-.410,.422,.034,.045,.009,.006,.007,3)
 stripx(x,-.416,.418,.051,.0035,3)
 nut(x,-.411,.247,.013,.003)
cub(.065,-.397,.45,.220,.010,.143,0,.011);sign(.065,-.404,.45,.204,.128,14)
# 02. Short exterior wheel stand, both mounting plates and welding visible.
g=Batch('ST08_CourierRack')
for x in (-.515,.515):
 slab(x,0,.021,.135,.378,.042,3,.009)
 for y in (-.139,.139):
  lat(x,y,.041,[(0,.013),(.006,.013),(.010,.009)],0,8)
for y in (-.138,.138):bar((-.515,y,.061),(.515,y,.061),.025,0)
for i,x in enumerate((-.359,0,.359)):
 path=[(x-.078, -.137,.071),(x-.094,-.095,.250),(x-.097,-.039,.594)]
 path.extend((x-.097*cos(a),-.039+.081*sin(a),.585+.093*sin(a)) for a in [j*pi/14 for j in range(1,14)])
 path.extend([(x+.097,-.039,.594),(x+.094,-.095,.250),(x+.078,-.137,.071)])
 sweep(path,.022,3,10)
 for xx in (x-.078,x+.078):lat(xx,-.137,.060,[(0,.027),(.021,.026),(.034,.023)],0,12)
 for y1,y2 in ((-.086,-.060),):
  for xx in (x-.094,x+.094):bar((xx,y1,.313),(xx,y2,.440),.023,2)
cub(0,.146,.11,.327,.019,.036,0,.004)
# 03. Actual overlapping louvers over an industrial wall air return.
g=Batch('ST08_WallAirReturn')
slab(0,.037,.348,.888,.11,.663,0,.02)
frame_y(0,-.157,.348,.466,.338,.046,.048,.193,1)
frame_y(0,-.166,.35,.408,.272,.034,.016,.018,3)
for j in range(10):
 z=.127+j*.047
 sec=[(-.153,z-.008),(-.137,z-.006),(-.10,z+.022),(-.018,z+.025),(-.014,z+.038),(-.10,z+.034)]
 prism(sec,0,-.388,.388,3)
for x in (-.431,.431):
 for z in (.07,.624):nut(x,-.166,z,.015)
for j in range(9):nut(-.272+j*.068,-.170,.076,.008,.004)
for x in (-.331,.331):
 slab(x,.066,.358,.058,.068,.594,3,.008)
sign(.0,-.158,.652,.264,.063,14)
# 04. Real rain-protected downcast light, no implied free-standing wall.
g=Batch('ST08_TaskLamp')
slab(0,.007,.172,.163,.077,.322,0,.018)
for x in (-.054,.054):
 for z in (.037,.296):nut(x,-.033,z)
sweep([(0,-.022,.239),(0,-.145,.268),(0,-.268,.252),(0,-.319,.182),(0,-.321,.140)],.023,0,14)
for xx in (-.154,.154):
 for i in range(3): cub(xx,-.321,.170+i*.014,.041,.203,.009,3,.001)
sec=[(-.464,.161),(-.443,.210),(-.382,.246),(-.254,.239),(-.198,.209),(-.181,.175),(-.20,.142),(-.452,.142)]
prism(sec,0,-.177,.177,0)
slab(0,-.324,.135,.337,.234,.037,3,.007);slab(0,-.331,.113,.296,.203,.021,8,.01)
for xx in (-.132,-.066,0,.066,.132):
 bar((xx,-.416,.104),(xx,-.235,.104),.0035,0)
for y in (-.391,-.323,-.255):bar((-.151,y,.102),(.151,y,.102),.004,0)
# 05. Wall downpipe with an open, cut end (not a solid torus).
g=Batch('ST08_RainDownpipe')
def pipe_shell(pts,outer,inner,seg,k):
 pts=[Vector(p) for p in pts];vs=[];ref=Vector((1,0,0))
 for i,pnt in enumerate(pts):
  dire=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  ax=(ref-dire*ref.dot(dire)).normalized();by=dire.cross(ax).normalized()
  for rr in (outer,inner):
   for j in range(seg):
    a=2*pi*j/seg;vs.append(tuple(pnt+(ax*cos(a)+by*sin(a))*rr))
 f=[]; sm=[]
 for i in range(len(pts)-1):
  for j in range(seg):
   a=i*seg*2+j;b=i*seg*2+(j+1)%seg
   sm.extend([len(f),len(f)+1]);f.extend([(a,b,b+2*seg,a+2*seg),(a+seg,a+3*seg,b+3*seg,b+seg)])
 for j in range(seg):
  q=(j+1)%seg;last=(len(pts)-1)*seg*2;f.extend([(j,j+seg,q+seg,q),(last+j,last+q,last+q+seg,last+j+seg)])
 g.add(vs,f,k,sm)
pts=[(0,-.083,2.50),(0,-.083,2.37),(0,-.098,2.29),(0,-.152,2.24),(0,-.213,2.235),(0,-.268,2.206),(0,-.289,2.14),(0,-.29,1.93),(0,-.29,.40),(0,-.299,.29),(0,-.324,.219),(0,-.397,.149),(0,-.464,.095),(0,-.497,.088)]
pipe_shell(pts,.072,.062,18,0);pipe_shell(pts[-3:],.077,.063,18,3)
for z in (.50,1.289,1.948):
 lat(0,-.29,z,[(0,.071),(.006,.080),(.026,.081),(.033,.073)],3,20)
 slab(0,-.12,z+.018,.161,.238,.053,0,.009)
 for x in (-.075,.075):nut(x,-.249,z+.014,.008)
sweep([(0,-.278,.603),(0,-.375,.643),(0,-.416,.654)],.067,0,18,[.064,.062,.060])
nut(0,-.418,.654,.043,.018,3)
for j in range(8):
 t=2*pi*j/8
 bar((.054*cos(t),-.422,.654+.054*sin(t)),(.058*cos(t),-.436,.654+.058*sin(t)),.004,3)
# 06. Retrofit rain diverter channel, an open folded profile with coarse seam.
g=Batch('ST08_DripRail')
sec=[(-.247,.05),(-.242,.047),(-.241,.015),(-.226,.009),(-.089,.018),(-.050,.044),(-.049,.130),(-.035,.13),(-.037,.039),(-.076,.007),(-.231,-.004),(-.257,.003),(-.258,.05)]
prism(sec,0,-.747,.747,3);prism(sec,0,-.704,-.680,0);prism(sec,0,.680,.704,0)
prism([(-.251,.006),(-.223,.012),(-.08,.022),(-.065,.044),(-.058,.061),(-.253,.061)],0,-.749,-.731,0)
pipe_shell([(.699,-.15,.011),(.699,-.15,-.098)],.031,.026,14,3)
for x in (-.468,0,.468):
 cub(x,-.022,.07,.092,.032,.17,0,.006)
 prism([(-.039,.08),(-.219,.009),(-.235,.009),(-.210,.034),(-.042,.114)],0,x-.012,x+.012,2)
 for z in (.002,.126):nut(x,-.040,z,.011)
for x in (-.62,-.3,0,.3,.62):nut(x,-.260,.023,.005,.003)
# 07. Public service call panel with inset speaker, knurled button, and cast cover.
g=Batch('ST08_PublicIntercom')
slab(0,-.01,.229,.308,.112,.465,1,.031)
frame_y(0,-.083,.23,.134,.211,.024,.021,.020,3)
slab(0,-.073,.228,.226,.030,.378,0,.012)
slab(0,-.102,.314,.161,.030,.116,5,.010)
for jj in range(6):
 z=.274+jj*.016
 for ii in range(9):
  x=-.060+ii*.015+(jj%2)*.005
  sweep([(x,-.118,z),(x,-.120,z)],.0037,0,8)
for x in (-.114,.114):
 for z in (.044,.409):nut(x,-.091,z,.012)
sweep([(0,-.087,.155),(0,-.108,.155),(0,-.119,.155)],.049,3,26,[.050,.048,.043])
sweep([(0,-.118,.155),(0,-.124,.155),(0,-.127,.155)],.043,0,24,[.039,.035,.034])
p=[(.019*cos(i*pi/16),-.128,.155+.019*sin(i*pi/16)) for i in range(33)];sweep(p,.003,8,7)
# Industrial stencilled CALL letters constructed with very small raised ceramic strokes.
def strokes(msg,xx,z,y,step,k):
 st={'C':[(1,1,0,1),(0,1,0,0),(0,0,1,0)],'A':[(0,0,.5,1),(.5,1,1,0),(.25,.42,.76,.42)],'L':[(0,1,0,0),(0,0,1,0)]}
 for ch in msg:
  for a,b,c,d in st[ch]:bar((xx+a*step,y,z+b*step*1.25),(xx+c*step,y,z+d*step*1.25),step*.09,k)
  xx+=step*1.50
strokes('CALL',-.047,.068,-.090,.018,6)
for j in range(3):sweep([(-.020+j*.020,-.087,.391),(-.020+j*.020,-.093,.391)],.005,9 if j==0 else 0,10)
sweep([(0,-.038,.017),(0,-.037,-.055),(.045,-.031,-.108),(.098,-.021,-.131),(.116,-.016,-.181)],.006,5,8)
# 08. Asymmetric wall junction kit / liftable cover and two direction-of-flow conduits.
g=Batch('ST08_ConduitInspection')
slab(-.198,.016,.274,.35,.11,.454,0,.014)
slab(-.198,-.059,.279,.327,.070,.406,1,.023)
frame_y(-.197,-.101,.277,.146,.178,.028,.011,.014,3)
cub(-.197,-.103,.274,.239,.016,.276,0,.012)
for x in (-.32,-.076):
 for z in (.126,.423):nut(x,-.120,z,.010)
sign(-.197,-.112,.275,.154,.177,14)
for z in (.203,.351):
 slab(-.370,-.078,z,.057,.058,.046,3,.006)
for xx,zz,Y,col in ((-.292,.09,-.03,0),(-.100,.106,-.03,3)):
 y=Y
 pts=[(xx,y,zz),(xx,y,zz-.095),(xx+.03,y,zz-.139),(xx+.09,y,zz-.152),(.305,y,zz-.15),(.412,y,zz-.112),(.442,y,zz-.047),(.442,y,zz+.31)]
 sweep(pts,.018,col,10)
 for x in (.083,.324):
  sweep([(x-.019,y,zz-.15),(x+.019,y,zz-.15)],.025,0,12)
slab(.44,-.014,.463,.177,.095,.13,1,.013)
for x in (.392,.486):nut(x,-.064,.465,.011)
slab(.092,-.005,.316,.240,.043,.049,0,.008)
for x in (.012,.17):
 bar((x,-.034,.316),(x+.029,-.034,.316),.0014,6)
obj=[]
for b in groups:
 o=b.finish(); obj.append(o); assert len(o.data.materials)==1 and len(o.data.uv_layers)>0
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.export_scene.fbx(filepath=str(DEST/(b.name+'.fbx')),use_selection=True,object_types={'MESH'},use_mesh_modifiers=True,global_scale=1.0,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_space_transform=True,bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
counts['_surface_name']=mat.name; counts['_stage_only']=STAGE
(REV/'StreetDressStats.json').write_text(json.dumps(counts,indent=2),encoding='utf-8')
# Real model beauty sheets. Lights and board are never exported.
def light(name,where,power,col,size,target):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.color=col;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=where;o.rotation_euler=(Vector(target)-Vector(where)).to_track_quat('-Z','Y').to_euler()
light('Cool key',(-4.2,-4.8,6.1),970,(.72,.87,1),5,(0,0,1.4));light('Soft box',(3.7,-2.5,4.0),680,(1,.69,.45),4,(0,0,1));light('Edge',(2.5,1.4,4.3),620,(.42,.78,1),3,(0,0,1.3))
world=bpy.data.worlds.new('Outdoor charcoal');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.105,.151,.208,1);world.node_tree.nodes['Background'].inputs[1].default_value=.35;scene.world=world
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.008));floor=bpy.context.object;floor.name='Outdoor asset stage only';fm=bpy.data.materials.new('Outdoor Charcoal');fm.diffuse_color=(.026,.041,.052,1);fm.use_nodes=True;fp=fm.node_tree.nodes.get('Principled BSDF');fp.inputs['Base Color'].default_value=(.018,.032,.042,1);fp.inputs['Roughness'].default_value=.53;floor.data.materials.append(fm)
camd=bpy.data.cameras.new('Outdoor proofs');cam=bpy.data.objects.new('Outdoor proofs',camd);scene.collection.objects.link(cam);scene.camera=cam
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True;scene.render.resolution_percentage=100;scene.render.resolution_x=1500;scene.render.resolution_y=720;scene.render.image_settings.file_format='PNG'
camd.type='ORTHO'
views=[
 ('StreetDress_Curb',[(0,(-1.75,0,0)),(1,(-.27,0,0)),(2,(1.00,0,.055)),(3,(1.92,0,.206))],(1.33,-7.0,3.98),(0,0,.44),5.28),
 ('StreetDress_Utilities',[(4,(-1.47,0,0)),(5,(.63,0,1.76)),(6,(-.63,0,.70)),(7,(.64,0,.45))],(.71,-7.0,2.60),(-.18,0,1.30),4.32)]
for nm,placements,eye,target,size in views:
 for b in obj:b.hide_render=True
 for idx,pos in placements:obj[idx].hide_render=False;obj[idx].location=pos
 cam.location=eye;cam.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler();camd.ortho_scale=size
 if os.environ.get('STREET_DRESS_SKIP_PROOF','0')!='1':
  scene.render.filepath=str(REV/(nm+'.png'));bpy.ops.render.render(write_still=True,scene=scene.name)
# Editable stage, both groups visible but one camera; original project scene returned.
for o in obj:o.hide_render=False
for idx,pos in views[0][1]:obj[idx].location=Vector(pos)+Vector((0,-2.2,0))
bpy.data.libraries.write(str(src/'StreetDress_08.blend'),{scene},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
bpy.context.window.scene=old
print('StreetDress8 complete', {b.name:counts[b.name]['triangles'] for b in groups},flush=True)