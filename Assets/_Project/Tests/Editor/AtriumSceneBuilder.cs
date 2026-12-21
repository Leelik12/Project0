using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

/// <summary>Reproducible authoring runner. Only writes Atrium and its own material/nav assets.</summary>
public static class AtriumSceneBuilder
{
    public const string ScenePath = "Assets/_Project/Scenes/Atrium.unity";
    private const string SourcePath = "Assets/_Project/Scenes/HighFloor.unity";
    private const string ContentDir = "Assets/_Project/Scenes/Atrium";
    private const string Art = "Assets/_Project/Art/Atrium/";
    public const string SceneGuid = "a88f2a4b39c14524a19734ad2052d38f";
    public static readonly Vector3 Arrival = new(0, 3, -2.35f);
    public static readonly Vector3 UpperRoute = new(-6.9f, 3, 10.1f);
    public static readonly Vector3 ServiceRoute = new(.75f, 0, 11.5f);
    public static readonly Vector3 Convergence = new(-.35f, 3, 25f);
    public static readonly Vector3 Lift = new(0, 3, 27.1f);
    private static Material stone, facade, panel, dark, frame, warm, cool, tealGlass, amberRubber, clearGallery;
    private static readonly Color Aqua = new(.29f,.92f,1f);
    private static readonly Color Amber = new(1f,.68f,.24f);

