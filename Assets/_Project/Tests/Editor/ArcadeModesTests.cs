using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ArcadeModesTests
{
    [Test]
    public void WavesGrowWithoutUnboundedEnemyPopulation()
    {
        Assert.AreEqual(2, ArcadeModes.WavePopulation(1));
        Assert.Greater(ArcadeModes.WavePopulation(7), ArcadeModes.WavePopulation(1));
        Assert.Greater(ArcadeModes.WaveHealth(7), ArcadeModes.WaveHealth(1));
        for (int wave = 1; wave <= 100; ++wave)
        {
            Assert.That(ArcadeModes.WaveConcurrency(wave), Is.InRange(2,5));
            Assert.GreaterOrEqual(ArcadeModes.WavePopulation(wave), ArcadeModes.WaveConcurrency(wave));
        }
    }

    [Test]
    public void PersonalBestsUseOppositeDirectionsAndSeparateDifficulties()
    {
        Assert.IsTrue(ArcadeModes.Improves(ArcadeKind.FloorTrial, 1111, 1000));
        Assert.IsFalse(ArcadeModes.Improves(ArcadeKind.FloorTrial, 1111, 1111));
        Assert.IsFalse(ArcadeModes.Improves(ArcadeKind.FloorTrial, 0, 0));
        Assert.IsFalse(ArcadeModes.Improves(ArcadeKind.Waves, 5, 3));
        Assert.IsTrue(ArcadeModes.Improves(ArcadeKind.Waves, 5, 6));
        Assert.AreNotEqual(ArcadeModes.RecordKey(ArcadeKind.FloorTrial,1,false), ArcadeModes.RecordKey(ArcadeKind.FloorTrial,2,false));
        Assert.AreNotEqual(ArcadeModes.RecordKey(ArcadeKind.Waves,1,true), ArcadeModes.RecordKey(ArcadeKind.Waves,1,false));
    }

    [Test] public void ClockRetainsSubsecondPerformance()
    {
        Assert.AreEqual(7342, ArcadeModes.Centiseconds(73.42f));
        Assert.AreEqual("01:13.42", ArcadeModes.Clock(7342));
        Assert.AreEqual(0, ArcadeModes.Centiseconds(float.NaN));
    }

    [Test]
    public void DyingInArcadeDoesNotReplaceCampaignSaveOrHistory()
    {
        var scope = new GameStateSandbox();
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        try
        {
            GameState.GameOver = GameState.PlayerLost = false;
            GameState.RunInProgress = true;
            GameState.ContinueScene = GameState.FirstFloorScene + 1;
            GameState.Eddies = 71;
            GameState.ShotsFired = 123;
            GameState.RunHistoryJson = "[]";
            GameState.CurrentGun = 3;
            var summary = GameState.LastRun;
            typeof(ArcadeModes).GetMethod("BeginSession",flags).Invoke(null, new object[]{ArcadeKind.Waves,1});
            Assert.IsTrue(ArcadeModes.Active);
            Assert.AreEqual(0, GameState.Eddies);
            Assert.AreEqual(0, GameState.CurrentGun);
            GameState.RegisterShot();
            GameState.AddEddies(999);
            GameState.SaveData(); // pause, suspend, purchase or explicit save
            Assert.AreEqual(71, PlayerPrefs.GetInt("Eddies"));
            Assert.IsTrue(GameState.TryFinishRun(false));
            Assert.IsFalse(GameState.TryFinishRun(false));
            ArcadeModes.OnMenuAwake();
            GameState.LoadData();
            Assert.IsFalse(ArcadeModes.Active);
            Assert.IsTrue(GameState.RunInProgress);
            Assert.AreEqual(GameState.FirstFloorScene + 1, GameState.ContinueScene);
            Assert.AreEqual(71, GameState.Eddies);
            Assert.AreEqual(123, GameState.ShotsFired);
            Assert.AreEqual("[]", GameState.RunHistoryJson);
            Assert.AreEqual(3, GameState.CurrentGun);
            Assert.AreEqual(summary, GameState.LastRun);
            Assert.IsFalse(GameState.PlayerLost);
        }
        finally
        {
            ArcadeModes.OnMenuAwake();
            typeof(ArcadeModes).GetMethod("ResetStatics",flags).Invoke(null,null);
            scope.Dispose();
        }
    }
}
