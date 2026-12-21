using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Read-only captures of the on-disk production scene. Batch mode with a real GPU, not -nographics.
public static class F61ArchitectureVisualQA
{
    const string ScenePath = "Assets/_Project/Scenes/HighFloor.unity";
    const int Width = 1600, Height = 1000;

    readonly struct Shot
    {
        public readonly string Name;
        public readonly Vector3 Eye, At;
        public readonly float Fov;
        public readonly bool Rake;
        public Shot(string name, Vector3 eye, Vector3 at, float fov = 62f, bool rake = false)
        { Name = name; Eye = eye; At = at; Fov = fov; Rake = rake; }
    }

    static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

    // Fixed world coordinates shared by both runs: a geometry change must not reframe the camera.
    static readonly Shot[] Shots = {
        new Shot("01-entry-eye", P(-116.85f,710.42f,38.94f),P(-125.4f,710.18f,38.82f)),
        new Shot("02-service-eye",P(-137.25f,710.42f,25.9f),P(-139.0f,710.11f,22.08f)),
        new Shot("03-conference-eye",P(-116.79f,710.46f,25.89f),P(-112.1f,709.78f,24.22f)),
        new Shot("04-terrace-eye",P(-111.38f,711.50f,22.09f),P(-115.7f,709.80f,25.8f)),
        new Shot("05-exit-eye",P(-113.38f,710.33f,17.97f),P(-112.84f,710.06f,15.26f)),
        new Shot("06-entry-wall-close",P(-117.63f,710.38f,39.66f),P(-117.05f,710.1f,40.93f),53),
        new Shot("07-entry-floor-close",P(-122.12f,709.68f,38.5f),P(-123.25f,708.8f,38.85f),55),
        new Shot("08-service-wall-close",P(-138.53f,710.42f,22.76f),P(-139.82f,710.20f,22.16f),52),
        new Shot("09-conference-floor-close",P(-116.55f,709.71f,25.7f),P(-115.62f,708.89f,26.30f),55),
        new Shot("10-exit-floor-close",P(-113.14f,709.72f,17.56f),P(-113.14f,708.81f,16.23f),55),
        new Shot("11-service-wall-grazing",P(-138.53f,710.42f,22.76f),P(-139.82f,710.20f,22.16f),52,true),
        new Shot("12-conference-floor-grazing",P(-116.55f,709.71f,25.7f),P(-115.62f,708.89f,26.30f),55,true)
    };

    public static void Before() => Run("before");
    public static void After() => Run("after");

