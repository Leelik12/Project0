using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// A scene-local interphase. No damage immunity, forcefields, or doors are enabled by this episode.
[DisallowMultipleComponent]
public sealed class K04ServiceEpisode : MonoBehaviour
{
    public const float LiveWindow = 28f;
    public const float MaximumWindow = 58f;
    public const float HandsFreeSeconds = 4f;

    [SerializeField] private TowerEpisode gate;
    [SerializeField] private XRSimpleInteractable busA, busB;
    [SerializeField] private TextMeshPro signA, signB;
    private readonly RaycastHit[] sight = new RaycastHit[16];
    private SecurityUnit captain;
    private double sinceLoad;
    private bool began;
    private bool reported;
    private K04ServiceProgress progress;
    private float holdA, holdB;

    public bool CanEnterPhaseTwo => !isActiveAndEnabled || !began || progress.ReleasePhaseTwo;
    public bool CompletedManually => progress.Manual;
    public int SelectedPanel => progress.SelectedPanel;
    public bool CanRun => !ArcadeModes.Active && gate && gate.IsConfigured && (Usable(busA) || Usable(busB));

    private bool Usable(XRSimpleInteractable panel) =>
        panel && panel.isActiveAndEnabled && panel.gameObject.scene==gameObject.scene;

    public void Configure(TowerEpisode episode, XRSimpleInteractable a, XRSimpleInteractable b,
        TextMeshPro aStatus, TextMeshPro bStatus)
    {
        gate=episode; busA=a; busB=b; signA=aStatus; signB=bStatus;
    }

    private void OnEnable()
    {
        if (busA) busA.selectEntered.AddListener(SelectA);
        if (busB) busB.selectEntered.AddListener(SelectB);
        sinceLoad = Time.timeAsDouble;
    }

    private void OnDisable()
    {
        if (busA) busA.selectEntered.RemoveListener(SelectA);
        if (busB) busB.selectEntered.RemoveListener(SelectB);
        if (Application.isPlaying && gate && gate.gameObject.scene.isLoaded) gate.Complete();
    }

    public void BindCaptain(SecurityUnit guard)
    {
        if (guard && guard.gameObject.scene == gameObject.scene) captain=guard;
    }

    public void BeginInterphase()
    {
        if (began || reported || !CanRun) return;
        began=true;
        progress.Begin();
        RefreshStatus();
    }

    private void SelectA(SelectEnterEventArgs _) => Perform(0, PlayerHealth.Current);
    private void SelectB(SelectEnterEventArgs _) => Perform(1, PlayerHealth.Current);

    private bool EyesNearPanel(PlayerHealth player, XRSimpleInteractable panel)
    {
        if (!player || player.IsPaused || player.GetCurrentHealth() <= 0f || !Usable(panel) ||
            player.gameObject.scene != gameObject.scene) return false;
        Camera camera=Camera.main;
        Vector3 eyes=(camera?camera.transform.position:player.transform.position+Vector3.up*1.35f);
        Vector3 front=panel.transform.position;
        Vector3 visiblePoint=front+panel.transform.forward*.12f;
        Vector3 delta=eyes-front;
        if (delta.sqrMagnitude>3.1f || Vector3.Dot(Vector3.ProjectOnPlane(delta,Vector3.up),
            panel.transform.forward)<.08f) return false;
        // A ray interactor from the far side of the glazed wall may register a hover; selection must
        // still be physically on the service side. The sensor itself is a trigger (not new cover).
        Vector3 line=eyes-visiblePoint;
        int count=Physics.RaycastNonAlloc(visiblePoint,line.normalized,sight,Mathf.Max(0,line.magnitude-.15f),
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            Collider c=sight[i].collider;
            if (c && !c.transform.IsChildOf(panel.transform) &&
                !c.GetComponentInParent<PlayerHealth>() && !c.GetComponentInParent<EnemyHealth>()) return false;
        }
        return count<sight.Length;
    }

    private void Perform(int slot, PlayerHealth player)
    {
        if (!began || !CanRun || !EyesNearPanel(player,slot==0?busA:busB)) return;
        Acknowledge(slot);
    }

    private void Acknowledge(int slot)
    {
        if (!progress.Acknowledge(slot)) return;
        RefreshStatus();
        if (progress.Finished) Finish();
    }

    private void RefreshStatus()
    {
        string status=progress.Finished ? progress.Manual?"STANDBY / ROUTED":"AUTO BYPASS" : "CHOOSE A OR B";
        if(signA) signA.text="BAY 04 / COOLANT A\n"+(progress.Has(0)?"LOOP OPEN":status);
        if(signB) signB.text="BAY 04 / COOLANT B\n"+(progress.Has(1)?"LOOP OPEN":status);
        if(gate && !progress.Finished)
        {
            var a=Usable(busA);var b=Usable(busB);
            if(a||b)gate.Configure("К-04: откройте охлаждение с панели A или B", (a?busA:busB).transform);
        }
    }

    private void Finish()
    {
        if(reported) return;
        reported=true;
        progress.ForceSafe();
        RefreshStatus();
        if(gate) gate.Complete();
    }

    private void Update()
    {
        if(reported || ArcadeModes.Active) return;
        if(!CanRun){Finish();return;}
        if(!captain)
        {
            // Missing runtime replacement, or a guard destroyed by a debug script: never
            // hold the floor hostage. Allow normal scene startup to finish binding first.
            if(Time.timeAsDouble-sinceLoad>5 && !began){Finish();return;}
        }
        if(!began) return; // Normal phase I combat.
        var player=PlayerHealth.Current;
        if(!player || player.IsPaused || player.GetCurrentHealth()<=0f) return;
        float dt=Time.deltaTime;
        progress.Advance(dt);
        if(progress.Finished){Finish();return;}
        if(!progress.Has(0))
        {
            holdA=EyesNearPanel(player,busA)?holdA+dt:0f;
            if(holdA>=HandsFreeSeconds)Acknowledge(0);
        }
        if(!progress.Has(1))
        {
            holdB=EyesNearPanel(player,busB)?holdB+dt:0f;
            if(holdB>=HandsFreeSeconds)Acknowledge(1);
        }
    }
}

/// Pure interphase rules. Either independent control opens the same cooling loop; no immunity.
public struct K04ServiceProgress
{
    private int mask;
    private float elapsed;
    private bool running;
    public bool Finished { get; private set; }
    public bool Manual => mask!=0;
    public int SelectedPanel => mask==1?0:mask==2?1:-1;
    public bool ReleasePhaseTwo => !running || Finished || elapsed>=K04ServiceEpisode.LiveWindow;
    public bool Has(int slot) => slot>=0 && slot<2 && (mask&(1<<slot))!=0;
    public void Begin() { if(!Finished) running=true; }
    public bool Acknowledge(int slot)
    {
        if(!running || Finished || slot<0 || slot>1 || Has(slot))return false;
        mask|=1<<slot;
        Finished=true;
        return true;
    }
    public void Advance(float dt)
    {
        if(!running || Finished || !float.IsFinite(dt) || dt<=0f)return;
        elapsed+=dt;
        if(elapsed>=K04ServiceEpisode.MaximumWindow) Finished=true;
    }
    public void ForceSafe()=>Finished=true;
}

