from pathlib import Path
import math, json, zipfile, re, random, os, array
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi,exp,sqrt
ROOT=Path(r'G:\GitRepos\Project0')
S=ROOT/'ArtSource/HumanCast/Shared'
D=ROOT/'ArtSource/HumanCast/Hunter'
T=D/'Surfaces'
T.mkdir(parents=True,exist_ok=True)
Z=zipfile.ZipFile(S/'makehuman_system_assets_cc0.zip')
LM=json.loads((S/'hm08_landmarks.json').read_text())
scale=LM['source_transform']['scale'];floor=LM['source_transform']['source_floor_y']
rng=random.Random(3107)
# Isolate concurrent workshops: own new scene and collections, never delete an existing user's objects or overwrite other source files.
for prior in bpy.data.scenes:
    if prior.get('actor')=='MOTH':
        for coll in prior.collection.children:
            if coll.name=='MOTH_EXPORT':coll.name='MOTH_EXPORT previous'
sc=bpy.data.scenes.new('MOTH · signal bureau')
# Retain a unique export collection in saved file, discard previous actors only in a freshly-created isolated mainfile via parent MCP snapshot.
C=bpy.data.collections.new('MOTH_EXPORT');sc.collection.children.link(C)
Q=bpy.data.collections.new('MOTH | portrait studio');sc.collection.children.link(Q)
def obj(name, verts, faces, mat=None, uv=None, uvi=None):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    o=bpy.data.objects.new(name,m);C.objects.link(o)
    if uv:
        lay=m.uv_layers.new(name='SurfaceUV');lay.data.foreach_set('uv',np.asarray([uv[i] for p in uvi for i in p],dtype=np.float32).reshape(-1))
    if mat:m.materials.append(mat)
    for p in m.polygons:p.use_smooth=True
    return o
def read(lines):
    vt=[];uv=[];fs=[];ui=[];gg=[];g=''
    for r in lines:
        s=r.split()
        if not s:continue
        if s[0]=='v':vt.append(list(map(float,s[1:4])))
        elif s[0]=='vt':uv.append(list(map(float,s[1:3])))
        elif s[0]=='g':g=' '.join(s[1:])
        elif s[0]=='f':
            f=[k.split('/') for k in s[1:]]
            fs.append([int(k[0])-1 for k in f]);ui.append([int(k[1])-1 if len(k)>1 and k[1] else 0 for k in f]);gg.append(g)
    return np.array(vt),uv,fs,ui,gg
src,uvbody,bodyfs,bodyui,groups=read((S/'hm08_source.obj').read_text().splitlines())
def xyz(p):return (p[0]*scale,-p[2]*scale,(p[1]-floor)*scale)
def gauss(x,c,w):return exp(-((x-c)/w)**2)
def sculpt(p):
    x,y,z=xyz(p)
    # Shoulder breadth, narrower hips, slightly stooped occiput. Asymmetric nose, brows, jaw pad and jowl.
    x*=1+.105*gauss(z,1.35,.19)-.035*gauss(z,1.00,.13)
    y+=.010*gauss(z,1.49,.18)
    f=gauss(y,-.133,.075)
    y-=.0065*gauss(z,1.633,.019)*gauss(abs(x),.038,.033)*f
    x+=.0032*gauss(x,0,.022)*gauss(z,1.607,.034)*f
    x*=1+.019*gauss(z,1.555,.034)*f
    z-=.0028*gauss(x,-.047,.042)*gauss(z,1.635,.041)*f
    y+=.0028*gauss(abs(x),.050,.019)*gauss(z,1.60,.022)*f
    y-=.0021*gauss(z,1.58,.037)*gauss(abs(x),.049,.016)*f
    z-=.0018*gauss(z,1.644,.0065)*gauss(abs(x),.033,.021)*gauss(y,-.148,.026)
    return (x,y,z)
def img(rel,kind='',alter=''):
    p=T/Path(rel).name
    if not p.exists():p.write_bytes(Z.read(rel))
    im=bpy.data.images.load(str(p),check_existing=True)
    if kind=='N':im.colorspace_settings.name='Non-Color'
    if alter:
        dest=T/('MOTH_'+alter+'.png')
        if not dest.exists():
            w,h=im.size[:]; a=np.zeros(w*h*4,dtype=np.float32);im.pixels.foreach_get(a);a=a.reshape(h,w,4);lum=a[:,:,0]*.28+a[:,:,1]*.55+a[:,:,2]*.17
            if alter=='Ash_weave': # preserve seams, polished edges and distinct lining; desaturate and cast muted warm/cool shadows
                for c,k in enumerate((.71,.78,.85)):a[:,:,c]=np.maximum(0,(a[:,:,c]*.29+lum*.71)*k)
            elif alter=='Salt_pepper':
                for c,k in enumerate((1.0,.95,.91)):a[:,:,c]=np.minimum(1,(lum*.97+.017)*k)
            nq=bpy.data.images.new(dest.stem,w,h,alpha=True);nq.pixels.foreach_set(a.reshape(-1));nq.filepath_raw=str(dest);nq.file_format='PNG';nq.save();bpy.data.images.remove(nq)
        im=bpy.data.images.load(str(dest),check_existing=True)
    return im
def mat(name,col=(.13,.14,.15),r=.5,metal=0,base=None,normal=None,alpha=False,alter='',emit=0):
    m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Roughness'].default_value=r;bs.inputs['Metallic'].default_value=metal
    if base:
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=img(base,alter=alter);nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
        if alpha:nt.links.new(t.outputs['Alpha'],bs.inputs['Alpha']);m['alpha_clip']=True
    if normal:
        n=nt.nodes.new('ShaderNodeTexImage');n.image=img(normal,'N');b=nt.nodes.new('ShaderNodeNormalMap');b.inputs['Strength'].default_value=.79;nt.links.new(n.outputs['Color'],b.inputs['Color']);nt.links.new(b.outputs[0],bs.inputs['Normal'])
    if emit:bs.inputs['Emission Color'].default_value=(*col,1);bs.inputs['Emission Strength'].default_value=emit
    return m
hide=set()
def proxy(key,name,m,head=False):
    a=key+'/'+key.rsplit('/',1)[1]
    raw,uv,fs,fi,g=read(Z.read(a+'.obj').decode().splitlines())
    v=[];dims=np.ones(3); section=''; h=set()
    for r in Z.read(a+'.mhclo').decode().splitlines():
        l=r.split()
        if not l or r.startswith('#'):continue
        if l[0] in ('x_scale','y_scale','z_scale'):
            i='xyz'.index(l[0][0]);dims[i]=abs(src[int(l[1]),i]-src[int(l[2]),i])/float(l[3]);continue
        if l[0]=='verts':section='verts';continue
        if l[0]=='delete_verts':section='hide';continue
        if not l[0][0].isdigit():section='';continue
        if section=='verts':
            if len(l)==1:p=src[int(l[0])]
            else:p=np.sum(src[np.array(l[0:3],int)]*np.array(l[3:6],float)[:,None],axis=0)+np.array(l[6:9],float)*dims
            v.append(sculpt(p))
        elif section=='hide':
            for aa,bb in re.findall(r'(\d+)(?:\s*-\s*(\d+))?',r):h.update(range(int(aa),int(bb or aa)+1))
    if len(v)!=len(raw):raise ValueError((key,len(v),len(raw)))
    if 'clothes/' in key:hide.update(h)
    o=obj(name,v,fs,m,uv,fi);o['source_asset']=key
    if head:
        vg=o.vertex_groups.new(name='Head');vg.add(list(range(len(v))),1,'REPLACE')
    return o
def fixed(o,n):
    vg=o.vertex_groups.new(name=n);vg.add(list(range(len(o.data.vertices))),1,'REPLACE');return o
