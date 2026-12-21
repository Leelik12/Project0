#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;

public static partial class TowerCampaignPlayProbe
{
    static int alternateBranches, resumeContracts, arcadeContracts, wavesContracts;
    static double activeStart, activeExcluded, activeStageSeconds, routeActiveSeconds;
    static bool activeTimer;
    static double SceneActiveSeconds => !activeTimer ? activeStageSeconds :
        Math.Max(0,Wall.Elapsed.TotalSeconds-activeStart-activeExcluded);
    static double RouteActiveSeconds => routeActiveSeconds+(activeTimer?SceneActiveSeconds:0);

    static void ClearActiveStage()
    {
        activeTimer=false; activeStageSeconds=activeExcluded=0;
    }

    static void StartActiveStage()
    {
        activeStart=Wall.Elapsed.TotalSeconds; activeExcluded=activeStageSeconds=0; activeTimer=true;
    }

    static void EndActiveStage()
    {
        if(!activeTimer)return;
        activeStageSeconds=SceneActiveSeconds;
        activeTimer=false;
        routeActiveSeconds+=activeStageSeconds;
    }

    static IEnumerator LocalThirdFloor(CampaignBranch route)
    {
        int index=route==CampaignBranch.HighFloor?CampaignRoute.HighFloor:GameState.AtriumScene;
        branch=route+"/alternate";
        scope=branch+"/setup";
        routeActiveSeconds=0;
        GameState.Difficulty=false;
        GameState.BeginNewRun();
        GameState.HardcoreRun=false;
        GameState.Branch=route;
        GameState.CurrentLevel=index;
        GameState.RunSeed=Enumerable.Range(1,250).First(s=>new FloorRules(s,3,false).Kind==FloorRules.Hazard.Overdrive);
        RandomInit(GameState.RunSeed);
        yield return Load(index);
        if(!Check(SceneManager.GetActiveScene().buildIndex==index,"actual local-alternative scene loaded"))yield break;
        yield return ResumeActual(index,route);
        if(!Check(SceneManager.GetActiveScene().buildIndex==index,"resume returned precisely to chosen floor-three scene"))yield break;
        int previousFailures=fails;
        yield return Floor(index,route,alternate:true);
        if(!Check(SceneManager.GetActiveScene().buildIndex==GameState.UpgradeShopScene,"real original lift unlocked for alternate local route"))yield break;
        yield return Shop(index,route,CampaignRoute.Hall);
        if(Check(SceneManager.GetActiveScene().buildIndex==CampaignRoute.Hall,"alternate local route merged through real shop lift into K04") && fails==previousFailures)
            alternateBranches++;
    }

    static IEnumerator ResumeActual(int index,CampaignBranch route)
    {
        BeginStage("checkpoint");
        var p=PlayerHealth.Current;
        if(!Check(p && One<LevelManager>(),"real pawn/floor manager exists before checkpoint"))yield break;
        int money=GameState.Eddies;
        GameState.AddEddies(23); // QA sentinel; production RollbackToFloorStart must remove it.
        p.ToMain();
        yield return SceneReady(0);
        var menu=One<SceneManagerMain>();
        if(!Check(SceneManager.GetActiveScene().buildIndex==0 && menu,"real Pause->Main checkpoint loads actual lobby"))yield break;
        var btnObject=typeof(SceneManagerMain).GetField("continueButton",Instance)?.GetValue(menu) as GameObject;
        var btn=btnObject?btnObject.GetComponent<Button>():null;
        bool saved=Check(GameState.RunInProgress && GameState.Branch==route && GameState.ContinueScene==index &&
            JsonPrefs.GetInt("Run.CampaignBranch",-1)==(int)route && JsonPrefs.GetInt("ContinueScene",-1)==index,
            "lobby reload preserves exact branch and physical checkpoint in isolated JSON");
        bool rollback=Check(GameState.Eddies==money && JsonPrefs.GetInt("Eddies",-1)==money,
            "unsaved mid-floor earnings rolled back before resume");
        Check(btnObject && btnObject.activeInHierarchy,"shipping Continue control visible in lobby");
        if(btn && btn.interactable && btn.onClick.GetPersistentEventCount()>0)btn.onClick.Invoke();
        else menu.Continue(); // production menu entrypoint; never uses fixture Load as a stand-in.
        yield return SceneReady(index);
        var gate=One<TowerEpisode>();
        if(Check(SceneManager.GetActiveScene().buildIndex==index && GameState.CurrentFloor==3 &&
            GameState.Branch==route && gate && gate.IsConfigured && !gate.IsComplete,
            "actual Continue reopened same branch at logical floor 3 with untouched local objective") && saved && rollback)
            resumeContracts++;
        WriteTick("checkpoint-resumed","explicit fixture; excluded from campaign active split");
    }

