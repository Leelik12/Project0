using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class AtriumTransferTests
{
    private Scene scene;
    private GameObject root;
    private TowerEpisode gate;
    private AtriumTransfer transfer;
    private AtriumTransfer.Station upper, lower, boarding;
    private Light power;

    [SetUp]
    public void BuildPorts()
    {
        scene = EditorSceneManager.NewPreviewScene();
        root = new GameObject("Atrium transfer test");
        SceneManager.MoveGameObjectToScene(root, scene);
        gate = root.AddComponent<TowerEpisode>();
        transfer = root.AddComponent<AtriumTransfer>();
        upper = Station("Upper", new Vector3(-8f, 3f, 15f), false);
        lower = Station("Lower", new Vector3(8f, 0f, 16f), true);
        boarding = Station("Boarding", new Vector3(2f, 3f, 24f), false);
        power = Child("D9 / practical").AddComponent<Light>();
        gate.Configure("Either route", upper.standingPoint);
        Assert.That(transfer.Bind(gate, upper, lower, boarding, power), Is.True);
    }

    [TearDown]
    public void Dispose()
    {
        if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
    }

    [TestCase(AtriumTransfer.Port.Observation)]
    [TestCase(AtriumTransfer.Port.ReserveFeed)]
    public void EitherActionAloneAuthorizesSharedBoarding(AtriumTransfer.Port route)
    {
        var stand = Stand(route);
        Assert.That(WatchSharedCheckpoint(), Is.False, "Boarding cannot authorize itself.");
        Assert.That(transfer.TryUse(route, stand + 2.4f * Vector3.right), Is.False, "Reject long ray reach.");
        Assert.That(transfer.TryUse(route, stand + 3f * Vector3.up), Is.False, "Reject other deck.");
        Assert.That(transfer.TryUse(route, stand), Is.True);
        Assert.That(transfer.ActiveRoute, Is.EqualTo(route));
        Assert.That(transfer.IsBoarded, Is.False);
        Assert.That(gate.Checkpoint, Is.SameAs(boarding.standingPoint));
        Assert.That(power.enabled, Is.EqualTo(route == AtriumTransfer.Port.ReserveFeed));
        Assert.That(Vector3.Angle(lower.lever.forward,
            Quaternion.Euler(route == AtriumTransfer.Port.ReserveFeed ? -31f : 24f, 0f, 0f) * Vector3.forward), Is.LessThan(.15f));
        Assert.That(transfer.TryUse(route == AtriumTransfer.Port.ReserveFeed ? AtriumTransfer.Port.Observation :
            AtriumTransfer.Port.ReserveFeed, Stand(route == AtriumTransfer.Port.ReserveFeed ?
                AtriumTransfer.Port.Observation : AtriumTransfer.Port.ReserveFeed)), Is.False, "No requirement to backtrack.");
        Assert.That(WatchSharedCheckpoint(), Is.True);
        Assert.That(gate.IsComplete, Is.True);
        Assert.That(boarding.display.text, Does.Contain("PASS VALIDATED"));
        Assert.That(WatchSharedCheckpoint(), Is.False, "Cannot repeat completion.");
    }

    [Test]
    public void InvalidBindingsAndUnavailablePadLeaveTheGateUnchanged()
    {
        var initial = gate.Checkpoint;
        Assert.That(transfer.Bind(gate, upper, upper, boarding, power), Is.False);
        upper.input.enabled = false;
        Assert.That(transfer.TryUse(AtriumTransfer.Port.Observation, upper.standingPoint.position), Is.False);
        Assert.That(transfer.TryUse(AtriumTransfer.Port.None, lower.standingPoint.position), Is.False);
        Assert.That(transfer.TryUse((AtriumTransfer.Port)99, lower.standingPoint.position), Is.False);
        Assert.That(transfer.TryUse(AtriumTransfer.Port.ReserveFeed, new Vector3(float.NaN, 0, 0)), Is.False);
        Assert.That(gate.Checkpoint, Is.SameAs(initial));
        Assert.That(gate.IsComplete, Is.False);
        Assert.That(power.enabled, Is.False);
        Assert.That(transfer.TryUse(AtriumTransfer.Port.ReserveFeed, lower.standingPoint.position), Is.True);
        Assert.That(WatchSharedCheckpoint(), Is.True);
    }

    private Vector3 Stand(AtriumTransfer.Port route) => route == AtriumTransfer.Port.Observation ?
        upper.standingPoint.position : lower.standingPoint.position;
    private bool WatchSharedCheckpoint() => transfer.TryUse(AtriumTransfer.Port.Boarding, boarding.standingPoint.position);
    private GameObject Child(string name)
    {
        var o = new GameObject(name);
        o.transform.SetParent(root.transform, false);
        return o;
    }
    private AtriumTransfer.Station Station(string name, Vector3 p, bool withLever)
    {
        var slab = Child(name + "/Floor").transform;
        slab.position = p;
        var panel = Child(name + "/Pad");
        panel.AddComponent<BoxCollider>();
        var xr = panel.AddComponent<XRSimpleInteractable>();
        var text = new GameObject(name + "/Display", typeof(RectTransform), typeof(TextMeshPro));
        text.transform.SetParent(root.transform, false);
        var signal = Child(name + "/Optic").AddComponent<MeshRenderer>();
        return new AtriumTransfer.Station(xr, slab, text.GetComponent<TextMeshPro>(), signal,
            withLever ? Child(name + "/Lever").transform : null);
    }
}