coat='clothes/male_casualsuit05/male_casualsuit05'
boot='clothes/shoes03/shoes03'
coatM=mat('MOTH | washed ash cotton drill, wool shirt and indigo denim',r=.80,base=coat+'_diffuse.png',normal=coat+'_normal.png',alter='Ash_weave')
jacket=proxy('clothes/male_casualsuit05','01 | long service jacket, trousers, tailored sleeve cuff',coatM)
boots=proxy('clothes/shoes03','02 | tall oiled transit boots with armoured rubber caps',mat('MOTH | oiled leather and vulcanized sole',r=.52,base=boot+'_diffuse.png'))
# Lengthen the actual jacket shell, not the skin or jeans, preserving cuffs and upper pockets.
me=jacket.data
vcomp=list(range(len(me.vertices)))
def rootv(i):
    while i!=vcomp[i]:vcomp[i]=vcomp[vcomp[i]];i=vcomp[i]
    return i
for e in me.edges:
    a,b=e.vertices;vcomp[rootv(a)]=rootv(b)
coatset=rootv(236);pantsset=rootv(1918)
for i,v in enumerate(me.vertices):
    if rootv(i)==pantsset:
        x,y,z=v.co
        if z<.86:
            center=(.23-.13*z/.86)*(-1 if x<0 else 1)
            taper=.075*gauss(z,.55,.31)+.032
            v.co=(x+(x-center)*taper,y*(1+taper*.82),z)
    if rootv(i)!=coatset:continue
    x,y,z=v.co
    if z>.904:continue
    t=min(1.,max(0.,(.904-z)/.049));t=t*t*(3-2*t)
    a=math.atan2(x,-y+.001)
    # Back and stage left fall to the knee; front opens and tips lift just off each thigh.
    back=.5-.5*cos(a); side=.5+.5*sin(a)
    dz=(.103+.082*back+.057*side+.022*sin(3*a+.3))*t
    fac=1+.205*t+.036*t*sin(a*8+t*1.6)
    v.co=(x*fac+.010*t*t,y*(1+.19*t+.031*t*sin(7*a+.4))+.005*t*sin(4*a),z-dz)
me.update()
skin=mat('MOTH | aged human skin',r=.49,base='skins/old_caucasian_male/old_lightskinned_male_diffuse.png');skin.node_tree.nodes.get('Principled BSDF').inputs['Subsurface Weight'].default_value=.075
fs=[];ui=[]
for k,f in enumerate(bodyfs):
    if groups[k]=='body' and not all(j in hide for j in f):fs.append(f);ui.append(bodyui[k])
idx=sorted(set(j for f in fs for j in f));index={i:k for k,i in enumerate(idx)}
baseids=LM['hm08_body_obj_zero_based_to_source_index'];deltas={baseids[i]:Vector((x,y,z)) for i,x,y,z in json.loads((S/'hm08_faces.json').read_text())['displacements']['MOTH']}

def face_relax(p):
    x,y,z=p
    if z<1.516:return Vector(p) # Below the mandible never alter the already-verified neck seam.
    w=max(0.,min(1.,(z-1.516)/.022))
    front=gauss(y,-.148,.067)*w; k=abs(x)
    # Weight is millimetric; keep recognizable old-human proportions and cease reshaping at the neck.
    x*=1+front*(.048*gauss(z,1.628,.030)-.055*gauss(z,1.554,.027))
    # Less overprojecting nose tip, a softly receding jaw, and a calmer non-pinched mouth.
    y+=front*(.0040*gauss(z,1.603,.013)*gauss(k,.008,.015)-.00115*gauss(z,1.595,.031)*gauss(k,.049,.018))
    x*=1-.063*front*gauss(z,1.603,.019)*gauss(k,.012,.020)
    z+=front*(.00125*gauss(z,1.569,.010)*gauss(k,.030,.009)+.0016*gauss(z,1.538,.016)*gauss(k,0,.027))
    # Relax lifted internal brows / lower upper lid. Avoid pulling the canthi by limiting the region.
    upper=-.00043*gauss(k,.036,.014)*gauss(z,1.642,.007)
    lower=+.00045*gauss(k,.036,.013)*gauss(z,1.626,.005)
    inner=-.0021*gauss(k,.024,.014)*gauss(z,1.658,.010)
    outer=+.00074*gauss(k,.055,.012)*gauss(z,1.653,.010)
    z+=front*(upper+lower+inner+outer)
    return Vector((x,y,z))

def facept(j):
    p=Vector(sculpt(src[j]))
    mix=max(0.,min(1.,(p.z-1.530)/.022))
    p+=deltas.get(j,Vector((0,0,0)))*(.78-.48*mix*mix*(3-2*mix))
    if abs(p.x)>.397 and p.y<-.148 and p.z<1.135:
        v=Vector(LM['joint_centers'][('l-' if p.x>0 else 'r-')+'hand'])
        # Six percent change at the palm/fingertips, exactly zero at cuff transition.
        t=max(0,min(1,(-p.y-.148)/.064));p+=(p-v)*(.060*t*t*(3-2*t))
    return face_relax(p) if p.z>1.516 else p
body=obj('03 | human skin · hooked nose and weathered jaw', [facept(j) for j in idx],[[index[i] for i in f] for f in fs],skin,uvbody,ui)
att=body.data.attributes.new('hm08_source_id','INT','POINT');att.data.foreach_set('value',idx)
for k,rows in json.loads((S/'cc0_weights.mixamo_unity.json').read_text())['weights'].items():
    rr=[(index[i],w) for i,w in rows if i in index and w>.0001]
    if rr:
        vg=body.vertex_groups.new(name=k)
        for i,w in rr:vg.add([i],w,'REPLACE')

eye_mat=mat('MOTH | dark hazel eyes, real sclera/cornea roughness',r=.46,base='eyes/materials/brown_eye.png',alpha=True)
def paint_organic_eye(ma):
    nt=ma.node_tree;bs=nt.nodes.get('Principled BSDF');base=nt.nodes.get('Image Texture');w,h=base.image.size[:]
    pix=np.empty(w*h*4,dtype=np.float32);base.image.pixels.foreach_get(pix);rgba=pix.reshape(h,w,4);yy,xx=np.mgrid[0:h,0:w];u=xx/w;v=yy/h
    rad=np.minimum(np.hypot(u-.708,v-.700),np.hypot(u-.291,v-.289))
    iris=np.clip((.112-rad)/.017,0,1)*np.clip((rad-.027)/.020,0,1)
    sclera=np.clip((rad-.105)/.025,0,1)
    # Warm brown with olive-gold fibers, off-white sclera rather than glowing paper.
    rgba[:,:,:3]=np.clip(rgba[:,:,:3]*(1-.10*sclera[:,:,None])+iris[:,:,None]*np.array((-.013,.012,.014))+.011*sclera[:,:,None],0,1)
    def output(label,array,data=False):
        im=bpy.data.images.new(label,w,h,alpha=not data)
        if data:im.colorspace_settings.name='Non-Color'
        im.pixels.foreach_set(np.float32(array).reshape(-1));im.filepath_raw=str(T/(label+'.png'));im.file_format='PNG';im.save();return im
    base.image=output('MOTH_hazel_albedo',rgba)
    gloss=np.clip((.129-rad)/.043,0,1);rough=.467-.176*gloss
    rgba[:,:,:3]=rough[:,:,None]
    n=nt.nodes.new('ShaderNodeTexImage');n.image=output('MOTH_eye_roughness',rgba,True);nt.links.new(n.outputs['Color'],bs.inputs['Roughness']);bs.inputs['Specular IOR Level'].default_value=.31
