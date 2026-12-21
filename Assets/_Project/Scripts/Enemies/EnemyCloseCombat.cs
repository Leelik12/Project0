using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum EnemyClosePhase { Pursuit, Windup, Strike, Recovery }

/// <summary>Game-space geometry used by close enemy actions. World Y is vertical; XR head positions are not NavMesh feet.</summary>
public static class EnemyCloseRules
{
    public static bool InEnvelope(Vector3 delta, Vector3 heading, float reach, float halfAngle, float maxHeight)
    {
        if (reach <= 0f || Mathf.Abs(delta.y) > maxHeight) return false;
        delta.y = 0f;
        heading.y = 0f;
        if (delta.sqrMagnitude > reach * reach) return false;
        if (delta.sqrMagnitude < .0001f) return true;
        if (heading.sqrMagnitude < .0001f) return false;
        return Vector3.Dot(delta.normalized, heading.normalized) >= Mathf.Cos(halfAngle * Mathf.Deg2Rad);
    }

    /// <summary>Reject cover on the entire segment, not just at a weapon or after its animation has crossed the wall.</summary>
    public static bool HasClearLine(Vector3 from, Vector3 to, Transform caster, Transform target, int mask, RaycastHit[] hits)
    {
        var offset = to - from;
        float length = offset.magnitude;
        if (length <= .001f) return true;
        var count = Physics.RaycastNonAlloc(from, offset / length, hits, length,
            mask != 0 ? mask : Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count >= hits.Length) return false; // NonAlloc results need not contain the nearest obstruction when saturated.
        for (int i = 0; i < count; i++)
        {
            Transform h = hits[i].collider.transform;
            if (caster && h.IsChildOf(caster)) continue;
            if (target && h.IsChildOf(target)) continue;
            var corpse = h.GetComponentInParent<EnemyHealth>();
            if (corpse != null && corpse.IsDead) continue;
            return false;
        }
        return true;
    }

    public static bool CombatScene(int buildIndex)
    {
#if UNITY_EDITOR
        // Unity gives unlisted editor scenes the index immediately above the configured build list.
        // Keep authored maps (especially the menu and hub) subject to the live campaign policy.
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings) return true;
#endif
        return CampaignRoute.IsCombatScene(buildIndex);
    }

    internal static bool CanActInScene(EnemyStateManager who)
    {
        if (!who || !who.isActiveAndEnabled || !CombatScene(who.gameObject.scene.buildIndex) ||
            Time.timeScale <= .001f || !who.player) return false;
        PlayerHealth player = PlayerHealth.Current;
        return player == null || (!player.IsPaused && player.currentHealth > 0f);
    }

    // One animation event can never become two hits, and recovery cannot be skipped by an event.
    public static bool IsStrikeWindow(EnemyClosePhase phase, bool spent, float now, float opens, float ends) =>
        phase == EnemyClosePhase.Strike && !spent && now >= opens && now < ends;
}

/// <summary>Only melee and charger enemies opt in. Legacy idle, patrol and search remain authoritative.</summary>
internal sealed class EnemyCloseCombat
{
    private const float ChestHeight = 1.10f;
    private const float MaxVerticalReach = 1.14f;
    private const float SightInterval = .105f;
    private const float RepathInterval = .22f;
    private const float LastSeenGrace = 1.05f;
    private const float AggravationGrace = 1.75f;
    private const float MinimumTell = .38f;
    private const float AnimationFallback = .83f;
    private const float ActiveWindow = .18f;
    private const float MinimumRecovery = .60f;
    private static readonly int PhaseId = Animator.StringToHash("CloseCombatPhase");
    private static readonly int AttackId = Animator.StringToHash("isAttack");
    private static readonly int AggroId = Animator.StringToHash("isAgro");

