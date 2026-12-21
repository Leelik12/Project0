"""ARC/09: original offline atlas artwork, reproducible from Blender Python (NumPy only)."""
from pathlib import Path
import math, struct,zlib, numpy as np
from random import Random
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/_Project/Art/LevelOverhaul/Street'
D=512; Q=D*4
rgb=np.zeros((Q,Q,3),np.uint8); normals=rgb.copy(); emit=rgb.copy(); metal=np.zeros((Q,Q,4),np.uint8)
rng=np.random.default_rng(907)
def png(p,a):
 def chunk(tag,buf):
  return struct.pack('>I',len(buf))+tag+buf+struct.pack('>I',zlib.crc32(tag+buf)&0xffffffff)
 p.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',a.shape[1],a.shape[0],8,6 if a.shape[2]==4 else 2,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(b'\0'+r.tobytes() for r in a),6))+chunk(b'IEND',b''))
def noise(s):
 a=rng.random((s+1,s+1)); u=np.arange(D)*s/D; f=u%1; f=f*f*(3-2*f); i=u.astype(int); l=a[i[:,None],i[None,:]]*(1-f)+a[i[:,None],i[None,:]+1]*f; h=a[i[:,None]+1,i[None,:]]*(1-f)+a[i[:,None]+1,i[None,:]+1]*f;return l*(1-f[:,None])+h*f[:,None]-.5
