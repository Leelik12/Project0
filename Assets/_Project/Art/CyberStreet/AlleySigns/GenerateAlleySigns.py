from pathlib import Path
import ctypes as wapi, math, struct, zlib, re, uuid, numpy as np
root=Path('Assets/_Project/Art/CyberStreet/AlleySigns')
root.mkdir(exist_ok=True)
proof=Path('Logs/LevelDesignReview/AlleySignsProof.png')
parent=root.parent
def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'project-zero/alley-signs/v1/'+s).hex
folder=Path('Assets/_Project/Art/CyberStreet.meta').read_text()
if not Path(str(root)+'.meta').exists():Path(str(root)+'.meta').write_text(re.sub(r'^guid: .+',f'guid: {uid("Folder")}',folder,flags=re.M))
def png(path,im):
 im=np.ascontiguousarray(im,dtype=np.uint8)
 h,w,n=im.shape;a=im.reshape(h,w*n)
 pre=np.empty((h,w*n+1),np.uint8);pre[:,0]=1;pre[:,1:n+1]=a[:,:n];pre[:,n+1:]=a[:,n:]-a[:,:-n]
 def chunk(t,x):return struct.pack('>I',len(x))+t+x+struct.pack('>I',zlib.crc32(t+x)&0xffffffff)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if n==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(pre.tobytes(),5))+chunk(b'IEND',b''))
def shape(v):return np.clip(v,0,1)
def smooth(v):
 a=shape(v);return a*a*(3-2*a)
def sb(d,band=.003):return smooth(d/band+.5)
def box(x,y,a,b,w,h,r=0):
 u=np.abs(x-a)-w/2+r;v=np.abs(y-b)-h/2+r
 return r-(np.sqrt(np.maximum(u,0)**2+np.maximum(v,0)**2)+np.minimum(np.maximum(u,v),0))
def seg(u,v,x1,y1,x2,y2,rad=.012):
 p=(u-x1);q=(v-y1);du=x2-x1;dv=y2-y1;t=shape((du*p+dv*q)/(du*du+dv*dv))
 return sb(rad-np.sqrt((p-du*t)**2+(q-dv*t)**2),.006)
def circle(x,y,cx,cy,r):
 return sb(r-np.hypot(x-cx,y-cy),.005)
def oval(u,v,cx,cy,rx,ry,p=.085):
 return sb(p-abs(np.hypot((u-cx)/rx,(v-cy)/ry)-1),.033)
def dim(v):return np.asarray(v,np.float32)
def weighted(rgb,m,c):
 return rgb*(1-m[...,None])+dim(c)*m[...,None]
def base(c,d):return dim(c)[None,None,:]+d[...,None]
rng=np.random.default_rng(216704)
def use(w,h):
 global SW,SH,XX,YY,U,V
 SW,SH=w,h;YY,XX=np.mgrid[0:h,0:w].astype('float32');U=(XX+.5)/w;V=(YY+.5)/h
def noise(xs,ys=None):
 if ys is None:ys=xs
 a=rng.uniform(-1,1,(ys,xs)).astype('float32')
 ix=(U*xs).astype(np.int32);iy=(V*ys).astype(np.int32)
 dx=smooth(U*xs-ix);dy=smooth(V*ys-iy)
 return (a[iy,ix]*(1-dx)+a[iy,(ix+1)%xs]*dx)*(1-dy)+(a[(iy+1)%ys,ix]*(1-dx)+a[(iy+1)%ys,(ix+1)%xs]*dx)*dy
def blur(m,it=4):
 for i in range(it):
  n=1<<i
  m=(m*4+np.roll(m,n,0)+np.roll(m,-n,0)+np.roll(m,n,1)+np.roll(m,-n,1))*.125
 return m
def rgba(col,alpha):
 return np.uint8(np.clip(np.concatenate((col,alpha[...,None]*255),2),0,255))
def twist(tex,shear,angle,dx=0.,dy=0.):
 u=U-.5;v=V-.5
 xu=(u*math.cos(angle)+v*math.sin(angle)+shear*v+dx+.5)*SW
 yu=(-u*math.sin(angle)+v*math.cos(angle)+dy+.5)*SH
 valid=(xu>=0)&(yu>=0)&(xu<SW)&(yu<SH)
 return tex[np.clip(yu.astype(int),0,SH-1),np.clip(xu.astype(int),0,SW-1)]*valid
