"""Create small animation-only FBX sidecars with original bones, keys and clip events intact.
No Blender/Unity session needed for generation. Unity imports the sidecars in Humanoid mode.
Original asset package files are strictly read-only inputs. Requires Python 3."""
import hashlib
from pathlib import Path
import re
import struct
import uuid

NS = uuid.UUID('4e9a1d2c-8f36-4f92-90b2-7b6fc325e7e4')
ROOT = Path(__file__).resolve().parents[2]
ORIGINALS = ROOT / 'Assets/ThirdParty/Animation'
OUTPUT = ROOT / 'Assets/_Project/Animation/Humanoid'
NULLABLE_RENDER_TYPES = {'Geometry', 'Deformer', 'Material', 'Texture', 'Video', 'LayeredTexture', 'Implementation', 'BindingTable'}

def property_values(raw):
    i = 0
    while i < len(raw):
        kind = chr(raw[i])
        i += 1
        if kind in 'YCBIFDL':
            fmt = {'Y':'h','C':'?','B':'b','I':'i','F':'f','D':'d','L':'q'}[kind]
            yield struct.unpack_from('<' + fmt, raw, i)[0]
            i += struct.calcsize(fmt)
        elif kind in 'SR':
            length, = struct.unpack_from('<I', raw, i)
            blob = raw[i+4:i+4+length]
            yield blob.decode('utf-8', 'replace') if kind == 'S' else blob
            i += 4 + length
        else:
            _, _, length = struct.unpack_from('<III', raw, i)
            yield None
            i += 12 + length

class Node:
    def __init__(self, name, prop_count, prop, children):
        self.name = name
        self.prop_count = prop_count
        self.prop = prop
        self.children = children

    def values(self):
        return list(property_values(self.prop))

    def children_named(self, name):
        return [c for c in self.children if c.name == name]

    def set_integer(self, value):
        assert self.prop_count == 1 and self.prop.startswith(b'I')
        self.prop = b'I' + struct.pack('<i', value)

def decode(data):
    assert data.startswith(b'Kaydara FBX Binary')
    version, = struct.unpack_from('<I', data, 23)
    fmt = '<QQQB' if version >= 7500 else '<IIIB'
    h = struct.calcsize(fmt)
    def read_at(i):
        end, count, length, nlen = struct.unpack_from(fmt, data, i)
        if end == 0:
            return None, i+h
        name = data[i+h:i+h+nlen].decode('utf-8')
        i += h+nlen
        prop = data[i:i+length]
        i += length
        children = []
        while i+h <= end:
            child, i = read_at(i)
            if child is None: break
            children.append(child)
        return Node(name,count,prop,children), end
    top = []
    i = 27
    while i+h <= len(data):
        node,i = read_at(i)
        if node is None: break
        top.append(node)
    return top, i, fmt

