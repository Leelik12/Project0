using UnityEngine;

/// <summary>Только для вымышленного энергетического оружия: безлимитный заряд, но ограниченный темп.</summary>
public sealed class EnergyHeat
{
    private const float ShotHeat = .18f;
    private const float CoolingDelay = .5f;
    private const float CoolPerSecond = .36f;
    private const float UnlockAt = .28f;
    private const float PurgeCooldown = 5f;
    private const float PurgeThreshold = .35f;
    private float delay, purgeCooldown;
    public bool CanPurge => purgeCooldown <= 0f && Value >= PurgeThreshold;

    public bool TryPurge()
    {
        if (!CanPurge) return false;
        Value = .08f;
        Locked = false;
        delay = 0f;
        purgeCooldown = PurgeCooldown;
        return true;
    }

    public float Value { get; private set; }
    public bool Locked { get; private set; }

    public bool TryFire()
    {
        if (Locked) return false;
        Value = Mathf.Clamp01(Value + ShotHeat);
        Locked = Value >= 1f;
        delay = CoolingDelay;
        return true;
    }

    public void Cool(float dt)
    {
        if (!(dt > 0f)) return;
        purgeCooldown = Mathf.Max(0f, purgeCooldown - dt);
        float remainder = Mathf.Max(0f, dt - delay);
        delay = Mathf.Max(0f, delay - dt);
        Value = Mathf.Max(0f, Value - remainder * CoolPerSecond);
        if (Locked && Value <= UnlockAt) Locked = false;
    }
}
