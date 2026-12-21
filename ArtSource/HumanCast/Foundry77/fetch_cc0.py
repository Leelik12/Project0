from pathlib import Path
import urllib.request as q,io,zipfile,sys
url='https://files.makehumancommunity.org/asset_packs/skins02/skins02_cc0.zip'
class R(io.BufferedIOBase):
 def __init__(self):self.p=0;self.size=int(q.urlopen(q.Request(url,headers={"Range":"bytes=-1"}),timeout=12).headers["Content-Range"].split("/")[-1]);self.c={}
 def seekable(self):return True
 def tell(self):return self.p
 def seek(self,n,w=0):self.p=n+(self.p if w==1 else self.size if w==2 else 0);return self.p
 def read(self,n=-1):
  a=self.p;b=min(self.size,a+n) if n>=0 else self.size;self.p=b
  if b<=a:return b''
  r=q.urlopen(q.Request(url,headers={'Range':f'bytes={a}-{b-1}'}),timeout=30)
  if r.status!=206:raise RuntimeError('range ignored')
  return r.read()
z=zipfile.ZipFile(R())
keys=sys.argv[1:]
for f in z.infolist():
 if not any(k in f.filename for k in keys) or f.is_dir():continue
 print(f.filename,f.file_size,flush=True)
 if '--get' in keys and (f.filename.endswith(('.obj','.mhclo','.mhmat','.png','.target','.mhpxy'))):
  p=Path(__file__).parent/'Source'/Path(f.filename).name
  if not p.exists():p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(z.read(f))

