using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ChromeEnemyPresentationTests
{
    [TestCase("EnemyKamikaze",ChromeEnemyPresentation.Style.Runner)]
    [TestCase("EnemyShield",ChromeEnemyPresentation.Style.Brute)]
    [TestCase("EnemySniper",ChromeEnemyPresentation.Style.Hunter)]
    [TestCase("EnemyWithMeeleWeapon1",ChromeEnemyPresentation.Style.Runner)]
    [TestCase("EnemyWithPistol1",ChromeEnemyPresentation.Style.Hunter)]
    [TestCase("EnemyWithPistol2",ChromeEnemyPresentation.Style.Hunter)]
    [TestCase("EnemyWithRifle1",ChromeEnemyPresentation.Style.Brute)]
    [TestCase("EnemyWithRifle2",ChromeEnemyPresentation.Style.Brute)]
    [TestCase("EnemyWithRifle3",ChromeEnemyPresentation.Style.Brute)]
    public void OriginalPrefabUsesNewVisualWithoutChangingItsGameplayRig(string asset,ChromeEnemyPresentation.Style expected)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+asset+".prefab");
        Assert.IsNotNull(prefab);
        var instance=Object.Instantiate(prefab);
        try
        {
            var enemy=instance.GetComponentInChildren<EnemyStateManager>(true);
            Assert.IsNotNull(enemy);
            var controller=enemy.animator.runtimeAnimatorController;
            var avatar=enemy.animator.avatar;
            var collision=instance.GetComponentsInChildren<Collider>(true);
            var equipment=instance.GetComponentsInChildren<EnemyGun>(true);
            var legacySkins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x=>x.enabled).ToArray();
            Assert.IsTrue(ChromeEnemyPresentation.TryApply(enemy,out var style));
            Assert.AreEqual(expected,style);
            Assert.IsTrue(legacySkins.All(x=>!x.enabled));
            Assert.AreSame(controller,enemy.animator.runtimeAnimatorController);
            Assert.AreSame(avatar,enemy.animator.avatar);
            CollectionAssert.AreEqual(collision,instance.GetComponentsInChildren<Collider>(true));
            CollectionAssert.AreEqual(equipment,instance.GetComponentsInChildren<EnemyGun>(true));
            var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var newSkin=skins.Single(x=>x.enabled && x.bones.Length>=12);
            StringAssert.StartsWith("Street human / ",newSkin.sharedMesh.name);
            Assert.That(newSkin.sharedMesh.boneWeights.Count(weight=>weight.weight1>.01f),Is.GreaterThan(30));
            Assert.IsTrue(newSkin.sharedMaterials.Any(mat=>mat && mat.GetTexture("_BaseMap")));
            Assert.IsTrue(ChromeEnemyPresentation.TryApply(enemy,out _));
            CollectionAssert.AreEqual(skins,instance.GetComponentsInChildren<SkinnedMeshRenderer>(true));
        }
        finally { Object.DestroyImmediate(instance); }
    }
}
