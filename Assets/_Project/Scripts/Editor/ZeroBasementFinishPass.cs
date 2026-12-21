using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// Local visual completion. The shipping gates, room collisions, lamps, and navigation bake stay intact.
public static class ZeroBasementFinishPass
{
    private const string ParentName = "08 - Level Finish";
    private const string AssetRoot = "Assets/_Project/Art/LevelOverhaul/Basement/";
    private const string SharedArt = "Assets/_Project/Art/CyberStreet/";
    private static readonly string[] Signs = { "Sub01", "Exchange", "P7" };
    private static readonly string[] Modules = { "B01_NarrowRack", "B02_TwinRack", "B03_BladeDrawer",
        "B04_CableLadder", "B05_IsolationBoard", "B06_BatteryCart", "B07_ChargeDock", "B08_CellPack",
        "B09_ReworkBench", "B10_ValveManifold", "B11_SumpPump", "B12_ServiceGate" };

    public static void Apply(Scene scene, BasementRouteChoice route, BasementEpisode episode)
    {
        if (!scene.isLoaded || scene.name != "Basement" || !route || !episode)
            throw new InvalidOperationException("Run the Basement finish against the configured Basement episode.");
        var aisle = route.transform;
        var outer = aisle.Find(ParentName);
        if (!outer)
        {
            outer = Group(aisle, ParentName, Vector3.zero);
            try
            {
                var place = Group(outer, "Equipment in existing margins", Vector3.zero);
                var originals = aisle.GetComponentsInChildren<Renderer>(true);
                var model = Place(place, Modules[1], new(-1.68f,0f,11.42f), Vector3.left, new(1.09f,2.42f,1.14f), fillEnvelope: true);
                // Swap this pair's legacy shell only; preserve its genuinely solid obstacle.
                var old = originals.Where(r => r.name == "Reinforced server rack" && r.GetComponent<BoxCollider>())
                    .OrderBy(r => Vector3.Distance(r.bounds.center, aisle.TransformPoint(new(-1.61f,1.21f,11.42f)))).FirstOrDefault();
                if (old && Vector3.Distance(old.bounds.center, aisle.TransformPoint(new(-1.61f,1.21f,11.42f))) < .18f)
                {
                    if (!old.GetComponent<BoxCollider>().enabled)
                        throw new InvalidOperationException("A visible server cover does not have its original collider.");
                    foreach (var renderer in originals.Where(r =>
                        (r.name == "Mesh rack grille" || r.name == "Rack vent" || r.name == "Rack status") &&
                        Vector3.Distance(r.bounds.center, aisle.TransformPoint(new(-2.18f,r.bounds.center.y-aisle.position.y,11.42f))) < .58f))
                        renderer.enabled = false;
                    old.enabled = false;
                }
                else throw new InvalidOperationException("Cannot replace the correct server rack without hiding neighbouring collision.");

                Place(place, Modules[5], new(6.43f,0f,8.48f), Vector3.left, new(.64f,.89f,.69f));
                Place(place, Modules[6], new(6.02f,0f,6.41f), Vector3.back, new(.67f,1.42f,.52f));
                Place(place, Modules[8], new(6.47f,0f,16.62f), Vector3.left, new(.66f,1.40f,1.48f));
                Place(place, Modules[2], new(6.53f,.846f,16.21f), Vector3.left, new(.33f,.17f,.34f));
                Place(place, Modules[10], new(2.94f,0f,10.30f), Vector3.back, new(.68f,.53f,.45f));

                var cues = Group(outer, "Battery-backed low wayfinding", Vector3.zero);
                ApplyMarkers(cues);
                var vapour = Leak(outer);
                episode.SetCoolantVapour(vapour);

                ReviewCamera(outer, "BA finish 01 - cold aisle", new(-4.64f,1.52f,9.20f), new(-3.48f,1.18f,13.50f),68f);
                ReviewCamera(outer, "BA finish 02 - coolant return", new(4.81f,1.51f,8.55f), new(3.42f,1.10f,10.48f),66f);
                ReviewCamera(outer, "BA finish 03 - workshop", new(4.85f,1.52f,16.14f), new(6.48f,1.00f,16.62f),67f);
                ReviewCamera(outer, "BA finish 04 - open approach", new(4.13f,1.55f,18.05f), new(3.73f,1.55f,19.65f),62f);
                if (model.GetComponentInChildren<Renderer>() == null)
                    throw new InvalidOperationException("Twin rack missing renderer.");
            }
            catch
            {
                Object.DestroyImmediate(outer.gameObject);
                throw;
            }
        }
        else episode.SetCoolantVapour(outer.GetComponentInChildren<ParticleSystem>(true));

        int signage = SetEnglishMaterials(aisle);
        CheckLevel(route, outer, signage);
    }

