using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Local finishes and a static box-projected reflection. No shared PBR donors are edited.</summary>
public sealed class AtriumAlleyFinishes
{
    private const string Shared = "Assets/_Project/Art/CyberStreet/";
    private const string Studio = "Assets/ThirdParty/Props and Interier/Brick Project Studio/Apartment Kit/Common/Textures/Surface/";
    private const string Content = "Assets/_Project/Scenes/Atrium";
    private const string ProbeTexture = Content+"/AT_AlleyLocalReflection.exr";
    private const string Alias = "ALLEY / Static reflection / worktops";
    private readonly string folder;
    public readonly Material Worktop, WorktopLip, FoodPaint, ClinicPaint, Powder, Post, Kick, Rubber, Canvas;

    public AtriumAlleyFinishes(string folder)
    {
        this.folder=folder;
        Worktop=Brushed("CounterSatin",new(.73f,.72f,.68f),.88f,.56f,.58f);
        WorktopLip=Brushed("CounterLip",new(.52f,.51f,.48f),.84f,.47f,.49f);
        var petrol=Read("CS_SteelPetrol");
        var ocher=Read("CS_SteelOcher");
        var floor=Read("CS_Pavement");
        var wornSteel=Read("CS_PatchDeck");
        // Dark painted frontage keeps the actual punch marks and chips; orange oxide is confined to the plinth.
        FoodPaint=PowderCoat("FoodEnamel",petrol,new(1.12f,1.08f,.96f),.38f,.46f,
            new Vector2(.84f,.77f),new Vector2(.23f,.16f));
        FoodPaint.SetFloat("_OcclusionStrength",.53f);
        ClinicPaint=PowderCoat("ClinicEnamel",petrol,new(.86f,.97f,.92f),.37f,.29f,
            new Vector2(.45f,.48f),new Vector2(.047f,.43f));
        Powder=PowderCoat("ServicePowder",petrol,new(.66f,.70f,.67f),.31f,.28f,
            new Vector2(.56f,.46f),new Vector2(.37f,.51f));
        // Hybrid painted/worn steel: scanned broad wear and dents remain readable in indirect light;
        // residual exposed steel supplies a satin lobe, rather than a dark mirror everywhere.
        Post=Coat("DarkPostSteel",wornSteel,new(.99f,1.02f,1.08f),.39f,.66f,
            new Vector2(.94f,.99f),new Vector2(.19f,.13f));
        Post.SetTexture("_MetallicGlossMap",null);
        Post.DisableKeyword("_METALLICSPECGLOSSMAP");
        Post.SetFloat("_Metallic",.23f);
        Post.SetFloat("_OcclusionStrength",.57f);
        Post.SetOverrideTag("AlleyGrain",string.Empty); // do not stretch the photographed wear like brushed stock
        Kick=Coat("ReplaceableKickPlate",ocher,new(.72f,.66f,.59f),.34f,.52f,
            new Vector2(.67f,.42f),new Vector2(.28f,.22f));
        Rubber=Coat("TexturedRubber",floor,new(.16f,.16f,.151f),.21f,.31f,
            new Vector2(1f,1f),new Vector2(.23f,.22f));
        Rubber.DisableKeyword("_METALLICSPECGLOSSMAP");
        Rubber.SetTexture("_MetallicGlossMap",null); Rubber.SetFloat("_Metallic",0);
        Rubber.SetFloat("_Smoothness",.23f);
        Rubber.SetOverrideTag("AlleyRepeat",".43");
        EditorUtility.SetDirty(Rubber);

        Canvas=Coat("WaxedCanvasLining",Read("CS_MarketFabric"),new(.71f,.64f,.58f),.20f,.30f,
            Vector2.one,Vector2.zero);
        Canvas.SetFloat("_Cull",2); // render only the lining face; other side is the real pressed metal.
        Canvas.doubleSidedGI=false;
        Canvas.DisableKeyword("_METALLICSPECGLOSSMAP");
        Canvas.SetTexture("_MetallicGlossMap",null);Canvas.SetFloat("_Metallic",0);
        Canvas.SetFloat("_Smoothness",.22f);
        EditorUtility.SetDirty(Canvas);

        FoodPaint.SetOverrideTag("AlleyRepeat","1.85");
        ClinicPaint.SetOverrideTag("AlleyRepeat","1.63");
        Powder.SetOverrideTag("AlleyRepeat","1.78");
        Post.SetOverrideTag("AlleyRepeat","1.44");
        Kick.SetOverrideTag("AlleyRepeat",".97");
        foreach(var m in new[]{FoodPaint,ClinicPaint,Powder,Post,Kick}) EditorUtility.SetDirty(m);
    }

