# Clothing is fitted to the underlying suit mesh; armour is fitted to the original hand and arm envelope.
from mathutils.bvhtree import BVHTree
def tree(o):
 o.data.calc_loop_triangles();return BVHTree.FromPolygons([v.co.copy() for v in o.data.vertices],[tuple(t.vertices) for t in o.data.loop_triangles],all_triangles=True)
target=tree(suit);btree=tree(body)
def grid(n,fun,mat,nu=20,nv=26,flip=False):
 vs=[];uvv=[];fs=[];uv=[]
 for j in range(nv+1):
  for i in range(nu+1):vs.append(tuple(fun(i/nu,j/nv)));uvv.append((i/nu,j/nv))
 for j in range(nv):
  for i in range(nu):
   a=j*(nu+1)+i;ff=(a,a+nu+1,a+nu+2,a+1);ff=ff[::-1] if flip else ff;fs.append(ff);uv.append([uvv[k] for k in ff])
 return mesh(n,vs,fs,mat,uv)
def baked_texture(name,metal=False):
 p=files/(name+'.png');size=640
 y,x=np.ogrid[0:1:size*1j,0:1:size*1j];r0=np.random.default_rng(77).random((size,size)).astype(np.float32)
 grain=.5+.5*np.sin(x*915+y*41)*np.cos(y*2190-x*31)
 big=np.sin(x*17+y*23+.7*np.cos(y*29))*np.cos(y*13+x*12)+.43*np.sin(107*x+211*y)
 speck=np.maximum(0,(r0-.951)*16.4)
 edge=np.exp(-np.minimum(np.minimum(x,1-x),np.minimum(y,1-y))/.019)
 if metal:
  k=.86+.102*big+.076*grain+.05*r0+.48*edge+.24*speck
  c=np.array([.274,.294,.307])
 else:
  k=.69+.12*big+.095*grain+.11*r0+.36*edge+.16*speck
  c=np.array([.105,.050,.033])
 if 'Stencil' in name:
  b=(x>.74)&(x<.815)&(y>.06)&(y<.93)
  s=(np.abs(y-(.41+.48*(x-.3)))<.025)|(np.abs(y-(.56+.48*(x-.3)))<.025)
  s&=(x>.29)&(x<.56)
  c0=np.where(b[:,:,None],np.array([.45,.143,.014]),c)
  c0=np.where(s[:,:,None],np.array([.64,.58,.46]),c0)
  c0*=np.where(((b|s)&(r0<.04))[:,:,None],.39,1)
  rgb=c0*k[:,:,None]
 else:rgb=c*k[:,:,None]
 rgb=np.clip(rgb,0,1)
 px=np.concatenate([rgb,np.ones((size,size,1))],axis=2).astype(np.float32)
 im0=bpy.data.images.new(name,size,size,alpha=True);im0.pixels.foreach_set(px.ravel());im0.filepath_raw=str(p);im0.file_format='PNG';im0.save()
 return p
pad=material('F77 | heat crazed brown welding hide',(.090,.039,.020),.75,tex=baked_texture('F77_crazed_welding_hide'))
pad['human_twosided']=True
tape=material('F77 | oiled brass leather binding',(.19,.109,.042),.58,.22)
tape['human_twosided']=True
slate=material('F77 | gunmetal brushed prosthetic alloy',(.31,.33,.365),.48,.78,tex=baked_texture('F77_swarf_and_wear',True))
stencil=material('F77 | used forearm housing with shift marks',(.34,.36,.38),.53,.71,tex=baked_texture('F77_Stencil_Orange77',True))
seal=material('F77 | exposed synthetic flex-web',(.035,.039,.042),.64,.18)
black=material('F77 | hardened black oxide fasteners',(.051,.061,.071),.46,.82)
def cape(u,t,offset):
 # Trace an oval section over the RIGHT shoulder. Vary depth with hang on breast and back.
 ang=(t-.50)*4.48; vert=math.cos(ang);fore=math.sin(ang)
 x=-(.081+.153*u+.013*math.sin(ang)**2)
 base=Vector((x,-.018,1.411+.042*(1-u)))
 ray=Vector((-.058*u,fore,vert)).normalized()
 hit,n,_,_=target.ray_cast(base+ray*.35,-ray,.65)
 if hit is None or (hit-base).length>.23:hit=base+ray*.125
 return hit+ray*offset
