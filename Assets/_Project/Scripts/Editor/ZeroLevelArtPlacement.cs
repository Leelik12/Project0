using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object=UnityEngine.Object;

public static class ZeroLevelArtPlacement
{
    const string Stage="LEVEL OVERHAUL / Approved asset placements";
    const string Art="Assets/_Project/Art/LevelOverhaul/";
    const string Logs="Logs/LevelOverhaul/";
    [Serializable] sealed class Manifest { public Floor[] floors; }
    [Serializable] sealed class Floor { public string scene; public Placement[] props; public Reinforcement[] roster; }
    [Serializable] sealed class Placement { public string set; public string model; public Vector3 position; public float yaw; public float scale=1; public string replace; public bool grounded=true; public Vector3 eye; public bool accent; }
    [Serializable] sealed class Reinforcement { public string prefab; public Vector3 near; public string branch; }

    public static void Preview() => Run(false);
    public static void SaveReviewed() => Run(true);
    public static void WireReviewedInspection()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/TheFirstLevel.unity");
        var root=scene.GetRootGameObjects().FirstOrDefault(r=>r.name==Stage);
        if(!root) throw new InvalidOperationException("The saved inspection asset root does not exist.");
        // Rebinding uses the two existing panels, never duplicates them.
        using var report=new StreamWriter(Logs+"InspectionSaved.txt");
        WireInspection(root,report);
        if(!root.GetComponent<EntryInspectionAccess>())
        {
            report.WriteLine("No scene change made.");
            return;
        }
        EditorSceneManager.SaveScene(scene);
        report.WriteLine("FirstLevel saved.");
    }
    static void Run(bool save)
    {
        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("ArtSource/LevelOverhaul/ScenePlacements.json"));
        if(manifest?.floors==null) throw new InvalidDataException("Missing reviewed placement manifest.");
        using var report=new StreamWriter(Logs+(save?"PlacementSaved.txt":"PlacementPreview.txt"));
        foreach(var floor in manifest.floors)
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+floor.scene+".unity");
            var previous=scene.GetRootGameObjects().FirstOrDefault(x=>x.name==Stage);
            if(previous) throw new InvalidOperationException("This pass is not destructive: a prior saved placement group exists in "+floor.scene);
            var root=new GameObject(Stage);
            int decorated=0;
            foreach(var prop in floor.props??Array.Empty<Placement>())
            {
                string path=Art+prop.set+"/"+prop.model+".fbx";
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!source){report.WriteLine($"SKIP {floor.scene}/{prop.model}: missing");continue;}
                Vector3 p=prop.position;
                if(prop.grounded)
                {
                    if(!Physics.Raycast(p+Vector3.up*.42f,Vector3.down,out var h,.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                       Vector3.Dot(h.normal,Vector3.up)<.86f)
                    {report.WriteLine($"SKIP {floor.scene}/{prop.model}: no floor");continue;}
                    p.y=h.point.y;
                }
                var mount=new GameObject(prop.model+" / mount");
                mount.transform.SetParent(root.transform,false);
                mount.transform.SetPositionAndRotation(p,Quaternion.Euler(0,prop.yaw,0));
                if(prop.scale>0) mount.transform.localScale=Vector3.one*prop.scale;
                var item=(GameObject)PrefabUtility.InstantiatePrefab(source,mount.transform);
                item.name=prop.model;
                var renderers=item.GetComponentsInChildren<MeshRenderer>(true);
                bool hasMesh=renderers.Length>0&&renderers.All(r=>r.sharedMaterials.Length>0&&r.sharedMaterials.All(m=>m&&m.shader&&m.shader.name.StartsWith("Universal Render Pipeline/")));
                if(!hasMesh){Object.DestroyImmediate(mount);report.WriteLine($"SKIP {floor.scene}/{prop.model}: bad URP remap");continue;}
                if(!string.IsNullOrEmpty(prop.replace))
                {
                    var r=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                        .Where(x=>x.name==prop.replace && (x.bounds.center-p).sqrMagnitude<2.8f)
                        .OrderBy(x=>(x.bounds.center-p).sqrMagnitude).FirstOrDefault();
                    if(!r){Object.DestroyImmediate(mount);report.WriteLine($"SKIP {floor.scene}/{prop.model}: unmatched renderer");continue;}
                    r.enabled=false; // Original collision and nav geometry stay authoritative.
                }
                int triangles=item.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.sharedMesh).Sum(x=>x.sharedMesh.triangles.Length/3);
                report.WriteLine($"MODEL {floor.scene}/{prop.model} at {p:F2} ({triangles} tris)");
                decorated++;
                if(prop.accent)
                {
                    var g=new GameObject("Local practical / "+prop.model,typeof(Light));
                    g.transform.SetParent(mount.transform,true);
                    Vector3 target=p+Vector3.up*.92f;
                    Vector3 approach=Vector3.ProjectOnPlane(prop.eye-p,Vector3.up).normalized;
                    Vector3 from=p+approach*.77f+Vector3.up*2.00f;
                    g.transform.SetPositionAndRotation(from,Quaternion.LookRotation(target-from));
                    var lamp=g.GetComponent<Light>();lamp.type=LightType.Spot;lamp.spotAngle=76;lamp.innerSpotAngle=51;
                    lamp.color=floor.scene=="HighFloor"?new Color(1f,.72f,.42f):new Color(.24f,.72f,.98f);
                    lamp.intensity=3.0f;lamp.range=3.5f;lamp.shadows=LightShadows.None;
                }
                if(prop.eye.sqrMagnitude>.1f && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Capture($"{floor.scene}-{prop.model}",prop.eye,p+Vector3.up*.94f);
            }

            if(floor.scene=="TheFirstLevel") WireInspection(root,report);
            var roster=floor.roster??Array.Empty<Reinforcement>();
            int add=AddRoster(root,floor.scene,roster,report);
            report.WriteLine($"TOTAL {floor.scene}: prop={decorated}/{floor.props?.Length??0}, added={add}/{roster.Length}, saved={save}");
            report.Flush();
            if(save)
            {
                if(decorated!=(floor.props?.Length??0) || add!=roster.Length)
                    throw new InvalidOperationException("Refusing to save incomplete placements on "+floor.scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save "+floor.scene);
            }
        }
    }

    static void WireInspection(GameObject root,TextWriter report)
    {
        var gate=root.transform.Cast<Transform>().FirstOrDefault(t=>t.name=="EN07_SplitGate / mount");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Entry/EN07_CredentialReader.fbx");
        var surface=Object.FindFirstObjectByType<NavMeshSurface>();
        var xr=Object.FindFirstObjectByType<PlayerHealth>();
        if(!gate||!source||!surface||!surface.navMeshData||!xr){report.WriteLine("INSPECTION skipped: dependencies");return;}
        if(NavMesh.CalculateTriangulation().indices.Length==0)surface.AddData();
        var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(xr.transform.position,out var origin,2f,filter)){report.WriteLine("INSPECTION skipped: entry mesh");return;}
        var p=new[]{new Vector3(23.05f,-188.33f,-15.71f),new Vector3(23.23f,-188.37f,-20.56f)};
        var route=new NavMeshPath();
        foreach(var point in p)
        {
            if(!NavMesh.SamplePosition(point-Vector3.up*.92f,out var floor,1.10f,filter)||
               Mathf.Abs(floor.position.y-(point.y-.92f))>.45f||
               Vector3.ProjectOnPlane(point-floor.position,Vector3.up).sqrMagnitude>.92f||
               !NavMesh.CalculatePath(origin.position,floor.position,filter,route)||route.status!=NavMeshPathStatus.PathComplete)
            {report.WriteLine($"INSPECTION skipped: panel not reachable {point:F2}");return;}
        }
        var access=root.GetComponent<EntryInspectionAccess>();
        var panels=root.transform.Cast<Transform>().Where(t=>t.name=="Panel A / Inspection"||t.name=="Panel B / Service")
            .OrderBy(t=>t.name).Select(t=>t.GetComponent<XRSimpleInteractable>()).ToList();
        if(panels.Count!=0 && (panels.Count!=2 || panels.Any(x=>!x)))
            throw new InvalidOperationException("Existing inspection panel references are incomplete.");
        for(int i=0;panels.Count<2 && i<2;i++)
        {
            var a=new GameObject(i==0?"Panel A / Inspection":"Panel B / Service");
            a.transform.SetParent(root.transform,false);
            a.transform.SetPositionAndRotation(p[i],Quaternion.Euler(0,90,0));
            PrefabUtility.InstantiatePrefab(source,a.transform);
            var grip=a.AddComponent<BoxCollider>();grip.center=new Vector3(0,.15f,.08f);grip.size=new Vector3(.28f,.38f,.25f);grip.isTrigger=true;
            var input=a.AddComponent<XRSimpleInteractable>();if(!input.colliders.Contains(grip))input.colliders.Add(grip);panels.Add(input);
        }
        var shutters=gate.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="EN07_SplitGate_LeftLeaf"||t.name=="EN07_SplitGate_RightLeaf")
            .Select(t=>new EntryInspectionAccess.DecorativeShutter(t,
                Vector3.right*(Mathf.Abs(t.localPosition.x)>.02f?Mathf.Sign(t.localPosition.x):(t.name.EndsWith("LeftLeaf")?-1f:1f))*.60f)).ToArray();
        if(shutters.Length!=2) throw new InvalidOperationException("Authored left and right shutter leaves were not both found.");
        if(!access) access=root.AddComponent<EntryInspectionAccess>();
        if(!access.Bind(panels[0],panels[1],shutters))
            throw new InvalidOperationException("Failed to bind the optional inspection panels.");
        report.WriteLine($"INSPECTION complete: two reachable optional XR panels; moving decorative leaves={shutters.Length}");
    }
    static int AddRoster(GameObject root,string scene,Reinforcement[] slots,TextWriter report)
    {
        if(slots.Length==0)return 0;
        var manager=Object.FindFirstObjectByType<LevelManager>();
        var player=Object.FindFirstObjectByType<PlayerHealth>();
        var surface=Object.FindFirstObjectByType<NavMeshSurface>();
        if(!manager||!player||!surface||!surface.navMeshData){report.WriteLine($"SKIP {scene}: missing roster, player or baked surface");return 0;}
        if(NavMesh.CalculateTriangulation().indices.Length==0) surface.AddData();
        Physics.SyncTransforms();
        var route=Object.FindFirstObjectByType<BasementRouteChoice>();
        var actors=manager.enemies.Where(x=>x).ToList();
        var one=actors.Select(x=>x.GetComponentInChildren<EnemyStateManager>(true)).FirstOrDefault(x=>x&&x.agent);
        if(!one)return 0;
        var filter=new NavMeshQueryFilter{agentTypeID=one.agent.agentTypeID,areaMask=one.agent.areaMask};
        Vector3 start=player.transform.position;
        if(!NavMesh.SamplePosition(start,out var origin,2f,filter))return 0;
        var path=new NavMeshPath();
        int placed=0;
        foreach(var slot in slots)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+slot.prefab+".prefab");
            if(!prefab)continue;
            bool matched=false;
            for(int ring=0;ring<4&&!matched;ring++)
            for(int j=0;j<16&&!matched;j++)
            {
                var a=j*Mathf.PI/8f;
                Vector3 sample=slot.near+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(ring*.76f);
                if(!NavMesh.SamplePosition(sample,out var hit,.58f,filter) || Mathf.Abs(hit.position.y-slot.near.y)>.52f ||
                    (hit.position-start).sqrMagnitude<80f || actors.Any(x=>(x.transform.position-hit.position).sqrMagnitude<4.2f))continue;
                if(route&&!string.IsNullOrEmpty(slot.branch))
                {
                    var local=route.transform.InverseTransformPoint(hit.position);
                    if(local.z<6.7f||local.z>19.2f|| (slot.branch=="server"?local.x>-.6f:local.x<.6f))continue;
                }
                if(Physics.CheckCapsule(hit.position+Vector3.up*.38f,hit.position+Vector3.up*1.52f,.28f,
                       Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                if(!NavMesh.CalculatePath(origin.position,hit.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
                go.name="Overhaul / "+slot.prefab;
                go.transform.SetPositionAndRotation(hit.position,Quaternion.LookRotation(Vector3.ProjectOnPlane(start-hit.position,Vector3.up)));
                actors.Add(go);
                if(route&&slot.branch=="server")route.serverEnemies=route.serverEnemies.Concat(new[]{go}).ToArray();
                if(route&&slot.branch=="service")route.serviceEnemies=route.serviceEnemies.Concat(new[]{go}).ToArray();
                report.WriteLine($"ACTOR {scene}/{slot.prefab} at {hit.position:F2}, route {slot.branch}");
                matched=true;placed++;
            }
        }
        manager.enemies=actors.ToArray();
        EditorUtility.SetDirty(manager);
        if(route)EditorUtility.SetDirty(route);
        return placed;
    }

    static void Capture(string name,Vector3 position,Vector3 target)
    {
        var go=new GameObject("Disposable asset camera");var camera=go.AddComponent<Camera>();
        var rt=new RenderTexture(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            camera.nearClipPlane=.07f;camera.fieldOfView=63;camera.farClipPlane=350;
            go.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);
            File.WriteAllBytes(Logs+name+".jpg",tex.EncodeToJPG(90));
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
        }
    }
}
