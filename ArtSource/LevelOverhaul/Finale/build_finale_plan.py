"""Exact-model completion of approved K04 and roof manifests. Live Blender MCP entry."""
import runpy,math,json,traceback,re
from pathlib import Path
src=Path(__file__).resolve().parent
NS=runpy.run_path(str(src/'build_finale.py'))
AN=runpy.run_path(str(src/'build_finale_annex.py'))
for k in ('bpy','Vector','P','S','O','NM','GUID','meta','Model','label','grille','gauges','facepanel','make_mat','setup_render','pi','cos','sin','A','B','C','D','E','F','G','H','I','J','K','L','M','N','Q','X'):globals()[k]=NS[k]
def boltup(a,x,y,z,r=.018):
 a.cyl((x,y,z),(x,y,z+.016),r,r,B,6,False)
def elbow(a,coords,r,m=F):
 a.pipe(coords,r,m,12)
 for pt in (0,-1):
  p=Vector(coords[pt]);q=Vector(coords[1 if pt==0 else -2]);v=(p-q).normalized()
  a.cyl(p-v*.03,p+v*.035,r*1.35,r*1.35,N,18)
def plaque(a,x,y,z,w,txt,shade=E):
 a.plate(x,y,z,w,.135,shade)
 size=min(.072,w/(max(len(txt),1)*.84))
 label(a,txt,x-w*.45,y-.018,z-.028,size, X if shade in (I,E) else H)
def manipulator():
 a=Model('K04_ServiceManipulator')
 a.box((0,0,-.055),(1.72,.40,.11),N)
 for x in (-.6,.6):
  a.box((x,0,-.15),(.22,.37,.11),C);a.bolt(x,-.20,-.145,.037)
 a.cyl((-.43,0,-.17),(-.43,0,-.39),.175,.155,A,24)
 a.rod((-.43,0,-.29),(.34,0,-.62),.101,A,24)
 a.rod((-.20,-.105,-.29),(.26,-.105,-.535),.037,B,18)
 a.cyl((.34,.13,-.62),(.34,-.13,-.62),.137,.137,N,24)
 a.rod((.34,0,-.62),(.63,0,-1.03),.077,C,18)
 a.cyl((.62,0,-1.02),(.62,0,-1.16),.093,.082,N,18)
 for f in (-1,1):
  a.profile([(.62+f*.08,-1.12),(.62+f*.15,-1.24),(.62+f*.124,-1.35),(.62+f*.068,-1.37),(.62+f*.056,-1.28)],0,.064,E)
  a.cyl((.34,.13*f,-.62),(.34,.168*f,-.62),.097,.097,B,18)
 elbow(a,[(-.63,.18,-.07),(-.52,.23,-.33),(-.33,.24,-.35),(.33,.21,-.57),(.50,.15,-.76)],.026,D)
 return a
def toolbox():
 a=Model('K04_ToolRack')
 for x in (-.57,.57):
  a.box((x,0,.056),(.15,.43,.112),C);a.box((x,.07,1.04),(.09,.12,1.95),A)
 for z in (.40,.82,1.19,1.84):a.box((0,.09,z),(1.15,.42,.057),N)
 a.plate(0,.15,1.46,1.11,.60,C)
 for j in range(5):
  x=-.41+j*.19;zr=1.61-j*.044
  a.pipe([(x,.10,zr),(x,.028,zr),(x,.018,zr+.065)],.011,N,7)
  if j%2:
   a.rod((x,.064,zr),(x-.08,.063,zr-.27),.018,B,10)
   a.cyl((x,.060,zr+.037),(x,.026,zr+.037),.049,.049,B,14)
  else:
   a.rod((x,.063,zr),(x,.059,zr-.20),.014,N,8);a.cyl((x,.059,zr-.18),(x,.059,zr-.31),.033,.043,E if j==0 else J,12)
 for x in (-.36,0,.36):
  a.box((x,.04,.923),(.27,.34,.15),A,.022);a.plate(x,-.131,.939,.088,.034,E)
 plaque(a,0,-.136,1.19,.43,'TOOLS')
 return a