    static IEnumerator ArcadeContract()
    {
        branch="Arcade isolation"; scope=branch+"/seed";
        routeActiveSeconds=0;
        GameState.Difficulty=false;
        GameState.BeginNewRun();
        GameState.HardcoreRun=false;
        GameState.CurrentLevel=GameState.AtriumScene;
        GameState.ContinueScene=GameState.AtriumScene;
        GameState.Branch=CampaignBranch.Atrium;
        GameState.Eddies=31;
        GameState.RunInProgress=true;
        GameState.SaveData();
        string history=GameState.RunHistoryJson;
        ArcadeModes.Begin(ArcadeKind.FloorTrial,2);
        yield return SceneReady(CampaignRoute.Basement);
        BeginStage("Basement floor trial");
        if(!Check(SceneManager.GetActiveScene().buildIndex==CampaignRoute.Basement &&
            ArcadeModes.Kind==ArcadeKind.FloorTrial && One<ArcadeFloorDriver>(),"production Arcade floor trial instantiated on real Basement"))yield break;
        var manager=One<LevelManager>();
        var selector=One<BasementRouteChoice>();
        var gates=One<BasementEpisode>();
        var elevator=One<ElevatorController>();
        bool isolation=Check(manager&&!manager.enabled && elevator&&!elevator.enabled &&
            selector && selector.Selected==BasementRouteChoice.Path.Unchosen && gates &&
            gates.CurrentStep==BasementEpisode.Step.Bypassed,
            "arcade keeps campaign objectives and elevator out of its production clear path");
        if(!manager || !selector)yield break;
        bool both=Check((selector.serverEnemies??Array.Empty<GameObject>()).Any(e=>e&&e.activeInHierarchy) &&
            (selector.serviceEnemies??Array.Empty<GameObject>()).Any(e=>e&&e.activeInHierarchy) &&
            !(selector.serverBarriers??Array.Empty<GameObject>()).Any(e=>e&&e.activeInHierarchy) &&
            !(selector.serviceBarriers??Array.Empty<GameObject>()).Any(e=>e&&e.activeInHierarchy),
            "both actual Basement arcade routes/enemy groups remain open");
        var actors=(manager.enemies??Array.Empty<GameObject>()).Where(e=>e&&e.activeInHierarchy)
            .Select(e=>e.GetComponentInChildren<EnemyHealth>(true)).Where(e=>e&&!e.IsDead).Distinct().ToArray();
        if(!Check(actors.Length>0,"arcade has a real authored target roster"))yield break;
        foreach(var actor in actors){actor.TakeDamage(100000f);yield return Frames(2);}
        yield return SceneReady(0);
        bool lobby=Check(SceneManager.GetActiveScene().buildIndex==0 && !ArcadeModes.Active &&
            All<RectTransform>().Any(r=>r.name=="Arcade selection") && !string.IsNullOrEmpty(ArcadeModes.LastResult) &&
            ArcadeModes.Best(ArcadeKind.FloorTrial,2,false)>0,
            "real arcade combat clear returned to lobby and produced Arcade result");
        bool preserved=Check(GameState.RunInProgress && GameState.Branch==CampaignBranch.Atrium &&
            GameState.ContinueScene==GameState.AtriumScene && GameState.Eddies==31 &&
            GameState.RunHistoryJson==history && !GameState.GameOver,
            "arcade did not overwrite saved campaign route, checkpoint, money or win history");
        if(isolation&&both&&lobby&&preserved)arcadeContracts++;
        WriteTick("arcade-isolation","no campaign victory or clock credit");
    }
    static IEnumerable<EnemyHealth> LivingWave(ArcadeFloorDriver driver)
    {
        var seen=driver?typeof(ArcadeFloorDriver).GetField("living",Instance)?.GetValue(driver) as List<EnemyHealth>:null;
        return (IEnumerable<EnemyHealth>)seen??Array.Empty<EnemyHealth>();
    }

