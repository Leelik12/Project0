using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Atrium wayfinding, generated visuals only. Five mounting points are across the real route, never in the noodles stall.</summary>
public static class AtriumRouteProps
{
    public const string AssetRoot = "Assets/_Project/Art/Atrium/RouteIdentity/";
    public const string Stage = "ATX - Route identity";
    private const string Metal = "Assets/_Project/Art/Atrium/AT_Graphite.mat";
    private const string SharedMetal = "Assets/_Project/Art/CyberStreet/CS_PatchDeck.mat";
    private static readonly string[] Required = {"Entry","Gallery","Service","Lift","RouteMap"};
    public static readonly Vector3 ArrivalSign = new(-.13f,6.16f,1.964f);
    public static readonly Vector3 MapStand = new(-3.25f,4.48f,-.27f);
    public static readonly Vector3 GallerySign = new(-10.22f,5.29f,6.26f);
    public static readonly Vector3 ServiceSign = new(10.22f,2.14f,11.72f);
    public static readonly Vector3 LiftSign = new(0,5.58f,28.30f);

    public static Material Resolve(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "ATX_" + id + ".mat");
    }

    /// <summary>Call once after the main Atrium segment builders, before saving. Local axes match the authored Atrium scenic root.</summary>
    public static Transform Apply(Transform scenic, string folder)
    {
        if (scenic == null) throw new ArgumentNullException(nameof(scenic));
        if (scenic.gameObject.scene.name != "Atrium" && !scenic.gameObject.scene.path.EndsWith("/Atrium.unity", StringComparison.Ordinal))
        {
            // During a fresh editor bake the unsaved scene has no name; never modify another real scene.
            if (!string.IsNullOrEmpty(scenic.gameObject.scene.path))
                throw new InvalidOperationException("Atrium Route Identity belongs in the Atrium scene.");
        }
        foreach (Transform child in scenic)
            if (child.name == Stage) return child;
        foreach (string id in Required)
            if (Resolve(id) == null) throw new InvalidOperationException("Missing Atrium Route Identity material: " + id);
        var metal = AssetDatabase.LoadAssetAtPath<Material>(Metal) ?? AssetDatabase.LoadAssetAtPath<Material>(SharedMetal);
        if (metal == null) throw new InvalidOperationException("Missing Atrium sign hardware.");
        var root = Child(scenic, Stage, Vector3.zero, Quaternion.identity);
        var south = Quaternion.AngleAxis(180, Vector3.up);
        var entry = Panel(root, "01 - Atrium entry lightbox", ArrivalSign, south, new Vector2(3.86f,1.04f), Resolve("Entry"), metal);
        Rail(entry, "Hanger west / rolled thread", new Vector3(-1.78f,1.0f,-.24f), new Vector3(.048f,1.10f,.083f), metal);
        Rail(entry, "Hanger east / rolled thread", new Vector3(1.78f,1.0f,-.24f), new Vector3(.048f,1.10f,.083f), metal);
        foreach(float side in new[]{-1f,1f}) Rail(entry,"Rear mounting return",new Vector3(side*1.78f,.465f,-.139f),new Vector3(.048f,.048f,.261f),metal);
        var map = Panel(root, "02 - Real route schematic", MapStand, south, new Vector2(1.58f,1.113f), Resolve("RouteMap"), metal);
        Rail(map, "Map stand / left square post", new Vector3(-.57f,-.96f,-.085f), new Vector3(.092f,1.04f,.084f), metal);
        Rail(map, "Map stand / right square post", new Vector3(.57f,-.96f,-.085f), new Vector3(.092f,1.04f,.084f), metal);
        Rail(map, "Base crossbar", new Vector3(0,-1.455f,-.088f), new Vector3(1.36f,.063f,.15f), metal);
        var gal = Panel(root, "03 - North gallery placard", GallerySign, Quaternion.AngleAxis(90, Vector3.up), new Vector2(2.42f,.95f), Resolve("Gallery"), metal);
        Spacer(gal,.62f,.15f,metal);
        var lower = Panel(root, "04 - Lower service placard", ServiceSign, Quaternion.AngleAxis(-90, Vector3.up), new Vector2(2.35f,.922f), Resolve("Service"), metal);
        Spacer(lower,.62f,.15f,metal);
        // Paper stays in the work corridor, not over the commercial stall or the route legend.
        var paper = Resolve("TransitNotices");
        if (paper != null)
            Panel(root,"Lower service / shift and door notices",new Vector3(10.24f,1.34f,10.05f),
                Quaternion.AngleAxis(-90,Vector3.up),new Vector2(.51f,.694f),paper,metal);
        var lift = Panel(root, "05 - Lift back wall fascia", LiftSign, south, new Vector2(2.27f,.89f), Resolve("Lift"), metal);
        Spacer(lift,.51f,.28f,metal);
        return root;
    }

    private static void Spacer(Transform at, float gap, float depth, Material material)
    {
        Rail(at,"Recessed wall cleat",new Vector3(-gap,0,-depth*.45f),new Vector3(.102f,.48f,depth),material);
        Rail(at,"Recessed wall cleat",new Vector3(gap,0,-depth*.45f),new Vector3(.102f,.48f,depth),material);
    }
    private static void Rail(Transform parent, string name, Vector3 p, Vector3 dimensions, Material material)
    {
        CreatePart(parent,name,p,dimensions,FrameMesh(),material);
    }

    /// <summary>Reusable housing. Standard UV0, nominal plane XY / normal +Z; positions/rotation are local to parent.</summary>
    public static Transform Panel(Transform parent, string label, Vector3 localPos, Quaternion localRot, Vector2 size,
        Material face, Material hardware = null)
    {
        if (parent == null || face == null || size.x <= .01f || size.y <= .01f) return null;
        var p = Child(parent,label,localPos,localRot);
        if (hardware != null)
            CreatePart(p,"Bevel-rolled housing",new Vector3(0,0,-.021f),new Vector3(size.x*1.028f,size.y*1.047f,.081f),FrameMesh(),hardware);
        CreatePart(p,"Printed lens",new Vector3(0,0,.022f),new Vector3(size.x,size.y,1f),FaceMesh(),face);
        return p;
    }
    /// <summary>Useful for warning decals, adhesive paper and repeating tread. No depth offset is applied automatically.</summary>
    public static Transform Decal(Transform parent, string label, Vector3 localPos, Quaternion localRot, Vector2 size, Material face)
    {
        if (parent == null || face == null || size.x <= .01f || size.y <= .01f) return null;
        var p = Child(parent,label,localPos,localRot);
        CreatePart(p,"Printed surface",Vector3.zero,new Vector3(size.x,size.y,1f),FaceMesh(),face);
        return p;
    }
    private static Transform Child(Transform parent, string label, Vector3 pos, Quaternion q)
    {
        var t = new GameObject(label).transform;
        t.SetParent(parent,false);t.localPosition=pos;t.localRotation=q;
        return t;
    }
    private static void CreatePart(Transform parent,string label,Vector3 pos,Vector3 scale,Mesh mesh,Material mat)
    {
        var t=Child(parent,label,pos,Quaternion.identity);
        t.localScale=scale;
        var mf=t.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh=mesh;
        var mr=t.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial=mat;
        mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
        mr.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
    }

    private static Mesh FaceMesh()
    {
        const string file="ATX_PanelFace.asset";
        var found=AssetDatabase.LoadAssetAtPath<Mesh>(AssetRoot+file);
        var readable=new [] {Vector2.right,Vector2.zero,Vector2.up,Vector2.one};
        if(found!=null)
        {
            var old=found.uv;
            if(old.Length!=4 || old[0]!=readable[0])
            { found.uv=readable;found.RecalculateTangents();EditorUtility.SetDirty(found); }
            return found;
        }
        var m=new Mesh {name="ATX Panel face"};
        m.vertices=new [] {new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
        m.uv=readable;
        m.triangles=new []{0,1,2,0,2,3};m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,AssetRoot+file);
        return m;
    }
    private static Mesh FrameMesh()
    {
        const string file="ATX_PanelFrame.asset";
        var found=AssetDatabase.LoadAssetAtPath<Mesh>(AssetRoot+file);
        if(found!=null)return found;
        var vs=new List<Vector3>(144);var uv=new List<Vector2>(144);var indices=new List<int>(192);
        var outer = new[]{
            new Vector2(-.49f,-.50f),new Vector2(.49f,-.50f),new Vector2(.50f,-.468f),new Vector2(.50f,.468f),
            new Vector2(.49f,.50f),new Vector2(-.49f,.50f),new Vector2(-.50f,.468f),new Vector2(-.50f,-.468f)};
        var z=new[]{-.50f,-.23f,.27f,.50f};var scale=new[]{.84f,1f,1f,.955f};
        Vector3 At(int r,int i)=>new Vector3(outer[i].x*scale[r],outer[i].y*scale[r],z[r]);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=vs.Count;
            vs.Add(a);vs.Add(b);vs.Add(c);vs.Add(d);
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        for(int r=0;r<3;r++) for(int i=0;i<8;i++) {int j=(i+1)%8;Quad(At(r,i),At(r,j),At(r+1,j),At(r+1,i));}
        void Cap(int r,bool backwards)
        {
            int start=vs.Count;vs.Add(new Vector3(0,0,z[r]));uv.Add(Vector2.one*.5f);
            for(int i=0;i<8;i++){var a=At(r,i);vs.Add(a);uv.Add(new Vector2(a.x+.5f,a.y+.5f));}
            for(int i=0;i<8;i++){int a=start+1+i,b=start+1+(i+1)%8;indices.Add(start);indices.Add(backwards?b:a);indices.Add(backwards?a:b);}
        }
        Cap(0,true);Cap(3,false);
        var m=new Mesh{name="ATX Bevel-rolled frame"};m.SetVertices(vs);m.SetUVs(0,uv);m.SetTriangles(indices,0);
        m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        AssetDatabase.CreateAsset(m,AssetRoot+file);
        return m;
    }
}
