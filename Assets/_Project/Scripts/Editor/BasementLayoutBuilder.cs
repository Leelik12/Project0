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
using Object = UnityEngine.Object;

public static class BasementLayoutBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/Basement.unity";
    private const string Folder = "Assets/_Project/Scenes/Basement";
    private const string BakePath = Folder + "/RoutePassNavMesh.asset";
    public const string RootName = "Basement Route Pass";
    private static readonly Vector3 Origin = new(-50f, 35.35f, 47f);
    private static readonly Color Cool = new(.06f,.79f,.95f), Warm = new(1f,.49f,.12f), White = new(.82f,.9f,.93f);
    private static int walkLayer, wallLayer;
    private static Material floorMat, wallMat, ceilingMat, trimMat, tealMat, amberMat, whiteMat, darkMat;
    private static Transform root, solid, décor, markers;

    [MenuItem("Tools/TechnoDeath/Rebuild Basement Routes")]
    public static void Build()
    {
        Scene oldActive = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        else if (scene.isDirty) throw new InvalidOperationException("Save or stash your Basement edits before rebuilding.");
        try
        {
            SceneManager.SetActiveScene(scene);
            if (scene.GetRootGameObjects().Any(g => g.name == RootName))
            {
                ValidateAndReport(scene);
                return;
            }

            var roots = scene.GetRootGameObjects();
            var manager = Find<LevelManager>(roots);
            var player = Find<PlayerHealth>(roots);
            var rack = Find<WeaponSpawnManager>(roots);
            var oldLift = Find<ElevatorController>(roots);
            var surfaces = roots.SelectMany(g => g.GetComponentsInChildren<NavMeshSurface>(true)).ToArray();
            if (manager == null || player == null || rack == null || oldLift == null || surfaces.Length != 1 ||
                manager.enemies.Length != 13 || manager.optionalItem == null)
                throw new InvalidOperationException("Unexpected original Basement scene bindings; nothing saved.");

            walkLayer = LayerMask.NameToLayer("Walkable"); wallLayer = LayerMask.NameToLayer("Obstacle");
            if (walkLayer < 0 || wallLayer < 0) throw new InvalidOperationException("Walkable/Obstacle layers missing.");
            var palette = BuildPalette();
            try
            {
                Layout(roots, player, rack, manager, oldLift, surfaces[0]);
                Physics.SyncTransforms();
                var current = ValidateAndReport(scene);
                var nav = current.GetComponent<NavMeshSurface>();
                var fresh = nav.navMeshData;
                nav.RemoveData();
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(BakePath) != null)
                    AssetDatabase.DeleteAsset(BakePath); // only this builder's named output
                AssetDatabase.CreateAsset(fresh, BakePath);
                nav.AddData();
                SavePalette(palette);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Basement save failed");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                foreach (var m in palette)
                    if (m != null && !AssetDatabase.Contains(m)) Object.DestroyImmediate(m);
            }
        }
        finally
        {
            if (opened && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
            if (oldActive.IsValid() && oldActive.isLoaded) SceneManager.SetActiveScene(oldActive);
        }
    }

    private static void Layout(GameObject[] roots, PlayerHealth player, WeaponSpawnManager rack, LevelManager manager,
        ElevatorController oldLift, NavMeshSurface oldNav)
    {
        root = Group(null, RootName, Origin);
        solid = Group(root, "01 - VR structure", Vector3.zero);
        décor = Group(root, "02 - Props and illuminated wayfinding", Vector3.zero);
        Transform stage = Group(root, "03 - Campaign thresholds and gates", Vector3.zero);
        markers = Group(root, "04 - Route verification and preview cameras", Vector3.zero);

        var route = root.gameObject.AddComponent<BasementRouteChoice>();
        route.manager = manager;
        var serialized = new SerializedObject(manager);
        serialized.FindProperty("basementRoute").objectReferenceValue = route;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        OuterShell();
        Server();
        Service();
        Signs();

        var bodies = manager.enemies;
        var shortSlots = new[] { P(-4.1f, 8.95f), P(-5.4f,11.1f), P(-3.9f,14.4f), P(-4.4f,17.35f) };
        var longSlots = new[] { P(3.35f,9f), P(5.85f,11.95f), P(4.4f,13.55f), P(2.2f,16.3f), P(5.8f,18.18f) };
        var sharedSlots = new[] { P(-5.5f,20.45f), P(-3.1f,21.5f), P(2.6f,21.55f), P(5.45f,20.65f) };
        route.serverEnemies = bodies.Take(shortSlots.Length).ToArray();
        route.serviceEnemies = bodies.Skip(shortSlots.Length).Take(longSlots.Length).ToArray();
        var shared = bodies.Skip(shortSlots.Length + longSlots.Length).ToArray();
        if (shared.Length != sharedSlots.Length) throw new InvalidOperationException("Basement common enemy count changed.");
        PlaceEnemies(route.serverEnemies, shortSlots, .45f); PlaceEnemies(route.serviceEnemies, longSlots, .38f);
        PlaceEnemies(shared, sharedSlots, .31f);

        // Relocate, don't recreate, the saved XR rig, gun spawn, and working item-pickup prefab.
        player.transform.SetPositionAndRotation(O(P(0, .1f, .045f)), Quaternion.identity);
        RepositionRack(rack);
        var stash = manager.optionalItem;
        stash.transform.SetParent(décor, true);
        stash.transform.position = O(P(5.85f, 13.95f, .82f));
        route.serviceStash = stash;
        var pick = stash.GetComponentInChildren<ItemPickupTrigger>(true);
        if (pick != null) pick.levelManager = manager;
        RouteCrate();
        route.serverThreshold = Threshold(stage, "Server commitment", P(-3.55f,13.43f,1.1f), new Vector3(6.6f,2.2f,11.86f));
        route.serviceThreshold = Threshold(stage, "Service commitment", P(3.55f,13.43f,1.1f), new Vector3(6.6f,2.2f,11.86f));
        route.serverBarriers = new[] { Barrier(stage, -3.65f, 7f), Barrier(stage, -3.65f,19f) };
        route.serviceBarriers = new[] { Barrier(stage, 3.65f, 7f), Barrier(stage, 3.65f,19f) };

        Transform lift = Group(stage, "Shared exit elevator", P(0,26f,1.05f));
        var exitZone = lift.gameObject.AddComponent<BoxCollider>(); exitZone.isTrigger = true; exitZone.size = new Vector3(2.9f, 2.1f, 2f);
        var rigidbody = lift.gameObject.AddComponent<Rigidbody>(); rigidbody.isKinematic = true; rigidbody.useGravity = false;
        var exit = lift.gameObject.AddComponent<ElevatorController>();
        exit.loadingUI = oldLift.loadingUI; exit.progressBar = oldLift.progressBar; exit.CurrentBuildScene = oldLift.CurrentBuildScene;
        Object.DestroyImmediate(oldLift);
        oldNav.RemoveData(); oldNav.enabled = false;
        // The original geometry is retained on this same scene as disabled authoring reference (no copy / no renderer).
        foreach (var g in roots)
            if (g != null && (g.name is "AllRoom" or "Lift" or "LiftDoors")) g.SetActive(false);

        Group(root, "Server Audio Anchor", P(-3.55f,5.25f,1.9f));
        Group(root, "Service Audio Anchor", P(3.55f,5.25f,1.9f));
        View("Preview 01 - readable choice", P(0,2.35f,1.72f), P(0,7f,1.5f), 76);
        View("Preview 02 - server room", P(-4.95f,8.05f,1.8f), P(-4.25f,15f,1.25f), 69);
        View("Preview 03 - inhabited module", P(5.72f,11.2f,1.75f), P(5.4f,14.65f,1.2f), 74);
        View("Preview 04 - converged lift", P(0,20.28f,1.72f), P(.05f,25.9f,1.4f), 64);

        var nav = root.gameObject.AddComponent<NavMeshSurface>();
        nav.agentTypeID = oldNav.agentTypeID;
        nav.collectObjects = CollectObjects.Children;
        nav.layerMask = (1 << walkLayer) | (1 << wallLayer);
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        nav.BuildNavMesh();
        if (nav.navMeshData == null) throw new InvalidOperationException("Basement nav bake produced no data.");
        SnapUnits(manager.enemies);
    }

    private static void SnapUnits(IEnumerable<GameObject> roster)
    {
        foreach (var actor in roster)
        {
            var a = actor.GetComponentInChildren<EnemyStateManager>(true);
            if (a == null || a.agent == null) throw new InvalidOperationException("Missing authored guard agent: " + actor.name);
            var filter = new NavMeshQueryFilter { agentTypeID = a.agent.agentTypeID, areaMask = a.agent.areaMask };
            if (!NavMesh.SamplePosition(a.transform.position, out var on, .84f, filter))
                throw new InvalidOperationException("Cannot seat spawn on Basement nav: " + actor.name + " " + a.transform.position);
            actor.transform.position += on.position - a.transform.position;
            foreach (var patrol in a.patrolPoints)
            {
                if (patrol != null && NavMesh.SamplePosition(patrol.position, out var step, .8f, filter))
                    patrol.position = step.position;
                else if (patrol != null)
                    patrol.position = on.position;
            }
        }
    }

    private static void OuterShell()
    {
        Block(solid, "Raised service deck", P(0,11.85f,-.2f), new Vector3(14f,.4f,30.2f), floorMat, walkLayer);
        Block(solid, "Ceiling slab", P(0,11.85f,3.54f), new Vector3(14f,.35f,30.2f), ceilingMat, wallLayer);
        Block(solid, "West retaining wall", P(-7,11.85f,1.64f), new Vector3(.3f,3.3f,30.2f), wallMat, wallLayer);
        Block(solid, "East retaining wall", P(7,11.85f,1.64f), new Vector3(.3f,3.3f,30.2f), wallMat, wallLayer);
        Block(solid, "Spawn bulkhead", P(0,-3.15f,1.64f), new Vector3(14,.3f+3, .3f), wallMat, wallLayer);
        Block(solid, "Tower shaft wall", P(0,26.9f,1.64f), new Vector3(14,3.3f,.3f), wallMat, wallLayer);
        Block(solid, "Branches separating firewall", P(0,13f,1.65f), new Vector3(.36f,3.3f,12.1f), wallMat, wallLayer);
        foreach (float z in new[] { 7f,19f })
        {
            Block(solid, "Deck partition core", P(0,z,1.64f), new Vector3(4.25f,3.3f,.32f), wallMat, wallLayer);
            Block(solid, "Deck partition west", P(-6.16f,z,1.64f), new Vector3(1.63f,3.3f,.32f), wallMat, wallLayer);
            Block(solid, "Deck partition east", P(6.16f,z,1.64f), new Vector3(1.63f,3.3f,.32f), wallMat, wallLayer);
        }
        foreach (var x in new[] { -4.5f, 4.5f })
            Block(solid,"Common lobby - shaft separator",P(x,23.05f,1.65f),new Vector3(4.85f,3.3f,.34f),wallMat,wallLayer);
        foreach (var x in new[] { -2.13f, 2.13f })
            Block(solid,"Shaft cheek",P(x,25.13f,1.65f),new Vector3(.38f,3.3f,3.85f),wallMat,wallLayer);
        for (int i=0; i<10; i++)
        {
            float z=-1.5f+i*3f;
            Block(décor,"Ceiling girder",P(0,z,3.27f),new Vector3(13.55f,.13f,.24f),trimMat);
            Block(décor,"Deck seam",P(0,z,.006f),new Vector3(13.5f,.016f,.034f),darkMat);
        }
        foreach (var x in new[] { -6.79f, 6.79f })
            for (float z= -.8f; z < 26f; z+=2.5f)
            {
                Block(décor,"Rib",P(x,z,1.55f),new Vector3(.1f,3.1f,.17f),trimMat);
                Block(décor,"Low marker",P(x,z,.47f),new Vector3(.08f,.055f,.78f), x < 0 ? tealMat : amberMat);
            }
        Lamp(P(0,1.7f,2.95f),White,10,6);
        Lamp(P(-3.9f,4.9f,2.8f),Cool,9,5.5f);
        Lamp(P( 3.9f,4.9f,2.8f),Warm,9,5.5f);
        Lamp(P(0,21.4f,2.95f),White,11,7);
        Lamp(P(0,25.4f,2.75f),Cool,5,4);
        Block(décor,"Common lift panel frame",P(0,23f,2.92f),new Vector3(4.1f,.39f,.48f),darkMat);
        Block(décor,"Lift threshold",P(0,23.1f,.02f),new Vector3(3.9f,.04f,.25f),tealMat);
    }

    private static void Server()
    {
        for (int i=0; i<7; ++i)
        {
            float z = 8.38f + i*1.52f;
            for (int side=0;side<2;++side)
            {
                float x = side == 0 ? -6.22f : -1.61f;
                Block(solid,"Reinforced server rack",P(x,z,1.21f),new Vector3(1.07f,2.42f,1.15f),trimMat,wallLayer);
                float face = x + (side == 0 ? .552f : -.552f);
                Block(décor,"Mesh rack grille",P(face,z,1.15f),new Vector3(.035f,1.94f,1.03f),darkMat);
                for (int j=0;j<4;++j)
                {
                    Block(décor,"Rack vent",P(face + (side==0?.02f:-.02f),z, .54f+j*.43f),
                        new Vector3(.025f,.055f,.94f),wallMat);
                    Block(décor,"Rack status",P(face + (side==0?.033f:-.033f),z-.32f, .6f+j*.43f),
                        new Vector3(.031f,.036f,.085f),tealMat);
                }
            }
        }
        Block(solid,"Offset server cover fin",P(-3.23f,12.45f,.73f),new Vector3(.58f,1.46f,1.2f),trimMat,wallLayer);
        for (float z=8.5f;z<=17.6f;z+=3.8f) Lamp(P(-3.9f,z,2.83f),Cool,7,5.4f);
        Block(décor,"Server floor guide lane",P(-4.68f,13,.015f),new Vector3(.105f,.026f,11.8f),tealMat);
        Label(P(-3.65f,18.79f,2.7f),"LIFT  /  AHEAD",.34f,Cool);
    }

    private static void Service()
    {
        Block(solid,"Service switchback A",P(2.54f,10.7f,1.64f),new Vector3(4.72f,3.3f,.26f),wallMat,wallLayer);
        Block(solid,"Service switchback B",P(5.18f,15.18f,1.64f), new Vector3(3.65f,3.3f,.26f),wallMat,wallLayer);
        Block(solid,"Service tool lockers - switchback C",P(2.26f,17.65f,1.64f),
            new Vector3(4.21f,3.3f,.26f),wallMat,wallLayer);
        for(int i=0;i<5;i++)
        {
            Block(décor,"Tool board",P(.29f,11.5f+i*.65f,1.75f),new Vector3(.11f,.86f,.55f),trimMat);
            Block(décor,"Tool board indicator",P(.37f,11.5f+i*.65f,2.02f),new Vector3(.025f,.048f,.27f),amberMat);
        }
        Block(solid,"Service worktop",P(1.02f,12.7f,.73f),new Vector3(1.14f,.24f,3.2f),trimMat,wallLayer);
        Block(solid,"Bunk frame",P(6.45f,13.18f,.39f),new Vector3(.84f,.72f,1.63f),trimMat,wallLayer);
        Block(décor,"Bunk padding",P(6.45f,13.08f,.81f),new Vector3(.84f,.14f,1.52f),wallMat);
        Block(décor,"Bunk cushion",P(6.45f,12.55f,.92f),new Vector3(.67f,.14f,.36f),whiteMat);
        Block(solid,"Stash stand",P(5.85f,14.23f,.25f),new Vector3(.94f,.49f,.79f),trimMat,wallLayer);
        Block(décor,"Service ceiling pipe",P(6.55f,12.8f,2.77f),new Vector3(.22f,.22f,11.35f),trimMat);
        Label(P(5.65f,15.30f,2.12f),"CREW BUNKS",.43f,Warm);
        Label(P(5.72f,14.57f,1.45f),"STASH",.27f,Warm);
        Label(P(3.57f,18.79f,2.7f),"LIFT  /  AHEAD",.34f,Warm);
        Lamp(P(5.82f,9.3f,2.88f),Warm,6.6f,5.1f);
        Lamp(P(3.51f,13.25f,2.77f),Warm,8.9f,6.4f);
        Lamp(P(5.05f,17.7f,2.84f),Warm,6.5f,5.1f);
        float y=.019f;
        Line(P(5.77f,8,y),P(5.77f,12.6f,y),amberMat);
        Line(P(5.77f,12.6f,y),P(2.22f,12.6f,y),amberMat);
        Line(P(2.22f,12.6f,y),P(2.22f,16.45f,y),amberMat);
        Line(P(2.22f,16.45f,y),P(5.08f,16.45f,y),amberMat);
        Line(P(5.08f,16.45f,y),P(5.08f,18.23f,y),amberMat);
        Line(P(5.08f,18.23f,y),P(3.67f,18.55f,y),amberMat);
    }

    private static void Signs()
    {
        foreach (float x in new[] { -3.65f,3.65f })
        {
            bool server = x < 0f;
            Material accent = server ? tealMat : amberMat;
            Color color = server ? Cool : Warm;
            Block(décor,"Route sign chassis",P(x,6.81f,2.6f),new Vector3(3.18f,.95f,.27f),darkMat);
            Block(décor,"Route sign border",P(x,6.65f,3.02f),new Vector3(3.05f,.06f,.05f),accent);
            Label(P(x,6.638f,2.73f),server ? "01  NETWORK" : "02  SERVICE",.49f,color);
            Label(P(x,6.636f,2.39f),server ? "SHORT ROUTE" : "LONG  /  CACHE",.28f,White);
            for (int side = -1;side <=1;side +=2)
                Block(décor,"Portal edge",P(x+side*1.57f,6.79f,1.0f),new Vector3(.065f,1.88f,.09f),accent);
            for (int n=0;n<4;n++)
            {
                float at = 3.85f+n*.55f, spread=.14f;
                Line(P(x,at+.24f,.024f),P(x-spread,at,.024f),accent);
                Line(P(x,at+.24f,.024f),P(x+spread,at,.024f),accent);
            }
        }
        Label(P(0,6.806f,1.75f),"BASEMENT",.37f,White);
        Label(P(0,6.804f,1.42f),"TWO ROUTES",.215f,White);
        Label(P(0,22.72f,2.94f),"MAIN  LIFT",.45f,Cool);
        Label(P(0,26.66f,1.65f),"EXIT",.37f,White);
    }

    private static GameObject Barrier(Transform parent, float x, float z)
    {
        var barrier = Block(parent,"Locked alternate passage",P(x,z,1.13f),new Vector3(3.23f,2.25f,.31f),darkMat,wallLayer);
        var obstacle = barrier.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box; obstacle.size=Vector3.one; obstacle.carving=true;
        Block(barrier.transform,"Lock rail",new Vector3(0,.35f,-.53f),new Vector3(.88f,.055f,.10f),amberMat);
        Block(barrier.transform,"Lock rail reverse",new Vector3(0,.35f,.53f),new Vector3(.88f,.055f,.10f),amberMat);
        barrier.SetActive(false);
        return barrier;
    }

    private static BoxCollider Threshold(Transform parent, string name, Vector3 where, Vector3 size)
    { var c=Group(parent,name,where).gameObject.AddComponent<BoxCollider>();c.isTrigger=true;c.size=size;return c; }

    private static void PlaceEnemies(GameObject[] roster, Vector3[] slots, float roam)
    {
        var patrols = Group(root,"Basement authored patrol points",Vector3.zero);
        for (int i=0;i<roster.Length;++i)
        {
            var obj = roster[i]; var ai = obj.GetComponentInChildren<EnemyStateManager>(true);
            Vector3 where = O(slots[i] + Vector3.up*.015f);
            obj.transform.rotation = Quaternion.Euler(0,180f,0);
            obj.transform.position += where - (ai != null ? ai.transform.position : obj.transform.position);
            obj.SetActive(true);
            if (ai == null) continue;
            var pathPoints = new[] { Group(patrols,obj.name+" - wait",slots[i]),
                Group(patrols,obj.name+" - stroll",slots[i]+ Vector3.forward * roam) };
            var aiOverride = new SerializedObject(ai);
            var positions = aiOverride.FindProperty(nameof(EnemyStateManager.patrolPoints));
            positions.arraySize = pathPoints.Length;
            for (int iPoint=0; iPoint < pathPoints.Length; ++iPoint)
                positions.GetArrayElementAtIndex(iPoint).objectReferenceValue = pathPoints[iPoint];
            aiOverride.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
        }
    }

    private static void RepositionRack(WeaponSpawnManager rack)
    {
        rack.transform.position = O(P(-1.85f,1.05f,0));
        rack.transform.rotation = Quaternion.identity;
        foreach (Transform child in rack.transform)
            if (child.name.StartsWith("Table Metal", StringComparison.Ordinal)) child.gameObject.SetActive(false);
        Block(solid,"Equipment bench",P(-1.76f,1.05f,.47f),new Vector3(2.5f,.93f,.77f),trimMat,wallLayer);
        rack.weaponSpawnPoint.position = O(P(-1.85f,1f,1.06f));
        if (rack.weaponSpawnPointAkimbo != null) rack.weaponSpawnPointAkimbo.position = O(P(-2.7f,1f,1.06f));
        var slots = new[] {rack.ammoSpawnPoint1,rack.ammoSpawnPoint2,rack.ammoSpawnPoint3,rack.ammoSpawnPoint4,
            rack.ammoSpawnPoint5,rack.ammoSpawnPoint6,rack.ammoSpawnPoint7,rack.ammoSpawnPoint8,rack.ammoSpawnPoint9};
        for(int i=0;i<slots.Length;++i)
            if (slots[i]!=null) slots[i].position = O(P(-2.66f+i%5*.43f, .78f+(i/5)*.51f, 1.03f));
        if (rack.grenadeSpawnPoint!=null) rack.grenadeSpawnPoint.position=O(P(-.79f,.91f,1.07f));
    }

    private static void RouteCrate()
    {
        var kit=Resources.Load<FloorSupplyKit>("FloorSupplyKit");
        if (kit==null || kit.crate==null) return;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(kit.crate,décor);
        go.name="Server rescue cache casing";
        Vector3 p=O(P(5.86f,14.23f,.50f));go.transform.position=p;
        var r=go.GetComponentInChildren<MeshRenderer>();
        if(r!=null)
        {
            Vector3 size=r.bounds.size;
            go.transform.localScale*=.72f/Mathf.Max(size.x,size.y,size.z,.01f);
            var b=r.bounds;
            go.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled=false;
    }

    public static BasementRouteChoice ValidateAndReport(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        var route=Find<BasementRouteChoice>(roots);
        var player=Find<PlayerHealth>(roots);
        var lift=Find<ElevatorController>(roots);
        if (route==null || player==null || lift==null) throw new InvalidOperationException("Missing route, XR player or exit.");
        var h=route.transform;
        var from=player.transform.position;
        // Measure the forced route shapes, not a beeline or a cosmetic arrow.
        Vector3[] left={from,h.TransformPoint(P(-3.65f,8.45f)),h.TransformPoint(P(-4.45f,13f)),
            h.TransformPoint(P(-3.65f,18f)),h.TransformPoint(P(-3.65f,20.1f)),lift.transform.position};
        Vector3[] right={from,h.TransformPoint(P(3.65f,8.45f)),h.TransformPoint(P(5.8f,11.3f)),
            h.TransformPoint(P(2.12f,14.6f)),h.TransformPoint(P(2.22f,16.14f)),h.TransformPoint(P(5.03f,18.24f)),h.TransformPoint(P(3.65f,20.1f)),lift.transform.position};
        float fast=Length(left), slow=Length(right);
        if (slow - fast < 3f) throw new InvalidOperationException($"Service branch too similar in length ({fast:F1}/{slow:F1} m)");
        foreach (var unit in route.manager.enemies)
        {
            if (unit==null) throw new InvalidOperationException("Null enemy in floor list");
            var ai=unit.GetComponentInChildren<EnemyStateManager>(true);
            if (ai==null || !NavMesh.SamplePosition(ai.transform.position,out _,.58f,NavMesh.AllAreas))
                throw new InvalidOperationException("Enemy missing baked navigable surface: "+unit.name+" @ "+unit.transform.position);
        }
        Debug.Log($"BASEMENT_NAV_OK Server={fast:F1}m Service={slow:F1}m Spawn={from} Lift={lift.transform.position}");
        foreach (var cam in route.GetComponentsInChildren<Camera>(true))
            Debug.Log($"BASEMENT_PREVIEW {cam.name} pos={cam.transform.position:F3} rot={cam.transform.eulerAngles:F1} fov={cam.fieldOfView}");
        return route;

        static float Length(Vector3[] nodes)
        {
            float length=0;
            var path=new NavMeshPath();
            for(int i=1;i<nodes.Length;++i)
            {
                if(!NavMesh.SamplePosition(nodes[i-1],out var a,1.4f,NavMesh.AllAreas) ||
                    !NavMesh.SamplePosition(nodes[i],out var b,1.4f,NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) ||
                    path.status!=NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Unreachable Basement segment "+nodes[i-1]+" → "+nodes[i]);
                var corners=path.corners;
                for(int j=1;j<corners.Length;j++) length+=Vector3.Distance(corners[j-1],corners[j]);
            }
            return length;
        }
    }

    private static T Find<T>(IEnumerable<GameObject> roots) where T:Component =>
        roots.SelectMany(g=>g.GetComponentsInChildren<T>(true)).SingleOrDefault();
    private static Vector3 P(float x,float z,float y=0)=>new(x,y,z);
    private static Vector3 O(Vector3 local)=>root.TransformPoint(local);
    private static Transform Group(Transform parent,string name,Vector3 position)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=position;return t;
    }
    private static GameObject Block(Transform parent,string name,Vector3 center,Vector3 size,Material mat,int layer=-1)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;
        go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if (layer<0) Object.DestroyImmediate(go.GetComponent<Collider>());
        else go.layer=layer;
        return go;
    }
    private static void Line(Vector3 a,Vector3 b,Material m)
    {
        var d=b-a;
        var go=Block(décor,"Painted floor route",(a+b)*.5f,new Vector3(.084f,.018f,d.magnitude),m);
        go.transform.localRotation=Quaternion.LookRotation(d,Vector3.up);
    }
    private static void Lamp(Vector3 p,Color color,float intensity,float range)
    {
        var go=Group(décor,"Diffused practical",p);
        var light=go.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=color;
        light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
        Block(décor,"Practical housing",p+Vector3.up*.22f,new Vector3(.68f,.18f,.26f),darkMat);
        Block(décor,"Practical lens",p+Vector3.up*.12f,new Vector3(.58f,.068f,.19f),color==Cool?tealMat:color==Warm?amberMat:whiteMat);
    }
    private static void Label(Vector3 p,string label,float size,Color color)
    {
        var title=Group(décor,label,p);
        var mesh=title.gameObject.AddComponent<TextMeshPro>();
        var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if(font!=null) mesh.font=font;
        mesh.rectTransform.sizeDelta=new Vector2(4.4f,.55f);
        mesh.text=UiText.Widen(label);mesh.alignment=TextAlignmentOptions.Center;
        mesh.fontSize=size*4f;mesh.color=color;mesh.textWrappingMode=TextWrappingModes.NoWrap;
    }
    private static void View(string name,Vector3 from,Vector3 look,float fov)
    {
        var t=Group(markers,name,from);
        t.localRotation=Quaternion.LookRotation(look-from,Vector3.up);
        var c=t.gameObject.AddComponent<Camera>();c.enabled=false;c.fieldOfView=fov;c.nearClipPlane=.075f;c.farClipPlane=72;
    }
    private static Material[] BuildPalette()
    {
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        var flat=Shader.Find("Universal Render Pipeline/Unlit");
        if(lit==null || flat==null) throw new InvalidOperationException("Missing URP shaders");
        Material Make(string name,Shader shader,Color color)
        {
            var m=new Material(shader){name="RoutePass "+name,color=color};
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.23f);
            return m;
        }
        floorMat=Make("Deck",lit,new Color(.19f,.24f,.255f));
        wallMat=Make("Wall",lit,new Color(.26f,.31f,.335f));
        ceilingMat=Make("Ceiling",lit,new Color(.11f,.14f,.16f));
        trimMat=Make("Steel",lit,new Color(.13f,.18f,.20f));
        darkMat=Make("Charcoal",lit,new Color(.03f,.05f,.067f));
        tealMat=Make("Cyan marker",flat,Cool);
        amberMat=Make("Amber marker",flat,Warm);
        whiteMat=Make("White practical",flat,White);
        return new[]{floorMat,wallMat,ceilingMat,trimMat,darkMat,tealMat,amberMat,whiteMat};
    }
    private static void SavePalette(IEnumerable<Material> materials)
    {
        const string MaterialFolder=Folder+"/RoutePass";
        if(!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder(Folder,"RoutePass");
        foreach(var m in materials)
        {
            string path=MaterialFolder+"/"+m.name+".mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(path)!=null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m,path);
        }
    }
}
