"""Tabletop cookware and prepared food for Atrium 06. Geometry/UV/color are authored in metres."""
import sys, re, math, os, json
from pathlib import Path
import numpy as np
from mathutils import Vector
import bpy
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import build as kit
P=kit.ROOT
T='CK_Stainless'; I='CK_CastIron'; K='Q7_Rubber'; C='CK_Celadon'; V='CK_Porcelain'
D='CK_CharredSatay'; W='CK_Bamboo'; N='CK_Noodles'; B='CK_Broth'; J='CK_Greens'; E='CK_Yolk'
CH='CK_DarkSauce'; CL='CK_ChiliBottle'; L='CK_Print'; A='AT_Amber'
rr=np.random.default_rng(349)
spec={
 T:(.86,.89,.87,.76,.62,'Q7_AlloyPhotoCrop.png','AtriumBrushedNormal.png',.34),
 I:(.184,.199,.204,.33,.31,None,'Q7_MicroporeNormal.png',.34),
 C:(.285,.49,.445,.0,.68,None,'Q7_MicroporeNormal.png',.13),
 V:(.846,.789,.633,.0,.62,None,'Q7_MicroporeNormal.png',.10),
 D:(1,1,1,0,.29,'CookwareCharColor.png','CookwareCharNormal.png',.68),
 W:(.599,.419,.257,0,.25,None,'AtriumBrushedNormal.png',.20),
 N:(.808,.664,.414,0,.34,None,None,1),
 B:(.237,.122,.056,0,.59,None,None,1),
 J:(.337,.532,.175,0,.32,None,None,1),
 E:(.900,.637,.202,0,.36,None,None,1),
 CH:(.162,.088,.035,0,.80,None,None,1),
 CL:(.491,.221,.112,0,.52,None,'Q7_MicroporeNormal.png',.12),
 L:(1,1,1,0,.21,'CookwareLabels.png',None,1),
}
def guid(path):
    txt=path.with_name(path.name+'.meta').read_text(encoding='utf-8-sig')
    return re.search(r'(?m)^guid: (\w{32})$',txt)[1]
def textures():
    n=512;y,x=np.mgrid[0:n,0:n]/n
    rg=np.random.default_rng(976)
    def wave(freq):
        return sum(a*np.sin(2*np.pi*(i*x+j*y)+rg.uniform(0,2*np.pi)) for i,j,a in freq)
    a=wave([(2,1,.65),(5,-1,.4),(4,7,.40),(9,2,.34),(1,11,.20)])
    b=wave([(17,6,.47),(29,17,.29),(41,19,.25),(67,-39,.18),(123,81,.11)])
    fleck=rg.random((n,n))
    char=np.clip((.65*a+.65*b-.22)*1.08,0,.89)
    bark=np.clip(.55+.16*a+.115*b+.055*(fleck-.5),.20,.77)
    highlights=np.clip((b+.14)*.26,0,.19)
    color=np.stack([bark+.11+highlights,bark*.59+.07+highlights*.65,bark*.36+.052+highlights*.40],axis=-1)
    color=color*(1-char[...,None])+char[...,None]*np.array([.123,.087,.069])
    grains=np.clip((fleck-.971)*13,0,.38)
    color=color*(1-grains[...,None])
    kit.PNG(P/'CookwareCharColor.png',np.asarray(np.clip(color*255,0,255),dtype='uint8'))
    h=.20*b+.095*(fleck-.5)-.10*char
    norm=np.stack([.75*(np.roll(h,1,1)-np.roll(h,-1,1)),.75*(np.roll(h,-1,0)-np.roll(h,1,0)),np.ones_like(h)],axis=-1)
    norm/=np.linalg.norm(norm,axis=-1)[...,None]
    kit.PNG(P/'CookwareCharNormal.png',np.asarray(np.clip((norm*.5+.5)*255,0,255),dtype='uint8'))
    kit.texmeta('CookwareCharColor.png');kit.texmeta('CookwareCharNormal.png','normal')
    kit.texmeta('CookwareLabels.png','atlas')
