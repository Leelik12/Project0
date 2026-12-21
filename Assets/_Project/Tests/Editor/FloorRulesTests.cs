using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class FloorRulesTests
{
    [Test]
    public void EveryRunDealsAllFourHazardsOnceAndContinueDoesNotReroll()
    {
        var openers = new HashSet<FloorRules.Hazard>();
        for (int seed = 1; seed <= 80; ++seed)
        {
            var deck = new HashSet<FloorRules.Hazard>();
            for (int floor = 1; floor <= 4; ++floor)
            {
                var rules = new FloorRules(seed, floor, false);
                Assert.IsTrue(deck.Add(rules.Kind));
                Assert.AreEqual(rules.Kind, new FloorRules(seed, floor, true).Kind);
                Assert.That(rules.ClearBonus, Is.GreaterThan(0));
                if (floor == 1) openers.Add(rules.Kind);
            }
            Assert.That(deck.Count, Is.EqualTo(4));
        }
        Assert.That(openers.Count, Is.EqualTo(4));
    }

    [Test]
    public void DifficultyIsUnchangedAtEntranceAndIncreasesWithDepthWithinCaps()
    {
        for (int floor = 1; floor <= 4; ++floor)
        {
            var n = new FloorRules(14, floor, false); var h = new FloorRules(14, floor, true);
            if (floor == 1)
            {
                Assert.AreEqual(1, n.Health); Assert.AreEqual(1, h.Health);
                Assert.AreEqual(1, n.Spread); Assert.AreEqual(1, h.Spread);
            }
            else
            {
                Assert.That(h.Health, Is.GreaterThan(n.Health));
                Assert.That(h.Spread, Is.LessThan(n.Spread));
                Assert.That(n.Health, Is.GreaterThan(new FloorRules(14, floor - 1, false).Health));
                Assert.That(n.Spread, Is.LessThan(new FloorRules(14, floor - 1, false).Spread));
            }
            Assert.That(h.Health, Is.LessThan(1.37f));
            Assert.That(h.Spread, Is.GreaterThan(.78f));
        }
    }

    [TestCase(0f,"прямо")]
    [TestCase(72f,"вправо")]
    [TestCase(-76f,"влево")]
    [TestCase(-173f,"назад")]
    [TestCase(298f,"влево")]
    public void ExitBearingInPlayerSpace(float degrees, string label)
    {
        Assert.AreEqual(label, FloorRules.Bearing(degrees));
    }

    [Test]
    public void CacheUsesARealRenderedProp()
    {
        var kit = Resources.Load<FloorSupplyKit>("FloorSupplyKit");
        Assert.IsNotNull(kit);
        Assert.IsNotNull(kit.crate);
        Assert.IsNotNull(kit.crate.GetComponentInChildren<MeshRenderer>());
        Assert.IsNotNull(kit.crate.GetComponentInChildren<MeshFilter>().sharedMesh);
    }
}
