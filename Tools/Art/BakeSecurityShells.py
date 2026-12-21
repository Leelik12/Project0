"""Bake K04 & Ghost rigid-joint meshes in Unity metres (+Y up/+Z face).
Run from project root with Blender's bundled Python (numpy, OpenImageIO). No Blender scene or gameplay changes.
"""
from pathlib import Path
import math, struct, hashlib, random
import numpy as np
import OpenImageIO as oi
D=Path('Assets/_Project/Resources/SecurityShells')
M=Path('Assets/_Project/Resources/K04Materials')
D.mkdir(parents=True,exist_ok=True)
P,N=math.pi,256
def read(n):
 i=oi.ImageInput.open(str(M/(n+'.png'))); a=i.read_image(format=oi.UINT8);i.close();return a[np.ix_(np.arange(N)*a.shape[0]//N,np.arange(N)*a.shape[1]//N)].astype(float)
def save(p,a):
 a=np.ascontiguousarray(np.uint8(np.clip(a,0,255)));o=oi.ImageOutput.create(str(p));o.open(str(p),oi.ImageSpec(a.shape[1],a.shape[0],a.shape[2],oi.UINT8));o.write_image(a);o.close()
def tex():
 gun=read('Gunmetal')[:,:,:3];nickel=read('Nickel')[:,:,:3];rust=read('Oxide')[:,:,:3];wear=read('WearMetalSmooth');normal=read('WearNormal')
 Y,X=np.mgrid[:N,:N];r=np.random.default_rng(42);gr=r.normal(0,1,(N,N));scratch=(np.mod(1.7*X+.32*Y,61)<.9)&(np.sin(Y/31+X/60)>.75)
 titles={'0':["111","101","101","101","111"],'4':["101","101","111","001","001"],'K':["101","110","100","110","101"],'-':["000","000","111","000","000"]}
 atlas=np.zeros((N*2,N*4,3));orm=np.zeros((N*2,N*4,4));norm=np.zeros_like(atlas)
 for k,(base,mat,sm,tint) in enumerate([(gun,150,117,[42,70,69]),(nickel,205,177,[139,149,150]),(gun,30,71,[32,38,41]),(nickel,164,144,[153,110,59]),(rust,85,91,[106,43,32]),(gun,8,66,[37,34,32]),(nickel,75,102,[181,179,156]),(gun,96,116,[51,58,54])]):
  val=base.mean(2);sd=max(5,val.std());detail=np.clip((val-val.mean())/sd,-3,3)
  a=np.zeros((N,N,3))+tint+detail[:,:,None]*([5,12,4,10,9,3,7,5][k])
  if k in (0,1,3,4,6):a+=gr[:,:,None]*1.3+scratch[:,:,None]*14
  if k in (2,5):a+=(np.sin((X+Y)*1.5)*np.sin((X-Y)*1.5))[:,:,None]*3.5
  if k==1:a+=(np.sin(Y*2.7+.05*np.sin(X/20)))[:,:,None]*2.7
  if k==7:
   for n,letter in enumerate("K-04"):
    for y,row in enumerate(titles[letter]):
     for x,on in enumerate(row):
      if on=='1':a[69+y*19:87+y*19,15+n*57+x*14:28+n*57+x*14]=[185,193,172]
   for j in range(14):a[179:185,17+j*15:23+j*15]=[164,142,88]
   a[48:52,15:240]=[148,131,84];a[202:207,15:240]=[148,131,84]
  sy=slice((1-k//4)*N,(2-k//4)*N);sx=slice(k%4*N,(k%4+1)*N);atlas[sy,sx]=a
  orm[sy,sx,0]=mat+detail*(6 if mat>50 else 2);orm[sy,sx,1]=255;orm[sy,sx,3]=sm+np.clip((wear[:,:,-1]-wear[:,:,-1].mean())*.3,-26,24)
  norm[sy,sx]=normal[:,:,:3]
 save(D/'Enamel.png',atlas);save(D/'SatinMetal.png',orm);save(D/'SurfaceNormal.png',norm)
 for new,src in [('Enamel','Gunmetal'),('SatinMetal','WearMetalSmooth'),('SurfaceNormal','WearNormal')]:
  path=D/(new+'.png.meta')
  if not path.exists():
   import re
   data=(M/(src+'.png.meta')).read_text();data=re.sub('guid: [0-9a-f]{32}','guid: '+hashlib.md5(('SecurityShells/'+new).encode()).hexdigest(),data);data=data.replace('maxTextureSize: 512','maxTextureSize: 1024')
   path.write_text(data)
tex()
SKIN,CHROME,CARBON,BRASS,OXIDE,RUBBER,IVORY,PRINT=range(8)
parts={}; V=[];T=[];UV=[];detail=True
def begin(k):
 global V,T,UV
 V=[];T=[];UV=[];parts[k]=(V,T,UV)
def v(p,u,v,k):
 ix=len(V);V.append(p);UV.append((((k%4)+.036+u*.928)/4,((k//4)+.036+v*.928)/2));return ix
def quad(a,b,c,d):T.extend([(a,b,c),(a,c,d)])
def unit(v):
 n=np.linalg.norm(v);return np.array(v)/max(n,.0000001)
def transform(r):
 x,y,z=np.radians(r)
 Rx=np.array([[1,0,0],[0,np.cos(x),-np.sin(x)],[0,np.sin(x),np.cos(x)]])
 Ry=np.array([[np.cos(y),0,np.sin(y)],[0,1,0],[-np.sin(y),0,np.cos(y)]])
 Rz=np.array([[np.cos(z),-np.sin(z),0],[np.sin(z),np.cos(z),0],[0,0,1]])
 return Rz@Ry@Rx
def loft(c,rows,k,n=24,sq=.87,rot=(0,0,0)):
 """Turn rings with axial offsets, superellipses and independently swept profiles."""
 n=max(6,n if detail else n//2);Q=transform(rot);c=np.array(c);base=len(V)
 for j,row in enumerate(rows):
  y,rx,rz,*offs=row;cx,cz=(offs+[0,0])[:2]
  for i in range(n+1):
   s=math.sin(2*P*i/n);z=math.cos(2*P*i/n)
   p=Q@np.array([cx+rx*math.copysign(abs(s)**sq,s),y,cz+rz*math.copysign(abs(z)**sq,z)])+c
   v(p,i/n,j/(len(rows)-1),k)
   if i<n and j<len(rows)-1:
    a=base+j*(n+1)+i;quad(a,a+1,a+n+2,a+n+1)
 # Separate caps with appropriate flat normals.
 for j in (0,len(rows)-1):
  y,rx,rz,*offs=rows[j];cx,cz=(offs+[0,0])[:2];mid=v(Q@np.array([cx,y,cz])+c,.5,.5,k);edge=[]
  for i in range(n):
   p=V[base+j*(n+1)+i];edge.append(v(p,.5+.48*math.sin(2*P*i/n),.5+.48*math.cos(2*P*i/n),k))
  for i in range(n):
   a,b=edge[i],edge[(i+1)%n];T.append((mid,a,b) if j==len(rows)-1 else (mid,b,a))
def shell(c,sz,k,n=24,sq=.78,rot=(0,0,0)):
 x,y,z=np.array(sz)*.5
 loft(c,[(-y,x*.62,z*.68),(-y*.82,x*.92,z*.93),(-y*.48,x,z),(y*.46,x*.98,z*.99),(y*.82,x*.90,z*.88),(y,x*.62,z*.64)],k,n,sq,rot)
def rod(points,rr,k,n=10):
 pts=np.array(points);n=max(6,n if detail else n//2)
 ref=np.array([0,0,1]);base=len(V)
 for j,p in enumerate(pts):
  f=unit(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]);ref=unit(ref-f*np.dot(ref,f)) if abs(np.dot(ref,f))<.96 else unit(np.cross(f,[0,1,0]) if abs(f[1])<.95 else np.cross(f,[1,0,0]))
  side=unit(np.cross(f,ref));r=rr if isinstance(rr,(int,float)) else rr[j]
  for i in range(n+1):
   a=2*P*i/n;v(p+r*(math.cos(a)*ref+math.sin(a)*side),i/n,j/(len(pts)-1),k)
   if i<n and j<len(pts)-1:
    off=base+j*(n+1)+i;quad(off,off+1,off+n+2,off+n+1)
def donut(c,rad,r,k,axis='z',n=32):
 s=np.array([c+np.array((rad*math.cos(a),rad*math.sin(a),0) if axis=='z' else ((rad*math.cos(a),0,rad*math.sin(a)) if axis=='y' else (0,rad*math.cos(a),rad*math.sin(a)))) for a in np.linspace(0,2*P,n+1)])
 rod(s,r,k,8)
def oval(c,rad,h,k,axis='z',n=26):
 shell(c,(rad*2,h,rad*2),k,n,1, (90 if axis=='z' else 0,0,90 if axis=='x' else 0))
def bolts(c,rad,z,n=6):
 if not detail:return
 for a in np.linspace(.2,2*P+.2,n,endpoint=False):oval((c[0]+math.cos(a)*rad,c[1]+math.sin(a)*rad,z),.008,.007,CHROME,'z',6)
def label(c,w,h):
 x,y,z=c
 a=v((x-w/2,y-h/2,z),0,0,PRINT);b=v((x+w/2,y-h/2,z),1,0,PRINT);d=v((x-w/2,y+h/2,z),0,1,PRINT);cc=v((x+w/2,y+h/2,z),1,1,PRINT);quad(a,b,cc,d)
_surf=None
def scanshape():
 global _surf
 xyz=np.array(V);t=np.array(T);tri=xyz[t];p,q,r=tri[:,0],tri[:,1],tri[:,2];ab=q-p;ac=r-p;den=ab[:,0]*ac[:,1]-ab[:,1]*ac[:,0];f=den>1e-8
 _surf=(p[f],ab[f],ac[f],den[f])
def conform(p,pad):
 if _surf is None:return p
 a,b,c,d=_surf;x,y,z=p;dx=x-a[:,0];dy=y-a[:,1]
 u=(dx*c[:,1]-dy*c[:,0])/d;v=(dy*b[:,0]-dx*b[:,1])/d
 good=(u>=0)&(v>=0)&(u+v<=1)
 if not np.any(good):return p
 nz=(a[:,2]+u*b[:,2]+v*c[:,2])[good].max()
 if abs(nz-z)>.064:return p
 return np.array([x,y,max(nz+pad,min(z,nz+.012+pad))])
def panel(points,k,edge=CHROME,lift=.006):
 """Local surface projection conforms stamped inserts to the convex torso and face shells."""
 ps=np.array(points);c=ps.mean(0);nn=unit(np.cross(ps[1]-ps[0],ps[2]-ps[0]))
 if nn[2]<0: ps=ps[::-1];nn=-nn
 ax=unit(ps[1]-ps[0]);ay=unit(np.cross(nn,ax))
 # Break the polygon perimeter at midpoints so the gasket follows the curvature at the edges too.
 ps=np.array([p for i,a in enumerate(ps) for p in (a,(a+ps[(i+1)%len(ps)])*.5)])
 c=ps.mean(0);u=(ps-c)@ax;vv=(ps-c)@ay
 u=(u-u.min())/max(u.max()-u.min(),1e-8);vv=(vv-vv.min())/max(vv.max()-vv.min(),1e-8)
 inner=c+(ps-c)*.94;bottom=[conform(p,.002) for p in ps];top=[conform(p,.002+lift) for p in inner]
 bot=[v(p,i/len(ps),.1,edge) for i,p in enumerate(bottom)];ip=[v(p,i/len(ps),.9,edge) for i,p in enumerate(top)]
 for i in range(len(ps)):
  j=(i+1)%len(ps);quad(bot[i],bot[j],ip[j],ip[i])
 prev=None
 for scale in [1.0,.62,.27]:
  ids=[v(conform(c+(p-c)*scale,.002+lift),.5+(u[i]-.5)*scale,.5+(vv[i]-.5)*scale,k) for i,p in enumerate(inner)]
  if prev:
   for i in range(len(ids)):
    j=(i+1)%len(ids);quad(prev[i],prev[j],ids[j],ids[i])
  prev=ids
 mid=v(conform(c,.002+lift),.5,.5,k)
 for i in range(len(prev)):T.append((prev[i],prev[(i+1)%len(prev)],mid))
def frontDetail(s):
 def P(x,y,z):return (s*x,y,z)
 panel([P(.085,1.595,.2),P(.236,1.659,.170),P(.337,1.613,.167),P(.353,1.577,.186),P(.273,1.523,.222),P(.141,1.496,.249)], IVORY if s<0 else SKIN,CHROME)
 panel([P(.106,1.433,.236),P(.206,1.475,.254),P(.292,1.468,.237),P(.326,1.44,.21),P(.302,1.358,.204),P(.186,1.316,.234),P(.132,1.329,.246)],SKIN,CARBON)
 for j in range(3 if detail else 2):
  y=1.414-j*.022
  rod([P(.164,y,.254),P(.205,y+.019,.255),P(.263,y+.027,.241)],.0048 if detail else .006,CARBON,6)
 for x,y,z in [(.134,1.564,.228),(.296,1.593,.203),(.150,1.438,.251),(.284,1.398,.229)]:
  oval(P(x,y,z),.0095,.009,BRASS,'z',8)
 for j in range(3):
  y=1.16-j*.055
  rod([P(.143,y,.181),P(.197,y+.017,.130),P(.224,y+.025,.053),P(.199,y+.009,-.05)],[.017,.02,.018,.013],CHROME,12)
 # raised protective collar silhouettes behind the ears
 panel([P(.238,1.67,-.104),P(.179,1.849,-.113),P(.121,1.892,-.128),P(.14,1.708,-.048)],CARBON,CHROME,.009)
def maskDetail():
 panel([(-.128,.128,.145),(-.088,.170,.128),(.05,.178,.117),(.121,.13,.138),(.121,.099,.149),(-.074,.095,.173)],SKIN,CARBON)
 for j in range(3):
  rod([(-.103+j*.021,.103,.163),(-.082+j*.024,.144,.146),(-.046+j*.026,.167,.134)],.0045,CHROME,7)
 for s in [-1,1]:
  panel([(s*.11,-.021,.18),(s*.148,-.032,.137),(s*.137,-.09,.139),(s*.083,-.148,.163),(s*.073,-.112,.185)],CARBON,CHROME)
  for j in range(2):oval((s*(.113-.029*j),-.054-j*.04,.179),.007,.008,BRASS,'z',7)
def armDetail(s):
 def P(x,y,z):return (s*x,y,z)
 panel([P(-.035,.035,.177),P(.046,.060,.198),P(.161,.008,.155),P(.175,-.082,.159),P(.091,-.118,.202),P(-.018,-.115,.199)],IVORY if s<0 else SKIN,CARBON)
 # Broad amber traffic stripes: worn identification markings not a flat tint.
 for j in range(2):
  x=.063+j*.043
  panel([P(x,.027,.206),P(x+.022,.017,.201),P(x-.014,-.073,.210),P(x-.034,-.069,.212)],OXIDE,BRASS,.001)
 for i in range(3):
  y=-.52-i*.046
  panel([P(.018,y+.022,.134),P(.083,y+.030,.143),P(.131,y-.003,.124),P(.09,y-.024,.149),P(.026,y-.014,.145)],CHROME if i==0 else SKIN,CARBON)
 oval(P(.145,-.399,.025),.051,.023,BRASS,'x',22)
 if detail:
  for j in range(3):oval(P(.029+j*.046,-.093,.204),.0075,.009,CHROME,'z',8)
def legDetail(s):
 def P(x,y,z):return (s*x,y,z)
 panel([P(-.052,-.066,.15),P(.065,-.047,.139),P(.113,-.092,.106),P(.071,-.214,.141),P(.003,-.244,.150),P(-.059,-.190,.147)],SKIN,CHROME)
 for i in range(2):
  rod([P(-.019,-.108-i*.044,.16),P(.045,-.092-i*.042,.160),P(.078,-.098-i*.042,.147)],.005,CARBON,6)
 for i in range(3):
  y=-.456-i*.049
  panel([P(-.044,y,.121),P(.035,y+.021,.135),P(.094,y+.008,.107),P(.082,y-.021,.118),P(.016,y-.04,.135),P(-.049,y-.023,.123)],SKIN if i else CHROME,CARBON)
 for y in [-.093,-.206,-.367,-.503]:oval(P(.077,y,.135),.008,.009,BRASS,'z',8)
def ghostDetail():
 for s in [-1,1]:
  panel([(s*.047,.142,.118),(s*.094,.140,.172),(s*.203,.089,.21),(s*.229,.041,.19),(s*.175,.041,.242),(s*.107,.086,.221)],IVORY,CHROME)
  for j in range(3):rod([(s*(.098+j*.021),.112,.181),(s*(.118+j*.021),.079,.226),(s*(.130+j*.021),.056,.233)],.0046,CARBON,7)
 for j in range(4):rod([(-.105,.149+j*.006,-.089+j*.038),(0,.207-j*.006,-.09+j*.038),(.105,.149+j*.006,-.089+j*.038)],.009,CHROME,8)
def wingDetail(s):
 for j in range(3):
  x=s*(-.074+j*.068)
  panel([(x-.015,.035,.200),(x+.018,.027,.207),(x+.030,.045,.099),(x-.016,.057,.089)],CHROME,SKIN)
def torso(k):
 begin(k)
 # tapered hanging armour around a sprung thoracic column
 loft((0,0,0),[(.77,.16,.12,0,-.04),(.865,.29,.17,0,-.045),(.98,.30,.19), (1.13,.205,.152),(1.29,.226,.159), (1.46,.337,.191), (1.62,.39,.2,0,-.045),(1.7,.32,.166,0,-.045),(1.76,.18,.13,0,-.035)],CARBON,36)
 for i in range(5 if detail else 3):
  y=.955+i*.052;shell((0,y,.098),(.40-i*.017,.080,.16),RUBBER,20,.75)
 shell((0,.93,.107),(.34,.18,.23),SKIN,32,.73,(-8,0,0))
 for s in [-1,1]:
  loft((s*.19,0,0),[(1.18,.047,.044,-s*.041,.105),(1.24,.104,.091,-s*.026,.126),(1.36,.137,.121,0,.115),(1.49,.18,.127,s*.038,.089),(1.61,.166,.126,s*.04,.07),(1.68,.125,.095,s*.022,.033)],SKIN,32,.76,(0,0,0))
  # High gorget sweeps from sternum over the clavicles.
  rod([(s*.035,1.43,.245),(s*.155,1.50,.24),(s*.305,1.57,.196),(s*.385,1.633,.093),(s*.408,1.658,-.01)], [.025,.027,.03,.032,.026],CHROME,12)
  rod([(s*.09,1.30,.218),(s*.20,1.33,.217),(s*.316,1.41,.181)],.011,BRASS,8)
  shell((s*.338,1.58,-.11),(.22,.37,.31),SKIN,30,.8,(-12,0,s*-17))
  # Neck harness and spine hoses
  for i in range(2 if detail else 1):
   rod([(s*(.14+i*.03),1.81,-.05),(s*(.21+i*.032),1.76,-.09),(s*(.245+i*.032),1.61,-.23),(s*(.223+i*.032),1.41,-.22),(s*(.163+i*.027),1.16,-.16)],.018 if not i else .013,RUBBER if not i else BRASS)
  shell((s*.22,1.48,-.17),(.21,.56,.14),CHROME,24,.82,(4,0,s*12))
  if detail:
   for j in range(4):shell((s*.268,1.615-j*.043,-.232),(.12,.012,.024),CARBON,12,.8,(0,0,s*11))
  shell((s*.257,.91,-.025),(.132,.323,.32),SKIN,24,.73,(5,s*6,s*10))
  for j in range(2):
   oval((s*(.234+j*.063),1.57,.216-j*.011),.012,.012,CHROME,'z',8)
 shell((0,1.315,.17),(.193,.24,.135),CARBON,26)
 oval((0,1.33,.252),.095,.055,BRASS)
 donut(np.array([0,1.33,.287]),.074,.009,CHROME)
 bolts((0,1.33),.087,.284)
 if detail:
  shell((-.225,1.46,.227),(.103,.057,.032),BRASS,16,.48)
  label((-.225,1.46,.245),.088,.041)
 # rear backplane of ribbing with dark negative gaps
 for j in range(5 if detail else 3):
  shell((0,1.60-j*.108,-.203+j*.008),(.255-j*.012,.082,.135),SKIN if j%2==0 else CHROME,22,.64)
 loft((0,0,0),[(1.70,.102,.103),(1.74,.116,.107),(1.89,.089,.092),(1.95,.087,.078)],RUBBER,24)
 for y in [1.764,1.805,1.844]:oval((0,y,0),.105,.018,CHROME,'y',22)
 scanshape()
 for s in [-1,1]:frontDetail(s)
def face(k):
 begin(k)
 # teardrop helmet with brow lip, a narrow optical aperture and vented lower mask.
 loft((0,0,0),[(-.186,.071,.078,0,.036),(-.137,.113,.126,0,.021),(-.051,.15,.149,0,.015),(.025,.163,.174),(.115,.16,.167,0,-.018),(.180,.125,.140,0,-.030),(.213,.064,.087,0,-.035)],SKIN,36,.83)
 loft((0,0,0),[(-.151,.048,.045,0,.150),(-.105,.09,.061,0,.14),(-.031,.126,.055,0,.141),(.034,.143,.044,0,.129)],CARBON,24,.70)
 shell((-.045,.044,.127),(.246,.102,.115),CHROME,30,.85,(0,2,-11))
 shell((.052,.038,.157),(.128,.073,.083),CARBON,24)
 oval((.063,.040,.205),.043,.019,BRASS,'z');donut(np.array([.063,.040,.218]),.035,.007,CHROME)
 for s in [-1,1]:
  shell((s*.118,-.056,.109),(.07,.17,.095),IVORY,24,.75,(15,s*19,s*-18))
  oval((s*.153,.008,-.020),.072,.048,CHROME,'x');oval((s*.179,.009,-.021),.053,.011,CARBON,'x')
  if detail:
   for j in range(4):rod([(s*(.036+j*.014),-.106,.201),(s*(.048+j*.013),-.073,.201),(s*(.057+j*.014),-.049,.184)],.0045,CHROME,6)
  rod([(s*.164,-.016,-.047),(s*.171,-.116,-.07),(s*.13,-.195,-.081),(s*.088,-.21,-.07)],.014,RUBBER,10)
 shell((-.08,.075,.144),(.07,.026,.067),OXIDE,16)
 scanshape()
 maskDetail()
def arm(k,s):
 begin(k)
 oval((s*.009,0,0),.148,.244,CARBON,'x');oval((s*.09,-.02,-.02),.137,.152,CHROME,'x')
 # asymmetrical pauldron shell and enamel marker
 loft((s*.052,0,0),[(-.19,.084,.135,s*.032,-.01),(-.141,.135,.19,s*.024,0),(-.054,.151,.208,0,0),(.049,.139,.176,-s*.01,-.014),(.102,.078,.115,-s*.016,-.029)],IVORY if s<0 else SKIN,32)
 for j in range(2):shell((s*(.114+j*.015),-.12+j*.077,.04),(.08,.071,.27),CHROME if j==0 else OXIDE,24,.79,(0,0,-s*19))
 rod([(s*.023,-.11,-.01),(s*.041,-.337,-.031),(s*.059,-.415,-.045)],[.085,.087,.052],CARBON,20)
 rod([(s*.079,-.18,.068),(s*.105,-.276,.066),(s*.087,-.366,.05)],.021,CHROME,12)
 oval((s*.065,-.405,-.036),.087,.177,CHROME,'x')
 loft((s*.069,0,0),[(-.703,.06,.062,0,.066),(-.632,.09,.094,0,.031),(-.52,.111,.117,0,.017),(-.440,.106,.095,0,-.009),(-.41,.059,.059,0,-.02)],SKIN,28)
 shell((s*.116,-.54,.065),(.094,.207,.118),CHROME,24,.7,(9,0,s*9))
 rod([(s*.033,-.44,-.093),(s*.005,-.51,-.103),(s*.014,-.63,-.044),(s*.054,-.704,-.004)],.015,BRASS,10)
 oval((s*.068,-.705,.055),.069,.052,CARBON,'y',18)
 shell((s*.063,-.783,.085),(.141,.151,.094),CARBON,24)
 for j in range(4):
  x=s*(.008+j*.034);length=[.095,.114,.104,.079][j]
  rod([(x,-.816,.10),(x,-.854,.126),(x,-.816-length,.145),(x,-.832-length*.75,.167)],[.016,.016,.012,.007],CHROME,10)
 rod([(s*.003,-.754,.09),(-s*.026,-.793,.122),(-s*.035,-.813,.146)],[.019,.016,.011],SKIN,10)
 scanshape()
 armDetail(s)
def leg(k,s):
 begin(k)
 # Dark flexible inner thigh, removable clamshell and an exposed eccentric pivot
 rod([(0,0,0),(s*.011,-.14,-.024),(s*.022,-.34,.009)],[.109,.117,.07],CARBON,24)
 loft((0,0,0),[(-.30,.057,.082,s*.024,.045),(-.246,.092,.098,s*.018,.047),(-.14,.11,.115,s*.018,.046),(-.046,.125,.119,0,.033),(.015,.089,.076,0,.019)],SKIN,28)
 rod([(s*.075,-.05,-.078),(s*.108,-.16,-.086),(s*.087,-.29,-.056)],.021,CHROME,12)
 oval((s*.016,-.345,.01),.089,.202,CHROME,'x')
 shell((s*.012,-.339,.106),(.188,.169,.103),IVORY,26,.76,(-5,0,-s*9))
 loft((s*.015,0,0),[(-.70,.051,.056,0,-.016),(-.64,.073,.073,0,-.026),(-.53,.1,.09,0,-.024),(-.423,.105,.099,0,-.012),(-.388,.074,.057,0,.004)],CARBON,26)
 shell((s*.028,-.502,.076),(.149,.238,.082),SKIN,26,.63,(3,0,-s*5))
 rod([(-s*.038,-.419,-.091),(-s*.049,-.555,-.088),(-s*.012,-.689,-.064)],.016,CHROME,10)
 shell((0,-.745,.03),(.194,.098,.292),CARBON,26,.71)
 shell((0,-.776,.099),(.21,.107,.367),RUBBER,26,.68,(-3,0,0))
 shell((0,-.739,.168),(.205,.088,.213),SKIN,26,.72,(8,0,-s*3))
 if detail:
  for j in range(4):shell((0,-.805,.215-j*.084),(.203,.032,.027),CARBON,12,.66)
 scanshape()
 legDetail(s)
def ghost(k):
 begin(k)
 loft((0,0,0),[(-.180,.108,.13,0,.016),(-.118,.197,.184,0,.019),(-.050,.24,.235,0,-.013),(.021,.259,.271,0,-.034),(.111,.207,.245,0,-.049),(.176,.122,.177,0,-.059),(.199,.06,.089,0,-.071)],SKIN,36,.84)
 # Ceramic, curved split brow, amber service band and panoptic lens assembly.
 for s in [-1,1]:
  shell((s*.156,.059,.126),(.182,.138,.235),IVORY,26,.82,(16,s*18,s*-15))
  rod([(s*.217,.035,.16),(s*.194,.093,.069),(s*.151,.141,-.026),(s*.11,.145,-.143)],.010,CHROME,10)
  shell((s*.127,-.11,-.088),(.12,.1,.18),CARBON,22)
  for j in range(3 if detail else 1):
   rod([(s*(.08+j*.026),-.16,-.139),(s*(.115+j*.027),-.181,-.22),(s*(.153+j*.020),-.108,-.260)],.008,RUBBER,8)
 oval((0,-.025,.244),.14,.096,CARBON,'z',32);oval((0,-.025,.298),.123,.041,BRASS,'z',32)
 donut(np.array([0,-.025,.319]),.105,.012,CHROME);bolts((0,-.025),.123,.322,8)
 oval((0,-.025,.322),.097,.032,CARBON,'z',32)
 shell((0,.110,-.244),(.214,.087,.142),OXIDE,26)
 scanshape()
 ghostDetail()
def wing(k,s):
 begin(k)
 rod([(s*-.24,0,.05),(s*-.14,-.025,.013),(s*.006,0,-.012)],[.057,.042,.063],CHROME,14)
 # crescent sonogram vanes: open black slots with stepped overlapping ceramic edges.
 shell((0,.004,.0),(.325,.083,.466),CARBON,30,.79,(0,s*18,s*8))
 for j in range(4):
  x=s*(-.075+j*.057);z=-.029-j*.016
  loft((x,.023,z),[(-.033,.025,.121,0,-.023),(-.012,.041,.199,0,0),(.016,.038,.219,0,.014),(.036,.024,.180,0,.001)],SKIN if j!=2 else IVORY,22,.85,(j*2,s*(17+j*4),s*6))
 rod([(s*-.12,-.033,-.11),(s*-.054,-.054,-.212),(s*.056,-.030,-.228),(s*.140,.007,-.161)],.012,BRASS,10)
 oval((s*.093,.038,-.12),.046,.023,CHROME,'y',20)
 if detail:
  for i in range(3):oval((s*(-.06+i*.058),.064,.09-i*.021),.009,.008,BRASS,'y',8)
 scanshape()
 wingDetail(s)
def export():
 for lod in (0,1):
  global detail
  detail=not lod
  tor=':'+str(lod)
  torso('KBody'+tor);face('KHead'+tor)
  for s,l in [(-1,'L'),(1,'R')]:
   arm('KArm'+l+tor,s);leg('KLeg'+l+tor,s);wing('GWing'+l+tor,s)
  ghost('GBody'+tor)
 with (D/'Shells.bytes').open('wb') as f:
  f.write(b'SCK2'+struct.pack('<i',len(parts)))
  for name,(verts,tris,uv) in parts.items():
   V=np.array(verts);T=np.asarray(tris,np.uint32);U=np.array(uv);N=np.zeros_like(V)
   fn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])
   for i in range(3):np.add.at(N,T[:,i],fn)
   N/=np.maximum(np.linalg.norm(N,axis=1)[:,None],1e-10)
   name=name.encode();f.write(bytes([len(name)])+name);f.write(struct.pack('<ii',len(V),len(T)*3))
   f.write(np.column_stack([V,N,U]).astype('<f4').tobytes());f.write(T.astype('<H').tobytes())
   print(name.decode(),len(V),len(T))
export()