from ctypes import wintypes as W
gdi=wapi.windll.gdi32
for api,res,args in (
 ('CreateCompatibleDC',W.HDC,[W.HDC]),('CreateDIBSection',W.HBITMAP,[W.HDC,wapi.c_void_p,W.UINT,wapi.POINTER(wapi.c_void_p),W.HANDLE,W.DWORD]),
 ('SelectObject',W.HANDLE,[W.HDC,W.HANDLE]),('DeleteObject',W.BOOL,[W.HANDLE]),('DeleteDC',W.BOOL,[W.HDC]),
 ('CreateFontW',W.HFONT,[wapi.c_int]*5+[W.DWORD]*8+[W.LPCWSTR]),('SetBkMode',wapi.c_int,[W.HDC,wapi.c_int]),
 ('SetTextColor',W.DWORD,[W.HDC,W.DWORD]),('TextOutW',W.BOOL,[W.HDC,wapi.c_int,wapi.c_int,W.LPCWSTR,wapi.c_int]),
 ('GdiFlush',W.BOOL,[])):
 f=getattr(gdi,api);f.restype=res;f.argtypes=args
def lettering(lines):
   hdc=gdi.CreateCompatibleDC(None);bits=wapi.c_void_p()
   info=wapi.create_string_buffer(struct.pack('<IiiHHIIiiII',40,SW,-SH,1,32,0,SH*SW*4,2835,2835,0,0))
   dib=gdi.CreateDIBSection(hdc,info,0,wapi.byref(bits),None,0)
   if not bits.value:raise RuntimeError('No GDI DIB')
   old=gdi.SelectObject(hdc,dib)
   wapi.memset(bits,0,SH*SW*4)
   gdi.SetBkMode(hdc,1);gdi.SetTextColor(hdc,0xffffff)
   for title,x,y,size,weight,family in lines:
    font=gdi.CreateFontW(-size,0,0,0,weight,0,0,0,1,0,0,4,0,family)
    before=gdi.SelectObject(hdc,font)
    gdi.TextOutW(hdc,x,y,title,len(title))
    gdi.SelectObject(hdc,before)
    gdi.DeleteObject(font)
   gdi.GdiFlush()
   mask=np.ctypeslib.as_array((wapi.c_ubyte*(SH*SW*4)).from_address(bits.value)).reshape(SH,SW,4)[:,:,0].astype('float32')/255.
   gdi.SelectObject(hdc,old);gdi.DeleteObject(dib);gdi.DeleteDC(hdc)
   return mask