grid('F77_11 | close-fit shoulder yoke',lambda u,t:cape(u,t,.005+.0015*math.sin(t*7*math.pi)),pad)
for a in [.019,.959]:
 grid('F77_12 | reinforced leather seam %.3f'%a,lambda u,t,a=a:cape(a+.022*u,t,.0067+.0005*math.sin(u*math.pi)),tape,2,27)
# One bias-cut cargo pocket and two integrated knee patches. Rounded seam follows cloth precisely.
stitch=material('F77 | worn canvas pocket edges',(.131,.072,.036),.81,tex=baked_texture('F77_torn_canvas'))
stitch['human_twosided']=True
def leg(u,t,sid,z0,z1,a0,a1,hi):
 q=(t-.5)*2;w=(u-.5)*2;rounded=.74+.26*(1-q**6)
 th=lerp(a0,a1,.5+.5*w*rounded);zz=lerp(z0,z1,t)
 start=Vector(shape((sid*lerp(.187,.141,smooth(.47,.91,zz)),-.021,zz)))
 ray=Vector((sid*math.sin(th),-math.cos(th),0))
 hit,_,_,_=target.ray_cast(start+ray*.22,-ray,.29)
 if hit is None:hit=start+ray*.065
 rim=(math.sin(u*math.pi)*math.sin(t*math.pi))**.45
 return hit+ray*(.00085+hi*rim)
grid('F77_13 | bellows thigh pocket with falling seam',lambda u,t:leg(u,t,1,.554,.749,.51,1.52,.012),stitch,15,20,True)
grid('F77_14 | rounded double-sewn pocket flap',lambda u,t:leg(u,.81+.19*t,1,.554,.749,.46,1.58,.015),pad,14,7,True)
for sid in (-1,1):
 grid('F77_14 | bias-cut knee panel %d'%sid,lambda u,t,sid=sid:leg(u,t,sid,.400,.554,-.64,.72,.0031),stitch,16,14,sid>0)

# The left retained silhouette becomes a functional above-wrist replacement, from the rolled sleeve to tips:
# all anatomical vertices and smooth skin weights are preserved, but the left arm is metallic rather than skin.
mi=len(body.data.materials);body.data.materials.append(seal);body.data.materials.append(slate)
for p in body.data.polygons:
 cen=sum((Vector(v[i]) for i in p.vertices),Vector((0,0,0)))/len(p.vertices)
 tx=fore_t(cen)
 if cen.x>.314 and tx>.055:
  p.material_index=mi if .93<tx<1.014 or 1.47<tx<1.54 else mi+1
# Surface fits use the deformed character wrist and elbow rather than generic widget radii.
E=Vector(shape(LE));H=Vector(shape(LH));delta=H-E;axis=delta.normalized()
fx=(Vector((0,-1,0))-axis*axis.dot(Vector((0,-1,0)))).normalized();fy=axis.cross(fx).normalized()
def section(center,ang,R=.14):
 ray=fx*math.cos(ang)+fy*math.sin(ang)
 hit,_,_,_=btree.ray_cast(center+ray*R,-ray,R*1.25)
 if hit and (hit-center).length<.124:return hit,ray
 return center+ray*.026,ray
def panel(n,ang0,ang1,t0,t1,mat,offset,scaleoff=0,nu=16,nv=12):
 def at(u,t):
  h=E+delta*lerp(t0,t1,t);ang=lerp(ang0,ang1,u)+(t-.5)*scaleoff
  # The pinched corners reduce squared plate silhouettes.
  ang+=((1-u)-u)*.10*math.cos(t*math.pi)**8
  hit,nr=section(h,ang)
  return hit+nr*(offset+.002*math.sin(u*math.pi)*math.sin(t*math.pi))
 return grid(n,at,mat,nu,nv,True)
