from pathlib import Path
import ctypes as wapi, math, struct, zlib, re, uuid, numpy as np
root=Path('Assets/_Project/Art/Atrium/RouteIdentity')
root.mkdir(exist_ok=True)
proof=Path('Logs/LevelDesignReview/AtriumIdentityProof.png')
parent=Path('Assets/_Project/Art/CyberStreet')
def uid(s):return uuid.uuid5(uuid.NAMESPACE_URL,'project-zero/atrium-route-identity/v1/'+s).hex
folder=Path('Assets/_Project/Art/Atrium.meta').read_text()
Path(str(root)+'.meta').write_text(re.sub(r'^guid: .+',f'guid: {uid("Folder")}',folder,flags=re.M))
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
rng=np.random.default_rng(900431)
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
# RAILCUT 03. Original stencil lettering, drawn on a 7 by 10 design grid.
# Polylines are counters, spurs and diagonals, not a reskinned system font.
WORDFORMS = {
'A':'0,10 0,3 2,0 5,0 7,3 7,10|0,6 7,6',
'B':'0,10 0,0 5,0 7,1.5 7,3.8 5,5 0,5|5,5 7,6.6 7,8.4 5,10 0,10',
'C':'7,1.5 5.2,0 1.8,0 0,2 0,8 2,10 5.2,10 7,8.6',
'D':'0,10 0,0 4.7,0 7,2.4 7,7.6 4.7,10 0,10',
'E':'7,0 0,0 0,10 7,10|0,4.7 5.2,4.7','F':'7,0 0,0 0,10|0,4.7 5.2,4.7',
'G':'7,1.3 5.4,0 2,0 0,2 0,8 2,10 7,10 7,5.6 4.3,5.6',
'H':'0,0 0,10|0,5 7,5|7,0 7,10','I':'0,0 2,0|1,0 1,10|0,10 2,10',
'J':'7,0 7,8.2 5,10 1.6,10 0,8.5','K':'0,0 0,10|7,0 2.4,4.7 0,4.7|2.4,4.7 7,10',
'L':'0,0 0,10 6,10','M':'0,10 0,0 1,0 4.5,4.5 8,0 9,0 9,10',
'N':'0,10 0,0 1,0 6.7,10 7,10 7,0','O':'2,0 5,0 7,2 7,8 5,10 2,10 0,8 0,2 2,0',
'P':'0,10 0,0 5.2,0 7,2 7,4.1 5.4,5.8 0,5.8',
'Q':'2,0 5,0 7,2 7,8 5,10 2,10 0,8 0,2 2,0|4.4,7.5 7.5,10.6',
'R':'0,10 0,0 5.2,0 7,1.8 7,3.6 5,5.5 0,5.5|3.8,5.5 7,10',
'S':'7,1.1 5.6,0 1.6,0 0,1.6 0,3.8 1.3,5 5.5,5 7,6.4 7,8.4 5.4,10 1.4,10 0,8.9',
'T':'0,0 7,0|3.5,0 3.5,10','U':'0,0 0,8.3 1.8,10 5.2,10 7,8.3 7,0',
'V':'0,0 0,3 3.2,10 3.8,10 7,3 7,0','W':'0,0 1.5,10 2.4,10 5,5.6 7.6,10 8.5,10 10,0',
'X':'0,0 7,10|7,0 0,10','Y':'0,0 3.5,4.9 7,0|3.5,4.9 3.5,10','Z':'0,0 7,0 7,1.0 0,9.0 0,10 7,10',
'0':'2,0 4.8,0 6.4,1.8 6.4,8 4.8,10 1.8,10 0,8.2 0,1.8 2,0|1.5,7.3 4.9,2.8',
'1':'0,2 2.3,0 3.1,0 3.1,10|.5,10 5.7,10','2':'0,1.7 2,0 4.9,0 6.4,1.4 6.4,3.7 0,8.9 0,10 6.4,10',
'3':'0,0 5,0 6.4,1.5 6.4,3.6 4.8,5 2,5|4.8,5 6.4,6.6 6.4,8.4 4.8,10 0,10',
'4':'4.3,0 0,5.9 0,6.6 7,6.6|5.2,2.8 5.2,10','5':'6.4,0 0,0 0,5 4.8,5 6.4,6.4 6.4,8.5 4.9,10 0,10',
'6':'5.6,0 2,0 0,2 0,8.4 1.7,10 4.8,10 6.4,8.5 6.4,6.2 4.8,4.9 0,4.9',
'7':'0,0 6.5,0 6.5,.9 2,10','8':'1.6,0 4.8,0 6.4,1.6 6.4,3.6 4.8,5 1.5,5 0,3.6 0,1.6 1.6,0|1.5,5 0,6.5 0,8.4 1.5,10 4.8,10 6.4,8.4 6.4,6.5 4.8,5',
'9':'6.4,5 1.7,5 0,3.6 0,1.4 1.7,0 4.7,0 6.4,1.6 6.4,8.2 4.8,10 .5,10',
'/':'0,10 4.7,0','-':'0,5 3.8,5',':':'0,2 0,2.6|0,7.4 0,8.0','+':'0,5 5,5|2.5,2.5 2.5,7.5',
}
ROUTES={k:[[tuple(map(float,p.split(','))) for p in path.split()] for path in v.split('|')] for k,v in WORDFORMS.items()}
def railtype(text,x,y,height,max_width,stroke=.92,tracking=2.55,slant=.10,stretch=1.):
 """Per-glyph hand drawn paths. Supersample in each segment's bounding box."""
 layout=[]; advance=0.;hx=height/10.
 for ch in text:
  if ch==' ':advance+=4.5;continue
  paths=ROUTES[ch]
  layout.append((advance,paths))
  advance+=max(p[0] for path in paths for p in path)+tracking
 scale=min(hx*stretch,max_width/max(advance,1))
 mask=np.zeros((SH,SW),np.float32)
 for offset,paths in layout:
  for path in paths:
   for (ax,ay),(bx,by) in zip(path,path[1:]):
    a=x+(offset+ax+slant*(10-ay))*scale; b=y+ay*hx
    c=x+(offset+bx+slant*(10-by))*scale; d=y+by*hx
    rad=stroke*min(hx,scale)*.5
    x0=max(0,int(min(a,c)-rad-1));x1=min(SW,int(max(a,c)+rad+2))
    y0=max(0,int(min(b,d)-rad-1));y1=min(SH,int(max(b,d)+rad+2))
    if x0>=x1 or y0>=y1:continue
    u=XX[y0:y1,x0:x1]-a;v=YY[y0:y1,x0:x1]-b; dx=c-a;dy=d-b
    t=shape((u*dx+v*dy)/max(.001,dx*dx+dy*dy)); dist=np.hypot(u-t*dx,v-t*dy)
    m=np.clip(rad+.53-dist,0,1)
    np.maximum(mask[y0:y1,x0:x1],m,out=mask[y0:y1,x0:x1])
 return mask

