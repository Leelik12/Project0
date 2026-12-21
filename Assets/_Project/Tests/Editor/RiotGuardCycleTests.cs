using NUnit.Framework;

/// <summary>Exercise the shield beat independently of an editor scene or fixed frame rate.</summary>
public class RiotGuardCycleTests
{
    [Test]
    public void WarningCannotDeliverDamageEarlyAndHasExposedRecovery()
    {
        var g = new RiotGuardCycle();
        Assert.That(g.StartWindup(10f), Is.True);
        Assert.That(g.CanBlock, Is.True);
        g.Advance(10.3f, true);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Windup));
        g.Advance(10.65f, true);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Commit));
        Assert.That(g.CanBlock, Is.False);
        g.Advance(11.5f, true);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Recovery));
        g.Advance(12.7f, false);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Ready));
        Assert.That(g.CanBlock, Is.True);
    }
    [Test]
    public void LostSightDuringTellCancelsAttackAndStillExposesShield()
    {
        var g = new RiotGuardCycle();
        g.StartWindup(10f);
        g.Advance(10.25f, false);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Recovery));
        Assert.That(g.CanBlock, Is.False);
        Assert.That(g.StartWindup(10.4f), Is.False);
    }
    [Test]
    public void CloseHitsOverloadButDoNotRefundDurabilityOrConsumeDamageWhileOpen()
    {
        var g = new RiotGuardCycle();
        g.Impact(4f, 20f, 150f);
        g.Impact(4.3f, 25f, 150f);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Overload));
        Assert.That(g.CanBlock, Is.False);
        g.Impact(4.8f, 100f, 150f);
        Assert.That(g.Absorbed, Is.EqualTo(45f));
        g.Advance(5.6f, false);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Ready));
        Assert.That(g.Absorbed, Is.EqualTo(45f));
    }
    [Test]
    public void SpacedHitsCoolTheGuardButADepletedShieldNeverRestores()
    {
        var g = new RiotGuardCycle();
        for (int i = 1; i <= 4; i++)
        {
            g.Impact(i * 1.1f, 32f, 150f);
            Assert.That(g.CanBlock, Is.True);
        }
        g.Impact(5.5f, 22f, 150f);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Shattered));
        Assert.That(g.CanBlock, Is.False);
        g.ClearTransient(); g.Advance(100f, true);
        Assert.That(g.StartWindup(100f), Is.False);
        Assert.That(g.Absorbed, Is.EqualTo(150f));
    }
    [Test]
    public void InvalidDamageAndSuspendedActionDoNotLeaveALatentCommit()
    {
        var g = new RiotGuardCycle();
        g.Impact(1f, 0f, 150f);
        g.Impact(1f, float.NaN, 150f);
        g.Impact(1f, float.PositiveInfinity, 150f);
        Assert.That(g.Absorbed, Is.Zero);
        g.StartWindup(2f);
        g.ClearTransient();
        g.Advance(5f, true);
        Assert.That(g.Beat, Is.EqualTo(RiotGuardCycle.GuardBeat.Ready));
    }
}
