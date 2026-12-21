using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static partial class ZeroEntryEpisodeBuild
{
    public const string SceneName = "TheFirstLevel";
    public const string EpisodeRoot = "LEVEL OVERHAUL / Entry sorting episode";
    const string Art = "Assets/_Project/Art/LevelOverhaul/Entry/";
    const string Enemy = "Assets/_Project/Prefabs/Enemies/";
    const string ArtStage = "LEVEL OVERHAUL / Approved asset placements";

    public static void Apply() => Apply(SceneManager.GetActiveScene(), Console.Out);

    /// <summary>Installs the playable beat in the already-open scene; never opens or saves scenes.</summary>
    public static void Apply(Scene scene, TextWriter report)
    {
        if (!scene.isLoaded || scene.name != SceneName || scene != SceneManager.GetActiveScene())
            throw new InvalidOperationException("Apply requires the loaded first floor to be the active scene.");
        var roots = scene.GetRootGameObjects();
        if (roots.Any(r => r.name == EpisodeRoot))
        {
            Validate(scene, report);
            RefreshScannerReadability(scene,report);
            ApplySortingHall(scene,report);
            RefreshEntryLabels(scene,report);
            return;
        }
        var artRoot = roots.Single(r => r.name == ArtStage);
        var access = artRoot.GetComponent<EntryInspectionAccess>();
        var a = Required(artRoot.transform, "Panel A / Inspection").GetComponent<XRSimpleInteractable>();
        var b = Required(artRoot.transform, "Panel B / Service").GetComponent<XRSimpleInteractable>();
        var tunnel = Required(artRoot.transform, "EN07_InspectionTunnel / mount");
        var sorter = Required(artRoot.transform, "EN07_RollerSorter / mount");
        if (!access || !a || !b) throw new InvalidDataException("Missing the approved and tested XR panel pair.");
        var aGrip = a.GetComponent<BoxCollider>();
        var bGrip = b.GetComponent<BoxCollider>();
        if (!aGrip || !bGrip) throw new InvalidDataException("Missing the current panel's collider.");
        var reader = MustLoad<GameObject>(Art+"EN07_CredentialReader.fbx");
        var caseModel = MustLoad<GameObject>(Art+"EN07_SampleCase.fbx");
        var trayModel = MustLoad<GameObject>(Art+"EN07_InspectionTray.fbx");
        var aGuard = MustLoad<GameObject>(Enemy+"EnemyWithPistol1.prefab");
        var bGuard = MustLoad<GameObject>(Enemy+"EnemyWithMeeleWeapon1.prefab");
        if (!aGuard.GetComponentInChildren<EnemyHealth>(true) || !bGuard.GetComponentInChildren<EnemyHealth>(true))
            throw new InvalidDataException("Branch guard prefabs must expose EnemyHealth.");
        var manager = One<LevelManager>(roots);
        var player = One<PlayerHealth>(roots);
        var surface = One<NavMeshSurface>(roots);
        if (!surface.navMeshData) throw new InvalidDataException("No baked navigation data for the first floor.");
        int originalActors = manager.enemies.Count(e => e);
        if (NavMesh.CalculateTriangulation().indices.Length == 0) surface.AddData();
        Physics.SyncTransforms();
        var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        if (!NavMesh.SamplePosition(player.transform.position, out var from, 2f, filter)) throw new InvalidDataException("No baked start.");
        var plan = new Survey(scene, filter, from.position);
        var originalAnchors = manager.enemies.Where(e => e).Select(e => e.transform.position).ToArray();

        // Coordinates came from the approved asset pass. Resolve actual ground/clearance against the live
        // colliders, and refuse an authoring result that overlaps the shared aisle or has no complete NavMesh path.
        foreach (var panel in new[]{a,b}) plan.RequireReach(panel.transform.position + Vector3.up*.14f, "original panel");
        var homePos = sorter.position + new Vector3(.30f,.93f,.20f);
        var socketPos = tunnel.position + new Vector3(.37f,.87f,-1.38f);
        plan.RequireReach(homePos, "SORT B cassette");
        plan.RequireReach(socketPos, "inspection socket");

        var servicePoint = plan.Find(new Vector3(23.35f,-189.23f,-25.97f), "manual service release", .38f, 4,
            p => p.x > 22.50f && p.x < 24.9f && p.z > -27.13f && p.z < -25.35f);
        var claimAPoint = plan.Find(new Vector3(36.8f,-189.23f,-17.35f), "claim A counter", .44f, 6,
            p => p.x > 34.7f && p.z > -20.1f && p.z < -14.5f && AwayFrom(p,originalAnchors,2.1f));
        var claimBPoint = plan.Find(new Vector3(33.80f,-189.26f,-30.75f), "dispatch B hatch", .44f, 6,
            p => p.x > 29.0f && p.z < -27.5f && AwayFrom(p,originalAnchors,2.1f));
        if ((claimAPoint-claimBPoint).sqrMagnitude < 64f) throw new InvalidDataException("Outpost destinations are not meaningfully separate.");
        var spawnA = plan.Find(new Vector3(34.85f,-189.15f,-19.35f), "A responder", .36f, 6,
            p => p.x > 30f && p.z > -23f && p.z < -15f &&
                AwayFrom(p,originalAnchors,2.7f) && AwayFrom(p,new[]{claimAPoint},2.1f));
        var spawnB = plan.Find(new Vector3(30.70f,-189.18f,-27.84f), "B responder", .36f, 6,
            p => p.x > 28.5f && p.z < -25.55f && (p-spawnA).sqrMagnitude > 36f &&
                AwayFrom(p,originalAnchors,2.7f) && AwayFrom(p,new[]{claimBPoint},2.1f));

        var root = new GameObject(EpisodeRoot);
        try
        {
            var tower = root.AddComponent<TowerEpisode>();
            var logic = root.AddComponent<EntrySortingEpisode>();
            var startDir = Vector3.right;
            var checkpoint = Anchor(root.transform,"Checkpoint / Inspection and service",a.transform.position,startDir);
            tower.Configure(EntrySortingEpisode.InitialObjective, checkpoint);
            var fixedSign = Label(root.transform, "Guide / ENTRY A or B",
                a.transform.position+Vector3.up*1.52f+Vector3.right*.13f, startDir,
                "SECURITY // CHOOSE A OR B", new Color(.70f,1f,.96f), .96f, 3.9f);
            Label(root.transform, "Marker / A", a.transform.position+Vector3.up*1.29f+Vector3.right*.17f,
                startDir, "A  /  INSPECTION", new Color(.49f,1f,.90f), .74f, 1.9f);
            Label(root.transform, "Marker / B", b.transform.position+Vector3.up*1.29f+Vector3.right*.17f,
                startDir, "B  /  SERVICE BYPASS", new Color(1f,.77f,.35f), .74f, 1.9f);
            Label(root.transform,"Marker / SORT B",homePos+Vector3.up*.29f+Vector3.right*.03f,
                startDir, "SORT B  /  CASSETTE PICKUP",new Color(1f,.76f,.37f), .52f, 1.76f);

            var home = Anchor(root.transform,"Cassette home",homePos,startDir);
            var token = Anchor(root.transform,"Amber scan cassette / grab",homePos,startDir).gameObject;
            var view = (GameObject)PrefabUtility.InstantiatePrefab(caseModel,token.transform);
            view.transform.localScale = Vector3.one*.64f;
            // Keep the existing physically based case material family and repaint only its petrol shell.
            var amber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/CyberStreet/CS_SteelOcher.mat");
            if (amber)
                foreach (var renderer in view.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m && m.name=="CS_SteelPetrol"?amber:m).ToArray();

            var rb = token.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            var handle = token.AddComponent<BoxCollider>();
            handle.center = Vector3.up*.065f; handle.size = new Vector3(.29f,.138f,.25f);
            var grab = token.AddComponent<XRGrabInteractable>();
            grab.throwOnDetach = false; grab.useDynamicAttach = true;
            if (!grab.colliders.Contains(handle)) grab.colliders.Add(handle);

            var dockModel = (GameObject)PrefabUtility.InstantiatePrefab(trayModel,root.transform);
            dockModel.name = "Inspection cradle / dielectric tray";
            dockModel.transform.SetPositionAndRotation(socketPos+Vector3.down*.043f,Quaternion.Euler(0,90,0));
            dockModel.transform.localScale = new Vector3(.62f,.60f,.66f);
            var dock = Anchor(root.transform,"Scanner / cassette dock",socketPos,startDir).gameObject;
            var dockVolume = dock.AddComponent<BoxCollider>();
            dockVolume.isTrigger = true; dockVolume.size = new Vector3(.37f,.28f,.39f); dockVolume.center=Vector3.up*.06f;
            var socket = dock.AddComponent<EntryCassetteSocket>();
            socket.SetCassette(grab);
            socket.recycleDelayTime = 0f;
            EnsureScannerGuide(socket);
            var scanDisplay = Label(root.transform, "Guide / cradle", socketPos+Vector3.up*.30f+Vector3.right*.03f,
                startDir, "A  /  INSPECTION", new Color(.47f,1f,.91f), .57f, 2.35f);

            var relay = Terminal(root.transform, "B / manual service release",servicePoint,startDir,reader);
            var relayLabel = Label(relay.transform,"Display / manual relay",servicePoint+Vector3.up*1.39f+Vector3.right*.19f,
                startDir,"B  /  SERVICE RELAY",new Color(1f,.73f,.33f),.71f,2.0f);
            var counterA = MakeCounter(root.transform, "CLAIM A / sorting counter", claimAPoint, spawnA, aGuard,
                reader, socketPos, new Color(.52f,1f,.84f));
            var counterB = MakeCounter(root.transform, "DISPATCH B / service hatch", claimBPoint, spawnB, bGuard,
                reader, relay.transform.position, new Color(1f,.72f,.35f));

            var circuit = root.AddComponent<AudioSource>(); circuit.playOnAwake=false; circuit.spatialBlend=0f;
            var chime = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Dome_DoorOpen_Stereo_02.wav");
            logic.Configure(tower,access,a,b,grab,home,socket,relay,counterA,counterB,checkpoint,
                fixedSign,scanDisplay,relayLabel,circuit,chime);
            StylePanel(aGrip);
            StylePanel(bGrip);
            EditorUtility.SetDirty(aGrip);
            EditorUtility.SetDirty(bGrip);
            EditorSceneManager.MarkSceneDirty(scene);
            if (manager.enemies.Count(e => e) != originalActors) throw new InvalidOperationException("Base enemy roster changed.");
            Validate(scene,report);
            ApplySortingHall(scene,report);
            RefreshEntryLabels(scene,report);
            report.WriteLine($"Entry paths: cassette={homePos:F2} socket={socketPos:F2} relay={servicePoint:F2}");
            report.WriteLine($"Entry encounters: A counter={claimAPoint:F2} responder={spawnA:F2} | B counter={claimBPoint:F2} responder={spawnB:F2}");
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }
    }

    private static EntrySortingEpisode.Counter MakeCounter(Transform parent, string name, Vector3 position,
        Vector3 spawn,GameObject guard,GameObject reader,Vector3 approach,Color color)
    {
        var facing = Vector3.ProjectOnPlane(approach - position, Vector3.up).normalized;
        var station = Anchor(parent,name,position,facing);
        var terminal = Terminal(station,"Confirm transit",position,facing,reader);
        Label(station,"Identity / "+name,position+Vector3.up*1.58f+facing*.16f,
            facing,name.ToUpperInvariant(),color,1.02f,2.8f);
        var label = Label(station,"Counter status",position+Vector3.up*1.31f+facing*.17f,
            facing,"SECURITY LOCK",color,.6f,1.9f);
        var anchor=Anchor(parent,"Spawn / "+name,spawn,facing);
        return new EntrySortingEpisode.Counter { station=station.gameObject, guardPrefab=guard,
            guardSpawn=anchor, release=terminal, display=label };
    }

    private static void StylePanel(BoxCollider c)
    {
        // Ray interactor in the shipping rig ignores triggers. The interaction plate itself is solid
        // but paper-thin and around hand height, not a blocking equipment footprint.
        c.isTrigger=false;
        c.center=new Vector3(0f,.15f,.14f);
        c.size=new Vector3(.25f,.31f,.075f);
    }

    private static XRSimpleInteractable Terminal(Transform parent,string name,Vector3 position,Vector3 forward,GameObject model)
    {
        var station=Anchor(parent,name,position,forward);
        PrefabUtility.InstantiatePrefab(model,station);
        var target = Anchor(station,"Physical switch",position+Vector3.up*1.08f+forward*.153f,forward).gameObject;
        var grip=target.AddComponent<BoxCollider>();grip.size=new Vector3(.26f,.18f,.075f);
        var input=target.AddComponent<XRSimpleInteractable>();
        if(!input.colliders.Contains(grip))input.colliders.Add(grip);
        return input;
    }

    private static Transform Anchor(Transform parent,string name,Vector3 position,Vector3 direction)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.SetPositionAndRotation(position,direction.sqrMagnitude>.0001f?Quaternion.LookRotation(direction):Quaternion.identity);
        return t;
    }

    private static TextMeshPro Label(Transform parent,string name,Vector3 position,Vector3 towardPlayer,
        string content,Color color,float fontSize,float width)
    {
        var text=Anchor(parent,name,position,-towardPlayer).gameObject.AddComponent<TextMeshPro>();
        var face=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if (face) text.font=face;
        text.alignment=TextAlignmentOptions.Center;
        text.fontSize=fontSize;
        text.rectTransform.sizeDelta=new Vector2(width,.35f);
        text.textWrappingMode=TextWrappingModes.NoWrap;
        text.color=color;
        text.text=content;
        return text;
    }

    private static Transform Required(Transform parent,string name) =>
        parent.Cast<Transform>().FirstOrDefault(t => t.name == name) ?? throw new InvalidDataException($"Missing reviewed mount: {name}");
    private static T MustLoad<T>(string path) where T:Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
    private static T One<T>(GameObject[] roots) where T:Component =>
        roots.SelectMany(r=>r.GetComponentsInChildren<T>(true)).FirstOrDefault() ??
            throw new InvalidDataException($"Missing {typeof(T).Name} in first floor.");
    private static bool AwayFrom(Vector3 p,Vector3[] samples,float meters) =>
        samples.All(x=>Vector3.ProjectOnPlane(p-x,Vector3.up).sqrMagnitude>=meters*meters);

    public static void RefreshScannerReadability(Scene scene, TextWriter report)
    {
        if (!scene.isLoaded || scene.name != SceneName || scene != SceneManager.GetActiveScene())
            throw new InvalidOperationException("Scanner refresh requires the saved first floor to be the active scene.");
        var root = scene.GetRootGameObjects().Single(r => r.name == EpisodeRoot);
        EnsureScannerGuide(root.GetComponentsInChildren<EntryCassetteSocket>(true).Single());
        report.WriteLine("Entry cassette: twin emissive rails and .84m local task spot only while awaiting cassette.");
    }

    private const string GuideName = "Cassette ready / cyan guidance";
    private const string GuideMeshPath = Art+"EN07_CassetteDockGuide.asset";

    private static void EnsureScannerGuide(EntryCassetteSocket socket)
    {
        var existing = socket.transform.Cast<Transform>().FirstOrDefault(t => t.name == GuideName);
        if (existing)
        {
            if (socket.ReadinessGuide != existing.gameObject)
            {
                socket.SetReadinessGuide(existing.gameObject);
                EditorUtility.SetDirty(socket);
                EditorSceneManager.MarkSceneDirty(socket.gameObject.scene);
            }
            return;
        }

        // Two small beveled diffusers follow the actual tray lips, not an always-on world beacon.
        // Match the casing's +X world / +Z local approach and retain the original socket volume.
        var mat = MustLoad<Material>("Assets/_Project/Art/Atrium/AT_Cyan.mat");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(GuideMeshPath);
        if (!mesh)
        {
            mesh = MakeGuideRails();
            AssetDatabase.CreateAsset(mesh,GuideMeshPath);
        }

        var ready = new GameObject(GuideName);
        ready.SetActive(false);
        ready.transform.SetParent(socket.transform,false);
        var strips = new GameObject("Twin inlaid diffusers",typeof(MeshFilter),typeof(MeshRenderer));
        strips.transform.SetParent(ready.transform,false);
        strips.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = strips.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        var local = new GameObject("Task spill / cradle only",typeof(Light));
        local.transform.SetParent(ready.transform,false);
        local.transform.localPosition = new Vector3(0f,.39f,.12f);
        local.transform.localRotation = Quaternion.LookRotation(new Vector3(0f,-.37f,-.12f),Vector3.back);
        var lamp = local.GetComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.color = new Color(.26f,.92f,.86f);
        lamp.intensity = .72f;
        lamp.range = .84f;
        lamp.spotAngle = 78f;
        lamp.innerSpotAngle = 48f;
        lamp.shadows = LightShadows.None;

        socket.SetReadinessGuide(ready);
        EditorUtility.SetDirty(socket);
        EditorSceneManager.MarkSceneDirty(socket.gameObject.scene);
    }

    private static Mesh MakeGuideRails()
    {
        var vertices = new System.Collections.Generic.List<Vector3>(64);
        var faces = new System.Collections.Generic.List<int>(360);
        var x = new[] { -.177f,.177f,.185f,.185f,.177f,-.177f,-.185f,-.185f };
        var z = new[] { -.008f,-.008f,-.004f,.004f,.008f,.008f,.004f,-.004f };
        var y = new[] { .026f,.0275f,.033f,.0345f };
        foreach (float bank in new[]{-.146f,.146f})
        {
            int b = vertices.Count;
            for (int ring=0;ring<4;ring++)
            for (int i=0;i<8;i++)
            {
                float inset = ring==0||ring==3?.0015f:0f;
                vertices.Add(new Vector3(x[i]-Mathf.Sign(x[i])*inset,y[ring],bank+z[i]-Mathf.Sign(z[i])*inset));
            }
            for (int ring=0;ring<3;ring++)
            for (int i=0;i<8;i++)
            {
                int n=(i+1)%8, k=b+ring*8;
                faces.Add(k+i);faces.Add(k+i+8);faces.Add(k+n+8);
                faces.Add(k+i);faces.Add(k+n+8);faces.Add(k+n);
            }
            for (int i=1;i<7;i++)
            {
                faces.Add(b);faces.Add(b+i);faces.Add(b+i+1);
                faces.Add(b+24);faces.Add(b+24+i+1);faces.Add(b+24+i);
            }
        }
        var mesh = new Mesh {name="EN07 Twin Cassette Dock Diffusers"};
        mesh.SetVertices(vertices);
        mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void Validate(Scene scene,TextWriter report)
    {
        var roots=scene.GetRootGameObjects();
        var root=roots.Single(r=>r.name==EpisodeRoot);
        var arc=roots.Single(r=>r.name=="LEVEL OVERHAUL / Wet entrance");
        var ep=root.GetComponent<TowerEpisode>();
        if (!root.GetComponent<EntrySortingEpisode>() || !ep || !ep.IsConfigured || !arc)
            throw new InvalidDataException("First floor is missing the episode, checkpoint or rain.");
        if(root.GetComponentsInChildren<EntryCassetteSocket>(true).Length!=1 ||
           root.GetComponentsInChildren<XRGrabInteractable>(true).Length!=1)
            throw new InvalidDataException("Expected one real cassette and one accepting scanner.");
        report.WriteLine($"Entry episode wired; checkpoint active={ep.IsConfigured}; base roster={One<LevelManager>(roots).enemies.Count(e=>e)}; rain root retained.");
    }

    private sealed class Survey
    {
        readonly PhysicsScene physics;
        readonly NavMeshQueryFilter filter;
        readonly Vector3 origin;
        readonly NavMeshPath path = new();
        public Survey(Scene scene,NavMeshQueryFilter filter,Vector3 origin)
        { this.physics=scene.GetPhysicsScene();this.filter=filter;this.origin=origin; }
        bool IsPath(Vector3 p) => NavMesh.CalculatePath(origin,p,filter,path) && path.status==NavMeshPathStatus.PathComplete;
        public void RequireReach(Vector3 hand,string name)
        {
            Vector3 foot = hand-Vector3.up;
            for(int i=0;i<16;++i)
            {
                float angle=i*Mathf.PI/8f;
                Vector3 p=foot+new Vector3(Mathf.Cos(angle),0f,Mathf.Sin(angle))*.65f;
                if(!NavMesh.SamplePosition(p,out var nav,.80f,filter) || Mathf.Abs(nav.position.y-foot.y)>.75f ||
                   (hand-(nav.position+Vector3.up*.98f)).sqrMagnitude>1.3f || !IsPath(nav.position))continue;
                // Check the approach and actual reach ray, not just the triangle nearest the controls.
                var eye=nav.position+Vector3.up*1.32f;
                var d=hand-eye;
                if(!physics.Raycast(eye,d.normalized,Mathf.Max(0f,d.magnitude-.1f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    return;
            }
            throw new InvalidDataException($"No clear, reachable hand approach for {name} at {hand:F3}.");
        }
        public Vector3 Find(Vector3 around,string name,float radius,int rings,Func<Vector3,bool> allowed)
        {
            var overlap=new Collider[1];
            for(int k=0;k<=rings;k++)for(int i=0;i<(k==0?1:24);i++)
            {
                var angle=i*Mathf.PI/12f;
                var s=around+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*k*.38f;
                if(!physics.Raycast(s+Vector3.up*.65f,Vector3.down,out var h,1.22f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                   h.normal.y<.85f || !allowed(h.point))continue;
                if(!NavMesh.SamplePosition(h.point,out var nav,.67f,filter) || Mathf.Abs(nav.position.y-h.point.y)>.24f ||
                   !IsPath(nav.position))continue;
                var p=h.point;
                if(physics.OverlapCapsule(p+Vector3.up*(radius+.08f),p+Vector3.up*1.46f,radius,overlap,
                       Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)!=0)continue;
                return p;
            }
            throw new InvalidDataException($"No safe reachable placement for {name}, anchor {around:F3}.");
        }
    }
}
