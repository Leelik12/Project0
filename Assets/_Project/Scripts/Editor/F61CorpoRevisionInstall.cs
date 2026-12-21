using System;
using System.IO;
using System.Linq;
using UnityEditor;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class F61CorpoRevisionInstall
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const string Logs = "Logs/LevelOverhaul/";
    static readonly string[] Maps = { "AlbedoTransparency", "Normal", "MetallicSmoothness" };
    static readonly string[] ShaderProperties = { "_BaseMap", "_BumpMap", "_MetallicGlossMap" };

    public static void ApplyAndPreview() { Apply(); F61ReviewV2QA.After(); }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int originalColliders = Count<Collider>(scene);
        int originalAgents = Count<NavMeshAgent>(scene);
        var wall = InstallMaterial("F61_Corpo_Enclosure", "F61V2_Wall_", false);
        var executive = InstallMaterial("F61_Corpo_ExecutiveResin", "F61_FloorLookdev_low_ExecutiveResin_", true);
        var service = InstallMaterial("F61_Corpo_ServiceScreed", "F61_FloorLookdev_low_ServiceScreed_", true);

        F61EnvelopeRepair.ApplyToOpenScene();
        Transform architecture = scene.GetRootGameObjects().Single(x => x.name == "F61 / Architecture Surface Pass").transform;
        var legacy = AssetDatabase.LoadAssetAtPath<Material>(Art + "F61_Architecture_Painter.mat");
        int replacements = 0;
        foreach (var renderer in architecture.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.sharedMaterial != legacy || renderer.name.StartsWith("Floor_", StringComparison.Ordinal)) continue;
            renderer.sharedMaterial = wall;
            replacements++;
        }
        // Recessed backpans use a separate material/UV layout; do not attach wall atlas to them.
        if (replacements < 20) throw new InvalidDataException("Unexpected F61 wall coverage: " + replacements);

        F61ContinuousFloor.Apply(scene, executive, service);
        F61PortalV2.Apply(scene);
        F61HumanCastInstall.Apply(scene);
        F61CorpoLightingV2.Apply(scene);
        if (Count<NavMeshAgent>(scene) != originalAgents)
            throw new InvalidDataException("F61 changed the number of agent bindings");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save F61");
        File.WriteAllText(Logs + "F61CorpoRevisionSaved.txt",
            $"wallBatches={replacements}\ncolliders={originalColliders}->{Count<Collider>(scene)}\nagents={originalAgents}\n");
        Debug.Log($"F61 corpo revision saved: walls={replacements}, agents={originalAgents}.");
        F61HumanCastInstall.ValidateSaved();
    }

    public static void PolishAndPreview()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int before = Count<Collider>(scene);
        F61ThresholdV3.ApplyActive();
        InstallTransom(scene);
        F61ReadableZonesV3.Apply(scene);
        F61HumanCastInstall.ValidateSaved();
        if (Count<Collider>(scene) != before + 2)
            throw new InvalidDataException("Expected only the two confirmed missing door treads to gain support colliders");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save F61 visual polish");
        Debug.Log("F61 visual polish saved; actual two support treads, no other physics changes, distinct functional wayfinding.");
        F61ReviewV2QA.After();
    }

    static void InstallTransom(Scene scene)
    {
        const string src = "ArtSource/LevelOverhaul/HighFloor/F61_TransomLight_low.fbx";
        const string dst = Art + "F61_TransomLight_low.fbx";
        var shroud = InstallMaterial("F61_Corpo_TransomHousing", "F61_TransomLight_low_Shroud_", false);
        var lens = InstallMaterial("F61_Corpo_TransomCeramic", "F61_TransomLight_low_Lens_", false);
        lens.EnableKeyword("_EMISSION");
        lens.SetColor("_EmissionColor", new Color(.93f,.25f,.055f) * 2.45f);
        EditorUtility.SetDirty(lens);
        File.Copy(src,dst,true);
        AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceSynchronousImport);
        var im = (ModelImporter) AssetImporter.GetAtPath(dst);
        im.bakeAxisConversion = true;
        im.importNormals = ModelImporterNormals.Import;
        im.importTangents = ModelImporterTangents.CalculateMikk;
        im.SaveAndReimport();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
        var housingMesh = model.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name.StartsWith("GateShroud",StringComparison.Ordinal)).sharedMesh;
        var lensMesh = model.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name.StartsWith("GateLens",StringComparison.Ordinal)).sharedMesh;
        var room = scene.GetRootGameObjects().Single(r=>r.name=="F61 / Two-level North Conference").transform;
        var lintel = room.Cast<Transform>().Single(t=>t.name=="Portal / lintel").GetComponent<Renderer>();
        var port = room.Cast<Transform>().Single(t=>t.name=="West gallery / unified transfer entrance");
        var old = port.Cast<Transform>().SingleOrDefault(t=>t.name=="Corpo transom / engineered light and ID");
        if(old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var rig = new GameObject("Corpo transom / engineered light and ID").transform;
        rig.SetParent(port,false);
        var slab = room.Cast<Transform>().Single(t=>t.name=="Conference port / grounded machined sill").GetComponent<Renderer>();
        slab.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Corpo_ServiceScreed.mat");
        lintel.sharedMaterial = slab.sharedMaterial;
        var label = room.Cast<Transform>().Single(t=>t.name=="F61 / NORTH CONFERENCE / TRANSFER").GetComponent<TextMeshPro>();
        label.enabled=false; // Replace, rather than crowd the original with a second sign.
        var font = label.font;
        var b=lintel.bounds;
        foreach(float side in new[]{-1f,1f})
        {
            Vector3 outward=Vector3.right*side;
            float face=side>0?b.max.x:b.min.x;
            var center=new Vector3(face,710.941f,b.center.z);
            Mount(housingMesh,shroud,center+outward*.008f,new Vector3(2.30f,.051f,.026f),outward,"Machined anode housing");
            Mount(lensMesh,lens,center+outward*.023f,new Vector3(2.21f,.016f,.007f),outward,"Recessed amber ceramic diffuser");
            var item=new GameObject("North conference / flush identity",typeof(RectTransform),typeof(TextMeshPro));
            item.transform.SetParent(rig,false);
            item.transform.SetPositionAndRotation(new Vector3(face,710.875f,b.center.z)+outward*.0025f,Quaternion.LookRotation(-outward,Vector3.up));
            var faceText=item.GetComponent<TextMeshPro>();
            faceText.font=font; faceText.fontSize=.34f; faceText.alignment=TextAlignmentOptions.Center;
            faceText.rectTransform.sizeDelta=new Vector2(2.21f,.081f);
            faceText.textWrappingMode=TextWrappingModes.NoWrap;
            faceText.color=new Color(.91f,.93f,.97f);
            faceText.text=side>0?"02   /   NORTH CONFERENCE":"02   /   CONFERENCE TRANSFER";
        }

        var corp = scene.GetRootGameObjects().Single(r=>r.name=="F61 / Corporate and service clearance").transform.Cast<Transform>().Single(t=>t.name=="F61 / Corporate reader");
        var transfer=room.Cast<Transform>().Single(t=>t.name=="F61 / Conference transfer");
        foreach(var term in new[]{corp,transfer})
        {
            bool isCorp=term==corp;
            var faces=term.GetComponentsInChildren<TextMeshPro>(true);
            var heading=faces.Single(f=>f.text==(isCorp?"CORPORATE / ROOM 2":"CONFERENCE TRANSFER"));
            heading.text=isCorp?"01 / ACCESS":"02 / TRANSFER";
            heading.color=isCorp?new Color(1f,.77f,.43f):new Color(.49f,1f,.92f);
            if(!isCorp)continue;
            var r=term.GetComponentsInChildren<MeshRenderer>(true).Single(m=>m.name=="HF12_AccessPedestal");
            var mats=r.sharedMaterials;
            int swaps=0;
            for(int index=0;index<mats.Length;index++)
            {
                if(!mats[index] || !mats[index].name.StartsWith("HF_Aqua",StringComparison.Ordinal))continue;
                mats[index]=AssetDatabase.LoadAssetAtPath<Material>(Art+"F61_Arch_Amber.mat");swaps++;
            }
            if(swaps>0){r.sharedMaterials=mats;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
            Debug.Log("F61 access reader dedicated amber slots "+swaps);
        }
        Debug.Log("F61 transom: physical low/high + Painter VR-visible double-sided diffuser, flush English labels, two reader identities and a matte grounded sill.");

        void Mount(Mesh mesh,Material mat,Vector3 center,Vector3 dimensions,Vector3 outward,string name)
        {
            var bb=mesh.bounds;
            var order=Enumerable.Range(0,3).OrderByDescending(i=>bb.size[i]).ToArray();
            // ModelImporter can leave the centimetre conversion on each FBX node.
            // These are Mesh-local bounds, not metres in the imported prefab.
            float length=bb.size[order[0]], height=bb.size[order[1]], depth=bb.size[order[2]];
            if (!(length > 0f && length < float.PositiveInfinity &&
                  height/length > .001f && height/length < .25f &&
                  depth/height > .001f && depth/height < .95f))
                throw new InvalidDataException($"Invalid transom profile {mesh.name}, mesh-local size={bb.size.ToString("F7")}");
            Vector3[] bases={Vector3.right,Vector3.up,Vector3.forward};
            Vector3 longAxis=bases[order[0]], highAxis=bases[order[1]];
            var source=Quaternion.LookRotation(Vector3.Cross(longAxis,highAxis),highAxis);
            var final=Quaternion.LookRotation(outward,Vector3.up)*Quaternion.Inverse(source);
            var dims=Vector3.one;
            dims[order[0]]=dimensions.x/bb.size[order[0]];
            dims[order[1]]=dimensions.y/bb.size[order[1]];
            dims[order[2]]=dimensions.z/bb.size[order[2]];
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(rig,false);
            go.transform.SetPositionAndRotation(center-final*Vector3.Scale(dims,bb.center),final);
            go.transform.localScale=dims;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Faces point along world X, width along Z. Check the actual renderer,
            // not the authored-unit assumption that failed on the imported mesh.
            var expectedSize=new Vector3(dimensions.z,dimensions.y,dimensions.x);
            var mounted=r.bounds;
            if ((mounted.center-center).sqrMagnitude>4e-6f || (mounted.size-expectedSize).sqrMagnitude>4e-6f)
                throw new InvalidDataException($"Misplaced {name}: center {mounted.center} vs {center}, size {mounted.size.ToString("F5")} vs {expectedSize.ToString("F5")}");
            Debug.Log($"F61 transom mounted {mesh.name}: local {bb.size.ToString("F7")}, world {mounted.size.ToString("F5")}");
        }
    }


    public static void ApplyV4AndPreview()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int colliders = Count<Collider>(scene);
        int agents = Count<NavMeshAgent>(scene);
        F61WayfindingV4.Apply(scene);
        F61CorridorReadabilityV4.Apply(scene);
        RefreshVerifiedPainterMaps();
        F61HumanCastInstall.ValidateSaved();
        if (Count<Collider>(scene) != colliders || Count<NavMeshAgent>(scene) != agents)
            throw new InvalidDataException("F61 visual revision changed collider or enemy bindings");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save F61 V4");
        Debug.Log($"F61 V4 saved: {colliders} colliders and {agents} enemy bindings unchanged.");
        F61ReviewV2QA.After();
    }

    // Refresh Painter receipts in place; preserve material GUIDs and scene assignments.
    public static void RefreshVerifiedPainterMaps()
    {
        InstallMaterial("F61_Corpo_ExecutiveResin", "F61_FloorLookdev_low_ExecutiveResin_", true);
        InstallMaterial("F61_Corpo_ServiceScreed", "F61_FloorLookdev_low_ServiceScreed_", true);
        InstallMaterial("F61_Corpo_TransomHousing", "F61_TransomLight_low_Shroud_", false);
        InstallMaterial("F61_Corpo_TransomCeramic", "F61_TransomLight_low_Lens_", false);
        AssetDatabase.SaveAssets();
    }

    static int Count<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().Sum(r => r.GetComponentsInChildren<T>(true).Length);

    static Material InstallMaterial(string name, string painterPrefix, bool repeats)
    {
        for (int i = 0; i < Maps.Length; i++)
        {
            string src = Logs + painterPrefix + Maps[i] + ".png";
            if (!File.Exists(src)) throw new FileNotFoundException("Painter export missing", src);
            string dst = Art + name + "_" + Maps[i] + ".png";
            File.Copy(src, dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            var im = (TextureImporter) AssetImporter.GetAtPath(dst);
            im.textureType = i == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default;
            im.sRGBTexture = i == 0;
            im.mipmapEnabled = true;
            im.filterMode = FilterMode.Trilinear;
            im.anisoLevel = 4;
            im.wrapMode = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            im.maxTextureSize = repeats ? 1024 : 2048;
            im.alphaSource = i == 2 ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            im.textureCompression = TextureImporterCompression.CompressedHQ;
            im.SaveAndReimport();
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
        if (!mat)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidDataException("URP Lit shader missing");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, Art + name + ".mat");
        }
        for (int i = 0; i < Maps.Length; i++)
            mat.SetTexture(ShaderProperties[i], AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + "_" + Maps[i] + ".png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", repeats ? .90f : .89f);
        mat.SetFloat("_BumpScale", repeats ? .55f : .65f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
