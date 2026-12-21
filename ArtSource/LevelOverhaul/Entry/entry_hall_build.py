from pathlib import Path
src=Path(r'G:\GitRepos\Project0\ArtSource\LevelOverhaul\Entry')
pipeline=(src/'entry_build.py').read_text(encoding='utf-8')
preamble,after=pipeline.split('for start in (scanner,sorter,gate,reader,turnstile,lockers,stand):start()',1)
exec(compile(preamble,str(src/'entry_build.py'),'exec'))
sc.name='EN07 Sorting Hall Review'

def booth():
 begin('EN07_InspectionBooth')
 # hollow cabin: open service entrance at the left, exposed counter and shelves on the right
 block((0,.03,.046),2.40,1.67,.091,black,.084,'Z',.013)
 block((0,.03,.092),2.27,1.55,.032,steel,.067,'Z')
 for x in (-1.085,1.085):
  block((x,.75,1.16),.14,2.18,.16,black,.025,'Y',.007)
  block((x,-.74,1.16),.14,2.18,.16,black,.025,'Y',.007)
  custom((x,0,0),[(-.715,.12),(.72,.12),(.72,2.061),(.48,2.218),(-.715,2.218)],.085,'X',paint)
  block((x,0,1.24),1.25,.04,.097,steel,.008,'X')
 block((0,.735,1.17),2.09,2.14,.11,paint,.052,'Y',.009)
 block((0,.025,2.192),2.31,1.69,.16,black,.092,'Z',.016)
 block((0,-.766,2.125),2.18,.137,.085,steel,.022)
 for x in (-.99,-.67,-.31,.05,.41,.77,.99):cap(x,-.814,2.123)
 # front enclosure right of the doorway, two side profiles, pass-through stays open
 front=[(-.65,.12),(.65,.12),(.65,1.013),(.57,1.064),(-.59,1.064),(-.65,1.015)]
 custom((.419,-.745,0),front,.109,'Y',paint)
 block((.419,-.765,1.058),1.42,.19,.09,steel,.040,'Z',.009)
 block((.415,-.749,1.985),1.42,.205,.117,paint,.028)
 tag(.42,-.811,1.987,.63,.123,1)
 for x in (-.27,.996):rod((x,-.739,1.097),(x,-.739,1.887),.039,black,16)
 tag(.421,-.807,.72,.44,.113,2);vents(.40,-.808,.411,14)
 # chair pedestal, foot ring and backrest; contained inside shell (no fake flat furniture)
 rod((.49,.18,.104),(.49,.18,.538),.035,steel,20)
 rod((.49,.18,.508),(.49,.18,.552),.178,black,22)
 block((.49,.34,.727),.302,.344,.058,black,.059,'Y',.012)
 bevelwire([(.49,.183,.326),(.64,.257,.325),(.63,.340,.527),(.53,.342,.622)],.016,steel)
 # electronics on the rear rack
 for z in (.61,1.075,1.538):
  block((.32,.53,z),1.31,.394,.033,steel,.036,'Z')
  for x in (-.23,.87):rod((x,.67,z-.17),(x,.42,z),.014,black,12)
 for x in (-.19,.18,.55):
  block((x,.62,1.650),.292,.218,.204,black,.025)
  for j in range(3):block((x-.071+j*.065,.513,1.665),.028,.018,.009,cyan if j!=2 else yellow,.006)
 screen(.48,.47,1.235,.51,.17,3);tag(-.28,.47,1.18,.257,.113,2)
 tray((.65,-.505,1.105),.46,.33,.079,och)
 for x in (.12,.29,.45):
  rod((x,-.548,1.096),(x,-.548,1.155),.020,steel,12)
 bevelwire([(-.35,.483,.144),(-.35,.48,.573),(-.35,.49,.665),(-.35,.50,1.1),(-.26,.49,1.27)],.018,rubber)
 bevelwire([(.88,.52,1.64),(.90,.52,1.94),(.78,.32,2.063),(.72,-.39,2.063)],.017,rubber)
 block((.47,-.39,2.06),.92,.133,.036,black,.025,'Z')
 block((.47,-.39,2.039),.82,.044,.011,yellow,.018,'Z')
def drive():
 begin('EN07_BeltServiceDrive')
 block((0,0,.043),.78,.44,.061,steel,.052,'Z')
 for x in (-.29,.29):
  for y in (-.14,.14):
   rod((x,y,.05),(x,y,.085),.036,black,16)
   rod((x,y,.08),(x,y,.101),.025,steel,10)
 rod((-.22,0,.275),(.252,0,.275),.162,black,26)
 for i in range(7):
  x=-.168+i*.052;rod((x,0,.275),(x+.013,0,.275),.18,steel,24)
 rod((.20,0,.275),(.405,0,.275),.087,steel,24)
 rod((.395,0,.275),(.423,0,.275),.070,black,22)
 part('BeltShroud',(0,.126,.42))
 p=[(-.324,.16),(-.324,.36),(-.28,.446),(.026,.492),(.232,.457),(.296,.377),(.296,.16),(.258,.123),(-.272,.123)]
 custom((0,-.155,0),p,.081,'Y',och)
 for z in (.198,.249,.301):
  block((-.099,-.209,z),.312,.027,.014,black,.010)
 for x in (-.278,.244):
  cap(x,-.204,.174);cap(x,-.204,.348)
 tag(.041,-.204,.381,.237,.070,2)
 part('Chassis')
 bevelwire([(-.28,.16,.29),(-.391,.195,.20),(-.431,.14,.08),(-.389,-.05,.08)],.018,rubber)
