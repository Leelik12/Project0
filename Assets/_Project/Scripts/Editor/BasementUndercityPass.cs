using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

/// Civilian retrofit of the underground complex: corporate hardware occupied by repair crews.
/// Only this Basement scene is modified. Collidable masses are checked by a new baked NavMesh.
public static class BasementUndercityPass
{
    private const string ScenePath = "Assets/_Project/Scenes/Basement.unity";
    private const string Folder = "Assets/_Project/Scenes/Basement/Undercity";
    private const string Prefabs = "Assets/ThirdParty/Props and Interier/Sci-Fi Old rusty props PBR/Prefabs/";
    private const string Street = "Assets/_Project/Art/CyberStreet/";
    private const string Hero = "Assets/_Project/Art/Atrium/UndercityBatterySwap.fbx";
    private const string Pass = "06 - Undercity retrofit";
    private const string Booth = "A - Public repair counter";
    private const string Readability = "Booth clear sightline v3";
    private static int obstacle;
    private static Material petrol, ocher, floor, glass, screen, soot, alloy, rubber, plum, mint, magenta, ivory, paper;
    private static Material subSign, exchangeSign, p7Sign;
    private static readonly Color PinkGlow=new(.96f,.075f,.34f), TubeGlow=new(.30f,.93f,.74f);
    private static TMP_FontAsset font;
    private static bool physicalFinish;
    private static readonly Dictionary<Transform,List<MeshFilter>> panels = new();

