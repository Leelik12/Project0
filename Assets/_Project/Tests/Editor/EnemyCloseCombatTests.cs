using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyCloseCombatTests
{
    private static readonly Vector3 Arena = new(420f, 280f, 610f);
    private readonly List<GameObject> fixtures = new();
    private readonly RaycastHit[] hits = new RaycastHit[12];

    private Transform Block(string name, Vector3 p, Vector3 dimensions, Transform parent = null, bool trigger = false)
    {
        var o = new GameObject(name);
        fixtures.Add(o);
        o.transform.SetParent(parent);
        o.transform.position = p;
        var box = o.AddComponent<BoxCollider>();
        box.size = dimensions;
        box.isTrigger = trigger;
        Physics.SyncTransforms();
        return o.transform;
    }

    [TearDown]
    public void Clean()
    {
        for (int i = fixtures.Count - 1; i >= 0; i--) Object.DestroyImmediate(fixtures[i]);
        fixtures.Clear();
    }

    [Test]
    public void RangeDoesNotReachBetweenStoreysOrBehindTheCommittedHeading()
    {
        Assert.IsTrue(EnemyCloseRules.InEnvelope(new Vector3(.20f, -.55f, 1.15f), Vector3.forward, 1.6f, 40f, 1.14f),
            "A crouching player in front is still in the attack envelope.");
        Assert.IsFalse(EnemyCloseRules.InEnvelope(new Vector3(.20f, 1.36f, 1.15f), Vector3.forward, 1.6f, 40f, 1.14f));
        Assert.IsFalse(EnemyCloseRules.InEnvelope(Vector3.back * .5f, Vector3.forward, 1.6f, 40f, 1.14f));
        Assert.IsFalse(EnemyCloseRules.InEnvelope(Vector3.forward * 1.601f, Vector3.forward, 1.6f, 40f, 1.14f));
    }

    [Test]
    public void SolidCoverBlocksButPreviewTriggersAndOwnOrTargetCollidersDoNot()
    {
        Vector3 from = Arena, to = Arena + Vector3.forward * 1.8f;
        Transform origin = Block("owner", from, Vector3.one * .25f);
        Block("own sleeve", from + Vector3.forward * .25f, Vector3.one * .22f, origin);
        Transform victim = Block("target", to, Vector3.one * .36f);
        Block("zone volume", from + Vector3.forward * .85f, Vector3.one * .3f, trigger: true);
        Assert.IsTrue(EnemyCloseRules.HasClearLine(from, to, origin, victim, 1, hits));

        Transform w = Block("solid thin panel", from + Vector3.forward * .94f, new Vector3(1f, 2f, .035f));
        Assert.IsFalse(EnemyCloseRules.HasClearLine(from, to, origin, victim, 1, hits));
        w.position += Vector3.right * 2f;
        Physics.SyncTransforms();
        Assert.IsTrue(EnemyCloseRules.HasClearLine(from, to, origin, victim, 1, hits));
    }

    [Test]
    public void AttackFrameGateDoesNotLeakIntoWindupRecoveryOrSecondContact()
    {
        const float opens = 2.4f, closes = 2.58f;
        Assert.IsFalse(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Windup, false, 2.45f, opens, closes));
        Assert.IsFalse(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Strike, false, 2.39f, opens, closes));
        Assert.IsTrue(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Strike, false, 2.45f, opens, closes));
        Assert.IsFalse(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Strike, true, 2.45f, opens, closes));
        Assert.IsFalse(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Strike, false, closes, opens, closes));
        Assert.IsFalse(EnemyCloseRules.IsStrikeWindow(EnemyClosePhase.Recovery, false, 2.45f, opens, closes));
    }

    [Test]
    public void CampaignHubAndMenusCannotStartCloseCombat()
    {
        Assert.False(EnemyCloseRules.CombatScene(0));
        Assert.False(EnemyCloseRules.CombatScene(1));
        Assert.True(EnemyCloseRules.CombatScene(GameState.FirstFloorScene));
        Assert.True(EnemyCloseRules.CombatScene(GameState.AtriumScene));
    }

    [Test]
    public void DisposableEditorArenaIsNotConfusedWithShippedNonCombatScenes()
    {
        int firstUnlistedBuildIndex = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
        Assert.That(firstUnlistedBuildIndex, Is.GreaterThan(GameState.AtriumScene));
        Assert.IsTrue(EnemyCloseRules.CombatScene(firstUnlistedBuildIndex));
        Assert.IsFalse(EnemyCloseRules.CombatScene(GameState.UpgradeShopScene));
    }
}

