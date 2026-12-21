using System;
using System.IO;
using NUnit.Framework;

public class JsonProfileTests
{
    private string dir, file;

    [SetUp]
    public void Prepare()
    {
        dir = Path.Combine(Path.GetTempPath(), "TechnoDeath-profile-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        file = Path.Combine(dir, "profile.json");
    }

    [TearDown]
    public void Cleanup()
    {
        foreach (string local in new[] { file, file + ".bak", file + ".tmp" })
            if (File.Exists(local)) File.Delete(local);
        Directory.Delete(dir);
    }

    [Test]
    public void RoundTripKeepsTypedCampaignSettingsAndUnicode()
    {
        var profile = new JsonGameProfile(file);
        profile.Put("CurrentLevel", 4);
        profile.Put("EnvVolume", .73f);
        profile.Put("RunHistory_v1", "Мегабашня");
        Assert.That(profile.Save(), Is.True);
        profile = new JsonGameProfile(file);
        Assert.That(profile.TryInt("CurrentLevel", out int level) && level == 4, Is.True);
        Assert.That(profile.TryFloat("EnvVolume", out float volume) && volume == .73f, Is.True);
        Assert.That(profile.TryString("RunHistory_v1", out string text) && text == "Мегабашня", Is.True);
    }

    [Test]
    public void RealGameStateMigratesAndNoLongerWritesLegacyCampaign()
    {
        using var sandbox = new GameStateSandbox();
        GameState.ResetRun();
        GameState.RunInProgress = true;
        GameState.ContinueScene = GameState.FirstFloorScene + 1;
        GameState.Eddies = 75;
        GameState.SaveData();
        using (JsonPrefs.UseEditModeProfile(file))
        {
            GameState.Eddies = -1;
            GameState.LoadData();
            Assert.That(GameState.RunInProgress, Is.True);
            Assert.That(GameState.ContinueScene, Is.EqualTo(GameState.FirstFloorScene + 1));
            Assert.That(GameState.Eddies, Is.EqualTo(75));
            GameState.Eddies = 100;
            GameState.SaveData();
            Assert.That(UnityEngine.PlayerPrefs.GetInt("Eddies"), Is.EqualTo(75));
        }
        using (JsonPrefs.UseEditModeProfile(file))
        {
            GameState.Eddies = -1;
            GameState.LoadData();
            Assert.That(GameState.Eddies, Is.EqualTo(100));
            Assert.That(GameState.RunInProgress, Is.True);
        }
    }

    [Test]
    public void RebuildsCorruptPrimaryWithoutDestroyingGoodBackup()
    {
        var profile = new JsonGameProfile(file);
        profile.Put("CurrentLevel", 2);
        Assert.That(profile.Save(), Is.True);
        profile.Put("CurrentLevel", 3);
        Assert.That(profile.Save(), Is.True);
        var backup = File.ReadAllText(file + ".bak");
        File.WriteAllText(file, "truncated");
        profile = new JsonGameProfile(file);
        Assert.That(profile.TryInt("CurrentLevel", out int level) && level == 2, Is.True);
        profile.Put("CurrentLevel", 4);
        Assert.That(profile.Save(), Is.True);
        Assert.That(File.ReadAllText(file + ".bak"), Is.EqualTo(backup));
        Assert.That(new JsonGameProfile(file).TryInt("CurrentLevel", out level) && level == 4, Is.True);
    }

    [Test]
    public void DeletionIsRememberedSoTheOldKeyCannotReturn()
    {
        var profile = new JsonGameProfile(file);
        profile.Delete("Tutorial");
        Assert.That(profile.Save(), Is.True);
        profile = new JsonGameProfile(file);
        Assert.That(profile.Has("Tutorial"), Is.False);
        Assert.That(profile.IsDeleted("Tutorial"), Is.True);
        profile.Put("Tutorial", 3);
        Assert.That(profile.TryInt("Tutorial", out int value) && value == 3, Is.True);
    }

    [Test]
    public void DoesNotOverwriteFutureSchema()
    {
        const string future = "{\"schema\":2,\"entries\":[]}";
        File.WriteAllText(file, future);
        var profile = new JsonGameProfile(file);
        profile.Put("CurrentLevel", 3);
        Assert.That(profile.Save(), Is.False);
        Assert.That(File.ReadAllText(file), Is.EqualTo(future));
    }
}
