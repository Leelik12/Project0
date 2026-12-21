using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Campaign-only inspection/sorting beat. Existing floor enemies and exit are not rewired.</summary>
[DisallowMultipleComponent]
public sealed class EntrySortingEpisode : MonoBehaviour
{
    public enum Step { Choose, ScanCassette, BypassRelay, Encounter, Claim, Complete }

    [Serializable]
    public sealed class Counter
    {
        public GameObject station;
        public GameObject guardPrefab;
        public Transform guardSpawn;
        [NonSerialized] public GameObject guardRoot;
        [NonSerialized] public EnemyHealth guard;
        public XRSimpleInteractable release;
        public TextMeshPro display;
    }

    [SerializeField] private TowerEpisode towerEpisode;
    [SerializeField] private EntryInspectionAccess routeAccess;
    [SerializeField] private EntrySortingHall sortingHall;
    [SerializeField] private XRSimpleInteractable inspectionPanel;
    [SerializeField] private XRSimpleInteractable servicePanel;
    [SerializeField] private XRGrabInteractable cassette;
    [SerializeField] private Transform cassetteHome;
    [SerializeField] private EntryCassetteSocket scannerSocket;
    [SerializeField] private XRSimpleInteractable relay;
    [SerializeField] private Counter inspectionOutpost;
    [SerializeField] private Counter serviceOutpost;
    [SerializeField] private Transform entranceCheckpoint;
    [SerializeField] private TextMeshPro entranceDisplay;
    [SerializeField] private TextMeshPro scanDisplay;
    [SerializeField] private TextMeshPro relayDisplay;
    [SerializeField] private AudioSource circuitAudio;
    [SerializeField] private AudioClip circuitChime;

    public Step CurrentStep { get; private set; }
    public EntryInspectionAccess.Route Route { get; private set; }
    private Counter CurrentCounter =>
        Route == EntryInspectionAccess.Route.Inspection ? inspectionOutpost :
        Route == EntryInspectionAccess.Route.Service ? serviceOutpost : null;
    private bool Bound => towerEpisode && routeAccess && inspectionPanel && servicePanel && cassette &&
        cassetteHome && scannerSocket && relay && CounterReady(inspectionOutpost) && CounterReady(serviceOutpost);
    private bool listening;
    private bool cassetteLifted;
    private bool leadDefeated;
    private bool watchDefeated;
    public EntrySortingHall SortingHall => sortingHall;
    public void ConfigureHall(EntrySortingHall hall) => sortingHall = hall;
    private bool primed;
    public const string InitialObjective = "ENTRY // Choose A: inspection or B: service bypass";

    private static bool CounterReady(Counter c) => c != null && c.station && c.guardPrefab && c.guardSpawn && c.release;

    public void Configure(TowerEpisode episode, EntryInspectionAccess access, XRSimpleInteractable scanPanel,
        XRSimpleInteractable bypassPanel, XRGrabInteractable scanCassette, Transform home,
        EntryCassetteSocket socket, XRSimpleInteractable handRelay, Counter scanCounter,
        Counter bypassCounter, Transform entrancePoint, TextMeshPro entranceLabel, TextMeshPro scannerLabel, TextMeshPro relayLabel,
        AudioSource audio = null, AudioClip chime = null)
    {
        UnbindEvents();
        towerEpisode = episode;
        routeAccess = access;
        inspectionPanel = scanPanel;
        servicePanel = bypassPanel;
        cassette = scanCassette;
        cassetteHome = home;
        scannerSocket = socket;
        relay = handRelay;
        inspectionOutpost = scanCounter;
        serviceOutpost = bypassCounter;
        entranceCheckpoint = entrancePoint;
        entranceDisplay = entranceLabel;
        scanDisplay = scannerLabel;
        relayDisplay = relayLabel;
        circuitAudio = audio;
        circuitChime = chime;
        if (scannerSocket && cassette) scannerSocket.SetCassette(cassette);
        Prepare();
    }

    private void OnEnable() { if (primed) BindEvents(); }
    private void OnDisable() => UnbindEvents();

