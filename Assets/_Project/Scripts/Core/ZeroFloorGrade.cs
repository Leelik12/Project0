using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Scene-local grade between the authored base (0) and implant effects (100).</summary>
public sealed class ZeroFloorGrade : MonoBehaviour
{
    private VolumeProfile profile;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Listen()
    {
        SceneManager.activeSceneChanged -= SceneChanged;
        SceneManager.activeSceneChanged += SceneChanged;
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    private static ZeroFloorGrade current;
    // Keep an additive preview scene from grading the active floor.
    private static void Loaded(Scene scene, LoadSceneMode mode) {if (scene == SceneManager.GetActiveScene()) Apply(scene);}
    private static void SceneChanged(Scene before, Scene after) {Apply(after);}
    private static void Apply(Scene scene)
    {
        if (current && current.gameObject.scene==scene) return;
        if (current) { current.gameObject.SetActive(false); Destroy(current.gameObject); current=null; }
        if (!scene.isLoaded || !Settings(scene.name,out var tint,out var contrast,out var saturation,out var glow)) return;
        var go = new GameObject("Floor color: "+scene.name); SceneManager.MoveGameObjectToScene(go,scene);
        current=go.AddComponent<ZeroFloorGrade>();
        var v=go.AddComponent<Volume>(); v.isGlobal=true; v.priority=2; v.weight=1;
        var p=ScriptableObject.CreateInstance<VolumeProfile>(); current.profile=p; v.sharedProfile=p;
        var grade=p.Add<ColorAdjustments>(false); grade.colorFilter.Override(tint); grade.contrast.Override(contrast); grade.saturation.Override(saturation);
        // Low-end XR keeps its authored bloom policy; grade piggybacks on the existing color pass.
        if (!Application.isMobilePlatform) {var bloom=p.Add<Bloom>(false); bloom.intensity.Override(glow); bloom.threshold.Override(1.15f);}
    }

    public static bool Settings(string scene,out Color tint,out float contrast,out float saturation,out float glow)
    {
        switch(scene)
        {
            case "TheFirstLevel": tint=new Color(0.98f,0.96f,1); contrast=5;saturation=-3;glow=0.15f;return true;
            case "Basement": tint=new Color(0.89f,1,0.95f); contrast=8;saturation=-9;glow=0.17f;return true;
            case "HighFloor": tint=new Color(0.93f,0.97f,1); contrast=4;saturation=3;glow=0.11f;return true;
            case "HappyRoomAndSmallBossfight": tint=new Color(1,0.93f,0.91f); contrast=6;saturation=4;glow=0.13f;return true;
            case "BossFight": tint=new Color(1,0.90f,0.95f); contrast=7;saturation=-4;glow=0.19f;return true;
            default: tint=Color.white;contrast=saturation=glow=0;return false;
        }
    }
    private void OnDestroy() { if (profile) { foreach (var component in profile.components) if(component) Destroy(component); Destroy(profile); } if(current==this)current=null; }
}
