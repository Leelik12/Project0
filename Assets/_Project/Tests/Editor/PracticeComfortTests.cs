using System.Collections.Generic;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class PracticeComfortTests
{
    private static readonly string[] Keys = {
        "TD.Comfort.Height", "TD.Comfort.Speed", "TD.Comfort.Left", "TD.Comfort.Angle",
        "TD.Tutorial.Disabled.v1", "TD.Tutorial.Practice.v1"
    };
    private readonly Dictionary<string,int> saved = new();
    private readonly List<GameObject> created = new();

    [SetUp]
    public void Start()
    {
        saved.Clear();
        foreach (var k in Keys)
        {
            if (PlayerPrefs.HasKey(k)) saved[k] = PlayerPrefs.GetInt(k);
            PlayerPrefs.DeleteKey(k);
        }
    }

    [TearDown]
    public void Cleanup()
    {
        foreach (var g in created) if (g != null) Object.DestroyImmediate(g);
        created.Clear();
        foreach (var k in Keys)
        {
            if (saved.TryGetValue(k, out int value)) PlayerPrefs.SetInt(k, value);
            else PlayerPrefs.DeleteKey(k);
        }
    }

    private GameObject Make(string n)
    {
        var g = new GameObject(n);
        created.Add(g);
        return g;
    }

    [Test]
    public void PracticeActionsCanBeOutOfOrderAndRepeated()
    {
        var s = PracticeTutorial.Record(PracticeStep.None, PracticeStep.Belt);
        s = PracticeTutorial.Record(s, PracticeStep.Belt);
        Assert.That(s, Is.EqualTo(PracticeStep.Belt));
        foreach (var action in new[] {PracticeStep.Fire, PracticeStep.Reload, PracticeStep.Grab})
            s = PracticeTutorial.Record(s, action);
        Assert.That(s, Is.EqualTo(PracticeStep.All));
    }

    [Test]
    public void ReplayOnlyResetsTutorial_NotComfortOrRun()
    {
        PlayerPrefs.SetInt(Keys[5], (int)PracticeStep.All);
        VRComfortProfile.SwapHands();
        PracticeTutorial.SetHidden(true);
        var floor = GameState.CurrentLevel;
        PracticeTutorial.ResetPractice();
        Assert.That(PracticeTutorial.Hidden, Is.False);
        Assert.That(PracticeTutorial.Progress, Is.EqualTo(PracticeStep.None));
        Assert.That(VRComfortProfile.LeftHanded, Is.True);
        Assert.That(GameState.CurrentLevel, Is.EqualTo(floor));
    }

    [Test]
    public void ComfortDefaultsRespectAuthoredRigAndWalkWraps()
    {
        Assert.That(VRComfortProfile.SnapAngle, Is.EqualTo(45));
        Assert.That(VRComfortProfile.WalkMultiplier, Is.EqualTo(1f));
        Assert.That(VRComfortProfile.SeatCentimetres, Is.Zero);
        Assert.That(VRComfortProfile.LeftHanded, Is.False);
        VRComfortProfile.NextSpeed();
        Assert.That(VRComfortProfile.WalkPercent, Is.EqualTo(60));
        VRComfortProfile.NextSpeed(); VRComfortProfile.NextSpeed();
        Assert.That(VRComfortProfile.WalkMultiplier, Is.EqualTo(1f));
        VRComfortProfile.NextAngle();
        Assert.That(VRComfortProfile.SnapAngle, Is.EqualTo(60));
    }

    [Test]
    public void SeatHeightIsIdempotentKeepsTrackedPoseAndCanReturnToStanding()
    {
        var root = Make("Test rig");
        root.SetActive(false);
        var rig = root.AddComponent<XROrigin>();
        var floor = new GameObject("Camera Offset").transform;
        floor.SetParent(root.transform, false);
        rig.CameraFloorOffsetObject = floor.gameObject;
        var cam = new GameObject("Tracked camera").transform;
        cam.SetParent(floor, false);
        cam.localPosition = new Vector3(.3f, 1.1f, -.05f);
        var pose = cam.localPosition;
        var originalFloor = floor.localPosition;
        VRComfortProfile.ApplyRig(rig);
        Assert.That(floor.parent, Is.SameAs(root.transform));
        VRComfortProfile.NextHeight();
        VRComfortProfile.ApplyRig(rig);
        var offset = floor.parent;
        VRComfortProfile.ApplyRig(rig);
        Assert.That(floor.parent, Is.SameAs(offset));
        Assert.That(offset.localPosition.y, Is.EqualTo(.2f).Within(.0001f));
        Assert.That(cam.localPosition, Is.EqualTo(pose));
        Assert.That(floor.localPosition, Is.EqualTo(originalFloor));
        VRComfortProfile.NextHeight(); VRComfortProfile.NextHeight(); VRComfortProfile.NextHeight();
        VRComfortProfile.ApplyRig(rig);
        Assert.That(offset.localPosition.y, Is.Zero);
    }

    [Test]
    public void TakingMagazineMidMagnetRestoresConstraintsAndDoesNotOwnGrabPose()
    {
        var beltGo = Make("Test belt");
        beltGo.transform.position = new Vector3(1500f, 1000f, 2000f);
        beltGo.AddComponent<BoxCollider>().isTrigger = true;
        var belt = beltGo.AddComponent<BeltStorageXR>();
        var anchor = new GameObject("Slot").transform;
        anchor.SetParent(beltGo.transform, false);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var beltType = typeof(BeltStorageXR);
        beltType.GetField("slotPoints", flags).SetValue(belt, new List<Transform> {anchor});
        beltType.GetField("showSlotHints", flags).SetValue(belt, false);

        // EditMode does not dispatch behaviour messages to non-ExecuteAlways components.
        void InvokeBelt(string method, params object[] parameters)
        {
            var callback = beltType.GetMethod(method, flags);
            Assert.That(callback, Is.Not.Null, method);
            callback.Invoke(belt, parameters);
        }

        InvokeBelt("Awake");
        var mag = Make("Test magazine");
        mag.transform.position = beltGo.transform.position + Vector3.right * .1f;
        mag.tag = "Ammo";
        var collider = mag.AddComponent<BoxCollider>();
        var rb = mag.AddComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotationZ;
        var grab = mag.AddComponent<XRGrabInteractable>();
        Physics.SyncTransforms();
        InvokeBelt("OnTriggerEnter", collider);
        grab.selectExited.Invoke(new SelectExitEventArgs { interactableObject = grab });
        Assert.That(rb.constraints, Is.EqualTo(RigidbodyConstraints.FreezeAll));
        grab.selectEntered.Invoke(new SelectEnterEventArgs { interactableObject = grab });
        Assert.That(rb.constraints, Is.EqualTo(RigidbodyConstraints.FreezeRotationZ));
        Assert.That(rb.isKinematic, Is.False);
        Assert.That(mag.transform.parent, Is.Null);
        mag.transform.position += Vector3.forward;
        var pose = mag.transform.position;
        InvokeBelt("LateUpdate");
        Assert.That(mag.transform.position, Is.EqualTo(pose));
    }
}
