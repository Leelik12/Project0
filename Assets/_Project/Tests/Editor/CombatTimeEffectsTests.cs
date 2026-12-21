using NUnit.Framework;

public class CombatTimeEffectsTests
{
    [Test]
    public void ResolvesIndependentEffectsWithoutStackingOrFreezing()
    {
        var effects = new CombatTimeEffects();
        effects.TriggerImpact();
        Assert.That(effects.Scale(false, 0f, false), Is.EqualTo(.35f));
        Assert.That(effects.TriggerReflex(), Is.True);
        Assert.That(effects.Scale(false, 0f, false), Is.EqualTo(.52f));
        Assert.That(effects.Scale(true, .2f, false), Is.EqualTo(.2f));
        Assert.That(effects.Scale(true, .2f, true), Is.Zero);
        effects.Tick(1.05f);
        Assert.That(effects.Scale(false, 0f, false), Is.EqualTo(1f));
        Assert.That(effects.TriggerReflex(), Is.False);
        effects.Tick(19f);
        Assert.That(effects.TriggerReflex(), Is.True);
    }
}
