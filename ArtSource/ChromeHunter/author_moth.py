from pathlib import Path
import math, struct, random, json, sys, os
import bpy
import numpy as np
from mathutils import Vector
from math import sin,cos,pi,radians as rad
R=Path.cwd()
if not (R/'Assets/_Project').exists(): R=Path(r'G:\GitRepos\Project0')
OUT=R/'Assets/_Project/Resources/ChromeHunter'
OUT.mkdir(exist_ok=True,parents=True)
rng=random.Random(3107)
# bone anchor, distal aim, in meter-space (+Z face, Y up, X anatomical left).
bones=[('Hips',(0,.92,0),(0,1.10,0)),('Spine',(0,1.10,0),(0,1.29,0)),('Chest',(0,1.29,0),(0,1.48,0)),('Neck',(0,1.48,0),(0,1.56,0)),('Head',(0,1.56,0),(0,1.81,0))]
J={}
for su,sg in [('Left',-1),('Right',1)]:
    A=(sg*.213,1.46,0);B=(sg*.310,1.195,.006);C=(sg*.353,.962,.034);D=(sg*.361,.797,.064)
    E=(sg*.094,.917,0);F=(sg*.105,.512,.015);G=(sg*.118,.112,-.008);H=(sg*.121,.074,.164)
    for n,a,b in [('UpperArm',A,B),('LowerArm',B,C),('Hand',C,D),('UpperLeg',E,F),('LowerLeg',F,G),('Foot',G,H)]:bones.append((su+n,a,b))
for i,(n,a,b) in enumerate(bones):J[n]=i
v=[];uv=[];weights=[];tri=[];labels={}; cur='Hips'
# 0 fabric (petrol charcoal); 1 black technical ribbed rubber; 2 brushed titanium; 3 warm porcelain; 4 gunmetal;
# 5 hazard-ochre & decals; 6 amber luminous lens; 7 turquoise coated lens.
def vert(p,tex,u,w):
    i=len(v);v.append(tuple(p));weights.append(J[cur]); tx=tex%4;ty=tex//4
    uv.append(((tx+.012+min(.999,max(0.,u))*.976)/4.,(ty+.012+min(.999,max(0.,w))*.976)/2.));return i
def tr(a,b,c):tri.extend((a,b,c))
def rings(rows,tex,fn,n=28,arc=(0,360),style=0):
    ids=[]
    for j,row in enumerate(rows):
        rt=[]
        for i in range(n+1):
            t=i/n; th=rad(arc[0]+(arc[1]-arc[0])*t)
            rt.append(vert(fn(row,th,t,j),tex,t,j/max(1,len(rows)-1)))
        ids.append(rt)
    for a,b in zip(ids,ids[1:]):
        for i in range(n):tr(a[i],a[i+1],b[i]);tr(a[i+1],b[i+1],b[i])
    return ids
def loft(pos,profile,tex,n=28,arc=(0,360),fold=0):
    x,y,z=pos
    def surf(r,a,t,j):
        # Profile y, radius x, radius z, centre offset z, hem wave. Gentle physical textile folding.
        h,rx,rz,*data=r;dz=data[0] if data else 0;hem=data[1] if len(data)>1 else 0
        amp=1+fold*(.52*sin(8*a+2.3*h)+.31*sin(13*a-3*h)+.17*cos(5*a))
        return x+sin(a)*rx*amp,y+h+hem*(.66*sin(a-.55)+.34*sin(3*a+.9)),z+cos(a)*rz*amp+dz
    return rings(profile,tex,surf,n,arc)
def ell(pos,scale,tex,n=18,m=10):
    x,y,z=pos;rx,ry,rz=scale
    return loft((x,y,z),[(sin(a)*ry, max(.0001,cos(a)*rx),max(.0001,cos(a)*rz)) for a in [-pi/2+pi*j/m for j in range(m+1)]],tex,n)
def tube(path,rad0,tex,n=8):
    P=list(map(Vector,path)); ids=[]; old=None
    for j,p in enumerate(P):
        tangent=(P[min(len(P)-1,j+1)]-P[max(0,j-1)]).normalized()
        if old is None:
            rr=Vector((0,0,1)) if abs(tangent.z)<.83 else Vector((0,1,0))
            normal=tangent.cross(rr).normalized()
        else:normal=(old-tangent*old.dot(tangent)).normalized()
        side=normal.cross(tangent).normalized();old=normal
        rr=rad0[j] if isinstance(rad0,list) else rad0; row=[]
        for i in range(n+1):
            a=2*pi*i/n;row.append(vert(p+rr*(normal*cos(a)+side*sin(a)),tex,i/n,j/(len(P)-1)))
        ids.append(row)
    for a,b in zip(ids,ids[1:]):
        for i in range(n):tr(a[i],b[i],a[i+1]);tr(a[i+1],b[i],b[i+1])
