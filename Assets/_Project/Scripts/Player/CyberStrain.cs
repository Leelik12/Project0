using UnityEngine;

// Cyberpsychosis in VR: brief rejection of new implant commands, one soft pulse and a
// static wrist message. Does not move the camera, obstruct vision, or alter user input.
public static class CyberStrain
{
    private static float remaining, lockout;
    public const float Duration = 2f, MinimumInterval = 18f;
    public static bool Active => remaining > 0;
    public static float Multiplier(int occupied) => occupied < 2 ? 1f : 1f + .05f*Mathf.Min(4,occupied);
    public static float Chance(int occupied) => occupied switch { 3=>.08f, >=4=>.16f, _=>0f };
    public static float ScaleDamage(float damage) => damage > 0f ? damage*Multiplier(ImplantLoadout.Count) : damage;

    public static void Reset() => remaining = lockout = 0f;
    public static void Tick(float delta)
    {
        if (delta <= 0f) return;
        remaining=Mathf.Max(0,remaining-delta);
        lockout=Mathf.Max(0,lockout-delta);
    }
    public static bool TryProc(int occupied, float damage, float roll)
    {
        if (lockout > 0 || !(damage > 0) || !(roll >= 0f && roll < Chance(occupied))) return false;
        remaining=Duration;
        lockout=MinimumInterval;
        return true;
    }
}
