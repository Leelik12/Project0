"""Small batched mesh authoring toolkit for SUB-09; metres, Blender Z up, face -Y."""
from math import sin,cos,pi
from mathutils import Vector
import bpy, math, random, re
from collections import defaultdict
V=Vector
steel='CS_PatchDeck'; blue='CS_SteelPetrol'; rust='CS_SteelOcher'
rub='Q7_Rubber'; abs_='Q7_ABS'; alloy='Q7_BrushedAlloy'; coat='Q7_PowderCoat'; cyan='AT_Cyan'; amber='AT_Amber'; paper='BS_ServicePlates'; dark='Q7_CRTGlass'
kitm=[steel,blue,rust,rub,abs_,alloy,coat,cyan,amber,paper,dark]
def mkmats(src,out):
    global mats
    mats={}
    cols=[(.14,.16,.17),(.07,.17,.19),(.40,.20,.10),(.019,.024,.027),(.035,.044,.046),(.34,.36,.33),(.075,.085,.085),(.03,.78,.9),(1,.35,.04),(1,1,1),(.025,.055,.061)]
    for name,col in zip(kitm,cols):
        m=bpy.data.materials.new(name='BZ_TMP_'+name);m['fbx_slot']=name
        m.use_nodes=True;m.diffuse_color=(*col,1)
        n=m.node_tree.nodes; l=m.node_tree.links; p=n.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1)
        p.inputs['Roughness'].default_value=.31 if name in [alloy,dark] else .61
        p.inputs['Metallic'].default_value=.68 if name in [alloy,steel,blue,rust] else .12
        if name in [amber,cyan]:p.inputs['Emission Color'].default_value=(*col,1);p.inputs['Emission Strength'].default_value=1.65
        if name in [steel,blue,rust,paper]:
            f=out/'BS_ServicePlates.png' if name==paper else src/(name+'_Base.png')
            t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(str(f),check_existing=True);l.new(t.outputs['Color'],p.inputs['Base Color'])
            if name!=paper:
                t2=n.new('ShaderNodeTexImage');t2.image=bpy.data.images.load(str(src/(name+'_Normal.png')),check_existing=True);t2.image.colorspace_settings.name='Non-Color'
                norm=n.new('ShaderNodeNormalMap'); norm.inputs['Strength'].default_value=.48;l.new(t2.outputs['Color'],norm.inputs['Color']);l.new(norm.outputs['Normal'],p.inputs['Normal'])
        mats[name]=m
class Batch:
    def __init__(s):s.v=[];s.f=[];s.fm=[];s.sh=[];s.uv=[]
