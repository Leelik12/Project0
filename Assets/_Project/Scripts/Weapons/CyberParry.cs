using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Fictional time-slow parry. Only the player's moving, held katana can catch a pulse.</summary>
public sealed class CyberParry : MonoBehaviour
{
    private static CyberParry current;
    private const float MinimumSwing = 1.15f;
    private const float MinimumInterval = .17f;
    private PlayerHealth player;
    private Collider blade;
    private XRGrabInteractable grab;
    private Vector3 previousPoint;
    private float sampleAt, speed, nextParry;
    private bool sampled, active;

    public void Bind(PlayerHealth owner)
    {
        player = owner;
        if (owner.katana == null) return;
        var strike = owner.katana.GetComponentInChildren<MeleeWeaponDamage>(true);
        if (strike != null) blade = strike.GetComponent<Collider>();
        grab = owner.katana.GetComponentInChildren<XRGrabInteractable>(true);
        if (blade == null || grab == null) return;
        current = this;
        GameEvents.SandevistanChanged += SetActive;
    }

    private void SetActive(bool value)
    {
        active = value;
        sampled = false;
        speed = 0f;
    }

    private bool IsUsable()
    {
        if (!active || player == null || player.IsPaused || player.currentHealth <= 0f ||
            blade == null || !blade.enabled || !blade.gameObject.activeInHierarchy ||
            grab == null || !grab.isSelected) return false;
        foreach (var holder in grab.interactorsSelecting)
            if (holder is not XRSocketInteractor && holder.transform.IsChildOf(player.transform)) return true;
        return false;
    }

    private void LateUpdate()
    {
        if (!IsUsable())
        {
            sampled = false;
            speed = 0f;
            return;
        }
        var point = transform.InverseTransformPoint(blade.bounds.center);
        var step = point - previousPoint;
        float dt = Time.unscaledTime - sampleAt;
        speed = sampled && dt >= .001f && dt <= .09f && step.sqrMagnitude < .35f * .35f ?
            transform.TransformVector(step).magnitude / dt : 0f;
        sampleAt = Time.unscaledTime;
        sampled = true;
        previousPoint = point;
    }

    public static bool CanDeflect(bool slowed, bool held, float speed) => slowed && held && speed >= MinimumSwing;

    public static Vector3 RedirectDirection(Vector3 incoming, Vector3 normal)
    {
        return Vector3.Reflect(incoming.normalized, normal.normalized).normalized;
    }

    /// <summary>Called only for hostile visual ray pulses up to their first obstruction.</summary>
    public static bool TryDeflect(Vector3 origin, Vector3 direction, float distance, float damage, Material trail)
    {
        var c = current;
        if (c == null || Time.unscaledTime < c.nextParry || Time.unscaledTime - c.sampleAt > .09f ||
            !CanDeflect(c.active, c.IsUsable(), c.speed) ||
            !c.blade.Raycast(new Ray(origin, direction), out var strike, distance + .004f)) return false;

        c.nextParry = Time.unscaledTime + MinimumInterval;
        var reflected = RedirectDirection(direction, strike.normal);
        var from = strike.point + reflected * .025f;
        bool hit = Physics.Raycast(from, reflected, out var result, 22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Tracer.Spawn(origin, strike.point, true, trail);
        Tracer.Spawn(from, hit ? result.point : from + reflected * 22f, false, trail);
        ZeroImpactFx.Pulse(strike.point, reflected);
        Haptics.Pulse(c.grab, .67f, .09f);

        if (hit && result.collider.TryGetComponent(out ShieldPlate shield))
            shield.Absorb(result.point, damage);
        else if (hit)
        {
            var target = result.collider.GetComponentInParent<EnemyHealth>();
            if (target != null && !target.IsDead)
            {
                float dealt = CyberStrain.ScaleDamage(damage * 1.2f);
                target.TakeDamage(dealt, result.point, reflected, result.collider.CompareTag("Head"));
                GameState.RegisterDamage(dealt);
            }
        }
        return true;
    }

    private void OnDestroy()
    {
        GameEvents.SandevistanChanged -= SetActive;
        if (current == this) current = null;
    }
}
