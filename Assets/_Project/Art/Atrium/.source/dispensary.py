"""M-7 pharmacy. Two authored FBXs; UV0 atlas and real shared photo-PBR metals.
The scanner/vials and charger are fictional visual display props, not gameplay interactables.
"""
from pathlib import Path
import math, json, os, re, sys, numpy as np
from mathutils import Vector
import bpy
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import build as kit
import cookware as cw
P=kit.ROOT
T='Q7_BrushedAlloy';ABS='Q7_ABS';K='Q7_Rubber';G='Q7_PowderCoat';A='AT_Amber';C='AT_Cyan'
V='AP7_AmberVial';F='AP7_Foil';SV='AP7_ClearSpecimen';L='AP7_PaperAtlas';SC='AP7_ScanGlass'
MATS={
 V:((.386,.226,.103),.78,0,None,None),
 SV:((.605,.703,.661),.77,0,None,None),
 F:((.687,.701,.676),.56,.74,'Q7_AlloyPhotoCrop.png','AtriumBrushedNormal.png'),
 L:((.90,.92,.89),.30,0,'DispensaryAtlas.png',None),
 SC:((.48,.57,.53),.82,0,'DispensaryAtlas.png',None)
}
box,quad,tube,rod,button,revol=cw.box,kit.quad,kit.tube,cw.rod,cw.button,cw.revol
def guid(f):
 return re.search(r'(?m)^guid: (\w{32})$',f.with_name(f.name+'.meta').read_text(encoding='utf-8-sig'))[1]
def write_maps():
 kit.texmeta('DispensaryAtlas.png','atlas')
 img=bpy.data.images.load(str(P/'DispensaryAtlas.png'),check_existing=True)
 img.colorspace_settings.name='Non-Color'
 pix=np.empty(1024*1024*4,dtype=np.float32);img.pixels.foreach_get(pix)
 a=pix.reshape((1024,1024,4))[::-2,::2,:3]
 y,x=np.ogrid[:512,:512];valid=(x>10)&(x<316)&(y>282)&(y<470)
 v=np.max(a,axis=-1);e=np.where(valid,np.clip((v-.22)*1.45,0,1),0)
 kit.PNG(P/'DispensaryScanGlow.png',np.asarray(np.repeat(e[...,None],3,axis=-1)*255,dtype='uint8'))
 kit.texmeta('DispensaryScanGlow.png','atlas')