def cabinet():
 a=Model('K04_PowerCabinet')
 a.box((0,0,.092),(1.03,.62,.184),C);a.box((0,.04,1.01),(.95,.60,1.66),A,.05);a.box((0,.04,1.86),(1.02,.68,.09),N)
 facepanel(a,0,-.276,1.03,.81,1.53,C)
 for j in range(4):a.plate(-.29,-.298,.71+j*.27,.050,.096,E)
 grille(a,0,-.302,1.52,.65,.38,7);gauges(a,-.08,-.285,.91,.088)
 a.pipe([(.21,-.31,.80),(.21,-.361,.85),(.21,-.362,1.07),(.21,-.31,1.115)],.018,B)
 plaque(a,0,-.304,.55,.49,'MAINS')
 elbow(a,[(.29,.19,1.79),(.34,.24,1.94),(.48,.25,1.99),(.58,.24,1.99)],.044,D)
 return a
def drip():
 a=Model('K04_DripPan')
 a.box((0,0,.031),(1.22,.84,.062),N)
 for x in (-.575,.575):a.box((x,0,.085),(.069,.83,.11),A)
 for y in (-.384,.384):a.box((0,y,.086),(1.10,.068,.11),C)
 for x in (-.36,-.18,0,.18,.36):a.box((x,0,.064),(.038,.69,.031),N)
 a.box((.13,.14,.071),(.5,.31,.018),X,.067)
 a.cyl((.375,.21,.076),(.375,.21,.097),.051,.051,F,20)
 for x in (-.48,.48):
  for y in (-.32,.32):boltup(a,x,y,.071)
 plaque(a,0,-.426,.073,.40,'SUMP')
 return a
def observation():
 a=Model('K04_ObservationGlass')
 # Existing scene owns translucent laminate; this is its custom bolted protection frame, not opaque glass.
 for x in (-.90,.90):
  a.box((x,.015,1.075),(.17,.18,2.14),A)
  a.box((x*.92,-.10,1.07),(.058,.038,1.96),D)
  for z in (.12,.51,.96,1.44,1.92):a.bolt(x,-.104,z,.019)
 for z in (.081,2.061):
  a.box((0,.015,z),(1.93,.18,.161),N);a.box((0,-.092,z+(.084 if z<1 else -.083)),(1.70,.052,.044),K)
 plaque(a,-.43,-.103,2.061,.61,'LOOK IN',C)
 return a
def coolantA():
 a=Model('K04_CoolantA')
 a.box((0,.013,.48),(.82,.124,.96),A,.042);facepanel(a,0,-.063,.50,.70,.78,C)
 a.cyl((0,-.088,.57),(0,-.154,.57),.168,.168,N,24)
 a.tor((0,-.187,.57),(0,1,0),.132,.020,E,32,8)
 for k in range(4):
  t=k*pi/2
  a.rod((0,-.187,.57),(.118*cos(t),-.187,.57+.118*sin(t)),.014,B,8)
 gauges(a,.22,-.086,.81,.062)
 for j in range(3):a.plate(-.223,-.093,.774-j*.068,.065,.028,M if j==0 else A)
 plaque(a,0,-.094,.254,.53,'RETURN A',E)
 elbow(a,[(-.22,.044,.18),(-.22,.049,.10),(-.14,.051,.056),(.03,.051,.055)],.027,F)
 return a
def coolantB():
 a=Model('K04_CoolantB')
 a.profile([(-.36,.1),(.36,.1),(.38,.57),(.28,.92),(-.37,.91)],.03,.165,C)
 a.plate(-.04,-.075,.545,.56,.52,A)
 for j in range(3):
  z=.475+j*.114;a.box((-.16,-.107,z),(.14,.08,.066),L if j==1 else N)
 a.rod((.117,-.101,.43),(.216,-.191,.73),.023,B,12);a.rod((.202,-.189,.726),(.277,-.19,.726),.044,E,15)
 a.cyl((.125,-.076,.415),(.125,-.139,.415),.062,.062,F,16)
 plaque(a,0,-.094,.238,.57,'BYPASS B',E)
 a.pipe([(-.25,.04,.21),(-.26,.04,.144),(-.32,.04,.093),(-.38,.04,.082)],.031,D)
 return a