    [MenuItem("Tools/TechnoDeath/Build Basement Undercity")]
    public static void Build()
    {
        Scene previous=SceneManager.GetActiveScene();
        Scene s=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!s.isLoaded;
        if(opened) s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        else if(s.isDirty) throw new InvalidOperationException("Save your own Basement edits before building Undercity.");
        Transform pass=null;
        NavMeshSurface nav=null;
        NavMeshData oldBake=null;
        Transform stale=null;
        var sourceLights=new List<(Light light,float intensity,Color color)>();
        bool saved=false;
        try
        {
            SceneManager.SetActiveScene(s);
            var root=s.GetRootGameObjects().SingleOrDefault(g=>g.name==BasementLayoutBuilder.RootName);
            if(root==null || root.GetComponent<BasementRouteChoice>()==null) throw new InvalidOperationException("Basement route pass is missing.");
            nav=root.GetComponent<NavMeshSurface>();
            if(nav==null || (oldBake=nav.navMeshData)==null) throw new InvalidOperationException("Basement NavMesh is missing.");
            stale=root.transform.Find(Pass);
            if(stale!=null)
            {
                BasementLayoutBuilder.ValidateAndReport(s);
                Debug.Log("BASEMENT_UNDERCITY_ALREADY_PRESENT");
                return;
            }
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Scenes/Basement","Undercity");
            obstacle=LayerMask.NameToLayer("Obstacle");
            if(obstacle<0) throw new InvalidOperationException("Obstacle layer missing");
            Palette();
            panels.Clear();
            pass=Group(root.transform,Pass,Vector3.zero);
            Transform queue=Group(pass,Booth,Vector3.zero);
            Transform server=Group(pass,"B - Network siphon",Vector3.zero);
            Transform shop=Group(pass,"C - Long route settlement",Vector3.zero);
            Transform exit=Group(pass,"D - Shift exit",Vector3.zero);
            bool authoredHero=Fork(queue);
            Server(server);
            Service(shop);
            Lift(exit);
            View(pass,"Undercity 01 - barter booth",P(-.63f,2.4f,1.58f),P(-.02f,7.05f,1.42f),76);
            View(pass,"Undercity 02 - illicit uplink",P(-4.52f,8.52f,1.59f),P(-3.9f,14.4f,1.32f),66);
            View(pass,"Undercity 03 - inhabited switchback",P(5.77f,11.06f,1.59f),P(4.65f,15.17f,1.31f),73);
            View(pass,"Undercity 04 - shift exit",P(-.82f,20.23f,1.6f),P(.23f,25.9f,1.5f),60);

            // Replace the uniform washed blue/orange with small pools separated by darker passages.
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if(l.transform.IsChildOf(pass) || l.type==LightType.Directional) continue;
                sourceLights.Add((l,l.intensity,l.color));
                bool saturated=Mathf.Max(l.color.r,l.color.g,l.color.b)-Mathf.Min(l.color.r,l.color.g,l.color.b)>.38f;
                l.intensity*=saturated ? .59f : .76f;
                if(saturated) l.color=Color.Lerp(l.color,new Color(.83f,.89f,1f),.17f);
            }

            // The new kiosks and shielding are full obstacles, not render-only blockers.
            Physics.SyncTransforms();
            nav.BuildNavMesh();
            if(nav.navMeshData==null || nav.navMeshData==oldBake) throw new InvalidOperationException("Undercity nav failed to bake.");
            BasementLayoutBuilder.ValidateAndReport(s);
            GuardLandings(root,nav);
            RewriteRouteLabels(root.transform);
            int triangles=0;
            foreach(var pair in panels) triangles+=Combine(pair.Key,pair.Value);
            var fresh=nav.navMeshData;
            string asset=Folder+"/UndercityNavMesh.asset";
            nav.RemoveData();
            var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(asset);
            if(existing==null) AssetDatabase.CreateAsset(fresh,asset);
            else {EditorUtility.CopySerialized(fresh,existing);Object.DestroyImmediate(fresh);nav.navMeshData=existing;EditorUtility.SetDirty(existing);}
            nav.AddData();
            EditorSceneManager.MarkSceneDirty(s);
            if(!EditorSceneManager.SaveScene(s)) throw new InvalidOperationException("Could not save Basement.");
            AssetDatabase.SaveAssets();
            saved=true;
            Debug.Log($"BASEMENT_UNDERCITY_READY hero={authoredHero} combinedTris={triangles} nav={AssetDatabase.GetAssetPath(nav.navMeshData)} cameras=4");
            foreach(var view in pass.GetComponentsInChildren<Camera>(true))
                Debug.Log($"BASEMENT_CYBER_PREVIEW {view.name} {view.transform.position:F3} {view.fieldOfView}");
        }
        finally
        {
            if(!saved && pass!=null)
            {
                if(nav!=null && oldBake!=null) {nav.RemoveData();nav.navMeshData=oldBake;nav.AddData();}
                foreach(var (light,intensity,color) in sourceLights) if(light!=null) {light.intensity=intensity;light.color=color;}
                Object.DestroyImmediate(pass.gameObject);
            }
            panels.Clear();
            if(opened && s.IsValid()) EditorSceneManager.CloseScene(s,true);
            if(previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    [MenuItem("Tools/TechnoDeath/Polish Basement Booth")]
    public static void PolishBooth()
    {
        Scene previous=SceneManager.GetActiveScene();
        Scene s=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!s.isLoaded;
        if(opened) s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        else if(s.isDirty) throw new InvalidOperationException("Save your own Basement edits before polishing the booth.");
        Transform fresh=null;
        try
        {
            SceneManager.SetActiveScene(s);
            var route=s.GetRootGameObjects().SingleOrDefault(g=>g.name==BasementLayoutBuilder.RootName);
            var pass=route?.transform.Find(Pass);
            var old=pass?.Find(Booth);
            if(old==null) throw new InvalidOperationException("Build the Basement Undercity before polishing the booth.");
            if(old.Find(Readability)!=null) {Debug.Log("BASEMENT_BOOTH_ALREADY_CLEAR");return;}
            var geometry=route.GetComponent<NavMeshSurface>();
            var baked=geometry.navMeshData;
            string bakedPath=AssetDatabase.GetAssetPath(baked);
            var oldCollider=old.GetComponentsInChildren<Collider>(true)
                .Single(c=>c.enabled && c.gameObject.name=="Exchange counter collision");
            var pose = oldCollider.transform.localToWorldMatrix;
            int collisionCount = pass.GetComponentsInChildren<Collider>(true).Count(c=>c.enabled);
            Palette();
            panels.Clear();
            fresh=Group(pass,Booth,Vector3.zero);
            if(!Fork(fresh,createCollider:false))
                throw new InvalidOperationException("Imported battery exchange missing; will not replace the good booth.");
            if(fresh.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled))
                throw new InvalidOperationException("Polish stage added an enabled collider.");
            foreach(var pair in panels) Combine(pair.Key,pair.Value,"A_BoothReadability");
            oldCollider.transform.SetParent(fresh,true); // same local (world) matrix, both parents are identity children of pass
            if (oldCollider.transform.localToWorldMatrix!=pose || geometry.navMeshData!=baked ||
                AssetDatabase.GetAssetPath(geometry.navMeshData)!=bakedPath ||
                pass.GetComponentsInChildren<Collider>(true).Count(c=>c.enabled)!=collisionCount)
            {
                oldCollider.transform.SetParent(old,true);
                throw new InvalidOperationException("Booth polish would change physics or the saved NavMesh.");
            }
            Object.DestroyImmediate(old.gameObject);
            EditorSceneManager.MarkSceneDirty(s);
            if(!EditorSceneManager.SaveScene(s)) throw new InvalidOperationException("Could not save down the booth polish.");
            fresh=null;
            AssetDatabase.SaveAssets();
            Debug.Log("BASEMENT_BOOTH_CLEAR nav="+bakedPath);
        }
        finally
        {
            if(fresh!=null)Object.DestroyImmediate(fresh.gameObject);
            panels.Clear();
            if(opened && s.IsValid())EditorSceneManager.CloseScene(s,true);
            if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
        }
    }

    private static bool Fork(Transform root, bool createCollider = true)
    {
        // Irregular exchange stall, backed into central service pier, not into either doorway.
        var stand=Group(root,"Junction counter and battery exchange",P(-.22f,6.12f));
        GameObject hero=PlacePrefab(root,Hero,"Mains-to-battery exchange",P(-.17f,6.18f),new Vector3(2.23f,2.26f,.87f),180f);
        if(hero==null)
        {
            // Complete fallback: enclosed cabinet with charge trays, a handwheel and visible cell pack.
            Box(stand,"Upper cabinet",new Vector3(0,1.59f,0),new Vector3(1.82f,1.05f,.64f),petrol);
            Box(stand,"Counter chassis",new Vector3(0,.68f,-.21f),new Vector3(2.13f,1.15f,.93f),ocher);
            Box(stand,"Scuffed steel counter",new Vector3(0,1.18f,-.28f),new Vector3(2.27f,.10f,1.03f),alloy,-2);
            Box(stand,"Meter base",new Vector3(-.44f,1.66f,-.36f),new Vector3(.61f,.41f,.12f),rubber,-4);
            Box(stand,"Meter",new Vector3(-.44f,1.66f,-.432f),new Vector3(.53f,.31f,.03f),screen,-4);
            for(int i=0;i<5;i++) Box(stand,"Meter columns",new Vector3(-.61f+i*.077f,1.62f+i*.024f,-.448f),
                new Vector3(.048f,.07f+i*.027f,.012f),mint,-4);
            Cylinder(stand,"Manual selector",new Vector3(.63f,1.60f,-.428f),new Vector3(.245f,.07f,.245f),alloy,Quaternion.Euler(90,0,0));
            for(int i=0;i<3;i++) Canister(stand,new Vector3(-.61f+i*.31f,.43f,-.71f), .106f,.49f,i==0?mint:alloy);
        }
        if (createCollider) Cover(root,"Exchange counter collision",P(-.17f,6.18f,1.10f),new Vector3(2.20f,2.2f,.865f));
        // Compact welded rain shade: pulled back and squared up above all three reading planes.
        Awning(root,"Exchange rain hood",P(-.27f,6.15f,2.87f),1.95f,.89f,8,plum);
        Sign(root,"Breakroom hand-painted rack",P(1.37f,6.68f,2.49f),1.05f,.35f,exchangeSign,176f);
        var cash=Group(root,"Shop placard on its own clear plane",P(-.17f,5.77f,2.48f));
        Box(cash,"Folded charcoal sign plate",Vector3.zero,new Vector3(1.77f,.355f,.105f),soot);
        Box(cash,"Old painted sign edge",new Vector3(0,.176f,-.062f),new Vector3(1.68f,.021f,.037f),magenta);
        LetterOn(cash,"BATTERY SWAP",new Vector3(0,.075f,-.065f),.341f,PinkGlow,0f);
        LetterOn(cash,"CASH ONLY",new Vector3(0,-.077f,-.069f),.235f,new Color(.95f,.88f,.72f),0);
        Group(root,Readability,Vector3.zero);
        Sign(root,"Handwritten route map",P(1.39f,6.68f,1.84f),1.35f,.45f,subSign,180f);
        Sign(root,"Sublevel trade licence removed",P(1.42f,6.71f,1.16f),.69f,.23f,p7Sign,173f);
        Pipe(root,"Hijacked supply conduit",P(-1.78f,6.8f,3.18f),P(-1.64f,6.79f,2.11f),.055f,rubber);
        Cable(root,"Loose power drop",new[]{P(-1.78f,6.8f,3.08f),P(-1.65f,6.65f,2.47f),
            P(-1.43f,6.19f,2.38f),P(-1.27f,6.05f,1.96f)},.027f,alloy);
        Cable(root,"Extra daisy-chain",new[]{P(-.93f,6.8f,3.04f),P(-.92f,6.63f,2.79f),
            P(-.35f,6.24f,2.65f),P(.03f,5.97f,2.49f)},.019f,rubber);
        PlacePrefab(root,Prefabs+"Electroboxes.prefab","Loose service panel",P(1.52f,6.48f),new Vector3(.75f,1.25f,.40f),190);
        PlacePrefab(root,Prefabs+"Supply_box.prefab","Battery transit packaging",P(-1.59f,6.1f),new Vector3(.52f,.49f,.65f),-12);
        PlacePrefab(root,Prefabs+"Data Caps.prefab","Refill cylinders",P(1.44f,6.4f),new Vector3(.55f,.42f,.35f),35);
        Patch(root,P(-.14f,4.78f,.029f),3.48f,1.74f,4);
        Patch(root,P(3.88f,5.7f,.028f),1.21f,2.13f,-8);
        Lamp(root,P(-.85f,5.64f,2.51f),P(-.38f,6.25f,.92f),new Color(1f,.42f,.65f),9.2f,4.1f,81);
        Lamp(root,P(1.35f,5.55f,2.39f),P(.48f,6.35f,1.17f),new Color(.84f,.93f,1f),5.5f,3.7f,72);
        return hero!=null;
    }

    private static void Server(Transform root)
    {
        // A fan/shunt swapped into a shipping rack breaks the corporate straight-line silhouette.
        Transform shunt=Group(root,"Cable shunt at server cover",P(-3.11f,13.07f));
        shunt.localRotation=Quaternion.Euler(0,-12,0);
        Box(shunt,"Transformer shell",new Vector3(0,.59f,0),new Vector3(.84f,1.18f,.89f),petrol);
        Box(shunt,"Reinforcing steel bands",new Vector3(0,.89f,-.456f),new Vector3(.86f,.076f,.042f),ocher);
        Box(shunt,"Protective screen",new Vector3(0,.58f,-.452f),new Vector3(.74f,.52f,.027f),soot);
        for(int i=0;i<6;i++) Box(shunt,"Slot grille",new Vector3(0,.42f+i*.052f,-.485f),new Vector3(.61f,.025f,.045f),alloy);
        Cylinder(shunt,"Ceramic accelerator coupling",new Vector3(.34f,1.21f,.31f),new Vector3(.29f,.22f,.29f),alloy);
        Cylinder(shunt,"Accumulator flange",new Vector3(.34f,1.46f,.31f),new Vector3(.22f,.035f,.22f),mint);
        Cover(root,"Shunt block collision",P(-3.11f,13.07f,.59f),new Vector3(.87f,1.18f,.91f),-12);
        Transform rig=Group(root,"Illicit optic tap",P(-2.39f,10.48f));
        Box(rig,"Rail adapter",new Vector3(0,1.91f,0),new Vector3(.42f,.89f,1.10f),soot);
        Box(rig,"External electronics plate",new Vector3(-.23f,1.84f,0),new Vector3(.07f,.73f,1.03f),ocher);
        for(int i=0;i<3;i++) Canister(rig,new Vector3(-.29f,1.55f,-.35f+i*.3f),.068f,.42f,i==1?magenta:mint);
        LetterOn(rig,"CORPNET / TAP",new Vector3(-.29f,2.16f,-.03f),.285f,TubeGlow,90f);
        Cable(root,"Fibre bundle to shunt",new[]{P(-2.41f,10.1f,2.01f),P(-2.44f,10.56f,2.68f),P(-2.71f,11.72f,2.78f),
            P(-2.64f,12.92f,2.46f),P(-2.82f,13.27f,1.43f)},.07f,rubber);
        Cable(root,"Secondary fibre",new[]{P(-2.48f,10.04f,1.75f),P(-2.51f,10.74f,2.60f),P(-2.86f,11.79f,2.67f),
            P(-2.7f,12.99f,2.28f),P(-2.88f,13.19f,1.35f)},.022f,mint);
        PlacePrefab(root,Prefabs+"Broken_panel.prefab","Scrap upright cladding",P(-5.84f,13.73f),new Vector3(.24f,1.36f,.91f),-78);
        PlacePrefab(root,Prefabs+"Old_computer.prefab","Old diagnostics tray",P(-2.63f,16.35f,.75f),new Vector3(.54f,.56f,.59f),68);
        PlacePrefab(root,Prefabs+"Container_small.prefab","Serviced power cell carrier",P(-5.68f,15.92f),new Vector3(.63f,.49f,.68f),20);
        Sign(root,"Dead letter service plate",P(-3.48f,16.52f,2.49f),1.7f,.55f,p7Sign,180);
        Patch(root,P(-4.09f,12.5f,.030f),1.94f,2.71f,-3);
        Lamp(root,P(-3.23f,11.71f,2.59f),P(-3.12f,13.07f,.68f),new Color(.8f,1f,.89f),8.6f,4.8f,70);
        Lamp(root,P(-2.7f,10.6f,2.4f),P(-2.54f,10.66f,1.65f),new Color(.99f,.25f,.61f),3.7f,3.3f,94);
    }

    private static void Service(Transform root,bool createCollider=true)
    {
        // Makeshift solder stall, inhabited bunk and labelled trade stock. Existing stash stays intact.
        var stall=Group(root,"Ulitsa Service solder booth",P(1.07f,13.15f));
        Box(stall,"Scrap shop work bench",new Vector3(.07f,.87f,-.30f),new Vector3(1.55f,.116f,2.27f),ocher,2.5f);
        Box(stall,"Bench lower drawer",new Vector3(.31f,.58f,-.46f),new Vector3(.90f,.33f,1.8f),petrol);
        Box(stall,"Boot trolley wire shelf",new Vector3(.21f,.21f,-.09f),new Vector3(1.08f,.055f,1.65f),alloy);
        foreach (float z in new[]{-.98f,.54f})
            Pipe(stall,"Welded bench leg",new Vector3(.68f,.03f,z),new Vector3(.64f,.82f,z),.045f,alloy);
        for(int i=0;i<6;i++)
        {
            Box(stall,"Salvaged repeater transceiver",new Vector3(.17f+i*.075f,.94f,-.59f+i*.17f),new Vector3(.30f,.069f,.14f),
                i%2==0?ocher:petrol,(i-2)*13);
            Cylinder(stall,"Connector",new Vector3(.18f+i*.08f,.99f,-.55f+i*.17f),new Vector3(.034f,.028f,.034f),alloy);
        }
        PlacePrefab(root,Prefabs+"Old_computer.prefab","Repurposed commission terminal",P(1.15f,12.44f,.98f),new Vector3(.52f,.51f,.54f),82);
        PlacePrefab(root,Prefabs+"Electroboxes.prefab","Breaker banks above bench",P(.68f,13.43f,1.22f),new Vector3(.45f,.65f,1.14f),88);
        Awning(root,"Burnt vinyl bench awning",P(1.13f,13.26f,2.31f),2.55f,1.36f,92,plum);
        Sign(root,"Repair counter rate plate",P(1.568f,12.61f,2.39f),1.62f,.54f,exchangeSign,99);
        Letter(root,"REWORK / MEMORY",P(1.77f,12.63f,2.10f),.29f,TubeGlow,-86);
        Cable(root,"Workshop dangling multimeter leads",new[]{P(.49f,12.22f,2.68f),P(.65f,12.5f,2.15f),
            P(.78f,12.37f,1.49f),P(.93f,12.58f,1.34f)},.024f,rubber);
        // Patchwork cot: sloped drape and bent bed frame. The stash glow remains a separate objective.
        var bed=Group(root,"Cot dressed for a recent shift worker",P(6.43f,13.16f));
        Box(bed,"Worn mattress ticking",new Vector3(0,.85f,.02f),new Vector3(.83f,.12f,1.44f),paper,1);
        Box(bed,"Folded thermal sheet",new Vector3(-.045f,.93f,.218f),new Vector3(.81f,.043f,1.05f),plum,-6);
        for(int i=0;i<5;i++)
        {
            float k=i*.19f;
            Box(bed,"Fabric pleat",new Vector3(-.44f,.78f-.014f*i,-.13f+k),new Vector3(.050f,.30f,.206f),plum,-8+i*4);
        }
        Box(bed,"Sleeping roll",new Vector3(.024f,.942f,-.54f),new Vector3(.58f,.093f,.279f),soot,-8);
        PlacePrefab(root,Prefabs+"Container_small.prefab","Resident belongings",P(6.36f,12.15f),new Vector3(.51f,.38f,.46f),23);
        var lockbox = Group(root,"Shift lockers / right shoulder",P(5.17f,14.82f));
        Box(lockbox,"Recycled armour crate",new Vector3(0,.42f,0),new Vector3(.91f,.82f,.57f),ocher,-7);
        Box(lockbox,"Uneven repair plate",new Vector3(0,.48f,-.28f),new Vector3(.76f,.37f,.039f),petrol,-5);
        for(int i=0;i<3;i++) Box(lockbox,"Drawer pulls",new Vector3(-.24f+i*.24f,.42f,-.34f),new Vector3(.08f,.035f,.080f),alloy);
        if(createCollider)Cover(root,"Locker collision",P(5.17f,14.82f,.416f),new Vector3(.91f,.832f,.58f),-7);
        Patch(root,P(4.8f,13.48f,.029f),1.8f,2.48f,6);
        Patch(root,P(2.28f,16.44f,.028f),1.16f,1.6f,0);
        Lamp(root,P(1.65f,13.12f,2.19f),P(1.03f,12.83f,.94f),new Color(.68f,1f,.84f),8.6f,4f,88);
        Lamp(root,P(6.17f,12.89f,2.1f),P(6.16f,13.63f,.82f),new Color(1f,.72f,.42f),5.7f,3.1f,76);
        Lamp(root,P(4.2f,16.02f,2.61f),P(5.4f,15.01f,1f),new Color(.87f,.30f,.43f),4.4f,4.5f,87);
    }

    private static void Lift(Transform root)
    {
        Patch(root,P(.89f,21.21f,.030f),2.08f,1.77f,-6);
        PlacePrefab(root,Prefabs+"ore_container.prefab","Off-shift ore crate",P(-5.92f,22.17f),new Vector3(1.01f,.91f,.66f),11);
        PlacePrefab(root,Prefabs+"Supply_box.prefab","Sold stock packaging",P(-4.82f,22.25f),new Vector3(.51f,.41f,.48f),-13);
        PlacePrefab(root,Prefabs+"Electroboxes.prefab","Additional elevator breakers",P(2.55f,22.76f,1.02f),new Vector3(.70f,1.4f,.42f),190);
        Sign(root,"Elevator shift sign",P(-2.41f,22.64f,2.20f),1.42f,.47f,p7Sign,180);
        Letter(root,"SHIFT / REPORT",P(-3.2f,22.674f,1.61f),.266f,TubeGlow,0);
        Cable(root,"Jury-rigged exit circuit",new[]{P(2.55f,22.78f,1.84f),P(2.46f,22.64f,2.62f),
            P(1.28f,22.44f,2.98f),P(.40f,22.44f,3.18f)},.037f,rubber);
    }

    private static void GuardLandings(GameObject root,NavMeshSurface nav)
    {
        if (nav.navMeshData == null) throw new InvalidOperationException("Missing Underground nav bake.");
        var route=root.GetComponent<BasementRouteChoice>();
        var authored = root.GetComponentsInChildren<Transform>(true)
            .Where(t => t.parent != null && t.parent.name == "Basement authored patrol points").ToArray();
        var rebound = Group(root.transform.Find(Pass), "Undercity verified patrol overrides", Vector3.zero);
        var path = new NavMeshPath();
        int repaired=0, verified=0;
        foreach(var target in route.manager.enemies)
        {
            var enemy=target.GetComponentInChildren<EnemyStateManager>(true);
            if(enemy==null) continue;
            var filter=new NavMeshQueryFilter{agentTypeID=enemy.agent.agentTypeID,areaMask=enemy.agent.areaMask};
            if(!NavMesh.SamplePosition(enemy.transform.position,out var spawn,.24f,filter))
                throw new InvalidOperationException("Undercity squeezed out guard spawn: "+enemy.name+" at "+enemy.transform.position);
            bool server=Array.IndexOf(route.serverEnemies,target)>=0;
            bool service=Array.IndexOf(route.serviceEnemies,target)>=0;
            bool Belongs(Vector3 p)
            {
                var q=root.transform.InverseTransformPoint(p);
                if (server) return q.x < -.35f && q.z > 7.1f && q.z < 18.9f;
                if (service) return q.x > .35f && q.z > 7.1f && q.z < 18.9f;
                return q.z > 19.15f;
            }
            bool Ready(Vector3 p,float distance,out Vector3 on)
            {
                on = default;
                if (!NavMesh.SamplePosition(p,out var hit,distance,filter) || !Belongs(hit.position) ||
                    !NavMesh.CalculatePath(spawn.position,hit.position,filter,path) ||
                    path.status!=NavMeshPathStatus.PathComplete) return false;
                var corners=path.corners;
                float length=0f;
                for(int i=1;i<corners.Length;i++) length+=Vector3.Distance(corners[i-1],corners[i]);
                if(length>3.1f) return false;
                on=hit.position;
                return true;
            }

            var existing = enemy.patrolPoints;
            bool valid=existing != null && existing.Length>=2 &&
                existing.All(t => t != null && Ready(t.position,.42f,out _));
            if(!valid)
            {
                // Older saved instances still referenced authoring points named Point outside the new room.
                // Prefer the two authored route positions for this exact instance; only use a local,
                // connected radial candidate when one of those positions conflicts with new scenery.
                var desired = new List<Vector3>(2);
                foreach(var suffix in new[]{" - wait"," - stroll"})
                {
                    var match=authored.Where(t=>t.name==target.name+suffix)
                        .OrderBy(t=>(t.position-spawn.position).sqrMagnitude).FirstOrDefault();
                    if(match!=null && Ready(match.position,.42f,out var point) &&
                        desired.All(p=>(p-point).sqrMagnitude>.06f))desired.Add(point);
                }
                if(desired.Count==0 && Ready(spawn.position,.12f,out var start))desired.Add(start);
                for(int i=0; i<16 && desired.Count<2; ++i)
                {
                    float a=(i%8)*Mathf.PI*.25f;
                    Vector3 origin=spawn.position+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(i<8?.65f:1.04f);
                    if(Ready(origin,.23f,out var point) && desired.All(p=>(p-point).sqrMagnitude>.12f))desired.Add(point);
                }
                if(desired.Count<2)
                    throw new InvalidOperationException($"Undercity cannot recover a two-point patrol: {enemy.name} at {spawn.position}");
                var points=desired.Select((world,i)=>Group(rebound,target.name+" verified patrol "+(i+1),
                    rebound.InverseTransformPoint(world))).ToArray();
                var binding = new SerializedObject(enemy);
                var property=binding.FindProperty(nameof(EnemyStateManager.patrolPoints));
                property.arraySize=points.Length;
                for(int i=0;i<points.Length;i++)property.GetArrayElementAtIndex(i).objectReferenceValue=points[i];
                binding.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                repaired++;
            }
            foreach(var patrol in enemy.patrolPoints)
            {
                if(patrol==null || !Ready(patrol.position,.42f,out _))
                    throw new InvalidOperationException($"Unreachable patrol {patrol?.name} for {enemy.name} at {patrol?.position} from {spawn.position}");
                verified++;
            }
        }
        Debug.Log($"BASEMENT_PATROLS_OK repaired={repaired} points={verified}");
    }

    private static void Palette()
    {
        petrol=Load("CS_SteelPetrol")??Mat("Petrol enamel",new Color(.19f,.32f,.31f),.38f,.35f);
        ocher=Load("CS_SteelOcher")??Mat("Worn sheet metal",new Color(.43f,.28f,.13f),.48f,.59f);
        floor=Load("CS_PatchDeck")??AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/BasementMaterials/Basement_Floor.mat");
        glass=Load("CS_GlossGrime")??Mat("Acrylic",new Color(.10f,.13f,.12f),.57f,.24f);
        screen=Mat("Old phosphor",new Color(.047f,.13f,.114f),.27f,0f,new Color(.15f,.52f,.37f));
        soot=Mat("Sooted panels",new Color(.065f,.074f,.069f),.24f,.34f);
        alloy=Mat("Scavenged alloy",new Color(.55f,.59f,.56f),.52f,.64f);
        rubber=Mat("Oily rubber and insulation",new Color(.048f,.061f,.063f),.36f,.05f);
        plum=Mat("Recycled oilcloth",new Color(.26f,.071f,.10f),.21f,.06f);
        mint=Mat("Green glow",new Color(.20f,.75f,.49f),.42f,.05f,new Color(.27f,.85f,.52f));
        magenta=Mat("Service lamp",new Color(.55f,.07f,.23f),.41f,.10f,new Color(1,.17f,.54f));
        ivory=Mat("Paper LED",new Color(.8f,.69f,.43f),.22f,0f,new Color(.70f,.55f,.4f));
        paper=Mat("Oily canvas",new Color(.56f,.43f,.33f),.16f,0f);
        subSign=Load("CS_Sign_Sub01");p7Sign=Load("CS_Sign_P7");exchangeSign=Load("CS_Sign_Exchange");
        font=UtilityFont();
    }

    private static TMP_FontAsset UtilityFont()
    {
        const string output = Folder + "/Basement Utility Bold SDF.asset";

        bool Valid(TMP_FontAsset candidate)
        {
            if (candidate == null || candidate.material == null || candidate.atlasTextures == null ||
                candidate.atlasTextures.Length != 1 || candidate.atlasTextures[0] == null) return false;
            var tex = candidate.atlasTextures[0];
            return tex.width >= 512 && tex.height >= 512 &&
                candidate.material.GetTexture("_MainTex") == tex &&
                AssetDatabase.GetAssetPath(tex) == output &&
                AssetDatabase.GetAssetPath(candidate.material) == output &&
                candidate.HasCharacter('Я');
        }

        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(output);
        if (Valid(existing)) return existing;
        if (existing != null && !AssetDatabase.DeleteAsset(output))
            throw new InvalidOperationException("Could not replace the unfinished Basement-local font asset.");
        var source = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/ThirdParty/ArtDesireBoutique/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold.ttf");
        if (source == null) source = AssetDatabase.LoadAssetAtPath<Font>(
            "Assets/ThirdParty/ArtDesireBoutique/TextMesh Pro/Fonts/LiberationSans.ttf");
        if (source == null) return Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        var f = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        f.name="Basement Utility Bold SDF";
        string chars = " !/-+0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
        if (!f.TryAddCharacters(chars, out string missing))
            Debug.LogWarning("Basement route type missing characters: " + missing);
        var atlas = f.atlasTextures[0];
        var material = f.material;
        if (atlas == null || material == null) throw new InvalidOperationException("TMP did not generate the Basement glyph atlas.");
        atlas.name="Basement Utility Font Atlas";
        material.name="Basement Utility Font Material";
        atlas.hideFlags=HideFlags.None;
        material.hideFlags=HideFlags.None;
        AssetDatabase.CreateAsset(f, output);
        AssetDatabase.AddObjectToAsset(atlas, output);
        AssetDatabase.AddObjectToAsset(material, output);
        f.atlasTextures=new[] {atlas};
        f.material=material;
        material.SetTexture("_MainTex",atlas);
        f.atlasPopulationMode=AtlasPopulationMode.Static;
        EditorUtility.SetDirty(atlas);
        EditorUtility.SetDirty(material);
        EditorUtility.SetDirty(f);
        // Persist the self-contained font before any possible navigation or scene check aborts.
        AssetDatabase.SaveAssetIfDirty(f);
        AssetDatabase.ImportAsset(output,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var persisted=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(output);
        if (!Valid(persisted)) throw new InvalidOperationException("Basement font or texture link did not persist after reimport.");
        Debug.Log($"BASEMENT_FONT_OK glyphs={persisted.characterTable.Count} atlas={persisted.atlasTextures[0].width}x{persisted.atlasTextures[0].height}");
        return persisted;
    }

    private static void RewriteRouteLabels(Transform routeRoot)
    {
        if (font == null) return;
        foreach (var t in routeRoot.GetComponentsInChildren<TextMeshPro>(true))
        {
            string key = t.text.Replace("  ", " ").Trim();
            string clean = key switch {
                "01 СЕРВЕРНАЯ" or "01 NETWORK" => "01 NETWORK",
                "КОРОТКИЙ ПУТЬ" or "SHORT ROUTE" => "SHORT ROUTE",
                "02 ТЕХПРОХОД" or "02 SERVICE" => "02 SERVICE",
                "ДЛИННЕЕ / ТАЙНИК" or "LONG / CACHE" => "LONG / CACHE",
                "ОБЩИЙ ЛИФТ" or "MAIN LIFT" => "MAIN LIFT",
                _ => null
            };
            if (clean == null) continue;
            t.font = font;
            t.fontSharedMaterial = font.material;
            t.text = clean;
            t.characterSpacing = 6;
            // Keep physical wayfinding legible against local practical lights.
            t.color = new Color(.90f,.96f,.96f);
        }
    }

    private static Material Load(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Street+name+".mat");
    private static Material Mat(string name,Color c,float smooth,float metal,Color glow=default)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
            AssetDatabase.CreateAsset(m,path);
        }
        m.color=c;
        m.SetFloat("_Smoothness",smooth);
        m.SetFloat("_Metallic",metal);
        if(glow!=default) {m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",glow);}
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Cover(Transform root,string name,Vector3 at,Vector3 size,float yaw=0)
    {
        var go=Group(root,name,at);
        go.localRotation=Quaternion.Euler(0,yaw,0);
        go.gameObject.layer=obstacle;
        go.gameObject.AddComponent<BoxCollider>().size=size;
    }

    private static void Awning(Transform root,string name,Vector3 at,float width,float depth,float yaw,Material m)
    {
        var r=Group(root,name,at);r.localRotation=Quaternion.Euler(0,yaw,0);
        if(physicalFinish)
        {
            SoftAwning(r,width,depth,m);
            return;
        }
        for(int i=0;i<9;i++)
        {
            float x=(i-4)*width/9f;
            float sag=.16f*(1-(x*x)/(width*width*.286f));
            var p=Box(r,"Oilcloth pleat",new Vector3(x,sag*.35f,0),new Vector3(width/9f+.021f,.037f,depth),
                i%5==1?ocher:m,(i-4)*.77f);
            p.transform.localRotation*=Quaternion.Euler(6+(i%3)*1.7f,0,(i%3-1)*3);
            Box(r,"Short curtain hem",new Vector3(x,-.097f-(i%3)*.033f,-depth*.51f),
                new Vector3(width/9f+.017f,.16f+(i%3)*.062f,.042f),i%4==0?ocher:m,(i-4)*.65f);
        }
        foreach(float x in new[]{-width*.475f,width*.475f})
        {
            Pipe(r,"Awning brackets",new Vector3(x,-.10f,-depth*.49f),new Vector3(x,.26f,depth*.37f),.028f,alloy);
            Pipe(r,"Stays",new Vector3(x,.27f,depth*.37f),new Vector3(x,.44f,depth*.65f),.025f,rubber);
        }
        Pipe(r,"Hand-welded awning edge",new Vector3(-width*.52f,-.05f,-depth*.42f),new Vector3(width*.52f,-.055f,-depth*.42f),.035f,alloy);
    }

    public static void RefreshPhysicalFinish(Transform routeRoot)
    {
        var pass = routeRoot.Find(Pass);
        if(pass==null) throw new InvalidOperationException("Undercity pass is missing.");
        const string Tag = "Real cloth and rounded prop edges";
        if(pass.Find(Tag)!=null) return;
        var names=new[]{Booth,"C - Long route settlement"};
        var old=names.Select(n=>pass.Find(n)).ToArray();
        if(old.Any(t=>t==null)) throw new InvalidOperationException("Old workshop geometry missing.");
        var replacement=new Transform[2];
        var preserved=old.Select(t=>t.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled).ToArray()).ToArray();
        if(preserved.Any(a=>a.Length!=1)) throw new InvalidOperationException("Unexpected enabled workshop colliders; no art touched.");

        try
        {
            Palette();
            plum=Load("CS_MarketFabric") ?? Fabric();
            paper=Fabric();
            physicalFinish=true;
            panels.Clear();
            for(int i=0;i<names.Length;i++) replacement[i]=Group(pass,names[i],Vector3.zero);
            if(!Fork(replacement[0],createCollider:false)) throw new InvalidOperationException("Cannot replace the working exchange with a missing hero.");
            Service(replacement[1],createCollider:false);
            if(replacement.Any(t=>t.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled)))
                throw new InvalidOperationException("Visual-only sculpt created an active collider.");
            foreach(var pair in panels) Combine(pair.Key,pair.Value,pair.Key.name[0]+"_SurfaceFinish");
            for(int i=0;i<old.Length;i++)
                foreach(var c in preserved[i]) c.transform.SetParent(replacement[i],true);
            foreach(var previous in old) Object.DestroyImmediate(previous.gameObject);
            Group(pass,Tag,Vector3.zero);
        }
        catch
        {
            for(int i=0;i<replacement.Length;i++)
                if(replacement[i]!=null) Object.DestroyImmediate(replacement[i].gameObject);
            throw;
        }
        finally {panels.Clear();physicalFinish=false;}
    }

