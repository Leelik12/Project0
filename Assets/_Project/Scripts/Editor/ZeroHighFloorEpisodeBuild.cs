using System;
using System.Collections.Generic;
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

public static class ZeroHighFloorEpisodeBuild
{
    private const string RootName = "F61 / Corporate and service clearance";
    private const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    private const float Y = 708.82f;

    private readonly struct Site
    {
        public readonly Vector3 Base, Towards;
        public Site(Vector3 point, Vector3 towards) { Base = point; Towards = towards; }
    }

    private readonly struct Location
    {
        public readonly Site Site;
        public readonly Vector3 Stance;
        public Location(Site site, Vector3 stance) { Site=site; Stance=stance; }
    }

    private static Site S(float x, float z, float dx, float dz) =>
        new(new Vector3(x, Y, z), new Vector3(dx, 0, dz).normalized);
    private static T InScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).FirstOrDefault();

    public static void Preview()
    {
        Directory.CreateDirectory("Logs/LevelOverhaul");
        using var report = new StreamWriter("Logs/LevelOverhaul/HighFloorEpisodePreview.txt", false) { AutoFlush = true };
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/HighFloor.unity");
        Apply(scene, report);
        report.WriteLine("Preview only. The scene was not saved.");
    }

    /// <summary>Assembly and route audit only. Caller controls opening and saving.</summary>
    public static bool Apply(Scene scene, TextWriter report = null)
    {
        if (!scene.isLoaded || scene.name != "HighFloor")
            throw new ArgumentException("Apply requires the loaded HighFloor scene.", nameof(scene));
        var existing = scene.GetRootGameObjects().FirstOrDefault(r=>r.name==RootName);
        if (existing)
        {
            var gate = existing.GetComponent<TowerEpisode>();
            if (!gate || !gate.IsConfigured || !existing.GetComponent<HighFloorClearance>())
                throw new InvalidOperationException("An incomplete clearance pass exists. Refusing to duplicate or silently replace it.");
            report?.WriteLine("HighFloor: prior clearance episode retained.");
            return ZeroHighFloorConferenceBuild.Apply(scene,report);
        }
        var rig = InScene<PlayerHealth>(scene);
        var exit = InScene<ElevatorController>(scene);
        var surface = InScene<NavMeshSurface>(scene);
        var depot = InScene<WeaponSpawnManager>(scene);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art+"HF12_AccessPedestal.fbx");
        var font = Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if (!rig || !exit || !surface || !surface.navMeshData || !depot || !model || !font)
            throw new InvalidOperationException($"HighFloor dependencies: rig={!!rig} lift={!!exit} baked surface={!!surface} stock={!!depot} kiosk={!!model} font={!!font}");
        var supply = depot.GrenadeSmokePrefab ? depot.GrenadeSmokePrefab : depot.GrenadePrefab;
        if (!supply) throw new InvalidOperationException("No authored service smoke/frag pickup exists.");
        Physics.SyncTransforms();
        var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        bool ownsData = !NavMesh.SamplePosition(rig.transform.position, out _, 1.65f, filter);
        if (ownsData) surface.AddData();
        GameObject root = null;
        try
        {
            var physics = scene.GetPhysicsScene();
            var start = ArrivalOnDeck(rig.transform.position,filter,physics,report);

            // Room2 is downstream of the glass boardroom; station is on the interior surface
            // of the north wall so the player approaches through its existing side door.
            var corporate = Find("Corporate / Room2", new [] {
                S(-113.86f,27.46f,0,-1), S(-115.14f,27.54f,0,-1),
                S(-112.35f,27.21f,-1,0), S(-115.84f,26.86f,1,0)
            }.Concat(WallSide(-117.33f,22.0f,27.6f,1)).Concat(WallSide(-110.74f,22.0f,27.6f,-1))
             .Concat(AlongZ(21.22f,-117.0f,-111.15f,1)).Concat(AlongZ(27.5f,-116.75f,-111.20f,-1))
             // Facility readers can sit in the existing office doorway vestibule without obstructing the door.
             .Concat(WallSide(-118.77f,24.93f,27.36f,-1)).Concat(WallSide(-118.81f,21.6f,23.13f,-1)), start, filter, physics, report);
            // CoolRoom's interior NavMesh is a disconnected island. Bind the staff ledger
            // on the accessible exterior face of its doorway, not behind that island.
            var manifest = Find("Worker / CoolRoom", new [] {
                S(-131.46f,39.37f,1,0), S(-131.46f,36.78f,1,0),
                S(-131.22f,39.95f,1,0), S(-131.13f,37.05f,1,0)
            }.Concat(WallSide(-131.47f,38.94f,40.20f,1)).Concat(WallSide(-131.30f,33.70f,37.06f,1))
             .Concat(AlongZ(40.28f,-131.22f,-128.10f,-1)).Concat(WallSide(-130.87f,34.46f,37.05f,1)), start, filter, physics, report);
            // Power relay sits on the existing west return along the blue service circuit.
            // These are adjacent to serialized Floor Tile 03 and to the outer west wall.
            var service = Find("Worker / service return", new [] {
                S(-139.39f,26.15f,1,0), S(-139.41f,23.86f,1,0),
                S(-139.32f,24.49f,1,0), S(-138.85f,21.13f,1,0)
            }.Concat(WallSide(-139.23f,20.0f,27.5f,1)).Concat(WallSide(-138.91f,21.0f,24.48f,1)), manifest.Stance, filter, physics, report);
            var exitBounds = exit.GetComponent<Collider>();
            var elevator = exitBounds ? exitBounds.bounds.center : exit.transform.position;
            var dispatch = Find("Shared / existing dispatch", new [] {
                S(-110.96f,17.82f,-1,0), S(-111.14f,16.0f,-1,0),
                S(-112.84f,15.10f,0,1), S(-111.19f,15.06f,-1,0),
                S(-112.99f,16.02f,0,1), S(-111.46f,17.66f,-1,0)
            }.Concat(WallSide(-111.0f,14.95f,17.94f,-1)).Concat(AlongZ(15.05f,-113.45f,-111.19f,1)), corporate.Stance, filter, physics, report);

            float toCorporate = PathLength(start, corporate.Stance, filter);
            float toManifest = PathLength(start, manifest.Stance, filter);
            float serviceLength = PathLength(manifest.Stance, service.Stance, filter);
            float officeMerge = PathLength(corporate.Stance, dispatch.Stance, filter);
            float workerMerge = PathLength(service.Stance, dispatch.Stance, filter);
            // Never place the mandatory control inside the closed cabin. Verify the existing approach
            // on its east face where Corridor Doors are already controlled by LevelCleared.
            float eastEdge=exitBounds ? exitBounds.bounds.max.x : exit.transform.position.x;
            var threshold=new Vector3(eastEdge+.37f,dispatch.Stance.y,elevator.z);
            if (dispatch.Site.Base.x < eastEdge+.2f || dispatch.Stance.x < eastEdge+.13f ||
                !NavMesh.SamplePosition(threshold,out var doorPoint,1.3f,filter) || doorPoint.position.x < eastEdge-.12f ||
                Flat(doorPoint.position-threshold).sqrMagnitude > 1.2f*1.2f ||
                Flat(threshold-dispatch.Stance).sqrMagnitude > 4f*4f)
                throw new InvalidOperationException($"No exterior lift threshold beside dispatch; lift was {elevator:F2}.");
            float finalAccess = PathLength(dispatch.Stance, doorPoint.position, filter);
            if (Flat(corporate.Stance-manifest.Stance).sqrMagnitude < 9f || serviceLength < 3f)
                throw new InvalidOperationException("The corporate and staff affordances collapsed into the same local stop.");

            // Buy nothing: staff clearance has a physical stock reward. Place it beside
            // the verified stance on the walkable deck, never inside legacy cabinetry.
            var side=Vector3.Cross(Vector3.up,service.Site.Towards);
            Vector3? stockPosition=null;
            foreach(var off in new [] {side*.38f,-side*.38f,service.Site.Towards*.5f,Vector3.zero})
            {
                var candidate=service.Stance+off;
                if(!physics.Raycast(candidate+Vector3.up*.29f,Vector3.down,out var support,.52f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || support.normal.y<.85f) continue;
                candidate=support.point+Vector3.up*.12f;
                if(Clear(physics,candidate,.24f,.13f)) {stockPosition=candidate;break;}
            }
            if(!stockPosition.HasValue) report?.WriteLine("F61 OPTIONAL: no clearance for stock; preserve mandatory staff route.");

            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root,scene);
            var episode = root.AddComponent<TowerEpisode>();
            var clearance = root.AddComponent<HighFloorClearance>();
            var junctionPosition = Junction(start, filter, physics);
            var junction = new GameObject("F61 / Route board");
            junction.transform.SetParent(root.transform, false);
            var boardLook = Flat(start-junctionPosition);
            if (boardLook.sqrMagnitude < .04f) boardLook = Vector3.right;
            junction.transform.SetPositionAndRotation(junctionPosition, Quaternion.LookRotation(boardLook));
            Text(junction.transform, "F61 / ACCESS", new Color(.56f,1f,.88f), new Vector3(0,1.98f,0),font,.38f,1.14f);
            Text(junction.transform, "CORPORATE  /  ROOM 2\nSTAFF  /  SHIFT QUARTERS", new Color(1f,.86f,.64f),
                new Vector3(0,1.79f,0),font,.30f,1.16f);
            var a = Create(root.transform, model, font, corporate.Site, "Corporate reader", "CORPORATE / ROOM 2", false);
            var b = Create(root.transform, model, font, manifest.Site, "Shift ledger", "SHIFT QUARTERS / ACCESS", true);
            var c = Create(root.transform, model, font, service.Site, "Service power", "SERVICE / POWER", true);
            var d = Create(root.transform, model, font, dispatch.Site, "Lift dispatch", "F61 / LIFT DISPATCH", false);
            Transform drop = null;
            if(stockPosition.HasValue)
            {
                drop = new GameObject("F61 / Reserve smoke stock").transform;
                drop.SetParent(root.transform, false);
                drop.position = stockPosition.Value;
            }
            // Do not change original scene geometry, baked navigation, spawns, lift, or roster.
            clearance.Configure(episode,junction.transform,a,b,c,d,drop ? supply : null,drop);
            var entryMarker = new GameObject("F61 / Original arrival door deck threshold").transform;
            entryMarker.SetParent(root.transform, false);
            entryMarker.position = start;
            episode.SetEntryNavAnchor(entryMarker);
            if (!episode.IsConfigured) throw new InvalidOperationException("HighFloor objective did not bind.");
            report?.WriteLine($"F61 PASS office {toCorporate:F1}+{officeMerge:F1} m; staff {toManifest:F1}+{serviceLength:F1}+{workerMerge:F1} m; shared {finalAccess:F1} m; 4 XR controls; staff reward {(drop ? supply.name : "not safely placeable")}; existing doors and spawn untouched.");
            return ZeroHighFloorConferenceBuild.Apply(scene,report);
        }
        catch
        {
            if (root) Object.DestroyImmediate(root);
            throw;
        }
        finally
        {
            if (ownsData) surface.RemoveData();
        }
    }

    private static IEnumerable<Site> WallSide(float x,float lowZ,float highZ,float dx)
    {
        // Bounded sweeps parallel to an audited wall, not an arbitrary scene-wide search.
        for(float z=lowZ;z<=highZ;z+=.42f) yield return S(x,z,dx,0);
    }

    private static IEnumerable<Site> AlongZ(float z,float lowX,float highX,float dz)
    {
        for(float x=lowX;x<=highX;x+=.42f) yield return S(x,z,0,dz);
    }

    private static Vector3 ArrivalOnDeck(Vector3 rig,NavMeshQueryFilter filter,PhysicsScene physics,TextWriter report)
    {
        if (NavMesh.SamplePosition(rig,out var spawn,1.65f,filter) && Mathf.Abs(spawn.position.y-rig.y)<.5f)
        {
            report?.WriteLine($"F61 SPAWN directly on baked deck {spawn.position:F2}");
            return spawn.position;
        }
        // Starting lift is outside the baked combat polygons. These exact authored Floor
        // Tile 03 positions lead west through its always-opening arrival doors at x=-117.25.
        foreach(var guess in new [] {new Vector3(-118.10f,Y,39.00f),new Vector3(-119.14f,Y,39.00f),
            new Vector3(-120.08f,Y,39.00f),new Vector3(-119.78f,Y,38.39f)})
        {
            if (!NavMesh.SamplePosition(guess,out var deck,.72f,filter) || Mathf.Abs(deck.position.y-rig.y)>.48f ||
                !Clear(physics,deck.position,1.62f,.26f)) continue;
            report?.WriteLine($"F61 SPAWN {rig:F2} in original lift; first combat polygon {deck.position:F2} beyond arriving door.");
            return deck.position;
        }
        throw new InvalidOperationException($"No existing walkable combat deck beside arrival {rig:F2}; NavMesh tris={NavMesh.CalculateTriangulation().indices.Length/3}.");
    }

    private static Vector3 Junction(Vector3 start, NavMeshQueryFilter filter, PhysicsScene physics)
    {
        // Exactly opposite the arrival lift, but off the initial player's 1 m bubble.
        foreach (var guess in new [] { new Vector3(-118.64f,Y,39.64f), new Vector3(-119.25f,Y,38.52f),
            new Vector3(-120.08f,Y,39.43f), new Vector3(-117.97f,Y,38.54f) })
        {
            if (NavMesh.SamplePosition(guess,out var hit,.72f,filter) && Clear(physics,hit.position,1.85f,.25f) &&
                SafeLength(start,hit.position,filter) >= 0f) return hit.position;
        }
        throw new InvalidOperationException("F61 could not place the two-route board on the arrival side.");
    }

    private static Location Find(string label, IEnumerable<Site> sites, Vector3 from, NavMeshQueryFilter filter,
        PhysicsScene scene, TextWriter report)
    {
        foreach (var site in sites)
        {
            Vector3 p = site.Base;
            if (!scene.Raycast(p+Vector3.up*.26f,Vector3.down,out var floor,.63f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || floor.normal.y < .84f)
            { report?.WriteLine($"F61 REJECT {label} {p:F2} / floor"); continue; }
            p.y = floor.point.y + .008f;
            if (!Clear(scene,p,1.54f,.24f))
            { report?.WriteLine($"F61 REJECT {label} {p:F2} / pedestal clearance"); continue; }
            Vector3 stance = p + site.Towards * .88f;
            if (!NavMesh.SamplePosition(stance,out var hit,.41f,filter) ||
                Mathf.Abs(hit.position.y-stance.y)>.23f || !Clear(scene,hit.position,1.62f,.27f))
            { report?.WriteLine($"F61 REJECT {label} {p:F2} / stance"); continue; }
            Vector3 eye = hit.position+Vector3.up*1.58f;
            Vector3 contact = p+Vector3.up*1.27f+site.Towards*.14f-eye;
            if (scene.Raycast(eye,contact.normalized,contact.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            { report?.WriteLine($"F61 REJECT {label} {p:F2} / interaction obstructed"); continue; }
            float distance = SafeLength(from,hit.position,filter);
            if (distance<0f)
            { report?.WriteLine($"F61 REJECT {label} {p:F2} / disconnected"); continue; }
            report?.WriteLine($"F61 ACCEPT {label} {p:F2}, stance {hit.position:F2}, incoming path {distance:F1} m");
            return new Location(new Site(p,site.Towards),hit.position);
        }
        throw new InvalidOperationException($"F61 {label}: no grounded + clear + path-connected station with interaction stance.");
    }

    private static bool Clear(PhysicsScene scene, Vector3 bottom, float height, float halfWidth)
    {
        var c = new Collider[1];
        return scene.OverlapBox(bottom+Vector3.up*(height*.5f+.052f),new Vector3(halfWidth,height*.5f,halfWidth),
            c,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)==0;
    }

    private static float PathLength(Vector3 a,Vector3 b,NavMeshQueryFilter filter)
    {
        float length=SafeLength(a,b,filter);
        if (length<0f) throw new InvalidOperationException($"F61 disconnected link {a:F2} -> {b:F2}");
        return length;
    }

    private static float SafeLength(Vector3 a,Vector3 b,NavMeshQueryFilter filter)
    {
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(a,b,filter,path) || path.status != NavMeshPathStatus.PathComplete) return -1f;
        float length=0f;
        var corners=path.corners;
        for(int i=1;i<corners.Length;i++) length+=Vector3.Distance(corners[i-1],corners[i]);
        return length;
    }

    private static HighFloorClearance.Panel Create(Transform root, GameObject model, TMP_FontAsset font, Site point, string name, string title, bool warm)
    {
        var p = new GameObject("F61 / " + name).transform;
        p.SetParent(root,false);
        p.SetPositionAndRotation(point.Base+Vector3.up*1.27f+point.Towards*.14f,Quaternion.LookRotation(point.Towards));
        var artifact = (GameObject)PrefabUtility.InstantiatePrefab(model, p);
        artifact.transform.localPosition = new Vector3(0,-1.27f,-.14f);
        foreach (var c in artifact.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        var lead = p.gameObject.AddComponent<BoxCollider>(); lead.isTrigger=true;
        lead.size=new Vector3(.35f,.48f,.19f);lead.center=Vector3.up*.04f;
        var select=p.gameObject.AddComponent<XRSimpleInteractable>();
        if(!select.colliders.Contains(lead)) select.colliders.Add(lead);
        var col=warm ? new Color(1f,.75f,.39f) : new Color(.48f,1f,.92f);
        Text(p,title,col,new Vector3(0,.31f,.033f),font,.36f,.91f);
        var status = Text(p,string.Empty,col,new Vector3(0,.245f,.039f),font,.27f,.90f);
        StatusLamp(p,col);
        return new HighFloorClearance.Panel {interactable=select,status=status};
    }

    private static TextMeshPro Text(Transform parent,string value,Color color,Vector3 position,TMP_FontAsset font,float size,float width)
    {
        var g=new GameObject("English routing label");
        g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localRotation=Quaternion.Euler(0,180,0);
        var t=g.AddComponent<TextMeshPro>();t.font=font;t.text=value;t.color=color;t.alignment=TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta=new Vector2(width,.27f);t.fontSize=size;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        return t;
    }

    private static void StatusLamp(Transform p, Color col)
    {
        var go=new GameObject("Reader practical",typeof(Light));
        go.transform.SetParent(p,false);go.transform.localPosition=new Vector3(0,.43f,.29f);
        go.transform.localRotation=Quaternion.Euler(52,180,0);
        var l=go.GetComponent<Light>();l.type=LightType.Spot;l.spotAngle=72;l.innerSpotAngle=49;
        l.color=col;l.intensity=2.1f;l.range=1.17f;l.shadows=LightShadows.None;
    }

    private static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v,Vector3.up);
}