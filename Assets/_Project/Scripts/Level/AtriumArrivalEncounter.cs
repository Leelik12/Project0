using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TMPro;

/// <summary>One event-driven reinforcement from the existing northern gallery. No teleports, timer gates or global roster changes.</summary>
[DisallowMultipleComponent]
public sealed class AtriumArrivalEncounter : MonoBehaviour
{
    [SerializeField] private EnemyHealth[] members;
    [SerializeField] private Transform shutter;
    [SerializeField] private Vector3 openTravel;
    [SerializeField] private Collider shutterCollider;
    [SerializeField] private Transform exitMarker;
    [SerializeField] private TMP_Text sign;
    [SerializeField] private Light galleryCircuit;
    [SerializeField] private Light lowerCircuit;
    [SerializeField] private Light arrivalCircuit;
    [SerializeField] private Light exitCircuit;
    [SerializeField] private AudioSource shutterCue;

    public IReadOnlyList<EnemyHealth> Members => members ?? System.Array.Empty<EnemyHealth>();
    public bool HasArrived { get; private set; }
    public int Remaining { get; private set; }
    private TowerEpisode gate;
    private AtriumTransfer transfer;
    private Vector3 shut, open;
    private float slide;

    public bool Configure(EnemyHealth[] roster, Transform visual, Vector3 travel, Collider solid, Transform exit,
        TMP_Text display, Light gallery, Light lower, Light inbound, Light outbound, AudioSource openingCue = null)
    {
        if (HasArrived || roster == null || roster.Length != 2 || roster[0] == roster[1] ||
            !Local(roster[0]) || !Local(roster[1]) || Actor(roster[0]) == null || Actor(roster[1]) == null || Actor(roster[0]) == Actor(roster[1]) || !Local(visual) || !Local(solid) || !Local(exit) ||
            !Local(display) || !Local(gallery) || !Local(lower) || !Local(inbound) || !Local(outbound) ||
            !(travel.sqrMagnitude > .6f && travel.sqrMagnitude < 9f))
            return false;
        members = (EnemyHealth[])roster.Clone();
        shutter = visual;
        openTravel = travel;
        shutterCollider = solid;
        exitMarker = exit;
        sign = display;
        galleryCircuit = gallery;
        lowerCircuit = lower;
        arrivalCircuit = inbound;
        exitCircuit = outbound;
        shutterCue = Local(openingCue) ? openingCue : null;
        for (int i = 0; i < members.Length; ++i) Actor(members[i]).SetActive(false);
        SetLights(AtriumTransfer.Port.None, false, false);
        return true;
    }

    private GameObject Actor(EnemyHealth member)
    {
        if (!member || !member.transform.IsChildOf(transform)) return null;
        var t = member.transform;
        while (t.parent != transform && t.parent != null) t = t.parent;
        return t.parent == transform ? t.gameObject : null;
    }

    private bool Local(Component c) => c && c.gameObject.scene == gameObject.scene;

    private void OnEnable() => GameEvents.EnemyKilled += OnEnemyKilled;
    private void OnDisable() => GameEvents.EnemyKilled -= OnEnemyKilled;

    public void ShowFeeder(AtriumTransfer.Port route)
    {
        if (!HasArrived) SetLights(route, false, false);
    }

    public bool TryBegin(TowerEpisode episode, AtriumTransfer source)
    {
        if (HasArrived || ArcadeModes.Active || !isActiveAndEnabled || !Local(episode) || !Local(source) ||
            !episode.IsConfigured || !Local(shutter) || !Local(shutterCollider) || !Local(exitMarker) ||
            members == null || members.Length != 2)
            return false;
        foreach (var member in members)
        {
            if (!Local(member) || member.IsDead || !member.TryGetComponent<EnemyStateManager>(out var brain) || !brain.agent)
                return false;
            var filter = new NavMeshQueryFilter { agentTypeID = brain.agent.agentTypeID, areaMask = brain.agent.areaMask };
            if (!NavMesh.SamplePosition(brain.agent.transform.position, out var surface, .48f, filter) ||
                Mathf.Abs(surface.position.y - brain.agent.transform.position.y) > .3f)
                return false; // Authoring validates this against the exact awake prefab well before saving.
        }

        gate = episode;
        transfer = source;
        HasArrived = true;
        shut = shutter.localPosition;
        open = shut + openTravel;
        slide = 0f;
        shutterCollider.enabled = false;
        if (shutterCue != null && shutterCue.clip != null) shutterCue.Play();
        Remaining = members.Length;
        SetLights(source.ActiveRoute, true, false);
        Refresh();
        foreach (var member in members) Actor(member).SetActive(true);
        return true;
    }

    private void OnEnemyKilled(EnemyHealth member)
    {
        if (!HasArrived || members == null || System.Array.IndexOf(members, member) < 0) return;
        Refresh();
    }

    private void LateUpdate()
    {
        if (shutter == null || !HasArrived) return;
        if (slide < 1f)
        {
            // Cosmetic motion only. AI spawn and progression never wait for the animation.
            slide = Mathf.Min(1f, slide + Time.deltaTime * 2.9f);
            shutter.localPosition = Vector3.Lerp(shut, open, Mathf.SmoothStep(0f, 1f, slide));
        }
        // Keep the objective resolvable even if a separate scene system removes a defeated prefab.
        if (Remaining > 0 && Count() != Remaining) Refresh();
    }

    private int Count()
    {
        int n = 0;
        foreach (var member in members) if (member && !member.IsDead) ++n;
        return n;
    }

    private void Refresh()
    {
        Remaining = Count();
        if (Remaining > 0)
        {
            sign.text = "NORTH SERVICE OPEN\nGUARDS REMAINING  " + Remaining;
            gate.Configure("Подмога у северного выхода: осталось " + Remaining, exitMarker);
        }
        else
        {
            sign.text = "AREA SECURE\nFOLLOW LIFT MARKERS";
            SetLights(transfer.ActiveRoute, false, true);
            gate.Complete();
        }
        transfer.RefreshArrivalFeedback();
    }

    private void SetLights(AtriumTransfer.Port route, bool inbound, bool outbound)
    {
        if (galleryCircuit) galleryCircuit.enabled = route == AtriumTransfer.Port.Observation;
        if (lowerCircuit) lowerCircuit.enabled = route == AtriumTransfer.Port.ReserveFeed;
        if (arrivalCircuit) arrivalCircuit.enabled = inbound;
        if (exitCircuit) exitCircuit.enabled = outbound;
    }
}