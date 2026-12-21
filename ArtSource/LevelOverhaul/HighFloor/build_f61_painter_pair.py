"""Blender MCP source: F61 tabletop and pedestal high-to-low pair; no texture generation."""
import bpy, math, json, pathlib
from mathutils import Vector
BASE = pathlib.Path(__file__).resolve().parent
scene = bpy.context.scene
if any(c.name.startswith("F61 Table Bake") for c in scene.collection.children):
    raise RuntimeError("Run in a clean Blender MCP worker, not a loaded art scene.")
lo = bpy.data.collections.new("F61 Table Bake / LOW")
hi = bpy.data.collections.new("F61 Table Bake / HIGH")
scene.collection.children.link(lo); scene.collection.children.link(hi)
materials = {}
for name, color in {"F61_Table":(.21,.17,.13,1),"Wood":(.41,.19,.075,1),"Dark_Alloy":(.11,.14,.17,1),"Champagne_Trim":(.72,.49,.25,1),"Rubber":(.043,.047,.05,1)}.items():
    mat = bpy.data.materials.new(name); mat.diffuse_color=color; materials[name]=mat
def move(obj, col):
    for old in list(obj.users_collection):
        old.objects.unlink(obj)
    col.objects.link(obj)
    return obj
def setmat(obj, material):
    obj.data.materials.append(materials[material]); return obj
def band(name, x, y, z, width, depth, thick, radius, edge, detail, col, mat):
    # Closed, convex section with a proper corner radius and separate machined rim.
    arc = 24 if detail else 12
    rim = 8 if detail else 4
    rings = [(z-thick/2+edge*(1-math.cos(i*math.pi/(2*rim))), edge*(1-math.sin(i*math.pi/(2*rim)))) for i in range(rim+1)]
    rings += [(2*z-h,s) for h,s in reversed(rings)]
    vs=[]
    for h,s in rings:
        for xc,yc,start in [(width/2-radius,depth/2-radius,0),(-width/2+radius,depth/2-radius,90),(-width/2+radius,-depth/2+radius,180),(width/2-radius,-depth/2+radius,270)]:
            for i in range(arc+1):
                a=math.radians(start+90*i/arc)
                vs.append((x+xc+(radius-s)*math.cos(a),y+yc+(radius-s)*math.sin(a),h))
    n=4*(arc+1)
    fs=[tuple(reversed(range(n)))]
    for ring in range(len(rings)-1):
        a,b=ring*n,(ring+1)*n
        fs.extend((a+i,a+(i+1)%n,b+(i+1)%n,b+i) for i in range(n))
    fs.append(tuple(range(len(vs)-n,len(vs))))
    mesh=bpy.data.meshes.new(name); mesh.from_pydata(vs,[],fs); mesh.update()
    obj=bpy.data.objects.new(name,mesh); col.objects.link(obj)
    for p in mesh.polygons: p.use_smooth=len(p.vertices)==4
    return setmat(obj,mat)
def fuse(parts,name,low):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.join()
    obj=parts[0]; obj.name=name; obj.data.name=name
    if low:
        obj.data.materials.clear(); setmat(obj,"F61_Table")
        for p in obj.data.polygons: p.material_index=0
    return obj
all_l, all_h = [], []
for detail,sfx,col,arr in [(False,"_low",lo,all_l),(True,"_high",hi,all_h)]:
    def add(name,x,y,z,w,d,h,r,e,mat): return band(name,x,y,z,w,d,h,r,e,detail,col,mat)
    top=add("Veneered tabletop",0,0,.794,3.54,1.37,.092,.408,.011,"Wood")
    arr.append(fuse([top],"F61_Slab"+sfx,not detail))
    edge=add("Recessed undercarriage reveal",0,0,.741,3.45,1.29,.022,.364,.004,"Champagne_Trim")
    arr.append(fuse([edge],"F61_Reveal"+sfx,not detail))
    for ix,x in enumerate((-.96,.96)):
        foot=add("Rubber isolation",x,0,.020,.49,.95,.028,.155,.005,"Rubber")
        shoe=add("Pedestal foot",x,0,.078,.54,1.03,.095,.17,.012,"Dark_Alloy")
        post=add("Pedestal shell",x,0,.375,.338,.71,.60,.153,.013,"Dark_Alloy")
        collar=add("Cast shoulder collar",x,0,.706,.49,.81,.062,.13,.009,"Champagne_Trim")
        args=[foot,shoe,post,collar]
        if detail:
            # Small high-only screw heads around the top surface of the cast shoe.
            for yy in (-.34,.34):
                for xx in (-.176,.176):
                    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=.013,depth=.003,location=(x+xx,yy,.126))
                    bolt=move(bpy.context.object,col); bolt.name="Shoe / captive bolt"
                    setmat(bolt,"Champagne_Trim"); args.append(bolt)
        arr.append(fuse(args,"F61_Pedestal_"+str(ix+1)+sfx,not detail))

