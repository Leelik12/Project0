using UnityEngine;

public sealed class FloorChallenge
{
    public const float TimeLimit = 180f;
    private readonly bool timed;
    private readonly bool meleeOnly;
    private readonly float startedAt;
    private bool damaged;
    private bool usedNonMelee;

    public FloorChallenge(int floor, float startedAt, bool hasMeleeLoadout = false)
    {
        meleeOnly = hasMeleeLoadout && floor >= 3;
        timed = !meleeOnly && floor % 2 == 0;
        this.startedAt = startedAt;
    }

    public void OnDamage(float amount)
    {
        if (amount > 0f) damaged = true;
    }

    public int SecondsLeft(float now) => Mathf.Clamp(Mathf.CeilToInt(TimeLimit - (now - startedAt)), 0, (int)TimeLimit);
    public void OnNonMelee() => usedNonMelee = true;
    public bool IsSuccessful(float now) => meleeOnly ? !usedNonMelee : timed ? now - startedAt <= TimeLimit : !damaged;

    public string Describe(float now)
    {
        if (!IsSuccessful(now)) return "Испытание не выполнено";
        if (meleeOnly) return "Испытание: только ближний бой";
        if (!timed) return "Испытание: зачистка без урона";
        int seconds = SecondsLeft(now);
        return $"Испытание: зачистка за {seconds / 60:00}:{seconds % 60:00}";
    }
}
