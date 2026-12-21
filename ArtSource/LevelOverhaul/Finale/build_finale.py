"""FIN-09 authoring pipeline: live Blender MCP, non-destructive scene isolation."""
import bpy, math, random, json, os, re, struct, zlib, hashlib, traceback
import numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
P=Path(r'G:\GitRepos\Project0');S=P/'ArtSource/LevelOverhaul/Finale'; O=P/'Assets/_Project/Art/LevelOverhaul/Finale'
S.mkdir(parents=True,exist_ok=True); O.mkdir(parents=True,exist_ok=True)
COLS=[(74,86,83),(147,155,152),(53,61,64),(44,46,44),(213,141,52),(149,99,75),(32,64,69),(209,204,173),(180,177,154),(135,66,51),(64,119,108),(247,160,63),(99,219,195),(89,98,101),(93,78,67),(26,32,34)]
NM='FIN_ServiceSurfaces'
A,B,C,D,E,F,G,H,I,J,K,L,M,N,Q,X=range(16)
def png(path,im):
    h,w=im.shape[:2]; ct={3:2,4:6}[im.shape[2]]
    def blk(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d)&0xffffffff)
    rows=b''.join(b'\0'+v.tobytes() for v in np.asarray(im,dtype='uint8'))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+blk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,ct,0,0,0))+blk(b'IDAT',zlib.compress(rows,6))+blk(b'IEND',b''))
