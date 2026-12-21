"""Undercity Q7 cyberware workshop game mesh.
Showpiece is a decorative, non-functional fictional refurb bench.
Uses the actual project's shared photo-PBR Unity materials by external-object remap.
"""
from pathlib import Path
import math, json, re, sys, os
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import bpy
from mathutils import Vector
import build as kit

P=kit.ROOT
D='UC_PaintedGraphite'
T='UC_BrushedTin'
G='UC_CellGreen'
O='UC_BakedOchre'
R='AT_Carbon'
C='AT_Cyan'
A='AT_Amber'
L='UC_BenchAtlas'
def box(n,p,d,m,a=.008,rx=0,ry=0,rz=0):
    ob=kit.box(n,p,d,m,0,rx,ry,rz)
    if a>0 and min(d)>.015:
        kit.bevel(ob,min(a,min(d)*.31),2 if min(d)>.12 else 1)
    return ob
quad,tube=kit.quad,kit.tube
def rod(n,p,q,r,m,s=12,bevel=0):
    a,b=Vector(p),Vector(q);d=b-a
    if d.length<.0005:return
    ob=kit.cylinder(n,(a+b)*.5,r,d.length,m,s,bevel)
    ob.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    for poly in ob.data.polygons:poly.use_smooth=len(poly.vertices)==4
    return ob
def M():
    hues={D:(.28,.34,.32,1),T:(.72,.72,.67,1),G:(.35,.49,.43,1),O:(.58,.31,.16,1),R:(.06,.08,.08,1),C:(.24,.68,.63,1),A:(.85,.54,.27,1),L:(1,1,1,1)}
    for n,h in hues.items():
        m=bpy.data.materials.new(n);m.diffuse_color=h;kit.MAT[n]=m
    atlas=P/'UndercityBenchAtlas.png'
    assert atlas.is_file()
    kit.texmeta(atlas.name,'atlas')
    src='UC_Sign'
    mat=(P/(src+'.mat')).read_text(encoding='utf-8-sig')
    mat=mat.replace('m_Name: '+src,'m_Name: '+L).replace(kit.uid('UndercitySign.png'),kit.uid(atlas.name))
    path=P/(L+'.mat')
    path.write_text('\n'.join(l.rstrip() for l in mat.splitlines())+'\n',encoding='utf-8')
    kit.meta(path,'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n')

def shell():
    box('Trestle / worn worktop',(0,-.017,.996),(2.28,.82,.078),D,.016)
    box('Worktop front wear track',(0,-.424,.989),(2.24,.027,.039),T,.006)
    box('Floor crossbar',(0,.248,.096),(2.23,.093,.092),T,.014)
    for x in (-1.053,1.053):
        for y in (-.297,.325):
            box('Workshop foot shoe',(x,y,.034),(.182,.134,.068),T,.011)
            box('Standing welded angle',(x,y,.459),(.076,.070,.800),D,.008)
        for z in (.217,.78):
            box('Side cross brace',(x,.014,z),(.058,.633,.052),T,.004)
        box('Hood post',(x,.302,1.542),(.082,.070,1.09),D,.006)
        box('Hood post inner lip',(x,.266,1.498),(.032,.025,1.031),T,.004)
    box('Back / salvaged equipment cover',(0,.337,1.420),(2.06,.048,.719),D,.012)
    for x in (-.93,-.62,-.30,.02,.34,.66,.97):
        box('Pressed rear reinforcing rib',(x,.299,1.397),(.029,.031,.629),T,.005)
    box('Hood existing fascia',(0,.261,1.976),(2.24,.235,.194),O,.013)
    quad('Workshop heading / Q7',2.129,.151,(0,.139,1.976),L,(13,18,1016,211))
    box('Protective rolled top lip',(0,.21,2.088),(2.30,.321,.035),T,.006)
    box('Opening locator, shielded',(0,.129,1.862),(2.075,.026,.014),C,.002)

def crt():
    x,y,z=-.693,-.069,1.303
    box('CRT shock feet',(x,y,1.055),(.568,.373,.046),R,.009)
    box('CRT rear deep rounded body',(x,y+.035,z),(.603,.435,.433),D,.039)
    box('CRT front bezel',(x,y-.191,z),(.598,.058,.402),T,.023,rx=-3)
    box('Cathode neck collar',(x,y+.238,z),(.339,.088,.26),D,.015)
    box('Cathode glass inset',(x-.045,y-.221,z+.022),(.457,.032,.311),R,.012,rx=-3)
    quad('Waveform and labels',.412,.276,(x-.045,y-.243,z+.023),L,(20,256,638,707),rx=-3)
    for i in range(5):box('Tube air slot',(x+(i-2)*.067,y+.008,z+.218),(.035,.22,.006),R,0)
    for zz,rr,ma in [(1.409,.018,T),(1.344,.017,O),(1.254,.008,C)]:
        rod('Knob and power indicator',(x+.229,y-.219,zz),(x+.229,y-.255,zz),rr,ma,14)
    box('Diagnostic keyboard frame',(x-.006,-.318,1.048),(.553,.208,.027),D,.006)
    for row in range(2):
        for j in range(10):
            box('Key switch',(x-.24+j*.052,-.365+row*.052,1.067),(.030,.022,.010),C if (row,j)==(1,8) else T,0)
    tube('Monitor umbilical',[(-1.00,-.031,1.261),(-1.055,.052,1.166),(-.98,.169,1.060),(-.73,.198,1.051),(-.59,.189,1.083),(-.54,.192,1.231)],.018,R,8)

