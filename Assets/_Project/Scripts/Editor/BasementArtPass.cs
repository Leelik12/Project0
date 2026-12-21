using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// Clads the already verified blockout in reusable industrial sections. No gameplay or collision edits.
public static class BasementArtPass
{
    private const string ScenePath = "Assets/_Project/Scenes/Basement.unity";
    private const string Folder = "Assets/_Project/Scenes/Basement/RouteArt";
    private const string RouteFolder = "Assets/_Project/Scenes/Basement/RoutePass";
    private const string PbrFolder = "Assets/_Project/Art/BasementMaterials";
    private const string ArtRoot = "05 - Basement industrial finish";
    private const string FallbackPbr = "Assets/ThirdParty/Builds/SciFi Warehouse Kit/Art/Materials";
    private static readonly Vector3 Z = Vector3.forward, X = Vector3.right, Y = Vector3.up;
    private static readonly int[] FootBolts = { -1, 1 };
    private enum Surface { Wall, Floor, Roof, Frame, Skin, Recess, Rubber, Steel, Carbon, Cyan, Amber, Ivory, WarmWall }

    [MenuItem("Tools/TechnoDeath/Decorate Basement Routes")]
    public static void Decorate()
    {
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        else if (scene.isDirty) throw new InvalidOperationException("The Basement scene has unsaved changes.");
        GameObject added = null;
        try
        {
            SceneManager.SetActiveScene(scene);
            var route = scene.GetRootGameObjects().SingleOrDefault(g => g.name == BasementLayoutBuilder.RootName);
            if (route == null) throw new InvalidOperationException("Build the Basement routes before applying art.");
            var nav = route.GetComponent<NavMeshSurface>();
            if (nav == null || nav.navMeshData == null) throw new InvalidOperationException("Basement has no verified NavMesh.");
            string bakedPath = AssetDatabase.GetAssetPath(nav.navMeshData);
            string bakedGuid = AssetDatabase.AssetPathToGUID(bakedPath);
            int collisionCount = route.GetComponentsInChildren<Collider>(true).Length;
            Transform stale = route.transform.Find(ArtRoot);
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Scenes/Basement", "RouteArt");
            Material[] materials = Palette();
            added = new GameObject(ArtRoot);
            added.transform.SetParent(route.transform,false);
            var work = new (string, Batch)[] {
                ("Fork architecture", Fork()), ("Server room finish", Server()), ("Service room finish", Service()),
                ("Lift lobby finish", Lift()), ("Deck plates", Deck()), ("Overhead service grid", Overhead())
            };
            int vertices = 0, triangles = 0;
            foreach (var (name, batch) in work)
            {
                Mesh mesh = batch.Mesh(name, out var surfaces);
                vertices += mesh.vertexCount;
                for (int i = 0; i < mesh.subMeshCount; ++i) triangles += (int)mesh.GetIndexCount(i) / 3;
                Renderable(added.transform, name, SaveMesh(mesh, Safe(name)), surfaces.Select(x => materials[x]).ToArray());
            }
            SaveModulePrefab(materials);
            Wash(added.transform, "Neutral wall wash left", new Vector3(-1.9f,2.52f,5.55f),
                new Vector3(-.9f,1.66f,6.83f), 12f, 4.5f, 89f);
            Wash(added.transform, "Neutral wall wash right", new Vector3(1.9f,2.52f,5.55f),
                new Vector3(.9f,1.66f,6.83f), 12f, 4.5f, 89f);
            if (added.GetComponentsInChildren<Collider>(true).Length != 0 ||
                route.GetComponentsInChildren<Collider>(true).Length != collisionCount ||
                AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(nav.navMeshData)) != bakedGuid)
                throw new InvalidOperationException("Art changed physics or the saved NavMesh.");
            if (stale != null) Object.DestroyImmediate(stale.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save Basement art.");
            added = null;
            AssetDatabase.SaveAssets();
            Debug.Log($"BASEMENT_ART_READY sections={work.Length} verts={vertices} tris={triangles} colliders={collisionCount} nav={bakedGuid}");
        }
        finally
        {
            if (added != null) Object.DestroyImmediate(added);
            if (opened && scene.IsValid()) EditorSceneManager.CloseScene(scene,true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    private static Batch Fork()
    {
        var b = new Batch();
        // Full reinforced core, but keep the original short Russian labels in front of this inlay.
        var face = new Face(b,new Vector3(0,0,6.839f),-Z);
        face.Plane(0,1.65f,4.235f,3.285f,.006f,Surface.Wall,2);
        foreach (float at in new[] { -1.43f, 1.43f }) face.Cassette(at,1.58f,1.22f,2.36f,at < 0 ? Surface.Cyan : Surface.Amber,2);
        face.Box(0,1.66f,.010f,1.51f,.69f,.022f,.017f,Surface.Carbon); // original glyphs sit 3 cm ahead
        face.Box(0,2.17f,.033f,1.41f,.115f,.047f,.018f,Surface.Frame);
        face.Box(0,2.17f,.06f,1.18f,.035f,.022f,.016f,Surface.Ivory);
        face.Vent(0,.82f,1.4f,.55f,.041f,9);
        face.Box(0,.47f,.041f,1.49f,.07f,.049f,.016f,Surface.Steel);
        face.Box(0,.155f,.032f,4.22f,.30f,.065f,.025f,Surface.Frame);
        face.Box(0,.31f,.042f,4.11f,.039f,.058f,.016f,Surface.Steel);
        // Visible cable terminations, not floating diagonal emissive bands.
        foreach (float x in new[] { -.62f,.62f })
        {
            face.Cable(x,.24f,x,.58f,.068f,.022f,Surface.Rubber);
            face.Box(x,.54f,.073f,.15f,.105f,.069f,.013f,Surface.Frame);
        }

        foreach (float x in new[]{-6.15f,6.15f})
        {
            var pier = new Face(b,new Vector3(x,0,6.84f),-Z);
            pier.Plane(0,1.65f,1.60f,3.28f,.005f,x<0?Surface.Wall:Surface.WarmWall,1);
            pier.Cassette(0,1.58f,1.33f,2.4f, x<0 ? Surface.Cyan : Surface.Amber,1);
            pier.Box(0,.155f,.03f,1.595f,.30f,.061f,.019f,Surface.Frame);
        }
        foreach (float x in new[]{-3.65f,3.65f})
        {
            Portal(b,x,6.814f,-Z,x<0?Surface.Cyan:Surface.Amber);
            Portal(b,x,7.166f,Z,x<0?Surface.Cyan:Surface.Amber);
        }
        SideWall(b,-6.85f,-2.8f,6.73f,X,Surface.Cyan,0);
        SideWall(b, 6.85f,-2.8f,6.73f,-X,Surface.Amber,1);
        var back = new Face(b,new Vector3(0,0,-3.0f),Z);
        back.Run(-6.75f,6.75f,Surface.Ivory,0);
        return b;
    }

    private static Batch Server()
    {
        var b = new Batch();
        SideWall(b,-6.85f,7.24f,18.79f,X,Surface.Cyan,0);
        SideWall(b,-.18f,7.24f,18.79f,-X,Surface.Cyan,0);
        for (int i = 0; i < 7; ++i)
        {
            float z = 8.38f + i*1.52f;
            foreach (float x in new[] {-5.664f,-2.163f})
            {
                var rack = new Face(b,new Vector3(x,0,z),x < -4f ? X : -X);
                rack.Box(0,1.17f,.005f,1.023f,2.18f,.047f,.017f,Surface.Carbon);
                rack.Box(0,2.31f,.015f,1.108f,.13f,.073f,.022f,Surface.Steel);
                foreach (float w in new[] {-.448f,.448f}) rack.Box(w,1.17f,.032f,.07f,2.13f,.056f,.012f,Surface.Frame);
                for (int tray = 0; tray < 5; ++tray)
                {
                    float y = .37f + tray*.377f;
                    rack.Vent(.04f,y,.711f,.215f,.048f,5);
                    rack.Box(-.414f,y,.064f,.072f,.033f,.016f,.007f,tray%4==i%4?Surface.Ivory:Surface.Cyan);
                    rack.Box(.36f,y-.069f,.065f,.11f,.045f,.021f,.005f,Surface.Skin);
                }
            }
        }
        var fin = new Face(b,new Vector3(-3.23f,0,11.85f),-Z);
        fin.Vent(0,.78f,.52f,1.24f,.045f,13);
        Portal(b,-3.65f,18.817f,-Z,Surface.Cyan);
        return b;
    }

    private static Batch Service()
    {
        var b = new Batch();
        SideWall(b,.18f,7.24f,18.8f,X,Surface.Amber,1);
        SideWall(b,6.85f,7.24f,18.8f,-X,Surface.Amber,1);
        void Partition(float x,float z,float width, int phase)
        {
            foreach (float dir in new[] {-1f, 1f})
            {
                var f = new Face(b,new Vector3(x,0,z+dir*.131f),dir*Z);
                f.Run(-width*.5f+.026f,width*.5f-.026f,Surface.Amber,phase);
            }
        }
        Partition(2.54f,10.7f,4.72f,1);
        Partition(5.18f,15.18f,3.65f,3);
        Partition(2.26f,17.65f,4.21f,4);
        var bed = new Face(b,new Vector3(6.033f,0,13.18f),-X);
        bed.Vent(0,.39f,1.54f,.63f,.033f,8);
        var table = new Face(b,new Vector3(1.592f,0,12.7f),X);
        table.Box(0,.74f,.042f,3.1f,.18f,.087f,.024f,Surface.Skin);
        table.Box(0,.64f,.042f,3.08f,.041f,.076f,.014f,Surface.Steel);
        var stash = new Face(b,new Vector3(5.85f,0,13.833f),-Z);
        stash.Vent(0,.24f,.9f,.42f,.036f,7);
        Portal(b,3.65f,18.817f,-Z,Surface.Amber);
        return b;
    }

    private static Batch Lift()
    {
        var b = new Batch();
        SideWall(b,-6.85f,19.22f,26.83f,X,Surface.Cyan,2);
        SideWall(b, 6.85f,19.22f,26.83f,-X,Surface.Amber,2);
        foreach (float x in new[]{-3.65f,3.65f}) Portal(b,x,19.17f,Z,x<0?Surface.Cyan:Surface.Amber);
        foreach (float x in new[] {-4.5f,4.5f})
        {
            var f = new Face(b,new Vector3(x,0,22.88f),-Z);
            f.Run(-2.39f,2.39f,Surface.Ivory,2);
        }
        Portal(b,0f,22.855f,-Z,Surface.Cyan,4.06f);
        SideWall(b,-1.94f,23.3f,26.71f,X,Surface.Cyan,2);
        SideWall(b, 1.94f,23.3f,26.71f,-X,Surface.Cyan,2);
        var back = new Face(b,new Vector3(0,0,26.745f),-Z);
        back.Run(-1.95f,1.95f,Surface.Cyan,2);
        return b;
    }

    private static Batch Deck()
    {
        var b = new Batch();
        // Top faces are purpose-built UVs and stay less than 5 mm above the collision floor.
        var face = new Face(b,new Vector3(0,.0048f,11.85f),Y,Z);
        face.Plane(0,0,29.89f,13.74f,0f,Surface.Floor,0,.5f,-.5f);
        for (float z=-2.9f; z<26.84f; z+=2f)
        {
            face.Plane(z-11.85f,0,.021f,13.7f,.002f,Surface.Rubber,0,.35f,1f);
            for (float x=-6.1f; x<=6.1f; x+=2f)
                face.Plane(z-10.85f,x,1.98f,.016f,.002f,Surface.Rubber,1,.4f,1f);
        }
        foreach (float x in new[]{-6.43f,6.43f})
        {
            for(float z=-1.87f;z<26f;z+=2.8f)
            {
                face.Plane(z-11.85f,x,.29f,1.48f,.003f,Surface.Rubber,0);
                for(int i=0;i<12;i++)
                    face.Plane(z-11.85f,x+(.1f*(i-5.5f)),.177f,.047f,.005f,Surface.Steel,0);
            }
        }
        foreach (var (x,z) in new[]{(-3.65f,7f),(3.65f,7f),(-3.65f,19f),(3.65f,19f),(0f,22.95f)})
        {
            face.Plane(z-11.85f,x,.34f,3.09f,.008f,Surface.Frame,0);
            for(int i=0;i<16;i++)
                face.Plane(z-11.85f,x+((i-7.5f)*.18f),.245f,.065f,.0095f,Surface.Skin,1);
        }
        return b;
    }

    private static Batch Overhead()
    {
        var b = new Batch();
        var roof = new Face(b,new Vector3(0,3.359f,11.85f),-Y,Z);
        roof.Plane(0,0,29.82f,13.69f,.002f,Surface.Roof,1,.5f,-.5f);
        for (float z=-2.82f;z<26.8f;z+=2.4f)
        {
            roof.Box(z-11.85f,0,.029f,.074f,13.55f,.078f,.02f,Surface.Frame);
            foreach (float x in new[]{-5.7f,-3.8f,-1.30f,1.30f,3.8f,5.7f})
            {
                roof.Box(z-10.66f,x,.037f,2.22f,.055f,.077f,.018f,Surface.Frame);
                roof.Box(z-11.85f,x,.131f,.21f,.54f,.09f,.033f,Surface.Frame);
            }
        }

        foreach (float x in new[]{-5.71f,-5.51f,-3.83f,-.71f,.71f,3.83f,5.35f,5.59f})
            b.Pipe(new Vector3(x,3.137f,-2.68f),new Vector3(x,3.137f,26.58f),
                Mathf.Abs(x) < 1f ? .035f : .062f,Mathf.Abs(x) > 4f ? Surface.Steel : Surface.Rubber);
        foreach (float z in new[]{-1.6f,3.1f,6.31f,11.15f,16.3f,20.56f,23.52f})
        {
            b.Pipe(new Vector3(-6.39f,3.167f,z),new Vector3(6.42f,3.167f,z),.052f,Surface.Steel);
            foreach (float x in new[]{-5.61f,-3.83f,-.71f,.71f,3.83f,5.48f})
            {
                roof.Box(z-11.85f,x,.199f,.36f,.42f,.13f,.045f,Surface.Carbon);
                roof.Box(z-11.85f,x,.265f,.27f,.32f,.048f,.028f,Surface.Frame);
            }
        }
        foreach (float z in new[]{-.45f,3.46f,5.73f,9.77f,14.4f,18.13f,21.13f,24.5f})
        {
            roof.Box(z-11.85f,0,.128f,.38f,3.29f,.22f,.07f,Surface.Frame);
            roof.Box(z-11.85f,0,.251f,.162f,2.97f,.039f,.027f,Surface.Ivory);
        }
        return b;
    }

    private static void SideWall(Batch b, float x, float start, float end, Vector3 normal, Surface accent, int phase)
    {
        var f = new Face(b,new Vector3(x,0,(start+end)*.5f),normal);
        f.Run((start-end)*.5f,(end-start)*.5f,accent,phase);
    }

    private static void Portal(Batch b,float x,float z,Vector3 normal,Surface accent,float width=3.22f)
    {
        var f = new Face(b,new Vector3(x,0,z),normal);
        // This frame is outside the already open aperture. Nothing is placed along the body path.
        foreach (int dir in FootBolts)
        {
            float u = dir*(width*.5f+.117f);
            f.Box(u,1.58f,.034f,.19f,3.14f,.068f,.042f,Surface.Frame);
            f.Box(u+dir*.032f,1.58f,.076f,.094f,3f,.024f,.023f,Surface.Steel);
            for (float y=.38f;y<2.8f;y+=.58f) f.Bolt(u,y,.099f,.023f,Surface.Steel);
            f.Box(u,.19f,.079f,.231f,.263f,.069f,.031f,Surface.Carbon);
        }
        f.Box(0,3.195f,.032f,width+.43f,.133f,.077f,.039f,Surface.Frame);
        f.Box(0,3.196f,.077f,width+.23f,.053f,.031f,.016f,Surface.Skin);
        f.Box(0,3.189f,.099f,.87f,.027f,.016f,.01f,accent);
    }

    private static Material[] Palette()
    {
        var wall = Material("Wall", Surface.Wall, new Color(.47f,.48f,.47f), .31f,0f);
        var floor = Material("Floor", Surface.Floor, new Color(.37f,.41f,.42f),.37f,0f);
        var roof = Material("Ceiling", Surface.Roof, new Color(.38f,.43f,.46f),.28f,0f);
        var warm = AssetDatabase.LoadAssetAtPath<Material>(PbrFolder+"/Basement_WallWarm.mat") ?? wall;
        return new[] {wall,floor,roof,
            AssetMaterial("Frame - worn zinc",new Color(.44f,.49f,.49f), .56f,.62f),
            AssetMaterial("Skin - desaturated enamel",new Color(.23f,.34f,.36f),.45f,.34f),
            AssetMaterial("Recess - untreated metal",new Color(.072f,.103f,.116f),.30f,.42f),
            AssetMaterial("Rubber seams",new Color(.041f,.054f,.061f),.28f,0f),
            AssetMaterial("Brushed steel",new Color(.62f,.65f,.64f),.60f,.53f),
            AssetMaterial("Carbon composite",new Color(.095f,.127f,.138f),.37f,.12f),
            AssetDatabase.LoadAssetAtPath<Material>(RouteFolder+"/RoutePass Cyan marker.mat"),
            AssetDatabase.LoadAssetAtPath<Material>(RouteFolder+"/RoutePass Amber marker.mat"),
            AssetDatabase.LoadAssetAtPath<Material>(RouteFolder+"/RoutePass White practical.mat"), warm
        };
        static Material Material(string type, Surface slot, Color color, float rough, float metal)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(PbrFolder+"/Basement_"+type+".mat");
            if (m != null) return m;
            var fallback = slot == Surface.Floor
                ? "Assets/ThirdParty/Props and Interier/Sci-Fi Old rusty props PBR/Data/Textures/Floor/Floor.mat"
                : FallbackPbr+"/Walls.mat";
            return AssetMaterial("Fallback " + type, color, rough, metal,
                AssetDatabase.LoadAssetAtPath<Material>(fallback));
        }
    }

    private static Material AssetMaterial(string name, Color c,float smooth,float metal,Material source=null)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            m=source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name=name;
            AssetDatabase.CreateAsset(m,path);
        }
        m.color=c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Mesh SaveMesh(Mesh mesh,string name)
    {
        string path=Folder+"/"+name+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing==null) {AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    private static void SaveModulePrefab(Material[] mats)
    {
        var b = new Batch();
        var baseFace = new Face(b,Vector3.zero,Z);
        baseFace.Cassette(0,1.32f,2.36f,2.48f,Surface.Cyan,2);
        var mesh = SaveMesh(b.Mesh("Industrial cassette module",out var surfaces),"IndustrialCassette");
        var go = Renderable(null,"Industrial Cassette 2400",mesh,surfaces.Select(x=>mats[x]).ToArray());
        try { PrefabUtility.SaveAsPrefabAsset(go, Folder+"/Industrial Cassette 2400.prefab"); }
        finally { Object.DestroyImmediate(go); }
    }

    private static GameObject Renderable(Transform parent,string name,Mesh mesh,Material[] materials)
    {
        if (materials.Any(m=>m==null)) throw new InvalidOperationException("Missing basement art material: "+name);
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterials=materials;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=true;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return go;
    }

    private static void Wash(Transform root,string name,Vector3 from,Vector3 to,float intensity,float range,float angle)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root,false);
        go.transform.localPosition=from;
        go.transform.localRotation=Quaternion.LookRotation(to-from,Y);
        var l=go.AddComponent<Light>();
        l.type=LightType.Spot; l.color=new Color(.9f,.94f,1f);
        l.intensity=intensity;l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.57f;l.shadows=LightShadows.None;
    }