def make(mats_only=False):
 if not mats_only:write_maps()
 src=(P/'UC_PaintedGraphite.mat').read_text(encoding='utf-8-sig')
 for n in (T,ABS,K,G,A,C,*MATS):
  kit.MAT[n]=bpy.data.materials.new(n)
  if n not in MATS:continue
  color,smoothness,metal,base,normal=MATS[n]
  s=src.replace('m_Name: UC_PaintedGraphite','m_Name: '+n)
  fields={'_BaseMap':base,'_MainTex':base,'_BumpMap':normal,'_EmissionMap':'DispensaryScanGlow.png' if n==SC else None,'_MetallicGlossMap':None,'_OcclusionMap':None}
  for k,f in fields.items():
   t='{fileID: 0}' if not f else '{fileID: 2800000, guid: '+guid(P/f)+', type: 3}'
   s,kc=re.subn(r'^    - '+k+r':\n        m_Texture: [^\n]+','    - '+k+':\n        m_Texture: '+t,s,flags=re.M)
   assert kc==1,(n,k)
  kw='  m_ValidKeywords:' + ('\n  - _EMISSION' if n==SC else '\n  - _NORMALMAP' if normal else ' []')
  s=re.sub(r'^  m_ValidKeywords:[^\n]*(?:\n  - _[^\n]+)*',kw,s,flags=re.M)
  s=re.sub(r'(?m)^(        m_Scale: )\{[^\n]+\}$',r'\g<1>{x: 1, y: 1}',s)
  s=re.sub(r'(?m)^(        m_Offset: )\{[^\n]+\}$',r'\g<1>{x: 0, y: 0}',s)
  for k,val in (('_Metallic',metal),('_Smoothness',smoothness),('_BumpScale',.41)):
   s,kc=re.subn(r'^(    - '+k+r': )[^\r\n]+$',r'\g<1>'+str(val),s,flags=re.M)
   assert kc==1,(n,k)
  def rgba(rgb):return '{r: %.4f, g: %.4f, b: %.4f, a: 1}' % rgb
  for k,col in (('_BaseColor',color),('_Color',color),('_EmissionColor',(.66,1.04,.89) if n==SC else (0,0,0))):
   s,kc=re.subn(r'^(    - '+k+r': )\{.+\}$',r'\g<1>'+rgba(col),s,flags=re.M)
   assert kc==1,(n,k)
  s=re.sub(r'^  m_LightmapFlags: .+$','  m_LightmapFlags: '+('2' if n==SC else '4'),s,flags=re.M)
  out=P/(n+'.mat')
  out.write_text('\n'.join(l.rstrip() for l in s.splitlines())+'\n',encoding='utf-8')
  kit.meta(out,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
def arc_label(x,y,z0,z1,r,batch=0):
 n=18;angles=np.linspace(-math.pi*.5-1.11,-math.pi*.5+1.11,n)
 v=[(x+r*math.cos(th),y+r*math.sin(th),z) for z in (z0,z1) for th in angles]
 f=[(i,i+1,i+1+n,i+n) for i in range(n-1)]
 u0,u1=(8,497) if batch==0 else (519,1011)
 o=kit.mesh('Tamper label wrapped onto glass',v,f,L,lambda j,f: ((u0+(u1-u0)*(j%n)/(n-1))/1024,1-(9 if j>=n else 220)/1024))
 for poly in o.data.polygons:poly.use_smooth=True
def vial(x,y,z,scale=1,tone=0):
 r=.031*scale
 p=[(0,.004),(.002,.021),(.006,.029),(.013,.031),(.105,.031),(.116,.028),
    (.129,.017),(.142,.017),(.145,.013)]
 revol('Amber borosilicate vial',(x,y,z),[(a*scale,b*scale) for a,b in p],V if tone<2 else SV,32)
 pp=[(.137,.017),(.146,.020),(.153,.020),(.156,.019),(.160,.015),(.160,.004)]
 revol('Crimped cap / rubber stopper seated under metal',(x,y,z),[(a*scale,b*scale) for a,b in pp],F,28)
 button('Rubber septum under plastic cover',(x,y,z+.158*scale),(x,y,z+.161*scale),.0071*scale,K)
 arc_label(x,y,z+.031*scale,z+.092*scale,r+.00075,tone%2)
def origfoil(x,y,z,w=.138,h=.20,batch=0):
 # Foil wrapper loose curled corners and an intact seal, material not a same-colored carton.
 v=[(x-w*.5,y+.005,z),(x+w*.48,y+.002,z+.003),(x+w*.5,y+.003,z+h*.90),
    (x+w*.42,y-.003,z+h),(x-w*.43,y+.006,z+h-.001),(x-w*.5,y+.010,z+h*.85)]
 o=kit.mesh('Heat sealed / aluminum double skin',v,[(0,1,2,3,4,5),(5,4,3,2,1,0)],F)
 x0,x1=(20,491) if batch==0 else (526,1007)
 quad('Paper serial on cloth sterile pouch',w*.84,h*.78,(x,y-.003,z+h*.48),L,(x0,245,x1,528))
 for j in range(7):
  xx=x-w*.36+w*.12*j
  rod('Heat-press seam band',(xx,y-.001,z+.008),(xx+.008,y-.001,z+.008),.0017,F,8)
def pock(x,y,z,m):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=1,location=(x,y,z))
 o=bpy.context.object;o.scale=(.0108,.0076,.0155);kit.assign(o,m,'Embossed medicine pocket')
 for f in o.data.polygons:f.use_smooth=True
