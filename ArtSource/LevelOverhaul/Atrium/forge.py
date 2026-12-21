"""Transfer Ward: in-place Blender-MCP authoring for Project0. One mesh/object per FBX, named URP remaps, metric ground pivots."""
from pathlib import Path
import math, json, re, hashlib, os
import bpy, bmesh
from mathutils import Vector
from math import sin,cos,pi,tau
SRC=Path(__file__).resolve().parent
PROJECT=SRC.parents[2]
A=PROJECT/'Assets/_Project/Art/Atrium'
OUT=PROJECT/'Assets/_Project/Art/LevelOverhaul/Atrium'
OUT.mkdir(parents=True,exist_ok=True)
def gd(p): return re.search(r'(?m)^guid: (\w{32})',p.with_name(p.name+'.meta').read_text(encoding='utf-8-sig'))[1]
def guid(p): return hashlib.md5(('ProjectZero/TransferWard/'+p.name).encode()).hexdigest()
def meta(p,template):
 q=p.with_name(p.name+'.meta')
 if not q.exists(): q.write_text(re.sub(r'(?m)^guid: \w{32}', 'guid: '+guid(p), template.read_text(encoding='utf-8-sig')),encoding='utf-8')
def files():
 tex=OUT/'TransferPrint.png';meta(tex,A/'UndercitySign.png.meta')
 for n,em in [('A7_TransferPrint',False),('A7_TransferDisplay',True)]:
  p=OUT/(n+'.mat');meta(p,A/'Q7_PowderCoat.mat.meta')
  s=(A/'Q7_PowderCoat.mat').read_text(encoding='utf-8-sig').replace('m_Name: Q7_PowderCoat','m_Name: '+n)
  for key in ['_BaseMap','_MainTex','_EmissionMap','_BumpMap']:
   v=('{fileID: 2800000, guid: '+gd(tex)+', type: 3}') if key in ['_BaseMap','_MainTex'] or key=='_EmissionMap' and em else '{fileID: 0}'
   s=re.sub(r'(?m)^    - '+key+r':\n        m_Texture: [^\n]+\n        m_Scale: [^\n]+\n        m_Offset: [^\n]+','    - '+key+':\n        m_Texture: '+v+'\n        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}',s)
  s=s.replace('  m_ValidKeywords:\n  - _NORMALMAP','  m_ValidKeywords:\n  - _EMISSION' if em else '  m_ValidKeywords: []')
  for k in ['_BaseColor','_Color']:s=re.sub(r'(?m)^    - '+k+r': .+$','    - '+k+': {r: 1, g: 1, b: 1, a: 1}',s)
  if em:s=s.replace('_EmissionColor: {r: 0, g: 0, b: 0, a: 1}','_EmissionColor: {r: 0.6, g: 0.75, b: 0.69, a: 1}').replace('m_LightmapFlags: 4','m_LightmapFlags: 2')
  p.write_text(s,encoding='utf-8')
