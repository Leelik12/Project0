"""Generate compact Hunter HND2 supplemental phalanx skin, without touching HUM1 Body. Blender 5 Python.
Usage: blender --background ArtSource/HumanCast/Hunter/MOTH_Human.blend --python Tools/CharacterArt/BuildHunterGrip.py -- <project-root> <output>."""
import bpy,sys,re,struct,json,math,collections
from pathlib import Path
from mathutils import Vector,kdtree
D,output=map(Path,sys.argv[sys.argv.index('--')+1:])
S=D/'ArtSource/HumanCast/Shared'
basefile=D/'Assets/_Project/Resources/StreetHumans/Hunter/Body.bytes'
raw=basefile.read_bytes()
assert raw[:4]==b'HUM1'
h=struct.unpack_from('<I',raw,4)[0]
hdr=json.loads(raw[8:8+h]);assert hdr['version']==1 and len(hdr['joints'])==17
names=[j['name'] for j in hdr['joints']]
hm=json.loads((S/'hm08_landmarks.json').read_text('utf-8'));meta=json.loads((S/'cc0_rig.mixamo_unity.json').read_text('utf-8'))
W=json.loads((S/'cc0_weights.mixamo_unity.json').read_text('utf-8'))['weights']
idx=hm['hm08_body_obj_zero_based_to_source_index']
rid={v:i for i,v in enumerate(idx)}
base=[Vector(tuple(map(float,l.split()[1:4]))) for l in (S/'hm08_body.obj').read_text().splitlines() if l.startswith('v ')]
sc=next(x for x in bpy.data.scenes if x.get('human_export_collection'))
coll=bpy.data.collections[sc['human_export_collection']]
body=next(o for o in coll.all_objects if o.type=='MESH' and o.name.startswith('03 | human skin'))
attr=body.data.attributes['hm08_source_id']
sx=sc.get('human_scale_xyz',[1.,1.,1.])
actual=[Vector([v[i]*sx[i] for i in range(3)]) for v in base]
visible=[]
for v in body.data.vertices:
    s=attr.data[v.index].value
    if s in rid:
        i=rid[s]
        actual[i]=body.matrix_world@v.co; visible.append(i)
assert len(idx)==len(base)==len(actual)==13380 and len(visible)>2000
src=kdtree.KDTree(len(base));dst=kdtree.KDTree(len(visible))
for i,a in enumerate(base):src.insert(a,i)
for i in visible:dst.insert(actual[i],i)
src.balance();dst.balance()
def scaled(v):return Vector([v[i]*sx[i] for i in range(3)])
def lift(v):
 candidates=src.find_n(v,8)
 ww=[1/(d+.002)**2 for _,i,d in candidates];den=sum(ww)
 return scaled(v)+sum(((actual[i]-scaled(base[i]))*(w/den) for (_,i,_),w in zip(candidates,ww)),Vector())
def unity(v): return [-v[0],v[2],-v[1]]
stage=['Proximal','Intermediate','Distal']
fingers=['Thumb','Index','Middle','Ring','Little']
source=[collections.defaultdict(float) for a in actual]
j=[]
source_joint_for_id={}
for side in ('Left','Right'):
 for f in fingers:
  for k in range(3):
   name=side+f+stage[k]
   srcName='mixamorig:'+side+'Hand'+('Pinky' if f=='Little' else f)+str(k+1)
   rec=meta[srcName]
   id=17+len(j)
   source_joint_for_id[id]=rec
   assert id<47
   def p(part):return lift(Vector(hm['joint_centers'][rec[part]['cube_name'].removeprefix('joint-')]))
   start,end=p('head'),p('tail')
   assert .005 < (start-end).length < .080,(name,start,end)
   j.append(dict(name=name,start=unity(start),end=unity(end)))
   for index,w in W[srcName]:
    if index in rid:source[rid[index]][id]+=w
 for index,w in W['mixamorig:'+side+'Hand']:
  if index in rid:source[rid[index]][names.index(side+'Hand')]+=w

vc=struct.unpack_from('<I',raw,8+h)[0];rows=12+h
patches=bytearray();patched=0;counts=collections.Counter();max_near=0.;folds=0
def quantize_part(weights,budget):
 parts=[[k,w*budget] for k,w in weights if w>0];ss=sum(t for _,t in parts)
 if not parts or ss<=0:return {}
 q=[[k,t*budget/ss] for k,t in parts]
 r={k:int(w) for k,w in q}
 for k,_ in sorted(q,key=lambda p:(-(p[1]-r[p[0]]),p[0]))[:budget-sum(r.values())]:r[k]+=1
 return {k:x for k,x in r.items() if x}
hand_ids=[names.index('LeftHand'),names.index('RightHand')]
for i in range(vc):
 v=struct.unpack_from('<8f8B',raw,rows+40*i)
 weights={k:w for k,w in zip(v[8:12],v[12:16]) if w}
 hands=[k for k in hand_ids if weights.get(k,0)>=4]
 if len(hands)!=1:continue
 b=hands[0];co=Vector((-v[0],-v[2],v[1]))
 _,vi,dist=dst.find(co)
 if dist>.00016:continue # untouched clothing/props; only original skin correspondence
 prefix='Left' if b==hand_ids[0] else 'Right'
 available={k:w for k,w in source[vi].items() if k==b or (k>=17 and j[k-17]['name'].startswith(prefix))}
 if sum(w for k,w in available.items() if k>=17)<.010:continue
 budget=weights.pop(b)
 # Keep other legacy joints EXACT. Redistribution can only spend the original palm-byte budget.
 partial=quantize_part(sorted(available.items(),key=lambda p:(-p[1],p[0]))[:4-len(weights)],budget)
 if not partial or not any(k>=17 for k in partial):continue
 assert sum(partial.values())==budget
 weights.update(partial)
 rec=sorted(weights.items(),key=lambda p:(-p[1],p[0]));rec+= [(0,0)]*(4-len(rec))
 assert sum(w for k,w in rec)==255
 patches+=struct.pack('<I8B',i,*[k for k,w in rec],*[w for k,w in rec])
 counts.update(k for k,w in partial.items() if k>=17 and w>0)
 max_near=max(max_near,dist)
 patched+=1
 folds+=len(partial)
assert patched>1000 and len(counts)==30 and min(counts.values())>18,(patched,counts)
fingerprint=2166136261
for b in raw:fingerprint=((fingerprint^b)*16777619)&0xffffffff
newhdr=json.dumps(dict(version=2,joints=j),separators=(',',':'),ensure_ascii=True).encode()
output.write_bytes(b'HND2'+struct.pack('<III',len(raw),fingerprint,len(newhdr))+newhdr+struct.pack('<I',patched)+patches)
print('HND2',{'base':len(raw),'fnv32':hex(fingerprint),'vertices':vc,'patches':patched,'weights':folds,'joints':len(counts),'dist':max_near,'bytes':output.stat().st_size})
print('FINGER_COVERAGE',dict(sorted((j[k-17]['name'],v) for k,v in counts.items())))


