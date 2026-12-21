using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Урон от удерживаемого игроком виртуального оружия ближнего боя.</summary>
public class MeleeWeaponDamage : MonoBehaviour
{
    [SerializeField] private float damageAmount;
    [SerializeField] private float damageCooldown = .5f;

    private const float MinimumSpeed = .85f;
    private const float SolidSpeed = 4.2f;
    private const float HeavySpeed = 5.5f;
    private const float TrackingJump = .45f;

    private float lastDamageTime = float.NegativeInfinity;
    private XRGrabInteractable grabInteractable;
    private Collider strikeCollider;
    private Vector3 previousPoint, swing;
    private bool sampled;

    private void Awake()
    {
        grabInteractable = GetComponentInParent<XRGrabInteractable>();
        strikeCollider = GetComponent<Collider>();
    }

    private bool PlayerControls(PlayerHealth player)
    {
        if (player == null || player.IsPaused || player.currentHealth <= 0f) return false;
        // Кисть с автоматически надетой катаной и удерживаемый через XRI предмет.
        // Вражеские копии префабов и предметы, лежащие на полу, ничего не наносят.
        if (GetComponentInParent<EnemyHealth>() != null) return false;
        if (player.katana != null && transform.IsChildOf(player.katana.transform)) return true;
        if (grabInteractable == null) return false;
        foreach (var selektor in grabInteractable.interactorsSelecting)
            if (selektor is not XRSocketInteractor) return true;
        return false;
    }

    private void LateUpdate()
    {
        PlayerHealth player = PlayerHealth.Current;
        if (!PlayerControls(player))
        {
            sampled = false;
            swing = Vector3.zero;
            return;
        }

        // Локальное перемещение центра зоны удара: движение стиком и поворот всего рига
        // не должны превращаться в удар даже в неподвижной руке.
        Vector3 point = strikeCollider != null ? strikeCollider.bounds.center : transform.position;
        Vector3 local = player.transform.InverseTransformPoint(point);
        Vector3 step = local - previousPoint;
        float dt = Time.unscaledDeltaTime;
        if (sampled && dt >= .001f && dt <= .10f && step.sqrMagnitude <= TrackingJump * TrackingJump)
            swing = player.transform.TransformVector(step) / dt;
        else
            swing = Vector3.zero;
        sampled = true;
        previousPoint = local;
    }

    public static float DamageScale(float speed)
    {
        if (!(speed > MinimumSpeed)) return 0f;
        return Mathf.Lerp(.12f, 1f, Mathf.InverseLerp(MinimumSpeed, SolidSpeed, speed));
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (Time.time - lastDamageTime < damageCooldown || !PlayerControls(PlayerHealth.Current)) return;
        float speed = swing.magnitude;
        float factor = DamageScale(speed);
        if (factor <= 0f) return;

        if (collision.TryGetComponent(out ShieldPlate shield))
        {
            shield.Absorb(collision.ClosestPoint(transform.position), damageAmount * factor);
            Haptics.Pulse(grabInteractable, .6f, .10f);
            lastDamageTime = Time.time;
            return;
        }

        var enemy = collision.GetComponentInParent<EnemyHealth>();
        if (enemy == null || enemy.IsDead) return;

        float arms = GameState.StrongArms ? GameState.StrongArmsMultiplier : 1f;
        float damage = CyberStrain.ScaleDamage(damageAmount * factor * arms);
        Vector3 point = collision.ClosestPoint(transform.position);
        enemy.TakeDamage(damage, point, swing.normalized, collision.CompareTag("Head"));
        if (!enemy.IsDead && speed >= HeavySpeed && enemy.TryGetComponent(out EnemyStateManager behaviour))
            behaviour.Stun(.45f);
        GameState.RegisterDamage(damage);
        Haptics.Pulse(grabInteractable, Mathf.Lerp(.30f, .82f, factor), .12f);
        lastDamageTime = Time.time;
    }
}
