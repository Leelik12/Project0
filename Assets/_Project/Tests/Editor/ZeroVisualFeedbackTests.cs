using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ZeroVisualFeedbackTests
{
    [TestCase("Pipe1 (2)",ZeroSurfaceKind.Metal)]
    [TestCase("MetalRoofs",ZeroSurfaceKind.Metal)]
    [TestCase("glass_panel",ZeroSurfaceKind.Glass)]
    [TestCase("plywood_planks",ZeroSurfaceKind.Wood)]
    [TestCase("ASphalt",ZeroSurfaceKind.Concrete)]
    public void SurfaceNamesHavePredictablePriority(string name, ZeroSurfaceKind expected)
    {
        Assert.IsTrue(ZeroSurfaceTag.TryName(name,out var actual));
        Assert.AreEqual(expected,actual);
    }

    [Test]
    public void EnemyChildColliderWinsOverItsMaterialOrName()
    {
        var root=new GameObject("enemy");
        try {
            root.AddComponent<EnemyHealth>();
            var hand=new GameObject("MetalArm"); hand.transform.SetParent(root.transform);
            var col=hand.AddComponent<BoxCollider>();
            Assert.AreEqual(ZeroSurfaceKind.Cyber,ZeroSurfaceTag.Classify(col));
        } finally { Object.DestroyImmediate(root); }
    }

    [TestCase("TheFirstLevel",true)]
    [TestCase("Basement",true)]
    [TestCase("HighFloor",true)]
    [TestCase("HappyRoomAndSmallBossfight",true)]
    [TestCase("BossFight",true)]
    [TestCase("Lobby",false)]
    [TestCase("LobbyScene",false)]
    public void OnlyCombatFloorsReceiveComfortRangeGrade(string scene,bool expected)
    {
        Assert.AreEqual(expected,ZeroFloorGrade.Settings(scene,out var tint,out var contrast,out var sat,out var glow));
        Assert.GreaterOrEqual(Mathf.Min(tint.r,tint.g,tint.b),.85f);
        Assert.That(contrast,Is.InRange(0f,10f));Assert.That(sat,Is.InRange(-12f,6f));Assert.That(glow,Is.InRange(0f,.2f));
    }

    [TestCase("ZeroHoloCard")]
    [TestCase("ZeroFxSprite")]
    [TestCase("ZeroDissolve")]
    public void FeedbackShadersArePackagedAndImportWithoutErrors(string resource)
    {
        var shader=Resources.Load<Shader>(resource);Assert.NotNull(shader);
        Assert.IsFalse(ShaderUtil.ShaderHasError(shader),resource+" import reported an error.");
    }
}
