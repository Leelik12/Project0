using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>One shared sorting court with two approach lanes and an independent overwatch post.</summary>
public sealed class EntrySortingHall : MonoBehaviour
{
    [SerializeField] private GameObject overwatchPrefab;
    [SerializeField] private Transform overwatchPost;
    [SerializeField] private Transform quickApproach;
    [SerializeField] private Transform sideApproach;
    [SerializeField] private GameObject quickGuide;
    [SerializeField] private GameObject sideGuide;
    [SerializeField] private GameObject overwatchBeacon;
    [SerializeField] private XRSimpleInteractable serviceReserve;
    private bool reserveUsed;

    public void ConfigureReserve(XRSimpleInteractable panel)
    {
        if (serviceReserve) serviceReserve.selectEntered.RemoveListener(CollectReserve);
        serviceReserve=panel;
        if (!serviceReserve) return;
        serviceReserve.gameObject.SetActive(false);
        if (isActiveAndEnabled) serviceReserve.selectEntered.AddListener(CollectReserve);
    }

    private void OnEnable()
    {
        if (serviceReserve) serviceReserve.selectEntered.AddListener(CollectReserve);
    }
    private void OnDisable()
    {
        if (serviceReserve) serviceReserve.selectEntered.RemoveListener(CollectReserve);
    }

    private void CollectReserve(SelectEnterEventArgs args)
    {
        var player=PlayerHealth.Current;
        if (reserveUsed || Route!=EntryInspectionAccess.Route.Service || !player || player.IsPaused ||
            player.GetHealthPercent()>=.999f || player.gameObject.scene!=gameObject.scene) return;
        reserveUsed=true;
        player.Heal(18f);
        Haptics.Pulse(serviceReserve,.24f,.08f);
        // Keep the casing mounted and do not unregister from its own XR event callback.
        var text=serviceReserve.GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (text) text.text="FIELD KIT  /  EMPTY";
    }

    private EnemyStateManager lookout;
    private float fullLookoutAngle;
    public bool OverwatchRaised { get; private set; }
    public EnemyHealth Overwatch { get; private set; }
    public bool OverwatchAlive => Overwatch && Overwatch.gameObject.activeInHierarchy && !Overwatch.IsDead;
    public EntryInspectionAccess.Route Route { get; private set; }
    public Transform Approach => Route == EntryInspectionAccess.Route.Service ? sideApproach : quickApproach;
    public Transform OverwatchPost => overwatchPost;

    public void Configure(GameObject prefab, Transform post, Transform quick, Transform side,
        GameObject cyanGuide, GameObject amberGuide, GameObject watchBeacon, Transform isolatorHandle)
    {
        overwatchPrefab = prefab;
        overwatchPost = post;
        quickApproach = quick; sideApproach = side;
        quickGuide = cyanGuide; sideGuide = amberGuide;
        overwatchBeacon = watchBeacon;
        breaker = isolatorHandle;
        if (breaker) closedBreakerAngle = breaker.localRotation;
        SetReadiness(false, false);
    }

    [SerializeField] private Transform breaker;
    [SerializeField] private Quaternion closedBreakerAngle;
    [SerializeField] private float breakerThrowDegrees = -32f;

    public void Arm(EntryInspectionAccess.Route route)
    {
        if (Route != EntryInspectionAccess.Route.None || route == EntryInspectionAccess.Route.None) return;
        Route = route;
        if (breaker && route == EntryInspectionAccess.Route.Service)
                        breaker.localRotation = closedBreakerAngle * Quaternion.Euler(0f,breakerThrowDegrees,0f);
        if (serviceReserve && route==EntryInspectionAccess.Route.Service)
            serviceReserve.gameObject.SetActive(true);
        if (overwatchPrefab && overwatchPost)
        {
            var guard = Instantiate(overwatchPrefab, overwatchPost.position, overwatchPost.rotation, transform);
            guard.name = "EN-07 / shared sorting watch";
            Overwatch = guard.GetComponentInChildren<EnemyHealth>(true);
            lookout = guard.GetComponentInChildren<EnemyStateManager>(true);
            if (lookout)
            {
                fullLookoutAngle = lookout.viewAngle;
                lookout.viewAngle = Mathf.Min(46f,fullLookoutAngle);
            }
        }

        // Spawn the farther guard visibly at its own station before asking the player to enter.
        // No invulnerability, timed spawn or delayed gate: both legitimate angles work immediately.
        SetReadiness(true, OverwatchAlive);
    }

    public void UpdateReadiness(bool encounter, bool laneResponderDown)
    {
        if (encounter && laneResponderDown && OverwatchAlive && !OverwatchRaised)
        {
            // The distant guard was already rendered and vulnerable. Losing the lane guard raises
            // the lookout's normal sight cone; normal LOS, pathing and damage checks still apply.
            OverwatchRaised = true;
            if (lookout) { lookout.viewAngle = fullLookoutAngle; lookout.basicAngle = fullLookoutAngle; }
            if (overwatchBeacon)
            {
                var title=overwatchBeacon.GetComponentInChildren<TMPro.TextMeshPro>(true);
                if (title) title.text="WATCH POST  /  ALERT";
                var lamp=overwatchBeacon.GetComponentInChildren<Light>(true);
                if (lamp) lamp.color=new Color(1f,.19f,.11f);
            }
        }
        SetReadiness(encounter, encounter && OverwatchAlive);
    }

    private void SetReadiness(bool encounter, bool lookout)
    {
        if (quickGuide) quickGuide.SetActive(encounter && Route == EntryInspectionAccess.Route.Inspection);
        if (sideGuide) sideGuide.SetActive(encounter && Route == EntryInspectionAccess.Route.Service);
        if (overwatchBeacon) overwatchBeacon.SetActive(lookout);
    }
}
