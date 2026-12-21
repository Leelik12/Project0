using NUnit.Framework;
using UnityEngine;

public class CyberToolsTests
{
    [Test]
    public void ChargeGestureNeedsNearStartAndContinuousTravelAndDoesNotRepeatOnHeldGrip()
    {
        var gesture = new CommandPulse();
        Assert.That(gesture.Tick(true, true, Vector3.right, Vector3.zero, .01f), Is.False);
        Assert.That(gesture.Tick(true, true, Vector3.zero, Vector3.zero, .01f), Is.False);
        Assert.That(gesture.Tick(true, true, Vector3.right * .08f, Vector3.zero, .03f), Is.False);
        Assert.That(gesture.Tick(true, true, Vector3.right * .16f, Vector3.zero, .03f), Is.True);
        Assert.That(gesture.Tick(true, true, Vector3.zero, Vector3.zero, .03f), Is.False);
        Assert.That(gesture.Tick(true, true, Vector3.right * .08f, Vector3.zero, .03f), Is.False);
        gesture.Tick(false, true, Vector3.zero, Vector3.zero, .01f);
        gesture.Tick(true, true, Vector3.zero, Vector3.zero, .01f);
        Assert.That(gesture.Tick(true, true, Vector3.right * .4f, Vector3.zero, .01f), Is.False);
    }

    [Test]
    public void ThermalPurgeIsManualAndHasCooldown()
    {
        var heat = new EnergyHeat();
        Assert.That(heat.TryPurge(), Is.False);
        for (int i = 0; i < 6; ++i) Assert.That(heat.TryFire(), Is.True);
        Assert.That(heat.Locked, Is.True);
        Assert.That(heat.TryPurge(), Is.True);
        Assert.That(heat.Locked, Is.False);
        Assert.That(heat.Value, Is.LessThan(.1f));
        for (int i = 0; i < 4; ++i) heat.TryFire();
        Assert.That(heat.TryPurge(), Is.False);
        heat.Cool(6f);
        for (int i = 0; i < 3; ++i) heat.TryFire();
        Assert.That(heat.TryPurge(), Is.True);
    }

    [Test]
    public void DeflectionRequiresSlowedTimeAndARealSwing()
    {
        Assert.That(CyberParry.CanDeflect(false, true, 4f), Is.False);
        Assert.That(CyberParry.CanDeflect(true, false, 4f), Is.False);
        Assert.That(CyberParry.CanDeflect(true, true, .1f), Is.False);
        Assert.That(CyberParry.CanDeflect(true, true, 2f), Is.True);
        Assert.That(Vector3.Dot(CyberParry.RedirectDirection(Vector3.forward, Vector3.back), Vector3.back),
            Is.EqualTo(1f).Within(.0001f));
    }

    [Test]
    public void HolstersAreSizedAndDiscDoesNotDamageOnDrops()
    {
        Assert.That(CyberRigTools.PocketFor("Pistol Variant(Clone)"), Is.EqualTo(CarryPocket.Compact));
        Assert.That(CyberRigTools.PocketFor("Gun Variant(Clone)"), Is.EqualTo(CarryPocket.Compact));
        Assert.That(CyberRigTools.PocketFor("Shotgun_default(Clone)"), Is.EqualTo(CarryPocket.Long));
        Assert.That(CyberRigTools.FitsPocket(Vector3.right * .17f, Vector3.zero, CarryPocket.Compact), Is.False);
        Assert.That(CyberRigTools.FitsPocket(Vector3.right * .17f, Vector3.zero, CarryPocket.Long), Is.True);
        Assert.That(ThrowChip.IsThrow(Vector3.down * .3f), Is.False);
        Assert.That(ThrowChip.IsThrow(Vector3.forward * 3f), Is.True);
    }
}
