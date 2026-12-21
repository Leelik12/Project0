"""Original Foundry-77 character. Deterministic metres/+Z-front geometry and four PBR atlases.
Run from project root with Python stdlib. --obj additionally exports a DCC interchange copy into Logs/EnemyReview.
The canonical native model imports as a single mesh. Hardpoints are encoded per vertex, not separate draw calls.
"""
from pathlib import Path
import math as m, random, struct, zlib, sys, os, re, hashlib, collections
root=Path(__file__).resolve().parents[4]
out=root/'Assets/_Project/Resources/ChromeBrute'
out.mkdir(parents=True,exist_ok=True)
rng=random.Random(7784);tau=m.tau;sin=m.sin;cos=m.cos
def P(x,y,z):return (x,y,z)
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def mul(a,b):return tuple(x*b for x in a)
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):return mul(a,1/max(1e-10,m.sqrt(dot(a,a))))
def lerp(a,b,t):return add(mul(a,1-t),mul(b,t))
joints=[('Hips',(0,.99,0)),('Spine',(0,1.12,-.005)),('Chest',(0,1.34,-.012)),('Neck',(0,1.595,.004)),('Head',(0,1.665,.018))]
for side,tag in [(-1,'Left'),(1,'Right')]:
 for name,xyz in [('UpperArm',(.225,1.535,-.005)),('LowerArm',(.424,1.317,.02)),('Hand',(.525,1.086,.072)),('UpperLeg',(.112,.92,-.003)),('LowerLeg',(.133,.515,.015)),('Foot',(.144,.112,-.012))]:
  joints.append((tag+name,(side*xyz[0],xyz[1],xyz[2])))
jid={n:i for i,(n,_) in enumerate(joints)}
b=0
def joint(n):global b;b=jid[n]
V=[];UV=[];B=[];N=[];T=[];groups=0
# atlas: rubber, petrol ceramic, flaked red enamel, brushed nickel, dark chrome,
# bone zirconia, harness leather, engine brass, slit black, sodium guide, ID stencil, knit, vents, coolant fabric, frost optic, hazard.
RUB,ARM,RED,NI,CHROME,BONE,LEATH,BRASS,VOID,AMBER,MARK,KNIT,VENT,COOL,ICE,HAZ=range(16)
def vertex(v,uv,mat):
 i=len(V);V.append(v);B.append(b);N.append([0.,0.,0.])
 uv=tuple(max(0,min(1,k)) for k in uv);col=mat%4;row=mat//4;UV.append(((col+.025+.95*uv[0])/4,1-(row+.025+.95*(1-uv[1]))/4));return i
def tri(a,b,c,guide):
 n=cross(sub(V[b],V[a]),sub(V[c],V[a]))
 if dot(n,guide)<0:b,c=c,b;n=mul(n,-1)
 if dot(n,n)<1e-17:return
 T.extend((a,b,c))
 for i in [a,b,c]:
  for k in range(3):N[i][k]+=n[k]
def grid(rows,centres,mat,close=False):
 global groups;groups+=1;n=len(rows[0])-1
 ids=[[vertex(v,(i/n,j/max(1,len(rows)-1)),mat) for i,v in enumerate(r)] for j,r in enumerate(rows)]
 for j in range(len(rows)-1):
  for i in range(n):
   a,d=ids[j][i],ids[j][i+1];c,e=ids[j+1][i],ids[j+1][i+1]
   guide=sub(lerp(V[a],V[e],.5),lerp(centres[j],centres[j+1],.5))
   tri(a,d,c,guide);tri(d,e,c,guide)
 if close:
  for j in (0,-1):
   guide=sub(centres[j],centres[1 if j==0 else -2]);v=vertex(centres[j],(.5,.5),mat)
   for i in range(n):
    p=vertex(rows[j][i],(.5+.45*sin(i*tau/n),.5+.45*cos(i*tau/n)),mat)
    q=vertex(rows[j][i+1],(.5+.45*sin((i+1)*tau/n),.5+.45*cos((i+1)*tau/n)),mat)
    tri(v,p,q,guide)
 # regular seam normals should agree; don't weld trim borders
 for r in ids:
  q=add(N[r[0]],N[r[-1]]);N[r[0]]=list(q);N[r[-1]]=list(q)
def sp(x,p):return m.copysign(abs(x)**p,x)
def shell(rings,mat,n=24,p=.9,close=True):
 # ring: y, lateral radius, depth radius, forward center [,side center]
 rows=[];cs=[]
 for y,x,z,cz,*cx in rings:
  cx=cx[0] if cx else 0
  rows.append([(cx+x*sp(sin(i*tau/n),p),y,cz+z*sp(cos(i*tau/n),p)) for i in range(n+1)])
  cs.append((cx,y,cz))
 grid(rows,cs,mat,close)
def bulb(c,r,mat,n=18,lat=9,p=.88):
 x,y,z=c;rx,ry,rz=r
 shell([(y+ry*sin(t),rx*cos(t),rz*cos(t),z,x) for t in [-1.52+j*3.04/lat for j in range(lat+1)]],mat,n,p)
