using System.Collections;
using UnityEngine;

/// <summary>
/// Огнестрел врага: hitscan-выстрел с разбросом по вызову Shoot() (событие анимации через EnemyStateManager).
/// Лазер показывает направление последнего выстрела. Перед выстрелом лазер вспыхивает и смотрит туда,
/// куда полетит пуля, — у игрока есть доля секунды, чтобы уйти с линии огня.
/// </summary>
public class EnemyGun : MonoBehaviour
{
    [Header("Подвижные части")]
    [SerializeField] private Transform movablePart;
    [SerializeField] private float recoilDistance = 0.2f;
    [SerializeField] private float recoilDuration = 0.1f;

    [Header("Настройки стрельбы")]
    public float damage;
    public float range = 100f;
    public float FloorSpreadMultiplier { get; set; } = 1f;

    [Header("Разброс выстрелов")]
    [SerializeField] private float spreadAngle = 5f; // градусы

    [Header("Настройки лазера")]
    public bool laserEnabled = true;
    public LineRenderer laserLine;

    [Header("Muzzle Flash")]
    public ParticleSystem muzzleFlash;
    public Light muzzleLight;
    public float lightDuration;

    [Header("XR")]
    public Transform firePoint;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip shotSound;

    [Header("Декали")]
    [SerializeField] private GameObject hitEffectPrefabDust;
    [SerializeField] private GameObject hitEffectPrefabSparks;
    [SerializeField] private float hitEffectLifetime = 2f;
    [SerializeField] private float effectOffset = 0.01f;

    [Header("Предупреждение перед выстрелом")]
    [Tooltip("Сколько секунд лазер горит перед выстрелом. 0 — стрелять сразу")]
    [SerializeField] private float telegraphTime = 0.35f;
    [SerializeField] private Color telegraphColor = new(1f, 0.15f, 0.1f, 1f);
    [SerializeField] private float telegraphWidthMultiplier = 2.5f;

    [Header("Прицеливание снайпера")]
    [Tooltip("Сколько секунд лазер следит за игроком перед выстрелом. 0 — обычное предупреждение без слежения")]
    [SerializeField] private float trackTime = 0f;
    [Tooltip("Сколько секунд лазер замирает перед выстрелом после слежения")]
    [SerializeField] private float lockTime = 0.3f;
    [Tooltip("Пауза между выстрелами («перезарядка»)")]
    [SerializeField] private float shotCooldown = 0f;
    [Tooltip("Сколько секунд можно не видеть игрока, прежде чем прицеливание сорвётся")]
    [SerializeField] private float lostSightGrace = 0.3f;
    [SerializeField] private Color lockColor = new(1f, 1f, 0.85f, 1f);
    [SerializeField] private float lockWidthMultiplier = 4f;

    [Header("Трофей")]
    [Tooltip("Версия этого оружия для игрока: выпадает из убитого врага. Пусто — ничего не выпадает")]
    [SerializeField] private GameObject pickupPrefab;
    [Tooltip("Какая доля магазина остаётся в выпавшем оружии (случайно в пределах)")]
    [SerializeField] private Vector2 dropAmmoFraction = new(0.3f, 0.8f);
    [Tooltip("Сколько выстрелов остаётся в выпавшем лазерном оружии")]
    [SerializeField] private int laserDropShots = 20;

    [Header("Encounter cadence")]
    [SerializeField] private EnemyRangedRole encounterRole;
    public EnemyRangedRole Role => encounterRole == EnemyRangedRole.Generic && trackTime > 0f
        ? EnemyRangedRole.Sniper : encounterRole;
    public bool IsRifle => Role == EnemyRangedRole.Rifle;
    internal bool IsActionActive => isTelegraphing;
    private Vector3? fixedWarningPoint;
    internal bool TryGetFixedWarningPoint(out Vector3 point)
    {
        point = fixedWarningPoint.GetValueOrDefault();
        return isTelegraphing && fixedWarningPoint.HasValue;
    }

    private Coroutine action;
    internal int WarningTargetId => ownerState != null && ownerState.player != null
        ? ownerState.player.gameObject.GetInstanceID() : 0;
    internal bool CanWaitForCue => MayAct(checkSight: false);
    private (int Scene, int Target) cueLease = (EnemyRangedCadence.NoLease, 0);
    private bool dropped;
    private Vector3 lastShotLocalDirection = Vector3.forward; // в координатах firePoint: лазер поворачивается вместе со стволом
    private bool isTelegraphing;
    private EnemyHealth owner;
    private EnemyStateManager ownerState;
    private Color laserStartColor, laserEndColor;
    private float laserWidth = 1f;
    private float nextShotTime;

