using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class ZeroTowerEpisodeAssembly
{
    private static readonly (string Scene,string Builder,bool NeedsEpisode)[] Order =
    {
        ("TheFirstLevel","ZeroEntryEpisodeBuild",true),
        ("Basement","ZeroBasementEpisodeBuild",true),
        ("HighFloor","ZeroHighFloorEpisodeBuild",true),
        ("Atrium","ZeroAtriumEpisodeBuild",true),
        ("HappyRoomAndSmallBossfight","ZeroFinaleEpisodeBuild",true),
        ("BossFight","ZeroFinaleEpisodeBuild",false)
    };

    public static void Preview() => Run(false);
    public static void SaveReviewed() => Run(true);
    public static void SaveEntryAndHighFloorVisuals() => Run(true, "TheFirstLevel,HighFloor");
    public static void SaveEarlyPolish() => Run(true, "TheFirstLevel,Basement");

    public static void PreviewHighFloor() => Run(false, "HighFloor");
    public static void PreviewEarly() => Run(false, "TheFirstLevel,Basement,HighFloor");
    private static void Run(bool save,string only=null)
    {
        Directory.CreateDirectory("Logs/LevelOverhaul");
        using var report=new StreamWriter("Logs/LevelOverhaul/Episodes-"+(save?"saved":"preview")+(only==null?"":"-"+only.Replace(",","_"))+".txt");
        bool hasFailure=false;
        foreach(var entry in Order.Where(x=>only==null || only.Split(',').Contains(x.Scene)))
        {
            var scenePath="Assets/_Project/Scenes/"+entry.Scene+".unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath)==null)
                throw new InvalidOperationException("Missing campaign scene "+scenePath);
            var editor=EditorSceneManager.OpenScene(scenePath);
            try
            {
                MethodInfo method=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(entry.Builder))
                    .Where(x=>x!=null)
                    .Select(x=>x.GetMethod("Apply",BindingFlags.Static|BindingFlags.Public,null,new[]{typeof(Scene),typeof(TextWriter)},null) ??
                        x.GetMethod("Apply",BindingFlags.Static|BindingFlags.Public,null,new[]{typeof(Scene)},null))
                    .FirstOrDefault(x=>x!=null);
                if(method==null) throw new InvalidOperationException("No authored scene builder "+entry.Builder+".Apply(Scene).");
                var output=method.Invoke(null,method.GetParameters().Length==2?new object[]{editor,report}:new object[]{editor});
                if(output is bool ok && !ok) throw new InvalidOperationException(entry.Builder+" rejected the current layout.");
                if(!editor.IsValid() || !editor.isLoaded || SceneManager.GetActiveScene()!=editor)
                    throw new InvalidOperationException("Builder changed the active scene instead of editing the requested scene.");
                var player=editor.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PlayerHealth>(true)).Single();
                var stages=editor.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerEpisode>(true)).ToArray();
                if(entry.NeedsEpisode)
                {
                    if(stages.Length!=1||!stages[0].IsConfigured)
                        throw new InvalidOperationException("Expected one preconfigured campaign objective.");
                    var origin=stages[0].EntryNavAnchor?stages[0].EntryNavAnchor.position:player.transform.position;
                    if(!Reachable(editor,origin,stages[0].Checkpoint.position,out var metres))
                        throw new InvalidOperationException("Cannot reach the initial objective on the baked NavMesh.");
                    report.WriteLine($"{entry.Scene} | {stages[0].Objective} | initial path {metres:F1} m");
                }
                else report.WriteLine(entry.Scene+" | validated roof assembler; its old boss progression stays authoritative");
                if(save&&!EditorSceneManager.SaveScene(editor))
                    throw new IOException("Unable to save "+entry.Scene);
                report.WriteLine(entry.Scene+" "+(save?"SAVED":"PREVIEW OK"));
                report.Flush();
            }
            catch(Exception e)
            {
                report.WriteLine($"FAIL {entry.Scene}: {e.InnerException??e}");
                report.Flush();
                if(save) throw;
                hasFailure=true;
            }
        }
        if(hasFailure) throw new InvalidOperationException("At least one layout failed. Read the report for individual scenes.");
        report.WriteLine("Requested scene layouts checked. Distance is a navigation check, not campaign duration.");
    }

    private static bool Reachable(Scene scene,Vector3 start,Vector3 target,out float distance)
    {
        distance=0;
        var surfaces=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>(true))
            .Where(s=>s.navMeshData!=null&&s.gameObject.activeInHierarchy).ToArray();
        foreach(var surface in surfaces)
        {
            surface.AddData();
            var filter=new NavMeshQueryFilter{agentTypeID=surface.agentTypeID,areaMask=NavMesh.AllAreas};
            if(!NavMesh.SamplePosition(start,out var from,2.4f,filter)||
               !NavMesh.SamplePosition(target,out var to,2.0f,filter))continue;
            var path=new NavMeshPath();
            if(!NavMesh.CalculatePath(from.position,to.position,filter,path)||path.status!=NavMeshPathStatus.PathComplete)
                continue;
            var corners=path.corners;
            for(int i=1;i<corners.Length;i++)distance+=Vector3.Distance(corners[i-1],corners[i]);
            return true;
        }
        return false;
    }
}