    private static string Safe(string name)=>name.Replace(" ","_");

    // Local front-facing plane: U is horizontal, local positive z always points into the room.
    private readonly struct Face
    {
        readonly Batch batch;
        readonly Vector3 origin,n,u,v;
        public Face(Batch batch,Vector3 origin,Vector3 normal,Vector3 horizontal=default)
        {
            this.batch=batch;this.origin=origin;n=normal;
            u=horizontal==default ? Vector3.Cross(Y,n).normalized : horizontal;
            v=Vector3.Cross(n,u);
        }
        Vector3 Pos(float x,float y,float depth)=>origin+u*x+v*y+n*depth;

        public void Run(float start,float end,Surface accent,int phase)
        {
            if(end-start<.16f)return;
            float w=end-start;
            Plane((start+end)*.5f,1.648f,w,3.277f,.004f,accent==Surface.Amber?Surface.WarmWall:Surface.Wall,phase,.4167f,.39f);
            int bays=Mathf.Max(1,Mathf.RoundToInt(w/2.39f));
            float bay=w/bays;
            for(int i=0;i<bays;i++) Cassette(start+(i+.5f)*bay,1.57f,bay-.086f,2.41f,accent,(i+phase)%5);
            Box((start+end)*.5f,.142f,.029f,w,.258f,.064f,.026f,Surface.Frame);
            Box((start+end)*.5f,.277f,.053f,w,.045f,.058f,.015f,Surface.Steel);
            Box((start+end)*.5f,2.972f,.046f,w,.151f,.099f,.029f,Surface.Carbon);
            Box((start+end)*.5f,3.042f,.066f,w,.05f,.078f,.016f,Surface.Frame);
            Cable(start,2.853f,end,2.853f,.055f,.023f,Surface.Steel);
            for(float x=start+.12f;x<end-.1f;x+=1.2f)
            {
                Box(x,2.865f,.067f,.079f,.18f,.052f,.018f,Surface.Frame);
                Bolt(x,2.811f,.11f,.019f,Surface.Steel);
            }
        }

        public void Cassette(float x,float y,float w,float h,Surface accent,int style)
        {
            if(w<.17f || h<.30f) return;
            float inset=Mathf.Min(.103f,w*.13f);
            Box(x,y,.017f,w,h,.043f,.074f,Surface.Frame);
            Box(x,y,.041f,w-2*inset,h-.152f,.019f,.062f,Surface.Rubber);
            Box(x,y+.008f,.041f,w-2*inset-.052f,h-.209f,.037f,.062f,accent==Surface.Amber?Surface.WarmWall:Surface.Wall);
            // Machined joints and panels sit at independent depths; the gasket reads through actual spacing.
            Box(x,y-h*.334f,.067f,w-2*inset-.059f,.031f,.023f,.015f,Surface.Frame);
            Box(x,y+h*.32f,.073f,w-2*inset-.19f,.035f,.025f,.016f,Surface.Steel);
            foreach(int dir in FootBolts)
            {
                Bolt(x+dir*(w*.5f-inset*.7f),y-h*.425f,.062f,.022f,Surface.Steel);
                Bolt(x+dir*(w*.5f-inset*.7f),y+h*.425f,.065f,.021f,Surface.Steel);
            }
            if (style%5 == 2 && w > .62f)
            {
                Vent(x,y-.18f,Mathf.Min(.74f,w*.62f),.51f,.078f,8);
                Box(x,y-.48f,.08f,w*.40f,.076f,.035f,.019f,Surface.Skin);
            }
            else if (style%3==1 && w > .62f)
            {
                float mark=x+w*.18f;
                Box(mark,y+.33f,.081f,w*.34f,.33f,.064f,.036f,Surface.Carbon);
                Box(mark,y+.39f,.119f,w*.25f,.082f,.029f,.018f,Surface.Skin);
                for(int j=0;j<3;j++)
                    Box(mark-.106f+j*.106f,y+.282f,.129f,.050f,.033f,.012f,.008f,j==2?Surface.Ivory:accent);
            }
            else
            {
                float mark=x+w*.22f;
                Box(mark,y-h*.398f,.073f,w*.20f,.079f,.028f,.019f,Surface.Carbon);
                Box(mark,y-h*.397f,.093f,w*.12f,.018f,.012f,.008f,accent);
            }
        }

        public void Vent(float x,float y,float w,float h,float depth,int slats)
        {
            Box(x,y,depth,w,h,.052f,.049f,Surface.Frame);
            Box(x,y,depth+.025f,w-.093f,h-.071f,.023f,.043f,Surface.Recess);
            for (int i=0;i<slats;i++)
            {
                float dy= ((i+.5f)/slats-.5f)*(h-.076f);
                Box(x,y+dy,depth+.046f,w-.112f,Mathf.Min(.029f,h/slats*.40f),.024f,.009f,Surface.Skin);
            }
        }

        public void Cable(float x,float y,float xx,float yy,float d,float r,Surface material) =>
            batch.Pipe(Pos(x,y,d),Pos(xx,yy,d),r,material,8);

        public void Bolt(float x,float y,float d,float r,Surface material)
        {
            batch.Pipe(Pos(x,y,d-.009f),Pos(x,y,d+.017f),r,material,6);
            Box(x,y,d+.021f,r*.98f,r*.18f,.006f,.002f,Surface.Carbon);
        }

        public void Plane(float x,float y,float w,float h,float d,Surface material,int style,float scaleU=1,float scaleV=1)
        {
            float x0=x-w*.5f, x1=x+w*.5f, y0=y-h*.5f, y1=y+h*.5f;
            var uv0=new Vector2(.203f*style,.317f*style);
            batch.Quad(material,Pos(x0,y0,d),Pos(x1,y0,d),Pos(x1,y1,d),Pos(x0,y1,d),
                uv0,uv0+Vector2.right*w*scaleU,uv0+new Vector2(w*scaleU,h*scaleV),uv0+Vector2.up*h*scaleV);
        }

        // Chamfered 8-sided plate with bevelled front and true side normals.
        public void Box(float x,float y,float depth,float width,float height,float thickness,float corner,Surface mat)
        {
            if(width<=.001f || height<=.001f)return;
            float r=Mathf.Min(corner,Mathf.Min(width,height)*.34f);
            float a=width*.5f,b=height*.5f;
            var contour=new[]{new Vector2(-a+r,-b),new Vector2(a-r,-b),new Vector2(a,-b+r),new Vector2(a,b-r),
                new Vector2(a-r,b),new Vector2(-a+r,b),new Vector2(-a,b-r),new Vector2(-a,-b+r)};
            float bevel=Mathf.Min(.016f,Mathf.Min(thickness*.42f,r*.58f));
            float d0=depth-thickness*.5f, d1=depth+thickness*.5f-bevel, d2=d1+bevel;
            for(int i=0;i<8;i++)
            {
                Vector2 p=contour[i],q=contour[(i+1)%8];
                Vector2 pi=p-normalized(p)*bevel,qi=q-normalized(q)*bevel;
                var sideP=Pos(x+p.x,y+p.y,d1);var sideQ=Pos(x+q.x,y+q.y,d1);
                var edgeP=Pos(x+pi.x,y+pi.y,d2);var edgeQ=Pos(x+qi.x,y+qi.y,d2);
                batch.Quad(mat,Pos(x+p.x,y+p.y,d0),Pos(x+q.x,y+q.y,d0),sideQ,sideP);
                batch.Quad(mat,sideP,sideQ,edgeQ,edgeP);
                batch.Tri(mat,Pos(x,y,d2),edgeP,edgeQ,new Vector2(.5f,.5f),
                    new Vector2(.5f+pi.x/width,.5f+pi.y/height),new Vector2(.5f+qi.x/width,.5f+qi.y/height));
            }
            Vector2 normalized(Vector2 p)=>new Vector2(p.x/a,p.y/b).normalized;
        }
    }

