"""FIN-08 workshop inspection / roof utility kit. MCP entry. Requires FIN-09 surface maps."""
import runpy,re,json,traceback
from pathlib import Path
src=Path(__file__).resolve().parent
NS=runpy.run_path(str(src/'build_finale.py'))
for k in ('bpy','Vector','P','S','O','NM','GUID','meta','Model','label','grille','gauges','facepanel','make_mat','setup_render','pi','cos','sin','A','B','C','D','E','F','G','H','I','J','K','L','M','N','Q','X'):globals()[k]=NS[k]
def boltup(a,x,y,z,r=.02):a.cyl((x,y,z),(x,y,z+.012),r,r,B,6,False)
def lockboard():
 a=Model('K04_LockoutBoard')
 a.box((0,.09,.63),(1.29,.19,1.26),N,.04);a.box((0,-.015,.64),(1.22,.065,1.19),I,.024)
 for x in (-.57,.57):
  for z in (.08,1.17):a.bolt(x,-.063,z,.024)
 a.plate(0,-.061,1.06,1.06,.22,J);label(a,'ISOLATION',-.45,-.08,1.05,.105,H);label(a,'SERVICE LOCKS',-.43,-.08,.987,.035,H)
 for j,(x,c) in enumerate(((-.35,J),(0,E),(.35,K))):
  a.box((x,-.078,.618),(.267,.069,.57),A)
  a.plate(x,-.126,.78,.228,.11,C);label(a,'0'+str([1,2,4][j]),x-.072,-.146,.754,.06)
  a.box((x,-.14,.55),(.19,.084,.147),c,.018);a.pipe([(x-.055,-.135,.616),(x-.055,-.140,.681),(x-.045,-.141,.713),(x+.045,-.141,.713),(x+.055,-.140,.681),(x+.055,-.135,.616)],.013,B)
  a.cyl((x,-.18,.56),(x,-.19,.56),.021,.021,F,16)
  a.plate(x+.035,-.169,.43,.09,.13,I);a.bolt(x+.035,-.185,.477,.008)
 a.plate(0,-.058,.214,1.02,.08,E);label(a,'CHECK BEFORE RESET',-.37,-.075,.193,.041,X)
 return a
def wash():
 a=Model('K04_EyewashBasin')
 a.box((0,0,.045),(.77,.68,.09),C,.051);a.cyl((0,.06,.09),(0,.06,.93),.076,.060,N,24)
 # Spun basin with outer hemispheric undercut and rolled rim; bowl interior is modelled, not a solid cylinder.
 n=40;rings=[]
 for r,z in [(.065,.89),(.18,.93),(.27,.991),(.345,1.074),(.36,1.113),(.358,1.127),(.339,1.128),(.322,1.091),(.255,1.019),(.148,.967),(.060,.949)]:
  rings.append([(r*cos(j*2*pi/n),r*sin(j*2*pi/n),z) for j in range(n)])
 a.rings(rings,B,True);a.cyl((0,0,.943),(0,0,.951),.046,.046,X,20)
 a.pipe([(0,.17,.19),(0,.21,.23),(0,.21,1.22),(0,.15,1.29),(0,.02,1.29)],.024,F)
 for s in (-1,1):
  a.pipe([(0,.025,1.22),(s*.145,.03,1.22),(s*.215,-.04,1.21),(s*.218,-.10,1.18)],.020,N)
  a.cyl((s*.218,-.10,1.174),(s*.208,-.11,1.220),.041,.033,K,16)
 a.plate(0,.122,.625,.245,.31,K);label(a,'EYE',-.076,.103,.656,.077);label(a,'WASH',-.085,.103,.557,.068)
 a.pipe([(.19,.08,.10),(.19,.06,.21),(.13,-.11,.16),(.11,-.16,.11)],.014,N)
 a.box((.10,-.185,.104),(.18,.135,.034),E,.013)
 for x in (-.29,.29):
  for y in (-.24,.24):boltup(a,x,y,.089)
 return a