def blister(x,y,z):
 box('Pressed blister foil card, turned rim',(x,y,z+.101),(.102,.007,.202),F,.003)
 for c in (-1,1):
  for row in range(4):pock(x+c*.022,y-.004,z+.027+row*.046,SV)
def ledge(x,z):
 box('Magnetic display tray',(x,-.040,z+.016),(.553,.203,.033),ABS,.010)
 box('Tray front anti-slip trim',(x,-.143,z+.016),(.524,.022,.021),K,.005)
 for sign in (-1,1):
  box('Recess clip',(x+sign*.252,.052,z-.019),(.028,.036,.058),T,.006)
 if z<.1:quad('Cold stock shelf edge',.481,.025,(x,-.155,z+.014),L,(10,964,1014,1013))
def windows():
 for x in (-.86,0,.86):
  ledge(x,0);ledge(x,.262)
 for j in range(5):vial(-1.04+.089*j,-.076,.034,[.92,.81,1.05,.84,1.0][j],j%3)
 for j in range(4):
  if j%2==0:origfoil(-1.046+.119*j,-.068,.296,.113,.191,j%2)
  else:vial(-1.046+.119*j,-.074,.296,.88,j%3)
 for j in range(4):
  if j in (0,2):blister(-.177+.114*j,-.092,.034+j*.007)
  else:origfoil(-.177+.114*j,-.079,.034,.106,.205,j%2)
 for j in range(3):origfoil(-.161+.160*j,-.076,.296,.126,.184,(j+1)%2)
 # Molded transit kit, lid up, two peeled packets stand at different depths.
 x=.849
 box('Padded open case floor',(x,-.023,.047),(.394,.178,.026),K,.009)
 box('Molded sterile case housing',(x,-.026,.061),(.395,.181,.036),ABS,.011)
 for sign in (-1,1):
  box('Opening case thin side rail',(x+sign*.179,-.026,.091),(.027,.183,.041),G,.007)
 box('Hinged upward lid rear',(x,.044,.154),(.401,.028,.157),G,.012,rx=-8)
 for i in range(2):
  z=i*.02
  button('Case hinge pin',(x-.142+i*.262,.049,.105),(x-.092+i*.262,.049,.105),.011,T)
  box('Case clasp',(x-.143+i*.283,-.126,.074),(.036,.024,.022),T,.006)
 for j in range(3):origfoil(.711+.129*j,-.018-j*.017,.097,.100,.115+j*.017,j%2)
 for j in range(4):vial(.680+.115*j,-.072,.296,[.85,1.0,.76,.87][j],(j+1)%3)


