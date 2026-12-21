using NUnit.Framework;

public class RunProgressionTests
{
    [Test]
    public void KeepTenNewestRunsAndKeepLifetimeRecord()
    {
        string json = "not json";
        for (int i = 0; i < 13; i++)
            json = RunHistory.Add(json, new RunRecord { Floor = 1, Score = i == 0 ? 9000 : i * 100 });
        var runs = RunHistory.Recent(json);
        Assert.That(runs.Count, Is.EqualTo(10));
        Assert.That(runs[0].Score, Is.EqualTo(1200));
        Assert.That(runs[9].Score, Is.EqualTo(300));
        Assert.That(RunHistory.Best(json), Is.EqualTo(9000));
    }

    [Test]
    public void ScoreComboAndChallengeRewardRollBackWithFloor()
    {
        using var sandbox = new GameStateSandbox();
        GameState.ResetRun();
        GameState.RegisterKill();
        GameState.MarkFloorStart();
        GameState.RegisterKill();
        GameState.RunTime += 2f;
        GameState.RegisterKill();
        Assert.That(GameState.RunScore, Is.EqualTo(400));
        Assert.That(GameState.CurrentCombo, Is.EqualTo(2));
        GameState.RunTime += 6f;
        Assert.That(GameState.CurrentCombo, Is.Zero);
        GameState.RegisterKill();
        Assert.That(GameState.RunScore, Is.EqualTo(500));
        GameState.FloorChallengeReward = true;
        GameState.RollbackToFloorStart();
        Assert.That(GameState.RunScore, Is.EqualTo(100));
        Assert.That(GameState.BestCombo, Is.EqualTo(1));
        Assert.That(GameState.FloorChallengeReward, Is.False);
    }

    [Test]
    public void RecordOnlyFinalOutcomeAndRejectDoubleFinish()
    {
        using var sandbox = new GameStateSandbox();
        GameState.RunHistoryJson = null;
        GameState.GameOver = GameState.PlayerLost = false;
        GameState.ResetRun();
        Assert.That(RunHistory.Recent(GameState.RunHistoryJson), Is.Empty);
        GameState.CurrentLevel = 6;
        GameState.RegisterKill();
        Assert.That(GameState.TryFinishRun(won: true), Is.True);
        Assert.That(GameState.TryFinishRun(won: false), Is.False);
        var runs = RunHistory.Recent(GameState.RunHistoryJson);
        Assert.That(runs.Count, Is.EqualTo(1));
        Assert.That(runs[0].Won, Is.True);
        Assert.That(runs[0].Floor, Is.EqualTo(5));
        Assert.That(GameState.LastRun.Score, Is.EqualTo(100));
        Assert.That(GameState.RunScore, Is.Zero);
    }

    [Test]
    public void ChallengeChecksDamageOrElapsedTime()
    {
        var flawless = new FloorChallenge(1, 200f);
        flawless.OnDamage(0f);
        Assert.That(flawless.IsSuccessful(500f), Is.True);
        flawless.OnDamage(.1f);
        Assert.That(flawless.IsSuccessful(500f), Is.False);
        var timed = new FloorChallenge(2, 200f);
        timed.OnDamage(42f);
        Assert.That(timed.IsSuccessful(380f), Is.True);
        Assert.That(timed.IsSuccessful(380.1f), Is.False);
        Assert.That(timed.SecondsLeft(380.1f), Is.Zero);
        var melee = new FloorChallenge(3, 0f, hasMeleeLoadout: true);
        melee.OnDamage(25f);
        Assert.That(melee.IsSuccessful(400f), Is.True);
        melee.OnNonMelee();
        Assert.That(melee.IsSuccessful(400f), Is.False);
    }
}
