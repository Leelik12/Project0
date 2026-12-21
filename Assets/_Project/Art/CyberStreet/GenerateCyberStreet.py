from pathlib import Path
import ctypes as wapi, math, struct, zlib, re, uuid, numpy as np
root=Path('Assets/_Project/Art/CyberStreet')
preview=Path('Logs/LevelDesignReview/CyberStreetMaterialProof.png')
root.mkdir(exist_ok=True)
def guid(n):return uuid.uuid5(uuid.NAMESPACE_URL,'project-zero/cyber-street/v1/'+n).hex
folder=Path('Assets/_Project/Art/Atrium.meta').read_text()
Path(str(root)+'.meta').write_text(re.sub(r'^guid: .+',f'guid: {guid("Folder")}',folder,flags=re.M))
matbase=Path('Assets/_Project/Art/Atrium/AT_Alloy.mat').read_text()
matmeta=Path('Assets/_Project/Art/Atrium/AT_Alloy.mat.meta').read_text()
texbase=Path('Assets/ThirdParty/FencesPack/Textures/normal maps/NormalBlueMetal.png.meta').read_text().split('AssetOrigin:')[0]
def png(path,im):
 im=np.ascontiguousarray(im,dtype=np.uint8)
 h,w,n=im.shape
 def piece(t,x):return struct.pack('>I',len(x))+t+x+struct.pack('>I',zlib.crc32(t+x)&0xffffffff)
 dat=b''.join(b'\0'+r.tobytes() for r in im)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+piece(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if n==3 else 6,0,0,0))+piece(b'IDAT',zlib.compress(dat,6))+piece(b'IEND',b''))
def shape(v):
 return np.clip(v,0,1)
def smooth(v):
 a=shape(v);return a*a*(3-2*a)
def sb(d,band=.003):return smooth(d/band+.5)
def box(x,y,a,b,w,h,r=0):
 u=np.abs(x-a)-w/2+r;v=np.abs(y-b)-h/2+r
 return r-(np.sqrt(np.maximum(u,0)**2+np.maximum(v,0)**2)+np.minimum(np.maximum(u,v),0))
n=1024; tau=math.tau
Y,X=np.mgrid[0:n,0:n].astype('float32');x=(X+.5)/n; y=1-(Y+.5)/n
rng=np.random.default_rng(20661705)
def tile_noise(n0,m0=None):
 m0=n0 if m0 is None else m0
 a=rng.uniform(-1,1,(m0,n0)).astype('float32')
 ix=(X*n0/n).astype('int32');iy=(Y*m0/n).astype('int32')
 dx=smooth(X*n0/n-ix);dy=smooth(Y*m0/n-iy)
 z=(a[iy,ix]*(1-dx)+a[iy,(ix+1)%n0]*dx)*(1-dy)+(a[(iy+1)%m0,ix]*(1-dx)+a[(iy+1)%m0,(ix+1)%n0]*dx)*dy
 return z
base0=tile_noise(6);base1=tile_noise(19);base2=tile_noise(56);base3=tile_noise(153);base4=tile_noise(320)
brush=tile_noise(18,290); grit=rng.normal(0,.27,(n,n)).astype('float32')
def weighted(rgb,m,c):
 return rgb*(1-m[...,None])+np.array(c,dtype='float32')*m[...,None]
def base(c,detail):
 return np.array(c,dtype='float32')[None,None,:]+detail[...,None]