    private static void CheckLevel(BasementRouteChoice route,Transform art,int plates)
    {
        var aisle=route.transform;
        var revealed = aisle.GetComponentsInChildren<Transform>(true);
        var placed = aisle.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        int types = Modules.Count(id => placed.Any(t => t.name.Equals(id,StringComparison.Ordinal) ||
            t.name.StartsWith(id+" /",StringComparison.Ordinal)));
        if (types != Modules.Length)
            throw new InvalidOperationException($"Only {types}/{Modules.Length} basement asset types are on the floor.");
        if (plates < 3)
            throw new InvalidOperationException("Local English material pass failed to find the original decal slots.");
        if (!route.serverBarriers.All(b=>b&&b.GetComponentInChildren<Collider>()) ||
            !route.serviceBarriers.All(b=>b&&b.GetComponentInChildren<Collider>()))
            throw new InvalidOperationException("The original campaign route barrier bindings changed.");
        if (art.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled) ||
            art.GetComponentsInChildren<NavMeshObstacle>(true).Length != 0)
            throw new InvalidOperationException("Basement visual dressing may not change collision or NavMesh.");
        if (art.GetComponentsInChildren<Light>(true).Length != 0)
            throw new InvalidOperationException("Basement emergency markers must not add real-time lights.");

        var nav = aisle.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
        if (nav && nav.navMeshData) nav.AddData();
        Vector3 p = aisle.InverseTransformPoint(route.serviceStash.transform.position);
        if (p.x < .20f || p.z < 7f || p.z > 19f) throw new InvalidOperationException("Stash moved outside the long branch.");
        var stashPath = new NavMeshPath();
        Vector3 approach = aisle.TransformPoint(new(p.x - .76f,0f,p.z));
        if (!NavMesh.SamplePosition(aisle.TransformPoint(new(3.72f,0f,8.31f)),out var start,.85f,NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(approach,out var cache,.68f,NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(start.position,cache.position,NavMesh.AllAreas,stashPath) ||
            stashPath.status!=NavMeshPathStatus.PathComplete ||
            Vector3.Distance(cache.position + Vector3.up*.83f,route.serviceStash.transform.position) > 1.5f)
            throw new InvalidOperationException("Optional stash is out of reachable range from the service side.");
        // Verify there is a real stop to a low line of sight, not only a pretty rendered cabinet.
        var fin = revealed.FirstOrDefault(t=>t.name == "Offset server cover fin");
        var cover = fin ? fin.GetComponent<Collider>() : null;
        Vector3 origin=aisle.TransformPoint(new(-3.60f,.95f,8.08f));
        Vector3 target=aisle.TransformPoint(new(-3.23f,.95f,15.60f));
        bool lowSightBlocked = cover && cover.enabled && cover.Raycast(new Ray(origin,target-origin),out _,Vector3.Distance(origin,target));
        if (!lowSightBlocked) throw new InvalidOperationException("No solid cover interrupts the main server aisle.");
        float metres=0f;
        for(int i=1;i<stashPath.corners.Length;i++) metres+=Vector3.Distance(stashPath.corners[i-1],stashPath.corners[i]);
        Debug.Log($"BASEMENT_FINISH_OK meshes={types}/12 EN_plaques={plates} stashApproach={metres:F1}m realAisleCover={lowSightBlocked} emergencyMarkers=0RealtimeLights");
    }

    private static Transform Place(Transform parent,string name,Vector3 centre,Vector3 front,Vector3 max,bool fillEnvelope=false)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+name+".fbx");
        var orientationSample = AssetDatabase.LoadAssetAtPath<GameObject>(AssetRoot+"B05_IsolationBoard.fbx");
        if (!asset || !orientationSample) throw new InvalidOperationException("Basement source FBX missing: "+name);
        var dial = orientationSample.GetComponentsInChildren<Transform>(true)
            .Single(t=>t.name.EndsWith("DisconnectHandle",StringComparison.Ordinal));
        var baseZ = Mathf.Sign(orientationSample.transform.InverseTransformPoint(dial.position).z);
        var mount = Group(parent,name+" / mount",centre);
        mount.localRotation=Quaternion.LookRotation(front*baseZ);
        var child = ((GameObject)PrefabUtility.InstantiatePrefab(asset,mount)).transform;
        child.localPosition=Vector3.zero;child.localRotation=Quaternion.identity;
        var vis=child.GetComponentsInChildren<Renderer>(true);
        Bounds Measure()
        {
            var bounds=vis[0].bounds;
            foreach(var r in vis) bounds.Encapsulate(r.bounds);
            return bounds;
        }
        if (vis.Length==0) throw new InvalidOperationException("Empty Basement replacement "+name);
        foreach (var r in vis) r.shadowCastingMode=ShadowCastingMode.Off;
        foreach (var c in child.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        var b=Measure();
        float s=Mathf.Min(max.x/Mathf.Max(.01f,b.size.x),max.y/Mathf.Max(.01f,b.size.y),max.z/Mathf.Max(.01f,b.size.z));
        if(fillEnvelope)
        {
            Vector3 scale=new(max.x/b.size.x,max.y/b.size.y,max.z/b.size.z);
            child.localScale=Vector3.Scale(child.localScale,new Vector3(scale.z,scale.y,scale.x));
        }
        else child.localScale*=s;
        b=Measure();
        child.position+=mount.position-new Vector3(b.center.x,b.min.y,b.center.z);
        return mount;
    }

