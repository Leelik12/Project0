using UnityEngine;
using UnityEngine.AI;

public sealed class EnemyTactics
{
    private enum Beat { None, ToCover, WaitCover, ToPeek, Show, ReturnCover, SideRoute, Windup }
    private readonly EnemyStateManager npc;
    private readonly EnemyGun gun;
    private readonly LayerMask mask;
    private readonly NavMeshPath path = new();
    private readonly System.Predicate<Vector3> reserved;
    private CoverPairFinder.PositionPair pair;
    private static int queryFrame = -1;
    private float baseAcceleration, baseSpeed, moveStarted, showStarted;
    private float nextCheck, nextSight, until, lastSeen = -100f, nextCharge, stayStart = -1f;
    private bool visible, sawRangedAction;
    private Vector3 seen, routeSightAt, chargeGoal, lastCover, moveGoal;
    private bool hadCover;
    private Beat beat;
    private int coverVisits;
    private EnemyTactics partner, sidePartner;

    public bool Controls => beat != Beat.None;
    public bool ShotAllowed => beat == Beat.None || (beat == Beat.Show && Available && At(pair.Peek) && VisibleFromGun());
    public bool HoldingAttention => beat is Beat.ToCover or Beat.WaitCover or Beat.ToPeek or Beat.Show or Beat.ReturnCover;
    private bool Available => npc.agent != null && npc.agent.isActiveAndEnabled && npc.agent.isOnNavMesh;

    public EnemyTactics(EnemyStateManager npc, EnemyGun gun, LayerMask mask)
    {
        this.npc = npc; this.gun = gun; this.mask = mask;
        reserved = IsReserved;
        nextCheck = Time.time + .4f + Mathf.Abs(npc.GetInstanceID() % 9) * .11f;
    }

