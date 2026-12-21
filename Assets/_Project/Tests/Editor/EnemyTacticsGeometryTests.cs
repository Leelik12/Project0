using NUnit.Framework;
using UnityEngine;

public sealed class EnemyTacticsGeometryTests
{
    private const int WallLayer = 30;
    private const int Mask = 1 << WallLayer;
    private static readonly Vector3 Arena = new(450f, 450f, 450f);
    private GameObject wall;

    [SetUp]
    public void BuildSolidWall()
    {
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.layer = WallLayer;
        wall.transform.position = Arena + Vector3.up;
        wall.transform.localScale = new Vector3(1.7f, 2.2f, .35f);
        Physics.SyncTransforms();
    }

    [TearDown]
    public void RemoveSolidWall() => Object.DestroyImmediate(wall);

    [Test]
    public void AuthoredCoverBlocksCastWhileExposedPointClearsSameWall()
    {
        var target = Arena + new Vector3(0, 1.5f, 3f);
        Assert.IsFalse(CoverPairFinder.Clear(Arena + new Vector3(0, 1.5f, -2f), target, Mask));
        Assert.IsTrue(CoverPairFinder.Clear(Arena + new Vector3(2.2f, 1.5f, -2f), target, Mask));
    }

    [Test]
    public void AChargeCannotPassThroughAWallOrStartInsideIt()
    {
        var target = Arena + new Vector3(0, 1f, 3f);
        Assert.IsFalse(CoverPairFinder.Clear(Arena + Vector3.up, target, Mask, .14f));
        Assert.IsFalse(CoverPairFinder.Clear(Arena + Vector3.up - Vector3.forward, target, Mask, .14f));
        Assert.IsTrue(CoverPairFinder.Clear(Arena + new Vector3(2.8f, 1f, 0), target, Mask, .14f));
    }

    [Test]
    public void CandidateBodyNeedsClearStandingVolume()
    {
        Assert.IsFalse(CoverPairFinder.UsableBody(Arena, Mask));
        Assert.IsTrue(CoverPairFinder.UsableBody(Arena + Vector3.right * 2f, Mask));
    }
}
