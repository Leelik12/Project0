using UnityEngine;

/// Read-only per-floor tuning. A seeded permutation uses each modifier once on the four authored floors.
/// No global RNG is consumed; save & continue cannot reroll the floor.
public readonly struct FloorRules
{
    public enum Hazard { Overdrive, Blackout, RadioSilence, SecondWave }
    public readonly Hazard Kind;
    public readonly float Health, Spread;
    public readonly int ClearBonus;
    public string Name => Kind switch {
        Hazard.Overdrive => "Форсаж", Hazard.Blackout => "Аварийный свет",
        Hazard.RadioSilence => "Помехи", _ => "Вторая волна"
    };

    public static System.Random Stream(int seed, int floor, int salt) =>
        new System.Random(unchecked((seed * 397) ^ (floor * 65537) ^ salt));

    public FloorRules(int seed, int floor, bool hard)
    {
        int depth = Mathf.Clamp(floor - 1, 0, 3);
        var deck = new[] { Hazard.Overdrive, Hazard.Blackout, Hazard.RadioSilence, Hazard.SecondWave };
        var rng = Stream(seed, 0, 7907);
        for (int i = deck.Length - 1; i > 0; --i)
        {
            int j = rng.Next(i + 1);
            var t = deck[i]; deck[i] = deck[j]; deck[j] = t;
        }
        Kind = deck[depth];
        Health = 1f + depth * (hard ? 0.12f : 0.07f);
        Spread = 1f - depth * (hard ? 0.07f : 0.04f);
        ClearBonus = Kind == Hazard.SecondWave ? 25 : 15;
    }

    public static string Bearing(float degrees)
    {
        float a = Mathf.DeltaAngle(0f, degrees);
        if (Mathf.Abs(a) <= 24f) return "прямо";
        if (Mathf.Abs(a) >= 145f) return "назад";
        return a > 0 ? "вправо" : "влево";
    }
}
