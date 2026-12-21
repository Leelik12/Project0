using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>Verified visual kit prefabs. Scene authors keep the collision and lighting of their space.</summary>
public static class ZeroCommonModularKit
{
    public const string Root="Assets/_Project/Art/LevelOverhaul/Common/";
    public const string Prefabs=Root+"Prefabs/";
    public static readonly string[] Names={
        "TD01_Wall","TD02_WallCorner","TD03_WallEnd","TD04_DoorFrame",
        "TD05_LowBaffle","TD06_HighBaffle","TD07_Rail","TD08_RailJunction",
        "TD09_Deck","TD10_Grille","TD11_CableStraight","TD12_CableElbow",
        "TD13_Pendant","TD14_Sconce","TD15_SignFrame","TD16_ProtectedEnclosure"
    };

    public static void BuildValidatedPrefabs()
    {
        if(!AssetDatabase.IsValidFolder(Prefabs.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Prefabs");
        using var report=new StreamWriter("Logs/LevelOverhaul/CommonKit-import.txt");
        int triangles=0;
        foreach(var name in Names)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+name+".fbx");
            if(!model || !model.GetComponentInChildren<MeshFilter>(true))
                throw new InvalidDataException("Common kit model missing: "+name);
            var holder=new GameObject(name);
            try
            {
                var item=(GameObject)PrefabUtility.InstantiatePrefab(model,holder.transform);
                item.name="Authored PBR geometry";
                var filters=item.GetComponentsInChildren<MeshFilter>(true);
                var renderers=item.GetComponentsInChildren<MeshRenderer>(true);
                int local=0;
                foreach(var filter in filters)
                {
                    if(!filter.sharedMesh || filter.sharedMesh.vertexCount==0 || !filter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                        throw new InvalidDataException(name+" has empty or UV-less geometry.");
                    for(int i=0;i<filter.sharedMesh.subMeshCount;i++) local+=(int)filter.sharedMesh.GetIndexCount(i)/3;
                }
                if(local<24 || local>22000 || renderers.Length==0 || renderers.Any(r=>r.sharedMaterials.Length==0 ||
                    r.sharedMaterials.Any(m=>!m || !m.shader || !m.shader.name.StartsWith("Universal Render Pipeline/",StringComparison.Ordinal))))
                    throw new InvalidDataException(name+" has invalid budget or URP material remap: "+local);
                var path=Prefabs+name+".prefab";
                PrefabUtility.SaveAsPrefabAsset(holder,path,out bool ok);
                if(!ok) throw new IOException("Could not save "+path);
                triangles+=local;
                report.WriteLine($"{name} triangles={local} renderers={renderers.Length} pbr=true");
                report.Flush();
            }
            finally{Object.DestroyImmediate(holder);}
        }
        AssetDatabase.SaveAssets();
        report.WriteLine($"COMMON_KIT verified_prefabs={Names.Length} triangles={triangles}; visual only, no colliders or shadow-casting lights added.");
    }
}
