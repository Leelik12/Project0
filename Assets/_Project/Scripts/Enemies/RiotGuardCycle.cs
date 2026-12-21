using UnityEngine;

/// <summary>Deterministic game timing/durability for the riot NPC; no scene or input dependencies.</summary>
public sealed class RiotGuardCycle
{
    public const float WindupDuration = .58f;
    public const float CommitDuration = .78f;
    public const float RecoveryDuration = 1.05f;
    public const float OverloadDuration = 1.20f;

    public enum GuardBeat { Ready, Windup, Commit, Recovery, Overload, Shattered }
    public GuardBeat Beat { get; private set; }
    public float Absorbed { get; private set; }
    public float Heat { get; private set; }
    public float EndsAt { get; private set; }
    private float lastImpact = float.NegativeInfinity;
    private const float ImpactWindow = .9f;

    public bool CanBlock => Beat is GuardBeat.Ready or GuardBeat.Windup;
    public bool StartWindup(float now)
    {
        if (Beat != GuardBeat.Ready) return false;
        Set(GuardBeat.Windup, now + WindupDuration);
        return true;
    }

    /// <summary>Loss of sight must not convert a warning into a guaranteed hit.</summary>
    public void Advance(float now, bool canCommit)
    {
        if (Beat is GuardBeat.Ready or GuardBeat.Shattered) return;
        if (Beat == GuardBeat.Windup && !canCommit)
        {
            Set(GuardBeat.Recovery, now + RecoveryDuration);
            return;
        }
        if (now < EndsAt) return;
        switch (Beat)
        {
            case GuardBeat.Windup: Set(GuardBeat.Commit, now + CommitDuration); break;
            case GuardBeat.Commit: Set(GuardBeat.Recovery, now + RecoveryDuration); break;
            default: Set(GuardBeat.Ready, 0); break;
        }
    }

    public void ClearTransient()
    {
        if (Beat is GuardBeat.Windup or GuardBeat.Commit or GuardBeat.Recovery) Set(GuardBeat.Ready, 0);
    }

    public void Impact(float now, float damage, float durability)
    {
        if (!CanBlock || !(damage > 0) || float.IsInfinity(damage)) return;
        durability = Mathf.Max(1f, durability);
        if (now - lastImpact > ImpactWindow) Heat = 0f;
        lastImpact = now;
        Absorbed = Mathf.Min(durability, Absorbed + damage);
        Heat += damage;
        if (Absorbed >= durability) Set(GuardBeat.Shattered, 0);
        else if (Heat >= Mathf.Max(12f, durability * .27f))
        {
            Set(GuardBeat.Overload, now + OverloadDuration);
            Heat = 0;
        }
    }

    public void Shatter() => Set(GuardBeat.Shattered, 0);
    private void Set(GuardBeat beat, float endsAt) { Beat = beat; EndsAt = endsAt; }
}