grit=rng.normal(0,.29,(n,n)).astype('float32')
silt=tile_noise(420); drip=tile_noise(88,5); scr=tile_noise(366,33)
rubble=tile_noise(771); dust=tile_noise(96)
def pav():
 ux=x+.024*base1+.012*base2;uy=y+.027*base1-.012*base2
 # Dressed old membrane and four layers of patched substrate, with tar seams and aggregate on the lip.
 p1=box(ux,uy,.27,.68,.413,.382,.063)
 p2=box(ux+.055*(y-.74),uy,.719,.797,.324,.267,.038)
 p3=box(ux,uy+.2*(x-.6),.741,.329,.367,.276,.021)
 p4=box(ux,uy,.341,.227,.427,.212,.048)
 patch=np.maximum.reduce((p1,p2,p3,p4))
 m=sb(patch,.014);tar=np.exp(-(patch/.007)**2)*.75
 scar=np.exp(-(np.abs(np.sin((x*4.0+y*1.9+base0*.075+base1*.047+base2*.013)*tau))/.028)**2)
 scar*=smooth((base0+base1*.72+.14)*2.5)*.81
 chip=smooth((rubble+base4*.57+grit*.89-.24)*2)*.85
 stones=(chip-.28)*13+4.0*grit
 bright=base((90,96,98), 6.4*base0+9.3*base1+3.9*base2+5.1*base3+4.4*base4+stones)
 col=weighted(bright,m*.69,(65,72,76))
 col+=((.33+base4*.21)*chip*10+4*scr+6*p1)[...,None]
 col=weighted(col,shape(tar*.73+scar*.53),(31,39,42))
 stain=smooth((base0-.34+dust*.21)*1.9)
 pool=smooth((tile_noise(5)+.52*tile_noise(24)-.50)*1.67)
 col=weighted(col,stain*.37,(79,64,55))
 col=weighted(col,pool*.36,(43,50,53))
 height=1.6*m+.35*stones/14-.94*scar-.62*tar+.14*dust+.18*silt
 rough=.84-.44*pool-.30*tar+base2*.06
 M=.015+.024*chip; AO=.91-.20*tar-.16*scar-.12*pool
 return col,height,rough,M,AO
def deck():
 ux=x+.007*base1+.003*base2
 flat=1-sb(box(ux,y,.47,.552,.861,.625,.038),.014)
 wel=sb(box(ux,y,.47,.552,.893,.656,.045),.009)-(1-flat)
 col=base((89,98,101),8.0*base0+6.6*base1+4*base3+6.2*base4+10*grit+13*brush)
 col=weighted(col,(1-flat)*.75,(104,112,112))
 col=weighted(col,wel*.77,(48,56,52))
 treadX=x*28%1;treadY=y*28%1;k=(np.floor(x*28)+np.floor(y*28))%2
 tread=sb(box((treadX-.5)*.7+(2*k-1)*(treadY-.5)*.71,(treadX-.5)*.71-(2*k-1)*(treadY-.5)*.70,0,0,.52,.107,.041),.13)*(1-flat)
 col+=(tread*9-.06*scr)[...,None]
 slotbase=sb(box(x,y,.5,.122,.758,.102,.017),.009)
 slot=sb(box((x*24)%1,y,.5,.122,.36,.078,.009),.021)*slotbase
 col=weighted(col,slotbase*.68,(64,76,80));col=weighted(col,slot*.94,(17,25,26))
 screw=np.zeros_like(x)
 for r in (.277,.815):
  for q in (.090,.256,.499,.651,.856):
   d=np.hypot((x-q)*1.05,y-r)
   cap=sb(.011-d,.004); socket=sb(.0038-np.maximum(np.abs(x-q)*.79,np.abs(y-r)),.002)
   col=weighted(col,cap*.91,(145,151,145))
   col=weighted(col,socket*.69,(49,54,49))
   screw+=cap*.74-socket*.58
 narrow=sb(box(x,y,.503,.806,.893,.016,.005),.007)
 residue=narrow*smooth((base0+.8*base4+grit-.04)*1.3)
 col=weighted(col,residue*.69,(134,115,74))
 h=1.94*(1-flat)-.65*wel+.70*tread-.91*slot+screw+.28*base3
 return col,h,.74-.18*tread-.12*wel-.24*residue,.33+.38*tread+.18*screw,.95-.24*wel-.46*slot