font='Bahnschrift'
mono='Consolas'
bold='Segoe UI Black'
profiles={
 'Entry': ('ATRIUM', 'NORTH TRANSIT AUTHORITY', 'JUNCTION 03   /   NIGHT SERVICE', 'NTA   //   STATION INDEX   03', (91,243,210),(10,32,31),1.18),
 'Gallery': ('GALLERY', 'UPPER WALK   /   ROUTE A', 'WEST WALK TO THE NORTH LIFT', 'NTA   //   PASSENGER NETWORK', (81,218,248),(12,26,38),1.05),
 'Service': ('SERVICE', 'LOWER DECK   /   ROUTE B', 'FREIGHT RAMP TO THE NORTH LIFT', 'NTA   //   FREIGHT NETWORK', (255,171,66),(38,23,14),1.03),
 'Lift': ('NORTH LIFT', 'EXIT   /   TRANSFER C3', 'GALLERY AND SERVICE INTERCHANGE', 'NTA   //   VERTICAL TRANSIT', (170,233,97),(23,33,16),1.1),
}
def font_lines(*tuples):return lettering(list(tuples))
def rail_arrow(u,v,angle,cx,cy,r):
 u=u-cx;v=v-cy
 z=math.cos(angle)*u+math.sin(angle)*v
 t=-math.sin(angle)*u+math.cos(angle)*v
 return shape(seg(z,t,-r*.51,0,r*.58,0,.013)+seg(z,t,r*.19,-r*.34,r*.58,0,.013)+seg(z,t,r*.19,r*.34,r*.58,0,.013))
def mat_wear():
 d=noise(13,15);f=noise(101,39);g=noise(320,102);dr=noise(196,11)
 streak=smooth((dr*.79+.39*d-.39)*1.8)
 chip=smooth((.69*f+.47*d+.65*g-.50)*1.9)
 return d,f,g,streak,chip