def face(poly,z,tex,thick=.009):
    # Front-facing convex inlaid panel. Rings are softly chamfered; front centre slightly domed.
    p=list(poly)
    if sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(p,p[1:]+p[:1]))<0:p.reverse()
    cx=sum(x for x,y in p)/len(p);cy=sum(y for x,y in p)/len(p)
    xmin=min(x for x,y in p);xmax=max(x for x,y in p);ymin=min(y for x,y in p);ymax=max(y for x,y in p)
    def loc(x,y,k,d):return (cx+(x-cx)*k,cy+(y-cy)*k,(z(x,y) if callable(z) else z)+d)
    ids=[]
    for k,d in [(.92,-thick),(1.,-thick*.45),(.95,0),(.66,thick*.18),(.05,thick*.32)]:
        ids.append([vert(loc(x,y,k,d),tex,(x-xmin)/(xmax-xmin+.000001),(y-ymin)/(ymax-ymin+.000001)) for x,y in p])
    for outside,inside in zip(ids,ids[1:]):
        for a,b in zip(range(len(p)),list(range(1,len(p)))+[0]):tr(outside[a],outside[b],inside[a]);tr(outside[b],inside[b],inside[a])
    for i in range(1,len(p)-1):tr(ids[-1][0],ids[-1][i],ids[-1][i+1])
def torus_front(x,y,z,rx,ry,r,tex,n=32):
    paths=[(x+rx*cos(a),y+ry*sin(a),z) for a in [2*pi*k/n for k in range(n+1)]]
    tube(paths,r,tex,8)
def strap(path,width,tex,depth=.009):
    P=list(map(Vector,path));ids=[]
    for i,p in enumerate(P):
        dr=(P[min(i+1,len(P)-1)]-P[max(0,i-1)]).normalized()
        side=Vector((dr.y,-dr.x,0)).normalized()*width*.5
        row=[vert(p+side*f+Vector((0,0,d)),tex,(f+1)*.5,i/(len(P)-1)) for f,d in [(-1,-depth),(-.95,0),(.95,0),(1,-depth)]]
        ids.append(row)
    for a,b in zip(ids,ids[1:]):
        for i in range(3):tr(a[i],a[i+1],b[i]);tr(a[i+1],b[i+1],b[i])
def limb(name,rel,tex,n=24,arc=(0,360),fold=0):
    anchor=Vector(bones[J[name]][1]); tip=Vector(bones[J[name]][2]);direction=tip-anchor
    out=direction.normalized().cross(Vector((0,0,1))).normalized()
    front=out.cross(direction.normalized()).normalized()
    # normal points outward: reverse arc for downward limbs (using left-handed basis X, direction, Z).
    def surf(r,a,t,j):
        f,rx,rz,*extra=r; zoff=extra[0] if extra else 0
        k=1+fold*(.5*sin(7*a+j*.13)+.34*cos(3*a+j*.28)+.16*sin(13*a))
        return anchor+direction*f+out*(sin(a)*rx*k)+front*((cos(a)*rz*k)+zoff)
    return rings(rel,tex,surf,n,arc)
# Pelvic assembly, ribbed undersuit and partially deflected hip-skirt.
cur='Hips'
loft((0,0,0),[(.817,.085,.064),(.845,.132,.087),(.893,.159,.103),(.949,.158,.099),(.995,.139,.091),(1.05,.125,.088)],1,40,fold=.04)
loft((0,0,.002),[(.925,.160,.103),(.933,.166,.108),(.969,.167,.108),(.975,.161,.102)],4,40)
for sg in (-1,1):
    for k in range(3):
        qx=sg*(.045+k*.046)
        face([(qx-.018,.933),(qx+.017,.936),(qx+.016,.963),(qx-.016,.961)],.107-(abs(qx)*.31),2,.004)
# Fabric skirts behind hips split at centre, croppped front.
for arc in [(58,168),(187,294)]:
    loft((0,0,-.013),[(.550,.173,.108,-.023,.053),(.554,.173,.11,-.023,.053),(.70,.169,.119,-.012,.025),(.86,.168,.113),(.953,.16,.099)],0,19,arc,fold=.087)
cur='Spine'
loft((0,0,0),[(.979,.128,.09),(1.015,.145,.096),(1.07,.141,.096),(1.14,.135,.099),(1.21,.145,.107),(1.30,.158,.109)],1,36,fold=.042)
for j in range(4):
    y=1.006+j*.047
    for sg in (-1,1):
        poly=[(.009,y+.004),(.099,y+.02),(.132,y+.045),(.073,y+.043),(.016,y+.035)]
        face([(sg*x,yy) for x,yy in poly], lambda x,y:.109-.25*abs(x),4,.008)
cur='Chest'
loft((0,0,0),[(1.18,.142,.102),(1.235,.153,.108),(1.30,.179,.116),(1.364,.199,.122),(1.414,.206,.109),(1.465,.18,.084),(1.505,.094,.069)],1,40,fold=.036)
# Overlapping paired pectoral carapace with individually set mounting studs.
for sg in (-1,1):
    for k in range(2):
        dy=k*.051
        p=[(.010,1.318+dy),(.08,1.297+dy),(.155,1.314+dy),(.183,1.355+dy),(.169,1.387+dy),(.095,1.375+dy),(.018,1.357+dy)]
        face([(sg*x,y) for x,y in p],lambda x,y:.131-.31*abs(x),4 if k==0 else 2,.012)
    for x,y in [(.126,1.389),(.041,1.351),(.161,1.36)]:ell((sg*x,y,.145-.31*x),(.004,.004,.0028),5,8,4)
