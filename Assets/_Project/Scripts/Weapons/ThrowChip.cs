using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>A reusable fictional signal-disc. World contacts only count once after an actual throw.</summary>
public sealed class ThrowChip : MonoBehaviour
{
    private const float MinimalSpeed = 1.65f;
    private CyberRigTools owner;
    private XRGrabInteractable grab;
    private Rigidbody body;
    private Collider trigger;
    private bool released, armed;
    private Vector3 previous;
    private readonly RaycastHit[] hits = new RaycastHit[12];
    public bool IsHeld => grab != null && grab.isSelected;
    public bool IsDocked { get; private set; }

    public static ThrowChip Create(CyberRigTools owner, Material rim, Material core)
    {
        var o = new GameObject("Кибердиск • рекурсивный импульс");
        o.SetActive(false);
        var trigger = o.AddComponent<SphereCollider>();
        trigger.radius = .062f;
        trigger.isTrigger = true; // never pushes the player capsule or world objects
        var body = o.AddComponent<Rigidbody>();
        body.mass = .22f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeAll;
        var grab = o.AddComponent<XRGrabInteractable>();
        grab.retainTransformParent = false;
        grab.throwOnDetach = true;
        grab.throwVelocityScale = 1.1f;
        grab.useDynamicAttach = true;
        grab.colliders.Add(trigger);
        if (rim != null)
        {
            var edge = CyberToolVisuals.Ring(o.transform, rim, .064f, .012f, 6);
            edge.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var inner = CyberToolVisuals.Ring(o.transform, core != null ? core : rim, .034f, .01f, 6);
            inner.transform.localRotation = Quaternion.Euler(90f, 0f, 30f);
        }
        var chip = o.AddComponent<ThrowChip>();
        chip.owner = owner; chip.grab = grab; chip.body = body; chip.trigger = trigger;
        grab.selectEntered.AddListener(chip.OnTaken);
        grab.selectExited.AddListener(chip.OnReleased);
        o.SetActive(true);
        return chip;
    }

    private void OnTaken(SelectEnterEventArgs args)
    {
        if (owner == null || !owner.CanUse) return;
        IsDocked = false;
        body.constraints = RigidbodyConstraints.None;
        released = armed = false;
        owner.CancelReturn();
        Haptics.Pulse(grab, .22f, .04f);
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (IsHeld || owner == null) return;
        IsDocked = false;
        released = !args.isCanceled && owner.CanUse;
        armed = false;
        owner.ReturnLater(released ? 3.5f : .1f);
    }

    public void Dock(Vector3 position, Quaternion rotation)
    {
        if (IsHeld) return;
        released = armed = false;
        IsDocked = true;
        body.constraints = RigidbodyConstraints.FreezeAll;
        if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        trigger.enabled = true;
        FollowDock(position, rotation);
    }

    public void FollowDock(Vector3 position, Quaternion rotation)
    {
        if (IsDocked && !IsHeld) transform.SetPositionAndRotation(position, rotation);
    }

    public static bool IsThrow(Vector3 velocity) => velocity.sqrMagnitude >= MinimalSpeed * MinimalSpeed;

    private void FixedUpdate()
    {
        if (owner == null || !owner.CanUse || IsHeld || IsDocked) return;
        if (released)
        {
            // XRI applies its smoothed detach velocity in LateUpdate; the next physics step
            // reads the actual toss and discards a gentle release.
            released = false;
            armed = IsThrow(body.linearVelocity);
            previous = body.position;
            if (armed) LevelManager.ReportNonMelee();
            if (!armed)
            {
                body.constraints = RigidbodyConstraints.FreezeAll;
                owner.ReturnLater(.22f);
            }
            return;
        }
        if (!armed) return;
        var position = body.position;
        var step = position - previous;
        float distance = step.magnitude;
        if (distance < .001f) return;
        int n = Physics.SphereCastNonAlloc(previous, .033f, step / distance, hits, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        previous = position;
        float closest = float.PositiveInfinity;
        RaycastHit hit = default;
        for (int i = 0; i < n; ++i)
        {
            var candidate = hits[i];
            if (candidate.distance >= closest || candidate.transform.IsChildOf(owner.transform)) continue;
            closest = candidate.distance;
            hit = candidate;
        }
        if (!hit.collider) return;
        armed = false;
        transform.position = hit.point;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.constraints = RigidbodyConstraints.FreezeAll;
        var target = hit.collider.GetComponentInParent<EnemyHealth>();
        bool head = hit.collider.CompareTag("Head");
        float amount = CyberStrain.ScaleDamage(32f);
        if (target != null && !target.IsDead)
        {
            target.TakeDamage(amount, hit.point, step.normalized, head);
            GameState.RegisterDamage(amount);
        }
        else if (hit.collider.GetComponentInParent<RangeTarget>() is RangeTarget range)
            range.Hit(amount, false, hit.point, false);
        ZeroImpactFx.Pulse(hit.point, hit.normal);
    }
}