def tube(points,rads,mat,n=12,flat=1):
 if mat in (KNIT,RUB) and max(rads)>.06: rads=[r*.84 for r in rads]
 rows=[];old=None
 for i,v in enumerate(points):
  direction=unit(sub(points[min(i+1,len(points)-1)],points[max(i-1,0)]))
  axis=old or ((0,0,1) if abs(direction[2])<.9 else (0,1,0))
  ex=unit(sub(axis,mul(direction,dot(axis,direction))));ey=unit(cross(direction,ex));old=ex
  rows.append([add(v,add(mul(ex,rads[i]*cos(j*tau/n)*flat),mul(ey,rads[i]*sin(j*tau/n)))) for j in range(n+1)])
 grid(rows,points,mat,True)
def rod(a,b,r,mat,n=12):
 tube([a,lerp(a,b,.055),lerp(a,b,.945),b],[r*.86,r,r,r*.86],mat,n)
def hose(points,r,mat=RUB,n=10):
 pts=[]
 for i in range(len(points)-1):
  a,p,q,d=points[max(0,i-1)],points[i],points[i+1],points[min(len(points)-1,i+2)]
  for j in range(5):
   t=j/5;pts.append(tuple(.5*(2*P+(-A+Q)*t+(2*A-5*P+4*Q-D)*t*t+(-A+3*P-3*Q+D)*t**3) for A,P,Q,D in zip(a,p,q,d)))
 pts.append(points[-1]);tube(pts,[r]*len(pts),mat,n)
def panel(poly,mat,depth=.009,bevel=.004):
 # curved contour plate: explicit asymmetric front outline; stepped lip surrounds crowned face.
 if mat in (ARM,RED,NI,CHROME,BONE) and min(v[2] for v in poly)>.035: poly=[(x,y,z+.008) for x,y,z in poly]
 global groups;groups+=1;c=tuple(sum(v[i] for v in poly)/len(poly) for i in range(3))
 rows=[];n=len(poly)
 for shift,k in [(-depth,.95),(-depth*.7,1),(-bevel,1),(0,.957)]:
  pts=[(c[0]+(p[0]-c[0])*k,c[1]+(p[1]-c[1])*k,p[2]+shift) for p in poly]
  rows.append(pts+[pts[0]])
 grid(rows,[(c[0],c[1],c[2]+s) for s in (-depth,-depth*.7,-bevel,0)],mat)
 for back,j in [(True,0),(False,-1)]:
  d=rows[j];sx=max(p[0] for p in d)-min(p[0] for p in d);sy=max(p[1] for p in d)-min(p[1] for p in d)
  ci=vertex((c[0],c[1],c[2]+(-depth if back else .004)),(.5,.5),mat)
  inds=[vertex(p,(.5+(p[0]-c[0])/max(.001,sx)*.9,.5+(p[1]-c[1])/max(.001,sy)*.9),mat) for p in d]
  for i in range(n):tri(ci,inds[i],inds[i+1],(0,0,-1 if back else 1))
def stud(x,y,z,r=.008):
 rod((x,y,z-.002),(x,y,z+.0035),r,NI,10)
 rod((x,y,z+.0035),(x,y,z+.004),r*.44,VOID,6)
def flange(center,r,length,axis=(0,0,1),mat=CHROME):
 a=add(center,mul(axis,-length*.5));b=add(center,mul(axis,length*.5));rod(a,b,r,mat,24)
def eye(x,y,z,r):
 flange((x,y,z),r,.022,mat=VOID);flange((x,y,z+.013),r*.85,.010,mat=NI)
 flange((x,y,z+.021),r*.72,.012,mat=BRASS);flange((x,y,z+.028),r*.61,.009,mat=VOID)
 bulb((x,y,z+.036),(r*.52,r*.52,.012),AMBER,24,8)
# Pelvis, suit apron and tool belt. Buckles are built as frames instead of printed rectangles.
joint('Hips')
shell([(.866,.115,.082,.009),(.908,.172,.108,.002),(.968,.179,.116,-.008),(1.017,.166,.11,-.013),(1.055,.15,.1,-.005)],KNIT,36)
shell([(.969,.167,.112,-.007),(.977,.179,.121,-.007),(1.024,.173,.123,-.008),(1.031,.163,.116,-.008)],LEATH,48,.71)
panel([(-.095,1.02,.108),(.076,1.023,.113),(.098,.98,.109),(.059,.9,.13),(0,.881,.141),(-.066,.918,.126)],ARM,.014,.004)
for s in (-1,1):
 bulb((s*.139,.943,.062),(.045,.07,.044),LEATH)
 for i in range(2): rod((s*.147,.964-i*.027,.098),(s*.111,.96-i*.027,.111),.007,BRASS)
rod((-.048,1.009,.122),(.048,1.009,.122),.006,NI);rod((-.043,.984,.125),(.044,.984,.125),.005,NI)
for x in (-.045,.045):rod((x,.984,.122),(x,1.009,.122),.006,NI)
joint('Spine')
shell([(1.015,.128,.081,0),(1.065,.149,.106,-.002),(1.15,.151,.117,-.004),(1.236,.161,.121,-.003),(1.29,.19,.111,-.002)],KNIT,40)
for i in range(5):
 y=1.062+i*.036;w=.142+i*.003
 panel([(-w,y+.019,.058),(-w*.54,y+.026,.117),(0,y+.024,.137),(w*.65,y+.021,.113),(w,y+.012,.060),(w*.85,y-.004,.071),(0,y-.012,.139),(-w*.76,y-.003,.094)],ARM if i%2 else CHROME,.012)