    private static int SetEnglishMaterials(Transform site)
    {
        var old = Signs.Select(k=>AssetDatabase.LoadAssetAtPath<Material>(SharedArt+"CS_Sign_"+k+".mat")).ToArray();
        var english=Signs.Select(k=>{
            var materialPath=AssetRoot+"BS_EN_"+k+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(existing) return existing;
            var master=AssetDatabase.LoadAssetAtPath<Material>(SharedArt+"CS_Sign_"+k+".mat");
            var diffuse=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"BS_EN_"+k+"_Base.png");
            var glow=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"BS_EN_"+k+"_Emission.png");
            if(!master || !diffuse || !glow) throw new InvalidOperationException("Basement EN sign maps are not imported: "+k);
            var en=new Material(master){name="BS_EN_"+k};
            en.SetTexture("_BaseMap",diffuse);
            en.SetTexture("_MainTex",diffuse);
            en.SetTexture("_EmissionMap",glow);
            AssetDatabase.CreateAsset(en,materialPath);
            return en;
        }).ToArray();
        int n=0;
        foreach(var renderer in site.GetComponentsInChildren<Renderer>(true))
        {
            bool changed=false; var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                if(!mats[i]) continue;
                int index=Array.IndexOf(old,mats[i]);
                if(index>=0){ mats[i]=english[index]; changed=true; n++; }
                else if(Array.IndexOf(english,mats[i])>=0) n++;
            }
            if(changed) renderer.sharedMaterials=mats;
        }
        return n;
    }

    private static void ApplyMarkers(Transform cues)
    {
        var tracks = new[] {
            (false,new Vector3(-3.73f,0f,6.89f),0f),
            (false,new Vector3(-4.72f,0f,12.13f),90f),
            (false,new Vector3(-3.74f,0f,18.43f),0f),
            (true,new Vector3(3.73f,0f,6.89f),0f),
            (true,new Vector3(5.55f,0f,10.47f),90f),
            (true,new Vector3(2.84f,0f,15.17f),90f),
            (true,new Vector3(4.55f,0f,17.64f),90f),
            (true,new Vector3(3.74f,0f,18.43f),0f),
            (false,new Vector3(.04f,0f,23.08f),0f)
        };
        var bank = new[]{new System.Collections.Generic.List<CombineInstance>(),new System.Collections.Generic.List<CombineInstance>()};
        var mat = new[] {
            AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Atrium/AT_Cyan.mat"),
            AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Atrium/AT_Amber.mat")
        };
        var stock=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var stockMesh=stock.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(stock);
        foreach(var (warm,p,yaw) in tracks)
        {
            // Paired dots at the edges, not a threshold across the whole route.
            for(int side=-1;side<=1;side+=2)
            {
                var t=Matrix4x4.TRS(p+Quaternion.Euler(0,yaw,0)*Vector3.right*(.54f*side)+Vector3.up*.029f,
                    Quaternion.Euler(0,yaw,0),new(.21f,.016f,.038f));
                bank[warm?1:0].Add(new CombineInstance{mesh=stockMesh,transform=t});
            }
        }
        for(int i=0;i<2;++i)
        {
            if(!mat[i] || bank[i].Any(x=>!x.mesh)) throw new InvalidOperationException("Emergency marker resources are missing.");
            var n=i==0?"Blue battery studs":"Amber battery studs";
            var p=AssetRoot+n.Replace(' ','_')+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if(!mesh)
            {
                mesh=new Mesh{name=n};mesh.CombineMeshes(bank[i].ToArray(),true,true);AssetDatabase.CreateAsset(mesh,p);
            }
            var part=Group(cues,n,Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat[i];
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    private static ParticleSystem Leak(Transform art)
    {
        const string matPath=AssetRoot+"BS_ReturnSteam.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if(!mat)
        {
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot+"BS_ReturnSteam.png");
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!source || !shader) throw new InvalidOperationException("Basement steam mask or URP shader unavailable.");
            mat=new Material(shader){name="BS_ReturnSteam",renderQueue=(int)RenderQueue.Transparent};
            mat.SetOverrideTag("RenderType","Transparent");
            mat.SetFloat("_Surface",1f);
            mat.SetFloat("_Blend",0f);
            mat.SetFloat("_ZWrite",0f);
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetTexture("_BaseMap",source);mat.SetColor("_BaseColor",Color.white);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            AssetDatabase.CreateAsset(mat,matPath);
        }
        var root=Group(art,"Return gland steam (service only)",new(2.93f,.52f,10.11f));
        root.localRotation=Quaternion.Euler(-76f,-18f,0);
        var ps=root.gameObject.AddComponent<ParticleSystem>();
        var main=ps.main;main.playOnAwake=false;main.loop=true;
        main.startSize=new ParticleSystem.MinMaxCurve(.15f,.25f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.27f,.52f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.75f,1.32f);
        main.startColor=new Color(.89f,.96f,1f,.42f);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=12;
        var em=ps.emission;em.rateOverTime=7f;
        var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.073f;shape.angle=13f;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
            new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.19f),new GradientAlphaKey(.53f,.63f),new GradientAlphaKey(0f,1f)});
        var col=ps.colorOverLifetime;col.enabled=true;col.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        return ps;
    }

    private static void ReviewCamera(Transform where,string name, Vector3 from,Vector3 aim,float fov)
    {
        var t=Group(where,name,from);t.localRotation=Quaternion.LookRotation(aim-from);
        var cam=t.gameObject.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=fov;cam.nearClipPlane=.07f;
    }

    private static Transform Group(Transform parent,string name,Vector3 pos)
    {
        var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
        go.transform.SetParent(parent,false);go.transform.localPosition=pos;
        return go.transform;
    }
}
