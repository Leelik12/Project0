using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

/// <summary>Fit transfer objectives around the existing gallery, service pocket and lift. Does not open or save scenes.</summary>
public static class ZeroAtriumEpisodeBuild
{
    public const string Stage = "EPISODE / Atrium Transfer";
    private const string ScenePath = "Assets/_Project/Scenes/Atrium.unity";
    private const string Art = "Assets/_Project/Art/LevelOverhaul/Atrium/";
    private const string Shared = "Assets/_Project/Art/Atrium/";
    private static readonly Vector3 Arrival = new(0, 3f, -2.35f);
    private static readonly Vector3 Fork = new(0, 3f, -.62f);
    private static readonly Vector3 UpperFloor = new(-8.98f, 3f, 17.92f);
    private static readonly Vector3 ReserveFloor = new(8.97f, 0f, 16.37f);
    private static readonly Vector3 BoardFloor = new(2.56f, 3f, 24.79f);
    private static readonly Vector3 Lift = new(0, 3f, 27.1f);

    public static void Apply(Scene scene) => Apply(scene, null);

    public static void Apply(Scene scene, TextWriter report)
    {
        if (!scene.isLoaded || scene.path != ScenePath)
            throw new InvalidOperationException("The authored Atrium scene must be loaded.");
        var prior = scene.GetRootGameObjects().SingleOrDefault(g => g.name == Stage);
        if (prior)
        {
            ZeroAtriumRoutesAndArrival.Apply(scene, prior, report);
            Validate(scene, prior, report);
            return;
        }

        var surface = Find<NavMeshSurface>(scene).Single();
        if (!surface.navMeshData) throw new InvalidOperationException("Missing pre-baked Atrium navigation.");
        surface.AddData(); // Register the shipped bake; never rebuild or modify it.
        var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        var upper = Floor(UpperFloor, filter);
        var lower = Floor(ReserveFloor, filter);
        var board = Floor(BoardFloor, filter);
        var fork = Floor(Fork, filter);

        var panelMat = AssetDatabase.LoadAssetAtPath<Material>(Shared + "Q7_Rubber.mat");
        var alloy = AssetDatabase.LoadAssetAtPath<Material>(Shared + "Q7_BrushedAlloy.mat");
        var signalMat = AssetDatabase.LoadAssetAtPath<Material>(Shared + "AT_Cyan.mat");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Resources/Fonts/TechnoDeath UI SDF.asset");
        if (!panelMat || !alloy || !signalMat || !font)
            throw new InvalidOperationException("Atrium transfer requires the authored URP/Atrium and game lettering assets.");
        var manager = Find<LevelManager>(scene).Single();
        var xrManager = Find<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>(scene)
            .FirstOrDefault(x => x.isActiveAndEnabled);
        if (!xrManager) throw new InvalidOperationException("Missing in-scene XR interaction manager.");

        var root = new GameObject(Stage);
        SceneManager.MoveGameObjectToScene(root, scene);
        try
        {
            var upperModelAt = new Vector3(-10.272f, 3.83f, 17.92f);
            var priorMap = Find<MeshRenderer>(scene).FirstOrDefault(
                r => r.name.StartsWith("A7_InterchangeMap", StringComparison.Ordinal) &&
                Vector3.Distance(r.bounds.center, upperModelAt + new Vector3(.055f, .52f, 0)) < .65f);
            if (!priorMap) Model(root.transform, "A7_InterchangeMap", upperModelAt, 90);

            var lowerMountAt = new Vector3(10.145f, .815f, 16.37f);
            Model(root.transform, "A7_FeedChangeover", lowerMountAt, -90);
            Model(root.transform, "A7_PassOptic", new Vector3(2.56f, 3.005f, 25.56f), 180);

            var upperStation = Station("A / Gallery", upper, new Vector3(-10.132f, 4.355f, 17.92f),
                Vector3.right, new Vector3(-10.098f, 3.716f, 17.92f), .89f,
                new Vector3(.91f, .39f, .035f), "GALLERY / TRANSFER\nSCAN DEPARTURE WINDOW");
            var lowerStation = Station("B / D9 service", lower, new Vector3(9.849f, 1.382f, 16.37f),
                Vector3.left, new Vector3(10.029f, 1.802f, 16.37f), .73f,
                new Vector3(.46f, .27f, .052f), "D9 / RESERVE FEED\nTHROW THE SWITCH");
            var boardStation = Station("C / North boarding", board, new Vector3(2.56f, 4.273f, 25.345f),
                Vector3.back, new Vector3(2.56f, 4.728f, 25.698f), .76f,
                new Vector3(.31f, .32f, .048f), "NORTH TRANSFER\nOPEN EITHER ROUTE FIRST");

            // One small visible handle between the static twin mechanisms; the imported scanned enclosure stays untouched.
            var lever = Node(lowerStation.input.transform.parent, "D9 / selector throw pivot",
                new Vector3(9.900f, 1.295f, 16.37f), Quaternion.LookRotation(Vector3.left));
            Surface(lever, "Selector arm", new Vector3(0, .058f, .017f), new Vector3(.025f, .148f, .028f), alloy);
            Surface(lever, "Insulated grip", new Vector3(0, .128f, .022f), new Vector3(.062f, .031f, .038f), panelMat);
            lowerStation.lever = lever;

            // Add no ambient wash; this lamp is normally dead and only throws light on the live D9 switch.
            var lampAnchor = Node(root.transform, "D9 / auxiliary circuit lamp",
                new Vector3(9.42f, 2.22f, 16.44f), Quaternion.LookRotation(new Vector3(.49f, -.84f, -.07f)));
            var reserveLamp = lampAnchor.gameObject.AddComponent<Light>();
            reserveLamp.type = LightType.Spot;
            reserveLamp.range = 1.6f;
            reserveLamp.intensity = 2.35f;
            reserveLamp.color = new Color(1f, .72f, .42f);
            reserveLamp.spotAngle = 52f;
            reserveLamp.innerSpotAngle = 32f;
            reserveLamp.shadows = LightShadows.None;
            reserveLamp.enabled = false;

            var checkpoint = Node(root.transform, "Route split / entry landing", fork, Quaternion.identity);
            var gate = root.AddComponent<TowerEpisode>();
            gate.Configure("Выберите маршрут: окно отправления в галерее или резервное питание D9", checkpoint);
            var transfer = root.AddComponent<AtriumTransfer>();
            if (!transfer.Bind(gate, upperStation, lowerStation, boardStation, reserveLamp))
                throw new InvalidOperationException("Atrium state machine refused station bindings.");
            if (!gate.IsConfigured || manager.gameObject.scene != gate.gameObject.scene)
                throw new InvalidOperationException("The campaign cannot discover the Atrium transfer episode.");
            ZeroAtriumRoutesAndArrival.Apply(scene, root, report);
            Validate(scene, root, report);
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }

        AtriumTransfer.Station Station(string key, Vector3 walk, Vector3 touch, Vector3 facing,
            Vector3 labelCenter, float labelWidth, Vector3 hitSize, string initial)
        {
            var mount = Node(root.transform, key, touch, Quaternion.LookRotation(facing));
            var pose = Node(mount, "Walk-up / baked floor", walk, Quaternion.identity);
            var hit = Node(mount, "Interact / " + key, touch, mount.rotation);
            // The straight-hand rays in Atrium ignore triggers. This finger pad is a thin
            // solid UI collider on a wall/housing, outside all feet and walkthrough probes.
            hit.gameObject.layer = LayerMask.NameToLayer("UI");
            var collider = hit.gameObject.AddComponent<BoxCollider>();
            collider.size = hitSize;
            var input = hit.gameObject.AddComponent<XRSimpleInteractable>();
            input.interactionManager = xrManager;
            input.interactionLayers = 1; // default direct/poke and line interactor layer
            if (!input.colliders.Contains(collider)) input.colliders.Add(collider);

            var plate = Node(mount, "Recessed status plate", labelCenter, mount.rotation);
            Surface(plate, "Bezel", Vector3.zero, new Vector3(labelWidth, .182f, .029f), alloy);
            Surface(plate, "Readout", new Vector3(0, 0, .019f), new Vector3(labelWidth - .027f, .153f, .014f), panelMat);
            var visor = Surface(plate, "Status optic", new Vector3(0, -.081f, .023f),
                new Vector3(labelWidth * .72f, .010f, .010f), signalMat);
            var label = new GameObject("Local lettering", typeof(RectTransform), typeof(TextMeshPro));
            label.transform.SetParent(plate, false);
            label.transform.SetLocalPositionAndRotation(new Vector3(0, .006f, .030f), Quaternion.Euler(0, 180f, 0));
            var tmp = label.GetComponent<TextMeshPro>();
            tmp.font = font;
            tmp.fontSize = .24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(labelWidth - .034f, .151f);
            tmp.raycastTarget = false;
            tmp.text = initial;
            return new AtriumTransfer.Station(input, pose, tmp, visor);
        }
    }