for s in (-1,1):
 hose([(s*.11,1.04,-.04),(s*.16,1.115,-.06),(s*.172,1.185,-.067),(s*.157,1.244,-.073)],.016,LEATH)
# Torso foundation: broad ribcage tapers to abdomen, split thoracic shells sweep laterally.
joint('Chest')
shell([(1.204,.15,.091,-.008),(1.246,.188,.113,-.012),(1.32,.224,.141,-.017),(1.407,.249,.153,-.016),(1.476,.244,.139,-.016),(1.529,.219,.108,-.023),(1.566,.139,.081,-.016)],RUB,40,.82)
for s in (-1,1):
 def q(x,y,z):return(s*x,y,z)
 panel([q(.016,1.484,.141),q(.082,1.521,.129),q(.186,1.505,.1),q(.234,1.459,.056),q(.222,1.364,.086),q(.141,1.337,.131),q(.061,1.348,.159),q(.018,1.378,.169)],ARM if s==1 else RED,.017,.007)
 for i in range(3):
  y=1.231+i*.038
  panel([q(.035,y+.047,.131),q(.108,y+.058,.142),q(.21,y+.087,.074),q(.21,y+.052,.067),q(.134,y+.023,.11),q(.052,y+.007,.135)],CHROME if i%2 else ARM,.012)
 hose([q(.064,1.549,.076),q(.105,1.53,.129),q(.15,1.504,.133),q(.192,1.488,.118)],.012,LEATH)
 for x,y,z in [(.031,1.462,.151),(.188,1.474,.096),(.073,1.368,.148),(.196,1.383,.095)]:stud(*q(x,y,z))
# Left sternum climbing harness / chest sternum titanium keel.
panel([(-.035,1.481,.145),(0,1.523,.129),(.026,1.478,.15),(.021,1.345,.173),(.002,1.294,.158),(-.023,1.34,.16)],NI,.014)
for i in range(3):
 rod((-.108+i*.017,1.449,.15),(-.084+i*.017,1.481,.141),.0042,HAZ,6)
# Twin dorsal cooling stacks, fins and pressure lines (visible in profile).
for s in (-1,1):
 shell([(1.253,.043,.039,-.134,s*.104),(1.276,.065,.052,-.15,s*.104),(1.493,.071,.061,-.148,s*.104),(1.536,.043,.048,-.142,s*.104)],ARM,24,.66)
 for i in range(8):
  y=1.298+i*.026;rod((s*.057,y,-.194),(s*.147,y+.006,-.193),.0075,CHROME,8)
 hose([(s*.076,1.54,-.14),(s*.092,1.587,-.109),(s*.134,1.574,-.061),(s*.19,1.516,-.052)],.013,BRASS)
# Slender neck with cabling under collar.
joint('Neck')
shell([(1.518,.079,.065,0),(1.548,.084,.073,.004),(1.633,.072,.062,.007),(1.676,.064,.057,.007)],RUB,28)
for i in range(4):
 y=1.55+i*.025;shell([(y,.080,.067,.006),(y+.004,.084,.071,.006),(y+.011,.08,.068,.006)],CHROME,28)
# Sealed rebreather: a swept asymmetric optical bar, offset sensor turret, undercut mandible, bronze hoses.
joint('Head')
shell([(1.629,.061,.061,.028),(1.65,.083,.086,.029),(1.685,.102,.107,.019),(1.759,.12,.113,.015),(1.822,.122,.102,.006),(1.858,.099,.085,-.009),(1.875,.054,.045,-.012)],ARM,40,.82)
shell([(1.681,.098,.098,.021),(1.69,.105,.112,.016),(1.705,.113,.115,.012),(1.718,.114,.11,.015)],RUB,36)
panel([(-.107,1.781,.073),(-.09,1.807,.099),(-.025,1.819,.127),(.083,1.806,.093),(.114,1.785,.060),(.102,1.756,.079),(.047,1.75,.121),(-.044,1.751,.131),(-.095,1.755,.098)],VOID,.008)
panel([(-.113,1.809,.071),(-.081,1.838,.091),(0,1.851,.105),(.081,1.838,.086),(.116,1.811,.055),(.084,1.802,.095),(-.016,1.813,.129),(-.084,1.801,.107)],NI,.012)
eye(-.038,1.784,.125,.027);eye(.02,1.781,.127,.014);eye(.049,1.777,.117,.01)
panel([(-.041,1.744,.132),(-.012,1.772,.136),(.023,1.749,.139),(.055,1.731,.126),(.052,1.684,.119),(.019,1.654,.108),(-.029,1.658,.116),(-.057,1.682,.127),(-.062,1.717,.122)],BONE,.016)
for i in range(5):
 y=1.681+i*.01;rod((-.03,y,.137),(.028,y+.002,.136),.0029,VOID,8)
for s in (-1,1):
 flange((s*.107,1.714,.068),.035,.035,(s*.75,0,.66),CHROME)
 for i in range(3):
  hose([(s*(.064+i*.007),1.68,.112),(s*(.096+i*.006),1.653,.093),(s*(.113+i*.004),1.659,.043),(s*.113,1.698+i*.006,.006)],.0037,BRASS if i==1 else RUB,8)
 for x,y,z in [(.071,1.812,.112),(.095,1.748,.093),(.049,1.691,.132)]:stud(s*x,y,z,.0043)
