using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Two physical input paths, one authorization sequence. No navigation or lift movement is authored here.</summary>
[RequireComponent(typeof(TowerEpisode))]
[DisallowMultipleComponent]
public sealed class AtriumTransfer : MonoBehaviour
{
    public enum Port { None, Observation, ReserveFeed, Boarding }
    [Serializable] public sealed class Station
    {
        public XRSimpleInteractable input;
        public Transform standingPoint;
        public TMP_Text display;
        public Renderer signal;
        public Transform lever;

        public Station(XRSimpleInteractable input, Transform standingPoint, TMP_Text display,
            Renderer signal, Transform lever = null)
        {
            this.input = input;
            this.standingPoint = standingPoint;
            this.display = display;
            this.signal = signal;
            this.lever = lever;
        }
    }

    [SerializeField] private TowerEpisode episode;
    [SerializeField] private Station observation;
    [SerializeField] private Station reserveFeed;
    [SerializeField] private Station boarding;
    [SerializeField] private Light reserveLamp;

    public Port ActiveRoute { get; private set; }
    [SerializeField] private AtriumArrivalEncounter arrival;
    private bool boarded;
    public bool IsBoarded => boarded || (episode != null && episode.IsComplete);
    public bool BindArrival(AtriumArrivalEncounter encounter)
    {
        if (IsBoarded || encounter == null || encounter.gameObject.scene != gameObject.scene) return false;
        arrival = encounter;
        return true;
    }
    public void RefreshArrivalFeedback() => Refresh();
    public const float MaxReach = 1.65f;
    public const float MaxFloorDifference = .84f;
    private static readonly Color32 Standby = new(167, 193, 195, 255);
    private static readonly Color32 Cyan = new(126, 234, 237, 255);
    private static readonly Color32 Amber = new(253, 189, 111, 255);
    private static readonly Color32 Ready = new(151, 240, 171, 255);
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock block;
    private Station listeningUpper, listeningLower, listeningBoarding;

    public bool Bind(TowerEpisode gate, Station high, Station low, Station common, Light backupLamp = null)
    {
        if (ActiveRoute != Port.None || gate == null || gate.gameObject != gameObject ||
            !SameScene(high) || !SameScene(low) || !SameScene(common) ||
            high.input == low.input || high.input == common.input || low.input == common.input ||
            high.standingPoint == low.standingPoint || high.standingPoint == common.standingPoint ||
            low.standingPoint == common.standingPoint)
            return false;
        Unsubscribe();
        episode = gate;
        observation = high;
        reserveFeed = low;
        boarding = common;
        reserveLamp = backupLamp != null && backupLamp.gameObject.scene == gameObject.scene ? backupLamp : null;
        Subscribe();
        Refresh();
        return true;
    }

    private bool SameScene(Station station) => station != null && InScene(station.input) && InScene(station.standingPoint)
        && InScene(station.display) && InScene(station.signal) && (station.lever == null || InScene(station.lever));