class Kit:
    def __init__(s,name):
        s.name=name;s.data=defaultdict(Batch);s.pivots={};s.group('Shell')
    def group(s,name,origin=(0,0,0)):
        s.key=name;s.pivots[name]=V(origin);return s
    def patch(s,verts,faces,mat,smooth=(),custom=None):
        b=s.data[s.key];i=len(b.v);b.v.extend([tuple(v) for v in verts])
        for j,f in enumerate(faces):
            b.f.append(tuple(i+k for k in f));b.fm.append(mat);b.sh.append(j in smooth);b.uv.append(None if custom is None else custom[j])
    def box(s,x,y,z,w,d,h,mat,r=.014,b=.003): # center, beveled rolled corners
        r=min(r,w*.42,d*.42);b=min(b,h*.31,r*.65)
        vs=[]; n=16
        for zz,cut in [(z-h/2,b),(z-h/2+b,0),(z+h/2-b,0),(z+h/2,b)]:
            for j,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
                for k in range(4):
                    a=(j+k/3)*pi/2
                    vs.append((x+sx*(w/2-r)+(r-cut)*cos(a),y+sy*(d/2-r)+(r-cut)*sin(a),zz))
        ff=[tuple(range(n-1,-1,-1)),tuple(range(3*n,4*n))]
        for j in range(3):
            for i in range(n):
                t=(i+1)%n;ff.append((j*n+i,j*n+t,(j+1)*n+t,(j+1)*n+i))
        s.patch(vs,ff,mat)
    def tube(s,pts,rad,mat,n=10,close=False):
        pts=[V(p) for p in pts];a=pts[0];b=pts[1];t=(b-a).normalized()
        u=t.cross(V((0,0,1)) if abs(t.z)<.87 else V((0,1,0))).normalized()
        vs=[]
        for i,p in enumerate(pts):
            prev=pts[(i-1)%len(pts)] if close or i else p; nxt=pts[(i+1)%len(pts)] if close or i<len(pts)-1 else p
            t=((p-prev).normalized()+(nxt-p).normalized()).normalized()
            u=(u-t*u.dot(t)).normalized()
            if u.length<.05:u=t.orthogonal().normalized()
            v=t.cross(u)
            vs += [tuple(p+rad*(u*cos(2*pi*k/n)+v*sin(2*pi*k/n))) for k in range(n)]
        count=len(pts);ff=[]
        for i in range(count if close else count-1):
            nxt=(i+1)%count
            for j in range(n):k=(j+1)%n;ff.append((i*n+j,i*n+k,nxt*n+k,nxt*n+j))
        smooth=list(range(len(ff)))
        if not close:ff += [tuple(range(n-1,-1,-1)),tuple(range((count-1)*n,count*n))]
        s.patch(vs,ff,mat,smooth)
    def pipe(s,pts,r,mat,n=10):
        p=[V(v) for v in pts];v=[p[0]]
        for i in range(1,len(p)-1):
            a=p[i].lerp(p[i-1],.22);b=p[i].lerp(p[i+1],.22)
            for k in range(5):
                t=k/4;v.append(a*(1-t)**2+2*(1-t)*t*p[i]+t*t*b)
        v.append(p[-1]);s.tube(v,r,mat,n)
    def cyl(s,a,b,r,mat,n=16):s.tube([a,b],r,mat,n)
    def disc(s,x,y,z,r,depth,mat,n=24):s.cyl((x,y+depth/2,z),(x,y-depth/2,z),r,mat,n)
    def rim(s,x,y,z,r,t,mat,n=28):
        s.tube([(x+r*cos(2*pi*k/n),y,z+r*sin(2*pi*k/n)) for k in range(n)],t,mat,7,True)
    def bolt(s,x,y,z,r=.008):s.disc(x,y,z,r,.007,alloy,6);s.disc(x,y-.004,z,r*.42,.002,abs_,6)
    def plate(s,idx,x,y,z,w,h):
        # UV inset by 5px at all edges, plated corners with locating rivets
        col=idx%2;row=idx//2
        u=(col*.5+.005,col*.5+.495);v=(1-(row+1)/8+.004,1-row/8-.004)
        vv=[(x-w/2,y,z-h/2),(x+w/2,y,z-h/2),(x+w/2,y,z+h/2),(x-w/2,y,z+h/2)]
        s.patch(vv,[(0,1,2,3)],paper,custom=[[(u[0],v[0]),(u[1],v[0]),(u[1],v[1]),(u[0],v[1])]])
    def front(s,x,y,z,w,d,h,mat):s.box(x,y,z,w,d,h,mat,min(.017,d/2.5),min(.004,d*.14))
    def grip(s,x,y,z,w,d,mat=alloy,r=.014):
        s.pipe([(x-w/2,y,z),(x-w/2,y-d,z),(x+w/2,y-d,z),(x+w/2,y,z)],r,mat,12)
    def fan(s,x,y,z,r):
        s.disc(x,y,z,r,.015,abs_,32)
        for k in range(7):
            a=k*2*pi/7
            pp=[(.27,0),(.72,.04),(.89,.46),(.8,.73),(.49,.56)]
            vv=[(x+r*d*cos(a+ph),y-.009,z+r*d*sin(a+ph)) for d,ph in pp]
            s.patch(vv,[(0,1,2,3,4)],coat)
        for k in [.44,.73,.96]:s.rim(x,y-.018,z,r*k,.0035,alloy,32)
        for k in [0,2.1,4.2]:s.cyl((x,y-.024,z),(x+cos(k)*r,y-.024,z+sin(k)*r),.0035,alloy,6)
        s.disc(x,y-.023,z,r*.17,.01,blue)
    def finish(s,scene):
        obs=[];empty=bpy.data.objects.new(s.name,None);scene.collection.objects.link(empty);obs.append(empty)
        for key,b in s.data.items():
            pivot=s.pivots[key];me=bpy.data.meshes.new(s.name+'_'+key);me.from_pydata([tuple(V(v)-pivot) for v in b.v],[],b.f);me.update()
            ob=bpy.data.objects.new(s.name+'_'+key,me);scene.collection.objects.link(ob);ob.parent=empty;ob.location=pivot
            uniq=list(dict.fromkeys(b.fm))
            for nm in uniq:me.materials.append(mats[nm])
            uv=me.uv_layers.new(name='UV0'); cache={}
            for face,mid,sm,ud in zip(me.polygons,b.fm,b.sh,b.uv):
                face.material_index=uniq.index(mid);face.use_smooth=sm
                nn=face.normal;ix=max(range(3),key=lambda j:abs(nn[j]));a,c=[(1,2),(0,2),(0,1)][ix]
                tile={steel:2,blue:2.5,rust:1.35}.get(mid,1)
                for k,li in enumerate(face.loop_indices):
                    pt=b.v[me.loops[li].vertex_index]
                    uv.data[li].uv=ud[k] if ud else (pt[a]/tile+.13,pt[c]/tile+.21)
            obs.append(ob)
        return obs