    private static Material Fabric()
    {
        var path = AssetDatabase.FindAssets("Fabric_01_Blue t:Material",new[]{"Assets/ThirdParty"})
            .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        if(path!=null)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material!=null)return material;
        }
        return Mat("Plain cotton backing",new Color(.44f,.42f,.31f),.22f,0f);
    }

    private static void SoftAwning(Transform r,float width,float depth,Material fabric)
    {
        const int W=28,D=10;
        var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
        // Fixed at the two side stays; center of each tensioned span sags. Geometry, not a noise normal.
        for(int side=0;side<2;side++)
        for(int z=0;z<=D;z++)for(int x=0;x<=W;x++)
        {
            float u=x/(float)W,t=z/(float)D;
            float span=Mathf.Sin(Mathf.PI*u);
            float sag=-.101f*span*Mathf.Sin(Mathf.PI*t);
            float hem=-.142f*(1-t)*(1-t)*span;
            float gathers=.019f*Mathf.Sin((u*5.6f+t*.37f)*Mathf.PI*2f)*span*(1-t);
            v.Add(new Vector3((u-.5f)*width,.091f+(t-.5f)*.146f+sag+hem+gathers-side*.007f,
                (t-.5f)*depth+.028f*Mathf.Sin(Mathf.PI*u*2)*(1-t)));
            uv.Add(new Vector2(u*width*2.52f,t*depth*2.70f)); // broaden fine weave to avoid moire in VR
        }
        int row=W+1,part=row*(D+1);
        for(int z=0;z<D;z++)for(int x=0;x<W;x++)
        {
            int a=z*row+x,b=a+1,c=a+row,d=c+1;
            ix.AddRange(new[]{a,c,b,b,c,d,part+a,part+b,part+c,part+b,part+d,part+c});
        }
        var mesh=new Mesh{name="Welded frame with stretched waterproof cloth"};
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();
        mesh.RecalculateTangents();mesh.RecalculateBounds();
        var go=new GameObject("Fabric - two-sided drape");
        var f=go.AddComponent<MeshFilter>();f.sharedMesh=mesh;go.AddComponent<MeshRenderer>();
        Attach(r,go,Vector3.zero,Vector3.one,fabric);
        foreach(float x in new[]{-width*.475f,width*.475f})
        {
            Pipe(r,"Bent steel awning stay",new Vector3(x,-.047f,-depth*.51f),new Vector3(x,.183f,depth*.53f),.019f,alloy);
            Pipe(r,"Back attachment",new Vector3(x,.183f,depth*.53f),new Vector3(x,.321f,depth*.69f),.018f,alloy);
        }
        for(int i=0;i<7;i++)
        {
            float u=i/6f;
            Pipe(r,"Front rope hem",v[i*4],v[Mathf.Min(W,i*4+4)],.012f,rubber);
            if(u>0 && u<1)
                Cylinder(r,"Grommet ferrule",v[i*4]+Vector3.up*.005f,new Vector3(.037f,.013f,.037f),alloy);
        }
    }

    private static Mesh RoundedBox(Vector3 size)
    {
        var half = size*.5f;
        float radius = Mathf.Min(.028f,Mathf.Min(half.x,half.y,half.z)*.42f);
        var core=half-Vector3.one*radius;
        var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
        void Face(Vector3 normal,Vector3 u,Vector3 w,float h,float hx,float hy)
        {
            int at=v.Count;
            float[] a={-hx,-hx+radius*.42f,-hx+radius,hx-radius,hx-radius*.42f,hx};
            float[] b={-hy,-hy+radius*.42f,-hy+radius,hy-radius,hy-radius*.42f,hy};
            for(int y=0;y<6;y++)for(int x=0;x<6;x++)
            {
                var ideal=normal*h+u*a[x]+w*b[y];
                var start=new Vector3(Mathf.Clamp(ideal.x,-core.x,core.x),Mathf.Clamp(ideal.y,-core.y,core.y),Mathf.Clamp(ideal.z,-core.z,core.z));
                var direction=(ideal-start).normalized;
                v.Add(start+direction*radius);n.Add(direction);
                uv.Add(new Vector2((a[x]+hx)/(hx*2),(b[y]+hy)/(hy*2)));
            }
            for(int y=0;y<5;y++)for(int x=0;x<5;x++)
            {
                int i=at+y*6+x;ix.AddRange(new[]{i,i+1,i+7,i,i+7,i+6});
            }
        }
        var x=Vector3.right;var y=Vector3.up;var z=Vector3.forward;
        Face(z,x,y,half.z,half.x,half.y);Face(-z,-x,y,half.z,half.x,half.y);
        Face(x,-z,y,half.x,half.z,half.y);Face(-x,z,y,half.x,half.z,half.y);
        Face(y,x,-z,half.y,half.x,half.z);Face(-y,x,z,half.y,half.x,half.z);
        var mesh=new Mesh{name="Rounded edges / hard surface detail"};
        mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);
        mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }

    private static void Patch(Transform parent,Vector3 at,float width,float length,float yaw)
    {
        var holder=Group(parent,"Worn floor plate",at);
        holder.localRotation=Quaternion.Euler(0,yaw,0);
        Box(holder,"Patch sheet",Vector3.zero,new Vector3(width,.015f,length),floor??soot);
        foreach(float x in new[]{-width*.47f,width*.47f})
            foreach(float z in new[]{-length*.44f,length*.44f})
                Cylinder(holder,"Fastener",new Vector3(x,.011f,z),new Vector3(.059f,.008f,.059f),alloy);
        Box(holder,"Bad join",new Vector3(0,.007f,length*.41f),new Vector3(width*.95f,.010f,.055f),rubber,-1.8f);
    }

    private static void Sign(Transform parent,string name,Vector3 at,float w,float h,Material face,float yaw)
    {
        if(face==null)return;
        var r=Group(parent,name,at);
        r.localRotation=Quaternion.Euler(0,yaw,0);
        Box(r,"Exposed mounting plate",new Vector3(0,0,-.024f),new Vector3(w+.08f,h+.065f,.062f),soot);
        var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name="Screen printed plate";
        Attach(r,quad,new Vector3(0,0,.019f),new Vector3(w,h,1),face);
        var normals=quad.GetComponent<MeshFilter>().sharedMesh.normals;
        if(normals.Length>0 && normals[0].z<0) quad.transform.localRotation=Quaternion.Euler(0,180,0);
        foreach(int sign in new[]{-1,1})
        {
            Cylinder(r,"Riveted mount",new Vector3(sign*w*.48f,h*.44f,.022f),new Vector3(.027f,.013f,.027f),alloy,Quaternion.Euler(90,0,0));
            Cylinder(r,"Riveted mount",new Vector3(sign*w*.48f,-h*.44f,.022f),new Vector3(.027f,.013f,.027f),alloy,Quaternion.Euler(90,0,0));
        }
    }

    private static void Letter(Transform root,string label,Vector3 at,float size,Color color,float yaw)=>LetterOn(root,label,at,size,color,yaw);

    private static void LetterOn(Transform root,string label,Vector3 at,float size,Color color,float yaw)
    {
        var r=Group(root,label,at);
        r.localRotation=Quaternion.Euler(0,yaw,0);
        var t=r.gameObject.AddComponent<TextMeshPro>();
        if(font!=null)t.font=font;
        t.rectTransform.sizeDelta=new Vector2(4,.48f);
        t.fontSize=size*4f;
        t.alignment=TextAlignmentOptions.Center;
        t.text=label;t.color=color;t.characterSpacing=4;
        t.textWrappingMode=TextWrappingModes.NoWrap;
    }

    private static void Canister(Transform root,Vector3 p,float radius,float height,Material cap)
    {
        Cylinder(root,"Printed cell body",p,new Vector3(radius*2,height*.5f,radius*2),ocher);
        Cylinder(root,"Cell anode colour",p+Vector3.up*(height*.49f),new Vector3(radius*2.08f,height*.07f,radius*2.08f),cap);
        Cylinder(root,"Cell base collar",p-Vector3.up*(height*.47f),new Vector3(radius*2.18f,height*.065f,radius*2.18f),soot);
        Cylinder(root,"Cell inventory stripe",p+Vector3.up*(height*.24f),new Vector3(radius*2.05f,height*.09f,radius*2.05f),alloy);
    }

    private static void Cable(Transform r,string name,Vector3[] points,float radius,Material m)
    {
        for(int i=0;i+1<points.Length;i++) Pipe(r,name,points[i],points[i+1],radius,m);
    }

    private static void Pipe(Transform r,string name,Vector3 a,Vector3 b,float radius,Material m)
    {
        var delta=b-a;
        Cylinder(r,name,(a+b)*.5f,new Vector3(radius*2,delta.magnitude*.52f,radius*2),m,Quaternion.FromToRotation(Vector3.up,delta));
    }

    private static void Lamp(Transform root,Vector3 source,Vector3 target,Color color,float power,float range,float angle)
    {
        var r=Group(root,"Small practical light",source);
        r.localRotation=Quaternion.LookRotation(target-source,Vector3.up);
        var l=r.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=color;l.intensity=power;l.range=range;l.spotAngle=angle;
        l.innerSpotAngle=angle*.48f;l.shadows=LightShadows.None;
    }

    private static GameObject PlacePrefab(Transform parent,string path,string name,Vector3 floorPos,Vector3 max,float yaw)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null)return null;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        go.name=name;
        go.transform.localRotation=Quaternion.Euler(0,yaw,0)*go.transform.localRotation;
        go.transform.localPosition=floorPos;
        var visuals=go.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
        if(visuals.Length==0){Object.DestroyImmediate(go);return null;}
        Bounds RenderBounds(){Bounds b=visuals[0].bounds;foreach(var r in visuals)b.Encapsulate(r.bounds);return b;}
        var s=RenderBounds().size;
        go.transform.localScale*=Mathf.Min(max.x/Mathf.Max(.01f,s.x),max.y/Mathf.Max(.01f,s.y),max.z/Mathf.Max(.01f,s.z));
        var b=RenderBounds();
        go.transform.position+=parent.TransformPoint(floorPos)-new Vector3(b.center.x,b.min.y,b.center.z);
        foreach(var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
        foreach(var rigid in go.GetComponentsInChildren<Rigidbody>(true)) {rigid.isKinematic=true;rigid.useGravity=false;}
        return go;
    }

    private static GameObject Box(Transform root,string name,Vector3 p,Vector3 scale,Material material,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
        Attach(root,go,p,scale,material);go.transform.localRotation=Quaternion.Euler(0,yaw,0);
        if(physicalFinish && Mathf.Min(scale.x,scale.y,scale.z) > .066f &&
            Mathf.Max(scale.x,scale.y,scale.z) >= .31f)
        {
            go.transform.localScale=Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh = RoundedBox(scale);
        }
        return go;
    }

    private static void Cylinder(Transform root,string name,Vector3 p,Vector3 scale,Material material,Quaternion q=default)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;
        Attach(root,go,p,scale,material);go.transform.localRotation=q==default?Quaternion.identity:q;
    }

    private static void Attach(Transform root,GameObject go,Vector3 p,Vector3 scale,Material material)
    {
        go.transform.SetParent(root,false);go.transform.localPosition=p;go.transform.localScale=scale;
        if(go.TryGetComponent<Collider>(out var c))Object.DestroyImmediate(c);
        var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
        Transform region=root;
        while(region.parent!=null && !region.parent.name.StartsWith("06 -",StringComparison.Ordinal))region=region.parent;
        if(!panels.TryGetValue(region,out var list))panels.Add(region,list=new List<MeshFilter>());
        list.Add(go.GetComponent<MeshFilter>());
    }

    private static int Combine(Transform root,List<MeshFilter> pieces,string assetStem=null)
    {
        var materialGroups=pieces.GroupBy(m=>m.GetComponent<MeshRenderer>().sharedMaterial).ToArray();
        var chunks=new List<Mesh>();
        var mats=new List<Material>();
        foreach(var g in materialGroups)
        {
            var m=new Mesh{indexFormat=IndexFormat.UInt32};
            m.CombineMeshes(g.Select(x=>new CombineInstance{mesh=x.sharedMesh,
                transform=root.worldToLocalMatrix*x.transform.localToWorldMatrix}).ToArray(),true,true);
            chunks.Add(m);mats.Add(g.Key);
        }
        var result=new Mesh{name=root.name,indexFormat=IndexFormat.UInt32};
        result.CombineMeshes(chunks.Select(m=>new CombineInstance{mesh=m,transform=Matrix4x4.identity}).ToArray(),false,false);
        foreach(var m in chunks)Object.DestroyImmediate(m);
        string path=Folder+"/"+(assetStem??root.name[0]+"_Assemblies")+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing==null)AssetDatabase.CreateAsset(result,path);
        else {EditorUtility.CopySerialized(result,existing);Object.DestroyImmediate(result);result=existing;EditorUtility.SetDirty(result);}
        var assembly=Group(root,"Combined dressed modules",Vector3.zero);
        assembly.gameObject.AddComponent<MeshFilter>().sharedMesh=result;
        var r=assembly.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mats.ToArray();r.shadowCastingMode=ShadowCastingMode.Off;
        foreach(var piece in pieces)Object.DestroyImmediate(piece.gameObject);
        return result.triangles.Length/3;
    }

    private static void View(Transform r,string name,Vector3 from,Vector3 target,float fov)
    {
        var p=Group(r,name,from);p.localRotation=Quaternion.LookRotation(target-from,Vector3.up);
        var c=p.gameObject.AddComponent<Camera>();c.enabled=false;c.fieldOfView=fov;c.nearClipPlane=.075f;c.farClipPlane=65;
    }

    private static Transform Group(Transform parent,string name,Vector3 at)
    {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=at;return t;}
    private static Vector3 P(float x,float z,float y=0)=>new(x,y,z);
}
