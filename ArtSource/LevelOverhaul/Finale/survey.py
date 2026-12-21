"""Read-only approximation of scene placement from authored Unity YAML; no NavMesh queries."""
import re,sys,math
from pathlib import Path
src=Path(__file__).resolve().parents[3]/'Assets/_Project/Scenes'
ids=lambda s,k:(lambda v:int(v[1]) if v else 0)(re.search('(?m)^  +'+k+r': \{fileID: (-?\d+)',s))
def vec(s,k,default=(0,0,0)):
 m=re.search('(?m)^  '+k+r': \{([^}]+)',s)
 return tuple(float(x) for x in re.findall(r'\w: ([^,}]+)',m[1])) if m else default
def qmul(a,b):
 x,y,z,w=a;X,Y,Z,W=b
 return (w*X+x*W+y*Z-z*Y,w*Y+y*W+z*X-x*Z,w*Z+z*W+x*Y-y*X,w*W-x*X-y*Y-z*Z)
def rot(q,v):
 a=qmul(q,(*v,0));return qmul(a,(-q[0],-q[1],-q[2],q[3]))[:3]
def scan(file):
 s=(src/(file+'.unity')).read_text('utf-8-sig'); blocks=re.split(r'(?m)^--- !u!(\d+) &(-?\d+)(?: stripped)?\r?\n',s)[1:]; names={};trans={};pref={};nr={};pr={}
 for typ,id,o in zip(blocks[::3],blocks[1::3],blocks[2::3]):
  typ=int(typ);id=int(id)
  if typ==1:
   m=re.search(r'(?m)^  m_Name: (.*)$',o)
   if m:names[id]=m[1]
  if typ==4:
   if not 'm_LocalPosition:' in o:
    i=ids(o,'m_PrefabInstance')
    if i:pr[id]=i
   else:trans[id]=(ids(o,'m_Father'),vec(o,'m_LocalPosition'),vec(o,'m_LocalRotation',(0,0,0,1)),vec(o,'m_LocalScale',(1,1,1)));nr[id]=ids(o,'m_GameObject')
  if typ==1001:
   props=re.findall(r'propertyPath: (.+?)\n      value: *(.*?)\n',o);prop=dict(props)
   def f(k,t,d):return tuple(float(prop.get(k+'.'+a,d[i]) or d[i]) for i,a in enumerate(t))
   pref[id]=(ids(o,'m_TransformParent'),f('m_LocalPosition','xyz',(0,0,0)),f('m_LocalRotation','xyzw',(0,0,0,1)),f('m_LocalScale','xyz',(1,1,1)),prop.get('m_Name','(prefab)'))
 for k,idx in pr.items():
  if idx in pref:trans[k]=pref[idx][:4]
 def world(i,item,count=0):
  par,p,q,s=item[:4]
  if par in trans and count<25:
   pp,qq,ss=world(par,trans[par],count+1);p=tuple(a+b for a,b in zip(pp,rot(qq,tuple(a*b for a,b in zip(ss,p)))));q=qmul(qq,q);s=tuple(a*b for a,b in zip(ss,s))
  return p,q,s
 records=[]
 for i,rec in list(pref.items())+[(k,(*v,names.get(nr.get(k,0),''))) for k,v in trans.items() if k not in pr]:
  if not rec[4]:continue
  p,q,s=world(i,rec);records.append((rec[4],p,i,s))
 return records
if __name__=='__main__':
 rr=scan(sys.argv[1]);q=sys.argv[2]; near=None if len(sys.argv)<5 else float(sys.argv[3]),None if len(sys.argv)<5 else float(sys.argv[4])
 for n,p,i,s in rr:
  if re.search(q,n,re.I) and (near[0] is None or math.dist((p[0],p[2]),near)<float(sys.argv[5])):
   print('%-50s %9d   (%.2f,%.2f,%.2f)  scale (%.1f,%.1f,%.1f)'%(n,i,*p,*s))

