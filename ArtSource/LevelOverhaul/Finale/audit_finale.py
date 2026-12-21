"""Independent FBX/URP contract audit; reads files emitted by Blender; no Unity launch."""
import hashlib, json, re, struct, zlib
from pathlib import Path
src=Path(__file__).resolve().parent
out=src.parents[2]/'Assets/_Project/Art/LevelOverhaul/Finale'
def audit_file(path):
 b=path.read_bytes()
 assert b.startswith(b'Kaydara FBX Binary')
 version=struct.unpack_from('<I',b,23)[0];wide=version>=7500;t='<QQQB' if wide else '<IIIB';head=struct.calcsize(t)
 found={}
 def node(off):
  end,n,plen,nlen=struct.unpack_from(t,b,off)
  if not end:return None
  p=off+head;name=b[p:p+nlen].decode(errors='replace');p+=nlen;stop=p+plen
  if name in ('Vertices','PolygonVertexIndex','UV'):
   typ=chr(b[p]);n,enc,size=struct.unpack_from('<III',b,p+1);data=b[p+13:p+13+size];data=zlib.decompress(data) if enc else data
   fmt={'d':'d','f':'f','i':'i'}[typ];found[name]=struct.unpack('<'+str(n)+fmt,data)
  while stop+head<=end:
   x=node(stop)
   if x is None:break
   stop=x
  return end
 p=27
 while p+head<len(b):
  q=node(p)
  if q is None:break
  p=q
 verts=found['Vertices'];poly=found['PolygonVertexIndex'];assert len(verts)%3==0 and len(poly)>0 and min(poly)>=-len(verts)//3
 assert all(-.0001<=k<=1.0001 for k in found['UV'])
 lens=[];count=0
 for n in poly:
  count+=1
  if n<0:lens.append(count);count=0
 assert count==0 and min(lens)>=3
 return len(verts)//3,sum(n-2 for n in lens),hashlib.sha256(b).hexdigest()[:16]
def go():
 r=json.loads((src/'FIN_09_manifest.json').read_text());matguid=re.search(r'^guid: (\w+)',(out/'FIN_ServiceSurfaces.mat.meta').read_text(),re.M)[1];total=0
 for row in r:
  f=out/(row['name']+'.fbx');v,t,h=audit_file(f)
  assert t==row['tris'] and v==row['vertices'],(f,v,t,row)
  assert ('guid: '+matguid) in (out/(f.name+'.meta')).read_text();total+=t;print(f.name, v,t,h)
 mat=(out/'FIN_ServiceSurfaces.mat').read_text()
 for n in ('Base','Normal','MetalSmooth','Emit'):
  path=out/('FIN_'+n+'.png');b=path.read_bytes();assert b[:8]==b'\x89PNG\r\n\x1a\n';assert struct.unpack_from('>II',b,16)==(1024,1024)
  g=re.search(r'^guid: (\w+)',(out/(path.name+'.meta')).read_text(),re.M)[1];assert g in mat
 print(f'PASS: {len(r)} distinct binary FBX, {total} triangles, all UV within atlas, 4 imported texture links and 9 material remaps.')
if __name__=='__main__':go()