def framecore(p,matte=False):
 palette=dim(p)
 dirt,fine,grit,streak,chip=mat_wear()
 d=box(U,V,.5,.5,.986,.939,.035)
 hull=sb(d,.007)
 inner=sb(box(U,V,.5,.5,.931,.823,.029),.008)
 baffle=sb(box(U,V,.5,.5,.899,.768,.024),.006)
 edge=hull-inner
 col=base((46,52,48),10*dirt+7*fine+6*grit-15*streak)
 col=weighted(col,edge*.67,palette*.29)
 col=weighted(col,shape(edge*chip*.82),[126,118,101])
 col=weighted(col,(inner-baffle)*.90,(18,24,24))
 return col,hull,inner,baffle,dirt,grit,streak,chip
def screws(col,emit=None):
 for u,v in ((.058,.114),(.942,.114),(.058,.884),(.942,.884)):
  r=np.hypot((U-u)*SW/SH,V-v)
  cap=sb(.019-r,.006);socket=sb(box(U,V,u,v,.013,.0048,.001),.003)
  casing=sb(.023-r,.008)-cap
  col=weighted(col,casing*.90,(22,26,23))
  col=weighted(col,cap*.91,(145,139,112))
  col=weighted(col,socket*.84,(37,41,33))
  if emit is not None:emit*=1-(cap*.93)[...,None]
 return col
def route_board(key):
 name,lead,desc,eng,palette,hue,gain=profiles[key]
 col,hull,inner,lens,dirt,grit,streak,chip=framecore(palette)
 palette=dim(palette)
 lit=shape(.81+.09*np.cos(math.tau*U*2.7+.3)+.19*dirt-.29*streak)*lens
 panel=base(hue,7*dirt+4*grit-5*streak)
 panel=weighted(panel,lit*.10,palette)
 col=weighted(col,lens,panel)
 tx=324
 title=railtype(name,tx,132,72,606,1.21,2.4,.15)
 sub=font_lines((lead,tx+4,228,29,640,font),(desc,tx+4,281,21,530,mono))
 meta=font_lines((eng,tx+4,76,22,650,mono))
 idnum={'Entry':'03','Gallery':'A','Service':'B','Lift':'C3'}[key]
 idmask=railtype(idnum,136 if len(idnum)>1 else 155,217,47,105,1.15,2.4,.1)
 sx=U*SW/SH; sy=V
 u=sx-.445
 shield=sb(box(u,sy,0,.476,.548,.522,.049),.008)
 col=weighted(col,shield*.50,palette*.27)
 outline=shield-sb(box(u,sy,0,.476,.517,.480,.041),.008)
 if key=='Entry':
  sym=oval(u,sy,0,.388,.133,.107,.116)*sb(.436-sy,.010)
  sym=np.maximum(sym,seg(u,sy,-.133,.396,-.133,.494,.009)+seg(u,sy,.133,.396,.133,.494,.009))
 elif key=='Gallery':sym=rail_arrow(u,sy,math.pi,0,.384,.230)
 elif key=='Service':sym=rail_arrow(u,sy,math.pi/2,0,.387,.230)
 else:
  sym=rail_arrow(u,sy,-math.pi/2,0,.383,.226)
  sym=shape(sym+seg(u,sy,-.111,.472,-.111,.316,.0034)+seg(u,sy,.111,.472,.111,.316,.0034))
 rule=seg(U,V,.328,.680,.925,.680,.0016)
 # Light guides, tiny registration ticks and service serial remain subordinate to destinations.
 tick=((U>.327)&(U<.463)&(V>.198)&(V<.208))*((np.floor(U*118).astype(int)%3)!=0)
 ink=shape((title*.98+sub*.77+meta*.57+.80*idmask+.35*outline+.91*sym+.52*rule+.67*tick)*(1-chip*.19))
 diffusion=blur(ink.copy(),5)
 col=weighted(col,diffusion*.35,palette)
 col=weighted(col,ink*.97,palette)
 core_hot=title*.23+sym*.13
 em=(lit*.046+ink*.84+diffusion*.28)[...,None]*palette+core_hot[...,None]*np.array([105,94,105])
 em*=lens[...,None]
 return rgba(screws(col,em),hull*(.994-.051*lens)),np.uint8(np.clip(em,0,255))
