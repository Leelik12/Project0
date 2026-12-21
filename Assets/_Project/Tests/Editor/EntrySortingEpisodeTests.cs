using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object=UnityEngine.Object;

public sealed class EntrySortingEpisodeTests
{
    private GameObject holder;
    private EntrySortingEpisode logic;
    private TowerEpisode tower;
    private XRSimpleInteractable inspection, service, relay;
    private XRGrabInteractable token, decoy;
    private EntryCassetteSocket dock;
    private EntrySortingEpisode.Counter a, b;
    private Transform home;
    private XRInteractionManager interaction;

    [SetUp]
    public void BuildEpisode()
    {
        holder = new GameObject("Entry sorting tests");
        interaction = holder.AddComponent<XRInteractionManager>();
        tower = holder.AddComponent<TowerEpisode>();
        logic = holder.AddComponent<EntrySortingEpisode>();
        var choose = holder.AddComponent<EntryInspectionAccess>();
        inspection = Panel("Inspection", holder.transform);
        service = Panel("Service", holder.transform);
        relay = Panel("Relay", holder.transform);
        Assert.That(choose.Bind(inspection, service), Is.True);
        token = Grab("Scan cassette");
        decoy = Grab("Wrong item");
        home = Child("Home", holder.transform).transform;
        var dockObj = Child("Accepted cassette only", holder.transform);
        dockObj.AddComponent<BoxCollider>().isTrigger = true;
        dock = dockObj.AddComponent<EntryCassetteSocket>();
        dock.interactionManager = interaction;
        a = Counter("CLAIM A", new Vector3(8,0,9));
        b = Counter("DISPATCH B", new Vector3(-5,0,12));
        tower.Configure(EntrySortingEpisode.InitialObjective, inspection.transform);
        logic.Configure(tower,choose,inspection,service,token,home,dock,relay,a,b,inspection.transform,null,null,null);
    }

    [TearDown]
    public void CleanUp() => Object.DestroyImmediate(holder);

