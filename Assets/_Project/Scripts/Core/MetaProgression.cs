using System;
using UnityEngine;

// Lifetime reward gates are derived from the same counters as the achievement screen.
// Selections are preferences; the current run keeps its own immutable-at-start choices.
public static partial class GameState
{
    public static int LifetimeHeadshots;
    public static bool FlawlessFloor, GrenadeTriple, WonHard, WonWithoutUpgrades;
    public static int SelectedStarter, SelectedFinish, RunFinish;
    public static bool SelectedHardcore, HardcoreRun, RunBoughtUpgrade, RunHardEligible;
    public static int RunSeed = 198407;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ListenForHeadshots()
    {
        GameEvents.EnemyHit -= CountHeadshot;
        GameEvents.EnemyHit += CountHeadshot;
    }

    private static void CountHeadshot(EnemyHitInfo hit)
    {
        if (hit.Headshot && hit.Damage > 0 && hit.Enemy != null && !ArcadeModes.Active && LifetimeHeadshots < int.MaxValue)
            LifetimeHeadshots++;
    }

    public static void RegisterGrenadeOutcome(int kills)
    {
        if (!ArcadeModes.Active && kills >= 3) GrenadeTriple = true;
    }

    public static void BeginNewRun()
    {
        ResetRun(false);
        CurrentLevel = FirstFloorScene;
        RunSeed = (Guid.NewGuid().GetHashCode() & 0x7fffffff) | 1;
        CurrentGun = MetaCatalog.IsUnlocked(false, SelectedStarter) ? SelectedStarter : 0;
        RunFinish = MetaCatalog.IsUnlocked(true, SelectedFinish) ? SelectedFinish : 0;
        HardcoreRun = SelectedHardcore;
        RunHardEligible = Difficulty;
        SaveData();
    }

    private static void SaveMetaProgress()
    {
        JsonPrefs.SetInt("Meta.Headshots", LifetimeHeadshots);
        SetBool("Meta.FlawlessFloor", FlawlessFloor);
        SetBool("Meta.GrenadeTriple", GrenadeTriple);
        SetBool("Meta.WonHard", WonHard);
        SetBool("Meta.WonWithoutUpgrades", WonWithoutUpgrades);
        JsonPrefs.SetInt("Meta.Starter", SelectedStarter);
        JsonPrefs.SetInt("Meta.Finish", SelectedFinish);
        SetBool("Meta.Hardcore", SelectedHardcore);
        JsonPrefs.SetInt("Run.Finish", RunFinish);
        SetBool("Run.Hardcore", HardcoreRun);
        SetBool("Run.BoughtUpgrade", RunBoughtUpgrade);
        SetBool("Run.HardEligible", RunHardEligible);
        JsonPrefs.SetInt("Run.Seed", RunSeed);
    }

    private static void LoadMetaProgress()
    {
        LifetimeHeadshots = Mathf.Max(0, JsonPrefs.GetInt("Meta.Headshots"));
        FlawlessFloor = GetBool("Meta.FlawlessFloor");
        GrenadeTriple = GetBool("Meta.GrenadeTriple");
        WonHard = GetBool("Meta.WonHard");
        WonWithoutUpgrades = GetBool("Meta.WonWithoutUpgrades");
        int starter = JsonPrefs.GetInt("Meta.Starter"), finish = JsonPrefs.GetInt("Meta.Finish");
        SelectedStarter = MetaCatalog.IsUnlocked(false, starter) ? starter : 0;
        SelectedFinish = MetaCatalog.IsUnlocked(true, finish) ? finish : 0;
        SelectedHardcore = GetBool("Meta.Hardcore");
        RunFinish = JsonPrefs.GetInt("Run.Finish");
        HardcoreRun = GetBool("Run.Hardcore");
        // On legacy saves the old purchases/difficulty history is unknown: never award retroactively.
        RunBoughtUpgrade = JsonPrefs.GetInt("Run.BoughtUpgrade", GetBool("RunInProgress") ? 1 : 0) != 0;
        RunHardEligible = GetBool("Run.HardEligible");
        RunSeed = Mathf.Max(1, JsonPrefs.GetInt("Run.Seed", 198407));
    }
}

public static class MetaCatalog
{
    public readonly struct Choice
    {
        public readonly int Id;
        public readonly string Name, Requirement;
        private readonly Func<bool> test;
        public Choice(int id, string name, string requirement, Func<bool> test)
        { Id = id; Name = name; Requirement = requirement; this.test = test; }
        public bool Available => test();
    }

    // One exclusive reward per achievement: seven gun unlocks and six appearances.
    public static readonly Choice[] Starters = {
        new(0, "АКМ", "Базовое оружие", () => true),
        new(3, "Пистолет", "100 выстрелов", () => GameState.ShotsFired >= 100),
        new(7, "Дубинка", "Первое поражение", () => GameState.DiedInCyberpunk),
        new(1, "Лазерный пистолет", "100 попаданий", () => GameState.ShotsHit >= 100),
        new(5, "P40", "1 000 урона", () => GameState.TotalDamage >= 1000),
        new(8, "Бита", "500 выстрелов", () => GameState.ShotsFired >= 500),
        new(6, "Дробовик", "5 000 урона", () => GameState.TotalDamage >= 5000),
        new(2, "Лазерная винтовка", "500 попаданий", () => GameState.ShotsHit >= 500)
    };
    public static readonly Choice[] Finishes = {
        new(0, "Заводская", "Базовая отделка", () => true),
        new(1, "Оксид", "Руки и ноги киборга", () => GameState.CyborgAchieved),
        new(2, "Кобальт", "100 попаданий в голову", () => GameState.LifetimeHeadshots >= 100),
        new(3, "Арктика", "Зачистить этаж без урона", () => GameState.FlawlessFloor),
        new(4, "Медь", "3 врага одной гранатой", () => GameState.GrenadeTriple),
        new(5, "Ультрафиолет", "Победа на сложном", () => GameState.WonHard),
        new(6, "Золото", "Победа без карточек", () => GameState.WonWithoutUpgrades)
    };

    public static bool IsUnlocked(bool finish, int id)
    {
        var choices = finish ? Finishes : Starters;
        foreach (var choice in choices)
            if (choice.Id == id) return choice.Available;
        return false;
    }

    public static bool TrySelect(bool finish, int id)
    {
        if (!IsUnlocked(finish, id)) return false;
        if (finish) GameState.SelectedFinish = id;
        else GameState.SelectedStarter = id;
        return true;
    }
}
