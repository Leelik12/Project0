using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class BasementRouteTests
{
    private GameObject holder;
    private GameObject quick, service, common, loot, shortGate, longGate;
    private BasementRouteChoice route;

    [SetUp]
    public void AuthorBranches()
    {
        holder = new GameObject("Basement route test");
        route = holder.AddComponent<BasementRouteChoice>();
        quick = Child("quick");
        service = Child("service");
        common = Child("common");
        loot = Child("loot");
        shortGate = Child("short gate");
        longGate = Child("long gate");
        route.serverEnemies = new[] { quick };
        route.serviceEnemies = new[] { service };
        route.serverBarriers = new[] { shortGate };
        route.serviceBarriers = new[] { longGate };
        route.serviceStash = loot;
    }

    [TearDown]
    public void Cleanup() => Object.DestroyImmediate(holder);

    [Test]
    public void BeforeChoosingOnlyCommonTargetsAreCounted()
    {
        Assert.That(route.Selected, Is.EqualTo(BasementRouteChoice.Path.Unchosen));
        CollectionAssert.AreEqual(new[] { common }, route.Roster(new[] { quick, service, common }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AChoiceLocksOutOtherBranchAndLeavesOneSharedGoal(bool longPath)
    {
        var path = longPath ? BasementRouteChoice.Path.Service : BasementRouteChoice.Path.Server;
        Assert.That(route.Select(path), Is.True);
        Assert.That(route.Select(longPath ? BasementRouteChoice.Path.Server : BasementRouteChoice.Path.Service), Is.False);
        CollectionAssert.AreEqual(new[] { longPath ? service : quick, common }, route.Roster(new[] { quick, service, common }));
        Assert.That(quick.activeSelf, Is.EqualTo(!longPath));
        Assert.That(service.activeSelf, Is.EqualTo(longPath));
        Assert.That(loot.activeSelf, Is.EqualTo(longPath));
        Assert.That(shortGate.activeSelf, Is.EqualTo(longPath));
        Assert.That(longGate.activeSelf, Is.EqualTo(!longPath));
        Assert.That(route.AllowsReserveAt(new Vector3(4,0,10)), Is.EqualTo(longPath));
        Assert.That(route.AllowsReserveAt(new Vector3(-4,0,10)), Is.EqualTo(!longPath));
        Assert.That(route.AllowsReserveAt(new Vector3(0,0,21)), Is.True);
    }

    [Test]
    public void ArcadeKeepsOriginalRosterAndBothPhysicalShuttersOpen()
    {
        var setMode = typeof(ArcadeModes).GetProperty(nameof(ArcadeModes.Kind))?.GetSetMethod(true);
        Assert.That(setMode, Is.Not.Null);
        ArcadeKind previous = ArcadeModes.Kind;
        try
        {
            setMode.Invoke(null, new object[] { ArcadeKind.FloorTrial });
            shortGate.SetActive(false);
            longGate.SetActive(false);
            var probe = typeof(BasementRouteChoice).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(probe, Is.Not.Null);
            probe.Invoke(route, null);
            foreach (var actor in new[] { quick, service, common })
                Assert.That(actor.activeSelf, Is.True);
            Assert.That(route.Select(BasementRouteChoice.Path.Server), Is.False);
            Assert.That(shortGate.activeSelf || longGate.activeSelf, Is.False);
            CollectionAssert.AreEqual(new[] { quick, service, common }, route.Roster(new[] { quick, service, common }));

            var arcade = holder.AddComponent<BasementEpisode>();
            var objective = holder.AddComponent<TowerEpisode>();
            var firstDoor = new BasementEpisode.Gate { anchor = shortGate.transform, blocker = shortGate.AddComponent<BoxCollider>() };
            var secondDoor = new BasementEpisode.Gate { anchor = longGate.transform, blocker = longGate.AddComponent<BoxCollider>() };
            arcade.Configure(objective, route, holder.transform, null, null, null, firstDoor, secondDoor, null, null, null);
            var initialize = typeof(BasementEpisode).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(initialize, Is.Not.Null);
            initialize.Invoke(arcade,null);
            Assert.That(arcade.CurrentStep, Is.EqualTo(BasementEpisode.Step.Bypassed));
            Assert.That(firstDoor.IsOpen && secondDoor.IsOpen, Is.True);
            Assert.That(firstDoor.blocker.enabled || secondDoor.blocker.enabled, Is.False);
            Assert.That(arcade.SupportAlive, Is.Zero);
        }
        finally
        {
            setMode.Invoke(null, new object[] { previous });
        }
    }
    private GameObject Child(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(holder.transform);
        return go;
    }
}
