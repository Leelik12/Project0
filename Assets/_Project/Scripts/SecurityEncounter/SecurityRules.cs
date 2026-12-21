using UnityEngine;

// Fixed rules for a fictional energy field. The warned shape is the same shape that is scored.
public static class SecurityRules
{
    public const int SecondPhasePercent = 52;
    public const float DroneWindup = 1.15f;
    public const float GuardWindup = 1.3f;
    public const float OverdriveWindup = 1.05f;
    public const float DroneRadius = 2.45f;
    public const float GuardRadius = 2.7f;
    public const float OverdriveRadius = 3.4f;
    public const float SafeCoreRadius = 1.38f;

    public static int Phase(float hp, float maxHp)
    {
        // Use the nearest representable HP at the exact percentage. A .52f multiplier
        // is already rounded down before multiplication and can miss the boundary.
        float threshold = (float)((double)Mathf.Max(maxHp, 1f) * SecondPhasePercent / 100d);
        return hp <= threshold ? 2 : 1;
    }

    public static bool InPulse(Vector3 feet, Vector3 center, float radius, float safeCore = 0f)
    {
        Vector3 diff = feet - center;
        float horizontal = diff.x * diff.x + diff.z * diff.z;
        return Mathf.Abs(diff.y) <= 1.35f && horizontal >= safeCore * safeCore && horizontal <= radius * radius;
    }

    public static float DamageMultiplier(bool guard, int phase, Vector3 point) =>
        !guard || phase == 2 ? 1f : point.z > .1f && point.y > .97f && point.y < 1.55f && Mathf.Abs(point.x) < .24f ? 1.15f : .52f;
}