    public bool Tick()
    {
        if (!gun.isActiveAndEnabled || !Available || npc.playerHead == null || npc.player == null ||
            PlayerStealth.IsInvisible || (npc.CurrentState != npc.AttackState && npc.CurrentState != npc.AgroState &&
            npc.CurrentState != npc.SearchState))
        {
            if (Controls) Release(restoreBase: Available && npc.CurrentState != npc.DeathState && !npc.IsStunned);
            return false;
        }

        float now = Time.time;
        Vector3 actual = npc.playerHead.position;
        if (now >= nextSight)
        {
            nextSight = now + .23f + Mathf.Abs(npc.GetInstanceID() % 5) * .014f;
            visible = npc.CanSeePlayer();
            if (visible)
            {
                if (stayStart < 0 || lastSeen + 1f < now || (seen - actual).sqrMagnitude > 1.3f)
                { stayStart = now; seen = actual; }
                lastSeen = now;
            }
        }

        if (Controls)
        {
            bool moving = beat is Beat.ToCover or Beat.ToPeek or Beat.SideRoute or Beat.ReturnCover;
            if (moving && (now > until || (now - moveStarted > .22f && !npc.agent.pathPending
                    && !At(moveGoal) && (!npc.agent.hasPath || npc.agent.pathStatus != NavMeshPathStatus.PathComplete))))
            { Release(); return false; }
            // An action's visual warning is allowed to finish; never fire through the obscured route.
            if (beat != Beat.Windup && (now - lastSeen > 7f || (seen - routeSightAt).sqrMagnitude > 16f))
            { Release(); return false; }
            switch (beat)
            {
                case Beat.ToCover:
                case Beat.ReturnCover:
                    if (At(pair.Cover))
                    {
                        Stop(false);
                        beat = Beat.WaitCover;
                        until = now + (gun.IsRifle && coverVisits == 1 ? 1.02f : .63f);
                    }
                    break;
                case Beat.WaitCover:
                    // Retest the actual choice from the claimed point; a closed door can invalidate it.
                    if (now >= until &&
                        (!CoverPairFinder.Clear(pair.Peek + Vector3.up * 1.65f, seen, mask)
                         || !Move(pair.Peek, Beat.ToPeek, now + 2.6f)))
                    { Release(); return false; }
                    break;
                case Beat.ToPeek:
                    if (At(pair.Peek))
                    {
                        Stop(true);
                        beat = Beat.Show;
                        showStarted = now;
                        sawRangedAction = false;
                        until = now + (gun.IsRifle ? 1.85f : gun.Role == EnemyRangedRole.Sniper ? 2.65f : 1.42f);
                        ++coverVisits;
                    }
                    break;
                case Beat.Show:
                    if (visible) Face(seen);
                    if (gun.IsActionActive) sawRangedAction = true;
                    if ((sawRangedAction && !gun.IsActionActive && now - showStarted > .45f) ||
                        (now >= until && !gun.IsActionActive) || now >= until + 2.15f)
                    {
                        if (gun.IsRifle && coverVisits < 2 && now - lastSeen <= 2.25f &&
                            Move(pair.Cover, Beat.ReturnCover, now + 2.5f)) return true;
                        lastCover = pair.Cover; hadCover = true; Release(); return false;
                    }
                    // If the target ducks away, holding pose briefly lets the visible tell cancel cleanly.
                    if (!gun.IsActionActive && now - showStarted > .28f && !VisibleFromGun() && now - lastSeen > .85f)
                    {
                        if (gun.IsRifle && coverVisits < 2 && Move(pair.Cover, Beat.ReturnCover, now + 2.5f)) return true;
                        lastCover = pair.Cover; hadCover = true; Release(); return false;
                    }
                    break;
                case Beat.SideRoute:
                    if (partner == null || !partner.HoldingAttention || At(moveGoal))
                    { Release(); return false; }
                    break;
                case Beat.Windup:
                    if (gun.IsActionActive) { Release(); return false; }
                    Face(chargeGoal);
                    if (now >= until)
                    {
                        // Only the stored game-space marker may be charged; do not track through smoke/walls.
                        if (now - lastSeen <= 6.8f) EnemyPulseOrb.TryDeploy(npc, mask, chargeGoal);
                        Release();
                        return false;
                    }
                    break;
            }
            return true;
        }

        // Do not steal movement or state ownership during a ranged warning or its scheduled shots.
        if (gun.IsActionActive || now < nextCheck || queryFrame == Time.frameCount) return false;
        float range = npc.DistanceToPlayer();
        nextCheck = now + (gun.Role == EnemyRangedRole.Sniper ? 2.35f : 1.45f);
        queryFrame = Time.frameCount;

        if (visible && range > (gun.Role == EnemyRangedRole.Sniper ? 7f : 3.3f))
        {
            // Different game silhouettes, not every archetype chasing identical broad repositioning.
            if (gun.Role != EnemyRangedRole.Sniper)
            {
                float partnerRadiusSq = gun.Role == EnemyRangedRole.Pistol ? 42f : 100f;
                foreach (var other in EnemyManager.AllEnemies)
                {
                    if (other == null || other == npc || other.gameObject.scene != npc.gameObject.scene ||
                        other.tactics == null || !other.tactics.HoldingAttention || other.tactics.sidePartner != null ||
                        (other.transform.position - npc.transform.position).sqrMagnitude > partnerRadiusSq) continue;
                    if (!CoverPairFinder.TryAlternate(npc.agent, other.transform.position, actual, mask, path, reserved, out var side)) continue;
                    if (gun.Role == EnemyRangedRole.Pistol && (side - npc.transform.position).sqrMagnitude > 22f) continue;
                    routeSightAt = actual;
                    if (!Move(side, Beat.SideRoute, now + 4.7f)) continue;
                    partner = other.tactics; partner.sidePartner = this;
                    return true;
                }
            }

            if (CoverPairFinder.Find(npc.agent, actual, mask, hadCover ? lastCover : null, path, reserved, out pair))
            {
                routeSightAt = actual;
                coverVisits = 0;
                if (Move(pair.Cover, Beat.ToCover, now + 4.7f)) return true;
            }
        }
        else if (!visible && gun.Role != EnemyRangedRole.Sniper && now >= nextCharge && stayStart > 0 &&
            lastSeen - stayStart >= 1.5f && now - lastSeen >= 2.4f && now - lastSeen < 6f &&
            !CoverPairFinder.Clear(npc.transform.position + Vector3.up * 1.65f, seen, mask) &&
            EnemyPulseOrb.TrySelectSpot(npc, mask, seen, out chargeGoal))
        {
            nextCharge = now + 18f;
            SaveAgentProfile();
            beat = Beat.Windup;
            until = now + .8f;
            Stop(false);
            EnemyRadio.VoiceGrenade(npc);
            return true;
        }

        return false;
    }