# Scapular cooling plate and vertebrae; asymmetric draped short shawl visible front.
loft((0,0,-.059),[(1.242,.105,.068),(1.282,.14,.069),(1.376,.169,.071),(1.425,.148,.066)],4,28,(94,265))
for i in range(8):
    y=1.235+i*.027
    tube([(-.059,y,-.132),(-.018,y+.006,-.144),(.022,y+.006,-.144),(.058,y,-.132)],.0055,2,8)
loft((0,0,-.005),[(1.225,.222,.133,-.006,.082),(1.229,.223,.134,-.006,.082),(1.317,.222,.133,-.004,.055),(1.429,.204,.119,-.003,.03),(1.475,.165,.096),(1.527,.091,.083)],0,50,(37,298),fold=.049)
# Mantle edge bindings.
for a in [37,298]:
    aa=rad(a);path=[]
    for h,rx,rz,hem in [(1.228,.222,.133,.082),(1.317,.222,.133,.055),(1.429,.204,.119,.03),(1.476,.165,.096,0),(1.524,.092,.084,0)]:
        path.append((sin(aa)*rx,h+hem*(.66*sin(aa-.55)+.34*sin(3*aa+.9)),cos(aa)*rz-.008))
    tube(path,.004,1)
strap([(-.146,1.458,.080),(-.105,1.408,.114),(-.05,1.338,.144),(.015,1.269,.124),(.072,1.202,.110),(.122,1.144,.087)],.030,5)
for k in range(4):
    y=1.423-k*.022;x=-.125+k*.017
    tube([(x-.009,y-.003,.132),(x+.009,y+.010,.133)],.0018,4,6)
cur='Neck'
loft((0,0,0),[(1.443,.07,.061),(1.482,.071,.061),(1.529,.064,.059),(1.581,.059,.054),(1.60,.064,.057)],1,28)
for i in range(4):
    y=1.493+i*.016;loft((0,0,0),[(y,.071,.063),(y+.004,.074,.067),(y+.009,.071,.063)],4,26)
# Open cowl with bounded face opening, welts and low flared jaw. No sphere-as-head.
cur='Head'
loft((0,0,-.006),[(1.555,.051,.056),(1.586,.076,.078),(1.64,.092,.094),(1.705,.101,.102),(1.750,.096,.097),(1.781,.073,.080),(1.802,.033,.040),(1.806,.002,.003)],4,42)
loft((0,0,-.012),[(1.51,.112,.10,0,.008),(1.53,.129,.114,0,.01),(1.589,.116,.112),(1.65,.113,.113),(1.722,.117,.122),(1.77,.111,.118),(1.798,.089,.098),(1.819,.061,.071),(1.834,.022,.031),(1.833,.001,.004)],0,54,(47,313),fold=.034)
for sg in (-1,1):
    path=[(sg*x,y,z) for x,y,z in [(.085,1.517,.058),(.093,1.542,.061),(.085,1.604,.065),(.083,1.664,.073),(.085,1.729,.082),(.082,1.766,.081),(.065,1.799,.063),(.038,1.82,.037),(.008,1.832,.006)]]
    tube(path,.005,1)
    # Piping catches the edge highlight.
    tube([(x+sg*.003,y,z+.004) for x,y,z in path],.0014,2,6)
# Main nose and cheek plates angular cut ceramic under a dark alloy brow.
face([(-.078,1.674),(-.067,1.697),(-.032,1.695),(-.014,1.678),(.001,1.658),(.064,1.684),(.08,1.668),(.065,1.624),(.031,1.592),(.007,1.581),(-.031,1.594),(-.066,1.625)],lambda x,y:.123-.39*abs(x)-max(0,1.64-y)*.23,3,.009)
for sg in (-1,1):
    for i in range(4):
        x=.026+i*.008
        tube([(sg*x,1.619+i*.004,.122-x*.36),(sg*(x+.010),1.632+i*.004,.120-x*.36)],.0024,4,6)
face([(-.079,1.706),(-.064,1.723),(-.013,1.733),(.039,1.729),(.078,1.713),(.066,1.699),(.021,1.707),(-.028,1.701),(-.067,1.697)],lambda x,y:.113-.33*abs(x),2,.007)
for x,y,s in [(-.039,1.685,1),(.038,1.690,.55),(.064,1.680,.35)]:
    z=.117-.33*abs(x)
    ell((x,y,z),(.031*s,.026*s,.014*s),4,22,10)
    torus_front(x,y,z+.012*s,.022*s,.020*s,.0033*s,2,30)
    ell((x,y,z+.014*s),(.017*s,.015*s,.006*s),6 if x<0 else 7,24,8)
    ell((x-.004*s,y+.004*s,z+.021*s),(.004*s,.003*s,.0008),7,12,5)
# Copper flex lines, cheek connector ears.
for sg in (-1,1):
    for k in range(3):
        tube([(sg*(.064+k*.004),1.626,.067),(sg*(.082+k*.004),1.636,.044),(sg*(.092+k*.003),1.662,.017),(sg*(.092+k*.002),1.695,-.020)],.0020,2 if k==0 else 1,6)