def compact(data):
    top, footer, fmt = decode(data)
    obj = next(n for n in top if n.name == 'Objects')
    conn = next(n for n in top if n.name == 'Connections')
    ids = {x.values()[0]:x for x in obj.children if x.prop_count >= 1}
    edges = [c.values() for c in conn.children]
    skeletal_or_animated_parents = {dst for kind,src,dst,*_ in edges
        if src in ids and dst in ids
        and ((kind == 'OO' and ids[src].name == 'Model') or (kind == 'OP' and ids[src].name == 'AnimationCurveNode'))}
    drop = set()
    for j,x in ids.items():
        if x.name in NULLABLE_RENDER_TYPES:
            drop.add(j)
        elif x.name == 'Model' and j not in skeletal_or_animated_parents and x.values()[2:3]==['Mesh']:
            drop.add(j)
    obj.children = [x for x in obj.children if x.values()[0] not in drop]
    for pose in obj.children_named('Pose'):
        pose.children = [c for c in pose.children if c.name != 'PoseNode'
                         or c.children_named('Node')[0].values()[0] not in drop]
        count = len(pose.children_named('PoseNode'))
        if pose.children_named('NbPoseNodes'):
            pose.children_named('NbPoseNodes')[0].set_integer(count)
    conn.children = [x for x,edge in zip(conn.children,edges) if edge[1] not in drop and edge[2] not in drop]
    definitions = next((n for n in top if n.name == 'Definitions'),None)
    if definitions:
        nremoved = 0
        for ot in definitions.children_named('ObjectType'):
            ntype = ot.values()[0]
            deleted = sum(ids[j].name == ntype for j in drop)
            nremoved += deleted
            if deleted:
                c = ot.children_named('Count')[0]
                c.set_integer(c.values()[0] - deleted)
        for c in definitions.children_named('Count'):
            c.set_integer(c.values()[0] - nremoved)
    null = b'\x00' * struct.calcsize(fmt)
    result = bytearray(data[:27])
    def put(n):
        pos = len(result)
        result.extend(null)
        name = n.name.encode('utf-8')
        result.extend(name)
        result.extend(n.prop)
        for child in n.children: put(child)
        if n.children: result.extend(null)
        struct.pack_into(fmt,result,pos,len(result),n.prop_count,len(n.prop),len(name))
    for n in top: put(n)
    result.extend(null)
    trailer = data[footer:]
    # Preserve the SDK footer magic and version payload, changing only alignment padding.
    idx = 16
    while idx < len(trailer) and trailer[idx] == 0: idx += 1
    assert idx < len(trailer), 'Unrecognized FBX footer'
    target_class = (footer + idx) % 16
    pad = (target_class - len(result) - 16) % 16
    result.extend(trailer[:16] + b'\x00' * pad + trailer[idx:])
    check,_,_ = decode(result)
    check_objects=next(n for n in check if n.name=='Objects')
    original_animation = {x.values()[0]:x.prop for x in ids.values() if x.name.startswith('Animation')}
    output_animation = {x.values()[0]:x.prop for x in check_objects.children if x.name.startswith('Animation')}
    assert original_animation == output_animation and original_animation
    source_curves = [(node.values()[0],hashlib.sha256(b''.join(c.prop for c in node.children)).hexdigest())
                     for node in ids.values() if node.name == 'AnimationCurve']
    new_curves = [(node.values()[0],hashlib.sha256(b''.join(c.prop for c in node.children)).hexdigest())
                     for node in check_objects.children if node.name == 'AnimationCurve']
    assert source_curves == new_curves and source_curves
    return bytes(result)

def folder_meta(directory):
    meta = directory.with_name(directory.name+'.meta')
    if not meta.exists():
        guid = uuid.uuid5(NS,directory.relative_to(ROOT).as_posix()).hex
        meta.write_text(f'fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n', encoding='utf-8')

def sidecar_for_guid(ids):
    meta_paths = {}
    for p in ORIGINALS.rglob('*.fbx.meta'):
        s = p.read_text(encoding='utf-8-sig')
        meta_paths[re.search(r'^guid: ([0-9a-f]{32})$', s, re.M)[1]] = (p,s)
    OUTPUT.mkdir(parents=True,exist_ok=True)
    folder_meta(OUTPUT.parent)
    folder_meta(OUTPUT)
    result = {}
    for guid in sorted(ids):
        p,s = meta_paths[guid]
        name = re.search(r'^      name: (.+)$',s,re.M)[1].strip()
        f = OUTPUT/(name+'.fbx')
        newguid = uuid.uuid5(NS,'Humanoid/'+guid).hex
        # The imported clip keeps the original clip batch's internal ID and normalized event times.
        s = re.sub(r'^guid: .*$', 'guid: '+newguid, s, flags=re.M)
        s = re.sub(r'^  animationType: \d+$','  animationType: 3',s,flags=re.M)
        s = re.sub(r'^  avatarSetup: \d+$','  avatarSetup: 1',s,flags=re.M)
        s = re.sub(r'^    materialImportMode: \d+$','    materialImportMode: 0',s,flags=re.M)
        s = re.sub(r'^    import(PhysicalCameras|Visibility|BlendShapes|Cameras|Lights): 1$',r'    import\1: 0',s,flags=re.M)
        fbx = p.with_suffix('').read_bytes()
        small = compact(fbx)
        f.write_bytes(small)
        f.with_suffix('.fbx.meta').write_text('\n'.join(l.rstrip() for l in s.splitlines())+'\n',encoding='utf-8')
        result[guid] = newguid
        print(f'{name}: {len(fbx)} => {len(small)} bytes')
    return result

