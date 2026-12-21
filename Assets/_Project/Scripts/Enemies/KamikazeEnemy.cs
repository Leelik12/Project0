using UnityEngine;

/// <summary>Fictional charger NPC. Its shared combat driver owns navigation; this component owns the
/// committed warning, effects and a single occlusion-aware area damage event.</summary>
public class KamikazeEnemy : MonoBehaviour
{
    private const float ChestHeight = 1.1f;
    private const float MinFalloff = .4f;
    private const float MinimumTell = .67f;
    private const float ResumeTell = .27f;
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    [Header("Charger")]
    [SerializeField] private float detonateDistance = 2f;
    [SerializeField] private float fuseTime = .6f;
    [SerializeField] private float radius = 3.5f;
    [SerializeField] private float playerDamage = 60f;
    [SerializeField] private float enemyDamage = 60f;
    [SerializeField, Range(0f, 1f)] private float headshotScale = .5f;

    [Header("Warning")]
    [SerializeField] private float beepSlowInterval = .8f;
    [SerializeField] private float beepFastInterval = .1f;
    [SerializeField] private float beepFullDistance = 15f;
    [SerializeField] private AudioSource beepSource;
    [SerializeField] private GameObject bombVisual;

    private EnemyStateManager state;
    private EnemyHealth health;
    private float fuseEndTime = -1f, pausedRemaining = -1f, nextBeepTime;
    private bool exploded;
    // Not static: damaging another charger synchronously raises its own detonation callbacks.
    // Reentrant explosions cannot overwrite these intermediate physics results.
    private Collider[] overlap;
    private RaycastHit[] lineHits;
    private EnemyHealth[] found;
    private float[] nearest;
    private Renderer lampSurface;
    private int lampSlot = -1;
    private MaterialPropertyBlock lampOriginal, lampWork;
    private bool lampOn, lampChecked;

    public bool IsFuseLit => fuseEndTime >= 0f;
    public bool HasExploded => exploded;
    public float Radius => radius;
    internal float CommitDistance => Mathf.Max(.65f, detonateDistance);
    internal Transform VisualCharge => bombVisual ? bombVisual.transform : null;

    private void Awake()
    {
        state = GetComponent<EnemyStateManager>();
        health = GetComponent<EnemyHealth>();
        if (beepSource != null) return;
        beepSource = gameObject.AddComponent<AudioSource>();
        beepSource.playOnAwake = false;
        beepSource.spatialBlend = 1f;
        beepSource.dopplerLevel = 0f;
        beepSource.maxDistance = 22f;
        beepSource.rolloffMode = AudioRolloffMode.Linear;
    }

    private void OnEnable() => GameEvents.EnemyHit += OnEnemyHit;
    private void OnDisable()
    {
        GameEvents.EnemyHit -= OnEnemyHit;
        CancelFuseSignal();
    }

    private void OnEnemyHit(EnemyHitInfo hit)
    {
        // Preserve the existing headshot reward and death reaction, without triggering gameplay in the hub.
        if (hit.Enemy == health && hit.Killed && !exploded && EnemyCloseRules.CanActInScene(state))
            Explode(hit.Headshot ? headshotScale : 1f);
    }

    // The driver already requires clear line, same height band, reach and facing.
    internal bool TryCommit(float now)
    {
        if (!isActiveAndEnabled || exploded || IsFuseLit || !health || health.IsDead ||
            !EnemyCloseRules.CanActInScene(state) || state.IsStunned) return false;
        fuseEndTime = now + Mathf.Max(MinimumTell, fuseTime);
        pausedRemaining = -1f;
        nextBeepTime = now;
        SetBeacon(.42f);
        PlayBeep(now, 0f, true);
        return true;
    }

    internal void SuspendFuse(float now)
    {
        if (!IsFuseLit || pausedRemaining >= 0f) return;
        pausedRemaining = Mathf.Max(0f, fuseEndTime - now);
        ClearBeacon();
        if (beepSource) beepSource.Stop();
    }

    internal void AdvanceCommittedFuse(float now)
    {
        if (!IsFuseLit || !health || health.IsDead || exploded) return;
        if (!EnemyCloseRules.CanActInScene(state) || state.IsStunned)
        {
            SuspendFuse(now);
            return;
        }

        if (pausedRemaining >= 0f)
        {
            fuseEndTime = now + Mathf.Max(pausedRemaining, ResumeTell);
            pausedRemaining = -1f;
            nextBeepTime = now;
        }
        if (now >= fuseEndTime)
        {
            Explode();
            if (!health.IsDead)
                health.TakeDamage(health.maxHealth * 100f, transform.position + Vector3.up * ChestHeight, Vector3.up, false);
            return;
        }

        float urgency = 1f - Mathf.Clamp01((fuseEndTime - now) / Mathf.Max(MinimumTell, fuseTime));
        SetBeacon(urgency);
        PlayBeep(now, urgency, true);
    }

    internal void PursuitSignal(float now, float distance, bool visible)
    {
        if (!isActiveAndEnabled || exploded || !visible || distance > beepFullDistance) return;
        PlayBeep(now, .65f * (1f - Mathf.Clamp01(distance / Mathf.Max(.1f, beepFullDistance))), false);
    }