    private static void Validate(Scene scene, GameObject root, TextWriter report)
    {
        var gate = root.GetComponent<TowerEpisode>();
        if (!gate || !gate.IsConfigured || !root.GetComponent<AtriumTransfer>() ||
            Find<TowerEpisode>(scene).Count(x => x.isActiveAndEnabled) != 1)
            throw new InvalidOperationException("Expected one discoverable Atrium transfer gate.");
        var surface = Find<NavMeshSurface>(scene).Single();
        var elevator = Find<ElevatorController>(scene).Single();
        if (elevator.transform.IsChildOf(root.transform) || surface.transform.IsChildOf(root.transform))
            throw new InvalidOperationException("Original lift and baked navigation must stay independent.");
        if (!surface.navMeshData) throw new InvalidOperationException("Existing Atrium navigation was removed.");
        surface.AddData();
        var f = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        // Literal hierarchy names contain '/'; use direct child names instead of Transform.Find path syntax.
        Transform StationRoot(string name) => root.transform.Cast<Transform>().Single(x => x.name == name);
        Transform Walk(Transform station) => station.Cast<Transform>().Single(x => x.name.StartsWith("Walk-up"));
        var a = StationRoot("A / Gallery");
        var b = StationRoot("B / D9 service");
        var c = StationRoot("C / North boarding");
        var pA = Walk(a).position;
        var pB = Walk(b).position;
        var pC = Walk(c).position;

        Physics.SyncTransforms();
        int clearMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Enemy", "UI");
        var rays = Find<XRRayInteractor>(scene).Where(x => (x.raycastMask.value & LayerMask.GetMask("UI")) != 0 && x.lineType == XRRayInteractor.LineType.StraightLine);
        if (!rays.Any(ray => (ray.interactionLayers.value & 1) != 0))
            throw new InvalidOperationException("No authored hand ray can reach the transfer's Default interaction / UI ray layer.");
        foreach (var station in new[] { a, b, c })
        {
            var walk = Walk(station).position;
            var hits = station.GetComponentsInChildren<Collider>(true);
            if (hits.Length != 1 || hits[0].isTrigger || hits[0].gameObject.layer != LayerMask.NameToLayer("UI"))
                throw new InvalidOperationException("Expected a single ray-visible UI pad at " + station.name);
            if (!AtriumTransfer.WithinAccess(walk, walk) ||
                Physics.CheckCapsule(walk + Vector3.up * .32f, walk + Vector3.up * 1.45f, .27f, clearMask, QueryTriggerInteraction.Ignore))
                throw new InvalidOperationException("Walk-up overlaps scene blocking: " + station.name);
            var target = hits[0].bounds.center;
            var eye = walk + Vector3.up * 1.47f;
            if (Physics.Linecast(eye, target, clearMask, QueryTriggerInteraction.Ignore) ||
                !hits[0].Raycast(new Ray(eye, (target - eye).normalized), out _, Vector3.Distance(eye, target) + .01f))
                throw new InvalidOperationException("No clear eye-to-switch line at " + station.name);
            report?.WriteLine($"ATRIUM PAD {station.name} / floor={walk:F2} / collider={target:F2}");
        }

        var upperMetres = Measure(f, Arrival, new Vector3(-7f, 3f, -.48f), new Vector3(-6.9f, 3f, 10.1f),
            pA, new Vector3(-6.9f, 3f, 23.2f), pC, new Vector3(0, 3f, 25f), Lift);
        var lowerMetres = Measure(f, Arrival, new Vector3(0, 1.5f, 4.5f), new Vector3(.75f, 0, 11.5f),
            new Vector3(3.1f, 0, 14.46f), pB, new Vector3(3.10f, 1.50f, 19.5f), pC,
            new Vector3(0, 3f, 25f), Lift);
        if (Mathf.Abs(pA.y - pB.y) < 2.5f || Vector3.Distance(pA, pB) < 12f)
            throw new InvalidOperationException("Upper and lower actions stopped occupying separate routes.");
        report?.WriteLine($"ATRIUM PATHS upper={upperMetres:F1}m lower={lowerMetres:F1}m; pre-baked, shared north terminal and original lift");
        Debug.Log($"ZERO_ATRIUM_EPISODE upper={upperMetres:F1}m lower={lowerMetres:F1}m");
    }