def mats():
    template=(P/'UC_PaintedGraphite.mat').read_text(encoding='utf-8-sig')
    for key in [*spec,K,A]:
        gui=bpy.data.materials.new(key)
        kit.MAT[key]=gui
        if key not in spec:continue
        r,g,b,metal,smooth,base,normal,bump=spec[key]
        gui.diffuse_color=(r,g,b,1)
        s=template.replace('m_Name: UC_PaintedGraphite','m_Name: '+key)
        paths={'_BaseMap':base,'_MainTex':base,'_BumpMap':normal,'_MetallicGlossMap':None,'_OcclusionMap':None,'_EmissionMap':None}
        for field,n in paths.items():
            tex='{fileID: 0}' if not n else f'{{fileID: 2800000, guid: {guid(P/n)}, type: 3}}'
            s,kc=re.subn(r'^    - '+field+r':\n        m_Texture: [^\n]+',r'    - '+field+':\n        m_Texture: '+tex,s,flags=re.M)
            assert kc==1,(key,field)
        s=re.sub(r'^  m_ValidKeywords:[^\n]*(?:\n  - _[^\n]+)*','  m_ValidKeywords:'+('\n  - _NORMALMAP' if normal else ' []'),s,flags=re.M)
        s=re.sub(r'(?m)^(        m_Scale: )\{[^\n]+\}$',r'\g<1>{x: 1, y: 1}',s)
        s=re.sub(r'(?m)^(        m_Offset: )\{[^\n]+\}$',r'\g<1>{x: 0, y: 0}',s)
        for k,val in (('_Metallic',metal),('_Smoothness',smooth),('_BumpScale',bump)):
            s,kc=re.subn(r'^(    - '+k+r': )[^\r\n]+$',r'\g<1>'+str(val),s,flags=re.M)
            assert kc==1,(key,k)
        rgba='{r: %.4f, g: %.4f, b: %.4f, a: 1}' % (r,g,b)
        for k in ('_BaseColor','_Color'):
            s,kc=re.subn(r'^(    - '+k+r': )\{.+\}$',r'\g<1>'+rgba,s,flags=re.M)
            assert kc==1,(key,k)
        out=P/(key+'.mat')
        out.write_text('\n'.join(l.rstrip() for l in s.splitlines())+'\n',encoding='utf-8')
        kit.meta(out,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')
def box(name,p,d,m,a=.008,rx=0,ry=0,rz=0):
    ob=kit.box(name,p,d,m,0,rx,ry,rz)
    if a>0 and min(d)>.009:
        kit.bevel(ob,min(a,min(d)*.31),2 if min(d)>.04 else 1)
    return ob
quad,tube=kit.quad,kit.tube
def revol(name,at,profile,ma,n=64,shape=1):
    v=[(at[0]+shape*r*math.cos(th*2*math.pi/n),at[1]+r*math.sin(th*2*math.pi/n),at[2]+z) for z,r in profile for th in range(n)]
    f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(profile)-1) for i in range(n)]
    f.extend([tuple(reversed(range(n))),tuple(range((len(profile)-1)*n,len(profile)*n))])
    o=kit.mesh(name,v,f,ma)
    uv=o.data.uv_layers[0]
    for poly in o.data.polygons[:-2]:
        poly.use_smooth=True;j,i=divmod(poly.index,n)
        for k,idx in enumerate(poly.loop_indices):
            # Aim UV seam away from the patron; rolled radial profile shares its tangent flow.
            local=j+int(k>=2)
            uv.data[idx].uv=((i+int(k in (1,2)))/n,profile[local][0]*2.8+profile[local][1]*1.2)
    return o
def rod(name,p,q,r,mat,n=14):
    a,b=Vector(p),Vector(q);d=b-a
    if d.length<.0005:return
    ob=kit.cylinder(name,(a+b)*.5,r,d.length,mat,n,0)
    ob.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    for poly in ob.data.polygons:poly.use_smooth=len(poly.vertices)==4
    return ob
def button(name,p,q,r,ma):
    o=rod(name,p,q,r,ma,24 if r>.014 else 14)
    if o and r>.008:kit.bevel(o,min(.0022,r*.20),1)
    return o
