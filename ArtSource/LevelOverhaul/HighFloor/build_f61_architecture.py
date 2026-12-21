from pathlib import Path
import math, json, bpy
from mathutils import Vector
BASE=Path(r"G:\GitRepos\Project0\ArtSource\LevelOverhaul\HighFloor")
scene=bpy.data.scenes.new("F61 Architecture bake masters")
window=bpy.context.window
prev=window.scene
window.scene=scene
lo=bpy.data.collections.new("Architecture low"); hi=bpy.data.collections.new("Architecture high")
scene.collection.children.link(lo);scene.collection.children.link(hi)
mat=bpy.data.materials.new("F61_Architecture")
mat.diffuse_color=(.21,.23,.26,1)
names=("CorporateWall","ServiceWall","CorporateFloor","ServiceFloor","Jamb")
roles=("Shell","Trim")
out={"low":[],"high":[]}
def dest(obj,col):
    for c in list(obj.users_collection): c.objects.unlink(obj)
    col.objects.link(obj)
    obj.data.materials.append(mat)
    return obj
def cube(col,name,xyz,dims,bevel,detail):
    bpy.ops.mesh.primitive_cube_add(size=1,location=xyz)
    o=dest(bpy.context.object,col)
    o.name=name;o.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new("Machined radius","BEVEL")
    b.width=bevel;b.segments=4 if detail else 2
    b.affect="EDGES";b.harden_normals=True
    bpy.ops.object.modifier_apply(modifier=b.name)
    n=o.modifiers.new("Controlled facet normals","WEIGHTED_NORMAL");n.keep_sharp=True
    bpy.ops.object.modifier_apply(modifier=n.name)
    return o
def bolt(col,name,xyz,axis,detail,r=.015):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24 if detail else 8,radius=r,depth=.006 if detail else .004,location=xyz,
       rotation=(math.pi/2,0,0) if axis=="Y" else (0,0,0))
    return dest(bpy.context.object,col)
def join(items,key,col):
    bpy.ops.object.select_all(action="DESELECT")
    for x in items:x.select_set(True)
    bpy.context.view_layer.objects.active=items[0]
    if len(items)>1:bpy.ops.object.join()
    x=items[0];x.name=x.data.name=key
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return x
def everything(detail, col):
    suffix="_high" if detail else "_low"
    all=[]
    for kind in names:
        f=kind.endswith("Floor")
        isWall=kind.endswith("Wall")
        utility=kind.startswith("Service")
        sh=[]; tr=[]
        c=lambda n,p,d,b: cube(col,n,p,d,b,detail)
        if isWall:
            sh.append(c("Recessed backpan",(0,.034,1.20),(1.188,.067,2.38),.009))
            sections=((.57,.96),(1.53,.81),(2.12,.28))
            for z,h in sections:
                sh.append(c("Staggered access panel",(0,-.013,z),(1.06,.049,h),.011 if utility else .015))
            for x in (-.551,.551):
                tr.append(c("Rolled trim rail",(x,-.027,1.19),(.032,.050,2.34),.006))
            tr.append(c("Service chase cover",(0,-.038,.108),(1.10,.075,.105),.011))
            for z in (1.051,1.961):
                tr.append(c("Recessed join",(0,-.037,z),(1.048,.025,.025),.004))
            if utility:
                tr.append(c("Low service vent frame",(0,-.049,.510),(.68,.032,.25),.014))
                for i in range(7):
                    tr.append(c("Pressed louver",(0,-.072,.42+i*.028),(.60,.016,.009),.003))
            for x in (-.47,.47):
                for z in (.19,.97,1.17,1.86,2.21):tr.append(bolt(col,"Captive fastener",(x,-.042,z),"Y",detail,.008))
            if detail:
                for x in (-.30,.30):
                    tr.append(c("Raised frame seam",(x,-.046,.107),(.010,.006,.087),.002))
        elif f:
            sh.append(c("Panel underside",(0,0,-.036),(1.188,1.188,.066),.007))
            for x in (-.285,.285):
                sh.append(c("Walking cassette",(x,0,.001),(.555,1.095,.019),.007 if utility else .008))
            for y in (-.565,.565):
                tr.append(c("Flush perimeter strip",(0,y,.003),(1.16,.031,.011),.004))
            if utility:
                for n in range(14):
                    if detail or n%2==0:
                        tr.append(c("Punched anti-slip inset",(0,-.488+n*.075,.009),(.112,.034,.007),.002))
            for x in (-.518,.518):
                for y in (-.487,.487):tr.append(bolt(col,"Panel retainers",(x,y,.011),"Z",detail,.009))
        else:
            sh.append(c("Extruded portal spine",(0,.018,1.19),(.116,.095,2.38),.014))
            for x in (-.044,.044):
                tr.append(c("Inset guide track",(x,-.044,1.19),(.013,.029,2.30),.005))
            for z in (.27,.86,1.49,2.11):
                tr.append(c("Socket block",(0,-.052,z),(.070,.045,.052),.009))
                tr.append(bolt(col,"Jamb captive fastener",(0,-.079,z),"Y",detail,.008))
        for group,role in ((sh,"Shell"),(tr,"Trim")):
            item=join(group,kind+"_"+role+suffix,col)
            item.location.x=names.index(kind)*3.2
            all.append(item)
    return all
try:
    lows=everything(False,lo); highs=everything(True,hi)
    bpy.ops.object.select_all(action="DESELECT")
    for o in lows:o.select_set(True)
    bpy.context.view_layer.objects.active=lows[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(65),island_margin=.012)
    bpy.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY",ngon_method="BEAUTY")
    bpy.ops.object.mode_set(mode="OBJECT")
    def export(items,outfile,isLow):
        bpy.ops.object.select_all(action="DESELECT")
        for o in items:o.select_set(True)
        bpy.context.view_layer.objects.active=items[0]
        bpy.ops.export_scene.fbx(filepath=str(outfile),use_selection=True,object_types={"MESH"},
               axis_forward="-Z",axis_up="Y",add_leaf_bones=False,mesh_smooth_type="FACE",use_tspace=isLow)
        for o in items:
            me=o.data;me.calc_loop_triangles()
            uv=me.uv_layers.active
            if isLow and not all(-.0001<=c<=1.0001 for x in uv.data for c in x.uv):raise RuntimeError("UV outside 0-1")
            out["low" if isLow else "high"].append({"name":o.name,"triangles":len(me.loop_triangles)})
    export(lows,BASE/"F61_Architecture_low.fbx",True)
    export(highs,BASE/"F61_Architecture_high.fbx",False)
    assert [r["name"][:-4] for r in out["low"]]==[r["name"][:-5] for r in out["high"]]
    hi.hide_viewport=True
    bpy.data.libraries.write(str(BASE/"F61_Architecture.blend"),{scene},fake_user=True,compress=True)
    (BASE/"F61_Architecture.geometry.json").write_text(json.dumps(out,indent=2),encoding="utf-8")
    print(json.dumps(out))
finally:
    window.scene=prev

