# Rebuild with Blender 5.x -b --python ArtSource/Operator/build_operator.py
# Assets authored in metres; xyz in this script follows Unity floor convention.
import bpy, sys, os, math, struct, zlib, binascii, uuid, re
from math import sin,cos,pi
from pathlib import Path
import numpy as np
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/_Project/Resources/ChromePlayer'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'ProjectZero/Operator/'+s).hex
tile=512;W=tile*4
# Each swatch is derived from existing scanned fabric/metal or purpose-authored microstructure.
surfs=[('oilskin',(43,77,76),14,109),('jacket fold',(32,52,55),8,95),('trousers',(58,62,59),6,78),('rubber',(32,35,36),0,100),('weave',(56,53,45),2,66),('nickel',(149,157,154),220,170),('black alloy',(66,72,76),190,155),('tangerine',(220,104,39),25,116),('ceramic',(175,174,157),36,146),('visor',(48,83,98),184,227),('lamp',(71,219,192),106,202),('piping',(113,119,100),66,120),('boot leather',(56,47,44),3,86),('yellow woven',(183,162,100),16,90),('patch',(214,212,182),5,90),('mask',(69,78,79),65,128)]
base=np.zeros((W,W,3),dtype=np.uint8);normal=np.zeros_like(base);mask=np.zeros((W,W,4),dtype=np.uint8)
rng=np.random.default_rng(81499);y,x=np.mgrid[0:tile,0:tile]
def ref(name):
 f=ROOT/'Assets/_Project/Art/CyberStreet'/name
 if not f.is_file():return np.ones((tile,tile))*.5
 im=bpy.data.images.load(str(f));im.scale(tile,tile);a=np.empty(tile*tile*4,np.float32);im.pixels.foreach_get(a);a=a.reshape(tile,tile,4)[::-1,:,:3].mean(axis=2);a=(a-a.mean())/(a.std()+1.e-6);bpy.data.images.remove(im);return a
fabric=ref('CS_MarketFabric_Base.png');metal=ref('CS_SteelPetrol_Base.png')
font={'S':['1111','1000','1111','0001','1111'],'E':['1111','1000','1110','1000','1111'],'C':['1111','1000','1000','1000','1111'],'T':['11111','00100','00100','00100','00100'],'O':['0110','1001','1001','1001','0110'],'R':['1110','1001','1110','1010','1001'],'0':['0110','1011','1101','1001','0110'],'7':['1111','0001','0010','0100','0100'],'/':['0001','0001','0010','0100','1000'],'X':['1001','1001','0110','1001','1001'],'I':['111','010','010','010','111'],'N':['1001','1101','1101','1011','1001'],'G':['1111','1000','1011','1001','1111'],'A':['0110','1001','1111','1001','1001'],'L':['100','100','100','100','111'],' ':['00']*5}
def lettering(a,s,px,py,scale,col):
 for ch in s:
  glyph=font[ch]
  for i,row in enumerate(glyph):
   for j,v in enumerate(row):
    if v=='1':a[py+i*scale:py+(i+1)*scale,px+j*scale:px+(j+1)*scale]=col
  px+=(len(glyph[0])+1)*scale