def hand():
    # A full set of independently hinged finger cases on a sloped display cradle.
    ox,oy=.064,-.190
    box('Foam medical cradle',(ox,oy,1.044),(.494,.364,.044),R,.009)
    for x in (-.095,.20):
        box('Curved padded restraint',(x,oy+.012,1.093),(.063,.211,.075),G,.012,rx=7)
    box('Padded service tool bench',(ox+.018,oy+.056,1.146),(.220,.169,.049),T,.018,rx=11)
    box('Palm access plate',(ox+.013,oy+.037,1.176),(.192,.133,.035),D,.015,rx=9)
    for i in range(3):box('Palm flex groove',(ox-.052+i*.061,oy+.041,1.193),(.019,.084,.013),T,.005,rx=9)
    rod('Wrist stem',(ox,oy+.094,1.148),(ox-.004,oy+.234,1.179),.050,T,16)
    rod('Wrist gasket',(ox,oy+.207,1.174),(ox,oy+.235,1.179),.054,R,16)
    rod('Cuff ring',(ox,oy+.232,1.179),(ox,oy+.247,1.184),.059,O,16)
    quad('Bench repair serial',.350,.068,(ox,-.399,1.070),L,(17,751,1014,1015))
    for j in range(4):
        x=ox-.063+j*.049
        sizes=(.104,.124,.116,.092)
        t=sizes[j]
        p0=(x,oy-.029,1.175);p1=(x+(j-1.6)*.007,oy-.030-t*.49,1.179)
        p2=(x+(j-1.6)*.011,oy-.030-t*.83,1.168);p3=(x+(j-1.6)*.013,oy-.030-t,1.149)
        rod('Prosthetic first phalanx',p0,p1,.016,T,12)
        rod('Prosthetic flex segment',p1,p2,.013,D,12)
        rod('Prosthetic fingertip',p2,p3,.012,T,12)
        for p,r in ((p1,.018),(p2,.014)):
            rod('Friction joint case',(p[0]-.018,p[1],p[2]),(p[0]+.018,p[1],p[2]),r,O,12)
    p0=(ox+.110,oy+.033,1.168);p1=(ox+.162,oy-.026,1.166);p2=(ox+.173,oy-.077,1.152)
    rod('Thumb primary',p0,p1,.021,T,12);rod('Thumb tip',p1,p2,.015,D,12)
    rod('Wrist test lead',(ox+.035,oy+.241,1.154),(ox+.070,oy+.252,1.135),.021,O,10)
    tube('Hooked optical lead',[(ox+.071,oy+.252,1.136),(.202,.090,1.064),(.361,.136,1.068),(.484,.193,1.15),(.505,.244,1.285),(.533,.247,1.352)],.012,C,8)

def inspection_light():
    x,y=.836,.14
    rod('Desk lamp weighted base',(x,y,1.036),(x,y,1.073),.113,R,20)
    rod('Post',(x,y,1.074),(x,y,1.310),.035,T,16)
    j=(x-.050,y-.035,1.642)
    for off in (-.022,.022):
        rod('Spring-loaded inspection arm',(x+off,y,1.265),(j[0]+off,j[1],j[2]),.019,T,12)
    rod('Elbow pivot',(j[0]-.061,j[1],j[2]),(j[0]+.061,j[1],j[2]),.043,O,16)
    a=(x-.224,y-.202,1.706)
    rod('Inspection lamp extension',j,a,.025,T,14)
    b=(a[0]-.027,a[1]-.015,1.644);c=(b[0]-.024,b[1]-.006,1.602)
    rod('Flared lamp hood',a,b,.095,O,22,.009)
    rod('Recessed lamp aperture',b,c,.084,R,22,.005)
    rod('Darkened worklight lens',c,(c[0]-.004,c[1],c[2]-.005),.068,A,20)