def steel(ocher):
 col0=(142,99,51) if ocher else (55,110,110)
 col1=(98,65,41) if ocher else (41,78,82)
 noise=15*base0+7*base1+4.4*base2+2.6*base3+3.2*base4+7*drip+3.6*grit
 col=base(col0,noise)
 edges=sb(box(x,y,.5,.5,.975,.968,.022),.0035)
 seam=1-edges
 col=weighted(col,seam*.86,col1)
 h=1.58*edges+.20*base3+.11*base4
 rough=.61+.12*drip+.05*base1
 M=np.full_like(x,.11); AO=.82+.17*edges
 # Scars shaped by the sheet perimeter, strap abrasion, or flaking around base damp.
 d=np.minimum.reduce((x,1-x,y,1-y))
 path=sb(box(x+.035*base2,y,.622,.725,.646,.004,.002),.007)
 flake=smooth((.39*base0+.59*base2+.71*base4+.26*grit-.48)*2.5)
 bare=shape(path*.65+flake*(.10+1.06*np.exp(-((d-.016)/.025)**2)+.78*np.exp(-((y-.08)/.095)**2)))
 rust=shape(bare*(.46+.47*base1+.71*drip-.23))
 under=shape(bare*1.53-rust*.63)
 col=weighted(col,under,(154,142,108))
 col=weighted(col,bare*.58,(79,94,96))
 col=weighted(col,rust*.86,(119,67,40))
 M+=bare*.65;h-=bare*.70;rough+=rust*.26
 # Two old labels: uneven surviving paper, torn foil, imperfect print and glue residue.
 for ix,iy,tw,th,tilt in [( .29,.67,.19,.19,-.12),(.74,.253,.25,.125,.061)]:
  u=(x-ix)*math.cos(tilt)+(y-iy)*math.sin(tilt)
  v=-(x-ix)*math.sin(tilt)+(y-iy)*math.cos(tilt)
  z=box(u+.009*base4,v+.007*base2,0,0,tw,th,.008)
  tear=smooth((.81*base2+.45*base3+.40*base4+.39*grit+.18)*1.25)
  glue=sb(z+.008,.006)*.50
  paper=sb(z-.004,.0035)*tear*shape((u+tw*.52)/(tw*.26))
  col=weighted(col,glue*.50,(117,99,75))
  col=weighted(col,paper*.93,(177,161,120))
  rpm=sb(box(u,v,-.009,th*.19,tw*.70,th*.115,.001),.003)*paper
  col=weighted(col,rpm*.78,(49,56,49))
  bars=(np.sin((u+tw*.5)*394)+.48*np.sin(u*751)>.16)*sb(box(u,v,-.005,-th*.097,tw*.68,th*.225,.002),.002)*paper
  col=weighted(col,bars*.71,(44,50,45));h+=paper*.39;rough+=paper*.37;M-=paper*.04
 # Fasteners in the panel frame.
 for i in (.055,.945):
  for j in (.070,.93):
   d=np.hypot(x-i,y-j)
   bolt=sb(.012-d,.006);socket=sb(.006-np.maximum(np.abs(x-i)*.54,np.abs(y-j)),.0015)
   col=weighted(col,bolt*.84,(128,133,128));col=weighted(col,socket*.76,(52,55,49))
   M+=bolt*.50;h+=bolt*.52-socket*.42
 return col,h,rough,M,AO
def lacquer():
 d=np.minimum(1-(x*3%1),x*3%1)
 seam=1-smooth((d-.013)/.017)
 smears=smooth((.77*tile_noise(9,24)+.79*tile_noise(38,59)-.38)*1.52)
 runs=smooth((1.24*tile_noise(140,12)+.48*base1-.42)*1.28)*shape((.95-y)*1.81)
 film=smooth((.68*base0+.42*tile_noise(22)+.38*drip-.43)*2)
 dusty=smooth((.66*base1+.64*base4+.76*smears-.37)*1.34)
 col=base((52,62,65),12*base0+4*base1+5*brush+2.2*base4+3.2*grit)
 col=weighted(col,smears*.44,(75,80,74))
 col=weighted(col,runs*.46,(90,78,66))
 col=weighted(col,film*.47,(40,51,54))
 col=weighted(col,seam*.67,(20,27,29))
 return col,1.3*(1-seam)+.16*base3-.42*runs+.14*grit,.21+.49*dusty+.44*runs+.17*seam-.12*film,.16+.15*film,.92-.26*seam-.18*runs
from ctypes import wintypes as W
gdi=wapi.windll.gdi32
for api,res,args in (
 ('CreateCompatibleDC',W.HDC,[W.HDC]),('CreateDIBSection',W.HBITMAP,[W.HDC,wapi.c_void_p,W.UINT,wapi.POINTER(wapi.c_void_p),W.HANDLE,W.DWORD]),
 ('SelectObject',W.HANDLE,[W.HDC,W.HANDLE]),('DeleteObject',W.BOOL,[W.HANDLE]),('DeleteDC',W.BOOL,[W.HDC]),
 ('CreateFontW',W.HFONT,[wapi.c_int]*5+[W.DWORD]*8+[W.LPCWSTR]),('SetBkMode',wapi.c_int,[W.HDC,wapi.c_int]),
 ('SetTextColor',W.DWORD,[W.HDC,W.DWORD]),('TextOutW',W.BOOL,[W.HDC,wapi.c_int,wapi.c_int,W.LPCWSTR,wapi.c_int]),
 ('GdiFlush',W.BOOL,[])):
 f=getattr(gdi,api);f.restype=res;f.argtypes=args
