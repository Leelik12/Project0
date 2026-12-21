using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class EnemyCampaignBindingTests
{
    [TestCase("TheFirstLevel")]
    [TestCase("Basement")]
    [TestCase("HighFloor")]
    [TestCase("HappyRoomAndSmallBossfight")]
    [TestCase("Atrium")]
    public void CampaignScene_ActualHumanoidInstancesUseTheNewCast(string sceneName)
    {
        string path = "Assets/_Project/Scenes/" + sceneName + ".unity";
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            var enemies = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<EnemyStateManager>(includeInactive: true))
                .ToArray();
            Assert.That(enemies.Length, Is.GreaterThan(0), $"No humanoids on {sceneName}");
            var seen = new HashSet<string>();
            foreach (var enemy in enemies)
            {
                string context = sceneName + " / " + enemy.name;
                Assert.That(enemy.animator, Is.Not.Null, context + ": Animator");
                Assert.That(enemy.agent, Is.Not.Null, context + ": navigation agent");
                Assert.That(enemy.GetComponent<EnemyHealth>(), Is.Not.Null, context + ": health");
                Assert.That(ChromeRigBones.CanMap(enemy.animator), Is.True, context + ": Mixamo rig");
                var original = PrefabUtility.GetCorrespondingObjectFromSource(enemy);
                string identity = original != null
                    ? AssetDatabase.GetAssetPath(original) + "/" + original.name : context;
                // One full skin build per prefab; structural references are checked on all instances.
                if (!seen.Add(identity)) continue;
                Assert.That(ChromeEnemyPresentation.TryApply(enemy, out _), Is.True, context + ": cast");
                Assert.That(enemy.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true)
                    .Count(skin => skin.enabled && skin.sharedMesh != null &&
                                   skin.sharedMesh.name.StartsWith("Street human / ",
                                       System.StringComparison.Ordinal)), Is.EqualTo(1), context + ": visible body");
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
