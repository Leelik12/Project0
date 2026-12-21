from pathlib import Path
import bpy, json, math, re, uuid
from mathutils import Vector

P=Path(r'G:\GitRepos\Project0'); A=P/'Assets/_Project/Art'
O=A/'LevelOverhaul/Common'; S=P/'ArtSource/LevelOverhaul/Common'
O.mkdir(exist_ok=True,parents=True); S.mkdir(exist_ok=True,parents=True)
prior=bpy.context.window.scene; scene=bpy.data.scenes.new('Common tower architecture')
bpy.context.window.scene=scene
colors=[(.10,.19,.21),(.28,.33,.32),(.03,.04,.05),(.39,.17,.07),(.16,.88,.79)]
files=[A/'CyberStreet/CS_SteelPetrol.mat',A/'Atrium/Q7_BrushedAlloy.mat',A/'Atrium/Q7_PowderCoat.mat',A/'CyberStreet/CS_SteelOcher.mat',A/'Atrium/AT_Cyan.mat']
template=A/'Atrium/AtriumClinicScanner.fbx.meta'
def guid(path):
 return re.search(r'^guid: (\w+)',Path(str(path)+'.meta').read_text(),re.M)[1]
mats=[]
for i,c in enumerate(colors):
 m=bpy.data.materials.new('TD_Common_'+str(i)); mats.append(m); m.diffuse_color=(*c,1); m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF'); bs.inputs['Base Color'].default_value=(*c,1); bs.inputs['Metallic'].default_value=.55; bs.inputs['Roughness'].default_value=.46
 if i==4: bs.inputs['Emission Color'].default_value=(*c,1); bs.inputs['Emission Strength'].default_value=2
parts=[]
def add(o, i, bevel):
 if o.type!='MESH': raise ValueError(o.name)
 o.data.materials.append(mats[i]); bpy.context.view_layer.objects.active=o
 if bevel:
  mod=o.modifiers.new('Folded edge','BEVEL'); mod.width=bevel; mod.segments=2
  bpy.ops.object.modifier_apply(modifier=mod.name)
 parts.append(o)
def box(x,y,z,w,d,h,i=0,b=.014):
 bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z)); o=bpy.context.object
 o.dimensions=(w,d,h); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); add(o,i,min(b,min(w,d,h)*.2))
def bar(a,b,r,i=1,n=10):
 a,b=Vector(a),Vector(b); v=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=v.length,location=(a+b)*.5)
 o=bpy.context.object; o.rotation_euler=v.to_track_quat('Z','Y').to_euler(); add(o,i,0)
def bolt(x,y,z,r=.012):bar((x,y-.010,z),(x,y+.004,z),r,1,6)
def slab(z=.07,w=2,d=1.6):
 box(0,0,z,w,d,.14,2); box(0,0,z+.079,w-.035,d-.032,.019,1,.004)
 for x in (-w*.45,w*.45):
  for y in (-d*.43,d*.43):bar((x,y,z+.082),(x,y,z+.101),.025,2,8)
def rack(x=0,z=.98):
 box(x,0,z,.085,.12,z*2,2,.014); box(x,-.073,z,.055,.025,z*2-.06,1)
 for zz in (.10,z*2-.08):bolt(x,-.09,zz,.015)
def wall(w=2.2):
 box(0,.01,1.07,w,.19,2.14,2)
 rack(-w*.47,1.07);rack(w*.47,1.07)
 for hz,h in [(.27,.48),(1.32,1.54)]:
  box(0,-.091,hz,w-.23,.036,h,0,.014)
  for x in (-w*.36,w*.36):
   for z in (hz-h*.42,hz+h*.42):bolt(x,-.115,z)
 for k in range(7):box(-w*.25+k*.065,-.124,.30,.037,.018,.105,1,.003)
 box(0,-.120,1.80,w*.50,.016,.028,2,.003)
 box(-w*.24,-.133,1.80,w*.13,.012,.012,4,.002)
def cover(high=False):
 h=1.45 if high else .88; w=1.32 if high else 1.53
 box(0,.0,.08,w+.10,.63,.16,2)
 box(0,.0,h*.53,w,.48,h*.94,0,.035)
 box(0,-.246,h*.52,w-.15,.025,h*.67,1)
 for s in (-1,1):
  box(s*w*.40,-.265,h*.52,.112,.049,h*.71,3)
  for z in (.23,h-.14):bolt(s*w*.40,-.30,z)
 box(0,.01,h,w-.065,.56,.08,2)
def rail(join=False):
 xs=(0,) if join else (-.72,.72)
 for x in xs:
  bar((x,0,.08),(x,0,1.11),.033,1,14)
  box(x,0,.035,.16,.17,.07,2)
 for z in (.25,1.09):
  bar((-.82 if not join else -.24,0,z),(.82 if not join else .24,0,z),.023,1,14)
 if not join:
  for x in [-.52,-.26,0,.26,.52]:bar((x,0,.25),(x,0,.90),.014,2)
def cable(straight=True):
 if straight:
  box(0,0,.07,1.60,.20,.052,2)
  for y in (-.11,.11):box(0,y,.10,1.61,.043,.115,1)
  for x in [-.71,-.40,0,.40,.71]:box(x,0,.13,.06,.24,.030,2)
  for y in (-.051,.045):bar((-.78,y,.113),(.78,y,.113),.018,3,10)
 else:
  arc=[(.35*math.cos(j*math.pi/16),.35*math.sin(j*math.pi/16),.11) for j in range(9)]
  for i,(a,b) in enumerate(zip(arc,arc[1:])):
   bar(a,b,.082,2,12);bar((a[0],a[1],.17),(b[0],b[1],.17),.019,3,10)
  for x,y in ((.35,0),(0,.35)):box(x,y,.10,.20,.20,.11,1)
