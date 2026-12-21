using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

/// <summary>Опциональная проверка бюджета кадров на реальном шлеме; в обычном билде не активируется.</summary>
public sealed class QuestFrameTrace : MonoBehaviour
{
    [Serializable]
    private sealed class Report
    {
        public string scene, device, graphicsApi, utc;
        public bool xr;
        public int samples, gpuSamples, cpuSamples;
        public float refreshHz, budgetMs, frameMedianMs, frameP95Ms, frameP99Ms, overBudgetPercent;
        public float gpuMedianMs, gpuP95Ms, cpuMedianMs, cpuP95Ms;
    }

    private const int TargetSamples = 3600;
    private const int MinSamples = 90;
    private readonly List<float> frames = new(TargetSamples), gpu = new(TargetSamples), cpu = new(TargetSamples);
    private readonly FrameTiming[] timing = new FrameTiming[1];
    private readonly List<XRDisplaySubsystem> displays = new();
    private double warmUntil, lastTimestamp = -1;
    private string sceneName;
    private bool completed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void TryStart()
    {
        if (!Debug.isDebugBuild) return;
        bool requested = Array.IndexOf(Environment.GetCommandLineArgs(), "-technodeath-profile") >= 0;
        if (!requested) requested = File.Exists(Path.Combine(Application.persistentDataPath, "quest-profile.enabled"));
        if (!requested) return;
        var go = new GameObject("TechnoDeath frame trace"); DontDestroyOnLoad(go);
        go.AddComponent<QuestFrameTrace>();
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += ChangedScene;
        ResetFor(SceneManager.GetActiveScene());
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= ChangedScene;
        WriteReport();
    }

    private void OnApplicationQuit() => WriteReport();

    private void ChangedScene(Scene previous, Scene next)
    {
        WriteReport();
        ResetFor(next);
    }

    private void ResetFor(Scene next)
    {
        sceneName = next.name;
        warmUntil = Time.realtimeSinceStartupAsDouble + 5.0;
        lastTimestamp = -1;
        completed = false;
        frames.Clear();
        gpu.Clear();
        cpu.Clear();
    }

    private void Update()
    {
        if (completed) return;
        FrameTimingManager.CaptureFrameTimings();
        if (Time.realtimeSinceStartupAsDouble < warmUntil || PlayerHealth.Current?.IsPaused == true) return;
        float dt = Time.unscaledDeltaTime * 1000f;
        if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
        frames.Add(dt);
        if (FrameTimingManager.GetLatestTimings(1, timing) > 0 &&
            Math.Abs(lastTimestamp - timing[0].frameStartTimestamp) > double.Epsilon)
        {
            lastTimestamp = timing[0].frameStartTimestamp;
            if (timing[0].gpuFrameTime > 0) gpu.Add((float)timing[0].gpuFrameTime);
            if (timing[0].cpuFrameTime > 0) cpu.Add((float)timing[0].cpuFrameTime);
        }
        if (frames.Count >= TargetSamples) WriteReport();
    }

    private void WriteReport()
    {
        if (completed || frames.Count < MinSamples) return;
        completed = true;
        SubsystemManager.GetSubsystems(displays);
        float hz = 0f;
        bool xr = false;
        foreach (var display in displays)
        {
            if (!display.running) continue;
            xr = true;
            if (display.TryGetDisplayRefreshRate(out float rate) && rate > 0f) { hz = rate; break; }
        }
        float budget = hz > 0 ? 1000f / hz : 0f;
        var report = new Report
        {
            scene = sceneName, device = SystemInfo.deviceModel, graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
            utc = DateTime.UtcNow.ToString("O"), xr = xr, refreshHz = hz, budgetMs = budget,
            samples = frames.Count, gpuSamples = gpu.Count, cpuSamples = cpu.Count,
            frameMedianMs = Percentile(frames, .5f), frameP95Ms = Percentile(frames, .95f), frameP99Ms = Percentile(frames, .99f),
            gpuMedianMs = Percentile(gpu, .5f), gpuP95Ms = Percentile(gpu, .95f),
            cpuMedianMs = Percentile(cpu, .5f), cpuP95Ms = Percentile(cpu, .95f),
            overBudgetPercent = budget > 0f ? 100f * frames.FindAll(t => t > budget * 1.05f).Count / frames.Count : -1f
        };
        try
        {
            string path = Path.Combine(Application.persistentDataPath, "frame-trace-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") + ".json");
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log("[TechnoDeath] Frame trace: " + path);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        { Debug.LogWarning("[TechnoDeath] Frame trace not saved: " + e.GetType().Name); }
    }

    public static float Percentile(List<float> orderedInPlace, float fraction)
    {
        if (orderedInPlace.Count == 0) return -1f;
        orderedInPlace.Sort();
        return orderedInPlace[Mathf.Clamp(Mathf.CeilToInt(orderedInPlace.Count * fraction) - 1, 0, orderedInPlace.Count - 1)];
    }
}
