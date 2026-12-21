using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;

public static class ZeroStreetNightPass
{
    const string ScenePath="Assets/_Project/Scenes/TheFirstLevel.unity";
    const string Art="Assets/_Project/Art/LevelOverhaul/StreetWeather/";
    const string Log="Logs/LevelOverhaul/";
    const string RootName="LEVEL OVERHAUL / Wet entrance";
    static readonly Vector3 StreetEye=new(-1.75f,-187.88f,-6.46f);

    public static void Preview() => Run(false);
    public static void InspectionAndProof() { ZeroLevelArtPlacement.WireReviewedInspection(); Run(false); }
    public static void CommitScene() => Run(true);

    static void Run(bool save)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("Run with a graphics device.");
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var terrain=scene.GetRootGameObjects().Select(r=>r.GetComponent<Terrain>()).FirstOrDefault(t=>t);
        var player=Object.FindFirstObjectByType<PlayerHealth>();
        var manager=Object.FindFirstObjectByType<LevelManager>();
        if(!terrain||!player||!manager) throw new InvalidOperationException("The authored entrance bindings were not found.");
        Directory.CreateDirectory(Log);
        Directory.CreateDirectory(Art);
        AssetDatabase.Refresh();
        var area=scene.GetRootGameObjects().FirstOrDefault(x=>x.name==RootName);
        if(area) Object.DestroyImmediate(area);
        area=new GameObject(RootName);

        // Orient the original XR rig along its existing alley, without moving the spawn or exit.
        player.transform.rotation=Quaternion.LookRotation(Vector3.right);
        var kioskMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/LevelOverhaul/Street/StreetArc09PBR.mat");
        if(kioskMat && kioskMat.GetTexture("_EmissionMap"))
        {
            kioskMat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            kioskMat.SetColor("_EmissionColor",Color.white*1.65f);
            kioskMat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(kioskMat);
        }
        var wet=WetMaterial();
        var road=CreatePavement(terrain);
        var walk=new GameObject("Wet paving / non-colliding overlay",typeof(MeshFilter),typeof(MeshRenderer));
        walk.transform.SetParent(area.transform,false);
        walk.GetComponent<MeshFilter>().sharedMesh=road;
        walk.GetComponent<MeshRenderer>().sharedMaterial=wet;

        Spot(area.transform,"Existing awning spill / warm",new Vector3(.70f,-185.7f,-8.70f),
            new Vector3(1.70f,-189.0f,-6.35f),new Color(1f,.56f,.29f),6.8f,6.3f,78f);
        Spot(area.transform,"Street wayfinding / blue",new Vector3(8.15f,-185.55f,-5.15f),
            new Vector3(7.90f,-189.03f,-6.75f),new Color(.14f,.58f,1f),8.2f,6.5f,75f);
        Spot(area.transform,"Entrance spill / neutral rose",new Vector3(13.45f,-185.8f,-8.70f),
            new Vector3(12.25f,-188.96f,-6.6f),new Color(1f,.36f,.61f),5.5f,6.2f,70f);

        var drizzle=Rain(area.transform,DropMaterial());
        InstallWorkshop(area.transform,terrain);
        var roster=AddWings(area.transform,manager,player.transform.position);
        if(save && roster.added!=2) throw new InvalidOperationException($"NavMesh rejected one or more positions; not saving the scene ({roster.added}/2).");
        AssetDatabase.SaveAssets();
        if(save && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene save failed.");

        foreach(var enemy in Object.FindObjectsByType<EnemyStateManager>(FindObjectsSortMode.None))
            ChromeEnemyPresentation.TryApply(enemy,out _);
        drizzle.Simulate(3f,false,true,true);
        Capture("StreetRain-Arrival", StreetEye+new Vector3(.22f,0f,-.2f),new Vector3(12.4f,-187.67f,-6.60f));
        Capture("StreetRain-Approach", new Vector3(4.1f,-187.66f,-7.10f),new Vector3(15.30f,-187.35f,-6.00f));
        Capture("StreetRain-Kiosk", new Vector3(3.1f,-187.76f,-6.05f),new Vector3(5.55f,-187.67f,-9.26f));
        File.WriteAllText(Log+"StreetPass.txt",$"Scene saved={save}; prior roster={roster.previous}; added={roster.added}; new roster={roster.previous+roster.added}; terrain={terrain.name}; rain={drizzle.main.maxParticles}; new colliders on weather geometry=0");
    }

