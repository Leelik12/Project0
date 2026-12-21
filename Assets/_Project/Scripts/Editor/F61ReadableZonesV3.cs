using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// To be commissioned after F61CorpoLightingV2. Broad scene-authored light,
// from existing luminaires, no global exposure, diagnostic, or runtime script.
public static class F61ReadableZonesV3
{
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Color Gallery=new Color(.64f,.83f,1f);
    static readonly Color Corporate=new Color(.88f,.93f,1f);
    static readonly Color Amber=new Color(1f,.77f,.52f);
    static readonly Color Brass=new Color(1f,.85f,.68f);

    static void Set(Light l, Vector3 target, Color c,float power,float reach,float cone,float core,bool shadow)
    {
        var d=target-l.transform.position;
        if(d.sqrMagnitude<.02f)throw new InvalidOperationException("F61 luminaire cannot target itself");
        l.transform.rotation=Quaternion.LookRotation(d,Mathf.Abs(d.normalized.y)>.95f?Vector3.forward:Vector3.up);
        l.type=LightType.Spot;l.color=c;l.useColorTemperature=false;l.intensity=power;l.range=reach;
        l.spotAngle=cone;l.innerSpotAngle=core;l.shadows=shadow?LightShadows.Soft:LightShadows.None;
        if(shadow)l.shadowNearPlane=.08f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(l.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(l);
        EditorUtility.SetDirty(l);
    }

    public static void Apply(Scene scene)
    {
        if(!scene.isLoaded||scene.path!="Assets/_Project/Scenes/HighFloor.unity")
            throw new InvalidOperationException("Open production HighFloor before relighting sectors");
        var lights=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>(true)).ToArray();
        Light Tube(string number)=>lights.Single(l=>l.name=="Point Light" && l.transform.parent && l.transform.parent.name==(number==""?"WorkLamp":"WorkLamp ("+number+")"));
        Light Wash(string title)=>lights.Single(l=>l.name=="Localized spill / no shadow" && l.transform.parent && l.transform.parent.name.StartsWith(title,StringComparison.Ordinal));
        var bounces=lights.Where(l=>l.name=="F61 / Local bounced practical").ToArray();
        if(bounces.Length!=3)throw new InvalidOperationException("Unexpected F61 conference lighting fixture count");
        Light Bounce(float x,float z)=>bounces.Single(l=>Mathf.Abs(l.transform.position.x-x)<.4f&&Mathf.Abs(l.transform.position.z-z)<.7f);

        // Entry, mirrored by the strip at the glass line: give the sign and beam readable
        // vertical fill instead of more specular energy on the horizontal resin.
        Set(Tube(""),P(-117.20f,710.21f,40.93f),Gallery,8.4f,4.0f,104,57,false);
        Set(Tube("27"),P(-117.03f,709.88f,39.65f),Corporate,6.1f,4.6f,99,61,false);
        Set(Wash("Corpo north wall"),P(-124.86f,709.78f,39.14f),Gallery,5.2f,3.8f,95,54,false);

        // Commission the two original practical bounces as complementary grazing light
        // across the structural frame and across the lounge, not pointing into the floor.
        var portal=bounces.Single(l=>l.transform.position.x>-118.8f&&l.transform.position.x<-117.4f&&l.transform.position.z>24.7f&&l.transform.position.z<26.5f);
        // Visible amber transom diffuser centre (-117.797, 710.94, 25.025) on east face.
        // Source is 7.7cm out from lens and 4cm below so no spill originates inside fascia.
        portal.transform.position=P(-117.72f,710.90f,25.025f);
        Set(portal,P(-116.21f,709.81f,24.83f),Amber,7.2f,4.0f,118,68,false);
        var lounge=Bounce(-114.15f,25.09f);
        Set(lounge,P(-116.15f,709.84f,24.95f),Gallery,8.9f,5.7f,116,74,false);
        Set(Wash("Conference high fascia"),P(-117.52f,710.55f,25.15f),Corporate,6.4f,5.2f,110,65,false);

        // The exit has its own warm threshold. Cross light from the two built-in
        // fluorescent lenses picks up the cheeks of the podium and the original frame.
        Set(Tube("22"),P(-114.01f,710.00f,15.46f),Brass,9.0f,4.5f,108,66,true);
        Set(Tube("21"),P(-114.1f,709.95f,16.0f),Corporate,7.4f,5.1f,110,64,false);
        Set(Wash("Exit landing"),P(-114.18f,709.96f,15.65f),Gallery,6.1f,4.6f,107,63,false);
        Debug.Log("F61 READABLE ZONES V3: entry wall, conference opening, and lift dispatch cross-light. Nine existing lamps adjusted; no additional sources, materials, or global renderer/lighting changes.");
    }
}
