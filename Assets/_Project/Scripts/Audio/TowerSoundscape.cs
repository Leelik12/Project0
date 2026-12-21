using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>One UI voice, one implant voice, two crossfading atmosphere beds for the whole tower.</summary>
public sealed class TowerSoundscape : MonoBehaviour
{
    const string Bank = "TowerAudio/";
    const float RoomGain = .43f;
    static TowerSoundscape instance;
    readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>();
    readonly AudioSource[] rooms = new AudioSource[2];
    AudioSource ui, implants;
    string room;
    float routeBedGain = 1f;
    int activeRoom, purchaseFrame = -1;
    float nextHover, nextUiScan;
    Selectable[] controls = new Selectable[64];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var obj = new GameObject("Tower soundscape");
        DontDestroyOnLoad(obj);
        obj.AddComponent<TowerSoundscape>();
    }
    void Awake()
    {
        instance = this;
        var settings = Resources.Load<MusicSettings>("MusicSettings");
        var environment = settings != null && settings.mixerGroup != null
            ? settings.mixerGroup.audioMixer.FindMatchingGroups("Master/Environment") : null;
        var group = environment != null && environment.Length != 0 ? environment[0] : null;
        ui = Source("Interface", group, false);
        implants = Source("Implants", group, false);
        rooms[0] = Source("Room A", group, true);
        rooms[1] = Source("Room B", group, true);
        SceneManager.activeSceneChanged += SetScene;
        SceneManager.sceneLoaded += BindScene;
        SetScene(default, SceneManager.GetActiveScene());
        BindScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    AudioSource Source(string title, AudioMixerGroup group, bool bed)
    {
        var obj = new GameObject(title);
        obj.transform.SetParent(transform, false);
        var source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = bed;
        source.volume = bed ? 0f : 1f; source.priority = bed ? 220 : 72;
        source.spatialBlend = 0f; source.ignoreListenerPause = !bed;
        source.outputAudioMixerGroup = group;
        return source;
    }
    public static string SoundForScene(string name)
    {
        switch (name)
        {
            case "Lobby": return "Switchroom";
            case "TheFirstLevel": return "Street";
            case "Basement": return "Vent";
            case "HighFloor": return "HighWind";
            case "HappyRoomAndSmallBossfight": return "Switchroom";
            case "BossFight": return "RoofRain";
            default: return null;
        }
    }
    void SetScene(Scene before, Scene after)
    {
        routeBedGain = AudioRouteGuide.BedGainScale(after.name);
        string next = SoundForScene(after.name);
        if (next == room) return;
        room = next;
        activeRoom = 1 - activeRoom;
        AudioSource s = rooms[activeRoom];
        s.Stop(); s.volume = 0f;
        s.clip = next != null ? Resources.Load<AudioClip>(Bank + next) : null;
        if (s.clip != null) s.Play();
    }
    void BindScene(Scene scene, LoadSceneMode mode)
    {
        if (!scene.isLoaded) return;
        if (scene.name == "LobbyScene")
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var env in root.GetComponentsInChildren<SettingsMenuEnv>(true))
                    MusicVolumeControl.Install(env);
        }
        // Install handlers before an inactive world-space menu opens for the first time.
        foreach (var root in scene.GetRootGameObjects())
            foreach (var b in root.GetComponentsInChildren<Button>(true)) Bind(b);
    }
    static void Bind(Button b)
    {
        if (b != null && b.GetComponent<TowerButtonAudio>() == null)
            b.gameObject.AddComponent<TowerButtonAudio>();
    }
    void Update()
    {
        float step = Time.unscaledDeltaTime * (RoomGain / .85f);
        for (int i = 0; i < rooms.Length; i++)
        {
            var s = rooms[i];
            if (s.clip == null) continue;
            bool retiring = i != activeRoom;
            s.volume = Mathf.MoveTowards(s.volume, retiring ? 0f : RoomGain * routeBedGain, step);
            if (retiring && s.volume <= 0f) { s.Stop(); s.clip = null; }
        }
        if (Time.unscaledTime < nextUiScan) return;
        nextUiScan = Time.unscaledTime + .45f;
        int n = Selectable.allSelectableCount;
        if (n > controls.Length) controls = new Selectable[Mathf.NextPowerOfTwo(n)];
        n = Selectable.AllSelectablesNoAlloc(controls);
        for (int i = 0; i < n; i++) if (controls[i] is Button b) Bind(b);
        System.Array.Clear(controls, 0, n);
    }
    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= SetScene;
        SceneManager.sceneLoaded -= BindScene;
        if (instance == this) instance = null;
    }
    void Play(AudioSource source, string id, float gain)
    {
        if (!cues.TryGetValue(id, out var clip))
            cues[id] = clip = Resources.Load<AudioClip>(Bank + id);
        if (clip != null) source.PlayOneShot(clip, gain);
    }
    public static void Purchased()
    {
        if (instance == null) return;
        instance.purchaseFrame = Time.frameCount;
        instance.Play(instance.ui, "Purchase", .72f);
    }
    public static void Hover()
    {
        if (instance == null || Time.unscaledTime < instance.nextHover) return;
        instance.nextHover = Time.unscaledTime + .09f;
        instance.Play(instance.ui, "Hover", .32f);
    }
    public static void Click()
    {
        if (instance != null && instance.purchaseFrame != Time.frameCount)
            instance.Play(instance.ui, "Select", .54f);
    }
    public static void ImplantActivated(int index)
    {
        if (instance == null) return;
        // Index 1 is already driven by GameEvents.SandevistanChanged in CombatFeedback.
        string id = index == 0 ? "Heal" : index == 2 ? "Cloak" : index == 3 ? "Arc" : null;
        if (id != null) instance.Play(instance.implants, id, .76f);
    }
    public static void ImplantEnded(int index)
    {
        if (instance == null) return;
        string id = index == 0 ? "HealEnd" : index == 2 ? "CloakEnd" : null;
        if (id != null) instance.Play(instance.implants, id, .55f);
    }
    public static void ImplantReady(int index)
    {
        if (instance != null && index >= 0 && index < 4)
            instance.Play(instance.implants, "Ready", .49f);
    }
}