def grain(name,p,scale,mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=p)
    o=bpy.context.object;o.scale=scale;o.rotation_euler=(rr.random()*.25,rr.random()*.31,rr.random()*6.28)
    kit.assign(o,mat,name)
    for face in o.data.polygons:face.use_smooth=True
    return o


def cooker():
    x,y=-.548,-.045
    for px in (-.811,-.285):
        for py in (-.211,.121):button('Rubber isolation foot',(px,py,.001),(px,py,.026),.025,K)
    box('Cooktop / brushed-steel main casing',(x,y,.064),(.677,.453,.087),T,.013)
    box('Removable drip tray, collected black patina',(x,y,.113),(.643,.417,.023),I,.007)
    for sx in (-1,1):
        box('Tray rim long',(x+sx*.301,y,.130),(.027,.414,.022),T,.007)
        box('Tray rim short',(x,y+sx*.189,.130),(.580,.024,.021),T,.007)
    for i in range(10):
        xx=x-.270+i*.059
        rod('Seasoned cast iron grate',(xx,y-.155,.145),(xx,y+.155,.145),.0072,I,13)
    for yy in (y-.141,y+.141):rod('Welded grate support',(x-.286,yy,.128),(x+.286,yy,.128),.009,I,14)
    # Two opposed burners under the actual cast grate, only small orange igniter indicator above.
    for xx in (x-.156,x+.159):
        rev=kit.radial('Integrated iron burner',[(.110,.079),(.113,.084),(.123,.078),(.126,.066)],I,32)
        rev.location=(xx,y,0)
        for i in range(7):
            a=i*math.tau/7;rad=.042
            rod('Burner jet head',(xx+rad*math.cos(a),y+rad*math.sin(a),.120),(xx+rad*math.cos(a),y+rad*math.sin(a),.128),.0042,T)
    for xx in (x-.235,x-.154):
        button('Dial collar',(xx,y-.224,.068),(xx,y-.234,.068),.025,T)
        button('Heat control dial',(xx,y-.231,.068),(xx,y-.259,.068),.020,I)
        for i in range(7):
            a=i*math.tau/7
            rod('Stipple control rim',(xx+.018*math.cos(a),y-.236,.068+.018*math.sin(a)),(xx+.018*math.cos(a),y-.254,.068+.018*math.sin(a)),.0016,I,8)
        box('Machined index notch',(xx,y-.260,.080),(.004,.003,.009),V,.001)
    button('On indicator',(x-.087,y-.225,.073),(x-.087,y-.233,.073),.005,A)
    quad('Night Kitchen control badge',.179,.027,(x+.134,y-.228,.062),L,(13,447,494,505))
    for j in range(8):
        box('Pressed exhaust intake',(x+.334,y-.121+j*.030,.069),(.011,.013,.025),I,.003)
    for xx in (x-.291,x+.291):
        button('Threaded front screw',(xx,y-.218,.080),(xx,y-.231,.080),.006,T)
    for i in range(4):
        xx=-.779+i*.146
        yy=-.264+rr.uniform(-.011,.010);ss=(-1 if i%2 else 1)*.056
        a=(xx,yy,.159);b=(xx+ss,.120,.159)
        rod('Split bamboo skewer',a,b,.0027,W,12)
        for j in range(5):
            cy=-.202+j*.055+rr.uniform(-.007,.007);cx=xx+ss*(cy-yy)/(.120-yy)+rr.uniform(-.004,.004)
            if j in (1,4) and i in (0,2):
                pepper(cx,cy,.164)
            else:
                satay(cx,cy,.164)