    private readonly EnemyStateManager npc;
    private readonly KamikazeEnemy charger;
    private readonly MeleeEnemyDamager melee;
    private readonly RaycastHit[] lineHits = new RaycastHit[32];
    private readonly NavMeshPath path = new();
    private readonly int mask;
    private RuntimeAnimatorController phaseController;
    private bool hasPhaseParam;
    private EnemyClosePhase phase;
    private Vector3 lockedHeading;
    private float committedAt, strikeAt, phaseEnds, nextCommit, nextSight, nextPlan;
    private float rememberUntil = float.NegativeInfinity;
    private bool inHunt, visible, spent, ownsNavigation, planSet;
    private Vector3 lastGoal;
    private float stopDistance, acceleration;
    private bool updateRotation;
    private NavMeshAgent suspendedAgent;
    private bool wasStoppedBeforeGate;

    public EnemyCloseCombat(EnemyStateManager npc, KamikazeEnemy charger, MeleeEnemyDamager melee, int mask)
    {
        this.npc = npc;
        this.charger = charger;
        this.melee = melee;
        // Some authored obstacles and furniture use Unity's default or walkable layer rather
        // than the dedicated obstruction layer. Excluding them would permit a through-wall strike.
        int scenery = LayerMask.GetMask("Default", "Obstacle", "Walkable");
        this.mask = mask | scenery;
    }

    private NavMeshAgent Agent => npc.agent;
    private bool OnNavMesh => Agent && Agent.isActiveAndEnabled && Agent.isOnNavMesh;
    private bool Hunting => npc.CurrentState == npc.AgroState || npc.CurrentState == npc.AttackState;
    private Vector3 Chest => npc.transform.position + Vector3.up * ChestHeight;
    private Vector3 Aim => npc.playerHead ? npc.playerHead.position : npc.player.position + Vector3.up * 1.28f;

    public bool Tick(float now)
    {
        if (!EnemyCloseRules.CanActInScene(npc))
        {
            if (charger && charger.IsFuseLit) charger.SuspendFuse(now);
            else if (phase != EnemyClosePhase.Pursuit) Interrupt(now);
            SuspendNavigationForGate();
            return true;
        }

        ResumeNavigationAfterGate();
        if (!Hunting && !(charger && charger.IsFuseLit))
        {
            if (inHunt) LeaveHunt();
            return false;
        }

        if (!inHunt)
        {
            inHunt = true;
            nextSight = nextPlan = now;
            visible = false;
            rememberUntil = float.NegativeInfinity;
            if (npc.isTakeDamage || npc.isAgroFromInfection)
            {
                rememberUntil = now + AggravationGrace;
                npc.lastKnownPosition ??= PlayerFeet();
            }
        }

        if (charger && charger.IsFuseLit)
        {
            // Moving away cannot redirect or restart an already committed game fuse.
            StopForAction();
            charger.AdvanceCommittedFuse(now);
            return true;
        }

        if (phase == EnemyClosePhase.Windup)
        {
            if (now - committedAt < MinimumTell) return true;
            Animator a = npc.animator;
            bool tweenReady = a && a.isActiveAndEnabled && a.runtimeAnimatorController &&
                a.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack") &&
                a.GetCurrentAnimatorStateInfo(0).normalizedTime >= .34f;
            if (!tweenReady && now - committedAt < AnimationFallback) return true;
            strikeAt = now;
            phaseEnds = now + ActiveWindow;
            SetPhase(EnemyClosePhase.Strike);
        }

        if (phase == EnemyClosePhase.Strike)
        {
            if (EnemyCloseRules.IsStrikeWindow(phase, spent, now, strikeAt, phaseEnds) && melee &&
                CanCommit(Aim, lockedHeading, Mathf.Max(.65f, npc.attackDistance) + .13f, 42f))
                spent = melee.TryStrike(npc);
            if (now < phaseEnds) return true;
            BeginRecovery(now);
            return true;
        }

        if (phase == EnemyClosePhase.Recovery)
        {
            if (now < phaseEnds) { StopForAction(); return true; }
            SetPhase(EnemyClosePhase.Pursuit);
            if (npc.CurrentState == npc.AttackState) SwitchToAgro();
            nextSight = nextPlan = now;
        }

        if (now >= nextSight)
        {
            nextSight = now + SightInterval;
            // Do not repeatedly widen the shared FOV. A close-facing opponent can start an attack only
            // after its separate spatial gate below, and a lost player is never followed behind cover.
            visible = npc.CanSeePlayer();
            if (visible)
            {
                rememberUntil = now + LastSeenGrace;
                npc.lastKnownPosition = PlayerFeet();
                npc.isTakeDamage = npc.isAgroFromInfection = false;
            }
        }

        float reach = charger ? charger.CommitDistance : Mathf.Max(.65f, npc.attackDistance);
        if (now >= nextCommit && !PlayerStealth.IsInvisible &&
            CanCommit(Aim, npc.transform.forward, reach, charger ? 62f : 33f))
        {
            if (charger)
            {
                if (charger.TryCommit(now))
                {
                    StopForAction();
                    SetPhase(EnemyClosePhase.Windup);
                    if (npc.animator) npc.animator.SetBool(AggroId, false);
                    return true;
                }
            }
            else if (melee && melee.isActiveAndEnabled)
            {
                BeginStrike(now);
                return true;
            }
        }

        if (!visible && now > rememberUntil)
        {
            bool remembered = npc.lastKnownPosition.HasValue;
            LeaveHunt();
            npc.isTakeDamage = npc.isAgroFromInfection = false;
            if (remembered) npc.SwitchState(npc.SearchState);
            else npc.SwitchState(npc.IdleState);
            return true;
        }

        ResumePursuit();
        Vector3 wanted = visible ? PlayerFeet() : npc.lastKnownPosition ?? npc.transform.position;
        if (now >= nextPlan)
        {
            nextPlan = now + RepathInterval;
            Plan(wanted);
        }
        // Face the target when nearly stationary so a valid approach cannot deadlock at the attack cone.
        // On the move the agent follows the NavMesh corners rather than forcibly turning through walls.
        if (visible && (!OnNavMesh || Agent.velocity.sqrMagnitude < .09f))
        {
            Vector3 face = Aim - Chest;
            face.y = 0f;
            if (face.sqrMagnitude > .005f)
                npc.transform.rotation = Quaternion.RotateTowards(npc.transform.rotation, Quaternion.LookRotation(face),
                    360f * Time.deltaTime);
        }
        if (charger) charger.PursuitSignal(now, Vector3.Distance(Chest, Aim), visible);
        return true;
    }