    private void PlayBeep(float now, float urgency, bool armed)
    {
        if (!beepSource || now < nextBeepTime) return;
        float slow = armed ? Mathf.Min(.24f, beepSlowInterval) : beepSlowInterval;
        nextBeepTime = now + Mathf.Max(.065f, Mathf.Lerp(slow, beepFastInterval, urgency));
        beepSource.pitch = armed ? Mathf.Lerp(1.19f, 1.68f, urgency) : Mathf.Lerp(.85f, 1.18f, urgency);
        beepSource.PlayOneShot(ProceduralSounds.MissileBeep, armed ? .85f : .52f);
    }

    private void SetBeacon(float urgency)
    {
        if (!bombVisual) return;
        if (!lampChecked)
        {
            lampChecked = true;
            // Use the existing charge's emissive submesh: no extra light, transparent particle or collision.
            foreach (Renderer r in bombVisual.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i] || !mats[i].HasProperty(Emission) || !mats[i].IsKeywordEnabled("_EMISSION")) continue;
                    lampSurface = r;
                    lampSlot = i;
                    lampOriginal = new MaterialPropertyBlock();
                    lampWork = new MaterialPropertyBlock();
                    r.GetPropertyBlock(lampOriginal, i);
                    r.GetPropertyBlock(lampWork, i);
                    break;
                }
                if (lampSurface) break;
            }
        }
        if (!lampSurface) return;
        lampOn = true;
        lampWork.SetColor(Emission, new Color(1f, .22f, .028f) * Mathf.Lerp(1.6f, 4.3f, urgency));
        lampSurface.SetPropertyBlock(lampWork, lampSlot);
    }

    private void ClearBeacon()
    {
        if (lampOn && lampSurface) lampSurface.SetPropertyBlock(lampOriginal, lampSlot);
        lampOn = false;
    }

    internal void CancelFuseSignal()
    {
        fuseEndTime = pausedRemaining = -1f;
        ClearBeacon();
        if (beepSource) beepSource.Stop();
    }

    public void Explode(float scale = 1f)
    {
        if (exploded || !EnemyCloseRules.CanActInScene(state)) return;
        exploded = true;
        CancelFuseSignal();

        Vector3 center = transform.position + Vector3.up * ChestHeight;
        scale = Mathf.Clamp01(scale);
        float blastRadius = radius * scale;
        if (bombVisual) bombVisual.SetActive(false);
        if (blastRadius <= .001f) return;
        ExplosionFlash.Spawn(center, blastRadius);
        AudioSource.PlayClipAtPoint(ProceduralSounds.Explosion, center, 1f);
        DamagePlayer(center, blastRadius, playerDamage * scale);
        DamageEnemies(center, blastRadius, enemyDamage * scale);
    }

    private void DamagePlayer(Vector3 center, float blastRadius, float damage)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (!player || !state || !state.player) return;
        Vector3 aim = state.playerHead ? state.playerHead.position : state.player.position + Vector3.up * 1.1f;
        float distance = Vector3.Distance(center, aim);
        lineHits ??= new RaycastHit[48];
        if (distance > blastRadius || !EnemyCloseRules.HasClearLine(
            center, aim, transform, player.transform, Physics.DefaultRaycastLayers, lineHits)) return;
        player.TakeDamageFrom(damage * Falloff(distance, blastRadius), transform.position);
    }

    private void DamageEnemies(Vector3 center, float blastRadius, float damage)
    {
        overlap ??= new Collider[192];
        found ??= new EnemyHealth[overlap.Length];
        nearest ??= new float[overlap.Length];
        lineHits ??= new RaycastHit[48];
        int count = Physics.OverlapSphereNonAlloc(center, blastRadius, overlap,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        int targetCount = 0;
        for (int i = 0; i < count; i++)
        {
            var c = overlap[i];
            EnemyHealth enemy = c.GetComponentInParent<EnemyHealth>();
            if (!enemy || enemy == health || enemy.IsDead || enemy.currentHealth <= 0f ||
                !EnemyCloseRules.HasClearLine(center, c.bounds.center, transform, enemy.transform, Physics.DefaultRaycastLayers, lineHits))
                continue;
            float distance = Vector3.Distance(center, c.ClosestPoint(center));
            if (distance > blastRadius) continue;
            int k = 0;
            while (k < targetCount && found[k] != enemy) k++;
            if (k == targetCount)
            {
                found[k] = enemy;
                nearest[k] = distance;
                targetCount++;
            }
            else nearest[k] = Mathf.Min(nearest[k], distance);
        }

        // All visibility/nearest shape decisions are made before any of the game callbacks fire.
        for (int i = 0; i < targetCount; i++)
        {
            EnemyHealth enemy = found[i];
            found[i] = null;
            if (!enemy || enemy.IsDead || enemy.currentHealth <= 0f) continue;
            Vector3 direction = (enemy.transform.position - center).normalized;
            enemy.TakeDamage(damage * Falloff(nearest[i], blastRadius), center, direction, false);
        }
        System.Array.Clear(overlap, 0, count);
    }

    private static float Falloff(float distance, float blastRadius) =>
        Mathf.Lerp(1f, MinFalloff, Mathf.Clamp01(distance / Mathf.Max(.01f, blastRadius)));
}
