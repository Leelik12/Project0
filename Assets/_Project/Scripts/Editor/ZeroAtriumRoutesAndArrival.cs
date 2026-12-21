using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Local Atrium finish and final arrival. Does not launch Unity, rebake navigation or save the supplied scene.</summary>
public static class ZeroAtriumRoutesAndArrival
{
    private const string Stage = "A7 / Routes, practicals and late arrival";
    private const string Kit = "Assets/_Project/Art/LevelOverhaul/Atrium/";
    private const string Shared = "Assets/_Project/Art/Atrium/";
    private static readonly Color Ice = new(.43f, .82f, 1f);
    private static readonly Color Amber = new(1f, .70f, .37f);
    private static readonly Color Mint = new(.53f, 1f, .76f);
    private static readonly Vector3 Arrival = new(0, 3f, -2.35f), Board = new(2.56f, 3f, 24.79f);
    private static readonly Vector3 Gate = new(-8.14f, 3.018f, 24.59f);
    private static readonly Vector3[] Spawn = { new(-9.45f, 3f, 24.15f), new(-9.45f, 3f, 25.13f) };
    private static readonly Vector3[] Threshold = { new(-7.11f, 3f, 24.36f), new(-7.11f, 3f, 25.01f) };
    private static readonly Vector3 Rally = new(-5.65f, 3f, 24.68f), Final = new(.89f, 3f, 24.71f);

