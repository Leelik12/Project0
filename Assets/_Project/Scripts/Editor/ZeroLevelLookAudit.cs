using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class ZeroLevelLookAudit
{
    const string Dir="Logs/LevelOverhaul/";
    public static void Run()
    {
        Directory.CreateDirectory(Dir);
        string[] names={"TheFirstLevel","Basement","HighFloor","Atrium","HappyRoomAndSmallBossfight","BossFight"};
        using var report=new StreamWriter(Dir+"SceneAudit.txt");
        foreach(string name in names)
        {
            var s=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+name+".unity");
            var roots=s.GetRootGameObjects();
            var players=roots.SelectMany(r=>r.GetComponentsInChildren<PlayerHealth>(true)).ToArray();
            var enemies=roots.SelectMany(r=>r.GetComponentsInChildren<EnemyStateManager>(true)).ToArray();
            var sceneLights=roots.SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Where(l=>l.enabled&&l.gameObject.activeInHierarchy).ToArray();
            report.WriteLine($"{name}: players={players.Length} enemies={enemies.Length}, active lights {sceneLights.Length}, ambient={RenderSettings.ambientMode}/{RenderSettings.ambientIntensity}, sky={RenderSettings.skybox}");
            foreach(var root in roots) report.WriteLine($" R {root.name}: {root.transform.position:F2} ({root.transform.childCount})");
            foreach(var e in enemies) report.WriteLine($" E {e.name}: {e.transform.position:F2} reach={e.attackDistance:F1}");
            foreach(var light in sceneLights.Take(28)) report.WriteLine($" L {light.name}: {light.type} {light.transform.position:F2} {light.intensity:F2}");
            foreach(var player in players)
            {
                var oldCamera=player.GetComponentsInChildren<Camera>(true).FirstOrDefault();
                var t=player.transform;
                report.WriteLine($" PLAYER {t.position:F2} facing={t.forward:F2}, camera={oldCamera?.transform.position} / {oldCamera?.transform.forward}");
                if(name!="TheFirstLevel"||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) continue;
                var go=new GameObject("Level audit camera");
                var camera=go.AddComponent<Camera>();
                camera.fieldOfView=70;
                camera.nearClipPlane=.07f;
                camera.farClipPlane=350;
                var eye=oldCamera!=null?oldCamera.transform.position:t.position+Vector3.up*1.65f;
                if(eye.y<t.position.y+.9f) eye=t.position+Vector3.up*1.65f;
                var forward=Vector3.ProjectOnPlane(oldCamera!=null?oldCamera.transform.forward:t.forward,Vector3.up).normalized;
                if(forward.sqrMagnitude<.1f) forward=t.forward;
                var rt=new RenderTexture(1440,810,24); camera.targetTexture=rt;
                for(int i=0;i<4;i++)
                {
                    camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(Quaternion.AngleAxis(i*90,Vector3.up)*forward));
                    camera.Render(); var previous=RenderTexture.active; RenderTexture.active=rt;
                    var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    File.WriteAllBytes($"{Dir}StreetBefore-{i}.jpg",tex.EncodeToJPG(90));
                    RenderTexture.active=previous;Object.DestroyImmediate(tex);
                }
                Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
            }
            report.Flush();
        }
    }
}
