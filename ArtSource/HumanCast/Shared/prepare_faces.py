import pathlib,json,urllib.request,concurrent.futures,collections,math
p=pathlib.Path(__file__).parent
try: s=json.loads((p/'hm08_landmarks.json').read_text())
except FileNotFoundError: raise SystemExit('Run prepare_hm08.py first')
idx={j:i for i,j in enumerate(s['hm08_body_obj_zero_based_to_source_index'])};scale=s['source_transform']['scale']
def ck(key,coef): return {f'cheek/{side}-cheek-{key}':coef for side in ('l','r')}
mix={
 'MOTH':{'chin/chin-width-decr':.52,'chin/chin-prominent-incr':.48,'nose/nose-curve-convex':.67,'nose/nose-point-down':.35,'nose/nose-hump-incr':.48,'mouth/mouth-scale-horiz-decr':.3,**ck('volume-decr',.63),**ck('bones-incr',.48)},
 'FOUNDRY':{'chin/chin-width-incr':.8,'chin/chin-bones-incr':.50,'chin/chin-cleft-incr':.6,'nose/nose-compression-compress':.35,'nose/nose-nostrils-width-incr':.60,'nose/nose-point-width-incr':.45,'mouth/mouth-scale-horiz-incr':.48,**ck('volume-incr',.35)},
 'RUNNER':{'chin/chin-width-decr':.32,'chin/chin-height-decr':.28,'nose/nose-curve-concave':.38,'nose/nose-point-up':.27,'mouth/mouth-upperlip-volume-incr':.42,'mouth/mouth-lowerlip-volume-incr':.32,**ck('bones-incr',.54)},
 'OPERATOR':{'chin/chin-height-incr':.32,'chin/chin-width-incr':.25,'nose/nose-greek-incr':.55,'nose/nose-flaring-incr':.23,'mouth/mouth-lowerlip-volume-decr':.40,'mouth/mouth-scale-horiz-incr':.26,**ck('volume-decr',.20)}}
url='https://raw.githubusercontent.com/makehumancommunity/makehuman/master/makehuman/data/targets/'
def target(q):
    data=urllib.request.urlopen(url+q+'.target',timeout=18).read().decode('utf-8-sig')
    entries=[]
    for line in data.splitlines():
        bits=line.strip().split()
        if len(bits)<4 or not bits[0].isdigit(): continue
        j=int(bits[0]);x,y,z=map(float,bits[1:4])
        if j in idx: entries.append((idx[j],(x*scale,-z*scale,y*scale)))
    if not entries: raise RuntimeError(q)
    return q,entries
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex: basis=dict(ex.map(target,sorted({q for mix0 in mix.values() for q in mix0})))
registered={}
for role,form in mix.items():
    disp=collections.defaultdict(lambda:[0.,0.,0.])
    for q,c in form.items():
        for j,vec in basis[q]:
            for k,v in enumerate(vec):disp[j][k]+=c*v
    data=[[j]+[round(delta,6) for delta in vec] for j,vec in sorted(disp.items()) if sum(v*v for v in vec)>.00000001]
    registered[role]=data
    print(role,len(data),'changed vertices; maximum displacement mm',round(max(math.dist([0,0,0],row[1:]) for row in data)*1000,1))
(p/'hm08_faces.json').write_text(json.dumps({'license':'CC0 1.0; original MakeHuman Community morph targets','source':url,'mixes':mix,'format':'for index,dx,dy,dz in displacements[role]: skin.data.vertices[index].co += Vector((dx,dy,dz)); apply before personal transforms and clothing, no rescaling. Landmark eyes, hair and torso untouched.','displacements':registered},separators=(',',':')))

