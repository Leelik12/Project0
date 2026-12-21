// Editor-only synthetic campaign integration QA. Start in dedicated editor without -quit.
// Existing scenes are loaded exactly as saved. This fixture never saves a scene.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class TowerCampaignPlayProbe
{
    const string Armed="TechnoDeath.CampaignQA.Armed";
    const string ExitCode="TechnoDeath.CampaignQA.Exit";
    const string Out="Logs/TowerCampaignQA";
    const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static readonly Stack<IEnumerator> Steps=new();
    static readonly Stopwatch Wall=new();
    static readonly MethodInfo Enter=typeof(SceneLoaderBase).GetMethod("OnTriggerEnter",Instance);
    static readonly MethodInfo Leave=typeof(SceneLoaderBase).GetMethod("OnTriggerExit",Instance);
    static readonly FieldInfo Profile=typeof(JsonPrefs).GetField("profile",BindingFlags.Static|BindingFlags.NonPublic);
    static readonly FieldInfo Cassette=typeof(EntrySortingEpisode).GetField("cassette",Instance);
    static StreamWriter log, csv;
    static int fails, passes, warnings, frames, shots, killed, hits, branchCompleted;
    static double damage;
    static string scope="boot", branch="setup";
    static double tickFrom;
    static Collider synthetic;
    static bool Ending, roofWon;
    static readonly HashSet<string> Captured=new();
    static TowerCampaignPlayProbe()=>EditorApplication.playModeStateChanged+=PlayState;

    public static void Begin()
    {
        if (!Application.isBatchMode || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run TowerCampaignPlayProbe.Begin in standalone batch Editor.");
        if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new InvalidOperationException("Proof images need a GPU context; omit -nographics.");
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out,"Result.txt"),"RUNNING\n");
        // No real initial scene Awake may access the user's profile before profile isolation.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Armed,true);
        SessionState.SetInt(ExitCode,2);
        EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;
    }

    static void PlayState(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Armed,false)) return;
        if (state==PlayModeStateChange.EnteredPlayMode)
        {
            log=new StreamWriter(Path.Combine(Out,"Trace.txt"),false){AutoFlush=true};
            csv=new StreamWriter(Path.Combine(Out,"Telemetry.csv"),false){AutoFlush=true};
            csv.WriteLine("branch,scene,event,wall_seconds,run_unscaled_seconds,fixture_active_scene_seconds,fixture_active_route_seconds,enemies_remaining,kills_since_scene,hits_since_scene,damage_to_player_since_scene,note");
            Wall.Restart(); frames=-1; Ending=false;
            Application.logMessageReceived+=OnLog;
            GameEvents.EnemyKilled+=OnKilled;
            GameEvents.EnemyHit+=OnHit;
            GameEvents.PlayerDamaged+=OnPlayerDamage;
            EditorApplication.update+=Pump;
            Steps.Push(Run());
        }
        else if (state==PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseBool(Armed);
            int code=SessionState.GetInt(ExitCode,2);
            SessionState.EraseInt(ExitCode);
            EditorApplication.Exit(code);
        }
    }

    static void OnLog(string s,string stack,LogType type)
    {
        if(type==LogType.Warning){warnings++;log?.WriteLine($"ENGINE_WARNING [{scope}] {s}");}
        else if(type is LogType.Error or LogType.Assert or LogType.Exception)
        {
            fails++;
            log?.WriteLine($"ENGINE_{type} [{scope}] {s} {stack.Split('\n')[0]}");
        }
    }
    static void OnKilled(EnemyHealth h) {if(h&&h.gameObject.scene==SceneManager.GetActiveScene())killed++;}
    static void OnHit(EnemyHitInfo h) {if(h.Enemy&&h.Enemy.gameObject.scene==SceneManager.GetActiveScene())hits++;}
    static void OnPlayerDamage(float amount){if(amount>0)damage+=amount;}

    static void Pump()
    {
        if (Ending || frames==Time.frameCount) return;
        frames=Time.frameCount;
        try
        {
            if(Wall.Elapsed.TotalSeconds>380)throw new TimeoutException("Campaign fixture exceeded six minutes.");
            while (Steps.Count>0)
            {
                IEnumerator it=Steps.Peek();
                if(!it.MoveNext()){(it as IDisposable)?.Dispose();Steps.Pop();continue;}
                if(it.Current is IEnumerator child){Steps.Push(child);continue;}
                return;
            }
        }
        catch(Exception e)
        {
            fails++;
            log?.WriteLine($"ABORT [{scope}] {e}");
        }
        Finish();
    }

    static void Finish()
    {
        if(Ending)return;
        Ending=true;
        EditorApplication.update-=Pump;
        Application.logMessageReceived-=OnLog;
        GameEvents.EnemyKilled-=OnKilled;
        GameEvents.EnemyHit-=OnHit;
        GameEvents.PlayerDamaged-=OnPlayerDamage;
        string final=$"branchesCompleted={branchCompleted}/2 alternateBranches={alternateBranches}/2 resumeContracts={resumeContracts}/2 arcadeContracts={arcadeContracts}/1 wavesContracts={wavesContracts}/1 phasesPassed={passes} hardFailures={fails} engineWarnings={warnings} images={shots} wallSeconds={N(Wall.Elapsed.TotalSeconds)}";
        log?.WriteLine(final); log?.Dispose(); csv?.Dispose();
        File.WriteAllText(Path.Combine(Out,"Result.txt"),
            final+"\nSynthetic Editor Play Mode: no human input, headset, baseline, human completion-time, or FPS measurement.\nActive split is a QA action window excluding capture, shop, loading, and rooftop victory cinematic; not player time.\n");
        SessionState.SetInt(ExitCode,fails==0 && branchCompleted==2 && alternateBranches==2 && resumeContracts==2 && arcadeContracts==1 && wavesContracts==1?0:1);
        EditorApplication.isPlaying=false;
    }

    static void Note(string message)
    {
        log.WriteLine($"INFO [{scope}] {message}");
        Debug.Log("TOWER_CAMPAIGN_QA ["+scope+"] "+message);
    }
    static bool Check(bool ok,string message)
    {
        if(ok)passes++;else fails++;
        log.WriteLine((ok?"PASS ":"FAIL ")+$"[{scope}] {message}");
        return ok;
    }
    static string N(double d)=>d.ToString("0.000",CultureInfo.InvariantCulture);
    static string C(string s)=>"\""+(s??"").Replace("\"","\"\"")+"\"";
    static void WriteTick(string ev,string note="")
    {
        Scene s=SceneManager.GetActiveScene();
        csv.WriteLine(string.Join(",",C(branch),C(s.name),C(ev),N(Wall.Elapsed.TotalSeconds-tickFrom),N(GameState.RunTime),N(SceneActiveSeconds),N(RouteActiveSeconds),
            LevelManager.EnemiesRemaining,killed,hits,N(damage),C(note)));
    }

    static T One<T>() where T:Component => All<T>().FirstOrDefault();
    static T[] All<T>() where T:Component =>
        SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true))
            .Where(x=>x.gameObject.activeInHierarchy).ToArray();
    static IEnumerator Frames(int count){for(int i=0;i<count;i++)yield return null;}
    static IEnumerator Wait(Func<bool> ready,float seconds)
    {
        double until=Wall.Elapsed.TotalSeconds+seconds;
        while(!ready()&&Wall.Elapsed.TotalSeconds<until)yield return null;
    }
    static IEnumerator SceneReady(int index,float seconds=45)
    {
        yield return Wait(()=>SceneManager.GetActiveScene().buildIndex==index,seconds);
        yield return Frames(4);
    }
    static IEnumerator Load(int index)
    {
        var scene=SceneManager.LoadSceneAsync(index,LoadSceneMode.Single);
        if(scene==null)throw new InvalidOperationException("No AsyncOperation for build scene "+index);
        yield return SceneReady(index);
    }
    static void BeginStage(string name)
    {
        scope=branch+"/"+name;
        ClearActiveStage();
        tickFrom=Wall.Elapsed.TotalSeconds;
        killed=hits=0;damage=0;
        WriteTick("start");
    }

    static IEnumerator Run()
    {
        if (Profile==null || Enter==null || Leave==null) throw new InvalidOperationException("QA harness no longer matches profile/trigger APIs.");
        // Explicit private runtime seam: ordinary campaign saves write only this disposable profile,
        // never the production persistentDataPath JSON or Editor PlayerPrefs.
        string sandbox=Path.GetFullPath(Path.Combine(Out,"Profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".json"));
        Profile.SetValue(null,new JsonGameProfile(sandbox));
        if (Profile.GetValue(null) is not JsonGameProfile) throw new InvalidOperationException("QA profile isolation did not bind.");
        Note("QA profile isolated to "+sandbox+"; not loading current user profile.");
        Note("Graphics="+SystemInfo.graphicsDeviceType+" XRDeviceActive="+UnityEngine.XR.XRSettings.isDeviceActive+"; no human headset/input measurement.");
        var carrier=new GameObject("QA synthetic Player-tagged trigger payload");
        carrier.tag="Player";
        Object.DontDestroyOnLoad(carrier);
        var sphere=carrier.AddComponent<SphereCollider>();
        sphere.radius=.01f;
        carrier.transform.position=new Vector3(123456,123456,123456);
        synthetic=sphere;
        foreach(int b in new[]{GameState.FirstFloorScene,CampaignRoute.Basement,CampaignRoute.HighFloor,GameState.AtriumScene,CampaignRoute.Hall,CampaignRoute.Roof})
            Check(Application.CanStreamedLevelBeLoaded(b),"build index "+b+" loadable");
        foreach(var route in new[]{CampaignBranch.HighFloor,CampaignBranch.Atrium})
            yield return Route(route);
        yield return LocalThirdFloor(CampaignBranch.HighFloor);
        yield return LocalThirdFloor(CampaignBranch.Atrium);
        yield return ArcadeContract();
        yield return ArcadeWavesSmoke();
    }

    static IEnumerator Route(CampaignBranch route)
    {
        branch=route.ToString();scope=branch+"/start";roofWon=false;routeActiveSeconds=0;
        GameState.Difficulty=false;
        GameState.BeginNewRun();
        // Both coverage runs get the same authored-hazard order, including a real automatic extra wave.
        GameState.RunSeed=Enumerable.Range(1,250).First(s=>new FloorRules(s,3,false).Kind==FloorRules.Hazard.SecondWave);
        GameState.RunInProgress=true;
        GameState.RunTime=0f;
        RandomInit(GameState.RunSeed);
        yield return Load(GameState.FirstFloorScene);
        if(!Check(SceneManager.GetActiveScene().buildIndex==GameState.FirstFloorScene,"FirstLevel loads"))yield break;
        int middle=route==CampaignBranch.HighFloor?CampaignRoute.HighFloor:GameState.AtriumScene;
        foreach(int floor in new[]{GameState.FirstFloorScene,CampaignRoute.Basement,middle,CampaignRoute.Hall})
        {
            if(!Check(SceneManager.GetActiveScene().buildIndex==floor,"actual campaign scene reached "+floor))yield break;
            yield return Floor(floor,route);
            if(!Check(SceneManager.GetActiveScene().buildIndex==GameState.UpgradeShopScene,"real floor elevator loaded shop"))yield break;
            int next=CampaignRoute.NextCombatScene(floor,route);
            yield return Shop(floor,route,next);
            if(!Check(SceneManager.GetActiveScene().buildIndex==next,"real shop elevator loaded expected combat scene "+next))yield break;
        }
        yield return Roof(route);
        if (roofWon)branchCompleted++;
    }

    static void RandomInit(int seed)=>UnityEngine.Random.InitState(seed);

    static IEnumerator Floor(int floor,CampaignBranch route,bool alternate=false)
    {
        BeginStage(SceneManager.GetActiveScene().name);
        var player=PlayerHealth.Current;
        var manager=One<LevelManager>();
        var exit=One<ElevatorController>();
        var eps=All<TowerEpisode>().Where(e=>e.IsConfigured).ToArray();
        bool configured=Check(eps.Length==1,$"one configured TowerEpisode found (actual {eps.Length})");
        var episode=eps.FirstOrDefault();
        if (!Check(player && manager && exit, "authored runtime player, floor manager and elevator available"))yield break;
        // Don't fake a healthy result by making NPCs unable to hit; use a QA-only larger player health budget.
        // Enemy death/health are always routed through their normal registered runtime handlers.
        player.AddMaxHealth(8000);
        MeasureNav(episode && episode.EntryNavAnchor?episode.EntryNavAnchor.position:player.transform.position,
            episode?episode.Checkpoint.position:exit.transform.position,"arrival polygon->episode/exit");
        var exitTrigger=exit.GetComponents<Collider>().FirstOrDefault(c=>c.enabled && c.isTrigger);
        Check(exitTrigger,"authored exit elevator has enabled trigger on the controller object");
        if(exitTrigger)MeasureNav(episode?episode.Checkpoint.position:player.transform.position,exitTrigger.bounds.center,"episode->exit");
        CaptureSpawn(player,SceneManager.GetActiveScene().name+"-Spawn");
        if (episode) CaptureCheckpoint(episode,SceneManager.GetActiveScene().name+"-Episode");
        StartActiveStage();
        HitTrigger(exit,true);
        yield return Frames(5);
        Check(SceneManager.GetActiveScene().buildIndex==floor && !GameState.LevelCleared,"exit occupancy before combat/objective cannot skip floor");
        HitTrigger(exit,false);

        if(floor==CampaignRoute.Basement)
        {
            var choice=One<BasementRouteChoice>();
            if(Check(choice,"Basement authored branch control present"))
            {
                var wanted=route==CampaignBranch.HighFloor?BasementRouteChoice.Path.Server:BasementRouteChoice.Path.Service;
                var threshold=wanted==BasementRouteChoice.Path.Server?choice.serverThreshold:choice.serviceThreshold;
                if(Check(threshold && threshold.enabled,"branch threshold exists for "+wanted))
                {
                    Vector3 eyes=Camera.main?Camera.main.transform.position:player.transform.position;
                    Vector3 root=player.transform.position;
                    var target=threshold.bounds.center;
                    target.y-=.8f;
                    target.x-=eyes.x-root.x;target.z-=eyes.z-root.z;
                    var cc=player.GetComponent<CharacterController>();bool was=cc && cc.enabled;
                    if(was)cc.enabled=false;
                    player.transform.position=target;
                    if(was)cc.enabled=true;
                    Physics.SyncTransforms();
                    yield return Wait(()=>choice.Selected==wanted,2);
                }
                if (!Check(choice.Selected==wanted,"actual position-gated route selected: "+wanted))
                    choice.Select(wanted); // coverage recovery only, failure remains recorded.
            }
        }

        // Test an objective-first floor and a combat-first floor on both campaigns. Cases with
        // gated encounter spawns are driven by their own stage controller instead of clearing callbacks.
        if ((floor==CampaignRoute.HighFloor || floor==GameState.AtriumScene) && configured)
        {
            yield return KillRoster(manager,stopAtZero:true);
            if(!episode.IsComplete)
                Check(!GameState.LevelCleared,"no elevator unlock with living episode after roster clear");
        }
        if(configured)yield return DriveEpisode(floor,route,episode,manager,alternate);
        WriteTick("objective",episode?episode.Objective:"missing");
        yield return KillRoster(manager,stopAtZero:false);
        EndActiveStage();
        if (!Check(GameState.LevelCleared,"real LevelManager marks floor cleared after required combat and objectives"))yield break;
        Check(!episode || episode.IsComplete,"configured episode completed");
        Check(LevelManager.EnemiesRemaining==0,"no counted enemies remain");
        WriteTick("floor-cleared");
        HitTrigger(exit,true);
        yield return SceneReady(GameState.UpgradeShopScene);
        WriteTick("exit-to-shop");
    }

    static IEnumerator KillRoster(LevelManager manager,bool stopAtZero)
    {
        double until=Wall.Elapsed.TotalSeconds+25;
        int zeros=0;
        while(Wall.Elapsed.TotalSeconds<until && manager)
        {
            if(GameState.LevelCleared)yield break;
            var actors=(manager.enemies??Array.Empty<GameObject>())
                .Where(e=>e && e.activeInHierarchy).Select(e=>e.GetComponentInChildren<EnemyHealth>(true))
                .Where(h=>h && h.gameObject.activeInHierarchy && !h.IsDead && h.GetCurrentHp()>0).Distinct().ToArray();
            if(actors.Length>0)actors[0].TakeDamage(100000f);
            zeros=LevelManager.EnemiesRemaining==0 && actors.Length==0?zeros+1:0;
            if(stopAtZero && zeros>=3)yield break;
            yield return Frames(2);
        }
        if(stopAtZero && LevelManager.EnemiesRemaining!=0)
            Note("Roster did not reach zero before episode drive; may contain objectives gating enemies. Rem="+LevelManager.EnemiesRemaining);
    }

    static void HitTrigger(SceneLoaderBase lift,bool enter)
    {
        if(!lift)return;
        (enter?Enter:Leave).Invoke(lift,new object[]{synthetic});
    }

    static IEnumerator Shop(int floor,CampaignBranch targetBranch,int next)
    {
        BeginStage("shop-after-"+floor);
        if (!Check(GameState.UpdateLevelEnd && One<UpgradeShop>(),"authored shop rendered and unlock flag set"))yield break;
        var exit=One<UpdateLiftController>();
        if(!Check(exit,"authored shop departure controller"))yield break;
        if(floor==CampaignRoute.Basement)
        {
            HitTrigger(exit,true);
            yield return Frames(8);
            Check(SceneManager.GetActiveScene().buildIndex==GameState.UpgradeShopScene && GameState.Branch==CampaignBranch.Unchosen,
                "shop elevator remains locked until branch UI commits");
            HitTrigger(exit,false);
            var menu=All<RectTransform>().FirstOrDefault(r=>r.name=="Campaign route selector");
            if(!Check(menu,"real XR shop route selector generated after Basement"))yield break;
            var buttons=menu.GetComponentsInChildren<Button>(true).OrderBy(b=>((RectTransform)b.transform).anchoredPosition.x).ToArray();
            if(!Check(buttons.Length==2 && buttons.All(b=>b.interactable),"both shop branches are available"))yield break;
            buttons[targetBranch==CampaignBranch.HighFloor?0:1].onClick.Invoke();
            Check(GameState.Branch==targetBranch,"real Button callback sets selected branch");
            Check(JsonPrefs.GetInt("Run.CampaignBranch",-1)==(int)targetBranch,
                "selection persisted in isolated JSON profile");
            WriteTick("branch-choice",targetBranch.ToString());
        }
        Check(CampaignRoute.NextCombatScene(floor,GameState.Branch)==next,"runtime destination matches requested route");
        WriteTick("depart-shop","wall_seconds at request is separate synthetic shop split; no load included");
        HitTrigger(exit,true);
        yield return SceneReady(next);
        WriteTick("exit-to-"+next);
    }

    static void MeasureNav(Vector3 from,Vector3 to,string note)
    {
        var path=new NavMeshPath();
        bool foundA=NavMesh.SamplePosition(from,out var a,2f,NavMesh.AllAreas);
        bool foundB=NavMesh.SamplePosition(to,out var b,2.4f,NavMesh.AllAreas);
        bool ok=foundA&&foundB&&NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)
            &&path.status==NavMeshPathStatus.PathComplete;
        double m=0;
        if(ok)for(int i=1;i<path.corners.Length;i++)m+=Vector3.Distance(path.corners[i-1],path.corners[i]);
        WriteTick("nav-evidence",$"{note}; snapped={foundA}/{foundB}; complete={ok}; pathMeters={(ok?N(m):"unverified")}");
    }

    static void CaptureSpawn(PlayerHealth player,string name)
    {
        if(!player)return;
        var eye=player.GetComponentInChildren<Camera>(true);
        var pos=eye ? eye.transform.position : player.transform.position+Vector3.up*1.6f;
        var fwd=eye ? eye.transform.forward : player.transform.forward;
        if(SceneManager.GetActiveScene().buildIndex==GameState.FirstFloorScene)fwd=Vector3.right;
        Capture(name,pos,pos+fwd+Vector3.down*.11f);
    }

    static void CaptureCheckpoint(TowerEpisode episode,string name)
    {
        if(!episode||!episode.Checkpoint)return;
        var t=episode.Checkpoint;var center=t.position;
        // The shipping authored marker may be at floor or hand height. Try native orientation with
        // a clipped-safe offset and a live scene camera override; no props or lights injected.
        var fwd=Vector3.ProjectOnPlane(t.forward,Vector3.up).normalized;
        if(fwd==Vector3.zero)fwd=Vector3.forward;
        var eye=center+fwd*2.35f+t.right*1.16f+Vector3.up*.83f;
        Capture(name,eye,center+Vector3.up*.4f);
    }

    static void Capture(string name,Vector3 eye,Vector3 lookAt)
    {
        if(Captured.Contains(name))return;
        double captureStart=Wall.Elapsed.TotalSeconds;
        var cameraRoot=new GameObject("QA disposable in-scene camera");
        var camera=cameraRoot.AddComponent<Camera>();camera.enabled=false;
        var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
        var previous=RenderTexture.active;
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        var player=PlayerHealth.Current;
        var ownRenderers=player?player.GetComponentsInChildren<Renderer>(true)
            .Select(r=>(Renderer:r,PreviouslyHidden:r.forceRenderingOff)).ToArray():Array.Empty<(Renderer Renderer,bool PreviouslyHidden)>();
        try
        {
            // QA camera is offset from the tracked head. Suppress only the local avatar visuals,
            // not scene geometry, physics, enemy visuals, controllers or any enabled lifecycle.
            foreach(var avatar in ownRenderers)if(avatar.Renderer)avatar.Renderer.forceRenderingOff=true;
            var playerCamera=Camera.main;
            if(playerCamera)camera.CopyFrom(playerCamera);
            camera.enabled=false;
            camera.GetUniversalAdditionalCameraData().allowXRRendering=false;camera.useOcclusionCulling=false;
            camera.nearClipPlane=.065f;camera.farClipPlane=350f;camera.fieldOfView=67;
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(lookAt-eye));
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
            if(RenderPipeline.SupportsRenderRequest(camera,request))RenderPipeline.SubmitRenderRequest(camera,request);
            else {camera.targetTexture=rt;camera.Render();}
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply(false,false);
            var pixels=image.GetPixels32();long n=0,s=0,light=0,shadow=0;
            for(int i=0;i<pixels.Length;i+=11)
            {
                var p=pixels[i];int y=(p.r*2126+p.g*7152+p.b*722)/10000;
                n++;s+=y;if(y>=35)light++;if(y<=5)shadow++;
            }
            File.WriteAllBytes(Path.Combine(Out,name+".jpg"),image.EncodeToJPG(90));Captured.Add(name);shots++;
            WriteTick("image",$"{name}; meanLuma={N((double)s/n)}; readablePixelsPct={N(100d*light/n)}; darkPct={N(100d*shadow/n)}");
        }
        catch(Exception e){Check(false,"capture "+name+": "+e.Message);}
        finally
        {
            foreach(var avatar in ownRenderers)if(avatar.Renderer)avatar.Renderer.forceRenderingOff=avatar.PreviouslyHidden;
            camera.targetTexture=null;RenderTexture.active=previous;
            rt.Release();Object.Destroy(rt);Object.Destroy(image);Object.Destroy(cameraRoot);
            if(activeTimer)activeExcluded+=Wall.Elapsed.TotalSeconds-captureStart;
        }
    }
}
#endif