using NUnit.Framework;

public class EnergyHeatTests
{
    [Test]
    public void SustainedLaserFireLocksAndCoolingRespectsPause()
    {
        var heat = new EnergyHeat();
        for (int i = 0; i < 6; i++) Assert.That(heat.TryFire(), Is.True);
        Assert.That(heat.Locked, Is.True);
        Assert.That(heat.TryFire(), Is.False);
        heat.Cool(0f);
        Assert.That(heat.Value, Is.EqualTo(1f));
        heat.Cool(.5f);
        Assert.That(heat.Locked, Is.True);
        heat.Cool(2.2f);
        Assert.That(heat.Locked, Is.False);
        Assert.That(heat.TryFire(), Is.True);
    }
}