for s,tag in [(-1,'Left'),(1,'Right')]:
 def q(x,y,z):return(s*x,y,z)
 def qr(a,b,r,mat,n=12):rod(q(*a),q(*b),r,mat,n)
 def qb(c,r,mat,n=22):bulb(q(*c),r,mat,n)
 shoulder=q(.225,1.535,-.005);elbow=q(.424,1.317,.02);wrist=q(.525,1.086,.072)
 joint(tag+'UpperArm')
 tube([shoulder,lerp(shoulder,elbow,.19),lerp(shoulder,elbow,.52),lerp(shoulder,elbow,.85),elbow],[.076,.105,.093,.069,.056],KNIT,24)
 # Built asymmetry: a deep two-layer riveted foundry cauldron on the left, exposed clevis on the right.
 if s==-1:
  shell([(1.418,.085,.092,-.005,s*.316),(1.428,.122,.128,-.005,s*.308),(1.455,.151,.146,-.01,s*.301),(1.505,.161,.156,-.012,s*.293),(1.56,.149,.153,-.014,s*.28),(1.604,.117,.12,-.011,s*.272),(1.63,.068,.071,-.011,s*.268)],RED,32,.74)
  shell([(1.425,.115,.118,-.005,s*.309),(1.432,.131,.135,-.005,s*.307),(1.444,.138,.141,-.007,s*.305)],NI,32,.74)
  panel([q(.207,1.544,.126),q(.296,1.567,.139),q(.387,1.545,.12),q(.404,1.498,.112),q(.334,1.471,.145),q(.244,1.479,.145)],ARM,.01)
  for i in range(3):qr((.269+i*.023,1.495,.151),(.283+i*.023,1.532,.15),.005,HAZ,6)
  for x,y,z in [(.227,1.52,.136),(.383,1.518,.126),(.262,1.482,.143)]:stud(*q(x,y,z),.006)
 else:
  qb((.257,1.514,-.008),(.111,.094,.113),CHROME)
  shell([(1.463,.065,.082,-.008,.262),(1.485,.117,.107,-.009,.261),(1.526,.12,.107,-.012,.259),(1.568,.098,.091,-.01,.248),(1.587,.061,.061,-.008,.244)],ARM,26,.76)
  for i in range(4):qr((.231+i*.02,1.52,.096),(.245+i*.02,1.55,.091),.004,BRASS,8)
 # Expose long external actuator and fabric on opposite sides.
 for z in (-.055,.052):
  a=q(.306,1.461,z);c=q(.4,1.343,z+.022);rod(a,lerp(a,c,.63),.021,CHROME);rod(lerp(a,c,.58),c,.013,NI)
 flange(q(.425,1.318,.023),.065,.104,(s,0,0),CHROME)
 flange(q(.477,1.318,.023),.042,.009,(s,0,0),BRASS)
 joint(tag+'LowerArm')
 tube([elbow,lerp(elbow,wrist,.18),lerp(elbow,wrist,.5),lerp(elbow,wrist,.85),wrist],[.062,.083,.073,.049,.043],RUB,24)
 for x,z in [(0,.063),(.038,-.036)]:
  a=q(.429+x,1.3,.019+z);c=q(.529+x*.65,1.106,.075+z)
  rod(a,lerp(a,c,.61),.025 if s==-1 else .018,ARM,16);rod(lerp(a,c,.55),c,.012,NI)
 panel([q(.412,1.291,.083),q(.459,1.313,.083),q(.507,1.244,.107),q(.528,1.164,.12),q(.504,1.132,.125),q(.468,1.155,.125)],RED if s==-1 else ARM,.013)
 for i in range(4):
  t=.67+i*.072;a=lerp(elbow,wrist,t);d=lerp(elbow,wrist,t+.035)
  rod(a,d,.049+(1-t)*.07,LEATH if i%2 else NI,16)
 joint(tag+'Hand')
 qb((.526,1.065,.078),(.053,.074,.044),LEATH)
 for i in range(4):
  x=.502+i*.015;y=1.023+abs(i-1)*.005
  qb((x,y+.025,.112),(.011,.022,.009),NI,12)
  p0=q(x,y,.084);p1=q(x+.001,y-.033+(i==3)*.008,.087);p2=q(x-.002,y-.048+(i==3)*.011,.105)
  rod(p0,p1,.0095,LEATH);rod(p1,p2,.008,ARM)
  qb((x,y-.025,.093),(.011,.011,.008),CHROME,12)
 qr((.488,1.07,.088),(.477,1.038,.106),.013,LEATH)
 # Thigh / patella / boot. Suited thigh core is covered by independently formed ceramic cuisses.
 joint(tag+'UpperLeg')
 hip=q(.112,.92,-.003);knee=q(.133,.515,.015);ankle=q(.144,.112,-.012)
 tube([hip,lerp(hip,knee,.16),lerp(hip,knee,.36),lerp(hip,knee,.67),lerp(hip,knee,.89),knee],[.087,.111,.104,.087,.07,.058],KNIT,28,1.04)
 panel([q(.065,.876,.086),q(.113,.906,.103),q(.179,.862,.095),q(.219,.787,.053),q(.201,.676,.063),q(.157,.593,.095),q(.101,.607,.104),q(.073,.706,.107)],ARM,.019,.005)
 for x,y,z in [(.093,.864,.098),(.175,.838,.101),(.125,.624,.109)]:stud(*q(x,y,z),.006)
 for i in range(3):
  y=.726-i*.028;qr((.089,y+.012,.108),(.147,y,.116),.003,CHROME,9)
 hose([q(.178,.872,-.053),q(.205,.819,-.074),q(.198,.69,-.065),q(.162,.583,-.048)],.012,LEATH)
 qb((.136,.525,.019),(.086,.076,.084),RUB)
 joint(tag+'LowerLeg')
 tube([knee,lerp(knee,ankle,.16),lerp(knee,ankle,.4),lerp(knee,ankle,.78),ankle],[.061,.078,.079,.052,.044],RUB,24)
 panel([q(.08,.526,.082),q(.106,.574,.098),q(.164,.581,.112),q(.197,.545,.077),q(.192,.489,.073),q(.157,.465,.107),q(.115,.47,.115)],RED if s==-1 else ARM,.016)
 panel([q(.111,.453,.085),q(.147,.476,.098),q(.194,.46,.057),q(.186,.326,.065),q(.162,.174,.059),q(.128,.152,.073),q(.106,.249,.09)],ARM,.014)
 for z in (-.045,.019):
  a=q(.191,.442,z);d=q(.185,.174,z-.007);rod(a,lerp(a,d,.56),.016,CHROME);rod(lerp(a,d,.51),d,.0095,NI)
 qr((.148,.429,.106),(.146,.201,.077),.004,BRASS)
 joint(tag+'Foot')
 shell([(.026,.078,.143,.061,s*.15),(.038,.088,.153,.066,s*.15),(.063,.086,.15,.062,s*.15),(.099,.08,.134,.061,s*.15),(.135,.071,.104,.027,s*.148),(.166,.061,.072,.0,s*.146)],LEATH,28,.62)
 shell([(.013,.079,.148,.064,s*.151),(.018,.087,.157,.064,s*.151),(.038,.091,.157,.064,s*.151),(.046,.089,.152,.064,s*.151)],RUB,32,.61)
 qb((.15,.079,.141),(.085,.041,.08),ARM)
 for i in range(3):
  z=.047+i*.026;y=.131-i*.013
  qr((.096,y-.007,z),(.188,y,z+.004),.005,NI,10)
 for i in range(5):qr((.076,.022,-.032+i*.04),(.229,.022,-.032+i*.04),.009,CHROME,6)