def power():
 begin('EN07_WallPowerIsolator')
 block((0,.033,.467),.706,.882,.112,black,.039,be=.009)
 block((0,-.029,.469),.678,.854,.063,steel,.04)
 block((0,-.068,.469),.651,.820,.025,black,.039)
 for x in (-.159,-.040,.080,.199):
  block((x,-.097,.403),.086,.309,.051,och,.013)
  block((x,-.131,.421),.061,.144,.025,black,.011)
  block((x,-.146,.457),.025,.046,.014,yellow,.005)
 for x,z in [(-.31,.27),(-.31,.66),(.31,.27),(.31,.66)]:cap(x,-.077,z)
 for x in (-.14,0,.13):
  bevelwire([(x,-.072,.70),(x,-.11,.634),(x+.077,-.114,.587),(x+.08,-.119,.515)],.008,rubber)
 for i in range(4):
  x=(i-1.5)*.11
  rod((x,.004,.015),(x,.004,.095),.030,steel,12)
  rod((x,.004,.001),(x,.004,.055),.016,rubber,12)
 # door authored open at about 104 degrees to expose actual breakers; hinge pivot matches left rail.
 part('ServiceDoor',(-.327,-.035,.467))
 leaf = [(-.345,-.458),(-.100,-.410),(.248,-.315),(.316,-.262),(.316,-.122),(.261,-.077),(-.345,-.022)]
 # map thickness constant X; door spans Y negative alongside housing at 103 degrees
 custom((-.363,0,0),[(a+.04,b+.56) for a,b in [(-.614,-.43),(-.621,.37),(-.524,.424),(.001,.424),(.001,-.43)]],.044,'X',paint)
 block((-.392,-.461,.54),.185,.104,.018,black,.022,'X')
 part('Chassis')
 rod((-.331,-.034,.075),(-.331,-.034,.855),.029,steel,18)
 tag(.109,-.096,.759,.42,.097,5)
def barrier():
 begin('EN07_MobileQueueBarrier')
 for x in (-.67,.67):
  block((x,0,.029),.362,.539,.054,black,.091,'Z',.008)
  block((x,0,.063),.265,.42,.034,steel,.074,'Z')
  rod((x,0,.055),(x,0,.91),.046,paint,20)
  for a,b,r,m in [(.09,.145,.081,black),(.763,.825,.054,steel),(.914,.947,.069,black),(.948,.960,.052,yellow)]:
   rod((x,0,a),(x,0,b),r,m,20)
 block((0,0,.763),1.32,.091,.032,black,.029,be=.006)
 for i in range(9):
  x=(i-4)*.123
  custom((x,-.018,.763),[(-.041,-.036),(-.015,-.036),(.037,.036),(.008,.036)],.003,'Y',och)
 block((-.629,-.086,.695),.126,.115,.076,black,.020)
 cap(-.629,-.13,.695)
def sign():
 begin('EN07_SecurityHangingSign')
 # base pivot at hanging assembly's low edge; the adjustable upper brackets park under the canopy
 block((0,0,.225),2.16,.45,.147,black,.074,be=.014)
 block((0,-.088,.225),2.08,.379,.036,paint,.053)
 tag(0,-.110,.240,1.25,.269,1)
 for x in (-.849,.849):
  block((x,-.120,.242),.051,.229,.015,cyan,.019)
  for z in (.088,.367):cap(x-.071,-.117,z);cap(x+.071,-.117,z)
  rod((x,.045,.400),(x,.061,.791),.019,steel,14)
  block((x,.064,.80),.179,.092,.032,black,.026,'Z')
  bevelwire([(x+.06,.05,.417),(x+.079,.052,.59),(x+.13,.088,.737)],.009,rubber)
for create in (booth,drive,power,barrier,sign):create()
after=after.replace("(SRC/'manifest.json')","(SRC/'hall_manifest.json')")
# Still use the shared FBX/material/GUID serialization and UV policy, but save and pose only the new model group.
exports=after.split("layout={'InspectionTunnel':",1)[0]
exec(compile(exports,str(src/'entry_build.py'),'exec'))
reviewpos={'EN07_InspectionBooth':(-.22,.47,0),'EN07_BeltServiceDrive':(1.63,-.83,0),'EN07_WallPowerIsolator':(1.57,.82,.22),'EN07_MobileQueueBarrier':(-.80,-1.31,0),'EN07_SecurityHangingSign':(-.21,.43,2.35)}
for name,obs in assets.items():
 for ob in obs: ob.location+=Vector(reviewpos[name])
stage=after[after.index('def light('):]
stage=stage.replace("(-5.8,-8.2,4.8)","(-4.65,-7.55,3.98)").replace("(.33,.10,1.02)","(.24,.0,1.12)").replace("cam.lens=48","cam.lens=50").replace("EntryWorkshop.png","EntryHallKit.png").replace("EN07_InspectionSet.blend","EN07_SortingHallKit.blend")
exec(compile(stage,str(src/'entry_build.py'),'exec'))