    static void Run(string pass)
    {
        if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("Run in a separate Unity batch process with GPU (no -nographics).");
        if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            throw new InvalidOperationException("Expected production URP pipeline.");

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.isLoaded || scene.isDirty) throw new InvalidOperationException("Expected a clean loaded HighFloor.");
        var originalRoots = scene.GetRootGameObjects().Select(r=>r.GetInstanceID()).OrderBy(id=>id).ToArray();
        var output = Path.GetFullPath("Logs/LevelOverhaul/F61ArchitectureQA/" + pass);
        Directory.CreateDirectory(output);
        var report = new List<string>{"shot\teyeXYZ\ttargetXYZ\tfov\tlight\tmeanByteLuma\tcontrastP95minusP05\tcenterCollider"};
        var defects = new List<string>();
        var scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var prev = RenderTexture.active;
        Camera cam = null;
        RenderTexture rt = null;
        try
        {
            SceneManager.SetActiveScene(scratch);
            var cameraObject = new GameObject("QA camera", typeof(Camera));
            var lampObject = new GameObject("QA diagnostic light", typeof(Light));
            cam = cameraObject.GetComponent<Camera>();
            cam.enabled=false;
            var data=cam.GetUniversalAdditionalCameraData();
            data.allowXRRendering=false; data.renderType=CameraRenderType.Base;
            // Keep the live level's visual profile (e.g. Bloom / night exposure) if present.
            var source=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(c=>c.CompareTag("MainCamera"));
            if(source!=null)
            {
                cam.clearFlags=source.clearFlags;cam.backgroundColor=source.backgroundColor;
                cam.cullingMask=source.cullingMask;cam.allowHDR=source.allowHDR;
                if(source.TryGetComponent<UniversalAdditionalCameraData>(out var s))
                {data.renderPostProcessing=s.renderPostProcessing;data.volumeLayerMask=s.volumeLayerMask;}
            }
            data.volumeTrigger=cam.transform;
            cam.nearClipPlane=.04f;cam.farClipPlane=160;cam.useOcclusionCulling=false;cam.aspect=(float)Width/Height;
            var lamp=lampObject.GetComponent<Light>();lamp.type=LightType.Spot;
            lamp.spotAngle=65;lamp.innerSpotAngle=40;lamp.range=5;lamp.intensity=8;
            lamp.color=new Color(1f,.88f,.76f);lamp.shadows=LightShadows.None;lamp.enabled=false;
            SceneManager.SetActiveScene(scene);
            Physics.SyncTransforms();
            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32){antiAliasing=1};
            rt.Create();
            foreach (var shot in Shots)
            {
                var dir=(shot.At-shot.Eye).normalized;
                cam.transform.SetPositionAndRotation(shot.Eye,Quaternion.LookRotation(dir,Vector3.up));
                cam.fieldOfView=shot.Fov;
                lamp.enabled=shot.Rake;
                if(shot.Rake)
                {
                    bool wall=shot.Name.Contains("wall");
                    var lp=shot.At+(wall?P(.29f,.30f,-1.30f):P(-.95f,.26f,.58f));
                    lamp.transform.SetPositionAndRotation(lp,Quaternion.LookRotation(shot.At-lp,Vector3.up));
                }
                var req = new UniversalRenderPipeline.SingleCameraRequest {destination=rt};
                if(!RenderPipeline.SupportsRenderRequest(cam,req)) throw new InvalidOperationException("URP camera render request not supported.");
                RenderPipeline.SubmitRenderRequest(cam,req);
                RenderTexture.active=rt;
                var img=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                try
                {
                    img.ReadPixels(new Rect(0,0,Width,Height),0,0,false);img.Apply(false,false);
                    var samples=new List<int>();var px=img.GetPixels32();
                    for(int y=8;y<Height;y+=16) for(int x=8;x<Width;x+=16)
                    {var c=px[y*Width+x];samples.Add((c.r*54+c.g*183+c.b*19)/256);}
                    samples.Sort();
                    int spread=samples[samples.Count*95/100]-samples[samples.Count*5/100];
                    float mean=(float)samples.Average();
                    string collider="none";
                    if(Physics.Raycast(shot.Eye,dir,out var h,35f,~0,QueryTriggerInteraction.Ignore))
                        collider=h.collider.name+" @ "+h.distance.ToString("F2",CultureInfo.InvariantCulture)+"m";
                    File.WriteAllBytes(Path.Combine(output,shot.Name+".png"),img.EncodeToPNG());
                    report.Add(FormattableString.Invariant($"{shot.Name}\t{shot.Eye:F3}\t{shot.At:F3}\t{shot.Fov}\t{(shot.Rake?"diagnostic":"scene")}\t{mean:F2}\t{spread}\t{collider}"));
                    if(mean<1.5f||mean>253.5f||spread<3) defects.Add(shot.Name+" possibly blank/flat");
                    if(collider!="none" && h.distance<.10f) defects.Add(shot.Name+" geometry within 10cm of lens");
                }
                finally{Object.DestroyImmediate(img);RenderTexture.active=prev;}
            }
        }
        finally
        {
            if(cam!=null)cam.targetTexture=null;
            RenderTexture.active=prev;
            if(rt!=null){rt.Release();Object.DestroyImmediate(rt);}
            EditorSceneManager.CloseScene(scratch,true);
            File.WriteAllLines(Path.Combine(output,"shots.tsv"),report);
        }
        bool unchanged=!scene.isDirty && originalRoots.SequenceEqual(scene.GetRootGameObjects().Select(r=>r.GetInstanceID()).OrderBy(id=>id));
        if(!unchanged)throw new InvalidOperationException("Loaded HighFloor changed during capture; not saved.");
        if(defects.Count!=0) throw new InvalidOperationException(string.Join("; ",defects));
        Debug.Log($"F61 {pass}: {Shots.Length} architecture captures; no HighFloor writes. Inspect PNGs; histogram checks do not prove art quality.");
    }
}