# Rest of the chassis. All segmented parts stay on their matching humanoid bones.
for side,sg in [('Left',-1),('Right',1)]:
    cur=side+'UpperArm'
    limb(cur,[(-.07,.043,.041),(.025,.069,.069),(.18,.075,.075),(.36,.062,.060),(.61,.052,.054),(.83,.043,.047),(1.01,.039,.037)],1,26,fold=.043)
    limb(cur,[(-.02,.051,.056),(.055,.078,.073),(.18,.084,.085),(.30,.078,.077),(.37,.066,.059)],0 if sg==1 else 4,30,(15,353),fold=.055 if sg==1 else 0)
    if sg<0:
        for i in range(3):
            f=.26+i*.14
            limb(cur,[(f,.065-i*.003,.067-i*.003),(f+.025,.067-i*.003,.070-i*.003),(f+.115,.062-i*.003,.064-i*.003)],2 if i==0 else 4,20,(208,345))
    else:
        for i in range(3):
            f=.36+i*.1;limb(cur,[(f,.065-i*.003,.064-i*.002),(f+.012,.066-i*.003,.065-i*.002),(f+.025,.063-i*.003,.063-i*.002)],1,26)
    cur=side+'LowerArm'
    limb(cur,[(-.09,.033,.031),(.02,.045,.045),(.18,.053,.054),(.4,.055,.052),(.69,.043,.045),(.9,.034,.036),(1.03,.026,.028)],1,25)
    limb(cur,[(.06,.048,.048),(.13,.060,.064),(.27,.064,.065),(.52,.056,.058),(.75,.045,.051),(.83,.041,.046)],3 if sg<0 else 4,24,(205,392))
    for k in range(3):
        f=.62+.10*k;limb(cur,[(f,.044-k*.003,.047-k*.003),(f+.015,.047-k*.003,.05-k*.003),(f+.035,.043-k*.003,.047-k*.003)],2 if k==1 else 4,22)
    A=Vector(bones[J[cur]][1]); B=Vector(bones[J[cur]][2])
    for k in range(2):
        pts=[tuple(A.lerp(B,f)+Vector((sg*(.038-.012*f),0,-.038+.006*k))) for f in [.09,.26,.56,.81]]
        tube(pts,.0045,2 if k==0 else 1)
    cur=side+'Hand'
    x,y,z=bones[J[cur]][1]
    loft((x,y,z),[(-.104,.031,.019,.012),(-.088,.041,.026,.015),(-.036,.044,.027,.005),(-.009,.030,.023),(0,.026,.023)],1,22)
    for k in range(4):
        dx=(k-1.5)*.019; length=.062-[.007,0,.006,.014][k];st=(x+dx,y-.083,z+.017)
        path=[st,(x+dx*1.03,y-.11,z+.017),(x+dx*1.04,y-.105-length*.42,z+.033),(x+dx*.98,y-.100-length*.71,z+.054)]
        tube(path,[.0106,.0102,.0089,.0055],4,9)
        for q in (1,2):ell(path[q],(.010,.008,.010),2 if q==1 else 1,10,5)
    tube([(x-sg*.028,y-.026,z+.018),(x-sg*.049,y-.050,z+.028),(x-sg*.054,y-.066,z+.041),(x-sg*.046,y-.084,z+.052)],[.014,.016,.012,.008],1,10)
    cur=side+'UpperLeg'
    limb(cur,[(-.075,.061,.061),(.04,.087,.094),(.18,.091,.092),(.41,.084,.082),(.62,.073,.080),(.83,.063,.071),(.99,.058,.056)],0,30,fold=.045)
    # lateral structural runner and belt anchors 
    limb(cur,[(.11,.087,.098),(.16,.095,.103),(.38,.09,.093),(.55,.078,.087),(.59,.072,.077)],4,25,(208,317) if sg<0 else (42,132))
    for f in [.20,.45]:
        limb(cur,[(f,.091 if f<.3 else .084,.101 if f<.3 else .09),(f+.013,.093 if f<.3 else .086,.102 if f<.3 else .092),(f+.035,.091 if f<.3 else .084,.099 if f<.3 else .089)],1,27)
    for k in range(3):
        f=.77+k*.068
        limb(cur,[(f,.066-k*.003,.073-k*.003),(f+.018,.070-k*.003,.076-k*.003),(f+.042,.064-k*.003,.071-k*.003)],1,22)
    cur=side+'LowerLeg'
    limb(cur,[(-.095,.055,.056,.007),(.017,.059,.067,.005),(.15,.06,.062),(.27,.065,.067,-.007),(.47,.060,.057,-.012),(.67,.045,.044),(.9,.034,.04),(1.03,.038,.034)],1,27)
    limb(cur,[(-.10,.047,.061,.012),(-.049,.059,.075,.014),(.03,.065,.076,.018),(.114,.062,.067,.01),(.175,.052,.056,.009)],3 if sg<0 else 2,26,(-88,88))
    limb(cur,[(.155,.044,.063,.002),(.227,.061,.073,.002),(.38,.063,.067,.002),(.65,.053,.062),(.84,.039,.048),(.876,.033,.043)],4,22,(-78,78))
    A=Vector(bones[J[cur]][1]);B=Vector(bones[J[cur]][2])
    for k in range(2):
        p=[tuple(A.lerp(B,f)+Vector((sg*(.029+k*.009),0,.054*(1-f)+.016))) for f in [.19,.33,.62,.84]]
        tube(p,.004 if k else .006,2 if k==0 else 5)
    cur=side+'Foot';x,_,z=bones[J[cur]][1]
    loft((x,0,z),[(.010,.061,.127,.060),(.018,.069,.139,.058),(.033,.07,.140,.059),(.042,.065,.134,.058)],4,30)
    loft((x,0,z),[(.036,.065,.130,.056),(.052,.064,.128,.057),(.073,.061,.114,.048),(.10,.055,.098,.029),(.12,.046,.069,.008),(.15,.042,.044),(.17,.041,.041)],1,32,fold=.027)
    loft((x,0,z),[(.036,.063,.134,.059),(.054,.066,.134,.055),(.064,.062,.130,.057),(.074,.057,.12,.052)],2,20,(-65,65))
    for k in range(4):
        h=.084+k*.013;zf=.144-k*.023
        tube([(x-.034,h,z+zf-.016),(x-.019,h+.003,z+zf),(x+.017,h+.003,z+zf),(x+.035,h,z+zf-.018)],.0030,4)