def map_board():
 pale=(170,199,192);cyan=(101,209,221);amber=(224,164,88);cream=(221,219,168)
 col,hull,inner,lens,dirt,grit,streak,chip=framecore(pale)
 lit=shape(.81+.15*dirt-.19*streak)*lens
 pane=base((22,36,39),7*dirt+4*grit)
 col=weighted(col,lens,pane)
 fields=sb(box(U,V,.501,.564,.785,.528,.014),.006)
 grid=fields*((sb(.003-abs((U*18)%1-.5),.016)+sb(.003-abs((V*20)%1-.5),.016))*.99)
 shell=fields-sb(box(U,V,.501,.564,.773,.512,.010),.006)
 col=weighted(col,(grid*.38+shell*.48),(88,113,107))
 # Same route topology as the map: western top gallery; central down ramp and eastern rise rejoin at the north lift.
 pathA=[(.506,.762),(.384,.700),(.238,.660),(.238,.457),(.376,.374),(.50,.371)]
 pathB=[(.506,.762),(.586,.719),(.651,.670),(.651,.485),(.754,.440),(.754,.407),(.636,.371),(.50,.371)]
 def route(points):
  s=np.zeros_like(V)
  for a,b in zip(points,points[1:]):s=np.maximum(s,seg(U,V,*a,*b,.0044))
  for u,v in points[1:-1]:s=np.maximum(s,circle(U,V,u,v,.0059))
  return s
 a=route(pathA); b=route(pathB)
 same=shape(seg(U,V,.50,.371,.50,.313,.0064)+circle(U,V,.506,.762,.012)+circle(U,V,.50,.311,.008))
 title=railtype('NORTH CORE',129,102,43,680,1.12)+font_lines(('NTA  //  ATRIUM INTERCHANGE  03',137,166,21,620,mono))
 aside=font_lines(('A / GALLERY',265,418,23,680,mono),('B / SERVICE',695,359,21,650,mono),('YOU ARE HERE',530,540,19,640,mono),('NORTH LIFT',531,230,21,710,mono),('N',790,218,23,670,mono))
 legend=font_lines(('A   UPPER WALK',136,604,24,650,mono),('B   FREIGHT DECK',535,604,23,650,mono))
 col=weighted(col,shape(title*.94+aside*.75+legend*.67),pale)
 col=weighted(col,shape(a),cyan);col=weighted(col,shape(b),amber);col=weighted(col,shape(same),cream)
 em=(.11*lit+.39*title+.39*aside+.20*legend)[...,None]*dim(pale)+.45*a[...,None]*dim(cyan)+.45*b[...,None]*dim(amber)+.53*same[...,None]*dim(cream)
 em*=lens[...,None]*(1-chip*.24)[...,None]
 return rgba(screws(col,em),hull*(.994-.051*lens)),np.uint8(np.clip(em,0,255))
def notices():
 alpha=np.zeros_like(V);temp=np.zeros((SH,SW,3),np.float32)
 grain=noise(180); broadAge=noise(9,15);dust=noise(34,41)
 papers=[
  ((.49,.289,.817,.393),-.084,(183,183,148),[('SHIFT 03',83,113,62,760,font),('NIGHT ACCESS ONLY',86,180,27,590,mono),('REPORT AT 18:00',87,234,25,550,mono)]),
  ((.502,.568,.828,.421),.094,(191,152,125),[('ORDER  031',82,317,53,750,font),('KEEP SHUT',87,381,42,700,font),('AFTER USE',89,430,45,750,font),('FREIGHT BULKHEAD',92,506,22,590,mono)]),
  ((.499,.826,.727,.214),-.061,(153,174,157),[('LINE  D-9',112,585,49,720,font),('FILTER SERVICE',124,652,28,600,mono)])
 ]
 for i,(r,ang,c,words) in enumerate(papers):
  x,y,w,h=r
  r0=box(U+.016*noise(48,22),V+.014*noise(66,33),x,y,w,h,.014)
  split=smooth((noise(32,44)+.42*noise(127)-.28)*2)*np.exp(-((r0-.013)/.028)**2)
  mask=sb(r0-split*.038,.006)
  m=font_lines(*words)
  tarnish=smooth((broadAge*.8+grain*.59-.04)*1.4)
  col=base(c,8*broadAge+9*grain-36*tarnish-27*split)
  col=weighted(col,m*mask*(1-.41*shape(tarnish))*.93,(33,37,29))
  pad=sb(box(U,V,x+w*.31,y-h*.39,.108,.075,.015),.008)
  col=weighted(col,pad*.47,(124,104,75))
  mask=np.maximum(mask,pad*.84)
  a=twist(mask,0.,ang)*.98
  col=np.stack([twist(col[:,:,j],0.,ang) for j in range(3)],2)
  temp=temp*(1-a[...,None])+col*a[...,None]
  alpha=alpha*(1-a)+a
 return rgba(temp/np.maximum(alpha[...,None],.003),alpha),np.zeros((SH,SW,3),np.uint8)