    private bool IsReserved(Vector3 pos)
    {
        foreach (var other in EnemyManager.AllEnemies)
        {
            if (other == null || other == npc || other.gameObject.scene != npc.gameObject.scene) continue;
            var t = other.tactics;
            if (t == null || !t.Controls || !t.Available) continue;
            if (t.HoldingAttention && ((t.pair.Cover - pos).sqrMagnitude < .95f || (t.pair.Peek - pos).sqrMagnitude < .95f))
                return true;
            if (t.beat == Beat.SideRoute && (t.moveGoal - pos).sqrMagnitude < .95f) return true;
        }

        return false;
    }

    private bool VisibleFromGun() => gun.firePoint != null && npc.playerHead != null && !PlayerStealth.IsInvisible &&
        Vector3.Angle(npc.transform.forward, npc.playerHead.position - npc.transform.position) < 48f &&
        CoverPairFinder.Clear(gun.firePoint.position, npc.playerHead.position, mask);

    private bool At(Vector3 p) => (Vector3.ProjectOnPlane(npc.transform.position - p, Vector3.up)).sqrMagnitude < .36f &&
        Mathf.Abs(npc.transform.position.y - p.y) < .75f && !npc.agent.pathPending;

    private void SaveAgentProfile()
    {
        baseSpeed = npc.agent.speed;
        baseAcceleration = npc.agent.acceleration;
    }

    private bool Move(Vector3 p, Beat step, float expires)
    {
        if (!Available) return false;
        if (beat == Beat.None) SaveAgentProfile();
        if (!At(p) && !npc.agent.SetDestination(p)) return false;
        SetAnimation(false);
        npc.controller?.SetHoldRun();
        npc.agent.speed = npc.runSpeed;
        npc.agent.acceleration = Mathf.Clamp(baseAcceleration, 5f, 16f);
        npc.agent.isStopped = false;
        beat = step;
        until = expires;
        moveStarted = Time.time;
        moveGoal = p;
        return true;
    }

    private void Stop(bool show)
    {
        npc.agent.isStopped = true;
        SetAnimation(show);
        if (show) npc.controller?.SetHoldAttack();
        else npc.controller?.SetHoldIdle();
    }

    private void SetAnimation(bool shoot)
    {
        if (npc.animator == null) return;
        npc.animator.SetBool("isAgro", true);
        npc.animator.SetBool("isAttack", shoot);
        npc.animator.SetBool("isPatrol", false);
    }

    private void Face(Vector3 p)
    {
        Vector3 flat = Vector3.ProjectOnPlane(p - npc.transform.position, Vector3.up);
        if (flat.sqrMagnitude > .001f)
            npc.transform.rotation = Quaternion.RotateTowards(npc.transform.rotation, Quaternion.LookRotation(flat), 430f * Time.deltaTime);
    }

    public void Release(bool restoreBase = true)
    {
        if (!Controls) return;
        beat = Beat.None;
        if (partner != null && partner.sidePartner == this) partner.sidePartner = null;
        if (sidePartner != null && sidePartner.partner == this) sidePartner.partner = null;
        partner = null;
        sidePartner = null;
        nextCheck = Time.time + 1.25f;
        if (npc.agent != null && npc.agent.isActiveAndEnabled)
        {
            npc.agent.acceleration = baseAcceleration;
            npc.agent.speed = baseSpeed;
            if (restoreBase && Available)
            {
                npc.agent.isStopped = false;
                npc.agent.ResetPath();
            }
        }

        if (!restoreBase || npc.CurrentState == npc.DeathState || npc.IsStunned || npc.player == null) return;
        if (npc.CanSeePlayer())
        {
            // AttackState doesn't replace the original transform target itself when returning from Search.
            npc.SetDistance(npc.player);
            npc.SwitchState(npc.DistanceToPlayer() <= npc.attackDistance ? npc.AttackState : npc.AgroState);
        }
        else npc.SwitchState(npc.lastKnownPosition.HasValue ? npc.SearchState : npc.AgroState);
    }
}