    private void Start()
    {
        if (primed) return;
        Prepare();
        // Arcade is intentionally left as a combat-only variant. Legacy panels are optional decoration.
        if (ArcadeModes.Active) return;
        if (Bound && routeAccess.Selected != EntryInspectionAccess.Route.None) Choose(routeAccess.Selected);
    }

    private void Prepare()
    {
        if (primed || !Bound) return;
        primed = true;
        ApplyVisualState();
        if (!ArcadeModes.Active) BindEvents();
    }

    private void BindEvents()
    {
        if (listening || !isActiveAndEnabled || !Bound || ArcadeModes.Active) return;
        routeAccess.Completed += OnChosen;
        inspectionPanel.selectEntered.AddListener(OnInspectionPanel);
        scannerSocket.selectEntered.AddListener(OnScanner);
        cassette.selectEntered.AddListener(OnLifted);
        relay.selectEntered.AddListener(OnRelay);
        inspectionOutpost.release.selectEntered.AddListener(OnInspectionRelease);
        serviceOutpost.release.selectEntered.AddListener(OnServiceRelease);
        GameEvents.EnemyKilled += OnEnemyKilled;
        listening = true;
    }

    private void UnbindEvents()
    {
        if (!listening) return;
        if (routeAccess) routeAccess.Completed -= OnChosen;
        if (inspectionPanel) inspectionPanel.selectEntered.RemoveListener(OnInspectionPanel);
        if (scannerSocket) scannerSocket.selectEntered.RemoveListener(OnScanner);
        if (cassette) cassette.selectEntered.RemoveListener(OnLifted);
        if (relay) relay.selectEntered.RemoveListener(OnRelay);
        if (inspectionOutpost != null && inspectionOutpost.release) inspectionOutpost.release.selectEntered.RemoveListener(OnInspectionRelease);
        if (serviceOutpost != null && serviceOutpost.release) serviceOutpost.release.selectEntered.RemoveListener(OnServiceRelease);
        GameEvents.EnemyKilled -= OnEnemyKilled;
        listening = false;
    }

    private bool CanAct => primed && !ArcadeModes.Active && isActiveAndEnabled &&
        (PlayerHealth.Current == null || !PlayerHealth.Current.IsPaused);

    private void OnChosen(EntryInspectionAccess.Route route) => Choose(route);
    private void OnInspectionPanel(SelectEnterEventArgs _) => ReissueCassette();
    private void OnScanner(SelectEnterEventArgs args) => TryReadCassette(args.interactableObject);
    private void OnLifted(SelectEnterEventArgs args)
    {
        if (!CanAct || CurrentStep != Step.ScanCassette || ReferenceEquals(args.interactorObject, scannerSocket)) return;
        cassetteLifted = true;
        Publish();
    }
    private void OnRelay(SelectEnterEventArgs _) { if (ReleaseBypassRelay()) Haptics.Pulse(relay, .32f, .085f); }
    private void OnInspectionRelease(SelectEnterEventArgs _) => TryClaim(EntryInspectionAccess.Route.Inspection);
    private void OnServiceRelease(SelectEnterEventArgs _) => TryClaim(EntryInspectionAccess.Route.Service);

    public bool Choose(EntryInspectionAccess.Route route)
    {
        if (!CanAct || CurrentStep != Step.Choose ||
            (route != EntryInspectionAccess.Route.Inspection && route != EntryInspectionAccess.Route.Service)) return false;
        Route = route;
        CurrentStep = route == EntryInspectionAccess.Route.Inspection ? Step.ScanCassette : Step.BypassRelay;
        Publish();
        return true;
    }

    public bool TryReadCassette(IXRSelectInteractable item) =>
        CanAct && CurrentStep == Step.ScanCassette && Route == EntryInspectionAccess.Route.Inspection &&
        scannerSocket.Accepts(item) && DispatchGuard();

    public bool ReleaseBypassRelay() =>
        CanAct && CurrentStep == Step.BypassRelay && Route == EntryInspectionAccess.Route.Service && DispatchGuard();

