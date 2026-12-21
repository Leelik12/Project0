using NUnit.Framework;
using UnityEngine;

public class AudioRouteGuideTests
{
    [TestCase(AudioRouteGuide.Node.BasementServer, "Server Audio Anchor", "ServerRoute")]
    [TestCase(AudioRouteGuide.Node.BasementService, "Service Audio Anchor", "ServiceRoute")]
    [TestCase(AudioRouteGuide.Node.AtriumAir, "Atrium Air", "AtriumAirRoute")]
    [TestCase(AudioRouteGuide.Node.K04Exit, "K04 Exit Audio", "ExitRoute")]
    public void AuthoredMarkerHasAnImportedMonoLoop(AudioRouteGuide.Node node, string marker, string clipName)
    {
        Assert.AreEqual(marker, AudioRouteGuide.AnchorName(node));
        Assert.AreEqual(clipName, AudioRouteGuide.ClipId(node));
        var clip = Resources.Load<AudioClip>(AudioRouteGuide.Bank + clipName);
        Assert.NotNull(clip, clipName);
        Assert.AreEqual(1, clip.channels);
        Assert.That(clip.length, Is.InRange(6f, 14f));
    }

    [Test]
    public void ArenaDoesNotBroadcastUntilItsExistingExitIsOpen()
    {
        Assert.IsFalse(AudioRouteGuide.CanPlay(AudioRouteGuide.Node.K04Exit, false));
        Assert.IsTrue(AudioRouteGuide.CanPlay(AudioRouteGuide.Node.K04Exit, true));
        Assert.IsTrue(AudioRouteGuide.CanPlay(AudioRouteGuide.Node.AtriumAir, false));
        Assert.AreEqual(1f, AudioRouteGuide.BedGainScale("TheFirstLevel"));
        Assert.Less(AudioRouteGuide.BedGainScale("Basement"), 1f);
    }

    [Test]
    public void RuntimePlacementDoesNotDuplicateOrModifyTheAnchor()
    {
        var anchor = new GameObject("Route anchor");
        try
        {
            var a = AudioRouteGuide.Place(AudioRouteGuide.Node.BasementService, anchor.transform);
            var b = AudioRouteGuide.Place(AudioRouteGuide.Node.BasementService, anchor.transform);
            Assert.NotNull(a);
            Assert.AreSame(a, b);
            Assert.AreEqual(1, anchor.transform.childCount);
            Assert.AreEqual(1f, a.spatialBlend);
            Assert.IsFalse(a.playOnAwake);
            Assert.IsTrue(a.loop);
            Assert.AreEqual("Environment", a.outputAudioMixerGroup.name);
        }
        finally { Object.DestroyImmediate(anchor); }
    }
}
