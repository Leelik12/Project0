from pathlib import Path
import math, json, re, uuid, bpy, bmesh, sys, os
from mathutils import Vector
from math import sin,cos,pi
P=Path(r'G:\GitRepos\Project0')
A=P/'Assets/_Project/Art'
OUT=A/'LevelOverhaul/Entry'
SRC=P/'ArtSource/LevelOverhaul/Entry'
REVIEW=SRC/'Review'
OUT.mkdir(parents=True,exist_ok=True); REVIEW.mkdir(parents=True,exist_ok=True)
steel='Q7_BrushedAlloy'; rubber='Q7_Rubber'; paint='CS_SteelPetrol'; och='CS_SteelOcher'; black='Q7_PowderCoat'; cyan='AT_Cyan'; yellow='AT_Amber'; printmat='EN07_Press'
# Only author in this collection. Never clear or write the editor's open file.
col=bpy.data.collections.new("EN07_ENTRANCE_AUTHOR"); bpy.context.scene.collection.children.link(col)
assets={}; group=''; asset=''; pivot=(0,0,0); data={}; mats={}; report={}
def begin(a): 
 global asset; asset=a; assets[a]=[]; part('Chassis')
def part(g,p=(0,0,0)):
 global group,pivot; group=g;pivot=p
 data.setdefault((asset,g),[[],[],[],[],[],p])
def geo(v,f,m,smooth=None,uv=None):
 d=data[(asset,group)]; n=len(d[0]); d[0].extend(v)
 for i,face in enumerate(f):
  d[1].append(tuple(n+j for j in face));d[2].append(m);d[3].append(bool(smooth and i in smooth)); d[4].append(uv[i] if uv else None)
def rr(w,h,r,N=3):
 r=min(r,w*.49,h*.49);pts=[]
 for cx,cy,angle in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)]:
  for i in range(N+1):
   t=math.radians(angle+90*i/N); pts.append((cx+r*cos(t),cy+r*sin(t)))
 return pts
def basis(axis,s,t,d):
 return (s,t,d) if axis=='Z' else (s,-d,t) if axis=='Y' else (d,s,t)
def prism(c,levels,axis,m):
 n=len(levels[0][1]); v=[]
 for z,pts in levels:
  for s,t in pts:
   a=basis(axis,s,t,z);v.append(tuple(c[i]+a[i] for i in range(3)))
 k=len(levels);f=[tuple(reversed(range(n))),tuple(range((k-1)*n,k*n))]
 for j in range(k-1):
  for i in range(n): f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 geo(v,f,m)
def block(c,w,h,depth,m,r=.025,axis='Y',be=.003):
 b=min(be,depth*.23,w*.15,h*.15);d=depth/2;r=max(r,.0001)
 prism(c,[(-d,rr(w-2*b,h-2*b,max(.0001,r-b))),(-d+b,rr(w,h,r)),(d-b,rr(w,h,r)),(d,rr(w-2*b,h-2*b,max(.0001,r-b)))],axis,m)
def custom(c,pts,depth,axis,m):
 prism(c,[(-depth/2,pts),(depth/2,pts)],axis,m)
def rod(a,b,r,m,n=14):
 a=Vector(a);b=Vector(b); t=(b-a).normalized();u=t.cross(Vector((1,0,0)) if abs(t.x)<.8 else Vector((0,1,0))).normalized();w=t.cross(u); v=[]
 for c in (a,b):
  v.extend([tuple(c+r*(cos(i*2*pi/n)*u+sin(i*2*pi/n)*w)) for i in range(n)])
 f=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
 geo(v,f,m,set(range(2,len(f))))
def wire(pts,r,m,n=10):
 for a,b in zip(pts,pts[1:]): rod(a,b,r,m,n)
def bevelwire(pts,r,m,n=9):
 pts=[Vector(p) for p in pts]; path=[pts[0]]
 for i in range(1,len(pts)-1):
  p=pts[i];u=pts[i-1]-p;v=pts[i+1]-p; rad=min(.08,u.length*.35,v.length*.35)
  a=p+u.normalized()*rad;b=p+v.normalized()*rad
  for s in [0,.25,.5,.75,1]: path.append((1-s)**2*a+2*s*(1-s)*p+s*s*b)
 path.append(pts[-1]); wire(path,r,m,n)
def feet(x,y):
 for X in (-x,x):
  for Y in (-y,y):
   rod((X,Y,.015),(X,Y,.058),.11,rubber,18);rod((X,Y,.05),(X,Y,.125),.042,steel,12)
def cap(x,y,z):
 rod((x,y+.0001,z),(x,y-.006,z),.012,steel,8)
 # captive slotted head
 block((x,y-.007,z),.013,.002,.0016,black,.0004,be=.0002)