    private void Awake()
    {
        owner = GetComponentInParent<EnemyHealth>();
        ownerState = GetComponentInParent<EnemyStateManager>();
        if (laserLine != null)
        {
            laserStartColor = laserLine.startColor;
            laserEndColor = laserLine.endColor;
            laserWidth = laserLine.widthMultiplier;
        }
    }


    /// <summary>Existing animation event. A denied/aborted cue never creates a deferred or hidden attack.</summary>
    public void Shoot()
    {
        if (isTelegraphing || Time.time < nextShotTime || !MayAct(checkSight: true)) return;

        EnemyRangedRole role = Role;
        bool tracked = trackTime > 0f;
        float cue = role switch
        {
            EnemyRangedRole.Pistol => Mathf.Clamp(telegraphTime, .35f, .52f),
            EnemyRangedRole.Rifle => Mathf.Clamp(telegraphTime, .27f, .42f),
            _ => Mathf.Max(0f, telegraphTime)
        };

        // Snapshot the target at the warning; stepping out of the warned line still dodges the shot.
        bool fixedWarning = !tracked && (role is EnemyRangedRole.Pistol or EnemyRangedRole.Rifle) &&
            ownerState != null && ownerState.playerHead != null;
        Vector3 heading = firePoint.forward;
        if (fixedWarning)
        {
            Vector3 offset = ownerState.playerHead.position - Vector3.up * .30f - firePoint.position;
            if (offset.sqrMagnitude > .0001f) heading = offset.normalized;
        }
        Vector3 worldDirection = GetSpreadDirection(heading, spreadAngle * FloorSpreadMultiplier);
        Vector3 localDirection = firePoint.InverseTransformDirection(worldDirection);
        if (!tracked && cue <= 0f) { Fire(localDirection); return; }

        float window = tracked ? trackTime + Mathf.Max(0f, lockTime) : cue;
        if (role != EnemyRangedRole.Generic && !EnemyRangedCadence.TryBegin(this, window, out cueLease))
        {
            nextShotTime = Time.time + .11f + Mathf.Abs(GetInstanceID() % 7) * .026f;
            return;
        }

        if (ownerState != null && ownerState.player != null && ownerState.DistanceToPlayer() <= 12f)
            PlayerHealth.Current?.TryTriggerKerenzikov();

        isTelegraphing = true;
        lastShotLocalDirection = localDirection;
        SetLaserTelegraph(true);
        fixedWarningPoint = fixedWarning ? firePoint.position + worldDirection *
            Vector3.Distance(ownerState.playerHead.position, firePoint.position) : (Vector3?)null;
        action = StartCoroutine(tracked ? TrackAndFire() : TelegraphAndFire(localDirection, cue));
    }

    private bool MayAct(bool checkSight)
    {
        if (!isActiveAndEnabled || !firePoint || (owner != null && owner.IsDead)) return false;
        if (ownerState == null) return Role == EnemyRangedRole.Generic;
        if (!ownerState.isActiveAndEnabled || ownerState.IsStunned || PlayerStealth.IsInvisible ||
            !ownerState.TacticalShotAllowed) return false;
        if (ownerState.CurrentState != ownerState.AttackState &&
            (ownerState.tactics == null || !ownerState.tactics.Controls)) return false;
        if (checkSight && !ownerState.CanSeePlayer()) return false;
        return true;
    }

    private IEnumerator TelegraphAndFire(Vector3 localDirection, float duration)
    {
        float expires = Time.time + duration;
        float sightAt = Time.time + .075f;
        while (Time.time < expires)
        {
            bool sight = Time.time >= sightAt;
            if (!MayAct(sight)) { FinishAction(cancelled: true); yield break; }
            if (sight) sightAt = Time.time + .075f;
            yield return null;
        }
        bool valid = MayAct(checkSight: true);
        Vector3 final = fixedWarningPoint.HasValue
            ? firePoint.InverseTransformDirection((fixedWarningPoint.Value - firePoint.position).normalized) : localDirection;
        FinishAction(!valid);
        if (valid) Fire(final);
    }