def spool():
 a=Model('K04_CoolingSpool')
 for x in (-.48,.48):a.box((x,0,.045),(.17,.53,.09),C)
 for j in range(3):
  y=-.13+j*.135;r=.085 if j<2 else .055
  elbow(a,[(-.51,y,.16),(-.33,y,.16),(-.19,y,.21),(-.12,y,.36),(.01,y,.47),(.20,y,.49),(.51,y,.49)],r,F if j==1 else D)
  for x,z in ((-.38,.161),(.33,.489)):a.cyl((x-.017,y,z),(x+.017,y,z),r*1.23,r*1.23,B,18)
  a.box((.36,y,.394),(.12,.066,.148),N)
 for x in (-.46,.46):boltup(a,x,-.16,.09)
 return a
def guard():
 a=Model('K04_RepairGuard')
 for x in (-.75,.75):
  a.box((x,0,.065),(.26,.35,.13),C);a.rod((x,0,.13),(x,0,1.135),.041,A)
 a.pipe([(-.75,0,1.05),(-.75,0,1.15),(-.68,0,1.20),(.68,0,1.20),(.75,0,1.15),(.75,0,1.05)],.045,E)
 for j in range(13):
  x=-.64+j*.106;a.rod((x,0,.22),(x+.2,0,.97),.009,N,8)
 a.box((0,0,.19),(1.51,.062,.105),C)
 plaque(a,0,-.045,.76,.59,'SERVICE CELL',C)
 return a
def gate():
 a=Model('K04_IndustrialGate')
 for x in (-.87,.87):
  a.box((x,0,1.04),(.17,.22,2.08),A);a.box((x*.91,-.071,1.02),(.046,.09,1.93),N)
  for z in (.12,.52,1.08,1.59,1.95):a.bolt(x,-.119,z,.024)
 a.box((0,0,2.06),(1.92,.28,.22),C)
 for j in range(9):a.plate(-.70+j*.175,-.149,2.06,.08,.09,E if j%2==0 else N)
 a.cyl((-.80,.08,1.93),(.8,.08,1.93),.09,.09,N,28)
 plaque(a,0,-.161,2.128,.68,'REPAIR GATE',C)
 return a

def compact():
 a=Model('Roof_CompactHVAC')
 for x in (-.48,.48):a.box((x,0,.06),(.17,.79,.12),D)
 a.box((0,0,.44),(1.19,.76,.66),N,.055)
 for k in range(7):
  x=-.47+k*.154;a.box((x,-.384,.43),(.062,.12,.43),A,.014)
 a.cyl((0,0,.75),(0,0,.81),.323,.323,C,30)
 a.tor((0,0,.822),(0,0,1),.29,.013,B,34,8)
 for k in range(9):
  t=k*2*pi/9;a.rod((.06*cos(t),.06*sin(t),.814),(.278*cos(t),.278*sin(t),.816),.014,N,7)
 a.cyl((0,0,.805),(0,0,.852),.066,.066,N,18)
 a.plate(0,-.469,.74,.66,.08,C);label(a,'COND-09',-.225,-.486,.716,.058)
 for x in (-.496,.496):
  for z in (.19,.695):a.bolt(x,-.382,z,.026)
 return a
def servicebridge():
 a=Model('Roof_ServiceBridge')
 for x in (-.47,.47):
  a.box((x,0,.058),(.13,2.52,.116),C)
  for y in (-1.10,-.31,.31,1.10):boltup(a,x,y,.113)
 for y in (-1.12,-.78,-.39,0,.39,.78,1.12):a.box((0,y,.10),(.91,.065,.067),N)
 for j in range(24):a.box((0,-1.15+j*.10,.133),(.86,.053,.048),A if j%3!=0 else B,.007)
 for y in (-1.2,1.2):
  a.box((0,y,.145),(.91,.12,.033),E)
 return a