# IDs and service markings physically inset/raised, independent from stylized HUD.
cur='Chest'
for j in range(14):
    x=.054+j*.0044;h=.005 if j%3 else .009
    tube([(x,1.395,.146-x*.31),(x,1.395+h,.146-x*.31)],.00085 if j%4 else .0012,1,5)
# Pattern-cut outer layer: constructed across the actual torso, not a row of primitive cuirass plates.
# Locate points on a double-curved techwear panel, shaped by folds from the actual shoulder fastener.
cur='Chest'
def drape(u,t):
    # t=0 at uneven hem, 1 at neck. The chief panel crosses from left shoulder to right breast.
    left=-.169-.047*sin(t*pi)+.075*t*t
    right=.120-.149*t+.015*sin(pi*t)
    x=left+(right-left)*u
    hem=1.177+.105*u+.018*cos(1.7*pi*u)
    y=hem+(1.490-hem)*t+.023*t*sin(pi*u)-.015*t*u
    z=.161-.067*(abs(x)/.211)**1.85-.035*t*t
    z+=.011*sin(3.2*pi*u+.72*t)*sin(pi*t)**.6+.0047*sin(8.2*pi*u-2.8*t)*(.32+.68*(1-t))
    return Vector((x,y,z))
for inset in (0,-.002):
    rows=[]
    for j in range(17):
        row=[]
        for i in range(26):
            pt=drape(i/25,j/16)+Vector((0,0,inset))
            row.append(vert(pt,0,i/25,j/16))
        rows.append(row)
    for a,b in zip(rows,rows[1:]):
        for i in range(25):
            if inset==0:tr(a[i],a[i+1],b[i]);tr(a[i+1],b[i+1],b[i])
            else:tr(a[i],b[i],a[i+1]);tr(a[i+1],b[i],b[i+1])
for edge in [lambda t:drape(0,t),lambda t:drape(1,t),lambda t:drape(t,0)]:
    path=[tuple(edge(k/17)+Vector((0,0,.001))) for k in range(18)]
    tube(path,.0034,1,7)
# Topstitching: two lines of intermittent bonded thread along cowl edge and storm flap.
for edge in [lambda t:drape(.975,t),lambda t:drape(t,.021)]:
    for k in range(22):
        a,b=k/22,(k+.52)/22
        tube([tuple(edge(a)+Vector((0,0,.0025))),tuple(edge(b)+Vector((0,0,.0025)))],.0009,2,4)
# Comms electronics pouch fitted to the wrap, not attached to gloves/weapon.
def pocket(cx,cy,z,w,h,bodymat=0):
    p=[(cx-w*.50,cy-h*.37),(cx-w*.42,cy-h*.5),(cx+w*.36,cy-h*.49),(cx+w*.49,cy-h*.37),(cx+w*.5,cy+h*.40),(cx+w*.36,cy+h*.5),(cx-w*.32,cy+h*.49),(cx-w*.5,cy+h*.34)]
    face(p,z,bodymat,.018)
    edge=[(x,y,z+.003) for x,y in p]+[(p[0][0],p[0][1],z+.003)]
    tube(edge,.002,1,6)
    points=[(cx-w*.46,cy+.12*h),(cx-.01*w,cy-.025*h),(cx+w*.45,cy+.12*h),(cx+w*.44,cy+.40*h),(cx+w*.28,cy+.47*h),(cx-w*.31,cy+.45*h),(cx-w*.45,cy+.34*h)]
    face(points,z+.007,bodymat,.006)
    ell((cx+.003,cy+.117*h,z+.011),(.005,.005,.0022),2,12,6)
