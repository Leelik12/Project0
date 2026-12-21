# Human-scale electronic service hardware. Laser-engraved knob index and
# phosphor tick marks distinguish functional controls from dummy cylinders.
def smooth_cable(pts,rad,k=5):
 pts=[Vector(p) for p in pts]; path=[]
 for i in range(len(pts)-1):
  a,b,c,d=pts[max(0,i-1)],pts[i],pts[i+1],pts[min(len(pts)-1,i+2)]
  for j in range(4):
   t=j/4;path.append(tuple(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)))
 path.append(tuple(pts[-1]));sweep(path,rad,k,8)
def dial(x,y,z,rad):
 # recessed black grip, nickel lock washer and a restrained clocked index.
 sweep([(x,y+.006,z),(x,y-.003,z),(x,y-.013,z),(x,y-.023,z)],1,0,20,[rad*1.16,rad*1.16,rad,rad*.83])
 for j in range(12):
  a=j*pi/6;bar((x+rad*.97*cos(a),y-.007,z+rad*.97*sin(a)),(x+rad*.87*cos(a),y-.021,z+rad*.87*sin(a)),.0016,5)
 bar((x+rad*.17,y-.024,z+rad*.1),(x+rad*.75,y-.024,z+rad*.38),.0019,6)
def screw(x,y,z,rad=.007):
 sweep([(x,y+.0015,z),(x,y-.002,z)],rad,3,10)
 bar((x-rad*.60,y-.0024,z-rad*.31),(x+rad*.60,y-.0024,z+rad*.31),.00065,0)
for j in range(3):dial(-.405,.044,1.20+j*.093,.027)
for x in (.018,.22):dial(x,-.47,1.09,.030)
for xx in (-1.145,-.537):
 for zz in (1.176,1.505):screw(xx,.060,zz)
# Spare circuit board beside the iron, with a notched gold edge connector,
# copper traces turning through 45 degrees; chips soldered to the PCB with actual bent leads.
bx,by,bz=-.773,-.444,1.039
slab(bx,by,bz,.321,.171,.011,1,.002)
for idx in range(12):
 x=bx-.138+idx*.024
 slab(x,by-.068,bz+.006,.009,.018,.002,7,.0004)
for j in range(4):
 x=bx-.081+j*.034
 sweep([(x,by-.05,bz+.0068),(x,by-.028,bz+.0068),(x+.018,by-.010,bz+.0068),(x+.043,by-.010,bz+.0068)],.001,7,5)
for j in range(2):
 x=bx-.073+.125*j
 slab(x,by+.016,bz+.014,.066,.042,.014,5,.002)
 for i in range(5):
  xp=x-.026+i*.013
  for s in (-1,1):
   sweep([(xp,by+.016+s*.021,bz+.013),(xp,by+.016+s*.026,bz+.013),(xp,by+.016+s*.030,bz+.008)],.0018,3,5)
for j in range(3):
 x=bx+.09+j*.022
 lat(x,by+.042,bz+.006,[(0,.009),(.022,.009),(.026,.007)],3,10)
# Dial graduations and meter-probe contact sockets.
for cy,zz,x,w in [(.071,1.20,-.405,.036),(.071,1.293,-.405,.036),(.071,1.386,-.405,.036)]:
 for j in range(7):
  a=.15*pi+j*.108*pi
  bar((x+w*cos(a),cy,zz+w*sin(a)),(x+(w+.004)*cos(a),cy,zz+(w+.004)*sin(a)),.00125,6)
for x in (-1.16,-1.10):
 sweep([(x,.063,1.12),(x,.026,1.12)],.009,3,12)
# Board connector cable exits the side of the CRT, dangles in gravity,
# and turns visibly at the edge instead of stopping in mid-air.
smooth_cable([(-1.235,.20,1.24),(-1.31,.16,1.16),(-1.31,.09,1.046),(-1.21,.04,1.036),(-1.08,-.013,1.036),(-1.03,-.078,1.038)],.006,5)
sweep([(-1.036,-.072,1.038),(-1.012,-.11,1.038)],.012,0,10)
# Bent steel brackets, fixture screws contact both surfaces; curtain fixing on outer housing.
for x in (-1.40,-1.09,-.08,.214):screw(x,-.651,2.073,.011)
for x in (-1.40,-1.09,-.08,.214):screw(x,-.651,2.325,.011)
for x in (-1.06,0,1.05):
 for dx in (-.201,.201):
  for z in (.343,.730):screw(x+dx,-.548,z,.008)
for x in (-1.46,1.46):
 for z in (1.95,2.28):screw(x,-.627,z,.009)
# A visibly sleeved harness exits the back edge and returns under the shelf.
smooth_cable([(.03,.54,1.85),(-.035,.52,1.72),(-.122,.49,1.65),(-.225,.49,1.67),(-.33,.515,1.79),(-.42,.51,1.81)],.008,2)
for j in range(5):
 x=.20+j*.21
 lat(x,.32,2.272,[(0,.020),(.019,.02),(.022,.015)],3,6)