def viewport():
 a=Model('Roof_ViewParapet')
 for x in (-1.05,1.05):
  a.box((x,0,.04),(.24,.31,.08),C)
  a.rod((x,0,.08),(x,0,1.12),.040,N)
  for y in (-.106,.106):boltup(a,x,y,.08)
 a.pipe([(-1.06,0,.94),(-1.06,0,1.11),(-1.01,0,1.17),(1.01,0,1.17),(1.06,0,1.11),(1.06,0,.94)],.039,E)
 for z in (.26,.60,.87):a.rod((-1.03,0,z),(1.03,0,z),.018,N,9)
 for x in (-.69,-.34,0,.34,.69):a.rod((x,.025,.27),(x,.025,1.118),.017,B,8)
 a.plate(0,-.043,.58,.34,.19,C);label(a,'VIEW',-.118,-.061,.554,.080)
 return a
def relayA():
 a=Model('Roof_RelayOuterA')
 # Armoured hinged petals around the existing floating emitter; leave the central optic visible.
 for j in range(3):
  t=j*2*pi/3;u=Vector((cos(t),sin(t),0));v=Vector((-sin(t),cos(t),0))
  rings=[[u*r+v*d+Vector((0,0,z)) for r,z in [(.29,-.16),(.38,-.098),(.35,.069),(.27,.183),(.229,.125),(.24,-.114)]] for d in (-.058,.058)]
  a.rings(rings,N)
  t1=u*.317+Vector((0,0,.065));t2=u*.285+Vector((0,0,.138))
  a.rod(t1,t2,.028,L,12)
  t3=u*.282+Vector((0,0,-.142));a.rod(t3,t3+v*.083,.024,F,12)
 a.tor((0,0,-.174),(0,0,1),.254,.016,E,32,8)
 a.plate(0,-.283,-.044,.138,.119,C);label(a,'A',-.025,-.30,-.084,.082,H)
 return a
def relayB():
 a=Model('Roof_RelayOuterB')
 for x in (-.22,.22):
  a.profile([(x-.04,-.21),(x+.07,-.19),(x+.07,-.04),(x+.14,.081),(x+.08,.20),(x-.069,.147),(x-.099,.017)],0,.15,A)
  a.rod((x,0,-.15),(x,0,.146),.019,N,10)
 for z,m in ((-.17,B),(.139,K)):
  for k in range(8):
   t=2*pi*k/8
   a.rod((.22*cos(t),.22*sin(t),z),(.22*cos(t+pi/4),.22*sin(t+pi/4),z),.012,m,8)
 for x in (-.21,.21):
  a.cyl((x,-.055,.10),(x,-.092,.1),.036,.033,M,14)
 a.plate(0,-.191,-.12,.15,.13,C);label(a,'B',-.025,-.205,-.149,.085,H)
 return a
def cabletray():
 a=Model('Roof_CableTray')
 pts=[(-1.20,-.08,.055),(-.21,-.08,.055),(0,-.07,.055),(.12,0,.055),(.16,.18,.055),(.16,.68,.055)]
 for i in range(-1,2):
  off=i*.071;yaw=i*.012
  p=[(x+(off if j>=4 else 0),y+(off if j<3 else off*.2),z+.04*abs(i)) for j,(x,y,z) in enumerate(pts)]
  elbow(a,p,.017,D if i else F)
 for x in (-1.08,-.80,-.52,-.25):
  a.box((x,-.08,.029),(.12,.32,.058),N);a.box((x,-.08,.126),(.054,.22,.036),C)
 for y in (.16,.35,.55):
  a.box((.16,y,.029),(.29,.11,.058),N);a.box((.16,y,.126),(.22,.052,.036),A)
 plaque(a,-.52,-.246,.065,.48,'WARD LINK')
 return a