paint_organic_eye(eye_mat)
eye=proxy('eyes/low-poly','04 | human eyes, shaded hazel irises',eye_mat,True)

unused_hair=None
# Original human scalp groom supersedes the generic hair cap.
if False:hair=proxy('hair/short02','05 | salt-and-pepper side swept hair',mat('MOTH | salt and pepper short hair',base='hair/short02/short02_diffuse.png',normal='hair/short02/short02_normal.png',alpha=True,r=.57,alter='Salt_pepper'),True)
brow=proxy('eyebrows/eyebrow010','06 | softer mature brows',mat('MOTH | salt-dark eyebrows',base='eyebrows/eyebrow010/eyebrow010.png',alpha=True,r=.77),True)
lash=proxy('eyelashes/eyelashes01','07 | upper and lower lashes',mat('MOTH | fine eyelash hairs',base='eyelashes/eyelashes01/eyelashes01.png',alpha=True,r=.64),True)
for ob in (brow,lash):
    for v in ob.data.vertices:v.co=face_relax(v.co)
    ob.data.update()
# Geometry anchored to actual garment and face vertices; layered construction is projected to curved surfaces.
def BV(o):return BVHTree.FromPolygons([v.co for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons])
jtree=BV(jacket);ftree=BV(body)
def hit(x,z,bvh=jtree,gap=.002,side=-1,fallback=-.115):
    p,n,k,d=bvh.ray_cast(Vector((x,side*.8,z)),Vector((0,-side,0)),1.6)
    return Vector((x,p.y+gap*side if p else fallback,z))

# Project brow hairs onto modified forehead rather than burying them beneath new eyelid geometry.
for v in brow.data.vertices:
    x,y,z=v.co
    p,n,k,d=ftree.ray_cast(Vector((x,-.4,z)),Vector((0,1,0)),.52)
    if p and p.y<-.020 and abs(p.y-y)<.018:
        v.co.y=p.y-.00066
brow.data.update()