    private sealed class Batch
    {
        readonly List<Vector3> verts = new(), normals=new();
        readonly List<Vector2> uv = new();
        readonly SortedDictionary<int,List<int>> index=new();
        List<int> I(Surface m)
        {
            int k=(int)m;
            if(!index.TryGetValue(k,out var l)) index.Add(k,l=new List<int>());
            return l;
        }
        void V(Vector3 p,Vector3 n,Vector2 t){verts.Add(p);normals.Add(n);uv.Add(t);}
        public void Tri(Surface m,Vector3 a,Vector3 b,Vector3 c,Vector2 ua,Vector2 ub,Vector2 uc)
        {
            int i=verts.Count; var n=Vector3.Cross(b-a,c-a).normalized;
            V(a,n,ua);V(b,n,ub);V(c,n,uc);I(m).AddRange(new[]{i,i+1,i+2});
        }
        public void Quad(Surface m,Vector3 a,Vector3 b,Vector3 c,Vector3 d) =>
            Quad(m,a,b,c,d,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
        public void Quad(Surface m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud)
        {
            int i=verts.Count;var n=Vector3.Cross(b-a,c-a).normalized;
            V(a,n,ua);V(b,n,ub);V(c,n,uc);V(d,n,ud);
            var f=I(m); f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i);f.Add(i+2);f.Add(i+3);
        }
        public void Pipe(Vector3 a,Vector3 b,float r,Surface mat,int sides=10)
        {
            var axis=(b-a).normalized;
            if(axis==Vector3.zero)return;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(Vector3.Dot(axis,Y))>.94f?X:Y).normalized;
            Vector3 v=Vector3.Cross(axis,u);
            for(int i=0;i<sides;i++)
            {
                float t=2f*Mathf.PI*i/sides, tt=2f*Mathf.PI*(i+1)/sides;
                Vector3 p=r*(Mathf.Cos(t)*u+Mathf.Sin(t)*v), q=r*(Mathf.Cos(tt)*u+Mathf.Sin(tt)*v);
                Quad(mat,a+p,a+q,b+q,b+p,new Vector2(i/(float)sides,0),new Vector2((i+1f)/sides,0),
                    new Vector2((i+1f)/sides,(b-a).magnitude),new Vector2(i/(float)sides,(b-a).magnitude));
                Tri(mat,a,a+q,a+p,Vector2.one*.5f,Vector2.up,Vector2.right);
                Tri(mat,b,b+p,b+q,Vector2.one*.5f,Vector2.right,Vector2.up);
            }
        }
        public Mesh Mesh(string name,out int[] surfaces)
        {
            var mesh=new Mesh{name=name,indexFormat=verts.Count>65500?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            surfaces=index.Keys.ToArray();
            mesh.subMeshCount=index.Count;
            for(int i=0;i<surfaces.Length;i++)mesh.SetTriangles(index[surfaces[i]],i,false);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