    static void InstallWorkshop(Transform parent,Terrain ground)
    {
        const string folder="Assets/_Project/Art/LevelOverhaul/Street/";
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"Arc09_ServiceKiosk.fbx");
        if(!source) return;
        // An existing side pocket under the outer building line leaves the center lane free.
        var position=new Vector3(5.55f,0f,-9.26f);
        position.y=ground.SampleHeight(position)+ground.transform.position.y;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);
        model.name="ARC/09 / covered service alcove";
        model.transform.SetPositionAndRotation(position,Quaternion.identity);
        var blocker=new GameObject("Counter / physical footprint",typeof(BoxCollider));
        blocker.transform.SetParent(model.transform,false);
        var box=blocker.GetComponent<BoxCollider>();box.center=new Vector3(0,.52f,.01f);box.size=new Vector3(3.00f,1.02f,.75f);
        Spot(parent,"ARC/09 / workbench practical",position+new Vector3(-.44f,2.0f,.82f),
            position+new Vector3(.20f,.83f,.18f),new Color(1f,.68f,.40f),4.4f,2.9f,79f);
        Spot(parent,"ARC/09 / canopy spill",position+new Vector3(.1f,2.1f,1.14f),
            position+new Vector3(.1f,.35f,1.9f),new Color(.29f,.81f,1f),5.5f,4.0f,75f);
    }

    static Material WetMaterial()
    {
        string p=Art+"EntranceWetPaving.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/CyberStreet/CS_Pavement.mat");
        if(!source) throw new InvalidOperationException("Missing the existing paved PBR surface.");
        if(!m){m=new Material(source); AssetDatabase.CreateAsset(m,p);}
        m.CopyPropertiesFromMaterial(source);
        m.SetColor("_BaseColor",new Color(.47f,.49f,.52f));
        m.SetFloat("_Smoothness",.72f);
        m.SetFloat("_Metallic",.03f);
        if(m.HasProperty("_BumpScale"))m.SetFloat("_BumpScale",.51f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh CreatePavement(Terrain t)
    {
        // Surveyed across the existing lane. Preserve the existing collider and NavMesh.
        const int steps=66, lanes=12;
        var vertices=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
        for(int ix=0;ix<=steps;ix++)
        {
            float x=Mathf.Lerp(-2.20f,14.4f,(float)ix/steps);
            float edge=Mathf.Sin(ix*.43f)*.10f + Mathf.Sin(ix*.91f)*.05f;
            for(int j=0;j<=lanes;j++)
            {
                float z=Mathf.Lerp(-7.93f-edge,-5.47f+edge,(float)j/lanes);
                var p=new Vector3(x,0,z);
                p.y=t.SampleHeight(p)+t.transform.position.y+.016f;
                vertices.Add(p);
                uv.Add(new Vector2(x*.49f,z*.49f));
                if(ix>0 && j>0)
                {
                    int d=vertices.Count-1, c=d-1, a=c-lanes-1, b=d-lanes-1;
                    tris.AddRange(new[]{a,b,c,b,d,c});
                }
            }
        }
        var fresh=new Mesh{name="Wet entrance / surveyed pavement"};
        fresh.SetVertices(vertices);fresh.SetUVs(0,uv);fresh.SetTriangles(tris,0);
        fresh.RecalculateNormals();fresh.RecalculateTangents();fresh.RecalculateBounds();
        var path=Art+"WetPavingMesh.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){AssetDatabase.CreateAsset(fresh,path);return fresh;}
        EditorUtility.CopySerialized(fresh,mesh);Object.DestroyImmediate(fresh);EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void Spot(Transform root,string name,Vector3 position,Vector3 target,Color color,float intensity,float range,float angle)
    {
        var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
        var l=g.AddComponent<Light>();l.type=LightType.Spot;l.color=color;l.intensity=intensity;l.range=range;l.spotAngle=angle;
        l.innerSpotAngle=angle*.59f;l.shadows=LightShadows.None;
    }

    static Material DropMaterial()
    {
        var path=Art+"RainStreak.png";
        if(!File.Exists(path))
        {
            var tex=new Texture2D(16,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<16;x++)
            {
                float v=y/63f;
                float alpha=Mathf.Exp(-Mathf.Pow((x-7.5f)/(2.2f+v),2f))* Mathf.Sin(v*Mathf.PI)*Mathf.Lerp(.54f,1f,v);
                tex.SetPixel(x,y,new Color(.68f,.78f,.89f,alpha));
            }
            tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        var materialPath=Art+"RainStreak.mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!m)
        {
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(!shader) throw new InvalidOperationException("URP particle shader missing.");
            m=new Material(shader); AssetDatabase.CreateAsset(m,materialPath);
        }
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        m.SetColor("_BaseColor",new Color(.78f,.84f,.92f,.56f));
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);
        m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
        m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem Rain(Transform root,Material mat)
    {
        var g=new GameObject("Rain / outside alley only");
        g.transform.SetParent(root,false);g.transform.SetPositionAndRotation(new Vector3(5.3f,-183.90f,-6.27f),Quaternion.Euler(90f,0f,0f));
        var ps=g.AddComponent<ParticleSystem>();var main=ps.main;
        main.loop=true;main.prewarm=true;main.duration=3f;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.39f,.53f);main.startSpeed=new ParticleSystem.MinMaxCurve(9f,12f);
        main.startSize=new ParticleSystem.MinMaxCurve(.007f,.014f);main.maxParticles=510;
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(.54f,.65f,.85f,.20f),new Color(.75f,.84f,1f,.66f));
        var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(16f,2.45f,.48f);
        var em=ps.emission;em.rateOverTime=660f;
        var r=ps.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;
        r.velocityScale=.005f;r.lengthScale=9.0f;r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return ps;
    }

    static (int previous,int added) AddWings(Transform root,LevelManager m,Vector3 spawn)
    {
        var original=m.enemies.Where(x=>x!=null && !x.name.StartsWith("Entrant / ",StringComparison.Ordinal)).ToList();
        var all=original.ToList();var targets=all.Select(x=>x.transform.position).ToList();
        var surface=Object.FindFirstObjectByType<NavMeshSurface>();
        if(!surface||!surface.navMeshData) return (original.Count,0);
        if(NavMesh.CalculateTriangulation().indices.Length==0) surface.AddData();
        Physics.SyncTransforms();
        var reference=all.Select(x=>x.GetComponentInChildren<EnemyStateManager>(true)).Where(x=>x && x.agent).ToArray();
        if(reference.Length==0) return (original.Count,0);
        var filter=new NavMeshQueryFilter{agentTypeID=reference[0].agent.agentTypeID,areaMask=reference[0].agent.areaMask};
        var entry=new NavMeshPath();
        if(!NavMesh.SamplePosition(spawn,out var origin,2f,filter)) return (original.Count,0);
        for(int role=0;role<2;role++)
        {
            Vector3 center=reference[role==0?1:reference.Length-2].transform.position;
            var id=role==0?"EnemyWithMeeleWeapon1":"EnemyWithPistol2";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+id+".prefab");
            if(!prefab) continue;
            bool placed=false;
            for(int ring=0;ring<3&&!placed;ring++)
            for(int n=0;n<16&&!placed;n++)
            {
                float a=n*Mathf.PI/8f;
                var proposed=center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(2.5f+ring*.8f);
                if(!NavMesh.SamplePosition(proposed,out var h,.60f,filter) || Mathf.Abs(h.position.y-center.y)>.75f ||
                   (h.position-center).sqrMagnitude>22f || (h.position-spawn).sqrMagnitude<100f ||
                   targets.Any(x=>(x-h.position).sqrMagnitude<5.3f)) continue;
                if(!NavMesh.CalculatePath(origin.position,h.position,filter,entry)||entry.status!=NavMeshPathStatus.PathComplete)continue;
                if(Physics.CheckCapsule(h.position+Vector3.up*.40f,h.position+Vector3.up*1.50f,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
                go.name="Entrant / "+(role==0?"floor reinforcement":"dispatch wing");
                go.transform.SetPositionAndRotation(h.position,Quaternion.LookRotation(Vector3.ProjectOnPlane(spawn-h.position,Vector3.up)));
                all.Add(go);targets.Add(h.position);placed=true;
            }
        }
        m.enemies=all.ToArray();EditorUtility.SetDirty(m);
        return (original.Count,all.Count-original.Count);
    }

    static void Capture(string name,Vector3 pos,Vector3 look)
    {
        var g=new GameObject("Disposable street review camera");
        try
        {
            var cam=g.AddComponent<Camera>();cam.fieldOfView=67;cam.nearClipPlane=.07f;cam.farClipPlane=350;
            cam.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(look-pos));
            using var image=new CaptureResources();
            cam.targetTexture=image.Render;
            cam.Render();
            RenderTexture prev=RenderTexture.active;
            RenderTexture.active=image.Render;image.Image.ReadPixels(new Rect(0,0,1440,810),0,0);
            File.WriteAllBytes(Log+name+".jpg",image.Image.EncodeToJPG(90));RenderTexture.active=prev;cam.targetTexture=null;
        } finally {Object.DestroyImmediate(g);}
    }

    sealed class CaptureResources:IDisposable
    {
        public readonly RenderTexture Render=new(1440,810,24);
        public readonly Texture2D Image=new(1440,810,TextureFormat.RGB24,false);
        public void Dispose(){Object.DestroyImmediate(Render);Object.DestroyImmediate(Image);}
    }
}