    [Test]
    public void InspectionNeedsTheRealCassetteAndChosenEncounter()
    {
        inspection.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.ScanCassette));
        Assert.That(tower.IsComplete, Is.False);
        Assert.That(tower.Checkpoint, Is.EqualTo(home));
        Assert.That(token.gameObject.activeSelf, Is.True);
        Assert.That(logic.ReleaseBypassRelay(), Is.False);
        Assert.That(dock.Accepts(decoy), Is.False);
        Assert.That(logic.TryReadCassette(decoy), Is.False);
        token.transform.position = Vector3.one * 7f;
        Assert.That(logic.ReissueCassette(), Is.True);
        Assert.That(token.transform.position, Is.EqualTo(home.position));
        Assert.That(dock.Accepts(token), Is.True);
        Assert.That(logic.TryReadCassette(token), Is.True);
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Encounter));
        Assert.That(a.station.activeSelf, Is.True);
        Assert.That(b.station.activeSelf, Is.False);
        Assert.That(a.guardRoot.transform.position, Is.EqualTo(a.guardSpawn.position));
        Assert.That(b.guardRoot, Is.Null);
        Assert.That(logic.TryReadCassette(token), Is.False);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Inspection), Is.False);
        GameEvents.RaiseEnemyKilled(b.guardPrefab.GetComponent<EnemyHealth>());
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Encounter),
            "An unrelated elimination must not unlock this station.");
        GameEvents.RaiseEnemyKilled(a.guard);
        Assert.That(tower.Checkpoint, Is.EqualTo(a.release.transform));
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Claim));
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Service), Is.False);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Inspection), Is.True);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Inspection), Is.False);
        Assert.That(tower.IsComplete, Is.True);
    }

    [Test]
    public void ServiceManualReleaseUncoversOnlyTheServiceEncounter()
    {
        service.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.BypassRelay));
        Assert.That(tower.Checkpoint, Is.EqualTo(relay.transform));
        Assert.That(token.gameObject.activeSelf, Is.False);
        Assert.That(dock.gameObject.activeSelf, Is.False);
        Assert.That(logic.TryReadCassette(token), Is.False);
        Assert.That(logic.ReissueCassette(), Is.False);
        inspection.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(logic.Route, Is.EqualTo(EntryInspectionAccess.Route.Service));
        relay.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Encounter));
        Assert.That(a.guardRoot, Is.Null);
        Assert.That(b.guardRoot.transform.position, Is.EqualTo(b.guardSpawn.position));
        Assert.That(a.station.activeSelf, Is.False);
        Assert.That(b.station.activeSelf, Is.True);
        Assert.That(logic.ReleaseBypassRelay(), Is.False);
        GameEvents.RaiseEnemyKilled(b.guard);
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Claim));
        Assert.That(tower.Checkpoint, Is.EqualTo(b.release.transform));
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Inspection), Is.False);
        b.release.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(tower.IsComplete, Is.True);
    }

    [Test]
    public void RemovingAllOtherGuardsOrPressingReleaseEarlyCannotSkipTheEpisode()
    {
        GameEvents.RaiseEnemyKilled(a.guardPrefab.GetComponent<EnemyHealth>());
        Assert.That(logic.CurrentStep, Is.EqualTo(EntrySortingEpisode.Step.Choose));
        Assert.That(logic.ReleaseBypassRelay(), Is.False);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Inspection), Is.False);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Service), Is.False);
        Assert.That(tower.IsConfigured, Is.True);
        Assert.That(tower.IsComplete, Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ExpandedHallNeedsBothThreatsAndPromotesWatchOnLossOfLaneResponder(bool laneGuardFirst)
    {
        var hall=holder.AddComponent<EntrySortingHall>();
        var main=Child("Intake lane",holder.transform);
        var side=Child("Baggage flank",holder.transform);
        var beacon=Child("Watch post marker",holder.transform);
        var post=Child("Overwatch foothold",holder.transform).transform;
        post.position=new Vector3(15,0,14);
        var watchPrefab=Child("Watch prefab",holder.transform);
        watchPrefab.AddComponent<EnemyHealth>();
        hall.Configure(watchPrefab,post,main.transform,side.transform,main,side,beacon,null);
        logic.ConfigureHall(hall);

        service.selectEntered.Invoke(new SelectEnterEventArgs());
        Assert.That(logic.ReleaseBypassRelay(),Is.True);
        Assert.That(hall.Overwatch,Is.Not.Null);
        Assert.That(hall.Overwatch.transform.position,Is.EqualTo(post.position));
        Assert.That(main.activeSelf,Is.False);
        Assert.That(side.activeSelf,Is.True);
        Assert.That(logic.CurrentStep,Is.EqualTo(EntrySortingEpisode.Step.Encounter));

        // Simulate the EnemyHealth death notifications without recording test kills in GameState.
        var first=laneGuardFirst?b.guard:hall.Overwatch;
        var last=laneGuardFirst?hall.Overwatch:b.guard;
        GameEvents.RaiseEnemyKilled(first);
        Assert.That(logic.CurrentStep,Is.EqualTo(EntrySortingEpisode.Step.Encounter));
        Assert.That(hall.OverwatchRaised,Is.EqualTo(laneGuardFirst));
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Service),Is.False);
        GameEvents.RaiseEnemyKilled(last);
        Assert.That(logic.CurrentStep,Is.EqualTo(EntrySortingEpisode.Step.Claim));
        Assert.That(beacon.activeSelf,Is.False);
        Assert.That(logic.TryClaim(EntryInspectionAccess.Route.Service),Is.True);
    }

    private EntrySortingEpisode.Counter Counter(string name, Vector3 position)
    {
        var station = Child(name, holder.transform);
        var release = Panel("Release", station.transform);
        var spot = Child("Spawn "+name, holder.transform).transform;
        spot.position=position;
        var prefab=Child("Fixture guard "+name, holder.transform);
        prefab.AddComponent<EnemyHealth>();
        return new EntrySortingEpisode.Counter { station=station, release=release, guardSpawn=spot, guardPrefab=prefab };
    }

    private static GameObject Child(string name, Transform parent)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        return go;
    }

    private XRSimpleInteractable Panel(string name, Transform parent)
    {
        var go=Child(name,parent);go.AddComponent<BoxCollider>();
        var xr=go.AddComponent<XRSimpleInteractable>();xr.interactionManager=interaction;
        return xr;
    }

    private XRGrabInteractable Grab(string name)
    {
        var go=Child(name,holder.transform);
        go.AddComponent<BoxCollider>();go.AddComponent<Rigidbody>().isKinematic=true;
        var xr=go.AddComponent<XRGrabInteractable>();xr.interactionManager=interaction;
        return xr;
    }
}