font='Bahnschrift SemiCondensed'
mono='Consolas'
tight='Franklin Gothic Demi Cond'
broad='Franklin Gothic Heavy'
# Original cut-bend tube alphabet drawn on a 4x6 jig. One-sided terminal gaps and
# chamfers survive both the emissive mask and a filtered mip. No font download.
GL={
'A':['06 01 10 30 41 46','03 43'], 'B':['06 00 30 41 42 33 03','33 44 45 36 06'],
'C':['40 10 01 05 16 46'],'D':['06 00 20 41 45 26 06'],'E':['40 10 01 05 16 46','02 32'],
'F':['06 01 10 40','03 33'],'G':['40 10 01 05 16 36 45 43 23'],
'H':['00 06','40 46','03 43'],'I':['10 30','20 26','16 36'],'J':['40 45 36 16 05'],
'K':['00 06','40 03 13 46'],'L':['00 05 16 46'],'M':['06 00 23 40 46'],
'N':['06 00 46 40'],'O':['10 30 41 45 36 16 05 01 10'],'P':['06 01 10 30 41 42 33 03'],
'Q':['10 30 41 45 36 16 05 01 10','24 46'],'R':['06 01 10 30 41 42 33 03','23 46'],
'S':['40 10 01 02 13 33 44 45 36 06'],'T':['00 40','20 26'],'U':['00 05 16 36 45 40'],
'V':['00 04 26 44 40'],'W':['00 06 23 46 40'],'X':['00 46','40 06'],'Y':['00 23 40','23 26'],
'Z':['00 40 06 46'],'0':['10 30 41 45 36 16 05 01 10','14 32'],'1':['11 20 26','06 46'],
'2':['00 30 41 42 06 46'],'3':['00 30 41 42 33 13','33 44 45 36 06'],
'4':['30 03 43','30 36'],'5':['40 00 03 33 44 45 36 06'],'6':['40 10 01 05 16 36 45 44 33 03'],
'7':['00 40 16'],'8':['10 30 41 42 33 13 02 01 10','13 04 05 16 36 45 44 33'],
'9':['46 41 30 10 01 02 13 33 42'],'/':['06 40'],'-':['03 43'],' ':[]}
def bend(word,x,y,w,h,diam,slant=0,space=1.36):
 out=np.zeros_like(V); step=w/((len(word)-1)*space+1)
 for i,c in enumerate(word):
  for stroke in GL[c]:
   pts=[(x+i*space*step+int(t[0])*step/4+slant*(1-int(t[1])/6),y+int(t[1])*h/6) for t in stroke.split()]
   for (ax,ay),(bx,by) in zip(pts,pts[1:]):
    # Restrict work to the pixel bounds of the segment.
    lx=max(0,int(min(ax,bx)-diam-3));hx=min(SW,int(max(ax,bx)+diam+4));ly=max(0,int(min(ay,by)-diam-3));hy=min(SH,int(max(ay,by)+diam+4))
    if hx<=lx or hy<=ly:continue
    u=XX[ly:hy,lx:hx]-ax;v=YY[ly:hy,lx:hx]-ay;dx=bx-ax;dy=by-ay
    t=shape((u*dx+v*dy)/(dx*dx+dy*dy));sd=np.hypot(u-dx*t,v-dy*t)
    reg=out[ly:hy,lx:hx];np.maximum(reg,smooth((diam+.85-sd)/1.7),out=reg)
 return out
profiles={
 'Implant':dict(label='SYNAPSE',sub='WETWARE SERVICE',eng='NERVE JACKS  /  OPTICS',serial='NS / 03     INDEPENDENT LAB',color=(51,219,248),frame=(49,67,86),plate=(9,22,32),gain=1.64,micro='WALK IN AFTER DARK    /    NO REGISTRY'),
 'Pharmacy':dict(label='RX/24',sub='DISPENSARY',eng='NIGHT WINDOW  /  WALK IN',serial='OFF-GRID MEDICAL    /    Q7',color=(255,54,132),frame=(91,40,55),plate=(29,13,28),gain=1.74,micro='SERUM  /  FILTERS  /  ANTIDOTES'),
 'Noodles':dict(label='STEAM',sub='NIGHT NOODLES',eng='HOT UNTIL DAWN',serial='NIGHT KITCHEN    /    STALL 07',color=(255,150,52),frame=(98,51,39),plate=(34,19,19),gain=1.80,micro='HAND-PULLED    /    LAST BOWL BEFORE THE TRAIN'),
 'Battery':dict(label='VOLT',sub='SECOND-LIFE CELLS',eng='SWAP  /  RECHARGE',serial='CURRENT EXCHANGE   /   B2',color=(177,240,83),frame=(69,80,54),plate=(23,34,25),gain=1.48,micro='TESTED UNDER LOAD    /    RETURN YOUR CORE')}
