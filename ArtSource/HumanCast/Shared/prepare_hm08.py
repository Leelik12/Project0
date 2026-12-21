import pathlib, json, statistics, collections
p=pathlib.Path(__file__).resolve().parent
src=p/'hm08_source.obj'
verts=[];uv=[];groups=collections.defaultdict(list); g=None
for line in src.read_text(encoding='utf-8').splitlines():
    l=line.split()
    if not l or l[0]=='#': continue
    if l[0]=='v': verts.append(tuple(map(float,l[1:4])))
    elif l[0]=='vt': uv.append(tuple(map(float,l[1:3])))
    elif l[0]=='g': g=l[1]
    elif l[0]=='f': groups[g].append([tuple(int(v)-1 for v in x.split('/')[:2] if v) for x in l[1:]])
ids=sorted({v[0] for f in groups['body'] for v in f})
def bounds(v):
    return [[min(p[i] for p in v),max(p[i] for p in v)] for i in range(3)]
b=bounds([verts[i] for i in ids]); scale=1.76/(b[1][1]-b[1][0])
def xf(v): return (v[0]*scale,-v[2]*scale,(v[1]-b[1][0])*scale)
def export(group,file,objname):
    ff=[f for g in group for f in groups[g]]
    used=sorted({i[0] for f in ff for i in f}); r={i:k+1 for k,i in enumerate(used)}
    u=sorted({i[1] for f in ff for i in f if len(i)>1});ur={i:k+1 for k,i in enumerate(u)}
    with (p/file).open('w',encoding='utf-8',newline='\n') as of:
        of.write('# Derived from MakeHuman hm08 base, CC0. Blender native coordinates +Z up, -Y front; import with forward_axis=Y, up_axis=Z.\n')
        of.write('o '+objname+'\n')
        for i in used: of.write('v %.6f %.6f %.6f\n'%xf(verts[i]))
        for i in u: of.write('vt %.6f %.6f\n'%uv[i])
        of.write('s 1\n')
        for f in ff: of.write('f '+' '.join(str(r[i[0]])+('/'+str(ur[i[1]]) if len(i)>1 else '') for i in f)+'\n')
    return used
export(['body'],'hm08_body.obj','Human_Skin')
joint={}
for g,ff in groups.items():
    if g.startswith('joint-'):
        ii={x[0] for f in ff for x in f}
        joint[g[6:]]=[round(n,5) for n in xf(tuple(statistics.mean(verts[j][i] for j in ii) for i in range(3)))]
(p/'hm08_landmarks.json').write_text(json.dumps({'system':'Z up, -Y faces camera, 1 Blender unit = 1 metre','source_transform':{'scale':scale,'source_floor_y':b[1][0]},'bounds':bounds([xf(verts[i]) for i in ids]),'joint_centers':joint,'hm08_body_obj_zero_based_to_source_index':ids},indent=1))
print('BODY',len(ids),len(groups['body']),b,scale)
print('JOINTS', {k:v for k,v in joint.items() if any(s in k for s in ['eye','pelvis','wrist','knee','ankle','shoulder','elbow','neck','head'])})
print('HELPERS',[(g,len(ff)) for g,ff in groups.items() if not g.startswith('joint')][:70])

