"""HighFloor / F61: authored static architecture and hero fixtures for TechnoDeath.
Blender MCP entry point: runpy.run_path(.../build_highfloor.py, run_name="__main__").
Safe for a shared Blender session. Only creates a new, isolated authoring scene.
"""
from pathlib import Path
import math, json, os, re, sys, importlib.util
import bpy
from mathutils import Vector
from math import sin,cos,pi
SRC=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('hf_surfaces',SRC/'hf_surfaces.py')
sf=importlib.util.module_from_spec(spec);spec.loader.exec_module(sf)
OUT=sf.OUT
assets={}
class Mesh:
 def __init__(s,n):
  s.n=n;s.v=[];s.f=[];s.m=[];s.sm=[];s.parts=0;assets[n]=s
 def add(s,verts,faces,mat,smooth=()):
  k=len(s.v);s.v.extend(verts);s.f.extend(tuple(k+j for j in f) for f in faces);s.m.extend([mat]*len(faces));s.sm.extend([i in smooth for i in range(len(faces))]);s.parts+=1
 def rr(s,x,y,z,w,d,h,rad,mat,plane='XY',edge=.008):
  # Rounded plate with a second segment front/back edge roll: never zero-width faces.
  r=min(rad,min(w,d)*.48); e=min(edge,h*.30,r*.58); rings=[];v=[]
  def transform(a,b,c):
   if plane=='XZ':return (x+a,y-c,z+b)
   if plane=='YZ':return (x+c,y+a,z+b)
   return (x+a,y+b,z+c)
  for elev,ins in [(-h*.5,e),(-h*.5+e*.29,e*.29),(-h*.5+e,0),(h*.5-e,0),(h*.5-e*.29,e*.29),(h*.5,e)]:
   ring=[]
   for ix,iy,base in [(1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,3*pi/2)]:
    for j in range(5):
     th=base+(pi/2)*j/4; ring.append(len(v));v.append(transform(ix*(w/2-r)+(r-ins)*cos(th),iy*(d/2-r)+(r-ins)*sin(th),elev))
   rings.append(ring)
  f=[rings[0][::-1],rings[-1]]
  for a,b in zip(rings,rings[1:]):
   for j in range(len(a)):f.append((a[j],a[(j+1)%len(a)],b[(j+1)%len(a)],b[j]))
  s.add(v,f,mat,range(2,len(f)))
 def tube(s,pts,r,mat,n=12,closed=False,radii=None):
  p=[Vector(k) for k in pts];v=[];f=[];axis=(p[-1]-p[0]).normalized() if not closed else Vector((0,0,1))
  ref=Vector((0,0,1)) if abs(axis.z)<.88 else Vector((0,1,0));prev=None
  for i,q in enumerate(p):
   t=((p[(i+1)%len(p)]-p[(i-1)%len(p)]) if closed or (i>0 and i+1<len(p)) else (p[min(i+1,len(p)-1)]-p[max(i-1,0)])).normalized()
   u=t.cross(ref) if prev is None else prev-t*t.dot(prev)
   if u.length<.05:u=t.cross(Vector((1,0,0)))
   u.normalize();prev=u;b=t.cross(u);rad=r if radii is None else radii[i]
   for j in range(n):v.append(tuple(q+rad*(cos(2*pi*j/n)*u+sin(2*pi*j/n)*b)))
  seg=len(p) if closed else len(p)-1
  for i in range(seg):
   for j in range(n):f.append((i*n+j,i*n+(j+1)%n,((i+1)%len(p))*n+(j+1)%n,((i+1)%len(p))*n+j))
  sm=range(len(f))
  if not closed:f.extend([tuple(reversed(range(n))),tuple((len(p)-1)*n+i for i in range(n))])
  s.add(v,f,mat,sm)
 def band(s,a,b,r,m,n=16):s.tube([a,b],r,m,n)
 def turn(s,x,y,z,profile,m,n=32,front=False):
  # Turned rings, e.g. escutcheons, handles, lenticular lamp glass.
  v=[];f=[]
  for t,r in profile:
   for j in range(n):
    a=2*pi*j/n
    v.append((x+r*cos(a),y-t,z+r*sin(a)) if front else (x+r*cos(a),y+r*sin(a),z+t))
  for i in range(len(profile)-1):
   for j in range(n):f.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
  sm=range(len(f));f.extend([tuple(reversed(range(n))),tuple((len(profile)-1)*n+i for i in range(n))])
  s.add(v,f,m,sm)
 def frame(s,x,y,z,w,h,depth,t,m,corner=.012):
  s.rr(x-w/2+t/2,y,z,t,h,depth,corner,m,'XZ');s.rr(x+w/2-t/2,y,z,t,h,depth,corner,m,'XZ')
  for side in (-1,1):s.rr(x,y,z+side*(h-t)/2,w-2*t,t,depth,corner,m,'XZ')
 def face(s,x,y,z,w,h,t,r,m):s.rr(x,y,z,w,h,t,r,m,'XZ')
 def screw(s,x,y,z,r=.010):
  s.turn(x,y,z,[(0,r),(.002,r),(.003,r*.76)],'Steel',10,True)
  s.face(x,y-.0038,z,r*1.17,r*.19,.0012,r*.05,'Charcoal')
 def vent(s,x,y,z,w,h,rows=7):
  s.face(x,y,z,w,h,.014,.025,'Rubber')
  for i in range(rows):
   zz=z-h*.40+(h*.80)*(i+.5)/rows;s.face(x,y-.014,zz,w*.90,h*.32/rows,.016,.005,'Anodised')
 def label(s,x,y,z,text,t=.046,m='Ink'):
  # Narrow cut-line display alphabet. Letters are polygons, not system fonts or
  # bitmap approximations; control labels maintain meaningful physical scale.
  shapes={'A':['06379','28'],'B':['060','034876','345983'],'C':['76019'],'D':['0367910'],'E':['76019','34'],'F':['067','34'],'G':['76019853'],'H':['06','79','35'],'I':['17','06','69'],'J':['7910'],'K':['06','7359'],'L':['619'],'M':['0679','643'],'N':['0697'],'O':['017960'],'P':['067853'],'Q':['017960','49'],'R':['067853','49'],'S':['760345981'],'T':['67','71'],'U':['60197'],'V':['617'],'W':['603497'],'X':['097','617'],'Y':['647','41'],'Z':['67019'],'0':['017960','17'],'1':['471'],'2':['6783019'],'3':['0678535981'],'4':['637','79'],'5':['760345981'],'6':['76019853'],'7':['671'],'8':['067983056'],'9':['34576079'],'-':['35'],'/':['17'],'.':['01']}
  pts={0:(0,0),1:(.31,0),2:(0,.5),3:(0,.51),4:(.29,.50),5:(.56,.51),6:(0,1),7:(.56,1),8:(.56,.5),9:(.56,0)}
  # Correct possible diagonals with explicit authored outlines for key glyphs.
  letters={'A':[[(0,0),(0,.75),(.16,1),(.48,1),(.58,.85),(.58,0)],[(0,.43),(.58,.43)]],
  'B':[[(0,0),(0,1),(.39,1),(.56,.83),(.56,.66),(.39,.5),(0,.5)],[(.39,.5),(.58,.36),(.58,.14),(.44,0),(0,0)]],
  'C':[[ (.57,.88),(.45,1),(.12,1),(0,.85),(0,.14),(.13,0),(.46,0),(.58,.14)]],
  'D':[[(0,0),(0,1),(.36,1),(.58,.8),(.58,.2),(.38,0),(0,0)]],
  'E':[[ (.56,1),(0,1),(0,0),(.58,0)],[(.02,.52),(.46,.52)]],
  'F':[[ (.58,1),(0,1),(0,0)],[(0,.55),(.45,.55)]],
  'G':[[ (.58,.83),(.45,1),(.15,1),(0,.84),(0,.15),(.14,0),(.56,0),(.56,.48),(.34,.48)]],
  'H':[[(0,1),(0,0)],[(.56,1),(.56,0)],[(0,.51),(.56,.51)]],
  'I':[[ (.04,1),(.53,1)],[(.28,1),(.28,0)],[(.05,0),(.53,0)]],
  'J':[[ (.56,1),(.56,.15),(.42,0),(.13,0),(0,.14)]],
  'K':[[(0,0),(0,1)],[ (.58,1),(0,.46),(.57,0)]],
  'L':[[(0,1),(0,0),(.58,0)]],'M':[[(0,0),(0,1),(.29,.55),(.58,1),(.58,0)]],
  'N':[[(0,0),(0,1),(.58,0),(.58,1)]], 'O':[[(0,.15),(0,.84),(.15,1),(.44,1),(.58,.85),(.58,.15),(.44,0),(.13,0),(0,.15)]],
  'P':[[(0,0),(0,1),(.45,1),(.58,.85),(.58,.65),(.44,.5),(0,.5)]],
  'R':[[(0,0),(0,1),(.45,1),(.58,.85),(.58,.66),(.44,.51),(0,.51)],[(.28,.51),(.59,0)]],
  'S':[[ (.58,.84),(.45,1),(.15,1),(0,.85),(0,.65),(.14,.52),(.44,.49),(.58,.35),(.58,.15),(.43,0),(.12,0),(0,.14)]],
  'T':[[(0,1),(.6,1)],[(.3,1),(.3,0)]],'U':[[(0,1),(0,.14),(.13,0),(.45,0),(.58,.15),(.58,1)]],
  'V':[[(0,1),(.29,0),(.58,1)]],'W':[[(0,1),(.10,0),(.30,.46),(.49,0),(.58,1)]],'X':[[(0,1),(.58,0)],[(.58,1),(0,0)]],
  'Y':[[(0,1),(.29,.53),(.58,1)],[(.29,.53),(.29,0)]],'Z':[[(0,1),(.58,1),(0,0),(.58,0)]],
  '0':[[(0,.14),(0,.86),(.14,1),(.43,1),(.58,.86),(.58,.14),(.45,0),(.14,0),(0,.14)],[(.12,.2),(.46,.8)]],
  '1':[[(.1,.8),(.33,1),(.33,0)],[(.08,0),(.53,0)]],'2':[[(0,.85),(.12,1),(.44,1),(.57,.84),(.57,.66),(0,.12),(0,0),(.58,0)]],
  '3':[[(0,.96),(.42,1),(.57,.86),(.57,.65),(.43,.50),(.23,.50)],[(.43,.50),(.57,.35),(.57,.15),(.43,0),(0,.03)]],
  '4':[[(.40,1),(0,.37),(.59,.37)],[(.45,1),(.45,0)]],'5':[[ (.56,1),(0,1),(0,.52),(.43,.52),(.57,.37),(.57,.14),(.43,0),(.02,0)]],
  '6':[[(.54,1),(.16,1),(0,.85),(0,.14),(.14,0),(.44,0),(.58,.16),(.58,.39),(.45,.51),(0,.51)]],
  '7':[[(0,1),(.58,1),(.19,0)]],'8':[[(.12,.50),(0,.64),(0,.86),(.13,1),(.44,1),(.58,.85),(.58,.64),(.44,.50),(.12,.50),(0,.35),(0,.15),(.14,0),(.44,0),(.58,.15),(.58,.35),(.44,.50)]],
  '9':[[(.56,.5),(.14,.5),(0,.64),(0,.86),(.14,1),(.43,1),(.57,.86),(.57,.16),(.42,0),(.05,0)]],
  '-':[[(.06,.5),(.51,.5)]],'/':[[(0,0),(.58,1)]],'.':[[(.24,0),(.34,0)]]}
  for i,ch in enumerate(text):
   for path in letters.get(ch,[]):
    for (a,b),(c,d) in zip(path,path[1:]):
     dx,dy=c-a,d-b;length=math.hypot(dx,dy)
     if not length:continue
     qx,qy=-dy/length*.055,dx/length*.055
     # Front is -Y; this is a one-sided raised ink, not a floating label plate.
     s.add([(x+(i*.81+xx)*t,y,z+zz*t) for xx,zz in [(a+qx,b+qy),(a-qx,b-qy),(c-qx,d-qy),(c+qx,d+qy)]],[(0,1,2,3)],m)