# Finish pass after the first neutral studio proof. Every intake, hose saddle and numeral has a real silhouette.
joint('Chest')
# Bolted enameled issue plate, inlaid industrial stencilled 77; width about 8cm.
def st(x,y):return(x,y,.182-.27*x)
panel([st(.053,1.475),st(.127,1.468),st(.124,1.423),st(.05,1.427)],VOID,.006,.0015)
for ox in (.063,.09):
 for a,d in [((ox,1.457),(ox+.018,1.456)),((ox+.018,1.456),(ox+.005,1.434))]:
  p=st(*a);q=st(*d);rod(add(p,(0,0,.006)),add(q,(0,0,.006)),.0027,MARK,7)
for x,y in [(.055,1.468),(.121,1.429)]:stud(*st(x,y),.0025)
for s in (-1,1):
 # Harness bridges shoulder blades to breastplate with ridged cast terminal blocks.
 p=[(s*.129,1.53,.125),(s*.154,1.548,.118),(s*.184,1.552,.09),(s*.221,1.54,.052)]
 hose(p,.011,RUB)
 for i in range(5):
  x=.135+i*.011;y=1.538+.012*sin(i*.57);z=.131-i*.008
  rod((s*x,y-.008,z),(s*(x+.006),y+.008,z-.002),.004,NI,10)
 # paired abdomen flex branches; less dark open space under either rib plate
 for i in range(3):
  hose([(s*(.094+i*.013),1.324,.135-i*.011),(s*(.133+i*.009),1.284,.111-i*.006),(s*(.14+i*.009),1.22,.087-i*.007)],.0046,BRASS if i==1 else RUB,8)
joint('Head')
# Cranial shell flanges separate top armour from featureless brow; recessed cheeks and slotted jaw filter.
for s in (-1,1):
 panel([(s*.099,1.787,.092),(s*.119,1.783,.052),(s*.124,1.745,.042),(s*.107,1.721,.08),(s*.079,1.732,.111),(s*.077,1.747,.121)],CHROME,.008)
 for i in range(3):
  a=(s*(.083+i*.008),1.744,.126-i*.006);d=(s*(.091+i*.008),1.757,.119-i*.007);rod(a,d,.0022,VOID,7)
 hose([(s*.025,1.859,.052),(s*.059,1.857,.057),(s*.098,1.835,.051),(s*.115,1.807,.035)],.004,CHROME,9)
 # Deep cheek-strut from ear axle to jaw with tension hose and swivel rivet.
 rod((s*.115,1.73,.064),(s*.066,1.664,.12),.009,NI,10)
 stud(s*.065,1.666,.126,.005)
 for i in range(4):rod((s*.038,1.679+i*.009,.143),(s*.052,1.681+i*.009,.135),.002,CHROME,7)
