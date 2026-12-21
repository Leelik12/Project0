using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public sealed class EnemyAnimationControllerTests
{
    private const string Source = "Assets/ThirdParty/Animation/AnimationContoller/";
    private const string Runtime = "Assets/_Project/Resources/EnemyAnimation/Zero";

    [TestCase("MeeleSoldierAnimatorContoller 1", "Melee1")]
    [TestCase("MeeleSoldierAnimatorContoller 2", "Melee2")]
    [TestCase("PistolSoldierAnimatorContoller", "Pistol")]
    [TestCase("RifleSoldierAnimatorContoller", "Rifle")]
    public void ControllerKeepsAuthoredClipsAndTransitions(string originalName, string graphName)
    {
        var original = AssetDatabase.LoadAssetAtPath<AnimatorController>(Source + originalName + ".controller");
        var graph = AssetDatabase.LoadAssetAtPath<AnimatorController>(Runtime + graphName + ".controller");
        Assert.That(original, Is.Not.Null);
        Assert.That(graph, Is.Not.Null);
        Assert.That(Resources.Load<RuntimeAnimatorController>("EnemyAnimation/Zero" + graphName), Is.EqualTo(graph));
        CollectionAssert.AreEquivalent(original.animationClips.Distinct(), graph.animationClips.Distinct());
        var machine = graph.layers[0].stateMachine;
        Assert.That(machine.defaultState.name, Is.EqualTo("Locomotion"));
        Assert.That(machine.defaultState.motion, Is.InstanceOf<BlendTree>());
        var tree = (BlendTree)machine.defaultState.motion;
        Assert.That(tree.blendParameter, Is.EqualTo("MoveBlend"));
        CollectionAssert.AreEqual(new[] { 0f, 1f, 2f }, tree.children.Select(child => child.threshold));
        Assert.That(tree.children.Select(child => child.motion.name), Has.All.Not.Empty);
        var attack = machine.states.Single(child => child.state.name == "Attack").state;
        var death = machine.states.Single(child => child.state.name == "Death").state;
        Assert.That(((AnimationClip)attack.motion).isLooping, Is.True);
        Assert.That(((AnimationClip)death.motion).isLooping, Is.False);
        Assert.That(machine.defaultState.transitions.Single().destinationState, Is.EqualTo(attack));
        Assert.That(machine.defaultState.transitions.Single().hasExitTime, Is.False);
        Assert.That(attack.transitions.Single().destinationState, Is.EqualTo(machine.defaultState));
        Assert.That(attack.transitions.Single().hasExitTime, Is.False);
        Assert.That(machine.anyStateTransitions.Single().destinationState, Is.EqualTo(death));
        Assert.That(death.transitions, Is.Empty);

        // These are the same AnimationClip objects, including the Unity importer events.
        var events = AnimationUtility.GetAnimationEvents((AnimationClip)attack.motion).Select(e => e.functionName);
        if (graphName == "Pistol" || graphName == "Rifle") CollectionAssert.Contains(events, "Shoot");
        CollectionAssert.Contains(events, "CheckConditions");
    }

    [TestCase("Melee1")]
    [TestCase("Melee2")]
    [TestCase("Pistol")]
    [TestCase("Rifle")]
    public void HumanoidSidecarKeepsNamesAndEvents(string graphName)
    {
        var generic = Resources.Load<RuntimeAnimatorController>("EnemyAnimation/Zero" + graphName);
        var humanoid = Resources.Load<RuntimeAnimatorController>("EnemyAnimation/ZeroHuman" + graphName);
        Assert.That(generic, Is.Not.Null);
        Assert.That(EnemyLocomotionAnimation.HasHumanoidClips(humanoid), Is.True,
            "The entire graph must use imported Humanoid tracks before a gameplay Avatar is assigned.");
        CollectionAssert.AreEquivalent(generic.animationClips.Select(clip => clip.name),
            humanoid.animationClips.Select(clip => clip.name));
        foreach (var clip in humanoid.animationClips)
        {
            var original = generic.animationClips.First(c => c.name == clip.name);
            Assert.That(clip.isLooping, Is.EqualTo(original.isLooping));
            Assert.That(clip.length, Is.EqualTo(original.length).Within(0.035f));
            var expected = AnimationUtility.GetAnimationEvents(original);
            var events = AnimationUtility.GetAnimationEvents(clip);
            Assert.That(events.Length, Is.EqualTo(expected.Length));
            for (int i = 0; i < events.Length; i++)
            {
                Assert.That(events[i].functionName, Is.EqualTo(expected[i].functionName));
                Assert.That(events[i].time, Is.EqualTo(expected[i].time).Within(0.001f));
            }
        }
    }

    [TestCase(-1f, 0f)]
    [TestCase(0.02f, 0f)]
    [TestCase(1.04f, 0.5f)]
    [TestCase(2f, 1f)]
    [TestCase(3f, 1.5f)]
    [TestCase(4f, 2f)]
    [TestCase(9f, 2f)]
    public void LocomotionUsesActualTravelSpeed(float speed, float result)
    {
        Assert.That(EnemyLocomotionAnimation.BlendForSpeed(speed, 2f, 4f), Is.EqualTo(result).Within(0.0001f));
    }
}
