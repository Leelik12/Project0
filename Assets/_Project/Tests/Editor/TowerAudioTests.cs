using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TowerAudioTests
{
    [TestCase("TheFirstLevel", "Street"), TestCase("Basement", "Vent"), TestCase("HighFloor", "HighWind")]
    [TestCase("HappyRoomAndSmallBossfight", "Switchroom"), TestCase("BossFight", "RoofRain")]
    public void EveryFloorHasItsOwnImportedLoop(string floor, string id)
    {
        Assert.AreEqual(id, TowerSoundscape.SoundForScene(floor));
        var clip = Resources.Load<AudioClip>("TowerAudio/" + id);
        Assert.NotNull(clip, id);
        Assert.GreaterOrEqual(clip.length, 8f);
        Assert.AreEqual(1, clip.channels);
    }
    [Test]
    public void NoFloorNoiseInMenuOrUnknownScenes()
    {
        Assert.IsNull(TowerSoundscape.SoundForScene("LobbyScene"));
        Assert.IsNull(TowerSoundscape.SoundForScene("EditorPreview"));
    }
    [TestCase("Select"), TestCase("Hover"), TestCase("Purchase"), TestCase("Arc")]
    [TestCase("Heal"), TestCase("HealEnd"), TestCase("Cloak"), TestCase("CloakEnd"), TestCase("Ready")]
    public void EventHasImportedTransient(string id)
    {
        var clip = Resources.Load<AudioClip>("TowerAudio/" + id);
        Assert.NotNull(clip, id);
        Assert.That(clip.length, Is.InRange(.05f, .8f));
    }
    [Test]
    public void MusicAndEnvironmentHaveDifferentGroupsAndGains()
    {
        var setup = Resources.Load<MusicSettings>("MusicSettings");
        Assert.NotNull(setup);
        Assert.NotNull(setup.CalmOrMain);
        Assert.IsTrue(setup.HasCombatLayer);
        Assert.AreNotSame(setup.CalmOrMain, setup.combatClip);
        Assert.That(setup.CalmOrMain.length, Is.EqualTo(setup.combatClip.length).Within(.02f));
        Assert.Greater(setup.crossfadeTime, 0f);
        var music = setup.mixerGroup;
        Assert.NotNull(music);
        Assert.AreEqual("Music", music.name);
        var env = music.audioMixer.FindMatchingGroups("Master/Environment");
        Assert.AreEqual(1, env.Length);
        Assert.AreNotSame(music, env[0]);
        Assert.IsTrue(music.audioMixer.GetFloat("EnvVolume", out _));
        Assert.IsTrue(music.audioMixer.GetFloat(MusicVolumeControl.Parameter, out _));
        Assert.That(MusicVolumeControl.Decibels(0f), Is.EqualTo(-80f));
        Assert.That(MusicVolumeControl.Decibels(.5f), Is.EqualTo(-6.02f).Within(.02f));
        Assert.That(MusicVolumeControl.Decibels(1f), Is.EqualTo(0f));
    }
    [Test]
    public void MenuInstallerAddsOnlyOneIndependentSlider()
    {
        var settings = Resources.Load<MusicSettings>("MusicSettings");
        var panel = new GameObject("CanvasSettings", typeof(RectTransform));
        try
        {
            var label = new GameObject("EnvironmentVolumeText", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(panel.transform, false);
            var original = new GameObject("EnvironmentVolumeSlider", typeof(RectTransform), typeof(Slider));
            original.transform.SetParent(panel.transform, false);
            var env = panel.AddComponent<SettingsMenuEnv>();
            env.volumeSlider = original.GetComponent<Slider>(); env.audioMixer = settings.mixerGroup.audioMixer;
            float last = -1; env.volumeSlider.onValueChanged.AddListener(v => last = v);
            MusicVolumeControl.Install(env); MusicVolumeControl.Install(env);
            Assert.AreEqual(4, panel.transform.childCount);
            var other = panel.transform.Find("MusicVolumeSlider").GetComponent<Slider>();
            Assert.NotNull(other.GetComponent<MusicVolumeControl>());
            Assert.AreNotSame(env.volumeSlider, other);
            Assert.AreEqual("Громкость  музыки", panel.transform.Find("MusicVolumeText").GetComponent<TMP_Text>().text);
            Assert.AreEqual(-1f, last, "Binding must not change environment volume");
        }
        finally { Object.DestroyImmediate(panel); }
    }
}
