"""REDLINE: repeatable four-surface microsurface authoring, no downloaded textures."""
from pathlib import Path
import numpy as np, struct,zlib,uuid
root=Path(__file__).resolve().parents[2]
dst=root/'Assets/_Project/Resources/RedlineCharacter'
dst.mkdir(parents=True,exist_ok=True)
md=root/'Assets/_Project/Art/CyberStreet'
N=512
Y,X=np.mgrid[:N,:N];tau=np.pi*2
rng=np.random.default_rng(7138)
def cloud(k):
 a=rng.random((k,k))
 x=X*k/N;y=Y*k/N;i=x.astype(int);j=y.astype(int)
 fx=x-i;fy=y-j;fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy)
 return (a[j,i]*(1-fx)+a[j,(i+1)%k]*fx)*(1-fy)+(a[(j+1)%k,i]*(1-fx)+a[(j+1)%k,(i+1)%k]*fx)*fy
def png(path,arr):
 a=np.ascontiguousarray(np.uint8(np.clip(arr,0,255)));n=a.shape[-1]
 def ch(k,b):return struct.pack('>I',len(b))+k+b+struct.pack('>I',zlib.crc32(k+b)&0xffffffff)
 b=b''.join(b'\0'+row.tobytes() for row in a)
 path.write_bytes(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>2I5B',N,N,8,2 if n==3 else 6,0,0,0))+ch(b'IDAT',zlib.compress(b,6))+ch(b'IEND',b''))
def out(name,kind,v):
 p=dst/(name+'_'+kind+'.png');png(p,v)
 template=md/('CS_MarketFabric_'+kind+'.png.meta')
 s=template.read_text(encoding='utf-8-sig')
 import re
 s=re.sub(r'guid: [0-9a-f]{32}', 'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'projectzero/redline/'+p.name).hex,s,count=1)
 (Path(str(p)+'.meta')).write_text(s,encoding='utf-8')
def apply(name,color,h,tonal,metal,smooth):
 h=(h-np.mean(h))*1.
 dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5
 dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
 den=np.sqrt(1+dx*dx+dy*dy)
 out(name,'Normal',np.stack([(-dx/den+.999)*127.5, (dy/den+1)*127.5, (1/den+1)*127.5],-1))
 out(name,'Base',np.array(color)[None,None,:]*tonal[:,:,None])
 m=np.broadcast_to(metal,(N,N));q=np.broadcast_to(smooth,(N,N))
 out(name,'Mask',np.stack([m*255,np.ones_like(h)*255,np.zeros_like(h),q*255],-1))
w=cloud(7);f=cloud(45);s=cloud(110);grain=rng.normal(0,1,(N,N))
# Interleaved knitted ribs, alternating across each knot.
x=X+2.5*f;y=Y+1.9*w;u=np.cos(tau*x/8);v=np.cos(tau*y/12);alt=np.sin(tau*x/16)*np.sin(tau*y/24)
knit=.65*np.where(alt>0,u,v)+.3*np.where(alt>0,v,u)
apply('Weave',[61,64,68],knit*1.35+.19*grain,.68+.23*w+.28*(knit+.3)+.09*f,.1,.23+.14*s)
# Leather grain: jittered Voronoi grain creases rather than uniform dots.
def vor(k):
 p=np.stack([X*k/N,Y*k/N],-1);c=p.astype(int);j=rng.uniform(.1,.9,(k,k,2));d=[]
 for a in range(-1,2):
  for b in range(-1,2):
   cc=c+[a,b];q=cc+j[cc[:,:,1]%k,cc[:,:,0]%k];d.append(np.linalg.norm(q-p,axis=-1))
 d=np.partition(d,1,axis=0);return np.clip((d[1]-d[0])*6,0,1)
cell=vor(71);wear=np.clip((cloud(11)-.69)*3,0,.7)
apply('Oxblood',[103,40,36],cell*.8+.28*f+.15*grain,.60+.18*cell+.29*w+.12*f+wear*.48,.03,.24+.19*f+.19*cell)
g=cloud(100);rng2=np.random.default_rng(53);streak=np.interp(Y[:,0],np.arange(N),rng2.normal(0,.1,N))[:,None]
scratch=np.zeros((N,N));dots=cloud(12)
for i in range(125):
 x,y=rng.integers(0,N,2);length=rng.integers(9,115);angle=rng.normal(.22,.77);t=np.arange(length*2)/2
 xx=(x+np.cos(angle)*t).astype(int)%N;yy=(y+np.sin(angle)*t).astype(int)%N;scratch[yy,xx]=np.maximum(scratch[yy,xx],np.sin(t*np.pi/length)*rng.uniform(.24,.83))
apply('Alloy',[168,170,170],.15*grain+streak*2-scratch*1.42,.8+.11*w+.1*f+streak*.32+grain*.022+scratch*.26,.85-.18*scratch,.49+.23*w+.1*g-.24*scratch)
apply('Ceramic',[174,164,141],.08*grain+.3*s-.65*scratch,.76+.17*w+.13*f+.04*g-.18*scratch,.27-.2*scratch,.47+.19*g-.27*scratch)
print('Authored 12 PBR textures')

