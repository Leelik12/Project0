using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>F61's two credentials converge at the original exit. Controls never move
/// a collider, interrupt combat, create a second lift, or insert a timed wait.</summary>
[DisallowMultipleComponent]
public sealed class HighFloorClearance : MonoBehaviour
{
    public enum Phase { Choose, StaffPower, DispatchCorporate, DispatchStaff, Done }
    public enum Station { CorporateReader, StaffManifest, StaffPower, Dispatch, ConferenceTransfer }

    [Serializable] public sealed class Panel
    {
        public XRSimpleInteractable interactable;
        public TextMeshPro status;
    }

    [SerializeField] private TowerEpisode episode;
    [SerializeField] private Transform entranceChoice;
    [SerializeField] private Panel corporateReader, staffManifest, staffPower, dispatch;
    [SerializeField] private Transform supplyDrop;
    [SerializeField] private GameObject staffSupply;
    [SerializeField] private Panel conferenceTransfer;

    private Camera eyes;
    public Phase Current { get; private set; }
    public bool ConferenceReleased { get; private set; }
    private bool WaitingForConference => Valid(conferenceTransfer) && !ConferenceReleased;

    public void BindConference(Panel conference)
    {
        if (Current != Phase.Choose || !Valid(conference)) throw new ArgumentException("Scene-local conference transfer required.");
        Unsubscribe();
        conferenceTransfer = conference;
        Refresh();
        if (Application.isPlaying) Subscribe();
    }

    public static bool TryAdvance(Phase current, Station station, out Phase next)
    {
        next = (current, station) switch
        {
            (Phase.Choose, Station.CorporateReader) => Phase.DispatchCorporate,
            (Phase.Choose, Station.StaffManifest) => Phase.StaffPower,
            (Phase.StaffPower, Station.StaffPower) => Phase.DispatchStaff,
            (Phase.DispatchCorporate or Phase.DispatchStaff, Station.Dispatch) => Phase.Done,
            _ => current
        };
        return current != next;
    }

    public void Configure(TowerEpisode objective, Transform junction, Panel corporate, Panel manifest,
        Panel service, Panel liftDispatch, GameObject supplyPrefab, Transform dropPose)
    {
        if (Current != Phase.Choose || objective == null || junction == null ||
            !Valid(corporate) || !Valid(manifest) || !Valid(service) || !Valid(liftDispatch) ||
            corporate.interactable == manifest.interactable || corporate.interactable == service.interactable ||
            corporate.interactable == liftDispatch.interactable || manifest.interactable == service.interactable ||
            manifest.interactable == liftDispatch.interactable || service.interactable == liftDispatch.interactable)
            throw new ArgumentException("F61 requires four unique scene-local interactables and a junction.");
        Unsubscribe();
        episode = objective; entranceChoice = junction;
        corporateReader = corporate; staffManifest = manifest; staffPower = service; dispatch = liftDispatch;
        staffSupply = supplyPrefab; supplyDrop = dropPose;
        Refresh();
        if (Application.isPlaying) Subscribe();
    }

    private bool Valid(Panel p) => p?.interactable != null && p.status != null &&
        p.interactable.gameObject.scene == gameObject.scene && p.status.gameObject.scene == gameObject.scene;

