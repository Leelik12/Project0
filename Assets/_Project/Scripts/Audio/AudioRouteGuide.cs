using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>Quiet 3D wayfinding attached to authored markers. No gameplay or enemy state is written.</summary>
public sealed class AudioRouteGuide : MonoBehaviour
{
    public enum Node { BasementServer, BasementService, AtriumAir, K04Exit }
    public const string Bank = "TowerAudio/";
    const string BasementRoot = "Basement Route Pass";
    static AudioMixerGroup environment;
    static bool lookedUpMixer;
    static readonly WaitForSeconds Poll = new WaitForSeconds(.3f);
    AudioSource source;
    bool waitForExit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        SceneManager.sceneLoaded -= OnScene;
        environment = null;
        lookedUpMixer = false;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }
    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        if (!scene.isLoaded) return;
        switch (scene.name)
        {
            case "Basement":
                var basement = FindNamed(scene, BasementRoot);
                if (basement != null)
                {
                    Place(Node.BasementServer, basement.Find(AnchorName(Node.BasementServer)));
                    Place(Node.BasementService, basement.Find(AnchorName(Node.BasementService)));
                }
                break;
            case "Atrium":
                Place(Node.AtriumAir, FindNamed(scene, AnchorName(Node.AtriumAir)));
                break;
            case "HappyRoomAndSmallBossfight":
                Place(Node.K04Exit, FindNamed(scene, AnchorName(Node.K04Exit)));
                break;
        }
    }

    static Transform FindNamed(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var match = FindNamed(root.transform, name);
            if (match != null) return match;
        }
        return null;
    }
    static Transform FindNamed(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var result = FindNamed(t.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
    }
    public static string AnchorName(Node id) => id switch
    {
        Node.BasementServer => "Server Audio Anchor",
        Node.BasementService => "Service Audio Anchor",
        Node.AtriumAir => "Atrium Air",
        Node.K04Exit => "K04 Exit Audio",
        _ => null
    };
    public static string ClipId(Node id) => id switch
    {
        Node.BasementServer => "ServerRoute",
        Node.BasementService => "ServiceRoute",
        Node.AtriumAir => "AtriumAirRoute",
        Node.K04Exit => "ExitRoute",
        _ => null
    };
    public static float BedGainScale(string scene) => scene switch
    {
        "Basement" => .47f,
        "HappyRoomAndSmallBossfight" => .48f,
        _ => 1f
    };
    public static bool CanPlay(Node id, bool exitOpen) => ClipId(id) != null && (id != Node.K04Exit || exitOpen);

    static AudioMixerGroup GetMixer()
    {
        if (lookedUpMixer) return environment;
        lookedUpMixer = true;
        var settings = Resources.Load<MusicSettings>("MusicSettings");
        var groups = settings != null && settings.mixerGroup != null
            ? settings.mixerGroup.audioMixer.FindMatchingGroups("Master/Environment") : null;
        if (groups != null && groups.Length != 0) environment = groups[0];
        return environment;
    }

    /// <summary>Optional hook for dynamic builders. Multiple requests on one marker share one source.</summary>
    public static AudioSource Place(Node id, Transform anchor)
    {
        string clipId = ClipId(id);
        if (anchor == null || clipId == null) return null;
        string childName = "Audio - " + clipId;
        var existing = anchor.Find(childName);
        if (existing != null) return existing.GetComponent<AudioSource>();

        var clip = Resources.Load<AudioClip>(Bank + clipId);
        if (clip == null) return null;
        var go = new GameObject(childName);
        go.transform.SetParent(anchor, false);
        var sound = go.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.clip = clip;
        sound.loop = true;
        sound.outputAudioMixerGroup = GetMixer();
        sound.spatialBlend = 1f;
        sound.dopplerLevel = 0f;
        sound.priority = 179;
        sound.ignoreListenerPause = false;
        sound.rolloffMode = AudioRolloffMode.Custom;
        sound.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.33f, .50f), new Keyframe(.72f, .13f), new Keyframe(1f, 0f)));
        switch (id)
        {
            case Node.BasementServer: sound.minDistance = 1.5f; sound.maxDistance = 11f; sound.volume = .53f; sound.spread = 20f; break;
            case Node.BasementService: sound.minDistance = 1.5f; sound.maxDistance = 11f; sound.volume = .55f; sound.spread = 32f; break;
            case Node.AtriumAir: sound.minDistance = 4f; sound.maxDistance = 43f; sound.volume = .55f; sound.spread = 136f; break;
            case Node.K04Exit: sound.minDistance = 1.75f; sound.maxDistance = 18f; sound.volume = .50f; sound.spread = 15f; break;
        }
        var gate = go.AddComponent<AudioRouteGuide>();
        gate.source = sound;
        gate.waitForExit = id == Node.K04Exit;
        return sound;
    }
    IEnumerator Start()
    {
        if (source == null) yield break;
        if (!waitForExit)
        {
            source.Play();
            yield break;
        }
        while (true)
        {
            bool open = CanPlay(Node.K04Exit, GameState.LevelCleared);
            if (open && !source.isPlaying && !AudioListener.pause) source.Play();
            else if (!open && source.isPlaying) source.Stop();
            yield return Poll;
        }
    }
}
