using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Verifies the full Mixamo Avatar and separately proves unchanged Generic fallback motion.</summary>
public sealed class ZeroMixamoRigTests
{
    public static readonly string[] Names =
    {
        "EnemyKamikaze","EnemyShield","EnemySniper","EnemyWithMeeleWeapon1",
        "EnemyWithPistol1","EnemyWithPistol2","EnemyWithRifle1","EnemyWithRifle2","EnemyWithRifle3"
    };

    [TestCaseSource(nameof(Names))]
    public void FullAvatarAndPlayableGenericFallback(string name)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+name+".prefab");
        Assert.IsNotNull(prefab);
        var instance=Object.Instantiate(prefab);
        PlayableGraph graph=default;
        try
        {
            var enemy=instance.GetComponentInChildren<EnemyStateManager>(true);
            Assert.IsNotNull(enemy);
            var rig=enemy.animator;
            Assert.IsTrue(rig);
            var controller=rig.runtimeAnimatorController;
            var colliders=instance.GetComponentsInChildren<Collider>(true);
            var gear=instance.GetComponentsInChildren<EnemyGun>(true);
            var trackedBones=rig.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("mixamorig")).ToArray();
            Assert.That(trackedBones.Length,Is.EqualTo(65));
            Assert.IsTrue(ZeroMixamoRig.TryDescribe(rig,out var description));
            Assert.That(description.human.Length,Is.EqualTo(52),name+" missing Mixamo humanoid mappings");
            Assert.IsTrue(ZeroMixamoRig.TryApply(rig),name+" invalid humanoid avatar");
            Assert.IsTrue(rig.avatar.isValid&&rig.isHuman);
            Assert.IsFalse(rig.applyRootMotion);
            Assert.AreSame(controller,rig.runtimeAnimatorController);
            CollectionAssert.AreEqual(colliders,instance.GetComponentsInChildren<Collider>(true));
            CollectionAssert.AreEqual(gear,instance.GetComponentsInChildren<EnemyGun>(true));
            CollectionAssert.AreEqual(trackedBones,rig.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("mixamorig")).ToArray());
            Assert.AreSame(ChromeRigBones.Get(rig,HumanBodyBones.RightHand),rig.GetBoneTransform(HumanBodyBones.RightHand));
            Assert.NotNull(rig.GetBoneTransform(HumanBodyBones.LeftLittleDistal));
            Assert.NotNull(rig.GetBoneTransform(HumanBodyBones.RightThumbDistal));

            var gait=controller.animationClips.FirstOrDefault(c=>c.length>.25f &&
                (c.name.ToLowerInvariant().Contains("walk")||c.name.ToLowerInvariant().Contains("run")));
            if (!gait) gait=controller.animationClips.Where(c=>c.length>.25f).OrderByDescending(c=>c.length).FirstOrDefault();
            Assert.IsTrue(gait,name+" locomotion clip missing");

            var sample=trackedBones.Where(t=>!t.name.EndsWith("_End")).ToArray();
            float Measure(string label)
            {
                graph=PlayableGraph.Create(label);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var motion=AnimationClipPlayable.Create(graph,gait);
                motion.SetApplyFootIK(false);
                var output=AnimationPlayableOutput.Create(graph,"Generic pose",rig);output.SetSourcePlayable(motion);
                graph.Play();graph.Evaluate(.019f*gait.length);
                var first=sample.Select(t=>t.localRotation).ToArray();
                var angle=0f;
                for(int f=0;f<10;f++)
                {
                    graph.Evaluate(.069f*gait.length);
                    for(int i=0;i<sample.Length;i++)angle=Mathf.Max(angle,Quaternion.Angle(sample[i].localRotation,first[i]));
                }
                graph.Destroy();graph=default;
                return angle;
            }

            var humanAngle=Measure("Sample old Generic clip on Humanoid, diagnosis only");
            rig.avatar=null;
            var genericAngle=Measure("Sample same clip on its original Generic rig");
            Debug.Log($"MIXAMO | {name} | {gait.name} | humanoid={humanAngle:f3}° generic={genericAngle:f3}° | {description.human.Length} mapped");
            Assert.That(genericAngle,Is.GreaterThan(.5f),name+" original generic controller clip is unexpectedly frozen");
        }
        finally
        {
            if(graph.IsValid())graph.Destroy();
            Object.DestroyImmediate(instance);
        }
    }
}