    [MenuItem("Tools / TechnoDeath / Author Atrium")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the Atrium authoring pass outside Play mode.");
        foreach (var dirty in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
            if (dirty.path == ScenePath && dirty.isDirty)
                throw new InvalidOperationException("Atrium has unsaved edits; save them before regenerating.");
        var loaded = SceneManager.GetSceneByPath(ScenePath);
        if (loaded.IsValid() && loaded.isLoaded) EditorSceneManager.CloseScene(loaded, true);

        var previous = SceneManager.GetActiveScene();
        var source = SceneManager.GetSceneByPath(SourcePath);
        bool opened = !source.IsValid() || !source.isLoaded;
        if (opened) source = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            if (!AssetDatabase.IsValidFolder(ContentDir))
                AssetDatabase.CreateFolder("Assets/_Project/Scenes", "Atrium");
            Materials();
            var shell = new GameObject("01 / Архитектура и навигация");
            var scenic = new GameObject("02 / Свет, дизайн и ориентиры");
            var actors = new GameObject("03 / Кампания");
            Geometry(shell.transform, scenic.transform);
            AtriumShellFinish.Build(scenic.transform, ContentDir);
            Dressing(shell.transform, scenic.transform);
            var controller = Campaign(scene, source, actors.transform, scenic.transform);
            AtriumNightDistrict.Build(shell.transform, scenic.transform, ContentDir);
            var galleryGuard = new AtriumDetailCollisionGuard(scene, "gallery and cover skins");
            AtriumGalleryDetail.Apply(shell.transform, scenic.transform, ContentDir);
            AtriumLowerCoverDetail.Apply(shell.transform, scenic.transform, ContentDir);
            galleryGuard.Validate();
            AtriumRealismPass.Build(shell.transform, scenic.transform, actors.transform, ContentDir);
            AtriumAlleyBuilder.Build(shell.transform, scenic.transform, ContentDir);
            var detailGuard = new AtriumDetailCollisionGuard(scene, "arrival, market, ramps, service and lift");
            AtriumArrivalPass.Apply(shell.transform, scenic.transform, ContentDir);
            AtriumDispensaryPass.Apply(shell.transform, scenic.transform, ContentDir);
            AtriumRampDetail.Apply(scenic.transform, ContentDir);
            AtriumRearService.Build(scenic.transform);
            AtriumNorthCheckpoint.Install(scenic.transform);
            AtriumRouteProps.Apply(scenic.transform, ContentDir);
            detailGuard.Validate();
            if (opened && source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
            var surface = Bake(shell);
            ValidateBakedPaths(surface);
            ApplyLighting(scenic.transform);
            CreatePreviewMarkers(scenic.transform);
            EditorSceneManager.MarkSceneDirty(scene);

            if (!File.Exists(ScenePath + ".meta"))
                File.WriteAllText(ScenePath + ".meta", "fileFormatVersion: 2\nguid: " + SceneGuid + "\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed saving the actual Atrium scene.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (AssetDatabase.AssetPathToGUID(ScenePath) != SceneGuid)
                throw new InvalidOperationException("Atrium GUID disagrees with Build Settings.");
            Debug.Log($"Atrium Build complete: {controller.enemies.Length} opponents; both routes passed; scene and baked NavMesh saved.");
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (opened && source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void Materials()
    {
        stone = Mat("AT_floor_brushed", new(.18f,.22f,.26f), .22f, .52f);
        facade = Mat("AT_cladding_ceramic", new(.29f,.33f,.37f), .18f, .53f);
        panel = Mat("AT_pier_satin", new(.095f,.125f,.16f), .29f, .65f);
        dark = Mat("AT_dark_rubber", new(.042f,.057f,.072f), .12f, .22f);
        frame = Mat("AT_bead_anodized", new(.35f,.48f,.52f), .63f, .52f);
        amberRubber = Mat("AT_service_tile", new(.25f,.14f,.079f), .14f, .42f);
        cool = Mat("AT_cyan_light", new(.1f,.65f,.91f), .1f, .72f, Aqua * 1.65f);
        warm = Mat("AT_amber_light", new(.90f,.44f,.14f), .1f, .60f, Amber * 1.38f);
        tealGlass = Mat("AT_spare_glass", new(.24f,.69f,.8f,.19f), .18f, .82f);
        if (tealGlass.GetFloat("_Surface") != 1f)
        {
            tealGlass.SetFloat("_Surface", 1f);
            tealGlass.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha);
            tealGlass.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            tealGlass.SetFloat("_ZWrite", 0f);
            tealGlass.SetOverrideTag("RenderType", "Transparent");
            tealGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            tealGlass.renderQueue = 3000;
            EditorUtility.SetDirty(tealGlass);
        }
        tealGlass.SetColor("_BaseColor", new Color(.22f,.40f,.51f,.065f));
        EditorUtility.SetDirty(tealGlass);
        var importedGlass = AssetDatabase.LoadAssetAtPath<Material>(Art+"AT_Glass.mat");
        string clearPath=ContentDir+"/AT_clear_gallery.mat";
        clearGallery=AssetDatabase.LoadAssetAtPath<Material>(clearPath);
        if(clearGallery==null && importedGlass!=null)
        {
            clearGallery=new Material(importedGlass){name="AT_clear_gallery"};
            AssetDatabase.CreateAsset(clearGallery,clearPath);
        }
        if(clearGallery!=null)
        {
            clearGallery.SetColor("_BaseColor",new Color(.38f,.51f,.59f,.04f));
            clearGallery.SetFloat("_Smoothness",.94f);
            EditorUtility.SetDirty(clearGallery);
        }
    }

    private static Material Mat(string label, Color color, float metal, float smooth, Color emission = default)
    {
        string path = ContentDir + "/" + label + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing; // permits art/lighting revisions without resetting the asset
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = label };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metal);
        mat.SetFloat("_Smoothness", smooth);
        if (emission != default) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission); }
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    private static GameObject Box(Transform owner, string label, Vector3 pos, Vector3 size, Material mat,
        bool collide = true, bool walkable = false, Quaternion rotation = default)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = label;
        b.transform.SetParent(owner, false);
        var q = rotation == default ? Quaternion.identity : rotation;
        b.transform.SetPositionAndRotation(pos, q);
        b.transform.localScale = size;
        var r = b.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        if (!collide)
        {
            Object.DestroyImmediate(b.GetComponent<Collider>());
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        else
        {
            b.layer = LayerMask.NameToLayer(walkable ? "Walkable" : "Obstacle");
            if (walkable) b.tag = "Floor";
        }
        GameObjectUtility.SetStaticEditorFlags(b, StaticEditorFlags.BatchingStatic);
        return b;
    }

    private static void Deck(Transform shell, string label, float x0, float x1, float z0, float z1, float y, Material mat) =>
        Box(shell, label, new((x0+x1)/2,y-.22f,(z0+z1)/2), new(x1-x0,.44f,z1-z0), mat, true, true);

    private static void RailX(Transform shell, Transform finish, float x0, float x1, float y, float z, Material lighting)
    {
        float mid = (x0 + x1) / 2f, len = x1 - x0;
        Box(shell,"Защита края",new(mid,y+.57f,z),new(len,1.14f,.12f),tealGlass);
        Box(finish,"Поручень",new(mid,y+1.16f,z),new(len,.075f,.15f),frame,false);
        Box(finish,"Линия края",new(mid,y+.06f,z),new(len,.032f,.13f),lighting,false);
        for (int i=0; i<=Mathf.FloorToInt(len/1.45f); i++)
        {
            float x=x0+Mathf.Min(len,i*1.45f);
            Box(finish,"Профиль ограждения",new(x,y+.58f,z),new(.042f,1.17f,.17f),panel,false);
        }
    }

    private static void Ramp(Transform shell, Transform finish, string name, float x, float fromZ, float fromY, float toZ, float toY)
    {
        var start = new Vector3(x,fromY,fromZ);
        var end = new Vector3(x,toY,toZ);
        var direction = end - start;
        var q = Quaternion.LookRotation(direction.normalized,Vector3.up);
        var up = q * Vector3.up;
        var mid = (end + start) / 2;
        float len = direction.magnitude;
        Box(shell,name,mid - up * .22f,new(4.7f,.44f,len),stone,true,true,q);
        for (int sign=-1; sign<=1;sign+=2)
        {
            var edge = mid + Vector3.right * (2.35f * sign);
            Box(shell,"Закрытый борт / плавный уклон",edge+up*.54f,new(.14f,1.08f,len),tealGlass,true,false,q);
            Box(finish,"Рампа / поручень",edge+up*1.08f,new(.19f,.065f,len),frame,false,false,q);
            Box(finish,"Направляющая к сервису",edge+Vector3.right * (-.22f * sign) + up*.014f,new(.135f,.018f,len),warm,false,false,q);
        }
    }

    private static void Geometry(Transform shell, Transform finish)
    {
        Deck(shell,"Нижняя транспортная палуба",-10.4f,10.4f,-4f,28.6f,0f,stone);
        Deck(shell,"Входная площадка и развилка",-10.35f,10.35f,-4f,0f,3,stone);
        Deck(shell,"Верхний обход",-10.35f,-4.65f,0f,24f,3,stone);
        Deck(shell,"Схождение к лифту",-10.35f,10.35f,24f,28.6f,3,stone);
        Ramp(shell,finish,"Спуск в сервис",0,0,3,9,0);
        Ramp(shell,finish,"Подъём из сервиса",3.1f,15,0,24,3);
        RailX(shell,finish,-4.65f,-2.35f,3,0,cool);
        RailX(shell,finish,2.35f,10.35f,3,0,cool);
        RailX(shell,finish,-4.65f,.75f,3,24,cool);
        RailX(shell,finish,5.45f,10.35f,3,24,cool);

        Box(shell,"Прочное стекло галереи",new(-4.65f,4.52f,12),new(.075f,3.04f,24),tealGlass)
            .GetComponent<MeshRenderer>().enabled = false; // original modules below supply the actual visible glass
        Box(shell,"Наружная несущая стена / запад",new(-10.52f,4.5f,12.3f),new(.35f,9f,33),panel);
        Box(shell,"Восток / основание витража",new(10.52f,1.48f,12.3f),new(.35f,2.96f,33),panel);
        Box(shell,"Восток / верхняя обвязка витража",new(10.52f,8.77f,12.3f),new(.35f,.46f,33),panel);
        Box(shell,"Восток / защитный высокий витраж",new(10.49f,5.75f,12.3f),new(.055f,5.58f,33),tealGlass)
            .GetComponent<MeshRenderer>().enabled=false;
        Box(finish,"Восток / подоконный профиль",new(10.28f,2.97f,12.30f),new(.33f,.068f,32.72f),frame,false);
        Box(finish,"Восток / фрамуга",new(10.27f,5.81f,12.30f),new(.23f,.075f,32.72f),frame,false);
        Box(shell,"Наружная несущая стена / вход",new(0,4.5f,-4.2f),new(21.3f,9,.35f),panel);
        Box(shell,"Наружная несущая стена / выход",new(0,4.5f,28.78f),new(21.3f,9,.35f),panel);
        Box(shell,"Потолок высотного пролёта",new(0,8.85f,12.25f),new(21.3f,.30f,33.2f),dark);

        for (float z=2.1f;z<24;z+=4.4f)
        {
            Box(shell,"Балка в опоре галереи",new(-4.69f,1.45f,z),new(.25f,2.91f,.38f),frame);
            Box(finish,"Потолочная ферма ядра",new(0,8.28f,z),new(20.7f,.40f,.38f),frame,false);
            Box(finish,"Подсветка фермы",new(0,8.05f,z),new(15f,.045f,.055f),cool,false);
            Box(finish,"Ребро восточного фасада",new(10.12f,4.35f,z),new(.42f,8.7f,.30f),facade,false);
            Box(finish,"Ребро западного фасада",new(-10.12f,4.35f,z),new(.42f,8.7f,.30f),facade,false);
        }

        for (int i=0;i<8;i++)
        {
            float len = i==7 ? 1.6f : 3.2f;
            float center = i==7 ? 23.2f : 1.6f + i*3.2f;
            var bay = Model(finish,"AtriumGalleryBay",new(-4.65f,3,center),90,new(len/3.2f,1,1));
            if (bay == null)
            {
                Box(finish,"Модуль остекления",new(-4.65f,4.73f,center),new(.04f,3.32f,len-.035f),tealGlass,false);
                Box(finish,"Шов стекла",new(-4.65f,4.73f,center-len/2),new(.13f,3.46f,.062f),frame,false);
            }
        }
        Box(finish,"Циановая ватерлиния",new(-4.53f,3.095f,12),new(.06f,.055f,24),cool,false);
        Box(finish,"Потолок верхнего маршрута",new(-7.59f,6.53f,12),new(5.41f,.12f,24),facade,false);
        for (float z=1.2f;z<24;z+=2.8f)
        {
            Box(finish,"Шов полов / верх",new(-7.54f,3.003f,z),new(5.41f,.006f,.049f),dark,false);
            Box(finish,"Узкая световая направляющая",new(-8.98f,3.014f,z),new(.049f,.019f,1.78f),cool,false);
        }
        // Low geometric islands create decisions without plugging the route centre lines.
        Cover(shell,finish,new(6.7f,0,10.1f),new(2.4f,.94f,1.15f));
        Cover(shell,finish,new(-1.72f,0,16.9f),new(2.5f,1.18f,1.30f));
        Cover(shell,finish,new(-7.70f,3,15.1f),new(.75f,.91f,2.8f));
        Cover(shell,finish,new(6.8f,0,20.8f),new(1.45f,1.06f,2.15f));
        Cover(shell,finish,new(-3.62f,3,25.9f),new(1.35f,1.13f,1.25f));
    }

    private static void Cover(Transform shell, Transform finish, Vector3 ground, Vector3 size)
    {
        Box(shell,"Укрытие / литой корпус",ground+Vector3.up*(size.y/2),size,panel);
        Box(finish,"Укрытие / защитная отбортовка",ground+Vector3.up*(size.y-.09f),new(size.x+.1f,.09f,size.z+.09f),frame,false);
        Box(finish,"Укрытие / номерная шина",ground+new Vector3(0,size.y*.68f,-size.z/2-.014f),
            new(size.x*.77f,.045f,.022f),cool,false);
    }

    private static GameObject Model(Transform parent,string name,Vector3 pos,float y,Vector3 scale)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx");
        if (source == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source,parent);
        go.name = name;
        // Single-mesh Blender FBXs keep their axis/unit correction on the prefab root.
        // Compose the scene heading with that correction instead of resetting their transform.
        bool gallery=name=="AtriumGalleryBay"; // this multi-mesh FBX's geometry was already baked upright
        var importedRotation=gallery ? Quaternion.identity : go.transform.localRotation;
        var importedScale=gallery ? Vector3.one : go.transform.localScale;
        go.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,y,0)*importedRotation);
        go.transform.localScale=Vector3.Scale(importedScale,scale);
        foreach(var c in go.GetComponentsInChildren<Collider>()) c.enabled=false;
        var meshes=go.GetComponentsInChildren<MeshRenderer>();
        if(gallery && clearGallery!=null)
        foreach(var renderer in meshes)
        {
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
                if(mats[i]!=null && mats[i].name=="AT_Glass") mats[i]=clearGallery;
            renderer.sharedMaterials=mats;
        }
        if(meshes.Length>0)
        {
            var bounds=meshes[0].bounds;
            for(int i=1;i<meshes.Length;i++) bounds.Encapsulate(meshes[i].bounds);
            float expected=name switch { "AtriumSignalSpire" => 3.145f, "AtriumInfoKiosk" => 2.112f,
                "AtriumWayfinder" => 2.237f, _ => 3.5f };
            string summary=$"ATRIUM_PROP {name} floor={pos.y:F3} minY={bounds.min.y:F3} maxY={bounds.max.y:F3} " +
                $"height={bounds.size.y:F3} expected={expected:F3} axis={importedRotation.eulerAngles} scale={importedScale}";
            if(Mathf.Abs(bounds.size.y-expected)>.24f || Mathf.Abs(bounds.min.y-pos.y)>.13f || bounds.max.y>8.6f)
                Debug.LogWarning(summary,go);
            else if(!gallery || pos.z<2f) Debug.Log(summary,go);
        }
        return go;
    }

    // Printed transit graphics have their own original letterforms. The face is local +Z, unlike TMP.
    private static void Strip(Transform parent,string id,Vector3 pos,float yaw,float w,float h)
    {
        var face=AtriumRouteProps.Resolve(id);
        if (!face) throw new InvalidOperationException("Missing North Core transit strip: "+id);
        AtriumRouteProps.Decal(parent,"Transit repeater / "+id,pos,Quaternion.Euler(0,180+yaw,0),new Vector2(w,h),face);
    }

    private static void Dressing(Transform shell, Transform finish)
    {
        var air = new GameObject("Atrium Air");
        air.transform.SetParent(finish,false);
        air.transform.position=new(0,7.8f,11);
        if (Model(finish,"AtriumSignalSpire",new(5.9f,0,12.3f),12,Vector3.one)==null)
        {
            for(int i=0;i<6;i++) Box(finish,"Мнемона / лепесток",new Vector3(5.9f,1.5f,12.3f)+Quaternion.Euler(0,60*i,0)*Vector3.forward*.36f,
                new(.08f,2.7f,.12f),cool,false,false,Quaternion.Euler(10,60*i,14));
        }
        Box(shell,"Пьедестал сигнального узла",new(5.9f,.19f,12.3f),new(1.27f,.38f,1.27f),panel);
        Box(finish,"Пояс маяка",new(5.9f,.34f,12.3f),new(1.296f,.035f,1.296f),warm,false);

        // The large transport map belongs at the far service pocket, not in this narrow street sightline.
        var kiosk=Model(finish,"AtriumInfoKiosk",new(6.76f,0,14.14f),-90,Vector3.one);
        if(kiosk==null)
        {
            Box(finish,"Сервис / прилавок",new(6.76f,.55f,14.14f),new(.71f,1.1f,1.48f),frame,false);
            Box(finish,"Сервис / статус",new(6.76f,1.55f,14.14f),new(.71f,.44f,1.48f),warm,false);
        }
        Box(shell,"Сервисный остров / коллизия",new(6.76f,.47f,14.14f),new(.72f,.94f,1.46f),panel)
            .GetComponent<MeshRenderer>().enabled=false;
        // The narrow market uses its photographed surface and localized wet patches here.
        Box(finish,"Осевая полоса / сервис",new(.73f,.016f,12.25f),new(.05f,.012f,4.25f),warm,false);
        for(int i=0;i<4;i++)
        {
            float z=8.6f+i*3.4f;
            Box(finish,"Сервис / утопленная шахта",new(10.29f,2.15f,z),new(.13f,1.52f,1.85f),dark,false);
            Box(finish,"Сервис / кожух шахты",new(10.214f,2.15f,z),new(.026f,1.36f,1.65f),facade,false);
            for(int j=0;j<5;j++)
                Box(finish,"Сервис / вентиляционный слот",new(10.184f,1.76f+j*.19f,z),new(.017f,.065f,1.40f),dark,false);
            Box(finish,"Сервис / индикатор шкафа",new(10.173f,2.71f,z),new(.028f,.044f,.82f),warm,false);
        }

        Model(finish,"AtriumWayfinder",new(-3.37f,3,-.74f),0,Vector3.one);
        // Main header is the single mounted North Core station lightbox in AtriumRouteProps.
        Strip(finish,"West",new(-6.49f,5.32f,.92f),0,3.54f,.472f);
        Strip(finish,"Upper",new(-2.05f,4.76f,1.13f),0,3.49f,.376f);
        Strip(finish,"Lower",new(1.58f,4.75f,1.13f),0,3.45f,.376f);
        // Both approaches can see the same kiosk: mount two forward-facing legends with
        // an opaque body so neither renderer is visible from the back in the alley/upper glass.
        Box(finish,"Корпус двустороннего табло",new(6.82f,2.35f,14.14f),new(.18f,.42f,2.34f),dark,false);
        Strip(finish,"Kiosk",new(6.711f,2.36f,14.14f),90,2.30f,.39f);
        Strip(finish,"Kiosk",new(6.929f,2.36f,14.14f),-90,2.30f,.39f);
        Box(finish,"Сервис / кронштейн",new(6.82f,2.12f,13.84f),new(.118f,.26f,.11f),frame,false);
        Box(finish,"Сервис / кронштейн",new(6.82f,2.12f,14.46f),new(.118f,.26f,.11f),frame,false);
        Strip(finish,"Exit",new(0,6.08f,25.92f),0,3.02f,.47f);
        Strip(finish,"Landing",new(3.72f,4.25f,-3.93f),180,1.24f,.218f);

        var views = new GameObject("Atrium briefing").transform;
        views.SetParent(finish,false);
        Box(finish,"Входная панель",new(-.13f,6.23f,2.09f),new(4.9f,.71f,.15f),dark,false);
        Box(finish,"Козырёк верхнего пути",new(-6.49f,5.32f,1.025f),new(3.6f,.49f,.12f),dark,false);
        Box(finish,"Козырёк нижнего пути",new(1.58f,4.75f,1.238f),new(3.5f,.39f,.12f),dark,false);
        Box(finish,"Левый указатель",new(-2.05f,4.76f,1.238f),new(3.53f,.39f,.12f),dark,false);
        Box(finish,"Подпись галереи · световая линия",new(-2.05f,4.515f,1.239f),new(2.8f,.03f,.12f),cool,false);
        Box(finish,"Подпись рампы · световая линия",new(1.58f,4.515f,1.239f),new(2.8f,.03f,.12f),warm,false);
    }

    private static LevelManager Campaign(Scene scene, Scene source, Transform actors, Transform finish)
    {
        var heritage=Roots(source).SelectMany(r=>r.GetComponentsInChildren<PlayerHealth>(true)).Single();
        var rig = Object.Instantiate(heritage.transform.root.gameObject);
        SceneManager.MoveGameObjectToScene(rig, scene);
        rig.name="XR Origin / Campaign";
        rig.transform.SetPositionAndRotation(Arrival,Quaternion.identity);
        var player=rig.GetComponentInChildren<PlayerHealth>(true);
        var camera=rig.GetComponentInChildren<Camera>(true);
        if(player==null||camera==null||player.controller==null||player.MenuCanvas==null)
            throw new InvalidOperationException("XR rig is missing a campaign binding.");
        if(rig.GetComponentInChildren<XRInteractionManager>(true)==null) new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        if(rig.GetComponentInChildren<EventSystem>(true)==null) new GameObject("Event System",typeof(EventSystem),typeof(XRUIInputModule));

        var weapons=new GameObject("Припасы / штатный спавнер").AddComponent<WeaponSpawnManager>();
        weapons.transform.SetParent(actors,false);
        var sourceWeapons=Roots(source).SelectMany(r=>r.GetComponentsInChildren<WeaponSpawnManager>(true)).Single();
        EditorUtility.CopySerialized(sourceWeapons,weapons);
        weapons.weaponSpawnPoint=Anchor(weapons.transform,"Стартовый комплект",new(-1.30f,4.04f,-.89f),Quaternion.Euler(0,20,0));
        weapons.weaponSpawnPointAkimbo=Anchor(weapons.transform,"Парный комплект",new(1.30f,4.04f,-.89f),Quaternion.Euler(0,-20,0));
        weapons.ammoSpawnPoint1=Anchor(weapons.transform,"Старт / модуль 1",new(-1.43f,4.015f,-1.30f));
        weapons.ammoSpawnPoint2=Anchor(weapons.transform,"Старт / модуль 2",new(-1.43f,4.015f,-1.64f));
        weapons.ammoSpawnPoint3=Anchor(weapons.transform,"Сервис / модуль 1",new(1.95f,1.148f,11.05f));
        weapons.ammoSpawnPoint4=Anchor(weapons.transform,"Сервис / модуль 2",new(1.95f,1.148f,11.36f));
        weapons.ammoSpawnPoint5=Anchor(weapons.transform,"Сервис / модуль 3",new(1.95f,1.148f,11.66f));
        weapons.ammoSpawnPoint6=Anchor(weapons.transform,"Сервис / модуль 4",new(1.67f,1.148f,11.66f));
        weapons.ammoSpawnPoint7=Anchor(weapons.transform,"Сервис / модуль 5",new(1.67f,1.148f,11.36f));
        weapons.ammoSpawnPoint8=null;
        weapons.ammoSpawnPoint9=null;
        weapons.grenadeSpawnPoint=Anchor(weapons.transform,"Сервис / расходник",new(1.67f,1.148f,11.05f));
        var serialized=new SerializedObject(weapons);
        serialized.FindProperty("authoredStarter").objectReferenceValue=null;
        serialized.FindProperty("authoredMagazines").arraySize=0;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Box(actors,"Стартовая полка L",new(-1.4f,3.48f,-1.15f),new(.68f,.96f,1.31f),panel);
        Box(actors,"Стартовая полка R",new(1.4f,3.48f,-1.15f),new(.68f,.96f,1.31f),panel);
        Box(actors,"Сервис / полка снабжения",new(1.71f,1.03f,11.34f),new(.57f,.105f,1.20f),frame);
        Box(finish,"Сервис / крепление полки",new(1.97f,.49f,10.89f),new(.10f,.98f,.12f),panel,false);
        Box(finish,"Сервис / крепление полки",new(1.97f,.49f,11.79f),new(.10f,.98f,.12f),panel,false);

        var manager=new GameObject("Условия и зачистка этажа").AddComponent<LevelManager>();
        manager.transform.SetParent(actors,false);
        var token=ServiceParcel(actors);
        var pickup=token.AddComponent<SphereCollider>(); pickup.radius=.50f; pickup.isTrigger=true;
        token.AddComponent<ItemPickupTrigger>().levelManager=manager; manager.optionalItem=token;
        var opponents=new GameObject("Охрана / 7 позиций").transform; opponents.SetParent(actors,false);
        manager.enemies=new[]
        {
            Enemy(opponents,player.transform,camera.transform,"EnemyWithPistol1","G1 / Галерея",new(-7.41f,3,6.6f),180,new(-6.9f,3,11.0f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithRifle1","G2 / Галерея",new(-7.9f,3,19.1f),180,new(-6.36f,3,17.4f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithPistol2","S1 / Нижняя",new(4.52f,0,10.6f),210,new(4.95f,0,8.75f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithMeeleWeapon1","S2 / Нижняя",new(-2.80f,0,15.95f),140,new(-.65f,0,14.4f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithRifle2","S3 / Сервис",new(7.5f,0,15.0f),260,new(6.41f,0,18.55f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithPistol1","S4 / Выход с сервиса",new(-1.30f,0,19.1f),170,new(-1.82f,0,17.22f)),
            Enemy(opponents,player.transform,camera.transform,"EnemyWithMeeleWeapon1","E1 / Лифт",new(-2.30f,3,24.95f),180,new(-1.8f,3,25.55f))
        };
        LiftGate(actors,finish);
        return manager;
    }

    private static GameObject ServiceParcel(Transform actors)
    {
        var go=new GameObject("Опционально / служебный пакет");
        go.transform.SetParent(actors,false);
        go.transform.position=new(1.58f,1.083f,11.73f);
        var kit=Resources.Load<FloorSupplyKit>("FloorSupplyKit");
        if(kit==null || kit.crate==null)
        {
            Box(go.transform,"Корпус контейнера",go.transform.position+Vector3.up*.067f,new(.18f,.134f,.17f),frame,false);
            return go;
        }
        var model=(GameObject)PrefabUtility.InstantiatePrefab(kit.crate,go.transform);
        model.transform.position=go.transform.position;
        foreach(var c in model.GetComponentsInChildren<Collider>()) c.enabled=false;
        var renderers=model.GetComponentsInChildren<Renderer>();
        if(renderers.Length>0)
        {
            var bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
            var s=bounds.size;
            model.transform.localScale*=.24f/Mathf.Max(.01f,s.x,s.y,s.z);
            bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
            var foot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            model.transform.position+=go.transform.position-foot;
        }
        return go;
    }

    private static GameObject Enemy(Transform root,Transform player,Transform camera,string asset,string label,Vector3 p,float yaw,Vector3 patrol)
    {
        string path="Assets/_Project/Prefabs/Enemies/"+asset+".prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab==null) throw new InvalidOperationException("Missing authored enemy "+path);
        var enemy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
        enemy.name=label;
        enemy.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        var ai=enemy.GetComponentInChildren<EnemyStateManager>(true);
        if(ai==null || enemy.GetComponentInChildren<EnemyHealth>(true)==null)throw new InvalidOperationException("Invalid "+label);
        ai.player=player; ai.playerHead=camera;
        ai.patrolPoints=new[]{ Anchor(root,label+" / A",p), Anchor(root,label+" / B",patrol) };
        ai.stopAfterPatrol=false;
        return enemy;
    }

    private static void LiftGate(Transform actors,Transform finish)
    {
        var elevator=new GameObject("Лифт кампании / возврат к улучшениям");
        elevator.transform.SetParent(actors,false);
        elevator.transform.position=Lift;
        var area=elevator.AddComponent<BoxCollider>(); area.isTrigger=true;
        area.center=new Vector3(0,1.16f,.12f); area.size=new Vector3(3.35f,2.30f,1.21f);
        var cabinBody=elevator.AddComponent<Rigidbody>(); cabinBody.isKinematic=true; cabinBody.useGravity=false;
        elevator.AddComponent<ElevatorController>().CurrentBuildScene=7;
        var door=new GameObject("Герметичная дверь / открыть после зачистки");
        door.transform.SetParent(actors,false); door.transform.position=new(0,3,26.24f);
        Box(door.transform,"Панель шлюза",new(0,4.45f,26.23f),new(3.75f,2.9f,.30f),facade);
        Box(door.transform,"Статус / индукционная кромка",new(0,4.46f,26.071f),new(2.70f,.083f,.043f),warm,false);
        var sensor=door.AddComponent<BoxCollider>(); sensor.isTrigger=true;
        sensor.center=new Vector3(0,1.18f,-.64f); sensor.size=new Vector3(4.15f,2.37f,2.19f);
        var rb=door.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
        var sliding=door.AddComponent<LevelDoors>();
        var s=new SerializedObject(sliding);
        s.FindProperty("openHeight").floatValue=3.12f; s.FindProperty("openSpeed").floatValue=1.9f;
        s.ApplyModifiedPropertiesWithoutUndo();

        Box(actors,"Портал / левая панель",new(-6.14f,4.68f,26.17f),new(8.43f,3.38f,.34f),panel);
        Box(actors,"Портал / правая панель",new(6.14f,4.68f,26.17f),new(8.43f,3.38f,.34f),panel);
        Box(actors,"Наддверье",new(0,6.43f,26.16f),new(4.18f,.62f,.36f),frame);
        Box(finish,"Сигнал платформы",new(-1.96f,4.62f,25.96f),new(.08f,2.96f,.065f),cool,false);
        Box(finish,"Сигнал платформы",new(1.96f,4.62f,25.96f),new(.08f,2.96f,.065f),cool,false);
        Box(finish,"Кабина / световая ванна",new(0,5.78f,27.50f),new(3.65f,.052f,1.77f),cool,false);
    }

    private static NavMeshSurface Bake(GameObject shell)
    {
        var n=shell.AddComponent<NavMeshSurface>();
        n.collectObjects=CollectObjects.Children;
        n.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        n.BuildNavMesh();
        if(n.navMeshData==null) throw new InvalidOperationException("Atrium NavMesh could not bake.");
        var path=ContentDir+"/Atrium_NavMesh.asset";
        var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if(existing==null) AssetDatabase.CreateAsset(n.navMeshData,path);
        else
        {
            var fresh=n.navMeshData;
            n.RemoveData();
            EditorUtility.CopySerialized(fresh,existing);
            EditorUtility.SetDirty(existing);
            n.navMeshData=existing;
            n.AddData();
            Object.DestroyImmediate(fresh);
        }
        return n;
    }

    private static void ValidateBakedPaths(NavMeshSurface surface)
    {
        surface.RemoveData();
        surface.AddData();
        AssertPath(Arrival,new Vector3(-7.0f,3,-.48f), UpperRoute, new Vector3(-7f,3,23.2f),Convergence,Lift);
        AssertPath(Arrival,new Vector3(0,1.5f,4.5f),ServiceRoute,new Vector3(-.25f,0,12.7f),
            new Vector3(.80f,0,14.11f),new Vector3(3.1f,0,14.46f),
            new Vector3(3.1f,1.5f,19.5f),Convergence,Lift);
    }

    private static void AssertPath(params Vector3[] points)
    {
        var path=new NavMeshPath();
        Vector3? from=null;
        foreach(var p in points)
        {
            if(!NavMesh.SamplePosition(p,out var hit,.8f,NavMesh.AllAreas))
                throw new InvalidOperationException("No baked support near "+p);
            if(from.HasValue && (!NavMesh.CalculatePath(from.Value,hit.position,NavMesh.AllAreas,path) ||
                path.status!=NavMeshPathStatus.PathComplete))
                throw new InvalidOperationException("Broken Atrium route from "+from+" to "+p);
            from=hit.position;
        }
    }


    private static void ApplyLighting(Transform root)
    {
        // The lamps, not a directional "night sun", model the indoor illumination.
        RenderSettings.skybox=null;
        RenderSettings.sun=null;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.105f,.115f,.141f);
        RenderSettings.reflectionIntensity=.16f;
        RenderSettings.fog=false;
        var scene=root.gameObject.scene;
        foreach (var sceneRoot in scene.GetRootGameObjects())
        foreach (var cam in sceneRoot.GetComponentsInChildren<Camera>(true))
        {
            if (!cam.CompareTag("MainCamera")) continue;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.012f,.018f,.030f);
        }

        // Two shielded route lamps outside the walking envelope. The gap between their
        // beams is deliberately dark; the existing A/B and exit markings stay readable.
        var practicals=Anchor(root,"Night practicals / ramps",Vector3.zero);
        var amberLens=PracticalLens("AT_ramp_lens_amber",new Color(2.80f,1.52f,.67f));
        var blueLens=PracticalLens("AT_ramp_lens_ice",new Color(1.54f,2.14f,2.63f));
        RampFixture("Ramp B / downlight",new(2.414f,1.91f,3.27f),-1f,new(.36f,1.80f,3.79f),
            new Color(1f,.77f,.47f),amberLens,19f,4.35f);
        RampFixture("North landing / downlight",new(5.516f,1.85f,20.56f),-1f,new(3.38f,1.94f,20.65f),
            new Color(.64f,.82f,1f),blueLens,22f,4.70f);
        var kick=Anchor(root,"Ramp edge guide lamps",Vector3.zero);
        KickLamp("North shoulder / amber lens",new(5.43f,.64f,16.56f),new(3.43f,.43f,16.95f),-1f,amberLens);
        KickLamp("South shoulder / amber lens",new(-2.31f,.68f,8.05f),new(-.37f,.33f,8.17f),1f,amberLens);
        AtriumPracticalAtmosphere.Apply(root,ContentDir);
        AtriumSignBounce.Apply(root);
        AtriumNightGrade.Apply(root);

        void KickLamp(string name,Vector3 c,Vector3 aim,float direction,Material lens)
        {
            Box(kick,name+" housing",c,new(.083f,.137f,.33f),panel,false);
            Box(kick,name+" opal",c+Vector3.right*(.048f*direction),new(.028f,.068f,.236f),lens,false);
            var from=c+Vector3.right*(.069f*direction);
            var t=Anchor(kick,name,from,Quaternion.LookRotation(aim-from));
            var l=t.gameObject.AddComponent<Light>();
            l.type=LightType.Spot;
            l.range=3.12f;
            l.spotAngle=94f;
            l.innerSpotAngle=32f;
            l.color=new Color(1f,.68f,.40f);
            l.intensity=3.15f;
            l.shadows=LightShadows.None;
        }

        void RampFixture(string name,Vector3 foot,float direction,Vector3 aim,Color tint,Material lens,float power,float range)
        {
            var fixture=Anchor(practicals,name,foot);
            Vector3 head=foot+new Vector3(direction*.59f,2.19f,0);
            Box(fixture,"Rail clamp",foot+Vector3.up*.89f,new(.23f,.22f,.33f),frame,false);
            Box(fixture,"Conduit pole",foot+Vector3.up*1.57f,new(.094f,1.46f,.11f),panel,false);
            Box(fixture,"Inboard lamp arm",foot+new Vector3(direction*.28f,2.26f,0),new(.67f,.073f,.092f),frame,false);
            Box(fixture,"Cast lamp hood",head,new(.39f,.11f,.24f),panel,false);
            Box(fixture,"Recessed Fresnel",head+Vector3.down*.059f,new(.28f,.013f,.148f),lens,false);
            foreach(float x in new[]{-.146f,.146f})
                Box(fixture,"Glare cutoff fin",head+new Vector3(x,-.072f,0),new(.014f,.056f,.16f),dark,false);
            Vector3 from=head+Vector3.down*.096f;
            var spot=Anchor(fixture,"Shielded light cone",from,Quaternion.LookRotation(aim-from));
            var light=spot.gameObject.AddComponent<Light>();
            light.type=LightType.Spot;
            light.color=tint;
            light.intensity=power;
            light.spotAngle=74f;
            light.innerSpotAngle=29f;
            light.range=range;
            light.shadows=LightShadows.Hard;
            light.shadowStrength=.89f;
            light.shadowBias=.075f;
            light.shadowNormalBias=.23f;
        }
    }

    private static Material PracticalLens(string name,Color hdr)
    {
        string path=ContentDir+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};
            AssetDatabase.CreateAsset(m,path);
        }
        m.SetColor("_BaseColor",hdr);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Transform Anchor(Transform parent,string name,Vector3 pos,Quaternion rotation=default)
    {
        var go=new GameObject(name).transform;
        go.SetParent(parent,false);
        go.SetPositionAndRotation(pos,rotation==default?Quaternion.identity:rotation);
        return go;
    }

    private static void CreatePreviewMarkers(Transform root)
    {
        CameraPose("CAM / 01 Развилка",new(-.37f,4.76f,-3.13f),new(-2.56f,3.70f,10.15f));
        CameraPose("CAM / 02 Галерея",new(-8.32f,4.62f,8.12f),new(2.49f,2.65f,17.13f));
        CameraPose("CAM / 03 Сервис",new(-1.32f,1.63f,9.21f),new(5.43f,2.55f,12.91f));
        CameraPose("CAM / 04 Лифт",new(-2.56f,4.58f,22.58f),new(.17f,4.58f,26.2f));
        CameraPose("CAM / 05 Рынок и панорама",new(-7.09f,4.66f,5.65f),new(3.35f,4.28f,13.07f));
        CameraPose("CAM / 06 Рынок снизу",new(-.40f,1.66f,9.30f),new(7.51f,3.01f,12.26f));

        void CameraPose(string label,Vector3 pos,Vector3 target)=>Anchor(root,label,pos,Quaternion.LookRotation(target-pos));
    }

    private static GameObject[] Roots(Scene scene)=>scene.GetRootGameObjects();
}