def tray(c,w,h,d,m):
 # open pressed steel bin with rolled lip and tapered walls
 x,y,z=c; levels=[(0,rr(w*.88,h*.86,.055)),(.018,rr(w*.9,h*.88,.06)),(d-.014,rr(w,h,.072)),(d,rr(w,h,.073)),(d,rr(w-.022,h-.022,.061)),(.032,rr(w*.87,h*.845,.046))]
 n=len(levels[0][1]);v=[(x+X,y+Y,z+H) for H,ring in levels for X,Y in ring]; f=[tuple(reversed(range(n))),tuple(range((len(levels)-1)*n,len(levels)*n))]+[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(levels)-1) for i in range(n)]
 geo(v,f,m)
def tag(x,y,z,w,h,idx):
 # six offset-print faces on a common 2x3 sheet, Y-negative front.
 block((x,y+.001,z),w+.012,h+.010,.009,steel,.009,be=.0014)
 col=idx%2; row=idx//2
 us=[col*.5+.002,(col+1)*.5-.002];vs=[1-(row+1)/3+.0015,1-row/3-.0015]
 geo([(x-w/2,y-.004,z-h/2),(x+w/2,y-.004,z-h/2),(x+w/2,y-.004,z+h/2),(x-w/2,y-.004,z+h/2)],[(0,1,2,3)],printmat,uv=[[(us[0],vs[0]),(us[1],vs[0]),(us[1],vs[1]),(us[0],vs[1])]])
def bezel(x,y,z,w,h):
 block((x,y,z),w,h,.035,black,.018);block((x,y-.019,z),w-.022,h-.02,.008,rubber,.014)
def screen(x,y,z,w,h,i): bezel(x,y,z,w+.023,h+.024);tag(x,y-.027,z,w,h,i)
def vents(x,y,z,n):
 block((x,y,z),n*.034+.05,.19,.015,black,.013)
 for i in range(n): 
  px=x+(i-(n-1)/2)*.034; custom((px,y-.012,z),[(-.009,-.071),(.001,-.078),(.011,.072),(.001,.08)],.012,'Y',steel)
def grab(x,y,z,W):
 bevelwire([(x-W/2,y,z),(x-W/2,y-.055,z),(x+W/2,y-.055,z),(x+W/2,y,z)],.013,steel)
def roller(x,z,W,R=.043):
 rod((x,-W/2,z),(x,W/2,z),R,steel,20)
 for y in [-W/2+.065,W/2-.07]:
  rod((x,y,z),(x,y+.012,z),R+.002,rubber,18)
def rollers(start,end,z,W,steps):
 for i in range(steps): roller(start+(end-start)*i/(steps-1),z,W)
def uframe(x,depth):
 # A real open tunnel; sides and header form a single shaped lintel, no dark fake opening.
 p=[(-.70,.69),(-.70,1.63),(-.53,1.84),(.52,1.84),(.70,1.64),(.70,.69),(.46,.69),(.46,1.49),(.37,1.6),(-.37,1.6),(-.46,1.49),(-.46,.69)]
 p=p[::-1]; custom((x,0,0),p,depth,'X',paint)
def scanner():
 begin('EN07_InspectionTunnel'); feet(.82,.49)
 block((0,0,.395),2.15,1.15,.58,black,.11,'Z',.013)
 block((0,0,.135),2.01,1.03,.11,steel,.08,'Z',.01)
 block((.03,0,.695),3.08,1.24,.103,steel,.11,'Z',.012)
 for y in (-.58,.58): block((.03,y,.735),3.08,.12,.1,paint,.032,'Y',.007)
 rollers(-1.43,1.48,.746,1.05,29);uframe(-.10,1.63)
 for x in (-.938,.738):
  uframe(x,.046)
  # Embossed bump strip around the mouth, following the profile.
  bevelwire([(x,-.705,.82),(x,-.705,1.64),(x,-.533,1.85),(x,.525,1.85),(x,.707,1.64),(x,.707,.82)],.019,black,12)
 part('RadiationCurtains')
 for j,x in enumerate((-.91,.71)):
  for k in range(12):
   y=(k-5.5)*.074; l=.48+.025*cos(k*.78+j)
   custom((x,y,1.573-l/2),[(-.038,-l/2+.012),(-.026,-l/2),(.031,-l/2+.015),(.035,l/2),(-.038,l/2)],.014,'X',rubber)
 part('Chassis')
 for x in (-.52,.32):
  block((x,-.708,1.22),.78,.76,.023,black,.04);block((x,-.723,1.22),.757,.738,.017,paint,.036)
  for X in (-.33,.33):
   for Z in (-.31,.31): cap(x+X,-.734,1.22+Z)
 vents(-.50,-.741,1.13,15);tag(-.51,-.742,1.40,.53,.152,0);screen(.29,-.748,1.40,.47,.16,3);grab(.31,-.742,.978,.28)
 for x in (-.62,.35): 
  block((x,-.581,.382),.86,.395,.035,paint,.041);grab(x,-.608,.48,.21);cap(x-.35,-.605,.24)
 for y in (-.51,.51): bevelwire([(-1.38,y,.67),(-1.19,y,.49),(-.92,y,.48)],.023,black)
 bevelwire([(.50,-.55,.19),(.73,-.60,.14),(1.04,-.60,.15),(1.08,-.60,.54),(1.15,-.55,.67)],.02,rubber)
 # tower beacon, with lens rings and protective frame
 for za,zb,r,m in [(1.828,1.854,.077,black),(1.854,1.882,.057,yellow),(1.882,1.897,.061,steel)]:
  rod((.51,.41,za),(.51,.41,zb),r,m,20)
