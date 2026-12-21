# Blender 5.x -b --python make_relay.py -- <Project0 root>
# Original fictional Ward Relay. Coordinates below: X right, Y up, Z forward.
# Output: one non-animated mesh sharing a single 1024px PBR atlas; no colliders or scripts.
# Surface mottling sampled from the project's CC0 metal_plate_02 and blue_metal_plate (R. Tuytel, Poly Haven).
import bpy, math, sys, os, re, struct, zlib, hashlib, random
import numpy as np
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi, radians
root=Path(sys.argv[sys.argv.index('--')+1]); art=root/'Assets/_Project/Resources/WardRelay';art.mkdir(parents=True,exist_ok=True)
steel=root/'Assets/_Project/Art/CyberStreet'
v=[]; f=[]; uv=[]; smooth=[]; rng=random.Random(44)
# Atlas addressing always leaves 8px bleed room.
def tile(n,u,vv): return ((n%4+.035+.93*max(0,min(1,u)))/4,(n//4+.035+.93*max(0,min(1,vv)))/4)
def pt(p): v.append((p[0],-p[2],p[1]));return len(v)-1
def face(ids,coords,gloss=True): f.append(ids);uv.extend(coords);smooth.append(gloss)
def ring(profile,kind,deg0=0,deg1=360,n=64,center=(0,0),tags=None,xf=None):
    # Profile coils counter-clockwise around its axis, traversed rear to front on outside.
    if xf is None: xf=lambda a:a
    rings=[]
    for r,z in profile:
        rings.append([pt(xf((center[0]+r*cos(radians(deg0+(deg1-deg0)*i/n)),center[1]+r*sin(radians(deg0+(deg1-deg0)*i/n)),z))) for i in range(n+1)])
    total=len(profile)-1
    for j in range(total):
        k=kind if not tags else tags.get(j,kind)
        for i in range(n):
            lo=i/n;hi=(i+1)/n;y0=j/total;y1=(j+1)/total
            face((rings[j][i],rings[j][i+1],rings[j+1][i+1],rings[j+1][i]),[tile(k,lo,y0),tile(k,hi,y0),tile(k,hi,y1),tile(k,lo,y1)])
    if abs(deg1-deg0)<359:
        for i in [0,n]:
            a=[r[i] for r in rings[:-1]]
            if i==n:a=a[::-1]
            face(a,[tile(0,.3+.15*cos(j*2*pi/len(a)),.3+.15*sin(j*2*pi/len(a))) for j in range(len(a))],False)
def bezel(r,r2,z0,z1,k,deg0=0,deg1=360,n=64,b=.002,xf=None):
    b=min(b,(r-r2)*.33,(z1-z0)*.33)
    sec=[(r-b,z0),(r,z0+b),(r,z1-b),(r-b,z1),(r2+b,z1),(r2,z1-b),(r2,z0+b),(r2+b,z0),(r-b,z0)]
    ring(sec,k,deg0,deg1,n,xf=xf)
def lens(r,z,h,k):
    # Curved optical diaphragm: UVs radial rather than strip-wrapped.
    ns=64; lst=None
    for q in range(12):
        t=q/11;rr=max(r*.0005,r*(1-t));zz=z+h*(1-(rr/r)**2)
        row=[]
        for i in range(ns+1):
            a=2*pi*i/ns; row.append(pt((rr*cos(a),rr*sin(a),zz)))
        if lst:
            for i in range(ns):
                ids=(lst[i],lst[i+1],row[i+1],row[i]);coords=[tile(k,.5+v[ii][0]/(2*r),.5+v[ii][2]/(2*r)) for ii in ids];face(ids,coords)
        lst=row
def torus(R,minor,k,xf=None,deg0=0,deg1=360,N=72,M=10):
    if xf is None:xf=lambda x:x
    rows=[]
    for j in range(M+1):
        a=j*2*pi/M; rows.append((R+minor*cos(a),minor*sin(a)))
    ring(rows,k,deg0,deg1,N,xf=xf)
def approxwire(points,r,k,steps=6,n=8):
    base=[Vector(x) for x in points]; samples=[]
    for j in range(len(base)-1):
        a,b,c,d=base[max(j-1,0)],base[j],base[j+1],base[min(len(base)-1,j+2)]
        for i in range(steps):
            t=i/steps; samples.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
    samples.append(base[-1]);last=None;prev=None
    for j,c in enumerate(samples):
        tangent=(samples[min(len(samples)-1,j+1)]-samples[max(0,j-1)]).normalized()
        if prev is None: prev=Vector((0,0,1)) if abs(tangent.z)<.88 else Vector((1,0,0))
        b=(prev-tangent*tangent.dot(prev)).normalized();u=tangent.cross(b);prev=b
        row=[pt(c+r*(b*cos(a*2*pi/n)+u*sin(a*2*pi/n))) for a in range(n+1)]
        if last:
            for i in range(n):
                ids=(last[i],last[i+1],row[i+1],row[i]);face(ids,[tile(k,i/n,(j-1)/len(samples)),tile(k,(i+1)/n,(j-1)/len(samples)),tile(k,(i+1)/n,j/len(samples)),tile(k,i/n,j/len(samples))])
        last=row
# Materials: 0 black diecast,1 ivory ceramic,2 machined steel,3 copper,4 gasket,5 petrol blue,6 orange paint,7 dark lens,
# 8 cyan emitter,9 white silk screen,10 brass,11 caution paint,12 service tag,13 optical pupil,14 black grille,15 dark composite.
# Coil housing with cast shoulders and a visibly stepped rear electronics bucket.
ring([(.065,-.145),(.091,-.141),(.11,-.121),(.133,-.106),(.16,-.058),(.174,-.042),(.179,-.027),(.179,.038),(.167,.051),(.14,.059),(.138,-.008),(.09,-.093),(.039,-.124),(.035,-.143),(.065,-.145)],0, n=96)
# Pressed cooling leaf stack to rear of lens; seven staggered slots/clipped flares.
for i in range(7):
    z=-.132+.012*i;r=.104+i*.0073
    for c in range(4):bezel(r,r-.024,z,z+.0039,2 if i in (0,5) else 0,c*90+4,c*90+83,18,.0008)
bezel(.077,.045,-.149,-.138,3,n=48)
bezel(.046,.015,-.151,-.143,14,n=40)
# Base gimbal carrier; front rim and forged perimeter clamp, with isolated housing.
bezel(.235,.207,-.040,-.017,0,n=96,b=.005)
bezel(.236,.224,-.022,-.007,2,n=96,b=.002)
for j,(begin,end) in enumerate([(9,70),(76,138),(146,213),(220,279),(286,357)]):
    # Free space between sectors, black relief edge and bone ceramic section jackets.
    bezel(.242,.185,-.022,.028,0,begin-1,end+1,19,.003)
    ring([(.230,-.014),(.244,-.006),(.246,.009),(.242,.023),(.226,.038),(.197,.042),(.19,.035),(.19,.005),(.202,-.012),(.230,-.014)],1 if j not in (2,4) else (5 if j==2 else 6),begin,end,24,tags={0:0,1:2,7:0})
    bezel(.222,.219,.039,.042,2,begin+3,end-3,17,.0005)
    # Molded lid lip and copper thermal gasket visible at splits.
    bezel(.229,.199,.0375,.042,3,begin+1.2,begin+2.6,2,.0004)
    for ang in [begin+7,end-7]:
        a=radians(ang);x=.209*cos(a);y=.209*sin(a)
        tr=lambda p,x=x,y=y:(p[0]+x,p[1]+y,p[2])
        bezel(.0068,.0029,.041,.045,2,n=12,b=.0006,xf=tr)
        bezel(.003,.0004,.043,.0442,0,n=6,b=.0001,xf=tr)
# Central barrel built up in layers, not a featureless crystal.
bezel(.167,.101,.027,.077,15,n=96,b=.009)
bezel(.162,.143,.073,.082,2,n=96,b=.0015)
bezel(.155,.146,.081,.087,3,n=96,b=.001)
bezel(.144,.102,.069,.104,0,n=96,b=.004)
bezel(.131,.106,.102,.108,5,n=80,b=.0013)
for j in range(52):
    a=j*360/52
    bezel(.144,.134,.097,.104,2 if j%13==0 else 0,a,a+3.1,2,.001)
bezel(.107,.098,.094,.1085,2,n=80,b=.001)
# Broad aquamarine optic with dark iris, nested reading rings, individually shaped aperture leaves.
lens(.098,.096,.0085,7)
for j in range(8):
    a=j*2*pi/8;aa=[a-.23,a+.50,a+.85,a+.77,a+.17]
    rr=[.086,.092,.057,.043,.053]
    ids=[pt((r*cos(t),r*sin(t),.105+.0018*j/8)) for r,t in zip(rr,aa)]
    face(ids,[tile(5,.25+.21*cos(t),.5+.32*sin(t)) for t in aa],False)
bezel(.051,.047,.106,.109,3,n=64,b=.0005)
lens(.047,.107,.006,13)
bezel(.038,.036,.1122,.1138,8,n=64,b=.00025)
# Broad cyan segments, guarded by darker glass lips. Distant beacon, not a toy glow ball.
for a in (16,134,249):
    bezel(.180,.170,.061,.071,4,a-9,a+40,19,.001)
    bezel(.178,.174,.071,.074,8,a-8,a+39,19,.0005)
    for t in range(3):bezel(.179,.171,.071,.075,2,a+t*13,a+t*13+.8,1,.0005)
# Nickel cage on trunnions, tilted and open on the view side.
tilt=radians(67)
def cage(p):
    x,y,z=p
    return (x*.98,y*cos(tilt)-z*sin(tilt),y*sin(tilt)+z*cos(tilt)-.015)
bezel(.264,.248,-.009,.013,2,3,176,58,.0022,xf=cage)
bezel(.264,.248,-.009,.013,5,183,357,58,.0022,xf=cage)
for a in [18,124,212,296]:
    bezel(.2647,.259,.012,.0146,1,a,a+21,9,.00045,xf=cage)
# Side isolation boots and trunnion axis sockets.
for side in [-1,1]:
    def pivot(p,s=side):
        x,y,z=p;return (s*(.226+z),y,-.014-s*x)
    bezel(.035,.008,-.028,.025,4,n=36,b=.004,xf=pivot)
    bezel(.030,.005,.020,.034,2,n=36,b=.003,xf=pivot)
    bezel(.015,.006,.034,.036,10,n=24,b=.00045,xf=pivot)
    bezel(.008,.002,.033,.0362,0,n=6,b=.0003,xf=pivot)
# Slender tether and insulated second line trace a real path from barrel to power pack.
for dx,k,r in [(0,4,.0068),(.011,3,.0033)]:
    cable=[(.128+dx,-.036,-.104),(.155+dx,-.081,-.122),(.164+dx,-.154,-.112),(.139+dx,-.204,-.081),(.086+dx,-.223,-.043),(.022+dx,-.215,-.029)]
    approxwire(cable,r,k,6,9)
# Small surface-bonded service plaque: one integrated print, non emissive.
def plaque(cx,cy,z,w,h,k):
    ids=[pt((cx-w*.5,cy-h*.5,z)),pt((cx+w*.5,cy-h*.5,z)),pt((cx+w*.5,cy+h*.5,z)),pt((cx-w*.5,cy+h*.5,z))]
    face(ids,[tile(k,0,0),tile(k,1,0),tile(k,1,1),tile(k,0,1)],False)
plaque(-.009,.211,.0435,.068,.019,12)
# 3 notches of contrasting silk print found on old industrial optics.
for a in range(3):bezel(.213,.20,.042,.043,9,307+a*3,309+a*3,2,.00025)
# A backlit vent on the rear (not a second forward optic).
for a in [20,140,260]:
    bezel(.071,.061,-.151,-.148,8,a,a+47,12,.0005)
# Texture authoring. Four maps, shared by every surface in this small prop; real photographed
# steel grain for large areas, separate fabrication marks, optical rings and pad printing.
S=256;Y,X=np.mgrid[0:S,0:S];A=np.zeros((4*S,4*S,3),np.uint8);M=np.zeros((4*S,4*S,4),np.uint8);N=np.zeros_like(A);E=np.zeros_like(A)
def loadphoto(file):
    im=bpy.data.images.load(str(steel/file));w,h=im.size[:]
    pix=np.empty(w*h*4,dtype=np.float32);im.pixels.foreach_get(pix);arr=pix.reshape(h,w,4)[::max(1,h//S),::max(1,w//S),:3][:S,:S,:3].mean(axis=-1)
    bpy.data.images.remove(im);return (arr-arr.mean())/(arr.std()+1.e-6)
photo=loadphoto('CS_SteelPetrol_Base.png'); second=loadphoto('CS_PatchDeck_Base.png')
palette=[(47,54,60),(187,186,166),(153,167,174),(169,99,61),(27,28,30),(42,71,77),(185,83,36),(16,44,55),(45,175,172),(218,214,178),(154,127,81),(204,163,66),(33,44,47),(22,83,84),(20,28,30),(50,56,59)]
metals=[.72,.18,.93,.91,.01,.41,.42,.33,.15,.08,.91,.15,.28,.3,.81,.19]
gloss=[.49,.62,.75,.70,.24,.52,.46,.88,.62,.48,.67,.40,.39,.83,.44,.49]
font={
'W':('101','101','111','111','101'),'R':('110','101','110','101','101'),'D':('110','101','101','101','110'),
'0':('111','101','101','101','111'),'4':('101','101','111','001','001'),'S':('111','100','111','001','111'),
'Y':('101','101','010','010','010'),'N':('101','111','111','111','101'),'C':('111','100','100','100','111'),
'7':('111','001','010','010','010'),'I':('111','010','010','010','111'),'-':('000','000','111','000','000'),
' ':('000',)*5 }
def lettering(img,txt,x,y,w,h,color):
    for ch in txt:
        for j,row in enumerate(font.get(ch,font[' '])):
            for i,c in enumerate(row):
                if c=='1':img[y+(4-j)*h:y+(5-j)*h,x+i*w:x+(i+1)*w]=color
        x+=4*w
def u8(a):return np.clip(a,0,255).astype(np.uint8)
for k in range(16):
    noise=np.random.default_rng(42+k);g=noise.normal(0,1,(S,S))
    shot=np.roll(photo if k%2 else second,(k*17,k*8),axis=(0,1))
    brush=(noise.normal(0,1,(S,1))*.58+.42*g)
    a=np.zeros((S,S,3))+palette[k];metal=np.ones((S,S))*metals[k];sm=np.ones((S,S))*gloss[k]
    rough=shot*.019+brush*.014;glaze=np.zeros((S,S))
    if k not in (7,8,13):
        a+=np.clip(shot,-2.5,2.5)[:,:,None]*(5.7 if k in (0,1,5,6,15) else 4)+brush[:,:,None]*1.2
        # fine finish cuts with finite length, random angle and depth
        for sc in range(24):
            x0,y0=noise.uniform(0,S,2);length=noise.uniform(6,57);ang=noise.uniform(-.17,.23)+(pi*.5 if sc%7==0 else 0)
            s=(X-x0)*cos(ang)+(Y-y0)*sin(ang);t=-(X-x0)*sin(ang)+(Y-y0)*cos(ang)
            mask=np.maximum(0,1-np.abs(t)/noise.uniform(.45,1.05))*np.maximum(0,np.minimum(np.minimum((s+length/2)*.24,(length/2-s)*.24),1))
            glaze+=mask
        a+=glaze[:,:,None]*(17 if k not in (4,9) else 7); sm-=glaze*.10
    if k==15:
        weave=(np.mod(X+Y,9)<3)*3-(np.mod(X-Y,9)<3)*2
        a+=weave[:,:,None]
    rr=np.sqrt(((X-127.5)/119)**2+((Y-127.5)/119)**2);ang=np.arctan2(Y-127.5,X-127.5)
    em=np.zeros_like(a);height=np.clip(shot,-2,2)*.015+brush*.012-glaze*.23
    if k in (7,13):
        rings=np.exp(-((rr-.67)/.029)**2)+.32*np.exp(-((rr-.76)/.008)**2)
        spec=np.exp(-(((X-95)/55)**2+((Y-176)/19)**2))*.72+np.exp(-(((X-177)/34)**2+((Y-74)/10)**2))*.42
        a=np.array([12,36,43])+rings[:,:,None]*np.array([17,50,45])+spec[:,:,None]*np.array([40,65,56])
        if k==13:
            edge=(.48+.52*(np.cos(ang*32)**4))*np.exp(-((rr-.55)/.2)**2)
            pupil=np.exp(-(rr/.23)**6);a+=edge[:,:,None]*np.array([32,94,83]);a*=1-.76*pupil[:,:,None]
            em=edge[:,:,None]*np.array([23,115,106])+rings[:,:,None]*np.array([20,99,90])
        height[:]=0
    if k==8:
        grid=(.8+.2*np.sin(X*.36)**2)*(.86+.14*np.sin(Y*.61)**2)
        em=grid[:,:,None]*np.array([29,209,196]);height[:]=0
    if k==12:
        a[:]=[29,37,42]
        a[30:38,10:246]=[173,121,58];a[205:210,10:246]=[173,121,58]
        lettering(a,'WRD-04',21,100,8,17,(198,198,174));lettering(a,'SYNC 07',22,52,5,6,(105,163,158))
        for jj in range(13):a[186:197,22+jj*15:27+jj*15]=[164,171,157]
    ys=slice((k//4)*S,(k//4+1)*S);xs=slice((k%4)*S,(k%4+1)*S)
    A[ys,xs]=u8(a);M[ys,xs,0]=u8(255*metal);M[ys,xs,1]=u8(245+np.clip(shot,-2,1.6)*3);M[ys,xs,3]=u8(255*(sm-rough))
    dy,dx=np.gradient(height);N[ys,xs]=u8(np.stack([127.5-dx*107,127.5-dy*107,np.ones_like(dx)*254],axis=-1))
    E[ys,xs]=u8(em)
def png(path,im):
    def chunk(t,data):return struct.pack('!I',len(data))+t+data+struct.pack('!I',zlib.crc32(t+data)&0xffffffff)
    h,w,c=im.shape;arr=b''.join(b'\0'+i.tobytes() for i in im[::-1])
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('!2I5B',w,h,8,2 if c==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(arr,7))+chunk(b'IEND',b''))
def gid(s):return hashlib.sha256(('tz/ward-relay/v1/'+s).encode()).hexdigest()[:32]
def meta(out,src,tag):
    a=src.read_text(encoding='utf-8-sig')
    a=re.sub(r'(?m)^guid: [a-fA-F0-9]+','guid: '+gid(tag),a)
    return a
def put(path,text):path.write_text(text.replace('\r\n','\n'),encoding='utf8')
for im,tag,source in [(A,'Base','Base'),(M,'MetalAOGloss','Mask'),(N,'Normal','Normal'),(E,'Glow','Base')]:
    p=art/('WR04_'+tag+'.png');png(p,im)
    opts=meta(p,steel/('CS_SteelPetrol_'+source+'.png.meta'),tag).replace('maxTextureSize: 2048','maxTextureSize: 1024')
    put(Path(str(p)+'.meta'),opts)
mat=(steel/'CS_SteelPetrol.mat').read_text(encoding='utf-8-sig')
for source,tag in [('Base','Base'),('Normal','Normal'),('Mask','MetalAOGloss')]:
    old=re.search(r'(?m)^guid: (\w+)',(steel/('CS_SteelPetrol_'+source+'.png.meta')).read_text()).group(1)
    mat=mat.replace(old,gid(tag))
mat=mat.replace('  - _NORMALMAP','  - _EMISSION\n  - _NORMALMAP').replace('m_Name: CS_SteelPetrol','m_Name: WR04 Surface').replace('_EmissionMap:\n        m_Texture: {fileID: 0}','_EmissionMap:\n        m_Texture: {fileID: 2800000, guid: '+gid('Glow')+', type: 3}').replace('_EmissionColor: {r: 0, g: 0, b: 0','_EmissionColor: {r: 1.65, g: 1.65, b: 1.65').replace('m_LightmapFlags: 4','m_LightmapFlags: 0')
put(art/'WR04_Surface.mat',mat)
put(art/'WR04_Surface.mat.meta',meta('',steel/'CS_SteelPetrol.mat.meta','surf'))
# Mesh in metres, Blender-native authoring Z-up / export to Unity Y-up.
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
me=bpy.data.meshes.new('WR04 optical relay');me.from_pydata(v,[],f);me.update()
assert len(me.loops)==len(uv)
um=me.uv_layers.new(name='SurfaceAtlas');um.data.foreach_set('uv',np.asarray(uv,dtype=np.float32).ravel())
me.polygons.foreach_set('use_smooth',smooth);me.update()
holder=bpy.data.objects.new('WR04_ServiceRelay',me);bpy.context.collection.objects.link(holder)
material=bpy.data.materials.new('WR04_Surface');me.materials.append(material)
bpy.context.view_layer.objects.active=holder;holder.select_set(True)
base_name='WR04_ServiceRelay';lodobjects=[]
for lod,ratio in enumerate((.40,.115,.029)):
    o=holder.copy();o.data=holder.data.copy();bpy.context.collection.objects.link(o);o.name=base_name+'_LOD'+str(lod)
    bpy.context.view_layer.objects.active=o
    mod=o.modifiers.new('Camera-distance detail','DECIMATE');mod.decimate_type='COLLAPSE';mod.ratio=ratio;mod.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=mod.name);o.data.name=o.name+'Mesh';o.data.calc_loop_triangles();print('WARD_LOD',lod,len(o.data.loop_triangles));lodobjects.append(o)
holder.select_set(False)
for o in lodobjects:o.select_set(True)

out=art/'WardRelayShell.fbx';bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,object_types={'MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_space_transform=True,bake_space_transform=False,apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='OFF',use_triangles=True)
fbxmeta=meta('',root/'Assets/_Project/Models/Stage3/KamikazeBomb.fbx.meta','fbx').replace('importAnimation: 1','importAnimation: 0').replace('animationType: 2','animationType: 0').replace('  externalObjects: {}','  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: WR04_Surface\n    second: {fileID: 2100000, guid: '+gid('surf')+', type: 2}')
put(Path(str(out)+'.meta'),fbxmeta)
put(Path(str(art)+'.meta'),meta('',steel.parent/'CyberStreet.meta','folder'))
me.calc_loop_triangles()
print('WARD_RELAY_PROOF',len(me.vertices),'vertices',len(me.loop_triangles),'tris', 'extent metres',tuple(round(x,3) for x in holder.dimensions), 'UV count',len(um.data),'FBX',out.stat().st_size)

