using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene-instance commissioning, never a global grade, project lightmap or prefab edit.
// The existing 28 ceiling tubes each used a ten-metre, shadow-casting omnidirectional light.
// On a two-metre storey that spends most of its light/shadow budget above the ceiling.
// Keep the original luminaire and wire the virtual source to its lens.
public static class F61CorpoLightingV2
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    static readonly Color Corporate = new Color(.83f,.93f,1f);
    static readonly Color Public = new Color(.98f,.90f,.77f);
    static readonly Color Service = new Color(1f,.84f,.67f);
    static readonly Color ColdSignal = new Color(.42f,.83f,1f);
    static readonly Color WarmSignal = new Color(1f,.74f,.49f);

    static int TubeNumber(string name)
    {
        if(name == "WorkLamp") return 0;
        if(!name.StartsWith("WorkLamp (",StringComparison.Ordinal) || !name.EndsWith(")",StringComparison.Ordinal)) return -1;
        return int.TryParse(name.Substring(10,name.Length-11),out int id) ? id : -1;
    }

    static void Fix(Light l, Vector3 origin, Vector3 target, Color c, float power, float distance, float cone, float core, bool cast)
    {
        l.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(target-origin,Vector3.forward));
        l.type=LightType.Spot;
        l.color=c; l.useColorTemperature=false; l.intensity=power;
        l.range=distance; l.spotAngle=cone; l.innerSpotAngle=core;
        l.shadows=cast?LightShadows.Soft:LightShadows.None;
        if(cast) l.shadowNearPlane=.08f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(l.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(l);
        EditorUtility.SetDirty(l);
    }

    public static void Apply(Scene scene)
    {
        if(!scene.IsValid()||!scene.isLoaded||scene.path!=ScenePath)
            throw new InvalidOperationException("F61 lighting requires the open production HighFloor scene.");
        var lights=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).ToArray();
        // Confirm exact prefab identity to avoid touching a weapon, a hologram or an enemy.
        var tubes=lights.Where(l=> l.transform.parent!=null && TubeNumber(l.transform.parent.name)>=0 &&
            AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(l)).EndsWith("/WorkLamp.prefab",StringComparison.OrdinalIgnoreCase)).ToArray();
        var spills=lights.Where(l=>l.name=="Localized spill / no shadow" && l.transform.parent!=null &&
            l.transform.parent.parent!=null && l.transform.parent.parent.name=="Night route / integrated practicals").ToArray();
        if(tubes.Length!=28||spills.Length!=5)throw new InvalidOperationException($"Unexpected F61 physical light rig: {tubes.Length} tubes, {spills.Length} wall lights.");
        if(tubes.Any(l=>l.transform.parent.GetComponent<MeshRenderer>()==null))
            throw new InvalidOperationException("F61 ceiling tube has no corresponding lens renderer.");

        int active=0,shadowed=0;
        foreach(var l in tubes)
        {
            if(!l.enabled||!l.gameObject.activeInHierarchy)continue;
            int id=TubeNumber(l.transform.parent.name);
            var b=l.transform.parent.GetComponent<MeshRenderer>().bounds;
            var origin=new Vector3(b.center.x,b.min.y-.055f,b.center.z);
            // Hands, faces and terminal users need side light. Stagger the lit pools
            // slightly along the walk rather than dropping ninety-degree cones directly overhead.
            var aim=new Vector3((id%3-1)*.34f,-1.62f,(id%2==0?.58f:-.48f));
            var color=Corporate;
            float power=4.7f, reach=4.9f;
            bool key=id==1||id==3||id==8||id==11||id==18||id==22;
            if(id>=8&&id<=17)
            {
                // Workshop: warm working light in the storage aisles, cool light at intersections.
                color=(id==8||id==13||id==16)?Public:Service;
                power=id==8||id==10?7.8f:5.7f;reach=4.8f;
                if(id==8)aim=new Vector3(-.25f,-1.18f,-1.16f);
                if(id==10)aim=new Vector3(-.80f,-1.33f,1.04f);
            }
            else if(id==0||id==1||id==2||id==27)
            {
                color=id==1?Public:Corporate;power=id==1?7.1f:5.4f;
                aim=new Vector3(id%2==0?-1.03f:.83f,-1.42f,-.21f);reach=5.1f;
            }
            else if(id>=18&&id<=22){color=id==22?Public:Corporate;power=id==22?6.0f:4.3f;}
            Fix(l,origin,origin+aim,color,power,reach,114f,62f,key);
            active++;if(key)shadowed++;
        }

        foreach(var l in spills)
        {
            var a=l.transform.parent;var n=a.name;var axis=a.forward;
            bool warm=n.StartsWith("West return",StringComparison.Ordinal)||n.StartsWith("Service bend",StringComparison.Ordinal);
            bool high=n.StartsWith("Conference high",StringComparison.Ordinal);
            // The previous installers aimed 34cm in front of the wall and back along it.
            // That made the enamel sparkle while a person one metre away stayed black.
            // Keep the colored edge on its own wall channel; throw the spill into the walk.
            Vector3 p=a.position+axis*.105f;
            Vector3 d=axis*(high?1.40f:1.04f) + Vector3.down*(high?1.15f:.80f);
            d+=a.right*(warm?.24f:-.14f);
            Fix(l,p,p+d,warm?WarmSignal:ColdSignal,high?4.6f:(warm?4.25f:4.1f),high?4.3f:3.85f,101f,49f,false);
        }
        Debug.Log($"F61 corpo relight: {active}/{tubes.Length} active existing tube lenses, {shadowed} shadowed spot keys, {spills.Length} redirected architectural spills; no new light/renderer/collider, no ambient/exposure change.");
    }
}