# Multi-object island packing covers all parts in the shared low texture set.
bpy.ops.object.select_all(action="DESELECT")
for obj in all_l: obj.select_set(True)
bpy.context.view_layer.objects.active=all_l[0]
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(67),island_margin=.016)
bpy.ops.object.mode_set(mode="OBJECT")
# Keep the tabletop and reveal caps intact; lay out the long bevel as two uninterrupted strips.
for obj in all_l[:2]:
    me=obj.data
    uv=me.uv_layers.active.data
    per=4*(12+1)
    co=[me.vertices[i].co for i in range(per)]
    dist=[0.]
    for i in range(per): dist.append(dist[-1]+(co[(i+1)%per]-co[i]).length)
    for face in me.polygons:
        if len(face.vertices)>4:
            for loop in face.loop_indices:
                p=me.vertices[me.loops[loop].vertex_index].co
                uv[loop].uv=(p.x, p.y+(4 if face.normal.z>0 else 7))
        else:
            ids=[me.loops[l].vertex_index%per for l in face.loop_indices]
            start=per-1 if 0 in ids and per-1 in ids else min(ids)
            side=0 if start<per//2 else 1
            base=dist[0] if not side else dist[per//2]
            for loop in face.loop_indices:
                idx=me.loops[loop].vertex_index
                col=idx%per
                if start==per-1 and col==0:col=per
                p=me.vertices[idx].co
                uv[loop].uv=(dist[col]-base,p.z+10+side)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.select_all(action="SELECT")
bpy.ops.uv.pack_islands(rotate=True,margin_method="FRACTION",margin=.016)
# Triangulate with the engine/baker sharing the same triangle layout.
bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY",ngon_method="BEAUTY")
bpy.ops.object.mode_set(mode="OBJECT")
def export(items, file):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in items: obj.select_set(True)
    bpy.context.view_layer.objects.active=items[0]
    bpy.ops.export_scene.fbx(filepath=str(BASE/file),use_selection=True,object_types={"MESH"},
                             use_custom_props=False,use_tspace=True,mesh_smooth_type="FACE",add_leaf_bones=False,axis_forward="-Z",axis_up="Y")
export(all_l,"F61Table_Painter_low.fbx"); export(all_h,"F61Table_Painter_high.fbx")
report={}
for detail,items in [("low",all_l),("high",all_h)]:
    rows=[]
    for obj in items:
        me=obj.data; me.calc_loop_triangles()
        uv=me.uv_layers.active
        if detail=="low" and (not uv or not all(-.0001<=c<=1.0001 for pair in uv.data for c in pair.uv)):
            raise ValueError(f"{obj.name}: invalid 0..1 UV atlas")
        rows.append(dict(name=obj.name,triangles=len(me.loop_triangles),uv=bool(uv)))
    report[detail]=rows
if [r["name"][:-4] for r in report["low"]] != [r["name"][:-5] for r in report["high"]]:
    raise RuntimeError("Painter match-by-name pairs don't match")
for obj in list(scene.objects):
    if obj.name in {"Cube","Camera","Light"} and obj.users_collection and obj.users_collection[0].name=="Collection":
        bpy.data.objects.remove(obj,do_unlink=True)
bpy.ops.object.select_all(action="DESELECT")
hi.hide_viewport=True
bpy.ops.wm.save_as_mainfile(filepath=str(BASE/"F61Table_Painter.blend"),copy=True)
(BASE/"F61Table_Painter.geometry.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
print(json.dumps(report))