def lamp(hanging):
 l=1.22 if hanging else .52
 if hanging:
  for x in (-.48,.48):bar((x,0,.13),(x,0,.38),.020,2)
 box(0,0,.09,l,.26,.17,2)
 box(0,0,.01,l-.12,.17,.032,4)
 for x in (-l*.43,l*.43):box(x,0,.033,.049,.245,.097,1)
 if not hanging:box(0,.16,.09,l+.09,.08,.28,0)
def frame():
 for x in (-.77,.77):
  box(x,0,1.04,.21,.28,2.1,2);box(x,-.151,1.11,.10,.026,1.92,1);box(x,-.171,1.82,.029,.012,.33,4)
 box(0,0,2.17,1.74,.32,.20,0)
 for x in (-.77,.77):bolt(x,-.176,2.09)
def sign():
 box(0,0,.27,.87,.10,.42,2)
 box(0,-.052,.27,.782,.010,.343,0)
 for s in (-1,1):
  box(s*.405,-.071,.27,.030,.037,.344,1)
 box(0,-.064,.422,.68,.014,.021,4)
 for x in (-.39,.39):
  for z in (.10,.45):bolt(x,-.086,z)
def cage():
 for x in (-.31,.31):
  for y in (-.25,.25):bar((x,y,.04),(x,y,.63),.027,3)
 for z in (.07,.62):
  for y in (-.25,.25):bar((-.31,y,z),(.31,y,z),.027,3)
  for x in (-.31,.31):bar((x,-.25,z),(x,.25,z),.027,3)
 box(0,0,.24,.53,.42,.34,2);box(0,-.219,.27,.441,.012,.28,0)
 for x in [-.15,-.09,-.03,.03,.09,.15]:box(x,-.235,.28,.026,.015,.11,1)
 box(0,-.244,.368,.281,.012,.020,4)
def endcap():
 box(0,0,1.04,.29,.26,2.08,0);rack(0,1.02)
 box(0,-.14,.20,.29,.042,.28,3);box(0,-.14,1.90,.29,.042,.19,1)
def grate():
 for x in (-.79,.79):box(x,0,.069,.08,1.40,.13,2)
 for y in (-.66,.66):box(0,y,.069,1.58,.08,.13,2)
 for k in range(18):box(0,-.618+k*.0725,.082,1.53,.022,.091,1,.002)
 for x in (-.42,0,.42):box(x,0,.041,.03,1.27,.09,2)
def corner():
 wall(1.32); primary=list(parts)
 wall(1.32)
 for o in parts[len(primary):]:
  x,y,z=o.location; o.location=(.66+y,.66+x,z); o.rotation_euler.rotate_axis('Z',math.pi/2)
models=[('TD01_Wall',wall),('TD02_WallCorner',corner),('TD03_WallEnd',endcap),('TD04_DoorFrame',frame),
 ('TD05_LowBaffle',cover),('TD06_HighBaffle',lambda:cover(True)),('TD07_Rail',rail),('TD08_RailJunction',lambda:rail(True)),
 ('TD09_Deck',slab),('TD10_Grille',grate),('TD11_CableStraight',cable),('TD12_CableElbow',lambda:cable(False)),
 ('TD13_Pendant',lambda:lamp(True)),('TD14_Sconce',lambda:lamp(False)),('TD15_SignFrame',sign),('TD16_ProtectedEnclosure',cage)]
report={}
for idx,(name,model) in enumerate(models):
 parts.clear(); model()
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); o=bpy.context.object
 scene.cursor.location=(0,0,0); bpy.ops.object.origin_set(type='ORIGIN_CURSOR',center='MEDIAN'); o.name=name
 uv=o.data.uv_layers.active or o.data.uv_layers.new()
 for face in o.data.polygons:
  axis=max(range(3),key=lambda j:abs(face.normal[j])); use=[i for i in range(3) if i!=axis]
  for li in face.loop_indices:
   v=o.data.vertices[o.data.loops[li].vertex_index].co; uv.data[li].uv=(v[use[0]]*.86,v[use[1]]*.86)
 f=O/(name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_space_transform=True,bake_space_transform=True,bake_anim=False,path_mode='STRIP')
 own=uuid.uuid5(uuid.NAMESPACE_URL,'projectzero/modular/'+name).hex
 rows=''
 for i,m in enumerate(mats):
  if m.name in o.data.materials:
   rows+='  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+m.name+'\n    second: {fileID: 2100000, guid: '+guid(files[i])+', type: 2}\n'
 meta=re.sub(r'^guid: \w+','guid: '+own,template.read_text(),count=1,flags=re.M)
 meta=re.sub(r'(  externalObjects:\n).*?(  materials:\n)',lambda v:v[1]+rows+v[2],meta,count=1,flags=re.S)
 Path(str(f)+'.meta').write_text(meta,encoding='utf-8')
 o.data.calc_loop_triangles(); report[name]={'triangles':len(o.data.loop_triangles),'sizeXYZ_m':[round(x,3) for x in o.dimensions],'export_bytes':f.stat().st_size}
 o.location=(idx%4*3.2,idx//4*3,0)
bpy.data.libraries.write(str(S/'TowerModularKit.blend'),{scene},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
(S/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
bpy.context.window.scene=prior
print(json.dumps(report))
