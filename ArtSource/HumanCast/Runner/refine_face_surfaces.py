"""Run with the Blender-bundled Python (numpy / OpenImageIO). Deterministic UV-local facial maps for Runner."""
from pathlib import Path
import math, numpy as np, OpenImageIO as oi
P=Path(__file__).resolve().parent
SURF=P/'Surface'
def pixels(path):
 f=oi.ImageInput.open(str(path)); q=f.read_image(format=oi.FLOAT); f.close();return q
def png(name, ar):
 h,w,c=ar.shape;p=SURF/name
 f=oi.ImageOutput.create(str(p));f.open(str(p),oi.ImageSpec(w,h,c,oi.UINT8));f.write_image(np.ascontiguousarray((np.clip(ar,0,1)*255+.5).astype('uint8')));f.close()
def gauss(v,w):return np.exp(-.5*(v/w)**2)
def ramp(a,b,x):
 q=np.clip((x-a)/(b-a),0,1);return q*q*(3-2*q)
def sampler(a,X,Y):
 H,W,C=a.shape
 x=np.clip(X,0,W-1);y=np.clip(Y,0,H-1);i=np.floor(x).astype('int32');j=np.floor(y).astype('int32')
 u=(x-i)[...,None];v=(y-j)[...,None];k=np.minimum(i+1,W-1);l=np.minimum(j+1,H-1)
 return (a[j,i]*(1-u)+a[j,k]*u)*(1-v)+(a[l,i]*(1-u)+a[l,k]*u)*v
def paint_face(sk,co,t,f,ft,g):
 """Paint against the actual 3D XYZ positions of each UV texel, not a face image stretched across the mesh."""
 hh,ww=sk.shape[:2]; mapped=np.full((hh,ww,3),-10.,np.float32)
 for vs,ts,gg in zip(f,ft,g):
  if gg!='body' or max(co[j,2] for j in vs)<1.474:continue
  pp=co[list(vs)];tt=np.array([t[j] for j in ts],np.float32);tt[:,0]*=ww-1;tt[:,1]=(1-tt[:,1])*(hh-1)
  for s in range(1,len(vs)-1):
   a,b,c=tt[[0,s,s+1]]
   lo=np.maximum(np.floor(np.min([a,b,c],axis=0)).astype(int),0);hi=np.minimum(np.ceil(np.max([a,b,c],axis=0)).astype(int)+1,[ww,hh])
   if (hi<=lo).any():continue
   yy,xx=np.mgrid[lo[1]:hi[1],lo[0]:hi[0]]
   d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
   if abs(d)<1e-8:continue
   b0=((xx-a[0])*(c[1]-a[1])-(yy-a[1])*(c[0]-a[0]))/d
   c0=((yy-a[1])*(b[0]-a[0])-(xx-a[0])*(b[1]-a[1]))/d
   keep=(b0>=-.043)&(c0>=-.043)&(b0+c0<=1.043)
   if not keep.any():continue
   mapped[yy[keep],xx[keep]]=(pp[0]+b0[keep,None]*(pp[s]-pp[0])+c0[keep,None]*(pp[s+1]-pp[0]))
 x,y,z=mapped.transpose(2,0,1); known=z>1.47; face=ramp(1.47,1.52,z)*known
 cheek=gauss(np.abs(x)-.049,.030)*gauss(z-1.566,.026)*ramp(-.13,-.062,-y)*face
 nose=gauss(x,.017)*gauss(z-1.554,.027)*ramp(.102,.153,-y)*face
 quads=gauss(x,.066)*gauss(z-1.626,.059)*face
 under=gauss(np.abs(x)-.032,.015)*gauss(z-1.583,np.float32(.008))*ramp(.108,.138,-y)*face
 # Reduce the atlas' eyeliner stripe while preserving the upper lid surface, pores, and saliva shadow.
 liner=gauss(np.abs(x)-.032,.016)*gauss(z-1.598,.0052)*ramp(.115,.140,-y)*face
 lip=gauss(x,.024)*gauss(z-1.527,.010)*ramp(.133,.153,-y)*face
 orig=sk[:,:,:3].copy(); avg=.25*orig[:,:,0]+.54*orig[:,:,1]+.21*orig[:,:,2]; gm=orig.copy()
 gm=gm*(1-quads[:,:,None]*.086-nose[:,:,None]*.036-under[:,:,None]*.079)-face[:,:,None]*np.array([.008,.015,.019])
 gm+=cheek[:,:,None]*np.array([.038,.006,.003])+nose[:,:,None]*np.array([.029,.007,.002])
 gm+=under[:,:,None]*np.array([-.002,-.001,.008])
 lift=(limiter:=liner*np.clip((.46-avg)*4.0,0,.51))[:,:,None]
 gm=gm*(1-lift)+lift*np.array([.53,.376,.340],np.float32)
 yy,xx=np.indices((hh,ww),dtype=np.float32);del mapped
 lip_micro=.005*(np.sin(xx*1.98)+np.sin(xx*3.13+yy*.31));gm+=lip[:,:,None]*(np.array([.003,-.003,-.006])+lip_micro[:,:,None])
 # Add an original, very subtle broken freckle distribution limited to the upper cheeks and nose bridge.
 fgr=np.random.default_rng(2160); fnoise=fgr.random((hh,ww),dtype=np.float32)
 density=(gauss(np.abs(x)-.032,.028)*gauss(z-1.573,.018)*ramp(.11,.145,-y)*face)
 fspots=ramp(.976,.9997,fnoise)*density
 fspots=(fspots*3+np.roll(fspots,1,1)*.5+np.roll(fspots,1,0)*.5)/4
 gm-=fspots[:,:,None]*np.array([.057,.042,.024]);sk[:,:,:3]=np.clip(gm,0,1)
 return sk