def ribbon(name,path,width,m,off=.0,tree=jtree,side=-1):
    vs=[];ff=[];uv=[];ui=[]
    for j in range(len(path)-1):
        a,b=Vector(path[j]),Vector(path[j+1]);steps=max(1,int((b-a).length/.009))
        for k in range(steps+(1 if j==len(path)-2 else 0)):
            p=a.lerp(b,k/steps);q=(b-a).normalized();t=Vector((-q.y,q.x))*(width/2)
            for s in (-1,1):
                f=p+t*s;vs.append(hit(f.x,f.y,tree,.003+off,side))
    for j in range(len(vs)//2-1):
        i=2*j;ff.append((i,i+1,i+3,i+2));s=j/(len(vs)//2);uv.extend([(0,s),(1,s),(1,s+.08),(0,s+.08)]);ui.append(list(range(len(uv)-4,len(uv))))
    o=obj(name,vs,ff,m,uv,ui);return o
def tube(name,paths,m,sides=8,fix=None):
    vs=[];fs=[]
    for pts,rad in paths:
        off=len(vs); prev=None
        for j,pp in enumerate(pts):
            p=Vector(pp);v=(Vector(pts[min(j+1,len(pts)-1)])-Vector(pts[max(0,j-1)])).normalized()
            a=v.cross(Vector((0,1,0)))
            if a.length<.01:a=v.cross(Vector((1,0,0)))
            a.normalize();b=v.cross(a).normalized()
            if prev is not None and a.dot(prev)<0:a=-a;b=-b
            prev=a.copy()
            for k in range(sides):
                r=rad[j] if isinstance(rad,list) else rad;vs.append(p+r*(a*cos(2*pi*k/sides)+b*sin(2*pi*k/sides)))
        for j in range(len(pts)-1):
            for k in range(sides):fs.append((off+j*sides+k,off+j*sides+(k+1)%sides,off+(j+1)*sides+(k+1)%sides,off+(j+1)*sides+k))
    o=obj(name,vs,fs,m);return fixed(o,fix) if fix else o
web=mat('MOTH | faded petroleum seatbelt webbing',(.034,.051,.056),.83);edge=mat('MOTH | faded khaki woven edges',(.24,.18,.108),.87);leather=mat('MOTH | cordovan electronics holster',(.115,.043,.027),.57);brass=mat('MOTH | scratched nickel-brass',(.39,.30,.15),.38,.76);dark=mat('MOTH | gunmetal fasteners',(.051,.064,.071),.32,.82);amber=mat('MOTH | small amber signal diode',(.97,.30,.035),.25,.25,emit=.5)
p=[(-.143,1.449),(-.116,1.39),(-.065,1.322),(0,1.239),(.070,1.155),(.13,1.080),(.154,1.04)]
sling=ribbon('08 | crossbody load strap / forward',p,.048,web,.001)
rev=ribbon('09 | strap around back',[(x,z) for x,z in p],.046,web,.001,side=1)
# parallel tape bound into the webbing on either edge
for sh in [-1,1]:
    ribbon('10 | ochre warp thread',[(x+sh*.017,z+sh*.012) for x,z in p],.0018,edge,.0028)
def localpatch(name,x,z,w,h,m,depth=.009,bevel=.004,tree=jtree):
    y=hit(x,z,tree,.006).y
    # real chamfered section in stacked rings instead of a box
    rings=[]; verts=[]; ff=[]
    for inset,yy in ((bevel,y+.002),(0,y),(0,y-depth+bevel),(bevel*.65,y-depth)):
        u=w*.5-inset;v=h*.5-inset;b=min(bevel,u*.28,v*.28)
        a=[(-u+b,-v),(u-b,-v),(u,-v+b),(u,v-b),(u-b,v),(-u+b,v),(-u,v-b),(-u,-v+b)]
        id=[]
        for xx,zz in a:
            id.append(len(verts));verts.append((x+xx,yy,z+zz))
        rings.append(id)
    for aa,bb in zip(rings,rings[1:]):
        for j in range(8):ff.append((aa[j],aa[(j+1)%8],bb[(j+1)%8],bb[j]))
    ff.append(tuple(rings[-1]));o=obj(name,verts,ff,m);return o,y-depth
o,yy=localpatch('11 | analog field recorder / keyed receiver',.096,1.132,.099,.086,leather,.031,.009)
def plate(name,x,y,z,w,h,m):
    v=[(x-w/2,y,z-h/2),(x+w/2,y,z-h/2),(x+w/2,y,z+h/2),(x-w/2,y,z+h/2)];return obj(name,v,[(0,1,2,3)],m,[(0,0),(1,0),(1,1),(0,1)],[(0,1,2,3)])
label=mat('MOTH | bureau frequency plaque',(.12,.14,.13),.50,.24);bs=label.node_tree.nodes.get('Principled BSDF'); t=label.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(D/'FieldDial.png'),check_existing=True);label.node_tree.links.new(t.outputs['Color'],bs.inputs['Base Color'])
plate('12 | serial plate / scale markings',.096,yy-.0008,1.145,.077,.037,label)
def circle(x,y,z,rx,rz,N=32):return [(x+rx*cos(k*2*pi/N),y,z+rz*sin(k*2*pi/N)) for k in range(N+1)]
tube('13 | selector knob, grille ribs and rivets',[(circle(.120,yy-.002,1.106,.010,.010),.0025)]+[([(x,yy-.0013,1.098),(x+.003,yy-.002,1.098),(x+.004,yy-.002,1.12)],.0014) for x in [.064,.069,.074,.079,.084,.089,.094]],brass)
# Temple insert: a small enamel service plate follows facial topology; opposite eye and lips remain fully exposed.
fp=[(.045,1.633),(.057,1.638),(.065,1.642),(.066,1.649),(.057,1.651)]
r=fixed(ribbon('14 | temporal telemetry inlay / bronze',fp,.0056,brass,.001,ftree),'Head')
fixed(ribbon('15 | green enamel core',fp[:3],.0020,mat('MOTH | oxidised verde enamel',(.020,.22,.173),.32,.48),.002,ftree),'Head')
# Stubble sits on real contour, generated only in the lower beard and sideburn regions. Tiny triangular taper; no cards across the lips.
vv=[];ff=[];body.data.calc_loop_triangles()
for tr in body.data.loop_triangles:
    a,b,c=[body.data.vertices[i].co.copy() for i in tr.vertices];cent=(a+b+c)/3;x,y,z=cent
    if not (1.51<z<1.628 and y<-.068 and y>-.199):continue
    jaw=1.558+.030*(min(1,abs(x)/.07));side=(.061<abs(x)<.086 and z<1.619 and y>-.120)
    if not (z<jaw or side):continue
    if abs(x)<.027 and z>1.543:continue
    n=(b-a).cross(c-a).normalized()
    if n.y>.51:continue
    area=.5*(b-a).cross(c-a).length
    nn=area*37000;N=int(nn)+(rng.random()<nn%1)
    for k in range(N):
        u,v=rng.random(),rng.random()
        if u+v>1:u,v=1-u,1-v
        q=a+(b-a)*u+(c-a)*v+n*.00040;t=Vector((.00027,0,0));tip=q+n*rng.uniform(.0004,.0011)+Vector((.00008,0,-.0006));i=len(vv);vv.extend((q-t,q+t,tip));ff.append((i,i+1,i+2))
if vv:fixed(obj('16 | clipped salt-and-pepper jaw stubble',vv,ff,mat('MOTH | beard pepper',(.058,.052,.044),.8)),'Head')

# Original sidewall telemetry package, earpiece and postauricular lead: conforms to actual human face surface.
def sidehit(y,z,gap=.002):
    p,n,k,d=ftree.ray_cast(Vector((.25,y,z)),Vector((-1,0,0)),.3);return Vector(((p.x if p else .078)+gap,y,z))
def sideplate(name,pts,ma,th=.003):
    vs=[];N=len(pts)
    for gap in (.0004,th):
        for y,z in pts:vs.append(sidehit(y,z,gap))
    fs=[tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
    return fixed(obj(name,vs,fs,ma),'Head')
sideplate('17 | mastoid interface / milled base',[(-.123,1.644),(-.109,1.650),(-.089,1.648),(-.078,1.637),(-.079,1.622),(-.090,1.616),(-.106,1.623),(-.112,1.632)],dark,.0049)
sideplate('18 | scuffed titanium ceramic receiver',[(-.118,1.644),(-.107,1.6465),(-.090,1.644),(-.083,1.637),(-.084,1.627),(-.091,1.622),(-.103,1.626),(-.108,1.634)],brass,.0057)
paths=[]
for cy,cz,r in [(-.094,1.635,.0073),(-.106,1.640,.00165),(-.102,1.630,.0015)]:
    pts=[sidehit(cy+cos(2*pi*j/32)*r,cz+sin(2*pi*j/32)*r,.0077) for j in range(33)];paths.append((pts,.00115))
tube('19 | temporal electrode seals and fasteners',paths,dark,8,'Head')
tube('20 | amber telltale / temple data plug',[([sidehit(-.097,1.635,.0075),sidehit(-.0931,1.635,.0082)],.00135)],amber,10,'Head')
for dz in (0,-.003):
    ps=[(-.092,1.625),(-.081,1.617),(-.077,1.605),(-.080,1.595),(-.086,1.590),(-.099,1.588)]
    tube('21 | braided subdermal lead',[([sidehit(y,z+dz,.0025) for y,z in ps],.00115)],dark,6,'Head')
# Original close-cropped receding hair sculpt: graded scalp underpaint and thousands of individual swept locks.
# Rebuild corresponding source texture in UV space.  This survives game import, unlike a Blender noise node.
def hairline(x,y,z):
    front=np.clip((-y-.082)/.075,0,1)
    side=np.clip(np.abs(x)/.07,0,1)
    threshold=1.583+.055*side*(1-.65*front)+.119*front+.010*np.exp(-((np.abs(x)-.047)/.019)**2)*front+.0014*np.sin(160*x+30*y)
    return z-threshold
def beardfield(x,y,z):
    side=np.abs(x)/.077
    up=1.548+.043*np.clip(side,0,1)+.025*np.clip((y+.114)/.05,0,1)+.0023*np.sin(104*x+41*y)+.0024*np.sin(68*y)
    sideburn=(np.clip((np.abs(x)-.062)/.017,0,1)*np.clip((z-1.558)/.039,0,1)*np.clip((1.628-z)/.010,0,1)*np.clip((-.060-y)/.019,0,1)*np.clip((y+.125)/.03,0,1))
    jaw=np.clip((up-z)/.021,0,1)*np.clip((z-1.511)/.011,0,1)*np.clip((-.051-y)/.028,0,1)
    lip=np.clip((.026-np.abs(x))/.011,0,1)*np.clip((z-1.552)/.008,0,1)*np.clip((1.579-z)/.013,0,1)
    moustache=np.clip((.032-np.abs(x))/.018,0,1)*np.exp(-((z-(1.570-.007*np.clip(np.abs(x)/.025,0,1)))/.004)**2)*np.clip((-.125-y)/.022,0,1)
    return np.maximum(np.maximum(jaw*(1-lip),sideburn),.58*moustache)
def texpaint():
    source=skin.node_tree.nodes.get('Image Texture').image;w,h=source.size
    out=np.empty(w*h*4,dtype=np.float32);source.pixels.foreach_get(out);out=out.reshape(h,w,4)
    out[:,:,:3]*=np.array((.83,.77,.71),np.float32)
    sourcepix=out.copy();rr=np.random.default_rng(42);n=rr.random((h,w),dtype=np.float32)

    roughness=np.full((h,w),.56,dtype=np.float32);relief=np.zeros((h,w),dtype=np.float32)
    # Large freckles aligned to the anatomical face are distinct from the very fine pores.

    haircol=np.array((.041,.036,.032))
    for tr in body.data.loop_triangles:
        ids=[int(i) for i in tr.vertices];P=np.array([body.data.vertices[i].co[:] for i in ids])
        if P[:,2].max()<1.508:continue
        uv=np.array([body.data.uv_layers.active.data[i].uv[:] for i in tr.loops])*[w,h]
        lo=np.maximum([0,0],np.floor(uv.min(axis=0)).astype(int));hi=np.minimum([w,h],np.ceil(uv.max(axis=0)).astype(int)+1)
        if np.any(hi<=lo):continue
        X,Y=np.meshgrid(np.arange(lo[0],hi[0])+.5,np.arange(lo[1],hi[1])+.5)
        u,vv,qq=uv
        det=(vv[1]-qq[1])*(u[0]-qq[0])+(qq[0]-vv[0])*(u[1]-qq[1])
        if abs(det)<.01:continue
        a=((vv[1]-qq[1])*(X-qq[0])+(qq[0]-vv[0])*(Y-qq[1]))/det
        b=((qq[1]-u[1])*(X-qq[0])+(u[0]-qq[0])*(Y-qq[1]))/det
        c=1-a-b;ok=(a>-.007)&(b>-.007)&(c>-.007)
        if not ok.any():continue
        ys,xs=np.where(ok);xs=xs+lo[0];ys=ys+lo[1];t=a[ok,None]*P[0]+b[ok,None]*P[1]+c[ok,None]*P[2];x,y,z=t.T
        noise=n[ys,xs];rgb=sourcepix[ys,xs,:3].copy()

        neutral_shift=np.array((.995,1.076,1.14),dtype=np.float32)
        rgb*=1+(neutral_shift-1)*np.clip((z-1.520)/.047,0,1)[:,None]
        # Capillary tint on cheekbone and nostril; gently cooler temple, lips less brown and painted.
        cheek=np.exp(-((np.abs(x)-.046)/.024)**2-((z-1.595)/.022)**2-((y+.125)/.045)**2)
        lip=np.exp(-((z-1.567)/.008)**2-((x/.028)**6)-((y+.157)/.023)**2)
        nose=np.exp(-((z-1.603)/.016)**2-((x/.018)**4)-((y+.161)/.027)**2)
        capillary=(.023*cheek+.019*nose+.013*lip)*(.68+.19*np.sin(402*x+260*z)+.27*noise)
        rgb+=capillary[:,None]*np.array((1.,-.24,-.26))
        mottled=(.0035*np.sin(832*z+271*x)*np.sin(x*918+y*406)+.0032*(noise-.50))*(.50+.32*cheek)
        rgb+=mottled[:,None]*np.array((.78,.65,.59))
        roughness[ys,xs]=np.clip(.576-.080*nose-.088*lip-.026*cheek+noise*.032,.41,.69)
        highlights=np.clip((.65-noise)/.65,0,1)
        relief[ys,xs]=.20*(noise-.5)+.19*highlights*np.sin(740*z+370*x)

        beard=beardfield(x,y,z)*(.16+.22*noise+.13*(noise>.86))
        rgb=rgb*(1-beard[:,None])+haircol*.83*beard[:,None]
        # Weathered lid/cheek: graduated cool occlusion within natural lower lid, under left/right cheekbone.
        eyeage=.080*np.exp(-((z-1.616)/.008)**2-((np.abs(x)-.036)/.024)**2-((y+.145)/.034)**2)
        # Three broken horizontal expression lines and subtle nasolabial and temple folds.
        facefront=np.clip((-.082-y)/.045,0,1)
        forehead=(np.exp(-((z-1.663-.0025*np.cos(x*83)-.0011*np.sin(x*130))/.0012)**2)+.68*np.exp(-((z-1.675-.0030*np.cos(x*62+.4))/.0014)**2))*.039*np.exp(-(x/.062)**6)
        fold=.063*np.exp(-((np.abs(x)-(.017+.53*(1.60-z)))/.0019)**2-((z-1.58)/.021)**2)
        crows=.052*np.exp(-((z-1.626+.17*(np.abs(x)-.051))/.0013)**2-((np.abs(x)-.054)/.009)**2)
        rgb*=1-(eyeage+(forehead+fold+crows)*facefront)[:,None]

        hm=hairline(x,y,z)
        bfade=np.clip((hm+.0065)/.013,0,1)*(.78+.18*noise)
        # Fine locks follow a swept flow across the scalp. Edges remain soft through dermal/follicle blend,
        # and a directionally patterned albedo is still visible if the individual ribbons are below a pixel.
        depth=np.clip((hm+.0022)/.010,0,1)
        flow=910*x-238*y+273*z+2.35*np.sin(29*y-21*z)+1.15*np.sin(17*x+37*z)
        fine=.49+.23*np.sin(flow)+.08*np.sin(flow*2.15+.63)+.13*np.sin(328*x-102*y+144*z)
        broken=.84+.16*np.sin(82*y+111*z+3.1*np.sin(30*x))
        fib=np.clip((.46+.76*fine*broken)+.22*noise,0,1.35)
        tonebase=haircol*(.54+.7*noise[:,None])
        tonefiber=haircol*(.41+1.23*fib[:,None])
        rgb=rgb*(1-bfade[:,None])+(tonebase*(1-depth[:,None])+tonefiber*depth[:,None])*bfade[:,None]
        out[ys,xs,:3]=rgb
        roughness[ys,xs]=roughness[ys,xs]*(1-depth)+depth*(.808+.105*fib)
        relief[ys,xs]=relief[ys,xs]*(1-depth)+depth*(.30*(fine-.5)+.060*(noise-.5))

    dest=T/'MOTH_street_skin.png';im=bpy.data.images.new(dest.stem,w,h,alpha=False);im.pixels.foreach_set(out.reshape(-1));im.filepath_raw=str(dest);im.file_format='PNG';im.save();skin.node_tree.nodes.get('Image Texture').image=im

    nt=skin.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Specular IOR Level'].default_value=.28
    def output(label,a):
        arr=np.ones((h,w,4),dtype=np.float32);arr[:,:,:3]=a
        ni=bpy.data.images.new(label,w,h,alpha=False);ni.colorspace_settings.name='Non-Color';ni.pixels.foreach_set(arr.reshape(-1));ni.filepath_raw=str(T/(label+'.png'));ni.file_format='PNG';ni.save();t=nt.nodes.new('ShaderNodeTexImage');t.image=ni;return t
    t=output('MOTH_skin_roughness',roughness[:,:,None]);nt.links.new(t.outputs['Color'],bs.inputs['Roughness'])
    # Skin normals encode only UV-scale pore/follicle detail; geometry shapes all larger forms.
    dx=(np.roll(relief,1,1)-np.roll(relief,-1,1))*.22
    dy=(np.roll(relief,1,0)-np.roll(relief,-1,0))*.22
    inv=1/np.sqrt(1+dx**2+dy**2)
    result=np.stack((.5+.5*dx*inv,.5+.5*dy*inv,.5+.5*inv),axis=-1)
    n=output('MOTH_skin_pore_normal',result);nm=nt.nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.62;nt.links.new(n.outputs['Color'],nm.inputs['Color']);nt.links.new(nm.outputs['Normal'],bs.inputs['Normal'])

texpaint()
gv=[];gf=[];gm=[]
groom_colors=[(.025,.022,.021),(.045,.037,.033),(.094,.082,.070),(.17,.154,.133),(.062,.056,.052)]
for tr in body.data.loop_triangles:
    pts=[body.data.vertices[i].co.copy() for i in tr.vertices];ns=[body.data.vertices[i].normal.copy() for i in tr.vertices];a,b,c=pts
    if max(hairline(*p) for p in pts)<-.007:continue
    area=.5*(b-a).cross(c-a).length;cnt=area*109000;cnt=int(cnt)+(rng.random()<cnt%1)
    for j in range(cnt):
        u,v=rng.random(),rng.random()
        if u+v>1:u,v=1-u,1-v
        w=1-u-v;p=a*u+b*v+c*w;x,y,z=p;hm=hairline(x,y,z)
        if hm<rng.uniform(-.003,.003):continue
        N=(ns[0]*u+ns[1]*v+ns[2]*w).normalized()
        if N.length_squared<.1:continue
        crown=min(1,max(0,(z-1.645)/.095));long=(.003+.010*crown)*rng.uniform(.72,1.4)
        flow=Vector((.29+.35*crown+rng.uniform(-.43,.43),.83+rng.uniform(-.29,.28),-.31-.6*(1-crown)));flow-=N*N.dot(flow)
        if flow.length<.05:flow=N.cross(Vector((.51,.49,.19)))
        flow.normalize();side=N.cross(flow).normalized();thick=rng.uniform(.00028,.00062);p=p+N*.00035
        q=p+flow*long*.52+N*long*.12;tip=p+flow*long+N*long*.065
        i=len(gv);gv.extend((p-side*thick,p+side*thick,q-side*thick*.60,q+side*thick*.60,tip));gf.extend(((i+2,i+3,i+1,i),(i+4,i+3,i+2)));color=rng.choices(range(5),weights=[.23,.37,.09,.08+(.17 if z<1.676 else 0),.22])[0];gm.extend((color,color))
gmat=mat('MOTH | matte graphite-to-pewter fibre palette',r=.865);gmat['human_twosided']=True
pal=bpy.data.images.new('MOTH | hair fibre swatch',width=100,height=4,alpha=False);pixels=[]
for j in range(4):
    for i in range(100):pixels.extend((*groom_colors[i//20],1))
pal.pixels.foreach_set(pixels)
pal.filepath_raw=str(T/'MOTH_hair_fibre_palette.png');pal.file_format='PNG';pal.save()
t=gmat.node_tree.nodes.new('ShaderNodeTexImage');t.image=pal;t.interpolation='Closest';gmat.node_tree.links.new(t.outputs['Color'],gmat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
groom=fixed(obj('22 | actual scalp groom / receding charcoal and pewter hair',gv,gf,gmat,[(.1+.2*i,.5) for i in range(5)],[(k,)*len(face) for k,face in zip(gm,gf)]),'Head')
# Geometric pockets are retained; field grime and wear are attached to the UV chart at actual cuffs, hem and knees.
jacket.data.calc_loop_triangles()
def worncloth():
    node=coatM.node_tree.nodes.get('Image Texture');source=node.image;w,h=source.size
    out=np.empty(w*h*4,dtype=np.float32);source.pixels.foreach_get(out);out=out.reshape(h,w,4);srcpix=out.copy()
    rr=np.random.default_rng(189);micro=rr.random((h,w),dtype=np.float32)
    for tr in jacket.data.loop_triangles:
        ids=[int(i) for i in tr.vertices];P=np.array([jacket.data.vertices[i].co[:] for i in ids]);uv=np.array([jacket.data.uv_layers.active.data[i].uv[:] for i in tr.loops])*[w,h]
        lo=np.maximum([0,0],np.floor(uv.min(axis=0)).astype(int));hi=np.minimum([w,h],np.ceil(uv.max(axis=0)).astype(int)+1)
        if np.any(hi<=lo):continue
        X,Y=np.meshgrid(np.arange(lo[0],hi[0])+.5,np.arange(lo[1],hi[1])+.5);u,vv,q=uv
        det=(vv[1]-q[1])*(u[0]-q[0])+(q[0]-vv[0])*(u[1]-q[1])
        if abs(det)<.01:continue
        a=((vv[1]-q[1])*(X-q[0])+(q[0]-vv[0])*(Y-q[1]))/det;b=((q[1]-u[1])*(X-q[0])+(u[0]-q[0])*(Y-q[1]))/det;c=1-a-b;ok=(a>-.006)&(b>-.006)&(c>-.006)
        if not ok.any():continue
        ys,xs=np.where(ok);xs=xs+lo[0];ys=ys+lo[1];t=a[ok,None]*P[0]+b[ok,None]*P[1]+c[ok,None]*P[2];x,y,z=t.T
        n=micro[ys,xs]; sw=.47+.21*np.sin(102*x+53*y+65*z)+.15*np.sin(152*z-88*y+np.cos(50*x))+.115*np.cos(87*x-113*z)
        cuff=.52*np.clip((np.abs(x)-.345)/.086,0,1)*np.exp(-((z-1.066)/.069)**2)
        # Highest deposition on low coat edge or trouser ankles; in contact/rub spots, the weave wears brighter.
        hem=(.44*np.clip((.78-z)/.23,0,1)+.07)*float(rootv(ids[0])==coatset)
        knees=.35*np.exp(-((z-.53)/.071)**2)*np.clip((-.006-y)/.047,0,1)
        ankles=.50*np.clip((.18-z)/.091,0,1)
        wear=np.clip((hem+cuff+knees+ankles)*np.clip(sw,0,1)*(.68+.57*n)+.034*n,0,.49)
        rgb=srcpix[ys,xs,:3].copy();rgb*=np.array((.77,.82,.69))*1.0 if rootv(ids[0])==pantsset else 1.0;dust=np.array((.195,.132,.076));edgewear=(n>.946)*np.clip((hem+cuff+knees)*sw,0,1);out[ys,xs,:3]=np.clip(rgb*(1-wear[:,None])+dust*wear[:,None]+.035*edgewear[:,None],0,1)
    dest=T/'MOTH_street_coat.png';im=bpy.data.images.new(dest.stem,w,h,alpha=False);im.pixels.foreach_set(out.reshape(-1));im.filepath_raw=str(dest);im.file_format='PNG';im.save();node.image=im
worncloth()
# Shoulder-to-receiver braided signal lead, 3D throat hardware, ID and small ripstop tabs.
ribbon('23 | cuffed terminal / copper weave',[(.102,1.451),(.116,1.412),(.112,1.377)],.012,leather,.002)
pp=[(.112,1.378),(.122,1.346),(.133,1.317),(.141,1.280),(.138,1.255),(.116,1.216),(.110,1.183),(.108,1.162)]
pts=[hit(x,z,jtree,.006) for x,z in pp];tube('24 | cloth-wrapped receiver cable',[(pts,.0021)],dark)
# Trapezoidal labelling patch warps over the chest rather than floating off the coat.
patchmat=mat('MOTH | frayed field station patch',(.095,.095,.075),.82);bs=patchmat.node_tree.nodes.get('Principled BSDF');tn=patchmat.node_tree.nodes.new('ShaderNodeTexImage');tn.image=bpy.data.images.load(str(D/'FieldPatch.png'),check_existing=True);patchmat.node_tree.links.new(tn.outputs['Color'],bs.inputs['Base Color'])
vv=[];ff=[];uu=[];ui=[]
for j in range(5):
    for i in range(13):
        u=i/12;v=j/4;x=.060+.087*u;z=1.298+.024*v+.002*u;vv.append(hit(x,z,jtree,.0022));uu.append((u,v))
for j in range(4):
    for i in range(12):
        a=j*13+i;f=(a,a+1,a+14,a+13);ff.append(f);ui.append(f)
obj('25 | shoulder call-sign woven patch',vv,ff,patchmat,uu,ui)
# Remove every under-garment torso face, keeping only the actual neck triangle and the hands.
# The surviving neckline is driven by Chest/Neck, never by the two shoulder bones.
import bmesh
def hide_under_garment_skin(body):
    def is_head_or_hand(p):
        x,y,z=p; x=abs(x)
        if x>.33 and z<1.18:return True
        front=max(0.,min(1.,(-y-.015)/.076))
        throat=min(1.,x/.058)
        edge=1.478-.070*front*(1-throat**1.65)
        return z>=1.493 or (x<=.067 and z>=edge)
    me=body.data;b=bmesh.new();b.from_mesh(me);before=len(b.faces)
    remove=[f for f in b.faces if not all(is_head_or_hand(v.co) for v in f.verts)]
    bmesh.ops.delete(b,geom=remove,context='FACES')
    loose=[v for v in b.verts if not v.link_faces]
    if loose:bmesh.ops.delete(b,geom=loose,context='VERTS')
    remain=len(b.faces);b.to_mesh(me);b.free();me.update()
    chest=body.vertex_groups.get('Chest') or body.vertex_groups.new(name='Chest')
    neck=body.vertex_groups.get('Neck') or body.vertex_groups.new(name='Neck')
    head=body.vertex_groups.get('Head') or body.vertex_groups.new(name='Head')
    for v in me.vertices:
        x,y,z=v.co
        if not (1.38<z<1.518):continue
        i=v.index
        for g in list(v.groups):body.vertex_groups[g.group].remove([i])
        w=max(0,min(1,(z-1.465)/.036));w=w*w*(3-2*w)
        h=max(0,min(1,(z-1.499)/.025));h=h*h*(3-2*h)
        for group,value in ((chest,1-w),(neck,w*(1-h)),(head,w*h)):
            if value>.0001:group.add([i],value,'REPLACE')
    print('MOTH UNDER-COAT SKIN CULL',before,remain)
hide_under_garment_skin(body)


# MOTH's improvised street-fighter field kit. Mesh armor wraps the actual fitted sleeves; human joints and face stay visible.
# One worn service orange bar and two white slashes identify this gang without franchise marks.
def uv_mat_image(name,path,col,r,metal=0):
    m=mat(name,col,r,metal);bs=m.node_tree.nodes.get('Principled BSDF');t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(path),check_existing=True);m.node_tree.links.new(t.outputs['Color'],bs.inputs['Base Color']);return m
def scratch_plate_tex():
    global platepath
    w=768;h=512
    rand=np.random.default_rng(1326); yy,xx=np.mgrid[0:h,0:w];u=xx/w;v=yy/h
    rn=rand.random((h,w));sw=.5+.24*np.sin(35*u+42*v)+.19*np.sin(23*u-1+61*v)*np.sin(89*u+25*v)+.07*np.cos(123*u-33*v)
    edge=np.clip(1.-np.minimum(np.minimum(u,1-u),np.minimum(v,1-v))/.048,0,1)
    weave=(np.cos(1060*u)*np.cos(910*v)+np.cos(1910*u+2230*v))*.006
    # Copper undercoat shows through near sling impact marks; graphite fabric still dominates.
    base=np.array((.090,.112,.117));imb=np.clip(.022*sw+.043*edge*(rn>.81)+weave+.013*(rn-.5),-.014,.078)
    pix=base+imb[:,:,None]
    stripe=(v>.60+.11*u)&(v<.78+.11*u)
    rust=np.array((.36,.135,.040)); chipped=(.84-.35*(rn>.93)-.36*(sw<.13))*stripe
    pix=pix*(1-chipped[:,:,None])+rust*chipped[:,:,None]
    for xc in (.34,.58):
        mask=(np.abs(u-xc-(v-.69)*.57)<.024)&(v>.61+.11*u)&(v<.76+.11*u)&(rn>.08)
        pix[mask]=np.array((.63,.65,.56))*(.66+.23*sw[mask,None])
    # Thin scuffs, none of them perfectly straight through a material boundary.
    for j in range(32):
        ox,oy=rand.uniform(0,1,2);length=rand.uniform(.012,.14); slope=rand.uniform(-4,3); age=rand.uniform(.08,.27)
        mask=(u>ox)&(u<ox+length)&(np.abs(v-oy-slope*(u-ox))<.0017)&(rn>.33)
        pix[mask]=pix[mask]*(1-age)+np.array((.32,.30,.23))*age
    rgba=np.ones((h,w,4),dtype=np.float32);rgba[:,:,:3]=pix; im=bpy.data.images.new('MOTH impact web decal',w,h,alpha=False);im.pixels.foreach_set(rgba.reshape(-1));platepath=T/'MOTH_scratched_field_shell.png';im.filepath_raw=str(platepath);im.file_format='PNG';im.save()
scratch_plate_tex()
patcharmor=uv_mat_image('MOTH | scratched laminated combat shell, stripe and crew marks',platepath,(.11,.12,.12),.55,.22)
reinforce=mat('MOTH | treated charcoal ballistic nylon',(.043,.061,.064),.79)
riv=mat('MOTH | oxidised gunmetal buckle and strap anchors',(.067,.080,.086),.38,.68)
bronze=mat('MOTH | rubbed copper oxide edges',(.285,.145,.064),.42,.51)
maskside=mat('MOTH | dark copper facial stabilizer',(.106,.049,.026),.37,.64)
liner=mat('MOTH | matte low-reflectance carbon lining',(.034,.042,.047),.76,.08)
def arm_endpoint(j):
    x,y,z=LM['joint_centers'][j];d=.105*gauss(z,1.35,.19)-.035*gauss(z,1.0,.13);return Vector((x*(1+d),y+.010*gauss(z,1.49,.18),z))
def armpos(A,B,t,p,depth):
    dr=(B-A).normalized();front=Vector((0,-1,0));front=(front-dr*front.dot(dr)).normalized();side=dr.cross(front).normalized();rad=front*cos(p)+side*sin(p)
    o=A.lerp(B,t);h,n,i,d=jtree.ray_cast(o,rad,.17)
    if h is None:h=o+rad*.037
    return h+rad*depth
def armpanel(name,A,B,ax,ang,depth,main,bone):
    # Curved sandwich: laminated load-spreading shoulder/forearm, tapered ends and bevel.
    n=14;m=9;vs=[];faces=[];uv=[];ui=[];a,b=ax;l,r=ang
    for layer in (0,1):
        for j in range(n+1):
            t=j/n;mid=(l+r)/2;knock=max(0,(.165-min(t,1-t))/.165)*.22
            for i in range(m+1):
                u=i/m;theta=mid+(l+(r-l)*u-mid)*(1-knock-.045*layer)
                zoff=.002+layer*(depth+.0024*sin(pi*t)*sin(pi*u))
                vs.append(armpos(A,B,a+(b-a)*t,theta,zoff));uv.append((u,t))
    def face(f):
        faces.append(f);ui.append(f)
    N=(n+1)*(m+1)
    for j in range(n):
        for i in range(m):
            k=j*(m+1)+i
            face((N+k,N+k+1,N+k+m+2,N+k+m+1))
    border=list(range(m+1))+[j*(m+1)+m for j in range(1,n+1)]+[n*(m+1)+i for i in range(m-1,-1,-1)]+[j*(m+1) for j in range(n-1,0,-1)]
    for i,k in enumerate(border):
        p=border[(i+1)%len(border)];face((k,p,p+N,k+N))
    o=fixed(obj(name,vs,faces,main,uv,ui),bone);o.data.materials.append(liner)
    for p in list(o.data.polygons)[n*m:]:p.material_index=1
    # A thin twin rolled seam sits along both long edges, with an exposed webbing mount.
    paths=[]
    for sg in (-1,1):
        phi=(l+r)/2+sg*(r-l)*.51
        path=[armpos(A,B,a+(b-a)*j/14,phi,.0029) for j in range(15)];paths.append((path,.0021))
    tube(name+' / captured piping',paths,reinforce,6,bone)
    return o
def armband(name,A,B,t,width,bone):
    # Full sleeve retained; narrow strap only follows exterior and underlies panel where it overlaps.
    return armpanel(name,A,B,(t-width/2,t+width/2),(-2.2,2.2),.0025,reinforce,bone)
a,b,c=[arm_endpoint(i) for i in ('l-shoulder','l-elbow','l-hand')]
armband('26 | harness seat under shoulder pad',a,b,.49,.108,'LeftUpperArm')
armpanel('27 | asym shoulder laminate / double slash mark',a,b,(.19,.66),(-.95,1.21),.008,patcharmor,'LeftUpperArm')
armpanel('28 | elbow wrap under forearm guard',b,c,(.21,.69),(-1.05,1.18),.006,reinforce,'LeftLowerArm')
armpanel('29 | narrow rubbed forward forearm splint',b,c,(.31,.69),(-.60,.79),.014,patcharmor,'LeftLowerArm')
armband('30 | leather cinch for forearm guard',b,c,.75,.115,'LeftLowerArm')
a,b,c=[arm_endpoint(i) for i in ('r-shoulder','r-elbow','r-hand')]
armpanel('31 | dark opposite elbow flex protector',b,c,(.12,.47),(-1.03,1.04),.005,reinforce,'RightLowerArm')
armband('32 | replaceable fabric strap at wrist',b,c,.77,.097,'RightLowerArm')
# Throat softened by layered cloth; neckline remains open enough to see the living neck.
ref=mat('MOTH | old rust backstitch',(.33,.121,.043),.77)
ribbon('33 | waxed leather strip on leading coat hem',[(.054,1.360),(.066,1.324),(.054,1.276),(.051,1.223),(.047,1.173),(.039,1.124),(.035,1.071),(.035,1.016),(.049,.967),(.060,.935)],.010,reinforce,.0005)
ribbon('34 | red-brown repair piping',[(.064,1.324),(.054,1.276),(.051,1.224),(.047,1.174)],.0024,ref,.0024)
# Angled hip belt at the coat exterior, and a second run over actual back, not a texture drawn on a torso.
wp=[(-.166,1.030),(-.113,1.022),(-.058,1.013),(.025,1.004),(.098,.995),(.152,.984)]
ribbon('35 | external belt · hip web with adjuster',wp,.035,reinforce,.004)
ribbon('36 | external belt · threaded lumbar web',wp,.033,reinforce,.003,side=1)
lx,lz=-.116,1.019
ob,yy=localpatch('37 | period cut-loop waist buckle',lx,lz,.057,.032,riv,.013,.004)
tube('38 | belt latch wire',[(circle(lx,yy-.001,lz,.020,.008,20),.0014)],bronze,8)
# Jaw hinge stabilizer goes from behind the temple down to the corner of the jaw. It stays localized off mouth and nose.
sideplate('39 | auricle-to-mandible carbon rail',[(-.082,1.623),(-.071,1.609),(-.075,1.594),(-.086,1.574),(-.100,1.566),(-.109,1.573),(-.100,1.590),(-.093,1.606),(-.092,1.621)],liner,.0064)
sideplate('40 | mandible coupler copper face',[(-.079,1.616),(-.075,1.606),(-.081,1.590),(-.091,1.575),(-.100,1.570),(-.103,1.574),(-.096,1.587),(-.089,1.604),(-.087,1.616)],maskside,.0074)
tube('41 | slow signal flex line behind mandibular stabilizer',[([sidehit(y,z,.0087) for y,z in [(-.082,1.615),(-.079,1.606),(-.087,1.588),(-.097,1.577)]],.00095)],bronze,7,'Head')
for y,z in [(-.084,1.611),(-.096,1.581)]:
    path=[sidehit(y+.0020*cos(2*pi*j/15),z+.0016*sin(2*pi*j/15),.0092) for j in range(16)]
    tube('42 | copper hinge stud',[(path,.00085)],riv,7,'Head')


# The cull leaves no skin outside the shirt. A real weighted compression collar closes the side cut.
ucloth=mat('MOTH | dark gray compression knit undercoat',(.047,.054,.054),.82)
ribs=[];rings=[]
for z,rx,ry,cy in [(1.397,.081,.099,-.005),(1.428,.075,.079,-.008),(1.455,.066,.059,-.014),(1.471,.059,.052,-.019),(1.479,.056,.048,-.020),(1.484,.053,.045,-.019)]:
    rr=[]
    for j in range(40):
        a=2*pi*j/40;v=Vector((rx*cos(a),cy+ry*sin(a),z+.003*sin(a)))
        rr.append(len(ribs));ribs.append(v)
    rings.append(rr)
fac=[]
for a,b in zip(rings,rings[1:]):
    fac.extend((a[j],a[(j+1)%40],b[(j+1)%40],b[j]) for j in range(40))
undershirt=obj('43 | weighted charcoal half collar',ribs,fac,ucloth)
gc=undershirt.vertex_groups.new(name='Chest');gn=undershirt.vertex_groups.new(name='Neck')
for v in undershirt.data.vertices:
    w=max(0,min(1,(v.co.z-1.465)/.036));w=w*w*(3-2*w)
    gc.add([v.index],1-w,'REPLACE')
    if w>.0001:gn.add([v.index],w,'REPLACE')


# Field boots get separate rubber toes and stitched lower wraps on both legs.
shoe_rubber=mat('MOTH | stippled impact rubber over work boots',(.036,.039,.037),.84)
sole_rubber=mat('MOTH | oiled black sole and toe rim',(.023,.026,.027),.72)
boots.data.materials.append(shoe_rubber);boots.data.materials.append(sole_rubber)
for p in boots.data.polygons:
    center=p.center
    if center.z<.031:p.material_index=2
    elif center.y<-.120 and center.z<.091:p.material_index=1
# One reinforced shin, opposite calf wrap: shorter hem can reveal the lower silhouette.
for pref,tag in [('l-','Left'),('r-','Right')]:
    knee,ank=[arm_endpoint(pref+i) for i in ('knee','ankle')]
    armband('44 | boot webbing and trouser blousing '+tag,knee,ank,.70,.113,tag+'LowerLeg')
    if pref=='l-':
        armpanel('45 | raised rubber impact patch on upper shin',knee,ank,(.12,.42),(-1.04,.89),.007,shoe_rubber,tag+'LowerLeg')
        armpanel('46 | scuffed forward knee welt inset',knee,ank,(.120,.28),(-.49,.47),.015,reinforce,tag+'LowerLeg')

# Studio authored to inspect skin, cloth and silhouette without flattering monochrome shadows.
W=bpy.data.worlds.new('MOTH neutral navy studio');W.use_nodes=True;W.node_tree.nodes.get('Background').inputs[0].default_value=(.12,.16,.22,1);W.node_tree.nodes.get('Background').inputs[1].default_value=.24;sc.world=W
def aim(o,pt):o.rotation_euler=(Vector(pt)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,pt,target,color,energy,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);Q.objects.link(o);o.location=pt;aim(o,target)
light('Key / soft window',(-2.2,-4.3,3.8),(0,0,1.3),(1,.933,.87),248,1.8)
light('Fill / sky',(2.4,-2.5,2.6),(0,0,1.3),(.69,.83,.98),117,2.0)
light('Warm rear edge',(1.5,1.0,2.7),(0,0,1.28),(1,.68,.44),145,1.4)
def camera(name,pos,target,lens):
    d=bpy.data.cameras.new(name);d.lens=lens;d.clip_start=.035;o=bpy.data.objects.new(name,d);Q.objects.link(o);o.location=pos;aim(o,target);return o
cam=camera('MOTH / three-quarter',(1.07,-3.65,1.58),(0,-.025,.91),66)
front=camera('MOTH / front',(0,-3.75,1.35),(0,-.025,.91),66)
port=camera('MOTH / likeness',(.285,-1.02,1.66),(0,-.062,1.585),80)
sc.camera=cam;sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=True
sc.render.resolution_x=720;sc.render.resolution_y=920;sc.render.resolution_percentage=100;sc.render.image_settings.file_format='PNG';sc.render.filepath=str(D/'MOTH_3Q.png')
sc.render.film_transparent=False;sc['human_export_collection']=C.name;sc['actor']='MOTH';sc['human_scale_xyz']=(1.,1.,1.)
sc.view_settings.view_transform='AgX'
sc['license']='MakeHuman HM08 and system assets CC0. Original MOTH face sculpt, field recorder with lettered dial, webbing, implant, clothing grade and stubble.'
for ma in C.all_objects:
    if ma.type=='MESH':
        for mm in ma.data.materials:
            if mm and mm.use_nodes:
                for t in mm.node_tree.nodes:
                    if t.type=='TEX_IMAGE' and t.image:t.image.pack()
# Write only the MOTH scene and its actual dependencies, not unrelated open work.
bpy.data.libraries.write(str(D/'MOTH_Human.blend'),{sc},path_remap='RELATIVE_ALL',fake_user=True,compress=True)
print('MOTH_HUMAN',C.name,len(C.all_objects),sum(len(o.data.polygons) for o in C.all_objects),sc.name,str(D/'MOTH_Human.blend'))
