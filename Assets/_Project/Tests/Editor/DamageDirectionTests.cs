using NUnit.Framework;
using UnityEngine;

public class DamageDirectionTests
{
    [Test]
    public void UsesHeadYawAndKeepsFrontRearDistinct()
    {
        Assert.That(DamageVignette.Direction(Vector3.forward, Vector3.forward), Is.EqualTo(1));
        Assert.That(DamageVignette.Direction(Vector3.forward, Vector3.right), Is.EqualTo(2));
        Assert.That(DamageVignette.Direction(Vector3.forward, Vector3.back), Is.EqualTo(3));
        Assert.That(DamageVignette.Direction(Vector3.forward, Vector3.left), Is.EqualTo(4));
        Assert.That(DamageVignette.Direction(new Vector3(1f, 8f, 0f), Vector3.right), Is.EqualTo(1));
        Assert.That(DamageVignette.Direction(Vector3.forward, Vector3.up), Is.Zero);
    }
}