def satay(x,y,z):
    # Irregular fibrous char, not sphere. Cross-section squarish with naturally chamfered edges and torn corners.
    rings=5;segs=10; vs=[]
    lengths=[-.024,-.017,-.001,.015,.025]
    shift=rr.uniform(-.0038,.0038,(rings,2))
    grip=rr.uniform(.90,1.08);grainrot=rr.uniform(0,math.tau);cs,ss=math.cos(grainrot),math.sin(grainrot)
    for i,r in enumerate((.52,.88,1,.91,.50)):
        for j in range(segs):
            t=j*math.tau/segs
            vx=math.copysign(abs(math.cos(t))**.61,math.cos(t));vz=math.copysign(abs(math.sin(t))**.61,math.sin(t))
            dx=.024*vx*r*grip+shift[i][0]+rr.uniform(-.0018,.0018);dz=.017*vz*r+shift[i][1]
            vs.append((x+dx*cs*.42+dx*.74+dz*ss*.24,y+lengths[i]+rr.uniform(-.0021,.0021),z+dz))
    fs=[(i*segs+j,(i+1)*segs+j,(i+1)*segs+(j+1)%segs,i*segs+(j+1)%segs) for i in range(rings-1) for j in range(segs)]
    fs.extend([tuple(range(segs)),tuple(reversed(range((rings-1)*segs,rings*segs)))])
    o=kit.mesh('Carved grilled cut with seared corners',vs,fs,D)
    # Loop UVs leave each chunk on a different part of the char tile; no repeated streak on all faces.
    q=o.data.uv_layers[0]
    du,dv=rr.uniform(0,1,2)
    for poly in o.data.polygons[:-2]:
        poly.use_smooth=True
        row,col=divmod(poly.index,segs)
        for k,li in enumerate(poly.loop_indices):q.data[li].uv=(du+(col+int(k>=2))*.084,dv+(row+int(k in (1,2)))*.21)
def pepper(x,y,z):
    # Thin fold of grilled scallion/leek. Warm neighboring meat keeps this green legible.
    o=box('Grilled scallion fold',(x,y,z),(.040,.024,.022),J,.006,rx=10,rz=float(rr.uniform(-23,23)))
    rod('Darkened grill stripe',(x-.017,y+.003,z+.010),(x+.017,y+.003,z+.010),.0014,D,8)

def stockpot():
    x,y=.114,.150
    revol('Stainless stockpot / base, wall, rolled rim and interior',(x,y,0),
         [(0,.010),(0,.111),(.002,.124),(.009,.132),(.019,.140),(.039,.147),(.201,.147),(.219,.148),(.231,.151),
          (.237,.154),(.241,.151),(.241,.147),(.236,.143),(.220,.142),(.033,.141),(.020,.110),(.020,.012)],T,68)
    revol('Separate domed stainless lid and crimped lip',(x,y,0),
         [(.239,.020),(.239,.146),(.240,.153),(.245,.154),(.251,.148),(.260,.132),(.270,.109),(.278,.075),(.284,.042),(.286,.007)],T,68)
    revol('Black insulated lid knob / has steel threaded washer',(x,y,0),
         [(.285,.010),(.288,.020),(.292,.020),(.296,.014),(.302,.014),(.308,.024),(.315,.025),(.319,.021),(.321,.009)],K,42)
    revol('Stockpot lower brushed wear ring',(x,y,0),
         [(.012,.137),(.016,.140),(.021,.141),(.024,.140)],I,60)
    for sign in (-1,1):
        xx=x+sign*.144
        for dy in (-.049,.049):
            box('Welded handle ear',(xx,y+dy,.183),(.031,.035,.038),T,.004,rz=sign*5)
            button('Stockpot ear rivet',(xx-sign*.003,y+dy,.194),(xx+sign*.020,y+dy,.194),.008,T)
        nodes=[(xx+sign*dx,y+dy,.190+z) for dx,dy,z in [(0,-.055,0),(.025,-.067,.006),(.057,-.061,.014),(.070,-.039,.021),(.074,0,.023),(.070,.039,.021),(.057,.061,.014),(.025,.067,.006),(0,.055,0)]]
        tube('Smooth rolled loop handle',nodes,.008,T,14)
        tube('Removable insulated grip',nodes[2:7],.011,K,12)