    private bool CanCommit(Vector3 aim, Vector3 heading, float reach, float halfAngle)
    {
        if (PlayerStealth.IsInvisible || !EnemyCloseRules.InEnvelope(aim - Chest, heading, reach, halfAngle, MaxVerticalReach))
            return false;
        // Room-scale sideways movement uses the live head X/Z, but a different floor is not melee reach.
        if (Mathf.Abs(npc.player.position.y - npc.transform.position.y) > 1.30f) return false;
        return !SmokeVolume.Blocks(Chest, aim) &&
            EnemyCloseRules.HasClearLine(Chest, aim, npc.transform, npc.player, mask, lineHits);
    }

    private Vector3 PlayerFeet()
    {
        Vector3 p = Aim;
        p.y = npc.player.position.y;
        return p;
    }

    private void BeginStrike(float now)
    {
        CaptureNavigation();
        npc.SwitchState(npc.AttackState);
        committedAt = now;
        nextCommit = now + Mathf.Max(1f, melee.Cooldown);
        lockedHeading = npc.transform.forward;
        spent = false;
        StopForAction();
        SetPhase(EnemyClosePhase.Windup);
        melee.PlayWarning();
    }

    private void BeginRecovery(float now)
    {
        phaseEnds = now + MinimumRecovery;
        SetPhase(EnemyClosePhase.Recovery);
        if (npc.animator)
        {
            npc.animator.SetBool(AttackId, false);
            npc.animator.SetBool(AggroId, false);
        }
    }

