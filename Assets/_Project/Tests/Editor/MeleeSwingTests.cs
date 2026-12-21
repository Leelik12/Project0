using NUnit.Framework;

public class MeleeSwingTests
{
    [Test]
    public void SoftContactDoesNotHitAndFastSwingsRespectBaseDamage()
    {
        Assert.That(MeleeWeaponDamage.DamageScale(0f), Is.Zero);
        Assert.That(MeleeWeaponDamage.DamageScale(.5f), Is.Zero);
        Assert.That(MeleeWeaponDamage.DamageScale(2f), Is.InRange(.12f, .8f));
        Assert.That(MeleeWeaponDamage.DamageScale(4.5f), Is.EqualTo(1f));
        Assert.That(MeleeWeaponDamage.DamageScale(15f), Is.EqualTo(1f));
    }
}
