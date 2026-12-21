using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class BasementEpisode : MonoBehaviour
{
    public enum Step { ChooseRoute, RedirectServer, StopLeak, RepairPower, Reinforcements, Complete, Bypassed }
    public enum ActionId { ServerBreaker, ServiceValve, RepairBreaker }

    [Serializable]
    public sealed class Station
    {
        public XRSimpleInteractable control;
        public Transform checkpoint;
        public Transform lever;
        public TextMeshPro status;
        public AudioSource actionAudio;

        public void SetFeedback(string message, Color color, bool turn = false)
        {
            if (status != null) { status.text = message; status.color = color; }
            if (turn && lever != null) lever.Rotate(Vector3.right, 42f, Space.Self);
            if (turn && actionAudio != null && actionAudio.clip != null) actionAudio.Play();
        }
    }

    [Serializable]
    public sealed class Gate
    {
        public Transform anchor;
        public BoxCollider blocker;
        public NavMeshObstacle obstacle;
        public Transform leftLeaf, rightLeaf;
        public TextMeshPro status;
        [NonSerialized] private Vector3 leftClosed;
        [NonSerialized] private Vector3 rightClosed;
        [NonSerialized] private float slide;

        public bool IsOpen { get; private set; }

        public void Capture()
        {
            if (leftLeaf) leftClosed = leftLeaf.localPosition;
            if (rightLeaf) rightClosed = rightLeaf.localPosition;
        }

        public void SetOpen(bool open, bool snap = false)
        {
            IsOpen = open;
            if (blocker != null) blocker.enabled = !open;
            if (obstacle != null) obstacle.enabled = !open;
            if (status != null)
            {
                status.text = open ? "SHUTTER OPEN / LIFT" : "LIFT FEED OFFLINE";
                status.color = open ? Ready : Locked;
            }
            if (snap) Animate(1f, true);
        }

        public void Animate(float delta, bool snap = false)
        {
            float target = IsOpen ? 1f : 0f;
            if (!snap && Mathf.Approximately(slide, target)) return;
            slide = snap ? target : Mathf.MoveTowards(slide, target, delta * 3.75f);
            float eased = Mathf.SmoothStep(0f, 1f, slide);
            Move(leftLeaf, leftClosed, -1.72f * eased);
            Move(rightLeaf, rightClosed, 1.72f * eased);
        }

        private void Move(Transform leaf, Vector3 closed, float across)
        {
            if (leaf && leaf.parent && anchor)
                leaf.localPosition = closed + leaf.parent.InverseTransformVector(anchor.TransformVector(Vector3.right * across));
        }
    }

    [Serializable]
    public sealed class Support
    {
        public GameObject prefab;
        public Transform deployment, patrol;
    }

    private static readonly Color Locked = new(1f, .52f, .29f);
    private static readonly Color Ready = new(.35f, 1f, .82f);
    private static readonly Color Cyan = new(.31f, .92f, 1f);
    private static readonly Color Amber = new(1f, .73f, .36f);

    [SerializeField] private TowerEpisode episode;
    [SerializeField] private BasementRouteChoice route;
    [SerializeField] private Transform fork;
    [SerializeField] private Station serverBreaker, reliefValve, repairBreaker;
    [SerializeField] private Gate serverGate, serviceGate;
    [SerializeField] private Support[] serverSupport, serviceSupport;
    [SerializeField] private AudioSource leakLoop;
    [SerializeField] private ParticleSystem coolantVapour;

    private readonly List<EnemyHealth> activeSupport = new(2);
    private BasementRouteChoice.Path path;
    private bool returning;
    public Step CurrentStep { get; private set; }
    public int SupportAlive
    {
        get
        {
            int count = 0;
            foreach (var actor in activeSupport)
                if (actor && !actor.IsDead) count++;
            return count;
        }
    }

    public void Configure(TowerEpisode objective, BasementRouteChoice selector, Transform forkPoint,
        Station server, Station valve, Station repair, Gate coldGate, Gate warmGate,
        Support[] coldSupport, Support[] warmSupport, AudioSource leak)
    {
        episode = objective; route = selector; fork = forkPoint;
        serverBreaker = server; reliefValve = valve; repairBreaker = repair;
        serverGate = coldGate; serviceGate = warmGate;
        serverSupport = coldSupport; serviceSupport = warmSupport; leakLoop = leak;
        episode.Configure("Выбери ветку подвала", fork);
    }

    public void SetCoolantVapour(ParticleSystem vapour) => coolantVapour = vapour;

    private void Awake()
    {
        serverGate?.Capture();
        serviceGate?.Capture();
        // Arcade handles its own roster and exit rules; leave both passages untouched.
        bool bypass = ArcadeModes.Active || !WellWired();
        serverGate?.SetOpen(bypass, true);
        serviceGate?.SetOpen(bypass, true);
        if (!bypass) return;
        CurrentStep = Step.Bypassed;
        if (leakLoop != null) leakLoop.Stop();
        if (coolantVapour != null) coolantVapour.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (episode && !ArcadeModes.Active) episode.Complete();
    }

    private bool WellWired() => episode && route && fork &&
        HasStation(serverBreaker) && HasStation(reliefValve) && HasStation(repairBreaker) &&
        HasGate(serverGate) && HasGate(serviceGate);

    private static bool HasStation(Station station) => station != null && station.control && station.checkpoint;
    private static bool HasGate(Gate gate) => gate != null && gate.anchor && gate.blocker;

    private void OnEnable()
    {
        if (serverBreaker?.control != null) serverBreaker.control.selectEntered.AddListener(SelectServer);
        if (reliefValve?.control != null) reliefValve.control.selectEntered.AddListener(SelectValve);
        if (repairBreaker?.control != null) repairBreaker.control.selectEntered.AddListener(SelectRepair);
    }

    private void OnDisable()
    {
        if (serverBreaker?.control != null) serverBreaker.control.selectEntered.RemoveListener(SelectServer);
        if (reliefValve?.control != null) reliefValve.control.selectEntered.RemoveListener(SelectValve);
        if (repairBreaker?.control != null) repairBreaker.control.selectEntered.RemoveListener(SelectRepair);
    }

    private void SelectServer(SelectEnterEventArgs _) => Perform(ActionId.ServerBreaker);
    private void SelectValve(SelectEnterEventArgs _) => Perform(ActionId.ServiceValve);
    private void SelectRepair(SelectEnterEventArgs _) => Perform(ActionId.RepairBreaker);

    private void Update()
    {
        if (CurrentStep == Step.Bypassed) return;
        serverGate?.Animate(Time.deltaTime);
        serviceGate?.Animate(Time.deltaTime);
        if (CurrentStep == Step.Complete || !route || !PlayerCanAct()) return;
        ReadRoute();
        if (CurrentStep == Step.Reinforcements)
        {
            if (SupportAlive == 0) Finish();
            return;
        }
        AllowBacktrack();
    }

    private bool PlayerCanAct()
    {
        var player = PlayerHealth.Current;
        return player && player.GetCurrentHealth() > 0f && !player.IsPaused && player.gameObject.scene == gameObject.scene;
    }

    private void ReadRoute()
    {
        if (path != BasementRouteChoice.Path.Unchosen || route.Selected == BasementRouteChoice.Path.Unchosen) return;
        path = route.Selected;
        if (path == BasementRouteChoice.Path.Server)
        {
            serviceGate.SetOpen(true, true); // the original opposite branch lock remains in charge
            CurrentStep = Step.RedirectServer;
            episode.Configure("Переключи питание шахты", serverBreaker.checkpoint);
            serverBreaker.SetFeedback("REDIRECT LIFT FEED", Cyan);
        }
        else
        {
            serverGate.SetOpen(true, true);
            CurrentStep = Step.StopLeak;
            episode.Configure("Перекрой утечку у обменника", reliefValve.checkpoint);
            reliefValve.SetFeedback("CLOSE COOLANT RETURN", Amber);
            if (leakLoop != null && leakLoop.clip != null) leakLoop.Play();
            if (coolantVapour != null) coolantVapour.Play();
        }
    }

    /// <summary>XR accessibility can put a player beyond both entrance triggers. Open for retreat
    /// only when already past the selected portal; doing so never satisfies the floor objective.</summary>
    private void AllowBacktrack()
    {
        if (path == BasementRouteChoice.Path.Unchosen) return;
        Gate gate = path == BasementRouteChoice.Path.Server ? serverGate : serviceGate;
        var eyes = Camera.main;
        var p = eyes != null && eyes.gameObject.scene == gameObject.scene
            ? eyes.transform.position : PlayerHealth.Current.transform.position;
        Vector3 local = gate.anchor.InverseTransformPoint(p);
        if (!returning && local.z > .30f &&
            route.transform.InverseTransformPoint(p).z < 27f)
        {
            returning = true;
            gate.SetOpen(true);
        }
        else if (returning && local.z < -.62f)
        {
            returning = false;
            gate.SetOpen(false);
        }
    }

    public bool Perform(ActionId action)
    {
        if (!isActiveAndEnabled || !WellWired() || ArcadeModes.Active || !PlayerCanAct()) return false;
        ReadRoute();
        switch (CurrentStep, action)
        {
            case (Step.RedirectServer, ActionId.ServerBreaker):
                serverBreaker.SetFeedback("LIFT POWER / ROUTED", Ready, true);
                Release(serverGate, serverSupport);
                return true;
            case (Step.StopLeak, ActionId.ServiceValve):
                reliefValve.SetFeedback("COOLANT RETURN / CLOSED", Ready, true);
                if (leakLoop != null) leakLoop.Stop();
                if (coolantVapour != null) coolantVapour.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                repairBreaker.SetFeedback("ROUTE LIFT FEED", Amber);
                CurrentStep = Step.RepairPower;
                episode.Configure("Подай питание на ремонтном щите", repairBreaker.checkpoint);
                return true;
            case (Step.RepairPower, ActionId.RepairBreaker):
                repairBreaker.SetFeedback("LIFT POWER / ROUTED", Ready, true);
                Release(serviceGate, serviceSupport);
                return true;
            default:
                return false;
        }
    }

    private void Release(Gate gate, Support[] support)
    {
        CurrentStep = Step.Reinforcements;
        gate.SetOpen(true); // physical opening is immediate; visual travel never owns progression
        Vector3 approach = gate.anchor.position + gate.anchor.forward * .9f;
        bool hasApproach = NavMesh.SamplePosition(approach, out var from, 1.4f, NavMesh.AllAreas);
        var candidate = new NavMeshPath();
        foreach (var slot in support ?? Array.Empty<Support>())
        {
            if (slot == null || !slot.prefab || !slot.deployment) continue;
            if (!hasApproach || !NavMesh.SamplePosition(slot.deployment.position, out var projection, .45f, NavMesh.AllAreas) ||
                Mathf.Abs(projection.position.y - slot.deployment.position.y) > .3f ||
                !NavMesh.CalculatePath(projection.position, from.position, NavMesh.AllAreas, candidate) ||
                candidate.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning("[Basement] Support deployment outside playable NavMesh: " + slot.deployment.name, this);
                continue; // never count an unreachable/deleted enemy toward the exit
            }

            var actor = Instantiate(slot.prefab, projection.position, slot.deployment.rotation, transform);
            var ai = actor.GetComponentInChildren<EnemyStateManager>(true);
            var hp = actor.GetComponentInChildren<EnemyHealth>(true);
            if (!hp || !ai)
            {
                Destroy(actor);
                continue;
            }

            actor.transform.position += projection.position + Vector3.up * .016f - ai.transform.position;
            ai.patrolPoints = slot.patrol ? new[] { slot.deployment, slot.patrol } : new[] { slot.deployment };
            if (!actor.activeSelf) actor.SetActive(true);
            activeSupport.Add(hp);
        }
        episode.Configure("Отбей подкрепление у выхода", gate.anchor);
        if (SupportAlive == 0) Finish();
    }

    private void Finish()
    {
        CurrentStep = Step.Complete;
        episode.Complete();
        route.manager?.Notify("Шахта запитана. Лифт после зачистки.", 3f);
    }
}
