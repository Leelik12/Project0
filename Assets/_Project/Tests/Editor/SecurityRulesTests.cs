using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class SecurityRulesTests
{
    [Test]
    public void TelegraphRingMatchesDamageAtItsMarkedBoundary()
    {
        Vector3 pad=new Vector3(3,10,-8);
        float r=SecurityRules.OverdriveRadius;
        Assert.IsTrue(SecurityRules.InPulse(pad+new Vector3(r-.01f,0,0),pad,r));
        Assert.IsFalse(SecurityRules.InPulse(pad+new Vector3(r+.01f,0,0),pad,r));
        Assert.IsFalse(SecurityRules.InPulse(pad+new Vector3(0,2.4f,0),pad,r));
        Assert.IsFalse(SecurityRules.InPulse(pad+new Vector3(0,-2.4f,0),pad,r));
        Assert.IsFalse(SecurityRules.InPulse(pad+Vector3.right*.9f,pad,r,SecurityRules.SafeCoreRadius));
        Assert.IsTrue(SecurityRules.InPulse(pad+Vector3.right*1.6f,pad,r,SecurityRules.SafeCoreRadius));
    }

    [Test]
    public void ArmorChangesExactlyAtPhaseTwoAndCoreIsRewarded()
    {
        Assert.AreEqual(1,SecurityRules.Phase(52.01f,100));
        Assert.AreEqual(2,SecurityRules.Phase(52f,100));
        Assert.AreEqual(1,SecurityRules.Phase(52.000004f,100));
        Assert.AreEqual(2,SecurityRules.Phase(51.999996f,100));
        Assert.AreEqual(1,SecurityRules.Phase(197.61f,380));
        Assert.AreEqual(2,SecurityRules.Phase(197.6f,380));
        Assert.AreEqual(2,SecurityRules.Phase(197.59f,380));
        Assert.Less(SecurityRules.DamageMultiplier(true,1,new Vector3(.84f,1.3f,.3f)),1f);
        Assert.Greater(SecurityRules.DamageMultiplier(true,1,new Vector3(0f,1.3f,.3f)),1f);
        Assert.AreEqual(1f,SecurityRules.DamageMultiplier(true,2,new Vector3(.84f,1.3f,.3f)));
        Assert.AreEqual(1f,SecurityRules.DamageMultiplier(false,1,new Vector3(.84f,1.3f,.3f)));
    }

    [Test]
    public void FourthFloorBuildEntryAndTelegraphShaderExist()
    {
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s=>s.enabled && s.path.EndsWith("/"+SecurityEncounter.Floor+".unity")));
        Assert.IsNotNull(Resources.Load<Shader>("ZeroSecuritySignal"));
    }
}
