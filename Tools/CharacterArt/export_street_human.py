"""Blender 4/5. Run main(root, role, collection) after opening the ACTUAL authored scene.
Can also run headless: blender file.blend --background --python export_street_human.py -- ROOT ROLE COLLECTION [OVERRIDES].
No destructive edits to the artist's collection or source blend. Meshes, split normals, UVs,
PBR textures, and four joint weights are exported in a single chunked HUM1 renderer per role."""
from pathlib import Path
import bpy, json, sys, struct, hashlib, uuid, shutil, math, zlib, binascii
from collections import defaultdict
from mathutils import Vector, kdtree
import numpy as np
B = ('Hips','Spine','Chest','Neck','Head')+tuple(s+n for s in ('Left','Right') for n in ('UpperArm','LowerArm','Hand','UpperLeg','LowerLeg','Foot'))
def unity(v): return [-v[0],v[2],-v[1]]
def meta(dst, template):
    dst=Path(str(dst)+'.meta')
    if dst.exists(): return
    import re
    dst.write_text(re.sub(r'^guid: [0-9a-f]+$', 'guid: '+uuid.uuid4().hex,template.read_text('utf-8'),count=1,flags=re.M),'utf-8')
def norm_alias(n):
    n=n.split(':')[-1].lower().replace('_','').replace('.','').replace('-','')
    for s,suf in [('left','l'),('right','r')]:
        for token,target in [('arm','UpperArm'),('forearm','LowerArm'),('hand','Hand'),('upleg','UpperLeg'),('leg','LowerLeg'),('foot','Foot')]:
            if n==s+token: return s.capitalize()+target
    return next((b for b in B if b.lower()==n),None)
def quantize(weights):
    top=sorted(((i,w) for i,w in weights.items() if w>0),key=lambda p:-p[1])[:4]
    if not top:raise ValueError('Unweighted human vertex')
    total=sum(w for i,w in top);a=[255*w/total for _,w in top];q=[int(v) for v in a]
    for j in sorted(range(len(q)),key=lambda i:-(a[i]-q[i]))[:255-sum(q)]:q[j]+=1
    pairs=sorted(zip((i for i,w in top),q),key=lambda p:-p[1]);pairs.extend([(0,0)]*(4-len(pairs)))
    return tuple(i for i,w in pairs)+tuple(w for i,w in pairs)
