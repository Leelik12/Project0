using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class EntryInspectionAccessTests
{
    private GameObject holder;
    private EntryInspectionAccess access;
    private XRSimpleInteractable inspection, service;

    [SetUp]
    public void BuildPanelPair()
    {
        holder = new GameObject("Entry inspection test");
        var manager = holder.AddComponent<XRInteractionManager>();
        access = holder.AddComponent<EntryInspectionAccess>();
        inspection = Panel("Inspection", manager);
        service = Panel("Service", manager);
    }

    [TearDown]
    public void CleanUp() => Object.DestroyImmediate(holder);

    [TestCase(EntryInspectionAccess.Route.Inspection)]
    [TestCase(EntryInspectionAccess.Route.Service)]
    public void FirstXrSelectCompletesImmediatelyAndCannotBeOverridden(EntryInspectionAccess.Route winner)
    {
        Assert.That(access.Bind(inspection, service), Is.True);
        int notifications = 0;
        var loser = winner == EntryInspectionAccess.Route.Inspection
            ? EntryInspectionAccess.Route.Service : EntryInspectionAccess.Route.Inspection;
        access.Completed += route =>
        {
            Assert.That(route, Is.EqualTo(winner));
            Assert.That(access.Selected, Is.EqualTo(winner));
            Assert.That(access.TryComplete(loser), Is.False, "re-entrant callback must not change the result");
            notifications++;
        };
        var first = winner == EntryInspectionAccess.Route.Inspection ? inspection : service;
        var second = first == inspection ? service : inspection;

        first.selectEntered.Invoke(new SelectEnterEventArgs());
        second.selectEntered.Invoke(new SelectEnterEventArgs());
        first.selectEntered.Invoke(new SelectEnterEventArgs());

        Assert.That(notifications, Is.EqualTo(1));
        Assert.That(access.Selected, Is.EqualTo(winner));
        Assert.That(access.Bind(service, inspection), Is.False);
    }

    [Test]
    public void MissingDuplicateOrInvalidBindingsDoNotCompleteAndValidRebindRemovesOldListeners()
    {
        Assert.That(access.TryComplete(EntryInspectionAccess.Route.Inspection), Is.False);
        inspection.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(access.Bind(inspection, inspection), Is.False);
        Assert.That(access.Bind(inspection, null), Is.False);
        Assert.That(access.Selected, Is.EqualTo(EntryInspectionAccess.Route.None));

        Assert.That(access.Bind(inspection, service), Is.True);
        var replacement = Panel("Backup", holder.GetComponent<XRInteractionManager>());
        Assert.That(access.Bind(replacement, service), Is.True);
        inspection.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(access.TryComplete((EntryInspectionAccess.Route)99), Is.False);
        Assert.That(access.Selected, Is.EqualTo(EntryInspectionAccess.Route.None));
        replacement.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(access.Selected, Is.EqualTo(EntryInspectionAccess.Route.Inspection));
    }

    [Test]
    public void DisabledControllerOrPanelDoesNotCompleteAndOtherPanelCanStillBeUsed()
    {
        Assert.That(access.Bind(inspection, service), Is.True);
        access.enabled = false;
        inspection.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(access.Selected, Is.EqualTo(EntryInspectionAccess.Route.None));
        access.enabled = true;
        inspection.gameObject.SetActive(false);
        Assert.That(access.TryComplete(EntryInspectionAccess.Route.Inspection), Is.False);
        Assert.That(access.TryComplete(EntryInspectionAccess.Route.Service), Is.True);
    }

    [Test]
    public void DecorativeLeavesMoveIndependentlyAndPhysicsObjectsNeverMove()
    {
        var left = Visual("Left leaf", new Vector3(-.2f, 0f, 0f));
        var right = Visual("Right leaf", new Vector3(.2f, 0f, 0f));
        var blocking = Visual("Collider below the shutter", Vector3.up);
        var rail = new GameObject("Hidden rail");
        rail.transform.SetParent(blocking, false);
        rail.AddComponent<BoxCollider>().enabled = false;
        rail.SetActive(false);
        var obstacle = Visual("NavMesh obstruction", Vector3.up);
        obstacle.gameObject.AddComponent<NavMeshObstacle>();

        Assert.That(access.Bind(inspection, service, new[]
        {
            new EntryInspectionAccess.DecorativeShutter(left, Vector3.left),
            new EntryInspectionAccess.DecorativeShutter(right, Vector3.right),
            new EntryInspectionAccess.DecorativeShutter(right, Vector3.up), // duplicate is ignored
            new EntryInspectionAccess.DecorativeShutter(blocking, Vector3.forward),
            new EntryInspectionAccess.DecorativeShutter(obstacle, Vector3.forward),
            new EntryInspectionAccess.DecorativeShutter(holder.transform, Vector3.up),
        }, 0f), Is.True);
        Assert.That(access.TryComplete(EntryInspectionAccess.Route.Inspection), Is.True);

        Assert.That(left.localPosition.x, Is.EqualTo(-1.2f).Within(.0001f));
        Assert.That(right.localPosition.x, Is.EqualTo(1.2f).Within(.0001f));
        Assert.That(right.localPosition.y, Is.Zero);
        Assert.That(blocking.localPosition, Is.EqualTo(Vector3.up));
        Assert.That(obstacle.localPosition, Is.EqualTo(Vector3.up));
        Assert.That(holder.transform.position, Is.EqualTo(Vector3.zero));
    }

    [Test]
    public void NonFiniteTravelAndWorldScaledOvertravelAreIgnored()
    {
        var tooFar = Visual("Overtravel", Vector3.zero);
        var nan = Visual("Invalid travel", Vector3.zero);
        holder.transform.localScale = Vector3.one * 2f;
        Assert.That(access.Bind(inspection, service, new[]
        {
            new EntryInspectionAccess.DecorativeShutter(tooFar, Vector3.right * 2f),
            new EntryInspectionAccess.DecorativeShutter(nan, new Vector3(float.NaN, 0f, 0f))
        }, 0f), Is.True);

        Assert.That(access.TryComplete(EntryInspectionAccess.Route.Service), Is.True);
        Assert.That(tooFar.localPosition, Is.EqualTo(Vector3.zero));
        Assert.That(nan.localPosition, Is.EqualTo(Vector3.zero));
    }

    private XRSimpleInteractable Panel(string name, XRInteractionManager manager)
    {
        var go = new GameObject(name);
        go.transform.SetParent(holder.transform, false);
        go.AddComponent<BoxCollider>();
        var xr = go.AddComponent<XRSimpleInteractable>();
        xr.interactionManager = manager;
        return xr;
    }

    private Transform Visual(string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(holder.transform, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshRenderer>();
        return go.transform;
    }
}
