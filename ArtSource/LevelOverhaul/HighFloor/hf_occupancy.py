"""Tertiary lived-in detail: folded soft goods, stamped vessel, paper and cord."""
from math import sin,cos,pi,exp
def finish(A):
 a=A['HF09_SleeperCapsule']
 # Continuous rumpled bedcover with a rolled edge: fixed geometric relief survives VR close-ups.
 nx,ny=29,24;v=[];f=[];stride=ny+1
 def blanket(i,j):
  u=i/nx;t=j/ny;x=-.31+1.22*u;y=.426-.91*t
  trough=(.008*sin(6*pi*t+3*u)+.007*cos(5.3*pi*u-5*t)+.010*cos(11*pi*u+3*t)*(.3+.7*t))
  z=.610+trough+.016*sin(pi*u)*sin(pi*t)
  if t>.79:y=.426-.91*.79-.083*sin((t-.79)/.21*pi/2);z-=.131*((t-.79)/.21)**1.3
  return (x,y,z)
 for i in range(nx+1):
  for j in range(ny+1):v.append(blanket(i,j))
 for i in range(nx):
  for j in range(ny):
   q=i*stride+j;f.append((q,q+1,q+stride+1,q+stride))
 a.add(v,f,'Felt',range(len(f)))
 for i in (0,1,11,26,28,29):a.tube([blanket(i,j) for j in range(ny+1)],.0026,'Linen',5)
 a.tube([blanket(i,ny) for i in range(nx+1)],.0046,'Felt',7)
 # Tiered plastic pocket with private DIN audio handset above pillow.
 a.face(-.708,.343,.984,.187,.178,.043,.027,'Jade');a.face(-.708,.318,1.007,.113,.10,.018,.021,'Glass')
 a.face(-.708,.307,1.012,.077,.016,.005,.004,'Aqua')
 a.tube([(-.70,.30,.895),(-.68,.288,.846),(-.61,.28,.817),(-.51,.27,.823),(-.46,.27,.866)],.006,'Rubber',8)
 a=A['HF10_ShiftGalley']
 # Enamel stovetop kettle: rolled lip, pressed belly, turned spout, formed bail.
 x,y,z=.34,.115,1.030
 a.turn(x,y,z,[(0,.089),(.006,.103),(.021,.116),(.068,.130),(.111,.129),(.137,.111),(.147,.098)],'Carmine',40)
 a.turn(x,y,z+.145,[(0,.102),(.004,.105),(.011,.096),(.024,.068),(.030,.035)],'Steel',36)
 a.turn(x,y,z+.17,[(0,.018),(.009,.025),(.020,.024),(.023,.017)],'Rubber',18)
 a.tube([(x-.091,y,z+.125),(x-.115,y,z+.164),(x-.109,y,z+.223),(x-.073,y,z+.260),(x+.052,y,z+.263),(x+.102,y,z+.233),(x+.113,y,z+.161),(x+.096,y,z+.125)],.008,'Steel',10)
 a.tube([(x-.068,y,z+.26),(x-.042,y,z+.267),(x+.032,y,z+.267),(x+.063,y,z+.258)],.012,'Rubber',10)
 a.tube([(x+.098,y-.049,z+.07),(x+.144,y-.060,z+.10),(x+.167,y-.066,z+.145),(x+.182,y-.069,z+.166)],.023,'Steel',20,radii=[.030,.025,.018,.020])
 a.turn(x,y-.127,z+.084,[(0,.029),(.002,.027)],'Champagne',24,True)
 # Fused appliance plug and fabric cable; copper suspension hooks.
 a.face(.57,.33,1.27,.203,.157,.021,.020,'Ivory')
 for xx in (.519,.619):
  a.turn(xx,.316,1.27,[(0,.033),(.005,.032)],'Rubber',18,True)
 a.tube([(.612,.302,1.27),(.61,.289,1.237),(.609,.281,1.13),(.65,.26,1.078),(.73,.21,1.067)],.0065,'Rubber',8)
 a=A['HF05_ConferenceSpine']
 a.rr(-.84,-.36,.865,.32,.227,.021,.011,'Ivory');a.rr(-.84,-.36,.879,.335,.24,.009,.012,'Walnut')
 a.rr(-.948,-.36,.887,.011,.233,.005,.002,'Champagne')
 a.band((-.65,-.505,.87),(-.39,-.491,.87),.006,'Champagne',10)
 for xx in (.76,.91,1.06):a.rr(xx,.44,.861,.115,.074,.006,.013,'Ivory')
 a=A['HF04_AdmissionDesk']
 # Counter ticket dispenser and built-in low service hatch.
 a.rr(.68,.012,1.159,.251,.211,.041,.045,'Anodised');a.rr(.68,.026,1.188,.204,.166,.043,.04,'Charcoal');a.rr(.68,-.009,1.214,.139,.014,.007,.004,'Rubber')
 a.rr(.721,-.105,1.147,.151,.083,.005,.010,'Ivory')
 a.vent(-.72,-.34,.25,.376,.138,4)
 for xx in (-.90,.43):
  for zz in (.501,.766):a.screw(xx,-.371,zz,.009)
 a=A['HF06_HushBooth']
 # Isolation control and tethered receiver inside, visible in the open door.
 a.face(.226,.412,1.484,.235,.293,.051,.035,'Anodised')
 a.face(.223,.381,1.516,.176,.09,.014,.014,'Glass');a.label(.149,.373,1.508,'CHANNEL',.023,'Aqua')
 for i in range(3):
  for j in range(2):a.face(.163+i*.052,.379,1.446-j*.031,.037,.021,.012,.007,'Ivory')
 a.tube([(.44,.401,1.632),(.426,.362,1.599),(.429,.351,1.439),(.452,.364,1.409)],.020,'Charcoal',12,radii=[.034,.022,.021,.033])
 a.tube([(.449,.375,1.410),(.465,.379,1.36),(.48,.376,1.304),(.46,.371,1.269),(.41,.372,1.261),(.35,.396,1.306)],.0065,'Rubber',8)
 a=A['HF11_ShiftLockers']
 a.face(-.34,-.320,1.203,.104,.128,.004,.008,'Linen')
 a.face(-.35,-.323,1.208,.073,.06,.003,.008,'Glass')
 a.label(-.378,-.325,1.164,'DAY 3',.014)
 a=A['HF12_AccessPedestal']
 for i in range(5):a.face(-.063+i*.031,-.154,1.21,.016,.010,.003,.003,'Aqua')
