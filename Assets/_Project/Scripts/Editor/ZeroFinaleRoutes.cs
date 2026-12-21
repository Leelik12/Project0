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

/// Second pass on the two saved scenes. Validates only real floor/collision; no doors or weather touched.
public static class ZeroFinaleRoutes
{
    const string Art="Assets/_Project/Art/LevelOverhaul/Finale/";
    const string Approach="K04 / Repair bay approach";
    const string Service="Roof / Cover and supply approach";
    static readonly Vector3 RoofExit=new(385.87f,-418.53f,94.45f);
    static readonly Color Amber=new(1f,.68f,.27f);
    static readonly Color Mint=new(.42f,.90f,.83f);
    static readonly int Solid=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Enemy");
    static readonly string[] K04List={
        "K04_DockCradle","K04_ServiceManipulator","K04_ToolRack","K04_PowerCabinet","K04_DripPan",
        "K04_HoseReel","K04_ObservationGlass","K04_CoolantA","K04_CoolantB","K04_CoolingSpool",
        "K04_RepairGuard","K04_PhaseDesk","K04_IndustrialGate"};
    static readonly string[] RoofList={
        "Roof_ExhaustCassette","Roof_CompactHVAC","Roof_ServiceBridge","Roof_SpillParapet","Roof_ViewParapet",
        "Roof_ServiceBeacon","Roof_RelayOuterA","Roof_RelayOuterB","Roof_CableTray","Roof_SupplyCase","Roof_ServiceShutter"};

    public static bool Apply(Scene scene,TextWriter report)
    {
        if(scene.name==SecurityEncounter.Floor)return K04(scene,report);
        if(scene.name=="BossFight")return Roof(scene,report);
        return true;
    }

