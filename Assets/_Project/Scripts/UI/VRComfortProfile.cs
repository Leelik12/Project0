using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using XR.Interaction.Toolkit.Samples;

/// <summary>User comfort preferences, deliberately independent of a run restart or a checkpoint.</summary>
public static class VRComfortProfile
{
    private const string Prefix = "TD.Comfort.";
    private static readonly int[] Angles = { 30, 45, 60, 90 };
    private static readonly int[] Speeds = { 60, 80, 100 };
    private static readonly int[] Heights = { 0, 20, 35, 50 };
    public static int SnapAngle => Angles[Index("Angle", 1, Angles.Length)];
    public static int WalkPercent => Speeds[Index("Speed", 2, Speeds.Length)];
    public static float WalkMultiplier => WalkPercent / 100f;
    public static int SeatCentimetres => Heights[Index("Height", 0, Heights.Length)];
    public static bool HitStopEnabled => JsonPrefs.GetInt(Prefix + "HitStop", 0) == 1;
    public static void ToggleHitStop() => JsonPrefs.SetInt(Prefix + "HitStop", HitStopEnabled ? 0 : 1);
    public static bool LeftHanded => JsonPrefs.GetInt(Prefix + "Left", 0) == 1;
    public static void NextAngle() => Next("Angle", 1, Angles.Length);
    public static void NextSpeed() => Next("Speed", 2, Speeds.Length);
    public static void NextHeight() => Next("Height", 0, Heights.Length);
    public static void SwapHands() => JsonPrefs.SetInt(Prefix + "Left", LeftHanded ? 0 : 1);

    private static int Index(string key, int fallback, int count) =>
        Mathf.Clamp(JsonPrefs.GetInt(Prefix + key, fallback), 0, count - 1);

    private static void Next(string key, int fallback, int count) =>
        JsonPrefs.SetInt(Prefix + key, (Index(key, fallback, count) + 1) % count);

    public static void ApplyRig(XROrigin rig)
    {
        foreach (var snap in rig.GetComponentsInChildren<SnapTurnProvider>(true))
            snap.turnAmount = SnapAngle;

        // Both controller managers already own their action sets and exclusion rules. Do not
        // swap physical controller objects, action assets, poses or direct/ray interactors.
        ControllerInputActionManager left = null, right = null;
        foreach (var manager in rig.GetComponentsInChildren<ControllerInputActionManager>(true))
        {
            if (manager.name == "Left Controller") left = manager;
            if (manager.name == "Right Controller") right = manager;
        }
        if (left != null && right != null)
        {
            if (left.smoothMotionEnabled == LeftHanded) left.smoothMotionEnabled = !LeftHanded;
            if (right.smoothMotionEnabled != LeftHanded) right.smoothMotionEnabled = LeftHanded;
        }
        ApplySeatOffset(rig);
    }

    private static void ApplySeatOffset(XROrigin rig)
    {
        // Tracking origin/recenter owns the floor object's Y. Insert an independent offset ABOVE it
        // only for seated players, moving headset, controller and UI rays together exactly once.
        var floor = rig.CameraFloorOffsetObject;
        if (floor == null || floor == rig.gameObject || floor.transform.parent == null) return;
        var parent = floor.transform.parent;
        if (parent.name != "TechnoDeath Seated Offset")
        {
            if (SeatCentimetres == 0) return;
            var anchor = new GameObject("TechnoDeath Seated Offset").transform;
            var index = floor.transform.GetSiblingIndex();
            anchor.SetParent(parent, false);
            anchor.SetSiblingIndex(index);
            floor.transform.SetParent(anchor, false);
            parent = anchor;
        }
        parent.localPosition = Vector3.up * (SeatCentimetres / 100f);
    }
}