    private Material Brushed(string key,Color tint,float metallic,float roughGloss,float normals)
    {
        var m=Load(key,Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap",Texture("BrushedMetal_A","f777047004de95f4ba34895907052505"));
        m.SetTexture("_BumpMap",Texture("BrushedMetal_N","9c068687252a67747a8ff9e098cbf47b"));
        m.SetTexture("_MetallicGlossMap",null);
        m.SetTexture("_OcclusionMap",null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.DisableKeyword("_OCCLUSIONMAP");
        m.EnableKeyword("_NORMALMAP");
        m.SetTextureScale("_BaseMap",Vector2.one);m.SetTextureOffset("_BaseMap",Vector2.zero);
        m.SetColor("_BaseColor",tint);
        m.SetFloat("_Metallic",metallic);
        m.SetFloat("_Smoothness",roughGloss);
        m.SetFloat("_BumpScale",normals);
        m.SetFloat("_SpecularHighlights",1);m.SetFloat("_EnvironmentReflections",1);
        m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetOverrideTag("AlleyGrain","lengthwise");
        EditorUtility.SetDirty(m);
        return m;
    }

    private Material PowderCoat(string key,Material donor,Color modulation,float smoothness,float normalScale,Vector2 scale,Vector2 offset)
    {
        var m=Coat(key,donor,modulation,smoothness,normalScale,scale,offset);
        // Paint is a dielectric, not a fully metallic layer. Exposed metal belongs on the separate skirting/stops.
        m.SetTexture("_MetallicGlossMap",null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic",.01f);
        m.SetFloat("_Smoothness",smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    private Material Coat(string key,Material donor,Color modulation,float smoothness,float bump,Vector2 scale,Vector2 offset)
    {
        var m=Load(key,donor.shader);
        m.CopyPropertiesFromMaterial(donor);
        m.SetColor("_BaseColor",donor.GetColor("_BaseColor")*modulation);
        m.SetFloat("_Smoothness",smoothness);
        m.SetFloat("_BumpScale",bump);
        m.SetTextureScale("_BaseMap",scale);m.SetTextureOffset("_BaseMap",offset);
        if(m.HasProperty("_BumpMap")) {m.SetTextureScale("_BumpMap",scale);m.SetTextureOffset("_BumpMap",offset);}
        if(m.HasProperty("_OcclusionMap")) {m.SetTextureScale("_OcclusionMap",scale);m.SetTextureOffset("_OcclusionMap",offset);}
        if(m.HasProperty("_MetallicGlossMap")) {m.SetTextureScale("_MetallicGlossMap",scale);m.SetTextureOffset("_MetallicGlossMap",offset);}
        EditorUtility.SetDirty(m);
        return m;
    }

    private Material Load(string key,Shader shader)
    {
        var path=folder+"/AT_AL_Surface_"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null) {m=new Material(shader){name="AT_AL_Surface_"+key};AssetDatabase.CreateAsset(m,path);}
        if(m.shader!=shader)m.shader=shader;
        return m;
    }

    private static Material Read(string n)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(Shared+n+".mat");
        if(m==null)throw new InvalidOperationException("Alley PBR donor not found: "+n);
        return m;
    }

    private static Texture2D Texture(string name,string guid)
    {
        var path=Studio+name+".png";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(tex==null || AssetDatabase.AssetPathToGUID(path)!=guid)
            throw new InvalidOperationException("Alley brush texture does not match authoring GUID: "+path);
        return tex;
    }

    public static void ConfigureReflection(Transform alley)
    {
        var host=new GameObject(Alias);
        host.transform.SetParent(alley,false);
        host.transform.position=new Vector3(-.26f,1.61f,11.50f);
        var p=host.AddComponent<ReflectionProbe>();
        p.center=new Vector3(0,.35f,0); p.size=new Vector3(7.5f,4.2f,7.2f);
        p.intensity=.63f; p.blendDistance=.71f; p.importance=3;
        p.boxProjection=true; p.hdr=true; p.resolution=128;
        p.nearClipPlane=.16f;p.farClipPlane=33f;p.shadowDistance=0f;
        int hide=LayerMask.GetMask("Player","Enemy","UI","Ignore Raycast");
        p.cullingMask=~hide;
        var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(ProbeTexture);
        p.mode=ReflectionProbeMode.Custom;
        p.customBakedTexture=cube;
        p.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
    }

    /// <summary>Call after authoring, before D3D review. It purposely excludes all other loaded scenes.</summary>
    public static void BakeStandalone()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
        {
            Debug.LogWarning("ATRIUM_LOCAL_REFLECTION skipped without a graphics device; no runtime probe is enabled.");
            return;
        }
        // Never close dirty open scenes from an interactive Editor invocation.
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save dirty scenes before baking alley reflection.");
        var scene=EditorSceneManager.OpenScene(AtriumSceneBuilder.ScenePath,OpenSceneMode.Single);
        var probes=scene.GetRootGameObjects();
        ReflectionProbe selected=null;
        foreach(var root in probes)
        foreach(var p in root.GetComponentsInChildren<ReflectionProbe>(true))
            if(p.name==Alias) selected=p;
        if(selected==null)throw new InvalidOperationException("Alley reflection probe not found in Atrium.unity.");
        var prev=selected.customBakedTexture;
        selected.customBakedTexture=null;
        selected.mode=ReflectionProbeMode.Baked;
        bool baked=false;
        try
        {
            baked=Lightmapping.BakeReflectionProbe(selected,ProbeTexture);
            AssetDatabase.ImportAsset(ProbeTexture,ImportAssetOptions.ForceSynchronousImport);
        }
        finally
        {
            selected.mode=ReflectionProbeMode.Custom;
            selected.customBakedTexture=baked?AssetDatabase.LoadAssetAtPath<Cubemap>(ProbeTexture):prev;
            selected.enabled=true;
        }
        if(!baked || selected.customBakedTexture==null)throw new InvalidOperationException("Unity did not produce the local alley cubemap.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ATRIUM_LOCAL_REFLECTION 128px HDR box-projected cubemap baked; runtime additional capture cost 0.");
    }
}
