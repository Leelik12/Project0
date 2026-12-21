using UnityEngine;

/// <summary>Keeps the active prop on its authored hand socket, including while aiming.</summary>
[DefaultExecutionOrder(-50)]
public class EnemyWeaponController : MonoBehaviour
{
    public Transform weapon;
    public Transform holdIdlePoint;
    public Transform holdRunPoint;
    public Transform holdWalkPoint;
    public Transform holdAttackPoint;

    private Transform socket, hand, rightArm, leftArm;
    private Animator rig;
    private EnemyGun gun;
    private Vector3 velocity;
    private Quaternion handBase, rightBase, leftBase;
    private bool posed;
    private float aimBlend;

    private void Awake()
    {
        if (weapon) gun = weapon.GetComponentInChildren<EnemyGun>(true);
        var owner = GetComponent<EnemyStateManager>();
        if (owner) rig = owner.animator;
    }

    private void Update() => RestoreAnimationPose();
    private void OnDisable() => RestoreAnimationPose();

    private void RestoreAnimationPose()
    {
        if (!posed) return;
        posed = false;
        if (hand) hand.localRotation = handBase;
        if (rightArm) rightArm.localRotation = rightBase;
        if (leftArm) leftArm.localRotation = leftBase;
    }

    private void LateUpdate()
    {
        if (!socket || !weapon) return;
        bool attack = socket == holdAttackPoint && gun && gun.isActiveAndEnabled && gun.firePoint &&
            gun.firePoint.IsChildOf(weapon) && rig && rig.isHuman && rig.speed > 0;
        if (!attack)
        {
            aimBlend = 0f;
            weapon.position = Vector3.SmoothDamp(weapon.position, socket.position, ref velocity, .2f);
            weapon.rotation = Quaternion.Lerp(weapon.rotation, socket.rotation, Time.deltaTime * 10f);
            return;
        }

        weapon.SetPositionAndRotation(socket.position, socket.rotation);
        velocity = Vector3.zero;
        if (!gun.TryGetFixedWarningPoint(out var cue))
        {
            aimBlend = 0f;
            return;
        }
        aimBlend = Mathf.MoveTowards(aimBlend, 1f, Time.deltaTime * 14f);
        if (!hand)
        {
            hand = rig.GetBoneTransform(HumanBodyBones.RightHand);
            rightArm = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftArm = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        }
        if (!hand || !rightArm || !socket.IsChildOf(hand)) return;
        Vector3 aim = cue - gun.firePoint.position;
        if (aim.sqrMagnitude < .0001f) return;
        handBase = hand.localRotation;
        rightBase = rightArm.localRotation;
        if (leftArm) leftBase = leftArm.localRotation;
        posed = true;

        // Share the relative change through the shoulders and keep the prop on the grip.
        var upper = Quaternion.Slerp(Quaternion.identity,
            Quaternion.FromToRotation(gun.firePoint.forward, aim), aimBlend * .72f);
        rightArm.rotation = upper * rightArm.rotation;
        if (leftArm) leftArm.rotation = upper * leftArm.rotation;
        weapon.SetPositionAndRotation(socket.position, socket.rotation);

        aim = cue - gun.firePoint.position;
        if (aim.sqrMagnitude > .0001f)
        {
            var wrist = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(gun.firePoint.forward, aim), aimBlend);
            hand.rotation = wrist * hand.rotation;
            weapon.SetPositionAndRotation(socket.position, socket.rotation);
        }
    }

    public void SetHoldIdle() => socket = holdIdlePoint;
    public void SetHoldRun() => socket = holdRunPoint;
    public void SetHoldWalk() => socket = holdWalkPoint;
    public void SetHoldAttack() => socket = holdAttackPoint;
}