def png(path,rgba): # array bottom-up as Blender pixels; no unwanted gamma change on linear surface channels
    h,w,_=rgba.shape
    def ck(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',binascii.crc32(t+d)&0xffffffff)
    rows=b''.join(b'\0'+v.tobytes() for v in rgba[::-1])
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>2I5B',w,h,8,6,0,0,0))+ck(b'IDAT',zlib.compress(rows,6))+ck(b'IEND',b''))
def main(root,role,collection,override_document=None):
    root=Path(root); shared=root/'ArtSource/HumanCast/Shared';res=root/'Assets/_Project/Resources'
    config={}
    if override_document:
        cfg_path=Path(override_document)
        if not cfg_path.is_absolute():cfg_path=root/cfg_path
        config=json.loads(cfg_path.read_text('utf-8'))
        if config.get('version')!=1 or config.get('role')!=role:raise ValueError('Override role or format mismatch')
    opacity_overrides=config.get('materialAlpha',{})
    overridden=set()
    if any(v not in (0,1,2) for v in opacity_overrides.values()):raise ValueError('Invalid alpha override')
    out=res/'StreetHumans'/role;maps=res/'StreetHumans'/'Maps'
    for d in (out.parent,out,maps): d.mkdir(parents=True,exist_ok=True);meta(d,res/'ChromeHunter.meta')
    tmpl=res/'ChromeHunter'; folder=bpy.data.collections.get(collection)
    if not folder:raise ValueError('Missing collection '+collection)
    # Owner scenes are sometimes stored as Blender libraries with an empty startup scene.
    owners=[s for s in bpy.data.scenes if s.collection==folder or folder in list(s.collection.children_recursive)]
    if not owners:raise ValueError('Export collection not linked to any authored scene')
    scene=next((s for s in owners if s.get('human_joint_source_object')),owners[0])
    if bpy.context.window:bpy.context.window.scene=scene
    bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
    objs=sorted((o for o in folder.all_objects if o.type=='MESH' and not o.hide_render),key=lambda o:o.name)
    if not objs:raise ValueError('Empty export collection')
    hm=json.loads((shared/'hm08_landmarks.json').read_text('utf-8'))
    wj=json.loads((shared/'hm08_weights17.json').read_text('utf-8'))
    W=[{B.index(k):v for k,v in row.items()} for row in wj['vertices']]
    base=[Vector(tuple(map(float,l.split()[1:4]))) for l in (shared/'hm08_body.obj').read_text('utf-8').splitlines() if l.startswith('v ')]
    bodyMap={v:i for i,v in enumerate(hm['hm08_body_obj_zero_based_to_source_index'])}
    if not len(base)==len(W)==len(bodyMap):raise ValueError('hm08 correspondence mismatch')
    origTree=kdtree.KDTree(len(base))
    for i,co in enumerate(base):origTree.insert(co,i)
    origTree.balance()
    scale=scene.get('human_scale_xyz',[1.,1.,1.]); mapBase=lambda co:Vector([co[j]*scale[j] for j in range(3)])
    actual=[mapBase(v) for v in base];body=bpy.data.objects.get(scene.get('human_joint_source_object',''))
    if body:
        if len(body.data.vertices)!=len(base):raise ValueError('human_joint_source_object is not the full indexed hm08 cage')
        actual=[body.matrix_world@v.co for v in body.data.vertices]
    def blend_offsets(v):
        if not body:return mapBase(v)
        nb=origTree.find_n(v,8);weights=[1/(d+.002)**2 for _,i,d in nb];sw=sum(weights)
        return mapBase(v)+sum(((actual[i]-mapBase(base[i]))*(w/sw) for (_,i,_),w in zip(nb,weights)),Vector((0,0,0)))
    tree=kdtree.KDTree(len(base))
    for i,co in enumerate(actual):tree.insert(co,i)
    tree.balance();J={k:blend_offsets(Vector(v)) for k,v in hm['joint_centers'].items()}
    bones=[('Hips','pelvis','spine-3'),('Spine','spine-3','spine-1'),('Chest','spine-1','neck'),('Neck','neck','head'),('Head','head','head-2')]
    for side,l in [('Left','l-'),('Right','r-')]:
        for suffix,a,b in [('UpperArm','shoulder','elbow'),('LowerArm','elbow','hand'),('Hand','hand','hand-2'),('UpperLeg','upper-leg','knee'),('LowerLeg','knee','ankle'),('Foot','ankle','foot-2')]:
            bones += [(side+suffix,l+a,l+b)]
    assert tuple(n for n,_,_ in bones)==B
    joints=[dict(name=n,start=unity(J[a]),end=unity(J[b])) for n,a,b in bones]
    if 'joints' in config:
        frozen=config['joints']
        if tuple(j['name'] for j in frozen)!=B or not all(
            len(j[k])==3 and all(math.isfinite(x) for x in j[k]) for j in frozen for k in ('start','end')):
            raise ValueError('Invalid frozen Unity rest anchors')
        joints=frozen
    def closest_weights(p):
        near=tree.find_n(p,4)
        if near[0][2]<1e-6:return W[near[0][1]]
        mix=defaultdict(float)
        for _,i,d in near:
            f=1/(d+.0008)**2
            for b,w in W[i].items():mix[b]+=w*f
        return mix
    # Global texture map pool deduplicated by actual payload + color space, not artist filenames.
    copied={};arrays={}; surfaces={}
    def pixels(im):
        if im not in arrays:
            w,h=im.size[:]; a=np.empty(w*h*4,dtype=np.float32);im.pixels.foreach_get(a);arrays[im]=a.reshape(h,w,4)
        return arrays[im]
    def resized(a,w,h):return a if a.shape[:2]==(h,w) else a[np.arange(h)*a.shape[0]//h][:,np.arange(w)*a.shape[1]//w]
    def imagefile(im,kind):
        if im is None:return ''
        cache=(im,kind)
        if cache in copied:return copied[cache]
        src=Path(bpy.path.abspath(im.filepath,library=im.library))
        raw=im.packed_file.data if im.packed_file else src.read_bytes() if src.is_file() else None
        if raw and raw.startswith(b'\x89PNG'):ext='png'
        elif raw and raw.startswith(b'\xff\xd8\xff'):ext='jpg'
        elif raw and src.suffix.lower() in ('.tga','.tif','.tiff','.exr'):ext=src.suffix.lower()[1:]
        else:
            a=pixels(im).copy()
            if kind in ('Color','Glow'):
                rgb=a[:,:,:3];a[:,:,:3]=np.where(rgb<=.0031308,12.92*rgb,1.055*np.power(np.maximum(rgb,0),1/2.4)-.055)
            raw=(np.clip(a,0,1)*255+.5).astype('uint8');nm=kind+hashlib.sha256(raw.tobytes()).hexdigest()[:20];dst=maps/(nm+'.png')
            if not dst.exists():png(dst,raw)
            meta(dst,tmpl/('Moth'+kind+'.png.meta'));copied[cache]=nm;return nm
        nm=kind+hashlib.sha256(raw).hexdigest()[:20];dst=maps/(nm+'.'+ext)
        if not dst.exists():dst.write_bytes(raw)
        meta(dst,tmpl/('Moth'+kind+'.png.meta'));copied[cache]=nm;return nm
    def link(inp):
        if not inp or not inp.is_linked:return None,None
        n=inp.links[0].from_node; sock=inp.links[0].from_socket.name
        if n.type=='TEX_IMAGE':return n.image,sock
        if n.type=='NORMAL_MAP':return link(n.inputs.get('Color'))
        if n.type=='REROUTE':return link(n.inputs[0])
        if n.type in ('SEPARATE_COLOR','SEPRGB'):
            im,_=link(n.inputs[0]);return im,sock
        return None,None
    def chan(im,sock):
        return pixels(im)[:,:,{'Alpha':3,'Red':0,'Green':1,'Blue':2,'R':0,'G':1,'B':2}.get(sock,0)]
    def packed_map(data,kind):
        u8=(np.clip(data,0,1)*255+.5).astype('uint8');nm=kind+hashlib.sha256(u8.tobytes()).hexdigest()[:20];dst=maps/(nm+'.png')
        if not dst.exists():png(dst,u8)
        meta(dst,tmpl/('Moth'+kind+'.png.meta'));return nm
    def slot(m):
        p=next((x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) if m and m.use_nodes and m.node_tree else None
        def value(k,d):return p.inputs[k].default_value if p and p.inputs.get(k) else d
        def img(k):return link(p.inputs.get(k) if p else None)
        al,ac=img('Base Color');ro,rc=img('Roughness');me,mc=img('Metallic');no,_=img('Normal');em,_=img('Emission Color');ap,apc=img('Alpha')
        glow=list(value('Emission Color',(0,0,0,1)));strength=float(value('Emission Strength',0))
        color=list(value('Base Color',m.diffuse_color if m else (.5,.5,.5,1)))
        if al:color=[1.,1.,1.,1.]
        alpha=float(value('Alpha',1));color[3]=alpha if not ap else 1
        metal=float(value('Metallic',0));rough=float(value('Roughness',.5));smooth=1-rough
        if em:glow=[1,1,1,1]
        glow=[max(0,c*strength) for c in glow[:3]]+[1.]
        alb=imagefile(al,'Color');mask=''
        if ro or me:
            key=(ro,rc,me,mc,float(rough),float(metal));mask=surfaces.get(key)
            if not mask:
                w,h=(ro or me).size[:];arr=np.zeros((h,w,4),dtype=np.float32)
                arr[:,:,0]=resized(chan(me,mc),w,h) if me else metal
                arr[:,:,3]=1.-resized(chan(ro,rc),w,h) if ro else smooth
                mask=packed_map(arr,'Surface');surfaces[key]=mask
            metal=smooth=1.
        if ap and (ap!=al or apc!='Alpha'):
            w,h=(al or ap).size[:]; arr=np.empty((h,w,4),dtype=np.float32)
            arr[:]=pixels(al) if al else [1,1,1,1]
            rgb=arr[:,:,:3];arr[:,:,:3]=np.where(rgb<=.0031308,12.92*rgb,1.055*np.power(np.maximum(rgb,0),1/2.4)-.055)
            arr[:,:,3]=resized(chan(ap,apc),w,h);alb=packed_map(arr,'Color')
        cut=1 if ap else (2 if alpha<.999 else 0)
        if m and m.get('human_alpha') is not None: cut=int(m.get('human_alpha'))
        if m and opacity_overrides:
            import re
            semantic_name=re.sub(r'\.\d{3}$','',m.name)
            if semantic_name in opacity_overrides:
                cut=opacity_overrides[semantic_name];overridden.add(semantic_name)
        if cut and alb:
            import re
            mp=next(maps.glob(alb+'.*.meta'));old=mp.read_text('utf-8')
            # Original chassis textures discard alpha. These authored opacity masks must survive Unity import, including mips.
            new=re.sub(r'alphaUsage: \d+', 'alphaUsage: 1',old)
            new=re.sub(r'alphaIsTransparency: \d+', 'alphaIsTransparency: 1',new)
            if cut==1:
                new=re.sub(r'mipMapsPreserveCoverage: \d+', 'mipMapsPreserveCoverage: 1',new)
                new=re.sub(r'alphaTestReferenceValue: [\d.]+','alphaTestReferenceValue: '+str(float(m.get('human_cutoff',.35)) if m else .35),new)
            elif cut==2:
                new=re.sub(r'mipMapsPreserveCoverage: \d+', 'mipMapsPreserveCoverage: 0',new)
            if old!=new:mp.write_text(new,'utf-8')
        ns=1.
        if p and p.inputs['Normal'].links:
            no_node=p.inputs['Normal'].links[0].from_node
            if no_node.type=='NORMAL_MAP':ns=float(no_node.inputs['Strength'].default_value)
        return dict(name=m.name if m else 'Neutral',color=color,albedo=alb,mask=mask,normal=imagefile(no,'Normal'),emission=imagefile(em,'Glow'),
                    glow=glow,metallic=metal,smoothness=smooth,normalScale=ns,alpha=cut,cutoff=float(m.get('human_cutoff',.35)) if m else .35,
                    twoSided=int(bool(cut or (m and m.get('human_twosided',False)))))
    arrays.clear(); ids={};slots=[];faces=[];rows=bytearray();n=0;blended=0;objstats={}
    def mid(m):
        if m not in ids:
            ids[m]=len(slots);slots.append(slot(m));faces.append([])
        return ids[m]
    for obj in objs:
        ev=obj.evaluated_get(dg);mesh=ev.to_mesh(preserve_all_data_layers=True,depsgraph=dg)
        try:
            mesh.calc_loop_triangles(); xf=ev.matrix_world.copy(); nm=xf.to_3x3().inverted_safe().transposed()
            uv=mesh.uv_layers.active; src=mesh.attributes.get('hm08_source_id')
            groups={v.index:B.index(canon) for v in obj.vertex_groups if (canon:=norm_alias(v.name))}
            verts=[];localweights=[]
            rigid=obj.get('human_bone','')
            for v in mesh.vertices:
                p=xf@v.co;verts.append(unity(p))
                if rigid in B: ww={B.index(rigid):1.}
                else:
                    ww={groups[g.group]:g.weight for g in v.groups if g.group in groups and g.weight>0}
                    if not ww and src and src.domain=='POINT' and src.data_type=='INT':
                        bi=bodyMap.get(src.data[v.index].value)
                        if bi is not None:ww=W[bi]
                    if not ww:ww=closest_weights(p)
                qw=quantize(ww);localweights.append(qw)
            perobj={};oldn=n; tri=0; flipped=xf.to_3x3().determinant()>0
            for t in mesh.loop_triangles:
                material=mesh.materials[t.material_index] if 0<=t.material_index<len(mesh.materials) else None
                fi=mid(material)
                for li in ((t.loops[0],t.loops[2],t.loops[1]) if flipped else t.loops):
                    vi=mesh.loops[li].vertex_index
                    nor=unity((nm@mesh.corner_normals[li].vector).normalized())
                    tex=uv.data[li].uv[:] if uv else (0.,0.)
                    key=struct.pack('<8f8B',*verts[vi],*nor,*tex,*localweights[vi])
                    idx=perobj.get(key)
                    if idx is None:
                        idx=n;perobj[key]=n;n+=1;rows+=key;blended+=localweights[vi][5]>0
                    faces[fi].append(idx)
                tri+=1
            objstats[obj.name]=(n-oldn,tri)
        finally:ev.to_mesh_clear()
    if set(opacity_overrides)!=overridden:raise ValueError('No matching material slot(s): '+str(set(opacity_overrides)-overridden))
    hdr=json.dumps(dict(version=1,slots=slots,joints=joints),separators=(',',':'),ensure_ascii=False).encode('utf-8')
    dst=out/'Body.bytes';tmp=out/'Body.bytes.writing~'
    with tmp.open('wb') as f:
        f.write(b'HUM1'+struct.pack('<I',len(hdr))+hdr+struct.pack('<I',n));f.write(rows)
        for group in faces:
            f.write(struct.pack('<I',len(group)));f.write(np.array(group,dtype='<u4').tobytes())
    tmp.replace(dst);meta(dst,tmpl/'MothHunter.bytes.meta')
    result={'role':role,'objects':len(objs),'materials':len(slots),'vertices':n,'triangles':sum(map(len,faces))//3,'smoothly_weighted_vertices':blended,
            'texture_count':len(set(x for s in slots for x in [s.get('albedo'),s.get('normal'),s.get('mask'),s.get('emission')] if x)), 'body_mib':round(dst.stat().st_size/1048576,2),'per_object':objstats}
    print('HUMAN_EXPORT',json.dumps(result,ensure_ascii=True));return result
if __name__=='__main__' and '--' in sys.argv:
    args=sys.argv[sys.argv.index('--')+1:]
    if len(args) in (3,4): main(*args)
    else: raise SystemExit('Expected ROOT ROLE COLLECTION [OVERRIDES]')
