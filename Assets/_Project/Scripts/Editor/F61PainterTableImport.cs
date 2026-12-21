using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class F61PainterTableImport
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Source = "ArtSource/LevelOverhaul/HighFloor/F61Table_Painter_low.fbx";
    const string Fbx = Art + "F61Table_Painter_low.fbx";
    const string OldFbx = Art + "HF05_ConferenceSpine.fbx";
    const string MountName = "Central walnut conference table / close combat flank";
    const string NewName = "F61 / Painter finished table";
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("F61 install is an Edit Mode operation.");
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var mount = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==MountName);
        if(mount.Cast<Transform>().Any(t=>t.name==NewName)) { Debug.Log("F61 Painter table is already installed."); return; }
        var original=mount.GetComponentsInChildren<MeshFilter>(true).Single();
        var legacy=original.GetComponent<MeshRenderer>();
        var collider=mount.GetComponent<BoxCollider>();
        if(!legacy || !collider) throw new InvalidOperationException("Expected original render and cover collider.");
        var inFiles=new[]{"AlbedoTransparency","Normal","MetallicSmoothness"};
        var outFiles=new[]{"F61_Table_Albedo.png","F61_Table_Normal.png","F61_Table_MetallicSmoothness.png"};
        var legacyBounds=legacy.bounds;
        for(int i=0;i<inFiles.Length;i++)
            File.Copy("Logs/LevelOverhaul/F61Table_Painter_low_F61_Table_"+inFiles[i]+".png", Art+outFiles[i], false);
        File.Copy(Source,Fbx,false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for(int i=0;i<outFiles.Length;i++)
        {
            var ti=(TextureImporter)AssetImporter.GetAtPath(Art+outFiles[i]);
            ti.textureType=i==1?TextureImporterType.NormalMap:TextureImporterType.Default;
            ti.sRGBTexture=i==0; ti.mipmapEnabled=true; ti.wrapMode=TextureWrapMode.Clamp;
            ti.maxTextureSize=2048; ti.alphaSource=i==2?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            ti.textureCompression=TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="F61_Table_Substance"};
        mat.SetColor("_BaseColor",Color.white);
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+outFiles[0]));
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+outFiles[1]));
        mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+outFiles[2]));
        mat.SetFloat("_Smoothness",1f); mat.SetFloat("_BumpScale",.8f);
        mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        AssetDatabase.CreateAsset(mat,Art+"F61_Table_Substance.mat");
        var model=(ModelImporter)AssetImporter.GetAtPath(Fbx);
        model.bakeAxisConversion=true; model.importAnimation=false;
        model.importNormals=ModelImporterNormals.Import;
        model.importTangents=ModelImporterTangents.CalculateMikk;
        model.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"F61_Table"),mat);
        model.SaveAndReimport();
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
        var newObj=(GameObject)PrefabUtility.InstantiatePrefab(asset,mount);
        newObj.name=NewName;
        var renders=newObj.GetComponentsInChildren<MeshRenderer>();
        if(renders.Length!=4) throw new InvalidOperationException("Expected four imported table shell parts, found "+renders.Length);
        foreach(var ren in renders) if(ren.sharedMaterial!=mat) ren.sharedMaterial=mat;
        Bounds nb=renders[0].bounds;
        foreach(var ren in renders) nb.Encapsulate(ren.bounds);
        Debug.Log($"F61 shell old world {legacyBounds}, new {nb}, mount basis {mount.rotation.eulerAngles}");
        if(Mathf.Abs(nb.size.y-.675f)>.025f ||
           Mathf.Abs(nb.min.y-legacyBounds.min.y)>.025f ||
           Mathf.Abs(nb.size.x-legacyBounds.size.x)>.05f || Mathf.Abs(nb.size.z-legacyBounds.size.z)>.05f)
            throw new InvalidDataException("Imported table size/orientation differs from existing physical placement.");
        var lm=(ModelImporter)AssetImporter.GetAtPath(OldFbx);
        bool read=lm.isReadable;
        try
        {
            if(!read) { lm.isReadable=true; lm.SaveAndReimport(); }
            var src=original.sharedMesh;
            var decor=KeepDesktopAccessories(src,mount.worldToLocalMatrix*original.transform.localToWorldMatrix);
            AssetDatabase.CreateAsset(decor,Art+"F61_Table_RetainedAccessories.asset");
            original.sharedMesh=decor;
            PrefabUtility.RecordPrefabInstancePropertyModifications(original);
        }
        finally
        {
            if(!read) { lm=(ModelImporter)AssetImporter.GetAtPath(OldFbx); lm.isReadable=false; lm.SaveAndReimport(); }
        }
        if(!collider.enabled || original.sharedMesh.name!="F61_Table_RetainedAccessories" || newObj.transform.parent!=mount)
            throw new InvalidDataException("F61 table placement validation failed.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save F61.");
        Debug.Log("F61 PAINTER PASS. Original props and cover collider retained; four shell parts use exported Painter maps.");
    }

    static Mesh KeepDesktopAccessories(Mesh src,Matrix4x4 toMount)
    {
        var v=src.vertices; var n=v.Length;
        var roots=Enumerable.Range(0,n).ToArray();
        int Root(int i) { while(i!=roots[i]) {roots[i]=roots[roots[i]];i=roots[i];}return i; }
        void Join(int a,int b) { roots[Root(a)]=Root(b); }
        var weld=new Dictionary<Vector3,int>();
        for(int i=0;i<n;i++) if(weld.TryGetValue(v[i],out int other)) Join(i,other); else weld.Add(v[i],i);
        var tris=Enumerable.Range(0,src.subMeshCount).Select(i=>src.GetTriangles(i)).ToArray();
        foreach(var part in tris) for(int j=0;j<part.Length;j+=3){Join(part[j],part[j+1]);Join(part[j],part[j+2]);}
        var low=new Dictionary<int,float>();
        var peak=float.MinValue;
        for(int i=0;i<n;i++) {
            int k=Root(i); float y=toMount.MultiplyPoint3x4(v[i]).y;
            if(!low.TryGetValue(k,out float y0)||y<y0)low[k]=y;
            peak=Mathf.Max(y,peak);
        }
        var copy=UnityEngine.Object.Instantiate(src);
        copy.name="F61_Table_RetainedAccessories";
        float maxX=0; int kept=0;
        var keptVertices=new List<Vector3>();
        for(int s=0;s<tris.Length;s++)
        {
            var keep=new List<int>(); var indices=tris[s];
            for(int j=0;j<indices.Length;j+=3) if(low[Root(indices[j])]> .837f)
            {
                for(int l=0;l<3;l++){int idx=indices[j+l]; keep.Add(idx); keptVertices.Add(v[idx]); maxX=Mathf.Max(maxX,Mathf.Abs(toMount.MultiplyPoint3x4(v[idx]).x));}
                kept++;
            }
            copy.SetTriangles(keep,s,false);
        }
        Debug.Log($"F61 retained accessory tris={kept}, maxX={maxX}, original peak={peak}");
        if(kept<150 || kept>tris.Sum(x=>x.Length)/3*.9f || peak<1.10f || maxX>1.66f)
            throw new InvalidDataException("Original table accessory selection failed; not saving the scene.");
        var bb=new Bounds(keptVertices[0],Vector3.zero);foreach(var vv in keptVertices)bb.Encapsulate(vv);copy.bounds=bb;
        return copy;
    }
}


