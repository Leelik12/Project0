// Reassemble the existing Blender-baked walking skin into continuous, meter-textured finishes.
// Geometry input: original floor footprint/height and the validated Blender backpan's actual face.
// Deliberately leaves authored ramps, stairs, elevators, exposed walkways and all physics alone.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class F61ContinuousFloor
{
    const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Stage = "F61 / Architecture Surface Pass";
    const string Label = "F61 / Continuous walking surfaces";
    const float Stitch = .018f;
    const float PainterPhysicalTileMetres = 1.50f;
    static readonly Vector3 Origin = new Vector3(-128,708,28);
    struct Foot { public Bounds b; public bool corp; }
    struct Cell { public int kind; public int h; public bool Same(Cell o)=>kind==o.kind&&h==o.h; public float Y=>h*.001f; }
    struct Cut { public float x0,x1,z0,z1; public Cut(float x0,float x1,float z0,float z1){this.x0=x0;this.x1=x1;this.z0=z0;this.z1=z1;} public bool Inside(float x,float z)=>x>x0&&x<x1&&z>z0&&z<z1;}
    // A finish change under actual doors only. These trims replace rather than overlay the top surface.
    // Existing conference sill belongs to the portal pass. Never add duplicate visual trim or bridge an uncovered hole.
    static readonly Cut[] Sills = {
        new Cut(-134.127f,-134.007f,33.755f,34.399f)
    };
    sealed class Skin
    {
        public readonly Vector2[] chart;
        public Skin()
        {
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"F61_Architecture_Kit_CorporateFloor.asset");
            if(!m) throw new InvalidDataException("Missing Blender corporate floor source");
            var verts=m.vertices; var idx=m.GetIndices(0); var face=new List<Vector3>(6);
            for(int i=0;i<idx.Length;i+=3){
                var a=verts[idx[i]];var b=verts[idx[i+1]];var c=verts[idx[i+2]];
                // Two triangles of the existing pan's single broad upper face (not its cassettes or trim).
                if(Vector3.Cross(b-a,c-a).y>1f && Mathf.Abs(a.y-b.y)<.0001f && Mathf.Abs(a.y-c.y)<.0001f){face.Add(a);face.Add(b);face.Add(c);}
            }
            if(face.Count!=6)throw new InvalidDataException("The Blender floor source no longer has the expected two broad top faces");
            float xmin=face.Min(v=>v.x), xmax=face.Max(v=>v.x), zmin=face.Min(v=>v.z),zmax=face.Max(v=>v.z);
            chart=face.Select(v=>new Vector2(Mathf.InverseLerp(xmin,xmax,v.x),Mathf.InverseLerp(zmin,zmax,v.z))).ToArray();
        }
    }
    sealed class Sheet
    {
        public List<Vector3> pos=new(); public List<Vector3> norm=new(); public List<Vector4> tang=new(); public List<Vector2> uv=new(); public List<int> idx=new();
        public void Face(Skin s,Vector3 start,Vector3 u,Vector3 v,bool top)
        {
            var n=Vector3.Cross(v,u).normalized; var t=u.normalized;
            float w=Vector3.Dot(Vector3.Cross(n,t),v)>0?1:-1;
            foreach(var q in s.chart){
                var world=start+u*q.x+v*q.y; var p=world-Origin;
                pos.Add(p);norm.Add(n);tang.Add(new Vector4(t.x,t.y,t.z,w));
                uv.Add((top?new Vector2(p.x,p.z):new Vector2(Vector3.Dot(p,t),p.y))/PainterPhysicalTileMetres);
                idx.Add(idx.Count);
            }
        }
        public Mesh Mesh(string name)
        {
            var m=new Mesh{name=name};m.SetVertices(pos);m.SetNormals(norm);m.SetTangents(tang);m.SetUVs(0,uv);m.SetTriangles(idx,0);m.RecalculateBounds();return m;
        }
    }
    static string PathOf(Transform t)=> t.parent ? PathOf(t.parent)+"/"+t.name : t.name;
    static float[] Cluster(IEnumerable<float> source)
    {
        var list=source.OrderBy(n=>n).ToList();var result=new List<float>();
        for(int i=0;i<list.Count;){
            int j=i+1;while(j<list.Count && list[j]-list[i]<=Stitch)j++;
            // Use average rather than integer-metre snapping: several hand-placed runs have intentional offsets.
            result.Add((float)list.GetRange(i,j-i).Average());i=j;
        }
        return result.ToArray();
    }
    static Bounds BoundsOf(MeshRenderer r)
    {
        var b=r.localBounds;var m=r.localToWorldMatrix;var c=m.MultiplyPoint3x4(b.center);
        var x=m.MultiplyVector(new Vector3(b.extents.x,0,0));var y=m.MultiplyVector(new Vector3(0,b.extents.y,0));var z=m.MultiplyVector(new Vector3(0,0,b.extents.z));
        return new Bounds(c,2f*new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z)));
    }
    public static void Apply(Scene scene, Material corporate, Material service)
    {
        if(scene.path!="Assets/_Project/Scenes/HighFloor.unity" || !scene.isLoaded || !corporate || !service)
            throw new InvalidOperationException("Expected loaded HighFloor and both real Painter walking finishes");
        var root=scene.GetRootGameObjects().Single(r=>r.name==Stage);
        int colliderCount=scene.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Collider>(true).Length);
        var oldFloor=root.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Floor_",StringComparison.Ordinal)).Select(t=>t.GetComponent<MeshRenderer>()).Where(r=>r).ToArray();
        if(oldFloor.Length<10)throw new InvalidDataException("Missing architecture V1 floor batches");
        var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true));
        var entry=new List<Foot>();
        foreach(var r in all){
            string path=PathOf(r.transform);if(!path.StartsWith("All/Level/",StringComparison.Ordinal))continue;
            var a=path.Split('/');if(a.Length<5||a[3]!="Floor"|| (a[2]!="Corridor"&&a[2]!="Room1"&&a[2]!="Room2"&&a[2]!="CoolRoom")||!r.gameObject.activeInHierarchy||!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh)continue;
            var b=BoundsOf(r);var c=b.center;
            if(b.size.y>=.25f||b.size.x<=1||b.size.z<=1||b.min.y<=708.45f||b.max.y>=709.05f)continue;
            entry.Add(new Foot{b=b,corp=a[2]=="Room1"||a[2]=="Room2"||(a[2]!="CoolRoom"&&(c.x>=-122.1f || c.z>=36.9f&&c.x>=-130.95f))});
        }
        var feet=entry.GroupBy(f=>(Mathf.RoundToInt(f.b.center.x*20),Mathf.RoundToInt(f.b.center.z*20),Mathf.RoundToInt(f.b.size.x*20),Mathf.RoundToInt(f.b.size.z*20))).Select(g=>g.OrderByDescending(f=>f.b.max.y).First()).ToArray();
        if(feet.Length!=204)throw new InvalidDataException("F61 original walking area changed, refusing an incomplete or overbroad rebuild: "+feet.Length);
        float[] xs=Cluster(feet.SelectMany(f=>new[]{f.b.min.x,f.b.max.x}).Concat(Sills.SelectMany(t=>new[]{t.x0,t.x1})));
        float[] zs=Cluster(feet.SelectMany(f=>new[]{f.b.min.z,f.b.max.z}).Concat(Sills.SelectMany(t=>new[]{t.z0,t.z1})));
        int nx=xs.Length-1,nz=zs.Length-1;
        var grid=new Cell[nx,nz];double expected=0,actual=0;float sillArea=0;
        for(int ix=0;ix<nx;ix++)for(int iz=0;iz<nz;iz++){
            float x=(xs[ix]+xs[ix+1])*.5f,z=(zs[iz]+zs[iz+1])*.5f;
            foreach(var f in feet){
                var b=f.b;if(x<b.min.x||x>b.max.x||z<b.min.z||z>b.max.z)continue;
                int h=Mathf.RoundToInt(b.max.y*1000); if(grid[ix,iz].kind!=0&&grid[ix,iz].h>=h)continue;
                grid[ix,iz]=new Cell{kind=f.corp?1:2,h=h};
            }
            if(grid[ix,iz].kind==0)continue;
            float ar=(xs[ix+1]-xs[ix])*(zs[iz+1]-zs[iz]);expected+=ar;
            if(Sills.Any(s=>s.Inside(x,z))){sillArea+=ar;var c=grid[ix,iz];c.kind=c.kind==1?2:1;grid[ix,iz]=c;}
        }
        var skin=new Skin();var sheets=new[]{null,new Sheet(),new Sheet()};var used=new bool[nx,nz];int rectangles=0;
        for(int iz=0;iz<nz;iz++)for(int ix=0;ix<nx;ix++){
            var c=grid[ix,iz];if(c.kind==0||used[ix,iz])continue;
            int xmax=ix+1;while(xmax<nx&&!used[xmax,iz]&&grid[xmax,iz].Same(c))xmax++;
            int zmax=iz+1;while(zmax<nz){
                bool ok=true;for(int x=ix;x<xmax;x++)if(used[x,zmax]||!grid[x,zmax].Same(c)){ok=false;break;} if(!ok)break;zmax++;
            }
            for(int z=iz;z<zmax;z++)for(int x=ix;x<xmax;x++)used[x,z]=true;
            float dx=xs[xmax]-xs[ix],dz=zs[zmax]-zs[iz];actual+=dx*dz; rectangles++;
            sheets[c.kind].Face(skin,new Vector3(xs[ix],c.Y,zs[iz]),Vector3.right*dx,Vector3.forward*dz,true);
        }
        // Only exposed risers: never leave duplicate coplanar faces at seams between sheets.
        int edges=0;var dxs=new[]{-1,1,0,0};var dzs=new[]{0,0,-1,1};
        for(int ix=0;ix<nx;ix++)for(int iz=0;iz<nz;iz++){
            var c=grid[ix,iz];if(c.kind==0)continue;
            for(int d=0;d<4;d++){
                int x=ix+dxs[d],z=iz+dzs[d];
                var other=x<0||x>=nx||z<0||z>=nz?default:grid[x,z];
                float drop=other.kind==0?.09f:c.Y-other.Y;if(drop<.0015f)continue;
                Vector3 p,u;float y=c.Y-drop;
                switch(d){
                  case 0:p=new Vector3(xs[ix],y,zs[iz+1]);u=Vector3.back*(zs[iz+1]-zs[iz]);break;
                  case 1:p=new Vector3(xs[ix+1],y,zs[iz]);u=Vector3.forward*(zs[iz+1]-zs[iz]);break;
                  case 2:p=new Vector3(xs[ix],y,zs[iz]);u=Vector3.right*(xs[ix+1]-xs[ix]);break;
                  default:p=new Vector3(xs[ix+1],y,zs[iz+1]);u=Vector3.left*(xs[ix+1]-xs[ix]);break;
                }
                sheets[c.kind].Face(skin,p,u,Vector3.up*drop,false);edges++;
            }
        }
        if(expected<650||expected>900||Math.Abs(actual-expected)>.01 || sillArea>.45f || sheets[1].idx.Count<6 || sheets[2].idx.Count<6)throw new InvalidDataException($"F61 floor coverage error: {actual:F2}/{expected:F2} m2 sills {sillArea:F3}");
        var group=root.transform.Cast<Transform>().SingleOrDefault(t=>t.name==Label);
        if(!group){group=new GameObject(Label).transform;SceneManager.MoveGameObjectToScene(group.gameObject,scene);group.SetParent(root.transform,true);group.position=Origin;}
        group.SetPositionAndRotation(Origin,Quaternion.identity);group.localScale=Vector3.one;
        for(int k=1;k<=2;k++){
            string label=k==1?"Corporate continuous finish":"Service continuous finish";string name=k==1?"F61_Floor_CorporateSheet":"F61_Floor_ServiceSheet";
            var asset=Art+name+".asset";var fresh=sheets[k].Mesh(name);var m=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            if(m){EditorUtility.CopySerialized(fresh,m);UnityEngine.Object.DestroyImmediate(fresh);EditorUtility.SetDirty(m);}else{AssetDatabase.CreateAsset(fresh,asset);m=fresh;}
            var part=group.Cast<Transform>().SingleOrDefault(t=>t.name==label);
            if(!part){part=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer)).transform;part.SetParent(group,false);}
            part.GetComponent<MeshFilter>().sharedMesh=m;var rr=part.GetComponent<MeshRenderer>();rr.sharedMaterial=k==1?corporate:service;
            rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=true;rr.lightProbeUsage=LightProbeUsage.BlendProbes;
        }
        long prior=0;foreach(var o in oldFloor){prior+=(long)o.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;o.enabled=false;EditorUtility.SetDirty(o);}
        int after=scene.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Collider>(true).Length);if(after!=colliderCount)throw new InvalidDataException("Floor art changed colliders.");
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"F61 CONTINUOUS FLOOR: {feet.Length} footprints, {expected:F2} m2, {rectangles} contiguous rectangles, {sillArea:F3} m2 threshold inserts, {edges} exposed edge segments; floor triangles {prior}->{(sheets[1].idx.Count+sheets[2].idx.Count)/3}, {oldFloor.Length} prior batches disabled; collision count {colliderCount}/{after}.");
    }
}