# Black-and-bronze intake cartridge where it visibly interrupts the face plane.
flange((.077,1.706,.124),.028,.018,(.2,0,.98),RUB)
flange((.078,1.706,.138),.023,.008,(.2,0,.98),BRASS)
for i in range(6):
 a=i*tau/6;flange((.079+.011*sin(a),1.706+.011*cos(a),.145),.0032,.005,(0,0,1),VOID)
for i in range(2):
 hose([(-.099,1.759,-.037),(-.132-i*.008,1.709,-.055),(-.119-i*.009,1.642,-.056),(-.077-i*.009,1.605,-.033)],.005,RUB if i else BRASS)
for s,tag in [(-1,'Left'),(1,'Right')]:
 def q(x,y,z):return(s*x,y,z)
 joint(tag+'UpperArm')
 if s<0:
  # Lower articulation bands: each attached below its own flange and not submerged in the red shell.
  for i in range(2):
   yy=1.416-i*.021;cx=.315+i*.011
   shell([(yy-.014,.097-i*.011,.090-i*.006,-.006,s*cx),(yy-.006,.117-i*.01,.113-i*.006,-.006,s*cx),(yy+.008,.118-i*.01,.114-i*.006,-.006,s*cx)],CHROME if i else ARM,26,.76)
  # Exposed threaded inspection port on top of the left pauldron.
  flange(q(.325,1.592,.074),.036,.022,(-.29,.8,.52),CHROME)
  flange(q(.33,1.601,.081),.027,.012,(-.29,.8,.52),BRASS)
  flange(q(.333,1.607,.084),.014,.009,(-.29,.8,.52),VOID)
 else:
  for i in range(3):hose([q(.269,1.484,.107-i*.012),q(.312,1.452,.092-i*.008),q(.338,1.423,.089-i*.009)],.005,CHROME if i!=1 else BRASS)
 for i in range(3):
  a=q(.309+i*.012,1.452-i*.006,.081-i*.005);e=q(.405+i*.008,1.351,.072-i*.003)
  hose([a,lerp(a,e,.24),q(.38+i*.011,1.397,.092-i*.004),e],.0042,BRASS if i==1 else CHROME,9)
 # hardpoint cup with actual screw sockets and nickel ring.
 flange(q(.468,1.321,.05),.046,.016,(s*.75,0,.66),NI)
 for i in range(3):
  a=i*tau/3;stud(s*(.464+.022*sin(a)),1.321+.022*cos(a),.068,.0034)
 joint(tag+'LowerArm')
 for i in range(4):
  x=.448+i*.014;y=1.267-i*.026;z=.117+i*.002
  rod(q(x,y,z),q(x+.022,y-.003,z-.006),.0028,NI,9)
 # Copper exposure as a band of routed flexible hydraulic conduits.
 for i in range(3):
  hose([q(.43+i*.012,1.293,-.048-i*.003),q(.473+i*.011,1.247,-.038),q(.5+i*.008,1.159,.006),q(.531+i*.006,1.104,.038)],.006,BRASS if i==1 else CHROME)
 joint(tag+'UpperLeg')
 # Side gait pistons and retaining cuffs; do not make a rubber trouser tube the outer contour.
 a=q(.201,.841,-.026);z=q(.21,.663,-.001)
 rod(a,lerp(a,z,.54),.017,ARM);rod(lerp(a,z,.48),z,.009,NI)
 for i in range(2):
  y=.738-i*.073
  shell([(y,.091,.092,.002,s*.124),(y+.004,.096,.096,.002,s*.124),(y+.014,.094,.095,.002,s*.124)],LEATH,26,.81)
 joint(tag+'LowerLeg')
 panel([q(.106,.55,.13),q(.147,.568,.141),q(.179,.545,.123),q(.173,.514,.122),q(.143,.491,.143),q(.111,.506,.139)],CHROME,.006,.0025)
 for x,y,z in [(.104,.54,.144),(.164,.535,.148),(.146,.504,.15)]:stud(*q(x,y,z),.004)
 for i in range(4):
  a=q(.105,.395-i*.019,.114);e=q(.126,.393-i*.019,.121);rod(a,e,.0029,VOID,8)
 joint(tag+'Foot')
 # Toe shell overlays the lace and welt, leaving a separate boot silhouette at the heel.
 for i in range(2):
  hose([q(.079,.065,.132+i*.024),q(.099,.092,.168+i*.019),q(.152,.106,.183+i*.013),q(.2,.088,.166+i*.014)],.0037,CHROME)

# File format: magic / bone metadata / indexed canonical rest vertices (m), atlas UVs, hardpoint / indices.
binfile=out/'Foundry77.brutebody'
with binfile.open('wb') as f:
 f.write(b'F77M');f.write(struct.pack('<III',len(joints),len(V),len(T)))
 for name,p in joints:
  n=name.encode('ascii');f.write(struct.pack('<B',len(n))+n+struct.pack('<3f',*p))
 for i,v in enumerate(V):
  nn=unit(N[i]);f.write(struct.pack('<8fB',*v,*nn,*UV[i],B[i]))
 f.write(struct.pack('<%dI'%len(T),*T))
