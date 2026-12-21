using UnityEngine;
using UnityEngine.AI;

/// <summary>Feeds in-place locomotion from actual movement, leaving AI and attack events in control.</summary>
[DefaultExecutionOrder(80)]
[DisallowMultipleComponent]
public sealed class EnemyLocomotionAnimation : MonoBehaviour
{
    private static readonly int MoveBlend = Animator.StringToHash("MoveBlend");
    private const float SpeedDamping = 0.10f;
    private const float RestSpeed = 0.08f;
    private const string ResourceFolder = "EnemyAnimation/";

    private EnemyStateManager owner;
    private Animator animationRig;
    private NavMeshAgent navigation;
    private float lastFootstepAt = float.NegativeInfinity;

    public static void Install(EnemyStateManager enemy)
    {
        if (enemy == null || enemy.animator == null || enemy.agent == null) return;
        var source = enemy.animator.runtimeAnimatorController;
        // Don't replace custom controllers or AnimatorOverrides: they may have their own combat clips.
        if (source == null || source is AnimatorOverrideController) return;

        string resource = source.name switch
        {
            "MeeleSoldierAnimatorContoller 1" or "ZeroMelee1" or "ZeroHumanMelee1" => "Melee1",
            "MeeleSoldierAnimatorContoller 2" or "ZeroMelee2" or "ZeroHumanMelee2" => "Melee2",
            "PistolSoldierAnimatorContoller" or "ZeroPistol" or "ZeroHumanPistol" => "Pistol",
            "RifleSoldierAnimatorContoller" or "ZeroRifle" or "ZeroHumanRifle" => "Rifle",
            _ => null
        };
        if (resource == null) return;
        var replacement = Resources.Load<RuntimeAnimatorController>(ResourceFolder + "Zero" + resource);
        if (replacement == null) return;

        // A Generic clip can resolve none of its transform bindings once a Humanoid Avatar is assigned.
        // Never install the Avatar unless the complete replacement graph has actual muscle tracks.
        var human = Resources.Load<RuntimeAnimatorController>(ResourceFolder + "ZeroHuman" + resource);
        if (HasHumanoidClips(human) && ZeroMixamoRig.TryApply(enemy.animator))
            replacement = human;
        else if (enemy.animator.isHuman)
            return; // A pre-existing custom Avatar must keep its matching controller, not our Generic fallback.

        var driver = enemy.GetComponent<EnemyLocomotionAnimation>();
        if (driver == null) driver = enemy.gameObject.AddComponent<EnemyLocomotionAnimation>();
        driver.owner = enemy;
        driver.animationRig = enemy.animator;
        driver.navigation = enemy.agent;
        // NavMeshAgent owns translation. Even a moving source clip must not translate the NPC a second time.
        driver.animationRig.applyRootMotion = false;
        if (source != replacement) driver.animationRig.runtimeAnimatorController = replacement;
        driver.animationRig.SetFloat(MoveBlend, 0f);
    }

    public static bool HasHumanoidClips(RuntimeAnimatorController candidate)
    {
        if (candidate == null) return false;
        var clips = candidate.animationClips;
        if (clips.Length < 5) return false;
        foreach (var clip in clips)
            if (clip == null || !clip.humanMotion) return false;
        return true;
    }

    private float PlanarSpeed()
    {
        if (navigation == null || !navigation.isActiveAndEnabled || !navigation.isOnNavMesh || navigation.isStopped)
            return 0f;
        Vector3 velocity = navigation.velocity;
        return Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);
    }

    private void Update()
    {
        if (owner == null || !owner.isActiveAndEnabled || animationRig == null || !animationRig.isActiveAndEnabled)
            return;
        if (animationRig.speed <= 0f) return;
        animationRig.SetFloat(MoveBlend, BlendForSpeed(PlanarSpeed(), owner.walkSpeed, owner.runSpeed),
            SpeedDamping, Time.deltaTime);
    }

    public static float BlendForSpeed(float speed, float walk, float run)
    {
        walk = Mathf.Max(RestSpeed + 0.01f, walk);
        run = Mathf.Max(walk + 0.01f, run);
        if (speed <= RestSpeed) return 0f;
        if (speed <= walk) return Mathf.InverseLerp(RestSpeed, walk, speed);
        return 1f + Mathf.InverseLerp(walk, run, speed);
    }

    // Walk and run both send the original contact events while their clips are blended.
    // Suppress stationary/overlaid double-steps, without moving or retiming the authored contacts.
    public bool CanPlayFootstep()
    {
        if (PlanarSpeed() <= RestSpeed || Time.time < lastFootstepAt + 0.18f) return false;
        lastFootstepAt = Time.time;
        return true;
    }
}