def desktop():
    x,y=-.230,-.014
    for px in (x-.163,x+.163):
        for py in (y-.12,y+.084):button('Rubber isolation pads',(px,py,.001),(px,py,.018),.021,K)
    box('Thermal station machined base',(x,y,.046),(.451,.300,.060),T,.010)
    box('Recessed clean scan platform',(x,y-.048,.082),(.341,.189,.018),K,.006)
    for sx in (-1,1):
        box('Protected slot rail',(x+sx*.167,y-.050,.105),(.027,.174,.040),ABS,.010)
    box('Floating scan panel housing',(x,y+.067,.202),(.382,.096,.212),ABS,.026,rx=-11)
    box('CRT-style gasket',(x,y+.015,.211),(.341,.018,.174),K,.009,rx=-11)
    quad('Tempered face, live thermal check',.309,.145,(x,y+.003,.212),SC,(15,566,631,938),rx=-11)
    for i in range(3):
        q=x+.081+.038*i
        button('Sealed control with molded cap',(q,y-.125,.091),(q,y-.124,.108),.011,I() if i==0 else G)
        button('Status lamp',(q,y-.125,.108),(q,y-.124,.112),.006,A if i==0 else C)
    for sx in (-1,1):
        tube('Scanner guard bow',[(x+sx*.187,y-.113,.087),(x+sx*.211,y-.085,.126),(x+sx*.211,y-.011,.212),(x+sx*.181,y+.049,.317)],.008,T,12)
    vial(x-.108,y-.097,.097,.70,1)
    origfoil(x+.278,y-.043,.009,.107,.099,1)
    x,y=.408,.022
    box('CELL 07 diagnostic dock chassis',(x,y,.038),(.351,.276,.074),G,.012)
    box('Stamped rear step',(x,y+.095,.091),(.321,.073,.060),ABS,.009)
    box('Inset silicone contact mat',(x,y-.028,.076),(.306,.179,.015),K,.010)
    for j in range(3):
        xx=x+(j-1)*.103
        box('Cradle slot liner',(xx,y-.030,.087),(.085,.136,.021),T,.007)
        box('Slot separator',(xx+.044,y-.031,.106),(.011,.142,.037),K,.003)
        box('Charge status LED',(xx,y+.075,.128),(.038,.013,.012),C if j!=1 else A,.002)
        if j==1:
            for i in range(3):
                button('Recessed terminal spring',(xx-.021+i*.021,y+.019,.099),(xx-.021+i*.021,y+.019,.107),.006,T)
            continue
        box('Refit pack casing',(xx,y-.034,.128),(.080,.109,.067),ABS,.010)
        box('Anodized handle insert',(xx,y-.089,.137),(.064,.021,.042),T,.006)
        tube('Pack return grab',[(xx-.018,y-.101,.142),(xx-.021,y-.112,.156),(xx+.021,y-.112,.156),(xx+.018,y-.101,.142)],.006,K,9)
        quad('Battery inventory barcode',.053,.026,(xx,y-.101,.128),L,(659,571,1009,940))
    quad('Diagnostic dock badge',.249,.025,(x,y-.143,.042),L,(658,568,1006,794))
    tube('Detachable equipment feed',[(x+.168,y+.06,.055),(x+.192,y+.116,.044),
          (x+.128,y+.146,.021),(x+.012,y+.135,.02),(x-.106,y+.109,.027)],.010,K,10)

def I(): return G

def export(name,fun,limits):
    kit.clear()
    fun()
    mesh=kit.group_meshes(name)[0]
    mesh.data.calc_loop_triangles()
    pts=[mesh.matrix_world@v.co for v in mesh.data.vertices]
    mi=[min(p[i] for p in pts) for i in range(3)]
    ma=[max(p[i] for p in pts) for i in range(3)]
    dims=[round(ma[i]-mi[i],5) for i in range(3)]
    assert all(a<=b for a,b in zip(dims,limits[:3])) and mi[2]>(-.051 if fun==windows else -.007),(name,mi,dims)
    count=len(mesh.data.loop_triangles)
    assert count<limits[3],(name,count)
    slots=sorted({slot.material.name for slot in mesh.material_slots})
    assert all((P/(m+'.mat')).is_file() for m in slots),slots
    out=P/(name+'.fbx');tmp=P/'.source'/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(tmp),use_selection=False,global_scale=1,
         apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
         bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='AUTO')
    binary=tmp.read_bytes()
    assert binary.startswith(b'Kaydara FBX Binary')
    assert all(m.encode() in binary for m in slots)
    os.replace(tmp,out)
    kit.fbx_meta(name,slots)
    print('DISPENSARY FBX READY',name,json.dumps({'dimensions':dims,'min':mi,'max':ma,'triangles':count,'slots':slots,'bytes':out.stat().st_size}))
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    make('--export-only' in sys.argv)
    export('AtriumDispensaryDisplay',windows,(2.32,.232,.56,23000))
    export('AtriumClinicScanner',desktop,(1.13,.37,.35,11000))