def maintenance():
 d=box(U+.007*noise(69,28),V+.004*noise(70,34),.5,.5,.969,.872,.030)
 m=sb(d,.006)
 d0,fine,g,s,chip=mat_wear()
 col=base((137,158,113),13*d0+12*fine+9*g-26*s)
 border=np.exp(-((d-.014)/.016)**2)
 col=weighted(col,border*.64,[55,70,44])
 inner=sb(box(U,V,.5,.5,.872,.721,.019),.009)
 col=weighted(col,inner*.47,[172,177,142])
 u=U-.174
 water=shape(oval(u*SW/SH,V,0,.427,.121,.133,.11)*sb(V-.30,.008)+seg(u,V,-.066,.406,0,.265,.008)+seg(u,V,0,.265,.067,.407,.008))
 l=railtype('LOOP D-9',262,135,58,530,1.16)+font_lines(('FILTER / BYPASS',268,212,37,670,font),('COLD RETURN   //   SECTION 03',268,314,22,580,mono),('ISOLATE BEFORE SERVICE',268,354,20,530,mono))
 sl=seg(U,V,.273,.221,.917,.221,.002)+seg(U,V,.273,.659,.917,.659,.002)
 col=weighted(col,shape((l*.91+water*.83+sl*.78)*(1-chip*.60)),(34,46,36))
 col=weighted(col,border*chip*.63,[67,56,28])
 return rgba(screws(col),m),np.zeros((SH,SW,3),np.uint8)
# Supplementary strips fill unused space on the existing atlas, not more texture allocations.
strips={
 'West':('WEST WALK','NORTH CORE  /  A', (76,216,239),'none'),
 'Upper':('GALLERY','UPPER WALK  /  A', (76,216,239),'left'),
 'Lower':('FREIGHT','LOWER RAMP  /  B', (255,159,61),'down'),
 'Kiosk':('TRANSIT 03','TRANSIT DIRECTORY', (255,177,71),'none'),
 'Exit':('EXIT','NORTH LIFT  /  C3', (157,233,108),'up'),
 'Landing':('LOWER DECK','RAMP ACCESS', (153,207,213),'down'),
}
def route_strip(key):
 title,serial,palette,arrow=strips[key]; palette=dim(palette)
 dirt=noise(13,7);fine=noise(202,40);streak=noise(94,8)
 inner=sb(box(U,V,.5,.5,.984,.930,.014),.008)
 face=base((14,22,27),4.4*dirt+3.1*fine-4.9*np.maximum(0,streak))
 edge=sb(box(U,V,.5,.5,.976,.888,.011),.008)-sb(box(U,V,.5,.5,.970,.834,.004),.008)
 face=weighted(face,.72*edge,(62,76,77))
 left=.12 if arrow!='none' else .042
 t=railtype(title,left*SW,SH*.272,SH*.48,SW*(.53-left),1.27,2.55,.13,1.58)
 detail=railtype(serial,SW*.575,SH*.38,SH*.224,SW*.388,1.13,2.5,0,1.37)
 u=(U-.066)*SW/SH;v=V-.52
 icon=rail_arrow(u,v,{'left':math.pi,'down':math.pi/2,'up':-math.pi/2}.get(arrow,0),0,0,.373) if arrow!='none' else 0
 bars=sb(box(U,V,.547,.52,.002,.45,0),.006)
 k=np.clip((t+.66*detail+icon+bars*.4)*(1-.14*np.maximum(streak,0)),0,1)
 halo=blur(k.copy(),4)
 face=weighted(face,k+.11*halo*(1-k),palette)
 e=(k*.92+.28*halo)[...,None]*palette
 return rgba(face,inner),np.uint8(np.clip(e,0,255))