def chart():
 a=Model('K04_StripChartRecorder')
 for x in (-.31,.31):
  a.box((x,0,.05),(.17,.53,.10),D);a.profile([(x-.063,.10),(x+.063,.10),(x+.06,.74),(x-.12,.78)],.055,.23,N)
 a.profile([(-.54,.70),(.54,.70),(.59,.87),(.56,1.36),(.44,1.49),(-.49,1.49),(-.57,1.35)],.1,.48,A)
 a.plate(-.10,-.159,1.14,.72,.47,C);a.plate(-.10,-.184,1.12,.62,.34,I)
 for j in range(13):a.plate(-.397+j*.05,-.2,1.12,.002,.318,N)
 for j in range(7):a.plate(-.10,-.2,.973+j*.048,.61,.002,N)
 pts=[]
 for j in range(49):
  x=-.397+j*.0124;v=sin(j*.51)*.014+sin(j*1.41)*.011
  if 9<=j<=15:v+=[-.01,.025,.089,-.026,-.074,.039,.026][j-9]
  if 31<=j<=35:v+=[.035,.089,-.08,.030,-.014][j-31]
  pts.append((x,-.209,1.12+v))
 a.pipe(pts,.0045,J,5)
 for x in (-.429,.228):
  a.rod((x,-.191,.936),(x,-.191,1.315),.021,N,12)
 a.rod((.28,-.228,1.26),(-.097,-.228,1.14),.010,B,8);a.cyl((.28,-.20,1.26),(.28,-.235,1.26),.035,.032,F,12)
 for z in (1.0,1.15,1.30):a.cyl((.407,-.17,z),(.407,-.209,z),.045,.039,C if z<1.3 else J,14)
 a.plate(0,-.15,.838,.79,.089,E);label(a,'VIBROGRAPH',-.30,-.168,.819,.047,X)
 return a
def window():
 a=Model('K04_ObservationPort')
 # Open inspection aperture, slanted slats cast actual gaps rather than a texture.
 for x in (-.79,.79):a.box((x,0,.57),(.14,.28,1.14),A,.035)
 for z in (.075,1.065):a.box((0,0,z),(1.48,.28,.15),A,.035)
 for x in (-.684,.684):a.box((x,-.045,.58),(.058,.136,.86),N,.008)
 for j in range(6):
  z=.226+j*.138
  vs=[(-.667,-.095,z),(.667,-.095,z),(.667,.052,z+.061),(-.667,.052,z+.061),(-.667,-.095,z+.012),(.667,-.095,z+.012),(.667,.052,z+.073),(-.667,.052,z+.073)]
  a.shape(vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],B)
  a.cyl((.679,-.014,z+.036),(.73,-.014,z+.036),.023,.024,F,12)
 a.rod((.718,-.053,.21),(.718,-.053,.945),.012,C)
 for x in (-.79,.79):
  for z in (.082,.56,1.05):a.bolt(x,-.146,z,.019)
 a.plate(0,-.156,1.063,.84,.09,C);label(a,'OBSERVATION',-.311,-.174,1.044,.049,H)
 a.box((-.79,-.172,.38),(.142,.088,.27),C,.022)
 a.pipe([(-.80,-.225,.285),(-.81,-.254,.306),(-.81,-.264,.43),(-.79,-.25,.466)],.020,D)
 return a
def scupper():
 a=Model('Roof_DownpourScupper')
 # Removable grate spans a hollow catch box; its opening stays hollow down to the sediment trap.
 a.box((0,0,.041),(.93,.73,.082),C)
 for x in (-.44,.44):a.box((x,0,.25),(.064,.68,.41),A)
 for y in (-.32,.32):a.box((0,y,.25),(.84,.056,.41),N)
 a.box((0,0,.115),(.77,.55,.084),X)
 for x in (-.37,.37):a.box((x,0,.475),(.072,.73,.055),B)
 for y in (-.322,.322):a.box((0,y,.475),(.69,.071,.055),B)
 for j in range(11):
  x=-.32+j*.065;a.box((x,0,.464),(.024,.555,.050),N,.007)
 for y in (-.19,0,.19):a.box((0,y,.437),(.72,.023,.027),N,.006)
 for x in (-.367,.367):
  for y in (-.30,.30):boltup(a,x,y,.50,.017)
 a.pipe([(.44,.03,.20),(.54,.03,.20),(.59,.03,.16),(.60,.03,.122),(.64,.03,.106),(.77,.03,.106)],.065,N,16)
 for x in (.48,.73):a.cyl((x,.03,.20 if x<.5 else .106),(x+.04,.03,.20 if x<.5 else .106),.080,.080,C,12)
 a.plate(0,-.354,.28,.53,.147,E);label(a,'OUTFALL',-.198,-.374,.248,.069,X)
 return a