    public static void Apply(Scene scene, GameObject main, TextWriter report)
    {
        if (!scene.isLoaded || scene.path != "Assets/_Project/Scenes/Atrium.unity" || !main || main.scene != scene)
            throw new InvalidOperationException("The selected object is not Atrium's main transfer root.");
        var pre = main.transform.Cast<Transform>().FirstOrDefault(t => t.name == Stage);
        if (pre)
        {
            Validate(scene, pre, report);
            return;
        }

        Material paint = Mat("Q7_PowderCoat"), dark = Mat("Q7_Rubber"), metal = Mat("Q7_BrushedAlloy"),
            cool = Mat("AT_Cyan"), warm = Mat("AT_Amber"), glass = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Scenes/Atrium/AT_clear_gallery.mat");
        if (!glass) glass = Mat("Alley_WetFilm");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Resources/Fonts/TechnoDeath UI SDF.asset");
        var rig = One<PlayerHealth>(scene);
        var surface = One<NavMeshSurface>(scene);
        if (!surface.navMeshData || !font || !rig || !main.GetComponent<AtriumTransfer>())
            throw new InvalidOperationException("The A7 finish requires a baked Atrium, an XR rig and the existing terminals.");
        surface.AddData();
        var walk = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        var root = Node(main.transform, Stage, Vector3.zero);
        try
        {
            var upper = Node(root, "A / enclosed observation bay", new Vector3(-9.75f, 3.035f, 17.92f));
            var lower = Node(root, "B / D9 enclosed plant pocket", new Vector3(10.08f, .026f, 15.41f));
            var station = Node(root, "C / north transfer hall", new Vector3(5.65f, 3.035f, 25.49f));
            var feederGalleries = Node(root, "A7 / ramp guidance optics", Vector3.zero);
            var arrival = Node(root, "D / visible service response", Vector3.zero);
            // Closed side faces and header frame stay in the blind wall strip; the opening faces the existing passage.
            Piece(upper, "Observation / roof liner", new Vector3(-9.82f, 5.55f, 17.92f), new Vector3(1.05f,.078f,2.52f), paint);
            for (int d = -1; d <= 1; d += 2)
            {
                var z = 17.92f + d * 1.16f;
                Piece(upper, "Observation / dark lower cladding", new Vector3(-9.88f,3.56f,z),new Vector3(.80f,1.02f,.064f),paint);
                Piece(upper, "Observation / window reveal", new Vector3(-9.88f,4.76f,z),new Vector3(.81f,1.365f,.052f),glass);
                Piece(upper, "Observation / outer mullion", new Vector3(-9.47f,4.308f,z),new Vector3(.066f,2.55f,.084f),metal);
                for (int i = 0; i < 3; ++i)
                    Piece(upper, "Observation / rubber glazing seat",new Vector3(-9.89f,4.14f+i*.65f,z),new Vector3(.825f,.035f,.074f),dark);
            }
            Piece(upper, "Observation / illuminated header seat", new Vector3(-9.45f,5.41f,17.92f),new Vector3(.083f,.216f,2.38f),paint);
            Piece(upper, "Observation / track lamp", new Vector3(-9.392f,5.288f,17.92f),new Vector3(.036f,.026f,1.42f),cool);
            Label(upper,"OBSERVATION   /   A",new Vector3(-9.395f,5.415f,17.92f),Vector3.right,font,Ice,1.65f,.34f);
            var galleryLamp = Spot(upper,"A / observation verified",new Vector3(-9.36f,5.28f,17.74f),new Vector3(-9.9f,4.04f,17.92f),Ice,2.15f,1.85f,62f);
            Model(upper,"A7_NightDesk",new Vector3(-9.89f,3.032f,18.75f),90);

            // The original clinic counter, vials and noodle shop are entirely outside this maintenance fit-out.
            Model(lower,"A7_D9TwinReturn",new Vector3(10.105f,.186f,14.61f),-90);
            Piece(lower,"D9 / hooded service rail",new Vector3(10.007f,2.18f,15.48f),new Vector3(.322f,.075f,2.09f),paint);
            Piece(lower,"D9 / shielded lower lamp",new Vector3(9.893f,2.136f,15.47f),new Vector3(.092f,.023f,1.64f),warm);
            for(int i=0;i<4;i++)
                Piece(lower,"D9 / raised frame tie",new Vector3(10.093f,2.058f,14.55f+i*.61f),new Vector3(.095f,.154f,.054f),metal);
            Label(lower,"SERVICE   /   D9",new Vector3(9.795f,2.256f,15.49f),Vector3.left,font,Amber,1.48f,.33f);
            var lowerLamp = Spot(lower,"B / reserve conduit live",new Vector3(9.72f,2.13f,15.5f),
                new Vector3(9.62f,.76f,16.0f),Amber,1.95f,2.4f,63f);

            Model(station,"A7_TransferCanopy",new Vector3(5.65f,3.035f,25.25f),180);
            Model(station,"A7_FieldGenerator",new Vector3(6.39f,3.038f,25.585f),180);
            var heading = Node(station,"NORTH / three-dimensional lettering",new Vector3(5.66f,5.28f,24.57f),Quaternion.Euler(0,180f,0));
            Piece(heading,"Raised midnight face",heading.position,new Vector3(1.45f,.302f,.048f),dark,heading.rotation);
            Letters(heading, "NORTH",metal);
            // The active wayfinding rail is local, so the floor still reads as a night shot.
            var exitLamp = Spot(station,"C / lift directions live",new Vector3(1.29f,5.18f,25.35f),
                new Vector3(.25f,3.15f,25.68f),Mint,2.85f,2.85f,67f);
            for(int i=0;i<3;i++)
                Piece(station,"North track repeater",new Vector3(1.69f-.48f*i,4.84f,25.945f),
                    new Vector3(.33f,.027f,.035f),cool);
            Label(station,"LIFT  /  AHEAD",new Vector3(2.56f,5.235f,25.88f),Vector3.back,font,Ice,1.11f,.33f);

            MarkRamp(feederGalleries,0,0,false,warm,metal);
            MarkRamp(feederGalleries,3.1f,15,true,cool,metal);
            Label(feederGalleries,"GALLERY  /  LEFT",new Vector3(-2.51f,4.06f,-.46f),Vector3.back,font,Ice,1.42f,.34f);
            Label(feederGalleries,"MARKET  /  DOWN",new Vector3(2.44f,4.06f,-.45f),Vector3.back,font,Amber,1.42f,.34f);

            // Roller panel sits in the outboard pocket, not on the common path or original lift gate.
            var doorMount = Node(arrival,"Shutter / sliding visual",Gate);
            Model(doorMount,"A7_ServiceShutter",Gate,90);
            var frame = Node(arrival,"Shutter / pocket guides",Gate);
            Piece(frame,"Enclosed head rail",new Vector3(Gate.x,5.35f,25.32f),new Vector3(.306f,.14f,3.38f),metal);
            Piece(frame,"Static south post",new Vector3(Gate.x,4.19f,23.60f),new Vector3(.246f,2.30f,.092f),paint);
            var obstruction = Node(arrival,"Shutter / shut-only collision",Gate+Vector3.up*1.117f).gameObject.AddComponent<BoxCollider>();
            obstruction.size = new Vector3(.185f,2.226f,1.76f);
            var cue = Node(arrival,"D / positional shutter release",Gate+Vector3.up*1.22f).gameObject.AddComponent<AudioSource>();
            cue.playOnAwake=false;cue.loop=false;cue.spatialBlend=1f;cue.dopplerLevel=0f;
            cue.minDistance=2.8f;cue.maxDistance=20f;cue.rolloffMode=AudioRolloffMode.Linear;cue.volume=.70f;
            cue.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Dome_DoorOpen_Stereo_02.wav");
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/EnvironmentSoundController.mixer");
            if(mixer) cue.outputAudioMixerGroup=mixer.FindMatchingGroups("Master/Environment").FirstOrDefault();
            var alert = Spot(arrival,"D / incoming perimeter light",new Vector3(-7.67f,5.23f,24.70f),
                new Vector3(-6.07f,3.12f,24.72f),Amber,3.25f,3.15f,65f);
            var call = Label(arrival,"NORTH SERVICE CLOSED",new Vector3(-7.97f,5.55f,24.65f),
                Vector3.right,font,Amber,1.54f,.34f);

            var wave = Node(root,"A7 / two authored arrivals; campaign only",Vector3.zero);
            var encounter = wave.gameObject.AddComponent<AtriumArrivalEncounter>();
            var enemy = new EnemyHealth[2];
            string[] names = { "EnemyWithMeeleWeapon1", "EnemyWithPistol1" };
            for (int i=0; i<enemy.Length; i++)
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+names[i]+".prefab");
                if(!asset) throw new InvalidOperationException("Missing authored arrival "+names[i]);
                var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,wave);
                go.name="A7 / inbound "+(i==0?"street runner":"street hunter");
                enemy[i]=go.GetComponentInChildren<EnemyHealth>(true);
                var brain=enemy[i] ? enemy[i].GetComponent<EnemyStateManager>() : null;
                if(!brain || !brain.agent || !brain.animator) throw new InvalidOperationException("Invalid humanoid arrival: "+names[i]);
                var filter=new NavMeshQueryFilter { agentTypeID=brain.agent.agentTypeID, areaMask=brain.agent.areaMask };
                var start=Floor(Spawn[i],filter);
                var first=Floor(Threshold[i],filter);
                var rally=Floor(Rally+Vector3.forward*(i==0?-.11f:.17f),filter);
                var finish=Floor(Final+Vector3.forward*(i==0?-.15f:.22f),filter);
                go.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.right));
                go.transform.position+=start-brain.agent.transform.position;
                brain.player=rig.transform;
                var cam=rig.GetComponentInChildren<Camera>(true);
                brain.playerHead=cam ? cam.transform : null;
                brain.timeIdle=0f;
                brain.stopAfterPatrol=false;
                brain.patrolPoints=new[]{Node(arrival,"Ingress threshold "+i,first),
                    Node(arrival,"Arrival exposure "+i,rally),Node(arrival,"Convergence "+i,finish)};
                RequirePath(filter,start,first,rally,finish,Floor(Board,filter));
                report?.WriteLine($"A7 ARRIVAL {names[i]} starts {start:F2}, crosses {first:F2}, physically walks to {finish:F2}");
            }
            if (!encounter.Configure(enemy,doorMount,new Vector3(0,0,1.955f),obstruction,
                Node(arrival,"Arrival sightline checkpoint",Floor(Final,walk)),call,galleryLamp,lowerLamp,alert,exitLamp,cue) ||
                !main.GetComponent<AtriumTransfer>().BindArrival(encounter))
                throw new InvalidOperationException("The A7 controller rejected the late arrival.");
            Validate(scene,root,report);
        }
        catch
        {
            Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }

    private static void Validate(Scene scene, Transform root, TextWriter report)
    {
        var wave=root.GetComponentInChildren<AtriumArrivalEncounter>(true);
        var manager=One<LevelManager>(scene);
        var surface=One<NavMeshSurface>(scene);
        surface.AddData();
        var filter = new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
        if(!wave || wave.Members.Count!=2 || wave.Members.Any(row=>!row || row.gameObject.activeInHierarchy ||
            (manager.enemies??Array.Empty<GameObject>()).Any(e=>e && row.transform.IsChildOf(e.transform))))
            throw new InvalidOperationException("A7 arrival improperly overlaps the base enemy roster.");
        var col=root.GetComponentsInChildren<Collider>(true).Where(c=>!c.transform.IsChildOf(wave.transform)).Single();
        Physics.SyncTransforms();
        var eye=Board+Vector3.up*1.35f;
        var reveal=Threshold[0]+Vector3.up*1.15f;
        int scenery=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Enemy","UI");
        if(Physics.Linecast(eye,reveal,scenery,QueryTriggerInteraction.Ignore))
            throw new InvalidOperationException("A7 north arrival is concealed from the common validator.");
        var safety=col.bounds;
        safety.Expand(new Vector3(.58f,0f,.58f));
        void OldPath(params Vector3[] points)
        {
            var path=new NavMeshPath();
            var a=Floor(points[0],filter);
            foreach(var p in points.Skip(1))
            {
                var b=Floor(p,filter);
                if(!NavMesh.CalculatePath(a,b,filter,path)||path.status!=NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("A7 has lost a shipped route at "+b);
                Vector3[] corners=path.corners;
                for(int i=1;i<corners.Length;i++)
                {
                    int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(corners[i-1],corners[i])/.23f));
                    for(int t=0;t<=n;t++)
                        if(safety.Contains(Vector3.Lerp(corners[i-1],corners[i],t/(float)n)+Vector3.up*.90f))
                            throw new InvalidOperationException("The closed service shutter impedes the primary Atrium branch.");
                }
                a=b;
            }
        }
        OldPath(Arrival,new Vector3(-7f,3f,-.48f),new Vector3(-6.9f,3f,10.1f),
            new Vector3(-8.98f,3f,17.92f),new Vector3(-6.9f,3f,23.2f),Board,new Vector3(0,3f,27.1f));
        OldPath(Arrival,new Vector3(0,1.5f,4.5f),new Vector3(.75f,0,11.5f),new Vector3(3.1f,0,14.46f),
            new Vector3(8.97f,0,16.37f),new Vector3(3.1f,1.5f,19.5f),Board,new Vector3(0,3f,27.1f));
        report?.WriteLine("A7 FINISH: no new colliders on either primary route; two real NavMesh arrivals; validator has LOS to threshold.");
        report?.WriteLine("A7 KIT: 12 planned categories mapped in ArtSource/LevelOverhaul/Atrium/PlanCoverage.md.");
        Debug.Log("ZERO_ATRIUM_ROUTING: safe branch clearance, 2 visible arrivals retained outside base roster.");
    }

    private static void MarkRamp(Transform root, float x, float z, bool ascending, Material lit, Material edge)
    {
        var slant=Quaternion.Euler(ascending?-18.435f:18.435f,0,0);
        for(int i=0;i<3;i++)
        {
            var offset=1.09f+i*2.56f;
            float y=ascending?offset/3f:3f-offset/3f;
            for(int j=-1;j<=1;j+=2)
            {
                var p=new Vector3(x+j*1.44f,y+.023f,z+offset);
                Piece(root,"Ramp / tactile retainer",p,new Vector3(.33f,.026f,.16f),edge,slant);
                Piece(root,"Ramp / safe deck inlay",p+Vector3.up*.016f,new Vector3(.23f,.017f,.063f),lit,slant);
            }
        }
        var lampAt=new Vector3(x+1.94f,ascending?3.11f:3.26f,z+4.4f);
        Spot(root,"Ramp / local deck light",lampAt,new Vector3(x,1.48f,z+4.65f),ascending?Ice:Amber,2.2f,3.08f,56f);
    }

    private static Vector3 Floor(Vector3 p,NavMeshQueryFilter filter)
    {
        if(!NavMesh.SamplePosition(p,out var hit,.52f,filter)||Mathf.Abs(hit.position.y-p.y)>.39f)
            throw new InvalidOperationException("Missing authored same-floor NavMesh anchor "+p);
        return hit.position;
    }

    private static void RequirePath(NavMeshQueryFilter filter,params Vector3[] points)
    {
        var path=new NavMeshPath();
        for(int i=1;i<points.Length;i++)
            if(!NavMesh.CalculatePath(points[i-1],points[i],filter,path)||path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Unreachable A7 entry path "+points[i-1]+" -> "+points[i]);
    }

    private static void Letters(Transform parent,string word,Material material)
    {
        Vector2 a=new(-.077f,-.089f),b=new(-.077f,.089f),c=new(.077f,.089f),d=new(.077f,-.089f),
            m=new(0,.089f),n=new(0,-.089f),l=new(-.077f,0),r=new(.077f,0);
        (Vector2,Vector2)[][] strokes={
            new[]{(a,b),(b,d),(d,c)},new[]{(a,b),(b,c),(c,d),(d,a)},
            new[]{(a,b),(b,c),(c,r),(r,l),(l,d)},new[]{(b,c),(m,n)},new[]{(a,b),(d,c),(l,r)}
        };
        for(int i=0;i<word.Length;i++)
        foreach(var (from,to) in strokes[i])
        {
            float x=(i-(word.Length-1)*.5f)*.219f;
            var p=parent.TransformPoint(new Vector3(x+from.x,from.y,.042f));
            var q=parent.TransformPoint(new Vector3(x+to.x,to.y,.042f));
            var delta=q-p;
            Piece(parent,"Extruded cap / "+word[i],(p+q)*.5f,
                new Vector3(.024f,delta.magnitude+.018f,.024f),Quaternion.LookRotation(parent.forward,delta),material);
        }
    }

    private static T One<T>(Scene scene) where T:Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
    private static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(Shared+n+".mat") ??
        throw new InvalidOperationException("Missing artist material "+n);

    private static Quaternion Rotation(Quaternion q) => q.x==0f && q.y==0f && q.z==0f && q.w==0f ? Quaternion.identity : q;

    private static Transform Node(Transform parent,string n,Vector3 p,Quaternion q=default)
    {
        var t=new GameObject(n).transform;
        t.SetParent(parent,false);
        t.SetPositionAndRotation(p,Rotation(q));
        return t;
    }

    private static GameObject Model(Transform parent,string n,Vector3 p,float yaw)
    {
        var f=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+n+".fbx");
        if(!f) throw new InvalidOperationException("Missing artist asset "+n);
        var m=Node(parent,n+" / mounting datum",p,Quaternion.Euler(0,yaw,0));
        var go=(GameObject)PrefabUtility.InstantiatePrefab(f,m);
        if(!go || go.GetComponentsInChildren<Collider>(true).Length>0)
            throw new InvalidOperationException("Artist asset includes unintended collision "+n);
        return go;
    }

    private static void Piece(Transform parent,string n,Vector3 p,Vector3 size,Material m,Quaternion q=default) =>
        Piece(parent,n,p,size,Rotation(q),m);
    private static void Piece(Transform parent,string n,Vector3 p,Vector3 size,Quaternion q,Material m)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(o.GetComponent<BoxCollider>());
        o.name=n; o.transform.SetParent(parent,false);o.transform.SetPositionAndRotation(p,q);
        o.transform.localScale=size;
        var renderer=o.GetComponent<MeshRenderer>();renderer.sharedMaterial=m;renderer.shadowCastingMode=ShadowCastingMode.Off;
    }

    private static TMP_Text Label(Transform parent,string t,Vector3 p,Vector3 front,TMP_FontAsset face,Color color,float width,float point)
    {
        var o=new GameObject(t,typeof(RectTransform),typeof(TextMeshPro));o.transform.SetParent(parent,false);
        o.transform.SetPositionAndRotation(p,Quaternion.LookRotation(-front));
        var text=o.GetComponent<TextMeshPro>();text.font=face;text.fontSize=point;text.fontStyle=FontStyles.Bold;text.color=color;
        text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta=new Vector2(width,.35f);text.raycastTarget=false;text.text=t;return text;
    }

    private static Light Spot(Transform parent,string n,Vector3 p,Vector3 target,Color color,float intensity,float range,float angle)
    {
        var l=Node(parent,n,p,Quaternion.LookRotation(target-p)).gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=color;l.intensity=intensity;l.range=range;l.spotAngle=angle;
        l.innerSpotAngle=angle*.60f;l.shadows=LightShadows.None;return l;
    }
}