mats=[('graphite',(53,61,65),.44,.43),('petrol',(50,89,87),.25,.44),('ochre',(170,104,48),.17,.41),('nickel',(159,170,169),.85,.64),('cement',(99,99,93),.02,.16),('rubber',(39,42,45),.02,.23),('porcelain',(195,188,153),.12,.64),('copper',(143,88,61),.65,.54),('amber',(255,192,87),.0,.47),('mint',(131,247,218),.0,.53),('red',(126,53,48),.16,.45),('paper',(166,158,134),.0,.18),('fascia',(26,53,55),.26,.43),('diag',(28,43,47),.17,.62),('plaque',(152,127,81),.50,.47),('notice',(174,160,119),.00,.15)]
def sl(k):
 x=(k%4)*D;y=(k//4)*D
 return np.s_[y:y+D,x:x+D]
for k,(_,base,met,sm) in enumerate(mats):
 tr=sl(k); big=noise(5);mid=noise(29);fine=rng.normal(0,1,(D,D)); vert=noise(17).mean(0)[None,:]*8;path=noise(90); rain=(big+.45)*vert; dirt=mid*9+big*22+fine*2.7+rain*2
 if k in (3,7): dirt+=rng.normal(0,4,(D,1))
 if k in (0,1,2,10): 
  chip=np.clip((mid*.5+path*.7+fine*.025-.31)*11,0,1)
  rusty=np.array((105,76,58)); surf=(np.array(base)+dirt[:,:,None])*(1-chip[:,:,None])+rusty*chip[:,:,None]
 else:surf=np.array(base)+dirt[:,:,None]
 if k in (8,9):surf=np.array(base)+fine[:,:,None]
 rgb[tr]=np.clip(surf,0,255);h=(fine*.40+path*7 + mid*10);gy,gx=np.gradient(h)
 normals[tr]=np.stack([np.clip(128-gx*3,45,210),np.clip(128+gy*3,45,210),np.full_like(gx,254)],axis=-1).astype('B')
 metal[tr]=np.stack([np.clip(met*255+big*15,0,255),np.zeros_like(h),np.zeros_like(h),np.clip(sm*255+big*38+mid*22+fine*2,0,255)],axis=-1).astype('B')
 if k in (8,9):emit[tr]=np.array(base)
# Custom industrial monoline lettering: six-node, slashed corners, no OS fonts.
G={'A':'60 20 02 06 66|04 64','B':'06 00 50 61 62 53 03|53 64 65 56 06','C':'60 10 01 05 16 66','D':'06 00 40 61 65 46 06','E':'60 00 06 66|03 53','F':'60 00 06|03 53','G':'60 10 01 05 16 66 63 43','H':'00 06|60 66|03 63','I':'10 50|30 36|16 56','J':'60 65 56 16 05','K':'00 06|60 03 66','L':'00 06 66','M':'06 00 33 60 66','N':'06 00 66 60','O':'10 50 61 65 56 16 05 01 10','P':'06 00 50 61 62 53 03','Q':'10 50 61 65 56 16 05 01 10|34 66','R':'06 00 50 61 62 53 03|33 66','S':'60 10 01 02 13 53 64 65 56 06','T':'00 60|30 36','U':'00 05 16 56 65 60','V':'00 36 60','W':'00 16 33 56 60','X':'00 66|60 06','Y':'00 33 60|33 36','Z':'00 60 06 66','0':'10 50 61 65 56 16 05 01 10|15 51','1':'11 30 36|16 56','2':'00 50 61 62 06 66','3':'00 50 61 62 53 23|53 64 65 56 06','4':'00 03 63|50 56','5':'60 00 03 53 64 65 56 06','6':'60 10 01 05 16 56 65 64 53 03','7':'00 60 26','8':'10 50 61 62 53 13 02 01 10|13 04 05 16 56 65 64 53','9':'63 13 02 01 10 50 61 65 56 06','/':'60 06','-':'13 53','+':'03 63|30 36'}
G['A']='06 02 20 40 62 66|04 64'
def line(dst,x1,y1,x2,y2,t,col):
 xmin,xmax=max(0,int(min(x1,x2)-t-1)),min(D,int(max(x1,x2)+t+2)); ymin,ymax=max(0,int(min(y1,y2)-t-1)),min(D,int(max(y1,y2)+t+2))
 if xmin>=xmax or ymin>=ymax:return
 y,x=np.ogrid[ymin:ymax,xmin:xmax]; dx=x2-x1;dy=y2-y1;f=np.clip(((x-x1)*dx+(y-y1)*dy)/max(1e-8,dx**2+dy**2),0,1);a=np.clip(t+.6-np.hypot(x-x1-dx*f,y-y1-dy*f),0,1)[:,:,None];reg=dst[ymin:ymax,xmin:xmax];reg[:]=reg*(1-a)+np.array(col)*a
def txt(k,x,y,s,w,msg,col,glow=False):
 d=rgb[sl(k)]; e=emit[sl(k)]; thick=max(.8,s*.22)
 for ch in msg:
  for st in G.get(ch,'').split('|'):
   v=[(x+int(p[0])*w,y+int(p[1])*s) for p in st.split()]
   for a,b in zip(v,v[1:]):
    line(d,*a,*b,thick,col)
    if glow:line(e,*a,*b,thick,np.array(col)*.55)
  x+=w*8
def rule(k,x1,y1,x2,y2,t,c):line(rgb[sl(k)],x1,y1,x2,y2,t,c)
iv=(228,219,182);turq=(125,225,199);amber=(240,174,88); ink=(40,48,46)
txt(12,32,28,5,3.8,'BLOCK 17 /',amber)
txt(12,30,106,21,10,'ARC/09',turq,True)
txt(12,30,296,10,4.52,'FIELD REPAIR',iv)
txt(12,32,428,3.8,2.13,'OPEN NIGHT SHIFT / WALK IN',amber)
for yy in (78,378,390):rule(12,30,yy,478,yy,2,turq)
txt(13,28,30,5,4,'DIAGNOSTICS',turq,True);txt(13,30,105,4,3.2,'PORT A  LIVE',iv)
for j in range(8):
 rule(13,30,178+j*26,480,178+j*26,.6,(71,83,78))
for j in range(13):rule(13,32+j*36,177,32+j*36,360,.6,(71,83,78))
for j in range(120):
 def h(t):return 270+math.sin(t/11)*16-(84*max(0,1-abs(t%37-13)/4))+26*max(0,1-abs(t%37-17)/3)
 rule(13,31+j*3.6,h(j),31+(j+1)*3.6,h(j+1),1.6,turq)
txt(13,30,405,5,3.3,'STATUS / READY',amber,True)
txt(14,32,28,6,4.2,'CITY GRID',ink);txt(14,34,120,14,9,'07 / A',ink);txt(14,34,270,5,3,'ISOLATE BEFORE',ink);txt(14,34,327,5,3,'SERVICING',ink)
for j in range(21):rule(14,10+j*26,495,39+j*26,443,5,ink)
txt(15,28,38,7.3,4,'LOST SIGNAL',ink);txt(15,30,150,4.3,3,'GOOD CONTACTS',ink);txt(15,30,200,4.3,3,'BOUGHT HERE',ink);txt(15,30,285,4.3,3,'AFTER 22 /',ink);txt(15,30,360,4.3,3,'ASK FOR ROOK',ink)
for j in range(13):rule(15,j*37+26,465,j*37+26,510,1,ink)
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from scan_detail import enrich
enrich(ROOT,rgb,normals,metal,sl)
OUT.mkdir(parents=True,exist_ok=True)
for nm,a in [('Arc09_BaseColor',rgb),('Arc09_Normal',normals),('Arc09_MetalSmooth',metal),('Arc09_Emission',emit)]:png(OUT/(nm+'.png'),a)
print('Street authored 2048x2048 original 16-tile albedo/normal/metal-smoothness/emission set.')