SW,SH=1024,344
YY,XX=np.mgrid[0:SH,0:SW].astype('float32'); U=(XX+.5)/SW; V=(YY+.5)/SH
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
profiles=[
 ('P7','УЗЕЛ П-7','ТЕХКАНАЛ / ДОСТУП ПО ПРОПУСКУ','C / 1703','НЕ ВСКРЫВАТЬ', (187,129,70),(231,175,101),'fan'),
 ('Sub01','ПОДВАЛ −01','СЕРВЕРЫ / ЦЕХ ВОССТАНОВЛЕНИЯ','B / 1501','СМЕНА 04', (145,170,155),(159,199,175),'branch'),
 ('Atrium','АТРИУМ / 03','ГАЛЕРЕЯ / НИЖНИЙ ГРУЗОВОЙ МАРШРУТ','A / 0301','ВХОД С ЮГА', (156,176,112),(185,212,120),'arc'),
 ('Exchange','ОБМЕННИК','ЧИПЫ / ИНСТРУМЕНТ / ЗАПЧАСТИ','24 / Ч','РУЧНАЯ СБОРКА', (183,104,144),(229,120,165),'trade')
]
def sign(row):
 name,title,sub,serial,footer,printed,lit,icon=row
 hull=sb(box(U,V,.5,.5,.987,.955,.058),.009)
 lens=sb(box(U,V,.5,.5,.927,.806,.035),.010)
 aperture=sb(box(U,V,.5,.5,.89,.73,.021),.010)
 lint=tile_noise(193,117)[22:22+SH]
 age=tile_noise(35,21)[22:22+SH]
 crinkle=tile_noise(159,12)[20:20+SH]
 film=smooth((.62*age+.58*lint-.18)*.90)
 leak=shape(1-.46*(U-.47)**2-.22*(V-.4)**2-.10*U-.28*(V-.5)**2+age*.16)
 leak*=.92-.51*smooth((crinkle-.14)*1.3)*shape((V+.1))*(.12+film*.77)
 titlem=lettering([(title,235,88,103,620,'Bahnschrift'),(sub,241,208,29,500,'Consolas')])
 small=lettering([(serial,248,39,22,650,'Consolas'),('ВЫСОТНАЯ СЕТЬ / ГОРОДСКИЕ СИСТЕМЫ',482,41,20,600,'Consolas'),(footer,244,268,22,600,'Consolas')])
 # Left shield is stencilled over a cast metal numbered tile; visually distinct family icons.
 u=(U-.138)*3.2;v=V-.50;rr=np.hypot(u,v);rad=np.arctan2(v,u)
 emblem=sb(.282-rr,.010)-sb(.256-rr,.014)
 if icon=='fan':
  blade=sb(.176-rr,.012)*sb(rr-.059,.011)*sb(np.cos(rad*3-(rr-.04)*19)-.20,.14)
  body=blade+sb(.048-rr,.012)
 elif icon=='branch':
  stem=sb(box(u,v,0,-.013,.028,.29,.007),.010)
  blade1=sb(box((u+v)*.707,(v-u)*.707,-.056,-.035,.035,.207,.007),.010)
  blade2=sb(box((u-v)*.707,(u+v)*.707,.059,-.035,.035,.202,.007),.010)
  body=np.maximum.reduce((stem,blade1,blade2))
 elif icon=='trade':
  body=np.maximum(sb(box(u,v,0,-.031,.235,.034,.009),.010),sb(box(u,v,0,.063,.193,.026,.008),.010))
  for k in (-1,1):
   body=np.maximum(body,sb(box((k*u+v)*.707,(v-k*u)*.707,.072,.020,.040,.142,.006),.008))
 else:
  body=(sb(.165-rr,.011)-sb(.129-rr,.011))*sb(.052-v,.012)+sb(box(abs(u),v,.122,.089,.030,.091,.005),.010)
 left=shape(emblem*.75+body)
 bars=sb(box(U,V,.115,.831,.126,.037,.005),.008)*(np.sin(U*423)>0)
 rules=shape(sb(box(U,V,.564,.761,.665,.006,.003),.003)+sb(box(U,V,.567,.217,.670,.007,.003),.003))
 chip=smooth((.56*lint+.63*age-.38)*2.1)*.62+smooth((crinkle-.49)*1.2)*.34
 ink=shape((titlem+left*.81)*(1-chip*.61))
 metadata=shape((small*.68+rules*.45+bars*.70)*(1-chip*.42))
 haze=leak*aperture
 steelCol=base((45,48,46),7*lint+9*crinkle+8*age)
 steelCol=weighted(steelCol,lens*.91,(21,23,27))
 steelCol=weighted(steelCol,haze*.38,np.array(printed)*.42)
 steelCol=weighted(steelCol,ink*.93,np.array(printed)*.89)
 steelCol=weighted(steelCol,metadata*.78,np.array(printed)*.86)
 emission=np.zeros_like(steelCol)
 emission+=np.array(lit)*(.21*haze+.66*ink*(.80+.20*leak)+.29*metadata)[...,None]
 for k,z in [( .064,.131),( .936,.132),( .064,.868),( .936,.871)]:
  sd=np.sqrt(((U-k)*3.2)**2+(V-z)**2)
  screw=sb(.024-sd,.007);slot=sb(box(U,V,k,z,.011,.004,.001),.003)
  steelCol=weighted(steelCol,screw*.94,(130,132,115));steelCol=weighted(steelCol,slot*.85,(38,40,36))
  emission*=1-(screw*.66)[...,None]
 alpha=(.99-lens*.074)*hull
 color=np.concatenate([np.clip(steelCol,0,255), np.clip(alpha*255,0,255)[...,None]],2)
 return np.uint8(color),np.uint8(np.clip(emission,0,255))
