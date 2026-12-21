using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class AtriumRampDetail
{
    private const float HalfWidth = 2.35f;
    private const string Source = "Assets/_Project/Art/CyberStreet/";
    private readonly struct Span
    {
        public readonly Vector3 start, along, normal;
        public readonly float metres;
        public Span(Vector3 from, Vector3 to)
        {
            start=from; Vector3 delta=to-from;
            metres=delta.magnitude; along=delta/metres;
            normal=Vector3.Cross(along,Vector3.right);
        }
        public Vector3 Point(float x,float z,float lift) => start+Vector3.right*x+along*z+normal*(.009f+lift); // Existing shell skin is .007 m above collision.
    }

    private sealed class Surface
    {
        private readonly List<Vector3> v=new();
        private readonly List<Vector3> n=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int> indices=new();
        public void Face(Span s,float x0,float x1,float z0,float z1,float lift,float scale,float u0=0,float v0=0)
        {
            int o=v.Count;
            v.Add(s.Point(x0,z0,lift));v.Add(s.Point(x0,z1,lift));
            v.Add(s.Point(x1,z1,lift));v.Add(s.Point(x1,z0,lift));
            for(int i=0;i<4;i++) n.Add(s.normal);
            uv.Add(new Vector2(u0,v0));uv.Add(new Vector2(u0,v0+(z1-z0)/scale));
            uv.Add(new Vector2(u0+(x1-x0)/scale,v0+(z1-z0)/scale));uv.Add(new Vector2(u0+(x1-x0)/scale,v0));
            indices.Add(o);indices.Add(o+1);indices.Add(o+2);indices.Add(o);indices.Add(o+2);indices.Add(o+3);
        }
        public void Fastener(Span s,float x,float z,float radius,float lift)
        {
            int o=v.Count;
            v.Add(s.Point(x,z,lift)); n.Add(s.normal);uv.Add(new Vector2(.21f,.31f));
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                v.Add(s.Point(x+radius*Mathf.Cos(a),z+radius*Mathf.Sin(a),lift));n.Add(s.normal);
                uv.Add(new Vector2(.21f+radius*Mathf.Cos(a),.31f+radius*Mathf.Sin(a)));
            }
            for(int i=0;i<12;i++){indices.Add(o);indices.Add(o+1+(i+1)%12);indices.Add(o+1+i);}
        }
        public void Save(Transform root,string folder,string name,Material material)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            string path=folder+"/"+name+".asset";
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(stored==null){AssetDatabase.CreateAsset(mesh,path);stored=mesh;}
            else{EditorUtility.CopySerialized(mesh,stored);EditorUtility.SetDirty(stored);UnityEngine.Object.DestroyImmediate(mesh);}
            var go=new GameObject(name){isStatic=true};go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=stored;
            go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
    }

    public static void Apply(Transform scenic,string folder)
    {
        var root=new GameObject("Two access ramps / drainage, expansion seams and non-slip shoulders");
        root.transform.SetParent(scenic,false);
        var alloy=Read("CS_PatchDeck");var rubber=Read("CS_Pavement");var enamel=Read("CS_SteelOcher");
        ApplyRamp(root.transform,folder,"South",new Span(new Vector3(0,3,0),new Vector3(0,0,9)),alloy,rubber,enamel);
        ApplyRamp(root.transform,folder,"North",new Span(new Vector3(3.1f,0,15),new Vector3(3.1f,3,24)),alloy,rubber,enamel);
        if(root.GetComponentsInChildren<Collider>().Length!=0) throw new InvalidOperationException("Ramp skins may not change collision.");
        Debug.Log("ATRIUM_RAMP_DETAIL both ramp surfaces / flush drainage and joint hardware, zero collision changes");
    }

    private static Material Read(string name) =>
        AssetDatabase.LoadAssetAtPath<Material>(Source+name+".mat") ??
        throw new InvalidOperationException("Missing ramp surface "+name);

    private static void ApplyRamp(Transform root,string folder,string name,Span s,Material metal,Material mat,Material warning)
    {
        var plate=new Surface();var slots=new Surface();var caution=new Surface();
        float width=HalfWidth-.22f;
        foreach(float z in new[]{.16f, s.metres*.33f,s.metres*.66f,s.metres-.18f})
        {
            // Assembly seams remain flush visually and leave the original physical slope untouched.
            slots.Face(s,-width,width,z-.104f,z+.104f,.0028f,3.5f,.14f,.38f);
            plate.Face(s,-width+.012f,width-.012f,z-.071f,z+.071f,.0041f,2f,.25f,.31f);
            for(int j=0;j<20;j++)
            {
                float x=-1.98f+j*.208f;
                slots.Face(s,x,x+.128f,z-.011f,z+.011f,.0062f,3.5f,.25f,.22f);
            }
            for(int j=0;j<7;j++) plate.Fastener(s,-1.98f+j*.66f,z-.034f,.009f,.0068f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*1.94f;
            slots.Face(s,x-.096f,x+.096f,.26f,s.metres-.28f,.0029f,3.5f,.11f,.61f);
            for(float z=.35f;z<s.metres-.35f;z+=.24f)
                plate.Face(s,x-.083f,x+.083f,z,z+.146f,.0046f,2f,.32f,z/2);
            foreach(float z in new[]{.47f,s.metres-1.10f})
                for(int i=0;i<4;i++) caution.Face(s,x-.111f,x+.111f,z+i*.134f,z+i*.134f+.075f,.007f,1.35f,.48f,.44f);
        }
        plate.Save(root,folder,"AT_Ramp_"+name+"_RolledSteel",metal);
        slots.Save(root,folder,"AT_Ramp_"+name+"_DrainRecesses",mat);
        caution.Save(root,folder,"AT_Ramp_"+name+"_WarningEnamel",warning);
    }
}