    private bool InScene(Component component) => component != null && component.gameObject.scene == gameObject.scene;

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (!isActiveAndEnabled || listeningUpper != null ||
            !SameScene(observation) || !SameScene(reserveFeed) || !SameScene(boarding)) return;
        listeningUpper = observation;
        listeningLower = reserveFeed;
        listeningBoarding = boarding;
        listeningUpper.input.selectEntered.AddListener(SelectObservation);
        listeningLower.input.selectEntered.AddListener(SelectReserve);
        listeningBoarding.input.selectEntered.AddListener(SelectBoarding);
    }

    private void Unsubscribe()
    {
        if (listeningUpper?.input != null) listeningUpper.input.selectEntered.RemoveListener(SelectObservation);
        if (listeningLower?.input != null) listeningLower.input.selectEntered.RemoveListener(SelectReserve);
        if (listeningBoarding?.input != null) listeningBoarding.input.selectEntered.RemoveListener(SelectBoarding);
        listeningUpper = listeningLower = listeningBoarding = null;
    }

    private void SelectObservation(SelectEnterEventArgs _) => UseFromRig(Port.Observation);
    private void SelectReserve(SelectEnterEventArgs _) => UseFromRig(Port.ReserveFeed);
    private void SelectBoarding(SelectEnterEventArgs _) => UseFromRig(Port.Boarding);

    private Station Resolve(Port port) => port switch
    {
        Port.Observation => observation,
        Port.ReserveFeed => reserveFeed,
        Port.Boarding => boarding,
        _ => null
    };

    private void UseFromRig(Port port)
    {
        var rig = PlayerHealth.Current;
        if (rig == null || rig.gameObject.scene != gameObject.scene || rig.currentHealth <= 0f || rig.IsPaused) return;
        var station = Resolve(port);
        if (!SameScene(station)) return;
        var cam = rig.GetComponentInChildren<Camera>();
        var eye = cam != null ? cam.transform.position : rig.transform.position + Vector3.up * 1.45f;
        Vector3 floor = new(eye.x, rig.transform.position.y, eye.z);
        int blocks = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Enemy", "UI");
        if (Physics.Linecast(eye, station.input.transform.position, blocks, QueryTriggerInteraction.Ignore)) return;
        TryUse(port, floor);
    }

    /// <summary>Gameplay transition. Position is the same-floor avatar reference, not the ray impact.</summary>
    public bool TryUse(Port port, Vector3 avatarFloor)
    {
        if (!isActiveAndEnabled || ArcadeModes.Active || episode == null || !episode.IsConfigured || IsBoarded) return false;
        var station = Resolve(port);
        if (!SameScene(station) || !station.input.isActiveAndEnabled || !WithinAccess(avatarFloor, station.standingPoint.position))
            return false;

        if (port == Port.Boarding)
        {
            if (ActiveRoute == Port.None) return false;
            if (arrival != null)
            {
                if (!arrival.TryBegin(episode, this)) return false;
            }
            else if (!episode.Complete()) return false;
            boarded = true;
        }
        else
        {
            if (ActiveRoute != Port.None) return false;
            ActiveRoute = port;
            if (arrival != null) arrival.ShowFeeder(port);
            episode.Configure(
                port == Port.Observation
                   ? "Окно отправления подтверждено. Приложите пропуск на северном терминале"
                   : "Резервная линия D9 включена. Приложите пропуск на северном терминале",
                boarding.standingPoint);
        }
        Refresh();
        return true;
    }

    public static bool WithinAccess(Vector3 from, Vector3 point)
    {
        Vector3 v = from - point;
        return float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z) &&
            Mathf.Abs(v.y) <= MaxFloorDifference && v.x * v.x + v.z * v.z <= MaxReach * MaxReach;
    }

    private void Refresh()
    {
        if (reserveLamp != null) reserveLamp.enabled = ActiveRoute == Port.ReserveFeed;
        if (reserveFeed?.lever != null)
            reserveFeed.lever.localRotation = Quaternion.Euler(ActiveRoute == Port.ReserveFeed ? -31f : 24f, 0, 0);
        if (ArcadeModes.Active)
        {
            Show(observation, "GALLERY / TRANSFER\nTIMED MODE", Standby);
            Show(reserveFeed, "D9 / RESERVE FEED\nTIMED MODE", Standby);
            Show(boarding, "NORTH TRANSFER\nTIMED MODE", Standby);
            return;
        }
        Show(observation, ActiveRoute switch
        {
            Port.Observation => "WINDOW VERIFIED\nNORTH TRANSFER READY",
            Port.ReserveFeed => "GALLERY / TRANSFER\nD9 LINK ALREADY ACTIVE",
            _ => "GALLERY / TRANSFER\nSCAN DEPARTURE WINDOW"
        }, ActiveRoute == Port.ReserveFeed ? Standby : Cyan);
        Show(reserveFeed, ActiveRoute switch
        {
            Port.ReserveFeed => "RESERVE FEED ONLINE\nNORTH TRANSFER READY",
            Port.Observation => "D9 / RESERVE FEED\nGALLERY LINK ACTIVE",
            _ => "D9 / RESERVE FEED\nTHROW THE SWITCH"
        }, ActiveRoute == Port.Observation ? Standby : Amber);
        Show(boarding, IsBoarded ? ((arrival != null && arrival.Remaining > 0) ?
            "PASS VALIDATED\nNORTH SERVICE RESPONSE" : "PASS VALIDATED\nLIFT INTERLOCK READY") : ActiveRoute == Port.None ?
            "NORTH TRANSFER\nOPEN EITHER ROUTE FIRST" :
            "NORTH TRANSFER\nVALIDATE BOARDING PASS", ActiveRoute == Port.None ? Standby : Ready);
    }

    private void Show(Station station, string label, Color32 color)
    {
        if (!SameScene(station)) return;
        station.display.text = label;
        station.display.color = color;
        block ??= new MaterialPropertyBlock();
        station.signal.GetPropertyBlock(block);
        block.SetColor(Emission, (Color)color * (color.Equals(Standby) ? .56f : 1.65f));
        station.signal.SetPropertyBlock(block);
    }
}