head={'Implant':(249,125,647,68,4.7,11),'Pharmacy':(282,140,536,89,6.8,16),'Noodles':(299,114,544,76,5.5,31),'Battery':(333,113,458,80,6.6,13)}
def board(name):
 p=profiles[name];palette=dim(p['color'])
 gran=noise(335);blot=noise(17,12);lines=noise(170,5);dust=noise(95,21)
 radius=.072 if name=='Noodles' else .035
 hull=sb(box(U,V,.5,.5,.980,.942,radius),.006)
 metal=sb(box(U,V,.5,.5,.939,.857,radius*.79),.005)
 rubber=sb(box(U,V,.5,.5,.910,.806,radius*.65),.006)
 lens=sb(box(U,V,.5,.5,.885,.766,radius*.60),.005)
 rim=hull-metal
 boardcol=base(p['frame'],9*gran+9*blot+7*lines)
 boardcol=weighted(boardcol,rim*.68,dim(p['frame'])*.66)
 boardcol=weighted(boardcol,(metal-rubber)*.92,dim(p['frame'])*.54)
 boardcol=weighted(boardcol,(rubber-lens)*.99,(19,22,23))
 dirt=smooth((.59*blot+.59*lines+.48*gran-.42)*2.1)*.52
 lamp=.65+.23*np.sin(math.pi*U)+.06*np.cos(math.tau*V*2.7+.3)+.09*blot
 litfield=lens*(.84-.38*dirt)*shape(lamp)
 lenscol=base(p['plate'],6*blot+4*gran+4*lines)
 lenscol=weighted(lenscol,litfield*.17,palette)
 boardcol=weighted(boardcol,lens,lenscol)
 bx=U*SW/SH;cw=SW/SH
 # Large editorial designs: clinic typography, emergency pictogram, noodle tube script, exchange cassette.
 if name=='Implant':
  title=bend(p['label'],*head[name])
  copy=lettering([(p['sub'],248,222,38,580,font),(p['eng'],250,274,24,600,mono)])
  meta=lettering([(p['serial'],250,54,24,670,mono),(p['micro'],250,315,21,400,mono)])
  xr=bx-.398
  ring=oval(xr,V,0,.49,.190,.173,.066)
  cross=seg(xr,V,-.181,.49,-.091,.49,.010)+seg(xr,V,-.09,.49,-.024,.379,.010)+seg(xr,V,-.024,.379,.044,.586,.010)+seg(xr,V,.044,.586,.119,.462,.010)+seg(xr,V,.119,.462,.190,.462,.010)
  symbol=shape(ring*.64+cross+circle(xr,V,0,.49,.029)*.65)
  plate=sb(box(bx,V,.395,.493,.553,.534,.043),.011)
  rs=seg(U,V,.211,.198,.211,.803,.0016)+seg(U,V,.246,.798,.912,.798,.0017)
  boardcol=weighted(boardcol,plate*.42,(18,52,61))
 elif name=='Pharmacy':
  title=bend(p['label'],*head[name])
  copy=lettering([(p['sub'],274,249,51,650,font),(p['eng'],276,323,25,550,mono)])
  meta=lettering([(p['serial'],271,56,25,680,mono),(p['micro'],270,407,20,500,mono)])
  xr=bx-.268
  octa=sb(.173-np.maximum(np.maximum(np.abs(xr),abs(V-.47)),(np.abs(xr)+abs(V-.47))*.745),.013)
  cross=sb(box(xr,V,0,.47,.216,.063,.010),.006)+sb(box(xr,V,0,.47,.063,.216,.010),.006)
  symbol=shape(cross)
  boardcol=weighted(boardcol,octa*.71,(141,42,64))
  rs=seg(U,V,.28,.737,.914,.737,.0019)
  # Dot-grid incandescent safe-open marker, never a green medical brand emblem.
  for q in range(5):symbol=np.maximum(symbol,circle(xr,V,-.083+q*.042,.756,.010))
 elif name=='Noodles':
  title=bend(p['label'],*head[name])
  copy=lettering([(p['sub'],329,228,33,630,font),(p['eng'],672,235,25,550,mono)])
  meta=lettering([(p['serial'],306,45,21,650,mono),(p['micro'],327,294,19,510,mono)])
  xr=bx-.465
  bowl=oval(xr,V,0,.518,.219,.138,.049)*sb(V-.515,.006)
  bowl=shape(bowl+seg(xr,V,-.215,.521,.215,.521,.009)+seg(xr,V,-.142,.690,.142,.690,.009))
  steam=np.zeros_like(V)
  for offs in (-.095,0,.095):steam=np.maximum(steam,sb(.011-abs(xr-offs-.021*np.sin(V*34+offs*15)),.005)*sb(V-.255,.021)*sb(.473-V,.02))
  sticks=seg(xr,V,.04,.48,.225,.369,.008)+seg(xr,V,.095,.477,.279,.381,.007)
  symbol=shape(bowl+steam+sticks)
  rs=seg(U,V,.303,.747,.938,.747,.002)
 elif name=='Battery':
  title=bend(p['label'],*head[name])
  copy=lettering([(p['sub'],316,223,31,640,font),(p['eng'],316,277,25,680,mono)])
  meta=lettering([(p['serial'],316,54,23,700,mono),(p['micro'],315,341,20,520,mono)])
  xr=bx-.375
  capsule=sb(box(xr,V,0,.47,.358,.196,.035),.007)-sb(box(xr,V,0,.47,.327,.164,.027),.007)
  tip=sb(box(xr,V,.197,.475,.041,.067,.009),.007)
  charge=np.zeros_like(V)
  for q in (-.102,-.023,.055):charge=np.maximum(charge,sb(box(xr,V,q,.47,.051,.128,.012),.008))
  symbol=shape(capsule+tip+charge*.76)
  rs=seg(U,V,.293,.196,.293,.821,.0022)
  bars=sb(box(xr,V,.102,.730,.299,.031,.003),.011)*(np.sin(bx*314+np.sin(bx*146)*.6)>0)
  meta=shape(meta+bars*.70)
 else:raise KeyError(name)
 # Individual backplates remain visible, not glowing rectangles. Soft reflected
 # tube colour has a dark contact shadow and a narrow, pale glass core.
 contact=blur(np.roll(np.roll(title,4,0),3,1),2)
 boardcol=weighted(boardcol,contact*.84,(13,10,14))
 hot=bend(p['label'],*(list(head[name][:4])+[head[name][4]*.34,head[name][5]]))
 joints=(np.cos(XX*.064+YY*.019)>.9994)*title
 pt=title*shape(1-dirt*.08-joints*.36)
 nearby=blur(title.copy(),5)
 boardcol=weighted(boardcol,nearby*.56,palette)
 boardcol=weighted(boardcol,shape(title-hot)*.54,palette*.71)
 small=shape(copy*.77+meta*.44+rs*.62)
 ink=shape(pt+.88*symbol+small)
 bloom=blur(ink.copy(),5)
 boardcol=weighted(boardcol,bloom*.24,palette)
 boardcol=weighted(boardcol,ink*.86,palette)
 if name=='Noodles': # creamy center flare and burnt edges: tube, not a fully white face.
  boardcol=weighted(boardcol,shape(title*.41+symbol*.31),[255,226,168])
 if name=='Pharmacy':
  boardcol=weighted(boardcol,shape(hot*.25+symbol*.26),[249,177,197])
 em=(.018*litfield+.35*bloom+.91*pt+.75*symbol+.52*small)[...,None]*palette
 em+=hot[...,None]*np.minimum(255-palette,(100,94,98))
 boardcol=weighted(boardcol,hot*.76,palette*.32+dim((255,235,213))*.68)
 em*=lens[...,None]
 # Cheap service housings have visible corner screws and one overpainted maker code.
 for k,z in [( .058,.116),( .942,.116),( .058,.884),( .942,.884)]:
  sd=np.sqrt(((U-k)*cw)**2+(V-z)**2)
  screw=sb(.018-sd,.006);slot=sb(box(U,V,k,z,.011,.0038,.001),.003)
  boardcol=weighted(boardcol,screw*.92,(141,134,115));boardcol=weighted(boardcol,slot*.88,(37,39,34))
  em*=1-(screw*.79)[...,None]
 return rgba(boardcol,hull*(.993-.071*lens)),np.uint8(np.clip(em,0,255))