files()
spec={
'P':('Q7_PowderCoat',(.085,.136,.152),.05,.51,'Q7_AlloyPhotoCrop.png'),
'C':('UC_BakedOchre',(.39,.17,.061),.14,.49,'Q7_AlloyPhotoCrop.png'),
'S':('Q7_BrushedAlloy',(.39,.44,.44),.84,.32,'Q7_AlloyPhotoCrop.png'),
'R':('Q7_Rubber',(.022,.032,.031),0,.76,None),
'I':('Q7_ABS',(.43,.48,.42),.04,.42,'Q7_AlloyPhotoCrop.png'),
'A':('UC_CellGreen',(.038,.47,.35),.2,.23,None),
'F':('Q7_RepairTextile',(.12,.20,.17),0,.74,'../CyberStreet/CS_MarketFabric_Base.png'),
'T':('A7_TransferPrint',(1,1,1),.01,.54,'@'),
'D':('A7_TransferDisplay',(1,1,1),.05,.34,'@')}
M={}
def mkmat(k):
 n,col,metal,rough,image=spec[k];m=bpy.data.materials.new('A7MCP_'+n);m.use_nodes=True;m.diffuse_color=(*col,1)
 bs=m.node_tree.nodes.get('Principled BSDF');L=m.node_tree.links;N=m.node_tree.nodes
 bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 if image:
  path=OUT/'TransferPrint.png' if image=='@' else A/image
  im=N.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(path),check_existing=True)
  if k in ('T','D'):L.new(im.outputs['Color'],bs.inputs['Base Color'])
  else:
   tint=N.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=.60;tint.inputs[1].default_value=(*col,1);L.new(im.outputs['Color'],tint.inputs[2]);L.new(tint.outputs[0],bs.inputs['Base Color'])
  if k=='D':L.new(im.outputs['Color'],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=.60
 if k=='A':bs.inputs['Emission Color'].default_value=(*col,1);bs.inputs['Emission Strength'].default_value=1.5
 if k not in ('T','D','A'):
  im=N.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(str(A/('AtriumBrushedNormal.png' if k=='S' else 'Q7_MicroporeNormal.png')),check_existing=True)
  nm=N.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.26;L.new(im.outputs['Color'],nm.inputs['Color']);L.new(nm.outputs[0],bs.inputs['Normal'])
 return m
for k in spec:M[k]=mkmat(k)
class Mesh:
 def __init__(s):s.v=[];s.f=[];s.mi=[];s.smooth=[];s.uvspecial={};s.keys=[]
 def part(s,vs,fs,k,sm=()):
  if k not in s.keys:s.keys.append(k)
  off=len(s.v);a=len(s.f);s.v+=list(vs);s.f.extend(tuple(i+off for i in f) for f in fs);s.mi += [s.keys.index(k)]*len(fs);s.smooth+= [j in sm for j in range(len(fs))];return a
 def obj(s,n):
  me=bpy.data.meshes.new(n);me.from_pydata(s.v,[],s.f);me.materials.clear()
  for k in s.keys:me.materials.append(M[k])
  me.update(calc_edges=True);uv=me.uv_layers.new(name='BaseUV')
  for f in me.polygons:
   f.material_index=s.mi[f.index];f.use_smooth=s.smooth[f.index];nrm=f.normal;a=max(range(3),key=lambda j:abs(nrm[j]))
   for j,li in enumerate(f.loop_indices):
    x,y,z=me.vertices[me.loops[li].vertex_index].co
    uv.data[li].uv=s.uvspecial[f.index][j] if f.index in s.uvspecial else (((y,z),(x,z),(x,y))[a][0]*1.63+.09,((y,z),(x,z),(x,y))[a][1]*1.63+.11)
  assert not me.validate(verbose=False),n
  ob=bpy.data.objects.new(n,me);scene.collection.objects.link(ob);return ob
def rr(w,h,r,N=5):
 r=max(.0001,min(r,w*.494,h*.494));v=[]
 for x,z,t0 in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)]:
  for i in range(N+1):
   t=math.radians(t0+90*i/N);v.append((x+r*cos(t),z+r*sin(t)))
 return v
def shell(x,y,z,w,d,h,k='P',r=.033,b=.008):
 # Four sections along depth produce a rounded face, a square seat, and a distinct edge highlight.
 b=max(.0003,min(b,d*.23,h*.12,w*.12));vs=[];f=[];S=0
 for yy,sh in [(y-d/2,b),(y-d/2+b,0),(y+d/2-b,0),(y+d/2,b)]:
  loop=rr(w-2*sh,h-2*sh,max(.0002,r-sh));S=len(loop);vs += [(x+xx,yy,z+zz) for xx,zz in loop]
 f.append(tuple(range(S)))
 for row in range(3):
  for i in range(S):
   j=(i+1)%S;a=row*S+i;c=row*S+j;f.append((c,a,a+S,c+S))
 f.append(tuple(range(4*S-1,3*S-1,-1)));g.part(vs,f,k)
