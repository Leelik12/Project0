using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public sealed class FloorCacheSceneTests
{
    [TestCase("TheFirstLevel", 1)]
    [TestCase("Basement", 2)]
    [TestCase("HighFloor", 3)]
    [TestCase("HappyRoomAndSmallBossfight", 4)]
    public void AuthoredFloorHasReachableStableCache(string name, int floor)
    {
        string path = "Assets/_Project/Scenes/" + name + ".unity";
        Scene level = SceneManager.GetSceneByPath(path);
        bool opened = !level.isLoaded;
        if (opened) level = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = level.GetRootGameObjects();
            var manager = roots.SelectMany(g => g.GetComponentsInChildren<LevelManager>()).Single();
            var player = roots.SelectMany(g => g.GetComponentsInChildren<PlayerHealth>()).Single();
            var bake = roots.SelectMany(g => g.GetComponentsInChildren<NavMeshSurface>())
                .Where(s => s.isActiveAndEnabled && s.navMeshData != null).ToArray();
            Assert.That(bake, Is.Not.Empty, "The test requires the floor's actual baked mesh");
            // NavMeshSurface is ExecuteAlways and registers on opening; AddData is idempotent.
            // Closing a scene we opened unregisters its data. A developer's already-open scene is left alone.
            if (opened) foreach (var surface in bake) surface.AddData();
            Physics.SyncTransforms();

            var guards = manager.enemies.Where(g => g != null).Select(g => g.GetComponentInChildren<EnemyHealth>(true)).ToArray();
            var entrance = player.transform.position;
            foreach (int seed in new[] { 198407, 77233, 93671 })
            {
                Assert.That(FloorSupplyCache.TryFindSpot(manager, guards, seed, floor, entrance, out var spot), Is.True,
                    "No clear floor anchor on " + name + " with seed " + seed);
                Assert.That(Vector3.Distance(entrance, spot.Position), Is.GreaterThanOrEqualTo(3.9f),
                    "The crate must not be in the player's spawn");
                var nav = new NavMeshPath();
                Assert.That(NavMesh.CalculatePath(spot.PathStart, spot.PathEnd, NavMesh.AllAreas, nav), Is.True);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, nav.status, "The crate must be on the connected floor");
                Assert.AreEqual(0, level.GetPhysicsScene().OverlapBox(spot.Position + Vector3.up * .39f,
                    new Vector3(.35f, .34f, .35f), new Collider[1], Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "The crate must not clip into walls or props");
                Assert.That(FloorSupplyCache.TryFindSpot(manager, guards, seed, floor, entrance, out var reload), Is.True);
                Assert.AreEqual(spot.Position, reload.Position);
                Assert.AreEqual(spot.LootRoll, reload.LootRoll);
            }
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(level, true);
        }
    }

    [Test]
    public void ResumeKeepsTheHazardButNotUncommittedRewards()
    {
        using var sandbox = new GameStateSandbox();
        const int seed = 984175, creditsAtEntrance = 135;
        GameState.Difficulty = true;
        GameState.RunSeed = seed;
        GameState.CurrentLevel = GameState.FirstFloorScene + 2;
        GameState.Eddies = creditsAtEntrance;
        GameState.HardcoreRun = false;
        GameState.MarkFloorStart();
        var original = new FloorRules(seed, GameState.CurrentFloor, GameState.Difficulty);
        GameState.AddEddies(25 + original.ClearBonus);
        GameState.FloorChallengeReward = true;
        GameState.RollbackToFloorStart();
        GameState.RunInProgress = true;
        GameState.ContinueScene = GameState.CurrentLevel;
        GameState.SaveData();

        GameState.ClearFloorStart();
        GameState.RunSeed = 123;
        GameState.CurrentLevel = GameState.FirstFloorScene;
        GameState.Eddies = 0;
        GameState.RunInProgress = false;
        GameState.LoadData();
        Assert.That(GameState.RunInProgress, Is.True);
        Assert.That(GameState.ContinueScene, Is.EqualTo(GameState.FirstFloorScene + 2));
        Assert.That(GameState.Eddies, Is.EqualTo(creditsAtEntrance));
        Assert.That(GameState.FloorChallengeReward, Is.False);
        Assert.That(GameState.RunSeed, Is.EqualTo(seed));
        var continued = new FloorRules(GameState.RunSeed, GameState.CurrentFloor, GameState.Difficulty);
        Assert.AreEqual(original.Kind, continued.Kind);
        Assert.AreEqual(original.ClearBonus, continued.ClearBonus);
    }
}
