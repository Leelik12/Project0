"""Original F61 corporate / night-shift kit. Units: m; visitor faces +Y (front -Y)."""
def build(M):
 from math import sin,cos,pi
 def feet(a,positions,r=.056,h=.055):
  for x,y in positions:a.turn(x,y,0,[(0,r*.76),(.007,r),(h*.77,r),(h,r*.78)],'Rubber',18)
 def pillar(a,x,y,h):
  a.rr(x,y,h/2,.095,.15,h,.022,'Anodised');a.face(x,y-.078,h/2,.018,h-.09,.009,.006,'Champagne')
 def cup(a,x,y,z,r=.047):
  a.turn(x,y,z,[(0,r*.70),(.006,r*.83),(.097,r),(.101,r*1.04),(.106,r*1.03),(.108,r*.88)],'Ivory',28)
  a.turn(x,y,z+.107,[(0,r*.88),(.0009,r*.86)],'Walnut',28)
  a.tube([(x+r*.82,y,z+.079),(x+r*1.46,y,z+.08),(x+r*1.56,y,z+.063),(x+r*1.50,y,z+.037),(x+r*.80,y,z+.029)],.006,'Ivory',8)
 def latch(a,x,y,z):
  a.face(x,y,z,.095,.14,.012,.030,'Rubber');a.face(x,y-.013,z,.068,.107,.020,.023,'Anodised')
  a.tube([(x-.020,y-.024,z-.027),(x-.020,y-.053,z-.027),(x+.018,y-.053,z+.026),(x+.018,y-.021,z+.026)],.007,'Champagne',10)
 def reader(a,x,y,z,t=1):
  a.face(x,y,z,.28*t,.40*t,.07*t,.047*t,'Anodised');a.face(x,y-.041*t,z+.04*t,.236*t,.235*t,.017*t,.026*t,'Glass')
  a.label(x-.093*t,y-.051*t,z+.09*t,'F61',.044*t,'Aqua')
  for i,w in enumerate([.17,.102,.136]):a.face(x-.085*t+w*t/2,y-.052*t,z+.048*t-i*.022*t,w*t,.005*t,.001*t,.0004*t,'Aqua')
  for s in (-1,1):a.face(x+s*.073*t,y-.041*t,z-.121*t,.054*t,.029*t,.011*t,.007*t,'Ivory' if s==-1 else 'Amber')
 def shelfbox(a,x,y,z,w=.31,h=.22,mi='Ivory'):
  a.rr(x,y,z+h/2,w,.29,h,.038,mi);a.rr(x,y,z+h+.005,w+.012,.301,.025,.040,'Charcoal')
  a.face(x,y-.149,z+h*.63,w*.72,.047,.006,.007,'Felt');a.label(x-w*.27,y-.153,z+h*.63-.012,'ARC / 21',.022)
 def basin(a,x,y,z):
  # topological inset oval bowl, concentric lip, sunken interior with strainer
  a.turn(x,y,z,[(0,.152),(.006,.158),(.011,.154),(.012,.139),(.004,.132),(-.035,.112),(-.073,.055),(-.077,.018)],'Steel',40)
  a.turn(x,y,z-.076,[(0,.022),(.002,.021)],'Charcoal',22)
 a=M('HF01_FacadeBay')
 for x in (-1.20,0,1.20):pillar(a,x,.05,2.95)
 for z in (.12,.44,2.65,2.87):a.face(0,.05,z,2.47,.112,.14,.012,'Anodised')
 a.rr(0,-.015,.412,2.46,.262,.064,.03,'Champagne')
 for x in (-.60,.60):
  a.face(x,.02,.25,1.085,.25,.058,.022,'Jade');a.frame(x,.001,1.57,1.115,2.065,.033,.014,'Rubber',.003)
  for d in (-.46,.46):a.screw(x+d,-.015,.254,.014)
 a.label(-1.06,-.011,.238,'NORTH  /  SKY GALLERY',.029)
 a=M('HF02_CornerReturn')
 for x,y in [(-.68,0),(.68,0),(.68,.84)]:pillar(a,x,y,2.92)
 for z in (.14,.45,2.76):
  a.face(0,0,z,1.44,.115,.15,.016,'Anodised');a.rr(.68,.435,z,.15,.80,.115,.022,'Anodised')
 a.rr(0,-.038,.44,1.44,.23,.074,.022,'Walnut');a.rr(.65,.44,.44,.20,.82,.074,.02,'Walnut')
 for z in (.25,2.63):a.rr(.676,.018,z,.195,.205,.135,.034,'Champagne')
 a.tube([(.61,-.12,.54),(.61,-.12,2.47),(.61,-.10,2.53),(.66,-.05,2.57),(.72,.02,2.57),(.75,.11,2.57),(.75,.63,2.57)],.014,'Amber')
 a=M('HF03_AhuFanCoil')
 feet(a,[(-.53,-.19),(.53,-.19),(-.53,.19),(.53,.19)],h=.09)
 a.rr(0,0,.49,1.38,.55,.81,.079,'Jade');a.face(0,-.277,.52,1.32,.72,.035,.063,'Ivory')
 for x in (-.35,.35):
  a.turn(x,-.297,.56,[(0,.272),(.015,.275),(.022,.262),(.024,.244)],'Charcoal',48,True)
  a.turn(x,-.324,.56,[(0,.064),(.019,.083),(.034,.079),(.050,.054)],'Anodised',32,True)
  for k in range(7):
   th=2*pi*k/7;vs=[(x+r*cos(th+aa),-.329,.56+r*sin(th+aa)) for r,aa in [( .067,0),(.22,.19),(.238,.53),(.19,.62),(.093,.31)]]
   a.add(vs,[tuple(range(5))],'Steel')
  for rr in (.114,.157,.202,.247):
   a.tube([(x+rr*cos(2*pi*j/42),-.36,.56+rr*sin(2*pi*j/42)) for j in range(42)],.0037,'Anodised',6,True)
  for k in (0,1,2):th=k*pi/3;a.band((x-.245*cos(th),-.367,.56-.245*sin(th)),(x+.245*cos(th),-.367,.56+.245*sin(th)),.0052,'Steel',8)
 a.label(-.596,-.300,.19,'LOOP 4 / AIR RETURN',.026);latch(a,.608,-.303,.195)
 a=M('HF04_AdmissionDesk')
 feet(a,[(x,y) for x in (-.88,.88) for y in (-.28,.28)])
 a.rr(0,0,.10,2.31,.84,.12,.19,'Anodised');a.rr(0,.035,.53,2.20,.74,.80,.18,'Walnut')
 a.rr(-.23,-.10,.979,1.95,.80,.092,.17,'Ivory');a.rr(.87,.014,1.04,.55,.76,.19,.15,'Jade')
 a.face(-.21,-.343,.63,1.61,.39,.027,.063,'Anodised');a.face(-.21,-.362,.635,1.53,.315,.012,.048,'Jade')
 a.label(-.86,-.370,.611,'CIVIC  RECEPTION',.073,'Ink');a.label(-.84,-.370,.552,'FACILITIES  /  NORTH BLOCK',.024,'Ink')
 for i in range(13):a.face(.69+.025*i,-.338,.50,.009,.655,.014,.003,'Champagne')
 a.rr(-.59,.08,1.047,.30,.23,.046,.039,'Steel');a.band((-.59,.11,1.05),(-.59,.10,1.182),.032,'Anodised')
 a.face(-.59,.10,1.31,.55,.265,.045,.029,'Charcoal');a.face(-.59,.072,1.31,.506,.227,.008,.016,'Glass');a.label(-.80,.066,1.32,'ADMIT / 04',.034,'Aqua')
 a.rr(.22,-.13,1.043,.18,.19,.036,.035,'Anodised');a.turn(.22,-.13,1.061,[(0,.057),(.012,.051),(.026,.034)],'Champagne');cup(a,.04,.16,1.025)
 a=M('HF05_ConferenceSpine')
 for x in (-.96,.96):
  a.rr(x,0,.055,.54,1.03,.095,.17,'Anodised');a.rr(x,0,.386,.338,.71,.65,.153,'Charcoal');a.rr(x,0,.725,.50,.82,.055,.13,'Champagne')
 a.rr(0,0,.774,3.54,1.37,.11,.41,'Walnut');a.rr(0,0,.833,3.47,1.30,.025,.37,'Anodised')
 # inset padded blotters, highlighted routing seam, meeting terminal and cable spines
 for x in (-.94,.96):
  for side in (-1,1):a.rr(x,side*.405,.85,.77,.34,.013,.047,'Felt')
 a.rr(0,0,.854,.35,1.09,.025,.086,'Champagne')
 a.rr(0,0,.882,.26,.45,.055,.055,'Charcoal')
 for i in range(7):a.rr(0,-.13+.042*i,.913,.15,.013,.008,.005,'Rubber')
 a.band((.035,.07,.907),(.035,.07,1.03),.023,'Steel');a.face(.035,.07,1.123,.365,.202,.032,.024,'Anodised')
 a.face(.035,.050,1.123,.334,.169,.010,.014,'Glass');a.label(-.102,.044,1.127,'LINK / 61',.030,'Aqua');cup(a,-1.34,.16,.847)
 a=M('HF06_HushBooth')
 a.rr(0,0,.082,1.34,1.16,.164,.147,'Charcoal');a.rr(0,0,.17,1.23,1.05,.048,.105,'Felt')
 for x in (-.596,.596):
  a.rr(x,.008,1.24,.098,1.03,2.16,.035,'Jade')
  a.rr(x*.951,.016,1.28,.025,.87,1.63,.011,'Felt')
 a.face(0,.526,1.26,1.19,2.14,.095,.086,'Charcoal')
 for i in range(11):a.face(-.50+.1*i,.464,1.31,.079,1.77,.061,.031,'Felt')
 a.rr(0,0,2.371,1.35,1.16,.18,.143,'Jade');a.rr(0,.057,2.275,.95,.56,.035,.074,'Ivory')
 a.rr(0,.03,2.251,.78,.045,.017,.017,'Amber')
 a.frame(0,-.518,1.266,1.245,2.21,.083,.061,'Champagne')
 a.face(-.45,-.549,1.25,.126,.52,.034,.052,'Anodised');reader(a,-.45,-.572,1.28,.67)
 a.face(0,-.566,2.363,.915,.113,.016,.026,'Charcoal');a.label(-.412,-.576,2.337,'HUSH  /  PRIVATE LINE',.045,'Ink')
 a.rr(0,.21,.705,.805,.48,.126,.095,'Linen');a.rr(0,.372,.433,.70,.23,.48,.072,'Anodised')
 a.rr(0,.355,1.13,.91,.257,.063,.071,'Walnut')
 a=M('HF07_AcousticDivider')
 for x in (-.74,.74):
  a.rr(x,0,.039,.30,.53,.076,.073,'Anodised');a.rr(x,0,.91,.062,.10,1.75,.015,'Champagne')
 a.face(0,0,1.06,1.43,1.37,.092,.068,'Charcoal')
 for i in range(10):a.face(-.635+.141*i,-.060,1.07,.113,1.28,.066,.049,'Felt')
 for x in (-.51,.51):a.face(x,-.104,1.067,.014,1.08,.007,.004,'Champagne')
 a.label(-.65,-.060,.326,'ZONE  /  QUIET',.023)
 a=M('HF08_RecordsShelf')
 for x in (-.62,.62):
  for y in (-.236,.236):a.rr(x,y,1.0,.046,.049,1.99,.008,'Anodised')
 for z in (.089,.522,.943,1.373,1.819):
  a.rr(0,0,z,1.32,.53,.057,.036,'Steel');a.face(0,-.266,z,1.27,.048,.013,.015,'Jade')
 for row,z in enumerate([.12,.552,.974,1.405]):
  for i in range(3 if row!=2 else 2):
   shelfbox(a,-.40+.40*i,.012+(i%2)*.037,z,.32 if i!=1 else .27,.215+((row+i)%3)*.035,'Ivory' if (row+i)%4!=1 else 'Oxide')
 a.face(.48,-.259,1.96,.29,.12,.025,.016,'Jade');a.label(.358,-.273,1.945,'ARCHIVE',.034)
 a=M('HF09_SleeperCapsule')
 for x in (-.91,.91):
  for y in (-.34,.34):a.rr(x,y,.082,.17,.19,.164,.042,'Rubber')
 a.rr(0,0,.29,2.28,1.09,.33,.173,'Jade');a.face(0,.46,.88,2.12,.98,.12,.13,'Charcoal')
 for x in (-1.02,1.02):
  a.rr(x,0,.84,.14,.99,1.13,.066,'Jade');a.rr(x,0,1.404,.174,1.03,.092,.051,'Champagne')
 a.rr(0,.012,1.433,2.27,1.095,.145,.17,'Jade');a.face(0,-.534,1.412,1.96,.06,.021,.015,'Anodised')
 a.rr(0,.013,.507,1.96,.885,.158,.17,'Linen')
 for x in (.46,.56,.66,.76):a.rr(x,-.013,.607,.109,.80,.084,.05,'Felt')
 a.rr(-.64,.077,.643,.45,.60,.154,.193,'Ivory')
 a.face(-.48,.382,.958,.81,.47,.035,.069,'Walnut');a.rr(-.53,.32,1.30,.55,.044,.018,.009,'Amber')
 a.face(-.23,-.552,.265,1.05,.18,.03,.046,'Charcoal');a.label(-.66,-.569,.262,'SHIFT / 3B',.053)
 latch(a,.54,-.543,.267);a.turn(.79,-.528,.27,[(0,.042),(.009,.043),(.016,.03)],'Anodised',22,True)
 a=M('HF10_ShiftGalley')
 feet(a,[(x,y) for x in (-.70,.70) for y in (-.25,.25)])
 a.rr(0,.01,.49,1.78,.74,.88,.10,'Jade')
 for i,x in enumerate((-.54,0,.54)):
  a.face(x,-.373,.52,.505,.72,.038,.045,'Ivory' if i!=1 else 'Jade')
  a.tube([(x-.13,-.395,.768),(x-.13,-.427,.768),(x+.13,-.427,.768),(x+.13,-.395,.768)],.012,'Anodised',10)
 a.rr(0,.004,.942,1.89,.83,.07,.087,'Anodised')
 # Surface-mounted wash bowl; hand-turned double-wall basin visibly above the counter.
 a.turn(-.38,.055,.978,[(0,.134),(.07,.18),(.131,.205),(.141,.206),(.143,.19),(.115,.183),(.069,.14),(.032,.067),(.030,.022)],'Steel',40)
 a.tube([(-.38,.30,.972),(-.38,.30,1.19),(-.38,.283,1.22),(-.38,.251,1.236),(-.38,.183,1.236),(-.38,.155,1.218),(-.38,.148,1.184)],.014,'Champagne',14)
 a.face(0,.366,1.192,1.79,.477,.044,.049,'Jade');a.face(-.40,.339,1.23,.777,.265,.013,.037,'Anodised');a.label(-.704,.331,1.274,'POTABLE / 09',.038,'Ink')
 a.rr(.43,.079,.999,.62,.49,.048,.058,'Glass')
 for x,y,r in [(.33,.11,.109),(.58,.06,.085)]:
  a.tube([(x+r*cos(pi*2*i/48),y+r*sin(pi*2*i/48),1.025) for i in range(48)],.003,'Oxide',6,True)
 cup(a,.44,-.246,.978)
 a=M('HF11_ShiftLockers')
 a.rr(0,0,.086,1.22,.54,.173,.074,'Charcoal');a.rr(0,0,1.042,1.24,.56,1.79,.056,'Jade');a.rr(0,0,1.965,1.265,.58,.103,.071,'Anodised')
 for i,x in enumerate((-.394,0,.394)):
  a.face(x,-.288,1.05,.37,1.73,.037,.044,'Ivory' if i==0 else 'Jade');a.vent(x,-.313,1.62,.233,.22,6);latch(a,x+.081,-.316,1.09)
  a.face(x,-.316,1.39,.217,.063,.011,.010,'Charcoal');a.label(x-.082,-.323,1.378,'B / 0'+str(3+i),.028);a.vent(x,-.316,.53,.178,.13,4)
  for z in (.35,1.77):a.turn(x-.119,-.311,z,[(0,.014),(.006,.013)],'Steel',12,True)
 a=M('HF12_AccessPedestal')
 a.rr(0,0,.045,.50,.465,.09,.11,'Anodised');a.rr(0,.025,.58,.186,.193,1.03,.06,'Jade')
 a.rr(0,.02,1.085,.301,.264,.17,.081,'Champagne');reader(a,0,-.091,1.28,1.42)
 a.turn(0,-.071,.76,[(0,.035),(.009,.037),(.015,.028)],'Aqua',22,True)
 a.face(0,-.079,.54,.139,.223,.012,.024,'Felt');a.label(-.050,-.086,.558,'ID',.054);a.label(-.055,-.086,.48,'61-A',.024,'Ink')
 a=M('HF13_FireShutter')
 for x in (-.82,.82):
  a.rr(x,0,1.26,.14,.18,2.52,.031,'Anodised')
  a.face(x,-.1,1.35,.029,1.91,.012,.008,'Amber')
 # compact shutter in raised/open position, leaves passage and skyline open
 a.face(0,.05,2.473,1.81,.34,.33,.091,'Charcoal')
 for i in range(8):
  z=2.19+i*.064;a.face(0,-.137,z,1.49,.069,.061,.022,'Steel' if i%2 else 'Anodised')
 a.face(0,-.152,2.152,1.59,.08,.08,.028,'Carmine');a.face(0,-.163,2.553,.94,.13,.025,.028,'Jade');a.label(-.397,-.177,2.529,'FIRE / CLOSURE',.048)
 for x in (-.727,.727):
  a.turn(x,-.132,2.511,[(0,.075),(.017,.068),(.036,.04)],'Amber',22,True)
 a=M('HF14_GalleryRail')
 for x in (-.92,.92):
  a.rr(x,0,.025,.184,.174,.05,.035,'Champagne')
  for xx in (-.054,.054):
   for yy in (-.050,.050):a.turn(x+xx,yy,.05,[(0,.012),(.007,.011)],'Steel',8)
  a.band((x,0,.052),(x,.0,1.035),.031,'Anodised',18)
  a.turn(x,0,.11,[(0,.045),(.10,.043),(.134,.032)],'Champagne',24)
 for z,r,mat in [(1.055,.043,'Champagne'),(.813,.014,'Steel'),(.48,.015,'Steel'),(.197,.022,'Anodised')]:
  a.band((-1.00,0,z),(1.00,0,z),r,mat,24)
 a.face(0,.004,.653,1.57,.289,.027,.05,'Jade');a.face(.0,-.014,.653,1.49,.205,.012,.032,'Charcoal')
 a.label(-.565,-.021,.635,'NORTH / RESIDENTIAL',.060,'Ink')
