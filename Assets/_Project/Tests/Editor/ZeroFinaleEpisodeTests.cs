using NUnit.Framework;
using UnityEngine;

public sealed class ZeroFinaleEpisodeTests
{
    [TestCase(0)]
    [TestCase(1)]
    public void EitherPanelOpensCoolingAndLocksTheChoice(int slot)
    {
        var p=new K04ServiceProgress();
        Assert.That(p.ReleasePhaseTwo);
        Assert.That(p.Acknowledge(slot),Is.False);
        p.Begin();
        Assert.That(p.ReleasePhaseTwo,Is.False);
        Assert.That(p.Acknowledge(-1),Is.False);
        Assert.That(p.Acknowledge(2),Is.False);
        Assert.That(p.Acknowledge(slot));
        Assert.That(p.SelectedPanel,Is.EqualTo(slot));
        Assert.That(p.Has(slot));
        Assert.That(p.Has(1-slot),Is.False);
        Assert.That(p.Acknowledge(1-slot),Is.False);
        Assert.That(p.Manual && p.Finished && p.ReleasePhaseTwo);
    }

    [Test]
    public void ABlockedPanelCannotLockCombatOrTheExit()
    {
        var p=new K04ServiceProgress();p.Begin();
        p.Advance(float.PositiveInfinity);p.Advance(float.NaN);p.Advance(-200);
        p.Advance(K04ServiceEpisode.LiveWindow-.5f);
        Assert.That(p.ReleasePhaseTwo,Is.False);
        p.Advance(.5f);
        Assert.That(p.ReleasePhaseTwo);
        Assert.That(p.Finished,Is.False);
        p.Advance(K04ServiceEpisode.MaximumWindow-K04ServiceEpisode.LiveWindow);
        Assert.That(p.Finished);
        Assert.That(p.Acknowledge(1),Is.False);
        Assert.That(p.Manual,Is.False);
    }

    [Test]
    public void AFailedSetupDoesNotArmAfterFailingOpen()
    {
        var p=new K04ServiceProgress();p.ForceSafe();p.Begin();
        Assert.That(p.ReleasePhaseTwo && p.Finished);
        Assert.That(p.Acknowledge(0),Is.False);
    }

    [TestCase(3.49f,0f,false)]
    [TestCase(3.50f,0f,true)]
    [TestCase(7f,2.65f,true)]
    [TestCase(7f,2.66f,false)]
    [TestCase(25.01f,0f,false)]
    public void AuthoredRelaySitesRejectFootProximityOtherFloorsAndFarSpawns(float x,float y,bool expected)
    {
        Assert.That(RoofServiceApproaches.AcceptDistance(Vector3.zero,new Vector3(x,y,0)),Is.EqualTo(expected));
    }
}