    public bool ReissueCassette()
    {
        if (!CanAct || CurrentStep != Step.ScanCassette || cassette.isSelected) return false;
        cassette.transform.SetPositionAndRotation(cassetteHome.position, cassetteHome.rotation);
        if (cassette.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.position = cassetteHome.position;
            rb.rotation = cassetteHome.rotation;
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        }
        cassetteLifted = false;
        Publish();
        return true;
    }

    private bool DispatchGuard()
    {
        var counter = CurrentCounter;
        if (counter == null) return false;
        CurrentStep = Step.Encounter;
        if (counter.guardPrefab && counter.guardSpawn && !counter.guardRoot)
        {
            counter.guardRoot = Instantiate(counter.guardPrefab, counter.guardSpawn.position, counter.guardSpawn.rotation, transform);
            counter.guardRoot.name = Route == EntryInspectionAccess.Route.Inspection ? "Entry / inspection guard" : "Entry / dispatch guard";
            counter.guard = counter.guardRoot.GetComponentInChildren<EnemyHealth>(true);
            if (!counter.guard) { Destroy(counter.guardRoot); counter.guardRoot = null; }
        }
        if (sortingHall) sortingHall.Arm(Route);
        RefreshEncounter();
        Publish();
        return true;
    }

    private void OnEnemyKilled(EnemyHealth enemy)
    {
        if (CurrentStep != Step.Encounter || !enemy) return;
        if (enemy == CurrentCounter?.guard) leadDefeated = true;
        else if (sortingHall && enemy == sortingHall.Overwatch) watchDefeated = true;
        else return;
        RefreshEncounter();
        Publish();
    }

    private void Update()
    {
        // Use the media/interaction state on resume too: select events can arrive during an XR pause.
        if (!CanAct) return;
        if (CurrentStep == Step.Choose && routeAccess.Selected != EntryInspectionAccess.Route.None)
            Choose(routeAccess.Selected);
        else if (CurrentStep == Step.ScanCassette && scannerSocket.hasSelection)
            TryReadCassette(scannerSocket.firstInteractableSelected);
        else if (CurrentStep == Step.Encounter && RefreshEncounter()) Publish();
    }

    private bool LeadAlive => !leadDefeated && CurrentCounter != null &&
        CurrentCounter.guard && CurrentCounter.guard.gameObject.activeInHierarchy && !CurrentCounter.guard.IsDead;
    private bool WatchAlive => !watchDefeated && sortingHall && sortingHall.OverwatchAlive;
    private bool RefreshEncounter()
    {
        if (CurrentStep != Step.Encounter || LeadAlive || WatchAlive) return false;
        // A despawn/scene cleanup must not strand the exit. Real defeats normally arrive through GameEvents.
        CurrentStep = Step.Claim;
        return true;
    }

    public bool TryClaim(EntryInspectionAccess.Route route)
    {
        if (!CanAct || CurrentStep != Step.Claim || Route != route || !towerEpisode) return false;
        if (!towerEpisode.Complete() && !towerEpisode.IsComplete) return false;
        CurrentStep = Step.Complete;
        Publish();
        return true;
    }

    private void Publish()
    {
        ApplyVisualState();
        if (towerEpisode)
        {
            var next = CurrentStep switch
            {
                Step.ScanCassette => cassetteLifted ? scannerSocket.transform : cassetteHome,
                Step.BypassRelay => relay.transform,
                Step.Encounter => sortingHall && LeadAlive && WatchAlive ? sortingHall.Approach :
                    WatchAlive ? sortingHall.OverwatchPost : CurrentCounter?.guardSpawn,
                Step.Claim => CurrentCounter?.release.transform,
                _ => entranceCheckpoint
            };
            var objective = CurrentStep == Step.ScanCassette && cassetteLifted
                ? "ENTRY A // Insert cassette into the cyan scanner cradle"
                : ObjectiveFor(CurrentStep, Route);
            if (sortingHall && CurrentStep == Step.Encounter)
            {
                string lane = Route == EntryInspectionAccess.Route.Inspection ? "A // INTAKE LANE" : "B // BAGGAGE FLANK";
                objective = LeadAlive && WatchAlive ? "SORTING HALL " + lane + " // Two responders" :
                    WatchAlive ? "SORTING HALL // Clear the marked watch post" :
                    "SORTING HALL // Clear the lane responder";
            }
            if (next && next.gameObject.activeInHierarchy) towerEpisode.Configure(objective, next);
        }
        if (sortingHall) sortingHall.UpdateReadiness(CurrentStep == Step.Encounter, !LeadAlive);
        AudioFeedback();
    }

