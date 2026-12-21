using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class RunRecord
{
    public int Floor;
    public int Score;
    public int Kills;
    public float Seconds;
    public bool Won;
    public bool Hard;
    public bool Hardcore;
}

public static class RunHistory
{
    public const int Limit = 10;
    [Serializable]
    private sealed class Data
    {
        public int Best;
        public List<RunRecord> Recent = new();
    }

    private static Data Read(string json)
    {
        if (string.IsNullOrEmpty(json)) return new Data();
        try { return JsonUtility.FromJson<Data>(json) ?? new Data(); }
        catch (ArgumentException) { return new Data(); }
    }

    public static string Add(string json, RunRecord record)
    {
        var data = Read(json);
        data.Recent ??= new List<RunRecord>();
        data.Recent.RemoveAll(r => r == null);
        data.Recent.Insert(0, record);
        if (data.Recent.Count > Limit)
            data.Recent.RemoveRange(Limit, data.Recent.Count - Limit);
        data.Best = Mathf.Max(data.Best, record.Score);
        return JsonUtility.ToJson(data);
    }

    public static IReadOnlyList<RunRecord> Recent(string json)
    {
        var entries = Read(json).Recent;
        if (entries == null) return Array.Empty<RunRecord>();
        entries.RemoveAll(r => r == null);
        return entries.GetRange(0, Mathf.Min(Limit, entries.Count));
    }

    public static int Best(string json) => Mathf.Max(0, Read(json).Best);
}