    private static bool K04(Scene scene, TextWriter report)
    {
        var previous=Root(scene,Approach);
        if(previous){PlaceCradle(previous.transform,report);return true;}
        GameObject service=Root(scene,ZeroFinaleEpisodeBuild.K04Root);
        if(!service)return Fail(report,"K04 service bindings missing");
        var gate=service.GetComponent<TowerEpisode>();
        if(!gate || !gate.EntryNavAnchor)return Fail(report,"K04 approach NavMesh reference absent");
        var panels=service.GetComponentsInChildren<XRSimpleInteractable>(true).OrderBy(x=>x.name).ToArray();
        if(panels.Length!=2)return Fail(report,"Expected 2 alternative cooling controls");
        var surface=Roots<NavMeshSurface>(scene).FirstOrDefault(n=>n.navMeshData);
        if(surface==null)return Fail(report,"K04 baked mesh unavailable");
        if(NavMesh.CalculateTriangulation().indices.Length==0)surface.AddData();
        var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(gate.EntryNavAnchor.position,out var from,.65f,filter))
            return Fail(report,"K04 service-side arrival is not grounded");
        var path=new NavMeshPath();
        float[] lengths=new float[2];
        Vector3[][] branches=new Vector3[2][];
        for(int i=0;i<2;i++)
        {
            var p=panels[i].transform;
            // Re-find a real player-sized point in the interactable's usable front cone,
            // not the transform of a panel whose base may be on a narrow raised edge.
            int nav=0, connected=0, clear=0;
            Vector3[] chosen=null;
            float best=float.PositiveInfinity;
            foreach(float dist in new[]{.50f,.68f,.84f,1.02f,1.22f})
            foreach(float lateral in new[]{0f,-.2f,.2f,-.42f,.42f,-.65f,.65f})
            {
                var wanted=p.position-Vector3.up*1.01f+p.forward*dist+p.right*lateral;
                if(!NavMesh.SamplePosition(wanted,out var target,.70f,filter)||
                   Mathf.Abs(target.position.y-wanted.y)>.36f)continue;
                nav++;
                Vector3 q=target.position;
                if(Vector3.Dot(q-p.position,p.forward)<.18f||
                   !NavMesh.CalculatePath(from.position,q,filter,path)||path.status!=NavMeshPathStatus.PathComplete)
                    continue;
                connected++;
                if(!Open(q) ||
                   Physics.Linecast(q+Vector3.up*1.43f,p.position+p.forward*.12f,Solid,QueryTriggerInteraction.Ignore))
                    continue;
                clear++;
                float score=Length(path.corners)+Mathf.Abs(lateral)*.20f;
                if(score>=best)continue;
                best=score;chosen=path.corners;
            }
            if(chosen==null)return Fail(report,$"K04 panel {i+1} nav={nav}, connected={connected}, clear front stance={clear}");
            branches[i]=chosen;
            lengths[i]=Length(chosen);
            if(lengths[i]<2f)return Fail(report,"K04 two panels overlap its approach");
        }
        var root=NewRoot(scene,Approach);
        // No misleading cyan task lines; cyan belongs exclusively to K04's safe phase-II centre.
        var face=(SecurityChamber.Pad-from.position);face.y=0f;
        Board(root.transform,"Repair observation sign","K-04 / REPAIR BAY\nVIEWING GLASS   |   COOLANT A OR B",
            from.position+Vector3.up*1.86f-Vector3.right*.45f,-face,Amber);
        for(int i=0;i<2;i++)
        {
            var p=panels[i].transform;var model=Asset(i==0?"K04_CoolantA":"K04_CoolantB");
            if(model)
            {
                foreach(var old in p.GetComponentsInChildren<MeshRenderer>(true))
                    if(old.transform.name.Contains("LockoutBoard"))old.enabled=false;
                var visual=Mount(root.transform,model,"Coolant "+(i==0?"A":"B")+" visual",p.position-p.forward*.155f-Vector3.up*.49f,p.rotation);
                // Replace the previous static model renderer, not its XR collider or event.
                _=visual;
            }
            Vector3 end=branches[i][^1];
            Board(root.transform,i==0?"Left cell sign":"Right cell sign",
                i==0?"A / COOLANT RETURN":"B / SUPPLY BYPASS",
                end+Vector3.up*.13f,p.forward,Amber,true);
        }
        // Side mount positions stay behind trim and do not touch the baked agent lanes.
        PlaceNear(root.transform,"K04_HoseReel",new(-44.1f,-5.80f,32.85f),Vector3.back,report);
        PlaceCradle(root.transform,report);
        PlaceNear(root.transform,"K04_ToolRack",new(-19.1f,-5.80f,24.45f),Vector3.left,report);
        PlaceNear(root.transform,"K04_PowerCabinet",new(-24.4f,-5.80f,28.96f),Vector3.back,report);
        PlaceNear(root.transform,"K04_DripPan",new(-20f,-5.80f,21.32f),Vector3.forward,report);
        PlaceNear(root.transform,"K04_CoolingSpool",new(-24.9f,-5.80f,19.94f),Vector3.forward,report);
        PlaceNear(root.transform,"K04_RepairGuard",new(-28.45f,-5.80f,26.52f),Vector3.back,report);
        if(Asset("K04_ServiceManipulator"))Mount(root.transform,Asset("K04_ServiceManipulator"),"Overhead hoist outside centre",new(-20.50f,-3.56f,27.56f),Quaternion.Euler(0,90,0));
        if(Asset("K04_ObservationGlass"))Mount(root.transform,Asset("K04_ObservationGlass"),"Glazing service frame",new(-28.3f,-5.80f,25.60f),Quaternion.Euler(0,90,0));
        if(Asset("K04_IndustrialGate"))Mount(root.transform,Asset("K04_IndustrialGate"),"Open sleeve / original K04 passage",new(-28.26f,-5.80f,23.62f),Quaternion.Euler(0,90,0));
        report?.WriteLine($"K04/CHOICE A OR B; repair observation approach to A={lengths[0]:F1}m B={lengths[1]:F1}m; no change to physical glazed walls.");
        Inventory(K04List,scene,report);
        return true;
    }

    private static bool Roof(Scene scene,TextWriter report)
    {
        if(Root(scene,Service))return true;
        var binding=Roots<RoofServiceApproaches>(scene).FirstOrDefault();
        if(!binding||!binding.Anchor(0)||!binding.Anchor(1))return Fail(report,"Existing relay approaches unavailable");
        var root=NewRoot(scene,Service);
        // Fit two different assembled pieces along the lower service slab. The large
        // decorative unit at the railing remains as authored; it is not a fake cover node.
        var compactPrefab=Asset("Roof_CompactHVAC");
        var largePrefab=Asset("Roof_ExhaustCassette");
        if(!compactPrefab||!largePrefab){Object.DestroyImmediate(root);return Fail(report,"Roof's two different cover meshes are mandatory");}
        var firstOptions=new[]{new Vector3(384.03f,-418.53f,95.27f),new Vector3(383.24f,-418.53f,94.82f),
            new Vector3(384.84f,-418.53f,96.04f),new Vector3(383.3f,-418.53f,95.62f),new Vector3(382.78f,-418.53f,95.38f)};
        var secondOptions=new[]{new Vector3(383.52f,-418.53f,98.05f),new Vector3(384.48f,-418.53f,98.20f),
            new Vector3(382.37f,-418.53f,98.19f),new Vector3(385.17f,-418.53f,99.93f),new Vector3(382.94f,-418.53f,99.80f),
            new Vector3(386.40f,-418.53f,100.51f)};
        bool built=false;
        Physics.SyncTransforms();
        foreach(var optionA in firstOptions)
        {
            if(built)break;
            Vector3 firstSize=new(1.12f,.72f,.66f);
            if(!FitCover(optionA,firstSize,out var firstP))continue;
            var firstArt=Mount(root.transform,compactPrefab,"Cover A / compact condenser",firstP,Quaternion.identity);
            var first=Blocker(firstArt.transform,"Service condenser blocker",firstP,firstArt.transform.rotation,firstSize);
            Physics.SyncTransforms();
            foreach(var optionB in secondOptions)
            {
                Vector3 secondSize=new(1.86f,.89f,1.14f);
                if((optionB-optionA).sqrMagnitude<5.3f||!FitCover(optionB,secondSize,out var p))continue;
                var compact=Mount(root.transform,largePrefab,"Cover B / extract cassette",p,Quaternion.identity);
                var second=Blocker(compact.transform,"Extract cassette blocker",p,compact.transform.rotation,secondSize);
                Physics.SyncTransforms();
                var grid=new RoofGrid();
                var hubWanted=new Vector3(384.33f,-418.53f,101.45f);
                bool anchors=grid.Find(RoofExit,1.25f,out var entry);
                anchors&=grid.Find(hubWanted,1.8f,out var hub);
                anchors&=grid.Find(binding.Anchor(0).position,1.25f,out var west);
                anchors&=grid.Find(binding.Anchor(1).position,1.25f,out var east);
                Vector3 arena=anchors?grid.Point(hub):hubWanted;
                bool firstProof=CoverStance(grid,first,firstP-Vector3.forward*1.11f,arena,out var coverA);
                bool secondProof=CoverStance(grid,second,p-Vector3.forward*1.4f,arena,out var coverB);
                bool routeA=anchors&&firstProof&&grid.Walk(entry,coverA,out _);
                bool routeB=anchors&&routeA&&secondProof&&grid.Walk(coverA,coverB,out _);
                if(!routeB||!grid.Walk(entry,coverA,out float freshA)||!grid.Walk(coverA,coverB,out float freshB)||
                   !grid.Walk(coverB,hub,out float crossover)||
                   !grid.Walk(hub,west,out float westLen)||!grid.Walk(hub,east,out float eastLen)||
                   !grid.Walk(west,hub,out float westBack)||!grid.Walk(east,hub,out float eastBack))
                {
                    report?.WriteLine($"ROOF cover candidates {firstP:F2}/{p:F2} anchors={anchors}, blockA={firstProof}, blockB={secondProof}, linkA={routeA}, linkB={routeB}");
                    Object.DestroyImmediate(compact);Physics.SyncTransforms();continue;
                }
            var cA=Marker(root.transform,"01 / actual cover stance",grid.Point(coverA));
            var cB=Marker(root.transform,"02 / actual cover stance",grid.Point(coverB));
            var h=Marker(root.transform,"Central crossover (no return to lift)",grid.Point(hub));
            binding.ConfigureApproach(Marker(root.transform,"Lower service deck / original lift exit",grid.Point(entry)),cA,cB,h);
            Board(root.transform,"Lower service deck","ROOF 09\nFOLLOW SERVICE MARKERS",grid.Point(entry)+new Vector3(-.72f,1.72f,-.46f),Vector3.right,Amber);
            Board(root.transform,"Cover 01","01 / CONDENSER",grid.Point(coverA)+new Vector3(.05f,.12f,-.38f),Vector3.right,Amber,true);
            Board(root.transform,"Cover 02","02 / EXTRACT BANK",grid.Point(coverB)+new Vector3(.15f,.12f,.29f),Vector3.right,Amber,true);
            Board(root.transform,"Hub ward directions","WARD A   /   SERVICE\nWARD B   /   VENTILATION",grid.Point(hub)+new Vector3(.25f,.2f,0),Vector3.back,Mint,true);
            // Reuse two existing magazines and one physical shelf; no extra refills or loadout change.
            var stock=Roots<WeaponSpawnManager>(scene).FirstOrDefault(w=>w.ammoSpawnPoint8&&w.ammoSpawnPoint9);
            var caseModel=Asset("Roof_SupplyCase");
            if(stock&&caseModel)
            {
                var shelfP=second.bounds.center; shelfP.y=second.bounds.max.y+.014f;
                var shell=Mount(root.transform,caseModel,"Actual protected reserve case",shelfP,Quaternion.LookRotation(Vector3.right));
                var shelf=Blocker(shell.transform,"Physical cartridge shelf",shelfP,shell.transform.rotation,new Vector3(.84f,.124f,.45f));
                _=shelf;
                var aSlot=Marker(shell.transform,"Existing magazine 08",shelfP+new Vector3(.02f,.205f,.16f));
                var bSlot=Marker(shell.transform,"Existing magazine 09",shelfP+new Vector3(.02f,.205f,-.16f));
                aSlot.rotation=stock.ammoSpawnPoint8.rotation;
                bSlot.rotation=stock.ammoSpawnPoint9.rotation;
                stock.ammoSpawnPoint8=aSlot;stock.ammoSpawnPoint9=bSlot;
            }
            report?.WriteLine($"ROOF/COVER entry→01 {freshA:F1}m →02 {freshB:F1}m →hub {crossover:F1}m; WEST-first {westLen+westBack+eastLen:F1}m; EAST-first {eastLen+eastBack+westLen:F1}m");
                built=true;break;
            }
            if(!built){Object.DestroyImmediate(firstArt);Physics.SyncTransforms();}
        }
        if(!built){Object.DestroyImmediate(root);return Fail(report,"Could not verify two solid roof covers and both service orders");}
        PlaceNear(root.transform,"Roof_AccessHatch",new(378.2f,-418.53f,106.06f),Vector3.back,report);
        PlaceNear(root.transform,"Roof_BackhaulDish",new(375.8f,-418.53f,108.15f),Vector3.forward,report);
        PlaceNear(root.transform,"Roof_CeramicFeedthrough",new(386.2f,-418.53f,107.2f),Vector3.back,report);
        PlaceNear(root.transform,"Roof_DownpourScupper",new(374.65f,-418.53f,93.55f),Vector3.right,report);
        PlaceNear(root.transform,"Roof_RelayJunction",new(389.65f,-418.53f,108.42f),Vector3.back,report);
        PlaceNear(root.transform,"Roof_WeatherArray",new(390.75f,-418.53f,107.2f),Vector3.left,report);
        PlaceNear(root.transform,"Roof_ViewParapet",new(378.3f,-418.53f,108.95f),Vector3.back,report);
        PlaceNear(root.transform,"Roof_SpillParapet",new(385.75f,-418.53f,108.95f),Vector3.back,report);
        PlaceNear(root.transform,"Roof_ServiceBridge",new(388.4f,-418.53f,105.45f),Vector3.forward,report);
        PlaceNear(root.transform,"Roof_CableTray",new(389.68f,-418.53f,103.3f),Vector3.forward,report);
        if(Asset("Roof_ServiceShutter"))Mount(root.transform,Asset("Roof_ServiceShutter"),"Open mechanical housing on unchanged lift frame",new(386.56f,-418.53f,94.46f),Quaternion.Euler(0,90,0));
        binding.ConfigureShells(Asset("Roof_RelayOuterA"),Asset("Roof_RelayOuterB"));
        Inventory(RoofList,scene,report);
        return true;
    }


    private static void PlaceCradle(Transform root,TextWriter report)
    {
        if(root.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="K04_DockCradle"))return;
        var source=Asset("K04_DockCradle");if(!source)return;
        // Room/PropsBldushnik western fenced service storage, separated from the approach and boss.
        Vector3[] planned={new(-46.55f,-5.80f,29.03f),new(-46.58f,-5.80f,28.42f),new(-45.95f,-5.80f,28.65f),
            new(-44.72f,-5.80f,28.58f),new(-46.21f,-5.80f,25.89f)};
        Quaternion q=Quaternion.LookRotation(Vector3.right);
        foreach(var guess in planned)
        {
            if(!Ground(guess,out var p))continue;
            // Keep the entire footprint out of an existing shelf/stack and below the ceiling.
            if(Physics.CheckBox(p+Vector3.up*1.08f,new Vector3(1.05f,.99f,.41f),q,Solid,QueryTriggerInteraction.Ignore))
                continue;
            var eye=p+new Vector3(1.48f,1.42f,.17f);
            if(!Ground(eye-Vector3.up*1.42f,out var standing)||!Open(standing) ||
               Physics.Linecast(eye,p+Vector3.up*1.21f,Solid,QueryTriggerInteraction.Ignore))continue;
            var art=Mount(root,source,"K04_DockCradle / retired fenced service bay",p,q);
            art.transform.localScale=Vector3.one*.90f;
            report?.WriteLine($"FIN-MODEL K04_DockCradle: clear full footprint, visible from fenced bay {p:F2}");
            return;
        }
        report?.WriteLine("FIN-MODEL K04_DockCradle: no physically clear unused fenced bay; import retained, no placement forced");
    }

    private static bool FitCover(Vector3 estimate,Vector3 size,out Vector3 p)
    {
        if(!Ground(estimate,out p))return false;
        Vector3 half=size*.5f;
        return !Physics.CheckBox(p+Vector3.up*(half.y+.052f),half*.97f,Quaternion.identity,Solid,QueryTriggerInteraction.Ignore);
    }

    private static bool CoverStance(RoofGrid grid,BoxCollider cover,Vector3 desired,Vector3 arena,out Vector2Int stance)
    {
        stance=default;
        if(!cover)return false;
        Vector3 p=cover.bounds.center;
        Vector3 flat=Vector3.ProjectOnPlane(p-arena,Vector3.up).normalized;
        if(flat.sqrMagnitude<.1f)return false;
        // A step to the barrier-relative backside has to lead to actual ground and put both
        // measuring rays into this SAME collider; a scenic-only mesh cannot pass.
        var candidates=new List<Vector3>{desired};
        for(int i=-3;i<=3;i++)
        {
            Vector3 dir=Quaternion.Euler(0,i*18f,0)*flat;
            candidates.Add(new Vector3(p.x,-418.53f,p.z)+dir*1.25f);
            candidates.Add(new Vector3(p.x,-418.53f,p.z)+dir*1.62f);
        }
        foreach(var c in candidates)
        {
            if(!grid.Find(c,.72f,out var idx))continue;
            Vector3 q=grid.Point(idx);
            if((p-q).sqrMagnitude>5.3f)continue;
            bool blocks=true;
            foreach(float h in new[]{.38f,.58f})
            {
                var ray=arena;ray.y=q.y+h;
                Vector3 dst=q+Vector3.up*h;
                blocks&=Physics.Linecast(dst,ray,out var hit,Solid,QueryTriggerInteraction.Ignore)&&hit.collider==cover;
            }
            if(blocks){stance=idx;return true;}
        }
        return false;
    }

    private sealed class RoofGrid
    {
        private const int W=33,H=29;
        private const float Step=.52f;
        private readonly Vector3[,] samples = new Vector3[W,H];
        private readonly bool[,] valid = new bool[W,H];
        private static readonly Vector2Int[] directions={Vector2Int.up,Vector2Int.down,Vector2Int.right,Vector2Int.left};
        public RoofGrid()
        {
            for(int x=0;x<W;x++)for(int z=0;z<H;z++)
                if(Ground(new(374.02f+x*Step,-418.53f,93.01f+z*Step),out var f) && Open(f))
                {samples[x,z]=f;valid[x,z]=true;}
        }
        public Vector3 Point(Vector2Int p)=>samples[p.x,p.y];
        public bool Find(Vector3 desired,float limit,out Vector2Int idx)
        {
            idx=new(-1,-1);float best=limit*limit;
            for(int x=0;x<W;x++)for(int z=0;z<H;z++)
                if(valid[x,z] && (desired-samples[x,z]).sqrMagnitude<best)
                {idx=new(x,z);best=(desired-samples[x,z]).sqrMagnitude;}
            return idx.x>=0;
        }
        public bool Walk(Vector2Int from,Vector2Int to,out float total)
        {
            total=0f;
            var queue=new Queue<(Vector2Int f,float d)>();
            var seen=new bool[W,H];seen[from.x,from.y]=true;queue.Enqueue((from,0f));
            while(queue.TryDequeue(out var a))
            {
                if(a.f==to){total=a.d;return true;}
                foreach(var dir in directions)
                {
                    var b=a.f+dir;
                    if(b.x<0||b.y<0||b.x>=W||b.y>=H||seen[b.x,b.y]||!valid[b.x,b.y])continue;
                    var p=Point(a.f);var q=Point(b);
                    if(Mathf.Abs(p.y-q.y)>.20f||!Open((p+q)*.5f))continue;
                    seen[b.x,b.y]=true;queue.Enqueue((b,a.d+Vector3.Distance(p,q)));
                }
            }
            return false;
        }
    }

    private static void Inventory(IEnumerable<string> list,Scene scene,TextWriter report)
    {
        var ids=Roots<Transform>(scene).Select(t=>t.name).ToArray();
        foreach(var name in list)
            report?.WriteLine($"FIN-MODEL {name}: {(Asset(name)?"imported":"MISSING")} / "+
                (ids.Any(t=>t.StartsWith(name))?"placed":name.Contains("RelayOuter")?"runtime if bound":"not placed"));
    }

    private static void PlaceNear(Transform root,string name,Vector3 guess,Vector3 facing,TextWriter report)
    {
        var source=Asset(name);if(!source)return;
        foreach(var delta in new[]{Vector3.zero,.26f*Vector3.right,-.26f*Vector3.right,.34f*Vector3.forward})
            if(Ground(guess+delta,out var p) && Open(p,.17f,.68f))
            {Mount(root,source,name+" / plan fit",p,Quaternion.LookRotation(facing));return;}
        report?.WriteLine($"FIN-MODEL {name}: kept out of occupied footprint near {guess:F2}");
    }
    private static GameObject Mount(Transform root,GameObject prefab,string name,Vector3 p,Quaternion q)
    {
        var mild=Marker(root,name,p);mild.rotation=q;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,mild);
        model.name=prefab.name;
        return mild.gameObject;
    }
    private static BoxCollider Blocker(Transform root,string name,Vector3 p,Quaternion rotation,Vector3 size)
    {
        var go=Marker(root,name,p);
        go.rotation=rotation;
        var c=go.gameObject.AddComponent<BoxCollider>();
        Vector3 worldScale=go.lossyScale;
        c.size=new Vector3(size.x/worldScale.x,size.y/worldScale.y,size.z/worldScale.z);
        c.center=new Vector3(0,c.size.y*.5f+.01f,0);
        return c;
    }

    private static void Board(Transform root,string name,string text,Vector3 p,Vector3 facing,Color color,bool floor=false)
    {
        var label=Marker(root,name,p);
        label.rotation=Quaternion.LookRotation(-facing,floor?Vector3.forward:Vector3.up);
        if(floor)label.rotation=Quaternion.Euler(90f,Quaternion.LookRotation(facing).eulerAngles.y,0f);
        var outText=label.gameObject.AddComponent<TextMeshPro>();
        var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");if(font)outText.font=font;
        outText.text=text;outText.fontSize=floor?2.45f:2.1f;outText.color=color;
        outText.alignment=TextAlignmentOptions.Center;outText.rectTransform.sizeDelta=new(2.16f,.69f);
        outText.textWrappingMode=TextWrappingModes.NoWrap;
    }
    private static bool Ground(Vector3 p,out Vector3 f)
    {
        if(Physics.Raycast(p+Vector3.up*.27f,Vector3.down,out var h,.68f,Solid,QueryTriggerInteraction.Ignore)&&
           h.normal.y>.84f&&Mathf.Abs(p.y-h.point.y)<.26f){f=h.point;return true;}
        f=default;return false;
    }
    private static bool Open(Vector3 p,float radius=.25f,float height=1.56f)
        => !Physics.CheckCapsule(p+Vector3.up*(radius+.08f),p+Vector3.up*height,radius,Solid,QueryTriggerInteraction.Ignore);
    private static float Length(Vector3[] corners)
    {float d=0;for(int i=1;i<corners.Length;i++)d+=Vector3.Distance(corners[i-1],corners[i]);return d;}
    private static Transform Marker(Transform parent,string name,Vector3 point)
    {var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=point;return t;}
    private static GameObject Root(Scene scene,string name)=> scene.GetRootGameObjects().FirstOrDefault(r=>r.name==name);
    private static GameObject NewRoot(Scene scene,string name)
    {var g=new GameObject(name);SceneManager.MoveGameObjectToScene(g,scene);return g;}
    private static IEnumerable<T> Roots<T>(Scene scene) where T:Component
        =>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true));
    private static GameObject Asset(string name)=>AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx");
    private static bool Fail(TextWriter report,string failure){report?.WriteLine("FINALE ROUTE FAIL: "+failure);return false;}
}