# Studio art prop: original "WARD 77" shield visual. Own only the art surface; Unity's previous gameplay plate remains authoritative.
bodydata=(V,UV,B,N,T,groups)
V=[];UV=[];B=[];N=[];T=[];b=0;groups=0
def profile(x,y,k=0):return (x,y,.054-.036*(abs(x)/.3)**1.55+k)
outline=[(-.224,-.537),(-.28,-.48),(-.286,-.16),(-.297,.214),(-.274,.456),(-.201,.534),(.173,.534),(.261,.461),(.296,.268),(.288,-.278),(.246,-.485),(.178,-.537)]
panel([profile(x,y,0) for x,y in outline],RUB,.068,.011)
def skin(points,mat,z=.009,depth=.009):panel([profile(x,y,z) for x,y in points],mat,depth,.003)
skin([(-.263,.187),(-.24,.434),(-.193,.51),(.164,.51),(.234,.445),(.269,.282),(.215,.237),(.116,.252),(.064,.222),(-.116,.201),(-.144,.165)],ARM,.013,.013)
skin([(-.264,.131),(-.171,.15),(-.106,.102),(.092,.119),(.138,.167),(.262,.195),(.268,-.095),(.21,-.135),(.223,-.317),(.158,-.37),(-.075,-.345),(-.162,-.391),(-.246,-.318)],CHROME,.009,.014)
skin([(-.244,-.336),(-.162,-.407),(-.084,-.36),(.142,-.389),(.214,-.35),(.212,-.462),(.167,-.505),(-.195,-.508),(-.246,-.454)],RED,.014,.014)
# Offset "visor" in a stepped inset, with a clustered amber pilot instead of a ubiquitous glowing blue stripe.
skin([(-.234,.179),(-.166,.216),(-.114,.216),(-.077,.182),(.093,.19),(.123,.22),(.225,.227),(.224,.183),(.139,.177),(.105,.142),(-.1,.132),(-.147,.169),(-.226,.141)],VOID,.025,.012)
for i in range(10):
 x=-.09+i*.017;rod(profile(x,.163,.03),profile(x+.012,.164,.03),.0032,ICE if i<7 else COOL,8)
for i in range(4):
 x=-.201+i*.011;rod(profile(x,.387,.025),profile(x+.009,.408,.025),.0035,HAZ,7)
# Nested cast bolsters follow the silhouette rather than duplicating a rectangular plate.
for s in (-1,1):
 skin([(s*.228,.439),(s*.261,.412),(s*.282,.211),(s*.27,.114),(s*.249,.135),(s*.253,.276)],RED if s<0 else ARM,.023,.013)
 skin([(s*.242,-.12),(s*.276,-.094),(s*.268,-.346),(s*.235,-.42),(s*.219,-.401),(s*.244,-.312)],ARM,.023,.011)
 for yy in (.416,.296,-.207,-.404):
  pos=profile(s*(.213 if abs(yy)>.38 else .25),yy,.036);stud(*pos,.009)
 for j in range(4):
  x=s*(.17+j*.015);rod(profile(x,-.447,.038),profile(x+s*.014,-.425,.038),.003,HAZ,8)
# Identifier painted as raised folio on an inset, not a font floating in front of the prop.
skin([(-.207,.463),(-.159,.495),(.111,.495),(.133,.463),(.112,.364),(-.194,.36)],ARM,.020,.008)
for ox in (-.123,-.033):
 for p,d in [((ox,.45),(ox+.058,.45)),((ox+.058,.45),(ox+.014,.383))]:
  rod(profile(*p,.036),profile(*d,.036),.0053,MARK,8)
# Diagonal stacked louvres and rear grip ports make front and oblique views different.
for j in range(6):
 y=-.257+j*.038;skin([(-.058,y+.018),(.12,y+.062),(.157,y+.046),(.124,y+.031),(-.059,y-.012),(-.083,y+.001)],ARM,.022,.008)
for s in (-1,1):
 for j in range(5):
  x=s*(.15+j*.012);rod(profile(x,.018,.027),profile(x+s*.01,.055,.027),.0025,NI,6)
 # rear rim standoffs and woven lift loops
 hose([(s*.172,-.333,-.026),(s*.163,-.266,-.059),(s*.159,-.118,-.065),(s*.172,-.079,-.027)],.011,LEATH,10)
 for y in (-.407,.37):flange((s*.19,y,-.021),.021,.009,(0,0,-1),NI)
# A shallow lit alignment mark is shared left/right for correct reading in silhouette.
for y in (-.478,-.463):rod(profile(-.082,y,.031),profile(.078,y,.031),.002,CHROME,7)
with (out/'FoundryWard.brutebody').open('wb') as f:
 f.write(b'F77M');f.write(struct.pack('<III',len(joints),len(V),len(T)))
 for name,p in joints:
  n=name.encode('ascii');f.write(struct.pack('<B',len(n))+n+struct.pack('<3f',*p))
 for i,v in enumerate(V):f.write(struct.pack('<8fB',*v,*unit(N[i]),*UV[i],B[i]))
 f.write(struct.pack('<%dI'%len(T),*T))
