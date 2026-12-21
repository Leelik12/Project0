using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Replaces the large surfaces and clipped fabricated details, not the layout, nav, or gameplay.
public static class BasementSurfacePass
{
    private const string ScenePath = "Assets/_Project/Scenes/Basement.unity";
    private const string Folder = "Assets/_Project/Scenes/Basement/Undercity";
    private const string Street = "Assets/_Project/Art/CyberStreet/";
    private const string Marker = "07 - Scanned close-range finish";

    [MenuItem("Tools/TechnoDeath/Apply Scan-Based Basement Finish")]
    public static void Apply()
    {
        Scene previous=SceneManager.GetActiveScene();
        Scene s=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!s.isLoaded;
        if(opened) s=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        else if(s.isDirty) throw new InvalidOperationException("Save your own Basement edits first.");
        try
        {
            SceneManager.SetActiveScene(s);
            var route = s.GetRootGameObjects().SingleOrDefault(g=>g.name==BasementLayoutBuilder.RootName);
            if(route==null) throw new InvalidOperationException("Basement route pass is missing.");
            var surface=route.GetComponent<NavMeshSurface>();
            if(surface==null || surface.navMeshData==null) throw new InvalidOperationException("Basement nav bake is missing.");
            var nav=surface.navMeshData;
            string path=AssetDatabase.GetAssetPath(nav);
            var bodies=route.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled)
                .ToDictionary(c=>c,c=>c.transform.localToWorldMatrix);
            var warm=Scan("CS_SteelOcher");
            var cool=Scan("CS_SteelPetrol");
            var deck=Scan("CS_PatchDeck");
            var concrete=Scan("CS_Pavement");
            var indicatorC=Paint("Basement cyan guide - toned",new Color(.07f,.47f,.48f));
            var indicatorA=Paint("Basement amber guide - toned",new Color(.58f,.32f,.11f));

            var old=route.transform.Find(Marker);
            if(old==null)
            {
                BasementUndercityPass.RefreshPhysicalFinish(route.transform);
                old=Group(route.transform,Marker,Vector3.zero);
                TuneLocalLight(route.transform);
                Preview(old,"Basement realism 01 - scuffed service close",
                    new Vector3(3.30f,1.53f,13.84f),new Vector3(5.49f,1.12f,14.91f),62);
                Preview(old,"Basement realism 02 - exchange materials",
                    new Vector3(-.77f,1.49f,4.21f),new Vector3(-.09f,1.33f,6.17f),57);
                Preview(old,"Basement realism 03 - closer server relay",
                    new Vector3(-4.37f,1.52f,10.06f),new Vector3(-3.09f,1.11f,13.38f),64);
                LightWash(old,new Vector3(3.66f,2.52f,13.50f),new Vector3(6.25f,1.22f,14.19f),
                    new Color(.92f,.88f,.78f),5.2f,4.7f,75f);
                LightWash(old,new Vector3(-4.87f,2.65f,10.54f),new Vector3(-2.9f,1.24f,13.3f),
                    new Color(.76f,.91f,1f),4.6f,4.8f,73f);
            }

            var mats=route.GetComponentsInChildren<MeshRenderer>(true);
            int wallSlots=0, floorSlots=0, guides=0;
            foreach (var r in mats)
            {
                if(r.name is "Bunk cushion" or "Bunk padding")
                {
                    r.enabled=false; // old bright blockout primitives were never movement colliders
                    continue;
                }
                var current=r.sharedMaterials;
                bool changed=false;
                for(int i=0;i<current.Length;i++)
                {
                    if(current[i]==null)continue;
                    Material original=current[i], next=original;
                    switch(original.name)
                    {
                        case "Basement_WallWarm": next=warm; wallSlots++; break;
                        case "Basement_Wall": next=cool; wallSlots++; break;
                        case "RoutePass Wall":
                            next=r.transform.position.x>route.transform.position.x+.3f?warm:cool;
                            wallSlots++;
                            break;
                        case "Basement_Floor": next=concrete; floorSlots++; break;
                        case "RoutePass Deck": next=deck; floorSlots++; break;
                        case "RoutePass Cyan marker":
                            if(r.name.Contains("Edge",StringComparison.Ordinal) || r.name.Contains("marker",StringComparison.Ordinal) ||
                                r.name.Contains("Rib",StringComparison.Ordinal)) {next=indicatorC;guides++;}
                            break;
                        case "RoutePass Amber marker":
                            if(r.name.Contains("Edge",StringComparison.Ordinal) || r.name.Contains("marker",StringComparison.Ordinal) ||
                                r.name.Contains("Rib",StringComparison.Ordinal)) {next=indicatorA;guides++;}
                            break;
                    }
                    if(next!=original){current[i]=next;changed=true;}
                }
                if(changed)r.sharedMaterials=current;
            }
            if (!mats.Any(r=>r.name=="Deck plates" && r.sharedMaterials.Contains(concrete)))
                throw new InvalidOperationException("The realistic scan did not reach the large visible deck.");
            if (!mats.Any(r=>r.name=="Service room finish" && r.sharedMaterials.Contains(warm)) ||
                !mats.Any(r=>r.name=="Server room finish" && r.sharedMaterials.Contains(cool)))
                throw new InvalidOperationException("One of the main wall finishes still uses the old surface.");

            var after=route.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled).ToArray();
            if(after.Length!=bodies.Count || after.Any(c=>!bodies.TryGetValue(c,out var matrix) || matrix!=c.transform.localToWorldMatrix) ||
                surface.navMeshData!=nav || AssetDatabase.GetAssetPath(surface.navMeshData)!=path)
                throw new InvalidOperationException("Scanned paint pass attempted to change collision or NavMesh.");
            BasementLayoutBuilder.ValidateAndReport(s);
            EditorSceneManager.MarkSceneDirty(s);
            if(!EditorSceneManager.SaveScene(s))throw new InvalidOperationException("Could not save scanned Basement finish.");
            AssetDatabase.SaveAssets();
            Debug.Log($"BASEMENT_SCANS_READY walls={wallSlots} floor={floorSlots} tonedGuides={guides} " +
                $"warm={warm.GetTexture("_BaseMap").name} cool={cool.GetTexture("_BaseMap").name} floorScan={concrete.GetTexture("_BaseMap").name} navUnchanged=True");
        }
        finally
        {
            if(opened && s.IsValid())EditorSceneManager.CloseScene(s,true);
            if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
        }
    }

    private static Material Scan(string name)
    {
        var m=AssetDatabase.LoadAssetAtPath<Material>(Street+name+".mat");
        if(m==null || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap")==null ||
            !m.HasProperty("_BumpMap") || m.GetTexture("_BumpMap")==null)
            throw new InvalidOperationException("Expected physically textured art not imported: "+name);
        return m;
    }

    private static Material Paint(string name,Color color)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null)throw new InvalidOperationException("URP Unlit shader not found for wayfinding");
            m=new Material(shader){name=name,color=color};
            AssetDatabase.CreateAsset(m,path);
        }
        return m;
    }

    private static void TuneLocalLight(Transform root)
    {
        foreach(var l in root.GetComponentsInChildren<Light>(true))
        {
            if(l.type==LightType.Directional)continue;
            bool saturated=Mathf.Max(l.color.r,l.color.g,l.color.b)-Mathf.Min(l.color.r,l.color.g,l.color.b)>.31f;
            if(!saturated)continue;
            l.intensity*=.80f;
            l.color=Color.Lerp(l.color,new Color(.96f,.96f,.94f),.38f);
        }
    }

    private static void LightWash(Transform r,Vector3 at,Vector3 target,Color color,float intensity,float range,float angle)
    {
        var t=Group(r,"Neutral grazing material light",at);
        t.localRotation=Quaternion.LookRotation(target-at);
        var l=t.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=color;l.intensity=intensity;l.range=range;l.spotAngle=angle;
        l.innerSpotAngle=angle*.55f;l.shadows=LightShadows.None;
    }

    private static void Preview(Transform root,string name,Vector3 at,Vector3 target,float fov)
    {
        var t=Group(root,name,at);
        t.localRotation=Quaternion.LookRotation(target-at);
        var cam=t.gameObject.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=fov;cam.nearClipPlane=.075f;
    }

    private static Transform Group(Transform root,string name,Vector3 at)
    {var t=new GameObject(name).transform;t.SetParent(root,false);t.localPosition=at;return t;}
}
