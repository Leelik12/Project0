using UnityEngine;

/// <summary>A directional visual recoil over the live animation; it does not change hitboxes or AI.</summary>
public class EnemyHitReaction : MonoBehaviour
{
    private const float BodyKick = 14f;
    private const float HeadKick = 26f;
    private const float MaxAngle = 32f;
    private const float RecoverSpeed = 10f;
    private const float KickSpeed = 34f;
    private const float Cutoff = 0.02f;

    private Animator rig;
    private BoneLayer spine;
    private BoneLayer chest;
    private BoneLayer head;
    private float bodyTarget;
    private float headTarget;
    private float bodyAngle;
    private float headAngle;
    private Vector3 axis = Vector3.right;

    private struct BoneLayer
    {
        public Transform Bone;
        private Quaternion original;
        private Quaternion written;
        private bool hasWritten;

        public void Clear()
        {
            if (Bone != null && hasWritten)
            {
                Quaternion current = Bone.localRotation;
                // If Animator already wrote a new pose, it owns that pose. Only remove our own previous offset.
                if (Mathf.Abs(Quaternion.Dot(written, current)) >= 0.999999f)
                    Bone.localRotation = original;
            }
            hasWritten = false;
        }

        public void Apply(Vector3 worldAxis, float degrees)
        {
            if (Bone == null || Mathf.Abs(degrees) < Cutoff) return;
            original = Bone.localRotation;
            Bone.rotation = Quaternion.AngleAxis(degrees, worldAxis) * Bone.rotation;
            written = Bone.localRotation;
            hasWritten = true;
        }
    }

    public void Init(Animator animator)
    {
        rig = animator;
        spine.Bone = ChromeRigBones.Get(rig, HumanBodyBones.Spine);
        chest.Bone = ChromeRigBones.Get(rig, HumanBodyBones.Chest);
        if (chest.Bone == spine.Bone)
            chest.Bone = ChromeRigBones.Get(rig, HumanBodyBones.UpperChest);
        if (chest.Bone == spine.Bone) chest.Bone = null;
        head.Bone = ChromeRigBones.Get(rig, HumanBodyBones.Head);
    }

    public void Flinch(Vector3 direction, bool headshot)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = -transform.forward;
        if (direction.sqrMagnitude < 0.001f) direction = Vector3.back;
        axis = Vector3.Cross(Vector3.up, direction.normalized);
        if (axis.sqrMagnitude < 0.001f) axis = Vector3.right;

        bodyTarget = Mathf.Min(Mathf.Max(bodyAngle, bodyTarget) + BodyKick, MaxAngle);
        if (headshot) headTarget = Mathf.Min(Mathf.Max(headAngle, headTarget) + HeadKick, MaxAngle);
    }

    private void LateUpdate()
    {
        // Once the ragdoll takes over, never overwrite a physics-owned transform.
        if (rig == null || !rig.isActiveAndEnabled) return;
        head.Clear();
        chest.Clear();
        spine.Clear();
        if (bodyTarget < Cutoff && headTarget < Cutoff && bodyAngle < Cutoff && headAngle < Cutoff) return;

        float kick = 1f - Mathf.Exp(-KickSpeed * Time.deltaTime);
        float release = Mathf.Exp(-RecoverSpeed * Time.deltaTime);
        bodyAngle = Mathf.Lerp(bodyAngle, bodyTarget, kick);
        headAngle = Mathf.Lerp(headAngle, headTarget, kick);
        bodyTarget *= release;
        headTarget *= release;

        spine.Apply(axis, bodyAngle * (chest.Bone != null ? 0.35f : 1f));
        chest.Apply(axis, bodyAngle * (spine.Bone != null ? 0.65f : 1f));
        head.Apply(axis, headAngle);
    }

    private void OnDisable()
    {
        if (rig == null || !rig.isActiveAndEnabled) return;
        head.Clear();
        chest.Clear();
        spine.Clear();
    }
}