def supplycase():
 a=Model('Roof_SupplyCase')
 a.box((0,0,.062),(.91,.55,.124),N)
 for x in (-.422,.422):a.box((x,0,.234),(.058,.54,.32),A)
 for y in (-.245,.245):a.box((0,y,.239),(.86,.066,.305),A)
 for x in (-.29,0,.29):a.box((x,0,.156),(.024,.43,.105),D)
 for x in (-.29,.29):
  a.cyl((x-.058,.239,.361),(x+.058,.239,.361),.042,.042,N,16)
 a.profile([(-.43,.384),(.43,.384),(.43,.46),(-.43,.46)],.267,.083,N)
 a.box((0,.30,.594),(.90,.093,.37),A,.023)
 for x in (-.31,0,.31):a.box((x,.352,.588),(.035,.045,.30),N)
 a.pipe([(-.18,-.279,.23),(-.18,-.341,.23),(.18,-.341,.23),(.18,-.279,.23)],.017,N)
 plaque(a,0,-.293,.344,.57,'SUPPLIES')
 return a
def shutter():
 a=Model('Roof_ServiceShutter')
 for x in (-.95,.95):
  a.box((x,0,1.055),(.19,.235,2.11),A)
  a.box((x*.92,.096,1.10),(.04,.081,1.94),N)
  for z in (.13,.56,1,1.46,1.92):a.bolt(x,-.125,z,.023)
 a.box((0,.02,2.164),(2.09,.34,.28),C)
 for j in range(8):a.plate(0,-.163,2.068+j*.028,1.83,.012,N)
 for x in (-.766,.766):a.plate(x,-.175,2.235,.117,.086,L)
 plaque(a,0,-.176,2.233,.58,'ROOF-09',C)
 return a
def selectmodels():
 return [(fn(),b) for b,funcs in [('K04',[manipulator,toolbox,cabinet,drip,observation,coolantA,coolantB,spool,guard,gate]),('ROOF',[compact,servicebridge,viewport,relayA,relayB,cabletray,supplycase,shutter])] for fn in funcs]
def preview(sc,obs,filenm):
 setup_render(sc,obs[:9]);sc.render.filepath=str(S/filenm)
 sc.cycles.samples=6;sc.render.resolution_percentage=85
 for ob in obs[9:]:ob.hide_render=True
 bpy.ops.render.render(write_still=True,scene=sc.name)
def run():
 w=bpy.context.window;old=w.scene;sc=bpy.data.scenes.new('FIN_ExactModels');w.scene=sc;obs=[]
 try:
  mat=make_mat();template=(O/'K04_PhaseDesk.fbx.meta').read_text('utf8');report=[];rows=selectmodels()
  for g,group in rows:
   meta(g.id+'.fbx',template);obs.append(g.finish(sc,mat))
  w.view_layer.update()
  for i,ob in enumerate(obs):
   for q in obs:q.select_set(False)
   ob.select_set(True);w.view_layer.objects.active=ob
   bpy.ops.export_scene.fbx(filepath=str(O/(ob.name+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
   report.append(dict(name=ob.name,tris=len(ob.data.loop_triangles),vertices=len(ob.data.vertices),dimensions_xyz=[round(k,3) for k in ob.dimensions],fbx_bytes=(O/(ob.name+'.fbx')).stat().st_size,material=mat.name,group=rows[i][1]))
  (S/'FIN_plan_manifest.json').write_text(json.dumps(report,indent=2));preview(sc,obs[:9]+obs[9:],'FIN_plan_K04_A.png')
  # Reframe the second bank in the same authored render scene; all output meshes remain editable.
  for ob in obs:ob.hide_render=True
  bank=obs[9:]
  for j,ob in enumerate(bank):
   ob.hide_render=False;ob.location=obs[j].location+Vector((0,0,.12 if ob.name=='K04_IndustrialGate' else 0))
  sc.render.filepath=str(S/'FIN_plan_Roof_B.png');bpy.ops.render.render(write_still=True,scene=sc.name)
  for ob in obs:ob.hide_render=False
  bpy.data.libraries.write(str(S/'FIN_PlanCompletion.blend'),{sc},path_remap='RELATIVE_ALL',compress=True)
  print('FIN_EXACT_OK',len(obs),sum(q['tris'] for q in report))
 finally:
  w.scene=old
  for obj in list(sc.objects):bpy.data.objects.remove(obj,do_unlink=True)
  bpy.data.scenes.remove(sc)
if __name__=='__main__':
 try:run()
 except Exception:
  (S/'FIN_exact_error.txt').write_text(traceback.format_exc());raise