def notice():
 alpha=np.zeros_like(V); premul=np.zeros((SH,SW,3),np.float32)
 grain=noise(180); broadAge=noise(9,15);dust=noise(34,41)
 papers=[
  ((.49,.309,.81,.432),-.117,(185,148,142),[('BUNK 07',97,120,54,750,font),('BED BY THE SHIFT',99,189,25,550,mono),('8 HOURS / 10 CREDITS',98,257,22,560,mono),('ASK FOR MIRA',106,336,24,600,font)]),
  ((.501,.598,.832,.435),.067,(208,166,100),[('I BUY DEAD',77,364,55,770,broad),('BATTERIES',80,428,49,690,tight),('ANY CELL / STALL 05',82,513,22,600,mono),('CASH AFTER CLOSING',82,607,21,600,mono)]),
  ((.461,.819,.704,.259),-.066,(176,172,137),[('GRID OUTAGE',91,607,42,750,font),('03:00 - 06:00',92,657,43,700,mono),('CITY GRID / BLOCK 07',93,720,22,520,mono)])
 ]
 for i,(r,angle,c,words) in enumerate(papers):
  x,y,w,h=r
  dd=box(U+.012*noise(48,22),V+.008*noise(66,33),x,y,w,h,.018)
  rip=smooth((noise(35,51)+.38*noise(144)-.39)*2.1)*np.exp(-((dd-.024)/.031)**2)
  mask=sb(dd-rip*.025,.004)
  burn=smooth((.9*broadAge+.35*dust-.06)*1.3)
  col=base(c,7*broadAge+9*grain-34*burn-23*rip)
  col=weighted(col,np.exp(-((U-x-w*.33)/.005)**2)*mask*.18,(84,65,58))
  ink=lettering(words)*mask*shape(1-.55*smooth((dust+grain*.51-.41)*2.4))
  col=weighted(col,ink*.97,(38,32,28))
  stripe=sb(box(U,V,x,y+h*.32,w*.87,.009,.002),.004)*mask
  col=weighted(col,stripe*.76,(89,54,41))
  if i==1:
   bars=(np.cos(U*411+np.sin(U*185)*1.1)>.25)*sb(box(U,V,.492,.682,.654,.044,.002),.005)
   col=weighted(col,bars*.83*mask,(49,45,38))
  # Glue flap and scraps hang across two of the real edges.
  scotch=sb(box(U,V,x+w*.29,y-h*.42,.109,.089,.009),.004)
  scotch=np.maximum(scotch,sb(box(U,V,x-w*.33,y+h*.41,.102,.069,.013),.004))
  col=weighted(col,scotch*.29,(129,110,68))
  mask=np.maximum(mask,scotch*.84)
  a=twist(mask,0.,angle)*.98
  col=np.stack([twist(col[:,:,j],0.,angle) for j in range(3)],2)
  premul=premul*(1-a[...,None])+col*a[...,None]
  alpha=alpha*(1-a)+a
 return rgba(premul/np.maximum(alpha[...,None],.003),alpha),np.zeros((SH,SW,3),np.uint8)
