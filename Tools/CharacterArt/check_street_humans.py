"""Read-only validation of packaged Blender output. Run from Project0: python Tools/CharacterArt/check_street_humans.py."""
import argparse,struct,json,math
from pathlib import Path
from statistics import median
def check(root,role):
    f=root/role/'Body.bytes'; buf=f.read_bytes();assert buf[:4]==b'HUM1',f
    pos=4
    def u32():
        nonlocal pos
        i=struct.unpack_from('<I',buf,pos)[0];pos+=4;return i
    h=u32();j=json.loads(buf[pos:pos+h]);pos+=h
    assert j['version']==1 and len(j['joints'])==17 and len({b['name'] for b in j['joints']})==17
    for b in j['joints']:assert math.dist(b['start'],b['end'])>.006,b['name']
    mats=j['slots'];ids={v for m in mats for v in [m.get(k) for k in ('albedo','mask','normal','emission')] if v}
    for v in ids:
        matches=list((root/'Maps').glob(v+'.*'));assert len([p for p in matches if p.suffix!='.meta'])==1,(v,role)
        assert any(p.name.endswith('.meta') for p in matches),v
    for s in mats:
        if s['alpha'] and s['albedo']:
            p=next((root/'Maps').glob(s['albedo']+'.*.meta'));md=p.read_text('utf-8')
            assert 'alphaUsage: 1' in md,('Alpha discarded',s['name'])
            if s['alpha']==1:assert 'mipMapsPreserveCoverage: 1' in md,('Alpha coverage lost in mips',s['name'])
    n=u32();points=[];normals=[];counts=[0]*17;blend=0
    for i in range(n):
        entry=struct.unpack_from('<8f8B',buf,pos);pos+=40
        assert all(math.isfinite(x) for x in entry[:8]),i
        pt=entry[:3];no=entry[3:6];bi=entry[8:12];wei=entry[12:]
        points.append(pt);normals.append(no);assert all(k<17 for k in bi) and sum(wei)==255 and sorted(wei,reverse=True)==list(wei),i
        assert .98<sum(t*t for t in no)<1.02,(i,no)
        blend+=wei[1]>0
        for b,w in zip(bi,wei): counts[b]+=w>0
    assert blend>n*.05,(role,blend,n)
    for k,num in enumerate(counts):assert num>3,(role,j['joints'][k]['name'],num)
    tri=0;bad=0;checked=0;positive=[]
    for m in mats:
        k=u32();assert k>=3 and k%3==0,(role,m['name'],k)
        idx=struct.unpack_from('<%dI'%k,buf,pos);pos+=k*4
        assert max(idx)<n;tri+=k//3
        for i in range(0,k,3):
            a,b,c=idx[i:i+3];pa,pb,pc=points[a],points[b],points[c]
            x,y,z=[pb[j]-pa[j] for j in range(3)];u,v,w=[pc[j]-pa[j] for j in range(3)]
            cross=(y*w-z*v,z*u-x*w,x*v-y*u);area=math.sqrt(sum(t*t for t in cross))
            if area<1e-12:continue
            val=sum(cross[j]*(normals[a][j]+normals[b][j]+normals[c][j]) for j in range(3))/(3*area)
            bad+=val<-.01;checked+=1;positive.append(val)
    assert pos==len(buf) and bad/max(checked,1)<.05,(role,pos,len(buf),bad,checked)
    bbox=[[round(min(p[q] for p in points),3),round(max(p[q] for p in points),3)] for q in range(3)]
    assert 1.4<bbox[1][1]-bbox[1][0]<2.3,bbox
    return dict(role=role,n=n,triangles=tri,slots=len(mats),maps=len(ids),blended=blend,bounds=bbox,winding_valid_pct=round(100-100*bad/checked,3),median_normal_agreement=round(median(positive),4))
if __name__=='__main__':
    a=argparse.ArgumentParser();a.add_argument('roles',nargs='*',default=['Runner','Hunter','Heavy'])
    for r in a.parse_args().roles:print(json.dumps(check(Path(__file__).resolve().parents[2]/'Assets/_Project/Resources/StreetHumans',r)))