    private IEnumerator TrackAndFire()
    {
        float lostFor = 0f;
        float trackUntil = Time.time + trackTime;
        while (Time.time < trackUntil)
        {
            if (!MayAct(checkSight: false)) { FinishAction(cancelled: true); yield break; }
            bool seen = MayAct(checkSight: true);
            lostFor = seen ? 0f : lostFor + Time.deltaTime;
            if (lostFor > lostSightGrace) { FinishAction(cancelled: true); yield break; }
            if (seen) AimAtPlayer(); // Never update a visible warning against an unseen location.
            yield return null;
        }

        if (!MayAct(checkSight: true)) { FinishAction(cancelled: true); yield break; }
        // The bright cue now stays in one world-space direction so a player can leave it.
        Vector3 lockedDirection = firePoint.TransformDirection(lastShotLocalDirection);
        SetLaserLock(true);
        if (audioSource != null) audioSource.PlayOneShot(ProceduralSounds.MissileBeep, 1f);
        float lockUntil = Time.time + Mathf.Max(.16f, lockTime);
        while (Time.time < lockUntil)
        {
            if (!MayAct(checkSight: false)) { FinishAction(cancelled: true); yield break; }
            lastShotLocalDirection = firePoint.InverseTransformDirection(lockedDirection);
            yield return null;
        }
        bool valid = MayAct(checkSight: true);
        if (valid) lastShotLocalDirection = firePoint.InverseTransformDirection(lockedDirection);
        FinishAction(!valid);
        if (valid) Fire(lastShotLocalDirection);
    }

    internal void CancelAction()
    {
        if (!isTelegraphing && cueLease.Scene == EnemyRangedCadence.NoLease) return;
        if (action != null) StopCoroutine(action);
        FinishAction(cancelled: true);
    }

    private void FinishAction(bool cancelled)
    {
        isTelegraphing = false;
        fixedWarningPoint = null;
        action = null;
        SetLaserTelegraph(false);
        EnemyRangedCadence.End(this, cueLease);
        cueLease = (EnemyRangedCadence.NoLease, 0);
        float recovery = Role switch
        {
            EnemyRangedRole.Pistol => .86f + Mathf.Abs(GetInstanceID() % 5) * .055f,
            EnemyRangedRole.Rifle => .39f,
            EnemyRangedRole.Sniper => 2.45f,
            _ => 0f
        };
        nextShotTime = Time.time + (cancelled ? (Role == EnemyRangedRole.Sniper ? .82f : .32f)
            : Mathf.Max(shotCooldown, recovery));
    }


    private void AimAtPlayer()
    {
        if (ownerState == null || ownerState.playerHead == null) return;
        Vector3 aimPoint = ownerState.playerHead.position + Vector3.down * 0.3f; // в корпус
        lastShotLocalDirection = firePoint.InverseTransformDirection((aimPoint - firePoint.position).normalized);
    }

    private void SetLaserLock(bool on)
    {
        if (laserLine == null) return;
        laserLine.startColor = on ? lockColor : telegraphColor;
        laserLine.endColor = on ? lockColor : telegraphColor;
        laserLine.widthMultiplier = laserWidth * (on ? lockWidthMultiplier : telegraphWidthMultiplier);
    }

    private void SetLaserTelegraph(bool on)
    {
        if (laserLine != null)
        {
            laserLine.startColor = on ? telegraphColor : laserStartColor;
            laserLine.endColor = on ? telegraphColor : laserEndColor;
            laserLine.widthMultiplier = on ? laserWidth * telegraphWidthMultiplier : laserWidth;
        }
        if (muzzleLight != null && !laserEnabled) muzzleLight.enabled = on; // без лазера предупреждает вспышка света
    }