def hazard():
 # Seamless silica grit and real shallow ramp profiles; UV is mass repeat with no seam.
 stripes=sb(np.cos((U+V)*math.tau*2.0)-.16,.112)
 rr=np.hypot((U*7%1)-.5,(V*7%1)-.5)
 at=shape((.315-rr)/.13);d0=noise(15); fine=noise(166);grain=noise(437)
 worn=smooth((.68*d0+.62*fine+.33*grain-.42)*2.1)
 col=base((44,47,41),8*grain+7*fine+16*worn)
 col=weighted(col,stripes*(1-worn*.61),(183,138,34))
 col=weighted(col,at*.13,[126,121,88])
 h=at*1.73+.16*grain+.39*stripes-.19*worn
 dx=(np.roll(h,1,1)-np.roll(h,-1,1))*.68;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.68
 z=1/np.sqrt(1+dx*dx+dy*dy)
 norm=np.stack(((dx*z*.5+.5)*255,(dy*z*.5+.5)*255,(z*.5+.5)*255),2)
 return np.uint8(np.clip(col,0,255)),np.uint8(norm)
N=2048
layout={
 'Entry':(16,16,1000,392),'Gallery':(1040,16,1000,392),
 'Service':(16,432,1000,392),'Lift':(1040,432,1000,392),
 'RouteMap':(16,848,1000,704),'TransitNotices':(1040,848,576,784),'Maintenance':(16,1576,878,448),
}
layout.update({'West':(920,1656,1072,64),'Upper':(920,1736,1072,64),'Lower':(920,1816,1072,64),
 'Kiosk':(920,1896,1072,64),'Exit':(920,1976,1072,64),'Landing':(1640,852,392,68)})
atlas=np.zeros((N,N,4),np.uint8);emit=np.zeros((N,N,3),np.uint8);out={}
for name,(x,y,w,h) in layout.items():
 use(w,h)
 p,e=route_board(name) if name in profiles else route_strip(name) if name in strips else map_board() if name=='RouteMap' else notices() if name=='TransitNotices' else maintenance()
 atlas[y:y+h,x:x+w]=p
 emit[y:y+h,x:x+w]=e
 out[name]=(p,e)
 print(name,int(p[:,:,3].max()),int(e.max()),flush=True)
use(512,512)
floor,normal=hazard()
def tex(name,img,template,diff=False,normalmap=False,size=2048):
 p=root/(name+'.png');png(p,img)
 s=re.sub(r'^guid: .+',f'guid: {uid(name)}',template.read_text(),count=1,flags=re.M)
 s=re.sub(r'maxTextureSize: \d+',f'maxTextureSize: {size}',s)
 s=s.replace('filterMode: 1','filterMode: 2').replace('streamingMipmaps: 0','streamingMipmaps: 1')
 s=s.replace('alphaIsTransparency: 0','alphaIsTransparency: 1') if diff else s
 if size==512:
  s=s.replace('alphaUsage: 1','alphaUsage: 0')
  for a in ('wrapU','wrapV','wrapW'):s=s.replace(a+': 1',a+': 0')
 if normalmap:s=s.replace('sRGBTexture: 1','sRGBTexture: 0')
 p.with_suffix('.png.meta').write_text(s)
tex('ATX_RouteAtlas',atlas,parent/'CS_Sign_P7_Base.png.meta',True)
tex('ATX_RouteEmission',emit,parent/'CS_Sign_P7_Emission.png.meta')
tex('ATX_HazardColor',floor,parent/'CS_Pavement_Base.png.meta',size=512)
tex('ATX_HazardNormal',normal,parent/'CS_Pavement_Normal.png.meta',normalmap=True,size=512)
def link(mat,slot,n,t):
 sx,sy,ox,oy=t
 pat=r'(- '+slot+r':\n        m_Texture: )\{[^\n]+\}\n        m_Scale: \{[^\n]+\}\n        m_Offset: \{[^\n]+\}'
 def patch(m):
  asset=f'{{fileID: 2800000, guid: {uid(n)}, type: 3}}' if n else '{fileID: 0}'
  return m[1]+f'{asset}\n        m_Scale: {{x: {sx:.9f}, y: {sy:.9f}}}\n        m_Offset: {{x: {ox:.9f}, y: {oy:.9f}}}'
 mat,count=re.subn(pat,patch,mat)
 assert count==1,slot
 return mat