def tex(nm,maps,mode):
 path=root/(nm+'.png'); png(path,maps)
 ft=re.sub(r'^guid: .+',f'guid: {guid(nm)}',texbase,count=1,flags=re.M)
 for i,j in [('maxTextureSize: 2048','maxTextureSize: 1024'),('sRGBTexture: 0','sRGBTexture: '+str(int(mode in ('Base','SignBase','Emission')))),
             ('textureType: 1','textureType: '+str(int(mode=='Normal'))),('alphaUsage: 1','alphaUsage: '+str(int(mode in ('Mask','SignBase')))),
             ('aniso: 1','aniso: 4'),('compressionQuality: 50','compressionQuality: 78'),('nPOTScale: 1','nPOTScale: 0')]:
  ft=ft.replace(i,j)
 if mode in ('SignBase','Emission'):
  for a in ('wrapU','wrapV','wrapW'):
   ft=ft.replace(a+': 0',a+': 1')
 Path(str(path)+'.meta').write_text('\n'.join(l.rstrip() for l in ft.splitlines())+'\n')

def material(nm,suffixes,sign=False):
 mat=matbase.replace('AT_Alloy',nm)
 if sign: mat=mat.replace('  - MOTIONVECTORS','  - MOTIONVECTORS\n  - SHADOWCASTER')
 mat=mat.replace('  - _NORMALMAP','  - _EMISSION\n  - _SURFACE_TYPE_TRANSPARENT' if sign else '  - _METALLICSPECGLOSSMAP\n  - _NORMALMAP\n  - _OCCLUSIONMAP')
 mat=re.sub(r'(?<=--- !u!114 &)\d+',str(4805419164381733856+sum(nm.encode())),mat)
 for slot,suffix in suffixes:
  pat=r'(- '+slot+r':\n        m_Texture: )\{[^\n]+\}'
  mat,k=re.subn(pat,r'\1{fileID: 2800000, guid: '+guid(nm+'_'+suffix)+', type: 3}',mat);assert k==1
 if sign:
  mat=re.sub(r'(- _BumpMap:\n        m_Texture: )\{[^\n]+\}',r'\1{fileID: 0}',mat)
  for a,b in [('m_CustomRenderQueue: -1','m_CustomRenderQueue: 3000'),('RenderType: Opaque','RenderType: Transparent'),
              ('_CastShadows: 1','_CastShadows: 0'),('_DstBlend: 0','_DstBlend: 10'),('_DstBlendAlpha: 0','_DstBlendAlpha: 10'),
              ('_SrcBlend: 1','_SrcBlend: 5'),('_Surface: 0','_Surface: 1'),('_ZWrite: 1','_ZWrite: 0'),
              ('_Metallic: 0.74','_Metallic: 0.05'),('_Smoothness: 0.65','_Smoothness: 0.37'),
              ('_EmissionColor: {r: 0, g: 0, b: 0, a: 1}','_EmissionColor: {r: 0.9, g: 0.9, b: 0.9, a: 1}')]:
   mat=mat.replace(a,b)
 else:
  mat=mat.replace('_Smoothness: 0.65','_Smoothness: 1').replace('_Metallic: 0.74','_Metallic: 1')
  mat=mat.replace('_BumpScale: 0.19','_BumpScale: 0.85').replace('_OcclusionStrength: 1','_OcclusionStrength: 0.73')
 mat=re.sub(r'_BaseColor: \{[^\n]+\}','_BaseColor: {r: 1, g: 1, b: 1, a: 1}',mat)
 mat=re.sub(r'- _Color: \{[^\n]+\}','- _Color: {r: 1, g: 1, b: 1, a: 1}',mat)
 p=root/(nm+'.mat');p.write_text(mat)
 Path(str(p)+'.meta').write_text(re.sub(r'^guid: .+','guid: '+guid(nm+'.mat'),matmeta,flags=re.M))