    private void Fire(Vector3 localDirection)
    {
        if (!isActiveAndEnabled || (ownerState != null && !ownerState.TacticalShotAllowed)) return;
        if (muzzleFlash != null) muzzleFlash.Play();
        if (muzzleLight != null) StartCoroutine(MuzzleLightFlash());
        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
        StartCoroutine(MoveRecoil());
        if (trackTime > 0f && shotCooldown >= .75f) EnemyRadio.VoiceReload(ownerState);

        Vector3 direction = firePoint.TransformDirection(localDirection);
        lastShotLocalDirection = localDirection;

        bool hasHit = Physics.Raycast(firePoint.position, direction, out RaycastHit hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (CyberParry.TryDeflect(firePoint.position, direction, hasHit ? hit.distance : range, damage,
            laserLine != null ? laserLine.sharedMaterial : null)) return;
        Tracer.Spawn(firePoint.position, hasHit ? hit.point : firePoint.position + direction * range, enemy: true,
            laserLine != null ? laserLine.sharedMaterial : null);
        if (!hasHit) return;

        Vector3 pos = hit.point + hit.normal * effectOffset;
        Quaternion rot = Quaternion.LookRotation(hit.normal);
        ObjectPool.Spawn(hitEffectPrefabDust, pos, rot, hitEffectLifetime);
        ObjectPool.Spawn(hitEffectPrefabSparks, pos, rot, hitEffectLifetime);

        if (hit.collider.CompareTag("Player"))
        {
            PlayerHealth player = hit.collider.GetComponentInParent<PlayerHealth>();
            if (player != null) player.TakeDamageFrom(damage, transform.position);
        }
    }

    /// <summary>
    /// Враг убит: на месте его оружия появляется версия для игрока с остатком патронов (магазинов к нему нет,
    /// так что пользоваться можно до конца этажа), а оружие в руке врага прячется.
    /// </summary>
    public void DropForPlayer()
    {
        if (dropped || pickupPrefab == null) return;
        dropped = true;
        CancelAction();
        StopAllCoroutines();

        GameObject drop = Instantiate(pickupPrefab, transform.position, transform.rotation);
        ArcadeModes.TrackArenaDrop(drop);
        if (drop.TryGetComponent(out VRGun gun))
        {
            float ammo = gun.maxAmmo >= VRGun.InfiniteAmmoThreshold
                ? laserDropShots
                : Mathf.Max(1f, Mathf.Round(gun.maxAmmo * Random.Range(dropAmmoFraction.x, dropAmmoFraction.y)));
            gun.SetupAsDrop(ammo);
        }
        if (drop.TryGetComponent(out Rigidbody body) && !body.isKinematic)
        {
            body.AddForce((Random.insideUnitSphere + Vector3.up) * 1.5f, ForceMode.Impulse);
        }

        foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
        if (muzzleLight != null) muzzleLight.enabled = false;
        enabled = false; // лазер больше не обновляем
    }

    private static Vector3 GetSpreadDirection(Vector3 forward, float angle)
    {
        float spreadX = Random.Range(-angle, angle);
        float spreadY = Random.Range(-angle, angle);
        return Quaternion.Euler(spreadY, spreadX, 0) * forward;
    }

    private IEnumerator MuzzleLightFlash()
    {
        muzzleLight.enabled = true;
        yield return new WaitForSeconds(lightDuration);
        muzzleLight.enabled = false;
    }

    private IEnumerator MoveRecoil()
    {
        if (movablePart == null) yield break;

        Vector3 originalLocalPos = movablePart.localPosition;
        Vector3 recoiledLocalPos = originalLocalPos + new Vector3(0f, 0f, -recoilDistance);
        float halfDur = recoilDuration * 0.5f;

        for (float t = 0f; t < halfDur; t += Time.deltaTime)
        {
            movablePart.localPosition = Vector3.Lerp(originalLocalPos, recoiledLocalPos, t / halfDur);
            yield return null;
        }
        for (float t = 0f; t < halfDur; t += Time.deltaTime)
        {
            movablePart.localPosition = Vector3.Lerp(recoiledLocalPos, originalLocalPos, t / halfDur);
            yield return null;
        }
        movablePart.localPosition = originalLocalPos;
    }

    private void OnDisable()
    {
        CancelAction();
        StopAllCoroutines();
        isTelegraphing = false;
        if (laserLine != null) laserLine.enabled = false;
        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    private void LateUpdate()
    {
        if (!laserEnabled || laserLine == null || firePoint == null) return;
        if (Role != EnemyRangedRole.Generic && !isTelegraphing) { laserLine.enabled = false; return; }

        Vector3 lastShotDirection = fixedWarningPoint.HasValue
            ? (fixedWarningPoint.Value - firePoint.position).normalized
            : firePoint.TransformDirection(lastShotLocalDirection);
        Vector3 endPoint = Physics.Raycast(firePoint.position, lastShotDirection, out RaycastHit hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? hit.point
            : firePoint.position + lastShotDirection * range;

        laserLine.enabled = true;
        laserLine.SetPosition(0, firePoint.position);
        laserLine.SetPosition(1, endPoint);
    }
}