def eyes():
 eye=pixels(SURF/'grey_eye.png')
 H,W,C=eye.shape;yy,xx=np.indices((H,W),dtype='float32')
 yy*=1024/H;xx*=1024/W
 out=eye.copy()
 for cx,cy in [(722,303),(299,719)]:
  dx=xx-cx;dy=yy-cy;r=np.sqrt(dx*dx+dy*dy)
  # Relaxed, gently dilated pupils and warm mixed hazel replacing a bright, visually outlined grey.
  rt=np.interp(r,[0,45,103,127,148],[0,34,115,128,148])
  ratio=np.divide(rt,r,out=np.ones_like(rt),where=r>0)
  em=sampler(eye,(cx+dx*ratio)*W/1024,(cy+dy*ratio)*H/1024)
  m=(r<150).astype('float32');out=out*(1-m[...,None])+em*m[...,None]
  iris=1-ramp(99,114,r); iris*=m
  grain=em[:,:,:3].mean(axis=-1,keepdims=True)
  rad=np.clip(r/110,0,1)[...,None]; golden=gauss(rad-.54,.23)
  irisrgb=grain*(np.array([.69,.55,.44])+golden*np.array([.030,.002,-.022]))
  out[:,:,:3]=out[:,:,:3]*(1-iris[...,None])+irisrgb*iris[...,None]
  sc=(ramp(106,122,r)*(1-ramp(257,293,r)))[...,None]
  out[:,:,:3]*=(1-sc)+sc*np.array([.918,.908,.889])
 if C==4:out[:,:,3]=1
 png('RL07_HazelEyes.png',out)
def browslash():
 for inp,out,factor in [('eyebrow001.png','RL07_SoftBrows.png',.80),('eyelashes02.png','RL07_SoftLashes.png',.62)]:
  a=pixels(SURF/inp)
  a[:,:,:3]=.92*a[:,:,:3]+np.array([.080,.046,.039],np.float32)
  if a.shape[-1]==4:
   a[:,:,3]*=factor*(.87+.13*np.sin(np.arange(a.shape[1])*.64)**2)[None,:]
  png(out,a)
def hair(pngbase):
 ar=pixels(pngbase); h,w,c=ar.shape;Y,X=np.indices((h,w),dtype=np.float32)
 gray=ar[:,:,:3].mean(axis=2,keepdims=True);ar[:,:,:3]=(gray**.86)*np.array([.79,.435,.352])+np.array([.016,.009,.012])
 root=.52+.48*ramp(.07,.49,Y/h)
 ar[:,:,:3]*=root[...,None]
 png('RL07_SmokyAuburnHair.png',ar)
if __name__=='__main__':
 p=P/'build_runner.py';s=p.read_text('utf-8-sig').split('bpy.ops.wm.read_factory_settings',1)[0].replace('import bpy, zipfile','import zipfile')
 s='\n'.join(q for q in s.splitlines() if not q.startswith('from mathutils'))
 ctx={'__file__':str(p)};exec(compile(s,str(p),'exec'),ctx)
 # Recreate the previous full-body PNG exactly, before face-only atlas changes.
 part=ctx['zipf']; ts=P.parent.parent.parent/'Logs/HumanCast';ts.mkdir(exist_ok=True)
 src=ts/'_RL07_original_skin.png'; hp=ts/'_RL07_original_hair.png'
 src.write_bytes(part.read('skins/young_asian_female/young_lightskinned_female_diffuse3.png')); hp.write_bytes(part.read('hair/ponytail01/ponytail01_diffuse.png'))
 ar=pixels(src);hh,ww=ar.shape[:2];ng=np.random.default_rng(5435)
 field=ng.standard_normal((hh,ww)).astype('float32');field=(field*2+np.roll(field,1,0)+np.roll(field,1,1))/4
 ar[:,:,:3]=np.clip(ar[:,:,:3]*(1+field[:,:,None]*.027)*np.array([.984,.953,.932]),0,1)
 ar=paint_face(ar,ctx['xf'](ctx.get('pre_face_base',ctx['base'])),ctx['t'],ctx['f'],ctx['ft'],ctx['g'])
 png('RL07_SkinAlbedo.png',ar); eyes();browslash();hair(hp)
 src.unlink();hp.unlink()
 print('Face textures authored; body colour outside the mapped face held exactly')

