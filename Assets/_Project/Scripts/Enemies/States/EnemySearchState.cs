
using UnityEngine;
using UnityEngine.AI;

/// <summary>Visit the last observed area, make a brief local scan, then return to the authored patrol.</summary>
public class EnemySearchState : EnemyBaseState
{
    private NavMeshPath candidate;
    private NavMeshPath chosen;
    private bool walking;
    private float deadline;
    private float checkProgressAt;
    private float lastProgressAt;
    private Vector3 previousPosition;
    private Quaternion scanHeading;

    public override void EnterState(EnemyStateManager manager)
    {
        manager.animator.SetBool("isAgro", true);
        manager.animator.SetBool("isAttack", false);
        manager.animator.SetBool("isPatrol", false);
        manager.SetDistance(null); // The base state's per-frame target must not overwrite remembered ground.
        manager.viewAngle = manager.basicAngle;
        walking = false;
        var agent = manager.agent;
        if (Usable(agent))
        {
            agent.ResetPath();
            agent.isStopped = false;
            manager.SetSpeed(manager.runSpeed);
            if (manager.lastKnownPosition.HasValue && TrySetRoute(agent, manager.lastKnownPosition.Value, out float metres))
            {
                walking = true;
                previousPosition = manager.transform.position;
                lastProgressAt = Time.time;
                checkProgressAt = Time.time + .4f;
                deadline = Time.time + Mathf.Clamp(metres / Mathf.Max(.65f, agent.speed) + 2.2f, 3f, 12f);
                manager.controller?.SetHoldRun();
                return;
            }
        }
        BeginScan(manager);
    }

    public override void ExitState(EnemyStateManager manager)
    {
        manager.viewAngle = manager.basicAngle;
        if (Usable(manager.agent)) manager.agent.isStopped = false;
    }

    public override void UpdateState(EnemyStateManager manager)
    {
        if (manager.CanSeePlayer())
        {
            manager.SwitchState(manager.AgroState);
            return;
        }

        float now = Time.time;
        if (walking)
        {
            var agent = manager.agent;
            if (!Usable(agent) || now >= deadline || (!agent.pathPending &&
                (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete ||
                    agent.remainingDistance <= Mathf.Max(.28f, agent.stoppingDistance + .08f))))
            {
                BeginScan(manager);
                return;
            }

            if (now >= checkProgressAt)
            {
                checkProgressAt = now + .4f;
                var position = manager.transform.position;
                if ((position - previousPosition).sqrMagnitude >= .04f)
                {
                    lastProgressAt = now;
                    previousPosition = position;
                }
                else if (now - lastProgressAt > 1.25f) BeginScan(manager);
            }
            return;
        }

        if (now >= deadline)
        {
            manager.lastKnownPosition = null;
            manager.isAgroFromInfection = false;
            manager.isTakeDamage = false;
            manager.SwitchState(manager.patrolPoints != null && manager.patrolPoints.Length > 0
                ? manager.PatrolState : manager.IdleState);
            return;
        }

        float scan01 = 1f - (deadline - now) / ScanDuration;
        float angle = Mathf.Sin(scan01 * Mathf.PI * 2f) * 55f;
        manager.transform.rotation = Quaternion.RotateTowards(manager.transform.rotation,
            scanHeading * Quaternion.AngleAxis(angle, Vector3.up), 190f * Time.deltaTime);
    }

    private const float ScanDuration = 1.65f;
    private void BeginScan(EnemyStateManager manager)
    {
        walking = false;
        deadline = Time.time + ScanDuration;
        scanHeading = manager.transform.rotation;
        var agent = manager.agent;
        if (Usable(agent))
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        manager.animator.SetBool("isAgro", false);
        manager.controller?.SetHoldIdle();
    }

    private static bool Usable(NavMeshAgent agent) => agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;

    private bool TrySetRoute(NavMeshAgent agent, Vector3 seen, out float length)
    {
        // Native NavMesh objects must be created on the main thread, not in a MonoBehaviour's state initializers.
        candidate ??= new NavMeshPath();
        chosen ??= new NavMeshPath();
        length = 0f;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        float best = float.PositiveInfinity;
        Vector3 bestPoint = default;
        // LastSeen can be on the ground (close roles) or originate at an XR head.
        // Prefer the nearest *reachable* projected point; no chase along a partial path or across floors.
        for (int i = 0; i < 4; i++)
        {
            float down = i % 2 == 0 ? 0f : 1.45f;
            float radius = i < 2 ? .82f : 1.8f;
            if (!NavMesh.SamplePosition(seen - Vector3.up * down, out var hit, radius, filter) ||
                !agent.CalculatePath(hit.position, candidate) || candidate.status != NavMeshPathStatus.PathComplete) continue;
            var corners = candidate.corners;
            float metres = 0f;
            for (int j = 1; j < corners.Length; j++) metres += Vector3.Distance(corners[j - 1], corners[j]);
            float score = (seen - hit.position).sqrMagnitude + metres * .055f;
            if (score >= best) continue;
            best = score;
            bestPoint = hit.position;
            length = metres;
        }
        return !float.IsPositiveInfinity(best) && agent.CalculatePath(bestPoint, chosen) &&
            chosen.status == NavMeshPathStatus.PathComplete && agent.SetPath(chosen);
    }
}