def weather():
 a=Model('Roof_WeatherArray');a.box((0,0,.045),(.68,.57,.09),A)
 for x in (-.25,.25):
  for y in (-.20,.20):boltup(a,x,y,.091,.032);a.rod((x,y,.11),(0,0,.78),.018,N,9)
 a.cyl((0,0,.09),(0,0,1.95),.055,.035,B,20);a.cyl((0,0,1.87),(0,0,2.036),.090,.061,C,18)
 # Wind cups are individual hollow shells open tangentially to the rotation axis.
 for j in range(3):
  t=j*2*pi/3;u=Vector((cos(t),sin(t),0));v=Vector((-sin(t),cos(t),0));p=Vector((0,0,1.986))+u*.31
  a.rod((0,0,1.983),p,.015,N,10);rings=[]
  for d,r in [(-.069,.018),(-.061,.049),(-.035,.079),(0,.091),(.016,.09),(.016,.081),(-.025,.074),(-.049,.043),(-.059,.014)]:
   rings.append([p+v*d+u*(r*cos(k*2*pi/20))+Vector((0,0,r*sin(k*2*pi/20))) for k in range(20)])
  a.rings(rings,I,True)
 a.rod((-.37,0,1.55),(.44,0,1.55),.016,N)
 a.profile([(-.43,1.54),(-.21,1.57),(-.33,1.70),(-.47,1.78)],0,.02,E)
 a.profile([(.47,1.55),(.34,1.49),(.35,1.60)],0,.02,C)
 a.box((-.02,.11,.82),(.245,.16,.34),A);grille(a,-.02,.018,.83,.15,.13,4)
 a.pipe([(.09,.15,.70),(.13,.15,.62),(.13,.11,.42),(.05,.06,.30)],.012,D)
 return a
def hatch():
 a=Model('Roof_AccessHatch')
 for x in (-.56,.56):a.box((x,0,.12),(.12,1.41,.24),N,.024)
 for y in (-.645,.645):a.box((0,y,.12),(1.03,.12,.24),N,.024)
 a.box((0,.04,.055),(1,.99,.08),X)
 # Counterweighted closed inspection lid: fixed shallow cant by design, no fake traversable hole.
 for x in (-.47,.47):a.box((x,0,.268),(.05,1.17,.055),D,.008)
 a.box((0,0,.304),(1.04,1.23,.071),A,.028)
 for y in (-.41,-.14,.14,.41):a.box((0,y,.35),(.72,.046,.026),N,.007)
 for x in (-.32,.32):
  a.cyl((x-.10,.606,.34),(x+.10,.606,.34),.043,.043,N,16);a.plate(x,-.625,.24,.122,.161,E)
 a.pipe([(-.13,-.516,.337),(-.13,-.516,.393),(-.10,-.516,.415),(.10,-.516,.415),(.13,-.516,.393),(.13,-.516,.337)],.013,B)
 a.plate(0,-.712,.145,.557,.113,C);label(a,'MAINT ACCESS',-.238,-.726,.122,.046,H)
 for x in (-.561,.561):
  for y in (-.59,-.3,.3,.59):boltup(a,x,y,.244,.017)
 return a