def breaker():
    x=.593
    box('Retrofitted wall junction shell',(x,.249,1.526),(.345,.117,.436),D,.013)
    box('Visible isolation panel',(x,.181,1.526),(.315,.041,.395),R,.011)
    quad('Isolation panel paper',.220,.260,(x,.157,1.526),L,(675,255,1008,704))
    door=box('Door hangs ajar',(x+.212,.134,1.530),(.151,.046,.404),O,.011,rz=36)
    for z in (1.411,1.642):
        rod('Box door hinge',(x+.171,.168,z-.034),(x+.171,.168,z+.034),.025,T,12)
    for i,m in enumerate((C,A,C)):
        box('Breaker status diode',(x-.115+i*.037,.146,1.684),(.019,.016,.024),m,.004)
        tube('Under tray lead',[(x-.13+i*.055,.204,1.351),(x-.132+i*.061,.198,1.292),
            (.42+i*.08,.17,1.239),(.24+i*.15,.099,1.061)],.010,[G,O,R][i],8)

def reel_and_tools():
    x,y,z=.796,-.297,1.143
    rod('Repair reel core',(x-.064,y,z),(x+.064,y,z),.089,R,20)
    for a in (x-.087,x+.087):
        rod('Spool raised rim',(a-.014,y,z),(a+.014,y,z),.111,T,22,.006)
    pts=[]
    for j in range(65):
        t=j/64*math.pi*6.3
        pts.append((x-.059+j/64*.118,y+.093*math.cos(t),z+.093*math.sin(t)))
    tube('Coiled supply cord',pts,.012,O,8)
    box('Reel stand',(x,-.295,1.048),(.274,.189,.031),D,.008)
    box('Caliper work tray',(.391,-.287,1.060),(.221,.231,.030),D,.006)
    for y in (-.389,-.187):box('Stamped tray side point',(.39,y,1.086),(.219,.025,.048),T,.005)
    box('Caliper sliding rule',(.399,-.270,1.094),(.030,.163,.011),T,.002,rz=-14)
    for y in (-.333,-.242):
        box('Caliper open jaw',(.365,y,1.103),(.072,.016,.013),T,.002,rz=-14)
    for i in range(5):rod('Spare bay pin',(.25+i*.041,-.367,1.088),(.25+i*.041,-.367,1.115),.009,O,10)
    for i in range(3):
        box('Tamper caps',(.926+i*.057,-.109,1.064),(.037,.053,.054),G,.007)
        box('Status label',(.926+i*.057,-.141,1.069),(.024,.008,.024),A if i==1 else C,0)

def drawers():
    box('Steel drawers cabinet',(-.663,.078,.520),(.615,.543,.842),D,.022)
    for i in range(3):
        z=.271+i*.242
        box('Drawer pan',(-.663,-.233,z),(.574,.072,.190),G if i==1 else D,.013)
        tube('Steel grip',[(-.729,-.271,z),(-.732,-.293,z),(-.596,-.293,z),(-.598,-.271,z)],.013,T,8)
    # Salvage parts basin under bench, visibly open and not another closed cube.
    box('Salvage tray floor',(.499,.001,.329),(.698,.500,.052),T,.013)
    for x in (.167,.83):box('Salvage crate edge',(x,.009,.43),(.043,.525,.197),O,.009)
    for y in (-.24,.263):box('Salvage crate long lip',(.502,y,.411),(.674,.041,.161),O,.007)
    for j in range(4):
        rod('Coiled discarded bearing',(.268+j*.15,.06,.381),(.285+j*.152,.059,.43),.068,G if j==2 else T,16)
    for j in range(3):
        box('Assembly cable-out clamp',(.281+j*.216,-.259,.381),(.101,.035,.038),R,.008)
def model():
    kit.clear()
    shell();crt();hand();inspection_light();breaker();reel_and_tools();drawers()
    name='UndercityCyberRepairBench';meshes=kit.group_meshes(name)
    if len(meshes)!=1:raise RuntimeError('Expected single removable scene object')
    mats={s.material.name for o in meshes for s in o.material_slots}
    for o in meshes:o.data.calc_loop_triangles()
    pts=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
    dims=[round(max(p[i] for p in pts)-min(p[i] for p in pts),4) for i in range(3)]
    tri=sum(len(o.data.loop_triangles) for o in meshes)
    assert min(p[2] for p in pts)>-.002,(dims,min(p[2] for p in pts))
    assert dims[0]<2.36 and dims[1]<.90 and dims[2]<2.20,dims
    assert mats=={D,T,G,O,R,C,A,L},mats
    assert tri<9900,tri
    assert all(o.data.uv_layers.active for o in meshes)
    bpy.ops.export_scene.fbx(filepath=str(P/(name+'.fbx')),use_selection=False,global_scale=1,
         apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
         bake_anim=False,object_types={'MESH'},use_mesh_modifiers=True,use_triangles=True,mesh_smooth_type='FACE',add_leaf_bones=False,path_mode='AUTO')
    kit.fbx_meta(name,mats)
    report={'bounds_width_depth_height':dims,'triangles':tri,'slots':len(mats),'hero_greebles':['CRT','keyboard','prosthetic in repair jig','inspection lamp','open breaker','cable reel','caliper and pin tray','drawers and salvage bin']}
    (P/'.source'/'bench-report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('Q7 BENCH FBX QA',json.dumps(report))
if __name__=='__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    M()
    model()

