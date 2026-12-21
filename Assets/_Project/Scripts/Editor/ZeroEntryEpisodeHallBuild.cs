using System;
using System.IO;
using System.Linq;

using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object=UnityEngine.Object;

public static partial class ZeroEntryEpisodeBuild
{
    const string HallRootName = "EN-07 / sorting hall and baggage flank";

    public static void ApplySortingHall(Scene scene, TextWriter report)
    {
        if (!scene.isLoaded || scene.name != SceneName || scene != SceneManager.GetActiveScene())
            throw new InvalidOperationException("The saved first floor must be active.");
        var roots = scene.GetRootGameObjects();
        var episodeRoot = roots.Single(r => r.name == EpisodeRoot);
        if (episodeRoot.transform.Cast<Transform>().Any(t=>t.name==HallRootName))
        {
            ValidateSortingHall(episodeRoot,report);
            return;
        }
        var artRoot = roots.Single(r => r.name == ArtStage);
        var manager = One<LevelManager>(roots);
        var player = One<PlayerHealth>(roots);
        var surface = One<NavMeshSurface>(roots);
        if (!surface.navMeshData) throw new InvalidDataException("Missing baked first-floor NavMesh.");
        if (NavMesh.CalculateTriangulation().indices.Length==0) surface.AddData();
        Physics.SyncTransforms();
        var filter = new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        if(!NavMesh.SamplePosition(player.transform.position,out var from,2f,filter))
            throw new InvalidDataException("First-floor spawn misses baked NavMesh.");
        var survey=new Survey(scene,filter,from.position);
        var roster=manager.enemies.Where(a=>a).Select(a=>a.transform.position).ToArray();
        var relay=Required(episodeRoot.transform,"B / manual service release");
        var spawnA=Required(episodeRoot.transform,"Spawn / CLAIM A / sorting counter");
        var spawnB=Required(episodeRoot.transform,"Spawn / DISPATCH B / service hatch");
        var claimA=Required(episodeRoot.transform,"CLAIM A / sorting counter");
        var claimB=Required(episodeRoot.transform,"DISPATCH B / service hatch");
        var original=roster.Concat(new[]{claimA.position,claimB.position,spawnA.position,spawnB.position}).ToArray();
        var turret=MustLoad<GameObject>(Enemy+"EnemyWithPistol2.prefab");
        if(!turret.GetComponentInChildren<EnemyHealth>(true)) throw new InvalidDataException("Sorting lookout prefab lacks health.");

        var main=survey.Find(new Vector3(27.30f,-189.23f,-20.01f),"sorting lane A",.32f,6,
            p=>p.x>25.4f&&p.x<29.1f&&p.z>-20.65f&&p.z<-18.8f);
        var side=survey.Find(new Vector3(28.70f,-189.29f,-26.12f),"baggage flank B",.32f,6,
            p=>p.x>26.9f&&p.x<29.8f&&p.z>-27.55f&&p.z<-24.95f);
        if((main-side).sqrMagnitude<23f)throw new InvalidDataException("Sorting approaches collapsed onto the same lane.");
        var watch=survey.Find(new Vector3(36.15f,-189.25f,-23.70f),"central sorting overwatch",.36f,7,
            p=>p.x>33.2f&&p.x<39.0f&&p.z>-25.7f&&p.z<-20.6f&&AwayFrom(p,original,2.4f)&&
                NavMesh.SamplePosition(p,out var nav,.35f,filter)&&Vector3.ProjectOnPlane(nav.position-p,Vector3.up).sqrMagnitude<.034f);
        var booth=survey.Find(new Vector3(38.1f,-189.20f,-20.4f),"guard booth interior",.98f,7,
            p=>p.x>35.55f&&p.x<39.45f&&p.z>-23.9f&&p.z<-18.65f&&AwayFrom(p,original,1.42f)&&AwayFrom(p,new[]{watch},1.60f));
        var conveyor=survey.Find(new Vector3(31.46f,-189.27f,-20.96f),"hall conveyor divider",.70f,7,
            p=>p.x>29.55f&&p.x<34.5f&&p.z>-23.4f&&p.z<-19.4f&&AwayFrom(p,original,1.72f)&&AwayFrom(p,new[]{watch,booth,main,side},1.72f));
        var cargoA=survey.Find(new Vector3(33.52f,-189.22f,-17.35f),"cargo cover A",.60f,5,
            p=>p.x>30.45f&&p.z>-19.1f&&AwayFrom(p,original,1.45f)&&AwayFrom(p,new[]{conveyor,booth,main},1.55f));
        var cargoB=survey.Find(new Vector3(33.40f,-189.31f,-26.08f),"cargo cover B",.60f,5,
            p=>p.x>31.5f&&p.z<-24.2f&&AwayFrom(p,original,1.35f)&&AwayFrom(p,new[]{watch,side,conveyor,booth},1.54f));
        var wickets=survey.Find(new Vector3(22.65f,-189.20f,-16.98f),"turnstile pocket",.41f,6,
            p=>p.x>22.35f&&p.x<24.75f&&p.z>-18.6f&&p.z<-16.65f);
        var laneBarrier=survey.Find(main+new Vector3(.82f,0f,-1.47f),"mobile lane divider",.35f,5,
            p=>p.x>25f&&p.x<28.9f&&p.z>-22.1f&&p.z<-17.4f&&AwayFrom(p,new[]{main,side,conveyor},1.12f));

        var intakeA=Required(artRoot.transform,"Panel A / Inspection");
        var intakeB=Required(artRoot.transform,"Panel B / Service");
        var cassetteOrigin=Required(episodeRoot.transform,"Cassette home");
        var cassetteObject=Required(episodeRoot.transform,"Amber scan cassette / grab");
        var pickupLabel=Required(episodeRoot.transform,"Marker / SORT B");
        var scanner=episodeRoot.GetComponentsInChildren<EntryCassetteSocket>(true).Single();
        var quickPanel=new Vector3(23.86f,intakeA.position.y,-19.92f);
        var issueFoot=survey.Find(new Vector3(23.82f,-189.33f,-21.57f),"near cassette issue desk",.34f,4,
             p=>p.x>23.44f&&p.x<24.15f&&p.z>-22.0f&&p.z<-21.16f);
        var issueCassette=issueFoot+new Vector3(.03f,.942f,0f);
        survey.RequireReach(quickPanel+Vector3.up*.14f,"near A selector");
        survey.RequireReach(issueCassette,"near A cassette");
        var nearClaim=survey.Find(watch+new Vector3(-1.34f,0f,-.58f),"near side A transit",.39f,5,
            p=>p.x>33.45f&&p.x<36.25f&&p.z>-25.05f&&p.z<-22.3f&&
                AwayFrom(p,roster,1.35f)&&AwayFrom(p,new[]{watch,conveyor,booth,cargoA,cargoB,claimB.position,spawnA.position,spawnB.position},1.36f));
        float walkthroughA=NavWalk(filter,quickPanel,issueCassette,scanner.transform.position,
            main,spawnA.position,watch,nearClaim);
        float walkthroughB=NavWalk(filter,intakeB.position,relay.position,side,spawnB.position,watch,claimB.position);
        report.WriteLine($"Entry hall planned traversal after choosing (pre-carve NavMesh; stage order; no combat time): A {walkthroughA:F1} m; B {walkthroughB:F1} m.");
        if(walkthroughA+.1f>=walkthroughB)
            throw new InvalidDataException("A must beat the untouched baggage flank on measured route length.");

        var root=new GameObject(HallRootName);
        root.transform.SetParent(episodeRoot.transform,false);
        try
        {
            var hall=root.AddComponent<EntrySortingHall>();
            var desk=Dress(root.transform,"Near A / cassette issue desk",Art+"EN07_InspectionDesk.fbx",issueFoot,Vector3.right);
            desk.localScale=new Vector3(.56f,1f,.72f);
            Solid(desk,new Vector3(0f,.85f,0f),new Vector3(1.47f,.065f,.78f),false);
            PlantTaskLight(desk,new Vector3(.22f,1.48f,.17f),new Vector3(.04f,.93f,.04f),new Color(.97f,.72f,.42f),1.25f,1.7f,75f);
            var boothObj=Dress(root.transform,"02 / Guard cabin",Art+"EN07_InspectionBooth.fbx",booth,Vector3.left);
            Solid(boothObj,new Vector3(-1.085f,1.06f,0f),new Vector3(.13f,2.12f,1.51f),false);
            Solid(boothObj,new Vector3(1.085f,1.06f,0f),new Vector3(.13f,2.12f,1.51f),false);
            Solid(boothObj,new Vector3(0f,1.06f,-.743f),new Vector3(2.15f,2.12f,.135f),false);
            Solid(boothObj,new Vector3(.42f,.57f,.746f),new Vector3(1.31f,.99f,.13f),false);
            // The booth interior is decorative but readable; keep AI out of the furniture, not out of the whole passage.
            Carve(boothObj,new Vector3(0f,.6f,0f),new Vector3(2.34f,1.16f,1.63f));
            var lockers = Dress(boothObj,"10 / Inspection lockers",Art+"EN07_PassLockers.fbx",
                boothObj.TransformPoint(new Vector3(.18f,.096f,-.45f)),boothObj.forward);
            lockers.localScale=Vector3.one*.81f;
            const string commonSconce="Assets/_Project/Art/LevelOverhaul/Common/Prefabs/TD14_Sconce.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(commonSconce))
                Dress(boothObj,"Common TD14 / interior sconce",commonSconce,
                    boothObj.TransformPoint(new Vector3(-.57f,1.853f,-.562f)),boothObj.forward);
            PlantTaskLight(boothObj,new Vector3(.46f,1.89f,.40f),new Vector3(.40f,.97f,.28f),new Color(1f,.71f,.40f),3.7f,3.8f,85f);

            var deck=Dress(root.transform,"04 / Hall inline rollers",Art+"EN07_RollerSorter.fbx",
                conveyor,Quaternion.Euler(0,12f,0)*Vector3.forward);
            Solid(deck,new Vector3(0,.41f,0),new Vector3(2.12f,.80f,.91f),true);
            Dress(root.transform,"05 / Motor with service cover",Art+"EN07_BeltServiceDrive.fbx",
                deck.TransformPoint(new Vector3(-.57f,0f,-.57f)),deck.forward);

            var street="Assets/_Project/Art/LevelOverhaul/Street/";
            var boxA=Dress(root.transform,"Cargo / intake lane cover",street+"ST08_TarpFreight.fbx",cargoA,Vector3.back);
            var boxB=Dress(root.transform,"Cargo / baggage flank cover",street+"ST08_TarpFreight.fbx",cargoB,Vector3.left);
            Solid(boxA,new Vector3(0,.36f,0),new Vector3(1.12f,.72f,.81f),true);
            Solid(boxB,new Vector3(0,.36f,0),new Vector3(1.12f,.72f,.81f),true);
            PlantTaskLight(deck,new Vector3(.61f,2.58f,.81f),new Vector3(.68f,.57f,.12f),new Color(.44f,.83f,1f),5.4f,5.3f,79f);
            PlantTaskLight(boxB,new Vector3(-.43f,1.65f,0f),new Vector3(.08f,.48f,0f),new Color(1f,.66f,.32f),3.15f,3.05f,78f);

            Dress(root.transform,"01 / Security turnstile",Art+"EN07_TriarmTurnstile.fbx",wickets,Vector3.right);
            var divider=Dress(root.transform,"11 / Portable lane divider",Art+"EN07_MobileQueueBarrier.fbx",laneBarrier,Vector3.forward);
            Solid(divider,new Vector3(0,.75f,0f),new Vector3(1.50f,.115f,.09f),false);

            var power=Dress(root.transform,"09 / Baggage power isolator",Art+"EN07_WallPowerIsolator.fbx",
                relay.position+new Vector3(-.42f,.72f,-.65f),Vector3.right);
            var shutter=power.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="EN07_WallPowerIsolator_ServiceDoor");
            PlantTaskLight(power,new Vector3(.02f,1.15f,.31f),new Vector3(.035f,.46f,.025f),new Color(1f,.71f,.39f),1.25f,1.6f,73f);

            var sign=Dress(root.transform,"12 / Hung Security panel",Art+"EN07_SecurityHangingSign.fbx",
                new Vector3(25.71f,main.y+2.86f,-18.46f),Vector3.left);
            PlantTaskLight(sign,new Vector3(0,.16f,.31f),new Vector3(0,.20f,0f),new Color(.59f,.88f,1f),.86f,1.12f,84f);

            var quickGuide=LaneGuide(root.transform,"A  /  SORTING INTAKE",main,Vector3.left,new Color(.42f,1f,.92f));
            var sideGuide=LaneGuide(root.transform,"B  /  BAGGAGE FLANK",side,Vector3.forward,new Color(1f,.72f,.31f));
            var post=Anchor(root.transform,"Lookout / shipping actor position",watch,Vector3.ProjectOnPlane(main-watch,Vector3.up));
            var postMark=Anchor(root.transform,"Sorting watch light",watch+Vector3.up*2.15f,Vector3.back);
            PlantTaskLight(postMark,new Vector3(0,.18f,.10f),new Vector3(0,-1.26f,0f),new Color(1f,.39f,.17f),3.1f,2.9f,58f);
            Label(postMark,"Long sightline",postMark.position,Vector3.left,"SORT  /  WATCH POST",
                new Color(1f,.60f,.33f),.60f,2.2f);

            var reserveNode=Anchor(root.transform,"Optional B / field kit",boxB.TransformPoint(new Vector3(0,.82f,.02f)),Vector3.left);
            var reserveView=Dress(reserveNode,"Service field kit",Art+"EN07_SampleCase.fbx",reserveNode.position,Vector3.left);
            reserveView.localScale=Vector3.one*.68f;
            var reserveTap=reserveNode.gameObject.AddComponent<BoxCollider>();reserveTap.center=Vector3.up*.067f;reserveTap.size=new Vector3(.30f,.16f,.24f);
            var reserve=reserveNode.gameObject.AddComponent<XRSimpleInteractable>();
            if(!reserve.colliders.Contains(reserveTap))reserve.colliders.Add(reserveTap);
            Label(reserveNode,"Field kit label",reserveNode.position+new Vector3(-.12f,.23f,0f),Vector3.left,"FIELD KIT  /  +18 HP",
                new Color(1f,.78f,.42f),.53f,1.7f);
            hall.Configure(turret,post,quickGuide.transform,sideGuide.transform,quickGuide,sideGuide,postMark.gameObject,shutter);
            hall.ConfigureReserve(reserve);
            var movePanel=quickPanel-intakeA.position;
            intakeA.position=quickPanel;
            Required(episodeRoot.transform,"Checkpoint / Inspection and service").position=quickPanel;
            Required(episodeRoot.transform,"Marker / A").position+=movePanel+new Vector3(0f,.12f,.37f);
            Required(episodeRoot.transform,"Guide / ENTRY A or B").position+=movePanel+new Vector3(0f,.23f,.57f);
            var moveCassette=issueCassette-cassetteOrigin.position;
            cassetteOrigin.position=issueCassette;
            cassetteObject.position=issueCassette;
            pickupLabel.position+=moveCassette+Vector3.right*.13f;
            pickupLabel.GetComponent<TMPro.TextMeshPro>().text="A  /  CASSETTE ISSUE";
            claimA.position=nearClaim;
            report.WriteLine($"Near A selector {quickPanel:F2}, cassette {issueCassette:F2}, transit {nearClaim:F2}; B unchanged.");
            episodeRoot.GetComponent<EntrySortingEpisode>().ConfigureHall(hall);
            EditorUtility.SetDirty(episodeRoot.GetComponent<EntrySortingEpisode>());
            EditorSceneManager.MarkSceneDirty(scene);
            report.WriteLine($"Entry hall / A {main:F2}, B {side:F2}, shared lookout {watch:F2}, belt {conveyor:F2}, guard booth {booth:F2}; cargo shield A {cargoA:F2} B {cargoB:F2}.");
            ValidateSortingHall(episodeRoot,report);
        }
        catch { Object.DestroyImmediate(root);throw; }
    }

    private static float NavWalk(NavMeshQueryFilter filter,params Vector3[] landmarks)
    {
        float total=0f;
        var path=new NavMeshPath();
        for(int i=1;i<landmarks.Length;i++)
        {
            if(!NavMesh.SamplePosition(landmarks[i-1],out var a,1.45f,filter)||
               !NavMesh.SamplePosition(landmarks[i],out var b,1.45f,filter)||
               !NavMesh.CalculatePath(a.position,b.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidDataException($"Walk survey misses a NavMesh leg: {landmarks[i-1]:F2} -> {landmarks[i]:F2}.");
            var corners=path.corners;
            for(int j=1;j<corners.Length;j++)total+=Vector3.Distance(corners[j-1],corners[j]);
        }
        return total;
    }

    private static void ValidateSortingHall(GameObject episode,TextWriter report)
    {
        var roots=episode.scene.GetRootGameObjects();
        var art=roots.Single(r=>r.name==ArtStage);
        var h=Required(episode.transform,HallRootName);
        if(!h.GetComponent<EntrySortingHall>()||episode.GetComponent<EntrySortingEpisode>().SortingHall!=h.GetComponent<EntrySortingHall>())
            throw new InvalidDataException("Sorting hall should have one encounter controller wired to the episode.");
        var wardrobe=h.GetComponentsInChildren<Transform>(true).Select(t=>t.name).ToArray();
        string[] newlyPlaced={"01 / Security turnstile","02 / Guard cabin","04 / Hall inline rollers",
            "05 / Motor with service cover","09 / Baggage power isolator","10 / Inspection lockers",
            "11 / Portable lane divider","12 / Hung Security panel"};
        foreach(string role in newlyPlaced)if(!wardrobe.Contains(role))throw new InvalidDataException("Missing "+role);
        foreach(string old in new[]{"EN07_InspectionTunnel / mount","EN07_SplitGate / mount","Panel A / Inspection"})
            Required(art.transform,old);
        Required(episode.transform,"Inspection cradle / dielectric tray");
        report.WriteLine("Entry asset register: 12/12 roles placed (8 validated hall roles, 4 validated existing models); two working lanes + shared second guard.");
    }

    static Transform Dress(Transform parent,string name,string path,Vector3 position,Vector3 forward)
    {
        var prefab=MustLoad<GameObject>(path);
        var mount=Anchor(parent,name,position,forward);
        var art=(GameObject)PrefabUtility.InstantiatePrefab(prefab,mount);
        if(!art || !art.GetComponentInChildren<MeshRenderer>(true))
            throw new InvalidDataException("Missing render mesh at "+path);
        return mount;
    }

    private static void Solid(Transform t,Vector3 center,Vector3 size,bool carve)
    {
        var solid=t.gameObject.AddComponent<BoxCollider>();solid.center=center;solid.size=size;
        if(carve)Carve(t,center,size);
    }

    private static void Carve(Transform t,Vector3 center,Vector3 size)
    {
        var obstacle=t.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=center;obstacle.size=size;obstacle.carving=true;
    }

    static GameObject LaneGuide(Transform parent,string text,Vector3 ground,Vector3 towardPlayer,Color color)
    {
        var tag=Anchor(parent,text,ground,towardPlayer);
        Label(tag,"Flight read / "+text,ground+Vector3.up*1.94f,towardPlayer,text,color,.90f,2.9f);
        PlantTaskLight(tag,new Vector3(0,1.82f,.20f),new Vector3(.44f,.005f,-.50f),color,2.8f,3.2f,60f);
        return tag.gameObject;
    }
    static void PlantTaskLight(Transform t,Vector3 localPos,Vector3 localAim,Color color,float intensity,float range,float angle)
    {
        var lamp=new GameObject("Local practical",typeof(Light));
        lamp.transform.SetParent(t,false); lamp.transform.localPosition=localPos;
        lamp.transform.localRotation=Quaternion.LookRotation(localAim-localPos,Vector3.forward);
        var light=lamp.GetComponent<Light>();light.type=LightType.Spot;light.color=color;light.range=range;
        light.intensity=intensity;light.spotAngle=angle;light.innerSpotAngle=angle*.60f;light.shadows=LightShadows.None;
    }
}