def sorter():
 begin('EN07_RollerSorter'); feet(.79,.34)
 for X in (-.80,.80):
  for Y in (-.35,.35): block((X,Y,.37),.085,.50,.082,steel,.014,'Y')
 for Y in (-.36,.36):
  rod((-.81,Y,.22),(.81,Y,.22),.027,black)
  bevelwire([(-.82,Y,.24),(-.25,Y,.61),(.25,Y,.61),(.82,Y,.24)],.017,steel)
 for y in (-.47,.47):
  block((0,y,.72),2.17,.20,.067,paint,.045,be=.008);block((0,y,.802),2.12,.025,.079,steel,.01,be=.003)
 rollers(-.998,.998,.742,.90,23)
 for x in (-.94,-.77,-.60,-.43,-.26,-.09,.08,.25,.42,.59,.76,.93): cap(x,-.507,.72)
 part('DriveMotor',(.52,-.30,.51))
 rod((.50,-.46,.52),(.50,-.03,.52),.115,black,24)
 for i in range(8):
  y=-.405+i*.041;rod((.50,y,.52),(.50,y+.011,.52),.128,steel,24)
 block((.5,-.27,.644),.18,.09,.16,och,.02)
 part('Chassis')
 tag(-.48,-.507,.718,.32,.096,2)
 part('RemovableBin',(-.40,0,.786));tray((-.40,0,.786),.77,.54,.116,och)
 begin('EN07_InspectionTray');tray((0,0,.001),.68,.46,.115,black)
def gate():
 begin('EN07_SplitGate')
 for s in [-1,1]:
  x=s*1.52
  block((x,0,.054),.39,.51,.105,steel,.059,'Z',.01)
  block((x,0,1.27),.31,2.50,.34,black,.048,be=.009)
  block((x,-.162,1.30),.268,2.37,.05,paint,.047,be=.005)
  for h in (.18,.94,1.80,2.38):
   block((x,-.192,h),.229,.045,.02,steel,.006)
  block((x,-.195,2.08),.09,.40,.021,black,.034)
  block((x,-.21,2.08),.026,.336,.009,cyan,.01)
  for h in [.27,2.31]: cap(x-.075,-.204,h);cap(x+.075,-.204,h)
 block((0,0,2.59),3.36,.32,.23,paint,.08,be=.012);block((0,-.12,2.60),3.05,.21,.03,black,.045,be=.005)
 tag(0,-.149,2.605,.80,.199,1)
 for x in [-1.10,-.87,.87,1.10]: block((x,-.141,2.60),.168,.021,.014,cyan,.008)
 for s in (-1,1):
  x=s*.698
  part('LeftLeaf' if s<0 else 'RightLeaf',(x,0,.06))
  # moving leaves parked open by scene installer (or used as locked background gate)
  pts=[(-.64,.1),(.64,.1),(.64,2.33),(.55,2.43),(-.55,2.43),(-.64,2.33)]
  custom((x,0,0),pts,.10,'Y',black)
  for row,(lo,hi) in enumerate(((.16,.60),(.64,1.06),(1.10,1.63),(1.67,2.32))):
   direction=.11*s; p=[(-.614,lo+.045),(-.56,lo),(.54,lo),(.617,lo+.062),(.617,hi-.07),(.55,hi),(-.477,hi),(-.615,hi-.13)]
   custom((x,-.061,0),p,.031,'Y',paint if row not in [1] else steel)
   for xx in [-.53,.54]: cap(x+xx,-.081,lo+.105)
  bezel(x,-.089,1.93,.77,.142);block((x,-.109,1.93),.674,.066,.007,cyan,.022)
  tag(x,-.082,.854,.46,.118,5)
  for i in range(5): 
   xx=x-.20+i*.085;custom((xx,-.084,.32),[(-.026,-.074),(.008,-.074),(.059,.074),(.026,.074)],.003,'Y',och)
 part('Chassis')