print('Foundry ward display: %d surfaces, %d triangles.'%(groups,len(T)//3))

V,UV,B,N,T,groups=bodydata
if '--mesh-only' in sys.argv: sys.exit(0)
def png(dest,rows,w,h):
 def chunk(k,d):return struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d)&0xffffffff)
 dest.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r for r in rows),7))+chunk(b'IEND',b''))
def clamp(x):return max(0,min(255,int(x)))
# Authored 16-surface trim atlas. Grain scaled per material, exposed metal streaks and heat oxide across coatings;
# stamped ID and chevrons are geometry/contrast rather than screen-space bloom.
pal=[(42,43,48),(57,76,76),(154,68,43),(168,173,170),(85,93,97),(182,169,143),(66,48,42),(160,119,71),(15,21,24),(255,95,20),(199,189,147),(47,51,54),(37,44,47),(90,109,106),(131,223,220),(227,159,61)]
met=[14,135,88,232,226,79,9,204,62,132,90,6,163,36,178,98]
gloss=[67,124,111,197,173,154,92,158,179,210,111,58,87,111,220,124]
n=1024;k=n//4; layers=[[],[],[],[]]
for y in range(n):
 rows=[bytearray() for _ in range(4)];v=y%k
 for x in range(n):
  u=x%k;t=x//k+4*(y//k);r,g,h=pal[t]
  noise=rng.random()-.5; wave=sin(u*.034+v*.041+sin(v*.023)*2.1)*.55+sin(u*.083-v*.051)*.38
  tooth=sin(v*2.52+sin(u*.17)*.7);woven=sin(u*1.6)*sin(v*1.53+sin(u*1.6)*.8)
  scratch=max(0,(sin(u*.131+v*.029+sin(v*.063)*.32)-.991)*115)*max(0,sin(u*.049+v*.055+.7))
  mottled=sin(u*.064+sin(v*.027)*4)*sin(v*.053+sin(u*.038)*3)
  rim=min(v,k-1-v)
  chip=min(1.,max(0.,(sin(u*.081+v*.046+sin(u*.03)*2.1)*.52+sin(v*.096-u*.021)*.48-.54+(3/max(3,rim))*.4)*3.3)) if t in (1,2,5,15) else 0.
  grime=max(0.,mottled*.7+sin(v*.017+u*.021)*.32-.28)
  r,g,h=(r+(150-r)*chip,g+(146-g)*chip,h+(138-h)*chip)
  grain=wave*8+noise*10+3*mottled-grime*24
  if t in (3,4,7):grain+=tooth*5+scratch*25
  elif t in (1,2,5,10,15):grain+=scratch*27
  elif t in (0,6,11):grain+=woven*(12 if t==11 else 7)
  if t==12: grain+=-11 if (u+v//8*4)%12<5 and v%8<4 else 3
  edge=clamp(met[t]+scratch*35+noise*4+chip*55);sm=clamp(gloss[t]+noise*15+wave*13+scratch*14-grime*22+chip*33)
  rows[0].extend((clamp(r+grain),clamp(g+grain*.92),clamp(h+grain*.86),255))
  rows[1].extend((edge,edge,edge,sm))
  nx=clamp(128+noise*11+(sin(u*1.6+.7)*sin(v*1.53)*15 if t in (6,11) else wave*3))
  ny=clamp(128+noise*9+(tooth*6 if t in (3,4,7) else woven*9))
  rows[2].extend((nx,ny,255,255))
  rows[3].extend((249,75,12,255) if t==9 else ((44,175,180,255) if t==14 else (0,0,0,255)))
 for a,r in zip(layers,rows):a.append(r)
for key,rows in zip(('Albedo','MetalSmooth','Normal','Emissive'),layers):png(out/('F77_'+key+'.png'),rows,n,n)
# Stable importer settings. Reuse project's normal-map/color-space configurations; preserve GUID on subsequent runs.
templates={'Albedo':'Base','MetalSmooth':'Mask','Normal':'Normal','Emissive':'Base'}
for key,source in templates.items():
 src=root/('Assets/_Project/Art/CyberStreet/CS_SteelOcher_'+source+'.png.meta')
 path=out/('F77_'+key+'.png.meta');guid=hashlib.md5(('TechnoDeath/Foundry77/'+key).encode()).hexdigest()
 text=src.read_text(encoding='utf-8-sig')
 text=re.sub(r'^guid: [a-f0-9]+','guid: '+guid,text,flags=re.M)
 if key=='MetalSmooth':
  text=text.replace('alphaIsTransparency: 1','alphaIsTransparency: 0')
 path.write_text(text,encoding='utf-8')
if '--obj' in sys.argv:
 d=root/'Logs/EnemyReview';d.mkdir(parents=True,exist_ok=True)
 with (d/'Foundry77.obj').open('w',encoding='ascii') as f:
  f.write('o Foundry77\n')
  for v in V:f.write('v %.6f %.6f %.6f\n'%v)
  for uv in UV:f.write('vt %.5f %.5f\n'%uv)
  for j in range(0,len(T),3):f.write('f '+' '.join(str(i+1)+'/'+str(i+1) for i in T[j:j+3])+'\n')
print('Foundry77: %d crafted surfaces, %d vertices, %d triangles, %d bone groups, four 1K maps.'%(groups,len(V),len(T)//3,len(joints)))