def rod(a,b,profile,k,N=20):
 a,b=Vector(a),Vector(b);v=b-a;axis=v.normalized();p=axis.cross(Vector((0,0,1)) if abs(axis.z)<.88 else Vector((0,1,0))).normalized();q=axis.cross(p);vs=[];fs=[]
 for z,r in profile:vs += [a+v*z+r*(p*cos(i*tau/N)+q*sin(i*tau/N)) for i in range(N)]
 fs.append(tuple(reversed(range(N))));smooth=[]
 for j in range(len(profile)-1):
  for i in range(N):
   a0=j*N+i;b0=j*N+(i+1)%N;fs.append((a0,b0,b0+N,a0+N));smooth.append(len(fs)-1)
 fs.append(tuple(range((len(profile)-1)*N,len(profile)*N)));g.part(vs,fs,k,smooth if N>10 else ())
def cyl(a,b,r,k='S',N=20):rod(a,b,[(0,r*.91),(.065,r),(.935,r),(1,r*.91)],k,N)
def tube(coords,r,k='R',N=9):
 pts=[Vector(p) for p in coords];vs=[];fs=[];p=None
 for i,v in enumerate(pts):
  t=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized()
  if p is None:p=t.cross(Vector((0,0,1)) if abs(t.z)<.85 else Vector((1,0,0))).normalized()
  p=(p-t*p.dot(t)).normalized();q=t.cross(p)
  vs.extend([v+r*(p*cos(j*tau/N)+q*sin(j*tau/N)) for j in range(N)])
 for i in range(len(pts)-1):
  for j in range(N):
   a=i*N+j;b=i*N+(j+1)%N;fs.append((a,b,b+N,a+N))
 g.part(vs,fs,k,range(len(fs)))