def textures():
    rng=np.random.default_rng(20261221);T=256; sz=T*4;y,x=np.mgrid[:T,:T]
    maps={n:np.zeros((sz,sz,c),np.uint8) for n,c in [('Base',3),('Normal',3),('MetalSmooth',4),('Emit',3)]}
    for i,base in enumerate(COLS):
        def noise(step):
            n=int(T/step)+3;a=rng.uniform(-1,1,(n,n));X=x/step;Y=y/step;ix=X.astype(int);iy=Y.astype(int);u=X-ix;v=Y-iy
            u=u*u*(3-2*u);v=v*v*(3-2*v)
            return (a[iy,ix]*(1-u)+a[iy,ix+1]*u)*(1-v)+(a[iy+1,ix]*(1-u)+a[iy+1,ix+1]*u)*v
        grain=rng.normal(0,1.1,(T,T)); islands=noise(37)*.53+noise(17)*.28+noise(6)*.19
        patina=np.clip((islands+.07)*1.8,0,.62); streak=(noise(54)*.6+noise(9)*.3)*np.clip((x%73)/38,0,1)
        high=grain*.79+islands*17+streak*8+rng.uniform(-2.8,2.8,(T,1));scratch=np.zeros((T,T))
        for _ in range(50 if i in (0,1,2,4,5,8,9,10,13,14) else 12):
            cx,cy=rng.integers(T,size=2); ln=rng.uniform(3,43); drift=rng.uniform(-.45,.45)
            for k in range(int(ln)):
                px=cx+k;py=int(cy+drift*k)
                if 0<=px<T and 0<=py<T:scratch[py,px]=rng.uniform(.4,.96)
        if i in (0,4,8,9,10,14):
            chip=np.clip((islands-.40)*3.2,0,.75); b=np.broadcast_to(np.array(base),(T,T,3)).copy().astype(float);b=b*(1-chip[:,:,None])+np.array([100,87,68])*chip[:,:,None]
        else:b=np.array(base)
        rgb=b+high[:,:,None]+scratch[:,:,None]*32-patina[:,:,None]*np.array([11,17,20])
        smooth=[91,155,82,40,92,139,201,88,158,78,105,177,180,118,74,45][i];metal=[83,221,177,4,31,210,35,3,7,36,49,9,8,193,96,33][i]
        height=islands*1.6+grain*.14+scratch*.9;dy,dx=np.gradient(height);norm=np.stack([-dx,-dy,np.ones_like(dx)*2.8],2);norm/=np.linalg.norm(norm,axis=2)[:,:,None]
        sub=(slice(i//4*T,(i//4+1)*T),slice(i%4*T,(i%4+1)*T))
        maps['Base'][sub]=np.clip(rgb,0,255);maps['Normal'][sub]=np.clip((norm*.5+.5)*255,0,255);ms=np.zeros((T,T,4));ms[:,:,:3]=np.clip(metal+scratch[:,:,None]*15,0,255);ms[:,:,3]=np.clip(smooth+high*.5-patina*52,0,255);maps['MetalSmooth'][sub]=ms
        if i in (11,12):maps['Emit'][sub]=np.clip(np.array(base)*.83+grain[:,:,None]*2,0,255)
    for n,img in maps.items():png(O/('FIN_'+n+'.png'),img)
def sampleface(v,ax,mi,seed):
    coords=[(p[(ax+1)%3],p[(ax+2)%3]) for p in v];u=[i[0] for i in coords];w=[i[1] for i in coords];a=min(u);b=min(w)
    k=min(.75/max(.83,max(u)-a,max(w)-b),1.0);off=((mi%4+.075+((seed%9)*.013))/4,1-(mi//4+1)/4+(.075+((seed//7%8)*.015))/4)
    return [(off[0]+(p-a)*k*.25,off[1]+(q-b)*k*.25) for p,q in coords]
class Model:
 def __init__(self,id):self.id=id;self.v=[];self.f=[];self.uv=[];self.smooth=[]
 def shape(self,verts,faces,shade,smooth=False):
    vs=[Vector(p) for p in verts];start=len(self.v);self.v+=vs
    for fi,face in enumerate(faces):
      ps=[vs[k] for k in face];n=(ps[1]-ps[0]).cross(ps[2]-ps[0]);ax=max(range(3),key=lambda j:abs(n[j]))
      self.f.append(tuple(i+start for i in face));self.uv+=sampleface(ps,ax,shade,len(self.f));self.smooth.append(bool(smooth and fi>=2))
 def rings(self,rings,mat,sm=False):
    n=len(rings[0]);fs=[tuple(reversed(range(n))),tuple((len(rings)-1)*n+i for i in range(n))]
    for j in range(len(rings)-1):
     for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
    self.shape([v for r in rings for v in r],fs,mat,sm)
 def box(self,p,size,m,bev=.025):
    x,y,z=p;hx,hy,hz=[a*.5 for a in size];r=min(bev,hx*.8,hy*.8,hz*.8);rings=[]
    for h,ins in [(-hz,r*.67),(-hz+r*.65,0),(hz-r*.65,0),(hz,r*.67)]:
     a=hx-ins;b=hy-ins;t=max(r-ins,.00001)
     rings.append([(x+i,y+j,z+h) for i,j in [(-a+t,-b),(a-t,-b),(a,-b+t),(a,b-t),(a-t,b),(-a+t,b),(-a,b-t),(-a,-b+t)]])
    self.rings(rings,m)
 def cyl(self,p,q,ra,rb,m,n=18,rounded=True):
    p,q=Vector(p),Vector(q);d=q-p;length=d.length
    if length<.00001:return
    d.normalize();aux=Vector((0,0,1)) if abs(d.z)<.92 else Vector((0,1,0));u=aux.cross(d).normalized();v=d.cross(u)
    e=min(.009,ra*.12,rb*.12,length*.14) if rounded else 0
    pairs=[(p,ra-e),(p+d*e,ra),(q-d*e,rb),(q,rb-e)] if e else [(p,ra),(q,rb)]
    self.rings([[c+(u*cos(2*pi*j/n)+v*sin(2*pi*j/n))*r for j in range(n)] for c,r in pairs],m,n>10)
 def rod(self,p,q,r,m,n=12):self.cyl(p,q,r,r,m,n)
 def pipe(self,pts,r,m,n=10):
    pts=[Vector(p) for p in pts];rings=[]
    for i,p in enumerate(pts):
      t=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized();aux=Vector((0,0,1)) if abs(t.z)<.88 else Vector((0,1,0))
      if i==0:u=aux.cross(t).normalized()
      else:u=(u-u.dot(t)*t).normalized()
      v=t.cross(u);rings.append([p+r*(u*cos(2*pi*j/n)+v*sin(2*pi*j/n)) for j in range(n)])
    self.rings(rings,m,True)
 def tor(self,p,axis,R,r,m,n=30,sec=8):
    a=Vector(axis).normalized();u=(Vector((0,0,1)) if abs(a.z)<.94 else Vector((0,1,0))).cross(a).normalized();v=a.cross(u)
    self.pipe([Vector(p)+R*(cos(j*2*pi/n)*u+sin(j*2*pi/n)*v) for j in range(n+1)],r,m,sec)
 def profile(self,points,y,thick,m):
    ar=sum(points[i][0]*points[(i+1)%len(points)][1]-points[(i+1)%len(points)][0]*points[i][1] for i in range(len(points)))
    if ar>0:points=points[::-1]
    self.rings([[(a,j,b) for a,b in points] for j in (y-thick/2,y+thick/2)],m)
 def plate(self,x,y,z,w,h,m):self.box((x,y,z),(w,.026,h),m,.009)
 def bolt(self,x,y,z,r=.024):self.cyl((x,y,z),(x,y-.014,z),r,r,B,6,False)
 def finish(self,sc,mat):
    mesh=bpy.data.meshes.new(self.id+'_Mesh');mesh.from_pydata(self.v,[],self.f);mesh.update();lay=mesh.uv_layers.new(name='SurfaceUV');lay.data.foreach_set('uv',np.asarray(self.uv,np.float32).ravel());mesh.polygons.foreach_set('use_smooth',self.smooth)
    obj=bpy.data.objects.new(self.id,mesh);sc.collection.objects.link(obj);mesh.materials.append(mat);mesh.calc_loop_triangles();return obj
def grille(a,x,y,z,w,h,n):
 a.plate(x,y,z,w+.035,h+.035,X)
 for j in range(n):a.box((x,y-.029,z+(j-(n-1)/2)*h/n),(w,.065,h/n*.44),N,.009)
 for ax in (-1,1):
  for az in (-1,1):a.bolt(x+ax*(w/2-.025),y-.058,z+az*(h/2-.01),.013)
def gauges(a,x,y,z,r):
 a.cyl((x,y,z),(x,y-.044,z),r,r,B,28);a.cyl((x,y-.045,z),(x,y-.049,z),r*.84,r*.84,I,24,False)
 for j in range(9):
    t=j*pi/6-pi/6;a.rod((x+cos(t)*r*.64,y-.055,z+sin(t)*r*.64),(x+cos(t)*r*.77,y-.055,z+sin(t)*r*.77),r*.015,X,5)
 a.rod((x,y-.058,z),(x-r*.45,y-.058,z+r*.39),r*.033,J,5)

font=dict(A="0E11111F111111",B="1E11111E11111E",C="0F10101010100F",D="1E11111111111E",E="1F10101E10101F",F="1F10101E101010",G="0F10101711110F",H="1111111F111111",I="0E04040404040E",J="0101010111110E",K="11121418141211",L="1010101010101F",M="111B1515111111",N="11191915131311",O="0E11111111110E",P="1E11111E101010",Q="0E11111115120D",R="1E11111E141211",S="0F10100E01011E",T="1F040404040404",U="1111111111110E",V="11111111110A04",W="11111115151B11",X="11110A040A1111",Y="11110A04040404",Z="1F01020408101F")
font.update({'0':font['O'],'1':'040C040404040E','2':'0E11010204081F','4':'02060A121F0202','7':'1F010204080808','9':'0E11110F01010E','-':'0000001F000000','/':'01010204081010'})
def label(a,text,x,y,z,h,m=H):
 sz=h/7
 for k,c in enumerate(text):
  for j,row in enumerate(bytes.fromhex(font.get(c,'00000000000000'))):
   st=None
   for i in range(6):
    on=i<5 and row&(16>>i)
    if on and st==None:st=i
    if not on and st!=None:
     x0=x+(k*6+st)*sz*.82;x1=x+(k*6+i)*sz*.82;z0=z+(6-j)*sz;z1=z0+sz*.94
     a.shape([(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)],[(0,1,2,3)],m);st=None
def facepanel(a,x,y,z,w,h,m):
 a.plate(x,y,z,w,h,m)
 for i in (-1,1):
  for j in (-1,1):a.bolt(x+i*(w/2-.022),y-.014,z+j*(h/2-.021),.012)
def cradle():
 a=Model('K04_DockCradle')
 for f in (-1,1):
  x=f*.90;a.box((x,0,.062),(.51,.91,.124),C,.05)
  for yy in (-.32,.32):
   for xx in (-.16,.16):a.cyl((x+xx,yy,.12),(x+xx,yy,.144),.04,.04,B,6)
  a.profile([(x-.22,.13),(x+.22,.13),(x+.16,1.48),(x+.1,1.76),(x-.15,1.76),(x-.14,1.45)],.05,.44,A)
  a.plate(x,-.193,.89,.24,1.33,C)
  for i in range(4):a.plate(x,-.219,.71+i*.085,.15,.035,E)
  a.rod((x,-.06,1.4),(x-f*.27,-.06,1.94),.16,C,20);a.rod((x-f*.27,-.06,1.94),(x-f*.39,-.06,2.18),.1,B,20)
  a.profile([(x-f*.26,1.98),(x-f*.51,2.10),(x-f*.45,2.28),(x-f*.2,2.22)],-.03,.45,E)
  a.cyl((x,-.27,1.53),(x,-.35,1.53),.14,.13,N,20);a.bolt(x,-.355,1.53,.061)
  a.pipe([(x,.22,.35),(x+f*.23,.26,.45),(x+f*.26,.27,1.06),(x+f*.16,.23,1.31)],.031,D)
 a.box((0,.18,.28),(1.72,.24,.3),N)
 for x in (-.55,-.25,.25,.55):a.rod((x-.1,.02,.22),(x+.12,.02,.37),.026,B)
 facepanel(a,0,.029,.28,.69,.19,C);label(a,'DOCK-04',-.235,.008,.24,.092)
 return a
def desk():
 a=Model('K04_PhaseDesk')
 a.box((0,.04,.055),(1.45,.82,.11),C,.055)
 for x in (-.49,.49):a.profile([(x-.21,.10),(x+.21,.10),(x+.13,.34),(x+.11,.90),(x-.09,.9),(x-.12,.33)],.10,.42,A)
 a.box((0,.02,1.0),(1.71,.89,.27),A,.085);a.box((0,.13,1.42),(1.62,.49,.69),C,.067)
 a.plate(-.27,-.129,1.45,.91,.43,X);a.plate(-.27,-.148,1.45,.84,.35,G)
 label(a,'PHASE',-.62,-.166,1.47,.098,M);label(a,'BUS 04',-.62,-.166,1.37,.049,H)
 for j in range(9):a.plate(.04-j*.027,-.17,1.39+.011*j,.013,.028+j*.011,M if j<7 else E)
 gauges(a,.35,-.12,1.52,.118);gauges(a,.62,-.12,1.52,.089)
 for i in range(4):a.cyl((.22+i*.138,-.125,1.28),(.22+i*.138,-.193,1.28),.042,.037,E if i==3 else N,12)
 for x in (-.62,-.39,-.16,.07,.30,.53):
  a.box((x,-.27,1.151),(.13,.1,.036),D,.014);a.box((x,-.27,1.173),(.094,.067,.018),I if x<.3 else J,.008)
 for x in (-.68,.68):
  a.pipe([(x,.03,1.10),(x,.0,1.77),(x,.07,1.86),(x,.22,1.86),(x,.32,1.74)],.036,N)
 grille(a,0,-.441,1.0,.84,.12,3)
 return a
def cart():
 a=Model('K04_CoolantCart');a.box((0,0,.27),(1.1,.7,.14),A,.075)
 for x in (-.42,.42):
  for y in (-.23,.23):
   a.cyl((x,y-.046,.126),(x,y+.046,.126),.126,.126,D,20);a.cyl((x,y-.06,.126),(x,y+.06,.126),.071,.071,B,14);a.rod((x,y,.17),(x,y,.28),.035,N)
 for x,m in ((-.255,K),(.255,I)):
  a.cyl((x,0,.35),(x,0,.42),.161,.207,m,24);a.cyl((x,0,.42),(x,0,1.00),.207,.207,m,24);a.cyl((x,0,1.00),(x,0,1.13),.207,.072,m,24)
  for z in (.48,.85):a.tor((x,0,z),(0,0,1),.213,.019,N)
  a.cyl((x,0,1.13),(x,0,1.23),.065,.055,F,12);a.tor((x,0,1.25),(0,0,1),.081,.013,J if x>0 else K,18)
  a.rod((x-.078,0,1.25),(x+.078,0,1.25),.01,N)
  a.pipe([(x,-.037,1.17),(x,-.18,1.12),(x,-.26,.94),(x*.95,-.29,.43),(x*.6,-.26,.36)],.019,D)
 for x in (-.48,.48):a.pipe([(x,-.24,.35),(x,.25,.35),(x,.31,.43),(x,.31,1.15),(x,.24,1.27)],.028,N)
 a.rod((-.48,.24,1.27),(.48,.24,1.27),.031,D)
 a.plate(0,-.357,.28,.56,.11,C);label(a,'GLYCOL',-.155,-.375,.253,.061)
 return a
def reel():
 a=Model('K04_HoseReel');a.box((0,0,.046),(1.02,.76,.092),C,.045)
 for x in (-.4,.4):
  for y in (-.22,.22):a.rod((x,y,.09),(x,0,.59),.047,N)
 a.cyl((-.43,0,.58),(.46,0,.58),.12,.12,C)
 for x in (-.30,.30):
  a.tor((x,0,.58),(1,0,0),.365,.032,E);a.cyl((x-.02,0,.58),(x+.02,0,.58),.117,.117,N)
  for k in range(7):
   t=2*pi*k/7;a.rod((x,cos(t)*.086,.58+sin(t)*.086),(x,cos(t)*.354,.58+sin(t)*.354),.022,A,8)
 for j in range(12):
  a.tor((-.24+j*.044,0,.58),(1,0,0),.257,.024,D,32,8)
 a.pipe([(.19,-.24,.60),(.22,-.31,.45),(.28,-.35,.24),(.22,-.41,.10),(.08,-.42,.061),(-.08,-.39,.057)],.026,D)
 a.cyl((-.08,-.39,.057),(-.18,-.38,.058),.044,.034,F,10);a.rod((.45,0,.59),(.45,.1,.74),.021,B);a.rod((.45,.1,.74),(.54,.1,.74),.026,D)
 return a
def hvac():
 a=Model('Roof_ExhaustCassette')
 for x in (-.72,.72):a.box((x,0,.08),(.20,1.42,.16),D)
 a.box((0,0,.51),(2.07,1.33,.75),A,.07);a.box((0,0,.90),(2.13,1.39,.07),N,.035)
 for x in (-.56,.56):
  a.cyl((x,0,.93),(x,0,.995),.46,.46,C,40)
  for k in range(7):
   t=2*pi*k/7
   poly=[(.07,0),(.18,.07),(.32,.08),(.39,.016),(.34,-.065),(.14,-.025)]
   vs=[(x+r*cos(t)-w*sin(t),r*sin(t)+w*cos(t),1+.018*(r+w)) for r,w in poly]
   a.shape(vs,[tuple(reversed(range(6)))],N)
  a.cyl((x,0,1.003),(x,0,1.041),.102,.08,B,20)
  for r in (.19,.28,.37,.445):a.tor((x,0,1.056),(0,0,1),r,.008,B,38,5)
  for k in range(4):
   t=pi*k/4;a.rod((x-.44*cos(t),-.44*sin(t),1.054),(x+.44*cos(t),.44*sin(t),1.054),.008,B,6)
 grille(a,-.42,-.678,.52,1.06,.48,10);facepanel(a,.62,-.68,.51,.73,.53,N)
 label(a,'EXTRACT',.326,-.702,.57,.084);label(a,'ROOF-9',.33,-.702,.44,.066,E)
 for x in (-.96,.97):a.bolt(x,-.68,.77)
 return a
def parapet():
 a=Model('Roof_SpillParapet')
 for x in (-1.25,1.25):
  a.box((x,0,.053),(.44,.55,.106),C);a.profile([(x-.16,.11),(x+.16,.11),(x+.12,.95),(x-.07,1.00)],0,.37,A)
 a.box((0,.03,.56),(2.49,.13,.61),A,.04);a.box((0,.03,.88),(2.72,.22,.085),N);a.box((0,.03,.248),(2.57,.14,.065),B)
 for x in (-.83,0,.83):
  a.profile([(x-.355,.34),(x+.36,.34),(x+.4,.68),(x+.31,.77),(x-.29,.77),(x-.39,.65)],-.065,.038,C)
  for j in range(4):a.plate(x-.19+j*.12,-.091,.382,.071,.036,E)
 a.pipe([(-1.30,0,.89),(-1.30,0,1.10),(-1.24,0,1.17),(1.24,0,1.17),(1.30,0,1.1),(1.30,0,.89)],.035,B)
 a.plate(0,-.096,.60,.59,.19,A);label(a,'NO STEP',-.241,-.114,.563,.082)
 return a
def beacon():
 a=Model('Roof_ServiceBeacon');a.cyl((0,0,0),(0,0,.09),.27,.245,N,12);a.cyl((0,0,.09),(0,0,.26),.17,.109,C)
 a.cyl((0,0,.26),(0,0,1.44),.089,.061,B);a.cyl((0,0,1.44),(0,0,1.54),.154,.18,E)
 for z,r in ((1.54,.17),(1.57,.157),(1.78,.160),(1.82,.18)):a.cyl((0,0,z),(0,0,z+.022),r,r,C,24)
 a.cyl((0,0,1.565),(0,0,1.79),.127,.127,L,24)
 for j in range(6):
  t=j*2*pi/6;a.rod((.159*cos(t),.159*sin(t),1.56),(.159*cos(t),.159*sin(t),1.82),.009,B,7)
 a.cyl((0,0,1.84),(0,0,1.925),.19,.065,C,24)
 a.box((0,.093,.48),(.27,.18,.37),A);grille(a,0,-.092,.47,.16,.17,4)
 a.pipe([(.075,.04,.60),(.135,.065,.66),(.12,.06,.80),(.079,.045,.85)],.014,D)
 return a
def ceramic():
 a=Model('Roof_CeramicFeedthrough');a.box((0,0,.088),(1.21,.71,.176),C);a.box((0,0,.39),(1.14,.62,.48),A)
 for x,z0 in ((-.36,.77),(0,1.0),(.36,.86)):
  a.cyl((x,0,.63),(x,0,.71),.128,.128,N,16);a.cyl((x,0,.71),(x,0,z0+.52),.052,.049,I,16)
  for j in range(6): 
   z=.73+j*(z0+.29-.73)/5;a.cyl((x,0,z),(x,0,z+.035),.134,.064,I,20)
  a.cyl((x,0,z0+.52),(x,0,z0+.57),.068,.068,F,12)
 a.pipe([(-.36,0,1.34),(-.35,0,1.43),(-.22,0,1.49),(-.12,0,1.55),(0,0,1.56)],.021,F)
 a.pipe([(0,0,1.56),(.08,0,1.52),(.16,0,1.47),(.25,0,1.42),(.36,0,1.42)],.021,F)
 facepanel(a,0,-.328,.39,.87,.30,N);label(a,'FEED  04',-.36,-.349,.35,.085)
 return a
def junction():
 a=Model('Roof_RelayJunction')
 a.box((0,0,.07),(.96,.62,.14),N);a.box((0,0,.84),(.78,.48,1.43),A,.058);a.box((0,0,1.58),(.92,.56,.09),C,.038)
 facepanel(a,0,-.25,.91,.68,1.12,C);facepanel(a,-.035,-.278,1.18,.49,.26,A);label(a,'RELAY',-.23,-.298,1.155,.083,H)
 grille(a,-.005,-.28,.63,.48,.30,6)
 for z in (.46,1.35):a.box((-.36,-.255,z),(.066,.09,.16),B,.012)
 a.pipe([(.23,-.292,.86),(.23,-.34,.88),(.23,-.35,1.00),(.23,-.293,1.03)],.019,N)
 for x in (-.21,0,.21):
  a.cyl((x,0,1.616),(x,0,1.67),.076,.066,N,12)
  a.pipe([(x,0,1.67),(x,.025,1.74),(x,.15,1.78),(x,.26,1.71),(x,.31,1.58),(x,.31,.32),(x,.27,.25)],.031,D)
 return a

proto=P/'Assets/_Project/Art/Atrium'
def GUID(fname):
 fp=O/(fname+'.meta')
 if fp.exists():
  old=re.search(r'^guid: ([0-9a-f]{32})',fp.read_text('utf-8-sig'),re.M)
  if old:return old[1]
 return hashlib.md5(('ProjectZero/FIN09/'+fname).encode()).hexdigest()
def meta(fname,txt):
 txt=re.sub('(?m)^guid: [0-9a-f]{32}', 'guid: '+GUID(fname),txt,count=1)
 (O/(fname+'.meta')).write_text(txt,encoding='utf8')
def setup(ids):
 for n in ('Base','Normal','MetalSmooth','Emit'):
  t=(proto/('AtriumBrushedNormal.png.meta' if n=='Normal' else 'AtriumBrushed.png.meta')).read_text()
  if n=='MetalSmooth':t=t.replace('sRGBTexture: 1','sRGBTexture: 0').replace('alphaSource: 0','alphaSource: 1')
  meta('FIN_'+n+'.png',t)
 mat=(proto/'Q7_BrushedAlloy.mat').read_text()
 mat=mat.replace('Q7_BrushedAlloy',NM).replace('  - _NORMALMAP','  - _NORMALMAP\n  - _EMISSION\n  - _METALLICSPECGLOSSMAP').replace('m_LightmapFlags: 4','m_LightmapFlags: 2')
 idx={k:GUID('FIN_'+v+'.png') for k,v in [('_BaseMap','Base'),('_MainTex','Base'),('_MetallicGlossMap','MetalSmooth'),('_BumpMap','Normal'),('_EmissionMap','Emit')]}
 for prop,g in idx.items():
  mat=re.sub('(- '+prop+':\\s+m_Texture: )\\{[^}]+\\}',lambda q:q[1]+'{fileID: 2800000, guid: '+g+', type: 3}',mat)
 mat=re.sub(r'm_Scale: \{[^}]*\}','m_Scale: {x: 1, y: 1}',mat);mat=re.sub(r'm_Offset: \{[^}]*\}','m_Offset: {x: 0, y: 0}',mat)
 for name in ('_BaseColor','_Color','_EmissionColor'):
  mat=re.sub('(- '+name+': )\\{[^}]*\\}',lambda q:q[1]+'{r: 1, g: 1, b: 1, a: 1}',mat)
 mat=mat.replace('_Smoothness: 0.43','_Smoothness: 1').replace('_Metallic: 0.88','_Metallic: 1').replace('_GlossMapScale: 0','_GlossMapScale: 1')
 meta(NM+'.mat',(proto/'Q7_BrushedAlloy.mat.meta').read_text());(O/(NM+'.mat')).write_text(mat,encoding='utf8')
 src=(proto/'AtriumClinicScanner.fbx.meta').read_text()
 for mid in ids:
  g=GUID(NM+'.mat')
  rt='  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: '+NM+'\n    second: {fileID: 2100000, guid: '+g+', type: 2}\n'
  met=re.sub(r'  externalObjects:.*?(?=  materials:)',rt,src,flags=re.S);met=met.replace('generateSecondaryUV: 1','generateSecondaryUV: 0')
  meta(mid+'.fbx',met)
def make_mat():
 mat=bpy.data.materials.get(NM)
 if mat and mat.use_nodes:
  for node in mat.node_tree.nodes:
   if node.type=='TEX_IMAGE' and node.image:node.image.reload()
  return mat
 mat=bpy.data.materials.new(NM);mat.use_nodes=True;nt=mat.node_tree;bs=nt.nodes.get('Principled BSDF');con=nt.links.new
 def tex(n,non=False):
  img=bpy.data.images.load(str(O/('FIN_'+n+'.png')),check_existing=False)
  if non:img.colorspace_settings.name='Non-Color'
  if n=='MetalSmooth':img.alpha_mode='CHANNEL_PACKED'
  node=nt.nodes.new('ShaderNodeTexImage');node.image=img;return node
 con(tex('Base').outputs['Color'],bs.inputs['Base Color'])
 norm=nt.nodes.new('ShaderNodeNormalMap');con(tex('Normal',True).outputs['Color'],norm.inputs['Color']);norm.inputs['Strength'].default_value=.55;con(norm.outputs['Normal'],bs.inputs['Normal'])
 mes=tex('MetalSmooth',True);con(mes.outputs['Color'],bs.inputs['Metallic']);inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;con(mes.outputs['Alpha'],inv.inputs[1]);con(inv.outputs[0],bs.inputs['Roughness'])
 con(tex('Emit').outputs['Color'],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=1.6
 return mat
def setup_render(sc,obs):
 world=bpy.data.worlds.new('FIN_StudioWorld');world.use_nodes=True;bg=world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.105,.135,.17,1);bg.inputs[1].default_value=.55;sc.world=world
 sc.render.engine='CYCLES';sc.cycles.samples=16;sc.cycles.use_denoising=True
 sc.render.resolution_x=1440;sc.render.resolution_y=1104;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG'
 dr=Vector((.37,-1,.49)).normalized();right=Vector((1,.37,0)).normalized();up=dr.cross(right).normalized()
 cd=bpy.data.cameras.new('FIN_AssetPortrait');cam=bpy.data.objects.new('FIN_PreviewCamera',cd);sc.collection.objects.link(cam);cam.location=dr*18;cam.rotation_euler=(-dr).to_track_quat('-Z','Y').to_euler();cd.type='ORTHO';cd.ortho_scale=9.4;sc.camera=cam
 for i,obj in enumerate(obs):
  xs=[Vector(c) for c in obj.bound_box];mx=(min(v.dot(right) for v in xs)+max(v.dot(right) for v in xs))*.5;mz=(min(v.dot(up) for v in xs)+max(v.dot(up) for v in xs))*.5
  obj.location=right*((i%3-1)*3.1-mx)+up*((1-i//3)*2.34-mz)
 def area(name,col,p,pwr,size):
  ld=bpy.data.lights.new('FIN_'+name,'AREA');ld.color=col;ld.energy=pwr;ld.shape='DISK';ld.size=size
  ob=bpy.data.objects.new('FIN_'+name,ld);sc.collection.objects.link(ob);ob.location=p;ob.rotation_euler=(-Vector(p)).to_track_quat('-Z','Y').to_euler()
 area('Overcast',(.83,.90,1),(2,-5,7),1200,7);area('ServiceSodium',(1,.64,.34),(-6,-4,4),620,5);area('WetEdge',(.28,.65,.76),(4,5,6),1400,4)
 sc.render.filepath=str(S/'FIN_09_review.png')
def run():
 funcs=[cradle,desk,cart,reel,hvac,parapet,beacon,ceramic,junction]
 w=bpy.context.window;old=w.scene;sc=bpy.data.scenes.new('FIN_AssemblyReview');w.scene=sc;obs=[]
 try:
  textures();gs=[f() for f in funcs];import runpy;extra=runpy.run_path(str(S/'detail_pass.py'))['detail']
  for g in gs:extra(globals(),g)
  setup([g.id for g in gs]);mat=make_mat()
  for g in gs:
   obj=g.finish(sc,mat);obs.append(obj)
  w.view_layer.update();report=[]
  for ob in obs:
   for q in obs:q.select_set(False)
   ob.select_set(True);w.view_layer.objects.active=ob;bpy.ops.export_scene.fbx(filepath=str(O/(ob.name+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
   report.append(dict(name=ob.name,tris=len(ob.data.loop_triangles),vertices=len(ob.data.vertices),dimensions_xyz=[round(k,3) for k in ob.dimensions],fbx_bytes=(O/(ob.name+'.fbx')).stat().st_size,material=mat.name))
  (S/'FIN_09_manifest.json').write_text(json.dumps(report,indent=2));setup_render(sc,obs)
  bpy.data.libraries.write(str(S/'FIN_ServiceKit.blend'),{sc},path_remap='RELATIVE_ALL',compress=True)
  bpy.ops.render.render(write_still=True,scene=sc.name)
  print('FINALE_09_OK',len(obs),sum(q['tris'] for q in report))
 finally:
  w.scene=old
  # Only unlink the private collection/scene's owned objects after the render/library export.
  for obj in list(sc.objects):bpy.data.objects.remove(obj,do_unlink=True)
  bpy.data.scenes.remove(sc)
if __name__=='__main__':
 try:run()
 except Exception:
  (S/'FIN_error.txt').write_text(traceback.format_exc());raise

