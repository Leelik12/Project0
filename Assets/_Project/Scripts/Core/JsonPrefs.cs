using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Единый профиль игры: настройки, кампания, история и рекорды с прежними именами ключей.</summary>
public static class JsonPrefs
{
    private static JsonGameProfile profile;
    // Keep EditMode isolation expected by existing GameStateSandbox. Player and PlayMode use JSON.
#if UNITY_EDITOR
    private static bool editModeOverride;
    private static bool LegacyOnly => !Application.isPlaying && !editModeOverride;

    public static IDisposable UseEditModeProfile(string file)
    {
        if (Application.isPlaying || editModeOverride) throw new InvalidOperationException();
        var restore = new TestProfileScope(profile);
        profile = new JsonGameProfile(file);
        editModeOverride = true;
        return restore;
    }

    private sealed class TestProfileScope : IDisposable
    {
        private readonly JsonGameProfile previous;
        public TestProfileScope(JsonGameProfile previous) { this.previous = previous; }
        public void Dispose() { profile = previous; editModeOverride = false; }
    }
#else
    private static bool LegacyOnly => false;
#endif
    private static JsonGameProfile Profile
    {
        get
        {
            profile ??= new JsonGameProfile(Path.Combine(Application.persistentDataPath, "technodeath-profile.json"));
            return profile;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache() => profile = null;

    public static bool HasKey(string key)
    {
        if (LegacyOnly) return PlayerPrefs.HasKey(key);
        return !Profile.IsDeleted(key) && (Profile.Has(key) || PlayerPrefs.HasKey(key));
    }
    public static void DeleteKey(string key)
    {
        if (LegacyOnly) PlayerPrefs.DeleteKey(key);
        else Profile.Delete(key);
    }
    public static int GetInt(string key, int fallback = 0)
    {
        if (LegacyOnly) return PlayerPrefs.GetInt(key, fallback);
        if (Profile.IsDeleted(key)) return fallback;
        if (Profile.TryInt(key, out int value)) return value;
        if (!PlayerPrefs.HasKey(key)) return fallback;
        value = PlayerPrefs.GetInt(key, fallback);
        Profile.Put(key, value);
        return value;
    }
    public static float GetFloat(string key, float fallback = 0)
    {
        if (LegacyOnly) return PlayerPrefs.GetFloat(key, fallback);
        if (Profile.IsDeleted(key)) return fallback;
        if (Profile.TryFloat(key, out float value)) return value;
        if (!PlayerPrefs.HasKey(key)) return fallback;
        value = PlayerPrefs.GetFloat(key, fallback);
        Profile.Put(key, value);
        return value;
    }
    public static string GetString(string key, string fallback = "")
    {
        if (LegacyOnly) return PlayerPrefs.GetString(key, fallback);
        if (Profile.IsDeleted(key)) return fallback;
        if (Profile.TryString(key, out string value)) return value;
        if (!PlayerPrefs.HasKey(key)) return fallback;
        value = PlayerPrefs.GetString(key, fallback);
        Profile.Put(key, value);
        return value;
    }
    public static void SetInt(string key, int value)
    { if (LegacyOnly) PlayerPrefs.SetInt(key, value); else Profile.Put(key, value); }
    public static void SetFloat(string key, float value)
    { if (LegacyOnly) PlayerPrefs.SetFloat(key, value); else Profile.Put(key, value); }
    public static void SetString(string key, string value)
    { if (LegacyOnly) PlayerPrefs.SetString(key, value); else Profile.Put(key, value); }
    public static void Save()
    { if (LegacyOnly) PlayerPrefs.Save(); else Profile.Save(); }
}

public sealed class JsonGameProfile
{
    private const int Version = 1;
    private const long MaxBytes = 2L * 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false);

    [Serializable] private sealed class Row
    {
        public string key;
        public int kind;
        public int integer;
        public float number;
        public string text;
    }
    [Serializable] private sealed class Document
    {
        public int schema;
        public List<Row> entries;
    }

    private readonly string file, backup, temporary;
    private readonly Dictionary<string, Row> rows = new(StringComparer.Ordinal);
    private bool dirty;
    private bool newerSchema;
    private bool recovered;
    private bool warned;

    public JsonGameProfile(string path)
    {
        file = Path.GetFullPath(path);
        backup = file + ".bak";
        temporary = file + ".tmp";
        var data = Read(file, out newerSchema);
        if (data == null && !newerSchema)
        {
            data = Read(backup, out bool newerBackup);
            newerSchema |= newerBackup;
            recovered = data != null;
        }
        if (data == null) return;
        foreach (var row in data.entries)
            if (row != null && !string.IsNullOrEmpty(row.key) && row.kind >= 1 && row.kind <= 4)
                rows[row.key] = row;
    }

    private static Document Read(string path, out bool future)
    {
        future = false;
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length < 2 || info.Length > MaxBytes) return null;
            var data = JsonUtility.FromJson<Document>(File.ReadAllText(path, Utf8));
            if (data == null) return null;
            future = data.schema > Version;
            return data.schema == Version && data.entries != null ? data : null;
        }
        catch (ArgumentException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public bool Has(string key) => rows.TryGetValue(key, out var r) && r.kind != 4;
    public bool IsDeleted(string key) => rows.TryGetValue(key, out var r) && r.kind == 4;
    public void Delete(string key)
    {
        if (IsDeleted(key)) return;
        rows[key] = new Row { key = key, kind = 4 };
        dirty = true;
    }
    public bool TryInt(string key, out int value)
    {
        bool ok = rows.TryGetValue(key, out var r) && r.kind == 1;
        value = ok ? r.integer : 0; return ok;
    }
    public bool TryFloat(string key, out float value)
    {
        bool ok = rows.TryGetValue(key, out var r) && r.kind == 2;
        value = ok ? r.number : 0f; return ok;
    }
    public bool TryString(string key, out string value)
    {
        bool ok = rows.TryGetValue(key, out var r) && r.kind == 3;
        value = ok ? r.text ?? "" : ""; return ok;
    }
    public void Put(string key, int value)
    {
        if (TryInt(key, out int prior) && prior == value) return;
        rows[key] = new Row { key = key, kind = 1, integer = value };
        dirty = true;
    }
    public void Put(string key, float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return;
        if (TryFloat(key, out float prior) && prior == value) return;
        rows[key] = new Row { key = key, kind = 2, number = value };
        dirty = true;
    }
    public void Put(string key, string value)
    {
        value ??= "";
        if (TryString(key, out string prior) && prior == value) return;
        rows[key] = new Row { key = key, kind = 3, text = value };
        dirty = true;
    }

    public bool Save()
    {
        if (newerSchema) return false; // do not downgrade a newer version's file
        if (!dirty && !recovered) return true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var entries = new List<Row>(rows.Values);
            entries.Sort((a, b) => StringComparer.Ordinal.Compare(a.key, b.key));
            var json = JsonUtility.ToJson(new Document { schema = Version, entries = entries }, true);
            if (Utf8.GetByteCount(json) > MaxBytes) return false;
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = Utf8.GetBytes(json);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (!File.Exists(file)) File.Move(temporary, file);
            // Recover from a previous good backup without replacing it with a corrupted primary.
            else File.Replace(temporary, file, recovered ? null : backup);
            recovered = dirty = warned = false;
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
        {
            if (!warned) Debug.LogWarning("TechnoDeath: профиль не записан (" + e.GetType().Name + "). Старый файл сохранён.");
            warned = true;
            return false;
        }
    }
}