    static IEnumerator ArcadeWavesSmoke()
    {
        branch="Arcade Waves smoke";scope=branch+"/start";
        routeActiveSeconds=0;
        if(!Check(SceneManager.GetActiveScene().buildIndex==0 && !ArcadeModes.Active && GameState.RunInProgress,
            "Waves starts in real menu with the saved campaign checkpoint intact"))yield break;
        var savedRoute=GameState.Branch;
        int savedScene=GameState.ContinueScene, savedMoney=GameState.Eddies;
        string savedHistory=GameState.RunHistoryJson;
        ArcadeModes.Begin(ArcadeKind.Waves,1);
        yield return SceneReady(GameState.FirstFloorScene);
        BeginStage("FirstLevel wave one");
        var driver=One<ArcadeFloorDriver>();
        var player=PlayerHealth.Current;
        if(!Check(SceneManager.GetActiveScene().buildIndex==GameState.FirstFloorScene && ArcadeModes.Kind==ArcadeKind.Waves && driver && player,
            "production Waves driver created on real first-floor arena with authored player"))yield break;
        yield return Wait(()=>ArcadeModes.Wave==1 && LivingWave(driver).Any(h=>h && h.gameObject.activeInHierarchy && !h.IsDead),9);
        var first=LivingWave(driver).FirstOrDefault(h=>h && h.gameObject.activeInHierarchy && !h.IsDead);
        bool spawned=Check(ArcadeModes.Wave==1 && first,"real first wave spawned a live, tracked actor via the shipping Waves driver");
        bool reachable=false;
        if(first)
        {
            var ai=first.GetComponent<EnemyStateManager>();
            yield return Wait(()=>ai && ai.agent && ai.agent.isActiveAndEnabled && ai.agent.isOnNavMesh,2);
            if(ai && ai.agent && ai.agent.isActiveAndEnabled && ai.agent.isOnNavMesh)
            {
                var f=new NavMeshQueryFilter{agentTypeID=ai.agent.agentTypeID,areaMask=ai.agent.areaMask};
                Vector3 eye=Camera.main?Camera.main.transform.position:player.transform.position;
                var path=new NavMeshPath();
                reachable=NavMesh.SamplePosition(eye-Vector3.up,out var feet,3f,f) &&
                    NavMesh.CalculatePath(ai.agent.transform.position,feet.position,f,path) &&
                    path.status==NavMeshPathStatus.PathComplete;
            }
        }
        Check(reachable,"actual spawned wave actor registered on NavMesh with complete path back to real player projection");
        player.PlayerTakeDamage(100000f);  // normal arcade death/end contract; do not write portfolio data directly.
        yield return SceneReady(0);
        bool menu=Check(SceneManager.GetActiveScene().buildIndex==0 && !ArcadeModes.Active &&
            All<RectTransform>().Any(r=>r.name=="Arcade selection"),"normal Waves exit gives arcade menu, not campaign defeat");
        bool preserved=Check(GameState.RunInProgress && GameState.Branch==savedRoute && GameState.ContinueScene==savedScene &&
            GameState.Eddies==savedMoney && GameState.RunHistoryJson==savedHistory && !GameState.PlayerLost,
            "real Waves start and exit preserve campaign branch, checkpoint, money and history");
        if(spawned&&reachable&&menu&&preserved)wavesContracts++;
        WriteTick("waves-isolation","first shipped spawn and navigation; no campaign time credit");
    }

}
#endif