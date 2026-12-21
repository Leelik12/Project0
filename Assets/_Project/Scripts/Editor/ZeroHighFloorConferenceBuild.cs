using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEditor;
using Object=UnityEngine.Object;

/// <summary>Local F61 retrofit. Only two audited blank wall modules and Room2's own
/// low ceiling are swapped. All other authored geometry and initial spawns stay intact.</summary>
public static class ZeroHighFloorConferenceBuild
{
    const string Stage = "F61 / Two-level North Conference";
    const string Art = "Assets/_Project/Art/LevelOverhaul/HighFloor/";
    const float F = 708.87f;
    const float Rise=1.05f, Run=4.12f, Landing=2.65f;
    const float PortX=-118.01f, PortZ=26.06f;

    public static bool Apply(Scene scene, TextWriter report=null)
    {
        if (!scene.isLoaded || scene.name!="HighFloor") throw new ArgumentException("Expected opened HighFloor");
        var gate=Get<HighFloorClearance>(scene);
        var episode=Get<TowerEpisode>(scene);
        var surface=Get<NavMeshSurface>(scene);
        var player=Get<PlayerHealth>(scene);
        var exit=Get<ElevatorController>(scene);
        var existing=scene.GetRootGameObjects().SingleOrDefault(g=>g.name==Stage);
        if(existing)
        {
            if(!gate || !existing.GetComponentsInChildren<XRSimpleInteractable>(true).Any(x=>x.name=="F61 / Conference transfer") ||
               !existing.GetComponentInChildren<NavMeshLink>(true))
                throw new InvalidOperationException("F61 partial existing conference; leave unchanged.");
            RestoreImportBasis(existing.transform,report); PhysicalType.Conference(existing.transform,report);
            report?.WriteLine("F61 conference: existing complete stage retained.");
            return true;
        }
        if(!gate || !episode || !episode.IsConfigured || !episode.EntryNavAnchor || !surface || !surface.navMeshData || !player || !exit)
            throw new InvalidOperationException("F61 conference needs the reviewed clearance scene and original nav data.");
        var room=Find(scene,"Room2");
        var corridor=Find(scene,"Corridor");
        var ceiling=room.Find("Potolok");
        var internalWall=room.Find("Walls/decorative_wall_6 (5)");
        var externalWall=corridor.Find("Walls").Cast<Transform>().FirstOrDefault(t=>t.name=="Wall Plain (4)" &&
            Vector3.Distance(t.position,new Vector3(-118.1f,708.8f,25.14f))<.32f);
        var navigationRoot=episode.EntryNavAnchor.position;
        var dispatch=Find(scene,"F61 / Lift dispatch");
        var legacyEnemies=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<EnemyStateManager>(true))
            .Where(s=>s.gameObject.activeInHierarchy).Select(s=>s.transform.position).ToArray();
        if (!ceiling || !internalWall || !externalWall || !dispatch ||
            Vector3.Distance(internalWall.position,new Vector3(-117.93f,F,26.86f))>.26f ||
            ceiling.GetComponentsInChildren<Collider>(true).Length==0 ||
            internalWall.GetComponentsInChildren<MonoBehaviour>(true).Length>0 ||
            externalWall.GetComponentsInChildren<MonoBehaviour>(true).Length>0)
            throw new InvalidOperationException("F61 conference source wall/ceiling no longer matches the audited scene.");
        var legacyProps=room.Find("Props2Room");
        if(!legacyProps)throw new InvalidOperationException("Legacy Room2 kitchen footprint changed.");
        var sink=DecorativeCabinet(legacyProps,"Cabinet_Base_Sink_01",new Vector3(-117.48f,709.20f,25.97f));
        var cabinet=DecorativeCabinet(legacyProps,"Cabinet_Base_DD_01",new Vector3(-117.48f,709.20f,26.80f));
        var toilet=DecorativeCabinet(legacyProps,"Toilet_Apt_01",new Vector3(-112.00f,709.23f,20.73f));
        var corner=room.Find("Walls/glass_panel_1_corner");
        var originalEast=room.Find("Walls").Cast<Transform>().Where(t=>t.name.StartsWith("glass_panel_1",StringComparison.Ordinal) &&
            !t.name.EndsWith("corner",StringComparison.Ordinal) && Mathf.Abs(t.position.x+110.14f)<.2f).ToArray();
        bool verifiedGlass=corner && originalEast.Length>=3 && originalEast.All(x=>x.GetComponentsInChildren<Collider>().Any(c=>c.enabled&&!c.isTrigger));
        // Retire both full third-party kitchen units, including their decorative drawer animations;
        // never leave invisible blockers, orphan the mesh, or disable non-art game objects.
        var swapped = new List<GameObject> {ceiling.gameObject,internalWall.gameObject,externalWall.gameObject,sink,cabinet,toilet};
        if(swapped.Any(g=>!g.activeSelf)) throw new InvalidOperationException("F61 unchanged source modules required before retrofit.");
        var rampAsset=Model("HF15_ConferenceRise");
        var tableAsset=Model("HF05_ConferenceSpine");
        var facade=Model("HF01_FacadeBay");
        var access=Model("HF12_AccessPedestal");
        var slate=Material("Charcoal");var brass=Material("Champagne");var dark=Material("Anodised");var amber=Material("Amber");
        var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if(!font) throw new InvalidOperationException("Missing project lettering font.");
        var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        const int mask=Physics.DefaultRaycastLayers;
        bool added=!NavMesh.SamplePosition(navigationRoot,out _,.55f,filter);
        if(added)surface.AddData();
        GameObject root=null;
        try
        {
            var ph=scene.GetPhysicsScene();
            Physics.SyncTransforms();
            Bounds shellOld=Bounding(internalWall.GetComponentsInChildren<Renderer>(true)
                .Concat(externalWall.GetComponentsInChildren<Renderer>(true)));
            if(shellOld.size.z<1.8f || shellOld.size.z>4.5f || shellOld.size.x>1f)
                throw new InvalidOperationException($"Unexpected paired wall footprint {shellOld}.");
            // Preserve all neighboring walls. Rebuild only the two legacy filler panels
            // as lintel/jambs around a 1.62m clear access aperture.
            foreach(var item in swapped) item.SetActive(false);
            root=new GameObject(Stage);SceneManager.MoveGameObjectToScene(root,scene);
            Physics.SyncTransforms();
            float portZ=FindPortal(ph,shellOld,report);
            var west=new Vector3(-119.14f,F,portZ);
            var east=new Vector3(-116.88f,F,portZ);
            west.y=Floor(ph,west); east.y=Floor(ph,east);
            if(Mathf.Abs(west.y-east.y)>.15f) throw new InvalidOperationException("F61 doorway would need an unplanned vertical connection.");
            float slab=(west.y+east.y)*.5f;
            Threshold(root.transform,west,east,brass);
            float low=portZ-.81f,high=portZ+.81f,thick=Mathf.Clamp(shellOld.size.x,.22f,.4f);
            Span(root.transform,"Portal / south jamb",PortX,slab,shellOld.min.z,low,thick,dark);
            Span(root.transform,"Portal / north jamb",PortX,slab,high,shellOld.max.z,thick,dark);
            PanelBox(root.transform,"Portal / lintel",new Vector3(PortX,slab+2.0f,portZ),new Vector3(thick,.104f,1.65f),dark);
            foreach(float side in new[]{-1f,1f})
                PanelBox(root.transform,"Portal / illuminated metal reveal",new Vector3(PortX-.205f,slab+.01f,portZ+side*.845f),
                    new Vector3(.035f,1.985f,.055f),brass);
            CopyBox(root.transform,"Portal / warm service beacon",new Vector3(PortX-.232f,slab+1.93f,portZ-.54f),new Vector3(.041f,.029f,.25f),amber,false);
            Physics.SyncTransforms();
            Walk(ph,west,east,.28f,true);

            // The western seam, original door, and lower route remain grounded and
            // separate from the optional east-wall ascent.
            var departureInside=new Vector3(-116.53f,F,24.17f);
            var transferFoot=ChooseFoot(ph,legacyEnemies,new[]{
                new Vector3(-115.92f,F,25.89f),new Vector3(-115.84f,F,25.55f),new Vector3(-116.37f,F,25.82f),
                new Vector3(-115.62f,F,26.01f),new Vector3(-116.64f,F,25.51f)},.23f,1.6f);
            Walk(ph,east,new Vector3(-116.74f,F,25.60f),.27f,true);
            Walk(ph,new Vector3(-116.74f,F,25.60f),departureInside,.27f,true);
            // Upper corridor shelter is constrained to room-local bays. Never clip an
            // authored locker/door, fit with avatar eye clearance across the entire incline.
            var site=FitRamp(ph,legacyEnemies,report);
            if(!site.HasValue && verifiedGlass)
            {
                // The verified exterior windows and their physics stay. Only this known
                // L-shaped internal washroom divider may be retired. Both rails and high
                // exterior bulkhead below are solid before the raised walk is accepted.
                corner.gameObject.SetActive(false);swapped.Add(corner.gameObject);Physics.SyncTransforms();
                report?.WriteLine("F61 retired interior washroom glass divider; three independent exterior colliders kept.");
                site=FitRamp(ph,legacyEnemies,report);
            }
            if(!site.HasValue)throw new InvalidOperationException("F61 safe raised structure fit not found, old scene retained.");
            var rampBase=site.Value.Base;
            var yaw=site.Value.Yaw;
            Vector3 ascent=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var ramp=Mount(root.transform,rampAsset,"Optional raised lookout",rampBase,yaw);
            ConfigureRamp(ramp.transform);
            var roofBottom=F+3.57f;
            PanelBox(root.transform,"High room / raised insulated ceiling",new Vector3(-114.03f,roofBottom,24.21f),
                new Vector3(7.92f,.158f,8.05f),slate);
            foreach(float x in new[]{-117.92f,-110.16f})
                PanelBox(root.transform,"High room / north tower bulkhead",new Vector3(x,F+2.04f,24.21f),
                    new Vector3(.085f,1.59f,8.02f),dark);
            foreach(float z in new[]{20.25f,28.22f})
                PanelBox(root.transform,"High room / acoustic bulkhead",new Vector3(-114.03f,F+2.04f,z),
                    new Vector3(7.92f,1.59f,.085f),slate);
            Physics.SyncTransforms();
            for(int i=1;i<=16;i++)
            {
                float offset=(Run+Landing-.43f)*i/16f;
                Vector3 p=rampBase+ascent*offset+Vector3.up*(Mathf.Min(1,offset/Run)*Rise);
                var contact=Floor(ph,p);
                if(Mathf.Abs(p.y-contact)>.08f || !Clear(ph,new Vector3(p.x,contact+.058f,p.z),.27f,1.73f))
                    throw new InvalidOperationException($"F61 optional gallery ramp not safely walkable at {p:F2}.");
            }

            // Preserve existing glass collision, use the authored HF01 mullions on its inner face.
            for(int i=0;i<4;i++)
            {
                var frame=Mount(root.transform,facade,"Skyline / retained collision with new mullions",
                    new Vector3(-128.12f+2.485f*i,708.8f,40.86f),180);
                frame.transform.localScale=new Vector3(1,.68f,.78f);
            }

            // Table stays optional as scenery, but this pass only succeeds if clear lower
            // facing room space accepts the complete hero footprint, not through old cabinetry.
            bool table=false;
            foreach (var pair in new[]{
                (new Vector3(-114.02f,F,25.38f),0f),(new Vector3(-114.34f,F,27.0f),0f),
                (new Vector3(-114.65f,F,25.38f),90f),(new Vector3(-114.65f,F,26.3f),90f),
                (new Vector3(-114.15f,F,24.67f),0f),(new Vector3(-114.72f,F,24.54f),90f)})
            {
                var fp=pair.Item1;fp.y=Floor(ph,fp);
                var center=fp+Vector3.up*.63f;
                if(legacyEnemies.Any(e=>new Vector2(e.x-fp.x,e.z-fp.z).magnitude < 1.42f) ||
                    ph.OverlapBox(center,new Vector3(1.43f,.57f,.55f),new Collider[1],Quaternion.Euler(0,pair.Item2,0),mask,QueryTriggerInteraction.Ignore)>0)
                    continue;
                var hero=Mount(root.transform,tableAsset,"Central walnut conference table / close combat flank",fp,pair.Item2+180f);
                hero.transform.localScale=Vector3.one*.81f;
                var cover=hero.AddComponent<BoxCollider>();cover.center=new Vector3(0,.416f,0);cover.size=new Vector3(3.43f,.83f,1.23f);
                table=true;
                Practical(root.transform,new Vector3(fp.x,fp.y+2.64f,fp.z+.42f),fp+Vector3.up*.80f,new Color(.58f,.77f,1),2.6f,3.8f);
                break;
            }
            if(!table)
                throw new InvalidOperationException("F61 meeting table has no nonintersecting space away from existing enemy spawn markers.");
            var mainP=transferFoot; mainP.y=Floor(ph,mainP);
            Vector3 facing=Vector3.left;
            var stance=mainP+facing*.87f;
            if(!Clear(ph,stance,.28f,1.65f))
            {
                facing=Vector3.back;stance=mainP+facing*.87f;
                if(!Clear(ph,stance,.28f,1.65f)) throw new InvalidOperationException("F61 transfer reader lacks a verified lower-aisle stance.");
            }
            Walk(ph,east,stance,.26f,true);
            var newPanel=Reader(root.transform,access,font,mainP,facing);
            // The authored release/route board lives on the lower route. The balcony
            // is never a mandatory goal or the only way to clear a combatant.
            TMP(root.transform,font,new Vector3(PortX-.26f,slab+1.92f,portZ),Quaternion.LookRotation(Vector3.right),
                "NORTH CONFERENCE / TRANSFER",new Color(.66f,.96f,1),.31f);
            TMP(root.transform,font,rampBase-ascent*.15f+Vector3.up*.53f,Quaternion.Euler(0,yaw,0),
                "OVERLOOK / OPTIONAL",new Color(.66f,.96f,1),.29f);
            Practical(root.transform,new Vector3(PortX-.31f,slab+1.88f,portZ),new Vector3(east.x,slab+1f,east.z),
                new Color(.23f,.69f,1f),2.1f,4f);
            bool kitchenPlaced=false;
            foreach(var spot in new[]{(new Vector3(-136.8f,F,40.34f),180f),(new Vector3(-133.7f,F,39.83f),180f),
                (new Vector3(-137.83f,F,40.36f),180f),(new Vector3(-134.66f,F,40.34f),180f),
                (new Vector3(-139.25f,F,36.39f),90f),(new Vector3(-139.47f,F,38.67f),90f),
                (new Vector3(-133.01f,F,35.8f),-90f),(new Vector3(-135.15f,F,33.76f),0f)})
            {
                if(!SafeGround(ph,spot.Item1,.30f,1.52f,legacyEnemies))continue;
                var lounge=spot.Item1;lounge.y=Floor(ph,lounge);
                var rotation=Quaternion.Euler(0,spot.Item2,0);
                if(ph.OverlapBox(lounge+Vector3.up*.67f,new Vector3(.84f,.62f,.397f),new Collider[1],rotation,mask,QueryTriggerInteraction.Ignore)>0)
                    continue;
                var kitchen=Mount(root.transform,Model("HF10_ShiftGalley"),"Shift quarters / amber galley",lounge,spot.Item2);
                kitchen.transform.localScale=Vector3.one*.86f;
                Practical(root.transform,lounge+Vector3.up*1.82f+rotation*Vector3.forward*.72f,lounge+Vector3.up*.79f,
                    new Color(1f,.57f,.23f),2.6f,3);
                report?.WriteLine($"F61 replacement galley placed at bedroom {lounge:F2}");kitchenPlaced=true;break;
            }
            if(!kitchenPlaced) report?.WriteLine("F61 galley postponed: old worker room has no verified full hero footprint (capsule remains).");
            Vector3 inNav=Nearest(east,filter,.78f),outNav=Nearest(west,filter,.78f);
            Nearest(departureInside,filter,1.0f);
            var arrival=Nearest(navigationRoot,filter,.7f);
            if(!Connected(arrival,outNav,filter) || !Connected(inNav,Nearest(stance,filter,.85f),filter) ||
                !Connected(inNav,Nearest(departureInside,filter,1.0f),filter))
                throw new InvalidOperationException("F61 conference lower path disconnected from existing stations.");
            var linkGO=new GameObject("F61 / open threshold navigation");linkGO.transform.SetParent(root.transform,false);
            linkGO.transform.position=(outNav+inNav)*.5f;
            var link=linkGO.AddComponent<NavMeshLink>();
            link.agentTypeID=surface.agentTypeID;link.startPoint=outNav-linkGO.transform.position;
            link.endPoint=inNav-linkGO.transform.position;link.width=1.52f;link.bidirectional=true;
            Physics.SyncTransforms();
            Walk(ph,west,east,.28f,true);
            Walk(ph,new Vector3(-116.74f,F,25.60f),departureInside,.27f,true);
            gate.BindConference(newPanel); PhysicalType.Conference(root.transform,report);
            EditorUtility.SetDirty(gate); EditorUtility.SetDirty(episode);
            report?.WriteLine($"F61 CONFERENCE PASS: original lower door {departureInside:F2}, new 1.62 m port {west:F2}->{east:F2}, lower transfer {mainP:F2}, 1.05 m rise / 4.12 m ascent at {rampBase:F2}; optional route, capsule and facade, roster preserved ({legacyEnemies.Length}).");
            return true;
        }
        catch
        {
            if(root) Object.DestroyImmediate(root);
            foreach(var source in swapped) source.SetActive(true);
            Physics.SyncTransforms();
            throw;
        }
        finally { if(added) surface.RemoveData(); }
    }

    private static GameObject DecorativeCabinet(Transform root,string label,Vector3 expected)
    {
        var c=root.GetComponentsInChildren<Transform>(true).SingleOrDefault(t=>t.name==label &&
            t.GetComponentsInChildren<Collider>(true).Any(m=>Vector3.Distance(m.bounds.center,expected)<.48f));
        if(!c)throw new InvalidOperationException($"F61 legacy {label} no longer matches the audited blocker.");
        if(c.GetComponentsInChildren<MonoBehaviour>(true).Any(x=>x!=null &&
            !(x.GetType().Name.StartsWith("openclose",StringComparison.OrdinalIgnoreCase)||
              x.GetType().Name.StartsWith("Drawer_Pull",StringComparison.OrdinalIgnoreCase))))
            throw new InvalidOperationException($"F61 {label} has non-furniture behaviour; refusing to remove it.");
        return c.gameObject;
    }

    private static float FindPortal(PhysicsScene ph,Bounds shell,TextWriter report)
    {
        var widthMin=shell.min.z+.82f; var widthMax=shell.max.z-.82f;
        foreach(float z in new[]{PortZ,26.12f,26.18f,26.22f,26.02f,25.99f,26.31f,26.43f})
        {
            if(z<widthMin||z>widthMax) continue; // Do not change adjacent wall coverage.
            var west=new Vector3(-119.14f,F,z);var east=new Vector3(-116.88f,F,z);
            try{west.y=Floor(ph,west);east.y=Floor(ph,east);}catch(InvalidOperationException){continue;}
            string blocked=null;
            for(int i=0;i<=16;i++)
            {
                blocked=Blocker(ph,Vector3.Lerp(west,east,i/16f),.28f,.28f,1.66f);
                if(blocked!=null)break;
            }
            if(blocked==null){report?.WriteLine($"F61 portal center Z={z:F2} clears left-over source geometry"); return z;}
            report?.WriteLine($"F61 port {z:F2} blocked by {blocked}");
        }
        throw new InvalidOperationException($"No safe center through paired shell {shell}; checked existing colliders are logged.");
    }

    private readonly struct DeckSite
    {
        public readonly Vector3 Base;
        public readonly float Yaw;
        public DeckSite(float x,float z,float yaw) {Base=new Vector3(x,F,z);Yaw=yaw;}
        public DeckSite(Vector3 origin,float yaw) {Base=origin;Yaw=yaw;}
    }

    private static DeckSite? FitRamp(PhysicsScene ph,Vector3[] enemies,TextWriter report)
    {
        var candidates=new List<DeckSite>();
        foreach(float x in new[]{-111.38f,-111.74f,-112.03f,-112.34f,-111.27f,-112.62f})
        foreach(float z in new[]{21.29f,21.13f,21.45f})
            candidates.Add(new DeckSite(x,z,0));
        foreach(float x in new[]{-111.38f,-111.81f,-112.29f})
        foreach(float z in new[]{27.45f,27.61f,27.84f})
            candidates.Add(new DeckSite(x,z,180));
        foreach(float z in new[]{27.09f,27.37f,21.29f,21.48f})
        {
            candidates.Add(new DeckSite(-116.98f,z,90));candidates.Add(new DeckSite(-110.83f,z,-90));
        }
        foreach(DeckSite slot in candidates)
        {
            var p=slot.Base;
            var rot=Quaternion.Euler(0,slot.Yaw,0);var dir=rot*Vector3.forward; var xAxis=rot*Vector3.right;
            if(!SafeGround(ph,p,.56f,1.68f,enemies))
            {report?.WriteLine($"F61 ramp start {p:F2}/{slot.Yaw} not grounded/clear: {Blocker(ph,p,.56f,.56f,1.68f)}");continue;}
            p.y=Floor(ph,p);
            bool valid=true;
            for(int i=1;i<=16 && valid;i++)
            {
                float k=(Run+Landing-.34f)*i/16f;
                float zRise=Mathf.Min(1,k/Run)*Rise;
                Vector3 sample=p+dir*k+Vector3.up*zRise;
                var blockage=Blocker(ph,sample,.89f,.16f,1.72f,rot);
                if(blockage!=null || enemies.Any(e=>Mathf.Abs(Vector3.Dot(e-sample,xAxis))<1.07f && Mathf.Abs(Vector3.Dot(e-sample,dir))<.43f))
                {valid=false;report?.WriteLine($"F61 ramp {p:F2}/{slot.Yaw} obstructed at {sample:F2}: {blockage??"legacy enemy spawn"}");}
            }
            if(valid)return new DeckSite(p,slot.Yaw);
        }
        return null;
    }

    private static void Threshold(Transform root,Vector3 west,Vector3 east,Material alloy)
    {
        var ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);ramp.name="Conference port / grounded machined sill";
        ramp.transform.SetParent(root,true);
        var vector=east-west; var right=vector.normalized;
        var rotation=Quaternion.LookRotation(Vector3.forward,Vector3.Cross(Vector3.forward,right));
        ramp.transform.SetPositionAndRotation((west+east)*.5f-rotation*Vector3.up*.015f,rotation);
        ramp.transform.localScale=new Vector3(vector.magnitude+.022f,.062f,1.57f);
        ramp.layer=LayerMask.NameToLayer("Walkable");ramp.GetComponent<MeshRenderer>().sharedMaterial=alloy;
    }

    private static void ConfigureRamp(Transform root)
    {
        const float width=1.86f;
        float len=Mathf.Sqrt(Run*Run+Rise*Rise);
        float angle=Mathf.Atan2(Rise,Run)*Mathf.Rad2Deg;
        var q=Quaternion.Euler(-angle,0,0);
        Vector3 top=new Vector3(0,Rise*.5f+.009f,Run*.5f);
        Col(root,"Overlook / sloped load bearing deck",top-q*Vector3.up*.054f,new Vector3(width,.108f,len),q);
        Col(root,"Overlook / upper balcony",new Vector3(0,Rise-.05f,Run+Landing*.5f),new Vector3(width,.114f,Landing),Quaternion.identity);
        for(int i=-1;i<=1;i+=2)
        {
            Col(root,"Overlook / slope rail",new Vector3(i*.93f,Rise*.5f+.39f,Run*.5f),new Vector3(.062f,1.28f,len),q);
            Col(root,"Overlook / balcony rail",new Vector3(i*.93f,Rise+.49f,Run+Landing*.5f),
                new Vector3(.065f,1.09f,Landing),Quaternion.identity);
        }
        Col(root,"Overlook / end rail",new Vector3(0,Rise+.48f,Run+Landing-.05f),new Vector3(1.86f,1.09f,.072f),Quaternion.identity);
    }
    private static void Col(Transform root,string n,Vector3 xyz,Vector3 size,Quaternion q)
    {
        var g=new GameObject(n,typeof(BoxCollider));g.transform.SetParent(root,false);g.transform.localPosition=xyz;
        g.transform.localRotation=q;g.layer=LayerMask.NameToLayer(n.Contains("deck")||n.Contains("balcony")&&!n.Contains("rail") ? "Walkable" : "Obstacle");
        g.GetComponent<BoxCollider>().size=size;
    }

    private static HighFloorClearance.Panel Reader(Transform root,GameObject model,TMP_FontAsset font,Vector3 point,Vector3 facing)
    {
        var panel=new GameObject("F61 / Conference transfer");panel.transform.SetParent(root,false);
        panel.transform.SetPositionAndRotation(point+Vector3.up*1.27f+facing*.14f,Quaternion.LookRotation(facing));
        var physical=Mount(panel.transform,model,"F61 conference transfer terminal",point,panel.transform.eulerAngles.y);
        foreach(var c in physical.GetComponentsInChildren<Collider>(true))c.enabled=false;
        var touch=panel.AddComponent<BoxCollider>();touch.isTrigger=true;touch.size=new Vector3(.36f,.42f,.20f);
        var xri=panel.AddComponent<XRSimpleInteractable>();if(!xri.colliders.Contains(touch))xri.colliders.Add(touch);
        TMP(panel.transform,font,panel.transform.position+panel.transform.up*.33f+facing*.036f,
            Quaternion.LookRotation(-facing),"CONFERENCE TRANSFER",new Color(.55f,1f,.91f),.36f);
        var text=TMP(panel.transform,font,panel.transform.position+panel.transform.up*.257f+facing*.04f,
            Quaternion.LookRotation(-facing),"ROUTE CLEARANCE REQUIRED",new Color(.85f,.97f,1),.27f);
        return new HighFloorClearance.Panel {interactable=xri,status=text};
    }

    private static void Walk(PhysicsScene ph,Vector3 a,Vector3 b,float body,bool requireFloor)
    {
        for(int i=0,n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.19f));i<=n;i++)
        {
            var p=Vector3.Lerp(a,b,i/(float)n);
            float y=Floor(ph,p);
            if(requireFloor && Mathf.Abs(y-p.y)>.23f)throw new InvalidOperationException($"F61 walking route discontinuity at {p:F2}");
            p.y=y;
            string blocked=Blocker(ph,p,body,body,1.66f);
            if(blocked!=null)throw new InvalidOperationException($"F61 walking route intersects {blocked} at {p:F2}");
        }
    }

    private static Vector3 ChooseFoot(PhysicsScene ph,Vector3[] enemies,Vector3[] candidates,float r,float h)
    {
        foreach(var p in candidates)if(SafeGround(ph,p,r,h,enemies))return p;
        throw new InvalidOperationException("No safely grounded Lower transfer terminal site.");
    }

    private static bool SafeGround(PhysicsScene ph,Vector3 p,float r,float height,Vector3[] enemies)
    {
        if(!ph.Raycast(p+Vector3.up*.27f,Vector3.down,out var h,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
           h.normal.y<.81f || Mathf.Abs(h.point.y-p.y)>.18f ||
           enemies.Any(e=>Vector2.Distance(new Vector2(e.x,e.z),new Vector2(p.x,p.z))<r+.43f))return false;
        return Clear(ph,h.point,r,height);
    }

    private static float Floor(PhysicsScene ph,Vector3 p)
    {
        if(!ph.Raycast(p+Vector3.up*.24f,Vector3.down,out var h,.73f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
           h.normal.y<.82f) throw new InvalidOperationException($"No floor under {p:F2}.");
        return h.point.y;
    }

    private static bool Clear(PhysicsScene ph,Vector3 baseP,float r,float height)
       => ph.OverlapBox(baseP+Vector3.up*(height*.5f+.039f),new Vector3(r,height*.5f,r),new Collider[1],
           Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)==0;

    private static string Blocker(PhysicsScene ph,Vector3 p,float x,float z,float height,Quaternion? yaw=null)
    {
        var buffer=new Collider[8];
        int n=ph.OverlapBox(p+Vector3.up*(height*.5f+.045f),new Vector3(x,height*.5f,z),buffer,
            yaw??Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        if(n==0)return null;
        return string.Join(", ",buffer.Take(n).Where(c=>c).Select(c=>c.transform.parent?.name+"/"+c.name+" "+c.bounds));
    }

    private static bool Connected(Vector3 a,Vector3 b,NavMeshQueryFilter f)
    {
        var p=new NavMeshPath();
        return NavMesh.CalculatePath(a,b,f,p)&&p.status==NavMeshPathStatus.PathComplete;
    }

    private static Vector3 Nearest(Vector3 p,NavMeshQueryFilter f,float r)
    {
        if(!NavMesh.SamplePosition(p,out var hit,r,f)||Mathf.Abs(hit.position.y-p.y)>.28f)
            throw new InvalidOperationException($"F61 no matching old floor NavMesh at {p:F2}.");
        return hit.position;
    }

    private static Bounds Bounding(IEnumerable<Renderer> source)
    {
        using var e=source.GetEnumerator();
        if(!e.MoveNext())throw new InvalidOperationException("No source facade renderer bounds");
        var b=e.Current.bounds;while(e.MoveNext())b.Encapsulate(e.Current.bounds);return b;
    }
    private static void Span(Transform root,string name,float x,float y,float a,float b,float t,Material mat)
    {
        if(b-a>.025f)PanelBox(root,name,new Vector3(x,y,(a+b)*.5f),new Vector3(t,2.1f,b-a),mat);
    }
    private static void PanelBox(Transform root,string n,Vector3 lower,Vector3 size,Material mat)
        => CopyBox(root,n,lower,size,mat,true);
    private static void CopyBox(Transform root,string n,Vector3 lower,Vector3 size,Material mat,bool solid)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(root,true);
        g.transform.position=lower+Vector3.up*size.y*.5f;g.transform.localScale=size;
        g.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if(!solid)g.GetComponent<Collider>().enabled=false; else g.layer=LayerMask.NameToLayer("Obstacle");
    }
    private static GameObject Mount(Transform root,GameObject src,string label,Vector3 p,float yaw)
    {
        var mount=new GameObject(label);mount.transform.SetParent(root,false);
        mount.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        PrefabUtility.InstantiatePrefab(src,mount.transform);
        return mount;
    }
    private static void RestoreImportBasis(Transform stage,TextWriter report)
    {
        var names=new HashSet<string>(StringComparer.Ordinal){"Optional raised lookout","Skyline / retained collision with new mullions",
            "Central walnut conference table / close combat flank","F61 conference transfer terminal","Shift quarters / amber galley"};
        var legacy=stage.GetComponentsInChildren<Transform>(true).Where(t=>names.Contains(t.name) &&
            PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)!=null).ToArray();
        if(legacy.Length==0)return; // Already migrated / built with wrappers.
        foreach(var visual in legacy)
        {
            var src=PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject);
            if(!src)throw new InvalidOperationException("Missing HF native model import during migration.");
            var parent=visual.parent;
            var mount=new GameObject(visual.name).transform;
            mount.SetParent(parent,false);mount.SetSiblingIndex(visual.GetSiblingIndex());
            mount.localPosition=visual.localPosition;mount.localRotation=visual.localRotation;mount.localScale=visual.localScale;
            // Physics is level geometry (local meter axes), not the Blender model's Z-up
            // axis. Preserve the existing world poses of all generated ramp colliders.
            var outsideChildren=visual.Cast<Transform>().Where(t=>PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)==null).ToArray();
            foreach(var child in outsideChildren) child.SetParent(mount,true);
            foreach(var box in visual.GetComponents<BoxCollider>().Where(PrefabUtility.IsAddedComponentOverride).ToArray())
            {
                var replacement=mount.gameObject.AddComponent<BoxCollider>();
                EditorUtility.CopySerialized(box,replacement);Object.DestroyImmediate(box);
            }
            mount.gameObject.layer=visual.gameObject.layer;
            visual.SetParent(mount,false);visual.localPosition=src.transform.localPosition;
            visual.localRotation=src.transform.localRotation;visual.localScale=src.transform.localScale;
            visual.name=src.name;
        }
        Physics.SyncTransforms();
        var ramp=stage.Cast<Transform>().Single(x=>x.name=="Optional raised lookout");
        var rampBounds=Bounding(ramp.GetComponentsInChildren<Renderer>(true));
        if(rampBounds.size.z<6.55f || rampBounds.size.y<1.96f ||
            ramp.GetComponentsInChildren<BoxCollider>(true).Length<7)
            throw new InvalidOperationException($"F61 visual/physical deck failed native-basis migration: {rampBounds}");
        foreach(var frame in stage.Cast<Transform>().Where(x=>x.name=="Skyline / retained collision with new mullions"))
        {
            var b=Bounding(frame.GetComponentsInChildren<Renderer>(true));
            if(b.size.y<1.85f||b.size.z>.48f)throw new InvalidOperationException($"F61 panorama mullion native-basis migration failed: {b}");
        }
        report?.WriteLine($"F61 visual-only import fix: {legacy.Length} native FBX mounts, conference deck {rampBounds.size:F2} m; collider placements preserved.");
    }

    private static TextMeshPro TMP(Transform root,TMP_FontAsset font,Vector3 p,Quaternion rot,string value,Color color,float size)
    {
        var g=new GameObject("F61 / "+value,typeof(TextMeshPro));g.transform.SetParent(root,true);g.transform.SetPositionAndRotation(p,rot);
        var t=g.GetComponent<TextMeshPro>();t.font=font;t.text=value;t.color=color;t.fontSize=size;
        t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(1.6f,.2f);t.textWrappingMode=TextWrappingModes.NoWrap;
        return t;
    }
    private static void Practical(Transform root,Vector3 origin,Vector3 target,Color c,float power,float range)
    {
        var l=new GameObject("F61 / Local bounced practical",typeof(Light)).GetComponent<Light>();
        l.transform.SetParent(root,true);l.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(target-origin));
        l.type=LightType.Spot;l.spotAngle=84;l.innerSpotAngle=54;l.range=range;l.color=c;l.intensity=power;l.shadows=LightShadows.None;
    }
    private static GameObject Model(string n)=>AssetDatabase.LoadAssetAtPath<GameObject>(Art+n+".fbx")
        ?? throw new InvalidOperationException("Missing authored "+n);
    private static Material Material(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Art+"HF_"+n+".mat")
        ?? throw new InvalidOperationException("Missing HighFloor PBR finish "+n);
    private static Transform Find(Scene s,string name)=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
        .FirstOrDefault(t=>t.name==name);
    private static T Get<T>(Scene s) where T:Component => s.GetRootGameObjects()
        .SelectMany(r=>r.GetComponentsInChildren<T>(true)).FirstOrDefault();
}