def make(name,finish):
 col,h,R,M,AO=finish
 nm='CS_'+name
 dx=(np.roll(h,1,1)-np.roll(h,-1,1))*.58
 dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.58
 zz=1/np.sqrt(1+dx*dx+dy*dy)
 norm=np.stack(((dx*zz*.5+.5)*255,(dy*zz*.5+.5)*255, (zz*.5+.5)*255),2)
 mask=np.stack((255*shape(M),255*shape(AO),np.zeros_like(M),255*shape(1-R)),2)
 tex(nm+'_Base',np.uint8(np.clip(col,0,255)),'Base')
 tex(nm+'_Normal',np.uint8(norm),'Normal')
 tex(nm+'_Mask',np.uint8(mask),'Mask')
 material(nm,[('_BaseMap','Base'),('_BumpMap','Normal'),('_MainTex','Base'),('_MetallicGlossMap','Mask'),('_OcclusionMap','Mask')])
 # Grazing light and smoothness wedge verify physical finish before Unity.
 lx,ly,lz=-.46,.32,.82
 lam=shape((dx*lx+dy*ly+lz)*zz)
 highlight=shape((dx*lx*.5+dy*ly*.5+.92+.09*(1-x))*zz)**15*shape(1-R)*.75
 shown=np.clip(col*(.59+.47*lam[...,None])*(.78+.22*shape(AO[...,None]))+highlight[...,None]*np.array([115,112,97]),0,255)
 print(nm,tuple(int(v) for v in np.mean(col,axis=(0,1))),round(float(np.std(zz)),3),round(float(np.std(R)),3),round(float(np.std(M)),3))
 return np.uint8(shown)
# Photographic production surfaces are now installed and have their own source attribution.
# This legacy generator must not overwrite those maps; it remains the source for the original signs.
photo=(root/'PhotoSources.md').exists()
surfaces=[] if photo else [make('Pavement',pav()),make('PatchDeck',deck()),make('SteelPetrol',steel(False)),make('SteelOcher',steel(True)),make('GlossGrime',lacquer())]
if photo: preview=preview.with_name('CyberStreetSignageProof.png')
signs=[]
for s in profiles:
 p,e=sign(s)
 nm='CS_Sign_'+s[0]
 tex(nm+'_Base',p,'SignBase'); tex(nm+'_Emission',e,'Emission')
 material(nm,[('_BaseMap','Base'),('_MainTex','Base'),('_EmissionMap','Emission')],True)
 fg=np.clip((p[:,:,:3]*.71+e*.98),0,255)
 signs.append(np.uint8(fg*p[:,:,3:4]/255.0+18*(1-p[:,:,3:4]/255.0)))
 print(nm,'printed',np.count_nonzero(e[:,:,0]>120),'pixels')
# A single local proof sheet; imported resources are the individual textures above.
g=np.empty((978,1310,3),'uint8');g[:]=(22,27,30)
for i,s in enumerate(surfaces):
 if i<4:j=5;k=5+326*i
 else:j=331;k=5
 g[j:j+320,k:k+320]=s[(np.arange(320)*3.2).astype(int)[:,None],(np.arange(320)*3.2).astype(int)[None,:]]
for i,s in enumerate(signs):
 j=331+157*(i%2);k=331+489*(i//2)
 idx=(np.arange(476)*1024/476).astype(int);iy=(np.arange(151)*344/151).astype(int)
 g[j:j+151,k:k+476]=s[iy[:,None],idx[None,:]]
png(preview,g[331:653,331:1300] if photo else g[:659])
print(preview)