    private static Vector3 Floor(Vector3 p, NavMeshQueryFilter filter)
    {
        if (!NavMesh.SamplePosition(p, out var h, .60f, filter) || Mathf.Abs(p.y - h.position.y) > .43f)
            throw new InvalidOperationException("No same-floor baked NavMesh near " + p.ToString("F2"));
        return h.position;
    }

    private static float Measure(NavMeshQueryFilter filter, params Vector3[] via)
    {
        var path = new NavMeshPath();
        float length = 0;
        var start = Floor(via[0], filter);
        foreach (var p in via.Skip(1))
        {
            var end = Floor(p, filter);
            if (!NavMesh.CalculatePath(start, end, filter, path) || path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Broken baked path from " + start.ToString("F2") + " to " + end.ToString("F2"));
            var corners = path.corners;
            for (int i = 1; i < corners.Length; ++i) length += Vector3.Distance(corners[i - 1], corners[i]);
            start = end;
        }
        return length;
    }

    private static T[] Find<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

    private static Transform Node(Transform parent, string name, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        return go.transform;
    }

    private static void Model(Transform parent, string model, Vector3 position, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model + ".fbx");
        if (!prefab) throw new InvalidOperationException("Missing authored transfer FBX: " + model);
        var mount = Node(parent, model + " / Mount", position, Quaternion.Euler(0, yaw, 0));
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mount);
        if (!go || go.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("Unexpected prefab collider: " + model);
        var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0 || renderers.Any(r => r.sharedMaterials.Length == 0 ||
            r.sharedMaterials.Any(m => !m || !m.shader || !m.shader.name.StartsWith("Universal Render Pipeline/"))))
            throw new InvalidOperationException("Invalid URP binding: " + model);
    }

    private static Renderer Surface(Transform parent, string name, Vector3 p, Vector3 s, Material m)
    {
        // Rectangular insets and indicator trim only. Full focal props are the modeled FBXs above.
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = p;
        obj.transform.localScale = s;
        var view = obj.GetComponent<MeshRenderer>();
        view.sharedMaterial = m;
        view.shadowCastingMode = ShadowCastingMode.Off;
        return view;
    }
}