    private void AudioFeedback()
    {
        if (Application.isPlaying && circuitAudio && circuitChime)
            circuitAudio.PlayOneShot(circuitChime, .34f);
    }

    public static string ObjectiveFor(Step step, EntryInspectionAccess.Route route)
    {
        switch (step)
        {
            case Step.ScanCassette: return "ENTRY A // Take the amber cassette beside the scanner";
            case Step.BypassRelay: return "ENTRY B // Follow the amber SERVICE RELAY marker and pull the hand release";
            case Step.Encounter: return route == EntryInspectionAccess.Route.Inspection
                ? "ENTRY A // Clear the guard at the CLAIM A counter"
                : "ENTRY B // Clear the guard at the DISPATCH B hatch";
            case Step.Claim: return route == EntryInspectionAccess.Route.Inspection
                ? "ENTRY A // Check in at CLAIM A"
                : "ENTRY B // Sign out at DISPATCH B";
            case Step.Complete: return "ENTRY // Transit clear";
            default: return InitialObjective;
        }
    }

    private void ApplyVisualState()
    {
        bool enabledForRun = !ArcadeModes.Active;
        bool scan = enabledForRun && CurrentStep == Step.ScanCassette;
        bool scanned = enabledForRun && Route == EntryInspectionAccess.Route.Inspection && CurrentStep >= Step.Encounter;
        // Don't disable a socket or held object during XRInteractionManager's own dispatch.
        // Leave the inserted cassette displayed in its cradle; further selects are ignored by state.
        if (cassette && enabledForRun && (scan || scanned)) cassette.gameObject.SetActive(true);
        else if (cassette) cassette.gameObject.SetActive(false);
        if (scannerSocket)
        {
            scannerSocket.PresentGuide(scan);
            scannerSocket.gameObject.SetActive(enabledForRun && (scan || scanned));
        }
        if (relay) relay.gameObject.SetActive(enabledForRun && CurrentStep == Step.BypassRelay);

        ShowCounter(inspectionOutpost, enabledForRun && Route == EntryInspectionAccess.Route.Inspection);
        ShowCounter(serviceOutpost, enabledForRun && Route == EntryInspectionAccess.Route.Service);
        if (entranceDisplay) entranceDisplay.text = !enabledForRun ? "TRANSIT" : CurrentStep switch
        {
            Step.ScanCassette => "TAKE CASSETTE",
            Step.BypassRelay => "USE RELAY",
            Step.Encounter => "SECURITY LOCK",
            Step.Claim => Route == EntryInspectionAccess.Route.Inspection ? "GO TO CLAIM A" : "GO TO DISPATCH B",
            Step.Complete => "TRANSIT CLEAR",
            _ => "CHOOSE A OR B"
        }; // Full objective instructions remain available on the wrist display.
        if (scanDisplay) scanDisplay.text = scan ? "A  /  INSERT HERE" : scanned ? "A  /  ACCEPTED" : "A  /  SCANNER";
        if (relayDisplay) relayDisplay.text = "B  /  SERVICE RELAY";
    }

    private void ShowCounter(Counter c, bool selected)
    {
        if (c == null) return;
        bool cold = !selected || CurrentStep < Step.Encounter;
        if (c.station) c.station.SetActive(!cold);
        // Never unsubscribe a select event from itself; a repeated select is rejected by TryClaim.
        bool canPress = !cold && CurrentStep >= Step.Claim;
        if (c.release && c.release.enabled != canPress) c.release.enabled = canPress;
        if (c.display) c.display.text = CurrentStep == Step.Complete ? "CLEARED" :
            canPress ? "CONFIRM TRANSIT" : "SECURITY LOCK";
    }
}