RICE='CK_SteamedRice'
spec[RICE]=(.843,.794,.677,0,.37,None,None,1)
def bowl_shell(x,y,mat,scale=1):
    profile=[(0,.020),(0,.047),(.003,.060),(.007,.062),(.010,.060),(.015,.064),(.021,.075),
         (.032,.090),(.052,.105),(.075,.114),(.083,.116),(.088,.115),(.090,.113),(.090,.109),
         (.086,.108),(.076,.108),(.053,.098),(.031,.080),(.018,.056),(.017,.018)]
    revol('Thrown ceramic bowl, glazed lip, hollow inner wall',(x,y,0),[(a*scale,b*scale) for a,b in profile],mat,64)
def leaf(at,ang,siz):
    p=Vector(at);a=Vector((math.cos(ang),math.sin(ang),0));b=a.cross(Vector((0,0,1)))
    vs=[p-a*siz*.72,p+b*siz*.255+Vector((0,0,.0055)),p+a*siz*.74,p-b*siz*.18+Vector((0,0,.0027)),p+Vector((0,0,.006))]
    o=kit.mesh('Fresh herbs, curled leaf',vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(4,1,0),(4,2,1),(4,3,2),(4,0,3)],J)
    return o
def chopsticks(x,y,top,rot):
    v=Vector((math.cos(rot),math.sin(rot),0));cross=v.cross(Vector((0,0,1)))
    for i in (-1,1):
        p=Vector((x,y,top))+cross*i*.007
        q=p+v*.237;q.z+=.011
        rod('Chopstick hardwood shaft',p,q,.0034,W,12)
        rod('Chopstick blackened grip',q-v*.068,q,.0036,I,12)
def noodle_bowl(x,y):
    bowl_shell(x,y,C)
    revol('Broth, dark just below glaze line',(x,y,0),[(.060,.095),(.064,.102),(.067,.104),(.068,.095),(.068,.005)],B,54)
    for i in range(17):
        helix=float(rr.random()*math.tau);r0=float(rr.uniform(.022,.082));aspect=float(rr.uniform(.62,.95))
        da=float(rr.uniform(1.7,3.8));ofs=float(rr.uniform(.003,.006))
        nodes=[]
        for j in range(15):
            t=j/14;ang=helix+t*da
            r=r0*(.79+.145*math.sin(ang*3+float(i)))+.012*t
            nodes.append((x+r*math.cos(ang),y+aspect*r*math.sin(ang),.070+ofs+.007*math.sin(math.pi*t)+.0023*math.sin(6*t+float(i))))
        tube('Hand-pulled noodle strand',nodes,float(rr.uniform(.00165,.00255)),N,6,.83)
    for i in range(10):
        angle=i*2.399963; rad=float(rr.uniform(.016,.076))
        cx,cy=x+rad*math.cos(angle),y+rad*math.sin(angle)
        leaf((cx,cy,.083+rr.uniform(0,.004)),angle,float(rr.uniform(.012,.025)))
    for i in range(3):
        qx=x-.053+i*.018
        box('Roast garnish strips',(qx,y+.014+i*.014,.084),(.024,.013,.007),D,.003,rz=i*22-20)
    chopsticks(x-.13,y+.038,.093,.24)
def rice_bowl(x,y):
    bowl_shell(x,y,V,.93)
    revol('Low mound of steamed rice',(x,y,.060),[(0,.084),(.009,.089),(.022,.077),(.032,.050),(.037,.013)],RICE,48)
    for i in range(54):
        rad=float(rr.uniform(.008,.079));a=i*2.39997
        cx,cy=x+rad*math.cos(a),y+rad*math.sin(a)
        z=.096-.019*(rad/.079)**1.5+float(rr.uniform(-.002,.003))
        grain('Visible individual rice grain',(cx,cy,z),(float(rr.uniform(.003,.006)),.0025,.0019),RICE)
    # Cut, not raw blob: an egg half/white, yolk inside with shallow seam.
    qx=x+.026;qy=y+.009
    revol('Boiled egg half with visible pale white',(qx,qy,.084),
          [(0,.014),(.008,.022),(.014,.028),(.015,.027),(.015,.009)],RICE,36,1.35)
    revol('Egg yolk / matte cut face',(qx+.005,qy,.097),
          [(0,.010),(.001,.015),(.003,.015),(.004,.012),(.004,.004)],E,30,1.13)
    for i in range(9):
        a=.64*i;cx=x-.032+.027*math.cos(a);cy=y+.009+.033*math.sin(a)
        leaf((cx,cy,.089),a,float(rr.uniform(.010,.018)))
    for i in range(2):
        t=(x-.050+i*.018,y-.036,.087)
        satay(*t)
    chopsticks(x-.116,y+.056,.091,.18)


