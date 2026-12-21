using UnityEngine;

/// <summary>Сводит короткие игровые замедления без двойного умножения и без влияния на трекинг XR.</summary>
public sealed class CombatTimeEffects
{
    private float reflex, reflexCooldown, impact, impactCooldown;
    public bool ReflexActive => reflex > 0;
    public bool ImpactActive => impact > 0;

    public bool TriggerReflex()
    {
        if (reflexCooldown > 0f) return false;
        reflex = 1f;
        reflexCooldown = 20f;
        return true;
    }

    public void TriggerImpact()
    {
        if (impactCooldown > 0f) return;
        impact = .05f;
        impactCooldown = .30f;
    }

    public void StopReflex() => reflex = 0f;

    public bool Tick(float dt)
    {
        bool oldReflex = ReflexActive, oldImpact = ImpactActive;
        reflex = Mathf.Max(0f, reflex - dt);
        reflexCooldown = Mathf.Max(0f, reflexCooldown - dt);
        impact = Mathf.Max(0f, impact - dt);
        impactCooldown = Mathf.Max(0f, impactCooldown - dt);
        return oldReflex != ReflexActive || oldImpact != ImpactActive;
    }

    public float Scale(bool sandevistan, float configured, bool paused)
    {
        if (paused) return 0f;
        if (sandevistan) return Mathf.Clamp(configured, .05f, 1f);
        if (ReflexActive) return .52f;
        return ImpactActive ? .35f : 1f;
    }
}