def hazard():
 d=box(U+.006*noise(65,23),V+.006*noise(42,34),.5,.5,.966,.896,.034)
 mask=sb(d,.006)
 scratch=smooth((noise(218)+.63*noise(38)-.51)*2.6)
 grime=noise(19,13)
 grain=noise(310)
 yellow=base((198,150,54),10*grime+5*grain)
 edge=np.exp(-((d-.014)/.016)**2)
 yellow=weighted(yellow,edge*.51,(86,64,28))
 side=sb(box(U,V,.113,.5,.167,.814,.018),.005)
 stripes=(np.cos((U*8.92+V*3.1)*math.tau)>.0)*side
 yellow=weighted(yellow,side*.37,(111,79,31))
 yellow=weighted(yellow,stripes*.90,(36,33,27))
 sd=(U-.31)
 frame=oval(sd*SW/SH,V,0,.472,.104,.118,.10)
 volt=seg(sd,V,.026,.365,-.017,.479,.010)+seg(sd,V,-.016,.479,.023,.479,.010)+seg(sd,V,.023,.479,-.031,.594,.010)
 yellow=weighted(yellow,shape(frame+volt)*.89,(30,33,30))
 bold=lettering([('480 VOLTS',441,152,95,730,tight),('KEEP SEALED',460,259,59,670,font),('HIGH VOLTAGE / BAY 05',463,340,26,550,mono)])
 label=lettering([('POWER GRID / FEED B2',443,91,26,620,mono),('AUTHORIZED SERVICE ONLY',461,406,22,600,mono)])
 yellow=weighted(yellow,(bold*.97+label*.62)*(1-.68*scratch),(34,31,26))
 yellow=weighted(yellow,scratch*.41,(150,131,84))
 mask*=shape(1-edge*scratch*.63)
 return rgba(yellow,mask),np.zeros((SH,SW,3),np.uint8)