    private void SetPhase(EnemyClosePhase value)
    {
        phase = value;
        Animator a = npc.animator;
        if (!a || !a.runtimeAnimatorController) return;
        // The studio locomotion controller is installed after the brain is first assembled.
        // Look up optional graph data only after that installation (and after a later override).
        if (phaseController != a.runtimeAnimatorController)
        {
            phaseController = a.runtimeAnimatorController;
            hasPhaseParam = false;
            foreach (var parameter in a.parameters)
                if (parameter.nameHash == PhaseId && parameter.type == AnimatorControllerParameterType.Int)
                {
                    hasPhaseParam = true;
                    break;
                }
        }
        if (hasPhaseParam) a.SetInteger(PhaseId, (int)phase);
    }

    private void SuspendNavigationForGate()
    {
        if (!OnNavMesh) return;
        if (suspendedAgent != Agent)
        {
            suspendedAgent = Agent;
            wasStoppedBeforeGate = Agent.isStopped;
        }
        Agent.isStopped = true;
    }

    private void ResumeNavigationAfterGate()
    {
        if (!suspendedAgent) return;
        if (suspendedAgent == Agent && OnNavMesh && !npc.IsStunned &&
            npc.CurrentState != npc.DeathState && phase == EnemyClosePhase.Pursuit)
            Agent.isStopped = wasStoppedBeforeGate;
        suspendedAgent = null;
    }

    private void CaptureNavigation()
    {
        if (ownsNavigation || !Agent) return;
        stopDistance = Agent.stoppingDistance;
        acceleration = Agent.acceleration;
        updateRotation = Agent.updateRotation;
        ownsNavigation = true;
    }

    private void StopForAction()
    {
        CaptureNavigation();
        if (!OnNavMesh) return;
        Agent.isStopped = true;
        Agent.updateRotation = false;
    }

    private void ResumePursuit()
    {
        CaptureNavigation();
        if (!OnNavMesh) return;
        Agent.isStopped = false;
        Agent.stoppingDistance = Mathf.Min(stopDistance, .24f);
        Agent.updateRotation = updateRotation;
        Agent.acceleration = acceleration;
    }

    private void Plan(Vector3 wanted)
    {
        if (!OnNavMesh || Agent.isOnOffMeshLink) return;
        var filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
        if (!NavMesh.SamplePosition(wanted, out var sample, 1.1f, filter) ||
            Mathf.Abs(sample.position.y - wanted.y) > .85f)
        {
            if (Agent.hasPath) Agent.ResetPath();
            planSet = false;
            return;
        }
        if (planSet && Agent.hasPath && !Agent.isPathStale && (sample.position - lastGoal).sqrMagnitude < .14f * .14f) return;
        if (!Agent.CalculatePath(sample.position, path) || path.status != NavMeshPathStatus.PathComplete ||
            !Agent.SetPath(path))
        {
            if (Agent.hasPath) Agent.ResetPath(); // Incomplete routes are not a line through a floor or wall.
            planSet = false;
            return;
        }
        lastGoal = sample.position;
        planSet = true;
    }

    private void SwitchToAgro()
    {
        npc.SwitchState(npc.AgroState);
        ResumePursuit();
    }

    public void Interrupt(float now)
    {
        if (charger && charger.IsFuseLit)
        {
            charger.SuspendFuse(now); // An already lit fuse resumes with a readable warning instead of snapping.
            return;
        }
        if (phase == EnemyClosePhase.Windup || phase == EnemyClosePhase.Strike)
        {
            spent = true;
            nextCommit = Mathf.Max(nextCommit, now + MinimumRecovery);
            BeginRecovery(now);
        }
    }

    public void LeaveHunt()
    {
        inHunt = spent = visible = planSet = false;
        SetPhase(EnemyClosePhase.Pursuit);
        if (ownsNavigation && Agent)
        {
            if (OnNavMesh) Agent.isStopped = false;
            Agent.stoppingDistance = stopDistance;
            Agent.acceleration = acceleration;
            Agent.updateRotation = updateRotation;
        }
        ownsNavigation = false;
    }

    public void Teardown()
    {
        if (charger) charger.CancelFuseSignal();
        ResumeNavigationAfterGate();
        LeaveHunt();
    }
}
