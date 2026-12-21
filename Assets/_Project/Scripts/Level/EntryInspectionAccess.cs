using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Optional XR beat. Neither panel nor its visual feedback is a level gate.</summary>
[DisallowMultipleComponent]
public sealed class EntryInspectionAccess : MonoBehaviour
{
    public enum Route { None = 0, Inspection = 1, Service = 2 }

    [Serializable]
    public struct DecorativeShutter
    {
        public Transform visual;
        [Tooltip("Travel in the visual's parent space. No physics or NavMesh objects.")]
        public Vector3 localTravel;
        public DecorativeShutter(Transform visual, Vector3 localTravel)
        {
            this.visual = visual;
            this.localTravel = localTravel;
        }
    }

    [SerializeField] private XRSimpleInteractable inspectionPanel;
    [SerializeField] private XRSimpleInteractable servicePanel;
    [SerializeField] private DecorativeShutter[] shutters;
    [SerializeField, Range(0f, 1.5f)] private float shutterSeconds = .42f;

    public Route Selected { get; private set; }
    public event Action<Route> Completed;

    private const float MaxWorldTravel = 3f;
    private readonly List<Motion> moving = new();
    private XRSimpleInteractable listeningInspection;
    private XRSimpleInteractable listeningService;
    private float elapsed;

    private readonly struct Motion
    {
        public readonly Transform Visual;
        public readonly Transform Parent;
        public readonly Vector3 From;
        public readonly Vector3 To;
        public Motion(Transform visual, Vector3 localTravel)
        {
            Visual = visual;
            Parent = visual.parent;
            From = visual.localPosition;
            To = From + localTravel;
        }
    }

    private bool HasBothPanels => inspectionPanel != null &&
        servicePanel != null && inspectionPanel != servicePanel &&
        inspectionPanel.gameObject.scene == gameObject.scene && servicePanel.gameObject.scene == gameObject.scene;

    /// <summary>
    /// Optional authoring hook for programmatic prefab construction. Inspector references also work.
    /// Invalid or after-completion configurations leave the current binding untouched.
    /// </summary>
    public bool Bind(XRSimpleInteractable inspection, XRSimpleInteractable service,
        DecorativeShutter[] decorativeShutters = null, float slideSeconds = .42f)
    {
        if (Selected != Route.None || inspection == null || service == null || inspection == service ||
            inspection.gameObject.scene != gameObject.scene || service.gameObject.scene != gameObject.scene)
            return false;

        Unsubscribe();
        inspectionPanel = inspection;
        servicePanel = service;
        shutters = decorativeShutters?.Clone() as DecorativeShutter[];
        shutterSeconds = float.IsFinite(slideSeconds) ? Mathf.Clamp(slideSeconds, 0f, 1.5f) : .42f;
        Subscribe();
        return true;
    }

    private void OnEnable() => Subscribe();
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (!isActiveAndEnabled || !HasBothPanels || Selected != Route.None || listeningInspection != null)
            return;
        listeningInspection = inspectionPanel;
        listeningService = servicePanel;
        listeningInspection.selectEntered.AddListener(SelectInspection);
        listeningService.selectEntered.AddListener(SelectService);
    }

    private void Unsubscribe()
    {
        if (listeningInspection != null) listeningInspection.selectEntered.RemoveListener(SelectInspection);
        if (listeningService != null) listeningService.selectEntered.RemoveListener(SelectService);
        listeningInspection = null;
        listeningService = null;
    }

    private void SelectInspection(SelectEnterEventArgs _) => TryComplete(Route.Inspection);
    private void SelectService(SelectEnterEventArgs _) => TryComplete(Route.Service);

    /// <summary>Completes once per instance, immediately, even when no visual is linked.</summary>
    public bool TryComplete(Route route)
    {
        if (!isActiveAndEnabled || Selected != Route.None || !HasBothPanels) return false;
        var panel = route == Route.Inspection ? inspectionPanel : route == Route.Service ? servicePanel : null;
        if (panel == null || !panel.isActiveAndEnabled) return false;

        Selected = route;
        Unsubscribe();
        elapsed = 0f;
        PrepareShutters();
        if (!float.IsFinite(shutterSeconds) || shutterSeconds <= 0f) MoveShutters(1f);
        Completed?.Invoke(route);
        return true;
    }

    private void PrepareShutters()
    {
        if (shutters == null) return;
        foreach (var shutter in shutters)
        {
            var t = shutter.visual;
            if (!IsDecorative(t) || !Finite(shutter.localTravel)) continue;

            Vector3 worldDelta = t.parent.TransformVector(shutter.localTravel);
            if (!Finite(worldDelta) || worldDelta.sqrMagnitude < 0.000001f ||
                worldDelta.sqrMagnitude > MaxWorldTravel * MaxWorldTravel ||
                moving.Exists(m => t.IsChildOf(m.Visual) || m.Visual.IsChildOf(t))) continue;

            moving.Add(new Motion(t, shutter.localTravel));
        }
    }

    private bool IsDecorative(Transform t)
    {
        return t != null && t != transform && t.IsChildOf(transform) &&
            (inspectionPanel == null || !inspectionPanel.transform.IsChildOf(t)) &&
            (servicePanel == null || !servicePanel.transform.IsChildOf(t)) &&
            t.GetComponentInChildren<Renderer>(true) != null &&
            t.GetComponentInChildren<Collider>(true) == null &&
            t.GetComponentInChildren<Rigidbody>(true) == null &&
            t.GetComponentInChildren<NavMeshObstacle>(true) == null;
    }

    private static bool Finite(Vector3 v) =>
        float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

    private void LateUpdate()
    {
        if (moving.Count == 0) return;
        elapsed += Time.deltaTime;
        MoveShutters(shutterSeconds > 0f ? Mathf.Clamp01(elapsed / shutterSeconds) : 1f);
    }

    private void MoveShutters(float progress)
    {
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        for (int i = moving.Count - 1; i >= 0; --i)
        {
            var row = moving[i];
            if (row.Visual == null || row.Visual.parent != row.Parent || !IsDecorative(row.Visual))
            {
                moving.RemoveAt(i);
                continue;
            }

            row.Visual.localPosition = Vector3.LerpUnclamped(row.From, row.To, eased);
            if (progress >= 1f) moving.RemoveAt(i);
        }
    }
}