def dish():
 a=Model('Roof_BackhaulDish')
 for x in (-.35,.35):
  a.box((x,0,.055),(.16,.76,.11),C);a.rod((x,-.27,.1),(0,.10,.9),.041,N);a.rod((x,.27,.11),(0,.10,.9),.041,N)
 a.cyl((0,.11,.14),(0,.11,1.19),.075,.075,A,20)
 a.cyl((-.15,.05,1.17),(.15,.05,1.17),.10,.10,B,16)
 nn=Vector((.12,-.79,.60)).normalized();rr=Vector((0,0,1)).cross(nn).normalized();uu=nn.cross(rr).normalized();p=Vector((0,0,1.26))
 def point(r,t,back=0):return p+(rr*cos(t)+uu*sin(t))*r+nn*(.57*r*r+back)
 n=44; rs=[.054,.115,.23,.36,.48,.56];rings=[[point(r,j*2*pi/n) for j in range(n)] for r in rs]
 # Shared rings; interior faces wound toward observer, back skin closed with rolled lip.
 vs=[x for ring in rings for x in ring]+[point(r,j*2*pi/n,-.020) for r in rs for j in range(n)];fs=[];o=len(rings)*n
 for k in range(len(rs)-1):
  for j in range(n):
   z=(j+1)%n; f=(k*n+j,(k+1)*n+j,(k+1)*n+z,k*n+z);fs.append(f);fs.append(tuple(o+x for x in reversed(f)))
 for k in (0,len(rs)-1):
  for j in range(n):
   z=(j+1)%n;f=(k*n+j,k*n+z,o+k*n+z,o+k*n+j);fs.append(f if k else f[::-1])
 a.shape(vs,fs,I,True);a.tor(p+nn*(.57*.56**2),nn,.56,.012,N,44,7)
 for t in (pi/2,pi*7/6,pi*11/6):
  a.rod(point(.49,t),p+nn*.38,.013,N,10);a.rod(point(.53,t,-.03),p-nn*.06,.018,N,10)
 a.cyl(p+nn*.35,p+nn*.46,.040,.072,E,18)
 a.pipe([(-.12,.12,.18),(-.14,.14,.46),(-.13,.14,.88),(-.11,.11,1.1),(0,.08,1.17)],.016,D)
 a.box((0,.16,.42),(.32,.23,.38),A);a.plate(0,.025,.46,.244,.12,C);label(a,'LINK',-.084,.008,.438,.05,H)
 return a

def run():
 funcs=[lockboard,wash,chart,window,scupper,weather,hatch,dish];w=bpy.context.window;old=w.scene;sc=bpy.data.scenes.new('FIN_AnnexReview');w.scene=sc;obs=[]
 try:
  # No touching existing Unity maps/material/models: read established GUID/remap and write Annex models only.
  mat=make_mat()
  template=(O/'K04_PhaseDesk.fbx.meta').read_text('utf8')
  for fn in funcs:
   g=fn();meta(g.id+'.fbx',template);obs.append(g.finish(sc,mat))
  w.view_layer.update();report=[]
  for ob in obs:
   for q in obs:q.select_set(False)
   ob.select_set(True);w.view_layer.objects.active=ob;bpy.ops.export_scene.fbx(filepath=str(O/(ob.name+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
   report.append(dict(name=ob.name,tris=len(ob.data.loop_triangles),vertices=len(ob.data.vertices),dimensions_xyz=[round(k,3) for k in ob.dimensions],fbx_bytes=(O/(ob.name+'.fbx')).stat().st_size,material=mat.name))
  (S/'FIN_08_manifest.json').write_text(json.dumps(report,indent=2));setup_render(sc,obs);sc.render.filepath=str(S/'FIN_08_review.png')
  bpy.data.libraries.write(str(S/'FIN_Annex.blend'),{sc},path_remap='RELATIVE_ALL',compress=True)
  bpy.ops.render.render(write_still=True,scene=sc.name)
  print('FIN_08_OK',len(obs),sum(q['tris'] for q in report))
 finally:
  w.scene=old
  for obj in list(sc.objects):bpy.data.objects.remove(obj,do_unlink=True)
  bpy.data.scenes.remove(sc)
if __name__=='__main__':
 try:run()
 except Exception:
  (S/'FIN_annex_error.txt').write_text(traceback.format_exc());raise