def save_mat(name,template,mat):
 mat=re.sub(r'm_Name: [^\n]+','m_Name: '+name,mat,count=1)
 mat=re.sub(r'(?<=--- !u!114 &)\d+',str(4805419164381733856+sum(name.encode())),mat)
 p=root/(name+'.mat');p.write_text(mat)
 s=(parent/(template+'.mat.meta')).read_text()
 p.with_suffix('.mat.meta').write_text(re.sub(r'^guid: .+','guid: '+uid(name+'.mat'),s,count=1,flags=re.M))
for key,(x,y,w,h) in layout.items():
 uv=((w-1)/N,(h-1)/N,(x+.5)/N,(N-y-h+.5)/N)
 templ=(parent/'CS_Sign_P7.mat').read_text()
 for slot,n in [('_BaseMap','ATX_RouteAtlas'),('_MainTex','ATX_RouteAtlas'),('_EmissionMap','ATX_RouteEmission')]:
  templ=link(templ,slot,n,uv)
 gains={'Entry':1.25,'Gallery':1.16,'Service':1.07,'Lift':1.1,'RouteMap':.88}
 gain=gains.get(key,1.18 if key in strips else 0)
 if gain:
  templ=re.sub(r'^  m_Shader: [^\n]+','  m_Shader: {fileID: 4800000, guid: '+uid('AtriumRouteDiffuser.shader')+', type: 3}',templ,count=1,flags=re.M)
  templ=re.sub(r'  m_ValidKeywords:[^\n]*(?:\n  - [^\n]*)*','  m_ValidKeywords: []',templ,count=1)
  templ=templ.replace('    m_Floats:\n','    m_Floats:\n    - _Gain: '+str(gain)+'\n',1)
  templ=templ.split('--- !u!114 &',1)[0].rstrip()+'\n'
 else:
  templ=templ.replace('  - _EMISSION\n','')
 templ=templ.replace('_Cull: 2','_Cull: 0').replace('_Smoothness: 0.37','_Smoothness: '+('0.39' if gain else '0.29'))
 save_mat('ATX_'+key,'CS_Sign_P7',templ)
t=(parent/'CS_PatchDeck.mat').read_text()
for slot,n in [('_BaseMap','ATX_HazardColor'),('_MainTex','ATX_HazardColor'),('_BumpMap','ATX_HazardNormal'),('_MetallicGlossMap',None),('_OcclusionMap',None)]:
 t=link(t,slot,n,(1,1,0,0))
for k,v in [('_Metallic',.12),('_Smoothness',.48),('_BumpScale',.84)]:t=re.sub(r'  - '+k+r': [^\n]+',f'  - {k}: {v}',t)
t=t.replace('  - _METALLICSPECGLOSSMAP\n','').replace('  - _OCCLUSIONMAP\n','')
save_mat('ATX_TactileHazard','CS_PatchDeck',t)
# Contact proof with signage visibly coloured, alpha composited against dark blockwork. No Unity launch.
use(1728,1518)
g=base((28,32,35),8*noise(36,21)+5*noise(178,127)+3*noise(400,344))
pvs={'Entry':(40,40,805),'Gallery':(889,40,804),'Service':(40,398,805),'Lift':(889,398,804),
     'RouteMap':(47,771,690),'TransitNotices':(807,832,353),'Maintenance':(1219,825,435)}
for k,(x,y,w) in pvs.items():
 p,e=out[k];iw=p.shape[1];ih=p.shape[0];h=round(w*ih/iw)
 rows=np.minimum((np.arange(h)*ih/h).astype(int),ih-1);cols=np.minimum((np.arange(w)*iw/w).astype(int),iw-1)
 a=p[rows[:,None],cols[None,:]].astype('float32'); light=e[rows[:,None],cols[None,:]].astype('float32')
 opacity=shape(a[:,:,3]/255.)
 sharp=np.clip(a[:,:,:3]*.71+light*.64*(1+profiles.get(k,(0,))[-1]),0,255)
 c=g[y:y+h,x:x+w]
 g[y:y+h,x:x+w]=c*(1-opacity[...,None])+sharp*opacity[...,None]
g[1125:1455,1264:1594]=floor[(np.arange(330)*512//330)[:,None],(np.arange(330)*512//330)[None,:]]
png(proof,np.uint8(np.clip(g,0,255)))
print(proof,flush=True)