pocket(-.107,1.311,.164,.073,.092)
# Embroidered identifier, discreet worn orange/grey rank bar.
def tag(x,y,z,sz=1):
    face([(x,y),(x+.046*sz,y),(x+.047*sz,y+.017*sz),(x+.003*sz,y+.018*sz)],z,1,.002)
    strokes=[[(0,0),(0,1),(.34,.44),(.68,1),(.68,0)],[(1.05,1),(1.72,1)],[(1.38,1),(1.38,0)],[(2.09,0),(2.09,1)],[(2.10,.5),(2.71,.5)],[(2.71,0),(2.71,1)]]
    for ss in strokes:tube([(x+.004*sz+a*.010*sz,y+.004*sz+b*.009*sz,z+.002) for a,b in ss],.00072*sz,3,5)
    for j in range(3):tube([(x+(.035+j*.003)*sz,y+.004*sz,z+.002),(x+(.037+j*.003)*sz,y+.012*sz,z+.002)],.00075*sz,5,5)
tag(-.07,1.402,.155,1.)
# Real load-bearing strap above draped textile, metal hardware, sewn folds.
path=[(-.071,1.494,.102),(-.035,1.439,.150),(.006,1.375,.166),(.042,1.317,.164),(.079,1.258,.157),(.128,1.187,.110)]
strap(path,.023,4,.004)
x=.046;y=1.311;z=.17
for a,b in [((-.013,.003),(.0,.017)),((0,.017),(.016,.006)),((.016,.006),(.003,-.012)),((.003,-.012),(-.013,.003))]:
    tube([(x+a[0],y+a[1],z),(x+b[0],y+b[1],z)],.0024,2,6)
# Hip apron broadens asymmetrically into a wedge on wearer's left; curved piping at the outside seam.
cur='Hips'
def skirt(u,t):
    a=rad(-91+131*u-15*t); rx=.183+.034*(1-t);rz=.116+.035*(1-t)
    y=.488+.174*u+.037*cos(1.77*pi*u)+(.915-(.488+.174*u+.037*cos(1.77*pi*u)))*t
    k=1+.088*(1-t)*sin(3.8*pi*u+1.4*t)+.024*cos(7*pi*u-.65*t)
    return Vector((sin(a)*rx*k,y,cos(a)*rz*k-.004))
row=[]
for j in range(14):
    rr=[]
    for i in range(25):rr.append(vert(skirt(i/24,j/13),0,i/24,j/13))
    row.append(rr)
for aa,bb in zip(row,row[1:]):
    for i in range(24):tr(aa[i],aa[i+1],bb[i]);tr(aa[i+1],bb[i+1],bb[i])
for e in [lambda t:skirt(t,0),lambda t:skirt(.995,t)]:
    tube([e(k/17) for k in range(18)],.0038,1,6)
# Backing with separate vertices, reversed winding and actual thickness. Never average both faces' normals.
reverse=[]
for j in range(14):
    rr=[]
    for i in range(25):
        p=skirt(i/24,j/13);p-=Vector((p.x,0,p.z)).normalized()*.002
        rr.append(vert(p,0,i/24,j/13))
    reverse.append(rr)
for aa,bb in zip(reverse,reverse[1:]):
    for i in range(24):tr(aa[i],bb[i],aa[i+1]);tr(aa[i+1],bb[i],bb[i+1])
pocket(.104,.895,.098,.064,.071,4)
# Segmented visor mount and subdermal panels. Cover forehead and cheek cut-through.
cur='Head'
face([(-.082,1.702),(-.071,1.727),(-.030,1.742),(.027,1.743),(.068,1.730),(.083,1.703),(.070,1.698),(.033,1.716),(-.024,1.718),(-.069,1.699)],lambda x,y:.125-.43*abs(x),4,.005)
for i in range(5):
    x=-.044+.022*i
    tube([(x-.005,1.73,.124-.43*abs(x)),(x+.003,1.739,.122-.43*abs(x))],.0018,2,6)
# Floating brow rim/lens barrels and framing; different glass aperture depth / iris assembly.
for x,y,s in [(-.039,1.685,1),(.038,1.690,.55),(.064,1.680,.35)]:
    z=.117-.33*abs(x)
    for n in range(12):
        a=2*pi*n/12
        tube([(x+s*.023*cos(a),y+s*.021*sin(a),z+s*.010),(x+s*.024*cos(a+.07),y+s*.022*sin(a+.07),z+s*.014)],.0009*s,5,5)
    ell((x,y,z+.020*s),(.0058*s,.006*s,.0015*s),4,16,6)
# Chin air exchanger with actual slats and fasteners.
face([(-.032,1.608),(-.028,1.619),(.024,1.619),(.036,1.608),(.02,1.591),(-.014,1.591)],.111,4,.003)
for i in range(4):
    y=1.596+i*.005
    tube([(-.014-i*.002,y,.112),(-.002,y+.001,.115),(.015+i*.002,y,.112)],.00125,2,6)
for s in (-1,1):
    for x,y in [(.058,1.661),(.066,1.649),(.042,1.623)]:
        ell((s*x,y,.121-.39*x),(.0023,.0023,.0012),2,9,4)
    for i in range(3):
        qx=s*(.038+i*.011);zf=.121-.43*abs(qx)
        tube([(qx,1.758,zf-.006),(qx+s*.004,1.745,zf+.006),(qx+s*.006,1.738,zf+.005)],.0014,4,6)