for i,(n,rgb,me,sm) in enumerate(surfs):
 cloth=i in (0,1,2,4,11,12,13,14);scan=np.roll(fabric if cloth else metal,i*31,axis=1)
 noise=rng.normal(0,1,(tile,tile));warp=np.sin(x*.047)*1.8+np.cos(y*.11)*.7
 if cloth:
  orient=np.where(((x//4+y//4)%2)==0, np.cos(y*pi/2+warp*.18), np.cos(x*pi/2+warp*.14))
  h=.8*scan+.34*orient+.13*noise
  mod=7.3*scan+2.35*orient+noise*1.25
 else:
  line=np.sin(y*2.15+np.sin(x/118.)*.4);h=.33*scan+.2*line+.19*noise;mod=2.7*scan+2.7*line+1.5*noise
  for k in range(13):
   cx,cy=rng.integers(0,tile,2);length=rng.uniform(8,50);sl=rng.uniform(-1.3,1.3)
   scratch=(abs(y-cy-(x-cx)*sl)<.7)&(abs(x-cx)<length)
   mod[scratch]+=rng.uniform(6,23);h[scratch]-=.8
 c=np.clip(np.array(rgb)[None,None,:]+mod[:,:,None],0,255).astype(np.uint8)
 if i==14:
  c[16:22,16:496]=[63,60,54];c[490:496,16:496]=[63,60,54]
  lettering(c,'SECTOR',38,48,13,(47,55,53));lettering(c,'0/7',38,151,23,(38,51,49))
  lettering(c,'SIGNAL',188,365,8,(58,63,54))
  for j in range(24,245,5):
   if j%7!=0:c[307:359,j:j+int(rng.integers(1,5))]=[39,47,46]
  for j in range(370,481,12):c[300:350,j:j+5]=[124,68,34]
 row=3-i//4;col=i%4;sy=slice(row*tile,(row+1)*tile);sx=slice(col*tile,(col+1)*tile)
 base[sy,sx]=c
 gy,gx=np.gradient(h);norm=np.stack([-gx*.24,-gy*.24,np.ones_like(h)],axis=-1);norm/=np.linalg.norm(norm,axis=-1)[:,:,None]
 normal[sy,sx]=((norm*.5+.5)*255).astype(np.uint8)
 mask[sy,sx]=np.stack([np.clip(me+noise*1.2,0,255),np.full_like(noise,255),np.zeros_like(noise),np.clip(sm+5*scan,0,255)],axis=-1).astype(np.uint8)
def savepng(file,arr):
 h,w,cc=arr.shape
 def chunk(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',binascii.crc32(t+d)&0xffffffff)
 scan=b''.join(b'\0'+v.tobytes() for v in arr)
 file.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if cc==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(scan,7))+chunk(b'IEND',b''))
src=ROOT/'Assets/_Project/Art/CyberStreet'
for suf,arr in [('Base',base),('Normal',normal),('Mask',mask)]:
 p=OUT/('Operator_'+suf+'.png');savepng(p,arr)
 mt=(src/('CS_MarketFabric_'+suf+'.png.meta')).read_text();mt=re.sub(r'guid: \w+','guid: '+uid(suf),mt,count=1);Path(str(p)+'.meta').write_text(mt)
mat=(src/'CS_MarketFabric.mat').read_text().replace('CS_MarketFabric','OperatorWeave')
for a in ['Base','Mask','Normal']:
 g=re.search(r'guid: (\w+)',(src/('CS_MarketFabric_'+a+'.png.meta')).read_text()).group(1);mat=mat.replace(g,uid(a))
mat=re.sub(r'- _BumpScale: .*','- _BumpScale: 0.7',mat)
(OUT/'OperatorWeave.mat').write_text(mat);(OUT/'OperatorWeave.mat.meta').write_text(re.sub(r'guid: \w+','guid: '+uid('mat'),(src/'CS_MarketFabric.mat.meta').read_text(),count=1))
class Part:
 def __init__(self,name,origin):
  self.name=name;self.origin=np.array(origin);self.v=[];self.f=[];self.uv=[];self.smooth=[]
 def vert(self,p):self.v.append(tuple(np.asarray(p)-self.origin));return len(self.v)-1
 def face(self,ids,uv,cell,s=True):
  self.f.append(tuple(ids));self.uv.extend([((cell%4+.026+u*.948)/4,(cell//4+.026+v*.948)/4) for u,v in uv]);self.smooth.append(s)
 def finish(self):
  mesh=bpy.data.meshes.new(self.name);v=[(x,-z,y) for x,y,z in self.v]
  mesh.from_pydata(v,[],self.f);mesh.update()
  layer=mesh.uv_layers.new(name='SurfaceAtlas');a=np.array(self.uv,np.float32);layer.data.foreach_set('uv',a.ravel())
  for i,p in enumerate(mesh.polygons):p.use_smooth=self.smooth[i]
  obj=bpy.data.objects.new(self.name,mesh);bpy.context.collection.objects.link(obj)
  x,y,z=self.origin;obj.location=(x,-z,y);obj.data.materials.append(bmat)
  return obj
parts=[];bmat=bpy.data.materials.new('OperatorWeave')
def part(name,p=(0,0,0)):
 global O
 O=Part(name,p);parts.append(O)
def loft(rings,cell,n=32,fold=0):
 # rows ascend, (x,y,z,halfWidth,halfDepth); seam hidden at spine
 L=[]
 for j,(cx,cy,cz,rx,rz) in enumerate(rings):
  r=[]
  for k in range(n):
   t=2*pi*k/n;w=1+fold*(cos(7*t+1.3*j)+.42*sin(11*t-1.6*j))
   r.append(O.vert((cx+rx*sin(t)*w,cy,cz-rz*cos(t)*w)))
  L.append(r)
 for j in range(len(L)-1):
  for k in range(n):
   h=(k+1)%n;u=k/n;v=j/(len(L)-1)
   O.face([L[j][k],L[j][h],L[j+1][h],L[j+1][k]],[(u,v),((k+1)/n,v),((k+1)/n,(j+1)/(len(L)-1)),(u,(j+1)/(len(L)-1))],cell)
 for end in (0,-1):
  ids=L[end][::-1] if end==0 else L[end]
  O.face(ids,[(.5+.45*sin(i*2*pi/n),.5+.45*cos(i*2*pi/n)) for i in range(n)],cell,False)
def pipe(points,r,cell,n=9):
 pts=[np.array(p,dtype=float) for p in points];L=[]
 for j,p in enumerate(pts):
  fwd=pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)];fwd/=max(.000001,np.linalg.norm(fwd));u=np.cross(fwd,(0,0,1)) if abs(fwd[2])<.90 else np.cross(fwd,(0,1,0));u/=max(.000001,np.linalg.norm(u));w=np.cross(fwd,u);rad=r if np.isscalar(r) else r[j]
  L.append([O.vert(p+rad*(u*cos(2*pi*k/n)+w*sin(2*pi*k/n))) for k in range(n)])
 for j in range(len(L)-1):
  for i in range(n):
   h=(i+1)%n;O.face((L[j][i],L[j][h],L[j+1][h],L[j+1][i]),[(i/n,0),((i+1)/n,0),((i+1)/n,1),(i/n,1)],cell)
 O.face(L[0][::-1],[(.5,.5)]*n,cell);O.face(L[-1],[(.5,.5)]*n,cell)
def bag(poly,cell,depth=.009,bevel=.13): 
 # 3d front outline (counterclockwise viewed from front), returned face mapped on atlas.
 a=np.asarray(poly,dtype=float);cen=a.mean(axis=0);L=[];minp=a.min(axis=0);maxp=a.max(axis=0)
 def tex(p):return ((p[0]-minp[0])/max(.001,maxp[0]-minp[0]),(p[1]-minp[1])/max(.001,maxp[1]-minp[1]))
 for scl,d in [(1-bevel,-depth), (1,-depth*.75),(1,depth*.50),(1-bevel,depth)]:
  L.append([O.vert(cen+(p-cen)*scl+[0,0,d]) for p in a])
 for j in range(3):
  for k in range(len(a)):
   h=(k+1)%len(a);O.face([L[j][k],L[j][h],L[j+1][h],L[j+1][k]],[(0,0),(1,0),(1,1),(0,1)],cell)
 O.face(L[-1],[tex(p) for p in a],cell,False)
 O.face(L[0][::-1],[tex(p) for p in a[::-1]],cell,False)
def plate(x,y,z,w,h,cell,depth=.006):
 b=min(w,h)*.18
 a=[(-w/2+b,-h/2),(w/2-b,-h/2),(w/2,-h/2+b),(w/2,h/2-b),(w/2-b,h/2),(-w/2+b,h/2),(-w/2,h/2-b),(-w/2,-h/2+b)]
 bag([(x+i,y+j,z) for i,j in a],cell,depth)
def seam(pts,thick=.0025,cell=11):pipe(pts,thick,cell,7)
def rings_simple(x,rings):return [(x,y,z,rx,rz) for y,z,rx,rz in rings]
def tube(zs,kind,r,n=10):pipe(zs,r,kind,n)
part("P_Torso",(0,1.05,0))
R=[(.908,.010,.142,.093),(.925,.007,.155,.104),(.948,.004,.161,.108),(.969,.002,.146,.099),(1.004,-.004,.145,.096),(1.03,-.003,.155,.103),(1.057,-.002,.150,.100),(1.094,-.006,.156,.114),(1.15,-.005,.161,.111),(1.215,-.009,.177,.122),(1.29,-.012,.187,.134),(1.357,-.019,.198,.130),(1.418,-.018,.216,.120),(1.459,-.017,.214,.106),(1.483,-.02,.191,.096),(1.499,-.015,.145,.087),(1.51,-.015,.078,.073)]
loft(rings_simple(0,R),0,52,.021)
# Quilted lower hem, high funnel collar, throat insert.
loft(rings_simple(0,[(.908,.01,.141,.096),(.913,.009,.15,.104),(.93,.01,.158,.110),(.945,.010,.159,.108)]),3,52,.009)
loft(rings_simple(0,[(1.475,-.025,.118,.089),(1.487,-.023,.113,.088),(1.512,-.021,.096,.082),(1.543,-.024,.088,.079),(1.555,-.023,.087,.078)]),1,40,.016)
# Front panels contoured over rib cage; broken left/right chest yoke.
for s in (-1,1):
 panel=[(.025,1.276,.125),(.123,1.273,.105),(.167,1.323,.074),(.184,1.413,.059),(.150,1.455,.066),(.068,1.465,.087),(.029,1.425,.102)]
 pass # fitted curved shoulder yokes are stitched in finishing pass
 seam([(s*.029,1.428,.110),(s*.070,1.462,.094),(s*.145,1.454,.073),(s*.179,1.418,.062)],.0024)
 # Abdominal seam, pair lower zip pockets with seam and latch.
 path=[(s*.084,.990,.094),(s*.105,1.040,.095),(s*.129,1.095,.079),(s*.147,1.148,.069)]
 seam(path,.006,3);seam([(x,y,z+.004) for x,y,z in path],.002,6)
 pipe([(s*.146,1.146,.075),(s*.144,1.125,.081),(s*.140,1.115,.083)], [.003,.004,.003],7)
 # collar to shoulder seam and back technical carry strap.
 seam([(s*.073,1.501,-.003),(s*.123,1.496,-.026),(s*.169,1.48,-.039),(s*.202,1.459,-.047)],.0033,11)
 pipe([(s*.114,1.493,-.068),(s*.110,1.447,-.105),(s*.100,1.355,-.133),(s*.106,1.266,-.137),(s*.121,1.148,-.102)], [.014,.014,.013,.012,.008],4,12)
# curved continuous zipper with alternating individual teeth and a flat puller
zip=[(.006,.927,.120),(.008,.994,.100),(.014,1.073,.107),(.021,1.16,.116),(.020,1.24,.131),(.012,1.32,.133),(-.003,1.412,.111),(-.012,1.476,.093),(-.014,1.526,.065)]
seam(zip,.005,3)
for j in range(len(zip)-1):
 a,b=np.asarray(zip[j]),np.asarray(zip[j+1]);steps=max(1,int(np.linalg.norm(b-a)/.008))
 for i in range(steps):
  p=a+(b-a)*i/steps;pipe([(p[0]-.003,p[1],p[2]+.004),(p[0]+.003,p[1]+.002,p[2]+.004)],.00125,5,5)
plate(-.008,1.396,.123,.009,.026,5,.002)
plate(-.085,1.363,.121,.09,.054,14,.0025)
plate(.09,1.368,.116,.067,.017,13,.0025)
# Signal harness sewn diagonally through articulated strap links; hardware and orange registration.
strap=[(-.153,1.469,.070),(-.13,1.426,.095),(-.081,1.334,.129),(-.020,1.226,.141),(.04,1.148,.123),(.093,1.064,.099),(.143,.992,.058)]
for j in range(len(strap)-1):
 a=np.array(strap[j]);b=np.array(strap[j+1]);v=(b-a);q=np.array([-v[1],v[0],0]);q=q/np.linalg.norm(q)*.017
 bag([a-q,b-q,b+q,a+q],4,.002,.018)
 seam([a+q*.82+[0,0,.002],b+q*.82+[0,0,.002]],.0015,11)
for x,y,z in [(-.078,1.322,.139),(.092,1.06,.107)]:
 for dy in (-.009,.009):plate(x,y+dy,z,.043,.005,5,.002)
 for dx in (-.020,.020):plate(x+dx,y,z,.005,.021,5,.002)
plate(.106,1.05,.111,.022,.03,7,.002)
# utility belt + low profile left drop pouch (space kept for interactive front holster).
part("P_Pelvis",(0,.87,0))
loft(rings_simple(0,[(.778,.002,.105,.065),(.800,.002,.133,.085),(.849,-.002,.155,.104),(.899,-.003,.154,.105),(.94,-.002,.15,.099)]),2,44,.03)
loft(rings_simple(0,[(.897,.001,.154,.104),(.902,.001,.161,.107),(.928,.0,.162,.109),(.934,.0,.155,.106)]),4,44)
plate(.006,.913,.113,.064,.034,6);plate(.008,.916,.122,.037,.011,5,.002)
for s in (-1,1):
 for idx in range(3):
  a=(.75+idx*.55)*s
  x=.160*sin(a);z=.1*cos(a)
  pipe([(x,.899,z),(x*1.03,.928,z*1.03)],.006,2)
for y,rx,rz in [(.805,.047,.034),(.828,.058,.043),(.872,.057,.044),(.883,.052,.04)]:
 pass
loft(rings_simple(-.146,[(.799,.019,.041,.032),(.809,.020,.051,.041),(.86,.018,.052,.043),(.878,.018,.050,.042),(.886,.018,.047,.039)]),1,24,.01)
for y in (.831,.854):plate(-.145,y,.06,.085,.011,4,.002)
plate(-.15,.85,.067,.023,.02,6,.002)
# Helmet: narrow-bottom articulated shell, visor inset, face seal, composite panels.
part("P_Head",(0,1.56,0))
loft(rings_simple(0,[(1.535,-.015,.057,.061),(1.55,-.012,.069,.077),(1.597,-.022,.069,.080)]),3)
loft(rings_simple(0,[(1.562,.003,.048,.067),(1.576,.005,.065,.078),(1.595,.007,.077,.089),(1.624,.001,.086,.096),(1.652,-.003,.091,.100),(1.692,-.009,.095,.103),(1.731,-.012,.092,.098),(1.759,-.009,.077,.087),(1.784,-.008,.044,.061),(1.789,-.011,.020,.034)]),15,52)
def visor(rim,cell):
 # continuous bowed visor arc: profile spans temple to temple (not a cube)
 L=[];n=40
 for y,w,rz,corner in rim:
  row=[]
  for j in range(n+1):
   t=-1.24+j*2.48/n;k=abs(t)/1.24
   row.append(O.vert((w*sin(t),y+corner*k**2,-.008+rz*cos(t))))
  L.append(row)
 for h in range(len(L)-1):
  for j in range(n):
   O.face([L[h][j],L[h][j+1],L[h+1][j+1],L[h+1][j]],[(j/n,h/(len(L)-1)),((j+1)/n,h/(len(L)-1)),((j+1)/n,(h+1)/(len(L)-1)),(j/n,(h+1)/(len(L)-1))],cell)
visor([(1.645,.094,.108,.014),(1.651,.099,.111,.015),(1.702,.100,.109,-.001),(1.710,.096,.103,-.002)],3)
visor([(1.650,.099,.110,.015),(1.656,.101,.114,.013),(1.695,.101,.112,-.001),(1.703,.098,.107,-.003)],9)
for a in (-1,1):
 pipe([(a*.025,1.69,.105),(a*.043,1.689,.100),(a*.06,1.687,.092)],.0016,10,6)
 bag([(a*x,y,z) for x,y,z in [(.019,1.57,.088),(.063,1.585,.067),(.089,1.635,.041),(.074,1.652,.069),(.039,1.635,.097)]],6,.006)
 for j in range(4):seam([(a*(.042+j*.005),1.598+j*.006,.092-j*.004),(a*(.059+j*.004),1.608+j*.006,.08-j*.004)],.0018,3)
 pipe([(a*.071,1.622,.073),(a*.09,1.609,.040),(a*.093,1.599,-.006),(a*.068,1.574,-.052)],.006,3,12)
 for y in (1.665,1.685):plate(a*.09,y,.026,.008,.01,5,.002)
plate(0,1.619,.101,.047,.04,3,.006)
for j in range(4):plate(0,1.606+.007*j,.111,.035-.002*j,.0025,5,.001)
# limbs in natural relaxed hanging pose. Pivots rigged discretely in Unity (no colliders).
for s,side in [(-1,'L'),(1,'R')]:
 X=lambda t:s*t
 part("P_UpperArm"+side,(X(.19),1.422,-.010))
 loft([(X(x),y,z,rx,rz) for x,y,z,rx,rz in [(.269,1.135,.015,.045,.052),(.267,1.154,.013,.057,.06),(.265,1.178,.008,.058,.064),(.258,1.197,.002,.054,.064),(.257,1.226,-.005,.064,.07),(.249,1.247,-.009,.060,.069),(.242,1.288,-.011,.071,.072),(.229,1.351,-.011,.074,.076),(.216,1.394,-.011,.076,.079),(.197,1.423,-.012,.070,.075),(.185,1.447,-.015,.048,.059)]],0,36,.032)
 bag([(X(x),y,z) for x,y,z in [(.198,1.431,.034),(.221,1.421,.06),(.281,1.373,.043),(.293,1.320,.026),(.251,1.325,.069),(.222,1.348,.071)]],1,.004)
 for j in range(3):
  pipe([(X(.227+j*.005),1.391-j*.010,.069),(X(.257+j*.005),1.374-j*.009,.062)],.002,13 if j==0 else 11)
 part("P_Forearm"+side,(X(.269),1.147,.015))
 loft([(X(x),y,z,rx,rz) for x,y,z,rx,rz in [(.277,.925,.090,.042,.043),(.279,.939,.088,.047,.046),(.281,.967,.079,.049,.048),(.282,1.003,.065,.050,.055),(.284,1.05,.051,.057,.06),(.280,1.087,.036,.056,.059),(.272,1.124,.024,.052,.052),(.269,1.153,.014,.045,.049)]],1,32,.022)
 # layered dorsal gauntlet, ribbed cuff and a single protected status lens
 bag([(X(x),y,z) for x,y,z in [(.249,.972,.113),(.294,.970,.112),(.315,1.022,.101),(.303,1.083,.084),(.27,1.114,.078),(.246,1.074,.095)]],6,.005)
 for j in range(3):plate(X(.280),1.007+.018*j,.124-.007*j,.036-.002*j,.007,5,.002)
 plate(X(.282),1.061,.103,.015,.007,10,.0015)
 loft([(X(.278),.924,.09,.044,.044),(X(.279),.93,.089,.047,.047),(X(.279),.948,.086,.048,.047)],3,32)
 part("P_Glove"+side,(X(.277),.935,.086))
 loft([(X(x),y,z,rx,rz) for x,y,z,rx,rz in [(.281,.828,.102,.022,.034),(.284,.844,.104,.026,.039),(.282,.88,.099,.030,.044),(.279,.914,.094,.030,.043),(.277,.935,.087,.030,.037)]],3,24)
 for j in range(4):
  z=.124-j*.020;L=(.066,.077,.070,.051)[j]
  pipe([(X(.286),.85,z),(X(.289),.832,z+.004),(X(.287),.852-L*.7,z+.012),(X(.279),.85-L,z+.014)], [.0098,.0096,.0084,.0063],12,9)
 pipe([(X(.27),.898,.130),(X(.258),.879,.143),(X(.249),.852,.143)], [.014,.012,.009],12)
 part("P_Thigh"+side,(X(.095),.865,0))
 loft([(X(x),y,z,rx,rz) for x,y,z,rx,rz in [(.108,.461,.011,.062,.060),(.107,.477,.011,.068,.071),(.107,.508,.005,.072,.077),(.106,.531,-.002,.065,.070),(.106,.554,-.003,.071,.071),(.105,.606,-.003,.081,.082),(.103,.69,-.003,.092,.10),(.100,.76,-.003,.095,.11),(.094,.833,-.005,.093,.106),(.095,.88,-.002,.082,.084)]],2,36,.024)
 # slanted drop pocket with pleated bellows and high-visibility bartacks
 bag([(X(x),y,z) for x,y,z in [(.125,.59,.071),(.184,.602,.041),(.194,.682,.043),(.178,.718,.061),(.123,.704,.095),(.115,.670,.091)]],4,.008)
 for j in range(2):
  pipe([(X(.133+.019*j),.608,.078-.009*j),(X(.142+.019*j),.678,.085-.009*j)],.0026,11)
 plate(X(.145),.682,.091,.036,.013,6,.003)
 pipe([(X(.087),.833,.097),(X(.119),.78,.094),(X(.138),.749,.084)],.0024,1)
 part("P_Shin"+side,(X(.108),.478,.011))
 loft([(X(x),y,z,rx,rz) for x,y,z,rx,rz in [(.110,.145,-.005,.044,.047),(.115,.161,-.005,.051,.055),(.112,.183,-.011,.054,.053),(.115,.2,-.014,.048,.054),(.112,.236,-.02,.051,.062),(.113,.31,-.021,.06,.071),(.110,.375,-.016,.070,.077),(.109,.426,-.006,.069,.073),(.108,.459,.007,.061,.067),(.108,.481,.01,.056,.061)]],2,32,.028)
 knee=[(-.043,.416,.068),(.043,.416,.068),(.057,.444,.059),(.051,.483,.064),(.031,.507,.064),(-.033,.507,.064),(-.053,.485,.063),(-.056,.451,.060)]
 bag([(X(.108+dx),y,z+.005) for dx,y,z in knee],3,.009)
 bag([(X(.108+dx*.79),.46+(y-.46)*.84,z+.019) for dx,y,z in knee],6,.007)
 for j in range(3):plate(X(.108),.44+.016*j,.091,.05-(j%2)*.008,.0037,5,.0018)
 # boot. A real heel pocket, toe box, welt, stacked tread blocks and speedlace.
 part("P_Foot"+side,(X(.111),.108,-.009))
 loft([(X(.111),y,z,rx,rz) for y,z,rx,rz in [(.028,.039,.065,.136),(.037,.045,.071,.138),(.052,.045,.072,.139),(.059,.049,.070,.133),(.068,.050,.068,.130),(.082,.043,.064,.119),(.098,.021,.059,.095),(.121,-.005,.053,.070),(.141,-.013,.051,.057),(.175,-.012,.052,.058),(.183,-.011,.048,.054)]],12,40,.011)
 loft([(X(.111),y,z,rx,rz) for y,z,rx,rz in [(.016,.039,.064,.13),(.02,.041,.069,.14),(.033,.043,.073,.14),(.041,.045,.071,.14)]],3,40)
 for i in range(5):
  z=-.044+i*.044;w=.069 if i in (0,4) else .101
  pipe([(X(.11-w*.5),.016,z),(X(.11),.014,z-.007),(X(.11+w*.5),.016,z)],.008,3,7)
 for j in range(4):
  z=.085-.012*j;y=.092+.011*j
  for a in [-1,1]:
   pipe([(X(.11+a*.027),y,z),(X(.11-a*.026),y+.010,z-.012)],.0027,11,7)
   pipe([(X(.11+a*.026),y-.003,z),(X(.11+a*.031),y+.002,z)],.0025,5)
# Finishing pass: fitted sewn shells and machined attachment points. Keep all geometry in the same 15 anatomical partitions.
def bind(n):global O;O=next(p for p in parts if p.name==n)
def pad(points,basefun,cell,raiseby=.008):
 # points ordered looking at front. Contour is fitted to jacket, not a flat floating plaque.
 A=np.asarray(points);ctr=A.mean(axis=0);L=[];minp=A.min(axis=0);rng=A.max(axis=0)-minp
 for sc,h in [(1,.001),(.959,raiseby*.55),(.78,raiseby),(.36,raiseby)]:
  loop=[]
  for p in A:
   a=ctr+(p-ctr)*sc;xx,yy=a; loop.append(O.vert((xx,yy,basefun(xx,yy)+h)))
  L.append(loop)
 def uv(i,sc):
  p=ctr+(A[i]-ctr)*sc;return tuple((p-minp)/rng)
 for j,(s1,s2) in enumerate([(1,.959),(.959,.78),(.78,.36)]):
  for i in range(len(A)):
   k=(i+1)%len(A);O.face([L[j][i],L[j][k],L[j+1][k],L[j+1][i]],[uv(i,s1),uv(k,s1),uv(k,s2),uv(i,s2)],cell)
 O.face(L[-1],[uv(i,.36) for i in range(len(A))],cell,False)
def jacket(x,y):
 yy=[a[0] for a in R];z=np.interp(y,yy,[a[1] for a in R]);rw=np.interp(y,yy,[a[2] for a in R]);rd=np.interp(y,yy,[a[3] for a in R])
 return z+rd*math.sqrt(max(.035,1-(x/rw)**2))+.0025
def ringaxis(p,ax,r,rad,cell,n=32):
 a=np.array(ax,dtype=float);a/=np.linalg.norm(a);x=np.cross(a,(0,1,0)) if abs(a[1])<.9 else np.cross(a,(1,0,0)); x/=np.linalg.norm(x);z=np.cross(a,x)
 p=np.array(p);pts=[p+r*(x*cos(2*pi*i/n)+z*sin(2*pi*i/n)) for i in range(n+1)];pipe(pts,rad,cell,8)
def cyl(p,ax,r,h,cell,n=24):
 p=np.array(p);a=np.array(ax,dtype=float);a/=np.linalg.norm(a);pipe([p-a*h*.5,p+a*h*.5],r,cell,n)
bind('P_Torso')
# Patchwork yokes, sewn flange and quilt bar-tacking; layers follow the actual cut of the textile.
for s in (-1,1):
 P=[(.027,1.278),(.11,1.272),(.151,1.31),(.179,1.374),(.173,1.411),(.143,1.448),(.068,1.462),(.028,1.426)]
 P=[(s*x,y) for x,y in (P if s==1 else P[::-1])]
 pad(P,jacket,1,.005)
 for ii in range(len(P)):
  a=np.array(P[ii]);b=np.array(P[(ii+1)%len(P)]);steps=max(1,int(np.linalg.norm(b-a)/.008))
  for j in range(steps):
   v=a+(b-a)*j/steps;w=a+(b-a)*(j+.62)/steps;seam([(v[0],v[1],jacket(*v)+.006),(w[0],w[1],jacket(*w)+.006)],.00085,11)
 # Four diagonally articulated darts on chest/abdomen. Slightly different on right due to holster.
 for j in range(4):
  yy=1.255-j*.054;span=.092-j*.008
  pts=[(s*.032,yy-.008),(s*(.035+span*.54),yy+.000),(s*(.042+span),yy+.027)]
  seam([(x,y,jacket(x,y)+.003) for x,y in pts],.0024,1)
  seam([(x,y-.002,jacket(x,y-.002)+.002) for x,y in pts],.00095,11)
# Right chest detachable radio carriage with cast frame, speaker slots, offset connector, service markings.
plate(.089,1.365,.126,.082,.084,3,.004)
plate(.089,1.367,.132,.073,.076,6,.003)
plate(.086,1.385,.137,.052,.025,9,.0015)
for j in range(3):plate(.076+j*.012,1.386,.140,.009,.006,10 if j!=2 else 7,.0006)
for j in range(5):plate(.090,1.34+.006*j,.136,.047-j*.003,.0022,3,.0014)
for x in (.055,.123):
 for y in (1.335,1.397):cyl((x,y,.136),(0,0,1),.0025,.0017,5,8)
pipe([(.124,1.388,.128),(.154,1.405,.111),(.164,1.434,.086),(.158,1.46,.059),(.142,1.484,.025)],.0037,3)
for j in range(8):
 t=j/8;pipe([(.126+.025*t,1.391+.013*t,.127-.015*t),(.127+.025*t,1.393+.013*t,.127-.015*t)],.0046,6,6)
# Multi-strand collar bellows & fit tabs.
for j in range(4):
 y=1.5+j*.012;rx=.104-j*.006;rz=.084-j*.003
 pts=[(rx*sin(t),y+.004*cos(t*2),-.022-rz*cos(t)) for t in np.linspace(-pi*.91,pi*.91,52)];pipe(pts,.0017,3,7)
# High abrasion lapel seam. Real low-relief shoulder signal slashes, only selected trim is colored.
for s in (-1,1):
 for j in range(2):
  pts=[(s*(.092+.01*j),1.466,.064),(s*(.135+.008*j),1.459,.056),(s*(.176+.004*j),1.441,.045)]
  pipe(pts,.0026,13 if s<0 else 6)
bind('P_Head')
# Mold parting lines trace the crown and brow, while a midline delta breaks the dome's silhouette.
for s in (-1,1):
 pipe([(s*.070,1.704,.064),(s*.070,1.731,.057),(s*.057,1.760,.052),(s*.031,1.781,.035),(s*.028,1.783,-.014),(s*.046,1.764,-.054)],.0026,6,8)
 pipe([(s*.063,1.713,.073),(s*.047,1.716,.089),(s*.021,1.715,.103),(s*.002,1.709,.106)],.0039,6,9)
 # temple comm units, protective bezel, vent, eccentric three-screw pattern.
 axis=(s,0,.12);x=s*.088;y=1.658;z=-.023
 cyl((x,y,z),axis,.031,.018,3,32);cyl((s*.098,y,z),axis,.026,.008,6,32)
 ringaxis((s*.103,y,z),axis,.020,.0025,5)
 for j in range(3):
  a=2*pi*j/3;cyl((s*.105,y+.016*cos(a),z+.016*sin(a)),axis,.0028,.0032,5,8)
 for j in range(4):
  pipe([(s*.104,y-.010+.006*j,z-.011),(s*.104,y-.007+.006*j,z+.008)],.0014,3)
 # offset replaceable respirator canisters with axial ribs / perforations, not a smile-shaped mask.
 pos=(s*.053,1.607,.084);ax=(s*.38,.10,.9);cyl(pos,ax,.0165,.013,6,28)
 ringaxis((s*.055,1.608,.091),ax,.013,.002,5)
 for j in range(3):
  pipe([(s*.056-.006,1.604+.003*j,.097),(s*.056+.006,1.605+.003*j,.095)],.00155,3,7)
 for j in range(4):
  t=j/3;ringaxis((s*(.071+.014*t),1.622-.011*t,.073-.023*t),(.2*s,-.3,-1),.0058,.00145,5,14)
bind('P_ForearmL')
# Left sleeve over a cobalt endoskeleton: scalloped chrome wrist bridge, separate oil line, rod and three split bracers.
for k,(y,rx,rz,z) in enumerate([( .962,.050,.050,.080),(1.05,.057,.063,.050),(1.097,.058,.060,.033)]):
 loft([(-.279,y-.008,z,rx,rz),(-.279,y-.006,z,rx+.002,rz+.002),(-.279,y+.005,z,rx+.002,rz+.002),(-.279,y+.007,z,rx,rz)],6 if k==1 else 5,36)
for k in range(2):
 x=-.318-.012*k
 pipe([(x,.965,.078),(x-.004,1.005,.074),(x-.006,1.082,.041)],.005 if k else .006,5,14)
 pipe([(x-.002,1.040,.058),(x-.006,1.095,.035)],.008,6,14)
pipe([(-.307,.946,.066),(-.325,.975,.061),(-.339,1.034,.044),(-.328,1.099,.028)],.0044,7)
for side,s in [('L',-1),('R',1)]:
 bind('P_UpperArm'+side)
 # broad tapered quilt panel and reinforced sleeve seam.
 for j in range(5):
  y=1.20+j*.025
  pipe([(s*.220,y+.016,.047),(s*.252,y+.004,.060),(s*.277,y-.006,.053)],.0028,1,9)
 pipe([(s*.262,1.152,-.05),(s*.277,1.237,-.079),(s*.261,1.323,-.074),(s*.239,1.390,-.082)],.0025,11)
 bind('P_Foot'+side)
 # Hardened laminated toe cap, welt seam and protruding climbing eyelets.
 x=s*.111
 for j in range(3):
  z=.124+.014*j; y=.084-.004*j
  pts=[(x-.054,y-.010,z-.012),(x-.043,y+.001,z),(x,y+.004,z+.008),(x+.043,y+.001,z),(x+.054,y-.010,z-.012)]
  pipe(pts,.0026,6 if j==2 else 3)
 for j in range(4):
  y=.103+.012*j;z=.102-.013*j
  for a in [-1,1]:
   cyl((x+a*.035,y,z),(.15*a,.5,1),.0038,.004,5,9)
   pipe([(x+a*.035,y,z+.004),(x-a*.032,y+.012,z-.009)],.0027,11,8)
 bind('P_Thigh'+side)
 for j in range(4):
  x=s*(.10+j*.013);pipe([(x,.574+j*.003,.073-j*.002),(x+s*.019,.591+j*.003,.074-j*.004)],.0018,11)
 bind('P_Shin'+side)
 for j in range(2):
  pts=[(s*(.134+.010*j),.212,-.053),(s*(.149+.010*j),.266,-.051),(s*(.158+.010*j),.349,-.044),(s*(.153+.010*j),.401,-.041)]
  pipe(pts,.0025,11 if j==0 else 3)

# FBX authored surfaces. Normalize outward normals without losing UV data.
import bmesh
for q in parts:
 obj=q.finish();bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free();obj.data.update()
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(OUT/'Operator.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='AUTO',bake_space_transform=True)
meta=(ROOT/'Assets/_Project/Models/Stage3/WristHUD.fbx.meta').read_text();meta=re.sub(r'guid: \w+','guid: '+uid('fbx'),meta,count=1)
meta=meta.replace('materialImportMode: 2','materialImportMode: 0').replace('preserveHierarchy: 0','preserveHierarchy: 1')
(OUT/'Operator.fbx.meta').write_text(meta)
print('OPERATOR_ART_READY',len(parts),'parts',sum(len(q.v) for q in parts),'verts',sum(sum(len(f)-2 for f in q.f) for q in parts),'triangles')

