using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object=UnityEngine.Object;

public static class ZeroFinaleEpisodeBuild
{
    private const string Art="Assets/_Project/Art/LevelOverhaul/Finale/";
    public const string K04Root="K04 / Interphase service controls";
    public const string RoofRoot="Roof / Separate service approaches";
    public static bool Apply(Scene scene,TextWriter report=null)
    {
        if(scene.name==SecurityEncounter.Floor) return BuildK04(scene,report)&&ZeroFinaleRoutes.Apply(scene,report);
        if(scene.name=="BossFight")return BuildRoof(scene,report)&&ZeroFinaleRoutes.Apply(scene,report);
        return true;
    }

    private static bool BuildK04(Scene scene,TextWriter report)
    {
        if (scene.GetRootGameObjects().Any(x=>x.name==K04Root)) return true;
        var level=Find<LevelManager>(scene);
        var nav=Find<NavMeshSurface>(scene);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"K04_LockoutBoard.fbx");
        if(!level||!nav||!nav.navMeshData||!source)return Fail(report,"K04 lacks required LevelManager/NavMesh/fixture");
        if(NavMesh.CalculateTriangulation().indices.Length==0)nav.AddData();
        var filter=new NavMeshQueryFilter{agentTypeID=nav.agentTypeID,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(SecurityChamber.Entry,out var entrance,1.35f,filter))
            return Fail(report,"No chamber access on supporting mesh");
        Physics.SyncTransforms();
        var aSites=new[]{new Vector3(-26.6f,-5.80f,20.55f),new Vector3(-25.45f,-5.80f,20.58f),new Vector3(-23.76f,-5.80f,20.32f)};
        var bSites=new[]{new Vector3(-21.0f,-5.80f,28.61f),new Vector3(-22.15f,-5.80f,28.63f),new Vector3(-25.72f,-5.80f,28.72f)};
        Vector3 inwardA=Vector3.forward,inwardB=Vector3.back;
        bool first=WalkableStation(aSites,inwardA,entrance.position,filter,out var a);
        bool second=WalkableStation(bSites,inwardB,entrance.position,filter,out var b);
        if(!first || !second || (a-b).sqrMagnitude<17.5f)
        {
            // Different baked agents and old collisions can cover the old furniture footprints.
            // Reuse connected walkable side pockets around the surveyed chamber perimeter.
            var seen=new List<(Vector3 p,Vector3 inward)>();
            var path=new NavMeshPath();
            for(int x=0;x<=16;x++)for(int z=0;z<=18;z++)
            {
                var wanted=new Vector3(-28.9f+x*.64f,-5.80f,19.35f+z*.64f);
                if(!NavMesh.SamplePosition(wanted,out var hit,.52f,filter) ||
                   Mathf.Abs(hit.position.y-wanted.y)>.36f ||
                   !NavMesh.CalculatePath(entrance.position,hit.position,filter,path) ||
                   path.status!=NavMeshPathStatus.PathComplete ||
                   !SolidDeck(hit.position,out var stand) || !Open(stand) ||
                   Vector3.ProjectOnPlane(stand-SecurityChamber.Pad,Vector3.up).sqrMagnitude<5.4f) continue;
                var forward=Vector3.ProjectOnPlane(SecurityChamber.Pad-stand,Vector3.up).normalized;
                // Occupy the edge of a usable pocket, never the existing stage or a door.
                var basePoint=stand-forward*.54f;
                if(!SolidDeck(basePoint,out basePoint) ||
                   Physics.Linecast(stand+Vector3.up*1.35f,basePoint+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                seen.Add((basePoint,forward));
            }
            float score=float.PositiveInfinity;
            foreach(var l in seen)foreach(var r in seen)
            {
                float spread=(l.p-r.p).sqrMagnitude;
                if(spread<17.5f || l.p.z>r.p.z)continue;
                float next=(aSites[0]-l.p).sqrMagnitude+(bSites[0]-r.p).sqrMagnitude;
                if(next>=score)continue;
                score=next;a=l.p;b=r.p;inwardA=l.inward;inwardB=r.inward;
            }
            if(float.IsPositiveInfinity(score))
                return Fail(report,$"The two interphase positions do not have roomy paths ({seen.Count} candidate pockets)");
            report?.WriteLine($"K04 connected perimeter placement: {seen.Count} candidate pockets");
        }
        // The serialized lift spawn is separated by dynamic corridor doors. Validate
        // from the original west chamber approach, on the corridor side of its doorway.
        if(!ArrivalThreshold(a,entrance.position,filter,out var landing))
            return Fail(report,"No connected floor on the west approach to the original K04 passage");
        var root=Root(scene,K04Root);
        var busA=Bus(root.transform,source,"A",a,inwardA,out var labelA);
        var busB=Bus(root.transform,source,"B",b,inwardB,out var labelB);
        var gate=root.AddComponent<TowerEpisode>();
        gate.Configure("К-04: осмотрите камеру",busA.transform);
        var arrived=new GameObject("K04 west passage threshold / original walkable floor").transform;
        arrived.SetParent(root.transform,false);arrived.position=landing;gate.SetEntryNavAnchor(arrived);
        report?.WriteLine($"K04 verified original west passage {landing:F2} to first control");
        root.AddComponent<K04ServiceEpisode>().Configure(gate,busA,busB,labelA,labelB);
        report?.WriteLine($"K04/ACTIVE two independent reachable controls: A {a:F2}, B {b:F2}; 28s phase cap / 58s gate recovery");
        return true;
    }

    private static bool ArrivalThreshold(Vector3 panel,Vector3 originalDoor,NavMeshQueryFilter filter,out Vector3 landing)
    {
        landing=default;
        if(!NavMesh.SamplePosition(panel,out var to,1.35f,filter))return false;
        // Outside the original West Wall BayDoor / SecurityChamber.Entry, never beside the interaction anchor.
        var authored=SecurityChamber.Entry+Vector3.left*.88f;
        float nearest=19f;
        var path=new NavMeshPath();
        for(int x=0;x<13;x++)for(int z=0;z<13;z++)
        {
            var p=authored+new Vector3((x-6)*.52f,0,(z-6)*.54f);
            if(p.x>SecurityChamber.Entry.x+.21f||!SolidDeck(p,out var f)||!Open(f)||!NavMesh.SamplePosition(f,out var hit,.52f,filter)||
               (hit.position-authored).sqrMagnitude>=nearest||
               !NavMesh.CalculatePath(hit.position,to.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
            nearest=(hit.position-authored).sqrMagnitude;landing=hit.position;
        }
        if(nearest<19f)return true;
        // Existing guard navigation validated this authentic door-side polygon before we add either control.
        if(Mathf.Abs(originalDoor.x-SecurityChamber.Entry.x)>.79f || !SolidDeck(originalDoor,out var actual) || !Open(actual) ||
           !NavMesh.CalculatePath(originalDoor,to.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
        landing=originalDoor;return true;
    }

    private static bool WalkableStation(Vector3[] sites,Vector3 face,Vector3 entrance,NavMeshQueryFilter filter,out Vector3 floor)
    {
        var path=new NavMeshPath();
        foreach(var p in sites)
        {
            if(!SolidDeck(p,out var basePoint))continue;
            var stance=basePoint+face*.63f;
            if(Physics.CheckCapsule(stance+Vector3.up*.39f,stance+Vector3.up*1.52f,.29f,
                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
               !NavMesh.SamplePosition(stance,out var to,.62f,filter) || Mathf.Abs(to.position.y-stance.y)>.25f ||
               !NavMesh.CalculatePath(entrance,to.position,filter,path) || path.status!=NavMeshPathStatus.PathComplete ||
               Physics.Linecast(stance+Vector3.up*1.47f,basePoint+Vector3.up*1.05f+face*.18f,
                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
            floor=basePoint;return true;
        }
        floor=default;return false;
    }

    private static XRSimpleInteractable Bus(Transform root,GameObject prefab,string name,Vector3 p,
        Vector3 inward,out TextMeshPro label)
    {
        var bus=new GameObject("BUS "+name+" / isolation",typeof(BoxCollider),typeof(XRSimpleInteractable));
        bus.transform.SetParent(root,false);
        bus.transform.SetPositionAndRotation(p+inward*.17f+Vector3.up*1.01f,Quaternion.LookRotation(inward));
        var input=bus.GetComponent<XRSimpleInteractable>();
        var box=bus.GetComponent<BoxCollider>();box.isTrigger=true;
        box.center=new Vector3(0,0,.03f);box.size=new Vector3(1.05f,.52f,.24f);
        if(!input.colliders.Contains(box))input.colliders.Add(box);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,bus.transform);
        model.transform.localPosition=new(0,-.55f,-.15f);
        label=Sign(bus.transform,"BAY 04 / BUS "+name+"\nSTANDBY",new Vector3(0,.84f,.0f),new Color(1f,.76f,.47f),true);
        return input;
    }

    private static bool BuildRoof(Scene scene,TextWriter report)
    {
        if(scene.GetRootGameObjects().Any(x=>x.name==RoofRoot))return true;
        var helicopter=Find<HelicopterController>(scene);
        var beacon=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"Roof_ServiceBeacon.fbx");
        if(!helicopter||!beacon)return Fail(report,"Roof lacks existing encounter or light");
        Physics.SyncTransforms();
        // The serialized roof has no floor NavMesh. Flood-fill reachable player-width samples
        // on the actual colliding slab, refusing to cross walls, holes, railings or the exit.
        const int W=33,H=29;
        const float row=.52f;
        var probes=new Vector3[W,H];
        var valid=new bool[W,H]; var reached=new bool[W,H];
        for(int x=0;x<W;x++) for(int z=0;z<H;z++)
        {
            var p=new Vector3(374.02f+x*row,-418.53f,93.01f+z*row);
            if(!SolidDeck(p,out var f) || !Open(f))continue;
            probes[x,z]=f; valid[x,z]=true;
        }
        var q=new Queue<Vector2Int>();
        var roofPlayer=Find<PlayerHealth>(scene);
        Vector3 spawn=roofPlayer?roofPlayer.transform.position:new Vector3(389.055f,-418.641f,94.514f);
        // The shipping scene serializes the door leaves inactive before the lift arrival sequence.
        // Match the exact framed root by its relation to the saved spawn and include inactive leaves.
        var frame=scene.GetRootGameObjects().Select(r=>r.transform)
            .Where(r=>r.name=="LiftDoors" && Vector3.ProjectOnPlane(r.position-spawn,Vector3.up).sqrMagnitude<20f)
            .FirstOrDefault();
        if(!frame || frame.GetComponentsInChildren<CloseLiftDoors>(true).Length<1)
            return Fail(report,"No authored two-leaf roof arrival frame next to the saved spawn");
        Vector3 doorway=frame.position;
        var towardDeck=Vector3.ProjectOnPlane(doorway-spawn,Vector3.up).normalized;
        if(towardDeck.sqrMagnitude<.1f || towardDeck.x>-.8f)return Fail(report,"Roof lift no longer opens onto the checked western landing");
        Vector3 exit=doorway+towardDeck*.61f;exit.y=-418.53f;
        report?.WriteLine($"ROOF arrival cabin {spawn:F2} -> original opening {doorway:F2} -> deck {exit:F2}");
        float nearest=2.05f;
        Vector2Int seed=new(-1,-1);
        for(int x=0;x<W;x++) for(int z=0;z<H;z++)
            if(valid[x,z] && (probes[x,z]-exit).sqrMagnitude<nearest)
            {nearest=(probes[x,z]-exit).sqrMagnitude;seed=new(x,z);}
        if(seed.x<0)return Fail(report,"No walkable sampled roof entrance");
        q.Enqueue(seed);reached[seed.x,seed.y]=true;
        Vector2Int[] walks={Vector2Int.up,Vector2Int.down,Vector2Int.right,Vector2Int.left};
        while(q.TryDequeue(out var a))
        {
            foreach(var dir in walks)
            {
                var b=a+dir;
                if(b.x<0||b.y<0||b.x>=W||b.y>=H||reached[b.x,b.y]||!valid[b.x,b.y])continue;
                Vector3 p=probes[a.x,a.y],r=probes[b.x,b.y];
                if(Mathf.Abs(p.y-r.y)>.20f||!Open((p+r)*.5f))continue;
                reached[b.x,b.y]=true;
                q.Enqueue(b);
            }
        }
        bool FindLane(Vector3 desired,Vector3? avoid,out Vector3 point)
        {
            float best=66f;
            point=default;
            for(int x=1;x<W-1;x++)for(int z=1;z<H-1;z++)
            {
                if(!reached[x,z]||!reached[x+1,z]||!reached[x-1,z]||!reached[x,z+1]||!reached[x,z-1])continue;
                Vector3 p=probes[x,z];float d=(desired-p).sqrMagnitude;
                if(d>=best || (avoid.HasValue && (avoid.Value-p).sqrMagnitude<75f) || !RoofServiceApproaches.AcceptDistance(exit,p))continue;
                point=p;best=d;
            }
            return point!=default;
        }
        if(!FindLane(new Vector3(376.9f,-418.53f,95.35f),null,out var west) ||
           !FindLane(new Vector3(389.65f,-418.53f,104.30f),west,out var east) ||
           (west-east).sqrMagnitude<75f)return Fail(report,$"Separated roof service locations not safely reachable: open={valid.Cast<bool>().Count(v=>v)}, connected={reached.Cast<bool>().Count(v=>v)}, entry={probes[seed.x,seed.y]:F2}");
        var root=Root(scene,RoofRoot);
        var aMount=RoofLane(root.transform,beacon,"WEST SERVICE",west,new Vector3(-.72f,0,.12f),exit,out var aLabel);
        var bMount=RoofLane(root.transform,beacon,"EAST SERVICE",east,new Vector3(.72f,0,.12f),exit,out var bLabel);
        var binding=helicopter.GetComponent<RoofServiceApproaches>()??helicopter.gameObject.AddComponent<RoofServiceApproaches>();
        binding.Configure(aMount,bMount,aLabel,bLabel);
        report?.WriteLine($"ROOF/ACTIVE paired connected routes on physical roof: west {west:F2}, east {east:F2}");
        return true;
    }

    private static Transform RoofLane(Transform root,GameObject prefab,string name,Vector3 p,Vector3 side,Vector3 towards,
        out TextMeshPro text)
    {
        var pad=new GameObject(name).transform;
        pad.SetParent(root,false);pad.position=p;
        var lamp=(GameObject)PrefabUtility.InstantiatePrefab(prefab,pad);
        lamp.transform.localPosition=side;
        Vector3 face=Vector3.ProjectOnPlane(towards-p,Vector3.up).normalized;
        pad.rotation=Quaternion.LookRotation(face==Vector3.zero?Vector3.forward:face);
        // Keep beacon to the side of standing-space and do not add another real-time light.
        var signSide=pad.InverseTransformVector(side);
        lamp.transform.localPosition=signSide;
        text=Sign(pad,name+"\nSTANDBY",signSide+Vector3.up*2.15f,new Color(1f,.72f,.41f),true);
        text.gameObject.AddComponent<SecurityBillboard>();
        return pad;
    }

    private static TextMeshPro Sign(Transform parent,string content,Vector3 p,Color color,bool front)
    {
        var obj=new GameObject("Service lettering",typeof(TextMeshPro));obj.transform.SetParent(parent,false);
        obj.transform.localPosition=p;if(front)obj.transform.localRotation=Quaternion.Euler(0,180,0);
        var text=obj.GetComponent<TextMeshPro>();
        var custom=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if(custom)text.font=custom;
        text.text=content;text.color=color;text.fontSize=2.2f;text.alignment=TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta=new(1.6f,.37f);text.textWrappingMode=TextWrappingModes.NoWrap;
        return text;
    }

    private static bool SolidDeck(Vector3 p,out Vector3 floor)
    {
        floor=default;
        if(!Physics.Raycast(p+Vector3.up*.28f,Vector3.down,out var h,.72f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
           h.normal.y<.86f || Mathf.Abs(h.point.y-p.y)>.26f) return false;
        floor=h.point;return true;
    }
    // Player and NPC spawn colliders are not architectural obstructions, and relay/decor
    // triggers are excluded. World/default, Obstacle and Walkable still participate.
    private static bool Open(Vector3 p)=>!Physics.CheckCapsule(p+Vector3.up*.35f,p+Vector3.up*1.53f,.25f,
        Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Enemy"),QueryTriggerInteraction.Ignore);
    private static GameObject Root(Scene scene,string name)
    {var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);return go;}
    private static T Find<T>(Scene scene) where T:Component =>
        scene.GetRootGameObjects().Select(x=>x.GetComponentInChildren<T>(true)).FirstOrDefault(t=>t);
    private static bool Fail(TextWriter report,string message){report?.WriteLine("FINALE/SKIP "+message);return false;}
}

