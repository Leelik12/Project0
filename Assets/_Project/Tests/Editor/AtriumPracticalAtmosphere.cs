using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Short pools and subtle dust tied to the practical's optics, never room-wide fog.</summary>
internal static class AtriumPracticalAtmosphere
{
    internal static void Apply(Transform root,string folder)
    {
        var lights=root.GetComponentsInChildren<Light>(true);
        var positions=new List<Vector3>();
        var normals=new List<Vector3>();
        var uv=new List<Vector2>();
        var colors=new List<Color>();
        var triangles=new List<int>();
        var anchor=new GameObject("Local practical bounce and air");
        anchor.transform.SetParent(root,false);

        foreach(var light in lights)
        {
            if(light.type!=LightType.Spot) continue;
            if(light.shadows!=LightShadows.None)
            {
                var urp=new SerializedObject(light.GetUniversalAdditionalLightData());
                var tier=urp.FindProperty("m_AdditionalLightsShadowResolutionTier");
                if(tier!=null)
                {
                    tier.intValue=UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                    urp.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var key=light.name;
            float depth=key switch
            {
                "Fare inspection / sodium china hat"=>1.60f,
                "Gallery practical / 02 / night shift"=>1.45f,
                "Practical / Steam enamel pendant"=>.87f,
                "Practical / RX inspection pendant"=>.87f,
                "Practical / Portal sodium downlight"=>1.55f,
                "NORTH / shaded threshold pendant"=>1.14f,
                _=>0f
            };
            if(depth<=0f) continue;
            var t=light.transform;
            // Small, diffuse spill catches the underside and rim, not the whole stall or walkway.
            var bounce=new GameObject("Lens spill / "+key,typeof(Light));
            bounce.transform.SetParent(anchor.transform,false);
            bounce.transform.position=t.position + t.forward*.14f;
            var diffuse=bounce.GetComponent<Light>();
            diffuse.type=LightType.Point;
            diffuse.color=light.color;
            diffuse.range=1.16f;
            diffuse.intensity=.115f;
            diffuse.shadows=LightShadows.None;

            var height=depth;
            var start=t.position+t.forward*.105f;
            float spread=Mathf.Tan(light.spotAngle*.45f*Mathf.Deg2Rad)*.87f;
            Color tint=light.color.linear*(depth>1f?.025f:.032f);
            const int segments=24;
            int first=positions.Count;
            for(int i=0;i<segments;i++)
            {
                float angle=i*(2f*Mathf.PI/segments);
                Vector3 side=t.right*Mathf.Cos(angle)+t.up*Mathf.Sin(angle);
                Vector3 normal=(side-t.forward*spread).normalized;
                positions.Add(anchor.transform.InverseTransformPoint(start+side*.074f));
                positions.Add(anchor.transform.InverseTransformPoint(start+t.forward*height+side*(.074f+spread*height)));
                normals.Add(anchor.transform.InverseTransformDirection(normal));
                normals.Add(anchor.transform.InverseTransformDirection(normal));
                uv.Add(new(0,0)); uv.Add(new(0,1));
                colors.Add(tint); colors.Add(tint);
                int a=first+i*2,b=first+(i+1)%segments*2;
                triangles.Add(a); triangles.Add(b); triangles.Add(b+1);
                triangles.Add(a); triangles.Add(b+1); triangles.Add(a+1);
            }
        }
        if(positions.Count==0)return;
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Atrium/AtriumPracticalAir.shader");
        if(shader==null)throw new System.InvalidOperationException("Atrium local lamp scatter shader missing");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"/AT_practical_air.mat");
        if(mat==null)
        {
            mat=new Material(shader){name="AT practical lamp air"};
            AssetDatabase.CreateAsset(mat,folder+"/AT_practical_air.mat");
        }
        string path=folder+"/AT_practical_air_mesh.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null)
        {
            mesh=new Mesh{name="AT practical lamp air"};
            AssetDatabase.CreateAsset(mesh,path);
        }
        mesh.Clear();
        mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var holder=new GameObject("Local light shafts",typeof(MeshFilter),typeof(MeshRenderer));
        holder.transform.SetParent(anchor.transform,false);
        holder.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=holder.GetComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        Debug.Log($"ATRIUM_LOCAL_PRACTICALS spots={System.Array.FindAll(lights,l=>l.type==LightType.Spot).Length} air_triangles={triangles.Count/3}");
    }
}