    private void OnEnable() { if (Application.isPlaying) Subscribe(); }
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (!isActiveAndEnabled) return;
        Unsubscribe(); // Rebinding cannot register any input twice.
        if (Valid(corporateReader)) corporateReader.interactable.selectEntered.AddListener(CorporateSelected);
        if (Valid(staffManifest)) staffManifest.interactable.selectEntered.AddListener(ManifestSelected);
        if (Valid(staffPower)) staffPower.interactable.selectEntered.AddListener(PowerSelected);
        if (Valid(dispatch)) dispatch.interactable.selectEntered.AddListener(DispatchSelected);
        if (Valid(conferenceTransfer)) conferenceTransfer.interactable.selectEntered.AddListener(ConferenceSelected);
    }

    private void Unsubscribe()
    {
        if (Valid(corporateReader)) corporateReader.interactable.selectEntered.RemoveListener(CorporateSelected);
        if (Valid(staffManifest)) staffManifest.interactable.selectEntered.RemoveListener(ManifestSelected);
        if (Valid(staffPower)) staffPower.interactable.selectEntered.RemoveListener(PowerSelected);
        if (Valid(dispatch)) dispatch.interactable.selectEntered.RemoveListener(DispatchSelected);
        if (Valid(conferenceTransfer)) conferenceTransfer.interactable.selectEntered.RemoveListener(ConferenceSelected);
    }

    private void CorporateSelected(SelectEnterEventArgs _) => Use(Station.CorporateReader, corporateReader);
    private void ManifestSelected(SelectEnterEventArgs _) => Use(Station.StaffManifest, staffManifest);
    private void PowerSelected(SelectEnterEventArgs _) => Use(Station.StaffPower, staffPower);
    private void DispatchSelected(SelectEnterEventArgs _) => Use(Station.Dispatch, dispatch);
    private void ConferenceSelected(SelectEnterEventArgs _) => Use(Station.ConferenceTransfer, conferenceTransfer);

    private bool NearControl(Panel panel)
    {
        var player = PlayerHealth.Current;
        if (!Valid(panel) || player == null || player.IsPaused || player.gameObject.scene != gameObject.scene)
            return false;
        if (!eyes || !eyes.transform.IsChildOf(player.transform)) eyes = player.GetComponentInChildren<Camera>();
        if (eyes == null) return false;
        Vector3 p = panel.interactable.transform.position;
        Vector3 toControl = p - eyes.transform.position;
        var flat = Vector3.ProjectOnPlane(toControl, Vector3.up);
        if (flat.sqrMagnitude > 1.65f * 1.65f || Mathf.Abs(toControl.y) > 1.45f) return false;
        // Allow direct or ray selection in short range, but no operating through the back
        // of a wall. Colliders on the player's own hands/body do not count as walls.
        var hits = Physics.RaycastAll(eyes.transform.position, toControl.normalized,
            Mathf.Max(0f, toControl.magnitude - .025f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
            if (hit.collider && !hit.collider.transform.IsChildOf(player.transform)) return false;
        return true;
    }

    private void Use(Station station, Panel panel)
    {
        if (ArcadeModes.Active || !isActiveAndEnabled || episode == null || !episode.IsConfigured || episode.IsComplete) return;
        if (station == Station.ConferenceTransfer)
        {
            if (!WaitingForConference || (Current != Phase.DispatchCorporate && Current != Phase.DispatchStaff) || !NearControl(panel)) return;
            ConferenceReleased = true;
            Refresh();
            return;
        }
        if (station == Station.Dispatch && WaitingForConference) return;
        if (!TryAdvance(Current, station, out var next) || !NearControl(panel)) return;
        if (next == Phase.Done && !episode.Complete()) return;
        Current = next; // Commit before spawning stock: selecting twice cannot duplicate it.
        if (station == Station.StaffPower && staffSupply && supplyDrop)
            Instantiate(staffSupply, supplyDrop.position, supplyDrop.rotation);
        Refresh();
    }

    private static void Status(Panel p, string label, Color32 color)
    {
        if (p?.status == null) return;
        p.status.text = label;
        p.status.color = color;
    }

    private void Refresh()
    {
        var ready = new Color32(143, 251, 231, 255);
        var amber = new Color32(255, 197, 126, 255);
        var closed = new Color32(168, 179, 179, 255);
        Status(corporateReader, Current == Phase.Choose ? "AUTHORIZE LIFT" :
            Current == Phase.DispatchCorporate ? "CREDENTIAL ACCEPTED" : "OTHER ROUTE ACTIVE",
            Current == Phase.Choose || Current == Phase.DispatchCorporate ? ready : closed);
        Status(staffManifest, Current == Phase.Choose ? "READ SHIFT PERMIT" :
            Current == Phase.StaffPower || Current == Phase.DispatchStaff ? "PERMIT VERIFIED" : "OTHER ROUTE ACTIVE",
            Current == Phase.Choose || Current == Phase.StaffPower ? amber : closed);
        Status(staffPower, Current == Phase.StaffPower ? "RESTORE LIFT POWER" :
            Current == Phase.DispatchStaff ? (staffSupply && supplyDrop ? "POWER / STOCK RELEASED" : "POWER RESTORED") : "SHIFT PERMIT REQUIRED",
            Current == Phase.StaffPower ? amber : closed);
        bool canTransfer = Current == Phase.DispatchCorporate || Current == Phase.DispatchStaff;
        Status(conferenceTransfer, ConferenceReleased ? "TRANSFER ACCEPTED" : canTransfer ? "CONFIRM TRANSFER" : "ROUTE CLEARANCE REQUIRED",
            canTransfer ? ready : closed);
        Status(dispatch, Current == Phase.Choose || Current == Phase.StaffPower ? "CLEARANCE REQUIRED" :
            Current == Phase.Done ? "LIFT CALLED" : WaitingForConference ? "CONFERENCE TRANSFER REQUIRED" : "CONFIRM DEPARTURE",
            canTransfer && !WaitingForConference ? ready : closed);
        if (episode == null) return;
        switch (Current)
        {
            case Phase.Choose: episode.Configure("Офисный допуск или пропуск смены", entranceChoice); break;
            case Phase.StaffPower: episode.Configure("Восстанови питание на служебном посту", staffPower.interactable.transform); break;
            case Phase.DispatchCorporate:
            case Phase.DispatchStaff:
                if (WaitingForConference) episode.Configure("Подтверди пропуск в переговорной",conferenceTransfer.interactable.transform);
                else episode.Configure("Подтверди отправление у лифта", dispatch.interactable.transform);
                break;
        }
    }
}