# Braided flex feeder harness and cylindrical ear connector.
for i in range(2):
    path=[(.079+i*.006,1.651,.054),(.099+i*.006,1.632,.045),(.10+i*.006,1.602,.049),(.096+i*.006,1.571,.054),(.076+i*.006,1.553,.048)]
    tube(path,.0048,1,9)
    for a in range(5):
        p=Vector(path[1]).lerp(Vector(path[3]),a/5);ell(p,(.006,.002,.006),2 if i==0 else 4,10,5)
# Ascending right bicep cable and stamped cuff serial; asymmetry distinguishes the implant arm from soft-arm cloth.
for side,sg in [('Left',-1),('Right',1)]:
    cur=side+'LowerArm';A=Vector(bones[J[cur]][1]);B=Vector(bones[J[cur]][2])
    if sg==1:
        for i in range(5):
            f=.22+i*.082;p=A.lerp(B,f)+Vector((.012,0,.062-i*.002))
            tube([p+Vector((-.014,-.002,0)),p+Vector((-.004,.001,.005)),p+Vector((.011,.003,.001))],.0018,4,6)
        for k in range(2):
            pts=[tuple(A.lerp(B,f)+Vector((.025+k*.011,0,.046*(1-f)+.017))) for f in [.18,.28,.46,.66,.82]]
            tube(pts,.003,2 if k==0 else 1,7)
    cur=side+'UpperLeg'
    if sg==1:
        A=Vector(bones[J[cur]][1]);B=Vector(bones[J[cur]][2]);p=A.lerp(B,.32)
        pocket(p.x+.02,p.y,p.z+.087,.087,.134)
    cur=side+'Foot';x,_,z=bones[J[cur]][1]
    for k in range(7):
        a=-1.38+k*.445;u=x+.062*sin(a);w=z+.058+.133*cos(a)
        # sole lug cuts, different from chrome toe cap and fabric gaiters.
        tube([(u,.016,w),(u+.002*sin(a),.024,w+.002*cos(a))],.0019,1,6)

# Compile mesh data with outward normals for the +Y-up and +Z-forward Unity mesh.
dst=OUT/'MothHunter.bytes'
with dst.open('wb') as f:
    f.write(b'MOTH');f.write(struct.pack('<III',len(v),len(tri),len(bones)))
    for n,a,b in bones:
        nb=n.encode();f.write(bytes([len(nb)])+nb+struct.pack('<6f',*a,*b))
    for p,t,bo in zip(v,uv,weights):f.write(struct.pack('<5fB',*p,*t,bo))
    for i in range(0,len(tri),3):f.write(struct.pack('<III',tri[i],tri[i+1],tri[i+2]))
# Tile atlasing with photographic weave and iron micronormal, physically separate values for every surface.
# Use already cleared Poly Haven scans in this project; do not download or duplicate originals.
src=R/'Assets/_Project/Art/CyberStreet'
N=512
def sample(name):
    im=bpy.data.images.load(str(src/name),check_existing=False)
    im.scale(N,N);arr=np.empty(N*N*4,dtype=np.float32);im.pixels.foreach_get(arr);bpy.data.images.remove(im)
    arr=arr.reshape(N,N,4); return arr
cloth=sample('CS_MarketFabric_Base.png');metal=sample('CS_SteelPetrol_Base.png');cn=sample('CS_MarketFabric_Normal.png');mn=sample('CS_SteelPetrol_Normal.png')
Y,X=np.mgrid[0:N,0:N].astype(float);RA=np.random.default_rng(42)
# Blender treats normals as sRGB if opened bare; decode PNG through Blender with non-colour data.
def normal(name):
    im=bpy.data.images.load(str(src/name),check_existing=False);im.colorspace_settings.name='Non-Color';im.scale(N,N)
    a=np.empty(N*N*4,dtype=np.float32);im.pixels.foreach_get(a);bpy.data.images.remove(im);return a.reshape(N,N,4)
cn=normal('CS_MarketFabric_Normal.png');mn=normal('CS_SteelPetrol_Normal.png')
def norm(arr):
    p=np.percentile(arr,[5,95]);return np.clip((arr-p[0])/max(.001,p[1]-p[0]),0,1)
