using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using H=UnityEngine.HumanBodyBones;

/// <summary>Production asset/import/rig contract, distinct from the original Generic compatibility check.</summary>
public sealed class ZeroMixamoHumanoidPlaybackTests
{
    static string Family(string source)
    {
        if(source.Contains("Rifle"))return "Rifle";
        if(source.Contains("Pistol"))return "Pistol";
        return source.EndsWith(" 2")?"Melee2":"Melee1";
    }

    [TestCaseSource(typeof(ZeroMixamoRigTests),nameof(ZeroMixamoRigTests.Names))]
    public void ProductionHumanoidGraphPlaysAndKeepsExistingGrip(string name)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/"+name+".prefab");
        Assert.IsNotNull(prefab);
        var instance=Object.Instantiate(prefab);
        PlayableGraph graph=default;
        try
        {
            var enemy=instance.GetComponentInChildren<EnemyStateManager>(true);
            Assert.IsNotNull(enemy);
            var rig=enemy.animator;var previous=rig.runtimeAnimatorController;
            Assert.IsNotNull(previous);
            var family=Family(previous.name);
            var controller=Resources.Load<RuntimeAnimatorController>("EnemyAnimation/ZeroHuman"+family);
            Assert.IsNotNull(controller,"Humanoid graph asset missing: "+family);
            var clips=controller.animationClips.Distinct().ToArray();
            Assert.That(clips.Length,Is.GreaterThanOrEqualTo(5),name+" lacks movement or combat states");
            Assert.IsTrue(clips.All(c=>c.humanMotion),string.Join(", ",clips.Where(c=>!c.humanMotion).Select(c=>c.name)));

            // Imported combat/foot-contact cues are mechanically significant, not cosmetic.
            var oldEvents=previous.animationClips.SelectMany(AnimationUtility.GetAnimationEvents).Where(e=>!string.IsNullOrEmpty(e.functionName)).Select(e=>e.functionName).Distinct().ToArray();
            var newEvents=clips.SelectMany(AnimationUtility.GetAnimationEvents).Where(e=>!string.IsNullOrEmpty(e.functionName)).Select(e=>e.functionName).Distinct().ToArray();
            CollectionAssert.IsSubsetOf(oldEvents,newEvents,name+" dropped a legacy animation event");

            var gear=enemy.GetComponent<EnemyWeaponController>();
            var hand=ChromeRigBones.Get(rig,H.RightHand);
            var frame=gear?gear.holdAttackPoint:null;
            var frameParent=frame?frame.parent:null;
            var frameLocalPos=frame?frame.localPosition:Vector3.zero;
            var frameLocalRot=frame?frame.localRotation:Quaternion.identity;
            var view=enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var collision=enemy.GetComponentsInChildren<Collider>(true);
            Assert.IsTrue(EnemyLocomotionAnimation.HasHumanoidClips(controller),name+" Humanoid graph failed the install gate");
            EnemyLocomotionAnimation.Install(enemy);
            Assert.AreSame(controller,rig.runtimeAnimatorController,name+" installer fell back instead of selecting the Human graph");
            Assert.IsTrue(rig.isHuman&&rig.avatar.isValid,name+" could not create the full Avatar");
            Assert.AreSame(hand,rig.GetBoneTransform(H.RightHand));
            Assert.IsFalse(rig.applyRootMotion);
            CollectionAssert.AreEqual(view,enemy.GetComponentsInChildren<SkinnedMeshRenderer>(true));
            CollectionAssert.AreEqual(collision,enemy.GetComponentsInChildren<Collider>(true));
            if(frame)
            {
                Assert.AreSame(frame,gear.holdAttackPoint);
                Assert.AreSame(frameParent,frame.parent);
                Assert.AreEqual(frameLocalPos,frame.localPosition);
                Assert.That(Quaternion.Angle(frameLocalRot,frame.localRotation),Is.LessThan(.05f));
                Assert.IsTrue(frame.IsChildOf(hand),name+" attack grip detached from its authored right-hand bone");
            }

            var legL=rig.GetBoneTransform(H.LeftUpperLeg);var legR=rig.GetBoneTransform(H.RightUpperLeg);
            var armL=rig.GetBoneTransform(H.LeftLowerArm);var armR=rig.GetBoneTransform(H.RightLowerArm);
            var joints=new[]{legL,legR,armL,armR,hand,rig.GetBoneTransform(H.Head),rig.GetBoneTransform(H.Chest)};
            float Measure(AnimationClip clip,bool feet)
            {
                graph=PlayableGraph.Create("Project Zero humanoid "+clip.name);
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var motion=AnimationClipPlayable.Create(graph,clip);motion.SetApplyFootIK(false);
                var output=AnimationPlayableOutput.Create(graph,"Humanoid pose",rig);output.SetSourcePlayable(motion);
                var anchor=instance.transform.position;
                graph.Play();graph.Evaluate(.019f*clip.length);
                var first=joints.Select(t=>t.localRotation).ToArray();float max=0f;
                for(int f=0;f<10;f++)
                {
                    graph.Evaluate(.067f*clip.length);
                    int begin=feet?0:2, end=feet?2:joints.Length;
                    for(int i=begin;i<end;i++)max=Mathf.Max(max,Quaternion.Angle(joints[i].localRotation,first[i]));
                }
                Assert.That(Vector3.Distance(anchor,instance.transform.position),Is.LessThan(.02f),name+" applied animation root translation");
                graph.Destroy();graph=default;
                return max;
            }

            var gait=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("walk"));
            var attack=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("attack")||
                c.name.ToLowerInvariant().Contains("firing")||c.name.ToLowerInvariant().Contains("shoot"));
            Assert.IsNotNull(gait,name+" humanoid walk motion missing");
            Assert.IsNotNull(attack,name+" humanoid attack motion missing");
            float legAngle=Measure(gait,true), attackAngle=Measure(attack,false);
            Debug.Log($"HUMANOID | {name} | gait {legAngle:f2}° | attack {attackAngle:f2}° | existing grip {frame}");
            Assert.That(legAngle,Is.GreaterThan(2f),name+" humanoid gait is frozen");
            Assert.That(attackAngle,Is.GreaterThan(.5f),name+" humanoid attack is frozen");
        }
        finally
        {
            if(graph.IsValid())graph.Destroy();
            Object.DestroyImmediate(instance);
        }
    }
}
