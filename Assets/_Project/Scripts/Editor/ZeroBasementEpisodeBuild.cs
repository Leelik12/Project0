using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

/// Composes the new authoring block, not a scene-opening menu. The coordinated campaign pass saves.
public static class ZeroBasementEpisodeBuild
{
    private const string RootName = "07 - Lift Feed Overhaul";
    private const string Art = "Assets/_Project/Art/LevelOverhaul/Basement/";
    private const string Enemies = "Assets/_Project/Prefabs/Enemies/";
    private static readonly Color Cold = new(.38f, .93f, 1f);
    private static readonly Color Warm = new(1f, .72f, .36f);

    public static void Apply(Scene scene)
    {
        if (!scene.isLoaded || scene.name != "Basement")
            throw new InvalidOperationException("The Basement scene must already be loaded.");
        var route = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BasementRouteChoice>(true)).Single();
        if (route.manager == null || route.serviceStash == null || route.serverThreshold == null || route.serviceThreshold == null)
            throw new InvalidOperationException("Existing Basement route and cache must be intact.");
        PolishLegacyWorldSigns(route.transform);
        var already = route.transform.Find(RootName);
        if (already != null)
        {
            if (already.GetComponent<BasementEpisode>() == null || already.GetComponent<TowerEpisode>() == null)
                throw new InvalidOperationException("Basement episode group exists without runtime binding.");
            ZeroBasementFinishPass.Apply(scene, route, already.GetComponent<BasementEpisode>());
            return;
        }
        var authored = Child(route.transform, RootName, Vector3.zero);
        try
        {
            var server = Child(authored, "A - NETWORK / LIFT FEED", Vector3.zero);
            var service = Child(authored, "B - SERVICE / COOLANT RETURN", Vector3.zero);
            var fork = Child(authored, "Branch indicator", new Vector3(0f,1.1f,6.1f));
            var net = Station(server, "01 - Cross-feed cabinet", "B05_IsolationBoard", "DisconnectHandle",
                new Vector3(-2.10f,0f,14.33f), Vector3.left, .86f, .64f,
                "NETWORK / LIFT FEED", Cold, "Ready");
            var valve = Station(service, "01 - Isolate coolant", "B10_ValveManifold", "ReturnValveWheel",
                new Vector3(3.79f,.46f,10.48f), Vector3.back, 1f, .51f,
                "COOLANT RETURN / LEAK", Warm, "Select");
            var repair = Station(service, "02 - Route service power", "B05_IsolationBoard", "DisconnectHandle",
                new Vector3(5.58f,0f,15.43f), Vector3.forward, .88f, .64f,
                "REPAIR FEED / ISOLATE LEAK", Warm, "Ready");

            var coolantSound = valve.control.gameObject.AddComponent<AudioSource>();
            ConfigureAudio(coolantSound, "Vent", .18f);
            coolantSound.loop = true;
            coolantSound.maxDistance = 5f;

            BuildChevron(service, "Valve below service partition", new Vector3(3.79f, 2.15f, 10.505f), Vector3.back, "01 / COOLANT RETURN", Warm, .39f);
            BuildChevron(service, "Feed after switchback", new Vector3(5.67f, 2.15f, 15.373f), Vector3.forward, "02 / REPAIR FEED", Warm, .39f);
            BuildChevron(server, "Crossfeed at optical tap", new Vector3(-2.26f, 2.38f, 14.33f), Vector3.left, "01 / LIFT FEED", Cold, .39f);
            var coldGate = Gate(server, "Network bulkhead", -3.735f, Cold);
            var warmGate = Gate(service, "Service bulkhead", 3.735f, Warm);

            var existing = route.manager.enemies.Select(unit => unit.GetComponentInChildren<EnemyStateManager>(true).transform.position).ToArray();
            var cold = new[] {
                Support(server, "Network operator", "EnemyWithPistol2", new(-5.65f,0f,22.0f), new(-4.86f,0f,21.82f), coldGate, existing),
                Support(server, "Network intercept", "EnemyWithRifle1", new(-.98f,0f,22.17f), new(-1.22f,0f,21.42f), coldGate, existing)
            };
            var warm = new[] {
                Support(service, "Workshop enforcer", "EnemyShield", new(5.67f,0f,22.02f), new(5.38f,0f,21.74f), warmGate, existing),
                Support(service, "Workshop runner", "EnemyWithMeeleWeapon1", new(.95f,0f,21.75f), new(1.33f,0f,20.87f), warmGate, existing)
            };

            VerifyStation(route.transform, net, new(-3.65f,0f,8.35f), "network feed");
            VerifyStation(route.transform, valve, new(3.75f,0f,8.35f), "coolant valve");
            VerifyStation(route.transform, repair, new(2.15f,0f,16.05f), "repair feed");
            VerifyPassage(route.transform, coldGate, new(-3.73f,0f,18.18f));
            VerifyPassage(route.transform, warmGate, new(4.35f,0f,18.46f));
            var episode = authored.gameObject.AddComponent<TowerEpisode>();
            var logic = authored.gameObject.AddComponent<BasementEpisode>();
            logic.Configure(episode, route, fork, net, valve, repair, coldGate, warmGate, cold, warm, coolantSound);
            ZeroBasementFinishPass.Apply(scene, route, logic);
            Debug.Log($"BASEMENT_EPISODE_READY controls=3 gates=2 selectableSupport=2+2 {net.checkpoint.position:F2} {valve.checkpoint.position:F2} {repair.checkpoint.position:F2}");
        }
        catch
        {
            Object.DestroyImmediate(authored.gameObject);
            throw;
        }
    }

    // One-time migration for already-built scenes. Only author-owned 3D placards under the route root.
    private static void PolishLegacyWorldSigns(Transform routeRoot)
    {
        foreach (var sign in routeRoot.GetComponentsInChildren<TextMeshPro>(true))
        {
            string key = sign.text?.Replace("  ", " ").Trim();
            string replacement = key switch
            {
                "ЛИФТ / ВПЕРЁД" => "LIFT  /  AHEAD",
                "ТАЙНИК" => "STASH",
                "02 ТЕХПРОХОД" => "02 SERVICE",
                "СМЕНА / СОБЕРИСЬ" => "SHIFT / REPORT",
                "ПАЙКА / ПАМЯТЬ" => "REWORK / MEMORY",
                "ОБЩИЙ ЛИФТ" => "MAIN LIFT",
                "ОБМЕН ЗАРЯДА" => "BATTERY SWAP",
                "ДЛИННЕЕ / ТАЙНИК" => "LONG / CACHE",
                "ТОЛЬКО НАЛИЧНЫЕ" => "CASH ONLY",
                "ЖИЛОЙ МОДУЛЬ" => "CREW BUNKS",
                "01 СЕРВЕРНАЯ" => "01 NETWORK",
                "КОРОТКИЙ ПУТЬ" => "SHORT ROUTE",
                "ВЫХОД" => "EXIT",
                "ПОДВАЛ" => "BASEMENT",
                "ДВА ПУТИ" => "TWO ROUTES",
                "КОРПСЕТЬ / ВРЕЗКА" => "CORPNET / TAP",
                _ => null
            };
            if (replacement == null) continue;
            sign.text = replacement;
            EditorUtility.SetDirty(sign);
        }
    }

    private static BasementEpisode.Station Station(Transform parent, string name, string model, string marker,
        Vector3 pos, Vector3 front, float scale, float leverY, string message, Color color, string clip)
    {
        var root = Child(parent, name, pos);
        root.localRotation = Quaternion.LookRotation(-front);
        var visual = InstantiateAsset(Art + model + ".fbx", root);
        visual.localScale = Vector3.one * scale;
        var lever = FindPart(visual, marker);
        AimArt(root, visual, lever, front);
        var checkpoint = Child(root, "Player approach", new Vector3(0,.034f-pos.y,-1.03f));
        // XRI ray and direct sphere cast ignore triggers on this rig. Use a compact non-trigger
        // target constrained to the fitted face, completely outside the playable central path.
        var button = Child(root, "XR control / select", new Vector3(0,leverY * scale,-.39f * scale));
        var touch = button.gameObject.AddComponent<BoxCollider>();
        touch.size = marker == "ReturnValveWheel" ? new Vector3(.33f,.34f,.18f) : new Vector3(.33f,.33f,.19f);
        var inter = button.gameObject.AddComponent<XRSimpleInteractable>();
        if (!inter.colliders.Contains(touch)) inter.colliders.Add(touch);
        var status = BuildChevron(root, "Live controller status", new Vector3(0, .94f*scale + (marker == "ReturnValveWheel" ? .04f : .52f), -.355f*scale),
            Vector3.back, message, color, .36f);
        var audio = button.gameObject.AddComponent<AudioSource>();
        ConfigureAudio(audio, clip, .53f);
        return new BasementEpisode.Station { control = inter, checkpoint = checkpoint, lever = lever, status = status, actionAudio = audio };
    }

    private static BasementEpisode.Gate Gate(Transform parent, string name, float x, Color color)
    {
        var gate = Child(parent, name, new Vector3(x,0f,19f));
        var art = InstantiateAsset(Art+"B12_ServiceGate.fbx",gate);
        art.localScale = new Vector3(2.05f,1.47f,1f);
        AimArt(gate, art, FindPart(art,"StatusLatch"), Vector3.back);
        var first = FindPart(art,"PortLeaf"); var second = FindPart(art,"StarboardLeaf");
        if (gate.InverseTransformPoint(first.position).x > gate.InverseTransformPoint(second.position).x)
            (first,second) = (second,first);
        var slab = Child(gate, "Dynamic gate collision", new Vector3(0,1.47f,0));
        int obstacleLayer = LayerMask.NameToLayer("Obstacle");
        if (obstacleLayer < 0) throw new InvalidOperationException("Obstacle layer missing.");
        slab.gameObject.layer = obstacleLayer;
        var collider = slab.gameObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(3.27f,2.95f,.30f);
        var obstacle = slab.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = collider.size;
        obstacle.carving = true;
        // A scheduled door may not alter the asset bake. Awake makes it solid for campaign only.
        collider.enabled = false; obstacle.enabled = false;
        var status = BuildChevron(gate, "Live shutter status", new Vector3(0,2.68f,-.21f),
            Vector3.back, "LIFT FEED OFFLINE", color, .54f);
        return new BasementEpisode.Gate { anchor=gate, blocker=collider, obstacle=obstacle,
            leftLeaf=first, rightLeaf=second, status=status };
    }

    private static BasementEpisode.Support Support(Transform root, string name, string file, Vector3 at, Vector3 wander,
        BasementEpisode.Gate gate, Vector3[] existing)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Enemies+file+".prefab");
        if (!prefab || !prefab.GetComponentInChildren<EnemyStateManager>(true) || !prefab.GetComponentInChildren<EnemyHealth>(true))
            throw new InvalidOperationException("Invalid Basement support " + file);
        var slot = Child(root,name+" deployment",at);
        var roam = Child(root,name+" patrol",wander);
        Vector3 approach = gate.anchor.position + gate.anchor.forward * .9f;
        slot.position = Project(slot.position, .55f, name);
        roam.position = Project(roam.position, .60f, name + " patrol");
        if (root.InverseTransformPoint(slot.position).z < 19.45f || existing.Any(p => Vector3.Distance(p,slot.position) < 1f))
            throw new InvalidOperationException("Support slot too near an original enemy or wrong side of shutter: " + name);
        CompletePath(slot.position, Project(approach,.78f,name+" portal"), name+" to portal");
        CompletePath(slot.position, roam.position, name+" patrol");
        Vector3 aim = gate.anchor.position - slot.position; aim.y=0f;
        slot.rotation = Quaternion.LookRotation(aim);
        return new BasementEpisode.Support { prefab=prefab, deployment=slot, patrol=roam };
    }

    private static void VerifyStation(Transform root, BasementEpisode.Station station, Vector3 playerLocal, string name)
    {
        var expected = station.checkpoint.position;
        station.checkpoint.position = Project(expected,.60f,name+" approach");
        CompletePath(Project(root.TransformPoint(playerLocal),.8f,name+" previous node"), station.checkpoint.position, name);
        float distance = Vector3.Distance(station.checkpoint.position + Vector3.up*.90f, station.control.transform.position);
        if (distance > 1.65f || distance < .22f)
            throw new InvalidOperationException($"Basement control unreachable from projected approach ({distance:F2}m): {name}");
    }

    private static void VerifyPassage(Transform root, BasementEpisode.Gate gate, Vector3 playerLocal)
    {
        Vector3 a = Project(root.TransformPoint(playerLocal), .7f, gate.anchor.name + " entry");
        Vector3 b = Project(gate.anchor.position + gate.anchor.forward * .90f,.8f,gate.anchor.name + " exit");
        CompletePath(a,b,gate.anchor.name);
    }

    private static Vector3 Project(Vector3 source, float distance, string label)
    {
        if (!NavMesh.SamplePosition(source, out var hit, distance, NavMesh.AllAreas) || Mathf.Abs(hit.position.y-source.y) > .3f)
            throw new InvalidOperationException("No Basement NavMesh anchor for " + label + " @ " + source);
        return hit.position;
    }

    private static void CompletePath(Vector3 a, Vector3 b, string name)
    {
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) || path.status != NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException($"Basement NavMesh could not connect {name}: {a} -> {b}");
    }

    private static Transform InstantiateAsset(string path, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) throw new InvalidOperationException("Basement asset not yet imported: " + path);
        var instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
        instance.localPosition=Vector3.zero;
        instance.localRotation=Quaternion.identity;
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
        return instance;
    }

    private static Transform FindPart(Transform instance,string part)
    {
        return instance.GetComponentsInChildren<Transform>(true).Single(t=>t.name.EndsWith(part,StringComparison.Ordinal));
    }

    private static void AimArt(Transform anchor, Transform visual, Transform part, Vector3 parentFront)
    {
        var axis = Vector3.ProjectOnPlane(part.position-visual.position,anchor.up);
        var desired = anchor.parent.TransformDirection(parentFront);
        if (axis.sqrMagnitude < .0001f) throw new InvalidOperationException("Cannot infer authored model front.");
        // For an off-centre gate latch use its depth only, not the corner's X coordinate.
        if (part.name.EndsWith("StatusLatch",StringComparison.Ordinal))
            axis = Vector3.Project(axis,visual.forward);
        visual.Rotate(anchor.up, Vector3.SignedAngle(axis,desired,anchor.up), Space.World);
    }

    private static TextMeshPro BuildChevron(Transform parent, string name,Vector3 position,Vector3 faces,
        string message,Color color,float size)
    {
        var t = Child(parent,name,position);
        // TMP front is its local -Z.
        t.localRotation = Quaternion.LookRotation(-faces.normalized,Vector3.up);
        var text=t.gameObject.AddComponent<TextMeshPro>();
        var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if (font != null) text.font=font;
        text.alignment=TextAlignmentOptions.Center;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta=new Vector2(3.0f,.19f);
        text.color=color;text.fontSize=size;text.text=message;
        return text;
    }

    private static void ConfigureAudio(AudioSource audio,string resource,float gain)
    {
        audio.playOnAwake=false;
        audio.clip=Resources.Load<AudioClip>("TowerAudio/"+resource);
        audio.spatialBlend=1f;
        audio.minDistance=.5f;audio.maxDistance=9f;audio.volume=gain;
    }

    private static Transform Child(Transform parent,string name,Vector3 p)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
        go.transform.SetParent(parent,false);go.transform.localPosition=p;
        return go.transform;
    }
}