clothgray=norm(cloth[:,:,:3].mean(axis=-1));mg=norm(metal[:,:,:3].mean(axis=-1))
base=np.zeros((N*2,N*4,4),np.float32); mask=np.zeros_like(base); bump=np.zeros_like(base); emission=np.zeros_like(base)
def srgb(a):return np.where(a<.04045,a/12.92,((a+.055)/1.055)**2.4)
pal=np.array([[.188,.268,.261],[.126,.130,.142],[.51,.50,.475],[.715,.72,.663],[.261,.285,.304],[.69,.374,.125],[.92,.47,.105],[.098,.60,.69]])
for k in range(8):
    yy=(k//4)*N;xx=(k%4)*N;sl=np.s_[yy:yy+N,xx:xx+N];gr=clothgray if k in (0,1) else mg
    noise=RA.normal(0,.035,(N,N));fleck=(gr-.5)*(.37 if k==0 else .19)+noise
    # Sparse fine directional scratches and irregular dust; no high frequency all-over glitter.
    wear=np.zeros((N,N))
    for q in range(67 if k in (2,4,5) else 19):
        x0,y0=RA.uniform(0,N,2);dx,dy=RA.uniform(-38,38),RA.uniform(-11,11)
        proj=np.clip(((X-x0)*dx+(Y-y0)*dy)/(dx*dx+dy*dy+.001),0,1)
        dist=(X-x0-proj*dx)**2+(Y-y0-proj*dy)**2
        wear+=np.exp(-dist/RA.uniform(.19,.62))*RA.uniform(.06,.22)
    if k==1:fleck+=.072*(np.cos(Y*pi*.32)+.4*np.sin(X*pi*.21))
    if k==2:fleck+=.043*np.sin(Y*1.7)
    if k>=6:fleck*=.26
    col=np.clip(pal[k]*(1+fleck[...,None])+wear[...,None]*(.35 if k!=3 else -.28),.012,.98)
    base[sl][:,:,:3]=col; base[sl][:,:,3]=1
    metallic=[.02,.055,.87,.10,.74,.36,.38,.53][k];sm=[.25,.25,.70,.70,.46,.40,.91,.89][k]
    mask[sl][:,:,0]=np.clip(metallic+wear*.23,0,1);mask[sl][:,:,1]=1;mask[sl][:,:,3]=np.clip(sm+(gr-.5)*.17-wear*.7,0,1)
    normal_src=cn if k in (0,1) else mn
    amt=[.43,.25,.16,.055,.28,.22,.025,.02][k]
    bump[sl][:,:,:3]=np.clip((normal_src[:,:,:3]-[.5,.5,1.])*amt+[.5,.5,1.],0,1);bump[sl][:,:,3]=1
    if k>=6:emission[sl][:,:,:3]=[1,.49,.11] if k==6 else [.12,.78,.85]
    emission[sl][:,:,3]=1
# Write lossless RGBA textures using raw PNG to avoid double conversion and enable Unity texture metadata.
import zlib,binascii
def png(path,arr):
    h,w,_=arr.shape; q=np.uint8(np.clip(arr[::-1]*255+.5,0,255)).copy()
    def chunk(t,x):return struct.pack('>I',len(x))+t+x+struct.pack('>I',binascii.crc32(t+x)&0xffffffff)
    a=zlib.compress(b''.join(b'\0'+row.tobytes() for row in q),6)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+chunk(b'IDAT',a)+chunk(b'IEND',b''))
for n,a in [('MothColor',base),('MothSurface',mask),('MothNormal',bump),('MothGlow',emission)]:png(OUT/(n+'.png'),a)
# Editable Blender source image and bone-region vertex groups. No weapons, no dependency on original character geometry.
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
me=bpy.data.meshes.new("MOTH | field hunter");me.from_pydata([(x,z,y) for x,y,z in v],[],[(tri[i],tri[i+2],tri[i+1]) for i in range(0,len(tri),3)]);me.update()
ob=bpy.data.objects.new("MOTH | ceramic optics and split transit mantle",me);bpy.context.collection.objects.link(ob)
uvs=me.uv_layers.new(name='Surface atlas')
for loop in me.loops:uvs.data[loop.index].uv=uv[loop.vertex_index]
for p in me.polygons:p.use_smooth=True
for i,(n,_,__) in enumerate(bones):
    vg=ob.vertex_groups.new(name=n);vg.add([j for j,id in enumerate(weights) if id==i],1.0,'REPLACE')
ma=bpy.data.materials.new('MOTH composite | scan based PBR');ma.use_nodes=True;nt=ma.node_tree;bs=nt.nodes.get('Principled BSDF')
for name,col in [('MothColor','Base Color'),('MothGlow','Emission Color')]:
    node=nt.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(OUT/(name+'.png')))
    nt.links.new(node.outputs['Color'],bs.inputs[col]);node.image.pack()
node=nt.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(OUT/'MothNormal.png'));node.image.colorspace_settings.name='Non-Color'
no=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(node.outputs['Color'],no.inputs['Color']);nt.links.new(no.outputs['Normal'],bs.inputs['Normal']);node.image.pack()
node=nt.nodes.new('ShaderNodeTexImage');node.image=bpy.data.images.load(str(OUT/'MothSurface.png'));node.image.colorspace_settings.name='Non-Color';node.image.alpha_mode='CHANNEL_PACKED'
sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(node.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],bs.inputs['Metallic'])
inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(node.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness']);node.image.pack()
bs.inputs['Emission Strength'].default_value=.8
ob.data.materials.append(ma)
bpy.context.view_layer.objects.active=ob;ob.select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(R/'ArtSource/ChromeHunter/MothHunter.blend'),compress=True)
print('MOTH_APPROVED_DATA',len(v),'vertices',len(tri)//3,'triangles',len(bones),'bone slots',len(dst.read_bytes()),'bytes')





