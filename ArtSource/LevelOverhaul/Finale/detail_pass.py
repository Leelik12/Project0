"""FIN-09 detail pass: functional joints, service pictograms, condensate drains, stress plates and field repairs."""
def detail(g,a):
 A,B,C,D,E,F,G,H,I,J,K,L,M,N,Q,X=range(16)
 import math
 from math import pi,cos,sin
 label,facepanel,gauges=g['label'],g['facepanel'],g['gauges']
 box,rod,cyl,pipe,tor=a.box,a.rod,a.cyl,a.pipe,a.tor
 # front-facing fully-modelled adhesive tag: painted printed border, service number, barcode, exposed aluminium fasteners.
 def tag(x,y,z,w,txt,acc=E):
  h=w*.35; a.plate(x,y,z,w,h,I); a.plate(x-w*.384,y-.015,z,w*.2,h*.85,acc)
  for t in range(6):
   bw=w*.009*(1+(t%3));a.shape([(x-w*.23+t*w*.031,y-.031,z-h*.30),(x-w*.23+t*w*.031+bw,y-.031,z-h*.30),(x-w*.23+t*w*.031+bw,y-.031,z+h*.21),(x-w*.23+t*w*.031,y-.031,z+h*.21)],[(0,1,2,3)],X)
  label(a,txt,x+w*.018,y-.031,z-h*.18,h*.37,X)
 def hoop(z,x,y,rr,axis=(0,0,1)):tor((x,y,z),axis,rr,.006,N,24,5)
 def six(x,y,z,r,axis=(0,0,1)):
  v=g['Vector'](axis);p=g['Vector']((x,y,z));cyl(p,p+v*.013,r,r,B,6,False)
 n=a.id
 if n=='K04_DockCradle':
  facepanel(a,0,-.074,.304,.70,.216,C);label(a,'DOCK-04',-.252,-.092,.27,.090,H)
  for s in (-1,1):
   x=.9*s;v=x-s*.32
   for z in (.40,1.12):a.plate(x,-.219,z,.222,.056,B);a.bolt(x-.07,-.241,z,.016);a.bolt(x+.07,-.241,z,.016)
   for k in range(4):cyl((v-s*k*.023,-.06,2.025+k*.034),(v-s*k*.023-s*.007,-.06,2.035+k*.034),.109,.109,C,18)
   a.profile([(x-s*.26,2.19),(x-s*.46,2.18),(x-s*.44,2.23),(x-s*.25,2.27)],-.26,.05,D)
   box((x,.22,.71),(.19,.084,.30),N,.02)
   pipe([(x,.22,.49),(x+s*.2,.21,.53),(x+s*.21,.19,.94),(x+s*.22,.15,1.2),(x+s*.13,.09,1.45)],.017,F)
   for z in (.62,.99):box((x+s*.218,.18,z),(.07,.10,.045),B,.012)
  tag(.9,-.226,.46,.188,'04')
 elif n=='K04_PhaseDesk':
  a.plate(-.265,-.157,1.665,.80,.028,N)
  for x in (-.68,.125):
   for z in (1.29,1.62):a.bolt(x,-.155,z,.011)
  for j in range(10):a.plate(-.63+j*.061,-.175,1.324,.03,.004,H)
  label(a,'SYSTEMS',.191,-.147,1.375,.027,H)
  tag(-.54,-.434,1.012,.21,'K-04')
  for x in (-.55,.55):
   box((x,.25,.535),(.30,.19,.37),C);a.plate(x,-.113,.49,.13,.025,E)
   for j in range(3):a.plate(x,-.118,.57+j*.061,.076,.008,N)
   pipe([(x,.29,.88),(x,.36,.78),(x,.39,.39),(x,.36,.23),(x-.08,.31,.16)],.021,D)
  for x in (-.52,-.30,-.07,.15,.37,.59):
   a.bolt(x,-.456,.939,.01)
 elif n=='K04_CoolantCart':
  for s in (-1,1):
   x=.255*s;rod((x,0,1.175),(x,-.185,1.175),.032,F);gauges(a,x,-.18,1.174,.058)
   a.plate(x,-.209,.679,.231,.188,I if s==-1 else J);label(a,'GL' if s==-1 else 'RX',x-.065,-.227,.67,.085,C if s==-1 else H)
   for z in (.48,.85):a.plate(x,-.21,z,.080,.045,N);a.bolt(x,-.233,z,.011)
  box((0,.17,.48),(.27,.29,.34),C)
  for x in (-.375,.375):
   for z in (.18,.27):a.bolt(x,-.344,z,.015)
 elif n=='K04_HoseReel':
  # Guide rollers prevent the coupling from chafing on the rim.
  for x in (-.20,.20):
   box((x,-.295,.28),(.05,.13,.23),E,.013);a.bolt(x,-.367,.29,.02)
  rod((-.195,-.32,.30),(.195,-.32,.30),.029,B);rod((-.195,-.32,.23),(.195,-.32,.23),.029,B)
  for x in (-.42,.42):
   for y in (-.24,.24):six(x,y,.088,.025)
  a.plate(-.18,-.358,.16,.3,.11,A);label(a,'RETURN',-.284,-.377,.139,.043,H)
 elif n=='Roof_ExhaustCassette':
  for x in (-.56,.56):
   for j in range(8):
    k=j*pi/4;six(x+.48*cos(k),.48*sin(k),.936,.021)
   for z in (.235,.77):a.bolt(x,-.682,z,.018)
  for y in (-.42,.43):
   x=1.044
   box((x+.014,y,.541),(.038,.37,.40),C,.018)
   for j in range(7):box((x+.044,y,.391+j*.049),(.057,.318,.017),B,.005)
  for z in (.20,.82):a.plate(.64,-.681,z,.53,.019,B)
  tag(.61,-.702,.303,.27,'S-9')
  pipe([(-.96,.28,.22),(-1.06,.28,.18),(-1.11,.25,.13),(-1.13,.1,.074),(-1.14,.0,.057)],.026,F)
 elif n=='Roof_SpillParapet':
  for x in (-1.25,1.25):
   for xx in (-.12,.12):
    for yy in (-.18,.18):six(x+xx,yy,.106,.024)
   a.plate(x,-.193,.65,.14,.08,E);a.bolt(x,-.211,.692,.013)
  for x in (-.83,0,.83):
   for z in (.42,.703):a.bolt(x-.29,-.093,z,.018);a.bolt(x+.29,-.093,z,.018)
  tag(.84,-.095,.591,.28,'04')
 elif n=='Roof_ServiceBeacon':
  for j in range(4):
   k=pi*.25+j*pi/2;six(.205*cos(k),.205*sin(k),.085,.024)
  for j in range(5):hoop(1.605+j*.035,0,0,.129)
  for z in (.37,1.11,1.31):hoop(z,0,0,.084 if z<.5 else .072)
  a.plate(0,-.024,.667,.14,.16,C);label(a,'9',-.024,-.042,.627,.08,H)
 elif n=='Roof_CeramicFeedthrough':
  for x in (-.36,0,.36):
   for u in (-.082,.082):six(x+u,-.089,.633,.015)
  for y in (.16,.24):
   pipe([(-.45,y,.63),(-.49,y,.69),(-.49,y,.81),(-.45,y,.86),(-.37,y,.86),(-.35,y,.81)],.012,F)
  for j in range(4):
   a.plate(-.48+j*.32,-.315,.17,.060,.045,E)
 elif n=='Roof_RelayJunction':
  facepanel(a,-.035,-.308,1.18,.49,.26,A);label(a,'AUX BUS',-.235,-.325,1.147,.074,H)
  tag(-.045,-.283,.839,.25,'R2')
  for y in (-.14,.11):
   for z in (.4,.74,1.03,1.38):box((.4,y,z),(.045,.15,.016),N,.007)
  for x in (-.21,0,.21):
   for j in range(4):tor((x,0,1.64+j*.01),(0,0,1),.072,.004,F,18,4)
  for x in (-.32,.32):
   for z in (.23,1.48):a.bolt(x,-.247,z,.015)

