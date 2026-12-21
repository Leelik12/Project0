import pathlib,json,collections
p=pathlib.Path(__file__).parent
d=json.loads((p/'cc0_weights.mixamo_unity.json').read_text())
s=json.loads((p/'hm08_landmarks.json').read_text())
ids=s['hm08_body_obj_zero_based_to_source_index']
r={v:k for k,v in enumerate(ids)}
out=[collections.defaultdict(float) for i in ids]
def mapped(n):
    n=n.split(':')[-1]
    if n in ('Root','Hips') or 'Buttock' in n: return 'Hips'
    if n in ('Spine','Spine1'): return 'Spine'
    if n=='Spine2' or 'Breast' in n or 'Shoulder' in n: return 'Chest'
    if n=='Neck': return 'Neck'
    if n in ('Head','Jaw') or 'Eye' in n or 'Orbicularis' in n: return 'Head'
    side='Left' if n.startswith('Left') else 'Right'; suffix=n[len(side):]
    if suffix.startswith('Hand'): return side+'Hand'
    suffix={'Arm':'UpperArm','ForeArm':'LowerArm','UpLeg':'UpperLeg','Leg':'LowerLeg','Foot':'Foot','ToeBase':'Foot'}[suffix]
    return side+suffix
for n,items in d['weights'].items():
    g=mapped(n)
    for vertex,w in items:
        if vertex in r: out[r[vertex]][g]+=w
unassigned=[i for i,e in enumerate(out) if not e]
assert not unassigned,unassigned
allbones=sorted(set(k for e in out for k in e)); assert len(allbones)==17,allbones
max_dropped=0
converted=[]
for weights in out:
    ranked=sorted(weights.items(),key=lambda x:-x[1])
    max_dropped=max(max_dropped,sum(v for _,v in ranked[4:]))
    top=ranked[:4]; tot=sum(w for _,w in top)
    row={n:round(w/tot,6) for n,w in top}
    row[top[0][0]]=round(row[top[0][0]]+1-sum(row.values()),6)
    converted.append(row)
(p/'hm08_weights17.json').write_text(json.dumps({'format':'weights indexed by 0-based vertex index in hm08_body.obj; native Blender forward=Y up=Z; up to four groups; values normalized','source':'MakeHuman MPFB2 official weights.mixamo_unity.json CC0; remapped 17 bones','bones':allbones,'vertices':converted},separators=(',',':')))
print(len(converted), allbones, 'unweighted',len(unassigned),'maxWeightDroppedBeforeRenormalization',max_dropped)

