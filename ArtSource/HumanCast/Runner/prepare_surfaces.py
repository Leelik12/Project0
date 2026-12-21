from pathlib import Path
import zipfile, re
p=Path(__file__).resolve().parent
z=zipfile.ZipFile(p.parent/'Shared/makehuman_system_assets_cc0.zip')
items=['clothes/male_casualsuit05/','clothes/female_sportsuit01/','clothes/shoes06/','hair/ponytail01/','eyebrows/eyebrow001/','eyelashes/eyelashes02/','eyes/high-poly/','eyes/materials/grey_eye.png','skins/young_asian_female/']
textures=p/'Surface'; textures.mkdir(exist_ok=True)
for f in z.namelist():
 if any(f.startswith(k) for k in items) and f.endswith('.png') and not f.endswith('_ao.png'):
  (textures/Path(f).name).write_bytes(z.read(f))
import numpy as np, OpenImageIO as oi
def get(path):
 img=oi.ImageInput.open(str(path)); ar=img.read_image(format=oi.FLOAT); img.close();return ar
def save(path,a):
 h,w,c=a.shape
 o=oi.ImageOutput.create(str(path)); o.open(str(path),oi.ImageSpec(w,h,c,oi.UINT8)); o.write_image(np.ascontiguousarray((np.clip(a,0,1)*255+.5).astype('uint8')));o.close()
def grade(input_name,output,fn):
 a=get(textures/input_name);a[:,:,:3]=fn(a[:,:,:3]);save(textures/output,a)
def clothing(rgb):
 r,g,b=rgb[:,:,0:1],rgb[:,:,1:2],rgb[:,:,2:3]
 l=r*.25+g*.55+b*.2
 # Match denim blue, olive puffer and red cotton, conserving the original texture wrinkles.
 denim=np.clip((b-r-.018)*14,0,1)*np.clip((b-g+.02)*20,0,1)
 oxide=np.clip((r-g-.045)*13,0,1)
 base=np.clip((l**.92)*np.array([.78,.41,.38]) + np.array([.04,.022,.032]),0,1)
 jeans=(l**1.05)*np.array([.53,.61,.66])+np.array([.018,.032,.04])
 shirt=(l**.9)*np.array([.55,.61,.61])+np.array([.045,.04,.034])
 return (base*(1-denim)+jeans*denim)*(1-oxide)+shirt*oxide
grade('male_casualsuit05_diffuse.png','RL07_FadedOxbloodJacket.png',clothing)
grade('ponytail01_diffuse.png','RL07_PetrolRoseHair.png',lambda c: np.clip((np.mean(c,axis=2,keepdims=True)**.8)*np.array([1.13,.37,.45]) + np.array([.015,.009,.012]),0,1))
grade('shoes06_diffuse.png','RL07_RubberSole.png',lambda c: np.clip(np.mean(c,axis=2,keepdims=True)*np.array([.77,.8,.82])+np.array([.025,.018,.02]),0,1))
# 1k fictional courier insignia, ink on worn woven tape; passed as discrete UV patch.
from math import sin
W,H=1024,512
rng=np.random.default_rng(7); y,x=np.indices((H,W));thread=.025*np.sin(x*2.7)+.018*np.sin(y*2.2); n=rng.normal(0,.026,(H,W))+thread
a=np.ones((H,W,3),dtype='float32')*np.array([.115,.098,.095])+n[:,:,None]
a[10:20,15:1009]=(.64,.23,.16);a[20:35,15:1009]=(.13,.135,.13);a[457:469,26:998]=(.66,.62,.56)
for x0 in range(646,970,57):
 for yy in range(92,262):
  xx=int(x0-(yy-92)*.55); a[yy,xx:xx+24]=(.84,.24,.14)
img=oi.ImageBuf(np.ascontiguousarray(a))
img.set_write_format(oi.UINT8);img.write(str(textures/'RL07_CourierTag.png'))
if __name__=='__main__': print('Prepared',len(list(textures.iterdir())),'licensed & authored source textures')

def race(c):
 r,g,b=c[:,:,0:1],c[:,:,1:2],c[:,:,2:3]
 l=.26*r+.56*g+.18*b; blu=np.clip((b-r-.018)*12,0,1)
 base=.034 + l*np.array([.65,.71,.74])
 top=(l**.7)*np.array([.98,.54,.35]) + np.array([.20,.045,.02])
 return base*(1-blu)+top*blu
grade('female_sportsuit01_diffuse.png','RL07_RaceLayers.png',race)

# Skin detail: preserve the CC0 photographed atlas and its UV. Add restrained pore-scale variation to diffuse and a tangent-space micro normal, not random metallic shine.
sk=get(textures/'young_lightskinned_female_diffuse3.png'); hh,ww=sk.shape[:2];ng=np.random.default_rng(5435); field=ng.standard_normal((hh,ww)).astype('float32');field=(field*2+np.roll(field,1,0)+np.roll(field,1,1))/4
sk[:,:,:3]=np.clip(sk[:,:,:3]*(1+field[:,:,None]*.027)*np.array([.984,.953,.932]),0,1); save(textures/'RL07_SkinAlbedo.png',sk)
nmap=np.empty((hh,ww,3),dtype='float32');nmap[:,:,0]=.5+.048*(field-np.roll(field,1,1));nmap[:,:,1]=.5+.048*(field-np.roll(field,1,0));nmap[:,:,2]=np.sqrt(np.clip(1-((nmap[:,:,0]-.5)*2)**2-((nmap[:,:,1]-.5)*2)**2,.1,1))*.5+.5;save(textures/'RL07_SkinMicroNormal.png',nmap)

# The GDI lettering pass is deterministic and uses locally installed type.
import subprocess
subprocess.run(['powershell.exe','-NoProfile','-File',str(p/'letter_patch.ps1')],check=True)
for raw in ['female_sportsuit01_diffuse.png','male_casualsuit05_diffuse.png','ponytail01_diffuse.png','shoes06_diffuse.png','young_lightskinned_female_diffuse3.png']:
 (textures/raw).unlink(missing_ok=True)

subprocess.run([__import__('sys').executable, str(p/'refine_face_surfaces.py')],check=True)
