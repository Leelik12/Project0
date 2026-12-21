using NUnit.Framework;

public sealed class ZeroBossPresentationTests
{
    [TestCase(0,1f)]
    [TestCase(1,.86f)]
    [TestCase(2,.72f)]
    [TestCase(3,.72f)]
    public void ProtectionIsBoundedByLivingRelays(int count,float expected)
    {
        Assert.AreEqual(expected,ZeroBossReinforcement.Resistance(count),.0001f);
    }

    [TestCase(.2f)]
    [TestCase(5f)]
    public void CutIsSmoothAndLate(float duration)
    {
        Assert.AreEqual(0,ZeroBossFinale.CurtainAlpha(0,duration));
        Assert.AreEqual(1,ZeroBossFinale.CurtainAlpha(duration,duration));
        float last=-1;
        for(int i=1;i<=100;i++)
        {
            float a=ZeroBossFinale.CurtainAlpha(i*duration/100,duration);
            Assert.That(a,Is.InRange(0f,1f));Assert.GreaterOrEqual(a,last);last=a;
        }
    }
}
