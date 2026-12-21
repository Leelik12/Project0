using UnityEngine;

/// <summary>The legacy bat keeps its authored damage and cooldown. Only its owner's timed strike may deal damage.</summary>
public sealed class MeleeEnemyDamager : MonoBehaviour
{
    [SerializeField] private float damageAmount;
    [SerializeField] private float damageCooldown = .5f;
    private float lastHitAt = float.NegativeInfinity;
    private AudioSource warningSource;
    private static AudioClip warning;
    private readonly RaycastHit[] fallbackHits = new RaycastHit[24];
    private EnemyStateManager legacyOwner;
    private ShieldEnemy legacyShield;

    internal float Cooldown => damageCooldown;

    private void OnTriggerEnter(Collider other)
    {
        if (!legacyOwner)
        {
            legacyOwner = GetComponentInParent<EnemyStateManager>();
            legacyShield = legacyOwner ? legacyOwner.GetComponent<ShieldEnemy>() : null;
        }
        if (!legacyOwner || legacyOwner.OwnsCloseCombat || !legacyShield || !legacyShield.AttackWindow || !legacyOwner.player)
            return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player != PlayerHealth.Current) return;
        Vector3 from = legacyOwner.transform.position + Vector3.up * 1.1f;
        Vector3 aim = legacyOwner.playerHead ? legacyOwner.playerHead.position : player.transform.position + Vector3.up;
        if (EnemyCloseRules.InEnvelope(aim - from, legacyOwner.transform.forward,
            Mathf.Min(2.35f, legacyOwner.attackDistance), 48f, 1.15f) &&
            EnemyCloseRules.HasClearLine(from, aim, legacyOwner.transform, player.transform,
                legacyOwner.CloseObstructionMask | LayerMask.GetMask("Default", "Obstacle"), fallbackHits))
            TryStrike(legacyOwner);
    }

    internal bool TryStrike(EnemyStateManager owner)
    {
        if (!isActiveAndEnabled || !owner || !EnemyCloseRules.CanActInScene(owner) || owner.IsStunned ||
            owner.CurrentState != owner.AttackState || damageAmount <= 0f || Time.time < lastHitAt + damageCooldown)
            return false;
        PlayerHealth victim = owner.player.GetComponentInParent<PlayerHealth>();
        if (victim == null) victim = PlayerHealth.Current;
        if (victim == null || victim.currentHealth <= 0f) return false;

        lastHitAt = Time.time; // Set before listeners, which can mutate or destroy the attacker.
        victim.TakeDamageFrom(damageAmount, owner.transform.position);
        return true;
    }

    /// <summary>Short, positional in-game cue paired with the visual windup, not an impact sound.</summary>
    internal void PlayWarning()
    {
        if (!warningSource)
        {
            warningSource = gameObject.AddComponent<AudioSource>();
            warningSource.playOnAwake = false;
            warningSource.spatialBlend = 1f;
            warningSource.dopplerLevel = 0f;
            warningSource.maxDistance = 11f;
            warningSource.priority = 91;
            warningSource.rolloffMode = AudioRolloffMode.Linear;
        }
        if (!warning) warning = BuildWarning();
        warningSource.PlayOneShot(warning, .57f);
    }

    private static AudioClip BuildWarning()
    {
        const int rate = 22050;
        float[] data = new float[(int)(rate * .25f)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float body = Mathf.Sin(2f * Mathf.PI * (172f * t + 73f * t * t)) +
                .22f * Mathf.Sin(2f * Mathf.PI * 365f * t);
            float cloth = Mathf.Sin(2f * Mathf.PI * 775f * t) * Mathf.Sin(2f * Mathf.PI * 634f * t);
            data[i] = (body * .33f + cloth * .14f) * Mathf.Clamp01(t * 85f) * Mathf.Exp(-8f * t);
        }
        var result = AudioClip.Create("Close combat warning", data.Length, 1, rate, false);
        result.SetData(data, 0);
        return result;
    }
}
