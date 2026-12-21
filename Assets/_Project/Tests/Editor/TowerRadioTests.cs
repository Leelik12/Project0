using NUnit.Framework;
using UnityEngine;

public class TowerRadioTests
{
    [TestCase(EnemyRadio.Cue.Spotted)]
    [TestCase(EnemyRadio.Cue.Reload)]
    [TestCase(EnemyRadio.Cue.Grenade)]
    [TestCase(EnemyRadio.Cue.AllyDown)]
    public void EveryTriggerHasThreeDistinctShortPositionalClips(EnemyRadio.Cue cue)
    {
        AudioClip previous = null;
        for (int i = 0; i < EnemyRadio.VariantCount; i++)
        {
            string id = EnemyRadio.ClipId(cue, i);
            var clip = Resources.Load<AudioClip>(EnemyRadio.Bank + id);
            Assert.NotNull(clip, id);
            Assert.That(clip.channels, Is.EqualTo(1));
            Assert.That(clip.length, Is.InRange(.35f, 1.8f));
            Assert.AreNotSame(previous, clip);
            previous = clip;
        }
    }

    [TestCase(0), TestCase(1), TestCase(2)]
    public void NearbyAlternativesNeverRepeatTheLastVariant(int last)
    {
        int a = EnemyRadio.VariantFromRoll(last, 0);
        int b = EnemyRadio.VariantFromRoll(last, 1);
        Assert.That(a, Is.InRange(0, EnemyRadio.VariantCount - 1));
        Assert.That(b, Is.InRange(0, EnemyRadio.VariantCount - 1));
        Assert.AreNotEqual(last, a);
        Assert.AreNotEqual(last, b);
        Assert.AreNotEqual(a, b);
    }

    [Test]
    public void OnlyNewGrenadeWarningCanCutTheRadioLine()
    {
        Assert.IsTrue(EnemyRadio.Interrupts(EnemyRadio.Cue.Grenade, EnemyRadio.Cue.Reload));
        Assert.IsFalse(EnemyRadio.Interrupts(EnemyRadio.Cue.Grenade, EnemyRadio.Cue.Grenade));
        Assert.IsFalse(EnemyRadio.Interrupts(EnemyRadio.Cue.Reload, EnemyRadio.Cue.Spotted));
        Assert.IsFalse(EnemyRadio.Interrupts(EnemyRadio.Cue.AllyDown, EnemyRadio.Cue.Grenade));
    }

    [Test]
    public void FinalePairsPositionalRotorWithStereoMusicalResolution()
    {
        var rotor = Resources.Load<AudioClip>(EnemyRadio.Bank + AudioTakeover.ImpactId);
        var chord = Resources.Load<AudioClip>(EnemyRadio.Bank + AudioTakeover.ResolutionId);
        Assert.NotNull(rotor);
        Assert.NotNull(chord);
        Assert.AreEqual(1, rotor.channels);
        Assert.AreEqual(2, chord.channels);
        Assert.Greater(chord.length, rotor.length);
    }
}
