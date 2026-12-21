#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static partial class TowerCampaignPlayProbe
{
    static IEnumerator DriveEpisode(int floor,CampaignBranch route,TowerEpisode gate,LevelManager manager,bool alternate)
    {
        switch(floor)
        {
            case GameState.FirstFloorScene:
                yield return Entry(route,gate);
                break;
            case CampaignRoute.Basement:
                yield return Basement(route,gate);
                break;
            case CampaignRoute.HighFloor:
                yield return HighFloor(gate,alternate);
                break;
            case GameState.AtriumScene:
                yield return Atrium(gate,alternate);
                break;
            case CampaignRoute.Hall:
                yield return K04(gate,route);
                break;
        }
        Check(gate.IsComplete,"completed using the production episode controller (no direct gate Complete in harness)");
    }

    static IEnumerator Entry(CampaignBranch route,TowerEpisode gate)
    {
        var entry=One<EntrySortingEpisode>();
        var access=One<EntryInspectionAccess>();
        if(!Check(entry && access,"Entry authored route/inspection controllers present"))yield break;
        var choice=route==CampaignBranch.HighFloor?EntryInspectionAccess.Route.Inspection:EntryInspectionAccess.Route.Service;
        Check(!entry.TryClaim(choice),"release cannot be claimed before clearance");
        Check(access.TryComplete(choice) && entry.Route==choice,"authored route choice reached "+choice);
        if(choice==EntryInspectionAccess.Route.Inspection)
        {
            var cassette=Cassette?.GetValue(entry) as XRGrabInteractable;
            var socket=One<EntryCassetteSocket>();
            if(!Check(socket && cassette && socket.Accepts(cassette) && !socket.Accepts(null),
                "shipping cassette-only socket accepts only its serialized item"))yield break;
            var wrong=All<XRGrabInteractable>().FirstOrDefault(candidate=>candidate!=cassette);
            Check(!socket.Accepts(wrong) && !entry.TryReadCassette(wrong),"wrong item API cannot dispatch the guard");
            var trigger=socket.GetComponents<Collider>().FirstOrDefault(c=>c.enabled && c.isTrigger);
            if(!Check(trigger && cassette.TryGetComponent<Rigidbody>(out _),"live XR socket trigger and cassette Rigidbody bound"))yield break;
            var rb=cassette.GetComponent<Rigidbody>();
            bool solid=cassette.colliders.Any(c=>c && c.enabled && !c.isTrigger &&
                !Physics.GetIgnoreLayerCollision(trigger.gameObject.layer,c.gameObject.layer));
            if(!Check(solid,"registered cassette collider physically shares trigger interaction layers"))yield break;
            if(TryScannerEye(socket.transform))
                CaptureValidatedPanel("TheFirstLevel-Inspection-Scanner",socket.transform);
            rb.position=socket.transform.position; rb.rotation=socket.transform.rotation;
            Physics.SyncTransforms();
            yield return Wait(()=>socket.hasSelection && ReferenceEquals(socket.firstInteractableSelected,cassette) &&
                entry.CurrentStep==EntrySortingEpisode.Step.Encounter,5);
            Check(socket.hasSelection && ReferenceEquals(socket.firstInteractableSelected,cassette) &&
                entry.CurrentStep==EntrySortingEpisode.Step.Encounter,
                "live trigger contact selected authored cassette and production event started the scan encounter");
        }
        else Check(entry.ReleaseBypassRelay(),"actual service relay transitioned");
        yield return Frames(4);
        var prop=typeof(EntrySortingEpisode).GetProperty("CurrentCounter",Instance);
        var counter=prop?.GetValue(entry) as EntrySortingEpisode.Counter;
        var hall=entry.SortingHall;
        if(!Check(counter!=null && counter.guard && counter.guard.gameObject.activeInHierarchy && !counter.guard.IsDead,
            "chosen lane responder is a real living actor"))yield break;
        if(!Check(hall && hall.Route==choice && hall.Overwatch && hall.OverwatchAlive && hall.Overwatch!=counter.guard,
            "common sorting hall additionally armed a distinct live lookout at its own post"))yield break;
        if(!Check(counter.release && !counter.release.isActiveAndEnabled && !entry.TryClaim(choice) && !gate.IsComplete,
            "authored claim is unavailable with both live responders"))yield break;
        var lead=counter.guard;
        var watch=hall.Overwatch;
        // Both approaches can beat either responder first. The lookout is already visible; it raises
        // to the normal alert on lead death, rather than appearing from a timer or invulnerability.
        bool watchFirst=route==CampaignBranch.Atrium;
        var first=watchFirst?watch:lead;
        var second=watchFirst?lead:watch;
        int before=killed;
        first.TakeDamage(100000f);
        Check(first.IsDead && killed==before+1,"actual health death callback for first sorting responder ("+(watchFirst?"watch":"lane")+")");
        yield return Frames(3);
        bool held=entry.CurrentStep==EntrySortingEpisode.Step.Encounter && second && !second.IsDead &&
            !counter.release.isActiveAndEnabled && !entry.TryClaim(choice) && !gate.IsComplete && !GameState.LevelCleared;
        Check(held,"first death alone cannot claim or finish Entry; other real responder still alive");
        if(!watchFirst)Check(hall.OverwatchRaised,"already-present lookout changed to alert after lane responder death");
        if(!second || second.IsDead)yield break;
        before=killed;
        second.TakeDamage(100000f);
        Check(second.IsDead && killed==before+1,"actual health death callback for second sorting responder");
        yield return Wait(()=>entry.CurrentStep==EntrySortingEpisode.Step.Claim && counter.release.isActiveAndEnabled,6);
        if(!Check(entry.CurrentStep==EntrySortingEpisode.Step.Claim && counter.release.isActiveAndEnabled && !gate.IsComplete,
            "both deaths enable the actual claim control; it still needs confirmation"))yield break;
        XRSelect(counter.release);
        Check(entry.CurrentStep==EntrySortingEpisode.Step.Complete && gate.IsComplete,
            "real authored claim select completes exactly after both respondents");
    }

    static bool TryScannerEye(Transform socket)
    {
        var player=PlayerHealth.Current;
        if(!player || !NavMesh.SamplePosition(player.transform.position,out var arrival,2f,NavMesh.AllAreas))return false;
        var forward=Vector3.ProjectOnPlane(socket.forward,Vector3.up).normalized;
        if(forward==Vector3.zero)forward=Vector3.forward;
        var path=new NavMeshPath();
        Vector3 hand=socket.position, foot=hand-Vector3.up;
        foreach(float radius in new[]{.94f,1.10f,.65f})
            for(int i=0;i<16;i++)
            {
                int turn=i==0?0:((i+1)/2)*(i%2==0?1:-1);
                Vector3 p=foot+Quaternion.AngleAxis(turn*22.5f,Vector3.up)*forward*radius;
                if(!NavMesh.SamplePosition(p,out var nav,.58f,NavMesh.AllAreas) || Mathf.Abs(nav.position.y-foot.y)>.75f ||
                    (hand-(nav.position+Vector3.up*.98f)).sqrMagnitude>1.41f ||
                    !NavMesh.CalculatePath(arrival.position,nav.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
                var eye=nav.position+Vector3.up*1.35f;
                if(!ClearPictureLine(eye,hand))continue;
                return PlaceEye(eye);
            }
        Note("No verified physical scanner viewpoint; did not export a misleading clipped scanner image.");
        return false;
    }
    static IEnumerator Basement(CampaignBranch route,TowerEpisode gate)
    {
        var lower=One<BasementEpisode>();
        if(!Check(lower,"Basement authored branch restoration present"))yield break;
        yield return Frames(4);
        if(route==CampaignBranch.HighFloor)
        {
            Check(!lower.Perform(BasementEpisode.ActionId.RepairBreaker),"wrong Basement leg rejected");
            Check(lower.Perform(BasementEpisode.ActionId.ServerBreaker),"server breaker routes lift power");
        }
        else
        {
            Check(!lower.Perform(BasementEpisode.ActionId.RepairBreaker),"repair cannot pre-empt coolant valve");
            Check(lower.Perform(BasementEpisode.ActionId.ServiceValve),"service valve closes leak");
            Check(lower.CurrentStep==BasementEpisode.Step.RepairPower,"service route exposes restore-power task");
            Check(lower.Perform(BasementEpisode.ActionId.RepairBreaker),"service repair breaker routes lift power");
        }
        yield return Frames(5);
        var support=lower.GetComponentsInChildren<EnemyHealth>(true).Where(x=>x && x.gameObject.activeInHierarchy && !x.IsDead).ToArray();
        Check(support.Length>=2 && lower.SupportAlive>=2,"real selected support patrol spawned on this branch (count "+support.Length+")");
        foreach(var h in support){h.TakeDamage(100000f);yield return Frames(2);}
        yield return Wait(()=>lower.CurrentStep==BasementEpisode.Step.Complete,8);
        Check(lower.CurrentStep==BasementEpisode.Step.Complete && gate.IsComplete,"support deaths release the actual Basement campaign gate");
    }

    static XRSimpleInteractable Panel(string name) =>
        All<XRSimpleInteractable>().FirstOrDefault(x=>x.name==name);
    static Camera PlayerView(PlayerHealth player)=>player?player.GetComponentInChildren<Camera>(true):null;
    static bool PlaceEye(Vector3 eye)
    {
        var p=PlayerHealth.Current;
        if(!p)return false;
        Camera c=PlayerView(p);
        Vector3 old=c?c.transform.position:p.transform.position+Vector3.up*1.35f;
        Warp(p,p.transform.position+(eye-old));
        return true;
    }
    static void Warp(PlayerHealth player,Vector3 location)
    {
        var controller=player.GetComponent<CharacterController>();bool was=controller && controller.enabled;
        if(was)controller.enabled=false;
        player.transform.position=location;
        if(was)controller.enabled=true;
        Physics.SyncTransforms();
    }
    static void XRSelect(XRSimpleInteractable panel)
    {
        if(panel && panel.isActiveAndEnabled)panel.selectEntered.Invoke(new SelectEnterEventArgs());
    }
    static IEnumerator SelectPanel(XRSimpleInteractable panel,Func<bool> advanced,bool onFrontOnly)
    {
        if(!panel || !PlayerHealth.Current)yield break;
        var t=panel.transform;
        var front=Vector3.ProjectOnPlane(t.forward,Vector3.up).normalized;
        if(front==Vector3.zero)front=Vector3.forward;
        // A live in-scene camera and physics LOS still guard the callback. These are fixture
        // movements / select events, not emulated touch or a joystick traversal.
        var tries=onFrontOnly?new[]{front,front*.82f+t.right*.29f,front*.82f-t.right*.29f}
            :new[]{front,-front,t.right,-t.right};
        foreach(var off in tries)
        {
            PlaceEye(t.position+off*.90f+Vector3.up*.15f);
            yield return Frames(2);
            XRSelect(panel);
            yield return Frames(2);
            if(advanced())yield break;
        }
    }

    static bool ClearPictureLine(Vector3 eye,Vector3 target,float margin=.13f)
    {
        var d=target-eye;
        if(d.sqrMagnitude<=margin*margin)return true;
        var p=PlayerHealth.Current;
        return !Physics.RaycastAll(eye,d.normalized,d.magnitude-margin,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            .Any(h=>h.collider && (!p || !h.collider.transform.IsChildOf(p.transform)));
    }

    static void CaptureValidatedPanel(string name,Transform panel)
    {
        Camera view=PlayerView(PlayerHealth.Current);
        if(!view||!panel)return;
        Vector3 eye=view.transform.position;
        Vector3 target=panel.position;
        Vector3 back=Vector3.ProjectOnPlane(eye-target,Vector3.up).normalized;
        if(back.sqrMagnitude>.1f)
        {
            var candidate=eye+back*.36f;
            if(ClearPictureLine(eye,candidate,.015f) && ClearPictureLine(candidate,target))eye=candidate;
        }
        Capture(name,eye,target+Vector3.up*.03f);
    }

    static void CaptureRoofFront(string name,Transform anchor,Vector3 actor)
    {
        var live=PlayerView(PlayerHealth.Current);
        Vector3 near=live?live.transform.position:anchor.position+anchor.forward*2.4f+Vector3.up*1.5f;
        Vector3 toward=Vector3.ProjectOnPlane(near-anchor.position,Vector3.up).normalized;
        if(toward.sqrMagnitude<.1f)toward=anchor.forward;
        Vector3 right=Vector3.Cross(Vector3.up,toward);
        Vector3 center=actor+Vector3.up*.16f;
        foreach(var side in new[]{.50f,-.5f,0f})
        {
            Vector3 eye=anchor.position+toward*2.9f+right*side+Vector3.up*1.50f;
            // Billboard is addressed to the live avatar; stay in its front half-space.
            if(!ClearPictureLine(near,eye,.03f)||!ClearPictureLine(eye,actor,.47f))continue;
            Capture(name,eye,center);return;
        }
        Capture(name,near,center);
    }
    static IEnumerator HighFloor(TowerEpisode gate,bool corporate)
    {
        var access=One<HighFloorClearance>();
        if(!Check(access,"F61 authored clearance state machine present"))yield break;
        var dispatch=Panel("F61 / Lift dispatch");
        var office=Panel("F61 / Corporate reader");
        var staff=Panel("F61 / Shift ledger");
        var power=Panel("F61 / Service power");
        if(!Check(dispatch && staff && power && office,"all four F61 interactables present"))yield break;
        XRSelect(dispatch);yield return Frames(2);
        Check(access.Current==HighFloorClearance.Phase.Choose,"F61 dispatch cannot skip credential selection");
        if(corporate)
        {
            yield return SelectPanel(office,()=>access.Current==HighFloorClearance.Phase.DispatchCorporate,false);
            Check(access.Current==HighFloorClearance.Phase.DispatchCorporate,"actual nearby corporate reader accepted office-side clearance without service power");
            Check(!HighFloorClearance.TryAdvance(access.Current,HighFloorClearance.Station.StaffPower,out _),
                "staff power cannot overwrite corporate branch state");
        }
        else
        {
            yield return SelectPanel(staff,()=>access.Current==HighFloorClearance.Phase.StaffPower,false);
            Check(access.Current==HighFloorClearance.Phase.StaffPower,"actual short-range XR select accepted staff ledger");
            yield return SelectPanel(power,()=>access.Current==HighFloorClearance.Phase.DispatchStaff,false);
            Check(access.Current==HighFloorClearance.Phase.DispatchStaff,"plus spare power reached dispatch");
        }
        var conference=Panel("F61 / Conference transfer");
        if(!Check(conference,"F61 shared conference objective has a live interaction binding"))yield break;
        if(conference)
        {
            var afterCredential=access.Current;
            yield return SelectPanel(dispatch,()=>gate.IsComplete,false);
            Check(!gate.IsComplete && !access.ConferenceReleased && access.Current==afterCredential,
                "F61 active final dispatch remains locked until the shared conference transfer");
            yield return SelectPanel(conference,()=>access.ConferenceReleased,false);
            Check(access.ConferenceReleased && !gate.IsComplete && gate.Checkpoint==dispatch.transform,
                "actual nearby conference transfer points to final dispatch without skipping it");
            if(access.ConferenceReleased && !corporate)
            {
                // Authored and surveyed by F61 pass; still require a real floor under each view.
                CaptureConferenceFooting("HighFloor-Conference-Lower",new(-116.79f,710.46f,25.89f),new(-112.1f,709.78f,24.22f));
                CaptureConferenceFooting("HighFloor-Conference-Terrace",new(-111.38f,711.50f,22.09f),new(-115.7f,709.80f,25.8f));
            }
        }
        yield return SelectPanel(dispatch,()=>access.Current==HighFloorClearance.Phase.Done,false);
        if(Check(access.Current==HighFloorClearance.Phase.Done && gate.IsComplete,"shared F61 lift dispatch accepted: "+(corporate?"corporate":"staff")))
            CaptureValidatedPanel(corporate?"HighFloor-Corporate-Dispatch":"HighFloor-Dispatch",dispatch.transform);
    }

    static void CaptureConferenceFooting(string name,Vector3 eye,Vector3 target)
    {
        var avatar=PlayerHealth.Current;
        var deck=Physics.RaycastAll(eye,Vector3.down,1.94f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            .Where(h=>h.collider && (!avatar || !h.collider.transform.IsChildOf(avatar.transform)))
            .OrderBy(h=>h.distance).FirstOrDefault();
        if(deck.collider && deck.normal.y>.84f && deck.distance>1.28f)Capture(name,eye,target);
        else Note("Skipping "+name+" proof: verified standing floor no longer below author camera.");
    }
    static AtriumTransfer.Station AtriumPanel(AtriumTransfer transfer,string field) =>
        typeof(AtriumTransfer).GetField(field,Instance)?.GetValue(transfer) as AtriumTransfer.Station;

    static IEnumerator Atrium(TowerEpisode gate,bool observation)
    {
        var transfer=One<AtriumTransfer>();
        if(!Check(transfer,"Atrium authored A7 transfer present"))yield break;
        var low=AtriumPanel(transfer,"reserveFeed");
        var high=AtriumPanel(transfer,"observation");
        var boarding=AtriumPanel(transfer,"boarding");
        if(!Check(low?.standingPoint && high?.standingPoint && boarding?.standingPoint,"all three A7 standing points referenced"))yield break;
        var chosen=observation?AtriumTransfer.Port.Observation:AtriumTransfer.Port.ReserveFeed;
        var other=observation?AtriumTransfer.Port.ReserveFeed:AtriumTransfer.Port.Observation;
        var station=observation?high:low;
        var otherStation=observation?low:high;
        Check(!transfer.TryUse(AtriumTransfer.Port.Boarding,boarding.standingPoint.position),"A7 cannot board before selecting a feeder");
        Check(!transfer.TryUse(chosen,station.standingPoint.position+Vector3.up*3),"A7 wrong-height access rejected for "+chosen);
        var player=PlayerHealth.Current;
        var eye=PlayerView(player);
        var flatOffset=eye?Vector3.ProjectOnPlane(eye.transform.position-player.transform.position,Vector3.up):Vector3.zero;
        Warp(player,station.standingPoint.position-flatOffset);
        yield return Frames(3);
        XRSelect(station.input);
        yield return Frames(4);
        if(!Check(transfer.ActiveRoute==chosen,"actual rig proximity and LOS select accepted A7 feeder "+chosen))yield break;
        Check(!transfer.TryUse(other,otherStation.standingPoint.position) && transfer.ActiveRoute==chosen,
            "choosing one feeder never requires or allows reassigning to the other");
        Warp(player,boarding.standingPoint.position-flatOffset);
        yield return Frames(3);
        XRSelect(boarding.input);yield return Frames(4);
        if(!Check(transfer.IsBoarded,"actual rig proximity and LOS select accepted common A7 boarding"))yield break;
        CaptureValidatedPanel(observation?"Atrium-A7-Observation-Boarding":"Atrium-A7-Boarding",boarding.input.transform);
        var arrival=One<AtriumArrivalEncounter>();
        if(!Check(arrival,"authored A7 arrival fight installed after boarding"))yield break;
        yield return Wait(()=>arrival.HasArrived && arrival.Members.Count>=2,8);
        Check(arrival.HasArrived && !gate.IsComplete && !GameState.LevelCleared,"A7 arrival does not grant lift before common fight");
        var members=arrival.Members.Where(h=>h && h.gameObject.activeInHierarchy && !h.IsDead).ToArray();
        if(!Check(members.Length==2,"exactly two active entrance patrol members after A7 boarding"))yield break;
        members[0].TakeDamage(100000f);
        yield return Frames(3);
        Check(!gate.IsComplete && !GameState.LevelCleared,"first A7 patrol death alone cannot release the common lift");
        members[1].TakeDamage(100000f);
        yield return Wait(()=>gate.IsComplete,6);
        Check(gate.IsComplete,"second actual A7 patrol death released the objective");
    }

    static IEnumerator K04(TowerEpisode gate,CampaignBranch route)
    {
        var service=One<K04ServiceEpisode>();
        if(!Check(service && service.CanRun,"K04 captain interphase and both panels bound"))yield break;
        var unit=All<SecurityUnit>().OrderByDescending(x=>x.GetComponent<EnemyHealth>().maxHealth).FirstOrDefault();
        if(!Check(unit && unit.GetComponent<EnemyHealth>(),"K04 live captain replacement"))yield break;
        var h=unit.GetComponent<EnemyHealth>();
        float initial=h.GetCurrentHp();
        h.TakeDamage(initial*.67f,h.transform.position+Vector3.up*1.05f,Vector3.zero,false);
        // Eligibility is geometry/damage-dependent; avoid killing the actor while crossing phase.
        for(int i=0;i<5 && !h.IsDead && h.GetCurrentHp()>.52f*h.maxHealth;i++)
        {
            h.TakeDamage(h.maxHealth*.12f,h.transform.position+Vector3.up*1.04f,Vector3.zero,false);
            yield return Frames(1);
        }
        yield return Wait(()=>!service.CanEnterPhaseTwo,4);
        Check(!service.CanEnterPhaseTwo && !h.IsDead,"damage genuinely began captain interphase without killing or bypassing him");
        var a=Panel("BUS A / isolation");var b=Panel("BUS B / isolation");
        if(!Check(a && b,"K04 runtime bus interactables found"))yield break;
        Check(service.SelectedPanel==-1 && !gate.IsComplete,"no accepted BUS before choosing a first valid one");
        int expected=route==CampaignBranch.HighFloor?0:1;
        if(expected==0)
        {
            yield return SelectPanel(a,()=>service.CompletedManually,true);
            Check(service.CompletedManually,"K04 A accepted by actual nearby interaction without touching B");
        }
        else
        {
            PlaceEye(b.transform.position+b.transform.forward*.85f+Vector3.up*.13f);
            yield return Wait(()=>service.CompletedManually,7);
            Check(service.CompletedManually,"K04 B held in physical proximity completes by accessibility path without touching A");
        }
        Check(service.SelectedPanel==expected && service.CanEnterPhaseTwo && gate.IsComplete,
            "one valid BUS releases captain phase and floor objective, selected panel="+expected);
    }

    static IEnumerator Roof(CampaignBranch route)
    {
        BeginStage("Roof");
        var roof=One<HelicopterController>();
        var phase=One<HelicopterBossPhases>();
        var approach=One<RoofServiceApproaches>();
        var player=PlayerHealth.Current;
        if(!Check(roof && roof.health && phase && approach && player,"shipping roof boss, two-phase controller, approach points and player live"))yield break;
        player.AddMaxHealth(8000);
        CaptureSpawn(player,"Roof-Spawn");
        Check(approach.Anchor(0) && approach.Anchor(1),"both roof service lanes authored");
        var trigger=typeof(HelicopterController).GetMethod("OnTriggerEnter",Instance);
        if(!Check(trigger!=null && roof.GetComponentsInChildren<Collider>(true).Any(c=>c.enabled&&c.isTrigger),"boss trigger collider bound at roof"))yield break;
        StartActiveStage();
        float unwarded=roof.health.damageTakenMultiplier;
        trigger.Invoke(roof,new object[]{synthetic});
        yield return Frames(4);
        if(!Check(roof.IsActivated,"boss activated through original trigger callback"))yield break;
        float cap=roof.health.maxHealth;
        for (int i=0;i<24 && !roof.health.IsDead && phase.Phase<2;i++)
        {
            roof.health.TakeDamage(cap*.08f);
            yield return Frames(2);
        }
        if(!Check(phase.Phase==2 && !roof.health.IsDead,"actual health crossing enters phase 2"))yield break;
        yield return Wait(()=>roof.ActiveRelays>=2,9);
        var relays=All<ZeroBossRelay>().Where(r=>r && r.GetComponent<EnemyHealth>()).ToArray();
        Check(roof.ActiveRelays==2 && relays.Length==2,"two phase-2 relay actors physically instantiated");
        var slots=new ZeroBossRelay[2];
        foreach(var relay in relays)
        {
            var p=relay.transform.position;
            var a=approach.Anchor(0);var b=approach.Anchor(1);
            if(!a||!b)continue;
            int index=Vector3.ProjectOnPlane(p-b.position,Vector3.up).sqrMagnitude<
                Vector3.ProjectOnPlane(p-a.position,Vector3.up).sqrMagnitude?1:0;
            var anchor=approach.Anchor(index);
            if(Check(Vector3.ProjectOnPlane(p-anchor.position,Vector3.up).sqrMagnitude<.49f && !slots[index],
                "relay used distinct real roof approach slot "+index))slots[index]=relay;
            CaptureRoofFront("Roof-Service-"+index,anchor,p);
        }
        if(!Check(slots.All(s=>s),"both anchors own one live relay each"))yield break;
        Check(Mathf.Abs(roof.health.damageTakenMultiplier-unwarded*ZeroBossReinforcement.Resistance(2))<.025f,
            "two actual live ward stacks reduce incoming boss damage");
        var order=route==CampaignBranch.HighFloor?new[]{0,1}:new[]{1,0};
        for(int i=0;i<2;i++)
        {
            int slot=order[i], remaining=1-i;
            slots[slot].GetComponent<EnemyHealth>().TakeDamage(100000f);
            yield return Wait(()=>roof.ActiveRelays==remaining,5);
            Check(roof.ActiveRelays==remaining &&
                Mathf.Abs(roof.health.damageTakenMultiplier-unwarded*ZeroBossReinforcement.Resistance(remaining))<.025f,
                "ordered relay death "+slot+" removed exactly one live ward and restored its resistance share");
            if(i==0)Check(slots[order[1]] && !slots[order[1]].GetComponent<EnemyHealth>().IsDead,
                "the other side remained alive and playable after first relay");
        }
        WriteTick("relay-order",string.Join("->",order));
        WriteTick("roof-phase2-completed");
        roof.health.TakeDamage(100000f);
        yield return Wait(()=>roof.IsDefeated,8);
        Check(roof.IsDefeated,"normal lethal damage enters victory sequence");
        EndActiveStage();
        WriteTick("roof-defeated");
        yield return SceneReady(0,40);
        var last=RunHistory.Recent(GameState.RunHistoryJson).FirstOrDefault();
        var menu=One<SceneManagerMain>();
        roofWon=SceneManager.GetActiveScene().buildIndex==0 && menu && menu.End && menu.End.activeInHierarchy && last!=null && last.Won;
        Check(roofWon,"actual roof victory loads main lobby with visible End screen and winning history row");
        Check(last!=null && last.Won && last.Floor==GameState.FloorCount && last.Seconds>0,
            "actual captured win stored in isolated run-history profile");
        WriteTick("history",last!=null?$"savedWin={last.Won}; logicalFloor={last.Floor}; syntheticRunClock={N(last.Seconds)}":"missing");
    }
}
#endif