def arclabel(name,x,y,r,z0,z1,rect):
    n=21
    ang=np.linspace(-math.pi*.5-1.11,-math.pi*.5+1.11,n)
    vs=[(x+r*math.cos(th),y+r*math.sin(th),z) for z in (z0,z1) for th in ang]
    fs=[(i,i+1,i+1+n,i+n) for i in range(n-1)]
    x0,y0,x1,y1=rect
    o=kit.mesh(name,vs,fs,L,lambda j,f: ((x0+(x1-x0)*(j%n)/(n-1))/512,1-(y0 if j>=n else y1)/512))
    for poly in o.data.polygons:poly.use_smooth=True
def sauces():
    x,y=.564,.131
    revol('Dark fermented soy, smoked glass shoulders',(x,y,0),
         [(0,.011),(0,.035),(.004,.043),(.016,.043),(.124,.043),(.135,.040),(.150,.029),(.160,.019),(.169,.015),(.185,.015),(.188,.011)],CH,46)
    revol('Ribbed metal screw top with separate safe ring',(x,y,0),
         [(.176,.017),(.182,.018),(.183,.016),(.186,.018),(.202,.018),(.207,.016),(.208,.006)],I,42)
    for i in range(13):
        a=i*math.tau/13;rad=.017
        rod('Knurl nick on soy cap',(x+rad*math.cos(a),y+rad*math.sin(a),.188),(x+rad*math.cos(a),y+rad*math.sin(a),.202),.0014,I,6)
    arclabel('Printed rough paper wraps soy bottle',x,y,.04365,.042,.113,(12,227,501,424))
    x,y=.720,.088
    revol('Fermented chilli squeeze bottle / satin plastic',(x,y,0),
         [(0,.008),(0,.034),(.004,.039),(.012,.040),(.114,.040),(.132,.037),(.145,.032),(.151,.022),(.156,.021),(.163,.020),(.165,.009)],CL,46)
    revol('Squeeze lid and tapered nozzle',(x,y,0),
         [(.157,.020),(.163,.023),(.176,.023),(.180,.020),(.184,.011),(.204,.007),(.210,.005),(.211,.003)],V,40)
    revol('Nozzle seal ring',(x,y,0),[(.162,.022),(.165,.024),(.169,.024),(.170,.023)],K,38)
    arclabel('Printed label follows squeeze bottle body',x,y,.0406,.036,.105,(11,8,499,209))
def tabletop():
    cooker();stockpot();noodle_bowl(.103,-.154);rice_bowl(.374,-.128);sauces()
def export():
    name='AtriumFoodCookware'
    tabletop()
    meshes=kit.group_meshes(name)
    assert len(meshes)==1
    mesh=meshes[0]
    mesh.data.calc_loop_triangles()
    pts=[mesh.matrix_world@v.co for v in mesh.data.vertices]
    mi=[min(p[i] for p in pts) for i in range(3)]
    ma=[max(p[i] for p in pts) for i in range(3)]
    dims=[round(ma[i]-mi[i],5) for i in range(3)]
    tris=len(mesh.data.loop_triangles)
    assert dims[0]<1.88 and dims[1]<.645 and dims[2]<.45 and mi[2]>-.001,(dims,mi)
    assert tris<28500,tris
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
    report={'bounds_width_depth_height':dims,'min':[round(v,5) for v in mi],'max':[round(v,5) for v in ma],
            'triangles':tris,'slots':slots,'asset_bytes':out.stat().st_size}
    (P/'.source'/'cookware-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('ATRIUM FOOD FBX QA',json.dumps(report))
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if '--export-only' not in sys.argv:textures();mats()
    export()