def plate(x,y,z,w,h,idx,em=False):
 j=(idx%2)*.5;i=1-(idx//2+1)*.25;u0=j+.003;u1=j+.497;v0=i+.003;v1=i+.247
 a=g.part([(x-w/2,y,z-h/2),(x+w/2,y,z-h/2),(x+w/2,y,z+h/2),(x-w/2,y,z+h/2)],[(0,1,2,3)],'D' if em else 'T');g.uvspecial[a]=[(u0,v0),(u1,v0),(u1,v1),(u0,v1)]
def bolt(x,y,z,r=.012):
 cyl((x,y+.004,z),(x,y-.005,z),r*1.35,'S',12);cyl((x,y-.004,z),(x,y-.009,z),r,'R',6)
def cornerbolts(x,y,z,w,h,r=.011):
 for dx in [-1,1]:
  for dz in [-1,1]:bolt(x+dx*w/2,y,z+dz*h/2,r)
def btn(x,y,z,r,k='A'):rod((x,y+.002,z),(x,y-.026,z),[(0,r*1.15),(.47,r*1.15),(.56,r),(.88,r), (1,r*.86)],'S',20);cyl((x,y-.022,z),(x,y-.028,z),r*.78,k,20)
def louver(x,y,z,w,h,num):
 shell(x,y,z,w,.012,h,'R',.014,.003)
 for i in range(num):
  zz=z-h*.37+i*h*.74/max(1,num-1);shell(x,y-.009,zz,w*.90,.013,max(.004,h/(num*3)), 'S',.003,.0015)
def foot(x,y,z,w,d):shell(x,y,z,w,d,.065,'R',.025,.009)
def base(x,y,w,d,h):
 shell(x,y,h*.40,w,d,h*.8,'P',.047,.015);shell(x,y,h*.88,w*.90,d*.91,h*.24,'S',.025,.006)
def loops(x,y,z,w,h,r,k='S'): # rounded U handle on face
 tube([(x-w/2,y+.04,z),(x-w/2,y,z),(x-w/2+r,y-.022,z+r),(x+w/2-r,y-.022,z+r),(x+w/2,y,z),(x+w/2,y+.04,z)],h,k)
def dial(x,y,z,r):
 cyl((x,y,z),(x,y-.027,z),r,'S',32);cyl((x,y-.027,z),(x,y-.031,z),r*.83,'I',28)
 for i in range(8):
  t=(-.22+i*.205)*pi;xx=x+cos(t)*r*.60;zz=z+sin(t)*r*.60;tube([(xx,y-.033,zz),(x+cos(t)*r*.72,y-.033,z+sin(t)*r*.72)],r*.02,'R',5)
 tube([(x-r*.13,y-.035,z-r*.07),(x+r*.41,y-.035,z+r*.41)],r*.041,'C',6)
def handset():
 shell(0,0,.345,.46,.165,.69,'P',.066,.015);shell(0,-.091,.346,.413,.023,.634,'C',.042,.006)
 plate(0,-.105,.568,.335,.106,0);louver(.043,-.114,.394,.22,.102,6);btn(.095,-.114,.182,.039,'A');btn(.095,-.114,.10,.018,'I')
 for z in [.232,.422]:rod((-.117,-.114,z),(-.117,-.179,z),[(0,.042),(.45,.044),(1,.028)],'S',18)
 tube([(-.114,-.194,.211),(-.128,-.209,.24),(-.157,-.212,.318),(-.156,-.209,.369),(-.130,-.197,.417),(-.118,-.183,.44)],.026,'R',16)
 for z in [.211,.436]:cyl((-.124,-.183,z),(-.124,-.217,z),.052,'R',24)
 ps=[]
 for i in range(122):
  t=i/121;xx=-.124+.155*t;zz=.184-.144*sin(pi*t)-.071*t;ps.append((xx+.009*sin(tau*t*19),-.188+.012*cos(tau*t*19),zz))
 tube(ps,.004,'R',6);cornerbolts(0,-.104,.346,.364,.571)
def mapbox():
 shell(0,0,.52,1.58,.125,1.04,'P',.064,.014);shell(0,-.072,.52,1.52,.04,.982,'S',.046,.009);shell(0,-.099,.53,1.43,.021,.84,'R',.028,.005)
 plate(0,-.112,.535,1.36,.706,1,True);cornerbolts(0,-.094,.52,1.44,.90,.014)
 for x in [-.48,.48]:
  cyl((x-.097,0,1.018),(x+.097,0,1.018),.024,'S',18);loops(x,-.073,.07,.17,.009,.012)
 shell(0,-.066,1.016,1.65,.254,.052,'P',.026,.009);shell(0,-.185,.989,1.34,.014,.014,'A',.005,.002)
def validator():
 base(0,0,.408,.397,.106);shell(0,.01,.68,.193,.165,1.17,'S',.07,.024)
 shell(0,0,1.235,.336,.268,.555,'P',.097,.031);shell(0,-.142,1.276,.276,.039,.398,'I',.049,.011)
 shell(0,-.170,1.327,.23,.016,.146,'R',.028,.004);plate(0,-.18,1.327,.205,.116,2,True)
 # Circular inductive pickup, bezel, three individual radiating pickup arcs.
 cyl((0,-.148,1.139),(0,-.185,1.139),.079,'R',32)
 for j in range(3):
  r=.018+j*.011;tube([(r*cos(.62+i*.115),-.188,1.130+r*sin(.62+i*.115)) for i in range(18)],.0024,'A',6)
 for x in [-.143,.143]:shell(x,-.081,1.282,.015,.037,.27,'C',.006,.002)
 cornerbolts(0,-.163,1.272,.227,.350,.0065)
def helpdesk():
 foot(-.23,-.01,.034,.105,.40);foot(.23,-.01,.034,.105,.40)
 shell(0,.018,.80,.62,.345,1.51,'P',.091,.032);shell(0,-.164,.55,.548,.045,.84,'C',.039,.009)
 louver(0,-.196,.29,.444,.227,9);shell(0,-.196,.596,.425,.04,.158,'R',.027,.007);shell(0,-.220,.597,.342,.032,.023,'S',.009,.004)
 shell(0,-.108,1.277,.676,.310,.653,'I',.099,.030);shell(0,-.276,1.316,.566,.057,.469,'R',.058,.012);plate(0,-.306,1.314,.505,.313,3,True)
 shell(0,-.312,1.568,.722,.282,.045,'P',.019,.008)
 for i in range(4):btn(-.173+.092*i,-.268,1.052,.016,'A' if i==3 else 'R')
 cornerbolts(0,-.264,1.281,.584,.521);loops(.15,-.214,.796,.116,.009,.010)
def filterbank():
 shell(0,.066,.562,.773,.093,1.12,'P',.048,.013)
 shell(0,-.014,.79,.69,.14,.275,'C',.041,.014);plate(-.047,-.086,.81,.404,.17,4);dial(.235,-.096,.804,.062)
 for j,x in enumerate([-.194,.194]):
  rod((x,-.155,.145),(x,-.155,.716),[(0,.060),(.05,.101),(.085,.115),(.17,.115),(.23,.105),(.76,.105),(.83,.116),(.91,.116),(.96,.094),(1,.081)],'I',32)
  for zz in [.245,.581]:
   cyl((x,-.155,zz-.019),(x,-.155,zz+.019),.113,'S',28);bolt(x,-.271,zz,.010)
  for i in range(12):
   t=i*tau/12;cyl((x+.104*cos(t),-.155+.104*sin(t),.295),(x+.104*cos(t),-.155+.104*sin(t),.520),.004,'S',8)
  cyl((x,-.155,.708),(x,-.155,.741),.068,'S',16);tube([(x,-.155,.735),(x,-.15,.88),(x,-.123,.915),(x,-.02,.92)],.030,'S')
  cyl((x,-.155,.145),(x,-.155,.092),.038,'S',8)
 tube([(-.32,.006,.970),(-.319,-.027,1.027),(-.25,-.056,1.049),(.247,-.056,1.049),(.32,-.027,1.018),(.32,0,.965)],.026,'S',12);cornerbolts(0,.015,.55,.691,.90)
def reel():
 for x in [-.225,.225]:
  foot(x,.006,.035,.126,.52)
  tube([(x,-.225,.064),(x,-.188,.141),(x,-.072,.409),(x,-.022,.457),(x,.044,.439),(x,.20,.094),(x,.21,.062)],.021,'C',14)
 cyl((-.29,0,.392),(.29,0,.392),.046,'S',22)
 cyl((-.150,0,.392),(.150,0,.392),.129,'R',36)
 for x in [-.167,.167]:
  cyl((x-.013,0,.392),(x+.013,0,.392),.262,'C',40)
  cyl((x-.017,0,.392),(x+.017,0,.392),.067,'S',24)
 ps=[]
 for i in range(275):
  t=i/274;ang=t*tau*9.5;ps.append((-.134+t*.267,.149*cos(ang),.392+.149*sin(ang)))
 tube(ps,.014,'R',8)
 tube([(.137,-.148,.387),(.15,-.18,.323),(.113,-.225,.24),(.078,-.246,.183),(.066,-.26,.124)],.014,'R',9)
 rod((.065,-.26,.14),(.063,-.266,.072),[(0,.017),(.24,.018),(.35,.028),(.77,.028),(1,.015)],'S',10)
 tube([(.248,0,.392),(.269,0,.392),(.273,-.024,.425),(.273,-.104,.514),(.306,-.111,.52)],.014,'S',10);cyl((.294,-.111,.52),(.36,-.111,.52),.022,'R')
 shell(0,-.212,.131,.264,.021,.092,'P',.017,.005);plate(0,-.225,.131,.248,.08,5)
def kitcase():
 shell(0,0,.131,.695,.42,.242,'R',.057,.022);shell(0,-.001,.145,.673,.434,.148,'I',.034,.013);shell(0,.152,.377,.681,.095,.361,'P',.047,.014)
 shell(0,.096,.378,.595,.029,.298,'R',.029,.006);plate(0,.079,.386,.524,.227,6,True)
 for x in [-.244,.244]:cyl((x-.045,.105,.213),(x+.045,.105,.213),.019,'S',16);shell(x,-.224,.134,.078,.032,.094,'S',.012,.003);shell(x,-.243,.141,.032,.016,.049,'R',.007,.003)
 loops(0,-.248,.124,.188,.014,.021)
 for i in range(4):
  x=-.219+i*.087;cyl((x,-.081,.213),(x,-.081,.265+i*.007),.026,'S',16);cyl((x,-.081,.256+i*.007),(x,-.081,.278+i*.007),.027,'A' if i==0 else 'R',16)
 shell(.169,-.016,.240,.126,.204,.039,'P',.016,.005)
 for x in [-.274,.274]:bolt(x,.079,.382,.008)
def tray():
 shell(0,.032,.199,.543,.279,.398,'I',.043,.014);shell(0,-.117,.212,.485,.044,.274,'P',.027,.008)
 shell(0,-.143,.258,.409,.018,.102,'R',.019,.004);plate(0,-.155,.26,.370,.082,7)
 shell(0,-.229,.104,.493,.420,.057,'S',.023,.008)
 for x in [-.225,.225]:shell(x,-.218,.140,.028,.366,.105,'I',.012,.004)
 for j in range(5):
  x=-.160+j*.080
  cyl((x,-.243,.127),(x,-.243,.159),.034,'R',18)
  if j in (0,1,3):
   rod((x,-.243,.148),(x,-.243,.283+.018*j),[(0,.014),(.099,.022),(.71,.022),(.78,.017),(.91,.017),(.94,.022),(1,.022)],'I',18)
   cyl((x,-.243,.267+.018*j),(x,-.243,.291+.018*j),.023,'A' if j==1 else 'C',18)
 cornerbolts(0,-.138,.214,.426,.205,.007)
MODEL=[('A7_LineAssist',handset),('A7_InterchangeMap',mapbox),('A7_PassOptic',validator),('A7_NightDesk',helpdesk),('A7_D9TwinReturn',filterbank),('A7_D9LineCarrier',reel),('A7_ClinicFieldAnalyser',kitcase),('A7_ClinicReturns',tray)]
exec(compile((SRC/'large_fixtures.py').read_text(encoding='utf-8'),str(SRC/'large_fixtures.py'),'exec'),globals())
MODEL.extend(EXTRA)
def fbxmeta(path,keys):
 p=path.with_name(path.name+'.meta');s=(A/'UndercityBatterySwap.fbx.meta').read_text(encoding='utf-8-sig')
 old=gd(path) if p.exists() else guid(path);s=re.sub(r'(?m)^guid: \w{32}','guid: '+old,s)
 rows=''
 for k in keys:
  n=spec[k][0];dest=(OUT if k in ('T','D') else A)/(n+'.mat');rows+='  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: A7MCP_'+n+'\n    second: {fileID: 2100000, guid: '+gd(dest)+', type: 2}\n'
 s=re.sub(r'(?s)  externalObjects:\n.*?\n  materials:','  externalObjects:\n'+rows+'  materials:',s)
 p.write_text(s,encoding='utf-8')
previous=bpy.context.window.scene;scene=bpy.data.scenes.new('A7_MCP_TransferWard');bpy.context.window.scene=scene
models=[];report=[]
try:
 for name,fn in MODEL:
  g=Mesh();fn();o=g.obj(name);models.append(o);bpy.context.view_layer.update()
  me=o.data;me.calc_loop_triangles();tris=len(me.loop_triangles)
  bad=sum(t.area<1e-12 for t in me.loop_triangles);assert not bad,(name,bad)
  for obj in models:obj.select_set(False)
  o.select_set(True);bpy.context.view_layer.objects.active=o
  p=OUT/(name+'.fbx')
  # Name renderer object and source datablocks consistently, including reruns within same Blender session.
  for k in g.keys: 
   if M[k].name!='A7MCP_'+spec[k][0]:raise ValueError('Non-unique Blender material: '+M[k].name)
  assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(p),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',use_custom_props=False)
  fbxmeta(p,g.keys)
  assert p.read_bytes()[:18]==b'Kaydara FBX Binary'
  report.append({'name':name,'dimensions_xyz_m':[round(v,3) for v in o.dimensions],'triangles':tris,'mesh_renderers':1,'submeshes':len(g.keys),'degenerate_triangles':bad,'bytes':p.stat().st_size})
 group=bpy.data.collections.new('TransferWard_A7_source_objects')
 for o in models:group.objects.link(o)
 bpy.data.libraries.write(str(SRC/'TransferWard.blend'),{group},fake_user=True,compress=True)
 (SRC/'mesh-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
 print('TRANSFER WARD EXPORTED',json.dumps(report))
finally:
 bpy.context.window.scene=previous
 bpy.data.scenes.remove(scene)
 for ob in models:bpy.data.objects.remove(ob,do_unlink=True)
 if 'group' in globals():bpy.data.collections.remove(group)
 for m in M.values():bpy.data.materials.remove(m,do_unlink=True)