def graffiti():
 g1=lettering([('WE ARE',98,37,105,850,broad),('NOT SPARES',82,136,127,900,tight)])
 g1=twist(g1,-.221,-.026)
 dr=np.zeros_like(V)
 for x,y,k in [(.219,.725,.12),(.327,.702,.245),(.494,.722,.137),(.613,.692,.235),(.751,.667,.111),(.136,.699,.159)]:
  dr=np.maximum(dr,seg(U,V,x,y,x-.007,y+k,.0033)*.65+circle(U*SW/SH,V,(x-.007)*SW/SH,y+k,.011)*.41)
 sketch=np.zeros_like(V)
 for k in range(6):
  sketch=np.maximum(sketch,seg(U,V,.590+k*.004,.320+k*.004,.881-k*.004,.210+k*.003,.0019)*.74)
 mark=noise(210);fade=noise(72);spray=rng.random((SH,SW)).astype('float32')
 ghost=blur(g1,6)
 ragged=shape(1-.53*smooth((mark*.81+fade*.59-.10)*2))
 orange=shape(ghost*.65+sketch*.91+dr*.72)
 cream=shape(g1*ragged*.96)
 dots=(spray>.967)*ghost*.76
 edge=sb(box(U,V,.5,.521,.964,.922,.049),.028)
 alpha=shape((np.maximum(cream,orange*.76)+dots*.46)*edge)
 paint=weighted(base((134,37,51),11*mark+9*fade),cream,base((230,185,132),8*mark+4*fade))
 return rgba(paint,alpha),np.zeros((SH,SW,3),np.uint8)
def route_strip(key):
 lift=key=='LiftGuide'; c=np.array((77,255,183) if lift else (255,199,112))
 field=base((14,24,24) if lift else (38,31,24),4*noise(35,21)+3*noise(133,60))
 h=SH; mask=sb(box(U,V,.5,.5,.99,.96,.04),.005)
 word=bend('LIFT' if lift else 'EXHAUST 09',29 if lift else 43,44,246 if lift else 438,60,3.8,5.3)
 sub=lettering([('UPPER CONCOURSE' if lift else 'RETURN AIR / N-009',34,113,18,650,mono)])
 aux=np.zeros_like(V)
 if lift:
  for i in range(3):
   a=.66+i*.09
   aux=np.maximum(aux,seg(U*SW/SH,V,a*SW/SH,.29,(a+.06)*SW/SH,.51,.030)+seg(U*SW/SH,V,(a+.06)*SW/SH,.51,a*SW/SH,.73,.030))
 else:
  aux=seg(U,V,.084,.815,.9,.815,.008)
 ink=shape(word+.9*aux+.70*sub);halo=blur(ink.copy(),5)
 field=weighted(field,halo*.4,c);field=weighted(field,ink*.96,c)
 em=(ink*.94+halo*.20)[...,None]*c
 return rgba(field,mask),np.uint8(np.clip(em,0,255))
N=2048
layout={
 'Implant':(16,16,1000,392),
 'Pharmacy':(1040,16,960,520),
 'Noodles':(16,432,1000,360),
 'Battery':(1040,552,960,416),
 'StreetNotice':(16,824,576,816),
 'Warning':(648,1000,1000,500),
 'Graffiti':(648,1516,960,400),
 'LiftGuide':(16,1660,550,165),'Exhaust':(16,1840,550,178),
}
atlas=np.zeros((N,N,4),np.uint8)
emit=np.zeros((N,N,3),np.uint8)
previewList={}
for key,(x,y,w,h) in layout.items():
 use(w,h)
 if key in profiles: rgba_,emis=board(key)
 elif key=='StreetNotice':rgba_,emis=notice()
 elif key=='Warning':rgba_,emis=hazard()
 elif key in ('LiftGuide','Exhaust'):rgba_,emis=route_strip(key)
 else:rgba_,emis=graffiti()
 assert rgba_.shape==(h,w,4) and emis.shape==(h,w,3)
 atlas[y:y+h,x:x+w]=rgba_;emit[y:y+h,x:x+w]=emis
 previewList[key]=(rgba_,emis)
 print(key,'painted px',np.count_nonzero(rgba_[:,:,3]>120),'lighted px',np.count_nonzero(emis[:,:,0]>110),flush=True)

