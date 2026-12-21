using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

static class F61TableCloseQA
{
    const string Out="Logs/LevelOverhaul/";
    public static void Run()
    {
        if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) throw new InvalidOperationException("GPU required");
        var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/HighFloor.unity");
        var table=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Central walnut conference table / close combat flank");
        var shell=table.Cast<Transform>().Single(t=>t.name=="F61 / Painter finished table").GetComponentsInChildren<MeshRenderer>();
        var art=shell[0].sharedMaterial;
        if(!art || shell.Any(x=>x.sharedMaterial!=art)) throw new InvalidOperationException("Unexpected material assignment");
        var normal=art.GetTexture("_BumpMap");
        var ti=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal));
        Debug.Log($"F61 normal {normal.width}x{normal.height} type={ti.textureType} sRGB={ti.sRGBTexture} flipGreen={ti.flipGreenChannel} compress={ti.textureCompression}");
        var cams=new GameObject("F61 QA temporary camera");
        var cam=cams.AddComponent<Camera>();cam.enabled=false;
        cam.GetUniversalAdditionalCameraData().allowXRRendering=false;
        cam.nearClipPlane=.018f;cam.farClipPlane=50f;cam.fieldOfView=51;
        cam.useOcclusionCulling=false;
        var rt=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGB32){antiAliasing=1};
        var prior=RenderTexture.active;
        var test=new Material(art);
        var lighting=new GameObject("F61 QA temporary grazing light");
        var lamp=lighting.AddComponent<Light>();lamp.type=LightType.Spot;lamp.spotAngle=72;lamp.innerSpotAngle=49;lamp.range=4;lamp.intensity=8;
        lamp.color=new Color(1f,.88f,.76f);lamp.shadows=LightShadows.None;lamp.enabled=false;
        void SetEye(Vector3 eye,Vector3 at) {
            var w=table.TransformPoint(eye); var target=table.TransformPoint(at);
            cam.transform.SetPositionAndRotation(w,Quaternion.LookRotation(target-w));
        }
        void Frame(string name) {
            var req=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
            if(RenderPipeline.SupportsRenderRequest(cam,req))RenderPipeline.SubmitRenderRequest(cam,req);
            else {cam.targetTexture=rt;cam.Render();}
            RenderTexture.active=rt;
            var img=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try {img.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);img.Apply();File.WriteAllBytes(Out+"F61-"+name+".png",img.EncodeToPNG());}
            finally {Object.DestroyImmediate(img);RenderTexture.active=prior;}
        }
        try {
            var eye=new Vector3(1.34f,1.90f,-1.62f);
            var at=new Vector3(.65f,.82f,-.27f);
            SetEye(eye,at);
            Frame("EyeClose-Scene");
            var le=table.TransformPoint(new Vector3(1.23f,1.30f,-1.13f));
            var la=table.TransformPoint(new Vector3(.94f,.82f,-.21f));
            lighting.transform.SetPositionAndRotation(le,Quaternion.LookRotation(la-le));lamp.enabled=true;
            SetEye(new Vector3(1.92f,1.18f,-1.05f),new Vector3(.94f,.80f,-.27f));
            Frame("Raking-Imported");
            foreach(var r in shell)r.sharedMaterial=test;
            test.DisableKeyword("_NORMALMAP");
            Frame("Raking-NormalOff");
            test.EnableKeyword("_NORMALMAP");
            test.SetFloat("_Smoothness",.30f);
            Frame("Raking-LowGloss");
            Debug.Log("F61 CLOSE QA PASS; no scene or material saved.");
        }
        finally {
            foreach(var r in shell) if(r)r.sharedMaterial=art;
            cam.targetTexture=null; RenderTexture.active=prior; rt.Release();
            Object.DestroyImmediate(rt); Object.DestroyImmediate(test);Object.DestroyImmediate(lighting);Object.DestroyImmediate(cams);
        }
    }
}