panel('F77_15 | socket fabric rolled cuff',-math.pi,math.pi,.015,.087,pad,.008,nu=32,nv=6)
panel('F77_16 | actuator housing / marked shell',-1.11,1.22,.12,.87,stencil,.0094,.18,nu=24,nv=15)
panel('F77_17 | brushed outer dorsal cover',1.50,3.8,.14,.82,slate,.0071,.085,nu=18,nv=12)
panel('F77_18 | inner tendon protection',-2.27,-1.23,.20,.82,black,.0061,nu=8,nv=10)
for j in range(3):
 t0=.885+j*.033
 panel('F77_19 | sealed wrist coupling %d'%j,-math.pi,math.pi,t0,t0+.015,black if j==1 else slate,.005,nu=28,nv=3)
panel('F77_20 | narrow power-state inlay',-.91,-.76,.34,.54,teal,.0108,nu=3,nv=7)
# Use the actual phalanx landmarks and mesh ray-casts for the knuckles/flex sections; no overlaid spheres.
def fingers(index):
 def J(i):return Vector(shape(land['joint_centers'][f'l-finger-{index}-{i}']))
 d=(J(3)-J(1)).normalized()
 a=(fx-d*fx.dot(d)).normalized();b=d.cross(a).normalized()
 for k in (1,2,3):
  C=J(k)
  def surf(u,t):
   cen=C+d*((t-.5)*.006)
   th=lerp(-1.28,1.31,u);r=a*math.cos(th)+b*math.sin(th)
   hit,_,_,_=btree.ray_cast(cen+r*.020,-r,.024)
   if hit is None:hit=cen+r*.005
   return hit+r*.0018
  ob=grid('F77_21 | articulating knuckle %d-%d'%(index,k),surf,black if k!=1 else graphite,7,3,True)
  ob['human_bone']='LeftHand'
for index in range(1,6):fingers(index)



# Flat load-bearing webbing follows the front and back, clipped with an off-axis nickel cam buckle.
web=material('F77 | heat faded industrial webbing',(.06,.069,.061),.85,tex=baked_texture('F77_cross_chest_harness'))
web['human_twosided']=True
def webpath(u,t,side=-1,off=.006):
 x=lerp(.137,-.151,t)+.020*math.sin(math.pi*t)
 z=lerp(1.055,1.535,t)
 vs=Vector((x+(u-.5)*.043,side*.08,z+(u-.5)*.024))
 ray=Vector((0,side,0))
 hit,_,_,_=target.ray_cast(vs+ray*.21,-ray,.45)
 if hit is None:hit=vs+ray*.04
 return hit+ray*(off+.0025*math.sin(math.pi*u))
for side in [-1,1]:
 grid('F77_22 | diagonal anchored harness %d'%side,lambda u,t,side=side:webpath(u,t,side,.010 if side<0 else .0065),web,8,33,side<0)
 for idx in (0,1):
  grid('F77_23 | rubbed harness stitch %d-%d'%(side,idx),lambda u,t,side=side,idx=idx:webpath(.017+idx*.93+u*.026,t,side,.0115 if side<0 else .008),tape,2,28,side<0)
grid('F77_24 | low-profile waist anchor',lambda u,t:webpath(u,.186+.056*t,-1,.014),black,9,8,True)
grid('F77_25 | nickel waist cam edge',lambda u,t:webpath(.07+.86*u,.19+.013*t,-1,.015),steel,8,3,True)
brushed=material('F77 | burnished unpainted bead edge',(.473,.437,.386),.39,.83)
panel('F77_26 | worn exposed bevel on forearm',1.045,1.11,.20,.81,brushed,.01125,.18,nu=4,nv=10)