for name,im,m in [('AlleyAtlas_Base',atlas,'Base'),('AlleyAtlas_Emission',emit,'Emission')]:
 p=root/(name+'.png'); png(p,im)
 template=parent/('CS_Sign_P7_'+m+'.png.meta')
 s=re.sub(r'^guid: .+',f'guid: {uid(name)}',template.read_text(),count=1,flags=re.M)
 s=s.replace('maxTextureSize: 1024','maxTextureSize: 2048').replace('filterMode: 1','filterMode: 2').replace('streamingMipmaps: 0','streamingMipmaps: 1')
 if m=='Base':s=s.replace('alphaIsTransparency: 0','alphaIsTransparency: 1')
 if not p.with_suffix('.png.meta').exists():p.with_suffix('.png.meta').write_text(s)
for key,(x,y,w,h) in layout.items():
 name='AL_'+key
 templ=(parent/'CS_Sign_P7.mat').read_text()
 templ=templ.replace('m_Name: CS_Sign_P7','m_Name: '+name)
 # All URP Lit texture samplers share transformed BaseMap UV0.
 sx=(w-1)/N;sy=(h-1)/N;ox=(x+.5)/N;oy=(N-y-h+.5)/N
 for slot,atlas_name in [('_BaseMap','AlleyAtlas_Base'),('_MainTex','AlleyAtlas_Base'),('_EmissionMap','AlleyAtlas_Emission')]:
   pat=r'(- '+slot+r':\n        m_Texture: )\{[^\n]+\}\n        m_Scale: \{[^\n]+\}\n        m_Offset: \{[^\n]+\}'
   def link(m):
    return m[1]+f'{{fileID: 2800000, guid: {uid(atlas_name)}, type: 3}}\n        m_Scale: {{x: {sx:.9f}, y: {sy:.9f}}}\n        m_Offset: {{x: {ox:.9f}, y: {oy:.9f}}}'
   templ,n=re.subn(pat,link,templ);assert n==1,slot
 gain=profiles[key]['gain'] if key in profiles else 0
 templ=templ.replace('  - _EMISSION\n','')
 if gain: templ=templ.replace('  m_ValidKeywords:\n','  m_ValidKeywords:\n  - _EMISSION\n',1)
 templ=re.sub(r'_EmissionColor: \{[^\n]+\}',f'_EmissionColor: {{r: {gain}, g: {gain}, b: {gain}, a: 1}}',templ)
 templ=templ.replace('_Cull: 2','_Cull: 0')
 templ=re.sub(r'(?<=--- !u!114 &)\d+',str(4805419164381733856+sum(name.encode())),templ)
 p=root/(name+'.mat')
 if not p.exists():p.write_text(templ)
 meta=(parent/'CS_Sign_P7.mat.meta').read_text()
 if not p.with_suffix('.mat.meta').exists():p.with_suffix('.mat.meta').write_text(re.sub(r'^guid: .+','guid: '+uid(name+'.mat'),meta,flags=re.M))
# Matte concrete proof background: see cutout quality, type hierarchy and emitted channels without a Unity launch.
use(1728,1380)
g=base((30,34,41),11*noise(36,21)+5*noise(190,141)+4*noise(412,377))
preview_pos={'Implant':(40,54,820),'Pharmacy':(970,45,710),'Noodles':(42,421,820),
             'Battery':(986,492,692),'StreetNotice':(219,809,357),'Warning':(713,860,430),'Graffiti':(1110,1088,574)}
for key,(x,y,width) in preview_pos.items():
 base_,e=previewList[key];oh,ow=base_.shape[:2]
 height=round(width*oh/ow)
 iy=np.clip((np.arange(height)*oh/height).astype(int),0,oh-1)
 ix=np.clip((np.arange(width)*ow/width).astype(int),0,ow-1)
 a=base_[iy[:,None],ix[None,:]].astype('float32');light=e[iy[:,None],ix[None,:]].astype('float32')
 surf=shape(a[:,:,3]/255.)
 em=1+profiles.get(key,{}).get('gain',0)
 sharp=np.clip(a[:,:,:3]*.71+light*.69*em,0,255)
 if key in profiles:
  halo=blur(np.mean(light,axis=2)/255,6)
  g[y:y+height,x:x+width]+=halo[...,None]*np.array(profiles[key]['color'])*.21
 tile=g[y:y+height,x:x+width]
 g[y:y+height,x:x+width]=tile*(1-surf[...,None])+sharp*surf[...,None]
png(proof,np.uint8(np.clip(g,0,255)))
print(proof,flush=True)
