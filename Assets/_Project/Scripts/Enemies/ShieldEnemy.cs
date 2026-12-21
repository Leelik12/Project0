using UnityEngine;
using UnityEngine.AI;
using B = RiotGuardCycle.GuardBeat;

/// <summary>A readable shield encounter for the game's riot prefab. No change to ordinary melee NPCs.</summary>
public class ShieldEnemy : MonoBehaviour
{
    [Header("Shield")]
    [SerializeField] private Transform shield;
    [SerializeField, Min(1f)] private float absorbLimit = 150f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField, Range(0f, 1f)] private float pingVolume = .8f;
    [Header("Debris")]
    [SerializeField] private float knockForce = 3f;
    [SerializeField] private float lifetimeAfterBreak = 6f;

    private readonly RiotGuardCycle cycle = new();
    private EnemyHealth health;
    private EnemyStateManager npc;
    private EnemyGun guardWeapon;
    private float commitStarted;
    private bool commitCueRequested;
    private ShieldPlate[] plates;
    private Renderer[] panels;
    private MaterialPropertyBlock block;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private float nextPing, impactFlashUntil, nextSight, lastSight = float.NegativeInfinity;
    private float savedAgentSpeed, savedAcceleration;
    private bool savedAgentRotation, savedAgentStop, controlled, appliedBlock, detached, sight;
    private B lastPose;
    private NavMeshPath guardPath;
    private float nextPath, fallbackUntil, nextProgressSample;
    private Vector3 progressAt;
    private float sightDistance;
    private int poseHash;
    private int colorHash;
    private int emissionHash;
    private bool poseSupported, poseChecked;

    public bool IsBroken => cycle.Beat == B.Shattered;
    public float Absorbed => cycle.Absorbed;
    public bool AttackWindow => cycle.Beat == B.Commit || IsBroken;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        npc = GetComponent<EnemyStateManager>();
        poseHash = Animator.StringToHash("CombatPose");
        colorHash = Shader.PropertyToID("_BaseColor");
        emissionHash = Shader.PropertyToID("_EmissionColor");
        guardWeapon = GetComponentInChildren<EnemyGun>(true);
        if (shield == null) { cycle.Shatter(); return; }
        restPosition = shield.localPosition;
        restRotation = shield.localRotation;
        plates = shield.GetComponentsInChildren<ShieldPlate>(true);
        panels = shield.GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
        appliedBlock = true;
        if (audioSource == null)
        {
            audioSource = shield.gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.maxDistance = 25f;
        }
    }

    private void OnEnable() => GameEvents.EnemyKilled += OnEnemyKilled;
    private void OnDisable()
    {
        GameEvents.EnemyKilled -= OnEnemyKilled;
        Release();
        cycle.ClearTransient();
        if (!detached && shield != null)
        {
            shield.localPosition = restPosition;
            shield.localRotation = restRotation;
            SetBlock(cycle.CanBlock);
            ClearTint();
        }
    }

    public bool TryControl(EnemyStateManager owner)
    {
        npc = owner;
        var agent = npc.agent;
        bool combat = npc.CurrentState == npc.AgroState || npc.CurrentState == npc.AttackState;
        if (!isActiveAndEnabled || IsBroken || !combat || npc.IsStunned ||
            npc.player == null || PlayerStealth.IsInvisible || agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            Release();
            cycle.ClearTransient();
            SetBlock(cycle.CanBlock);
            return false;
        }

        float now = Time.time;
        if (now < fallbackUntil) return false;
        Vector3 flat = Vector3.ProjectOnPlane(npc.player.position - transform.position, Vector3.up);
        sightDistance = flat.magnitude;
        float reach = Mathf.Max(.7f, npc.attackDistance);
        bool levelWithPlayer = Mathf.Abs(npc.player.position.y - transform.position.y) <= 1.15f;
        if (now >= nextSight)
        {
            nextSight = now + .115f;
            sight = npc.CanSeePlayer();
            if (sight)
            {
                lastSight = now;
                npc.isTakeDamage = false;
                npc.isAgroFromInfection = false;
            }
        }

        B before = cycle.Beat;
        // Handle a brief missed sight ray without rotating or charging toward an unseen avatar.
        if (before == B.Overload) cycle.Advance(now, false);
        else
        {
            if (!sight && now - lastSight > .26f && before == B.Ready)
            { Release(); return false; }
            bool canCommit = before == B.Windup && now >= cycle.EndsAt && levelWithPlayer && sight && sightDistance <= reach * 1.13f
                && npc.CanSeePlayer(); // refresh LOS at the moment of committing the animation
            if (before == B.Windup || before == B.Commit || before == B.Recovery)
                cycle.Advance(now, before == B.Windup && now < cycle.EndsAt
                    ? now - lastSight < .23f && sightDistance <= reach * 1.3f : canCommit);
            if (cycle.Beat == B.Ready && levelWithPlayer && sight && sightDistance <= reach * .96f)
                cycle.StartWindup(now);
        }

        if (!controlled)
        {
            controlled = true;
            savedAgentSpeed = agent.speed;
            savedAcceleration = agent.acceleration;
            savedAgentRotation = agent.updateRotation;
            savedAgentStop = agent.isStopped;
            progressAt = transform.position;
            nextProgressSample = now + .95f;
        }

        if (cycle.Beat == B.Commit)
        {
            if (before != B.Commit)
            {
                commitStarted = now;
                commitCueRequested = false;
            }
            if (npc.CurrentState != npc.AttackState) npc.SwitchState(npc.AttackState);
            agent.isStopped = true;
            agent.updateRotation = false;
            if (sight) Face(flat, 205f);
            ApplyPose(B.Commit);
            if (guardWeapon != null && guardWeapon.IsActionActive) commitCueRequested = true;
            if (!commitCueRequested && guardWeapon != null && sight && levelWithPlayer &&
                now >= commitStarted + .18f && now <= commitStarted + .24f)
            {
                commitCueRequested = true;
                guardWeapon.Shoot(); // The usual cue, LOS, cooldown and scene attack scheduler still apply.
            }
            return true;
        }

        if (npc.CurrentState != npc.AgroState) npc.SwitchState(npc.AgroState);
        if (cycle.Beat == B.Ready)
        {
            ApplyPose(B.Ready);
            if (sight && now >= nextProgressSample)
            {
                bool stalled = (transform.position - progressAt).sqrMagnitude < .0196f && sightDistance > reach * 1.12f;
                nextProgressSample = now + .95f;
                progressAt = transform.position;
                if (stalled)
                {
                    fallbackUntil = now + 1.15f;
                    Release();
                    return false;
                }
            }
            agent.updateRotation = true;
            agent.acceleration = Mathf.Min(12f, Mathf.Max(5f, savedAcceleration));
            agent.speed = Mathf.Max(.9f, npc.walkSpeed * .83f);
            if (now >= nextPath)
            {
                nextPath = now + .23f;
                Vector3 target = npc.player.position - flat.normalized * (reach * .75f);
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                guardPath ??= new NavMeshPath();
                if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 1.35f, filter)
                    || Mathf.Abs(hit.position.y - target.y) > 1.1f
                    || !agent.CalculatePath(hit.position, guardPath) || guardPath.status != NavMeshPathStatus.PathComplete
                    || !agent.SetPath(guardPath))
                {
                    fallbackUntil = now + .90f;
                    Release();
                    return false; // let existing navigation/search handle vertical gaps and unreachable targets
                }
            }
            agent.isStopped = !sight;
        }
        else
        {
            nextProgressSample = now + .95f;
            progressAt = transform.position;
            agent.isStopped = true;
            agent.updateRotation = false;
            if (cycle.Beat == B.Windup && sight) Face(flat, 265f);
            ApplyPose(cycle.Beat);
        }
        return true;
    }

    public void Interrupt()
    {
        cycle.ClearTransient();
        Release();
        SetBlock(cycle.CanBlock && !IsBroken);
    }

    public void Absorb(Vector3 point, float damage)
    {
        if (!isActiveAndEnabled || IsBroken || !cycle.CanBlock || !(damage > 0f) || float.IsInfinity(damage)) return;
        B prev = cycle.Beat;
        cycle.Impact(Time.time, damage, absorbLimit);
        impactFlashUntil = Time.time + .13f;
        if (IsBroken) { Break(true); return; }
        if (prev != cycle.Beat)
        {
            PlayPing(1f, .59f);
            SetBlock(false);
            if (npc != null)
            {
                npc.OnDamageTaken();
                npc.GetComponent<EnemyHitReaction>()?.Flinch(transform.position - point, false);
            }
        }
        else
        {
            if (Time.time >= nextPing) { nextPing = Time.time + .065f; PlayPing(pingVolume, Random.Range(.94f, 1.08f)); }
            if (npc != null && npc.CurrentState != npc.DeathState) npc.OnDamageTaken();
        }
    }

    private void ApplyPose(B beat)
    {
        if (lastPose == beat) return;
        lastPose = beat;
        if (beat == B.Windup) { PlayPing(.43f, 1.35f); npc.controller?.SetHoldIdle(); }
        else if (beat == B.Ready) npc.controller?.SetHoldRun();
        else if (beat != B.Commit) npc.controller?.SetHoldIdle();
        SetAnimatorPose(beat == B.Windup ? 1 : beat == B.Overload ? 2 : 0);
        SetBlock(cycle.CanBlock);
    }

    private void LateUpdate()
    {
        if (IsBroken || shield == null) return;
        if (npc != null && npc.IsStunned)
        {
            if (controlled) Interrupt();
            SetBlock(false);
        }
        else SetBlock(cycle.CanBlock);
        B beat = cycle.Beat;
        bool raised = beat == B.Windup;
        bool lowered = !cycle.CanBlock || (npc != null && npc.IsStunned);
        Vector3 offset = lowered ? new(.14f, -.26f, -.045f) : raised ? new(-.04f, .12f, .075f) : Vector3.zero;
        Quaternion angle = Quaternion.Euler(lowered ? 28f : raised ? -11f : 0f, lowered ? 18f : 0f, lowered ? -19f : 0f);
        float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
        shield.localPosition = Vector3.Lerp(shield.localPosition, restPosition + offset, k);
        shield.localRotation = Quaternion.Slerp(shield.localRotation, restRotation * angle, k);
        if (beat is B.Windup or B.Overload || Time.time < impactFlashUntil)
        {
            Color hue = beat == B.Windup ? new Color(1f, .47f, .075f) : beat == B.Overload
                ? new Color(.83f, .13f, .065f) : new Color(.40f, .83f, .72f);
            foreach (Renderer panel in panels)
            {
                if (panel == null || panel.sharedMaterial == null) continue;
                panel.GetPropertyBlock(block);
                if (panel.sharedMaterial.HasProperty(colorHash))
                    block.SetColor(colorHash, Color.Lerp(panel.sharedMaterial.GetColor(colorHash), hue, .27f));
                if (panel.sharedMaterial.HasProperty(emissionHash)) block.SetColor(emissionHash, hue * .7f);
                panel.SetPropertyBlock(block);
            }
            tinted = true;
        }
        else if (tinted) ClearTint();
    }

    private bool tinted;
    private void ClearTint()
    {
        if (!tinted || panels == null) return;
        foreach (Renderer panel in panels) if (panel != null) panel.SetPropertyBlock(null);
        tinted = false;
    }

    private void SetAnimatorPose(int pose)
    {
        if (npc == null || npc.animator == null) return;
        if (!poseChecked)
        {
            poseChecked = true;
            foreach (var p in npc.animator.parameters)
                if (p.nameHash == poseHash && p.type == AnimatorControllerParameterType.Int)
                { poseSupported = true; break; }
        }
        if (poseSupported) npc.animator.SetInteger(poseHash, pose);
    }

    private void Face(Vector3 flat, float turn)
    {
        if (flat.sqrMagnitude < .01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), turn * Time.deltaTime);
    }

    private void Release()
    {
        if (!controlled) return;
        controlled = false;
        nextPath = 0;
        var agent = npc != null ? npc.agent : null;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.updateRotation = savedAgentRotation;
            if (!npc.IsStunned && npc.CurrentState != npc.DeathState)
            {
                agent.speed = npc.CurrentState == npc.AgroState ? npc.runSpeed : savedAgentSpeed;
                agent.acceleration = savedAcceleration > 20f && npc.CurrentState == npc.AgroState ? 8f : savedAcceleration;
                agent.isStopped = npc.CurrentState == npc.AttackState && savedAgentStop;
                agent.ResetPath();
            }
        }
        SetAnimatorPose(0);
    }

    private void SetBlock(bool enable)
    {
        if (plates == null || detached || appliedBlock == enable) return;
        appliedBlock = enable;
        foreach (ShieldPlate plate in plates) if (plate != null) plate.SetBlocking(enable);
    }

    private void PlayPing(float volume, float pitch)
    {
        if (audioSource == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(ProceduralSounds.ShieldPing, volume);
    }

    private void OnEnemyKilled(EnemyHealth enemy) { if (enemy == health) Break(false); }
    private void Break(bool react)
    {
        if (detached) return;
        detached = true;
        cycle.Shatter();
        Release();
        if (shield == null) return;
        ClearTint();
        if (react) PlayPing(1f, .49f);
        if (plates != null) foreach (ShieldPlate plate in plates)
        {
            if (plate == null) continue;
            plate.SetBlocking(true); // detached debris collides with floor again
            Destroy(plate);           // but can no longer absorb damage on behalf of the enemy
        }
        shield.SetParent(null, true);
        if (!shield.TryGetComponent(out Rigidbody debris)) debris = shield.gameObject.AddComponent<Rigidbody>();
        debris.mass = 6f;
        debris.isKinematic = false;
        debris.useGravity = true;
        debris.AddForce((transform.forward + Vector3.up * .6f) * knockForce, ForceMode.Impulse);
        debris.AddTorque(Random.onUnitSphere * 2f, ForceMode.Impulse);
        Destroy(shield.gameObject, Mathf.Max(0f, lifetimeAfterBreak));
        if (react && npc != null && npc.CurrentState != npc.DeathState) npc.OnDamageTaken();
    }
}
