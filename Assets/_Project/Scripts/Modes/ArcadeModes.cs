using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ArcadeKind { None, Waves, FloorTrial }

// Optional runs do not own campaign saves, unlocks, checkpoints or the campaign end screen.
public static class ArcadeModes
{
    public static ArcadeKind Kind { get; private set; }
    public static bool Active => Kind != ArcadeKind.None;
    public static int Floor { get; private set; }
    public static int Wave { get; internal set; }
    public static string HudLabel { get; internal set; } = "";
    public static string LastResult { get; private set; } = "";
    public static bool ShowResultInMenu { get; set; }
    private static RunSummary campaignSummary;
    private static bool hard, ending;
    private static int completedWaves;

    public static int WavePopulation(int wave) => 2 + Mathf.Min(12, Mathf.Max(0, wave - 1));
    public static int WaveConcurrency(int wave) => Mathf.Min(5, 2 + Mathf.Max(0, wave - 1) / 2);
    public static float WaveHealth(int wave) => 1f + Mathf.Min(2f, .12f * Mathf.Max(0, wave - 1));
    public static int Centiseconds(float seconds) => !(seconds > 0) || float.IsInfinity(seconds) ? 0
        : (int)Math.Min(int.MaxValue, Math.Max(1d, Math.Round(seconds * 100d, MidpointRounding.AwayFromZero)));
    public static string Clock(int cs) => $"{cs / 6000:00}:{cs / 100 % 60:00}.{cs % 100:00}";
    public static string RecordKey(ArcadeKind kind, int floor, bool isHard) =>
        "PZ.Arcade.v1." + (isHard ? "hard." : "normal.") + (kind == ArcadeKind.Waves ? "wave" : "floor." + floor);
    public static bool Improves(ArcadeKind kind, int before, int candidate) =>
        candidate > 0 && (kind == ArcadeKind.Waves ? candidate > before : kind == ArcadeKind.FloorTrial && (before <= 0 || candidate < before));

    public static int Best(ArcadeKind kind, int floor, bool isHard) => JsonPrefs.GetInt(RecordKey(kind, floor, isHard), 0);
    private static bool Record(int candidate)
    {
        if (!Improves(Kind, Best(Kind, Floor, hard), candidate)) return false;
        JsonPrefs.SetInt(RecordKey(Kind, Floor, hard), candidate);
        JsonPrefs.Save();
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= EnterScene;
        Kind = ArcadeKind.None;
        Wave = 0;
        ending = ShowResultInMenu = false;
        LastResult = HudLabel = "";
    }

    public static void Begin(ArcadeKind kind, int floor)
    {
        if (Active || (kind != ArcadeKind.Waves && kind != ArcadeKind.FloorTrial)) return;
        floor = kind == ArcadeKind.Waves ? 1 : Mathf.Clamp(floor, 1, GameState.FloorCount);
        int scene = GameState.FirstFloorScene + floor - 1;
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogWarning("Arcade floor not in build: " + floor); return; }
        BeginSession(kind, floor);
        SceneManager.sceneLoaded += EnterScene;
        SceneManager.LoadSceneAsync(scene);
    }

    private static void BeginSession(ArcadeKind kind, int floor)
    {
        GameState.SaveData(); // last write to campaign until menu has restored it
        campaignSummary = GameState.LastRun;
        hard = GameState.Difficulty;
        Kind = kind;
        Floor = floor;
        Wave = 0;
        ending = ShowResultInMenu = false;
        LastResult = HudLabel = "";
        GameState.ResetRun();
        GameState.GameOver = GameState.PlayerLost = false;
        completedWaves = 0;
        GameState.CurrentLevel = GameState.FirstFloorScene + floor - 1;
    }

    private static void EnterScene(Scene scene, LoadSceneMode mode)
    {
        if (!Active || scene.buildIndex == 0 || mode == LoadSceneMode.Additive) return;
        if (scene.buildIndex != GameState.FirstFloorScene + Floor - 1) { Abort("Режим прерван: смена этажа."); return; }
        SecurityEncounter.Install(scene);
        var host = new GameObject("Arcade session");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ArcadeFloorDriver>().Prepare(scene);
    }

    internal static void WaveCleared()
    {
        if (Kind != ArcadeKind.Waves || ending) return;
        completedWaves = Wave;
        Record(completedWaves);
    }
    public static void TrackArenaDrop(GameObject drop)
    {
        if (Kind == ArcadeKind.Waves && drop != null) drop.AddComponent<ArcadeDropLifetime>();
    }

    public static bool OnRunEnded(bool won)
    {
        if (!Active || ending) return false;
        ending = true;
        if (Kind == ArcadeKind.FloorTrial && won)
        {
            int cs = Centiseconds(GameState.RunTime);
            LastResult = $"Этаж {Floor}: {Clock(cs)}." + (Record(cs) ? " Новый рекорд!" : "");
        }
        else if (Kind == ArcadeKind.Waves)
            LastResult = $"Арена: пройдено волн {completedWaves}. Рекорд: {Best(Kind, Floor, hard)}.";
        else LastResult = $"Этаж {Floor}: попытка не завершена. Рекорд сохранён.";
        return true;
    }

    internal static void CompleteTrial()
    {
        if (OnRunEnded(true)) SceneManager.LoadSceneAsync(0);
    }

    internal static void Abort(string reason)
    {
        if (ending || !Active) return;
        ending = true;
        LastResult = reason;
        Debug.LogWarning(reason);
        SceneManager.LoadSceneAsync(0);
    }

    // Before SceneManagerMain loads the untouched campaign from disk. No write on the way out.
    public static void OnMenuAwake()
    {
        if (!Active) return;
        if (!ending) LastResult = "Режим завершён без зачёта. Кампания не изменилась.";
        SceneManager.sceneLoaded -= EnterScene;
        GameState.LastRun = campaignSummary;
        GameState.GameOver = GameState.PlayerLost = false;
        GameState.ClearFloorStart();
        ShowResultInMenu = true;
        Kind = ArcadeKind.None;
        HudLabel = "";
    }
}
